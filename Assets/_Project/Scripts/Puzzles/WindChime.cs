using System.Collections;
using KiriNoShima.Interaction;
using KiriNoShima.Player;
using UnityEngine;

namespace KiriNoShima.Puzzles
{
    /// <summary>
    /// Carillon à vent (fūrin) de l'énigme du Vent. Chaque carillon a sa couleur et sa note.
    /// Quand il sonne : il se balance, son verre s'illumine et des pétales tombent juste au-dessus de lui
    /// (l'énigme reste faisable sans le son).
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class WindChime : MonoBehaviour, IInteractable
    {
        [SerializeField] private int index;
        [SerializeField] private float frequency = 660f;
        [SerializeField] private Transform swingPivot;
        [SerializeField] private Renderer glass;
        [SerializeField] private Color color = Color.red;
        [SerializeField] private ParticleSystem petals;
        [SerializeField] private WindPuzzle puzzle;

        private AudioSource source;
        private MaterialPropertyBlock mpb;
        private Coroutine anim;
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        /// <summary>Un carillon vient de sonner (carillon, frappé par le joueur ?).</summary>
        public static event System.Action<WindChime, bool> Rang;

        public int Index => index;
        public Color Color => color;
        public string Prompt => "Frapper le carillon";
        public bool CanInteract => puzzle != null && !puzzle.IsSolved && isActiveAndEnabled;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.minDistance = 2f; source.maxDistance = 35f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.clip = BellClip(frequency);
            mpb = new MaterialPropertyBlock();
            SetGlow(0f);
        }

        public void Interact(PlayerInteractor interactor)
        {
            Ring(strong: true);
            puzzle.OnChimeStruck(this);
        }

        /// <summary>Fait sonner le carillon (par le vent ou par le joueur).</summary>
        public void Ring(bool strong)
        {
            Rang?.Invoke(this, strong);
            source.volume = strong ? 0.9f : 0.7f;
            source.Play();
            if (petals != null) petals.Play();
            if (anim != null) StopCoroutine(anim);
            anim = StartCoroutine(Swing(strong ? 22f : 16f));
        }

        private IEnumerator Swing(float amplitude)
        {
            for (float t = 0; t < 1.6f; t += Time.deltaTime)
            {
                float decay = Mathf.Exp(-t * 2.2f);
                if (swingPivot != null) swingPivot.localRotation = Quaternion.Euler(amplitude * decay * Mathf.Sin(t * 11f), 0, amplitude * 0.5f * decay * Mathf.Cos(t * 9f));
                SetGlow(decay);
                yield return null;
            }
            if (swingPivot != null) swingPivot.localRotation = Quaternion.identity;
            SetGlow(0f);
            anim = null;
        }

        private void SetGlow(float k)
        {
            if (glass == null) return;
            glass.GetPropertyBlock(mpb);
            mpb.SetColor(BaseColor, Color.Lerp(color * 0.8f, Color.white, k * 0.3f));
            mpb.SetColor(EmissionColor, color * (0.15f + k * 3.5f));
            glass.SetPropertyBlock(mpb);
        }

        /// <summary>Son de clochette synthétisé (partiels inharmoniques à décroissance exponentielle).</summary>
        private static AudioClip BellClip(float f)
        {
            const int rate = 44100;
            int n = (int)(rate * 2.2f);
            var data = new float[n];
            float[] ratios = { 1f, 2.76f, 5.4f, 8.93f };
            float[] amps = { 0.6f, 0.25f, 0.12f, 0.06f };
            float[] decays = { 2.2f, 3.5f, 6f, 9f };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate, s = 0f;
                for (int k = 0; k < ratios.Length; k++) s += amps[k] * Mathf.Exp(-t * decays[k]) * Mathf.Sin(2f * Mathf.PI * f * ratios[k] * t);
                float attack = Mathf.Clamp01(t / 0.004f);
                data[i] = s * attack * 0.8f;
            }
            var clip = AudioClip.Create("Furin_" + f, n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
