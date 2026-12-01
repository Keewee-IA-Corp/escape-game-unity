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

        // Un vers par lanterne (même indice que l'identifiant) : clés fire.verse.0 à 4 de la table de localisation

        private int[] order;
        private int progress;

        protected override void Setup()
        {
            order = Codes.fireOrder;
            progress = 0;
            if (scroll != null)
            {
                var ord = order;
                scroll.SetDescription(() =>
                {
                    var poem = string.Join("\n", ord.Select((id, i) =>
                    {
                        string v = Loc.T("fire.verse." + id);
                        return (i == 0 ? Capitalize(v) : v) + (i == ord.Length - 1 ? "." : ",");
                    }));
                    return Loc.T("insp.scroll.intro") + "\n\n<i>" + poem + "</i>\n\n<size=80%>" + Loc.T("insp.scroll.motto") + "</size>";
                });
            }
        }

        private static string Capitalize(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);

        public void OnLanternLit(Lantern lantern)
        {
            if (IsSolved) return;
            if (lantern.Id != order[progress])
            {
                StartCoroutine(BlowOut());
                Fail("msg.fire.fail");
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
