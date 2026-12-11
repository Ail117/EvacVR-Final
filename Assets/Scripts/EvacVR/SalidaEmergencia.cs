
using System;
using UnityEngine;

namespace EvacVR
{
    /// <summary>
    /// Controla las salidas de emergencia y su señalización.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class SalidaEmergencia : MonoBehaviour
    {
        [Header("Identificación")]
        [SerializeField] private string nombreSalida = "Puerta principal";

        [Header("Señalización")]
        [SerializeField] private GameObject señalVerde;
        [SerializeField] private Light luzSeñal;
        [SerializeField] private GameObject caminoVerde;
        [SerializeField] private Material materialVerde;
        [SerializeField] private Material materialRojo;

        public event Action<SalidaEmergencia> OnJugadorCruzo;

        public string NombreSalida => nombreSalida;
        public bool Activa { get; private set; }

        private void Reset()
        {
            Collider col = GetComponent<Collider>();
            if (col != null)
                col.isTrigger = true;
        }

        public void EstablecerActiva(bool valor)
        {
            Activa = valor;

            if (señalVerde != null)
            {
                señalVerde.SetActive(true);

                Renderer renderizador =
                    señalVerde.GetComponentInChildren<Renderer>();

                if (renderizador != null)
                {
                    renderizador.sharedMaterial =
                        valor ? materialVerde : materialRojo;
                }
            }

            if (luzSeñal != null)
            {
                luzSeñal.enabled = true;
                luzSeñal.color = valor ? Color.green : Color.red;
            }

            if (caminoVerde != null)
            {
                caminoVerde.SetActive(valor);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player"))
                return;

            OnJugadorCruzo?.Invoke(this);
        }
    }
}
