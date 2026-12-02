// Végétation Holotna « Mountain - Stylized Fantasy Environment » (Asset Store, licence standard).
// Nettoyage du package + réglages d'import WebGL (régénérable) :
//   unity command script run --file AgentScripts/ImportHolotna.cs --entry ImportHolotna.All --timeout 600
// - supprime ce qui ne sert pas au jeu (scène de démo et ses lightmaps, HDRP, terrains d'exemple, ciel…) ;
// - textures : 1024 px max (normales et spéculaires 512), compression Crunch ;
// - FBX : Mesh LOD générés, compression des maillages ; lecture/écriture coupée.
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class ImportHolotna
{
    public const string Root = "Assets/Holotna/Mountain";

    static readonly string[] Unused =
    {
        Root + "/Scenes", Root + "/Settings", Root + "/_HDRP", Root + "/_URP", Root + "/Textures/Colored",
        Root + "/Misc/Skybox.hdr", Root + "/Misc/Skybox.mat",
    };

    public static string All()
    {
        var log = new List<string>();
        foreach (var p in Unused)
            if (AssetDatabase.IsValidFolder(p) || AssetDatabase.LoadMainAssetAtPath(p) != null)
                if (AssetDatabase.DeleteAsset(p)) log.Add("supprimé " + p);
        foreach (var g in AssetDatabase.FindAssets("Terrain", new[] { Root + "/Misc" }))
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            if (p.EndsWith(".asset") && AssetDatabase.DeleteAsset(p)) log.Add("supprimé " + p);
        }

        int tex = 0;
        foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { Root }))
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            if (!(AssetImporter.GetAtPath(p) is TextureImporter ti)) continue;
            bool data = p.EndsWith("_NRM.png") || p.EndsWith("_SPE.png");
            int size = data ? 512 : 1024;
            if (ti.maxTextureSize == size && ti.crunchedCompression && ti.textureCompression == TextureImporterCompression.Compressed) continue;
            ti.maxTextureSize = size;
            ti.textureCompression = TextureImporterCompression.Compressed;
            ti.crunchedCompression = true;
            ti.compressionQuality = 60;
            ti.SaveAndReimport();
            tex++;
        }

        int fbx = 0;
        var tris = new List<string>();
        foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { Root }))
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            if (!(AssetImporter.GetAtPath(p) is ModelImporter mi)) continue;
            if (!mi.generateMeshLods || mi.meshCompression != ModelImporterMeshCompression.Medium || mi.isReadable)
            {
                mi.generateMeshLods = true;
                mi.meshCompression = ModelImporterMeshCompression.Medium;
                mi.isReadable = false;
                mi.SaveAndReimport();
                fbx++;
            }
            foreach (var m in AssetDatabase.LoadAllAssetsAtPath(p).OfType<Mesh>())
                tris.Add($"{System.IO.Path.GetFileNameWithoutExtension(p)}/{m.name}: {m.triangles.Length / 3} tris, {m.subMeshCount} sm, lods={m.lodCount}, colors={m.colors32.Length > 0}");
        }
        AssetDatabase.SaveAssets();
        return string.Join("\n", log) + $"\ntextures réglées : {tex}, FBX réglés : {fbx}\n" + string.Join("\n", tris);
    }
}
