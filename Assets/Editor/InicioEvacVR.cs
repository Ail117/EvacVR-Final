using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Estas operaciones solo se ejecutan en el Editor durante la importación del proyecto.
[InitializeOnLoad]
internal static class InicioEvacVR
{
    private const string RutaCasa = "Assets/Scenes/EvacVR_Casa.unity";
    private const string RutaControles = "Assets/Input/EvacVR.inputactions";

    static InicioEvacVR()
    {
        EditorApplication.delayCall += AlAbrir;
    }

    private static void AlAbrir()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += AlAbrir;
            return;
        }

        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }

        PrepararReferencias();
        Scene actual = SceneManager.GetActiveScene();
        if (actual.IsValid() && string.IsNullOrEmpty(actual.path) && !actual.isDirty &&
            !SessionState.GetBool("EvacVR.CasaAbierta", false))
        {
            SessionState.SetBool("EvacVR.CasaAbierta", true);
            EditorSceneManager.OpenScene(RutaCasa);
        }
    }

    private static void PrepararReferencias()
    {
        InputActionAsset controles = AssetDatabase.LoadAssetAtPath<InputActionAsset>(RutaControles);
        if (controles == null)
        {
            return;
        }

        foreach (InputAction accion in controles.FindActionMap("Jugador", true).actions)
        {
            string ruta = "Assets/Input/" + accion.name + ".asset";
            InputActionReference referencia = AssetDatabase.LoadAssetAtPath<InputActionReference>(ruta);
            if (referencia != null && referencia.action == null)
            {
                referencia.Set(accion);
                EditorUtility.SetDirty(referencia);
                AssetDatabase.SaveAssetIfDirty(referencia);
            }
        }
    }

    [MenuItem("EvacVR/Abrir casa")]
    private static void AbrirCasa()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            PrepararReferencias();
            EditorSceneManager.OpenScene(RutaCasa);
        }
    }
}
