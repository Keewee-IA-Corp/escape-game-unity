using System.Collections;
using KiriNoShima.Core;
using KiriNoShima.Interaction;
using KiriNoShima.Player;
using TMPro;
using UnityEngine;

namespace KiriNoShima.World
{
    /// <summary>
    /// Pierre runique d'un élément. Quand son énigme est résolue (<see cref="RuneSolvedEvent"/>) :
    /// 1. le kanji s'illumine à la couleur de l'élément ;
    /// 2. une comète enflammée (traînée de flammes et d'étincelles, comme les lumières des carillons) part de la pierre
    ///    et file en arc jusqu'au sceau correspondant de la porte ;
    /// 3. à l'arrivée, <see cref="SealBrokenEvent"/> est publié (le sceau se brise).
    /// Examinable par le joueur (message selon l'état).
    /// </summary>
    public class RuneStone : MonoBehaviour, IInteractable
    {
        [SerializeField] private Element element;
        [SerializeField] private TextMeshPro kanji;
        [SerializeField] private Light glowLight;
        [Header("Comète vers la porte")]
        [SerializeField] private Transform comet;
        [SerializeField] private TrailRenderer cometTrail;
        [SerializeField] private ParticleSystem cometFlames;
        [SerializeField] private ParticleSystem cometCore;
        [SerializeField] private Light cometLight;
        [SerializeField] private Transform beamTarget;
        [Tooltip("Durée du vol de la comète (s).")]
        [SerializeField] private float cometSeconds = 2.4f;
        [SerializeField] private float glowIntensity = 4f;
        [Header("Lanterne runique (facultatif)")]
        [Tooltip("Point de départ de la comète (flamme de la lanterne). Vide : le kanji.")]
        [SerializeField] private Transform cometOrigin;
        [Tooltip("Vitres du foyer : émission à la couleur de l'élément.")]
        [SerializeField] private Renderer[] fireGlass;
        [Tooltip("Cœur de la flamme (maillage émissif) : grandit et vacille.")]
        [SerializeField] private Renderer flameCore;
        [SerializeField] private ParticleSystem flame;
        [Tooltip("Pierre de la lanterne : légère luminescence à la couleur de l'élément une fois éveillée.")]
        [SerializeField] private Renderer[] glowStone;
        [SerializeField] private float stoneGlow = 0.35f;

        private static readonly Color Dormant = new Color(0.1f, 0.1f, 0.09f);
        private Material kanjiMat;
        private float glowLevel;
        private MaterialPropertyBlock mpb;
        private Vector3 coreScale = Vector3.one;
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        private Coroutine routine;
        private bool awake;

        public Element Element => element;
        public string Prompt => CanRekindle ? Loc.T("prompt.rekindle") : Loc.T("prompt.examine");
        /// <summary>Rune éteinte par l'ours dont l'énigme est résolue : le joueur peut la rallumer.</summary>
        private bool CanRekindle => !awake && GameManager.Instance != null && GameManager.Instance.HasCode(element);
        public bool CanInteract => isActiveAndEnabled;

