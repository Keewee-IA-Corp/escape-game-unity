using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace KiriNoShima.EditorTools
{
    /// <summary>
    /// Builds du jeu.
    /// - Menu « Build > WebGL (GitHub Pages) » dans l'éditeur.
    /// - En ligne de commande :
    ///   Unity -batchmode -quit -projectPath . -buildTarget WebGL -executeMethod KiriNoShima.EditorTools.BuildScript.BuildWebGL -logFile Builds/build.log
    ///   (l'alias global <c>BuildScript.BuildWebGL</c> existe aussi, voir la classe en bas du fichier).
    /// Le build WebGL est écrit dans Builds/WebGL/ ; le script tools/deploy-webgl.* le publie sur la branche gh-pages.
    /// </summary>
    public static class BuildScript
    {
        public const string WebGLOutput = "Builds/WebGL";
        public const string WindowsOutput = "Builds/Windows";
        public const string WebGLTemplate = "PROJECT:KiriNoShima";

        [MenuItem("Build/WebGL (GitHub Pages)", priority = 1)]
        public static void BuildWebGLMenu() => BuildWebGL();

        [MenuItem("Build/Windows (64 bits)", priority = 2)]
        public static void BuildWindowsMenu() => BuildWindows();

        [MenuItem("Build/Appliquer les réglages WebGL", priority = 20)]
        public static void ApplyWebGLSettingsMenu()
        {
            ApplyWebGLSettings();
            Debug.Log("[BuildScript] Réglages WebGL appliqués.");
        }

        /// <summary>
        /// Réglages Player compatibles GitHub Pages : Gzip + Decompression Fallback
        /// (GitHub Pages n'envoie pas l'en-tête Content-Encoding attendu par Unity).
        /// </summary>
        public static void ApplyWebGLSettings()
        {
            PlayerSettings.companyName = "Keewee IA Corp";
            PlayerSettings.productName = "Kiri no Shima";

            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.nameFilesAsHashes = true;   // noms uniques par build : pas de mélange ancien/nouveau en cache après une publication
            PlayerSettings.WebGL.template = WebGLTemplate;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.showDiagnostics = false;

            // Taille du build : pas d'écran de démarrage Unity (facultatif depuis Unity 6), canaux de maillage inutilisés retirés
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.stripUnusedMeshComponents = true;

            // Le jeu continue de tourner si l'onglet perd le focus (évite les gels pendant les tests).
            PlayerSettings.runInBackground = true;
            AssetDatabase.SaveAssets();
        }

        /// <summary>Point d'entrée en ligne de commande et du menu. Quitte avec le code 1 en cas d'échec (batchmode).</summary>
        public static bool BuildWebGL()
        {
            // IMPORTANT : basculer sur WebGL AVANT le build. URP recalcule le « shader prefiltering »
            // des RP assets de la plateforme active ; sans bascule préalable, celui du niveau « Mobile »
            // (utilisé par WebGL) reste périmé et toutes les variantes ForwardLit sont retirées
            // (objets opaques invisibles dans le navigateur). Voir NOTES.md, phase 1.
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
            ApplyWebGLSettings();
            return Build(BuildTarget.WebGL, WebGLOutput, WebGLOutput);
        }

        /// <summary>Build Windows (utilisé pour la release GitHub).</summary>
        public static bool BuildWindows()
        {
            // Même piège que pour WebGL : sans bascule préalable, le « shader prefiltering » de PC_RPAsset
            // reste périmé, les ressources SSAO sont retirées et la pipeline URP ne se crée pas (écran noir).
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
            bool ok = Build(BuildTarget.StandaloneWindows64, WindowsOutput,
                Path.Combine(WindowsOutput, "KiriNoShima.exe"));
            // Retour à la plateforme de travail (WebGL) ; inutile en batchmode, où l'éditeur se ferme.
            if (!Application.isBatchMode)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
            return ok;
        }

        private static bool Build(BuildTarget target, string folder, string locationPath)
        {
            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled && !string.IsNullOrEmpty(s.path))
                .Select(s => s.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                Fail("Aucune scène activée dans les Build Settings.");
                return false;
            }

            // On repart d'un dossier propre pour ne pas publier de vieux fichiers.
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            Directory.CreateDirectory(folder);

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = locationPath,
                target = target,
                options = BuildOptions.None
            };

            Debug.Log($"[BuildScript] Build {target} → {locationPath} ({scenes.Length} scènes)");
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result != BuildResult.Succeeded)
            {
                Fail($"Build {target} échoué : {summary.result}, {summary.totalErrors} erreur(s).");
                return false;
            }

            Debug.Log($"[BuildScript] Build {target} réussi en {summary.totalTime.TotalSeconds:F0} s, " +
                      $"{summary.totalSize / (1024f * 1024f):F1} Mo.");
            return true;
        }

        private static void Fail(string message)
        {
            Debug.LogError("[BuildScript] " + message);
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }
}

/// <summary>
/// Alias sans namespace pour pouvoir appeler <c>-executeMethod BuildScript.BuildWebGL</c>
/// comme indiqué dans la documentation du projet.
/// </summary>
public static class BuildScript
{
    public static void BuildWebGL() => KiriNoShima.EditorTools.BuildScript.BuildWebGL();
    public static void BuildWindows() => KiriNoShima.EditorTools.BuildScript.BuildWindows();
}
