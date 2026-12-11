using System;
using System.Collections.Generic;
using UnityEngine;

namespace EvacVR
{
    public sealed class Mochila : MonoBehaviour
    {
        [SerializeField] private Transform bisagra;
        [SerializeField] private BoxCollider boca;
        [SerializeField] private BoxCollider cuerpo;
        [SerializeField] private ZonaCercana zona;

        private readonly HashSet<ObjetoRecogible> contenido = new HashSet<ObjetoRecogible>();
        private Transform padreInicial;
        private Vector3 posicionInicial;
        private Quaternion rotacionInicial;
        private bool abrir;
        private float angulo;

        public event Action OnInventarioCambiado;

        public bool Equipada { get; private set; }
        public int Utiles { get; private set; }
        public int Distractores { get; private set; }
        public int Puntos => 10 * Utiles - 5 * Distractores;
        public Vector3 Abertura => boca.transform.TransformPoint(boca.center);
        public IReadOnlyCollection<ObjetoRecogible> Contenido => contenido;

        private void Awake()
        {
            padreInicial = transform.parent;
            posicionInicial = transform.position;
            rotacionInicial = transform.rotation;
        }

        public void Abrir(bool valor)
        {
            abrir = valor;
        }

        private void Update()
        {
            angulo = Mathf.MoveTowards(angulo, abrir ? 105f : 0f, 320f * Time.deltaTime);
            bisagra.localRotation = Quaternion.Euler(angulo, 0f, 0f);
        }

        public bool Admite(Vector3 posicion)
        {
            if (!abrir || angulo < 35f)
                return false;

            Vector3 local = boca.transform.InverseTransformPoint(posicion) - boca.center;
            Vector3 limite = boca.size * 0.5f;
            return Mathf.Abs(local.x) <= limite.x && Mathf.Abs(local.y) <= limite.y
                && Mathf.Abs(local.z) <= limite.z;
        }

        public bool AdmiteCerca(Vector3 posicion, float radioExtra = 0.45f)
        {
            if (!abrir || angulo < 30f)
                return false;

            if (Admite(posicion))
                return true;

            return Vector3.Distance(posicion, Abertura) <= radioExtra;
        }

        public bool Guardar(ObjetoRecogible objeto)
        {
            if (!Admite(objeto.transform.position) || !contenido.Add(objeto))
                return false;

            return RegistrarGuardado(objeto);
        }

        public bool GuardarDesdeProximidad(ObjetoRecogible objeto, float radioExtra = 0.45f)
        {
            if (objeto == null || !AdmiteCerca(objeto.transform.position, radioExtra) || !contenido.Add(objeto))
                return false;

            return RegistrarGuardado(objeto);
        }

        private bool RegistrarGuardado(ObjetoRecogible objeto)
        {
            if (objeto.EsUtil)
                Utiles++;
            else
                Distractores++;

            objeto.gameObject.SetActive(false);
            OnInventarioCambiado?.Invoke();
            return true;
        }

        public bool Contiene(ObjetoRecogible objeto)
        {
            return objeto != null && contenido.Contains(objeto);
        }

        public void Equipar(Transform soporte)
        {
            Equipada = true;
            zona.gameObject.SetActive(false);
            cuerpo.enabled = false;
            transform.SetParent(soporte, false);
            transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        public bool Dejar(Transform jugador, Transform escenario)
        {
            Vector3 frente = jugador.position + Vector3.up * 1.35f;
            Vector3 origen = frente + jugador.forward * 0.85f;
            if (Physics.Linecast(frente, origen, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return false;

            if (!Physics.Raycast(origen, Vector3.down, out RaycastHit suelo, 1.8f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || suelo.normal.y < 0.85f)
                return false;

            Quaternion rotacion = Quaternion.Euler(0f, jugador.eulerAngles.y, 0f);
            Vector3 baseMochila = suelo.point + Vector3.up * 0.012f;
            Vector3 centro = baseMochila + rotacion * cuerpo.center;
            if (Physics.CheckBox(centro, cuerpo.size * 0.48f, rotacion,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return false;

            transform.SetParent(escenario, true);
            transform.SetPositionAndRotation(baseMochila, rotacion);
            cuerpo.enabled = true;
            Equipada = false;
            zona.gameObject.SetActive(true);
            return true;
        }

        public void Reiniciar()
        {
            foreach (ObjetoRecogible objeto in contenido)
            {
                if (objeto != null)
                    objeto.ReiniciarPosicion();
            }

            contenido.Clear();
            Utiles = 0;
            Distractores = 0;
            abrir = false;
            angulo = 0f;
            if (bisagra != null)
                bisagra.localRotation = Quaternion.identity;

            Equipada = false;
            transform.SetParent(padreInicial, true);
            transform.SetPositionAndRotation(posicionInicial, rotacionInicial);
            if (cuerpo != null) cuerpo.enabled = true;
            if (zona != null) zona.gameObject.SetActive(true);

            OnInventarioCambiado?.Invoke();
        }
    }
}
