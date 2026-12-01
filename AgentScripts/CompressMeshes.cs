// Compression des maillages générés (banques *_Meshes.asset) pour réduire la taille du build.
using UnityEditor; using UnityEngine;
public static class CompressMeshes
{
    public static string All()
    {
        int n = 0;
        foreach (var guid in AssetDatabase.FindAssets("_Meshes t:Mesh", new[] { "Assets/_Project/Art/Generated" }))
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid)))
                if (o is Mesh m) { MeshUtility.SetMeshCompression(m, ModelImporterMeshCompression.Medium); MeshUtility.Optimize(m); EditorUtility.SetDirty(m); n++; }
        AssetDatabase.SaveAssets();
        return n + " maillages compressés";
    }
}
