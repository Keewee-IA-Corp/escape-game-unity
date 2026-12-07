// Sonde Play mode (phase 7) : porte → entrée dans la maison → coffret (visée + E) → clochette → barque → fin.
// Lancer en Play mode : unity command script eval --file AgentScripts/TestEnding.cs -- --timeout 240
using System.Collections.Generic;
using System.Linq;
using KiriNoShima.Core;
using KiriNoShima.Player;
using KiriNoShima.Puzzles;
using KiriNoShima.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
// Phase 8 : le menu principal s'affiche au lancement ; les sondes le ferment (sans prologue)
KiriNoShima.UI.MainMenu.DismissForTests();

var log = new List<string>();
var st = InputSystem.settings; var oldB = st.editorInputBehaviorInPlayMode;
st.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
var gm = GameManager.Instance;
var fpc = Object.FindAnyObjectByType<FirstPersonController>();
var interactor = Object.FindAnyObjectByType<PlayerInteractor>();
var events = new List<string>();
System.Action<FinalPuzzleSolvedEvent> a1 = _ => events.Add("coffret"); System.Action<BellRungEvent> a2 = _ => events.Add("clochette");
System.Action<BoatArrivedEvent> a3 = _ => events.Add("barque"); System.Action<EndingStartedEvent> a4 = _ => events.Add("fin");
EventBus.Subscribe(a1); EventBus.Subscribe(a2); EventBus.Subscribe(a3); EventBus.Subscribe(a4);

