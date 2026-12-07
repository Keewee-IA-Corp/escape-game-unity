// Sonde Play mode : porte de la grotte de la Terre — blocs alignés (quart 0), vues de près et de loin (caméra de sonde).
// Lancer : bash AgentScripts/RunSome.sh DoorView
using System.Collections.Generic;
using System.Linq;
using KiriNoShima.Player;
using KiriNoShima.Puzzles;
using UnityEngine;
KiriNoShima.UI.MainMenu.DismissForTests();
var log = new List<string>();
async System.Threading.Tasks.Task Pause(float s) { float e = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= e); }
var fpc = Object.FindAnyObjectByType<FirstPersonController>();
var cave = Object.FindAnyObjectByType<CaveDoor>();
int q0 = QualitySettings.GetQualityLevel();
int qm = System.Array.IndexOf(QualitySettings.names, "Mobile"); if (qm >= 0) QualitySettings.SetQualityLevel(qm, true);
var c = cave.transform.position;
fpc.Teleport(c + Vector3.forward * 3f, 180f, 0f); fpc.Block();
await Pause(1f);
log.Add("blocs (x → index) : " + string.Join(" ", cave.Blocks.OrderBy(b => -b.transform.position.x).Select(b => $"{b.Index}@{b.transform.position.x:F2}")));
foreach (var b in cave.Blocks) b.SetQuarter(0, true);
var go = new GameObject("Probe_Door"); var cam = go.AddComponent<Camera>(); cam.depth = 100; cam.fieldOfView = 60f; cam.nearClipPlane = 0.05f;
var ucd = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); ucd.renderPostProcessing = true;
async System.Threading.Tasks.Task Shot(Vector3 from, Vector3 to, string name) { go.transform.position = from; go.transform.LookAt(to); await Pause(1.0f); ScreenCapture.CaptureScreenshot("Screenshots/" + name + ".png"); await Pause(0.3f); }
await Shot(c + new Vector3(0, 2.0f, 5.5f), c + new Vector3(0, 1.9f, 0), "door_solved");
await Shot(c + new Vector3(-1.6f, 1.5f, 2.2f), c + new Vector3(0.3f, 1.4f, 0), "door_close");
await Shot(c + new Vector3(1.2f, 2.6f, 1.6f), c + new Vector3(0, 2.9f, 0), "door_kanji");
foreach (var b in cave.Blocks) b.SetQuarter(b.Index + 1, true);
await Shot(c + new Vector3(0, 2.0f, 5.5f), c + new Vector3(0, 1.9f, 0), "door_mixed");
Object.Destroy(go);
fpc.Unblock();
QualitySettings.SetQualityLevel(q0, true);
return string.Join("\n", log);
