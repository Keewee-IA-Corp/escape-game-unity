// Sonde Play mode (phase 33) : reprise de l'énigme finale. Grille du coffre commencée → menu → Continuer (grille gardée,
// coffre fermé) ; coffre ouvert et deux orbes posées → menu → Continuer (coffre ouvert, orbes sur les mêmes coupelles) ;
// puis le bon code. Lancer : bash AgentScripts/RunSome.sh TestHouseResume
using System.Collections.Generic;
using System.Linq;
using KiriNoShima.Core;
using KiriNoShima.Player;
using KiriNoShima.Puzzles;
using KiriNoShima.UI;
using KiriNoShima.World;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

var log = new List<string>();
var spec = System.IO.File.Exists("AgentScripts/fullrun.order") ? System.IO.File.ReadAllText("AgentScripts/fullrun.order").Trim() : "Earth,Wind,Water,Fire";
var parts = spec.Split(';');
var order = parts[0].Split(',').Select(s => (Element)System.Enum.Parse(typeof(Element), s.Trim())).ToArray();
bool random = parts.Length > 1 && parts[1].Trim() == "random";
bool oldRandom = GameSettings.RandomCodes;
GameSettings.RandomCodes = random;
log.Add($"ordre : {string.Join(" → ", order)} ; codes aléatoires : {random}");

var st = InputSystem.settings; var oldB = st.editorInputBehaviorInPlayMode;
st.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
float tStart = Time.realtimeSinceStartup;

async System.Threading.Tasks.Task Pause(float s) { float e = Time.realtimeSinceStartup + s; while (Time.realtimeSinceStartup < e) await System.Threading.Tasks.Task.Delay(30); }
async System.Threading.Tasks.Task Frames(int n) { int f = Time.frameCount + n; while (Time.frameCount < f) await System.Threading.Tasks.Task.Delay(5); }
async System.Threading.Tasks.Task<bool> WaitFor(System.Func<bool> cond, float seconds) { float end = Time.realtimeSinceStartup + seconds; while (!cond() && Time.realtimeSinceStartup < end) await Pause(0.2f); return cond(); }
async System.Threading.Tasks.Task Key1(Key k) { InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(k)); await Frames(3); InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()); await Frames(3); }
FirstPersonController Fpc() => Object.FindAnyObjectByType<FirstPersonController>();
PlayerInteractor Inter() => Object.FindAnyObjectByType<PlayerInteractor>();
async System.Threading.Tasks.Task<string> AimAt(Vector3 stand, Vector3 target)
{
    var fpc = Fpc();
    Physics.Raycast(stand + Vector3.up * 1.2f, Vector3.down, out var g, 12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    var feet = g.point + Vector3.up * 0.03f; var d = target - (feet + Vector3.up * 1.62f);
    fpc.Teleport(feet, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, Mathf.Atan2(-d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
    await Frames(4);
    return Inter().PromptText;
}
async System.Threading.Tasks.Task Use(Vector3 stand, Vector3 target) { await AimAt(stand, target); await Key1(Key.E); }
bool Click(string label)
{
    var b = Object.FindObjectsByType<UnityEngine.UI.Button>().FirstOrDefault(x => x.isActiveAndEnabled && x.interactable && x.GetComponentInChildren<TextMeshProUGUI>()?.text == label);
    if (b == null) return false;
    b.onClick.Invoke(); return true;
}
async System.Threading.Tasks.Task<bool> Reload(string button)
{
    var before = GameManager.Instance;
    if (!Click(button)) { log.Add($"  ✗ bouton « {button} » introuvable"); return false; }
    bool ok = await WaitFor(() => GameManager.Instance != null && GameManager.Instance != before && SceneManager.GetActiveScene().isLoaded, 20f);
    await Pause(1.5f);
    return ok;
}

try
{
    await WaitFor(() => GameSession.InMenu, 10f);
    bool ok = await Reload(Loc.T("menu.play"));
    await Key1(Key.E);
    await WaitFor(() => !Fpc().IsBlocked, 8f);
    var gm = GameManager.Instance;
    foreach (var e in ElementInfo.All) gm.SolveRune(e);
    await Pause(2f);
    var chest = Object.FindAnyObjectByType<TangoChest>();
    var grid = (int[])gm.Codes.tango.Clone(); var sol = gm.Codes.tangoSolution;
    var filled = new List<int>();
    for (int i = 0; i < 36 && filled.Count < 5; i++) if (grid[i] == 0) { chest.Set(i, sol[i]); filled.Add(i); }
    var before = (int[])chest.Entries.Clone();
    GamePause.Set(true); await Pause(0.5f);
    ok = await Reload(Loc.T("ui.pause.mainmenu"));
    ok = await Reload(Loc.T("menu.continue"));
    gm = GameManager.Instance; chest = Object.FindAnyObjectByType<TangoChest>();
    log.Add($"reprise 1 : même grille={gm.Codes.tango.SequenceEqual(grid)}, cases gardées={chest.Entries.SequenceEqual(before)}, coffre fermé={!chest.IsOpen}, orbes cachées={chest.Orbs.All(o => !o.AtHome)}");

    chest.DebugOpen(instant: true); await Pause(0.5f);
    var altar = Object.FindAnyObjectByType<FinalAltarPuzzle>();
    var exp = altar.Expected;
    altar.Cups[0].Put(chest.Orb(exp[0]), instant: false); altar.Cups[1].Put(chest.Orb(exp[1]), instant: false);
    await Pause(1f);
    var placed = altar.Placed;
    GamePause.Set(true); await Pause(0.5f);
    ok = await Reload(Loc.T("ui.pause.mainmenu"));
    ok = await Reload(Loc.T("menu.continue"));
    await Pause(1f);
    chest = Object.FindAnyObjectByType<TangoChest>(); altar = Object.FindAnyObjectByType<FinalAltarPuzzle>();
    int home = chest.Orbs.Count(o => o.AtHome);
    log.Add($"reprise 2 : coffre ouvert={chest.IsOpen}, coupelles {string.Join("-", placed)} → {string.Join("-", altar.Placed)}, orbes au-dessus du coffre={home} (attendu 7), résolu={altar.IsSolved}");

    // Un mauvais code, puis le bon
    var wrong = Enumerable.Range(1, 9).Where(d => !exp.Contains(d)).Take(2).ToArray();
    altar.Cups[2].Put(chest.Orb(wrong[0]), instant: false); altar.Cups[3].Put(chest.Orb(wrong[1]), instant: false);
    await Pause(2.5f);
    log.Add($"mauvais code {string.Join("-", altar.Placed)} : résolu={altar.IsSolved}");
    altar.Cups[2].Put(chest.Orb(exp[2]), instant: false); await Pause(2.2f);
    altar.Cups[3].Put(chest.Orb(exp[3]), instant: false);
    bool solved = await WaitFor(() => altar.IsSolved && !altar.Busy, 10f);
    log.Add($"bon code {string.Join("-", altar.Placed)} : résolu={solved}, orbes remises au-dessus du coffre={chest.Orbs.Count(o => o.AtHome)} (attendu 5)");
}
catch (System.Exception ex) { log.Add("✗ EXCEPTION : " + ex.Message + " " + ex.StackTrace?.Split((char)10).FirstOrDefault()); }
finally
{
    GameSettings.RandomCodes = oldRandom;
    InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
    st.editorInputBehaviorInPlayMode = oldB;
}
return string.Join(System.Environment.NewLine, log);
