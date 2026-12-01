using System.Collections.Generic;
using UnityEngine;

namespace KiriNoShima.Core
{
    /// <summary>
    /// Localisation simple FR / EN.
    /// La table est un fichier texte tabulé (<c>Data/Resources/Localization.txt</c>, colonnes séparées par des tabulations : s'ouvre dans un tableur) : clé ⇥ français ⇥ anglais.
    /// « \n » dans une cellule devient un retour à la ligne. <see cref="T"/> renvoie la chaîne telle quelle
    /// si ce n'est pas une clé connue : on peut donc passer indifféremment une clé ou un texte déjà composé.
    /// </summary>
    public static class Loc
    {
        public enum Language { French = 0, English = 1 }

        private static Dictionary<string, string[]> table;
        private static Language language;
        private static bool loaded;

        public static Language Current
        {
            get { EnsureLoaded(); return language; }
        }

        public static void SetLanguage(Language lang)
        {
            EnsureLoaded();
            if (language == lang) return;
            language = lang;
            PlayerPrefs.SetInt("settings.language", (int)lang);
            PlayerPrefs.Save();
            EventBus.Publish(new LanguageChangedEvent(lang));
        }

        /// <summary>Traduit une clé (ou renvoie le texte tel quel si ce n'est pas une clé).</summary>
        public static string T(string keyOrText)
        {
            if (string.IsNullOrEmpty(keyOrText)) return keyOrText;
            EnsureLoaded();
            if (table.TryGetValue(keyOrText, out var row))
            {
                int i = (int)language;
                string s = i < row.Length && !string.IsNullOrEmpty(row[i]) ? row[i] : row[0];
                return s;
            }
            return keyOrText;
        }

        /// <summary>Traduit puis formate (string.Format).</summary>
        public static string F(string key, params object[] args)
        {
            try { return string.Format(T(key), args); }
            catch (System.FormatException) { return T(key); }
        }

        public static bool Has(string key) { EnsureLoaded(); return table.ContainsKey(key); }

        private static void EnsureLoaded()
        {
            if (loaded) return;
            loaded = true;
            table = new Dictionary<string, string[]>();
            var asset = Resources.Load<TextAsset>("Localization");
            if (asset != null)
            {
                foreach (var raw in asset.text.Split('\n'))
                {
                    var line = raw.TrimEnd('\r');
                    if (line.Length == 0 || line.StartsWith("#")) continue;
                    var cells = line.Split('\t');
                    if (cells.Length < 2) continue;
                    var vals = new string[cells.Length - 1];
                    for (int c = 1; c < cells.Length; c++) vals[c - 1] = cells[c].Replace("\\n", "\n");
                    table[cells[0]] = vals;
                }
            }
            else Debug.LogWarning("[Loc] Table Localization introuvable dans Resources");
            int saved = PlayerPrefs.GetInt("settings.language", -1);
            language = saved >= 0 ? (Language)saved
                     : Application.systemLanguage == SystemLanguage.French ? Language.French : Language.English;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { loaded = false; table = null; }
    }

    /// <summary>La langue a changé : les textes affichés doivent être reconstruits.</summary>
    public readonly struct LanguageChangedEvent
    {
        public readonly Loc.Language Language;
        public LanguageChangedEvent(Loc.Language language) { Language = language; }
    }
}
