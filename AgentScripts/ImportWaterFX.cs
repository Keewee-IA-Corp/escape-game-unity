// Pack « Stylized Water Effect Pack » (Namu, Asset Store), importé par l'utilisateur pour l'énigme des vasques.
// On ne garde que les effets utilisés (et leurs dépendances), on supprime la scène de démo, les PSD et le reste,
// et on limite les textures à 512 px (WebGL). Les fichiers du pack gardés ne sont pas modifiés (sauf réglages d'import).
// Usage : unity command script run --file AgentScripts/ImportWaterFX.cs --entry ImportWaterFX.Clean
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class ImportWaterFX
{
    public const string Root = "Assets/NamuFX/StylizedWaterEffects";
    public static readonly string[] Keep = { "Bubbles_Vertical_Loop", "Water_Splash_A", "Water_Splash_B", "Bubble_Explosion", "Water_Beam", "Water_Ball_Explosion" };

    public static string Clean()
    {
        var log = new List<string>();
        var roots = Keep.Select(k => $"{Root}/Prefabs/{k}.prefab").ToList();
        // Matériau du jet (utilisé par code, pas par un prefab gardé)
        roots.AddRange(AssetDatabase.FindAssets("M_WaterBeam t:Material", new[] { Root }).Select(AssetDatabase.GUIDToAssetPath));
        var deps = new HashSet<string>(AssetDatabase.GetDependencies(roots.ToArray(), true));
        int del = 0;
        foreach (var guid in AssetDatabase.FindAssets("", new[] { "Assets/NamuFX" }))
        {
            var p = AssetDatabase.GUIDToAssetPath(guid);
            if (AssetDatabase.IsValidFolder(p) || deps.Contains(p)) continue;
            if (AssetDatabase.DeleteAsset(p)) del++;
        }
        log.Add($"{del} fichiers supprimés, {deps.Count(d => d.StartsWith("Assets/NamuFX"))} gardés");
        // Dossiers vides
        foreach (var dir in System.IO.Directory.GetDirectories("Assets/NamuFX", "*", System.IO.SearchOption.AllDirectories).Select(d => d.Replace(System.IO.Path.DirectorySeparatorChar, '/')).OrderByDescending(d => d.Length).ToList())
            if (AssetDatabase.FindAssets("", new[] { dir }).Length == 0) AssetDatabase.DeleteAsset(dir);
        int tex = 0;
        foreach (var d in deps.Where(d => d.StartsWith("Assets/NamuFX")))
        {
            if (!(AssetImporter.GetAtPath(d) is TextureImporter ti)) continue;
            int max = d.Contains("Tex_Particles_01") ? 1024 : 512;   // planche d'animation : 1024 pour garder des images nettes
            if (ti.maxTextureSize != max) { ti.maxTextureSize = max; ti.SaveAndReimport(); tex++; }
        }
        log.Add($"{tex} textures réglées (512 px, planche de particules 1024)");
        AssetDatabase.SaveAssets();
        return string.Join(" | ", log);
    }
}
