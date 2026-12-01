// Crée des caméras temporaires aux points de jeu (à supprimer ensuite avec ProbeCams.Clear).
using UnityEngine;
public static class ProbeCams
{
    static void Make(string name, string marker, float pitch)
    {
        var m = GameObject.Find("Markers/" + marker).transform;
        var go = new GameObject(name);
        var c = go.AddComponent<Camera>();
        c.fieldOfView = 65f; c.farClipPlane = 3000f; c.enabled = false; c.allowHDR = true;
        var d = UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(c);
        d.renderPostProcessing = true; d.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.FastApproximateAntialiasing;
        go.transform.position = m.position + Vector3.up * 1.6f;
        go.transform.rotation = Quaternion.Euler(pitch, m.eulerAngles.y, 0f);
    }
    public static string Create()
    {
        Make("Probe_Spawn", "PlayerSpawn", 5f);
        Make("Probe_Torii", "Torii_ViewPoint", -6f);
        Make("Probe_Door", "House_Door", -8f);
        // Vue de trois-quarts sur la maison et vue d'une lanterne
        Make("Probe_House", "House_Door", -12f);
        var h = GameObject.Find("Probe_House").transform; h.position += new Vector3(-6f, 0.3f, -7f); h.rotation = Quaternion.Euler(-8f, 38f, 0f);
        Make("Probe_Lantern", "Fire_Lantern_Sakura", 8f);
        var l = GameObject.Find("Probe_Lantern").transform; l.position += new Vector3(1.8f, -1.2f, -2.2f); l.LookAt(GameObject.Find("Markers/Fire_Lantern_Sakura").transform.position + Vector3.up * 0.1f);
        return "ok";
    }
    public static string Clear()
    {
        foreach (var n in new[] { "Probe_Spawn", "Probe_Torii", "Probe_Door", "Probe_House", "Probe_Lantern" }) { var g = GameObject.Find(n); if (g) Object.DestroyImmediate(g); }
        return "cleared";
    }
}
