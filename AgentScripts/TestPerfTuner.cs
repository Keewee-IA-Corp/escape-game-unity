// Sonde phase 10 : le PerformanceTuner baisse la qualité par paliers quand le jeu est trop lent (cible forcée à 1000 FPS).
using System.Reflection; using KiriNoShima.Core; using UnityEngine; using UnityEngine.Rendering.Universal;
KiriNoShima.UI.MainMenu.DismissForTests();
var t = Object.FindAnyObjectByType<PerformanceTuner>();
if (t == null) return "pas de PerformanceTuner dans la scène";
var a = (UniversalRenderPipelineAsset)QualitySettings.renderPipeline;
string before = $"{a.name} échelle {a.renderScale:F2} ombres {a.shadowDistance:F0}";
typeof(PerformanceTuner).GetField("targetFps", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(t, 1000f);
typeof(PerformanceTuner).GetField("warmup", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(t, 0f);
typeof(PerformanceTuner).GetField("window", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(t, 0.5f);
float e = Time.realtimeSinceStartup + 4.5f; while (Time.realtimeSinceStartup < e) await System.Threading.Tasks.Task.Delay(50);
return $"avant : {before}\naprès : {PerformanceTuner.Status}";
