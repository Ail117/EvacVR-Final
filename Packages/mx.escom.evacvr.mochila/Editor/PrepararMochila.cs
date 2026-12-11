using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace EvacVR.Editor
{
    [InitializeOnLoad]
    internal static class PrepararMochila
    {
        internal const string Raiz = "Packages/mx.escom.evacvr.mochila/";
        private const string Pendiente = "EvacVR.Mochila.EscenaPendiente";
        private static double proximaRevision;
        private static double limite;
        private const string NombreRaiz = "Prueba de mochila";

        static PrepararMochila()
        {
            if (SessionState.GetString(Pendiente, "") != "")
                EsperarFuente();
        }

        [MenuItem("EvacVR/Preparar mochila")]
        private static void Preparar()
        {
            Scene escena = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || escena.name != "EvacVR_Casa")
            {
                EditorUtility.DisplayDialog("EvacVR", "Detén Play y abre la escena con EvacVR > Abrir casa.", "Entendido");
                return;
            }
            foreach (GameObject raiz in escena.GetRootGameObjects())
            {
                if (raiz.name != NombreRaiz) continue;
                Selection.activeGameObject = raiz;
                Debug.Log("La mesa de la mochila ya está preparada en esta casa.");
                return;
            }
            if (FuenteDisponible())
            {
                Montar(escena);
                return;
            }
            if (SessionState.GetString(Pendiente, "") != "") return;
            var paquete = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(TMP_Text).Assembly);
            string[] archivos = paquete == null ? Array.Empty<string>() :
                Directory.GetFiles(paquete.resolvedPath, "TMP Essential Resources.unitypackage", SearchOption.AllDirectories);
            if (archivos.Length == 0)
            {
                EditorUtility.DisplayDialog("EvacVR", "Abre Window > TextMeshPro > Import TMP Essential Resources. Después vuelve a pulsar Preparar mochila.", "Entendido");
                return;
            }
            SessionState.SetString(Pendiente, escena.path);
            EsperarFuente();
            try
            {
                UnityEditor.AssetPackage.Package.Import(archivos[0], false);
            }
            catch (Exception error)
            {
                OlvidarPendiente();
                Debug.LogException(error);
            }
        }

        private static bool FuenteDisponible()
        {
            return Resources.Load<TMP_Settings>("TMP Settings") != null && TMP_Settings.defaultFontAsset != null;
        }

        private static void EsperarFuente()
        {
            limite = EditorApplication.timeSinceStartup + 180;
            EditorApplication.update -= AlImportar;
            EditorApplication.update += AlImportar;
        }

        private static void OlvidarPendiente()
        {
            EditorApplication.update -= AlImportar;
            SessionState.EraseString(Pendiente);
        }

        private static void AlImportar()
        {
            double ahora = EditorApplication.timeSinceStartup;
            if (ahora < proximaRevision || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            proximaRevision = ahora + 0.5;
            if (ahora > limite)
            {
                OlvidarPendiente();
                Debug.LogWarning("EvacVR: termina la importación de TMP Essential Resources y vuelve a pulsar Preparar mochila.");
                return;
            }
            if (!FuenteDisponible()) return;
            string ruta = SessionState.GetString(Pendiente, "");
            OlvidarPendiente();
            Scene escena = SceneManager.GetActiveScene();
            if (escena.path == ruta && !EditorApplication.isPlayingOrWillChangePlaymode)
                Preparar();
        }

        internal static T Recurso<T>(string relativo) where T : Object
        {
            string ruta = Raiz + relativo;
            T valor = AssetDatabase.LoadAssetAtPath<T>(ruta);
            if (valor == null) throw new InvalidOperationException("Falta el recurso " + ruta);
            return valor;
        }

        private static InputActionReference Accion(string nombre)
        {
            var referencia = Recurso<InputActionReference>("Input/" + nombre + ".asset");
            var controles = Recurso<InputActionAsset>("Input/Manos.inputactions");
            var accion = controles.FindAction("Manos/" + nombre, true);
            if (referencia.action == null || referencia.action.id != accion.id)
            {
                referencia.Set(accion);
                EditorUtility.SetDirty(referencia);
                AssetDatabase.SaveAssetIfDirty(referencia);
            }
            return referencia;
        }

        internal static void Conectar(Object destino, params (string campo, Object referencia)[] valores)
        {
            var datos = new SerializedObject(destino);
            foreach (var valor in valores)
            {
                if (valor.referencia == null) throw new InvalidOperationException("Referencia vacía en " + valor.campo);
                datos.FindProperty(valor.campo).objectReferenceValue = valor.referencia;
            }
            datos.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static GameObject Hijo(string nombre, Transform padre, Vector3 local)
        {
            var objeto = new GameObject(nombre);
            objeto.transform.SetParent(padre, false);
            objeto.transform.localPosition = local;
            return objeto;
        }

        private static void Montar(Scene escena)
        {
            GameObject jugador = null;
            foreach (GameObject raiz in escena.GetRootGameObjects())
            {
                foreach (CharacterController cuerpo in raiz.GetComponentsInChildren<CharacterController>(true))
                    if (cuerpo.CompareTag("Player")) jugador = cuerpo.gameObject;
            }
            if (jugador == null || jugador.GetComponentInChildren<Camera>() == null || jugador.GetComponent<AudioSource>() == null)
            {
                EditorUtility.DisplayDialog("EvacVR", "Revisa que esté abierta EvacVR_Casa y que Player tenga cámara, CharacterController y AudioSource.", "Entendido");
                return;
            }
            if (jugador.GetComponent<ManosJugador>() != null)
            {
                Debug.LogWarning("Player ya tiene ManosJugador. Revisa el objeto Prueba de mochila en la jerarquía.");
                return;
            }

            Undo.IncrementCurrentGroup();
            int grupo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Preparar la mesa y la mochila de EvacVR");
            try
            {
                Camera camara = jugador.GetComponentInChildren<Camera>();
                var agarre = Accion("Agarrar");
                var llevar = Accion("Llevar");
                var acercar = Accion("Acercar");
                var objetos = new ModelosMochila();
                GameObject grupoPrueba = new GameObject(NombreRaiz);
                Undo.RegisterCreatedObjectUndo(grupoPrueba, "Crear prueba de mochila");
                Transform mesa = Hijo("Mesa de la sala", grupoPrueba.transform, new Vector3(-1.95f, 0.006f, -0.18f)).transform;
                objetos.Mesa(mesa);
                var manos = Undo.AddComponent<ManosJugador>(jugador);
                Transform mano = Hijo("Posición de la mano", camara.transform, new Vector3(0.10f, -0.16f, 0.62f)).transform;
                Undo.RegisterCreatedObjectUndo(mano.gameObject, "Crear posición de la mano");
                Transform soporte = Hijo("Posición de la mochila", jugador.transform, new Vector3(-0.28f, 0.82f, 0.55f)).transform;
                Undo.RegisterCreatedObjectUndo(soporte.gameObject, "Crear posición de la mochila");
                // Los objetos se colocan con coordenadas del mundo. No cuelgan de la mesa.
                Vector3 tablero = mesa.position + Vector3.up * 0.77f;
                Mochila mochila = objetos.Bolsa(grupoPrueba.transform, tablero + new Vector3(0f, 0.008f, 0.01f),
                    manos, llevar, camara, out ZonaCercana zonaBolsa);
                objetos.Recogible(grupoPrueba.transform, tablero + new Vector3(-0.66f, 0.145f, -0.13f),
                    manos, agarre, camara, true);
                objetos.Recogible(grupoPrueba.transform, tablero + new Vector3(0.62f, 0.018f, -0.17f),
                    manos, agarre, camara, false);
                Conectar(manos, ("vista", camara.transform), ("mano", mano), ("soporte", soporte),
                    ("escenario", grupoPrueba.transform), ("mochila", mochila), ("zonaMochila", zonaBolsa),
                    ("agarrar", agarre), ("llevar", llevar), ("acercar", acercar),
                    ("playerAudio", jugador.GetComponent<AudioSource>()),
                    ("toma", Recurso<AudioClip>("Audio/Agarrar.wav")), ("cierre", Recurso<AudioClip>("Audio/Mochila.wav")));
                InterfazMochila.Pantalla(grupoPrueba.transform, manos);
                EditorSceneManager.MarkSceneDirty(escena);
                if (!EditorSceneManager.SaveScene(escena))
                    throw new IOException("Unity no pudo guardar EvacVR_Casa.");
                Undo.CollapseUndoOperations(grupo);
                Selection.activeGameObject = grupoPrueba;
                Debug.Log("EvacVR: mesa, objetos y mochila preparados. Pulsa Play y acércate a la mesa de la sala.");
            }
            catch (Exception error)
            {
                Undo.RevertAllDownToGroup(grupo);
                Debug.LogException(error);
            }
        }
    }
}
