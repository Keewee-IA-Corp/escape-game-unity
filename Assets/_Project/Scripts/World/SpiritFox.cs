using KiriNoShima.Core;
using UnityEngine;

namespace KiriNoShima.World
{
    /// <summary>
    /// Renard-esprit d'une rune (kitsune à trois queues), posé sur un <see cref="FoxController"/>.
    /// - Queues supplémentaires : chaînes d'os copiées de la queue d'origine (maillage généré par BuildFox),
    ///   ouvertes en éventail ; elles reprennent à chaque image le mouvement animé de la queue d'origine,
    ///   avec un léger balancement propre à chacune.
    /// - Lueur liée à la rune de son élément : pelage, bout des queues et yeux émissifs, petite lumière,
    ///   traînée spectrale et étincelles dans son sillage. Elle s'allume quand la rune s'éveille,
    ///   s'éteint si la rune est éteinte (par l'ours) ou réinitialisée.
    /// - Invisible au début du jeu : <see cref="SpiritFoxSpawner"/> le fait apparaître près de sa pierre runique
    ///   quand la rune s'éveille (<see cref="Appear"/> : il grandit dans une gerbe d'étincelles, lueur pleine).
    /// </summary>
    public class SpiritFox : MonoBehaviour
    {
        [System.Serializable]
        public class ExtraTail
        {
            public Transform[] bones;          // copie de la chaîne Tail1..Tail6
            public float yaw;                  // ouverture de l'éventail (°, autour de la verticale du renard)
            public float pitch;                // relevée (°)
            public float phase;                // décalage du balancement
        }

        [SerializeField] private Element element = Element.Water;
        [Tooltip("Couleur de l'esprit (lumière, traînées) ; le pelage est recoloré dans la texture.")]
        [SerializeField] private Color color = new Color(0.3f, 0.65f, 1f);
        [SerializeField] private SkinnedMeshRenderer body;
        [SerializeField] private Transform[] tail;             // chaîne d'origine Tail1..Tail6
        [SerializeField] private ExtraTail[] extraTails = new ExtraTail[0];
        [SerializeField] private float swayDegrees = 7f;
        [SerializeField] private float swaySpeed = 1.6f;

        [Header("Lueur")]
        [Tooltip("Intensité de l'émission (pelage, bout des queues, yeux) quand la rune est active.")]
        [SerializeField] private float emission = 3f;
        [Tooltip("Lueur résiduelle quand la rune dort (0 = pelage seul, sans lueur).")]
        [SerializeField] private float dormantEmission = 0f;
        [SerializeField] private float fadeSeconds = 1.5f;
        [SerializeField] private Light glowLight;
        [SerializeField] private float lightIntensity = 1.2f;
        [SerializeField] private TrailRenderer[] trails = new TrailRenderer[0];
        [SerializeField] private ParticleSystem sparks;

        public Element Element => element;
        public Color Color => color;
        /// <summary>Niveau de la lueur (0 éteinte, 1 pleine).</summary>
        public float Level => level;

        private float level, target;
        private Vector3 lastPos;
        private float speed;
        private bool forced;
        private bool appearing;
        private float appearT = 1f;
        private MaterialPropertyBlock mpb;
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        private void Awake() => mpb = new MaterialPropertyBlock();

        private void OnEnable()
        {
            EventBus.Subscribe<RuneSolvedEvent>(OnSolved);
            EventBus.Subscribe<RuneResetEvent>(OnReset);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<RuneSolvedEvent>(OnSolved);
            EventBus.Unsubscribe<RuneResetEvent>(OnReset);
        }

        private void Start()
        {
            lastPos = transform.position;
            if (appearing) return;   // apparition en cours (Appear appelé juste après l'activation)
            target = level = RuneActive() ? 1f : 0f;
            ApplyGlow(true);
        }

        /// <summary>Apparition : le renard grandit en quelques instants dans une gerbe d'étincelles, sa lueur s'allume.</summary>
        public void Appear()
        {
            appearing = true;
            appearT = 0f;
            level = 0f;
            target = forced ? target : (RuneActive() ? 1f : 0f);
            transform.localScale = Vector3.one * 0.05f;
            lastPos = transform.position;
            ApplyGlow(true);
            if (sparks != null) sparks.Emit(60);
        }

        /// <summary>Vrai pendant l'animation d'apparition.</summary>
        public bool Appearing => appearT < 1f;

        private bool RuneActive() => GameManager.Instance != null && GameManager.Instance.IsSolved(element);
        private void OnSolved(RuneSolvedEvent e) { if (e.Element == element && !forced) target = 1f; }
        private void OnReset(RuneResetEvent e) { if (e.Element == element && !forced) target = 0f; }

