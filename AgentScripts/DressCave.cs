// Grotte de la Terre, habillage « magique » avec le Top-Down Cartoon Cave Kit (Asset Store, importé par l'utilisateur).
// À lancer après DressProps (la coque CaveRock_Shell de DressIsland doit exister) :
//   unity command script run --file AgentScripts/DressCave.cs --entry DressCave.All --timeout 300
// - rochers sculptés du kit le long des parois (avec collision) : ils cachent les facettes de la coque générée ;
// - stalactites, petites pierres, plaques de mousse et flaques (décalques du kit) ;
// - cristaux bleus du kit (lueur turquoise) à côté des cristaux citrine, plantes de grotte ;
// - racines qui pendent près de l'entrée, filet d'eau qui suinte du plafond (gouttes + éclaboussures) ;
// - bougies au pied du torii, poussière lumineuse qui flotte dans la salle ;
// - respiration lente de la lueur des cristaux (EmissionPulse) et des lumières de la grotte.
// Tirage aléatoire propre (graine fixe) : le reste de l'île ne bouge pas. Matériaux : ImportCaveKit.Run.
using System.Collections.Generic;
using System.Linq;
using KiriNoShima.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class DressCave
{
    const string Gen = "Assets/_Project/Art/Generated";
    const string Kit = "Assets/Cartoon Cave Kit/Prefabs/";
    const string Bank = Gen + "/Cave_Meshes.asset";

    static System.Random rng;
    static float Rn(float a, float b) => a + (float)rng.NextDouble() * (b - a);
    static Material rocksM, propsM, crystalM, plantsM, decalM, rootM;
    static Mesh bank;
    static MeshCollider shell;
    static float floor;
    static readonly List<Vector3> avoid = new List<Vector3>();

    public static string All()
    {
        rng = new System.Random(31);
        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Island.unity", OpenSceneMode.Single);
        string MD = ImportCaveKitDir;
        rocksM = AssetDatabase.LoadAssetAtPath<Material>(MD + "/M_CK_Rocks.mat");
        propsM = AssetDatabase.LoadAssetAtPath<Material>(MD + "/M_CK_Props.mat");
        crystalM = AssetDatabase.LoadAssetAtPath<Material>(MD + "/M_CK_Crystal.mat");
        plantsM = AssetDatabase.LoadAssetAtPath<Material>(MD + "/M_CK_Plants.mat");
        decalM = AssetDatabase.LoadAssetAtPath<Material>(MD + "/M_CK_Decals.mat");
        if (rocksM == null) return "ÉCHEC : lancer d'abord ImportCaveKit.Run";
        rootM = RootMaterial();

        var old = GameObject.Find("Dressing/CaveKit"); if (old) Object.DestroyImmediate(old);
        var root = new GameObject("CaveKit").transform; root.SetParent(GameObject.Find("Dressing").transform, false);
        AssetDatabase.DeleteAsset(Bank);
        bank = new Mesh { name = "Cave_Meshes" }; AssetDatabase.CreateAsset(bank, Bank);

        var hill = GameObject.Find("Island_Blockout/Hill").transform;
        var corrT = hill.Find("Corridor"); var chT = hill.Find("Chamber");
        Rect RectOf(Transform t) => new Rect(t.position.x - t.localScale.x / 2f, t.position.z - t.localScale.z / 2f, t.localScale.x, t.localScale.z);
        var cr = RectOf(corrT); var ch = RectOf(chT);
        floor = corrT.position.y;
        shell = GameObject.Find("Dressing/Hill/CaveRock_Shell").GetComponent<MeshCollider>();
        Physics.SyncTransforms();

        // Zones à garder libres : amas de cristaux citrine, torii et estampe, blocs de l'énigme, point de visée
        avoid.Clear();
        var citr = GameObject.Find("Dressing/Hill/Crystals").transform;
        foreach (Transform c in citr) if (c.name != "HangingCrystals" && c.name.ToLower().Contains("cluster")) avoid.Add(c.position);
        var torii = new Vector3(ch.center.x, floor, ch.yMin + 0.75f);
        var print = GameObject.Find("Interactables/Earth_Print");
        if (print) avoid.Add(print.transform.position);
        var vp = GameObject.Find("Markers/Torii_ViewPoint").transform.position;
        bool Free(Vector3 p, float r) => avoid.All(a => new Vector2(a.x - p.x, a.z - p.z).sqrMagnitude > r * r);
        float mouthZ = cr.yMax;

        // ---------------- Parois : rochers, cristaux bleus, fougères ----------------
        var walls = new List<(Vector3 a, Vector3 b, Vector3 outward, bool back)>
        {
            (new Vector3(cr.xMin, floor, cr.yMin + 0.2f), new Vector3(cr.xMin, floor, mouthZ - 1.6f), Vector3.left, false),
            (new Vector3(cr.xMax, floor, cr.yMin + 0.2f), new Vector3(cr.xMax, floor, mouthZ - 1.6f), Vector3.right, false),
            (new Vector3(ch.xMin, floor, ch.yMin), new Vector3(ch.xMin, floor, ch.yMax), Vector3.left, false),
            (new Vector3(ch.xMax, floor, ch.yMin), new Vector3(ch.xMax, floor, ch.yMax), Vector3.right, false),
            (new Vector3(ch.xMin, floor, ch.yMin), new Vector3(ch.xMax, floor, ch.yMin), Vector3.back, true),
            (new Vector3(ch.xMin, floor, ch.yMax), new Vector3(cr.xMin, floor, ch.yMax), Vector3.forward, false),
            (new Vector3(cr.xMax, floor, ch.yMax), new Vector3(ch.xMax, floor, ch.yMax), Vector3.forward, false),
        };
        var wallG = new GameObject("WallRocks").transform; wallG.SetParent(root, false);
        var crystG = new GameObject("BlueCrystals").transform; crystG.SetParent(root, false);
        var plantG = new GameObject("Plants").transform; plantG.SetParent(root, false);
        var tall = new[] { "Rock4", "Rock6", "Rock13", "Rock14" };
        var small = new[] { "Rock7", "Rock3", "Rock1" };
        int nRocks = 0, nCryst = 0, nPlants = 0, nSmall = 0;
        var placed = new List<Vector3>(); var blueSpots = new List<Vector3>();
        foreach (var (a, b, outward, back) in walls)
        {
            float len = Vector3.Distance(a, b); var dir = (b - a).normalized;
            for (float s = Rn(0.2f, 0.6f); s < len - 0.2f; s += Rn(0.9f, 1.3f))
            {
                var p = a + dir * s;
                if (back && Mathf.Abs(p.x - torii.x) < 2.1f) continue;          // le torii reste bien dégagé
                if (!shell.Raycast(new Ray(p - outward * 1.4f + Vector3.up * 1.3f, outward), out var hit, 4f)) continue;
                var wp = new Vector3(hit.point.x, floor, hit.point.z);
                double roll = rng.NextDouble();
                if (!Free(wp, 0.55f))
                {   // près d'un amas citrine : seulement de petites pierres
                    SmallRock(wallG, small, wp - outward * Rn(0.15f, 0.35f) + dir * Rn(-0.5f, 0.5f)); nSmall++;
                    continue;
                }
                if (roll < 0.6)
                {
                    string pf = tall[rng.Next(tall.Length)];
                    float H = Rn(1.9f, 3.3f);
                    var go = Place(pf, wallG, Vector3.zero, Quaternion.Euler(0, Rn(0, 360), 0), 1f);
                    var bnd = Bounds(go);
                    float sc = H / bnd.size.y;
                    go.transform.localScale = Vector3.one * sc;
                    float radius = Mathf.Min(bnd.size.x, bnd.size.z) * sc * 0.5f;
                    go.transform.position = wp + outward * radius * 0.4f + Vector3.down * 0.15f;
                    foreach (var mf in go.GetComponentsInChildren<MeshFilter>()) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                    placed.Add(go.transform.position); nRocks++;
                    if (rng.NextDouble() < 0.7) { SmallRock(wallG, small, wp - outward * Rn(0.35f, 0.6f) + dir * Rn(-0.7f, 0.7f)); nSmall++; }
                }
                else if (roll < 0.85)
                {   // amas de cristaux bleus contre la paroi, penchés vers la salle
                    var c = wp - outward * 0.25f;
                    int n = rng.Next(3, 6);
                    for (int k = 0; k < n; k++)
                    {
                        var off = dir * Rn(-0.35f, 0.35f) - outward * Rn(0f, 0.25f);
                        var g = Place("Crystal", crystG, c + off + Vector3.down * 0.05f, Quaternion.Euler(0, Rn(0, 360), 0), 1f);
                        g.transform.rotation = Quaternion.FromToRotation(Vector3.up, Vector3.Slerp(Vector3.up, (-outward + dir * Rn(-0.4f, 0.4f)).normalized, Rn(0.05f, 0.28f))) * Quaternion.Euler(0, Rn(0, 360), 0);
                        g.transform.localScale = Vector3.one * (k == 0 ? Rn(0.5f, 0.7f) : Rn(0.25f, 0.45f));
                        nCryst++;
                    }
                    SmallRock(wallG, small, c + dir * 0.4f); nSmall++;
                    avoid.Add(c); blueSpots.Add(c - outward * 0.5f + Vector3.up * 0.9f);
                }
                else
                {   // tas de petites pierres
                    for (int k = rng.Next(2, 4); k > 0; k--) { SmallRock(wallG, small, wp - outward * Rn(0.2f, 0.5f) + dir * Rn(-0.5f, 0.5f)); nSmall++; }
                }
            }
        }

        // Deux lueurs turquoise près des cristaux bleus les plus éloignés l'un de l'autre (sans ombres, portée courte)
        if (blueSpots.Count > 0)
        {
            var l1 = blueSpots[0]; var l2 = blueSpots.OrderByDescending(q => (q - l1).sqrMagnitude).First();
            l1 = blueSpots.OrderByDescending(q => (q - l2).sqrMagnitude).First();
            foreach (var lp in (l1 - l2).sqrMagnitude > 4f ? new[] { l1, l2 } : new[] { l1 })
            {
                var lg = new GameObject("CaveLight_Blue"); lg.transform.SetParent(crystG, false); lg.transform.position = lp;
                var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(0.45f, 0.85f, 1f);
                l.range = 3.5f; l.intensity = 1.3f; l.shadows = LightShadows.None;
            }
        }

        // ---------------- Stalactites ----------------
        var stal = new GameObject("Stalactites").transform; stal.SetParent(root, false);
        int nStal = 0;
        for (int tries = 0; tries < 200 && nStal < 11; tries++)
        {
            var rr = rng.NextDouble() < 0.6 ? ch : cr;
            var p = new Vector3(Rn(rr.xMin + 0.9f, rr.xMax - 0.9f), floor + 1f, Rn(rr.yMin + 0.9f, Mathf.Min(rr.yMax, mouthZ - 1.2f) - 0.9f));
            if (!shell.Raycast(new Ray(p, Vector3.up), out var hit, 6f)) continue;
            float room = hit.point.y - floor;
            if (room < 3.3f) continue;
            float L = Rn(0.45f, Mathf.Min(1.2f, room - 2.5f));
            var go = Place(rng.NextDouble() < 0.6 ? "Rock15" : "Rock14", stal, Vector3.zero, Quaternion.identity, 1f);
            var bnd = Bounds(go); float sc = L / bnd.size.y;
            go.transform.localScale = new Vector3(sc * Rn(0.8f, 1.1f), sc, sc * Rn(0.8f, 1.1f));
            go.transform.rotation = Quaternion.Euler(180f + Rn(-6f, 6f), Rn(0, 360), Rn(-6f, 6f));
            go.transform.position = new Vector3(p.x, hit.point.y + 0.25f, p.z);
            nStal++;
        }

        // ---------------- Décalques au sol : mousse, pierres, flaques ----------------
        var decG = new GameObject("Decals").transform; decG.SetParent(root, false);
        var decals = new[] { "Decal1", "Decal2", "Decal16", "Decal1", "Decal9" };
        int nDec = 0;
        for (int tries = 0; tries < 80 && nDec < 16; tries++)
        {
            var rr = rng.NextDouble() < 0.55 ? ch : cr;
            var p = new Vector3(Rn(rr.xMin + 0.4f, rr.xMax - 0.4f), floor, Rn(rr.yMin + 0.4f, rr.yMax - 0.2f));
            if (print && new Vector2(p.x - print.transform.position.x, p.z - print.transform.position.z).magnitude < 0.9f) continue;
            Decal(decG, decals[rng.Next(decals.Length)], p, Rn(0.16f, 0.3f), nDec);
            nDec++;
        }

        // ---------------- Racines et plantes qui pendent près de l'entrée ----------------
        var rootsG = new GameObject("HangingRoots").transform; rootsG.SetParent(root, false);
        int nRoots = 0;
        for (int tries = 0; tries < 120 && nRoots < 9; tries++)
        {
            var p = new Vector3(Rn(cr.xMin + 0.35f, cr.xMax - 0.35f), floor + 1.2f, Rn(mouthZ - 3.6f, mouthZ - 0.4f));
            if (Mathf.Abs(p.x - cr.center.x) < 0.8f && rng.NextDouble() < 0.7) continue;   // plutôt sur les côtés
            if (!shell.Raycast(new Ray(p, Vector3.up), out var hit, 6f)) continue;
            int strands = rng.Next(2, 5);
            for (int k = 0; k < strands; k++)
            {
                var top = hit.point + new Vector3(Rn(-0.25f, 0.25f), 0.15f, Rn(-0.25f, 0.25f));
                float room = top.y - floor;
                float L = Mathf.Min(Rn(0.5f, 1.5f), room - 2.1f);
                if (L < 0.3f) continue;
                var go = new GameObject("Root"); go.transform.SetParent(rootsG, false); go.transform.position = top;
                go.AddComponent<MeshFilter>().sharedMesh = RootMesh(L, Rn(0.018f, 0.04f), rng.Next(1000));
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = rootM; mr.shadowCastingMode = ShadowCastingMode.Off;
                go.isStatic = true;
            }
            nRoots++;
        }
        foreach (float side in new[] { -1f, 1f })
            for (int k = 0; k < 2; k++)
            {
                var p = new Vector3(side < 0 ? cr.xMin + 0.45f : cr.xMax - 0.45f, floor + 1.2f, mouthZ - 0.9f - k * 1.5f - Rn(0f, 0.4f));
                if (!shell.Raycast(new Ray(p, Vector3.up), out var hit, 6f)) continue;
                var g = Place(new[] { "Plant1", "Plant2", "Plant3" }[rng.Next(3)], plantG, Vector3.zero, Quaternion.Euler(0, side < 0 ? 90f : -90f, 0), 1f);
                var bnd = Bounds(g); float sc = Rn(0.7f, 1.0f) / bnd.size.y; g.transform.localScale = Vector3.one * sc;
                bnd = Bounds(g);
                g.transform.position += new Vector3(p.x, hit.point.y + 0.2f, p.z) - new Vector3(bnd.center.x, bnd.max.y, bnd.center.z);
                nPlants++;
            }

        // ---------------- Filet d'eau qui suinte (gouttes + éclaboussures) et flaque ----------------
        var dripAt = new Vector3(ch.xMax - 1.0f, floor + 1.2f, ch.center.y + 1.5f);
        if (shell.Raycast(new Ray(dripAt, Vector3.up), out var dh, 6f))
        {
            Drip(root, dh.point - Vector3.up * 0.05f);
            Decal(decG, "Decal14", new Vector3(dripAt.x, floor, dripAt.z), 0.13f, 40);
        }

        // ---------------- Bougies au pied du torii ----------------
        var candG = new GameObject("Candles").transform; candG.SetParent(root, false);
        var flameM = AssetDatabase.LoadAssetAtPath<Material>(Gen + "/M_CometFlame.mat");
        var candles = new[] { new Vector3(1.55f, 0, 0.55f), new Vector3(1.85f, 0, 0.1f), new Vector3(2.1f, 0, 0.65f), new Vector3(-1.6f, 0, 0.6f), new Vector3(-2.0f, 0, 0.2f) };
        foreach (var off in candles)
        {
            var p = torii + off;
            float s = Rn(0.8f, 1.3f);
            var g = Place("Candle", candG, p, Quaternion.Euler(0, Rn(0, 360), 0), s);
            var bnd = Bounds(g);
            Flame(g.transform, new Vector3(p.x, bnd.max.y + 0.03f, p.z), flameM);
        }

        // ---------------- Stèle du sudoku : enchâssée dans la roche ----------------
        int nFrame = SteleFrame(wallG, tall, small);

        // ---------------- Poussière lumineuse ----------------
        Motes(root, new Vector3(ch.center.x, floor + 1.8f, ch.center.y), new Vector3(ch.width - 1f, 2.6f, ch.height - 1f), 9f);
        Motes(root, new Vector3(cr.center.x, floor + 1.7f, cr.center.y - 0.5f), new Vector3(cr.width - 1f, 2.2f, cr.height - 1.5f), 4f);

        // ---------------- Respiration des cristaux et des lumières ----------------
        var pulse = root.gameObject.AddComponent<EmissionPulse>();
        var so = new SerializedObject(pulse);
        var citrineM = AssetDatabase.LoadAssetAtPath<Material>(Gen + "/M_Crystal_Citrine.mat");
        SetArr(so, "targets", new Object[] { citrineM, crystalM });
        SetArr(so, "roots", new Object[] { citr, root });
        SetArr(so, "lights", GameObject.Find("Dressing/Hill").GetComponentsInChildren<Light>().Where(l => l.name == "CaveLight")
            .Concat(root.GetComponentsInChildren<Light>()).Cast<Object>().ToArray());
        so.FindProperty("period").floatValue = 5f; so.FindProperty("depth").floatValue = 0.35f;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return $"grotte : {nRocks} rochers de paroi, {nSmall} petites pierres, {nStal} stalactites, {nCryst} cristaux bleus, {nPlants} plantes, {nDec} décalques, {nRoots} touffes de racines, {candles.Length} bougies, {nFrame} pierres au pied de la stèle";
    }

    /// <summary>Quelques pierres au pied de la stèle du sudoku (son rebord de roche est généré par BuildPuzzles).</summary>
    static int SteleFrame(Transform parent, string[] tall, string[] small)
    {
        var st = GameObject.Find("Gameplay/Puzzles/EarthPuzzle"); if (!st) return 0;
        var outv = st.transform.forward; var right = st.transform.right;
        var c = new Vector3(st.transform.position.x, floor, st.transform.position.z);
        int n = 0;
        foreach (float s in new[] { -1f, 1f })
            for (int k = 0; k < 3; k++) { SmallRock(parent, small, c + right * s * Rn(0.5f, 1.6f) + outv * Rn(0.15f, 0.4f)); n++; }
        return n;
    }

    const string ImportCaveKitDir = Gen + "/CaveKit";

    // =====================================================================
    static GameObject Place(string prefab, Transform parent, Vector3 pos, Quaternion rot, float scale)
    {
        string path = Kit + (prefab.StartsWith("Rock") || prefab.StartsWith("CrystalRock") ? "Rocks/" : "Props/") + prefab + ".prefab";
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        // Pivot : les prefabs du pack portent une rotation à la racine (axe z vers le haut) qu'il faut garder
        var go = new GameObject(prefab); go.transform.SetParent(parent, false);
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(src, go.transform);
        PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        inst.transform.localPosition = Vector3.zero;
        go.transform.SetPositionAndRotation(pos, rot); go.transform.localScale = Vector3.one * scale;
        foreach (var an in go.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(an);
        foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
        {   // effets « Legacy » du pack : invisibles en URP
            if (ps.gameObject != inst) { Object.DestroyImmediate(ps.gameObject); continue; }
            var psr = ps.GetComponent<ParticleSystemRenderer>(); Object.DestroyImmediate(ps); if (psr) Object.DestroyImmediate(psr);
        }
        foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                string n = mats[i] != null ? mats[i].name : "";
                mats[i] = n == "Rocks" ? rocksM : n == "Decals" ? decalM
                        : r.name.StartsWith("Crystal") ? crystalM : r.name.StartsWith("Plant") || prefab.StartsWith("Plant") ? plantsM : propsM;
            }
            r.sharedMaterials = mats;
            bool glow = mats.Contains(crystalM) || mats.Contains(decalM);
            r.shadowCastingMode = glow ? ShadowCastingMode.Off : ShadowCastingMode.On;
        }
        foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = true;
        return go;
    }

    static Bounds Bounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static void SmallRock(Transform parent, string[] names, Vector3 p)
    {
        var go = Place(names[rng.Next(names.Length)], parent, Vector3.zero, Quaternion.Euler(Rn(-8, 8), Rn(0, 360), Rn(-8, 8)), 1f);
        var b = Bounds(go); float sc = Rn(0.2f, 0.5f) / Mathf.Max(b.size.x, b.size.z);
        go.transform.localScale = new Vector3(sc, sc * Rn(0.7f, 1.2f), sc);
        go.transform.position = new Vector3(p.x, floor - 0.04f, p.z);
        foreach (var r in go.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
    }

    static void Decal(Transform parent, string name, Vector3 p, float scale, int order)
    {
        var go = Place(name, parent, new Vector3(p.x, floor + 0.008f + (order % 8) * 0.0015f, p.z), Quaternion.Euler(0, Rn(0, 360), 0), scale);
        foreach (var r in go.GetComponentsInChildren<MeshRenderer>()) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = true; }
    }

    static void SetArr(SerializedObject so, string field, Object[] values)
    {
        var p = so.FindProperty(field); p.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    static Material RootMaterial()
    {
        string path = Gen + "/M_CaveRoot.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", new Color(0.3f, 0.21f, 0.14f)); m.SetFloat("_Smoothness", 0.15f); m.enableInstancing = true;
        EditorUtility.SetDirty(m); return m;
    }

    /// <summary>Racine qui pend : tube effilé (6 côtés) qui ondule un peu en descendant, pivot en haut.</summary>
    static Mesh RootMesh(float length, float radius, int seed)
    {
        var r = new System.Random(seed);
        float ph = (float)r.NextDouble() * 6f, sw = 0.06f + (float)r.NextDouble() * 0.1f;
        const int Sides = 6, Rings = 9;
        var v = new List<Vector3>(); var t = new List<int>();
        for (int i = 0; i <= Rings; i++)
        {
            float f = i / (float)Rings, y = -f * length;
            var c = new Vector3(Mathf.Sin(f * 3f + ph) * sw * f, y, Mathf.Cos(f * 2.3f + ph) * sw * f);
            float rad = radius * Mathf.Lerp(1f, 0.15f, f);
            for (int s = 0; s < Sides; s++) { float a = s * Mathf.PI * 2f / Sides; v.Add(c + new Vector3(Mathf.Cos(a) * rad, 0, Mathf.Sin(a) * rad)); }
        }
        for (int i = 0; i < Rings; i++)
            for (int s = 0; s < Sides; s++)
            {
                int a = i * Sides + s, b = i * Sides + (s + 1) % Sides, c = a + Sides, d = b + Sides;
                t.AddRange(new[] { a, b, c, b, d, c });
            }
        int tip = v.Count; v.Add(new Vector3(Mathf.Sin(3f + ph) * sw, -length - radius, Mathf.Cos(2.3f + ph) * sw));
        for (int s = 0; s < Sides; s++) t.AddRange(new[] { Rings * Sides + s, Rings * Sides + (s + 1) % Sides, tip });
        var m = new Mesh { name = "CaveRoot_" + seed }; m.SetVertices(v); m.SetTriangles(t, 0);
        m.RecalculateNormals(); m.RecalculateBounds();
        AssetDatabase.AddObjectToAsset(m, bank);
        return m;
    }

    static Material ParticleMat(string name, bool additive, Color c)
    {
        string path = Gen + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(m, path); }
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Gen + "/T_SoftDot.png"));
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", additive ? 2f : 0f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f); m.SetFloat("_ColorMode", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        m.SetColor("_BaseColor", c);
        m.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(m);
        return m;
    }

    static ParticleSystem NewPS(string name, Transform parent, Vector3 pos, Material mat)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.position = pos;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main; main.playOnAwake = true; main.loop = true; main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        return ps;
    }

    /// <summary>Gouttes qui tombent du plafond (étirées) et éclaboussent le sol (sous-émetteur à la collision).</summary>
    static void Drip(Transform parent, Vector3 top)
    {
        var mat = ParticleMat("M_Drip", false, new Color(0.8f, 0.92f, 1f, 0.9f));
        var ps = NewPS("WaterDrip", parent, top, mat);
        float h = top.y - floor;
        var main = ps.main; main.duration = 4f;
        main.startLifetime = Mathf.Sqrt(2f * h / 9.81f) + 0.3f; main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.04f); main.gravityModifier = 1f; main.maxParticles = 20;
        var em = ps.emission; em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 1), new ParticleSystem.Burst(1.3f, 1), new ParticleSystem.Burst(2.1f, 1), new ParticleSystem.Burst(3.4f, 1) });
        var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.06f;
        var r = ps.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.04f; r.lengthScale = 1.5f;
        // Sol : plan de collision
        var plane = new GameObject("DripFloor").transform; plane.SetParent(ps.transform, false); plane.position = new Vector3(top.x, floor + 0.01f, top.z);
        var col = ps.collision; col.enabled = true; col.type = ParticleSystemCollisionType.Planes; col.SetPlane(0, plane);
        col.lifetimeLoss = 1f; col.bounce = 0f; col.sendCollisionMessages = false;
        // Éclaboussure
        var sp = NewPS("Splash", ps.transform, new Vector3(top.x, floor + 0.02f, top.z), mat);
        var sm = sp.main; sm.playOnAwake = false; sm.loop = false; sm.duration = 0.3f;
        sm.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.45f); sm.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
        sm.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.025f); sm.gravityModifier = 1f; sm.maxParticles = 40;
        var se = sp.emission; se.rateOverTime = 0f; se.SetBursts(new[] { new ParticleSystem.Burst(0f, 5) });
        var ssh = sp.shape; ssh.enabled = true; ssh.shapeType = ParticleSystemShapeType.Hemisphere; ssh.radius = 0.02f;
        var sub = ps.subEmitters; sub.enabled = true; sub.AddSubEmitter(sp, ParticleSystemSubEmitterType.Collision, ParticleSystemSubEmitterProperties.InheritNothing);
    }

    static void Flame(Transform parent, Vector3 pos, Material mat)
    {
        var ps = NewPS("CandleFlame", parent, pos, mat);
        var main = ps.main; main.duration = 1f; main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.55f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.16f); main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.1f);
        main.startColor = new Color(1f, 0.6f, 0.22f, 0.9f); main.maxParticles = 20; main.simulationSpace = ParticleSystemSimulationSpace.Local;
        var em = ps.emission; em.rateOverTime = 14f;
        var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 4f; sh.radius = 0.008f;
        sh.rotation = new Vector3(-90f, 0, 0);
        var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0.2f));
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.85f, 0.55f), 0f), new GradientColorKey(new Color(1f, 0.4f, 0.1f), 1f) },
            new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
    }

    /// <summary>Poussière lumineuse qui flotte lentement (ambre et turquoise), visible surtout dans la pénombre.</summary>
    static void Motes(Transform parent, Vector3 center, Vector3 size, float rate)
    {
        var mat = ParticleMat("M_CaveMotes", true, new Color(1.6f, 1.6f, 1.6f, 1f));
        var ps = NewPS("GlowMotes", parent, center, mat);
        var main = ps.main; main.duration = 5f; main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 8f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.08f); main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.05f);
        var grad = new Gradient(); grad.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.75f, 0.35f), 0f), new GradientColorKey(new Color(0.45f, 0.9f, 1f), 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        main.startColor = new ParticleSystem.MinMaxGradient(grad) { mode = ParticleSystemGradientMode.RandomColor };
        main.maxParticles = 80; main.prewarm = true;
        var em = ps.emission; em.rateOverTime = rate;
        var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = size;
        var no = ps.noise; no.enabled = true; no.strength = 0.12f; no.frequency = 0.4f; no.scrollSpeed = 0.1f;
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.25f), new GradientAlphaKey(0.85f, 0.7f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
    }
}
