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
    public static Task<string> Place(float x, float z, float yaw, float pitch) => PlaceFrom(x, z, yaw, pitch, 30f);

    /// <summary>Comme Place, mais le sol est cherché sous « startY » (évite de se poser sur un toit).</summary>
    public static async Task<string> PlaceFrom(float x, float z, float yaw, float pitch, float startY)
    {
        Physics.Raycast(new Vector3(x, startY, z), Vector3.down, out var h, 60f);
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

    /// <summary>Fait sonner un carillon (0 rouge, 1 bleu, 2 or) pour une capture.</summary>
    public static async Task<string> Ring(int index)
    {
        foreach (var c in Object.FindObjectsByType<KiriNoShima.Puzzles.WindChime>(FindObjectsInactive.Include))
            if (c.Index == index) c.Ring(strong: true);
        await Task.Delay(250);
        return "carillon " + index;
    }

    /// <summary>Examine un objet des Interactables (rouleau, plaque, estampe) pour une capture.</summary>
    public static async Task<string> Inspect(string name)
    {
        var t = GameObject.Find("Interactables/" + name).GetComponent<KiriNoShima.Interaction.InspectableObject>();
        Object.FindAnyObjectByType<KiriNoShima.Interaction.InspectionController>().Begin(t);
        await Task.Delay(800);
        return "examen " + name;
    }

    public static async Task<string> EndInspect()
    {
        Object.FindAnyObjectByType<KiriNoShima.Interaction.InspectionController>().ForceEnd();
        await Task.Delay(200);
        return "fin examen";
    }

    public static async Task<string> OpenHouse()
    {
        foreach (var e in ElementInfo.All) GameManager.Instance.SolveRune(e);
        await Task.Delay(8000);
        Object.FindAnyObjectByType<MainDoor>().SetOpen(true, instant: true);
        return "porte ouverte";
    }

    public static async Task<string> OpenAltar()
    {
        Object.FindAnyObjectByType<KiriNoShima.Puzzles.FinalAltarPuzzle>().DebugSolve();
        await Task.Delay(3600);
        return "coffret ouvert";
    }

    public static async Task<string> Summon(int waitMs)
    {
        Object.FindAnyObjectByType<BoatSummoner>().DebugSummon();
        await Task.Delay(waitMs);
        return "barque appelée";
    }

    public static async Task<string> Board(int waitMs)
    {
        Object.FindAnyObjectByType<BoatSummoner>().Interact(null);
        await Task.Delay(waitMs);
        return "à bord";
    }
}
