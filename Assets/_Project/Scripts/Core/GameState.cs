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
        /// <summary>Runes actives (éveillées). La porte, les sceaux et le brouillard en dépendent.</summary>
        public bool[] solved = new bool[4];
        /// <summary>Énigmes résolues : le chiffre du code est acquis, même si l'ours éteint la rune.</summary>
        public bool[] codeFound = new bool[4];
        /// <summary>Runes actives dans l'ordre d'activation (indices d'éléments) : l'ours éteint la dernière.</summary>
        public System.Collections.Generic.List<int> awakeOrder = new System.Collections.Generic.List<int>();
        /// <summary>Temps de jeu (playTime) auquel chaque rune a été activée.</summary>
        public float[] awakeTime = new float[4];
        /// <summary>Ours : temps de jeu actif écoulé depuis son dernier réveil (s).</summary>
        public float bearTimer;
        /// <summary>Ours : l'avertissement du premier réveil a été donné.</summary>
        public bool bearWarned;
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
        public bool altarOpened;          // énigme finale résolue (code des orbes validé sur la fontaine)
        public bool chestOpened;          // coffre ouvert (grille soleils/lunes résolue)
        public int[] tangoEntries;        // grille du joueur (36 cases)
        public int[] orbSlots;            // orbes posées sur la fontaine (4 coupelles : 0 vide, sinon chiffre 1 à 9)
        /// <summary>Indices découverts (clés « clue.* »), dans l'ordre de découverte : affichés dans le carnet.</summary>
        public System.Collections.Generic.List<string> clues = new System.Collections.Generic.List<string>();
        /// <summary>Dernier niveau d'indice donné par zone (Eau, Feu, Vent, Terre, Autel, Barque).</summary>
        public int[] hintLevels = new int[6];
        /// <summary>Sudoku de la Terre : chiffres gravés par le joueur (81 cases, 0 = vide).</summary>
        public int[] sudokuEntries;
        /// <summary>Porte de pierre de la grotte de la Terre ouverte (énigme des quatre blocs résolue).</summary>
        public bool caveDoorOpen;
        /// <summary>Épreuve de l'Eau : les vasques sont partagées 4 et 4 (la tornade emmène le joueur sous l'eau).</summary>
        public bool waterBasinsDone;
        /// <summary>Corail de l'Eau : état des alvéoles trouvées par le joueur (0 cachée, 1 perle marquée, 2 vide dévoilée).</summary>
        public int[] coralMarks;
        public int coralMistakes;
        /// <summary>Partie en mode Défi (30 minutes).</summary>
        public bool challenge;

        public int SolvedCount => solved.Count(s => s);
        public bool IsSolved(Element e) => solved[(int)e];
        public bool HasCode(Element e) => codeFound != null && codeFound[(int)e];
    }
}
