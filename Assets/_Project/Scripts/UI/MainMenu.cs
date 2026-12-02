using System.Collections;
using KiriNoShima.Core;
using KiriNoShima.Player;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace KiriNoShima.UI
{
    /// <summary>
    /// Menu principal, affiché par-dessus l'île au lancement du jeu : une caméra tourne lentement autour de l'île
    /// dans la brume (avec une profondeur de champ douce, réservée au menu et à la cinématique).
    /// Chaque choix recharge la scène dans le bon mode (<see cref="GameSession.Launch"/>) : nouvelle partie, continuer, défi.
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        public static MainMenu Instance { get; private set; }

        [SerializeField] private Vector3 orbitCenter = new Vector3(0f, 3f, 3f);
        [SerializeField] private Vector2 orbitRadii = new Vector2(40f, 30f);   // à l'intérieur du mur de brume
        [SerializeField] private float orbitHeight = 9f;
        [SerializeField] private float orbitSpeed = 1.6f;   // degrés par seconde
        [Tooltip("Morceau joué en boucle dans le menu principal. Vide : thème composé par code (MenuTheme).")]
        [SerializeField] private AudioClip menuMusic;
        [SerializeField] private float menuMusicVolume = 0.6f;

        private CanvasGroup group;
        private GameObject main, options;
        private Camera menuCam, playerCam;
        private Volume dofVolume;
        private FirstPersonController player;
        private AudioSource music;
        private KiriNoShima.Audio.MenuTheme theme;
        private float angle = 200f;
        private bool leaving;

        public bool IsShown => GameSession.InMenu;

        private void Awake()
        {
            Instance = this;
            GameSession.InMenu = GameSession.ShowMenu;
            if (!GameSession.InMenu) { enabled = false; return; }
            UIKit.EnsureEventSystem();
            Build();
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void Start()
        {
            if (!GameSession.InMenu) return;
            player = FindAnyObjectByType<FirstPersonController>();
            if (player != null) player.Block();
            playerCam = Camera.main;
            SetupCamera();
            StartMusic();
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            EventBus.Publish(new ScreenFadeEvent(Color.black, 1f, 0f));
            EventBus.Publish(new ScreenFadeEvent(Color.black, 0f, 2.5f));
        }

        private void Update()
        {
            if (!GameSession.InMenu || menuCam == null) return;
            angle += orbitSpeed * Time.unscaledDeltaTime;
            float r = angle * Mathf.Deg2Rad;
            var pos = orbitCenter + new Vector3(Mathf.Sin(r) * orbitRadii.x, orbitHeight, Mathf.Cos(r) * orbitRadii.y);
            menuCam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(orbitCenter + Vector3.up * 2f - pos));
            // Le curseur doit rester libre (le clic ne capture pas la souris dans le menu)
            if (Cursor.lockState != CursorLockMode.None) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        }

        private void SetupCamera()
        {
            if (playerCam == null) return;
            var go = new GameObject("Menu_Camera");
            menuCam = go.AddComponent<Camera>();
            menuCam.CopyFrom(playerCam);
            menuCam.fieldOfView = 50f;
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            playerCam.enabled = false;

            // Profondeur de champ (gaussienne, peu coûteuse) : premier plan net, île au loin adoucie
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var dof = profile.Add<DepthOfField>(true);
            dof.mode.Override(DepthOfFieldMode.Gaussian);
            dof.gaussianStart.Override(30f); dof.gaussianEnd.Override(90f); dof.gaussianMaxRadius.Override(1f);
            var vgo = new GameObject("Menu_DoF");
            dofVolume = vgo.AddComponent<Volume>();
            dofVolume.isGlobal = true; dofVolume.priority = 20; dofVolume.sharedProfile = profile;
            Update();
        }

        // Musique du menu (2D, catégorie Musique : suit le volume réglé dans les options).
        // Sur le web, le navigateur ne la laisse démarrer qu'après le premier clic ou la première touche.
        private void StartMusic()
        {
            if (menuMusic == null) { theme = gameObject.AddComponent<KiriNoShima.Audio.MenuTheme>(); return; }
            music = gameObject.AddComponent<AudioSource>();
            music.clip = menuMusic; music.loop = true; music.spatialBlend = 0f; music.playOnAwake = false;
            music.ignoreListenerPause = true;
            var am = KiriNoShima.Audio.AudioManager.Instance;
            if (am != null) am.Register(music, KiriNoShima.Audio.SoundCategory.Music, menuMusicVolume);
            else music.volume = menuMusicVolume;
            music.Play();
        }

        /// <summary>Lance une partie : fondu au noir puis rechargement de l'île dans le mode choisi.</summary>
        private void Launch(GameSession.StartMode mode)
        {
            if (leaving) return;
            leaving = true;
            StartCoroutine(LaunchRoutine(mode));
        }

        private IEnumerator LaunchRoutine(GameSession.StartMode mode)
        {
            group.interactable = false;
            if (theme != null) theme.FadeOut(0.9f);
            EventBus.Publish(new ScreenFadeEvent(Color.black, 1f, 0.8f));
            for (float t = 0; t < 0.9f; t += Time.unscaledDeltaTime)
            {
                group.alpha = 1f - t / 0.9f;
                if (music != null) KiriNoShima.Audio.AudioManager.Instance?.SetBaseVolume(music, menuMusicVolume * (1f - t / 0.9f));
                yield return null;
            }
            GameSession.Launch(mode);
        }

        /// <summary>Ferme le menu sur place, sans prologue (sondes de test automatisées).</summary>
        public static void DismissForTests()
        {
            // Les sondes testent autre chose : l'ours ne doit pas éteindre leurs runes (TestBear le réactive)
            KiriNoShima.World.BearController.FrozenForTests = true;
            var m = Instance;
            if (m == null || !GameSession.InMenu) return;
            GameSession.InMenu = false;
            GameSession.ShowMenu = false;
            if (m.group != null) { m.group.alpha = 0f; m.group.blocksRaycasts = false; }
            if (m.menuCam != null) Destroy(m.menuCam.gameObject);
            if (m.dofVolume != null) Destroy(m.dofVolume.gameObject);
            if (m.playerCam != null) m.playerCam.enabled = true;
            if (m.player != null) m.player.Unblock();
            if (m.music != null) m.music.Stop();
            if (m.theme != null) m.theme.StopNow();
            EventBus.Publish(new ScreenFadeEvent(Color.black, 0f, 0f));
            m.enabled = false;
        }

        /// <summary>Dégradé horizontal : encre sombre à gauche → transparent à droite.</summary>
        private static Texture2D Gradient()
        {
            const int w = 256, h = 4;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[w * h];
            for (int x = 0; x < w; x++)
            {
                float t = x / (w - 1f);
                float a = 0.95f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.42f, 1f, t)));
                for (int y = 0; y < h; y++) px[y * w + x] = new Color(0.02f, 0.03f, 0.05f, a);
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return tex;
        }

        // ------------------------------------------------------------------ construction

        private void Build()
        {
            var canvas = UIKit.Canvas("MainMenu_Canvas", 50, transform);
            group = canvas.gameObject.AddComponent<CanvasGroup>();

            // Voile sombre à gauche, pour la lisibilité
            // Voile sombre à gauche (lisibilité) qui s'estompe vers la droite : un seul quad, texture en dégradé.
            // Espace colorimétrique linéaire : un voile sombre paraît bien plus léger que son alpha, d'où 0,95.
            var veilRt = UIKit.Rect("Veil", canvas, Vector2.zero, Vector2.zero);
            veilRt.anchorMin = Vector2.zero; veilRt.anchorMax = new Vector2(0.68f, 1f); veilRt.sizeDelta = Vector2.zero;
            var veil = veilRt.gameObject.AddComponent<UnityEngine.UI.Image>();
            var grad = Gradient();
            veil.sprite = Sprite.Create(grad, new Rect(0, 0, grad.width, grad.height), new Vector2(0.5f, 0.5f));
            veil.raycastTarget = false;

            main = UIKit.Rect("Main", canvas, Vector2.zero, new Vector2(700, 1000)).gameObject;
            var mrt = (RectTransform)main.transform; mrt.anchorMin = mrt.anchorMax = new Vector2(0.21f, 0.5f);
            var m = main.transform;

            var kanji = UIKit.Label(m, "霧の島", 130, new Vector2(0, 330), new Vector2(700, 170), new Color(0.97f, 0.93f, 0.82f));
            kanji.characterSpacing = 8f;
            UIKit.Label(m, "Kiri no Shima", 48, new Vector2(0, 215), new Vector2(700, 70), UIKit.Gold).fontStyle = FontStyles.SmallCaps;
            UIKit.Label(m, "menu.subtitle", 30, new Vector2(0, 165), new Vector2(700, 50), new Color(UIKit.Ink.r, UIKit.Ink.g, UIKit.Ink.b, 0.75f)).fontStyle = FontStyles.Italic;

            float y = 50f; const float step = 96f;
            var size = new Vector2(480, 80);
            if (SaveSystem.HasSave)
            {
                UIKit.Button(m, "menu.continue", new Vector2(0, y), size, () => Launch(GameSession.StartMode.Continue)); y -= step;
            }
            UIKit.Button(m, "menu.play", new Vector2(0, y), size, () => Launch(GameSession.StartMode.NewGame)); y -= step;
            UIKit.Button(m, "menu.challenge", new Vector2(0, y), size, () => Launch(GameSession.StartMode.Challenge)); y -= 58f;
            UIKit.Label(m, "menu.challenge.desc", 21, new Vector2(0, y), new Vector2(560, 50), new Color(UIKit.Ink.r, UIKit.Ink.g, UIKit.Ink.b, 0.6f)); y -= 80f;
            UIKit.Button(m, "menu.options", new Vector2(0, y), size, () => { main.SetActive(false); options.SetActive(true); }); y -= step;
            if (Application.platform != RuntimePlatform.WebGLPlayer)
                UIKit.Button(m, "menu.quit", new Vector2(0, y), size, Application.Quit);

            var foot = UIKit.Label(canvas, "Keewee IA Corp · Unity 6", 20, new Vector2(24, 20), new Vector2(600, 40),
                new Color(UIKit.Ink.r, UIKit.Ink.g, UIKit.Ink.b, 0.45f), TextAlignmentOptions.BottomLeft);
            var frt = foot.rectTransform; frt.anchorMin = frt.anchorMax = frt.pivot = Vector2.zero;

            options = OptionsPanel.Build(canvas, () => { options.SetActive(false); main.SetActive(true); }, showRandomCodes: true);
        }
    }
}