        private void Awake()
        {
            if (kanji != null)
            {
                kanji.text = ElementInfo.Kanji(element);
                kanjiMat = kanji.fontMaterial;   // instance propre à cette rune
            }
            mpb = new MaterialPropertyBlock();
            if (flameCore != null) coreScale = flameCore.transform.localScale;
            if (flame != null)
            {
                var c = ElementInfo.Color(element);
                var m = flame.main;
                m.startColor = new ParticleSystem.MinMaxGradient(Saturated(c) * 1.4f, Color.Lerp(c, Color.white, 0.45f) * 1.3f);
                flame.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            HideComet();
            SetGlow(0f);
        }

        /// <summary>Vrai pendant le vol de la comète (sondes).</summary>
        public bool CometFlying { get; private set; }
        /// <summary>Position actuelle de la comète (sondes).</summary>
        public Vector3 CometPosition => comet != null ? comet.position : Vector3.zero;

        private void HideComet()
        {
            CometFlying = false;
            if (comet != null) comet.gameObject.SetActive(false);
        }

        private void Start()
        {
            // Partie chargée : rune déjà éveillée, sans animation
            if (GameManager.Instance != null && GameManager.Instance.IsSolved(element)) { awake = true; SetGlow(1f); }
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

        public void Interact(PlayerInteractor interactor)
        {
            if (CanRekindle) { GameManager.Instance.RekindleRune(element); return; }
            string msg = awake
                ? Loc.F("msg.rune.awake", ElementInfo.Kanji(element), Loc.T("element.of." + element))
                : "msg.rune.dormant";
            EventBus.Publish(new ShowMessageEvent(msg));
        }

        private void OnSolved(RuneSolvedEvent e)
        {
            if (e.Element != element) return;
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(Awaken(e.Rekindled));
        }

        private void OnReset(RuneResetEvent e)
        {
            if (e.Element != element) return;
            if (routine != null) StopCoroutine(routine);
            awake = false;
            HideComet();
            if (e.ByBear) routine = StartCoroutine(FadeOut());
            else SetGlow(0f);
        }

        // Éteinte par l'ours : la lueur vacille puis s'éteint
        private IEnumerator FadeOut()
        {
            for (float t = 0; t < 1f; t += Time.deltaTime / 1.6f)
            {
                SetGlow((1f - t) * (0.75f + 0.25f * Mathf.Sin(t * 40f)));
                yield return null;
            }
            SetGlow(0f);
            routine = null;
        }

        private IEnumerator Awaken(bool rekindled)
        {
            awake = true;
            EventBus.Publish(new ShowMessageEvent(Loc.F(rekindled ? "msg.rune.rekindled" : "msg.rune.awakening", Loc.T("element.of." + element)), 3f));

            // 1. Le kanji s'illumine
            for (float t = 0; t < 1f; t += Time.deltaTime / 1.4f) { SetGlow(Mathf.SmoothStep(0, 1, t)); yield return null; }
            SetGlow(1f);

            // 2. La comète file vers la porte, en arc au-dessus de l'île
            if (comet != null && beamTarget != null)
            {
                Vector3 a = cometOrigin != null ? cometOrigin.position
                          : kanji != null ? kanji.transform.position : transform.position + Vector3.up * 1.4f;
                Vector3 b = beamTarget.position;
                float d = Vector3.Distance(a, b);
                float arc = Mathf.Min(6f, d * 0.25f);
                var side = Vector3.Cross(Vector3.up, (b - a).normalized);
                var c = ElementInfo.Color(element);
                comet.position = a;
                comet.gameObject.SetActive(true);
                CometFlying = true;
                if (cometTrail != null)
                {
                    cometTrail.Clear();
                    var sc = Saturated(c);
                    cometTrail.startColor = new Color(Mathf.Lerp(sc.r, 1f, 0.35f), Mathf.Lerp(sc.g, 1f, 0.35f), Mathf.Lerp(sc.b, 1f, 0.35f), 1f);
                    cometTrail.endColor = new Color(sc.r, sc.g, sc.b, 0f);
                    cometTrail.emitting = true;
                }
                if (cometFlames != null)
                {
                    var m = cometFlames.main;
                    // flammes saturées (couleur de l'élément), quelques-unes plus claires
                    m.startColor = new ParticleSystem.MinMaxGradient(Saturated(c) * 1.5f, Color.Lerp(c, Color.white, 0.3f) * 1.2f);
                    cometFlames.Clear(); cometFlames.Play();
                }
                if (cometCore != null)
                {
                    var m = cometCore.main; m.startColor = Color.Lerp(c, Color.white, 0.5f);
                    cometCore.Clear(); cometCore.Play();
                }
                if (cometLight != null) { cometLight.color = c; cometLight.enabled = true; }

                // départ en douceur, accélère, se pose sur le sceau ; légère spirale autour de la trajectoire
                for (float t = 0; t < 1f; t += Time.deltaTime / cometSeconds)
                {
                    float f = t * t * (3f - 2f * t);
                    float lift = Mathf.Sin(f * Mathf.PI);
                    float sw = t * Mathf.PI * 7f;
                    comet.position = Vector3.Lerp(a, b, f) + Vector3.up * lift * arc
                                   + (side * Mathf.Sin(sw) + Vector3.up * Mathf.Cos(sw)) * 0.22f * lift;
                    if (cometLight != null) cometLight.intensity = 2.6f + 0.8f * Mathf.Sin(Time.time * 31f) * Mathf.Sin(Time.time * 13f);
                    yield return null;
                }
                comet.position = b;
                CometFlying = false;
                if (cometTrail != null) cometTrail.emitting = false;
                if (cometFlames != null) cometFlames.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                if (cometCore != null) cometCore.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }

            // 3. Le sceau se brise ; le fragment de code s'inscrit dans le carnet
            EventBus.Publish(new SealBrokenEvent(element));
            int digit = GameManager.Instance != null ? GameManager.Instance.Digit(element) : 0;
            if (!rekindled) EventBus.Publish(new ShowMessageEvent(Loc.F("msg.fragment", ElementInfo.Kanji(element), digit), 5f));

            // La comète s'éteint : la lumière baisse, la traînée et les flammes finissent de se dissiper
            if (comet != null && comet.gameObject.activeSelf)
            {
                float l0 = cometLight != null ? cometLight.intensity : 0f;
                for (float t = 0; t < 1f; t += Time.deltaTime / 1.6f)
                {
                    if (cometLight != null) cometLight.intensity = l0 * (1f - t);
                    yield return null;
                }
                HideComet();
            }
            routine = null;
        }

        /// <summary>
        /// Feu d'artifice de la fin : la comète de la lanterne part de la flamme et file en arc jusqu'à <paramref name="target"/>
        /// en <paramref name="seconds"/> secondes (couleur de la rune), puis s'éteint. Rejouable toutes les deux secondes.
        /// </summary>
        public void Firework(Vector3 target, float seconds)
        {
            if (comet == null || !isActiveAndEnabled) return;
            if (routine != null) { StopCoroutine(routine); routine = null; }
            routine = StartCoroutine(FireworkRoutine(target, seconds));
        }

        private IEnumerator FireworkRoutine(Vector3 b, float seconds)
        {
            Vector3 a = cometOrigin != null ? cometOrigin.position
                      : kanji != null ? kanji.transform.position : transform.position + Vector3.up * 1.4f;
            var c = ElementInfo.Color(element);
            var sc = Saturated(c);
            var side = Vector3.Cross(Vector3.up, (b - a).normalized);
            float arc = Mathf.Min(7f, Vector3.Distance(a, b) * 0.3f);
            comet.position = a;
            comet.gameObject.SetActive(true);
            CometFlying = true;
            if (cometTrail != null)
            {
                cometTrail.Clear();
                cometTrail.startColor = new Color(Mathf.Lerp(sc.r, 1f, 0.35f), Mathf.Lerp(sc.g, 1f, 0.35f), Mathf.Lerp(sc.b, 1f, 0.35f), 1f);
                cometTrail.endColor = new Color(sc.r, sc.g, sc.b, 0f);
                cometTrail.emitting = true;
            }
            if (cometFlames != null)
            {
                var m = cometFlames.main;
                m.startColor = new ParticleSystem.MinMaxGradient(sc * 1.5f, Color.Lerp(c, Color.white, 0.3f) * 1.2f);
                cometFlames.Clear(); cometFlames.Play();
            }
            if (cometCore != null) { var m = cometCore.main; m.startColor = Color.Lerp(c, Color.white, 0.5f); cometCore.Clear(); cometCore.Play(); }
            if (cometLight != null) { cometLight.color = c; cometLight.enabled = true; }
            for (float t = 0; t < 1f; t += Time.deltaTime / seconds)
            {
                // part vite vers le haut, ralentit en se rejoignant au-dessus de la maison
                float f = 1f - (1f - t) * (1f - t);
                float lift = Mathf.Sin(f * Mathf.PI);
                comet.position = Vector3.Lerp(a, b, f) + Vector3.up * lift * arc + side * Mathf.Sin(f * Mathf.PI) * arc * 0.25f;
                if (cometLight != null) cometLight.intensity = 2f + 0.6f * Mathf.Sin(Time.time * 31f);
                yield return null;
            }
            comet.position = b;
            CometFlying = false;
            if (cometTrail != null) cometTrail.emitting = false;
            if (cometFlames != null) cometFlames.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (cometCore != null) cometCore.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (cometLight != null) cometLight.enabled = false;
            routine = null;
        }

        private static Color Saturated(Color c)
        {
            Color.RGBToHSV(c, out float h, out _, out _);
            return Color.HSVToRGB(h, 1f, 1f);
        }

        private void SetGlow(float k)
        {
            glowLevel = k;
            var c = ElementInfo.Color(element);
            if (kanjiMat != null)
                kanjiMat.SetColor(ShaderUtilities.ID_FaceColor, Color.Lerp(Dormant, c * glowIntensity, k));
            if (glowLight != null)
            {
                glowLight.color = c;
                glowLight.intensity = 2.2f * k;
                glowLight.enabled = k > 0.01f;
            }
            if (flame != null)
            {
                if (k > 0.3f && !flame.isPlaying) flame.Play();
                else if (k <= 0.3f && flame.isPlaying) flame.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            ApplyFire(1f);
        }

        // Flamme de la lanterne : vitres et cœur émissifs à la couleur de l'élément, taille selon l'éveil.
        private void ApplyFire(float flicker)
        {
            if (mpb == null) return;
            var c = ElementInfo.Color(element);
            if (fireGlass != null)
                foreach (var g in fireGlass)
                {
                    if (g == null) continue;
                    g.GetPropertyBlock(mpb);
                    mpb.SetColor(EmissionColor, c * (0.02f + 2.4f * glowLevel * flicker));
                    g.SetPropertyBlock(mpb);
                }
            if (glowStone != null)
                foreach (var st in glowStone)
                {
                    if (st == null) continue;
                    st.GetPropertyBlock(mpb);
                    mpb.SetColor(EmissionColor, c * (0.002f + stoneGlow * glowLevel * (0.9f + 0.1f * flicker)));
                    st.SetPropertyBlock(mpb);
                }
            if (flameCore != null)
            {
                flameCore.enabled = glowLevel > 0.01f;
                flameCore.transform.localScale = new Vector3(coreScale.x * glowLevel, coreScale.y * glowLevel * (0.85f + 0.3f * flicker), coreScale.z * glowLevel);
                flameCore.GetPropertyBlock(mpb);
                mpb.SetColor(EmissionColor, Color.Lerp(Saturated(c), Color.white, 0.35f) * 3.5f * flicker);
                flameCore.SetPropertyBlock(mpb);
            }
        }

        private void Update()
        {
            // Vacillement de la flamme d'une lanterne éveillée
            if (glowLevel <= 0.01f || (flameCore == null && fireGlass == null)) return;
            float f = 0.85f + 0.2f * Mathf.PerlinNoise(Time.time * 3.1f, (int)element * 7.3f) + 0.06f * Mathf.Sin(Time.time * 19f);
            ApplyFire(f);
            if (glowLight != null) glowLight.intensity = 2.2f * glowLevel * f;
        }
    }
}
