using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EvacVR
{
    public sealed class ManosJugador : MonoBehaviour
    {
        [Header("Jugador y mochila")]
        [SerializeField] private Transform vista;
        [SerializeField] private Transform mano;
        [SerializeField] private Transform soporte;
        [SerializeField] private Transform escenario;
        [SerializeField] private Mochila mochila;
        [SerializeField] private ZonaCercana zonaMochila;
        [Header("New Input System")]
        [SerializeField] private InputActionReference agarrar;
        [SerializeField] private InputActionReference llevar;
        [SerializeField] private InputActionReference acercar;
        [Header("Audio del Player")]
        [SerializeField] private AudioSource playerAudio;
        [SerializeField] private AudioClip toma;
        [SerializeField] private AudioClip cierre;

        private readonly List<ZonaCercana> cercanas = new List<ZonaCercana>();
        private ObjetoRecogible sostenido;
        private Transform origenPunteroVR;
        private bool modoVRActivo;
        private bool agarrePendiente;
        private bool mochilaPendiente;
        private bool sobreLaBoca;
        private string ultimoAviso;
        private float hastaAviso;

        public event Action<ObjetoRecogible, bool> OnObjetoGuardado;

        public Transform Vista => vista;
        public Mochila Bolsa => mochila;
        public ObjetoRecogible ObjetoSostenido => sostenido;
        public string Indicacion { get; private set; }
        public bool ModoVRActivo => modoVRActivo;

        private bool EnJuego => ModoVRActivo || Cursor.lockState == CursorLockMode.Locked;
        private Transform OrigenApuntado => (ModoVRActivo && origenPunteroVR != null) ? origenPunteroVR : vista;

        private void OnEnable()
        {
            if (agarrar != null && agarrar.action != null)
            {
                agarrar.action.performed += PulsarAgarre;
                agarrar.action.canceled += Soltar;
                agarrar.action.Enable();
            }
            if (llevar != null && llevar.action != null)
            {
                llevar.action.performed += PulsarMochila;
                llevar.action.canceled += CancelarMochila;
                llevar.action.Enable();
            }
            if (acercar != null && acercar.action != null)
                acercar.action.Enable();
        }

        private void OnDisable()
        {
            if (agarrar != null && agarrar.action != null)
            {
                agarrar.action.performed -= PulsarAgarre;
                agarrar.action.canceled -= Soltar;
                agarrar.action.Disable();
            }
            if (llevar != null && llevar.action != null)
            {
                llevar.action.performed -= PulsarMochila;
                llevar.action.canceled -= CancelarMochila;
                llevar.action.Disable();
            }
            if (acercar != null && acercar.action != null)
                acercar.action.Disable();

            agarrePendiente = false;
            mochilaPendiente = false;
            if (sostenido != null)
            {
                sostenido.Soltar();
                sostenido = null;
            }
            if (mochila != null) mochila.Abrir(false);
        }

        public void ConfigurarModoVR(bool activo, Transform punteroManoVR)
        {
            modoVRActivo = activo;
            origenPunteroVR = punteroManoVR;
        }

        public void IniciarAgarreExterno()
        {
            agarrePendiente = true;
        }

        public void SoltarAgarreExterno()
        {
            ProcesarSoltar();
        }

        public void UsarMochilaExterno()
        {
            UsarMochila();
        }

        public void Registrar(ZonaCercana zona)
        {
            if (!cercanas.Contains(zona)) cercanas.Add(zona);
        }

        public void Retirar(ZonaCercana zona)
        {
            cercanas.Remove(zona);
        }

        private void PulsarAgarre(InputAction.CallbackContext contexto)
        {
            agarrePendiente = true;
        }

        private void PulsarMochila(InputAction.CallbackContext contexto)
        {
            mochilaPendiente = true;
        }

        private void CancelarMochila(InputAction.CallbackContext contexto)
        {
            // Conserva una pulsación corta entre lecturas de físicas.
            if (mochilaPendiente && EnJuego)
                UsarMochila();
            mochilaPendiente = false;
        }

        private void Soltar(InputAction.CallbackContext contexto)
        {
            ProcesarSoltar();
        }

        private void ProcesarSoltar()
        {
            agarrePendiente = false;
            if (sostenido == null) return;

            ObjetoRecogible objeto = sostenido;
            sostenido = null;

            bool cercaParaGuardar = EnJuego && AccesoMochila() && (ApuntandoAMochila() || mochila.AdmiteCerca(objeto.transform.position, 0.55f));
            bool guardado = cercaParaGuardar && mochila.GuardarDesdeProximidad(objeto, 0.65f);

            // Si el usuario estaba apuntando directamente a la mochila abierta, aseguramos el ingreso suave.
            if (!guardado && EnJuego && AccesoMochila() && ApuntandoAMochila())
            {
                objeto.transform.position = mochila.Abertura;
                guardado = mochila.GuardarDesdeProximidad(objeto, 0.75f);
            }

            if (guardado)
            {
                Sonar(cierre);
                string nombreObj = string.IsNullOrWhiteSpace(objeto.Nombre) ? objeto.gameObject.name : objeto.Nombre;
                string sufijo = objeto.EsUtil ? " (+10 pts)" : " (Distractor -5 pts)";
                Avisar($"{nombreObj} se ha agregado a la mochila{sufijo}", 3.0f);
                OnObjetoGuardado?.Invoke(objeto, objeto.EsUtil);
            }
            else
            {
                objeto.Soltar();
                Avisar("Objeto suelto", 1.4f);
            }

            mochila.Abrir(false);
            sobreLaBoca = false;
        }

        private bool Visible(Transform raiz, Vector3 punto)
        {
            Transform origen = OrigenApuntado;
            if (!Physics.Linecast(origen.position, punto, out RaycastHit hit,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return true;
            return hit.transform == raiz || hit.collider.transform.IsChildOf(raiz);
        }

        private ZonaCercana Objetivo()
        {
            Transform origen = OrigenApuntado;
            ZonaCercana mejor = null;
            float mejorAlineacion = ModoVRActivo ? 0.90f : 0.935f;

            foreach (ZonaCercana zona in cercanas)
            {
                if (zona == null || zona.Objeto == null || !zona.Objeto.gameObject.activeInHierarchy) continue;
                Transform objeto = zona.Objeto.transform;
                Vector3 direccion = (objeto.position - origen.position).normalized;
                float alineacion = Vector3.Dot(origen.forward, direccion);
                if (alineacion > mejorAlineacion && Visible(objeto, objeto.position))
                {
                    mejor = zona;
                    mejorAlineacion = alineacion;
                }
            }
            return mejor;
        }

        private bool AccesoMochila()
        {
            if (mochila == null) return false;
            return mochila.Equipada || (zonaMochila != null && zonaMochila.Cerca && Visible(mochila.transform, mochila.Abertura));
        }

        private bool ApuntandoAMochila()
        {
            if (mochila == null) return false;
            Transform origen = OrigenApuntado;
            Vector3 haciaBoca = (mochila.Abertura - origen.position).normalized;
            float dot = Vector3.Dot(origen.forward, haciaBoca);
            float distMano = sostenido != null
                ? Vector3.Distance(sostenido.transform.position, mochila.Abertura)
                : Vector3.Distance(mano.position, mochila.Abertura);

            return dot > 0.76f || distMano < 0.55f;
        }

        public bool MostrarAviso(ZonaCercana zona)
        {
            if (sostenido != null) return false;
            ZonaCercana objetivo = Objetivo();
            return zona == objetivo || (zona == zonaMochila && objetivo == null && AccesoMochila());
        }

        public void IntentarAccion(ZonaCercana zona)
        {
            if (!EnJuego) return;
            if (zona == zonaMochila)
            {
                if (mochilaPendiente) UsarMochila();
            }
            else if (agarrePendiente && sostenido == null && zona == Objetivo())
            {
                agarrePendiente = false;
                sostenido = zona.Objeto;
                sostenido.Tomar();
                Sonar(toma);
            }
        }

        private void UsarMochila()
        {
            mochilaPendiente = false;
            if (mochila == null) return;

            if (mochila.Equipada)
            {
                if (!mochila.Dejar(transform, escenario))
                {
                    Avisar("Busca una superficie libre para dejar la mochila", 2.0f);
                    return;
                }
                Avisar("Dejaste la mochila", 1.8f);
            }
            else if (AccesoMochila())
            {
                mochila.Equipar(soporte);
                Avisar("Llevas la mochila equipada", 2.0f);
            }
            else return;
            Sonar(cierre);
        }

        private void LateUpdate()
        {
            bool enJuego = EnJuego;
            // Los eventos de entrada y OnTriggerStay pueden llegar en ciclos distintos.
            if (enJuego && mochilaPendiente) UsarMochila();
            if (enJuego && agarrePendiente)
            {
                ZonaCercana objetivo = Objetivo();
                if (objetivo != null) IntentarAccion(objetivo);
            }
            agarrePendiente = false;
            mochilaPendiente = false;

            bool alAlcance = sostenido != null && AccesoMochila();
            if (mochila != null) mochila.Abrir(alAlcance);

            bool guiarHaciaMochila = false;
            if (sostenido != null)
            {
                bool teclaF = acercar != null && acercar.action != null && acercar.action.IsPressed();
                guiarHaciaMochila = enJuego && alAlcance && (ApuntandoAMochila() || teclaF);
                MoverMano(guiarHaciaMochila);
            }

            Indicacion = TextoAyuda(enJuego, alAlcance, guiarHaciaMochila);
        }

        private void MoverMano(bool haciaMochila)
        {
            Transform origen = OrigenApuntado;
            Vector3 destino = (ModoVRActivo && origenPunteroVR != null)
                ? origenPunteroVR.position + origenPunteroVR.forward * 0.28f
                : mano.position;

            if (haciaMochila && mochila != null)
            {
                Vector3 encima = mochila.Abertura + Vector3.up * 0.16f;
                if ((sostenido.transform.position - encima).sqrMagnitude < 0.004f)
                    sobreLaBoca = true;
                destino = sobreLaBoca ? mochila.Abertura : encima;
            }
            else
            {
                sobreLaBoca = false;
                Vector3 avance = destino - origen.position;
                if (avance.sqrMagnitude > 0.001f &&
                    Physics.SphereCast(origen.position, 0.07f, avance.normalized, out RaycastHit hit,
                        avance.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    destino = origen.position + avance.normalized * Mathf.Max(0.12f, hit.distance - 0.04f);
                }
            }

            Transform objeto = sostenido.transform;
            objeto.position = Vector3.MoveTowards(objeto.position, destino, 5.5f * Time.deltaTime);
            Quaternion vertical = Quaternion.Euler(0f, origen.eulerAngles.y, 0f);
            objeto.rotation = Quaternion.RotateTowards(objeto.rotation, vertical, 480f * Time.deltaTime);
        }

        private string TextoAyuda(bool enJuego, bool alAlcance, bool guiando)
        {
            if (!enJuego) return "Haz clic en Game para controlar al jugador";

            string botonAgarre = ModoVRActivo ? "el gatillo" : "el clic izquierdo";
            string botonMochila = ModoVRActivo ? "A" : "E";

            if (sostenido != null)
            {
                if (alAlcance && (guiando || mochila.AdmiteCerca(sostenido.transform.position, 0.55f)))
                    return $"Suelta {botonAgarre} para guardar «{sostenido.Nombre}» en la mochila";

                return alAlcance
                    ? "Arrastra hacia la mochila y suelta para guardar"
                    : "Acércate a la mochila sin soltar el objeto";
            }

            if (Time.unscaledTime < hastaAviso) return ultimoAviso;

            ZonaCercana objetivo = Objetivo();
            if (objetivo != null && objetivo.Objeto != null)
                return $"Mantén {botonAgarre} para tomar «{objetivo.Objeto.Nombre}»";

            if (mochila != null && mochila.Equipada)
                return $"{botonMochila} para dejar la mochila  ·  Explora los cuartos";

            if (AccesoMochila())
                return $"Apunta a un objeto  ·  {botonMochila} para cargar la mochila";

            return "Explora los cuartos para reunir suministros de emergencia";
        }

        private void Avisar(string texto, float duracion = 2.0f)
        {
            ultimoAviso = texto;
            hastaAviso = Time.unscaledTime + duracion;
        }

        private void Sonar(AudioClip clip)
        {
            if (playerAudio == null || clip == null) return;
            playerAudio.clip = clip;
            playerAudio.Play();
        }
    }
}
