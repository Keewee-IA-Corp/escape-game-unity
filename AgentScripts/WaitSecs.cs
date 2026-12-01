// Attend quelques secondes de jeu (Play mode) sans bloquer l'éditeur.
using System.Threading.Tasks;
float t0 = UnityEngine.Time.realtimeSinceStartup;
while (UnityEngine.Time.realtimeSinceStartup - t0 < 4f) await Task.Delay(100);
return UnityEngine.Time.frameCount;
