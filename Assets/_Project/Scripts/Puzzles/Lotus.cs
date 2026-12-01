using KiriNoShima.Core;
using System.Collections;
using KiriNoShima.Interaction;
using KiriNoShima.Player;
using UnityEngine;

namespace KiriNoShima.Puzzles
{
    /// <summary>
    /// Lotus flottant de l'énigme de l'Eau : fermé (bouton) ou ouvert (fleur épanouie).
    /// Le joueur l'ouvre ; l'énigme décide si c'était le bon.
    /// </summary>
    public class Lotus : MonoBehaviour, IInteractable
    {
        [SerializeField] private int index;
        [SerializeField] private Transform bud;
        [SerializeField] private Transform flower;
        [SerializeField] private WaterPuzzle puzzle;

        private Vector3 budScale, flowerScale;
        private Coroutine anim;

        public int Index => index;
        public bool IsOpen { get; private set; }
        public string Prompt => Loc.T("prompt.open_lotus");
        public bool CanInteract => !IsOpen && puzzle != null && !puzzle.IsSolved && isActiveAndEnabled;

        private void Awake()
        {
            budScale = bud.localScale;
            flowerScale = flower.localScale;
            flower.localScale = Vector3.zero;
            flower.gameObject.SetActive(false);
        }

        public void Interact(PlayerInteractor interactor)
        {
            SetOpen(true, instant: false);
            KiriNoShima.Audio.AudioManager.PlayAt(KiriNoShima.Audio.SynthAudio.WaterPlop(), transform.position, 0.7f, 0.1f);
            puzzle.OnLotusOpened(this);
        }

        public void SetOpen(bool open, bool instant)
        {
            IsOpen = open;
            if (anim != null) StopCoroutine(anim);
            if (instant || !isActiveAndEnabled)
            {
                bud.localScale = open ? Vector3.zero : budScale;
                flower.localScale = open ? flowerScale : Vector3.zero;
                flower.gameObject.SetActive(open);
                bud.gameObject.SetActive(!open);
            }
            else anim = StartCoroutine(Animate(open));
        }

        private IEnumerator Animate(bool open)
        {
            flower.gameObject.SetActive(true); bud.gameObject.SetActive(true);
            Vector3 b0 = bud.localScale, f0 = flower.localScale;
            Vector3 b1 = open ? Vector3.zero : budScale, f1 = open ? flowerScale : Vector3.zero;
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.7f)
            {
                float k = Mathf.SmoothStep(0, 1, t);
                bud.localScale = Vector3.Lerp(b0, b1, k);
                flower.localScale = Vector3.Lerp(f0, f1, k);
                flower.localRotation = Quaternion.Euler(0, k * 40f, 0);
                yield return null;
            }
            bud.localScale = b1; flower.localScale = f1;
            flower.gameObject.SetActive(open); bud.gameObject.SetActive(!open);
            anim = null;
        }
    }
}
