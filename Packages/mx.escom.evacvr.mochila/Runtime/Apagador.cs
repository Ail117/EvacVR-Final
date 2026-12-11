using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EvacVR
{
    public sealed class Apagador : MonoBehaviour
    {
        [Header("Como en lightSwitch.cs")]
        [SerializeField] private InputActionReference accionar;
        [SerializeField] private Canvas interCanvas;
        [SerializeField] private TMP_Text aviso;
        [SerializeField] private AudioSource playerAudio;
        [SerializeField] private AudioClip clic;
        [Header("Luces de esta habitación")]
        [SerializeField] private string habitacion;
        [SerializeField] private Light[] luces;

        private InputAction accion;
        private bool cerca;
        private bool pendiente;

        private void OnEnable()
        {
            // Cada apagador controla el ciclo de vida de su propia acción.
            accion = accionar.action.Clone();
            accion.performed += Pulsar;
            accion.canceled += Soltar;
            accion.Enable();
            interCanvas.gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            if (accion != null)
            {
                accion.performed -= Pulsar;
                accion.canceled -= Soltar;
                accion.Disable();
                accion.Dispose();
                accion = null;
            }
            pendiente = false;
            cerca = false;
            if (interCanvas != null) interCanvas.gameObject.SetActive(false);
        }

        private void Pulsar(InputAction.CallbackContext contexto)
        {
            pendiente = cerca && Cursor.lockState == CursorLockMode.Locked;
        }

        private void Soltar(InputAction.CallbackContext contexto)
        {
            // Una pulsación corta puede empezar y terminar entre dos pasos de física.
            if (pendiente) Cambiar();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            if (Vector3.Dot(other.transform.position - transform.position, transform.forward) <= 0f) return;
            cerca = true;
            ActualizarAviso();
            interCanvas.gameObject.SetActive(true);
        }

        private void OnTriggerStay(Collider other)
        {
            if (other.CompareTag("Player") && accion.WasPressedThisFrame() && pendiente)
                Cambiar();
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            cerca = false;
            pendiente = false;
            interCanvas.gameObject.SetActive(false);
        }

        private void Update()
        {
            // El proyecto recibe entrada por fotograma y física en FixedUpdate.
            if (pendiente) Cambiar();
            if (cerca) interCanvas.transform.rotation = interCanvas.worldCamera.transform.rotation;
        }

        private void Cambiar()
        {
            pendiente = false;
            if (!cerca || Cursor.lockState != CursorLockMode.Locked) return;
            bool encender = !luces[0].enabled;
            foreach (Light luz in luces) luz.enabled = encender;
            playerAudio.clip = clic;
            playerAudio.Play();
            ActualizarAviso();
        }

        private void ActualizarAviso()
        {
            aviso.text = (luces[0].enabled ? "L · Apagar " : "L · Encender ") + habitacion;
        }
    }
}
