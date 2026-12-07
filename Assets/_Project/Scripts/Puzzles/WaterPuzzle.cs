using System.Collections;
using System.Collections.Generic;
using System.Linq;
using KiriNoShima.Audio;
using KiriNoShima.Core;
using KiriNoShima.Interaction;
using UnityEngine;

namespace KiriNoShima.Puzzles
{
    /// <summary>
    /// Rune de l'Eau 水 — les trois vasques du ponton ouest.
    /// Trois vasques de pierre (8, 5 et 3 mesures ; les cupules gravées sur leur flanc donnent la contenance).
    /// La grande est pleine. On verse d'une vasque dans une autre : l'eau bondit jusqu'à ce que la source soit vide
    /// ou la cible pleine. But (plaque du ponton) : partager l'eau en deux moitiés égales, 4 et 4.
    /// Le bambou de la source remet tout au départ.
    /// Effets : Stylized Water Effect Pack (Namu) — jets, éclaboussures, bulles, colonnes d'eau.
    /// Vasques partagées : une tornade d'eau emporte le joueur sous le ponton, où l'attend le corail aux perles
    /// (<see cref="CoralPuzzle"/>, qui éveille la rune). Ensuite, viser une vasque permet de replonger.
    /// </summary>
    public class WaterPuzzle : PuzzleBase
    {
        public const int Goal = 4;

        [SerializeField] private WaterBasin[] basins = new WaterBasin[3];
        [SerializeField] private WaterSpring spring;
        [SerializeField] private InspectableObject plate;

        [Header("Jet d'eau entre deux vasques")]
        [SerializeField] private Material streamMaterial;
        [SerializeField] private float streamRadius = 0.05f;
        [SerializeField] private float arcHeight = 0.65f;
        [SerializeField] private float travelTime = 0.35f;
        [SerializeField] private float secondsPerMeasure = 0.2f;

        [Header("Effets (prefabs du pack)")]
        [SerializeField] private GameObject splashFx;        // arrivée du jet
        [SerializeField] private GameObject launchFx;        // départ du jet
        [SerializeField] private GameObject drainFx;         // vasque qui se vide (source)
        [SerializeField] private GameObject beamFx;          // colonne d'eau (réussite)
        [SerializeField] private GameObject burstFx;         // gerbe finale (réussite)
        [SerializeField] private ParticleSystem[] selectBubbles = new ParticleSystem[3];   // vasque choisie
        [SerializeField] private float fxScale = 0.3f;

        private WaterBasin selected;
        private Mesh streamMesh;
        private MeshRenderer streamRenderer;
        private AudioSource streamAudio;
        private readonly List<Vector3> sv = new List<Vector3>();
        private readonly List<Vector3> sn = new List<Vector3>();
        private readonly List<Vector2> su = new List<Vector2>();
        private readonly List<int> st = new List<int>();
        private readonly List<Color> sc = new List<Color>();

        public bool Busy { get; private set; }
        /// <summary>Les vasques sont partagées 4 et 4 (première partie de l'épreuve).</summary>
        public bool BasinsDone => IsSolved || (GameManager.Instance != null && GameManager.Instance.State.waterBasinsDone);
        public WaterBasin Selected => selected;
        public IReadOnlyList<WaterBasin> Basins => basins;
        public int[] Amounts => basins.Select(b => b.Amount).ToArray();

        protected override void Setup()
        {
            if (plate != null) plate.SetDescription(() => Loc.T("insp.plate.desc"));
            var go = new GameObject("Stream");
            go.transform.SetParent(transform, false);
            streamMesh = new Mesh { name = "WaterStream" };
            streamMesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = streamMesh;
            streamRenderer = go.AddComponent<MeshRenderer>();
            streamRenderer.sharedMaterial = streamMaterial;
            streamRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            streamRenderer.enabled = false;
            streamAudio = go.AddComponent<AudioSource>();
            streamAudio.clip = SynthAudio.StreamLoop();
            streamAudio.loop = true; streamAudio.playOnAwake = false;
            streamAudio.spatialBlend = 1f; streamAudio.maxDistance = 20f; streamAudio.rolloffMode = AudioRolloffMode.Linear;
            ResetPuzzle();
            if (BasinsDone) foreach (var b in basins) b.SetAmount(b.Index == 2 ? 0 : Goal, instant: true);
        }

        // ------------------------------------------------------------------ interaction

        public string PromptFor(WaterBasin b)
        {
            if (BasinsDone) return Loc.T("prompt.basin.dive");
            if (selected == null) return Loc.F("prompt.basin.pick", b.Amount, b.Capacity);
            if (selected == b) return Loc.F("prompt.basin.cancel", b.Amount, b.Capacity);
            return Loc.F("prompt.basin.pour", b.Amount, b.Capacity);
        }

