using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static EvacVR.Editor.PrepararMochila;

namespace EvacVR.Editor
{
    internal static class IntegrarArteMax
    {
        private static readonly string[] Modelos = { "Mochila", "Tapa", "Agua", "Control", "Mesa", "Apagador" };

        private static string UltimaExportacion()
        {
            int mayor = 0;
            string lote = null;
            if (Directory.Exists(VisualDeMax.Carpeta))
            {
                foreach (string carpeta in Directory.GetDirectories(VisualDeMax.Carpeta, "Lote_*"))
                {
                    string nombre = Path.GetFileName(carpeta);
                    if (!int.TryParse(nombre.Substring(5), out int numero) || numero <= mayor) continue;
                    if (!Array.TrueForAll(Modelos, pieza => File.Exists(Path.Combine(carpeta, pieza + ".fbx")))) continue;
                    mayor = numero;
                    lote = VisualDeMax.Carpeta + nombre;
                }
            }
            if (lote == null) throw new InvalidOperationException("En 3ds Max ejecuta Arte3D/TallerEvacVR.ms para exportar los seis FBX.");
            return lote;
        }

        private static Transform RaizEscena(Scene escena, string nombre)
        {
            foreach (GameObject go in escena.GetRootGameObjects()) if (go.name == nombre) return go.transform;
            throw new InvalidOperationException("En esta escena falta " + nombre + ". Comprueba que la casa y la mochila estén preparadas.");
        }

        private static Transform HijoExistente(Transform raiz, string ruta)
        {
            Transform hijo = raiz.Find(ruta);
            if (hijo == null) throw new InvalidOperationException("No se encontró " + ruta + " en " + raiz.name);
            return hijo;
        }

        [MenuItem("EvacVR/Integrar modelos y apagadores")]
        private static void Integrar()
        {
            Scene escena = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || escena.name != "EvacVR_Casa")
            {
                EditorUtility.DisplayDialog("EvacVR", "Detén Play y abre EvacVR_Casa.", "Entendido");
                return;
            }
            Undo.IncrementCurrentGroup();
            int grupo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Integrar los modelos de 3ds Max y los apagadores");
            try
            {
                string lote = UltimaExportacion();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                Transform mesaPrueba = RaizEscena(escena, "Prueba de mochila");
                Transform jugador = RaizEscena(escena, "Player");
                Transform iluminacion = RaizEscena(escena, "Iluminación");
                Camera camara = jugador.GetComponentInChildren<Camera>();
                AudioSource audio = jugador.GetComponent<AudioSource>();
                VisualDeMax.Aplicar(lote, HijoExistente(mesaPrueba, "Mesa de la sala"), "Mesa", null);
                Transform mochila = HijoExistente(mesaPrueba, "Mochila de emergencia");
                VisualDeMax.Aplicar(lote, mochila, "Mochila", "Bolsillo");
                VisualDeMax.Aplicar(lote, HijoExistente(mochila, "Bisagra/Centro de la tapa"), "Tapa", null);
                VisualDeMax.Aplicar(lote, HijoExistente(mesaPrueba, "Botella de agua"), "Agua", "Etiqueta");
                VisualDeMax.Aplicar(lote, HijoExistente(mesaPrueba, "Control remoto"), "Control", "Panel");
                // Cada placa queda en el lado interior de su cuarto y fuera del vano.
                Instalar("sala-comedor", new Vector3(-1.43f, 1.18f, -3.917f), 0f, lote, iluminacion,
                    camara, audio, "Luz sala", "Luz comedor");
                Instalar("cocina", new Vector3(0.633f, 1.18f, 3.18f), 90f, lote, iluminacion,
                    camara, audio, "Luz cocina");
                EditorSceneManager.MarkSceneDirty(escena);
                if (!EditorSceneManager.SaveScene(escena)) throw new IOException("Unity no pudo guardar la escena.");
                Undo.CollapseUndoOperations(grupo);
                EditorUtility.DisplayDialog("EvacVR", "Se guardó la escena con los modelos de " + lote +
                    ". En Play acércate a cada apagador y pulsa L.", "Listo");
            }
            catch (Exception error)
            {
                Undo.RevertAllDownToGroup(grupo);
                Debug.LogError("EvacVR: " + error.Message);
                EditorUtility.DisplayDialog("EvacVR", error.Message, "Entendido");
            }
        }

        private static InputActionReference AccionLuz()
        {
            var referencia = Recurso<InputActionReference>("Input/Luz.asset");
            if (referencia.action != null) return referencia;
            var mapa = Recurso<InputActionAsset>("Input/Apagador.inputactions");
            referencia.Set(mapa.FindAction("Casa/AccionarLuz", true));
            EditorUtility.SetDirty(referencia);
            AssetDatabase.SaveAssetIfDirty(referencia);
            return referencia;
        }

        private static void Instalar(string habitacion, Vector3 posicion, float giro, string lote,
            Transform iluminacion, Camera camara, AudioSource audio, params string[] nombres)
        {
            string nombre = "Apagador " + habitacion;
            Transform existente = iluminacion.Find(nombre);
            if (existente != null)
            {
                if (existente.GetComponent<Apagador>() == null) throw new InvalidOperationException("El nombre " + nombre + " ya está en uso.");
                VisualDeMax.Placa(existente, lote);
                return;
            }
            var baseLuz = Hijo(nombre, iluminacion, posicion);
            baseLuz.transform.localRotation = Quaternion.Euler(0f, giro, 0f);
            Undo.RegisterCreatedObjectUndo(baseLuz, "Colocar " + nombre);
            VisualDeMax.Placa(baseLuz.transform, lote);
            var zona = baseLuz.AddComponent<BoxCollider>();
            zona.isTrigger = true;
            zona.center = new Vector3(0f, 0f, 0.56f);
            zona.size = new Vector3(0.98f, 1.36f, 1.02f);
            var cuerpo = baseLuz.AddComponent<Rigidbody>();
            cuerpo.isKinematic = true;
            cuerpo.useGravity = false;
            Canvas letrero = InterfazMochila.Aviso(baseLuz.transform, 0.19f, "", camara);
            letrero.transform.localPosition += Vector3.forward * 0.07f;
            foreach (RectTransform rect in letrero.GetComponentsInChildren<RectTransform>(true))
                rect.sizeDelta = new Vector2(310, 46);
            var mensaje = letrero.GetComponentInChildren<TMP_Text>(true);
            mensaje.fontSize = 23;
            mensaje.text = "L · Apagar " + habitacion;
            letrero.gameObject.SetActive(false);
            var apagador = baseLuz.AddComponent<Apagador>();
            Conectar(apagador, ("accionar", AccionLuz()), ("interCanvas", letrero), ("aviso", mensaje),
                ("playerAudio", audio), ("clic", Recurso<AudioClip>("Audio/Interruptor.wav")));
            var config = new SerializedObject(apagador);
            config.FindProperty("habitacion").stringValue = habitacion;
            var luces = config.FindProperty("luces");
            luces.arraySize = nombres.Length;
            for (int i = 0; i < nombres.Length; i++)
            {
                Light luz = HijoExistente(iluminacion, nombres[i]).GetComponent<Light>();
                if (luz == null) throw new InvalidOperationException("Falta una luz en " + nombres[i]);
                luces.GetArrayElementAtIndex(i).objectReferenceValue = luz;
            }
            config.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
