using KiriNoShima.Core;
using KiriNoShima.Interaction;
using KiriNoShima.Player;
using UnityEngine;

namespace KiriNoShima.Puzzles
{
    /// <summary>
    /// Bambou de la source, au-dessus de la grande vasque : remet l'énigme de l'Eau à son départ
    /// (les petites vasques se vident, la grande se remplit).
    /// </summary>
    public class WaterSpring : MonoBehaviour, IInteractable
    {
        [SerializeField] private WaterPuzzle puzzle;
        [Tooltip("Bout du bambou, d'où coule la source.")]
        [SerializeField] private Transform mouth;

        public Vector3 Mouth => mouth != null ? mouth.position : transform.position;
        public string Prompt => Loc.T("prompt.water.spring");
        public bool CanInteract => puzzle != null && !puzzle.BasinsDone && !puzzle.Busy && isActiveAndEnabled;
        public void Interact(PlayerInteractor interactor) => puzzle.OnSpring();
    }
}
