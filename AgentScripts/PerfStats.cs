// Statistiques de rendu en Play mode : menu principal puis vue du joueur à plusieurs endroits (phase 10).
using KiriNoShima.Player; using UnityEditor; using UnityEngine;
string r = "";
async System.Threading.Tasks.Task Sample(string label)
{
    float t0 = Time.realtimeSinceStartup; int f0 = Time.frameCount;
    await System.Threading.Tasks.Task.Delay(1500);
    float dt = (Time.realtimeSinceStartup - t0) / Mathf.Max(1, Time.frameCount - f0);
    r += $"{label,-22}: tris={UnityStats.triangles / 1000}k drawCalls={UnityStats.drawCalls} setpass={UnityStats.setPassCalls} shadowCasters={UnityStats.shadowCasters} frame={dt * 1000:F1} ms\n";
}
await System.Threading.Tasks.Task.Delay(3000);
await Sample("menu (orbite)");
KiriNoShima.UI.MainMenu.DismissForTests();
var fpc = Object.FindAnyObjectByType<FirstPersonController>();
var s = GameObject.Find("Markers/PlayerSpawn").transform;
fpc.Teleport(s.position + Vector3.up * 0.05f, 90f, 0f); await Sample("ponton");
fpc.Teleport(new Vector3(-6f, 4f, -8f), 20f, -5f); await Sample("centre → maison");
fpc.Teleport(new Vector3(0f, 4.3f, 4.2f), 0f, 0f); await Sample("intérieur → autel");
fpc.Teleport(new Vector3(12f, 1f, -24f), -30f, 0f); await Sample("passerelle SE → île");
foreach (var e in KiriNoShima.Core.ElementInfo.All) KiriNoShima.Core.GameManager.Instance.SolveRune(e);
await System.Threading.Tasks.Task.Delay(9000);
fpc.Teleport(new Vector3(-6f, 4f, -8f), 20f, -5f); await Sample("4 runes (montagne)");
return r;
