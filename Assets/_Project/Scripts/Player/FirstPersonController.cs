using KiriNoShima.Core;
using UnityEngine;

namespace KiriNoShima.Player
{
    /// <summary>
    /// Contrôleur à la première personne (CharacterController).
    /// - Marche / course, gravité, regard souris / manette / tactile, léger balancement de tête.
    /// - Limite de l'île : le joueur ne peut pas entrer dans l'eau au-delà d'une faible profondeur
    ///   (<see cref="maxWaterDepth"/>) ; il glisse le long de la limite.
    /// - Les contrôles peuvent être bloqués (examen d'objet, dialogues, cinématique) via <see cref="Block"/>.
    /// Le GameObject du joueur doit être sur le calque « Ignore Raycast » pour que les rayons ne le touchent pas.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [Header("Références")]
        [SerializeField] private Transform cameraPivot;

        [Header("Déplacement")]
        [SerializeField] private float walkSpeed = 3.2f;
        [SerializeField] private float runSpeed = 5.4f;
        [SerializeField] private float acceleration = 12f;
        [SerializeField] private float gravity = -18f;

        [Header("Regard")]
        [Tooltip("Degrés par pixel de souris.")]
        [SerializeField] private float mouseSensitivity = 0.08f;
        [Tooltip("Degrés par seconde au stick plein.")]
        [SerializeField] private float stickSensitivity = 150f;
        [Tooltip("Degrés par pixel de glissé tactile.")]
        [SerializeField] private float touchSensitivity = 0.15f;
        [SerializeField] private float minPitch = -80f, maxPitch = 80f;

        [Header("Balancement de tête")]
        [SerializeField] private float bobAmplitude = 0.035f;
        [SerializeField] private float bobFrequency = 1.8f;

        [Header("Limite de l'île")]
        [Tooltip("Profondeur d'eau maximale où le joueur peut marcher (le sol sous lui est plus bas que -x).")]
        [SerializeField] private float maxWaterDepth = 0.45f;

        private CharacterController controller;
        private Vector3 horizontalVelocity;
        private float verticalVelocity;
        private float yaw, pitch;
        private float bobPhase;
        private Vector3 pivotBaseLocal;
        private int blockers;

        public bool IsBlocked => blockers > 0;
        public float Yaw => yaw;
        public float Pitch => pitch;
        public Transform CameraPivot => cameraPivot;

        /// <summary>Bloque les contrôles (empilable). Chaque Block doit être suivi d'un Unblock.</summary>
        public void Block() => blockers++;
        public void Unblock() => blockers = Mathf.Max(0, blockers - 1);

        /// <summary>Décalage de la caméra (prologue : le joueur est allongé sur le ponton).</summary>
        [System.NonSerialized] public Vector3 CameraOffset;
        /// <summary>Inclinaison latérale de la caméra (degrés).</summary>
        [System.NonSerialized] public float CameraRoll;

        /// <summary>Sous l'eau : le joueur flotte sur place (ni marche, ni gravité, ni collisions), il peut regarder autour de lui.</summary>
        public bool Floating { get; private set; }

        /// <summary>Passe en flottaison à cette position, ou revient à la marche (voir <see cref="Teleport"/>).</summary>
        public void SetFloating(bool on)
        {
            Floating = on;
            controller.enabled = !on;
            horizontalVelocity = Vector3.zero; verticalVelocity = 0f;
        }

        /// <summary>Déplace le joueur sans tenir compte des collisions (cinématiques, flottaison).</summary>
        public void Place(Vector3 position, float newYaw, float newPitch)
        {
            bool c = controller.enabled;
            controller.enabled = false;
            transform.position = position;
            controller.enabled = c;
            yaw = newYaw;
            pitch = Mathf.Clamp(newPitch, minPitch, maxPitch);
            ApplyRotation();
        }

