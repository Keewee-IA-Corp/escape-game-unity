using System.Collections.Generic;
using System.Text;
using KiriNoShima.Core;
using KiriNoShima.Interaction;
using KiriNoShima.Player;
using KiriNoShima.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KiriNoShima.UI
{
    /// <summary>
    /// Carnet de voyage (Tab / J / Select / bouton tactile) :
    /// page de gauche = fragments du code (kanji + chiffre) et indices découverts ;
    /// page de droite = croquis de l'île à l'encre, avec les pierres runiques (éveillées ou non) et la position du joueur.
    /// Le carnet bloque le joueur et libère le curseur, sans mettre le jeu en pause.
    /// </summary>
    public class Notebook : MonoBehaviour
    {
        public static Notebook Instance { get; private set; }
        public bool IsOpen { get; private set; }

        private static readonly Color Paper = new Color(0.93f, 0.89f, 0.8f, 0.98f);
        private static readonly Color InkC = new Color(0.13f, 0.11f, 0.1f);
        private static readonly Color Seal = new Color(0.68f, 0.16f, 0.1f);

        // Croquis : rectangle du monde représenté (x, z), en mètres
        private const float MapHalfX = 38f, MapHalfZ = 27f;
        private static readonly Vector2 MapSize = new Vector2(680f, 483f);

        private CanvasGroup group;
        private TextMeshProUGUI[] fragmentDigits = new TextMeshProUGUI[4];
        private Image[] fragmentBoxes = new Image[4];
        private TextMeshProUGUI cluesText;
        private RectTransform playerMarker, mapRect;
        private readonly List<(Element e, TextMeshProUGUI t)> runeMarkers = new List<(Element, TextMeshProUGUI)>();
        private CanvasGroup toast;
        private float toastUntil;
        private FirstPersonController player;

        private void Awake()
        {
            Instance = this;
            Build();
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void OnEnable()
        {
            EventBus.Subscribe<ClueFoundEvent>(OnClue);
            EventBus.Subscribe<FragmentObtainedEvent>(OnFragment);
            EventBus.Subscribe<LanguageChangedEvent>(OnLanguage);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<ClueFoundEvent>(OnClue);
            EventBus.Unsubscribe<FragmentObtainedEvent>(OnFragment);
            EventBus.Unsubscribe<LanguageChangedEvent>(OnLanguage);
        }

        private void Start()
        {
            player = FindAnyObjectByType<FirstPersonController>();
            foreach (var r in FindObjectsByType<RuneStone>()) AddRuneMarker(r);
        }

        private void OnClue(ClueFoundEvent e) => ShowToast();
        private void OnFragment(FragmentObtainedEvent e) => ShowToast();
        private void OnLanguage(LanguageChangedEvent e) { if (IsOpen) Refresh(); }

        private void ShowToast() => toastUntil = Time.unscaledTime + 3f;

        private void Update()
        {
            toast.alpha = Mathf.Clamp01((toastUntil - Time.unscaledTime) / 0.5f) * (IsOpen ? 0f : 1f);

            var input = GameInput.Instance;
            if (input == null) return;
            if (IsOpen)
            {
                if (input.NotebookPressed || input.PausePressed || input.CancelPressed) Close();
                else UpdatePlayerMarker();
                return;
            }
            bool canOpen = !GamePause.IsPaused && !GameSession.InMenu && !UIState.ModalOpen && !InspectionController.IsInspecting
                           && (player == null || !player.IsBlocked);
            if (canOpen && input.NotebookPressed) Open();
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            UIState.PushModal();
            if (player != null) player.Block();
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            Refresh();
            group.alpha = 1f; group.blocksRaycasts = true; group.interactable = true;
            EventBus.Publish(new NotebookToggledEvent(true));
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            UIState.PopModal();
            if (player != null) player.Unblock();
            group.alpha = 0f; group.blocksRaycasts = false; group.interactable = false;
            // La souris sera recapturée au prochain clic (exigence du navigateur pour le Pointer Lock)
            if (GameInput.Instance == null || GameInput.Instance.LastDevice != InputDeviceKind.Touch)
            { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
            EventBus.Publish(new NotebookToggledEvent(false));
        }

        private void Refresh()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            foreach (var e in ElementInfo.All)
            {
                int i = (int)e;
                bool got = gm.HasCode(e);   // le code reste acquis même si l'ours a éteint la rune
                fragmentDigits[i].text = got ? gm.Digit(e).ToString() : "?";
                fragmentDigits[i].color = got ? InkC : new Color(InkC.r, InkC.g, InkC.b, 0.3f);
                fragmentBoxes[i].color = got ? new Color(Seal.r, Seal.g, Seal.b, 0.12f) : new Color(0, 0, 0, 0.04f);
            }
            var sb = new StringBuilder();
            var clues = gm.State.clues;
            foreach (var key in Clues.Order)
                if (clues.Contains(key)) sb.Append("<color=#A3291A>·</color>  ").Append(Loc.T(key)).Append('\n');
            cluesText.text = sb.Length > 0 ? sb.ToString() : "<i>" + Loc.T("ui.notebook.noclue") + "</i>";
            foreach (var (e, t) in runeMarkers)
            {
                bool awake = gm.IsSolved(e);
                t.color = awake ? ElementInfo.Color(e) * 0.75f + new Color(0, 0, 0, 1f) : new Color(InkC.r, InkC.g, InkC.b, 0.35f);
                t.fontStyle = awake ? FontStyles.Bold : FontStyles.Normal;
            }
            UpdatePlayerMarker();
        }

        private void UpdatePlayerMarker()
        {
            if (player == null) { playerMarker.gameObject.SetActive(false); return; }
            playerMarker.anchoredPosition = WorldToMap(player.transform.position);
            playerMarker.localRotation = Quaternion.Euler(0, 0, -player.Yaw);
        }

        private static Vector2 WorldToMap(Vector3 p) =>
            new Vector2(Mathf.Clamp(p.x / MapHalfX, -1f, 1f) * MapSize.x / 2f, Mathf.Clamp(p.z / MapHalfZ, -1f, 1f) * MapSize.y / 2f);

        private void AddRuneMarker(RuneStone r)
        {
            var t = UIKit.Label(mapRect, ElementInfo.Kanji(r.Element), 46, WorldToMap(r.transform.position), new Vector2(70, 70), InkC);
            Destroy(t.GetComponent<LocalizedText>());
            t.text = ElementInfo.Kanji(r.Element);
            runeMarkers.Add((r.Element, t));
        }

        // ------------------------------------------------------------------ construction

        private void Build()
        {
            var canvas = UIKit.Canvas("Notebook_Canvas", 30, transform);
            group = canvas.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f; group.blocksRaycasts = false; group.interactable = false;

            var veil = UIKit.Panel("Veil", canvas, Vector2.zero, Vector2.zero, new Color(0.02f, 0.02f, 0.03f, 0.6f));
            UIKit.Fill((RectTransform)veil.transform);

            var book = UIKit.Panel("Book", canvas, Vector2.zero, new Vector2(1640, 900), Paper);
            var b = book.transform;
            // Reliure au centre
            UIKit.Panel("Spine", b, Vector2.zero, new Vector2(6, 860), new Color(InkC.r, InkC.g, InkC.b, 0.25f)).raycastTarget = false;

            // Page de gauche
            Title(b, "ui.notebook.title", new Vector2(-410, 390), 46);
            Title(b, "ui.notebook.fragments", new Vector2(-410, 300), 30);
            for (int i = 0; i < 4; i++)
            {
                var e = (Element)i;
                var box = UIKit.Panel("Fragment_" + e, b, new Vector2(-680 + i * 180, 190), new Vector2(150, 150), new Color(0, 0, 0, 0.04f));
                fragmentBoxes[i] = box;
                var k = UIKit.Label(box.transform, ElementInfo.Kanji(e), 64, new Vector2(0, 22), new Vector2(150, 90), InkC);
                Destroy(k.GetComponent<LocalizedText>()); k.text = ElementInfo.Kanji(e);
                fragmentDigits[i] = UIKit.Label(box.transform, "?", 44, new Vector2(0, -45), new Vector2(150, 60), InkC);
                Destroy(fragmentDigits[i].GetComponent<LocalizedText>());
            }
            Title(b, "ui.notebook.clues", new Vector2(-410, 70), 30);
            cluesText = UIKit.Label(b, "", 25, new Vector2(-410, -160), new Vector2(700, 420), InkC, TextAlignmentOptions.TopLeft);
            Destroy(cluesText.GetComponent<LocalizedText>());
            cluesText.lineSpacing = 12f;

            // Page de droite : croquis
            Title(b, "ui.notebook.map", new Vector2(410, 390), 30);
            var map = UIKit.Rect("Map", b, new Vector2(410, 20), MapSize);
            mapRect = map;
            var raw = map.gameObject.AddComponent<RawImage>();
            raw.texture = SketchTexture(); raw.raycastTarget = false;
            raw.color = new Color(1, 1, 1, 0.9f);
            // Maison (carré à l'encre) au centre-nord
            var house = UIKit.Panel("House", map, WorldToMap(new Vector3(0, 0, 6)), new Vector2(9f / MapHalfX * MapSize.x / 2f, 7f / MapHalfZ * MapSize.y / 2f),
                new Color(InkC.r, InkC.g, InkC.b, 0.55f));
            house.raycastTarget = false;
            // Rose des vents
            var n = UIKit.Label(map, "N ↑", 26, new Vector2(MapSize.x / 2f - 40, MapSize.y / 2f - 20), new Vector2(90, 40), InkC);
            Destroy(n.GetComponent<LocalizedText>()); n.text = "N ↑";
            // Joueur : flèche rouge
            playerMarker = UIKit.Rect("Player", map, Vector2.zero, new Vector2(36, 36));
            var arrow = playerMarker.gameObject.AddComponent<TextMeshProUGUI>();
            arrow.text = "▲"; arrow.fontSize = 30; arrow.color = Seal; arrow.alignment = TextAlignmentOptions.Center; arrow.raycastTarget = false;

            // Fermer
            UIKit.Label(b, "ui.notebook.close", 22, new Vector2(410, -405), new Vector2(700, 40), new Color(InkC.r, InkC.g, InkC.b, 0.6f));
            var close = UIKit.Button(b, "×", new Vector2(780, 410), new Vector2(64, 64), Close, 34);
            close.GetComponentInChildren<LocalizedText>().Set("×");

            // Notification « carnet mis à jour » (en haut à droite)
            var tcanvas = UIKit.Canvas("NotebookToast_Canvas", 12, transform);
            var tp = UIKit.Panel("Toast", tcanvas, new Vector2(-200, -60), new Vector2(340, 56), new Color(0.03f, 0.04f, 0.06f, 0.6f));
            var trt = (RectTransform)tp.transform; trt.anchorMin = trt.anchorMax = new Vector2(1f, 1f);
            tp.raycastTarget = false;
            toast = tp.gameObject.AddComponent<CanvasGroup>(); toast.alpha = 0f; toast.blocksRaycasts = false;
            UIKit.Label(tp.transform, "ui.notebook.updated", 24, Vector2.zero, new Vector2(330, 56), UIKit.Gold);
        }

        private static void Title(Transform parent, string key, Vector2 pos, float size)
        {
            var t = UIKit.Label(parent, key, size, pos, new Vector2(720, 60), InkC);
            t.fontStyle = FontStyles.Bold;
        }

        /// <summary>Croquis à l'encre : contour tremblé de l'île, lavis intérieur, quelques vagues.</summary>
        private static Texture2D SketchTexture()
        {
            const int W = 512, H = 364;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[W * H];
            var rnd = new System.Random(7);
            // Ellipse de l'île (demi-axes 30 × 20 m) avec un bord irrégulier
            float ax = 30f / MapHalfX * W / 2f, az = 20f / MapHalfZ * H / 2f;
            float cx = W / 2f, cy = H / 2f;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = (x - cx) / ax, dy = (y - cy) / az;
                    float ang = Mathf.Atan2(dy, dx);
                    float wobble = 1f + 0.035f * Mathf.Sin(ang * 5f + 1.3f) + 0.02f * Mathf.Sin(ang * 11f) + 0.012f * Mathf.Sin(ang * 23f + 0.5f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / wobble;
                    float edge = Mathf.Abs(d - 1f) * ax;                 // distance au bord (px)
                    float a = Mathf.Clamp01(1.8f - edge) * 0.9f;         // trait d'encre
                    if (d < 1f) a = Mathf.Max(a, 0.06f + 0.05f * Mathf.PerlinNoise(x * 0.03f, y * 0.03f));   // lavis
                    // Vagues : petits arcs hors de l'île
                    if (d > 1.12f && d < 1.5f)
                    {
                        float wave = Mathf.Sin(x * 0.18f) * 3f;
                        float band = Mathf.Repeat(y + wave, 34f);
                        if (band < 1.6f && Mathf.PerlinNoise(x * 0.02f, y * 0.05f) > 0.55f) a = Mathf.Max(a, 0.35f);
                    }
                    px[y * W + x] = new Color32(33, 28, 25, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }
    }
}
