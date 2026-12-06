// Musique du menu principal : « Journey » de Tenno (Tenno Music), utilisée avec l'accord
// écrit de l'artiste (mail du 2 décembre 2026, jeu non commercial). Voir CREDITS.md.
// Règle l'import pour le WebGL (Vorbis, 32 kHz, compressé en mémoire), assigne le morceau à MainMenu.menuMusic
// dans la scène Island et supprime l'ancien morceau du menu (pack Freescape), devenu inutile.
// Usage : unity command script run --file AgentScripts/ImportMenuMusic.cs --entry ImportMenuMusic.Run
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ImportMenuMusic
{
    public const string Path = "Assets/_Project/Audio/Music/Tenno_Journey.mp3";

    public static string Run()
    {
        string log = "";
        if (AssetDatabase.IsValidFolder("Assets/Freescape_MusicPack"))
            log += AssetDatabase.DeleteAsset("Assets/Freescape_MusicPack") ? "Freescape supprimé, " : "Freescape non supprimé, ";
        AssetDatabase.ImportAsset(Path, ImportAssetOptions.ForceSynchronousImport);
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
        log += $"{clip.name} : {clip.length:F1} s, {clip.channels} canaux, {clip.frequency} Hz";

        // Assignation dans la scène (BuildNarrative fait de même lors d'une reconstruction complète).
        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Island.unity", OpenSceneMode.Single);
        var mm = Object.FindFirstObjectByType<KiriNoShima.UI.MainMenu>(FindObjectsInactive.Include);
        if (mm == null) return log + " | MainMenu introuvable";
        var so = new SerializedObject(mm);
        so.FindProperty("menuMusic").objectReferenceValue = clip;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return log + " | assigné à MainMenu.menuMusic, scène enregistrée";
    }
}
