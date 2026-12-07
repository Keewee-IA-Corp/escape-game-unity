// Caméras de contrôle de la maison (phase 33) : bash AgentScripts/HouseView.sh <suffixe>
using UnityEditor.SceneManagement;
using UnityEngine;

public static class HouseView
{
    static readonly (string name, Vector3 pos, Vector3 look, float fov)[] Views =
    {
        ("HV_Front", new Vector3(1.2f, 5.6f, -4.5f), new Vector3(0f, 5.6f, 2.5f), 55f),
        ("HV_Gate", new Vector3(0.6f, 5.9f, 8.6f), new Vector3(0f, 5.7f, 2.5f), 70f),
        ("HV_Room", new Vector3(-0.3f, 5.9f, 3.0f), new Vector3(0.6f, 5.0f, 8.5f), 72f),
        ("HV_Chest", new Vector3(0.9f, 5.55f, 7.0f), new Vector3(1.4f, 4.75f, 8.6f), 55f),
        ("HV_Crates", new Vector3(1.0f, 5.6f, 5.2f), new Vector3(4.2f, 4.7f, 3.0f), 65f),
        ("HV_Shelves", new Vector3(1.2f, 5.6f, 7.2f), new Vector3(4.4f, 5.5f, 5.6f), 65f),
        ("HV_Fountain", new Vector3(-0.8f, 5.9f, 4.4f), new Vector3(0f, 5.1f, 6f), 55f),
    };

    public static string Create()
    {
        Clear();
        int depth = 100;
        foreach (var (name, pos, look, fov) in Views)
        {
            var go = new GameObject(name);
            go.transform.position = pos; go.transform.rotation = Quaternion.LookRotation(look - pos);
            var c = go.AddComponent<Camera>(); c.fieldOfView = fov; c.nearClipPlane = 0.05f; c.depth = depth++; c.enabled = false;
        }
        return "caméras : " + Views.Length;
    }

    public static string Clear()
    {
        foreach (var (name, _, _, _) in Views) { var g = GameObject.Find(name); if (g) Object.DestroyImmediate(g); }
        return "ok";
    }
}
