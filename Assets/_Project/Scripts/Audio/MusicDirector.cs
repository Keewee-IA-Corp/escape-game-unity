using System.Collections;
using KiriNoShima.Core;
using KiriNoShima.World;
using UnityEngine;

namespace KiriNoShima.Audio
{
    /// <summary>
    /// Musique générative : nappe tenue + phrases de koto improvisées.
    /// - Gamme « in » (miyako-bushi) sur ré : ré, mi♭, sol, la, si♭ — mystérieuse, typiquement japonaise ;
    ///   une fois l'île libérée (4 runes) ou dans la scène de fin : gamme « yo » (ré, mi, sol, la, si), plus lumineuse.
    /// - Plus les runes s'éveillent, plus les phrases sont fréquentes et longues ; dans le Kiri, la musique se tait.
    /// - Motifs : arpège montant à l'éveil d'une rune, deux notes frottées en cas d'erreur.
    /// </summary>
    public class MusicDirector : MonoBehaviour
    {
        [SerializeField] private bool endingMode;
        [SerializeField] private float padVolume = 0.32f;
        [SerializeField] private float kotoVolume = 0.5f;

        private static readonly float[] InScale = { 146.83f, 155.56f, 196.00f, 220.00f, 233.08f };   // ré3 mi♭3 sol3 la3 si♭3
        private static readonly float[] YoScale = { 146.83f, 164.81f, 196.00f, 220.00f, 246.94f };   // ré3 mi3 sol3 la3 si3

        private AudioSource padA, padB, koto;
        private AudioClip[] inNotes, yoNotes;
        private int stage;
        private int position = 5;     // indice courant dans la gamme étendue (2 octaves)
        private float padMix;         // 0 = nappe « in », 1 = nappe « yo »
        private FogController fog;

        private bool Bright => endingMode || stage >= 4;

        // Les sons sont calculés sur plusieurs images (pas de gel au lancement)
        private IEnumerator Start()
        {
            fog = FindAnyObjectByType<FogController>();
            stage = GameManager.Instance != null ? GameManager.Instance.State.SolvedCount : 0;
            yield return new WaitForSecondsRealtime(0.3f);
            inNotes = Notes(InScale);
            yield return null;
            yoNotes = Notes(YoScale);
            yield return null;
            padA = Source("Pad_In", SynthAudio.Pad("in", new[] { 73.42f, 110f, 146.83f, 233.08f * 0.5f }));
            yield return null;
            padB = Source("Pad_Yo", SynthAudio.Pad("yo", new[] { 73.42f, 110f, 146.83f, 164.81f, 246.94f * 0.5f }));
            koto = Source("Koto", null);
            padMix = Bright ? 1f : 0f;
            padA.Play(); padB.Play();
            StartCoroutine(Improvise());
        }

        private AudioSource Source(string name, AudioClip loop)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.clip = loop; s.loop = loop != null; s.spatialBlend = 0f; s.playOnAwake = false;
            s.ignoreListenerPause = true;   // la musique continue dans le menu pause
            AudioManager.Instance?.Register(s, SoundCategory.Music, 0f);
            return s;
        }

        private static AudioClip[] Notes(float[] scale)
        {
            // Deux octaves et une note : ré3 … ré5
            var clips = new AudioClip[scale.Length * 2 + 1];
            for (int i = 0; i < clips.Length; i++)
                clips[i] = SynthAudio.Koto(scale[i % scale.Length] * (1 << (i / scale.Length)));
            return clips;
        }

        private void OnEnable()
        {
            EventBus.Subscribe<RuneSolvedEvent>(OnRune);
            EventBus.Subscribe<RuneResetEvent>(OnReset);
            EventBus.Subscribe<PuzzleFailedEvent>(OnFail);
            EventBus.Subscribe<EndingStartedEvent>(OnEnding);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<RuneSolvedEvent>(OnRune);
            EventBus.Unsubscribe<RuneResetEvent>(OnReset);
            EventBus.Unsubscribe<PuzzleFailedEvent>(OnFail);
            EventBus.Unsubscribe<EndingStartedEvent>(OnEnding);
        }

        private void OnRune(RuneSolvedEvent e) { stage = e.SolvedCount; if (inNotes != null) StartCoroutine(Arpeggio()); }
        private void OnReset(RuneResetEvent e) => stage = e.SolvedCount;
        private void OnFail(PuzzleFailedEvent e) { if (inNotes == null) return; Play(Scale[1], 0.5f); Play(Scale[2], 0.45f, 0.05f); }
        private void OnEnding(EndingStartedEvent e) => endingMode = true;

        private AudioClip[] Scale => Bright ? yoNotes : inNotes;

        private void Update()
        {
            if (koto == null) return;
            float immersion = fog != null ? fog.Immersion : 0f;
            padMix = Mathf.MoveTowards(padMix, Bright ? 1f : 0f, Time.unscaledDeltaTime * 0.15f);
            // Menu principal : sa propre musique joue, la musique générative se tait
            float menu = GameSession.InMenu ? 0f : 1f;
            float pad = padVolume * menu * (1f - immersion * 0.8f) * (0.75f + 0.08f * stage);
            AudioManager.Instance?.SetBaseVolume(padA, pad * (1f - padMix));
            AudioManager.Instance?.SetBaseVolume(padB, pad * padMix);
            AudioManager.Instance?.SetBaseVolume(koto, kotoVolume * menu * (1f - immersion));
        }

        private IEnumerator Improvise()
        {
            yield return new WaitForSecondsRealtime(2.5f);
            while (true)
            {
                int s = endingMode ? 4 : stage;
                // Phrase : 1 à 6 notes, marche par degrés conjoints avec quelques sauts
                int len = Random.Range(1, 3 + s);
                for (int k = 0; k < len; k++)
                {
                    int step = Random.value < 0.75f ? (Random.value < 0.5f ? -1 : 1) : (Random.value < 0.5f ? -2 : 2);
                    position = Mathf.Clamp(position + step, 2, Scale.Length - 1);
                    float vel = Random.Range(0.55f, 1f) * (k == len - 1 ? 0.8f : 1f);
                    Play(Scale[position], vel);
                    // Ornement : note répétée en tremolo léger (caractéristique du koto)
                    if (Random.value < 0.12f) { yield return new WaitForSecondsRealtime(0.11f); Play(Scale[position], vel * 0.6f); }
                    yield return new WaitForSecondsRealtime(Random.Range(0.32f, 0.85f) * (k == len - 1 ? 1.6f : 1f));
                }
                // Retour régulier vers la tonique (ré) : la musique « respire »
                if (Random.value < 0.35f) position = Random.value < 0.5f ? 5 : 10;
                float silence = Mathf.Lerp(9f, 3.5f, s / 4f) * Random.Range(0.7f, 1.3f);
                yield return new WaitForSecondsRealtime(silence);
            }
        }

        private IEnumerator Arpeggio()
        {
            yield return new WaitForSecondsRealtime(0.6f);
            for (int i = 5; i < Scale.Length; i++)
            {
                Play(Scale[i], 0.8f);
                yield return new WaitForSecondsRealtime(0.13f);
            }
            position = Scale.Length - 1;
        }

        private void Play(AudioClip clip, float velocity, float delay = 0f)
        {
            if (clip == null || koto == null) return;
            if (delay > 0f) { StartCoroutine(Delayed(clip, velocity, delay)); return; }
            koto.PlayOneShot(clip, velocity);
        }

        private IEnumerator Delayed(AudioClip clip, float velocity, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            koto.PlayOneShot(clip, velocity);
        }
    }
}
