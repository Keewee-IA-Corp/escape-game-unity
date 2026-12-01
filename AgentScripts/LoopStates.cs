// États de la boucle de jeu pour des captures (Play mode), pilotés pas à pas.
using System.Threading.Tasks;
using KiriNoShima.Core;
using KiriNoShima.Player;
using KiriNoShima.World;
using UnityEngine;

public static class LoopStates
{
    static FirstPersonController P => Object.FindAnyObjectByType<FirstPersonController>();
    static FogController Fog => Object.FindAnyObjectByType<FogController>();

    /// <summary>Place le joueur (x, z au sol), lacet et tangage.</summary>
    public static async Task<string> Place(float x, float z, float yaw, float pitch)
    {
        Physics.Raycast(new Vector3(x, 30f, z), Vector3.down, out var h, 60f);
        P.Teleport(h.point + Vector3.up * 0.05f, yaw, pitch);
        await Task.Delay(400);
        return $"joueur en {h.point}";
    }

    public static async Task<string> Solve(string element, int waitMs)
    {
        var e = (Element)System.Enum.Parse(typeof(Element), element);
        GameManager.Instance.SolveRune(e);
        await Task.Delay(waitMs);
        return $"{e} résolue, palier {Fog.Stage}";
    }

    public static async Task<string> ResetAll()
    {
        foreach (var e in ElementInfo.All) GameManager.Instance.ResetRune(e);
        await Task.Delay(1500);
        return "réinitialisé";
    }

    public static async Task<string> Margin(float delta)
    {
        Fog.DebugAddMargin(delta);
        await Task.Delay(300);
        return $"marge {Fog.Margin:F1}";
    }
}
