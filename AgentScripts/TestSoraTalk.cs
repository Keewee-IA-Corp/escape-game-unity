// Sonde Play mode (phase 37) : pose fixe de Sora, bouche et gestes quand elle parle. bash AgentScripts/RunSome.sh TestSoraTalk
// Captures : Screenshots/sora_talk_*.png (corps entier au repos, puis en parlant ; gros plans du visage).
using System.Collections.Generic;
using System.Linq;
using KiriNoShima.Narrative;
using UnityEngine;
var log = new List<string>();
async System.Threading.Tasks.Task Pause(float s) { float e = Time.realtimeSinceStartup + s; while (Time.realtimeSinceStartup < e) await System.Threading.Tasks.Task.Delay(20); }
GameObject cam = null;
try
{
    KiriNoShima.UI.MainMenu.DismissForTests(); await Pause(1.5f);
    var sora = SoraSpirit.Instance;
    sora.StartCoroutine(sora.Appear()); await Pause(2.2f);
    var face = sora.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == "Face_BlendShapes");
    var head = sora.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Head);
    cam = new GameObject("TalkCam"); var c = cam.AddComponent<Camera>(); c.depth = 50; c.nearClipPlane = 0.01f;
    void Frame(float dist, float fov, float up) { var p = sora.transform.position + Vector3.up * up; cam.transform.position = p + sora.transform.forward * dist; cam.transform.rotation = Quaternion.LookRotation(p - cam.transform.position); c.fieldOfView = fov; }
    cam.transform.SetParent(null);
    Frame(0.75f, 30f, 0.15f); await Pause(0.5f); ScreenCapture.CaptureScreenshot("Screenshots/sora_talk_rest.png"); await Pause(0.4f);
    var anim = sora.GetComponentInChildren<Animator>();
    log.Add($"pose : {anim.GetCurrentAnimatorClipInfo(0).FirstOrDefault().clip?.name}");
    sora.ForceTalk = true;
    var ws = new List<float>(); var arms = new List<float>(); var la = anim.GetBoneTransform(HumanBodyBones.LeftUpperArm);
    for (int i = 0; i < 40; i++) { Frame(0.75f, 30f, 0.15f); ws.Add(face.GetBlendShapeWeight(face.sharedMesh.GetBlendShapeIndex("Expression.Fsup"))); arms.Add(la.position.y - sora.transform.position.y); await Pause(0.05f); }
    log.Add($"bouche (Fsup) en parlant : min {ws.Min():F0} max {ws.Max():F0}, moyenne {ws.Average():F0} ; hauteur du bras gauche {arms.Min():F3}…{arms.Max():F3} m");
    for (int k = 0; k < 3; k++) { Frame(0.75f, 30f, 0.15f); await Pause(0.33f); ScreenCapture.CaptureScreenshot($"Screenshots/sora_talk_body{k}.png"); }
    for (int k = 0; k < 3; k++) { var hp = head.position + Vector3.up * 0.02f; cam.transform.position = hp + sora.transform.forward * 0.22f; cam.transform.rotation = Quaternion.LookRotation(hp - cam.transform.position); c.fieldOfView = 30; await Pause(0.27f); ScreenCapture.CaptureScreenshot($"Screenshots/sora_talk_face{k}.png"); }
    sora.ForceTalk = false;
}
catch (System.Exception ex) { log.Add("✗ " + ex.Message + " " + ex.StackTrace?.Split((char)10).FirstOrDefault()); }
finally { if (cam) Object.Destroy(cam); }
return string.Join(System.Environment.NewLine, log);
