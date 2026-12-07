using System.Collections.Generic;
using KiriNoShima.Core;
using UnityEngine;

namespace KiriNoShima.Audio
{
    public enum SoundCategory { Music, Ambience, Sfx, UI }

    /// <summary>
    /// Point d'entrée du son. Pas d'AudioMixer (mal pris en charge en WebGL) : chaque source est enregistrée
    /// avec une catégorie et un volume de base, et le volume de la catégorie (Options) est appliqué en continu.
    /// - <see cref="PlayAt"/> : son ponctuel 3D (réserve de sources) ;
    /// - <see cref="Play2D"/> : son ponctuel non spatialisé (interface : entendu même en pause).
    /// Les sources déjà présentes dans la scène (carillons, clochette, gong…) sont reprises en catégorie Effets.
    /// </summary>
    [DefaultExecutionOrder(-40)]
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [SerializeField] private AudioLibrary library;
        [SerializeField] private int poolSize = 12;

        public AudioLibrary Library => library;

        private readonly List<(AudioSource src, SoundCategory cat, float baseVol)> registered = new List<(AudioSource, SoundCategory, float)>();
        private readonly Dictionary<AudioSource, int> index = new Dictionary<AudioSource, int>();
        private AudioSource[] pool;
        private int next;
        private AudioSource ui, sfx2D;

        private void Awake()
        {
            Instance = this;
            pool = new AudioSource[poolSize];
            for (int i = 0; i < poolSize; i++)
            {
                var go = new GameObject("Sfx_" + i); go.transform.SetParent(transform, false);
                var s = go.AddComponent<AudioSource>();
                s.playOnAwake = false; s.spatialBlend = 1f; s.rolloffMode = AudioRolloffMode.Linear;
                s.minDistance = 1.5f; s.maxDistance = 28f; s.dopplerLevel = 0f;
                pool[i] = s;
            }
            ui = Make2D("UI", ignorePause: true);
            sfx2D = Make2D("Sfx2D", ignorePause: false);
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void Start()
        {
            // Sources posées par les générateurs (carillons, clochette, gong, clic du coffret)
            foreach (var s in FindObjectsByType<AudioSource>(FindObjectsInactive.Include))
                if (!index.ContainsKey(s) && s.transform.parent != transform && s != ui && s != sfx2D) Register(s, SoundCategory.Sfx, s.volume);
        }

        private AudioSource Make2D(string name, bool ignorePause)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false; s.spatialBlend = 0f; s.ignoreListenerPause = ignorePause;
            return s;
        }

        /// <summary>Enregistre une source : son volume suivra le réglage de sa catégorie.</summary>
        public void Register(AudioSource s, SoundCategory cat, float baseVolume)
        {
            if (s == null) return;
            if (index.TryGetValue(s, out int i)) { registered[i] = (s, cat, baseVolume); return; }
            index[s] = registered.Count;
            registered.Add((s, cat, baseVolume));
            s.volume = baseVolume * CategoryVolume(cat);
        }

        /// <summary>Change le volume de base d'une source enregistrée (fondus d'ambiance, de musique).</summary>
        public void SetBaseVolume(AudioSource s, float v)
        {
            if (index.TryGetValue(s, out int i)) registered[i] = (s, registered[i].cat, v);
        }

        public static float CategoryVolume(SoundCategory cat) => cat == SoundCategory.Music ? GameSettings.MusicVolume : GameSettings.SfxVolume;

        /// <summary>Atténuation des sons du monde (sous l'eau, tout paraît lointain et étouffé).</summary>
        public static float WorldDuck = 1f;
        public static float MusicDuck = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { WorldDuck = 1f; MusicDuck = 1f; }

        private void LateUpdate()
        {
            float music = CategoryVolume(SoundCategory.Music) * MusicDuck, fx = CategoryVolume(SoundCategory.Sfx) * WorldDuck;
            foreach (var (s, cat, v) in registered)
                if (s != null) s.volume = v * (cat == SoundCategory.Music ? music : fx);
        }

        // ------------------------------------------------------------------ lecture

        public static void PlayAt(AudioClip clip, Vector3 position, float volume = 1f, float pitchJitter = 0.05f, float maxDistance = 28f)
        {
            var m = Instance;
            if (m == null || clip == null) return;
            var s = m.pool[m.next]; m.next = (m.next + 1) % m.pool.Length;
            s.transform.position = position;
            s.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            s.maxDistance = maxDistance;
            s.clip = clip;
            s.volume = volume * GameSettings.SfxVolume;
            s.Play();
        }

        public static void Play2D(AudioClip clip, float volume = 1f, SoundCategory cat = SoundCategory.Sfx, float pitchJitter = 0f)
        {
            var m = Instance;
            if (m == null || clip == null) return;
            var s = cat == SoundCategory.UI ? m.ui : m.sfx2D;
            s.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            s.PlayOneShot(clip, volume * CategoryVolume(cat));
        }

        /// <summary>Clic d'interface (boutons des menus).</summary>
        public static void UIClick() => Play2D(SynthAudio.WoodBlock(), 0.45f, SoundCategory.UI, 0.04f);
    }
}
