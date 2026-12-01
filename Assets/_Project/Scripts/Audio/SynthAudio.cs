using System.Collections.Generic;
using UnityEngine;

namespace KiriNoShima.Audio
{
    /// <summary>
    /// Sons synthétisés par code (aucun fichier audio) : clochette, gong. Les clips sont mis en cache.
    /// Somme de partiels inharmoniques à décroissance exponentielle, avec une attaque très courte.
    /// </summary>
    public static class SynthAudio
    {
        private const int Rate = 44100;
        private static readonly Dictionary<string, AudioClip> Cache = new Dictionary<string, AudioClip>();

        /// <summary>Clochette de verre ou de métal (fūrin, suzu).</summary>
        public static AudioClip Bell(float f, float seconds = 2.2f) =>
            Make($"bell_{f}_{seconds}", seconds, new[] { 1f, 2.76f, 5.4f, 8.93f }, new[] { 0.6f, 0.25f, 0.12f, 0.06f }, new[] { 2.2f, 3.5f, 6f, 9f }, f, 0.8f);

        /// <summary>Gong grave, long et chaud (battements lents entre partiels voisins).</summary>
        public static AudioClip Gong(float f = 82f, float seconds = 7f) =>
            Make($"gong_{f}_{seconds}", seconds, new[] { 1f, 1.006f, 2.02f, 2.73f, 3.52f, 5.1f }, new[] { 0.5f, 0.35f, 0.3f, 0.18f, 0.12f, 0.06f },
                 new[] { 0.45f, 0.5f, 0.8f, 1.1f, 1.6f, 2.5f }, f, 0.9f, attack: 0.02f);

        private static AudioClip Make(string key, float seconds, float[] ratios, float[] amps, float[] decays, float f, float gain, float attack = 0.004f)
        {
            if (Cache.TryGetValue(key, out var c) && c != null) return c;
            int n = (int)(Rate * seconds);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, s = 0f;
                for (int k = 0; k < ratios.Length; k++) s += amps[k] * Mathf.Exp(-t * decays[k]) * Mathf.Sin(2f * Mathf.PI * f * ratios[k] * t);
                data[i] = s * Mathf.Clamp01(t / attack) * gain;
            }
            var clip = AudioClip.Create(key, n, 1, Rate, false);
            clip.SetData(data, 0);
            Cache[key] = clip;
            return clip;
        }
    }
}
