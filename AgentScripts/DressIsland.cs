// Phase 4 — « Habillage » semi-réaliste de l'île (régénérable). À lancer APRÈS BuildIsland, AVANT BuildPlayer :
//   unity command script run --file AgentScripts/DressIsland.cs --entry DressIsland.All --timeout 600
// - Terrain Unity (hauteurs relevées sur le maillage du blockout) peint par pente / altitude ;
// - rochers du rivage, rochers semés et galets : modèles stylisés Holotna (Rock01, Rock02, Pebbles01) ;
// - sols du terrain : textures Ground01/02/03 du package Holotna ; herbe et lupins en détails de terrain ;
// - UV à l'échelle réelle (1 répétition = TileM mètres) sur toutes les primitives et maillages générés ;
// - matériaux PBR (planches de cèdre, tuiles grises, pierre moussue…) ;
// - végétation basse Holotna (buissons, herbe, fleurs) ; ciel HDRI ; soleil doré et ombres ; post-traitement ; éclairage d'ambiance.
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Random = System.Random;

public static class DressIsland
{
    const string ScenePath = "Assets/_Project/Scenes/Island.unity";
    const string PH = "Assets/_Project/Art/External/PolyHaven";
    const string PHMat = "Assets/_Project/Art/Materials/PolyHaven";
    const string GenDir = "Assets/_Project/Art/Generated";
    const string MeshBank = GenDir + "/Island_Meshes.asset";
    public const float SkyRotation = 160f;   // zone lumineuse de l'HDRI au lacet ≈ 40° − rotation → −120° (sud-ouest), comme le soleil

    static Random rng;
    static Mesh bankRoot;
    static readonly Dictionary<string, Mesh> meshCache = new Dictionary<string, Mesh>();

    public static string All()
    {
        rng = new Random(7);
        AssetDatabase.Refresh();   // importe les shaders / textures ajoutés sur le disque
        meshCache.Clear();
        if (!AssetDatabase.IsValidFolder(GenDir)) AssetDatabase.CreateFolder("Assets/_Project/Art", "Generated");
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        var root = GameObject.Find("Island_Blockout").transform;
        var old = GameObject.Find("Dressing"); if (old) Object.DestroyImmediate(old);
        var dressing = new GameObject("Dressing").transform;

        // Banque de maillages générés (un seul asset)
        AssetDatabase.DeleteAsset(MeshBank);
        bankRoot = new Mesh { name = "Island_Meshes" };
        AssetDatabase.CreateAsset(bankRoot, MeshBank);

        var log = new List<string>();
        var terrain = MakeTerrain(root, dressing); log.Add("terrain");
        Rocks(root); log.Add("rochers");
        Materials(root); log.Add("matériaux");
        cornerBlockers.Clear();
        log.Add(Hill(dressing, terrain));
        Vegetation(dressing, terrain); log.Add("végétation");
        SkyAndLight(); log.Add("ciel et lumière");
        Water(root); log.Add("eau");
        PostProcess(dressing); log.Add("post-traitement");
        RenderPipelineSettings(); log.Add("URP");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        // (Éclairage d'ambiance : précalculé en fin de chaîne par AgentScripts/BakeLighting.cs)
        return string.Join(", ", log) + $" | maillages générés : {meshCache.Count}";
    }

    // =====================================================================
    // Terrain
    // =====================================================================
    static Terrain MakeTerrain(Transform root, Transform dressing)
    {
        var meshGo = root.Find("Terrain").gameObject;
        const int res = 257;
        var size = new Vector3(100f, 14f, 72f);
        var origin = new Vector3(-50f, -3.5f, -36f);

        // Couches : herbe, sous-bois, roche, sable. Les trois premières sont les sols stylisés du package Holotna
        // (Ground01 herbe, Ground03 terre olive, Ground02 roche grise), accordés à l'herbe et aux rochers du package.
        var layers = new[]
        {
            HLayer("Ground01", 6f, new Vector4(1.45f, 1.45f, 1.15f, 1f)),   // vert plus vif (référence References/herbes.png)
            HLayer("Ground03", 5f, new Vector4(1.15f, 1.1f, 1f, 1f)),
            HLayer("Ground02", 7f, new Vector4(1.05f, 1.02f, 1f, 1f)),
            SandLayer()
        };
        // (Couches créées AVANT le TerrainData : un CreateAsset ultérieur rechargeait le TerrainData depuis le disque,
        //  vide — terrain plat de 256 × 1 × 256.)
        // L'asset est créé AVANT de peindre : les textures de mélange (splat) deviennent alors des sous-assets
        // et sont sauvegardées avec lui (sinon la peinture est perdue au rechargement de la scène).
        string tdPath = GenDir + "/Island_TerrainData.asset";
        AssetDatabase.DeleteAsset(tdPath);
        var td = new TerrainData { heightmapResolution = res };
        AssetDatabase.CreateAsset(td, tdPath);
        td.size = size;
        var heights = new float[res, res];
        var col = meshGo.GetComponent<MeshCollider>();
        for (int j = 0; j < res; j++)
            for (int i = 0; i < res; i++)
            {
                float x = origin.x + i * size.x / (res - 1), z = origin.z + j * size.z / (res - 1);
                float h = -3.2f;
                if (col.Raycast(new Ray(new Vector3(x, 50f, z), Vector3.down), out var hit, 100f)) h = hit.point.y;
                // Fond du lac irrégulier au-delà du maillage
                h += 0.15f * (Mathf.PerlinNoise(x * 0.3f, z * 0.3f) - 0.5f);
                heights[j, i] = Mathf.Clamp01((h - origin.y) / size.y);
            }
        td.SetHeights(0, 0, heights);

        td.terrainLayers = layers;
        td.alphamapResolution = 256;
        int ar = td.alphamapResolution;
        var alpha = new float[ar, ar, 4];
        var house = GameObject.Find("Island_Blockout/House/Walls").transform.position;
        var pathStones = GameObject.Find("Island_Blockout/Path").GetComponentsInChildren<Transform>().Skip(1).Select(t => t.position).ToArray();
        // Chemin de terre de la colline (sous les pavés)
        var hillPath = GameObject.Find("Island_Blockout/Hill/Path").transform.Cast<Transform>().Select(t => new Vector3(t.position.x, t.localScale.x, t.position.z)).ToArray();
        for (int j = 0; j < ar; j++)
            for (int i = 0; i < ar; i++)
            {
                float u = (i + 0.5f) / ar, v = (j + 0.5f) / ar;
                float x = origin.x + u * size.x, z = origin.z + v * size.z;
                float h = td.GetInterpolatedHeight(u, v) + origin.y;
                float steep = td.GetSteepness(u, v);
                float n = Mathf.PerlinNoise(x * 0.18f + 3f, z * 0.18f + 9f);

                float sand = Mathf.InverseLerp(0.55f, 0.1f, h);
                // Sous l'eau : fond vaseux sombre (terre olive) plutôt que le sable clair de la plage
                float mud = Mathf.InverseLerp(0.12f, -0.3f, h);
                sand = Mathf.Max(sand, Mathf.InverseLerp(1.14f, 0.96f, PondD(x, z)));   // fond et berge du bassin de la cascade
                if (OnBeach(x, z)) sand = Mathf.Max(sand, Mathf.InverseLerp(1.25f, 0.95f, h) * Mathf.Lerp(0.75f, 1f, n));   // plage nord-est
                float rock = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(24f, 38f, steep)) * (1f - sand);
                // Sous-bois : autour de la maison, le long du chemin, taches de bruit
                float dHouse = Vector2.Distance(new Vector2(x, z), new Vector2(house.x, house.z));
                float nearPath = 0f;
                foreach (var p in pathStones) { float d = Vector2.Distance(new Vector2(x, z), new Vector2(p.x, p.z)); if (d < 1.4f) nearPath = Mathf.Max(nearPath, 1f - d / 1.4f); }
                float dirt = 0f;
                foreach (var hp in hillPath) { float d = Vector2.Distance(new Vector2(x, z), new Vector2(hp.x, hp.z)); if (d < hp.y + 0.5f) dirt = Mathf.Max(dirt, Mathf.InverseLerp(hp.y + 0.5f, hp.y - 0.2f, d)); }
                float forest = Mathf.Clamp01(Mathf.InverseLerp(8f, 5f, dHouse) * 0.8f + nearPath * 0.7f + Mathf.InverseLerp(0.62f, 0.8f, n) * 0.6f);
                forest *= (1f - rock) * (1f - sand);
                if (dirt > 0f) { forest = Mathf.Max(forest, dirt); rock *= 1f - dirt; }
                forest = Mathf.Max(forest, mud); sand *= 1f - mud;
                float grass = Mathf.Max(0f, 1f - sand - rock - forest);
                float sum = grass + forest + rock + sand + 1e-5f;
                alpha[j, i, 0] = grass / sum; alpha[j, i, 1] = forest / sum; alpha[j, i, 2] = rock / sum; alpha[j, i, 3] = sand / sum;
            }
        td.SetAlphamaps(0, 0, alpha);
        foreach (var tex in td.alphamapTextures)
            if (!AssetDatabase.Contains(tex)) AssetDatabase.AddObjectToAsset(tex, td);
        EditorUtility.SetDirty(td);
        AssetDatabase.SaveAssets();

        var tgo = Terrain.CreateTerrainGameObject(td);
        tgo.name = "Terrain";
        tgo.transform.SetParent(dressing, false);
        tgo.transform.position = origin;
        var t = tgo.GetComponent<Terrain>();
        string tmPath = GenDir + "/M_Terrain.mat";
        var tm = AssetDatabase.LoadAssetAtPath<Material>(tmPath);
        if (tm == null) { tm = new Material(Shader.Find("Universal Render Pipeline/Terrain/Lit")); AssetDatabase.CreateAsset(tm, tmPath); }
        tm.DisableKeyword("_MASKMAP"); tm.EnableKeyword("_NORMALMAP");
        t.materialTemplate = tm;
        t.heightmapPixelError = 3f;
        t.basemapDistance = 150f;
        t.drawInstanced = true;
        t.shadowCastingMode = ShadowCastingMode.On;
        tgo.isStatic = true;

