// Sonde Play mode : les quatre renards-esprits (trois queues, lueur liée à leur rune).
// - Invisibles au début du jeu (aucune rune éveillée) ;
// - chaque rune éveillée → son renard apparaît près de la pierre runique, lumineux (couleur propre) ;
// - immobile : pas de traînée ; en marche : traînées et étincelles ;
// - l'ours éteint la rune → le renard reste, lueur éteinte ; rallumée → lueur ; rune réinitialisée → il disparaît ;
// - trois queues écartées en éventail.
// Lancer en Play mode : unity command script eval --file AgentScripts/TestSpiritFox.cs -- --timeout 300
using System.Collections.Generic;
using System.Linq;
using KiriNoShima.Core;
using KiriNoShima.World;
using UnityEngine;
KiriNoShima.UI.MainMenu.DismissForTests();

var log = new List<string>();
int fails = 0;
void Check(bool ok, string what) { log.Add((ok ? "  OK  " : "ÉCHEC ") + what); if (!ok) fails++; }
async System.Threading.Tasks.Task Pause(float s) { float e = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup >= e); }

var spawner = Object.FindAnyObjectByType<SpiritFoxSpawner>();
if (spawner == null) return "ÉCHEC : pas de SpiritFoxSpawner dans la scène";
var gm = GameManager.Instance;
var stones = Object.FindObjectsByType<RuneStone>(FindObjectsInactive.Include);
KiriNoShima.Player.FirstPersonController fpc = Object.FindAnyObjectByType<KiriNoShima.Player.FirstPersonController>();
fpc.Teleport(new Vector3(0f, 4.2f, 1.2f), 180f, 0f);
var mpb = new MaterialPropertyBlock();

foreach (var e in ElementInfo.All) gm.ResetRune(e);
await Pause(0.5f);
var all = ElementInfo.All.Select(e => spawner.Fox(e)).ToArray();
Check(all.All(f => f != null), $"quatre renards-esprits enregistrés ({all.Count(f => f != null)}/4)");
Check(all.All(f => !f.gameObject.activeInHierarchy), $"aucun renard-esprit visible au départ ({all.Count(f => f.gameObject.activeInHierarchy)} actif(s))");

// Couleurs distinctes : bleu, rouge vif, vert émeraude, sable doré
var cols = ElementInfo.All.ToDictionary(e => e, e => spawner.Fox(e).Color);
Color.RGBToHSV(cols[Element.Water], out float hW, out _, out _);
Color.RGBToHSV(cols[Element.Fire], out float hF, out float sF, out _);
Color.RGBToHSV(cols[Element.Wind], out float hA, out _, out _);
Color.RGBToHSV(cols[Element.Earth], out float hE, out float sE, out float vE);
Check(hW > 0.55f && hW < 0.65f, $"Eau : bleu (teinte {hW:F2})");
Check((hF < 0.03f || hF > 0.97f) && sF > 0.85f, $"Feu : rouge vif (teinte {hF:F2}, saturation {sF:F2})");
Check(hA > 0.36f && hA < 0.45f, $"Vent : vert émeraude (teinte {hA:F2})");
Check(hE > 0.08f && hE < 0.14f && sE < 0.75f && vE > 0.85f, $"Terre : sable doré (teinte {hE:F2}, saturation {sE:F2})");

