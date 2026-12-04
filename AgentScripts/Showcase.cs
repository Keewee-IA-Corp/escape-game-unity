// Mises en scène Play mode pour les captures (avec AgentScripts/ViewCam.cs) :
//   Foxes()        : les 4 runes éveillées, les 4 renards-esprits alignés dans la prairie, figés
//   Comet(élément, secondes) : rune réveillée, temps figé quand la comète est en vol depuis « secondes »
//   Ground(niveau) : brume au sol forcée (1 départ, 0,5 après une rune, 0)
//   Release()      : temps normal
// Ex. : unity command script run --file AgentScripts/Showcase.cs --entry Showcase.Foxes --timeout 60
using System.Linq;
using System.Threading.Tasks;
using KiriNoShima.Core;
using KiriNoShima.Player;
using KiriNoShima.World;
using UnityEngine;

public static class Showcase
{
    static void PlayerAway(Vector3 p, float yaw)
    {
        KiriNoShima.UI.MainMenu.DismissForTests();
        Object.FindAnyObjectByType<FirstPersonController>().Teleport(p, yaw, 0f);
    }

    public static async Task<string> Foxes()
    {
        Time.timeScale = 1f;
        PlayerAway(new Vector3(0f, 4.2f, 1.2f), 180f);
        var gm = GameManager.Instance;
        var sp = Object.FindAnyObjectByType<SpiritFoxSpawner>();
        foreach (var e in ElementInfo.All) gm.SolveRune(e);
        await Task.Delay(4500);
        var order = new[] { Element.Water, Element.Wind, Element.Fire, Element.Earth };
        for (int i = 0; i < order.Length; i++)
        {
            var fox = sp.Fox(order[i]);
            var fc = fox.GetComponent<FoxController>();
            fox.GetComponentInChildren<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
            fc.DebugTeleport(new Vector3(1.2f + i * 1.9f, 0f, -7.5f));
            fc.DebugHold(150f + i * 12f);
        }
        await Task.Delay(1800);
        Time.timeScale = 0f;
        return "4 renards alignés, figés";
    }

    public static async Task<string> Comet(string element, float seconds)
    {
        Time.timeScale = 1f;
        PlayerAway(new Vector3(-20f, 4.2f, -6f), 90f);
        var gm = GameManager.Instance;
        var e = (Element)System.Enum.Parse(typeof(Element), element);
        foreach (var x in ElementInfo.All) gm.ResetRune(x);
        await Task.Delay(300);
        var stone = Object.FindObjectsByType<RuneStone>(FindObjectsInactive.Include).First(r => r.Element == e);
        gm.SolveRune(e);
        float t0 = -1f;
        for (int i = 0; i < 400; i++)
        {
            if (stone.CometFlying && t0 < 0f) t0 = Time.time;
            if (t0 >= 0f && Time.time - t0 >= seconds) break;
            await Task.Delay(10);
        }
        Time.timeScale = 0f;
        return $"comète {e} en {stone.CometPosition}, en vol={stone.CometFlying}";
    }

    public static string Ground(float level)
    {
        Object.FindAnyObjectByType<FogController>().DebugSetGround(level);
        return "brume au sol " + level;
    }

    public static string Release() { Time.timeScale = 1f; return "ok"; }
}
