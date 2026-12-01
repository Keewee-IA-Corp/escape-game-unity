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
            State.challenge = State.challenge || GameSession.Mode == GameSession.StartMode.Challenge;
            EnsureCodes();
        }

        /// <summary>Choisit les codes de la partie : ceux de la configuration, ou un tirage aléatoire.</summary>
        public void EnsureCodes(bool forceNew = false)
        {
            if (!forceNew && State.codes != null && State.codes.IsValid) return;
            if (puzzleConfig == null) { Debug.LogError("[GameManager] PuzzleConfig manquant"); return; }
            bool random = puzzleConfig.randomCodes || PlayerPrefs.GetInt("settings.randomCodes", 0) == 1;
            State.codes = random ? PuzzleConfig.Generate(new System.Random()) : puzzleConfig.Defaults();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!GamePause.IsPaused && !GameSession.InMenu) State.playTime += Time.deltaTime;
        }

        public bool IsSolved(Element e) => State.IsSolved(e);

        /// <summary>Une énigme est résolue : la rune s'éveille (une seule fois).</summary>
        public void SolveRune(Element e)
        {
            if (State.IsSolved(e)) return;
            State.solved[(int)e] = true;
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

        /// <summary>Remet une rune à zéro (outil de débogage).</summary>
        public void ResetRune(Element e)
        {
            if (!State.IsSolved(e)) return;
            State.solved[(int)e] = false;
            State.doorOpened = false;
            EventBus.Publish(new RuneResetEvent(e, State.SolvedCount));
        }
    }
}
