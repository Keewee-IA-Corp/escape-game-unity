using System.Collections;
using System.Collections.Generic;
using KiriNoShima.Core;
using KiriNoShima.Interaction;
using KiriNoShima.Player;
using UnityEngine;

namespace KiriNoShima.World
{
    /// <summary>
    /// Porte principale de la maison : deux panneaux de shōji coulissants, fermés par quatre sceaux.
    /// Elle compte les sceaux brisés (<see cref="SealBrokenEvent"/>) ; quand les quatre le sont, elle
    /// l'annonce (<see cref="AllSealsBrokenEvent"/>) et peut être ouverte par le joueur.
    /// </summary>
    public class MainDoor : MonoBehaviour, IInteractable
    {
        [SerializeField] private Transform leftPanel;
        [SerializeField] private Transform rightPanel;
        [SerializeField] private float slideDistance = 1.2f;
        [SerializeField] private float openDuration = 1.6f;
        [SerializeField] private Collider blocker;
        [SerializeField] private DoorSeal[] seals;

        private readonly HashSet<Element> broken = new HashSet<Element>();
        private Vector3 leftClosed, rightClosed;
        private bool open, moving;

        public bool IsOpen => open;
        public bool IsUnsealed => broken.Count >= 4;
        public string Prompt => "Ouvrir";
        public bool CanInteract => !open && !moving;

        private void Awake()
        {
            leftClosed = leftPanel.localPosition;
            rightClosed = rightPanel.localPosition;
        }

        private void Start()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            foreach (var e in ElementInfo.All) if (gm.IsSolved(e)) broken.Add(e);
            if (gm.State.doorOpened && IsUnsealed) SetOpen(true, instant: true);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<SealBrokenEvent>(OnSealBroken);
            EventBus.Subscribe<RuneResetEvent>(OnRuneReset);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<SealBrokenEvent>(OnSealBroken);
            EventBus.Unsubscribe<RuneResetEvent>(OnRuneReset);
        }

        public void Interact(PlayerInteractor interactor)
        {
            int left = 4 - broken.Count;
            if (left > 0)
            {
                string s = left == 4 ? "Quatre sceaux scellent la porte. Il faudra réveiller les pierres runiques."
                         : left == 1 ? "Il reste un sceau sur la porte."
                         : $"Il reste {left} sceaux sur la porte.";
                EventBus.Publish(new ShowMessageEvent(s));
                return;
            }
            SetOpen(true, instant: false);
        }

        private void OnSealBroken(SealBrokenEvent e)
        {
            if (!broken.Add(e.Element)) return;
            if (IsUnsealed)
            {
                EventBus.Publish(new AllSealsBrokenEvent());
                EventBus.Publish(new ShowMessageEvent("Le dernier sceau se brise. La porte de la maison peut s'ouvrir.", 4.5f));
            }
        }

        private void OnRuneReset(RuneResetEvent e)
        {
            broken.Remove(e.Element);
            foreach (var s in seals) if (s != null && s.Element == e.Element) s.Restore();
            if (open) SetOpen(false, instant: true);
        }

        /// <summary>Ouvre (ou referme) les panneaux. Utilisé aussi par le menu de débogage.</summary>
        public void SetOpen(bool value, bool instant)
        {
            StopAllCoroutines();
            if (instant)
            {
                leftPanel.localPosition = leftClosed + (value ? Vector3.left * slideDistance : Vector3.zero);
                rightPanel.localPosition = rightClosed + (value ? Vector3.right * slideDistance : Vector3.zero);
                Finish(value);
            }
            else StartCoroutine(Slide(value));
        }

        private IEnumerator Slide(bool value)
        {
            moving = true;
            Vector3 l0 = leftPanel.localPosition, r0 = rightPanel.localPosition;
            Vector3 l1 = leftClosed + (value ? Vector3.left * slideDistance : Vector3.zero);
            Vector3 r1 = rightClosed + (value ? Vector3.right * slideDistance : Vector3.zero);
            for (float t = 0; t < 1f; t += Time.deltaTime / openDuration)
            {
                float k = Mathf.SmoothStep(0, 1, t);
                leftPanel.localPosition = Vector3.Lerp(l0, l1, k);
                rightPanel.localPosition = Vector3.Lerp(r0, r1, k);
                yield return null;
            }
            leftPanel.localPosition = l1; rightPanel.localPosition = r1;
            moving = false;
            Finish(value);
        }

        private void Finish(bool value)
        {
            open = value;
            if (blocker != null) blocker.enabled = !value;
            if (GameManager.Instance != null) GameManager.Instance.State.doorOpened = value;
            if (value) EventBus.Publish(new DoorOpenedEvent());
        }
    }
}
