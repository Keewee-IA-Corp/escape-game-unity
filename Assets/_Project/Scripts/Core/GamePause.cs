using UnityEngine;

namespace KiriNoShima.Core
{
    /// <summary>
    /// État de pause global. La pause gèle le temps de jeu (Time.timeScale = 0) et prévient
    /// les autres systèmes via <see cref="PauseChangedEvent"/>.
    /// </summary>
    public static class GamePause
    {
        public static bool IsPaused { get; private set; }

        public static void Set(bool paused)
        {
            if (IsPaused == paused) return;
            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
            AudioListener.pause = paused;
            EventBus.Publish(new PauseChangedEvent(paused));
        }

        public static void Toggle() => Set(!IsPaused);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            IsPaused = false;
            Time.timeScale = 1f;
        }
    }
}