foreach (var e in ElementInfo.All)
{
    var sf = spawner.Fox(e);
    var go = sf.gameObject;
    var fc = go.GetComponent<FoxController>();
    var light = go.GetComponentInChildren<Light>(true);
    var trails = go.GetComponentsInChildren<TrailRenderer>(true);
    var sparks = go.GetComponentInChildren<ParticleSystem>(true);
    var body = go.GetComponentInChildren<SkinnedMeshRenderer>(true);
    float Emission() { body.GetPropertyBlock(mpb); return mpb.GetColor("_EmissionColor").maxColorComponent; }
    var stone = stones.First(s => s.Element == e).transform.position;
    log.Add($"--- {e}");

    // Éveil de la rune : apparition près de la pierre, après l'illumination du kanji
    gm.SolveRune(e);
    await Pause(0.8f);
    Check(!go.activeInHierarchy, "pas encore là (le kanji s'illumine d'abord)");
    await Pause(1.2f);
    var p = go.transform.position; p.y = 0f; var sp = stone; sp.y = 0f;
    float d = Vector3.Distance(p, sp);
    Check(go.activeInHierarchy && sf.Appearing, $"apparu en ({p.x:F1}, {p.z:F1}) en train de grandir (échelle {go.transform.localScale.x:F2})");
    Check(d >= 1.5f && d < 9f, $"près de la pierre runique : {d:F1} m");
    go.GetComponentInChildren<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;   // joueur loin : pose à jour
    await Pause(2.5f);
    Check(!sf.Appearing && Mathf.Abs(go.transform.localScale.x - 1f) < 0.01f, $"taille normale ({go.transform.localScale.x:F2})");
    Check(sf.Level > 0.99f && light.enabled && Emission() > 1f, $"lumineux : lueur {sf.Level:F2}, lumière {light.enabled}, émission {Emission():F2}");

    // Trois queues écartées : bouts des chaînes ajoutées loin du bout d'origine
    var tipA = go.GetComponentsInChildren<Transform>().First(t => t.name == "Fox_Tail6");
    var tipB = go.GetComponentsInChildren<Transform>().First(t => t.name == "Fox_Tail6_B");
    var tipC = go.GetComponentsInChildren<Transform>().First(t => t.name == "Fox_Tail6_C");
    float dAB = Vector3.Distance(tipA.position, tipB.position), dAC = Vector3.Distance(tipA.position, tipC.position);
    Check(dAB > 0.2f && dAC > 0.2f, $"trois queues en éventail : écart des bouts {dAB:F2} m et {dAC:F2} m");

    // Immobile : pas de traînée ; en marche : traînées et étincelles
    fc.DebugHold(120f);
    await Pause(1f);
    Check(trails.All(t => !t.emitting), "immobile : aucune traînée");
    fc.DebugTeleport(fc.transform.position, strollNow: true);
    await Pause(2.5f);
    bool moving = fc.Current == FoxController.Mode.Walking;
    Check(moving && trails.All(t => t.emitting) && trails[0].positionCount > 2, $"en marche ({fc.Current}) : traînées actives ({trails.Count(t => t.emitting)}/{trails.Length}), {trails[0].positionCount} points");
    Check(sparks.particleCount > 3, $"étincelles dans le sillage : {sparks.particleCount}");

    // L'ours éteint la rune (dernière activée) : le renard reste, sa lueur s'éteint
    var ex = gm.ExtinguishLastRune();
    await Pause(2.5f);
    Check(ex == e && go.activeInHierarchy && sf.Level < 0.01f && !light.enabled && Emission() < 0.01f && trails.All(t => !t.emitting),
          $"l'ours éteint la rune ({ex}) : renard toujours là={go.activeInHierarchy}, lueur {sf.Level:F2}, lumière {light.enabled}");

    // Rallumée à la pierre
    gm.RekindleRune(e);
    await Pause(2.5f);
    Check(go.activeInHierarchy && sf.Level > 0.99f && light.enabled, $"rune rallumée : lueur {sf.Level:F2}");
}

// Rune réinitialisée (débogage, nouvelle partie) : le renard disparaît ; réveillée à nouveau : il réapparaît à son point
var w = spawner.Fox(Element.Water);
gm.ResetRune(Element.Water);
await Pause(0.5f);
Check(!w.gameObject.activeInHierarchy, "rune de l'Eau réinitialisée : le renard disparaît");
w.transform.position = Vector3.zero;   // il doit repartir de son point d'apparition
gm.SolveRune(Element.Water);
{ float lim = Time.realtimeSinceStartup + 4f; await Wait.Until(() => w.gameObject.activeInHierarchy || Time.realtimeSinceStartup > lim); }
float back = Vector3.Distance(w.transform.position, spawner.Spawn(Element.Water));
Check(w.gameObject.activeInHierarchy && back < 0.5f, $"réveillée à nouveau : il réapparaît à son point ({back:F2} m)");
Check(spawner.Fox(Element.Fire).gameObject.activeInHierarchy, "les autres renards restent là");

foreach (var e in ElementInfo.All) gm.ResetRune(e);
log.Insert(0, fails == 0 ? "TestSpiritFox : tout est bon" : $"TestSpiritFox : {fails} échec(s)");
return string.Join("\n", log);
