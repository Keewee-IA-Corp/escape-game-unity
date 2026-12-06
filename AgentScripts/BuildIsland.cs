// Phase 2 — Blockout de l'île (outillage hors jeu, régénérable).
// Lancer : unity command script run --file AgentScripts/BuildIsland.cs --entry BuildIsland.All --timeout 300
//
// Repère : +X = est, +Z = nord, eau à y = 0. Île ~60 × 40 m centrée en (0,0).
// Tout est rangé sous 3 racines de la scène Island : "Island_Blockout", "Backdrop", "Markers".
// Les marqueurs (objets vides) donnent les positions de gameplay utilisées par les phases suivantes.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Random = System.Random;

public static class BuildIsland
{
    const string ScenePath = "Assets/_Project/Scenes/Island.unity";
    const string MatDir = "Assets/_Project/Art/Materials/Blockout";
    const string MeshDir = "Assets/_Project/Art/Models/Blockout";

    // --- Forme de l'île ---
    const float A = 30f, B = 20f;            // demi-axes de l'ellipse (x, z)
    public const float PadH = 3.5f;           // hauteur du terre-plein de la maison
    static readonly Vector3 HouseC = new Vector3(0f, 0f, 6f);
    const float HouseW = 9f, HouseD = 7f;

    // --- Décor lointain (positions choisies d'après la référence, vue depuis le sud-ouest) ---
    public static readonly Vector3 MountainPos = new Vector3(290f, 0f, 640f);