        public void OnBasinUsed(WaterBasin b)
        {
            if (IsSolved || Busy) return;
            if (BasinsDone) { DiveNow(); return; }
            Clues.Add("clue.basins");
            if (selected == null)
            {
                if (b.Amount == 0) { EventBus.Publish(new ShowMessageEvent("msg.water.empty")); return; }
                Select(b);
                return;
            }
            if (selected == b) { Select(null); return; }
            if (b.IsFull) { EventBus.Publish(new ShowMessageEvent("msg.water.full")); return; }
            var from = selected;
            Select(null);
            StartCoroutine(Pour(from, b));
        }

        public void OnSpring()
        {
            if (BasinsDone || Busy) return;
            Select(null);
            bool changed = basins.Any(b => b.Amount != StartAmount(b));
            StartCoroutine(Refill());
            if (changed) Fail("msg.water.reset");
        }

        private static int StartAmount(WaterBasin b) => b.Index == 0 ? b.Capacity : 0;

        private void Select(WaterBasin b)
        {
            selected = b;
            for (int i = 0; i < selectBubbles.Length; i++)
            {
                var ps = selectBubbles[i]; if (ps == null) continue;
                bool on = b != null && b.Index == i;
                if (on && !ps.isPlaying) ps.Play(true);
                else if (!on && ps.isPlaying) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            if (b != null) AudioManager.PlayAt(SynthAudio.WaterPlop(), b.transform.position, 0.5f, 0.1f);
        }

        // ------------------------------------------------------------------ versement

        private IEnumerator Pour(WaterBasin from, WaterBasin to)
        {
            Busy = true;
            int n = Mathf.Min(from.Amount, to.Capacity - to.Amount);
            var a = from.LipToward(to.transform.position);
            var b = to.SurfacePoint(to.Amount + n);
            Spawn(launchFx, a, 0.6f);
            float flow = n * secondsPerMeasure;
            from.SetAmount(from.Amount - n, instant: false, seconds: flow + travelTime);
            yield return Stream(a, b, flow, () =>
            {
                to.SetAmount(to.Amount + n, instant: false, seconds: flow + travelTime * 0.5f);
                Spawn(splashFx, b, 1f);
                AudioManager.PlayAt(SynthAudio.WaterPlop(), b, 0.8f, 0.1f);
            });
            Spawn(splashFx, to.SurfacePoint(to.Amount), 0.7f);
            yield return new WaitForSeconds(0.25f);
            Busy = false;
            Progress();
            if (basins.Count(x => x.Amount == Goal) == 2) CompleteBasins();
        }

        /// <summary>4 et 4 : colonnes d'eau sur les deux vasques, puis la tornade emporte le joueur sous le ponton.</summary>
        private void CompleteBasins()
        {
            var gm = GameManager.Instance;
            if (gm != null)
            {
                gm.State.waterBasinsDone = true;
                if (gm.State.hintLevels != null && gm.State.hintLevels.Length > 0) gm.State.hintLevels[0] = 0;   // les indices passent au corail
            }
            Select(null);
            EventBus.Publish(new WaterBasinsDoneEvent());
            StartCoroutine(CelebrateThenDive());
        }

        private IEnumerator CelebrateThenDive()
        {
            Busy = true;
            EventBus.Publish(new ShowMessageEvent("msg.water.basins"));
            yield return Celebrate();
            yield return new WaitForSeconds(1.2f);
            Busy = false;
            DiveNow();
        }

        /// <summary>La tornade se lève au milieu des vasques et emporte le joueur sous l'eau.</summary>
        public void DiveNow()
        {
            var dive = KiriNoShima.World.UnderwaterDive.Instance;
            if (dive == null || dive.Busy || KiriNoShima.World.UnderwaterDive.Active) return;
            var mid = basins.Aggregate(Vector3.zero, (s, x) => s + x.transform.position) / basins.Length;
            dive.Dive(mid + Vector3.back * 3.6f);   // la trombe se lève dans l'eau, au-delà des vasques
        }

        private IEnumerator Refill()
        {
            Busy = true;
            foreach (var b in basins)
                if (b.Index != 0 && b.Amount > 0) { Spawn(drainFx, b.SurfacePoint(b.Amount), 0.9f); b.SetAmount(0, instant: false); }
            var big = basins.First(b => b.Index == 0);
            int missing = big.Capacity - big.Amount;
            if (missing > 0 && spring != null)
            {
                var b0 = big.SurfacePoint(big.Capacity);
                float flow = missing * secondsPerMeasure * 0.6f;
                yield return Stream(spring.Mouth, b0, flow, () =>
                {
                    big.SetAmount(big.Capacity, instant: false, seconds: flow + travelTime * 0.5f);
                    Spawn(splashFx, b0, 1f);
                }, arc: 0.12f);
            }
            else big.SetAmount(big.Capacity, instant: false);
            yield return new WaitForSeconds(0.3f);
            Busy = false;
        }

        /// <summary>Jet en arc de a vers b : la tête avance, l'eau coule « flow » secondes, puis la queue rejoint b.</summary>
        private IEnumerator Stream(Vector3 a, Vector3 b, float flow, System.Action onArrive, float arc = -1f)
        {
            float h = arc >= 0f ? arc : arcHeight;
            var ctrl = (a + b) * 0.5f + Vector3.up * (h + Mathf.Max(0f, a.y - b.y) * 0.5f);
            streamRenderer.enabled = true;
            streamAudio.transform.position = (a + b) * 0.5f;
            streamAudio.volume = 0.55f * AudioManager.CategoryVolume(SoundCategory.Sfx);
            streamAudio.Play();
            for (float t = 0f; t < travelTime; t += Time.deltaTime) { BuildTube(a, ctrl, b, 0f, t / travelTime); yield return null; }
            onArrive?.Invoke();
            for (float t = 0f; t < flow; t += Time.deltaTime) { BuildTube(a, ctrl, b, 0f, 1f); yield return null; }
            for (float t = 0f; t < travelTime; t += Time.deltaTime) { BuildTube(a, ctrl, b, t / travelTime, 1f); yield return null; }
            streamRenderer.enabled = false;
            streamAudio.Stop();
        }

        private void BuildTube(Vector3 a, Vector3 c, Vector3 b, float t0, float t1)
        {
            const int Seg = 20, Sides = 8;
            sv.Clear(); sn.Clear(); su.Clear(); st.Clear(); sc.Clear();
            Vector3 P(float t) => (1 - t) * (1 - t) * a + 2 * (1 - t) * t * c + t * t * b;
            for (int i = 0; i <= Seg; i++)
            {
                float t = Mathf.Lerp(t0, t1, i / (float)Seg);
                var p = P(t);
                var fwd = (P(Mathf.Min(1f, t + 0.01f)) - P(Mathf.Max(0f, t - 0.01f))).normalized;
                var side = Vector3.Cross(fwd, Vector3.up); if (side.sqrMagnitude < 1e-4f) side = Vector3.right; side.Normalize();
                var up = Vector3.Cross(side, fwd);
                // Plus fin au départ, s'élargit un peu, s'affine à l'arrivée
                float r = streamRadius * (0.7f + 0.5f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t))) * (i == 0 || i == Seg ? 0.6f : 1f);
                for (int k = 0; k <= Sides; k++)
                {
                    float ang = k / (float)Sides * Mathf.PI * 2f;
                    var n = side * Mathf.Cos(ang) + up * Mathf.Sin(ang);
                    sv.Add(streamRenderer.transform.InverseTransformPoint(p + n * r));
                    sn.Add(streamRenderer.transform.InverseTransformDirection(n));
                    su.Add(new Vector2(k / (float)Sides, t * 3f));
                    sc.Add(Color.white);   // les shaders du pack (faits pour les particules) multiplient par la couleur des sommets
                }
            }
            for (int i = 0; i < Seg; i++)
                for (int k = 0; k < Sides; k++)
                {
                    int o = i * (Sides + 1) + k, o2 = o + Sides + 1;
                    st.Add(o); st.Add(o2); st.Add(o + 1);
                    st.Add(o + 1); st.Add(o2); st.Add(o2 + 1);
                }
            streamMesh.Clear();
            streamMesh.SetVertices(sv); streamMesh.SetNormals(sn); streamMesh.SetUVs(0, su); streamMesh.SetColors(sc); streamMesh.SetTriangles(st, 0);
            streamMesh.RecalculateBounds();
        }

