// Sonde Play mode (phase 3) : déplacement, regard, limite de l'eau, interaction, examen.
// Lancer en Play mode : unity command script eval --file AgentScripts/TestPlayer.cs -- --timeout 90
using System.Collections.Generic;
using KiriNoShima.Core;
using KiriNoShima.Interaction;
using KiriNoShima.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
// Phase 8 : le menu principal s'affiche au lancement ; les sondes le ferment (sans prologue)
KiriNoShima.UI.MainMenu.DismissForTests();

var log = new List<string>();
var settings = InputSystem.settings;
var oldBehavior = settings.editorInputBehaviorInPlayMode;
settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;

var fpc = Object.FindAnyObjectByType<FirstPersonController>();
var interactor = Object.FindAnyObjectByType<PlayerInteractor>();
var kb = Keyboard.current;
var mouse = Mouse.current;
async System.Threading.Tasks.Task Frames(int n) { int f = Time.frameCount + n; await Wait.Until(() => Time.frameCount >= f); }
async System.Threading.Tasks.Task Hold(Key key, float seconds)
{
    InputSystem.QueueStateEvent(kb, new KeyboardState(key));
    float end = Time.realtimeSinceStartup + seconds;
    await Wait.Until(() => Time.realtimeSinceStartup >= end);
    InputSystem.QueueStateEvent(kb, new KeyboardState());
    await Frames(2);
}
async System.Threading.Tasks.Task Tap(Key key) { InputSystem.QueueStateEvent(kb, new KeyboardState(key)); await Frames(2); InputSystem.QueueStateEvent(kb, new KeyboardState()); await Frames(2); }

try
{
    await Frames(5);
    var spawn = GameObject.Find("Markers/PlayerSpawn").transform;
    fpc.Teleport(spawn.position + Vector3.up * 0.05f, spawn.eulerAngles.y, 0f);
    await Frames(3);
    // 1. Marche (touche W = Z en AZERTY) : le joueur part vers l'est depuis le ponton ouest
    var p0 = fpc.transform.position;
    await Hold(Key.W, 1.2f);
    var p1 = fpc.transform.position;
    log.Add($"marche: {p0.x:F2} -> {p1.x:F2} (dx={p1.x - p0.x:F2}), y={p1.y:F2}");

    // 2. Course
    await Hold(Key.W, 0.1f);
    var r0 = fpc.transform.position;
    InputSystem.QueueStateEvent(kb, new KeyboardState(Key.W, Key.LeftShift));
    float e2 = Time.realtimeSinceStartup + 1f; await Wait.Until(() => Time.realtimeSinceStartup >= e2);
    InputSystem.QueueStateEvent(kb, new KeyboardState()); await Frames(2);
    log.Add($"course 1 s: {Vector3.Distance(r0, fpc.transform.position):F2} m");

    // 3. Regard souris (souris capturée)
    Cursor.lockState = CursorLockMode.Locked;
    await Frames(2);
    float yaw0 = fpc.Yaw;
    for (int i = 0; i < 5; i++) { InputSystem.QueueDeltaStateEvent(mouse.delta, new Vector2(40f, 0f)); await Frames(1); }
    await Frames(2);
    log.Add($"regard: yaw {yaw0:F1} -> {fpc.Yaw:F1}");

    // 4. Limite de l'eau : on pousse vers le sud-ouest depuis la rive ouest pendant 4 s
    fpc.Teleport(new Vector3(-20f, 4f, -6f), 235f);
    await Frames(3);
    await Hold(Key.W, 4f);
    var pw = fpc.transform.position;
    Physics.Raycast(pw + Vector3.up * 2.5f, Vector3.down, out var hitW, 12f);
    log.Add($"limite eau: pos=({pw.x:F1},{pw.y:F2},{pw.z:F1}) sol={hitW.point.y:F2} (doit rester > -0.45)");

    // 5. Interaction avec la porte
    var doorMarker = GameObject.Find("Markers/House_Door").transform;
    string got = null;
    System.Action<ShowMessageEvent> onMsg = e => got = e.Text;
    EventBus.Subscribe(onMsg);
    fpc.Teleport(doorMarker.position + Vector3.back * 0.4f + Vector3.up * 0.05f, 0f, 5f);
    await Frames(4);
    log.Add($"porte visée: {interactor.PromptText ?? "rien"}");
    await Tap(Key.E);
    EventBus.Unsubscribe(onMsg);
    log.Add($"message porte: {got ?? "aucun"}");

    // 6. Examen de la plaque de pierre
    var plate = GameObject.Find("Interactables/Water_StonePlate").transform;
    var platePos = plate.position;
    fpc.Teleport(new Vector3(plate.position.x + 1.2f, plate.position.y + 0.02f, plate.position.z), 270f, 53f);
    await Frames(4);
    log.Add($"plaque visée: {interactor.PromptText ?? "rien"}");
    await Tap(Key.E);
    { float w = Time.realtimeSinceStartup + 0.6f; await Wait.Until(() => Time.realtimeSinceStartup >= w); }
    log.Add($"examen actif: {InspectionController.IsInspecting}, plaque à {Vector3.Distance(plate.position, Camera.main.transform.position):F2} m de la caméra");
    for (int i = 0; i < 5; i++) { InputSystem.QueueDeltaStateEvent(mouse.delta, new Vector2(30f, 10f)); await Frames(1); }
    await Tap(Key.E);
    { float w = Time.realtimeSinceStartup + 0.6f; await Wait.Until(() => Time.realtimeSinceStartup >= w); }
    log.Add($"examen fini: {!InspectionController.IsInspecting}, plaque replacée: {Vector3.Distance(plate.position, platePos) < 0.001f}");

    // 7. Pause (Échap)
    await Tap(Key.Escape);
    log.Add($"pause: {GamePause.IsPaused}, timeScale={Time.timeScale}");
    await Tap(Key.Escape);
    log.Add($"reprise: {!GamePause.IsPaused}");
}
finally
{
    InputSystem.QueueStateEvent(kb, new KeyboardState());
    settings.editorInputBehaviorInPlayMode = oldBehavior;
}
return string.Join("\n", log);
