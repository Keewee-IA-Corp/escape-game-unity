// Plantes « Splash of Color - Unique Photogrammetry Plants » (Flash Haze Multimedia, Asset Store, licence standard).
//   unity command script run --file AgentScripts/ImportPlants.cs --entry ImportPlants.Preview   (planche d'aperçu des espèces)
//   unity command script run --file AgentScripts/ImportPlants.cs --entry ImportPlants.All       (matériaux URP + nettoyage)
// Les matériaux du pack (Standard, spéculaire) ne sont pas modifiés : copies URP dans Assets/_Project/Art/Plants.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ImportPlants
{
    public const string Root = "Assets/Splash of Color - Unique Photogrammetry Plants";
    public const string MedPrefabs = Root + "/Prefabs/Medium Resolution Prefabs";
    const string Out = "Assets/_Project/Art/Plants";

    /// <summary>Copie URP (Lit, flux spéculaire, alpha découpé, recto-verso) d'un atlas du pack.</summary>
    public static Material AtlasMaterial(int atlas)
    {
        string path = $"{Out}/M_Plant_Atlas{atlas}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        string t = $"{Root}/Med Res Materials/Texture Atlas {atlas}";
        m.SetFloat("_WorkflowMode", 0f); m.EnableKeyword("_SPECULAR_SETUP");
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(t + " Albedo.png")); m.SetColor("_BaseColor", new Color(1.35f, 1.35f, 1.35f));   // photogrammétrie sombre : éclaircie pour la lumière bleutée sous l'eau
        m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(t + " Normal.png")); m.EnableKeyword("_NORMALMAP");
        m.SetTexture("_SpecGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(t + " Specular.png")); m.EnableKeyword("_METALLICSPECGLOSSMAP");
        m.SetColor("_SpecColor", new Color(0.2f, 0.2f, 0.2f)); m.SetFloat("_Smoothness", 0.45f);
        m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.5f); m.EnableKeyword("_ALPHATEST_ON");
        m.SetFloat("_Cull", 0f); m.doubleSidedGI = true;
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Remplace les matériaux Standard du pack par les copies URP.</summary>
    public static void ApplyMaterials(GameObject go)
    {
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            r.sharedMaterials = r.sharedMaterials.Select(m => m == null ? null : m.name.Contains("Atlas 2") ? AtlasMaterial(2) : m.name.Contains("Atlas 1") ? AtlasMaterial(1) : m).ToArray();
    }

    /// <summary>Espèces gardées pour le monde sous-marin (les plus colorées, qui évoquent coraux et algues).</summary>
    public static readonly string[] Keep =
    {
        "Basin Bush", "Filter Fruit", "Fuzz Brush", "Limbo Chute", "Padder Pod", "Peacock Plant",
        "Rustle Wort", "Sickle Wort", "Spin Reef", "Spindlewit", "Tanza Cabbage",
    };

    public static string All()
    {
        var log = new List<string>();
        AtlasMaterial(1); AtlasMaterial(2);
        // 1) Dossiers inutiles au jeu : haute résolution, LOD, billboards, scène de démo, script de billboard
        foreach (var d in new[] { "Hi Res Mesh", "Hi Res Materials", "Billboar Mesh", "Billboard Material", "Demo Scene", "Script",
                                  "Prefabs/High Resolution Prefabs", "Prefabs/High Resolution With Level Of Detail", "Prefabs/Medium Resolution With Level Of Detail" })
            if (AssetDatabase.IsValidFolder(Root + "/" + d) && AssetDatabase.DeleteAsset(Root + "/" + d)) log.Add("supprimé " + d);
        // 2) Espèces non retenues
        foreach (var d in Directory.GetDirectories(MedPrefabs).Select(x => x.Replace(Path.DirectorySeparatorChar, '/')))
            if (!Keep.Contains(Path.GetFileName(d))) AssetDatabase.DeleteAsset(d);
        // 3) Maillages qui ne servent à aucun préfabriqué gardé
        var deps = new HashSet<string>(AssetDatabase.GetDependencies(AssetDatabase.FindAssets("t:Prefab", new[] { MedPrefabs }).Select(AssetDatabase.GUIDToAssetPath).ToArray(), true));
        int meshes = 0, gone = 0;
        foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { Root + "/Med Res Mesh" }))
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            if (deps.Contains(p)) { meshes++; continue; }
            AssetDatabase.DeleteAsset(p); gone++;
        }
        foreach (var d in Directory.GetDirectories(Root + "/Med Res Mesh").Select(x => x.Replace(Path.DirectorySeparatorChar, '/')))
            if (Directory.GetFiles(d, "*.fbx").Length == 0) AssetDatabase.DeleteAsset(d);
        log.Add($"maillages gardés {meshes}, supprimés {gone}");
        // 4) Réglages d'import WebGL : textures 1024 px, crunch ; maillages compressés, sans lecture/écriture
        foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { Root }))
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            if (!(AssetImporter.GetAtPath(p) is TextureImporter ti)) continue;
            int size = p.Contains("Albedo") ? 1024 : 512;
            if (ti.maxTextureSize != size || !ti.crunchedCompression) { ti.maxTextureSize = size; ti.crunchedCompression = true; ti.compressionQuality = 60; ti.SaveAndReimport(); }
        }
        foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { Root }))
        {
            var mi = (ModelImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(g));
            if (mi.meshCompression != ModelImporterMeshCompression.Medium || mi.isReadable) { mi.meshCompression = ModelImporterMeshCompression.Medium; mi.isReadable = false; mi.SaveAndReimport(); }
        }
        // Fish Alive : la scène de démo ne sert pas
        if (AssetDatabase.IsValidFolder("Assets/DenysAlmaral/FishAlive/Scenes_demo") && AssetDatabase.DeleteAsset("Assets/DenysAlmaral/FishAlive/Scenes_demo")) log.Add("supprimé FishAlive/Scenes_demo");
        AssetDatabase.SaveAssets();
        return string.Join(" ; ", log);
    }

    public static string Preview()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var species = Directory.GetDirectories(MedPrefabs).Select(d => d.Replace(Path.DirectorySeparatorChar, '/')).OrderBy(d => d).ToList();
        int cols = 7; float sp = 2.2f; var log = new List<string>();
        for (int i = 0; i < species.Count; i++)
        {
            var pf = Directory.GetFiles(species[i], "*.prefab").Select(f => f.Replace(Path.DirectorySeparatorChar, '/')).OrderBy(f => f).First();
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(pf));
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            ApplyMaterials(go);
            var b = new Bounds(go.transform.position, Vector3.zero); foreach (var r in go.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            float s = 1.6f / Mathf.Max(b.size.x, b.size.y, b.size.z);
            go.transform.localScale *= s;
            go.transform.position = new Vector3((i % cols) * sp, -(i / cols) * sp * 1.1f, 0) - (b.center - go.transform.position) * s + Vector3.up * 0f;
            log.Add($"{i}:{Path.GetFileName(species[i])} ({b.size.x:F1}×{b.size.y:F1}×{b.size.z:F1} m)");
        }
        var cam = Camera.main; cam.orthographic = true; cam.orthographicSize = 6.6f;
        cam.transform.position = new Vector3((cols - 1) * sp / 2f, -2 * sp * 1.1f, -10); cam.transform.rotation = Quaternion.identity;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.3f, 0.45f, 0.55f);
        var rt = new RenderTexture(2000, 1300, 24); cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt; var tex = new Texture2D(2000, 1300, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 2000, 1300), 0, 0); tex.Apply();
        File.WriteAllBytes("Screenshots/plants_species.png", tex.EncodeToPNG());
        RenderTexture.active = null; cam.targetTexture = null;
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/Island.unity", OpenSceneMode.Single);
        return string.Join(" ; ", log);
    }
}
