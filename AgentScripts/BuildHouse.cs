// Phase 7 — Intérieur de la maison, énigme finale, barque et scène de fin (régénérable).
// À lancer après BuildPuzzles : unity command script run --file AgentScripts/BuildHouse.cs --entry BuildHouse.All --timeout 300
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KiriNoShima.Core;
using KiriNoShima.Interaction;
using KiriNoShima.Puzzles;
using KiriNoShima.UI;
using KiriNoShima.World;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static class BuildHouse
{
    const string Gen = "Assets/_Project/Art/Generated";
    const string Bank = Gen + "/House_Meshes.asset";
    static readonly Vector3 C = new Vector3(0f, 0f, 6f);
    const float W = 9f, D = 7f, Floor = 4.25f, WallH = 3.8f;
    // Porte de lune (mêmes valeurs que DressProps) : demi-largeur du mur, centre et rayon du cercle
    const float MoonHalf = 1.78f, MoonR = 1.55f, MoonCy = 1.45f;
    static Mesh bank;
    static TMP_FontAsset jp;
    static Material wood, woodLight, lacquer, gold, paper, roofM;
    static readonly Dictionary<string, Mesh> boxes = new Dictionary<string, Mesh>();

    public static string All()
    {
        AssetDatabase.Refresh();
        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Island.unity", OpenSceneMode.Single);
        AssetDatabase.DeleteAsset(Bank);
        bank = new Mesh { name = "House_Meshes" };
        AssetDatabase.CreateAsset(bank, Bank);
        boxes.Clear();
        jp = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Project/Art/Fonts/NotoSerifJP SDF.asset");
        wood = M("M_WoodDark"); woodLight = M("M_WoodFloor"); lacquer = M("M_ToriiBlack"); paper = M("M_Makimono");
        gold = Emissive("M_Gold", new Color(0.95f, 0.72f, 0.3f), new Color(0.12f, 0.08f, 0.02f), 0.75f, metallic: 1f);

        var old = GameObject.Find("Gameplay/House"); if (old) Object.DestroyImmediate(old);
        var oldB = GameObject.Find("Gameplay/BoatSystem"); if (oldB) Object.DestroyImmediate(oldB);
        var root = new GameObject("House").transform; root.SetParent(GameObject.Find("Gameplay").transform, false);

        Colliders(root);
        Interior(root);
        var screen = Byobu(root);
        Tokonoma(root);
        string fin = Final(root, screen);
        string furn = Furnish(root);
        Boat();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        string ending = EndingScene();
        AssetDatabase.SaveAssets();
        return $"maison haute, porte de lune, intérieur, paravent, tokonoma, {fin}, fontaine, {furn}, barque | " + ending;
    }

    // ---------------------------------------------------------------- collisions : maison creuse avec une porte
    static void Colliders(Transform root)
    {
        var walls = GameObject.Find("Island_Blockout/House/Walls");
        var bc = walls.GetComponent<BoxCollider>(); if (bc) Object.DestroyImmediate(bc);
        var g = new GameObject("Colliders").transform; g.SetParent(root, false);
        float y = Floor + WallH / 2f, hw = W / 2f, hd = D / 2f;
        Col(g, new Vector3(0, y, C.z + hd), new Vector3(W + 0.2f, WallH, 0.2f));
        Col(g, new Vector3(hw, y, C.z), new Vector3(0.2f, WallH, D + 0.2f));
        Col(g, new Vector3(-hw, y, C.z), new Vector3(0.2f, WallH, D + 0.2f));
        // Façade : murs pleins de part et d'autre, puis la porte de lune approchée par des bandes horizontales
        float seg = hw - MoonHalf, zf = C.z - hd - 0.01f;
        Col(g, new Vector3(-(MoonHalf + seg / 2f), y, zf), new Vector3(seg + 0.1f, WallH, 0.12f));
        Col(g, new Vector3(MoonHalf + seg / 2f, y, zf), new Vector3(seg + 0.1f, WallH, 0.12f));
        const int Bands = 14; float topY = MoonCy + MoonR;
        float Half(float yy) { float d = yy - MoonCy; return d * d >= MoonR * MoonR ? 0f : Mathf.Sqrt(MoonR * MoonR - d * d); }
        for (int k = 0; k < Bands; k++)
        {
            float y0 = topY * k / Bands, y1 = topY * (k + 1) / Bands;
            float open = Mathf.Min(Half(y0), Half(y1)), w = MoonHalf - open;
            if (w < 0.01f) continue;
            foreach (var sg in new[] { -1f, 1f })
                Col(g, new Vector3(sg * (open + w / 2f), Floor + (y0 + y1) / 2f, zf), new Vector3(w, y1 - y0, 0.12f));
        }
        Col(g, new Vector3(0, Floor + (topY + WallH) / 2f, zf), new Vector3(MoonHalf * 2f, WallH - topY, 0.12f));
        Col(g, new Vector3(0, Floor + WallH + 0.05f, C.z), new Vector3(W, 0.1f, D));   // plafond
    }

    static void Col(Transform p, Vector3 pos, Vector3 size)
    {
        var go = new GameObject("Wall"); go.transform.SetParent(p, false); go.transform.position = pos;
        go.AddComponent<BoxCollider>().size = size; go.isStatic = true;
    }

    // ---------------------------------------------------------------- sol, plafond, lampes
    static void Interior(Transform root)
    {
        var g = new GameObject("Interior").transform; g.SetParent(root, false);
        float ix = W / 2f - 0.11f, iz = D / 2f - 0.11f;
        var tatami = TatamiMaterial();
        Box("Tatami", g, new Vector3(0, Floor + 0.004f, C.z), new Vector3(ix * 2f, 0.008f, iz * 2f), tatami, 1.8f);
        // Liserés des tatamis (heri) : lignes sombres tous les 0,9 m / 1,8 m
        var heri = Flat("M_TatamiEdge", new Color(0.12f, 0.1f, 0.08f), 0.2f);
        for (float x = -ix + 1.8f; x < ix - 0.1f; x += 1.8f) Box("Heri", g, new Vector3(x, Floor + 0.01f, C.z), new Vector3(0.045f, 0.006f, iz * 2f), heri, 1f);
        for (float z = -iz + 0.9f; z < iz - 0.1f; z += 0.9f) Box("Heri", g, new Vector3(0, Floor + 0.01f, C.z + z), new Vector3(ix * 2f, 0.006f, 0.045f), heri, 1f);
        Box("Ceiling", g, new Vector3(0, Floor + WallH - 0.04f, C.z), new Vector3(ix * 2f, 0.06f, iz * 2f), woodLight, 1.6f);
        for (float x = -ix + 0.9f; x < ix; x += 0.9f) Box("Sao", g, new Vector3(x, Floor + WallH - 0.1f, C.z), new Vector3(0.05f, 0.05f, iz * 2f), wood, 1.8f);

        // Lampes andon (papier lumineux) dans deux coins
        var paperLit = Emissive("M_AndonPaper", new Color(1f, 0.93f, 0.8f), new Color(1.6f, 1.15f, 0.6f), 0.1f);
        // Maison laissée à l'abandon : la lampe du coin sud-ouest est renversée, éteinte, son papier jauni
        var paperOld = Flat("M_AndonPaperOld", new Color(0.72f, 0.62f, 0.45f), 0.05f);
        foreach (var p in new[] { new Vector3(-ix + 0.45f, 0, C.z - iz + 0.45f), new Vector3(ix - 0.45f, 0, C.z + iz - 0.5f) })
        {
            bool fallen = p.x < 0f;
            var a = new GameObject("Andon").transform; a.SetParent(g, false); a.position = new Vector3(p.x, Floor, p.z);
            LocalBox("Paper", a, new Vector3(0, 0.45f, 0), new Vector3(0.32f, 0.55f, 0.32f), fallen ? paperOld : paperLit);
            foreach (var cx in new[] { -0.17f, 0.17f }) foreach (var cz in new[] { -0.17f, 0.17f })
                LocalBox("Leg", a, new Vector3(cx, 0.36f, cz), new Vector3(0.03f, 0.72f, 0.03f), wood);
            if (fallen) { a.position = new Vector3(p.x + 0.35f, Floor + 0.18f, p.z + 0.1f); a.rotation = Quaternion.Euler(0, 35f, 90f); continue; }
            var l = new GameObject("Light").AddComponent<Light>(); l.transform.SetParent(a, false); l.transform.localPosition = new Vector3(0, 0.5f, 0);
            l.type = LightType.Point; l.color = new Color(1f, 0.75f, 0.45f); l.range = 7f; l.intensity = 1.3f; l.shadows = LightShadows.None;
        }
        // Coussins (zabuton) devant l'autel
        var zab = Flat("M_Zabuton", new Color(0.42f, 0.13f, 0.11f), 0.15f);   // rouge passé
        Box("Zabuton", g, new Vector3(-2.3f, Floor + 0.04f, C.z - 1.9f), new Vector3(0.6f, 0.08f, 0.65f), zab, 1f).transform.rotation = Quaternion.Euler(0, 23f, 0);
        Box("Zabuton", g, new Vector3(-1.75f, Floor + 0.3f, C.z - 2.95f), new Vector3(0.6f, 0.08f, 0.65f), zab, 1f).transform.rotation = Quaternion.Euler(64f, -12f, 0);
    }

    // ---------------------------------------------------------------- paravent (byōbu), contre le mur ouest
    static InspectableObject Byobu(Transform root)
    {
        var g = new GameObject("Byobu").transform; g.SetParent(root, false);
        g.position = new Vector3(-W / 2f + 0.55f, Floor, C.z);
        g.rotation = Quaternion.Euler(0, 90f, 0);   // face à l'est : le joueur le regarde face à l'ouest
        // De gauche à droite pour le joueur (du sud au nord) : Feu, Vent, Eau, Terre → lu de droite à gauche : Terre, Eau, Vent, Feu
        var scenes = new[] { "Fire", "Wind", "Water", "Earth" };
        float pw = 0.82f, ph = 1.75f;
        for (int i = 0; i < 4; i++)
        {
            var panel = new GameObject("Panel_" + scenes[i]).transform; panel.SetParent(g, false);
            float x = (1.5f - i) * pw * 0.95f;   // x local positif = sud : le panneau 0 (Feu) est à gauche du joueur
            panel.localPosition = new Vector3(x, 0.08f + ph / 2f, (i % 2 == 0 ? 0.12f : -0.02f));
            panel.localRotation = Quaternion.Euler(0, i % 2 == 0 ? 18f : -18f, 0);
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(q.GetComponent<Collider>());
            q.name = "Painting"; q.transform.SetParent(panel, false); q.transform.localRotation = Quaternion.Euler(0, 180, 0);
            q.transform.localPosition = new Vector3(0, 0, 0.012f); q.transform.localScale = new Vector3(pw - 0.06f, ph - 0.06f, 1f);   // côté pièce (+z local), devant le dos laqué
            q.GetComponent<MeshRenderer>().sharedMaterial = PaintingMaterial(scenes[i]);
            LocalBox("Back", panel, Vector3.zero, new Vector3(pw, ph, 0.02f), lacquer);
            LocalBox("FrameTop", panel, new Vector3(0, ph / 2f, 0.012f), new Vector3(pw, 0.04f, 0.03f), lacquer);
            LocalBox("FrameBottom", panel, new Vector3(0, -ph / 2f, 0.012f), new Vector3(pw, 0.04f, 0.03f), lacquer);
        }
        var bc = g.gameObject.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.08f + ph / 2f, 0.05f); bc.size = new Vector3(pw * 4f, ph, 0.35f);
        var insp = g.gameObject.AddComponent<InspectableObject>();
        insp.Configure("insp.screen.title", "insp.screen.desc", 0.6f, new Vector3(0f, 180f, 0f));
        return insp;
    }

    static Material PaintingMaterial(string scene)
    {
        string tPath = $"{Gen}/T_Byobu_{scene}.png";
        if (!File.Exists(tPath))
        {
            const int Wt = 256, Ht = 512;
            var px = new Color[Wt * Ht];
            var r = new System.Random(scene.GetHashCode());
            Color goldBg(int x, int y) { float n = Mathf.PerlinNoise(x * 0.05f, y * 0.05f); return new Color(0.86f + 0.06f * n, 0.68f + 0.06f * n, 0.32f + 0.05f * n); }
            for (int y = 0; y < Ht; y++) for (int x = 0; x < Wt; x++) px[y * Wt + x] = goldBg(x, y);
            void Disc(float cx, float cy, float rad, Color c, float soft = 1.5f)
            {
                for (int y = (int)(cy - rad - 2); y <= cy + rad + 2; y++) for (int x = (int)(cx - rad - 2); x <= cx + rad + 2; x++)
                {
                    if (x < 0 || y < 0 || x >= Wt || y >= Ht) continue;
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    float a = Mathf.Clamp01((rad - d) / soft);
                    px[y * Wt + x] = Color.Lerp(px[y * Wt + x], c, a * c.a);
                }
            }
            switch (scene)
            {
                case "Earth":   // montagne enneigée sur fond d'or, nuages stylisés
                    for (int y = 0; y < Ht; y++) for (int x = 0; x < Wt; x++)
                    {
                        float fx = x / (float)Wt, fy = y / (float)Ht;
                        float top = 0.72f - 1.3f * Mathf.Pow(Mathf.Abs(fx - 0.5f), 1.25f);
                        if (fy < top && fy > 0.18f) px[y * Wt + x] = fy > top - 0.12f ? new Color(0.96f, 0.96f, 0.93f) : new Color(0.32f, 0.36f, 0.42f);
                        if (fy < 0.2f) px[y * Wt + x] = new Color(0.22f, 0.36f, 0.22f);
                    }
                    for (int k = 0; k < 4; k++) Disc(40 + k * 50, 400 + (k % 2) * 25, 22, new Color(1f, 0.96f, 0.85f, 0.85f), 4f);
                    break;
                case "Water":   // lac : vagues bleues, reflet de lune
                    for (int y = 0; y < Ht; y++) for (int x = 0; x < Wt; x++)
                    {
                        float fy = y / (float)Ht;
                        if (fy < 0.6f)
                        {
                            float wave = Mathf.Sin(x * 0.12f + y * 0.05f) * 0.5f + 0.5f;
                            var c = Color.Lerp(new Color(0.12f, 0.26f, 0.42f), new Color(0.3f, 0.5f, 0.66f), wave * (0.4f + fy));
                            if ((y % 22) < 2 && wave > 0.6f) c = new Color(0.85f, 0.9f, 0.95f);
                            px[y * Wt + x] = c;
                        }
                    }
                    Disc(170, 410, 30, new Color(0.98f, 0.97f, 0.9f, 1f));
                    for (int k = 0; k < 6; k++) Disc(170 + (float)(r.NextDouble() * 14 - 7), 280 - k * 34, 10 - k, new Color(0.95f, 0.95f, 0.85f, 0.7f), 3f);
                    break;
                case "Wind":    // pétales emportés en tourbillon
                    for (int k = 0; k < 140; k++)
                    {
                        float t = (float)r.NextDouble();
                        float cx = 30 + t * 200 + Mathf.Sin(t * 9f) * 40, cy = 80 + t * 360 + Mathf.Cos(t * 7f) * 50;
                        Disc(cx + (float)(r.NextDouble() * 30 - 15), cy + (float)(r.NextDouble() * 30 - 15), 4 + (float)r.NextDouble() * 4, new Color(0.96f, 0.6f, 0.64f, 0.95f));
                    }
                    for (int y = 0; y < Ht; y++) for (int x = 0; x < Wt; x++)
                    {
                        float s = Mathf.Sin(x * 0.03f + y * 0.012f) ; if (Mathf.Abs(s) < 0.02f) px[y * Wt + x] = Color.Lerp(px[y * Wt + x], new Color(1f, 0.95f, 0.85f), 0.6f);
                    }
                    break;
                case "Fire":    // lanternes allumées dans la nuit
                    for (int y = 0; y < Ht; y++) for (int x = 0; x < Wt; x++) { float fy = y / (float)Ht; px[y * Wt + x] = Color.Lerp(new Color(0.06f, 0.08f, 0.16f), new Color(0.12f, 0.12f, 0.24f), fy); }
                    for (int k = 0; k < 30; k++) Disc((float)r.NextDouble() * Wt, 300 + (float)r.NextDouble() * 200, 1.2f, new Color(1f, 1f, 0.9f, 0.9f), 1f);
                    foreach (var (lx, ly) in new[] { (60f, 120f), (150f, 200f), (205f, 90f) })
                    {
                        for (int y = (int)ly - 60; y < ly + 50; y++) for (int x = (int)lx - 18; x < lx + 18; x++) if (x >= 0 && x < Wt && y >= 0) px[y * Wt + x] = new Color(0.32f, 0.32f, 0.34f);
                        Disc(lx, ly + 8, 26, new Color(1f, 0.62f, 0.2f, 0.45f), 18f);
                        for (int y = (int)ly; y < ly + 18; y++) for (int x = (int)lx - 8; x < lx + 8; x++) px[y * Wt + x] = new Color(1f, 0.78f, 0.35f);
                    }
                    break;
            }
            var tex = new Texture2D(Wt, Ht, TextureFormat.RGBA32, true); tex.SetPixels(px); tex.Apply();
            File.WriteAllBytes(tPath, tex.EncodeToPNG()); Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(tPath);
        }
        string mPath = $"{Gen}/M_Byobu_{scene}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(mPath);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, mPath); }
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tPath)); m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", 0.35f);
        EditorUtility.SetDirty(m);
        return m;
    }

    // ---------------------------------------------------------------- tokonoma et calligraphie (mur nord, côté ouest)
    static void Tokonoma(Transform root)
    {
        var g = new GameObject("Tokonoma").transform; g.SetParent(root, false);
        float zWall = C.z + D / 2f - 0.11f, x = -2.6f;
        Box("Toko_Platform", g, new Vector3(x, Floor + 0.07f, zWall - 0.42f), new Vector3(2.0f, 0.14f, 0.84f), wood, 1.8f);
        Box("Tokobashira", g, new Vector3(x + 1.05f, Floor + WallH / 2f, zWall - 0.45f), new Vector3(0.14f, WallH, 0.14f), wood, 1.8f);
        // Kakejiku : rouleau suspendu, calligraphie verticale « 物語は右から左へ »
        var k = GameObject.CreatePrimitive(PrimitiveType.Cube); k.name = "Kakejiku"; k.transform.SetParent(g, false);
        k.transform.position = new Vector3(x, Floor + 1.45f, zWall - 0.04f);
        k.transform.localScale = new Vector3(0.62f, 1.6f, 0.02f);
        k.GetComponent<MeshRenderer>().sharedMaterial = Flat("M_KakejikuPaper", new Color(0.93f, 0.89f, 0.78f), 0.1f);
        var text = new GameObject("Calligraphy", typeof(RectTransform)).AddComponent<TextMeshPro>();
        text.transform.SetParent(k.transform, false);
        text.transform.localScale = new Vector3(1f / 0.62f, 1f / 1.6f, 1f / 0.02f);
        text.transform.localPosition = new Vector3(0, 0.02f, -0.6f);
        text.font = jp; text.text = "物\n語\nは\n右\nか\nら\n左\nへ";
        text.rectTransform.sizeDelta = new Vector2(0.3f, 1.35f);
        text.enableAutoSizing = true; text.fontSizeMin = 0.2f; text.fontSizeMax = 3f; text.lineSpacing = -20f;
        text.alignment = TextAlignmentOptions.Center; text.color = new Color(0.08f, 0.07f, 0.07f);
        Box("Roller_Top", g, new Vector3(x, Floor + 2.27f, zWall - 0.05f), new Vector3(0.72f, 0.04f, 0.04f), lacquer, 1f);
        Box("Roller_Bottom", g, new Vector3(x, Floor + 0.63f, zWall - 0.05f), new Vector3(0.72f, 0.05f, 0.05f), lacquer, 1f);
        var insp = k.AddComponent<InspectableObject>();
        insp.Configure("insp.kakejiku.title", "insp.kakejiku.desc", 0.6f, Vector3.zero);
        // Ikebana : une branche de cerisier dans un vase
        Box("Vase", g, new Vector3(x - 0.55f, Floor + 0.3f, zWall - 0.4f), new Vector3(0.14f, 0.3f, 0.14f), lacquer, 1f);
    }

    // ---------------------------------------------------------------- énigme finale : coffre à serrure soleils/lunes, orbes, fontaine
    const string ChestFbx = "Assets/Animated PBR Chest Demo/Fbx/Animated PBR Chest _Wood_Demo.fbx";
    const string ChestClip = "Assets/Animated PBR Chest Demo/Animation/Animated PBR Chest _Opening_UnCommon.anim";
    const string Art = "Assets/_Project/Art/Interior";
    const float ChestWidth = 1.15f, ChestYaw = 180f, CellSize = 0.05f;
    const float LockHeight = 0.36f, ChestOpenEnd = 1f;
    static readonly Vector3 ChestPos = new Vector3(1.4f, Floor, C.z + D / 2f - 0.11f - 1.25f);

    static string Final(Transform root, InspectableObject screen)
    {
        var g = new GameObject("Altar").transform; g.SetParent(root, false);
        float zWall = C.z + D / 2f - 0.11f, x = ChestPos.x;
        // Kamidana : étagère sacrée et petit sanctuaire au-dessus du coffre
        Box("Kamidana", g, new Vector3(x, Floor + 2.25f, zWall - 0.18f), new Vector3(1.4f, 0.05f, 0.36f), woodLight, 1.6f);
        Box("Miya", g, new Vector3(x, Floor + 2.45f, zWall - 0.2f), new Vector3(0.5f, 0.35f, 0.25f), woodLight, 1.6f);
        Box("Miya_Roof", g, new Vector3(x, Floor + 2.66f, zWall - 0.2f), new Vector3(0.62f, 0.06f, 0.34f), M("M_Roof"), 1f);
        Box("Shimenawa", g, new Vector3(x, Floor + 2.18f, zWall - 0.38f), new Vector3(1.4f, 0.05f, 0.05f), Flat("M_Rope", new Color(0.8f, 0.72f, 0.5f), 0.1f), 1f);

        // ----- Coffre (pack « Animated PBR Chest », matériau copié en URP)
        var chestT = new GameObject("Chest").transform; chestT.SetParent(g, false);
        chestT.position = ChestPos; chestT.rotation = Quaternion.Euler(0, ChestYaw, 0);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ChestFbx));
        PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        model.name = "Model"; model.transform.SetParent(chestT, false);
        // Animator gardé, sans contrôleur : hors de l'éditeur, AnimationClip.SampleAnimation exige un Animator sur le modèle
        foreach (var an in model.GetComponentsInChildren<Animator>(true)) { an.runtimeAnimatorController = null; an.applyRootMotion = false; }
        var chestAn = model.GetComponent<Animator>(); if (chestAn == null) chestAn = model.AddComponent<Animator>();
        if (chestAn.avatar == null) chestAn.avatar = AssetDatabase.LoadAllAssetsAtPath(ChestFbx).OfType<Avatar>().FirstOrDefault();
        var smr = model.GetComponentInChildren<SkinnedMeshRenderer>();
        smr.sharedMaterial = ChestMaterial();
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ChestClip);
        clip.SampleAnimation(model, 0f);
        model.transform.localScale = Vector3.one;
        var bakedM = new Mesh(); smr.BakeMesh(bakedM, true);
        var bb = bakedM.bounds; Object.DestroyImmediate(bakedM);
        // Le maillage cuit est dans l'espace du SkinnedMeshRenderer : on le ramène dans celui du modèle
        var smrT = smr.transform;
        Vector3 bmin = model.transform.InverseTransformPoint(smrT.TransformPoint(bb.min)), bmax = model.transform.InverseTransformPoint(smrT.TransformPoint(bb.max));
        var lo = Vector3.Min(bmin, bmax); var hi = Vector3.Max(bmin, bmax); var size = hi - lo; var ctr = (lo + hi) / 2f;
        float scale = ChestWidth / Mathf.Max(size.x, size.z);
        model.transform.localScale = Vector3.one * scale;
        model.transform.localPosition = new Vector3(-ctr.x * scale, -lo.y * scale, -ctr.z * scale);
        smr.updateWhenOffscreen = true;
        float chestH = size.y * scale, chestD = Mathf.Min(size.x, size.z) * scale;
        var col = chestT.gameObject.AddComponent<BoxCollider>();
        col.center = new Vector3(0, chestH * 0.32f, 0); col.size = new Vector3(ChestWidth * 0.95f, chestH * 0.64f, chestD * 0.95f);
        var cl = new GameObject("ChestLight").AddComponent<Light>(); cl.transform.SetParent(chestT, false); cl.transform.localPosition = new Vector3(0, chestH + 0.3f, 0);
        cl.type = LightType.Point; cl.color = new Color(1f, 0.8f, 0.55f); cl.range = 3.5f; cl.intensity = 1.6f; cl.shadows = LightShadows.None;

        // ----- Serrure : plaque 6 × 6 sur la face avant (vers −z monde, face au joueur)
        var board = new GameObject("TangoBoard").transform; board.SetParent(chestT, false);
        float frontZ = ChestPos.z - chestD / 2f - 0.012f;
        board.position = new Vector3(x, Floor + chestH * LockHeight, frontZ); board.rotation = Quaternion.identity;
        float side = CellSize * 6f;
        var plateM = Emissive("M_TangoPlate", new Color(0.16f, 0.09f, 0.05f), new Color(0.01f, 0.006f, 0.003f), 0.55f);
        var plate = LocalBox("Plate", board, new Vector3(0, 0, 0.004f), new Vector3(side + 0.05f, side + 0.05f, 0.012f), plateM);
        LocalBox("Frame", board, new Vector3(0, 0, 0.007f), new Vector3(side + 0.075f, side + 0.075f, 0.01f), gold);
        var tileM = Flat("M_TangoTile", Color.white, 0.35f);
        var sunM = SymbolMaterial("Sun"); var moonM = SymbolMaterial("Moon"); var selM = SymbolMaterial("Select");
        var tiles = new Renderer[36]; var suns = new Renderer[36]; var moons = new Renderer[36];
        for (int i = 0; i < 36; i++)
        {
            var p = new Vector3((i % 6 - 2.5f) * CellSize, (2.5f - i / 6) * CellSize, 0f);
            tiles[i] = LocalBox("Tile_" + i, board, p + new Vector3(0, 0, -0.004f), new Vector3(CellSize * 0.9f, CellSize * 0.9f, 0.006f), tileM).GetComponent<Renderer>();
            suns[i] = Quad("Sun_" + i, board, p + new Vector3(0, 0, -0.0075f), CellSize * 0.78f, sunM);
            moons[i] = Quad("Moon_" + i, board, p + new Vector3(0, 0, -0.0075f), CellSize * 0.78f, moonM);
        }
        var sel = Quad("Selector", board, new Vector3(0, 0, -0.0082f), CellSize * 1.08f, selM);
        var lockCol = board.gameObject.AddComponent<BoxCollider>(); lockCol.size = new Vector3(side + 0.08f, side + 0.08f, 0.04f);

        // ----- Orbes numérotées (cachées dans le coffre, puis en grille 3 × 3 au-dessus)
        var orbM = Emissive("M_CodeOrb", Color.white, new Color(0.5f, 0.5f, 0.5f), 0.9f);
        var softDot = M("M_SoftDot");
        var orbs = new CodeOrb[9];
        var inside = new GameObject("OrbsInside").transform; inside.SetParent(chestT, false); inside.position = new Vector3(x, Floor + chestH * 0.45f, ChestPos.z);
        for (int d = 1; d <= 9; d++)
        {
            int r = (d - 1) / 3, c = (d - 1) % 3;
            var home = new Vector3(x + (c - 1) * 0.27f, Floor + chestH + 0.42f + (2 - r) * 0.27f, ChestPos.z - 0.25f);
            var o = new GameObject("Orb_" + d).transform; o.SetParent(g, false); o.position = home;
            var core = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(core.GetComponent<Collider>());
            core.name = "Core"; core.transform.SetParent(o, false); core.transform.localScale = Vector3.one * 0.15f;
            var coreR = core.GetComponent<MeshRenderer>(); coreR.sharedMaterial = orbM; coreR.shadowCastingMode = ShadowCastingMode.Off;
            var halo = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(halo.GetComponent<Collider>());
            halo.name = "Halo"; halo.transform.SetParent(o, false); halo.transform.localScale = Vector3.one * 0.32f;
            var haloR = halo.GetComponent<MeshRenderer>(); haloR.sharedMaterial = softDot; haloR.shadowCastingMode = ShadowCastingMode.Off; haloR.receiveShadows = false;
            var label = new GameObject("Digit", typeof(RectTransform)).AddComponent<TextMeshPro>();
            label.transform.SetParent(o, false); label.transform.localPosition = new Vector3(0, 0, -0.082f);
            label.font = jp; label.text = d.ToString(); label.rectTransform.sizeDelta = new Vector2(0.12f, 0.12f);
            label.alignment = TextAlignmentOptions.Center; label.enableAutoSizing = false; label.fontSize = 0.9f; label.fontStyle = FontStyles.Bold;
            label.color = new Color(0.1f, 0.05f, 0.03f);
            var sc = o.gameObject.AddComponent<SphereCollider>(); sc.radius = 0.1f;
            var co = o.gameObject.AddComponent<CodeOrb>();
            Set(co, "digit", d); Set(co, "core", coreR); Set(co, "halo", haloR); Set(co, "label", label); Set(co, "grab", sc);
            SetColor(co, "color", OrbColor(d)); SetVector(co, "home", home);
            orbs[d - 1] = co;
        }
        var tc = chestT.gameObject.AddComponent<TangoChest>();
        Set(tc, "board", board); Set(tc, "cellSize", CellSize);
        SetArray(tc, "tiles", tiles); SetArray(tc, "suns", suns); SetArray(tc, "moons", moons);
        Set(tc, "selector", sel); Set(tc, "plate", plate.GetComponent<Renderer>());
        Set(tc, "chestModel", model); Set(tc, "openClip", clip); Set(tc, "openClipEnd", ChestOpenEnd);
        Set(tc, "chestLight", cl); SetArray(tc, "orbs", orbs); Set(tc, "orbsInside", inside);

        // ----- Fontaine au centre de la pièce : socle, colonne, vasque, eau, jet ; quatre coupelles côté porte
        var f = new GameObject("Fountain").transform; f.SetParent(root, false); f.position = new Vector3(C.x, Floor, C.z);
        var stone = M("M_DoorBlock") ?? M("M_LanternStone");   // granit des blocs de la grotte
        Cyl("Plinth", f, new Vector3(0, 0.04f, 0), new Vector3(1.15f, 0.04f, 1.15f), stone);
        Cyl("Plinth2", f, new Vector3(0, 0.11f, 0), new Vector3(0.8f, 0.035f, 0.8f), stone);
        Cyl("Column", f, new Vector3(0, 0.5f, 0), new Vector3(0.36f, 0.36f, 0.36f), stone);
        Cyl("Collar", f, new Vector3(0, 0.84f, 0), new Vector3(0.55f, 0.03f, 0.55f), stone);
        Cyl("Basin", f, new Vector3(0, 0.92f, 0), new Vector3(1.0f, 0.06f, 1.0f), stone);
        // Rebord de la vasque : anneau de 24 segments autour de l'eau
        for (int k = 0; k < 24; k++)
        {
            float a = k * Mathf.PI * 2f / 24f;
            var seg = Box("Rim", f, f.position + new Vector3(Mathf.Cos(a) * 0.465f, 1.02f, Mathf.Sin(a) * 0.465f), new Vector3(0.075f, 0.09f, 0.13f), stone, 1f);
            seg.transform.rotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0);
        }
        var waterM = Emissive("M_FountainWater", new Color(0.18f, 0.42f, 0.55f), new Color(0.05f, 0.11f, 0.15f), 0.95f);
        var water = Cyl("Water", f, new Vector3(0, 1.0f, 0), new Vector3(0.88f, 0.004f, 0.88f), waterM).GetComponent<Renderer>();
        Cyl("Spout", f, new Vector3(0, 1.04f, 0), new Vector3(0.1f, 0.05f, 0.1f), stone);
        var fcol = f.gameObject.AddComponent<CapsuleCollider>(); fcol.center = new Vector3(0, 0.52f, 0); fcol.radius = 0.5f; fcol.height = 1.05f;
        var jet = FountainJet(f, new Vector3(0, 1.08f, 0));
        var fs = f.gameObject.AddComponent<AudioSource>(); fs.playOnAwake = false; fs.loop = true; fs.spatialBlend = 1f; fs.volume = 0.22f; fs.maxDistance = 9f; fs.rolloffMode = AudioRolloffMode.Linear;

        var puzzle = f.gameObject.AddComponent<FinalAltarPuzzle>();
        var cups = new OrbCup[4];
        var numbers = new[] { "一", "二", "三", "四" };
        for (int i = 0; i < 4; i++)
        {
            float a = Mathf.Deg2Rad * (-150f + 40f * i);
            var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            var cup = new GameObject("Cup_" + (i + 1)).transform; cup.SetParent(f, false);
            cup.localPosition = dir * 0.55f + Vector3.up * 1.035f;
            cup.localRotation = Quaternion.LookRotation(dir);
            LocalCyl("Stem", cup, new Vector3(0, 0.0f, 0), new Vector3(0.07f, 0.04f, 0.07f), stone);
            LocalCyl("Bowl", cup, new Vector3(0, 0.05f, 0), new Vector3(0.13f, 0.014f, 0.13f), gold);
            var seat = new GameObject("Seat").transform; seat.SetParent(cup, false); seat.localPosition = new Vector3(0, 0.12f, 0);
            var t = new GameObject("Number", typeof(RectTransform)).AddComponent<TextMeshPro>();
            t.transform.SetParent(f, false);
            t.transform.localPosition = dir * 0.515f + Vector3.up * 0.92f; t.transform.localRotation = Quaternion.LookRotation(-dir);
            t.font = jp; t.text = numbers[i]; t.rectTransform.sizeDelta = new Vector2(0.14f, 0.12f);
            t.alignment = TextAlignmentOptions.Center; t.enableAutoSizing = false; t.fontSize = 1.8f; t.color = new Color(0.78f, 0.58f, 0.22f);
            var cc = cup.gameObject.AddComponent<BoxCollider>(); cc.center = new Vector3(0, 0.08f, 0); cc.size = new Vector3(0.2f, 0.22f, 0.2f);
            var oc = cup.gameObject.AddComponent<OrbCup>();
            Set(oc, "index", i); Set(oc, "seat", seat); Set(oc, "puzzle", puzzle);
            cups[i] = oc;
        }
        // Clochette (suzu) cachée sous l'eau, au centre de la vasque
        var bell = new GameObject("Suzu").transform; bell.SetParent(f, false); bell.localPosition = new Vector3(0, 0.93f, 0);
        foreach (var (bx, by) in new[] { (-0.04f, 0f), (0.04f, 0f), (0f, 0.06f) })
        {
            var s = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(s.GetComponent<Collider>());
            s.transform.SetParent(bell, false); s.transform.localPosition = new Vector3(bx, by, 0); s.transform.localScale = Vector3.one * 0.07f;
            s.GetComponent<MeshRenderer>().sharedMaterial = gold;
        }
        LocalBox("Cord", bell, new Vector3(0, 0.13f, 0), new Vector3(0.012f, 0.12f, 0.012f), Flat("M_RedCord", new Color(0.7f, 0.1f, 0.08f), 0.3f));
        var bellCol = bell.gameObject.AddComponent<SphereCollider>(); bellCol.radius = 0.12f; bellCol.center = new Vector3(0, 0.03f, 0);
        bell.gameObject.AddComponent<AudioSource>();
        var suzu = bell.gameObject.AddComponent<SuzuBell>(); Set(suzu, "altar", puzzle);
        var bl = new GameObject("BellLight").AddComponent<Light>(); bl.transform.SetParent(f, false); bl.transform.localPosition = new Vector3(0, 1.7f, 0);
        bl.type = LightType.Point; bl.color = new Color(0.75f, 0.9f, 1f); bl.range = 4f; bl.intensity = 0f; bl.shadows = LightShadows.None;

        SetArray(puzzle, "cups", cups);
        Set(puzzle, "chest", tc); Set(puzzle, "bell", bell); Set(puzzle, "bellLight", bl);
        Set(puzzle, "water", water); Set(puzzle, "jet", jet); Set(puzzle, "screenInspect", screen); Set(puzzle, "flow", fs);
        return $"coffre ×{scale:F3} ({ChestWidth:F2} × {chestH:F2} × {chestD:F2} m)";
    }

    static Color OrbColor(int d)
    {
        // Neuf teintes vives (bleu, rouge, or… comme les comètes de la référence)
        var hues = new[] { 0.58f, 0.0f, 0.12f, 0.33f, 0.78f, 0.5f, 0.07f, 0.9f, 0.66f };
        return Color.HSVToRGB(hues[d - 1], d == 3 ? 0.65f : 0.75f, 1f);
    }

    static Material ChestMaterial()
    {
        Directory.CreateDirectory(Art);
        string p = Art + "/M_Chest.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, p); }
        const string T = "Assets/Animated PBR Chest Demo/Textures/WoodChest_Wood_Chest_";
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(T + "AlbedoTransparency.png"));
        m.SetColor("_BaseColor", new Color(0.82f, 0.78f, 0.74f));
        m.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(T + "MetallicSmoothness.png")); m.EnableKeyword("_METALLICSPECGLOSSMAP");
        m.SetFloat("_Smoothness", 0.6f);
        m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(T + "Normal.png")); m.EnableKeyword("_NORMALMAP");
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Symboles de la serrure (soleil, lune, cadre de sélection) : textures dessinées par code, découpe alpha.</summary>
    static Material SymbolMaterial(string kind)
    {
        var tex = DrawTex($"T_Tango{kind}", 128, (u01, v01) =>
        {
            float u = u01 * 2f - 1f, v = v01 * 2f - 1f, r = Mathf.Sqrt(u * u + v * v);
            if (kind == "Sun")
            {
                float ang = Mathf.Atan2(v, u), ray = 0.72f + 0.2f * Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 4f)), 6f);
                if (r < 0.5f) return Color.Lerp(new Color(1f, 0.86f, 0.3f), new Color(0.98f, 0.55f, 0.1f), r / 0.5f);
                if (r < ray) return new Color(0.95f, 0.5f, 0.08f);
            }
            else if (kind == "Moon")
            {
                float r2 = Mathf.Sqrt((u - 0.32f) * (u - 0.32f) + (v - 0.2f) * (v - 0.2f));
                if (r < 0.78f && r2 > 0.62f) return Color.Lerp(new Color(0.75f, 0.85f, 1f), new Color(0.3f, 0.42f, 0.78f), Mathf.Clamp01((r - 0.3f) / 0.5f));
            }
            else if (Mathf.Max(Mathf.Abs(u), Mathf.Abs(v)) > 0.84f) return new Color(1f, 0.92f, 0.45f);
            return new Color(0, 0, 0, 0);
        });
        var m = AlphaMat($"M_Tango{kind}", tex, false, Color.white);
        m.SetFloat("_Smoothness", 0.3f);
        m.EnableKeyword("_EMISSION"); m.SetTexture("_EmissionMap", tex);
        m.SetColor("_EmissionColor", kind == "Select" ? new Color(0.9f, 0.75f, 0.3f) : new Color(0.25f, 0.25f, 0.25f));
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        m.SetFloat("_Cull", 2f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Renderer Quad(string name, Transform parent, Vector3 lp, float size, Material m)
    {
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(q.GetComponent<Collider>());
        q.name = name; q.transform.SetParent(parent, false); q.transform.localPosition = lp; q.transform.localScale = new Vector3(size, size, 1f);
        var r = q.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off;
        return r;
    }

    static GameObject Cyl(string name, Transform parent, Vector3 lp, Vector3 scale, Material m)
    {
        var c = LocalCyl(name, parent, lp, scale, m); c.isStatic = true; return c;
    }

    static GameObject LocalCyl(string name, Transform parent, Vector3 lp, Vector3 scale, Material m)
    {
        var c = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.DestroyImmediate(c.GetComponent<Collider>());
        c.name = name; c.transform.SetParent(parent, false); c.transform.localPosition = lp; c.transform.localScale = scale;
        c.GetComponent<MeshRenderer>().sharedMaterial = m;
        return c;
    }

    static ParticleSystem FountainJet(Transform parent, Vector3 lp)
    {
        var go = new GameObject("Jet"); go.transform.SetParent(parent, false); go.transform.localPosition = lp;
        go.transform.localRotation = Quaternion.Euler(-90, 0, 0);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main; main.loop = true; main.startLifetime = 0.75f; main.startSpeed = new ParticleSystem.MinMaxCurve(1.1f, 1.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.018f, 0.032f); main.gravityModifier = 0.55f; main.maxParticles = 120;
        main.startColor = new Color(0.75f, 0.9f, 1f, 0.75f); main.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = ps.emission; em.rateOverTime = 45f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 9f; sh.radius = 0.01f;
        var col = ps.colorOverLifetime; col.enabled = true;
        var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            new[] { new GradientAlphaKey(0.9f, 0), new GradientAlphaKey(0.7f, 0.7f), new GradientAlphaKey(0f, 1) }); col.color = gr;
        var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = M("M_SoftDot"); r.shadowCastingMode = ShadowCastingMode.Off;
        return ps;
    }

    // ---------------------------------------------------------------- mobilier et maison laissée à l'abandon
    static string Furnish(Transform root)
    {
        var g = new GameObject("Furnishing").transform; g.SetParent(root, false);
        var rng = new System.Random(33);
        float ix = W / 2f - 0.11f, iz = D / 2f - 0.11f;
        Directory.CreateDirectory(Art);

        // Caisses de bois usées (pack « Worn wooden crate », matériau copié en URP) : piles dans deux coins
        var crateMesh = AssetDatabase.LoadAllAssetsAtPath("Assets/Hocker/Worn wooden crate/Box/Meshes/box_low.fbx").OfType<Mesh>().First();
        var crateM = CrateMaterial();
        int crates = 0;
        void Crate(Vector3 basePos, float size, float yaw, float tilt = 0f)
        {
            var go = new GameObject("Crate"); go.transform.SetParent(g, false);
            go.transform.position = basePos + Vector3.up * size / 2f;
            go.transform.rotation = Quaternion.Euler(tilt, yaw, 0);
            go.transform.localScale = Vector3.one * size / 2f;
            go.AddComponent<MeshFilter>().sharedMesh = crateMesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = crateM;
            go.AddComponent<BoxCollider>().size = Vector3.one * 2f;
            go.isStatic = true; crates++;
        }
        // Coin sud-est (à droite en entrant)
        var se = new Vector3(ix, Floor, C.z - iz);
        Crate(se + new Vector3(-0.36f, 0, 0.36f), 0.62f, 4f);
        Crate(se + new Vector3(-1.02f, 0, 0.34f), 0.55f, -9f);
        Crate(se + new Vector3(-0.34f, 0, 1.0f), 0.55f, 13f);
        Crate(se + new Vector3(-0.4f, 0.62f, 0.4f), 0.5f, 24f);
        Crate(se + new Vector3(-0.98f, 0.55f, 0.38f), 0.42f, -18f);
        Crate(se + new Vector3(-0.42f, 1.12f, 0.42f), 0.36f, 41f);
        // Coin nord-est : une petite pile, une caisse isolée ; une autre près de la porte, côté ouest
        var ne = new Vector3(ix, Floor, C.z + iz);
        Crate(ne + new Vector3(-0.35f, 0, -0.95f), 0.58f, -6f);
        Crate(ne + new Vector3(-0.38f, 0.58f, -0.92f), 0.45f, 17f);
        Crate(ne + new Vector3(-1.25f, 0, -0.5f), 0.5f, 33f);
        Crate(new Vector3(-2.2f, Floor, C.z - iz + 0.55f), 0.48f, 27f);

        // Étagères poussiéreuses (pack « Low Poly Interior Props », variantes « Dirty », matériaux copiés)
        GameObject Prop(string prefab, Vector3 pos, float yaw, Vector3? euler = null)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/3Digitalis/LowPolyInteriorPropsPack/Prefabs/{prefab}.prefab");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.transform.SetParent(g, false); go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(euler ?? new Vector3(0, yaw, 0));
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
                r.sharedMaterials = r.sharedMaterials.Select(CopyMat).ToArray();
            foreach (var c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            return go;
        }
        // Mur est : deux étagères l'une au-dessus de l'autre, et une troisième plus loin
        float ex = ix - 0.16f;
        foreach (var (z, y) in new[] { (C.z - 0.2f, 1.25f), (C.z - 0.2f, 1.8f), (C.z + 1.6f, 1.5f) })
            Prop("P_Shelf_Dirty", new Vector3(ex, Floor + y, z), ShelfYaw);
        Prop("P_Books_01_Dirty", new Vector3(ex, Floor + 1.27f, C.z - 0.55f), ShelfYaw);
        Prop("P_Books_02_Dirty", new Vector3(ex, Floor + 1.27f, C.z + 0.05f), ShelfYaw + 15f);
        Prop("P_Clock_Dirty", new Vector3(ex, Floor + 1.82f, C.z - 0.45f), ShelfYaw);
        Prop("P_Plant_Dirty", new Vector3(ex, Floor + 1.82f, C.z + 0.1f), ShelfYaw);
        Prop("P_Books_02_Dirty", new Vector3(ex, Floor + 1.52f, C.z + 1.45f), ShelfYaw - 10f);
        // Mur sud (à gauche de la porte) : une étagère ; un livre tombé au sol
        Prop("P_Shelf_Dirty", new Vector3(-3.1f, Floor + 1.45f, C.z - iz + 0.16f), ShelfYaw - 90f);
        Prop("P_Books_01_Dirty", new Vector3(-3.35f, Floor + 1.47f, C.z - iz + 0.16f), ShelfYaw - 100f);
        Prop("P_Books_01_Dirty", new Vector3(ex - 0.55f, Floor + 0.02f, C.z + 0.5f), 0, new Vector3(0, 63f, 88f));

        // Poutres d'entrait sous le haut plafond, lanterne de papier suspendue (référence HouseInterior)
        foreach (var z in new[] { C.z - 1.6f, C.z + 1.6f })
            Box("TieBeam", g, new Vector3(0, Floor + WallH - 0.55f, z), new Vector3(W - 0.2f, 0.22f, 0.2f), wood, 1.8f);
        var paperLit = M("M_AndonPaper");
        var lantern = new GameObject("Chochin").transform; lantern.SetParent(g, false); lantern.position = new Vector3(-1.7f, Floor + 2.45f, C.z - 1.6f);
        var body = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(body.GetComponent<Collider>());
        body.name = "Paper"; body.transform.SetParent(lantern, false); body.transform.localScale = new Vector3(0.42f, 0.55f, 0.42f); body.GetComponent<MeshRenderer>().sharedMaterial = paperLit;
        LocalCyl("Cap_Top", lantern, new Vector3(0, 0.27f, 0), new Vector3(0.2f, 0.02f, 0.2f), lacquer);
        LocalCyl("Cap_Bottom", lantern, new Vector3(0, -0.27f, 0), new Vector3(0.2f, 0.02f, 0.2f), lacquer);
        float cord = WallH - 0.66f - 2.45f - 0.27f;
        LocalBox("Cord", lantern, new Vector3(0, 0.27f + cord / 2f, 0), new Vector3(0.012f, cord, 0.012f), lacquer);
        var ll = new GameObject("Light").AddComponent<Light>(); ll.transform.SetParent(lantern, false);
        ll.type = LightType.Point; ll.color = new Color(1f, 0.72f, 0.42f); ll.range = 6.5f; ll.intensity = 1.3f; ll.shadows = LightShadows.None;

        // Abandon : feuilles mortes entrées par la porte, toiles d'araignée, taches de poussière, grains de poussière dans l'air
        int leaves = Leaves(g, rng);
        Cobwebs(g, ix, iz);
        Dust(g, rng, ix, iz);
        Motes(g);
        return $"{crates} caisses, étagères, {leaves} feuilles, toiles, poussière";
    }

    const float ShelfYaw = -90f;

    static Material CopyMat(Material src)
    {
        if (src == null) return null;
        string p = $"{Art}/{src.name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(src), p); m = AssetDatabase.LoadAssetAtPath<Material>(p); }
        return m;
    }

    static Material CrateMaterial()
    {
        string p = Art + "/M_Crate.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, p); }
        const string T = "Assets/Hocker/Worn wooden crate/Box/Materials/Textures/box_low_DefaultMaterial_";
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(T + "BaseColor.png")); m.SetColor("_BaseColor", new Color(0.85f, 0.8f, 0.74f));
        m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(T + "Normal.png")); m.EnableKeyword("_NORMALMAP");
        m.SetFloat("_Smoothness", 0.12f); m.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Texture dessinée par code (alpha), mise en cache dans Art/Interior.</summary>
    static Texture2D DrawTex(string name, int n, Func<float, float, Color> f)
    {
        Directory.CreateDirectory(Art);
        string tp = $"{Art}/{name}.png";
        if (!File.Exists(tp))
        {
            var px = new Color[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) px[y * n + x] = f((x + 0.5f) / n, (y + 0.5f) / n);
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, true); tex.SetPixels(px); tex.Apply();
            File.WriteAllBytes(tp, tex.EncodeToPNG()); Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(tp);
            var ti = (TextureImporter)AssetImporter.GetAtPath(tp); ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.maxTextureSize = n; ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(tp);
    }

    static Material AlphaMat(string name, Texture2D tex, bool transparent, Color tint)
    {
        string mp = $"{Art}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(mp);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, mp); }
        m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", tint); m.SetFloat("_Smoothness", 0.1f);
        if (transparent)
        {
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent; m.SetFloat("_Cull", 0f);
        }
        else { m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.5f); m.EnableKeyword("_ALPHATEST_ON"); m.renderQueue = (int)RenderQueue.AlphaTest; m.SetFloat("_Cull", 0f); }
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject MeshObj(string name, Transform parent, List<Vector3> v, List<Vector2> uv, List<int> t, Material m)
    {
        var mesh = new Mesh { name = name }; mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
        mesh.RecalculateNormals(); mesh.RecalculateBounds(); AssetDatabase.AddObjectToAsset(mesh, bank);
        var go = new GameObject(name); go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off;
        go.isStatic = true;
        return go;
    }

    // Feuilles mortes : atlas 2 × 2 (quatre teintes d'automne), un seul maillage
    static int Leaves(Transform g, System.Random rng)
    {
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        var cols = new[] { new Color(0.62f, 0.32f, 0.12f), new Color(0.72f, 0.5f, 0.16f), new Color(0.45f, 0.22f, 0.1f), new Color(0.55f, 0.42f, 0.2f) };
        var tex = DrawTex("T_Leaves", 256, (u, v) =>
        {
            int cell = (u < 0.5f ? 0 : 1) + (v < 0.5f ? 0 : 2);
            float lu = (u % 0.5f) * 4f - 1f, lv = (v % 0.5f) * 4f - 1f;
            float w = 0.42f * Mathf.Sqrt(Mathf.Max(0f, 1f - lv * lv)) * (1f + 0.25f * Mathf.Sin(lv * 9f) * (cell % 2 == 0 ? 1f : 0f));
            if (Mathf.Abs(lu) > w || Mathf.Abs(lv) > 0.92f) return new Color(0, 0, 0, 0);
            float vein = Mathf.Abs(lu) < 0.03f || Mathf.Abs(Mathf.Abs(lu) - Mathf.Abs(lv - 0.2f) * 0.5f) < 0.025f ? 0.75f : 1f;
            var c = cols[cell] * vein * (0.85f + 0.15f * Mathf.PerlinNoise(u * 30f, v * 30f)); c.a = 1f;
            return c;
        });
        var m = AlphaMat("M_Leaves", tex, false, Color.white);
        var v3 = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        int n = 0;
        for (int i = 0; i < 90; i++)
        {
            // Plus denses près de la porte de lune et le long des murs
            Vector3 p;
            if (i < 40) p = new Vector3(R(-1.6f, 1.6f) * (1f - i / 60f), 0, C.z - D / 2f + 0.25f + Mathf.Pow((float)rng.NextDouble(), 2f) * 2.6f);
            else if (i < 70)
            {
                bool ew = rng.Next(2) == 0;
                p = ew ? new Vector3((rng.Next(2) == 0 ? -1 : 1) * R(3.6f, 4.25f), 0, C.z + R(-3.2f, 3.2f))
                       : new Vector3(R(-4.2f, 4.2f), 0, C.z + (rng.Next(2) == 0 ? -1 : 1) * R(2.8f, 3.3f));
            }
            else p = new Vector3(R(-4f, 4f), 0, C.z + R(-3.2f, 3.2f));
            if (new Vector2(p.x, p.z - C.z).magnitude < 0.75f) continue;   // pas sous la fontaine
            float s = R(0.07f, 0.13f), a = R(0, Mathf.PI * 2f);
            var right = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * s * 0.5f; var fwd = new Vector3(-right.z, 0, right.x);
            var c = new Vector3(p.x, Floor + 0.012f + i * 0.00004f, p.z);
            float tilt = R(-0.01f, 0.02f);
            v3.Add(c - right - fwd); v3.Add(c - right + fwd + Vector3.up * tilt); v3.Add(c + right + fwd); v3.Add(c + right - fwd + Vector3.up * tilt);
            int cell = rng.Next(4); float u0 = (cell % 2) * 0.5f, v0 = (cell / 2) * 0.5f;
            uv.Add(new Vector2(u0, v0)); uv.Add(new Vector2(u0, v0 + 0.5f)); uv.Add(new Vector2(u0 + 0.5f, v0 + 0.5f)); uv.Add(new Vector2(u0 + 0.5f, v0));
            int b = n * 4; t.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 }); n++;
        }
        MeshObj("DeadLeaves", g, v3, uv, t, m);
        return n;
    }

    // Toiles d'araignée dans les coins hauts et sous les entraits
    static void Cobwebs(Transform g, float ix, float iz)
    {
        var tex = DrawTex("T_Cobweb", 256, (u, v) =>
        {
            // Coin en (0,0) : rayons et arcs festonnés
            float r = Mathf.Sqrt(u * u + v * v), a = Mathf.Atan2(v, u) / (Mathf.PI / 2f);
            if (r > 0.98f) return new Color(1, 1, 1, 0);
            float spoke = Mathf.Abs(Mathf.Repeat(a * 7f, 1f) - 0.5f) < 0.035f / Mathf.Max(0.15f, r) ? 1f : 0f;
            float sag = r + 0.035f * Mathf.Sin(Mathf.Repeat(a * 7f, 1f) * Mathf.PI);
            float ring = Mathf.Abs(Mathf.Repeat(sag * 9f, 1f) - 0.5f) < 0.06f ? 1f : 0f;
            float alpha = Mathf.Max(spoke, ring * 0.8f) * (1f - r) * 0.85f * (0.6f + 0.4f * Mathf.PerlinNoise(u * 12f, v * 12f));
            return new Color(0.92f, 0.92f, 0.9f, alpha);
        });
        var m = AlphaMat("M_Cobweb", tex, true, Color.white);
        var v3 = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        void Web(Vector3 corner, Vector3 a, Vector3 b, float size)
        {
            int k = v3.Count;
            v3.Add(corner); v3.Add(corner + a * size); v3.Add(corner + (a + b) * size * 0.72f); v3.Add(corner + b * size);
            uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(0.72f, 0.72f)); uv.Add(new Vector2(0, 1));
            t.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
        }
        float top = Floor + WallH - 0.08f;
        foreach (var sx in new[] { -1f, 1f }) foreach (var sz in new[] { -1f, 1f })
        {
            var corner = new Vector3(sx * ix, top, C.z + sz * iz);
            // En biais entre les deux murs, sous le plafond
            Web(corner, (new Vector3(-sx, 0, 0) * 0.75f + Vector3.down * 0.25f).normalized, (new Vector3(0, 0, -sz) * 0.75f + Vector3.down * 0.25f).normalized, sx * sz > 0 ? 0.95f : 0.7f);
            Web(corner + Vector3.down * 0.02f, Vector3.down, new Vector3(-sx, 0, 0), 0.55f);
        }
        // Sous les entraits, contre les murs est et ouest
        foreach (var z in new[] { C.z - 1.6f, C.z + 1.6f })
            foreach (var sx in new[] { -1f, 1f })
                Web(new Vector3(sx * ix, Floor + WallH - 0.66f, z + 0.1f), Vector3.down, new Vector3(0, 0, 1f), 0.45f);
        MeshObj("Cobwebs", g, v3, uv, t, m);
    }

    // Taches de poussière sur les tatamis
    static void Dust(Transform g, System.Random rng, float ix, float iz)
    {
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        var tex = DrawTex("T_DustPatch", 128, (u, v) =>
        {
            float du = u - 0.5f, dv = v - 0.5f, r = Mathf.Sqrt(du * du + dv * dv) * 2f;
            float n = Mathf.PerlinNoise(u * 6f, v * 6f) * 0.6f + Mathf.PerlinNoise(u * 17f + 3f, v * 17f) * 0.4f;
            float a = Mathf.Clamp01((1f - r) * 1.6f - 0.25f + (n - 0.5f) * 0.8f);
            return new Color(0.42f, 0.38f, 0.32f, a * 0.55f);
        });
        var m = AlphaMat("M_DustPatch", tex, true, Color.white);
        var v3 = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        for (int i = 0; i < 16; i++)
        {
            var c = new Vector3(R(-ix + 0.4f, ix - 0.4f), Floor + 0.016f + i * 0.0003f, C.z + R(-iz + 0.4f, iz - 0.4f));
            if (i < 8) c = new Vector3((i % 2 == 0 ? -1 : 1) * R(ix - 0.9f, ix - 0.3f), c.y, C.z + R(-iz + 0.3f, iz - 0.3f));   // le long des murs
            float s = R(0.6f, 1.4f), a = R(0, 6.28f);
            var r = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * s * 0.5f; var f = new Vector3(-r.z, 0, r.x) * R(0.6f, 1f);
            int k = v3.Count;
            v3.Add(c - r - f); v3.Add(c - r + f); v3.Add(c + r + f); v3.Add(c + r - f);
            uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(0, 1)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(1, 0));
            t.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
        }
        MeshObj("DustPatches", g, v3, uv, t, m);
    }

    // Grains de poussière qui flottent dans la lumière
    static void Motes(Transform g)
    {
        var go = new GameObject("DustMotes"); go.transform.SetParent(g, false); go.transform.position = new Vector3(C.x, Floor + 1.8f, C.z);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main; main.loop = true; main.prewarm = true; main.startLifetime = 12f; main.startSpeed = 0.02f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.018f); main.maxParticles = 70; main.startColor = new Color(1f, 0.92f, 0.75f, 0.5f);
        var em = ps.emission; em.rateOverTime = 5f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(W - 1f, 2.8f, D - 1f);
        var no = ps.noise; no.enabled = true; no.strength = 0.05f; no.frequency = 0.2f; no.quality = ParticleSystemNoiseQuality.Low;
        var col = ps.colorOverLifetime; col.enabled = true;
        var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            new[] { new GradientAlphaKey(0f, 0), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1) }); col.color = gr;
        var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = M("M_SoftDot"); r.shadowCastingMode = ShadowCastingMode.Off;
    }

    static void SetColor(Object target, string field, Color c)
    {
        var so = new SerializedObject(target); so.FindProperty(field).colorValue = c; so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetVector(Object target, string field, Vector3 v)
    {
        var so = new SerializedObject(target); so.FindProperty(field).vector3Value = v; so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------------------------------------------------------------- barque lumineuse et cinématique
    static void Boat()
    {
        var sys = new GameObject("BoatSystem");
        sys.transform.SetParent(GameObject.Find("Gameplay").transform, false);
        var arrival = GameObject.Find("Markers/Boat_Arrival").transform;
        sys.transform.position = arrival.position;
        var boat = new GameObject("Boat").transform; boat.SetParent(sys.transform, false);
        // Voilier du pack « Stylized Sailing Boat Set » (CrowAssets) ; la proue du modèle est vers −z : on le tourne
        // pour qu'elle soit vers +z (sens de marche de la barque). Matériaux : copies URP/Lit (ImportSailboat).
        const float SBScale = 1.2f;
        var sbPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SailboatPrefab);
        if (sbPrefab != null)
        {
            var remap = SailboatMaterials();
            var model = (GameObject)PrefabUtility.InstantiatePrefab(sbPrefab, boat);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = "Sailboat";
            model.transform.localPosition = new Vector3(0f, -0.3f, 0f);
            model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            model.transform.localScale = Vector3.one * SBScale;
            foreach (var c in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) if (mats[i] != null && remap.TryGetValue(mats[i].name, out var m)) mats[i] = m;
                r.sharedMaterials = mats;
                r.shadowCastingMode = ShadowCastingMode.On;
            }
        }
        else
        {
            var hullM = Emissive("M_BoatWood", new Color(0.42f, 0.28f, 0.18f), new Color(0.06f, 0.04f, 0.015f), 0.3f);
            var hull = new GameObject("Hull"); hull.transform.SetParent(boat, false);
            hull.AddComponent<MeshFilter>().sharedMesh = HullMesh(); hull.AddComponent<MeshRenderer>().sharedMaterial = hullM;
        }
        var lanternM = Emissive("M_BoatLantern", new Color(1f, 0.9f, 0.75f), new Color(1.1f, 0.75f, 0.32f), 0.1f);   // lueur douce : ne pas éblouir au bout de la passerelle
        var lan = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(lan.GetComponent<Collider>());
        lan.name = "Lantern"; lan.transform.SetParent(boat, false); lan.transform.localPosition = new Vector3(0, 1.4f, 1.95f); lan.transform.localScale = new Vector3(0.18f, 0.24f, 0.18f);
        if (sbPrefab != null) { lan.transform.localPosition = new Vector3(0.12f, 0.95f, 2.45f); lan.transform.localScale = new Vector3(0.13f, 0.17f, 0.13f); }
        lan.GetComponent<MeshRenderer>().sharedMaterial = lanternM;
        var light = new GameObject("LanternLight").AddComponent<Light>(); light.transform.SetParent(boat, false); light.transform.localPosition = lan.transform.localPosition;
        light.type = LightType.Point; light.color = new Color(1f, 0.78f, 0.45f); light.range = 7f; light.intensity = 1.6f; light.shadows = LightShadows.None;
        var col = boat.gameObject.AddComponent<BoxCollider>(); col.center = new Vector3(0, 0.3f, 0); col.size = new Vector3(1.8f, 0.9f, 4.9f);

        var cin = sys.AddComponent<EndingCinematic>();
        sys.AddComponent<AudioSource>();
        // Adieux de l'île : comètes des lanternes runiques et explosions de lumière au-dessus de la maison
        var fw = sys.AddComponent<RuneFireworks>();
        var houseB = new Bounds(); bool hb = false;
        foreach (var r in GameObject.Find("Island_Blockout/House").GetComponentsInChildren<Renderer>()) { if (!hb) { houseB = r.bounds; hb = true; } else houseB.Encapsulate(r.bounds); }
        float houseTop = houseB.max.y;
        var bp = new GameObject("Fireworks_BurstPoint").transform; bp.SetParent(sys.transform, false);
        bp.position = new Vector3(houseB.center.x, houseTop + 9f, houseB.center.z);
        Set(fw, "burstPoint", bp);
        Set(fw, "sparks", BurstSparks(sys.transform)); Set(fw, "halo", BurstHalo(sys.transform));
        var fl = new GameObject("Fireworks_Flash").AddComponent<Light>(); fl.transform.SetParent(sys.transform, false);
        fl.type = LightType.Point; fl.range = 28f; fl.intensity = 0f; fl.shadows = LightShadows.None; fl.enabled = false;
        Set(fw, "flash", fl);
        Set(fw, "petals", BurstPetals(sys.transform));
        // Départ du voilier : sillage couché sur l'eau, écume à la proue, voile qui se gonfle
        Set(cin, "wake", Wake(boat));
        Set(cin, "bowFoam", BowFoam(boat));
        var sail = boat.Find("Sailboat/Mast/Sail"); if (sail != null) Set(cin, "sail", sail);
        var bs = sys.AddComponent<BoatSummoner>();
        Set(bs, "boat", boat); Set(bs, "arrival", arrival); Set(bs, "lanternLight", light); Set(bs, "cinematic", cin);
    }

    /// <summary>Gerbe d'étincelles de l'explosion (émise par code, couleurs par élément) : sphère, gravité légère, traînées.</summary>
    static ParticleSystem BurstSparks(Transform parent)
    {
        var go = new GameObject("Fireworks_Sparks"); go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main; main.playOnAwake = false; main.loop = false; main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(5f, 10f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.34f);
        main.gravityModifier = 0.35f; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 1200;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        var em = ps.emission; em.enabled = false;
        var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.3f;
        var lv = ps.limitVelocityOverLifetime; lv.enabled = true; lv.dampen = 0.08f; lv.limit = 3f;
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.5f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0.2f));
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Gen + "/M_Sparks.mat");
        r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.06f; r.lengthScale = 1.2f;
        r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        return ps;
    }

    /// <summary>Pétales de cerisier lumineux (additifs) : jaillissent de la gerbe puis tombent lentement en tournoyant.</summary>
    static ParticleSystem BurstPetals(Transform parent)
    {
        var go = new GameObject("Fireworks_Petals"); go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main; main.playOnAwake = false; main.loop = false; main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 7.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.26f, 0.42f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.72f), new Color(1f, 0.85f, 0.92f));
        main.gravityModifier = 0.07f; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 400;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        var em = ps.emission; em.enabled = false;
        var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.5f;
        var lv = ps.limitVelocityOverLifetime; lv.enabled = true; lv.dampen = 0.12f; lv.limit = 0.7f;
        var no = ps.noise; no.enabled = true; no.strength = 0.6f; no.frequency = 0.35f; no.scrollSpeed = 0.2f;
        var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-2.5f, 2.5f);
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(0.85f, 0.7f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var r = go.GetComponent<ParticleSystemRenderer>();
        string path = Gen + "/M_PetalGlow.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(m, path); }
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Gen + "/T_Petal.png"));
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 2f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
        m.SetFloat("_ZWrite", 0f); m.SetFloat("_ColorMode", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        m.SetColor("_BaseColor", new Color(2.2f, 2.2f, 2.2f, 1f)); m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        EditorUtility.SetDirty(m);
        r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        return ps;
    }

    /// <summary>Matériau d'écume (particules, mélange alpha) ; texture : point doux ou sillage généré.</summary>
    static Material FoamMaterial(string name, string tex)
    {
        string path = Gen + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(m, path); }
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tex));
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f); m.SetFloat("_ColorMode", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        m.SetColor("_BaseColor", new Color(0.95f, 0.97f, 1f, 1f)); m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Sillage : traînée couchée sur l'eau (axe z du support vers le haut), deux lignes d'écume qui s'écartent.</summary>
    static TrailRenderer Wake(Transform boat)
    {
        string tPath = Gen + "/T_Wake.png";
        {
            const int W = 128, H = 64;
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float v = y / (float)(H - 1), c = Mathf.Abs(v - 0.5f) * 2f;          // 0 au centre, 1 aux bords
                    float lines = Mathf.Exp(-Mathf.Pow((c - 0.72f) / 0.16f, 2f));        // deux lignes d'écume
                    float mid = 0.35f * Mathf.Exp(-Mathf.Pow(c / 0.35f, 2f));             // eau brassée au centre
                    float n = Mathf.PerlinNoise(x * 0.12f, y * 0.3f) * 0.7f + Mathf.PerlinNoise(x * 0.5f + 7f, y * 0.9f) * 0.3f;
                    float a = Mathf.Clamp01((lines + mid) * (0.45f + 0.8f * n)) * Mathf.Clamp01((1f - c) * 6f);
                    px[y * W + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, true); tex.SetPixels32(px); tex.Apply();
            File.WriteAllBytes(tPath, tex.EncodeToPNG()); Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(tPath);
            var ti = (TextureImporter)AssetImporter.GetAtPath(tPath); ti.alphaIsTransparency = true; ti.wrapModeU = TextureWrapMode.Repeat; ti.wrapModeV = TextureWrapMode.Clamp; ti.SaveAndReimport();
        }
        var go = new GameObject("Wake"); go.transform.SetParent(boat, false);
        go.transform.localPosition = new Vector3(0f, 0.04f, -2.1f);
        go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);   // axe z vers le haut : la traînée est à plat sur l'eau
        var tr = go.AddComponent<TrailRenderer>();
        tr.sharedMaterial = FoamMaterial("M_Wake", tPath);
        tr.alignment = LineAlignment.TransformZ; tr.textureMode = LineTextureMode.Tile; tr.textureScale = new Vector2(0.25f, 1f);
        tr.time = 6f; tr.minVertexDistance = 0.35f; tr.widthMultiplier = 1.5f;
        tr.widthCurve = new AnimationCurve(new Keyframe(0f, 0.7f), new Keyframe(0.4f, 1.6f), new Keyframe(1f, 2.6f));
        var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0.5f, 0.4f), new GradientAlphaKey(0f, 1f) });
        tr.colorGradient = g;
        tr.shadowCastingMode = ShadowCastingMode.Off; tr.receiveShadows = false; tr.emitting = false;
        return tr;
    }

    /// <summary>Écume à la proue : taches blanches couchées sur l'eau, semées au mètre parcouru, qui s'étalent et s'effacent.</summary>
    static ParticleSystem BowFoam(Transform boat)
    {
        var go = new GameObject("BowFoam"); go.transform.SetParent(boat, false);
        go.transform.localPosition = new Vector3(0f, 0.03f, 2.3f);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main; main.playOnAwake = false; main.loop = true; main.duration = 2f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.4f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.7f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.6f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        main.startColor = new Color(1f, 1f, 1f, 0.75f);
        main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 300;
        var em = ps.emission; em.rateOverTime = 0f; em.rateOverDistance = 7f;
        var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.3f;
        sh.rotation = new Vector3(90f, 0f, 0f);      // cercle à plat : l'écume s'étale sur l'eau
        var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 2.2f));
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.5f, 0.5f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
        r.sharedMaterial = FoamMaterial("M_Foam", Gen + "/T_SoftDot.png");
        r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        return ps;
    }

    /// <summary>Halo de l'explosion : une grande lueur douce qui gonfle et s'efface.</summary>
    static ParticleSystem BurstHalo(Transform parent)
    {
        var go = new GameObject("Fireworks_Halo"); go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main; main.playOnAwake = false; main.loop = false; main.duration = 1f;
        main.startLifetime = 0.8f; main.startSpeed = 0f; main.startSize = 7f;
        main.startColor = new Color(1f, 0.95f, 0.85f, 0.9f);
        main.simulationSpace = ParticleSystemSimulationSpace.World; main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        var em = ps.emission; em.enabled = false;
        var sh = ps.shape; sh.enabled = false;
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.8f, 0.6f), 1f) },
            new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 0.4f, 1, 1.3f));
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Gen + "/M_CometFlame.mat");
        r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        return ps;
    }

    const string SailboatPrefab = "Assets/CrowAssets/Assets/Stylized Sailing Boat Set/URP/Prefabs/SailBoat.prefab";
    const string SailboatMatDir = "Assets/_Project/Art/Generated/Sailboat";
    /// <summary>Copies URP/Lit des matériaux du voilier, par nom de matériau d'origine.</summary>
    static Dictionary<string, Material> SailboatMaterials()
    {
        if (!AssetDatabase.IsValidFolder(SailboatMatDir)) AssetDatabase.CreateFolder("Assets/_Project/Art/Generated", "Sailboat");
        var map = new Dictionary<string, Material>();
        var go = AssetDatabase.LoadAssetAtPath<GameObject>(SailboatPrefab);
        if (go == null) return map;
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        foreach (var src in go.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m != null).Distinct().ToList())
        {
            string path = $"{SailboatMatDir}/M_SB_{src.name.Replace(' ', '_')}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(lit); AssetDatabase.CreateAsset(m, path); }
            m.shader = lit;
            var tex = src.HasProperty("_MainTex") ? src.GetTexture("_MainTex") : null;
            m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", Color.white);
            var n = src.HasProperty("_BumpMap") ? src.GetTexture("_BumpMap") : null;
            m.SetTexture("_BumpMap", n); if (n != null) m.EnableKeyword("_NORMALMAP"); else m.DisableKeyword("_NORMALMAP");
            m.SetFloat("_Smoothness", src.name == "Sail" ? 0.05f : 0.22f); m.SetFloat("_Metallic", 0f);
            if (src.name == "Sail") { m.SetFloat("_Cull", 0f); m.doubleSidedGI = true; }   // voile vue des deux côtés
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            map[src.name] = m;
        }
        return map;
    }

    static Mesh HullMesh()
    {
        const int N = 20;
        var v = new List<Vector3>(); var tri = new List<int>();
        for (int i = 0; i <= N; i++)
        {
            float t = i / (float)N, z = Mathf.Lerp(-2.1f, 2.1f, t), e = (2f * t - 1f);
            float w = 0.78f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * t)), 0.55f) + 0.02f;
            float top = 0.32f + 0.28f * e * e, bottom = -0.22f + 0.24f * e * e;
            var sec = new[] { new Vector2(-w, top), new Vector2(-w * 0.9f, (top + bottom) * 0.5f), new Vector2(-w * 0.5f, bottom + 0.03f), new Vector2(0, bottom),
                              new Vector2(w * 0.5f, bottom + 0.03f), new Vector2(w * 0.9f, (top + bottom) * 0.5f), new Vector2(w, top) };
            foreach (var p in sec) v.Add(new Vector3(p.x, p.y, z));
        }
        // Double face (intérieur visible) avec des sommets DISTINCTS pour chaque face : partager les sommets
        // annulait les normales (vecteur nul → NaN dans l'éclairage → énorme boule blanche du bloom)
        int outer = v.Count;
        v.AddRange(v.ToArray());
        for (int i = 0; i < N; i++)
            for (int k = 0; k < 6; k++)
            {
                int a = i * 7 + k, b = a + 1, c = a + 7, d = c + 1;
                tri.AddRange(new[] { a, c, b, b, c, d });
                tri.AddRange(new[] { outer + a, outer + b, outer + c, outer + b, outer + d, outer + c });
            }
        var m = new Mesh { name = "BoatHull" };
        m.SetVertices(v); m.SetTriangles(tri, 0); m.RecalculateNormals(); m.RecalculateBounds();
        // Garde-fou : aucune normale nulle (pointes de la proue et de la poupe)
        var nr = m.normals;
        for (int i = 0; i < nr.Length; i++) if (!(nr[i].sqrMagnitude > 0.5f)) nr[i] = Vector3.up;
        m.normals = nr;
        AssetDatabase.AddObjectToAsset(m, bank);
        return m;
    }

    // ---------------------------------------------------------------- scène de fin
    static string EndingScene()
    {
        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ending.unity", OpenSceneMode.Single);
        foreach (var n in new[] { "EndScreen", "EndWater" }) { var o = GameObject.Find(n); if (o) Object.DestroyImmediate(o); }
        var sky = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/M_Sky_TableMountain.mat");
        RenderSettings.skybox = sky; RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 100f; RenderSettings.fogEndDistance = 2000f; RenderSettings.fogColor = new Color(0.78f, 0.82f, 0.88f);
        var cam = Camera.main; cam.transform.position = new Vector3(0, 6f, 0); cam.transform.rotation = Quaternion.Euler(-4f, 30f, 0);
        var water = GameObject.CreatePrimitive(PrimitiveType.Plane); Object.DestroyImmediate(water.GetComponent<Collider>());
        water.name = "EndWater"; water.transform.localScale = new Vector3(400, 1, 400);
        water.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Gen + "/M_Water.mat");
        new GameObject("EndScreen").AddComponent<EndScreen>();
        EditorSceneManager.SaveScene(scene);
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/Island.unity", OpenSceneMode.Single);
        return "scène Ending";
    }

    // ---------------------------------------------------------------- outils
    static Material TatamiMaterial()
    {
        var m = new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/PolyHaven/M_tatami_mat.mat"));
        string p = Gen + "/M_Tatami.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (existing == null) { AssetDatabase.CreateAsset(m, p); existing = m; } else existing.CopyPropertiesFromMaterial(m);
        existing.SetColor("_BaseColor", new Color(0.95f, 0.92f, 0.78f));
        EditorUtility.SetDirty(existing);
        return existing;
    }

    static Material M(string name) => AssetDatabase.LoadAssetAtPath<Material>(Gen + "/" + name + ".mat");

    static Material Flat(string name, Color c, float smooth)
    {
        string path = Gen + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); EditorUtility.SetDirty(m); return m;
    }

    static Material Emissive(string name, Color c, Color e, float smooth, float metallic = 0f)
    {
        var m = Flat(name, c, smooth);
        m.SetFloat("_Metallic", metallic);
        // Émission : RealtimeEmissive (sans effet ici, pas de GI temps réel) et jamais une couleur noire.
        // Avec None ou une émission noire, la revalidation URP des matériaux retire _EMISSION : la variante
        // disparaît du build WebGL et rien ne brille (lanternes, fūrin, lueurs pilotées par script).
        m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", e); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(m); return m;
    }

    static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material m, float tile)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.position = pos;
        go.AddComponent<MeshFilter>().sharedMesh = BoxMesh(size, tile);
        go.AddComponent<MeshRenderer>().sharedMaterial = m;
        go.isStatic = true;
        return go;
    }

    static GameObject LocalBox(string name, Transform parent, Vector3 localPos, Vector3 size, Material m)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = localPos;
        go.AddComponent<MeshFilter>().sharedMesh = BoxMesh(size, 1f);
        go.AddComponent<MeshRenderer>().sharedMaterial = m;
        return go;
    }

    static Mesh BoxMesh(Vector3 s, float tile)
    {
        string key = $"{s.x:F3}_{s.y:F3}_{s.z:F3}_{tile:F2}";
        if (boxes.TryGetValue(key, out var cached)) return cached;
        var m = Object.Instantiate(Resources.GetBuiltinResource<Mesh>("Cube.fbx")); m.name = "Box_" + key;
        var v = m.vertices; var n = m.normals; var uv = new Vector2[v.Length];
        for (int i = 0; i < v.Length; i++)
        {
            v[i] = Vector3.Scale(v[i], s); var p = v[i] / tile;
            var a = new Vector3(Mathf.Abs(n[i].x), Mathf.Abs(n[i].y), Mathf.Abs(n[i].z));
            uv[i] = a.y > 0.5f ? new Vector2(p.x, p.z) : a.x > 0.5f ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y);
        }
        m.vertices = v; m.uv = uv; m.RecalculateBounds(); m.RecalculateTangents();
        AssetDatabase.AddObjectToAsset(m, bank);
        boxes[key] = m;
        return m;
    }

    static void Set(Object target, string field, object value)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(field) ?? throw new Exception($"Champ introuvable : {target.GetType().Name}.{field}");
        switch (value)
        {
            case Object o: p.objectReferenceValue = o; break;
            case int i: p.intValue = i; break;
            case float f: p.floatValue = f; break;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetArray<T>(Object target, string field, T[] values) where T : Object
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(field); p.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
