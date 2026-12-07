using System.Collections.Generic;
using UnityEngine;

namespace KiriNoShima.Audio
{
    /// <summary>
    /// Sons synthétisés par code (aucun fichier audio) : clochettes, gong, cordes pincées (koto), nappes,
    /// vent, clapotis, oiseaux et petits effets. Les clips sont calculés une fois puis mis en cache.
    /// Compatible WebGL : uniquement AudioClip.Create + SetData (pas d'OnAudioFilterRead, pas de filtres Unity).
    /// </summary>
    public static class SynthAudio
    {
        private const int Rate = 44100;
        private const int LowRate = 22050;   // sons graves ou bruités : moitié moins de mémoire
        private const int PadRate = 11025;   // nappes : uniquement des graves
        private static readonly Dictionary<string, AudioClip> Cache = new Dictionary<string, AudioClip>();

        // ------------------------------------------------------------------ cloches

        /// <summary>Clochette de verre ou de métal (fūrin, suzu).</summary>
        public static AudioClip Bell(float f, float seconds = 2.2f) =>
            Partials($"bell_{f}_{seconds}", seconds, new[] { 1f, 2.76f, 5.4f, 8.93f }, new[] { 0.6f, 0.25f, 0.12f, 0.06f }, new[] { 2.2f, 3.5f, 6f, 9f }, f, 0.8f);

        /// <summary>Gong grave, long et chaud (battements lents entre partiels voisins).</summary>
        public static AudioClip Gong(float f = 82f, float seconds = 7f) =>
            Partials($"gong_{f}_{seconds}", seconds, new[] { 1f, 1.006f, 2.02f, 2.73f, 3.52f, 5.1f }, new[] { 0.5f, 0.35f, 0.3f, 0.18f, 0.12f, 0.06f },
                 new[] { 0.45f, 0.5f, 0.8f, 1.1f, 1.6f, 2.5f }, f, 0.9f, attack: 0.02f);

        private static AudioClip Partials(string key, float seconds, float[] ratios, float[] amps, float[] decays, float f, float gain, float attack = 0.004f)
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
            return Store(key, data, Rate);
        }

        // ------------------------------------------------------------------ musique

        /// <summary>Corde pincée façon koto (Karplus-Strong) : attaque nette, extinction douce.</summary>
        public static AudioClip Koto(float f, float seconds = 3.5f)
        {
            string key = $"koto_{f:F2}";
            if (Cache.TryGetValue(key, out var c) && c != null) return c;
            var rnd = new System.Random((int)(f * 100));
            int n = (int)(Rate * seconds);
            int period = Mathf.Max(2, Mathf.RoundToInt(Rate / f));
            var buf = new float[period];
            // Excitation : bruit filtré (pincement près du chevalet = plus brillant)
            float prev = 0f;
            for (int i = 0; i < period; i++) { float x = (float)(rnd.NextDouble() * 2 - 1); prev = Mathf.Lerp(prev, x, 0.55f); buf[i] = prev; }
            var data = new float[n];
            float damping = Mathf.Lerp(0.9985f, 0.996f, Mathf.InverseLerp(150f, 900f, f));
            int idx = 0;
            for (int i = 0; i < n; i++)
            {
                int next = (idx + 1) % period;
                float y = buf[idx];
                buf[idx] = damping * 0.5f * (buf[idx] + buf[next]);
                idx = next;
                float t = i / (float)Rate;
                // Petit « clic » de l'ongle (tsume) au début
                float pick = t < 0.01f ? (float)(rnd.NextDouble() * 2 - 1) * (1f - t / 0.01f) * 0.25f : 0f;
                data[i] = (y + pick) * 0.7f * Mathf.Min(1f, (seconds - t) / 0.3f);
            }
            return Store(key, data, Rate);
        }

