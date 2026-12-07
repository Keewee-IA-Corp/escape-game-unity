using System.Collections;
using KiriNoShima.Core;
using KiriNoShima.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace KiriNoShima.World
{
    /// <summary>
    /// Le Kiri, brouillard de l'oubli.
    /// - Une brume au sol (shader GroundFog) recouvre l'île au début : dense, le joueur avance dedans.
    ///   1re rune : moitié moins dense ; 2e rune : elle disparaît de l'île.
    /// - Un mur de brume en anneau elliptique entoure l'île, à <see cref="Margin"/> mètres au-delà du rivage.
    /// - Banc de nuages gris : plusieurs anneaux concentriques (avant translucide, arrière opaque) ;
    ///   tant que l'île n'est pas libérée, on ne voit rien du décor au-delà.
    /// - Il avance lentement (la marge diminue). Jusqu'à la 2e rune il reste tout proche de l'île (chaque éveil le ramène
    ///   à sa distance de départ) ; à la 3e il recule de deux « niveaux » ; à la 4e il se dissipe.
    ///   Le mur se déplace en quelques secondes en se brassant (animation de recul).
    /// - Paliers (nombre de runes) : le paysage lointain est activé derrière le banc
    ///   (falaises → forêt → montagne) et apparaît quand le brouillard se dissipe.
    /// - Si le joueur y pénètre : vision troublée, puis retour en douceur au dernier point sûr. Pas de game over.
    /// </summary>
    public class FogController : MonoBehaviour
    {
        [Header("Forme de l'île (ellipse)")]
        [SerializeField] private Vector2 islandCenter = Vector2.zero;
        [SerializeField] private Vector2 islandSemiAxes = new Vector2(30f, 20f);

        [Header("Avancée du brouillard")]
        [SerializeField] private float startMargin = 22f;
        [SerializeField] private float minMargin = 3.5f;
        [Tooltip("Mètres gagnés par minute (pression d'ambiance, pas un chronomètre).")]
        [SerializeField] private float creepPerMinute = 1.2f;
        [SerializeField] private float pushPerRune = 22f;
        [Tooltip("Marge minimale imposée à l'éveil de chaque palier (m au-delà de la marge de départ) : 0 = le mur revient à sa distance de départ.")]
        [SerializeField] private float[] marginBonusByStage = { 0f, 0f, 0f, 44f, 44f };
        [SerializeField] private float maxMargin = 120f;

        [Header("Mur de brume")]
        [Tooltip("Anneaux du banc, de l'avant vers l'arrière.")]
        [SerializeField] private Renderer[] walls;
        [Tooltip("Recul de chaque anneau derrière le front (m).")]
        [SerializeField] private float[] wallOffsets = { 0f, 9f, 20f };
        [Tooltip("Hauteur de chaque anneau (m) : l'arrière, plus haut, masque l'horizon.")]
        [SerializeField] private float[] wallHeights = { 32f, 48f, 75f };
        [Tooltip("Densité des nuages de chaque anneau (avant effiloché, arrière plein).")]
        [SerializeField] private float[] wallDensity = { 0.42f, 0.6f, 0.9f };
        [SerializeField] private float[] wallOpacityByStage = { 1f, 1f, 1f, 1f, 0f };
        [Tooltip("Nappe de brume posée sur l'eau devant le banc.")]
        [SerializeField] private Renderer skirt;
        [SerializeField] private float skirtHeight = 0.35f;
        [SerializeField] private float skirtDensity = 0.72f;

        [Header("Brume au sol de l'île")]
        [SerializeField] private Renderer groundFog;
        [Tooltip("Densité au sol (par mètre) au début du jeu.")]
        [SerializeField] private float groundDensity = 0.075f;   // −17 % : la maison garde ses couleurs vue du ponton sud-est
        [Tooltip("Facteur de densité par palier (nombre de runes éveillées).")]
        [SerializeField] private float[] groundByStage = { 1f, 0.5f, 0f, 0f, 0f };
        [Tooltip("Durée de la transition de densité entre deux paliers (s).")]
        [SerializeField] private float groundFade = 5f;

        [Header("Recul à l'éveil d'une rune")]
        [SerializeField] private float retreatDuration = 5f;
        [Tooltip("Brassage maximal des nuages pendant le recul (multiplie la vitesse).")]
        [SerializeField] private float retreatSwirl = 6f;

        [Header("Brouillard global (distance de fin, m) par palier")]
        [SerializeField] private float[] fogEndByStage = { 115f, 480f, 760f, 1300f, 1700f };   // 1er palier : 95 → 115 m (−17 % de densité)
        [SerializeField] private Color fogColor = new Color(0.78f, 0.81f, 0.84f);

        [Header("Paysage révélé par palier")]
        [SerializeField] private GameObject[] revealAtStage1;   // falaises
        [SerializeField] private GameObject[] revealAtStage2;   // collines, rive boisée
        [SerializeField] private GameObject[] revealAtStage3;   // montagne

        [Header("Immersion dans le brouillard")]
        [SerializeField] private Volume fogVolume;
        [SerializeField] private float timeBeforeRescue = 2.2f;

        public float Margin { get; private set; }
        /// <summary>0 = hors du brouillard, 1 = perdu dans le Kiri (sert aussi au son).</summary>
        public float Immersion => immersion;
        public int Stage { get; private set; }
        /// <summary>Densité actuelle de la brume au sol (facteur 0..1 de la densité de départ).</summary>
        public float GroundLevel => ground;

        private FirstPersonController player;
        private float fogEnd, fogEndTarget, opacity, opacityTarget;
        private float immersion, inFogTime, safeTimer;
        private bool rescuing;
        private Material[] wallMats;
        private Material skirtMat, groundMat;
        private float ground, groundTarget;
        private static readonly int GroundDensityId = Shader.PropertyToID("_Density");
        private float visualMargin, retreatFrom, retreatT = 1f;
        private static readonly int OpacityId = Shader.PropertyToID("_Opacity");
        private static readonly int PhaseId = Shader.PropertyToID("_Phase");
        private static readonly int SpeedId = Shader.PropertyToID("_Speed");
        private float phase;
        private static readonly int DensityId = Shader.PropertyToID("_Density");
        private static readonly int SeedId = Shader.PropertyToID("_Seed");

        /// <summary>Marge affichée (le mur suit <see cref="Margin"/> avec l'animation de recul).</summary>
        public float VisualMargin => visualMargin;
        /// <summary>Vrai pendant l'animation de recul après l'éveil d'une rune.</summary>
        public bool Retreating => retreatT < 1f;

        private void Start()
        {
            player = FindAnyObjectByType<FirstPersonController>();
            var gm = GameManager.Instance;
            Stage = gm != null ? gm.State.SolvedCount : 0;
            Margin = gm != null && gm.State.fogMargin >= 0f ? gm.State.fogMargin : startMargin;
            visualMargin = Margin;
            // Ordre de dessin (file de rendu, pas sortingOrder qui passerait avant l'eau) :
            // eau 2990 → anneau arrière 2991 → milieu 2992 → nappe 2993 → avant 2994 → lueurs et textes 3000
            if (skirt != null) { skirtMat = skirt.material; skirtMat.SetFloat(DensityId, skirtDensity); skirtMat.SetFloat(SeedId, 11f); skirtMat.renderQueue = 2993; }
            wallMats = new Material[walls != null ? walls.Length : 0];
            for (int i = 0; i < wallMats.Length; i++)
            {
                if (walls[i] == null) continue;
                wallMats[i] = walls[i].material;
                wallMats[i].SetFloat(SeedId, i * 3.7f);
                wallMats[i].SetFloat(DensityId, wallDensity[Mathf.Min(i, wallDensity.Length - 1)]);
                wallMats[i].renderQueue = i == 0 ? 2994 : 2993 - i;
            }
            if (groundFog != null) groundMat = groundFog.material;
            ground = groundTarget = groundByStage[Stage];
            fogEnd = fogEndTarget = fogEndByStage[Stage];
            opacity = opacityTarget = wallOpacityByStage[Stage];
            ApplyReveal(instant: true);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = fogColor;
            // Partie chargée : on garde le point sûr sauvegardé (le joueur y est replacé par SaveManager)
            if (player != null && (gm == null || !gm.State.hasSafePoint)) SaveSafePoint();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<RuneSolvedEvent>(OnRuneSolved);
            EventBus.Subscribe<RuneResetEvent>(OnRuneReset);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<RuneSolvedEvent>(OnRuneSolved);
            EventBus.Unsubscribe<RuneResetEvent>(OnRuneReset);
        }

        private void OnRuneSolved(RuneSolvedEvent e)
        {
            retreatFrom = visualMargin;
            retreatT = 0f;
            // Le mur revient au moins à la distance du palier (départ, puis +2 niveaux à la 3e rune).
            // Un plancher et non une poussée : une rune éteinte puis rallumée ne repousse pas le brouillard sans fin.
            int st = Mathf.Clamp(e.SolvedCount, 0, 4);
            Margin = Mathf.Min(maxMargin, Mathf.Max(Margin, startMargin + marginBonusByStage[Mathf.Min(st, marginBonusByStage.Length - 1)]));
            SetStage(e.SolvedCount);
        }

        private void OnRuneReset(RuneResetEvent e)
        {
            if (e.ByBear)
            {
                // Le brouillard regagne du terrain (même animation que le recul, en sens inverse)
                retreatFrom = visualMargin;
                retreatT = 0f;
                Margin = Mathf.Max(minMargin, Margin - pushPerRune * 0.5f);
            }
            SetStage(e.SolvedCount);
        }

        private void SetStage(int stage)
        {
            Stage = Mathf.Clamp(stage, 0, 4);
            fogEndTarget = fogEndByStage[Stage];
            opacityTarget = wallOpacityByStage[Stage];
            groundTarget = groundByStage[Mathf.Min(Stage, groundByStage.Length - 1)];
            ApplyReveal(instant: false);
            EventBus.Publish(new FogStageChangedEvent(Stage));
        }

        private void ApplyReveal(bool instant)
        {
            void Show(GameObject[] objs, bool on) { if (objs == null) return; foreach (var o in objs) if (o != null) o.SetActive(on); }
            Show(revealAtStage1, Stage >= 1);
            Show(revealAtStage2, Stage >= 2);
            Show(revealAtStage3, Stage >= 3);
            // Ce qui apparaît émerge de la brume : on part d'un brouillard proche, puis on éloigne sa limite
            if (!instant) fogEnd = Mathf.Min(fogEnd, fogEndByStage[Mathf.Max(0, Stage - 1)]);
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            // Avancée lente tant que l'île n'est pas libérée
            if (Stage < 4 && !GamePause.IsPaused && !GameSession.InMenu)
                Margin = Mathf.Max(minMargin, Margin - creepPerMinute / 60f * dt);
            if (GameManager.Instance != null) GameManager.Instance.State.fogMargin = Margin;

            // Transitions douces des paliers
            fogEnd = Mathf.MoveTowards(fogEnd, fogEndTarget, Mathf.Max(60f, Mathf.Abs(fogEndTarget - fogEnd)) * dt * 0.35f);
            opacity = Mathf.MoveTowards(opacity, opacityTarget, dt * 0.25f);
            ground = Mathf.MoveTowards(ground, groundTarget, dt / Mathf.Max(0.1f, groundFade));
            if (groundFog != null)
            {
                groundFog.enabled = ground > 0.002f && !UnderwaterDive.Active;
                if (groundMat != null) groundMat.SetFloat(GroundDensityId, groundDensity * ground);
            }

            // Recul animé (éveil d'une rune) : le mur rejoint la nouvelle marge en se brassant
            float swirl = 1f;
            if (retreatT < 1f)
            {
                retreatT = Mathf.Min(1f, retreatT + dt / retreatDuration);
                float k = Mathf.SmoothStep(0f, 1f, retreatT);
                visualMargin = Mathf.Lerp(retreatFrom, Margin, k);
                swirl = 1f + (retreatSwirl - 1f) * Mathf.Sin(retreatT * Mathf.PI);
            }
            else visualMargin = Margin;
            if (wallMats.Length > 0 && wallMats[0] != null) phase += dt * wallMats[0].GetFloat(SpeedId) * (swirl - 1f);

            // Banc de nuages : anneaux elliptiques derrière le front
            for (int i = 0; i < wallMats.Length; i++)
            {
                var w = walls[i]; if (w == null) continue;
                float off = wallOffsets[Mathf.Min(i, wallOffsets.Length - 1)];
                float m = visualMargin + off;
                // Hauteur proportionnelle à la distance : le banc garde la même hauteur apparente en reculant
                // (sinon le relief lointain dépasserait au-dessus)
                float grow = (islandSemiAxes.x + m) / (islandSemiAxes.x + startMargin + off);
                w.transform.position = new Vector3(islandCenter.x, -2f, islandCenter.y);
                w.transform.localScale = new Vector3(islandSemiAxes.x + m, wallHeights[Mathf.Min(i, wallHeights.Length - 1)] * Mathf.Max(1f, grow), islandSemiAxes.y + m);
                w.enabled = opacity > 0.005f && !UnderwaterDive.Active;   // vu d'en dessous, le banc ferait des taches blanches
                wallMats[i].SetFloat(OpacityId, opacity);
                wallMats[i].SetFloat(PhaseId, phase);
            }

            if (skirt != null)
            {
                skirt.transform.position = new Vector3(islandCenter.x, skirtHeight, islandCenter.y);
                skirt.transform.localScale = new Vector3(islandSemiAxes.x + visualMargin, 1f, islandSemiAxes.y + visualMargin);
                skirt.enabled = opacity > 0.005f && !UnderwaterDive.Active;
                skirtMat.SetFloat(OpacityId, opacity);
                skirtMat.SetFloat(PhaseId, phase);
            }

            UpdatePlayer(dt);

            // Brouillard global, assombri quand le joueur est dans la brume
            float start = Mathf.Lerp(Mathf.Min(40f, fogEnd * 0.4f), 0f, immersion);
            RenderSettings.fogStartDistance = start;
            RenderSettings.fogEndDistance = Mathf.Lerp(fogEnd, 9f, immersion);
            if (fogVolume != null) fogVolume.weight = immersion;
        }

        /// <summary>Distance elliptique normalisée au mur (1 = sur le mur).</summary>
        public float NormalizedDistance(Vector3 p)
        {
            float a = islandSemiAxes.x + visualMargin, b = islandSemiAxes.y + visualMargin;
            float x = (p.x - islandCenter.x) / a, z = (p.z - islandCenter.y) / b;
            return Mathf.Sqrt(x * x + z * z);
        }

        private void UpdatePlayer(float dt)
        {
            if (player == null || rescuing) return;
            // Plongée de l'épreuve de l'Eau (tornade, flottaison) : ni immersion dans le mur, ni point sûr sous l'eau
            if (UnderwaterDive.Active || (UnderwaterDive.Instance != null && UnderwaterDive.Instance.Busy) || player.Floating)
            {
                immersion = Mathf.MoveTowards(immersion, 0f, dt * 1.5f); inFogTime = 0f; safeTimer = 0f;
                return;
            }
            float d = NormalizedDistance(player.transform.position);
            bool active = Stage < 4;
            float target = active ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.94f, 1.02f, d)) : 0f;
            immersion = Mathf.MoveTowards(immersion, target, dt * 1.5f);

            if (immersion > 0.6f) inFogTime += dt; else inFogTime = Mathf.Max(0f, inFogTime - dt);
            if (inFogTime > timeBeforeRescue) { StartCoroutine(Rescue()); return; }

            // Point sûr : régulièrement, quand le joueur est bien à l'intérieur et au sol
            safeTimer += dt;
            if (safeTimer > 0.75f && d < 0.8f && player.GetComponent<CharacterController>().isGrounded)
            {
                safeTimer = 0f;
                SaveSafePoint();
            }
        }

        private void SaveSafePoint()
        {
            var st = GameManager.Instance != null ? GameManager.Instance.State : null;
            if (st == null) return;
            st.safePoint = player.transform.position;
            st.safeYaw = player.Yaw;
            st.hasSafePoint = true;
        }

        private IEnumerator Rescue()
        {
            rescuing = true;
            player.Block();
            EventBus.Publish(new ScreenFadeEvent(new Color(0.92f, 0.94f, 0.96f), 1f, 1.2f));
            yield return new WaitForSeconds(1.3f);

            var st = GameManager.Instance != null ? GameManager.Instance.State : null;
            if (st != null && st.hasSafePoint)
            {
                // Face à l'intérieur de l'île
                var toCenter = new Vector3(islandCenter.x, 0f, islandCenter.y) - st.safePoint;
                float yaw = Mathf.Atan2(toCenter.x, toCenter.z) * Mathf.Rad2Deg;
                player.Teleport(st.safePoint, yaw, 0f);
            }
            immersion = 0f; inFogTime = 0f;
            yield return new WaitForSeconds(0.4f);
            EventBus.Publish(new ScreenFadeEvent(new Color(0.92f, 0.94f, 0.96f), 0f, 1.6f));
            EventBus.Publish(new PlayerRescuedEvent());
            player.Unblock();
            rescuing = false;
        }

        /// <summary>Le brouillard se dissipe entièrement (fin du jeu).</summary>
        public void Dissipate()
        {
            Stage = 4;
            opacityTarget = 0f;
            groundTarget = 0f;
            fogEndTarget = 3200f;
            ApplyReveal(instant: true);
        }

        // ---------------------------------------------------------------- débogage

        /// <summary>Modifie la marge (débogage : tester l'avancée).</summary>
        public void DebugAddMargin(float meters) { Margin = Mathf.Clamp(Margin + meters, minMargin, maxMargin); visualMargin = Margin; retreatT = 1f; }

        /// <summary>Débogage, captures : brume au sol au niveau voulu, sans transition.</summary>
        public void DebugSetGround(float level) { ground = groundTarget = level; }
    }
}
