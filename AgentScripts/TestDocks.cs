// Depuis l'île, on doit pouvoir marcher jusqu'au bout de la passerelle sud-est et sur la plate-forme sud.
using KiriNoShima.Player; using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
// Phase 8 : le menu principal s'affiche au lancement ; les sondes le ferment (sans prologue)
KiriNoShima.UI.MainMenu.DismissForTests();
var st = InputSystem.settings; var old = st.editorInputBehaviorInPlayMode;
st.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
var fpc = Object.FindAnyObjectByType<FirstPersonController>();
// Le brouillard avance pendant une longue session de tests : on le repousse pour tester l'accès aux pontons seul
var fogCtl = Object.FindAnyObjectByType<KiriNoShima.World.FogController>(); if (fogCtl != null) fogCtl.DebugAddMargin(60f);
async System.Threading.Tasks.Task<Vector3> Walk(Vector3 from, Vector3 toward, float secs)
{
    var d = toward - from; float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
    Physics.Raycast(from + Vector3.up * 5f, Vector3.down, out var h, 20f);
    fpc.Teleport(h.point + Vector3.up * 0.05f, yaw, 0f);
    int f = Time.frameCount + 3; await Wait.Until(() => Time.frameCount >= f);
    InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.W));
    float end = Time.realtimeSinceStartup + secs; await Wait.Until(() => Time.realtimeSinceStartup >= end);
    InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
    return fpc.transform.position;
}
var boat = GameObject.Find("Markers/Boat_Arrival").transform.position;
var start = GameObject.Find("Markers/Path_Start").transform.position;
var inland = start + (start - boat).normalized * 3f;
var p = await Walk(inland, boat, 6f);
string r = $"passerelle SE: arrivée ({p.x:F1},{p.y:F2},{p.z:F1}), distance au bout = {Vector2.Distance(new Vector2(p.x, p.z), new Vector2(boat.x, boat.z)):F1} m (bout à ~3 m de la barque)\n";
var dock = GameObject.Find("Island_Blockout/Docks/Dock_South").transform.position;
var toCenter = new Vector3(-dock.x, 0, -dock.z).normalized; var land = new Vector3(dock.x, 0, dock.z) + toCenter * 5.5f;   // juste devant la plate-forme, côté rive
p = await Walk(land, dock, 4f);
r += $"plate-forme sud: arrivée ({p.x:F1},{p.y:F2},{p.z:F1}), centre ({dock.x:F1},{dock.z:F1})";
st.editorInputBehaviorInPlayMode = old;
return r;
