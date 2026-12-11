using UnityEngine;

namespace EvacVR
{
    /// <summary>
    /// Proporciona una iluminación constante tipo "respiración" (pulso suave) para que los
    /// objetos recolectables destaquen en los cuartos, intensificándose cuando el jugador
    /// entra en proximidad (<see cref="ZonaCercana"/>).
    /// </summary>
    public sealed class ResaltadoIluminado : MonoBehaviour
    {
        [Header("Integración")]
        [SerializeField] private ZonaCercana zona;
        [SerializeField] private Renderer[] objetivos;

        [Header("Respiración ambiental (siempre visible)")]
        [SerializeField] private bool respiracionConstante = true;
        [SerializeField] private Color colorRespiracion = new Color(0.95f, 0.82f, 0.38f, 1f);
        [SerializeField] private float brilloAmbienteMin = 0.06f;
        [SerializeField] private float brilloAmbienteMax = 0.28f;
        [SerializeField] private float velocidadRespiracion = 2.1f;

        [Header("Resaltado al acercarse")]
        [SerializeField] private Color colorCercano = new Color(1f, 0.84f, 0.25f, 1f);
        [SerializeField] private float intensidadCercanaMin = 0.35f;
        [SerializeField] private float intensidadCercanaMax = 1.15f;
        [SerializeField] private float velocidadPulsoCercano = 4.8f;

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private MaterialPropertyBlock bloque;
        private bool jugadorCerca;
        private bool emisionPreparada;
        private float desfaseAleatorio;

        private void Awake()
        {
            bloque = new MaterialPropertyBlock();
            desfaseAleatorio = Random.Range(0f, Mathf.PI * 2f);

            if (zona == null)
                zona = GetComponentInChildren<ZonaCercana>(true);
            if (objetivos == null || objetivos.Length == 0)
                objetivos = GetComponentsInChildren<Renderer>(true);
        }

        private void Start()
        {
            if (respiracionConstante)
                HabilitarKeywordEmision();
        }

        private void OnEnable()
        {
            if (zona != null)
                zona.OnProximidadCambiada += EstablecerCerca;
            if (respiracionConstante && !emisionPreparada)
                HabilitarKeywordEmision();
        }

        private void OnDisable()
        {
            if (zona != null)
                zona.OnProximidadCambiada -= EstablecerCerca;
            jugadorCerca = false;
            AplicarEmision(Color.black);
        }

        public void EstablecerCerca(bool valor)
        {
            jugadorCerca = valor;
            if ((jugadorCerca || respiracionConstante) && !emisionPreparada)
                HabilitarKeywordEmision();

            if (!jugadorCerca && !respiracionConstante)
                AplicarEmision(Color.black);
        }

        private void Update()
        {
            if (jugadorCerca)
            {
                float pulso = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * velocidadPulsoCercano);
                float intensidad = Mathf.Lerp(intensidadCercanaMin, intensidadCercanaMax, pulso);
                AplicarEmision(colorCercano * intensidad);
                return;
            }

            if (respiracionConstante)
            {
                float resp = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * velocidadRespiracion + desfaseAleatorio);
                float intensidad = Mathf.Lerp(brilloAmbienteMin, brilloAmbienteMax, resp);
                AplicarEmision(colorRespiracion * intensidad);
            }
        }

        private void HabilitarKeywordEmision()
        {
            emisionPreparada = true;
            if (objetivos == null) return;

            foreach (Renderer r in objetivos)
            {
                if (r == null) continue;
                Material[] mats = r.materials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != null && mats[i].HasProperty(EmissionColorId))
                        mats[i].EnableKeyword("_EMISSION");
                }
            }
        }

        private void AplicarEmision(Color color)
        {
            if (objetivos == null) return;

            foreach (Renderer r in objetivos)
            {
                if (r == null) continue;
                r.GetPropertyBlock(bloque);
                bloque.SetColor(EmissionColorId, color);
                r.SetPropertyBlock(bloque);
            }
        }
    }
}
