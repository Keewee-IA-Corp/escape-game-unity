using System.Collections;
using KiriNoShima.Core;
using KiriNoShima.Interaction;
using KiriNoShima.Player;
using UnityEngine;

namespace KiriNoShima.World
{
    /// <summary>
    /// La barque lumineuse. Cachée dans le brouillard ; quand la clochette sonne (<see cref="BellRungEvent"/>),
    /// un gong résonne et la barque glisse jusqu'au ponton sud-est. Le joueur peut alors monter à bord
    /// (<see cref="EndingCinematic"/>).
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class BoatSummoner : MonoBehaviour, IInteractable
    {
        [SerializeField] private Transform boat;
        [SerializeField] private Transform arrival;
        [SerializeField] private Light lanternLight;
        [SerializeField] private float travelTime = 14f;
        [SerializeField] private float startDistance = 70f;
        [SerializeField] private EndingCinematic cinematic;

        private AudioSource gong;
        private Vector3 hiddenPos;
        private bool arrived, boarding;

        public string Prompt => "Monter à bord";
        public bool CanInteract => arrived && !boarding && isActiveAndEnabled;

        private void Awake()
        {
            gong = GetComponent<AudioSource>();
            gong.playOnAwake = false; gong.spatialBlend = 0.4f; gong.volume = 1f;
            var outward = arrival.forward; outward.y = 0; outward.Normalize();
            hiddenPos = arrival.position + outward * startDistance;
            boat.position = hiddenPos;
            boat.rotation = Quaternion.LookRotation(-outward, Vector3.up);
            boat.gameObject.SetActive(false);
            if (lanternLight != null) lanternLight.enabled = false;
        }

        private void Start() => gong.clip = KiriNoShima.Audio.SynthAudio.Gong();

        private void OnEnable() => EventBus.Subscribe<BellRungEvent>(OnBell);
        private void OnDisable() => EventBus.Unsubscribe<BellRungEvent>(OnBell);

        private void OnBell(BellRungEvent e) => StartCoroutine(Arrive());

        private IEnumerator Arrive()
        {
            yield return new WaitForSeconds(0.9f);
            gong.Play();
            EventBus.Publish(new ShowMessageEvent("Un gong lointain répond à la clochette… Quelque chose approche sur le lac, au sud-est.", 6f));
            yield return new WaitForSeconds(1.5f);
            boat.gameObject.SetActive(true);
            if (lanternLight != null) lanternLight.enabled = true;
            var target = arrival.position;
            for (float t = 0; t < 1f; t += Time.deltaTime / travelTime)
            {
                float k = 1f - Mathf.Pow(1f - t, 2.2f);   // ralentit à l'approche
                var p = Vector3.Lerp(hiddenPos, target, k);
                p.y = target.y + 0.06f * Mathf.Sin(Time.time * 1.3f);
                boat.position = p;
                yield return null;
            }
            boat.position = target;
            arrived = true;
            EventBus.Publish(new BoatArrivedEvent());
            EventBus.Publish(new ShowMessageEvent("Une barque lumineuse attend au bout de la passerelle sud-est.", 5f));
            // Léger tangage à quai
            while (!boarding)
            {
                boat.position = target + Vector3.up * 0.05f * Mathf.Sin(Time.time * 1.2f);
                boat.rotation = Quaternion.LookRotation(-arrival.forward, Vector3.up) * Quaternion.Euler(1.2f * Mathf.Sin(Time.time * 0.9f), 0, 1.5f * Mathf.Sin(Time.time * 1.1f));
                yield return null;
            }
        }

        public void Interact(PlayerInteractor interactor)
        {
            boarding = true;
            cinematic.Begin(boat, arrival);
        }

        /// <summary>Fait venir la barque tout de suite (débogage).</summary>
        public void DebugSummon() => EventBus.Publish(new BellRungEvent());
    }
}
