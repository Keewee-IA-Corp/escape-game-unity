using KiriNoShima.Interaction;
using KiriNoShima.Player;
using UnityEngine;

namespace KiriNoShima.Puzzles
{
    /// <summary>
    /// Vasque de pierre de l'énigme de l'Eau (8, 5 ou 3 mesures). Viser + E : choisir la vasque d'où verser,
    /// puis viser une autre vasque + E : l'eau y bondit. Le niveau d'eau visible suit la quantité.
    /// </summary>
    public class WaterBasin : MonoBehaviour, IInteractable
    {
        [SerializeField] private int index;
        [SerializeField] private int capacity = 8;
        [SerializeField] private WaterPuzzle puzzle;
        [Tooltip("Disque d'eau (enfant) : monte de surfaceMinY à surfaceMaxY (repère local de la vasque).")]
        [SerializeField] private Transform surface;
        [SerializeField] private float surfaceMinY = 0.12f, surfaceMaxY = 0.34f;
        [SerializeField] private float surfaceMinRadius = 0.15f, surfaceMaxRadius = 0.4f;
        [Tooltip("Hauteur (locale) et rayon du bord de la vasque : point de départ du jet.")]
        [SerializeField] private float rimY = 0.38f, rimRadius = 0.45f;
        [SerializeField] private float fillRate = 5f;   // mesures par seconde (animation)

        private float shown, rate;

        public int Index => index;
        public int Capacity => capacity;
        public int Amount { get; private set; }
        public bool IsFull => Amount >= capacity;

        public string Prompt => puzzle != null ? puzzle.PromptFor(this) : "";
        public bool CanInteract => puzzle != null && !puzzle.IsSolved && !puzzle.Busy && !KiriNoShima.World.UnderwaterDive.Active && (KiriNoShima.World.UnderwaterDive.Instance == null || !KiriNoShima.World.UnderwaterDive.Instance.Busy) && isActiveAndEnabled;
        public void Interact(PlayerInteractor interactor) => puzzle.OnBasinUsed(this);

        /// <param name="seconds">Durée de l'animation du niveau (sinon vitesse par défaut).</param>
        public void SetAmount(int amount, bool instant, float seconds = 0f)
        {
            amount = Mathf.Clamp(amount, 0, capacity);
            rate = seconds > 0f ? Mathf.Max(0.5f, Mathf.Abs(amount - shown) / seconds) : fillRate;
            Amount = amount;
            if (instant) { shown = Amount; Apply(); }
        }

        private void Update()
        {
            if (Mathf.Approximately(shown, Amount)) return;
            shown = Mathf.MoveTowards(shown, Amount, (rate > 0f ? rate : fillRate) * Time.deltaTime);
            Apply();
        }

        private void Apply()
        {
            if (surface == null) return;
            float k = capacity > 0 ? shown / capacity : 0f;
            surface.gameObject.SetActive(shown > 0.02f);
            surface.localPosition = new Vector3(0f, Mathf.Lerp(surfaceMinY, surfaceMaxY, k), 0f);
            float r = Mathf.Lerp(surfaceMinRadius, surfaceMaxRadius, k);
            surface.localScale = new Vector3(r, 1f, r);
        }

        /// <summary>Centre de la surface de l'eau (à la quantité finale).</summary>
        public Vector3 SurfacePoint(int amount)
        {
            float k = capacity > 0 ? Mathf.Clamp01((float)amount / capacity) : 0f;
            return transform.TransformPoint(new Vector3(0f, Mathf.Lerp(surfaceMinY, surfaceMaxY, k), 0f));
        }

        /// <summary>Point du bord tourné vers « toward » (d'où l'eau s'élance).</summary>
        public Vector3 LipToward(Vector3 toward)
        {
            var c = transform.TransformPoint(new Vector3(0f, rimY, 0f));
            var d = toward - c; d.y = 0f;
            return c + d.normalized * rimRadius * 0.8f + Vector3.up * 0.03f;
        }
    }
}
