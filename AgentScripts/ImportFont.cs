// Police japonaise : Noto Serif JP (SIL OFL) → asset TextMeshPro STATIQUE limité aux caractères utiles
// (le fichier .otf de 6 Mo n'entre pas dans le build). Ajoutée en police de secours de LiberationSans.
// Lancer : unity command script run --file AgentScripts/ImportFont.cs --entry ImportFont.All
using TMPro; using UnityEditor; using UnityEngine; using UnityEngine.TextCore.LowLevel;
public static class ImportFont
{
    const string Src = "Assets/_Project/Art/Fonts/NotoSerifJP-Bold.otf";
    const string Dst = "Assets/_Project/Art/Fonts/NotoSerifJP SDF.asset";
    // Kanji et kana utilisés dans le jeu (runes, titres, carnet, calligraphie). Compléter au besoin puis relancer.
    public const string Chars = "水火風土霧の島空鈴門封印守霊心話物語右左読歴史中明暗光影月日山川湖花桜灯籠鳥居祠社神道一二三四五六七八九十〇百千はからへ終わりをむ帳";

    public static string All()
    {
        AssetDatabase.ImportAsset(Src);
        var font = AssetDatabase.LoadAssetAtPath<Font>(Src);
        AssetDatabase.DeleteAsset(Dst);
        var fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
        fa.name = "NotoSerifJP SDF";
        AssetDatabase.CreateAsset(fa, Dst);
        fa.atlasTextures[0].name = "NotoSerifJP Atlas";
        AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
        fa.material.name = "NotoSerifJP Material";
        AssetDatabase.AddObjectToAsset(fa.material, fa);
        bool ok = fa.TryAddCharacters(Chars, out string missing);
        fa.atlasPopulationMode = AtlasPopulationMode.Static;   // plus de référence au .otf à l'exécution
        EditorUtility.SetDirty(fa);
        AssetDatabase.SaveAssets();

        // Police de secours globale : le texte de l'interface peut mêler français et japonais
        var def = TMP_Settings.defaultFontAsset;
        if (def != null)
        {
            def.fallbackFontAssetTable ??= new System.Collections.Generic.List<TMP_FontAsset>();
            def.fallbackFontAssetTable.RemoveAll(f => f == null || f.name == fa.name);
            def.fallbackFontAssetTable.Add(fa);
            EditorUtility.SetDirty(def);
            AssetDatabase.SaveAssets();
        }
        return $"{fa.characterTable.Count} caractères, manquants : '{missing}', secours ajouté à {(def ? def.name : "aucune")}";
    }
}
