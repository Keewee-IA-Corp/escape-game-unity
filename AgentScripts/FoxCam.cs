// Caméra temporaire « Probe_Fox » qui regarde un renard de près (capture --source camera --camera Probe_Fox), puis Clear.
// Create(nom du renard, distance, hauteur, angle autour du renard depuis son avant)
using UnityEngine;
public static class FoxCam
{
    public static string Create(string fox, float dist, float height, float side)
    {
        Clear();
        var f = GameObject.Find(fox).transform;
        var cam = new GameObject("Probe_Fox").AddComponent<Camera>();
        var main = Camera.main; if (main) cam.CopyFrom(main);
        cam.fieldOfView = 45f;
        var dir = Quaternion.Euler(0, side, 0) * f.forward;
        cam.transform.position = f.position + dir * dist + Vector3.up * height;
        cam.transform.LookAt(f.position + Vector3.up * 0.35f);
        cam.enabled = false;
        return "caméra en " + cam.transform.position + ", renard " + f.position;
    }
    public static string Clear() { var o = GameObject.Find("Probe_Fox"); if (o) Object.DestroyImmediate(o); return "ok"; }
}
