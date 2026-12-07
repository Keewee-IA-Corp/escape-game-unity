using System.Collections.Generic;
using UnityEngine;

namespace KiriNoShima.Puzzles
{
    /// <summary>
    /// Grille hexagonale du corail (épreuve de l'Eau) : un démineur à cases hexagonales.
    /// Des perles se cachent sous certaines alvéoles ; une alvéole vide dévoilée affiche le nombre de perles parmi
    /// ses six voisines. Le joueur marque les perles et dévoile les vides par déduction.
    /// Plateau : hexagone de rayon 3 (37 alvéoles, sommets « plats » en haut), quelques alvéoles du bord retirées.
    /// Génération : chaque grille est résoluble sans jamais deviner, avec des déductions simples
    /// (une contrainte seule, une contrainte incluse dans une autre, le nombre total de perles).
    /// </summary>
    public static class CoralGenerator
    {
        public const int Radius = 3;
        public const int Absent = -1, Empty = 0, Pearl = 1;

        private static readonly Vector2Int[] Axial;
        private static readonly Dictionary<Vector2Int, int> IndexOf = new Dictionary<Vector2Int, int>();
        private static readonly int[][] Nbr;
        private static readonly Vector2Int[] Dirs = { new(1, 0), new(1, -1), new(0, -1), new(-1, 0), new(-1, 1), new(0, 1) };

        /// <summary>Nombre d'emplacements du plateau complet.</summary>
        public static int Count => Axial.Length;

        static CoralGenerator()
        {
            var list = new List<Vector2Int>();
            for (int q = -Radius; q <= Radius; q++)
                for (int r = -Radius; r <= Radius; r++)
                    if (Mathf.Abs(q + r) <= Radius) list.Add(new Vector2Int(q, r));
            Axial = list.ToArray();
            for (int i = 0; i < Axial.Length; i++) IndexOf[Axial[i]] = i;
            Nbr = new int[Axial.Length][];
            for (int i = 0; i < Axial.Length; i++)
            {
                var n = new List<int>();
                foreach (var d in Dirs) if (IndexOf.TryGetValue(Axial[i] + d, out int j)) n.Add(j);
                Nbr[i] = n.ToArray();
            }
        }

        public static Vector2Int Coord(int i) => Axial[i];
        public static int At(int q, int r) => IndexOf.TryGetValue(new Vector2Int(q, r), out int i) ? i : -1;
        public static int[] Neighbors(int i) => Nbr[i];
        public static int Ring(int i) { var a = Axial[i]; return (Mathf.Abs(a.x) + Mathf.Abs(a.y) + Mathf.Abs(a.x + a.y)) / 2; }

        /// <summary>Centre d'une alvéole dans le plan du corail (x à droite, y en haut), pour un rayon d'alvéole « size ».</summary>
        public static Vector2 Position(int i, float size)
        {
            var a = Axial[i];
            return new Vector2(size * 1.5f * a.x, -size * Mathf.Sqrt(3f) * (a.y + a.x * 0.5f));
        }

        /// <summary>Nombre de perles autour d'une alvéole.</summary>
        public static int Around(int[] cells, int i)
        {
            int n = 0;
            foreach (int j in Nbr[i]) if (cells[j] == Pearl) n++;
            return n;
        }

        public struct Board
        {
            public int[] cells;     // Absent, Empty ou Pearl
            public int[] shown;     // 1 = alvéole vide dévoilée dès le départ
            public int givens, pearls, present;
        }

        /// <summary>Tire une grille « simple » résoluble sans deviner (celle qui dévoile le moins d'alvéoles au départ parmi quelques essais).</summary>
        public static Board Generate(System.Random rng, int removed = 4, float pearlRatio = 0.33f, int tries = 12)
        {
            Board best = default; best.givens = int.MaxValue;
            for (int t = 0; t < tries; t++)
            {
                var b = TryOne(rng, removed, pearlRatio);
                if (b.givens < best.givens) best = b;
            }
            return best;
        }

