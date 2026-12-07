// Sonde Play mode (phase 36) : nouvelle partie → réveil → l'esprit de Sora apparaît, parle (voix ElevenLabs), puis se dissout.
// bash AgentScripts/RunSome.sh TestSora  (captures Screenshots/sora_play_*.png)
using System.Collections.Generic;
using System.Linq;
using KiriNoShima.Core;
using KiriNoShima.Narrative;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

var log = new List<string>();
async System.Threading.Tasks.Task Pause(float s) { float e = Time.realtimeSinceStartup + s; while (Time.realtimeSinceStartup < e) await System.Threading.Tasks.Task.Delay(30); }
async System.Threading.Tasks.Task<bool> WaitFor(System.Func<bool> cond, float seconds) { float end = Time.realtimeSinceStartup + seconds; while (!cond() && Time.realtimeSinceStartup < end) await Pause(0.1f); return cond(); }
async System.Threading.Tasks.Task Shot(string name) { ScreenCapture.CaptureScreenshot($"Screenshots/{name}.png"); await Pause(0.3f); }
try
{
    await WaitFor(() => GameSession.InMenu, 10f);
    var before = GameManager.Instance;
    var b = Object.FindObjectsByType<UnityEngine.UI.Button>().FirstOrDefault(x => x.isActiveAndEnabled && x.GetComponentInChildren<TextMeshProUGUI>()?.text == Loc.T("menu.play"));
    b.onClick.Invoke();
    await WaitFor(() => GameManager.Instance != null && GameManager.Instance != before && SceneManager.GetActiveScene().isLoaded, 20f);
    float t0 = Time.realtimeSinceStartup;
    bool seen = await WaitFor(() => SoraSpirit.Instance != null && SoraSpirit.Instance.Visible, 15f);
    log.Add($"esprit apparu={seen} après {Time.realtimeSinceStartup - t0:F1} s");
    await Pause(1.6f); await Shot("sora_play_appear");
    var dm = DialogueManager.Instance;
    bool speaking = await WaitFor(() => dm.Speaking, 8f);
    var src = dm.GetComponents<AudioSource>().FirstOrDefault(a => a.clip != null);
    log.Add($"voix : parle={speaking}, clip={src?.clip?.name} ({src?.clip?.length:F1} s), volume={src?.volume:F2}");
    await Pause(3f); await Shot("sora_play_talk");
    var sora = SoraSpirit.Instance;
    var cam = Camera.main.transform; var d = sora.transform.position - cam.position;
    log.Add($"position : {d.magnitude:F2} m de la caméra, angle avec le regard {Vector3.Angle(cam.forward, d):F0}°, taille ≈ {sora.GetComponentsInChildren<Renderer>().Where(r => r is SkinnedMeshRenderer).Aggregate(new Bounds(sora.transform.position, Vector3.zero), (a, r) => { a.Encapsulate(r.bounds); return a; }).size.y:F2} m");
    var clips = new HashSet<string>();
    while (dm.IsPlaying && Time.realtimeSinceStartup - t0 < 70f) { if (src != null && src.isPlaying) clips.Add(src.clip.name); await Pause(0.2f); }
    log.Add($"répliques doublées entendues : {string.Join(", ", clips.OrderBy(x => x))} ; fin des sous-titres à {Time.realtimeSinceStartup - t0:F0} s");
    await WaitFor(() => sora.Fade < 0.6f, 4f); await Shot("sora_play_vanish");
    bool gone = await WaitFor(() => !sora.Visible, 6f);
    await Pause(0.4f); await Shot("sora_play_after");
    log.Add($"esprit disparu={gone} à {Time.realtimeSinceStartup - t0:F0} s");
}
catch (System.Exception ex) { log.Add("✗ " + ex.Message + " " + ex.StackTrace?.Split((char)10).FirstOrDefault()); }
return string.Join(System.Environment.NewLine, log);
