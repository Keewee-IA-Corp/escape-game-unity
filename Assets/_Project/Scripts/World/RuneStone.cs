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
    /// 2. un faisceau de lumière file jusqu'au sceau correspondant de la porte ;
    /// 3. à l'arrivée, <see cref="SealBrokenEvent"/> est publié (le sceau se brise).
    /// Examinable par le joueur (message selon l'état).
    /// </summary>
    public class RuneStone : MonoBehaviour, IInteractable
    {
        [SerializeField] private Element element;
        [SerializeField] private TextMeshPro kanji;
        [SerializeField] private Light glowLight;
        [SerializeField] private LineRenderer beam;
        [SerializeField] private Transform beamTarget;
        [SerializeField] private float glowIntensity = 4f;

        private static readonly Color Dormant = new Color(0.1f, 0.1f, 0.09f);
        private Material kanjiMat;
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
            if (beam != null) beam.enabled = false;
            SetGlow(0f);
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
            if (beam != null) beam.enabled = false;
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

            // 2. Le faisceau file vers la porte
            if (beam != null && beamTarget != null)
            {
                Vector3 a = kanji != null ? kanji.transform.position : transform.position + Vector3.up * 1.4f;
                Vector3 b = beamTarget.position;
                // Courbe en arc au-dessus de l'île
                const int N = 24;
                var pts = new Vector3[N];
                for (int i = 0; i < N; i++)
                {
                    float f = i / (N - 1f);
                    pts[i] = Vector3.Lerp(a, b, f) + Vector3.up * Mathf.Sin(f * Mathf.PI) * Mathf.Min(6f, Vector3.Distance(a, b) * 0.25f);
                }
                beam.enabled = true;
                beam.startColor = beam.endColor = ElementInfo.Color(element);   // intensité HDR portée par le matériau
                for (float t = 0; t < 1f; t += Time.deltaTime / 1.5f)
                {
                    int count = Mathf.Max(2, Mathf.CeilToInt(t * N));
                    beam.positionCount = count;
                    for (int i = 0; i < count; i++) beam.SetPosition(i, pts[i]);
                    beam.widthMultiplier = 0.22f + 0.05f * Mathf.Sin(Time.time * 20f);
                    yield return null;
                }
                beam.positionCount = N; beam.SetPositions(pts);
            }

            // 3. Le sceau se brise ; le fragment de code s'inscrit dans le carnet
            EventBus.Publish(new SealBrokenEvent(element));
            int digit = GameManager.Instance != null ? GameManager.Instance.Digit(element) : 0;
            if (!rekindled) EventBus.Publish(new ShowMessageEvent(Loc.F("msg.fragment", ElementInfo.Kanji(element), digit), 5f));

            // Le faisceau s'estompe
            if (beam != null)
            {
                var c = beam.startColor;
                for (float t = 0; t < 1f; t += Time.deltaTime / 1.2f)
                {
                    beam.widthMultiplier = Mathf.Lerp(0.25f, 0f, t);
                    yield return null;
                }
                beam.enabled = false;
            }
            routine = null;
        }

        private void SetGlow(float k)
        {
            var c = ElementInfo.Color(element);
            if (kanjiMat != null)
                kanjiMat.SetColor(ShaderUtilities.ID_FaceColor, Color.Lerp(Dormant, c * glowIntensity, k));
            if (glowLight != null)
            {
                glowLight.color = c;
                glowLight.intensity = 2.2f * k;
                glowLight.enabled = k > 0.01f;
            }
        }
    }
}
