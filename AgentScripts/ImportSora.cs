// Élagage du pack « Haons SD series » (phase 36) : unity command script run --file AgentScripts/ImportSora.cs --entry ImportSora.All
// Garde les personnages (maillages, textures, matériaux, préfabs, avatar, animations communes) et la licence UCL ;
// retire la scène de démo, l'installeur (boîte de dialogue au démarrage de l'éditeur), les réglages URP du pack,
// les armes, accessoires et leurs animations. Textures plafonnées à 1024 px et compressées (crunch) pour le WebGL.
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class ImportSora
{
    const string P = "Assets/Haons SD series Pack/";
    static readonly string[] Remove =
    {
        "Scene", "Script", "Settings", "_GuideAsset", "Animation Controller",
        "Animation/Action Adventure(Adv)", "Animation/Life Simulation(LS)", "Animation/WeaponMaster Greatsword(WGS)", "Animation/WeaponMaster Twin dagger(WTD)",
        "Material/Prop", "Mesh/Prop_AttachToHand", "Mesh/Prop_AttachToHand(OptUseAnim)", "Prefab/Prop_AttachToHand", "Prefab/Prop_AttachToHand(OptUseAnim)",
        "Prefab/Unit Preview etc",
        "Prefab/CharacterSet/prf_LS Preview Unity-chan.prefab", "Prefab/CharacterSet/prf_Set Costume02 UTC WGS.prefab", "Prefab/CharacterSet/prf_Set Costume02 UTC WTD.prefab",
    };

    public static string All()
    {
        int del = 0;
        foreach (var r in Remove) if (AssetDatabase.DeleteAsset(P + r)) del++;
        int tex = 0;
        foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { P.TrimEnd('/') }))
        {
            var path = AssetDatabase.GUIDToAssetPath(g);
            if (!(AssetImporter.GetAtPath(path) is TextureImporter ti)) continue;
            if (ti.maxTextureSize <= 1024 && ti.crunchedCompression) continue;
            ti.maxTextureSize = Mathf.Min(ti.maxTextureSize, 1024); ti.textureCompression = TextureImporterCompression.Compressed;
            ti.crunchedCompression = true; ti.compressionQuality = 60;
            ti.SaveAndReimport(); tex++;
        }
        AssetDatabase.Refresh();
        return $"supprimés : {del} ; textures réglées : {tex} ; {Voices()}";
    }

    /// <summary>Voix de Sora (ElevenLabs) : mono, Vorbis, compressées en mémoire, chargées en arrière-plan.</summary>
    public static string Voices()
    {
        int n = 0;
        foreach (var g in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Project/Audio/Voice" }))
        {
            var imp = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(g));
            imp.forceToMono = true; imp.loadInBackground = true;
            var st = imp.defaultSampleSettings;
            st.loadType = AudioClipLoadType.CompressedInMemory; st.compressionFormat = AudioCompressionFormat.Vorbis; st.quality = 0.55f;
            st.sampleRateSetting = AudioSampleRateSetting.OverrideSampleRate; st.sampleRateOverride = 32000;
            imp.defaultSampleSettings = st; imp.SaveAndReimport(); n++;
        }
        return $"voix réglées : {n}";
    }
}