        /// <summary>Oriente la vue sans déplacer le joueur (cinématiques).</summary>
        public void SetView(float newYaw, float newPitch)
        {
            yaw = newYaw;
            pitch = Mathf.Clamp(newPitch, minPitch, maxPitch);
            ApplyRotation();
        }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (cameraPivot == null && Camera.main != null) cameraPivot = Camera.main.transform;
            pivotBaseLocal = cameraPivot.localPosition;
            yaw = transform.eulerAngles.y;
            pitch = cameraPivot.localEulerAngles.x;
            if (pitch > 180f) pitch -= 360f;
        }

        /// <summary>Téléporte le joueur (retour au point sûr, chargement de sauvegarde…).</summary>
        public void Teleport(Vector3 position, float newYaw, float newPitch = 0f)
        {
            controller.enabled = false;
            transform.position = position;
            controller.enabled = true;
            Floating = false;
            yaw = newYaw;
            pitch = Mathf.Clamp(newPitch, minPitch, maxPitch);
            horizontalVelocity = Vector3.zero;
            verticalVelocity = 0f;
            ApplyRotation();
        }

        private void Update()
        {
            var input = GameInput.Instance;
            bool canControl = input != null && !IsBlocked && !GamePause.IsPaused;

            if (canControl) Look(input);
            if (Floating) { horizontalVelocity = Vector3.zero; HeadBob(); return; }
            Move(canControl ? input.Move : Vector2.zero, canControl && input.RunHeld);
            HeadBob();
        }

        private void Look(GameInput input)
        {
            Vector2 delta = Vector2.zero;
            float sens = GameSettings.LookSensitivity;
            if (Cursor.lockState == CursorLockMode.Locked) delta += input.MouseDelta * mouseSensitivity;
            delta += input.StickLook * stickSensitivity * Time.deltaTime;
            delta += input.TouchLookDelta * touchSensitivity;
            delta *= sens;
            if (GameSettings.InvertY) delta.y = -delta.y;

            yaw += delta.x;
            pitch = Mathf.Clamp(pitch - delta.y, minPitch, maxPitch);
            ApplyRotation();
        }

        private void ApplyRotation()
        {
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, CameraRoll);
        }

        private void Move(Vector2 moveInput, bool running)
        {
            float dt = Time.deltaTime;
            Vector3 wish = transform.right * moveInput.x + transform.forward * moveInput.y;
            float speed = running ? runSpeed : walkSpeed;
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, wish * speed, acceleration * speed * dt);

            // Limite de l'île : on retire les composantes qui mèneraient vers l'eau profonde.
            Vector3 step = horizontalVelocity * dt;
            if (step.sqrMagnitude > 1e-8f && !IsWalkable(transform.position + step))
            {
                Vector3 sx = new Vector3(step.x, 0f, 0f), sz = new Vector3(0f, 0f, step.z);
                if (IsWalkable(transform.position + sx)) step = sx;
                else if (IsWalkable(transform.position + sz)) step = sz;
                else step = Vector3.zero;
                horizontalVelocity = step / Mathf.Max(dt, 1e-5f);
            }

            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += gravity * dt;
            controller.Move(step + Vector3.up * verticalVelocity * dt);
        }

        /// <summary>Vrai si le sol (ou un ponton) sous ce point est assez haut par rapport à l'eau (y = 0).</summary>
        private bool IsWalkable(Vector3 p)
        {
            var origin = new Vector3(p.x, p.y + 2.5f, p.z);
            if (!Physics.Raycast(origin, Vector3.down, out var hit, 12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return false;
            return hit.point.y > -maxWaterDepth;
        }

        private void HeadBob()
        {
            float speed = new Vector3(horizontalVelocity.x, 0f, horizontalVelocity.z).magnitude;
            if (!Floating && controller.isGrounded && speed > 0.2f)
                bobPhase += Time.deltaTime * bobFrequency * Mathf.PI * 2f * (speed / walkSpeed);
            else
                bobPhase = Mathf.Lerp(bobPhase, Mathf.Round(bobPhase / Mathf.PI) * Mathf.PI, Time.deltaTime * 4f);
            float amp = Mathf.Clamp01(speed / walkSpeed) * bobAmplitude;
            cameraPivot.localPosition = pivotBaseLocal + CameraOffset + new Vector3(Mathf.Cos(bobPhase * 0.5f) * amp * 0.5f, Mathf.Abs(Mathf.Sin(bobPhase)) * amp, 0f);
        }
    }
}
