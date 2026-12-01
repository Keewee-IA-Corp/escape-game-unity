using KiriNoShima.Core;
using KiriNoShima.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KiriNoShima.UI
{
    /// <summary>
    /// Interface en jeu, construite par code au démarrage :
    /// réticule (point → anneau sur un objet interactif), invite contextuelle, messages courts,
    /// panneau d'examen d'objet et écran de pause minimal (le vrai menu pause arrive en phase 8).
    /// </summary>
    public class HUD : MonoBehaviour
    {
        [SerializeField] private PlayerInteractor interactor;

        private static readonly Color Ink = new Color(0.97f, 0.94f, 0.86f);
        private static readonly Color Gold = new Color(0.95f, 0.8f, 0.45f);

        private RectTransform reticleDot, reticleRing;
        private Image ringImage;
        private TextMeshProUGUI prompt, message, inspectTitle, inspectBody, inspectHint, pauseText;
        private CanvasGroup messageGroup, inspectGroup, pauseGroup, reticleGroup;
        private Image fade;
        private float fadeFrom, fadeTo, fadeTime, fadeDuration;
        private float messageUntil;
        private bool inspecting;

        // Compteur d'images par seconde : touche F3, ou « ?fps » dans l'adresse de la page (WebGL)
        private TextMeshProUGUI fpsText;
        private bool showFps;
        private float fpsTimer; private int fpsFrames;

        private void Awake()
        {
            if (interactor == null) interactor = FindAnyObjectByType<PlayerInteractor>();
            Build();
            showFps = !string.IsNullOrEmpty(Application.absoluteURL) && Application.absoluteURL.Contains("fps");
        }

        private void OnEnable()
        {
            EventBus.Subscribe<ShowMessageEvent>(OnMessage);
            EventBus.Subscribe<InspectionEvent>(OnInspection);
            EventBus.Subscribe<PauseChangedEvent>(OnPause);
            EventBus.Subscribe<ScreenFadeEvent>(OnFade);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<ShowMessageEvent>(OnMessage);
            EventBus.Unsubscribe<InspectionEvent>(OnInspection);
            EventBus.Unsubscribe<PauseChangedEvent>(OnPause);
            EventBus.Unsubscribe<ScreenFadeEvent>(OnFade);
        }

        private void Update()
        {
            UpdateFps();
            if (fadeTime < fadeDuration)
            {
                fadeTime += Time.unscaledDeltaTime;
                var c = fade.color; c.a = Mathf.Lerp(fadeFrom, fadeTo, Mathf.SmoothStep(0, 1, fadeTime / fadeDuration)); fade.color = c;
            }
            string p = interactor != null ? interactor.PromptText : null;
            bool hasTarget = !string.IsNullOrEmpty(p);
            prompt.text = hasTarget ? p : "";

            // Réticule : petit point, qui s'ouvre en anneau doré sur un objet interactif
            float targetRing = hasTarget ? 1f : 0f;
            float s = Mathf.MoveTowards(reticleRing.localScale.x, targetRing, Time.unscaledDeltaTime * 6f);
            reticleRing.localScale = Vector3.one * s;
            ringImage.color = new Color(Gold.r, Gold.g, Gold.b, s * 0.9f);
            reticleDot.localScale = Vector3.one * (hasTarget ? 0.7f : 1f);
            reticleGroup.alpha = inspecting || GamePause.IsPaused ? 0f : 1f;

            // Message qui s'efface doucement
            float a = Mathf.Clamp01((messageUntil - Time.unscaledTime) / 0.5f);
            messageGroup.alpha = a;

            inspectGroup.alpha = Mathf.MoveTowards(inspectGroup.alpha, inspecting ? 1f : 0f, Time.unscaledDeltaTime * 5f);
            pauseGroup.alpha = Mathf.MoveTowards(pauseGroup.alpha, GamePause.IsPaused ? 1f : 0f, Time.unscaledDeltaTime * 6f);
            if (inspecting) inspectHint.text = InspectHint();
            if (GamePause.IsPaused) pauseText.text = PauseHint();
        }

        private void UpdateFps()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.f3Key.wasPressedThisFrame) showFps = !showFps;
            fpsFrames++; fpsTimer += Time.unscaledDeltaTime;
            if (fpsTimer >= 0.5f)
            {
                fpsText.text = showFps ? $"{fpsFrames / fpsTimer:F0} FPS  ({fpsTimer * 1000f / fpsFrames:F1} ms)" : "";
                fpsFrames = 0; fpsTimer = 0f;
            }
        }

        // ------------------------------------------------------------------ événements

        private void OnMessage(ShowMessageEvent e)
        {
            message.text = e.Text;
            messageUntil = Time.unscaledTime + e.Duration;
        }

        private void OnInspection(InspectionEvent e)
        {
            inspecting = e.Active;
            if (!e.Active) return;
            inspectTitle.text = e.Title ?? "";
            inspectBody.text = e.Description ?? "";
        }

        private void OnPause(PauseChangedEvent e) { }

        private void OnFade(ScreenFadeEvent e)
        {
            fadeFrom = fade.color.a; fadeTo = e.Alpha;
            fade.color = new Color(e.Color.r, e.Color.g, e.Color.b, fadeFrom);
            fadeTime = 0f; fadeDuration = Mathf.Max(0.01f, e.Duration);
        }

        private static string InspectHint()
        {
            var kind = GameInput.Instance != null ? GameInput.Instance.LastDevice : InputDeviceKind.KeyboardMouse;
            return kind switch
            {
                InputDeviceKind.Gamepad => "Stick droit : tourner   ·   (A) / (B) : reposer",
                InputDeviceKind.Touch => "Glisser : tourner   ·   bouton d'action : reposer",
                _ => "Souris : tourner   ·   [E] ou clic droit : reposer"
            };
        }

        private static string PauseHint()
        {
            var kind = GameInput.Instance != null ? GameInput.Instance.LastDevice : InputDeviceKind.KeyboardMouse;
            string resume = kind switch
            {
                InputDeviceKind.Gamepad => "Start pour reprendre",
                InputDeviceKind.Touch => "Touchez le bouton pause pour reprendre",
                _ => "Cliquez pour reprendre"
            };
            return "<size=140%><color=#F2CC73>Pause</color></size>\n\n" + resume +
                   "\n\n<size=75%><alpha=#B0>ZQSD / WASD / flèches : se déplacer · Maj : courir · souris : regarder · E : interagir · Échap : pause</size>";
        }

        // ------------------------------------------------------------------ construction

        private void Build()
        {
            var canvasGo = new GameObject("HUD_Canvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            var root = (RectTransform)canvasGo.transform;

            // Réticule
            var reticle = Rect("Reticle", root, Vector2.zero, new Vector2(40, 40));
            reticleGroup = reticle.gameObject.AddComponent<CanvasGroup>();
            reticleGroup.blocksRaycasts = false;
            reticleDot = ImageRect("Dot", reticle, Vector2.zero, new Vector2(7, 7), Sprites.Disc, new Color(1, 1, 1, 0.85f));
            reticleRing = ImageRect("Ring", reticle, Vector2.zero, new Vector2(30, 30), Sprites.Ring, Gold);
            ringImage = reticleRing.GetComponent<Image>();
            reticleRing.localScale = Vector3.zero;

            prompt = Text("Prompt", root, new Vector2(0, -62), new Vector2(900, 50), 30, Ink, TextAlignmentOptions.Center);

            // Message
            var msg = Rect("Message", root, new Vector2(0, -170), new Vector2(1200, 120));
            messageGroup = msg.gameObject.AddComponent<CanvasGroup>();
            messageGroup.alpha = 0f;
            message = Text("Text", msg, Vector2.zero, new Vector2(1200, 120), 30, Ink, TextAlignmentOptions.Center);
            message.fontStyle = FontStyles.Italic;

            // Panneau d'examen (bas de l'écran)
            var panel = ImageRect("InspectPanel", root, Vector2.zero, Vector2.zero, null, new Color(0.03f, 0.04f, 0.05f, 0.72f));
            panel.anchorMin = new Vector2(0f, 0f); panel.anchorMax = new Vector2(1f, 0f);
            panel.pivot = new Vector2(0.5f, 0f);
            panel.sizeDelta = new Vector2(0f, 360f); panel.anchoredPosition = Vector2.zero;
            inspectGroup = panel.gameObject.AddComponent<CanvasGroup>();
            inspectGroup.alpha = 0f; inspectGroup.blocksRaycasts = false;
            inspectTitle = Text("Title", panel, new Vector2(0, -30), new Vector2(1600, 50), 38, Gold, TextAlignmentOptions.Center, top: true);
            inspectBody = Text("Body", panel, new Vector2(0, -80), new Vector2(1500, 230), 27, Ink, TextAlignmentOptions.Top, top: true);
            inspectBody.enableAutoSizing = true; inspectBody.fontSizeMin = 17f; inspectBody.fontSizeMax = 27f;
            inspectHint = Text("Hint", panel, new Vector2(0, -318), new Vector2(1500, 40), 22, new Color(Ink.r, Ink.g, Ink.b, 0.6f), TextAlignmentOptions.Center, top: true);

            // Pause
            var pause = ImageRect("Pause", root, Vector2.zero, Vector2.zero, null, new Color(0.02f, 0.03f, 0.04f, 0.62f));
            pause.anchorMin = Vector2.zero; pause.anchorMax = Vector2.one; pause.sizeDelta = Vector2.zero;
            pauseGroup = pause.gameObject.AddComponent<CanvasGroup>();
            pauseGroup.alpha = 0f; pauseGroup.blocksRaycasts = false;
            pauseText = Text("Text", pause, Vector2.zero, new Vector2(1500, 500), 34, Ink, TextAlignmentOptions.Center);

            // Fondu plein écran (au-dessus de tout le reste du HUD)
            var fadeRt = ImageRect("Fade", root, Vector2.zero, Vector2.zero, null, new Color(1, 1, 1, 0));
            fadeRt.anchorMin = Vector2.zero; fadeRt.anchorMax = Vector2.one; fadeRt.sizeDelta = Vector2.zero;
            fade = fadeRt.GetComponent<Image>();

            fpsText = Text("Fps", root, new Vector2(20, -20), new Vector2(400, 40), 24, new Color(0.7f, 1f, 0.7f), TextAlignmentOptions.TopLeft, top: true);
            var fr = fpsText.rectTransform; fr.anchorMin = fr.anchorMax = new Vector2(0f, 1f); fr.pivot = new Vector2(0f, 1f);
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        private static RectTransform ImageRect(string name, Transform parent, Vector2 pos, Vector2 size, Sprite sprite, Color color)
        {
            var rt = Rect(name, parent, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return rt;
        }

        private static TextMeshProUGUI Text(string name, Transform parent, Vector2 pos, Vector2 size, float fontSize, Color color,
            TextAlignmentOptions align, bool top = false)
        {
            var rt = Rect(name, parent, pos, size);
            if (top) { rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f); rt.pivot = new Vector2(0.5f, 1f); }
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.Normal;
            // Ombre légère pour rester lisible sur le ciel clair
            t.fontMaterial.EnableKeyword("UNDERLAY_ON");
            t.fontMaterial.SetColor("_UnderlayColor", new Color(0, 0, 0, 0.75f));
            t.fontMaterial.SetFloat("_UnderlayOffsetX", 0.6f);
            t.fontMaterial.SetFloat("_UnderlayOffsetY", -0.6f);
            t.fontMaterial.SetFloat("_UnderlaySoftness", 0.4f);
            return t;
        }
    }

    /// <summary>Petits sprites générés par code (disque, anneau) pour l'interface.</summary>
    public static class Sprites
    {
        private static Sprite disc, ring;
        public static Sprite Disc => disc != null ? disc : disc = Make(64, 0f, 1f);
        public static Sprite Ring => ring != null ? ring : ring = Make(64, 0.72f, 1f);

        private static Sprite Make(int size, float inner, float outer)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            float c = (size - 1) / 2f;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                    float a = Mathf.Clamp01((outer - d) * c) * Mathf.Clamp01((d - inner) * c + (inner <= 0f ? 1f : 0f));
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
