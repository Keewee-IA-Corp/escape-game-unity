using System.Collections;
using UnityEngine;

namespace KiriNoShima.World
{
    /// <summary>
    /// Kitsune, le renard de l'île : un animal d'ambiance, sans rôle dans l'intrigue.
    /// Il se promène au hasard : il choisit un point libre à quelques mètres, y va au pas (parfois au trot),
    /// puis reste debout à regarder autour de lui ou s'assoit un moment, et recommence.
    /// Il est curieux mais farouche : il tourne la tête vers le joueur qui s'approche, et s'enfuit en courant
    /// s'il vient trop près.
    /// Déplacement scripté (pas de NavMesh, comme l'ours) : chaque trajet est vérifié avant le départ
    /// (sol au-dessus de l'eau, pente raisonnable, aucun obstacle solide, hors des zones interdites : maison, étang),
    /// le renard suit la hauteur et la pente du terrain, et s'arrête si quelque chose lui barre la route.
    /// Pas de collision : il ne gêne jamais le joueur et ne capte pas le rayon d'interaction.
    /// </summary>
    public class FoxController : MonoBehaviour
    {
        public enum Mode { Idle, Walking, Trotting, Sitting, Fleeing }

        [SerializeField] private Animator animator;
        [Header("Vitesses (m/s, accordées aux animations à l'échelle du modèle)")]
        [SerializeField] private float walkSpeed = 0.9f;
        [SerializeField] private float runSpeed = 2.9f;
        [SerializeField] private float turnSpeed = 220f;
        [Header("Zone de promenade : ellipse centrée sur l'île")]
        [SerializeField] private Vector3 areaCenter = Vector3.zero;
        [SerializeField] private Vector2 areaRadii = new Vector2(26f, 16.5f);
        [Tooltip("Zones interdites (maison, étang…), en coordonnées monde ; seuls x et z comptent.")]
        [SerializeField] private Bounds[] forbidden = new Bounds[0];
        [Tooltip("Hauteur minimale du sol (m) : le renard reste au sec.")]
        [SerializeField] private float minGround = 0.25f;
        [SerializeField] private float maxSlope = 32f;
        [Tooltip("Rayon du corps pour le contrôle des obstacles (m).")]
        [SerializeField] private float bodyRadius = 0.22f;
        [Tooltip("Détails du terrain trop hauts pour le renard (il y disparaîtrait) : il les contourne. Filtre sur le nom du prefab.")]
        [SerializeField] private string tallDetailFilter = "Lupin";
        [Header("Joueur")]
        [SerializeField] private float noticeDistance = 9f;
        [SerializeField] private float fleeDistance = 3.2f;
        [Tooltip("En fuite, course et animation accélérées de ce facteur.")]
        [SerializeField] private float fleeBoost = 1.5f;

        public Mode Current { get; private set; } = Mode.Idle;
        /// <summary>Point de départ placé par le générateur (sondes).</summary>
        public Vector3 StartPosition { get; private set; }
        public Vector3 Target { get; private set; }
        /// <summary>Vrai une fois Start passé (renard déjà activé au moins une fois).</summary>
        public bool Started { get; private set; }

        private Transform player;
        private Terrain terrain;
        private float yaw;
        private Vector3 groundNormal = Vector3.up;
        private Coroutine routine;
        private float calmUntil;
        private readonly RaycastHit[] hits = new RaycastHit[16];
        private bool[,] tall;            // cases de détails hauts (lupins), [z, x]
        private bool escapeTall;         // trajet en cours de calcul : départ dans les lupins, on les autorise

        private void Start()
        {
            var fpc = FindAnyObjectByType<KiriNoShima.Player.FirstPersonController>();
            if (fpc != null) player = fpc.transform;
            terrain = Terrain.activeTerrain;
            yaw = transform.eulerAngles.y;
            StartPosition = transform.position;
            BuildTallMap();
            Snap(transform.position);
            routine = StartCoroutine(Life());
            Started = true;
        }

        // Réactivé (renard-esprit qui réapparaît) : les coroutines ont été arrêtées avec l'objet
        private void OnEnable()
        {
            if (Started && routine == null) routine = StartCoroutine(Life());
        }

        private void OnDisable() { routine = null; }

