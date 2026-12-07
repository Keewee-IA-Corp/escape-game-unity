// Sonde Play mode (phase 38) : l'esprit de Sora apparaît avec chaque réplique de Sora, suit le joueur qui marche,
// disparaît après la dernière ; scène finale : posé au bord du ponton, voix non atténuée.
// bash AgentScripts/RunSome.sh TestSoraLines — captures Screenshots/sora_end_*.png
using System.Collections.Generic;
using System.Linq;
using KiriNoShima.Narrative;
using KiriNoShima.Player;
using KiriNoShima.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
var log = new List<string>();
async System.Threading.Tasks.Task Pause(float s) { float e = Time.realtimeSinceStartup + s; while (Time.realtimeSinceStartup < e) await System.Threading.Tasks.Task.Delay(20); }
var st = InputSystem.settings; var oldB = st.editorInputBehaviorInPlayMode;
st.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
try
{
    KiriNoShima.UI.MainMenu.DismissForTests(); await Pause(1.5f);
    var sora = SoraSpirit.Instance; var dm = DialogueManager.Instance;
    var fpc = Object.FindAnyObjectByType<FirstPersonController>();
    var cam = Camera.main.transform;
    // 1) Réplique de l'ours : pas d'esprit
    dm.Say("bear.warn.1", 2f, "speaker.kuma"); await Pause(1.2f);
    log.Add($"réplique de l'ours : esprit visible={sora.Visible}");
    dm.Clear(); await Pause(0.5f);
    // 2) Séquence de Sora « door » (délai 1,5 s)
    dm.Play("door"); await Pause(0.8f);
    bool before = sora.Visible; await Pause(1.4f);
    log.Add($"porte : pendant le délai visible={before}, après visible={sora.Visible}, voix={dm.Speaking}");
    // Le joueur marche (W) 2 s : l'esprit suit
    var p0 = fpc.transform.position;
    InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.W)); await Pause(2f);
    InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
    float moved = Vector3.Distance(p0, fpc.transform.position);
    await Pause(0.8f);
    float dist = Vector3.Distance(cam.position, sora.transform.position + Vector3.up * 0.15f);
    log.Add($"le joueur a marché {moved:F1} m : esprit à {dist:F2} m de la caméra, toujours visible={sora.Visible}");
    float t0 = Time.time; while (dm.IsPlaying && Time.time - t0 < 20f) await Pause(0.1f);
    await Pause(0.2f); bool still = sora.Visible; await Pause(2.4f);
    log.Add($"fin de réplique : visible juste après={still}, 2,4 s plus tard={sora.Visible}");
    // 3) Deux répliques à la suite (runes 1 et 2) : reste entre les deux
    dm.Play("rune.1"); dm.Play("rune.2");
    var vis = new List<bool>(); float t1 = Time.time;
    while (dm.IsPlaying && Time.time - t1 < 40f) { if (dm.CurrentKey == null && dm.SoraLinePending) vis.Add(sora.Visible); await Pause(0.1f); }
    log.Add($"runes 1+2 : entre deux répliques visible {vis.Count(v => v)}/{vis.Count} échantillons");
    await Pause(2.5f);
    // 4) Fin : barque, puis cinématique
    var summ = Object.FindAnyObjectByType<BoatSummoner>(); summ.DebugSummon();
    dm.Clear();
    await Pause(18f);
    summ.Interact(null);
    var cin = Object.FindAnyObjectByType<EndingCinematic>();
    await Pause(0.3f);
    log.Add($"fin : esprit ancré={sora.Anchored} au point {cin.SoraSpot}, échelle {sora.transform.localScale.x:F1}");
    var voice = dm.GetComponent<AudioSource>();
    for (int k = 0; k < 7; k++)
    {
        await Pause(k == 0 ? 4.5f : 2.5f);
        ScreenCapture.CaptureScreenshot($"Screenshots/sora_end_{k}.png");
        float d = Vector3.Distance(cam.position, sora.transform.position);
        var vp = Camera.main.WorldToViewportPoint(sora.transform.position + Vector3.up * 0.5f);
        log.Add($"  t+{4.5f + k * 2.5f:F1} s : réplique={dm.CurrentKey ?? "-"}, visible={sora.Visible} fade={sora.Fade:F2}, distance {d:F1} m, écran ({vp.x:F2},{vp.y:F2},{vp.z:F0}), voix {voice.isPlaying} vol {voice.volume:F2} spatial {voice.spatialBlend}");
    }
}
catch (System.Exception ex) { log.Add("✗ " + ex.Message + " " + ex.StackTrace?.Split((char)10).FirstOrDefault()); }
finally { st.editorInputBehaviorInPlayMode = oldB; }
return string.Join(System.Environment.NewLine, log);
