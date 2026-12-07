using KiriNoShima.Audio;
using KiriNoShima.Core;
using KiriNoShima.Interaction;
using KiriNoShima.Player;
using UnityEngine;

namespace KiriNoShima.Puzzles
{
    /// <summary>
    /// Coupelle de la fontaine (une des quatre, numérotées 一 二 三 四 de gauche à droite).
    /// Avec une orbe en main : la pose (et reprend celle qui s'y trouvait). Les mains vides : reprend l'orbe posée.
    /// </summary>
    public class OrbCup : MonoBehaviour, IInteractable
    {
        [SerializeField] private int index;
        [SerializeField] private Transform seat;
        [SerializeField] private FinalAltarPuzzle puzzle;

        private CodeOrb orb;

        public int Index => index;
        public CodeOrb Orb => orb;
        public Vector3 Seat => seat != null ? seat.position : transform.position + Vector3.up * 0.1f;

        public string Prompt => CodeOrb.Carried != null
            ? Loc.F(orb != null ? "prompt.cup.swap" : "prompt.cup.place", CodeOrb.Carried.Digit, index + 1)
            : Loc.F("prompt.cup.take", orb != null ? orb.Digit : 0);
        public bool CanInteract => puzzle != null && !puzzle.IsSolved && !puzzle.Busy && (CodeOrb.Carried != null || orb != null) && isActiveAndEnabled;

        public void Interact(PlayerInteractor interactor)
        {
            var carried = CodeOrb.Carried;
            if (carried != null)
            {
                if (orb != null) orb.PickUp();   // l'orbe déjà posée passe en main (Release vide la coupelle)
                Put(carried, instant: false);
            }
            else if (orb != null) orb.PickUp();
        }

        /// <summary>Pose une orbe dans la coupelle (chargement de partie, débogage, ou interaction).</summary>
        public void Put(CodeOrb o, bool instant)
        {
            if (o == null) return;
            if (o.Cup != null && o.Cup != this) o.Cup.Release(o);
            if (orb != null && orb != o) orb.GoHome(instant);
            orb = o;
            o.PlaceIn(this, instant);
            if (!instant) AudioManager.PlayAt(SynthAudio.Bell(660f + 70f * o.Digit, 1.2f), Seat, 0.35f, 0f);
            if (puzzle != null) puzzle.OnCupsChanged(!instant);
        }

        /// <summary>Appelé par l'orbe quand elle quitte la coupelle.</summary>
        public void Release(CodeOrb o)
        {
            if (orb != o) return;
            orb = null;
            if (puzzle != null) puzzle.OnCupsChanged(false);
        }
    }
}
