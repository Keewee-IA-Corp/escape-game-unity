// Sonde Play mode : Kitsune, le renard qui se promène.
// 1. Promenade accélérée (×4, ~180 s de jeu, joueur loin) : il bouge, change d'activité, reste au sec, dans l'île,
//    hors de la maison, de l'étang et des lupins (où il disparaîtrait), jamais dans un objet solide, posé sur le terrain.
// 2. Le joueur s'approche à 2 m : il s'enfuit et s'éloigne.
// 3. Départs depuis plusieurs coins de l'île (téléportation + promenade forcée) : il trouve toujours un trajet.
// Lancer en Play mode : unity command script eval --file AgentScripts/TestFox.cs -- --timeout 300
using System.Collections.Generic;
using System.Linq;
using KiriNoShima.Player;
using KiriNoShima.World;
using UnityEngine;
KiriNoShima.UI.MainMenu.DismissForTests();

var log = new List<string>();
int fails = 0;
void Check(bool ok, string what) { log.Add((ok ? "  OK  " : "ÉCHEC ") + what); if (!ok) fails++; }
async System.Threading.Tasks.Task Pause(float s) { float e = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= e); }

var fox = GameObject.Find("Fox")?.GetComponent<FoxController>();   // le renard ordinaire (les renards-esprits ont leur sonde)
var fpc = Object.FindAnyObjectByType<FirstPersonController>();
var terrain = Terrain.activeTerrain;
if (fox == null) return "ÉCHEC : pas de renard dans la scène";

// Lecture des réglages sérialisés (zone, interdits) par réflexion
T F<T>(string n) => (T)typeof(FoxController).GetField(n, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(fox);
var forbidden = F<Bounds[]>("forbidden"); var radii = F<Vector2>("areaRadii"); var minGround = F<float>("minGround");

bool InForbidden(Vector3 p) => forbidden.Any(f => p.x > f.min.x && p.x < f.max.x && p.z > f.min.z && p.z < f.max.z);
bool Inside(Vector3 p) => p.x * p.x / (radii.x * radii.x) + p.z * p.z / (radii.y * radii.y) <= 1.0001f;
var inTall = typeof(FoxController).GetMethod("InTall", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
bool InLupins(Vector3 p) => (bool)inTall.Invoke(fox, new object[] { p, 0 });
bool InSolid(Vector3 p)
{
    var cols = Physics.OverlapCapsule(p + Vector3.up * 0.3f, p + Vector3.up * 0.5f, 0.12f, ~0, QueryTriggerInteraction.Ignore);
    return cols.Any(c => !(c is TerrainCollider) && !(c is CharacterController));
}

// Joueur loin (sur la véranda de la maison)
fpc.Teleport(new Vector3(0f, 4.2f, 1.2f), 180f, 0f);
fox.DebugTeleport(fox.StartPosition);   // point de départ choisi par BuildFox (hors lupins)
await Pause(0.5f);

// ---- 1. promenade accélérée
Time.timeScale = 4f;
var modes = new HashSet<string>();
float dist = 0f; Vector3 last = fox.transform.position;
int samples = 0, bad = 0, solid = 0, floating = 0, lupin = 0; string firstBad = null;
float end = Time.realtimeSinceStartup + 45f;
while (Time.realtimeSinceStartup < end)
{
    await Pause(0.1f);
    var p = fox.transform.position; samples++;
    modes.Add(fox.Current.ToString());
    dist += Vector3.Distance(new Vector3(p.x, 0, p.z), new Vector3(last.x, 0, last.z)); last = p;
    float gy = terrain.SampleHeight(p) + terrain.transform.position.y;
    if (Mathf.Abs(p.y - gy) > 0.05f) floating++;
    if (gy < minGround || InForbidden(p) || !Inside(p)) { bad++; firstBad ??= $"{p} sol {gy:F2}"; }
    if (InSolid(p)) solid++;
    if (InLupins(p)) lupin++;
}
Time.timeScale = 1f;
Check(dist > 30f, $"il se promène : {dist:F1} m parcourus en ~180 s de jeu");
Check(modes.Count >= 3, "activités variées : " + string.Join(", ", modes));
Check(bad == 0, $"reste au sec, dans l'île, hors maison/étang ({bad}/{samples} hors zone{(firstBad != null ? ", 1er : " + firstBad : "")})");
Check(solid == 0, $"jamais dans un objet solide ({solid}/{samples})");
Check(lupin == 0, $"reste visible, hors des lupins ({lupin}/{samples})");
Check(floating == 0, $"posé sur le terrain ({floating}/{samples} décollés)");

// ---- 2. fuite
await Pause(0.2f);
var fp = fox.transform.position;
var toward = fox.transform.forward; toward.y = 0; toward.Normalize();
var stand = fp + toward * 2f;
Physics.Raycast(stand + Vector3.up * 5f, Vector3.down, out var g, 20f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
fpc.Teleport(g.point + Vector3.up * 0.03f, Mathf.Atan2(-toward.x, -toward.z) * Mathf.Rad2Deg, 10f);
bool fled = false;
for (int i = 0; i < 20 && !fled; i++) { await Pause(0.1f); fled = fox.Current == FoxController.Mode.Fleeing; }
await Pause(4f);
var d2 = fox.transform.position - fpc.transform.position; d2.y = 0;
Check(fled, "le joueur à 2 m : il s'enfuit");
Check(d2.magnitude > 4f, $"distance au joueur après la fuite : {d2.magnitude:F1} m (renard parti de {fp}, maintenant {fox.transform.position}, cible {fox.Target})");

// ---- 3. départs depuis plusieurs endroits
fpc.Teleport(new Vector3(0f, 4.2f, 1.2f), 180f, 0f);
var starts = new[] { new Vector3(-20f, 0, -3f), new Vector3(-6f, 0, -12f), new Vector3(8f, 0, -10f), new Vector3(18f, 0, -6f), new Vector3(-12f, 0, 8f), new Vector3(10f, 0, 2f) };
int moved = 0; var notMoved = new List<string>();
foreach (var s in starts)
{
    var sp = new Vector3(s.x, terrain.SampleHeight(s) + terrain.transform.position.y, s.z);
    if (sp.y < minGround || InSolid(sp)) { log.Add($"   (départ {s.x},{s.z} ignoré : sol {sp.y:F2} ou objet)"); continue; }
    fox.DebugTeleport(sp, strollNow: true);
    // promenade forcée : il doit avoir quitté le point en 20 s de jeu au plus
    Time.timeScale = 4f;
    bool left = false;
    for (int i = 0; i < 20 && !left; i++) { await Pause(0.25f); left = Vector3.Distance(fox.transform.position, sp) > 1f; }
    Time.timeScale = 1f;
    if (left) moved++; else notMoved.Add($"({s.x},{s.z})");
}
Check(notMoved.Count == 0, $"repart de chaque point de départ ({moved} sur {moved + notMoved.Count}) {string.Join(" ", notMoved)}");
fox.DebugTeleport(fox.StartPosition);

log.Insert(0, fails == 0 ? "TestFox : tout est bon" : $"TestFox : {fails} échec(s)");
return string.Join("\n", log);
