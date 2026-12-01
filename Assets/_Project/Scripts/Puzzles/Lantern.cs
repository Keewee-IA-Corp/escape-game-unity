using KiriNoShima.Core;
using KiriNoShima.Interaction;
using KiriNoShima.Player;
using UnityEngine;

namespace KiriNoShima.Puzzles
{
    /// <summary>
    /// Lanterne de pierre (tōrō) de l'énigme du Feu : on l'allume, l'énigme vérifie l'ordre.
    /// Allumée : ouvertures du foyer émissives, lumière chaude qui vacille. Éteinte : petit panache de fumée.
    /// </summary>
    public class Lantern : MonoBehaviour, IInteractable
    {
        [SerializeField] private int id;
        [SerializeField] private Renderer[] windows;
        [SerializeField] private Material litMaterial;
        [SerializeField] private Material darkMaterial;
        [SerializeField] private Light flameLight;
        [SerializeField] private ParticleSystem smoke;
        [SerializeField] private FirePuzzle puzzle;

        private float seed;

        public int Id => id;
        public bool IsLit { get; private set; }
        public string Prompt => Loc.T("prompt.light");
        public bool CanInteract => !IsLit && puzzle != null && !puzzle.IsSolved && isActiveAndEnabled;

        private void Awake()
        {
            seed = Random.value * 10f;
            SetLit(false, puff: false);
        }

        public void Interact(PlayerInteractor interactor)
        {
            SetLit(true, puff: false);
            KiriNoShima.Audio.AudioManager.PlayAt(KiriNoShima.Audio.SynthAudio.Ignite(), transform.position + Vector3.up, 0.7f, 0.1f);
            puzzle.OnLanternLit(this);
        }

        public void SetLit(bool lit, bool puff)
        {
            IsLit = lit;
            foreach (var w in windows) if (w != null) w.sharedMaterial = lit ? litMaterial : darkMaterial;
            if (flameLight != null) flameLight.enabled = lit;
            if (!lit && puff && smoke != null) smoke.Play();
        }

        private void Update()
        {
            // Vacillement de la flamme
            if (IsLit && flameLight != null)
                flameLight.intensity = 1.6f + 0.35f * Mathf.PerlinNoise(Time.time * 3.2f, seed) + 0.15f * Mathf.Sin(Time.time * 17f + seed);
        }
    }
}
