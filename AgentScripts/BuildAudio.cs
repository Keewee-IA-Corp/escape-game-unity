using System;
using System.Linq;
using KiriNoShima.Audio;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Phase 9 : son. Idempotent (à lancer après BuildNarrative).
/// - réglages d'import des sons Kenney (mono, Vorbis, décompressés au chargement : courts et nombreux) ;
/// - bibliothèque AudioLibrary ;
/// - Island : Systems/Audio (AudioManager, ambiance, musique, effets) + bruits de pas sur le joueur ;
/// - Ending : AudioManager + musique en mode « fin ».
/// (Ajoute aussi le PerformanceTuner sur Systems, phase 10.)
/// </summary>
public static class BuildAudio
{
    const string Dir = "Assets/_Project/Audio/Kenney";
    const string LibPath = "Assets/_Project/Data/AudioLibrary.asset";

    public static string All()
    {
        AssetDatabase.Refresh();
        int n = ImportSettings();
        var lib = Library();

        var island = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Island.unity", OpenSceneMode.Single);
        var systems = GameObject.Find("Systems");
        var old = systems.transform.Find("Audio"); if (old) Object.DestroyImmediate(old.gameObject);
        var audio = new GameObject("Audio"); audio.transform.SetParent(systems.transform, false);
        Set(audio.AddComponent<AudioManager>(), "library", lib);
        audio.AddComponent<AmbienceController>();
        audio.AddComponent<MusicDirector>();
        audio.AddComponent<SfxDirector>();
        // Phase 10 : qualité adaptée à l'appareil
        if (systems.GetComponent<KiriNoShima.Core.PerformanceTuner>() == null) systems.AddComponent<KiriNoShima.Core.PerformanceTuner>();
        var player = GameObject.Find("Player");
        if (player.GetComponent<Footsteps>() == null) player.AddComponent<Footsteps>();
        EditorSceneManager.MarkSceneDirty(island);
        EditorSceneManager.SaveScene(island);

        var ending = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ending.unity", OpenSceneMode.Single);
        var oldE = GameObject.Find("Audio"); if (oldE) Object.DestroyImmediate(oldE);
        var ea = new GameObject("Audio");
        Set(ea.AddComponent<AudioManager>(), "library", lib);
        var music = ea.AddComponent<MusicDirector>();
        var so = new SerializedObject(music); so.FindProperty("endingMode").boolValue = true; so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(ending);
        EditorSceneManager.SaveScene(ending);

        EditorSceneManager.OpenScene("Assets/_Project/Scenes/Island.unity", OpenSceneMode.Single);
        AssetDatabase.SaveAssets();
        return $"{n} sons importés, bibliothèque, Systems/Audio (gestion, ambiance, musique, effets), pas du joueur, musique de fin";
    }

    static int ImportSettings()
    {
        var guids = AssetDatabase.FindAssets("t:AudioClip", new[] { Dir });
        foreach (var g in guids)
        {
            var path = AssetDatabase.GUIDToAssetPath(g);
            var imp = (AudioImporter)AssetImporter.GetAtPath(path);
            imp.forceToMono = true;
            imp.loadInBackground = false;
            var s = imp.defaultSampleSettings;
            s.loadType = AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.6f;
            s.sampleRateSetting = AudioSampleRateSetting.OptimizeSampleRate;
            s.preloadAudioData = true;
            imp.defaultSampleSettings = s;
            imp.SaveAndReimport();
        }
        return guids.Length;
    }

    static AudioLibrary Library()
    {
        var lib = AssetDatabase.LoadAssetAtPath<AudioLibrary>(LibPath);
        if (lib == null) { lib = ScriptableObject.CreateInstance<AudioLibrary>(); AssetDatabase.CreateAsset(lib, LibPath); }
        lib.stepWood = Clips("footstep_wood_");
        lib.stepGrass = Clips("footstep_grass_");
        lib.stepStone = Clips("footstep_concrete_");
        lib.stepTatami = Clips("footstep_carpet_");
        lib.bookOpen = Clips("bookOpen")[0];
        lib.bookClose = Clips("bookClose")[0];
        lib.bookFlip = Clips("bookFlip");
        lib.cloth = Clips("cloth");
        lib.creak = Clips("creak");
        lib.plank = Clips("impactPlank_");
        lib.stone = Clips("impactMining_");
        EditorUtility.SetDirty(lib);
        return lib;
    }

    static AudioClip[] Clips(string prefix)
    {
        var clips = AssetDatabase.FindAssets(prefix + " t:AudioClip", new[] { Dir })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => System.IO.Path.GetFileName(p).StartsWith(prefix))
            .OrderBy(p => p)
            .Select(AssetDatabase.LoadAssetAtPath<AudioClip>).ToArray();
        if (clips.Length == 0) throw new Exception("Aucun son pour " + prefix);
        return clips;
    }

    static void Set(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(field) ?? throw new Exception($"Champ introuvable : {target.GetType().Name}.{field}");
        p.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
