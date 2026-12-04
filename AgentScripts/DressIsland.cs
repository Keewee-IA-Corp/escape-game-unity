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
        Corner(dressing, terrain); log.Add("coin de la montagne (crête + tunnel)");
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
            Layer("coast_sand_01", 4f)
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
        for (int j = 0; j < ar; j++)
            for (int i = 0; i < ar; i++)
            {
                float u = (i + 0.5f) / ar, v = (j + 0.5f) / ar;
                float x = origin.x + u * size.x, z = origin.z + v * size.z;
                float h = td.GetInterpolatedHeight(u, v) + origin.y;
                float steep = td.GetSteepness(u, v);
                float n = Mathf.PerlinNoise(x * 0.18f + 3f, z * 0.18f + 9f);

                float sand = Mathf.InverseLerp(0.55f, 0.1f, h);
                sand = Mathf.Max(sand, Mathf.InverseLerp(1.14f, 0.96f, PondD(x, z)));   // fond et berge de l'étang du Vent
                float rock = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(24f, 38f, steep)) * (1f - sand);
                // Sous-bois : autour de la maison, le long du chemin, taches de bruit
                float dHouse = Vector2.Distance(new Vector2(x, z), new Vector2(house.x, house.z));
                float nearPath = 0f;
                foreach (var p in pathStones) { float d = Vector2.Distance(new Vector2(x, z), new Vector2(p.x, p.z)); if (d < 1.4f) nearPath = Mathf.Max(nearPath, 1f - d / 1.4f); }
                float forest = Mathf.Clamp01(Mathf.InverseLerp(8f, 5f, dHouse) * 0.8f + nearPath * 0.7f + Mathf.InverseLerp(0.62f, 0.8f, n) * 0.6f);
                forest *= (1f - rock) * (1f - sand);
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
    // =====================================================================
    // Coin de la montagne (nord-est) : l'épreuve de la Terre (torii, estampe, rune, blocs) est fermée
    // par une crête de rochers Holotna qui part de l'eau au nord et rejoint l'eau à l'est.
    // On y entre par un court tunnel de roche, côté maison (référence : References/tunnelView.png).
    // Collisions : boîtes invisibles (passage net), les rochers sont décoratifs.
    // =====================================================================
    /// <summary>Distance normalisée au centre de l'étang du Vent (1 = bord de l'eau ; repère posé par BuildIsland).</summary>
    static Transform pondT;
    static float PondD(float x, float z)
    {
        if (pondT == null) { var mk = GameObject.Find("Island_Blockout/GardenPond"); if (mk == null) return 99f; pondT = mk.transform; }
        var t = pondT; float u = (x - t.position.x) / t.localScale.x, v = (z - t.position.z) / t.localScale.z;
        return Mathf.Sqrt(u * u + v * v);
    }

    static readonly List<(Vector3 p, float r)> cornerBlockers = new List<(Vector3 p, float r)>();
    // Tunnel allongé (8 m) : l'épreuve de la Terre a été décalée de 4 m vers l'est (BuildIsland.EarthShift)
    public static readonly Vector3 TunnelCenter = new Vector3(14.8f, 0f, 8.5f);
    const float TunnelLength = 8f, TunnelWidth = 3f, TunnelHeight = 3.6f;

    static void Corner(Transform dressing, Terrain terrain)
    {
        cornerBlockers.Clear();
        var parent = new GameObject("Corner").transform;
        parent.SetParent(dressing, false);
        var walls = new GameObject("Corner_Walls").transform; walls.SetParent(parent, false);
        var rockMats = new[] { "Rock01A", "Rock01B", "Rock01C" }.Select(n => KiriNoShima.EditorTools.HolotnaVegetation.Mat("M_H_" + n, n)).ToArray();
        float Ground(float x, float z) => terrain.SampleHeight(new Vector3(x, 0, z)) + terrain.transform.position.y;
        float Rn(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        Dictionary<string, Material> Remap(Material m) => new Dictionary<string, Material> { { "Rock01A", m }, { "Rock01B", m }, { "Rock01C", m } };

        var mossy = new List<GameObject>();   // rochers du tunnel : recevront des touffes d'herbe (mousse)
        GameObject Rock(string prefab, Vector3 pos, float yaw, Vector3 scale, bool moss = false)
        {
            var go = KiriNoShima.EditorTools.HolotnaVegetation.Place(prefab, parent, "CornerRock", pos, yaw, scale, Remap(rockMats[rng.Next(rockMats.Length)]));
            if (moss) mossy.Add(go);
            return go;
        }
        // Mur invisible le long d'un segment (nommé « RockWall » : sons de pas « pierre » si on le frôle)
        void Wall(Vector3 a, Vector3 b, float thick, float height = 9f)
        {
            var mid = (a + b) * 0.5f; var d = b - a; d.y = 0;
            var go = new GameObject("RockWall"); go.transform.SetParent(walls, false);
            go.transform.SetPositionAndRotation(new Vector3(mid.x, Ground(mid.x, mid.z) - 2f + height * 0.5f, mid.z), Quaternion.LookRotation(d.normalized));
            var bc = go.AddComponent<BoxCollider>(); bc.size = new Vector3(thick, height, d.magnitude + 0.6f);
            go.isStatic = true;
        }
        // Chaîne de rochers le long d'une ligne brisée
        void Ridge(Vector3[] pts, float sMin, float sMax, float thick, float spacing = 3.2f)
        {
            for (int i = 0; i < pts.Length - 1; i++)
            {
                Wall(pts[i], pts[i + 1], thick);
                float len = Vector3.Distance(pts[i], pts[i + 1]);
                int n = Mathf.Max(1, Mathf.RoundToInt(len / spacing));
                for (int k = 0; k < n; k++)
                {
                    var p = Vector3.Lerp(pts[i], pts[i + 1], (k + Rn(0.2f, 0.8f)) / n);
                    float s = Rn(sMin, sMax);
                    float g = Mathf.Max(Ground(p.x, p.z), -1.2f);   // dans l'eau : le rocher émerge quand même
                    Rock("Rock01", new Vector3(p.x, g + 1.2f * s, p.z), Rn(0, 360), new Vector3(s * Rn(0.9f, 1.15f), s * Rn(0.95f, 1.25f), s * Rn(0.9f, 1.15f)));
                    cornerBlockers.Add((p, 3.2f * s + 0.6f));
                }
            }
        }

        // Tunnel : axe ouest → est à travers le flanc ouest de la crête
        var c = TunnelCenter; c.y = Ground(c.x, c.z);
        var ax = Vector3.right; var side = Vector3.forward;
        float hw = TunnelWidth * 0.5f, hl = TunnelLength * 0.5f;
        // Parois : quatre gros rochers de chaque côté ; toit : trois rochers aplatis imbriqués
        foreach (float sgn in new[] { -1f, 1f })
        {
            foreach (float along in new[] { -3.1f, -1.05f, 1.05f, 3.1f })
            {
                var p = c + side * sgn * (hw + 2.3f + Rn(-0.15f, 0.25f)) + ax * (along + Rn(-0.25f, 0.25f));
                Rock("Rock01", new Vector3(p.x, Ground(p.x, p.z) + 1.6f, p.z), Rn(0, 360), new Vector3(Rn(0.78f, 0.88f), Rn(0.95f, 1.1f), Rn(0.85f, 0.95f)), moss: true);
            }
            // Rochers d'angle aux deux bouches : l'entrée se lit comme une ouverture dans la roche
            foreach (float end in new[] { -1f, 1f })
            {
                var q = c + ax * end * (hl + 0.5f) + side * sgn * (hw + 1.15f);
                float s = Rn(0.4f, 0.5f);
                Rock("Rock01", new Vector3(q.x, Ground(q.x, q.z) + 1.1f * s, q.z), Rn(0, 360), new Vector3(s, s * Rn(1.1f, 1.3f), s), moss: true);
            }
            // Collision de la paroi (face intérieure alignée sur la largeur du tunnel)
            var w0 = c + side * sgn * (hw + 1.2f) - ax * (hl + 0.8f); var w1 = c + side * sgn * (hw + 1.2f) + ax * (hl + 0.8f);
            Wall(w0, w1, 2.4f);
        }
        // Toit : deux Rock01 aplatis qui s'imbriquent (maillage fermé : Rock02 a une base ouverte, on voyait
        // l'intérieur du rocher en passant dessous). Leur point le plus bas est calé sur la hauteur du tunnel.
        const float Rock01Bottom = 2.86f;   // Rock01 : y local de -2,86 à 2,62
        foreach (var (along, yaw, sxz, sy) in new[] { (-2.75f, Rn(0, 360), 0.78f, 0.5f), (0.05f, Rn(0, 360), 0.74f, 0.56f), (2.8f, Rn(0, 360), 0.77f, 0.52f) })
            Rock("Rock01", c + ax * along + Vector3.up * (TunnelHeight + Rock01Bottom * sy), yaw, new Vector3(sxz * 1.3f, sy, sxz * 1.3f), moss: true);   // large : couvre jusqu'aux parois
        var roofC = new GameObject("TunnelRoof"); roofC.transform.SetParent(walls, false);
        roofC.transform.position = c + Vector3.up * (TunnelHeight + 1.2f);
        roofC.AddComponent<BoxCollider>().size = new Vector3(TunnelLength + 1f, 2.4f, TunnelWidth + 3f);
        roofC.isStatic = true;
        // Rochers de couronnement au-dessus du toit (silhouette de colline, comme la référence)
        Rock("Rock01", c + Vector3.up * (TunnelHeight + 2.6f) + side * 1.2f - ax * 1.4f, Rn(0, 360), Vector3.one * 0.75f, moss: true);
        Rock("Rock01", c + Vector3.up * (TunnelHeight + 2.2f) - side * 1.6f + ax * 0.8f, Rn(0, 360), Vector3.one * 0.6f, moss: true);
        Rock("Rock01", c + Vector3.up * (TunnelHeight + 2.4f) + side * 0.6f + ax * 2.6f, Rn(0, 360), Vector3.one * 0.62f, moss: true);
        for (float t = -hl - 2.5f; t <= hl + 2.5f; t += 1f) cornerBlockers.Add((c + ax * t, hw + 0.4f));   // sol du tunnel dégagé
        var mk = new GameObject("Tunnel_Center"); mk.transform.SetParent(parent, false); mk.transform.position = c;

        // Crête nord (du tunnel jusque dans l'eau) et crête sud-est (du tunnel jusque dans l'eau à l'est).
        // Elle passe au large des blocs de la Terre (z >= 4,7) et du buisson des carillons (z ~ -3,6).
        float edge = hw + 2.4f;
        Ridge(new[] { new Vector3(c.x - 0.6f, 0, c.z + edge), new Vector3(12.8f, 0, 14.5f), new Vector3(11.5f, 0, 18f), new Vector3(10.8f, 0, 21.5f), new Vector3(10.4f, 0, 24.5f) }, 0.75f, 0.95f, 3f);
        // Crête sud-est, plus haute et plus serrée : depuis les lumières du Vent et l'étang, on ne voit pas l'épreuve de la Terre
        Ridge(new[] { new Vector3(c.x + 0.1f, 0, c.z - edge), new Vector3(15.6f, 0, 3.4f), new Vector3(17.2f, 0, 1.8f), new Vector3(20f, 0, 1.5f),
                      new Vector3(23f, 0, 1.7f), new Vector3(27f, 0, 1.9f), new Vector3(31f, 0, 2.2f), new Vector3(34.5f, 0, 2.4f) }, 0.66f, 0.84f, 2.4f, spacing: 2.4f);

        // Cerisiers en fleurs qui encadrent l'entrée du tunnel (buissons roses posés contre la roche)
        var pinkMat = AssetDatabase.LoadAssetAtPath<Material>(KiriNoShima.EditorTools.HolotnaVegetation.MatDir + "/M_H_BushSakura.mat");
        if (pinkMat != null)
        {
            var pink = new Dictionary<string, Material> { { "Bush01", pinkMat } };
            float e = hl + 0.3f;
            var spots = new[] { (new Vector3(-e - 0.3f, 0, 2.9f), 2.6f, 1.0f), (new Vector3(-e - 0.1f, 0, -2.8f), 2.2f, 0.9f),
                                (new Vector3(-e + 1.2f, 0, 3.6f), 4.4f, 0.8f), (new Vector3(-e + 1.4f, 0, -3.4f), 4.0f, 0.75f),
                                (new Vector3(e + 0.3f, 0, 3.0f), 2.4f, 0.85f), (new Vector3(e + 0.1f, 0, -2.9f), 2.6f, 0.8f) };
            foreach (var (off, h, s) in spots)
            {
                var p = c + off; p.y = Ground(p.x, p.z) + h;
                KiriNoShima.EditorTools.HolotnaVegetation.Place("Bush01", parent, "TunnelBlossom", p, Rn(0, 360), new Vector3(s, s * 0.8f, s), pink, castShadows: false);
            }
        }
        // Galets devant chaque entrée
        foreach (float sgn in new[] { -1f, 1f })
        {
            var p = c + ax * sgn * (hl + 1.6f) + side * Rn(-0.6f, 0.6f); p.y = Ground(p.x, p.z) - 0.03f;
            KiriNoShima.EditorTools.HolotnaVegetation.Place("Pebbles01", parent, "Pebbles", p, Rn(0, 360), Vector3.one * 0.8f, Remap(rockMats[0]), castShadows: false);
        }
        int tufts = MossTufts(parent, mossy);
        Debug.Log($"[DressIsland] coin de la montagne : tunnel en {c}, {parent.childCount} objets, {tufts} touffes de mousse");
    }

    /// <summary>
    /// Brins d'herbe sur le dessus des rochers du tunnel (font office de mousse) : on vise le maillage du rocher
    /// par des rayons verticaux (collision temporaire) et on garde les points assez plats.
    /// Objets séparés, jamais fusionnés (le vent du shader se calcule dans l'espace de chaque touffe).
    /// </summary>
    static int MossTufts(Transform parent, List<GameObject> rocks)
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
            KiriNoShima.EditorTools.HolotnaVegetation.Place("Pebbles01", parent, "Pebbles", p + Vector3.down * 0.03f, Yaw(), Vector3.one * s,
                new Dictionary<string, Material> { { "Rock01A", m }, { "Rock01B", m }, { "Rock01C", m } }, castShadows: false);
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
