using System;
using System.Linq;
using UnityEngine;
using Random = System.Random;

namespace KiriNoShima.Puzzles
{
    /// <summary>
    /// Toutes les valeurs des énigmes : motif des lotus, ordre des lanternes, mélodie des carillons,
    /// rotations de départ des blocs, chiffres des fragments, et les 3 niveaux d'indices de chaque énigme.
    /// Avec <see cref="randomCodes"/>, de nouvelles valeurs cohérentes sont tirées à chaque nouvelle partie ;
    /// les indices dans le monde (plaque, poème, mélodie…) sont construits à partir des valeurs en vigueur.
    /// </summary>
    [CreateAssetMenu(menuName = "Kiri no Shima/Configuration des énigmes", fileName = "PuzzleConfig")]
    public class PuzzleConfig : ScriptableObject
    {
        [Tooltip("Tirer de nouveaux codes à chaque nouvelle partie.")]
        public bool randomCodes;

        [Header("Eau — lotus à ouvrir (de gauche à droite vus du ponton), motif NON symétrique")]
        public bool[] waterLotus = { true, false, true, true, false, false, true };

        [Header("Feu — ordre d'allumage (0 mousse, 1 eau, 2 cerisier, 3 penchée, 4 grand arbre)")]
        public int[] fireOrder = { 0, 3, 1, 4, 2 };

        [Header("Vent — mélodie de 5 notes (0 rouge, 1 bleu, 2 or)")]
        public int[] windMelody = { 0, 2, 1, 2, 0 };

        [Header("Terre — quarts de tour de départ des 4 blocs (1 à 3 ; 0 = bonne position)")]
        public int[] earthStart = { 1, 3, 2, 1 };

        [Header("Chiffres des fragments (Eau, Feu, Vent, Terre)")]
        public int[] digits = { 3, 7, 1, 9 };

        [Header("Indices (3 niveaux par énigme : Eau, Feu, Vent, Terre)")]
        public HintSet[] hints = HintSet.Defaults();

        /// <summary>Codes par défaut (ceux du scénario).</summary>
        public PuzzleCodes Defaults() => new PuzzleCodes
        {
            waterLotus = (bool[])waterLotus.Clone(),
            fireOrder = (int[])fireOrder.Clone(),
            windMelody = (int[])windMelody.Clone(),
            earthStart = (int[])earthStart.Clone(),
            digits = (int[])digits.Clone(),
        };

        /// <summary>Tire un jeu de codes cohérent (voir les contraintes de chaque énigme).</summary>
        public static PuzzleCodes Generate(Random r)
        {
            var c = new PuzzleCodes();

            // Eau : 3 ou 4 lotus, motif différent de son miroir (sinon l'inversion ne se verrait pas)
            do
            {
                c.waterLotus = new bool[7];
                int n = r.Next(3, 5);
                foreach (var i in Enumerable.Range(0, 7).OrderBy(_ => r.Next()).Take(n)) c.waterLotus[i] = true;
            } while (c.waterLotus.SequenceEqual(c.waterLotus.Reverse()));

            // Feu : une permutation des 5 lanternes
            c.fireOrder = Enumerable.Range(0, 5).OrderBy(_ => r.Next()).ToArray();

            // Vent : 5 notes, les 3 carillons présents, jamais deux fois la même note de suite
            do
            {
                c.windMelody = new int[5];
                for (int i = 0; i < 5; i++)
                {
                    int n; do n = r.Next(3); while (i > 0 && n == c.windMelody[i - 1]);
                    c.windMelody[i] = n;
                }
            } while (c.windMelody.Distinct().Count() < 3);

            // Terre : aucun bloc ne démarre bien orienté
            c.earthStart = Enumerable.Range(0, 4).Select(_ => r.Next(1, 4)).ToArray();

            // Chiffres : 4 chiffres distincts de 1 à 9
            c.digits = Enumerable.Range(1, 9).OrderBy(_ => r.Next()).Take(4).ToArray();
            return c;
        }
    }

    /// <summary>Codes en vigueur pour une partie (enregistrés dans la sauvegarde).</summary>
    [Serializable]
    public class PuzzleCodes
    {
        public bool[] waterLotus;
        public int[] fireOrder;
        public int[] windMelody;
        public int[] earthStart;
        public int[] digits;

        public bool IsValid => waterLotus != null && waterLotus.Length == 7 && fireOrder != null && fireOrder.Length == 5
                               && windMelody != null && windMelody.Length == 5 && earthStart != null && earthStart.Length == 4
                               && digits != null && digits.Length == 4;
    }

    /// <summary>Trois niveaux d'indices progressifs pour une énigme.</summary>
    [Serializable]
    public class HintSet
    {
        [TextArea(2, 4)] public string level1;
        [TextArea(2, 4)] public string level2;
        [TextArea(2, 4)] public string level3;

        public static HintSet[] Defaults() => new[]
        {
            new HintSet { level1 = "La plaque du ponton garde un secret… mais l'eau aussi sait raconter des histoires.",
                          level2 = "Regarde le reflet de la plaque depuis le bout du ponton. Le lac montre les choses à l'envers.",
                          level3 = "Ouvre les lotus qui correspondent au motif du reflet, pas à celui gravé sur la plaque." },
            new HintSet { level1 = "Un rouleau pend à une branche de cerisier, près du chemin.",
                          level2 = "Chaque vers du poème désigne une lanterne par un détail : la mousse, l'eau, les fleurs, l'inclinaison, le grand arbre.",
                          level3 = "Allume les cinq lanternes exactement dans l'ordre des vers du poème, du premier au dernier." },
            new HintSet { level1 = "Le vent finit toujours par souffler sur le grand cerisier de la rive est.",
                          level2 = "Quand la rafale passe, observe quel carillon bouge et d'où tombent les pétales.",
                          level3 = "Frappe les carillons dans l'ordre exact où le vent les a fait sonner : cinq notes." },
            new HintSet { level1 = "Le torii encadre quelque chose de grand, au loin.",
                          level2 = "Les lignes gravées sur les blocs forment un dessin… celui que l'on voit à travers le torii, ou sur l'estampe.",
                          level3 = "Tourne chaque bloc jusqu'à reconstituer la silhouette de la montagne enneigée, de gauche à droite." },
        };
    }
}
