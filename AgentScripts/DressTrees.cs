// Arbres et buissons (régénérable). À lancer après DressIsland :
//   unity command script run --file AgentScripts/DressTrees.cs --entry DressTrees.All --timeout 600
// - Arbres et buissons stylisés Holotna « Mountain » (Asset Store), posés aux emplacements du blockout,
//   via KiriNoShima.EditorTools.HolotnaVegetation (Assets/_Project/Editor).
// - Tous verts, sauf les repères du jeu, en rose « sakura » : Sakura_West (lanterne « sous la pluie de
//   fleurs roses »), Sakura_Scroll (porte le makimono) et le buisson des carillons (rive est).
// - Le blockout garde la collision des troncs ; le feuillage n'a aucune collision.
// - M_Leaves (texture de grappe dessinée par code) reste produit : DressBackdrop l'utilise.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using KiriNoShima.EditorTools;
using Random = System.Random;

public static class DressTrees
{
    const string GenDir = "Assets/_Project/Art/Generated";
    static readonly HashSet<string> Landmarks = new HashSet<string> { "Sakura_West", "Sakura_Scroll" };
    // Dimensions du modèle Tree01 / Bush01 (bornes du LOD0)
    const float TreeH = 7.72f, TreeW = 5.1f, BushH = 1.85f, BushW = 2.45f;
    static readonly Color PinkA = new Color(0.96f, 0.62f, 0.72f), PinkB = new Color(0.62f, 0.36f, 0.42f);

    static Random rng;
    static Dictionary<string, Material> greenA, greenB, sakura, bushGreen, bushSakura;

