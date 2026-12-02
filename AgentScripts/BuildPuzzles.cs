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
    static string Water(Transform root)
    {
        var go = new GameObject("WaterPuzzle"); go.transform.SetParent(root, false);
        var puzzle = go.AddComponent<WaterPuzzle>();
        Set(puzzle, "element", (int)Element.Water);
        var flowerMesh = LotusFlower();
        var flowerMat = AssetDatabase.LoadAssetAtPath<Material>(Gen + "/M_LotusBud.mat");

        // Lotus : l'arc va de l'ouest (i=0) à l'est (i=6). Vus du ponton face au sud, l'est est à gauche :
        // indice de l'énigme (gauche → droite) = 6 − i.
        var pond = GameObject.Find("Island_Blockout/Pond").transform;
        var lotuses = new Lotus[7];
        for (int i = 0; i < 7; i++)
        {
            var t = pond.Find("Lotus_" + i);
            foreach (var c in t.GetComponents<Lotus>()) UnityEngine.Object.DestroyImmediate(c);
            var oldF = t.Find("Flower"); if (oldF) UnityEngine.Object.DestroyImmediate(oldF.gameObject);
            var bud = t.Find("Bud");
            var flower = new GameObject("Flower").transform;
            flower.SetParent(t, false);
            flower.localScale = bud.localScale;   // même compensation d'échelle que le bouton
            flower.localPosition = new Vector3(0, -0.15f, 0);
            flower.gameObject.AddComponent<MeshFilter>().sharedMesh = flowerMesh;
            flower.gameObject.AddComponent<MeshRenderer>().sharedMaterial = flowerMat;
            var lotus = t.gameObject.AddComponent<Lotus>();
            Set(lotus, "index", 6 - i); Set(lotus, "bud", bud); Set(lotus, "flower", flower); Set(lotus, "puzzle", puzzle);
            lotuses[6 - i] = lotus;
        }
        SetArray(puzzle, "lotuses", lotuses);

        // Plaque : 7 cupules sombres + 7 lueurs (gauche → droite vues face au sud = de +x vers −x)
        var plate = GameObject.Find("Interactables/Water_StonePlate").transform;
        for (int k = plate.childCount - 1; k >= 0; k--) UnityEngine.Object.DestroyImmediate(plate.GetChild(k).gameObject);
        var ps = plate.lossyScale;
        var dark = AssetDatabase.LoadAssetAtPath<Material>(Gen + "/M_WindowDark.mat");
        var plateDots = new Renderer[7];
        for (int j = 0; j < 7; j++)
        {
            float wx = 0.27f - j * 0.09f;   // mètres, de +x vers −x
            var cup = Disc("Cupule_" + j, plate, new Vector3(wx / ps.x, 0.5f + 0.004f / ps.y, 0), new Vector3(0.055f / ps.x, 0.004f / ps.y, 0.055f / ps.z), dark);
            var glow = Disc("Lueur_" + j, plate, new Vector3(wx / ps.x, 0.5f + 0.01f / ps.y, 0), new Vector3(0.075f / ps.x, 0.002f / ps.y, 0.075f / ps.z), softDot);
            plateDots[j] = glow.GetComponent<Renderer>();
        }
        SetArray(puzzle, "plateDots", plateDots);

        // Reflet : rangée de points lumineux sur l'eau, au sud du bout du ponton (gauche = est)
        var vp = GameObject.Find("Markers/Water_ViewPoint").transform;
        var refl = new GameObject("Reflection").transform; refl.SetParent(go.transform, false);
        var reflDots = new Renderer[7];
        for (int j = 0; j < 7; j++)
        {
            var p = new Vector3(vp.position.x + 1.8f - j * 0.6f, 0.035f, vp.position.z - 5.2f);   // au-delà des lotus
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
            q.name = "Dot_" + j; q.transform.SetParent(refl, false);
            q.transform.SetPositionAndRotation(p, Quaternion.Euler(90, 0, 0));
            q.transform.localScale = Vector3.one * 0.45f;
            var r = q.GetComponent<MeshRenderer>(); r.sharedMaterial = softDot; r.shadowCastingMode = ShadowCastingMode.Off;
            reflDots[j] = r;
        }
        SetArray(puzzle, "reflectionDots", reflDots);
        Set(puzzle, "plate", plate.GetComponent<InspectableObject>());
        Set(puzzle, "viewPoint", vp);
        return "Eau : 7 lotus, plaque, reflet";
    }

    static Mesh LotusFlower()
    {
        // Fleur ouverte : deux couronnes de pétales en coupe, cœur jaune approximé par le centre
        var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
        void Petal(float ang, float tilt, float len, float wid, float y0)
        {
            var dir = Quaternion.Euler(0, ang, 0) * Vector3.forward;
            var side = Vector3.Cross(Vector3.up, dir);
            var up = Quaternion.AngleAxis(-tilt, side) * dir;
            int i0 = v.Count;
            var basePt = new Vector3(0, y0, 0);
            v.Add(basePt); v.Add(basePt + up * len * 0.5f + side * wid); v.Add(basePt + up * len); v.Add(basePt + up * len * 0.5f - side * wid);
            var nn = Vector3.Cross(side, up).normalized; if (nn.y < 0) nn = -nn;
            for (int k = 0; k < 4; k++) n.Add(nn);
            t.AddRange(new[] { i0, i0 + 1, i0 + 2, i0, i0 + 2, i0 + 3, i0, i0 + 2, i0 + 1, i0, i0 + 3, i0 + 2 });
        }
        for (int i = 0; i < 8; i++) Petal(i * 45f, 25f, 0.36f, 0.1f, 0.12f);
        for (int i = 0; i < 6; i++) Petal(i * 60f + 30f, 55f, 0.3f, 0.09f, 0.14f);
        var m = new Mesh { name = "LotusFlower" };
        m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0); m.RecalculateBounds();
        AssetDatabase.AddObjectToAsset(m, bank);
        return m;
    }

    // =====================================================================
    // Feu
    // =====================================================================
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
        var bellMesh = Bell();
        var paper = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Blockout/M_Paper.mat");
        var chimes = new WindChime[3];
        for (int i = 0; i < 3; i++)
        {
            var t = GameObject.Find("Island_Blockout/Trees/" + specs[i].name).transform;
            foreach (var c in t.GetComponents<WindChime>()) UnityEngine.Object.DestroyImmediate(c);
            foreach (var c in t.GetComponents<AudioSource>()) UnityEngine.Object.DestroyImmediate(c);
            for (int k = t.childCount - 1; k >= 0; k--) UnityEngine.Object.DestroyImmediate(t.GetChild(k).gameObject);
            t.GetComponent<MeshRenderer>().enabled = false;
            var inv = new Vector3(1f / t.localScale.x, 1f / t.localScale.y, 1f / t.localScale.z);

            // Pivot non mis à l'échelle au point d'attache (au-dessus du verre)
            var pivot = new GameObject("Pivot").transform; pivot.SetParent(t, false);
            pivot.localScale = inv * 1.5f; pivot.localPosition = new Vector3(0, 0.6f, 0);   // fūrin 1,5× plus grand : lisible de loin
            var glassMat = EmissiveMaterial("M_Furin_" + i, specs[i].c * 0.85f, specs[i].c * 0.2f, smooth: 0.9f);
            Child("String", pivot, PrimitiveType.Cylinder, new Vector3(0, 0.2f, 0), new Vector3(0.008f, 0.2f, 0.008f), paper);
            var bell = new GameObject("Glass"); bell.transform.SetParent(pivot, false);
            bell.AddComponent<MeshFilter>().sharedMesh = bellMesh;
            var bellR = bell.AddComponent<MeshRenderer>(); bellR.sharedMaterial = glassMat;
            Child("Tongue", pivot, PrimitiveType.Cylinder, new Vector3(0, -0.12f, 0), new Vector3(0.006f, 0.08f, 0.006f), paper);
            var strip = Child("Tanzaku", pivot, PrimitiveType.Cube, new Vector3(0, -0.36f, 0), new Vector3(0.07f, 0.24f, 0.004f), glassMat);

            var petals = Particles("Petals", t, new Vector3(0, 3.5f, 0), new Color(1f, 0.78f, 0.8f, 1f), petalMat, 40, 2.6f, 4f, 0.05f, 0.015f, 1.1f, 0.1f);
            petals.transform.localScale = inv;

            t.gameObject.AddComponent<AudioSource>();
            var ch = t.gameObject.AddComponent<WindChime>();
            Set(ch, "index", i); Set(ch, "frequency", specs[i].f); Set(ch, "swingPivot", pivot);
            Set(ch, "glass", bellR); Set(ch, "color", specs[i].c); Set(ch, "petals", petals); Set(ch, "puzzle", puzzle);
            chimes[i] = ch;
        }
        SetArray(puzzle, "chimes", chimes);

        // Perche de bambou qui porte les trois carillons et s'enfonce dans le buisson
        var oldPole = GameObject.Find("Island_Blockout/Trees/Furin_Pole"); if (oldPole) UnityEngine.Object.DestroyImmediate(oldPole);
        var a = chimes[0].transform.position + Vector3.up * 0.42f; var b = chimes[2].transform.position + Vector3.up * 0.42f;
        var dir = (b - a).normalized; var toBush = bush.position - (a + b) / 2f; toBush.y = 0;
        var start = a - dir * 0.4f; var end = b + dir * 0.4f + toBush.normalized * 0.6f;
        var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        UnityEngine.Object.DestroyImmediate(pole.GetComponent<Collider>());
        pole.name = "Furin_Pole"; pole.transform.SetParent(bush.parent, true);
        pole.transform.position = (start + end) / 2f;
        pole.transform.rotation = Quaternion.FromToRotation(Vector3.up, (end - start).normalized);
        pole.transform.localScale = new Vector3(0.05f, Vector3.Distance(start, end) / 2f, 0.05f);
        pole.GetComponent<MeshRenderer>().sharedMaterial = EmissiveMaterial("M_Bamboo", new Color(0.62f, 0.6f, 0.32f), Color.black, smooth: 0.5f);

        var gust = Particles("GustPetals", go.transform, new Vector3(0, 3.5f, 0), new Color(1f, 0.8f, 0.82f, 1f), petalMat, 160, 4f, 4.5f, 0.05f, 0.015f, 2.8f, 0.07f);
        Set(puzzle, "gustPetals", gust);
        return "Vent : 3 carillons";
    }

    static Mesh Bell()
    {
        // Cloche de verre : demi-sphère ouverte vers le bas, double face
        const int S = 16, R = 6;
        var v = new List<Vector3>(); var t = new List<int>();
        for (int r = 0; r <= R; r++)
        {
            float a = r / (float)R * Mathf.PI * 0.5f;
            for (int s = 0; s <= S; s++)
            {
                float b = s / (float)S * Mathf.PI * 2f;
                v.Add(new Vector3(Mathf.Cos(b) * Mathf.Sin(a) * 0.09f, Mathf.Cos(a) * 0.08f, Mathf.Sin(b) * Mathf.Sin(a) * 0.09f));
            }
        }
        for (int r = 0; r < R; r++)
            for (int s = 0; s < S; s++)
            {
                int a = r * (S + 1) + s, b = a + 1, c = a + S + 1, d = c + 1;
                t.AddRange(new[] { a, b, c, b, d, c, a, c, b, b, c, d });
            }
        var m = new Mesh { name = "FurinBell" };
        m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
        AssetDatabase.AddObjectToAsset(m, bank);
        return m;
    }

    // =====================================================================
    // Terre
    // =====================================================================
    static string Earth(Transform root)
    {
        var go = new GameObject("EarthPuzzle"); go.transform.SetParent(root, false);
        var puzzle = go.AddComponent<EarthPuzzle>();
        Set(puzzle, "element", (int)Element.Earth);

        var vp = GameObject.Find("Markers/Torii_ViewPoint").transform;
        var fwd = vp.forward; fwd.y = 0; fwd.Normalize();
        var right = Vector3.Cross(Vector3.up, fwd);
        var center = vp.position + fwd * 1.9f;
        float yaw = Mathf.Atan2(-fwd.x, -fwd.z) * Mathf.Rad2Deg;   // face avant (+z local) tournée vers le joueur

        var blocks = new EarthBlock[4]; var engr = new Renderer[4];
        for (int i = 0; i < 4; i++)
        {
            var b = GameObject.Find("Island_Blockout/Runes/Earth_Block_" + i).transform;
            foreach (var c in b.GetComponents<EarthBlock>()) UnityEngine.Object.DestroyImmediate(c);
            for (int k = b.childCount - 1; k >= 0; k--) UnityEngine.Object.DestroyImmediate(b.GetChild(k).gameObject);
            var p = center + right * (i - 1.5f) * 0.82f;
            Physics.Raycast(p + Vector3.up * 5f, Vector3.down, out var hit, 20f, ~0, QueryTriggerInteraction.Ignore);
            b.SetPositionAndRotation(new Vector3(p.x, hit.point.y + 0.36f, p.z), Quaternion.Euler(0, yaw, 0));

            var pivot = new GameObject("Engraving").transform; pivot.SetParent(b, false);
            pivot.localPosition = new Vector3(0, 0, 0.503f);
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
            q.name = "Line"; q.transform.SetParent(pivot, false);
            q.transform.localRotation = Quaternion.Euler(0, 180, 0);
            q.transform.localScale = Vector3.one * 0.94f;
            var r = q.GetComponent<MeshRenderer>(); r.sharedMaterial = SegmentMaterial(i); r.shadowCastingMode = ShadowCastingMode.Off;

            var eb = b.gameObject.AddComponent<EarthBlock>();
            Set(eb, "index", i); Set(eb, "engraving", pivot); Set(eb, "puzzle", puzzle);
            blocks[i] = eb; engr[i] = r;
        }
        SetArray(puzzle, "blocks", blocks);
        SetArray(puzzle, "engravings", engr);

        // Estampe : la silhouette complète sur papier
        var print = GameObject.Find("Interactables/Earth_Print");
        print.GetComponent<MeshRenderer>().sharedMaterial = PrintMaterial();
        print.GetComponent<InspectableObject>().SetDescription("insp.print.desc");
        return "Terre : 4 blocs, estampe";
    }

    /// <summary>Silhouette de la montagne sur x ∈ [0, 4] (4 blocs) : pentes concaves, sommet tronqué au centre.</summary>
    static float Silhouette(float x)
    {
        float d = Mathf.Abs(x - 2f) / 2f;                    // 0 au sommet, 1 aux bords
        float top = 0.82f, baseY = 0.18f;
        float y = baseY + (top - baseY) * Mathf.Pow(Mathf.Clamp01(1f - Mathf.Max(0f, d - 0.05f) / 0.95f), 1.9f);
        return y + 0.015f * Mathf.Sin(x * 9f) * (1f - d);   // petites aspérités, asymétriques
    }

    static Material SegmentMaterial(int i)
    {
        string tPath = Gen + $"/T_EarthSegment_{i}.png";
        if (!File.Exists(tPath))
        {
            const int N = 256;
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float fx = i + (x + 0.5f) / N, fy = (y + 0.5f) / N;
                    // Distance verticale approximative à la courbe (gradient pour une épaisseur régulière)
                    float sy = Silhouette(fx), slope = (Silhouette(fx + 0.01f) - Silhouette(fx - 0.01f)) / 0.02f;
                    float dist = Mathf.Abs(fy - sy) / Mathf.Sqrt(1f + slope * slope * 0.0625f);
                    float a = Mathf.Clamp01((0.028f - dist) * 120f);
                    // Petite marque du sommet enneigé sur les deux blocs centraux : repère d'orientation
                    if ((i == 1 || i == 2) && fy > sy - 0.13f && fy < sy - 0.06f && Mathf.Abs(fx - 2f) < 0.35f && ((int)(fx * 40f) % 2 == 0)) a = Mathf.Max(a, 0.9f);
                    byte g = (byte)(40 + 25 * Mathf.PerlinNoise(x * 0.1f, y * 0.1f));
                    px[y * N + x] = new Color32(g, g, (byte)(g - 5), (byte)(a * 255));
                }
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true);
            tex.SetPixels32(px); tex.Apply();
            File.WriteAllBytes(tPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(tPath);
            var ti = (TextureImporter)AssetImporter.GetAtPath(tPath);
            ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.mipMapsPreserveCoverage = true; ti.alphaTestReferenceValue = 0.5f;
            ti.SaveAndReimport();
        }
        string mPath = Gen + $"/M_EarthSegment_{i}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(mPath);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, mPath); }
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tPath));
        m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", 0.2f);
        m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.5f); m.EnableKeyword("_ALPHATEST_ON");
        // Émission : RealtimeEmissive (sans effet ici, pas de GI temps réel) et jamais une couleur noire.
        // Avec None ou une émission noire, la revalidation URP des matériaux retire _EMISSION : la variante
        // disparaît du build WebGL et rien ne brille (lanternes, fūrin, lueurs pilotées par script).
        m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(0.002f, 0.002f, 0.002f));
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        m.renderQueue = (int)RenderQueue.AlphaTest;
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material PrintMaterial()
    {
        string tPath = Gen + "/T_Estampe.png";
        if (!File.Exists(tPath))
        {
            const int W = 512, H = 360;
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float fx = x / (float)W * 4.4f - 0.2f, fy = y / (float)H * 1.1f - 0.05f;
                    float n = Mathf.PerlinNoise(x * 0.05f, y * 0.05f);
                    var c = new Color(0.86f + 0.05f * n, 0.8f + 0.05f * n, 0.66f + 0.04f * n);     // papier washi jauni
                    float sy = Silhouette(Mathf.Clamp(fx, 0f, 4f));
                    if (fx > 0 && fx < 4 && fy < sy) c = Color.Lerp(c, new Color(0.42f, 0.48f, 0.58f), 0.75f);     // montagne
                    if (fx > 0 && fx < 4 && fy < sy && fy > sy - 0.14f && Mathf.Abs(fx - 2f) < 0.9f) c = Color.Lerp(c, Color.white, 0.8f); // neige
                    if (Mathf.Abs(fy - sy) < 0.012f && fx > 0 && fx < 4) c = new Color(0.12f, 0.12f, 0.14f);   // trait
                    if (fy < 0.12f) c = Color.Lerp(c, new Color(0.3f, 0.42f, 0.5f), 0.6f);                        // lac
                    float dx = x - W * 0.88f, dy = y - H * 0.82f;
                    if (dx * dx + dy * dy < 18 * 18) c = new Color(0.75f, 0.15f, 0.12f);                         // sceau rouge
                    float fade = 0.85f + 0.15f * Mathf.PerlinNoise(x * 0.012f + 3f, y * 0.012f);                    // délavé
                    px[(H - 1 - y) * W + x] = Color.Lerp(new Color(0.9f, 0.86f, 0.75f), c, fade);   // retournée : le haut de l'image en haut de l'estampe
                }
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, true);
            tex.SetPixels32(px); tex.Apply();
            File.WriteAllBytes(tPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(tPath);
        }
        string mPath = Gen + "/M_Estampe.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(mPath);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, mPath); }
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tPath));
        m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", 0.1f);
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
