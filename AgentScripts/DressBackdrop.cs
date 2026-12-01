// Phase 4, étape D — Décor lointain semi-réaliste (régénérable). À lancer après DressTrees :
//   unity command script run --file AgentScripts/DressBackdrop.cs --entry DressBackdrop.All --timeout 600
// Montagne enneigée (ravines, limite des neiges irrégulière, forêt à la base), falaises karstiques
// coiffées de forêt, collines boisées et rive lointaine. Maillages « de révolution » bruités,
// silhouettes d'arbres en cartes sur les crêtes. Aucun collider (décor inaccessible).
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Random = System.Random;

public static class DressBackdrop
{
    const string GenDir = "Assets/_Project/Art/Generated";
    const string PH = "Assets/_Project/Art/External/PolyHaven";
    const string Bank = GenDir + "/Backdrop_Meshes.asset";
    static Random rng;
    static Mesh bank;
    static Material rockMat, snowMat, forestMat, cliffMat, treeCards;

    public static string All()
    {
        rng = new Random(91);
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/Island.unity", OpenSceneMode.Single);
        AssetDatabase.DeleteAsset(Bank);
        bank = new Mesh { name = "Backdrop_Meshes" };
        AssetDatabase.CreateAsset(bank, Bank);

        rockMat = Mat("M_MountainRock", "rock_surface", new Color(0.62f, 0.63f, 0.7f), 0.15f);
        snowMat = Mat("M_Snow", "white_plaster_rough_01", new Color(1.3f, 1.32f, 1.38f), 0.45f);
        forestMat = Mat("M_ForestCanopy", "mossy_rock", new Color(0.3f, 0.46f, 0.24f), 0.05f);
        cliffMat = Mat("M_CliffRock", "rock_surface", new Color(0.66f, 0.6f, 0.52f), 0.1f);
        treeCards = new Material(AssetDatabase.LoadAssetAtPath<Material>(GenDir + "/M_Leaves.mat"));
        treeCards.SetColor("_BaseColor", new Color(0.28f, 0.42f, 0.24f));
        AssetDatabase.DeleteAsset(GenDir + "/M_FarTrees.mat");
        AssetDatabase.CreateAsset(treeCards, GenDir + "/M_FarTrees.mat");

        // Le décor du blockout est remplacé
        var bd = GameObject.Find("Backdrop");
        var mountainPos = bd.transform.Find("Mountain/Mountain_Body").position;
        UnityEngine.Object.DestroyImmediate(bd);
        var root = new GameObject("Backdrop").transform;

        Mountain(root, mountainPos);
        Cliffs(root, new Vector3(-70f, 0f, 330f));
        Hills(root);
        FarShore(root);
        SetBackdropLayer();
        foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 8;
        foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
        {
            r.gameObject.isStatic = true;
            r.shadowCastingMode = ShadowCastingMode.Off;   // trop loin pour l'ombre du soleil (distance 75 m)
            r.receiveShadows = false;
        }
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        return "décor : montagne, falaises, collines, rive lointaine";
    }

    // ---------------------------------------------------------------- montagne
    static void Mountain(Transform root, Vector3 pos)
    {
        const float R = 380f, H = 255f;
        // t = fraction de hauteur ; profil de stratovolcan (pentes concaves, sommet étroit tronqué)
        Func<float, float, float> radius = (a, t) =>
        {
            float baseR = R * Mathf.Pow(1f - Mathf.Min(t, 0.975f), 1.25f);   // pentes concaves, cône élancé
            float gully = 0.07f * (Mathf.PerlinNoise(a * 2.2f + 3f, t * 2f) - 0.5f) + 0.035f * Mathf.Sin(a * 23f + t * 3f) * Mathf.Sin(t * Mathf.PI);
            float lump = 0.12f * (Mathf.PerlinNoise(Mathf.Cos(a) * 1.5f + 9f, Mathf.Sin(a) * 1.5f + t) - 0.5f) * (1f - t);
            return baseR * (1f + gully + lump);
        };
        Func<float, float, int> pick = (a, t) =>
        {
            float snowLine = 0.45f + 0.12f * (Mathf.PerlinNoise(a * 3f, 5f) - 0.5f) + 0.05f * Mathf.Sin(a * 23f);
            float forestLine = 0.1f + 0.05f * Mathf.PerlinNoise(a * 4f, 1f);
            return t > snowLine ? 1 : (t < forestLine ? 2 : 0);
        };
        var mesh = Lathe("Mountain", 128, 48, t => H * t, radius, pick, 3, 40f);
        Place("Mountain", root, mesh, pos, new[] { rockMat, snowMat, forestMat });
    }

