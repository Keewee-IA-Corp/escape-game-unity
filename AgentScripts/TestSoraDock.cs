// Sonde (phase 38) : Sora posée au bord du ponton, vue de la barque et de haut. Captures Screenshots/sora_dock_*.png
using System.Linq;
using KiriNoShima.Narrative;
using KiriNoShima.World;
using UnityEngine;
async System.Threading.Tasks.Task Pause(float s) { float e = Time.realtimeSinceStartup + s; while (Time.realtimeSinceStartup < e) await System.Threading.Tasks.Task.Delay(20); }
KiriNoShima.UI.MainMenu.DismissForTests(); await Pause(1f);
var cin = Object.FindAnyObjectByType<EndingCinematic>();
var summ = Object.FindAnyObjectByType<BoatSummoner>();
var f = typeof(BoatSummoner).GetField("arrival", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
var bf = typeof(BoatSummoner).GetField("boat", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
var dock = (Transform)f.GetValue(summ); var boat = (Transform)bf.GetValue(summ);
boat.position = dock.position; boat.gameObject.SetActive(true);
var m = typeof(EndingCinematic).GetMethod("DockEdge", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
var spot = (Vector3)m.Invoke(cin, new object[] { boat, dock });
var sora = SoraSpirit.Instance; sora.Anchor(spot, 3.5f); sora.StartCoroutine(sora.Appear()); await Pause(2f);
var g = new GameObject("DockCam"); var c = g.AddComponent<Camera>(); c.depth = 50; c.fieldOfView = 40;
var outward = dock.forward; outward.y = 0; outward.Normalize(); var side = Vector3.Cross(Vector3.up, outward);
void Shot(Vector3 pos, string n) { g.transform.position = pos; g.transform.LookAt(spot + Vector3.up * 0.6f); ScreenCapture.CaptureScreenshot($"Screenshots/sora_dock_{n}.png"); }
Shot(dock.position + outward * 8f + Vector3.up * 1.6f, "boat"); await Pause(0.5f);
Shot(spot + outward * 6f - side * 6f + Vector3.up * 5f, "high"); await Pause(0.5f);
Object.Destroy(g);
return $"point {spot}, arrivée {dock.position}";
