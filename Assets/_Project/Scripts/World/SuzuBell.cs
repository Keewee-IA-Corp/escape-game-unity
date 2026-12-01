using KiriNoShima.Core;
using KiriNoShima.Interaction;
using KiriNoShima.Player;
using KiriNoShima.Puzzles;
using UnityEngine;

namespace KiriNoShima.World
{
    /// <summary>
    /// Clochette (suzu) révélée par le coffret. La faire sonner déclenche le gong et l'arrivée de la barque.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class SuzuBell : MonoBehaviour, IInteractable
    {
        [SerializeField] private FinalAltarPuzzle altar;
        private AudioSource source;
        private bool rung;

        public string Prompt => "Faire sonner la clochette";
        public bool CanInteract => altar != null && altar.IsSolved && !rung && isActiveAndEnabled;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false; source.spatialBlend = 1f; source.maxDistance = 25f;
        }

        private void Start() => source.clip = KiriNoShima.Audio.SynthAudio.Bell(1320f, 2.5f);

        public void Interact(PlayerInteractor interactor) => Ring();

        public void Ring()
        {
            if (rung) return;
            rung = true;
            source.Play();
            EventBus.Publish(new BellRungEvent());
        }
    }
}
