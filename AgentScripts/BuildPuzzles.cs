// Phase 6 — Énigmes des 4 runes dans la scène Island (régénérable). À lancer après BuildGameplay :
//   unity command script run --file AgentScripts/BuildPuzzles.cs --entry BuildPuzzles.All --timeout 300
using System;
using System.Collections.Generic;
using System.IO;
using KiriNoShima.Core;
using KiriNoShima.Interaction;
using KiriNoShima.Puzzles;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class BuildPuzzles
{
    const string Gen = "Assets/_Project/Art/Generated";
    const string Bank = Gen + "/Puzzles_Meshes.asset";
    const string ConfigPath = "Assets/_Project/Data/PuzzleConfig.asset";
    static Mesh bank;
    static Material softDot, petalMat;
    static System.Random rng = new System.Random(3);

    public static string All()
    {
        AssetDatabase.Refresh();
        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Island.unity", OpenSceneMode.Single);
        AssetDatabase.DeleteAsset(Bank);
        bank = new Mesh { name = "Puzzles_Meshes" };
        AssetDatabase.CreateAsset(bank, Bank);

        // Configuration (créée une fois ; les réglages faits à la main sont conservés)
        var config = AssetDatabase.LoadAssetAtPath<PuzzleConfig>(ConfigPath);
        if (config == null) { config = ScriptableObject.CreateInstance<PuzzleConfig>(); AssetDatabase.CreateAsset(config, ConfigPath); }
        var gm = GameObject.Find("Systems").GetComponent<GameManager>();
        Set(gm, "puzzleConfig", config);

        softDot = SoftDotMaterial("M_SoftDot", additive: true);
        petalMat = SoftDotMaterial("M_Petal", additive: false);
        petalMat.SetTexture("_BaseMap", PetalTexture());

        var old = GameObject.Find("Gameplay/Puzzles"); if (old) UnityEngine.Object.DestroyImmediate(old);
        var root = new GameObject("Puzzles").transform;
        root.SetParent(GameObject.Find("Gameplay").transform, false);

        var log = new List<string> { Water(root), Fire(root), Wind(root), Earth(root) };

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return string.Join(" | ", log);
    }

    // =====================================================================
    // Eau
    // =====================================================================
    const string FxDir = "Assets/NamuFX/StylizedWaterEffects/Prefabs/";
    static GameObject Fx(string n) => AssetDatabase.LoadAssetAtPath<GameObject>(FxDir + n + ".prefab");

    /// <summary>
    /// Énigme des trois vasques (8, 5, 3 mesures) au sud du ponton ouest, bambou de la source, plaque gravée.
    /// Les effets viennent du Stylized Water Effect Pack (Namu).
    /// </summary>
    static string Water(Transform root)
    {
        var go = new GameObject("WaterPuzzle"); go.transform.SetParent(root, false);
        var puzzle = go.AddComponent<WaterPuzzle>();
        Set(puzzle, "element", (int)Element.Water);

        var stone = AssetDatabase.LoadAssetAtPath<Material>(Gen + "/M_StairStone.mat") ?? AssetDatabase.LoadAssetAtPath<Material>(Gen + "/M_ToroStone.mat");
        var dark = AssetDatabase.LoadAssetAtPath<Material>(Gen + "/M_WindowDark.mat");
        var water = BasinWaterMaterial();
        var disc = DiscMesh("BasinWater", 20);
        int[] caps = { 8, 5, 3 };
        float[] radii = { 0.52f, 0.43f, 0.35f };
        var basins = new WaterBasin[3];
        var bubbles = new ParticleSystem[3];
        var bubblePrefab = Fx("Bubbles_Vertical_Loop");
        for (int i = 0; i < 3; i++)
        {
            var m = GameObject.Find("Markers/Water_Basin_" + i).transform;
            float R = radii[i], Ri = R - 0.075f;
            var b = new GameObject("Basin_" + caps[i]); b.transform.SetParent(go.transform, false);
            b.transform.SetPositionAndRotation(m.position, Quaternion.Euler(0, rng.Next(0, 360), 0));
            b.AddComponent<MeshFilter>().sharedMesh = Lathe("Basin_" + caps[i], 14, new[]
            {
                (-2.3f, 0.5f * R), (-0.25f, 0.5f * R), (-0.12f, 0.62f * R), (-0.02f, 0.78f * R), (0.14f, 0.97f * R), (0.33f, R),
                (0.38f, R - 0.02f), (0.38f, Ri + 0.01f), (0.35f, Ri), (0.2f, 0.85f * Ri), (0.1f, 0.6f * Ri), (0.09f, 0f),
            });
            b.AddComponent<MeshRenderer>().sharedMaterial = stone;
            var col = b.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, 0.12f, 0); col.radius = R; col.height = Mathf.Max(2f * R, 0.75f);
            b.isStatic = true;
            // Cupules = contenance, en rangée sur le flanc tourné vers le ponton (nord, +z)
            var marks = new GameObject("Cupules").transform; marks.SetParent(b.transform, false);
            marks.rotation = Quaternion.identity;
            for (int k = 0; k < caps[i]; k++)
            {
                float ang = (90f + (k - (caps[i] - 1) / 2f) * 13f) * Mathf.Deg2Rad;
                var n = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
                var d = Disc("Cupule_" + k, marks, Vector3.zero, new Vector3(0.05f, 0.006f, 0.05f), dark);
                d.transform.position = m.position + n * (R * 0.995f) + Vector3.up * 0.25f;
                d.transform.up = n;
            }
            // Surface de l'eau
            var surf = new GameObject("Water"); surf.transform.SetParent(b.transform, false);
            surf.AddComponent<MeshFilter>().sharedMesh = disc;
            var sr = surf.AddComponent<MeshRenderer>(); sr.sharedMaterial = water; sr.shadowCastingMode = ShadowCastingMode.Off;
            var wb = b.AddComponent<WaterBasin>();
            Set(wb, "index", i); Set(wb, "capacity", caps[i]); Set(wb, "puzzle", puzzle); Set(wb, "surface", surf.transform);
            Set(wb, "surfaceMinY", 0.12f); Set(wb, "surfaceMaxY", 0.345f);
            Set(wb, "surfaceMinRadius", 0.66f * Ri); Set(wb, "surfaceMaxRadius", 0.99f * Ri);
            Set(wb, "rimY", 0.38f); Set(wb, "rimRadius", R);
            basins[i] = wb;
            // État de départ visible dans l'éditeur (le composant le recalcule en jeu) : la grande vasque est pleine
            surf.transform.localPosition = new Vector3(0, 0.345f, 0);
            surf.transform.localScale = new Vector3(0.99f * Ri, 1f, 0.99f * Ri);
            surf.SetActive(i == 0);
            // Bulles de la vasque choisie
            if (bubblePrefab != null)
            {
                var bi = (GameObject)PrefabUtility.InstantiatePrefab(bubblePrefab, b.transform);
                bi.name = "SelectBubbles";
                bi.transform.localPosition = new Vector3(0, 0.15f, 0); bi.transform.localScale = Vector3.one * 0.1f;
                foreach (var ps in bi.GetComponentsInChildren<ParticleSystem>())
                {
                    var mm = ps.main; mm.playOnAwake = false; mm.scalingMode = ParticleSystemScalingMode.Hierarchy;
                }
                bubbles[i] = bi.GetComponent<ParticleSystem>();
            }
        }
        SetArray(puzzle, "basins", basins);
        SetArray(puzzle, "selectBubbles", bubbles);

        // Bambou de la source (kakei) : un poteau dans l'eau et un tuyau incliné au-dessus de la grande vasque
        var sm = GameObject.Find("Markers/Water_Spring").transform;
        var bamboo = BambooMaterial();
        var sp = new GameObject("Spring"); sp.transform.SetParent(go.transform, false);
        sp.transform.position = sm.position;
        Child("Post", sp.transform, PrimitiveType.Cylinder, new Vector3(0, -0.5f, 0), new Vector3(0.11f, 1.25f, 0.11f), bamboo);
        var toBasin = basins[0].transform.position - sm.position; toBasin.y = 0; toBasin.Normalize();
        var pTop = new Vector3(0, 0.72f, 0); var pEnd = pTop + toBasin * 0.62f + Vector3.down * 0.1f;
        var pipe = Child("Pipe", sp.transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.08f, (pEnd - pTop).magnitude / 2f, 0.08f), bamboo);
        pipe.transform.position = sm.position + (pTop + pEnd) / 2f;
        pipe.transform.up = (pEnd - pTop).normalized;
        for (int k = 0; k < 3; k++)
            Child("Node", sp.transform, PrimitiveType.Cylinder, new Vector3(0, -0.2f + k * 0.35f, 0), new Vector3(0.125f, 0.012f, 0.125f), bamboo);
        var mouth = new GameObject("Mouth").transform; mouth.SetParent(sp.transform, false); mouth.position = sm.position + pEnd + toBasin * 0.02f;
        var sc = sp.AddComponent<CapsuleCollider>(); sc.center = new Vector3(0, 0.25f, 0); sc.radius = 0.22f; sc.height = 1.3f;
        var spring = sp.AddComponent<WaterSpring>();
        Set(spring, "puzzle", puzzle); Set(spring, "mouth", mouth);
        Set(puzzle, "spring", spring);

        // Plaque gravée (le texte est dans l'examen) : on retire les anciennes cupules
        var plate = GameObject.Find("Interactables/Water_StonePlate").transform;
        for (int k = plate.childCount - 1; k >= 0; k--) UnityEngine.Object.DestroyImmediate(plate.GetChild(k).gameObject);
        Set(puzzle, "plate", plate.GetComponent<InspectableObject>());

        // Jet et effets
        Set(puzzle, "streamMaterial", StreamMaterial());
        Set(puzzle, "splashFx", Fx("Water_Splash_A"));
        Set(puzzle, "launchFx", Fx("Water_Splash_B"));
        Set(puzzle, "drainFx", Fx("Bubble_Explosion"));
        Set(puzzle, "beamFx", Fx("Water_Beam"));
        Set(puzzle, "burstFx", Fx("Water_Ball_Explosion"));
        return "Eau : 3 vasques (8, 5, 3), source, plaque";
    }

    /// <summary>
    /// Jet d'eau entre deux vasques : eau claire translucide, légèrement lumineuse.
    /// (Les shaders du pack, faits pour les particules, ne s'affichent pas sur un maillage ordinaire.)
    /// </summary>
    static Material StreamMaterial()
    {
        string path = Gen + "/M_WaterStream.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = (int)RenderQueue.Transparent;
        m.SetTexture("_BaseMap", null); m.SetTexture("_EmissionMap", null);
        m.SetColor("_BaseColor", new Color(0.6f, 0.88f, 1f, 0.78f));
        m.SetFloat("_Smoothness", 0.95f); m.SetFloat("_Metallic", 0f);
        m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(0.16f, 0.38f, 0.5f));
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material BasinWaterMaterial()
    {
        string path = Gen + "/M_BasinWater.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = (int)RenderQueue.Transparent;
        m.SetColor("_BaseColor", new Color(0.3f, 0.62f, 0.78f, 0.82f));
        m.SetFloat("_Smoothness", 0.93f); m.SetFloat("_Metallic", 0f);
        m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(0.05f, 0.16f, 0.22f));
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material BambooMaterial()
    {
        string path = Gen + "/M_Bamboo.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", new Color(0.62f, 0.66f, 0.34f)); m.SetFloat("_Smoothness", 0.45f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Mesh DiscMesh(string name, int n)
    {
        var v = new List<Vector3> { Vector3.zero }; var uv = new List<Vector2> { new Vector2(0.5f, 0.5f) }; var t = new List<int>();
        for (int k = 0; k <= n; k++) { float a = k * Mathf.PI * 2f / n; v.Add(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a))); uv.Add(new Vector2(0.5f + Mathf.Cos(a) / 2f, 0.5f + Mathf.Sin(a) / 2f)); }
        for (int k = 1; k <= n; k++) { t.Add(0); t.Add(k + 1); t.Add(k); }
        var m = new Mesh { name = name }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
        AssetDatabase.AddObjectToAsset(m, bank);
        return m;
    }

    /// <summary>Révolution d'un profil (y, rayon), facettes plates (style low-poly).</summary>
    static Mesh Lathe(string name, int sides, (float y, float r)[] prof)
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        for (int i = 0; i < prof.Length - 1; i++)
            for (int k = 0; k < sides; k++)
            {
                float a0 = k * Mathf.PI * 2f / sides, a1 = (k + 1) * Mathf.PI * 2f / sides;
                Vector3 P(int j, float a) => new Vector3(Mathf.Cos(a) * prof[j].r, prof[j].y, Mathf.Sin(a) * prof[j].r);
                int o = v.Count;
                v.Add(P(i, a0)); v.Add(P(i, a1)); v.Add(P(i + 1, a1)); v.Add(P(i + 1, a0));
                float u0 = k / (float)sides * 3f, u1 = (k + 1) / (float)sides * 3f;
                uv.Add(new Vector2(u0, prof[i].y)); uv.Add(new Vector2(u1, prof[i].y)); uv.Add(new Vector2(u1, prof[i + 1].y)); uv.Add(new Vector2(u0, prof[i + 1].y));
                t.AddRange(new[] { o, o + 2, o + 1, o, o + 3, o + 2 });
            }
        var m = new Mesh { name = name }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
        m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
        AssetDatabase.AddObjectToAsset(m, bank);
        return m;
    }

    static string Fire(Transform root)
    {
        var go = new GameObject("FirePuzzle"); go.transform.SetParent(root, false);
        var puzzle = go.AddComponent<FirePuzzle>();
        Set(puzzle, "element", (int)Element.Fire);
        var lit = EmissiveMaterial("M_LanternLit", new Color(1f, 0.62f, 0.25f), new Color(4f, 2.2f, 0.7f));
        var dark = AssetDatabase.LoadAssetAtPath<Material>(Gen + "/M_WindowDark.mat");
        string[] names = { "Lantern_Moss", "Lantern_Water", "Lantern_Sakura", "Lantern_Leaning", "Lantern_BigTree" };
        var lanterns = new Lantern[5];
        for (int id = 0; id < 5; id++)
        {
            var g = GameObject.Find("Island_Blockout/Lanterns/" + names[id]).transform;
            foreach (var c in g.GetComponents<Lantern>()) UnityEngine.Object.DestroyImmediate(c);
            foreach (var n in new[] { "Flame", "Smoke" }) { var o = g.Find(n); if (o) UnityEngine.Object.DestroyImmediate(o.gameObject); }
            var windows = new List<Renderer>();
            foreach (var r in g.GetComponentsInChildren<MeshRenderer>(true))
                if (r.sharedMaterial == dark || r.sharedMaterial == lit) windows.Add(r);

            var lgo = new GameObject("Flame"); lgo.transform.SetParent(g, false); lgo.transform.localPosition = new Vector3(0, 1.25f, 0);
            var light = lgo.AddComponent<Light>();
            light.type = LightType.Point; light.color = new Color(1f, 0.66f, 0.32f); light.range = 5f; light.intensity = 1.6f; light.shadows = LightShadows.None; light.enabled = false;

            var smoke = Particles("Smoke", g, new Vector3(0, 1.4f, 0), new Color(0.75f, 0.75f, 0.75f, 0.5f), petalMat, 12, 0.8f, 2.2f, 0.4f, 0.12f, 0.3f, -0.05f);

            var lan = g.gameObject.AddComponent<Lantern>();
            Set(lan, "id", id); SetArray(lan, "windows", windows.ToArray());
            Set(lan, "litMaterial", lit); Set(lan, "darkMaterial", dark);
            Set(lan, "flameLight", light); Set(lan, "smoke", smoke); Set(lan, "puzzle", puzzle);
            lanterns[id] = lan;
        }
        SetArray(puzzle, "lanterns", lanterns);
        var scroll = GameObject.Find("Interactables/Fire_Makimono");
        scroll.GetComponent<MeshRenderer>().sharedMaterial = MakimonoMaterial();
        Set(puzzle, "scroll", scroll.GetComponent<InspectableObject>());
        return "Feu : 5 lanternes, poème";
    }

    // =====================================================================
    // Vent
    // =====================================================================
    static string Wind(Transform root)
    {
        var bush = GameObject.Find("Island_Blockout/Trees/Sakura_Bush_East").transform;
        var go = new GameObject("WindPuzzle"); go.transform.SetParent(root, false);
        go.transform.position = bush.position;
        var puzzle = go.AddComponent<WindPuzzle>();
        Set(puzzle, "element", (int)Element.Wind);

        var specs = new (string name, Color c, float f)[]
        {
            ("Chime_Red", new Color(0.9f, 0.18f, 0.15f), 587.3f),
            ("Chime_Blue", new Color(0.2f, 0.45f, 0.95f), 784f),
            ("Chime_Gold", new Color(0.98f, 0.78f, 0.2f), 987.8f),
        };
        var chimes = new WindChime[3];
        for (int i = 0; i < 3; i++)
        {
            var t = GameObject.Find("Island_Blockout/Trees/" + specs[i].name).transform;
            foreach (var c in t.GetComponents<WindChime>()) UnityEngine.Object.DestroyImmediate(c);
            foreach (var c in t.GetComponents<AudioSource>()) UnityEngine.Object.DestroyImmediate(c);
            for (int k = t.childCount - 1; k >= 0; k--) UnityEngine.Object.DestroyImmediate(t.GetChild(k).gameObject);
            t.GetComponent<MeshRenderer>().enabled = false;
            // Lumières flottantes (référence References/colorsOrbs.png) : plus haut que les anciens carillons,
            // à hauteur de regard levé ; zone de visée élargie (la lumière bouge un peu)
            var mk = GameObject.Find("Markers/Wind_" + specs[i].name);
            t.position = (mk != null ? mk.transform.position : t.position) + Vector3.up * (0.55f + (i == 1 ? 0.25f : 0f));
            var sc = t.GetComponent<SphereCollider>(); if (sc != null) sc.radius = 1.3f;
            var inv = new Vector3(1f / t.localScale.x, 1f / t.localScale.y, 1f / t.localScale.z);

            var pivot = new GameObject("Orb").transform; pivot.SetParent(t, false); pivot.localScale = inv;
            var coreMat = EmissiveMaterial("M_Orb_" + i, Color.Lerp(specs[i].c, Color.white, 0.55f), specs[i].c * 1.6f, smooth: 0.2f);
            var core = GameObject.CreatePrimitive(PrimitiveType.Sphere); UnityEngine.Object.DestroyImmediate(core.GetComponent<Collider>());
            core.name = "Core"; core.transform.SetParent(pivot, false); core.transform.localScale = Vector3.one * 0.18f;
            var coreR = core.GetComponent<MeshRenderer>(); coreR.sharedMaterial = coreMat; coreR.shadowCastingMode = ShadowCastingMode.Off;
            // Halo : quad additif tourné vers la caméra par WindChime
            var haloGo = GameObject.CreatePrimitive(PrimitiveType.Quad); UnityEngine.Object.DestroyImmediate(haloGo.GetComponent<Collider>());
            haloGo.name = "Halo"; haloGo.transform.SetParent(pivot, false); haloGo.transform.localScale = Vector3.one * 0.6f;
            var haloR = haloGo.GetComponent<MeshRenderer>(); haloR.sharedMaterial = softDot; haloR.shadowCastingMode = ShadowCastingMode.Off; haloR.receiveShadows = false;
            // Traînée d'étincelles qui monte vers le ciel (en continu, monde : elle reste derrière la lumière)
            var trail = Particles("Trail", pivot, Vector3.zero, Color.Lerp(specs[i].c, Color.white, 0.25f), softDot, 0, 1.4f, 2.2f, 0.06f, 0.015f, 0.04f, -0.05f);
            { var m = trail.main; m.loop = true; m.playOnAwake = true; m.maxParticles = 120; m.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 0.5f);
              var em = trail.emission; em.rateOverTime = 30f; em.SetBursts(new ParticleSystem.Burst[0]);
              var sh = trail.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 3f; sh.radius = 0.02f; sh.rotation = new Vector3(-90f, 0, 0);
              var sz = trail.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0));
              var no = trail.noise; no.strength = 0.04f; no.frequency = 1.2f; }
            // Gerbe d'étincelles quand la lumière chante
            var sparks = Particles("Sparks", pivot, Vector3.zero, Color.Lerp(specs[i].c, Color.white, 0.3f), softDot, 36, 0.6f, 1.2f, 0.06f, 0.02f, 0.12f, 0.15f);
            { var m = sparks.main; m.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.6f); }

            t.gameObject.AddComponent<AudioSource>();
            var ch = t.gameObject.AddComponent<WindChime>();
            Set(ch, "index", i); Set(ch, "frequency", specs[i].f); Set(ch, "swingPivot", pivot);
            Set(ch, "glass", coreR); Set(ch, "halo", haloR); Set(ch, "trail", trail);
            Set(ch, "color", specs[i].c); Set(ch, "petals", sparks); Set(ch, "puzzle", puzzle);
            chimes[i] = ch;
        }
        SetArray(puzzle, "chimes", chimes);

        // Ancienne perche de bambou des fūrin : supprimée (les lumières flottent librement)
        var oldPole = GameObject.Find("Island_Blockout/Trees/Furin_Pole"); if (oldPole) UnityEngine.Object.DestroyImmediate(oldPole);

        var gust = Particles("GustPetals", go.transform, new Vector3(0, 3.5f, 0), new Color(1f, 0.8f, 0.82f, 1f), petalMat, 160, 4f, 4.5f, 0.05f, 0.015f, 2.8f, 0.07f);
        Set(puzzle, "gustPetals", gust);
        return "Vent : 3 lumières flottantes";
    }

    // =====================================================================
    // Terre
    // =====================================================================
    static string Earth(Transform root)
    {
        var go = new GameObject("EarthPuzzle"); go.transform.SetParent(root, false);
        var mk = GameObject.Find("Markers/Earth_Stele").transform;
        var shell = GameObject.Find("Dressing/Hill/CaveRock_Shell").GetComponent<MeshCollider>();
        Physics.SyncTransforms();
        float floor = mk.position.y;
        var outv = mk.forward; outv.y = 0; outv.Normalize();          // de la paroi vers la salle
        var right = Vector3.Cross(outv, Vector3.up);                 // vers la droite du joueur qui regarde la paroi
        const float Cs = 0.23f, Margin = 0.17f, Cy = 1.62f;          // case, bord gravé, hauteur du centre de la grille
        float P = 9 * Cs + 2 * Margin;                               // côté du panneau gravé

        // Paroi du fond : point le plus saillant derrière le panneau (le panneau la recouvre) et le plus creux (la dalle y plonge)
        float front = float.MinValue, back = float.MaxValue;
        for (float x = -P / 2 - 0.2f; x <= P / 2 + 0.2f; x += 0.12f)
            for (float y = -0.1f; y <= Cy + P / 2 + 0.3f; y += 0.12f)
            {
                var o = mk.position + right * x + Vector3.up * y + outv * 3f;
                if (!shell.Raycast(new Ray(o, -outv), out var hit, 6f)) continue;
                float d = Vector3.Dot(hit.point - mk.position, outv);
                front = Mathf.Max(front, d); back = Mathf.Min(back, d);
            }
        if (front == float.MinValue) { front = 0f; back = -0.5f; }
        var face = mk.position + outv * (front + 0.04f);              // plan avant du panneau (au sol)
        go.transform.SetPositionAndRotation(face, Quaternion.LookRotation(outv, Vector3.up));

        var stoneM = SteleMaterial(false, P);
        var carvedM = SteleMaterial(true, P);

        // Dalle de grès qui s'enfonce dans la roche
        float depth = front - back + 0.5f;
        var slab = GameObject.CreatePrimitive(PrimitiveType.Cube); slab.name = "Stele";
        slab.transform.SetParent(go.transform, false);
        slab.transform.localPosition = new Vector3(0, (Cy + P / 2 + 0.22f - 0.25f) / 2f, -depth / 2f + 0.001f);
        slab.transform.localScale = new Vector3(P + 0.34f, Cy + P / 2 + 0.22f + 0.25f, depth);
        slab.GetComponent<MeshRenderer>().sharedMaterial = stoneM;
        slab.isStatic = true;

        // Panneau gravé (face avant). Repère « grid » : +z s'enfonce dans la roche, le texte TMP se lit depuis la salle.
        var grid = new GameObject("Grid").transform; grid.SetParent(go.transform, false);
        grid.localPosition = new Vector3(0, Cy, 0.012f); grid.localRotation = Quaternion.Euler(0, 180f, 0);
        var panel = GameObject.CreatePrimitive(PrimitiveType.Quad); panel.name = "Carving";
        UnityEngine.Object.DestroyImmediate(panel.GetComponent<Collider>());
        panel.transform.SetParent(grid, false);
        panel.transform.localPosition = new Vector3(0, 0, -0.004f); panel.transform.localScale = new Vector3(P, P, 1);
        var carving = panel.GetComponent<MeshRenderer>(); carving.sharedMaterial = carvedM; carving.shadowCastingMode = ShadowCastingMode.Off;

        // Chiffres : creusés (départ) ou lumineux (joueur)
        var font = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/_Project/Art/Fonts/NotoSerifJP SDF.asset");
        var carvedTMP = TmpMaterial(font, "M_SudokuCarved", new Color(1f, 0.86f, 0.7f, 0.45f), 0.25f, -0.45f, 0f, 0.05f);
        var glowTMP = TmpMaterial(font, "M_SudokuGlow", new Color(1f, 0.5f, 0.12f, 0.75f), 0f, 0f, 0.45f, 0.8f);
        var cells = new TMPro.TextMeshPro[81];
        float fontSize = 0f;
        for (int i = 0; i < 81; i++)
        {
            var c = new GameObject("Cell_" + i, typeof(RectTransform)); c.transform.SetParent(grid, false);
            c.transform.localPosition = new Vector3((i % 9 - 4) * Cs, (4 - i / 9) * Cs, -0.008f);
            var t = c.AddComponent<TMPro.TextMeshPro>();
            t.font = font; t.fontSharedMaterial = carvedTMP;
            t.rectTransform.sizeDelta = new Vector2(Cs, Cs);
            t.alignment = TMPro.TextAlignmentOptions.Center;
            t.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            if (i == 0) { t.enableAutoSizing = true; t.fontSizeMin = 0.1f; t.fontSizeMax = 20f; t.rectTransform.sizeDelta = new Vector2(Cs * 0.72f, Cs * 0.72f); t.text = "8"; t.ForceMeshUpdate(); fontSize = t.fontSize; t.enableAutoSizing = false; t.rectTransform.sizeDelta = new Vector2(Cs, Cs); }
            t.fontSize = fontSize; t.text = "";
            t.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            cells[i] = t;
        }

        // Cadre de sélection
        var sel = GameObject.CreatePrimitive(PrimitiveType.Quad); sel.name = "Selector";
        UnityEngine.Object.DestroyImmediate(sel.GetComponent<Collider>());
        sel.transform.SetParent(grid, false); sel.transform.localScale = Vector3.one * Cs * 1.12f;
        var selR = sel.GetComponent<MeshRenderer>(); selR.sharedMaterial = SelectorMaterial(); selR.shadowCastingMode = ShadowCastingMode.Off; selR.enabled = false;

        // Lueur chaude devant la stèle (sans ombres)
        var lg = new GameObject("SteleLight"); lg.transform.SetParent(go.transform, false);
        lg.transform.localPosition = new Vector3(0, Cy + 0.25f, 1.8f);
        var light = lg.AddComponent<Light>(); light.type = LightType.Point; light.color = new Color(1f, 0.74f, 0.5f);
        light.intensity = 1.0f; light.range = 4.6f; light.shadows = LightShadows.None;

        float inner = RockFrame(go.transform, Cy, P / 2f + 0.02f, shell.GetComponent<MeshRenderer>().sharedMaterials[0]);
        Shimenawa(go.transform, new Vector3(0, Cy + inner + 0.24f, 0.22f), P + 0.6f);

        var puzzle = go.AddComponent<EarthPuzzle>();
        Set(puzzle, "element", (int)Element.Earth);
        Set(puzzle, "grid", grid); Set(puzzle, "cellSize", Cs);
        SetArray(puzzle, "cells", cells);
        Set(puzzle, "carvedMaterial", carvedTMP); Set(puzzle, "glowMaterial", glowTMP);
        Set(puzzle, "selector", selR); Set(puzzle, "carving", carving); Set(puzzle, "glowLight", light);
        // Vue rapprochée : toute la grille dans le champ (65° vertical), un peu de marge
        Set(puzzle, "viewDistance", (P / 2f + 0.12f) / Mathf.Tan(32.5f * Mathf.Deg2Rad));
        return $"Terre : stèle du sudoku (panneau {P:F2} m, paroi à {front:F2}/{back:F2} m, police {fontSize:F2})";
    }

    /// <summary>
    /// Rebord de roche irrégulier autour du panneau gravé (matériau des parois de la grotte) : la stèle semble taillée
    /// dans la paroi. Anneau en « super-ellipse » (carré arrondi) : lèvre en avant du panneau, puis la roche retombe dans la paroi.
    /// Renvoie la demi-taille intérieure.
    /// </summary>
    static float RockFrame(Transform parent, float cy, float half, Material rock)
    {
        const int NT = 96, NR = 6; const float Pw = 16f, W = 0.5f;
        float a = half * Mathf.Pow(2f, 1f / Pw);                   // la super-ellipse contient les coins du panneau
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        for (int i = 0; i < NT; i++)
        {
            float th = i * Mathf.PI * 2f / NT, c = Mathf.Cos(th), sn = Mathf.Sin(th);
            var dir = new Vector2(Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 2f / Pw), Mathf.Sign(sn) * Mathf.Pow(Mathf.Abs(sn), 2f / Pw));
            float wn = W * (0.45f + 1.1f * Mathf.PerlinNoise(i * 0.17f, 3.3f)) * (1f + 0.35f * Mathf.Sin(i * 0.9f));
            for (int k = 0; k < NR; k++)
            {
                float r = k / (float)(NR - 1);
                // profil : rentre vers le panneau (k=0), lèvre en avant (r≈0,2), puis plonge dans la paroi
                float z = k == 0 ? -0.01f : Mathf.Lerp(0.13f, -0.22f, Mathf.Pow((r - 0.2f) / 0.8f, 1.3f) * (r > 0.2f ? 1f : 0f));
                if (k == 1) z = 0.1f;
                float n1 = Mathf.PerlinNoise(i * 0.35f + 7f, k * 0.9f) - 0.5f, n2 = Mathf.PerlinNoise(i * 0.6f, k * 1.7f + 20f) - 0.5f;
                float rad = a + (k == 0 ? 0f : 0.03f + r * wn) + (k == 1 ? n1 * 0.06f : k > 1 ? n1 * 0.3f * r : 0f);
                v.Add(new Vector3(dir.x * rad, cy + dir.y * rad, z + (k > 0 ? n2 * (0.08f + 0.12f * r) : 0f)));
                uv.Add(new Vector2(th * 1.6f, r * 1.2f));
            }
        }
        for (int i = 0; i < NT; i++)
            for (int k = 0; k < NR - 1; k++)
            {
                int i2 = (i + 1) % NT;
                int a0 = i * NR + k, a1 = i * NR + k + 1, b0 = i2 * NR + k, b1 = i2 * NR + k + 1;
                t.AddRange(new[] { a0, a1, b0, b0, a1, b1 });
            }
        // Facettes (low-poly comme la coque) : sommets dédoublés par triangle
        var fv = new List<Vector3>(); var fuv = new List<Vector2>(); var ft = new List<int>();
        for (int i = 0; i < t.Count; i++) { fv.Add(v[t[i]]); fuv.Add(uv[t[i]]); ft.Add(i); }
        var m = new Mesh { name = "SteleFrame" }; m.SetVertices(fv); m.SetUVs(0, fuv); m.SetTriangles(ft, 0);
        m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
        AssetDatabase.AddObjectToAsset(m, bank);
        var g = new GameObject("RockFrame"); g.transform.SetParent(parent, false);
        g.AddComponent<MeshFilter>().sharedMesh = m;
        g.AddComponent<MeshRenderer>().sharedMaterial = rock;
        g.AddComponent<MeshCollider>().sharedMesh = m;
        g.isStatic = true;
        return a;
    }

    /// <summary>Corde sacrée (shimenawa) torsadée au-dessus de la stèle, avec quatre bandes de papier en zigzag (shide).</summary>
    static void Shimenawa(Transform parent, Vector3 center, float width)
    {
        var straw = Lit("M_Shimenawa", new Color(0.72f, 0.6f, 0.36f), 0.15f);
        var paper = Lit("M_Shide", new Color(0.95f, 0.94f, 0.9f), 0.2f);
        var g = new GameObject("Shimenawa").transform; g.SetParent(parent, false); g.localPosition = center;
        // Deux torons qui s'enroulent, corde qui pend légèrement
        for (int s = 0; s < 2; s++)
        {
            var pts = new List<Vector3>();
            for (int i = 0; i <= 48; i++)
            {
                float f = i / 48f, x = (f - 0.5f) * width, sag = -0.09f * (1f - Mathf.Pow(2f * f - 1f, 2f));
                float a = f * Mathf.PI * 14f + s * Mathf.PI, r = 0.035f * (1f - 0.35f * Mathf.Abs(2f * f - 1f));
                pts.Add(new Vector3(x, sag + Mathf.Sin(a) * r, Mathf.Cos(a) * r));
            }
            var tube = new GameObject("Strand").AddComponent<MeshFilter>(); tube.transform.SetParent(g, false);
            tube.sharedMesh = Tube(pts, i => 0.045f * (1f - 0.35f * Mathf.Abs(2f * i - 1f)), 7);
            tube.gameObject.AddComponent<MeshRenderer>().sharedMaterial = straw;
        }
        foreach (float f in new[] { 0.2f, 0.4f, 0.6f, 0.8f })
        {
            float x = (f - 0.5f) * width, sag = -0.09f * (1f - Mathf.Pow(2f * f - 1f, 2f));
            var shide = new GameObject("Shide").AddComponent<MeshFilter>(); shide.transform.SetParent(g, false);
            shide.transform.localPosition = new Vector3(x, sag - 0.04f, -0.05f);
            shide.sharedMesh = Zigzag();
            var r = shide.gameObject.AddComponent<MeshRenderer>(); r.sharedMaterial = paper; r.shadowCastingMode = ShadowCastingMode.Off;
        }
    }

    static Mesh zigzag;
    /// <summary>Bande de papier pliée en zigzag (4 segments qui descendent en alternant), visible des deux côtés.</summary>
    static Mesh Zigzag()
    {
        if (zigzag != null) return zigzag;
        var v = new List<Vector3>(); var t = new List<int>();
        float w = 0.04f, h = 0.05f, x = 0f;
        for (int side = 0; side < 2; side++)
        {
            x = 0f;
            for (int k = 0; k < 3; k++)
            {
                float y0 = -k * h, y1 = y0 - h, z = side == 0 ? 0.001f : -0.001f;
                int b = v.Count;
                v.Add(new Vector3(x, y0, z)); v.Add(new Vector3(x + w, y0, z)); v.Add(new Vector3(x + w, y1, z)); v.Add(new Vector3(x, y1, z));
                if (side == 0) t.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
                else t.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
                x += (k % 2 == 0 ? 1f : -1f) * w * 0.5f;
            }
        }
        zigzag = new Mesh { name = "Shide" }; zigzag.SetVertices(v); zigzag.SetTriangles(t, 0); zigzag.RecalculateNormals(); zigzag.RecalculateBounds();
        AssetDatabase.AddObjectToAsset(zigzag, bank);
        return zigzag;
    }

    /// <summary>Tube le long d'une polyligne (rayon fonction de l'abscisse relative 0..1).</summary>
    static Mesh Tube(List<Vector3> pts, Func<float, float> radius, int sides)
    {
        var v = new List<Vector3>(); var t = new List<int>();
        for (int i = 0; i < pts.Count; i++)
        {
            var dir = (pts[Mathf.Min(i + 1, pts.Count - 1)] - pts[Mathf.Max(i - 1, 0)]).normalized;
            var n1 = Vector3.Cross(dir, Vector3.forward).normalized; var n2 = Vector3.Cross(dir, n1);
            float r = radius(i / (float)(pts.Count - 1));
            for (int k = 0; k < sides; k++) { float a = k * Mathf.PI * 2f / sides; v.Add(pts[i] + (n1 * Mathf.Cos(a) + n2 * Mathf.Sin(a)) * r); }
        }
        for (int i = 0; i < pts.Count - 1; i++)
            for (int k = 0; k < sides; k++)
            {
                int a = i * sides + k, b = i * sides + (k + 1) % sides, c = a + sides, d = b + sides;
                t.AddRange(new[] { a, c, b, b, c, d });
            }
        var m = new Mesh { name = "Tube" }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
        AssetDatabase.AddObjectToAsset(m, bank);
        return m;
    }

    static Material Lit(string name, Color c, float smooth)
    {
        string path = Gen + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Cull", 0f);
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Copie du matériau de la police avec un « underlay » (liseré clair décalé = arête taillée, ou halo lumineux).</summary>
    static Material TmpMaterial(TMPro.TMP_FontAsset font, string name, Color underlay, float offX, float offY, float dilate, float softness)
    {
        string path = Gen + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(font.material); AssetDatabase.CreateAsset(m, path); }
        else { m.shader = font.material.shader; m.CopyPropertiesFromMaterial(font.material); }
        m.EnableKeyword("UNDERLAY_ON");
        m.SetColor("_UnderlayColor", underlay);
        m.SetFloat("_UnderlayOffsetX", offX); m.SetFloat("_UnderlayOffsetY", offY);
        m.SetFloat("_UnderlayDilate", dilate); m.SetFloat("_UnderlaySoftness", softness);
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Cadre carré lumineux (additif) pour la case sélectionnée.</summary>
    static Material SelectorMaterial()
    {
        string tPath = Gen + "/T_SudokuSelect.png";
        if (!File.Exists(tPath))
        {
            const int N = 64;
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = Mathf.Abs((x + 0.5f) / N * 2f - 1f), v = Mathf.Abs((y + 0.5f) / N * 2f - 1f);
                    float edge = Mathf.Max(u, v);                                  // 1 au bord
                    float a = Mathf.Clamp01(1f - Mathf.Abs(edge - 0.86f) / 0.12f);  // trait du cadre
                    a = Mathf.Max(a * a, 0.12f * (1f - edge));                      // léger voile au centre
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true); tex.SetPixels32(px); tex.Apply();
            File.WriteAllBytes(tPath, tex.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(tPath);
            var ti = (TextureImporter)AssetImporter.GetAtPath(tPath); ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.SaveAndReimport();
        }
        var m = SoftDotMaterial("M_SudokuSelect", additive: true);
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tPath));
        m.SetColor("_BaseColor", new Color(1f, 0.75f, 0.35f, 0.8f));
        EditorUtility.SetDirty(m);
        return m;
    }

    // Grès de la stèle : relief (h) → albédo, normal map, et masque d'émission des traits gravés
    static float SteleHeight(float x, float y, float P, bool grid)
    {
        // Strates et grain
        float h = 1f - 0.08f * Mathf.PerlinNoise(x * 6f + 11f, y * 6f + 3f) - 0.04f * Mathf.PerlinNoise(x * 30f, y * 30f);
        h -= 0.05f * Mathf.Abs(Mathf.Sin(y * 23f + 2.5f * Mathf.PerlinNoise(x * 1.5f, y * 1.5f)));
        // Éclats creusés
        float pit = Mathf.PerlinNoise(x * 14f + 40f, y * 14f + 9f);
        if (pit > 0.72f) h -= (pit - 0.72f) * 1.6f;
        if (!grid) return h;
        const float Cs = 0.23f;
        float half = 4.5f * Cs;
        float Groove(float d, float w) => Mathf.Clamp01(1f - Mathf.Max(0f, d - w) / 0.004f);   // 1 dans le sillon, fondu de 4 mm
        float g = 0f;
        if (Mathf.Abs(x) <= half + 0.012f && Mathf.Abs(y) <= half + 0.012f)
            for (int k = 0; k <= 9; k++)
            {
                float w = k % 3 == 0 ? 0.011f : 0.0045f;
                float p = -half + k * Cs;
                g = Mathf.Max(g, Groove(Mathf.Abs(x - p), w), Groove(Mathf.Abs(y - p), w));
            }
        // Liseré extérieur gravé
        float frame = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y));
        g = Mathf.Max(g, Groove(Mathf.Abs(frame - (half + 0.085f)), 0.006f));
        return Mathf.Lerp(h, h * 0.25f, g);
    }

    static Material SteleMaterial(bool grid, float P)
    {
        string n = grid ? "SteleCarved" : "SteleStone";
        string tA = Gen + $"/T_{n}.png", tN = Gen + $"/T_{n}_N.png", tE = Gen + "/T_SteleCarved_E.png";
        if (!File.Exists(tA) || !File.Exists(tN) || (grid && !File.Exists(tE)))
        {
            const int N = 1024;
            float size = grid ? P : 1.2f;                       // la dalle répète un carré de 1,2 m sur chaque face
            var hm = new float[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                    hm[y * N + x] = SteleHeight(((x + 0.5f) / N - 0.5f) * size, ((y + 0.5f) / N - 0.5f) * size, P, grid);
            var alb = new Color32[N * N]; var nrm = new Color32[N * N]; var emi = new Color32[N * N];
            float px = size / N;
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float h = hm[y * N + x];
                    float hx = hm[y * N + Mathf.Min(x + 1, N - 1)] - hm[y * N + Mathf.Max(x - 1, 0)];
                    float hy = hm[Mathf.Min(y + 1, N - 1) * N + x] - hm[Mathf.Max(y - 1, 0) * N + x];
                    var nv = new Vector3(-hx * 0.0035f / px, -hy * 0.0035f / px, 1f).normalized;
                    nrm[y * N + x] = new Color32((byte)((nv.x * 0.5f + 0.5f) * 255), (byte)((nv.y * 0.5f + 0.5f) * 255), (byte)((nv.z * 0.5f + 0.5f) * 255), 255);
                    float wx = ((x + 0.5f) / N - 0.5f) * size, wy = ((y + 0.5f) / N - 0.5f) * size;
                    float tint = Mathf.PerlinNoise(wx * 2.2f + 5f, wy * 2.2f);
                    var c = Color.Lerp(new Color(0.52f, 0.38f, 0.29f), new Color(0.63f, 0.5f, 0.39f), tint);
                    c *= 0.3f + 0.7f * Mathf.Clamp01(h);
                    alb[y * N + x] = c; alb[y * N + x].a = 255;
                    byte e = (byte)(Mathf.Clamp01((0.75f - h) * 2.2f) * 255);
                    emi[y * N + x] = new Color32(e, e, e, 255);
                }
            void Save(string path, Color32[] data, bool normal, bool linear)
            {
                var tex = new Texture2D(N, N, TextureFormat.RGBA32, true, linear); tex.SetPixels32(data); tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                ti.maxTextureSize = grid ? 1024 : 512; ti.wrapMode = grid ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                if (normal) ti.textureType = TextureImporterType.NormalMap;
                ti.SaveAndReimport();
            }
            Save(tA, alb, false, false); Save(tN, nrm, true, true);
            if (grid) Save(tE, emi, false, false);
        }
        string mPath = Gen + $"/M_{n}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(mPath);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, mPath); }
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tA));
        m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", 0.12f);
        m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tN)); m.SetFloat("_BumpScale", 1f); m.EnableKeyword("_NORMALMAP");
        if (grid)
        {
            // Émission jamais noire (sinon URP retire _EMISSION et la variante manque au build WebGL, voir SegmentMaterial)
            m.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tE));
            m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(0.02f, 0.012f, 0.004f));
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        else m.SetTextureScale("_BaseMap", Vector2.one);
        EditorUtility.SetDirty(m);
        return m;
    }

    // =====================================================================
    // Outils
    // =====================================================================
    static GameObject Disc(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material m)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());
        g.name = name; g.transform.SetParent(parent, false);
        g.transform.localPosition = localPos; g.transform.localScale = localScale;
        var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off;
        return g;
    }

    static GameObject Child(string name, Transform parent, PrimitiveType type, Vector3 localPos, Vector3 localScale, Material m)
    {
        var g = GameObject.CreatePrimitive(type);
        UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());
        g.name = name; g.transform.SetParent(parent, false);
        g.transform.localPosition = localPos; g.transform.localScale = localScale;
        g.GetComponent<MeshRenderer>().sharedMaterial = m;
        return g;
    }

    static ParticleSystem Particles(string name, Transform parent, Vector3 localPos, Color color, Material mat, int burst,
        float lifeMin, float lifeMax, float size, float sizeVar, float spread, float gravity)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = localPos;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false; main.loop = false; main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(size - sizeVar, size + sizeVar);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        main.startColor = color;
        main.gravityModifier = gravity;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = burst * 2;
        var em = ps.emission; em.rateOverTime = 0f; em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)burst) });
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = spread;
        var noise = ps.noise; noise.enabled = true; noise.strength = 0.35f; noise.frequency = 0.6f;
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off;
        return ps;
    }

    static Material SoftDotMaterial(string name, bool additive)
    {
        string tPath = Gen + "/T_SoftDot.png";
        if (!File.Exists(tPath))
        {
            const int N = 64;
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(N / 2f, N / 2f)) / (N / 2f);
                    byte a = (byte)(Mathf.Clamp01(1f - d * d) * 255);
                    px[y * N + x] = new Color32(255, 255, 255, a);
                }
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true); tex.SetPixels32(px); tex.Apply();
            File.WriteAllBytes(tPath, tex.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(tPath);
            var ti = (TextureImporter)AssetImporter.GetAtPath(tPath); ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.SaveAndReimport();
        }
        string path = Gen + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(m, path); }
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tPath));
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", additive ? 2f : 0f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetColor("_BaseColor", additive ? new Color(2f, 2f, 2f, 1f) : Color.white);
        m.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Papier du rouleau : colonnes de « calligraphie » au pinceau (traits épais irréguliers) et sceau rouge.</summary>
    static Material MakimonoMaterial()
    {
        string tPath = Gen + "/T_Makimono.png";
        if (!File.Exists(tPath))
        {
            const int W = 256, H = 512;
            var px = new Color[W * H];
            for (int i = 0; i < px.Length; i++) { float n = Mathf.PerlinNoise(i % W * 0.04f, i / W * 0.04f); px[i] = new Color(0.9f + 0.04f * n, 0.85f + 0.04f * n, 0.72f + 0.04f * n); }
            var r = new System.Random(8);
            void Stroke(float x0, float y0, float x1, float y1, float w)
            {
                for (float t = 0; t <= 1f; t += 0.01f)
                {
                    float x = Mathf.Lerp(x0, x1, t), y = Mathf.Lerp(y0, y1, t), ww = w * (1.1f - 0.6f * t);
                    for (int dy = -(int)ww; dy <= (int)ww; dy++)
                        for (int dx = -(int)ww; dx <= (int)ww; dx++)
                        {
                            int X = (int)x + dx, Y = (int)y + dy;
                            if (X < 0 || Y < 0 || X >= W || Y >= H || dx * dx + dy * dy > ww * ww) continue;
                            px[Y * W + X] = Color.Lerp(px[Y * W + X], new Color(0.08f, 0.07f, 0.07f), 0.85f);
                        }
                }
            }
            // 5 colonnes de signes (lecture de droite à gauche, de haut en bas)
            for (int col = 0; col < 5; col++)
            {
                float cx = W - 34 - col * 44;
                for (float y = H - 40; y > 70; y -= 30 + r.Next(12))
                    for (int s = 0; s < 3 + r.Next(3); s++)
                    {
                        float ox = (float)r.NextDouble() * 20 - 10, oy = (float)r.NextDouble() * 18 - 9;
                        float ang = (float)(r.NextDouble() * Mathf.PI);
                        float len = 6 + (float)r.NextDouble() * 9;
                        Stroke(cx + ox, y + oy, cx + ox + Mathf.Cos(ang) * len, y + oy + Mathf.Sin(ang) * len, 1.6f + (float)r.NextDouble() * 1.3f);
                    }
            }
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { float dx = x - 30, dy = y - 46; if (dx * dx + dy * dy < 15 * 15) px[y * W + x] = new Color(0.78f, 0.14f, 0.1f); }
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, true); tex.SetPixels(px); tex.Apply();
            File.WriteAllBytes(tPath, tex.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(tPath);
        }
        string mPath = Gen + "/M_Makimono.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(mPath);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, mPath); }
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tPath)); m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", 0.1f);
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Pétale de cerisier (goutte arrondie avec une petite encoche), blanc rosé.</summary>
    static Texture2D PetalTexture()
    {
        string tPath = Gen + "/T_Petal.png";
        if (!File.Exists(tPath))
        {
            const int N = 64;
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N;          // v : base (0) → pointe (1)
                    float half = 0.62f * Mathf.Sin(Mathf.PI * Mathf.Pow(v, 0.8f)) * (v < 0.15f ? v / 0.15f : 1f);
                    bool notch = v > 0.86f && Mathf.Abs(u) < (v - 0.86f) * 1.6f;
                    float e = Mathf.Abs(u) / Mathf.Max(half, 1e-3f);
                    float a = notch ? 0f : Mathf.Clamp01((1f - e) * 6f);
                    var c = Color.Lerp(new Color(1f, 1f, 1f), new Color(1f, 0.82f, 0.86f), v);
                    px[y * N + x] = new Color(c.r, c.g, c.b, a);
                }
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true); tex.SetPixels32(px); tex.Apply();
            File.WriteAllBytes(tPath, tex.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(tPath);
            var ti = (TextureImporter)AssetImporter.GetAtPath(tPath); ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(tPath);
    }

    static Material EmissiveMaterial(string name, Color baseColor, Color emission, float smooth = 0.3f)
    {
        string path = Gen + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", baseColor); m.SetFloat("_Smoothness", smooth);
        // Émission : RealtimeEmissive (sans effet ici, pas de GI temps réel) et jamais une couleur noire.
        // Avec None ou une émission noire, la revalidation URP des matériaux retire _EMISSION : la variante
        // disparaît du build WebGL et rien ne brille (lanternes, fūrin, lueurs pilotées par script).
        if (emission.maxColorComponent < 0.002f) emission = new Color(0.002f, 0.002f, 0.002f);
        m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emission);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(m);
        return m;
    }

    static void Set(UnityEngine.Object target, string field, object value)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(field);
        if (p == null) throw new Exception($"Champ introuvable : {target.GetType().Name}.{field}");
        switch (value)
        {
            case UnityEngine.Object o: p.objectReferenceValue = o; break;
            case int i when p.propertyType == SerializedPropertyType.Enum: p.enumValueIndex = i; break;
            case int i: p.intValue = i; break;
            case float f: p.floatValue = f; break;
            case Color c: p.colorValue = c; break;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetArray<T>(UnityEngine.Object target, string field, T[] values) where T : UnityEngine.Object
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(field);
        p.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
