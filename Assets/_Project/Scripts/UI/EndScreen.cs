using KiriNoShima.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace KiriNoShima.UI
{
    /// <summary>
    /// Écran de fin (scène « Ending ») : titre, temps de jeu, indices utilisés, crédits, bouton « Rejouer ».
    /// Construit par code ; la version définitive (menus, localisation) arrive en phase 8.
    /// </summary>
    public class EndScreen : MonoBehaviour
    {
        [SerializeField] private string replayScene = "Island";
        [TextArea(4, 12)]
        [SerializeField] private string credits =
            "Conception : Keewee IA Corp — Développement : Claude Code (Anthropic)\n" +
            "Textures, modèles et ciel : Poly Haven et ambientCG (CC0) — Polices : Noto Serif JP, Liberation Sans (OFL)\n" +
            "Moteur : Unity 6 — Liste complète dans CREDITS.md";

        private CanvasGroup group;

        private void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            GamePause.Set(false);
            Build();
        }

        private void Update()
        {
            if (group != null && group.alpha < 1f) group.alpha = Mathf.MoveTowards(group.alpha, 1f, Time.deltaTime * 0.5f);
        }

        private void Build()
        {
            var canvasGo = new GameObject("EndCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;
            group = canvasGo.AddComponent<CanvasGroup>(); group.alpha = 0f;
            var root = (RectTransform)canvasGo.transform;

            var bg = new GameObject("Veil", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(root, false);
            var brt = (RectTransform)bg.transform; brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one; brt.sizeDelta = Vector2.zero;
            bg.GetComponent<Image>().color = new Color(0.03f, 0.04f, 0.06f, 0.55f);

            Text(root, "霧の島", 120, new Vector2(0, 300), new Color(0.97f, 0.92f, 0.78f));
            Text(root, "Kiri no Shima — Fin", 48, new Vector2(0, 190), new Color(0.95f, 0.8f, 0.45f));
            string stats = GameResult.HasResult
                ? $"Temps de jeu : {GameResult.FormatTime(GameResult.PlayTime)}\nIndices utilisés : {GameResult.HintsUsed}"
                : "Merci d'avoir joué.";
            Text(root, stats, 36, new Vector2(0, 60), Color.white);
            Text(root, "« Je suis cette île, et cette île se souvient de toi désormais. »", 30, new Vector2(0, -60), new Color(0.85f, 0.88f, 0.92f)).fontStyle = FontStyles.Italic;
            Text(root, credits, 22, new Vector2(0, -200), new Color(0.8f, 0.82f, 0.85f));

            // Bouton « Rejouer »
            var btn = new GameObject("Replay", typeof(RectTransform), typeof(Image), typeof(Button));
            btn.transform.SetParent(root, false);
            var rt = (RectTransform)btn.transform; rt.sizeDelta = new Vector2(320, 80); rt.anchoredPosition = new Vector2(0, -360);
            btn.GetComponent<Image>().color = new Color(0.95f, 0.8f, 0.45f, 0.9f);
            btn.GetComponent<Button>().onClick.AddListener(() => SceneManager.LoadScene(replayScene));
            var label = Text(rt, "Rejouer", 36, Vector2.zero, new Color(0.1f, 0.08f, 0.05f));
            label.rectTransform.sizeDelta = rt.sizeDelta;

            if (FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
                new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
        }

        private static TextMeshProUGUI Text(Transform parent, string s, float size, Vector2 pos, Color c)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform; rt.sizeDelta = new Vector2(1700, 200); rt.anchoredPosition = pos;
            var t = go.AddComponent<TextMeshProUGUI>();
            t.text = s; t.fontSize = size; t.color = c; t.alignment = TextAlignmentOptions.Center; t.raycastTarget = false;
            return t;
        }
    }
}
