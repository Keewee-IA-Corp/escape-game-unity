using KiriNoShima.Puzzles;
using UnityEngine;

namespace KiriNoShima.Core
{
    /// <summary>
    /// Chef d'orchestre de la partie : tient l'état (<see cref="GameState"/>) et annonce les étapes
    /// par l'<see cref="EventBus"/>. Les énigmes appellent <see cref="SolveRune"/> ; la rune, les sceaux,
    /// la porte, le brouillard et (plus tard) les dialogues et la sauvegarde réagissent aux événements,
    /// sans se connaître entre eux.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] private PuzzleConfig puzzleConfig;

        public GameState State { get; private set; } = new GameState();

        /// <summary>La partie vient d'une sauvegarde.</summary>
        public bool Restored { get; private set; }
        public PuzzleConfig Config => puzzleConfig;

        /// <summary>Codes des énigmes de la partie en cours.</summary>
        public PuzzleCodes Codes => State.codes;

        /// <summary>Chiffre du fragment obtenu avec la rune de cet élément.</summary>
        public int Digit(Element e) => State.codes != null ? State.codes.digits[(int)e] : 0;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            // « Continuer » : on recharge la partie sauvegardée AVANT les Start() des autres objets,
            // qui lisent l'état pour se remettre en place (runes, sceaux, porte, brouillard, énigmes).
            if (GameSession.Mode == GameSession.StartMode.Continue)
            {
                var saved = SaveSystem.Load();
                if (saved != null) { State = saved; Restored = true; }
            }
            if (State.clues == null) State.clues = new System.Collections.Generic.List<string>();
            if (State.hintLevels == null || State.hintLevels.Length < 6) State.hintLevels = new int[6];
            // Sauvegardes d'avant l'ours : une rune active implique son code ; ordre d'activation reconstitué
            if (State.codeFound == null || State.codeFound.Length < 4) State.codeFound = new bool[4];
            if (State.awakeTime == null || State.awakeTime.Length < 4) State.awakeTime = new float[4];
            if (State.awakeOrder == null) State.awakeOrder = new System.Collections.Generic.List<int>();
            for (int i = 0; i < 4; i++)
            {
                if (State.solved[i]) State.codeFound[i] = true;
                if (State.solved[i] && !State.awakeOrder.Contains(i)) State.awakeOrder.Add(i);
            }
            State.awakeOrder.RemoveAll(i => i < 0 || i > 3 || !State.solved[i]);
            State.challenge = State.challenge || GameSession.Mode == GameSession.StartMode.Challenge;
            EnsureCodes();
        }

        /// <summary>Choisit les codes de la partie : ceux de la configuration, ou un tirage aléatoire.</summary>
        public void EnsureCodes(bool forceNew = false)
        {
            if (puzzleConfig == null) { Debug.LogError("[GameManager] PuzzleConfig manquant"); return; }
            var rng = new System.Random();
            if (forceNew || State.codes == null || !State.codes.IsValid)
            {
                bool random = puzzleConfig.randomCodes || PlayerPrefs.GetInt("settings.randomCodes", 0) == 1;
                State.codes = random ? PuzzleConfig.Generate(rng) : puzzleConfig.Defaults();
                // Rejouabilité : l'ordre des lanternes du Feu change à chaque nouvelle partie (jamais le même que la précédente)
                State.codes.fireOrder = NewFireOrder(rng);
                State.codes.sudoku = null;
                State.codes.earthStart = null;
                State.codes.coralCells = null; State.codes.coralShown = null;
                State.codes.tango = null;
                State.sudokuEntries = null;
                State.tangoEntries = null;
                State.coralMarks = null;
            }
            // Porte de la grotte : les blocs démarrent tournés au hasard à chaque partie (aucun bien orienté)
            if (State.codes.earthStart == null || State.codes.earthStart.Length != 4)
                do State.codes.earthStart = new[] { rng.Next(1, 4), rng.Next(1, 4), rng.Next(1, 4), rng.Next(1, 4) };
                while (System.Array.TrueForAll(State.codes.earthStart, q => q == State.codes.earthStart[0]));   // pas quatre blocs tournés pareil
            // Rejouabilité : un nouveau corail (démineur hexagonal) à chaque partie
            if (!State.codes.HasCoral)
            {
                var b = CoralGenerator.Generate(rng);
                State.codes.coralCells = b.cells;
                State.codes.coralShown = b.shown;
                State.coralMarks = null; State.coralMistakes = 0;
            }
            // Rejouabilité : une nouvelle grille soleils/lunes pour le coffre de la maison
            if (!State.codes.HasTango)
            {
                var t = TangoGenerator.Generate(rng);
                State.codes.tango = t.givens;
                State.codes.tangoSolution = t.solution;
                State.codes.tangoSigns = t.signs;
                State.tangoEntries = null;
            }
            // Rejouabilité : une nouvelle grille de sudoku à chaque partie (une sauvegarde d'avant le sudoku en reçoit une aussi)
            if (!State.codes.HasSudoku)
            {
                var p = SudokuGenerator.Generate(puzzleConfig.sudokuClues, rng);
                State.codes.sudoku = p.givens;
                State.codes.sudokuSolution = p.solution;
                State.sudokuEntries = null;
            }
        }

        private const string LastFireOrderKey = "fire.lastOrder";

        /// <summary>Permutation des 5 lanternes, différente de celle de la partie précédente.</summary>
        private static int[] NewFireOrder(System.Random rng)
        {
            string last = PlayerPrefs.GetString(LastFireOrderKey, "");
            int[] order;
            do
            {
                order = new[] { 0, 1, 2, 3, 4 };
                for (int i = order.Length - 1; i > 0; i--) { int j = rng.Next(i + 1); (order[i], order[j]) = (order[j], order[i]); }
            } while (string.Join("", order) == last);
            PlayerPrefs.SetString(LastFireOrderKey, string.Join("", order));
            PlayerPrefs.Save();
            return order;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!GamePause.IsPaused && !GameSession.InMenu) State.playTime += Time.deltaTime;
        }

        /// <summary>La rune de cet élément est active.</summary>
        public bool IsSolved(Element e) => State.IsSolved(e);
        /// <summary>L'énigme de cet élément est résolue (chiffre acquis), rune active ou non.</summary>
        public bool HasCode(Element e) => State.HasCode(e);

        /// <summary>Dernière rune activée (null si aucune).</summary>
        public Element? LastAwake => State.awakeOrder.Count > 0 ? (Element)State.awakeOrder[State.awakeOrder.Count - 1] : (Element?)null;
        /// <summary>Depuis combien de temps de jeu la rune est active (s).</summary>
        public float AwakeAge(Element e) => State.playTime - State.awakeTime[(int)e];

        private void MarkAwake(Element e)
        {
            State.solved[(int)e] = true;
            State.awakeOrder.Remove((int)e); State.awakeOrder.Add((int)e);
            State.awakeTime[(int)e] = State.playTime;
        }

        /// <summary>Une énigme est résolue : la rune s'éveille (une seule fois).</summary>
        public void SolveRune(Element e)
        {
            if (State.IsSolved(e)) return;
            State.codeFound[(int)e] = true;
            MarkAwake(e);
            EventBus.Publish(new RuneSolvedEvent(e, State.SolvedCount));
            EventBus.Publish(new FragmentObtainedEvent(e, Digit(e)));
        }

        /// <summary>Note un indice dans le carnet (une seule fois).</summary>
        public void AddClue(string key)
        {
            if (string.IsNullOrEmpty(key) || State.clues.Contains(key)) return;
            State.clues.Add(key);
            EventBus.Publish(new ClueFoundEvent(key));
        }

        /// <summary>Remet une rune et son énigme à zéro (outil de débogage).</summary>
        public void ResetRune(Element e)
        {
            if (!State.IsSolved(e) && !State.HasCode(e)) return;
            State.solved[(int)e] = false;
            State.codeFound[(int)e] = false;
            State.awakeOrder.Remove((int)e);
            State.doorOpened = false;
            EventBus.Publish(new RuneResetEvent(e, State.SolvedCount));
        }

        /// <summary>L'ours éteint la dernière rune activée : le code reste acquis. Renvoie l'élément éteint.</summary>
        public Element? ExtinguishLastRune()
        {
            var last = LastAwake;
            if (last == null) return null;
            var e = last.Value;
            State.solved[(int)e] = false;
            State.awakeOrder.Remove((int)e);
            State.doorOpened = false;
            EventBus.Publish(new RuneResetEvent(e, State.SolvedCount, byBear: true));
            return e;
        }

        /// <summary>Le joueur rallume une rune éteinte par l'ours (son énigme est déjà résolue).</summary>
        public bool RekindleRune(Element e)
        {
            if (State.IsSolved(e) || !State.HasCode(e)) return false;
            MarkAwake(e);
            EventBus.Publish(new RuneSolvedEvent(e, State.SolvedCount, rekindled: true));
            return true;
        }
    }
}
