// Phase 22 — Lanternes de pierre construites par code (régénérable, à lancer après BuildGameplay et BuildPuzzles).
//  - Lanterne runique (référence References/lantern.jpg) : socle biseauté, fût effilé portant le kanji gravé,
//    plateau, foyer à quatre fenêtres (vitres lumineuses + flamme à la couleur de l'élément), toit carré aux coins
//    relevés, bloc et bouton au sommet. La comète part de la flamme. Première version : rune de l'Eau.
//  - Lanterne de l'épreuve du Feu (référence References/epreuveDuFeu.jpg) : socle à deux marches, fût en sablier,
//    plateau, foyer cubique percé d'ouvertures rondes, toit carré, hōju en bulbe. Remplace le modèle Kasuga
//    hexagonal des 5 lanternes (DressProps.Lanterns) ; le composant Lantern est recâblé sur les nouvelles fenêtres.
// Usage : unity command script run --file AgentScripts/BuildLanterns.cs --entry BuildLanterns.All
using System.Collections.Generic;
using KiriNoShima.Core;
using KiriNoShima.Puzzles;
using KiriNoShima.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class BuildLanterns
{
    const string Gen = "Assets/_Project/Art/Generated";
    const string BankPath = Gen + "/Lantern_Meshes.asset";
    /// <summary>Runes remplacées par une lanterne (les autres gardent leur monolithe pour l'instant).</summary>
    static readonly Element[] RuneLanterns = { Element.Water, Element.Fire, Element.Wind, Element.Earth };

    static Mesh bank;
    /// <summary>Finesse des lanternes : largeur × 0,8 (hauteur inchangée).</summary>
    const float Slim = 0.8f;
    /// <summary>Échelle des lanternes runiques (−30 %).</summary>
    const float RuneScale = 0.7f;

    public static string All()
    {
        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Island.unity", OpenSceneMode.Single);
        AssetDatabase.DeleteAsset(BankPath);
        bank = new Mesh { name = "Lantern_Meshes" };
        rng = new System.Random(2207);
        AssetDatabase.CreateAsset(bank, BankPath);

        var log = new List<string> { FireLanterns() };
        foreach (var e in RuneLanterns) log.Add(RuneLantern(e));

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return string.Join(" | ", log);
    }

    // =====================================================================
    // Lanternes de l'épreuve du Feu
    // =====================================================================
    static string FireLanterns()
    {
        var stone = ToroStoneMaterial();
        var mossy = AssetDatabase.LoadAssetAtPath<Material>(Gen + "/M_LanternMossy.mat");
        var dark = AssetDatabase.LoadAssetAtPath<Material>(Gen + "/M_WindowDark.mat");
        var lit = AssetDatabase.LoadAssetAtPath<Material>(Gen + "/M_LanternLit.mat");

        var mb = new MB(0.6f);
        // Socle à deux marches
        mb.Loft(new[] { (0f, 0.33f), (0.10f, 0.33f), (0.12f, 0.31f) });
        mb.Loft(new[] { (0.12f, 0.26f), (0.17f, 0.26f) });
        // Fût en sablier
        mb.Loft(new[] { (0.17f, 0.20f), (0.32f, 0.16f), (0.50f, 0.135f), (0.68f, 0.14f), (0.84f, 0.17f), (0.95f, 0.21f) }, capBottom: false);
        // Plateau (chūdai) et marche sous le foyer
        mb.Loft(new[] { (0.95f, 0.29f), (0.99f, 0.31f), (1.03f, 0.31f), (1.05f, 0.29f) });
        mb.Loft(new[] { (1.05f, 0.22f), (1.08f, 0.22f) });
        // Foyer cubique (centre à 1,25 m : hauteur de la lumière de Lantern)
        mb.Loft(new[] { (1.08f, 0.18f), (1.42f, 0.18f) });
        mb.Loft(new[] { (1.42f, 0.205f), (1.46f, 0.205f) });
        // Toit carré, coins légèrement relevés
        mb.Roof(1.48f, 0.42f, 0.075f, 0.17f, 0.05f, 0.05f, 0.19f);
        // Bloc et hōju en bulbe
        mb.Loft(new[] { (1.64f, 0.075f), (1.69f, 0.075f) });
        mb.Lathe(1.69f, 0.19f, t => 0.075f * Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.75f)) + (t < 0.1f ? 0.02f * (1 - t / 0.1f) : 0f), 10, 6);
        var stoneMesh = mb.Build("FireLantern_Stone", bank);

        // Ouvertures rondes du foyer (un seul rendu : Lantern change son matériau)
        var wb = new MB(0.6f);
        for (int k = 0; k < 4; k++)
        {
            var dir = Quaternion.Euler(0, 90f * k, 0) * Vector3.forward;
            wb.Disc(new Vector3(0, 1.25f, 0) + dir * 0.183f, dir, 0.085f, 16);
        }
        var winMesh = wb.Build("FireLantern_Windows", bank);

        // Mousse de la lanterne moussue (indice du 1er vers du poème) : même pierre que les autres, avec un manteau de
        // mousse sur le toit, le plateau et le socle (fines coques posées dessus) et quelques touffes sur le toit.
        var mm = new MB(0.6f);
        mm.Roof(1.495f, 0.43f, 0.08f, 0.17f, 0.025f, 0.05f, 0.19f);
        mm.Loft(new[] { (1.03f, 0.316f), (1.058f, 0.30f) });
        mm.Loft(new[] { (0.105f, 0.336f), (0.128f, 0.318f) });
        var mossMesh = mm.Build("FireLantern_Moss", bank);
        var mossMat = MossMaterial();

        int n = 0;
        foreach (Transform l in GameObject.Find("Island_Blockout/Lanterns").transform)
        {
            var old = l.Find("Model"); if (old != null) Object.DestroyImmediate(old.gameObject);
            var model = new GameObject("Model").transform; model.SetParent(l, false);
            Part("Stone", model, stoneMesh, stone, true);
            if (l.name == "Lantern_Moss") { Part("Moss", model, mossMesh, mossMat, true); var rm = l.Find("RoofMoss"); if (rm != null) Object.DestroyImmediate(rm.gameObject); }
            var win = Part("FireWindows", model, winMesh, dark, false);

            var lan = l.GetComponent<Lantern>();
            if (lan != null)
            {
                var so = new SerializedObject(lan);
                var arr = so.FindProperty("windows"); arr.arraySize = 1;
                arr.GetArrayElementAtIndex(0).objectReferenceValue = win.GetComponent<MeshRenderer>();
                so.FindProperty("litMaterial").objectReferenceValue = lit;
                so.FindProperty("darkMaterial").objectReferenceValue = dark;
                so.ApplyModifiedPropertiesWithoutUndo();
                var flame = l.Find("Flame"); if (flame != null) flame.localPosition = new Vector3(0, 1.25f, 0);
            }
            BaseGrass(l, 0.33f * Slim);
            n++;
        }
        return $"Feu : {n} lanternes";
    }

    // =====================================================================
    // Lanterne runique
    // =====================================================================
    const float FlameY = 1.66f;

    static string RuneLantern(Element e)
    {
        var g = GameObject.Find("Island_Blockout/Runes/Rune_" + e)?.transform;
        if (g == null) return "Rune_" + e + " introuvable";
        var rs = g.GetComponent<RuneStone>();
        if (rs == null) return "RuneStone absent sur Rune_" + e + " (lancer BuildGameplay avant)";

        // Le monolithe et la plaque disparaissent ; la collision du blockout est ajustée à la lanterne.
        foreach (Transform c in g)
        {
            if (c.name != "Monolith" && c.name != "KanjiPlate") continue;
            var mr = c.GetComponent<MeshRenderer>(); if (mr != null) mr.enabled = false;
            var col = c.GetComponent<Collider>();
            if (col == null) continue;
            if (c.name == "KanjiPlate") { col.enabled = false; continue; }
            c.localPosition = new Vector3(0, 1.2f * RuneScale, 0);
            c.localScale = new Vector3(0.62f * Slim * RuneScale, 2.4f * RuneScale, 0.62f * Slim * RuneScale);
        }
        var old = g.Find("LanternModel"); if (old != null) Object.DestroyImmediate(old.gameObject);
        var model = new GameObject("LanternModel").transform; model.SetParent(g, false);
        model.localScale = Vector3.one * RuneScale;

        var mb = new MB(0.7f);
        // Socle biseauté
        mb.Loft(new[] { (0f, 0.42f), (0.15f, 0.42f), (0.23f, 0.33f) });
        // Fût effilé, légèrement évasé en haut
        mb.Loft(new[] { (0.23f, 0.20f), (0.45f, 0.175f), (0.75f, 0.16f), (1.05f, 0.165f), (1.22f, 0.19f), (1.30f, 0.22f) }, capBottom: false);
        // Plateau épais aux arêtes biseautées
        mb.Loft(new[] { (1.28f, 0.25f), (1.35f, 0.34f), (1.44f, 0.34f), (1.47f, 0.31f) });
        // Foyer : quatre montants, linteau ; les fenêtres restent ouvertes (la flamme se voit)
        for (int k = 0; k < 4; k++)
        {
            var q = Quaternion.Euler(0, 90f * k + 45f, 0) * new Vector3(0, 0, 0.215f);
            mb.Box(new Vector3(q.x, 1.655f, q.z), new Vector3(0.1f, 0.37f, 0.1f));
        }
        mb.Loft(new[] { (1.84f, 0.215f), (1.90f, 0.235f) });
        // Toit carré aux coins relevés
        mb.Roof(1.92f, 0.56f, 0.12f, 0.28f, 0.07f, 0.12f, 0.24f);
        // Bloc, bloc biseauté, bouton
        mb.Loft(new[] { (2.19f, 0.13f), (2.29f, 0.13f), (2.31f, 0.11f) });
        mb.Loft(new[] { (2.31f, 0.10f), (2.37f, 0.10f), (2.40f, 0.07f) });
        mb.Lathe(2.40f, 0.17f, t => 0.095f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, 0.25f + t * 0.8f)) + 0.005f, 8, 5);
        var stoneMesh = mb.Build("RuneLantern_Stone", bank);
        var stoneR = Part("Stone", model, stoneMesh, RuneLanternMaterial(e), true).GetComponent<MeshRenderer>();

        // Vitres lumineuses (additives : la flamme reste visible derrière), deux faces
        var gb = new MB(1f);
        for (int k = 0; k < 4; k++)
        {
            var dir = Quaternion.Euler(0, 90f * k, 0) * Vector3.forward;
            var right = Vector3.Cross(Vector3.up, dir);
            var c = new Vector3(0, FlameY, 0) + dir * 0.17f;
            Vector3 a = c - right * 0.15f + Vector3.down * 0.17f, b = c + right * 0.15f + Vector3.down * 0.17f;
            Vector3 cc = c + right * 0.15f + Vector3.up * 0.17f, d = c - right * 0.15f + Vector3.up * 0.17f;
            gb.Quad(a, b, cc, d, dir); gb.Quad(a, b, cc, d, -dir);
        }
        var glass = Part("FireGlass", model, gb.Build("RuneLantern_Glass", bank), GlassMaterial(), false);

        // Flamme : cœur émissif en goutte + particules
        var fb = new MB(1f);
        fb.Lathe(-0.05f, 0.17f, t => 0.05f * Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.55f)) + 0.002f, 10, 6);
        var core = Part("FlameCore", model, fb.Build("RuneLantern_FlameCore", bank), FlameCoreMaterial(), false);
        core.transform.localPosition = new Vector3(0, FlameY - 0.1f, 0);
        core.GetComponent<MeshRenderer>().enabled = false;   // allumée par RuneStone
        var flame = FlameParticles(model, new Vector3(0, FlameY - 0.08f, 0));

        // Kanji gravé sur la face avant du fût
        var kanji = g.Find("Kanji");
        if (kanji != null)
        {
            var kp = new Vector3(0, 0.86f, 0.138f + 0.004f / RuneScale) * RuneScale;   // face avant du fût (affiné)
            ((RectTransform)kanji).anchoredPosition3D = kp;
            kanji.localPosition = kp;
            kanji.localRotation = Quaternion.Euler(0, 180f, 0);
            kanji.localScale = Vector3.one * 0.42f * RuneScale;
        }
        var glow = g.Find("Glow");
        if (glow != null) { glow.localPosition = new Vector3(0, FlameY * RuneScale, 0); var l = glow.GetComponent<Light>(); if (l) l.range = 5f; }

        BaseGrass(g, 0.42f * Slim * RuneScale);

        var so = new SerializedObject(rs);
        so.FindProperty("cometOrigin").objectReferenceValue = core.transform;
        var arr = so.FindProperty("fireGlass"); arr.arraySize = 1;
        arr.GetArrayElementAtIndex(0).objectReferenceValue = glass.GetComponent<MeshRenderer>();
        so.FindProperty("flameCore").objectReferenceValue = core.GetComponent<MeshRenderer>();
        so.FindProperty("flame").objectReferenceValue = flame;
        var gs = so.FindProperty("glowStone"); gs.arraySize = 1;
        gs.GetArrayElementAtIndex(0).objectReferenceValue = stoneR;
        so.FindProperty("stoneGlow").floatValue = 0.6f;
        so.FindProperty("glowIntensity").floatValue = 1.4f;   // kanji lumineux mais coloré (plus fort, le bloom le blanchit)
        so.ApplyModifiedPropertiesWithoutUndo();
        return $"Lanterne runique {e} (kanji en {(kanji != null ? kanji.localPosition.ToString() : "-")})";
    }

    // =====================================================================
    // Herbe autour du socle (cache le raccord avec le relief)
    // =====================================================================
    static System.Random rng;

    /// <summary>Touffes d'herbe Holotna (matériaux de l'herbe du terrain) en couronne autour du socle carré.</summary>
    static int BaseGrass(Transform lantern, float half)
    {
        var old = lantern.Find("BaseGrass"); if (old != null) Object.DestroyImmediate(old.gameObject);
        var g = new GameObject("BaseGrass").transform; g.SetParent(lantern, false);
        var terrain = Terrain.activeTerrain;
        var names = new[] { "Grass01A", "Grass01B", "Grass01C" };
        int count = 0, n = 22;
        for (int i = 0; i < n; i++)
        {
            // Points sur le contour du carré (côtés et coins), légèrement à l'extérieur
            float a = (i + (float)rng.NextDouble() * 0.6f) / n * Mathf.PI * 2f;
            var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            float edge = half / Mathf.Max(Mathf.Abs(dir.x), Mathf.Abs(dir.z));       // distance au bord du carré
            float r = edge + 0.02f + (float)rng.NextDouble() * 0.14f;
            var local = Quaternion.Euler(0, lantern.eulerAngles.y, 0) * dir * r;
            var p = new Vector3(lantern.position.x, 0, lantern.position.z) + local;
            p.y = terrain != null ? terrain.SampleHeight(p) + terrain.transform.position.y : lantern.position.y;
            string src = names[rng.Next(names.Length)];
            var mat = AssetDatabase.LoadAssetAtPath<Material>($"{KiriNoShima.EditorTools.HolotnaVegetation.MatDir}/M_H_{src}.mat");
            float sc = 0.45f + (float)rng.NextDouble() * 0.3f;
            var tuft = KiriNoShima.EditorTools.HolotnaVegetation.Place(src, g, "Tuft", p + Vector3.down * 0.03f, (float)rng.NextDouble() * 360f,
                new Vector3(sc, sc * (0.8f + (float)rng.NextDouble() * 0.4f), sc), new Dictionary<string, Material> { { src, mat } }, castShadows: false);
            // Parent penché (lanterne inclinée) : la touffe reste droite et à sa taille
            tuft.transform.rotation = Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0);
            count++;
        }
        return count;
    }

    static GameObject Part(string name, Transform parent, Mesh mesh, Material mat, bool shadows)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
        mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        // Petits objets : éclairés par les sondes de lumière (pas de lightmap à recuire), batching statique gardé
        mr.receiveGI = ReceiveGI.LightProbes;
        if (shadows) GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
        return go;
    }

    static ParticleSystem FlameParticles(Transform parent, Vector3 pos)
    {
        var go = new GameObject("Flame"); go.transform.SetParent(parent, false); go.transform.localPosition = pos;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var m = ps.main;
        m.playOnAwake = false; m.loop = true; m.duration = 1f;
        m.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
        m.startSpeed = new ParticleSystem.MinMaxCurve(0.12f, 0.25f);
        m.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.13f);
        m.gravityModifier = -0.04f;
        m.simulationSpace = ParticleSystemSimulationSpace.World;
        m.scalingMode = ParticleSystemScalingMode.Hierarchy;   // suit l'échelle de la lanterne
        m.maxParticles = 40;
        var em = ps.emission; em.rateOverTime = 26f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 6f; sh.radius = 0.02f;
        sh.rotation = new Vector3(-90f, 0, 0);
        var sz = ps.sizeOverLifetime; sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.1f)));
        var col = ps.colorOverLifetime; col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                     new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(0.6f, 0.5f), new GradientAlphaKey(0f, 1f) });
        col.color = grad;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Gen + "/M_CometFlame.mat");
        r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        return ps;
    }

    // ---------------------------------------------------------------- matériaux
    static Material RuneLanternMaterial(Element e)
    {
        string path = Gen + "/M_RuneLantern_" + e + ".mat";
        // Pierre lisse au grain discret (texture d'enduit white_plaster_rough), teintée vers la couleur
        // de l'élément (bleu-gris pour l'Eau, comme la référence)
        var src = AssetDatabase.LoadAssetAtPath<Material>(Gen + "/M_Plaster.mat");
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(src); AssetDatabase.CreateAsset(m, path); }
        else m.CopyPropertiesFromMaterial(src);
        var c = ElementInfo.Color(e);
        m.SetColor("_BaseColor", Color.Lerp(new Color(0.5f, 0.54f, 0.72f), c, 0.45f));
        Matte(m);
        // Luminescence pilotée par RuneStone (bloc de propriétés) ; la texture sert de masque d'émission (grain).
        // Mot-clé gardé au build : émission jamais noire, RealtimeEmissive.
        m.EnableKeyword("_EMISSION");
        m.SetTexture("_EmissionMap", m.GetTexture("_BaseMap"));
        m.SetColor("_EmissionColor", new Color(0.002f, 0.002f, 0.002f));
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Pierre grise lisse des lanternes du Feu (la lanterne moussue garde M_LanternMossy : indice du poème).</summary>
    static Material MossMaterial()
    {
        string path = Gen + "/M_LanternMoss2.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{KiriNoShima.EditorTools.HolotnaVegetation.Root}/Misc/Ground01.png"));
        m.SetColor("_BaseColor", new Color(0.55f, 0.72f, 0.36f));
        m.SetFloat("_Metallic", 0f); m.SetFloat("_Smoothness", 0.05f);
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Petites touffes d'herbe (mousse) sur le toit de la lanterne moussue.</summary>
    static void RoofTufts(Transform lantern)
    {
        var old = lantern.Find("RoofMoss"); if (old != null) Object.DestroyImmediate(old.gameObject);
        var g = new GameObject("RoofMoss").transform; g.SetParent(lantern, false);
        var names = new[] { "Grass01A", "Grass01B" };
        for (int i = 0; i < 7; i++)
        {
            float a = i / 7f * Mathf.PI * 2f + (float)rng.NextDouble() * 0.5f, r = 0.12f + (float)rng.NextDouble() * 0.16f;
            var local = new Vector3(Mathf.Cos(a) * r * Slim, 1.5f + 0.17f * (1f - r / 0.42f) * (1f - r / 0.42f) + 0.03f, Mathf.Sin(a) * r * Slim);
            string src = names[rng.Next(names.Length)];
            var mat = AssetDatabase.LoadAssetAtPath<Material>($"{KiriNoShima.EditorTools.HolotnaVegetation.MatDir}/M_H_{src}.mat");
            float sc = 0.16f + (float)rng.NextDouble() * 0.1f;
            var tuft = KiriNoShima.EditorTools.HolotnaVegetation.Place(src, g, "MossTuft", lantern.TransformPoint(local), 0f,
                new Vector3(sc, sc * 0.7f, sc), new Dictionary<string, Material> { { src, mat } }, castShadows: false);
            tuft.transform.rotation = Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0);
        }
    }

    static Material ToroStoneMaterial()
    {
        string path = Gen + "/M_ToroStone.mat";
        var src = AssetDatabase.LoadAssetAtPath<Material>(Gen + "/M_Plaster.mat");
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(src); AssetDatabase.CreateAsset(m, path); }
        else m.CopyPropertiesFromMaterial(src);
        m.SetColor("_BaseColor", new Color(0.86f, 0.88f, 0.9f));
        Matte(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Pierre mate : sans carte de métal/brillance héritée de l'enduit (sinon faces à contre-jour presque noires).</summary>
    static void Matte(Material m)
    {
        m.SetTexture("_MetallicGlossMap", null); m.DisableKeyword("_METALLICSPECGLOSSMAP");
        m.SetFloat("_Metallic", 0f); m.SetFloat("_Smoothness", 0.1f);
    }

    static Material GlassMaterial()
    {
        string path = Gen + "/M_RuneLanternGlass.mat";
        var src = AssetDatabase.LoadAssetAtPath<Material>(Gen + "/M_CometTrail.mat");
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(src); AssetDatabase.CreateAsset(m, path); }
        else m.CopyPropertiesFromMaterial(src);
        m.SetTexture("_BaseMap", null);
        m.SetColor("_BaseColor", new Color(0.02f, 0.02f, 0.02f, 1f));   // couleur pilotée par RuneStone
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material FlameCoreMaterial()
    {
        string path = Gen + "/M_RuneFlameCore.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", new Color(0.9f, 0.95f, 1f)); m.SetFloat("_Smoothness", 0.2f);
        // Émission pilotée par RuneStone (bloc de propriétés) : mot-clé gardé au build (jamais noire)
        m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(0.002f, 0.002f, 0.002f));
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(m);
        return m;
    }

    // =====================================================================
    // Construction de maillages à facettes (low-poly), UV planaires en mètres
    // =====================================================================
    class MB
    {
        readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<int> t = new List<int>();
        readonly float tile;
        public MB(float tile) { this.tile = tile; }

        Vector2 UV(Vector3 p, Vector3 nn)
        {
            var a = new Vector3(Mathf.Abs(nn.x), Mathf.Abs(nn.y), Mathf.Abs(nn.z));
            if (a.y >= a.x && a.y >= a.z) return new Vector2(p.x, p.z) / tile;
            if (a.x >= a.z) return new Vector2(p.z, p.y) / tile;
            return new Vector2(p.x, p.y) / tile;
        }

        /// <summary>Quadrilatère plat (a, b, c, d dans l'ordre du contour) tourné vers <paramref name="outward"/>.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
        {
            var nn = Vector3.Cross(c - a, d - b);
            if (nn.sqrMagnitude < 1e-12f) return;
            nn.Normalize();
            if (Vector3.Dot(nn, outward) < 0) { (b, d) = (d, b); nn = -nn; }
            int i = v.Count;
            foreach (var p in new[] { a, b, c, d }) { v.Add(p); n.Add(nn); uv.Add(UV(p, nn)); }
            t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
        }

        static Vector3 Corner(float h, int k, float y)
        {
            k = ((k % 4) + 4) % 4;
            float sx = (k == 0 || k == 3) ? 1 : -1, sz = (k == 0 || k == 1) ? 1 : -1;
            return new Vector3(sx * h, y, sz * h);
        }

        /// <summary>Profil carré (hauteur, demi-largeur) extrudé, avec couvercles.</summary>
        public void Loft((float y, float h)[] p, bool capBottom = true, bool capTop = true)
        {
            for (int i = 0; i < p.Length - 1; i++)
                for (int k = 0; k < 4; k++)
                {
                    var mid = (Corner(1, k, 0) + Corner(1, k + 1, 0)) * 0.5f;
                    Quad(Corner(p[i].h, k, p[i].y), Corner(p[i].h, k + 1, p[i].y), Corner(p[i + 1].h, k + 1, p[i + 1].y), Corner(p[i + 1].h, k, p[i + 1].y), mid);
                }
            if (capBottom) Cap(p[0].h, p[0].y, Vector3.down);
            if (capTop) Cap(p[p.Length - 1].h, p[p.Length - 1].y, Vector3.up);
        }

        void Cap(float h, float y, Vector3 dir) => Quad(Corner(h, 0, y), Corner(h, 1, y), Corner(h, 2, y), Corner(h, 3, y), dir);

        public void Box(Vector3 c, Vector3 s)
        {
            var o = new Vector3(c.x, 0, c.z);
            int start = v.Count;
            Loft(new[] { (c.y - s.y / 2, 0.5f), (c.y + s.y / 2, 0.5f) });
            for (int i = start; i < v.Count; i++)
            {
                var p = v[i];
                v[i] = new Vector3(o.x + p.x * s.x, p.y, o.z + p.z * s.z);
                uv[i] = UV(v[i], n[i]);
            }
        }

        /// <summary>
        /// Toit carré concave aux coins relevés : avant-toit à <paramref name="y0"/> (demi-largeur <paramref name="H"/>),
        /// sommet de demi-largeur <paramref name="hTop"/> à y0 + rise ; épaisseur de la rive ; sous-face jusqu'à <paramref name="hUnder"/>.
        /// </summary>
        public void Roof(float y0, float H, float hTop, float rise, float thick, float lift, float hUnder)
        {
            const int P = 6, R = 6;
            Vector3 Pt(float s, int j)
            {
                float half = Mathf.Lerp(H, hTop, s);
                int k = j / P; float f = (j % P) / (float)P;
                var p = Vector3.Lerp(Corner(half, k, 0), Corner(half, k + 1, 0), f);
                float u = Mathf.Abs(f * 2f - 1f);
                float w = (1f - s) * (1f - s) * u * u * u;
                p += new Vector3(p.x, 0, p.z).normalized * w * lift * 0.4f;   // les coins pointent un peu vers l'extérieur
                p.y = y0 + rise * s * s + lift * w;
                return p;
            }
            for (int i = 0; i < R; i++)
                for (int j = 0; j < 4 * P; j++)
                {
                    float s0 = i / (float)R, s1 = (i + 1) / (float)R;
                    Quad(Pt(s0, j), Pt(s0, j + 1), Pt(s1, j + 1), Pt(s1, j), Vector3.up);
                }
            Cap(hTop, y0 + rise, Vector3.up);
            for (int j = 0; j < 4 * P; j++)
            {
                Vector3 a = Pt(0, j), b = Pt(0, j + 1), down = Vector3.down * thick;
                var outward = new Vector3(a.x + b.x, 0, a.z + b.z);
                Quad(a, b, b + down, a + down, outward);
                // Sous-face : de la rive au linteau du foyer
                int k = j / P; float f0 = (j % P) / (float)P, f1 = ((j % P) + 1) / (float)P;
                Vector3 ia = Vector3.Lerp(Corner(hUnder, k, y0 - thick), Corner(hUnder, k + 1, y0 - thick), f0);
                Vector3 ib = Vector3.Lerp(Corner(hUnder, k, y0 - thick), Corner(hUnder, k + 1, y0 - thick), f1);
                Quad(a + down, b + down, ib, ia, Vector3.down);
            }
        }

        /// <summary>Solide de révolution à facettes, de <paramref name="y0"/> à y0 + h.</summary>
        public void Lathe(float y0, float h, System.Func<float, float> radius, int seg, int rings)
        {
            Vector3 P(int r, int s)
            {
                float tt = r / (float)rings, a = s / (float)seg * Mathf.PI * 2f + Mathf.PI / seg, rr = radius(tt);
                return new Vector3(Mathf.Cos(a) * rr, y0 + h * tt, Mathf.Sin(a) * rr);
            }
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < seg; s++)
                {
                    var a = P(r, s); var b = P(r, s + 1); var c = P(r + 1, s + 1); var d = P(r + 1, s);
                    var mid = (a + b + c + d) * 0.25f; mid.y = 0;
                    if (mid.sqrMagnitude < 1e-8f) continue;
                    Quad(a, b, c, d, mid);
                }
            // Fond
            for (int s = 0; s < seg; s++) Quad(new Vector3(0, y0, 0), new Vector3(0, y0, 0), P(0, s + 1), P(0, s), Vector3.down);
        }

        public void Disc(Vector3 c, Vector3 normal, float r, int seg)
        {
            var right = Vector3.Cross(Vector3.up, normal).normalized; var up = Vector3.up;
            for (int s = 0; s < seg; s++)
            {
                float a0 = s / (float)seg * Mathf.PI * 2f, a1 = (s + 1) / (float)seg * Mathf.PI * 2f;
                var p0 = c + (right * Mathf.Cos(a0) + up * Mathf.Sin(a0)) * r;
                var p1 = c + (right * Mathf.Cos(a1) + up * Mathf.Sin(a1)) * r;
                Quad(c, c, p1, p0, normal);
            }
        }

        public Mesh Build(string name, Mesh container) => Build(name, container, Slim);

        /// <summary>Maillage final ; la largeur (x, z) est multipliée par <paramref name="sxz"/>.</summary>
        public Mesh Build(string name, Mesh container, float sxz)
        {
            for (int i = 0; i < v.Count; i++)
            {
                v[i] = new Vector3(v[i].x * sxz, v[i].y, v[i].z * sxz);
                n[i] = new Vector3(n[i].x / sxz, n[i].y, n[i].z / sxz).normalized;
            }
            var m = new Mesh { name = name };
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateTangents(); m.RecalculateBounds();
            AssetDatabase.AddObjectToAsset(m, container);
            return m;
        }
    }
}
