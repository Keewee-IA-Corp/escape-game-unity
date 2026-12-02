using KiriNoShima.Core;
using UnityEngine;

namespace KiriNoShima.World
{
    /// <summary>
    /// Orbe témoin au-dessus de la porte de la maison : un par rune, dans l'ordre des sceaux
    /// (Terre, Eau, Vent, Feu). Éteint (verre sombre) tant que sa rune dort, il brille de la couleur
    /// de l'élément quand elle est active : d'un coup d'œil, le joueur voit quelles runes sont éveillées.
    /// Suit les runes allumées, éteintes par l'ours, ou rallumées.
    /// </summary>
    public class RuneOrb : MonoBehaviour
    {
        [SerializeField] private Element element;
        [SerializeField] private Renderer core;
        [SerializeField] private Renderer halo;
        [SerializeField] private float fadeSeconds = 1.2f;

        private MaterialPropertyBlock mpb, haloMpb;
        private float level, target;
        private Vector3 haloScale;
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        public Element Element => element;
        /// <summary>Éclat actuel (0 éteint, 1 allumé).</summary>
        public float Level => level;

        private void Awake()
        {
            mpb = new MaterialPropertyBlock(); haloMpb = new MaterialPropertyBlock();
            if (halo != null) haloScale = halo.transform.localScale;
        }

        private void OnEnable()
        {
            EventBus.Subscribe<RuneSolvedEvent>(OnSolved);
            EventBus.Subscribe<RuneResetEvent>(OnReset);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<RuneSolvedEvent>(OnSolved);
            EventBus.Unsubscribe<RuneResetEvent>(OnReset);
        }

        private void Start()
        {
            target = level = GameManager.Instance != null && GameManager.Instance.IsSolved(element) ? 1f : 0f;
            Apply(Time.time);
        }

        // La rune s'allume : l'orbe s'éclaire un peu après (le faisceau de la pierre part vers la porte)
        private void OnSolved(RuneSolvedEvent e) { if (e.Element == element) target = 1f; }
        private void OnReset(RuneResetEvent e) { if (e.Element == element) target = 0f; }

        private void LateUpdate()
        {
            level = Mathf.MoveTowards(level, target, Time.deltaTime / fadeSeconds);
            if (halo != null)
            {
                halo.enabled = level > 0.01f;
                var cam = Camera.main;
                if (cam != null) halo.transform.rotation = Quaternion.LookRotation(halo.transform.position - cam.transform.position, cam.transform.up);
            }
            Apply(Time.time);
        }

        private void Apply(float time)
        {
            var c = ElementInfo.Color(element);
            float pulse = 1f + 0.12f * Mathf.Sin(time * 2.2f + (int)element);
            if (core != null)
            {
                core.GetPropertyBlock(mpb);
                // Éteint : verre teinté sombre, à peine coloré (on devine quelle rune il attend)
                mpb.SetColor(BaseColor, Color.Lerp(c * 0.22f + new Color(0.05f, 0.05f, 0.06f), Color.Lerp(c, Color.white, 0.45f), level));
                mpb.SetColor(EmissionColor, c * Mathf.Lerp(0.03f, 1.8f * pulse, level));
                core.SetPropertyBlock(mpb);
            }
            if (halo != null && level > 0.01f)
            {
                halo.GetPropertyBlock(haloMpb);
                var h = c * (0.6f * level * pulse); h.a = 1f;
                haloMpb.SetColor(BaseColor, h);
                halo.SetPropertyBlock(haloMpb);
                halo.transform.localScale = haloScale * (0.6f + 0.4f * level);
            }
        }
    }
}
