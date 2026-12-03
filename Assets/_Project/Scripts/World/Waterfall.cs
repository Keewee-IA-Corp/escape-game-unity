using KiriNoShima.Audio;
using UnityEngine;

namespace KiriNoShima.World
{
    /// <summary>
    /// Petite cascade de l'étang du Vent : bruit d'eau continu en 3D (catégorie Ambiance), calculé au démarrage.
    /// Le ruban d'eau et l'écume sont animés par leur shader et leurs particules.
    /// </summary>
    public class Waterfall : MonoBehaviour
    {
        [SerializeField] private float volume = 0.35f;

        private void Start()
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.clip = SynthAudio.StreamLoop();
            s.loop = true; s.playOnAwake = false;
            s.spatialBlend = 1f; s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 1.5f; s.maxDistance = 14f;
            s.dopplerLevel = 0f;
            var am = AudioManager.Instance;
            if (am != null) am.Register(s, SoundCategory.Ambience, volume); else s.volume = volume;
            s.time = Random.Range(0f, s.clip.length * 0.9f);
            s.Play();
        }
    }
}
