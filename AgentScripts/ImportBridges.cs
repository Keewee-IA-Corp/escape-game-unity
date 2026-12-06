// Pack « Bridges Pack » (MaxiBrut, Asset Store), téléchargé par l'utilisateur. On n'en garde que deux modèles :
// le pont de pierre cassé (départ du chemin de la colline) et le ponton de bois (pontons de l'île).
// Étapes : Import() importe le .unitypackage du cache de l'Asset Store ; Clean() supprime le reste (démo, autres
// modèles), copie les deux matériaux dans Assets/_Project/Art/Generated et limite les textures à 1024 px (WebGL).
// Usage : unity command script run --file AgentScripts/ImportBridges.cs --entry ImportBridges.Import
//         (attendre la fin de la compilation) puis --entry ImportBridges.Clean
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class ImportBridges
{
    public const string Root = "Assets/MaxiBrut/BridgesPack";
    const string Gen = "Assets/_Project/Art/Generated";

    public static string Import()
    {
        string pkg = System.Environment.GetFolderPath(System.Environment.SpecialFolder.ApplicationData)
                     + "/Unity/Asset Store-5.x/MaxiBrut/3D ModelsProps/Bridges Pack.unitypackage";
        if (!System.IO.File.Exists(pkg)) return "paquet introuvable : " + pkg;
        AssetDatabase.ImportPackage(pkg, false);
        return "import lancé : " + pkg;
    }

    public static string Clean()
    {
        var log = new List<string>();
        var keep = new[] { "BridgePontoon", "BridgeRockBroken" };
        foreach (var dir in new[] { Root + "/Demo", Root + "/Art/Shader" })
            if (AssetDatabase.IsValidFolder(dir) && !UsedByKept(dir, keep)) log.Add((AssetDatabase.DeleteAsset(dir) ? "supprimé " : "ÉCHEC ") + dir);
        foreach (var guid in AssetDatabase.FindAssets("", new[] { Root + "/Prefabs", Root + "/Art/Materials", Root + "/Art/Meshes", Root + "/Art/Textures" }))
        {
            var p = AssetDatabase.GUIDToAssetPath(guid);
            if (AssetDatabase.IsValidFolder(p)) continue;
            string n = System.IO.Path.GetFileNameWithoutExtension(p);
            bool kept = keep.Any(k => n == k || p.Contains("/" + k + "/") || n.StartsWith(ToSnake(k)));
            if (!kept) { AssetDatabase.DeleteAsset(p); log.Add("−" + n); }
        }
        foreach (var dir in AssetDatabase.GetSubFolders(Root + "/Art/Textures"))
            if (AssetDatabase.FindAssets("", new[] { dir }).Length == 0) AssetDatabase.DeleteAsset(dir);

        // Copies des matériaux (on ne touche pas aux fichiers du pack)
        foreach (var k in keep)
        {
            var src = AssetDatabase.LoadAssetAtPath<Material>($"{Root}/Art/Materials/{k}.mat");
            if (src == null) { log.Add("matériau manquant " + k); continue; }
            string dst = $"{Gen}/M_{k}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(dst);
            if (m == null) { m = new Material(src); AssetDatabase.CreateAsset(m, dst); } else { m.shader = src.shader; m.CopyPropertiesFromMaterial(src); }
            EditorUtility.SetDirty(m);
            log.Add($"M_{k} ({src.shader.name})");
            foreach (var name in src.GetTexturePropertyNames())
            {
                var t = src.GetTexture(name); if (t == null) continue;
                if (AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(t)) is TextureImporter ti && ti.maxTextureSize > 1024) { ti.maxTextureSize = 1024; ti.SaveAndReimport(); }
            }
        }
        AssetDatabase.SaveAssets();
        return string.Join(" | ", log);
    }

    static string ToSnake(string k) => k == "BridgePontoon" ? "bridge_pontoon" : "bridge_rock_broken";

    static bool UsedByKept(string dir, string[] keep)
    {
        foreach (var k in keep)
            foreach (var dep in AssetDatabase.GetDependencies($"{Root}/Prefabs/{k}.prefab", true))
                if (dep.StartsWith(dir + "/")) return true;
        return false;
    }
}