        // L'ancien maillage du blockout ne sert plus qu'à la mesure : on le supprime.
        Object.DestroyImmediate(meshGo);
        return t;
    }

    /// <summary>Couche de terrain à partir d'une texture de sol du package Holotna (couleur seule, sans normale).</summary>
    static TerrainLayer HLayer(string id, float tile, Vector4 remap)
    {
        string path = GenDir + "/TL_H_" + id + ".terrainlayer";
        var l = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
        if (l == null) { l = new TerrainLayer(); AssetDatabase.CreateAsset(l, path); }
        l.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{KiriNoShima.EditorTools.HolotnaVegetation.Root}/Misc/{id}.png");
        l.normalMapTexture = null; l.maskMapTexture = null;
        l.tileSize = new Vector2(tile, tile);
        l.smoothness = 0.05f; l.metallic = 0f;
        l.diffuseRemapMin = Vector4.zero; l.diffuseRemapMax = remap;
        EditorUtility.SetDirty(l);
        return l;
    }

    /// <summary>Couche de terrain à partir d'un matériau ambientCG (CC0).</summary>
    static TerrainLayer AcgLayer(string id, float tile)
    {
        const string A = "Assets/_Project/Art/External/ambientCG";
        string path = GenDir + "/TL_" + id + ".terrainlayer";
        var l = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
        if (l == null) { l = new TerrainLayer(); AssetDatabase.CreateAsset(l, path); }
        l.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{A}/{id}/{id}_1K-JPG_Color.jpg");
        l.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{A}/{id}/{id}_1K-JPG_NormalGL.jpg");
        l.maskMapTexture = null;   // limite de 16 unités de texture en WebGL (voir Layer)
        l.tileSize = new Vector2(tile, tile);
        l.normalScale = 1f; l.smoothness = 0.1f; l.metallic = 0f;
        l.maskMapRemapMin = Vector4.zero; l.maskMapRemapMax = new Vector4(1, 1, 1, 0.5f);
        l.diffuseRemapMin = Vector4.zero; l.diffuseRemapMax = new Vector4(1.05f, 1.08f, 0.95f, 1f);
        EditorUtility.SetDirty(l);
        return l;
    }

    /// <summary>
    /// Sable très clair de la plage : texture générée par code (tuilable : grain fin + ondulations douces), 512 px.
    /// </summary>
    /// <summary>Copie du matériau du pont cassé pour les pavés (même texture, un peu plus clair).</summary>
    static Material PaverMaterial()
    {
        string path = GenDir + "/M_PathPaver.mat";
        var src = AssetDatabase.LoadAssetAtPath<Material>(GenDir + "/M_BridgeRockBroken.mat");
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(src); AssetDatabase.CreateAsset(m, path); } else m.CopyPropertiesFromMaterial(src);
        m.SetColor("_BaseColor", new Color(1.08f, 1.08f, 1.06f));
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>
    /// Pavé arrondi (1 × 1 × 1, pivot au bas) : contour en carré arrondi, chanfrein doux en haut, dessus un peu bombé,
    /// léger bruit par variante. UV dans l'atlas du pont : dessus = zone grise du tablier, flancs = pierres verticales.
    /// </summary>
    static Mesh PaverMesh(int variant, bool mossy = false)
    {
        string key = "PathPaver_" + variant + (mossy ? "_Moss" : "");
        if (meshCache.TryGetValue(key, out var cached)) return cached;
        var r = new Random(91 + variant);
        const int N = 20;
        Vector2 Ring(int k, float shrink)
        {
            float a = k * Mathf.PI * 2f / N, c = Mathf.Cos(a), s = Mathf.Sin(a);
            // super-ellipse (n = 4) : carré aux coins arrondis
            float x = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 0.5f), z = Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 0.5f);
            return new Vector2(x, z) * 0.5f * shrink;
        }
        float[] jit = new float[N]; for (int k = 0; k < N; k++) jit[k] = 1f + ((float)r.NextDouble() - 0.5f) * 0.1f;
        var rings = new[] { (y: 0f, k: 0.96f), (y: 0.7f, k: 1f), (y: 0.92f, k: 0.9f), (y: 1f, k: 0.72f) };
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); var moss = new List<int>();
        Vector2 TopUV(Vector2 p) => new Vector2(0.36f + (p.x + 0.5f) * 0.16f, 0.05f + (p.y + 0.5f) * 0.1f);
        for (int ri = 0; ri < rings.Length - 1; ri++)
            for (int k = 0; k < N; k++)
            {
                int k1 = (k + 1) % N;
                var a0 = Ring(k, rings[ri].k * jit[k]); var a1 = Ring(k1, rings[ri].k * jit[k1]);
                var b0 = Ring(k, rings[ri + 1].k * jit[k]); var b1 = Ring(k1, rings[ri + 1].k * jit[k1]);
                int o = v.Count;
                v.Add(new Vector3(a0.x, rings[ri].y, a0.y)); v.Add(new Vector3(a1.x, rings[ri].y, a1.y));
                v.Add(new Vector3(b1.x, rings[ri + 1].y, b1.y)); v.Add(new Vector3(b0.x, rings[ri + 1].y, b0.y));
                float u0 = 0.12f + k / (float)N * 0.07f, u1 = 0.12f + (k + 1) / (float)N * 0.07f;
                float va = 0.5f + rings[ri].y * 0.12f, vb = 0.5f + rings[ri + 1].y * 0.12f;
                uv.Add(new Vector2(u0, va)); uv.Add(new Vector2(u1, va)); uv.Add(new Vector2(u1, vb)); uv.Add(new Vector2(u0, vb));
                (mossy && ri >= 1 ? moss : t).AddRange(new[] { o, o + 2, o + 1, o, o + 3, o + 2 });   // moussu : chanfrein vert
            }
        // Dessus bombé
        int c0 = v.Count; v.Add(new Vector3(0, 1.06f, 0)); uv.Add(TopUV(Vector2.zero));
        var top = rings[rings.Length - 1];
        for (int k = 0; k < N; k++) { var q = Ring(k, top.k * jit[k]); v.Add(new Vector3(q.x, top.y, q.y)); uv.Add(TopUV(q)); }
        for (int k = 0; k < N; k++) t.AddRange(new[] { c0, c0 + 1 + (k + 1) % N, c0 + 1 + k });
        var m = new Mesh { name = key }; m.SetVertices(v); m.SetUVs(0, uv);
        if (mossy) { m.subMeshCount = 2; m.SetTriangles(t, 0); m.SetTriangles(moss, 1); } else m.SetTriangles(t, 0);
        m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
        AssetDatabase.AddObjectToAsset(m, bankRoot); meshCache[key] = m;
        return m;
    }

    /// <summary>Mousse des pavés moussus (même texture que la mousse des lanternes, vert du pont).</summary>
    static Material PaverMossMaterial()
    {
        string path = GenDir + "/M_PathPaverMoss.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{KiriNoShima.EditorTools.HolotnaVegetation.Root}/Misc/Ground01.png"));
        m.SetTextureScale("_BaseMap", new Vector2(6f, 6f));
        m.SetColor("_BaseColor", new Color(0.5f, 0.68f, 0.3f)); m.SetFloat("_Metallic", 0f); m.SetFloat("_Smoothness", 0.05f);
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    static TerrainLayer SandLayer()
    {
        string tPath = GenDir + "/T_LightSand.png";
        if (!System.IO.File.Exists(tPath))
        {
            const int N = 512;
            var tex = new Texture2D(N, N, TextureFormat.RGB24, false);
            var px = new Color[N * N];
            var r = new Random(77);
            float[] grain = new float[N * N];
            for (int i = 0; i < grain.Length; i++) grain[i] = (float)r.NextDouble();
            float G2(int x, int y) => grain[((y + N) % N) * N + (x + N) % N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = x * 2f * Mathf.PI / N, v = y * 2f * Mathf.PI / N;
                    float ripple = 0.5f + 0.25f * Mathf.Sin(u * 3f + Mathf.Sin(v * 2f) * 1.5f) + 0.25f * Mathf.Sin(v * 5f + u * 2f);
                    float g = (G2(x, y) * 2f + G2(x + 1, y) + G2(x, y + 1) + G2(x - 1, y) + G2(x, y - 1)) / 6f;   // grain un peu flou
                    float speck = G2(x * 7 + 3, y * 5 + 1) > 0.985f ? -0.12f : 0f;                              // quelques grains sombres
                    float k = 0.9f + 0.07f * ripple + 0.1f * (g - 0.5f) + speck;
                    px[y * N + x] = new Color(0.95f * k, 0.89f * k, 0.76f * k);
                }
            tex.SetPixels(px); tex.Apply();
            System.IO.File.WriteAllBytes(tPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(tPath, ImportAssetOptions.ForceSynchronousImport);
        }
        string path = GenDir + "/TL_LightSand.terrainlayer";
        var l = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
        if (l == null) { l = new TerrainLayer(); AssetDatabase.CreateAsset(l, path); }
        l.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(tPath);
        l.normalMapTexture = null; l.maskMapTexture = null;
        l.tileSize = new Vector2(3f, 3f);
        l.smoothness = 0.05f; l.metallic = 0f;
        l.diffuseRemapMin = Vector4.zero; l.diffuseRemapMax = Vector4.one;
        EditorUtility.SetDirty(l);
        return l;
    }

    static TerrainLayer Layer(string id, float tile)
    {
        string path = GenDir + "/TL_" + id + ".terrainlayer";
        var l = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
        if (l == null) { l = new TerrainLayer(); AssetDatabase.CreateAsset(l, path); }
        l.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{PH}/{id}/{id}_diff_1k.jpg");
        l.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{PH}/{id}/{id}_nor_gl_1k.jpg");
        // Pas de masque : 4 couches × (couleur + normale + masque) dépassent les 16 unités de texture de WebGL
        l.maskMapTexture = null;
        l.tileSize = new Vector2(tile, tile);
        l.normalScale = 1f;
        l.smoothness = 0.12f; l.metallic = 0f;
        // Le masque (R métal, G AO, B hauteur=0, A lissé) est déjà au format du Terrain URP.
        l.maskMapRemapMin = new Vector4(0, 0, 0, 0); l.maskMapRemapMax = new Vector4(1, 1, 1, 0.6f);
        // Teinte : l'herbe Poly Haven est un peu jaune sous un soleil doré → on la verdit
        l.diffuseRemapMin = Vector4.zero;
        l.diffuseRemapMax = id == "leafy_grass" ? new Vector4(0.6f, 0.95f, 0.42f, 1f)
                          : id == "coast_sand_01" ? new Vector4(0.42f, 0.42f, 0.36f, 1f)   // fond vaseux sombre
                          : Vector4.one;
        EditorUtility.SetDirty(l);
        return l;
    }

    // =====================================================================
    // Rochers : modèles stylisés Holotna (Rock01, Rock02) à la place des sphères (la collision sphérique est conservée)
    // =====================================================================
    static void Rocks(Transform root)
    {
        var mats = new[] { "Rock01A", "Rock01B", "Rock01C" }
            .Select(n => KiriNoShima.EditorTools.HolotnaVegetation.Mat("M_H_" + n, n)).ToArray();
        var pieces = new List<(Mesh mesh, Quaternion rot, Material mat)>();
        foreach (var id in new[] { "Rock01", "Rock02" })
        {
            var mf = KiriNoShima.EditorTools.HolotnaVegetation.Prefab(id).GetComponentsInChildren<MeshFilter>().First(f => f.name.EndsWith("_LOD0"));
            foreach (var m in mats) pieces.Add((mf.sharedMesh, mf.transform.rotation, m));
        }
        var rocks = root.Find("Rocks");
        foreach (Transform s in rocks.Cast<Transform>().ToList())
        {
            var mr = s.GetComponent<MeshRenderer>(); if (mr == null) continue;
            var p = pieces[rng.Next(pieces.Count)];
            // Taille visée = taille de la sphère du blockout, un peu plus grande (les rochers sont moins pleins)
            Vector3 target = s.localScale * 0.95f;
            var go = new GameObject("RockModel");
            go.transform.SetParent(rocks, false);           // frère de la sphère : pas d'échelle non uniforme héritée
            var yaw = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
            go.transform.rotation = yaw * p.rot;
            go.AddComponent<MeshFilter>().sharedMesh = p.mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = p.mat;
            go.transform.localScale = Vector3.one;
            var b = r.bounds;
            float k = (target.x / Mathf.Max(b.size.x, 0.01f) + target.y / Mathf.Max(b.size.y, 0.01f) + target.z / Mathf.Max(b.size.z, 0.01f)) / 3f;
            go.transform.localScale = Vector3.one * k;
            // Centre sur la sphère en XZ, bas du rocher un peu enfoncé dans le sol
            var nb = r.bounds;
            go.transform.position += new Vector3(s.position.x - nb.center.x, s.position.y - s.localScale.y * 0.4f - nb.min.y, s.position.z - nb.center.z);
            // Anneau extérieur (à moitié dans l'eau) : pas d'ombre portée
            if (s.position.y < 0.6f) r.shadowCastingMode = ShadowCastingMode.Off;
            Object.DestroyImmediate(mr);
            Object.DestroyImmediate(s.GetComponent<MeshFilter>());
            go.isStatic = true;
        }
    }

    /// <summary>
    /// Extrait un niveau de LOD (généré à l'import, Unity 6.2+) dans un maillage autonome, mis en cache
    /// dans la banque de maillages. Les sommets inutilisés sont conservés (simple et sans risque).
    /// </summary>
    static Mesh LodMesh(Mesh src, int lod)
    {
        if (src.lodCount <= 1) return src;
        lod = Mathf.Clamp(lod, 0, src.lodCount - 1);
        string key = $"{src.name}_LOD{lod}";
        if (meshCache.TryGetValue(key, out var cached)) return cached;
        var range = src.GetLod(0, lod);
        var all = new List<int>();
        using (var data = Mesh.AcquireReadOnlyMeshData(src))
        {
            var md = data[0];
            if (md.indexFormat == IndexFormat.UInt16) { var ib = md.GetIndexData<ushort>(); for (int i = 0; i < (int)range.indexCount; i++) all.Add(ib[(int)range.indexStart + i]); }
            else { var ib = md.GetIndexData<uint>(); for (int i = 0; i < (int)range.indexCount; i++) all.Add((int)ib[(int)range.indexStart + i]); }
        }
        // Compactage : on ne garde que les sommets utilisés par ce niveau de détail
        int baseVertex = src.GetSubMesh(0).baseVertex;
        var sv = src.vertices; var sn = src.normals; var st = src.tangents; var su = src.uv;
        var remap = new Dictionary<int, int>();
        var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<Vector4>(); var u = new List<Vector2>();
        var tri = new List<int>(all.Count);
        foreach (var i0 in all)
        {
            int i = i0 + baseVertex;
            if (!remap.TryGetValue(i, out var j))
            {
                j = v.Count; remap[i] = j;
                v.Add(sv[i]); if (sn.Length > 0) n.Add(sn[i]); if (st.Length > 0) t.Add(st[i]); if (su.Length > 0) u.Add(su[i]);
            }
            tri.Add(j);
        }
        var m = new Mesh { name = key, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
        m.SetVertices(v); if (n.Count > 0) m.SetNormals(n); if (t.Count > 0) m.SetTangents(t); if (u.Count > 0) m.SetUVs(0, u);
        m.SetTriangles(tri, 0);
        m.RecalculateBounds();
        AssetDatabase.AddObjectToAsset(m, bankRoot);
        meshCache[key] = m;
        return m;
    }

    // =====================================================================
    // Matériaux et UV à l'échelle réelle
    // =====================================================================
    static Material PHM(string id) => AssetDatabase.LoadAssetAtPath<Material>($"{PHMat}/M_{id}.mat");

    static Material Variant(string name, string baseId, Color tint, float smooth = 1f)
    {
        string path = GenDir + "/M_" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(PHM(baseId)); AssetDatabase.CreateAsset(m, path); }
        else m.CopyPropertiesFromMaterial(PHM(baseId));
        m.SetColor("_BaseColor", tint);
        m.SetFloat("_Smoothness", smooth);
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    static void Materials(Transform root)
    {
        // Correspondance matériau du blockout → matériau PBR, et taille d'une répétition de texture (m)
        var map = new Dictionary<string, (Material m, float tile)>
        {
            { "M_Planks",       (Variant("DockPlanks", "dark_wooden_planks", new Color(0.85f, 0.78f, 0.7f)), 1.6f) },
            { "M_WoodDark",     (Variant("WoodDark", "japanese_cedar_planks", new Color(0.42f, 0.27f, 0.18f)), 1.8f) },
            { "M_WoodLight",    (Variant("WoodFloor", "hinoki_planks", new Color(0.8f, 0.66f, 0.5f)), 1.6f) },
            { "M_RoofTiles",    (Variant("Roof", "grey_roof_tiles", new Color(0.62f, 0.64f, 0.68f)), 2.2f) },
            { "M_Shoji",        (Variant("Plaster", "white_plaster_rough_01", new Color(0.95f, 0.92f, 0.84f)), 1.5f) },
            { "M_PathStone",    (Variant("PathStone", "rock_surface", new Color(0.9f, 0.9f, 0.88f)), 1.2f) },
            { "M_LanternStone", (Variant("LanternStone", "lichen_rock", new Color(0.95f, 0.95f, 0.92f)), 1.0f) },
            { "M_LanternMossy", (Variant("LanternMossy", "mossy_rock", Color.white), 1.0f) },
            { "M_RuneStone",    (Variant("RuneStone", "mossy_rock", new Color(0.85f, 0.9f, 0.85f)), 1.4f) },
            { "M_RunePlate",    (Variant("RunePlate", "lichen_rock", new Color(0.45f, 0.45f, 0.45f)), 0.8f) },
            { "M_EarthBlock",   (Variant("EarthBlock", "rock_surface", new Color(0.8f, 0.78f, 0.72f)), 1.0f) },
            { "M_ToriiRed",     (Variant("ToriiLacquer", "japanese_cedar_planks", new Color(0.85f, 0.2f, 0.12f), 0.6f), 2.0f) },
            { "M_ToriiBlack",   (Variant("ToriiBlack", "japanese_cedar_planks", new Color(0.12f, 0.11f, 0.1f), 0.6f), 2.0f) },
        };
        foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            var cur = r.sharedMaterial; if (cur == null) continue;
            if (!map.TryGetValue(cur.name, out var target)) continue;
            r.sharedMaterial = target.m;
            var mf = r.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null) mf.sharedMesh = WorldUV(mf.sharedMesh, r.transform.lossyScale, target.tile);
        }
    }

    /// <summary>
    /// Copie d'un maillage avec des UV « en mètres » (projection boîte selon la normale),
    /// en tenant compte de l'échelle de l'objet : une répétition de texture = <paramref name="tile"/> mètres.
    /// Les copies sont mises en cache par (maillage, échelle) et rangées dans un seul asset.
    /// </summary>
    static Mesh WorldUV(Mesh src, Vector3 scale, float tile)
    {
        string key = $"{src.name}_{scale.x:F2}_{scale.y:F2}_{scale.z:F2}_{tile:F2}";
        if (meshCache.TryGetValue(key, out var cached)) return cached;
        var m = Object.Instantiate(src);
        m.name = key;
        var v = m.vertices; var n = m.normals;
        if (n == null || n.Length != v.Length) { m.RecalculateNormals(); n = m.normals; }
        var uv = new Vector2[v.Length];
        for (int i = 0; i < v.Length; i++)
        {
            var p = Vector3.Scale(v[i], scale) / tile;
            var a = new Vector3(Mathf.Abs(n[i].x * scale.y * scale.z), Mathf.Abs(n[i].y * scale.x * scale.z), Mathf.Abs(n[i].z * scale.x * scale.y));
            if (a.y >= a.x && a.y >= a.z) uv[i] = new Vector2(p.x, p.z);
            else if (a.x >= a.z) uv[i] = new Vector2(p.z, p.y);
            else uv[i] = new Vector2(p.x, p.y);
        }
        m.uv = uv;
        m.RecalculateTangents();
        AssetDatabase.AddObjectToAsset(m, bankRoot);
        meshCache[key] = m;
        return m;
    }

    // =====================================================================
    // Végétation basse Holotna (Asset Store) : petits buissons, rochers et galets semés,
    // herbe dense et lupins en « détails » de terrain (instanciés : des milliers d'exemplaires, peu d'appels de dessin).
    // Référence visée : References/herbes.png.
    // =====================================================================
    static readonly List<(Vector3 p, float r)> cornerBlockers = new List<(Vector3 p, float r)>();
    /// <summary>Distance normalisée au centre du bassin de la cascade (1 = bord de l'eau ; repère posé par BuildIsland).</summary>
    static Transform pondT;
    static float PondD(float x, float z)
    {
        if (pondT == null) { var mk = GameObject.Find("Island_Blockout/GardenPond"); if (mk == null) return 99f; pondT = mk.transform; }
        var t = pondT; float u = (x - t.position.x) / t.localScale.x, v = (z - t.position.z) / t.localScale.z;
        return Mathf.Sqrt(u * u + v * v);
    }
    /// <summary>Plage nord-est (même règle que BuildIsland.OnBeach, lue sur le repère du plateau).</summary>
    static bool OnBeach(float x, float z)
    {
        var pl = GameObject.Find("Island_Blockout/Hill/Plateau").transform;
        return x > 15.5f && z > 3f && new Vector2(x - pl.position.x, z - pl.position.z).magnitude > pl.localScale.z - 0.5f;
    }

    // =====================================================================
    // Colline du Vent (escaliers de pierre) et grotte de la Terre (repères Island_Blockout/Hill posés par BuildIsland).
    // La grotte n'est pas creusée dans le relief : le terrain est percé (trous) là où sa surface traverse le volume de
    // la grotte (entrée en faille), et une coque de roche fermée (sol, parois, plafond, linteau) forme l'intérieur.
    // =====================================================================
    static string Hill(Transform dressing, Terrain terrain)
    {
        var hill = GameObject.Find("Island_Blockout/Hill").transform;
        var parent = new GameObject("Hill").transform; parent.SetParent(dressing, false);
        float G(float x, float z) => terrain.SampleHeight(new Vector3(x, 0, z)) + terrain.transform.position.y;
        float Rn(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        var ground02 = AssetDatabase.LoadAssetAtPath<Texture2D>($"{KiriNoShima.EditorTools.HolotnaVegetation.Root}/Misc/Ground02.png");
        Material LitMat(string name, Color c, float smooth)
        {
            string path = GenDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.shader = Shader.Find("Universal Render Pipeline/Lit");
            m.SetTexture("_BaseMap", ground02); m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        // ---------------- Escaliers ----------------
        var stairMat = LitMat("M_StairStone", new Color(0.78f, 0.79f, 0.8f), 0.08f);
        var pts = hill.Find("Path").Cast<Transform>().ToList();
        var stairs = new GameObject("Stairs").transform; stairs.SetParent(parent, false);
        const float Rise = 0.2f;
        var acc = new List<float> { 0f };
        for (int i = 1; i < pts.Count; i++) acc.Add(acc[i - 1] + Vector2.Distance(new Vector2(pts[i].position.x, pts[i].position.z), new Vector2(pts[i - 1].position.x, pts[i - 1].position.z)));
        // Abscisse curviligne de chaque passage à la hauteur h0 + k·Rise
        float h0 = pts[0].position.y;
        var cross = new List<(float s, float h)> { (0f, h0) };
        for (int i = 1; i < pts.Count; i++)
        {
            float ha = pts[i - 1].position.y, hb = pts[i].position.y;
            while (h0 + cross.Count * Rise <= hb + 1e-4f && hb > ha + 1e-5f)
            {
                float hk = h0 + cross.Count * Rise;
                cross.Add((Mathf.Lerp(acc[i - 1], acc[i], Mathf.InverseLerp(ha, hb, hk)), hk));
            }
        }
        (Vector3 p, Vector3 dir, float hw) At(float sArc)
        {
            int i = 1; while (i < pts.Count - 1 && acc[i] < sArc) i++;
            float t = Mathf.InverseLerp(acc[i - 1], acc[i], sArc);
            var p = Vector3.Lerp(pts[i - 1].position, pts[i].position, t);
            var d = pts[i].position - pts[i - 1].position; d.y = 0;
            return (p, d.normalized, Mathf.Lerp(pts[i - 1].localScale.x, pts[i].localScale.x, t));
        }
        // Pavés gris irréguliers sur un chemin de terre (référence References/BaseCheminColline.png) : à chaque marche,
        // une rangée de 2 ou 3 pavés espacés (la terre se voit entre eux), à moitié enfoncés dans la rampe ; quelques
        // pavés épars sur le palier. Sans collision : on marche sur la rampe du terrain (pas de saccades).
        int steps = 0;
        // Pavés arrondis taillés comme les pierres du pont cassé (même texture, zone grise du tablier de l'atlas)
        const float BridgeS = 0.65f, BridgeDeck = 4.8f * BridgeS;   // le pont couvre le début du chemin
        var paverMat = PaverMaterial();
        // Variante moussue (bords verts, lien avec la mousse du pont) : 2 sur 5 ; même nombre de tirages qu'avant
        var paverMeshes = new[] { PaverMesh(0), PaverMesh(1), PaverMesh(2), PaverMesh(0, true), PaverMesh(2, true) };
        var paverMats = new[] { paverMat, PaverMossMaterial() };
        // Touffes d'herbe entre les pavés : tirage séparé (le reste de l'île ne bouge pas)
        var grng = new Random(17);
        var tuftG = new GameObject("PathGrass").transform; tuftG.SetParent(parent, false);
        var grassM = new[] { "Grass01A", "Grass01B", "Grass01C" }.Select(n => (n, m: KiriNoShima.EditorTools.HolotnaVegetation.Mat("M_H_" + n, n, KiriNoShima.EditorTools.HolotnaVegetation.TuneGrass))).ToArray();
        int tufts0 = 0;
        void Tuft(Vector3 c)
        {
            var (src, mat) = grassM[grng.Next(grassM.Length)];
            float s = 0.32f + (float)grng.NextDouble() * 0.3f;
            KiriNoShima.EditorTools.HolotnaVegetation.Place(src, tuftG, "PathTuft", new Vector3(c.x, G(c.x, c.z) - 0.03f, c.z), (float)grng.NextDouble() * 360f,
                new Vector3(s, s * (0.55f + (float)grng.NextDouble() * 0.35f), s), new Dictionary<string, Material> { { src, mat } }, castShadows: false);
            tufts0++;
        }
        GameObject Paver(Vector3 c, Vector3 dir, float w, float d, float topY)
        {
            var go = new GameObject("PathPaver"); go.transform.SetParent(stairs, false);
            var pm = paverMeshes[rng.Next(paverMeshes.Length)];
            go.AddComponent<MeshFilter>().sharedMesh = pm;
            go.AddComponent<MeshRenderer>().sharedMaterials = pm.subMeshCount > 1 ? paverMats : new[] { paverMat };
            float hgt = Rn(0.16f, 0.22f);
            go.transform.position = new Vector3(c.x, topY - hgt + 0.035f, c.z);
            go.transform.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(Rn(-2f, 2f), Rn(-12f, 12f), Rn(-2f, 2f));
            go.transform.localScale = new Vector3(w, hgt, d);
            go.isStatic = true;
            return go;
        }
        for (int k = 0; k < cross.Count - 1; k++)
        {
            float sa = cross[k].s, sb = cross[k + 1].s;
            if (sb - sa > 1.3f)
            {   // palier : pavés épars
                for (float sp = sa + 0.3f; sp < sb - 0.3f; sp += Rn(0.45f, 0.7f))
                {
                    var (pl, dl, hwl) = At(sp);
                    var sideL = Vector3.Cross(Vector3.up, dl);
                    if (rng.NextDouble() < 0.35) continue;
                    Paver(pl + sideL * Rn(-hwl + 0.4f, hwl - 0.4f), dl, Rn(0.3f, 0.5f), Rn(0.28f, 0.42f), pl.y + 0.03f);
                }
                continue;
            }
            if ((sa + sb) * 0.5f < BridgeDeck) continue;   // sous le pont
            var (p, dir, hw) = At((sa + sb) * 0.5f);
            float depth = sb - sa, top = cross[k + 1].h;
            var side = Vector3.Cross(Vector3.up, dir);
            float half = Mathf.Min(hw - 0.15f, 0.8f);
            int nP = rng.Next(2, 4);
            float x = -half;
            for (int q = 0; q < nP && x < half - 0.2f; q++)
            {
                float w = Mathf.Min(Rn(0.38f, 0.62f), half - x);
                float gap = Rn(0.05f, 0.25f);
                if (rng.NextDouble() < 0.15)
                {   // pavé manquant : la terre apparaît (et souvent une touffe d'herbe)
                    if (grng.NextDouble() < 0.6) Tuft(p + side * (x + w / 2f));
                    x += w + gap; continue;
                }
                Paver(p + side * (x + w / 2f) + dir * Rn(-0.04f, 0.04f), dir, w * Rn(0.88f, 1f), depth * Rn(0.75f, 0.95f), top);
                if (gap > 0.12f && grng.NextDouble() < 0.35) Tuft(p + side * (x + w + gap / 2f) + dir * ((float)grng.NextDouble() - 0.5f) * depth * 0.6f);
                x += w + gap;
            }
            if (grng.NextDouble() < 0.3) Tuft(p + side * (grng.NextDouble() < 0.5 ? -1f : 1f) * (half + 0.12f));   // bord du chemin
            steps++;
        }

        // ---------------- Pont cassé au départ du chemin (Bridges Pack, MaxiBrut) ----------------
        int ravine = 0;
        var bridgePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MaxiBrut/BridgesPack/Prefabs/BridgeRockBroken.prefab");
        if (bridgePrefab != null)
        {
            // Le pont EST le début du chemin : sa base (bout +z du modèle, tablier à y≈0) au pied du chemin, son sommet
            // cassé (bout −z) vers le haut du chemin. Légère inclinaison (3,4°) : son tablier monte comme le chemin.
            var p0 = pts[0].position; var d0 = pts[Mathf.Min(6, pts.Count - 1)].position - p0; d0.y = 0; d0.Normalize();
            var br = (GameObject)PrefabUtility.InstantiatePrefab(bridgePrefab, parent);
            br.name = "BrokenBridge";
            var rot = Quaternion.LookRotation(-d0) * Quaternion.Euler(3.4f, 0f, 0f);
            br.transform.localScale = Vector3.one * BridgeS;
            var basePt = p0 - d0 * 0.3f;
            basePt.y = G(basePt.x, basePt.z) + 0.03f;
            br.transform.SetPositionAndRotation(basePt - rot * new Vector3(0f, 0.02f * BridgeS, 0f), rot);
            var bm = AssetDatabase.LoadAssetAtPath<Material>(GenDir + "/M_BridgeRockBroken.mat");
            foreach (var r in br.GetComponentsInChildren<MeshRenderer>()) if (bm != null) r.sharedMaterial = bm;
            foreach (var t in br.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            for (float t = -0.5f; t <= BridgeDeck + 0.5f; t += 0.8f) cornerBlockers.Add((p0 + d0 * t, 2.2f));
            ravine = BridgeRavine(terrain, br, basePt, d0, BridgeDeck);
        }
        // ---------------- Grotte ----------------
        var corridorT = hill.Find("Corridor"); var chamberT = hill.Find("Chamber");
        Rect RectOf(Transform t) => new Rect(t.position.x - t.localScale.x / 2f, t.position.z - t.localScale.z / 2f, t.localScale.x, t.localScale.z);
        var rects = new[] { (r: RectOf(corridorT), hgt: corridorT.localScale.y), (r: RectOf(chamberT), hgt: chamberT.localScale.y) };
        float floor = corridorT.position.y;
        const float C = 0.4f, Lid = 0.35f;
        float gx0 = rects.Min(r => r.r.xMin), gz0 = rects.Min(r => r.r.yMin);
        int nx = Mathf.CeilToInt((rects.Max(r => r.r.xMax) - gx0) / C), nz = Mathf.CeilToInt((rects.Max(r => r.r.yMax) - gz0) / C);
        // Cellule : -1 dehors ; sinon hauteur du plafond (au-dessus du sol)
        float[,] ceil = new float[nx, nz]; bool[,] covered = new bool[nx, nz], exposed = new bool[nx, nz];
        const float RoofT = 1.1f;    // épaisseur du toit de l'arche (> bruit des parois, sinon la voûte le traverse)
        // Falaise refermée : le terrain enveloppe la grotte (sinon ses parois sortaient du flanc ouest et autour de l'entrée,
        // avec des fentes à travers la colline). Seule l'arche de l'entrée reste en roche apparente.
        var bridgeT = parent.Find("BrokenBridge");
        var bridgePts = new List<Vector2>();   // empreinte réelle du pont (il est en biais : sa boîte englobante couvrait tout le flanc)
        if (bridgeT != null)
            foreach (var mf in bridgeT.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue; var vs = mf.sharedMesh.vertices; var mtx = mf.transform.localToWorldMatrix;
                for (int k = 0; k < vs.Length; k += 7) { var w = mtx.MultiplyPoint3x4(vs[k]); bridgePts.Add(new Vector2(w.x, w.z)); }
            }
        int envelop = EnvelopCave(terrain, rects, floor, Lid + RoofT + 0.3f, pts.Select(t => t.position).ToList(), bridgePts);
        for (int i = 0; i < nx; i++)
            for (int j = 0; j < nz; j++)
            {
                float x = gx0 + (i + 0.5f) * C, z = gz0 + (j + 0.5f) * C;
                ceil[i, j] = -1f;
                foreach (var r in rects) if (r.r.Contains(new Vector2(x, z))) ceil[i, j] = Mathf.Max(ceil[i, j], r.hgt);
                // Toute la grotte a un plafond (plus de faille à ciel ouvert : on voyait le ciel depuis l'intérieur).
                // « exposed » : la colline est trop basse au-dessus → toit de roche visible dehors (arche de l'entrée).
                if (ceil[i, j] > 0f) { covered[i, j] = true; exposed[i, j] = G(x, z) < floor + ceil[i, j] + Lid + RoofT; }
            }
        float CeilAt(int i, int j) => (i < 0 || j < 0 || i >= nx || j >= nz) ? -1f : ceil[i, j];
        bool Cov(int i, int j) => CeilAt(i, j) > 0f && covered[i, j];
        bool Exp(int i, int j) => CeilAt(i, j) > 0f && exposed[i, j];

        // Trous du terrain : là où la surface traverse la partie à ciel ouvert de la grotte (faille d'entrée)
        var td = terrain.terrainData; int hr = td.holesResolution;
        var solid = td.GetHoles(0, 0, hr, hr);
        var tp = terrain.transform.position; int holes = 0;
        for (int j = 0; j < hr; j++)
            for (int i = 0; i < hr; i++)
            {
                float x = tp.x + (i + 0.5f) * td.size.x / hr, z = tp.z + (j + 0.5f) * td.size.z / hr;
                int ci = Mathf.FloorToInt((x - gx0) / C), cj = Mathf.FloorToInt((z - gz0) / C);
                if (!Exp(ci, cj)) continue;   // le terrain n'est troué que là où il traverse la grotte et son toit
                if (G(x, z) > floor + 0.05f) { solid[j, i] = false; holes++; }
            }
        td.SetHoles(0, 0, solid);

        // Coque : facettes (style low-poly), sommets déplacés par un bruit continu (aucune fissure entre faces)
        var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>(); var floorTris = new List<int>();
        // Bruit continu à deux octaves : bosses larges (parois moins droites) + facettes
        Vector3 Nz(Vector3 p, float amp) => (new Vector3(Mathf.PerlinNoise(p.y * 0.9f + p.z * 0.7f, p.x * 0.8f + 3f) - 0.5f,
                                                         Mathf.PerlinNoise(p.x * 0.7f + 11f, p.z * 0.7f + 3f) - 0.5f,
                                                         Mathf.PerlinNoise(p.x * 0.8f + p.y * 0.9f, p.z * 0.6f + 7f) - 0.5f)
                                           + 1.6f * new Vector3(Mathf.PerlinNoise(p.y * 0.3f + p.z * 0.33f + 40f, p.x * 0.3f) - 0.5f,
                                                                Mathf.PerlinNoise(p.x * 0.3f + 21f, p.z * 0.3f + 9f) - 0.5f,
                                                                Mathf.PerlinNoise(p.x * 0.33f + p.y * 0.3f, p.z * 0.3f + 30f) - 0.5f)) * amp;
        void Quad(Vector3 a, Vector3 b, Vector3 c2, Vector3 d, Vector3 facing, float amp, bool isFloor = false)
        {
            a += Nz(a, amp); b += Nz(b, amp); c2 += Nz(c2, amp); d += Nz(d, amp);
            var n = Vector3.Cross(b - a, c2 - a);
            if (Vector3.Dot(n, facing) < 0f) { var t = b; b = d; d = t; }
            int o = verts.Count;
            verts.AddRange(new[] { a, b, c2, d });
            bool horiz = Mathf.Abs(facing.y) > 0.5f;
            foreach (var v in new[] { a, b, c2, d }) uvs.Add(horiz ? new Vector2(v.x, v.z) / 3f : new Vector2(v.x + v.z, v.y) / 3f);
            (isFloor ? floorTris : tris).AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 });
        }
        // Voûte : le plafond redescend près des parois (profil arrondi plutôt que boîte).
        // Distance intérieure au bord de la grotte ; le couloir est prolongé dans la salle pour ne pas créer de poutre à la jonction.
        var corrExt = Rect.MinMaxRect(rects[0].r.xMin, rects[0].r.yMin - 3f, rects[0].r.xMax, rects[0].r.yMax + 3f);
        float DIn(float x, float z)
        {
            float d1 = Mathf.Min(Mathf.Min(x - corrExt.xMin, corrExt.xMax - x), Mathf.Min(z - corrExt.yMin, corrExt.yMax - z));
            var ch0 = rects[1].r;
            float d2 = Mathf.Min(Mathf.Min(x - ch0.xMin, ch0.xMax - x), Mathf.Min(z - ch0.yMin, ch0.yMax - z));
            return Mathf.Max(0f, Mathf.Max(d1, d2));
        }
        const float Vault = 1.4f, VaultW = 2f;
        float CeilY(float x, float z, float hgt) => floor + hgt - Vault * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(DIn(x, z) / VaultW)));
        Vector3 CV(float x, float z, float hgt) => new Vector3(x, CeilY(x, z, hgt), z);
        const float Amp = 0.7f;
        float zMouth = float.MinValue;
        var seams = new List<(Vector3 p, Vector3 inward, bool outside)>();   // pied des parois et bords de la faille (petites pierres)
        for (int i = 0; i < nx; i++)
            for (int j = 0; j < nz; j++)
            {
                if (ceil[i, j] <= 0f) continue;
                float xa = gx0 + i * C, xb = xa + C, za = gz0 + j * C, zb = za + C;
                float hgt = ceil[i, j];
                // Sol
                Quad(new Vector3(xa, floor, za), new Vector3(xb, floor, za), new Vector3(xb, floor, zb), new Vector3(xa, floor, zb), Vector3.up, 0f, true);
                if (covered[i, j])
                {
                    zMouth = Mathf.Max(zMouth, zb);
                    Quad(CV(xa, za, hgt), CV(xb, za, hgt), CV(xb, zb, hgt), CV(xa, zb, hgt), Vector3.down, Amp);
                }
                if (exposed[i, j])
                {
                    // Dessus du toit de l'arche (élargi au-dessus des parois extérieures)
                    float ty = floor + hgt + RoofT;
                    float x0 = xa - (CeilAt(i - 1, j) <= 0f ? 0.3f : 0f), x1 = xb + (CeilAt(i + 1, j) <= 0f ? 0.3f : 0f);
                    float z0 = za - (CeilAt(i, j - 1) <= 0f ? 0.3f : 0f), z1 = zb;
                    Quad(new Vector3(x0, ty, z0), new Vector3(x1, ty, z0), new Vector3(x1, ty, z1), new Vector3(x0, ty, z1), Vector3.up, Amp * 0.4f);
                }
                foreach (var (di, dj) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int ni = i + di, nj = j + dj;
                    Vector3 e0, e1;
                    if (di == 1) { e0 = new Vector3(xb, 0, za); e1 = new Vector3(xb, 0, zb); }
                    else if (di == -1) { e0 = new Vector3(xa, 0, za); e1 = new Vector3(xa, 0, zb); }
                    else if (dj == 1) { e0 = new Vector3(xa, 0, zb); e1 = new Vector3(xb, 0, zb); }
                    else { e0 = new Vector3(xa, 0, za); e1 = new Vector3(xb, 0, za); }
                    var inward = new Vector3(-di, 0, -dj);
                    float nc = CeilAt(ni, nj);
                    float GOut(Vector3 e) { var q = e - inward * 0.25f; return G(q.x, q.z) + 0.15f; }
                    bool mouthEnd = nc <= 0f && dj == 1 && zb >= rects[0].r.yMax - 0.01f;
                    float roofTop = floor + hgt + RoofT;
                    if (mouthEnd)
                    {
                        // Bout du couloir : ouvert sur la plage ; bandeau de l'arche entre la voûte et le toit
                        {
                            // toujours fermé : sinon on voit le ciel sous le terrain (vu d'en dessous, il est invisible)
                            float c0 = CeilY(e0.x, e0.z, hgt), c1 = CeilY(e1.x, e1.z, hgt);
                            float u0 = exposed[i, j] ? roofTop : Mathf.Max(c0, G(e0.x, e0.z) + 0.4f), u1 = exposed[i, j] ? roofTop : Mathf.Max(c1, G(e1.x, e1.z) + 0.4f);
                            Quad(e0 + Vector3.up * (c0 - 0.2f), e1 + Vector3.up * (c1 - 0.2f), e1 + Vector3.up * u1, e0 + Vector3.up * u0, -inward, Amp * 0.5f);
                            Quad(e0 + Vector3.up * (c0 - 0.2f), e1 + Vector3.up * (c1 - 0.2f), e1 + Vector3.up * u1, e0 + Vector3.up * u0, inward, Amp * 0.5f);
                        }
                        continue;
                    }
                    if (nc <= 0f)
                    {
                        // Paroi intérieure : du sol à la voûte
                        float t0 = CeilY(e0.x, e0.z, hgt), t1 = CeilY(e1.x, e1.z, hgt);
                        Quad(e0 + Vector3.up * (floor - 0.4f), e1 + Vector3.up * (floor - 0.4f), e1 + Vector3.up * t1, e0 + Vector3.up * t0, inward, Amp);
                        var mid = (e0 + e1) * 0.5f;
                        seams.Add((new Vector3(mid.x, floor, mid.z), inward, false));
                        if (exposed[i, j])
                        {
                            // Paroi extérieure de l'arche : du terrain jusqu'au toit, un peu en dehors
                            var o0 = e0 - inward * 0.3f; var o1 = e1 - inward * 0.3f;
                            float g0 = Mathf.Min(G(o0.x, o0.z), G(e0.x, e0.z)) - 0.35f, g1 = Mathf.Min(G(o1.x, o1.z), G(e1.x, e1.z)) - 0.35f;
                            Quad(o0 + Vector3.up * g0, o1 + Vector3.up * g1, o1 + Vector3.up * roofTop, o0 + Vector3.up * roofTop, -inward, Amp);
                            var om = (o0 + o1) * 0.5f;
                            seams.Add((new Vector3(om.x, G(om.x, om.z), om.z), -inward, true));
                        }
                    }
                    else if (exposed[i, j] && !exposed[ni, nj])
                    {
                        // Raccord du toit de l'arche avec la colline : du toit jusqu'au-dessus du terrain
                        float GIn(Vector3 e) { var q = e - inward * 0.4f; return Mathf.Max(G(q.x, q.z), G(e.x, e.z)) + 0.3f; }
                        Quad(e0 + Vector3.up * roofTop, e1 + Vector3.up * roofTop, e1 + Vector3.up * Mathf.Max(roofTop, GIn(e1)),
                             e0 + Vector3.up * Mathf.Max(roofTop, GIn(e0)), inward, Amp);
                        var mid = (e0 + e1) * 0.5f;
                        seams.Add((new Vector3(mid.x, Mathf.Max(roofTop, GIn(mid)) - 0.25f, mid.z), inward, true));
                    }
                    else if (covered[i, j] && covered[ni, nj] && nc > hgt + 0.01f)
                    {
                        // Marche de la voûte (couloir plus bas que la salle)
                        Quad(CV(e0.x, e0.z, hgt), CV(e1.x, e1.z, hgt), CV(e1.x, e1.z, nc), CV(e0.x, e0.z, nc), -inward, Amp);
                    }
                }
            }
        var mesh = new Mesh { name = "Cave_Shell", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        // Sous-maillage 0 : parois et voûte (roche) ; 1 : sol (terre caillouteuse du Cave Kit)
        mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.subMeshCount = 2; mesh.SetTriangles(tris, 0); mesh.SetTriangles(floorTris, 1);
        mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
        AssetDatabase.AddObjectToAsset(mesh, bankRoot); meshCache["Cave_Shell"] = mesh;
        var shell = new GameObject("CaveRock_Shell"); shell.transform.SetParent(parent, false);
        shell.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = shell.AddComponent<MeshRenderer>(); mr.sharedMaterial = LitMat("M_CaveRock", new Color(0.62f, 0.6f, 0.58f), 0.06f);
        // Relief de la roche (carte de normales générée par AgentScripts/ImportCaveKit.cs depuis Ground02)
        var caveN = AssetDatabase.LoadAssetAtPath<Texture2D>(GenDir + "/T_CaveRock_N.png");
        if (caveN != null) { mr.sharedMaterial.SetTexture("_BumpMap", caveN); mr.sharedMaterial.SetFloat("_BumpScale", 1.4f); mr.sharedMaterial.EnableKeyword("_NORMALMAP"); }
        // Double face : le bruit des parois fait parfois passer une face extérieure à l'intérieur (vue de dos, elle
        // disparaissait et laissait voir le ciel). Rendue des deux côtés, elle bouche la fente comme de la roche.
        mr.sharedMaterial.SetFloat("_Cull", 0f); mr.sharedMaterial.doubleSidedGI = true; EditorUtility.SetDirty(mr.sharedMaterial);
        mr.shadowCastingMode = ShadowCastingMode.TwoSided;
        var groundM = AssetDatabase.LoadAssetAtPath<Material>(GenDir + "/CaveKit/M_CK_Ground.mat");
        mr.sharedMaterials = new[] { mr.sharedMaterial, groundM != null ? groundM : mr.sharedMaterial };
        shell.AddComponent<MeshCollider>().sharedMesh = mesh;
        shell.isStatic = true;

        // Rochers de l'entrée (encadrent la faille et cachent les bords des trous du terrain), avec mousse
        var rockMats = new[] { "Rock01A", "Rock01B", "Rock01C" }.Select(n => KiriNoShima.EditorTools.HolotnaVegetation.Mat("M_H_" + n, n)).ToArray();
        var mossy = new List<GameObject>();
        void Rock(Vector3 pos, float s, float sy)
        {
            var m = rockMats[rng.Next(rockMats.Length)];
            var go = KiriNoShima.EditorTools.HolotnaVegetation.Place("Rock01", parent, "CaveRock", pos, Rn(0, 360), new Vector3(s * Rn(0.9f, 1.1f), s * sy, s * Rn(0.9f, 1.1f)),
                new Dictionary<string, Material> { { "Rock01A", m }, { "Rock01B", m }, { "Rock01C", m } });
            mossy.Add(go);
        }
        // Petites pierres : au pied des parois (on ne voit plus le raccord sol / paroi) et le long des bords de la faille
        // et du linteau (bouchent les fentes de lumière entre la coque et le terrain). Sans collision.
        var pebbleParent = new GameObject("CavePebbles").transform; pebbleParent.SetParent(parent, false);
        int pebbles = 0;
        foreach (var (sp, inw, outside) in seams)
        {
            int k = outside ? 2 : (rng.NextDouble() < 0.7 ? 1 : 0);
            for (int q = 0; q < k; q++)
            {
                float s = outside ? Rn(0.07f, 0.13f) : Rn(0.035f, 0.08f);
                var pos = sp + new Vector3(Rn(-0.2f, 0.2f), 0, Rn(-0.2f, 0.2f)) + inw * (outside ? Rn(-0.15f, 0.1f) : Rn(0.05f, 0.3f));
                if (!outside) pos.y = floor - s * 1.2f;
                var m = rockMats[rng.Next(rockMats.Length)];
                KiriNoShima.EditorTools.HolotnaVegetation.Place("Rock01", pebbleParent, "CavePebble", pos, Rn(0, 360),
                    new Vector3(s * Rn(0.9f, 1.3f), s * Rn(0.6f, 1f), s * Rn(0.9f, 1.3f)), new Dictionary<string, Material> { { "Rock01A", m }, { "Rock01B", m }, { "Rock01C", m } }, castShadows: outside);
                pebbles++;
            }
        }
        var cr = rects[0].r; float mouthZ = zMouth > float.MinValue ? zMouth : cr.yMax;
        for (float z = mouthZ - 0.6f; z < cr.yMax + 0.8f; z += 1.25f)
            foreach (float sgn in new[] { -1f, 1f })
            {
                float x = sgn < 0 ? cr.xMin - 1.45f : cr.xMax + 1.45f, s = Rn(0.36f, 0.46f);
                Rock(new Vector3(x, Mathf.Max(G(x, z), floor) + 0.2f, z), s, Rn(0.8f, 1.1f));
            }
        {   // gros rocher posé sur le linteau : arrondit l'entrée (sa base affleure le plafond du couloir)
            var m = rockMats[rng.Next(rockMats.Length)];
            var go = KiriNoShima.EditorTools.HolotnaVegetation.Place("Rock01", parent, "CaveRock", new Vector3(cr.center.x, floor + rects[0].hgt + 0.95f, mouthZ + 0.15f), Rn(0, 360),
                new Vector3(0.66f, 0.5f, 0.6f), new Dictionary<string, Material> { { "Rock01A", m }, { "Rock01B", m }, { "Rock01C", m } });
            mossy.Add(go);
        }
        foreach (float sgn in new[] { -1f, 1f })   // gros rochers d'angle, au pied de la colline
        {
            float x = cr.center.x + sgn * (cr.width / 2f + 1.9f), z = cr.yMax + 0.4f;
            Rock(new Vector3(x, G(x, z) + 0.5f, z), Rn(0.5f, 0.6f), Rn(0.9f, 1.1f));
        }
        // Rochers enchâssés dans les flancs de la colline (cassent la falaise lisse), hors chemin, cascade et grotte
        var plat = hill.Find("Plateau"); var hc = plat.position; float footR = plat.localScale.z;
        var fallTop = hill.Find("FallTop").position;
        float fallDeg = Mathf.Atan2(fallTop.z - hc.z, fallTop.x - hc.x) * Mathf.Rad2Deg;
        var pathXZ = pts.Select(t => new Vector2(t.position.x, t.position.z)).ToList();
        int flank = 0;
        for (int tries = 0; tries < 400 && flank < 16; tries++)
        {
            float a = Rn(0f, 360f), r = Rn(5.2f, footR - 0.6f);
            var q = new Vector3(hc.x + Mathf.Cos(a * Mathf.Deg2Rad) * r, 0, hc.z + Mathf.Sin(a * Mathf.Deg2Rad) * r);
            if (Mathf.Abs(Mathf.DeltaAngle(a, fallDeg)) < 14f) continue;
            if (pathXZ.Any(pp => (pp - new Vector2(q.x, q.z)).sqrMagnitude < 2.4f * 2.4f)) continue;
            if (q.x > cr.xMin - 3f && q.x < cr.xMax + 3f && q.z > rects[1].r.yMin - 1f) continue;
            float gq = G(q.x, q.z); if (gq < 1f) continue;
            float s = Rn(0.22f, 0.4f);
            Rock(new Vector3(q.x, gq - 0.3f, q.z), s, Rn(0.6f, 0.9f));
            flank++;
        }
        int tufts = MossTufts(parent, mossy);
        string cliff = CliffRocks(parent, terrain, rects, floor, pts.Select(t => t.position).ToList(), bridgePts, rockMats);
        // Rien devant ni dans la grotte
        for (float x = cr.xMin - 0.5f; x <= cr.xMax + 0.5f; x += 1f)
            for (float z = cr.yMin; z <= cr.yMax + 3.5f; z += 1f) cornerBlockers.Add((new Vector3(x, 0, z), 1.2f));

        // ---------------- Cristaux lumineux (pack « Crystals set », Blue Olive Studio) et lumières de la grotte ----------------
        const string CrystalDir = "Assets/Blue Olive Studio/Crystals set/URP assets/Prefabs -URP/Prefabs 1K-URP/Orange citrine 1k URP";
        var crystalM = AssetDatabase.LoadAssetAtPath<Material>(GenDir + "/M_Crystal_Citrine.mat");   // copie (AgentScripts/ImportCrystals.cs)
        GameObject CPrefab(string n) => AssetDatabase.LoadAssetAtPath<GameObject>(CrystalDir + "/URP_Orange " + n + ".prefab");
        var bigs = new[] { "citrine  Cluster A 1k", "citrine Cluster B 1k", "Citrine Rock Cluster A 1K", "Citrine Rock Cluster B 1K" }.Select(CPrefab).ToArray();
        var singles = new[] { "citrine Crystal A 1k", "citrine Crystal B 1k", "citrine Crystal C 1k", "citrine Crystal D 1k", "citrine Crystal E 1k" }.Select(CPrefab).ToArray();
        var cryst = new GameObject("Crystals").transform; cryst.SetParent(parent, false);
        void Crystal(GameObject prefab, Vector3 pos, float scale, float tilt)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab, cryst);
            g.transform.SetPositionAndRotation(pos, Quaternion.Euler(Rn(-tilt, tilt), Rn(0, 360), Rn(-tilt, tilt)));
            g.transform.localScale = Vector3.one * scale;
            foreach (var r in g.GetComponentsInChildren<MeshRenderer>())
            {
                if (crystalM != null) r.sharedMaterials = r.sharedMaterials.Select(m => m != null && m.name.ToLower().Contains("citrine") ? crystalM : m).ToArray();
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            foreach (var t in g.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
        }
        var ch = rects[1].r;
        var clusters = new List<Vector3>
        {
            new Vector3(ch.xMin + 0.55f, floor, ch.yMin + 0.6f), new Vector3(ch.xMax - 0.55f, floor, ch.yMin + 0.6f),
            new Vector3(ch.xMin + 0.5f, floor, ch.yMax - 0.7f), new Vector3(ch.xMax - 0.5f, floor, ch.yMax - 0.8f),
            new Vector3(ch.xMin + 0.5f, floor, ch.center.y - 0.3f), new Vector3(ch.xMax - 0.5f, floor, ch.center.y + 0.2f),
            new Vector3(cr.xMin + 0.45f, floor, cr.yMin + 1.2f), new Vector3(cr.xMax - 0.45f, floor, cr.yMin + 2.4f),
        };
        foreach (var cpos in clusters)
        {
            Crystal(bigs[rng.Next(bigs.Length)], cpos + Vector3.down * 0.04f, Rn(1.3f, 1.9f), 8f);
            int n = rng.Next(2, 4);
            for (int k = 0; k < n; k++)
                Crystal(singles[rng.Next(singles.Length)], cpos + Quaternion.Euler(0, Rn(0, 360), 0) * Vector3.forward * Rn(0.45f, 0.7f) + Vector3.down * 0.03f, Rn(1.4f, 2.4f), 22f);
        }
        // Amas de cristaux suspendus aux deux angles couloir/salle (tête en bas) : bouchent les jours entre les parois
        // et la voûte à ces angles. Rotations fixes (le tirage aléatoire de l'île ne bouge pas).
        foreach (var (cp, yaw) in new[] { (new Vector3(cr.xMin + 0.1f, floor + 2.95f, cr.yMin - 0.1f), 30f), (new Vector3(cr.xMax - 0.1f, floor + 2.95f, cr.yMin - 0.1f), 200f),
                                          (new Vector3(cr.xMin + 0.05f, floor + 2.55f, cr.yMin + 0.35f), 110f), (new Vector3(cr.xMax - 0.05f, floor + 2.55f, cr.yMin + 0.35f), 290f) })
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(bigs[(int)(yaw / 90f) % bigs.Length], cryst);
            g.name = "HangingCrystals";
            g.transform.SetPositionAndRotation(cp, Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(165f, 0, 0));
            g.transform.localScale = Vector3.one * 1.4f;
            foreach (var r in g.GetComponentsInChildren<MeshRenderer>())
            {
                if (crystalM != null) r.sharedMaterials = r.sharedMaterials.Select(m => m != null && m.name.ToLower().Contains("citrine") ? crystalM : m).ToArray();
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            foreach (var t in g.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
        }
        var earthC = new Color(0.95f, 0.72f, 0.3f);
        // Lumières ponctuelles (sans ombres, portée courte : WebGL)
        foreach (var lp in new[] { new Vector3(ch.center.x, floor + 1.4f, ch.yMin + 0.9f), new Vector3(ch.xMin + 1f, floor + 1.1f, ch.center.y + 0.6f),
                                   new Vector3(ch.xMax - 1f, floor + 1.1f, ch.center.y), new Vector3(cr.center.x, floor + 1.2f, cr.yMin + 1.8f) })
        {
            var lg = new GameObject("CaveLight"); lg.transform.SetParent(parent, false); lg.transform.position = lp;
            var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.color = Color.Lerp(earthC, Color.white, 0.35f);
            l.range = 5f; l.intensity = 1.6f; l.shadows = LightShadows.None;
        }
        return $"colline : {steps} marches, {tufts0} touffes entre les pavés, ravine sous le pont {ravine} points ; grotte : {holes} trous de terrain, coque {verts.Count} sommets, {pebbles} petites pierres, {tufts} touffes de mousse, {clusters.Count} amas de cristaux ; falaise : {envelop} points de terrain remontés, {cliff}";
    }

    /// <summary>
    /// Petite ravine sous le pont cassé : le talus qui touchait la rambarde est abaissé sous le tablier sur une bande
    /// de 1,5 m de chaque côté (fondu sur 1 m au-delà), et le terrain se creuse un peu sous le milieu du pont.
    /// Hauteur du tablier relevée par rayons sur la collision du pont (on marche toujours sur le pont).
    /// </summary>
    /// <summary>
    /// Remonte le terrain autour de la grotte pour qu'il recouvre la coque (toit + marge) et retombe en falaise raide
    /// tout autour. Ni devant l'entrée, ni sur le chemin d'escaliers, ni sous le pont. Repeint en roche ce qui a changé.
    /// </summary>
    static int EnvelopCave(Terrain terrain, (Rect r, float hgt)[] rects, float floor, float extra, List<Vector3> path, List<Vector2> bridge)
    {
        const float Slope = 2.3f, Reach = 4.5f;
        var td = terrain.terrainData; int res = td.heightmapResolution; var tp = terrain.transform.position; var size = td.size;
        var hts = td.GetHeights(0, 0, res, res);
        var cr = rects[0].r;
        var changed = new bool[res, res]; int n = 0;
        for (int j = 0; j < res; j++)
            for (int i = 0; i < res; i++)
            {
                float x = tp.x + i / (float)(res - 1) * size.x, z = tp.z + j / (float)(res - 1) * size.z;
                if (x < cr.xMin - 8f || x > rects.Max(r => r.r.xMax) + 8f || z < rects.Min(r => r.r.yMin) - 8f || z > cr.yMax + 8f) continue;
                // Devant l'entrée : la bouche et l'arche restent ouvertes
                if (x > cr.xMin - 0.25f && x < cr.xMax + 0.25f && z > cr.yMax - 1.4f) continue;
                float T = float.MinValue;
                foreach (var (r, hgt) in rects)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(r.xMin - x, x - r.xMax)), dz = Mathf.Max(0f, Mathf.Max(r.yMin - z, z - r.yMax));
                    float d = Mathf.Sqrt(dx * dx + dz * dz);
                    if (d > Reach) continue;
                    T = Mathf.Max(T, floor + hgt + extra - Slope * d);
                }
                if (T == float.MinValue) continue;
                T += 0.5f * (Mathf.PerlinNoise(x * 0.45f + 13f, z * 0.45f + 5f) - 0.5f);   // arête irrégulière
                float h = tp.y + hts[j, i] * size.y;
                if (h >= T) continue;
                float dp = path.Count == 0 ? 99f : path.Min(p => new Vector2(p.x - x, p.z - z).magnitude);
                float w = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.5f, 2.8f, dp));
                if (bridge.Count > 0)
                {
                    var q = new Vector2(x, z); float db = bridge.Min(b => (b - q).sqrMagnitude);
                    w *= Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 0.7f, Mathf.Sqrt(db)));
                }
                if (w <= 0f) continue;
                hts[j, i] = (Mathf.Lerp(h, T, w) - tp.y) / size.y; changed[j, i] = true; n++;
            }
        if (n == 0) return 0;
        // Lissage de la zone remontée (et d'une bordure de 2 points) : sinon la protection du pont et du chemin
        // laissait des dents de scie au bord de la falaise
        var zone = new bool[res, res];
        for (int j = 0; j < res; j++) for (int i = 0; i < res; i++)
            if (changed[j, i]) for (int dj = -2; dj <= 2; dj++) for (int di = -2; di <= 2; di++)
                { int a = i + di, b = j + dj; if (a >= 0 && b >= 0 && a < res && b < res) zone[b, a] = true; }
        for (int pass = 0; pass < 2; pass++)
        {
            var src = (float[,])hts.Clone();
            for (int j = 1; j < res - 1; j++) for (int i = 1; i < res - 1; i++)
            {
                if (!zone[j, i]) continue;
                float sum = 0f; for (int dj = -1; dj <= 1; dj++) for (int di = -1; di <= 1; di++) sum += src[j + dj, i + di];
                hts[j, i] = src[j, i] * 0.4f + sum / 9f * 0.6f;
                changed[j, i] = true;
            }
        }
        td.SetHeights(0, 0, hts);
        // Repeinte : roche selon la pente, herbe sur le haut plat (couches : herbe, sous-bois, roche, sable)
        int ar = td.alphamapResolution; var alpha = td.GetAlphamaps(0, 0, ar, ar);
        for (int j = 0; j < ar; j++)
            for (int i = 0; i < ar; i++)
            {
                int hi = Mathf.RoundToInt((i + 0.5f) / ar * (res - 1)), hj = Mathf.RoundToInt((j + 0.5f) / ar * (res - 1));
                bool any = false;
                for (int dj = -1; dj <= 1 && !any; dj++) for (int di = -1; di <= 1 && !any; di++)
                    { int a = Mathf.Clamp(hi + di, 0, res - 1), b = Mathf.Clamp(hj + dj, 0, res - 1); any = changed[b, a]; }
                if (!any) continue;
                float steep = td.GetSteepness((i + 0.5f) / ar, (j + 0.5f) / ar);
                float rock = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(22f, 34f, steep));
                alpha[j, i, 0] = 1f - rock; alpha[j, i, 1] = 0f; alpha[j, i, 2] = rock; alpha[j, i, 3] = 0f;
            }
        td.SetAlphamaps(0, 0, alpha);
        return n;
    }

    /// <summary>
    /// Rochers enfoncés dans la falaise autour de la grotte (ils cassent la pente lisse et cachent les raccords),
    /// coiffés de quelques touffes d'herbe. Tirage aléatoire séparé : le reste de l'île ne bouge pas.
    /// </summary>
    static string CliffRocks(Transform parent, Terrain terrain, (Rect r, float hgt)[] rects, float floor, List<Vector3> path, List<Vector2> bridge, Material[] rockMats)
    {
        var crng = new Random(71);
        float Rn(float a, float b) => a + (float)crng.NextDouble() * (b - a);
        var td = terrain.terrainData; var tp = terrain.transform.position;
        float G(float x, float z) => terrain.SampleHeight(new Vector3(x, 0, z)) + tp.y;
        Vector3 N(float x, float z) => td.GetInterpolatedNormal((x - tp.x) / td.size.x, (z - tp.z) / td.size.z);
        var cr = rects[0].r;
        var g = new GameObject("CliffRocks").transform; g.SetParent(parent, false);
        var grassM = new[] { "Grass01A", "Grass01B", "Grass01C" }.Select(n => (n, m: KiriNoShima.EditorTools.HolotnaVegetation.Mat("M_H_" + n, n, KiriNoShima.EditorTools.HolotnaVegetation.TuneGrass))).ToArray();
        var placed = new List<Vector3>(); int tufts = 0;
        float xMin = rects.Min(r => r.r.xMin) - 3f, xMax = rects.Max(r => r.r.xMax) + 3f, zMin = rects.Min(r => r.r.yMin) - 3f, zMax = cr.yMax + 3f;
        for (int tries = 0; tries < 4000 && placed.Count < 32; tries++)
        {
            float x = Rn(xMin, xMax), z = Rn(zMin, zMax);
            float d = float.MaxValue;
            foreach (var (r, _) in rects) { float dx = Mathf.Max(0f, Mathf.Max(r.xMin - x, x - r.xMax)), dz = Mathf.Max(0f, Mathf.Max(r.yMin - z, z - r.yMax)); d = Mathf.Min(d, Mathf.Sqrt(dx * dx + dz * dz)); }
            if (d < 0.15f || d > 2.6f) continue;                                              // sur la falaise, juste au-dessus des parois
            if (x > cr.xMin - 0.6f && x < cr.xMax + 0.6f && z > cr.yMax - 0.6f) continue;     // pas devant l'entrée
            if (path.Any(p => new Vector2(p.x - x, p.z - z).sqrMagnitude < 1.9f * 1.9f)) continue;
            if (bridge.Any(b => (b - new Vector2(x, z)).sqrMagnitude < 0.9f * 0.9f)) continue;
            float y = G(x, z); var n = N(x, z);
            if (y < floor + 0.9f || n.y > 0.85f) continue;                                     // seulement sur la pente
            var pos = new Vector3(x, y, z);
            if (placed.Any(q => (q - pos).sqrMagnitude < 1.5f * 1.5f)) continue;
            float s = Rn(0.2f, 0.32f), sy = Rn(0.55f, 0.8f);
            pos -= n * (s * 5f * 0.32f);                                                        // enfoncé : moins de la moitié dépasse
            var m = rockMats[crng.Next(rockMats.Length)];
            var go = KiriNoShima.EditorTools.HolotnaVegetation.Place("Rock01", g, "CliffRock", pos, Rn(0, 360), new Vector3(s * Rn(0.9f, 1.15f), s * sy, s * Rn(0.9f, 1.15f)),
                new Dictionary<string, Material> { { "Rock01A", m }, { "Rock01B", m }, { "Rock01C", m } });
            go.transform.rotation = Quaternion.FromToRotation(Vector3.up, Vector3.Slerp(Vector3.up, n, 0.55f)) * go.transform.rotation;
            foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            placed.Add(new Vector3(x, y, z));
            // Herbe sur le dessus du rocher
            var lod0 = go.GetComponentsInChildren<MeshFilter>().FirstOrDefault(f => f.name.EndsWith("_LOD0"));
            if (lod0 == null) continue;
            var mc = lod0.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = lod0.sharedMesh;
            Physics.SyncTransforms();
            var rb = lod0.GetComponent<MeshRenderer>().bounds;
            int want = crng.Next(2, 5), got = 0;
            for (int k = 0; k < want * 10 && got < want; k++)
            {
                float px = Mathf.Lerp(rb.min.x, rb.max.x, (float)crng.NextDouble()), pz = Mathf.Lerp(rb.min.z, rb.max.z, (float)crng.NextDouble());
                if (!mc.Raycast(new Ray(new Vector3(px, rb.max.y + 1f, pz), Vector3.down), out var hit, rb.size.y + 2f) || hit.normal.y < 0.6f) continue;
                if (hit.point.y < G(px, pz) + 0.05f) continue;                                // pas sous le terrain
                var (src, mat) = grassM[crng.Next(grassM.Length)];
                float ts = Rn(0.28f, 0.5f);
                KiriNoShima.EditorTools.HolotnaVegetation.Place(src, g, "CliffTuft", hit.point + Vector3.down * 0.04f, Rn(0, 360),
                    new Vector3(ts, ts * Rn(0.55f, 0.9f), ts), new Dictionary<string, Material> { { src, mat } }, castShadows: false);
                got++; tufts++;
            }
            Object.DestroyImmediate(mc);
        }
        return $"{placed.Count} rochers enchâssés, {tufts} touffes d'herbe";
    }

    static int BridgeRavine(Terrain terrain, GameObject br, Vector3 basePt, Vector3 d0, float deck)
    {
        var col = br.GetComponentInChildren<Collider>(); if (col == null) return 0;
        Physics.SyncTransforms();
        var side = Vector3.Cross(Vector3.up, d0);
        float halfW = 0f;
        foreach (var mf in br.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.sharedMesh == null || mf.name.EndsWith("_collider")) continue;
            var vs = mf.sharedMesh.vertices; var mtx = mf.transform.localToWorldMatrix;
            for (int i = 0; i < vs.Length; i += 3) halfW = Mathf.Max(halfW, Mathf.Abs(Vector3.Dot(mtx.MultiplyPoint3x4(vs[i]) - basePt, side)));
        }
        halfW = Mathf.Clamp(halfW, 0.6f, 2.2f);
        float DeckY(float t)
        {
            var q = basePt + d0 * Mathf.Clamp(t, 0.25f, deck - 0.25f);
            return col.Raycast(new Ray(q + Vector3.up * 8f, Vector3.down), out var h, 16f) ? h.point.y : float.NaN;
        }
        var td = terrain.terrainData; int res = td.heightmapResolution; var tp = terrain.transform.position; var size = td.size;
        var hts = td.GetHeights(0, 0, res, res);
        float reach = halfW + 2.5f; int n = 0;
        for (int j = 0; j < res; j++)
            for (int i = 0; i < res; i++)
            {
                float x = tp.x + i / (float)(res - 1) * size.x, z = tp.z + j / (float)(res - 1) * size.z;
                var rel = new Vector3(x - basePt.x, 0, z - basePt.z);
                float t = Vector3.Dot(rel, d0), l = Mathf.Abs(Vector3.Dot(rel, side));
                if (t < -0.8f || t > deck + 0.8f || l > reach) continue;
                float dy = DeckY(t); if (float.IsNaN(dy)) continue;
                float h = tp.y + hts[j, i] * size.y;
                float wT = Mathf.Clamp01(Mathf.Min(t + 0.8f, deck + 0.8f - t) / 0.8f);          // fondu aux deux bouts
                float limit, w;
                if (l < halfW + 0.15f) continue;   // sous le tablier : on ne creuse pas (le pont est cassé : on franchit la brèche à pied sur le terrain)
                else
                {   // bande de 1,5 m le long des rambardes, puis fondu sur 1 m
                    limit = dy - 0.3f; w = wT * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((l - halfW - 1.5f) / 1f)));
                }
                if (h <= limit || w <= 0f) continue;
                hts[j, i] = (Mathf.Lerp(h, limit, w) - tp.y) / size.y; n++;
            }
        td.SetHeights(0, 0, hts);
        return n;
    }

    /// <summary>
    /// Brins d'herbe sur le dessus des rochers du tunnel (font office de mousse) : on vise le maillage du rocher
    /// par des rayons verticaux (collision temporaire) et on garde les points assez plats.
    /// Objets séparés, jamais fusionnés (le vent du shader se calcule dans l'espace de chaque touffe).
    /// </summary>
    public static int MossTufts(Transform parent, List<GameObject> rocks)
    {
        var g = new GameObject("Moss").transform; g.SetParent(parent, false);
        var moss = new[] { "Grass01A", "Grass01B", "Grass01C" }.Select(n => (n, m: KiriNoShima.EditorTools.HolotnaVegetation.Mat("M_H_Moss" + n.Substring(7), n, mm =>
        {
            if (mm.HasProperty("_Color")) mm.SetColor("_Color", n.EndsWith("B") ? new Color(0.27f, 0.42f, 0.12f) : new Color(0.33f, 0.5f, 0.14f));
        }))).ToArray();
        int count = 0;
        foreach (var rock in rocks)
        {
            var lod0 = rock.GetComponentsInChildren<MeshFilter>().FirstOrDefault(f => f.name.EndsWith("_LOD0"));
            if (lod0 == null) continue;
            var mc = lod0.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = lod0.sharedMesh;
            Physics.SyncTransforms();
            var b = lod0.GetComponent<MeshRenderer>().bounds;
            int want = Mathf.Clamp(Mathf.RoundToInt(b.size.x * b.size.z * 0.2f), 2, 5), got = 0;
            for (int tries = 0; got < want && tries < want * 12; tries++)
            {
                float x = Mathf.Lerp(b.min.x, b.max.x, (float)rng.NextDouble()), z = Mathf.Lerp(b.min.z, b.max.z, (float)rng.NextDouble());
                if (!mc.Raycast(new Ray(new Vector3(x, b.max.y + 1f, z), Vector3.down), out var hit, b.size.y + 2f)) continue;
                if (hit.normal.y < 0.62f) continue;
                // Par touffes de 2 à 4 brins serrés (une plaque de mousse plutôt que des brins isolés)
                int n = rng.Next(2, 4);
                var (src, mat) = moss[rng.Next(moss.Length)];
                for (int k = 0; k < n; k++)
                {
                    var off = Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0) * Vector3.forward * (float)rng.NextDouble() * 0.28f;
                    var p = hit.point + off;
                    if (!mc.Raycast(new Ray(p + Vector3.up * 1f, Vector3.down), out var h2, 2f) || h2.normal.y < 0.5f) continue;
                    float s = 0.3f + (float)rng.NextDouble() * 0.28f;
                    KiriNoShima.EditorTools.HolotnaVegetation.Place(src, g, "MossTuft", h2.point + Vector3.down * 0.04f, (float)rng.NextDouble() * 360f,
                        new Vector3(s, s * (0.6f + (float)rng.NextDouble() * 0.4f), s), new Dictionary<string, Material> { { src, mat } }, castShadows: false);
                    count++;
                }
                got++;
            }
            Object.DestroyImmediate(mc);
        }
        return count;
    }

    static void Vegetation(Transform dressing, Terrain terrain)
    {
        var parent = new GameObject("Vegetation").transform;
        parent.SetParent(dressing, false);
        var bush = KiriNoShima.EditorTools.HolotnaVegetation.Mat("M_H_BushSmall", "Bush01", KiriNoShima.EditorTools.HolotnaVegetation.TuneBush);

        // Zones à garder libres (position, rayon)
        var blockers = new List<(Vector3 p, float r)>();
        foreach (var n in new[] { "Island_Blockout/House", "Island_Blockout/Runes", "Island_Blockout/Lanterns", "Island_Blockout/Torii", "Markers" })
            foreach (Transform t in GameObject.Find(n).GetComponentsInChildren<Transform>()) blockers.Add((t.position, 1.1f));
        var pathStones = GameObject.Find("Island_Blockout/Path").GetComponentsInChildren<Transform>().Skip(1).Select(t => t.position).ToList();
        foreach (var p in pathStones) blockers.Add((p, 0.75f));
        foreach (Transform t in GameObject.Find("Island_Blockout/Trees").GetComponentsInChildren<Transform>()) if (t.name == "Trunk") blockers.Add((t.position, 0.8f));
        // Pontons et couloir de montée ponton ouest → île : jamais de rocher (bloquait TestRamp)
        foreach (Transform t in GameObject.Find("Island_Blockout/Docks").GetComponentsInChildren<Transform>()) blockers.Add((t.position, 2.2f));
        var spawn = GameObject.Find("Markers/PlayerSpawn").transform.position;
        for (float x = spawn.x; x < -11f; x += 1f) blockers.Add((new Vector3(x, 0, spawn.z), 2.4f));
        blockers.AddRange(cornerBlockers);
        var house = GameObject.Find("Island_Blockout/House/Walls").transform.position;
        bool InHouse(float x, float z, float margin) => Mathf.Abs(x - house.x) < 6.5f + margin && Mathf.Abs(z - house.z) < 5.5f + margin;
        bool Blocked(float x, float z, float extra) => PondD(x, z) < 1.22f + extra * 0.6f || blockers.Any(b => (new Vector2(b.p.x - x, b.p.z - z)).sqrMagnitude < (b.r + extra) * (b.r + extra));
        float Ground(float x, float z) => terrain.SampleHeight(new Vector3(x, 0, z)) + terrain.transform.position.y;
        float Yaw() => (float)rng.NextDouble() * 360f;
        float Rn(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        // Repos et petit tour de l'ours (mêmes points que AgentScripts/BuildBear.cs) : pas de rocher ni de buisson
        var bearLoop = new[] { new Vector2(-3.6f, -2.2f), new Vector2(-7f, -4.5f), new Vector2(-6.2f, -9f), new Vector2(-1.6f, -8.8f), new Vector2(-1.4f, -4.6f), new Vector2(-3.6f, -2.2f) };
        bool OnBearRoute(float x, float z, float margin)
        {
            var q = new Vector2(x, z);
            for (int i = 0; i < bearLoop.Length - 1; i++)
            {
                var a = bearLoop[i]; var ab = bearLoop[i + 1] - a;
                float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / ab.sqrMagnitude);
                if ((a + ab * t - q).magnitude < margin) return true;
            }
            return false;
        }

        bool Spot(float clearance, float minH, out Vector3 p)
        {
            float x = Rn(-32f, 32f), z = Rn(-22f, 22f);
            p = new Vector3(x, Ground(x, z), z);
            if (p.y < minH || InHouse(x, z, 1f) || OnBearRoute(x, z, 1.8f + clearance)) return false;
            return !Blocked(x, z, clearance);
        }

        // Petits buissons (sans ombre portée : appels de dessin)
        int bushes = 0;
        for (int tries = 0; bushes < 18 && tries < 4000; tries++)
        {
            if (!Spot(1.2f, 1.0f, out var p)) continue;
            float s = Rn(0.45f, 0.8f);
            KiriNoShima.EditorTools.HolotnaVegetation.Place("Bush01", parent, "Shrub", p + Vector3.down * 0.08f, Yaw(),
                new Vector3(s, s * Rn(0.8f, 1.1f), s), new Dictionary<string, Material> { { "Bush01", bush } }, castShadows: false);
            blockers.Add((p, 0.9f)); bushes++;
        }

        // Rochers semés sur l'île (collision convexe pour les gros) et taches de galets
        var rockMats = new[] { "Rock01A", "Rock01B", "Rock01C" }.Select(n => KiriNoShima.EditorTools.HolotnaVegetation.Mat("M_H_" + n, n)).ToArray();
        int rocks = 0;
        for (int tries = 0; rocks < 24 && tries < 4000; tries++)
        {
            if (!Spot(1.6f, 1.05f, out var p)) continue;
            string id = rng.NextDouble() < 0.5 ? "Rock01" : "Rock02";
            var m = rockMats[rng.Next(rockMats.Length)];
            float s = Rn(0.22f, 0.5f);                                   // Rock01 ≈ 4,6 m de large au LOD0 → 1 à 2,3 m
            var go = KiriNoShima.EditorTools.HolotnaVegetation.Place(id, parent, "Rock", p + Vector3.down * s * 0.35f, Yaw(),
                new Vector3(s, s * Rn(0.6f, 1.0f), s), new Dictionary<string, Material> { { "Rock01A", m }, { "Rock01B", m }, { "Rock01C", m } }, castShadows: s > 0.32f);
            if (s > 0.32f)
            {
                var lod0 = go.GetComponentsInChildren<MeshFilter>().First(f => f.name.EndsWith("_LOD0"));
                var mc = lod0.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = lod0.sharedMesh; mc.convex = true;
            }
            blockers.Add((p, s * 2.4f)); rocks++;
        }
        int pebbles = 0;
        for (int tries = 0; pebbles < 30 && tries < 4000; tries++)
        {
            Vector3 p;
            // La moitié le long du chemin, le reste au hasard
            if (pebbles % 2 == 0)
            {
                var c = pathStones[rng.Next(pathStones.Count)];
                var off = Quaternion.Euler(0, Yaw(), 0) * Vector3.forward * Rn(0.9f, 1.6f);
                p = new Vector3(c.x + off.x, 0, c.z + off.z); p.y = Ground(p.x, p.z);
                if (Blocked(p.x, p.z, 0f) || InHouse(p.x, p.z, 0.5f)) continue;
            }
            else if (!Spot(0.4f, 0.95f, out p)) continue;
            var m = rockMats[rng.Next(rockMats.Length)];
            float s = Rn(0.5f, 0.9f);
            // Pente : les galets (une plaque plate de ~2 m) flottaient sur les talus. Trop raide → on passe ; sinon on les
            // incline selon le terrain et on les enfonce un peu.
            float rr = 1.1f * s, gx0 = Ground(p.x - rr, p.z), gx1 = Ground(p.x + rr, p.z), gz0 = Ground(p.x, p.z - rr), gz1 = Ground(p.x, p.z + rr);
            float drop = Mathf.Max(gx0, gx1, gz0, gz1) - Mathf.Min(gx0, gx1, gz0, gz1);
            if (drop > 0.55f) { Yaw(); continue; }
            var nrm = new Vector3(gx0 - gx1, 2f * rr, gz0 - gz1).normalized;
            var peb = KiriNoShima.EditorTools.HolotnaVegetation.Place("Pebbles01", parent, "Pebbles", p + Vector3.down * (0.05f + drop * 0.25f), Yaw(), Vector3.one * s,
                new Dictionary<string, Material> { { "Rock01A", m }, { "Rock01B", m }, { "Rock01C", m } }, castShadows: false);
            peb.transform.rotation = Quaternion.FromToRotation(Vector3.up, nrm) * peb.transform.rotation;
            pebbles++;
        }

        int details = GrassDetails(terrain, (x, z) => InHouse(x, z, 0.3f) || Blocked(x, z, 0f)
            || new Vector2(x - bearLoop[0].x, z - bearLoop[0].y).magnitude < 2.6f);   // l'ours dort sur l'herbe rase
        Debug.Log($"[DressIsland] végétation Holotna : {bushes} buissons, {rocks} rochers, {pebbles} galets, {details} détails d'herbe et de fleurs");
    }

    /// <summary>
    /// Herbe et lupins en détails de terrain instanciés (maillages Holotna, Shader Graph de vent par instance).
    /// Mode « nombre d'instances » : chaque case (≈ 0,8 × 0,6 m) reçoit 0 à quelques touffes.
    /// </summary>
    static float Hash01(int x, int y) { unchecked { uint h = (uint)(x * 73856093) ^ (uint)(y * 19349663) ^ 0x9E3779B9u; h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15; return (h & 0xffffff) / 16777216f; } }

    static int GrassDetails(Terrain terrain, System.Func<float, float, bool> excluded)
    {
        const string Dir = KiriNoShima.EditorTools.HolotnaVegetation.MatDir + "/Details";
        if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder(KiriNoShima.EditorTools.HolotnaVegetation.MatDir, "Details");
        GameObject Proto(string name, string prefab, Material mat)
        {
            var mesh = KiriNoShima.EditorTools.HolotnaVegetation.Prefab(prefab).GetComponentsInChildren<MeshFilter>().First(f => f.name.EndsWith("_LOD0")).sharedMesh;
            var go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            var asset = PrefabUtility.SaveAsPrefabAsset(go, $"{Dir}/{name}.prefab");
            Object.DestroyImmediate(go);
            return asset;
        }
        Material M(string n, System.Action<Material> tune) => KiriNoShima.EditorTools.HolotnaVegetation.Mat("M_H_" + n, n, tune);
        var protos = new[]
        {
            (Proto("D_GrassA", "Grass01A", M("Grass01A", KiriNoShima.EditorTools.HolotnaVegetation.TuneGrass)), 0.8f, 1.2f, 0.7f, 1.2f),
            (Proto("D_GrassB", "Grass01B", M("Grass01B", KiriNoShima.EditorTools.HolotnaVegetation.TuneGrass)), 0.8f, 1.2f, 0.7f, 1.2f),
            (Proto("D_GrassC", "Grass01C", M("Grass01C", KiriNoShima.EditorTools.HolotnaVegetation.TuneGrass)), 0.8f, 1.2f, 0.7f, 1.2f),
            (Proto("D_LupinBlue", "Flower01A", M("Flower01A", KiriNoShima.EditorTools.HolotnaVegetation.TuneFlower)), 1.3f, 1.8f, 1.3f, 2.1f),
            (Proto("D_LupinPurple", "Flower01B", M("Flower01B", KiriNoShima.EditorTools.HolotnaVegetation.TuneFlower)), 1.3f, 1.8f, 1.3f, 2.1f),
        };
        var td = terrain.terrainData;
        td.detailPrototypes = protos.Select(p => new DetailPrototype
        {
            prototype = p.Item1, usePrototypeMesh = true, useInstancing = true, renderMode = DetailRenderMode.VertexLit,
            minWidth = p.Item2, maxWidth = p.Item3, minHeight = p.Item4, maxHeight = p.Item5,
            noiseSpread = 0.3f, alignToGround = 0.4f, positionJitter = 1f, useDensityScaling = true,
        }).ToArray();
        const int res = 128;
        td.SetDetailResolution(res, 16);
        td.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);

        int ar = td.alphamapResolution;
        var alpha = td.GetAlphamaps(0, 0, ar, ar);
        var origin = terrain.transform.position; var size = td.size;
        var maps = Enumerable.Range(0, protos.Length).Select(_ => new int[res, res]).ToArray();
        int total = 0;
        for (int j = 0; j < res; j++)
            for (int i = 0; i < res; i++)
            {
                float u = (i + 0.5f) / res, v = (j + 0.5f) / res;
                float x = origin.x + u * size.x, z = origin.z + v * size.z;
                float h = td.GetInterpolatedHeight(u, v) + origin.y;
                if (h < 1.05f || excluded(x, z)) continue;
                int ai = Mathf.Min(ar - 1, (int)(u * ar)), aj = Mathf.Min(ar - 1, (int)(v * ar));
                float g = alpha[aj, ai, 0] + 0.45f * alpha[aj, ai, 1];      // herbe, un peu moins en sous-bois, rien sur roche/sable
                if (g < 0.25f) continue;
                // Herbe : 1 à 3 touffes par case selon la couche et un bruit doux ; variante par bruit
                float n = Mathf.PerlinNoise(x * 0.15f + 11f, z * 0.15f + 7f);
                int grass = Mathf.RoundToInt(g * (1.2f + 1.8f * n) + (float)rng.NextDouble() * 0.6f - 0.3f);
                float vn = Mathf.PerlinNoise(x * 0.35f + 40f, z * 0.35f + 3f);
                if (grass > 0) { maps[vn < 0.4f ? 0 : vn < 0.65f ? 1 : 2][j, i] = grass; total += grass; }
                // Lupins : grandes taches (bruit lent), bleu ou violet par une seconde tache, quelques isolés
                float f = Mathf.PerlinNoise(x * 0.09f + 70f, z * 0.09f + 21f);
                int lup = f > 0.58f ? Mathf.RoundToInt(Mathf.InverseLerp(0.58f, 0.75f, f) * 4f * g) : (rng.NextDouble() < 0.03 ? 1 : 0);
                // 40 % des lupins retirés (tirage fixe par case, sans toucher au reste du hasard)
                if (lup > 0 && Hash01(i, j) < 0.4f) lup = 0;
                if (lup > 0)
                {
                    bool purple = Mathf.PerlinNoise(x * 0.2f + 5f, z * 0.2f + 90f) > 0.5f;
                    maps[purple ? 4 : 3][j, i] = lup; total += lup;
                }
            }
        for (int k = 0; k < protos.Length; k++) td.SetDetailLayer(0, 0, k, maps[k]);
        terrain.detailObjectDistance = 60f;
        terrain.detailObjectDensity = 1f;
        EditorUtility.SetDirty(td);
        return total;
    }

    // =====================================================================
    // Ciel, soleil, brouillard d'ambiance
    // =====================================================================
    static void SkyAndLight()
    {
        var sky = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/M_Sky_TableMountain.mat");
        sky.SetFloat("_Rotation", SkyRotation);
        sky.SetFloat("_Exposure", 1.15f);
        sky.SetColor("_Tint", new Color(0.5f, 0.5f, 0.5f));
        RenderSettings.skybox = sky;
        RenderSettings.ambientMode = AmbientMode.Skybox;
        RenderSettings.ambientIntensity = 1f;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        RenderSettings.reflectionIntensity = 1f;

        var sun = GameObject.Find("Sun").GetComponent<Light>();
        sun.transform.rotation = Quaternion.Euler(14f, 60f, 0f);    // soleil bas au sud-ouest (devant-gauche de la vue de référence)
        sun.color = new Color(1f, 0.8f, 0.58f);
        sun.intensity = 2.3f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.85f;
        sun.shadowBias = 0.04f; sun.shadowNormalBias = 0.3f;
        RenderSettings.sun = sun;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        // Perspective atmosphérique : le lointain s'éclaircit et bleuit (référence)
        RenderSettings.fogStartDistance = 70f;
        RenderSettings.fogEndDistance = 1300f;
        RenderSettings.fogColor = new Color(0.72f, 0.78f, 0.86f);
    }

    // =====================================================================
    // Eau : shader maison, normal map tuilable générée, sonde de réflexion
    // =====================================================================
    static void Water(Transform root)
    {
        string nPath = GenDir + "/T_WaterNormal.png";
        if (!System.IO.File.Exists(nPath))
        {
            const int N = 512;
            var waves = new List<(int kx, int ky, float a, float ph)>();
            var wr = new Random(11);
            for (int k = 0; k < 26; k++)
            {
                int kx = wr.Next(-9, 10), ky = wr.Next(-9, 10);
                if (kx == 0 && ky == 0) continue;
                float f = Mathf.Sqrt(kx * kx + ky * ky);
                waves.Add((kx, ky, 1f / Mathf.Pow(f, 1.2f), (float)wr.NextDouble() * 6.283f));
            }
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = x / (float)N, v = y / (float)N, dx = 0, dy = 0;
                    foreach (var w in waves)
                    {
                        float arg = 6.2832f * (w.kx * u + w.ky * v) + w.ph;
                        float c = Mathf.Cos(arg) * w.a;
                        dx += c * w.kx; dy += c * w.ky;   // dérivées de Σ a·sin(...)
                    }
                    var n = new Vector3(-dx * 0.08f, -dy * 0.08f, 1f).normalized;
                    px[y * N + x] = new Color32((byte)((n.x * 0.5f + 0.5f) * 255), (byte)((n.y * 0.5f + 0.5f) * 255), (byte)((n.z * 0.5f + 0.5f) * 255), 255);
                }
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false, true);
            tex.SetPixels32(px); tex.Apply();
            System.IO.File.WriteAllBytes(nPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(nPath);
            var ti = (TextureImporter)AssetImporter.GetAtPath(nPath);
            ti.textureType = TextureImporterType.NormalMap; ti.wrapMode = TextureWrapMode.Repeat; ti.maxTextureSize = 512;
            ti.SaveAndReimport();
        }

        string mPath = GenDir + "/M_Water.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(mPath);
        if (m == null) { m = new Material(Shader.Find("KiriNoShima/Water")); AssetDatabase.CreateAsset(m, mPath); }
        m.shader = Shader.Find("KiriNoShima/Water");
        m.SetTexture("_NormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>(nPath));
        // Lac calme, presque miroir (référence) : vaguelettes larges et faibles
        m.SetFloat("_NormalStrength", 0.22f);
        m.SetFloat("_NormalTiling", 16f);
        m.SetFloat("_WaveSpeed", 0.02f);
        m.SetFloat("_DepthDistance", 1.8f);
        m.SetColor("_ShallowColor", new Color(0.16f, 0.27f, 0.25f, 0.6f));
        m.SetColor("_DeepColor", new Color(0.025f, 0.075f, 0.11f, 1f));
        m.SetFloat("_SpecPower", 900f);
        // Ligne d'écume le long de la plage et autour des rochers (bandes animées, recommandation n° 5)
        m.SetColor("_FoamColor", new Color(0.92f, 0.95f, 0.94f, 0.8f));
        m.SetFloat("_FoamDistance", 0.3f); m.SetFloat("_EdgeFade", 0.12f);
        m.SetFloat("_FoamBandWidth", 1.3f); m.SetFloat("_FoamBandSpeed", 0.3f); m.SetFloat("_FoamBandCount", 2.2f);
        EditorUtility.SetDirty(m);

        var water = root.Find("Water").GetComponent<MeshRenderer>();
        water.sharedMaterial = m;
        water.shadowCastingMode = ShadowCastingMode.Off;
        water.receiveShadows = true;
        water.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;

        // Sonde de réflexion au sud de l'île, à fleur d'eau : l'eau reflète l'île vue depuis le lac.
        var old = GameObject.Find("Dressing/Water_ReflectionProbe"); if (old) Object.DestroyImmediate(old);
        var pgo = new GameObject("Water_ReflectionProbe");
        pgo.transform.SetParent(GameObject.Find("Dressing").transform, false);
        pgo.transform.position = new Vector3(0f, 1.2f, -34f);
        var probe = pgo.AddComponent<ReflectionProbe>();
        probe.mode = ReflectionProbeMode.Baked;
        probe.size = new Vector3(400f, 200f, 400f);
        probe.resolution = 256;
        probe.hdr = true;
        probe.boxProjection = false;
        probe.importance = 1;
        probe.farClipPlane = 2500f;
        // Le décor lointain (calque 8 « Backdrop ») est caché par le brouillard au début : pas de reflet
        probe.cullingMask = ~(1 << 8);
    }

    static void BakeEnvironment()
    {
        // Pas de lightmaps : on calcule seulement l'éclairage d'ambiance et la réflexion du ciel.
        string lsPath = GenDir + "/Island_LightingSettings.lighting";
        var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(lsPath);
        if (ls == null) { ls = new LightingSettings(); AssetDatabase.CreateAsset(ls, lsPath); }
        ls.bakedGI = false; ls.realtimeGI = false;
        Lightmapping.lightingSettings = ls;
        Lightmapping.Bake();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
    }

    // =====================================================================
    // Post-traitement léger (compatible WebGL)
    // =====================================================================
    static void PostProcess(Transform dressing)
    {
        string path = GenDir + "/Island_Volume.asset";
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if (profile == null) { profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile, path); }
        foreach (var c in profile.components.ToList()) { profile.Remove(c.GetType()); }
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path)) if (o != profile) Object.DestroyImmediate(o, true);

        var tone = profile.Add<Tonemapping>(true); tone.mode.Override(TonemappingMode.ACES);
        var bloom = profile.Add<Bloom>(true); bloom.threshold.Override(1.05f); bloom.intensity.Override(0.55f); bloom.scatter.Override(0.65f);
        var ca = profile.Add<ColorAdjustments>(true); ca.postExposure.Override(0.35f); ca.contrast.Override(14f); ca.saturation.Override(16f);
        var wb = profile.Add<WhiteBalance>(true); wb.temperature.Override(5f); wb.tint.Override(2f);
        var smh = profile.Add<ShadowsMidtonesHighlights>(true);
        smh.shadows.Override(new Vector4(0.95f, 1f, 1.08f, 0f)); smh.highlights.Override(new Vector4(1.06f, 1.02f, 0.94f, 0f));
        var vig = profile.Add<Vignette>(true); vig.intensity.Override(0.22f); vig.smoothness.Override(0.45f);
        foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
        EditorUtility.SetDirty(profile);

        var go = new GameObject("PostProcess_Volume");
        go.transform.SetParent(dressing, false);
        var vol = go.AddComponent<Volume>();
        vol.isGlobal = true; vol.priority = 0; vol.sharedProfile = profile;

        foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
        {
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            cam.allowHDR = true;
        }
    }

    static void RenderPipelineSettings()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset", new[] { "Assets" }))
        {
            var a = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(guid));
            a.supportsHDR = true;
            a.supportsCameraDepthTexture = true;   // pour l'eau (phase 4, étape B)
            a.shadowDistance = 75f;
            a.shadowCascadeCount = 2;
            var so = new SerializedObject(a);
            void SetInt(string p, int v) { var sp = so.FindProperty(p); if (sp != null) sp.intValue = v; }
            void SetBool(string p, bool v) { var sp = so.FindProperty(p); if (sp != null) sp.boolValue = v; }
            SetInt("m_MainLightShadowmapResolution", 2048);
            SetBool("m_SoftShadowsSupported", true);
            SetBool("m_MainLightShadowsSupported", true);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(a);
        }
    }
}
