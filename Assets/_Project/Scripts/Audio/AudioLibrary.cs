using UnityEngine;

namespace KiriNoShima.Audio
{
    /// <summary>Sons enregistrés (Kenney, CC0) : pas, carnet, tissu, bois, pierre. Les autres sons sont synthétisés.</summary>
    [CreateAssetMenu(menuName = "Kiri no Shima/Bibliothèque audio", fileName = "AudioLibrary")]
    public class AudioLibrary : ScriptableObject
    {
        [Header("Pas")]
        public AudioClip[] stepWood;
        public AudioClip[] stepGrass;
        public AudioClip[] stepStone;
        public AudioClip[] stepTatami;

        [Header("Carnet et objets")]
        public AudioClip bookOpen;
        public AudioClip bookClose;
        public AudioClip[] bookFlip;
        public AudioClip[] cloth;

        [Header("Bois et pierre")]
        public AudioClip[] creak;
        public AudioClip[] plank;
        public AudioClip[] stone;

        public static AudioClip Pick(AudioClip[] clips) =>
            clips == null || clips.Length == 0 ? null : clips[Random.Range(0, clips.Length)];
    }
}
