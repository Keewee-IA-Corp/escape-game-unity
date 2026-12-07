using System.Collections;
using UnityEngine;

namespace KiriNoShima.Narrative
{
    /// <summary>
    /// Esprit de Sora (phase 36) : petite fille translucide aux tons violets, de la taille d'un oiseau, qui flotte
    /// devant le joueur le temps d'une séquence de dialogues puis se dissout en paillettes.
    /// <see cref="Accompany"/> lance la séquence (sous-titres et voix par <see cref="DialogueManager"/>),
    /// fait apparaître l'esprit, attend la fin des répliques puis le fait disparaître.
    /// Le shader KiriNoShima/SoraSpirit lit les globaux _SoraFade, _SoraPulse, _SoraRoot et _SoraScale.
    /// </summary>
    public class SoraSpirit : MonoBehaviour
    {
        public static SoraSpirit Instance { get; private set; }

        [SerializeField] private GameObject body;
        [SerializeField] private ParticleSystem aura;
        [SerializeField] private ParticleSystem burst;
        [SerializeField] private Light glow;
        [Tooltip("Hauteur du personnage (m).")]
        [SerializeField] private float height = 0.3f;
        [Tooltip("Distance devant la caméra (m), décalage à droite, hauteur par rapport au regard.")]
        [SerializeField] private float distance = 0.95f, side = 0.22f, lift = 0.02f;
        [SerializeField] private float appearTime = 1.6f, vanishTime = 1.8f;
        [SerializeField] private float glowIntensity = 0.9f;

        private static readonly int FadeId = Shader.PropertyToID("_SoraFade");
        private static readonly int PulseId = Shader.PropertyToID("_SoraPulse");
        private static readonly int RootId = Shader.PropertyToID("_SoraRoot");
        private static readonly int ScaleId = Shader.PropertyToID("_SoraScale");

        private float fade, pulse, vanishLift;
        private Vector3 velocity;
        private Coroutine routine;

        /// <summary>Vrai tant que l'esprit est présent (apparition, paroles ou disparition).</summary>
        public bool Visible => body != null && body.activeSelf;
        public float Fade => fade;

        private void Awake()
        {
            Instance = this;
            Hide();
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void Hide()
        {
            fade = 0f; ApplyGlobals();
            if (body != null) body.SetActive(false);
            if (aura != null) aura.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (glow != null) glow.enabled = false;
        }

        /// <summary>Joue une séquence de dialogues avec l'esprit présent devant le joueur.</summary>
        public void Accompany(string sequence)
        {
            var dm = DialogueManager.Instance;
            if (dm != null) dm.Play(sequence);
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(Run(dm));
        }

        private IEnumerator Run(DialogueManager dm)
        {
            yield return Appear();
            while (dm != null && dm.IsPlaying) yield return null;
            yield return new WaitForSeconds(0.3f);
            yield return Vanish();
            routine = null;
        }

        /// <summary>Apparition : le corps se matérialise des pieds à la tête dans un nuage de paillettes.</summary>
        public IEnumerator Appear()
        {
            vanishLift = 0f;
            Place(snap: true);
            body.SetActive(true);
            if (glow != null) glow.enabled = true;
            if (aura != null) aura.Play(true);
            if (burst != null) burst.Emit(24);
            for (float t = 0f; t < 1f; t += Time.deltaTime / appearTime) { fade = Mathf.SmoothStep(0f, 1f, t); yield return null; }
            fade = 1f;
        }

        /// <summary>Disparition : l'esprit s'élève un peu, se dissout en partant des pieds et éclate en paillettes.</summary>
        public IEnumerator Vanish()
        {
            if (!Visible) yield break;
            if (aura != null) aura.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            bool burst1 = false;
            for (float t = 0f; t < 1f; t += Time.deltaTime / vanishTime)
            {
                fade = 1f - Mathf.SmoothStep(0f, 1f, t);
                vanishLift = 0.18f * t * t;
                if (!burst1 && t > 0.35f && burst != null) { burst.Emit(45); burst1 = true; }
                if (burst != null && Random.value < 0.6f) burst.Emit(1);
                yield return null;
            }
            Hide();
        }

        private void LateUpdate()
        {
            if (!Visible) return;
            Place(snap: false);
            var dm = DialogueManager.Instance;
            float target = dm != null && dm.Speaking ? 0.55f + 0.45f * Mathf.Sin(Time.time * 7f) : 0f;
            pulse = Mathf.MoveTowards(pulse, Mathf.Max(0f, target), Time.deltaTime * 3f);
            if (glow != null) glow.intensity = glowIntensity * fade * (1f + pulse * 0.6f);
            ApplyGlobals();
        }

        private void ApplyGlobals()
        {
            Shader.SetGlobalFloat(FadeId, fade);
            Shader.SetGlobalFloat(PulseId, pulse);
            Shader.SetGlobalFloat(ScaleId, height);
            Shader.SetGlobalVector(RootId, transform.position);
        }

        // Flotte devant la caméra, légèrement à droite, se balance et se tourne vers le joueur
        private void Place(bool snap)
        {
            var cam = Camera.main;
            if (cam == null) return;
            var c = cam.transform;
            float tm = Time.time;
            var goal = c.position + c.forward * distance + c.right * side + c.up * lift - Vector3.up * height * 0.5f
                       + Vector3.up * (0.035f * Mathf.Sin(tm * 1.7f) + vanishLift) + c.right * (0.02f * Mathf.Sin(tm * 0.9f));
            transform.position = snap ? goal : Vector3.SmoothDamp(transform.position, goal, ref velocity, 0.45f);
            var look = c.position - transform.position; look.y = 0f;
            if (look.sqrMagnitude > 0.0004f)
            {
                var rot = Quaternion.LookRotation(look.normalized) * Quaternion.Euler(0f, 0f, 4f * Mathf.Sin(tm * 1.1f));
                transform.rotation = snap ? rot : Quaternion.Slerp(transform.rotation, rot, Time.deltaTime * 4f);
            }
        }
    }
}