        private void LateUpdate()
        {
            if (appearT < 1f)
            {
                appearT = Mathf.Min(1f, appearT + Time.deltaTime / 1.4f);
                // léger dépassement puis retour à la taille normale
                float k = 1f - Mathf.Pow(1f - appearT, 3f);
                transform.localScale = Vector3.one * Mathf.Max(0.05f, k * (1f + 0.12f * Mathf.Sin(appearT * Mathf.PI)));
                if (sparks != null && Random.value < 0.5f) sparks.Emit(2);
                if (appearT >= 1f) { appearing = false; transform.localScale = Vector3.one; }
                ApplyGlow(false);
            }
            DriveTails();
            // vitesse lissée : les traînées ne naissent que lorsqu'il se déplace (pas en pivotant sur place)
            if (Time.deltaTime > 0f)
            {
                var d = transform.position - lastPos; d.y = 0f;
                speed = Mathf.Lerp(speed, d.magnitude / Time.deltaTime, 1f - Mathf.Exp(-6f * Time.deltaTime));
                lastPos = transform.position;
                bool emit = level > 0.05f && speed > 0.15f;
                foreach (var tr in trails) if (tr != null) tr.emitting = emit;
            }
            if (!Mathf.Approximately(level, target))
            {
                level = Mathf.MoveTowards(level, target, Time.deltaTime / fadeSeconds);
                ApplyGlow(false);
            }
            else if (glowLight != null && level > 0f)
                glowLight.intensity = lightIntensity * level * (1f + 0.08f * Mathf.Sin(Time.time * 2.3f));
        }

        // ---------------------------------------------------------------- queues

        private void DriveTails()
        {
            if (tail == null || tail.Length == 0) return;
            float t = Time.time * swaySpeed;
            // Axe de l'éventail : perpendiculaire à la queue et au côté du renard, pour écarter les queues
            // sur les côtés quelle que soit la posture (queue pendante, relevée ou posée au sol)
            var dir = (tail[Mathf.Min(2, tail.Length - 1)].position - tail[0].position).normalized;
            var side = transform.right;
            var axis = Vector3.Cross(dir, side);
            if (axis.sqrMagnitude < 1e-4f) axis = transform.up;
            axis.Normalize();
            foreach (var x in extraTails)
            {
                if (x.bones == null || x.bones.Length != tail.Length) continue;
                // Racine : même articulation que la queue d'origine, écartée en éventail et un peu relevée
                var fan = Quaternion.AngleAxis(x.yaw, axis) * Quaternion.AngleAxis(-x.pitch, side);
                x.bones[0].SetPositionAndRotation(tail[0].position, fan * tail[0].rotation);
                // Segments : mouvement animé de l'original + balancement propre (onde qui remonte vers le bout)
                for (int i = 1; i < tail.Length; i++)
                {
                    float s = swayDegrees * Mathf.Sin(t + x.phase - i * 0.55f) * (i / (float)tail.Length);
                    x.bones[i].localPosition = tail[i].localPosition;
                    x.bones[i].localRotation = tail[i].localRotation * Quaternion.Euler(0f, s, s * 0.5f);
                }
            }
        }

        // ---------------------------------------------------------------- lueur

        private void ApplyGlow(bool immediate)
        {
            // éclat supplémentaire pendant l'apparition
            float e = Mathf.Lerp(dormantEmission, emission, level) * (1f + 1.5f * (1f - appearT));
            if (body != null)
            {
                body.GetPropertyBlock(mpb);
                mpb.SetColor(EmissionColor, Color.white * e);
                body.SetPropertyBlock(mpb);
            }
            if (glowLight != null)
            {
                glowLight.enabled = level > 0.01f;
                glowLight.intensity = lightIntensity * level;
            }
            bool on = level > 0.05f;
            foreach (var tr in trails)
            {
                if (tr == null) continue;
                if (!on) tr.emitting = false;
                if (!on && immediate) tr.Clear();
                // un peu plus saturé que la couleur de l'élément : sur l'herbe verte, la traînée garde sa teinte
                var c = Color.Lerp(color, SaturatedOf(color), 0.5f);
                tr.startColor = new Color(c.r, c.g, c.b, 0.7f * level);
                tr.endColor = new Color(c.r, c.g, c.b, 0f);
            }
            if (sparks != null)
            {
                var em = sparks.emission; em.enabled = on;
                if (!on && immediate) sparks.Clear();
            }
        }

        /// <summary>Même teinte, saturation et luminosité maximales.</summary>
        private static Color SaturatedOf(Color c)
        {
            Color.RGBToHSV(c, out float h, out _, out _);
            return Color.HSVToRGB(h, 1f, 1f);
        }

        // ---------------------------------------------------------------- sondes et débogage

        /// <summary>Force la lueur (1 allumée, 0 éteinte), sans fondu ; null rend la main à la rune.</summary>
        public void DebugSetGlow(float? value)
        {
            forced = value.HasValue;
            target = level = value ?? (RuneActive() ? 1f : 0f);
            ApplyGlow(true);
        }
    }
}
