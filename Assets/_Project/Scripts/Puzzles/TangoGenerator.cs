using System.Collections.Generic;

namespace KiriNoShima.Puzzles
{
    /// <summary>
    /// Grille « soleils et lunes » (tango) 6 × 6 — port de References/tango (grille.js + solveur.js).
    /// Règles : 3 soleils et 3 lunes par ligne et par colonne ; jamais 3 symboles identiques d'affilée ;
    /// « = » entre deux cases : même symbole ; « × » : symboles opposés.
    /// La grille générée n'a qu'une solution et se résout par la seule logique (aucune supposition).
    /// Cases : 0 vide, 1 soleil, 2 lune ; indice = ligne * 6 + colonne.
    /// Signes : triplets (case, direction 0 = droite / 1 = bas, type 0 = « = » / 1 = « × »).
    /// </summary>
    public static class TangoGenerator
    {
        public const int Size = 6, Count = 36, Empty = 0, Sun = 1, Moon = 2;
        public const int Right = 0, Down = 1, Equal = 0, Opposite = 1;
        const int Half = Size / 2, CandidateSigns = 12, MaxTries = 8;

        public struct Puzzle { public int[] givens, solution, signs; }

        public static Puzzle Generate(System.Random rng)
        {
            Puzzle p = default;
            for (int attempt = 0; attempt < MaxTries; attempt++)
            {
                var sol = new int[Count];
                Fill(sol, 0, rng);
                var (givens, signs) = MakePuzzle(sol, rng);
                p = new Puzzle { givens = givens, solution = sol, signs = signs };
                if (Conforms(p)) return p;
            }
            p.givens = (int[])p.solution.Clone();   // filet de sécurité : grille entièrement révélée
            return p;
        }

        public static int Opp(int v) => v == Sun ? Moon : Sun;

        // ------------------------------------------------------------------ solution complète

        static bool CanPlace(int[] g, int l, int c, int v)
        {
            int nl = 0, nc = 0;
            for (int i = 0; i < Size; i++) { if (g[l * Size + i] == v) nl++; if (g[i * Size + c] == v) nc++; }
            if (nl >= Half || nc >= Half) return false;
            if (c >= 2 && g[l * Size + c - 1] == v && g[l * Size + c - 2] == v) return false;
            if (l >= 2 && g[(l - 1) * Size + c] == v && g[(l - 2) * Size + c] == v) return false;
            return true;
        }

        static bool Fill(int[] g, int index, System.Random rng)
        {
            if (index == Count) return true;
            int l = index / Size, c = index % Size;
            int first = rng.Next(2) == 0 ? Sun : Moon;
            foreach (var v in new[] { first, Opp(first) })
                if (CanPlace(g, l, c, v))
                {
                    g[index] = v;
                    if (Fill(g, index + 1, rng)) return true;
                    g[index] = Empty;
                }
            return false;
        }

        // ------------------------------------------------------------------ fabrication de l'énigme

        static void Shuffle<T>(IList<T> a, System.Random rng)
        {
            for (int i = a.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (a[i], a[j]) = (a[j], a[i]); }
        }

        static (int[] givens, int[] signs) MakePuzzle(int[] sol, System.Random rng)
        {
            var givens = (int[])sol.Clone();
            // Signes candidats entre cases voisines, cohérents avec la solution
            var pairs = new List<(int cell, int dir)>();
            for (int l = 0; l < Size; l++)
                for (int c = 0; c < Size; c++)
                {
                    if (c < Size - 1) pairs.Add((l * Size + c, Right));
                    if (l < Size - 1) pairs.Add((l * Size + c, Down));
                }
            Shuffle(pairs, rng);
            var signs = new List<int>();
            for (int k = 0; k < CandidateSigns && k < pairs.Count; k++)
            {
                var (cell, dir) = pairs[k];
                int other = cell + (dir == Right ? 1 : Size);
                signs.Add(cell); signs.Add(dir); signs.Add(sol[cell] == sol[other] ? Equal : Opposite);
            }
            // On retire les cases de départ puis les signes, tant que la grille reste résoluble par la logique
            var order = new List<int>(); for (int i = 0; i < Count; i++) order.Add(i);
            Shuffle(order, rng);
            foreach (var i in order)
            {
                if (Filled(givens) <= 1) break;
                int v = givens[i]; givens[i] = Empty;
                if (!SolveLogically(givens, signs.ToArray(), out _)) givens[i] = v;
            }
            var signOrder = new List<int>(); for (int s = 0; s < signs.Count / 3; s++) signOrder.Add(s);
            Shuffle(signOrder, rng);
            var removed = new HashSet<int>();
            foreach (var s in signOrder)
            {
                if (signs.Count / 3 - removed.Count <= 1) break;
                removed.Add(s);
                if (!SolveLogically(givens, Without(signs, removed), out _)) removed.Remove(s);
            }
            return (givens, Without(signs, removed));
        }

