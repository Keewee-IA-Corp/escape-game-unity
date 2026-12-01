using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using KiriNoShima.Audio;
using UnityEngine;

/// <summary>
/// Contrôle des sons synthétisés sans les écouter : durée de calcul, crête, niveau RMS ;
/// export WAV dans Builds/AudioPreview/ pour une écoute humaine.
/// </summary>
public static class AudioReport
{
    public static string Synth()
    {
        var items = new List<(string, Func<AudioClip>)>
        {
            ("koto_re4", () => SynthAudio.Koto(293.66f)), ("koto_re3", () => SynthAudio.Koto(146.83f)), ("koto_la4", () => SynthAudio.Koto(440f)),
            ("pad_in", () => SynthAudio.Pad("in", new[] { 73.42f, 110f, 146.83f, 116.54f })), ("vent", () => SynthAudio.WindLoop()),
            ("eau", () => SynthAudio.WaterLoop()), ("bourdon", () => SynthAudio.FogDrone()), ("uguisu", () => SynthAudio.Uguisu(0)),
            ("pepiements", () => SynthAudio.Chirps(1)), ("bloc_bois", () => SynthAudio.WoodBlock()), ("flamme", () => SynthAudio.Ignite()),
            ("lotus", () => SynthAudio.WaterPlop()), ("pierre", () => SynthAudio.StoneGrind()), ("papier", () => SynthAudio.PaperTear()),
            ("shoji", () => SynthAudio.SlideWood()), ("rune", () => SynthAudio.Boom()), ("gong", () => SynthAudio.Gong()),
        };
        var dir = Path.GetFullPath("Builds/AudioPreview");
        Directory.CreateDirectory(dir);
        var sb = new StringBuilder();
        double total = 0;
        foreach (var (name, make) in items)
        {
            var sw = Stopwatch.StartNew();
            var clip = make();
            sw.Stop(); total += sw.Elapsed.TotalMilliseconds;
            var d = new float[clip.samples * clip.channels]; clip.GetData(d, 0);
            float peak = 0f; double sum = 0;
            foreach (var v in d) { peak = Mathf.Max(peak, Mathf.Abs(v)); sum += v * v; }
            float rms = (float)Math.Sqrt(sum / d.Length);
            // Raccord de boucle : écart entre la dernière et la première valeur
            float seam = Mathf.Abs(d[d.Length - 1] - d[0]);
            sb.AppendLine($"{name,-11} {clip.length,5:F1}s {clip.frequency}Hz  calcul {sw.Elapsed.TotalMilliseconds,6:F0} ms  crête {peak:F2}  rms {rms:F3}  raccord {seam:F3}");
            Wav(Path.Combine(dir, name + ".wav"), d, clip.frequency);
        }
        sb.AppendLine($"total {total:F0} ms (éditeur, Mono) → {dir}");
        return sb.ToString();
    }

    static void Wav(string path, float[] data, int rate)
    {
        using var w = new BinaryWriter(File.Create(path));
        int bytes = data.Length * 2;
        w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytes); w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
        w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
        w.Write(Encoding.ASCII.GetBytes("data")); w.Write(bytes);
        foreach (var v in data) w.Write((short)(Mathf.Clamp(v, -1f, 1f) * 32767));
    }
}
