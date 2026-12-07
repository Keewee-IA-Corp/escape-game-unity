// Sonde Play mode : épreuve de l'Eau (trois vasques 8, 5, 3 → 4 et 4), jouée comme un joueur (visée + touche E).
// Contrôles : invites, vasque vide, vasque pleine, annulation, bambou de la source (remise à zéro + échec compté),
// solution en 7 versements, tornade, plongée sous le ponton, corail aux perles (erreur puis solution),
// retour sur le ponton face à la lanterne, rune éveillée, jeu qui tourne (images qui avancent).
// Lancer : bash AgentScripts/RunSome.sh TestWater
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

var log = new List<string>();
bool allOk = true;
void Check(string what, bool ok) { allOk &= ok; log.Add($"{(ok ? "OK " : "ÉCHEC ")} {what}"); }
var st = InputSystem.settings; var oldBehavior = st.editorInputBehaviorInPlayMode;
st.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
foreach (var d in InputSystem.devices) if (d is Touchscreen) { InputSystem.RemoveDevice(d); break; }
var gm = GameManager.Instance;
var fpc = Object.FindAnyObjectByType<FirstPersonController>();
var interactor = Object.FindAnyObjectByType<PlayerInteractor>();
var water = Object.FindAnyObjectByType<WaterPuzzle>();
var basins = water.Basins.OrderBy(b => b.Index).ToArray();
var spring = Object.FindAnyObjectByType<WaterSpring>();
int fails = 0; System.Action<PuzzleFailedEvent> onFail = e => { if (e.Element == Element.Water) fails++; };
EventBus.Subscribe(onFail);
var messages = new List<string>(); System.Action<ShowMessageEvent> onMsg = e => messages.Add(e.Text);
EventBus.Subscribe(onMsg);