    // ---------------------------------------------------------------- falaises karstiques
    static void Cliffs(Transform root, Vector3 center)
    {
        var g = new GameObject("Cliffs").transform; g.SetParent(root, false);
        for (int i = 0; i < 8; i++)
        {
            var p = center + new Vector3(R(-75f, 60f), 0f, R(-30f, 40f));
            float h = R(50f, 95f), r0 = R(16f, 28f);
            float seed = R(0f, 100f);
            Func<float, float, float> radius = (a, t) =>
            {
                float n = Mathf.PerlinNoise(Mathf.Cos(a) * 1.3f + seed, Mathf.Sin(a) * 1.3f + t * 2.5f);
                float strata = 0.04f * Mathf.Sin(t * 40f + seed);
                float cap = t > 0.9f ? Mathf.Sqrt(Mathf.Max(0f, 1f - (t - 0.9f) / 0.1f)) : 1f;   // dôme boisé au sommet
                return r0 * (0.8f + 0.45f * n + strata) * (1f - 0.12f * t) * cap;
            };
            Func<float, float, int> pick = (a, t) => t > 0.86f + 0.04f * Mathf.Sin(a * 5f + seed) ? 1 : 0;
            var mesh = Lathe("Cliff_" + i, 40, 26, t => h * t, radius, pick, 2, 15f);
            Place("Cliff_" + i, g, mesh, p, new[] { cliffMat, forestMat });
            TreeCrest(g, p + Vector3.up * h * 0.96f, r0 * 0.75f, 18, 9f);
        }
    }

    // ---------------------------------------------------------------- collines et rive lointaine
    static void Hills(Transform root)
    {
        var g = new GameObject("Hills").transform; g.SetParent(root, false);
        for (int i = 0; i < 7; i++)
        {
            var p = new Vector3(300f, 0f, 300f) + new Vector3(R(-60f, 90f), 0f, R(-80f, 60f));
            Dome(g, "Hill_" + i, p, R(35f, 60f), R(22f, 42f), 0, 10f);
        }
    }

    static void FarShore(Transform root)
    {
        var g = new GameObject("FarShore").transform; g.SetParent(root, false);
        int n = 0;
        for (float az = -70f; az <= 120f; az += 7f)
        {
            float dist = R(320f, 400f);
            var p = new Vector3(Mathf.Sin(az * Mathf.Deg2Rad), 0f, Mathf.Cos(az * Mathf.Deg2Rad)) * dist;
            Dome(g, "Shore_" + n++, p, R(45f, 70f), R(10f, 20f), 0, 7f);
        }
    }

    static void Dome(Transform parent, string name, Vector3 p, float r0, float h, int crestTrees, float treeSize)
    {
        float seed = R(0f, 100f);
        Func<float, float, float> radius = (a, t) =>
        {
            float n = Mathf.PerlinNoise(Mathf.Cos(a) * 1.6f + seed, Mathf.Sin(a) * 1.6f + t * 3f);
            float bumps = 0.05f * Mathf.PerlinNoise(a * 9f + seed, t * 9f);   // houppiers
            return r0 * Mathf.Sqrt(Mathf.Max(0f, 1f - t * t)) * (0.85f + 0.3f * n + bumps);
        };
        var mesh = Lathe(name, 36, 14, t => h * t, radius, (a, t) => 0, 1, 10f);
        Place(name, parent, mesh, p, new[] { forestMat });
        if (crestTrees > 0) TreeCrest(parent, p + Vector3.up * h * 0.8f, r0 * 0.6f, crestTrees, treeSize);
    }

