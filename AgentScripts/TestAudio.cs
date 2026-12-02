// Sonde phase 9 (Play mode) : sources audio actives, volumes, surfaces des pas, absence de gel au démarrage.
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using KiriNoShima.Audio;
using KiriNoShima.Player;
using UnityEngine;
KiriNoShima.UI.MainMenu.DismissForTests();

float t0 = Time.realtimeSinceStartup;
float worst = 0f; int frames = 0;
while (Time.realtimeSinceStartup - t0 < 4f) { worst = Mathf.Max(worst, Time.unscaledDeltaTime); frames++; await Task.Delay(1); }

var sb = new System.Text.StringBuilder();
sb.AppendLine($"pire image sur 4 s : {worst * 1000f:F0} ms ({frames} échantillons)");
// Deuxième fenêtre : tout est calculé, la scène est chaude
float t1 = Time.realtimeSinceStartup; float worst2 = 0f;
while (Time.realtimeSinceStartup - t1 < 3f) { worst2 = Mathf.Max(worst2, Time.unscaledDeltaTime); await Task.Delay(1); }
sb.AppendLine($"pire image ensuite : {worst2 * 1000f:F0} ms");
var playing = Object.FindObjectsByType<AudioSource>().Where(s => s.isPlaying).Select(s => $"{s.name}(vol {s.volume:F2}{(s.loop ? ", boucle" : "")})");
sb.AppendLine("sources actives : " + string.Join(", ", playing));
sb.AppendLine($"volumes : général {AudioListener.volume:F2}, musique {KiriNoShima.Core.GameSettings.MusicVolume:F2}, effets {KiriNoShima.Core.GameSettings.SfxVolume:F2}");

// Surfaces des pas : on place le joueur et on interroge Footsteps.Surface (privée)
var fpc = Object.FindAnyObjectByType<FirstPersonController>();
var steps = fpc.GetComponent<Footsteps>();
var surface = typeof(Footsteps).GetMethod("Surface", BindingFlags.NonPublic | BindingFlags.Instance);
var lib = AudioManager.Instance.Library;
var spots = new (string name, Vector3 p)[] { ("ponton ouest", new Vector3(-36.9f, 0.73f, 0f)), ("herbe", new Vector3(-10f, 3.1f, -2f)),
    ("engawa", new Vector3(0f, 4.6f, 1.9f)), ("tatami", new Vector3(0f, 4.4f, 6.5f)), ("passerelle SE", new Vector3(13.8f, 0.62f, -28.2f)) };
foreach (var (name, p) in spots)
{
    fpc.Teleport(p + Vector3.up * 0.3f, 0f);
    await Task.Delay(150);
    var clips = (AudioClip[])surface.Invoke(steps, new object[] { lib });
    string kind = clips == lib.stepWood ? "bois" : clips == lib.stepGrass ? "herbe" : clips == lib.stepStone ? "pierre" : clips == lib.stepTatami ? "tatami" : "?";
    Physics.Raycast(fpc.transform.position + Vector3.up * 0.2f, Vector3.down, out var hit, 2.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    sb.AppendLine($"{name,-14} → {kind}  (sous les pieds : {hit.collider?.name})");
}
return sb.ToString();
