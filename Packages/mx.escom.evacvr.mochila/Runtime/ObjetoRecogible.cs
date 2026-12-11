using UnityEngine;

namespace EvacVR
{
    public enum CategoriaMochila
    {
        Ninguna = 0,
        Agua = 1,
        Alimentos = 2,
        ComunicacionYIluminacion = 3,
        SaludEHigiene = 4,
        DocumentosYValores = 5,
        HerramientasYProteccion = 6,
        Distractor = 7
    }

    public sealed class ObjetoRecogible : MonoBehaviour
    {
        [SerializeField] private string nombre;
        [SerializeField] private bool esUtil;
        [SerializeField] private CategoriaMochila categoria = CategoriaMochila.Ninguna;
        [SerializeField] private string descripcionOficial = "";
        [SerializeField] private Rigidbody cuerpo;
        [SerializeField] private Collider contacto;
        [SerializeField] private ZonaCercana zona;

        private Vector3 inicio;
        private Quaternion orientacionInicial;
        private bool enMano;

        public string Nombre => nombre;
        public bool EsUtil => esUtil;
        public CategoriaMochila Categoria => categoria;
        public string DescripcionOficial => descripcionOficial;
        public bool EnMano => enMano;

        private void Awake()
        {
            inicio = transform.position;
            orientacionInicial = transform.rotation;
        }

        public void Tomar()
        {
            enMano = true;
            if (!cuerpo.isKinematic)
            {
                cuerpo.linearVelocity = Vector3.zero;
                cuerpo.angularVelocity = Vector3.zero;
            }
            cuerpo.isKinematic = true;
            contacto.enabled = false;
            zona.gameObject.SetActive(false);
        }

        public void Soltar()
        {
            enMano = false;
            cuerpo.position = transform.position;
            cuerpo.rotation = transform.rotation;
            contacto.enabled = true;
            cuerpo.isKinematic = false;
            cuerpo.WakeUp();
            zona.gameObject.SetActive(true);
        }

        public void ReiniciarPosicion()
        {
            enMano = false;
            gameObject.SetActive(true);
            if (zona != null) zona.gameObject.SetActive(false);
            if (!cuerpo.isKinematic)
            {
                cuerpo.linearVelocity = Vector3.zero;
                cuerpo.angularVelocity = Vector3.zero;
            }
            cuerpo.isKinematic = true;
            transform.SetPositionAndRotation(inicio, orientacionInicial);
            cuerpo.position = inicio;
            cuerpo.rotation = orientacionInicial;
            contacto.enabled = true;
            cuerpo.isKinematic = false;
            cuerpo.Sleep();
            if (zona != null) zona.gameObject.SetActive(true);
        }

        private void FixedUpdate()
        {
            // Recupera un objeto si cae fuera de la geometría de la casa.
            if (!enMano && transform.position.y < -3f)
            {
                cuerpo.isKinematic = true;
                cuerpo.position = inicio;
                cuerpo.rotation = orientacionInicial;
            }
        }
    }
}
