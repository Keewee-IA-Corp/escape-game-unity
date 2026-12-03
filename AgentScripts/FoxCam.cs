// Caméra temporaire « Probe_Fox » qui regarde le renard de près (capture --source camera --camera Probe_Fox), puis Clear.
using KiriNoShima.World;
using UnityEngine;
public static class FoxCam
{
    public static string Create(float dist, float height, float side)
    {
        Clear();
        var fox = Object.FindAnyObjectByType<FoxController>().transform;
        var cam = new GameObject("Probe_Fox").AddComponent<Camera>();
        var main = Camera.main; if (main) { cam.CopyFrom(main); }
        cam.fieldOfView = 50f;
        var dir = Quaternion.Euler(0, side, 0) * fox.forward;
        cam.transform.position = fox.position + dir * dist + Vector3.up * height;
        cam.transform.LookAt(fox.position + Vector3.up * 0.3f);
        cam.enabled = false;
        return "caméra en " + cam.transform.position + ", renard " + fox.position;
    }
    public static string Clear() { var o = GameObject.Find("Probe_Fox"); if (o) Object.DestroyImmediate(o); return "ok"; }
}
