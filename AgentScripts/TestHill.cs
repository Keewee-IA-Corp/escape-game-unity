// Colline du Vent et grotte de la Terre : escaliers jusqu'au sommet (et retour), lanterne du Vent sur le palier,
// flancs infranchissables, chemin de derrière la maison jusqu'à la plage, entrée et sortie de la grotte.
// W maintenu, orientation corrigée toutes les 0,1 s vers la cible.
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

string r = "";
bool allOk = true;
string Dbg() { var q = fpc.transform.position; var cols = Physics.OverlapCapsule(q + Vector3.up * 0.4f, q + Vector3.up * 1.4f, 0.5f, ~0, QueryTriggerInteraction.Ignore).Where(c => c.transform.root != fpc.transform.root && !(c is TerrainCollider)).Select(c => c.name).Take(5);
  return $" [bloqué={fpc.IsBlocked}, contre : {string.Join(",", cols)}]"; }
void Check(string what, bool ok, Vector3 p) { if (!ok) what += Dbg(); allOk &= ok; r += $"{(ok ? "OK " : "ÉCHEC ")} {what} → arrivé en ({p.x:F1}, {p.y:F1}, {p.z:F1})\n"; }
async System.Threading.Tasks.Task<Vector3> Follow(Vector3[] pts, float secondsPerLeg)
{
    var p = pts[0];
    fpc.Teleport(pts[0], Yaw(pts[0], pts[1]), 0f);
    int f0 = Time.frameCount + 3; await Wait.Until(() => Time.frameCount >= f0);
    for (int i = 1; i < pts.Length; i++)
    {
        float t0 = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - t0 < secondsPerLeg)
        {
            p = fpc.transform.position;
            if (new Vector2(pts[i].x - p.x, pts[i].z - p.z).magnitude < 0.6f) break;
            fpc.Teleport(p, Yaw(p, pts[i]), 0f);
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.W));
            float end = Time.realtimeSinceStartup + 0.1f; await Wait.Until(() => Time.realtimeSinceStartup >= end);
        }
    }
    InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
    int f1 = Time.frameCount + 3; await Wait.Until(() => Time.frameCount >= f1);
    return fpc.transform.position;
}

// 1. Escaliers : du pied ouest jusqu'au plateau, en suivant le chemin (repères HillPath_i)
var plat = GameObject.Find("Island_Blockout/Hill/Plateau").transform.position;
var path = GameObject.Find("Markers").transform.Cast<Transform>().Where(t => t.name.StartsWith("HillPath_"))
    .OrderBy(t => int.Parse(t.name.Substring(9))).Select(t => t.position + Vector3.up * 0.1f).ToList();
var start = path[0] + (path[0] - path[3]).normalized * 2.5f; start = G(start.x, start.z);
var top = G(plat.x - 0.8f, plat.z + 0.5f);
var pts = new[] { start }.Concat(path.Where((_, i) => i % 3 == 0)).Concat(new[] { top }).ToArray();
var p1 = await Follow(pts, 6f);
Check($"escaliers jusqu'au sommet ({path.Count} repères)", p1.y > plat.y - 0.6f && new Vector2(p1.x - plat.x, p1.z - plat.z).magnitude < 2.5f, p1);
// Lanterne du Vent : on passe devant sur le palier
var wind = GameObject.Find("Markers/Rune_Wind").transform;
var wpt = wind.position + wind.forward * 1.3f;
var pw = await Walk(G(path[path.Count / 2].x, path[path.Count / 2].z), G(wpt.x, wpt.z), 6f);
Check("palier : devant la lanterne runique du Vent", new Vector2(pw.x - wpt.x, pw.z - wpt.z).magnitude < 0.8f, pw);
// Descente par les escaliers
var down = pts.Reverse().ToArray(); down[down.Length - 1] = start;
var p2 = await Follow(down, 6f);
Check("descente jusqu'au pied", p2.y < start.y + 0.6f && new Vector2(p2.x - start.x, p2.z - start.z).magnitude < 1.2f, p2);

