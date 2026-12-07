using System.Collections;
using KiriNoShima.Audio;
using KiriNoShima.Core;
using KiriNoShima.Interaction;
using KiriNoShima.Narrative;
using KiriNoShima.Player;
using UnityEngine;

namespace KiriNoShima.World
{
    /// <summary>
    /// Kuma, l'ours qui dort devant la maison. Il compte le temps de jeu actif (pas en pause, ni dans un menu,
    /// une inspection ou le prologue) et se réveille toutes les <see cref="interval"/> secondes :
    /// - 1er réveil : il avertit le joueur (les runes actives troublent son sommeil), puis se rendort ;
    /// - ensuite : s'il y a des runes actives, il grogne et éteint la DERNIÈRE activée (le code reste acquis,
    ///   la rune se rallume à la pierre) ; une rune allumée depuis moins de <see cref="grace"/> s est épargnée :
    ///   il attend qu'elle ait cet âge pour se réveiller ;
    /// - sans rune active, il fait un petit tour devant la maison (points <see cref="patrol"/>) et revient dormir.
    /// Une fois la porte de la maison ouverte, il dort pour de bon.
    /// Déplacement scripté (pas de NavMesh) : il suit la hauteur du terrain et s'arrête si le joueur lui barre la route.
    /// </summary>
    public class BearController : MonoBehaviour, IInteractable
    {
        public enum Mode { Asleep, Awake, Extinguishing, Patrolling, Returning, Done }

        [SerializeField] private Animator animator;
        [SerializeField] private Transform[] patrol;
        [SerializeField] private AudioSource snore;
        [Tooltip("Ronflement enregistré (boucle). Sans clip, un ronflement synthétisé est utilisé.")]
        [SerializeField] private AudioClip snoreClip;
        [Tooltip("Temps de jeu actif entre deux réveils (s).")]
        [SerializeField] private float interval = 120f;
        [Tooltip("Une rune allumée depuis moins longtemps (s) n'est pas éteinte : l'ours attend.")]
        [SerializeField] private float grace = 60f;
        [SerializeField] private float walkSpeed = 1.15f;
        [SerializeField] private float turnSpeed = 110f;

        public Mode Current { get; private set; } = Mode.Asleep;
        /// <summary>Sondes automatiques : l'ours ne compte plus le temps (remis à zéro à chaque lancement).</summary>
        public static bool FrozenForTests;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => FrozenForTests = false;
        public float Interval => interval;
        public Vector3 HomePosition => homePos;

        private Vector3 homePos;
        private Quaternion homeRot;
        private FirstPersonController player;
        private Prologue prologue;
        private Terrain terrain;

        public string Prompt => Loc.T("prompt.examine");
        public bool CanInteract => isActiveAndEnabled;

        private GameState State => GameManager.Instance != null ? GameManager.Instance.State : null;

        private void Start()
        {
            homePos = transform.position; homeRot = transform.rotation;
            player = FindAnyObjectByType<FirstPersonController>();
            prologue = FindAnyObjectByType<Prologue>();
            terrain = Terrain.activeTerrain;
            Cross("Sleep", 0f);
            if (snore != null) { snore.clip = snoreClip != null ? snoreClip : SynthAudio.Snore(); snore.loop = true; snore.Play(); }
            if (State != null && State.doorOpened) Current = Mode.Done;
        }

        public void Interact(PlayerInteractor interactor)
        {
            string key = Current == Mode.Done ? "msg.bear.asleep_for_good" : Current == Mode.Asleep ? "msg.bear.sleeping" : "msg.bear.awake";
            EventBus.Publish(new ShowMessageEvent(Loc.T(key)));
        }

        /// <summary>Le temps de l'ours ne s'écoule que lorsque le joueur joue vraiment.</summary>
        private bool Counting =>
            !FrozenForTests && !GamePause.IsPaused && !GameSession.InMenu && !UIState.ModalOpen
            && (prologue == null || !prologue.Running) && player != null && !player.IsBlocked && !UnderwaterDive.Active;

        private void Update()
        {
            var st = State;
            if (st == null || Current != Mode.Asleep) return;
            if (st.doorOpened) { SetMode(Mode.Done); return; }
            if (!Counting) return;
            st.bearTimer += Time.deltaTime;
            if (st.bearTimer >= interval && ReadyToAct())
            {
                st.bearTimer = 0f;
                StartCoroutine(Cycle());
            }
        }

        private bool ReadyToAct()
        {
            var gm = GameManager.Instance;
            if (!State.bearWarned) return true;
            var last = gm.LastAwake;
            return last == null || gm.AwakeAge(last.Value) >= grace;
        }

