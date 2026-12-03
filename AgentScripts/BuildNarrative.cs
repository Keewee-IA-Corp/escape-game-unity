using System;
using System.Collections.Generic;
using System.Linq;
using KiriNoShima.Interaction;
using KiriNoShima.Narrative;
using KiriNoShima.Puzzles;
using KiriNoShima.UI;
using KiriNoShima.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Phase 8 : narration et interface. Idempotent (à lancer après BuildHouse).
/// - asset DialogueData (répliques de Sora) ; indices de PuzzleConfig en clés de localisation ;
/// - objet « Narrative » (dialogues, indices, sauvegarde, prologue, mode Défi) et « Menus » (menu principal, pause, carnet) ;
/// - textes de la scène (titres, descriptions, verbes) remplacés par des clés de localisation.
/// </summary>
public static class BuildNarrative
{
    const string DialoguePath = "Assets/_Project/Data/DialogueData.asset";

    // Anciens textes français enregistrés dans la scène → clés de Localization.tsv
    static readonly Dictionary<string, string> TextToKey = new Dictionary<string, string>
    {
        { "Examiner", "prompt.examine" }, { "Ouvrir", "prompt.open" },
        { "Plaque de pierre", "insp.plate.title" }, { "Rouleau (makimono)", "insp.scroll.title" },
        { "Estampe usée", "insp.print.title" }, { "Paravent (byōbu)", "insp.screen.title" },
        { "Calligraphie (kakejiku)", "insp.kakejiku.title" },
    };
    static readonly Dictionary<string, string> TitleToDesc = new Dictionary<string, string>
    {
        { "insp.print.title", "insp.print.desc" }, { "insp.kakejiku.title", "insp.kakejiku.desc" },
        { "insp.screen.title", "insp.screen.desc" }, { "insp.plate.title", "" }, { "insp.scroll.title", "" },
    };

    public static string All()
    {
        AssetDatabase.Refresh();
        var log = new List<string>();

        // Dialogues
        var data = AssetDatabase.LoadAssetAtPath<DialogueData>(DialoguePath);
        if (data == null) { data = ScriptableObject.CreateInstance<DialogueData>(); AssetDatabase.CreateAsset(data, DialoguePath); }
        data.sequences = DialogueData.Defaults();
        EditorUtility.SetDirty(data);
        log.Add($"{data.sequences.Length} séquences de dialogue");

        // Indices : clés de localisation
        var config = AssetDatabase.LoadAssetAtPath<PuzzleConfig>("Assets/_Project/Data/PuzzleConfig.asset");
        config.hints = HintSet.Defaults();
        EditorUtility.SetDirty(config);

        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Island.unity", OpenSceneMode.Single);

        // Textes de la scène → clés
        int migrated = 0;
        foreach (var io in Object.FindObjectsByType<InspectableObject>(FindObjectsInactive.Include))
        {
            var so = new SerializedObject(io);
            migrated += Migrate(so.FindProperty("verb"));
            migrated += Migrate(so.FindProperty("title"));
            var title = so.FindProperty("title").stringValue;
            if (TitleToDesc.TryGetValue(title, out var desc)) { so.FindProperty("description").stringValue = desc; migrated++; }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        foreach (var it in Object.FindObjectsByType<Interactable>(FindObjectsInactive.Include))
        {
            var so = new SerializedObject(it);
            migrated += Migrate(so.FindProperty("verb"));
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        log.Add($"{migrated} textes de scène en clés");

        // Systèmes narratifs
        var systems = GameObject.Find("Systems");
        foreach (var n in new[] { "Narrative", "Menus" })
        {
            var old = systems.transform.Find(n);
            if (old != null) Object.DestroyImmediate(old.gameObject);
        }
        var narrative = new GameObject("Narrative"); narrative.transform.SetParent(systems.transform, false);
        var dm = narrative.AddComponent<DialogueManager>(); Set(dm, "data", data);
        var hints = narrative.AddComponent<HintSystem>();
        var runes = Object.FindObjectsByType<RuneStone>();
        var anchors = new Transform[4];
        foreach (var r in runes) anchors[(int)r.Element] = r.transform;
        if (anchors.Any(a => a == null)) throw new Exception("Pierre runique manquante pour le système d'indices");
        SetArray(hints, "zoneAnchors", anchors);
        narrative.AddComponent<SaveManager>();
        narrative.AddComponent<Prologue>();
        narrative.AddComponent<ChallengeTimer>();

        var menus = new GameObject("Menus"); menus.transform.SetParent(systems.transform, false);
        menus.AddComponent<Notebook>();
        menus.AddComponent<PauseMenu>();
        // Musique du menu : « Enchantment of Strings » (Freescape // Free Music Pack, Daniel Carl, Asset Store).
        // Si le fichier manque, le menu joue le thème composé par code (MenuTheme).
        var mm = menus.AddComponent<MainMenu>();
        var mso = new SerializedObject(mm);
        mso.FindProperty("menuMusic").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Freescape_MusicPack/Music/Enchantment of Strings.wav");
        mso.ApplyModifiedPropertiesWithoutUndo();
        log.Add("Narrative (dialogues, indices, sauvegarde, prologue, défi) + Menus (principal, pause, carnet)");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return string.Join(" | ", log);
    }

    static int Migrate(SerializedProperty p)
    {
        if (p == null || !TextToKey.TryGetValue(p.stringValue, out var key)) return 0;
        p.stringValue = key;
        return 1;
    }

    static void Set(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(field) ?? throw new Exception($"Champ introuvable : {target.GetType().Name}.{field}");
        p.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetArray<T>(Object target, string field, T[] values) where T : Object
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(field) ?? throw new Exception($"Champ introuvable : {target.GetType().Name}.{field}");
        p.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
