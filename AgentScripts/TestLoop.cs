// Sonde Play mode (phase 5) : runes → comète → sceaux → porte, paliers du brouillard, retour au point sûr.
// Paliers : brume au sol dense → moitié (1 rune) → disparue (2 runes, le mur reste proche) → mur reculé de 44 m (3) → dissipé (4).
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
int fails = 0;
void Check(bool ok, string what) { log.Add((ok ? "  OK  " : "ÉCHEC ") + what); if (!ok) fails++; }
var groundFog = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include).FirstOrDefault(r => r.name == "GroundFog");
var runes = Object.FindObjectsByType<RuneStone>(FindObjectsInactive.Include);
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
    float m0 = fog.Margin;
    Check(fog.Stage == 0 && fog.GroundLevel > 0.99f && groundFog != null && groundFog.enabled && m0 > 15f,
          $"départ : palier {fog.Stage}, brume au sol {fog.GroundLevel:F2} (affichée={groundFog?.enabled}), mur à {m0:F1} m, sceaux actifs {seals.Count(s => s.gameObject.activeSelf)}/4");

    // 1re rune : comète vers la porte, brume au sol réduite de moitié, mur toujours proche
    gm.SolveRune(Element.Water);
    var water = runes.First(r => r.Element == Element.Water);
    var waterSeal = seals.First(s => s.Element == Element.Water);
    await Pause(2.4f);
    var cp = water.CometPosition;
    float dRune = Vector3.Distance(cp, water.transform.position), dSeal = Vector3.Distance(cp, waterSeal.transform.position);
    Check(water.CometFlying && dRune > 2f && dSeal > 2f, $"comète en vol : {dRune:F1} m de la pierre, {dSeal:F1} m du sceau");
    Check(waterSeal.gameObject.activeSelf, "le sceau attend l'arrivée de la comète");
    await Pause(4f);
    Check(!water.CometFlying && !waterSeal.gameObject.activeSelf, $"comète arrivée, sceau de l'Eau brisé");
    Check(fog.Stage == 1 && Mathf.Abs(fog.GroundLevel - 0.5f) < 0.02f && groundFog.enabled, $"1 rune : brume au sol {fog.GroundLevel:F2} (moitié)");
    Check(fog.Margin < m0 + 3f && fog.Margin > 15f, $"1 rune : le mur reste proche ({fog.Margin:F1} m)");

    // 2e rune : la brume quitte l'île, le mur reste tout proche
    gm.SolveRune(Element.Fire);
    await Pause(6f);
    Check(fog.Stage == 2 && fog.GroundLevel < 0.01f && !groundFog.enabled, $"2 runes : brume au sol {fog.GroundLevel:F2}, affichée={groundFog.enabled}");
    Check(fog.Margin < m0 + 3f && fog.Margin > 15f, $"2 runes : seul le mur proche reste ({fog.Margin:F1} m)");

    // 3e rune : le mur recule de deux niveaux (44 m)
    float m2 = fog.Margin;
    gm.SolveRune(Element.Wind);
    await Pause(6f);
    Check(fog.Stage == 3 && fog.Margin >= 22f + 44f - 0.5f && !fog.Retreating && fog.VisualMargin > 60f, $"3 runes : mur reculé {m2:F1} → {fog.Margin:F1} m (affiché {fog.VisualMargin:F1})");
    Check(fog.GroundLevel < 0.01f, "3 runes : pas de brume au sol");

    // 4e rune : le brouillard se dissipe
    gm.SolveRune(Element.Earth);
    await Pause(6f);
    var walls = Object.FindObjectsByType<Renderer>().Where(r => r.name.StartsWith("FogWall_")).ToArray();
    Check(fog.Stage == 4 && door.IsUnsealed && seals.Count(s => s.gameObject.activeSelf) == 0, $"4 runes : palier {fog.Stage}, {Backdrop()}, porte descellée={door.IsUnsealed}");
    await Pause(4f);
    Check(walls.All(w => !w.enabled), $"4 runes : le mur de brume a disparu ({walls.Count(w => w.enabled)} anneau(x) affiché(s))");

    door.Interact(null);
    await Pause(2.2f);
    Check(door.IsOpen, $"porte ouverte={door.IsOpen}");

    // Brouillard : on réinitialise, on le fait avancer jusqu'au minimum, et on envoie le joueur au bout du ponton
    foreach (var e in ElementInfo.All) gm.ResetRune(e);
    await Pause(1f);
    Check(fog.Stage == 0 && seals.Count(s => s.gameObject.activeSelf) == 4 && !door.IsOpen, $"réinitialisation : palier {fog.Stage}, sceaux actifs {seals.Count(s => s.gameObject.activeSelf)}/4, porte ouverte={door.IsOpen}");
    fpc.Teleport(new Vector3(-8f, 4f, -6f), 90f, 0f);
    await Pause(1.5f);                                  // point sûr enregistré à l'intérieur
    fog.DebugAddMargin(-500f);
    var spawn = GameObject.Find("Markers/PlayerSpawn").transform.position;
    fpc.Teleport(spawn + Vector3.up * 0.05f, 270f, 0f);
    log.Add($"joueur au bout du ponton : distance normalisée au mur {fog.NormalizedDistance(fpc.transform.position):F2}");
    await Pause(5.5f);
    var p = fpc.transform.position;
    Check(rescued >= 1 && fog.NormalizedDistance(p) < 0.9f, $"secours : événements={rescued}, joueur en ({p.x:F1},{p.y:F1},{p.z:F1}), distance au mur {fog.NormalizedDistance(p):F2}");
}
finally { EventBus.Unsubscribe(onRescue); }
log.Insert(0, fails == 0 ? "TestLoop : tout est bon" : $"TestLoop : {fails} échec(s)");
return string.Join("\n", log);
