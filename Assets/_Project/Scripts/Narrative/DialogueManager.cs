using System.Collections;
using System.Collections.Generic;
using KiriNoShima.Audio;
using KiriNoShima.Core;
using KiriNoShima.UI;
using TMPro;
using UnityEngine;

namespace KiriNoShima.Narrative
{
    /// <summary>
    /// Sous-titres de Sora. Joue les séquences de <see cref="DialogueData"/> en file d'attente, et déclenche
    /// lui-même les répliques liées aux événements du jeu (rune éveillée, porte ouverte, retour du brouillard…).
    /// Voix de Sora (phase 36) : si un clip existe dans Resources/Voice/&lt;fr|en&gt;/&lt;clé&gt; (généré par ElevenLabs,
    /// AgentScripts/elevenlabs/speak-lines.mjs), il est joué avec la réplique, qui reste affichée au moins le temps du clip.
    /// Sans clip, la réplique reste muette. L'option « Taille des sous-titres » agrandit le texte.
    /// </summary>
    public class DialogueManager : MonoBehaviour
    {
        public static DialogueManager Instance { get; private set; }

        [SerializeField] private DialogueData data;

        // File des répliques (LinkedList : un indice demandé passe devant)
        private readonly LinkedList<(string speaker, DialogueData.Line line)> queue = new LinkedList<(string, DialogueData.Line)>();
        private Coroutine runner;
        private CanvasGroup group;
        private TextMeshProUGUI speakerText, lineText;
        private AudioSource voice;

        public bool IsPlaying => runner != null;
        /// <summary>Clé et locuteur de la réplique affichée (null entre deux répliques).</summary>
        public string CurrentKey { get; private set; }
        public string CurrentSpeaker { get; private set; }
        /// <summary>Phase 38 : une réplique écrite de Sora (dlg.*) est affichée → son esprit apparaît.</summary>
        public bool SoraLineShown => IsSoraLine(CurrentSpeaker, CurrentKey);
        /// <summary>Une réplique de Sora est affichée ou attend dans la file (l'esprit reste présent).</summary>
        public bool SoraLinePending
        {
            get
            {
                if (SoraLineShown) return true;
                foreach (var (sp, l) in queue) if (IsSoraLine(sp, l.textKey)) return true;
                return pendingSora;
            }
        }
        private bool pendingSora;   // réplique sortie de la file, pendant son délai d'attente
        private static bool IsSoraLine(string speaker, string key) => speaker == "speaker.sora" && key != null && key.StartsWith("dlg.") && key != "dlg.skip";
        /// <summary>Vrai pendant qu'une réplique doublée est prononcée (l'esprit de Sora s'illumine).</summary>
        public bool Speaking => voice != null && voice.isPlaying;

        /// <summary>Clip de voix d'une réplique dans la langue courante, ou null.</summary>
        public static AudioClip VoiceFor(string textKey)
        {
            if (string.IsNullOrEmpty(textKey) || !textKey.StartsWith("dlg.")) return null;
            var lang = Loc.Current == Loc.Language.English ? "en" : "fr";
            return Resources.Load<AudioClip>($"Voice/{lang}/{textKey}");
        }

        private void Awake()
        {
            Instance = this;
            Build();
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false; voice.spatialBlend = 0f; voice.loop = false; voice.priority = 10;
        }

        private void Start()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.Register(voice, SoundCategory.Sfx, 1f);
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void OnEnable()
        {
            EventBus.Subscribe<RuneSolvedEvent>(OnRune);
            EventBus.Subscribe<DoorOpenedEvent>(OnDoor);
            EventBus.Subscribe<FinalPuzzleSolvedEvent>(OnFinal);
            EventBus.Subscribe<BellRungEvent>(OnBell);
            EventBus.Subscribe<PlayerRescuedEvent>(OnRescue);
            EventBus.Subscribe<EndingStartedEvent>(OnEnding);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<RuneSolvedEvent>(OnRune);
            EventBus.Unsubscribe<DoorOpenedEvent>(OnDoor);
            EventBus.Unsubscribe<FinalPuzzleSolvedEvent>(OnFinal);
            EventBus.Unsubscribe<BellRungEvent>(OnBell);
            EventBus.Unsubscribe<PlayerRescuedEvent>(OnRescue);
            EventBus.Unsubscribe<EndingStartedEvent>(OnEnding);
        }