        private void BuildTallMap()
        {
            if (terrain == null || string.IsNullOrEmpty(tallDetailFilter)) return;
            var td = terrain.terrainData;
            for (int i = 0; i < td.detailPrototypes.Length; i++)
            {
                var proto = td.detailPrototypes[i].prototype;
                if (proto == null || !proto.name.Contains(tallDetailFilter)) continue;
                var layer = td.GetDetailLayer(0, 0, td.detailWidth, td.detailHeight, i);
                tall ??= new bool[td.detailHeight, td.detailWidth];
                for (int z = 0; z < td.detailHeight; z++)
                    for (int x = 0; x < td.detailWidth; x++)
                        if (layer[z, x] > 0) tall[z, x] = true;
            }
        }

        /// <summary>Vrai si une case de détails hauts se trouve à moins de <paramref name="cells"/> case(s) de p.</summary>
        private bool InTall(Vector3 p, int cells = 0)
        {
            if (tall == null) return false;
            var td = terrain.terrainData; var tp = terrain.transform.position;
            int cx = Mathf.FloorToInt((p.x - tp.x) / td.size.x * td.detailWidth);
            int cz = Mathf.FloorToInt((p.z - tp.z) / td.size.z * td.detailHeight);
            for (int z = cz - cells; z <= cz + cells; z++)
                for (int x = cx - cells; x <= cx + cells; x++)
                    if (z >= 0 && x >= 0 && z < td.detailHeight && x < td.detailWidth && tall[z, x]) return true;
            return false;
        }

        private void Update()
        {
            // Le joueur s'approche trop : fuite (sauf si le renard fuit déjà)
            if (Current != Mode.Fleeing && Time.time >= calmUntil && PlayerDistance() < fleeDistance)
            {
                if (routine != null) StopCoroutine(routine);
                routine = StartCoroutine(FleeThenLive());
            }
        }

        // ---------------------------------------------------------------- comportement

        private IEnumerator Life()
        {
            while (true)
            {
                // Égaré dans les lupins (téléportation, ancienne sauvegarde…) : il en sort d'abord
                if (InTall(transform.position)) { yield return Stroll(trot: false); yield return null; continue; }
                float r = Random.value;
                if (r < 0.55f) yield return Stroll(trot: Random.value < 0.15f);
                else if (r < 0.8f) yield return StandAround(Random.Range(2.5f, 6f));
                else yield return SitDown(Random.Range(5f, 12f));
            }
        }

        private IEnumerator FleeThenLive()
        {
            SetMode(Mode.Fleeing);
            Vector3 away = transform.position - (player != null ? player.position : transform.position - transform.forward);
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = transform.forward;
            // Plusieurs essais : on garde la cible la plus éloignée du joueur (dans un coin étroit,
            // le premier point trouvé peut être court ou à côté de lui)
            Vector3 best = transform.position; float bestD = -1f;
            var from = player != null ? player.position : transform.position;
            for (int k = 0; k < 6; k++)
                if (TryPickTarget(away.normalized, 75f, 6f, 11f, out var c))
                {
                    var dd = c - from; dd.y = 0f;
                    if (dd.magnitude > bestD) { bestD = dd.magnitude; best = c; }
                    if (bestD > 7f) break;
                }
            if (bestD > 0f)
                yield return GoTo(best, runSpeed * fleeBoost, "Run", fleeBoost);
            // Il se retourne pour regarder le joueur à distance, puis reprend sa vie
            yield return StandAround(Random.Range(2f, 4f), keepMode: true);
            calmUntil = Time.time + 1.5f;
            SetMode(Mode.Idle);
            routine = StartCoroutine(Life());
        }

        private IEnumerator Stroll(bool trot)
        {
            if (!TryPickTarget(Quaternion.Euler(0, yaw, 0) * Vector3.forward, 140f, 4f, trot ? 16f : 12f, out var t))
            {
                yield return StandAround(1.5f);
                yield break;
            }
            SetMode(trot ? Mode.Trotting : Mode.Walking);
            yield return GoTo(t, trot ? runSpeed : walkSpeed, trot ? "Run" : "Walk");
        }

        private IEnumerator StandAround(float seconds, bool keepMode = false)
        {
            if (!keepMode) SetMode(Mode.Idle);
            Cross("Idle", 0.25f);
            float lookYaw = yaw + Random.Range(-70f, 70f);
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                // Curieux : il suit le joueur des yeux s'il est assez près, sinon il regarde un peu autour de lui
                float want = PlayerDistance() < noticeDistance ? YawTo(player.position) : lookYaw;
                Turn(want, turnSpeed * 0.35f);
                Snap(transform.position);
                yield return null;
            }
        }

