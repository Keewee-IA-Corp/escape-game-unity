using System.Collections;
using KiriNoShima.Core;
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

        public bool Running { get; private set; }

        public void Begin(Transform boat, Transform dock)
        {
            if (Running) return;
            Running = true;
            StartCoroutine(Play(boat, dock));
        }

        private IEnumerator Play(Transform boat, Transform dock)
        {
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
            player.transform.localPosition = new Vector3(0f, 0.05f, -0.9f);
            player.transform.localRotation = Quaternion.identity;
            cam.localPosition = new Vector3(0, 1.05f, 0);   // assis
            EventBus.Publish(new ScreenFadeEvent(Color.black, 0f, 1.2f));

            var fog = FindAnyObjectByType<FogController>();
            if (fog != null) fog.Dissipate();

            // La barque s'éloigne vers le large en décrivant une courbe ; la caméra regarde l'île et la montagne
            var outward = dock.forward; outward.y = 0; outward.Normalize();
            var side = Vector3.Cross(Vector3.up, outward);
            Vector3 p0 = boat.position, p1 = p0 + outward * distance * 0.5f, p2 = p0 + outward * distance + side * distance * 0.35f;
            var startRot = boat.rotation;
            bool farewell1 = false, farewell2 = false;
            for (float t = 0; t < 1f; t += Time.deltaTime / duration)
            {
                float k = Mathf.SmoothStep(0, 1, t);
                var a = Vector3.Lerp(p0, p1, k); var b = Vector3.Lerp(p1, p2, k);
                var pos = Vector3.Lerp(a, b, k);
                var tangent = (b - a).sqrMagnitude > 1e-4f ? (b - a).normalized : outward;
                boat.position = new Vector3(pos.x, p0.y + 0.05f * Mathf.Sin(Time.time * 1.1f), pos.z);
                boat.rotation = Quaternion.Slerp(startRot, Quaternion.LookRotation(tangent, Vector3.up), Mathf.Clamp01(t * 3f));
                // Le regard se tourne vers l'île, puis vers la montagne qui se dévoile
                var look = Quaternion.LookRotation((lookTarget - cam.position).normalized, Vector3.up);
                cam.rotation = Quaternion.Slerp(cam.rotation, look, Time.deltaTime * 0.8f);

                if (!farewell1 && t > 0.15f) { farewell1 = true; EventBus.Publish(new ShowMessageEvent("« Le Kiri se retire, voyageur. Regarde : l'île respire à nouveau. »", 7f)); }
                if (!farewell2 && t > 0.5f) { farewell2 = true; EventBus.Publish(new ShowMessageEvent("« Je suis cette île, et cette île se souvient de toi désormais. Va. »", 9f)); }
                yield return null;
            }

            // Fin : fondu au blanc et écran de fin
            var gm = GameManager.Instance;
            GameResult.Record(gm != null ? gm.State : null);
            EventBus.Publish(new ScreenFadeEvent(Color.white, 1f, 2.5f));
            yield return new WaitForSeconds(2.8f);
            SceneManager.LoadScene(endingScene);
        }
    }
}