        // L'histoire de Sora se dévoile dans l'ordre, quelle que soit la rune résolue
        private void OnRune(RuneSolvedEvent e)
        {
            // Rune rallumée après l'ours : Sora ne reparle que quand les quatre brillent de nouveau
            if (e.Rekindled && e.SolvedCount < 4) return;
            Play("rune." + Mathf.Clamp(e.SolvedCount, 1, 4));
        }
        private void OnDoor(DoorOpenedEvent e) => Play("door");
        private void OnFinal(FinalPuzzleSolvedEvent e) => Play("final");
        private void OnBell(BellRungEvent e) => Play("boat");
        private void OnRescue(PlayerRescuedEvent e) => Play("rescue");
        private void OnEnding(EndingStartedEvent e) { Clear(); Play("farewell"); }

        /// <summary>Joue une séquence de dialogues (mise en file d'attente).</summary>
        public void Play(string id)
        {
            var seq = data != null ? data.Get(id) : null;
            if (seq == null) { Debug.LogWarning("[Dialogue] Séquence inconnue : " + id); return; }
            foreach (var l in seq.lines) queue.AddLast((seq.speakerKey, l));
            if (runner == null) runner = StartCoroutine(Run());
        }

        /// <summary>Affiche une réplique ponctuelle (indice) ; <paramref name="urgent"/> : juste après la réplique en cours.</summary>
        public void Say(string textKeyOrText, float duration = 6f, string speakerKey = "speaker.sora", bool urgent = false)
        {
            var item = (speakerKey, new DialogueData.Line { textKey = textKeyOrText, duration = duration, delay = 0f });
            if (urgent) queue.AddFirst(item); else queue.AddLast(item);
            if (runner == null) runner = StartCoroutine(Run());
        }

        /// <summary>Saute la réplique en cours (prologue).</summary>
        public void SkipCurrent() => skip = true;
        private bool skip;

        public void Clear()
        {
            queue.Clear();
            if (runner != null) { StopCoroutine(runner); runner = null; }
            CurrentKey = CurrentSpeaker = null; pendingSora = false;
            if (voice != null) voice.Stop();
            group.alpha = 0f;
        }

        private IEnumerator Run()
        {
            while (queue.Count > 0)
            {
                var (speaker, line) = queue.First.Value; queue.RemoveFirst();
                skip = false;
                pendingSora = IsSoraLine(speaker, line.textKey);
                for (float t = 0; t < line.delay && !skip; t += Time.deltaTime) yield return null;
                CurrentSpeaker = speaker; CurrentKey = line.textKey; pendingSora = false;
                lineText.fontSize = GameSettings.LargeSubtitles ? 42f : 32f;
                speakerText.text = Loc.T(speaker);
                lineText.text = Loc.T(line.textKey);
                var clip = VoiceFor(line.textKey);
                float duration = line.duration;
                if (clip != null) { voice.clip = clip; voice.Play(); duration = Mathf.Max(duration, clip.length + 0.6f); }
                for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 0.35f) { group.alpha = t; yield return null; }
                group.alpha = 1f;
                for (float t = 0.35f; t < duration && !skip; t += Time.deltaTime) yield return null;
                if (skip && voice.isPlaying) voice.Stop();
                for (float t = 1; t > 0f; t -= Time.unscaledDeltaTime / 0.35f) { group.alpha = t; yield return null; }
                group.alpha = 0f;
                CurrentKey = CurrentSpeaker = null;
            }
            runner = null;
        }

        private void Build()
        {
            var canvas = UIKit.Canvas("Subtitles_Canvas", 15, transform);
            var panel = UIKit.Panel("Subtitles", canvas, new Vector2(0, 150), new Vector2(1500, 170), new Color(0.02f, 0.03f, 0.05f, 0.55f));
            var prt = (RectTransform)panel.transform; prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0f);
            panel.raycastTarget = false;
            group = panel.gameObject.AddComponent<CanvasGroup>(); group.alpha = 0f; group.blocksRaycasts = false;
            speakerText = UIKit.Label(panel.transform, "", 26, new Vector2(0, 48), new Vector2(1400, 36), UIKit.Gold);
            lineText = UIKit.Label(panel.transform, "", 32, new Vector2(0, -18), new Vector2(1420, 120), UIKit.Ink);
            Destroy(speakerText.GetComponent<LocalizedText>()); Destroy(lineText.GetComponent<LocalizedText>());
        }
    }
}