        static int[] Without(List<int> signs, HashSet<int> removed)
        {
            var r = new List<int>();
            for (int s = 0; s < signs.Count / 3; s++) if (!removed.Contains(s)) { r.Add(signs[s * 3]); r.Add(signs[s * 3 + 1]); r.Add(signs[s * 3 + 2]); }
            return r.ToArray();
        }

        static int Filled(int[] g) { int n = 0; foreach (var v in g) if (v != Empty) n++; return n; }

        static bool Conforms(Puzzle p)
        {
            if (!SolveLogically(p.givens, p.signs, out var g)) return false;
            for (int i = 0; i < Count; i++) if (g[i] != p.solution[i]) return false;
            return CountSolutions(p.givens, p.signs, 2) == 1 && Filled(p.givens) >= 1 && p.signs.Length >= 3;
        }

        // ------------------------------------------------------------------ liens et lignes

        /// <summary>Lien entre (cellule) et sa voisine de droite / du dessous : -1 aucun, sinon Equal / Opposite.</summary>
        public static int[,] Links(int[] signs)
        {
            var links = new int[Count, 2];
            for (int i = 0; i < Count; i++) { links[i, 0] = -1; links[i, 1] = -1; }
            for (int s = 0; s + 2 < signs.Length; s += 3) links[signs[s], signs[s + 1]] = signs[s + 2];
            return links;
        }

        // 12 lignes : 6 rangées puis 6 colonnes ; liens entre cases consécutives
        static List<(int[] cells, int[] links)> Lines(int[,] links)
        {
            var lines = new List<(int[], int[])>();
            for (int l = 0; l < Size; l++)
            {
                var cells = new int[Size]; var lk = new int[Size - 1];
                for (int c = 0; c < Size; c++) { cells[c] = l * Size + c; if (c < Size - 1) lk[c] = links[l * Size + c, Right]; }
                lines.Add((cells, lk));
            }
            for (int c = 0; c < Size; c++)
            {
                var cells = new int[Size]; var lk = new int[Size - 1];
                for (int l = 0; l < Size; l++) { cells[l] = l * Size + c; if (l < Size - 1) lk[l] = links[l * Size + c, Down]; }
                lines.Add((cells, lk));
            }
            return lines;
        }

        // ------------------------------------------------------------------ solveur logique (solveur.js)

        /// <summary>Une déduction certaine dans une ligne : (case, valeur) ou (-1, 0).</summary>
        static (int cell, int value) DeduceLine(int[] g, int[] cells, int[] lk)
        {
            int n = cells.Length;
            var v = new int[n]; for (int k = 0; k < n; k++) v[k] = g[cells[k]];
            int i;
            // Signes dont une case est connue
            for (i = 0; i < n - 1; i++)
            {
                if (lk[i] < 0) continue;
                bool same = lk[i] == Equal;
                if (v[i] != Empty && v[i + 1] == Empty) return (cells[i + 1], same ? v[i] : Opp(v[i]));
                if (v[i] == Empty && v[i + 1] != Empty) return (cells[i], same ? v[i + 1] : Opp(v[i + 1]));
            }
            // Paire X X : les cases qui l'encadrent portent l'autre symbole
            for (i = 0; i < n - 1; i++)
            {
                if (v[i] == Empty || v[i] != v[i + 1]) continue;
                if (i - 1 >= 0 && v[i - 1] == Empty) return (cells[i - 1], Opp(v[i]));
                if (i + 2 < n && v[i + 2] == Empty) return (cells[i + 2], Opp(v[i]));
            }
            // Sandwich X _ X
            for (i = 0; i < n - 2; i++)
                if (v[i] != Empty && v[i] == v[i + 2] && v[i + 1] == Empty) return (cells[i + 1], Opp(v[i]));
            // Paire « = » vide qui touche un symbole
            for (i = 0; i < n - 1; i++)
            {
                if (lk[i] != Equal || v[i] != Empty || v[i + 1] != Empty) continue;
                if (i - 1 >= 0 && v[i - 1] != Empty) return (cells[i], Opp(v[i - 1]));
                if (i + 2 < n && v[i + 2] != Empty) return (cells[i + 1], Opp(v[i + 2]));
            }
            // Comptage (paires « × » : un de chaque ; paires « = » : deux identiques ; cases seules)
            var groups = new List<(int type, int start)>();   // type : -1 seule, Equal, Opposite
            i = 0;
            while (i < n)
            {
                if (v[i] != Empty) i++;
                else if (i + 1 < n && v[i + 1] == Empty && lk[i] >= 0) { groups.Add((lk[i], i)); i += 2; }
                else { groups.Add((-1, i)); i++; }
            }
            int opposites = 0; foreach (var gr in groups) if (gr.type == Opposite) opposites++;
            foreach (var sym in new[] { Sun, Moon })
            {
                int known = 0; for (i = 0; i < n; i++) if (v[i] == sym) known++;
                int min = known + opposites;
                foreach (var gr in groups)
                {
                    if (gr.type == Opposite) continue;
                    if (gr.type == -1 && min >= Half) return (cells[gr.start], Opp(sym));
                    if (gr.type == Equal && min + 2 > Half) return (cells[gr.start], Opp(sym));
                }
            }
            return (-1, 0);
        }

