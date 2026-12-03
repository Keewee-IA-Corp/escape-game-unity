// Coin de la montagne : le tunnel se traverse (ouest → est et retour), la crête ne se franchit pas,
// et on ne la contourne pas par l'eau. W maintenu, orientation corrigée toutes les 0,1 s vers la cible.
using System.Linq; using KiriNoShima.Player; using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
KiriNoShima.UI.MainMenu.DismissForTests();
var st = InputSystem.settings; var old = st.editorInputBehaviorInPlayMode;
st.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
foreach (var d in InputSystem.devices) if (d is Touchscreen) { InputSystem.RemoveDevice(d); break; }
GameInput.Instance.VirtualMove = Vector2.zero;
var fpc = Object.FindAnyObjectByType<FirstPersonController>();
var terrain = Object.FindAnyObjectByType<Terrain>();
Vector3 G(float x, float z) => new Vector3(x, terrain.SampleHeight(new Vector3(x, 0, z)) + terrain.transform.position.y + 0.1f, z);
float Yaw(Vector3 from, Vector3 to) => Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;

async System.Threading.Tasks.Task<Vector3> Walk(Vector3 from, Vector3 to, float seconds)
{
    fpc.Teleport(from, Yaw(from, to), 0f);
    int f0 = Time.frameCount + 3; await Wait.Until(() => Time.frameCount >= f0);
    float t0 = Time.realtimeSinceStartup;
    while (Time.realtimeSinceStartup - t0 < seconds)
    {
        var p = fpc.transform.position;
        if (new Vector2(to.x - p.x, to.z - p.z).magnitude < 0.6f) break;
        fpc.Teleport(p, Yaw(p, to), 0f);
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.W));
        float end = Time.realtimeSinceStartup + 0.1f; await Wait.Until(() => Time.realtimeSinceStartup >= end);
    }
    InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
    int f1 = Time.frameCount + 3; await Wait.Until(() => Time.frameCount >= f1);
    return fpc.transform.position;
}

var c = GameObject.Find("Dressing/Corner/Tunnel_Center").transform.position;
string r = $"tunnel en ({c.x:F1}, {c.z:F1})\n";
bool allOk = true;
void Check(string what, bool ok, Vector3 p) { allOk &= ok; r += $"{(ok ? "OK " : "ÉCHEC ")} {what} → arrivé en ({p.x:F1}, {p.y:F1}, {p.z:F1})\n"; }

// 1. Traversée aller et retour
var p1 = await Walk(G(c.x - 6.5f, c.z), G(c.x + 6.5f, c.z), 12f);
Check("traversée ouest → est (sortie du tunnel à +4 m)", p1.x > c.x + 5f, p1);
var p2 = await Walk(G(c.x + 6.5f, c.z), G(c.x - 6.5f, c.z), 10f);
Check("traversée est → ouest", p2.x < c.x - 5f, p2);
// 2. Depuis l'intérieur du coin, la crête bloque (sud, ouest, nord-ouest)
var p3 = await Walk(G(21f, 6.5f), G(21f, -4f), 5f);
Check("crête sud infranchissable", p3.z > 0.5f, p3);
var p4 = await Walk(G(17f, 11.5f), G(6f, 12.5f), 6f);
Check("crête ouest (au nord du tunnel) infranchissable", p4.x > 10f, p4);
var p5 = await Walk(G(18f, 3.8f), G(8f, 2f), 5f);
Check("crête ouest (au sud du tunnel) infranchissable", p5.x > 11f, p5);
// 3. Pas de contournement par l'eau (bout est, bout nord)
var p6 = await Walk(G(27f, -2f), G(28f, 9f), 6f);
Check("contournement par l'est impossible", p6.z < 2.5f, p6);
var p7 = await Walk(G(7f, 18f), G(17f, 19f), 6f);
Check("contournement par le nord impossible", p7.x < 11.5f, p7);
// 4. L'épreuve est jouable à l'intérieur : du tunnel jusqu'au point de visée du torii
var vp = GameObject.Find("Markers/Torii_ViewPoint").transform.position;
var p8 = await Walk(G(c.x + 4.5f, c.z), G(vp.x, vp.z), 8f);
Check("du tunnel au point de visée du torii", new Vector2(p8.x - vp.x, p8.z - vp.z).magnitude < 0.8f, p8);

var rune = GameObject.Find("Markers/Rune_Earth").transform;
var rp = rune.position + rune.forward * 1.4f;
var p9 = await Walk(G(c.x + 4.5f, c.z), G(rp.x, rp.z), 12f);
Check("du tunnel jusque devant la rune de la Terre", new Vector2(p9.x - rp.x, p9.z - rp.z).magnitude < 0.8f, p9);

st.editorInputBehaviorInPlayMode = old;
return r + (allOk ? "TUNNEL : tout est bon" : "TUNNEL : ÉCHEC");
