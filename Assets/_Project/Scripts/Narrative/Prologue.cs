using System.Collections;
using KiriNoShima.Core;
using KiriNoShima.Player;
using KiriNoShima.UI;
using UnityEngine;

namespace KiriNoShima.Narrative
{
    /// <summary>
    /// Début de partie.
    /// - Nouvelle partie / Défi : écran noir, le joueur ouvre les yeux allongé sur le ponton (deux clignements),
    ///   se redresse, puis Sora parle : son esprit apparaît devant lui (voix et sous-titres) puis se dissout. Le réveil se passe d'un appui sur E / clic / bouton d'action.
    /// - Continuer : simple fondu depuis le noir au dernier point sûr.
    /// Rien ne se passe quand le menu principal est affiché.
    /// </summary>
    public class Prologue : MonoBehaviour
    {
        [SerializeField] private float lieDown = 1.2f;      // m sous la hauteur des yeux
        [SerializeField] private float lyingPitch = -62f;   // regarde le ciel
        [SerializeField] private float lyingRoll = 18f;

        private FirstPersonController player;
        private CanvasGroup skipGroup;
        private bool skip;

        public bool Running { get; private set; }

        private void Start()
        {
            if (GameSession.ShowMenu || GameSession.InMenu) return;
            player = FindAnyObjectByType<FirstPersonController>();
            var gm = GameManager.Instance;
            if (gm != null && gm.Restored) StartCoroutine(Resume());
            else if (player != null) StartCoroutine(WakeUp());
        }

        private IEnumerator Resume()
        {
            EventBus.Publish(new ScreenFadeEvent(Color.black, 1f, 0f));
            yield return null;
            EventBus.Publish(new ScreenFadeEvent(Color.black, 0f, 1.8f));
            yield return new WaitForSeconds(1f);
            EventBus.Publish(new ShowMessageEvent("msg.resumed", 3f));
        }

        private IEnumerator WakeUp()
        {
            Running = true;
            BuildSkipHint();
            player.Block();
            float yaw = player.Yaw;
            Pose(1f, yaw);
            EventBus.Publish(new ScreenFadeEvent(Color.black, 1f, 0f));
            yield return null;

            // Deux clignements d'yeux
            yield return Fade(0.35f, 1.4f);
            yield return Fade(0.9f, 0.35f);
            yield return Fade(0f, 1.6f);
            PlayIntro();

            // Le joueur se redresse
            for (float t = 0; t < 1f && !skip; t += Time.deltaTime / 3.2f)
            {
                Pose(1f - Mathf.SmoothStep(0f, 1f, t), yaw);
                yield return null;
            }
            Finish(yaw);
        }

        // Sora parle : son esprit apparaît devant le joueur le temps des répliques (phase 36)
        private static void PlayIntro()
        {
            if (SoraSpirit.Instance != null) SoraSpirit.Instance.Accompany("intro");
            else if (DialogueManager.Instance != null) DialogueManager.Instance.Play("intro");
        }

        private IEnumerator Fade(float alpha, float duration)
        {
            EventBus.Publish(new ScreenFadeEvent(Color.black, alpha, skip ? 0.2f : duration));
            for (float t = 0; t < duration && !skip; t += Time.deltaTime) yield return null;
        }

        private void Finish(float yaw)
        {
            EventBus.Publish(new ScreenFadeEvent(Color.black, 0f, 0.3f));
            if (skip && DialogueManager.Instance != null && !DialogueManager.Instance.IsPlaying) PlayIntro();
            Pose(0f, yaw);
            player.Unblock();
            Running = false;
            if (skipGroup != null) Destroy(skipGroup.transform.parent.gameObject);
        }

        /// <summary>0 = debout, 1 = allongé.</summary>
        private void Pose(float lying, float yaw)
        {
            player.CameraOffset = new Vector3(0f, -lieDown * lying, -0.3f * lying);
            player.CameraRoll = lyingRoll * lying * lying;
            player.SetView(yaw, Mathf.Lerp(4f, lyingPitch, lying));
        }

        private void Update()
        {
            if (!Running) return;
            var input = GameInput.Instance;
            if (input != null && (input.InteractPressed || input.MouseLeftPressed)) skip = true;
            if (skipGroup != null) skipGroup.alpha = 0.5f + 0.25f * Mathf.Sin(Time.time * 2f);
        }

        private void BuildSkipHint()
        {
            var canvas = UIKit.Canvas("PrologueSkip_Canvas", 60, transform);
            var t = UIKit.Label(canvas, "dlg.skip", 24, new Vector2(-180, 50), new Vector2(340, 40), UIKit.Ink, TMPro.TextAlignmentOptions.Right);
            var rt = t.rectTransform; rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
            skipGroup = t.gameObject.AddComponent<CanvasGroup>();
        }
    }
}
