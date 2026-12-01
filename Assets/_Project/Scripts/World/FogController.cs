using System.Collections;
using KiriNoShima.Core;
using KiriNoShima.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace KiriNoShima.World
{
    /// <summary>
    /// Le Kiri, brouillard de l'oubli.
    /// - Un mur de brume en anneau elliptique entoure l'île, à <see cref="Margin"/> mètres au-delà du rivage.
    /// - Il avance lentement (la marge diminue), et chaque rune éveillée le repousse nettement.
    /// - Paliers (nombre de runes) : le brouillard s'éclaircit et révèle le paysage dans l'ordre
    ///   falaises → forêt → montagne, puis se dissipe.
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
        [SerializeField] private float maxMargin = 120f;

        [Header("Mur de brume")]
        [SerializeField] private Renderer wall;
        [SerializeField] private float wallHeight = 45f;
        [SerializeField] private float[] wallOpacityByStage = { 0.97f, 0.8f, 0.6f, 0.38f, 0f };

        [Header("Brouillard global (distance de fin, m) par palier")]
        [SerializeField] private float[] fogEndByStage = { 95f, 480f, 760f, 1300f, 1700f };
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

        private FirstPersonController player;
        private float fogEnd, fogEndTarget, opacity, opacityTarget;
        private float immersion, inFogTime, safeTimer;
        private bool rescuing;
        private Material wallMat;
        private static readonly int OpacityId = Shader.PropertyToID("_Opacity");

        private void Start()
        {
            player = FindAnyObjectByType<FirstPersonController>();
            var gm = GameManager.Instance;
            Stage = gm != null ? gm.State.SolvedCount : 0;
            Margin = gm != null && gm.State.fogMargin >= 0f ? gm.State.fogMargin : startMargin;
            if (wall != null) wallMat = wall.material;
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
            Margin = Mathf.Min(maxMargin, Margin + pushPerRune);
            SetStage(e.SolvedCount);
        }

        private void OnRuneReset(RuneResetEvent e) => SetStage(e.SolvedCount);

        private void SetStage(int stage)
        {
            Stage = Mathf.Clamp(stage, 0, 4);
            fogEndTarget = fogEndByStage[Stage];
            opacityTarget = wallOpacityByStage[Stage];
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

            // Mur de brume : anneau elliptique à la marge courante
            if (wall != null)
            {
                wall.transform.position = new Vector3(islandCenter.x, -2f, islandCenter.y);
                wall.transform.localScale = new Vector3(islandSemiAxes.x + Margin, wallHeight, islandSemiAxes.y + Margin);
                wall.enabled = opacity > 0.005f;
                if (wallMat != null) wallMat.SetFloat(OpacityId, opacity);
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
            float a = islandSemiAxes.x + Margin, b = islandSemiAxes.y + Margin;
            float x = (p.x - islandCenter.x) / a, z = (p.z - islandCenter.y) / b;
            return Mathf.Sqrt(x * x + z * z);
        }

        private void UpdatePlayer(float dt)
        {
            if (player == null || rescuing) return;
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
            fogEndTarget = 3200f;
            ApplyReveal(instant: true);
        }

        // ---------------------------------------------------------------- débogage

        /// <summary>Modifie la marge (débogage : tester l'avancée).</summary>
        public void DebugAddMargin(float meters) => Margin = Mathf.Clamp(Margin + meters, minMargin, maxMargin);
    }
}
