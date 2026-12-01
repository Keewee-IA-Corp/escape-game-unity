// Crée des caméras temporaires aux points de jeu (à supprimer ensuite avec ProbeCams.Clear).
using UnityEngine;
public static class ProbeCams
{
    static void Make(string name, string marker, float pitch)
    {
        var m = GameObject.Find("Markers/" + marker).transform;
        var go = new GameObject(name);
        var c = go.AddComponent<Camera>();
        c.fieldOfView = 65f; c.farClipPlane = 3000f; c.enabled = false;
        go.transform.position = m.position + Vector3.up * 1.6f;
        go.transform.rotation = Quaternion.Euler(pitch, m.eulerAngles.y, 0f);
    }
    public static string Create()
    {
        Make("Probe_Spawn", "PlayerSpawn", 5f);
        Make("Probe_Torii", "Torii_ViewPoint", -6f);
        Make("Probe_Door", "House_Door", -8f);
        return "ok";
    }
    public static string Clear()
    {
        foreach (var n in new[] { "Probe_Spawn", "Probe_Torii", "Probe_Door" }) { var g = GameObject.Find(n); if (g) Object.DestroyImmediate(g); }
        return "cleared";
    }
}
