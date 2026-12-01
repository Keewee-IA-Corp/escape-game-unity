using System.Collections;
using System.Linq;
using KiriNoShima.Core;
using KiriNoShima.Interaction;
using UnityEngine;

namespace KiriNoShima.Puzzles
{
    /// <summary>
    /// Rune du Feu 火 — lanternes du chemin.
    /// Le rouleau (makimono) accroché au cerisier porte un poème : chaque vers désigne une lanterne
    /// par un détail visible. Il faut allumer les cinq lanternes dans l'ordre des vers.
    /// Une erreur : un souffle de vent éteint toutes les lanternes.
    /// </summary>
    public class FirePuzzle : PuzzleBase
    {
        /// <summary>Lanternes par identifiant : 0 mousse, 1 eau, 2 cerisier, 3 penchée, 4 grand arbre.</summary>
        [SerializeField] private Lantern[] lanterns = new Lantern[5];
        [SerializeField] private InspectableObject scroll;

        // Un vers par lanterne (même indice que l'identifiant)
        private static readonly string[] Verses =
        {
            "sous son manteau de mousse, la vieille pierre veille,",
            "là où l'eau du lac vient effleurer la rive,",
            "sous la pluie de fleurs roses qui ne tombe jamais,",
            "la lanterne qui penche salue le vent qui passe,",
            "au pied du grand arbre, l'ombre attend sa flamme.",
        };

        private int[] order;
        private int progress;

        protected override void Setup()
        {
            order = Codes.fireOrder;
            progress = 0;
            if (scroll != null)
            {
                var poem = string.Join("\n", order.Select((id, i) => (i == 0 ? Capitalize(Verses[id]) : Verses[id]).TrimEnd(',', '.') + (i == order.Length - 1 ? "." : ",")));
                scroll.SetDescription("Un poème calligraphié à l'encre, signé d'un cercle rouge :\n\n<i>" + poem + "</i>\n\n<size=80%>« Que chaque flamme s'éveille à son tour. »</size>");
            }
        }

        private static string Capitalize(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);

        public void OnLanternLit(Lantern lantern)
        {
            if (IsSolved) return;
            if (lantern.Id != order[progress])
            {
                StartCoroutine(BlowOut());
                Fail("Un souffle de vent traverse l'île… toutes les lanternes s'éteignent.");
                progress = 0;
                return;
            }
            progress++;
            Progress();
            if (progress >= order.Length) Solve();
        }

        private IEnumerator BlowOut()
        {
            yield return new WaitForSeconds(0.6f);
            foreach (var l in lanterns) if (l.IsLit) l.SetLit(false, puff: true);
        }

        public override void ResetPuzzle()
        {
            StopAllCoroutines();
            progress = 0;
            foreach (var l in lanterns) l.SetLit(false, puff: false);
        }

        protected override void ShowSolved(bool instant)
        {
            foreach (var l in lanterns) l.SetLit(true, puff: false);
        }
    }
}
