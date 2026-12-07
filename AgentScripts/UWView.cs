// Sonde Play mode : plongée sous le ponton (tornade) puis captures de la scène sous-marine et du corail.
// Lancer : bash AgentScripts/RunSome.sh UWView
using System.Collections.Generic;
using System.Linq;
using KiriNoShima.Core;
using KiriNoShima.Player;
using KiriNoShima.Puzzles;
using KiriNoShima.World;
using UnityEngine;
KiriNoShima.UI.MainMenu.DismissForTests();
var log = new List<string>();
async System.Threading.Tasks.Task Pause(float s) { float e = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= e); }
var fpc = Object.FindAnyObjectByType<FirstPersonController>();
var water = Object.FindAnyObjectByType<WaterPuzzle>();
var dive = UnderwaterDive.Instance;
var coral = Object.FindAnyObjectByType<CoralPuzzle>();
int q0 = QualitySettings.GetQualityLevel();
int qm = System.Array.IndexOf(QualitySettings.names, "Mobile"); if (qm >= 0) QualitySettings.SetQualityLevel(qm, true);   // qualité du WebGL
await Pause(1f);
var b1 = water.Basins.First(b => b.Index == 1).transform.position;
fpc.Teleport(new Vector3(b1.x, 0.7f, -0.6f), 180f, 10f);
await Pause(0.8f);
water.DiveNow();
await Pause(1.4f); ScreenCapture.CaptureScreenshot("Screenshots/uw_tornado1.png");
await Pause(0.8f); ScreenCapture.CaptureScreenshot("Screenshots/uw_tornado2.png");
await Pause(1.0f); ScreenCapture.CaptureScreenshot("Screenshots/uw_tornado3.png");
float t0 = Time.realtimeSinceStartup;
await Wait.Until(() => (UnderwaterDive.Active && !dive.Busy) || Time.realtimeSinceStartup - t0 > 20f);
log.Add($"sous l'eau={UnderwaterDive.Active} flotte={fpc.Floating} pos={fpc.transform.position:F2}");
fpc.Block(); fpc.SetView(180f, 4f);   // la vraie souris ne doit pas tourner la vue pendant les captures
await Pause(1.5f); ScreenCapture.CaptureScreenshot("Screenshots/uw_view1.png");
fpc.SetView(fpc.Yaw + 70f, -5f); await Pause(1f); ScreenCapture.CaptureScreenshot("Screenshots/uw_view2.png");
fpc.SetView(fpc.Yaw - 140f, -5f); await Pause(1f); ScreenCapture.CaptureScreenshot("Screenshots/uw_view3.png");
fpc.SetView(fpc.Yaw + 70f, -40f); await Pause(1f); ScreenCapture.CaptureScreenshot("Screenshots/uw_view4.png");
fpc.SetView(fpc.Yaw, 30f); await Pause(1f); ScreenCapture.CaptureScreenshot("Screenshots/uw_view5.png");
fpc.SetView(180f, 4f); fpc.Unblock(); await Pause(0.5f);
var pi = Object.FindAnyObjectByType<PlayerInteractor>();
log.Add($"invite : {pi.PromptText}");
coral.Enter();
await Pause(1.5f);
// quelques coups pour montrer les états (perle, vide, erreur)
int pearl = System.Array.FindIndex(coral.Code, c => c == 1), empty = System.Array.FindIndex(coral.Code, (c) => c == 0);
for (int i = 0; i < coral.Code.Length; i++) if (coral.Code[i] == 0 && coral.Marks[i] == 0) { coral.Mark(i, false); break; }
coral.Mark(pearl, true);
await Pause(0.4f); ScreenCapture.CaptureScreenshot("Screenshots/uw_coral1.png");
log.Add($"corail : perles restantes {coral.PearlsLeft}, erreurs {coral.Mistakes}, alvéoles {coral.Code.Count(c => c >= 0)}, perles {coral.Code.Count(c => c == 1)}, dévoilées {coral.Marks.Count(m => m == 2)}");
// mi-partie : la moitié des alvéoles cachées résolues, sélection sur une alvéole cachée
var hidden = Enumerable.Range(0, coral.Code.Length).Where(i => coral.Code[i] >= 0 && coral.Marks[i] == 0).ToList();
for (int k = 0; k < hidden.Count / 2; k++) { coral.Mark(hidden[k], coral.Code[hidden[k]] == 1); await Pause(0.03f); }
coral.Select(hidden[hidden.Count / 2 + 1]);
await Pause(2.5f); ScreenCapture.CaptureScreenshot("Screenshots/uw_coral2.png");
await Pause(0.3f);
foreach (var i in hidden.Skip(hidden.Count / 2)) { coral.Mark(i, coral.Code[i] == 1); await Pause(0.03f); }
await Pause(0.9f); ScreenCapture.CaptureScreenshot("Screenshots/uw_coral3.png");
// retour au ponton, face à la lanterne, puis éveil de la rune
var gm = KiriNoShima.Core.GameManager.Instance;
float t1 = Time.realtimeSinceStartup;
await Wait.Until(() => UnderwaterDive.Instance.Busy || Time.realtimeSinceStartup - t1 > 10f);
await Wait.Until(() => !UnderwaterDive.Active || Time.realtimeSinceStartup - t1 > 20f);
await Pause(0.5f); ScreenCapture.CaptureScreenshot("Screenshots/uw_return1.png");
await Pause(1.6f); ScreenCapture.CaptureScreenshot("Screenshots/uw_return2.png");
await Pause(2f); ScreenCapture.CaptureScreenshot("Screenshots/uw_return3.png");
log.Add($"retour : {fpc.transform.position} lacet {fpc.Yaw:F0}, rune de l'Eau={gm.IsSolved(KiriNoShima.Core.Element.Water)}");
await Pause(0.3f);
QualitySettings.SetQualityLevel(q0, true);
return string.Join("\n", log);
