// Ordre des scènes dans le build. Tant que le menu n'existe pas (phase 8), Island passe en premier.
using UnityEditor; using UnityEditor.SceneManagement;
public static class BuildOrder
{
    const string S = "Assets/_Project/Scenes/";
    public static string IslandFirst()
    {
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(S + "Island.unity", true),
            new EditorBuildSettingsScene(S + "MainMenu.unity", true),
            new EditorBuildSettingsScene(S + "Ending.unity", true),
        };
        EditorSceneManager.SaveOpenScenes();
        return "Island, MainMenu, Ending";
    }
}
