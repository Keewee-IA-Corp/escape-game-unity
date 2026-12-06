// Mesure le silence au début et à la fin du morceau du menu (raccord de la boucle).
// Usage : unity command script run --file AgentScripts/MusicEdges.cs --entry MusicEdges.Run
using UnityEditor;
using UnityEngine;

public static class MusicEdges
{
    public static string Run()
    {
        // GetData exige un clip décompressé : bascule temporaire en DecompressOnLoad, puis retour au réglage WebGL.
        var ai = (AudioImporter)AssetImporter.GetAtPath(ImportMenuMusicPath);
        var s = ai.defaultSampleSettings; var keep = s.loadType;
        s.loadType = AudioClipLoadType.DecompressOnLoad; ai.defaultSampleSettings = s; ai.loadInBackground = false; ai.SaveAndReimport();
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(ImportMenuMusicPath);
        clip.LoadAudioData();
        var d = new float[clip.samples * clip.channels];
        for (int w = 0; w < 100 && clip.loadState == AudioDataLoadState.Loading; w++) System.Threading.Thread.Sleep(50);
        bool ok = clip.GetData(d, 0);
        s.loadType = keep; ai.defaultSampleSettings = s; ai.loadInBackground = true; ai.SaveAndReimport();
        if (!ok) return "GetData impossible";
        const float th = 0.01f; int first = -1, last = -1; float peak = 0;
        for (int i = 0; i < d.Length; i++) { float a = Mathf.Abs(d[i]); if (a > peak) peak = a; if (a > th) { if (first < 0) first = i; last = i; } }
        float sr = clip.frequency * clip.channels;
        return $"durée {clip.length:F2} s, crête {peak:F2}, son à partir de {first / sr:F2} s, jusqu'à {last / sr:F2} s (silence final {(d.Length - last) / sr:F2} s)";
    }
    const string ImportMenuMusicPath = "Assets/_Project/Audio/Music/Tenno_Journey.mp3";
}
