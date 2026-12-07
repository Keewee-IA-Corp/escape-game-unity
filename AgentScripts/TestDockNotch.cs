// Sonde Play mode (phase 39) : du bout du ponton de fin, le joueur monte au plateau par le passage creusé dans le talus.
// Captures Screenshots/notch_play_*.png
using System.Collections.Generic;
using KiriNoShima.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
var log = new List<string>();
async System.Threading.Tasks.Task Pause(float s) { float e = Time.realtimeSinceStartup + s; while (Time.realtimeSinceStartup < e) await System.Threading.Tasks.Task.Delay(20); }
var st = InputSystem.settings; var oldB = st.editorInputBehaviorInPlayMode;
st.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
try
{
    KiriNoShima.UI.MainMenu.DismissForTests(); await Pause(1.5f);
    var fpc = Object.FindAnyObjectByType<FirstPersonController>();
    var dock = GameObject.Find("Dock_SouthEast").transform;
    var inland = -dock.forward; inland.y = 0; inland.Normalize();
    var shore = dock.position - dock.forward * 6f;
    var start = shore - inland * 3.5f; start.y = dock.position.y + 0.1f;
    float yaw = Mathf.Atan2(inland.x, inland.z) * Mathf.Rad2Deg;
    fpc.Teleport(start, yaw, 6f); await Pause(1.2f);
    ScreenCapture.CaptureScreenshot("Screenshots/notch_play_0.png"); await Pause(0.5f);
    var p0 = fpc.transform.position;
    InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.W));
    for (int k = 1; k <= 3; k++) { await Pause(1.3f); if (k == 2) ScreenCapture.CaptureScreenshot("Screenshots/notch_play_1.png"); }
    await Pause(1.5f);
    InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()); await Pause(0.4f);
    var p1 = fpc.transform.position;
    log.Add($"départ y={p0.y:F2}, arrivée y={p1.y:F2} après {Vector3.Distance(new Vector3(p0.x,0,p0.z), new Vector3(p1.x,0,p1.z)):F1} m → plateau atteint={p1.y > 2.4f}");
    // Retour : descente vers le ponton
    fpc.Teleport(p1, yaw + 180f, 8f); await Pause(0.8f);
    ScreenCapture.CaptureScreenshot("Screenshots/notch_play_2.png"); await Pause(0.4f);
    InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.W)); await Pause(4.5f);
    InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()); await Pause(0.4f);
    var p2 = fpc.transform.position;
    log.Add($"descente : y={p2.y:F2}, sur le ponton={Vector3.Distance(new Vector3(p2.x,0,p2.z), new Vector3(start.x,0,start.z)) < 2.5f || p2.y < 1.3f}");
}
catch (System.Exception ex) { log.Add("✗ " + ex.Message); }
finally { st.editorInputBehaviorInPlayMode = oldB; }
return string.Join(System.Environment.NewLine, log);
