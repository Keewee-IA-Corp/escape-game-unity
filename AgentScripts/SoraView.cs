// Captures de contrôle de l'esprit de Sora en mode édition : bash AgentScripts/SoraView.sh <suffixe>
using KiriNoShima.Player;
using UnityEngine;
public static class SoraView
{
    static Vector3 saved;
    public static string Create(float fade = 1f)
    {
        Clear();
        var sora = GameObject.Find("Sora_Spirit"); var body = sora.transform.Find("Body").gameObject;
        var p = Object.FindAnyObjectByType<FirstPersonController>().transform;
        var eye = p.position + Vector3.up * 1.62f;
        var pos = eye + p.forward * 0.95f - Vector3.up * 0.27f;
        sora.transform.position = pos; sora.transform.rotation = Quaternion.LookRotation(-new Vector3(p.forward.x, 0, p.forward.z));
        body.SetActive(true);
        Shader.SetGlobalFloat("_SoraFade", fade); Shader.SetGlobalFloat("_SoraPulse", 0f); Shader.SetGlobalFloat("_SoraScale", 0.3f); Shader.SetGlobalVector("_SoraRoot", pos);
        var glow = sora.GetComponentInChildren<Light>(true); glow.enabled = true;
        int d = 100;
        foreach (var (n, off, fov) in new[] { ("SV_Player", Vector3.zero, 60f), ("SV_Close", p.forward * 0.55f + Vector3.up * -0.1f, 40f) })
        {
            var c = new GameObject(n).AddComponent<Camera>(); c.enabled = false; c.depth = d++; c.fieldOfView = fov; c.nearClipPlane = 0.02f;
            c.transform.position = eye + off; c.transform.rotation = Quaternion.LookRotation(pos + Vector3.up * 0.15f - c.transform.position);
        }
        return "ok " + pos;
    }
    public static string Fade50() => Create(0.5f);
    public static string Clear()
    {
        foreach (var n in new[] { "SV_Player", "SV_Close" }) { var g = GameObject.Find(n); if (g) Object.DestroyImmediate(g); }
        var sora = GameObject.Find("Sora_Spirit");
        if (sora) { sora.transform.position = new Vector3(0, -50, 0); var b = sora.transform.Find("Body"); if (b) b.gameObject.SetActive(false); var l = sora.GetComponentInChildren<Light>(true); if (l) l.enabled = false; }
        return "ok";
    }
}
