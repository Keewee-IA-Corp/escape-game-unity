// Les renards de l'île (package « Toon Fox », Pxltiger, Asset Store) :
// - Kitsune, le renard ordinaire, animal d'ambiance ;
// - les renards-esprits des runes (kitsune à trois queues, pelage et yeux de la couleur de l'élément, lueur liée à la rune).
//   Un par rune : Eau bleu, Vent vert émeraude, Feu rouge vif, Terre sable doré. Invisibles au départ, ils apparaissent
//   près de leur pierre runique quand la rune s'éveille (World/SpiritFoxSpawner).
// Chaque renard : modèle mis à l'échelle (~1,4 m du museau au bout de la queue), matériau URP, contrôleur d'animation
// (créés par AgentScripts/ImportFox.cs), promenade au hasard (World/FoxController). Pas de collision.
// Renard-esprit en plus (World/SpiritFox) : maillage à trois queues généré, textures recolorées (couleur + émission),
// petite lumière, traînées spectrales et étincelles.
// Usage : unity command script run --file AgentScripts/BuildFox.cs --entry BuildFox.All
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KiriNoShima.Core;
using KiriNoShima.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class BuildFox
{
    const string Model = "Assets/Fox/FBXs/Fox.fbx";
    const string Gen = "Assets/_Project/Art/Generated/Fox";
    const string SrcAlbedo = "Assets/Fox/Textures/T_Fox_BC.png";
    const float TargetLength = 1.4f;
    // Vitesses des clips d'origine à l'échelle 1 (AnimationClip.averageSpeed de Fox_Walk / Fox_Run)
    const float ClipWalk = 1.11f, ClipRun = 3.55f;
    // Éventail des queues ajoutées : (lacet °, relevée °, phase du balancement)
    static readonly (float yaw, float pitch, float phase)[] ExtraTails = { (-42f, 14f, 1.3f), (42f, 14f, 2.6f) };
    // Iris dans la texture (centre et rayon en UV, mesurés sur T_Fox_BC)
    static readonly Vector2 IrisUV = new Vector2(0.704f, 0.231f);
    const float IrisR = 0.042f;
    /// <summary>Seuil doux (smoothstep GLSL) ; Mathf.SmoothStep est une interpolation, pas un seuil.</summary>
    static float Smooth(float e0, float e1, float x) { float t = Mathf.Clamp01((x - e0) / (e1 - e0)); return t * t * (3f - 2f * t); }

    /// <summary>Couleur de chaque renard-esprit, saturation et luminosité du pelage recoloré.</summary>
    static (Color color, float sat, float val) Palette(Element e) => e switch
    {
        Element.Water => (new Color(0.3f, 0.65f, 1f), 1f, 0f),
        Element.Wind => (new Color(0.04f, 0.78f, 0.38f), 1.15f, -0.05f),  // vert émeraude (profond : la lueur l'éclaircit)
        Element.Fire => (new Color(1f, 0.1f, 0.06f), 1.1f, 0.04f),        // rouge vif
        _ => (new Color(0.92f, 0.68f, 0.3f), 0.78f, 0.03f),                // Terre : sable doré, un peu moins saturé
    };

    public static string All()
    {
        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Island.unity", OpenSceneMode.Single);
        foreach (var n in new[] { "Fox", "Fox_Water", "SpiritFoxes" }) { var old = GameObject.Find(n); if (old) Object.DestroyImmediate(old); }
        var log = new List<string>();

        // Renard ordinaire : prairie sud-ouest, entre la lanterne moussue et le ponton ouest
        var fox = CreateFox("Fox", new Vector3(-12f, 0f, -6f), 60f, AssetDatabase.LoadAssetAtPath<Material>(Gen + "/M_Fox.mat"), out float scale);
        log.Add($"renard en {fox.transform.position}, échelle {scale:F3}");

        // Renards-esprits : un par rune, posés près de la pierre runique, désactivés jusqu'à l'éveil de la rune
        var holder = new GameObject("SpiritFoxes");
        var spawner = holder.AddComponent<SpiritFoxSpawner>();
        var terrain = Object.FindAnyObjectByType<Terrain>();
        var list = new List<SpiritFox>();
        foreach (var e in new[] { Element.Water, Element.Fire, Element.Wind, Element.Earth })
        {
            var rune = GameObject.Find("Island_Blockout/Runes/Rune_" + e).transform.position;
            var p = SpawnNear(terrain, rune);
            // tourné vers l'intérieur de l'île, dos à la pierre
            var d = p - rune; d.y = 0f;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            var go = CreateSpiritFox(e, p, yaw);
            go.transform.SetParent(holder.transform, true);
            go.SetActive(false);
            list.Add(go.GetComponent<SpiritFox>());
            log.Add($"renard {e} en {go.transform.position} ({Vector3.Distance(go.transform.position, rune):F1} m de la rune)");
        }
        var sso = new SerializedObject(spawner);
        var fp = sso.FindProperty("foxes"); fp.arraySize = list.Count;
        for (int i = 0; i < list.Count; i++) fp.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
        sso.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return string.Join(" ; ", log);
    }

    // ================================================================= renard commun

    static GameObject CreateFox(string name, Vector3 spawn, float yaw, Material mat, out float scale)
    {
        var terrain = Object.FindAnyObjectByType<Terrain>();
        var start = ClearSpawn(terrain, spawn);
        var root = new GameObject(name);
        root.transform.SetPositionAndRotation(G(terrain, start), Quaternion.identity);

        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Model), root.transform);
        PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        model.name = "Model";
        model.transform.localPosition = Vector3.zero; model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one;

        var smr = model.GetComponentInChildren<SkinnedMeshRenderer>();
        smr.sharedMaterials = Enumerable.Repeat(mat, smr.sharedMaterials.Length).ToArray();
        smr.shadowCastingMode = ShadowCastingMode.On;
        smr.updateWhenOffscreen = false;
        smr.lightProbeUsage = LightProbeUsage.BlendProbes;

        // Échelle : longueur horizontale du modèle au repos (rotation nulle) → TargetLength
        var b = smr.bounds;
        scale = TargetLength / Mathf.Max(b.size.x, b.size.z);
        model.transform.localScale = Vector3.one * scale;
        root.transform.rotation = Quaternion.Euler(0, yaw, 0);

        var anim = model.GetComponentInChildren<Animator>();
        if (anim == null) anim = model.AddComponent<Animator>();
        anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Gen + "/AC_Fox.controller");
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

        var fc = root.AddComponent<FoxController>();
        var so = new SerializedObject(fc);
        so.FindProperty("animator").objectReferenceValue = anim;
        so.FindProperty("walkSpeed").floatValue = ClipWalk * scale;
        so.FindProperty("runSpeed").floatValue = ClipRun * scale;
        so.FindProperty("areaCenter").vector3Value = Vector3.zero;
        so.FindProperty("areaRadii").vector2Value = new Vector2(28.5f, 18.5f);   // jusqu'au palier des escaliers et à la plage (le sol au sec fait le reste)
        // Zones interdites : la maison (et sa véranda), la grotte de la Terre et son entrée (le terrain y passe au-dessus
        // du sol réel). Les flancs de la colline sont exclus par la pente ; le renard peut prendre les escaliers.
        var zones = new[]
        {
            new Bounds(new Vector3(0f, 0f, 6f), new Vector3(9f + 2.4f, 20f, 7f + 2.4f)),
            new Bounds(new Vector3(20.5f, 0f, -0.75f), new Vector3(7.4f, 40f, 10.5f)),
        };
        var arr = so.FindProperty("forbidden"); arr.arraySize = zones.Length;
        for (int i = 0; i < zones.Length; i++) arr.GetArrayElementAtIndex(i).boundsValue = zones[i];
        so.ApplyModifiedPropertiesWithoutUndo();
        return root;
    }

    static Vector3 G(Terrain t, Vector3 p) => new Vector3(p.x, t.SampleHeight(p) + t.transform.position.y, p.z);

    /// <summary>Point de départ hors des lupins (le renard y disparaîtrait) : le point libre le plus proche.</summary>
    static Vector3 ClearSpawn(Terrain terrain, Vector3 spawn)
    {
        var td = terrain.terrainData; var tp = terrain.transform.position;
        var lupins = Enumerable.Range(0, td.detailPrototypes.Length)
            .Where(i => td.detailPrototypes[i].prototype != null && td.detailPrototypes[i].prototype.name.Contains("Lupin"))
            .Select(i => td.GetDetailLayer(0, 0, td.detailWidth, td.detailHeight, i)).ToArray();
        bool Clear(Vector3 p)
        {
            int cx = Mathf.FloorToInt((p.x - tp.x) / td.size.x * td.detailWidth), cz = Mathf.FloorToInt((p.z - tp.z) / td.size.z * td.detailHeight);
            for (int z = cz - 2; z <= cz + 2; z++) for (int x = cx - 2; x <= cx + 2; x++)
                if (lupins.Any(l => l[z, x] > 0)) return false;
            return G(terrain, p).y > 0.4f;
        }
        for (float r = 0f; r < 10f; r += 0.5f)
            for (int a = 0; a < 360; a += 30) { var c = spawn + Quaternion.Euler(0, a, 0) * Vector3.forward * r; if (Clear(c)) return c; }
        return spawn;
    }

    /// <summary>
    /// Point d'apparition près d'une pierre runique : au moins 2 m de la pierre, dans la zone de promenade, au sec,
    /// sur un sol peu pentu, hors lupins, maison et grotte, sans obstacle. Le plus proche de la pierre.
    /// </summary>
    static Vector3 SpawnNear(Terrain terrain, Vector3 rune)
    {
        var td = terrain.terrainData; var tp = terrain.transform.position;
        var lupins = Enumerable.Range(0, td.detailPrototypes.Length)
            .Where(i => td.detailPrototypes[i].prototype != null && td.detailPrototypes[i].prototype.name.Contains("Lupin"))
            .Select(i => td.GetDetailLayer(0, 0, td.detailWidth, td.detailHeight, i)).ToArray();
        var forbidden = new[] { new Bounds(new Vector3(0f, 0f, 6f), new Vector3(11.4f, 20f, 9.4f)), new Bounds(new Vector3(20.5f, 0f, -0.75f), new Vector3(7.4f, 40f, 10.5f)) };
        // Jamais sur un chemin de pierres : le renard endormi y barrerait le passage (TestPath)
        var pathStones = GameObject.Find("Island_Blockout/Path").GetComponentsInChildren<Transform>().Skip(1).Select(t => new Vector2(t.position.x, t.position.z)).ToArray();
        bool Ok(Vector3 p)
        {
            if ((p.x * p.x) / (27.5f * 27.5f) + (p.z * p.z) / (18f * 18f) > 1f) return false;
            if (pathStones.Any(q => (q - new Vector2(p.x, p.z)).sqrMagnitude < 2.2f * 2.2f)) return false;
            foreach (var f in forbidden) if (p.x > f.min.x - 1f && p.x < f.max.x + 1f && p.z > f.min.z - 1f && p.z < f.max.z + 1f) return false;
            var g = G(terrain, p);
            if (g.y < 0.5f) return false;
            var n = td.GetInterpolatedNormal((p.x - tp.x) / td.size.x, (p.z - tp.z) / td.size.z);
            if (Vector3.Angle(n, Vector3.up) > 22f) return false;
            int cx = Mathf.FloorToInt((p.x - tp.x) / td.size.x * td.detailWidth), cz = Mathf.FloorToInt((p.z - tp.z) / td.size.z * td.detailHeight);
            for (int z = cz - 2; z <= cz + 2; z++) for (int x = cx - 2; x <= cx + 2; x++)
                if (lupins.Any(l => l[z, x] > 0)) return false;
            // place libre pour le corps (rayon 0,6 m)
            return !Physics.CheckCapsule(g + Vector3.up * 0.7f, g + Vector3.up * 1.2f, 0.6f, ~0, QueryTriggerInteraction.Ignore);
        }
        // De la place autour : le renard doit pouvoir partir en promenade (pas un recoin entre rochers).
        // Nombre de directions (sur 12) libres sur 3 m : sol praticable tout du long et aucun obstacle.
        int Open(Vector3 p, float reach)
        {
            int open = 0;
            var g0 = G(terrain, p);
            for (int a = 0; a < 360; a += 30)
            {
                var d = Quaternion.Euler(0, a, 0) * Vector3.forward;
                bool ok = true;
                for (float t = 0.5f; t <= reach && ok; t += 0.5f)
                {
                    var q = p + d * t;
                    if ((q.x * q.x) / (28f * 28f) + (q.z * q.z) / (18.5f * 18.5f) > 1f) ok = false;
                    else if (G(terrain, q).y < 0.3f) ok = false;
                    else if (Vector3.Angle(td.GetInterpolatedNormal((q.x - tp.x) / td.size.x, (q.z - tp.z) / td.size.z), Vector3.up) > 30f) ok = false;
                }
                if (ok && Physics.CapsuleCast(g0 + Vector3.up * 0.35f, g0 + Vector3.up * 0.6f, 0.22f, d, reach, ~0, QueryTriggerInteraction.Ignore)) ok = false;
                if (ok) open++;
            }
            return open;
        }

        // de préférence côté intérieur de l'île
        var inward = -rune; inward.y = 0f; inward.Normalize();
        // Passes : place dégagée (4 directions sur 12) jusqu'à 6 m, puis un passage (2 directions : palier des
        // escaliers du Vent) jusqu'à 6 m, enfin place dégagée jusqu'à 14 m.
        foreach (var (rMax, need) in new[] { (6f, 4), (6f, 2), (14f, 4) })
        for (float r = 2f; r < rMax; r += 0.5f)
        {
            Vector3 best = Vector3.zero; float bestDot = -2f;
            for (int a = 0; a < 360; a += 15)
            {
                var dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
                var c = new Vector3(rune.x, 0f, rune.z) + dir * r;
                if (!Ok(c) || Open(c, 3f) < need) continue;
                float dot = Vector3.Dot(dir, inward);
                if (dot > bestDot) { bestDot = dot; best = c; }
            }
            if (bestDot > -2f) return best;
        }
        Debug.LogWarning("[BuildFox] pas de point d'apparition libre près de " + rune);
        return rune * 0.9f;
    }

    // ================================================================= renard-esprit

    static GameObject CreateSpiritFox(Element e, Vector3 spawn, float yaw)
    {
        var mat = SpiritMaterial(e);
        var root = CreateFox("Fox_" + e, spawn, yaw, mat, out _);
        var smr = root.GetComponentInChildren<SkinnedMeshRenderer>();
        var color = Palette(e).color;

        // --- trois queues : nouveau maillage + chaînes d'os copiées
        var tail = Enumerable.Range(1, 6).Select(i => smr.bones.First(b => b.name == "Fox_Tail" + i)).ToArray();
        var mesh = ThreeTailMesh(smr);
        var bones = smr.bones.ToList();
        var extra = new List<(Transform[] chain, float yaw, float pitch, float phase)>();
        for (int k = 0; k < ExtraTails.Length; k++)
        {
            var chain = new Transform[tail.Length];
            var parent = tail[0].parent;
            for (int i = 0; i < tail.Length; i++)
            {
                var t = new GameObject($"{tail[i].name}_{(char)('B' + k)}").transform;
                t.SetParent(i == 0 ? parent : chain[i - 1], false);
                t.localPosition = tail[i].localPosition; t.localRotation = tail[i].localRotation; t.localScale = tail[i].localScale;
                chain[i] = t;
            }
            bones.AddRange(chain);
            extra.Add((chain, ExtraTails[k].yaw, ExtraTails[k].pitch, ExtraTails[k].phase));
        }
        smr.sharedMesh = mesh;
        smr.bones = bones.ToArray();
        var lb = smr.localBounds; lb.Expand(lb.size.magnitude * 0.4f); smr.localBounds = lb;

        // --- lumière : petit halo de la couleur de l'élément, sans ombre
        var lightGo = new GameObject("Glow"); lightGo.transform.SetParent(root.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 1.0f, 0f);   // au-dessus : éclaire le sol sans brûler le dos
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Point; light.color = color; light.range = 3.5f; light.intensity = 1.0f;
        light.shadows = LightShadows.None; light.renderMode = LightRenderMode.Auto;

        // --- traînées spectrales : une le long du corps (bassin), une au bout de chaque queue
        var trailMat = TrailMaterial();
        var trails = new List<TrailRenderer>
        {
            Trail("Trail_Body", root.transform, new Vector3(0f, 0.38f, -0.15f), trailMat, 0.42f, 2.2f)
        };
        trails.Add(Trail("Trail_Tip_A", tail[5], Vector3.zero, trailMat, 0.11f, 1.4f));
        foreach (var x in extra) trails.Add(Trail("Trail_Tip_" + x.chain[0].name.Last(), x.chain[5], Vector3.zero, trailMat, 0.11f, 1.4f));

        // --- étincelles : surtout quand il avance (par mètre parcouru), quelques-unes à l'arrêt
        var sparks = Sparks(root.transform, color);

        // --- composant
        var sf = root.AddComponent<SpiritFox>();
        var so = new SerializedObject(sf);
        so.FindProperty("element").enumValueIndex = (int)e;
        so.FindProperty("color").colorValue = color;
        so.FindProperty("body").objectReferenceValue = smr;
        var tp = so.FindProperty("tail"); tp.arraySize = tail.Length;
        for (int i = 0; i < tail.Length; i++) tp.GetArrayElementAtIndex(i).objectReferenceValue = tail[i];
        var ep = so.FindProperty("extraTails"); ep.arraySize = extra.Count;
        for (int k = 0; k < extra.Count; k++)
        {
            var el = ep.GetArrayElementAtIndex(k);
            var bp = el.FindPropertyRelative("bones"); bp.arraySize = extra[k].chain.Length;
            for (int i = 0; i < extra[k].chain.Length; i++) bp.GetArrayElementAtIndex(i).objectReferenceValue = extra[k].chain[i];
            el.FindPropertyRelative("yaw").floatValue = extra[k].yaw;
            el.FindPropertyRelative("pitch").floatValue = extra[k].pitch;
            el.FindPropertyRelative("phase").floatValue = extra[k].phase;
        }
        so.FindProperty("glowLight").objectReferenceValue = light;
        var trp = so.FindProperty("trails"); trp.arraySize = trails.Count;
        for (int i = 0; i < trails.Count; i++) trp.GetArrayElementAtIndex(i).objectReferenceValue = trails[i];
        so.FindProperty("sparks").objectReferenceValue = sparks;
        so.ApplyModifiedPropertiesWithoutUndo();
        return root;
    }

    // ----------------------------------------------------------------- maillage à trois queues

    /// <summary>
    /// Copie les triangles de la queue (portés surtout par Fox_Tail1..6) deux fois ; chaque copie est attachée à sa propre
    /// chaîne d'os (indices ajoutés après ceux d'origine, mêmes bindposes que la queue d'origine). Les poids sur le bassin
    /// sont gardés : la base des nouvelles queues reste soudée au corps.
    /// </summary>
    static Mesh ThreeTailMesh(SkinnedMeshRenderer smr)
    {
        string path = Gen + "/Fox_3Tails.asset";
        var src = smr.sharedMesh;
        var tailIdx = Enumerable.Range(1, 6).Select(i => System.Array.FindIndex(smr.bones, b => b.name == "Fox_Tail" + i)).ToArray();
        int baseBones = smr.bones.Length;

        var v = src.vertices; var n = src.normals; var tg = src.tangents; var uv = src.uv; var bw = src.boneWeights;
        var tris = src.triangles;
        float TailW(BoneWeight w)
        {
            float s = 0f;
            if (tailIdx.Contains(w.boneIndex0)) s += w.weight0;
            if (tailIdx.Contains(w.boneIndex1)) s += w.weight1;
            if (tailIdx.Contains(w.boneIndex2)) s += w.weight2;
            if (tailIdx.Contains(w.boneIndex3)) s += w.weight3;
            return s;
        }
        var tailTris = new List<int>();
        for (int t = 0; t < tris.Length; t += 3)
            if ((TailW(bw[tris[t]]) + TailW(bw[tris[t + 1]]) + TailW(bw[tris[t + 2]])) / 3f >= 0.3f)
                tailTris.AddRange(new[] { tris[t], tris[t + 1], tris[t + 2] });
        var used = tailTris.Distinct().ToArray();

        var V = v.ToList(); var N = n.ToList(); var T = tg.ToList(); var U = uv.ToList(); var W = bw.ToList(); var I = tris.ToList();
        for (int k = 0; k < ExtraTails.Length; k++)
        {
            var map = new Dictionary<int, int>();
            int Remap(int b) { int j = System.Array.IndexOf(tailIdx, b); return j < 0 ? b : baseBones + k * tailIdx.Length + j; }
            foreach (var o in used)
            {
                map[o] = V.Count;
                V.Add(v[o]); N.Add(n[o]); T.Add(tg[o]); U.Add(uv[o]);
                var w = bw[o];
                w.boneIndex0 = Remap(w.boneIndex0); w.boneIndex1 = Remap(w.boneIndex1);
                w.boneIndex2 = Remap(w.boneIndex2); w.boneIndex3 = Remap(w.boneIndex3);
                W.Add(w);
            }
            foreach (var o in tailTris) I.Add(map[o]);
        }
        var bp = src.bindposes.ToList();
        for (int k = 0; k < ExtraTails.Length; k++) foreach (var j in tailIdx) bp.Add(src.bindposes[j]);

        var m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        bool created = m == null;
        if (created) m = new Mesh();
        m.Clear();
        m.name = "Fox_3Tails";
        m.SetVertices(V); m.SetNormals(N); m.SetTangents(T); m.SetUVs(0, U);
        m.boneWeights = W.ToArray();
        m.bindposes = bp.ToArray();
        m.SetTriangles(I, 0);
        m.RecalculateBounds();
        if (created) AssetDatabase.CreateAsset(m, path);
        EditorUtility.SetDirty(m);
        return m;
    }

    // ----------------------------------------------------------------- textures et matériau

    static Material SpiritMaterial(Element e)
    {
        string dir = Gen + "/Spirit";
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(Gen, "Spirit");
        string bcPath = $"{dir}/T_FoxSpirit_{e}_BC.png", emPath = $"{dir}/T_FoxSpirit_{e}_Emi.png";
        MakeTextures(e, bcPath, emPath);

        string mp = $"{dir}/M_FoxSpirit_{e}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(mp);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, mp); }
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(bcPath)); m.SetColor("_BaseColor", Color.white);
        m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Fox/Textures/T_Fox_Normal.png")); m.EnableKeyword("_NORMALMAP");
        m.SetTexture("_OcclusionMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Fox/Textures/T_Fox_AO.png")); m.EnableKeyword("_OCCLUSIONMAP");
        m.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(emPath));
        m.SetColor("_EmissionColor", Color.white); m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;   // voir NOTES v1.2.1 : sinon _EMISSION est retiré
        m.SetFloat("_Smoothness", 0.2f); m.SetFloat("_Metallic", 0f);
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        AssetDatabase.SaveAssets();
        return m;
    }

    /// <summary>
    /// Couleur : les tons roux et bruns (pelage, iris) prennent la teinte de l'élément, le blanc un reflet de cette couleur.
    /// Émission : léger éclat du pelage, bout des queues (dégradé vers la pointe), iris.
    /// </summary>
    static void MakeTextures(Element e, string bcPath, string emPath)
    {
        var src = new Texture2D(2, 2); src.LoadImage(File.ReadAllBytes(SrcAlbedo));
        int S = src.width, R = 1024, f = S / R;
        var sp = src.GetPixels();
        var (col, satK, valK) = Palette(e);
        Color.RGBToHSV(col, out float th, out float ts, out _);
        var ice = Color.Lerp(Color.white, col, 0.35f);

        var bc = new Color[R * R]; var em = new Color[R * R];
        for (int y = 0; y < R; y++)
            for (int x = 0; x < R; x++)
            {
                Color c = Color.black;
                for (int dy = 0; dy < f; dy++) for (int dx = 0; dx < f; dx++) c += sp[(y * f + dy) * S + x * f + dx];
                c /= f * f;
                Color.RGBToHSV(c, out float h, out float s, out float v);
                Color o;
                if (s > 0.18f && h < 0.17f)   // (les roses-rouges, h > 0.9 : bouche, langue, gardés)
                {
                    // roux / brun → teinte de l'élément (on garde un peu de la variation d'origine)
                    float hh = Mathf.Repeat(th + (Mathf.Repeat(h + 0.5f, 1f) - 0.56f) * 0.35f, 1f);
                    o = Color.HSVToRGB(hh, Mathf.Clamp01((s * 0.95f + 0.05f) * satK), Mathf.Clamp01(v * 1.12f + 0.04f + valK));
                }
                else if (v > 0.55f) o = c * ice;                         // blanc → reflet de la couleur
                else o = Color.Lerp(c, c * col, 0.4f);                   // sombres neutres
                // iris : plus clair, de la couleur de l'élément (la pupille, sombre, reste noire et éteinte)
                var uv = new Vector2((x + 0.5f) / R, (y + 0.5f) / R);
                float di = Vector2.Distance(uv, IrisUV);
                // disque de l'iris, sauf une petite pupille au centre et le reflet blanc (pixels très clairs)
                float iris = di < IrisR ? Smooth(IrisR, IrisR * 0.88f, di) * Smooth(IrisR * 0.36f, IrisR * 0.5f, di) : 0f;
                if (v > 0.9f && s < 0.2f) iris = 0f;
                o = Color.Lerp(o, Color.Lerp(col, Color.white, 0.3f), iris);
                o.a = 1f;
                bc[y * R + x] = o;

                // éclat du pelage, iris pleinement lumineux
                var g = o * 0.22f;
                g = Color.Lerp(g, Color.Lerp(col, Color.white, 0.35f), iris);
                g.a = 1f;
                em[y * R + x] = g;
            }

        // bout des queues : triangles de la queue dessinés dans l'espace UV, intensité selon l'os (Tail4 → Tail6)
        var smr = AssetDatabase.LoadAssetAtPath<GameObject>(Model).GetComponentInChildren<SkinnedMeshRenderer>();
        var mesh = smr.sharedMesh; var uvs = mesh.uv; var bw = mesh.boneWeights; var tris = mesh.triangles;
        var tipW = new Dictionary<int, float>();
        for (int i = 0; i < smr.bones.Length; i++)
        {
            string nm = smr.bones[i].name;
            if (nm == "Fox_Tail6") tipW[i] = 1f; else if (nm == "Fox_Tail5") tipW[i] = 0.7f; else if (nm == "Fox_Tail4") tipW[i] = 0.2f;
        }
        float Tip(BoneWeight w) =>
            (tipW.TryGetValue(w.boneIndex0, out var a) ? a * w.weight0 : 0f) + (tipW.TryGetValue(w.boneIndex1, out var b) ? b * w.weight1 : 0f) +
            (tipW.TryGetValue(w.boneIndex2, out var c2) ? c2 * w.weight2 : 0f) + (tipW.TryGetValue(w.boneIndex3, out var d) ? d * w.weight3 : 0f);
        var tipCol = Color.Lerp(col, Color.white, 0.3f);   // l'intensité vient de _EmissionColor
        for (int t = 0; t < tris.Length; t += 3)
        {
            int i0 = tris[t], i1 = tris[t + 1], i2 = tris[t + 2];
            float w0 = Tip(bw[i0]), w1 = Tip(bw[i1]), w2 = Tip(bw[i2]);
            if (w0 + w1 + w2 < 0.01f) continue;
            Vector2 a = uvs[i0] * R, b = uvs[i1] * R, c = uvs[i2] * R;
            int x0 = Mathf.Max(0, (int)Mathf.Min(a.x, Mathf.Min(b.x, c.x)) - 1), x1 = Mathf.Min(R - 1, (int)Mathf.Max(a.x, Mathf.Max(b.x, c.x)) + 1);
            int y0 = Mathf.Max(0, (int)Mathf.Min(a.y, Mathf.Min(b.y, c.y)) - 1), y1 = Mathf.Min(R - 1, (int)Mathf.Max(a.y, Mathf.Max(b.y, c.y)) + 1);
            float area = (b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y);
            if (Mathf.Abs(area) < 1e-6f) continue;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float l1 = ((c.x - b.x) * (p.y - b.y) - (p.x - b.x) * (c.y - b.y)) / area;   // poids de a
                    float l2 = ((a.x - c.x) * (p.y - c.y) - (p.x - c.x) * (a.y - c.y)) / area;   // poids de b
                    float l3 = 1f - l1 - l2;
                    if (l1 < -0.02f || l2 < -0.02f || l3 < -0.02f) continue;
                    float k = Mathf.Clamp01(l1 * w0 + l2 * w1 + l3 * w2);
                    k = k * k * (3f - 2f * k);
                    var cur = em[y * R + x];
                    var nw = Color.Lerp(cur, tipCol, k); nw.a = 1f;
                    // on garde le plus lumineux (les triangles se chevauchent sur les bords)
                    if (nw.maxColorComponent > cur.maxColorComponent) em[y * R + x] = nw;
                }
        }

        Save(bcPath, bc, R, false);
        Save(emPath, em, R, true);
        Object.DestroyImmediate(src);
    }

    static void Save(string path, Color[] px, int R, bool hdrish)
    {
        var tex = new Texture2D(R, R, TextureFormat.RGB24, false);
        tex.SetPixels(px.Select(c => new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b), 1f)).ToArray()); tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG()); Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.maxTextureSize = 1024; ti.textureCompression = TextureImporterCompression.Compressed;
        ti.crunchedCompression = true; ti.compressionQuality = 60; ti.mipmapEnabled = true;
        ti.SaveAndReimport();
    }

    // ----------------------------------------------------------------- traînées et étincelles

    static Material TrailMaterial()
    {
        string tPath = Gen + "/Spirit/T_SpiritTrail.png", mPath = Gen + "/Spirit/M_SpiritTrail.mat";
        if (!File.Exists(tPath))
        {
            // bande douce : opaque au centre, transparente sur les bords (largeur = v)
            const int W = 8, H = 64;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            for (int y = 0; y < H; y++)
            {
                float d = Mathf.Abs((y + 0.5f) / H * 2f - 1f);
                float a = Mathf.Clamp01(1f - d * d); a *= a;
                for (int x = 0; x < W; x++) tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply(); File.WriteAllBytes(tPath, tex.EncodeToPNG()); Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(tPath);
            var ti = (TextureImporter)AssetImporter.GetAtPath(tPath); ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.SaveAndReimport();
        }
        var m = AssetDatabase.LoadAssetAtPath<Material>(mPath);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(m, mPath); }
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tPath));
        // fondu normal (pas additif : sur l'herbe, l'additif virait au vert) ; couleur > 1 pour le bloom
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetColor("_BaseColor", new Color(1.6f, 1.6f, 1.6f, 1f));
        m.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(m);
        return m;
    }

    static TrailRenderer Trail(string name, Transform parent, Vector3 local, Material mat, float width, float time)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = local;
        var tr = go.AddComponent<TrailRenderer>();
        tr.sharedMaterial = mat; tr.time = time; tr.minVertexDistance = 0.08f;
        tr.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
        tr.widthMultiplier = width;
        tr.alignment = LineAlignment.View; tr.textureMode = LineTextureMode.Stretch;
        tr.shadowCastingMode = ShadowCastingMode.Off; tr.receiveShadows = false;
        tr.numCapVertices = 2;
        return tr;
    }

    static ParticleSystem Sparks(Transform parent, Color color)
    {
        var go = new GameObject("Sparks"); go.transform.SetParent(parent, false); go.transform.localPosition = new Vector3(0f, 0.4f, -0.1f);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true; main.playOnAwake = true; main.maxParticles = 150;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.03f, 0.18f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.13f);
        main.startColor = new ParticleSystem.MinMaxGradient(color * 0.7f, Color.Lerp(color, Color.white, 0.3f) * 0.8f);
        main.gravityModifier = -0.04f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Shape;
        var em = ps.emission; em.rateOverTime = 3f; em.rateOverDistance = 16f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.35f;
        var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0));
        var no = ps.noise; no.enabled = true; no.strength = 0.08f; no.frequency = 1.1f;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Generated/M_SoftDot.mat");
        r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        return ps;
    }
}
