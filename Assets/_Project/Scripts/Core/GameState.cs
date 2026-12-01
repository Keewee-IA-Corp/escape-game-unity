using System;
using System.Linq;
using KiriNoShima.Puzzles;
using UnityEngine;

namespace KiriNoShima.Core
{
    /// <summary>
    /// État de la partie, sérialisable en JSON (sauvegardé dans PlayerPrefs par <see cref="SaveSystem"/>).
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
        /// <summary>Coffret de l'autel ouvert (énigme finale résolue).</summary>
        public bool altarOpened;
        /// <summary>Indices découverts (clés « clue.* »), dans l'ordre de découverte : affichés dans le carnet.</summary>
        public System.Collections.Generic.List<string> clues = new System.Collections.Generic.List<string>();
        /// <summary>Dernier niveau d'indice donné par zone (Eau, Feu, Vent, Terre, Autel, Barque).</summary>
        public int[] hintLevels = new int[6];
        /// <summary>Partie en mode Défi (30 minutes).</summary>
        public bool challenge;

        public int SolvedCount => solved.Count(s => s);
        public bool IsSolved(Element e) => solved[(int)e];
    }
}
