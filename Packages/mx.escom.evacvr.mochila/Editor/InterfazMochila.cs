using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static EvacVR.Editor.PrepararMochila;

namespace EvacVR.Editor
{
    internal static class InterfazMochila
    {
        private static readonly Color Fondo = new Color32(28, 42, 46, 236);
        private static readonly Color Papel = new Color32(249, 245, 222, 255);
        private static readonly Color Acento = new Color32(255, 203, 127, 255);

        private static RectTransform Rect(string nombre, Transform padre, Vector2 ancla, Vector2 pivote, Vector2 pos, Vector2 tam)
        {
            var rect = (RectTransform)new GameObject(nombre, typeof(RectTransform)).transform;
            rect.SetParent(padre, false);
            rect.anchorMin = rect.anchorMax = ancla;
            rect.pivot = pivote;
            rect.sizeDelta = tam;
            rect.anchoredPosition = pos;
            return rect;
        }

        private static void ColorPlano(RectTransform rect, Color color)
        {
            var fondo = rect.gameObject.AddComponent<Image>();
            fondo.color = color;
            fondo.raycastTarget = false;
        }

        private static TextMeshProUGUI Texto(RectTransform rect, string valor, int tam,
            Color color, TextAlignmentOptions alineacion)
        {
            var texto = rect.gameObject.AddComponent<TextMeshProUGUI>();
            texto.font = TMP_Settings.defaultFontAsset;
            texto.fontSize = tam;
            texto.alignment = alineacion;
            texto.color = color;
            texto.text = valor;
            texto.raycastTarget = false;
            return texto;
        }

        internal static Canvas Aviso(Transform padre, float altura, string valor, Camera camara)
        {
            var centro = new Vector2(0.5f, 0.5f);
            var raiz = Rect("Aviso de proximidad", padre, centro, centro, Vector2.zero, new Vector2(236, 48));
            var canvas = raiz.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = camara;
            raiz.localScale = Vector3.one * 0.0021f;
            raiz.localPosition = new Vector3(0f, altura, 0f);
            ColorPlano(Rect("Fondo", raiz, centro, centro, Vector2.zero, raiz.sizeDelta), Fondo);
            Texto(Rect("Texto", raiz, centro, centro, Vector2.zero, raiz.sizeDelta), valor, 25, Papel, TextAlignmentOptions.Center);
            return canvas;
        }

        internal static void Pantalla(Transform padre, ManosJugador manos)
        {
            var centro = new Vector2(0.5f, 0.5f);
            var esquina = new Vector2(0f, 1f);
            var abajo = new Vector2(0.5f, 0f);
            var raiz = (RectTransform)new GameObject("Interfaz de mochila", typeof(RectTransform)).transform;
            raiz.SetParent(padre, false);
            var canvas = raiz.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var escala = raiz.gameObject.AddComponent<CanvasScaler>();
            escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            escala.referenceResolution = new Vector2(1024, 768);
            escala.matchWidthOrHeight = 0.5f;
            var panel = Rect("Inventario", raiz, esquina, esquina, new Vector2(20,-20), new Vector2(218,68));
            ColorPlano(panel, Fondo);
            ColorPlano(Rect("Borde",panel,esquina,esquina,Vector2.zero,new Vector2(4,68)), Acento);
            var puntaje = Texto(Rect("Puntos", panel, esquina, esquina, new Vector2(14,-5), new Vector2(194,33)),
                "0 puntos", 26, Papel, TextAlignmentOptions.MidlineLeft);
            var objetos = Texto(Rect("Contenido", panel, esquina, esquina, new Vector2(15,-36), new Vector2(195,25)),
                "Útiles  0     ·     Distractores  0", 15, Acento, TextAlignmentOptions.MidlineLeft);
            var guia = Rect("Indicaciones",raiz,abajo,abajo,new Vector2(0,23),new Vector2(468,42));
            ColorPlano(guia, Fondo);
            var ayuda = Texto(Rect("Acción",guia,centro,centro,Vector2.zero,new Vector2(454,40)),
                "Acércate a la mesa de la sala", 18, Papel, TextAlignmentOptions.Center);
            ColorPlano(Rect("Mira",raiz,centro,centro,Vector2.zero,new Vector2(5,5)),Fondo);
            ColorPlano(Rect("Centro",raiz,centro,centro,Vector2.zero,new Vector2(3,3)),Papel);
            var resumen = raiz.gameObject.AddComponent<IndicacionesPC>();
            Conectar(resumen, ("manos", manos), ("puntos", puntaje), ("objetos", objetos), ("ayuda", ayuda));
        }
    }
}
