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
    log.Add($"Codes : lotus={string.Join("", codes.waterLotus.Select(b => b ? "1" : "0"))} feu={string.Join(",", codes.fireOrder)} vent={string.Join(",", codes.windMelody)} terre={string.Join(",", codes.earthStart)} chiffres={string.Join(",", codes.digits)}");

    // ---------------- EAU ----------------
    var water = Object.FindAnyObjectByType<WaterPuzzle>();
    var lotuses = Object.FindObjectsByType<Lotus>(FindObjectsInactive.Include).OrderBy(l => l.Index).ToArray();
    var dock = GameObject.Find("Island_Blockout/Docks/Dock_West").transform.position;
    // Sur les planches, un peu décalé vers le centre du ponton (les poteaux de l'abri masquent le lotus le plus à l'ouest)
    Vector3 DockStand(Lotus l) { float x = l.transform.position.x; x += x < dock.x ? 0.8f : -0.8f; return new Vector3(x, 0.7f, -0.9f); }
    int wrong = System.Array.FindIndex(codes.waterLotus, b => !b);
    int f0 = fails;
    await Use(DockStand(lotuses[wrong]), lotuses[wrong].transform.position, "lotus faux");
    await Pause(2f);
    log.Add($"Eau — erreur (lotus {wrong}) : échec signalé={fails > f0}, lotus ouverts après={lotuses.Count(l => l.IsOpen)}");
    var wlog = new List<string>();
    for (int i = 0; i < 7; i++) if (codes.waterLotus[i])
    {
        var pr = await AimAt(DockStand(lotuses[i]), lotuses[i].transform.position);
        var cur = interactor.Current as Lotus;
        await Tap(); await Pause(0.3f);
        wlog.Add($"{i}:{(pr == null ? "∅" : "ok")}/{(cur != null ? cur.Index.ToString() : "-")}/{(lotuses[i].IsOpen ? "ouvert" : "fermé")}");
    }
    log.Add("  détail lotus (indice:invite/visé/état) " + string.Join(" ", wlog));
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

    // ---------------- TERRE ----------------
    var earth = Object.FindAnyObjectByType<EarthPuzzle>();
    var blocks = Object.FindObjectsByType<EarthBlock>(FindObjectsInactive.Include).OrderBy(b => b.Index).ToArray();
    var vp = GameObject.Find("Markers/Torii_ViewPoint").transform.position;
    log.Add($"Terre — départ : quarts={string.Join(",", blocks.Select(b => b.Quarter))}");
    foreach (var b in blocks)
    {
        // Tant que le bloc n'est pas droit (un appui simulé peut se perdre : on vérifie l'état, pas le nombre d'appuis)
        for (int k = 0; k < 6 && b.Quarter != 0; k++) { await Use(vp, b.transform.position + Vector3.up * 0.1f, "bloc " + b.Index); await Pause(0.5f); }
    }
    await Pause(1f);
    log.Add($"Terre — solution : quarts={string.Join(",", blocks.Select(b => b.Quarter))}, énigme résolue={earth.IsSolved}, rune={gm.IsSolved(Element.Earth)}");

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
