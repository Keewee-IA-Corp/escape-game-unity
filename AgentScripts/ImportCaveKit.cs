// Pack « Top-Down Cartoon Cave Kit » (Asset Store, licence standard), importé par l'utilisateur pour la grotte de la Terre.
// - Les matériaux du pack (Unity 5.4, shaders intégrés « Legacy ») ne s'affichent pas en URP : on en fait des COPIES
//   URP/Lit dans Assets/_Project/Art/Generated/CaveKit, sans toucher aux fichiers du pack ;
// - textures limitées pour le WebGL (atlas 1024 px, sol 512 px), cartes de normales marquées comme telles ;
// - carte de normales générée pour la roche de la coque de la grotte (T_CaveRock_N, depuis la texture Ground02 de Holotna).
// - Clean() supprime ce que le jeu n'utilise pas (murs top-down, effets Legacy, accessoires inutiles…).
// Usage : unity command script run --file AgentScripts/ImportCaveKit.cs --entry ImportCaveKit.Run
//         unity command script run --file AgentScripts/ImportCaveKit.cs --entry ImportCaveKit.Clean
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class ImportCaveKit
{
    public const string Root = "Assets/Cartoon Cave Kit";
    const string Tex = Root + "/Textures/";
    public const string MatDir = "Assets/_Project/Art/Generated/CaveKit";

    public static string Run()
    {
        var log = new List<string>();
        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/_Project/Art/Generated", "CaveKit");
        int t = 0;
        t += TexSettings("Rocks_D.tga", 1024, false); t += TexSettings("Rocks_N.tga", 1024, true);
        t += TexSettings("Props_D.tga", 1024, false); t += TexSettings("Decals.png", 1024, false, alpha: true);
        t += TexSettings("Ground4_D.png", 512, false); t += TexSettings("Ground_N.png", 512, true);
        log.Add($"{t} textures réglées");

        Lit("M_CK_Rocks", "Rocks_D.tga", "Rocks_N.tga", new Color(1.2f, 1.12f, 1.08f), 0.14f);
        Lit("M_CK_Props", "Props_D.tga", null, Color.white, 0.2f);
        Lit("M_CK_Ground", "Ground4_D.png", "Ground_N.png", new Color(0.78f, 0.74f, 0.72f), 0.1f, tiling: 0.45f);
        // Cristal bleu (atlas des accessoires) : lueur turquoise, respiration lente (EmissionPulse)
        var cr = Lit("M_CK_Crystal", "Props_D.tga", null, new Color(0.75f, 0.95f, 1f), 0.85f);
        cr.EnableKeyword("_EMISSION"); cr.SetTexture("_EmissionMap", Load(Tex + "Props_D.tga"));
        cr.SetColor("_EmissionColor", new Color(0.35f, 0.85f, 1.1f) * 1.7f);
        cr.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(cr);
        // Plantes : un peu de lueur verte pour qu'elles se lisent dans la pénombre
        var pl = Lit("M_CK_Plants", "Props_D.tga", null, new Color(0.9f, 1f, 0.85f), 0.15f);
        pl.EnableKeyword("_EMISSION"); pl.SetTexture("_EmissionMap", Load(Tex + "Props_D.tga"));
        pl.SetColor("_EmissionColor", new Color(0.12f, 0.2f, 0.1f));
        pl.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        pl.SetFloat("_Cull", 0f); pl.doubleSidedGI = true;
        EditorUtility.SetDirty(pl);
        // Décalques (mousse, flaques) : transparent, éclairé
        var dc = Lit("M_CK_Decals", "Decals.png", null, new Color(1f, 1f, 1f, 0.9f), 0.08f);
        // Sans « préserver le spéculaire » : sinon URP passe en alpha prémultiplié et les reflets dessinent le carré entier
        dc.SetFloat("_Surface", 1f); dc.SetFloat("_Blend", 0f); dc.SetFloat("_BlendModePreserveSpecular", 0f);
        dc.SetFloat("_SpecularHighlights", 0f); dc.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        dc.SetFloat("_EnvironmentReflections", 0f); dc.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        dc.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        dc.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); dc.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        dc.SetFloat("_ZWrite", 0f); dc.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        dc.renderQueue = (int)RenderQueue.Transparent - 50;
        dc.SetOverrideTag("RenderType", "Transparent");
        EditorUtility.SetDirty(dc);
        log.Add("matériaux M_CK_* (URP/Lit)");
        log.Add(CaveRockNormal());
        AssetDatabase.SaveAssets();
        return string.Join(" | ", log);
    }

    static Texture2D Load(string p) => AssetDatabase.LoadAssetAtPath<Texture2D>(p);

    static int TexSettings(string name, int max, bool normal, bool alpha = false)
    {
        var ti = AssetImporter.GetAtPath(Tex + name) as TextureImporter; if (ti == null) return 0;
        bool dirty = false;
        if (ti.maxTextureSize != max) { ti.maxTextureSize = max; dirty = true; }
        var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        if (ti.textureType != type) { ti.textureType = type; dirty = true; }
        if (alpha && !ti.alphaIsTransparency) { ti.alphaIsTransparency = true; dirty = true; }
        if (dirty) ti.SaveAndReimport();
        return dirty ? 1 : 0;
    }

    static Material Lit(string name, string baseTex, string normalTex, Color c, float smooth, float tiling = 1f)
    {
        string path = MatDir + "/" + name + ".mat";
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(lit); AssetDatabase.CreateAsset(m, path); }
        m.shader = lit;
        m.SetTexture("_BaseMap", Load(Tex + baseTex)); m.SetColor("_BaseColor", c);
        m.SetTextureScale("_BaseMap", Vector2.one * tiling);
        if (normalTex != null) { m.SetTexture("_BumpMap", Load(Tex + normalTex)); m.SetFloat("_BumpScale", 1f); m.EnableKeyword("_NORMALMAP"); }
        m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", 0f);
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>
    /// Carte de normales de la roche de la grotte, calculée depuis la luminance de Ground02 (Holotna) prise comme relief.
    /// Le fichier du pack n'est pas modifié (lecture par un rendu dans une RenderTexture).
    /// </summary>
    public static string CaveRockNormal()
    {
        const string outPath = "Assets/_Project/Art/Generated/T_CaveRock_N.png";
        var src = Load(KiriNoShima.EditorTools.HolotnaVegetation.Root + "/Misc/Ground02.png");
        if (src == null) return "Ground02 introuvable";
        const int N = 512;
        var rt = RenderTexture.GetTemporary(N, N, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
        Graphics.Blit(src, rt);
        var prev = RenderTexture.active; RenderTexture.active = rt;
        var rd = new Texture2D(N, N, TextureFormat.RGBA32, false, true); rd.ReadPixels(new Rect(0, 0, N, N), 0, 0); rd.Apply();
        RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
        var px = rd.GetPixels();
        float H(int x, int y) { x = (x + N) % N; y = (y + N) % N; var c = px[y * N + x]; return c.r * 0.3f + c.g * 0.59f + c.b * 0.11f; }
        var o = new Color32[N * N];
        const float S = 5f;
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                // Relief adouci (moyenne sur un voisinage), dérivées centrées
                float dx = (H(x + 1, y) + H(x + 2, y) - H(x - 1, y) - H(x - 2, y)) * S;
                float dy = (H(x, y + 1) + H(x, y + 2) - H(x, y - 1) - H(x, y - 2)) * S;
                var n = new Vector3(-dx, -dy, 1f).normalized;
                o[y * N + x] = new Color32((byte)((n.x * 0.5f + 0.5f) * 255), (byte)((n.y * 0.5f + 0.5f) * 255), (byte)((n.z * 0.5f + 0.5f) * 255), 255);
            }
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false, true); tex.SetPixels32(o); tex.Apply();
        System.IO.File.WriteAllBytes(outPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex); Object.DestroyImmediate(rd);
        AssetDatabase.ImportAsset(outPath);
        var ti = (TextureImporter)AssetImporter.GetAtPath(outPath);
        ti.textureType = TextureImporterType.NormalMap; ti.wrapMode = TextureWrapMode.Repeat; ti.maxTextureSize = 512; ti.SaveAndReimport();
        return "carte de normales " + outPath;
    }

    /// <summary>Supprime du pack tout ce que la grotte n'utilise pas (garde les prefabs listés et leurs dépendances).</summary>
    public static string Clean()
    {
        var keep = new[]
        {
            "Rocks/Rock1", "Rocks/Rock3", "Rocks/Rock4", "Rocks/Rock6", "Rocks/Rock7", "Rocks/Rock13", "Rocks/Rock14", "Rocks/Rock15", "Rocks/Rock17", "Rocks/Rock20",
            "Rocks/CrystalRock", "Rocks/CrystalRock2", "Props/Crystal", "Props/Candle", "Props/Plant1", "Props/Plant2", "Props/Plant3", "Props/Plant4", "Props/Plant5",
            "Props/Decal1", "Props/Decal2", "Props/Decal3", "Props/Decal4", "Props/Decal5", "Props/Decal6", "Props/Decal7", "Props/Decal8", "Props/Decal9",
            "Props/Decal10", "Props/Decal11", "Props/Decal12", "Props/Decal14", "Props/Decal16",
        }.Select(p => $"{Root}/Prefabs/{p}.prefab").Where(p => AssetDatabase.LoadAssetAtPath<GameObject>(p) != null).ToArray();
        var deps = new HashSet<string>(AssetDatabase.GetDependencies(keep, true));
        foreach (var n in new[] { "Rocks_D.tga", "Rocks_N.tga", "Props_D.tga", "Decals.png", "Ground4_D.png", "Ground_N.png" }) deps.Add(Tex + n);
        int del = 0;
        foreach (var guid in AssetDatabase.FindAssets("", new[] { Root }))
        {
            var p = AssetDatabase.GUIDToAssetPath(guid);
            if (AssetDatabase.IsValidFolder(p) || deps.Contains(p)) continue;
            if (AssetDatabase.DeleteAsset(p)) del++;
        }
        foreach (var dir in System.IO.Directory.GetDirectories(Root, "*", System.IO.SearchOption.AllDirectories).Select(d => d.Replace(System.IO.Path.DirectorySeparatorChar, '/')).OrderByDescending(d => d.Length).ToList())
            if (AssetDatabase.FindAssets("", new[] { dir }).Length == 0) AssetDatabase.DeleteAsset(dir);
        AssetDatabase.SaveAssets();
        return $"{del} fichiers supprimés, {deps.Count(d => d.StartsWith(Root))} gardés";
    }
}
