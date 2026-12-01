using System.Collections;
using KiriNoShima.Core;
using TMPro;
using UnityEngine;

namespace KiriNoShima.World
{
    /// <summary>
    /// Sceau (ofuda, talisman de papier) collé sur la porte principale. Il se brise quand le faisceau
    /// de sa rune arrive (<see cref="SealBrokenEvent"/>) : éclat, gerbe d'étincelles, le papier se consume.
    /// </summary>
    public class DoorSeal : MonoBehaviour
    {
        [SerializeField] private Element element;
        [SerializeField] private TextMeshPro kanji;
        [SerializeField] private Transform paper;
        [SerializeField] private ParticleSystem burst;

        private Material kanjiMat;
        private Vector3 paperScale, paperPos;
        private Quaternion paperRot;
        private bool broken;

        public Element Element => element;
        public bool IsBroken => broken;

        private void Awake()
        {
            if (kanji != null) { kanji.text = ElementInfo.Kanji(element); kanjiMat = kanji.fontMaterial; }
            if (paper != null) { paperScale = paper.localScale; paperPos = paper.localPosition; paperRot = paper.localRotation; }
            SetGlow(0.6f);
        }

        private void Start()
        {
            if (GameManager.Instance != null && GameManager.Instance.IsSolved(element)) { broken = true; gameObject.SetActive(false); }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<SealBrokenEvent>(OnBroken);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<SealBrokenEvent>(OnBroken);
        }

        private void OnBroken(SealBrokenEvent e)
        {
            if (e.Element != element || broken) return;
            broken = true;
            StartCoroutine(Break());
        }

        /// <summary>Remet le sceau intact (débogage).</summary>
        public void Restore()
        {
            StopAllCoroutines();
            broken = false;
            gameObject.SetActive(true);
            if (paper != null) { paper.localScale = paperScale; paper.localPosition = paperPos; paper.localRotation = paperRot; }
            SetGlow(0.6f);
        }

        private IEnumerator Break()
        {
            // Éclat
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.35f) { SetGlow(Mathf.Lerp(0.6f, 6f, t)); yield return null; }
            if (burst != null) { burst.transform.SetParent(transform.parent, true); burst.Play(); }
            // Le papier se consume et tombe
            var start = paper.localPosition;
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.9f)
            {
                paper.localScale = Vector3.Lerp(paperScale, new Vector3(paperScale.x * 0.6f, 0f, paperScale.z), t);
                paper.localPosition = start + Vector3.down * 0.25f * t * t;
                paper.localRotation = paperRot * Quaternion.Euler(0, 0, 25f * t);
                SetGlow(Mathf.Lerp(6f, 0f, t));
                yield return null;
            }
            gameObject.SetActive(false);
        }

        private void SetGlow(float k)
        {
            if (kanjiMat != null) kanjiMat.SetColor(ShaderUtilities.ID_FaceColor, ElementInfo.Color(element) * k);
        }
    }
}
