// Sonde tactile (Play mode) : écran tactile virtuel, joystick à gauche, glissé à droite.
using KiriNoShima.Player; using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
// Phase 8 : le menu principal s'affiche au lancement ; les sondes le ferment (sans prologue)
KiriNoShima.UI.MainMenu.DismissForTests();
var settings = InputSystem.settings; var old = settings.editorInputBehaviorInPlayMode;
settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
var ts = InputSystem.AddDevice<Touchscreen>();
var fpc = Object.FindAnyObjectByType<FirstPersonController>();
var s = GameObject.Find("Markers/PlayerSpawn").transform; fpc.Teleport(s.position + Vector3.up * 0.05f, s.eulerAngles.y, 0f);
async System.Threading.Tasks.Task F(int n) { int f = Time.frameCount + n; await Wait.Until(() => Time.frameCount >= f); }
void T(int id, UnityEngine.InputSystem.TouchPhase ph, Vector2 pos) => InputSystem.QueueStateEvent(ts, new TouchState { touchId = id, phase = ph, position = pos });
// Laisser passer les premières images (chargement, calcul des sons) : des événements tactiles s'y perdent
await System.Threading.Tasks.Task.Delay(2000);
await F(3);
var p0 = fpc.transform.position; float y0 = fpc.Yaw;
Vector2 a = new Vector2(Screen.width * 0.2f, Screen.height * 0.3f);
Vector2 b = new Vector2(Screen.width * 0.7f, Screen.height * 0.5f);
T(1, UnityEngine.InputSystem.TouchPhase.Began, a); T(2, UnityEngine.InputSystem.TouchPhase.Began, b); await F(2);
for (int i = 1; i <= 30; i++) { T(1, UnityEngine.InputSystem.TouchPhase.Moved, a + new Vector2(0, 90)); T(2, UnityEngine.InputSystem.TouchPhase.Moved, b + new Vector2(i * 4, 0)); await F(1); }
string vm = GameInput.Instance.VirtualMove.ToString("F2"); string dev = GameInput.Instance.LastDevice.ToString();
await System.Threading.Tasks.Task.Delay(800);
var p1 = fpc.transform.position;
string res = $"device={dev} virtualMove={vm} déplacement={Vector3.Distance(p0, p1):F2} m yaw {y0:F1}->{fpc.Yaw:F1}"
    + (Mathf.Abs(Mathf.DeltaAngle(y0, fpc.Yaw)) > 1f ? " → rotation OK" : " → ÉCHEC : la caméra n'a pas tourné");
return res;
