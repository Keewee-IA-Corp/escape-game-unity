using System.Collections;
using KiriNoShima.Audio;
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
    /// Énigme finale, première partie — le coffre de la maison, verrouillé par une grille de soleils et de lunes.
    /// Règles : 3 soleils et 3 lunes par ligne et par colonne, jamais 3 symboles identiques côte à côte,
    /// « = » : les deux cases portent le même symbole, « × » : des symboles opposés. Grille tirée à chaque partie
    /// (<see cref="TangoGenerator"/>), unique et résoluble sans deviner. Les conflits s'affichent en rouge.
    /// - Changer une case (vide → soleil → lune → vide) : clic gauche, toucher, (A), Espace / Entrée ; clic droit : sens inverse.
    /// - Effacer : Retour / Suppr, (X), bouton « Effacer ». Boutons « Soleil » / « Lune » pour la case choisie.
    /// - Choisir une case : survol, flèches, ZQSD ou WASD, croix de la manette. Quitter : Échap, [E], (B), bouton.
    /// Grille juste : le coffre s'ouvre et neuf orbes numérotées de 1 à 9 s'en élèvent (<see cref="CodeOrb"/>).
    /// </summary>
    public class TangoChest : MonoBehaviour, IInteractable
    {
        [SerializeField] private Transform board;                 // centre de la grille ; +z s'enfonce dans le coffre
        [SerializeField] private float cellSize = 0.056f;
        [SerializeField] private Renderer[] tiles = new Renderer[36];
        [SerializeField] private Renderer[] suns = new Renderer[36];
        [SerializeField] private Renderer[] moons = new Renderer[36];
        [SerializeField] private Renderer selector;
        [SerializeField] private Renderer plate;
        [SerializeField] private float viewDistance = 0.78f;
        [Header("Coffre")]
        [SerializeField] private GameObject chestModel;
        [SerializeField] private AnimationClip openClip;
        [SerializeField] private float openClipEnd = 1f;          // part du clip où le couvercle est ouvert
        [SerializeField] private Light chestLight;
        [SerializeField] private CodeOrb[] orbs = new CodeOrb[9];
        [SerializeField] private Transform orbsInside;            // point de départ des orbes (dans le coffre)

        [Header("Palette")]
        [SerializeField] private Color tileColor = new Color(0.86f, 0.74f, 0.55f);
        [SerializeField] private Color givenColor = new Color(0.55f, 0.4f, 0.26f);
        [SerializeField] private Color conflictColor = new Color(0.95f, 0.35f, 0.3f);
        [SerializeField] private Color solvedGlow = new Color(1f, 0.78f, 0.4f);

        private int[] given, entries, signs;
        private bool[] conflicts = new bool[36];
        private int selected = -1, hovered = -1;
        private bool focused, leaving, celebrating;
        private float blend; private int enterFrame;
        private Transform cam;
        private Vector3 camLocalPos, camFromPos, camPos;
        private Quaternion camLocalRot, camFromRot, camRot;
        private FirstPersonController player;
        private CanvasGroup pad; private RectTransform padPanel; private TextMeshProUGUI helpText;
        private MaterialPropertyBlock mpb;
        private float baseLight;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        public bool IsSolved { get; private set; }
        public bool IsOpen { get; private set; }
        public bool IsFocused => focused && !leaving;
        public int Selected => selected;
        public int[] Entries => entries;
        public int[] Solution => GameManager.Instance != null ? GameManager.Instance.Codes.tangoSolution : null;
        public int[] Givens => given;
        public CodeOrb[] Orbs => orbs;
        public bool CanEnter => !IsSolved && !focused && entries != null;

        public string Prompt => Loc.T("prompt.tango");
        public bool CanInteract => CanEnter && isActiveAndEnabled;
        public void Interact(PlayerInteractor interactor) => Enter();

        public CodeOrb Orb(int digit) { foreach (var o in orbs) if (o != null && o.Digit == digit) return o; return null; }

        // ------------------------------------------------------------------ mise en place

        private void Start()
        {
            mpb = new MaterialPropertyBlock();
            if (chestLight != null) { baseLight = chestLight.intensity; chestLight.enabled = false; }
            var gm = GameManager.Instance;
            if (gm == null || gm.Codes == null || !gm.Codes.HasTango) { Debug.LogError("[TangoChest] pas de grille dans les codes"); return; }
            given = gm.Codes.tango; signs = gm.Codes.tangoSigns;
            var st = gm.State;
            if (st.tangoEntries == null || st.tangoEntries.Length != TangoGenerator.Count) st.tangoEntries = (int[])given.Clone();
            entries = st.tangoEntries;
            for (int i = 0; i < given.Length; i++) if (given[i] != 0) entries[i] = given[i];
            BuildSigns();
            BuildPad();
            if (st.chestOpened)
            {
                IsSolved = IsOpen = true;
                System.Array.Copy(gm.Codes.tangoSolution, entries, entries.Length);
                Pose(1f); SetGlow(1f);
                if (chestLight != null) { chestLight.enabled = true; chestLight.intensity = baseLight; }
                foreach (var o in orbs) if (o != null && !o.InCup) o.GoHome(instant: true);
            }
            else
            {
                Pose(0f); SetGlow(0f);
                foreach (var o in orbs) if (o != null) o.HideIn(orbsInside.position);
            }
            Refresh();
        }

        private void Pose(float k)
        {
            if (chestModel != null && openClip != null) openClip.SampleAnimation(chestModel, Mathf.Clamp01(k) * openClipEnd * openClip.length);
        }

        // Signes dessinés en géométrie (pas de glyphe de police) : pastille claire en losange, puis « = » ou « × » en barres sombres
        private void BuildSigns()
        {
            var mat = plate != null ? plate.sharedMaterial : null;
            Renderer Bar(Vector3 p, Vector2 size, float angle, Color c, float z)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(q.GetComponent<Collider>());
                q.name = "Sign"; q.transform.SetParent(board, false);
                q.transform.localPosition = p + new Vector3(0, 0, z);
                q.transform.localRotation = Quaternion.Euler(0, 0, angle);
                q.transform.localScale = new Vector3(size.x, size.y, 1f);
                var r = q.GetComponent<MeshRenderer>(); if (mat != null) r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.GetPropertyBlock(mpb); mpb.SetColor(BaseColor, c); r.SetPropertyBlock(mpb);
                return r;
            }
            var ink = new Color(0.12f, 0.05f, 0.02f); var back = new Color(1f, 0.9f, 0.66f);
            for (int s = 0; s + 2 < signs.Length; s += 3)
            {
                int cell = signs[s], dir = signs[s + 1], type = signs[s + 2];
                var p = CellLocal(cell) + (dir == TangoGenerator.Right ? new Vector3(cellSize / 2f, 0, 0) : new Vector3(0, -cellSize / 2f, 0));
                float k = cellSize;
                Bar(p, new Vector2(k * 0.3f, k * 0.3f), 45f, back, -0.009f);
                if (type == TangoGenerator.Equal)
                {
                    Bar(p + new Vector3(0, k * 0.05f, 0), new Vector2(k * 0.24f, k * 0.045f), 0f, ink, -0.0095f);
                    Bar(p - new Vector3(0, k * 0.05f, 0), new Vector2(k * 0.24f, k * 0.045f), 0f, ink, -0.0095f);
                }
                else
                {
                    Bar(p, new Vector2(k * 0.26f, k * 0.045f), 45f, ink, -0.0095f);
                    Bar(p, new Vector2(k * 0.26f, k * 0.045f), -45f, ink, -0.0095f);
                }
            }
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
            if (selected < 0) selected = FirstFree();
            ShowPad(true);
            Clues.Add("clue.tango");
            Refresh();
        }

        public void Leave()
        {
            if (!focused || leaving) return;
            leaving = true; hovered = -1;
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

        // La grille un peu à gauche du centre : le panneau de boutons occupe la droite de l'écran
        private Vector3 ViewPos => board.position - board.forward * viewDistance + board.right * 0.13f + Vector3.down * 0.02f;
        private Quaternion ViewRot => Quaternion.LookRotation(board.forward, Vector3.up);

        private void LateUpdate()
        {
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
            if (cam != null) cam.SetPositionAndRotation(camPos, camRot);
            var input = GameInput.Instance;
            var kb = Keyboard.current; var gp = Gamepad.current;
            // Pas de CancelPressed : il inclut le clic droit, qui fait tourner la case à l'envers
            if (input != null && input.PausePressed) { Leave(); return; }
            if (kb != null && kb.eKey.wasPressedThisFrame) { Leave(); return; }
            if (gp != null && gp.buttonEast.wasPressedThisFrame) { Leave(); return; }
            if (helpText != null) helpText.text = Loc.T(input != null && input.LastDevice == InputDeviceKind.Touch ? "ui.tango.help.touch"
                : input != null && input.LastDevice == InputDeviceKind.Gamepad ? "ui.tango.help.pad" : "ui.tango.help");

            if (kb != null)
            {
                if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) Move(0, -1);
                if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) Move(0, 1);
                if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) Move(-1, 0);
                if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) Move(1, 0);
                if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) Cycle(selected, 1);
                if (kb.backspaceKey.wasPressedThisFrame || kb.deleteKey.wasPressedThisFrame || kb.xKey.wasPressedThisFrame) Set(selected, TangoGenerator.Empty);
            }
            if (gp != null)
            {
                if (gp.dpad.up.wasPressedThisFrame) Move(0, -1);
                if (gp.dpad.down.wasPressedThisFrame) Move(0, 1);
                if (gp.dpad.left.wasPressedThisFrame) Move(-1, 0);
                if (gp.dpad.right.wasPressedThisFrame) Move(1, 0);
                if (gp.buttonSouth.wasPressedThisFrame) Cycle(selected, 1);
                if (gp.buttonWest.wasPressedThisFrame) Set(selected, TangoGenerator.Empty);
            }
            // Souris : survol = sélection ; clic gauche = case suivante, clic droit = case précédente. Toucher : case suivante
            var mouse = Mouse.current;
            if (mouse != null && (input == null || input.LastDevice != InputDeviceKind.Touch))
            {
                var mp = mouse.position.ReadValue();
                int h = OverPad(mp) ? -1 : CellAt(mp);
                if (h != hovered) { hovered = h; if (h >= 0 && h != selected) { selected = h; Refresh(); } }
                if (h >= 0 && mouse.leftButton.wasPressedThisFrame) Cycle(h, 1);
                if (h >= 0 && mouse.rightButton.wasPressedThisFrame) Cycle(h, -1);
            }
            var ts = Touchscreen.current;
            if (ts != null && ts.primaryTouch.press.wasPressedThisFrame)
            {
                var p = ts.primaryTouch.position.ReadValue(); input?.MarkTouch();
                if (!OverPad(p)) { int i = CellAt(p); if (i >= 0) { selected = i; Cycle(i, 1); } }
            }
        }

        // ------------------------------------------------------------------ grille

        private void Move(int dx, int dy)
        {
            if (selected < 0) { selected = FirstFree(); Refresh(); return; }
            int l = Mathf.Clamp(selected / 6 + dy, 0, 5), c = Mathf.Clamp(selected % 6 + dx, 0, 5);
            selected = l * 6 + c;
            AudioManager.UIClick();
            Refresh();
        }

        /// <summary>Fait tourner une case : vide → soleil → lune → vide (dir = 1) ou dans l'autre sens (dir = -1).</summary>
        public void Cycle(int i, int dir)
        {
            if (i < 0 || i >= 36 || entries == null) return;
            Set(i, ((entries[i] + (dir > 0 ? 1 : 2)) % 3));
        }

        public void Set(int i, int v)
        {
            if (IsSolved || celebrating || i < 0 || i >= 36 || entries == null) return;
            selected = i;
            if (given[i] != 0) { AudioManager.PlayAt(SynthAudio.Thud(), board.position, 0.3f, 0.05f); Refresh(); return; }   // case de départ : fixe
            if (entries[i] == v) return;
            entries[i] = v;
            AudioManager.PlayAt(SynthAudio.WoodBlock(v == TangoGenerator.Sun ? 1046f : v == TangoGenerator.Moon ? 784f : 520f), board.position, 0.35f, 0.02f);
            EventBus.Publish(new PuzzleProgressEvent(Element.Earth));   // remet à zéro le minuteur des indices
            Refresh();
            if (TangoGenerator.IsComplete(entries, signs)) StartCoroutine(Celebrate());
        }

        private IEnumerator Celebrate()
        {
            celebrating = true; IsSolved = true; selected = -1;
            ShowPad(false);
            Refresh();
            AudioManager.PlayAt(SynthAudio.Bell(659f, 2.5f), board.position, 0.7f, 0f);
            for (float t = 0; t < 1.2f; t += Time.deltaTime) { SetGlow(Mathf.SmoothStep(0f, 1f, t / 1.2f)); yield return null; }
            yield return new WaitForSeconds(0.3f);
            Leave();
            while (focused) yield return null;
            celebrating = false;
            yield return Open();
        }

        private IEnumerator Open()
        {
            if (GameManager.Instance != null) GameManager.Instance.State.chestOpened = true;
            EventBus.Publish(new ShowMessageEvent("msg.chest.open", 5f));
            AudioManager.PlayAt(SynthAudio.Thud(), transform.position, 0.6f, 0f);
            for (float t = 0; t < 1f; t += Time.deltaTime / 1.6f) { Pose(t); yield return null; }
            Pose(1f); IsOpen = true;
            if (chestLight != null) chestLight.enabled = true;
            AudioManager.PlayAt(SynthAudio.Bell(988f, 3f), transform.position, 0.6f, 0f);
            for (int i = 0; i < orbs.Length; i++)
            {
                if (orbs[i] != null) orbs[i].Rise(0.12f * i);
            }
            for (float t = 0; t < 1f; t += Time.deltaTime / 1.5f)
            {
                if (chestLight != null) chestLight.intensity = baseLight * t;
                yield return null;
            }
            Clues.Add("clue.orbs");
            EventBus.Publish(new PuzzleProgressEvent(Element.Earth));
        }

        /// <summary>Résout et ouvre directement le coffre (débogage, sondes de test).</summary>
        public void DebugOpen(bool instant = false)
        {
            if (entries == null) return;
            if (focused) { focused = false; leaving = false; if (cam != null) Finish(); }
            System.Array.Copy(Solution, entries, entries.Length);
            IsSolved = true; SetGlow(1f); Refresh();
            if (IsOpen) return;
            if (instant)
            {
                if (GameManager.Instance != null) GameManager.Instance.State.chestOpened = true;
                Pose(1f); IsOpen = true;
                if (chestLight != null) { chestLight.enabled = true; chestLight.intensity = baseLight; }
                foreach (var o in orbs) if (o != null && !o.InCup && !o.IsCarried) o.GoHome(instant: true);
            }
            else StartCoroutine(Open());
        }

        private int FirstFree()
        {
            for (int i = 14; i < 36 + 14; i++) { int j = i % 36; if (given == null || given[j] == 0) return j; }
            return 0;
        }

        private void Refresh()
        {
            if (entries == null) return;
            conflicts = TangoGenerator.Conflicts(entries, signs);
            for (int i = 0; i < 36; i++)
            {
                var r = tiles[i]; if (r == null) continue;
                var c = given[i] != 0 ? givenColor : tileColor;
                if (conflicts[i]) c = Color.Lerp(c, conflictColor, 0.85f);
                r.GetPropertyBlock(mpb); mpb.SetColor(BaseColor, c); r.SetPropertyBlock(mpb);
                if (suns[i] != null) suns[i].enabled = entries[i] == TangoGenerator.Sun;
                if (moons[i] != null) moons[i].enabled = entries[i] == TangoGenerator.Moon;
            }
            if (selector != null)
            {
                bool show = focused && !leaving && selected >= 0 && !IsSolved;
                selector.enabled = show;
                if (show) selector.transform.localPosition = CellLocal(selected) + new Vector3(0, 0, -0.0082f);
            }
        }

        private Vector3 CellLocal(int i) => new Vector3((i % 6 - 2.5f) * cellSize, (2.5f - i / 6) * cellSize, 0f);

        /// <summary>Case sous un point de l'écran (-1 si aucune).</summary>
        public int CellAt(Vector2 screen)
        {
            var c = Camera.main; if (c == null) return -1;
            var ray = c.ScreenPointToRay(screen);
            var pl = new Plane(-board.forward, board.position);
            if (!pl.Raycast(ray, out float d)) return -1;
            var local = board.InverseTransformPoint(ray.GetPoint(d));
            int col = Mathf.FloorToInt(local.x / cellSize + 3f), row = Mathf.FloorToInt(3f - local.y / cellSize);
            if (col < 0 || col > 5 || row < 0 || row > 5) return -1;
            return row * 6 + col;
        }

        /// <summary>Position à l'écran du centre d'une case (sondes de test).</summary>
        public Vector2 CellScreen(int i) => Camera.main.WorldToScreenPoint(board.TransformPoint(CellLocal(i)));

        private void SetGlow(float k)
        {
            if (plate == null) return;
            plate.GetPropertyBlock(mpb ??= new MaterialPropertyBlock());
            mpb.SetColor(EmissionColor, solvedGlow * (k * 0.5f));
            plate.SetPropertyBlock(mpb);
        }

        // ------------------------------------------------------------------ boutons à l'écran (souris, tactile)

        private void BuildPad()
        {
            if (pad != null) return;
            UIKit.EnsureEventSystem();
            var canvas = UIKit.Canvas("TangoPad", 30, transform);
            pad = canvas.gameObject.AddComponent<CanvasGroup>();
            padPanel = UIKit.Panel("Pad", canvas, Vector2.zero, new Vector2(420, 640), new Color(0.08f, 0.05f, 0.03f, 0.78f)).rectTransform;
            padPanel.anchorMin = padPanel.anchorMax = new Vector2(1f, 0.5f);
            padPanel.pivot = new Vector2(1f, 0.5f);
            padPanel.anchoredPosition = new Vector2(-40f, 30f);
            UIKit.Label(padPanel, "ui.tango.title", 34, new Vector2(0, 275), new Vector2(400, 60), new Color(1f, 0.85f, 0.55f));
            UIKit.Label(padPanel, "ui.tango.rules", 22, new Vector2(0, 165), new Vector2(390, 170), UIKit.Ink);
            var bs = UIKit.Button(padPanel, "ui.tango.sun", new Vector2(-88, 25), new Vector2(165, 90), () => Set(selected, TangoGenerator.Sun), 32);
            Tint(bs, new Color(0.75f, 0.45f, 0.12f, 0.95f));
            var bm = UIKit.Button(padPanel, "ui.tango.moon", new Vector2(88, 25), new Vector2(165, 90), () => Set(selected, TangoGenerator.Moon), 32);
            Tint(bm, new Color(0.22f, 0.3f, 0.55f, 0.95f));
            var be = UIKit.Button(padPanel, "ui.tango.clear", new Vector2(0, -85), new Vector2(340, 75), () => Set(selected, TangoGenerator.Empty), 30);
            Tint(be, new Color(0.4f, 0.33f, 0.26f, 0.95f));
            UIKit.Button(padPanel, "ui.tango.leave", new Vector2(0, -190), new Vector2(340, 64), Leave, 26);
            var help = UIKit.Rect("Help", canvas, Vector2.zero, new Vector2(1500, 70));
            help.anchorMin = help.anchorMax = new Vector2(0.5f, 0f); help.anchoredPosition = new Vector2(0, 50);
            var bg = help.gameObject.AddComponent<Image>(); bg.color = new Color(0.05f, 0.03f, 0.02f, 0.6f); bg.raycastTarget = false;
            helpText = UIKit.Label(help, "ui.tango.help", 26, Vector2.zero, new Vector2(1480, 70), UIKit.Ink);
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
