using System.Linq;
using KiriNoShima.Core;
using UnityEngine;

namespace KiriNoShima.Puzzles
{
    /// <summary>
    /// Rune de la Terre 土 — derrière le torii.
    /// Quatre blocs pivotants portent chacun une portion de ligne gravée. Bien orientés, ils reconstituent
    /// la silhouette de la montagne enneigée, visible à travers le torii (ou sur l'estampe posée à son pied).
    /// </summary>
    public class EarthPuzzle : PuzzleBase
    {
        [SerializeField] private EarthBlock[] blocks = new EarthBlock[4];
        [SerializeField] private Renderer[] engravings = new Renderer[4];
        [SerializeField] private Color solvedGlow = new Color(0.95f, 0.72f, 0.3f);

        private MaterialPropertyBlock mpb;
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        protected override void Setup()
        {
            mpb = new MaterialPropertyBlock();
            ApplyStart();
            SetGlow(0f);
        }

        private void ApplyStart()
        {
            var start = Codes.earthStart;
            for (int i = 0; i < blocks.Length; i++) blocks[i].SetQuarter(start[i], instant: true);
        }

        public void OnBlockTurned(EarthBlock block)
        {
            if (IsSolved) return;
            Progress();
            if (blocks.All(b => b.Quarter == 0)) Invoke(nameof(SolveAfterTurn), 0.45f);   // après la fin de la rotation
        }

        private void SolveAfterTurn() { if (blocks.All(b => b.Quarter == 0)) Solve(); }

        public override void ResetPuzzle()
        {
            CancelInvoke();
            ApplyStart();
            SetGlow(0f);
        }

        protected override void ShowSolved(bool instant)
        {
            foreach (var b in blocks) b.SetQuarter(0, instant);
            SetGlow(1f);
        }

        private void SetGlow(float k)
        {
            foreach (var r in engravings)
            {
                if (r == null) continue;
                r.GetPropertyBlock(mpb);
                mpb.SetColor(EmissionColor, solvedGlow * (k * 2.5f));
                r.SetPropertyBlock(mpb);
            }
        }
    }
}
