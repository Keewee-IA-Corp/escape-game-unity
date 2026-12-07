// Phase 31 — Épreuve de l'Eau, seconde partie : le monde sous le ponton ouest et le corail aux perles (régénérable).
// À lancer après BuildPuzzles (et DressExtras) :
//   unity command script run --file AgentScripts/BuildUnderwater.cs --entry BuildUnderwater.All --timeout 600
// Tout est fait par code : coraux, poissons, algues, sable, reflets, rayons, plaque de corail et ses alvéoles.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KiriNoShima.Core;
using KiriNoShima.Puzzles;
using KiriNoShima.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static class BuildUnderwater
{
    const string Gen = "Assets/_Project/Art/Generated";
    const string Bank = Gen + "/Underwater_Meshes.asset";
    const string FxDir = "Assets/NamuFX/StylizedWaterEffects/Prefabs/";
    static Mesh bank;
    static System.Random rng = new System.Random(17);
    static Terrain terrain;
    static float Rn(float a, float b) => a + (float)rng.NextDouble() * (b - a);
    static float Floor(float x, float z) => terrain.SampleHeight(new Vector3(x, 0, z)) + terrain.transform.position.y;
    static GameObject Fx(string n) => AssetDatabase.LoadAssetAtPath<GameObject>(FxDir + n + ".prefab");

    // Repères (calculés depuis les pieux du ponton ouest)
    static Vector3 plateC;            // centre de la plaque (face avant)
    static Vector3 viewC;             // œil du joueur sous l'eau
    static float postZ;
    static float postA, postB;        // x des deux pieux qui tiennent la plaque

    public static string All()
    {
        rng = new System.Random(17);
        AssetDatabase.Refresh();
        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Island.unity", OpenSceneMode.Single);
        AssetDatabase.DeleteAsset(Bank);
        bank = new Mesh { name = "Underwater_Meshes" };
        AssetDatabase.CreateAsset(bank, Bank);
        terrain = Terrain.activeTerrain;

        var old = GameObject.Find("Gameplay/Underwater"); if (old) Object.DestroyImmediate(old);
        var root = new GameObject("Underwater").transform;
        root.SetParent(GameObject.Find("Gameplay").transform, false);
        var content = new GameObject("Content").transform; content.SetParent(root, false);

        // Pieux nord du ponton ouest : la plaque est prise entre deux d'entre eux
        var dock = GameObject.Find("Dock_West").transform;
        var posts = dock.parent.Cast<Transform>().Where(c => c.name == "Post" && Mathf.Abs(c.position.z - 1.43f) < 0.2f && c.position.x < -23f && c.position.x > -40f)
            .OrderByDescending(c => c.position.x).ToList();
        postZ = posts[0].position.z;
        postA = posts[3].position.x; postB = posts[4].position.x;           // -32.54 et -35.14
        float px = (postA + postB) / 2f;
        plateC = new Vector3(px, -1.33f, postZ + 0.1f);
        viewC = new Vector3(px, -1.42f, postZ + 2.55f);

        var log = new List<string>();
        var dive = root.gameObject.AddComponent<UnderwaterDive>();
        log.Add(Plate(root, content));
        log.Add(Posts(content, dock));
        log.Add(Seabed(content));
        var life = content.gameObject.AddComponent<UnderwaterLife>();
        var sway = new List<Transform>();
        var scroll = new List<Renderer>(); var speeds = new List<Vector2>();
        log.Add(Surface(content, scroll, speeds));
        var rays = new List<Transform>();
        log.Add(Rays(content, rays));
        log.Add(Corals(content, sway));
        log.Add(Kelp(content, sway));
        log.Add(Plants(content, sway));
        log.Add(Fish(content));
        log.Add(Bubbles(content));
        log.Add(Rope(content));
        // caustiques (créés par Seabed)
        var caust = content.Find("Caustics"); if (caust) { scroll.Add(caust.GetComponent<Renderer>()); speeds.Add(new Vector2(0.018f, 0.011f)); }
        Set(life, "swaying", null); SetArray(life, "swaying", sway.ToArray());
        SetArray(life, "scrolling", scroll.ToArray());
        SetVec2Array(life, "scrollSpeed", speeds.ToArray());
        SetArray(life, "rays", rays.ToArray());

        // Repères de la plongée
        var fp = new GameObject("FloatPoint").transform; fp.SetParent(root, false);
        fp.SetPositionAndRotation(viewC, Quaternion.Euler(4f, 180f, 0f));
        var dp = new GameObject("DropPoint").transform; dp.SetParent(root, false);
        dp.position = new Vector3(px, 0f, postZ + 3.2f);
        Set(dive, "content", content.gameObject);
        Set(dive, "floatPoint", fp); Set(dive, "dropPoint", dp);
        Set(dive, "spawnPoint", GameObject.Find("Markers/PlayerSpawn").transform);
        var rune = GameObject.Find("Rune_Water"); if (rune) Set(dive, "lookTarget", rune.transform);
        Set(dive, "beamFx", Fx("Water_Beam")); Set(dive, "bubblesFx", Fx("Bubbles_Vertical_Loop"));
        Set(dive, "splashFx", Fx("Water_Splash_A")); Set(dive, "burstFx", Fx("Water_Ball_Explosion"));
        Set(dive, "bubbleBurst", BubbleSystem(content, "BubbleBurst", false));
        Set(dive, "funnelMaterial", AlphaMaterial("M_UW_Funnel", StreakTexture(), new Color(0.82f, 0.95f, 1f, 0.8f)));

        content.gameObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return string.Join(" | ", log);
    }

    // =====================================================================
    // Plaque de corail et alvéoles
    // =====================================================================
    const float Cell = 0.165f, Depth = 0.05f;

    static string Plate(Transform root, Transform content)
    {
        var pgo = new GameObject("CoralPuzzle"); pgo.transform.SetParent(root, false);
        var puzzle = pgo.AddComponent<CoralPuzzle>();
        Set(puzzle, "element", (int)Element.Water);

        var plate = new GameObject("CoralPlate").transform; plate.SetParent(content, false);
        plate.SetPositionAndRotation(plateC, Quaternion.Euler(0f, 180f, 0f));     // +z local = vers le ponton (dans la plaque)
        var slab = new GameObject("Slab"); slab.transform.SetParent(plate, false);
        float halfW = Mathf.Abs(postA - postB) / 2f - 0.02f;
        slab.AddComponent<MeshFilter>().sharedMesh = Store(PlateMesh(halfW, 1.2f, 0.2f));
        var slabR = slab.AddComponent<MeshRenderer>(); slabR.sharedMaterial = CoralPlateMaterial();
        var bc = plate.gameObject.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0, 0.05f); bc.size = new Vector3(halfW * 2f, 2.4f, 0.3f);
        var cp = plate.gameObject.AddComponent<CoralPlate>(); Set(cp, "puzzle", puzzle);

        // Grille : alvéoles en relief (palette aquatique : rose pâle, sable, bleu ; perles blanches)
        var board = new GameObject("Board").transform; board.SetParent(plate, false);
        board.localPosition = new Vector3(0f, 0.02f, -0.15f);
        var hex = Store(HexPrism("CoralCell", Cell * 0.9f, Depth, 0.018f));
        var cellMat = Lit("M_UW_Cell", Color.white, 0.55f, new Color(0.01f, 0.01f, 0.01f));
        var pearlMat = Lit("M_UW_Pearl", new Color(0.97f, 0.96f, 0.98f), 0.95f, new Color(0.16f, 0.17f, 0.2f));
        var font = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/_Project/Art/Fonts/NotoSerifJP SDF.asset");
        var numMat = TmpPlain(font, "M_UW_Number");
        var sphere = Resources.GetBuiltinResource<Mesh>("New-Sphere.fbx");
        int N = CoralGenerator.Count;
        var cells = new Renderer[N]; var nums = new TMPro.TextMeshPro[N]; var pearls = new Renderer[N];
        float fontSize = 0f;
        for (int i = 0; i < N; i++)
        {
            var p = CoralGenerator.Position(i, Cell);
            var c = new GameObject("Cell_" + i); c.transform.SetParent(board, false);
            c.transform.localPosition = new Vector3(p.x, p.y, 0f);
            c.AddComponent<MeshFilter>().sharedMesh = hex;
            var r = c.AddComponent<MeshRenderer>(); r.sharedMaterial = cellMat; r.shadowCastingMode = ShadowCastingMode.Off;
            cells[i] = r;
            var tgo = new GameObject("Number"); tgo.transform.SetParent(c.transform, false);
            tgo.transform.localPosition = new Vector3(0f, -0.004f, -Depth - 0.003f);
            var t = tgo.AddComponent<TMPro.TextMeshPro>();
            t.font = font; t.fontSharedMaterial = numMat; t.alignment = TMPro.TextAlignmentOptions.Center;
            t.textWrappingMode = TMPro.TextWrappingModes.NoWrap; t.color = new Color(0.06f, 0.2f, 0.42f);
            t.rectTransform.sizeDelta = new Vector2(Cell * 1.4f, Cell * 1.4f);
            if (i == 0)
            {
                t.enableAutoSizing = true; t.fontSizeMin = 0.1f; t.fontSizeMax = 20f; t.rectTransform.sizeDelta = new Vector2(Cell * 0.9f, Cell * 0.9f);
                t.text = "6"; t.ForceMeshUpdate(); fontSize = t.fontSize; t.enableAutoSizing = false; t.rectTransform.sizeDelta = new Vector2(Cell * 1.4f, Cell * 1.4f);
            }
            t.fontSize = fontSize; t.text = "";
            nums[i] = t;
            var pg = new GameObject("Pearl"); pg.transform.SetParent(c.transform, false);
            pg.transform.localPosition = new Vector3(0f, 0f, -Depth - 0.035f); pg.transform.localScale = Vector3.one * 0.13f;
            pg.AddComponent<MeshFilter>().sharedMesh = sphere;
            var pr = pg.AddComponent<MeshRenderer>(); pr.sharedMaterial = pearlMat; pr.shadowCastingMode = ShadowCastingMode.Off; pr.enabled = false;
            pearls[i] = pr;
        }
        // Sélecteur : liseré hexagonal lumineux
        var sel = new GameObject("Selector"); sel.transform.SetParent(board, false);
        sel.AddComponent<MeshFilter>().sharedMesh = Store(HexRing("CoralSelector", Cell * 0.98f, Cell * 0.8f));
        var sr = sel.AddComponent<MeshRenderer>(); sr.sharedMaterial = AdditiveMaterial("M_UW_Selector", null, new Color(0.9f, 1.4f, 1.8f, 1f)); sr.shadowCastingMode = ShadowCastingMode.Off;
        sr.enabled = false;
        // Lueur douce devant la plaque
        var lg = new GameObject("CoralLight"); lg.transform.SetParent(plate, false); lg.transform.localPosition = new Vector3(0f, 0.3f, -1.4f);
        var light = lg.AddComponent<Light>(); light.type = LightType.Point; light.range = 4.5f; light.intensity = 1.1f; light.color = new Color(0.75f, 0.93f, 1f); light.shadows = LightShadows.None;
        // Petites excroissances de corail sur le pourtour de la plaque
        var rim = new List<CombineInstance>();
        for (int k = 0; k < 26; k++)
        {
            float a = k / 26f * Mathf.PI * 2f + Rn(-0.08f, 0.08f);
            var at = new Vector3(Mathf.Cos(a) * halfW * 0.97f, Mathf.Sin(a) * 1.16f, Rn(-0.12f, -0.02f));
            var m = rng.NextDouble() < 0.5 ? BranchCoral(Rn(0.12f, 0.22f), 2) : Polyps(Rn(0.06f, 0.1f));
            rim.Add(new CombineInstance { mesh = m, transform = Matrix4x4.TRS(at, Quaternion.LookRotation(Vector3.forward, new Vector3(Mathf.Cos(a), Mathf.Sin(a), -0.6f).normalized) * Quaternion.Euler(-90, 0, 0), Vector3.one) });
        }
        var rimGo = new GameObject("RimCorals"); rimGo.transform.SetParent(plate, false);
        var rimMesh = new Mesh { name = "RimCorals", indexFormat = IndexFormat.UInt32 }; rimMesh.CombineMeshes(rim.ToArray(), true, true);
        rimGo.AddComponent<MeshFilter>().sharedMesh = Store(rimMesh);
        rimGo.AddComponent<MeshRenderer>().sharedMaterial = Lit("M_UW_RimCoral", new Color(1f, 0.72f, 0.8f), 0.35f, new Color(0.12f, 0.06f, 0.08f));

        Set(puzzle, "board", board); Set(puzzle, "cellSize", Cell);
        SetArray(puzzle, "cells", cells); SetArray(puzzle, "numbers", nums); SetArray(puzzle, "pearls", pearls);
        Set(puzzle, "selector", sr); Set(puzzle, "plate", slabR); Set(puzzle, "glowLight", light);
        return $"corail : plaque {halfW * 2f:F2} m entre les pieux {postA:F2}/{postB:F2}, police {fontSize:F2}";
    }

    // =====================================================================
    // Pieux prolongés jusqu'au fond, coquillages
    // =====================================================================
    static string Posts(Transform content, Transform dock)
    {
        var g = new GameObject("Posts").transform; g.SetParent(content, false);
        var cyl = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
        var wood = Lit("M_UW_PostWood", new Color(0.34f, 0.24f, 0.16f), 0.1f, new Color(0.075f, 0.055f, 0.04f));
        int n = 0;
        var barn = new List<CombineInstance>();
        foreach (Transform c in dock.parent)
        {
            if (c.name != "Post" || c.position.x > -23f || c.position.x < -40f || Mathf.Abs(c.position.z) > 1.6f) continue;
            float bottom = c.position.y - c.localScale.y, floor = Floor(c.position.x, c.position.z) - 0.25f;
            if (floor >= bottom) continue;
            // Manchon un peu plus large que le pieu, du fond jusque sous la surface : sous le ponton le pieu d'origine
            // (éclairage précalculé) paraît noir ; le manchon a son propre bois, légèrement émissif.
            const float top = -0.04f;
            var e = new GameObject("PostUnder"); e.transform.SetParent(g, false);
            e.transform.position = new Vector3(c.position.x, (top + floor) / 2f, c.position.z);
            e.transform.localScale = new Vector3(c.localScale.x * 1.03f, (top - floor) / 2f, c.localScale.z * 1.03f);
            e.AddComponent<MeshFilter>().sharedMesh = cyl;
            e.AddComponent<MeshRenderer>().sharedMaterial = wood;
            // Bernacles et coquillages autour du pieu
            for (int k = 0; k < 14; k++)
            {
                float a = Rn(0f, Mathf.PI * 2f), y = Rn(floor + 0.2f, -0.3f);
                var nrm = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var at = new Vector3(c.position.x, y, c.position.z) + nrm * c.localScale.x * 0.52f;
                barn.Add(new CombineInstance { mesh = Barnacle(Rn(0.025f, 0.05f)), transform = Matrix4x4.TRS(at, Quaternion.FromToRotation(Vector3.up, nrm), Vector3.one) });
            }
            n++;
        }
        var bg = new GameObject("Barnacles"); bg.transform.SetParent(g, false);
        var bm = new Mesh { name = "Barnacles", indexFormat = IndexFormat.UInt32 }; bm.CombineMeshes(barn.ToArray(), true, true);
        bg.AddComponent<MeshFilter>().sharedMesh = Store(bm);
        bg.AddComponent<MeshRenderer>().sharedMaterial = Lit("M_UW_Barnacle", new Color(0.86f, 0.84f, 0.78f), 0.2f, new Color(0.02f, 0.02f, 0.02f));
        return $"{n} pieux prolongés";
    }

    // =====================================================================
    // Fond de sable, reflets (caustiques)
    // =====================================================================
    static string Seabed(Transform content)
    {
        var c = new Vector3(plateC.x, 0f, 2.5f);
        const float Rad = 26f; const int G = 64;
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>(); var vc = new List<Vector3>(); var tc = new List<int>();
        var idx = new int[G + 1, G + 1];
        for (int j = 0; j <= G; j++)
            for (int i = 0; i <= G; i++)
            {
                float x = c.x - Rad + 2f * Rad * i / G, z = c.z - Rad + 2f * Rad * j / G;
                float y = Floor(x, z) + 0.02f + Mathf.PerlinNoise(x * 0.4f, z * 0.4f) * 0.08f;
                idx[i, j] = v.Count;
                v.Add(new Vector3(x, Mathf.Min(y, -0.08f), z)); uv.Add(new Vector2(x * 0.25f, z * 0.25f));
            }
        for (int j = 0; j < G; j++)
            for (int i = 0; i < G; i++)
            {
                int a = idx[i, j], b = idx[i + 1, j], d = idx[i, j + 1], e = idx[i + 1, j + 1];
                var mid = (v[a] + v[e]) / 2f;
                if (new Vector2(mid.x - c.x, mid.z - c.z).magnitude > Rad) continue;
                if (Floor(mid.x, mid.z) > -0.15f) continue;   // hors de l'eau
                tri.AddRange(new[] { a, d, b, b, d, e });
            }
        var m = new Mesh { name = "Seabed", indexFormat = IndexFormat.UInt32 };
        m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0); FixNormals(m); m.RecalculateBounds();
        var sb = new GameObject("Seabed"); sb.transform.SetParent(content, false);
        sb.AddComponent<MeshFilter>().sharedMesh = Store(m);
        var r = sb.AddComponent<MeshRenderer>(); r.sharedMaterial = SandMaterial(); r.shadowCastingMode = ShadowCastingMode.Off;
        // Caustiques : même maillage un peu au-dessus, additif, la texture glisse
        var cm = Object.Instantiate(m); cm.name = "Caustics";
        var cv = cm.vertices; for (int k = 0; k < cv.Length; k++) cv[k] += Vector3.up * 0.03f; cm.vertices = cv;
        var uv2 = cm.uv; for (int k = 0; k < uv2.Length; k++) uv2[k] *= 1.1f; cm.uv = uv2;
        cm.RecalculateBounds();
        var ca = new GameObject("Caustics"); ca.transform.SetParent(content, false);
        ca.AddComponent<MeshFilter>().sharedMesh = Store(cm);
        var cr = ca.AddComponent<MeshRenderer>(); cr.sharedMaterial = AdditiveMaterial("M_UW_Caustics", CausticsTexture(), new Color(0.5f, 0.8f, 0.9f, 0.22f));
        cr.shadowCastingMode = ShadowCastingMode.Off; cr.receiveShadows = false;
        // Rochers épars
        var rocks = new List<CombineInstance>();
        for (int k = 0; k < 22; k++)
        {
            var p = RandomFloorPoint(c, 14f, 1.8f); if (!p.HasValue) continue;
            float s = Rn(0.25f, 0.9f);
            rocks.Add(new CombineInstance { mesh = Rock(s), transform = Matrix4x4.TRS(p.Value + Vector3.down * s * 0.3f, Quaternion.Euler(Rn(-10, 10), Rn(0, 360), Rn(-10, 10)), new Vector3(1f, Rn(0.5f, 0.8f), Rn(0.8f, 1.2f))) });
        }
        var rg = new GameObject("Rocks"); rg.transform.SetParent(content, false);
        var rm = new Mesh { name = "Rocks", indexFormat = IndexFormat.UInt32 }; rm.CombineMeshes(rocks.ToArray(), true, true);
        rg.AddComponent<MeshFilter>().sharedMesh = Store(rm);
        rg.AddComponent<MeshRenderer>().sharedMaterial = Lit("M_UW_Rock", new Color(0.42f, 0.44f, 0.42f), 0.25f, new Color(0.01f, 0.02f, 0.02f));
        return $"fond : {tri.Count / 3} triangles, {rocks.Count} rochers";
    }

    static Vector3? RandomFloorPoint(Vector3 c, float rad, float keepOut)
    {
        for (int t = 0; t < 30; t++)
        {
            float x = c.x + Rn(-rad, rad), z = c.z + Rn(-rad, rad);
            float y = Floor(x, z);
            if (y > -1.2f) continue;
            // Le couloir entre l'œil du joueur et la plaque reste dégagé
            if (Mathf.Abs(x - plateC.x) < keepOut && z > postZ - 0.6f && z < viewC.z + 1.2f) continue;
            return new Vector3(x, y, z);
        }
        return null;
    }

    // =====================================================================
    // Surface vue d'en dessous, rayons de lumière
    // =====================================================================
    static string Surface(Transform content, List<Renderer> scroll, List<Vector2> speeds)
    {
        var s = new GameObject("SurfaceBelow"); s.transform.SetParent(content, false);
        s.transform.position = new Vector3(plateC.x, -0.02f, 2.5f);
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        const float H = 45f;
        v.Add(new Vector3(-H, 0, -H)); v.Add(new Vector3(H, 0, -H)); v.Add(new Vector3(H, 0, H)); v.Add(new Vector3(-H, 0, H));
        foreach (var p in v) uv.Add(new Vector2(p.x, p.z) / 6f);
        t.AddRange(new[] { 0, 1, 2, 0, 2, 3 });   // face tournée vers le bas
        var m = new Mesh { name = "SurfaceBelow" }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
        m.SetNormals(Enumerable.Repeat(Vector3.down, 4).ToList()); m.RecalculateBounds();
        s.AddComponent<MeshFilter>().sharedMesh = Store(m);
        var r = s.AddComponent<MeshRenderer>(); r.sharedMaterial = AlphaMaterial("M_UW_SurfaceBelow", SurfaceTexture(), new Color(0.62f, 0.9f, 1f, 0.7f));
        r.shadowCastingMode = ShadowCastingMode.Off;
        scroll.Add(r); speeds.Add(new Vector2(0.012f, 0.02f));
        return "surface";
    }

    static string Rays(Transform content, List<Transform> rays)
    {
        var sh = Shader.Find("KiriNoShima/GodRay");
        string mPath = Gen + "/M_UW_Ray.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(mPath);
        if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, mPath); }
        mat.shader = sh;
        mat.SetColor("_Color", new Color(0.7f, 0.95f, 1f)); mat.SetFloat("_Intensity", 0.1f); mat.SetFloat("_NearFade", 4f); mat.SetFloat("_Flicker", 0.5f);
        EditorUtility.SetDirty(mat);
        var g = new GameObject("LightRays").transform; g.SetParent(content, false);
        var sun = RenderSettings.sun;
        var down = sun != null ? sun.transform.forward : new Vector3(0.3f, -1f, 0.2f).normalized;
        var spots = new[] { new Vector2(-4.5f, 0.5f), new Vector2(4.5f, -1.5f), new Vector2(-1.2f, 9.5f), new Vector2(5.5f, 3f), new Vector2(-6f, -2.5f), new Vector2(1.5f, -4.5f), new Vector2(6.5f, 8f), new Vector2(-7.5f, 6f) };
        foreach (var sp in spots)
        {
            float x = plateC.x + sp.x, z = sp.y;
            float floor = Floor(x, z); if (floor > -1f) continue;
            // jamais près de l'œil du joueur (le shader des rayons blanchit tout l'écran de près)
            var top = new Vector3(x, -0.05f, z);
            bool near = false;
            for (float k = 0f; k <= 1f; k += 0.1f) { var q = top + down * (Mathf.Abs(floor) + 0.5f) * k; if (Vector3.Distance(q, viewC) < 4f) near = true; }
            if (near) continue;
            var go = new GameObject("Ray"); go.transform.SetParent(g, false);
            go.transform.position = new Vector3(x, -0.05f, z);
            go.transform.rotation = Quaternion.FromToRotation(Vector3.up, down) * Quaternion.Euler(0, Rn(0, 90), 0);
            go.AddComponent<MeshFilter>().sharedMesh = Store(RayMesh(Mathf.Abs(floor) + 0.5f, Rn(0.6f, 1.4f)));
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off;
            rays.Add(go.transform);
        }
        return $"{rays.Count} rayons";
    }

    static Mesh RayMesh(float L, float W)
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var nr = new List<Vector3>(); var t = new List<int>();
        foreach (var (ax, nn) in new[] { (Vector3.right, Vector3.forward), (Vector3.forward, Vector3.right) })
        {
            int o = v.Count;
            // part de la surface (y = 0) et descend (y < 0) en s'élargissant
            v.Add(-ax * W * 0.3f); v.Add(ax * W * 0.3f); v.Add(ax * W * 0.55f + Vector3.up * L); v.Add(-ax * W * 0.55f + Vector3.up * L);
            uv.Add(new Vector2(0, 1)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(0, 0));
            for (int k = 0; k < 4; k++) nr.Add(nn);
            t.AddRange(new[] { o, o + 2, o + 1, o, o + 3, o + 2 });
        }
        var m = new Mesh { name = $"UW_Ray_{L:F1}" };
        // le faisceau « monte » dans le sens -down : on retourne y pour qu'il descende depuis la surface
        for (int i = 0; i < v.Count; i++) v[i] = new Vector3(v[i].x, -v[i].y, v[i].z);
        m.SetVertices(v); m.SetUVs(0, uv); m.SetNormals(nr); m.SetTriangles(t, 0); m.RecalculateBounds();
        return m;
    }

    // =====================================================================
    // Coraux, anémones, étoiles de mer
    // =====================================================================
    static string Corals(Transform content, List<Transform> sway)
    {
        var mats = CoralMats();
        var byMat = new Dictionary<int, List<CombineInstance>>();
        void Add(int mi, Mesh m, Vector3 p, Quaternion q, float s)
        {
            if (!byMat.TryGetValue(mi, out var l)) byMat[mi] = l = new List<CombineInstance>();
            l.Add(new CombineInstance { mesh = m, transform = Matrix4x4.TRS(p, q, Vector3.one * s) });
        }
        var c = new Vector3(plateC.x, 0f, 3f);
        int n = 0;
        // Massifs : plusieurs coraux serrés autour d'un point
        for (int k = 0; k < 16; k++)
        {
            var center = RandomFloorPoint(c, 11f, 1.9f); if (!center.HasValue) continue;
            int count = rng.Next(3, 7);
            for (int j = 0; j < count; j++)
            {
                var off = new Vector3(Rn(-0.9f, 0.9f), 0f, Rn(-0.9f, 0.9f));
                var p = center.Value + off; p.y = Floor(p.x, p.z) - 0.05f;
                if (Mathf.Abs(p.x - plateC.x) < 1.9f && p.z > postZ - 0.6f && p.z < viewC.z + 1.2f) continue;
                var q = Quaternion.Euler(Rn(-8, 8), Rn(0, 360), Rn(-8, 8));
                int kind = rng.Next(6);
                switch (kind)
                {
                    case 0: Add(rng.Next(3), BranchCoral(Rn(0.35f, 0.7f), 3), p, q, 1f); break;                 // corne de cerf : rose, orange, violet
                    case 1: Add(3 + rng.Next(2), BrainCoral(Rn(0.18f, 0.38f)), p, q, 1f); break;               // cerveau : jaune, vert d'eau
                    case 2: Add(5, FanCoral(Rn(0.5f, 0.9f)), p, Quaternion.Euler(0, Rn(0, 360), 0), 1f); break;  // éventail : rouge
                    case 3: Add(1, Tubes(Rn(0.2f, 0.45f)), p, q, 1f); break;                                     // éponges : orange
                    case 4: Add(6, TableCoral(Rn(0.35f, 0.6f)), p, q, 1f); break;                                // table : lilas
                    default: Add(rng.Next(3), Polyps(Rn(0.12f, 0.2f)), p, q, 1f); break;
                }
                n++;
            }
        }
        // Au pied des pieux du ponton (de chaque côté de la plaque, sans la cacher)
        foreach (float x in new[] { postA, postB, postA + 2.6f, postB - 2.6f })
            for (int j = 0; j < 4; j++)
            {
                var p = new Vector3(x + Rn(-0.6f, 0.6f), 0f, postZ + Rn(-0.7f, 0.5f)); p.y = Floor(p.x, p.z) - 0.05f;
                if (Mathf.Abs(p.x - plateC.x) < 1.25f) continue;
                Add(rng.Next(7), rng.NextDouble() < 0.5 ? BranchCoral(Rn(0.3f, 0.55f), 3) : Tubes(Rn(0.2f, 0.4f)), p, Quaternion.Euler(0, Rn(0, 360), 0), 1f);
                n++;
            }
        // Sous la plaque : un tapis bas de coraux colorés
        for (int j = 0; j < 9; j++)
        {
            var p = new Vector3(plateC.x + Rn(-1.1f, 1.1f), 0f, postZ + Rn(-0.3f, 0.35f)); p.y = Floor(p.x, p.z) - 0.04f;
            Add(rng.Next(7), rng.NextDouble() < 0.5 ? BrainCoral(Rn(0.12f, 0.22f)) : Polyps(Rn(0.1f, 0.16f)), p, Quaternion.Euler(0, Rn(0, 360), 0), 1f);
            n++;
        }
        // Étoiles de mer et coquillages sur le sable
        for (int j = 0; j < 12; j++)
        {
            var p = RandomFloorPoint(c, 9f, 1.2f); if (!p.HasValue) continue;
            Add(j % 2 == 0 ? 1 : 5, Starfish(Rn(0.1f, 0.16f)), p.Value + Vector3.up * 0.03f, Quaternion.Euler(0, Rn(0, 360), 0), 1f);
        }
        var g = new GameObject("Corals").transform; g.SetParent(content, false);
        foreach (var kv in byMat)
        {
            var go = new GameObject("Corals_" + mats[kv.Key].name); go.transform.SetParent(g, false);
            var m = new Mesh { name = "Corals_" + kv.Key, indexFormat = IndexFormat.UInt32 }; m.CombineMeshes(kv.Value.ToArray(), true, true);
            go.AddComponent<MeshFilter>().sharedMesh = Store(m);
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mats[kv.Key]; r.shadowCastingMode = ShadowCastingMode.Off;
        }
        // Anémones (ondulent : objets séparés)
        var am = Lit("M_UW_Anemone", new Color(1f, 0.55f, 0.75f), 0.4f, new Color(0.18f, 0.05f, 0.1f));
        int an = 0;
        for (int j = 0; j < 10; j++)
        {
            var p = RandomFloorPoint(c, 9f, 1.9f); if (!p.HasValue) continue;
            var go = new GameObject("Anemone"); go.transform.SetParent(g, false);
            go.transform.SetPositionAndRotation(p.Value, Quaternion.Euler(0, Rn(0, 360), 0));
            go.transform.localScale = Vector3.one * Rn(0.8f, 1.3f);
            go.AddComponent<MeshFilter>().sharedMesh = Store(Anemone(0.16f));
            go.AddComponent<MeshRenderer>().sharedMaterial = am;
            sway.Add(go.transform); an++;
        }
        return $"{n} coraux, {an} anémones";
    }

    static string Kelp(Transform content, List<Transform> sway)
    {
        var mat = Lit("M_UW_Kelp", new Color(0.2f, 0.52f, 0.28f), 0.35f, new Color(0.01f, 0.05f, 0.02f));
        var mat2 = Lit("M_UW_Kelp2", new Color(0.36f, 0.5f, 0.2f), 0.35f, new Color(0.02f, 0.04f, 0.01f));
        var g = new GameObject("Kelp").transform; g.SetParent(content, false);
        var c = new Vector3(plateC.x, 0f, 3f);
        int n = 0;
        for (int k = 0; k < 9; k++)
        {
            var center = RandomFloorPoint(c, 12f, 2.4f); if (!center.HasValue) continue;
            for (int j = 0; j < rng.Next(3, 6); j++)
            {
                var p = center.Value + new Vector3(Rn(-0.5f, 0.5f), 0f, Rn(-0.5f, 0.5f)); p.y = Floor(p.x, p.z) - 0.05f;
                float h = Mathf.Min(Rn(1.2f, 2.6f), -p.y - 0.3f);
                if (h < 0.6f) continue;
                var go = new GameObject("Kelp"); go.transform.SetParent(g, false);
                go.transform.SetPositionAndRotation(p, Quaternion.Euler(0, Rn(0, 360), 0));
                go.AddComponent<MeshFilter>().sharedMesh = Store(KelpMesh(h, Rn(0.12f, 0.2f)));
                go.AddComponent<MeshRenderer>().sharedMaterial = rng.NextDouble() < 0.7 ? mat : mat2;
                sway.Add(go.transform); n++;
            }
        }
        return $"{n} algues";
    }

    // =====================================================================
    // Plantes colorées « Splash of Color » (photogrammétrie) : massifs au pied des pieux et sur le fond
    // =====================================================================
    static string Plants(Transform content, List<Transform> sway)
    {
        const string Dir = "Assets/Splash of Color - Unique Photogrammetry Plants/Prefabs/Medium Resolution Prefabs";
        if (!AssetDatabase.IsValidFolder(Dir)) return "plantes : pack absent";
        var mats = new[] { ImportPlantsAtlas(1), ImportPlantsAtlas(2) };
        var bySpecies = AssetDatabase.GetSubFolders(Dir).Select(d => AssetDatabase.FindAssets("t:Prefab", new[] { d }).Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => !p.Contains("Leaf ")).Select(p => AssetDatabase.LoadAssetAtPath<GameObject>(p)).ToArray()).Where(a => a.Length > 0).ToArray();
        var g = new GameObject("Plants").transform; g.SetParent(content, false);
        var c = new Vector3(plateC.x, 0f, 3f);
        int n = 0;
        GameObject Place(GameObject pf, Vector3 p, float size)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(pf);
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterials = r.sharedMaterials.Select(m => m == null ? null : m.name.Contains("Atlas 2") ? mats[1] : mats[0]).ToArray();
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            var b = new Bounds(inst.transform.position, Vector3.zero); foreach (var r in inst.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            float k = size / Mathf.Max(0.05f, Mathf.Max(b.size.x, b.size.y, b.size.z));
            inst.transform.SetParent(g, false);
            inst.transform.localScale *= k;
            inst.transform.SetPositionAndRotation(p, Quaternion.Euler(Rn(-6f, 6f), Rn(0, 360), Rn(-6f, 6f)));
            sway.Add(inst.transform); n++;
            return inst;
        }
        // Massifs : une espèce par massif, 3 à 6 pieds
        for (int k = 0; k < 24; k++)
        {
            var center = RandomFloorPoint(c, 11f, 2.2f); if (!center.HasValue) continue;
            var sp = bySpecies[rng.Next(bySpecies.Length)];
            for (int j = rng.Next(3, 7); j > 0; j--)
            {
                var p = center.Value + new Vector3(Rn(-0.7f, 0.7f), 0f, Rn(-0.7f, 0.7f)); p.y = Floor(p.x, p.z) - 0.03f;
                if (Mathf.Abs(p.x - plateC.x) < 1.9f && p.z > postZ - 0.6f && p.z < viewC.z + 1.2f) continue;
                Place(sp[rng.Next(sp.Length)], p, Rn(0.8f, 1.6f));
            }
        }
        // Quelques pieds au premier plan, de part et d'autre de la plaque (champ de vision du joueur)
        foreach (var side in new[] { -1f, 1f })
            for (int j = 0; j < 7; j++)
            {
                var p = new Vector3(plateC.x + side * Rn(1.9f, 4.2f), 0f, postZ + Rn(-0.6f, 2.4f)); p.y = Floor(p.x, p.z) - 0.03f;
                var sp = bySpecies[rng.Next(bySpecies.Length)];
                Place(sp[rng.Next(sp.Length)], p, Rn(0.7f, 1.3f));
            }
        return $"{n} plantes ({bySpecies.Length} espèces)";
    }

    /// <summary>Matériau URP de l'atlas du pack de plantes (même réglage que AgentScripts/ImportPlants.cs).</summary>
    static Material ImportPlantsAtlas(int atlas)
    {
        string path = $"Assets/_Project/Art/Plants/M_Plant_Atlas{atlas}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) throw new Exception("Lancer d'abord ImportPlants.All (matériaux URP des plantes)");
        return m;
    }

    // =====================================================================
    // Poissons (couleurs chaudes)
    // =====================================================================
    /// <summary>Recalcule les normales et répare les nulles (faces recto-verso qui partagent leurs sommets) :
    /// une normale nulle donne NaN dans l'éclairage, que le bloom étale en grosses taches blanches.</summary>
    static void FixNormals(Mesh m)
    {
        m.RecalculateNormals();
        var n = m.normals; var v = m.vertices; var t = m.triangles; bool changed = false;
        for (int i = 0; i < n.Length; i++)
        {
            if (n[i].sqrMagnitude > 0.25f && !float.IsNaN(n[i].x)) continue;
            Vector3 f = Vector3.zero;
            for (int k = 0; k < t.Length && f == Vector3.zero; k += 3)
                if (t[k] == i || t[k + 1] == i || t[k + 2] == i)
                    f = Vector3.Cross(v[t[k + 1]] - v[t[k]], v[t[k + 2]] - v[t[k]]);
            n[i] = f.sqrMagnitude > 1e-12f ? f.normalized : Vector3.up;
            changed = true;
        }
        if (changed) m.normals = n;
    }

    static string Fish(Transform content)
    {
        var mat = FishMaterial();
        var g = new GameObject("Fish").transform; g.SetParent(content, false);
        // Modèles « Fish Alive » (poisson-clown, guppy) animés ; deux bancs gardent les poissons construits par code (corail, rouge)
        const string Clown = "Assets/DenysAlmaral/FishAlive/Prefabs/FishMarine/marine_clownfish.prefab";
        const string Guppy = "Assets/DenysAlmaral/FishAlive/Prefabs/FishFreshwater/freshWater_guppy.prefab";
        var schools = new (string name, Vector3 c, Vector3 radii, int n, float s, int pattern, float speed, string model)[]
        {
            ("Clown", new Vector3(plateC.x + 3.2f, -1.6f, postZ + 1.4f), new Vector3(1.1f, 0.35f, 0.9f), 9, 0.22f, 0, 0.45f, Clown),   // à gauche de la plaque
            ("Guppy", new Vector3(plateC.x - 3.3f, -2.0f, postZ + 1.6f), new Vector3(1.2f, 0.4f, 1.0f), 12, 0.2f, 1, 0.5f, Guppy),    // à droite
            ("Coral", new Vector3(plateC.x, -2.1f, postZ - 2.2f), new Vector3(3.2f, 0.4f, 1.1f), 10, 0.3f, 2, 0.3f, null),           // derrière le ponton
            ("Red", new Vector3(plateC.x - 1f, -0.9f, postZ + 6.5f), new Vector3(4f, 0.5f, 2.2f), 5, 0.5f, 3, 0.22f, null),           // derrière le joueur
            ("Clown2", new Vector3(plateC.x + 1.5f, -0.8f, postZ - 4.5f), new Vector3(2.5f, 0.3f, 1.3f), 8, 0.24f, 0, 0.38f, Clown),
            ("Guppy2", new Vector3(plateC.x - 1.8f, -2.5f, postZ + 4.6f), new Vector3(1.6f, 0.3f, 1.0f), 9, 0.18f, 1, -0.42f, Guppy), // en bas, vers le joueur
        };
        var body = Store(FishBody()); var tail = Store(FishTail());
        int total = 0;
        foreach (var s in schools)
        {
            var sg = new GameObject("School_" + s.name); sg.transform.SetParent(g, false);
            sg.transform.position = s.c;
            var fs = sg.AddComponent<FishSchool>();
            Set(fs, "radii", s.radii); Set(fs, "speed", s.speed);
            for (int i = 0; i < s.n; i++)
            {
                var f = new GameObject("Fish_" + i); f.transform.SetParent(sg.transform, false);
                if (s.model != null)
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(s.model));
                    PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    foreach (var mb in inst.GetComponents<MonoBehaviour>()) Object.DestroyImmediate(mb);   // FishMotion : la nage est pilotée par FishSchool
                    inst.transform.SetParent(f.transform, false);
                    var smr = inst.GetComponentInChildren<SkinnedMeshRenderer>();
                    float len = Mathf.Max(smr.bounds.size.z, 0.01f);
                    f.transform.localScale = Vector3.one * (s.s / len) * Rn(0.85f, 1.15f);
                    foreach (var r in inst.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
                    smr.updateWhenOffscreen = false;
                    total++;
                    continue;
                }
                f.transform.localScale = Vector3.one * s.s * Rn(0.85f, 1.15f);
                var tg = new GameObject("Tail"); tg.transform.SetParent(f.transform, false);
                tg.transform.localPosition = new Vector3(0, 0, -0.5f);
                tg.AddComponent<MeshFilter>().sharedMesh = tail;
                var tr = tg.AddComponent<MeshRenderer>(); tr.sharedMaterial = mat; tr.shadowCastingMode = ShadowCastingMode.Off;
                SetPattern(tg, s.pattern);
                f.AddComponent<MeshFilter>().sharedMesh = body;
                var br = f.AddComponent<MeshRenderer>(); br.sharedMaterial = mat; br.shadowCastingMode = ShadowCastingMode.Off;
                SetPattern(f, s.pattern);
                total++;
            }
        }
        return $"{total} poissons";
    }

    /// <summary>Motif du poisson : la planche de motifs a 4 rangées (orange rayé blanc, jaune, corail, rouge).</summary>
    static void SetPattern(GameObject go, int row)
    {
        var mf = go.GetComponent<MeshFilter>();
        // Un maillage par motif (UV décalés), mis en cache
        string key = mf.sharedMesh.name + "_p" + row;
        if (!patternMeshes.TryGetValue(key, out var m))
        {
            m = Object.Instantiate(mf.sharedMesh); m.name = key;
            var uv = m.uv; for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(uv[i].x, (row + Mathf.Clamp(uv[i].y, 0.02f, 0.98f)) / 4f); m.uv = uv;
            Store(m); patternMeshes[key] = m;
        }
        mf.sharedMesh = m;
    }
    static readonly Dictionary<string, Mesh> patternMeshes = new Dictionary<string, Mesh>();

    // =====================================================================
    // Bulles, amarre
    // =====================================================================
    static string Bubbles(Transform content)
    {
        var g = new GameObject("Bubbles").transform; g.SetParent(content, false);
        var spots = new[] { new Vector3(plateC.x + 2.2f, 0, postZ + 2.5f), new Vector3(plateC.x - 4f, 0, postZ + 4f), new Vector3(plateC.x + 1.4f, 0, postZ - 1.2f), new Vector3(plateC.x - 1.8f, 0, postZ - 0.4f), new Vector3(plateC.x + 5f, 0, postZ + 6f) };
        foreach (var sp in spots)
        {
            var ps = BubbleSystem(g, "Bubbles", true);
            ps.transform.position = new Vector3(sp.x, Floor(sp.x, sp.z) + 0.1f, sp.z);
        }
        return $"{spots.Length} filets de bulles";
    }

    /// <summary>Bulles maison (anneau clair et reflet) : filet continu qui monte, ou gerbe émise à la demande.</summary>
    static ParticleSystem BubbleSystem(Transform parent, string name, bool stream)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = stream; main.playOnAwake = stream; main.duration = 4f;
        main.startLifetime = stream ? new ParticleSystem.MinMaxCurve(3.5f, 5f) : new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
        main.startSpeed = stream ? new ParticleSystem.MinMaxCurve(0.25f, 0.5f) : new ParticleSystem.MinMaxCurve(0.4f, 1.4f);
        main.startSize = stream ? new ParticleSystem.MinMaxCurve(0.025f, 0.07f) : new ParticleSystem.MinMaxCurve(0.03f, 0.12f);
        main.gravityModifier = stream ? -0.04f : -0.12f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = stream ? 60 : 200;
        main.startColor = new Color(0.85f, 0.97f, 1f, 0.9f);
        var em = ps.emission; em.rateOverTime = stream ? 7f : 0f;
        var sh = ps.shape; sh.shapeType = stream ? ParticleSystemShapeType.Cone : ParticleSystemShapeType.Sphere; sh.angle = 6f; sh.radius = stream ? 0.06f : 0.45f;
        go.transform.rotation = stream ? Quaternion.Euler(-90f, 0f, 0f) : Quaternion.identity;
        var noise = ps.noise; noise.enabled = true; noise.strength = 0.25f; noise.frequency = 0.6f;
        var col = ps.colorOverLifetime; col.enabled = true;
        var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
        col.color = gr;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = AlphaMaterial("M_UW_Bubble", BubbleTexture(), Color.white);
        r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        return ps;
    }

    static string Rope(Transform content)
    {
        var x = postA + 0.75f;
        var pts = new List<Vector3>();
        for (int i = 0; i <= 12; i++)
        {
            float k = i / 12f;
            pts.Add(new Vector3(x + Mathf.Sin(k * 3f) * 0.08f, Mathf.Lerp(0.45f, -2.4f, k), postZ + 0.18f + Mathf.Sin(k * Mathf.PI) * 0.12f));
        }
        var go = new GameObject("MooringRope"); go.transform.SetParent(content, false);
        go.AddComponent<MeshFilter>().sharedMesh = Store(Tube(pts, 0.03f, 6));
        go.AddComponent<MeshRenderer>().sharedMaterial = Lit("M_UW_Rope", new Color(0.55f, 0.45f, 0.3f), 0.15f, new Color(0.02f, 0.015f, 0.01f));
        var col = go.AddComponent<CapsuleCollider>();
        col.center = new Vector3(x, -1.2f, postZ + 0.2f); col.radius = 0.22f; col.height = 3.2f;
        go.AddComponent<SurfaceRope>();
        // Petit flotteur et algues accrochées
        return "amarre";
    }

    // =====================================================================
    // Maillages
    // =====================================================================
    static Mesh Store(Mesh m) { AssetDatabase.AddObjectToAsset(m, bank); return m; }

    /// <summary>Alvéole : prisme hexagonal (sommets à 0°, 60°…), dessus biseauté vers -z (côté joueur).</summary>
    static Mesh HexPrism(string name, float r, float depth, float bevel)
    {
        var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>();
        Vector3 P(int k, float rad, float z) { float a = k * Mathf.PI / 3f; return new Vector3(Mathf.Cos(a) * rad, Mathf.Sin(a) * rad, z); }
        // dessus
        int o = v.Count; v.Add(new Vector3(0, 0, -depth)); uv.Add(new Vector2(0.5f, 0.5f));
        for (int k = 0; k < 6; k++) { v.Add(P(k, r - bevel, -depth)); uv.Add(Vector2.zero); }
        for (int k = 0; k < 6; k++) t.AddRange(new[] { o, o + 1 + (k + 1) % 6, o + 1 + k });
        // biseau et flancs (sommets dupliqués : arêtes nettes)
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { int s = v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(d); for (int i = 0; i < 4; i++) uv.Add(Vector2.zero); t.AddRange(new[] { s, s + 2, s + 1, s, s + 3, s + 2 }); }
        for (int k = 0; k < 6; k++)
        {
            int k2 = (k + 1) % 6;
            Quad(P(k, r - bevel, -depth), P(k2, r - bevel, -depth), P(k2, r, -depth + bevel), P(k, r, -depth + bevel));
            Quad(P(k, r, -depth + bevel), P(k2, r, -depth + bevel), P(k2, r, 0.02f), P(k, r, 0.02f));
        }
        var m = new Mesh { name = name }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); FixNormals(m); m.RecalculateBounds();
        return m;
    }

    static Mesh HexRing(string name, float r0, float r1)
    {
        var v = new List<Vector3>(); var t = new List<int>();
        for (int k = 0; k < 6; k++)
        {
            float a = k * Mathf.PI / 3f;
            v.Add(new Vector3(Mathf.Cos(a) * r0, Mathf.Sin(a) * r0, 0)); v.Add(new Vector3(Mathf.Cos(a) * r1, Mathf.Sin(a) * r1, 0));
        }
        for (int k = 0; k < 6; k++)
        {
            int a = k * 2, b = ((k + 1) % 6) * 2;
            t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
        }
        var m = new Mesh { name = name }; m.SetVertices(v); m.SetUVs(0, v.Select(p => new Vector2(0.5f, 0.5f)).ToList()); m.SetTriangles(t, 0); FixNormals(m);
        return m;
    }

    /// <summary>Plaque de corail : galette organique (contour bosselé), face avant bombée et grumeleuse, vers -z.</summary>
    static Mesh PlateMesh(float halfW, float halfH, float thick)
    {
        const int S = 72, Rr = 10;
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        float Edge(float a) { float n = Mathf.PerlinNoise(Mathf.Cos(a) * 1.7f + 5f, Mathf.Sin(a) * 1.7f + 5f); float c = Mathf.Cos(a), s = Mathf.Sin(a);
            float se = Mathf.Pow(Mathf.Pow(Mathf.Abs(c), 3f) + Mathf.Pow(Mathf.Abs(s), 3f), -1f / 3f); return se * (0.9f + 0.12f * n); }
        // face avant (anneaux du centre vers le bord)
        v.Add(new Vector3(0, 0, -thick * 0.5f - 0.04f)); uv.Add(new Vector2(0.5f, 0.5f));
        for (int j = 1; j <= Rr; j++)
            for (int i = 0; i < S; i++)
            {
                float a = i / (float)S * Mathf.PI * 2f, k = j / (float)Rr, e = Edge(a);
                float x = Mathf.Cos(a) * e * halfW * k, y = Mathf.Sin(a) * e * halfH * k;
                float bump = (Mathf.PerlinNoise(x * 3f + 11f, y * 3f + 7f) - 0.5f) * 0.05f;
                float z = -thick * 0.5f - 0.04f * (1f - k * k) - bump * (k > 0.85f ? 1.6f : 0.6f) + (k > 0.92f ? (k - 0.92f) * 1.2f : 0f);
                v.Add(new Vector3(x, y, z)); uv.Add(new Vector2(x / (halfW * 2f) + 0.5f, y / (halfH * 2f) + 0.5f));
            }
        for (int i = 0; i < S; i++) t.AddRange(new[] { 0, 1 + i, 1 + (i + 1) % S });
        for (int j = 1; j < Rr; j++)
            for (int i = 0; i < S; i++)
            {
                int a = 1 + (j - 1) * S + i, b = 1 + (j - 1) * S + (i + 1) % S, c = a + S, d = b + S;
                t.AddRange(new[] { a, c, b, b, c, d });
            }
        // flanc et dos
        int rim = 1 + (Rr - 1) * S, back = v.Count;
        for (int i = 0; i < S; i++) { var p = v[rim + i]; v.Add(new Vector3(p.x * 0.98f, p.y * 0.98f, thick * 0.5f)); uv.Add(uv[rim + i]); }
        for (int i = 0; i < S; i++)
        {
            int a = rim + i, b = rim + (i + 1) % S, c = back + i, d = back + (i + 1) % S;
            t.AddRange(new[] { a, b, c, b, d, c });
        }
        int bc = v.Count; v.Add(new Vector3(0, 0, thick * 0.5f)); uv.Add(new Vector2(0.5f, 0.5f));
        for (int i = 0; i < S; i++) t.AddRange(new[] { bc, back + (i + 1) % S, back + i });
        var m = new Mesh { name = "CoralPlate" }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); FixNormals(m); m.RecalculateTangents(); m.RecalculateBounds();
        return m;
    }

    class MB
    {
        public List<Vector3> v = new List<Vector3>(); public List<int> t = new List<int>(); public List<Vector2> uv = new List<Vector2>();
        public void Tube(Vector3 a, Vector3 b, float r0, float r1, int sides, bool capEnd = true)
        {
            var dir = (b - a).normalized;
            var side = Vector3.Cross(dir, Mathf.Abs(dir.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            var up = Vector3.Cross(side, dir);
            int o = v.Count;
            for (int k = 0; k <= sides; k++)
            {
                float ang = k / (float)sides * Mathf.PI * 2f;
                var n = side * Mathf.Cos(ang) + up * Mathf.Sin(ang);
                v.Add(a + n * r0); v.Add(b + n * r1); uv.Add(new Vector2(k / (float)sides, 0)); uv.Add(new Vector2(k / (float)sides, 1));
            }
            for (int k = 0; k < sides; k++) { int i = o + k * 2; t.AddRange(new[] { i, i + 1, i + 2, i + 2, i + 1, i + 3 }); }
            if (capEnd) { int c = v.Count; v.Add(b + dir * r1 * 0.6f); uv.Add(new Vector2(0.5f, 1)); for (int k = 0; k < sides; k++) t.AddRange(new[] { o + k * 2 + 1, c, o + (k + 1) * 2 + 1 }); }
        }
        public Mesh Done(string name) { var m = new Mesh { name = name }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); FixNormals(m); m.RecalculateBounds(); return m; }
    }

    /// <summary>Corail branchu (corne de cerf) : branches qui se divisent en montant.</summary>
    static Mesh BranchCoral(float h, int depth)
    {
        var mb = new MB();
        void Grow(Vector3 from, Vector3 dir, float len, float r, int d)
        {
            var to = from + dir * len;
            mb.Tube(from, to, r, r * 0.72f, 5, d == 0);
            if (d == 0) return;
            int kids = rng.Next(2, 4);
            for (int k = 0; k < kids; k++)
            {
                var nd = (dir + new Vector3(Rn(-0.8f, 0.8f), Rn(0.1f, 0.5f), Rn(-0.8f, 0.8f))).normalized;
                Grow(to, nd, len * Rn(0.6f, 0.85f), r * 0.72f, d - 1);
            }
        }
        int trunks = rng.Next(2, 4);
        for (int k = 0; k < trunks; k++) Grow(new Vector3(Rn(-0.05f, 0.05f), 0, Rn(-0.05f, 0.05f)) * h * 3f, (Vector3.up + new Vector3(Rn(-0.4f, 0.4f), 0, Rn(-0.4f, 0.4f))).normalized, h * 0.42f, h * 0.075f, depth - 1);
        return mb.Done("BranchCoral");
    }

    /// <summary>Corail cerveau : demi-sphère sillonnée.</summary>
    static Mesh BrainCoral(float r)
    {
        const int U = 18, V = 9;
        var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>();
        float ph = Rn(0, 10);
        for (int j = 0; j <= V; j++)
            for (int i = 0; i <= U; i++)
            {
                float th = i / (float)U * Mathf.PI * 2f, fi = j / (float)V * Mathf.PI * 0.5f;
                float g = 1f + 0.07f * Mathf.Sin(th * 7f + fi * 9f + ph) * Mathf.Sin(fi * 6f + th * 2f);
                v.Add(new Vector3(Mathf.Cos(th) * Mathf.Cos(fi), Mathf.Sin(fi) * 0.75f, Mathf.Sin(th) * Mathf.Cos(fi)) * r * g + Vector3.down * r * 0.08f);
                uv.Add(new Vector2(i / (float)U, j / (float)V));
            }
        for (int j = 0; j < V; j++)
            for (int i = 0; i < U; i++) { int a = j * (U + 1) + i, b = a + U + 1; t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 }); }
        var m = new Mesh { name = "BrainCoral" }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); FixNormals(m); return m;
    }

    /// <summary>Gorgone (éventail) : lame plate ajourée au contour irrégulier, sur un pied.</summary>
    static Mesh FanCoral(float h)
    {
        var mb = new MB();
        // nervures en éventail (fines branches dans un plan)
        var root = Vector3.zero;
        for (int k = 0; k < 9; k++)
        {
            float a = Mathf.Lerp(-1.1f, 1.1f, k / 8f);
            var p = root; var dir = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f);
            float len = h * Rn(0.8f, 1.05f) / 4f;
            for (int s = 0; s < 4; s++)
            {
                var nd = (dir + new Vector3(Rn(-0.15f, 0.15f), 0, Rn(-0.05f, 0.05f))).normalized;
                mb.Tube(p, p + nd * len, h * 0.022f * (1f - s * 0.2f), h * 0.018f * (1f - s * 0.2f), 4, s == 3);
                p += nd * len;
            }
        }
        for (int s = 1; s <= 3; s++)   // arcs transversaux
        {
            float rr = h * s / 4f;
            for (int k = 0; k < 8; k++)
            {
                float a0 = Mathf.Lerp(-1.1f, 1.1f, k / 8f), a1 = Mathf.Lerp(-1.1f, 1.1f, (k + 1) / 8f);
                mb.Tube(new Vector3(Mathf.Sin(a0), Mathf.Cos(a0), 0) * rr, new Vector3(Mathf.Sin(a1), Mathf.Cos(a1), 0) * rr, h * 0.012f, h * 0.012f, 3, false);
            }
        }
        return mb.Done("FanCoral");
    }

    static Mesh Tubes(float h)
    {
        var mb = new MB();
        int n = rng.Next(3, 6);
        for (int k = 0; k < n; k++)
        {
            var b = new Vector3(Rn(-1f, 1f), 0, Rn(-1f, 1f)) * h * 0.25f;
            var top = b + new Vector3(Rn(-0.1f, 0.1f), Rn(0.6f, 1f), Rn(-0.1f, 0.1f)) * h;
            float r = h * Rn(0.12f, 0.18f);
            mb.Tube(b, top, r * 0.8f, r, 8, false);
            mb.Tube(top, top + (top - b).normalized * 0.01f, r, r * 0.75f, 8, false);   // lèvre
        }
        return mb.Done("Tubes");
    }

    static Mesh TableCoral(float r)
    {
        var mb = new MB();
        mb.Tube(Vector3.zero, Vector3.up * r * 0.6f, r * 0.12f, r * 0.15f, 6, false);
        const int S = 16;
        int c = mb.v.Count; mb.v.Add(Vector3.up * r * 0.72f); mb.uv.Add(new Vector2(0.5f, 0.5f));
        for (int i = 0; i < S; i++)
        {
            float a = i / (float)S * Mathf.PI * 2f, rr = r * (0.85f + 0.2f * Mathf.PerlinNoise(i * 0.7f, r * 10f));
            mb.v.Add(new Vector3(Mathf.Cos(a) * rr, r * 0.6f + Rn(-0.02f, 0.04f), Mathf.Sin(a) * rr)); mb.uv.Add(Vector2.zero);
        }
        for (int i = 0; i < S; i++) { mb.t.AddRange(new[] { c, c + 1 + (i + 1) % S, c + 1 + i }); mb.t.AddRange(new[] { c, c + 1 + i, c + 1 + (i + 1) % S }); }
        return mb.Done("TableCoral");
    }

    static Mesh Polyps(float h)
    {
        var mb = new MB();
        int n = rng.Next(5, 10);
        for (int k = 0; k < n; k++)
        {
            var b = new Vector3(Rn(-1f, 1f), 0, Rn(-1f, 1f)) * h * 0.6f;
            mb.Tube(b, b + new Vector3(Rn(-0.2f, 0.2f), Rn(0.6f, 1f), Rn(-0.2f, 0.2f)) * h, h * 0.12f, h * 0.2f, 6, true);
        }
        return mb.Done("Polyps");
    }

    static Mesh Anemone(float r)
    {
        var mb = new MB();
        mb.Tube(Vector3.zero, Vector3.up * r * 0.5f, r * 0.45f, r * 0.55f, 8, true);
        for (int k = 0; k < 22; k++)
        {
            float a = k / 22f * Mathf.PI * 2f, rr = r * Rn(0.15f, 0.5f);
            var b = new Vector3(Mathf.Cos(a) * rr, r * 0.5f, Mathf.Sin(a) * rr);
            var d = (new Vector3(Mathf.Cos(a), 2.2f, Mathf.Sin(a))).normalized;
            mb.Tube(b, b + d * r * Rn(0.7f, 1.1f), r * 0.06f, r * 0.025f, 4, true);
        }
        return mb.Done("Anemone");
    }

    static Mesh Starfish(float r)
    {
        var v = new List<Vector3> { Vector3.up * r * 0.25f }; var t = new List<int>();
        for (int i = 0; i < 10; i++)
        {
            float a = i / 10f * Mathf.PI * 2f, rr = i % 2 == 0 ? r : r * 0.4f;
            v.Add(new Vector3(Mathf.Cos(a) * rr, 0.01f, Mathf.Sin(a) * rr));
        }
        for (int i = 0; i < 10; i++) t.AddRange(new[] { 0, 1 + (i + 1) % 10, 1 + i });
        var m = new Mesh { name = "Starfish" }; m.SetVertices(v); m.SetUVs(0, v.Select(p => Vector2.zero).ToList()); m.SetTriangles(t, 0); FixNormals(m); return m;
    }

    static Mesh Barnacle(float r)
    {
        var mb = new MB();
        mb.Tube(Vector3.zero, Vector3.up * r * 0.8f, r, r * 0.45f, 6, false);
        return mb.Done("Barnacle");
    }

    static Mesh Rock(float r)
    {
        const int U = 10, V = 7;
        var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>();
        float s = Rn(0, 50);
        for (int j = 0; j <= V; j++)
            for (int i = 0; i <= U; i++)
            {
                float th = i / (float)U * Mathf.PI * 2f, fi = Mathf.Lerp(-Mathf.PI / 2f, Mathf.PI / 2f, j / (float)V);
                var d = new Vector3(Mathf.Cos(th) * Mathf.Cos(fi), Mathf.Sin(fi), Mathf.Sin(th) * Mathf.Cos(fi));
                float g = 0.8f + 0.35f * Mathf.PerlinNoise(d.x * 1.7f + s, d.z * 1.7f + d.y * 1.3f + s);
                v.Add(d * r * g); uv.Add(new Vector2(i / (float)U, j / (float)V));
            }
        for (int j = 0; j < V; j++)
            for (int i = 0; i < U; i++) { int a = j * (U + 1) + i, b = a + U + 1; t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 }); }
        var m = new Mesh { name = "Rock" }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); FixNormals(m); return m;
    }

    /// <summary>Algue : ruban vertical ondulé, double face, qui s'affine.</summary>
    static Mesh KelpMesh(float h, float w)
    {
        const int Seg = 12;
        var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>();
        float ph = Rn(0, 6);
        for (int i = 0; i <= Seg; i++)
        {
            float k = i / (float)Seg, y = k * h;
            var c = new Vector3(Mathf.Sin(k * 4f + ph) * 0.12f * k, y, Mathf.Cos(k * 3f + ph) * 0.06f * k);
            float ww = w * (1f - k * 0.7f) * (0.8f + 0.3f * Mathf.Sin(k * 9f + ph));
            v.Add(c + Vector3.left * ww); v.Add(c + Vector3.right * ww);
            uv.Add(new Vector2(0, k)); uv.Add(new Vector2(1, k));
        }
        for (int i = 0; i < Seg; i++) { int a = i * 2; t.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 }); t.AddRange(new[] { a, a + 1, a + 2, a + 1, a + 3, a + 2 }); }
        var m = new Mesh { name = "Kelp" }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); FixNormals(m); return m;
    }

    /// <summary>Corps du poisson (le long de +z, longueur 1), aplati sur les côtés ; UV v = position le long du corps.</summary>
    static Mesh FishBody()
    {
        const int Sides = 10, Seg = 10;
        var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>();
        for (int j = 0; j <= Seg; j++)
        {
            float k = j / (float)Seg, z = Mathf.Lerp(-0.5f, 0.5f, k);
            float r = 0.2f * Mathf.Sin(Mathf.PI * Mathf.Pow(k, 0.8f)) + 0.012f;
            for (int i = 0; i <= Sides; i++)
            {
                float a = i / (float)Sides * Mathf.PI * 2f;
                v.Add(new Vector3(Mathf.Cos(a) * r * 0.42f, Mathf.Sin(a) * r * 1.05f + (Mathf.Sin(a) > 0 ? r * 0.15f : 0f), z));
                uv.Add(new Vector2(i / (float)Sides, 1f - k));
            }
        }
        for (int j = 0; j < Seg; j++)
            for (int i = 0; i < Sides; i++) { int a = j * (Sides + 1) + i, b = a + Sides + 1; t.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b }); }
        // nageoire dorsale
        int o = v.Count;
        v.Add(new Vector3(0, 0.2f, -0.15f)); v.Add(new Vector3(0, 0.2f, 0.18f)); v.Add(new Vector3(0, 0.34f, -0.2f));
        uv.Add(new Vector2(0.5f, 0.6f)); uv.Add(new Vector2(0.5f, 0.3f)); uv.Add(new Vector2(0.5f, 0.65f));
        t.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 1 });
        var m = new Mesh { name = "FishBody" }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); FixNormals(m); return m;
    }

    static Mesh FishTail()
    {
        var v = new List<Vector3> { new Vector3(0, 0, 0.05f), new Vector3(0, 0.22f, -0.28f), new Vector3(0, -0.22f, -0.28f), new Vector3(0, 0, -0.18f) };
        var uv = new List<Vector2> { new Vector2(0.5f, 0.95f), new Vector2(0.5f, 0.98f), new Vector2(0.5f, 0.98f), new Vector2(0.5f, 0.97f) };
        var t = new List<int> { 0, 1, 3, 0, 3, 2, 0, 3, 1, 0, 2, 3 };
        var m = new Mesh { name = "FishTail" }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); FixNormals(m); return m;
    }

    static Mesh Tube(List<Vector3> pts, float r, int sides)
    {
        var mb = new MB();
        for (int i = 0; i < pts.Count - 1; i++) mb.Tube(pts[i], pts[i + 1], r, r, sides, i == pts.Count - 2);
        return mb.Done("Rope");
    }

    // =====================================================================
    // Matériaux et textures
    // =====================================================================
    static Material Lit(string name, Color c, float smooth, Color emission)
    {
        string path = Gen + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Cull", 0f);
        m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emission);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;   // avec None, la revalidation URP retire _EMISSION (NOTES v1.2.1)
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material[] coralMats;
    static Material[] CoralMats()
    {
        if (coralMats != null && coralMats.All(x => x != null)) return coralMats;
        // rose, orange, violet, jaune, vert d'eau, rouge, lilas
        var cols = new[] { new Color(1f, 0.45f, 0.62f), new Color(1f, 0.55f, 0.2f), new Color(0.62f, 0.35f, 0.9f), new Color(1f, 0.85f, 0.3f),
                           new Color(0.35f, 0.85f, 0.7f), new Color(0.92f, 0.22f, 0.25f), new Color(0.78f, 0.62f, 1f) };
        coralMats = new Material[cols.Length];
        for (int i = 0; i < cols.Length; i++) coralMats[i] = Lit("M_UW_Coral" + i, cols[i], 0.35f, cols[i] * 0.12f);
        return coralMats;
    }

    static Material TmpPlain(TMPro.TMP_FontAsset font, string name)
    {
        string path = Gen + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(font.material); AssetDatabase.CreateAsset(m, path); }
        else { m.shader = font.material.shader; m.CopyPropertiesFromMaterial(font.material); }
        m.SetFloat("_FaceDilate", 0.15f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material AdditiveMaterial(string name, Texture2D tex, Color color) => ParticleMat(name, tex, color, true);
    static Material AlphaMaterial(string name, Texture2D tex, Color color) => ParticleMat(name, tex, color, false);

    static Material ParticleMat(string name, Texture2D tex, Color color, bool additive)
    {
        string path = Gen + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(m, path); }
        if (tex != null) m.SetTexture("_BaseMap", tex);
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", additive ? 2f : 0f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f); m.SetFloat("_Cull", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetColor("_BaseColor", color);
        m.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material FunnelMaterial()
    {
        string path = Gen + "/M_UW_Funnel.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_Cull", 0f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = (int)RenderQueue.Transparent;
        m.SetColor("_BaseColor", new Color(0.62f, 0.88f, 1f, 0.55f));
        m.SetFloat("_Smoothness", 0.95f);
        m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(0.2f, 0.42f, 0.55f));
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(m);
        return m;
    }

    static Texture2D SaveTex(string file, Color32[] px, int N, bool alpha, bool normal = false, int max = 512)
    {
        string p = Gen + "/" + file;
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false, normal);
        tex.SetPixels32(px); tex.Apply();
        File.WriteAllBytes(p, tex.EncodeToPNG()); Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(p);
        var ti = (TextureImporter)AssetImporter.GetAtPath(p);
        ti.wrapMode = TextureWrapMode.Repeat; ti.maxTextureSize = max; ti.alphaIsTransparency = alpha;
        if (normal) ti.textureType = TextureImporterType.NormalMap;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
    }

    /// <summary>Cellules de Voronoï tuilables : distance au bord des cellules (lignes claires des caustiques).</summary>
    static float Voronoi(float x, float y, int cells, int seed)
    {
        float fx = x * cells, fy = y * cells;
        int ix = Mathf.FloorToInt(fx), iy = Mathf.FloorToInt(fy);
        float d1 = 9f, d2 = 9f;
        for (int j = -1; j <= 1; j++)
            for (int i = -1; i <= 1; i++)
            {
                int cx = ix + i, cy = iy + j;
                int wx = ((cx % cells) + cells) % cells, wy = ((cy % cells) + cells) % cells;
                var h = new System.Random(wx * 7919 + wy * 104729 + seed);
                float px = cx + (float)h.NextDouble(), py = cy + (float)h.NextDouble();
                float d = (px - fx) * (px - fx) + (py - fy) * (py - fy);
                if (d < d1) { d2 = d1; d1 = d; } else if (d < d2) d2 = d;
            }
        return Mathf.Sqrt(d2) - Mathf.Sqrt(d1);
    }

    static Texture2D CausticsTexture()
    {
        const int N = 256;
        var px = new Color32[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float e = Voronoi(x / (float)N, y / (float)N, 6, 3), e2 = Voronoi(x / (float)N + 0.37f, y / (float)N + 0.21f, 9, 8);
                float a = Mathf.Clamp01(1f - e / 0.07f); a = a * a * a;
                float b = Mathf.Clamp01(1f - e2 / 0.06f); b = b * b * b * 0.5f;
                byte v = (byte)(Mathf.Clamp01(a + b) * 255);
                px[y * N + x] = new Color32(255, 255, 255, v);
            }
        return SaveTex("T_UW_Caustics.png", px, N, true);
    }

    static Texture2D BubbleTexture()
    {
        const int N = 64;
        var px = new Color32[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                var p = new Vector2(x + 0.5f - N / 2f, y + 0.5f - N / 2f) / (N / 2f);
                float d = p.magnitude;
                float ring = Mathf.Clamp01(1f - Mathf.Abs(d - 0.82f) / 0.14f);
                float fill = d < 0.9f ? 0.18f : 0f;
                float hl = Mathf.Clamp01(1f - (p - new Vector2(-0.35f, 0.35f)).magnitude / 0.25f);
                float a = Mathf.Clamp01(ring * 0.9f + fill + hl);
                px[y * N + x] = new Color(1f, 1f, 1f, a * (d < 1f ? 1f : 0f));
            }
        string p0 = Gen + "/T_UW_Bubble.png";
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, true); tex.SetPixels32(px); tex.Apply();
        File.WriteAllBytes(p0, tex.EncodeToPNG()); Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(p0);
        var ti = (TextureImporter)AssetImporter.GetAtPath(p0); ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(p0);
    }

    /// <summary>Filets d'eau verticaux (tornade) : bandes claires de largeur et d'opacité variables, tuilables.</summary>
    static Texture2D StreakTexture()
    {
        const int N = 256;
        var px = new Color32[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float u = x / (float)N, v = y / (float)N;
                float s = 0f;
                for (int k = 1; k <= 3; k++) s += Mathf.Pow(0.5f + 0.5f * Mathf.Sin((u * 8f * k + Mathf.Sin(v * Mathf.PI * 2f * k) * 0.15f) * Mathf.PI * 2f + k), 6f) / k;
                float foam = Mathf.PerlinNoise(u * 16f, v * 4f);
                float a = Mathf.Clamp01(0.25f + s * 0.7f + (foam - 0.5f) * 0.4f);
                float w = Mathf.Clamp01(0.75f + s * 0.4f);
                px[y * N + x] = new Color(w, w, w, a);
            }
        return SaveTex("T_UW_Streaks.png", px, N, true);
    }

    static Texture2D SurfaceTexture()
    {
        const int N = 256;
        var px = new Color32[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float e = Voronoi(x / (float)N, y / (float)N, 5, 17), e2 = Voronoi(x / (float)N + 0.31f, y / (float)N + 0.57f, 8, 23);
                float l = Mathf.Clamp01(1f - e / 0.3f); l = l * l * l;
                float l2 = Mathf.Clamp01(1f - e2 / 0.25f); l2 = l2 * l2 * l2;
                float w = Mathf.Clamp01(l * 0.6f + l2 * 0.35f);
                float a = 0.5f + 0.4f * w;
                byte c = (byte)(Mathf.Lerp(0.78f, 1f, w) * 255);
                px[y * N + x] = new Color32(c, c, c, (byte)(a * 255));
            }
        return SaveTex("T_UW_SurfaceBelow.png", px, N, true);
    }

    static Material SandMaterial()
    {
        const int N = 512;
        var px = new Color32[N * N];
        var sand = new Color(0.86f, 0.78f, 0.6f); var dark = new Color(0.7f, 0.62f, 0.46f);
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float u = x / (float)N, v = y / (float)N;
                // rides de sable (tuilables) + grain
                float rip = 0.5f + 0.5f * Mathf.Sin((v * 9f + 0.08f * Mathf.Sin(u * Mathf.PI * 4f)) * Mathf.PI * 2f);
                float grain = (float)rng.NextDouble();
                var c = Color.Lerp(dark, sand, 0.55f + 0.3f * rip + 0.15f * grain);
                px[y * N + x] = c;
            }
        var tex = SaveTex("T_UW_Sand.png", px, N, false);
        var m = Lit("M_UW_Sand", Color.white, 0.15f, new Color(0.02f, 0.03f, 0.03f));
        m.SetTexture("_BaseMap", tex);
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Corail de la plaque : rose pâle et blanc, criblé de petits pores, avec relief.</summary>
    static Material CoralPlateMaterial()
    {
        const int N = 512;
        var px = new Color32[N * N]; var hp = new float[N * N];
        // corail bleu (sombre, pour que les alvéoles claires ressortent), piqué de pores blancs
        var white = new Color(0.26f, 0.46f, 0.6f); var rose = new Color(0.15f, 0.3f, 0.45f); var deep = new Color(0.08f, 0.17f, 0.28f);
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float u = x / (float)N, v = y / (float)N;
                float cell = Voronoi(u, v, 9, 5);
                float pore = Mathf.Clamp01(1f - Voronoi(u + 0.5f, v + 0.3f, 40, 9) / 0.08f);   // petits trous
                float n = Mathf.PerlinNoise(u * 6f, v * 6f);
                var c = Color.Lerp(white, rose, Mathf.Clamp01(n * 1.3f - 0.1f));
                c = Color.Lerp(c, deep, Mathf.Clamp01(1f - cell / 0.12f) * 0.25f);
                float h = 0.6f + 0.4f * Mathf.Clamp01(cell / 0.25f) - pore * 0.5f;
                c = Color.Lerp(c, new Color(0.85f, 0.93f, 0.97f), pore * 0.55f);   // pores clairs
                c *= 0.8f + 0.2f * h;
                hp[y * N + x] = h;
                px[y * N + x] = c;
            }
        var col = SaveTex("T_UW_CoralPlate.png", px, N, false);
        var nm = new Color32[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = hp[y * N + (x + 1) % N] - hp[y * N + (x - 1 + N) % N], dy = hp[((y + 1) % N) * N + x] - hp[((y - 1 + N) % N) * N + x];
                var n = new Vector3(-dx * 2.5f, -dy * 2.5f, 1f).normalized;
                nm[y * N + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
            }
        var nrm = SaveTex("T_UW_CoralPlate_N.png", nm, N, false, normal: true);
        var m = Lit("M_UW_CoralPlate", Color.white, 0.3f, new Color(0.02f, 0.03f, 0.04f));
        m.SetTexture("_BaseMap", col); m.SetTextureScale("_BaseMap", new Vector2(1.6f, 1.6f));
        m.SetTexture("_BumpMap", nrm); m.EnableKeyword("_NORMALMAP"); m.SetFloat("_BumpScale", 1f);
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Planche des motifs de poissons (4 rangées) : orange rayé de blanc, jaune vif, corail, rouge à ventre clair.</summary>
    static Material FishMaterial()
    {
        const int W = 128, H = 128;
        var px = new Color32[W * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int row = y / 32; float v = (y % 32) / 32f;   // v : position le long du corps (0 = queue, 1 = tête) dans la rangée
                float u = x / (float)W;                         // u : tour du corps (0,25 ≈ dos, 0,75 ≈ ventre)
                float belly = Mathf.Clamp01(Mathf.Sin(u * Mathf.PI * 2f) * -1f);   // ventre plus clair
                Color c;
                switch (row)
                {
                    case 0: c = new Color(1f, 0.45f, 0.08f); if (Mathf.Abs(v - 0.3f) < 0.05f || Mathf.Abs(v - 0.62f) < 0.06f || Mathf.Abs(v - 0.88f) < 0.04f) c = new Color(1f, 0.98f, 0.95f); break;
                    case 1: c = Color.Lerp(new Color(1f, 0.8f, 0.1f), new Color(1f, 0.92f, 0.5f), belly); if (v < 0.12f) c = new Color(1f, 0.6f, 0.1f); break;
                    case 2: c = Color.Lerp(new Color(1f, 0.45f, 0.42f), new Color(1f, 0.82f, 0.72f), belly); break;
                    default: c = Color.Lerp(new Color(0.85f, 0.12f, 0.1f), new Color(1f, 0.7f, 0.55f), belly * 0.8f); break;
                }
                if (v > 0.84f && v < 0.88f && Mathf.Abs(u - 0.12f) < 0.04f) c = new Color(0.05f, 0.05f, 0.08f);   // œil
                px[y * W + x] = c;
            }
        string p = Gen + "/T_UW_Fish.png";
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false); tex.SetPixels32(px); tex.Apply();
        File.WriteAllBytes(p, tex.EncodeToPNG()); Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(p);
        var ti = (TextureImporter)AssetImporter.GetAtPath(p); ti.wrapMode = TextureWrapMode.Clamp; ti.filterMode = FilterMode.Bilinear; ti.mipmapEnabled = false; ti.SaveAndReimport();
        var m = Lit("M_UW_Fish", Color.white, 0.55f, new Color(0.08f, 0.05f, 0.03f));
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(p));
        m.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(p)); m.SetColor("_EmissionColor", new Color(0.22f, 0.22f, 0.22f));
        EditorUtility.SetDirty(m);
        return m;
    }

    // =====================================================================
    // Champs sérialisés
    // =====================================================================
    static void Set(Object target, string field, object value)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(field);
        if (p == null) throw new Exception($"Champ introuvable : {target.GetType().Name}.{field}");
        switch (value)
        {
            case null: if (p.isArray) p.arraySize = 0; else p.objectReferenceValue = null; break;
            case Object o: p.objectReferenceValue = o; break;
            case int i when p.propertyType == SerializedPropertyType.Enum: p.enumValueIndex = i; break;
            case int i: p.intValue = i; break;
            case float f: p.floatValue = f; break;
            case bool b: p.boolValue = b; break;
            case Vector3 v: p.vector3Value = v; break;
            case Color c: p.colorValue = c; break;
            default: throw new Exception("Type non géré : " + value.GetType());
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetArray<T>(Object target, string field, T[] values) where T : Object
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(field);
        p.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetVec2Array(Object target, string field, Vector2[] values)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(field);
        p.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).vector2Value = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
