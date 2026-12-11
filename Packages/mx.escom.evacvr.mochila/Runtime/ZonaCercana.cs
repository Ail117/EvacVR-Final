using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EvacVR
{
    public sealed class ZonaCercana : MonoBehaviour
    {
        [SerializeField] private ManosJugador manos;
        [SerializeField] private ObjetoRecogible objeto;
        [SerializeField] private InputActionReference interactuar;
        [SerializeField] private Canvas interCanvas;
        [SerializeField] private Renderer superficie;
        [SerializeField] private Material resaltado;

        private Material materialNormal;

        public event Action<bool> OnProximidadCambiada;
        public ObjetoRecogible Objeto => objeto;
        public bool Cerca { get; private set; }

        private void Awake()
        {
            if (superficie != null)
                materialNormal = superficie.sharedMaterial;
            if (interCanvas != null)
                interCanvas.gameObject.SetActive(false);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            Cerca = true;
            manos.Registrar(this);
            if (interCanvas != null) interCanvas.gameObject.SetActive(true);
            if (superficie != null && resaltado != null) superficie.sharedMaterial = resaltado;
            OnProximidadCambiada?.Invoke(true);
        }

        private void OnTriggerStay(Collider other)
        {
            if (other.CompareTag("Player") && interactuar.action.WasPressedThisFrame())
                manos.IntentarAccion(this);
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.CompareTag("Player")) Salir();
        }

        private void OnDisable()
        {
            if (Cerca) Salir();
        }

        private void Salir()
        {
            Cerca = false;
            manos.Retirar(this);
            if (interCanvas != null) interCanvas.gameObject.SetActive(false);
            if (superficie != null && materialNormal != null) superficie.sharedMaterial = materialNormal;
            OnProximidadCambiada?.Invoke(false);
        }

        private void LateUpdate()
        {
            if (!Cerca || interCanvas == null) return;
            interCanvas.transform.rotation = manos.Vista.rotation;
            interCanvas.enabled = manos.MostrarAviso(this);
        }
    }
}
