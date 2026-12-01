// Sonde Play mode (phase 5) : runes → sceaux → porte, paliers du brouillard, retour au point sûr.
// Lancer en Play mode : unity command script eval --file AgentScripts/TestLoop.cs -- --timeout 120
using System.Collections.Generic;
using System.Linq;
using KiriNoShima.Core;
using KiriNoShima.Player;
using KiriNoShima.World;
using UnityEngine;
// Phase 8 : le menu principal s'affiche au lancement ; les sondes le ferment (sans prologue)
KiriNoShima.UI.MainMenu.DismissForTests();

var log = new List<string>();
var gm = GameManager.Instance;
var fog = Object.FindAnyObjectByType<FogController>();
var door = Object.FindAnyObjectByType<MainDoor>();
var seals = Object.FindObjectsByType<DoorSeal>(FindObjectsInactive.Include);
var fpc = Object.FindAnyObjectByType<FirstPersonController>();
GameObject Find(string p) { foreach (var r in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)) { var t = r; string path = t.name; while (t.parent != null) { t = t.parent; path = t.name + "/" + path; } if (path == p) return r.gameObject; } return null; }
string Backdrop() => $"falaises={Find("Backdrop/Cliffs").activeSelf} collines={Find("Backdrop/Hills").activeSelf} montagne={Find("Backdrop/Mountain").activeSelf}";
async System.Threading.Tasks.Task Pause(float s) { float e = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= e); }
int rescued = 0; System.Action<PlayerRescuedEvent> onRescue = _ => rescued++;
EventBus.Subscribe(onRescue);
try
{
    await Pause(1f);
    log.Add($"départ : palier {fog.Stage}, marge {fog.Margin:F1} m, {Backdrop()}, sceaux actifs {seals.Count(s => s.gameObject.activeSelf)}/4, brouillard fin {RenderSettings.fogEndDistance:F0} m");

    gm.SolveRune(Element.Water);
    await Pause(5f);
    log.Add($"après 水 : palier {fog.Stage}, marge {fog.Margin:F1} m, {Backdrop()}, sceau Eau brisé={!seals.First(s => s.Element == Element.Water).gameObject.activeSelf}, porte descellée={door.IsUnsealed}");

    gm.SolveRune(Element.Fire); gm.SolveRune(Element.Wind); gm.SolveRune(Element.Earth);
    await Pause(6f);
    log.Add($"après les 4 : palier {fog.Stage}, {Backdrop()}, sceaux actifs {seals.Count(s => s.gameObject.activeSelf)}/4, porte descellée={door.IsUnsealed}, brouillard fin {RenderSettings.fogEndDistance:F0} m");

    door.Interact(null);
    await Pause(2.2f);
    log.Add($"porte ouverte={door.IsOpen}");

    // Brouillard : on réinitialise, on le fait avancer jusqu'au minimum, et on envoie le joueur au bout du ponton
    foreach (var e in ElementInfo.All) gm.ResetRune(e);
    await Pause(1f);
    log.Add($"réinitialisation : palier {fog.Stage}, sceaux actifs {seals.Count(s => s.gameObject.activeSelf)}/4, porte ouverte={door.IsOpen}");
    fpc.Teleport(new Vector3(-8f, 4f, -6f), 90f, 0f);
    await Pause(1.5f);                                  // point sûr enregistré à l'intérieur
    fog.DebugAddMargin(-500f);
    var spawn = GameObject.Find("Markers/PlayerSpawn").transform.position;
    fpc.Teleport(spawn + Vector3.up * 0.05f, 270f, 0f);
    log.Add($"joueur au bout du ponton : distance normalisée au mur {fog.NormalizedDistance(fpc.transform.position):F2}");
    await Pause(5.5f);
    var p = fpc.transform.position;
    log.Add($"secours : événements={rescued}, joueur en ({p.x:F1},{p.y:F1},{p.z:F1}), distance au mur {fog.NormalizedDistance(p):F2}");
}
finally { EventBus.Unsubscribe(onRescue); }
return string.Join("\n", log);
