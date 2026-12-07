// Ajoute (ou garde) un Animator sans contrôleur sur le modèle du coffre : nécessaire à SampleAnimation dans le build.
using KiriNoShima.Puzzles;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class FixChestAnimator
{
    public static string Go()
    {
        var tc = Object.FindAnyObjectByType<TangoChest>(FindObjectsInactive.Include);
        var model = (GameObject)new SerializedObject(tc).FindProperty("chestModel").objectReferenceValue;
        var an = model.GetComponent<Animator>(); bool added = an == null;
        if (added) an = model.AddComponent<Animator>();
        an.runtimeAnimatorController = null;
        if (an.avatar == null) an.avatar = System.Linq.Enumerable.FirstOrDefault(System.Linq.Enumerable.OfType<Avatar>(AssetDatabase.LoadAllAssetsAtPath("Assets/Animated PBR Chest Demo/Fbx/Animated PBR Chest _Wood_Demo.fbx")));
        EditorSceneManager.MarkSceneDirty(model.scene); EditorSceneManager.SaveScene(model.scene);
        return $"Animator {(added ? "ajouté" : "déjà là")} sur {model.name}, avatar={(an.avatar ? an.avatar.name : "aucun")}";
    }
}
