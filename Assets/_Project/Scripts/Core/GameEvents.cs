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

    /// <summary>
    /// Une rune s'éveille : son énigme vient d'être résolue, ou (<see cref="Rekindled"/>) le joueur
    /// la rallume après que l'ours l'a éteinte (le code était déjà connu). SolvedCount = runes actives.
    /// </summary>
    public readonly struct RuneSolvedEvent
    {
        public readonly Element Element;
        public readonly int SolvedCount;
        public readonly bool Rekindled;
        public RuneSolvedEvent(Element element, int solvedCount, bool rekindled = false) { Element = element; SolvedCount = solvedCount; Rekindled = rekindled; }
    }

    /// <summary>Un fragment de code (kanji + chiffre) est obtenu (carnet, phase 8).</summary>
    public readonly struct FragmentObtainedEvent
    {
        public readonly Element Element;
        public readonly int Digit;
        public FragmentObtainedEvent(Element element, int digit) { Element = element; Digit = digit; }
    }

    /// <summary>Un nouvel indice est noté dans le carnet (clé « clue.* »).</summary>
    public readonly struct ClueFoundEvent
    {
        public readonly string Key;
        public ClueFoundEvent(string key) { Key = key; }
    }

    /// <summary>Le joueur ouvre ou ferme le carnet.</summary>
    public readonly struct NotebookToggledEvent
    {
        public readonly bool Open;
        public NotebookToggledEvent(bool open) { Open = open; }
    }

    /// <summary>Une énigme a été ratée (le joueur s'est trompé).</summary>
    public readonly struct PuzzleFailedEvent
    {
        public readonly Element Element;
        public PuzzleFailedEvent(Element element) { Element = element; }
    }

    /// <summary>Le joueur progresse sur une énigme (le système d'indices remet son minuteur à zéro).</summary>
    public readonly struct PuzzleProgressEvent
    {
        public readonly Element Element;
        public PuzzleProgressEvent(Element element) { Element = element; }
    }

    /// <summary>
    /// Une rune s'éteint : remise à zéro complète (débogage), ou éteinte par l'ours (<see cref="ByBear"/> :
    /// le joueur garde le code, l'énigme reste résolue, seule la rune est à rallumer).
    /// </summary>
    public readonly struct RuneResetEvent
    {
        public readonly Element Element;
        public readonly int SolvedCount;
        public readonly bool ByBear;
        public RuneResetEvent(Element element, int solvedCount, bool byBear = false) { Element = element; SolvedCount = solvedCount; ByBear = byBear; }
    }

    /// <summary>L'ours change d'état (endormi, réveillé, en promenade…) : sons, interface, sondes.</summary>
    public readonly struct BearStateChangedEvent
    {
        public readonly string State;
        public BearStateChangedEvent(string state) { State = state; }
    }

    /// <summary>Le faisceau d'une rune a atteint la porte : le sceau correspondant se brise.</summary>
    public readonly struct SealBrokenEvent
    {
        public readonly Element Element;
        public SealBrokenEvent(Element element) { Element = element; }
    }

    /// <summary>Les quatre sceaux sont brisés : la porte peut s'ouvrir.</summary>
    public readonly struct AllSealsBrokenEvent { }

    /// <summary>La porte principale s'est ouverte.</summary>
    public readonly struct DoorOpenedEvent { }

    /// <summary>La porte de pierre de la grotte de la Terre s'enfonce (énigme des quatre blocs résolue).</summary>
    public readonly struct CaveDoorOpenedEvent { }

    /// <summary>Les vasques de l'Eau sont partagées 4 et 4 (sauvegarde).</summary>
    public readonly struct WaterBasinsDoneEvent { }

    /// <summary>Le brouillard a changé de palier (0 à 4 runes éveillées).</summary>
    public readonly struct FogStageChangedEvent
    {
        public readonly int Stage;
        public FogStageChangedEvent(int stage) { Stage = stage; }
    }

    /// <summary>Le coffret de l'autel s'est ouvert (énigme finale résolue).</summary>
    public readonly struct FinalPuzzleSolvedEvent { }

    /// <summary>La clochette a sonné : le gong résonne, la barque arrive.</summary>
    public readonly struct BellRungEvent { }

    /// <summary>La barque est arrivée au ponton sud-est.</summary>
    public readonly struct BoatArrivedEvent { }

    /// <summary>Le joueur est monté à bord : cinématique de fin.</summary>
    public readonly struct EndingStartedEvent { }

    /// <summary>Le joueur s'est perdu dans le brouillard et a été ramené au dernier point sûr.</summary>
    public readonly struct PlayerRescuedEvent { }

    /// <summary>Fondu plein écran (couleur, opacité visée, durée en secondes).</summary>
    public readonly struct ScreenFadeEvent
    {
        public readonly UnityEngine.Color Color;
        public readonly float Alpha;
        public readonly float Duration;
        public ScreenFadeEvent(UnityEngine.Color color, float alpha, float duration) { Color = color; Alpha = alpha; Duration = duration; }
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