        /// <summary>
        /// Nappe tenue, bouclable sans couture : chaque fréquence est arrondie à un nombre entier de périodes
        /// sur la durée de la boucle, et les ondulations (LFO) aussi.
        /// </summary>
        public static AudioClip Pad(string name, float[] freqs, float seconds = 16f, float gain = 0.25f)
        {
            string key = "pad_" + name;
            if (Cache.TryGetValue(key, out var c) && c != null) return c;
            const int rate = PadRate;
            int n = (int)(rate * seconds);
            var data = new float[n];
            var rnd = new System.Random(name.GetHashCode());
            int k3 = freqs.Length;
            // Oscillateurs par récurrence (rotation complexe) : bien moins coûteux qu'un Sin par échantillon
            var cr = new double[k3 * 3]; var ci = new double[k3 * 3]; var zr = new double[k3 * 3]; var zi = new double[k3 * 3];
            for (int k = 0; k < k3; k++)
            {
                double f = System.Math.Round(freqs[k] * seconds) / seconds, f2 = (System.Math.Round(freqs[k] * seconds) + 1) / seconds;
                double[] fs = { f, f2, 2 * f };
                for (int m = 0; m < 3; m++) { int q = k * 3 + m; double w = 2 * System.Math.PI * fs[m] / rate; cr[q] = System.Math.Cos(w); ci[q] = System.Math.Sin(w); zr[q] = 1; zi[q] = 0; }
            }
            var lfo = new float[k3];
            float noise = 0f, breath = 0f;
            for (int i = 0; i < n; i++)
            {
                if ((i & 31) == 0)
                {
                    float t = i / (float)rate;
                    for (int k = 0; k < k3; k++) lfo[k] = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * (k + 1) * t / seconds + k);
                    breath = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 2f * t / seconds);
                }
                float s = 0f;
                for (int k = 0; k < k3; k++)
                {
                    float v = 0f;
                    for (int m = 0; m < 3; m++)
                    {
                        int q = k * 3 + m;
                        double r = zr[q] * cr[q] - zi[q] * ci[q]; zi[q] = zr[q] * ci[q] + zi[q] * cr[q]; zr[q] = r;
                        v += (float)zi[q] * (m == 0 ? 1f : m == 1 ? 0.6f : 0.15f);
                    }
                    s += lfo[k] * v / (k + 1.5f);
                }
                noise = Mathf.Lerp(noise, (float)(rnd.NextDouble() * 2 - 1), 0.09f);   // souffle léger
                data[i] = (s + noise * 0.6f * breath) * gain;
            }
            return Store(key, Seamless(data, rate, 0.6f), rate);
        }

        // ------------------------------------------------------------------ ambiances (boucles)

        /// <summary>Vent : souffle grave et sifflement léger, par rafales lentes. Bouclable.</summary>
        public static AudioClip WindLoop(float seconds = 20f)
        {
            const string key = "wind";
            if (Cache.TryGetValue(key, out var c) && c != null) return c;
            var rnd = new System.Random(11);
            int n = (int)(LowRate * seconds);
            var data = new float[n];
            float low = 0f, mid = 0f, mid2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)LowRate;
                float p = 2f * Mathf.PI * t / seconds;   // périodes entières sur la boucle
                float gust = 0.55f + 0.25f * Mathf.Sin(p * 2f + 0.5f) + 0.15f * Mathf.Sin(p * 5f + 1.3f) + 0.05f * Mathf.Sin(p * 11f);
                float x = (float)(rnd.NextDouble() * 2 - 1);
                low = Mathf.Lerp(low, x, 0.02f + 0.03f * gust);
                mid = Mathf.Lerp(mid, x, 0.12f + 0.1f * gust);
                mid2 = Mathf.Lerp(mid2, mid, 0.3f);
                data[i] = (low * 2.2f + (mid - mid2) * 1.4f * gust * gust) * gust * 0.55f;
            }
            return Store(key, Seamless(data, LowRate, 1.5f), LowRate);
        }

        /// <summary>Clapotis : vagues douces irrégulières sur la rive. Bouclable.</summary>
        public static AudioClip WaterLoop(float seconds = 18f)
        {
            const string key = "water";
            if (Cache.TryGetValue(key, out var c) && c != null) return c;
            var rnd = new System.Random(23);
            int n = (int)(LowRate * seconds);
            var data = new float[n];
            // Instants des vaguelettes
            var laps = new List<(float t, float a, float d)>();
            for (float t = 0.3f; t < seconds - 1f; t += 0.7f + (float)rnd.NextDouble() * 1.4f)
                laps.Add((t, 0.5f + (float)rnd.NextDouble() * 0.5f, 0.35f + (float)rnd.NextDouble() * 0.5f));
            float lp = 0f, lp2 = 0f, hp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)LowRate;
                float env = 0.18f;
                foreach (var l in laps)
                {
                    float dt = t - l.t;
                    if (dt > -0.15f && dt < 2.5f) env += l.a * (dt < 0f ? 1f + dt / 0.15f : Mathf.Exp(-dt / l.d));
                }
                float x = (float)(rnd.NextDouble() * 2 - 1);
                lp = Mathf.Lerp(lp, x, 0.08f);
                lp2 = Mathf.Lerp(lp2, lp, 0.25f);
                hp = Mathf.Lerp(hp, x, 0.5f);
                float bubbles = (hp - lp) * 0.25f * env * env;
                data[i] = (lp2 * 1.6f * env + bubbles) * 0.6f;
            }
            return Store(key, Seamless(data, LowRate, 1f), LowRate);
        }

        /// <summary>Filet d'eau continu (petite cascade) : bruit doux et clapotis rapides. Bouclable.</summary>
        public static AudioClip StreamLoop(float seconds = 8f)
        {
            const string key = "stream";
            if (Cache.TryGetValue(key, out var c) && c != null) return c;
            var rnd = new System.Random(71);
            int n = (int)(LowRate * seconds);
            var data = new float[n];
            float lp = 0f, lp2 = 0f, bub = 0f, bubF = 0f, bubPh = 0f;
            for (int i = 0; i < n; i++)
            {
                float x = (float)(rnd.NextDouble() * 2 - 1);
                lp = Mathf.Lerp(lp, x, 0.35f);
                lp2 = Mathf.Lerp(lp2, lp, 0.5f);
                // Gouttes : petites bulles résonantes, fréquence qui monte
                if (rnd.NextDouble() < 0.0016) { bub = 0.5f + (float)rnd.NextDouble() * 0.5f; bubF = 500f + (float)rnd.NextDouble() * 900f; }
                bubF *= 1.00004f; bubPh += bubF / LowRate; bub *= 0.9985f;
                data[i] = (x - lp2) * 0.35f + lp2 * 0.25f + Mathf.Sin(bubPh * 6.2832f) * bub * 0.12f;
            }
            return Store(key, Seamless(data, LowRate, 0.6f), LowRate);
        }

        /// <summary>Bourdon grave et inquiétant (dans le Kiri). Bouclable.</summary>
        public static AudioClip FogDrone() => Pad("fogdrone", new[] { 55f, 58.3f, 82.4f, 110f }, 14f, 0.3f);

        // ------------------------------------------------------------------ oiseaux

        /// <summary>Uguisu (bouscarle chanteuse) : « hō… hokekyo », emblème du printemps japonais.</summary>
        public static AudioClip Uguisu(int variant)
        {
            string key = "uguisu_" + variant;
            if (Cache.TryGetValue(key, out var c) && c != null) return c;
            var rnd = new System.Random(variant + 5);
            float baseF = 1150f + variant * 60f;
            // (début, durée, fréquence de départ, d'arrivée, volume)
            var notes = new List<(float s, float d, float f0, float f1, float a)>
            {
                (0.00f, 0.95f, baseF, baseF * 1.12f, 0.8f),            // « hōōō » long, montant
                (1.12f, 0.10f, baseF * 2.1f, baseF * 1.9f, 0.7f),     // « ho »
                (1.26f, 0.09f, baseF * 1.75f, baseF * 1.55f, 0.75f),  // « ke »
                (1.40f, 0.30f, baseF * 2.35f, baseF * 1.6f, 0.9f),    // « kyo » qui retombe
            };
            float total = 1.9f;
            int n = (int)(Rate * total);
            var data = new float[n];
            foreach (var no in notes)
            {
                double phase = 0;
                int i0 = (int)(no.s * Rate), len = (int)(no.d * Rate);
                for (int i = 0; i < len && i0 + i < n; i++)
                {
                    float u = i / (float)len;
                    float f = Mathf.Lerp(no.f0, no.f1, u * u) * (1f + 0.012f * Mathf.Sin(2f * Mathf.PI * 7f * i / Rate));
                    phase += 2 * Mathf.PI * f / Rate;
                    float env = Mathf.Sin(Mathf.PI * Mathf.Min(1f, u * 6f) * 0.5f) * Mathf.Pow(1f - u, 0.4f);
                    data[i0 + i] += no.a * env * ((float)System.Math.Sin(phase) + 0.12f * (float)System.Math.Sin(2 * phase));
                }
            }
            return Store(key, Normalize(data, 0.5f), Rate);
        }

        /// <summary>Petits pépiements (mésanges, moineaux) : glissandos aigus rapides.</summary>
        public static AudioClip Chirps(int variant)
        {
            string key = "chirps_" + variant;
            if (Cache.TryGetValue(key, out var c) && c != null) return c;
            var rnd = new System.Random(variant * 31 + 7);
            int count = 3 + rnd.Next(4);
            float total = count * 0.16f + 0.3f;
            int n = (int)(Rate * total);
            var data = new float[n];
            float f0 = 3200f + (float)rnd.NextDouble() * 1800f;
            for (int k = 0; k < count; k++)
            {
                int i0 = (int)((k * 0.13f + (float)rnd.NextDouble() * 0.04f) * Rate);
                int len = (int)((0.05f + (float)rnd.NextDouble() * 0.05f) * Rate);
                float up = (float)rnd.NextDouble() > 0.5f ? 1.35f : 0.75f;
                double phase = 0;
                for (int i = 0; i < len && i0 + i < n; i++)
                {
                    float u = i / (float)len;
                    phase += 2 * Mathf.PI * f0 * Mathf.Lerp(1f, up, u) / Rate;
                    data[i0 + i] += Mathf.Sin(Mathf.PI * u) * (float)System.Math.Sin(phase);
                }
            }
            return Store(key, Normalize(data, 0.35f), Rate);
        }

        // ------------------------------------------------------------------ effets courts

        /// <summary>Bloc de bois (interface) : clic sec et chaud.</summary>
        public static AudioClip WoodBlock(float f = 880f) =>
            Partials($"wood_{f}", 0.25f, new[] { 1f, 1.72f, 2.9f }, new[] { 0.6f, 0.3f, 0.12f }, new[] { 28f, 40f, 60f }, f, 0.7f, attack: 0.001f);

        /// <summary>Flamme qui prend : souffle bruité qui gonfle puis retombe.</summary>
        public static AudioClip Ignite() => Noise("ignite", 0.9f, t => Mathf.Clamp01(t / 0.08f) * Mathf.Exp(-t * 3.5f),
            t => Mathf.Lerp(0.04f, 0.3f, Mathf.Exp(-t * 4f)), 0.8f, crackle: 0.25f);

        /// <summary>Lotus qui s'ouvre : petit « plop » d'eau et ruissellement.</summary>
        public static AudioClip WaterPlop()
        {
            const string key = "plop";
            if (Cache.TryGetValue(key, out var c) && c != null) return c;
            var noise = Noise("plop_n", 0.6f, t => Mathf.Exp(-t * 7f), t => 0.15f, 0.25f);
            var nd = new float[noise.samples]; noise.GetData(nd, 0);
            int n = (int)(LowRate * 0.6f);
            var data = new float[n]; double ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)LowRate;
                ph += 2 * Mathf.PI * Mathf.Lerp(380f, 1100f, Mathf.Clamp01(t / 0.07f)) / LowRate;
                data[i] = (float)System.Math.Sin(ph) * Mathf.Exp(-t * 26f) * 0.7f + (i < nd.Length ? nd[i] : 0f);
            }
            return Store(key, data, LowRate);
        }

        /// <summary>Pierre qui pivote : frottement grave et rugueux.</summary>
        public static AudioClip StoneGrind() => Noise("grind", 0.7f, t => Mathf.Clamp01(t / 0.05f) * Mathf.Clamp01((0.7f - t) / 0.2f),
            t => 0.035f, 1.4f, crackle: 0.6f);

        /// <summary>Papier qui se déchire (sceau brisé).</summary>
        public static AudioClip PaperTear() => Noise("tear", 0.8f, t => Mathf.Clamp01(t / 0.02f) * Mathf.Clamp01((0.8f - t) / 0.3f),
            t => 0.55f, 0.5f, crackle: 0.9f, highpass: true);

        /// <summary>Panneau coulissant (shōji) : frottement du bois dans le rail.</summary>
        public static AudioClip SlideWood() => Noise("slide", 1.4f, t => Mathf.Clamp01(t / 0.15f) * Mathf.Clamp01((1.4f - t) / 0.3f) * (0.7f + 0.3f * Mathf.Sin(t * 37f)),
            t => 0.09f, 0.9f, crackle: 0.3f);

        /// <summary>Éveil d'une rune : grondement grave qui monte.</summary>
        public static AudioClip Boom()
        {
            const string key = "boom";
            if (Cache.TryGetValue(key, out var c) && c != null) return c;
            int n = (int)(LowRate * 3f);
            var data = new float[n]; double ph = 0;
            var rnd = new System.Random(3); float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)LowRate;
                ph += 2 * Mathf.PI * Mathf.Lerp(42f, 58f, t / 3f) / LowRate;
                lp = Mathf.Lerp(lp, (float)(rnd.NextDouble() * 2 - 1), 0.02f);
                float env = Mathf.Clamp01(t / 0.4f) * Mathf.Exp(-t * 1.1f);
                data[i] = ((float)System.Math.Sin(ph) * 0.8f + lp * 2.5f) * env;
            }
            return Store(key, data, LowRate);
        }

        /// <summary>Tornade d'eau : rugissement d'eau tourbillonnante qui enfle (≈ 6 s), sifflement qui tourne.</summary>
        public static AudioClip Vortex()
        {
            const string key = "vortex";
            if (Cache.TryGetValue(key, out var c) && c != null) return c;
            const float len = 6f;
            int n = (int)(LowRate * len);
            var data = new float[n];
            var rnd = new System.Random(41); float lp = 0f, lp2 = 0f, bp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)LowRate;
                float w = (float)(rnd.NextDouble() * 2 - 1);
                float swirl = 0.5f + 0.5f * Mathf.Sin(t * Mathf.Lerp(5f, 11f, t / len));
                lp = Mathf.Lerp(lp, w, 0.03f + 0.05f * swirl);       // grondement de l'eau
                lp2 = Mathf.Lerp(lp2, w, 0.25f + 0.2f * swirl);      // sifflement qui tourne
                bp = lp2 - Mathf.Lerp(bp, lp2, 0.2f);
                float env = Mathf.Clamp01(t / 1.6f) * Mathf.Clamp01((len - t) / 1.2f);
                data[i] = (lp * 2.6f + bp * 0.9f * swirl) * env;
            }
            return Store(key, data, LowRate);
        }

        /// <summary>Grande gerbe : le joueur tombe dans l'eau (choc, puis bulles qui remontent).</summary>
        public static AudioClip BigSplash()
        {
            const string key = "bigsplash";
            if (Cache.TryGetValue(key, out var c) && c != null) return c;
            const float len = 2.4f;
            int n = (int)(LowRate * len);
            var data = new float[n];
            var rnd = new System.Random(5); float lp = 0f, lp2 = 0f; double ph = 0; float bub = 0f, bubF = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)LowRate;
                float w = (float)(rnd.NextDouble() * 2 - 1);
                lp = Mathf.Lerp(lp, w, Mathf.Lerp(0.5f, 0.05f, Mathf.Clamp01(t / 0.6f)));
                lp2 = Mathf.Lerp(lp2, w, 0.02f);
                float crash = Mathf.Exp(-t * 4.5f) * Mathf.Clamp01(t / 0.01f);
                if (t > 0.25f && rnd.NextDouble() < 0.0009) { bub = 0.6f; bubF = 300f + (float)rnd.NextDouble() * 700f; }
                bubF *= 1.00006f; ph += 2 * Mathf.PI * bubF / LowRate; bub *= 0.9988f;
                data[i] = lp * 1.3f * crash + lp2 * 4f * Mathf.Exp(-t * 1.6f) + (float)System.Math.Sin(ph) * bub * 0.25f;
            }
            return Store(key, data, LowRate);
        }

        /// <summary>Sous l'eau : grondement sourd et lent, bulles qui éclosent de temps en temps. Bouclable.</summary>
        public static AudioClip UnderwaterLoop(float seconds = 16f)
        {
            const string key = "underwater";
            if (Cache.TryGetValue(key, out var c) && c != null) return c;
            var rnd = new System.Random(97);
            int n = (int)(LowRate * seconds);
            var data = new float[n];
            float lp = 0f, lp2 = 0f, bub = 0f, bubF = 0f; double ph = 0, hum = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)LowRate;
                float w = (float)(rnd.NextDouble() * 2 - 1);
                lp = Mathf.Lerp(lp, w, 0.012f);
                lp2 = Mathf.Lerp(lp2, lp, 0.1f);
                float swell = 0.65f + 0.35f * Mathf.Sin(t * 0.7f) * Mathf.Sin(t * 0.23f + 1f);
                if (rnd.NextDouble() < 0.00045) { bub = 0.5f + (float)rnd.NextDouble() * 0.5f; bubF = 250f + (float)rnd.NextDouble() * 500f; }
                bubF *= 1.00008f; ph += 2 * Mathf.PI * bubF / LowRate; bub *= 0.9993f;
                hum += 2 * Mathf.PI * 46f / LowRate;
                data[i] = lp2 * 9f * swell + (float)System.Math.Sin(hum) * 0.05f + (float)System.Math.Sin(ph) * bub * 0.16f;
            }
            return Store(key, Seamless(data, LowRate, 1.5f), LowRate);
        }

        /// <summary>Bulles qui remontent en gerbe (retour à la surface).</summary>
        public static AudioClip BubbleRise()
        {
            const string key = "bubblerise";
            if (Cache.TryGetValue(key, out var c) && c != null) return c;
            const float len = 2.2f;
            int n = (int)(LowRate * len);
            var data = new float[n];
            var rnd = new System.Random(77);
            var bubs = new List<(float t0, float f, float a)>();
            for (int k = 0; k < 40; k++) bubs.Add(((float)rnd.NextDouble() * 1.7f, 300f + (float)rnd.NextDouble() * 900f, 0.3f + (float)rnd.NextDouble() * 0.7f));
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)LowRate;
                float v = 0f;
                foreach (var b in bubs)
                {
                    float dt = t - b.t0; if (dt < 0f || dt > 0.12f) continue;
                    v += Mathf.Sin(2f * Mathf.PI * b.f * (1f + dt * 4f) * dt) * Mathf.Exp(-dt * 35f) * b.a;
                }
                lp = Mathf.Lerp(lp, (float)(rnd.NextDouble() * 2 - 1), 0.03f);
                data[i] = v * 0.35f + lp * 1.5f * Mathf.Clamp01(t / 0.3f) * Mathf.Clamp01((len - t) / 0.8f);
            }
            return Store(key, data, LowRate);
        }

        /// <summary>Erreur sur le corail : petit choc sourd et mat.</summary>
        public static AudioClip Thud() =>
            Partials("thud", 0.5f, new[] { 1f, 1.5f, 2.3f }, new[] { 0.7f, 0.25f, 0.1f }, new[] { 14f, 20f, 30f }, 130f, 0.8f, attack: 0.002f);

        /// <summary>Porte de pierre qui s'enfonce : grondement sourd (≈ 5 s) et frottement granuleux, choc final.</summary>
        public static AudioClip DoorRumble()
        {
            const string key = "doorrumble";
            if (Cache.TryGetValue(key, out var c) && c != null) return c;
            const float len = 5.2f;
            int n = (int)(LowRate * len);
            var data = new float[n]; double ph = 0, ph2 = 0;
            var rnd = new System.Random(11); float lp = 0f, lp2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)LowRate;
                ph += 2 * Mathf.PI * (34f + 3f * Mathf.Sin(t * 1.7f)) / LowRate;
                ph2 += 2 * Mathf.PI * 51f / LowRate;
                float w = (float)(rnd.NextDouble() * 2 - 1);
                lp = Mathf.Lerp(lp, w, 0.015f);          // grondement (bruit très filtré)
                lp2 = Mathf.Lerp(lp2, w, 0.12f);         // frottement de la pierre
                float body = Mathf.Clamp01(t / 0.35f) * Mathf.Clamp01((4.6f - t) / 0.8f);
                float grit = body * (0.55f + 0.45f * Mathf.PerlinNoise(t * 9f, 0.5f));
                float thud = t > 4.5f ? Mathf.Exp(-(t - 4.5f) * 6f) : 0f;   // la porte touche le fond
                data[i] = ((float)System.Math.Sin(ph) * 0.55f + (float)System.Math.Sin(ph2) * 0.2f + lp * 3.2f) * body
                          + lp2 * 0.45f * grit + ((float)System.Math.Sin(ph * 1.4f) * 0.9f + lp * 3f) * thud;
            }
            return Store(key, data, LowRate);
        }

        /// <summary>Ronflement de l'ours (boucle de 4 s) : inspiration râpeuse, expiration soufflée.</summary>
        public static AudioClip Snore()
        {
            const string key = "snore";
            if (Cache.TryGetValue(key, out var c) && c != null) return c;
            const float T = 4f;
            int n = (int)(LowRate * T);
            var data = new float[n]; double ph = 0;
            var rnd = new System.Random(11); float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)LowRate;
                float inhale = t < 1.7f ? Mathf.Sin(Mathf.PI * t / 1.7f) : 0f;
                float exhale = t > 2.0f && t < 3.6f ? 0.45f * Mathf.Sin(Mathf.PI * (t - 2.0f) / 1.6f) : 0f;
                lp = Mathf.Lerp(lp, (float)(rnd.NextDouble() * 2 - 1), inhale > 0f ? 0.05f : 0.12f);
                ph += 2 * Mathf.PI * (38f + 6f * inhale) / LowRate;
                // Râle : le souffle est modulé par une vibration grave (le voile du palais)
                float rattle = 0.55f + 0.45f * (float)System.Math.Sin(ph);
                data[i] = (lp * 3.2f * rattle * inhale + lp * 1.4f * exhale) * 0.5f;
            }
            return Store(key, data, LowRate);
        }

        /// <summary>Grognement de l'ours (2,2 s) : grondement rauque qui enfle puis retombe.</summary>
        public static AudioClip Growl()
        {
            const string key = "growl";
            if (Cache.TryGetValue(key, out var c) && c != null) return c;
            const float T = 2.2f;
            int n = (int)(LowRate * T);
            var data = new float[n]; double ph = 0, ph2 = 0;
            var rnd = new System.Random(5); float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)LowRate;
                float env = Mathf.Clamp01(t / 0.25f) * Mathf.Clamp01((T - t) / 0.8f);
                ph += 2 * Mathf.PI * Mathf.Lerp(95f, 70f, t / T) / LowRate;
                ph2 += 2 * Mathf.PI * 31f / LowRate;                       // roulement de gorge
                lp = Mathf.Lerp(lp, (float)(rnd.NextDouble() * 2 - 1), 0.08f);
                float roll = 0.5f + 0.5f * (float)System.Math.Sin(ph2);
                float saw = (float)((ph / (2 * System.Math.PI)) % 1.0) * 2f - 1f;
                data[i] = (saw * 0.35f + lp * 1.6f) * roll * env * 0.6f;
            }
            return Store(key, data, LowRate);
        }

        private static AudioClip Noise(string key, float seconds, System.Func<float, float> env, System.Func<float, float> cutoff, float gain,
            float crackle = 0f, bool highpass = false)
        {
            if (Cache.TryGetValue(key, out var c) && c != null) return c;
            var rnd = new System.Random(key.GetHashCode());
            int n = (int)(LowRate * seconds);
            var data = new float[n];
            float lp = 0f, crack = 1f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)LowRate;
                float x = (float)(rnd.NextDouble() * 2 - 1);
                lp = Mathf.Lerp(lp, x, cutoff(t));
                if (crackle > 0f && rnd.NextDouble() < 0.004) crack = 1f + crackle * 3f * (float)rnd.NextDouble();
                crack = Mathf.Lerp(crack, 1f, 0.01f);
                float s = highpass ? x - lp : lp * (1f / Mathf.Sqrt(Mathf.Max(0.01f, cutoff(t))));
                data[i] = s * env(t) * gain * crack * 0.5f;
            }
            return Store(key, data, LowRate);
        }

        // ------------------------------------------------------------------ utilitaires

        /// <summary>Fond enchaîné : la fin de la boucle est mêlée à son début (raccord sans clic).</summary>
        private static float[] Seamless(float[] data, int rate, float fadeSeconds)
        {
            int f = Mathf.Min((int)(fadeSeconds * rate), data.Length / 3);
            int n = data.Length - f;
            var outp = new float[n];
            System.Array.Copy(data, outp, n);
            for (int i = 0; i < f; i++)
            {
                float a = i / (float)f;
                outp[i] = data[i] * a + data[n + i] * (1f - a);
            }
            return outp;
        }

        private static float[] Normalize(float[] data, float peak)
        {
            float m = 1e-5f;
            foreach (var v in data) m = Mathf.Max(m, Mathf.Abs(v));
            for (int i = 0; i < data.Length; i++) data[i] *= peak / m;
            return data;
        }

        private static AudioClip Store(string key, float[] data, int rate)
        {
            // Jamais de saturation : on ramène la crête sous 0,95 si besoin
            float peak = 0f;
            foreach (var v in data) peak = Mathf.Max(peak, Mathf.Abs(v));
            if (peak > 0.95f) for (int i = 0; i < data.Length; i++) data[i] *= 0.9f / peak;
            var clip = AudioClip.Create(key, data.Length, 1, rate, false);
            clip.SetData(data, 0);
            Cache[key] = clip;
            return clip;
        }
    }
}
