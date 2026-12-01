using KiriNoShima.Core;
using KiriNoShima.Player;
using UnityEngine;
using UnityEngine.Events;

namespace KiriNoShima.Interaction
{
    /// <summary>
    /// Interaction générique configurable dans l'inspecteur : un verbe, un message optionnel
    /// et un UnityEvent. Sert aux objets simples (porte scellée, rune éteinte…) ; les énigmes
    /// fourniront leurs propres composants.
    /// </summary>
    public class Interactable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string verb = "prompt.examine";
        [TextArea(2, 4)]
        [SerializeField] private string message;
        [SerializeField] private bool interactable = true;
        [SerializeField] private UnityEvent onInteract = new UnityEvent();

        public string Prompt => Loc.T(verb);
        public bool CanInteract => interactable && isActiveAndEnabled;
        public UnityEvent OnInteract => onInteract;

        public void SetInteractable(bool value) => interactable = value;

        public void Configure(string newVerb, string newMessage)
        {
            verb = newVerb;
            message = newMessage;
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (!string.IsNullOrEmpty(message)) EventBus.Publish(new ShowMessageEvent(message));
            onInteract.Invoke();
        }
    }
}
