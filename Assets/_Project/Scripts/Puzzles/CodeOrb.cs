using System.Collections;
using KiriNoShima.Audio;
using KiriNoShima.Core;
using KiriNoShima.Interaction;
using KiriNoShima.Player;
using TMPro;
using UnityEngine;

namespace KiriNoShima.Puzzles
{
    /// <summary>
    /// Orbe numérotée (1 à 9) sortie du coffre. Le joueur en porte une à la fois : viser + [E] la prend ;
    /// viser une coupelle de la fontaine la pose (<see cref="OrbCup"/>). Viser une autre orbe échange les deux.
    /// L'orbe portée flotte en bas à droite de la vue. Le chiffre est un texte tourné vers la caméra.
    /// </summary>
    public class CodeOrb : MonoBehaviour, IInteractable
    {
        [SerializeField] private int digit = 1;
        [SerializeField] private Color color = Color.white;
        [SerializeField] private Renderer core;
        [SerializeField] private Renderer halo;
        [SerializeField] private TextMeshPro label;
        [SerializeField] private Collider grab;
        [SerializeField] private Vector3 home;                    // position de repos au-dessus du coffre (monde)

        public static CodeOrb Carried { get; private set; }

        private OrbCup cup;
        private Vector3 anchor;
        private bool hidden, moving;
        private float phase, dim = 1f;
        private MaterialPropertyBlock mpb;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        public int Digit => digit;
        public Color Color => color;
        public bool InCup => cup != null;
        public OrbCup Cup => cup;
        public bool IsCarried => Carried == this;
        public bool AtHome => !hidden && cup == null && !IsCarried;

        public string Prompt => Loc.F(Carried != null && Carried != this ? "prompt.orb.swap" : "prompt.orb.take", digit);
        public bool CanInteract => !hidden && !moving && !IsCarried && cup == null && FinalOpen && isActiveAndEnabled;
        private static bool FinalOpen { get { var gm = GameManager.Instance; return gm == null || !gm.State.altarOpened; } }

        private void Awake()
        {
            mpb = new MaterialPropertyBlock();
            phase = digit * 0.7f;
            anchor = transform.position;
            Tint(1f);
        }

        private void OnDestroy() { if (Carried == this) Carried = null; }

        public void Interact(PlayerInteractor interactor)
        {
            var prev = Carried;
            PickUp();
            if (prev != null && prev != this) prev.GoHome(instant: false);
        }

        // ------------------------------------------------------------------ états

        /// <summary>Cachée dans le coffre fermé.</summary>
        public void HideIn(Vector3 inside)
        {
            hidden = true; cup = null; if (Carried == this) Carried = null;
            anchor = inside; transform.position = inside;
            SetVisible(false);
        }

        /// <summary>S'élève du coffre jusqu'à sa place (après un délai).</summary>
        public void Rise(float delay) => StartCoroutine(RiseRoutine(delay));

        private IEnumerator RiseRoutine(float delay)
        {
            yield return new WaitForSeconds(delay);
            var from = transform.position;
            hidden = false; moving = true; SetVisible(true);
            AudioManager.PlayAt(SynthAudio.Bell(880f + 110f * digit, 1.6f), from, 0.25f, 0f);
            for (float t = 0; t < 1f; t += Time.deltaTime / 1.3f)
            {
                float k = Mathf.SmoothStep(0, 1, t);
                transform.position = Vector3.Lerp(from, home, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.12f;
                transform.localScale = Vector3.one * Mathf.Lerp(0.3f, 1f, k);
                yield return null;
            }
            transform.localScale = Vector3.one;
            anchor = home; moving = false;
        }

        public void GoHome(bool instant)
        {
            if (Carried == this) Carried = null;
            cup = null; hidden = false; SetVisible(true);
            transform.localScale = Vector3.one;
            if (grab != null) grab.enabled = true;
            if (instant) { anchor = home; transform.position = home; }
            else StartCoroutine(Glide(home));
        }

        public void PickUp()
        {
            if (cup != null) { var c = cup; cup = null; c.Release(this); }
            Carried = this; hidden = false; SetVisible(true);
            if (grab != null) grab.enabled = false;   // ne bloque pas la visée
            AudioManager.PlayAt(SynthAudio.Bell(1200f + 60f * digit, 0.8f), transform.position, 0.3f, 0f);
            Clues.Add("clue.orbs");
        }

        /// <summary>Pose l'orbe dans une coupelle (position de la coupelle, sans animation si instant).</summary>
        public void PlaceIn(OrbCup c, bool instant)
        {
            if (Carried == this) Carried = null;
            cup = c; hidden = false; SetVisible(true);
            transform.localScale = Vector3.one * 0.8f;
            if (grab != null) grab.enabled = false;   // la coupelle porte l'interaction
            if (instant) { anchor = c.Seat; transform.position = c.Seat; }
            else StartCoroutine(Glide(c.Seat));
        }

        private IEnumerator Glide(Vector3 to)
        {
            moving = true;
            var from = transform.position;
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.35f)
            {
                transform.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0, 1, t));
                yield return null;
            }
            anchor = to; moving = false;
        }

        /// <summary>Intensité de l'éclat (1 normal, 0.3 terni après un mauvais code, 2.5 code juste).</summary>
        public void Tint(float k)
        {
            dim = k;
            if (core == null) return;
            core.GetPropertyBlock(mpb ??= new MaterialPropertyBlock());
            mpb.SetColor(BaseColor, Color.Lerp(color, Color.white, 0.35f));
            mpb.SetColor(EmissionColor, color * (1.6f * k));
            core.SetPropertyBlock(mpb);
            if (halo != null)
            {
                halo.GetPropertyBlock(mpb);
                var h = color; h.a = Mathf.Clamp01(0.55f * k);
                mpb.SetColor(BaseColor, h);
                halo.SetPropertyBlock(mpb);
            }
        }

        private void SetVisible(bool on)
        {
            if (core != null) core.enabled = on;
            if (halo != null) halo.enabled = on;
            if (label != null) label.enabled = on;
            if (grab != null) grab.enabled = on && !IsCarried && cup == null;
        }

        private void LateUpdate()
        {
            var c = Camera.main;
            if (IsCarried && c != null)
            {
                // Portée en bas à droite de la vue
                transform.position = c.transform.TransformPoint(new Vector3(0.2f, -0.17f, 0.5f));
                transform.localScale = Vector3.one * 0.55f;
            }
            else if (!hidden && !moving)
            {
                float bob = cup != null ? 0.012f : 0.03f;
                transform.position = anchor + Vector3.up * Mathf.Sin(Time.time * 1.6f + phase) * bob;
            }
            if (label != null && c != null && label.enabled)
            {
                // Chiffre posé sur la face de l'orbe tournée vers la caméra
                var toCam = (c.transform.position - transform.position).normalized;
                label.transform.position = transform.position + toCam * (0.082f * transform.localScale.x);
                label.transform.rotation = Quaternion.LookRotation(-toCam, c.transform.up);
            }
            if (halo != null && c != null && halo.enabled)
                halo.transform.rotation = Quaternion.LookRotation(halo.transform.position - c.transform.position, c.transform.up);
        }

        /// <summary>Place l'orbe (sondes de test) : position de repos.</summary>
        public Vector3 Home => home;
    }
}
