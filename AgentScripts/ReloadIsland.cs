using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class ReloadIsland
{
    // Rouvre la scène sans enregistrer et décharge les maillages modifiés en mémoire (retour à l'état du disque)
    public static string Run()
    {
        var mfs = Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None);
        string info = "";
        foreach (var mf in mfs) if (mf.name.StartsWith("Combined_") && mf.sharedMesh != null) info += $"{mf.name}:{(AssetDatabase.Contains(mf.sharedMesh) ? AssetDatabase.GetAssetPath(mf.sharedMesh) : "scène")} ";
        foreach (var mf in mfs) if (mf.name.StartsWith("Combined_") && mf.sharedMesh != null && AssetDatabase.Contains(mf.sharedMesh)) Resources.UnloadAsset(mf.sharedMesh);
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/Island.unity", OpenSceneMode.Single);
        return info;
    }
}
