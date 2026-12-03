// Musique du menu principal : « Enchantment of Strings » du pack Freescape // Free Music Pack
// (Daniel Carl, Unity Asset Store, licence standard de l'Asset Store).
// Supprime les morceaux non utilisés du pack, règle l'import pour le WebGL (Vorbis, 32 kHz, compressé en mémoire).
// Usage : unity command script run --file AgentScripts/ImportMenuMusic.cs --entry ImportMenuMusic.Run
using UnityEditor;
using UnityEngine;

public static class ImportMenuMusic
{
    public const string Path = "Assets/Freescape_MusicPack/Music/Enchantment of Strings.wav";

    public static string Run()
    {
        string log = "";
        foreach (var n in new[] { "Ancient Chimes", "Brick_Song", "Hand Bells" })
            log += n + (AssetDatabase.DeleteAsset("Assets/Freescape_MusicPack/Music/" + n + ".wav") ? " supprimé, " : " absent, ");
        var ai = (AudioImporter)AssetImporter.GetAtPath(Path);
        var s = ai.defaultSampleSettings;
        s.loadType = AudioClipLoadType.CompressedInMemory;
        s.compressionFormat = AudioCompressionFormat.Vorbis;
        s.quality = 0.45f;
        s.sampleRateSetting = AudioSampleRateSetting.OverrideSampleRate;
        s.sampleRateOverride = 32000;
        s.preloadAudioData = true;
        ai.defaultSampleSettings = s;
        ai.loadInBackground = true;
        ai.SaveAndReimport();
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Path);
        return log + $"{clip.name} : {clip.length:F1} s, {clip.channels} canaux, {clip.frequency} Hz";
    }
}
