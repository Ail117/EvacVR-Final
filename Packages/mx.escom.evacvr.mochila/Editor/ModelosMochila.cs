using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using static EvacVR.Editor.PrepararMochila;

namespace EvacVR.Editor
{
    internal sealed class ModelosMochila
    {
        private readonly Dictionary<string, string> colores = new Dictionary<string, string>();

        internal ModelosMochila()
        {
            TextAsset tabla = Recurso<TextAsset>("Modelos/Colores.csv");
            foreach (string linea in tabla.text.Split('\n'))
            {
                if (string.IsNullOrWhiteSpace(linea)) continue;
                string[] campos = linea.Trim().Split(',');
                colores.Add(campos[0] + "/" + campos[1], campos[2]);
            }
        }

        private GameObject Modelo(string nombre, Transform padre, float ancho)
        {
            var original = Recurso<GameObject>("Modelos/" + nombre + ".fbx");
            var copia = (GameObject)PrefabUtility.InstantiatePrefab(original, padre);
            copia.transform.localPosition = Vector3.zero;
            Renderer[] partes = copia.GetComponentsInChildren<Renderer>();
            if (partes.Length == 0) throw new InvalidOperationException("Modelo vacío: " + nombre);
            Bounds medidas = partes[0].bounds;
            foreach (Renderer parte in partes)
            {
                medidas.Encapsulate(parte.bounds);
                string clave = nombre + "/" + parte.gameObject.name;
                if (!colores.TryGetValue(clave, out string color))
                    throw new InvalidOperationException("Falta el material de " + clave);
                parte.sharedMaterial = Recurso<Material>("Materiales/" + color + ".mat");
                PrefabUtility.RecordPrefabInstancePropertyModifications(parte);
            }
            if (medidas.size.x < 0.00001f)
                throw new InvalidOperationException("Escala vacía en " + nombre);
            copia.transform.localScale *= ancho / medidas.size.x;
            PrefabUtility.RecordPrefabInstancePropertyModifications(copia.transform);
            return copia;
        }

        private static Renderer Parte(GameObject modelo, string nombre)
        {
            foreach (Renderer parte in modelo.GetComponentsInChildren<Renderer>())
                if (parte.gameObject.name == nombre) return parte;
            throw new InvalidOperationException("Falta la pieza " + nombre);
        }

        private static BoxCollider Caja(GameObject objeto, Vector3 centro, Vector3 medidas)
        {
            var col = objeto.AddComponent<BoxCollider>();
            col.center = centro;
            col.size = medidas;
            return col;
        }

        internal void Mesa(Transform raiz)
        {
            Modelo("Mesa", raiz, 2f);
            Caja(raiz.gameObject, new Vector3(0, 0.739f, 0), new Vector3(2f, 0.062f, 0.83f));
            foreach (float x in new[] { -0.82f, 0.82f })
                foreach (float z in new[] { -0.282f, 0.282f })
                    Caja(raiz.gameObject, new Vector3(x, 0.345f, z), new Vector3(0.061f, 0.69f, 0.061f));
        }

        private static ZonaCercana Zona(Transform padre, Vector3 centro, float alcance, float alturaAviso,
            ManosJugador manos, InputActionReference accion, Camera camara, ObjetoRecogible objeto,
            Renderer superficie, string texto)
        {
            GameObject area = Hijo("Proximidad", padre, centro);
            var trigger = area.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = alcance;
            var zona = area.AddComponent<ZonaCercana>();
            Canvas aviso = InterfazMochila.Aviso(area.transform, alturaAviso, texto, camara);
            Conectar(zona, ("manos", manos), ("interactuar", accion), ("interCanvas", aviso),
                ("superficie", superficie), ("resaltado", Recurso<Material>("Materiales/Resalte.mat")));
            if (objeto != null) Conectar(zona, ("objeto", objeto));
            aviso.gameObject.SetActive(false);
            return zona;
        }

        internal Mochila Bolsa(Transform escenario, Vector3 lugar, ManosJugador manos,
            InputActionReference llevar, Camera camara, out ZonaCercana zona)
        {
            GameObject baseBolsa = Hijo("Mochila de emergencia", escenario, lugar);
            var mochila = baseBolsa.AddComponent<Mochila>();
            GameObject cuerpo = Modelo("Mochila", baseBolsa.transform, 0.421f);
            var solido = Caja(baseBolsa, new Vector3(0f, 0.208f, 0f), new Vector3(0.416f, 0.415f, 0.298f));
            var rigido = baseBolsa.AddComponent<Rigidbody>();
            rigido.isKinematic = true;
            rigido.useGravity = false;
            Transform bisagra = Hijo("Bisagra", baseBolsa.transform, new Vector3(0f, 0.444f, 0.126f)).transform;
            Transform tapa = Hijo("Centro de la tapa", bisagra, new Vector3(0f, 0f, -0.126f)).transform;
            Modelo("Tapa", tapa, 0.39f);
            GameObject abertura = Hijo("Boca de la mochila", baseBolsa.transform, new Vector3(0f, 0.466f, 0f));
            var boca = Caja(abertura, Vector3.zero, new Vector3(0.32f, 0.13f, 0.195f));
            boca.isTrigger = true;
            zona = Zona(baseBolsa.transform, new Vector3(0f, 0.20f, 0f), 1.42f, 0.39f, manos, llevar,
                camara, null, Parte(cuerpo, "Bolsillo"), "E   ·   Llevar mochila");
            Conectar(mochila, ("bisagra", bisagra), ("boca", boca), ("cuerpo", solido), ("zona", zona));
            return mochila;
        }

        internal void Recogible(Transform escenario, Vector3 lugar, ManosJugador manos,
            InputActionReference agarre, Camera camara, bool esUtil)
        {
            string nombre = esUtil ? "Botella de agua" : "Control remoto";
            GameObject baseObjeto = Hijo(nombre, escenario, lugar);
            var objeto = baseObjeto.AddComponent<ObjetoRecogible>();
            string modelo = esUtil ? "Agua" : "Control";
            GameObject malla = Modelo(modelo, baseObjeto.transform, esUtil ? 0.1068f : 0.080f);
            var cuerpo = baseObjeto.AddComponent<Rigidbody>();
            cuerpo.isKinematic = true;
            cuerpo.mass = esUtil ? 0.55f : 0.14f;
            cuerpo.sleepThreshold = 0f;
            Collider contacto;
            if (esUtil)
            {
                var botella = baseObjeto.AddComponent<CapsuleCollider>();
                botella.radius = 0.051f;
                botella.height = 0.291f;
                botella.center = new Vector3(0f, 0.004f, 0f);
                contacto = botella;
            }
            else
            {
                contacto = Caja(baseObjeto, Vector3.zero, new Vector3(0.080f, 0.032f, 0.196f));
            }
            var zona = Zona(baseObjeto.transform, Vector3.zero, 1.27f, esUtil ? 0.29f : 0.16f, manos, agarre,
                camara, objeto, Parte(malla, esUtil ? "Etiqueta" : "Panel"), nombre);
            Conectar(objeto, ("cuerpo", cuerpo), ("contacto", contacto), ("zona", zona));
            var datos = new SerializedObject(objeto);
            datos.FindProperty("nombre").stringValue = nombre;
            datos.FindProperty("esUtil").boolValue = esUtil;
            datos.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