// 2. Les flancs ne se gravissent pas (hors escaliers)
foreach (var a in new[] { 105f, 140f, 340f })
{
    var foot = G(plat.x + Mathf.Cos(a * Mathf.Deg2Rad) * 9.2f, plat.z + Mathf.Sin(a * Mathf.Deg2Rad) * 9.2f);
    var pf = await Walk(foot, G(plat.x, plat.z), 5f);
    Check($"flanc à {a}° infranchissable", pf.y < 5f, pf);
}

// 3. Derrière la maison → chemin → plage
var back = GameObject.Find("Markers").transform.Cast<Transform>().Where(t => t.name == "BackPath").Select(t => t.position + Vector3.up * 0.1f).ToArray();
var p3 = await Follow(back, 8f);
Check("chemin de derrière la maison jusqu'à la plage", new Vector2(p3.x - back[back.Length - 1].x, p3.z - back[back.Length - 1].z).magnitude < 0.8f, p3);

// 4. Plage → lanterne de la Terre → grotte (point de visée du torii) → retour sur la plage
var rune = GameObject.Find("Markers/Rune_Earth").transform;
var rp = rune.position + rune.forward * 1.4f;
var p4 = await Walk(back[back.Length - 1], G(rp.x, rp.z), 8f);
Check("jusque devant la lanterne runique de la Terre", new Vector2(p4.x - rp.x, p4.z - rp.z).magnitude < 0.8f, p4);
var corr = GameObject.Find("Island_Blockout/Hill/Corridor").transform;
var mouth = G(corr.position.x, corr.position.z + corr.localScale.z / 2f + 1.5f);
var vp = GameObject.Find("Markers/Torii_ViewPoint").transform.position;
// Porte de pierre fermée : on ne passe pas
var caveDoor = Object.FindAnyObjectByType<KiriNoShima.Puzzles.CaveDoor>();
var p4b = await Follow(new[] { G(rp.x, rp.z), mouth, new Vector3(corr.position.x, vp.y + 0.1f, corr.position.z) }, 8f);
Check("porte de pierre fermée : on reste dehors", p4b.z > caveDoor.transform.position.z + 0.3f, p4b);
caveDoor.SetOpen(true);
await Walk(p4b, mouth, 3f);
var p5 = await Follow(new[] { G(rp.x, rp.z), mouth, new Vector3(corr.position.x, vp.y + 0.1f, corr.position.z), vp + Vector3.up * 0.1f }, 8f);
Check("dans la grotte jusqu'au point de visée du torii", new Vector2(p5.x - vp.x, p5.z - vp.z).magnitude < 0.8f && Mathf.Abs(p5.y - vp.y) < 0.5f, p5);
// Jusqu'au pied de la stèle du sudoku (au fond de la salle), on peut la déchiffrer
var stele = GameObject.Find("Gameplay/Puzzles/EarthPuzzle").transform;
var sf = stele.position + stele.forward * 1.2f;
var p5b = await Walk(vp + Vector3.up * 0.1f, new Vector3(sf.x, vp.y + 0.1f, sf.z), 5f);
Check("jusqu'au pied de la stèle du sudoku", new Vector2(p5b.x - sf.x, p5b.z - sf.z).magnitude < 0.8f, p5b);
var p5c = await Walk(p5b, vp + Vector3.up * 0.1f, 5f);
var p6 = await Follow(new[] { vp + Vector3.up * 0.1f, new Vector3(corr.position.x, vp.y + 0.1f, corr.position.z), mouth }, 8f);
Check("ressortie de la grotte sur la plage", new Vector2(p6.x - mouth.x, p6.z - mouth.z).magnitude < 0.8f, p6);
// Les parois de la salle tiennent (on ne sort pas par le côté)
var ch = GameObject.Find("Island_Blockout/Hill/Chamber").transform;
var p7 = await Walk(new Vector3(ch.position.x, vp.y + 0.1f, ch.position.z), new Vector3(ch.position.x - 8f, vp.y, ch.position.z), 4f);
Check("paroi ouest de la salle", p7.x > ch.position.x - ch.localScale.x / 2f - 0.2f, p7);

st.editorInputBehaviorInPlayMode = old;
return r + (allOk ? "COLLINE : tout est bon" : "COLLINE : ÉCHEC");
