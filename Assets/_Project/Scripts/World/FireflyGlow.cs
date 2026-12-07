using UnityEngine;

namespace KiriNoShima.World
{
    /// <summary>
    /// Lucioles autour du cerisier au rouleau : plus nombreuses et plus vives quand la brume est au sol,
    /// discrètes quand elle s'est levée. Ne touche qu'au taux d'émission et à l'alpha des nouvelles lucioles.
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public class FireflyGlow : MonoBehaviour
    {
        [SerializeField] private float rateInFog = 7f;
        [SerializeField, Range(0f, 1f)] private float clearFactor = 0.4f;
        private ParticleSystem ps;
        private FogController fog;
        private Color baseColor;

        public float Level { get; private set; } = 1f;

        private void Start()
        {
            ps = GetComponent<ParticleSystem>();
            baseColor = ps.main.startColor.color;
            fog = FindAnyObjectByType<FogController>();
        }

        private void Update()
        {
            float g = fog != null ? Mathf.Clamp01(fog.GroundLevel) : 1f;
            Level = Mathf.MoveTowards(Level, Mathf.Lerp(clearFactor, 1f, g), Time.deltaTime * 0.3f);
            var em = ps.emission; em.rateOverTime = rateInFog * Level;
            var main = ps.main; var c = baseColor; c.a *= Mathf.Lerp(0.55f, 1f, Level); main.startColor = c;
        }
    }
}
