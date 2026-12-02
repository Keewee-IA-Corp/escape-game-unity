using KiriNoShima.Core;
using KiriNoShima.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.UI;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace KiriNoShima.UI
{
    /// <summary>
    /// Commandes tactiles (mobile) :
    /// - moitié gauche : joystick virtuel qui apparaît sous le doigt ;
    /// - moitié droite : glisser pour regarder ;
    /// - boutons « Agir » (bas droite) et pause (haut droite).
    /// Les commandes n'apparaissent qu'au premier toucher (ou d'emblée sur plateforme mobile).
    /// Elles écrivent dans <see cref="GameInput"/>, comme les autres périphériques.
    /// </summary>
    /// Ordre d'exécution : après GameInput (-100) mais AVANT le contrôleur du joueur (0). Sinon le glissé
    /// « regarder », ajouté après la lecture du joueur puis effacé par GameInput.LateUpdate, était perdu.
    [DefaultExecutionOrder(-95)]
    public class TouchControls : MonoBehaviour
    {
        [SerializeField] private float joystickRadius = 110f;

        private Canvas canvas;
        private CanvasGroup group;
        private RectTransform root, stickBase, stickKnob, actButton, pauseButton, notebookButton, hintButton;
        private int moveFinger = -1, lookFinger = -1;
        private Vector2 moveOrigin, lookLast;
        private bool visible;

        private void OnEnable()
        {
            EnhancedTouchSupport.Enable();
            if (canvas == null) Build();
            SetVisible(Application.isMobilePlatform);
        }

        private void OnDisable()
        {
            if (GameInput.Instance != null) GameInput.Instance.VirtualMove = Vector2.zero;
            EnhancedTouchSupport.Disable();
        }

        private void Update()
        {
            var input = GameInput.Instance;
            if (input == null) return;

            // Menus ouverts (pause, carnet, menu principal) : ils ont leurs propres boutons
            bool hidden = GamePause.IsPaused || UIState.ModalOpen || GameSession.InMenu;
            group.alpha = visible && !hidden ? 1f : 0f;
            if (hidden)
            {
                if (moveFinger >= 0) { moveFinger = -1; input.VirtualMove = Vector2.zero; stickBase.gameObject.SetActive(false); }
                lookFinger = -1;
                return;
            }

            foreach (var touch in Touch.activeTouches)
            {
                if (!visible) SetVisible(true);
                input.MarkTouch();
                int id = touch.finger.index;
                Vector2 pos = touch.screenPosition;

                switch (touch.phase)
                {
                    case UnityEngine.InputSystem.TouchPhase.Began:
                        if (Contains(actButton, pos)) { input.TouchInteract(); Pulse(actButton); }
                        else if (Contains(pauseButton, pos)) { input.TouchPause(); Pulse(pauseButton); }
                        else if (Contains(notebookButton, pos)) { input.TouchNotebook(); Pulse(notebookButton); }
                        else if (Contains(hintButton, pos)) { input.TouchHint(); Pulse(hintButton); }
                        else if (pos.x < Screen.width * 0.45f && moveFinger < 0)
                        {
                            moveFinger = id;
                            moveOrigin = pos;
                            stickBase.gameObject.SetActive(true);
                            stickBase.anchoredPosition = ToCanvas(pos);
                            stickKnob.anchoredPosition = Vector2.zero;
                        }
                        else if (lookFinger < 0) { lookFinger = id; lookLast = pos; }
                        break;

                    case UnityEngine.InputSystem.TouchPhase.Moved:
                    case UnityEngine.InputSystem.TouchPhase.Stationary:
                        if (id == moveFinger)
                        {
                            float scale = canvas.scaleFactor;
                            Vector2 offset = (pos - moveOrigin) / scale;
                            Vector2 clamped = Vector2.ClampMagnitude(offset, joystickRadius);
                            stickKnob.anchoredPosition = clamped;
                            input.VirtualMove = clamped / joystickRadius;
                        }
                        else if (id == lookFinger)
                        {
                            // Delta calculé à partir des positions : touch.delta peut rester nul
                            // (navigateurs mobiles, ordre des événements), la position est toujours fiable.
                            input.AddTouchLook(pos - lookLast);
                            lookLast = pos;
                        }
                        break;

                    case UnityEngine.InputSystem.TouchPhase.Ended:
                    case UnityEngine.InputSystem.TouchPhase.Canceled:
                        if (id == moveFinger)
                        {
                            moveFinger = -1;
                            input.VirtualMove = Vector2.zero;
                            stickBase.gameObject.SetActive(false);
                        }
                        if (id == lookFinger) lookFinger = -1;
                        break;
                }
            }

            // Retour visuel des boutons
            foreach (var b in new[] { actButton, pauseButton, notebookButton, hintButton })
                b.localScale = Vector3.MoveTowards(b.localScale, Vector3.one, Time.unscaledDeltaTime * 3f);
        }

        private void SetVisible(bool v)
        {
            visible = v;
            group.alpha = v ? 1f : 0f;
        }

        private static bool Contains(RectTransform rt, Vector2 screenPos) =>
            RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos, null);

        private Vector2 ToCanvas(Vector2 screenPos)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screenPos, null, out var local);
            return local;
        }

        private static void Pulse(RectTransform rt) => rt.localScale = Vector3.one * 0.85f;

        private void Build()
        {
            var go = new GameObject("Touch_Canvas", typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            root = (RectTransform)go.transform;
            group = go.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;

            // Joystick (centré sur le doigt, en coordonnées du canvas)
            stickBase = Circle("StickBase", root, new Vector2(joystickRadius * 2f, joystickRadius * 2f), new Color(1f, 1f, 1f, 0.15f), Sprites.Ring);
            stickBase.anchorMin = stickBase.anchorMax = new Vector2(0.5f, 0.5f);
            stickKnob = Circle("Knob", stickBase, new Vector2(90f, 90f), new Color(1f, 1f, 1f, 0.45f), Sprites.Disc);
            stickBase.gameObject.SetActive(false);

            actButton = Circle("ActButton", root, new Vector2(170f, 170f), new Color(0.95f, 0.8f, 0.45f, 0.35f), Sprites.Disc);
            actButton.anchorMin = actButton.anchorMax = new Vector2(1f, 0f);
            actButton.anchoredPosition = new Vector2(-170f, 170f);
            Label(actButton, Loc.T("ui.touch.act"), 34);

            pauseButton = Circle("PauseButton", root, new Vector2(100f, 100f), new Color(1f, 1f, 1f, 0.2f), Sprites.Disc);
            pauseButton.anchorMin = pauseButton.anchorMax = new Vector2(1f, 1f);
            pauseButton.anchoredPosition = new Vector2(-90f, -90f);
            Label(pauseButton, "II", 38);

            notebookButton = Circle("NotebookButton", root, new Vector2(100f, 100f), new Color(1f, 1f, 1f, 0.2f), Sprites.Disc);
            notebookButton.anchorMin = notebookButton.anchorMax = new Vector2(1f, 1f);
            notebookButton.anchoredPosition = new Vector2(-210f, -90f);
            Label(notebookButton, "帳", 44);

            hintButton = Circle("HintButton", root, new Vector2(110f, 110f), new Color(1f, 1f, 1f, 0.2f), Sprites.Disc);
            hintButton.anchorMin = hintButton.anchorMax = new Vector2(1f, 0f);
            hintButton.anchoredPosition = new Vector2(-330f, 110f);
            Label(hintButton, "?", 50);
        }

        private static RectTransform Circle(string name, Transform parent, Vector2 size, Color color, Sprite sprite)
        {
            var g = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)g.transform;
            rt.SetParent(parent, false);
            rt.sizeDelta = size;
            var img = g.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return rt;
        }

        private static void Label(RectTransform parent, string text, float size)
        {
            var g = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            var rt = (RectTransform)g.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.sizeDelta = Vector2.zero;
            var t = g.GetComponent<TextMeshProUGUI>();
            t.text = text; t.fontSize = size; t.alignment = TextAlignmentOptions.Center;
            t.color = new Color(1f, 1f, 1f, 0.9f); t.raycastTarget = false;
        }
    }
}
