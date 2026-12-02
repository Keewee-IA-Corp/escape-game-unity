// Phase 4 — Import des assets CC0 Poly Haven et création des matériaux URP (régénérable).
// Lancer : unity command script run --file AgentScripts/ImportAssets.cs --entry ImportAssets.All --timeout 600
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class ImportAssets
{
    public const string Root = "Assets/_Project/Art/External/PolyHaven";
    public const string MatDir = "Assets/_Project/Art/Materials/PolyHaven";
    public const string AcgRoot = "Assets/_Project/Art/External/ambientCG";

    static readonly string[] Foliage = { };   // (shrub_02, fern_02 supprimés : végétation Holotna)

    public static string All()
    {
        var log = new List<string>();
        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/_Project/Art/Materials", "PolyHaven");
        AssetDatabase.Refresh();

        // 1. Textures dérivées (avant les réglages d'import, à partir des fichiers bruts)
        foreach (var dir in Directory.GetDirectories(Root))
        {
            string id = Path.GetFileName(dir);
            string arm = Directory.GetFiles(dir, "*_arm_1k.jpg").FirstOrDefault();
            string ms = Path.Combine(dir, id + "_ms_1k.png").Replace('\\', '/');
            if (arm != null && !File.Exists(ms)) { MakeMaskMap(arm, ms); log.Add("masque " + id); }

            if (Foliage.Contains(id))
            {
                string diff = Directory.GetFiles(dir, "*_diff_1k.jpg").First();
                string alpha = Directory.GetFiles(dir, "*_alpha_1k.png").First();
                string da = Path.Combine(dir, id + "_diffalpha_1k.png").Replace('\\', '/');
                if (!File.Exists(da)) { MergeAlpha(diff, alpha, da); log.Add("alpha " + id); }
            }
        }
        // ambientCG : masque URP à partir de l'AO et de la rugosité
        if (Directory.Exists(AcgRoot))
            foreach (var dir in Directory.GetDirectories(AcgRoot))
            {
                string id = Path.GetFileName(dir);
                string ao = Directory.GetFiles(dir, "*_AmbientOcclusion.jpg").FirstOrDefault();
                string ro = Directory.GetFiles(dir, "*_Roughness.jpg").FirstOrDefault();
                string ms = (dir + "/" + id + "_ms.png").Replace(Path.DirectorySeparatorChar, '/');
                if (ao != null && ro != null && !File.Exists(ms)) { MakeMaskFromAoRough(ao, ro, ms); log.Add("masque " + id); }
            }
        AssetDatabase.Refresh();

        // 2. Réglages d'import
        foreach (var guid in AssetDatabase.FindAssets("t:Texture", new[] { Root, AcgRoot }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            var ti = AssetImporter.GetAtPath(p) as TextureImporter;
            if (ti == null) continue;
            string f = Path.GetFileName(p);
            bool changed = false;
            if (f.EndsWith(".hdr"))
            {
                changed |= Apply(ti, t => { t.textureShape = TextureImporterShape.TextureCube; t.maxTextureSize = 2048; t.mipmapEnabled = true;
                    t.textureCompression = TextureImporterCompression.Compressed; t.sRGBTexture = false; });
                var settings = new TextureImporterSettings(); ti.ReadTextureSettings(settings);
                settings.cubemapConvolution = TextureImporterCubemapConvolution.None;
                settings.generateCubemap = TextureImporterGenerateCubemap.AutoCubemap;
                ti.SetTextureSettings(settings);
            }
            else if (f.Contains("_nor_gl_") || f.Contains("_NormalGL"))
                changed |= Apply(ti, t => { t.textureType = TextureImporterType.NormalMap; t.maxTextureSize = 1024; t.sRGBTexture = false; });
            else if (f.Contains("_arm_") || f.Contains("_ms") || f.Contains("_mask_") || f.Contains("_AmbientOcclusion") || f.Contains("_Roughness"))
                changed |= Apply(ti, t => { t.textureType = TextureImporterType.Default; t.sRGBTexture = false; t.maxTextureSize = 1024; });
            else if (f.Contains("_alpha_"))
                changed |= Apply(ti, t => { t.maxTextureSize = 256; t.sRGBTexture = false; }); // non utilisée en jeu
            else
                changed |= Apply(ti, t => { t.textureType = TextureImporterType.Default; t.sRGBTexture = true; t.maxTextureSize = 1024;
                    t.alphaIsTransparency = f.Contains("_diffalpha_"); t.alphaSource = f.Contains("_diffalpha_") ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None; });
            // Taille de téléchargement WebGL : compression Crunch ; cartes de normales et masques en 512
            if (!f.EndsWith(".hdr"))
            {
                bool dataMap = f.Contains("_nor_gl_") || f.Contains("_NormalGL") || f.Contains("_ms") || f.Contains("_AmbientOcclusion") || f.Contains("_Roughness");
                changed |= Apply(ti, t =>
                {
                    t.crunchedCompression = true;
                    t.compressionQuality = dataMap ? 70 : 60;
                    if (dataMap) t.maxTextureSize = 512;
                });
            }
            if (changed) ti.SaveAndReimport();
        }
        log.Add("réglages textures");

        // 3. Modèles FBX : pas de matériaux importés, pas de caméras/lumières
        foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { Root }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            var mi = AssetImporter.GetAtPath(p) as ModelImporter;
            if (mi == null) continue;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.importCameras = false; mi.importLights = false; mi.importAnimation = false;
            mi.meshCompression = ModelImporterMeshCompression.Medium;
            mi.isReadable = true;     // lecture nécessaire pour extraire un niveau de LOD (DressIsland) ; le FBX lui-même n'entre pas dans le build
            mi.addCollider = false;
            mi.generateMeshLods = true;   // LOD automatiques (Unity 6.2+), aussi utilisés pour les ombres
            mi.SaveAndReimport();
        }
        log.Add("réglages FBX");

        // 4. Matériaux URP Lit
        foreach (var dir in Directory.GetDirectories(Root))
        {
            string id = Path.GetFileName(dir);
            if (id == "table_mountain_2_puresky") continue;
            MakeMaterial(id, dir.Replace('\\', '/'), Foliage.Contains(id));
        }
        log.Add("matériaux");

        // 5. Ciel
        var hdr = AssetDatabase.LoadAssetAtPath<Cubemap>(Root + "/table_mountain_2_puresky/table_mountain_2_puresky_2k.hdr");
        string skyPath = "Assets/_Project/Art/Materials/M_Sky_TableMountain.mat";
        var sky = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
        if (sky == null) { sky = new Material(Shader.Find("Skybox/Cubemap")); AssetDatabase.CreateAsset(sky, skyPath); }
        sky.SetTexture("_Tex", hdr);
        sky.SetFloat("_Exposure", 1f);
        EditorUtility.SetDirty(sky);
        log.Add("ciel " + (hdr != null));

        AssetDatabase.SaveAssets();
        return string.Join(", ", log);
    }

    static bool Apply(TextureImporter ti, System.Action<TextureImporter> a)
    {
        string before = EditorJsonUtility.ToJson(ti);
        a(ti);
        return before != EditorJsonUtility.ToJson(ti);
    }

    static Texture2D Load(string path)
    {
        var t = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
        t.LoadImage(File.ReadAllBytes(path));
        return t;
    }

    /// <summary>ARM Poly Haven (R=AO, G=Rugosité, B=Métal) → masque URP Lit (R=Métal, G=AO, A=Lissé).</summary>
    static void MakeMaskMap(string armPath, string outPath)
    {
        var arm = Load(armPath);
        var px = arm.GetPixels32();
        for (int i = 0; i < px.Length; i++)
        {
            var c = px[i];
            px[i] = new Color32(c.b, c.r, 0, (byte)(255 - c.g));
        }
        var o = new Texture2D(arm.width, arm.height, TextureFormat.RGBA32, false, true);
        o.SetPixels32(px); o.Apply();
        File.WriteAllBytes(outPath, o.EncodeToPNG());
        Object.DestroyImmediate(arm); Object.DestroyImmediate(o);
    }

    static void MakeMaskFromAoRough(string aoPath, string roughPath, string outPath)
    {
        var ao = Load(aoPath); var ro = Load(roughPath);
        var a = ao.GetPixels32(); var r = ro.GetPixels32();
        for (int i = 0; i < a.Length; i++) a[i] = new Color32(0, a[i].r, 0, (byte)(255 - r[i].r));
        var o = new Texture2D(ao.width, ao.height, TextureFormat.RGBA32, false, true);
        o.SetPixels32(a); o.Apply();
        File.WriteAllBytes(outPath, o.EncodeToPNG());
        Object.DestroyImmediate(ao); Object.DestroyImmediate(ro); Object.DestroyImmediate(o);
    }

    static void MergeAlpha(string diffPath, string alphaPath, string outPath)
    {
        var d = Load(diffPath); var a = Load(alphaPath);
        var dp = d.GetPixels32(); var ap = a.GetPixels32();
        for (int i = 0; i < dp.Length; i++) dp[i].a = ap[i].r;
        var o = new Texture2D(d.width, d.height, TextureFormat.RGBA32, false);
        o.SetPixels32(dp); o.Apply();
        File.WriteAllBytes(outPath, o.EncodeToPNG());
        Object.DestroyImmediate(d); Object.DestroyImmediate(a); Object.DestroyImmediate(o);
    }

    static void MakeMaterial(string id, string dir, bool foliage)
    {
        string path = MatDir + "/M_" + id + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        Texture2D T(string suffix) => AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "/" + id + suffix);

        var baseMap = foliage ? T("_diffalpha_1k.png") : T("_diff_1k.jpg");
        m.SetTexture("_BaseMap", baseMap);
        m.SetColor("_BaseColor", Color.white);
        var nrm = T("_nor_gl_1k.jpg");
        if (nrm) { m.SetTexture("_BumpMap", nrm); m.SetFloat("_BumpScale", 1f); m.EnableKeyword("_NORMALMAP"); }
        var ms = T("_ms_1k.png");
        if (ms)
        {
            m.SetTexture("_MetallicGlossMap", ms); m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.SetTexture("_OcclusionMap", ms); m.EnableKeyword("_OCCLUSIONMAP");
            m.SetFloat("_Smoothness", 1f); m.SetFloat("_OcclusionStrength", 1f);
        }
        if (foliage)
        {
            m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.5f); m.EnableKeyword("_ALPHATEST_ON");
            m.SetFloat("_Cull", 0f); m.doubleSidedGI = true;
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
        }
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
    }
}
