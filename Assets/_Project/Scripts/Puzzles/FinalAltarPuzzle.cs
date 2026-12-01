using System.Collections;
using System.Linq;
using KiriNoShima.Core;
using KiriNoShima.Interaction;
using UnityEngine;

namespace KiriNoShima.Puzzles
{
    /// <summary>
    /// Énigme finale — l'autel de la maison.
    /// Le coffret porte quatre roues chiffrées. Le paravent (byōbu) montre quatre scènes ; la calligraphie
    /// du tokonoma dit « l'histoire se lit de droite à gauche ». Lu ainsi, le paravent donne l'ordre
    /// Terre → Eau → Vent → Feu : il faut entrer les chiffres des fragments dans cet ordre (9-3-1-7 par défaut).
    /// Réussite : le coffret s'ouvre et révèle une clochette.
    /// </summary>
    public class FinalAltarPuzzle : MonoBehaviour
    {
        /// <summary>Ordre de lecture du paravent (de droite à gauche).</summary>
        public static readonly Element[] ScreenOrder = { Element.Earth, Element.Water, Element.Wind, Element.Fire };

        [SerializeField] private AltarWheel[] wheels = new AltarWheel[4];
        [SerializeField] private Transform lid;
        [SerializeField] private Vector3 lidOpenEuler = new Vector3(105f, 0f, 0f);
        [SerializeField] private Transform bell;
        [SerializeField] private Light bellLight;
        [SerializeField] private AudioSource clickSource;
        [SerializeField] private InspectableObject screenInspect;

        private Quaternion lidClosed;
        private Vector3 bellHidden;

        public bool IsSolved { get; private set; }

        /// <summary>Code attendu d'après les fragments de la partie.</summary>
        public int[] Expected => ScreenOrder.Select(e => GameManager.Instance.Digit(e)).ToArray();

        private void Awake()
        {
            lidClosed = lid.localRotation;
            bellHidden = bell.localPosition;
            if (bellLight != null) bellLight.enabled = false;
        }

        private void Start()
        {
            if (clickSource != null) clickSource.clip = KiriNoShima.Audio.SynthAudio.Bell(1400f, 0.25f);
            if (screenInspect != null)
                screenInspect.SetDescription("Un paravent à quatre feuilles, peint sur fond d'or. De gauche à droite : des lanternes allumées dans la nuit, " +
                    "des pétales emportés par le vent, un lac paisible, et enfin une grande montagne enneigée.\n<size=85%>Les scènes semblent se suivre comme une histoire.</size>");
        }

        public void OnWheelTurned(AltarWheel wheel)
        {
            if (IsSolved) return;
            if (clickSource != null) clickSource.Play();
            var expected = Expected;
            if (wheels.All(w => w.Value == expected[w.Index])) StartCoroutine(Open());
        }

        private IEnumerator Open()
        {
            IsSolved = true;
            yield return new WaitForSeconds(0.4f);
            EventBus.Publish(new ShowMessageEvent("Un déclic sourd… le couvercle du coffret se soulève.", 4f));
            var open = lidClosed * Quaternion.Euler(lidOpenEuler);
            for (float t = 0; t < 1f; t += Time.deltaTime / 1.6f)
            {
                lid.localRotation = Quaternion.Slerp(lidClosed, open, Mathf.SmoothStep(0, 1, t));
                yield return null;
            }
            // La clochette s'élève doucement, baignée de lumière
            if (bellLight != null) bellLight.enabled = true;
            var up = bellHidden + Vector3.up * 0.14f;
            for (float t = 0; t < 1f; t += Time.deltaTime / 1.4f)
            {
                bell.localPosition = Vector3.Lerp(bellHidden, up, Mathf.SmoothStep(0, 1, t));
                if (bellLight != null) bellLight.intensity = 1.2f * t;
                yield return null;
            }
            EventBus.Publish(new FinalPuzzleSolvedEvent());
        }

        /// <summary>Ouvre directement le coffret (débogage).</summary>
        public void DebugSolve()
        {
            var e = Expected;
            foreach (var w in wheels) w.SetValue(e[w.Index]);
            if (!IsSolved) StartCoroutine(Open());
        }
    }
}
