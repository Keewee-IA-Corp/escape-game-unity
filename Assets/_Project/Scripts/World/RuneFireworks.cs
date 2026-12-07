using System.Collections;
using KiriNoShima.Core;
using UnityEngine;

namespace KiriNoShima.World
{
    /// <summary>
    /// Adieux de l'île (cinématique de fin) : toutes les deux secondes, une comète part de chacune des quatre lanternes
    /// runiques, à la couleur de sa rune ; les quatre se rejoignent au-dessus de la maison et s'unissent en une petite
    /// explosion de lumière (gerbe d'étincelles des quatre couleurs, éclair, halo).
    /// </summary>
    public class RuneFireworks : MonoBehaviour
    {
        [SerializeField] private Transform burstPoint;
        [SerializeField] private ParticleSystem sparks;
        [SerializeField] private ParticleSystem halo;
        [SerializeField] private Light flash;
        [SerializeField] private float period = 2f;
        [SerializeField] private float flightSeconds = 1.6f;
        [SerializeField] private int sparksPerColor = 70;

        private RuneStone[] runes;
        public int Bursts { get; private set; }
        public bool Running { get; private set; }

        public void Begin()
        {
            if (Running || burstPoint == null) return;
            Running = true;
            runes = FindObjectsByType<RuneStone>(FindObjectsSortMode.None);
            StartCoroutine(Loop());
        }

        private IEnumerator Loop()
        {
            while (true)
            {
                foreach (var r in runes) if (r != null) r.Firework(burstPoint.position, flightSeconds);
                yield return new WaitForSeconds(flightSeconds);
                Burst();
                yield return new WaitForSeconds(Mathf.Max(0.1f, period - flightSeconds));
            }
        }

        private void Burst()
        {
            Bursts++;
            if (sparks != null)
            {
                sparks.transform.position = burstPoint.position;
                var ep = new ParticleSystem.EmitParams { applyShapeToPosition = true };
                foreach (Element e in new[] { Element.Water, Element.Fire, Element.Wind, Element.Earth })
                {
                    var c = ElementInfo.Color(e);
                    Color.RGBToHSV(c, out float h, out _, out _);
                    ep.startColor = Color.Lerp(Color.HSVToRGB(h, 0.9f, 1f), Color.white, 0.15f);
                    sparks.Emit(ep, sparksPerColor);
                }
            }
            if (halo != null) { halo.transform.position = burstPoint.position; halo.Emit(1); }
            if (flash != null) StartCoroutine(Flash());
        }

        private IEnumerator Flash()
        {
            flash.transform.position = burstPoint.position;
            flash.enabled = true;
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.7f)
            {
                flash.intensity = 6f * (1f - t) * (1f - t);
                flash.color = Color.Lerp(Color.white, new Color(1f, 0.85f, 0.6f), t);
                yield return null;
            }
            flash.enabled = false;
        }
    }
}
