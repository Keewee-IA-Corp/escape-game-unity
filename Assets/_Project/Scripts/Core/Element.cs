using UnityEngine;

namespace KiriNoShima.Core
{
    /// <summary>Les quatre éléments des pierres runiques.</summary>
    public enum Element
    {
        Water = 0,
        Fire = 1,
        Wind = 2,
        Earth = 3
    }

    /// <summary>Kanji, noms et couleurs associés à chaque élément.</summary>
    public static class ElementInfo
    {
        public static readonly Element[] All = { Element.Water, Element.Fire, Element.Wind, Element.Earth };

        public static string Kanji(Element e) => e switch
        {
            Element.Water => "水",
            Element.Fire => "火",
            Element.Wind => "風",
            _ => "土"
        };

        /// <summary>Nom avec article, pour les phrases : « de l'Eau », « du Feu »…</summary>
        public static string OfName(Element e) => e switch
        {
            Element.Water => "de l'Eau",
            Element.Fire => "du Feu",
            Element.Wind => "du Vent",
            _ => "de la Terre"
        };

        /// <summary>Couleur de l'élément (lueur du kanji, faisceau, sceau).</summary>
        public static Color Color(Element e) => e switch
        {
            Element.Water => new Color(0.3f, 0.65f, 1f),
            Element.Fire => new Color(1f, 0.45f, 0.15f),
            Element.Wind => new Color(0.45f, 1f, 0.7f),
            _ => new Color(0.95f, 0.72f, 0.3f)
        };
    }
}
