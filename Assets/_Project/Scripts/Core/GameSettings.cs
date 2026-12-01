using UnityEngine;

namespace KiriNoShima.Core
{
    /// <summary>
    /// Réglages du joueur, persistés dans PlayerPrefs (compatible WebGL : IndexedDB).
    /// Le menu Options (phase 8) les modifiera ; ici on fournit des valeurs par défaut.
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

        /// <summary>Inverse l'axe vertical de la caméra.</summary>
        public static bool InvertY
        {
            get => PlayerPrefs.GetInt(KeyInvertY, 0) == 1;
            set { PlayerPrefs.SetInt(KeyInvertY, value ? 1 : 0); PlayerPrefs.Save(); }
        }
    }
}
