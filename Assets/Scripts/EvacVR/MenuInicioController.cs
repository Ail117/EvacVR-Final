using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EvacVR
{
    /// <summary>
    /// Controla la escena dedicada del Menú de Inicio (Escena 0),
    /// incluyendo Nueva Partida, Ajustes (Volumen, Tutorial adaptativo PC/VR, Acerca de) y Salir.
    /// </summary>
    public sealed class MenuInicioController : MonoBehaviour
    {
        [Header("Navegación de escenas")]
        [SerializeField] private string nombreEscenaPreparacion = "EvacVR_Casa";

        [Header("Paneles principales")]
        [SerializeField] private GameObject panelPrincipal;
        [SerializeField] private GameObject panelAjustes;

        [Header("Botones menú principal")]
        [SerializeField] private Button botonNuevaPartida;
        [SerializeField] private Button botonAjustes;
        [SerializeField] private Button botonSalir;
        [SerializeField] private TMP_Text textoDispositivoDetectado;

        [Header("Ajustes · Pestañas")]
        [SerializeField] private Button tabAudio;
        [SerializeField] private Button tabControles;
        [SerializeField] private Button tabAcercaDe;
        [SerializeField] private Button botonVolverMenu;

        [SerializeField] private GameObject contenidoAudio;
        [SerializeField] private GameObject contenidoControles;
        [SerializeField] private GameObject contenidoAcercaDe;

        [Header("Ajustes · Audio")]
        [SerializeField] private Toggle toggleSonidoActivo;
        [SerializeField] private Slider sliderVolumen;
        [SerializeField] private TMP_Text textoValorVolumen;

        [Header("Ajustes · Tutorial de controles")]
        [SerializeField] private TMP_Text textoTutorialControles;
        [SerializeField] private TMP_Text textoModoTutorialActual;
        [SerializeField] private Button botonCambiarVistaControles;

        [Header("Ajustes · Acerca de")]
        [SerializeField] private TMP_Text textoAcercaDe;

        private TipoDispositivoEntrada vistaControlesActual;

        private void Awake()
        {
            if (botonNuevaPartida != null) botonNuevaPartida.onClick.AddListener(IniciarNuevaPartida);
            if (botonAjustes != null) botonAjustes.onClick.AddListener(AbrirAjustes);
            if (botonSalir != null) botonSalir.onClick.AddListener(SalirAplicacion);
            if (botonVolverMenu != null) botonVolverMenu.onClick.AddListener(MostrarMenuPrincipal);

            if (tabAudio != null) tabAudio.onClick.AddListener(() => MostrarSeccionAjustes(0));
            if (tabControles != null) tabControles.onClick.AddListener(() => MostrarSeccionAjustes(1));
            if (tabAcercaDe != null) tabAcercaDe.onClick.AddListener(() => MostrarSeccionAjustes(2));

            if (toggleSonidoActivo != null) toggleSonidoActivo.onValueChanged.AddListener(AlCambiarToggleSonido);
            if (sliderVolumen != null) sliderVolumen.onValueChanged.AddListener(AlCambiarVolumen);
            if (botonCambiarVistaControles != null) botonCambiarVistaControles.onClick.AddListener(AlternarVistaControles);
        }

        private void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Time.timeScale = 1f;
            ConfiguracionApp.AplicarAudio();

            vistaControlesActual = DetectorDispositivoVR.DispositivoActivo;
            ActualizarInfoDispositivo();
            SincronizarControlesAudio();
            ActualizarTextoControles();

            if (textoAcercaDe != null)
                textoAcercaDe.text = DetectorDispositivoVR.ObtenerDescripcionAplicacion();

            MostrarMenuPrincipal();
        }

        public void IniciarNuevaPartida()
        {
            EstadoMochilaGlobal.Limpiar();
            SceneManager.LoadScene(nombreEscenaPreparacion);
        }

        public void AbrirAjustes()
        {
            if (panelPrincipal != null) panelPrincipal.SetActive(false);
            if (panelAjustes != null) panelAjustes.SetActive(true);
            vistaControlesActual = DetectorDispositivoVR.DispositivoActivo;
            SincronizarControlesAudio();
            ActualizarTextoControles();
            MostrarSeccionAjustes(0);
        }

        public void MostrarMenuPrincipal()
        {
            if (panelAjustes != null) panelAjustes.SetActive(false);
            if (panelPrincipal != null) panelPrincipal.SetActive(true);
        }

        public void SalirAplicacion()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void MostrarSeccionAjustes(int indice)
        {
            if (contenidoAudio != null) contenidoAudio.SetActive(indice == 0);
            if (contenidoControles != null) contenidoControles.SetActive(indice == 1);
            if (contenidoAcercaDe != null) contenidoAcercaDe.SetActive(indice == 2);
        }

        private void SincronizarControlesAudio()
        {
            if (toggleSonidoActivo != null)
                toggleSonidoActivo.SetIsOnWithoutNotify(!ConfiguracionApp.Silenciado);
            if (sliderVolumen != null)
                sliderVolumen.SetValueWithoutNotify(ConfiguracionApp.Volumen);
            ActualizarEtiquetaVolumen();
        }

        private void AlCambiarToggleSonido(bool activo)
        {
            ConfiguracionApp.EstablecerSilencio(!activo);
            ActualizarEtiquetaVolumen();
        }

        private void AlCambiarVolumen(float valor)
        {
            ConfiguracionApp.EstablecerVolumen(valor);
            if (valor > 0.01f && ConfiguracionApp.Silenciado)
            {
                ConfiguracionApp.EstablecerSilencio(false);
                if (toggleSonidoActivo != null) toggleSonidoActivo.SetIsOnWithoutNotify(true);
            }
            ActualizarEtiquetaVolumen();
        }

        private void ActualizarEtiquetaVolumen()
        {
            if (textoValorVolumen == null) return;
            textoValorVolumen.text = ConfiguracionApp.Silenciado
                ? "Audio desactivado (0%)"
                : $"Volumen general: {Mathf.RoundToInt(ConfiguracionApp.Volumen * 100f)}%";
        }

        private void AlternarVistaControles()
        {
            vistaControlesActual = vistaControlesActual == TipoDispositivoEntrada.PC
                ? TipoDispositivoEntrada.VR
                : TipoDispositivoEntrada.PC;
            ActualizarTextoControles();
        }

        private void ActualizarTextoControles()
        {
            if (textoTutorialControles != null)
                textoTutorialControles.text = DetectorDispositivoVR.ObtenerTablaControles(vistaControlesActual);

            if (textoModoTutorialActual != null)
            {
                bool coincide = vistaControlesActual == DetectorDispositivoVR.DispositivoActivo;
                string sufijo = coincide ? " (Detectado automáticamente)" : " (Vista previa)";
                textoModoTutorialActual.text = (vistaControlesActual == TipoDispositivoEntrada.VR
                    ? "Mostrando controles VR · Meta Quest 3S"
                    : "Mostrando controles PC · Teclado y Mouse") + sufijo;
            }
        }

        private void ActualizarInfoDispositivo()
        {
            if (textoDispositivoDetectado != null)
                textoDispositivoDetectado.text = "Dispositivo detectado: " + DetectorDispositivoVR.NombreDispositivoDetectado;
        }
    }
}
