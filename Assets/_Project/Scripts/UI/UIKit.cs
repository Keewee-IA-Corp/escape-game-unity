using System;
using KiriNoShima.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace KiriNoShima.UI
{
    /// <summary>
    /// Petite boîte à outils pour construire l'interface par code (uGUI + TextMeshPro), dans un style commun :
    /// encre et or sur papier sombre. Les textes passent par <see cref="Loc"/> et se mettent à jour
    /// quand la langue change (<see cref="LocalizedText"/>).
    /// </summary>
    public static class UIKit
    {
        public static readonly Color Ink = new Color(0.97f, 0.94f, 0.86f);
        public static readonly Color Gold = new Color(0.95f, 0.8f, 0.45f);
        public static readonly Color Dark = new Color(0.03f, 0.04f, 0.06f, 0.93f);   // espace linéaire : un voile sombre paraît plus léger
        public static readonly Color ButtonBg = new Color(0.12f, 0.12f, 0.14f, 0.9f);
        public static readonly Color ButtonHover = new Color(0.32f, 0.26f, 0.14f, 0.95f);

        public static RectTransform Canvas(string name, int order, Transform parent = null)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            if (parent != null) go.transform.SetParent(parent, false);
            var c = go.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = order;
            var s = go.GetComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920, 1080); s.matchWidthOrHeight = 0.5f;
            return (RectTransform)go.transform;
        }

        public static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        public static RectTransform Rect(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Fill(RectTransform rt) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.sizeDelta = Vector2.zero; rt.anchoredPosition = Vector2.zero; return rt; }

        public static Image Panel(string name, Transform parent, Vector2 pos, Vector2 size, Color color)
        {
            var rt = Rect(name, parent, pos, size);
            var img = rt.gameObject.AddComponent<Image>(); img.color = color;
            return img;
        }

        /// <summary>Texte localisé (clé ou texte brut) ; se retraduit quand la langue change.</summary>
        public static TextMeshProUGUI Label(Transform parent, string keyOrText, float size, Vector2 pos, Vector2 box, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var rt = Rect("Text", parent, pos, box);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.fontSize = size; t.color = color; t.alignment = align; t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.Normal;
            var lt = rt.gameObject.AddComponent<LocalizedText>(); lt.Set(keyOrText);
            return t;
        }

        public static Button Button(Transform parent, string labelKey, Vector2 pos, Vector2 size, Action onClick, float fontSize = 34)
        {
            var img = Panel("Button", parent, pos, size, ButtonBg);
            img.raycastTarget = true;
            var b = img.gameObject.AddComponent<Button>();
            var colors = b.colors; colors.normalColor = Color.white; colors.highlightedColor = new Color(1.6f, 1.3f, 0.9f); colors.pressedColor = new Color(0.8f, 0.7f, 0.5f);
            colors.selectedColor = new Color(1.4f, 1.2f, 0.85f); colors.colorMultiplier = 1.6f; b.colors = colors;
            b.onClick.AddListener(KiriNoShima.Audio.AudioManager.UIClick);
            b.onClick.AddListener(() => onClick?.Invoke());
            var t = Label(img.transform, labelKey, fontSize, Vector2.zero, size, Ink);
            // Liseré doré
            var line = Panel("Line", img.transform, new Vector2(0, -size.y / 2f + 2f), new Vector2(size.x - 20f, 2f), new Color(Gold.r, Gold.g, Gold.b, 0.6f));
            line.raycastTarget = false;
            return b;
        }

        /// <summary>Curseur horizontal (0..1 par défaut) avec étiquette localisée.</summary>
        public static Slider Slider(Transform parent, string labelKey, Vector2 pos, float value, Action<float> onChange, float min = 0f, float max = 1f)
        {
            var row = Rect("Slider_" + labelKey, parent, pos, new Vector2(900, 60));
            Label(row, labelKey, 30, new Vector2(-260, 0), new Vector2(500, 60), Ink, TextAlignmentOptions.MidlineRight);
            var bar = Panel("Bar", row, new Vector2(220, 0), new Vector2(380, 10), new Color(1, 1, 1, 0.25f));
            var fillArea = Rect("FillArea", bar.transform, Vector2.zero, Vector2.zero); Fill(fillArea);
            var fill = Panel("Fill", fillArea, Vector2.zero, Vector2.zero, Gold); Fill((RectTransform)fill.transform);
            var handleArea = Rect("HandleArea", bar.transform, Vector2.zero, Vector2.zero); Fill(handleArea);
            var handle = Panel("Handle", handleArea, Vector2.zero, new Vector2(26, 36), Ink);
            var s = bar.gameObject.AddComponent<Slider>();
            s.fillRect = (RectTransform)fill.transform; s.handleRect = (RectTransform)handle.transform; s.targetGraphic = handle;
            s.minValue = min; s.maxValue = max; s.value = value;
            s.onValueChanged.AddListener(v => onChange?.Invoke(v));
            return s;
        }

        /// <summary>Bouton à bascule (Oui / Non, langue…) : le texte est recalculé par <paramref name="valueText"/>.</summary>
        public static Button Cycle(Transform parent, string labelKey, Vector2 pos, Func<string> valueText, Action onClick)
        {
            var row = Rect("Cycle_" + labelKey, parent, pos, new Vector2(900, 60));
            Label(row, labelKey, 30, new Vector2(-260, 0), new Vector2(500, 60), Ink, TextAlignmentOptions.MidlineRight);
            var b = Button(row, valueText(), new Vector2(220, 0), new Vector2(380, 56), null, 28);
            var lt = b.GetComponentInChildren<LocalizedText>();
            lt.SetDynamic(valueText);
            b.onClick.AddListener(() => { onClick?.Invoke(); lt.Refresh(); });
            return b;
        }
    }

    /// <summary>Retraduit un texte TextMeshPro quand la langue change.</summary>
    [RequireComponent(typeof(TextMeshProUGUI))]
    public class LocalizedText : MonoBehaviour
    {
        private string key;
        private object[] args;
        private Func<string> dynamicKey;
        private TextMeshProUGUI text;

        public void Set(string keyOrText, params object[] formatArgs)
        {
            key = keyOrText; args = formatArgs; dynamicKey = null;
            if (text == null) text = GetComponent<TextMeshProUGUI>();
            Refresh();
        }

        /// <summary>La clé est recalculée à chaque rafraîchissement (valeur d'un réglage).</summary>
        public void SetDynamic(Func<string> keyProvider) { dynamicKey = keyProvider; Refresh(); }

        private void OnEnable() { EventBus.Subscribe<LanguageChangedEvent>(OnLang); Refresh(); }
        private void OnDisable() => EventBus.Unsubscribe<LanguageChangedEvent>(OnLang);
        private void OnLang(LanguageChangedEvent e) => Refresh();

        public void Refresh()
        {
            if (dynamicKey != null) key = dynamicKey();
            if (text == null) text = GetComponent<TextMeshProUGUI>();
            if (text == null || key == null) return;
            text.text = args != null && args.Length > 0 ? Loc.F(key, args) : Loc.T(key);
        }
    }
}