    // --- Colline du Vent (à la place de l'ancien étang du Vent), plage nord-est et grotte de la Terre ---
    // Colline : plateau rond au sommet (épreuve du Vent), flancs trop raides pour être gravis (> 50°) sauf par le
    // chemin d'escaliers en spirale (sud), qui porte la lanterne runique du Vent sur un palier.
    public static readonly Vector3 HillC = new Vector3(23f, 0f, -4.5f);
    public const float HillTop = 9.4f, PlateauR = 4f, HillFootR = 8.6f;
    // Plage au nord-est (au pied de la face nord de la colline), rejointe par un chemin qui part derrière la maison
    public const float BeachLevel = 0.55f;
    static float BeachK(float x, float z) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(11.5f, 17.5f, x)) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.5f, 3.5f, z));
    // Grotte : couloir puis salle creusés dans la face nord, sol au niveau de la plage (rectangles alignés sur les axes)
    public const float CaveX = 20.5f, CaveFloor = 0.6f, CaveCorridorH = 3.4f, CaveChamberH = 3.9f;
    public static readonly Rect CaveCorridor = Rect.MinMaxRect(CaveX - 1.6f, -0.8f, CaveX + 1.6f, 3.6f);
    public static readonly Rect CaveChamber = Rect.MinMaxRect(CaveX - 3.2f, -5.6f, CaveX + 3.2f, -0.8f);
    // Bassin au pied de la cascade (sur la plage, à l'est de la grotte)
    public static readonly Vector3 PondC = new Vector3(26.3f, 0f, 3.9f);
    public const float PondRx = 1.3f, PondRz = 1.6f, PondDepth = 0.45f;
    /// <summary>Niveau du rivage de l'étang (terrain aplani autour) ; l'eau est 0,12 m plus bas.</summary>
    public static float PondLevel => BaseH(PondC.x, PondC.z);
    /// <summary>Distance normalisée au centre de l'étang (1 = bord de l'eau).</summary>
    public static float PondD(float x, float z) { float u = (x - PondC.x) / PondRx, v = (z - PondC.z) / PondRz; return Mathf.Sqrt(u * u + v * v); }
    /// <summary>Source de la cascade : bord nord-est du plateau.</summary>
    static Vector3 FallTop
    {
        get { var d = new Vector3(PondC.x - HillC.x, 0, PondC.z - HillC.z).normalized; var p = HillC + d * (PlateauR - 0.3f); p.y = HRaw(p.x, p.z); return p; }
    }
    static readonly Vector3 RefCamPos = new Vector3(-13f, 15f, -50f);
    static readonly Vector3 RefCamTarget = new Vector3(1.5f, 3.2f, 5f);

    static Random rng;
    static Transform root, backdrop, markers;
    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

    public static string All()
    {
        rng = new Random(42);
        mats.Clear();
        EnsureFolder(MatDir); EnsureFolder(MeshDir);

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        foreach (var n in new[] { "Island_Blockout", "Backdrop", "Markers", "Water_Placeholder" })
        {
            var old = GameObject.Find(n);
            if (old) UnityEngine.Object.DestroyImmediate(old);
        }
        root = new GameObject("Island_Blockout").transform;
        backdrop = new GameObject("Backdrop").transform;
        markers = new GameObject("Markers").transform;

        var log = new List<string>();
        Terrain(); log.Add("Terrain");
        Water(); log.Add("Eau");
        Rocks(); log.Add("Rochers");
        House(); log.Add("Maison");
        Docks(); log.Add("Pontons");
        PathStones(); log.Add("Chemin");
        Torii(); log.Add("Torii");
        Trees(); log.Add("Arbres");
        Lanterns(); log.Add("Lanternes");
        Runes(); log.Add("Runes");
        Pond(); log.Add("Nénuphars / lotus");
        // Étang du Vent : repère lu par l'habillage (position = centre au niveau de l'eau ; échelle = rayons x, profondeur, rayon z)
        var gp = new GameObject("GardenPond"); gp.transform.SetParent(root, false);
        gp.transform.position = new Vector3(PondC.x, PondLevel - 0.12f, PondC.z);
        gp.transform.localScale = new Vector3(PondRx, PondDepth, PondRz);
        log.Add("Bassin de la cascade");
        HillMarkers(); log.Add("Colline, chemin d'escaliers, plage, grotte");
        Backdrop(); log.Add("Décor lointain");
        LightAndCamera(); log.Add("Lumière / caméra");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return string.Join(", ", log);
    }

    // =====================================================================
    // Relief
    // =====================================================================
    static float Rim(float th) =>
        1f + 0.10f * Mathf.Sin(3f * th + 1.3f) + 0.06f * Mathf.Sin(5f * th + 0.4f) + 0.035f * Mathf.Sin(9f * th + 2.1f);

    /// <summary>Distance normalisée au rivage (1 = bord de l'île).</summary>
    static float D(float x, float z)
    {
        float px = x / A, pz = z / B;
        float e = Mathf.Sqrt(px * px + pz * pz);
        return e / Rim(Mathf.Atan2(pz, px));
    }

    /// <summary>Hauteur du sol en (x, z).</summary>
    /// <summary>Relief de l'île. La grotte n'y est pas creusée : DressHill perce le terrain (trous) à son entrée.</summary>
    public static float H(float x, float z) => HRaw(x, z);
    public const float CaveMargin = 0.7f;

    /// <summary>Relief sans la tranchée de la grotte (dessus de la coque de roche, cascade).</summary>
    public static float HRaw(float x, float z)
    {
        float h = BaseH(x, z);
        // Colline du Vent : plateau, flancs raides (profil en S), léger relief
        float r = HillR(x, z);
        if (r < HillFootR)
        {
            float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(PlateauR, HillFootR, r));
            float top = HillTop + 0.12f * (Mathf.PerlinNoise(x * 0.4f + 5f, z * 0.4f) - 0.5f);
            h = Mathf.Max(h, Mathf.Lerp(top, h, k) + 0.5f * k * (1f - k) * (Mathf.PerlinNoise(x * 0.3f + 2f, z * 0.3f + 8f) - 0.5f));
        }
        // Chemin d'escaliers : banc taillé dans le flanc (section plate)
        if (r < HillFootR + 3f)
        {
            float d = PathDist(x, z, out float ph, out float hw);
            if (d < hw + 1.1f) h = Mathf.Lerp(ph, h, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(hw, hw + 1.1f, d)));
        }
        // Bassin au pied de la cascade : terrain aplani autour, cuvette au centre
        float pd = PondD(x, z);
        if (pd < 1.45f)
        {
            float level = PondLevel;
            h = Mathf.Lerp(level, h, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.05f, 1.45f, pd)));
            if (pd < 1f) h -= PondDepth * Mathf.Pow(1f - pd * pd, 0.6f);
        }
        return h;
    }

    /// <summary>Distance au centre de la colline, bord légèrement irrégulier.</summary>
    static float HillR(float x, float z)
    {
        float dx = x - HillC.x, dz = z - HillC.z, a = Mathf.Atan2(dz, dx);
        return Mathf.Sqrt(dx * dx + dz * dz) / (1f + 0.05f * Mathf.Sin(3f * a + 0.7f) + 0.03f * Mathf.Sin(5f * a + 2f));
    }

    /// <summary>Distance (≥ 0) à la grotte (union du couloir et de la salle), 0 à l'intérieur.</summary>
    public static float CaveDist(float x, float z) => Mathf.Min(RectDist(CaveCorridor, x, z), RectDist(CaveChamber, x, z));
    static float RectDist(Rect r, float x, float z)
    {
        float dx = Mathf.Max(r.xMin - x, 0f, x - r.xMax), dz = Mathf.Max(r.yMin - z, 0f, z - r.yMax);
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    // --- Chemin d'escaliers en spirale : du pied ouest (θ = 185°) au bord sud-est du plateau (θ = 320°) ---
    const float PathTh0 = 185f, PathTh1 = 320f, PathHalfW = 0.95f, LandingHalfW = 1.7f;
    const float LandingS0 = 0.4f, LandingS1 = 0.5f;
    static List<Vector4> hillPath;   // (x, z, hauteur, demi-largeur)

    static List<Vector4> HillPath()
    {
        if (hillPath != null) return hillPath;
        hillPath = new List<Vector4>();
        // Rayon où le profil de la colline atteint la hauteur h (pied à ~3,1 m)
        float REq(float h)
        {
            float lo = PlateauR, hi = HillFootR;
            for (int i = 0; i < 30; i++)
            {
                float m = (lo + hi) * 0.5f;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(PlateauR, HillFootR, m));
                if (Mathf.Lerp(HillTop, 3.1f, k) > h) lo = m; else hi = m;
            }
            return (lo + hi) * 0.5f;
        }
        float a0 = PathTh0 * Mathf.Deg2Rad;
        float h0 = BaseH(HillC.x + Mathf.Cos(a0) * HillFootR, HillC.z + Mathf.Sin(a0) * HillFootR);
        const int N = 160;
        for (int i = 0; i <= N; i++)
        {
            float s = i / (float)N;
            float g = s < LandingS0 ? 0.42f * s / LandingS0 : s < LandingS1 ? 0.42f : 0.42f + 0.58f * (s - LandingS1) / (1f - LandingS1);
            float h = Mathf.Lerp(h0, HillTop, g);
            float a = Mathf.Lerp(PathTh0, PathTh1, s) * Mathf.Deg2Rad;
            float rr = Mathf.Max(PlateauR - 0.3f, REq(h) - 0.35f);
            float hw = (s > LandingS0 - 0.02f && s < LandingS1 + 0.02f) ? LandingHalfW : PathHalfW;
            hillPath.Add(new Vector4(HillC.x + Mathf.Cos(a) * rr, HillC.z + Mathf.Sin(a) * rr, h, hw));
        }
        return hillPath;
    }

    /// <summary>Distance horizontale au chemin d'escaliers ; hauteur et demi-largeur du chemin au point le plus proche.</summary>
    static float PathDist(float x, float z, out float ph, out float hw)
    {
        var path = HillPath();
        float best = float.MaxValue; ph = 0; hw = PathHalfW;
        var q = new Vector2(x, z);
        for (int i = 0; i < path.Count - 1; i++)
        {
            var a = new Vector2(path[i].x, path[i].y); var b = new Vector2(path[i + 1].x, path[i + 1].y);
            var ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / ab.sqrMagnitude);
            float d = (a + ab * t - q).sqrMagnitude;
            if (d < best) { best = d; ph = Mathf.Lerp(path[i].z, path[i + 1].z, t); hw = Mathf.Lerp(path[i].w, path[i + 1].w, t); }
        }
        return Mathf.Sqrt(best);
    }

    static float BaseH(float x, float z)
    {
        float d = D(x, z);
        float top = 2.9f + 0.7f * (Mathf.PerlinNoise(x * 0.07f + 10f, z * 0.07f + 3f) - 0.5f)
                    + 0.45f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-12f, 10f, z));
        // Plage nord-est : le plateau de l'île descend au niveau du sable
        top = Mathf.Lerp(top, BeachLevel + 0.15f * Mathf.PerlinNoise(x * 0.2f, z * 0.2f), BeachK(x, z));
        float h;
        if (d < 0.78f) h = top;
        else if (d < 1f) h = Mathf.Lerp(top, Mathf.Min(top, 0.35f) - 0.1f * BeachK(x, z), Mathf.Pow(Mathf.SmoothStep(0f, 1f, (d - 0.78f) / 0.22f), 1.6f));
        else h = Mathf.Lerp(0.35f, -3f, Mathf.Clamp01((d - 1f) / 0.12f));   // talus sous-marin abrupt

        // Terre-plein de la maison
        float dx = Mathf.Max(Mathf.Abs(x - HouseC.x) - HouseW * 0.5f, 0f);
        float dz = Mathf.Max(Mathf.Abs(z - HouseC.z) - HouseD * 0.5f, 0f);
        float dist = Mathf.Sqrt(dx * dx + dz * dz);
        h = Mathf.Lerp(PadH, h, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.5f, 5f, dist)));
        return h;
    }

    static Vector3 Ground(float x, float z, float lift = 0f) => new Vector3(x, H(x, z) + lift, z);

    /// <summary>Point de l'île à l'angle θ (degrés, repère de l'ellipse) et au rayon normalisé k.</summary>
    static Vector3 ShorePoint(float thDeg, float k)
    {
        float th = thDeg * Mathf.Deg2Rad;
        float e = k * Rim(th);
        float x = A * e * Mathf.Cos(th), z = B * e * Mathf.Sin(th);
        return new Vector3(x, H(x, z), z);
    }

    static void Terrain()
    {
        const float step = 0.375f, x0 = -42f, x1 = 42f, z0 = -30f, z1 = 30f;   // fin : marches et tranchée de la grotte
        int nx = Mathf.RoundToInt((x1 - x0) / step) + 1, nz = Mathf.RoundToInt((z1 - z0) / step) + 1;
        var v = new Vector3[nx * nz];
        var uv = new Vector2[nx * nz];
        for (int j = 0; j < nz; j++)
            for (int i = 0; i < nx; i++)
            {
                float x = x0 + i * step, z = z0 + j * step;
                v[j * nx + i] = new Vector3(x, H(x, z), z);
                uv[j * nx + i] = new Vector2(x / 4f, z / 4f);
            }
        var t = new List<int>();
        for (int j = 0; j < nz - 1; j++)
            for (int i = 0; i < nx - 1; i++)
            {
                int a = j * nx + i, b = a + 1, c = a + nx, d = c + 1;
                t.AddRange(new[] { a, c, b, b, c, d });
            }
        var m = new Mesh { name = "Island_Terrain", indexFormat = IndexFormat.UInt32 };
        m.vertices = v; m.uv = uv; m.triangles = t.ToArray();
        m.RecalculateNormals(); m.RecalculateBounds();
        m = SaveMesh(m);

        var go = new GameObject("Terrain");
        go.transform.SetParent(root, false);
        go.AddComponent<MeshFilter>().sharedMesh = m;
        go.AddComponent<MeshRenderer>().sharedMaterial = Mat("Grass", new Color(0.33f, 0.47f, 0.17f), 0.05f);
        go.AddComponent<MeshCollider>().sharedMesh = m;
        go.isStatic = true;
    }

    static void Water()
    {
        var w = Prim(PrimitiveType.Plane, "Water", root, new Vector3(0f, 0f, 0f), Vector3.zero,
            new Vector3(300f, 1f, 300f), Mat("Water", new Color(0.05f, 0.12f, 0.17f), 0.9f));
        UnityEngine.Object.DestroyImmediate(w.GetComponent<Collider>());
    }

    // =====================================================================
    // Rochers du rivage
    // =====================================================================
    static readonly float[] DockAngles = { 180f, -112f, -72f }; // ouest, sud, sud-est

    static bool NearDock(float thDeg, float gap)
    {
        foreach (var a in DockAngles) if (Mathf.Abs(Mathf.DeltaAngle(thDeg, a)) < gap) return true;
        return false;
    }

    static void Rocks()
    {
        var parent = Group("Rocks", root);
        var rock = Mat("Rock", new Color(0.42f, 0.42f, 0.4f), 0.15f);
        var moss = Mat("RockMoss", new Color(0.36f, 0.42f, 0.3f), 0.1f);
        int n = 0;
        // Anneau principal (gros rochers) et anneau extérieur à moitié dans l'eau
        foreach (var ring in new[] { (k: 0.96f, count: 72, min: 1.5f, max: 3.1f), (k: 1.04f, count: 52, min: 1.0f, max: 2.1f) })
        {
            for (int i = 0; i < ring.count; i++)
            {
                float th = i * 360f / ring.count + R(-2f, 2f) - 180f;
                if (NearDock(th, 8f)) continue;
                var p = ShorePoint(th, ring.k + R(-0.02f, 0.02f));
                float s = R(ring.min, ring.max);
                var scale = new Vector3(s * R(1f, 1.5f), s * R(0.6f, 0.9f), s * R(0.9f, 1.3f));
                var euler = new Vector3(R(-10, 10), R(0, 360), R(-10, 10));
                var m = rng.NextDouble() < 0.55 ? moss : rock;
                // (tirages faits avant de sauter : la suite aléatoire du reste de l'île ne change pas)
                if (OnBeach(p.x, p.z) && (ring.k < 1f || i % 3 != 0)) continue;   // plage dégagée (quelques rochers au large)
                if (HillR(p.x, p.z) < HillFootR + 0.5f) continue;                  // pas sur la colline (falaise dans l'eau)
                p.y = Mathf.Max(p.y, -0.6f) + scale.y * 0.15f;
                Prim(PrimitiveType.Sphere, "Rock_" + n++, parent, p, euler, scale, m).isStatic = true;
            }
        }
        // Quelques blocs épars sur l'île (comme dans la référence)
        for (int i = 0; i < 14; i++)
        {
            var p = ShorePoint(R(-180f, 180f), R(0.55f, 0.85f));
            if (Vector3.Distance(new Vector3(p.x, 0, p.z), new Vector3(HouseC.x, 0, HouseC.z)) < 8f) continue;
            float s = R(0.8f, 1.6f), yaw = R(0, 360);
            if (HillR(p.x, p.z) < HillFootR + 2f || OnBeach(p.x, p.z) || BehindHousePath(p.x, p.z, 2f)) continue;
            Prim(PrimitiveType.Sphere, "Boulder_" + i, parent, p + Vector3.up * s * 0.2f, new Vector3(0, yaw, 0),
                new Vector3(s * 1.3f, s * 0.8f, s), moss).isStatic = true;
        }
    }

    // =====================================================================
    // Maison
    // =====================================================================
    static void House()
    {
        var parent = Group("House", root);
        var wood = Mat("WoodDark", new Color(0.33f, 0.19f, 0.11f), 0.2f);
        var woodLight = Mat("WoodLight", new Color(0.55f, 0.36f, 0.2f), 0.2f);
        var roofM = Mat("RoofTiles", new Color(0.17f, 0.18f, 0.2f), 0.35f);
        var shoji = Mat("Shoji", new Color(0.92f, 0.88f, 0.78f), 0.1f);

        float baseY = PadH;
        float floorTop = baseY + 0.75f;
        float wallH = 2.7f;

        // Pilotis
        for (int ix = -2; ix <= 2; ix++)
            for (int iz = -1; iz <= 1; iz++)
            {
                var p = HouseC + new Vector3(ix * (HouseW + 2f) / 4f, baseY + 0.3f, iz * (HouseD + 2f) / 2f);
                Prim(PrimitiveType.Cube, "Pillar", parent, p, Vector3.zero, new Vector3(0.3f, 0.9f, 0.3f), wood);
            }
        // Plancher + engawa (véranda)
        Prim(PrimitiveType.Cube, "Floor_Engawa", parent, HouseC + Vector3.up * (floorTop - 0.12f), Vector3.zero,
            new Vector3(HouseW + 2.4f, 0.24f, HouseD + 2.4f), woodLight);
        // Murs (bloc) + porte principale côté sud
        Prim(PrimitiveType.Cube, "Walls", parent, HouseC + Vector3.up * (floorTop + wallH / 2f), Vector3.zero,
            new Vector3(HouseW, wallH, HouseD), wood);
        var door = Prim(PrimitiveType.Cube, "MainDoor_Shoji", parent,
            HouseC + new Vector3(0f, floorTop + 1.1f, -HouseD / 2f - 0.06f), Vector3.zero, new Vector3(2.6f, 2.2f, 0.1f), shoji);
        Marker("House_Door", door.transform.position + new Vector3(0, -1.1f, -1.3f), 0f);

        // Marches de pierre devant la porte (sol → engawa, 0,75 m)
        var stepM = Mat("PathStone", new Color(0.58f, 0.57f, 0.53f), 0.2f);
        float engawaEdge = HouseC.z - (HouseD + 2.4f) / 2f;
        for (int i = 0; i < 3; i++)
        {
            float top = baseY + 0.25f * (i + 1);
            Prim(PrimitiveType.Cube, "Step_" + i, parent,
                new Vector3(HouseC.x, (baseY - 0.3f + top) / 2f, engawaEdge - 0.4f - (2 - i) * 0.4f), Vector3.zero,
                new Vector3(2.4f, top - baseY + 0.3f, 0.4f), stepM);
        }
        Marker("Altar", HouseC + new Vector3(0f, floorTop, HouseD / 2f - 1f), 180f);

        // Garde-corps de l'engawa
        float gx = (HouseW + 2.4f) / 2f, gz = (HouseD + 2.4f) / 2f;
        Prim(PrimitiveType.Cube, "Rail_E", parent, HouseC + new Vector3(gx, floorTop + 0.45f, 0), Vector3.zero, new Vector3(0.08f, 0.08f, gz * 2f), wood);
        Prim(PrimitiveType.Cube, "Rail_W", parent, HouseC + new Vector3(-gx, floorTop + 0.45f, 0), Vector3.zero, new Vector3(0.08f, 0.08f, gz * 2f), wood);
        Prim(PrimitiveType.Cube, "Rail_N", parent, HouseC + new Vector3(0, floorTop + 0.45f, gz), Vector3.zero, new Vector3(gx * 2f, 0.08f, 0.08f), wood);

        // Toit inférieur (à quatre pans), puis étage et toit supérieur
        float roof1Y = floorTop + wallH;
        MeshObj("Roof_Lower", parent, HipRoof("Roof_Lower", HouseW + 4.2f, HouseD + 4.2f, 1.7f, 0.25f),
            HouseC + Vector3.up * (roof1Y - 0.25f), roofM);
        float upW = HouseW * 0.55f, upD = HouseD * 0.6f;
        Prim(PrimitiveType.Cube, "Walls_Upper", parent, HouseC + Vector3.up * (roof1Y + 1.2f), Vector3.zero,
            new Vector3(upW, 1.6f, upD), wood);
        MeshObj("Roof_Upper", parent, HipRoof("Roof_Upper", upW + 3f, upD + 3f, 1.9f, 0.4f),
            HouseC + Vector3.up * (roof1Y + 1.9f), roofM);

        // Petite dépendance à l'est (auvent visible dans la référence)
        var annexC = HouseC + new Vector3(HouseW / 2f + 3.2f, 0f, 1f);
        float ay = H(annexC.x, annexC.z);
        Prim(PrimitiveType.Cube, "Annex", parent, new Vector3(annexC.x, ay + 1.2f, annexC.z), Vector3.zero, new Vector3(2.6f, 2.4f, 2.6f), wood);
        MeshObj("Annex_Roof", parent, HipRoof("Annex_Roof", 3.8f, 3.6f, 1.1f, 0.2f), new Vector3(annexC.x, ay + 2.4f, annexC.z), roofM);
    }

    // =====================================================================
    // Pontons
    // =====================================================================
    static void Docks()
    {
        var parent = Group("Docks", root);
        var plank = Mat("Planks", new Color(0.5f, 0.34f, 0.2f), 0.15f);
        var post = Mat("WoodDark", new Color(0.33f, 0.19f, 0.11f), 0.2f);
        var roofM = Mat("RoofTiles", new Color(0.17f, 0.18f, 0.2f), 0.35f);
        const float deckY = 0.6f;

        // --- Ponton ouest (réveil), avec abri ---
        {
            var shore = ShorePoint(180f, 0.97f);
            var dir = Vector3.left;
            float len = 13f, wid = 2.6f;
            var c = shore + dir * (len / 2f);
            c.y = deckY;
            Prim(PrimitiveType.Cube, "Dock_West", parent, c, Vector3.zero, new Vector3(len, 0.18f, wid), plank);
            for (float s = 0f; s <= len; s += 2.6f)
                foreach (float side in new[] { -1f, 1f })
                    Prim(PrimitiveType.Cylinder, "Post", parent, shore + dir * s + new Vector3(0, -0.62f - shore.y, side * (wid / 2f + 0.13f)), Vector3.zero,
                        new Vector3(0.22f, 1.2f, 0.22f), post);
            // Rampe vers la rive
            var rampStart = ShorePoint(180f, 0.88f);
            MeshlessRamp("Dock_West_Ramp", parent, rampStart + Vector3.up * 0.05f, shore + Vector3.up * 0f + Vector3.down * (shore.y - deckY), wid, plank);
            // Murets invisibles le long du ponton (on ne peut pas nager)
            Wall("Wall_N", parent, new Vector3(shore.x - len / 2f, deckY + 0.8f, wid / 2f + 0.1f), new Vector3(len, 1.6f, 0.2f), 0f);
            Wall("Wall_S", parent, new Vector3(shore.x - len / 2f, deckY + 0.8f, -wid / 2f - 0.1f), new Vector3(len, 1.6f, 0.2f), 0f);
            Wall("Wall_End", parent, new Vector3(shore.x - len - 0.1f, deckY + 0.8f, 0f), new Vector3(0.2f, 1.6f, wid + 0.4f), 0f);
            // Abri au bout
            var end = shore + dir * (len - 2.2f);
            for (int i = 0; i < 4; i++)
            {
                var o = new Vector3(i < 2 ? -1.2f : 1.2f, 0f, i % 2 == 0 ? -1.1f : 1.1f);
                Prim(PrimitiveType.Cube, "Shelter_Post", parent, new Vector3(end.x, deckY + 1.2f, end.z) + o, Vector3.zero,
                    new Vector3(0.15f, 2.4f, 0.15f), post);
            }
            MeshObj("Shelter_Roof", parent, HipRoof("Shelter_Roof", 3.6f, 3.2f, 0.9f, 0.15f), new Vector3(end.x, deckY + 2.4f, end.z), roofM);

            var tip = shore + dir * (len - 0.8f);
            Marker("PlayerSpawn", new Vector3(tip.x, deckY + 0.1f, tip.z), 90f);
            Marker("Water_Plate", shore + dir * (len - 4.5f) + new Vector3(0f, deckY + 0.1f - shore.y, 0.9f), 0f);
            Marker("Water_ViewPoint", new Vector3(tip.x + 0.3f, deckY + 0.1f, tip.z), 0f);
        }

        // --- Plate-forme sud ---
        {
            var shore = ShorePoint(-112f, 1.0f);
            var dir = new Vector3(shore.x, 0, shore.z).normalized;
            var c = shore + dir * 2.4f; c.y = deckY - 0.05f;
            float sYaw = R(-8, 8);
            Prim(PrimitiveType.Cube, "Dock_South", parent, c, new Vector3(0, sYaw, 0), new Vector3(4.8f, 0.18f, 4.8f), plank);
            // Murets invisibles sauf du côté de la rive
            var sRot = Quaternion.Euler(0, sYaw, 0);
            foreach (var n in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
            {
                var wn = sRot * n;
                if (Vector3.Dot(wn, dir) < -0.5f) continue;
                bool alongX = Mathf.Abs(n.x) > 0.5f;
                Wall("Wall_South", parent, new Vector3(c.x, deckY + 0.8f, c.z) + wn * 2.5f, alongX ? new Vector3(0.2f, 1.6f, 5f) : new Vector3(5f, 1.6f, 0.2f), sYaw);
            }
            for (int i = 0; i < 4; i++)
                Prim(PrimitiveType.Cylinder, "Post", parent, c + new Vector3(i < 2 ? -2.2f : 2.2f, -0.55f, i % 2 == 0 ? -2.2f : 2.2f),
                    Vector3.zero, new Vector3(0.22f, 1.2f, 0.22f), post);
        }

        // --- Passerelle sud-est (évasion finale) ---
        {
            var shore = ShorePoint(-72f, 0.98f);
            var dir = new Vector3(shore.x, 0, shore.z).normalized;
            float len = 12f;
            var c = shore + dir * (len / 2f); c.y = deckY - 0.1f;
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            Prim(PrimitiveType.Cube, "Dock_SouthEast", parent, c, new Vector3(0, yaw, 0), new Vector3(1.7f, 0.16f, len), plank);
            for (float s = 1.5f; s <= len; s += 3f)
                foreach (float side in new[] { -1f, 1f })
                {
                    var right = Vector3.Cross(Vector3.up, dir);
                    Prim(PrimitiveType.Cylinder, "Post", parent, shore + dir * s + right * side * 0.98f + Vector3.down * (shore.y + 0.72f),
                        Vector3.zero, new Vector3(0.18f, 1.1f, 0.18f), post);
                }
            {
                var right = Vector3.Cross(Vector3.up, dir);
                var wc = new Vector3(c.x, deckY + 0.8f, c.z);
                Wall("Wall_L", parent, wc - right * 0.95f, new Vector3(0.2f, 1.6f, len), yaw);
                Wall("Wall_R", parent, wc + right * 0.95f, new Vector3(0.2f, 1.6f, len), yaw);
                Wall("Wall_End", parent, new Vector3(shore.x, deckY + 0.8f, shore.z) + dir * (len + 0.1f), new Vector3(2.1f, 1.6f, 0.2f), yaw);
            }
            var tip = shore + dir * (len - 0.5f);
            Marker("Boat_Arrival", new Vector3(tip.x, 0f, tip.z) + dir * 2.5f, yaw);
            Marker("Path_Start", ShorePoint(-72f, 0.9f), yaw + 180f);
        }
    }

    // Collision invisible (muret le long des pontons)
    static void Wall(string name, Transform parent, Vector3 center, Vector3 size, float yaw)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.SetPositionAndRotation(center, Quaternion.Euler(0f, yaw, 0f));
        g.AddComponent<BoxCollider>().size = size;
        g.isStatic = true;
        g.layer = 2;   // « Ignore Raycast » : bloque le joueur mais pas la visée (lotus depuis le ponton)
    }

    // Rampe en planches entre deux points (bloc incliné)
    static void MeshlessRamp(string name, Transform parent, Vector3 a, Vector3 b, float width, Material m)
    {
        var mid = (a + b) / 2f;
        var d = b - a;
        var rot = Quaternion.LookRotation(d.normalized, Vector3.up);
        var go = Prim(PrimitiveType.Cube, name, parent, mid, rot.eulerAngles, new Vector3(width, 0.16f, d.magnitude), m);
        go.isStatic = true;
    }

    // =====================================================================
    // Chemin de pierres plates (tobi-ishi)
    // =====================================================================
    /// <summary>Plage nord-est (rivage dégagé, sable).</summary>
    public static bool OnBeach(float x, float z) => x > 15.5f && z > 3f && HillR(x, z) > HillFootR - 0.5f;

    // Chemin de derrière la maison jusqu'à la plage (pierres plates)
    static readonly Vector3[] BackPath = { new Vector3(5.9f, 0, 11.5f), new Vector3(9f, 0, 11f), new Vector3(12.6f, 0, 10.1f), new Vector3(15.8f, 0, 8.7f), new Vector3(18.2f, 0, 7.6f) };
    static bool BehindHousePath(float x, float z, float margin)
    {
        var q = new Vector2(x, z);
        for (int i = 0; i < BackPath.Length - 1; i++)
        {
            var a = new Vector2(BackPath[i].x, BackPath[i].z); var ab = new Vector2(BackPath[i + 1].x, BackPath[i + 1].z) - a;
            float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / ab.sqrMagnitude);
            if ((a + ab * t - q).magnitude < margin) return true;
        }
        return false;
    }

    /// <summary>
    /// Repères de la colline lus par l'habillage (DressHill, DressIsland, DressTrees…) :
    /// Island_Blockout/Hill/{Plateau, Landing, FallTop, Corridor, Chamber, Path/P_i} ; Markers/HillPath_i et Markers/Cave_i
    /// (zones gardées libres de végétation). Corridor/Chamber : position = centre au sol, échelle = (largeur, hauteur, longueur).
    /// </summary>
    static void HillMarkers()
    {
        var g = Group("Hill", root);
        var pl = Group("Plateau", g); pl.position = new Vector3(HillC.x, HillTop, HillC.z); pl.localScale = new Vector3(PlateauR, 1f, HillFootR);
        var ft = Group("FallTop", g); ft.position = FallTop;
        var path = HillPath();
        var pg = Group("Path", g);
        for (int i = 0; i < path.Count; i += 2)
        {
            int j = Mathf.Min(i + 1, path.Count - 1), k0 = Mathf.Max(i - 1, 0);
            var dir = new Vector3(path[j].x - path[k0].x, 0, path[j].y - path[k0].y);
            var t = Group("P_" + i, pg);
            t.position = new Vector3(path[i].x, path[i].z, path[i].y);
            t.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            t.localScale = new Vector3(path[i].w, 1f, 1f);
            if (i % 4 == 0) Marker("HillPath_" + i, t.position, 0f);
        }
        int li = Mathf.RoundToInt((LandingS0 + LandingS1) * 0.5f * (path.Count - 1));
        var land = Group("Landing", g); land.position = new Vector3(path[li].x, path[li].z, path[li].y);
        foreach (var (name, r, hgt) in new[] { ("Corridor", CaveCorridor, CaveCorridorH), ("Chamber", CaveChamber, CaveChamberH) })
        {
            var c = Group(name, g);
            c.position = new Vector3(r.center.x, CaveFloor, r.center.y);
            c.localScale = new Vector3(r.width, hgt, r.height);
            for (float x = r.xMin; x <= r.xMax + 0.01f; x += 1.6f)
                for (float z = r.yMin; z <= r.yMax + 0.01f; z += 1.6f) Marker("Cave_" + name, new Vector3(x, CaveFloor, z), 0f);
        }
        foreach (var p in BackPath) Marker("BackPath", Ground(p.x, p.z), 0f);
    }

    static void PathStones()
    {
        var parent = Group("Path", root);
        var stone = Mat("PathStone", new Color(0.58f, 0.57f, 0.53f), 0.2f);
        var pts = new List<Vector3>
        {
            ShorePoint(-72f, 0.95f), ShorePoint(-72f, 0.85f),
            new Vector3(8.5f, 0, -12f), new Vector3(6.5f, 0, -7f), new Vector3(2.5f, 0, -3.8f),
            new Vector3(0f, 0, -1f), new Vector3(0f, 0, 1.2f),
        };
        int n = 0;
        n = StoneLine(parent, stone, pts, n, "Stone_");
        var saved = rng; rng = new Random(2311);              // suite à part : le reste de l'île garde ses tirages
        StoneLine(parent, stone, BackPath.ToList(), 0, "BackStone_");   // derrière la maison → plage
        rng = saved;
    }

    static int StoneLine(Transform parent, Material stone, List<Vector3> pts, int n, string prefix)
    {
        float acc = 0f; bool flip = false;
        Vector3 prev = CatmullRom(pts, 0f);
        for (float t = 0f; t <= 1f; t += 0.002f)
        {
            var p = CatmullRom(pts, t);
            acc += Vector3.Distance(new Vector3(p.x, 0, p.z), new Vector3(prev.x, 0, prev.z));
            var tangent = (p - prev); tangent.y = 0;
            prev = p;
            if (acc < 0.95f) continue;
            acc = 0f; flip = !flip;
            var side = Vector3.Cross(Vector3.up, tangent.normalized) * (flip ? 0.22f : -0.22f);
            var q = p + side;
            float s = R(0.62f, 0.85f);
            var go = Prim(PrimitiveType.Cylinder, prefix + n++, parent, Ground(q.x, q.z, 0.03f), new Vector3(0, R(0, 360), 0),
                new Vector3(s, 0.05f, s * R(0.75f, 0.95f)), stone);
            go.isStatic = true;
            // La CapsuleCollider d'un cylindre aplati devient une sphère de ~0,4 m de rayon : une bosse qui bloquait
            // le joueur. Boîte plate à la place (8 cm au-dessus du sol, gardée pour le bruit de pas « pierre »).
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.AddComponent<BoxCollider>().size = new Vector3(0.85f, 2f, 0.85f);
        }
        return n;
    }

    static Vector3 CatmullRom(List<Vector3> p, float t)
    {
        int n = p.Count - 1;
        float ft = t * n; int i = Mathf.Min(Mathf.FloorToInt(ft), n - 1); float u = ft - i;
        Vector3 p0 = p[Mathf.Max(i - 1, 0)], p1 = p[i], p2 = p[i + 1], p3 = p[Mathf.Min(i + 2, n)];
        return 0.5f * (2f * p1 + (-p0 + p2) * u + (2f * p0 - 5f * p1 + 4f * p2 - p3) * u * u + (-p0 + 3f * p1 - 3f * p2 + p3) * u * u * u);
    }

    // =====================================================================
    // Torii : petit sanctuaire au fond de la grotte (épreuve de la Terre). « ToriiFwd » va du point de visée
    // (entrée de la salle) vers le torii, contre la paroi du fond.
    // =====================================================================
    static Vector3 ToriiPos, ToriiFwd;
    public const float ToriiScale = 0.6f;

    static void Torii()
    {
        var parent = Group("Torii", root);
        var red = Mat("ToriiRed", new Color(0.72f, 0.12f, 0.08f), 0.3f);
        var black = Mat("ToriiBlack", new Color(0.08f, 0.07f, 0.07f), 0.3f);
        ToriiPos = new Vector3(CaveX, CaveFloor, CaveChamber.yMin + 0.75f);
        ToriiFwd = Vector3.back;
        float yaw = Mathf.Atan2(ToriiFwd.x, ToriiFwd.z) * Mathf.Rad2Deg;
        var rot = Quaternion.Euler(0, yaw, 0);
        var right = rot * Vector3.right;
        float k = ToriiScale;
        foreach (float s in new[] { -1f, 1f })
            Prim(PrimitiveType.Cylinder, "Pillar", parent, ToriiPos + right * s * 1.4f * k + Vector3.up * 1.7f * k, rot.eulerAngles,
                new Vector3(0.28f * k, 1.7f * k, 0.28f * k), red);
        Prim(PrimitiveType.Cube, "Nuki", parent, ToriiPos + Vector3.up * 2.6f * k, rot.eulerAngles, new Vector3(3.6f * k, 0.18f * k, 0.16f * k), red);
        Prim(PrimitiveType.Cube, "Kasagi", parent, ToriiPos + Vector3.up * 3.45f * k, rot.eulerAngles, new Vector3(4.4f * k, 0.22f * k, 0.32f * k), red);
        Prim(PrimitiveType.Cube, "Kasagi_Top", parent, ToriiPos + Vector3.up * 3.62f * k, rot.eulerAngles, new Vector3(4.8f * k, 0.14f * k, 0.36f * k), black);
        var vp = ToriiPos - ToriiFwd * 4f; vp.y = CaveFloor;
        Marker("Torii_ViewPoint", vp, yaw);
        Marker("Earth_Print", ToriiPos + right * 1.45f * k * 1.6f + Vector3.up * 0.05f, yaw);
    }

    // =====================================================================
    // Arbres
    // =====================================================================
    static void Trees()
    {
        var parent = Group("Trees", root);
        var bark = Mat("Bark", new Color(0.25f, 0.18f, 0.13f), 0.1f);
        var green = Mat("LeavesGreen", new Color(0.36f, 0.6f, 0.2f), 0.05f);
        var pink = Mat("LeavesSakura", new Color(0.93f, 0.55f, 0.55f), 0.05f);

        // Grands feuillus vert vif (gauche de la maison, derrière au centre)
        Tree("BigTree_West", parent, new Vector2(-7.5f, 7f), 11f, 5.4f, bark, green);
        Tree("BigTree_North", parent, new Vector2(3.5f, 16.5f), 13f, 6f, bark, green);
        // Cerisiers
        Tree("Sakura_West", parent, new Vector2(-17f, 2f), 7.5f, 5.2f, bark, pink);
        Tree("Sakura_NorthWest", parent, new Vector2(-6f, 14f), 8.5f, 4.6f, bark, pink);
        Tree("Sakura_NorthEast", parent, new Vector2(10f, 12.5f), 9f, 5f, bark, pink);
        Tree("Sakura_Scroll", parent, new Vector2(10.5f, -2.5f), 5f, 3f, bark, pink);   // porte le makimono (énigme du Feu)
        Marker("Fire_Scroll", Ground(10.5f, -2.5f, 1.85f) + new Vector3(-0.9f, 0, -0.6f), 220f);
        // Buisson rose au sommet de la colline (énigme du Vent), bord est du plateau
        var bushPos = Ground(HillC.x + 2.6f, HillC.z + 0.1f);
        var bush = Prim(PrimitiveType.Sphere, "Sakura_Bush_East", parent, bushPos + Vector3.up * 1.6f, Vector3.zero,
            new Vector3(4.2f, 3.4f, 3.6f), pink);
        UnityEngine.Object.DestroyImmediate(bush.GetComponent<Collider>()); // les carillons sont dans le buisson
        Prim(PrimitiveType.Cylinder, "Trunk", parent, bushPos + Vector3.up * 0.6f, Vector3.zero, new Vector3(0.3f, 0.6f, 0.3f), bark);
        // Carillons (fūrin) : trois couleurs
        var cols = new[] { ("Chime_Red", new Color(0.85f, 0.15f, 0.15f)), ("Chime_Blue", new Color(0.15f, 0.35f, 0.9f)), ("Chime_Gold", new Color(0.95f, 0.75f, 0.15f)) };
        for (int i = 0; i < 3; i++)
        {
            // À l'ouest du buisson, sur le plateau (le joueur se tient du côté opposé au buisson)
            var p = new Vector3(HillC.x + 0.4f, HillTop + 1.55f + i * 0.2f, HillC.z - 1.1f + i * 1.2f);
            Prim(PrimitiveType.Sphere, cols[i].Item1, parent, p, Vector3.zero, Vector3.one * 0.3f, Mat(cols[i].Item1, cols[i].Item2, 0.6f));
            Marker("Wind_" + cols[i].Item1, p, 0f);
        }
    }

    static void Tree(string name, Transform parent, Vector2 xz, float height, float crown, Material bark, Material leaves)
    {
        var g = Group(name, parent);
        var b = Ground(xz.x, xz.y);
        Prim(PrimitiveType.Cylinder, "Trunk", g, b + Vector3.up * height * 0.35f, new Vector3(R(-4, 4), 0, R(-4, 4)),
            new Vector3(0.6f, height * 0.35f, 0.6f), bark);
        for (int i = 0; i < 4; i++)
        {
            var o = new Vector3(R(-1f, 1f), R(-0.4f, 0.6f), R(-1f, 1f)) * crown * 0.35f;
            float s = crown * R(0.75f, 1.05f);
            var crownGo = Prim(PrimitiveType.Sphere, "Crown", g, b + Vector3.up * height * 0.7f + o, Vector3.zero,
                new Vector3(s * 1.2f, s * 0.85f, s * 1.15f), leaves);
            // Pas de collision sur le feuillage : il bloquerait le rayon d'interaction (rouleau sous les branches).
            UnityEngine.Object.DestroyImmediate(crownGo.GetComponent<Collider>());
        }
    }

    // =====================================================================
    // Lanternes tōrō (énigme du Feu : 5 lanternes reconnaissables)
    // =====================================================================
    static void Lanterns()
    {
        var parent = Group("Lanterns", root);
        var stone = Mat("LanternStone", new Color(0.55f, 0.55f, 0.52f), 0.15f);
        var mossy = Mat("LanternMossy", new Color(0.35f, 0.45f, 0.28f), 0.1f);
        var spots = new (string name, Vector3 pos, float tilt, Material m)[]
        {
            ("Lantern_Moss",      Ground(-4f, -6.5f),            0f,  mossy), // couverte de mousse
            ("Lantern_Water",     ShorePoint(-112f, 0.86f),      0f,  stone), // près de l'eau (au-dessus de la plate-forme sud)
            ("Lantern_Sakura",    Ground(-15.2f, 0.2f),          0f,  stone), // sous les fleurs roses
            ("Lantern_Leaning",   Ground(10.6f, -12.5f),         11f, stone), // penchée, le long du chemin
            ("Lantern_BigTree",   Ground(1.2f, 15.6f),           0f,  stone), // au pied du grand arbre
        };
        foreach (var s in spots)
        {
            var g = Group(s.name, parent);
            g.position = s.pos;
            g.rotation = Quaternion.Euler(s.tilt, R(0, 360), 0);
            LocalPrim(PrimitiveType.Cylinder, "Base", g, new Vector3(0, 0.12f, 0), new Vector3(0.6f, 0.12f, 0.6f), s.m);
            LocalPrim(PrimitiveType.Cylinder, "Post", g, new Vector3(0, 0.6f, 0), new Vector3(0.22f, 0.4f, 0.22f), s.m);
            LocalPrim(PrimitiveType.Cube, "Platform", g, new Vector3(0, 1.05f, 0), new Vector3(0.55f, 0.1f, 0.55f), s.m);
            LocalPrim(PrimitiveType.Cube, "FireBox", g, new Vector3(0, 1.3f, 0), new Vector3(0.38f, 0.4f, 0.38f), s.m);
            LocalPrim(PrimitiveType.Cube, "Roof", g, new Vector3(0, 1.58f, 0), new Vector3(0.75f, 0.14f, 0.75f), s.m);
            LocalPrim(PrimitiveType.Sphere, "Hoju", g, new Vector3(0, 1.75f, 0), Vector3.one * 0.18f, s.m);
            Marker("Fire_" + s.name, s.pos + Vector3.up * 1.3f, 0f);
        }
    }

    // =====================================================================
    // Pierres runiques
    // =====================================================================
    static void Runes()
    {
        var parent = Group("Runes", root);
        var stone = Mat("RuneStone", new Color(0.4f, 0.43f, 0.38f), 0.15f);
        var plate = Mat("RunePlate", new Color(0.22f, 0.23f, 0.22f), 0.3f);
        var house = new Vector3(HouseC.x, 0, HouseC.z);

        void Rune(string elem, Vector3 p, Vector3 faceTo)
        {
            var dir = faceTo - p; dir.y = 0;
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            var g = Group("Rune_" + elem, parent);
            g.position = p; g.rotation = Quaternion.Euler(0, yaw, 0);
            LocalPrim(PrimitiveType.Cube, "Monolith", g, new Vector3(0, 1.0f, 0), new Vector3(0.95f, 2.3f, 0.55f), stone);
            LocalPrim(PrimitiveType.Cube, "KanjiPlate", g, new Vector3(0, 1.35f, 0.29f), new Vector3(0.55f, 0.65f, 0.04f), plate);
            Marker("Rune_" + elem, p, yaw);
        }

        Rune("Water", Ground(-24f, 4f), ShorePoint(180f, 1.2f));        // près du ponton ouest
        Rune("Fire", Ground(6.5f, -2.8f), new Vector3(4f, 0, -6f));      // près du chemin, au sud de la maison
        // Vent : sur le palier du chemin d'escaliers, côté vide, tournée vers la colline
        var path = HillPath();
        int li = Mathf.RoundToInt((LandingS0 + LandingS1) * 0.5f * (path.Count - 1));
        var lc = new Vector3(path[li].x, path[li].z, path[li].y);
        var outward = new Vector3(lc.x - HillC.x, 0, lc.z - HillC.z).normalized;
        var wp = lc + outward * (LandingHalfW - 0.55f);
        Rune("Wind", Ground(wp.x, wp.z), new Vector3(HillC.x, 0, HillC.z));
        // Terre : sur la plage, à l'entrée de la grotte, tournée vers le chemin qui descend de la maison
        Rune("Earth", Ground(CaveCorridor.xMin - 1.6f, CaveCorridor.yMax + 0.9f), new Vector3(14f, 0, 9.5f));
        // Blocs pivotants : replacés par BuildPuzzles devant le point de visée (dans la salle)
        var right = Vector3.Cross(Vector3.up, ToriiFwd);
        var view = ToriiPos - ToriiFwd * 2.1f;
        var blockM = Mat("EarthBlock", new Color(0.5f, 0.48f, 0.43f), 0.15f);
        for (int i = 0; i < 4; i++)
        {
            var p = view + right * (i - 1.5f) * 0.82f;
            var g = Prim(PrimitiveType.Cube, "Earth_Block_" + i, parent, new Vector3(p.x, CaveFloor + 0.4f, p.z), new Vector3(0, R(0, 4) * 90f, 0),
                Vector3.one * 0.75f, blockM);
            Marker("Earth_Block_" + i, g.transform.position, 0f);
        }
    }

    // =====================================================================
    // Nénuphars et lotus
    // =====================================================================
    static void Pond()
    {
        var parent = Group("Pond", root);
        var pad = Mat("LilyPad", new Color(0.25f, 0.45f, 0.18f), 0.4f);
        var lotusM = Mat("LotusClosed", new Color(0.95f, 0.75f, 0.8f), 0.3f);
        void Field(Vector3 c, Vector2 size, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var p = c + new Vector3(R(-size.x, size.x), 0.03f, R(-size.y, size.y));
                if (D(p.x, p.z) < 1.08f) continue;
                if (Mathf.Abs(p.z) < 1.8f && p.x < -29f && p.x > -45f) continue; // libère le ponton ouest
                float s = R(0.4f, 0.9f);
                Prim(PrimitiveType.Cylinder, "Pad", parent, p, new Vector3(0, R(0, 360), 0), new Vector3(s, 0.01f, s), pad);
            }
        }
        Field(ShorePoint(-150f, 1.25f), new Vector2(7f, 6f), 70);   // sud-ouest (premier plan de la référence)
        Field(ShorePoint(185f, 1.3f), new Vector2(6f, 7f), 50);     // autour du ponton ouest
        Field(ShorePoint(-25f, 1.25f), new Vector2(5f, 6f), 45);    // est

        // Sept lotus fermés au bout du ponton ouest, côté sud (énigme de l'Eau)
        var dock = ShorePoint(180f, 0.97f) + Vector3.left * 9f;
        for (int i = 0; i < 7; i++)
        {
            float a = Mathf.Lerp(-150f, -30f, i / 6f) * Mathf.Deg2Rad;
            // Arc aplati juste au sud du ponton : chaque lotus reste à portée de main depuis les planches
            var p = new Vector3(dock.x + Mathf.Cos(a) * 3.4f, 0.12f, dock.z + Mathf.Sin(a) * 1.1f - 1.9f);
            Prim(PrimitiveType.Cylinder, "LotusPad_" + i, parent, new Vector3(p.x, 0.03f, p.z), Vector3.zero, new Vector3(1f, 0.01f, 1f), pad);
            Prim(PrimitiveType.Sphere, "Lotus_" + i, parent, p, Vector3.zero, new Vector3(0.4f, 0.45f, 0.4f), lotusM);
            Marker("Water_Lotus_" + i, p, 0f);
        }
    }

    // =====================================================================
    // Décor lointain : falaises boisées (gauche), montagne enneigée (centre), collines (droite)
    // =====================================================================
    static void Backdrop()
    {
        var rock = Mat("CliffRock", new Color(0.45f, 0.42f, 0.36f), 0.1f);
        var forest = Mat("ForestFar", new Color(0.2f, 0.33f, 0.18f), 0.05f);
        var mount = Mat("Mountain", new Color(0.38f, 0.38f, 0.42f), 0.1f);
        var snow = Mat("Snow", new Color(0.93f, 0.94f, 0.97f), 0.4f);

        // Montagne type Fuji
        var mg = Group("Mountain", backdrop);
        MeshObj("Mountain_Body", mg, Cone("Mountain_Body", 380f, 250f, 0f, 1f, 0f, 7), MountainPos, mount);
        MeshObj("Mountain_Snow", mg, Cone("Mountain_Snow", 380f, 250f, 0f, 0.42f, 1.2f, 8), MountainPos, snow);
        Marker("Mountain_Peak", MountainPos + Vector3.up * 250f, 0f);

        // Falaises verticales coiffées de forêt (azimut ~20° depuis la caméra de référence)
        var cg = Group("Cliffs", backdrop);
        var cliffC = new Vector3(-70f, 0f, 330f);
        for (int i = 0; i < 9; i++)
        {
            var p = cliffC + new Vector3(R(-60f, 50f), 0f, R(-25f, 35f));
            float h = R(55f, 95f), w = R(22f, 40f);
            Prim(PrimitiveType.Cube, "Cliff_" + i, cg, p + Vector3.up * h / 2f, new Vector3(0, R(0, 90), 0), new Vector3(w, h, w * R(0.7f, 1.2f)), rock);
            Prim(PrimitiveType.Sphere, "CliffForest_" + i, cg, p + Vector3.up * h, Vector3.zero, new Vector3(w * 1.3f, w * 0.5f, w * 1.3f), forest);
        }

        // Collines boisées à droite
        var hg = Group("Hills", backdrop);
        for (int i = 0; i < 7; i++)
        {
            var p = new Vector3(250f, 0f, 270f) + new Vector3(R(-60f, 80f), 0f, R(-60f, 60f));
            float s = R(50f, 90f);
            Prim(PrimitiveType.Sphere, "Hill_" + i, hg, p, Vector3.zero, new Vector3(s * 1.4f, s * R(0.7f, 1.1f), s), forest);
        }

        // Rive boisée lointaine tout autour du lac (côté visible)
        var sg = Group("FarShore", backdrop);
        for (float az = -60f; az <= 110f; az += 6f)
        {
            float dist = R(300f, 380f);
            var p = new Vector3(Mathf.Sin(az * Mathf.Deg2Rad), 0f, Mathf.Cos(az * Mathf.Deg2Rad)) * dist;
            float s = R(35f, 60f);
            Prim(PrimitiveType.Sphere, "Shore_" + az, sg, p, Vector3.zero, new Vector3(s * 1.6f, s * R(0.35f, 0.6f), s), forest);
        }
        foreach (Transform t in backdrop.GetComponentsInChildren<Transform>())
        {
            var c = t.GetComponent<Collider>(); if (c) UnityEngine.Object.DestroyImmediate(c);
            t.gameObject.isStatic = true;
        }
    }

    // =====================================================================
    // Lumière dorée rasante et caméra de référence
    // =====================================================================
    static void LightAndCamera()
    {
        var sun = GameObject.Find("Sun");
        if (sun)
        {
            // Soleil bas venant de l'ouest-nord-ouest (arrière-gauche de la vue de référence)
            sun.transform.rotation = Quaternion.Euler(13f, 140f, 0f);
            var l = sun.GetComponent<Light>();
            l.color = new Color(1f, 0.78f, 0.52f);
            l.intensity = 1.8f;
            l.shadows = LightShadows.Soft;
        }
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 150f;
        RenderSettings.fogEndDistance = 1400f;
        RenderSettings.fogColor = new Color(0.74f, 0.79f, 0.84f);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.55f, 0.65f, 0.8f);
        RenderSettings.ambientEquatorColor = new Color(0.55f, 0.52f, 0.45f);
        RenderSettings.ambientGroundColor = new Color(0.2f, 0.22f, 0.18f);

        var cam = Camera.main;
        if (cam && cam.transform.parent == null) // ne pas déplacer la caméra du joueur (phase 3)
        {
            cam.transform.position = RefCamPos;
            cam.transform.LookAt(RefCamTarget);
            cam.fieldOfView = 55f;
            cam.farClipPlane = 3000f;
            cam.nearClipPlane = 0.1f;
        }
        Marker("RefCamera", RefCamPos, 0f).transform.LookAt(RefCamTarget);
    }

    // =====================================================================
    // Outils
    // =====================================================================
    static float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

    static Transform Group(string name, Transform parent)
    {
        var g = new GameObject(name).transform;
        g.SetParent(parent, false);
        return g;
    }

    static GameObject Marker(string name, Vector3 pos, float yaw)
    {
        var g = new GameObject(name);
        g.transform.SetParent(markers, false);
        g.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
        return g;
    }

    static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 euler, Vector3 scale, Material m)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(euler));
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = m;
        return go;
    }

    static GameObject LocalPrim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Material m)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = m;
        return go;
    }

    static GameObject MeshObj(string name, Transform parent, Mesh mesh, Vector3 pos, Material m)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = m;
        go.AddComponent<MeshCollider>().sharedMesh = mesh;
        return go;
    }

    static Material Mat(string name, Color c, float smooth)
    {
        if (mats.TryGetValue(name, out var cached)) return cached;
        string path = MatDir + "/M_" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", smooth);
        EditorUtility.SetDirty(m);
        mats[name] = m;
        return m;
    }

    static Mesh SaveMesh(Mesh m)
    {
        string path = MeshDir + "/" + m.name + ".asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing)
        {
            existing.Clear();
            EditorUtility.CopySerialized(m, existing);
            EditorUtility.SetDirty(existing);
            return existing;
        }
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    /// <summary>Toit à quatre pans (irimoya simplifié) avec débord : base w × d, hauteur h, faîtage.</summary>
    static Mesh HipRoof(string name, float w, float d, float h, float thickness)
    {
        float hw = w / 2f, hd = d / 2f, ridge = Mathf.Max(w - d, 0.5f) / 2f;
        Vector3 b0 = new Vector3(-hw, 0, -hd), b1 = new Vector3(hw, 0, -hd), b2 = new Vector3(hw, 0, hd), b3 = new Vector3(-hw, 0, hd);
        Vector3 r0 = new Vector3(-ridge, h, 0), r1 = new Vector3(ridge, h, 0);
        var v = new List<Vector3>(); var t = new List<int>();
        void Tri(Vector3 a, Vector3 b, Vector3 c) { int i = v.Count; v.Add(a); v.Add(b); v.Add(c); t.AddRange(new[] { i, i + 1, i + 2 }); }
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 e) { Tri(a, b, c); Tri(a, c, e); }
        Quad(b0, r0, r1, b1);           // pan sud
        Quad(b2, r1, r0, b3);           // pan nord
        Tri(b1, r1, b2);                // croupe est
        Tri(b3, r0, b0);                // croupe ouest
        var dn = Vector3.down * thickness;
        Quad(b0 + dn, b1 + dn, b2 + dn, b3 + dn); // dessous
        Quad(b0, b1, b1 + dn, b0 + dn); Quad(b1, b2, b2 + dn, b1 + dn); Quad(b2, b3, b3 + dn, b2 + dn); Quad(b3, b0, b0 + dn, b3 + dn);
        var m = new Mesh { name = name };
        m.SetVertices(v); m.SetTriangles(t, 0);
        m.RecalculateNormals(); m.RecalculateBounds();
        return SaveMesh(m);
    }

    /// <summary>Montagne conique bruitée ; rStart..rEnd en fraction du rayon (pour la calotte neigeuse).</summary>
    static Mesh Cone(string name, float radius, float height, float rStart, float rEnd, float lift, int seed)
    {
        const int seg = 64, rings = 24;
        var v = new List<Vector3>(); var t = new List<int>();
        for (int r = 0; r <= rings; r++)
        {
            float f = Mathf.Lerp(rStart, rEnd, r / (float)rings);
            for (int s = 0; s <= seg; s++)
            {
                float a = s / (float)seg * Mathf.PI * 2f;
                float n = Mathf.PerlinNoise(Mathf.Cos(a) * 2f + 5f, Mathf.Sin(a) * 2f + f * 6f);
                float ridges = 0.06f * Mathf.Sin(a * 13f + f * 4f) * f;
                float rr = radius * f * (1f + 0.12f * (n - 0.5f) + ridges);
                // Profil concave type stratovolcan, plateau sommital étroit
                float y = height * Mathf.Pow(1f - Mathf.Clamp01(f), 1.6f) + lift;
                if (f < 0.04f) y = height * Mathf.Pow(1f - 0.04f, 1.6f) + lift;
                // Bord de la calotte neigeuse irrégulier
                if (lift > 0f && r == rings) y -= 18f * Mathf.PerlinNoise(a * 3f + seed, 1f);
                v.Add(new Vector3(Mathf.Cos(a) * rr, y, Mathf.Sin(a) * rr));
            }
        }
        for (int r = 0; r < rings; r++)
            for (int s = 0; s < seg; s++)
            {
                int a = r * (seg + 1) + s, b = a + 1, c = a + seg + 1, d = c + 1;
                t.AddRange(new[] { a, b, c, b, d, c });
            }
        var m = new Mesh { name = name };
        m.SetVertices(v); m.SetTriangles(t, 0);
        m.RecalculateNormals(); m.RecalculateBounds();
        return SaveMesh(m);
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }
}
