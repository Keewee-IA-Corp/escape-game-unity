// Phase 4, étape C — Arbres et buissons procéduraux (régénérable). À lancer après DressIsland :
//   unity command script run --file AgentScripts/DressTrees.cs --entry DressTrees.All --timeout 600
// - Tronc et branches : tubes effilés, courbés, récursifs (écorce Poly Haven, UV en mètres).
// - Feuillage : grappes de cartes à découpe alpha ; normales orientées depuis le centre de la couronne
//   (ombrage doux « volumique »), quelques centaines de triangles par arbre → léger pour WebGL.
// - Textures de grappes de feuilles et de fleurs de cerisier dessinées par code.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Random = System.Random;

public static class DressTrees
{
    const string GenDir = "Assets/_Project/Art/Generated";
    const string PHMat = "Assets/_Project/Art/Materials/PolyHaven";
    const string Bank = GenDir + "/Trees_Meshes.asset";

    static Random rng;
    static Mesh bank;
    static Material leafMat, blossomMat, barkSakura, barkGreen;

    public static string All()
    {
        rng = new Random(23);
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/Island.unity", OpenSceneMode.Single);
        AssetDatabase.DeleteAsset(Bank);
        bank = new Mesh { name = "Trees_Meshes" };
        AssetDatabase.CreateAsset(bank, Bank);

        var leafTex = ClusterTexture("T_LeafCluster", false);
        var blossomTex = ClusterTexture("T_SakuraCluster", true);
        leafMat = FoliageMaterial("M_Leaves", leafTex, new Color(0.62f, 0.85f, 0.45f));
        blossomMat = FoliageMaterial("M_Sakura", blossomTex, Color.white);
        barkSakura = AssetDatabase.LoadAssetAtPath<Material>($"{PHMat}/M_sakura_bark.mat");
        barkGreen = AssetDatabase.LoadAssetAtPath<Material>($"{PHMat}/M_japanese_zelkova_bark.mat");

        var old = GameObject.Find("Dressing/Trees"); if (old) Object.DestroyImmediate(old);
        var parent = new GameObject("Trees").transform;
        parent.SetParent(GameObject.Find("Dressing").transform, false);

        int trees = 0;
        var blockTrees = GameObject.Find("Island_Blockout/Trees").transform;
        foreach (Transform t in blockTrees)
        {
            if (t.name.StartsWith("Trunk") || t.name.StartsWith("Chime") || t.name == "Sakura_Bush_East") continue;
            var trunk = t.Find("Trunk"); if (trunk == null) continue;
            float height = trunk.localScale.y / 0.35f;
            float crown = 0f; int nc = 0;
            foreach (Transform c in t) if (c.name == "Crown") { crown += c.localScale.x / 1.2f; nc++; }
            crown /= Mathf.Max(1, nc);
            var basePos = trunk.position - Vector3.up * trunk.localScale.y;
            bool sakura = t.name.StartsWith("Sakura");
            MakeTree(t.name, parent, basePos, height, crown, sakura);
            // Le blockout ne garde que la collision du tronc
            foreach (Transform c in t) { var r = c.GetComponent<MeshRenderer>(); if (r) Object.DestroyImmediate(r); }
            trees++;
        }

        // Buisson rose de la rive est (les carillons y sont suspendus)
        var bush = blockTrees.Find("Sakura_Bush_East");
        MakeBush("SakuraBush_East", parent, bush.position + Vector3.down * 1.6f, 4.4f, 3.2f, blossomMat, 26, 1.5f);
        Object.DestroyImmediate(bush.GetComponent<MeshRenderer>());

        // Buissons denses sur le pourtour de l'île (comme dans la référence)
        int bushes = BorderBushes(parent);

        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        return $"{trees} arbres, {bushes} buissons";
    }

    // =====================================================================
    // Arbres
    // =====================================================================
    class Builder
    {
        public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
        public readonly List<Vector2> uv = new List<Vector2>();
        public readonly List<int> bark = new List<int>(), leaves = new List<int>();
    }

