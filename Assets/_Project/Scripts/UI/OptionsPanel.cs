using System;
using KiriNoShima.Core;
using UnityEngine;

namespace KiriNoShima.UI
{
    /// <summary>
    /// Panneau Options, partagé par le menu principal et le menu pause :
    /// volume, sensibilité, axe Y, taille des sous-titres, langue, codes aléatoires.
    /// Chaque réglage est enregistré immédiatement (PlayerPrefs).
    /// </summary>
    public static class OptionsPanel
    {
        public static GameObject Build(Transform parent, Action onBack, bool showRandomCodes)
        {
            var panel = UIKit.Panel("Options", parent, Vector2.zero, new Vector2(1100, 980), UIKit.Dark);
            var root = panel.transform;
            UIKit.Label(root, "opt.title", 56, new Vector2(0, 420), new Vector2(900, 80), UIKit.Gold);

            float y = 310f; const float step = 74f;
            UIKit.Slider(root, "opt.volume", new Vector2(0, y), GameSettings.MasterVolume, v => GameSettings.MasterVolume = v); y -= step;
            UIKit.Slider(root, "opt.music", new Vector2(0, y), GameSettings.MusicVolume, v => GameSettings.MusicVolume = v); y -= step;
            UIKit.Slider(root, "opt.sfx", new Vector2(0, y), GameSettings.SfxVolume, v => GameSettings.SfxVolume = v); y -= step;
            UIKit.Slider(root, "opt.sensitivity", new Vector2(0, y), GameSettings.LookSensitivity, v => GameSettings.LookSensitivity = v, 0.2f, 3f); y -= step;
            UIKit.Cycle(root, "opt.invert", new Vector2(0, y), () => OnOff(GameSettings.InvertY), () => GameSettings.InvertY = !GameSettings.InvertY); y -= step;
            UIKit.Cycle(root, "opt.subtitles", new Vector2(0, y), () => GameSettings.LargeSubtitles ? "opt.size.large" : "opt.size.normal",
                () => GameSettings.LargeSubtitles = !GameSettings.LargeSubtitles); y -= step;
            UIKit.Cycle(root, "opt.language", new Vector2(0, y), () => "lang.name",
                () => Loc.SetLanguage(Loc.Current == Loc.Language.French ? Loc.Language.English : Loc.Language.French)); y -= step;
            if (showRandomCodes)
            {
                UIKit.Cycle(root, "opt.random", new Vector2(0, y), () => OnOff(GameSettings.RandomCodes), () => GameSettings.RandomCodes = !GameSettings.RandomCodes);
                y -= step;
            }
            UIKit.Button(root, "opt.back", new Vector2(0, -410), new Vector2(360, 76), onBack);
            panel.gameObject.SetActive(false);
            return panel.gameObject;
        }

        private static string OnOff(bool v) => v ? "opt.on" : "opt.off";
    }
}
