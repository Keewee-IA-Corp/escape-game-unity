// Sonde Play mode (phase 10) : partie complète jouée comme un joueur, du menu principal à l'écran de fin.
// Ordre des runes et codes aléatoires lus dans AgentScripts/fullrun.order (ex. « Earth,Wind,Water,Fire;random »).
// Au milieu : retour au menu et « Continuer » (vérifie la sauvegarde). Lancer en Play mode, juste après editor.playmode start :
//   unity command script eval --file AgentScripts/TestFullRun.cs -- --timeout 600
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

// ---------------- résolution de chaque énigme (solution seule) ----------------
async System.Threading.Tasks.Task Solve(Element e)
{
    var codes = GameManager.Instance.Codes;
    switch (e)
    {
        case Element.Water:
        {
            // Trois vasques : 7 versements (8,5,3 → 4,4,0), visée + E sur la source puis sur la cible
            var wp = Object.FindAnyObjectByType<WaterPuzzle>();
            var bs = wp.Basins.OrderBy(b => b.Index).ToArray();
            Vector3 T(int i) => bs[i].transform.position + Vector3.up * 0.3f;
            Vector3 S(int i) => new Vector3(bs[i].transform.position.x, 0.7f, -0.85f);
            foreach (var (a, b) in new[] { (0, 1), (1, 2), (2, 0), (1, 2), (0, 1), (1, 2), (2, 0) })
            {
                if (wp.BasinsDone) break;
                await Use(S(a), T(a)); await Use(S(b), T(b));
                await WaitFor(() => !wp.Busy, 8f); await Pause(0.2f);
            }
            // Tornade → sous le ponton → corail aux perles (solution par l'API) → retour sur le ponton
            var dive = KiriNoShima.World.UnderwaterDive.Instance;
            await WaitFor(() => KiriNoShima.World.UnderwaterDive.Active && !dive.Busy, 25f);
            var coral = Object.FindAnyObjectByType<CoralPuzzle>();
            coral.Enter(); await Pause(1f);
            for (int i = 0; i < coral.Code.Length; i++) if (coral.Code[i] >= 0 && coral.Marks[i] == 0) { coral.Mark(i, coral.Code[i] == 1); await Pause(0.02f); }
            await WaitFor(() => GameManager.Instance.IsSolved(e) && !KiriNoShima.World.UnderwaterDive.Active && !dive.Busy, 25f);
            break;
        }
        case Element.Fire:
        {
            var lanterns = Object.FindObjectsByType<Lantern>(FindObjectsInactive.Include).OrderBy(l => l.Id).ToArray();
            Vector3 S(Lantern l) { var p = l.transform.position; var c = -p; c.y = 0; return p + c.normalized * 1.6f; }
            for (int pass = 0; pass < 3 && !GameManager.Instance.IsSolved(e); pass++)
                foreach (var id in codes.fireOrder) { await Use(S(lanterns[id]), lanterns[id].transform.position + lanterns[id].transform.up * 1.25f); await Pause(0.3f); }
            break;
        }
        case Element.Wind:
        {
            var chimes = Object.FindObjectsByType<WindChime>(FindObjectsInactive.Include).OrderBy(c => c.Index).ToArray();
            var bush = GameObject.Find("Island_Blockout/Trees/Sakura_Bush_East").transform.position;
            Vector3 S(WindChime c) { var p = c.transform.position; var a = p - bush; a.y = 0; return p + a.normalized * 2.8f; }   // depuis la berge de l étang
            for (int pass = 0; pass < 3 && !GameManager.Instance.IsSolved(e); pass++)
                foreach (var n in codes.windMelody) { await Use(S(chimes[n]), chimes[n].transform.position); await Pause(0.4f); }
            break;
        }
        case Element.Earth:
        {
            // Porte de pierre : tourner les quatre blocs jusqu'à la silhouette, attendre que la porte s'enfonce
            var cave = Object.FindAnyObjectByType<CaveDoor>();
            var dstand = cave.transform.position + cave.transform.forward * 2.3f;
            foreach (var b in cave.Blocks)
                for (int k = 0; k < 6 && b.Quarter != 0; k++) { await Use(dstand, b.transform.position); await Pause(0.5f); }
            await WaitFor(() => cave.IsOpen && !cave.IsMoving, 10f);
            log.Add($"  porte de la grotte ouverte={cave.IsOpen}");
            // Sudoku gravé : viser la stèle, puis graver chaque case vide (flèches pour s'y rendre, chiffres du clavier)
            var earth = Object.FindAnyObjectByType<EarthPuzzle>();
            var face = earth.transform.position;
            for (int pass = 0; pass < 3 && !earth.IsFocused; pass++) { await Use(face + earth.transform.forward * 1.9f, face + Vector3.up * 1.5f); await Pause(1f); }
            for (int pass = 0; pass < 2 && !GameManager.Instance.IsSolved(e); pass++)
                for (int i = 0; i < 81 && !GameManager.Instance.IsSolved(e); i++)
                {
                    if (earth.Givens[i] != 0 || earth.ValueAt(i) == earth.Solution[i]) continue;
                    // déplacement à la flèche depuis la case sélectionnée
                    for (int k = 0; k < 12 && earth.Selected != i; k++)
                    {
                        int r = earth.Selected / 9, c = earth.Selected % 9;
                        await Key1(r < i / 9 ? Key.DownArrow : r > i / 9 ? Key.UpArrow : c < i % 9 ? Key.RightArrow : Key.LeftArrow);
                    }
                    await Key1(Key.Digit1 + earth.Solution[i] - 1);
                }
            await WaitFor(() => !UIState.ModalOpen, 6f);
            break;
        }
    }
    await Pause(1f);
    log.Add($"  {e} : résolue={GameManager.Instance.IsSolved(e)} (runes {GameManager.Instance.State.SolvedCount}/4)");
}

