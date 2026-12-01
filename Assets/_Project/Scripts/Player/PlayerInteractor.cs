using KiriNoShima.Core;
using KiriNoShima.Interaction;
using UnityEngine;

namespace KiriNoShima.Player
{
    /// <summary>
    /// Vise depuis le centre de l'écran et déclenche l'interaction de l'objet visé.
    /// À placer sur la caméra du joueur. Le HUD lit <see cref="Current"/> pour le réticule et l'invite.
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private float range = 3.5f;
        [SerializeField] private FirstPersonController player;

        /// <summary>Objet actuellement visé (null si aucun).</summary>
        public IInteractable Current { get; private set; }

        /// <summary>Texte d'invite complet (« [E] Examiner »), ou null.</summary>
        public string PromptText
        {
            get
            {
                if (Current == null) return null;
                string glyph = GameInput.Instance != null ? GameInput.Instance.InteractGlyph : "[E]";
                return string.IsNullOrEmpty(glyph) ? Current.Prompt : glyph + " " + Current.Prompt;
            }
        }

        private void Awake()
        {
            if (player == null) player = GetComponentInParent<FirstPersonController>();
        }

        private void Update()
        {
            bool blocked = GamePause.IsPaused || InspectionController.IsInspecting || (player != null && player.IsBlocked);
            Current = blocked ? null : FindTarget();

            var input = GameInput.Instance;
            if (Current != null && input != null && input.InteractPressed)
                Current.Interact(this);
        }

        private IInteractable FindTarget()
        {
            var ray = new Ray(transform.position, transform.forward);
            if (!Physics.Raycast(ray, out var hit, range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
                return null;
            var target = hit.collider.GetComponentInParent<IInteractable>();
            return target != null && target.CanInteract ? target : null;
        }
    }
}
