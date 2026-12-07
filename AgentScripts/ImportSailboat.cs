// Pack « Stylized Sailing Boat Set » (CrowAssets, Asset Store, licence standard), importé par l'utilisateur pour la fin.
// On ne garde que le voilier URP (prefab, maillage, textures et matériaux d'origine, non modifiés), on supprime les
// variantes Built-In/HDRP, la scène de démo et les autres accessoires, et on règle les textures pour le WebGL
// (1024 px, cartes de rugosité 256 px). Les matériaux utilisés en jeu sont des COPIES (URP/Lit) dans _Project.
// Usage : unity command script run --file AgentScripts/ImportSailboat.cs --entry ImportSailboat.Clean
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class ImportSailboat
{
    public const string Root = "Assets/CrowAssets";
    public const string Prefab = Root + "/Assets/Stylized Sailing Boat Set/URP/Prefabs/SailBoat.prefab";

    public static string Clean()
    {
        var log = new List<string>();
        var deps = new HashSet<string>(AssetDatabase.GetDependencies(new[] { Prefab }, true));
        int del = 0;
        foreach (var guid in AssetDatabase.FindAssets("", new[] { Root }))
        {
            var p = AssetDatabase.GUIDToAssetPath(guid);
            if (AssetDatabase.IsValidFolder(p) || deps.Contains(p) || p.EndsWith("Thank You.txt")) continue;
            if (AssetDatabase.DeleteAsset(p)) del++;
        }
        log.Add($"{del} fichiers supprimés, {deps.Count(d => d.StartsWith(Root))} gardés");
        foreach (var dir in System.IO.Directory.GetDirectories(Root, "*", System.IO.SearchOption.AllDirectories).Select(d => d.Replace(System.IO.Path.DirectorySeparatorChar, '/')).OrderByDescending(d => d.Length).ToList())
            if (AssetDatabase.FindAssets("", new[] { dir }).Length == 0) AssetDatabase.DeleteAsset(dir);
        int tex = 0;
        foreach (var d in deps.Where(d => d.StartsWith(Root)))
        {
            if (!(AssetImporter.GetAtPath(d) is TextureImporter ti)) continue;
            int max = d.EndsWith("_r.png") || d.EndsWith("_r 1.png") ? 256 : 1024;
            if (ti.maxTextureSize != max) { ti.maxTextureSize = max; ti.SaveAndReimport(); tex++; }
        }
        log.Add($"{tex} textures réglées");
        AssetDatabase.SaveAssets();
        return string.Join(" | ", log);
    }
}
