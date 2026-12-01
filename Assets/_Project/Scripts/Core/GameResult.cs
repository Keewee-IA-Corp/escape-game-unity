namespace KiriNoShima.Core
{
    /// <summary>Résultat de la partie terminée, transmis à l'écran de fin (scène « Ending »).</summary>
    public static class GameResult
    {
        public static bool HasResult { get; private set; }
        public static float PlayTime { get; private set; }
        public static int HintsUsed { get; private set; }
        public static bool Challenge { get; private set; }

        public static void Record(GameState state)
        {
            HasResult = state != null;
            PlayTime = state != null ? state.playTime : 0f;
            HintsUsed = state != null ? state.hintsUsed : 0;
            Challenge = state != null && state.challenge;
        }

        public static string FormatTime(float seconds)
        {
            int s = (int)seconds;
            return s >= 3600 ? $"{s / 3600} h {s / 60 % 60:00} min {s % 60:00} s" : $"{s / 60} min {s % 60:00} s";
        }
    }
}
