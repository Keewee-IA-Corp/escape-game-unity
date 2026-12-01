using KiriNoShima.Core;
using UnityEngine;

namespace KiriNoShima.Audio
{
    /// <summary>
    /// Bruits de pas du joueur : un pas tous les <see cref="stride"/> mètres parcourus au sol.
    /// La surface est déduite de ce qui est sous les pieds : terrain = herbe ; sinon le nom du matériau
    /// (bois → ponton / engawa, tatami → intérieur, pierre / roche → marches et dalles).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class Footsteps : MonoBehaviour
    {
        [SerializeField] private float stride = 1.7f;
        [SerializeField] private float volume = 0.45f;
        [Tooltip("Intérieur de la maison (tatamis) : le sol y est le même collider que l'engawa.")]
        [SerializeField] private Bounds tatamiZone = new Bounds(new Vector3(0f, 4.6f, 6f), new Vector3(8.4f, 2f, 6.4f));

        private CharacterController controller;
        private Vector3 last;
        private float travelled;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            last = transform.position;
        }

        private void Update()
        {
            var p = transform.position;
            var d = p - last; d.y = 0f;
            last = p;
            if (!controller.isGrounded || d.magnitude > 2f) { travelled = Mathf.Min(travelled, stride * 0.6f); return; }   // téléportation, saut
            travelled += d.magnitude;
            if (travelled < stride) return;
            travelled = 0f;
            var lib = AudioManager.Instance != null ? AudioManager.Instance.Library : null;
            if (lib == null) return;
            var clip = AudioLibrary.Pick(Surface(lib));
            AudioManager.PlayAt(clip, p + Vector3.down * 0.9f, volume, 0.08f, 12f);
        }

        private AudioClip[] Surface(AudioLibrary lib)
        {
            if (!Physics.Raycast(transform.position + Vector3.up * 0.2f, Vector3.down, out var hit, 2.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return lib.stepGrass;
            if (hit.collider is TerrainCollider) return lib.stepGrass;
            if (tatamiZone.Contains(hit.point + Vector3.up * 0.1f)) return lib.stepTatami;
            var r = hit.collider.GetComponent<Renderer>();
            string n = ((r != null && r.sharedMaterial != null ? r.sharedMaterial.name : "") + " " + hit.collider.name).ToLowerInvariant();
            if (n.Contains("tatami")) return lib.stepTatami;
            if (n.Contains("wood") || n.Contains("dock") || n.Contains("plank") || n.Contains("engawa") || n.Contains("floor") || n.Contains("walkway") || n.Contains("bridge"))
                return lib.stepWood;
            if (n.Contains("stone") || n.Contains("rock") || n.Contains("step") || n.Contains("stair") || n.Contains("path")) return lib.stepStone;
            return lib.stepGrass;
        }
    }
}
