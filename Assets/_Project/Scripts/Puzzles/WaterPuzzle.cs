using System.Collections;
using System.Linq;
using KiriNoShima.Core;
using KiriNoShima.Interaction;
using UnityEngine;

namespace KiriNoShima.Puzzles
{
    /// <summary>
    /// Rune de l'Eau 水 — ponton ouest.
    /// La plaque de pierre porte 7 cupules dont certaines brillent. Depuis le bout du ponton, son reflet
    /// apparaît sur l'eau : la même rangée, mais inversée. Il faut ouvrir les lotus qui correspondent
    /// au REFLET (lotus 0 à 6 de gauche à droite vus du ponton). Une erreur referme tous les lotus.
    /// </summary>
    public class WaterPuzzle : PuzzleBase
    {
        [SerializeField] private Lotus[] lotuses = new Lotus[7];
        [Tooltip("Cupules lumineuses de la plaque (de gauche à droite vues du ponton).")]
        [SerializeField] private Renderer[] plateDots = new Renderer[7];
        [Tooltip("Points du reflet sur l'eau (de gauche à droite vus du ponton).")]
        [SerializeField] private Renderer[] reflectionDots = new Renderer[7];
        [SerializeField] private InspectableObject plate;
        [SerializeField] private Transform viewPoint;
        [SerializeField] private float revealDistance = 3.2f;
        [SerializeField] private Color dotColor = new Color(0.45f, 0.8f, 1f);

        private bool[] answer;
        private MaterialPropertyBlock mpb;
        private float reveal;
        private Transform cam;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        protected override void Setup()
        {
            answer = Codes.waterLotus;
            mpb = new MaterialPropertyBlock();
            // Plaque : les cupules sont rangées d'est en ouest. Lue depuis le ponton (face au nord) ou en vue
            // rapprochée, elle montre donc le motif INVERSÉ. Le reflet, vu face au sud, montre le bon motif.
            for (int i = 0; i < 7; i++)
            {
                plateDots[i].enabled = answer[i];
                SetColor(plateDots[i], dotColor * 1.5f);
            }
            for (int i = 0; i < 7; i++) reflectionDots[i].enabled = answer[i];
            if (plate != null)
                plate.SetDescription("Sept cupules sont creusées dans la pierre, en rangée. Certaines retiennent une lueur bleutée, " +
                                     "comme de l'eau qui aurait gardé un peu de ciel.\n<i>Le motif : " + Pattern(answer.Reverse().ToArray()) + "</i>");
            cam = Camera.main != null ? Camera.main.transform : null;
            SetReflection(0f);
        }

        private static string Pattern(bool[] p) => string.Join(" ", p.Select(b => b ? "●" : "○"));

        private void Update()
        {
            if (cam == null || viewPoint == null) return;
            // Le reflet n'apparaît que vu depuis le bout du ponton
            float d = Vector3.Distance(new Vector3(cam.position.x, 0, cam.position.z), new Vector3(viewPoint.position.x, 0, viewPoint.position.z));
            float target = IsSolved ? 0f : Mathf.InverseLerp(revealDistance, revealDistance * 0.4f, d);
            reveal = Mathf.MoveTowards(reveal, target, Time.deltaTime * 1.5f);
            SetReflection(reveal * (0.75f + 0.25f * Mathf.Sin(Time.time * 2.3f)));
        }

        private void SetReflection(float a)
        {
            foreach (var r in reflectionDots) if (r != null) SetColor(r, new Color(dotColor.r, dotColor.g, dotColor.b, a));
        }

        private void SetColor(Renderer r, Color c)
        {
            r.GetPropertyBlock(mpb);
            mpb.SetColor(BaseColor, c);
            r.SetPropertyBlock(mpb);
        }

        public void OnLotusOpened(Lotus lotus)
        {
            if (IsSolved) return;
            if (!answer[lotus.Index])
            {
                StartCoroutine(CloseAll());
                Fail("Le lotus frissonne… et tous les lotus se referment.");
                return;
            }
            Progress();
            if (lotuses.All(l => l.IsOpen == answer[l.Index])) Solve();
        }

        private IEnumerator CloseAll()
        {
            yield return new WaitForSeconds(0.8f);
            foreach (var l in lotuses) if (l.IsOpen) l.SetOpen(false, instant: false);
        }

        public override void ResetPuzzle()
        {
            StopAllCoroutines();
            foreach (var l in lotuses) l.SetOpen(false, instant: true);
        }

        protected override void ShowSolved(bool instant)
        {
            foreach (var l in lotuses) l.SetOpen(answer != null ? answer[l.Index] : l.IsOpen, instant);
        }
    }
}
