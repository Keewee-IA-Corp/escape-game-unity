namespace KiriNoShima.Core
{
    // Événements partagés par les systèmes du jeu (publiés via EventBus).

    /// <summary>Affiche un court message à l'écran (sous le réticule).</summary>
    public readonly struct ShowMessageEvent
    {
        public readonly string Text;
        public readonly float Duration;
        public ShowMessageEvent(string text, float duration = 3.5f) { Text = text; Duration = duration; }
    }

    /// <summary>La pause a changé d'état.</summary>
    public readonly struct PauseChangedEvent
    {
        public readonly bool Paused;
        public PauseChangedEvent(bool paused) { Paused = paused; }
    }

    /// <summary>L'examen rapproché d'un objet commence (Title/Description non nuls) ou se termine (Active = false).</summary>
    public readonly struct InspectionEvent
    {
        public readonly bool Active;
        public readonly string Title;
        public readonly string Description;
        public InspectionEvent(bool active, string title = null, string description = null)
        { Active = active; Title = title; Description = description; }
    }
}
