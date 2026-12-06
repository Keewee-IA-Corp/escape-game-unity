using KiriNoShima.Core;
using TMPro;
using UnityEngine;

namespace KiriNoShima.UI
{
    /// <summary>
    /// Écran de fin (scène « Ending ») : titre, temps de jeu, indices utilisés, citation de Sora, crédits,
    /// boutons « Rejouer » (nouvelle partie, sans menu) et « Menu principal ». Construit par code et traduit.
    /// </summary>
    public class EndScreen : MonoBehaviour
    {
        private CanvasGroup group;

        private void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            GamePause.Set(false);
            GameSession.InMenu = false;
            UIKit.EnsureEventSystem();
            Build();
        }

        private void Update()
        {
            if (group != null && group.alpha < 1f) group.alpha = Mathf.MoveTowards(group.alpha, 1f, Time.deltaTime * 0.5f);
        }

        private void Build()
        {
            var root = UIKit.Canvas("EndCanvas", 10);
            group = root.gameObject.AddComponent<CanvasGroup>(); group.alpha = 0f;

            var veil = UIKit.Panel("Veil", root, Vector2.zero, Vector2.zero, new Color(0.03f, 0.04f, 0.06f, 0.55f));
            UIKit.Fill((RectTransform)veil.transform); veil.raycastTarget = false;

            Raw(root, "霧の島", 120, new Vector2(0, 330), new Color(0.97f, 0.92f, 0.78f));
            UIKit.Label(root, GameResult.Challenge ? "end.challenge" : "end.title", 48, new Vector2(0, 215), new Vector2(1700, 70), UIKit.Gold);
            if (GameResult.HasResult)
            {
                var stats = UIKit.Label(root, "end.time", 36, new Vector2(0, 120), new Vector2(1700, 50), Color.white);
                stats.GetComponent<LocalizedText>().Set("end.time", GameResult.FormatTime(GameResult.PlayTime));
                var hints = UIKit.Label(root, "end.hints", 36, new Vector2(0, 70), new Vector2(1700, 50), Color.white);
                hints.GetComponent<LocalizedText>().Set("end.hints", GameResult.HintsUsed);
            }
            else UIKit.Label(root, "end.thanks", 36, new Vector2(0, 90), new Vector2(1700, 60), Color.white);

            UIKit.Label(root, "end.quote", 30, new Vector2(0, -30), new Vector2(1700, 60), new Color(0.85f, 0.88f, 0.92f)).fontStyle = FontStyles.Italic;
            UIKit.Label(root, "end.credits", 20, new Vector2(0, -182), new Vector2(1760, 200), new Color(0.8f, 0.82f, 0.85f));

            UIKit.Button(root, "end.replay", new Vector2(-250, -360), new Vector2(420, 80), () => GameSession.Launch(GameSession.StartMode.NewGame));
            UIKit.Button(root, "end.menu", new Vector2(250, -360), new Vector2(420, 80), GameSession.BackToMenu);
        }

        private static void Raw(Transform parent, string s, float size, Vector2 pos, Color c)
        {
            var t = UIKit.Label(parent, s, size, pos, new Vector2(1700, 200), c);
            Destroy(t.GetComponent<LocalizedText>());
            t.text = s;
        }
    }
}
