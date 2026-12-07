// Sonde Play mode : reprise de l'épreuve de l'Eau entre les vasques et le corail.
// Nouvelle partie → vasques réussies → tornade → sous l'eau → menu → Continuer :
// le joueur est sur l'île (pas sous l'eau), les vasques restent à 4 et 4, la même grille de corail est gardée,
// une vasque propose de replonger et y renvoie. Lancer : bash AgentScripts/RunSome.sh TestWaterResume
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
    float yAfter = fpc.transform.position.y;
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
    await WaitFor(() => GameSession.InMenu, 10f);
    bool ok = await Reload(Loc.T("menu.play"));
    await Key1(Key.E);
    await WaitFor(() => !Fpc().IsBlocked, 8f);
    var wp = Object.FindAnyObjectByType<WaterPuzzle>();
    var bs = wp.Basins.OrderBy(b => b.Index).ToArray();
    Vector3 T(int i) => bs[i].transform.position + Vector3.up * 0.3f;
    Vector3 S(int i) => new Vector3(bs[i].transform.position.x, 0.7f, -0.85f);
    foreach (var (a, b) in new[] { (0, 1), (1, 2), (2, 0), (1, 2), (0, 1), (1, 2), (2, 0) })
    { await Use(S(a), T(a)); await Use(S(b), T(b)); await WaitFor(() => !wp.Busy, 8f); await Pause(0.2f); }
    bool under = await WaitFor(() => UnderwaterDive.Active && !UnderwaterDive.Instance.Busy, 25f);
    var grid = (int[])GameManager.Instance.Codes.coralCells.Clone();
    log.Add($"vasques réussies={wp.BasinsDone}, sous l'eau={under}, sauvegarde={SaveSystem.HasSave}");

    GamePause.Set(true); await Pause(0.5f);
    ok = await Reload(Loc.T("ui.pause.mainmenu"));
    log.Add($"retour au menu : {ok} ; plus sous l'eau={!UnderwaterDive.Active}, brouillard {RenderSettings.fogColor}");
    ok = await Reload(Loc.T("menu.continue"));
    var gs = GameManager.Instance.State;
    wp = Object.FindAnyObjectByType<WaterPuzzle>();
    bs = wp.Basins.OrderBy(b => b.Index).ToArray();
    var fpc = Fpc();
    log.Add($"continuer : restauré={GameManager.Instance.Restored}, vasques réussies={gs.waterBasinsDone}, vasques={string.Join(",", wp.Amounts)}, rune={gs.IsSolved(Element.Water)}, " +
            $"sous l'eau={UnderwaterDive.Active}, flotte={fpc.Floating}, joueur y={fpc.transform.position.y:F2}, même grille={GameManager.Instance.Codes.coralCells.SequenceEqual(grid)}");
    var pr = await AimAt(S(1), T(1));
    log.Add($"invite sur une vasque : « {pr} »");
    await Key1(Key.E);
    under = await WaitFor(() => UnderwaterDive.Active && !UnderwaterDive.Instance.Busy, 25f);
    log.Add($"replongée : sous l'eau={under}, flotte={Fpc().Floating}");
    var coral = Object.FindAnyObjectByType<CoralPuzzle>();
    coral.Enter(); await Pause(1f);
    for (int i = 0; i < coral.Code.Length; i++) if (coral.Code[i] >= 0 && coral.Marks[i] == 0) { coral.Mark(i, coral.Code[i] == 1); await Pause(0.02f); }
    await WaitFor(() => GameManager.Instance.IsSolved(Element.Water) && !UnderwaterDive.Active && !UnderwaterDive.Instance.Busy, 25f);
    log.Add($"corail résolu après la reprise : rune de l'Eau={GameManager.Instance.IsSolved(Element.Water)}");
    bool good = gs.waterBasinsDone && yAfter > 0f && wp.Amounts.SequenceEqual(new[] { 4, 4, 0 }) && pr != null && pr.Length > 0 && under && GameManager.Instance.IsSolved(Element.Water);
    log.Add(good ? "REPRISE EAU : tout est bon" : "REPRISE EAU : ÉCHEC");
}
finally
{
    GameSettings.RandomCodes = oldRandom;
    InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
    st.editorInputBehaviorInPlayMode = oldB;
}
return string.Join("\n", log);
