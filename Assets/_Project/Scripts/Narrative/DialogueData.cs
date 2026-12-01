using System;
using UnityEngine;

namespace KiriNoShima.Narrative
{
    /// <summary>
    /// Répliques de Sora, rangées en séquences nommées (« intro », « rune.1 »…).
    /// Chaque ligne référence une clé de la table de localisation, avec une durée et un délai avant affichage.
    /// </summary>
    [CreateAssetMenu(menuName = "Kiri no Shima/Dialogues", fileName = "DialogueData")]
    public class DialogueData : ScriptableObject
    {
        [Serializable]
        public class Line
        {
            public string textKey;
            [Tooltip("Durée d'affichage (s).")] public float duration = 5f;
            [Tooltip("Attente avant cette ligne (s).")] public float delay = 0.3f;
        }

        [Serializable]
        public class Sequence
        {
            public string id;
            public string speakerKey = "speaker.sora";
            public Line[] lines;
        }

        public Sequence[] sequences;

        public Sequence Get(string id) => Array.Find(sequences ?? Array.Empty<Sequence>(), s => s.id == id);

        /// <summary>Contenu par défaut (utilisé par le générateur pour créer l'asset).</summary>
        public static Sequence[] Defaults()
        {
            Sequence S(string id, params (string key, float dur, float delay)[] lines) => new Sequence
            {
                id = id,
                lines = Array.ConvertAll(lines, l => new Line { textKey = l.key, duration = l.dur, delay = l.delay })
            };
            return new[]
            {
                S("intro", ("dlg.intro.1", 4.5f, 2.5f), ("dlg.intro.2", 6.5f, 0.6f), ("dlg.intro.3", 7f, 0.6f), ("dlg.intro.4", 6f, 0.6f)),
                S("rune.1", ("dlg.rune.1", 7f, 4.5f)),
                S("rune.2", ("dlg.rune.2", 7f, 4.5f)),
                S("rune.3", ("dlg.rune.3", 7f, 4.5f)),
                S("rune.4", ("dlg.rune.4", 7f, 6f)),
                S("door", ("dlg.door", 7f, 1.5f)),
                S("final", ("dlg.final", 5f, 3.5f)),
                S("boat", ("dlg.boat", 6f, 8f)),
                S("rescue", ("dlg.rescue", 5.5f, 0.8f)),
                S("farewell", ("dlg.farewell.1", 7f, 4f), ("dlg.farewell.2", 9f, 1.5f)),
            };
        }
    }
}
