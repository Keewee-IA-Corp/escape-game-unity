// Sonde Play mode : Kuma, l'ours devant la maison.
// Réveil naturel → avertissement ; extinction de la DERNIÈRE rune (code gardé, énigme résolue, brouillard qui avance) ;
// rallumage à la pierre avec E ; délai de grâce ; petit tour sans rune et retour au repos ; sauvegarde ; sommeil définitif.
// Lancer en Play mode : unity command script eval --file AgentScripts/TestBear.cs -- --timeout 300
using System.Collections.Generic;
using System.Linq;
using KiriNoShima.Core;
using KiriNoShima.Player;
using KiriNoShima.Puzzles;
using KiriNoShima.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
KiriNoShima.UI.MainMenu.DismissForTests();
BearController.FrozenForTests = false;

var log = new List<string>();
var ist = InputSystem.settings; var oldB = ist.editorInputBehaviorInPlayMode;
ist.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
var gm = GameManager.Instance; var st = gm.State;
var fpc = Object.FindAnyObjectByType<FirstPersonController>();
var interactor = Object.FindAnyObjectByType<PlayerInteractor>();
var bear = Object.FindAnyObjectByType<BearController>();
var fog = Object.FindAnyObjectByType<FogController>();
var door = Object.FindAnyObjectByType<MainDoor>();
var states = new List<string>();
System.Action<BearStateChangedEvent> onBear = e => states.Add(e.State);
EventBus.Subscribe(onBear);
int fails = 0;
void Check(bool ok, string what) { log.Add((ok ? "  OK  " : "ÉCHEC ") + what); if (!ok) fails++; }

