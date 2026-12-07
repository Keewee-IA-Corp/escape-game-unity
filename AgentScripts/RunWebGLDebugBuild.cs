// Build WebGL de diagnostic (développement, noms de fonctions dans le wasm, sans compression) dans Builds/WebGLDebug.
// Réglages remis comme avant ensuite. unity command script run --file AgentScripts/RunWebGLDebugBuild.cs --entry RunWebGLDebugBuild.Go --timeout 3000
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

public static class RunWebGLDebugBuild
{
    public static string Go()
    {
        KiriNoShima.EditorTools.BuildScript.ApplyWebGLSettings();
        var oldSym = PlayerSettings.WebGL.debugSymbolMode; var oldComp = PlayerSettings.WebGL.compressionFormat;
        var oldExc = PlayerSettings.WebGL.exceptionSupport;
        try
        {
            PlayerSettings.WebGL.debugSymbolMode = WebGLDebugSymbolMode.External;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            
            const string dir = "Builds/WebGLDebug";
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = scenes, locationPathName = dir, target = BuildTarget.WebGL, options = BuildOptions.Development });
            return r.summary.result == BuildResult.Succeeded ? "BUILD_OK" : "BUILD_FAILED " + r.summary.totalErrors;
        }
        finally
        {
            PlayerSettings.WebGL.debugSymbolMode = oldSym; PlayerSettings.WebGL.compressionFormat = oldComp; PlayerSettings.WebGL.exceptionSupport = oldExc;
            AssetDatabase.SaveAssets();
        }
    }
}