        private IEnumerator SitDown(float seconds)
        {
            SetMode(Mode.Sitting);
            Cross("Sit", 0.2f);
            yield return Wait(0.5f);
            Cross("SitIdle", 0.15f);
            float t = 0f, nextBreak = Random.Range(2.5f, 5f);
            while (t < seconds)
            {
                if (t >= nextBreak)
                {
                    Cross("SitBreak", 0.25f);        // il se gratte / regarde autour
                    yield return Wait(2f); t += 2f;
                    Cross("SitIdle", 0.25f);
                    nextBreak = t + Random.Range(4f, 8f);
                }
                t += Time.deltaTime;
                yield return null;
            }
            Cross("StandUp", 0.15f);
            yield return Wait(0.5f);
        }

        private IEnumerator GoTo(Vector3 target, float speed, string anim, float animSpeed = 1f)
        {
            Target = target;
            float stuck = 0f, lastDist = float.MaxValue;
            while (true)
            {
                var flat = target - transform.position; flat.y = 0f;
                float dist = flat.magnitude;
                if (dist < 0.25f) break;

                float want = YawTo(target);
                Turn(want, turnSpeed * (speed > walkSpeed ? 1.4f : 1f));
                float angle = Mathf.Abs(Mathf.DeltaAngle(yaw, want));

                // Il avance sur la ligne droite vérifiée au départ (le corps la rejoint en tournant).
                // Quelque chose barre cette ligne (joueur, ours, objet) : il renonce à ce point.
                var along = flat / dist;
                if (Blocked(along, Mathf.Min(0.7f, dist))) break;

                if (angle < 60f)
                {
                    Cross(anim, 0.2f, animSpeed);
                    float step = Mathf.Min(speed * Time.deltaTime * Mathf.Lerp(1f, 0.3f, angle / 60f), dist);
                    Snap(transform.position + along * step);
                }
                else Cross("Walk", 0.2f);   // demi-tour en marchant sur place

                // Garde-fou : aucun progrès pendant 2 s → il abandonne ce point
                if (dist < lastDist - 0.05f) { lastDist = dist; stuck = 0f; }
                else if ((stuck += Time.deltaTime) > 2f) break;
                yield return null;
            }
            Cross("Idle", 0.3f);
        }

        // ---------------------------------------------------------------- choix d'un point

        /// <summary>
        /// Cherche un point accessible en ligne droite, dans un cône autour de <paramref name="dir"/>
        /// (élargi progressivement si rien ne convient).
        /// </summary>
        private bool TryPickTarget(Vector3 dir, float halfAngle, float minDist, float maxDist, out Vector3 target)
        {
            const int tries = 40, wide = 15;
            for (int i = 0; i < tries; i++)
            {
                // Après les premiers essais : toutes directions, et des pas de plus en plus courts (coin étroit)
                bool narrow = i >= wide;
                float spread = narrow ? 180f : halfAngle;
                float near = narrow ? 1.5f : minDist;
                float far = narrow ? Mathf.Lerp(maxDist, 2.5f, (i - wide) / (float)(tries - 1 - wide)) : maxDist;
                var d = Quaternion.Euler(0, Random.Range(-spread, spread), 0) * dir;
                var p = transform.position + d * Random.Range(near, far);
                if (PathClear(transform.position, p)) { target = Ground(p); return true; }
            }
            target = transform.position;
            return false;
        }

        /// <summary>Vrai si le renard peut aller de <paramref name="a"/> à <paramref name="b"/> en ligne droite.</summary>
        public bool PathClear(Vector3 a, Vector3 b)
        {
            // Il reste visible : pas de halte dans les lupins (ni juste à côté), pas de traversée,
            // sauf pour en sortir s'il s'y trouve déjà
            escapeTall = InTall(a);
            if (!Allowed(b) || InTall(b, 1)) return false;
            var flat = b - a; flat.y = 0f;
            float len = flat.magnitude;
            if (len < 0.01f) return true;
            var dir = flat / len;
            // Sol tout du long : au sec, hors zones interdites, pente raisonnable
            for (float s = 0.25f; s < len; s += 0.25f)
                if (!Allowed(a + dir * s)) return false;
            // Obstacles solides (rochers, troncs, murs, ours…) à hauteur du corps
            return !Blocked(dir, len, a);
        }

