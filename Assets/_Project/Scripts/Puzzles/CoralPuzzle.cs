using System.Collections;
using KiriNoShima.Audio;
using KiriNoShima.Core;
using KiriNoShima.Player;
using KiriNoShima.UI;
using KiriNoShima.World;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace KiriNoShima.Puzzles
{
    /// <summary>
    /// Rune de l'Eau 水, seconde partie — le corail aux perles, sous le ponton.
    /// Une grande plaque de corail est prise entre deux pieux du ponton. Ses alvéoles hexagonales cachent des perles.
    /// Une alvéole vide dévoilée indique combien de perles touchent ses six côtés. Le joueur marque les perles
    /// et dévoile les alvéoles vides par déduction (grille tirée à chaque partie, toujours résoluble sans deviner).
    /// - Perle : clic gauche, (A), Espace / Entrée, bouton « Perle ».
    /// - Vide : clic droit, (X), Retour / Suppr, bouton « Vide ».
    /// - Choisir une alvéole : survol / toucher, flèches, ZQSD ou WASD, croix de la manette.
    /// - Quitter : Échap, [E], (B), bouton « Quitter ».
    /// Une erreur ne change rien à la grille (elle est comptée). Toutes les perles trouvées : le corail s'illumine,
    /// le joueur remonte au bout du ponton, face à l'île, et la rune s'éveille.
    /// </summary>
    public class CoralPuzzle : PuzzleBase
    {
        [SerializeField] private Transform board;                     // centre de la grille ; +z s'enfonce dans le corail
        [SerializeField] private float cellSize = 0.165f;             // rayon d'une alvéole
        [SerializeField] private Renderer[] cells = new Renderer[37];
        [SerializeField] private TextMeshPro[] numbers = new TextMeshPro[37];
        [SerializeField] private Renderer[] pearls = new Renderer[37];
        [SerializeField] private Renderer selector;
        [SerializeField] private Renderer plate;
        [SerializeField] private Light glowLight;
        [SerializeField] private float viewDistance = 2.35f;

        [Header("Palette aquatique")]
        [SerializeField] private Color hiddenColor = new Color(0.98f, 0.76f, 0.8f);      // rose pâle
        [SerializeField] private Color emptyColor = new Color(0.95f, 0.86f, 0.66f);     // sable
        [SerializeField] private Color pearlCellColor = new Color(0.22f, 0.58f, 1f);       // bleu
        [SerializeField] private Color numberColor = new Color(0.06f, 0.2f, 0.42f);
        [SerializeField] private Color mistakeColor = new Color(1f, 0.42f, 0.36f);
        [SerializeField] private Color solvedGlow = new Color(0.55f, 0.85f, 1f);

        private int[] code, marks;
        private int selected = -1, hovered = -1;
        private bool focused, leaving, celebrating;
        private float blend;
        private int enterFrame;
        private Transform cam;
        private Vector3 camLocalPos, camFromPos, camPos;
        private Quaternion camLocalRot, camFromRot, camRot;
        private FirstPersonController player;
        private CanvasGroup pad;
        private RectTransform padPanel;
        private TextMeshProUGUI helpText, countText;
        private float baseLight;
        private float[] flash;
        private MaterialPropertyBlock mpb;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        public bool IsFocused => focused && !leaving;
        public int Selected => selected;
        public int[] Code => code;
        public int[] Marks => marks;
        public int Mistakes => GameManager.Instance != null ? GameManager.Instance.State.coralMistakes : 0;
        public int PearlsLeft { get { int n = 0; if (code != null) for (int i = 0; i < code.Length; i++) if (code[i] == CoralGenerator.Pearl && marks[i] != 1) n++; return n; } }
        public bool CanEnter => !IsSolved && !focused && code != null && UnderwaterDive.Active && !UnderwaterDive.Instance.Busy;

        // ------------------------------------------------------------------ mise en place

        protected override void Setup()
        {
            mpb = new MaterialPropertyBlock();
            if (glowLight != null) baseLight = glowLight.intensity;
            var codes = Codes;
            if (codes == null || !codes.HasCoral) { Debug.LogError("[CoralPuzzle] pas de corail dans les codes"); return; }
            code = codes.coralCells;
            var st = GameManager.Instance.State;
            if (st.coralMarks == null || st.coralMarks.Length != code.Length) st.coralMarks = new int[code.Length];
            marks = st.coralMarks;
            for (int i = 0; i < code.Length; i++) if (codes.coralShown[i] == 1 && code[i] == CoralGenerator.Empty) marks[i] = 2;
            flash = new float[code.Length];
            for (int i = 0; i < cells.Length; i++)
            {
                bool on = i < code.Length && code[i] != CoralGenerator.Absent;
                if (cells[i] != null) cells[i].gameObject.SetActive(on);
            }
            BuildPad();
            SetGlow(0f);
            Refresh();
        }

        public override void ResetPuzzle()
        {
            StopAllCoroutines();
            celebrating = false;
            if (marks != null && Codes != null)
                for (int i = 0; i < marks.Length; i++) marks[i] = Codes.coralShown[i] == 1 && code[i] == CoralGenerator.Empty ? 2 : 0;
            SetGlow(0f);
            Refresh();
        }

        protected override void ShowSolved(bool instant)
        {
            if (marks != null) for (int i = 0; i < code.Length; i++) if (code[i] != CoralGenerator.Absent) marks[i] = code[i] == CoralGenerator.Pearl ? 1 : 2;
            SetGlow(1f);
            Refresh();
            if (focused && !celebrating) Leave();
        }

        // ------------------------------------------------------------------ vue rapprochée

        public void Enter()
        {
            if (!CanEnter) return;
            player = FindAnyObjectByType<FirstPersonController>();
            var c = Camera.main; if (c == null) return;
            cam = c.transform;
            camLocalPos = cam.localPosition; camLocalRot = cam.localRotation;
            camFromPos = cam.position; camFromRot = cam.rotation;
            focused = true; leaving = false; blend = 0f; enterFrame = Time.frameCount;
            if (player != null) player.Block();
            UIState.PushModal();
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            if (selected < 0) selected = FirstHidden();
            ShowPad(true);
            Clues.Add("clue.coral");
            Refresh();
        }

        public void Leave()
        {
            if (!focused || leaving) return;
            leaving = true;
            hovered = -1;
            ShowPad(false);
            Refresh();
        }

        private void Finish()
        {
            focused = false; leaving = false;
            cam.localPosition = camLocalPos; cam.localRotation = camLocalRot;
            if (player != null) { player.Unblock(); player.SetView(player.Yaw, player.Pitch); }
            UIState.PopModal();
            if (GameInput.Instance == null || GameInput.Instance.LastDevice != InputDeviceKind.Touch)
            { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
            Refresh();
        }

        // Un peu plus bas que le centre : la grille monte à l'écran, le bas reste aux sous-titres et à l'aide
        private Vector3 ViewPos => board.position - board.forward * viewDistance + Vector3.down * 0.16f + board.right * 0.45f;
        private Quaternion ViewRot => Quaternion.LookRotation(board.forward, Vector3.up);

        private void LateUpdate()
        {
            if (flash != null)
            {
                bool any = false;
                for (int i = 0; i < flash.Length; i++) if (flash[i] > 0f) { flash[i] = Mathf.Max(0f, flash[i] - Time.deltaTime * 1.6f); any = true; }
                if (any) Refresh();
            }
            if (!focused || cam == null) return;
            blend = leaving ? blend - Time.unscaledDeltaTime / 0.4f : Mathf.Min(1f, blend + Time.unscaledDeltaTime / 0.55f);
            if (leaving && blend <= 0f) { Finish(); return; }
            float k = Mathf.SmoothStep(0f, 1f, blend);
            camPos = Vector3.Lerp(camFromPos, ViewPos, k); camRot = Quaternion.Slerp(camFromRot, ViewRot, k);
            cam.SetPositionAndRotation(camPos, camRot);
            if (pad != null) pad.alpha = leaving ? 0f : Mathf.Clamp01(blend * 2f - 0.6f);
        }

        private void Update()
        {
            if (!focused || leaving || celebrating || GamePause.IsPaused || Time.frameCount <= enterFrame + 1) return;
            // La caméra peut avoir été replacée à hauteur de tête par le contrôleur : on remet la pose de la vue
            if (cam != null) cam.SetPositionAndRotation(camPos, camRot);
            var input = GameInput.Instance;
            var kb = Keyboard.current; var gp = Gamepad.current;
            // Pas de CancelPressed ici : il inclut le clic droit, qui sert à marquer « vide »
            if (input != null && input.PausePressed) { Leave(); return; }
            if (kb != null && kb.eKey.wasPressedThisFrame) { Leave(); return; }
            if (gp != null && gp.buttonEast.wasPressedThisFrame) { Leave(); return; }
            if (helpText != null) helpText.text = Loc.T(input != null && input.LastDevice == InputDeviceKind.Touch ? "ui.coral.help.touch"
                : input != null && input.LastDevice == InputDeviceKind.Gamepad ? "ui.coral.help.pad" : "ui.coral.help");

            if (kb != null)
            {
                if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) Move(0, -1);
                if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) Move(0, 1);
                if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) Move(-1, 0);
                if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) Move(1, 0);
                if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) Mark(selected, true);
                if (kb.backspaceKey.wasPressedThisFrame || kb.deleteKey.wasPressedThisFrame || kb.xKey.wasPressedThisFrame) Mark(selected, false);
            }
            if (gp != null)
            {
                if (gp.dpad.up.wasPressedThisFrame) Move(0, -1);
                if (gp.dpad.down.wasPressedThisFrame) Move(0, 1);
                if (gp.dpad.left.wasPressedThisFrame) Move(-1, 0);
                if (gp.dpad.right.wasPressedThisFrame) Move(1, 0);
                if (gp.buttonSouth.wasPressedThisFrame) Mark(selected, true);
                if (gp.buttonWest.wasPressedThisFrame) Mark(selected, false);
            }

            // Souris : survol = sélection ; clic gauche = perle, clic droit = vide. Toucher : sélection seule (puis boutons)
            var mouse = Mouse.current;
            if (mouse != null && (input == null || input.LastDevice != InputDeviceKind.Touch))
            {
                var mp = mouse.position.ReadValue();
                int h = OverPad(mp) ? -1 : CellAt(mp);
                if (h != hovered) { hovered = h; if (h >= 0 && h != selected) { selected = h; Refresh(); } }
                if (h >= 0 && mouse.leftButton.wasPressedThisFrame) Mark(h, true);
                if (h >= 0 && mouse.rightButton.wasPressedThisFrame) Mark(h, false);
            }
            var ts = Touchscreen.current;
            if (ts != null && ts.primaryTouch.press.wasPressedThisFrame)
            {
                var p = ts.primaryTouch.position.ReadValue(); input?.MarkTouch();
                if (!OverPad(p)) { int i = CellAt(p); if (i >= 0) Select(i); }
            }
        }

        // ------------------------------------------------------------------ grille

        public void Select(int i)
        {
            if (i < 0 || i >= code.Length || code[i] == CoralGenerator.Absent) return;
            selected = i;
            AudioManager.UIClick();
            Refresh();
        }

        private void Move(int dx, int dy)
        {
            if (selected < 0) { Select(FirstHidden()); return; }
            var c = CoralGenerator.Coord(selected);
            if (dx == 0)
            {
                // Même colonne : alvéole du dessus / du dessous (on saute les absentes)
                for (int s = 1; s <= 2 * CoralGenerator.Radius; s++)
                {
                    int j = CoralGenerator.At(c.x, c.y + dy * s);
                    if (j < 0) break;
                    if (code[j] != CoralGenerator.Absent) { Select(j); return; }
                }
                return;
            }
            // Colonne voisine : l'alvéole la plus proche en hauteur
            var here = CoralGenerator.Position(selected, 1f);
            int best = -1; float bd = float.MaxValue;
            for (int step = 1; step <= 2 * CoralGenerator.Radius && best < 0; step++)
                for (int j = 0; j < code.Length; j++)
                {
                    if (code[j] == CoralGenerator.Absent || CoralGenerator.Coord(j).x != c.x + dx * step) continue;
                    float d = Mathf.Abs(CoralGenerator.Position(j, 1f).y - here.y);
                    if (d < bd) { bd = d; best = j; }
                }
            if (best >= 0) Select(best);
        }

        /// <summary>Marque une alvéole : perle (vrai) ou vide (faux). Une erreur est comptée et ne change rien.</summary>
        public void Mark(int i, bool asPearl)
        {
            if (IsSolved || celebrating || i < 0 || i >= code.Length || code[i] == CoralGenerator.Absent) return;
            if (marks[i] != 0) return;
            selected = i;
            bool isPearl = code[i] == CoralGenerator.Pearl;
            var at = CellWorld(i);
            if (isPearl == asPearl)
            {
                marks[i] = isPearl ? 1 : 2;
                if (isPearl) AudioManager.PlayAt(SynthAudio.Bell(1318f + 90f * (PearlsLeft % 4), 1.4f), at, 0.45f, 0.02f);
                else AudioManager.PlayAt(SynthAudio.WaterPlop(), at, 0.5f, 0.12f);
                Progress();
            }
            else
            {
                GameManager.Instance.State.coralMistakes++;
                flash[i] = 1f;
                AudioManager.PlayAt(SynthAudio.Thud(), at, 0.8f, 0.05f);
                Fail(asPearl ? "msg.water.coral.notpearl" : "msg.water.coral.pearl");
            }
            Refresh();
            if (PearlsLeft == 0) StartCoroutine(Celebrate());
        }

        private IEnumerator Celebrate()
        {
            celebrating = true;
            for (int i = 0; i < code.Length; i++) if (code[i] == CoralGenerator.Empty) marks[i] = 2;
            selected = -1;
            ShowPad(false);
            Refresh();
            AudioManager.PlayAt(SynthAudio.Bell(784f, 3f), board.position, 0.8f, 0f);
            for (float t = 0; t < 1.6f; t += Time.deltaTime) { SetGlow(Mathf.SmoothStep(0f, 1f, t / 1.6f)); yield return null; }
            AudioManager.PlayAt(SynthAudio.Bell(1175f, 3f), board.position, 0.6f, 0f);
            yield return new WaitForSeconds(0.5f);
            Leave();
            while (focused) yield return null;
            celebrating = false;
            EventBus.Publish(new ShowMessageEvent("msg.water.coral.solved"));
            // Remontée : le joueur se retrouve debout au bout du ponton, face à la lanterne ; alors la rune s'éveille
            var dive = UnderwaterDive.Instance;
            if (dive != null && UnderwaterDive.Active) dive.Surface(Solve);
            else Solve();
        }

        private int FirstHidden()
        {
            int best = -1; float bd = float.MaxValue;
            for (int i = 0; i < code.Length; i++)
            {
                if (code[i] == CoralGenerator.Absent || marks[i] != 0) continue;
                float d = CoralGenerator.Position(i, 1f).sqrMagnitude;
                if (d < bd) { bd = d; best = i; }
            }
            return best >= 0 ? best : CoralGenerator.At(0, 0);
        }

        private void Refresh()
        {
            if (code == null) return;
            for (int i = 0; i < code.Length && i < cells.Length; i++)
            {
                var r = cells[i]; if (r == null || code[i] == CoralGenerator.Absent) continue;
                int m = marks[i];
                var c = m == 1 ? pearlCellColor : m == 2 ? emptyColor : hiddenColor;
                if (flash[i] > 0f) c = Color.Lerp(c, mistakeColor, flash[i]);
                r.GetPropertyBlock(mpb);
                mpb.SetColor(BaseColor, c);
                mpb.SetColor(EmissionColor, m == 1 ? pearlCellColor * 0.35f : c * 0.1f);
                r.SetPropertyBlock(mpb);
                if (numbers[i] != null)
                {
                    numbers[i].text = m == 2 ? CoralGenerator.Around(code, i).ToString() : "";
                    numbers[i].color = numberColor;
                }
                if (pearls[i] != null) pearls[i].enabled = m == 1;
            }
            if (selector != null)
            {
                bool show = focused && !leaving && selected >= 0 && !IsSolved && !celebrating;
                selector.enabled = show;
                if (show) selector.transform.localPosition = CellLocal(selected) + new Vector3(0, 0, -0.058f);
            }
            if (countText != null) countText.text = Loc.F("ui.coral.count", PearlsLeft, Mistakes);
        }

        private Vector3 CellLocal(int i) { var p = CoralGenerator.Position(i, cellSize); return new Vector3(p.x, p.y, 0f); }
        private Vector3 CellWorld(int i) => board.TransformPoint(CellLocal(i));

        /// <summary>Alvéole sous un point de l'écran (-1 si aucune).</summary>
        public int CellAt(Vector2 screen)
        {
            var c = Camera.main; if (c == null || code == null) return -1;
            var ray = c.ScreenPointToRay(screen);
            var pl = new Plane(-board.forward, board.position);
            if (!pl.Raycast(ray, out float d)) return -1;
            var local = board.InverseTransformPoint(ray.GetPoint(d));
            int best = -1; float bd = cellSize * cellSize * 0.9f;
            for (int i = 0; i < code.Length; i++)
            {
                if (code[i] == CoralGenerator.Absent) continue;
                var p = CoralGenerator.Position(i, cellSize);
                float dd = (new Vector2(local.x, local.y) - p).sqrMagnitude;
                if (dd < bd) { bd = dd; best = i; }
            }
            return best;
        }

        /// <summary>Position à l'écran du centre d'une alvéole (sondes de test).</summary>
        public Vector2 CellScreen(int i) => Camera.main.WorldToScreenPoint(CellWorld(i));

        private void SetGlow(float k)
        {
            if (plate != null)
            {
                plate.GetPropertyBlock(mpb ??= new MaterialPropertyBlock());
                mpb.SetColor(EmissionColor, solvedGlow * (k * 0.6f));
                plate.SetPropertyBlock(mpb);
            }
            if (glowLight != null) glowLight.intensity = baseLight * (1f + 2f * k);
        }

        // ------------------------------------------------------------------ boutons à l'écran (souris, tactile)

        private void BuildPad()
        {
            if (pad != null) return;
            UIKit.EnsureEventSystem();
            var canvas = UIKit.Canvas("CoralPad", 30, transform);
            pad = canvas.gameObject.AddComponent<CanvasGroup>();
            padPanel = UIKit.Panel("Pad", canvas, Vector2.zero, new Vector2(400, 520), new Color(0.02f, 0.06f, 0.1f, 0.72f)).rectTransform;
            padPanel.anchorMin = padPanel.anchorMax = new Vector2(1f, 0.5f);
            padPanel.pivot = new Vector2(1f, 0.5f);
            padPanel.anchoredPosition = new Vector2(-40f, 30f);
            UIKit.Label(padPanel, "ui.coral.title", 34, new Vector2(0, 215), new Vector2(380, 60), new Color(0.75f, 0.92f, 1f));
            countText = UIKit.Label(padPanel, "", 26, new Vector2(0, 140), new Vector2(380, 90), UIKit.Ink);
            var bp = UIKit.Button(padPanel, "ui.coral.pearl", new Vector2(0, 40), new Vector2(340, 90), () => Mark(selected, true), 36);
            Tint(bp, new Color(0.13f, 0.34f, 0.62f, 0.95f));
            var be = UIKit.Button(padPanel, "ui.coral.empty", new Vector2(0, -65), new Vector2(340, 90), () => Mark(selected, false), 36);
            Tint(be, new Color(0.55f, 0.47f, 0.33f, 0.95f));
            UIKit.Button(padPanel, "ui.coral.leave", new Vector2(0, -180), new Vector2(340, 60), Leave, 26);
            var help = UIKit.Rect("Help", canvas, Vector2.zero, new Vector2(1500, 70));
            help.anchorMin = help.anchorMax = new Vector2(0.5f, 0f); help.anchoredPosition = new Vector2(0, 50);
            var bg = help.gameObject.AddComponent<Image>(); bg.color = new Color(0.02f, 0.05f, 0.08f, 0.6f); bg.raycastTarget = false;
            helpText = UIKit.Label(help, "ui.coral.help", 26, Vector2.zero, new Vector2(1480, 70), UIKit.Ink);
            ShowPad(false);
        }

        private static void Tint(Button b, Color c)
        {
            if (b == null) return;
            var img = b.GetComponent<Image>(); if (img != null) img.color = c;
            var cb = b.colors; cb.normalColor = Color.white; b.colors = cb;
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
