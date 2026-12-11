using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace EvacVR
{
    /// <summary>
    /// Controlador nativo de Realidad Virtual compatible con Meta Quest 3S / Touch / OpenXR
    /// usando exclusivamente UnityEngine.XR (sin XR Interaction Toolkit).
    /// Se activa automáticamente al detectar visor/mandos VR; en PC permanece inactivo.
    /// </summary>
    public sealed class ControladorVRNativo : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] private CharacterController characterController;
        [SerializeField] private Transform camaraVR;
        [SerializeField] private ManosJugador manosJugador;
        [SerializeField] private ControladorPartida controladorPartida;
        [SerializeField] private ControladorEvacuacionEscena2 controladorEscena2;
        [SerializeField] private Transform manoDerechaVR;

        [Header("Locomoción cómoda en VR")]
        [SerializeField] private float velocidadCaminar = 2.35f;
        [SerializeField] private float gravedad = -9.8f;
        [SerializeField] private float anguloGiroRapido = 35f;
        [SerializeField] private float zonaMuertaJoystick = 0.25f;
        [SerializeField] private bool mostrarRayoMano = true;

        private readonly List<InputDevice> buffer = new List<InputDevice>();
        private InputDevice mandoIzquierdo;
        private InputDevice mandoDerecho;
        private LineRenderer rayoLaser;

        private bool agarrePrevio;
        private bool mochilaPrevio;
        private bool confirmarPrevio;
        private bool pausaPrevio;
        private bool giroBloqueado;
        private float velocidadVertical;
        private bool vrInicializado;

        private void Awake()
        {
            if (characterController == null) characterController = GetComponent<CharacterController>();
            if (manosJugador == null) manosJugador = GetComponent<ManosJugador>();
            if (camaraVR == null)
            {
                Camera cam = GetComponentInChildren<Camera>();
                if (cam != null) camaraVR = cam.transform;
            }
            if (controladorPartida == null)
                controladorPartida = FindFirstObjectByType<ControladorPartida>();
            if (controladorEscena2 == null)
                controladorEscena2 = FindFirstObjectByType<ControladorEvacuacionEscena2>();

            if (manoDerechaVR == null)
            {
                var go = new GameObject("ManoDerechaVR");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0.22f, 1.15f, 0.35f);
                manoDerechaVR = go.transform;
            }

            if (mostrarRayoMano)
                CrearRayoVisual();
        }

        private void Update()
        {
            bool esVR = DetectorDispositivoVR.EsModoVR;
            if (!esVR)
            {
                if (vrInicializado)
                {
                    vrInicializado = false;
                    if (manosJugador != null) manosJugador.ConfigurarModoVR(false, null);
                    if (rayoLaser != null) rayoLaser.enabled = false;
                }
                return;
            }

            if (!vrInicializado)
            {
                vrInicializado = true;
                if (manosJugador != null) manosJugador.ConfigurarModoVR(true, manoDerechaVR);
                if (rayoLaser != null) rayoLaser.enabled = mostrarRayoMano;
            }

            AsegurarMandos();
            ActualizarPoseManoDerecha();
            ProcesarLocomocionVR();
            ProcesarBotonesVR();
            ActualizarRayoVisual();
        }

        private void AsegurarMandos()
        {
            if (!mandoIzquierdo.isValid)
            {
                buffer.Clear();
                InputDevices.GetDevicesAtXRNode(XRNode.LeftHand, buffer);
                if (buffer.Count > 0) mandoIzquierdo = buffer[0];
            }

            if (!mandoDerecho.isValid)
            {
                buffer.Clear();
                InputDevices.GetDevicesAtXRNode(XRNode.RightHand, buffer);
                if (buffer.Count > 0) mandoDerecho = buffer[0];
            }
        }

        private void ActualizarPoseManoDerecha()
        {
            if (!mandoDerecho.isValid || manoDerechaVR == null) return;

            if (mandoDerecho.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 pos))
                manoDerechaVR.localPosition = pos;

            if (mandoDerecho.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion rot))
                manoDerechaVR.localRotation = rot;
        }

        private void ProcesarLocomocionVR()
        {
            if (characterController == null || !characterController.enabled) return;

            // Caminar con joystick izquierdo en dirección del visor HMD
            Vector2 ejeMover = Vector2.zero;
            if (mandoIzquierdo.isValid)
                mandoIzquierdo.TryGetFeatureValue(CommonUsages.primary2DAxis, out ejeMover);

            if (ejeMover.magnitude < zonaMuertaJoystick)
                ejeMover = Vector2.zero;

            Transform referencia = camaraVR != null ? camaraVR : transform;
            Vector3 adelante = Vector3.ProjectOnPlane(referencia.forward, Vector3.up).normalized;
            Vector3 derecha = Vector3.ProjectOnPlane(referencia.right, Vector3.up).normalized;

            if (characterController.isGrounded && velocidadVertical < 0f)
                velocidadVertical = -2f;
            velocidadVertical += gravedad * Time.deltaTime;

            Vector3 desplazamiento = (adelante * ejeMover.y + derecha * ejeMover.x) * velocidadCaminar
                + Vector3.up * velocidadVertical;
            characterController.Move(desplazamiento * Time.deltaTime);

            // Giro por pasos (Snap Turn) con joystick derecho para evitar mareo en Meta Quest 3S
            if (mandoDerecho.isValid && mandoDerecho.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 ejeGiro))
            {
                if (!giroBloqueado && Mathf.Abs(ejeGiro.x) > 0.65f)
                {
                    float signo = Mathf.Sign(ejeGiro.x);
                    transform.Rotate(Vector3.up, signo * anguloGiroRapido);
                    giroBloqueado = true;
                }
                else if (Mathf.Abs(ejeGiro.x) < 0.25f)
                {
                    giroBloqueado = false;
                }
            }
        }

        private void ProcesarBotonesVR()
        {
            // Gatillo o Grip derecho -> mantener para agarrar, soltar para guardar/soltar
            bool gatillo = false;
            bool grip = false;
            if (mandoDerecho.isValid)
            {
                mandoDerecho.TryGetFeatureValue(CommonUsages.triggerButton, out gatillo);
                mandoDerecho.TryGetFeatureValue(CommonUsages.gripButton, out grip);
            }

            bool agarrando = gatillo || grip;
            if (agarrando && !agarrePrevio && manosJugador != null)
                manosJugador.IniciarAgarreExterno();
            else if (!agarrando && agarrePrevio && manosJugador != null)
                manosJugador.SoltarAgarreExterno();
            agarrePrevio = agarrando;

            // Botón A (derecho) o X (izquierdo) -> equipar/dejar mochila
            bool botonA = false;
            bool botonX = false;
            if (mandoDerecho.isValid) mandoDerecho.TryGetFeatureValue(CommonUsages.primaryButton, out botonA);
            if (mandoIzquierdo.isValid) mandoIzquierdo.TryGetFeatureValue(CommonUsages.primaryButton, out botonX);
            bool pulsarMochila = botonA || botonX;
            if (pulsarMochila && !mochilaPrevio)
            {
                if (manosJugador != null) manosJugador.UsarMochilaExterno();
                if (controladorEscena2 != null) controladorEscena2.EquiparMochilaLista();
            }
            mochilaPrevio = pulsarMochila;

            // Botón B (derecho) -> completar preparación en Escena 1
            bool botonB = false;
            if (mandoDerecho.isValid) mandoDerecho.TryGetFeatureValue(CommonUsages.secondaryButton, out botonB);
            if (botonB && !confirmarPrevio && controladorPartida != null)
                controladorPartida.IntentarFinalizarPreparacion();
            confirmarPrevio = botonB;

            // Botón Menú (izquierdo) -> pausar/reanudar
            bool botonMenu = false;
            if (mandoIzquierdo.isValid) mandoIzquierdo.TryGetFeatureValue(CommonUsages.menuButton, out botonMenu);
            if (botonMenu && !pausaPrevio && controladorPartida != null)
                controladorPartida.AlternarPausa();
            pausaPrevio = botonMenu;
        }

        private void CrearRayoVisual()
        {
            var go = new GameObject("RayoVR");
            go.transform.SetParent(manoDerechaVR, false);
            rayoLaser = go.AddComponent<LineRenderer>();
            rayoLaser.positionCount = 2;
            rayoLaser.startWidth = 0.008f;
            rayoLaser.endWidth = 0.003f;
            rayoLaser.useWorldSpace = true;
            rayoLaser.material = new Material(Shader.Find("Sprites/Default"));
            rayoLaser.startColor = new Color(1f, 0.85f, 0.35f, 0.85f);
            rayoLaser.endColor = new Color(1f, 0.85f, 0.35f, 0.05f);
            rayoLaser.enabled = false;
        }

        private void ActualizarRayoVisual()
        {
            if (rayoLaser == null || !rayoLaser.enabled || manoDerechaVR == null) return;
            Vector3 inicio = manoDerechaVR.position;
            Vector3 fin = inicio + manoDerechaVR.forward * 2.4f;
            if (Physics.Raycast(inicio, manoDerechaVR.forward, out RaycastHit hit, 2.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                fin = hit.point;
            rayoLaser.SetPosition(0, inicio);
            rayoLaser.SetPosition(1, fin);
        }
    }
}
