using KiriNoShima.Core;
using KiriNoShima.Player;
using KiriNoShima.World;
using UnityEngine;

namespace KiriNoShima.Narrative
{
    /// <summary>
    /// Sauvegarde automatique (une seule partie, dans PlayerPrefs) :
    /// après chaque rune, à l'ouverture de la porte et du coffret, à la pause, et toutes les 60 s.
    /// La partie est effacée une fois terminée. Le mode Défi n'est pas sauvegardé (il se joue d'une traite).
    /// Au chargement (« Continuer »), <see cref="GameManager"/> a déjà relu l'état ; ici on replace le joueur
    /// à son dernier point sûr.
    /// </summary>
    public class SaveManager : MonoBehaviour
    {
        [SerializeField] private float autosaveInterval = 60f;

        private float timer;
        private bool finished;

        private bool Enabled => !finished && !GameSession.InMenu && GameManager.Instance != null && !GameManager.Instance.State.challenge;

        private void OnEnable()
        {
            EventBus.Subscribe<RuneSolvedEvent>(OnRune);
            EventBus.Subscribe<RuneResetEvent>(OnRuneReset);
            EventBus.Subscribe<DoorOpenedEvent>(OnDoor);
            EventBus.Subscribe<CaveDoorOpenedEvent>(OnCaveDoor);
            EventBus.Subscribe<WaterBasinsDoneEvent>(OnBasins);
            EventBus.Subscribe<FinalPuzzleSolvedEvent>(OnFinal);
            EventBus.Subscribe<PauseChangedEvent>(OnPause);
            EventBus.Subscribe<EndingStartedEvent>(OnEnding);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<RuneSolvedEvent>(OnRune);
            EventBus.Unsubscribe<RuneResetEvent>(OnRuneReset);
            EventBus.Unsubscribe<DoorOpenedEvent>(OnDoor);
            EventBus.Unsubscribe<CaveDoorOpenedEvent>(OnCaveDoor);
            EventBus.Unsubscribe<WaterBasinsDoneEvent>(OnBasins);
            EventBus.Unsubscribe<FinalPuzzleSolvedEvent>(OnFinal);
            EventBus.Unsubscribe<PauseChangedEvent>(OnPause);
            EventBus.Unsubscribe<EndingStartedEvent>(OnEnding);
        }

        private void Start()
        {
            var gm = GameManager.Instance;
            if (gm == null || !gm.Restored) return;
            var st = gm.State;
            var player = FindAnyObjectByType<FirstPersonController>();
            if (player != null && st.hasSafePoint) player.Teleport(st.safePoint + Vector3.up * 0.1f, st.safeYaw, 0f);
        }

        private void OnRune(RuneSolvedEvent e) => Save(announce: !e.Rekindled);
        private void OnRuneReset(RuneResetEvent e) { if (e.ByBear) Save(announce: false); }
        private void OnDoor(DoorOpenedEvent e) => Save(announce: false);
        private void OnCaveDoor(CaveDoorOpenedEvent e) => Save(announce: false);
        private void OnBasins(WaterBasinsDoneEvent e) => Save(announce: false);
        private void OnFinal(FinalPuzzleSolvedEvent e) => Save(announce: false);
        private void OnPause(PauseChangedEvent e) { if (e.Paused) Save(announce: false); }

        private void OnEnding(EndingStartedEvent e)
        {
            finished = true;
            SaveSystem.Delete();
        }

        private void Update()
        {
            if (!Enabled || GamePause.IsPaused) return;
            timer += Time.deltaTime;
            if (timer >= autosaveInterval) Save(announce: false);
        }

        public void Save(bool announce)
        {
            if (!Enabled) return;
            timer = 0f;
            SaveSystem.Save(GameManager.Instance.State);
            if (announce) StartCoroutine(Announce());
        }

        private System.Collections.IEnumerator Announce()
        {
            // Après le message « La pierre s'éveille… » et le fragment
            yield return new WaitForSeconds(9f);
            EventBus.Publish(new ShowMessageEvent("msg.saved", 2.5f));
        }
    }
}
