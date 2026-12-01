// Phase 3 — Joueur, interaction et objets examinables de test dans la scène Island (régénérable).
// Lancer après BuildIsland : unity command script run --file AgentScripts/BuildPlayer.cs --entry BuildPlayer.All
using KiriNoShima.Core;
using KiriNoShima.Interaction;
using KiriNoShima.Player;
using KiriNoShima.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildPlayer
{
    const string ScenePath = "Assets/_Project/Scenes/Island.unity";
    const string MatDir = "Assets/_Project/Art/Materials/Blockout";

    public static string All()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        foreach (var n in new[] { "Systems", "Player", "Interactables" })
        {
            var old = GameObject.Find(n);
            if (old)
            {
                // On récupère la caméra principale avant de supprimer l'ancien joueur.
                var cam = old.GetComponentInChildren<Camera>();
                if (cam != null && cam.CompareTag("MainCamera")) cam.transform.SetParent(null, true);
                Object.DestroyImmediate(old);
            }
        }

        // --- Systèmes ---
        var systems = new GameObject("Systems");
        systems.AddComponent<GameInput>();
        systems.AddComponent<CursorManager>();

        // --- Joueur ---
        var spawn = GameObject.Find("Markers/PlayerSpawn").transform;
        var player = new GameObject("Player") { layer = 2 }; // Ignore Raycast : les rayons ne touchent pas le joueur
        player.transform.SetPositionAndRotation(spawn.position + Vector3.up * 0.05f, spawn.rotation);
        var cc = player.AddComponent<CharacterController>();
        cc.height = 1.75f; cc.radius = 0.3f; cc.center = new Vector3(0, 0.875f, 0);
        cc.stepOffset = 0.4f; cc.slopeLimit = 50f; cc.skinWidth = 0.04f;

        var camGo = Camera.main != null ? Camera.main.gameObject : new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
        camGo.name = "Main Camera";
        // Générateur rejouable : on retire les composants ajoutés par une exécution précédente.
        foreach (var mb in camGo.GetComponents<PlayerInteractor>()) Object.DestroyImmediate(mb);
        foreach (var mb in camGo.GetComponents<InspectionController>()) Object.DestroyImmediate(mb);
        camGo.transform.SetParent(player.transform, false);
        camGo.transform.localPosition = new Vector3(0, 1.62f, 0);
        camGo.transform.localRotation = Quaternion.identity;
        var cam3 = camGo.GetComponent<Camera>();
        cam3.nearClipPlane = 0.05f; cam3.farClipPlane = 3000f; cam3.fieldOfView = 65f;

        var fpc = player.AddComponent<FirstPersonController>();
        SetRef(fpc, "cameraPivot", camGo.transform);
        var interactor = camGo.AddComponent<PlayerInteractor>();
        SetRef(interactor, "player", fpc);
        var inspector = camGo.AddComponent<InspectionController>();
        SetRef(inspector, "player", fpc);

        var hud = systems.AddComponent<HUD>();
        SetRef(hud, "interactor", interactor);
        systems.AddComponent<TouchControls>();

        // --- Objets de test (deviendront les supports des énigmes) ---
        var root = new GameObject("Interactables").transform;
        var stone = Mat("PlateStone", new Color(0.45f, 0.45f, 0.43f));
        var paper = Mat("Paper", new Color(0.9f, 0.85f, 0.72f));
        var wood = Mat("WoodDark", new Color(0.33f, 0.19f, 0.11f));

        // Plaque de pierre du ponton ouest (énigme de l'Eau)
        var plate = Box("Water_StonePlate", root, Marker("Water_Plate"), new Vector3(0.7f, 0.08f, 0.5f), stone);
        plate.AddComponent<InspectableObject>().Configure("Plaque de pierre",
            "Des points gravés, sans ordre apparent. Le soleil rasant fait briller la pierre mouillée…",
            0.5f, new Vector3(-70f, 0f, 0f));

        // Rouleau suspendu au cerisier (énigme du Feu)
        var scrollM = Marker("Fire_Scroll");
        var scroll = Box("Fire_Makimono", root, scrollM, new Vector3(0.12f, 0.5f, 0.12f), paper);
        Object.DestroyImmediate(scroll.GetComponent<BoxCollider>());
        scroll.AddComponent<CapsuleCollider>();
        scroll.AddComponent<InspectableObject>().Configure("Rouleau (makimono)",
            "Un haïku calligraphié à l'encre :\n<i>(le poème des cinq lanternes sera écrit en phase 6)</i>",
            0.5f, new Vector3(0f, 0f, 90f));

        // Estampe au pied du torii (énigme de la Terre)
        var print = Box("Earth_Print", root, Marker("Earth_Print"), new Vector3(0.5f, 0.02f, 0.35f), paper);
        print.transform.position += Vector3.up * 0.02f;
        print.AddComponent<InspectableObject>().Configure("Estampe usée",
            "Une estampe délavée : la silhouette d'une montagne au sommet enneigé.",
            0.5f, new Vector3(-80f, 0f, 0f));

        // Porte principale : scellée pour l'instant
        var door = GameObject.Find("Island_Blockout/House/MainDoor_Shoji");
        var doorI = door.AddComponent<Interactable>();
        doorI.Configure("Ouvrir", "Quatre sceaux scellent la porte. Il faudra réveiller les pierres runiques.");

        // Runes éteintes
        foreach (var elem in new[] { "Water", "Fire", "Wind", "Earth" })
        {
            var rune = GameObject.Find("Island_Blockout/Runes/Rune_" + elem);
            var it = rune.AddComponent<Interactable>();
            it.Configure("Examiner", "Un kanji éteint est gravé dans la pierre moussue.");
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "Joueur au ponton ouest, HUD, commandes tactiles, 3 objets examinables, porte et runes interactives";
    }

    static Transform Marker(string name) => GameObject.Find("Markers/" + name).transform;

    static GameObject Box(string name, Transform parent, Transform at, Vector3 size, Material m)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(at.position, at.rotation);
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = m;
        return go;
    }

    static Material Mat(string name, Color c)
    {
        string path = MatDir + "/M_" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", 0.2f);
            AssetDatabase.CreateAsset(m, path);
        }
        return m;
    }

    static void SetRef(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
