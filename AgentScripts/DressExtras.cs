// Ambiance (recommandations graphiques n° 5 et 6) — régénérable, à lancer après BuildLanterns :
//   unity command script run --file AgentScripts/DressExtras.cs --entry DressExtras.All --timeout 300
// - rayons de soleil factices (plans additifs très transparents, shader KiriNoShima/GodRay) entre le cerisier au rouleau
//   et les flancs ouest de la colline, alignés sur le soleil ;
// - lucioles autour du cerisier au rouleau (plus vives quand la brume est au sol : FireflyGlow) ;
// - algues au pied des poteaux des pontons (manchon vert à la ligne d'eau + quelques filaments) et coquillages sur le fond.
// Tirage aléatoire propre (graine fixe) : le reste de l'île ne bouge pas.
using System.Collections.Generic;
using System.Linq;
using KiriNoShima.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class DressExtras
{
    const string Gen = "Assets/_Project/Art/Generated";
    const string Bank = Gen + "/Extras_Meshes.asset";
    static System.Random rng;
    static float Rn(float a, float b) => a + (float)rng.NextDouble() * (b - a);
    static Mesh bank;
    static Terrain terrain;
    static float G(float x, float z) => terrain.SampleHeight(new Vector3(x, 0, z)) + terrain.transform.position.y;

    public static string All()
    {
        rng = new System.Random(53);
        AssetDatabase.Refresh();
        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Island.unity", OpenSceneMode.Single);
        var old = GameObject.Find("Dressing/Extras"); if (old) Object.DestroyImmediate(old);
        var root = new GameObject("Extras").transform; root.SetParent(GameObject.Find("Dressing").transform, false);
        AssetDatabase.DeleteAsset(Bank);
        bank = new Mesh { name = "Extras_Meshes" }; AssetDatabase.CreateAsset(bank, Bank);
        terrain = Terrain.activeTerrain;
        var log = new List<string> { GodRays(root), Fireflies(root), Docks(root) };
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return string.Join(" ; ", log);
    }

    // =====================================================================
    // Rayons de soleil
    // =====================================================================
    static string GodRays(Transform root)
    {
        var sun = RenderSettings.sun != null ? RenderSettings.sun : Object.FindObjectsByType<Light>().FirstOrDefault(l => l.type == LightType.Directional);
        if (sun == null) return "rayons : pas de soleil";
        string mPath = Gen + "/M_GodRay.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(mPath);
        var sh = Shader.Find("KiriNoShima/GodRay");
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, mPath); }
        m.shader = sh;
        m.SetColor("_Color", new Color(1f, 0.84f, 0.58f) * 1.1f); m.SetFloat("_Intensity", 0.07f); m.SetFloat("_NearFade", 5f); m.SetFloat("_Flicker", 0.3f);
        EditorUtility.SetDirty(m);
        var g = new GameObject("GodRays").transform; g.SetParent(root, false);
        var toSun = -sun.transform.forward;
        // Points où les faisceaux touchent le sol : autour du cerisier au rouleau, du pont et du flanc ouest de la colline
        var feet = new[] { new Vector2(12.8f, -0.8f), new Vector2(14.2f, -7.5f), new Vector2(9.2f, -5.2f), new Vector2(16.3f, -1.6f),
                           new Vector2(11.4f, -9.6f), new Vector2(15.4f, -11.5f), new Vector2(7.6f, -1.2f) };
        int n = 0;
        foreach (var f in feet)
        {
            float L = Rn(13f, 18f), W = Rn(1.2f, 2.6f);
            var go = new GameObject("GodRay"); go.transform.SetParent(g, false);
            go.transform.position = new Vector3(f.x, G(f.x, f.y) - 0.3f, f.y);
            go.transform.rotation = Quaternion.FromToRotation(Vector3.up, toSun) * Quaternion.Euler(0, Rn(0, 90), 0);
            go.AddComponent<MeshFilter>().sharedMesh = RayMesh(L, W);
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            n++;
        }
        return $"{n} rayons de soleil";
    }

    /// <summary>Deux plans en croix le long de l'axe y (0 → L), largeur W ; UV x en travers, y le long.</summary>
    static Mesh RayMesh(float L, float W)
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var nr = new List<Vector3>(); var t = new List<int>();
        foreach (var (ax, nn) in new[] { (Vector3.right, Vector3.forward), (Vector3.forward, Vector3.right) })
        {
            int o = v.Count;
            // le faisceau s'élargit un peu en montant
            v.Add(-ax * W * 0.35f); v.Add(ax * W * 0.35f); v.Add(ax * W * 0.5f + Vector3.up * L); v.Add(-ax * W * 0.5f + Vector3.up * L);
            uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(0, 1));
            for (int k = 0; k < 4; k++) nr.Add(nn);
            t.AddRange(new[] { o, o + 2, o + 1, o, o + 3, o + 2 });
        }
        var m = new Mesh { name = $"GodRay_{L:F1}_{W:F1}" };
        m.SetVertices(v); m.SetUVs(0, uv); m.SetNormals(nr); m.SetTriangles(t, 0); m.RecalculateBounds();
        AssetDatabase.AddObjectToAsset(m, bank);
        return m;
    }

    // =====================================================================
    // Lucioles
    // =====================================================================
    static string Fireflies(Transform root)
    {
        var tree = GameObject.Find("Island_Blockout/Trees/Sakura_Scroll") ?? GameObject.Find("Sakura_Scroll");
        var c = tree != null ? tree.transform.position : new Vector3(10.5f, 0, -2.5f);
        c.y = G(c.x, c.z) + 1.6f;
        string mPath = Gen + "/M_Firefly.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(mPath);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(m, mPath); }
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Gen + "/T_SoftDot.png"));
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 2f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.One);
        m.SetFloat("_ZWrite", 0f); m.SetFloat("_ColorMode", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        m.SetColor("_BaseColor", new Color(2.4f, 2.6f, 1.1f, 1f)); m.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(m);

        var go = new GameObject("Fireflies"); go.transform.SetParent(root, false); go.transform.position = c;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main; main.playOnAwake = true; main.loop = true; main.duration = 5f; main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 8f); main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.12f);
        main.startColor = new Color(0.85f, 1f, 0.45f, 1f);
        main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 60;
        var em = ps.emission; em.rateOverTime = 7f;
        var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(6.5f, 2.6f, 6.5f);
        var no = ps.noise; no.enabled = true; no.strength = 0.45f; no.frequency = 0.45f; no.scrollSpeed = 0.15f; no.octaveCount = 2;
        var col = ps.colorOverLifetime; col.enabled = true;
        var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0.15f, 0.3f), new GradientAlphaKey(1f, 0.45f),
                    new GradientAlphaKey(0.2f, 0.62f), new GradientAlphaKey(1f, 0.78f), new GradientAlphaKey(0f, 1f) });   // clignote
        col.color = gr;
        var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m;
        r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        go.AddComponent<FireflyGlow>();
        return "lucioles au cerisier au rouleau";
    }

    // =====================================================================
    // Algues et coquillages au pied des poteaux des pontons
    // =====================================================================
    static string Docks(Transform root)
    {
        var pontoons = GameObject.Find("Dressing/Props/Pontoons");
        if (pontoons == null) return "pontons introuvables";
        // Poteaux : sommets immergés des modèles de ponton, regroupés par proximité
        var posts = new List<(Vector3 c, float r, int n)>();
        var sums = new List<(Vector3 sum, int n, float minY, List<Vector2> pts)>();
        foreach (var mf in pontoons.GetComponentsInChildren<MeshFilter>())
        {
            var mr = mf.GetComponent<MeshRenderer>(); if (mr == null || !mr.enabled || mf.sharedMesh == null) continue;
            var mtx = mf.transform.localToWorldMatrix;
            foreach (var lv in mf.sharedMesh.vertices)
            {
                var p = mtx.MultiplyPoint3x4(lv);
                if (p.y > -0.12f) continue;
                int k = sums.FindIndex(s => new Vector2(s.sum.x / s.n - p.x, s.sum.z / s.n - p.z).sqrMagnitude < 0.35f * 0.35f);
                if (k < 0) sums.Add((p, 1, p.y, new List<Vector2> { new Vector2(p.x, p.z) }));
                else { var s = sums[k]; s.pts.Add(new Vector2(p.x, p.z)); sums[k] = (s.sum + p, s.n + 1, Mathf.Min(s.minY, p.y), s.pts); }
            }
        }
        foreach (var s in sums)
        {
            if (s.n < 4) continue;
            var c = s.sum / s.n; var c2 = new Vector2(c.x, c.z);
            float r = s.pts.Max(q => (q - c2).magnitude);
            if (r > 0.3f || r < 0.03f) continue;
            posts.Add((new Vector3(c.x, s.minY, c.z), r, s.n));
        }
        var algae = Lit("M_Algae", new Color(0.09f, 0.17f, 0.06f), 0.12f, cull: true);
        var algae2 = Lit("M_AlgaeLight", new Color(0.17f, 0.26f, 0.08f), 0.1f, cull: true);
        var shellM = new[] { Lit("M_Shell", new Color(0.93f, 0.86f, 0.76f), 0.35f), Lit("M_ShellPink", new Color(0.95f, 0.74f, 0.7f), 0.35f) };
        var g = new GameObject("DockAlgae").transform; g.SetParent(root, false);
        int nA = 0, nS = 0;
        foreach (var (c, r, _) in posts)
        {
            float bed = G(c.x, c.z);
            if (bed > 0.05f) continue;   // poteau à sec (sur la plage)
            // Manchon d'algues à la ligne d'eau
            var sleeve = new GameObject("AlgaeSleeve"); sleeve.transform.SetParent(g, false); sleeve.transform.position = new Vector3(c.x, 0f, c.z);
            sleeve.AddComponent<MeshFilter>().sharedMesh = SleeveMesh(r + 0.012f, Mathf.Max(bed, -0.45f), 0.025f, rng.Next(1000));
            var mr = sleeve.AddComponent<MeshRenderer>(); mr.sharedMaterial = rng.NextDouble() < 0.6 ? algae : algae2; mr.shadowCastingMode = ShadowCastingMode.Off;
            sleeve.isStatic = true; nA++;
            // Filaments qui flottent depuis le fond
            int strands = rng.Next(2, 5);
            for (int k = 0; k < strands; k++)
            {
                float a = Rn(0, Mathf.PI * 2f);
                var p = new Vector3(c.x + Mathf.Cos(a) * (r + 0.04f), bed, c.z + Mathf.Sin(a) * (r + 0.04f));
                float L = Mathf.Min(-bed - 0.05f, Rn(0.25f, 0.6f)); if (L < 0.12f) continue;
                var s = new GameObject("AlgaeStrand"); s.transform.SetParent(g, false); s.transform.position = p;
                s.transform.rotation = Quaternion.Euler(0, Rn(0, 360), 0);
                s.AddComponent<MeshFilter>().sharedMesh = StrandMesh(L, Rn(0.025f, 0.045f), rng.Next(1000));
                var sr = s.AddComponent<MeshRenderer>(); sr.sharedMaterial = algae2; sr.shadowCastingMode = ShadowCastingMode.Off;
                s.isStatic = true; nA++;
            }
            // Coquillages sur le fond (visibles par faible profondeur)
            if (bed > -0.9f)
                for (int k = rng.Next(1, 4); k > 0; k--)
                {
                    float a = Rn(0, Mathf.PI * 2f), d = r + Rn(0.08f, 0.45f);
                    var p = new Vector3(c.x + Mathf.Cos(a) * d, 0, c.z + Mathf.Sin(a) * d); p.y = G(p.x, p.z) + 0.005f;
                    var sh = new GameObject("Shell"); sh.transform.SetParent(g, false); sh.transform.position = p;
                    sh.transform.rotation = Quaternion.Euler(Rn(-10, 10), Rn(0, 360), Rn(-10, 10));
                    sh.transform.localScale = Vector3.one * Rn(0.7f, 1.3f);
                    sh.AddComponent<MeshFilter>().sharedMesh = ShellMesh(rng.Next(3));
                    var r2 = sh.AddComponent<MeshRenderer>(); r2.sharedMaterial = shellM[rng.Next(2)]; r2.shadowCastingMode = ShadowCastingMode.Off;
                    sh.isStatic = true; nS++;
                }
        }
        return $"pontons : {posts.Count} poteaux, {nA} algues, {nS} coquillages";
    }

    static Material Lit(string name, Color c, float smooth, bool cull = false)
    {
        string path = Gen + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", 0f); m.enableInstancing = true;
        if (cull) { m.SetFloat("_Cull", 0f); m.doubleSidedGI = true; }
        EditorUtility.SetDirty(m); return m;
    }

    /// <summary>Manchon d'algues : cylindre irrégulier (bord haut dentelé) du fond jusqu'un peu au-dessus de l'eau.</summary>
    static Mesh SleeveMesh(float r, float y0, float y1, int seed)
    {
        var rr = new System.Random(seed);
        const int S = 12;
        var v = new List<Vector3>(); var t = new List<int>();
        for (int s = 0; s <= S; s++)
        {
            float a = s / (float)S * Mathf.PI * 2f, jag = (float)rr.NextDouble() * 0.12f;
            float rad = r * (1f + (float)rr.NextDouble() * 0.12f);
            v.Add(new Vector3(Mathf.Cos(a) * rad, y0, Mathf.Sin(a) * rad));
            v.Add(new Vector3(Mathf.Cos(a) * rad, y1 - jag, Mathf.Sin(a) * rad));
        }
        for (int s = 0; s < S; s++) { int a = s * 2; t.AddRange(new[] { a, a + 1, a + 2, a + 1, a + 3, a + 2 }); }
        var m = new Mesh { name = "AlgaeSleeve_" + seed }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
        AssetDatabase.AddObjectToAsset(m, bank); return m;
    }

    /// <summary>Filament d'algue : ruban vertical ondulé qui s'affine vers le haut (double face par le matériau).</summary>
    static Mesh StrandMesh(float L, float w, int seed)
    {
        var rr = new System.Random(seed); float ph = (float)rr.NextDouble() * 6f;
        const int N = 8;
        var v = new List<Vector3>(); var t = new List<int>();
        for (int i = 0; i <= N; i++)
        {
            float f = i / (float)N, y = f * L, x = Mathf.Sin(f * 5f + ph) * 0.04f * f, hw = w * (1f - 0.8f * f);
            v.Add(new Vector3(x - hw, y, Mathf.Cos(f * 4f + ph) * 0.03f * f)); v.Add(new Vector3(x + hw, y, Mathf.Cos(f * 4f + ph) * 0.03f * f));
        }
        for (int i = 0; i < N; i++) { int a = i * 2; t.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 }); }
        var m = new Mesh { name = "AlgaeStrand_" + seed }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
        AssetDatabase.AddObjectToAsset(m, bank); return m;
    }

    static readonly Dictionary<int, Mesh> shells = new Dictionary<int, Mesh>();
    /// <summary>Coquille Saint-Jacques stylisée : éventail bombé à côtes rayonnantes, avec deux « oreilles » à la charnière.</summary>
    static Mesh ShellMesh(int variant)
    {
        if (shells.TryGetValue(variant, out var cached) && cached != null) return cached;
        const int Ribs = 18, Rings = 5;
        float R = 0.045f + variant * 0.012f;
        var v = new List<Vector3>(); var t = new List<int>();
        v.Add(Vector3.zero);
        for (int k = 1; k <= Rings; k++)
        {
            float f = k / (float)Rings;
            for (int i = 0; i <= Ribs; i++)
            {
                float a = Mathf.Lerp(-1.15f, 1.15f, i / (float)Ribs);
                float rib = 1f + 0.06f * Mathf.Cos(i * Mathf.PI);              // côtes
                float rad = R * f * rib;
                float h = R * 0.35f * Mathf.Sin(f * Mathf.PI * 0.85f) * (0.75f + 0.25f * Mathf.Cos(i * Mathf.PI));
                v.Add(new Vector3(Mathf.Sin(a) * rad, h, Mathf.Cos(a) * rad));
            }
        }
        int W = Ribs + 1;
        for (int i = 0; i < Ribs; i++) t.AddRange(new[] { 0, 1 + i, 2 + i });
        for (int k = 0; k < Rings - 1; k++)
            for (int i = 0; i < Ribs; i++)
            {
                int a = 1 + k * W + i, b = a + 1, c = a + W, d = c + 1;
                t.AddRange(new[] { a, c, b, b, c, d });
            }
        // oreilles
        int o = v.Count;
        v.Add(new Vector3(-R * 0.35f, 0.002f, -R * 0.05f)); v.Add(new Vector3(R * 0.35f, 0.002f, -R * 0.05f)); v.Add(new Vector3(0, 0.004f, R * 0.18f));
        t.AddRange(new[] { o, o + 2, o + 1 });
        var m = new Mesh { name = "Shell_" + variant }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
        AssetDatabase.AddObjectToAsset(m, bank); shells[variant] = m; return m;
    }
}
