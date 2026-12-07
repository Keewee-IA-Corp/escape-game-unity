using KiriNoShima.Core;
using KiriNoShima.Player;
using KiriNoShima.Puzzles;
using KiriNoShima.World;
using UnityEngine;

namespace KiriNoShima.Narrative
{
    /// <summary>
    /// Indices progressifs (3 niveaux) donnés par Sora :
    /// - à la demande (touche H, bouton tactile, (Y) manette) : le prochain niveau pour la zone la plus proche ;
    /// - automatiquement, après <see cref="idleDelay"/> secondes sans aucun progrès (premier niveau non encore vu).
    /// Seuls les indices demandés comptent pour l'écran de fin.
    /// </summary>
    public class HintSystem : MonoBehaviour
    {
        public enum Zone { Water = 0, Fire = 1, Wind = 2, Earth = 3, Final = 4, Boat = 5 }

        [SerializeField] private Transform[] zoneAnchors = new Transform[4];   // Eau, Feu, Vent, Terre
        [SerializeField] private float idleDelay = 240f;

        private float idle;
        private FirstPersonController player;
        private FinalAltarPuzzle altar;
        private bool bellRung;

        private void Start()
        {
            player = FindAnyObjectByType<FirstPersonController>();
            altar = FindAnyObjectByType<FinalAltarPuzzle>();
            var st = GameManager.Instance.State;
            if (st.hintLevels == null || st.hintLevels.Length < 6) st.hintLevels = new int[6];
        }

        private void OnEnable()
        {
            EventBus.Subscribe<PuzzleProgressEvent>(Reset1);
            EventBus.Subscribe<RuneSolvedEvent>(Reset2);
            EventBus.Subscribe<DoorOpenedEvent>(Reset3);
            EventBus.Subscribe<FinalPuzzleSolvedEvent>(Reset4);
            EventBus.Subscribe<BellRungEvent>(OnBell);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<PuzzleProgressEvent>(Reset1);
            EventBus.Unsubscribe<RuneSolvedEvent>(Reset2);
            EventBus.Unsubscribe<DoorOpenedEvent>(Reset3);
            EventBus.Unsubscribe<FinalPuzzleSolvedEvent>(Reset4);
            EventBus.Unsubscribe<BellRungEvent>(OnBell);
        }

        private void Reset1(PuzzleProgressEvent e) => idle = 0f;
        private void Reset2(RuneSolvedEvent e) => idle = 0f;
        private void Reset3(DoorOpenedEvent e) => idle = 0f;
        private void Reset4(FinalPuzzleSolvedEvent e) => idle = 0f;
        private void OnBell(BellRungEvent e) { idle = 0f; bellRung = true; }

        private void Update()
        {
            if (GamePause.IsPaused || UIState.ModalOpen || player == null || player.IsBlocked) return;
            var input = GameInput.Instance;
            if (input != null && input.HintPressed) { Give(requested: true); idle = 0f; return; }
            idle += Time.deltaTime;
            if (idle >= idleDelay) { Give(requested: false); idle = 0f; }
        }

        /// <summary>Donne le prochain indice pour la zone pertinente.</summary>
        public void Give(bool requested)
        {
            var gm = GameManager.Instance; var st = gm.State;
            // Une rune éteinte par l'ours : le plus utile est de la rallumer
            if (!bellRung && !st.doorOpened)
                foreach (var el in ElementInfo.All)
                    if (gm.HasCode(el) && !gm.IsSolved(el))
                    {
                        if (requested) st.hintsUsed++;
                        DialogueManager.Instance?.Say(Loc.T("hint.prefix") + Loc.F("hint.rekindle", Loc.T("element.of." + el)), 8f, urgent: requested);
                        return;
                    }
            Zone zone;
            if (bellRung) zone = Zone.Boat;
            else if (st.SolvedCount >= 4) zone = altar != null && altar.IsSolved ? Zone.Boat : Zone.Final;
            else zone = NearestUnsolved(gm);

            int max = zone == Zone.Boat ? 1 : 3;
            int lvl = st.hintLevels[(int)zone];
            if (!requested && lvl >= 1) return;                     // l'aide automatique ne donne que le 1er niveau
            if (requested) lvl = Mathf.Min(lvl + 1, max); else lvl = 1;
            st.hintLevels[(int)zone] = Mathf.Max(st.hintLevels[(int)zone], lvl);
            if (requested) st.hintsUsed++;

            string key = KeyFor(gm, zone, lvl);
            var dm = DialogueManager.Instance;
            if (dm != null) dm.Say(Loc.T("hint.prefix") + Loc.T(key), 8f, urgent: requested);
        }

        private Zone NearestUnsolved(GameManager gm)
        {
            Zone best = Zone.Water; float bestD = float.MaxValue;
            for (int i = 0; i < 4; i++)
            {
                if (gm.IsSolved((Element)i) || zoneAnchors[i] == null) continue;
                float d = Vector3.Distance(player.transform.position, zoneAnchors[i].position);
                if (d < bestD) { bestD = d; best = (Zone)i; }
            }
            return best;
        }

        private static string KeyFor(GameManager gm, Zone zone, int lvl)
        {
            // Terre : tant que la porte de la grotte est fermée, les indices portent sur les quatre blocs
            if (zone == Zone.Earth && !gm.State.caveDoorOpen && Loc.Has($"hint.EarthDoor.{lvl}")) return $"hint.EarthDoor.{lvl}";
            // Eau : une fois les vasques partagées, les indices portent sur le corail sous le ponton
            if (zone == Zone.Water && gm.State.waterBasinsDone && Loc.Has($"hint.WaterCoral.{lvl}")) return $"hint.WaterCoral.{lvl}";
            if (zone < Zone.Final && gm.Config != null && gm.Config.hints != null && gm.Config.hints.Length > (int)zone)
            {
                var h = gm.Config.hints[(int)zone];
                string k = lvl == 1 ? h.level1 : lvl == 2 ? h.level2 : h.level3;
                if (!string.IsNullOrEmpty(k) && Loc.Has(k)) return k;   // la configuration contient des clés de localisation
            }
            return $"hint.{zone}.{lvl}";
        }
    }
}
