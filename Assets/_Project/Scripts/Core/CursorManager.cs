using KiriNoShima.Player;
using UnityEngine;

namespace KiriNoShima.Core
{
    /// <summary>
    /// Capture de la souris (Pointer Lock en WebGL) et pause.
    /// - Un clic dans le jeu capture la souris (et reprend la partie si elle était en pause).
    /// - Échap libère la souris et met en pause. En WebGL, le navigateur intercepte Échap pour quitter
    ///   le Pointer Lock : on détecte alors la perte de capture et on met en pause.
    /// - Sur mobile (tactile), la souris n'est jamais capturée ; la pause passe par le bouton à l'écran.
    /// </summary>
    public class CursorManager : MonoBehaviour
    {
        private bool wasLocked;
        private float autoPauseTime = -10f;

        private void Update()
        {
            var input = GameInput.Instance;
            if (input == null || DebugMenu.IsOpen || UIState.ModalOpen || GameSession.InMenu) { wasLocked = false; return; }
            bool touch = input.LastDevice == InputDeviceKind.Touch || Application.isMobilePlatform;
            bool locked = Cursor.lockState == CursorLockMode.Locked;

            // Perte de capture involontaire (Échap dans le navigateur, Alt+Tab…) → pause.
            if (wasLocked && !locked && !GamePause.IsPaused)
            {
                GamePause.Set(true);
                autoPauseTime = Time.unscaledTime;
            }

            // Le même appui sur Échap peut arriver juste après la perte de capture : on l'ignore.
            bool justAutoPaused = Time.unscaledTime - autoPauseTime < 0.3f;

            if (input.PausePressed && !justAutoPaused)
            {
                if (GamePause.IsPaused) Resume(touch);
                else { GamePause.Set(true); Unlock(); }
            }
            else if (input.MouseLeftPressed && !touch && !locked && !GamePause.IsPaused)
            {
                // Le clic sert à (re)capturer la souris ; il ne déclenche pas d'interaction.
                // (En pause, les clics vont aux boutons du menu pause.)
                Lock();
            }

            wasLocked = Cursor.lockState == CursorLockMode.Locked;
        }

        private void Resume(bool touch)
        {
            GamePause.Set(false);
            if (!touch) Lock();
        }

        private static void Lock()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private static void Unlock()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void OnDisable() => Unlock();
    }
}
