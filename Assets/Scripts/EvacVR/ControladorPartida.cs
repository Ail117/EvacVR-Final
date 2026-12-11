using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EvacVR
{
    public enum EstadoPartida
    {
        PantallaInicial,
        EnCurso,
        Pausada,
        Finalizada
    }

    /// <summary>
    /// Controlador de la Escena 1 (EvacVR_Casa · Fase 1: Preparación de la Mochila de Vida).
    /// Permite recolectar suministros por la casa, muestra un toast informativo al guardar cada
    /// objeto y al completar/confirmar la mochila cierra la misión y transiciona a la Escena 2 (Evacuación).
    /// </summary>
    public sealed class ControladorPartida : MonoBehaviour
    {
        [Header("Referencias del jugador y mochila")]
        [SerializeField] private Mochila mochila;
        [SerializeField] private ManosJugador manosJugador;
        [SerializeField] private Transform jugador;
        [SerializeField] private CharacterController characterController;
        [SerializeField] private Script_Moves movimientoJugador;
        [SerializeField] private CursorPrimeraPersona cursorPrimeraPersona;

        [Header("Flujo de escenas")]
        [Tooltip("Si está activo, Escena 1 se enfoca únicamente en preparar y confirmar la mochila para pasar a Escena 2.")]
        [SerializeField] private bool modoSoloPreparacion = true;
        [SerializeField] private float duracionSegundos = 120f;
        [SerializeField] private float umbralAlertaSegundos = 20f;
        [SerializeField] private string nombreEscenaMenu = "EvacVR_MenuInicio";
        [SerializeField] private string nombreEscenaEvacuacion = "EvacVR_Evacuacion";

        [Header("Salidas (opcionales si modoSoloPreparacion es false) y catálogo")]
        [SerializeField] private SalidaEmergencia[] salidas;
        [Tooltip("Si se deja vacío, detecta automáticamente todos los ObjetoRecogible de la escena.")]
        [SerializeField] private ObjetoRecogible[] objetosEscena;

        [Header("Audio 3D")]
        [SerializeField] private AudioSource alarma3D;
        [SerializeField] private AudioSource audioAmbientalExterior;

        [Header("UI · Pantalla inicial de misión")]
        [SerializeField] private GameObject panelInicial;
        [SerializeField] private TMP_Text textoListaSuministros;
        [SerializeField] private Button botonIniciar;
        [SerializeField] private Button botonMenuDesdeInicio;

        [Header("UI · HUD de partida")]
        [SerializeField] private GameObject panelHudReloj;
        [SerializeField] private TMP_Text textoReloj;
        [SerializeField] private TMP_Text textoEstadoMochila;
        [SerializeField] private GameObject panelToastObjeto;
        [SerializeField] private TMP_Text textoToastObjeto;
        [SerializeField] private Color colorRelojNormal = new Color32(249, 245, 222, 255);
        [SerializeField] private Color colorRelojAlerta = new Color32(255, 102, 90, 255);
        [SerializeField] private Color colorMochilaEquipada = new Color32(126, 232, 168, 255);
        [SerializeField] private Color colorMochilaPendiente = new Color32(255, 203, 127, 255);

        [Header("UI · Pausa (Esc)")]
        [SerializeField] private GameObject panelPausa;
        [SerializeField] private Button botonContinuarPausa;
        [SerializeField] private Button botonFinalizarDesdePausa;
        [SerializeField] private Button botonReiniciarDesdePausa;
        [SerializeField] private Button botonMenuDesdePausa;

        [Header("UI · Pantalla de cierre de misión")]
        [SerializeField] private GameObject panelResultado;
        [SerializeField] private TMP_Text textoTituloResultado;
        [SerializeField] private TMP_Text textoDetalleResultado;
        [SerializeField] private Button botonVolverAJugar;
        [SerializeField] private Button botonContinuarEscena2;
        [SerializeField] private Button botonMenuDesdeResultado;

        private Vector3 posicionInicialJugador;
        private Quaternion rotacionInicialJugador;
        private SalidaEmergencia salidaActiva;
        private AudioClip clipAlarmaGenerado;
        private float tiempoRestante;
        private float tiempoTranscurrido;
        private float hastaOcultarToast;
        private bool toastPersistente;
        private int totalUtilesDisponibles;
        private int ultimoConteoUtiles = -1;
        private bool? ultimoEstadoMochila;

        public EstadoPartida Estado { get; private set; } = EstadoPartida.PantallaInicial;
        public SalidaEmergencia SalidaActiva => salidaActiva;
        public float TiempoRestante => tiempoRestante;

        private void Awake()
        {
            ConfiguracionApp.AplicarAudio();
            ResolverReferenciasSiFaltan();
            AsegurarClipAlarma();
            ContarUtilesEscena();

            if (jugador != null)
            {
                posicionInicialJugador = jugador.position;
                rotacionInicialJugador = jugador.rotation;
            }

            if (botonIniciar != null)
                botonIniciar.onClick.AddListener(IniciarPartida);
            if (botonMenuDesdeInicio != null)
                botonMenuDesdeInicio.onClick.AddListener(IrAMenuPrincipal);

            if (botonContinuarPausa != null)
                botonContinuarPausa.onClick.AddListener(ReanudarPartida);
            if (botonFinalizarDesdePausa != null)
                botonFinalizarDesdePausa.onClick.AddListener(IntentarFinalizarPreparacion);
            if (botonReiniciarDesdePausa != null)
                botonReiniciarDesdePausa.onClick.AddListener(ReiniciarPartida);
            if (botonMenuDesdePausa != null)
                botonMenuDesdePausa.onClick.AddListener(IrAMenuPrincipal);

            if (botonVolverAJugar != null)
                botonVolverAJugar.onClick.AddListener(ReiniciarPartida);
            if (botonContinuarEscena2 != null)
                botonContinuarEscena2.onClick.AddListener(CargarEscenaEvacuacion);
            if (botonMenuDesdeResultado != null)
                botonMenuDesdeResultado.onClick.AddListener(IrAMenuPrincipal);
        }

        private void OnDestroy()
        {
            if (clipAlarmaGenerado != null)
                Destroy(clipAlarmaGenerado);
        }

        private void OnEnable()
        {
            if (salidas != null)
            {
                foreach (SalidaEmergencia salida in salidas)
                {
                    if (salida != null)
                        salida.OnJugadorCruzo += AlCruzarSalida;
                }
            }

            if (manosJugador != null)
                manosJugador.OnObjetoGuardado += AlGuardarObjetoEnMochila;
        }

        private void OnDisable()
        {
            if (salidas != null)
            {
                foreach (SalidaEmergencia salida in salidas)
                {
                    if (salida != null)
                        salida.OnJugadorCruzo -= AlCruzarSalida;
                }
            }

            if (manosJugador != null)
                manosJugador.OnObjetoGuardado -= AlGuardarObjetoEnMochila;
        }

        private void Start()
        {
            MostrarPantallaInicial();
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                AlternarPausa();
                return;
            }

            if (Estado != EstadoPartida.EnCurso) return;

            // En Fase 1 (Preparación), pulsar G confirma que la mochila está lista para pasar a Evacuación.
            if (modoSoloPreparacion && Keyboard.current != null && Keyboard.current.gKey.wasPressedThisFrame)
            {
                IntentarFinalizarPreparacion();
                return;
            }

            if (panelToastObjeto != null && panelToastObjeto.activeSelf && !toastPersistente && Time.unscaledTime >= hastaOcultarToast)
                panelToastObjeto.SetActive(false);

            tiempoRestante -= Time.deltaTime;
            tiempoTranscurrido += Time.deltaTime;

            if (tiempoRestante <= 0f)
            {
                tiempoRestante = 0f;
                ActualizarTextoReloj();
                if (modoSoloPreparacion)
                {
                    FinalizarPreparacion("Tiempo de preparación finalizado. Tu mochila fue guardada para la evacuación.");
                }
                else
                {
                    FinalizarPartida(false, "Se agotó el tiempo antes de evacuar la casa.", null);
                }
                return;
            }

            ActualizarTextoReloj();
            ActualizarEstadoMochilaHud();
        }

        public void AlternarPausa()
        {
            if (Estado == EstadoPartida.EnCurso) PausarPartida();
            else if (Estado == EstadoPartida.Pausada) ReanudarPartida();
        }

        public void IniciarPartida()
        {
            if (Estado == EstadoPartida.EnCurso) return;

            Estado = EstadoPartida.EnCurso;
            tiempoRestante = Mathf.Max(10f, duracionSegundos);
            tiempoTranscurrido = 0f;
            toastPersistente = false;
            ultimoEstadoMochila = null;
            ultimoConteoUtiles = -1;

            if (!modoSoloPreparacion)
                SeleccionarSalidaAleatoria();
            else
                DesactivarTodasLasSalidas();

            if (panelInicial != null) panelInicial.SetActive(false);
            if (panelPausa != null) panelPausa.SetActive(false);
            if (panelResultado != null) panelResultado.SetActive(false);
            if (panelToastObjeto != null) panelToastObjeto.SetActive(false);
            if (panelHudReloj != null) panelHudReloj.SetActive(true);

            ActualizarTextoReloj();
            ActualizarEstadoMochilaHud();
            AplicarControlJugador(true);

            // En modo solo preparación no saturamos con sirena; la alarma fuerte suena en la Escena 2 (Evacuación).
            if (!modoSoloPreparacion)
                ReproducirAudios();
        }

        public void IntentarFinalizarPreparacion()
        {
            if (Estado != EstadoPartida.EnCurso && Estado != EstadoPartida.Pausada) return;
            if (!modoSoloPreparacion) return;

            string mensaje = (mochila != null && mochila.Utiles > 0)
                ? "Mochila de Vida guardada y lista. ¡Ahora comienza la evacuación!"
                : "Finalizaste la preparación sin suministros útiles. Puedes continuar a la evacuación o volver a prepararla.";

            FinalizarPreparacion(mensaje);
        }

        public void PausarPartida()
        {
            if (Estado != EstadoPartida.EnCurso) return;

            Estado = EstadoPartida.Pausada;
            AplicarControlJugador(false);
            PausarAudios(true);

            if (panelPausa != null) panelPausa.SetActive(true);
        }

        public void ReanudarPartida()
        {
            if (Estado != EstadoPartida.Pausada) return;

            Estado = EstadoPartida.EnCurso;
            if (panelPausa != null) panelPausa.SetActive(false);

            AplicarControlJugador(true);
            PausarAudios(false);
        }

        public void ReiniciarPartida()
        {
            DetenerAudios();
            DesactivarTodasLasSalidas();

            if (mochila != null)
                mochila.Reiniciar();

            if (objetosEscena != null)
            {
                foreach (ObjetoRecogible obj in objetosEscena)
                {
                    if (obj != null)
                        obj.ReiniciarPosicion();
                }
            }

            RestaurarPosicionJugador();
            EstadoMochilaGlobal.Limpiar();
            Estado = EstadoPartida.PantallaInicial;
            IniciarPartida();
        }

        public void IrAMenuPrincipal()
        {
            DetenerAudios();
            AplicarControlJugador(false);
            if (!string.IsNullOrWhiteSpace(nombreEscenaMenu) && Application.CanStreamedLevelBeLoaded(nombreEscenaMenu))
            {
                SceneManager.LoadScene(nombreEscenaMenu);
            }
            else
            {
                MostrarPantallaInicial();
            }
        }

        private void AlGuardarObjetoEnMochila(ObjetoRecogible objeto, bool esUtil)
        {
            if (objeto == null) return;
            string nombre = string.IsNullOrWhiteSpace(objeto.Nombre) ? objeto.gameObject.name : objeto.Nombre;
            string etiquetaPuntos = esUtil ? "Suministro útil (+10 pts)" : "Distractor (-5 pts)";
            ActualizarEstadoMochilaHud();

            // Si ya reunió todos los útiles en Fase 1, la leyenda de pulsar G/B se mantiene fija sin desaparecer.
            if (modoSoloPreparacion && mochila != null && totalUtilesDisponibles > 0 && mochila.Utiles >= totalUtilesDisponibles)
            {
                string accionFinalizar = DetectorDispositivoVR.EsModoVR ? "el Botón B" : "la tecla G";
                MostrarToast(
                    $"¡Mochila completa! ({mochila.Utiles}/{totalUtilesDisponibles} suministros)\n" +
                    $"<size=86%>Pulsa <b>{accionFinalizar}</b> para finalizar e ir a Evacuación</size>",
                    0f,
                    persistente: true);
                return;
            }

            MostrarToast($"{nombre} se ha agregado a la mochila\n<size=82%>{etiquetaPuntos}</size>", 3.2f, persistente: false);
        }

        private void MostrarToast(string mensaje, float duracion, bool persistente = false)
        {
            if (panelToastObjeto == null || textoToastObjeto == null) return;
            textoToastObjeto.text = mensaje;
            panelToastObjeto.SetActive(true);
            toastPersistente = persistente;
            if (!persistente)
                hastaOcultarToast = Time.unscaledTime + duracion;
        }

        private void MostrarPantallaInicial()
        {
            Estado = EstadoPartida.PantallaInicial;
            tiempoRestante = duracionSegundos;
            tiempoTranscurrido = 0f;

            DetenerAudios();
            DesactivarTodasLasSalidas();
            AplicarControlJugador(false);

            if (panelInicial != null) panelInicial.SetActive(true);
            if (panelPausa != null) panelPausa.SetActive(false);
            if (panelHudReloj != null) panelHudReloj.SetActive(false);
            if (panelToastObjeto != null) panelToastObjeto.SetActive(false);
            if (panelResultado != null) panelResultado.SetActive(false);

            if (textoListaSuministros != null)
                textoListaSuministros.text = ConstruirTextoListaInicial();
        }

        private void AlCruzarSalida(SalidaEmergencia salida)
        {
            if (modoSoloPreparacion || Estado != EstadoPartida.EnCurso || salida != salidaActiva) return;

            bool llevaMochila = mochila != null && mochila.Equipada;
            if (llevaMochila)
                FinalizarPartida(true, "Evacuaste a tiempo por " + salida.NombreSalida + " con tu Mochila de Vida.", salida);
            else
                FinalizarPartida(false, "Cruzaste " + salida.NombreSalida + " sin llevar la mochila equipada.", salida);
        }

        private void FinalizarPreparacion(string motivo)
        {
            Estado = EstadoPartida.Finalizada;
            DetenerAudios();
            AplicarControlJugador(false);

            if (panelPausa != null) panelPausa.SetActive(false);
            if (panelHudReloj != null) panelHudReloj.SetActive(false);
            if (panelToastObjeto != null) panelToastObjeto.SetActive(false);
            if (panelResultado != null) panelResultado.SetActive(true);

            ResultadoEvaluacion evaluacion = EvaluadorMochilaCDMX.Evaluar(mochila, objetosEscena);
            EstadoMochilaGlobal.Guardar(evaluacion, tiempoTranscurrido, "Mochila preparada en casa");

            if (textoTituloResultado != null)
                textoTituloResultado.text = $"FASE 1 COMPLETADA · MOCHILA LISTA ({evaluacion.UtilesGuardados}/{evaluacion.TotalUtilesEscena} útiles)";

            if (textoDetalleResultado != null)
            {
                var sb = new StringBuilder();
                sb.AppendLine(motivo);
                sb.AppendLine();
                sb.AppendLine($"<b>Tiempo de preparación:</b> {tiempoTranscurrido:0.0} s");
                sb.AppendLine($"<b>Objetos útiles empacados:</b> {(evaluacion.GuardadosUtiles.Count > 0 ? string.Join(", ", evaluacion.GuardadosUtiles) : "Ninguno")}");
                sb.AppendLine($"<b>Distractores empacados:</b> {(evaluacion.DistractoresElegidos.Count > 0 ? string.Join(", ", evaluacion.DistractoresElegidos) : "Ninguno")}");
                sb.AppendLine();
                sb.Append("<i>Siguiente paso: En la Escena 2 deberás tomar tu mochila ya preparada y evacuar hacia el punto seguro para obtener tu evaluación final de supervivencia.</i>");
                textoDetalleResultado.text = sb.ToString();
            }

            if (botonContinuarEscena2 != null)
            {
                bool escenaDisponible = !string.IsNullOrWhiteSpace(nombreEscenaEvacuacion) &&
                    Application.CanStreamedLevelBeLoaded(nombreEscenaEvacuacion);
                botonContinuarEscena2.gameObject.SetActive(escenaDisponible);
            }
        }

        private void FinalizarPartida(bool victoria, string motivo, SalidaEmergencia salidaUsada)
        {
            Estado = EstadoPartida.Finalizada;
            DetenerAudios();
            AplicarControlJugador(false);

            if (panelPausa != null) panelPausa.SetActive(false);
            if (panelHudReloj != null) panelHudReloj.SetActive(false);
            if (panelToastObjeto != null) panelToastObjeto.SetActive(false);
            if (panelResultado != null) panelResultado.SetActive(true);

            ResultadoEvaluacion evaluacion = EvaluadorMochilaCDMX.Evaluar(mochila, objetosEscena);
            if (victoria)
            {
                string nombreSalida = salidaUsada != null ? salidaUsada.NombreSalida : "Salida de emergencia";
                EstadoMochilaGlobal.Guardar(evaluacion, tiempoTranscurrido, nombreSalida);
            }

            if (textoTituloResultado != null)
            {
                textoTituloResultado.text = victoria
                    ? $"ÉXITO · {evaluacion.Puntos} puntos ({evaluacion.PorcentajeEfectividad:0}% efectividad)"
                    : $"DERROTA · {evaluacion.Puntos} puntos";
            }

            if (textoDetalleResultado != null)
                textoDetalleResultado.text = ConstruirResumenFinal(motivo, evaluacion);

            if (botonContinuarEscena2 != null)
            {
                bool habilitarEscena2 = victoria && !string.IsNullOrWhiteSpace(nombreEscenaEvacuacion) &&
                    Application.CanStreamedLevelBeLoaded(nombreEscenaEvacuacion);
                botonContinuarEscena2.gameObject.SetActive(habilitarEscena2);
            }
        }

        private void CargarEscenaEvacuacion()
        {
            if (string.IsNullOrWhiteSpace(nombreEscenaEvacuacion)) return;
            SceneManager.LoadScene(nombreEscenaEvacuacion);
        }

        private void SeleccionarSalidaAleatoria()
        {
            DesactivarTodasLasSalidas();
            if (salidas == null || salidas.Length == 0) return;

            List<SalidaEmergencia> validas = new List<SalidaEmergencia>();
            foreach (SalidaEmergencia s in salidas)
            {
                if (s != null) validas.Add(s);
            }
            if (validas.Count == 0) return;

            int indice = Random.Range(0, validas.Count);
            salidaActiva = validas[indice];
            salidaActiva.EstablecerActiva(true);
        }

        private void DesactivarTodasLasSalidas()
        {
            salidaActiva = null;
            if (salidas == null) return;
            foreach (SalidaEmergencia s in salidas)
            {
                if (s != null) s.EstablecerActiva(false);
            }
        }

        private void ActualizarTextoReloj()
        {
            if (textoReloj == null) return;
            int totalSeg = Mathf.CeilToInt(tiempoRestante);
            int minutos = totalSeg / 60;
            int segundos = totalSeg % 60;
            textoReloj.text = $"{minutos:00}:{segundos:00}";
            textoReloj.color = tiempoRestante <= umbralAlertaSegundos ? colorRelojAlerta : colorRelojNormal;
        }

        private void ActualizarEstadoMochilaHud()
        {
            if (textoEstadoMochila == null || mochila == null) return;
            if (ultimoEstadoMochila == mochila.Equipada && ultimoConteoUtiles == mochila.Utiles) return;

            ultimoEstadoMochila = mochila.Equipada;
            ultimoConteoUtiles = mochila.Utiles;

            if (modoSoloPreparacion)
            {
                string teclaConfirmar = DetectorDispositivoVR.EsModoVR ? "B" : "G";
                bool completa = totalUtilesDisponibles > 0 && mochila.Utiles >= totalUtilesDisponibles;
                textoEstadoMochila.text = completa
                    ? $"✓ ¡Completa ({mochila.Utiles}/{totalUtilesDisponibles})! Pulsa {teclaConfirmar} para finalizar"
                    : $"Útiles: {mochila.Utiles}/{totalUtilesDisponibles}  ·  Pulsa {teclaConfirmar} al terminar";
                textoEstadoMochila.color = mochila.Utiles > 0 ? colorMochilaEquipada : colorMochilaPendiente;
            }
            else
            {
                textoEstadoMochila.text = mochila.Equipada
                    ? "Mochila equipada · Busca la señal verde"
                    : "Mochila sin equipar (E para cargar)";
                textoEstadoMochila.color = mochila.Equipada ? colorMochilaEquipada : colorMochilaPendiente;
            }
        }

        private void AplicarControlJugador(bool activo)
        {
            bool esVR = DetectorDispositivoVR.EsModoVR;
            if (movimientoJugador != null) movimientoJugador.enabled = activo && !esVR;
            if (manosJugador != null) manosJugador.enabled = activo;
            if (cursorPrimeraPersona != null) cursorPrimeraPersona.enabled = activo && !esVR;

            if (!esVR)
            {
                Cursor.lockState = activo ? CursorLockMode.Locked : CursorLockMode.None;
                Cursor.visible = !activo;
            }
        }

        private void RestaurarPosicionJugador()
        {
            if (jugador == null) return;
            if (characterController != null) characterController.enabled = false;
            jugador.SetPositionAndRotation(posicionInicialJugador, rotacionInicialJugador);
            if (characterController != null) characterController.enabled = true;
        }

        private void ReproducirAudios()
        {
            if (alarma3D != null && alarma3D.clip != null && !alarma3D.isPlaying)
                alarma3D.Play();
            if (audioAmbientalExterior != null && audioAmbientalExterior.clip != null && !audioAmbientalExterior.isPlaying)
                audioAmbientalExterior.Play();
        }

        private void PausarAudios(bool pausar)
        {
            if (alarma3D != null)
            {
                if (pausar) alarma3D.Pause();
                else alarma3D.UnPause();
            }
            if (audioAmbientalExterior != null)
            {
                if (pausar) audioAmbientalExterior.Pause();
                else audioAmbientalExterior.UnPause();
            }
        }

        private void DetenerAudios()
        {
            if (alarma3D != null && alarma3D.isPlaying) alarma3D.Stop();
            if (audioAmbientalExterior != null && audioAmbientalExterior.isPlaying) audioAmbientalExterior.Stop();
        }

        private void AsegurarClipAlarma()
        {
            if (alarma3D == null || alarma3D.clip != null) return;

            const int sampleRate = 22050;
            const float duracion = 1.2f;
            int muestras = Mathf.RoundToInt(sampleRate * duracion);
            float[] datos = new float[muestras];

            for (int i = 0; i < muestras; i++)
            {
                float t = i / (float)sampleRate;
                bool pulsoActivo = (t % 0.6f) < 0.34f;
                if (!pulsoActivo) continue;

                float env = Mathf.Sin(((t % 0.6f) / 0.34f) * Mathf.PI);
                float freq = t < 0.6f ? 880f : 660f;
                datos[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.22f * env;
            }

            clipAlarmaGenerado = AudioClip.Create("AlarmaEmergencia_Auto", muestras, 1, sampleRate, false);
            clipAlarmaGenerado.SetData(datos, 0);
            alarma3D.clip = clipAlarmaGenerado;
            alarma3D.loop = true;
        }

        private void ContarUtilesEscena()
        {
            totalUtilesDisponibles = 0;
            if (objetosEscena == null) return;
            foreach (ObjetoRecogible obj in objetosEscena)
            {
                if (obj != null && obj.EsUtil) totalUtilesDisponibles++;
            }
        }

        private void ResolverReferenciasSiFaltan()
        {
            if (mochila == null)
                mochila = FindFirstObjectByType<Mochila>();
            if (manosJugador == null)
                manosJugador = FindFirstObjectByType<ManosJugador>();
            if (movimientoJugador == null)
                movimientoJugador = FindFirstObjectByType<Script_Moves>();
            if (cursorPrimeraPersona == null)
                cursorPrimeraPersona = FindFirstObjectByType<CursorPrimeraPersona>();
            if (jugador == null && movimientoJugador != null)
                jugador = movimientoJugador.transform;
            if (characterController == null && jugador != null)
                characterController = jugador.GetComponent<CharacterController>();
            if (salidas == null || salidas.Length == 0)
                salidas = FindObjectsByType<SalidaEmergencia>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (objetosEscena == null || objetosEscena.Length == 0)
                objetosEscena = FindObjectsByType<ObjetoRecogible>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        }

        private string ConstruirTextoListaInicial()
        {
            var sb = new StringBuilder();
            if (modoSoloPreparacion)
            {
                sb.AppendLine("<b>Fase 1 · Preparación de la Mochila de Vida (SGIRPC CDMX · 72 h)</b>");
                sb.AppendLine("Explora los cuatro cuartos de la casa (sala, cocina, recámara y baño), guarda los suministros esenciales en la mochila y pulsa <b>G</b> (o <b>B</b> en VR) cuando termines para pasar a la Evacuación.");
            }
            else
            {
                sb.AppendLine("<b>Mochila de Vida (Guía SGIRPC CDMX · 72 horas)</b>");
                sb.AppendLine("Reúne los suministros esenciales, equípate la mochila y busca la salida verde antes de que termine el reloj.");
            }
            sb.AppendLine();

            if (objetosEscena != null && objetosEscena.Length > 0)
            {
                sb.AppendLine("<b>Suministros esenciales por encontrar en la casa:</b>");
                var nombres = new List<string>();
                foreach (ObjetoRecogible obj in objetosEscena)
                {
                    if (obj != null && obj.EsUtil)
                        nombres.Add(obj.Nombre);
                }
                sb.AppendLine("• " + string.Join("  ·  ", nombres));
            }
            else
            {
                foreach (string linea in EvaluadorMochilaCDMX.ListaOficialResumen)
                    sb.AppendLine("• " + linea);
            }

            sb.AppendLine();
            sb.Append(DetectorDispositivoVR.EsModoVR
                ? "<i>Controles VR: Joystick Izq caminar · Joystick Der girar · Mantener Gatillo para agarrar y soltar sobre mochila · A cargar mochila · B finalizar</i>"
                : "<i>Controles PC: WASD caminar · Mantén Clic Izq para agarrar y suelta sobre la mochila para guardar · E cargar mochila · G finalizar · Esc pausa</i>");
            return sb.ToString();
        }

        private string ConstruirResumenFinal(string motivo, ResultadoEvaluacion ev)
        {
            var sb = new StringBuilder();
            sb.AppendLine(motivo);
            sb.AppendLine();
            sb.AppendLine($"<b>Tiempo transcurrido:</b> {tiempoTranscurrido:0.0} s");
            sb.AppendLine($"<b>Puntaje final:</b> {ev.Puntos} pts  (Útiles: {ev.UtilesGuardados}/{ev.TotalUtilesEscena} · Distractores: {ev.DistractoresGuardados})");
            sb.AppendLine($"<b>Efectividad SGIRPC CDMX:</b> {ev.PorcentajeEfectividad:0}% — <i>{ev.NivelPreparacion}</i>");
            sb.AppendLine();
            sb.AppendLine("<b>Guardados útiles (+10 c/u):</b> " +
                (ev.GuardadosUtiles.Count > 0 ? string.Join(", ", ev.GuardadosUtiles) : "Ninguno"));
            sb.AppendLine("<b>Suministros olvidados:</b> " +
                (ev.OlvidadosUtiles.Count > 0 ? string.Join(", ", ev.OlvidadosUtiles) : "Ninguno"));
            sb.AppendLine("<b>Distractores (-5 c/u):</b> " +
                (ev.DistractoresElegidos.Count > 0 ? string.Join(", ", ev.DistractoresElegidos) : "Ninguno"));
            sb.AppendLine();
            sb.Append($"<i>{ev.RecomendacionOficial}</i>");
            return sb.ToString();
        }
    }
}
