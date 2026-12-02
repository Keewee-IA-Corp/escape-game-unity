// Intégration du package « FREE Stylized Bear - RPG Forest Animal » (Blink, Asset Store, licence standard).
// - Supprime ce qui ne sert pas au jeu (scène de démo, script et post-traitement de démo, icône, animations inutiles).
// - Adapte les textures au WebGL (1024 px max, compression) ; les fichiers d'origine ne sont pas modifiés.
// - Crée dans Assets/_Project/Art/Generated/Bear : un matériau URP Lit (copie, le matériau d'origine est en Standard)
//   et un contrôleur d'animation propre au jeu (Sleep, Sit, Idle, Walk, Buff), piloté par CrossFade depuis BearController.
// Usage : unity command script run --file AgentScripts/ImportBear.cs --entry ImportBear.Run
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class ImportBear
{
    const string Root = "Assets/Blink/Art/Animals/Stylized";
    const string Bear = Root + "/Bear";
    const string Out = "Assets/_Project/Art/Generated/Bear";
    static readonly string[] KeepClips = { "Sleep", "Sit", "Idle", "WalkForward", "Buff" };

    public static string Run()
    {
        var log = new System.Collections.Generic.List<string>();

        // 1. Ménage
        var del = new System.Collections.Generic.List<string> { Root + "/Demo_Animals", Bear + "/Bear_Icons" };
        foreach (var f in System.IO.Directory.GetFiles(Bear + "/Bear_Animations", "*.fbx"))
        {
            string n = System.IO.Path.GetFileNameWithoutExtension(f).Replace("Bear_", "");
            if (!KeepClips.Contains(n)) del.Add(f.Replace('\\', '/'));
        }
        var failed = new System.Collections.Generic.List<string>();
        AssetDatabase.DeleteAssets(del.Where(p => AssetDatabase.LoadMainAssetAtPath(p) != null || AssetDatabase.IsValidFolder(p)).ToArray(), failed);
        log.Add($"supprimés : {del.Count - failed.Count}");

        // 2. Textures : 1024 px (AO et émission 512), compression
        foreach (var (t, size) in new[] { ("Albedo4", 1024), ("Normal", 1024), ("AO", 512), ("Emissive", 512) })
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath($"{Bear}/Bear_Textures/Stylized_Bear_{t}.png");
            ti.maxTextureSize = size;
            ti.textureCompression = TextureImporterCompression.Compressed;
            ti.crunchedCompression = true; ti.compressionQuality = 60;
            if (t == "AO") ti.sRGBTexture = false;
            ti.SaveAndReimport();
        }

        // 3. Modèle : compression du maillage, pas de lecture CPU
        var mi = (ModelImporter)AssetImporter.GetAtPath(Bear + "/Bear_Meshes/Bear.fbx");
        mi.meshCompression = ModelImporterMeshCompression.Medium; mi.isReadable = false;
        mi.SaveAndReimport();
        foreach (var n in KeepClips)
        {
            var ai = (ModelImporter)AssetImporter.GetAtPath($"{Bear}/Bear_Animations/Bear_{n}.fbx");
            ai.animationCompression = ModelImporterAnimationCompression.Optimal;
            ai.SaveAndReimport();
        }

        // 4. Matériau URP (copie)
        if (!AssetDatabase.IsValidFolder(Out)) AssetDatabase.CreateFolder("Assets/_Project/Art/Generated", "Bear");
        string mp = Out + "/M_Bear.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(mp);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, mp); }
        Texture2D T(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Bear}/Bear_Textures/Stylized_Bear_{n}.png");
        m.SetTexture("_BaseMap", T("Albedo4")); m.SetColor("_BaseColor", Color.white);
        m.SetTexture("_BumpMap", T("Normal")); m.EnableKeyword("_NORMALMAP");
        m.SetTexture("_OcclusionMap", T("AO")); m.EnableKeyword("_OCCLUSIONMAP");
        m.SetTexture("_EmissionMap", T("Emissive")); m.SetColor("_EmissionColor", Color.white); m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;   // voir NOTES : sinon _EMISSION est retiré
        m.SetFloat("_Smoothness", 0.15f); m.SetFloat("_Metallic", 0f);
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);

        // 5. Contrôleur d'animation du jeu
        string cp = Out + "/AC_Bear.controller";
        AssetDatabase.DeleteAsset(cp);
        var ac = AnimatorController.CreateAnimatorControllerAtPath(cp);
        var sm = ac.layers[0].stateMachine;
        foreach (var n in KeepClips)
        {
            var clip = AssetDatabase.LoadAllAssetsAtPath($"{Bear}/Bear_Animations/Bear_{n}.fbx").OfType<AnimationClip>().First(c => c.name == "Bear_" + n);
            var st = sm.AddState(n == "WalkForward" ? "Walk" : n);
            st.motion = clip;
            if (n == "Sleep") sm.defaultState = st;
        }
        AssetDatabase.SaveAssets();
        log.Add("matériau URP et contrôleur créés");
        return string.Join(" ; ", log);
    }
}
