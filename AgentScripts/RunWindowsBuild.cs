// Build Windows 64 bits dans l'éditeur ouvert (release GitHub) :
//   unity command script run --detach --file AgentScripts/RunWindowsBuild.cs --entry RunWindowsBuild.Go -- --timeout 3000
public static class RunWindowsBuild
{
    public static string Go()
    {
        bool ok = KiriNoShima.EditorTools.BuildScript.BuildWindows();
        return (ok ? "BUILD_OK" : "BUILD_FAILED") + " · plateforme active : " + UnityEditor.EditorUserBuildSettings.activeBuildTarget;
    }
}
