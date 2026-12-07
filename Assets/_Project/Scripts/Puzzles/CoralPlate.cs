using KiriNoShima.Core;
using KiriNoShima.Interaction;
using KiriNoShima.Player;
using UnityEngine;

namespace KiriNoShima.Puzzles
{
    /// <summary>La plaque de corail sous le ponton : viser + [E] (ou cliquer) ouvre la vue rapprochée de <see cref="CoralPuzzle"/>.</summary>
    public class CoralPlate : MonoBehaviour, IInteractable
    {
        [SerializeField] private CoralPuzzle puzzle;
        public string Prompt => Loc.T("prompt.coral");
        public bool CanInteract => puzzle != null && puzzle.CanEnter && isActiveAndEnabled;
        public void Interact(PlayerInteractor interactor) => puzzle.Enter();
    }
}
