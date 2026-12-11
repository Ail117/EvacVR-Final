using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace EvacVR.Editor
{
    internal static class VisualDeMax
    {
        internal const string Carpeta = "Assets/ArteMax/";
        private const string Anteriores = PrepararMochila.Raiz + "Modelos/";

        internal static Renderer Pieza(GameObject modelo, string nombre)
        {
            foreach (Renderer r in modelo.GetComponentsInChildren<Renderer>(true))
                if (r.name == nombre) return r;
            throw new InvalidOperationException("Falta la pieza " + nombre + " en " + modelo.name + ". Revisa el nombre en 3ds Max.");
        }

        // Mide en los ejes del contenedor aunque el switch esté en una pared girada.
        private static Bounds Medidas(GameObject modelo, Transform padre)
        {
            Bounds limites = default;
            bool primero = true;
            foreach (MeshFilter filtro in modelo.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filtro.sharedMesh == null) continue;
                Bounds malla = filtro.sharedMesh.bounds;
                foreach (int x in new[] { -1, 1 })
                foreach (int y in new[] { -1, 1 })
                foreach (int z in new[] { -1, 1 })
                {
                    Vector3 vertice = malla.center + Vector3.Scale(malla.extents, new Vector3(x,y,z));
                    Vector3 local = padre.InverseTransformPoint(filtro.transform.TransformPoint(vertice));
                    if (primero)
                    {
                        limites = new Bounds(local, Vector3.zero);
                        primero = false;
                    }
                    else limites.Encapsulate(local);
                }
            }
            if (primero || limites.size.x < 0.00001f)
                throw new InvalidOperationException("El FBX " + modelo.name + " carece de geometría válida.");
            return limites;
        }

        internal static GameObject Instancia(Transform padre, string ruta)
        {
            var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
            if (modelo == null) throw new InvalidOperationException("Unity está esperando el FBX " + ruta);
            var instancia = (GameObject)PrefabUtility.InstantiatePrefab(modelo, padre);
            Undo.RegisterCreatedObjectUndo(instancia, "Colocar FBX del equipo");
            instancia.transform.localPosition = Vector3.zero;
            return instancia;
        }

        private static GameObject Buscar(Transform padre, string nombre)
        {
            foreach (Transform hijo in padre)
            {
                string ruta = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(hijo.gameObject);
                if (string.IsNullOrEmpty(ruta) || !ruta.EndsWith("/" + nombre + ".fbx", StringComparison.OrdinalIgnoreCase))
                    continue;
                if (ruta.StartsWith(Anteriores, StringComparison.Ordinal) || ruta.StartsWith(Carpeta, StringComparison.Ordinal))
                    return hijo.gameObject;
            }
            return null;
        }

        private static string Ruta(GameObject modelo)
        {
            return PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(modelo);
        }

        internal static void Aplicar(string lote, Transform padre, string nombre, string superficie)
        {
            string nuevaRuta = lote + "/" + nombre + ".fbx";
            var anterior = Buscar(padre, nombre);
            if (anterior == null) throw new InvalidOperationException("No encontré el modelo de " + padre.name + " en la escena que probaste.");
            GameObject nuevo = anterior;
            if (Ruta(anterior) != nuevaRuta)
            {
                Bounds original = Medidas(anterior, padre);
                nuevo = Instancia(padre, nuevaRuta);
                var materiales = new Dictionary<string, Material>();
                foreach (Renderer r in anterior.GetComponentsInChildren<Renderer>(true))
                    materiales[r.name] = r.sharedMaterial;
                foreach (Renderer r in nuevo.GetComponentsInChildren<Renderer>(true))
                    if (materiales.TryGetValue(r.name, out Material mat) && mat != null)
                    {
                        r.sharedMaterial = mat;
                        PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                    }
                // La anchura y el apoyo mantienen la correspondencia con los colliders de la práctica.
                nuevo.transform.localScale *= original.size.x / Medidas(nuevo, padre).size.x;
                Bounds b = Medidas(nuevo, padre);
                if (Mathf.Abs(b.size.y - original.size.y) > Mathf.Max(0.024f, original.size.y * 0.3f))
                    throw new InvalidOperationException("Revisa altura y eje vertical de " + nombre + " antes de integrarlo.");
                nuevo.transform.localPosition += new Vector3(original.center.x-b.center.x, original.min.y-b.min.y, original.center.z-b.center.z);
                PrefabUtility.RecordPrefabInstancePropertyModifications(nuevo.transform);
            }
            if (superficie != null)
            {
                var zona = padre.GetComponentInChildren<ZonaCercana>(true);
                if (zona == null) throw new InvalidOperationException("Falta la zona de proximidad de " + padre.name);
                Undo.RecordObject(zona, "Conectar la superficie que se resalta");
                PrepararMochila.Conectar(zona, ("superficie", Pieza(nuevo, superficie)));
            }
            if (nuevo != anterior) Undo.DestroyObjectImmediate(anterior);
        }

        internal static void Placa(Transform padre, string lote)
        {
            string ruta = lote + "/Apagador.fbx";
            var anterior = Buscar(padre, "Apagador");
            if (anterior != null && Ruta(anterior) == ruta) return;
            var nuevo = Instancia(padre, ruta);
            Vector3 Centro(string nombre)
            {
                return padre.InverseTransformPoint(Pieza(nuevo, nombre).bounds.center);
            }
            Vector3 arriba = Centro("TornilloSuperior") - Centro("TornilloInferior");
            Vector3 frente = Vector3.ProjectOnPlane(Centro("TeclaLuz") - Centro("Placa"), arriba.normalized);
            if (frente.sqrMagnitude < 1e-12f || arriba.sqrMagnitude < 1e-12f)
                throw new InvalidOperationException("No se pudo orientar la placa exportada.");
            nuevo.transform.localRotation = Quaternion.Inverse(Quaternion.LookRotation(frente, arriba)) * nuevo.transform.localRotation;
            nuevo.transform.localScale *= 0.102f / Medidas(nuevo, padre).size.x;
            Bounds medidas = Medidas(nuevo, padre);
            nuevo.transform.localPosition += new Vector3(-medidas.center.x, -medidas.center.y, 0.001f - medidas.min.z);
            PrefabUtility.RecordPrefabInstancePropertyModifications(nuevo.transform);
            if (anterior != null) Undo.DestroyObjectImmediate(anterior);
        }
    }
}