        private static Board TryOne(System.Random rng, int removed, float pearlRatio)
        {
            int N = Axial.Length;
            var cells = new int[N];
            // Forme : quelques alvéoles du bord retirées (jamais deux voisines, pour garder un contour lisible)
            var border = new List<int>();
            for (int i = 0; i < N; i++) if (Ring(i) == Radius) border.Add(i);
            int cut = 0;
            for (int guard = 0; cut < removed && guard < 200; guard++)
            {
                int i = border[rng.Next(border.Count)];
                if (cells[i] == Absent) continue;
                bool nextToCut = false;
                foreach (int j in Nbr[i]) if (cells[j] == Absent) nextToCut = true;
                if (nextToCut) continue;
                cells[i] = Absent; cut++;
            }
            var present = new List<int>();
            for (int i = 0; i < N; i++) if (cells[i] != Absent) present.Add(i);
            int pearls = Mathf.RoundToInt(present.Count * pearlRatio);
            Shuffle(present, rng);
            for (int k = 0; k < pearls; k++) cells[present[k]] = Pearl;

            // Alvéoles dévoilées : deux vides au départ, puis une de plus chaque fois que la déduction bloque
            var shown = new int[N];
            var empties = present.FindAll(i => cells[i] == Empty);
            Shuffle(empties, rng);
            int givens = 0;
            for (int k = 0; k < 2 && k < empties.Count; k++) { shown[empties[k]] = 1; givens++; }
            while (true)
            {
                var known = Solve(cells, shown, pearls);
                var unknownEmpty = new List<int>();
                bool frontier = false;
                foreach (int i in empties)
                {
                    if (known[i] != -1) continue;
                    bool touches = false;
                    foreach (int j in Nbr[i]) if (known[j] == Empty) touches = true;
                    if (touches && !frontier) { unknownEmpty.Clear(); frontier = true; }
                    if (touches == frontier) unknownEmpty.Add(i);
                }
                bool done = true;
                foreach (int i in present) if (known[i] == -1) { done = false; break; }
                if (done || unknownEmpty.Count == 0) break;
                shown[unknownEmpty[rng.Next(unknownEmpty.Count)]] = 1; givens++;
            }
            return new Board { cells = cells, shown = shown, givens = givens, pearls = pearls, present = present.Count };
        }

        /// <summary>
        /// Déductions simples depuis l'état de départ. Renvoie, pour chaque alvéole : -1 inconnue, Empty ou Pearl.
        /// Une alvéole vide déduite est dévoilée et son nombre devient une nouvelle contrainte.
        /// </summary>
        public static int[] Solve(int[] cells, int[] shown, int pearls)
        {
            int N = cells.Length;
            var known = new int[N];
            for (int i = 0; i < N; i++) known[i] = cells[i] == Absent ? Absent : shown[i] == 1 ? Empty : -1;
            bool changed = true;
            var cons = new List<(List<int> u, int need)>();
            while (changed)
            {
                changed = false;
                // Contraintes : alvéoles vides connues → voisines inconnues et perles restantes à placer parmi elles
                cons.Clear();
                for (int i = 0; i < N; i++)
                {
                    if (known[i] != Empty) continue;
                    var u = new List<int>(); int need = Around(cells, i);
                    foreach (int j in Nbr[i]) { if (known[j] == -1) u.Add(j); else if (known[j] == Pearl) need--; }
                    if (u.Count > 0) cons.Add((u, need));
                }
                // Nombre total de perles
                var all = new List<int>(); int left = pearls;
                for (int i = 0; i < N; i++) { if (known[i] == -1) all.Add(i); else if (known[i] == Pearl) left--; }
                if (all.Count > 0) cons.Add((all, left));

                foreach (var (u, need) in cons)
                {
                    if (need == 0) foreach (int j in u) { if (known[j] == -1) { known[j] = Empty; changed = true; } }
                    else if (need == u.Count) foreach (int j in u) { if (known[j] == -1) { known[j] = Pearl; changed = true; } }
                }
                if (changed) continue;
                // Une contrainte incluse dans une autre : la différence porte la différence des comptes
                for (int a = 0; a < cons.Count && !changed; a++)
                    for (int b = 0; b < cons.Count && !changed; b++)
                    {
                        if (a == b) continue;
                        var A = cons[a]; var B = cons[b];
                        if (A.u.Count >= B.u.Count || !A.u.TrueForAll(B.u.Contains)) continue;
                        var diff = B.u.FindAll(x => !A.u.Contains(x));
                        int need = B.need - A.need;
                        if (need == 0) foreach (int j in diff) { known[j] = Empty; changed = true; }
                        else if (need == diff.Count) foreach (int j in diff) { known[j] = Pearl; changed = true; }
                    }
            }
            return known;
        }

        private static void Shuffle<T>(List<T> l, System.Random rng)
        {
            for (int i = l.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (l[i], l[j]) = (l[j], l[i]); }
        }
    }
}
