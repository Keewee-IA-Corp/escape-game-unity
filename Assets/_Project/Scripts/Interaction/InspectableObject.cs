using KiriNoShima.Core;
using KiriNoShima.Player;
using UnityEngine;

namespace KiriNoShima.Interaction
{
    /// <summary>
    /// Objet que l'on peut examiner en vue rapprochée et faire pivoter (rouleau, plaque, estampe…).
    /// L'examen lui-même est géré par <see cref="InspectionController"/> (sur la caméra du joueur).
    /// </summary>
    public class InspectableObject : MonoBehaviour, IInteractable
    {
        [SerializeField] private string verb = "prompt.examine";
        [SerializeField] private string title = "Objet";
        [TextArea(3, 10)]
        [SerializeField] private string description;
        [Tooltip("Taille apparente visée pendant l'examen (plus grande dimension, en mètres).")]
        [SerializeField] private float viewSize = 0.45f;
        [Tooltip("Rotation locale de départ pendant l'examen (ex. pour présenter la face gravée).")]
        [SerializeField] private Vector3 viewEuler = Vector3.zero;

        public string Prompt => Loc.T(verb);
        public bool CanInteract => isActiveAndEnabled && !InspectionController.IsInspecting;
        public string Title => Loc.T(title);
        /// <summary>Clé (ou texte) du titre, non traduite : sert au carnet pour reconnaître l'objet.</summary>
        public string TitleKey => title;
        public string Description => describe != null ? describe() : Loc.T(description);
        private System.Func<string> describe;
        public float ViewSize => viewSize;
        public Quaternion ViewRotation => Quaternion.Euler(viewEuler);

        /// <summary>Déclenché à la fin de l'examen (les énigmes peuvent s'en servir).</summary>
        public event System.Action<InspectableObject> Inspected;

        public void Configure(string newTitle, string newDescription, float size, Vector3 euler)
        {
            title = newTitle; description = newDescription; viewSize = size; viewEuler = euler;
        }

        public void SetDescription(string newDescription) { description = newDescription; describe = null; }

        /// <summary>Description calculée à l'affichage (texte traduit, avec des valeurs de la partie).</summary>
        public void SetDescription(System.Func<string> compute) => describe = compute;

        public void Interact(PlayerInteractor interactor)
        {
            var inspector = interactor.GetComponent<InspectionController>();
            if (inspector != null) inspector.Begin(this);
        }

        internal void NotifyInspected() => Inspected?.Invoke(this);
    }
}
