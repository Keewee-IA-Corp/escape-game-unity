using UnityEngine;

namespace KiriNoShima.World
{
    /// <summary>
    /// Banc de poissons sous le ponton : chaque poisson (enfant) tourne autour du centre du banc sur une orbite
    /// légèrement ondulée, tête dans le sens de la nage. Poisson construit par code : la queue (enfant « Tail ») bat.
    /// Poisson animé (modèle Fish Alive avec Animator) : son animation de nage tourne, nage et virage pilotés ici.
    /// </summary>
    public class FishSchool : MonoBehaviour
    {
        [SerializeField] private Vector3 radii = new Vector3(2.5f, 0.4f, 1.6f);
        [SerializeField] private float speed = 0.35f;          // tours par 10 s environ (rad/s)
        [SerializeField] private float tailBeat = 9f;

        private Transform[] fish;
        private float[] phase, offR, offY, rate;
        private Transform[] tails;
        private Animator[] anims;
        private static readonly int SwimSpeed = Animator.StringToHash("swimSpeed"), Turn = Animator.StringToHash("turn");

        private void Awake()
        {
            int n = transform.childCount;
            fish = new Transform[n]; tails = new Transform[n]; anims = new Animator[n];
            phase = new float[n]; offR = new float[n]; offY = new float[n]; rate = new float[n];
            var rnd = new System.Random(name.GetHashCode());
            for (int i = 0; i < n; i++)
            {
                fish[i] = transform.GetChild(i);
                tails[i] = fish[i].Find("Tail");
                anims[i] = fish[i].GetComponentInChildren<Animator>();
                phase[i] = (float)rnd.NextDouble() * Mathf.PI * 2f * 0.35f + i * 0.21f;   // regroupés : un vrai banc
                offR[i] = 0.75f + (float)rnd.NextDouble() * 0.45f;
                offY[i] = ((float)rnd.NextDouble() - 0.5f) * 2f;
                rate[i] = 0.9f + (float)rnd.NextDouble() * 0.2f;
            }
        }

        private void OnEnable()
        {
            if (anims == null) return;
            for (int i = 0; i < anims.Length; i++)
            {
                if (anims[i] == null) continue;
                anims[i].SetFloat(SwimSpeed, 0.8f + 0.2f * rate[i]);
                anims[i].SetFloat(Turn, 0.5f);
                anims[i].Play("Swim", 0, (i * 0.37f) % 1f);
            }
        }

        private void Update()
        {
            float t = Time.time;
            for (int i = 0; i < fish.Length; i++)
            {
                float a = phase[i] + t * speed * rate[i];
                Vector3 P(float x) => new Vector3(Mathf.Cos(x) * radii.x * offR[i], Mathf.Sin(x * 2f + i) * radii.y + offY[i] * radii.y, Mathf.Sin(x) * radii.z * offR[i]);
                var p = P(a); var q = P(a + 0.05f);
                fish[i].localPosition = p;
                var dir = transform.TransformDirection(q - p);
                if (dir.sqrMagnitude > 1e-6f) fish[i].rotation = Quaternion.LookRotation(dir, Vector3.up);
                if (tails[i] != null) tails[i].localRotation = Quaternion.Euler(0f, Mathf.Sin(t * tailBeat * rate[i] + i) * 28f, 0f);
            }
        }
    }
}
