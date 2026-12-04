// Caméra de contrôle « Probe_View » (captures) : ViewCam.At(x, y, z, cibleX, cibleY, cibleZ, fov) ; ViewCam.Clear()
using UnityEngine;
public static class ViewCam
{
    public static string At(float x, float y, float z, float tx, float ty, float tz, float fov)
    {
        var go = GameObject.Find("Probe_View"); if (go == null) go = new GameObject("Probe_View");
        go.hideFlags = HideFlags.DontSave;
        var cam = go.GetComponent<Camera>(); if (cam == null) cam = go.AddComponent<Camera>();
        cam.fieldOfView = fov; cam.nearClipPlane = 0.1f; cam.farClipPlane = 3000f; cam.depth = -50; cam.enabled = true;
        var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); if (data == null) data = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        data.renderPostProcessing = true; data.requiresDepthTexture = true;
        go.transform.position = new Vector3(x, y, z);
        go.transform.LookAt(new Vector3(tx, ty, tz));
        return "ok";
    }
    public static string Clear() { var go = GameObject.Find("Probe_View"); if (go) Object.DestroyImmediate(go); return "ok"; }
}
