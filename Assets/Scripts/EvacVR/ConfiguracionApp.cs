using System;
using UnityEngine;

namespace EvacVR
{
    /// <summary>
    /// Gestiona las preferencias globales de la aplicación (volumen y silencio)
    /// con persistencia en PlayerPrefs a lo largo de todas las escenas.
    /// </summary>
    public static class ConfiguracionApp
    {
        private const string ClaveVolumen = "EvacVR_Volumen";
        private const string ClaveSilencio = "EvacVR_Silencio";

        public static event Action OnAudioCambiado;

        public static float Volumen { get; private set; } = 0.85f;
        public static bool Silenciado { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Inicializar()
        {
            Volumen = Mathf.Clamp01(PlayerPrefs.GetFloat(ClaveVolumen, 0.85f));
            Silenciado = PlayerPrefs.GetInt(ClaveSilencio, 0) == 1;
            AplicarAudio();
        }

        public static void EstablecerVolumen(float nuevoVolumen)
        {
            Volumen = Mathf.Clamp01(nuevoVolumen);
            PlayerPrefs.SetFloat(ClaveVolumen, Volumen);
            PlayerPrefs.Save();
            AplicarAudio();
            OnAudioCambiado?.Invoke();
        }

        public static void EstablecerSilencio(bool silenciar)
        {
            Silenciado = silenciar;
            PlayerPrefs.SetInt(ClaveSilencio, Silenciado ? 1 : 0);
            PlayerPrefs.Save();
            AplicarAudio();
            OnAudioCambiado?.Invoke();
        }

        public static void AplicarAudio()
        {
            AudioListener.volume = Silenciado ? 0f : Volumen;
            AudioListener.pause = false;
        }
    }
}
