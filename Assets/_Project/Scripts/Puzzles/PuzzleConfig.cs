using System;
using System.Linq;
using UnityEngine;
using Random = System.Random;

namespace KiriNoShima.Puzzles
{
    /// <summary>
    /// Toutes les valeurs des énigmes : ordre des lanternes, mélodie des carillons, grille du sudoku,
    /// chiffres des fragments, et les 3 niveaux d'indices de chaque énigme.
    /// Avec <see cref="randomCodes"/>, de nouvelles valeurs cohérentes sont tirées à chaque nouvelle partie ;
    /// les indices dans le monde (plaque, poème, mélodie…) sont construits à partir des valeurs en vigueur.
    /// L'ordre des lanternes et la grille du sudoku changent à chaque nouvelle partie dans tous les cas
    /// (rejouabilité, voir <see cref="KiriNoShima.Core.GameManager.EnsureCodes"/>).
    /// </summary>
    [CreateAssetMenu(menuName = "Kiri no Shima/Configuration des énigmes", fileName = "PuzzleConfig")]
    public class PuzzleConfig : ScriptableObject
    {
        [Tooltip("Tirer de nouveaux codes à chaque nouvelle partie.")]
        public bool randomCodes;

        [Header("Feu — ordre d'allumage (0 mousse, 1 eau, 2 cerisier, 3 penchée, 4 grand arbre)")]
        public int[] fireOrder = { 0, 3, 1, 4, 2 };

        [Header("Vent — mélodie de 5 notes (0 rouge, 1 bleu, 2 or)")]
        public int[] windMelody = { 0, 2, 1, 2, 0 };

        [Header("Terre — sudoku gravé : nombre de chiffres de départ (sur 81 ; plus il y en a, plus c'est facile)")]
        [Range(30, 70)] public int sudokuClues = 50;

        [Header("Chiffres des fragments (Eau, Feu, Vent, Terre)")]
        public int[] digits = { 3, 7, 1, 9 };

        [Header("Indices (3 niveaux par énigme : Eau, Feu, Vent, Terre)")]
        public HintSet[] hints = HintSet.Defaults();

        /// <summary>Codes par défaut (ceux du scénario).</summary>
        public PuzzleCodes Defaults() => new PuzzleCodes
        {
            fireOrder = (int[])fireOrder.Clone(),
            windMelody = (int[])windMelody.Clone(),
            digits = (int[])digits.Clone(),
        };

        /// <summary>Tire un jeu de codes cohérent (voir les contraintes de chaque énigme).</summary>
        public static PuzzleCodes Generate(Random r)
        {
            var c = new PuzzleCodes();

            // Eau : énigme des trois vasques (8, 5, 3 → 4 et 4), sans code tiré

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

            // Terre : la grille du sudoku est tirée à chaque partie (GameManager.EnsureCodes)

            // Chiffres : 4 chiffres distincts de 1 à 9
            c.digits = Enumerable.Range(1, 9).OrderBy(_ => r.Next()).Take(4).ToArray();
            return c;
        }
    }

    /// <summary>Codes en vigueur pour une partie (enregistrés dans la sauvegarde).</summary>
    [Serializable]
    public class PuzzleCodes
    {
        public int[] fireOrder;
        public int[] windMelody;
        public int[] digits;
        /// <summary>Porte de la grotte : quarts de tour de départ des 4 blocs (1 à 3 ; 0 = bonne position).</summary>
        public int[] earthStart;
        /// <summary>Sudoku de la Terre : chiffres de départ (0 = case à remplir) et solution, 81 cases lues ligne par ligne.</summary>
        public int[] sudoku;
        public int[] sudokuSolution;

        public bool IsValid => fireOrder != null && fireOrder.Length == 5
                               && windMelody != null && windMelody.Length == 5
                               && digits != null && digits.Length == 4;
        /// <summary>Corail de l'Eau : alvéoles (-1 absente, 0 vide, 1 perle) et alvéoles vides dévoilées au départ.</summary>
        public int[] coralCells;
        public int[] coralShown;
        public bool HasCoral => coralCells != null && coralCells.Length == CoralGenerator.Count && coralShown != null && coralShown.Length == CoralGenerator.Count;
        /// <summary>Coffre de la maison : grille soleils/lunes (36 cases, 0 vide, 1 soleil, 2 lune), solution, signes (triplets case, direction, type).</summary>
        public int[] tango;
        public int[] tangoSolution;
        public int[] tangoSigns;
        public bool HasTango => tango != null && tango.Length == TangoGenerator.Count && tangoSolution != null && tangoSolution.Length == TangoGenerator.Count && tangoSigns != null && tangoSigns.Length >= 3;
        public bool HasSudoku => sudoku != null && sudoku.Length == 81 && sudokuSolution != null && sudokuSolution.Length == 81;
    }

    /// <summary>Trois niveaux d'indices progressifs pour une énigme.</summary>
    [Serializable]
    public class HintSet
    {
        [TextArea(2, 4)] public string level1;
        [TextArea(2, 4)] public string level2;
        [TextArea(2, 4)] public string level3;

        /// <summary>Clés de localisation par défaut (hint.Water.1 …) : le texte FR / EN est dans Localization.tsv.</summary>
        public static HintSet[] Defaults() => System.Array.ConvertAll(new[] { "Water", "Fire", "Wind", "Earth" },
            e => new HintSet { level1 = $"hint.{e}.1", level2 = $"hint.{e}.2", level3 = $"hint.{e}.3" });
    }
}
