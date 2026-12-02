// Le joueur doit pouvoir suivre le chemin de pierres (passerelle sud-est → maison) sans être bloqué.
// W maintenu ; toutes les 0,1 s on oriente le joueur vers la pierre suivante (Teleport sur place, sans déplacement).
using System.Linq; using KiriNoShima.Player; using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
KiriNoShima.UI.MainMenu.DismissForTests();
var st = InputSystem.settings; var old = st.editorInputBehaviorInPlayMode;
st.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
foreach (var d in InputSystem.devices) if (d is Touchscreen) { InputSystem.RemoveDevice(d); break; }
GameInput.Instance.VirtualMove = Vector2.zero;
var fpc = Object.FindAnyObjectByType<FirstPersonController>();
var stones = GameObject.Find("Island_Blockout/Path").transform.Cast<Transform>().Where(t => t.name.StartsWith("Stone_"))
    .OrderBy(t => int.Parse(t.name.Substring(t.name.LastIndexOf('_') + 1))).Select(t => t.position).ToList();
float Yaw(Vector3 from, Vector3 to) => Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;
string r = $"{stones.Count} pierres\n";
fpc.Teleport(stones[0] + Vector3.up * 0.1f, Yaw(stones[0], stones[2]), 0f);
int f0 = Time.frameCount + 3; await Wait.Until(() => Time.frameCount >= f0);
InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.W));
int reached = 0; float worst = 0f; int worstIdx = -1; float maxRise = 0f;
float t0 = Time.realtimeSinceStartup;
for (int i = 2; i < stones.Count; i += 2)
{
    float seg = Time.realtimeSinceStartup;
    bool ok = false;
    while (Time.realtimeSinceStartup - seg < 4f)
    {
        var p = fpc.transform.position;
        var flat = new Vector2(stones[i].x - p.x, stones[i].z - p.z);
        if (flat.magnitude < 0.6f) { ok = true; break; }
        fpc.Teleport(p, Yaw(p, stones[i]), 0f);
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.W));
        float end = Time.realtimeSinceStartup + 0.1f; await Wait.Until(() => Time.realtimeSinceStartup >= end);
        // Saut vertical anormal au-dessus d'une pierre (la capsule faisait une bosse de ~0,4 m)
        float rise = fpc.transform.position.y - (Object.FindAnyObjectByType<Terrain>().SampleHeight(fpc.transform.position) + Object.FindAnyObjectByType<Terrain>().transform.position.y);
        maxRise = Mathf.Max(maxRise, rise);
    }
    float dt = Time.realtimeSinceStartup - seg;
    if (dt > worst) { worst = dt; worstIdx = i; }
    if (!ok) { r += $"BLOQUÉ avant la pierre {i} en {fpc.transform.position}\n"; break; }
    reached = i;
}
InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
st.editorInputBehaviorInPlayMode = old;
r += $"pierre atteinte {reached}/{stones.Count - 1}, durée {Time.realtimeSinceStartup - t0:F1} s, pire segment {worst:F2} s (pierre {worstIdx}), pieds au plus haut {maxRise:F2} m au-dessus du terrain";
return r;
