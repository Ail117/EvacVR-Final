using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EvacVR.EditorTools
{
    /// <summary>
    /// Constructor integral del flujo completo de EvacVR en Unity 6.6:
    /// - Escena 0: EvacVR_MenuInicio (Menú principal + Ajustes + Tutorial adaptativo PC/VR)
    /// - Escena 1: EvacVR_Casa (Fase 1 · Preparación de Mochila + 8 suministros CDMX con brillo respirante)
    /// - Escena 2: EvacVR_Evacuacion (Fase 2 · Tomar mochila lista y evacuar + Porcentaje de efectividad)
    /// </summary>
    public static class ConfigurarPartidaEvacVR
    {
        private const string RutaMenu = "Assets/Scenes/EvacVR_MenuInicio.unity";
        private const string RutaCasa = "Assets/Scenes/EvacVR_Casa.unity";
        private const string RutaEvacuacion = "Assets/Scenes/EvacVR_Evacuacion.unity";

        private const string NombreRaiz = "Ciclo de Partida EvacVR";
        private const string RutaCarpetaMateriales = "Assets/Materials";
        private const string RutaMaterialSenal = "Assets/Materials/SenalVerde.mat";

        // Paleta profesional de emergencia (alto contraste, legible en PC y VR)
        private static readonly Color FondoOscuro = new Color32(13, 21, 26, 255);
        private static readonly Color FondoPanel = new Color32(20, 32, 39, 242);
        private static readonly Color FondoTarjeta = new Color32(28, 44, 54, 245);
        private static readonly Color Papel = new Color32(246, 243, 228, 255);
        private static readonly Color TextoSecundario = new Color32(182, 198, 206, 255);
        private static readonly Color Acento = new Color32(255, 198, 92, 255);
        private static readonly Color VerdeBoton = new Color32(36, 146, 94, 255);
        private static readonly Color AzulBoton = new Color32(42, 104, 158, 255);
        private static readonly Color RojoBoton = new Color32(166, 54, 54, 255);
        private static readonly Color GrisBoton = new Color32(66, 82, 92, 255);
        private static readonly Color FondoToast = new Color32(24, 96, 64, 242);

        [MenuItem("EvacVR/Construir proyecto completo (Menú + Casa + Evacuación)")]
        public static void ConstruirTodo()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("EvacVR", "Detén Play antes de construir las escenas.", "Entendido");
                return;
            }

            ConstruirEscenaMenuInicio();
            ConfigurarEscenaCasa();
            ConstruirEscenaEvacuacion();
            ActualizarBuildSettings();

            EditorSceneManager.OpenScene(RutaMenu, OpenSceneMode.Single);
            EditorUtility.DisplayDialog(
                "EvacVR · Construcción completada",
                "Se crearon y configuraron las 3 escenas en Build Settings:\n\n" +
                "0. EvacVR_MenuInicio (Menú principal + Ajustes + Tutorial PC/VR)\n" +
                "1. EvacVR_Casa (Preparación de Mochila con 9 útiles CDMX distribuidos)\n" +
                "2. EvacVR_Evacuacion (Tomar mochila lista y evacuar hacia Zona Segura)\n\n" +
                "Ya estás en EvacVR_MenuInicio. ¡Pulsa Play para probar todo el recorrido!",
                "Entendido");
        }

        [MenuItem("EvacVR/Configurar ciclo de partida (UI y Salidas)")]
        public static void Configurar()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("EvacVR", "Detén Play antes de configurar el ciclo de partida.", "Entendido");
                return;
            }
            ConfigurarEscenaCasa();
        }

        // =========================================================================
        // ESCENA 0: MENÚ DE INICIO
        // =========================================================================
        private static void ConstruirEscenaMenuInicio()
        {
            Scene escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camObj = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camObj.tag = "MainCamera";
            var cam = camObj.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = FondoOscuro;

            AsegurarEventSystem();

            var controladorObj = new GameObject("MenuInicioController");
            var menu = controladorObj.AddComponent<MenuInicioController>();

            var canvasObj = CrearCanvas("Canvas_MenuInicio", controladorObj.transform, 10);

            // Fondo estilizado con barra superior de acento
            RectTransform fondo = CrearRect("Fondo", canvasObj.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            fondo.gameObject.AddComponent<Image>().color = FondoOscuro;
            RectTransform barraSuperior = CrearRect("BarraAcento", fondo, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -4), new Vector2(0, 8));
            barraSuperior.gameObject.AddComponent<Image>().color = Acento;

            // --- PANEL PRINCIPAL ---
            RectTransform panelPrincipal = CrearPanel("Panel_Principal", canvasObj.transform, new Vector2(780, 520), FondoPanel);
            CrearTexto("Subtitulo", panelPrincipal, "EVACVR  ·  PROTECCIÓN CIVIL CDMX", 16, Acento, TextAlignmentOptions.Center, new Vector2(0, 200), new Vector2(700, 30));
            CrearTexto("Titulo", panelPrincipal, "Simulador de Preparación y\nEvacuación en Emergencia", 36, Papel, TextAlignmentOptions.Center, new Vector2(0, 128), new Vector2(720, 96));

            TMP_Text badgeDispositivo = CrearTexto("Badge_Dispositivo", panelPrincipal, "Dispositivo detectado: PC · Teclado y Mouse", 16, TextoSecundario, TextAlignmentOptions.Center, new Vector2(0, 54), new Vector2(640, 32));

            Button btnNueva = CrearBoton("Boton_NuevaPartida", panelPrincipal, "Nueva partida", VerdeBoton, new Vector2(0, -20), new Vector2(320, 56));
            Button btnAjustes = CrearBoton("Boton_Ajustes", panelPrincipal, "Ajustes", AzulBoton, new Vector2(0, -92), new Vector2(320, 54));
            Button btnSalir = CrearBoton("Boton_Salir", panelPrincipal, "Salir", RojoBoton, new Vector2(0, -164), new Vector2(320, 52));

            CrearTexto("Pie", panelPrincipal, "Compatible con PC (Teclado y Mouse) y VR (Meta Quest 3S / Mandos Touch)", 14, TextoSecundario, TextAlignmentOptions.Center, new Vector2(0, -228), new Vector2(720, 26));

            // --- PANEL AJUSTES ---
            RectTransform panelAjustes = CrearPanel("Panel_Ajustes", canvasObj.transform, new Vector2(860, 580), FondoPanel);
            CrearTexto("Titulo_Ajustes", panelAjustes, "Ajustes e Información", 30, Acento, TextAlignmentOptions.Center, new Vector2(0, 240), new Vector2(780, 46));

            Button tabAudio = CrearBoton("Tab_Audio", panelAjustes, "Audio", AzulBoton, new Vector2(-240, 182), new Vector2(210, 42));
            Button tabControles = CrearBoton("Tab_Controles", panelAjustes, "Controles (PC / VR)", AzulBoton, new Vector2(0, 182), new Vector2(230, 42));
            Button tabAcerca = CrearBoton("Tab_AcercaDe", panelAjustes, "Acerca de", AzulBoton, new Vector2(240, 182), new Vector2(210, 42));

            // Contenido 1: Audio
            RectTransform contAudio = CrearPanel("Contenido_Audio", panelAjustes, new Vector2(760, 330), FondoTarjeta);
            contAudio.anchoredPosition = new Vector2(0, -18);
            CrearTexto("Sub_Audio", contAudio, "Configuración de Sonido", 24, Acento, TextAlignmentOptions.Center, new Vector2(0, 118), new Vector2(680, 40));
            Toggle toggleSonido = CrearToggle("Toggle_Sonido", contAudio, "Sonido activado", new Vector2(0, 46));
            TMP_Text txtVolumen = CrearTexto("Texto_Volumen", contAudio, "Volumen general: 85%", 20, Papel, TextAlignmentOptions.Center, new Vector2(0, -14), new Vector2(600, 34));
            Slider sliderVol = CrearSlider("Slider_Volumen", contAudio, new Vector2(0, -68), new Vector2(460, 28));

            // Contenido 2: Controles (adaptativo PC / VR)
            RectTransform contControles = CrearPanel("Contenido_Controles", panelAjustes, new Vector2(760, 330), FondoTarjeta);
            contControles.anchoredPosition = new Vector2(0, -18);
            TMP_Text txtModoActual = CrearTexto("Modo_Actual", contControles, "Mostrando controles PC", 16, Acento, TextAlignmentOptions.Left, new Vector2(-110, 134), new Vector2(480, 30));
            Button btnCambiarVista = CrearBoton("Boton_AlternarVista", contControles, "Ver PC / VR", GrisBoton, new Vector2(252, 134), new Vector2(180, 34));
            TMP_Text txtTutorial = CrearTexto("Texto_Tutorial", contControles, "", 17, Papel, TextAlignmentOptions.TopLeft, new Vector2(0, -18), new Vector2(700, 260));
            contControles.gameObject.SetActive(false);

            // Contenido 3: Acerca de
            RectTransform contAcerca = CrearPanel("Contenido_AcercaDe", panelAjustes, new Vector2(760, 330), FondoTarjeta);
            contAcerca.anchoredPosition = new Vector2(0, -18);
            TMP_Text txtAcerca = CrearTexto("Texto_AcercaDe", contAcerca, "", 18, Papel, TextAlignmentOptions.TopLeft, new Vector2(0, 0), new Vector2(700, 290));
            contAcerca.gameObject.SetActive(false);

            Button btnVolverMenu = CrearBoton("Boton_VolverMenu", panelAjustes, "Volver al menú principal", VerdeBoton, new Vector2(0, -238), new Vector2(300, 48));
            panelAjustes.gameObject.SetActive(false);

            // Conectar SerializedObject de MenuInicioController
            var so = new SerializedObject(menu);
            so.FindProperty("panelPrincipal").objectReferenceValue = panelPrincipal.gameObject;
            so.FindProperty("panelAjustes").objectReferenceValue = panelAjustes.gameObject;
            so.FindProperty("botonNuevaPartida").objectReferenceValue = btnNueva;
            so.FindProperty("botonAjustes").objectReferenceValue = btnAjustes;
            so.FindProperty("botonSalir").objectReferenceValue = btnSalir;
            so.FindProperty("textoDispositivoDetectado").objectReferenceValue = badgeDispositivo;
            so.FindProperty("tabAudio").objectReferenceValue = tabAudio;
            so.FindProperty("tabControles").objectReferenceValue = tabControles;
            so.FindProperty("tabAcercaDe").objectReferenceValue = tabAcerca;
            so.FindProperty("botonVolverMenu").objectReferenceValue = btnVolverMenu;
            so.FindProperty("contenidoAudio").objectReferenceValue = contAudio.gameObject;
            so.FindProperty("contenidoControles").objectReferenceValue = contControles.gameObject;
            so.FindProperty("contenidoAcercaDe").objectReferenceValue = contAcerca.gameObject;
            so.FindProperty("toggleSonidoActivo").objectReferenceValue = toggleSonido;
            so.FindProperty("sliderVolumen").objectReferenceValue = sliderVol;
            so.FindProperty("textoValorVolumen").objectReferenceValue = txtVolumen;
            so.FindProperty("textoTutorialControles").objectReferenceValue = txtTutorial;
            so.FindProperty("textoModoTutorialActual").objectReferenceValue = txtModoActual;
            so.FindProperty("botonCambiarVistaControles").objectReferenceValue = btnCambiarVista;
            so.FindProperty("textoAcercaDe").objectReferenceValue = txtAcerca;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(escena, RutaMenu);
            Debug.Log("EvacVR: Escena 0 (EvacVR_MenuInicio) creada y guardada.");
        }

        // =========================================================================
        // ESCENA 1: CASA (FASE 1 · PREPARACIÓN DE MOCHILA)
        // =========================================================================
        private static void ConfigurarEscenaCasa()
        {
            Scene escena = EditorSceneManager.OpenScene(RutaCasa, OpenSceneMode.Single);

            // Eliminar ciclo anterior para regenerar limpiamente con todas las mejoras
            foreach (GameObject go in escena.GetRootGameObjects())
            {
                if (go.name == NombreRaiz)
                {
                    Object.DestroyImmediate(go);
                    break;
                }
            }

            AsegurarEventSystem();
            Material matSenal = ObtenerOCrearMaterialSenal();

            // Asegurar soporte VR nativo en Player y generar los 8+ suministros nuevos distribuidos en los 4 cuartos
            ManosJugador manos = Object.FindFirstObjectByType<ManosJugador>();
            Camera camaraJugador = manos != null ? manos.GetComponentInChildren<Camera>() : Camera.main;
            if (manos != null)
            {
                if (manos.GetComponent<ControladorVRNativo>() == null)
                    manos.gameObject.AddComponent<ControladorVRNativo>();

                InputActionReference accionAgarrar = AssetDatabase.LoadAssetAtPath<InputActionReference>(
                    "Packages/mx.escom.evacvr.mochila/Input/Agarrar.asset");
                if (camaraJugador != null && accionAgarrar != null)
                    GeneradorSuministrosEvacVR.GenerarEnEscena(manos, camaraJugador, accionAgarrar);
            }

            var raiz = new GameObject(NombreRaiz);
            var controlador = raiz.AddComponent<ControladorPartida>();

            // Alarma 3D
            var objAlarma = new GameObject("Alarma 3D");
            objAlarma.transform.SetParent(raiz.transform, false);
            objAlarma.transform.position = new Vector3(0f, 2.4f, 0f);
            var alarmaAudio = objAlarma.AddComponent<AudioSource>();
            alarmaAudio.playOnAwake = false;
            alarmaAudio.loop = true;
            alarmaAudio.spatialBlend = 1f;
            alarmaAudio.minDistance = 1.5f;
            alarmaAudio.maxDistance = 18f;

            // Salidas de emergencia alineadas a dinteles (listas por si se usa modo combinado)
            Vector3 posPrincipal = BuscarPosicionPuerta("Dintel Salida principal", new Vector3(-2.45f, 1.1f, -4f));
            Vector3 posPatio = BuscarPosicionPuerta("Dintel Salida al patio", new Vector3(3.08f, 1.1f, 4f));
            SalidaEmergencia salidaPrincipal = CrearSalida(raiz.transform, "Salida_PuertaPrincipal", "Puerta principal", posPrincipal, matSenal);
            SalidaEmergencia salidaPatio = CrearSalida(raiz.transform, "Salida_Patio", "Salida al patio", posPatio, matSenal);

            // Canvas principal de partida
            GameObject canvasObj = CrearCanvas("Canvas_CicloPartida", raiz.transform, 20);

            // Panel Inicial de Misión 1
            RectTransform panelInicial = CrearPanel("Panel_Inicial", canvasObj.transform, new Vector2(820, 540), FondoPanel);
            CrearTexto("Titulo_Inicial", panelInicial, "Fase 1 · Preparar Mochila de Vida", 32, Acento, TextAlignmentOptions.Center, new Vector2(0, 224), new Vector2(760, 48));
            TMP_Text textoLista = CrearTexto("Lista_Suministros", panelInicial, "", 18, Papel, TextAlignmentOptions.TopLeft, new Vector2(0, 18), new Vector2(740, 330));
            Button botonIniciar = CrearBoton("Boton_Iniciar", panelInicial, "Comenzar preparación", VerdeBoton, new Vector2(130, -214), new Vector2(290, 52));
            Button botonMenuInicio = CrearBoton("Boton_MenuInicio", panelInicial, "Menú principal", GrisBoton, new Vector2(-175, -214), new Vector2(230, 52));

            // HUD Reloj + Progreso de útiles (arriba derecha)
            RectTransform panelReloj = CrearRect("HUD_Reloj", canvasObj.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-185, -56), new Vector2(330, 78));
            var imgReloj = panelReloj.gameObject.AddComponent<Image>();
            imgReloj.color = FondoPanel;
            imgReloj.raycastTarget = false;
            TMP_Text textoReloj = CrearTexto("Texto_Reloj", panelReloj, "02:00", 30, Papel, TextAlignmentOptions.Center, new Vector2(0, 14), new Vector2(310, 38));
            TMP_Text textoEstadoMochila = CrearTexto("Texto_EstadoMochila", panelReloj, "Útiles: 0/9 · Pulsa G al terminar", 14, Acento, TextAlignmentOptions.Center, new Vector2(0, -22), new Vector2(316, 26));

            // Toast informativo destacado al agregar objeto a la mochila (centro superior)
            RectTransform panelToast = CrearRect("Toast_ObjetoGuardado", canvasObj.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -64), new Vector2(560, 72));
            var imgToast = panelToast.gameObject.AddComponent<Image>();
            imgToast.color = FondoToast;
            imgToast.raycastTarget = false;
            TMP_Text textoToast = CrearTexto("Texto_Toast", panelToast, "", 20, Papel, TextAlignmentOptions.Center, Vector2.zero, new Vector2(536, 62));
            panelToast.gameObject.SetActive(false);

            // Panel Pausa (Esc)
            RectTransform panelPausa = CrearPanel("Panel_Pausa", canvasObj.transform, new Vector2(460, 360), FondoPanel);
            CrearTexto("Titulo_Pausa", panelPausa, "Simulación en pausa", 28, Acento, TextAlignmentOptions.Center, new Vector2(0, 132), new Vector2(420, 44));
            Button botonContinuar = CrearBoton("Boton_Continuar", panelPausa, "Continuar", VerdeBoton, new Vector2(0, 62), new Vector2(300, 46));
            Button botonFinPausa = CrearBoton("Boton_FinalizarPrep", panelPausa, "Terminar y pasar a Evacuación", AzulBoton, new Vector2(0, 2), new Vector2(300, 46));
            Button botonReiniciarPausa = CrearBoton("Boton_ReiniciarPausa", panelPausa, "Reiniciar preparación", GrisBoton, new Vector2(0, -58), new Vector2(300, 46));
            Button botonMenuPausa = CrearBoton("Boton_MenuPausa", panelPausa, "Menú principal", RojoBoton, new Vector2(0, -118), new Vector2(300, 46));
            panelPausa.gameObject.SetActive(false);

            // Panel Cierre de Fase 1
            RectTransform panelResultado = CrearPanel("Panel_Resultado", canvasObj.transform, new Vector2(840, 560), FondoPanel);
            TMP_Text textoTituloRes = CrearTexto("Titulo_Resultado", panelResultado, "FASE 1 COMPLETADA", 28, Acento, TextAlignmentOptions.Center, new Vector2(0, 226), new Vector2(780, 52));
            TMP_Text textoDetalleRes = CrearTexto("Detalle_Resultado", panelResultado, "", 19, Papel, TextAlignmentOptions.TopLeft, new Vector2(0, 22), new Vector2(760, 330));
            Button botonEscena2 = CrearBoton("Boton_Escena2", panelResultado, "Continuar a Evacuación →", VerdeBoton, new Vector2(180, -218), new Vector2(310, 52));
            Button botonReiniciar = CrearBoton("Boton_VolverAJugar", panelResultado, "Repetir Fase 1", AzulBoton, new Vector2(-120, -218), new Vector2(210, 52));
            Button botonMenuRes = CrearBoton("Boton_MenuResultado", panelResultado, "Menú", GrisBoton, new Vector2(-315, -218), new Vector2(130, 52));

            // Conectar ControladorPartida
            var so = new SerializedObject(controlador);
            so.FindProperty("modoSoloPreparacion").boolValue = true;
            so.FindProperty("duracionSegundos").floatValue = 120f;
            so.FindProperty("alarma3D").objectReferenceValue = alarmaAudio;

            SerializedProperty propSalidas = so.FindProperty("salidas");
            propSalidas.arraySize = 2;
            propSalidas.GetArrayElementAtIndex(0).objectReferenceValue = salidaPrincipal;
            propSalidas.GetArrayElementAtIndex(1).objectReferenceValue = salidaPatio;

            so.FindProperty("panelInicial").objectReferenceValue = panelInicial.gameObject;
            so.FindProperty("textoListaSuministros").objectReferenceValue = textoLista;
            so.FindProperty("botonIniciar").objectReferenceValue = botonIniciar;
            so.FindProperty("botonMenuDesdeInicio").objectReferenceValue = botonMenuInicio;

            so.FindProperty("panelHudReloj").objectReferenceValue = panelReloj.gameObject;
            so.FindProperty("textoReloj").objectReferenceValue = textoReloj;
            so.FindProperty("textoEstadoMochila").objectReferenceValue = textoEstadoMochila;
            so.FindProperty("panelToastObjeto").objectReferenceValue = panelToast.gameObject;
            so.FindProperty("textoToastObjeto").objectReferenceValue = textoToast;

            so.FindProperty("panelPausa").objectReferenceValue = panelPausa.gameObject;
            so.FindProperty("botonContinuarPausa").objectReferenceValue = botonContinuar;
            so.FindProperty("botonFinalizarDesdePausa").objectReferenceValue = botonFinPausa;
            so.FindProperty("botonReiniciarDesdePausa").objectReferenceValue = botonReiniciarPausa;
            so.FindProperty("botonMenuDesdePausa").objectReferenceValue = botonMenuPausa;

            so.FindProperty("panelResultado").objectReferenceValue = panelResultado.gameObject;
            so.FindProperty("textoTituloResultado").objectReferenceValue = textoTituloRes;
            so.FindProperty("textoDetalleResultado").objectReferenceValue = textoDetalleRes;
            so.FindProperty("botonVolverAJugar").objectReferenceValue = botonReiniciar;
            so.FindProperty("botonContinuarEscena2").objectReferenceValue = botonEscena2;
            so.FindProperty("botonMenuDesdeResultado").objectReferenceValue = botonMenuRes;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Asegurar ResaltadoIluminado (respiración constante) en todos los ObjetoRecogible de la escena
            ObjetoRecogible[] objetos = Object.FindObjectsByType<ObjetoRecogible>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (ObjetoRecogible obj in objetos)
            {
                if (obj.GetComponent<ResaltadoIluminado>() == null)
                    obj.gameObject.AddComponent<ResaltadoIluminado>();
            }

            EditorSceneManager.SaveScene(escena, RutaCasa);
            Debug.Log($"EvacVR: Escena 1 (EvacVR_Casa) actualizada con {objetos.Length} objetos recolectables y ciclo de Fase 1.");
        }

        // =========================================================================
        // ESCENA 2: EVACUACIÓN EN LA MISMA CASA (TOMAR MOCHILA REAL Y SALIR POR CAMINO VERDE)
        // =========================================================================
        private static void ConstruirEscenaEvacuacion()
        {
            // Partimos de la propia escena de la casa para conservar el mismo entorno, diseño y Mochila 3D real.
            Scene escena = EditorSceneManager.OpenScene(RutaCasa, OpenSceneMode.Single);
            if (!EditorSceneManager.SaveScene(escena, RutaEvacuacion))
            {
                Debug.LogError("EvacVR: No se pudo guardar la copia de la casa en " + RutaEvacuacion);
                return;
            }
            escena = EditorSceneManager.OpenScene(RutaEvacuacion, OpenSceneMode.Single);

            // 1. Quitar el controlador de Fase 1 (Ciclo de Partida EvacVR)
            foreach (GameObject go in escena.GetRootGameObjects())
            {
                if (go.name == NombreRaiz || go.name == "Controlador_Evacuacion")
                    Object.DestroyImmediate(go);
            }

            // 2. Quitar los objetos sueltos ya recolectados (conservando muebles, casa y la Mochila 3D real en la mesa)
            ObjetoRecogible[] sueltos = Object.FindObjectsByType<ObjetoRecogible>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (ObjetoRecogible obj in sueltos)
            {
                if (obj != null) Object.DestroyImmediate(obj.gameObject);
            }

            // 3. Ocultar el viejo contador de "0 puntos" de Fase 1 para mostrar el resumen real en el HUD de Fase 2
            IndicacionesPC indicadorViejo = Object.FindFirstObjectByType<IndicacionesPC>();
            if (indicadorViejo != null)
                indicadorViejo.gameObject.SetActive(false);

            // 4. Atenuar ligeramente las luces cálidas de la casa para resaltar los caminos y salidas verdes de emergencia
            foreach (Light luzCasa in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (luzCasa.type == LightType.Point)
                    luzCasa.intensity *= 0.65f;
            }

            AsegurarEventSystem();
            Material matSenal = ObtenerOCrearMaterialSenal();
            Material matCaminoVerde = ObtenerOCrearMaterialCaminoVerde();

            // 5. Localizar Player, Mochila 3D real y componentes existentes de la casa
            Mochila mochilaReal = Object.FindFirstObjectByType<Mochila>();
            ManosJugador manosReales = Object.FindFirstObjectByType<ManosJugador>();
            Script_Moves movesReales = Object.FindFirstObjectByType<Script_Moves>();
            CursorPrimeraPersona cursorReal = Object.FindFirstObjectByType<CursorPrimeraPersona>();
            ControladorVRNativo vrReal = Object.FindFirstObjectByType<ControladorVRNativo>();

            if (mochilaReal != null && mochilaReal.GetComponent<ResaltadoIluminado>() == null)
                mochilaReal.gameObject.AddComponent<ResaltadoIluminado>();

            var raizEvac = new GameObject("Controlador_Evacuacion");
            var ctrl2 = raizEvac.AddComponent<ControladorEvacuacionEscena2>();

            // Alarma 3D de emergencia dentro de la casa
            var alarmaObj = new GameObject("Alarma_Emergencia_3D");
            alarmaObj.transform.SetParent(raizEvac.transform, false);
            alarmaObj.transform.position = new Vector3(0f, 2.4f, 0f);
            var alarma2 = alarmaObj.AddComponent<AudioSource>();
            alarma2.playOnAwake = false;
            alarma2.loop = true;
            alarma2.spatialBlend = 0.65f;
            alarma2.minDistance = 2.0f;
            alarma2.maxDistance = 20f;
            alarma2.volume = 0.55f;

            // 6. Ambas salidas de la casa activas e iluminadas en verde
            Vector3 posPrincipal = BuscarPosicionPuerta("Dintel Salida principal", new Vector3(-2.45f, 1.1f, -4f));
            Vector3 posPatio = BuscarPosicionPuerta("Dintel Salida al patio", new Vector3(3.08f, 1.1f, 4f));

            SalidaEmergencia salidaPrincipal = CrearSalida(raizEvac.transform, "Salida_PuertaPrincipal", "Puerta principal", posPrincipal, matSenal);
            SalidaEmergencia salidaPatio = CrearSalida(raizEvac.transform, "Salida_Patio", "Salida al patio", posPatio, matSenal);

            // Potenciar señal verde y luz en ambas puertas
            PotenciarSalidaEvacuacion(salidaPrincipal);
            PotenciarSalidaEvacuacion(salidaPatio);

            // 7. Caminos verdes iluminados en el piso hacia AMBAS salidas de la casa
            var caminos = new GameObject("Caminos_Verdes_Evacuacion");
            caminos.transform.SetParent(raizEvac.transform, false);

            // Ruta 1: Desde la mesa de la sala hacia la Puerta Principal
            CrearTramoCaminoVerde(caminos.transform, "RutaPrincipal_1",
                new Vector3(-2.15f, 0.02f, -1.05f), new Vector3(posPrincipal.x, 0.02f, posPrincipal.z + 0.15f), matCaminoVerde);
            CrearLuzPuntual(caminos.transform, "LuzCamino_Principal",
                new Vector3(-2.35f, 0.55f, -2.55f), new Color(0.15f, 1f, 0.42f), 4.8f, 1.8f);

            // Ruta 2: Desde la sala -> paso a cocina (0.55, 2.32) -> Salida al patio (3.08, 4.0)
            Vector3 posPasoCocina = BuscarPosicionPuerta("Dintel Paso a cocina", new Vector3(0.55f, 1.1f, 2.32f));
            Vector3 puntoSalaNorte = new Vector3(-1.35f, 0.02f, 0.65f);
            Vector3 puntoAntesCocina = new Vector3(-0.35f, 0.02f, posPasoCocina.z);
            Vector3 puntoCentroCocina = new Vector3(2.25f, 0.02f, posPasoCocina.z);
            Vector3 puntoPuertaPatio = new Vector3(posPatio.x, 0.02f, posPatio.z - 0.15f);

            CrearTramoCaminoVerde(caminos.transform, "RutaPatio_1", puntoSalaNorte, puntoAntesCocina, matCaminoVerde);
            CrearTramoCaminoVerde(caminos.transform, "RutaPatio_2", puntoAntesCocina, puntoCentroCocina, matCaminoVerde);
            CrearTramoCaminoVerde(caminos.transform, "RutaPatio_3", puntoCentroCocina, puntoPuertaPatio, matCaminoVerde);

            CrearLuzPuntual(caminos.transform, "LuzCamino_PasoCocina",
                new Vector3(posPasoCocina.x, 0.55f, posPasoCocina.z), new Color(0.15f, 1f, 0.42f), 4.8f, 1.8f);
            CrearLuzPuntual(caminos.transform, "LuzCamino_Patio",
                new Vector3(2.65f, 0.55f, 3.15f), new Color(0.15f, 1f, 0.42f), 5.0f, 2.0f);

            // 8. Canvas UI de Fase 2 (HUD claro, Pausa y Reporte Final)
            GameObject canvasObj = CrearCanvas("Canvas_Evacuacion", raizEvac.transform, 20);

            RectTransform hud = CrearRect("HUD_Evacuacion", canvasObj.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -54), new Vector2(840, 86));
            var imgHud = hud.gameObject.AddComponent<Image>();
            imgHud.color = FondoPanel;
            imgHud.raycastTarget = false;
            TMP_Text txtObj = CrearTexto("Texto_Objetivo", hud, "Toma tu Mochila de Vida en la mesa (tecla E) y evacua por una salida verde", 19, Acento, TextAlignmentOptions.MidlineLeft, new Vector2(-78, 14), new Vector2(640, 34));
            TMP_Text txtResMoch = CrearTexto("Texto_ResumenMochila", hud, "Mochila de Vida lista sobre la mesa de la sala", 15, TextoSecundario, TextAlignmentOptions.MidlineLeft, new Vector2(-78, -20), new Vector2(640, 26));
            TMP_Text txtRel = CrearTexto("Texto_Reloj", hud, "01:05", 32, Papel, TextAlignmentOptions.MidlineRight, new Vector2(320, 0), new Vector2(150, 62));

            // Panel Pausa
            RectTransform panelPausa = CrearPanel("Panel_Pausa", canvasObj.transform, new Vector2(440, 260), FondoPanel);
            CrearTexto("Titulo_Pausa", panelPausa, "Evacuación en pausa", 28, Acento, TextAlignmentOptions.Center, new Vector2(0, 76), new Vector2(400, 44));
            Button btnContPausa = CrearBoton("Boton_Continuar", panelPausa, "Continuar evacuación", VerdeBoton, new Vector2(0, 8), new Vector2(280, 48));
            Button btnMenuPausa = CrearBoton("Boton_MenuPausa", panelPausa, "Menú principal", RojoBoton, new Vector2(0, -58), new Vector2(280, 48));
            panelPausa.gameObject.SetActive(false);

            // Reporte Final con tiempo, efectividad y mensajes
            RectTransform panelFinal = CrearPanel("Panel_Final", canvasObj.transform, new Vector2(840, 580), FondoPanel);
            TMP_Text txtTitFinal = CrearTexto("Titulo_Final", panelFinal, "EVACUACIÓN EXITOSA", 30, Acento, TextAlignmentOptions.Center, new Vector2(0, 236), new Vector2(780, 50));
            TMP_Text txtRepFinal = CrearTexto("Reporte_Final", panelFinal, "", 19, Papel, TextAlignmentOptions.TopLeft, new Vector2(0, 18), new Vector2(760, 355));
            Button btnJugar = CrearBoton("Boton_VolverAJugar", panelFinal, "Volver a jugar (Fase 1)", VerdeBoton, new Vector2(-160, -226), new Vector2(280, 52));
            Button btnMenuFinal = CrearBoton("Boton_MenuPrincipal", panelFinal, "Menú principal", AzulBoton, new Vector2(160, -226), new Vector2(280, 52));
            panelFinal.gameObject.SetActive(false);

            // 9. Conectar ControladorEvacuacionEscena2 con la casa real y ambas salidas
            var so2 = new SerializedObject(ctrl2);
            so2.FindProperty("mochilaEscena2").objectReferenceValue = mochilaReal;
            so2.FindProperty("jugador").objectReferenceValue = movesReales != null ? movesReales.transform : null;
            SerializedProperty propSalidas = so2.FindProperty("salidasEvacuacion");
            propSalidas.arraySize = 2;
            propSalidas.GetArrayElementAtIndex(0).objectReferenceValue = salidaPrincipal;
            propSalidas.GetArrayElementAtIndex(1).objectReferenceValue = salidaPatio;
            so2.FindProperty("movimientoJugador").objectReferenceValue = movesReales;
            so2.FindProperty("manosJugador").objectReferenceValue = manosReales;
            so2.FindProperty("cursorPrimeraPersona").objectReferenceValue = cursorReal;
            so2.FindProperty("alarmaEmergencia").objectReferenceValue = alarma2;
            so2.FindProperty("panelHud").objectReferenceValue = hud.gameObject;
            so2.FindProperty("textoObjetivoHud").objectReferenceValue = txtObj;
            so2.FindProperty("textoRelojHud").objectReferenceValue = txtRel;
            so2.FindProperty("textoResumenMochilaHud").objectReferenceValue = txtResMoch;
            so2.FindProperty("panelPausa").objectReferenceValue = panelPausa.gameObject;
            so2.FindProperty("botonContinuarPausa").objectReferenceValue = btnContPausa;
            so2.FindProperty("botonMenuDesdePausa").objectReferenceValue = btnMenuPausa;
            so2.FindProperty("panelFinal").objectReferenceValue = panelFinal.gameObject;
            so2.FindProperty("textoTituloFinal").objectReferenceValue = txtTitFinal;
            so2.FindProperty("textoReporteFinal").objectReferenceValue = txtRepFinal;
            so2.FindProperty("botonVolverAJugar").objectReferenceValue = btnJugar;
            so2.FindProperty("botonMenuPrincipal").objectReferenceValue = btnMenuFinal;
            so2.ApplyModifiedPropertiesWithoutUndo();

            if (vrReal != null)
            {
                var soVr = new SerializedObject(vrReal);
                soVr.FindProperty("controladorPartida").objectReferenceValue = null;
                soVr.FindProperty("controladorEscena2").objectReferenceValue = ctrl2;
                soVr.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.SaveScene(escena, RutaEvacuacion);
            Debug.Log("EvacVR: Escena 2 (EvacVR_Evacuacion) generada sobre la misma casa con la Mochila 3D real y caminos verdes a ambas salidas.");
        }

        private static void PotenciarSalidaEvacuacion(SalidaEmergencia salida)
        {
            if (salida == null) return;
            Transform senal = salida.transform.Find("SenalVerde");
            if (senal != null)
            {
                senal.localPosition = new Vector3(0f, 1.25f, 0f);
                senal.localScale = new Vector3(0.95f, 0.28f, 0.12f);
                Light luz = senal.GetComponentInChildren<Light>();
                if (luz != null)
                {
                    luz.range = 8.5f;
                    luz.intensity = 3.8f;
                }
            }
        }

        private static void CrearTramoCaminoVerde(Transform padre, string nombre, Vector3 inicio, Vector3 fin, Material mat)
        {
            Vector3 delta = fin - inicio;
            float distancia = delta.magnitude;
            if (distancia < 0.1f) return;

            var tramo = new GameObject(nombre);
            tramo.transform.SetParent(padre, false);

            // Franja guía continua en el piso (sin collider)
            var franja = GameObject.CreatePrimitive(PrimitiveType.Cube);
            franja.name = "FranjaVerde";
            franja.transform.SetParent(tramo.transform, false);
            franja.transform.position = (inicio + fin) * 0.5f;
            franja.transform.rotation = Quaternion.LookRotation(delta.normalized, Vector3.up);
            franja.transform.localScale = new Vector3(0.24f, 0.012f, distancia);
            Object.DestroyImmediate(franja.GetComponent<Collider>());
            franja.GetComponent<Renderer>().sharedMaterial = mat;

            // Balizas transversales luminosas cada 0.85 m para dar sensación direccional clara
            int pasos = Mathf.Max(2, Mathf.FloorToInt(distancia / 0.85f));
            for (int i = 1; i <= pasos; i++)
            {
                float t = i / (float)(pasos + 1);
                var baliza = GameObject.CreatePrimitive(PrimitiveType.Cube);
                baliza.name = "Baliza_" + i;
                baliza.transform.SetParent(tramo.transform, false);
                baliza.transform.position = Vector3.Lerp(inicio, fin, t) + Vector3.up * 0.006f;
                baliza.transform.rotation = Quaternion.LookRotation(delta.normalized, Vector3.up);
                baliza.transform.localScale = new Vector3(0.46f, 0.016f, 0.11f);
                Object.DestroyImmediate(baliza.GetComponent<Collider>());
                baliza.GetComponent<Renderer>().sharedMaterial = mat;
            }
        }

        private static Material ObtenerOCrearMaterialCaminoVerde()
        {
            if (!AssetDatabase.IsValidFolder(RutaCarpetaMateriales))
                AssetDatabase.CreateFolder("Assets", "Materials");

            string ruta = $"{RutaCarpetaMateriales}/CaminoVerde.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (mat != null) return mat;

            Shader shader = Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit");
            mat = new Material(shader);
            mat.color = new Color(0.12f, 0.95f, 0.42f, 1f);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", new Color(0.15f, 1f, 0.45f) * 1.9f);
            }
            AssetDatabase.CreateAsset(mat, ruta);
            AssetDatabase.SaveAssets();
            return mat;
        }

        private static void ActualizarBuildSettings()
        {
            var escenas = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(RutaMenu, true),
                new EditorBuildSettingsScene(RutaCasa, true),
                new EditorBuildSettingsScene(RutaEvacuacion, true)
            };
            EditorBuildSettings.scenes = escenas.ToArray();
            Debug.Log("EvacVR: Build Settings actualizados -> [0] Menú Inicio, [1] Casa (Preparación), [2] Evacuación.");
        }

        // =========================================================================
        // UTILIDADES DE ESCENA Y UI
        // =========================================================================
        private static Vector3 BuscarPosicionPuerta(string nombreDintel, Vector3 respaldo)
        {
            GameObject dintel = GameObject.Find(nombreDintel);
            if (dintel == null) return respaldo;
            Vector3 p = dintel.transform.position;
            return new Vector3(p.x, 1.1f, p.z);
        }

        private static Material ObtenerOCrearMaterialSenal()
        {
            Material existente = AssetDatabase.LoadAssetAtPath<Material>(RutaMaterialSenal);
            if (existente != null) return existente;

            if (!AssetDatabase.IsValidFolder(RutaCarpetaMateriales))
                AssetDatabase.CreateFolder("Assets", "Materials");

            Shader shader = Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit");
            var mat = new Material(shader);
            mat.color = new Color(0.1f, 0.92f, 0.35f, 1f);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", new Color(0.1f, 1f, 0.35f) * 1.6f);
            }

            AssetDatabase.CreateAsset(mat, RutaMaterialSenal);
            AssetDatabase.SaveAssets();
            return mat;
        }

        private static Material ObtenerMaterialBasico(string nombre, Color color)
        {
            if (!AssetDatabase.IsValidFolder(RutaCarpetaMateriales))
                AssetDatabase.CreateFolder("Assets", "Materials");

            string ruta = $"{RutaCarpetaMateriales}/{nombre}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (mat != null) return mat;

            Shader shader = Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit");
            mat = new Material(shader);
            mat.color = color;
            AssetDatabase.CreateAsset(mat, ruta);
            return mat;
        }

        private static void AsegurarEventSystem()
        {
            EventSystem existente = Object.FindFirstObjectByType<EventSystem>();
            GameObject go;
            if (existente == null)
            {
                go = new GameObject("EventSystem", typeof(EventSystem));
            }
            else
            {
                go = existente.gameObject;
                StandaloneInputModule viejo = go.GetComponent<StandaloneInputModule>();
                if (viejo != null) Object.DestroyImmediate(viejo);
            }

            InputSystemUIInputModule uiModule = go.GetComponent<InputSystemUIInputModule>();
            if (uiModule == null)
                uiModule = go.AddComponent<InputSystemUIInputModule>();

            uiModule.AssignDefaultActions();
        }

        private static void CrearBloque(Transform padre, string nombre, Vector3 pos, Vector3 escala, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nombre;
            go.transform.SetParent(padre, false);
            go.transform.position = pos;
            go.transform.localScale = escala;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void CrearSiluetaZombie(Transform padre, string nombre, Vector3 pos, Material mat)
        {
            var raiz = new GameObject(nombre);
            raiz.transform.SetParent(padre, false);
            raiz.transform.position = pos;
            var torso = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            torso.transform.SetParent(raiz.transform, false);
            torso.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            torso.transform.localScale = new Vector3(0.55f, 0.85f, 0.45f);
            torso.GetComponent<Renderer>().sharedMaterial = mat;
            var cabeza = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            cabeza.transform.SetParent(raiz.transform, false);
            cabeza.transform.localPosition = new Vector3(0f, 1.85f, 0.08f);
            cabeza.transform.localScale = Vector3.one * 0.36f;
            cabeza.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void CrearLuzPuntual(Transform padre, string nombre, Vector3 pos, Color color, float rango, float intensidad)
        {
            var go = new GameObject(nombre, typeof(Light));
            go.transform.SetParent(padre, false);
            go.transform.position = pos;
            var l = go.GetComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.range = rango;
            l.intensity = intensidad;
        }

        private static SalidaEmergencia CrearSalida(Transform padre, string nombreObj, string etiqueta, Vector3 posicion, Material matSenal)
        {
            var go = new GameObject(nombreObj);
            go.transform.SetParent(padre, false);
            go.transform.position = posicion;

            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(1.4f, 2.2f, 0.9f);

            var senal = GameObject.CreatePrimitive(PrimitiveType.Cube);
            senal.name = "SenalVerde";
            senal.transform.SetParent(go.transform, false);
            senal.transform.localPosition = new Vector3(0f, 1.15f, 0f);
            senal.transform.localScale = new Vector3(0.55f, 0.22f, 0.08f);
            Object.DestroyImmediate(senal.GetComponent<Collider>());

            var renderer = senal.GetComponent<Renderer>();
            if (renderer != null && matSenal != null)
                renderer.sharedMaterial = matSenal;

            var luzObj = new GameObject("LuzVerde");
            luzObj.transform.SetParent(senal.transform, false);
            luzObj.transform.localPosition = new Vector3(0f, -0.25f, 0f);
            var luz = luzObj.AddComponent<Light>();
            luz.type = LightType.Point;
            luz.color = new Color(0.15f, 1f, 0.4f);
            luz.range = 6.5f;
            luz.intensity = 2.6f;

            var salida = go.AddComponent<SalidaEmergencia>();
            var so = new SerializedObject(salida);
            so.FindProperty("nombreSalida").stringValue = etiqueta;
            so.FindProperty("senalVerde").objectReferenceValue = senal;
            so.FindProperty("luzSenal").objectReferenceValue = luz;
            so.ApplyModifiedPropertiesWithoutUndo();

            return salida;
        }

        private static GameObject CrearCanvas(string nombre, Transform padre, int orden)
        {
            var canvasObj = new GameObject(nombre, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObj.transform.SetParent(padre, false);
            var canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = orden;
            var scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.5f;
            return canvasObj;
        }

        private static RectTransform CrearRect(string nombre, Transform padre, Vector2 anclaMin, Vector2 anclaMax, Vector2 pos, Vector2 tam)
        {
            var go = new GameObject(nombre, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(padre, false);
            rt.anchorMin = anclaMin;
            rt.anchorMax = anclaMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = tam;
            return rt;
        }

        private static RectTransform CrearPanel(string nombre, Transform padre, Vector2 tam, Color color)
        {
            RectTransform rt = CrearRect(nombre, padre, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, tam);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return rt;
        }

        private static TMP_Text CrearTexto(string nombre, Transform padre, string valor, float tamFuente, Color color, TextAlignmentOptions alineacion, Vector2 pos, Vector2 tam)
        {
            RectTransform rt = CrearRect(nombre, padre, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, tam);
            var txt = rt.gameObject.AddComponent<TextMeshProUGUI>();
            txt.text = valor;
            txt.fontSize = tamFuente;
            txt.color = color;
            txt.alignment = alineacion;
            txt.textWrappingMode = TextWrappingModes.Normal;
            if (TMP_Settings.defaultFontAsset != null)
                txt.font = TMP_Settings.defaultFontAsset;
            return txt;
        }

        private static Button CrearBoton(string nombre, Transform padre, string etiqueta, Color colorFondo, Vector2 pos, Vector2 tam)
        {
            RectTransform rt = CrearRect(nombre, padre, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, tam);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = colorFondo;
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            CrearTexto("Texto", rt, etiqueta, 20, Papel, TextAlignmentOptions.Center, Vector2.zero, tam);
            return btn;
        }

        private static Toggle CrearToggle(string nombre, Transform padre, string etiqueta, Vector2 pos)
        {
            RectTransform rt = CrearRect(nombre, padre, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(260, 36));
            var toggle = rt.gameObject.AddComponent<Toggle>();

            RectTransform bg = CrearRect("Background", rt, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(18, 0), new Vector2(28, 28));
            var bgImg = bg.gameObject.AddComponent<Image>();
            bgImg.color = GrisBoton;

            RectTransform check = CrearRect("Checkmark", bg, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(18, 18));
            var checkImg = check.gameObject.AddComponent<Image>();
            checkImg.color = VerdeBoton;

            CrearTexto("Label", rt, etiqueta, 20, Papel, TextAlignmentOptions.MidlineLeft, new Vector2(24, 0), new Vector2(210, 34));

            toggle.targetGraphic = bgImg;
            toggle.graphic = checkImg;
            toggle.isOn = true;
            return toggle;
        }

        private static Slider CrearSlider(string nombre, Transform padre, Vector2 pos, Vector2 tam)
        {
            RectTransform rt = CrearRect(nombre, padre, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, tam);
            var slider = rt.gameObject.AddComponent<Slider>();

            RectTransform bg = CrearRect("Background", rt, new Vector2(0, 0.25f), new Vector2(1, 0.75f), Vector2.zero, Vector2.zero);
            bg.gameObject.AddComponent<Image>().color = GrisBoton;

            RectTransform fillArea = CrearRect("Fill Area", rt, new Vector2(0, 0.25f), new Vector2(1, 0.75f), Vector2.zero, new Vector2(-10, 0));
            RectTransform fill = CrearRect("Fill", fillArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            fill.gameObject.AddComponent<Image>().color = VerdeBoton;

            RectTransform handleArea = CrearRect("Handle Slide Area", rt, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-20, 0));
            RectTransform handle = CrearRect("Handle", handleArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22, 28));
            var handleImg = handle.gameObject.AddComponent<Image>();
            handleImg.color = Acento;

            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handleImg;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0.85f;
            return slider;
        }
    }
}
