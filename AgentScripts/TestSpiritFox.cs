// Sonde Play mode : le renard-esprit de l'Eau (trois queues, lueur liée à la rune de l'Eau).
// Lueur éteinte au départ ; rune éveillée → lueur, lumière, émission ; traînées seulement en mouvement, étincelles ;
// l'ours éteint la rune → lueur éteinte ; rallumée à la pierre → lueur ; rune réinitialisée → éteinte ;
// trois queues écartées en éventail.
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

var go = GameObject.Find("Fox_Water");
if (go == null) return "ÉCHEC : pas de renard de l'Eau dans la scène";
var sf = go.GetComponent<SpiritFox>();
var fc = go.GetComponent<FoxController>();
var gm = GameManager.Instance;
var light = go.GetComponentInChildren<Light>(true);
var trails = go.GetComponentsInChildren<TrailRenderer>(true);
var sparks = go.GetComponentInChildren<ParticleSystem>(true);
var body = go.GetComponentInChildren<SkinnedMeshRenderer>();
var mpb = new MaterialPropertyBlock();
float Emission() { body.GetPropertyBlock(mpb); return mpb.GetColor("_EmissionColor").maxColorComponent; }
fc.GetComponentInChildren<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;   // joueur loin : pose à jour
KiriNoShima.Player.FirstPersonController fpc = Object.FindAnyObjectByType<KiriNoShima.Player.FirstPersonController>();
fpc.Teleport(new Vector3(0f, 4.2f, 1.2f), 180f, 0f);

foreach (var e in ElementInfo.All) gm.ResetRune(e);
sf.DebugSetGlow(null);
await Pause(2f);
Check(sf.Level < 0.01f && !light.enabled && Emission() < 0.01f, $"rune de l'Eau endormie : lueur {sf.Level:F2}, lumière {light.enabled}, émission {Emission():F2}");

// Trois queues écartées : bouts des chaînes ajoutées loin du bout d'origine
var tipA = go.GetComponentsInChildren<Transform>().First(t => t.name == "Fox_Tail6");
var tipB = go.GetComponentsInChildren<Transform>().First(t => t.name == "Fox_Tail6_B");
var tipC = go.GetComponentsInChildren<Transform>().First(t => t.name == "Fox_Tail6_C");
float dAB = Vector3.Distance(tipA.position, tipB.position), dAC = Vector3.Distance(tipA.position, tipC.position);
Check(dAB > 0.2f && dAC > 0.2f, $"trois queues en éventail : écart des bouts {dAB:F2} m et {dAC:F2} m");

// Éveil de la rune
gm.SolveRune(Element.Water);
await Pause(2.5f);
Check(sf.Level > 0.99f && light.enabled && Emission() > 1f, $"rune éveillée : lueur {sf.Level:F2}, lumière {light.enabled}, émission {Emission():F2}");

// Immobile : pas de traînée ; en marche : traînées et étincelles
fc.DebugTeleport(new Vector3(-11f, 0f, 0f));
fc.DebugHold(120f);
await Pause(1f);
Check(trails.All(t => !t.emitting), "immobile : aucune traînée");
fc.DebugTeleport(fc.transform.position, strollNow: true);
await Pause(2.5f);
bool moving = fc.Current == FoxController.Mode.Walking;
Check(moving && trails.All(t => t.emitting) && trails[0].positionCount > 2, $"en marche ({fc.Current}) : traînées actives ({trails.Count(t => t.emitting)}/{trails.Length}), {trails[0].positionCount} points");
Check(sparks.particleCount > 3, $"étincelles dans le sillage : {sparks.particleCount}");

// L'ours éteint la rune de l'Eau (dernière activée)
var ex = gm.ExtinguishLastRune();
await Pause(2.5f);
Check(ex == Element.Water && sf.Level < 0.01f && !light.enabled && Emission() < 0.01f && trails.All(t => !t.emitting),
      $"l'ours éteint l'Eau ({ex}) : lueur {sf.Level:F2}, lumière {light.enabled}, traînées {trails.Count(t => t.emitting)}");

// Rallumée à la pierre
gm.RekindleRune(Element.Water);
await Pause(2.5f);
Check(sf.Level > 0.99f && light.enabled, $"rune rallumée : lueur {sf.Level:F2}");

// Réinitialisée
gm.ResetRune(Element.Water);
await Pause(2.5f);
Check(sf.Level < 0.01f, $"rune réinitialisée : lueur {sf.Level:F2}");

fc.DebugTeleport(fc.StartPosition);
log.Insert(0, fails == 0 ? "TestSpiritFox : tout est bon" : $"TestSpiritFox : {fails} échec(s)");
return string.Join("\n", log);
