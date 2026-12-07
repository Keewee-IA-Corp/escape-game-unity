// Phase 39 : le rebord du talus s'affaisse là où le chemin monte du ponton de fin vers le plateau (profil « \_/ »).
// Creuse le terrain en U le long du chemin (pierres Island_Blockout/Path/Stone_0…6), en rampe douce de la plage
// au plateau, puis redescend les objets posés sur le sol de la zone (pierres du chemin, galets, buissons…).
// unity command script run --file AgentScripts/CarveDockNotch.cs --entry CarveDockNotch.Run
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class CarveDockNotch
{
    const float Inner = 1.3f;   // demi-largeur du fond plat (m)
    const float Outer = 4.2f;   // au-delà : terrain d'origine
    const float RampLen = 8f;   // longueur de la rampe plage → plateau (m)

    public static string Run()
    {
        var t = Terrain.activeTerrain; var td = t.terrainData; var tp = t.transform.position;
        var dock = GameObject.Find("Dock_SouthEast").transform;
        var path = GameObject.Find("Island_Blockout/Path").transform;
        var line = new List<Vector3> { dock.position - dock.forward * 6f };
        for (int i = 0; i <= 6; i++) line.Add(path.Find("Stone_" + i).position);
        for (int i = 0; i < line.Count; i++) line[i] = new Vector3(line[i].x, 0f, line[i].z);
        float H(Vector3 p) => t.SampleHeight(p) + tp.y;
        float h0 = H(line[0]);
        // Hauteur d'arrivée : point de la ligne à RampLen
        Vector3 At(float u) { for (int i = 0; i < line.Count - 1; i++) { float l = Vector3.Distance(line[i], line[i + 1]); if (u <= l) return Vector3.Lerp(line[i], line[i + 1], u / l); u -= l; } return line[line.Count - 1]; }
        float hTop = H(At(RampLen));
        (float d, float u) Near(Vector3 p)
        {
            float best = float.MaxValue, bu = 0f, acc = 0f;
            for (int i = 0; i < line.Count - 1; i++)
            {
                var a = line[i]; var b = line[i + 1]; var ab = b - a; float l = ab.magnitude;
                float k = Mathf.Clamp01(Vector3.Dot(p - a, ab) / (l * l));
                float d = Vector3.Distance(p, a + ab * k);
                if (d < best) { best = d; bu = acc + k * l; }
                acc += l;
            }
            return (best, bu);
        }

        int res = td.heightmapResolution; var size = td.size;
        var hs = td.GetHeights(0, 0, res, res);
        var old = (float[,])hs.Clone();
        int changed = 0; float maxDig = 0f;
        var box = line.Aggregate(new Bounds(line[0], Vector3.zero), (bb, p) => { bb.Encapsulate(p); return bb; }); box.Expand(Outer * 2f + 1f);
        for (int zi = 0; zi < res; zi++)
            for (int xi = 0; xi < res; xi++)
            {
                var p = new Vector3(tp.x + xi / (float)(res - 1) * size.x, 0f, tp.z + zi / (float)(res - 1) * size.z);
                if (!box.Contains(new Vector3(p.x, box.center.y, p.z))) continue;
                var (d, u) = Near(p);
                if (d > Outer || u > RampLen + 2f) continue;
                float h = old[zi, xi] * size.y + tp.y;
                float target = Mathf.Lerp(h0, hTop, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / RampLen)));
                // Lèvres irrégulières : la largeur varie un peu le long du chemin
                float wob = 0.35f * (Mathf.PerlinNoise(p.x * 0.45f, p.z * 0.45f) - 0.5f);
                float w = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Inner + wob, Outer + wob, d));
                float nh = Mathf.Min(h, Mathf.Lerp(target, h, w));
                if (nh < h - 0.005f) { hs[zi, xi] = (nh - tp.y) / size.y; changed++; maxDig = Mathf.Max(maxDig, h - nh); }
            }
        // Lissage léger de la zone creusée (évite les marches de la grille)
        var sm = (float[,])hs.Clone();
        for (int zi = 1; zi < res - 1; zi++)
            for (int xi = 1; xi < res - 1; xi++)
            {
                if (Mathf.Approximately(hs[zi, xi], old[zi, xi]) && Mathf.Approximately(hs[zi + 1, xi], old[zi + 1, xi]) && Mathf.Approximately(hs[zi, xi + 1], old[zi, xi + 1])
                    && Mathf.Approximately(hs[zi - 1, xi], old[zi - 1, xi]) && Mathf.Approximately(hs[zi, xi - 1], old[zi, xi - 1])) continue;
                float s = 0f; for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) s += hs[zi + a, xi + b];
                sm[zi, xi] = Mathf.Min(old[zi, xi], s / 9f);
            }
        Undo.RegisterCompleteObjectUndo(td, "Carve dock notch");
        // Objets posés au sol dans la zone : hauteur d'origine mémorisée avant de modifier le terrain
        var props = new List<(Transform tr, float oldH)>();
        var moved = new HashSet<Transform>();
        foreach (var tr in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).OrderBy(x => Depth(x)))
        {
            if (tr.parent == null || tr.GetComponent<Terrain>() || tr.name.StartsWith("Dock") || tr.name.StartsWith("Pontoon") || tr.name == "Post" || tr.name.StartsWith("Wall")
                || tr.name.StartsWith("Algae") || tr.name.StartsWith("GodRay") || tr.GetComponentInParent<ParticleSystem>()) continue;
            if (Ancestor(tr, n => n.name.StartsWith("Dock") || n.name.StartsWith("Pontoon") || n.name == "Docks")) continue;
            if (tr.GetComponentInParent<Camera>() || tr.root.name == "Systems" || tr.root.name.StartsWith("Player")) continue;
            if (tr.GetComponentInChildren<Renderer>() == null && !tr.name.StartsWith("Stone_")) continue;
            var p = new Vector3(tr.position.x, 0f, tr.position.z);
            var (d, u) = Near(p);
            if (d > Outer + 0.5f || u > RampLen + 2f) continue;
            float oh = H(p);
            if (Mathf.Abs(tr.position.y - oh) > 0.6f || oh < h0 + 0.1f) continue;
            if (Ancestor(tr, moved)) continue;
            props.Add((tr, oh)); moved.Add(tr);
        }
        td.SetHeights(0, 0, sm);
        int n = 0;
        foreach (var (tr, oh) in props)
        {
            float dy = H(new Vector3(tr.position.x, 0f, tr.position.z)) - oh;
            if (dy > -0.01f) continue;
            Undo.RecordObject(tr, "Carve dock notch");
            tr.position += Vector3.up * dy; n++;
        }
        EditorUtility.SetDirty(td); AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(t.gameObject.scene); EditorSceneManager.SaveScene(t.gameObject.scene);
        return $"plage {h0:F2} m → plateau {hTop:F2} m sur {RampLen} m ; {changed} cases creusées (max {maxDig:F2} m) ; {n} objets redescendus : "
               + string.Join(", ", props.Where(x => x.tr.position.y < x.oldH - 0.01f).Select(x => x.tr.name).GroupBy(s => s).Select(g => $"{g.Key}×{g.Count()}"));
    }
    // Repeint la zone creusée comme DressIsland : roche selon la pente, terre olive le long du chemin, herbe ailleurs, sable en bas
    public static string Paint()
    {
        var t = Terrain.activeTerrain; var td = t.terrainData; var tp = t.transform.position;
        var dock = GameObject.Find("Dock_SouthEast").transform;
        var path = GameObject.Find("Island_Blockout/Path").transform;
        var line = new List<Vector3> { dock.position - dock.forward * 6f };
        for (int i = 0; i <= 6; i++) line.Add(path.Find("Stone_" + i).position);
        var stones = path.GetComponentsInChildren<Transform>().Where(x => x.name.StartsWith("Stone_")).Select(x => x.position).ToArray();
        int ar = td.alphamapResolution; var size = td.size;
        var alpha = td.GetAlphamaps(0, 0, ar, ar);
        int n = 0;
        for (int j = 0; j < ar; j++)
            for (int i = 0; i < ar; i++)
            {
                float u = (i + 0.5f) / ar, v = (j + 0.5f) / ar;
                float x = tp.x + u * size.x, z = tp.z + v * size.z;
                float dl = float.MaxValue, along = 0f, acc = 0f;
                for (int k = 0; k < line.Count - 1; k++)
                {
                    var a = new Vector2(line[k].x, line[k].z); var b = new Vector2(line[k + 1].x, line[k + 1].z); var ab = b - a; float l = ab.magnitude;
                    float q = Mathf.Clamp01(Vector2.Dot(new Vector2(x, z) - a, ab) / (l * l));
                    float d = Vector2.Distance(new Vector2(x, z), a + ab * q);
                    if (d < dl) { dl = d; along = acc + q * l; }
                    acc += l;
                }
                if (dl > Outer + 0.6f || along > RampLen + 2f) continue;
                float h = td.GetInterpolatedHeight(u, v) + tp.y;
                float steep = td.GetSteepness(u, v);
                float nz = Mathf.PerlinNoise(x * 0.18f + 3f, z * 0.18f + 9f);
                float sand = Mathf.InverseLerp(0.55f, 0.1f, h);
                float rock = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(24f, 38f, steep)) * (1f - sand);
                float nearPath = 0f;
                foreach (var p in stones) { float d = Vector2.Distance(new Vector2(x, z), new Vector2(p.x, p.z)); if (d < 1.4f) nearPath = Mathf.Max(nearPath, 1f - d / 1.4f); }
                // Fond du passage : terre de chemin, un peu d'herbe sur les bords
                float floor = Mathf.InverseLerp(Inner + 0.4f, Inner - 0.4f, dl) * Mathf.Lerp(0.75f, 1f, nz);
                float forest = Mathf.Clamp01(nearPath * 0.7f + floor * 0.8f + Mathf.InverseLerp(0.62f, 0.8f, nz) * 0.6f) * (1f - rock) * (1f - sand);
                float grass = Mathf.Max(0f, 1f - sand - rock - forest);
                float sum = grass + forest + rock + sand + 1e-5f;
                // Fondu avec la peinture d'origine au bord de la zone
                float keep = Mathf.InverseLerp(Outer - 0.4f, Outer + 0.6f, dl);
                float[] nw = { grass / sum, forest / sum, rock / sum, sand / sum };
                for (int c = 0; c < 4; c++) alpha[j, i, c] = Mathf.Lerp(nw[c], alpha[j, i, c], keep);
                n++;
            }
        Undo.RegisterCompleteObjectUndo(td, "Paint dock notch");
        td.SetAlphamaps(0, 0, alpha);
        EditorUtility.SetDirty(td); AssetDatabase.SaveAssets();
        return $"{n} cases de peinture refaites";
    }

    // Pierres du chemin dans la rampe : inclinées selon la pente et un peu enfoncées (sinon un bord flotte)
    public static string SeatStones()
    {
        var t = Terrain.activeTerrain; var tp = t.transform.position; var size = t.terrainData.size;
        var path = GameObject.Find("Island_Blockout/Path").transform;
        var log = new List<string>();
        for (int i = 0; i <= 8; i++)
        {
            var s = path.Find("Stone_" + i);
            var nrm = t.terrainData.GetInterpolatedNormal((s.position.x - tp.x) / size.x, (s.position.z - tp.z) / size.z);
            Undo.RecordObject(s, "Seat stones");
            var yaw = Quaternion.Euler(0f, s.eulerAngles.y, 0f);
            s.rotation = Quaternion.FromToRotation(Vector3.up, nrm) * yaw;
            float ground = t.SampleHeight(s.position) + tp.y;
            float bottom = s.GetComponentsInChildren<Renderer>().Where(r => r.enabled).Select(r => r.bounds.min.y).DefaultIfEmpty(s.position.y).Min();
            float lowest = float.MaxValue;
            foreach (var r in s.GetComponentsInChildren<MeshFilter>())
                foreach (var v in r.sharedMesh.vertices) { var w = r.transform.TransformPoint(v); lowest = Mathf.Min(lowest, w.y - (t.SampleHeight(w) + tp.y)); }
            // le point le plus haut au-dessus du sol (bord aval) descend à 2 cm sous la surface
            float gap = 0f;
            foreach (var r in s.GetComponentsInChildren<MeshFilter>())
                foreach (var v in r.sharedMesh.vertices) { var w = r.transform.TransformPoint(v); if (w.y < bottom + 0.04f) gap = Mathf.Max(gap, w.y - (t.SampleHeight(w) + tp.y)); }
            s.position += Vector3.down * Mathf.Max(0f, gap + 0.02f);
            log.Add($"{s.name} -{Mathf.Max(0f, gap + 0.02f):F2}");
        }
        EditorSceneManager.MarkSceneDirty(path.gameObject.scene); EditorSceneManager.SaveScene(path.gameObject.scene);
        return string.Join(", ", log);
    }

    static int Depth(Transform t) { int d = 0; while (t.parent != null) { t = t.parent; d++; } return d; }
    static bool Ancestor(Transform t, System.Func<Transform, bool> f) { for (var p = t.parent; p != null; p = p.parent) if (f(p)) return true; return false; }
    static bool Ancestor(Transform t, HashSet<Transform> set) { for (var p = t.parent; p != null; p = p.parent) if (set.Contains(p)) return true; return false; }
}