        private bool Allowed(Vector3 p)
        {
            var q = p - areaCenter;
            if ((q.x * q.x) / (areaRadii.x * areaRadii.x) + (q.z * q.z) / (areaRadii.y * areaRadii.y) > 1f) return false;
            foreach (var f in forbidden)
                if (p.x > f.min.x && p.x < f.max.x && p.z > f.min.z && p.z < f.max.z) return false;
            if (terrain == null) return true;
            var g = Ground(p);
            if (g.y < minGround) return false;
            if (!escapeTall && InTall(p)) return false;
            return Vector3.Angle(Normal(p), Vector3.up) <= maxSlope;
        }

        private bool Blocked(Vector3 dir, float distance, Vector3? from = null)
        {
            var o = Ground(from ?? transform.position);
            var p1 = o + Vector3.up * (bodyRadius + 0.12f);
            var p2 = o + Vector3.up * 0.55f;
            int n = Physics.CapsuleCastNonAlloc(p1, p2, bodyRadius, dir, hits, distance, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = hits[i].collider;
                if (c is TerrainCollider || c.transform.IsChildOf(transform)) continue;
                if (hits[i].distance <= 0f && hits[i].point == Vector3.zero) continue;   // départ à cheval sur un objet : ignoré
                return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- outils

        private Vector3 Ground(Vector3 p)
        {
            if (terrain != null) p.y = terrain.SampleHeight(p) + terrain.transform.position.y;
            return p;
        }

        private Vector3 Normal(Vector3 p)
        {
            if (terrain == null) return Vector3.up;
            var td = terrain.terrainData; var tp = terrain.transform.position;
            return td.GetInterpolatedNormal((p.x - tp.x) / td.size.x, (p.z - tp.z) / td.size.z);
        }

        /// <summary>Pose le renard au sol, incliné selon la pente (lissée).</summary>
        private void Snap(Vector3 p)
        {
            groundNormal = Vector3.Slerp(groundNormal, Normal(p), 1f - Mathf.Exp(-8f * Time.deltaTime));
            transform.SetPositionAndRotation(Ground(p), Quaternion.FromToRotation(Vector3.up, groundNormal) * Quaternion.Euler(0, yaw, 0));
        }

        private void Turn(float wantYaw, float speed) => yaw = Mathf.MoveTowardsAngle(yaw, wantYaw, speed * Time.deltaTime);

        private float YawTo(Vector3 p)
        {
            var d = p - transform.position;
            return d.x * d.x + d.z * d.z < 1e-4f ? yaw : Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        }

        private float PlayerDistance()
        {
            if (player == null) return float.MaxValue;
            var d = player.position - transform.position; d.y = 0f;
            return d.magnitude;
        }

        private string currentAnim;
        private void Cross(string state, float fade, float speed = 1f)
        {
            if (animator == null) return;
            animator.speed = speed;
            if (currentAnim == state) return;
            currentAnim = state;
            animator.CrossFadeInFixedTime(state, fade);
        }

        private void SetMode(Mode m) => Current = m;

        // Temps de jeu (s'arrête en pause, timeScale = 0)
        private static IEnumerator Wait(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; }

        // ---------------------------------------------------------------- sondes

        /// <summary>
        /// Place le renard (sondes, débogage) et relance sa vie depuis ce point ;
        /// <paramref name="strollNow"/> : il commence par une promenade (au lieu d'une activité au hasard).
        /// </summary>
        public void DebugTeleport(Vector3 p, bool strollNow = false)
        {
            if (routine != null) StopCoroutine(routine);
            SetMode(Mode.Idle);
            Snap(p);
            // pas de traînée « téléportée » (renards-esprits)
            foreach (var t in GetComponentsInChildren<TrailRenderer>()) t.Clear();
            foreach (var ps in GetComponentsInChildren<ParticleSystem>()) ps.Clear();
            routine = StartCoroutine(strollNow ? StrollThenLive() : Life());
        }

        /// <summary>Sondes et captures : le renard reste debout sur place (le joueur proche le fait fuir quand même).</summary>
        public void DebugHold(float facingYaw)
        {
            if (routine != null) StopCoroutine(routine);
            routine = null;
            SetMode(Mode.Idle);
            yaw = facingYaw;
            Snap(transform.position);
            Cross("Idle", 0.2f);
        }

        private IEnumerator StrollThenLive()
        {
            yield return Stroll(trot: false);
            routine = StartCoroutine(Life());
        }
    }
}
