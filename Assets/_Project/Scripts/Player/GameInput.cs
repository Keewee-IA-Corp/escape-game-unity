using UnityEngine;
using UnityEngine.InputSystem;

namespace KiriNoShima.Player
{
    /// <summary>Type de périphérique utilisé en dernier (pour adapter les invites à l'écran).</summary>
    public enum InputDeviceKind { KeyboardMouse, Gamepad, Touch }

    /// <summary>
    /// Point d'entrée unique des commandes du joueur (New Input System).
    /// - Clavier : les liaisons Input System sont des POSITIONS physiques : « &lt;Keyboard&gt;/w » est la touche Z
    ///   sur un clavier AZERTY. ZQSD et WASD fonctionnent donc avec les mêmes liaisons, plus les flèches.
    /// - Manette : sticks, A (interagir), Start (pause), Select (carnet), Y (indice).
    /// - Tactile : <see cref="KiriNoShima.UI.TouchControls"/> écrit dans les champs « Virtual… ».
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameInput : MonoBehaviour
    {
        public static GameInput Instance { get; private set; }

        private InputAction move, look, lookStick, interact, pause, notebook, hint, run, cancel;

        // --- Entrées virtuelles écrites par les commandes tactiles ---
        [HideInInspector] public Vector2 VirtualMove;
        private Vector2 virtualLookDelta;
        private bool virtualInteract, virtualPause, virtualNotebook, virtualHint;

        public InputDeviceKind LastDevice { get; private set; } = InputDeviceKind.KeyboardMouse;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            move = new InputAction("Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            move.AddBinding("<Gamepad>/leftStick");

            look = new InputAction("Look", InputActionType.Value, "<Mouse>/delta");
            lookStick = new InputAction("LookStick", InputActionType.Value, "<Gamepad>/rightStick");

            interact = new InputAction("Interact", InputActionType.Button);
            interact.AddBinding("<Keyboard>/e");
            interact.AddBinding("<Gamepad>/buttonSouth");

            cancel = new InputAction("Cancel", InputActionType.Button);
            cancel.AddBinding("<Mouse>/rightButton");
            cancel.AddBinding("<Gamepad>/buttonEast");

            pause = new InputAction("Pause", InputActionType.Button);
            pause.AddBinding("<Keyboard>/escape");
            pause.AddBinding("<Gamepad>/start");

            notebook = new InputAction("Notebook", InputActionType.Button);
            notebook.AddBinding("<Keyboard>/tab");
            notebook.AddBinding("<Keyboard>/j");
            notebook.AddBinding("<Gamepad>/select");

            hint = new InputAction("Hint", InputActionType.Button);
            hint.AddBinding("<Keyboard>/h");
            hint.AddBinding("<Gamepad>/buttonNorth");

            run = new InputAction("Run", InputActionType.Button);
            run.AddBinding("<Keyboard>/leftShift");
            run.AddBinding("<Gamepad>/leftStickPress");
        }

        private void OnEnable()
        {
            foreach (var a in All()) a?.Enable();
        }

        private void OnDisable()
        {
            foreach (var a in All()) a?.Disable();
        }

        private void OnDestroy()
        {
            foreach (var a in All()) a?.Dispose();
            if (Instance == this) Instance = null;
        }

        private InputAction[] All() => new[] { move, look, lookStick, interact, pause, notebook, hint, run, cancel };

        private void Update()
        {
            // Détection du dernier périphérique utilisé (invites « [E] » / « (A) » / tactile)
            var gp = Gamepad.current;
            if (gp != null && (gp.leftStick.ReadValue().sqrMagnitude > 0.1f || gp.rightStick.ReadValue().sqrMagnitude > 0.1f
                               || gp.buttonSouth.wasPressedThisFrame || gp.startButton.wasPressedThisFrame))
                LastDevice = InputDeviceKind.Gamepad;
            else if ((Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
                     || (Mouse.current != null && Mouse.current.delta.ReadValue().sqrMagnitude > 4f))
                LastDevice = InputDeviceKind.KeyboardMouse;
        }

        private void LateUpdate()
        {
            // Les entrées tactiles « ponctuelles » ne durent qu'une image.
            virtualLookDelta = Vector2.zero;
            virtualInteract = virtualPause = virtualNotebook = virtualHint = false;
        }

        // ---------------- Lecture ----------------

        /// <summary>Déplacement (-1..1 sur chaque axe).</summary>
        public Vector2 Move => Vector2.ClampMagnitude(move.ReadValue<Vector2>() + VirtualMove, 1f);

        /// <summary>Déplacement de la souris, en pixels sur cette image.</summary>
        public Vector2 MouseDelta => look.ReadValue<Vector2>();

        /// <summary>Stick droit de la manette (-1..1), à multiplier par une vitesse angulaire.</summary>
        public Vector2 StickLook => lookStick.ReadValue<Vector2>();

        /// <summary>Glissé tactile, en pixels sur cette image.</summary>
        public Vector2 TouchLookDelta => virtualLookDelta;

        public bool RunHeld => run.IsPressed();
        public bool InteractPressed => interact.WasPressedThisFrame() || virtualInteract;
        public bool CancelPressed => cancel.WasPressedThisFrame();
        public bool PausePressed => pause.WasPressedThisFrame() || virtualPause;
        public bool NotebookPressed => notebook.WasPressedThisFrame() || virtualNotebook;
        public bool HintPressed => hint.WasPressedThisFrame() || virtualHint;
        public bool MouseLeftPressed => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        public bool MouseLeftHeld => Mouse.current != null && Mouse.current.leftButton.isPressed;

        // ---------------- Écriture par le tactile ----------------

        public void AddTouchLook(Vector2 delta) { virtualLookDelta += delta; LastDevice = InputDeviceKind.Touch; }
        public void TouchInteract() { virtualInteract = true; LastDevice = InputDeviceKind.Touch; }
        public void TouchPause() { virtualPause = true; LastDevice = InputDeviceKind.Touch; }
        public void TouchNotebook() { virtualNotebook = true; LastDevice = InputDeviceKind.Touch; }
        public void TouchHint() { virtualHint = true; LastDevice = InputDeviceKind.Touch; }
        public void MarkTouch() => LastDevice = InputDeviceKind.Touch;

        /// <summary>Libellé de la touche d'interaction selon le périphérique.</summary>
        public string InteractGlyph => LastDevice switch
        {
            InputDeviceKind.Gamepad => "(A)",
            InputDeviceKind.Touch => "",
            _ => "[E]"
        };
    }
}
