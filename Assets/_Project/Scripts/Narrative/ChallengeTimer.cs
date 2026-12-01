using KiriNoShima.Core;
using KiriNoShima.Player;
using KiriNoShima.UI;
using TMPro;
using UnityEngine;

namespace KiriNoShima.Narrative
{
    /// <summary>
    /// Mode Défi : 30 minutes avant que le Kiri n'engloutisse l'île. Le temps restant s'affiche en haut de l'écran
    /// (et rougit sur la dernière minute). À zéro : écran « Le Kiri t'a englouti… », Réessayer ou Menu principal.
    /// </summary>
    public class ChallengeTimer : MonoBehaviour
    {
        private TextMeshProUGUI timerText;
        private CanvasGroup timerGroup, overGroup;
        private bool over, won;

        private static bool Active => GameManager.Instance != null && GameManager.Instance.State.challenge && !GameSession.InMenu;

        private void Start()
        {
            Build();
            timerGroup.alpha = Active ? 1f : 0f;
        }

        private void OnEnable() => EventBus.Subscribe<EndingStartedEvent>(OnEnding);
        private void OnDisable() => EventBus.Unsubscribe<EndingStartedEvent>(OnEnding);
        private void OnEnding(EndingStartedEvent e) => won = true;

        private void Update()
        {
            if (!Active || over || timerText == null) return;
            if (won) { timerGroup.alpha = 0f; return; }
            float left = Mathf.Max(0f, GameSession.ChallengeDuration - GameManager.Instance.State.playTime);
            int s = Mathf.CeilToInt(left);
            timerText.text = Loc.F("ui.challenge.timer", $"{s / 60:00}:{s % 60:00}");
            timerText.color = left < 60f ? Color.Lerp(UIKit.Ink, new Color(1f, 0.35f, 0.25f), 0.5f + 0.5f * Mathf.Sin(Time.time * 6f)) : UIKit.Ink;
            if (left <= 0f) GameOver();
        }

        private void GameOver()
        {
            over = true;
            UIState.PushModal();
            var player = FindAnyObjectByType<FirstPersonController>();
            if (player != null) player.Block();
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            EventBus.Publish(new ScreenFadeEvent(new Color(0.92f, 0.94f, 0.96f), 1f, 3f));
            timerGroup.alpha = 0f;
            if (DialogueManager.Instance != null) DialogueManager.Instance.Clear();
            StartCoroutine(ShowOver());
        }

        private System.Collections.IEnumerator ShowOver()
        {
            yield return new WaitForSeconds(2.5f);
            for (float t = 0; t < 1f; t += Time.deltaTime / 1.2f) { overGroup.alpha = t; yield return null; }
            overGroup.alpha = 1f; overGroup.blocksRaycasts = overGroup.interactable = true;
        }

        private void Build()
        {
            UIKit.EnsureEventSystem();
            var canvas = UIKit.Canvas("Challenge_Canvas", 45, transform);
            var tp = UIKit.Panel("Timer", canvas, new Vector2(0, -50), new Vector2(300, 64), new Color(0.03f, 0.04f, 0.06f, 0.55f));
            var trt = (RectTransform)tp.transform; trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 1f);
            tp.raycastTarget = false;
            timerGroup = tp.gameObject.AddComponent<CanvasGroup>(); timerGroup.blocksRaycasts = false;
            timerText = UIKit.Label(tp.transform, "", 36, Vector2.zero, new Vector2(300, 64), UIKit.Ink);
            Destroy(timerText.GetComponent<LocalizedText>());

            var over = UIKit.Rect("GameOver", canvas, Vector2.zero, new Vector2(1400, 700));
            overGroup = over.gameObject.AddComponent<CanvasGroup>(); overGroup.alpha = 0f; overGroup.blocksRaycasts = false; overGroup.interactable = false;
            var dark = new Color(0.1f, 0.11f, 0.14f);
            UIKit.Label(over, "ui.gameover.title", 64, new Vector2(0, 180), new Vector2(1400, 100), dark);
            UIKit.Label(over, "ui.gameover.text", 32, new Vector2(0, 70), new Vector2(1200, 100), new Color(0.2f, 0.22f, 0.26f)).fontStyle = FontStyles.Italic;
            UIKit.Button(over, "ui.gameover.retry", new Vector2(-260, -120), new Vector2(440, 80), () => GameSession.Launch(GameSession.StartMode.Challenge));
            UIKit.Button(over, "end.menu", new Vector2(260, -120), new Vector2(440, 80), GameSession.BackToMenu);
        }
    }
}