async System.Threading.Tasks.Task Pause(float s) { float e = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= e); }
async System.Threading.Tasks.Task Tap() { InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.E)); int f = Time.frameCount + 3; await Wait.Until(() => Time.frameCount >= f); InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()); f = Time.frameCount + 3; await Wait.Until(() => Time.frameCount >= f); }
// Debout sur le ponton, en face de la cible, et visée
async System.Threading.Tasks.Task<string> AimAt(Vector3 target)
{
    var stand = new Vector3(target.x, 0.7f, -0.85f);
    Physics.Raycast(stand + Vector3.up * 1.2f, Vector3.down, out var g, 12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    var feet = g.point + Vector3.up * 0.03f;
    var eye = feet + Vector3.up * 1.62f;
    var d = target - eye;
    fpc.Teleport(feet, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, Mathf.Atan2(-d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
    int f = Time.frameCount + 3; await Wait.Until(() => Time.frameCount >= f);
    return interactor.PromptText;
}
Vector3 Top(WaterBasin b) => b.transform.position + Vector3.up * 0.3f;
async System.Threading.Tasks.Task<string> UseBasin(int i) { var p = await AimAt(Top(basins[i])); await Tap(); return p; }
async System.Threading.Tasks.Task WaitIdle() { float t0 = Time.realtimeSinceStartup; await Wait.Until(() => !water.Busy || Time.realtimeSinceStartup - t0 > 8f); await Pause(0.2f); }
async System.Threading.Tasks.Task<bool> PourTo(int a, int b)
{
    var pa = await UseBasin(a); bool sel = water.Selected == basins[a];
    var pb = await UseBasin(b);
    await WaitIdle();
    return sel && pa != null && pb != null;
}
string Am() => string.Join(",", water.Amounts);

try
{
    await Pause(1f);
    int frame0 = Time.frameCount;
    Check($"départ : 8,0,0 (vasques {Am()})", Am() == "8,0,0");
    var pr = await AimAt(Top(basins[0]));
    Check($"invite sur la grande vasque : « {pr} »", pr != null && pr.Contains("8/8"));
    pr = await AimAt(Top(basins[2]));
    Check($"invite sur la petite vasque : « {pr} »", pr != null && pr.Contains("0/3"));

    // Vasque vide : rien n'est choisi
    messages.Clear(); await UseBasin(2);
    Check($"vasque vide : non choisie, message « {messages.LastOrDefault()} »", water.Selected == null && messages.Contains("msg.water.empty"));
    // Choisir puis reposer
    await UseBasin(0);
    bool sel0 = water.Selected == basins[0];
    var bubbles = basins[0].GetComponentInChildren<ParticleSystem>();
    await Pause(0.4f);
    bool bub = bubbles != null && bubbles.isPlaying && bubbles.particleCount > 0;
    await UseBasin(0);
    Check($"choisir puis reposer la grande vasque (bulles pendant le choix : {bub})", sel0 && bub && water.Selected == null);

    // Premier versement 8 → 5, avec le jet visible
    await UseBasin(0); await UseBasin(1);
    await Pause(0.15f);
    var stream = water.transform.Find("Stream").GetComponent<MeshRenderer>();
    bool streamOn = stream.enabled && stream.GetComponent<MeshFilter>().sharedMesh.vertexCount > 0;
    await Pause(0.4f);
    int splashes = Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Count(p => p.transform.parent == null && p.name.StartsWith("Water_Splash"));
    await WaitIdle();
    Check($"8→5 : {Am()} (jet affiché={streamOn}, éclaboussures={splashes})", Am() == "3,5,0" && streamOn && splashes > 0);
    // Verser dans une vasque pleine : refusé, la source reste choisie
    messages.Clear(); await UseBasin(0); await UseBasin(1);
    Check($"vasque pleine refusée : {Am()}, message « {messages.LastOrDefault()} »", Am() == "3,5,0" && messages.Contains("msg.water.full") && water.Selected == basins[0]);
    await UseBasin(0);
    // Bambou de la source : remise à zéro, compté comme un échec
    int f0 = fails;
    var ps = await AimAt(spring.transform.position + Vector3.up * 0.5f);
    await Tap(); await WaitIdle(); await Pause(0.5f);
    Check($"bambou « {ps} » : remise à zéro {Am()}, échec compté={fails > f0}", Am() == "8,0,0" && fails > f0);

    // Solution
    var steps = new[] { (0, 1), (1, 2), (2, 0), (1, 2), (0, 1), (1, 2), (2, 0) };
    var trace = new List<string>();
    foreach (var (a, b) in steps)
    {
        if (water.IsSolved) break;
        bool ok = await PourTo(a, b);
        trace.Add($"{a}→{b}:{Am()}{(ok ? "" : "!")}");
    }
    log.Add("  versements " + string.Join(" ", trace));
    // Vasques réussies : la rune n'est pas encore éveillée, la tornade emporte le joueur sous l'eau
    Check($"vasques à 4 et 4 : {Am()}, vasques réussies={water.BasinsDone}, rune pas encore éveillée={!gm.IsSolved(Element.Water)}",
          Am() == "4,4,0" && water.BasinsDone && !gm.IsSolved(Element.Water) && gm.State.waterBasinsDone);
    var dive = KiriNoShima.World.UnderwaterDive.Instance;
    float t0 = Time.realtimeSinceStartup;
    await Wait.Until(() => (dive.Busy && fpc.IsBlocked) || Time.realtimeSinceStartup - t0 > 6f);
    await Pause(1.2f);
    var tornado = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).FirstOrDefault(t => t.name == "WaterTornado");
    Check($"tornade d'eau ({(tornado ? tornado.position.ToString() : "absente")}), joueur bloqué={fpc.IsBlocked}", tornado != null && fpc.IsBlocked);
    await Wait.Until(() => (KiriNoShima.World.UnderwaterDive.Active && !dive.Busy) || Time.realtimeSinceStartup - t0 > 25f);
    var cam = Camera.main;
    Check($"sous l'eau : {fpc.transform.position}, flotte={fpc.Floating}, brouillard {RenderSettings.fogColor}, durée {Time.realtimeSinceStartup - t0:F1} s",
          KiriNoShima.World.UnderwaterDive.Active && fpc.Floating && fpc.transform.position.y < -1.5f && messages.Contains("msg.water.under"));
    Check($"vasques sans invite pendant la plongée", water.Basins.All(b => !b.CanInteract));

    // Plaque de corail : visée + E
    var coral = Object.FindAnyObjectByType<CoralPuzzle>();
    var plate = Object.FindAnyObjectByType<CoralPlate>();
    var pc = plate.GetComponent<Collider>().bounds.center;
    var dl = pc - cam.transform.position;
    fpc.SetView(Mathf.Atan2(dl.x, dl.z) * Mathf.Rad2Deg, Mathf.Atan2(-dl.y, new Vector2(dl.x, dl.z).magnitude) * Mathf.Rad2Deg);
    await Pause(0.2f);
    pr = interactor.PromptText;
    await Tap(); await Pause(1.2f);
    Check($"plaque de corail « {pr} » → vue rapprochée={coral.IsFocused}", pr != null && coral.IsFocused);
    var code = coral.Code;
    int cells = code.Count(c => c >= 0), pearls = code.Count(c => c == 1), shown = coral.Marks.Count(m => m == 2);
    Check($"grille : {cells} alvéoles, {pearls} perles, {shown} dévoilées au départ", cells >= 30 && pearls >= 6 && shown >= 1 && shown < cells - pearls);
    // Clic droit réel sur une alvéole vide cachée : doit la marquer « vide » sans quitter la vue
    int emptyCell = Enumerable.Range(0, code.Length).First(i => code[i] == 0 && coral.Marks[i] == 0);
    var spc = coral.CellScreen(emptyCell);
    InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = spc, buttons = 0 });
    await Pause(0.15f);
    InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = spc, buttons = 2 });
    await Pause(0.1f);
    InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = spc, buttons = 0 });
    await Pause(0.3f);
    Check($"clic droit sur l'alvéole {emptyCell} (sous le pointeur {coral.CellAt(spc)}) : toujours dans la vue={coral.IsFocused}, alvéole dévoilée={coral.Marks[emptyCell] == 2}",
          coral.IsFocused && coral.Marks[emptyCell] == 2);
    // Une erreur volontaire : une perle marquée vide
    int wrong = System.Array.FindIndex(code, c => c == 1);
    int m0 = coral.Mistakes; messages.Clear();
    coral.Mark(wrong, false); await Pause(0.5f);
    Check($"erreur comptée ({m0}→{coral.Mistakes}), message « {messages.LastOrDefault()} », alvéole toujours cachée={coral.Marks[wrong] == 0}",
          coral.Mistakes == m0 + 1 && coral.Marks[wrong] == 0 && messages.Contains("msg.water.coral.pearl"));
    // Solution : chaque alvéole cachée selon la grille
    for (int i = 0; i < code.Length; i++)
        if (code[i] >= 0 && coral.Marks[i] == 0) { coral.Mark(i, code[i] == 1); await Pause(0.03f); }
    Check($"corail résolu : perles restantes {coral.PearlsLeft}", coral.PearlsLeft == 0);

    // Retour : remontée au ponton, debout face à la lanterne, puis la rune s'éveille
    t0 = Time.realtimeSinceStartup;
    await Wait.Until(() => (!KiriNoShima.World.UnderwaterDive.Active && !dive.Busy && gm.IsSolved(Element.Water)) || Time.realtimeSinceStartup - t0 > 25f);
    var spawn = GameObject.Find("PlayerSpawn").transform.position;
    var rune = Object.FindObjectsByType<RuneStone>(FindObjectsInactive.Include).First(r => r.Element == Element.Water).transform.position;
    var toRune = rune - fpc.transform.position; toRune.y = 0f;
    float yawErr = Mathf.Abs(Mathf.DeltaAngle(fpc.Yaw, Mathf.Atan2(toRune.x, toRune.z) * Mathf.Rad2Deg));
    float dSpawn = Vector2.Distance(new Vector2(fpc.transform.position.x, fpc.transform.position.z), new Vector2(spawn.x, spawn.z));
    Check($"remonté sur le ponton à {dSpawn:F2} m du départ, écart de regard vers la lanterne {yawErr:F0}°, flotte={fpc.Floating}, bloqué={fpc.IsBlocked}",
          dSpawn < 0.6f && yawErr < 12f && !fpc.Floating && fpc.transform.position.y > 0f);
    Check($"rune de l'Eau éveillée={gm.IsSolved(Element.Water)}, énigme résolue={water.IsSolved}, brouillard rétabli {RenderSettings.fogColor}",
          gm.IsSolved(Element.Water) && water.IsSolved && !KiriNoShima.World.UnderwaterDive.Active);
    await Pause(1.5f);
    Check($"le joueur peut se déplacer à nouveau (bloqué={fpc.IsBlocked})", !fpc.IsBlocked);
    pr = await AimAt(Top(basins[0]));
    Check($"plus d'invite sur les vasques après la résolution (« {pr} »)", pr == null);
    Check($"indices notés dans le carnet (clue.basins, clue.coral)", gm.State.clues.Contains("clue.basins") && gm.State.clues.Contains("clue.coral"));
    Check($"le jeu tourne : {Time.frameCount - frame0} images", Time.frameCount - frame0 > 100);
}
finally
{
    EventBus.Unsubscribe(onFail); EventBus.Unsubscribe(onMsg);
    InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
    st.editorInputBehaviorInPlayMode = oldBehavior;
}
return string.Join("\n", log) + "\n" + (allOk ? "EAU : tout est bon" : "EAU : ÉCHEC");
