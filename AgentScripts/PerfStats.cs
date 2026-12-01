// Statistiques de rendu en Play mode (vue du joueur) à deux endroits.
using KiriNoShima.Player; using UnityEditor; using UnityEngine;
var fpc = Object.FindAnyObjectByType<FirstPersonController>();
string r = "";
async System.Threading.Tasks.Task Sample(string label)
{
    float t0 = Time.realtimeSinceStartup; int f0 = Time.frameCount;
    await System.Threading.Tasks.Task.Delay(1500);
    float dt = (Time.realtimeSinceStartup - t0) / Mathf.Max(1, Time.frameCount - f0);
    r += $"{label}: tris={UnityStats.triangles / 1000}k verts={UnityStats.vertices / 1000}k drawCalls={UnityStats.drawCalls} setpass={UnityStats.setPassCalls} shadowCasters={UnityStats.shadowCasters} frame={dt * 1000:F1} ms\n";
}
var s = GameObject.Find("Markers/PlayerSpawn").transform;
fpc.Teleport(s.position + Vector3.up * 0.05f, 90f, 0f); await Sample("ponton");
fpc.Teleport(new Vector3(-6f, 4f, -8f), 20f, -5f); await Sample("centre → maison");
return r;
