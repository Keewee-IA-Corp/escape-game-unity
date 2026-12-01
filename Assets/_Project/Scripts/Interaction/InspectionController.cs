using KiriNoShima.Core;
using KiriNoShima.Player;
using UnityEngine;

namespace KiriNoShima.Interaction
{
    /// <summary>
    /// Vue rapprochée d'un <see cref="InspectableObject"/> : l'objet est amené devant la caméra,
    /// le joueur le fait pivoter (souris, stick droit, glissé tactile), puis le repose
    /// ([E] / (A) / clic droit / (B)). L'objet retrouve ensuite exactement sa place.
    /// À placer sur la caméra du joueur, à côté de <see cref="PlayerInteractor"/>.
    /// </summary>
    public class InspectionController : MonoBehaviour
    {
        public static bool IsInspecting { get; private set; }

        [SerializeField] private FirstPersonController player;
        [SerializeField] private float viewDistance = 0.6f;
        [SerializeField] private float transitionTime = 0.25f;
        [SerializeField] private float mouseRotateSpeed = 0.35f;
        [SerializeField] private float stickRotateSpeed = 160f;
        [SerializeField] private float touchRotateSpeed = 0.4f;

        private InspectableObject current;
        private Transform originalParent;
        private Vector3 originalLocalPos, originalLocalScale;
        private Quaternion originalLocalRot;
        private Collider[] disabledColliders;
        private Vector3 startPos, targetLocalScale, reparentedScale;
        private Quaternion startRot, returnFromRot;
        private float t;
        private bool returning;
        private int startFrame;

        private void Awake()
        {
            if (player == null) player = GetComponentInParent<FirstPersonController>();
        }

        public void Begin(InspectableObject obj)
        {
            if (IsInspecting || obj == null) return;
            current = obj;
            IsInspecting = true;
            returning = false;
            startFrame = Time.frameCount;
            var tr = obj.transform;

            originalParent = tr.parent;
            originalLocalPos = tr.localPosition;
            originalLocalRot = tr.localRotation;
            originalLocalScale = tr.localScale;

            // Taille visée : on mesure l'objet dans son état actuel.
            float size = MaxExtent(obj.gameObject) * 2f;
            float factor = size > 1e-4f ? obj.ViewSize / size : 1f;

            disabledColliders = obj.GetComponentsInChildren<Collider>();
            foreach (var c in disabledColliders) c.enabled = false;

            startPos = tr.position;
            startRot = tr.rotation;
            tr.SetParent(transform, true);
            reparentedScale = tr.localScale;
            targetLocalScale = reparentedScale * factor;
            t = 0f;

            if (player != null) player.Block();
            Clues.Add(Clues.ForInspectable(obj.TitleKey));
            EventBus.Publish(new InspectionEvent(true, obj.Title, obj.Description));
        }

        private void Update()
        {
            if (current == null) return;
            var tr = current.transform;
            var input = GameInput.Instance;

            if (!returning)
            {
                // Arrivée devant la caméra
                t = Mathf.Min(1f, t + Time.unscaledDeltaTime / transitionTime);
                float k = Mathf.SmoothStep(0f, 1f, t);
                Vector3 targetPos = transform.position + transform.forward * viewDistance;
                Quaternion targetRot = transform.rotation * current.ViewRotation;

                // On peut reposer l'objet à tout moment, même pendant son arrivée.
                bool exit = input != null && !GamePause.IsPaused && Time.frameCount != startFrame
                            && (input.InteractPressed || input.CancelPressed);
                if (exit) StartReturn();
                else if (t < 1f)
                {
                    tr.position = Vector3.Lerp(startPos, targetPos, k);
                    tr.rotation = Quaternion.Slerp(startRot, targetRot, k);
                    tr.localScale = Vector3.Lerp(reparentedScale, targetLocalScale, k);
                }
                else if (input != null && !GamePause.IsPaused)
                {
                    tr.localScale = targetLocalScale;
                    // Rotation libre autour des axes de la caméra
                    Vector2 d = Vector2.zero;
                    if (Cursor.lockState == CursorLockMode.Locked) d += input.MouseDelta * mouseRotateSpeed;
                    d += input.StickLook * stickRotateSpeed * Time.unscaledDeltaTime;
                    d += input.TouchLookDelta * touchRotateSpeed;
                    Vector3 pivot = tr.position;
                    tr.RotateAround(pivot, transform.up, -d.x);
                    tr.RotateAround(pivot, transform.right, d.y);
                }
            }
            else
            {
                // Retour à la place d'origine
                t = Mathf.Max(0f, t - Time.unscaledDeltaTime / transitionTime);
                float k = Mathf.SmoothStep(0f, 1f, t);
                Vector3 viewPos = transform.position + transform.forward * viewDistance;
                tr.position = Vector3.Lerp(startPos, viewPos, k);
                tr.rotation = Quaternion.Slerp(startRot, returnFromRot, k);
                tr.localScale = Vector3.Lerp(reparentedScale, targetLocalScale, k);
                if (t <= 0f) Finish();
            }
        }

        private void StartReturn()
        {
            returning = true;
            returnFromRot = current.transform.rotation;
            // t garde sa valeur : le retour repart de la position actuelle.
        }

        private void Finish()
        {
            var tr = current.transform;
            tr.SetParent(originalParent, false);
            tr.localPosition = originalLocalPos;
            tr.localRotation = originalLocalRot;
            tr.localScale = originalLocalScale;
            foreach (var c in disabledColliders) if (c != null) c.enabled = true;

            var done = current;
            current = null;
            IsInspecting = false;
            if (player != null) player.Unblock();
            EventBus.Publish(new InspectionEvent(false));
            done.NotifyInspected();
        }

        /// <summary>Interrompt l'examen immédiatement (changement de scène, cinématique…).</summary>
        public void ForceEnd()
        {
            if (current != null) Finish();
        }

        private static float MaxExtent(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return 0.25f;
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return Mathf.Max(b.extents.x, b.extents.y, b.extents.z);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => IsInspecting = false;
    }
}
