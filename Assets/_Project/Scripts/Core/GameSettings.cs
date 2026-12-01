using UnityEngine;

namespace KiriNoShima.Core
{
    /// <summary>
    /// Réglages du joueur, persistés dans PlayerPrefs (compatible WebGL : IndexedDB).
    /// Modifiés par le panneau Options (menu principal et menu pause).
    /// </summary>
    public static class GameSettings
    {
        private const string KeySensitivity = "settings.lookSensitivity";
        private const string KeyInvertY = "settings.invertY";

        /// <summary>Multiplicateur de sensibilité de la caméra (0,2 à 3).</summary>
        public static float LookSensitivity
        {
            get => PlayerPrefs.GetFloat(KeySensitivity, 1f);
            set { PlayerPrefs.SetFloat(KeySensitivity, Mathf.Clamp(value, 0.2f, 3f)); PlayerPrefs.Save(); }
        }

        /// <summary>Volume général (0 à 1), appliqué à l'AudioListener.</summary>
        public static float MasterVolume
        {
            get => PlayerPrefs.GetFloat("settings.masterVolume", 0.8f);
            set { PlayerPrefs.SetFloat("settings.masterVolume", Mathf.Clamp01(value)); PlayerPrefs.Save(); AudioListener.volume = MasterVolume; }
        }

        /// <summary>Volume de la musique (0 à 1).</summary>
        public static float MusicVolume
        {
            get => PlayerPrefs.GetFloat("settings.musicVolume", 0.7f);
            set { PlayerPrefs.SetFloat("settings.musicVolume", Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        }

        /// <summary>Volume des effets et ambiances (0 à 1).</summary>
        public static float SfxVolume
        {
            get => PlayerPrefs.GetFloat("settings.sfxVolume", 0.9f);
            set { PlayerPrefs.SetFloat("settings.sfxVolume", Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        }

        /// <summary>Sous-titres en grands caractères (accessibilité).</summary>
        public static bool LargeSubtitles
        {
            get => PlayerPrefs.GetInt("settings.largeSubtitles", 0) == 1;
            set { PlayerPrefs.SetInt("settings.largeSubtitles", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>Tirer des codes aléatoires à chaque nouvelle partie.</summary>
        public static bool RandomCodes
        {
            get => PlayerPrefs.GetInt("settings.randomCodes", 0) == 1;
            set { PlayerPrefs.SetInt("settings.randomCodes", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>Applique les réglages au démarrage.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void Apply() => AudioListener.volume = MasterVolume;

        /// <summary>Inverse l'axe vertical de la caméra.</summary>
        public static bool InvertY
        {
            get => PlayerPrefs.GetInt(KeyInvertY, 0) == 1;
            set { PlayerPrefs.SetInt(KeyInvertY, value ? 1 : 0); PlayerPrefs.Save(); }
        }
    }
}
