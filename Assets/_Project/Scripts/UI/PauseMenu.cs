using KiriNoShima.Core;
using KiriNoShima.Player;
using UnityEngine;

namespace KiriNoShima.UI
{
    /// <summary>
    /// Menu pause (Échap / Start / bouton tactile) : Reprendre, Carnet, Options, Recommencer, Menu principal
    /// (et Quitter hors navigateur). La pause elle-même est gérée par <see cref="GamePause"/> et <see cref="CursorManager"/>.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        private CanvasGroup group;
        private GameObject main, options;

        private void Awake()
        {
            UIKit.EnsureEventSystem();
            Build();
        }

        private void OnEnable() => EventBus.Subscribe<PauseChangedEvent>(OnPause);
        private void OnDisable() => EventBus.Unsubscribe<PauseChangedEvent>(OnPause);

        private void OnPause(PauseChangedEvent e)
        {
            bool show = e.Paused && !GameSession.InMenu;
            group.alpha = show ? 1f : 0f;
            group.blocksRaycasts = group.interactable = show;
            main.SetActive(true); options.SetActive(false);
        }

        private void Resume()
        {
            GamePause.Set(false);
            if (GameInput.Instance == null || GameInput.Instance.LastDevice != InputDeviceKind.Touch)
            { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        }

        private void OpenNotebook()
        {
            GamePause.Set(false);
            if (Notebook.Instance != null) Notebook.Instance.Open();
        }

        private void Build()
        {
            var canvas = UIKit.Canvas("Pause_Canvas", 40, transform);
            group = canvas.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f; group.blocksRaycasts = false; group.interactable = false;
            var veil = UIKit.Panel("Veil", canvas, Vector2.zero, Vector2.zero, new Color(0.02f, 0.03f, 0.04f, 0.7f));
            UIKit.Fill((RectTransform)veil.transform);

            main = UIKit.Rect("Main", canvas, Vector2.zero, new Vector2(800, 900)).gameObject;
            var m = main.transform;
            UIKit.Label(m, "ui.pause.title", 72, new Vector2(0, 340), new Vector2(800, 100), UIKit.Gold);
            float y = 210f; const float step = 96f;
            var size = new Vector2(460, 78);
            UIKit.Button(m, "ui.pause.resume", new Vector2(0, y), size, Resume); y -= step;
            UIKit.Button(m, "ui.pause.notebook", new Vector2(0, y), size, OpenNotebook); y -= step;
            UIKit.Button(m, "ui.pause.options", new Vector2(0, y), size, () => { main.SetActive(false); options.SetActive(true); }); y -= step;
            UIKit.Button(m, "ui.pause.restart", new Vector2(0, y), size, () =>
                GameSession.Launch(GameManager.Instance != null && GameManager.Instance.State.challenge
                    ? GameSession.StartMode.Challenge : GameSession.StartMode.NewGame)); y -= step;
            UIKit.Button(m, "ui.pause.mainmenu", new Vector2(0, y), size, GameSession.BackToMenu); y -= step;
            if (Application.platform != RuntimePlatform.WebGLPlayer)
                UIKit.Button(m, "ui.pause.quit", new Vector2(0, y), size, Application.Quit);
            UIKit.Label(m, "ui.controls", 22, new Vector2(0, -420), new Vector2(1500, 70), new Color(UIKit.Ink.r, UIKit.Ink.g, UIKit.Ink.b, 0.65f));

            options = OptionsPanel.Build(canvas, () => { options.SetActive(false); main.SetActive(true); }, showRandomCodes: false);
        }
    }
}
