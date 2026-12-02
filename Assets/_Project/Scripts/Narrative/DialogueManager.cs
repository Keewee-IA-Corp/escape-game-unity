using System.Collections;
using System.Collections.Generic;
using KiriNoShima.Core;
using KiriNoShima.UI;
using TMPro;
using UnityEngine;

namespace KiriNoShima.Narrative
{
    /// <summary>
    /// Sous-titres de Sora. Joue les séquences de <see cref="DialogueData"/> en file d'attente, et déclenche
    /// lui-même les répliques liées aux événements du jeu (rune éveillée, porte ouverte, retour du brouillard…).
    /// La voix de Sora n'est pas doublée : les sous-titres sont la seule trace de ses paroles ;
    /// l'option « Taille des sous-titres » les agrandit.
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

        public bool IsPlaying => runner != null;

        private void Awake()
        {
            Instance = this;
            Build();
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
            group.alpha = 0f;
        }

        private IEnumerator Run()
        {
            while (queue.Count > 0)
            {
                var (speaker, line) = queue.First.Value; queue.RemoveFirst();
                skip = false;
                for (float t = 0; t < line.delay && !skip; t += Time.deltaTime) yield return null;
                lineText.fontSize = GameSettings.LargeSubtitles ? 42f : 32f;
                speakerText.text = Loc.T(speaker);
                lineText.text = Loc.T(line.textKey);
                for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 0.35f) { group.alpha = t; yield return null; }
                group.alpha = 1f;
                for (float t = 0; t < line.duration && !skip; t += Time.deltaTime) yield return null;
                for (float t = 1; t > 0f; t -= Time.unscaledDeltaTime / 0.35f) { group.alpha = t; yield return null; }
                group.alpha = 0f;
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
