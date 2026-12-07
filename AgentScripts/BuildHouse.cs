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
    const float W = 9f, D = 7f, Floor = 4.25f, WallH = 2.7f;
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
        Altar(root, screen);
        Boat();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        string ending = EndingScene();
        AssetDatabase.SaveAssets();
        return "maison ouverte, intérieur, paravent, tokonoma, autel, barque | " + ending;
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
        float doorHalf = 1.3f, seg = hw - doorHalf;
        Col(g, new Vector3(-(doorHalf + seg / 2f), y, C.z - hd), new Vector3(seg + 0.1f, WallH, 0.2f));
        Col(g, new Vector3(doorHalf + seg / 2f, y, C.z - hd), new Vector3(seg + 0.1f, WallH, 0.2f));
        Col(g, new Vector3(0, Floor + 2.2f + (WallH - 2.2f) / 2f, C.z - hd), new Vector3(2.6f, WallH - 2.2f, 0.2f));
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
        foreach (var p in new[] { new Vector3(-ix + 0.45f, 0, C.z - iz + 0.45f), new Vector3(ix - 0.45f, 0, C.z + iz - 0.5f) })
        {
            var a = new GameObject("Andon").transform; a.SetParent(g, false); a.position = new Vector3(p.x, Floor, p.z);
            LocalBox("Paper", a, new Vector3(0, 0.45f, 0), new Vector3(0.32f, 0.55f, 0.32f), paperLit);
            foreach (var cx in new[] { -0.17f, 0.17f }) foreach (var cz in new[] { -0.17f, 0.17f })
                LocalBox("Leg", a, new Vector3(cx, 0.36f, cz), new Vector3(0.03f, 0.72f, 0.03f), wood);
            var l = new GameObject("Light").AddComponent<Light>(); l.transform.SetParent(a, false); l.transform.localPosition = new Vector3(0, 0.5f, 0);
            l.type = LightType.Point; l.color = new Color(1f, 0.75f, 0.45f); l.range = 7f; l.intensity = 1.5f; l.shadows = LightShadows.None;
        }
        // Coussins (zabuton) devant l'autel
        Box("Zabuton", g, new Vector3(1.2f, Floor + 0.04f, C.z + 1.6f), new Vector3(0.6f, 0.08f, 0.65f), Flat("M_Zabuton", new Color(0.55f, 0.12f, 0.1f), 0.2f), 1f);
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

    // ---------------------------------------------------------------- autel, kamidana, coffret à roues, clochette
    static void Altar(Transform root, InspectableObject screen)
    {
        var g = new GameObject("Altar").transform; g.SetParent(root, false);
        float zWall = C.z + D / 2f - 0.11f, x = 1.4f, tableTop = Floor + 0.45f;
        Box("Table", g, new Vector3(x, tableTop - 0.03f, zWall - 0.5f), new Vector3(1.7f, 0.06f, 0.72f), lacquer, 1f);
        foreach (var cx in new[] { -0.78f, 0.78f }) foreach (var cz in new[] { -0.3f, 0.3f })
            Box("Leg", g, new Vector3(x + cx, Floor + 0.21f, zWall - 0.5f + cz), new Vector3(0.06f, 0.42f, 0.06f), lacquer, 1f);
        // Kamidana : étagère sacrée et petit sanctuaire au-dessus de l'autel
        Box("Kamidana", g, new Vector3(x, Floor + 2.05f, zWall - 0.18f), new Vector3(1.4f, 0.05f, 0.36f), woodLight, 1.6f);
        Box("Miya", g, new Vector3(x, Floor + 2.25f, zWall - 0.2f), new Vector3(0.5f, 0.35f, 0.25f), woodLight, 1.6f);
        Box("Miya_Roof", g, new Vector3(x, Floor + 2.46f, zWall - 0.2f), new Vector3(0.62f, 0.06f, 0.34f), M("M_Roof"), 1f);
        Box("Shimenawa", g, new Vector3(x, Floor + 1.98f, zWall - 0.38f), new Vector3(1.4f, 0.05f, 0.05f), Flat("M_Rope", new Color(0.8f, 0.72f, 0.5f), 0.1f), 1f);

        // Coffret (devant : −z, face au joueur)
        var box = new GameObject("Coffret").transform; box.SetParent(g, false);
        box.position = new Vector3(x, tableTop, zWall - 0.5f);
        LocalBox("Body", box, new Vector3(0, 0.15f, 0), new Vector3(0.9f, 0.3f, 0.46f), lacquer);
        LocalBox("Trim", box, new Vector3(0, 0.005f, 0), new Vector3(0.92f, 0.01f, 0.48f), gold);
        var lid = new GameObject("Lid").transform; lid.SetParent(box, false); lid.localPosition = new Vector3(0, 0.3f, 0.23f);
        LocalBox("LidBoard", lid, new Vector3(0, 0.03f, -0.235f), new Vector3(0.94f, 0.06f, 0.48f), lacquer);
        LocalBox("LidTrim", lid, new Vector3(0, 0.065f, -0.235f), new Vector3(0.6f, 0.01f, 0.25f), gold);
        var bc = box.gameObject.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.15f, 0.02f); bc.size = new Vector3(0.9f, 0.3f, 0.42f);

        var puzzle = box.gameObject.AddComponent<FinalAltarPuzzle>();
        var wheels = new AltarWheel[4];
        var slotM = Flat("M_Slot", new Color(0.04f, 0.035f, 0.03f), 0.3f);
        for (int i = 0; i < 4; i++)
        {
            var w = new GameObject("Wheel_" + i).transform; w.SetParent(box, false);
            w.localPosition = new Vector3(-0.3f + i * 0.2f, 0.13f, -0.25f);
            var drum = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.DestroyImmediate(drum.GetComponent<Collider>());
            drum.name = "Drum"; drum.transform.SetParent(w, false); drum.transform.localRotation = Quaternion.Euler(0, 0, 90);
            drum.transform.localScale = new Vector3(0.12f, 0.06f, 0.12f);
            drum.GetComponent<MeshRenderer>().sharedMaterial = gold;
            var digit = new GameObject("Digit", typeof(RectTransform)).AddComponent<TextMeshPro>();
            digit.transform.SetParent(w, false); digit.transform.localPosition = new Vector3(0, 0, -0.065f);
            digit.rectTransform.sizeDelta = new Vector2(0.1f, 0.1f); digit.alignment = TextAlignmentOptions.Center;
            digit.enableAutoSizing = true; digit.fontSizeMin = 0.1f; digit.fontSizeMax = 2f; digit.color = new Color(0.08f, 0.05f, 0.02f); digit.text = "0";
            // Emplacement vide au-dessus de chaque roue
            var slot = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(slot.GetComponent<Collider>());
            slot.name = "Slot"; slot.transform.SetParent(box, false);
            slot.transform.localPosition = new Vector3(-0.3f + i * 0.2f, 0.25f, -0.231f); slot.transform.localScale = new Vector3(0.09f, 0.07f, 0.004f);
            slot.GetComponent<MeshRenderer>().sharedMaterial = slotM;
            var col = w.gameObject.AddComponent<BoxCollider>(); col.size = new Vector3(0.16f, 0.16f, 0.16f);
            var aw = w.gameObject.AddComponent<AltarWheel>();
            Set(aw, "index", i); Set(aw, "drum", drum.transform); Set(aw, "digitText", digit); Set(aw, "puzzle", puzzle);
            wheels[i] = aw;
        }
        // Clochette (suzu) cachée dans le coffret
        var bell = new GameObject("Suzu").transform; bell.SetParent(box, false); bell.localPosition = new Vector3(0, 0.16f, 0.02f);
        foreach (var (bx, by) in new[] { (-0.04f, 0f), (0.04f, 0f), (0f, 0.06f) })
        {
            var s = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(s.GetComponent<Collider>());
            s.transform.SetParent(bell, false); s.transform.localPosition = new Vector3(bx, by, 0); s.transform.localScale = Vector3.one * 0.07f;
            s.GetComponent<MeshRenderer>().sharedMaterial = gold;
        }
        LocalBox("Cord", bell, new Vector3(0, -0.07f, 0), new Vector3(0.012f, 0.12f, 0.012f), Flat("M_RedCord", new Color(0.7f, 0.1f, 0.08f), 0.3f));
        var bellCol = bell.gameObject.AddComponent<SphereCollider>(); bellCol.radius = 0.1f; bellCol.center = new Vector3(0, 0.03f, 0);
        bell.gameObject.AddComponent<AudioSource>();
        var suzu = bell.gameObject.AddComponent<SuzuBell>(); Set(suzu, "altar", puzzle);
        var bl = new GameObject("BellLight").AddComponent<Light>(); bl.transform.SetParent(box, false); bl.transform.localPosition = new Vector3(0, 0.5f, -0.1f);
        bl.type = LightType.Point; bl.color = new Color(1f, 0.85f, 0.5f); bl.range = 3f; bl.intensity = 0f; bl.shadows = LightShadows.None;
        var click = box.gameObject.AddComponent<AudioSource>(); click.playOnAwake = false; click.spatialBlend = 1f; click.volume = 0.5f;

        SetArray(puzzle, "wheels", wheels);
        Set(puzzle, "lid", lid); Set(puzzle, "bell", bell); Set(puzzle, "bellLight", bl); Set(puzzle, "clickSource", click); Set(puzzle, "screenInspect", screen);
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
