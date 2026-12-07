using KiriNoShima.Core;
using KiriNoShima.Interaction;
using KiriNoShima.Player;
using UnityEngine;

namespace KiriNoShima.World
{
    /// <summary>Amarre qui pend du ponton jusque sous l'eau : [E] pour remonter à la surface sans finir le corail.</summary>
    public class SurfaceRope : MonoBehaviour, IInteractable
    {
        public string Prompt => Loc.T("prompt.rope.surface");
        public bool CanInteract => UnderwaterDive.Active && UnderwaterDive.Instance != null && !UnderwaterDive.Instance.Busy && isActiveAndEnabled;
        public void Interact(PlayerInteractor interactor)
        {
            EventBus.Publish(new ShowMessageEvent("msg.water.surface"));
            UnderwaterDive.Instance.Surface();
        }
    }
}
