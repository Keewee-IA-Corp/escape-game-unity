using System;
using System.Collections.Generic;

namespace KiriNoShima.Puzzles
{
    /// <summary>
    /// Générateur de grilles de sudoku à solution unique (logique pure, sans affichage).
    /// Inspiré du générateur du jeu HTML de référence (References/sudoku/assets/js/generateur.js).
    ///
    /// Une grille est un tableau de 81 entiers, lu ligne par ligne : l'indice i correspond
    /// à la ligne i / 9 et à la colonne i % 9. La valeur 0 désigne une case vide, 1 à 9 un chiffre.
    ///
    /// Principe :
    /// 1. on remplit une grille complète au hasard en respectant les règles ;
    /// 2. on retire des chiffres un à un, dans un ordre aléatoire, en ne gardant un retrait
    ///    que si la grille admet toujours une seule solution ;
    /// 3. on s'arrête quand le nombre de chiffres de départ visé est atteint.
    /// </summary>
    public static class SudokuGenerator
    {
        public const int Size = 9, Cells = 81;
        private const int AllDigits = 0x3fe;   // bits 1 à 9 : le chiffre v correspond au bit (1 << v)
        private const int MaxTries = 6;

        public static int Row(int i) => i / Size;
        public static int Col(int i) => i % Size;
        public static int Box(int i) => Row(i) / 3 * 3 + Col(i) / 3;

        /// <summary>Grille générée : grille de départ (0 = vide), solution complète, nombre de chiffres de départ.</summary>
        public struct Puzzle
        {
            public int[] givens;
            public int[] solution;
            public int clues;
        }

        /// <summary>Génère une grille à solution unique avec environ <paramref name="targetClues"/> chiffres de départ.</summary>
        public static Puzzle Generate(int targetClues, Random rng)
        {
            var solution = Explore(new int[Cells], 1, rng).first;
            int[] best = null; int bestLeft = int.MaxValue;
            for (int t = 0; t < MaxTries; t++)
            {
                var (givens, left) = RemoveDigits(solution, targetClues, rng);
                if (left < bestLeft) { best = givens; bestLeft = left; }
                if (bestLeft <= targetClues) break;
            }
            return new Puzzle { givens = best, solution = solution, clues = bestLeft };
        }

        /// <summary>Nombre de solutions de la grille, plafonné à <paramref name="limit"/> (2 suffit pour tester l'unicité).</summary>
        public static int CountSolutions(int[] grid, int limit = 2) => Explore(grid, limit, null).count;

        /// <summary>Vrai si la grille n'a aucun doublon dans une ligne, une colonne ou un bloc.</summary>
        public static bool RespectsRules(int[] grid)
        {
            int[] rows = new int[9], cols = new int[9], boxes = new int[9];
            for (int i = 0; i < Cells; i++)
            {
                int v = grid[i]; if (v == 0) continue;
                int bit = 1 << v;
                if (((rows[Row(i)] | cols[Col(i)] | boxes[Box(i)]) & bit) != 0) return false;
                rows[Row(i)] |= bit; cols[Col(i)] |= bit; boxes[Box(i)] |= bit;
            }
            return true;
        }

        /// <summary>
        /// Cases en conflit : chiffre déjà présent dans la même ligne, colonne ou bloc.
        /// Seules les cases non fixées (<paramref name="fixedCells"/> à 0) peuvent être signalées, comme dans le jeu de référence.
        /// </summary>
        public static bool[] Conflicts(int[] grid, int[] fixedCells)
        {
            var bad = new bool[Cells];
            for (int i = 0; i < Cells; i++)
            {
                int v = grid[i];
                if (v == 0 || fixedCells[i] != 0) continue;
                for (int j = 0; j < Cells; j++)
                    if (j != i && grid[j] == v && (Row(j) == Row(i) || Col(j) == Col(i) || Box(j) == Box(i))) { bad[i] = true; break; }
            }
            return bad;
        }

        /// <summary>Règle enfreinte par une case en conflit : "row", "col" ou "box" (null si aucune).</summary>
        public static string BrokenRule(int[] grid, int i)
        {
            int v = grid[i]; if (v == 0) return null;
            for (int j = 0; j < Cells; j++) if (j != i && grid[j] == v && Row(j) == Row(i)) return "row";
            for (int j = 0; j < Cells; j++) if (j != i && grid[j] == v && Col(j) == Col(i)) return "col";
            for (int j = 0; j < Cells; j++) if (j != i && grid[j] == v && Box(j) == Box(i)) return "box";
            return null;
        }

        // ------------------------------------------------------------------

        private static (int[] givens, int left) RemoveDigits(int[] solution, int target, Random rng)
        {
            var g = (int[])solution.Clone();
            int left = Cells;
            var order = new List<int>(Cells);
            for (int i = 0; i < Cells; i++) order.Add(i);
            Shuffle(order, rng);
            for (int k = 0; k < order.Count && left > target; k++)
            {
                int p = order[k], v = g[p];
                g[p] = 0;
                if (CountSolutions(g, 2) == 1) left--;
                else g[p] = v;   // ce retrait rendrait la solution ambiguë : on remet le chiffre
            }
            return (g, left);
        }

        private static void Shuffle<T>(IList<T> list, Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        private static int BitCount(int m) { int n = 0; while (m != 0) { m &= m - 1; n++; } return n; }

        /// <summary>
        /// Explore les solutions par retour arrière (case la plus contrainte d'abord). S'arrête dès que
        /// <paramref name="limit"/> solutions sont trouvées. Avec <paramref name="rng"/>, les chiffres sont essayés au hasard.
        /// </summary>
        private static (int count, int[] first) Explore(int[] grid, int limit, Random rng)
        {
            var g = (int[])grid.Clone();
            int[] rows = new int[9], cols = new int[9], boxes = new int[9];
            for (int i = 0; i < Cells; i++)
            {
                int v = g[i]; if (v == 0) continue;
                int bit = 1 << v;
                if (((rows[Row(i)] | cols[Col(i)] | boxes[Box(i)]) & bit) != 0) return (0, null);   // doublon : aucune solution
                rows[Row(i)] |= bit; cols[Col(i)] |= bit; boxes[Box(i)] |= bit;
            }
            int count = 0; int[] first = null;

            void Step()
            {
                int choice = -1, choiceMask = 0, min = 10;
                for (int i = 0; i < Cells; i++)
                {
                    if (g[i] != 0) continue;
                    int mask = AllDigits & ~(rows[Row(i)] | cols[Col(i)] | boxes[Box(i)]);
                    int n = BitCount(mask);
                    if (n == 0) return;   // impasse
                    if (n < min) { min = n; choice = i; choiceMask = mask; if (n == 1) break; }
                }
                if (choice == -1)
                {
                    count++;
                    if (first == null) first = (int[])g.Clone();
                    return;
                }
                var vals = new List<int>(9);
                for (int v = 1; v <= 9; v++) if ((choiceMask & (1 << v)) != 0) vals.Add(v);
                if (rng != null) Shuffle(vals, rng);
                int r = Row(choice), c = Col(choice), b = Box(choice);
                foreach (int v in vals)
                {
                    int bit = 1 << v;
                    g[choice] = v; rows[r] |= bit; cols[c] |= bit; boxes[b] |= bit;
                    Step();
                    g[choice] = 0; rows[r] &= ~bit; cols[c] &= ~bit; boxes[b] &= ~bit;
                    if (count >= limit) return;
                }
            }

            Step();
            return (count, first);
        }
    }
}