        /// <summary>Vrai si la case remplie (index) ne viole aucune règle avec les cases remplies autour.</summary>
        public static bool CellOk(int[] g, int[,] links, int index)
        {
            int l = index / Size, c = index % Size, v = g[index];
            if (v == Empty) return true;
            int nl = 0, nc = 0;
            for (int i = 0; i < Size; i++) { if (g[l * Size + i] == v) nl++; if (g[i * Size + c] == v) nc++; }
            if (nl > Half || nc > Half) return false;
            for (int d = -2; d <= 0; d++)
            {
                int c0 = c + d;
                if (c0 >= 0 && c0 + 2 < Size && g[l * Size + c0] == v && g[l * Size + c0 + 1] == v && g[l * Size + c0 + 2] == v) return false;
                int l0 = l + d;
                if (l0 >= 0 && l0 + 2 < Size && g[l0 * Size + c] == v && g[(l0 + 1) * Size + c] == v && g[(l0 + 2) * Size + c] == v) return false;
            }
            if (c + 1 < Size && !SignOk(links[index, Right], v, g[index + 1])) return false;
            if (l + 1 < Size && !SignOk(links[index, Down], v, g[index + Size])) return false;
            if (c > 0 && !SignOk(links[index - 1, Right], v, g[index - 1])) return false;
            if (l > 0 && !SignOk(links[index - Size, Down], v, g[index - Size])) return false;
            return true;
        }

        static bool SignOk(int type, int a, int b) => type < 0 || a == Empty || b == Empty || (type == Equal ? a == b : a != b);

        public static bool SolveLogically(int[] start, int[] signs, out int[] g)
        {
            var links = Links(signs);
            var lines = Lines(links);
            g = (int[])start.Clone();
            while (true)
            {
                (int cell, int value) d = (-1, 0);
                foreach (var (cells, lk) in lines) { d = DeduceLine(g, cells, lk); if (d.cell >= 0) break; }
                if (d.cell < 0) break;
                g[d.cell] = d.value;
                if (!CellOk(g, links, d.cell)) return false;
            }
            for (int i = 0; i < Count; i++) if (g[i] == Empty || !CellOk(g, links, i)) return false;
            return true;
        }

        public static int CountSolutions(int[] start, int[] signs, int limit)
        {
            var links = Links(signs);
            var g = (int[])start.Clone();
            int total = 0;
            void Explore(int index)
            {
                if (total >= limit) return;
                if (index == Count) { total++; return; }
                if (g[index] != Empty) { if (CellOk(g, links, index)) Explore(index + 1); return; }
                foreach (var v in new[] { Sun, Moon })
                {
                    g[index] = v;
                    if (CellOk(g, links, index)) Explore(index + 1);
                    g[index] = Empty;
                    if (total >= limit) return;
                }
            }
            Explore(0);
            return total;
        }

        // ------------------------------------------------------------------ aide au joueur

        /// <summary>Cases en conflit dans une grille en cours (pour les afficher en rouge).</summary>
        public static bool[] Conflicts(int[] g, int[] signs)
        {
            var links = Links(signs);
            var bad = new bool[Count];
            for (int i = 0; i < Count; i++) if (g[i] != Empty && !CellOk(g, links, i)) bad[i] = true;
            return bad;
        }

        /// <summary>Grille complète et sans conflit (donc la solution, unique).</summary>
        public static bool IsComplete(int[] g, int[] signs)
        {
            var links = Links(signs);
            for (int i = 0; i < Count; i++) if (g[i] == Empty || !CellOk(g, links, i)) return false;
            return true;
        }
    }
}
