// Kuma, l'ours qui dort devant la maison (package « FREE Stylized Bear », Blink, Asset Store).
// Place l'ours (modèle à l'échelle 0,9 : ~3,3 m de long), son matériau URP et son contrôleur d'animation
// (créés par AgentScripts/ImportBear.cs), sa collision, son ronflement 3D et les points de son petit tour.
// La route du tour est gardée libre de rochers par DressIsland (BearRoute).
// Usage : unity command script run --file AgentScripts/BuildBear.cs --entry BuildBear.All
using System.Linq;
using KiriNoShima.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildBear
{
    const string Prefab = "Assets/Blink/Art/Animals/Stylized/Bear/Bear_Prefabs/Bear_4.prefab";
    const string Gen = "Assets/_Project/Art/Generated/Bear";
    // Repos : sur la pelouse ouest, devant la maison, museau vers le chemin (ne gêne ni marches ni pierres)
    public static readonly Vector3 Home = new Vector3(-3.6f, 0f, -2.2f);
    const float HomeYaw = 90f;
    // Petit tour autour de la lanterne moussue (-4 ; -6,5), à l'écart du chemin et de la rune du Feu
    public static readonly Vector3[] Route = { new Vector3(-7f, 0, -4.5f), new Vector3(-6.2f, 0, -9f), new Vector3(-1.6f, 0, -8.8f), new Vector3(-1.4f, 0, -4.6f) };
    const float Scale = 0.9f;

    public static string All()
    {
        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Island.unity", OpenSceneMode.Single);
        foreach (var n in new[] { "Bear", "Bear_Patrol" }) { var old = GameObject.Find(n); if (old) Object.DestroyImmediate(old); }
        var terrain = Object.FindAnyObjectByType<Terrain>();
        Vector3 G(Vector3 p) => new Vector3(p.x, terrain.SampleHeight(p) + terrain.transform.position.y, p.z);

        var root = new GameObject("Bear");
        root.transform.SetPositionAndRotation(G(Home), Quaternion.Euler(0, HomeYaw, 0));

        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefab), root.transform);
        PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        model.name = "Model";
        model.transform.localPosition = Vector3.zero; model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one * Scale;
        var mat = AssetDatabase.LoadAssetAtPath<Material>(Gen + "/M_Bear.mat");
        foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            smr.sharedMaterials = Enumerable.Repeat(mat, smr.sharedMaterials.Length).ToArray();
            smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            smr.updateWhenOffscreen = false;
            smr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.BlendProbes;
        }
        var anim = model.GetComponentInChildren<Animator>();
        anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Gen + "/AC_Bear.controller");
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

        // Collision : capsule couchée le long du corps (le joueur ne le traverse pas ; l'interacteur le vise)
        var cap = root.AddComponent<CapsuleCollider>();
        cap.direction = 2; cap.radius = 0.72f; cap.height = 3.1f; cap.center = new Vector3(0, 0.72f, 0.05f);
        var rb = root.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;

        // Ronflement 3D
        var snoreGo = new GameObject("Snore"); snoreGo.transform.SetParent(root.transform, false);
        snoreGo.transform.localPosition = new Vector3(0, 0.8f, 1.1f);
        var src = snoreGo.AddComponent<AudioSource>();
        src.playOnAwake = false; src.loop = true; src.spatialBlend = 1f; src.volume = 0.5f;
        src.rolloffMode = AudioRolloffMode.Linear; src.minDistance = 1.5f; src.maxDistance = 16f; src.dopplerLevel = 0f;

        // Points du petit tour (hors de l'ours : il se déplace)
        var pg = new GameObject("Bear_Patrol").transform;
        var pts = Route.Select((p, i) => { var t = new GameObject("Waypoint_" + i).transform; t.SetParent(pg, false); t.position = G(p); return t; }).ToArray();

        var bc = root.AddComponent<BearController>();
        var so = new SerializedObject(bc);
        so.FindProperty("animator").objectReferenceValue = anim;
        so.FindProperty("snore").objectReferenceValue = src;
        so.FindProperty("snoreClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/BearSnore.mp3");
        var arr = so.FindProperty("patrol"); arr.arraySize = pts.Length;
        for (int i = 0; i < pts.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = pts[i];
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        var size = model.GetComponentInChildren<SkinnedMeshRenderer>().bounds.size;
        return $"ours en {root.transform.position}, taille {size}, {pts.Length} points de promenade";
    }
}