    static void MakeTree(string name, Transform parent, Vector3 basePos, float height, float crown, bool sakura)
    {
        var b = new Builder();
        var tips = new List<(Vector3 p, float r)>();
        float r0 = sakura ? 0.22f + height * 0.012f : 0.28f + height * 0.015f;
        float trunkLen = height * (sakura ? 0.32f : 0.42f);
        var lean = new Vector3(R(-0.12f, 0.12f), 1f, R(-0.12f, 0.12f)).normalized;
        var trunkEnd = Branch(b, Vector3.zero, lean, trunkLen, r0, r0 * 0.7f, 0, tips, sakura, height);

        int main = sakura ? 5 : 4;
        for (int i = 0; i < main; i++)
        {
            float az = i * 360f / main + R(-25f, 25f);
            float tilt = sakura ? R(48f, 68f) : R(28f, 45f);    // les cerisiers s'étalent davantage
            var dir = Quaternion.Euler(0, az, 0) * Quaternion.Euler(tilt, 0, 0) * Vector3.up;
            float len = height * (sakura ? R(0.36f, 0.46f) : R(0.3f, 0.4f));
            var start = trunkEnd - lean * R(0f, trunkLen * 0.2f);
            Branch(b, start, dir, len, r0 * 0.55f, r0 * 0.18f, 1, tips, sakura, height);
        }

        // Grappes de feuillage aux extrémités
        var center = Vector3.zero; foreach (var t in tips) center += t.p; center /= Mathf.Max(1, tips.Count);
        center.y -= crown * 0.15f;
        foreach (var t in tips)
        {
            int cards = sakura ? 22 : 15;
            for (int k = 0; k < cards; k++)
            {
                var off = Random3() * t.r;
                // Cartes plus petites pour les cerisiers : moins visibles de près
                float size = (sakura ? R(0.9f, 1.5f) : R(1.3f, 2.1f)) * (crown / 4.5f + 0.4f);
                Card(b, t.p + off, size, center);
            }
        }
        var mesh = Finish(b, name);

        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = basePos;
        go.transform.rotation = Quaternion.Euler(0, R(0, 360), 0);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterials = new[] { sakura ? barkSakura : barkGreen, sakura ? blossomMat : leafMat };
        mr.shadowCastingMode = ShadowCastingMode.On;
        go.isStatic = true;
    }

    /// <summary>Branche courbée (tube effilé) avec sous-branches ; renvoie le point final.</summary>
    static Vector3 Branch(Builder b, Vector3 start, Vector3 dir, float len, float rStart, float rEnd, int level,
        List<(Vector3, float)> tips, bool sakura, float height)
    {
        const int segs = 4;
        var pts = new List<Vector3> { start };
        var d = dir.normalized; var p = start;
        for (int i = 0; i < segs; i++)
        {
            // Courbure : bruit + tendance vers le haut (moins forte pour les cerisiers)
            d = (d + Random3() * 0.35f + Vector3.up * (sakura ? 0.05f : 0.18f)).normalized;
            p += d * (len / segs);
            pts.Add(p);
        }
        Tube(b, pts, rStart, rEnd);

        if (level >= 2)
        {
            tips.Add((p, sakura ? 1.25f : 1.15f));
            return p;
        }
        // Sous-branches
        int subs = level == 0 ? 0 : (sakura ? 3 : 3);
        for (int i = 0; i < subs; i++)
        {
            int at = 2 + i % (segs - 1);
            var basePt = pts[Mathf.Min(at, pts.Count - 1)];
            var sd = (d + Random3() * 0.9f + Vector3.up * (sakura ? 0.1f : 0.35f)).normalized;
            Branch(b, basePt, sd, len * R(0.45f, 0.65f), rEnd * 1.2f, rEnd * 0.35f, level + 1, tips, sakura, height);
        }
        tips.Add((p, sakura ? 1.3f : 1.25f));
        return p;
    }

