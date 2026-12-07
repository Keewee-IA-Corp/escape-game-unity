// Phase 4, étape E — Éléments rapprochés détaillés (régénérable). À lancer après DressBackdrop :
//   unity command script run --file AgentScripts/DressProps.cs --entry DressProps.All --timeout 600
// Maison (poteaux, poutres, panneaux, toits courbes), torii, lanternes Kasuga, runes, nénuphars, lotus,
// pierres du chemin. Les colliders du blockout sont conservés ; seuls les visuels sont remplacés.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Random = System.Random;

public static class DressProps
{
    const string GenDir = "Assets/_Project/Art/Generated";
    const string PHMat = "Assets/_Project/Art/Materials/PolyHaven";
    const string Bank = GenDir + "/Props_Meshes.asset";

    // Dimensions de la maison (identiques à BuildIsland)
    static readonly Vector3 HouseC = new Vector3(0f, 0f, 6f);
    const float HouseW = 9f, HouseD = 7f, PadH = 3.5f;
    // Maison haute et porte de lune (mêmes valeurs dans BuildHouse : collisions)
    public const float WallH = 3.8f, MoonPost = 1.9f, MoonR = 1.55f, MoonCy = 1.45f;

    static Random rng;
    static Mesh bank;
    static Material wood, woodLight, plaster, roofTiles, soffit, shoji, lacquer, black, stone, mossy, slate, lily, lotus, windowDark;

    public static string All()
    {
        rng = new Random(5);
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/Island.unity", OpenSceneMode.Single);
        AssetDatabase.DeleteAsset(Bank);
        bank = new Mesh { name = "Props_Meshes" }; plankCache.Clear();
        AssetDatabase.CreateAsset(bank, Bank);
        LoadMaterials();

        var old = GameObject.Find("Dressing/Props"); if (old) UnityEngine.Object.DestroyImmediate(old);
        var props = new GameObject("Props").transform;
        props.SetParent(GameObject.Find("Dressing").transform, false);

        House(props);
        Torii(props);
        Lanterns();
        Runes();
        Pond();
        GardenPond(props);
        PathStones();
        Pontoons(props);

        // Optimisation : fusion des petits objets statiques par matériau (moins d'appels de rendu)
        int merged = 0;
        merged += Combine(GameObject.Find("Dressing/Props/House").transform);
        // Buissons Holotna : pas de fusion (le vent du shader dépend de la position locale de chaque buisson)
        merged += Combine(GameObject.Find("Island_Blockout/Pond").transform, t => t.name.StartsWith("Pad") || t.name.StartsWith("LotusPad"));
        merged += Combine(GameObject.Find("Island_Blockout/Path").transform);
        merged += Combine(GameObject.Find("Island_Blockout/Rocks").transform);
        merged += Combine(GameObject.Find("Island_Blockout/Docks").transform);
        var toriiG = GameObject.Find("Dressing/Props/Torii"); if (toriiG) merged += Combine(toriiG.transform);
        // Végétation basse Holotna : pas de fusion (LODGroup et vent du shader, calculé dans l espace de chaque objet)
        foreach (Transform l in GameObject.Find("Island_Blockout/Lanterns").transform) merged += Combine(l.Find("Model"));

        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        return $"maison, torii, lanternes, runes, nénuphars, lotus, étang du Vent, pierres du chemin ; {merged} rendus fusionnés";
    }

    // =====================================================================
    // Matériaux
    // =====================================================================
    static void LoadMaterials()
    {
        Material G(string n) => AssetDatabase.LoadAssetAtPath<Material>(GenDir + "/" + n + ".mat");
        wood = G("M_WoodDark"); woodLight = G("M_WoodFloor"); plaster = G("M_Plaster"); roofTiles = G("M_Roof");
        lacquer = G("M_ToriiLacquer"); black = G("M_ToriiBlack"); stone = G("M_LanternStone"); mossy = G("M_LanternMossy");
        slate = G("M_RunePlate");
        soffit = Variant("M_Soffit", wood, new Color(0.3f, 0.2f, 0.14f));
        shoji = ShojiMaterial();
        windowDark = Flat("M_WindowDark", new Color(0.05f, 0.04f, 0.03f), 0.1f);
        lily = Flat("M_LilyPad", new Color(0.2f, 0.36f, 0.13f), 0.65f);
        lotus = Flat("M_LotusBud", new Color(0.97f, 0.72f, 0.78f), 0.3f);
    }

