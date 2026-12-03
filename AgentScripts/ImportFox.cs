// Intégration du package « Toon Fox » (Asset Store, licence standard de l'Asset Store), importé par l'utilisateur.
// - Supprime ce qui ne sert pas au jeu (scène de démo, prefab et contrôleur d'origine, animations inutiles).
// - Adapte les textures au WebGL (1024/512 px, Crunch) et compresse le maillage ; fichiers d'origine non modifiés.
// - Crée dans Assets/_Project/Art/Generated/Fox : un matériau URP Lit (copie, l'original est en Standard)
//   et un contrôleur d'animation propre au jeu (Idle, Walk, Run, Sit, SitIdle, SitBreak, StandUp), piloté par CrossFade
//   depuis World/FoxController.cs. Les clips « InPlace » sont utilisés : c'est le script qui déplace le renard.
// Usage : unity command script run --file AgentScripts/ImportFox.cs --entry ImportFox.Run
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class ImportFox
{
    const string Root = "Assets/Fox";
    const string Out = "Assets/_Project/Art/Generated/Fox";
    // nom du fichier (sans « Fox_ ») → nom de l'état dans le contrôleur du jeu
    static readonly (string file, string state)[] Clips =
    {
        ("Idle", "Idle"), ("Walk_InPlace", "Walk"), ("Run_InPlace", "Run"),
        ("Sit1", "Sit"), ("Sit2_Idle", "SitIdle"), ("Sit_Idle_Break", "SitBreak"), ("Sit3_StandUp", "StandUp"),
    };

    public static string Run()
    {
        var log = new List<string>();

        // 1. Ménage
        var del = new List<string> { Root + "/Scenes", Root + "/Prefabs", Root + "/Animations/Fox_ Animator_Controller.controller" };
        var keep = new HashSet<string>(Clips.Select(c => "Fox_" + c.file));
        foreach (var f in System.IO.Directory.GetFiles(Root + "/Animations", "*.fbx"))
            if (!keep.Contains(System.IO.Path.GetFileNameWithoutExtension(f))) del.Add(f.Replace(System.IO.Path.DirectorySeparatorChar, '/'));
        var existing = del.Where(p => AssetDatabase.LoadMainAssetAtPath(p) != null || AssetDatabase.IsValidFolder(p)).ToArray();
        var failed = new List<string>();
        AssetDatabase.DeleteAssets(existing, failed);
        log.Add($"supprimés : {existing.Length - failed.Count}");

        // 2. Textures : couleur 1024 px, normale et AO 512 px, Crunch
        foreach (var (t, size) in new[] { ("BC", 1024), ("Normal", 512), ("AO", 512) })
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath($"{Root}/Textures/T_Fox_{t}.png");
            ti.maxTextureSize = size;
            ti.textureCompression = TextureImporterCompression.Compressed;
            ti.crunchedCompression = true; ti.compressionQuality = 60;
            if (t == "Normal") ti.textureType = TextureImporterType.NormalMap;
            if (t == "AO") ti.sRGBTexture = false;
            ti.SaveAndReimport();
        }

        // 3. Modèle et clips : compression
        var mi = (ModelImporter)AssetImporter.GetAtPath(Root + "/FBXs/Fox.fbx");
        mi.meshCompression = ModelImporterMeshCompression.Medium; mi.isReadable = false;
        mi.SaveAndReimport();
        foreach (var (file, _) in Clips)
        {
            var ai = (ModelImporter)AssetImporter.GetAtPath($"{Root}/Animations/Fox_{file}.fbx");
            ai.animationCompression = ModelImporterAnimationCompression.Optimal;
            ai.SaveAndReimport();
        }

        // 4. Matériau URP (copie)
        if (!AssetDatabase.IsValidFolder(Out)) AssetDatabase.CreateFolder("Assets/_Project/Art/Generated", "Fox");
        string mp = Out + "/M_Fox.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(mp);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, mp); }
        Texture2D T(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Textures/T_Fox_{n}.png");
        m.SetTexture("_BaseMap", T("BC")); m.SetColor("_BaseColor", Color.white);
        m.SetTexture("_BumpMap", T("Normal")); m.EnableKeyword("_NORMALMAP");
        m.SetTexture("_OcclusionMap", T("AO")); m.EnableKeyword("_OCCLUSIONMAP");
        m.SetFloat("_Smoothness", 0.12f); m.SetFloat("_Metallic", 0f);
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);

        // 5. Contrôleur d'animation du jeu
        string cp = Out + "/AC_Fox.controller";
        AssetDatabase.DeleteAsset(cp);
        var ac = AnimatorController.CreateAnimatorControllerAtPath(cp);
        var sm = ac.layers[0].stateMachine;
        foreach (var (file, state) in Clips)
        {
            var clip = AssetDatabase.LoadAllAssetsAtPath($"{Root}/Animations/Fox_{file}.fbx").OfType<AnimationClip>().First(c => c.name == "Fox_" + file);
            var st = sm.AddState(state);
            st.motion = clip;
            if (state == "Idle") sm.defaultState = st;
        }
        AssetDatabase.SaveAssets();
        log.Add("matériau URP et contrôleur créés");
        return string.Join(" ; ", log);
    }
}
