// Esprit de Sora (phase 36) : petite fille du pack « Haon SD series » (Misaki, tenue 02) changée en esprit translucide violet.
// unity command script run --file AgentScripts/BuildSora.cs --entry BuildSora.All
// Matériaux KiriNoShima/SoraSpirit créés dans Assets/_Project/Art/Sora/Materials à partir des textures d'origine (non modifiées).
using System.Collections.Generic;
using System.Linq;
using KiriNoShima.Narrative;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class BuildSora
{
    const string Pack = "Assets/Haons SD series Pack";
    const string Prefab = Pack + "/Prefab/CharacterSet/prf_Set Costume02 Misaki.prefab";
    const string IdleFbx = Pack + "/Animation/Common/StandA.FBX";   // pose fixe (phase 37 : plus de main en visière)
    const string Dir = "Assets/_Project/Art/Sora";
    const float Height = 0.3f;   // taille d'un oiseau

    public static string All()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (!scene.path.EndsWith("Island.unity")) scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Island.unity", OpenSceneMode.Single);
        var old = GameObject.Find("Sora_Spirit"); if (old) Object.DestroyImmediate(old);

        var root = new GameObject("Sora_Spirit");
        var dm = Object.FindAnyObjectByType<DialogueManager>();
        if (dm != null) root.transform.SetParent(dm.transform.parent, false);
        root.transform.position = new Vector3(0f, -50f, 0f);   // rangé sous l'île tant qu'il est caché

        // Corps : préfab dépaqueté, étiquettes et objets invisibles retirés
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
        var body = (GameObject)PrefabUtility.InstantiatePrefab(pf, root.transform);
        PrefabUtility.UnpackPrefabInstance(body, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        body.name = "Body";
        foreach (var t in body.GetComponentsInChildren<TextMesh>(true).ToArray()) Object.DestroyImmediate(t.gameObject);
        foreach (var mb in body.GetComponentsInChildren<MonoBehaviour>(true).Where(m => m != null && m.GetType().Name.Contains("Haon")).ToArray()) Object.DestroyImmediate(mb);

        // Matériaux d'esprit
        if (!AssetDatabase.IsValidFolder(Dir + "/Materials")) AssetDatabase.CreateFolder(Dir, "Materials");
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(Dir + "/SoraSpirit.shader");
        var made = new Dictionary<Texture, Material>();
        int hidden = 0;
        foreach (var r in body.GetComponentsInChildren<Renderer>(true))
        {
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            if (r is SkinnedMeshRenderer smr) { smr.updateWhenOffscreen = true; }
            var mats = r.sharedMaterials;
            if (mats.All(m => m == null || m.name.Contains("UnVisible"))) { r.enabled = false; hidden++; continue; }
            for (int i = 0; i < mats.Length; i++)
            {
                var src = mats[i]; if (src == null) continue;
                var tex = MainTex(src);
                if (tex == null) { mats[i] = Spirit(shader, null, "Plain", made); continue; }
                mats[i] = Spirit(shader, tex, tex.name, made);
            }
            r.sharedMaterials = mats;
        }

        // Taille d'un oiseau, pieds à l'origine
        body.transform.localPosition = Vector3.zero; body.transform.localRotation = Quaternion.identity; body.transform.localScale = Vector3.one;
        var b = Bounds(body);
        float s = Height / b.size.y;
        body.transform.localScale = Vector3.one * s;
        b = Bounds(body);
        body.transform.position += new Vector3(root.transform.position.x - b.center.x, root.transform.position.y - b.min.y, root.transform.position.z - b.center.z);

        // Pose : attente debout en boucle
        var anim = body.GetComponentInChildren<Animator>();
        anim.runtimeAnimatorController = Controller();
        anim.applyRootMotion = false; anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        // Paillettes, dispersion, lueur
        var aura = Particles(root.transform, "Aura", world: false);
        var burst = Particles(root.transform, "Burst", world: true);
        var lg = new GameObject("Glow").AddComponent<Light>(); lg.transform.SetParent(root.transform, false);
        lg.transform.localPosition = new Vector3(0f, Height * 0.6f, 0.08f);
        lg.type = LightType.Point; lg.color = new Color(0.74f, 0.52f, 1f); lg.range = 2.2f; lg.intensity = 0.9f; lg.shadows = LightShadows.None;

        var sp = root.AddComponent<SoraSpirit>();
        var so = new SerializedObject(sp);
        so.FindProperty("body").objectReferenceValue = body;
        so.FindProperty("aura").objectReferenceValue = aura;
        so.FindProperty("burst").objectReferenceValue = burst;
        so.FindProperty("glow").objectReferenceValue = lg;
        so.FindProperty("height").floatValue = Height;
        so.FindProperty("face").objectReferenceValue = body.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r => r.name == "Face_BlendShapes");
        so.ApplyModifiedPropertiesWithoutUndo();
        body.SetActive(false); lg.enabled = false;

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return $"Sora : échelle {s:F3}, taille {Height} m, {made.Count} matériaux, {hidden} rendus masqués, parent {(root.transform.parent ? root.transform.parent.name : "racine")}";
    }

    static Texture MainTex(Material m)
    {
        foreach (var p in new[] { "_MainTex", "_BaseMap", "_BaseColorMap", "_MainTexture" })
            if (m.HasProperty(p) && m.GetTexture(p) != null) return m.GetTexture(p);
        return m.mainTexture;
    }

    static Material Spirit(Shader shader, Texture tex, string name, Dictionary<Texture, Material> made)
    {
        var key = tex != null ? tex : Texture2D.whiteTexture;
        if (made.TryGetValue(key, out var m)) return m;
        var path = $"{Dir}/Materials/M_Sora_{name}.mat";
        m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
        m.shader = shader;
        m.SetTexture("_BaseMap", tex);
        bool eye = name.ToLower().Contains("eye");
        m.SetFloat("_Desaturate", eye ? 0.2f : 0.55f);
        m.SetFloat("_Cull", 2f);
        EditorUtility.SetDirty(m);
        made[key] = m;
        return m;
    }

    static RuntimeAnimatorController Controller()
    {
        var path = Dir + "/Sora.controller";
        AssetDatabase.DeleteAsset(path);
        var ac = AnimatorController.CreateAnimatorControllerAtPath(path);
        var clip = AssetDatabase.LoadAllAssetsAtPath(IdleFbx).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview"));
        var st = ac.layers[0].stateMachine.AddState("Stand"); st.motion = clip;
        ac.layers[0].stateMachine.defaultState = st;
        return ac;
    }

    static Bounds Bounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled).ToArray();
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
    }

    static ParticleSystem Particles(Transform parent, string name, bool world)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0f, Height * 0.5f, 0f);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main; main.playOnAwake = false;
        main.simulationSpace = world ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
        var violet = new Color(0.78f, 0.55f, 1f); var pale = new Color(1f, 0.88f, 1f);
        main.startColor = new ParticleSystem.MinMaxGradient(violet, pale);
        var col = ps.colorOverLifetime; col.enabled = true;
        var gr = new Gradient();
        gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                   new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = gr;
        var sh = ps.shape; sh.enabled = true;
        var no = ps.noise; no.enabled = true; no.quality = ParticleSystemNoiseQuality.Low;
        if (world)
        {
            // Dispersion : paillettes qui s'envolent en tourbillonnant
            main.loop = false; main.duration = 1f; main.maxParticles = 220;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.12f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.005f, 0.016f);
            main.gravityModifier = -0.06f;
            var em = ps.emission; em.rateOverTime = 0f;
            sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = Height * 0.32f;
            no.strength = 0.25f; no.frequency = 1.2f;
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.Local;
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f); vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f); vel.orbitalY = new ParticleSystem.MinMaxCurve(1.2f, 2.4f); vel.y = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
            vel.x = new ParticleSystem.MinMaxCurve(0f, 0f); vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
        }
        else
        {
            // Aura : quelques paillettes qui tournent autour d'elle
            main.loop = true; main.maxParticles = 40;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 1.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.01f, 0.04f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.006f, 0.016f);
            var em = ps.emission; em.rateOverTime = 16f;
            sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = Height * 0.45f; sh.radiusThickness = 0.3f;
            no.strength = 0.04f; no.frequency = 1.5f;
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.Local;
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f); vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f); vel.orbitalY = new ParticleSystem.MinMaxCurve(1.0f, 1.8f);
            vel.x = new ParticleSystem.MinMaxCurve(0f, 0f); vel.y = new ParticleSystem.MinMaxCurve(0.02f, 0.06f); vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        }
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Generated/M_SoftDot.mat");
        r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        r.sortingFudge = -10f;
        return ps;
    }
}
