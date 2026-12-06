// Pack « Crystals set » (Blue Olive Studio, Asset Store), importé par l'utilisateur pour la grotte de la Terre.
// - supprime ce qui ne sert pas : scènes de démo, variantes 2K, variantes du pipeline intégré (on est en URP) ;
// - copie le matériau citrine URP dans Assets/_Project/Art/Generated (M_Crystal_Citrine) avec une lueur plus forte,
//   sans toucher aux fichiers du pack ;
// - réduit les textures utilisées à 512 px (WebGL).
// Usage : unity command script run --file AgentScripts/ImportCrystals.cs --entry ImportCrystals.Run
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class ImportCrystals
{
    public const string Root = "Assets/Blue Olive Studio/Crystals set";
    public const string PrefabDir = Root + "/URP assets/Prefabs -URP/Prefabs 1K-URP/Orange citrine 1k URP";
    const string SrcMat = Root + "/URP assets/Materials -URP/Materials URP-1K/Orange Citrine 1k URP.mat";
    public const string Mat = "Assets/_Project/Art/Generated/M_Crystal_Citrine.mat";

    public static string Run()
    {
        var log = new List<string>();
        foreach (var p in new[]
        {
            Root + "/_Demo Scene", Root + "/URP assets/Demo URP",
            Root + "/Materials", Root + "/Prefabs",                 // pipeline intégré
            Root + "/Textures/Textures 2K", Root + "/URP assets/Materials -URP/Materials URP-2K", Root + "/URP assets/Prefabs -URP/Prefabs 2K-URP",
        })
            if (AssetDatabase.IsValidFolder(p)) log.Add((AssetDatabase.DeleteAsset(p) ? "supprimé " : "ÉCHEC ") + p.Substring(Root.Length + 1));

        // Prefabs citrine : matériaux encore présents ?
        var prefabs = AssetDatabase.FindAssets("t:Prefab", new[] { PrefabDir }).Select(AssetDatabase.GUIDToAssetPath).ToArray();
        int missing = 0;
        foreach (var pp in prefabs)
            foreach (var r in AssetDatabase.LoadAssetAtPath<GameObject>(pp).GetComponentsInChildren<Renderer>(true))
                if (r.sharedMaterials.Any(m => m == null)) missing++;
        log.Add($"{prefabs.Length} prefabs citrine, {missing} renderers sans matériau");

        // Copie du matériau (lueur ambre de la Terre)
        var src = AssetDatabase.LoadAssetAtPath<Material>(SrcMat);
        var m2 = AssetDatabase.LoadAssetAtPath<Material>(Mat);
        if (m2 == null) { m2 = new Material(src); AssetDatabase.CreateAsset(m2, Mat); } else m2.CopyPropertiesFromMaterial(src);
        m2.shader = src.shader;
        m2.EnableKeyword("_EMISSION");
        m2.SetColor("_EmissionColor", new Color(0.95f, 0.62f, 0.25f) * 1.6f);
        m2.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        m2.SetFloat("_Smoothness", 0.75f);
        EditorUtility.SetDirty(m2);
        log.Add("matériau " + Mat + " (shader " + src.shader.name + ", émission " + (src.GetTexture("_EmissionMap") != null ? "avec carte" : "sans carte") + ")");

        // Textures du matériau : 512 px
        int tex = 0;
        foreach (var name in src.GetTexturePropertyNames())
        {
            var t = src.GetTexture(name); if (t == null) continue;
            var ti = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(t)) as TextureImporter; if (ti == null) continue;
            if (ti.maxTextureSize != 512) { ti.maxTextureSize = 512; ti.SaveAndReimport(); }
            tex++;
        }
        log.Add($"{tex} textures limitées à 512 px");
        AssetDatabase.SaveAssets();
        return string.Join(" | ", log);
    }
}
