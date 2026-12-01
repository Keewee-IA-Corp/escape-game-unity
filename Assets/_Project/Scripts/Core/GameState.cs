using System;
using System.Linq;
using KiriNoShima.Puzzles;
using UnityEngine;

namespace KiriNoShima.Core
{
    /// <summary>
    /// État de la partie, sérialisable en JSON (sauvegarde dans PlayerPrefs en phase 8).
    /// </summary>
    [Serializable]
    public class GameState
    {
        public bool[] solved = new bool[4];
        public float playTime;
        public int hintsUsed;
        /// <summary>Marge du brouillard au-delà du rivage (m) ; négatif = valeur de départ.</summary>
        public float fogMargin = -1f;
        public Vector3 safePoint;
        public float safeYaw;
        public bool hasSafePoint;
        public bool doorOpened;
        /// <summary>Codes des énigmes de cette partie (fixes ou tirés au hasard).</summary>
        public PuzzleCodes codes;

        public int SolvedCount => solved.Count(s => s);
        public bool IsSolved(Element e) => solved[(int)e];
    }
}
