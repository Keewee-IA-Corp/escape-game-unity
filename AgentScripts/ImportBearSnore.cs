// Ronflement de l'ours (son ElevenLabs fourni par l'utilisateur) : réglages d'import WebGL et branchement sur l'ours.
// unity command script run --file AgentScripts/ImportBearSnore.cs --entry ImportBearSnore.All
using KiriNoShima.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ImportBearSnore
{
    public const string Path = "Assets/_Project/Audio/SFX/BearSnore.mp3";

    public static string All()
    {
        AssetDatabase.ImportAsset(Path, ImportAssetOptions.ForceSynchronousImport);
        var imp = (AudioImporter)AssetImporter.GetAtPath(Path);
        imp.forceToMono = true; imp.loadInBackground = true;
        var s = imp.defaultSampleSettings;
        s.loadType = AudioClipLoadType.CompressedInMemory;
        s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = 0.6f;
        s.sampleRateSetting = AudioSampleRateSetting.OverrideSampleRate; s.sampleRateOverride = 22050;
        imp.defaultSampleSettings = s;
        imp.SaveAndReimport();
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Path);
        var bear = Object.FindAnyObjectByType<BearController>(FindObjectsInactive.Include);
        if (bear == null) return "ours introuvable";
        var so = new SerializedObject(bear);
        so.FindProperty("snoreClip").objectReferenceValue = clip;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(bear.gameObject.scene);
        EditorSceneManager.SaveScene(bear.gameObject.scene);
        return $"clip {clip.length:F1} s, {clip.channels} canal(aux), {clip.frequency} Hz → ours branché";
    }
}