    /// <summary>Silhouettes d'arbres (cartes) sur une crête, pour casser les contours lisses.</summary>
    static void TreeCrest(Transform parent, Vector3 center, float radius, int count, float size)
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        for (int i = 0; i < count; i++)
        {
            float a = R(0f, 6.283f), d = Mathf.Sqrt(R(0f, 1f)) * radius;
            var c = center + new Vector3(Mathf.Cos(a) * d, R(-0.1f, 0.15f) * size - (d / radius) * size * 0.6f, Mathf.Sin(a) * d);
            for (int k = 0; k < 2; k++)   // deux cartes croisées
            {
                float yaw = R(0f, 3.14f) + k * 1.57f;
                var right = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw)) * size * 0.5f;
                var up = Vector3.up * size;
                int i0 = v.Count;
                v.Add(c - right); v.Add(c + right); v.Add(c + right + up); v.Add(c - right + up);
                for (int q = 0; q < 4; q++) n.Add(Vector3.up);
                uv.Add(new Vector2(0.1f, 0.05f)); uv.Add(new Vector2(0.9f, 0.05f)); uv.Add(new Vector2(0.9f, 0.95f)); uv.Add(new Vector2(0.1f, 0.95f));
                tri.AddRange(new[] { i0, i0 + 2, i0 + 1, i0, i0 + 3, i0 + 2 });
            }
        }
        var m = new Mesh { name = "Crest" };
        m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(tri, 0); m.RecalculateBounds();
        AssetDatabase.AddObjectToAsset(m, bank);
        Place("Crest", parent, m, Vector3.zero, new[] { treeCards });
    }

    /// <summary>Nomme le calque 8 « Backdrop » (décor lointain, exclu des reflets).</summary>
    static void SetBackdropLayer()
    {
        var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tm.FindProperty("layers");
        layers.GetArrayElementAtIndex(8).stringValue = "Backdrop";
        tm.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------------------------------------------------------------- outils
    /// <summary>
    /// Maillage de révolution : anneaux (hauteur <paramref name="height"/>(t)) × secteurs (rayon <paramref name="radius"/>(a, t)).
    /// Chaque triangle est rangé dans le sous-maillage choisi par <paramref name="pick"/>(a, t) au centre de la facette.
    /// UV planaires en mètres (une répétition = <paramref name="tile"/> m).
    /// </summary>
    static Mesh Lathe(string name, int seg, int rings, Func<float, float> height, Func<float, float, float> radius,
        Func<float, float, int> pick, int subCount, float tile)
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>();
        var subs = new List<int>[subCount]; for (int s = 0; s < subCount; s++) subs[s] = new List<int>();
        for (int r = 0; r <= rings; r++)
        {
            float t = r / (float)rings;
            for (int s = 0; s <= seg; s++)
            {
                float a = s / (float)seg * Mathf.PI * 2f;
                float rr = radius(a, t);
                var p = new Vector3(Mathf.Cos(a) * rr, height(t), Mathf.Sin(a) * rr);
                v.Add(p);
                uv.Add(new Vector2((p.x + p.z * 0.3f) / tile, (p.y + p.z * 0.5f) / tile));
            }
        }
        for (int r = 0; r < rings; r++)
            for (int s = 0; s < seg; s++)
            {
                int a = r * (seg + 1) + s, b = a + 1, c = a + seg + 1, d = c + 1;
                float am = (s + 0.5f) / seg * Mathf.PI * 2f, tm = (r + 0.5f) / rings;
                int k = Mathf.Clamp(pick(am, tm), 0, subCount - 1);
                subs[k].AddRange(new[] { a, c, b, b, c, d });   // anneaux vers le haut : (a, c, b) est la face avant
            }
        var m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
        m.SetVertices(v); m.SetUVs(0, uv);
        m.subMeshCount = subCount;
        for (int s = 0; s < subCount; s++) m.SetTriangles(subs[s], s);
        m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
        AssetDatabase.AddObjectToAsset(m, bank);
        return m;
    }

    static void Place(string name, Transform parent, Mesh mesh, Vector3 pos, Material[] mats)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterials = mats;
    }

    static Material Mat(string name, string phId, Color tint, float smooth)
    {
        string path = GenDir + "/" + name + ".mat";
        var src = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/PolyHaven/M_" + phId + ".mat");
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(src); AssetDatabase.CreateAsset(m, path); } else m.CopyPropertiesFromMaterial(src);
        m.SetColor("_BaseColor", tint);
        m.SetFloat("_Smoothness", smooth);
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    static float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
}
