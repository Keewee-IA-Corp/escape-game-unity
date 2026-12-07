using System.Collections;
using System.Linq;
using KiriNoShima.Core;
using KiriNoShima.Player;
using UnityEngine;

namespace KiriNoShima.Puzzles
{
    /// <summary>
    /// Porte de pierre massive qui ferme la grotte de la Terre. Quatre blocs pivotants y sont enchâssés : chacun porte
    /// une portion de ligne gravée ; bien orientés, ils reconstituent la silhouette de la montagne de l'estampe.
    /// Énigme résolue : la porte (et ses blocs) s'enfonce dans le sol dans un grondement sourd, l'écran tremble,
    /// la grotte et le sudoku apparaissent. La porte n'éveille pas la rune (c'est le rôle du sudoku, <see cref="EarthPuzzle"/>).
    /// </summary>
    public class CaveDoor : MonoBehaviour
    {
        [SerializeField] private EarthBlock[] blocks = new EarthBlock[4];
        [SerializeField] private Renderer[] engravings = new Renderer[4];
        [SerializeField] private Transform door;                 // se déplace avec ses blocs
        [SerializeField] private float sinkDepth = 4.8f;
        [SerializeField] private float duration = 4.5f;
        [SerializeField] private ParticleSystem[] dust;
        [SerializeField] private Color solvedGlow = new Color(0.95f, 0.72f, 0.3f);
        [SerializeField] private float shakeAmplitude = 0.045f;

        private Vector3 closedPos;
        private MaterialPropertyBlock mpb;
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        public bool IsOpen { get; private set; }
        public bool IsMoving { get; private set; }
        public EarthBlock[] Blocks => blocks;

        private void Start()
        {
            mpb = new MaterialPropertyBlock();
            closedPos = door.localPosition;
            var gm = GameManager.Instance;
            bool open = gm != null && (gm.State.caveDoorOpen || gm.HasCode(Element.Earth));
            if (open) { SetOpen(instant: true); return; }
            var start = gm != null && gm.Codes != null && gm.Codes.earthStart != null && gm.Codes.earthStart.Length == 4 ? gm.Codes.earthStart : new[] { 1, 3, 2, 1 };
            for (int i = 0; i < blocks.Length; i++) blocks[i].SetQuarter(start[i], instant: true);
            SetGlow(0f);
        }

        public void OnBlockTurned(EarthBlock block)
        {
            if (IsOpen) return;
            EventBus.Publish(new PuzzleProgressEvent(Element.Earth));
            if (blocks.All(b => b.Quarter == 0)) Invoke(nameof(SolveAfterTurn), 0.45f);   // après la fin de la rotation
        }

        private void SolveAfterTurn() { if (!IsOpen && blocks.All(b => b.Quarter == 0)) SetOpen(instant: false); }

        /// <summary>Ouvre la porte (animation, ou d'un coup pour une sauvegarde / une sonde).</summary>
        public void SetOpen(bool instant)
        {
            if (IsOpen) return;
            IsOpen = true;
            var gm = GameManager.Instance;
            if (gm != null)
            {
                gm.State.caveDoorOpen = true;
                if (gm.State.hintLevels != null && gm.State.hintLevels.Length > 3) gm.State.hintLevels[3] = 0;   // les indices passent au sudoku
            }
            foreach (var b in blocks) b.SetQuarter(0, instant: true);
            if (instant)
            {
                SetGlow(1f);
                door.localPosition = closedPos + Vector3.down * sinkDepth;
                door.gameObject.SetActive(false);
                return;
            }
            EventBus.Publish(new CaveDoorOpenedEvent());
            StartCoroutine(Sink());
        }

        private IEnumerator Sink()
        {
            IsMoving = true;
            // Les lignes gravées s'illuminent : la montagne est reconstituée
            for (float t = 0; t < 0.8f; t += Time.deltaTime) { SetGlow(t / 0.8f); yield return null; }
            SetGlow(1f);
            EventBus.Publish(new ShowMessageEvent("msg.earth.door"));
            KiriNoShima.Audio.AudioManager.PlayAt(KiriNoShima.Audio.SynthAudio.DoorRumble(), door.position + Vector3.up * 1.5f, 1f, 0f, 40f);
            if (dust != null) foreach (var d in dust) if (d != null) d.Play();
            var player = FindAnyObjectByType<FirstPersonController>();
            float seed = Random.value * 100f;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                float k = t / duration;
                // Démarrage lourd, glissement, arrêt amorti ; petites saccades de pierre qui frotte
                float s = Mathf.SmoothStep(0f, 1f, Mathf.Pow(k, 1.25f));
                float jolt = 0.012f * Mathf.Sin(t * 37f) * (1f - k);
                door.localPosition = closedPos + Vector3.down * (sinkDepth * s + jolt);
                if (player != null)
                {
                    float dist = Vector3.Distance(player.transform.position, door.position);
                    float amp = shakeAmplitude * Mathf.Clamp01(1.2f - dist / 25f) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(k * 1.15f)) * (GamePause.IsPaused ? 0f : 1f);
                    player.CameraOffset = new Vector3((Mathf.PerlinNoise(seed, t * 18f) - 0.5f) * 2f * amp,
                                                      (Mathf.PerlinNoise(seed + 7f, t * 21f) - 0.5f) * 2f * amp, 0f);
                }
                yield return null;
            }
            if (player != null) player.CameraOffset = Vector3.zero;
            door.localPosition = closedPos + Vector3.down * sinkDepth;
            door.gameObject.SetActive(false);   // sous le sol : plus rien à afficher
            IsMoving = false;
        }

        private void SetGlow(float k)
        {
            mpb ??= new MaterialPropertyBlock();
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
