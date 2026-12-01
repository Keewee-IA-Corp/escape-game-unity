// Lance le build WebGL dans l'éditeur déjà ouvert (Unity refuse un 2e éditeur batch sur le même projet).
// Utilisé par tools/deploy-webgl.* :
//   unity command script run --detach --file AgentScripts/RunWebGLBuild.cs --entry RunWebGLBuild.Go --timeout 3000
public static class RunWebGLBuild
{
    public static string Go()
    {
        bool ok = KiriNoShima.EditorTools.BuildScript.BuildWebGL();
        return ok ? "BUILD_OK" : "BUILD_FAILED";
    }
}
