using UnityEngine;

namespace KiriNoShima.World
{
    /// <summary>
    /// Respiration lente d'une lueur (cristaux de la grotte de la Terre) : l'émission des matériaux visés et l'intensité
    /// des lumières associées montent et descendent doucement (période de quelques secondes).
    /// Les matériaux sont dupliqués au démarrage (les fichiers du projet ne sont pas modifiés en jeu).
    /// Coût : un SetColor par matériau et par image, aucun calcul par objet.
    /// </summary>
    public class EmissionPulse : MonoBehaviour
    {
        [Tooltip("Matériaux émissifs à faire respirer (remplacés par une copie sur les rendus de roots).")]
        [SerializeField] private Material[] targets;
        [Tooltip("Groupes d'objets dont les rendus utilisent ces matériaux.")]
        [SerializeField] private Transform[] roots;
        [SerializeField] private Light[] lights;
        [SerializeField] private float period = 5f;
        [Tooltip("Amplitude de l'émission (0,35 = ±35 %).")]
        [SerializeField, Range(0f, 1f)] private float depth = 0.35f;
        [Tooltip("Amplitude des lumières, en fraction de celle de l'émission.")]
        [SerializeField, Range(0f, 1f)] private float lightShare = 0.35f;

        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private Material[] copies;
        private Color[] baseEmission;
        private float[] baseIntensity;

        public float Phase { get; private set; }

        private void Start()
        {
            if (targets == null) targets = new Material[0];
            copies = new Material[targets.Length];
            baseEmission = new Color[targets.Length];
            for (int i = 0; i < targets.Length; i++)
            {
                if (targets[i] == null) continue;
                copies[i] = new Material(targets[i]) { name = targets[i].name + " (pulse)" };
                baseEmission[i] = targets[i].GetColor(EmissionId);
            }
            if (roots != null)
                foreach (var root in roots)
                {
                    if (root == null) continue;
                    foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                    {
                        var mats = r.sharedMaterials; bool changed = false;
                        for (int k = 0; k < mats.Length; k++)
                        {
                            int idx = System.Array.IndexOf(targets, mats[k]);
                            if (idx >= 0 && copies[idx] != null) { mats[k] = copies[idx]; changed = true; }
                        }
                        if (changed) r.sharedMaterials = mats;
                    }
                }
            if (lights == null) lights = new Light[0];
            baseIntensity = new float[lights.Length];
            for (int i = 0; i < lights.Length; i++) if (lights[i] != null) baseIntensity[i] = lights[i].intensity;
        }

        private void Update()
        {
            // Respiration : sinus adouci (plus de temps aux extrêmes), décalage aléatoire évité pour rester synchrone
            float s = Mathf.Sin(Time.time * Mathf.PI * 2f / Mathf.Max(0.5f, period));
            Phase = s;
            float k = 1f + depth * s;
            for (int i = 0; i < copies.Length; i++) if (copies[i] != null) copies[i].SetColor(EmissionId, baseEmission[i] * k);
            float kl = 1f + depth * lightShare * s;
            for (int i = 0; i < lights.Length; i++) if (lights[i] != null) lights[i].intensity = baseIntensity[i] * kl;
        }

        private void OnDestroy()
        {
            if (copies == null) return;
            foreach (var c in copies) if (c != null) Destroy(c);
        }
    }
}
