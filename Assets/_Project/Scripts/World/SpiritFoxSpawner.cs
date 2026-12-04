using KiriNoShima.Core;
using UnityEngine;

namespace KiriNoShima.World
{
    /// <summary>
    /// Fait apparaître les renards-esprits : invisibles au début du jeu, chacun apparaît près de sa pierre runique
    /// peu après l'éveil de la rune (le kanji s'illumine d'abord). Une fois apparu, il reste sur l'île :
    /// si l'ours éteint la rune, seule sa lueur s'éteint (voir <see cref="SpiritFox"/>).
    /// Les renards sont des enfants désactivés, posés par le générateur à leur point d'apparition.
    /// </summary>
    public class SpiritFoxSpawner : MonoBehaviour
    {
        [SerializeField] private SpiritFox[] foxes = new SpiritFox[0];
        [Tooltip("Délai entre l'éveil de la rune et l'apparition du renard (s).")]
        [SerializeField] private float appearDelay = 1.6f;

        private Vector3[] spawns;
        private Quaternion[] spawnRot;
        private float[] pendingAt;

        /// <summary>Renard-esprit d'un élément (actif ou non).</summary>
        public SpiritFox Fox(Element e)
        {
            foreach (var f in foxes) if (f != null && f.Element == e) return f;
            return null;
        }

        /// <summary>Point d'apparition d'un élément.</summary>
        public Vector3 Spawn(Element e)
        {
            for (int i = 0; i < foxes.Length; i++) if (foxes[i] != null && foxes[i].Element == e) return spawns[i];
            return Vector3.zero;
        }

        private void Awake()
        {
            spawns = new Vector3[foxes.Length];
            spawnRot = new Quaternion[foxes.Length];
            pendingAt = new float[foxes.Length];
            for (int i = 0; i < foxes.Length; i++)
            {
                if (foxes[i] == null) continue;
                spawns[i] = foxes[i].transform.position;
                spawnRot[i] = foxes[i].transform.rotation;
                pendingAt[i] = -1f;
            }
        }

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
            // Partie chargée : les renards des runes déjà résolues sont là (même si l'ours a éteint leur rune)
            var gm = GameManager.Instance;
            for (int i = 0; i < foxes.Length; i++)
                if (foxes[i] != null)
                    foxes[i].gameObject.SetActive(gm != null && (gm.HasCode(foxes[i].Element) || gm.IsSolved(foxes[i].Element)));
        }

        private void OnSolved(RuneSolvedEvent e)
        {
            for (int i = 0; i < foxes.Length; i++)
                if (foxes[i] != null && foxes[i].Element == e.Element && !foxes[i].gameObject.activeSelf && pendingAt[i] < 0f)
                    pendingAt[i] = Time.time + appearDelay;
        }

        private void OnReset(RuneResetEvent e)
        {
            if (e.ByBear) return;   // éteinte par l'ours : le renard reste, sa lueur s'éteint
            // Rune remise à zéro (débogage, sondes) : le renard disparaît
            for (int i = 0; i < foxes.Length; i++)
                if (foxes[i] != null && foxes[i].Element == e.Element)
                {
                    pendingAt[i] = -1f;
                    foxes[i].gameObject.SetActive(false);
                }
        }

        private void Update()
        {
            for (int i = 0; i < foxes.Length; i++)
            {
                if (pendingAt[i] < 0f || Time.time < pendingAt[i]) continue;
                pendingAt[i] = -1f;
                Show(i);
            }
        }

        private void Show(int i)
        {
            var fox = foxes[i];
            var fc = fox.GetComponent<FoxController>();
            fox.transform.SetPositionAndRotation(spawns[i], spawnRot[i]);
            fox.gameObject.SetActive(true);
            if (fc != null && fc.Started) fc.DebugTeleport(spawns[i]);   // déjà apparu une fois : repart du point d'apparition
            fox.Appear();
        }

        // ---------------------------------------------------------------- sondes

        /// <summary>Sondes : apparition immédiate (sans le délai).</summary>
        public void DebugAppearNow(Element e)
        {
            for (int i = 0; i < foxes.Length; i++)
                if (foxes[i] != null && foxes[i].Element == e) { pendingAt[i] = -1f; Show(i); }
        }
    }
}
