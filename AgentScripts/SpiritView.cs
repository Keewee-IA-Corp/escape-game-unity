// Mise en scène Play mode des renards-esprits, pour les captures (avec AgentScripts/FoxCam.cs).
//   Still(nom, x, z)  : joueur loin, renard placé, attend qu'il soit à l'arrêt (debout ou assis), puis fige le temps
//   Glow(nom, v)      : lueur forcée (1 allumée, 0 éteinte, -1 = suit la rune)
//   Walk(nom, secondes) : temps normal, promenade forcée, rend la main après le délai (le renard marche)
//   Release()         : temps normal
// Ex. : unity command script run --file AgentScripts/SpiritView.cs --entry SpiritView.Still --args '["Fox_Water", -18, 8]'
using System.Threading.Tasks;
using KiriNoShima.Player;
using KiriNoShima.World;
using UnityEngine;

public static class SpiritView
{
    static FoxController Fox(string name) => GameObject.Find(name).GetComponent<FoxController>();

    static void PlayerAway()
    {
        KiriNoShima.UI.MainMenu.DismissForTests();
        Object.FindAnyObjectByType<FirstPersonController>().Teleport(new Vector3(0f, 4.2f, 1.2f), 180f, 0f);
    }

    public static async Task<string> Still(string name, float x, float z)
    {
        Time.timeScale = 1f;
        PlayerAway();
        var fox = Fox(name);
        // le joueur est loin : sans ça l'animateur ne met plus la pose à jour (culling) et les captures diffèrent
        fox.GetComponentInChildren<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
        fox.DebugTeleport(new Vector3(x, 0f, z));
        await Task.Delay(300);
        for (int i = 0; i < 120; i++)
        {
            if (fox.Current == FoxController.Mode.Idle || fox.Current == FoxController.Mode.Sitting) break;
            await Task.Delay(250);
        }
        await Task.Delay(1500);   // fondu d'animation terminé
        Time.timeScale = 0f;
        return $"{name} {fox.Current} en {fox.transform.position}, figé";
    }

    /// <summary>Renard immobile, debout, au point (x, z), tourné vers yaw ; le temps continue (animation de repos).</summary>
    public static async Task<string> Hold(string name, float x, float z, float yaw)
    {
        Time.timeScale = 1f;
        PlayerAway();
        var fox = Fox(name);
        fox.GetComponentInChildren<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
        fox.DebugTeleport(new Vector3(x, 0f, z));
        fox.DebugHold(yaw);
        await Task.Delay(1200);
        return $"{name} immobile en {fox.transform.position}";
    }

    public static string Freeze(bool on) { Time.timeScale = on ? 0f : 1f; return "figé " + on; }

    public static string Glow(string name, float v)
    {
        GameObject.Find(name).GetComponent<SpiritFox>().DebugSetGlow(v < 0f ? (float?)null : v);
        return "lueur " + v;
    }

    public static async Task<string> Walk(string name, float seconds)
    {
        Time.timeScale = 1f;
        PlayerAway();
        var fox = Fox(name);
        fox.GetComponentInChildren<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
        fox.DebugTeleport(fox.transform.position, strollNow: true);
        await Task.Delay((int)(seconds * 1000));
        return $"{name} {fox.Current} en {fox.transform.position}, cible {fox.Target}";
    }

    /// <summary>Herbe et fleurs du terrain affichées ou non (Play mode seulement : vue « studio » des queues).</summary>
    public static string Grass(bool on) { Terrain.activeTerrain.drawTreesAndFoliage = on; return "herbe " + on; }

    public static string Release() { Time.timeScale = 1f; Terrain.activeTerrain.drawTreesAndFoliage = true; return "ok"; }
}
