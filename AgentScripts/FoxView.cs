// Vue Play mode : le renard à son point de départ, le joueur à ~5 m qui le regarde (le renard le suit des yeux).
// Lancer en Play mode, puis : unity command capture game_view --output-path Screenshots/<nom>.png
using KiriNoShima.Player;
using KiriNoShima.World;
using UnityEngine;
KiriNoShima.UI.MainMenu.DismissForTests();
var fox = Object.FindAnyObjectByType<FoxController>();
var fpc = Object.FindAnyObjectByType<FirstPersonController>();
fox.DebugTeleport(fox.StartPosition);
var fp = fox.StartPosition;
var stand = fp + new Vector3(4.2f, 0, -2.6f);
Physics.Raycast(stand + Vector3.up * 6f, Vector3.down, out var g, 20f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
var feet = g.point + Vector3.up * 0.03f;
var d = fp - feet;
fpc.Teleport(feet, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 14f);
float e = Time.realtimeSinceStartup + 2.5f; await Wait.Until(() => Time.realtimeSinceStartup >= e);
return $"renard {fox.Current} en {fox.transform.position}";
