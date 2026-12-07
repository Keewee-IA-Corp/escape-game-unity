// Sonde Play mode (phase 6) : chaque énigme est jouée comme un joueur (visée + touche E) :
// une erreur volontaire, puis la solution avec les codes en vigueur.
// Lancer en Play mode : unity command script eval --file AgentScripts/TestPuzzles.cs -- --timeout 240
using System.Collections.Generic;
using System.Linq;
using KiriNoShima.Core;
using KiriNoShima.Interaction;
using KiriNoShima.Player;
using KiriNoShima.Puzzles;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
// Phase 8 : le menu principal s'affiche au lancement ; les sondes le ferment (sans prologue)
KiriNoShima.UI.MainMenu.DismissForTests();

var log = new List<string>();
var st = InputSystem.settings; var oldBehavior = st.editorInputBehaviorInPlayMode;
st.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
var gm = GameManager.Instance;
var codes = gm.Codes;
var fpc = Object.FindAnyObjectByType<FirstPersonController>();
var interactor = Object.FindAnyObjectByType<PlayerInteractor>();
int fails = 0; System.Action<PuzzleFailedEvent> onFail = _ => fails++;
EventBus.Subscribe(onFail);

async System.Threading.Tasks.Task Pause(float s) { float e = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= e); }
async System.Threading.Tasks.Task Key1(Key k) { InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(k)); int f = Time.frameCount + 3; await Wait.Until(() => Time.frameCount >= f); InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()); f = Time.frameCount + 3; await Wait.Until(() => Time.frameCount >= f); }
async System.Threading.Tasks.Task Tap() { InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.E)); int f = Time.frameCount + 3; await Wait.Until(() => Time.frameCount >= f); InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()); f = Time.frameCount + 3; await Wait.Until(() => Time.frameCount >= f); }   // 3 images : un appui de 2 images était parfois perdu
// Place le joueur debout en « stand » et vise « target » ; renvoie l'invite affichée (ou null si rien n'est visé)
async System.Threading.Tasks.Task<string> AimAt(Vector3 stand, Vector3 target)
{
    // Sol cherché juste au-dessus du point (le toit de l'abri du ponton ne doit pas servir de sol)
    Physics.Raycast(stand + Vector3.up * 1.2f, Vector3.down, out var g, 12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    var feet = g.point + Vector3.up * 0.03f;
    var eye = feet + Vector3.up * 1.62f;
    var d = target - eye;
    float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
    float pitch = Mathf.Atan2(-d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
    fpc.Teleport(feet, yaw, pitch);
    int f = Time.frameCount + 3; await Wait.Until(() => Time.frameCount >= f);
    return interactor.PromptText;
}
async System.Threading.Tasks.Task<bool> Use(Vector3 stand, Vector3 target, string label)
{
    var p = await AimAt(stand, target);
    if (p == null) { log.Add($"  ✗ {label} : rien de visé depuis {stand}"); return false; }
    await Tap();
    return true;
}

try
{
    await Pause(1f);
    log.Add($"Codes : feu={string.Join(",", codes.fireOrder)} vent={string.Join(",", codes.windMelody)} sudoku={codes.sudoku.Count(v => v != 0)} chiffres de départ chiffres={string.Join(",", codes.digits)}");

    // ---------------- EAU ----------------
    var water = Object.FindAnyObjectByType<WaterPuzzle>();
    var bs = water.Basins.OrderBy(b => b.Index).ToArray();
    Vector3 BT(int i) => bs[i].transform.position + Vector3.up * 0.3f;
    Vector3 BS(int i) => new Vector3(bs[i].transform.position.x, 0.7f, -0.85f);
    async System.Threading.Tasks.Task PourW(int a, int b) { await Use(BS(a), BT(a), "vasque " + a); await Use(BS(b), BT(b), "vasque " + b); float t0 = Time.realtimeSinceStartup; await Wait.Until(() => !water.Busy || Time.realtimeSinceStartup - t0 > 8f); await Pause(0.2f); }
    // Erreur : un versement, puis le bambou de la source (remise à zéro, comptée comme un échec)
    int f0 = fails;
    await PourW(0, 2);
    var spring = Object.FindAnyObjectByType<WaterSpring>();
    await Use(BS(0) + Vector3.left * 0.85f, spring.transform.position + Vector3.up * 0.5f, "bambou");
    { float t0 = Time.realtimeSinceStartup; await Wait.Until(() => !water.Busy || Time.realtimeSinceStartup - t0 > 8f); }
    await Pause(0.5f);
    log.Add($"Eau — erreur (bambou) : échec signalé={fails > f0}, vasques={string.Join(",", water.Amounts)}");
    var wlog = new List<string>();
    foreach (var (a, b) in new[] { (0, 1), (1, 2), (2, 0), (1, 2), (0, 1), (1, 2), (2, 0) }) { await PourW(a, b); wlog.Add(string.Join(",", water.Amounts)); }
    log.Add("  détail vasques " + string.Join(" ", wlog));
    {
        var dive = KiriNoShima.World.UnderwaterDive.Instance;
        float tDive = Time.realtimeSinceStartup;
        await Wait.Until(() => (KiriNoShima.World.UnderwaterDive.Active && !dive.Busy) || Time.realtimeSinceStartup - tDive > 25f);
        log.Add($"Eau — vasques réussies, plongée sous le ponton={KiriNoShima.World.UnderwaterDive.Active}");
        var coral = Object.FindAnyObjectByType<CoralPuzzle>();
        coral.Enter(); await Pause(1f);
        for (int i = 0; i < coral.Code.Length; i++) if (coral.Code[i] >= 0 && coral.Marks[i] == 0) { coral.Mark(i, coral.Code[i] == 1); await Pause(0.02f); }
        tDive = Time.realtimeSinceStartup;
        await Wait.Until(() => (gm.IsSolved(Element.Water) && !KiriNoShima.World.UnderwaterDive.Active && !dive.Busy) || Time.realtimeSinceStartup - tDive > 25f);
    }
    await Pause(1f);
    log.Add($"Eau — solution : énigme résolue={water.IsSolved}, rune={gm.IsSolved(Element.Water)}");

    // ---------------- FEU ----------------
    var fire = Object.FindAnyObjectByType<FirePuzzle>();
    var lanterns = Object.FindObjectsByType<Lantern>(FindObjectsInactive.Include).OrderBy(l => l.Id).ToArray();
    Vector3 LStand(Lantern l) { var p = l.transform.position; var toC = (-p); toC.y = 0; return p + toC.normalized * 1.6f; }
    Vector3 LTarget(Lantern l) => l.transform.position + l.transform.up * 1.25f;
    f0 = fails;
    int firstWrong = codes.fireOrder[1];
    await Use(LStand(lanterns[codes.fireOrder[0]]), LTarget(lanterns[codes.fireOrder[0]]), "lanterne 1");
    await Use(LStand(lanterns[codes.fireOrder[2]]), LTarget(lanterns[codes.fireOrder[2]]), "lanterne fausse");
    await Pause(1.5f);
    log.Add($"Feu — erreur (2e lanterne fausse) : échec signalé={fails > f0}, lanternes allumées après={lanterns.Count(l => l.IsLit)}");
    foreach (var id in codes.fireOrder) { await Use(LStand(lanterns[id]), LTarget(lanterns[id]), "lanterne " + id); await Pause(0.3f); }
    await Pause(1f);
    log.Add($"Feu — solution : énigme résolue={fire.IsSolved}, rune={gm.IsSolved(Element.Fire)}, lanternes allumées={lanterns.Count(l => l.IsLit)}");

    // ---------------- VENT ----------------
    var wind = Object.FindAnyObjectByType<WindPuzzle>();
    var chimes = Object.FindObjectsByType<WindChime>(FindObjectsInactive.Include).OrderBy(c => c.Index).ToArray();
    var bush = GameObject.Find("Island_Blockout/Trees/Sakura_Bush_East").transform.position;
    Vector3 CStand(WindChime c) { var p = c.transform.position; var away = p - bush; away.y = 0; return p + away.normalized * 2.8f; }   // depuis la berge de l étang
    Vector3 CTarget(WindChime c) => c.transform.position;
    f0 = fails;
    int wrongNote = Enumerable.Range(0, 3).First(n => n != codes.windMelody[0]);
    await Use(CStand(chimes[wrongNote]), CTarget(chimes[wrongNote]), "carillon faux");
    await Pause(0.5f);
    log.Add($"Vent — erreur (note {wrongNote}) : échec signalé={fails > f0}");
    var struck = new List<int>(); System.Action<WindChime, bool> onRang = (c, strong) => { if (strong) struck.Add(c.Index); };
    WindChime.Rang += onRang;
    foreach (var n in codes.windMelody) { await Use(CStand(chimes[n]), CTarget(chimes[n]), "carillon " + n); await Pause(0.4f); }
    WindChime.Rang -= onRang;
    await Pause(1f);
    log.Add($"Vent — solution : frappés={string.Join(",", struck)} ; énigme résolue={wind.IsSolved}, rune={gm.IsSolved(Element.Wind)}");

    // ---------------- TERRE : porte de pierre (4 blocs) ----------------
    var cave = Object.FindAnyObjectByType<CaveDoor>();
    var dstand = cave.transform.position + cave.transform.forward * 2.3f;
    log.Add($"Porte — départ : quarts={string.Join(",", cave.Blocks.Select(b => b.Quarter))} (codes {string.Join(",", codes.earthStart)}), ouverte={cave.IsOpen}");
    float maxShake = 0f;
    foreach (var b in cave.Blocks)
        for (int k = 0; k < 6 && b.Quarter != 0; k++) { await Use(dstand + cave.transform.right * (b.transform.position - cave.transform.position).x * 0.5f, b.transform.position, "bloc " + b.Index); await Pause(0.5f); }
    float tw = Time.realtimeSinceStartup;
    await Wait.Until(() => { maxShake = Mathf.Max(maxShake, fpc.CameraOffset.magnitude); return (cave.IsOpen && !cave.IsMoving) || Time.realtimeSinceStartup - tw > 10f; });
    log.Add($"Porte — blocs alignés : ouverte={cave.IsOpen}, enfoncée={!cave.IsMoving}, tremblement max={maxShake:F3} m, caméra revenue={fpc.CameraOffset.magnitude < 1e-4f}, rune déjà éveillée={gm.IsSolved(Element.Earth)} (attendu False)");

    // ---------------- TERRE : sudoku ----------------
    var earth = Object.FindAnyObjectByType<EarthPuzzle>();
    var messages = new List<string>(); System.Action<ShowMessageEvent> onMsg = m => messages.Add(m.Text);
    EventBus.Subscribe(onMsg);
    try
    {
        var face = earth.transform.position; var outv = earth.transform.forward;
        await AimAt(dstand + cave.transform.forward * 2f, face + Vector3.up * 1.3f);
        await Pause(1.5f);
        ScreenCapture.CaptureScreenshot("Screenshots/door_open.png");
        await Pause(0.3f);
        await AimAt(face + outv * 3.6f, face + Vector3.up * 1.3f);
        await Pause(1.5f);
        ScreenCapture.CaptureScreenshot("Screenshots/sudoku_wall.png");
        await Pause(0.3f);
        var pr = await AimAt(face + outv * 1.9f, face + Vector3.up * 1.5f);
        await Tap();
        await Pause(1.2f);
        log.Add($"Terre — invite « {pr} », vue rapprochée={earth.IsFocused}, souris libre={Cursor.lockState != CursorLockMode.Locked}, modal={UIState.ModalOpen}");
        var empties = Enumerable.Range(0, 81).Where(i => earth.Givens[i] == 0).ToList();
        // Clic souris sur une case vide
        int target = empties[empties.Count / 2];
        var sp = earth.CellScreen(target);
        // Piège : si la vraie souris bouge pendant la sonde, sa position écrase la position simulée (clic ailleurs) ;
        // la vue est aussi pilotée par la souris capturée → visées manquées. Ne pas toucher la souris pendant les sondes.
        InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = sp, buttons = 0 });
        await Pause(0.15f);
        InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = sp, buttons = 1 });
        await Pause(0.1f);
        InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = sp, buttons = 0 });
        await Pause(0.1f);
        log.Add($"Terre — clic sur la case {target} : sélection={earth.Selected} (case calculée sous le pointeur {earth.CellAt(sp)})");
        // Flèche droite
        int before = earth.Selected;
        await Key1(Key.RightArrow);
        log.Add($"Terre — flèche droite : {before} → {earth.Selected} (attendu {before / 9 * 9 + (before % 9 + 1) % 9})");
        // Remplir toutes les cases sauf la dernière avec la solution (sélection directe + touche chiffre)
        foreach (var i in empties.Take(empties.Count - 1))
        {
            earth.Select(i);
            for (int k = 0; k < 3 && earth.ValueAt(i) != earth.Solution[i]; k++) await Key1(Key.Digit1 + earth.Solution[i] - 1);
        }
        int last = empties[empties.Count - 1];
        int wrong = earth.Solution[last] % 9 + 1;
        earth.Select(last);
        for (int k = 0; k < 3 && earth.ValueAt(last) != wrong; k++) await Key1(Key.Numpad1 + wrong - 1);
        await Pause(0.3f);
        log.Add($"Terre — grille pleine avec une erreur : message={messages.Contains("msg.earth.wrong")}, résolue={earth.IsSolved}");
        ScreenCapture.CaptureScreenshot("Screenshots/sudoku_focus.png");
        await Pause(0.5f);
        await Key1(Key.Backspace);
        log.Add($"Terre — effacée : case {last} = {earth.ValueAt(last)}");
        for (int k = 0; k < 3 && earth.ValueAt(last) != earth.Solution[last]; k++) await Key1(Key.Digit1 + earth.Solution[last] - 1);
        float t0 = Time.realtimeSinceStartup;
        await Wait.Until(() => (earth.IsSolved && !UIState.ModalOpen) || Time.realtimeSinceStartup - t0 > 8f);
        await Pause(0.5f);
        log.Add($"Terre — solution : énigme résolue={earth.IsSolved}, rune={gm.IsSolved(Element.Earth)}, vue rendue={!earth.IsFocused && !UIState.ModalOpen && !fpc.IsBlocked}");
    }
    finally { EventBus.Unsubscribe(onMsg); }

    await Pause(8f);
    var door = Object.FindAnyObjectByType<KiriNoShima.World.MainDoor>();
    log.Add($"Fin : runes={gm.State.SolvedCount}/4, porte descellée={door.IsUnsealed}, échecs comptés={fails}");
}
finally
{
    EventBus.Unsubscribe(onFail);
    InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
    st.editorInputBehaviorInPlayMode = oldBehavior;
}
return string.Join("\n", log);
