// Phase 39 : descend les sommets des maillages fusionnés (pierres du chemin, rochers, galets…) qui reposaient sur
// le talus creusé par CarveDockNotch. Ancien relief lu dans une copie temporaire du TerrainData d'avant (git).
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class NotchMeshes
{
    const string OldPath = "Assets/_Project/Art/Generated/Tmp_OldTerrain.asset";
    public static string Run()
    {
        AssetDatabase.ImportAsset(OldPath);
        var old = AssetDatabase.LoadAssetAtPath<TerrainData>(OldPath);
        var t = Terrain.activeTerrain; var td = t.terrainData; var tp = t.transform.position; var size = td.size;
        float Old(Vector3 w) => old.GetInterpolatedHeight((w.x - tp.x) / size.x, (w.z - tp.z) / size.z) + tp.y;
        float New(Vector3 w) => td.GetInterpolatedHeight((w.x - tp.x) / size.x, (w.z - tp.z) / size.z) + tp.y;
        var log = new System.Collections.Generic.List<string>();
        foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Where(m => m.name.StartsWith("Combined_") && m.sharedMesh != null && (m.name.Contains("PathStone") || m.name.Contains("Rock") || m.name.Contains("Pebble") || m.name.Contains("Grass") || m.name.Contains("Bush"))))
        {
            var mesh = mf.sharedMesh; var tr = mf.transform;
            var vs = mesh.vertices; int n = 0;
            for (int i = 0; i < vs.Length; i++)
            {
                var w = tr.TransformPoint(vs[i]);
                float oh = Old(w), dy = New(w) - oh;
                if (dy > -0.01f || Mathf.Abs(w.y - oh) > 0.8f) continue;
                vs[i] = tr.InverseTransformPoint(w + Vector3.up * dy); n++;
            }
            if (n == 0) continue;
            Undo.RecordObject(mesh, "Notch meshes");
            mesh.vertices = vs; mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            if (mf.TryGetComponent<MeshCollider>(out var mc) && mc.sharedMesh == mesh) { mc.sharedMesh = null; mc.sharedMesh = mesh; }
            log.Add($"{mf.transform.parent?.name}/{mf.name} ({(AssetDatabase.Contains(mesh) ? "asset" : "scène")}) : {n} sommets");
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.DeleteAsset(OldPath);
        EditorSceneManager.MarkSceneDirty(t.gameObject.scene); EditorSceneManager.SaveScene(t.gameObject.scene);
        return string.Join(" ; ", log);
    }
}
