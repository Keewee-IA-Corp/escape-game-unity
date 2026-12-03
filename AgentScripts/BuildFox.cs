// Kitsune, le renard qui se promène sur l'île (package « Toon Fox », Asset Store) : animal d'ambiance, sans rôle
// dans l'intrigue. Place le renard (mis à l'échelle pour ~1,4 m du museau au bout de la queue), son matériau URP et
// son contrôleur d'animation (créés par AgentScripts/ImportFox.cs), et règle sa zone de promenade (World/FoxController).
// Pas de collision : il ne gêne pas le joueur ni les sondes.
// Usage : unity command script run --file AgentScripts/BuildFox.cs --entry BuildFox.All
using System.Linq;
using KiriNoShima.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildFox
{
    const string Model = "Assets/Fox/FBXs/Fox.fbx";
    const string Gen = "Assets/_Project/Art/Generated/Fox";
    // Départ : prairie sud-ouest, entre la lanterne moussue et le ponton ouest
    static readonly Vector3 Spawn = new Vector3(-12f, 0f, -6f);
    const float SpawnYaw = 60f;
    const float TargetLength = 1.4f;
    // Vitesses des clips d'origine à l'échelle 1 (AnimationClip.averageSpeed de Fox_Walk / Fox_Run)
    const float ClipWalk = 1.11f, ClipRun = 3.55f;

    public static string All()
    {
        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Island.unity", OpenSceneMode.Single);
        var old = GameObject.Find("Fox"); if (old) Object.DestroyImmediate(old);
        var terrain = Object.FindAnyObjectByType<Terrain>();
        Vector3 G(Vector3 p) => new Vector3(p.x, terrain.SampleHeight(p) + terrain.transform.position.y, p.z);

        // Départ hors des lupins (le renard y disparaîtrait) : le point libre le plus proche de Spawn
        var td = terrain.terrainData; var tp = terrain.transform.position;
        var lupins = Enumerable.Range(0, td.detailPrototypes.Length)
            .Where(i => td.detailPrototypes[i].prototype != null && td.detailPrototypes[i].prototype.name.Contains("Lupin"))
            .Select(i => td.GetDetailLayer(0, 0, td.detailWidth, td.detailHeight, i)).ToArray();
        bool Clear(Vector3 p)
        {
            int cx = Mathf.FloorToInt((p.x - tp.x) / td.size.x * td.detailWidth), cz = Mathf.FloorToInt((p.z - tp.z) / td.size.z * td.detailHeight);
            for (int z = cz - 2; z <= cz + 2; z++) for (int x = cx - 2; x <= cx + 2; x++)
                if (lupins.Any(l => l[z, x] > 0)) return false;
            return G(p).y > 0.4f;
        }
        var start = Spawn;
        for (float r = 0f; r < 8f && !Clear(start); r += 0.5f)
            for (int a = 0; a < 360; a += 30) { var c = Spawn + Quaternion.Euler(0, a, 0) * Vector3.forward * r; if (Clear(c)) { start = c; break; } }

        var root = new GameObject("Fox");
        root.transform.SetPositionAndRotation(G(start), Quaternion.Euler(0, SpawnYaw, 0));

        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Model), root.transform);
        PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        model.name = "Model";
        model.transform.localPosition = Vector3.zero; model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one;

        var mat = AssetDatabase.LoadAssetAtPath<Material>(Gen + "/M_Fox.mat");
        var smrs = model.GetComponentsInChildren<SkinnedMeshRenderer>();
        foreach (var smr in smrs)
        {
            smr.sharedMaterials = Enumerable.Repeat(mat, smr.sharedMaterials.Length).ToArray();
            smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            smr.updateWhenOffscreen = false;
            smr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.BlendProbes;
        }

        // Échelle : longueur horizontale du modèle au repos → TargetLength
        root.transform.rotation = Quaternion.identity;
        var b = smrs[0].bounds;
        float len = Mathf.Max(b.size.x, b.size.z);
        float scale = TargetLength / len;
        model.transform.localScale = Vector3.one * scale;
        root.transform.rotation = Quaternion.Euler(0, SpawnYaw, 0);

        var anim = model.GetComponentInChildren<Animator>();
        if (anim == null) anim = model.AddComponent<Animator>();
        anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Gen + "/AC_Fox.controller");
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

        var fc = root.AddComponent<FoxController>();
        var so = new SerializedObject(fc);
        so.FindProperty("animator").objectReferenceValue = anim;
        so.FindProperty("walkSpeed").floatValue = ClipWalk * scale;
        so.FindProperty("runSpeed").floatValue = ClipRun * scale;
        so.FindProperty("areaCenter").vector3Value = Vector3.zero;
        so.FindProperty("areaRadii").vector2Value = new Vector2(26.5f, 17f);
        // Zones interdites : la maison (et sa véranda), l'étang du Vent
        var zones = new[]
        {
            new Bounds(new Vector3(0f, 0f, 6f), new Vector3(9f + 2.4f, 20f, 7f + 2.4f)),
            new Bounds(new Vector3(23.5f, 0f, -3.7f), new Vector3(2f * 1.7f + 1.2f, 20f, 2f * 2.5f + 1.2f)),
        };
        var arr = so.FindProperty("forbidden"); arr.arraySize = zones.Length;
        for (int i = 0; i < zones.Length; i++) arr.GetArrayElementAtIndex(i).boundsValue = zones[i];
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        root.transform.rotation = Quaternion.identity; var nb = smrs[0].bounds; root.transform.rotation = Quaternion.Euler(0, SpawnYaw, 0);
        return $"renard en {root.transform.position}, échelle {scale:F3}, taille {nb.size}, marche {ClipWalk * scale:F2} m/s, course {ClipRun * scale:F2} m/s";
    }
}
