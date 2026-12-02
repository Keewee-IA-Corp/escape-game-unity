using System.Collections;
using UnityEngine;

namespace KiriNoShima.Audio
{
    /// <summary>
    /// Thème du menu principal, composé (partition fixe) et joué avec les sons synthétisés du jeu :
    /// nappe tenue, mélodie de koto, basse grave et clochettes, gamme « in » sur ré (ré, mi♭, sol, la, si♭).
    /// Forme A – A' – B – A'', environ 1 min 20, puis reprise en boucle. Aucun fichier audio, aucune licence tierce.
    /// Le menu peut le remplacer par un morceau fourni (<c>MainMenu.menuMusic</c>).
    /// </summary>
    public class MenuTheme : MonoBehaviour
    {
        [SerializeField] private float beat = 0.62f;   // ≈ 97 battements par minute, lent et posé
        [SerializeField] private float volume = 0.6f;

        // Gamme étendue : 0 ré3 · 1 mi♭3 · 2 sol3 · 3 la3 · 4 si♭3 · 5 ré4 · 6 mi♭4 · 7 sol4 · 8 la4 · 9 si♭4 · 10 ré5 · 11 mi♭5 · 12 sol5
        private static readonly float[] Scale = { 146.83f, 155.56f, 196.00f, 220.00f, 233.08f };

        // Partition : (degré, durée en temps) ; degré -1 = silence. Vélocité implicite : notes longues plus douces.
        private static readonly (int n, float d)[] A =
        {
            (7, 2), (8, 1), (9, 1), (8, 2), (7, 1), (5, 1), (6, 3), (-1, 1),
            (5, 1), (7, 1), (8, 2), (10, 2), (9, 1), (8, 1), (7, 4), (-1, 2),
        };
        private static readonly (int n, float d)[] A2 =
        {
            (7, 2), (8, 1), (9, 1), (10, 2), (9, 1), (8, 1), (9, 3), (-1, 1),
            (8, 1), (7, 1), (6, 2), (7, 1), (8, 1), (5, 4), (-1, 4),
        };
        private static readonly (int n, float d)[] B =
        {
            (10, 2), (11, 1), (10, 1), (9, 2), (8, 2), (9, 1), (10, 1), (12, 2), (10, 4),
            (9, 1), (8, 1), (7, 2), (8, 1), (9, 1), (8, 2), (6, 2), (5, 2), (-1, 2),
        };
        // Basse (degré grave, une note par mesure de 4 temps) pour chaque section
        private static readonly int[] BassA = { 0, 0, 2, 2, 0, 3, 0, 0 };
        private static readonly int[] BassB = { 4, 4, 2, 3, 2, 2, 1, 0 };

        private AudioSource pad, voice;
        private AudioClip[] notes;
        private AudioClip[] bass;
        private AudioClip bellHi, bellLo;
        private float fade = 1f;
        private Coroutine song;

        private float Volume => volume * fade;

        private IEnumerator Start()
        {
            // Sons calculés sur plusieurs images (pas de gel à l'ouverture du menu)
            notes = new AudioClip[13];
            for (int i = 0; i < notes.Length; i++) { notes[i] = SynthAudio.Koto(Scale[i % 5] * (1 << (i / 5))); if (i % 4 == 3) yield return null; }
            bass = new AudioClip[5];
            for (int i = 0; i < 5; i++) bass[i] = SynthAudio.Koto(Scale[i] * 0.5f, 4.5f);
            yield return null;
            bellHi = SynthAudio.Bell(1174.66f, 3f);   // ré6
            bellLo = SynthAudio.Bell(880f, 3f);       // la5
            yield return null;
            pad = gameObject.AddComponent<AudioSource>();
            pad.clip = SynthAudio.Pad("menu", new[] { 73.42f, 110f, 146.83f, 196f * 0.5f, 233.08f * 0.5f }, 16f, 0.22f);
            pad.loop = true; pad.spatialBlend = 0f; pad.playOnAwake = false; pad.ignoreListenerPause = true;
            voice = gameObject.AddComponent<AudioSource>();
            voice.spatialBlend = 0f; voice.playOnAwake = false; voice.ignoreListenerPause = true;
            var am = AudioManager.Instance;
            if (am != null) { am.Register(pad, SoundCategory.Music, Volume * 0.55f); am.Register(voice, SoundCategory.Music, Volume); }
            else { pad.volume = Volume * 0.55f; voice.volume = Volume; }
            pad.Play();
            song = StartCoroutine(Song());
        }

        /// <summary>Arrêt immédiat (menu fermé sans rechargement : sondes de test) : sources retirées.</summary>
        public void StopNow()
        {
            StopAllCoroutines();
            if (pad != null) Destroy(pad);
            if (voice != null) Destroy(voice);
            Destroy(this);
        }

        /// <summary>Fondu de sortie (lancement d'une partie).</summary>
        public void FadeOut(float seconds) => StartCoroutine(Fade(seconds));

        private IEnumerator Fade(float seconds)
        {
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
            {
                fade = 1f - t / seconds;
                var am = AudioManager.Instance;
                if (am != null && pad != null) { am.SetBaseVolume(pad, Volume * 0.55f); am.SetBaseVolume(voice, Volume); }
                yield return null;
            }
            fade = 0f;
            if (song != null) StopCoroutine(song);
            if (pad != null) pad.Stop();
        }

        private IEnumerator Song()
        {
            yield return new WaitForSecondsRealtime(beat * 4);   // la nappe s'installe seule
            while (true)
            {
                yield return Section(A, BassA, 0.85f);
                yield return Section(A2, BassA, 0.9f);
                yield return Section(B, BassB, 1f);
                yield return Section(A, BassA, 0.75f, last: true);
                yield return new WaitForSecondsRealtime(beat * 6);   // respiration avant la reprise
            }
        }

        private IEnumerator Section((int n, float d)[] score, int[] bassLine, float dyn, bool last = false)
        {
            float time = 0f;      // temps écoulé dans la section (en battements)
            int bar = -1;
            foreach (var (n, dur) in score)
            {
                float d = dur;
                int b = Mathf.FloorToInt(time / 4f);
                if (b != bar)
                {
                    bar = b;
                    Note(bass[bassLine[b % bassLine.Length]], 0.55f * dyn, 2);
                    // Clochettes au début des phrases (toutes les deux mesures)
                    if (b % 2 == 0) Note(b % 4 == 0 ? bellHi : bellLo, 0.12f * dyn, 0);
                }
                if (n >= 0)
                {
                    float vel = (d >= 3 ? 0.7f : 0.9f) * dyn * Random.Range(0.92f, 1f);
                    Note(notes[n], vel, 1);
                    // Ornement du koto : note répétée en tremolo sur les tenues
                    if (d >= 3 && !last) { yield return new WaitForSecondsRealtime(beat * 0.5f); Note(notes[n], vel * 0.45f, 1); time += 0.5f; d -= 0.5f; }
                }
                yield return new WaitForSecondsRealtime(beat * d);
                time += d;
            }
        }

        // Volume général de la voix réglé par AudioManager (catégorie Musique) ; ici la vélocité de la note
        private void Note(AudioClip clip, float vel, int part)
        {
            if (clip == null || voice == null || fade <= 0.001f) return;
            voice.PlayOneShot(clip, vel * (part == 2 ? 0.8f : 1f));
        }
    }
}
