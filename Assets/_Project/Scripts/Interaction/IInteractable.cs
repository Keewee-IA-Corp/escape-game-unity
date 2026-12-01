using KiriNoShima.Player;

namespace KiriNoShima.Interaction
{
    /// <summary>
    /// Objet avec lequel le joueur peut interagir en le visant (raycast depuis le centre de l'écran).
    /// </summary>
    public interface IInteractable
    {
        /// <summary>Verbe affiché dans l'invite, sans la touche : « Examiner », « Allumer »…</summary>
        string Prompt { get; }

        /// <summary>Faux si l'objet est momentanément inactif (l'invite n'apparaît pas).</summary>
        bool CanInteract { get; }

        void Interact(PlayerInteractor interactor);
    }
}