async System.Threading.Tasks.Task Pause(float s) { float e = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= e); }
// Attente bornée (Wait.Until s'arrête à 10 s par défaut)
async System.Threading.Tasks.Task<bool> WaitFor(System.Func<bool> cond, float seconds) { float end = Time.realtimeSinceStartup + seconds; while (!cond() && Time.realtimeSinceStartup < end) await Pause(0.25f); return cond(); }
async System.Threading.Tasks.Task Key1(Key k) { InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(k)); int f = Time.frameCount + 3; await Wait.Until(() => Time.frameCount >= f); InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()); f = Time.frameCount + 3; await Wait.Until(() => Time.frameCount >= f); }
async System.Threading.Tasks.Task<string> AimAt(Vector3 stand, Vector3 target)
{
    Physics.Raycast(stand + Vector3.up * 1.2f, Vector3.down, out var g, 12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    var feet = g.point + Vector3.up * 0.03f; var d = target - (feet + Vector3.up * 1.62f);
    fpc.Teleport(feet, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, Mathf.Atan2(-d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
    int f = Time.frameCount + 4; await Wait.Until(() => Time.frameCount >= f);
    return interactor.PromptText;
}
async System.Threading.Tasks.Task Use(Vector3 stand, Vector3 target) { await AimAt(stand, target); await Key1(Key.E); }
try
{
    await Pause(1f);
    foreach (var e in ElementInfo.All) gm.SolveRune(e);
    await Pause(9f);
    var door = Object.FindAnyObjectByType<MainDoor>();
    var dp = door.transform.position;
    var p1 = await AimAt(new Vector3(dp.x, dp.y, dp.z - 1.6f), dp);
    await Key1(Key.E); await Pause(2.2f);
    log.Add($"porte : invite « {p1} », ouverte={door.IsOpen}");

    // Entrer à pied : depuis l'engawa, face au nord, W pendant 2,5 s
    await AimAt(new Vector3(0f, dp.y, dp.z - 1.3f), new Vector3(0f, dp.y + 0.6f, dp.z + 5f));
    InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.W));
    await Pause(2.5f);
    InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()); await Pause(0.3f);
    var pp = fpc.transform.position;
    log.Add($"entrée à pied : joueur en z={pp.z:F2} (porte z={dp.z:F2}), y={pp.y:F2} → à l'intérieur={pp.z > dp.z + 1f}");

    // Coffre : la serrure soleils/lunes (vue rapprochée, trois cases au clic de souris, le reste par l'API), puis les orbes
    var chest = Object.FindAnyObjectByType<TangoChest>();
    var lockP = chest.transform.Find("TangoBoard").position;
    await Use(new Vector3(lockP.x, lockP.y, lockP.z - 1.2f), lockP);
    bool inLock = await WaitFor(() => chest.IsFocused, 3f); await Pause(0.8f);
    var sol = chest.Solution; var giv = chest.Givens;
    int clicked = 0;
    for (int i = 0; i < 36; i++)
    {
        if (giv[i] != 0) continue;
        if (clicked < 3)
        {
            var sp = chest.CellScreen(i);
            for (int k = 0; k < sol[i]; k++)   // soleil : 1 clic, lune : 2 clics
            {
                InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = sp, buttons = 0 }); await Pause(0.12f);
                InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = sp, buttons = 1 }); await Pause(0.1f);
                InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = sp, buttons = 0 }); await Pause(0.12f);
            }
            if (chest.Entries[i] == sol[i]) clicked++;
            else { log.Add($"  ✗ clic sur la case {i} : {chest.Entries[i]} au lieu de {sol[i]}"); chest.Set(i, sol[i]); clicked = 99; }
        }
        else chest.Set(i, sol[i]);
    }
    bool chestOpen = await WaitFor(() => chest.IsOpen, 12f); await Pause(3.5f);
    log.Add($"coffre : vue={inLock}, cases au clic={clicked}, ouvert={chestOpen}");
    var altar = Object.FindAnyObjectByType<FinalAltarPuzzle>();
    var expected = altar.Expected;
    for (int k = 0; k < 4; k++)
    {
        var orb = chest.Orb(expected[k]); var op = orb.transform.position;
        await Use(new Vector3(op.x, 4.3f, op.z - 1.3f), op);
        bool held = await WaitFor(() => orb.IsCarried, 2f);
        var cup = altar.Cups[k]; var cp = cup.Seat; var outDir = (cp - new Vector3(0, cp.y, 6f)); outDir.y = 0; outDir.Normalize();
        await Use(cp + outDir * 0.9f, cp);
        bool placed = await WaitFor(() => cup.Orb == orb, 2f);
        if (!held || !placed) log.Add($"  ✗ orbe {expected[k]} : prise={held}, posée={placed}");
    }
    await WaitFor(() => altar.IsSolved && !altar.Busy, 10f); await Pause(1f);
    log.Add($"fontaine : code {string.Join("-", expected)}, posé {string.Join("-", altar.Placed)} → résolu={altar.IsSolved}");
    // Clochette
    var bell = Object.FindAnyObjectByType<SuzuBell>().transform.position;
    var pb = await AimAt(new Vector3(bell.x, bell.y, bell.z - 0.9f), bell);
    await Key1(Key.E);
    log.Add($"clochette : invite « {pb} »");
    await WaitFor(() => events.Contains("barque"), 30f);
    await Pause(0.5f);
    log.Add($"événements : {string.Join(" → ", events)}");

    // Monter à bord depuis le bout de la passerelle
    var boat = GameObject.Find("Gameplay/BoatSystem/Boat").transform.position;
    var arrival = GameObject.Find("Markers/Boat_Arrival").transform;
    var tip = arrival.position - arrival.forward * 2.8f;
    var pr2 = await AimAt(new Vector3(tip.x, 1f, tip.z), boat + Vector3.up * 0.3f);
    await Key1(Key.E);
    log.Add($"barque : invite « {pr2} »");
    float t0 = Time.realtimeSinceStartup;
    var fw = Object.FindAnyObjectByType<KiriNoShima.World.RuneFireworks>();
    var cin = Object.FindAnyObjectByType<EndingCinematic>();
    var sailT = cin != null ? cin.Sail : null; float sail0 = sailT != null ? sailT.localScale.x : 0f;
    await WaitFor(() => Time.realtimeSinceStartup - t0 > 5f, 8f);
    ScreenCapture.CaptureScreenshot("Screenshots/ending_wake.png");
    await WaitFor(() => Time.realtimeSinceStartup - t0 > 7.5f, 10f);
    int bursts = fw != null ? fw.Bursts : -1;
    var sail = GameObject.Find("Gameplay/BoatSystem/Boat/Sailboat");
    log.Add($"voilier : {(sail != null ? "oui" : "NON")} ; adieux des runes : {bursts} explosion(s) de lumière en 7,5 s (attendu ≥ 3)");
    var wake = cin != null ? cin.Wake : null;
    var foam = GameObject.Find("Gameplay/BoatSystem/Boat/BowFoam")?.GetComponent<ParticleSystem>();
    log.Add($"sillage : {(wake != null ? wake.positionCount + " points, émission=" + wake.emitting : "ABSENT")} ; écume de proue : {(foam != null ? foam.particleCount + " taches" : "ABSENTE")} ; " +
            $"voile : ×{(sailT != null && sail0 > 0f ? sailT.localScale.x / sail0 : 0f):F2} (attendu > 1,5) ; pétales lumineux : {(fw != null ? fw.PetalCount : -1)}");
    ScreenCapture.CaptureScreenshot("Screenshots/ending_petals.png");
    await WaitFor(() => SceneManager.GetActiveScene().name == "Ending", 45f);
    log.Add($"scène active après la cinématique : {SceneManager.GetActiveScene().name} ({Time.realtimeSinceStartup - t0:F0} s), temps de jeu enregistré {GameResult.FormatTime(GameResult.PlayTime)}");
}
finally
{
    EventBus.Unsubscribe(a1); EventBus.Unsubscribe(a2); EventBus.Unsubscribe(a3); EventBus.Unsubscribe(a4);
    InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
    st.editorInputBehaviorInPlayMode = oldB;
}
return string.Join("\n", log);
