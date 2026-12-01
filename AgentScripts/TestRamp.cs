// Le joueur doit pouvoir quitter le ponton ouest et monter sur l'île (W maintenu, depuis le point de départ).
using KiriNoShima.Player; using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
// Phase 8 : le menu principal s'affiche au lancement ; les sondes le ferment (sans prologue)
KiriNoShima.UI.MainMenu.DismissForTests();
var st = InputSystem.settings; var old = st.editorInputBehaviorInPlayMode;
st.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
foreach (var d in InputSystem.devices) if (d is Touchscreen) { InputSystem.RemoveDevice(d); break; }
GameInput.Instance.VirtualMove = Vector2.zero;
var fpc = Object.FindAnyObjectByType<FirstPersonController>();
var s = GameObject.Find("Markers/PlayerSpawn").transform;
string r = "";
foreach (float yaw in new[] { 90f, 80f, 100f, 70f, 110f })
{
    fpc.Teleport(s.position + Vector3.up * 0.05f, yaw, 0f);
    int f = Time.frameCount + 3; await Wait.Until(() => Time.frameCount >= f);
    InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.W));
    float end = Time.realtimeSinceStartup + 6f; await Wait.Until(() => Time.realtimeSinceStartup >= end);
    InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
    var p = fpc.transform.position;
    r += $"yaw {yaw}: arrivée ({p.x:F1}, {p.y:F2}, {p.z:F1})\n";
}
st.editorInputBehaviorInPlayMode = old;
return r;
