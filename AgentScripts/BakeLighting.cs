// Éclairage d'ambiance et sonde de réflexion de l'eau, précalculés en fin de chaîne (pas de lightmaps).
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class BakeLighting
{
    public static string All()
    {
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/Island.unity", OpenSceneMode.Single);
        const string lsPath = "Assets/_Project/Art/Generated/Island_LightingSettings.lighting";
        var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(lsPath);
        if (ls == null) { ls = new LightingSettings(); AssetDatabase.CreateAsset(ls, lsPath); }
        ls.bakedGI = false; ls.realtimeGI = false;
        Lightmapping.lightingSettings = ls;
        Lightmapping.Bake();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        return "éclairage précalculé";
    }
}
