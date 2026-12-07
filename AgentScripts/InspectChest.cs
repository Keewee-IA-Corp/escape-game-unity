using UnityEditor; using UnityEngine; using System.Linq;
public static class InspectChest {
  const string P="Assets/Animated PBR Chest Demo/Fbx/Animated PBR Chest _Wood_Demo.fbx";
  public static string Fix() { var mi=(ModelImporter)AssetImporter.GetAtPath(P); mi.optimizeGameObjects=false; mi.SaveAndReimport(); return "ok"; }
  public static string Run() {
    var m=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(P));
    PrefabUtility.UnpackPrefabInstance(m, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
    foreach (var an in m.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(an);
    var smr=m.GetComponentInChildren<SkinnedMeshRenderer>(); var s="bones="+smr.bones.Length;
    var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animated PBR Chest Demo/Animation/Animated PBR Chest _Opening_UnCommon.anim");
    foreach (var t in new[]{0f,0.2f,0.4f,0.6f,0.8f,1f}) { clip.SampleAnimation(m,t*clip.length); var bm=new Mesh(); smr.BakeMesh(bm,true); var cap=m.transform.Find("Armature/Root/Base.001/Base.002/Cap"); var root=m.transform.Find("Armature/Root"); s+=$"\n t{t}: b={bm.bounds.size:F2} c={bm.bounds.center:F2} cap={(cap?cap.localEulerAngles.ToString("F0"):"?")} rootS={(root?root.localScale.ToString("F2"):"?")}"; }
    Object.DestroyImmediate(m); return s;
  }
}
