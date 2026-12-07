// Caméras temporaires pour voir l'affaissement du talus (phase 39). Create puis capture --camera NotchCam_*, puis Clear.
using UnityEngine;
public static class NotchView
{
    static void Cam(string name, Vector3 pos, Vector3 look, float fov)
    {
        var g = GameObject.Find(name); if (g == null) g = new GameObject(name);
        var c = g.GetComponent<Camera>(); if (c == null) c = g.AddComponent<Camera>(); c.enabled = false; c.fieldOfView = fov; c.depth = 120;
        g.transform.position = pos; g.transform.LookAt(look);
    }
    public static string Create()
    {
        var dock = GameObject.Find("Dock_SouthEast").transform;
        var shore = dock.position - dock.forward * 6f;
        var inland = -dock.forward; inland.y = 0; inland.Normalize();
        var right = Vector3.Cross(Vector3.up, inland);
        Cam("NotchCam_Dock", shore - inland * 3.5f + Vector3.up * 1.62f, shore + inland * 8f + Vector3.up * 2.3f, 60);
        Cam("NotchCam_Side", shore + inland * 2f + right * 9f + Vector3.up * 4f, shore + inland * 3f + Vector3.up * 1.2f, 55);
        Cam("NotchCam_Top", shore + inland * 9f + Vector3.up * 3.6f, shore + Vector3.up * 0.5f, 60);
        var st = GameObject.Find("Island_Blockout/Path/Stone_3").transform.position;
        Cam("NotchCam_Stone", st + right * 1.6f + Vector3.up * 0.35f - inland * 0.3f, st + inland * 1f, 50);
        return "ok";
    }
    public static string Clear() { foreach (var n in new[] { "NotchCam_Dock", "NotchCam_Side", "NotchCam_Top", "NotchCam_Stone" }) { var g = GameObject.Find(n); if (g) Object.DestroyImmediate(g); } return "ok"; }
}
