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

        public GameState State { get; private set; } = new GameState();

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!GamePause.IsPaused) State.playTime += Time.deltaTime;
        }

        public bool IsSolved(Element e) => State.IsSolved(e);

        /// <summary>Une énigme est résolue : la rune s'éveille (une seule fois).</summary>
        public void SolveRune(Element e)
        {
            if (State.IsSolved(e)) return;
            State.solved[(int)e] = true;
            EventBus.Publish(new RuneSolvedEvent(e, State.SolvedCount));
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
