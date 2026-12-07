using System.Collections;
using KiriNoShima.Core;
using KiriNoShima.Narrative;
using KiriNoShima.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KiriNoShima.World
{
    /// <summary>
    /// Cinématique de fin (caméra scriptée, sans Cinemachine) : le joueur s'assoit dans la barque,
    /// qui s'éloigne de l'île ; le brouillard se dissipe entièrement, la montagne apparaît en pleine lumière ;
    /// Sora fait ses adieux. Fondu au blanc, puis scène « Ending » (écran de fin).
    /// </summary>
    public class EndingCinematic : MonoBehaviour
    {
        [SerializeField] private float duration = 26f;
        [SerializeField] private float distance = 55f;
        [SerializeField] private Vector3 lookTarget = new Vector3(60f, 60f, 200f);   // entre l'île et la montagne
        [SerializeField] private string endingScene = "Ending";
        [Header("Départ du voilier")]
        [Tooltip("Sillage : traînée blanche couchée sur l'eau derrière la coque.")]
        [SerializeField] private TrailRenderer wake;
        [Tooltip("Écume à la proue (émise au mètre parcouru).")]
        [SerializeField] private ParticleSystem bowFoam;
        [Tooltip("Voile : se gonfle doucement (échelle sur x) pendant le départ.")]
        [SerializeField] private Transform sail;
        [SerializeField] private float sailBillow = 0.9f;

        [Header("Adieux de Sora (phase 38)")]
        [Tooltip("Taille de l'esprit sur le ponton, en multiple de sa taille d'oiseau (0,3 m) : il doit rester visible depuis la barque.")]
        [SerializeField] private float soraScale = 3.5f;
        [Tooltip("Décalage latéral par rapport à l'axe du ponton (m).")]
        [SerializeField] private float soraSide = 0f;

        public bool Running { get; private set; }
        public Vector3 SoraSpot { get; private set; }
        public TrailRenderer Wake => wake;
        public Transform Sail => sail;

        public void Begin(Transform boat, Transform dock)
        {
            if (Running) return;
            Running = true;
            StartCoroutine(Play(boat, dock));
        }

        private IEnumerator Play(Transform boat, Transform dock)
        {
            // Sora attend au bord du ponton et fait ses adieux pendant que la barque s'éloigne (voix non atténuée : source 2D)
            var sora = SoraSpirit.Instance;
            if (sora != null) { SoraSpot = DockEdge(boat, dock); sora.Anchor(SoraSpot, soraScale); }
            EventBus.Publish(new EndingStartedEvent());
            var player = FindAnyObjectByType<FirstPersonController>();
            var cam = Camera.main.transform;
            player.Block();
            player.GetComponent<CharacterController>().enabled = false;
            player.enabled = false;

            // Le joueur s'installe à l'arrière de la barque
            EventBus.Publish(new ScreenFadeEvent(Color.black, 0.6f, 0.6f));
            yield return new WaitForSeconds(0.6f);
            player.transform.SetParent(boat, true);
            player.transform.localPosition = new Vector3(0f, 0.2f, -1.55f);   // à la poupe du voilier, près de la barre
            player.transform.localRotation = Quaternion.identity;
            cam.localPosition = new Vector3(0, 1.05f, 0);   // assis
            EventBus.Publish(new ScreenFadeEvent(Color.black, 0f, 1.2f));

            var fog = FindAnyObjectByType<FogController>();
            if (fog != null) fog.Dissipate();
            // L'île dit au revoir : comètes des quatre lanternes et explosions de lumière au-dessus de la maison
            var fireworks = GetComponent<RuneFireworks>();
            if (fireworks != null) fireworks.Begin();

            // La barque s'éloigne vers le large en décrivant une courbe ; la caméra regarde l'île et la montagne
            var outward = dock.forward; outward.y = 0; outward.Normalize();
            var side = Vector3.Cross(Vector3.up, outward);
            Vector3 p0 = boat.position, p1 = p0 + outward * distance * 0.5f, p2 = p0 + outward * distance + side * distance * 0.35f;
            var startRot = boat.rotation;
            if (wake != null) { wake.Clear(); wake.emitting = true; }
            if (bowFoam != null) bowFoam.Play();
            var sailScale = sail != null ? sail.localScale : Vector3.one;
            for (float t = 0; t < 1f; t += Time.deltaTime / duration)
            {
                // La voile se gonfle au départ, puis respire un peu avec le vent
                if (sail != null)
                {
                    float billow = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 5f));
                    float puff = 1f + sailBillow * billow + 0.12f * billow * Mathf.Sin(Time.time * 1.3f);
                    sail.localScale = new Vector3(sailScale.x * puff, sailScale.y, sailScale.z);
                }
                float k = Mathf.SmoothStep(0, 1, t);
                var a = Vector3.Lerp(p0, p1, k); var b = Vector3.Lerp(p1, p2, k);
                var pos = Vector3.Lerp(a, b, k);
                var tangent = (b - a).sqrMagnitude > 1e-4f ? (b - a).normalized : outward;
                boat.position = new Vector3(pos.x, p0.y + 0.05f * Mathf.Sin(Time.time * 1.1f), pos.z);
                boat.rotation = Quaternion.Slerp(startRot, Quaternion.LookRotation(tangent, Vector3.up), Mathf.Clamp01(t * 3f));
                // Le regard se tourne vers l'île, puis vers la montagne qui se dévoile
                // … sauf pendant les adieux : on regarde Sora sur le ponton
                var target = sora != null && sora.Anchored && sora.Visible ? sora.transform.position + Vector3.up * 0.15f * soraScale : lookTarget;
                var look = Quaternion.LookRotation((target - cam.position).normalized, Vector3.up);
                cam.rotation = Quaternion.Slerp(cam.rotation, look, Time.deltaTime * 0.8f);

                yield return null;
            }

            // Fin : fondu au blanc et écran de fin
            var gm = GameManager.Instance;
            GameResult.Record(gm != null ? gm.State : null);
            EventBus.Publish(new ScreenFadeEvent(Color.white, 1f, 2.5f));
            yield return new WaitForSeconds(2.8f);
            SceneManager.LoadScene(endingScene);
        }

        // Bout du ponton côté barque, sur l'axe des planches : on trouve le ponton sous la barque à quai,
        // puis on marche de son centre vers la barque tant qu'il y a des planches.
        private Vector3 DockEdge(Transform boat, Transform dock)
        {
            var outward = dock.forward; outward.y = 0f; outward.Normalize();
            float water = dock.position.y;
            Collider deck = null;
            for (float d = 0f; d < 12f && deck == null; d += 0.2f)
                foreach (var h in Physics.RaycastAll(dock.position - outward * d + Vector3.up * 4f, Vector3.down, 8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    if (!h.transform.IsChildOf(boat) && h.point.y > water + 0.15f) { deck = h.collider; break; }
            if (deck == null) return dock.position - outward * 3f + Vector3.up * 0.5f;
            var c = deck.bounds.center;
            // Axe des planches : l'axe local du ponton (avant ou côté) le plus aligné avec la direction de la barque
            var toBoat = dock.position - c; toBoat.y = 0f; toBoat.Normalize();
            var axis = Vector3.zero; float best = -1f;
            foreach (var v in new[] { deck.transform.forward, -deck.transform.forward, deck.transform.right, -deck.transform.right })
            {
                var f = v; f.y = 0f; f.Normalize();
                float dot = Vector3.Dot(f, toBoat);
                if (dot > best) { best = dot; axis = f; }
            }
            var side = Vector3.Cross(Vector3.up, axis);
            var top = c; float last = 0f;
            for (float d = 0f; d < 30f; d += 0.1f)
            {
                var p = c + axis * d + side * soraSide;
                if (!deck.Raycast(new Ray(new Vector3(p.x, c.y + 6f, p.z), Vector3.down), out var hit, 12f)) break;
                top = hit.point; last = d;
            }
            var spot = c + axis * Mathf.Max(0f, last - 0.6f) + side * soraSide;
            return new Vector3(spot.x, top.y, spot.z);
        }
    }
}
