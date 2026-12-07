// Sonde Play mode : l'ours ronfle avec le son enregistré. bash AgentScripts/RunSome.sh TestBearSnore
using System.Linq;
using KiriNoShima.World;
using UnityEngine;
async System.Threading.Tasks.Task Pause(float s) { float e = Time.realtimeSinceStartup + s; while (Time.realtimeSinceStartup < e) await System.Threading.Tasks.Task.Delay(30); }
KiriNoShima.UI.MainMenu.DismissForTests();
await Pause(2f);
var bear = Object.FindAnyObjectByType<BearController>();
var src = bear.GetComponentsInChildren<AudioSource>().FirstOrDefault(a => a.name == "Snore");
float t0 = src.time; await Pause(1f);
return $"ours : clip={src.clip?.name}, {src.clip?.length:F1} s, joue={src.isPlaying}, boucle={src.loop}, avance={src.time - t0:F2} s, volume={src.volume}";
