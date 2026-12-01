using KiriNoShima.Core;
using KiriNoShima.Interaction;
using KiriNoShima.World;
using UnityEngine;

namespace KiriNoShima.Audio
{
    /// <summary>
    /// Effets sonores liés aux événements du jeu (sans que les systèmes se connaissent) :
    /// éveil d'une rune, sceau qui se déchire, porte coulissante, fragment, carnet, examen d'un objet, erreur.
    /// Les gestes des énigmes (lotus, lanterne, pierre, roue) jouent leur son directement via <see cref="AudioManager"/>.
    /// </summary>
    public class SfxDirector : MonoBehaviour
    {
        private Transform door;

        private void Start()
        {
            var d = FindAnyObjectByType<MainDoor>();
            door = d != null ? d.transform : null;
        }

        private void OnEnable()
        {
            EventBus.Subscribe<RuneSolvedEvent>(OnRune);
            EventBus.Subscribe<SealBrokenEvent>(OnSeal);
            EventBus.Subscribe<DoorOpenedEvent>(OnDoor);
            EventBus.Subscribe<FragmentObtainedEvent>(OnFragment);
            EventBus.Subscribe<NotebookToggledEvent>(OnNotebook);
            EventBus.Subscribe<ClueFoundEvent>(OnClue);
            EventBus.Subscribe<InspectionEvent>(OnInspect);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<RuneSolvedEvent>(OnRune);
            EventBus.Unsubscribe<SealBrokenEvent>(OnSeal);
            EventBus.Unsubscribe<DoorOpenedEvent>(OnDoor);
            EventBus.Unsubscribe<FragmentObtainedEvent>(OnFragment);
            EventBus.Unsubscribe<NotebookToggledEvent>(OnNotebook);
            EventBus.Unsubscribe<ClueFoundEvent>(OnClue);
            EventBus.Unsubscribe<InspectionEvent>(OnInspect);
        }

        private static AudioLibrary Lib => AudioManager.Instance != null ? AudioManager.Instance.Library : null;

        private void OnRune(RuneSolvedEvent e)
        {
            var stone = System.Array.Find(FindObjectsByType<RuneStone>(), r => r.Element == e.Element);
            var pos = stone != null ? stone.transform.position : Camera.main.transform.position;
            AudioManager.PlayAt(SynthAudio.Boom(), pos, 0.9f, 0f, 60f);
            AudioManager.PlayAt(SynthAudio.Bell(1320f, 3f), pos + Vector3.up * 1.5f, 0.45f, 0f, 60f);
        }

        private void OnSeal(SealBrokenEvent e)
        {
            if (door != null) AudioManager.PlayAt(SynthAudio.PaperTear(), door.position + Vector3.up * 1.2f, 0.7f, 0.08f, 40f);
        }

        private void OnDoor(DoorOpenedEvent e)
        {
            if (door == null) return;
            AudioManager.PlayAt(SynthAudio.SlideWood(), door.position + Vector3.up, 0.8f, 0.03f);
            AudioManager.PlayAt(AudioLibrary.Pick(Lib?.creak), door.position + Vector3.up * 1.5f, 0.35f, 0.05f);
        }

        private void OnFragment(FragmentObtainedEvent e) => AudioManager.Play2D(SynthAudio.Bell(1760f, 1.6f), 0.25f);
        private void OnClue(ClueFoundEvent e) => AudioManager.Play2D(AudioLibrary.Pick(Lib?.bookFlip), 0.4f, SoundCategory.Sfx, 0.08f);
        private void OnNotebook(NotebookToggledEvent e) => AudioManager.Play2D(e.Open ? Lib?.bookOpen : Lib?.bookClose, 0.6f, SoundCategory.UI);

        // Prendre l'objet en main / le reposer : froissement de tissu ou de papier
        private void OnInspect(InspectionEvent e) =>
            AudioManager.Play2D(AudioLibrary.Pick(Lib?.cloth), e.Active ? 0.5f : 0.3f, SoundCategory.Sfx, 0.08f);
    }
}
