// Captures Play mode de l'énigme finale (phase 33) : bash AgentScripts/RunSome.sh HouseShots
using System.Collections.Generic;
using System.Linq;
using KiriNoShima.Player;
using KiriNoShima.Puzzles;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

var log = new List<string>();
var st = InputSystem.settings; var oldB = st.editorInputBehaviorInPlayMode;
st.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
async System.Threading.Tasks.Task Pause(float s) { float e = Time.realtimeSinceStartup + s; while (Time.realtimeSinceStartup < e) await System.Threading.Tasks.Task.Delay(30); }
async System.Threading.Tasks.Task Frames(int n) { int f = Time.frameCount + n; while (Time.frameCount < f) await System.Threading.Tasks.Task.Delay(5); }
async System.Threading.Tasks.Task Key1(Key k) { InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(k)); await Frames(3); InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()); await Frames(3); }
async System.Threading.Tasks.Task<string> AimAt(Vector3 stand, Vector3 target)
{
    var fpc = Object.FindAnyObjectByType<FirstPersonController>();
    Physics.Raycast(stand + Vector3.up * 1.2f, Vector3.down, out var g, 12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    var feet = g.point + Vector3.up * 0.03f; var d = target - (feet + Vector3.up * 1.62f);
    fpc.Teleport(feet, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, Mathf.Atan2(-d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
    await Frames(4);
    return Object.FindAnyObjectByType<PlayerInteractor>().PromptText;
}
async System.Threading.Tasks.Task Shot(string name) { await Pause(0.4f); ScreenCapture.CaptureScreenshot($"Screenshots/{name}.png"); await Pause(0.6f); }
try
{
    await Pause(2f);
    KiriNoShima.UI.MainMenu.DismissForTests(); await Pause(1f);
    var chest = Object.FindAnyObjectByType<TangoChest>();
    var lockP = chest.transform.Find("TangoBoard").position;
    // Vue d'ensemble depuis la porte
    await AimAt(new Vector3(0.3f, 4.3f, 3.0f), new Vector3(0.8f, 5.2f, 8f)); await Shot("house_play_room");
    log.Add("invite serrure : " + await AimAt(new Vector3(lockP.x, 4.3f, lockP.z - 1.2f), lockP));
    await Key1(Key.E); await Pause(1.2f);
    // Quelques cases, dont un conflit volontaire (trois soleils d'affilée sur une ligne)
    var giv = chest.Givens; var sol = chest.Solution;
    int placed = 0;
    for (int i = 0; i < 36 && placed < 8; i++) if (giv[i] == 0) { chest.Set(i, sol[i]); placed++; }
    int row = Enumerable.Range(0, 6).First(r => Enumerable.Range(0, 3).All(c => giv[r * 6 + c] == 0));
    for (int c = 0; c < 3; c++) chest.Set(row * 6 + c, TangoGenerator.Sun);
    await Shot("house_play_lock");
    log.Add($"serrure : vue={chest.IsFocused}, conflits ligne {row + 1}");
    for (int c = 0; c < 3; c++) chest.Set(row * 6 + c, TangoGenerator.Empty);
    await Key1(Key.Escape); await Pause(1f);
    chest.DebugOpen(); await Pause(4.5f);
    await AimAt(new Vector3(lockP.x - 0.4f, 4.3f, lockP.z - 1.9f), lockP + Vector3.up * 0.9f); await Shot("house_play_orbs");
    var orb = chest.Orb(7); var op = orb.transform.position;
    log.Add("invite orbe : " + await AimAt(new Vector3(op.x, 4.3f, op.z - 1.3f), op));
    await Key1(Key.E); await Pause(0.5f);
    var altar = Object.FindAnyObjectByType<FinalAltarPuzzle>();
    var cp = altar.Cups[1].Seat;
    log.Add("invite coupelle : " + await AimAt(new Vector3(cp.x - 0.3f, 4.3f, cp.z - 1.0f), cp));
    await Shot("house_play_carry");
    altar.DebugSolve(); await Pause(5f);
    await AimAt(new Vector3(-0.6f, 4.3f, 4.4f), new Vector3(0, 5.3f, 6f)); await Shot("house_play_solved");
    log.Add($"fontaine résolue={altar.IsSolved}");
}
catch (System.Exception ex) { log.Add("✗ " + ex.Message + " " + ex.StackTrace?.Split('\n').FirstOrDefault()); }
finally { st.editorInputBehaviorInPlayMode = oldB; }
return string.Join("\n", log);