        private IEnumerator Cycle()
        {
            var gm = GameManager.Instance; var st = State;
            SetMode(Mode.Awake);
            SetSnore(false);
            Cross("Sit");
            AudioManager.PlayAt(SynthAudio.Growl(), transform.position + Vector3.up, 0.55f, 0.08f, 30f);
            yield return Wait(1.6f);

            var dm = DialogueManager.Instance;
            if (!st.bearWarned)
            {
                st.bearWarned = true;
                dm?.Say("bear.warn.1", 5f, "speaker.kuma", urgent: true);
                dm?.Say("bear.warn.2", 6.5f, "speaker.kuma");
                dm?.Say("bear.warn.3", 3f, "speaker.kuma");
                yield return WaitDialogue(20f);
            }
            else if (gm.LastAwake != null)
            {
                SetMode(Mode.Extinguishing);
                Cross("Buff", 0.2f);
                AudioManager.PlayAt(SynthAudio.Growl(), transform.position + Vector3.up, 0.9f, 0.05f, 45f);
                yield return Wait(0.9f);
                var e = gm.ExtinguishLastRune();
                if (e != null)
                {
                    string of = Loc.T("element.of." + e.Value);
                    EventBus.Publish(new ShowMessageEvent(Loc.F("msg.rune.extinguished", of), 6f));
                    dm?.Say(Loc.F("bear.extinguish", of), 5.5f, "speaker.kuma", urgent: true);
                }
                yield return Wait(1.2f);
                Cross("Sit");
                yield return WaitDialogue(10f);
            }
            else
            {
                dm?.Say("bear.patrol", 4.5f, "speaker.kuma", urgent: true);
                yield return Wait(1.2f);
                Cross("Idle");
                yield return Wait(0.8f);
                SetMode(Mode.Patrolling);
                if (patrol != null) foreach (var p in patrol) if (p != null) yield return WalkTo(p.position);
                SetMode(Mode.Returning);
                yield return WalkTo(homePos, giveUp: false);   // il rentre toujours chez lui, quitte à attendre
                transform.position = homePos;
                yield return TurnTo(homeRot);
                Cross("Sit");
                yield return Wait(1.2f);
            }

            Cross("Sleep", 0.8f);
            yield return Wait(1f);
            SetSnore(true);
            SetMode(st.doorOpened ? Mode.Done : Mode.Asleep);
        }

        // ---------------------------------------------------------------- déplacement

        private IEnumerator WalkTo(Vector3 target, bool giveUp = true)
        {
            float blocked = 0f;
            while (true)
            {
                var flat = target - transform.position; flat.y = 0f;
                if (flat.magnitude < 0.2f) break;
                var want = Quaternion.LookRotation(flat.normalized);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, want, turnSpeed * Time.deltaTime);
                float angle = Quaternion.Angle(transform.rotation, want);

                // Le joueur barre la route : l'ours attend (puis, en promenade, renonce à ce point au bout de 6 s)
                bool playerAhead = false;
                if (player != null)
                {
                    var toP = player.transform.position - transform.position; toP.y = 0f;
                    playerAhead = toP.magnitude < 2.6f && Vector3.Dot(toP.normalized, transform.forward) > 0.3f;
                }
                if (playerAhead)
                {
                    Cross("Idle", 0.3f);
                    blocked += Time.deltaTime;
                    if (giveUp && blocked > 6f) yield break;
                    yield return null;
                    continue;
                }
                blocked = 0f;
                if (angle < 40f)
                {
                    Cross("Walk", 0.3f);
                    float step = Mathf.Min(walkSpeed * Time.deltaTime, flat.magnitude);
                    var p = transform.position + transform.forward * step;
                    if (terrain != null) p.y = terrain.SampleHeight(p) + terrain.transform.position.y;
                    transform.position = p;
                }
                else Cross("Idle", 0.3f);   // demi-tour sur place
                yield return null;
            }
        }

        private IEnumerator TurnTo(Quaternion rot)
        {
            while (Quaternion.Angle(transform.rotation, rot) > 1f)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, rot, turnSpeed * Time.deltaTime);
                yield return null;
            }
            transform.rotation = rot;
        }

        // ---------------------------------------------------------------- outils

        private string currentAnim;
        private void Cross(string state, float fade = 0.4f)
        {
            if (animator == null || currentAnim == state) return;
            currentAnim = state;
            animator.CrossFadeInFixedTime(state, fade);
        }

        private void SetSnore(bool on)
        {
            if (snore == null) return;
            if (on && !snore.isPlaying) snore.Play();
            if (!on) snore.Stop();
        }

        private void SetMode(Mode m)
        {
            if (Current == m) return;
            Current = m;
            EventBus.Publish(new BearStateChangedEvent(m.ToString()));
        }

        // Temps de jeu (s'arrête en pause, timeScale = 0)
        private static IEnumerator Wait(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; }

        private static IEnumerator WaitDialogue(float max)
        {
            for (float t = 0; t < max && DialogueManager.Instance != null && DialogueManager.Instance.IsPlaying; t += Time.deltaTime) yield return null;
        }

        // ---------------------------------------------------------------- débogage et sondes

        /// <summary>Réveille l'ours au prochain instant (débogage, sondes). <paramref name="warned"/> : saute l'avertissement.</summary>
        public void DebugWakeNow(bool? warned = null)
        {
            var st = State; if (st == null) return;
            if (warned.HasValue) st.bearWarned = warned.Value;
            st.bearTimer = interval;
        }

        /// <summary>Change le délai de grâce (sondes).</summary>
        public void DebugSetGrace(float seconds) => grace = seconds;
    }
}
