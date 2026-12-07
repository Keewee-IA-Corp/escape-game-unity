using KiriNoShima.Core;
using System.Collections;
using KiriNoShima.Interaction;
using KiriNoShima.Player;
using UnityEngine;

namespace KiriNoShima.Puzzles
{
    /// <summary>
    /// Bloc de pierre pivotant de la porte de la grotte de la Terre (<see cref="CaveDoor"/>). Sa face avant porte un fragment de ligne gravée ;
    /// chaque interaction la fait tourner d'un quart de tour. Bonne position : <see cref="Quarter"/> == 0.
    /// </summary>
    public class EarthBlock : MonoBehaviour, IInteractable
    {
        [SerializeField] private int index;
        [SerializeField] private Transform engraving;
        [SerializeField] private CaveDoor door;

        private Coroutine anim;

        public int Index => index;
        public int Quarter { get; private set; }
        public string Prompt => Loc.T("prompt.turn_stone");
        public bool CanInteract => door != null && !door.IsOpen && anim == null && isActiveAndEnabled;

        public void Interact(PlayerInteractor interactor)
        {
            Quarter = (Quarter + 1) % 4;
            anim = StartCoroutine(Rotate());
            KiriNoShima.Audio.AudioManager.PlayAt(KiriNoShima.Audio.SynthAudio.StoneGrind(), transform.position, 0.8f, 0.08f);
            var lib = KiriNoShima.Audio.AudioManager.Instance != null ? KiriNoShima.Audio.AudioManager.Instance.Library : null;
            if (lib != null) KiriNoShima.Audio.AudioManager.PlayAt(KiriNoShima.Audio.AudioLibrary.Pick(lib.stone), transform.position, 0.35f, 0.1f);
            door.OnBlockTurned(this);
        }

        public void SetQuarter(int q, bool instant)
        {
            Quarter = ((q % 4) + 4) % 4;
            if (anim != null) { StopCoroutine(anim); anim = null; }
            if (instant || !isActiveAndEnabled) engraving.localRotation = Target();
            else anim = StartCoroutine(Rotate());
        }

        private Quaternion Target() => Quaternion.Euler(0, 0, -90f * Quarter);

        private IEnumerator Rotate()
        {
            var from = engraving.localRotation; var to = Target();
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.35f)
            {
                engraving.localRotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0, 1, t));
                yield return null;
            }
            engraving.localRotation = to;
            anim = null;
        }
    }
}
