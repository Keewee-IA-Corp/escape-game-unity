using KiriNoShima.Core;
using System.Collections;
using KiriNoShima.Interaction;
using KiriNoShima.Player;
using TMPro;
using UnityEngine;

namespace KiriNoShima.Puzzles
{
    /// <summary>
    /// Roue chiffrée du coffret de l'autel : chaque interaction la fait tourner d'un cran (0 → 9 → 0).
    /// Le chiffre visible est affiché en TextMeshPro sur la face avant du tambour.
    /// </summary>
    public class AltarWheel : MonoBehaviour, IInteractable
    {
        [SerializeField] private int index;
        [SerializeField] private Transform drum;
        [SerializeField] private TextMeshPro digitText;
        [SerializeField] private FinalAltarPuzzle puzzle;

        private Coroutine anim;

        public int Index => index;
        public int Value { get; private set; }
        public string Prompt => Loc.T("prompt.turn_wheel");
        public bool CanInteract => puzzle != null && !puzzle.IsSolved && anim == null && isActiveAndEnabled;

        private void Awake() => Show();

        public void Interact(PlayerInteractor interactor)
        {
            anim = StartCoroutine(Turn());
        }

        public void SetValue(int v)
        {
            Value = ((v % 10) + 10) % 10;
            Show();
        }

        private IEnumerator Turn()
        {
            // Le tambour bascule d'un dixième de tour ; le chiffre change à mi-course
            var start = drum.localRotation;
            bool changed = false;   // un seul cran par tour (le chiffre change à mi-course)
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.25f)
            {
                drum.localRotation = start * Quaternion.Euler(36f * Mathf.SmoothStep(0, 1, t), 0, 0);
                if (!changed && t > 0.5f) { changed = true; Value = (Value + 1) % 10; Show(); }
                yield return null;
            }
            if (!changed) { Value = (Value + 1) % 10; Show(); }
            drum.localRotation = start;
            anim = null;
            puzzle.OnWheelTurned(this);
        }

        private void Show()
        {
            if (digitText != null) digitText.text = Value.ToString();
        }
    }
}
