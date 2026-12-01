using UnityEngine;

namespace KiriNoShima.Core
{
    /// <summary>Comment la scène Island doit démarrer (choisi dans le menu principal).</summary>
    public static class GameSession
    {
        public enum StartMode { NewGame, Continue, Challenge }

        public static StartMode Mode { get; set; } = StartMode.NewGame;

        /// <summary>Afficher le menu principal au chargement de la scène Island (vrai au lancement du jeu).</summary>
        public static bool ShowMenu { get; set; } = true;

        /// <summary>Le menu principal est affiché : le temps de jeu et le brouillard sont figés.</summary>
        public static bool InMenu { get; set; }

        /// <summary>Recharge l'île pour lancer une partie (nouvelle, sauvegardée ou défi), sans menu.</summary>
        public static void Launch(StartMode mode)
        {
            Mode = mode; ShowMenu = false; InMenu = false;
            if (mode == StartMode.NewGame) SaveSystem.Delete();   // le mode Défi ne touche pas à la partie sauvegardée
            GamePause.Set(false);
            UnityEngine.SceneManagement.SceneManager.LoadScene("Island");
        }

        /// <summary>Retour au menu principal (rechargement de l'île).</summary>
        public static void BackToMenu()
        {
            ShowMenu = true; InMenu = false; Mode = StartMode.NewGame;
            GamePause.Set(false);
            UnityEngine.SceneManagement.SceneManager.LoadScene("Island");
        }

        /// <summary>Durée du mode Défi (secondes).</summary>
        public const float ChallengeDuration = 30f * 60f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { Mode = StartMode.NewGame; ShowMenu = true; InMenu = false; }
    }

    /// <summary>
    /// Fenêtres « modales » ouvertes (carnet, menu de débogage…) : le curseur est libre, le joueur bloqué,
    /// et la perte de capture de la souris ne déclenche pas la pause.
    /// </summary>
    public static class UIState
    {
        private static int modal;
        public static bool ModalOpen => modal > 0;
        public static void PushModal() => modal++;
        public static void PopModal() => modal = Mathf.Max(0, modal - 1);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => modal = 0;
    }

    /// <summary>
    /// Sauvegarde en JSON dans PlayerPrefs (stocké dans IndexedDB par le navigateur en WebGL,
    /// dans le registre sous Windows). Une seule partie sauvegardée.
    /// </summary>
    public static class SaveSystem
    {
        private const string Key = "save.v1";

        public static bool HasSave => PlayerPrefs.HasKey(Key);

        public static void Save(GameState state)
        {
            if (state == null) return;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(state));
            PlayerPrefs.Save();
        }

        public static GameState Load()
        {
            if (!HasSave) return null;
            try { return JsonUtility.FromJson<GameState>(PlayerPrefs.GetString(Key)); }
            catch (System.Exception e) { Debug.LogWarning("[SaveSystem] Sauvegarde illisible : " + e.Message); return null; }
        }

        public static void Delete()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }
    }
}
