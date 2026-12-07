using UnityEngine;

namespace KiriNoShima.World
{
    /// <summary>
    /// Vie du décor sous-marin (actif seulement sous l'eau) : algues et anémones qui ondulent,
    /// reflets (caustiques) et surface vue d'en dessous qui glissent, rayons de lumière qui oscillent.
    /// </summary>
    public class UnderwaterLife : MonoBehaviour
    {
        [SerializeField] private Transform[] swaying;
        [SerializeField] private float swayAngle = 9f;
        [SerializeField] private Renderer[] scrolling;   // matériaux dupliqués au démarrage (l'asset n'est pas modifié)
        [SerializeField] private Vector2[] scrollSpeed;
        [SerializeField] private Transform[] rays;

        private Quaternion[] baseRot, rayRot;
        private float[] seed;
        private Material[] mats;

        private void Awake()
        {
            baseRot = new Quaternion[swaying != null ? swaying.Length : 0];
            seed = new float[baseRot.Length];
            for (int i = 0; i < baseRot.Length; i++) { baseRot[i] = swaying[i].localRotation; seed[i] = i * 1.37f; }
            mats = new Material[scrolling != null ? scrolling.Length : 0];
            for (int i = 0; i < mats.Length; i++) if (scrolling[i] != null) mats[i] = scrolling[i].material;
            rayRot = new Quaternion[rays != null ? rays.Length : 0];
            for (int i = 0; i < rayRot.Length; i++) rayRot[i] = rays[i].localRotation;
        }

        private void Update()
        {
            float t = Time.time;
            for (int i = 0; i < baseRot.Length; i++)
            {
                if (swaying[i] == null) continue;
                float a = Mathf.Sin(t * 0.8f + seed[i]) * swayAngle, b = Mathf.Sin(t * 0.55f + seed[i] * 2f) * swayAngle * 0.6f;
                swaying[i].localRotation = baseRot[i] * Quaternion.Euler(a, 0f, b);
            }
            for (int i = 0; i < mats.Length; i++)
                if (mats[i] != null) mats[i].SetTextureOffset("_BaseMap", scrollSpeed[i] * t);
            for (int i = 0; i < rayRot.Length; i++)
                if (rays[i] != null) rays[i].localRotation = rayRot[i] * Quaternion.Euler(Mathf.Sin(t * 0.3f + i) * 2.5f, 0f, Mathf.Sin(t * 0.23f + i * 2f) * 2.5f);
        }
    }
}
