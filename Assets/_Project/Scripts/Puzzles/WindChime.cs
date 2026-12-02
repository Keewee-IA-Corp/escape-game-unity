using KiriNoShima.Core;
using System.Collections;
using KiriNoShima.Interaction;
using KiriNoShima.Player;
using UnityEngine;

namespace KiriNoShima.Puzzles
{
    /// <summary>
    /// Lumière flottante de l'énigme du Vent (remplace les anciens carillons fūrin ; nom de classe conservé).
    /// Chaque lumière a sa couleur et sa note. Au repos elle flotte doucement et laisse une traînée d'étincelles
    /// vers le ciel ; quand elle chante (vent ou joueur), elle s'embrase, son halo enfle et elle lâche une gerbe
    /// d'étincelles (l'énigme reste faisable sans le son).
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class WindChime : MonoBehaviour, IInteractable
    {
        [SerializeField] private int index;
        [SerializeField] private float frequency = 660f;
        [Tooltip("Partie mobile : cœur, halo et traînée (flotte et pulse).")]
        [SerializeField] private Transform swingPivot;
        [Tooltip("Cœur lumineux (matériau émissif).")]
        [SerializeField] private Renderer glass;
        [SerializeField] private Renderer halo;
        [SerializeField] private ParticleSystem trail;
        [SerializeField] private Color color = Color.red;
        [Tooltip("Gerbe d'étincelles quand la lumière chante.")]
        [SerializeField] private ParticleSystem petals;
        [SerializeField] private WindPuzzle puzzle;

        private AudioSource source;
        private MaterialPropertyBlock mpb, haloMpb;
        private Coroutine anim;
        private float flare, phase;
        private Vector3 pivotHome, haloScale;
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        /// <summary>Une lumière vient de chanter (lumière, touchée par le joueur ?).</summary>
        public static event System.Action<WindChime, bool> Rang;

        public int Index => index;
        public Color Color => color;
        public string Prompt => Loc.T("prompt.strike_chime");
        public bool CanInteract => puzzle != null && !puzzle.IsSolved && isActiveAndEnabled;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.minDistance = 2f; source.maxDistance = 35f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.clip = KiriNoShima.Audio.SynthAudio.Bell(frequency);
            mpb = new MaterialPropertyBlock(); haloMpb = new MaterialPropertyBlock();
            if (swingPivot != null) pivotHome = swingPivot.localPosition;
            if (halo != null) haloScale = halo.transform.localScale;
            phase = index * 2.1f;
            Apply();
        }

        public void Interact(PlayerInteractor interactor)
        {
            Ring(strong: true);
            puzzle.OnChimeStruck(this);
        }

        /// <summary>Fait chanter la lumière (par le vent ou par le joueur).</summary>
        public void Ring(bool strong)
        {
            Rang?.Invoke(this, strong);
            if (strong) Clues.Add("clue.melody");
            source.volume = strong ? 0.9f : 0.7f;
            source.Play();
            if (petals != null) petals.Play();
            if (anim != null) StopCoroutine(anim);
            anim = StartCoroutine(Flare(strong ? 1f : 0.8f));
        }

        private IEnumerator Flare(float strength)
        {
            for (float t = 0; t < 1.6f; t += Time.deltaTime)
            {
                flare = strength * Mathf.Exp(-t * 2.2f) * Mathf.Clamp01(t / 0.06f);
                yield return null;
            }
            flare = 0f;
            anim = null;
        }

        // Flottement, halo tourné vers la caméra, éclat
        private void LateUpdate()
        {
            float t = Time.time + phase;
            if (swingPivot != null)
                swingPivot.localPosition = pivotHome + new Vector3(Mathf.Sin(t * 0.7f) * 0.04f, Mathf.Sin(t * 1.3f) * 0.09f + flare * 0.12f, Mathf.Cos(t * 0.9f) * 0.04f);
            if (halo != null)
            {
                var cam = Camera.main;
                if (cam != null) halo.transform.rotation = Quaternion.LookRotation(halo.transform.position - cam.transform.position, cam.transform.up);
                halo.transform.localScale = haloScale * (1f + 0.06f * Mathf.Sin(t * 3.1f) + flare * 0.7f);
            }
            if (trail != null) { var em = trail.emission; em.rateOverTime = 30f + flare * 70f; }
            Apply();
        }

        private void Apply()
        {
            if (glass != null)
            {
                glass.GetPropertyBlock(mpb);
                mpb.SetColor(BaseColor, Color.Lerp(color, Color.white, 0.55f + flare * 0.3f));
                mpb.SetColor(EmissionColor, color * (1.6f + flare * 5f));
                glass.SetPropertyBlock(mpb);
            }
            if (halo != null)
            {
                halo.GetPropertyBlock(haloMpb);
                var c = color * (0.22f + flare * 0.9f); c.a = 1f;
                haloMpb.SetColor(BaseColor, c);
                halo.SetPropertyBlock(haloMpb);
            }
        }
    }
}
