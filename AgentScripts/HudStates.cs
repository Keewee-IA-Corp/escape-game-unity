// Place le joueur dans des états précis pour des captures de l'interface (Play mode).
using KiriNoShima.Core; using KiriNoShima.Player; using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
public static class HudStates
{
    static FirstPersonController P => Object.FindAnyObjectByType<FirstPersonController>();
    public static string Door()
    {
        GamePause.Set(false);
        var d = GameObject.Find("Markers/House_Door").transform.position;
        P.Teleport(d + new Vector3(0.6f, 0.05f, -1.2f), -10f, 4f);
        return "door";
    }
    public static string Spawn()
    {
        var s = GameObject.Find("Markers/PlayerSpawn").transform;
        P.Teleport(s.position + Vector3.up * 0.05f, s.eulerAngles.y, 3f);
        return "spawn";
    }
    public static async System.Threading.Tasks.Task<string> Inspect(string name, float back, float yaw, float pitch)
    {
        var t = GameObject.Find("Interactables/" + name).transform;
        var dir = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
        var pos = t.position - dir * back; pos.y = t.position.y + 1.62f - 1.62f;
        P.Teleport(new Vector3(pos.x, Physics.Raycast(pos + Vector3.up * 3f, Vector3.down, out var h, 10f) ? h.point.y + 0.02f : pos.y, pos.z), yaw, pitch);
        await System.Threading.Tasks.Task.Delay(100);
        var i = Object.FindAnyObjectByType<PlayerInteractor>();
        string prompt = i.PromptText;
        if (i.Current != null) i.Current.Interact(i);
        await System.Threading.Tasks.Task.Delay(700);
        return "prompt=" + prompt;
    }
    public static string Pause() { GamePause.Set(true); return "paused"; }
    public static string Resume() { Object.FindAnyObjectByType<KiriNoShima.Interaction.InspectionController>().ForceEnd(); GamePause.Set(false); return "resumed"; }
}
