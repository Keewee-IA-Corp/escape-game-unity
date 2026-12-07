using System.Collections;
using System.Linq;
using KiriNoShima.Audio;
using KiriNoShima.Core;
using KiriNoShima.Interaction;
using UnityEngine;

namespace KiriNoShima.Puzzles
{
    /// <summary>
    /// Énigme finale, seconde partie — la fontaine au centre de la maison.
    /// Le coffre (<see cref="TangoChest"/>) libère neuf orbes numérotées. Quatre coupelles bordent la vasque, numérotées
    /// 一 二 三 四 de gauche à droite. Le paravent (byōbu) montre quatre scènes ; la calligraphie du tokonoma dit
    /// « l'histoire se lit de droite à gauche ». Lu ainsi, le paravent donne l'ordre Terre → Eau → Vent → Feu :
    /// il faut poser les orbes des chiffres des fragments dans cet ordre (9-3-1-7 par défaut).
    /// Code juste : l'eau s'illumine et la clochette (suzu) s'élève de la vasque. Code faux : les orbes se ternissent un instant.
    /// </summary>
    public class FinalAltarPuzzle : MonoBehaviour
    {
        /// <summary>Ordre de lecture du paravent (de droite à gauche).</summary>
        public static readonly Element[] ScreenOrder = { Element.Earth, Element.Water, Element.Wind, Element.Fire };

        [SerializeField] private OrbCup[] cups = new OrbCup[4];
        [SerializeField] private TangoChest chest;
        [SerializeField] private Transform bell;
        [SerializeField] private float bellRise = 0.42f;
        [SerializeField] private Light bellLight;
        [SerializeField] private Renderer water;
        [SerializeField] private ParticleSystem jet;
        [SerializeField] private InspectableObject screenInspect;
        [SerializeField] private AudioSource flow;                 // clapotis de la fontaine

        private Vector3 bellHidden;
        private MaterialPropertyBlock mpb;
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        public bool IsSolved { get; private set; }
        public bool Busy { get; private set; }
        public TangoChest Chest => chest;
        public OrbCup[] Cups => cups;

        /// <summary>Code attendu d'après les fragments de la partie.</summary>
        public int[] Expected => ScreenOrder.Select(e => GameManager.Instance.Digit(e)).ToArray();

        /// <summary>Chiffres posés dans les coupelles (0 = vide).</summary>
        public int[] Placed => cups.Select(c => c != null && c.Orb != null ? c.Orb.Digit : 0).ToArray();

        private void Awake()
        {
            mpb = new MaterialPropertyBlock();
            bellHidden = bell.localPosition;
            if (bellLight != null) bellLight.enabled = false;
        }

        private void Start()
        {
            if (screenInspect != null) screenInspect.SetDescription("insp.screen.desc");
            if (flow != null) { flow.clip = SynthAudio.StreamLoop(); flow.loop = true; flow.Play(); }
            StartCoroutine(Restore());
        }

        // Après le Start du coffre (qui range les orbes) : on repose les orbes de la sauvegarde
        private IEnumerator Restore()
        {
            yield return null;
            var gm = GameManager.Instance; if (gm == null || chest == null) yield break;
            var st = gm.State;
            if (st.altarOpened)
            {
                if (!chest.IsOpen) chest.DebugOpen(instant: true);
                var e = Expected;
                for (int i = 0; i < cups.Length; i++) cups[i].Put(chest.Orb(e[i]), instant: true);
                IsSolved = true;
                bell.localPosition = bellHidden + Vector3.up * bellRise;
                Glow(1f);
                if (bellLight != null) { bellLight.enabled = true; bellLight.intensity = 1.4f; }
                yield break;
            }
            if (st.chestOpened && st.orbSlots != null && st.orbSlots.Length == cups.Length)
            {
                var slots = (int[])st.orbSlots.Clone();
                for (int i = 0; i < cups.Length; i++)
                    if (slots[i] > 0) cups[i].Put(chest.Orb(slots[i]), instant: true);
            }
        }

        /// <summary>Appelé par une coupelle quand son contenu change.</summary>
        public void OnCupsChanged(bool placed)
        {
            if (IsSolved) return;
            var gm = GameManager.Instance;
            if (gm != null) gm.State.orbSlots = Placed;
            if (!placed || cups.Any(c => c.Orb == null)) return;
            Clues.Add("clue.altar");
            if (Placed.SequenceEqual(Expected)) StartCoroutine(Open());
            else StartCoroutine(Wrong());
        }

        private IEnumerator Wrong()
        {
            Busy = true;
            yield return new WaitForSeconds(0.5f);
            AudioManager.PlayAt(SynthAudio.Thud(), transform.position, 0.8f, 0f);
            EventBus.Publish(new ShowMessageEvent("msg.altar.wrong", 4f));
            EventBus.Publish(new PuzzleFailedEvent(Element.Earth));
            for (float t = 0; t < 1f; t += Time.deltaTime / 1.2f)
            {
                float k = Mathf.Lerp(0.25f, 1f, Mathf.SmoothStep(0, 1, t));
                foreach (var c in cups) if (c.Orb != null) c.Orb.Tint(k);
                yield return null;
            }
            foreach (var c in cups) if (c.Orb != null) c.Orb.Tint(1f);
            Busy = false;
        }

        private IEnumerator Open()
        {
            IsSolved = true; Busy = true;
            if (GameManager.Instance != null) GameManager.Instance.State.altarOpened = true;
            yield return new WaitForSeconds(0.4f);
            AudioManager.PlayAt(SynthAudio.Bell(523f, 4f), transform.position, 0.8f, 0f);
            EventBus.Publish(new ShowMessageEvent("msg.altar.open", 5f));
            for (float t = 0; t < 1f; t += Time.deltaTime / 1.2f)
            {
                foreach (var c in cups) if (c.Orb != null) c.Orb.Tint(1f + 1.5f * t);
                Glow(t);
                yield return null;
            }
            if (jet != null) { var m = jet.main; m.startSpeedMultiplier *= 1.6f; var em = jet.emission; em.rateOverTimeMultiplier *= 2f; }
            // La clochette s'élève de la vasque, baignée de lumière
            if (bellLight != null) bellLight.enabled = true;
            var up = bellHidden + Vector3.up * bellRise;
            for (float t = 0; t < 1f; t += Time.deltaTime / 2f)
            {
                bell.localPosition = Vector3.Lerp(bellHidden, up, Mathf.SmoothStep(0, 1, t));
                if (bellLight != null) bellLight.intensity = 1.4f * t;
                yield return null;
            }
            Busy = false;
            EventBus.Publish(new FinalPuzzleSolvedEvent());
        }

        private void Glow(float k)
        {
            if (water == null) return;
            water.GetPropertyBlock(mpb);
            mpb.SetColor(EmissionColor, new Color(0.35f, 0.75f, 1f) * (0.15f + 1.2f * k));
            water.SetPropertyBlock(mpb);
        }

        /// <summary>Ouvre le coffre et pose directement le bon code (débogage, sondes de test).</summary>
        public void DebugSolve()
        {
            if (IsSolved) return;
            if (chest != null && !chest.IsOpen) chest.DebugOpen(instant: true);
            var e = Expected;
            IsSolved = true;   // évite la vérification à chaque coupelle
            for (int i = 0; i < cups.Length; i++) cups[i].Put(chest.Orb(e[i]), instant: true);
            IsSolved = false;
            if (GameManager.Instance != null) GameManager.Instance.State.orbSlots = Placed;
            StartCoroutine(Open());
        }
    }
}
