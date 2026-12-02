using KiriNoShima.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KiriNoShima.Core
{
    /// <summary>
    /// Menu de débogage (touche F1), seulement dans l'éditeur et les builds de développement :
    /// résoudre / réinitialiser chaque rune, ouvrir la porte, faire avancer ou reculer le brouillard.
    /// </summary>
    public class DebugMenu : MonoBehaviour
    {
        private bool visible;

        /// <summary>Vrai quand le menu est ouvert (le CursorManager ne met alors pas le jeu en pause).</summary>
        public static bool IsOpen { get; private set; }
        private Rect window = new Rect(20, 60, 320, 400);

        private void Awake()
        {
            // Phase 10 : plus d'accès par « ?debug » dans le build publié (il servait aux tests en ligne pendant le développement)
            if (!Application.isEditor && !Debug.isDebugBuild) enabled = false;
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.f1Key.wasPressedThisFrame)
            {
                visible = !visible;
                IsOpen = visible;
                Cursor.lockState = visible ? CursorLockMode.None : CursorLockMode.Locked;
                Cursor.visible = visible;
            }
        }

        private void OnGUI()
        {
            if (!visible) return;
            window = GUI.Window(4242, window, Draw, "Débogage (F1)");
        }

        private void Draw(int id)
        {
            var gm = GameManager.Instance;
            var fog = FindAnyObjectByType<FogController>();
            GUILayout.Label(gm != null ? $"Runes éveillées : {gm.State.SolvedCount}/4 — temps {gm.State.playTime:F0} s" : "Pas de GameManager");
            if (gm != null)
                foreach (var e in ElementInfo.All)
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Label($"{ElementInfo.Kanji(e)} {e}", GUILayout.Width(110));
                    GUI.enabled = !gm.IsSolved(e);
                    if (GUILayout.Button("Résoudre")) gm.SolveRune(e);
                    GUI.enabled = gm.IsSolved(e);
                    if (GUILayout.Button("Réinit.")) gm.ResetRune(e);
                    GUI.enabled = true;
                    GUILayout.EndHorizontal();
                }
            if (gm != null && GUILayout.Button("Tout résoudre")) foreach (var e in ElementInfo.All) gm.SolveRune(e);
            var door = FindAnyObjectByType<MainDoor>();
            if (door != null && GUILayout.Button(door.IsOpen ? "Fermer la porte" : "Ouvrir la porte")) door.SetOpen(!door.IsOpen, instant: false);
            var altar = FindAnyObjectByType<KiriNoShima.Puzzles.FinalAltarPuzzle>();
            if (altar != null && !altar.IsSolved && GUILayout.Button("Ouvrir le coffret de l'autel")) altar.DebugSolve();
            var boat = FindAnyObjectByType<BoatSummoner>();
            if (boat != null && GUILayout.Button("Faire sonner la clochette (barque)")) boat.DebugSummon();
            var bear = FindAnyObjectByType<BearController>();
            if (bear != null && gm != null)
            {
                GUILayout.Label($"Ours : {bear.Current}, {gm.State.bearTimer:F0}/{bear.Interval:F0} s, averti={gm.State.bearWarned}");
                if (GUILayout.Button("Réveiller l'ours")) bear.DebugWakeNow();
            }
            if (fog != null)
            {
                GUILayout.Label($"Brouillard : palier {fog.Stage}, marge {fog.Margin:F1} m");
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Avancer −10 m")) fog.DebugAddMargin(-10f);
                if (GUILayout.Button("Reculer +10 m")) fog.DebugAddMargin(10f);
                GUILayout.EndHorizontal();
            }
            GUI.DragWindow();
        }
    }
}
