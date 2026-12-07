// Packs « Animated PBR Chest » et « Worn wooden crate » : on ne garde que ce qui sert au jeu, textures adaptées au WebGL.
// unity command script run --file AgentScripts/ImportChest.cs --entry ImportChest.All
using System.Collections.Generic;
using UnityEditor;

public static class ImportChest
{
    const string Chest = "Assets/Animated PBR Chest Demo";
    const string Crate = "Assets/Hocker/Worn wooden crate";

    public static string All()
    {
        var del = new List<string>
        {
            Chest + "/Scenes", Chest + "/Timeline", Chest + "/Fx", Chest + "/Prefabs",
            Chest + "/Animation/CameraCentr_D.controller", Chest + "/Animation/CameraRotation_D.anim",
            Chest + "/Animation/Animated PBR Chest _Demo.controller",
            Chest + "/Materials/LightOrb_D.mat", Chest + "/Materials/Light_D.mat", Chest + "/Materials/Plane D.mat",
            Chest + "/Textures/Light_2.png", Chest + "/Textures/Light_D.png", Chest + "/Textures/orblight_D.png",
            Chest + "/Textures/WoodChest_Wood_Chest_Unlit.png",
            Crate + "/DemoScene",
        };
        int n = 0;
        foreach (var p in del) if (AssetDatabase.DeleteAsset(p)) n++;
        int t = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Chest, Crate }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var ti = AssetImporter.GetAtPath(path) as TextureImporter; if (ti == null) continue;
            if (ti.maxTextureSize > 1024 || ti.textureCompression != TextureImporterCompression.Compressed || !ti.crunchedCompression)
            {
                ti.maxTextureSize = 1024; ti.textureCompression = TextureImporterCompression.Compressed;
                ti.crunchedCompression = true; ti.compressionQuality = 60;
                ti.SaveAndReimport(); t++;
            }
        }
        AssetDatabase.Refresh();
        return $"{n} éléments supprimés, {t} textures réglées (1024, compressées)";
    }
}
