using UnityEditor; using UnityEngine;
public static class SkyTest
{
    public static string Make(float rot)
    {
        RenderSettings.skybox.SetFloat("_Rotation", rot);
        var g = GameObject.Find("SkyCam") ?? new GameObject("SkyCam"); var c = g.GetComponent<Camera>(); if (c == null) c = g.AddComponent<Camera>(); c.enabled = false; c.fieldOfView = 90;
        g.transform.SetPositionAndRotation(new Vector3(0, 40, 0), Quaternion.Euler(-20f, -120f, 0));
        return "rot " + rot;
    }
    public static string Clear() { var g = GameObject.Find("SkyCam"); if (g) Object.DestroyImmediate(g); return "ok"; }
}