    static Material Variant(string name, Material src, Color tint)
    {
        string path = GenDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(src); AssetDatabase.CreateAsset(m, path); } else m.CopyPropertiesFromMaterial(src);
        m.SetColor("_BaseColor", tint); EditorUtility.SetDirty(m); return m;
    }

    static Material Flat(string name, Color c, float smooth)
    {
        string path = GenDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.enableInstancing = true;
        EditorUtility.SetDirty(m); return m;
    }

    /// <summary>Papier de shōji (blanc cassé, léger grain) avec quadrillage de baguettes en bois, généré par code.</summary>
    static Material ShojiMaterial()
    {
        string tPath = GenDir + "/T_Shoji.png";
        if (!System.IO.File.Exists(tPath))
        {
            const int N = 512;
            var px = new Color32[N * N];
            var tr = new Random(2);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float grain = 0.94f + 0.04f * Mathf.PerlinNoise(x * 0.08f, y * 0.5f) + 0.02f * (float)tr.NextDouble();
                    var c = new Color(0.96f * grain, 0.93f * grain, 0.84f * grain);
                    // Baguettes : 3 colonnes × 6 rangées, cadre épais
                    int cx = x % (N / 3), cy = y % (N / 6);
                    bool frame = x < 22 || x > N - 23 || y < 22 || y > N - 23;
                    bool bar = cx < 5 || cx > N / 3 - 5 || cy < 4 || cy > N / 6 - 4;
                    if (frame || bar) c = new Color(0.36f, 0.24f, 0.15f) * (0.9f + 0.1f * Mathf.PerlinNoise(x * 0.3f, y * 0.02f));
                    px[y * N + x] = c;
                }
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true);
            tex.SetPixels32(px); tex.Apply();
            System.IO.File.WriteAllBytes(tPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(tPath);
        }
        string path = GenDir + "/M_ShojiPaper.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(tPath);
        m.SetTexture("_BaseMap", t); m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", 0.1f);
        // Lueur chaude derrière le papier
        // (RealtimeEmissive : avec None, la revalidation URP retire _EMISSION et la lueur disparaît du build)
        m.EnableKeyword("_EMISSION"); m.SetTexture("_EmissionMap", t); m.SetColor("_EmissionColor", new Color(0.07f, 0.05f, 0.025f));
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(m);
        return m;
    }

    // =====================================================================
    // Maison
    // =====================================================================
    static void House(Transform props)
    {
        var bh = GameObject.Find("Island_Blockout/House").transform;
        // On masque le blockout (sauf la porte, qui porte l'interaction, et le plancher/rambardes déjà texturés)
        foreach (var r in bh.GetComponentsInChildren<MeshRenderer>())
            if (r.name is "Walls" or "Walls_Upper" or "Roof_Lower" or "Roof_Upper" or "Annex_Roof") r.enabled = false;

        var g = new GameObject("House").transform; g.SetParent(props, false);
        float floorTop = PadH + 0.75f, wallH = WallH, top = floorTop + wallH;
        float hw = HouseW / 2f, hd = HouseD / 2f;

        // Pierres de fondation sous les pilotis
        for (int ix = -2; ix <= 2; ix++)
            for (int iz = -1; iz <= 1; iz++)
            {
                var p = HouseC + new Vector3(ix * (HouseW + 2f) / 4f, PadH - 0.05f, iz * (HouseD + 2f) / 2f);
                Obj("Foundation", g, Stone("FoundationStone", 0.32f, 0.22f, 9), p, mossy, Quaternion.Euler(0, R(0, 360), 0));
            }

        // Poteaux du corps principal
        int nx = 5, nz = 4;
        var postsX = Enumerable.Range(0, nx + 1).Select(i => -hw + i * HouseW / nx).ToArray();
        var postsZ = Enumerable.Range(0, nz + 1).Select(i => -hd + i * HouseD / nz).ToArray();
        // Façade : deux poteaux plus larges encadrent la porte de lune (±1,9 m) ; travées étroites à claire-voie de part et d'autre
        var frontX = new[] { -hw, -hw + HouseW / nx, -MoonPost, MoonPost, hw - HouseW / nx, hw };
        foreach (var x in frontX) Box("Post", g, HouseC + new Vector3(x, floorTop + wallH / 2f, -hd), new Vector3(Mathf.Abs(x) == MoonPost ? 0.26f : 0.22f, wallH, 0.22f), wood);
        foreach (var x in postsX) Box("Post", g, HouseC + new Vector3(x, floorTop + wallH / 2f, hd), new Vector3(0.22f, wallH, 0.22f), wood);
        foreach (var z in postsZ) foreach (var x in new[] { -hw, hw }) Box("Post", g, HouseC + new Vector3(x, floorTop + wallH / 2f, z), new Vector3(0.22f, wallH, 0.22f), wood);

        // Poutres horizontales (seuil, nageshi, sablière)
        foreach (var y in new[] { floorTop + 0.08f, floorTop + wallH * 0.66f, top - 0.1f })
        {
            // Poutres plus épaisses et plus saillantes (bandes de bois bien marquées sur l'enduit)
            if (y < top - 0.5f)   // seuil et nageshi de façade : interrompus par la porte de lune
                foreach (var sg in new[] { -1f, 1f })
                    Box("Beam", g, HouseC + new Vector3(sg * (MoonPost + (hw + 0.15f - MoonPost) / 2f), y, -hd - 0.03f), new Vector3(hw + 0.15f - MoonPost, 0.2f, 0.22f), wood);
            else Box("Beam", g, HouseC + new Vector3(0, y, -hd - 0.03f), new Vector3(HouseW + 0.3f, 0.2f, 0.22f), wood);
            Box("Beam", g, HouseC + new Vector3(0, y, hd + 0.03f), new Vector3(HouseW + 0.3f, 0.2f, 0.22f), wood);
            Box("Beam", g, HouseC + new Vector3(-hw - 0.03f, y, 0), new Vector3(0.22f, 0.2f, HouseD + 0.3f), wood);
            Box("Beam", g, HouseC + new Vector3(hw + 0.03f, y, 0), new Vector3(0.22f, 0.2f, HouseD + 0.3f), wood);
        }

        // Panneaux : bas en planches, haut en enduit ; shōji en façade (sauf la porte centrale, gérée à part)
        void Bays(float[] posts, bool alongX, float fixedCoord, bool front)
        {
            for (int i = 0; i < posts.Length - 1; i++)
            {
                float a = posts[i], b = posts[i + 1], mid = (a + b) / 2f, w = (b - a) - 0.22f;
                bool doorBay = front && alongX && Mathf.Abs(mid) < 1.0f;
                if (doorBay) continue;
                Vector3 C(float y) => alongX ? HouseC + new Vector3(mid, y, fixedCoord) : HouseC + new Vector3(fixedCoord, y, mid);
                Vector3 S(float h) => alongX ? new Vector3(w, h, 0.07f) : new Vector3(0.07f, h, w);
                float lowH = 0.85f, midY = floorTop + wallH * 0.66f;
                Box("Panel_Low", g, C(floorTop + 0.16f + lowH / 2f), S(lowH), wood);
                if (front || (!alongX && i % 2 == 1))
                    Box("Shoji", g, C((floorTop + 0.16f + lowH + midY) / 2f), S(midY - floorTop - 0.16f - lowH - 0.08f), shoji);
                else
                {
                    Box("Panel_Plaster", g, C((floorTop + 0.16f + lowH + midY) / 2f), S(midY - floorTop - 0.16f - lowH - 0.08f), plaster);
                    // Salissure : dégradé plus sombre sur les 30 cm du bas de l'enduit, des deux côtés du panneau
                    float y0 = floorTop + 0.16f + lowH + 0.04f;
                    var nrm = alongX ? Vector3.forward : Vector3.right;
                    foreach (var sg in new[] { -1f, 1f }) Grime(g, C(y0) + nrm * sg * 0.037f, nrm * sg, w, 0.3f);
                }
                Box("Panel_High", g, C((midY + top - 0.1f) / 2f), S(top - midY - 0.26f), plaster);
                // Montant de bois au milieu de l'enduit haut (rythme des bandes de bois)
                Box("Stud", g, C((midY + top - 0.1f) / 2f), alongX ? new Vector3(0.09f, top - midY - 0.26f, 0.1f) : new Vector3(0.1f, top - midY - 0.26f, 0.09f), wood);
            }
        }
        Bays(frontX, true, -hd - 0.01f, true);
        Bays(postsX, true, hd + 0.01f, false);
        Bays(postsZ, false, -hw - 0.01f, false);
        Bays(postsZ, false, hw + 0.01f, false);
        // Porte de lune (référence HouseInterior) : mur d'enduit percé d'un grand cercle cerclé de bois, seuil plat au sol
        Obj("MoonGate", g, MoonWallMesh(MoonPost - 0.12f, wallH - 0.12f, MoonCy, MoonR, 0.1f), HouseC + new Vector3(0, floorTop, -hd - 0.01f), new[] { plaster, wood });
        foreach (var sg in new[] { -1f, 1f }) foreach (var n in new[] { Vector3.back, Vector3.forward })
            Grime(g, HouseC + new Vector3(sg * (MoonPost - 0.42f), floorTop + 0.02f, -hd - 0.01f + n.z * 0.056f), n, 0.6f, 0.35f);

        // Porte principale : le blockout (avec son Interactable) reçoit le matériau shōji
        var door = bh.Find("MainDoor_Shoji");
        door.GetComponent<MeshRenderer>().sharedMaterial = shoji;

        // Poteaux de l'engawa qui portent l'avant-toit
        float ex = hw + 1.1f, ez = hd + 1.1f;
        foreach (var x in new[] { -ex, -ex / 2f, 0f, ex / 2f, ex })
            foreach (var z in new[] { -ez, ez })
                if (!(x == 0f && z < 0f))   // pas de poteau devant la porte principale
                Box("EngawaPost", g, HouseC + new Vector3(x, floorTop + (wallH + 0.2f) / 2f, z), new Vector3(0.16f, wallH + 0.2f, 0.16f), wood);
        foreach (var z in new[] { -ez / 2f, 0f, ez / 2f })
            foreach (var x in new[] { -ex, ex })
                Box("EngawaPost", g, HouseC + new Vector3(x, floorTop + (wallH + 0.2f) / 2f, z), new Vector3(0.16f, wallH + 0.2f, 0.16f), wood);

        // Toits courbes à rives relevées
        float roof1 = top + 0.1f;
        Obj("Roof_Lower", g, CurvedRoof("Roof_Lower", HouseW + 4.4f, HouseD + 4.4f, 1.9f, 0.55f), HouseC + Vector3.up * roof1, new[] { roofTiles, soffit });
        // Étage
        float upW = HouseW * 0.55f, upD = HouseD * 0.6f;
        Box("Upper_Walls", g, HouseC + Vector3.up * (roof1 + 1.15f), new Vector3(upW, 1.5f, upD), plaster);
        foreach (var x in new[] { -upW / 2f, 0f, upW / 2f }) foreach (var z in new[] { -upD / 2f, upD / 2f })
            Box("Upper_Post", g, HouseC + new Vector3(x, roof1 + 1.15f, z), new Vector3(0.18f, 1.5f, 0.18f), wood);
        Box("Upper_Beam", g, HouseC + Vector3.up * (roof1 + 1.85f), new Vector3(upW + 0.2f, 0.16f, upD + 0.2f), wood);
        // Étage : montants serrés et lisse à mi-hauteur (colombages), salissure au bas de l'enduit
        for (float x = -upW / 2f + 0.8f; x < upW / 2f - 0.4f; x += 0.8f)
            foreach (var z in new[] { -upD / 2f - 0.02f, upD / 2f + 0.02f })
                Box("Upper_Stud", g, HouseC + new Vector3(x, roof1 + 1.15f, z), new Vector3(0.09f, 1.5f, 0.06f), wood);
        for (float z = -upD / 2f + 0.8f; z < upD / 2f - 0.4f; z += 0.8f)
            foreach (var x in new[] { -upW / 2f - 0.02f, upW / 2f + 0.02f })
                Box("Upper_Stud", g, HouseC + new Vector3(x, roof1 + 1.15f, z), new Vector3(0.06f, 1.5f, 0.09f), wood);
        Box("Upper_Rail", g, HouseC + Vector3.up * (roof1 + 1.2f), new Vector3(upW + 0.06f, 0.09f, upD + 0.06f), wood);
        foreach (var (pos, n, len) in new[] { (new Vector3(0, 0, -upD / 2f - 0.002f), Vector3.back, upW), (new Vector3(0, 0, upD / 2f + 0.002f), Vector3.forward, upW),
                                              (new Vector3(-upW / 2f - 0.002f, 0, 0), Vector3.left, upD), (new Vector3(upW / 2f + 0.002f, 0, 0), Vector3.right, upD) })
            Grime(g, HouseC + pos + Vector3.up * (roof1 + 0.4f), n, len, 0.3f);
        Obj("Roof_Upper", g, CurvedRoof("Roof_Upper", upW + 3.2f, upD + 3.2f, 2.0f, 0.5f), HouseC + Vector3.up * (roof1 + 1.9f), new[] { roofTiles, soffit });
        RidgeTiles(g, "Roof_Upper", HouseC + Vector3.up * (roof1 + 1.9f), upW + 3.2f, upD + 3.2f, 2.0f, 0.5f);

        // Escalier de planches à la place de la rampe du ponton ouest (la rampe garde sa collision)
        var ramp = GameObject.Find("Island_Blockout/Docks/Dock_West_Ramp");
        if (ramp)
        {
            var rr = ramp.GetComponent<MeshRenderer>(); rr.enabled = false;
            var tr = ramp.transform; float len = tr.localScale.z, wdt = tr.localScale.x;
            var dirUp = -tr.forward; if (dirUp.y < 0) dirUp = -dirUp;            // vers le haut de la rampe
            var bottom = tr.position - dirUp * len / 2f;
            float rise = dirUp.y * len, run = new Vector2(dirUp.x, dirUp.z).magnitude * len;
            int steps = Mathf.Max(3, Mathf.RoundToInt(rise / 0.19f));
            var flat = new Vector3(dirUp.x, 0, dirUp.z).normalized;
            var stairs = new GameObject("Dock_Stairs").transform; stairs.SetParent(g, false);
            PlankStairs(stairs, bottom, flat, wdt, Enumerable.Range(0, steps).Select(i => (run * i / steps, run / steps, rise * (i + 1) / steps)).ToList(), 0f, false);
        }
        // Escalier de la maison : planches des pontons à la place des blocs de pierre (les blocs gardent la collision)
        var houseSteps = bh.Cast<Transform>().Where(t => t.name.StartsWith("Step_")).OrderBy(t => t.position.z).ToList();
        if (houseSteps.Count > 0)
        {
            foreach (var t in houseSteps) t.GetComponent<MeshRenderer>().enabled = false;
            float w = houseSteps[0].localScale.x, d = houseSteps[0].localScale.z;
            var front = houseSteps[0].position - Vector3.forward * d / 2f;
            float baseH = houseSteps[0].position.y - houseSteps[0].localScale.y / 2f + 0.3f;   // sol (les blocs sont enfoncés de 0,3 m)
            var list = houseSteps.Select((t, i) => (i * d, d, t.position.y + t.localScale.y / 2f - baseH)).ToList();   // hauteurs relatives au sol
            var hs = new GameObject("House_Stairs").transform; hs.SetParent(g, false);
            PlankStairs(hs, new Vector3(front.x, baseH, front.z), Vector3.forward, w + 0.1f, list, -0.05f, true);
            // Deux lanternes de papier (andon) de part et d'autre du pied de l'escalier : guident le regard vers la porte
            var andon = new GameObject("Andon").transform; andon.SetParent(props, false);
            foreach (var sg in new[] { -1f, 1f })
                Andon(andon, new Vector3(front.x + sg * (w / 2f + 0.55f), baseH - 0.03f, front.z + 0.25f));
        }

        // Toit de la dépendance
        var annex = bh.Find("Annex");
        Obj("Annex_Roof", g, CurvedRoof("Annex_Roof", 4f, 3.8f, 1.1f, 0.3f), annex.position + Vector3.up * 1.2f, new[] { roofTiles, soffit });
        RidgeTiles(g, "Annex_Roof", annex.position + Vector3.up * 1.2f, 4f, 3.8f, 1.1f, 0.3f);
        // Abri du ponton ouest
        var shelter = GameObject.Find("Island_Blockout/Docks/Shelter_Roof");
        if (shelter)
        {
            shelter.GetComponent<MeshRenderer>().enabled = false;
            Obj("Shelter_Roof", g, CurvedRoof("Shelter_Roof", 3.8f, 3.4f, 0.95f, 0.3f), shelter.transform.position, new[] { roofTiles, soffit });
        }
    }

    // ---------------------------------------------------------------- détails de la maison (recommandations)
    static Material grimeMat, oniMat, andonMat;

    /// <summary>Salissure : bande transparente (dégradé brun, plus sombre en bas, irrégulière) posée devant un enduit.</summary>
    static void Grime(Transform parent, Vector3 bottomCenter, Vector3 normal, float width, float height)
    {
        if (grimeMat == null)
        {
            string tPath = GenDir + "/T_WallGrime.png";
            const int W = 128, H = 32;
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float fy = y / (float)(H - 1);
                    float n = Mathf.PerlinNoise(x * 0.09f, y * 0.25f) * 0.6f + Mathf.PerlinNoise(x * 0.4f + 9f, y * 0.6f) * 0.4f;
                    // coulures : quelques traînées qui montent plus haut
                    float streak = Mathf.Pow(Mathf.PerlinNoise(x * 0.35f + 3f, 1.7f), 3f) * 0.6f;
                    float a = Mathf.Clamp01((1f - fy) * (1f - fy) * (0.55f + 0.5f * n) + streak * (1f - fy));
                    px[y * W + x] = new Color32(58, 46, 34, (byte)(Mathf.Clamp01(a * 0.75f) * 255));
                }
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, true); tex.SetPixels32(px); tex.Apply();
            System.IO.File.WriteAllBytes(tPath, tex.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(tPath);
            var ti = (TextureImporter)AssetImporter.GetAtPath(tPath); ti.alphaIsTransparency = true; ti.wrapModeV = TextureWrapMode.Clamp; ti.wrapModeU = TextureWrapMode.Repeat; ti.SaveAndReimport();
            string path = GenDir + "/M_WallGrime.mat";
            grimeMat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (grimeMat == null) { grimeMat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(grimeMat, path); }
            grimeMat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tPath)); grimeMat.SetColor("_BaseColor", Color.white);
            grimeMat.SetFloat("_Surface", 1f); grimeMat.SetFloat("_Blend", 0f); grimeMat.SetFloat("_BlendModePreserveSpecular", 0f);
            grimeMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); grimeMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            grimeMat.SetFloat("_ZWrite", 0f); grimeMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); grimeMat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            grimeMat.SetFloat("_Smoothness", 0f); grimeMat.SetFloat("_EnvironmentReflections", 0f); grimeMat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            grimeMat.SetOverrideTag("RenderType", "Transparent"); grimeMat.renderQueue = (int)RenderQueue.Transparent - 60;
            EditorUtility.SetDirty(grimeMat);
        }
        var right = Vector3.Cross(Vector3.up, normal).normalized;
        float hw = width / 2f;
        var v = new[] { bottomCenter - right * hw, bottomCenter + right * hw, bottomCenter + right * hw + Vector3.up * height, bottomCenter - right * hw + Vector3.up * height };
        float u1 = width / 1.2f;
        var m = new Mesh { name = $"Grime_{width:F2}" };
        m.SetVertices(v.Select(p => p - bottomCenter).ToList());
        m.SetUVs(0, new List<Vector2> { new Vector2(0, 0), new Vector2(u1, 0), new Vector2(u1, 1), new Vector2(0, 1) });
        // face tournée vers la normale
        bool ccw = Vector3.Dot(Vector3.Cross(v[1] - v[0], v[2] - v[0]), normal) > 0f;
        m.SetTriangles(ccw ? new[] { 0, 2, 1, 0, 3, 2 } : new[] { 0, 1, 2, 0, 2, 3 }, 0);
        m.RecalculateNormals(); m.RecalculateBounds();
        AssetDatabase.AddObjectToAsset(m, bank);
        var go = Obj("Grime", parent, m, bottomCenter, grimeMat, Quaternion.identity);
        go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    /// <summary>
    /// Faîtage en tuiles rondes (kawara) et arêtiers qui suivent les quatre coins relevés du toit, avec un onigawara
    /// (tuile d'about décorative) à chaque bout du faîtage : silhouette plus nette. Même géométrie que CurvedRoof.
    /// </summary>
    static void RidgeTiles(Transform parent, string name, Vector3 roofPos, float w, float d, float h, float curl)
    {
        if (oniMat == null) oniMat = Flat("M_Onigawara", new Color(0.2f, 0.21f, 0.23f), 0.35f);
        float hw = w / 2f, hd = d / 2f, ridge = Mathf.Max(w - d, 0.6f) / 2f;
        var tubes = new List<(List<Vector3> pts, float r)>();
        // Faîtage (au-dessus de la boîte de faîtage de CurvedRoof, sommet à h + 0,25)
        tubes.Add((new List<Vector3> { new Vector3(-ridge - 0.32f, h + 0.27f, 0), new Vector3(ridge + 0.32f, h + 0.27f, 0) }, 0.14f));
        // Arêtiers : du coin d'égout jusqu'au bout du faîtage
        foreach (var (A, RA) in new[] { (new Vector3(-hw, 0, -hd), new Vector3(-ridge, h, 0)), (new Vector3(hw, 0, -hd), new Vector3(ridge, h, 0)),
                                        (new Vector3(hw, 0, hd), new Vector3(ridge, h, 0)), (new Vector3(-hw, 0, hd), new Vector3(-ridge, h, 0)) })
        {
            var pts = new List<Vector3>();
            for (int k = 0; k <= 12; k++)
            {
                float fs = k / 12f;
                var p = Vector3.Lerp(A, RA, fs);
                p.y = h * Mathf.Pow(fs, 1.35f) + curl * Mathf.Pow(1f - fs, 2f) + 0.07f;
                pts.Add(p);
            }
            tubes.Add((pts, 0.1f));
        }
        var v = new List<Vector3>(); var t = new List<int>();
        foreach (var (pts, r) in tubes) Tube(v, t, pts, r);
        // Onigawara : plaque verticale à sommet arrondi, un peu penchée vers l'extérieur, à chaque bout du faîtage
        foreach (float sg in new[] { -1f, 1f })
            Onigawara(v, t, new Vector3(sg * (ridge + 0.36f), h + 0.12f, 0), sg);
        var m = new Mesh { name = name + "_Ridge" }; m.SetVertices(v); m.SetTriangles(t, 0);
        m.RecalculateNormals(); m.RecalculateBounds();
        AssetDatabase.AddObjectToAsset(m, bank);
        Obj(name + "_Ridge", parent, m, roofPos, oniMat, Quaternion.identity);
    }

    /// <summary>Tube à anneaux (rangée de tuiles rondes qui se chevauchent) le long d'une polyligne.</summary>
    static void Tube(List<Vector3> v, List<int> t, List<Vector3> pts, float r)
    {
        const int Sides = 10;
        float total = 0; for (int i = 1; i < pts.Count; i++) total += Vector3.Distance(pts[i - 1], pts[i]);
        int rings = Mathf.Max(2, Mathf.CeilToInt(total / 0.08f));
        Vector3 At(float s, out Vector3 tan)
        {
            for (int i = 1; i < pts.Count; i++)
            {
                float L = Vector3.Distance(pts[i - 1], pts[i]);
                if (s <= L || i == pts.Count - 1) { tan = (pts[i] - pts[i - 1]).normalized; return Vector3.Lerp(pts[i - 1], pts[i], Mathf.Clamp01(s / L)); }
                s -= L;
            }
            tan = Vector3.right; return pts[pts.Count - 1];
        }
        int o = v.Count;
        for (int k = 0; k <= rings; k++)
        {
            float s = total * k / rings;
            var c = At(s, out var tan);
            var side = Vector3.Cross(Vector3.up, tan); if (side.sqrMagnitude < 1e-4f) side = Vector3.forward; side.Normalize();
            var up = Vector3.Cross(tan, side).normalized;
            float band = (s % 0.32f) / 0.32f;                       // une tuile tous les 32 cm : bord épais puis s'affine
            float rr = r * (1.12f - 0.14f * band);
            for (int q = 0; q < Sides; q++)
            {
                float a = q / (float)Sides * Mathf.PI * 2f;
                v.Add(c + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * rr);
            }
        }
        for (int k = 0; k < rings; k++)
            for (int q = 0; q < Sides; q++)
            {
                int a = o + k * Sides + q, b = o + k * Sides + (q + 1) % Sides, c = a + Sides, d = b + Sides;
                t.AddRange(new[] { a, b, c, b, d, c });
            }
        // Bouchons
        foreach (var (k, flip) in new[] { (0, true), (rings, false) })
        {
            int center = v.Count; Vector3 sum = Vector3.zero;
            for (int q = 0; q < Sides; q++) sum += v[o + k * Sides + q];
            v.Add(sum / Sides);
            for (int q = 0; q < Sides; q++)
            {
                int a = o + k * Sides + q, b = o + k * Sides + (q + 1) % Sides;
                if (flip) t.AddRange(new[] { center, b, a }); else t.AddRange(new[] { center, a, b });
            }
        }
    }

    /// <summary>Onigawara stylisé : plaque épaisse (0,12 m) au contour en arc, rebord saillant, penchée de 12° vers l'extérieur.</summary>
    static void Onigawara(List<Vector3> v, List<int> t, Vector3 pos, float sg)
    {
        var outline = new List<Vector2>();   // contour dans le plan (z, y), dans le sens trigonométrique
        const float W = 0.32f, Hb = 0.22f, R = 0.32f;
        outline.Add(new Vector2(-W, 0)); outline.Add(new Vector2(W, 0)); outline.Add(new Vector2(W, Hb));
        for (int k = 1; k < 12; k++) { float a = k / 12f * Mathf.PI; outline.Add(new Vector2(Mathf.Cos(a) * W, Hb + Mathf.Sin(a) * R)); }
        outline.Add(new Vector2(-W, Hb));
        var rot = Quaternion.Euler(0, 0, -sg * 12f);
        foreach (var (th, scale) in new[] { (0.12f, 1f), (0.05f, 1.12f) })   // corps puis rebord un peu plus grand et plus fin
        {
            int o = v.Count, n = outline.Count;
            foreach (var x in new[] { -th / 2f, th / 2f })
                foreach (var q in outline) v.Add(pos + rot * new Vector3(x + sg * (scale > 1f ? 0.07f : 0f), q.y * scale, q.x * scale));
            // faces avant / arrière (éventail depuis le premier point : contour convexe)
            for (int k = 1; k < n - 1; k++) { t.AddRange(new[] { o, o + k, o + k + 1 }); t.AddRange(new[] { o + n, o + n + k + 1, o + n + k }); }
            for (int k = 0; k < n; k++)
            {
                int a = o + k, b = o + (k + 1) % n, c = a + n, d = b + n;
                t.AddRange(new[] { a, c, b, b, c, d });
            }
        }
    }

    /// <summary>Andon : lanterne de papier carrée sur quatre pieds de bois, petit chapeau ; lueur chaude des fenêtres.</summary>
    static void Andon(Transform parent, Vector3 groundPos)
    {
        if (andonMat == null)
        {
            string path = GenDir + "/M_AndonPaper.mat";
            andonMat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (andonMat == null) { andonMat = new Material(shoji); AssetDatabase.CreateAsset(andonMat, path); } else andonMat.CopyPropertiesFromMaterial(shoji);
            andonMat.EnableKeyword("_EMISSION");
            andonMat.SetColor("_EmissionColor", new Color(1.0f, 0.66f, 0.3f) * 1.25f);
            andonMat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(andonMat);
        }
        var ter = Terrain.activeTerrain;
        if (ter != null) groundPos.y = Mathf.Max(groundPos.y - 0.25f, ter.SampleHeight(groundPos) + ter.transform.position.y - 0.03f);
        var a = new GameObject("Andon_Lantern").transform; a.SetParent(parent, false); a.position = groundPos;
        const float Leg = 0.38f, B = 0.3f, PH = 0.44f;
        foreach (var x in new[] { -B / 2f, B / 2f }) foreach (var z in new[] { -B / 2f, B / 2f })
            LocalBox("Leg", a, new Vector3(x, (Leg + PH) / 2f, z), new Vector3(0.035f, Leg + PH, 0.035f), wood);
        LocalBox("Shelf", a, new Vector3(0, Leg, 0), new Vector3(B + 0.04f, 0.03f, B + 0.04f), wood);
        LocalBox("Paper", a, new Vector3(0, Leg + PH / 2f + 0.015f, 0), new Vector3(B - 0.02f, PH - 0.03f, B - 0.02f), andonMat);
        LocalBox("Frame", a, new Vector3(0, Leg + PH, 0), new Vector3(B + 0.05f, 0.03f, B + 0.05f), wood);
        LocalBox("Cap", a, new Vector3(0, Leg + PH + 0.05f, 0), new Vector3(B * 0.55f, 0.06f, B * 0.55f), wood);
        foreach (var r in a.GetComponentsInChildren<MeshRenderer>()) if (r.sharedMaterial == andonMat) r.shadowCastingMode = ShadowCastingMode.Off;
        var lg = new GameObject("AndonLight"); lg.transform.SetParent(a, false); lg.transform.localPosition = new Vector3(0, Leg + PH / 2f, 0);
        var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.72f, 0.42f);
        l.range = 3.2f; l.intensity = 1.1f; l.shadows = LightShadows.None;
    }

    /// <summary>
    /// Toit à quatre pans courbe : pentes légèrement concaves, coins relevés (style japonais),
    /// UV alignées sur les rangées de tuiles, sous-face en bois (2e sous-maillage).
    /// </summary>
    static Mesh CurvedRoof(string name, float w, float d, float h, float curl)
    {
        float hw = w / 2f, hd = d / 2f, ridge = Mathf.Max(w - d, 0.6f) / 2f;
        const int NU = 16, NS = 8;
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var top = new List<int>(); var under = new List<int>();
        // Les 4 pans : ligne d'égout (A→B) et ligne de faîtage (RA→RB)
        var planes = new[]
        {
            (new Vector3(-hw, 0, -hd), new Vector3(hw, 0, -hd), new Vector3(-ridge, h, 0), new Vector3(ridge, h, 0)),
            (new Vector3(hw, 0, hd), new Vector3(-hw, 0, hd), new Vector3(ridge, h, 0), new Vector3(-ridge, h, 0)),
            (new Vector3(hw, 0, -hd), new Vector3(hw, 0, hd), new Vector3(ridge, h, 0), new Vector3(ridge, h, 0)),
            (new Vector3(-hw, 0, hd), new Vector3(-hw, 0, -hd), new Vector3(-ridge, h, 0), new Vector3(-ridge, h, 0)),
        };
        foreach (var (A, B, RA, RB) in planes)
        {
            float eaveLen = Vector3.Distance(A, B);
            for (int pass = 0; pass < 2; pass++)
            {
                int i0 = v.Count;
                for (int s = 0; s <= NS; s++)
                    for (int u = 0; u <= NU; u++)
                    {
                        float fu = u / (float)NU, fs = s / (float)NS;
                        var eave = Vector3.Lerp(A, B, fu);
                        var rid = Vector3.Lerp(RA, RB, fu);
                        var p = Vector3.Lerp(eave, rid, fs);
                        p.y = h * Mathf.Pow(fs, 1.35f);                                   // pente concave
                        float corner = Mathf.Pow(Mathf.Abs(fu * 2f - 1f), 3f);
                        p.y += curl * corner * Mathf.Pow(1f - fs, 2f);                    // coins relevés
                        if (pass == 1) p.y -= 0.18f;                                       // épaisseur : sous-face
                        v.Add(p);
                        float slopeLen = Vector3.Distance(eave, rid);
                        uv.Add(new Vector2(fu * eaveLen / 2.2f, fs * slopeLen / 2.2f));
                    }
                var list = pass == 0 ? top : under;
                for (int s = 0; s < NS; s++)
                    for (int u = 0; u < NU; u++)
                    {
                        int a = i0 + s * (NU + 1) + u, b = a + 1, c = a + NU + 1, e = c + 1;
                        if (pass == 0) list.AddRange(new[] { a, c, b, b, c, e });
                        else list.AddRange(new[] { a, b, c, b, e, c });
                    }
            }
        }
        // Faîtage
        int r0 = v.Count;
        var ridgeBox = new[] { new Vector3(-ridge - 0.3f, h - 0.05f, -0.2f), new Vector3(ridge + 0.3f, h - 0.05f, -0.2f), new Vector3(ridge + 0.3f, h + 0.25f, 0), new Vector3(-ridge - 0.3f, h + 0.25f, 0),
                                   new Vector3(-ridge - 0.3f, h - 0.05f, 0.2f), new Vector3(ridge + 0.3f, h - 0.05f, 0.2f) };
        v.AddRange(ridgeBox); for (int i = 0; i < 6; i++) uv.Add(new Vector2(ridgeBox[i].x / 2.2f, ridgeBox[i].y));
        top.AddRange(new[] { r0, r0 + 3, r0 + 2, r0, r0 + 2, r0 + 1, r0 + 4, r0 + 5, r0 + 2, r0 + 4, r0 + 2, r0 + 3 });

        var m = new Mesh { name = name };
        m.SetVertices(v); m.SetUVs(0, uv);
        m.subMeshCount = 2; m.SetTriangles(top, 0); m.SetTriangles(under, 1);
        m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
        AssetDatabase.AddObjectToAsset(m, bank);
        return m;
    }

    // =====================================================================
    // Torii
    // =====================================================================
    static void Torii(Transform props)
    {
        var bt = GameObject.Find("Island_Blockout/Torii").transform;
        var pillars = new List<Transform>();
        foreach (Transform c in bt) { c.GetComponent<MeshRenderer>().enabled = false; if (c.name == "Pillar") pillars.Add(c); }
        if (pillars.Count < 2) return;   // plus de torii dans la grotte (stèle du sudoku)
        var a = pillars[0].position; var b = pillars[1].position;
        float k = pillars[0].localScale.y / 1.7f;                    // petit torii du sanctuaire de la grotte (échelle du blockout)
        var center = (a + b) / 2f; center.y = a.y - 1.7f * k;      // pied des poteaux
        var right = (b - a).normalized; var fwd = Vector3.Cross(right, Vector3.up);
        var rot = Quaternion.LookRotation(fwd, Vector3.up);
        var g = new GameObject("Torii").transform; g.SetParent(props, false);
        g.SetPositionAndRotation(center, rot);
        g.localScale = Vector3.one * k;
        float half = Vector3.Distance(a, b) / 2f / k;

        foreach (var s in new[] { -1f, 1f })
        {
            // Poteaux légèrement inclinés vers l'intérieur, effilés
            var post = Obj("Hashira", g, Lathe("Hashira", 14, 6, t => 3.4f * t, (an, t) => 0.17f - 0.03f * t, 1f), Vector3.zero, lacquer, Quaternion.identity);
            post.transform.localPosition = new Vector3(s * half, 0f, 0f);
            post.transform.localRotation = Quaternion.Euler(0f, 0f, -s * 2f);
            // Socles noirs (kamebara)
            var foot = Obj("Kamebara", g, Lathe("Kamebara", 14, 3, t => 0.25f * t, (an, t) => 0.24f - 0.05f * t, 1f), Vector3.zero, black, Quaternion.identity);
            foot.transform.localPosition = new Vector3(s * half, -0.02f, 0f);
        }
        LocalBox("Nuki", g, new Vector3(0, 2.6f, 0), new Vector3(half * 2f + 0.9f, 0.18f, 0.14f), lacquer);
        LocalBox("Gakuzuka", g, new Vector3(0, 3.05f, 0), new Vector3(0.18f, 0.75f, 0.12f), lacquer);
        var kasagi = Obj("Kasagi", g, CurvedBeam("Kasagi", half * 2f + 1.6f, 0.26f, 0.34f, 0.22f), Vector3.zero, lacquer, Quaternion.identity);
        kasagi.transform.localPosition = new Vector3(0, 3.35f, 0); kasagi.transform.localRotation = Quaternion.identity;
        var shimaki = Obj("Shimaki", g, CurvedBeam("Shimaki", half * 2f + 2.0f, 0.14f, 0.4f, 0.28f), Vector3.zero, black, Quaternion.identity);
        shimaki.transform.localPosition = new Vector3(0, 3.6f, 0); shimaki.transform.localRotation = Quaternion.identity;
    }

    /// <summary>Poutre dont les extrémités se relèvent (kasagi).</summary>
    static Mesh CurvedBeam(string name, float len, float hgt, float depth, float lift)
    {
        const int N = 24;
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        for (int i = 0; i <= N; i++)
        {
            float f = i / (float)N, x = (f - 0.5f) * len, y = lift * Mathf.Pow(Mathf.Abs(f * 2f - 1f), 2.2f);
            float hh = hgt * (1f + 0.25f * Mathf.Abs(f * 2f - 1f));
            v.Add(new Vector3(x, y, -depth / 2)); v.Add(new Vector3(x, y + hh, -depth / 2)); v.Add(new Vector3(x, y + hh, depth / 2)); v.Add(new Vector3(x, y, depth / 2));
            for (int k = 0; k < 4; k++) uv.Add(new Vector2(x / 2f, k * 0.25f));
        }
        for (int i = 0; i < N; i++)
            for (int k = 0; k < 4; k++)
            {
                int a = i * 4 + k, b = i * 4 + (k + 1) % 4, c = a + 4, d = b + 4;
                t.AddRange(new[] { a, b, c, b, d, c });
            }
        // Bouts
        t.AddRange(new[] { 0, 2, 1, 0, 3, 2 });
        int e = N * 4; t.AddRange(new[] { e, e + 1, e + 2, e, e + 2, e + 3 });
        var m = new Mesh { name = name };
        m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
        m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
        AssetDatabase.AddObjectToAsset(m, bank);
        return m;
    }

    // =====================================================================
    // Lanternes de pierre (style Kasuga, hexagonales)
    // =====================================================================
    static void Lanterns()
    {
        var parts = new (string name, Mesh mesh, float y)[]
        {
            ("Kiso", Lathe("Kiso", 6, 2, t => 0.2f * t, (a, t) => 0.4f - 0.08f * t, 0.6f), 0f),
            ("Sao", Lathe("Sao", 10, 4, t => 0.72f * t, (a, t) => 0.12f + (Mathf.Abs(t - 0.5f) < 0.06f ? 0.03f : 0f), 0.6f), 0.2f),
            ("Chudai", Lathe("Chudai", 6, 2, t => 0.16f * t, (a, t) => 0.22f + 0.14f * t, 0.6f), 0.9f),
            ("Hibukuro", Lathe("Hibukuro", 6, 2, t => 0.36f * t, (a, t) => 0.22f, 0.6f), 1.06f),
            ("Kasa", Lathe("Kasa", 6, 5, t => 0.26f * t + (t < 0.2f ? 0.05f * (1 - t / 0.2f) : 0f), (a, t) => Mathf.Lerp(0.5f, 0.06f, Mathf.Pow(t, 0.7f)), 0.6f), 1.42f),
            ("Hoju", Lathe("Hoju", 10, 6, t => 0.2f * t, (a, t) => 0.09f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, t * 1.15f)) + 0.01f, 0.6f), 1.66f),
        };
        var lanterns = GameObject.Find("Island_Blockout/Lanterns").transform;
        foreach (Transform l in lanterns)
        {
            Material m = l.name == "Lantern_Moss" ? mossy : stone;
            foreach (Transform c in l) c.GetComponent<MeshRenderer>().enabled = false;
            var model = new GameObject("Model").transform; model.SetParent(l, false);
            foreach (var p in parts)
            {
                var go = new GameObject(p.name); go.transform.SetParent(model, false);
                go.transform.localPosition = new Vector3(0, p.y, 0);
                go.AddComponent<MeshFilter>().sharedMesh = p.mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = m;
            }
            // Ouvertures sombres du foyer (deux faces opposées) : elles s'allumeront en phase 6
            foreach (var yaw in new[] { 0f, 180f })
            {
                var w = GameObject.CreatePrimitive(PrimitiveType.Quad); UnityEngine.Object.DestroyImmediate(w.GetComponent<Collider>());
                w.name = "FireWindow"; w.transform.SetParent(model, false);
                w.transform.localRotation = Quaternion.Euler(0, yaw + 30f, 0);
                w.transform.localPosition = w.transform.localRotation * new Vector3(0, 0, -0.19f) + new Vector3(0, 1.25f, 0);
                w.transform.localScale = new Vector3(0.16f, 0.22f, 1f);
                w.GetComponent<MeshRenderer>().sharedMaterial = windowDark;
            }
        }
    }

    // =====================================================================
    // Pierres runiques : monolithes irréguliers
    // =====================================================================
    static void Runes()
    {
        var runes = GameObject.Find("Island_Blockout/Runes").transform;
        int i = 0;
        foreach (Transform r in runes)
        {
            var mono = r.Find("Monolith"); if (mono == null) continue;
            mono.GetComponent<MeshRenderer>().enabled = false;
            float seed = i++ * 13.1f;
            var mesh = Lathe("Monolith_" + i, 9, 10, t => 2.35f * t,
                (a, t) => (0.52f - 0.12f * t) * (0.85f + 0.3f * Mathf.PerlinNoise(Mathf.Cos(a) + seed, Mathf.Sin(a) + t * 3f)) * (t > 0.92f ? Mathf.Sqrt((1f - t) / 0.08f) * 0.6f + 0.4f : 1f), 0.8f);
            var go = Obj("Monolith", r, mesh, r.position + Vector3.down * 0.15f, AssetDatabase.LoadAssetAtPath<Material>(GenDir + "/M_RuneStone.mat"), r.rotation);
            go.transform.localScale = new Vector3(1f, 1f, 0.62f);
            // Plaque gravée posée sur la face avant
            var plate = r.Find("KanjiPlate");
            plate.localPosition = new Vector3(0, 1.35f, 0.31f);
            plate.GetComponent<MeshRenderer>().sharedMaterial = slate;
        }
    }

    // =====================================================================
    // Nénuphars et lotus
    // =====================================================================
    static void Pond()
    {
        var padMesh = LilyPad();
        var budMesh = Lathe("LotusBud", 10, 8, t => 0.42f * t,
            (a, t) => 0.17f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, 0.15f + t * 0.92f)) * (1f + 0.12f * Mathf.Abs(Mathf.Sin(a * 3f))), 0.3f);
        var pond = GameObject.Find("Island_Blockout/Pond").transform;
        foreach (Transform t in pond)
        {
            var mf = t.GetComponent<MeshFilter>(); var mr = t.GetComponent<MeshRenderer>();
            if (t.name.StartsWith("Pad") || t.name.StartsWith("LotusPad"))
            {
                mf.sharedMesh = padMesh; mr.sharedMaterial = lily;
                t.localScale = new Vector3(t.localScale.x, 1f, t.localScale.z);
                t.position = new Vector3(t.position.x, 0.025f, t.position.z);
                var c = t.GetComponent<Collider>(); if (c) UnityEngine.Object.DestroyImmediate(c);
            }
            else if (t.name.StartsWith("Lotus_"))
            {
                // Le lotus garde sa collision (il sera interactif) ; on remplace seulement le visuel
                mr.enabled = false;
                var bud = Obj("Bud", t, budMesh, t.position + Vector3.down * 0.1f, lotus, Quaternion.identity);
                bud.transform.localScale = new Vector3(1f / t.localScale.x, 1f / t.localScale.y, 1f / t.localScale.z);
            }
        }
    }

    // =====================================================================
    // Étang du Vent : sous les lumières flottantes, bordé de petites pierres ; dans le coin nord, un tas de
    // rochers d'où sort une petite cascade ; quelques nénuphars et deux boutons de lotus.
    // Le bassin est creusé dans le relief (BuildIsland.H) ; repère « Island_Blockout/GardenPond » :
    // position = centre au niveau de l'eau, échelle = (rayon x, profondeur, rayon z).
    // =====================================================================
    static void GardenPond(Transform props)
    {
        var gp = GameObject.Find("Island_Blockout/GardenPond").transform;
        var terrain = UnityEngine.Object.FindAnyObjectByType<Terrain>();
        float G(float x, float z) => terrain.SampleHeight(new Vector3(x, 0, z)) + terrain.transform.position.y;
        float Rf(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        var c = gp.position; float rx = gp.localScale.x, rz = gp.localScale.z, level = c.y;
        Vector3 Rim(float deg, float k) { float a = deg * Mathf.Deg2Rad; return new Vector3(c.x + Mathf.Cos(a) * rx * k, 0, c.z + Mathf.Sin(a) * rz * k); }
        var parent = new GameObject("GardenPond").transform; parent.SetParent(props, false);

        // --- Eau : disque elliptique, matériau du lac un peu plus sombre (bassin peu profond) ---
        var src = AssetDatabase.LoadAssetAtPath<Material>(GenDir + "/M_Water.mat");
        string wPath = GenDir + "/M_PondWater.mat";
        var wm = AssetDatabase.LoadAssetAtPath<Material>(wPath);
        if (wm == null) { wm = new Material(src); AssetDatabase.CreateAsset(wm, wPath); } else wm.CopyPropertiesFromMaterial(src);
        wm.SetFloat("_DepthDistance", 0.45f);
        wm.SetFloat("_NormalTiling", 2.5f);
        wm.SetFloat("_NormalStrength", 0.3f);
        wm.SetColor("_ShallowColor", new Color(0.17f, 0.3f, 0.27f, 0.72f));
        EditorUtility.SetDirty(wm);
        const int N = 40;
        var v = new List<Vector3> { Vector3.zero }; var tri = new List<int>();
        for (int i = 0; i < N; i++) { float a = i * Mathf.PI * 2f / N; v.Add(new Vector3(Mathf.Cos(a) * rx * 1.06f, 0, Mathf.Sin(a) * rz * 1.06f)); }
        for (int i = 0; i < N; i++) tri.AddRange(new[] { 0, 1 + (i + 1) % N, 1 + i });
        var wmesh = new Mesh { name = "GardenPond_Water" };
        wmesh.SetVertices(v); wmesh.SetTriangles(tri, 0); wmesh.RecalculateNormals(); wmesh.RecalculateBounds();
        AssetDatabase.AddObjectToAsset(wmesh, bank);
        var water = Obj("Water", parent, wmesh, c, wm, Quaternion.identity);
        var wr = water.GetComponent<MeshRenderer>();
        wr.shadowCastingMode = ShadowCastingMode.Off; wr.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;

        // --- Pierres du bord (rochers Holotna réduits, sans collision : on peut marcher dessus) ---
        var rockMats = new[] { "Rock01A", "Rock01B", "Rock01C" }.Select(n => KiriNoShima.EditorTools.HolotnaVegetation.Mat("M_H_" + n, n)).ToArray();
        Dictionary<string, Material> Remap() { var m = rockMats[rng.Next(rockMats.Length)]; return new Dictionary<string, Material> { { "Rock01A", m }, { "Rock01B", m }, { "Rock01C", m } }; }
        GameObject Stone(string name, Vector3 p, float s, float sy, bool shadows)
            => KiriNoShima.EditorTools.HolotnaVegetation.Place("Rock01", parent, name, p, Rf(0, 360), new Vector3(s * Rf(0.9f, 1.2f), s * sy, s * Rf(0.9f, 1.2f)), Remap(), castShadows: shadows);
        var topMk = GameObject.Find("Island_Blockout/Hill/FallTop").transform.position;
        float FallDeg = Mathf.Atan2((topMk.z - c.z) / rz, (topMk.x - c.x) / rx) * Mathf.Rad2Deg;   // la cascade arrive côté colline
        int stones = 0;
        for (float deg = 0; deg < 360f; deg += Rf(13f, 19f))
        {
            if (Mathf.Abs(Mathf.DeltaAngle(deg, FallDeg)) < 26f) continue;
            var p = Rim(deg + Rf(-3f, 3f), Rf(1.04f, 1.14f));
            float s = Rf(0.065f, 0.11f), sy = Rf(0.55f, 0.8f);
            p.y = G(p.x, p.z) - s * sy * 2.2f;
            Stone("EdgeStone", p, s, sy, false); stones++;
            if (rng.NextDouble() < 0.35)   // petite pierre accolée, un peu en retrait
            {
                var q = Rim(deg + Rf(4f, 8f), Rf(1.16f, 1.26f)); float s2 = s * Rf(0.5f, 0.7f);
                q.y = G(q.x, q.z) - s2 * 0.6f * 2.2f;
                Stone("EdgeStone", q, s2, 0.6f, false); stones++;
            }
        }

        // --- Cascade : depuis le bord du plateau de la colline (repère FallTop), elle dévale le flanc jusqu'au bassin ---
        var top = GameObject.Find("Island_Blockout/Hill/FallTop").transform.position;
        var inward = (new Vector3(c.x, 0, c.z) - new Vector3(top.x, 0, top.z)).normalized;   // de la colline vers le bassin
        var across = Vector3.Cross(Vector3.up, inward);
        var entry = Rim(Mathf.Atan2(-inward.z * rx, -inward.x * rz) * Mathf.Rad2Deg, 0.75f);  // dans l'eau, côté colline
        var lip = top - inward * 0.35f; lip.y = G(lip.x, lip.z) + 0.04f;
        float run = Vector3.Distance(new Vector3(lip.x, 0, lip.z), new Vector3(entry.x, 0, entry.z));
        const int Seg = 40;
        var rv = new List<Vector3>(); var ruv = new List<Vector2>(); var rt = new List<int>();
        float acc = 0f; Vector3 prevP = lip;
        for (int i = 0; i <= Seg; i++)
        {
            float k = i / (float)Seg;
            var p = lip + inward * run * k;
            p.y = Mathf.Max(G(p.x, p.z) + Mathf.Lerp(0.06f, 0.1f, k), level + 0.005f);
            if (i == Seg) p.y = level - 0.02f;
            acc += Vector3.Distance(p, prevP); prevP = p;
            float w = Mathf.Lerp(0.28f, 0.55f, k) * (1f + 0.15f * Mathf.Sin(k * 17f));
            rv.Add(p - across * w - c); rv.Add(p + across * w - c);
            ruv.Add(new Vector2(0, acc)); ruv.Add(new Vector2(1, acc));
            if (i < Seg) { int b0 = i * 2; rt.AddRange(new[] { b0, b0 + 2, b0 + 1, b0 + 1, b0 + 2, b0 + 3 }); }
        }
        float drop = acc / 1.4f;
        // Rochers le long de la chute (des deux côtés, de plus en plus gros vers le bas)
        for (int i = 1; i < 12; i++)
        {
            float k = i / 12f;
            foreach (float sgn in new[] { -1f, 1f })
            {
                if (rng.NextDouble() < 0.3) continue;
                var p = lip + inward * run * k + across * sgn * Rf(0.65f, 0.95f) * Mathf.Lerp(1f, 1.5f, k);
                float s = Rf(0.07f, 0.12f) * Mathf.Lerp(0.8f, 1.5f, k);
                p.y = G(p.x, p.z) - s * 0.8f;
                Stone("FallRock", p, s, Rf(0.6f, 0.9f), true);
            }
        }
        Stone("FallLip", lip - inward * 0.2f + Vector3.down * 0.2f, 0.12f, 0.5f, true);
        // v normalisé (0 en haut, 1 en bas) attendu par le shader pour l'écume : on remet à l'échelle
        for (int i = 0; i < ruv.Count; i++) ruv[i] = new Vector2(ruv[i].x, ruv[i].y / acc);
        var fmesh = new Mesh { name = "GardenPond_Fall" };
        fmesh.SetVertices(rv); fmesh.SetUVs(0, ruv); fmesh.SetTriangles(rt, 0); fmesh.RecalculateNormals(); fmesh.RecalculateBounds();
        AssetDatabase.AddObjectToAsset(fmesh, bank);
        string fPath = GenDir + "/M_Waterfall.mat";
        var fm = AssetDatabase.LoadAssetAtPath<Material>(fPath);
        if (fm == null) { fm = new Material(Shader.Find("KiriNoShima/Waterfall")); AssetDatabase.CreateAsset(fm, fPath); }
        fm.shader = Shader.Find("KiriNoShima/Waterfall");
        fm.SetTexture("_NoiseTex", AssetDatabase.LoadAssetAtPath<Texture2D>(GenDir + "/T_FogNoise.png"));
        EditorUtility.SetDirty(fm);
        var fall = Obj("Waterfall", parent, fmesh, c, fm, Quaternion.identity);
        fall.isStatic = false;
        fall.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        fall.AddComponent<KiriNoShima.World.Waterfall>();

        // Écume au pied de la chute : petites gouttes claires qui rebondissent
        var foot = entry; foot.y = level + 0.02f;
        var fx = new GameObject("Splash"); fx.transform.SetParent(fall.transform, false);
        fx.transform.SetPositionAndRotation(foot, Quaternion.Euler(-90f, 0, 0));
        var ps = fx.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true; main.playOnAwake = true; main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.1f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.1f);
        main.startColor = new Color(0.9f, 0.96f, 1f, 0.55f);
        main.gravityModifier = 0.6f; main.maxParticles = 60; main.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = ps.emission; em.rateOverTime = 40f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 35f; sh.radius = 0.15f;
        var col = ps.colorOverLifetime; col.enabled = true;
        var grad = new Gradient(); grad.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
        col.color = grad;
        var pr = fx.GetComponent<ParticleSystemRenderer>();
        var dot = AssetDatabase.LoadAssetAtPath<Material>(GenDir + "/M_SoftDot.mat");
        pr.sharedMaterial = dot != null ? dot : new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        pr.shadowCastingMode = ShadowCastingMode.Off;

        // --- Nénuphars et boutons de lotus (à l'écart de la chute) ---
        var padMesh = LilyPad();
        var budMesh = Lathe("PondLotusBud", 10, 8, t => 0.42f * t,
            (a, t) => 0.17f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, 0.15f + t * 0.92f)) * (1f + 0.12f * Mathf.Abs(Mathf.Sin(a * 3f))), 0.3f);
        var placed = new List<Vector3>();
        int pads = 0;
        for (int tries = 0; pads < 7 && tries < 400; tries++)
        {
            float a = Rf(0, 360), k = Mathf.Sqrt(Rf(0.05f, 0.62f));
            var p = Rim(a, k); p.y = level + 0.012f;
            if (Vector3.Distance(new Vector3(p.x, 0, p.z), new Vector3(foot.x, 0, foot.z)) < 0.9f) continue;
            float s = Rf(0.45f, 0.8f);
            if (placed.Any(q => Vector3.Distance(q, p) < s * 0.5f + 0.3f)) continue;
            placed.Add(p);
            var pad = Obj("PondPad", parent, padMesh, p, lily, Quaternion.Euler(0, Rf(0, 360), 0));
            pad.transform.localScale = new Vector3(s, 1f, s);
            pad.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            if (pads == 1 || pads == 4)
                Obj("PondLotus", parent, budMesh, p + Vector3.down * 0.02f, lotus, Quaternion.Euler(0, Rf(0, 360), 0)).transform.localScale = Vector3.one * Rf(0.55f, 0.7f);
            pads++;
        }
        Debug.Log($"[DressProps] bassin de la cascade : {stones} pierres, {pads} nénuphars, cascade de {acc:F1} m");
    }

    static Mesh LilyPad()
    {
        const int N = 24;
        var v = new List<Vector3> { Vector3.zero }; var uv = new List<Vector2> { new Vector2(0.5f, 0.5f) }; var t = new List<int>();
        for (int i = 0; i <= N; i++)
        {
            float a = Mathf.Lerp(0.25f, Mathf.PI * 2f - 0.25f, i / (float)N);   // encoche en V
            v.Add(new Vector3(Mathf.Cos(a) * 0.5f, 0.01f * Mathf.Sin(a * 5f), Mathf.Sin(a) * 0.5f));
            uv.Add(new Vector2(0.5f + Mathf.Cos(a) * 0.5f, 0.5f + Mathf.Sin(a) * 0.5f));
        }
        for (int i = 1; i <= N; i++) t.AddRange(new[] { 0, i + 1, i });
        var m = new Mesh { name = "LilyPad" };
        m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
        m.RecalculateNormals(); m.RecalculateBounds();
        AssetDatabase.AddObjectToAsset(m, bank);
        return m;
    }

    // =====================================================================
    // Pierres plates du chemin
    // =====================================================================
    static void PathStones()
    {
        var variants = Enumerable.Range(0, 4).Select(i => Stone("PathStone_" + i, 0.5f, 0.09f, 11)).ToArray();
        var mat = AssetDatabase.LoadAssetAtPath<Material>(GenDir + "/M_PathStone.mat");
        foreach (Transform s in GameObject.Find("Island_Blockout/Path").transform)
        {
            var mr = s.GetComponent<MeshRenderer>(); mr.enabled = false;
            var go = Obj("Stone", s, variants[rng.Next(variants.Length)], s.position + Vector3.down * 0.03f, mat, s.rotation);
            var ls = s.localScale;
            go.transform.localScale = new Vector3(1f, 1f / ls.y, 1f) * 1f;
            go.transform.localScale = new Vector3(1f, 1f / ls.y, 1f);
        }
    }


    /// <summary>
    /// Fusionne les MeshRenderer statiques d'un groupe, par matériau (et par sous-maillage).
    /// Les objets qui portent d'autres composants (collision, interaction) gardent leur GameObject ;
    /// seuls leurs MeshFilter/MeshRenderer sont retirés. Renvoie le nombre de rendus fusionnés.
    /// </summary>
    // =====================================================================
    // Pontons : modèle « BridgePontoon » du pack Bridges Pack (MaxiBrut), posé en segments le long de chaque ponton
    // du blockout. Les planches du blockout restent pour la collision (surface de marche nette), sans rendu.
    // =====================================================================
    static void Pontoons(Transform props)
    {
        const string PrefabPath = "Assets/MaxiBrut/BridgesPack/Prefabs/BridgePontoon.prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null) { Debug.LogWarning("[DressProps] BridgePontoon introuvable"); return; }
        var mat = AssetDatabase.LoadAssetAtPath<Material>(GenDir + "/M_BridgePontoon.mat");
        var g = new GameObject("Pontoons").transform; g.SetParent(props, false);
        var docks = GameObject.Find("Island_Blockout/Docks").transform;
        foreach (Transform t in docks)
            if (t.name.StartsWith("Dock_") && t.name != "Dock_West_Ramp" || t.name == "Post")
                { var r = t.GetComponent<MeshRenderer>(); if (r) r.enabled = false; }
        // Mesures du modèle (repère du prefab) : longueur selon x, largeur selon z, dessus du tablier
        var probe = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        var vis = probe.GetComponentsInChildren<MeshRenderer>().First(r => !r.name.EndsWith("_collider"));
        var vb = vis.bounds; var col = probe.GetComponentsInChildren<MeshFilter>().First(f => f.name.EndsWith("_collider")).GetComponent<Renderer>().bounds;
        float L = vb.size.x, W = vb.size.z, top = col.max.y; Vector3 mid = new Vector3(vb.center.x, 0, vb.center.z);
        UnityEngine.Object.DestroyImmediate(probe);
        int n = 0;
        foreach (Transform t in docks)
        {
            if (!t.name.StartsWith("Dock_") || t.name == "Dock_West_Ramp") continue;
            // Le long du plus grand côté de la planche du blockout
            var s = t.localScale; bool alongX = s.x >= s.z;
            float len = alongX ? s.x : s.z, wid = alongX ? s.z : s.x;
            var axis = alongX ? t.right : t.forward; axis.y = 0; axis.Normalize();
            float deckTop = t.position.y + s.y / 2f;
            float sz = wid / W, sy = sz;
            int lanes = wid / W > 2f ? 2 : 1;                         // plate-forme carrée : deux pontons côte à côte
            if (lanes == 2) { sz = wid / 2f / W; sy = sz; }
            int segs = Mathf.Max(1, Mathf.RoundToInt(len / (L * sz)));
            float sx = len / segs / L;
            var side = Vector3.Cross(Vector3.up, axis);
            for (int lane = 0; lane < lanes; lane++)
                for (int k = 0; k < segs; k++)
                {
                    var c = t.position + axis * ((k + 0.5f) / segs - 0.5f) * len + side * (lanes == 2 ? (lane - 0.5f) * wid / 2f : 0f);
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, g);
                    go.name = "Pontoon_" + t.name.Substring(5) + "_" + n++;
                    var rot = Quaternion.FromToRotation(Vector3.right, axis);
                    var sc = new Vector3(sx, sy, sz);
                    go.transform.SetPositionAndRotation(Vector3.zero, rot);
                    go.transform.localScale = sc;
                    // centre du modèle sur le centre du segment, dessus du tablier au niveau du blockout
                    var off = rot * Vector3.Scale(sc, mid);
                    go.transform.position = new Vector3(c.x, deckTop - top * sy, c.z) - new Vector3(off.x, 0, off.z);
                    foreach (var cc in go.GetComponentsInChildren<Collider>()) UnityEngine.Object.DestroyImmediate(cc);
                    foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
                    {
                        if (r.name.EndsWith("_collider")) { r.enabled = false; continue; }
                        if (mat != null) r.sharedMaterial = mat;
                    }
                    go.isStatic = true; foreach (Transform ch in go.transform) ch.gameObject.isStatic = true;
                }
        }
        Debug.Log($"[DressProps] pontons : {n} segments BridgePontoon");
    }

    static int Combine(Transform group, Func<Transform, bool> filter = null)
    {
        var byMat = new Dictionary<Material, List<CombineInstance>>();
        var done = new List<MeshRenderer>();
        foreach (var mr in group.GetComponentsInChildren<MeshRenderer>())
        {
            if (!mr.enabled) continue;
            if (filter != null && !filter(mr.transform)) continue;
            var mf = mr.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
            var mats = mr.sharedMaterials;
            for (int sm = 0; sm < mf.sharedMesh.subMeshCount && sm < mats.Length; sm++)
            {
                if (!byMat.TryGetValue(mats[sm], out var list)) byMat[mats[sm]] = list = new List<CombineInstance>();
                list.Add(new CombineInstance { mesh = mf.sharedMesh, subMeshIndex = sm, transform = group.worldToLocalMatrix * mr.transform.localToWorldMatrix });
            }
            done.Add(mr);
        }
        if (done.Count < 2) return 0;
        foreach (var kv in byMat)
        {
            var m = new Mesh { name = group.name + "_" + kv.Key.name, indexFormat = IndexFormat.UInt32 };
            m.CombineMeshes(kv.Value.ToArray(), true, true);
            m.RecalculateBounds();
            AssetDatabase.AddObjectToAsset(m, bank);
            var go = new GameObject("Combined_" + kv.Key.name);
            go.transform.SetParent(group, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = kv.Key;
            go.isStatic = true;
        }
        foreach (var mr in done)
        {
            var go = mr.gameObject;
            var mf = go.GetComponent<MeshFilter>();
            bool onlyVisual = go.GetComponents<Component>().Length == 3 && go.transform.childCount == 0; // Transform + MF + MR
            if (onlyVisual) UnityEngine.Object.DestroyImmediate(go);
            else { UnityEngine.Object.DestroyImmediate(mr); if (mf) UnityEngine.Object.DestroyImmediate(mf); }
        }
        return done.Count;
    }

    // =====================================================================
    // Outils
    // =====================================================================
    /// <summary>Pierre aplatie, contour irrégulier (pour fondations et pas japonais).</summary>
    static Mesh Stone(string name, float radius, float height, int sides)
    {
        float seed = R(0, 50);
        return Lathe(name, sides, 4, t => height * t,
            (a, t) => radius * (0.8f + 0.3f * Mathf.PerlinNoise(Mathf.Cos(a) * 1.5f + seed, Mathf.Sin(a) * 1.5f)) * (t > 0.6f ? Mathf.Lerp(1f, 0.75f, (t - 0.6f) / 0.4f) : 1f), 0.8f);
    }

    /// <summary>Maillage de révolution fermé (fond et sommet), UV en mètres.</summary>
    static Mesh Lathe(string name, int seg, int rings, Func<float, float> height, Func<float, float, float> radius, float tile)
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        for (int r = 0; r <= rings; r++)
        {
            float t = r / (float)rings;
            for (int s = 0; s <= seg; s++)
            {
                float a = s / (float)seg * Mathf.PI * 2f + Mathf.PI / seg;
                float rr = radius(a, t);
                v.Add(new Vector3(Mathf.Cos(a) * rr, height(t), Mathf.Sin(a) * rr));
                uv.Add(new Vector2(s / (float)seg * 6.28f * rr / tile, height(t) / tile));
            }
        }
        for (int r = 0; r < rings; r++)
            for (int s = 0; s < seg; s++)
            {
                int a = r * (seg + 1) + s, b = a + 1, c = a + seg + 1, d = c + 1;
                tri.AddRange(new[] { a, c, b, b, c, d });
            }
        // Couvercles
        foreach (var (ring, up) in new[] { (0, false), (rings, true) })
        {
            int center = v.Count; float y = height(ring / (float)rings);
            v.Add(new Vector3(0, y, 0)); uv.Add(Vector2.zero);
            for (int s = 0; s < seg; s++)
            {
                int a = ring * (seg + 1) + s, b = a + 1;
                if (up) tri.AddRange(new[] { center, b, a }); else tri.AddRange(new[] { center, a, b });
            }
        }
        var m = new Mesh { name = name };
        m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
        m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
        AssetDatabase.AddObjectToAsset(m, bank);
        return m;
    }

    static GameObject Obj(string name, Transform parent, Mesh mesh, Vector3 pos, Material mat, Quaternion rot) =>
        Obj(name, parent, mesh, pos, new[] { mat }, rot);

    static GameObject Obj(string name, Transform parent, Mesh mesh, Vector3 pos, Material[] mats, Quaternion? rot = null)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, true);
        go.transform.SetPositionAndRotation(pos, rot ?? Quaternion.identity);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterials = mats;
        go.isStatic = true;
        return go;
    }

    static readonly Dictionary<string, Mesh> boxCache = new Dictionary<string, Mesh>();

    /// <summary>Boîte aux UV en mètres (texture de 1,8 m), sans collision.</summary>
    /// <summary>
    /// Escalier de planches (texture des pontons du Bridges Pack) : chaque marche = deux planches biseautées posées en
    /// travers, une contremarche en planche, deux limons en planches de chant. steps : (début le long de dir, profondeur, dessus),
    /// hauteurs relatives à start (groundY : sol, relatif aussi).
    /// </summary>
    static void PlankStairs(Transform parent, Vector3 start, Vector3 dir, float width, List<(float at, float depth, float top)> steps, float groundY, bool risers)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(GenDir + "/M_BridgePontoon.mat");
        var rng = new System.Random(parent.name.GetHashCode());
        float Rn(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        var rot = Quaternion.LookRotation(dir); var right = rot * Vector3.right;
        const float T = 0.07f;   // épaisseur des planches
        foreach (var (at, depth, top) in steps)
        {
            int n = depth > 0.3f ? 2 : 1;
            for (int k = 0; k < n; k++)
            {
                float pd = depth / n - 0.025f;
                var c = start + dir * (at + depth * (k + 0.5f) / n) + Vector3.up * (top - T);
                Plank("Tread", parent, c, rot * Quaternion.Euler(0, Rn(-1.5f, 1.5f), Rn(-0.8f, 0.8f)), new Vector3(width + Rn(-0.04f, 0.06f), T, pd), mat, rng.Next(6));
            }
            if (risers)
            {
                float h = top - T - groundY;
                var c = start + dir * (at + 0.03f) + Vector3.up * (groundY + h / 2f);
                if (h > 0.05f) Plank("Riser", parent, c, rot * Quaternion.Euler(-90f, 0, 0), new Vector3(width - 0.12f, 0.04f, h), mat, rng.Next(6), alongZ: false);
            }
        }
        // Limons : une planche de chant de chaque côté, du sol au dessus de la dernière marche
        var last = steps[steps.Count - 1];
        var a = start + Vector3.up * (groundY + 0.02f);
        var b = start + dir * (last.at + last.depth) + Vector3.up * (last.top - 0.02f);
        var mid = (a + b) * 0.5f; var along = (b - a);
        var upS = (Vector3.up - along.normalized * Vector3.Dot(Vector3.up, along.normalized)).normalized;
        var srot = Quaternion.LookRotation(along.normalized, upS);
        foreach (var side in new[] { -1f, 1f })
            Plank("Stringer", parent, mid + right * side * (width / 2f + 0.05f) - Vector3.up * 0.12f, srot, new Vector3(0.07f, 0.26f, along.magnitude + 0.1f), mat, rng.Next(6), pivotBottom: false);
    }

    /// <summary>Planche biseautée (pivot au bas, ou au centre), UV dans une des six planches de l'atlas du ponton.</summary>
    static GameObject Plank(string name, Transform parent, Vector3 pos, Quaternion rot, Vector3 size, Material mat, int strip, bool alongZ = false, bool pivotBottom = true)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(pivotBottom ? pos : pos - rot * Vector3.up * size.y / 2f, rot);
        go.AddComponent<MeshFilter>().sharedMesh = PlankMesh(size, strip);
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        go.isStatic = true;
        return go;
    }

    static readonly Dictionary<string, Mesh> plankCache = new Dictionary<string, Mesh>();
    static Mesh PlankMesh(Vector3 s, int strip)
    {
        string key = $"Plank_{s.x:F2}_{s.y:F2}_{s.z:F2}_{strip}";
        if (plankCache.TryGetValue(key, out var cached) && cached != null) return cached;
        // Atlas du ponton : six planches verticales en bas à gauche (u 0,02–0,68, v 0,04–0,37) ; le fil du bois suit v
        float u0 = 0.025f + strip * 0.11f, u1 = u0 + 0.095f, v0 = 0.05f, v1 = 0.36f;
        bool lenX = s.x >= s.z;
        float L = lenX ? s.x : s.z, Wd = lenX ? s.z : s.x, H = s.y, bv = Mathf.Min(0.015f, H * 0.3f);
        // Repère local : longueur selon l, largeur selon w ; on construit dans (w, y, l) puis on permute
        Vector3 P(float w, float y, float l) => lenX ? new Vector3(l, y, w) : new Vector3(w, y, l);
        Vector2 UV(float w, float l) => new Vector2(Mathf.Lerp(u0, u1, w / Wd + 0.5f), Mathf.Lerp(v0, v1, Mathf.Clamp01(l / Mathf.Max(L, 2.5f) + 0.5f)));
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            int o = v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(d); uv.Add(ua); uv.Add(ub); uv.Add(uc); uv.Add(ud);
            var n = Vector3.Cross(b - a, c - a);
            var ctr = (a + b + c + d) / 4f; bool outward = Vector3.Dot(n, ctr - new Vector3(0, H / 2f, 0)) > 0f;
            if (outward) t.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 }); else t.AddRange(new[] { o, o + 2, o + 1, o, o + 3, o + 2 });
        }
        float hw = Wd / 2f, hl = L / 2f, iw = hw - bv, il = hl - bv, yb = H - bv;
        // Dessus
        Quad(P(-iw, H, -il), P(iw, H, -il), P(iw, H, il), P(-iw, H, il), UV(-iw, -il), UV(iw, -il), UV(iw, il), UV(-iw, il));
        // Biseaux
        Quad(P(-hw, yb, -hl), P(-iw, H, -il), P(-iw, H, il), P(-hw, yb, hl), UV(-hw, -hl), UV(-iw, -il), UV(-iw, il), UV(-hw, hl));
        Quad(P(hw, yb, -hl), P(hw, yb, hl), P(iw, H, il), P(iw, H, -il), UV(hw, -hl), UV(hw, hl), UV(iw, il), UV(iw, -il));
        Quad(P(-hw, yb, -hl), P(hw, yb, -hl), P(iw, H, -il), P(-iw, H, -il), UV(-hw, -hl), UV(hw, -hl), UV(iw, -il), UV(-iw, -il));
        Quad(P(-hw, yb, hl), P(-iw, H, il), P(iw, H, il), P(hw, yb, hl), UV(-hw, hl), UV(-iw, il), UV(iw, il), UV(hw, hl));
        // Côtés (le chant reprend une fine bande de la planche) et dessous
        Vector2 E(float l, float f) => new Vector2(Mathf.Lerp(u0, u0 + 0.02f, f), Mathf.Lerp(v0, v1, Mathf.Clamp01(l / Mathf.Max(L, 2.5f) + 0.5f)));
        Quad(P(-hw, 0, -hl), P(-hw, 0, hl), P(-hw, yb, hl), P(-hw, yb, -hl), E(-hl, 0), E(hl, 0), E(hl, 1), E(-hl, 1));
        Quad(P(hw, 0, -hl), P(hw, yb, -hl), P(hw, yb, hl), P(hw, 0, hl), E(-hl, 0), E(-hl, 1), E(hl, 1), E(hl, 0));
        Quad(P(-hw, 0, -hl), P(-hw, yb, -hl), P(hw, yb, -hl), P(hw, 0, -hl), UV(-hw, -hl), UV(-hw, -hl + 0.02f), UV(hw, -hl + 0.02f), UV(hw, -hl));
        Quad(P(-hw, 0, hl), P(hw, 0, hl), P(hw, yb, hl), P(-hw, yb, hl), UV(-hw, hl), UV(hw, hl), UV(hw, hl - 0.02f), UV(-hw, hl - 0.02f));
        Quad(P(-hw, 0, -hl), P(hw, 0, -hl), P(hw, 0, hl), P(-hw, 0, hl), UV(-hw, -hl), UV(hw, -hl), UV(hw, hl), UV(-hw, hl));
        var m = new Mesh { name = key }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
        m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
        AssetDatabase.AddObjectToAsset(m, bank); plankCache[key] = m;
        return m;
    }

    /// <summary>
    /// Mur percé d'une porte de lune : rectangle [-hw, hw] × [0, h] moins un cercle (centre à cy, rayon r) tronqué au sol.
    /// Sous-maillage 0 : enduit (deux faces) ; 1 : bois (tranche du cercle et anneau en façade).
    /// </summary>
    static Mesh MoonWallMesh(float hw, float h, float cy, float r, float t)
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var t0 = new List<int>(); var t1 = new List<int>();
        float a0 = -Mathf.Asin(cy / r), a1 = Mathf.PI - a0;
        var angs = new List<float>();
        for (int i = 0; i <= 72; i++) angs.Add(a0 + (a1 - a0) * i / 72f);
        foreach (var cpt in new[] { new Vector2(hw, h), new Vector2(-hw, h), new Vector2(hw, 0), new Vector2(-hw, 0), new Vector2(0, h) })
        {
            float a = Mathf.Atan2(cpt.y - cy, cpt.x); if (a < a0) a += 2f * Mathf.PI;
            if (a > a0 && a < a1) angs.Add(a);
        }
        angs.Sort();
        var c = new Vector2(0, cy);
        Vector2 Hole(float a) { var p = c + r * new Vector2(Mathf.Cos(a), Mathf.Sin(a)); p.y = Mathf.Max(0f, p.y); return p; }
        Vector2 Edge(float a)
        {
            var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            float tx = d.x > 1e-5f ? hw / d.x : d.x < -1e-5f ? -hw / d.x : float.MaxValue;
            float ty = d.y > 1e-5f ? (h - cy) / d.y : d.y < -1e-5f ? -cy / d.y : float.MaxValue;
            return c + d * Mathf.Min(tx, ty);
        }
        int V(Vector2 p, float z) { v.Add(new Vector3(p.x, p.y, z)); uv.Add(p / 2f); return v.Count - 1; }
        float zf = -t / 2f, zb = t / 2f;
        for (int i = 0; i < angs.Count - 1; i++)
        {
            Vector2 p = Hole(angs[i]), p2 = Hole(angs[i + 1]), q = Edge(angs[i]), q2 = Edge(angs[i + 1]);
            // Façade (vue depuis −z) puis revers
            int a = V(p, zf), b = V(p2, zf), cc = V(q2, zf), d = V(q, zf);
            t0.AddRange(new[] { a, b, cc, a, cc, d });
            a = V(p, zb); b = V(p2, zb); cc = V(q2, zb); d = V(q, zb);
            t0.AddRange(new[] { a, cc, b, a, d, cc });
            // Tranche du cercle (bois), tournée vers le centre
            int f0 = V(p, zf), b0 = V(p, zb), f1 = V(p2, zf), b1 = V(p2, zb);
            t1.AddRange(new[] { f0, b0, f1, f1, b0, b1 });
            // Anneau de bois en saillie sur la façade
            const float rw = 0.09f; float zr = zf - 0.015f;
            Vector2 o = c + (r + rw) * (p - c).normalized, o2 = c + (r + rw) * (p2 - c).normalized;
            if (angs[i] <= a0 + 1e-4f) o = new Vector2(p.x + rw, 0f);
            if (angs[i + 1] >= a1 - 1e-4f) o2 = new Vector2(p2.x - rw, 0f);
            o.y = Mathf.Max(0f, o.y); o2.y = Mathf.Max(0f, o2.y);
            a = V(p, zr); b = V(p2, zr); cc = V(o2, zr); d = V(o, zr);
            t1.AddRange(new[] { a, b, cc, a, cc, d });
            // Bord externe de l'anneau
            int e0 = V(o, zr), e1 = V(o2, zr), e2 = V(o2, zf), e3 = V(o, zf);
            t1.AddRange(new[] { e0, e1, e2, e0, e2, e3 });
        }
        var m = new Mesh { name = "MoonWall" };
        m.SetVertices(v); m.SetUVs(0, uv); m.subMeshCount = 2; m.SetTriangles(t0, 0); m.SetTriangles(t1, 1);
        m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
        AssetDatabase.AddObjectToAsset(m, bank);
        return m;
    }

    static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material mat)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.AddComponent<MeshFilter>().sharedMesh = BoxMesh(size);
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        go.isStatic = true;
        return go;
    }

    static GameObject LocalBox(string name, Transform parent, Vector3 localPos, Vector3 size, Material mat)
    {
        var go = Box(name, parent, Vector3.zero, size, mat);
        go.transform.localPosition = localPos; go.transform.localRotation = Quaternion.identity;
        return go;
    }

    static Mesh BoxMesh(Vector3 s)
    {
        string key = $"{s.x:F2}_{s.y:F2}_{s.z:F2}";
        if (boxCache.TryGetValue(key, out var m) && m != null) return m;
        var src = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        m = UnityEngine.Object.Instantiate(src); m.name = "Box_" + key;
        var v = m.vertices; var n = m.normals; var uv = new Vector2[v.Length];
        for (int i = 0; i < v.Length; i++)
        {
            v[i] = Vector3.Scale(v[i], s);
            var a = new Vector3(Mathf.Abs(n[i].x), Mathf.Abs(n[i].y), Mathf.Abs(n[i].z));
            var p = v[i] / 1.8f;
            // Le fil du bois suit la plus grande dimension de la face
            if (a.y > 0.5f) uv[i] = s.x >= s.z ? new Vector2(p.x, p.z) : new Vector2(p.z, p.x);
            else if (a.x > 0.5f) uv[i] = s.y >= s.z ? new Vector2(p.z, p.y) : new Vector2(p.y, p.z);
            else uv[i] = s.y >= s.x ? new Vector2(p.x, p.y) : new Vector2(p.y, p.x);
        }
        m.vertices = v; m.uv = uv; m.RecalculateBounds(); m.RecalculateTangents();
        AssetDatabase.AddObjectToAsset(m, bank);
        boxCache[key] = m;
        return m;
    }

    static float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
}
