// Caméra de contrôle devant un objet (face +Z) : LanternView.Front(chemin, distance, hauteur, angle°, cibleY).
// Usage : unity command script run --file AgentScripts/LanternView.cs --entry LanternView.Front --args '["Island_Blockout/Runes/Rune_Water",3,1.6,25,1.3]'
// puis capture game_view --source camera --camera Probe_View ; ViewCam.Clear() ensuite.
using UnityEngine;
public static class LanternView
{
    public static string Front(string path, float dist, float height, float angle, float targetY)
    {
        var t = GameObject.Find(path)?.transform; if (t == null) return "introuvable";
        var dir = Quaternion.AngleAxis(angle, Vector3.up) * t.forward; dir.y = 0; dir.Normalize();
        var target = t.position + Vector3.up * targetY;
        var pos = t.position + dir * dist + Vector3.up * height;
        return ViewCam.At(pos.x, pos.y, pos.z, target.x, target.y, target.z, 40f);
    }
}