        private void Spawn(GameObject prefab, Vector3 pos, float scale)
        {
            if (prefab == null) return;
            var go = Instantiate(prefab, pos, Quaternion.identity);
            go.transform.localScale = Vector3.one * fxScale * scale;
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>())
            {
                var m = ps.main; m.scalingMode = ParticleSystemScalingMode.Hierarchy;
            }
            Destroy(go, 5f);
        }

        // ------------------------------------------------------------------ états

        public override void ResetPuzzle()
        {
            StopAllCoroutines();
            Busy = false;
            Select(null);
            if (streamRenderer != null) streamRenderer.enabled = false;
            if (streamAudio != null) streamAudio.Stop();
            foreach (var b in basins) if (b != null) b.SetAmount(StartAmount(b), instant: true);
        }

        protected override void ShowSolved(bool instant)
        {
            Select(null);
            // État final : 4 et 4 dans la grande et la moyenne (si on y est arrivé autrement, on garde l'état du joueur)
            if (instant || basins.Count(x => x.Amount == Goal) != 2)
                foreach (var b in basins) b.SetAmount(b.Index == 2 ? 0 : Goal, instant);
        }

        private IEnumerator Celebrate()
        {
            foreach (var b in basins.Where(x => x.Amount == Goal))
            {
                Spawn(beamFx, b.SurfacePoint(b.Amount), 1f);
                AudioManager.PlayAt(SynthAudio.WaterPlop(), b.transform.position, 0.9f, 0.05f);
                yield return new WaitForSeconds(0.35f);
            }
            yield return new WaitForSeconds(0.6f);
            var mid = basins.Aggregate(Vector3.zero, (s, x) => s + x.transform.position) / basins.Length;
            Spawn(burstFx, mid + Vector3.up * 1.2f, 1.4f);
        }
    }
}
