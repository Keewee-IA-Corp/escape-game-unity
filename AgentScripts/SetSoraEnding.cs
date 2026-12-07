// Phase 38 : réglages de Sora dans la cinématique de fin (scène ouverte), puis enregistrement de la scène.
using KiriNoShima.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class SetSoraEnding
{
    public static string Run()
    {
        var cin = Object.FindAnyObjectByType<EndingCinematic>();
        var so = new SerializedObject(cin);
        so.FindProperty("soraScale").floatValue = 3.5f;
        so.FindProperty("soraSide").floatValue = 0f;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(cin.gameObject.scene);
        EditorSceneManager.SaveScene(cin.gameObject.scene);
        return "ok " + cin.gameObject.scene.name;
    }
}