try
{
    // ---------------- menu principal → nouvelle partie ----------------
    await WaitFor(() => GameSession.InMenu, 10f);
    log.Add($"menu affiché={GameSession.InMenu}");
    bool ok = await Reload(Loc.T("menu.play"));
    log.Add($"nouvelle partie : rechargée={ok}, prologue en cours={Object.FindAnyObjectByType<KiriNoShima.Narrative.Prologue>().Running}");
    await Key1(Key.E);   // passer le réveil
    await WaitFor(() => !Fpc().IsBlocked, 8f);
    log.Add($"réveil passé : joueur libre={!Fpc().IsBlocked}");
    var codes0 = GameManager.Instance.Codes;
    log.Add($"codes : chiffres={string.Join(",", codes0.digits)} feu={string.Join(",", codes0.fireOrder)}");

    // ---------------- deux premières runes ----------------
    await Solve(order[0]);
    await Solve(order[1]);
    await Pause(1f);
    log.Add($"sauvegarde présente={SaveSystem.HasSave}");

    // ---------------- retour au menu et Continuer ----------------
    GamePause.Set(true); await Pause(0.5f);
    ok = await Reload(Loc.T("ui.pause.mainmenu"));
    log.Add($"retour au menu : {ok}, bouton Continuer visible={Object.FindObjectsByType<UnityEngine.UI.Button>().Any(b => b.isActiveAndEnabled && b.GetComponentInChildren<TextMeshProUGUI>()?.text == Loc.T("menu.continue"))}");
    ok = await Reload(Loc.T("menu.continue"));
    var gs = GameManager.Instance.State;
    log.Add($"continuer : restauré={GameManager.Instance.Restored}, runes={gs.SolvedCount} ({string.Join(",", ElementInfo.All.Where(gs.IsSolved))}), mêmes codes={gs.codes.digits.SequenceEqual(codes0.digits)}, indices notés={gs.clues.Count}");

    // ---------------- deux dernières runes ----------------
    await Solve(order[2]);
    await Solve(order[3]);
    await Pause(9f);

    // ---------------- maison, coffret, clochette, barque ----------------
    var door = Object.FindAnyObjectByType<MainDoor>(); var dp = door.transform.position;
    await Use(new Vector3(dp.x, dp.y, dp.z - 1.6f), dp); await Pause(2.2f);
    log.Add($"porte ouverte={door.IsOpen}");
    // Le joueur examine le paravent et la calligraphie (indices du carnet)
    foreach (var name in new[] { "insp.screen.title", "insp.kakejiku.title" })
    {
        var io = Object.FindObjectsByType<KiriNoShima.Interaction.InspectableObject>().First(o => o.TitleKey == name);
        var ip = io.transform.position;
        var toRoom = new Vector3(0, 0, 6f) - ip; toRoom.y = 0;
        await Use(ip + toRoom.normalized * 1.3f, ip); await Pause(0.8f); await Key1(Key.E); await Pause(0.8f);
    }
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
    var bell = Object.FindAnyObjectByType<SuzuBell>().transform.position;
    await Use(new Vector3(bell.x, bell.y, bell.z - 0.9f), bell);
    var summoner = Object.FindAnyObjectByType<BoatSummoner>();
    bool arrived = await WaitFor(() => summoner.CanInteract, 30f);
    var boat = GameObject.Find("Gameplay/BoatSystem/Boat").transform.position;
    var arrival = GameObject.Find("Markers/Boat_Arrival").transform;
    var tip = arrival.position - arrival.forward * 2.8f;
    await Use(new Vector3(tip.x, 1f, tip.z), boat + Vector3.up * 0.3f);
    var clues = GameManager.Instance.State.clues.ToList();
    log.Add($"barque arrivée={arrived} ; carnet : {clues.Count} indices ({string.Join(", ", clues)}), indices demandés={GameManager.Instance.State.hintsUsed}");
    bool end = await WaitFor(() => SceneManager.GetActiveScene().name == "Ending", 45f);
    await Pause(2f);
    var texts = Object.FindObjectsByType<TextMeshProUGUI>().Select(t => t.text ?? "").ToList();
    log.Add($"écran de fin={end}, « {texts.FirstOrDefault(t => t.StartsWith(Loc.T("end.hints").Split((char)123)[0]))} », Rejouer visible={texts.Contains(Loc.T("end.replay"))}, sauvegarde effacée={!SaveSystem.HasSave}");
    log.Add($"durée de la sonde : {Time.realtimeSinceStartup - tStart:F0} s");
}
catch (System.Exception ex) { log.Add("✗ EXCEPTION : " + ex.Message + " " + ex.StackTrace?.Split('\n').FirstOrDefault()); }
finally
{
    GameSettings.RandomCodes = oldRandom;
    InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
    st.editorInputBehaviorInPlayMode = oldB;
}
return string.Join("\n", log);
