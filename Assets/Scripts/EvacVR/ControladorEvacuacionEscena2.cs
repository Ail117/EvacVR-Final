using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EvacVR
{
    /// <summary>
    /// Controlador de la Escena 2 (EvacVR_Evacuacion · Fase 2: Evacuación en la misma casa).
    /// Conserva la casa real, la mochila 3D preparada sobre la mesa y ambas salidas de la casa
    /// iluminadas con luz y camino verde. El jugador toma su mochila con E (o A en VR) y evacua
    /// por cualquiera de las 2 salidas para recibir su reporte final de efectividad.
    /// </summary>
    public sealed class ControladorEvacuacionEscena2 : MonoBehaviour
    {
        [Header("Referencias de la casa y jugador")]
        [SerializeField] private Mochila mochilaEscena2;
        [SerializeField] private Transform jugador;
        [SerializeField] private SalidaEmergencia[] salidasEvacuacion;
        [SerializeField] private Script_Moves movimientoJugador;
        [SerializeField] private ManosJugador manosJugador;
        [SerializeField] private CursorPrimeraPersona cursorPrimeraPersona;
        [SerializeField] private AudioSource alarmaEmergencia;

        [Header("Configuración")]
        [SerializeField] private float tiempoLimiteEvacuacion = 65f;
        [SerializeField] private string nombreEscenaCasa = "EvacVR_Casa";
        [SerializeField] private string nombreEscenaMenu = "EvacVR_MenuInicio";

        [Header("UI · HUD")]
        [SerializeField] private GameObject panelHud;
        [SerializeField] private TMP_Text textoObjetivoHud;
        [SerializeField] private TMP_Text textoRelojHud;
        [SerializeField] private TMP_Text textoResumenMochilaHud;

        [Header("UI · Pausa")]
        [SerializeField] private GameObject panelPausa;
        [SerializeField] private Button botonContinuarPausa;
        [SerializeField] private Button botonMenuDesdePausa;

        [Header("UI · Reporte final")]
        [SerializeField] private GameObject panelFinal;
        [SerializeField] private GameObject fondoDerrota;
        [SerializeField] private TMP_Text textoTituloFinal;
        [SerializeField] private TMP_Text textoReporteFinal;
        [SerializeField] private Button botonVolverAJugar;
        [SerializeField] private Button botonMenuPrincipal;

        private float tiempoRestante;
        private float tiempoTranscurrido;
        private float hastaAvisoSinMochila;
        private bool pausada;
        private bool finalizada;

        private void Awake()
        {
            ConfiguracionApp.AplicarAudio();
            ResolverReferenciasSiFaltan();

            if (botonContinuarPausa != null) botonContinuarPausa.onClick.AddListener(Reanudar);
            if (botonMenuDesdePausa != null) botonMenuDesdePausa.onClick.AddListener(IrAMenuPrincipal);
            if (botonVolverAJugar != null) botonVolverAJugar.onClick.AddListener(VolverACasa);
            if (botonMenuPrincipal != null) botonMenuPrincipal.onClick.AddListener(IrAMenuPrincipal);

        }

        private void OnEnable()
        {
            if (salidasEvacuacion == null) return;
            foreach (SalidaEmergencia salida in salidasEvacuacion)
            {
                if (salida == null) continue;
                salida.OnJugadorCruzo += AlLlegarASalida;
            }
        }

        private void OnDisable()
        {
            if (salidasEvacuacion == null) return;
            foreach (SalidaEmergencia salida in salidasEvacuacion)
            {
                if (salida == null) continue;
                salida.OnJugadorCruzo -= AlLlegarASalida;
            }
        }

        private void Start()
        {
            tiempoRestante = tiempoLimiteEvacuacion;
            tiempoTranscurrido = 0f;
            finalizada = false;
            pausada = false;

            if (panelFinal != null) panelFinal.SetActive(false);
            if (panelPausa != null) panelPausa.SetActive(false);
            if (panelHud != null) panelHud.SetActive(true);

            // Seleccionar una salida segura al iniciar la evacuación
            if (salidasEvacuacion != null && salidasEvacuacion.Length > 0)
            {
                int salidaSegura = Random.Range(0, salidasEvacuacion.Length);

                for (int i = 0; i < salidasEvacuacion.Length; i++)
                {
                    if (salidasEvacuacion[i] != null)
                    {
                        salidasEvacuacion[i].EstablecerActiva(i == salidaSegura);
                    }
                }
            }

            ActualizarResumenMochilaHud();
            AplicarControlJugador(true);

            if (alarmaEmergencia != null && alarmaEmergencia.clip != null)
                alarmaEmergencia.Play();

            ActualizarObjetivoHud();
        }

        private void Update()
        {
            if (finalizada) return;

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (pausada) Reanudar();
                else Pausar();
                return;
            }

            if (pausada) return;

            tiempoRestante -= Time.deltaTime;
            tiempoTranscurrido += Time.deltaTime;

            if (textoRelojHud != null)
            {
                int seg = Mathf.CeilToInt(Mathf.Max(0f, tiempoRestante));
                textoRelojHud.text = $"{seg / 60:00}:{seg % 60:00}";
                textoRelojHud.color = tiempoRestante <= 15f
                    ? new Color32(255, 102, 90, 255)
                    : new Color32(249, 245, 222, 255);
            }

            ActualizarObjetivoHud();

            if (tiempoRestante <= 0f)
                FinalizarEvacuacion(false, "Se agotó el tiempo antes de evacuar la casa.", null);
        }

        public void JugadorAtrapado()
        {
            if (pausada || finalizada) return;

            FinalizarEvacuacion(false, "Un zombi te atrapó durante la evacuación.", null);
        }

        public void EquiparMochilaLista()
        {
            if (manosJugador != null)
                manosJugador.UsarMochilaExterno();
        }

        private bool TieneMochilaEquipada()
        {
            return mochilaEscena2 != null && mochilaEscena2.Equipada;
        }

        private void ActualizarResumenMochilaHud()
        {
            if (textoResumenMochilaHud == null) return;
            SnapshotMochila snap = EstadoMochilaGlobal.UltimoSnapshot;
            if (snap != null && snap.Evaluacion != null)
            {
                ResultadoEvaluacion ev = snap.Evaluacion;
                textoResumenMochilaHud.text =
                    $"Mochila preparada: {ev.UtilesGuardados}/{ev.TotalUtilesEscena} útiles · {ev.Puntos} pts";
            }
            else
            {
                textoResumenMochilaHud.text = "Mochila de Vida lista sobre la mesa de la sala";
            }
        }


        private void ActualizarObjetivoHud()
        {
            if (textoObjetivoHud == null) return;
            if (Time.unscaledTime < hastaAvisoSinMochila) return;

            bool tieneMochila = TieneMochilaEquipada();
            string tecla = DetectorDispositivoVR.EsModoVR ? "Botón A" : "tecla E";

            textoObjetivoHud.text = tieneMochila
                ? "Mochila equipada. Sigue el camino verde y evita los peligros."
                : $"Recoge tu Mochila de Vida ({tecla}) y sigue el camino verde.";

            textoObjetivoHud.color = tieneMochila
                ? new Color32(126, 232, 168, 255)
                : new Color32(255, 203, 127, 255);
        }



        private void AlLlegarASalida(SalidaEmergencia salida)
        {
            if (finalizada || pausada || salida == null)
                return;

            if (!TieneMochilaEquipada())
            {
                if (textoObjetivoHud != null)
                {
                    textoObjetivoHud.text =
                        "¡Olvidaste tu Mochila de Vida! Regresa por ella antes de salir.";

                    textoObjetivoHud.color =
                        new Color32(255, 102, 90, 255);

                    hastaAvisoSinMochila = Time.unscaledTime + 2.8f;
                }

                return;
            }

            string nombreSalida = salida.NombreSalida;

            if (salida.Activa)
            {
                FinalizarEvacuacion(
                    true,
                    $"¡Evacuaste con éxito por {nombreSalida} sin sufrir daños!",
                    salida
                );
            }
            else
            {
                FinalizarEvacuacion(
                    true,
                    $"¡Ups! Lograste escapar por {nombreSalida}, pero sufriste daños al elegir una ruta peligrosa.",
                    salida
                );
            }
        }


        private void Pausar()
        {
            pausada = true;
            AplicarControlJugador(false);
            if (alarmaEmergencia != null) alarmaEmergencia.Pause();
            if (panelPausa != null) panelPausa.SetActive(true);
        }

        private void Reanudar()
        {
            pausada = false;
            if (panelPausa != null) panelPausa.SetActive(false);
            AplicarControlJugador(true);
            if (alarmaEmergencia != null) alarmaEmergencia.UnPause();
        }

        private void FinalizarEvacuacion(bool exito, string mensaje, SalidaEmergencia salidaUsada)
        {
            finalizada = true;
            bool victoriaParcial =
                exito && salidaUsada != null && !salidaUsada.Activa;

            int supervivencia = 0;

            if (exito)
            {
                if (victoriaParcial)
                    supervivencia = Random.Range(50, 71);
                else
                    supervivencia = 100;
            }
            if (fondoDerrota != null)
                fondoDerrota.SetActive(!exito);

            if (alarmaEmergencia != null && alarmaEmergencia.isPlaying)
                alarmaEmergencia.Stop();

            AplicarControlJugador(false);

            if (panelHud != null) panelHud.SetActive(false);
            if (panelPausa != null) panelPausa.SetActive(false);
            if (panelFinal != null) panelFinal.SetActive(true);

            SnapshotMochila snap = EstadoMochilaGlobal.UltimoSnapshot;
            if (textoTituloFinal != null)
            {
                string ef = snap != null && snap.Evaluacion != null
                    ? $"{snap.Evaluacion.PorcentajeEfectividad:0}% efectividad"
                    : "Misión completada";
                if (victoriaParcial)
                    textoTituloFinal.text = "VICTORIA PARCIAL · Salida peligrosa";
                else if (exito)
                    textoTituloFinal.text = $"EVACUACIÓN EXITOSA · {ef}";
                else
                    textoTituloFinal.text = "EVACUACIÓN FALLIDA";
            }

            if (textoReporteFinal != null)
            {
                var sb = new StringBuilder();
                sb.AppendLine(mensaje);
                sb.AppendLine();

                sb.AppendLine($"<b>Índice de supervivencia (simulado):</b> {supervivencia}%");

                if (victoriaParcial)
                {
                    sb.AppendLine("<b>Condición:</b> Herido");
                    sb.AppendLine("Debías seguir el camino verde y evitar las salidas rojas.");
                }
                else if (exito)
                {
                    sb.AppendLine("<b>Condición:</b> Sin daños");
                }

                sb.AppendLine();

                if (snap != null && snap.Evaluacion != null)
                {
                    ResultadoEvaluacion ev = snap.Evaluacion;
                    sb.AppendLine($"<b>Efectividad SGIRPC CDMX (72 h):</b> {ev.PorcentajeEfectividad:0}% — <i>{ev.NivelPreparacion}</i>");
                    sb.AppendLine($"<b>Puntaje de mochila:</b> {ev.Puntos} pts  (Útiles: {ev.UtilesGuardados}/{ev.TotalUtilesEscena} · Distractores: {ev.DistractoresGuardados})");
                    sb.AppendLine($"<b>Tiempo de preparación:</b> {snap.TiempoPreparacionSegundos:0.0} s  ·  <b>Tiempo de evacuación:</b> {tiempoTranscurrido:0.0} s");
                    if (salidaUsada != null)
                        sb.AppendLine($"<b>Ruta de salida:</b> {salidaUsada.NombreSalida}");
                    sb.AppendLine();
                    sb.AppendLine("<b>Suministros llevados:</b> " +
                        (ev.GuardadosUtiles.Count > 0 ? string.Join(", ", ev.GuardadosUtiles) : "Ninguno"));
                    sb.AppendLine("<b>Suministros olvidados:</b> " +
                        (ev.OlvidadosUtiles.Count > 0 ? string.Join(", ", ev.OlvidadosUtiles) : "Ninguno"));
                    sb.AppendLine("<b>Distractores empacados:</b> " +
                        (ev.DistractoresElegidos.Count > 0 ? string.Join(", ", ev.DistractoresElegidos) : "Ninguno"));
                    sb.AppendLine();
                    sb.Append($"<i>{ev.RecomendacionOficial}</i>");
                }
                else
                {
                    sb.AppendLine($"<b>Tiempo de evacuación:</b> {tiempoTranscurrido:0.0} s");
                    sb.Append("Inicia desde Nueva Partida (Fase 1 · Preparación) para evaluar el contenido exacto de tu mochila.");
                }

                textoReporteFinal.text = sb.ToString();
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

        private void ResolverReferenciasSiFaltan()
        {
            if (mochilaEscena2 == null)
                mochilaEscena2 = FindFirstObjectByType<Mochila>();
            if (manosJugador == null)
                manosJugador = FindFirstObjectByType<ManosJugador>();
            if (movimientoJugador == null)
                movimientoJugador = FindFirstObjectByType<Script_Moves>();
            if (cursorPrimeraPersona == null)
                cursorPrimeraPersona = FindFirstObjectByType<CursorPrimeraPersona>();
            if (jugador == null && movimientoJugador != null)
                jugador = movimientoJugador.transform;
            if (salidasEvacuacion == null || salidasEvacuacion.Length == 0)
                salidasEvacuacion = FindObjectsByType<SalidaEmergencia>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        }

        private void VolverACasa()
        {
            EstadoMochilaGlobal.Limpiar();
            SceneManager.LoadScene(nombreEscenaCasa);
        }

        private void IrAMenuPrincipal()
        {
            EstadoMochilaGlobal.Limpiar();
            SceneManager.LoadScene(nombreEscenaMenu);
        }
    }
}
