using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EvacVR.EditorTools
{
    /// <summary>
    /// Construye en la casa los suministros adicionales de la Mochila de Vida (SGIRPC CDMX)
    /// distribuidos por los cuatro cuartos (sala-comedor, recámara, baño y cocina),
    /// junto con muebles sencillos de apoyo, avisos flotantes y brillo respirante.
    /// </summary>
    public static class GeneradorSuministrosEvacVR
    {
        private const string NombreGrupo = "Suministros CDMX EvacVR";
        private const string RutaMateriales = "Assets/Materials/Objetos";

        private static readonly Color FondoAviso = new Color32(22, 34, 40, 238);
        private static readonly Color TextoAviso = new Color32(249, 245, 222, 255);

        public static GameObject GenerarEnEscena(ManosJugador manos, Camera camara, InputActionReference accionAgarrar)
        {
            GameObject existente = GameObject.Find(NombreGrupo);
            if (existente != null)
                Object.DestroyImmediate(existente);

            AsegurarCarpetaMateriales();

            Material matMadera = ObtenerMaterial("MaderaMueble", new Color(0.45f, 0.30f, 0.18f));
            Material matBlanco = ObtenerMaterial("BlancoSuministro", new Color(0.93f, 0.94f, 0.95f));
            Material matRojo = ObtenerMaterial("RojoEmergencia", new Color(0.84f, 0.16f, 0.16f));
            Material matMetal = ObtenerMaterial("MetalOscuro", new Color(0.20f, 0.23f, 0.27f));
            Material matAmarillo = ObtenerMaterial("AmarilloLinterna", new Color(0.95f, 0.74f, 0.12f));
            Material matCobre = ObtenerMaterial("CobrePilas", new Color(0.76f, 0.42f, 0.16f));
            Material matGrisCinta = ObtenerMaterial("CintaPlateada", new Color(0.74f, 0.77f, 0.80f));
            Material matCarton = ObtenerMaterial("CartonInterno", new Color(0.56f, 0.42f, 0.27f));
            Material matNaranja = ObtenerMaterial("NaranjaBarra", new Color(0.88f, 0.42f, 0.10f));
            Material matRopa = ObtenerMaterial("AzulRopa", new Color(0.18f, 0.35f, 0.56f));
            Material matCeramica = ObtenerMaterial("CeramicaDistractor", new Color(0.62f, 0.24f, 0.52f));
            Material matResaltado = ObtenerMaterial("ResaltadoObjeto", new Color(1f, 0.86f, 0.35f), true);

            var grupo = new GameObject(NombreGrupo);

            // --- Muebles sencillos de apoyo distribuidos en los cuartos reales ---
            // Recámara (centro aprox 2.7, z=-2.75) -> buró junto a la pared este
            CrearMueble(grupo.transform, "Buro Recámara", new Vector3(3.35f, 0.32f, -3.15f), new Vector3(0.65f, 0.64f, 0.55f), matMadera);
            // Cocina (centro aprox 3.1, z=2.53) -> mesa auxiliar junto al muro sur de cocina
            CrearMueble(grupo.transform, "Barra Cocina", new Vector3(3.35f, 0.42f, 2.05f), new Vector3(0.75f, 0.84f, 1.35f), matMadera);
            // Baño (centro aprox 2.85, z=-0.05) -> mueble compacto de baño
            CrearMueble(grupo.transform, "Mueble Baño", new Vector3(3.45f, 0.38f, -0.15f), new Vector3(0.50f, 0.76f, 0.85f), matBlanco);

            // --- 8 suministros útiles solicitados + 2 distractores adicionales ---
            // 1. Pilas (Recámara · sobre buró)
            CrearSuministro(grupo.transform, "Pilas", true, CategoriaMochila.ComunicacionYIluminacion,
                "Pilas de repuesto para linterna y radio portátil.",
                new Vector3(3.25f, 0.70f, -3.02f), new Vector3(0.14f, 0.08f, 0.08f),
                manos, camara, accionAgarrar, matResaltado,
                visual => ConstruirPilas(visual, matCobre, matMetal));

            // 2. Linterna (Recámara · sobre buró)
            CrearSuministro(grupo.transform, "Linterna", true, CategoriaMochila.ComunicacionYIluminacion,
                "Linterna portátil esencial en caso de corte eléctrico.",
                new Vector3(3.42f, 0.70f, -3.26f), new Vector3(0.24f, 0.09f, 0.09f),
                manos, camara, accionAgarrar, matResaltado,
                visual => ConstruirLinterna(visual, matMetal, matAmarillo));

            // 3. Ropa (Recámara · sobre el piso doblada)
            CrearSuministro(grupo.transform, "Muda de ropa", true, CategoriaMochila.HerramientasYProteccion,
                "Muda de ropa resistente y abrigadora para 72 horas.",
                new Vector3(2.25f, 0.10f, -3.25f), new Vector3(0.32f, 0.14f, 0.26f),
                manos, camara, accionAgarrar, matResaltado,
                visual => ConstruirRopa(visual, matRopa, matBlanco));

            // 4. Botiquín (Baño · sobre mueble de baño)
            CrearSuministro(grupo.transform, "Botiquín", true, CategoriaMochila.SaludEHigiene,
                "Botiquín de primeros auxilios con gasas, vendas y antiséptico.",
                new Vector3(3.42f, 0.86f, 0.05f), new Vector3(0.24f, 0.18f, 0.12f),
                manos, camara, accionAgarrar, matResaltado,
                visual => ConstruirBotiquin(visual, matBlanco, matRojo));

            // 5. Papel higiénico (Baño · sobre mueble de baño)
            CrearSuministro(grupo.transform, "Papel higiénico", true, CategoriaMochila.SaludEHigiene,
                "Artículo básico de higiene personal recomendado por SGIRPC.",
                new Vector3(3.42f, 0.84f, -0.35f), new Vector3(0.13f, 0.13f, 0.13f),
                manos, camara, accionAgarrar, matResaltado,
                visual => ConstruirPapel(visual, matBlanco, matCarton));

            // 6. Barras de proteína / comida (Cocina · sobre barra)
            CrearSuministro(grupo.transform, "Barras de proteína", true, CategoriaMochila.Alimentos,
                "Alimento energético no perecedero de fácil transporte.",
                new Vector3(3.32f, 0.90f, 2.45f), new Vector3(0.18f, 0.07f, 0.12f),
                manos, camara, accionAgarrar, matResaltado,
                visual => ConstruirBarras(visual, matNaranja, matAmarillo));

            // 7. Cinta adhesiva (Cocina · sobre barra)
            CrearSuministro(grupo.transform, "Cinta adhesiva", true, CategoriaMochila.HerramientasYProteccion,
                "Cinta resistente multiusos para reparaciones de emergencia.",
                new Vector3(3.32f, 0.90f, 2.05f), new Vector3(0.14f, 0.08f, 0.14f),
                manos, camara, accionAgarrar, matResaltado,
                visual => ConstruirCinta(visual, matGrisCinta, matCarton));

            // 8. Encendedor (Cocina · sobre barra)
            CrearSuministro(grupo.transform, "Encendedor", true, CategoriaMochila.HerramientasYProteccion,
                "Herramienta compacta para generar fuego o luz de respaldo.",
                new Vector3(3.32f, 0.90f, 1.68f), new Vector3(0.06f, 0.10f, 0.04f),
                manos, camara, accionAgarrar, matResaltado,
                visual => ConstruirEncendedor(visual, matRojo, matGrisCinta));

            // 9. Distractor extra en Cocina: Taza de cerámica
            CrearSuministro(grupo.transform, "Taza decorativa", false, CategoriaMochila.Distractor,
                "Distractor frágil que ocupa espacio innecesario.",
                new Vector3(3.15f, 0.90f, 2.25f), new Vector3(0.11f, 0.12f, 0.11f),
                manos, camara, accionAgarrar, matResaltado,
                visual => ConstruirTaza(visual, matCeramica));

            // 10. Distractor extra en Sala-comedor (zona norte): Adorno pesado
            CrearSuministro(grupo.transform, "Adorno de escritorio", false, CategoriaMochila.Distractor,
                "Distractor pesado sin utilidad durante una evacuación.",
                new Vector3(-2.35f, 0.11f, 2.15f), new Vector3(0.18f, 0.18f, 0.18f),
                manos, camara, accionAgarrar, matResaltado,
                visual => ConstruirAdorno(visual, matCeramica, matMetal));

            AssetDatabase.SaveAssets();
            return grupo;
        }

        private static void CrearMueble(Transform padre, string nombre, Vector3 pos, Vector3 escala, Material mat)
        {
            var mueble = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mueble.name = nombre;
            mueble.transform.SetParent(padre, false);
            mueble.transform.position = pos;
            mueble.transform.localScale = escala;
            mueble.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void CrearSuministro(
            Transform padre,
            string nombre,
            bool esUtil,
            CategoriaMochila categoria,
            string descripcion,
            Vector3 posicion,
            Vector3 tamanoCollider,
            ManosJugador manos,
            Camera camara,
            InputActionReference accionAgarrar,
            Material matResaltado,
            System.Action<Transform> construirVisual)
        {
            var raiz = new GameObject(nombre);
            raiz.transform.SetParent(padre, false);
            raiz.transform.position = posicion;

            var rb = raiz.AddComponent<Rigidbody>();
            rb.mass = 0.5f;
            rb.linearDamping = 1.5f;
            rb.angularDamping = 2.0f;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

            var col = raiz.AddComponent<BoxCollider>();
            col.size = tamanoCollider;

            var visual = new GameObject("Visual");
            visual.transform.SetParent(raiz.transform, false);
            construirVisual(visual.transform);

            Renderer primerRenderer = visual.GetComponentInChildren<Renderer>();

            // Zona de proximidad (OnTriggerEnter/Stay/Exit)
            var zonaObj = new GameObject("ZonaCercana");
            zonaObj.transform.SetParent(raiz.transform, false);
            var sphere = zonaObj.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.radius = 1.45f;

            Canvas aviso = CrearAvisoFlotante(zonaObj.transform, tamanoCollider.y * 0.5f + 0.18f, nombre, camara);
            var zona = zonaObj.AddComponent<ZonaCercana>();

            var objeto = raiz.AddComponent<ObjetoRecogible>();
            var soObj = new SerializedObject(objeto);
            soObj.FindProperty("nombre").stringValue = nombre;
            soObj.FindProperty("esUtil").boolValue = esUtil;
            soObj.FindProperty("categoria").enumValueIndex = (int)categoria;
            soObj.FindProperty("descripcionOficial").stringValue = descripcion;
            soObj.FindProperty("cuerpo").objectReferenceValue = rb;
            soObj.FindProperty("contacto").objectReferenceValue = col;
            soObj.FindProperty("zona").objectReferenceValue = zona;
            soObj.ApplyModifiedPropertiesWithoutUndo();

            var soZona = new SerializedObject(zona);
            soZona.FindProperty("manos").objectReferenceValue = manos;
            soZona.FindProperty("objeto").objectReferenceValue = objeto;
            soZona.FindProperty("interactuar").objectReferenceValue = accionAgarrar;
            soZona.FindProperty("interCanvas").objectReferenceValue = aviso;
            soZona.FindProperty("superficie").objectReferenceValue = primerRenderer;
            soZona.FindProperty("resaltado").objectReferenceValue = matResaltado;
            soZona.ApplyModifiedPropertiesWithoutUndo();

            var resaltado = raiz.AddComponent<ResaltadoIluminado>();
            var soRes = new SerializedObject(resaltado);
            soRes.FindProperty("zona").objectReferenceValue = zona;
            soRes.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Canvas CrearAvisoFlotante(Transform padre, float altura, string etiqueta, Camera camara)
        {
            var go = new GameObject("Aviso de proximidad", typeof(RectTransform), typeof(Canvas));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(padre, false);
            rt.localPosition = new Vector3(0f, altura, 0f);
            rt.localScale = Vector3.one * 0.0019f;
            rt.sizeDelta = new Vector2(280f, 52f);

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = camara;

            var fondoObj = new GameObject("Fondo", typeof(RectTransform), typeof(Image));
            var fondoRt = fondoObj.GetComponent<RectTransform>();
            fondoRt.SetParent(rt, false);
            fondoRt.sizeDelta = rt.sizeDelta;
            var img = fondoObj.GetComponent<Image>();
            img.color = FondoAviso;
            img.raycastTarget = false;

            var txtObj = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI));
            var txtRt = txtObj.GetComponent<RectTransform>();
            txtRt.SetParent(rt, false);
            txtRt.sizeDelta = rt.sizeDelta - new Vector2(12f, 6f);
            var tmp = txtObj.GetComponent<TextMeshProUGUI>();
            tmp.text = $"Tomar {etiqueta}";
            tmp.fontSize = 23f;
            tmp.color = TextoAviso;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            if (TMP_Settings.defaultFontAsset != null)
                tmp.font = TMP_Settings.defaultFontAsset;

            return canvas;
        }

        private static void Pieza(Transform padre, PrimitiveType tipo, Vector3 pos, Vector3 escala, Material mat, Vector3 rot = default)
        {
            var go = GameObject.CreatePrimitive(tipo);
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(rot);
            go.transform.localScale = escala;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void ConstruirPilas(Transform v, Material cobre, Material metal)
        {
            Pieza(v, PrimitiveType.Cylinder, new Vector3(-0.028f, 0f, 0f), new Vector3(0.034f, 0.035f, 0.034f), metal);
            Pieza(v, PrimitiveType.Cylinder, new Vector3(-0.028f, 0.022f, 0f), new Vector3(0.035f, 0.014f, 0.035f), cobre);
            Pieza(v, PrimitiveType.Cylinder, new Vector3(0.028f, 0f, 0f), new Vector3(0.034f, 0.035f, 0.034f), metal);
            Pieza(v, PrimitiveType.Cylinder, new Vector3(0.028f, 0.022f, 0f), new Vector3(0.035f, 0.014f, 0.035f), cobre);
        }

        private static void ConstruirLinterna(Transform v, Material metal, Material amarillo)
        {
            Pieza(v, PrimitiveType.Cylinder, new Vector3(-0.03f, 0f, 0f), new Vector3(0.055f, 0.09f, 0.055f), metal, new Vector3(0f, 0f, 90f));
            Pieza(v, PrimitiveType.Cylinder, new Vector3(0.075f, 0f, 0f), new Vector3(0.085f, 0.035f, 0.085f), amarillo, new Vector3(0f, 0f, 90f));
        }

        private static void ConstruirRopa(Transform v, Material ropa, Material blanco)
        {
            Pieza(v, PrimitiveType.Cube, new Vector3(0f, -0.025f, 0f), new Vector3(0.30f, 0.07f, 0.24f), ropa);
            Pieza(v, PrimitiveType.Cube, new Vector3(0f, 0.035f, 0f), new Vector3(0.26f, 0.05f, 0.21f), blanco);
        }

        private static void ConstruirBotiquin(Transform v, Material blanco, Material rojo)
        {
            Pieza(v, PrimitiveType.Cube, Vector3.zero, new Vector3(0.23f, 0.16f, 0.10f), blanco);
            Pieza(v, PrimitiveType.Cube, new Vector3(0f, 0.09f, 0f), new Vector3(0.09f, 0.025f, 0.03f), rojo);
            // Cruz roja frontal y superior
            Pieza(v, PrimitiveType.Cube, new Vector3(0f, 0f, 0.052f), new Vector3(0.085f, 0.026f, 0.008f), rojo);
            Pieza(v, PrimitiveType.Cube, new Vector3(0f, 0f, 0.052f), new Vector3(0.026f, 0.085f, 0.008f), rojo);
            Pieza(v, PrimitiveType.Cube, new Vector3(0f, 0.082f, 0f), new Vector3(0.07f, 0.008f, 0.022f), rojo);
        }

        private static void ConstruirPapel(Transform v, Material blanco, Material carton)
        {
            Pieza(v, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.12f, 0.06f, 0.12f), blanco);
            Pieza(v, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.044f, 0.062f, 0.044f), carton);
        }

        private static void ConstruirBarras(Transform v, Material naranja, Material amarillo)
        {
            Pieza(v, PrimitiveType.Cube, Vector3.zero, new Vector3(0.17f, 0.045f, 0.10f), naranja);
            Pieza(v, PrimitiveType.Cube, new Vector3(0f, 0.005f, 0f), new Vector3(0.05f, 0.048f, 0.104f), amarillo);
        }

        private static void ConstruirCinta(Transform v, Material gris, Material carton)
        {
            Pieza(v, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.135f, 0.035f, 0.135f), gris);
            Pieza(v, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.075f, 0.037f, 0.075f), carton);
        }

        private static void ConstruirEncendedor(Transform v, Material rojo, Material gris)
        {
            Pieza(v, PrimitiveType.Cube, new Vector3(0f, -0.01f, 0f), new Vector3(0.038f, 0.075f, 0.022f), rojo);
            Pieza(v, PrimitiveType.Cube, new Vector3(0f, 0.036f, 0f), new Vector3(0.036f, 0.022f, 0.020f), gris);
        }

        private static void ConstruirTaza(Transform v, Material ceramica)
        {
            Pieza(v, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.095f, 0.058f, 0.095f), ceramica);
            Pieza(v, PrimitiveType.Cube, new Vector3(0.058f, 0f, 0f), new Vector3(0.03f, 0.055f, 0.02f), ceramica);
        }

        private static void ConstruirAdorno(Transform v, Material ceramica, Material metal)
        {
            Pieza(v, PrimitiveType.Cube, new Vector3(0f, -0.06f, 0f), new Vector3(0.16f, 0.04f, 0.16f), metal);
            Pieza(v, PrimitiveType.Sphere, new Vector3(0f, 0.02f, 0f), new Vector3(0.14f, 0.14f, 0.14f), ceramica);
        }

        private static void AsegurarCarpetaMateriales()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materials"))
                AssetDatabase.CreateFolder("Assets", "Materials");
            if (!AssetDatabase.IsValidFolder(RutaMateriales))
                AssetDatabase.CreateFolder("Assets/Materials", "Objetos");
        }

        private static Material ObtenerMaterial(string nombre, Color color, bool emisivo = false)
        {
            string ruta = $"{RutaMateriales}/{nombre}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (mat != null) return mat;

            Shader shader = Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit");
            mat = new Material(shader);
            mat.color = color;
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emisivo ? color * 0.65f : Color.black);
            AssetDatabase.CreateAsset(mat, ruta);
            return mat;
        }
    }
}
