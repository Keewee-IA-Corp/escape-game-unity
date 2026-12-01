// Outillage hors jeu (phase 1) : arborescence, réglages éditeur/Player, scènes vides + scène « hello world ».
// Lancer : unity command script run --file AgentScripts/Setup.cs --entry Setup.All
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class Setup
{
    const string Root = "Assets/_Project";
    static readonly string[] Folders =
    {
        "Art/Materials", "Art/Shaders", "Art/Textures", "Art/Models", "Art/VFX",
        "Audio/Music", "Audio/SFX", "Audio/Ambience",
        "Data",
        "Prefabs/Environment", "Prefabs/Interactables", "Prefabs/Runes", "Prefabs/UI",
        "Scenes",
        "Scripts/Core", "Scripts/Player", "Scripts/Interaction", "Scripts/Puzzles", "Scripts/World",
        "Scripts/Narrative", "Scripts/UI", "Scripts/Audio",
        "Editor",
    };

    public static string All()
    {
        var log = new List<string>();

        // 1. Réglages de versionnage
        EditorSettings.serializationMode = SerializationMode.ForceText;
        VersionControlSettings.mode = "Visible Meta Files";
        log.Add("ForceText + Visible Meta Files");

        // 2. Arborescence (un .keep pour que Git conserve les dossiers vides)
        foreach (var f in Folders)
        {
            string p = Path.Combine(Root, f).Replace('\\', '/');
            Directory.CreateDirectory(p);
            string keep = Path.Combine(p, ".keep");
            if (Directory.GetFileSystemEntries(p).Length == 0) File.WriteAllText(keep, "");
        }
        AssetDatabase.Refresh();
        log.Add("Arborescence créée");

        // 3. Nettoyage du contenu d'exemple du modèle URP
        foreach (var p in new[] { "Assets/TutorialInfo", "Assets/Readme.asset" })
            if (AssetDatabase.DeleteAsset(p)) log.Add("Supprimé " + p);

        // 4. Réglages Player WebGL (template, Gzip + fallback…)
        KiriNoShima.EditorTools.BuildScript.ApplyWebGLSettings();
        log.Add("Réglages WebGL : template=" + PlayerSettings.WebGL.template + ", compression=" + PlayerSettings.WebGL.compressionFormat);

        // 5. Scènes
        string menu = CreateHelloScene(Root + "/Scenes/MainMenu.unity", "Kiri no Shima", "L'Île du Brouillard — build de validation (phase 1)");
        string island = CreateEmptyScene(Root + "/Scenes/Island.unity");
        string ending = CreateEmptyScene(Root + "/Scenes/Ending.unity");
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(menu, true),
            new EditorBuildSettingsScene(island, true),
            new EditorBuildSettingsScene(ending, true),
        };
        if (AssetDatabase.DeleteAsset("Assets/Scenes/SampleScene.unity")) log.Add("SampleScene supprimée");
        if (AssetDatabase.IsValidFolder("Assets/Scenes") && AssetDatabase.FindAssets("", new[] { "Assets/Scenes" }).Length == 0)
            AssetDatabase.DeleteAsset("Assets/Scenes");
        log.Add("Scènes : MainMenu, Island, Ending");

        EditorSceneManager.OpenScene(menu);
        AssetDatabase.SaveAssets();
        return string.Join("\n", log);
    }

    // Scène de base : caméra, soleil doré rasant, ciel procédural.
    static void BaseScene(out Camera cam)
    {
        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        cam = camGo.AddComponent<Camera>();
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        cam.transform.position = new Vector3(-22f, 9f, -22f);
        cam.transform.LookAt(new Vector3(0f, 2f, 0f));
        cam.farClipPlane = 2000f;

        var sunGo = new GameObject("Sun");
        var sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.82f, 0.58f);
        sun.intensity = 1.6f;
        sun.shadows = LightShadows.Soft;
        sunGo.transform.rotation = Quaternion.Euler(18f, 70f, 0f);
        RenderSettings.sun = sun;

        var sky = new Material(Shader.Find("Skybox/Procedural"));
        sky.SetFloat("_SunSize", 0.04f);
        sky.SetFloat("_AtmosphereThickness", 0.9f);
        sky.SetColor("_SkyTint", new Color(0.5f, 0.5f, 0.5f));
        sky.SetColor("_GroundColor", new Color(0.25f, 0.27f, 0.3f));
        sky.SetFloat("_Exposure", 1.2f);
        AssetDatabase.CreateAsset(sky, Root + "/Art/Materials/M_Sky_Placeholder.mat");
        RenderSettings.skybox = sky;
        RenderSettings.ambientMode = AmbientMode.Skybox;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = 0.0035f;
        RenderSettings.fogColor = new Color(0.72f, 0.78f, 0.84f);
    }

    static string CreateEmptyScene(string path)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        BaseScene(out _);
        EditorSceneManager.SaveScene(scene, path);
        return path;
    }

    // Scène « hello world » : eau, îlot de brume, titre — sert à valider build + déploiement.
    static string CreateHelloScene(string path, string title, string subtitle)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        BaseScene(out var cam);

        var lit = Shader.Find("Universal Render Pipeline/Lit");
        Material Mat(string name, Color c, float smooth)
        {
            var m = new Material(lit) { color = c };
            m.SetFloat("_Smoothness", smooth);
            AssetDatabase.CreateAsset(m, Root + "/Art/Materials/" + name + ".mat");
            return m;
        }

        var water = GameObject.CreatePrimitive(PrimitiveType.Plane);
        water.name = "Water_Placeholder";
        water.transform.localScale = new Vector3(60f, 1f, 60f);
        water.GetComponent<Renderer>().sharedMaterial = Mat("M_Water_Placeholder", new Color(0.06f, 0.14f, 0.2f), 0.85f);

        var isle = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        isle.name = "Island_Placeholder";
        isle.transform.position = new Vector3(0f, -3f, 0f);
        isle.transform.localScale = new Vector3(30f, 10f, 20f);
        isle.GetComponent<Renderer>().sharedMaterial = Mat("M_Grass_Placeholder", new Color(0.3f, 0.45f, 0.18f), 0.1f);

        var house = GameObject.CreatePrimitive(PrimitiveType.Cube);
        house.name = "House_Placeholder";
        house.transform.position = new Vector3(0f, 3.5f, 2f);
        house.transform.localScale = new Vector3(6f, 3f, 5f);
        house.GetComponent<Renderer>().sharedMaterial = Mat("M_Wood_Placeholder", new Color(0.35f, 0.2f, 0.12f), 0.2f);

        var roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
        roof.name = "Roof_Placeholder";
        roof.transform.position = new Vector3(0f, 5.6f, 2f);
        roof.transform.localScale = new Vector3(7.5f, 1.2f, 6.5f);
        roof.GetComponent<Renderer>().sharedMaterial = Mat("M_Roof_Placeholder", new Color(0.2f, 0.21f, 0.23f), 0.3f);

        // Interface : titre en uGUI (police intégrée)
        var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Text MakeText(string name, string txt, int size, float y, Color col)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Shadow));
            go.transform.SetParent(canvasGo.transform, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.82f);
            rt.anchoredPosition = new Vector2(0, y);
            rt.sizeDelta = new Vector2(1600, 120);
            var t = go.GetComponent<Text>();
            t.font = font; t.text = txt; t.fontSize = size; t.color = col;
            t.alignment = TextAnchor.MiddleCenter;
            go.GetComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.6f);
            return t;
        }
        MakeText("Title", title, 96, 0, new Color(0.97f, 0.9f, 0.72f));
        MakeText("Subtitle", subtitle, 36, -90, new Color(0.9f, 0.9f, 0.9f));

        EditorSceneManager.SaveScene(scene, path);
        return path;
    }
}