    static void Tube(Builder b, List<Vector3> pts, float r0, float r1)
    {
        const int sides = 7;
        int baseIndex = b.v.Count;
        float vAcc = 0f;
        for (int i = 0; i < pts.Count; i++)
        {
            var fwd = (i < pts.Count - 1 ? pts[i + 1] - pts[i] : pts[i] - pts[i - 1]).normalized;
            var side = Vector3.Cross(fwd, Mathf.Abs(fwd.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            var up = Vector3.Cross(side, fwd);
            float r = Mathf.Lerp(r0, r1, i / (float)(pts.Count - 1));
            if (i > 0) vAcc += Vector3.Distance(pts[i], pts[i - 1]);
            for (int s = 0; s <= sides; s++)
            {
                float a = s / (float)sides * Mathf.PI * 2f;
                var nrm = side * Mathf.Cos(a) + up * Mathf.Sin(a);
                b.v.Add(pts[i] + nrm * r);
                b.n.Add(nrm);
                b.uv.Add(new Vector2(s / (float)sides * Mathf.Max(0.5f, r * 6.28f) / 1.5f, vAcc / 1.5f));
            }
        }
        for (int i = 0; i < pts.Count - 1; i++)
            for (int s = 0; s < sides; s++)
            {
                int a = baseIndex + i * (sides + 1) + s, c = a + sides + 1;
                b.bark.AddRange(new[] { a, c, a + 1, a + 1, c, c + 1 });
            }
    }

    /// <summary>Carte de feuillage orientée au hasard ; normales « sphériques » depuis le centre de la couronne.</summary>
    static void Card(Builder b, Vector3 c, float size, Vector3 crownCenter)
    {
        var nCard = Random3().normalized;
        if (nCard.sqrMagnitude < 0.01f) nCard = Vector3.up;
        var t1 = Vector3.Cross(nCard, Vector3.up); if (t1.sqrMagnitude < 0.01f) t1 = Vector3.right; t1.Normalize();
        var t2 = Vector3.Cross(nCard, t1);
        float rot = R(0f, 6.28f);
        var ax = (t1 * Mathf.Cos(rot) + t2 * Mathf.Sin(rot)) * size * 0.5f;
        var ay = (-t1 * Mathf.Sin(rot) + t2 * Mathf.Cos(rot)) * size * 0.5f;
        var nOut = (c - crownCenter).normalized;
        var nrm = (nOut * 0.8f + Vector3.up * 0.2f).normalized;
        int i0 = b.v.Count;
        b.v.Add(c - ax - ay); b.v.Add(c + ax - ay); b.v.Add(c + ax + ay); b.v.Add(c - ax + ay);
        for (int k = 0; k < 4; k++) b.n.Add(nrm);
        b.uv.Add(new Vector2(0, 0)); b.uv.Add(new Vector2(1, 0)); b.uv.Add(new Vector2(1, 1)); b.uv.Add(new Vector2(0, 1));
        b.leaves.AddRange(new[] { i0, i0 + 2, i0 + 1, i0, i0 + 3, i0 + 2 });
    }

    static Mesh Finish(Builder b, string name)
    {
        var m = new Mesh { name = name, indexFormat = b.v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
        m.SetVertices(b.v); m.SetNormals(b.n); m.SetUVs(0, b.uv);
        m.subMeshCount = 2;
        m.SetTriangles(b.bark, 0); m.SetTriangles(b.leaves, 1);
        m.RecalculateBounds(); m.RecalculateTangents();
        AssetDatabase.AddObjectToAsset(m, bank);
        return m;
    }

    // =====================================================================
    // Buissons (cartes seules)
    // =====================================================================
    static void MakeBush(string name, Transform parent, Vector3 pos, float width, float height, Material mat, int cards, float cardSize)
    {
        var b = new Builder();
        var center = new Vector3(0, height * 0.35f, 0);
        for (int i = 0; i < cards; i++)
        {
            var p = new Vector3(R(-0.45f, 0.45f) * width, R(0.3f, 0.95f) * height, R(-0.45f, 0.45f) * width * 0.85f);
            // Dôme : on rapproche du centre les points trop hauts sur les bords
            float e = new Vector2(p.x / (width * 0.5f), p.z / (width * 0.45f)).magnitude;
            p.y *= Mathf.Clamp01(1.15f - e * 0.5f);
            Card(b, p, cardSize * R(0.8f, 1.25f), center);
        }
        var mesh = Finish(b, name);
        mesh.subMeshCount = 2;
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, R(0, 360), 0));
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterials = new[] { mat, mat };
        go.isStatic = true;
    }

    static int BorderBushes(Transform parent)
    {
        var terrain = Object.FindAnyObjectByType<Terrain>();
        var blockers = new List<Vector3>();
        foreach (var n in new[] { "Island_Blockout/House", "Island_Blockout/Runes", "Island_Blockout/Lanterns", "Island_Blockout/Torii", "Island_Blockout/Path", "Island_Blockout/Docks", "Markers" })
            foreach (Transform t in GameObject.Find(n).GetComponentsInChildren<Transform>()) blockers.Add(t.position);
        var g = new GameObject("Bushes").transform; g.SetParent(parent, false);
        int count = 0;
        for (int i = 0; i < 600 && count < 70; i++)
        {
            float a = R(0f, 6.283f), k = R(0.62f, 0.9f);
            var p = new Vector3(Mathf.Cos(a) * 28f * k, 0f, Mathf.Sin(a) * 18.5f * k);
            float h = terrain.SampleHeight(p) + terrain.transform.position.y;
            if (h < 1.2f) continue;
            p.y = h - 0.1f;
            bool blocked = false;
            foreach (var bl in blockers) if (new Vector2(bl.x - p.x, bl.z - p.z).sqrMagnitude < 2.6f * 2.6f) { blocked = true; break; }
            if (blocked) continue;
            float w = R(1.4f, 2.6f);
            MakeBush("Bush_" + count, g, p, w, w * R(0.6f, 0.9f), leafMat, 30, 0.75f);
            blockers.Add(p);
            count++;
        }
        return count;
    }

    // =====================================================================
    // Textures de grappes (feuilles / fleurs de cerisier) dessinées par code
    // =====================================================================
    static Texture2D ClusterTexture(string name, bool blossom)
    {
        string path = GenDir + "/" + name + ".png";
        if (!File.Exists(path))
        {
            const int N = 512;
            var acc = new Color[N * N];
            var tr = new Random(blossom ? 5 : 3);
            float Rf(float a, float b) => a + (float)tr.NextDouble() * (b - a);
            Vector2 Blob()
            {
                // Répartition en tache irrégulière (bords qui s'effilochent)
                float ang = Rf(0, 6.283f), rad = Mathf.Pow(Rf(0, 1), 0.6f) * 0.42f;
                return new Vector2(0.5f + Mathf.Cos(ang) * rad, 0.5f + Mathf.Sin(ang) * rad * 0.9f);
            }
            void Leaf(Vector2 c, float len, float wid, float ang, Color col)
            {
                float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
                int x0 = Mathf.Max(0, (int)((c.x - len) * N)), x1 = Mathf.Min(N - 1, (int)((c.x + len) * N));
                int y0 = Mathf.Max(0, (int)((c.y - len) * N)), y1 = Mathf.Min(N - 1, (int)((c.y + len) * N));
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float dx = x / (float)N - c.x, dy = y / (float)N - c.y;
                        float u = (dx * ca + dy * sa) / len, v = (-dx * sa + dy * ca) / wid;   // u ∈ [-1,1] le long
                        if (u < -1 || u > 1) continue;
                        float half = Mathf.Pow(Mathf.Max(0, 1 - u * u), 0.7f) * (u < 0 ? 1f : 0.9f);
                        float e = Mathf.Abs(v) / Mathf.Max(half, 1e-3f);
                        if (e > 1) continue;
                        float a = Mathf.Clamp01((1 - e) * 6f);
                        float shade = 0.82f + 0.22f * (1 - e) - (Mathf.Abs(v) < 0.06f ? 0.12f : 0f) + 0.08f * u;
                        var cc = new Color(col.r * shade, col.g * shade, col.b * shade, 1f);
                        int idx = y * N + x;
                        acc[idx] = Color.Lerp(acc[idx], cc, a);
                        acc[idx].a = Mathf.Max(acc[idx].a, a);
                    }
            }
            if (!blossom)
            {
                for (int i = 0; i < 1100; i++)
                {
                    var c = Blob();
                    float g = Rf(0.38f, 0.62f);
                    var col = Color.HSVToRGB(Rf(0.2f, 0.29f), Rf(0.55f, 0.8f), g);
                    Leaf(c, Rf(0.025f, 0.045f), Rf(0.011f, 0.018f), Rf(0, 6.283f), col);
                }
            }
            else
            {
                // Quelques feuilles bronze-vert sous les fleurs
                for (int i = 0; i < 120; i++)
                    Leaf(Blob(), Rf(0.02f, 0.035f), Rf(0.009f, 0.014f), Rf(0, 6.283f), Color.HSVToRGB(Rf(0.08f, 0.2f), 0.55f, Rf(0.35f, 0.5f)));
                for (int i = 0; i < 430; i++)
                {
                    var c = Blob();
                    float pr = Rf(0.012f, 0.02f);
                    var col = Color.HSVToRGB(Rf(0.96f, 1.0f) % 1f, Rf(0.28f, 0.5f), Rf(0.88f, 1f)); // rose saumon
                    float rot = Rf(0, 6.283f);
                    for (int k = 0; k < 5; k++)
                    {
                        float a = rot + k * 1.2566f;
                        var pc = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * pr * 0.9f;
                        Leaf(pc, pr, pr * 0.75f, a, col);
                    }
                    Leaf(c, pr * 0.35f, pr * 0.35f, 0, new Color(0.75f, 0.25f, 0.35f));   // cœur
                }
            }
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
            var px = new Color32[N * N];
            for (int i = 0; i < px.Length; i++) px[i] = acc[i];
            tex.SetPixels32(px); tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.alphaIsTransparency = true; ti.mipmapEnabled = true; ti.mipMapsPreserveCoverage = true; ti.alphaTestReferenceValue = 0.5f;
            ti.maxTextureSize = 512; ti.wrapMode = TextureWrapMode.Clamp;
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material FoliageMaterial(string name, Texture2D tex, Color tint)
    {
        string path = GenDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", tint);
        m.SetFloat("_Smoothness", 0.15f);
        m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.5f); m.EnableKeyword("_ALPHATEST_ON");
        m.SetFloat("_Cull", 0f); m.doubleSidedGI = true;
        m.renderQueue = (int)RenderQueue.AlphaTest;
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    static float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
    static Vector3 Random3() => new Vector3(R(-1f, 1f), R(-1f, 1f), R(-1f, 1f));
}
