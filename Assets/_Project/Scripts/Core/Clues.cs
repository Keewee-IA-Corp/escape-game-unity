namespace KiriNoShima.Core
{
    /// <summary>
    /// Indices notés dans le carnet. Chaque indice est une clé de localisation « clue.* » ;
    /// l'ordre ci-dessous est celui d'affichage dans le carnet.
    /// </summary>
    public static class Clues
    {
        public static readonly string[] Order =
        {
            "clue.plate", "clue.basins", "clue.coral", "clue.poem", "clue.melody", "clue.print", "clue.sudoku",
            "clue.calligraphy", "clue.screen", "clue.altar",
        };

        /// <summary>Indice associé à un objet examiné (d'après la clé de son titre), ou null.</summary>
        public static string ForInspectable(string titleKey) => titleKey switch
        {
            "insp.plate.title" => "clue.plate",
            "insp.scroll.title" => "clue.poem",
            "insp.print.title" => "clue.print",
            "insp.kakejiku.title" => "clue.calligraphy",
            "insp.screen.title" => "clue.screen",
            _ => null
        };

        public static void Add(string key)
        {
            if (GameManager.Instance != null) GameManager.Instance.AddClue(key);
        }
    }
}
