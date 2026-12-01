using System.Collections;
using KiriNoShima.Core;
using KiriNoShima.World;
using UnityEngine;

namespace KiriNoShima.Audio
{
    /// <summary>
    /// Ambiance de l'île, entièrement synthétisée :
    /// - vent (plus fort en hauteur et dans le Kiri) ;
    /// - clapotis, d'autant plus présent que le joueur est près du rivage ;
    /// - bourdon grave et inquiétant quand le joueur s'enfonce dans le brouillard ;
    /// - oiseaux (pépiements, uguisu) autour du joueur, rares au début, plus nombreux à chaque rune ; muets dans le Kiri.
    /// À l'intérieur de la maison, vent et clapotis sont atténués.
    /// </summary>
    public class AmbienceController : MonoBehaviour
    {
        [SerializeField] private float windVolume = 0.35f;
        [SerializeField] private float waterVolume = 0.45f;
        [SerializeField] private float droneVolume = 0.5f;
        [SerializeField] private float birdVolume = 0.55f;
        [SerializeField] private Vector3 houseCenter = new Vector3(0f, 4.25f, 6f);
        [SerializeField] private Vector2 houseHalfSize = new Vector2(4.5f, 3.5f);

        private AudioSource wind, water, drone;
        private FogController fog;
        private Transform listener;
        private float birdTimer = 4f;
        private int stage;
        private float indoor;

        // Les boucles sont calculées sur plusieurs images (pas de gel au lancement, surtout en WebGL)
        private IEnumerator Start()
        {
            fog = FindAnyObjectByType<FogController>();
            var l = FindAnyObjectByType<AudioListener>();
            listener = l != null ? l.transform : Camera.main != null ? Camera.main.transform : transform;
            stage = GameManager.Instance != null ? GameManager.Instance.State.SolvedCount : 0;
            yield return null;
            wind = Loop("Wind", SynthAudio.WindLoop());
            yield return null;
            water = Loop("Water", SynthAudio.WaterLoop());
            yield return null;
            drone = Loop("FogDrone", SynthAudio.FogDrone());
        }

        private void OnEnable()
        {
            EventBus.Subscribe<RuneSolvedEvent>(OnRune);
            EventBus.Subscribe<RuneResetEvent>(OnReset);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<RuneSolvedEvent>(OnRune);
            EventBus.Unsubscribe<RuneResetEvent>(OnReset);
        }

        private void OnRune(RuneSolvedEvent e) => stage = e.SolvedCount;
        private void OnReset(RuneResetEvent e) => stage = e.SolvedCount;

        private AudioSource Loop(string name, AudioClip clip)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.clip = clip; s.loop = true; s.spatialBlend = 0f; s.playOnAwake = false;
            // Départ à un endroit aléatoire de la boucle : deux sessions ne sonnent pas pareil
            s.time = Random.Range(0f, clip.length * 0.9f);
            AudioManager.Instance?.Register(s, SoundCategory.Ambience, 0f);
            s.Play();
            return s;
        }

        private void Update()
        {
            if (listener == null || drone == null) return;
            var p = listener.position;
            float immersion = fog != null ? fog.Immersion : 0f;
            float shore = fog != null ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 0.95f, fog.NormalizedDistance(p) * 0.82f)) : 0.5f;

            bool inside = Mathf.Abs(p.x - houseCenter.x) < houseHalfSize.x && Mathf.Abs(p.z - houseCenter.z) < houseHalfSize.y && p.y > houseCenter.y - 0.5f;
            indoor = Mathf.MoveTowards(indoor, inside ? 1f : 0f, Time.deltaTime * 1.5f);
            float muffle = 1f - 0.65f * indoor;

            float height = Mathf.InverseLerp(1f, 12f, p.y);
            var am = AudioManager.Instance;
            if (am == null) return;
            am.SetBaseVolume(wind, windVolume * (0.55f + 0.35f * height + 0.6f * immersion) * muffle);
            am.SetBaseVolume(water, waterVolume * (0.25f + 0.75f * shore) * (1f - 0.5f * immersion) * muffle);
            am.SetBaseVolume(drone, droneVolume * immersion * immersion);

            // Oiseaux
            if (GameSession.InMenu || immersion > 0.3f) return;
            birdTimer -= Time.deltaTime;
            if (birdTimer > 0f) return;
            birdTimer = Random.Range(6f, 14f) * Mathf.Lerp(1.6f, 0.6f, stage / 4f);
            if (inside) return;
            var dir = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
            var pos = p + dir * Random.Range(7f, 16f) + Vector3.up * Random.Range(3f, 7f);
            bool uguisu = Random.value < 0.25f + 0.08f * stage;
            var clip = uguisu ? SynthAudio.Uguisu(Random.Range(0, 3)) : SynthAudio.Chirps(Random.Range(0, 6));
            AudioManager.PlayAt(clip, pos, birdVolume * (uguisu ? 0.9f : 0.6f), 0.06f, 45f);
        }
    }
}