    public static string All()
    {
        rng = new Random(23); trunkMesh = null;
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/Island.unity", OpenSceneMode.Single);
        // Anciens arbres procéduraux
        foreach (var p in new[] { GenDir + "/Trees_Meshes.asset", GenDir + "/M_Sakura.mat", GenDir + "/T_SakuraCluster.png", GenDir + "/M_BarkSakura.mat" })
            AssetDatabase.DeleteAsset(p);

        // Cartes de feuillage du décor lointain — utilisées par DressBackdrop
        FoliageMaterial("M_Leaves", ClusterTexture("T_LeafCluster", false), new Color(0.62f, 0.85f, 0.45f));
        Materials();

        var old = GameObject.Find("Dressing/Trees"); if (old) Object.DestroyImmediate(old);
        var parent = new GameObject("Trees").transform;
        parent.SetParent(GameObject.Find("Dressing").transform, false);

        int trees = 0;
        var blockTrees = GameObject.Find("Island_Blockout/Trees").transform;
        foreach (Transform t in blockTrees)
        {
            if (t.name.StartsWith("Trunk") || t.name.StartsWith("Chime") || t.name == "Sakura_Bush_East") continue;
            var trunk = t.Find("Trunk"); if (trunk == null) continue;
            float height = trunk.localScale.y / 0.35f;
            float crown = 0f; int nc = 0;
            foreach (Transform c in t) if (c.name == "Crown") { crown += c.localScale.x / 1.2f; nc++; }
            crown /= Mathf.Max(1, nc);
            var basePos = trunk.position - Vector3.up * trunk.localScale.y;
            bool pink = Landmarks.Contains(t.name);
            // Hauteur du blockout ; couronne ≈ 1,5 × « crown » de large, bornée pour garder les proportions
            float sy = height / TreeH;
            float sxz = Mathf.Clamp(crown * 1.5f / TreeW, sy * 0.9f, sy * 1.35f);
            if (pink)
            {
                Sakura(t.name, parent, basePos, height, crown);
                if (t.name == "Sakura_Scroll") ScrollBranch(parent.Find(t.name), basePos);
            }
            else HolotnaVegetation.Place("Tree01A", parent, t.name, basePos + Vector3.down * 0.1f, R(0, 360), new Vector3(sxz, sy, sxz),
                trees % 2 == 0 ? greenA : greenB);
            // Le blockout ne garde que la collision du tronc
            foreach (Transform c in t) { var r = c.GetComponent<MeshRenderer>(); if (r) Object.DestroyImmediate(r); }
            trees++;
        }

        // Buisson rose de la rive est (les carillons y sont suspendus) : un grand et deux petits
        var bush = blockTrees.Find("Sakura_Bush_East");
        var ground = bush.position + Vector3.down * 1.6f;
        var g = new GameObject("SakuraBush_East").transform; g.SetParent(parent, false);
        float yaw0 = R(0, 360);
        HolotnaVegetation.Place("Bush01", g, "Bush_Main", ground + Vector3.down * 0.1f, yaw0,
            new Vector3(4.2f / BushW, 3.4f / BushH, 3.6f / BushW), bushSakura);
        for (int i = 0; i < 2; i++)
        {
            var off = Quaternion.Euler(0, yaw0 + 90f + i * 180f, 0) * Vector3.forward * 1.9f;
            float s = R(1.0f, 1.3f);
            HolotnaVegetation.Place("Bush01", g, "Bush_Side" + i, ground + off + Vector3.down * 0.15f, R(0, 360),
                new Vector3(s, s * R(0.9f, 1.1f), s), bushSakura);
        }
        Object.DestroyImmediate(bush.GetComponent<MeshRenderer>());

        // Buissons denses sur le pourtour de l'île
        int bushes = BorderBushes(parent);

        // Cerisier devant la maison, à gauche en lui faisant face (comble le vide entre le perron et la rive ouest).
        // Ajouté en dernier : le tirage aléatoire des arbres et buissons précédents reste le même.
        {
            var terrain = Object.FindAnyObjectByType<Terrain>();
            var xz = new Vector3(-8f, 0f, 0.5f);
            var basePos = new Vector3(xz.x, terrain.SampleHeight(xz) + terrain.transform.position.y, xz.z);
            Sakura("Sakura_House", parent, basePos, 6.2f, 4.2f);
            // collision du tronc (le joueur, l'ours et les renards le contournent)
            var col = parent.Find("Sakura_House").gameObject.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 1.5f, 0f); col.radius = 0.32f; col.height = 3f;
            trees++;
        }

        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        return $"{trees} arbres, {bushes} buissons";
    }

    /// <summary>
    /// Cerisier repère : le Tree01 du package est un conifère ; on garde seulement son tronc (sous-maillage 1,
    /// raccourci et épaissi) et on forme une couronne arrondie de buissons Bush01 roses.
    /// </summary>
    static void Sakura(string name, Transform parent, Vector3 basePos, float height, float crown)
    {
        var root = new GameObject(name).transform;
        root.SetParent(parent, false);
        root.SetPositionAndRotation(basePos + Vector3.down * 0.1f, Quaternion.Euler(0, R(0, 360), 0));

        var trunk = new GameObject("Trunk");
        trunk.transform.SetParent(root, false);
        float ty = height * 0.62f / 6.78f;                     // hauteur du tronc du modèle : 6,78 m
        trunk.transform.localScale = new Vector3(ty * 2.6f, ty, ty * 2.6f);
        trunk.transform.localRotation = Quaternion.Euler(R(-4f, 4f), 0, R(-4f, 4f));
        trunk.AddComponent<MeshFilter>().sharedMesh = TrunkMesh();
        var tr = trunk.AddComponent<MeshRenderer>();
        tr.sharedMaterial = sakura["Trunk01A"];
        tr.receiveGI = ReceiveGI.LightProbes;
        GameObjectUtility.SetStaticEditorFlags(trunk, StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);

        // Couronne : une touffe au sommet et un anneau de cinq touffes plus basses
        const float BushPivot = 0.32f;                          // centre des bornes de Bush01 au-dessus du pivot
        void Clump(string n, Vector3 center, float width, float flat)
        {
            float s = width / BushW;
            var scale = new Vector3(s, s * flat, s);
            HolotnaVegetation.Place("Bush01", root, n, root.TransformPoint(center) - Vector3.up * BushPivot * scale.y, R(0, 360), scale, bushSakura);
        }
        Clump("Crown_Top", new Vector3(0, height * 0.8f, 0), crown * 0.95f, 0.8f);
        for (int i = 0; i < 5; i++)
        {
            float a = i * 72f + R(-15f, 15f);
            var off = Quaternion.Euler(0, a, 0) * Vector3.forward * crown * R(0.42f, 0.55f);
            Clump("Crown_" + i, off + Vector3.up * height * R(0.58f, 0.7f), crown * R(0.62f, 0.8f), R(0.65f, 0.8f));
        }
    }

    /// <summary>Branche basse qui porte le makimono (marqueur Fire_Scroll, rouleau de 0,5 m centré sur le marqueur) + cordon.</summary>
    static void ScrollBranch(Transform tree, Vector3 basePos)
    {
        var m = GameObject.Find("Markers/Fire_Scroll").transform.position;
        var tip = new Vector3(m.x, m.y + 0.42f, m.z);
        var start = new Vector3(basePos.x, m.y + 0.75f, basePos.z);
        start += (tip - start).normalized * 0.05f;
        var tipOut = tip + (tip - start).normalized * 0.25f;            // la branche dépasse un peu le rouleau
        // Matériau Lit simple : un cylindre primitif n'a pas de couleurs de sommet, le shader de vent le plierait en entier
        string path = HolotnaVegetation.MatDir + "/M_H_Branch.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, path); }
        mat.SetColor("_BaseColor", new Color(0.36f, 0.25f, 0.15f)); mat.SetFloat("_Smoothness", 0.1f);
        EditorUtility.SetDirty(mat);
        Stick("ScrollBranch", tree, start, tipOut, 0.07f, 0.035f, mat);
        Stick("ScrollCord", tree, tip, new Vector3(m.x, m.y + 0.25f, m.z), 0.008f, 0.008f, mat);
    }

    static void Stick(string name, Transform parent, Vector3 a, Vector3 b, float r0, float r1, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.DestroyImmediate(go.GetComponent<Collider>());          // ne doit pas bloquer le rayon d'interaction
        go.name = name;
        go.transform.SetParent(parent, true);
        go.transform.position = (a + b) / 2f;
        go.transform.rotation = Quaternion.FromToRotation(Vector3.up, b - a);
        float r = (r0 + r1);                                            // diamètre moyen
        go.transform.localScale = Vector3.one;
        var ls = go.transform.lossyScale;
        go.transform.localScale = new Vector3(r / ls.x, (b - a).magnitude / 2f / ls.y, r / ls.z);
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        go.isStatic = true;
    }

    static Mesh trunkMesh;
    static Mesh TrunkMesh()
    {
        if (trunkMesh != null) return trunkMesh;
        string path = HolotnaVegetation.MatDir + "/Sakura_Trunk.asset";
        AssetDatabase.DeleteAsset(path);
        var src = HolotnaVegetation.Prefab("Tree01A").GetComponentInChildren<MeshFilter>().sharedMesh;
        var m = new Mesh { name = "Sakura_Trunk" };
        m.SetVertices(src.vertices); m.SetNormals(src.normals); m.SetTangents(src.tangents);
        m.SetUVs(0, src.uv); m.SetColors(src.colors);
        m.subMeshCount = 1;
        m.SetTriangles(src.GetTriangles(1), 0);
        m.RecalculateBounds();
        AssetDatabase.CreateAsset(m, path);
        return trunkMesh = m;
    }

    static void Materials()
    {
        var trunk = HolotnaVegetation.Mat("M_H_Trunk", "Trunk01A");
        var leafA = HolotnaVegetation.Mat("M_H_LeafA", "Leaf01A");
        var leafB = HolotnaVegetation.Mat("M_H_LeafB", "Leaf01B");
        // Couleur (pas de vent) : le cerisier est fait de buissons Bush01 roses, voir Sakura()
        AssetDatabase.DeleteAsset(HolotnaVegetation.MatDir + "/M_H_LeafSakura.mat");
        var bush = HolotnaVegetation.Mat("M_H_Bush", "Bush01", HolotnaVegetation.TuneBush);
        var bushPink = HolotnaVegetation.Mat("M_H_BushSakura", "Bush01", m =>
        { m.SetColor("_Primary_Color", PinkA); m.SetColor("_Secondary_Color", PinkB); });
        greenA = new Dictionary<string, Material> { { "Leaf01A", leafA }, { "Trunk01A", trunk } };
        greenB = new Dictionary<string, Material> { { "Leaf01A", leafB }, { "Trunk01A", trunk } };
        sakura = new Dictionary<string, Material> { { "Trunk01A", trunk } };
        bushGreen = new Dictionary<string, Material> { { "Bush01", bush } };
        bushSakura = new Dictionary<string, Material> { { "Bush01", bushPink } };
    }

    static int BorderBushes(Transform parent)
    {
        var terrain = Object.FindAnyObjectByType<Terrain>();
        var blockers = new List<Vector3>();
        foreach (var n in new[] { "Island_Blockout/House", "Island_Blockout/Runes", "Island_Blockout/Lanterns", "Island_Blockout/Torii", "Island_Blockout/Path", "Island_Blockout/Docks", "Markers" })
            foreach (Transform t in GameObject.Find(n).GetComponentsInChildren<Transform>()) blockers.Add(t.position);
        // Tunnel du coin de la montagne : rien devant ni dedans
        var tunnel = GameObject.Find("Dressing/Corner/Tunnel_Center");
        if (tunnel != null) for (float x = -6f; x <= 6f; x += 1.5f) blockers.Add(tunnel.transform.position + Vector3.right * x);
        var g = new GameObject("Bushes").transform; g.SetParent(parent, false);
        int count = 0;
        // Massifs de 2 à 4 buissons qui se chevauchent, plutôt que des boules isolées (effet « pois » vu de loin)
        for (int i = 0; i < 600 && count < 62; i++)
        {
            float a = R(0f, 6.283f), k = R(0.7f, 0.93f);
            var p = new Vector3(Mathf.Cos(a) * 28f * k, 0f, Mathf.Sin(a) * 18.5f * k);
            float h = terrain.SampleHeight(p) + terrain.transform.position.y;
            if (h < 1.2f) continue;
            p.y = h - 0.15f;
            bool blocked = false;
            foreach (var bl in blockers) if (new Vector2(bl.x - p.x, bl.z - p.z).sqrMagnitude < 2.6f * 2.6f) { blocked = true; break; }
            if (blocked) continue;
            int n = rng.Next(2, 5);
            for (int j = 0; j < n; j++)
            {
                var q = j == 0 ? p : p + Quaternion.Euler(0, R(0, 360), 0) * Vector3.forward * R(0.9f, 1.5f);
                q.y = terrain.SampleHeight(q) + terrain.transform.position.y - 0.15f;
                if (q.y < 1.05f) continue;
                float s = R(1.5f, 2.8f) / BushW * (j == 0 ? 1f : 0.8f);
                HolotnaVegetation.Place("Bush01", g, "Bush_" + count, q, R(0, 360), new Vector3(s, s * R(0.75f, 1.05f), s), bushGreen, castShadows: false);   // ombres coupées : appels de dessin (WebGL mobile)
                count++;
            }
            blockers.Add(p);
        }
        return count;
    }

    // =====================================================================
    // Textures de grappes (feuilles / fleurs de cerisier) dessinées par code
    // =====================================================================
    static Texture2D ClusterTexture(string name, bool blossom)
    {
        string path = GenDir + "/" + name + ".png";
        if (!File.Exists(path))
        {
            const int N = 512;
            var acc = new Color[N * N];
            var tr = new Random(blossom ? 5 : 3);
            float Rf(float a, float b) => a + (float)tr.NextDouble() * (b - a);
            Vector2 Blob()
            {
                // Répartition en tache irrégulière (bords qui s'effilochent)
                float ang = Rf(0, 6.283f), rad = Mathf.Pow(Rf(0, 1), 0.6f) * 0.42f;
                return new Vector2(0.5f + Mathf.Cos(ang) * rad, 0.5f + Mathf.Sin(ang) * rad * 0.9f);
            }
            void Leaf(Vector2 c, float len, float wid, float ang, Color col)
            {
                float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
                int x0 = Mathf.Max(0, (int)((c.x - len) * N)), x1 = Mathf.Min(N - 1, (int)((c.x + len) * N));
                int y0 = Mathf.Max(0, (int)((c.y - len) * N)), y1 = Mathf.Min(N - 1, (int)((c.y + len) * N));
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float dx = x / (float)N - c.x, dy = y / (float)N - c.y;
                        float u = (dx * ca + dy * sa) / len, v = (-dx * sa + dy * ca) / wid;   // u ∈ [-1,1] le long
                        if (u < -1 || u > 1) continue;
                        float half = Mathf.Pow(Mathf.Max(0, 1 - u * u), 0.7f) * (u < 0 ? 1f : 0.9f);
                        float e = Mathf.Abs(v) / Mathf.Max(half, 1e-3f);
                        if (e > 1) continue;
                        float a = Mathf.Clamp01((1 - e) * 6f);
                        float shade = 0.82f + 0.22f * (1 - e) - (Mathf.Abs(v) < 0.06f ? 0.12f : 0f) + 0.08f * u;
                        var cc = new Color(col.r * shade, col.g * shade, col.b * shade, 1f);
                        int idx = y * N + x;
                        acc[idx] = Color.Lerp(acc[idx], cc, a);
                        acc[idx].a = Mathf.Max(acc[idx].a, a);
                    }
            }
            if (!blossom)
            {
                for (int i = 0; i < 1100; i++)
                {
                    var c = Blob();
                    float g = Rf(0.38f, 0.62f);
                    var col = Color.HSVToRGB(Rf(0.2f, 0.29f), Rf(0.55f, 0.8f), g);
                    Leaf(c, Rf(0.025f, 0.045f), Rf(0.011f, 0.018f), Rf(0, 6.283f), col);
                }
            }
            else
            {
                // Quelques feuilles bronze-vert sous les fleurs
                for (int i = 0; i < 120; i++)
                    Leaf(Blob(), Rf(0.02f, 0.035f), Rf(0.009f, 0.014f), Rf(0, 6.283f), Color.HSVToRGB(Rf(0.08f, 0.2f), 0.55f, Rf(0.35f, 0.5f)));
                for (int i = 0; i < 430; i++)
                {
                    var c = Blob();
                    float pr = Rf(0.012f, 0.02f);
                    var col = Color.HSVToRGB(Rf(0.96f, 1.0f) % 1f, Rf(0.28f, 0.5f), Rf(0.88f, 1f)); // rose saumon
                    float rot = Rf(0, 6.283f);
                    for (int k = 0; k < 5; k++)
                    {
                        float a = rot + k * 1.2566f;
                        var pc = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * pr * 0.9f;
                        Leaf(pc, pr, pr * 0.75f, a, col);
                    }
                    Leaf(c, pr * 0.35f, pr * 0.35f, 0, new Color(0.75f, 0.25f, 0.35f));   // cœur
                }
            }
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
            var px = new Color32[N * N];
            for (int i = 0; i < px.Length; i++) px[i] = acc[i];
            tex.SetPixels32(px); tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.alphaIsTransparency = true; ti.mipmapEnabled = true; ti.mipMapsPreserveCoverage = true; ti.alphaTestReferenceValue = 0.5f;
            ti.maxTextureSize = 512; ti.wrapMode = TextureWrapMode.Clamp;
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material FoliageMaterial(string name, Texture2D tex, Color tint)
    {
        string path = GenDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", tint);
        m.SetFloat("_Smoothness", 0.15f);
        m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.5f); m.EnableKeyword("_ALPHATEST_ON");
        m.SetFloat("_Cull", 0f); m.doubleSidedGI = true;
        m.renderQueue = (int)RenderQueue.AlphaTest;
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    static float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
}
