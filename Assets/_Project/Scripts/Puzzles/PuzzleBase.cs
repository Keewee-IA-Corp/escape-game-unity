using System;
using KiriNoShima.Core;
using UnityEngine;
using UnityEngine.Events;

namespace KiriNoShima.Puzzles
{
    /// <summary>
    /// Base commune des énigmes. Une énigme connaît son élément, lit ses valeurs dans les codes
    /// de la partie (<see cref="GameManager.Codes"/>), et signale sa résolution au <see cref="GameManager"/>
    /// (qui éveille la rune). Elle se met aussi à jour si sa rune est éveillée ou réinitialisée
    /// par un autre moyen (sauvegarde, menu de débogage).
    /// </summary>
    public abstract class PuzzleBase : MonoBehaviour
    {
        [SerializeField] protected Element element;
        [SerializeField] private UnityEvent onSolved = new UnityEvent();
        [SerializeField] private UnityEvent onFailed = new UnityEvent();

        public event Action<PuzzleBase> Solved;
        public event Action<PuzzleBase> Failed;

        public Element Element => element;
        public bool IsSolved { get; private set; }

        protected PuzzleCodes Codes => GameManager.Instance != null ? GameManager.Instance.Codes : null;

        protected virtual void OnEnable()
        {
            EventBus.Subscribe<RuneSolvedEvent>(OnRuneSolved);
            EventBus.Subscribe<RuneResetEvent>(OnRuneReset);
        }

        protected virtual void OnDisable()
        {
            EventBus.Unsubscribe<RuneSolvedEvent>(OnRuneSolved);
            EventBus.Unsubscribe<RuneResetEvent>(OnRuneReset);
        }

        protected virtual void Start()
        {
            Setup();
            if (GameManager.Instance != null && GameManager.Instance.HasCode(element))
            {
                IsSolved = true;
                ShowSolved(instant: true);
            }
        }

        /// <summary>Applique les codes de la partie au monde (indices, état initial).</summary>
        protected abstract void Setup();

        /// <summary>Remet l'énigme dans son état de départ.</summary>
        public abstract void ResetPuzzle();

        /// <summary>Affiche l'état résolu (lotus ouverts, lanternes allumées…).</summary>
        protected virtual void ShowSolved(bool instant) { }

        protected void Solve()
        {
            if (IsSolved) return;
            IsSolved = true;
            ShowSolved(instant: false);
            onSolved.Invoke();
            Solved?.Invoke(this);
            if (GameManager.Instance != null) GameManager.Instance.SolveRune(element);
        }

        protected void Fail(string message)
        {
            if (!string.IsNullOrEmpty(message)) EventBus.Publish(new ShowMessageEvent(message));
            onFailed.Invoke();
            Failed?.Invoke(this);
            EventBus.Publish(new PuzzleFailedEvent(element));
        }

        /// <summary>Signale au système d'indices que le joueur progresse sur cette énigme.</summary>
        protected void Progress() => EventBus.Publish(new PuzzleProgressEvent(element));

        private void OnRuneSolved(RuneSolvedEvent e)
        {
            if (e.Element != element || IsSolved) return;
            IsSolved = true;
            ShowSolved(instant: true);
        }

        private void OnRuneReset(RuneResetEvent e)
        {
            if (e.Element != element || e.ByBear) return;   // l'ours éteint la rune, pas l'énigme
            IsSolved = false;
            ResetPuzzle();
        }
    }
}
