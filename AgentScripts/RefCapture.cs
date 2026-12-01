// Caméra temporaire à la position de référence (Markers/RefCamera), pour comparer avec References/JapanIles.png.
using UnityEngine;
public static class RefCapture
{
    public static string Create()
    {
        var m = GameObject.Find("Markers/RefCamera").transform;
        var go = new GameObject("Probe_Ref"); var c = go.AddComponent<Camera>(); c.enabled = false; c.fieldOfView = 55f; c.farClipPlane = 3000f;
        go.transform.SetPositionAndRotation(m.position, m.rotation);
        return "ok";
    }
    public static string Clear() { var g = GameObject.Find("Probe_Ref"); if (g) Object.DestroyImmediate(g); return "cleared"; }
}
