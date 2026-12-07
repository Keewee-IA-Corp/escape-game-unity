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
        [Header("Parole (phase 37)")]
        [Tooltip("Visage portant les formes Expression.Fsup (bouche ouverte) et Expression.Fhide (yeux fermés).")]
        [SerializeField] private SkinnedMeshRenderer face;
        [SerializeField] private float mouthMax = 75f;
        [Tooltip("Amplitude des gestes des bras pendant qu'elle parle (degrés).")]
        [SerializeField] private float armSwing = 12f;

        private static readonly int FadeId = Shader.PropertyToID("_SoraFade");
        private static readonly int PulseId = Shader.PropertyToID("_SoraPulse");
        private static readonly int RootId = Shader.PropertyToID("_SoraRoot");
        private static readonly int ScaleId = Shader.PropertyToID("_SoraScale");

        private float fade, pulse, vanishLift, talk, nextBlink = 2f, blinkT = -1f;
        private int mouthShape = -1, blinkShape = -1;
        private Transform lUpper, rUpper, lLower, rLower, head, chest;
        private Vector3 velocity;
        private Coroutine routine;

        /// <summary>Vrai tant que l'esprit est présent (apparition, paroles ou disparition).</summary>
        public bool Visible => body != null && body.activeSelf;
        public float Fade => fade;

        private void Awake()
        {
            Instance = this;
            var anim = body != null ? body.GetComponentInChildren<Animator>(true) : null;
            if (anim != null && anim.isHuman)
            {
                lUpper = anim.GetBoneTransform(HumanBodyBones.LeftUpperArm); rUpper = anim.GetBoneTransform(HumanBodyBones.RightUpperArm);
                lLower = anim.GetBoneTransform(HumanBodyBones.LeftLowerArm); rLower = anim.GetBoneTransform(HumanBodyBones.RightLowerArm);
                head = anim.GetBoneTransform(HumanBodyBones.Head); chest = anim.GetBoneTransform(HumanBodyBones.Chest);
            }
            if (face != null && face.sharedMesh != null)
            {
                mouthShape = face.sharedMesh.GetBlendShapeIndex("Expression.Fsup");
                blinkShape = face.sharedMesh.GetBlendShapeIndex("Expression.Fhide");
            }
            if (glow != null) glowRange = glow.range;
            foreach (var ps in new[] { aura, burst }) if (ps != null) { var m = ps.main; m.scalingMode = ParticleSystemScalingMode.Hierarchy; }
            Hide();
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void Hide()
        {
            fade = 0f; state = State.Hidden; ApplyGlobals();
            if (body != null) body.SetActive(false);
            if (aura != null) aura.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (glow != null) glow.enabled = false;
        }

        /// <summary>Joue une séquence de dialogues ; l'esprit apparaît de lui-même avec la première réplique de Sora.</summary>
        public void Accompany(string sequence)
        {
            if (DialogueManager.Instance != null) DialogueManager.Instance.Play(sequence);
        }

        // Phase 38 : l'esprit suit les répliques de Sora. Il apparaît dès qu'une réplique dlg.* de Sora s'affiche,
        // reste tant qu'il en reste dans la file, puis se dissout.
        private enum State { Hidden, Appearing, Shown, Vanishing }
        private State state;
        private float quietTime;

        private void Update()
        {
            var dm = DialogueManager.Instance;
            if (dm == null) return;
            if (dm.SoraLineShown)
            {
                quietTime = 0f;
                if (state == State.Hidden || state == State.Vanishing) StartRoutine(Appear());
            }
            else if (state == State.Shown && !dm.SoraLinePending)
            {
                quietTime += Time.deltaTime;
                if (quietTime > 0.3f) StartRoutine(Vanish());
            }
        }

        private void StartRoutine(IEnumerator r)
        {
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(r);
        }

        /// <summary>Scène finale : l'esprit reste posé au bord du ponton (taille multipliée par <paramref name="scale"/>).</summary>
        public void Anchor(Vector3 feet, float scale)
        {
            // L'esprit qui accompagnait le joueur disparaît d'un coup ; il réapparaîtra sur le ponton
            if (routine != null) { StopCoroutine(routine); routine = null; }
            Hide();
            anchored = true; anchorPos = feet; anchorScale = Mathf.Max(0.1f, scale);
            transform.localScale = Vector3.one * anchorScale;
            if (glow != null) glow.range = glowRange * anchorScale;
        }

        public void Unanchor()
        {
            anchored = false; anchorScale = 1f;
            transform.localScale = Vector3.one;
            if (glow != null) glow.range = glowRange;
        }

        public bool Anchored => anchored;
        private bool anchored;
        private Vector3 anchorPos;
        private float anchorScale = 1f, glowRange = 1f;

        /// <summary>Apparition : le corps se matérialise des pieds à la tête dans un nuage de paillettes.</summary>
        public IEnumerator Appear()
        {
            bool fresh = !Visible;
            state = State.Appearing;
            vanishLift = 0f;
            if (fresh) Place(snap: true);
            body.SetActive(true);
            if (glow != null) glow.enabled = true;
            if (aura != null) aura.Play(true);
            if (burst != null && fresh) burst.Emit(24);
            // Reprend là où en était le fondu (réplique arrivée pendant une disparition)
            float t0 = fade;
            for (float t = t0; t < 1f; t += Time.deltaTime / appearTime) { fade = Mathf.Max(fade, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
            fade = 1f;
            state = State.Shown;
            routine = null;
        }

        /// <summary>Disparition : l'esprit s'élève un peu, se dissout en partant des pieds et éclate en paillettes.</summary>
        public IEnumerator Vanish()
        {
            if (!Visible) yield break;
            state = State.Vanishing;
            if (aura != null) aura.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            float f0 = fade;
            bool burst1 = false;
            for (float t = 0f; t < 1f; t += Time.deltaTime / vanishTime)
            {
                fade = f0 * (1f - Mathf.SmoothStep(0f, 1f, t));
                vanishLift = 0.18f * t * t;
                if (!burst1 && t > 0.35f && burst != null) { burst.Emit(45); burst1 = true; }
                if (burst != null && Random.value < 0.6f) burst.Emit(1);
                yield return null;
            }
            Hide();
            routine = null;
        }

        private void LateUpdate()
        {
            if (!Visible) return;
            Place(snap: false);
            var dm = DialogueManager.Instance;
            float target = dm != null && dm.Speaking ? 0.55f + 0.45f * Mathf.Sin(Time.time * 7f) : 0f;
            pulse = Mathf.MoveTowards(pulse, Mathf.Max(0f, target), Time.deltaTime * 3f);
            if (glow != null) glow.intensity = glowIntensity * fade * (1f + pulse * 0.6f);
            talk = Mathf.MoveTowards(talk, dm != null && dm.Speaking ? 1f : 0f, Time.deltaTime * 3f);
            Animate();
            ApplyGlobals();
        }

        /// <summary>Test et réglage : force la parole sans voix.</summary>
        public bool ForceTalk { get; set; }

        // Après l'Animator (pose fixe StandA) : bouche, clignements, gestes des bras et de la tête
        private void Animate()
        {
            float t = Time.time;
            float g = Mathf.Max(talk, ForceTalk ? 1f : 0f);
            if (face != null)
            {
                // Syllabes : bruit rapide, bouche jamais grande ouverte longtemps
                float syl = Mathf.Clamp01(Mathf.PerlinNoise(t * 7.5f, 0.37f) * 1.7f - 0.45f) * (0.65f + 0.35f * Mathf.Abs(Mathf.Sin(t * 11f)));
                if (mouthShape >= 0) face.SetBlendShapeWeight(mouthShape, mouthMax * g * syl);
                if (blinkShape >= 0)
                {
                    if (blinkT < 0f && t > nextBlink) { blinkT = 0f; nextBlink = t + Random.Range(2.2f, 5f); }
                    float w = 0f;
                    if (blinkT >= 0f) { blinkT += Time.deltaTime / 0.16f; w = 1f - Mathf.Abs(blinkT * 2f - 1f); if (blinkT >= 1f) blinkT = -1f; }
                    face.SetBlendShapeWeight(blinkShape, 100f * Mathf.Clamp01(w));
                }
            }
            if (g <= 0.001f || lUpper == null) return;
            var fwd = transform.forward; var right = transform.right; var up = transform.up;
            // Bras : légers gestes d'explication, l'un après l'autre ; avant-bras qui se plient un peu
            float a1 = g * armSwing * (0.55f + 0.45f * Mathf.Sin(t * 1.6f));
            float a2 = g * armSwing * (0.55f + 0.45f * Mathf.Sin(t * 1.25f + 2.1f));
            lUpper.rotation = Quaternion.AngleAxis(-a1 * 0.6f, fwd) * Quaternion.AngleAxis(-a1, right) * lUpper.rotation;
            rUpper.rotation = Quaternion.AngleAxis(a2 * 0.6f, fwd) * Quaternion.AngleAxis(-a2, right) * rUpper.rotation;
            if (lLower != null) lLower.rotation = Quaternion.AngleAxis(-a1 * 1.3f, right) * lLower.rotation;
            if (rLower != null) rLower.rotation = Quaternion.AngleAxis(-a2 * 1.3f, right) * rLower.rotation;
            // Tête : petits hochements et inclinaisons
            if (head != null) head.rotation = Quaternion.AngleAxis(g * 4f * Mathf.Sin(t * 2.3f), right) * Quaternion.AngleAxis(g * 5f * Mathf.Sin(t * 0.9f), fwd) * head.rotation;
            if (chest != null) chest.rotation = Quaternion.AngleAxis(g * 3f * Mathf.Sin(t * 0.8f + 1f), up) * chest.rotation;
        }

        private void ApplyGlobals()
        {
            Shader.SetGlobalFloat(FadeId, fade);
            Shader.SetGlobalFloat(PulseId, pulse);
            Shader.SetGlobalFloat(ScaleId, height * anchorScale);
            Shader.SetGlobalVector(RootId, transform.position);
        }

        // Flotte devant la caméra, légèrement à droite, se balance et se tourne vers le joueur
        private void Place(bool snap)
        {
            var cam = Camera.main;
            if (cam == null) return;
            var c = cam.transform;
            float tm = Time.time;
            if (anchored)
            {
                // Posée au bord du ponton : flotte un peu au-dessus des planches et se tourne vers la barque
                transform.position = anchorPos + Vector3.up * (anchorScale * (0.04f + 0.03f * Mathf.Sin(tm * 1.7f)) + vanishLift * anchorScale);
                var dir = c.position - transform.position; dir.y = 0f;
                if (dir.sqrMagnitude > 0.0004f)
                {
                    var r = Quaternion.LookRotation(dir.normalized) * Quaternion.Euler(0f, 0f, 3f * Mathf.Sin(tm * 1.1f));
                    transform.rotation = snap ? r : Quaternion.Slerp(transform.rotation, r, Time.deltaTime * 3f);
                }
                return;
            }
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