async System.Threading.Tasks.Task Pause(float s) { float e = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= e); }
async System.Threading.Tasks.Task<bool> WaitFor(System.Func<bool> cond, float seconds) { float end = Time.realtimeSinceStartup + seconds; while (!cond() && Time.realtimeSinceStartup < end) await Pause(0.25f); return cond(); }
async System.Threading.Tasks.Task Key1(Key k) { InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(k)); int f = Time.frameCount + 3; await Wait.Until(() => Time.frameCount >= f); InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()); f = Time.frameCount + 3; await Wait.Until(() => Time.frameCount >= f); }
async System.Threading.Tasks.Task<string> AimAt(Vector3 stand, Vector3 target)
{
    Physics.Raycast(stand + Vector3.up * 3f, Vector3.down, out var g, 12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    var feet = g.point + Vector3.up * 0.03f; var d = target - (feet + Vector3.up * 1.62f);
    fpc.Teleport(feet, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, Mathf.Atan2(-d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
    int f = Time.frameCount + 4; await Wait.Until(() => Time.frameCount >= f);
    return interactor.PromptText;
}
// Joueur loin de l'ours (il ne lui barre pas la route) : sur le chemin, au sud
async System.Threading.Tasks.Task Away() => await AimAt(new Vector3(7.8f, 0, -12f), new Vector3(7.8f, 3f, -20f));
async System.Threading.Tasks.Task<bool> Cycle(float max) { await WaitFor(() => bear.Current != BearController.Mode.Asleep, 6f); return await WaitFor(() => bear.Current == BearController.Mode.Asleep, max); }

try
{
    await Pause(1f);
    await Away();
    var home = bear.HomePosition;
    Check(bear.Current == BearController.Mode.Asleep && !st.bearWarned, $"au départ l'ours dort ({bear.Current}), pas encore averti");

    // 1) Réveil naturel par le temps de jeu : l'avertissement
    st.bearTimer = bear.Interval - 2f;
    bool woke = await WaitFor(() => bear.Current != BearController.Mode.Asleep, 6f);
    Check(woke, $"réveil naturel après {bear.Interval:F0} s de jeu");
    bool back = await WaitFor(() => bear.Current == BearController.Mode.Asleep, 40f);
    Check(back && st.bearWarned && st.SolvedCount == 0, $"avertissement donné puis rendormi (averti={st.bearWarned}), aucune rune éteinte");

    // 2) Extinction de la dernière rune activée
    gm.SolveRune(Element.Water); await Pause(0.5f);
    gm.SolveRune(Element.Fire); await Pause(6f);
    float m0 = fog.Margin;
    bear.DebugSetGrace(0f); bear.DebugWakeNow();
    await Cycle(30f);
    var firePuzzle = Object.FindObjectsByType<PuzzleBase>(FindObjectsInactive.Include).FirstOrDefault(p => p.Element == Element.Fire);
    Check(!gm.IsSolved(Element.Fire) && gm.IsSolved(Element.Water), $"la dernière rune (Feu) est éteinte, l'Eau reste active ({string.Join(",", ElementInfo.All.Where(gm.IsSolved))})");
    Check(gm.HasCode(Element.Fire) && (firePuzzle == null || firePuzzle.IsSolved), $"code du Feu gardé, énigme toujours résolue ({firePuzzle?.name})");
    Check(states.Contains("Extinguishing"), "l'ours a grogné (Buff) pour éteindre");
    await Pause(5.5f);
    Check(fog.Margin < m0 && fog.VisualMargin < m0 + 0.01f, $"le brouillard avance : marge {m0:F1} → {fog.Margin:F1} m (visuelle {fog.VisualMargin:F1})");

    // 3) Rallumage à la pierre avec E
    var stone = Object.FindObjectsByType<RuneStone>(FindObjectsInactive.Include).First(r => r.Element == Element.Fire).transform.position;
    var prompt = await AimAt(stone + new Vector3(0, 0, -1.8f), stone + Vector3.up * 0.9f);
    int presses = 0;
    for (; presses < 4 && !gm.IsSolved(Element.Fire); presses++) { await Key1(Key.E); await Pause(0.6f); }
    log.Add($"      ({presses} appui(s) sur E)");
    Check(prompt != null && prompt.Contains(Loc.T("prompt.rekindle")) && gm.IsSolved(Element.Fire), $"invite « {prompt} », E rallume la rune du Feu (active={gm.IsSolved(Element.Fire)})");
    Check(gm.LastAwake == Element.Fire, $"le Feu redevient la dernière rune activée ({gm.LastAwake})");
    await Away();

    // 4) Délai de grâce : une rune trop récente n'est pas éteinte, l'ours attend
    bear.DebugSetGrace(60f); bear.DebugWakeNow();
    await Pause(3f);
    Check(bear.Current == BearController.Mode.Asleep && gm.IsSolved(Element.Fire), $"rune rallumée il y a moins de 60 s : l'ours patiente ({bear.Current})");
    bear.DebugSetGrace(0f);
    await Cycle(30f);
    Check(!gm.IsSolved(Element.Fire), "grâce écoulée : il éteint de nouveau le Feu");
    bear.DebugWakeNow(); await Cycle(30f);
    Check(st.SolvedCount == 0 && gm.HasCode(Element.Water), "puis l'Eau : plus aucune rune active, codes gardés");

    // 5) Sans rune active : petit tour puis retour au repos
    states.Clear();
    bear.DebugWakeNow();
    bool done = await Cycle(90f);
    float dist = Vector3.Distance(bear.transform.position, home);
    Check(done && states.Contains("Patrolling") && states.Contains("Returning") && dist < 0.3f, $"petit tour ({string.Join(" → ", states)}), revenu à {dist:F2} m de sa place");

    // 6) Sauvegarde : codes, ordre et ours conservés
    gm.RekindleRune(Element.Water); await Pause(0.5f);
    SaveSystem.Save(st);
    var loaded = SaveSystem.Load();
    Check(loaded != null && loaded.codeFound[(int)Element.Fire] && !loaded.solved[(int)Element.Fire] && loaded.awakeOrder.SequenceEqual(new[] { (int)Element.Water }) && loaded.bearWarned,
        $"sauvegarde relue : codes={string.Join("", loaded.codeFound.Select(b => b ? 1 : 0))}, actives={string.Join("", loaded.solved.Select(b => b ? 1 : 0))}, ordre=[{string.Join(",", loaded.awakeOrder)}], averti={loaded.bearWarned}");

    // 7) Porte ouverte : l'ours dort pour de bon
    foreach (var e in ElementInfo.All) if (!gm.IsSolved(e)) { if (gm.HasCode(e)) gm.RekindleRune(e); else gm.SolveRune(e); }
    await Pause(8f);
    door.SetOpen(true, instant: true); st.doorOpened = true;
    await Pause(0.5f);
    bear.DebugWakeNow(); await Pause(3f);
    Check(bear.Current == BearController.Mode.Done && st.SolvedCount == 4, $"porte ouverte : l'ours ne se réveille plus ({bear.Current}), {st.SolvedCount} runes actives");
}
finally
{
    EventBus.Unsubscribe(onBear);
    InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
    ist.editorInputBehaviorInPlayMode = oldB;
    SaveSystem.Delete();
}
log.Insert(0, fails == 0 ? "→ ours OK" : $"→ {fails} ÉCHEC(S)");
return string.Join("\n", log);
