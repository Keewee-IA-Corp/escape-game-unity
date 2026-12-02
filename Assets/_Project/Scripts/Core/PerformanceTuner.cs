using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace KiriNoShima.Core
{
    /// <summary>
    /// Qualité graphique adaptée à l'appareil. En WebGL, un seul niveau de qualité existe (« Mobile » : échelle de rendu 0,8),
    /// sur ordinateur comme sur téléphone.
    /// - Au démarrage : sur ordinateur, pleine résolution et LOD plus détaillés (comme le profil PC) ;
    ///   sur téléphone et tablette, échelle 0,8 et ombres allégées.
    /// - Ensuite, partout : si le jeu reste sous <see cref="targetFps"/>, on baisse la résolution de rendu par paliers
    ///   (jusqu'à 0,6), puis la distance des ombres. On ne remonte pas (évite les oscillations).
    /// Les réglages sont appliqués à une COPIE de l'asset URP (les fichiers du projet ne sont jamais modifiés).
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public class PerformanceTuner : MonoBehaviour
    {
        [SerializeField] private float targetFps = 28f;
        [SerializeField] private float window = 4f;
        [SerializeField] private float minRenderScale = 0.6f;

        private UniversalRenderPipelineAsset asset;
        private float timer, warmup = 6f;
        private int frames;
        private int step;
        private int badWindows;
        private bool hitch;

        public static string Status { get; private set; } = "";

        private void Awake()
        {
            var current = QualitySettings.renderPipeline != null ? QualitySettings.renderPipeline : GraphicsSettings.defaultRenderPipeline;
            if (current is UniversalRenderPipelineAsset urp)
            {
                asset = Instantiate(urp);
                asset.name = urp.name + " (ajusté)";
                if (!Application.isMobilePlatform)
                {
                    asset.renderScale = 1f;
                    QualitySettings.lodBias = 2f;
                }
                else
                {
                    asset.shadowDistance = 40f;
                    asset.shadowCascadeCount = 1;
                    asset.mainLightShadowmapResolution = 1024;
                }
                QualitySettings.renderPipeline = asset;
            }
            Status = $"{(Application.isMobilePlatform ? "mobile" : "ordinateur")} · échelle {asset?.renderScale:F2} · ombres {asset?.shadowDistance:F0} m";
        }

        private void Update()
        {
            if (asset == null) return;
            if (warmup > 0f) { warmup -= Time.unscaledDeltaTime; return; }   // chargement, calcul des sons
            if (GamePause.IsPaused || !Application.isFocused) { frames = 0; timer = 0f; return; }
            // Onglet caché, changement de fenêtre, chargement : le navigateur suspend le jeu.
            // Une image très longue invalide la mesure (sinon la qualité baisserait sans raison).
            if (Time.unscaledDeltaTime > 0.25f) hitch = true;
            frames++; timer += Time.unscaledDeltaTime;
            if (timer < window) return;
            float fps = frames / timer;
            bool valid = !hitch;
            frames = 0; timer = 0f; hitch = false;
            if (!valid) return;
            if (fps >= targetFps) { badWindows = 0; return; }
            if (++badWindows < 2) return;   // deux mesures lentes d'affilée avant de baisser
            badWindows = 0;

            if (asset.renderScale > minRenderScale + 0.01f) asset.renderScale = Mathf.Max(minRenderScale, asset.renderScale - 0.1f);
            else if (asset.shadowDistance > 20f) asset.shadowDistance = Mathf.Max(20f, asset.shadowDistance * 0.6f);
            else return;
            step++;
            Status = $"{(Application.isMobilePlatform ? "mobile" : "ordinateur")} · échelle {asset.renderScale:F2} · ombres {asset.shadowDistance:F0} m (palier {step}, {fps:F0} FPS)";
            Debug.Log("[Performance] " + Status);
        }
    }
}
