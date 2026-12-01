using System.Collections;
using KiriNoShima.Core;
using UnityEngine;

namespace KiriNoShima.Puzzles
{
    /// <summary>
    /// Rune du Vent 風 — cerisier de la rive est.
    /// Toutes les <see cref="gustInterval"/> secondes, une rafale fait sonner les trois carillons selon une
    /// mélodie de 5 notes. Le joueur doit la reproduire en frappant les carillons.
    /// Une fausse note rompt la mélodie (on peut recommencer aussitôt).
    /// </summary>
    public class WindPuzzle : PuzzleBase
    {
        [SerializeField] private WindChime[] chimes = new WindChime[3];
        [SerializeField] private float gustInterval = 20f;
        [SerializeField] private float noteSpacing = 0.85f;
        [SerializeField] private ParticleSystem gustPetals;
        [SerializeField] private float hearingDistance = 45f;

        private int[] melody;
        private int progress;
        private float timer;
        private Coroutine playing;
        private Transform listener;

        protected override void Setup()
        {
            melody = Codes.windMelody;
            progress = 0;
            timer = gustInterval - 6f;   // première rafale peu après l'arrivée
            listener = Camera.main != null ? Camera.main.transform : null;
        }

        private void Update()
        {
            if (IsSolved || GamePause.IsPaused) return;
            timer += Time.deltaTime;
            bool near = listener == null || Vector3.Distance(listener.position, transform.position) < hearingDistance;
            if (timer >= gustInterval && playing == null && near)
            {
                timer = 0f;
                playing = StartCoroutine(PlayMelody());
            }
        }

        private IEnumerator PlayMelody()
        {
            if (gustPetals != null) gustPetals.Play();
            yield return new WaitForSeconds(0.8f);
            foreach (var note in melody)
            {
                chimes[note].Ring(strong: false);
                yield return new WaitForSeconds(noteSpacing);
            }
            playing = null;
        }

        public void OnChimeStruck(WindChime chime)
        {
            if (IsSolved) return;
            // Le joueur prend la main : la rafale en cours s'interrompt
            if (playing != null) { StopCoroutine(playing); playing = null; }
            timer = 0f;

            if (chime.Index == melody[progress])
            {
                progress++;
                Progress();
                if (progress >= melody.Length) Solve();
                return;
            }
            // Fausse note : la mélodie est rompue (la note jouée peut être le début d'un nouvel essai)
            progress = chime.Index == melody[0] ? 1 : 0;
            Fail("Les carillons se taisent… la mélodie est rompue.");
        }

        public override void ResetPuzzle()
        {
            if (playing != null) { StopCoroutine(playing); playing = null; }
            progress = 0;
            timer = gustInterval - 4f;
        }

        protected override void ShowSolved(bool instant)
        {
            if (playing != null) { StopCoroutine(playing); playing = null; }
            if (!instant) StartCoroutine(Celebrate());
        }

        private IEnumerator Celebrate()
        {
            yield return new WaitForSeconds(0.6f);
            if (gustPetals != null) gustPetals.Play();
            for (int i = 0; i < 3; i++) { chimes[i].Ring(strong: false); yield return new WaitForSeconds(0.25f); }
        }
    }
}
