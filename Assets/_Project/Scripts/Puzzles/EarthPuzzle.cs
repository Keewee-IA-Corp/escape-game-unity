using System.Collections;
using KiriNoShima.Core;
using KiriNoShima.Interaction;
using KiriNoShima.Player;
using KiriNoShima.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace KiriNoShima.Puzzles
{
    /// <summary>
    /// Rune de la Terre 土 — sudoku gravé dans la roche, au fond de la grotte.
    /// Une nouvelle grille à solution unique est tirée à chaque partie (<see cref="PuzzleCodes.sudoku"/>).
    /// Le joueur s'approche de la stèle et interagit : la vue se cale face à la grille, la souris est libérée.
    /// - Choisir une case : clic / toucher, flèches, ZQSD ou WASD, croix de la manette.
    /// - Graver : chiffres 1 à 9 (rangée du haut ou pavé numérique), pavé à l'écran, (A) fait défiler.
    /// - Effacer : Retour arrière, Suppr, 0, bouton « Effacer », (X).
    /// - Quitter : Échap, clic droit, [E], bouton « Quitter », (B).
    /// Un chiffre déjà présent dans sa ligne, sa colonne ou son bloc rougeoie. Grille pleine et juste : la rune s'éveille.
    /// </summary>
    public class EarthPuzzle : PuzzleBase, IInteractable
    {
        [SerializeField] private Transform grid;                       // centre de la grille ; +z s'enfonce dans la roche
        [SerializeField] private float cellSize = 0.23f;
        [SerializeField] private TextMeshPro[] cells = new TextMeshPro[81];
        [SerializeField] private Material carvedMaterial;             // chiffres de départ : creusés, sombres
        [SerializeField] private Material glowMaterial;               // chiffres du joueur : lumineux
        [SerializeField] private Renderer selector;
        [SerializeField] private Renderer carving;                    // traits gravés : s'illuminent à la résolution
        [SerializeField] private Light glowLight;
        [SerializeField] private float viewDistance = 2.3f;
        [SerializeField] private Color givenColor = new Color(0.2f, 0.12f, 0.07f);
        [SerializeField] private Color entryColor = new Color(1f, 0.74f, 0.32f);
        [SerializeField] private Color conflictColor = new Color(1f, 0.28f, 0.16f);
        [SerializeField] private Color solvedGlow = new Color(1f, 0.62f, 0.22f);

        private int[] givens, solution, entries;
        private int selected = -1;
        private bool focused, leaving, celebrating;
        private float blend;
        private int enterFrame;
        private Transform cam;
        private Vector3 camLocalPos, camFromPos;
        private Quaternion camLocalRot, camFromRot, camRot;
        private Vector3 camPos;
        private FirstPersonController player;
        private CanvasGroup pad;
        private RectTransform padPanel;
        private TextMeshProUGUI helpText;
        private float baseLight;
        private MaterialPropertyBlock mpb;
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        /// <summary>La vue est calée sur la grille.</summary>
        public bool IsFocused => focused && !leaving;
        public int Selected => selected;
        public int[] Givens => givens;
        public int[] Solution => solution;
        public int ValueAt(int i) => givens[i] != 0 ? givens[i] : entries[i];

        public string Prompt => Loc.T("prompt.stele");
        public bool CanInteract => !IsSolved && !focused && givens != null && isActiveAndEnabled;

        // ------------------------------------------------------------------ Mise en place

        protected override void Setup()
        {
            mpb = new MaterialPropertyBlock();
            if (glowLight != null) baseLight = glowLight.intensity;
            var codes = Codes;
            if (codes == null || !codes.HasSudoku) { Debug.LogError("[EarthPuzzle] pas de grille de sudoku dans les codes"); return; }
            givens = codes.sudoku; solution = codes.sudokuSolution;
            var st = GameManager.Instance.State;
            if (st.sudokuEntries == null || st.sudokuEntries.Length != 81) st.sudokuEntries = new int[81];
            entries = st.sudokuEntries;
            for (int i = 0; i < 81; i++) if (givens[i] != 0) entries[i] = 0;
            BuildPad();
            SetGlow(0f);
            Refresh();
        }

        public override void ResetPuzzle()
        {
            StopAllCoroutines();
            celebrating = false;
            if (entries != null) System.Array.Clear(entries, 0, 81);
            SetGlow(0f);
            Refresh();
        }

        protected override void ShowSolved(bool instant)
        {
            if (entries != null && solution != null)
                for (int i = 0; i < 81; i++) if (givens[i] == 0) entries[i] = solution[i];
            SetGlow(1f);
            Refresh();
            if (focused && !celebrating) Leave();
        }

        // ------------------------------------------------------------------ Vue rapprochée

        public void Interact(PlayerInteractor interactor) => Enter();

        public void Enter()
        {
            if (focused || IsSolved || givens == null) return;
            player = FindAnyObjectByType<FirstPersonController>();
            var c = Camera.main; if (c == null) return;
            cam = c.transform;
            camLocalPos = cam.localPosition; camLocalRot = cam.localRotation;
            camFromPos = cam.position; camFromRot = cam.rotation;
            focused = true; leaving = false; blend = 0f; enterFrame = Time.frameCount;
            if (player != null) player.Block();
            UIState.PushModal();
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            if (selected < 0) selected = FirstEmpty();
            ShowPad(true);
            Clues.Add("clue.sudoku");
            Refresh();
        }

        public void Leave()
        {
            if (!focused || leaving) return;
            leaving = true;
            ShowPad(false);
            Refresh();
        }

        private void Finish()
        {
            focused = false; leaving = false;
            cam.localPosition = camLocalPos; cam.localRotation = camLocalRot;
            if (player != null) { player.Unblock(); player.SetView(player.Yaw, player.Pitch); }
            UIState.PopModal();
            // La souris sera recapturée tout de suite (ou au prochain clic, exigence du navigateur pour le Pointer Lock)
            if (GameInput.Instance == null || GameInput.Instance.LastDevice != InputDeviceKind.Touch)
            { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
            Refresh();
        }

        // Un peu en retrait et plus bas que le centre : la grille monte à l'écran, le bas reste aux sous-titres et à l'aide
        private Vector3 ViewPos => grid.position - grid.forward * viewDistance * 1.12f + Vector3.down * 0.24f;
        private Quaternion ViewRot => Quaternion.LookRotation(grid.forward, Vector3.up);

        private void LateUpdate()
        {
            if (!focused || cam == null) return;
            blend = leaving ? blend - Time.unscaledDeltaTime / 0.4f : Mathf.Min(1f, blend + Time.unscaledDeltaTime / 0.5f);
            if (leaving && blend <= 0f) { Finish(); return; }
            float k = Mathf.SmoothStep(0f, 1f, blend);
            camPos = Vector3.Lerp(camFromPos, ViewPos, k); camRot = Quaternion.Slerp(camFromRot, ViewRot, k);
            cam.SetPositionAndRotation(camPos, camRot);
            if (pad != null) pad.alpha = leaving ? 0f : Mathf.Clamp01(blend * 2f - 0.6f);
        }

        private void Update()
        {
            if (!focused || leaving || celebrating || GamePause.IsPaused || Time.frameCount <= enterFrame + 1) return;
            // Le contrôleur du joueur replace la caméra à hauteur de tête pendant son Update (balancement) : selon l'ordre
            // des scripts, le clic serait projeté depuis la tête (une case trop bas). On remet d'abord la pose de la vue rapprochée.
            if (cam != null) cam.SetPositionAndRotation(camPos, camRot);
            var input = GameInput.Instance;
            var kb = Keyboard.current; var gp = Gamepad.current;
            if (input != null && (input.CancelPressed || input.PausePressed)) { Leave(); return; }
            if (kb != null && kb.eKey.wasPressedThisFrame) { Leave(); return; }
            if (helpText != null) helpText.text = Loc.T(input != null && input.LastDevice == InputDeviceKind.Touch ? "ui.sudoku.help.touch"
                : input != null && input.LastDevice == InputDeviceKind.Gamepad ? "ui.sudoku.help.pad" : "ui.sudoku.help");

            // Déplacement de la sélection (positions physiques : ZQSD sur AZERTY = WASD)
            if (kb != null)
            {
                if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) Move(0, -1);
                if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) Move(0, 1);
                if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) Move(-1, 0);
                if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) Move(1, 0);
                for (int d = 1; d <= 9; d++)
                    if (kb[(Key)((int)Key.Digit1 + d - 1)].wasPressedThisFrame || kb[(Key)((int)Key.Numpad1 + d - 1)].wasPressedThisFrame) Write(d);
                if (kb.backspaceKey.wasPressedThisFrame || kb.deleteKey.wasPressedThisFrame || kb.digit0Key.wasPressedThisFrame || kb.numpad0Key.wasPressedThisFrame) Write(0);
            }
            if (gp != null)
            {
                if (gp.dpad.up.wasPressedThisFrame) Move(0, -1);
                if (gp.dpad.down.wasPressedThisFrame) Move(0, 1);
                if (gp.dpad.left.wasPressedThisFrame) Move(-1, 0);
                if (gp.dpad.right.wasPressedThisFrame) Move(1, 0);
                if (gp.buttonSouth.wasPressedThisFrame && selected >= 0 && givens[selected] == 0) Write((entries[selected] + 1) % 10);
                if (gp.buttonWest.wasPressedThisFrame) Write(0);
            }

            // Clic ou toucher sur la grille (hors du pavé à l'écran)
            Vector2? press = null;
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) press = Mouse.current.position.ReadValue();
            var ts = Touchscreen.current;
            if (ts != null && ts.primaryTouch.press.wasPressedThisFrame) { press = ts.primaryTouch.position.ReadValue(); input?.MarkTouch(); }
            if (press.HasValue && !OverPad(press.Value)) { int i = CellAt(press.Value); if (i >= 0) Select(i); }
        }

        // ------------------------------------------------------------------ Grille

        /// <summary>Sélectionne une case (0..80).</summary>
        public void Select(int i)
        {
            if (i < 0 || i >= 81) return;
            selected = i;
            AudioTick(0.12f);
            Refresh();
        }

        private void Move(int dx, int dy)
        {
            if (selected < 0) { Select(FirstEmpty()); return; }
            int r = (SudokuGenerator.Row(selected) + dy + 9) % 9, c = (SudokuGenerator.Col(selected) + dx + 9) % 9;
            Select(r * 9 + c);
        }

        /// <summary>Grave (1..9) ou efface (0) le chiffre de la case sélectionnée.</summary>
        public void Write(int digit)
        {
            if (IsSolved || celebrating || selected < 0) return;
            if (givens[selected] != 0) { EventBus.Publish(new ShowMessageEvent("msg.earth.fixed")); return; }
            if (entries[selected] == digit) return;
            entries[selected] = digit;
            var at = CellWorld(selected);
            if (digit != 0) KiriNoShima.Audio.AudioManager.PlayAt(KiriNoShima.Audio.SynthAudio.StoneGrind(), at, 0.35f, 0.15f);
            else AudioTick(0.25f);
            Progress();
            Refresh();
            Check();
        }

        private void Check()
        {
            var g = Current();
            for (int i = 0; i < 81; i++) if (g[i] == 0) return;
            if (SudokuGenerator.RespectsRules(g)) StartCoroutine(Celebrate());
            else EventBus.Publish(new ShowMessageEvent("msg.earth.wrong"));
        }

        private IEnumerator Celebrate()
        {
            celebrating = true;
            selected = -1;
            ShowPad(false);
            Refresh();
            KiriNoShima.Audio.AudioManager.PlayAt(KiriNoShima.Audio.SynthAudio.StoneGrind(), grid.position, 0.9f, 0.05f);
            for (float t = 0; t < 1.4f; t += Time.deltaTime) { SetGlow(Mathf.SmoothStep(0f, 1f, t / 1.4f)); yield return null; }
            celebrating = false;
            Solve();
            yield return new WaitForSeconds(0.6f);
            Leave();
        }

        private int[] Current()
        {
            var g = new int[81];
            for (int i = 0; i < 81; i++) g[i] = ValueAt(i);
            return g;
        }

        private int FirstEmpty()
        {
            for (int i = 0; i < 81; i++) if (givens[i] == 0 && entries[i] == 0) return i;
            return 40;
        }

        private void Refresh()
        {
            if (givens == null) return;
            var g = Current();
            var bad = SudokuGenerator.Conflicts(g, givens);
            for (int i = 0; i < 81; i++)
            {
                var t = cells[i]; if (t == null) continue;
                int v = g[i];
                t.text = v == 0 ? "" : v.ToString();
                bool fixedCell = givens[i] != 0;
                t.fontSharedMaterial = fixedCell ? carvedMaterial : glowMaterial;
                t.color = fixedCell ? givenColor : IsSolved ? solvedGlow : bad[i] ? conflictColor : entryColor;
            }
            if (selector != null)
            {
                bool show = focused && !leaving && selected >= 0 && !IsSolved;
                selector.enabled = show;
                if (show)
                {
                    selector.transform.localPosition = CellLocal(selected) + new Vector3(0, 0, -0.006f);
                    selector.GetPropertyBlock(mpb ??= new MaterialPropertyBlock());
                    mpb.SetColor("_BaseColor", givens[selected] != 0 ? new Color(0.5f, 0.45f, 0.4f, 0.5f) : bad[selected] ? new Color(1f, 0.35f, 0.2f, 0.8f) : new Color(1f, 0.75f, 0.35f, 0.8f));
                    selector.SetPropertyBlock(mpb);
                }
            }
        }

        private Vector3 CellLocal(int i) => new Vector3((SudokuGenerator.Col(i) - 4) * cellSize, (4 - SudokuGenerator.Row(i)) * cellSize, 0f);
        private Vector3 CellWorld(int i) => grid.TransformPoint(CellLocal(i));

        /// <summary>Case sous un point de l'écran (-1 si hors de la grille).</summary>
        public int CellAt(Vector2 screen)
        {
            var c = Camera.main; if (c == null) return -1;
            var ray = c.ScreenPointToRay(screen);
            var plane = new Plane(-grid.forward, grid.position);
            if (!plane.Raycast(ray, out float d)) return -1;
            var local = grid.InverseTransformPoint(ray.GetPoint(d));
            int col = Mathf.FloorToInt(local.x / cellSize + 4.5f), row = Mathf.FloorToInt(4.5f - local.y / cellSize);
            return col < 0 || col > 8 || row < 0 || row > 8 ? -1 : row * 9 + col;
        }

        /// <summary>Position à l'écran du centre d'une case (sondes de test).</summary>
        public Vector2 CellScreen(int i) => Camera.main.WorldToScreenPoint(CellWorld(i));

        private void SetGlow(float k)
        {
            if (carving != null)
            {
                carving.GetPropertyBlock(mpb ??= new MaterialPropertyBlock());
                mpb.SetColor(EmissionColor, solvedGlow * (0.02f + k * 2.2f));
                carving.SetPropertyBlock(mpb);
            }
            if (glowLight != null) glowLight.intensity = baseLight * (1f + 1.2f * k);
        }

        private void AudioTick(float vol) => KiriNoShima.Audio.AudioManager.UIClick();

        // ------------------------------------------------------------------ Pavé à l'écran (souris et tactile)

        private void BuildPad()
        {
            if (pad != null) return;
            UIKit.EnsureEventSystem();
            var canvas = UIKit.Canvas("SudokuPad", 30, transform);
            pad = canvas.gameObject.AddComponent<CanvasGroup>();
            padPanel = UIKit.Panel("Pad", canvas, Vector2.zero, new Vector2(400, 640), new Color(0.03f, 0.03f, 0.04f, 0.72f)).rectTransform;
            padPanel.anchorMin = padPanel.anchorMax = new Vector2(1f, 0.5f);
            padPanel.pivot = new Vector2(1f, 0.5f);
            padPanel.anchoredPosition = new Vector2(-40f, 30f);
            UIKit.Label(padPanel, "ui.sudoku.title", 34, new Vector2(0, 275), new Vector2(380, 60), UIKit.Gold);
            for (int d = 1; d <= 9; d++)
            {
                int digit = d;
                UIKit.Button(padPanel, d.ToString(), new Vector2(((d - 1) % 3 - 1) * 118f, 160f - (d - 1) / 3 * 118f), new Vector2(106, 106), () => Write(digit), 54);
            }
            UIKit.Button(padPanel, "ui.sudoku.clear", new Vector2(0, -215), new Vector2(340, 70), () => Write(0), 30);
            UIKit.Button(padPanel, "ui.sudoku.leave", new Vector2(0, -290), new Vector2(340, 56), Leave, 26);
            var help = UIKit.Rect("Help", canvas, Vector2.zero, new Vector2(1500, 70));
            help.anchorMin = help.anchorMax = new Vector2(0.5f, 0f); help.anchoredPosition = new Vector2(0, 50);
            var bg = help.gameObject.AddComponent<Image>(); bg.color = new Color(0.03f, 0.03f, 0.04f, 0.6f); bg.raycastTarget = false;
            helpText = UIKit.Label(help, "ui.sudoku.help", 26, Vector2.zero, new Vector2(1480, 70), UIKit.Ink);
            ShowPad(false);
        }

        private void ShowPad(bool on)
        {
            if (pad == null) return;
            pad.alpha = on ? pad.alpha : 0f;
            pad.blocksRaycasts = on; pad.interactable = on;
        }

        private bool OverPad(Vector2 screen) => padPanel != null && pad.blocksRaycasts && RectTransformUtility.RectangleContainsScreenPoint(padPanel, screen, null);
    }
}
