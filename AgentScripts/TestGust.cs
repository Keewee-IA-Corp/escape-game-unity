// La rafale joue-t-elle la bonne mélodie toute seule ? On écoute l'événement WindChime.Rang.
using KiriNoShima.Core; using KiriNoShima.Puzzles; using KiriNoShima.Player; using UnityEngine; using System.Collections.Generic;
// Phase 8 : le menu principal s'affiche au lancement ; les sondes le ferment (sans prologue)
KiriNoShima.UI.MainMenu.DismissForTests();
var fpc = Object.FindAnyObjectByType<FirstPersonController>();
var plat = GameObject.Find("Island_Blockout/Hill/Plateau").transform.position;   // sommet de la colline
fpc.Teleport(new Vector3(plat.x - 2.2f, plat.y + 0.2f, plat.z), 90f, 0f);
var heard = new List<int>(); float t0 = Time.realtimeSinceStartup, first = -1;
System.Action<WindChime, bool> h = (c, strong) => { if (!strong) { heard.Add(c.Index); if (first < 0) first = Time.realtimeSinceStartup - t0; } };
WindChime.Rang += h;
try { await Wait.Until(() => heard.Count >= 5 || Time.realtimeSinceStartup - t0 > 30f); }
finally { WindChime.Rang -= h; }
return $"attendu {string.Join(",", GameManager.Instance.Codes.windMelody)} ; entendu {string.Join(",", heard)} ; première note après {first:F1} s";
