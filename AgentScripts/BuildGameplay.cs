// Phase 5 — Boucle de jeu dans la scène Island (régénérable) : GameManager, brouillard, runes, sceaux, porte.
// À lancer après BuildPlayer : unity command script run --file AgentScripts/BuildGameplay.cs --entry BuildGameplay.All
using System.Collections.Generic;
using System.Linq;
using KiriNoShima.Core;
using KiriNoShima.World;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class BuildGameplay
{
    const string Gen = "Assets/_Project/Art/Generated";
    const string Bank = Gen + "/Gameplay_Meshes.asset";
    static TMP_FontAsset jpFont;
    static Material beamMat, sparkMat, paperMat;

    public static string All()
    {
        AssetDatabase.Refresh();
        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Island.unity", OpenSceneMode.Single);
        foreach (var n in new[] { "Gameplay" }) { var o = GameObject.Find(n); if (o) Object.DestroyImmediate(o); }
        AssetDatabase.DeleteAsset(Bank);
        var bank = new Mesh { name = "Gameplay_Meshes" };
        AssetDatabase.CreateAsset(bank, Bank);

        jpFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Project/Art/Fonts/NotoSerifJP SDF.asset");
        beamMat = AdditiveMaterial("M_LightBeam");
        sparkMat = AdditiveMaterial("M_Sparks");
        paperMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Blockout/M_Paper.mat");

        var root = new GameObject("Gameplay").transform;
        var systems = GameObject.Find("Systems");
        foreach (var t in new[] { typeof(GameManager), typeof(DebugMenu) })
            if (systems.GetComponent(t) == null) systems.AddComponent(t);

        var seals = Door(root);
        Runes(seals);
        var fog = Fog(root, bank);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return $"GameManager, menu F1, brouillard ({fog}), 4 runes, porte à 4 sceaux";
    }

    // ---------------------------------------------------------------- porte et sceaux
    static Dictionary<Element, DoorSeal> Door(Transform root)
    {
        var old = GameObject.Find("Island_Blockout/House/MainDoor_Shoji");
        var shoji = old.GetComponent<MeshRenderer>().sharedMaterial;
        var pos = old.transform.position; var rot = old.transform.rotation; var size = old.transform.lossyScale;
        foreach (var c in old.GetComponents<Component>())
            if (c is MeshRenderer r) r.enabled = false;
            else if (c is Collider col) Object.DestroyImmediate(col);
            else if (c is MonoBehaviour mb) Object.DestroyImmediate(mb);

        var door = new GameObject("MainDoor");
        door.transform.SetParent(root, false);
        door.transform.SetPositionAndRotation(pos, rot);
        var blocker = door.AddComponent<BoxCollider>();
        blocker.size = new Vector3(size.x, size.y, 0.2f);

        // Chaque panneau = pivot non mis à l'échelle (il coulisse) + papier shōji mis à l'échelle + sceaux
        Transform Panel(string name, float x)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(door.transform, false);
            pivot.localPosition = new Vector3(x, 0, 0);
            var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(p.GetComponent<Collider>());
            p.name = "Shoji"; p.transform.SetParent(pivot, false);
            p.transform.localScale = new Vector3(size.x / 2f - 0.02f, size.y, 0.06f);
            p.GetComponent<MeshRenderer>().sharedMaterial = shoji;
            return pivot;
        }
        var left = Panel("Panel_Left", -size.x / 4f);
        var right = Panel("Panel_Right", size.x / 4f);
        var leftSeals = left; var rightSeals = right;

        var seals = new Dictionary<Element, DoorSeal>();
        var slots = new (Element e, Transform parent, float x)[]
        {
            (Element.Earth, leftSeals, -0.33f), (Element.Water, leftSeals, 0.2f),
            (Element.Wind, rightSeals, -0.2f), (Element.Fire, rightSeals, 0.33f),
        };
        foreach (var (e, parent, x) in slots) seals[e] = Seal(e, parent, x);

        Orbs(door.transform, size, slots.Select(sl => sl.e).ToArray());

        var md = door.AddComponent<MainDoor>();
        var so = new SerializedObject(md);
        so.FindProperty("leftPanel").objectReferenceValue = left;
        so.FindProperty("rightPanel").objectReferenceValue = right;
        so.FindProperty("blocker").objectReferenceValue = blocker;
        so.FindProperty("slideDistance").floatValue = size.x / 2f - 0.05f;
        var arr = so.FindProperty("seals"); arr.arraySize = 4;
        int i = 0; foreach (var s in seals.Values) arr.GetArrayElementAtIndex(i++).objectReferenceValue = s;
        so.ApplyModifiedPropertiesWithoutUndo();
        return seals;
    }

    // Quatre orbes témoins sur une tablette au-dessus de la porte (même ordre que les sceaux : Terre, Eau, Vent, Feu)
    static void Orbs(Transform door, Vector3 size, Element[] order)
    {
        var shelf = new GameObject("RuneOrbs").transform;
        shelf.SetParent(door, false);
        shelf.localPosition = new Vector3(0, size.y * 0.5f + 0.13f, -0.34f);   // devant la porte de lune, au-dessus du cercle
        var wood = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Blockout/M_WoodDark.mat");
        var softDot = AssetDatabase.LoadAssetAtPath<Material>(Gen + "/M_SoftDot.mat");
        var board = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(board.GetComponent<Collider>());
        board.name = "Shelf"; board.transform.SetParent(shelf, false);
        board.transform.localScale = new Vector3(Mathf.Min(size.x * 0.8f, 1.5f), 0.045f, 0.2f);
        board.GetComponent<MeshRenderer>().sharedMaterial = wood;
        var glass = OrbMaterial();
        float step = Mathf.Min(size.x * 0.8f, 1.5f) / order.Length;
        for (int i = 0; i < order.Length; i++)
        {
            var e = order[i];
            var o = new GameObject("Orb_" + e).transform; o.SetParent(shelf, false);
            o.localPosition = new Vector3((i - (order.Length - 1) * 0.5f) * step, 0.13f, 0);
            // Petite coupelle de bois sous l'orbe
            var cup = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.DestroyImmediate(cup.GetComponent<Collider>());
            cup.name = "Cup"; cup.transform.SetParent(o, false); cup.transform.localPosition = new Vector3(0, -0.1f, 0);
            cup.transform.localScale = new Vector3(0.17f, 0.02f, 0.17f); cup.GetComponent<MeshRenderer>().sharedMaterial = wood;
            var core = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(core.GetComponent<Collider>());
            core.name = "Core"; core.transform.SetParent(o, false); core.transform.localScale = Vector3.one * 0.19f;
            var coreR = core.GetComponent<MeshRenderer>(); coreR.sharedMaterial = glass; coreR.shadowCastingMode = ShadowCastingMode.Off;
            var halo = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(halo.GetComponent<Collider>());
            halo.name = "Halo"; halo.transform.SetParent(o, false); halo.transform.localScale = Vector3.one * 0.7f;
            var haloR = halo.GetComponent<MeshRenderer>(); haloR.sharedMaterial = softDot; haloR.shadowCastingMode = ShadowCastingMode.Off; haloR.receiveShadows = false;
            var ro = o.gameObject.AddComponent<RuneOrb>();
            var so = new SerializedObject(ro);
            so.FindProperty("element").enumValueIndex = (int)e;
            so.FindProperty("core").objectReferenceValue = coreR;
            so.FindProperty("halo").objectReferenceValue = haloR;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    static Material OrbMaterial()
    {
        string path = Gen + "/M_RuneOrb.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", new Color(0.12f, 0.12f, 0.14f)); m.SetFloat("_Smoothness", 0.92f);
        // Émission pilotée par RuneOrb (bloc de propriétés) : mot-clé gardé au build (RealtimeEmissive, jamais noire)
        m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(0.002f, 0.002f, 0.002f));
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    static DoorSeal Seal(Element e, Transform parent, float x)
    {
        var holder = new GameObject("Seal_" + e).transform;
        holder.SetParent(parent, false);
        holder.localPosition = new Vector3(x, 0.15f, -0.06f);   // côté façade (−z)

        var paper = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(paper.GetComponent<Collider>());
        paper.name = "Ofuda"; paper.transform.SetParent(holder, false);
        paper.transform.localScale = new Vector3(0.15f, 0.46f, 0.006f);
        paper.GetComponent<MeshRenderer>().sharedMaterial = paperMat;

        var k = NewText("Kanji", holder, new Vector3(0, 0.08f, -0.006f), Quaternion.identity, new Vector2(0.14f, 0.16f));
        var burst = Sparks(holder, ElementInfo.Color(e));

        var seal = holder.gameObject.AddComponent<DoorSeal>();
        var so = new SerializedObject(seal);
        so.FindProperty("element").enumValueIndex = (int)e;
        so.FindProperty("kanji").objectReferenceValue = k;
        so.FindProperty("paper").objectReferenceValue = paper.transform;
        so.FindProperty("burst").objectReferenceValue = burst;
        so.ApplyModifiedPropertiesWithoutUndo();
        return seal;
    }

    // ---------------------------------------------------------------- runes
    static void Runes(Dictionary<Element, DoorSeal> seals)
    {
        var runes = GameObject.Find("Island_Blockout/Runes").transform;
        foreach (var e in ElementInfo.All)
        {
            var g = runes.Find("Rune_" + e);
            foreach (var it in g.GetComponents<MonoBehaviour>()) Object.DestroyImmediate(it);
            // Générateur rejouable : on retire ce qu'une exécution précédente a ajouté
            foreach (var n in new[] { "Kanji", "Glow", "Beam", "Comet" })
                for (var c = g.Find(n); c != null; c = g.Find(n)) Object.DestroyImmediate(c.gameObject);
            // Collision sur le groupe pour la visée (le monolithe du blockout garde la sienne)
            var plate = g.Find("KanjiPlate");
            var k = NewText("Kanji", g, plate.localPosition + new Vector3(0, 0, 0.026f), Quaternion.Euler(0, 180f, 0), new Vector2(0.5f, 0.6f));
            k.text = ElementInfo.Kanji(e);   // le bon kanji dès l'éditeur (RuneStone le remet aussi au lancement)

            var lgo = new GameObject("Glow");
            lgo.transform.SetParent(g, false);
            lgo.transform.localPosition = plate.localPosition + new Vector3(0, 0, 0.6f);
            var light = lgo.AddComponent<Light>();
            light.type = LightType.Point; light.range = 5f; light.intensity = 0f; light.shadows = LightShadows.None; light.enabled = false;

            var comet = Comet(g, out var cTrail, out var cFlames, out var cCore, out var cLight);

            var rs = g.gameObject.AddComponent<RuneStone>();
            var so = new SerializedObject(rs);
            so.FindProperty("element").enumValueIndex = (int)e;
            so.FindProperty("kanji").objectReferenceValue = k;
            so.FindProperty("glowLight").objectReferenceValue = light;
            so.FindProperty("comet").objectReferenceValue = comet;
            so.FindProperty("cometTrail").objectReferenceValue = cTrail;
            so.FindProperty("cometFlames").objectReferenceValue = cFlames;
            so.FindProperty("cometCore").objectReferenceValue = cCore;
            so.FindProperty("cometLight").objectReferenceValue = cLight;
            so.FindProperty("beamTarget").objectReferenceValue = seals[e].transform;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    /// <summary>
    /// Comète enflammée de la rune vers la porte (pilotée par RuneStone) : traînée de lumière effilée,
    /// flammes et étincelles laissées dans le sillage (comme les lumières des carillons), cœur scintillant, lumière mobile.
    /// </summary>
    static Transform Comet(Transform rune, out TrailRenderer trail, out ParticleSystem flames, out ParticleSystem core, out Light light)
    {
        var dot = CometDotMaterial();
        var go = new GameObject("Comet");
        go.transform.SetParent(rune, false);
        go.transform.localPosition = new Vector3(0f, 1.4f, 0f);

        trail = go.AddComponent<TrailRenderer>();
        // traînée : moins intense que les étincelles (le bloom la blanchirait), longue et effilée
        var trailMat = AdditiveMaterial("M_CometTrail");
        trailMat.SetColor("_BaseColor", new Color(1.5f, 1.5f, 1.5f, 1f)); EditorUtility.SetDirty(trailMat);
        trail.sharedMaterial = trailMat; trail.time = 1.7f; trail.minVertexDistance = 0.06f;
        trail.widthMultiplier = 0.42f;
        trail.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.2f, 0.55f), new Keyframe(1f, 0f));
        trail.numCapVertices = 4; trail.alignment = LineAlignment.View;
        trail.shadowCastingMode = ShadowCastingMode.Off; trail.receiveShadows = false; trail.emitting = false;

        // Flammes : semées par mètre parcouru, montent un peu et se dissipent en rétrécissant
        var fgo = new GameObject("Flames"); fgo.transform.SetParent(go.transform, false);
        flames = fgo.AddComponent<ParticleSystem>();
        flames.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var m = flames.main;
        m.playOnAwake = false; m.loop = true; m.duration = 1f;
        m.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
        m.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.45f);
        m.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.32f);
        m.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        m.gravityModifier = -0.12f;
        m.simulationSpace = ParticleSystemSimulationSpace.World;
        m.maxParticles = 600;
        var em = flames.emission; em.rateOverTime = 12f; em.rateOverDistance = 30f;
        var sh = flames.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.09f;
        var no = flames.noise; no.enabled = true; no.strength = 0.5f; no.frequency = 1.1f; no.scrollSpeed = 0.6f;
        var sz = flames.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.7f), new Keyframe(0.15f, 1f), new Keyframe(1f, 0f)));
        var col = flames.colorOverLifetime; col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.8f, 0.6f), 0.5f), new GradientColorKey(new Color(0.8f, 0.5f, 0.4f), 1f) },
                     new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(0.7f, 0.5f), new GradientAlphaKey(0f, 1f) });
        col.color = grad;
        var fr = fgo.GetComponent<ParticleSystemRenderer>(); fr.sharedMaterial = dot; fr.shadowCastingMode = ShadowCastingMode.Off; fr.receiveShadows = false;

        // Cœur : quelques grosses lueurs très brèves, qui suivent la comète (scintillement)
        var cgo = new GameObject("Core"); cgo.transform.SetParent(go.transform, false);
        core = cgo.AddComponent<ParticleSystem>();
        core.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var cm = core.main;
        cm.playOnAwake = false; cm.loop = true; cm.duration = 1f;
        cm.startLifetime = new ParticleSystem.MinMaxCurve(0.12f, 0.22f);
        cm.startSpeed = 0f;
        cm.startSize = new ParticleSystem.MinMaxCurve(0.45f, 0.75f);
        cm.simulationSpace = ParticleSystemSimulationSpace.Local;
        cm.maxParticles = 30;
        var cem = core.emission; cem.rateOverTime = 45f;
        var csh = core.shape; csh.enabled = false;
        var ccol = core.colorOverLifetime; ccol.enabled = true;
        var cg = new Gradient();
        cg.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                   new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
        ccol.color = cg;
        var cr = cgo.GetComponent<ParticleSystemRenderer>(); cr.sharedMaterial = dot; cr.shadowCastingMode = ShadowCastingMode.Off; cr.receiveShadows = false;

        var lgo = new GameObject("Light"); lgo.transform.SetParent(go.transform, false);
        light = lgo.AddComponent<Light>();
        light.type = LightType.Point; light.range = 5f; light.intensity = 2.6f; light.shadows = LightShadows.None; light.enabled = false;

        go.SetActive(false);
        return go.transform;
    }

    static Material CometDotMaterial()
    {
        string tPath = Gen + "/T_SoftDot.png";
        if (!System.IO.File.Exists(tPath))
        {
            const int N = 64;
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(N / 2f, N / 2f)) / (N / 2f);
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(1f - d * d) * 255));
                }
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true); tex.SetPixels32(px); tex.Apply();
            System.IO.File.WriteAllBytes(tPath, tex.EncodeToPNG()); Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(tPath);
            var ti = (TextureImporter)AssetImporter.GetAtPath(tPath); ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.SaveAndReimport();
        }
        var m = AdditiveMaterial("M_CometFlame");
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tPath));
        m.SetColor("_BaseColor", new Color(1.3f, 1.3f, 1.3f, 1f));
        EditorUtility.SetDirty(m);
        return m;
    }

    // ---------------------------------------------------------------- brouillard
    static string Fog(Transform root, Mesh bank)
    {
        var fogGo = new GameObject("Fog");
        fogGo.transform.SetParent(root, false);

        // Anneau : cylindre unitaire ouvert (rayon 1, hauteur 1), UV u = tour, v = hauteur
        const int N = 160;
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        for (int i = 0; i <= N; i++)
        {
            float a = i / (float)N * Mathf.PI * 2f;
            var p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            v.Add(p); v.Add(p + Vector3.up);
            uv.Add(new Vector2(i / (float)N, 0)); uv.Add(new Vector2(i / (float)N, 1));
        }
        for (int i = 0; i < N; i++) { int a = i * 2; tri.AddRange(new[] { a, a + 1, a + 2, a + 2, a + 1, a + 3 }); }
        var ring = new Mesh { name = "FogRing" };
        ring.SetVertices(v); ring.SetUVs(0, uv); ring.SetTriangles(tri, 0); ring.RecalculateNormals();
        ring.bounds = new Bounds(new Vector3(0, 0.5f, 0), new Vector3(2.2f, 1.2f, 2.2f));
        AssetDatabase.AddObjectToAsset(ring, bank);

        // Banc de nuages : 3 anneaux (avant, milieu, arrière) ; FogController règle taille, densité et opacité
        var fogMat = FogMaterial();
        var wrs = new Renderer[3];
        for (int i = 0; i < wrs.Length; i++)
        {
            var wall = new GameObject("FogWall_" + i);
            wall.transform.SetParent(fogGo.transform, false);
            wall.layer = 8;   // exclu de la sonde de réflexion
            wall.AddComponent<MeshFilter>().sharedMesh = ring;
            var wr = wall.AddComponent<MeshRenderer>();
            wr.sharedMaterial = fogMat;
            wr.shadowCastingMode = ShadowCastingMode.Off; wr.receiveShadows = false;
            wrs[i] = wr;
        }

        // Nappe de brume posée sur l'eau devant le banc (masque la ligne d'horizon au pied des anneaux).
        // Anneau plat : rayon unitaire 1,5 (au-delà de l'anneau arrière) → 0,64 (bord intérieur effiloché) ;
        // v = 0 dehors, 1 dedans (le shader le traite comme une hauteur : dense au « pied », découpé au « sommet »).
        var sv = new List<Vector3>(); var suv = new List<Vector2>(); var st = new List<int>();
        for (int i = 0; i <= N; i++)
        {
            float a = i / (float)N * Mathf.PI * 2f;
            var p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            sv.Add(p * 1.5f); sv.Add(p * 0.64f);
            suv.Add(new Vector2(i / (float)N, 0)); suv.Add(new Vector2(i / (float)N, 1));
        }
        for (int i = 0; i < N; i++) { int a = i * 2; st.AddRange(new[] { a, a + 1, a + 2, a + 2, a + 1, a + 3 }); }
        var skirtMesh = new Mesh { name = "FogSkirt" };
        skirtMesh.SetVertices(sv); skirtMesh.SetUVs(0, suv); skirtMesh.SetTriangles(st, 0); skirtMesh.RecalculateNormals();
        skirtMesh.bounds = new Bounds(Vector3.zero, new Vector3(2.2f, 0.2f, 2.2f));
        AssetDatabase.AddObjectToAsset(skirtMesh, bank);
        var skirt = new GameObject("FogSkirt");
        skirt.transform.SetParent(fogGo.transform, false);
        skirt.layer = 8;
        skirt.AddComponent<MeshFilter>().sharedMesh = skirtMesh;
        var sr = skirt.AddComponent<MeshRenderer>();
        sr.sharedMaterial = fogMat;
        sr.shadowCastingMode = ShadowCastingMode.Off; sr.receiveShadows = false;

        // Brume au sol de l'île : boîte englobante (faces arrière), shader à marche de rayon (densité pilotée par FogController)
        var gfMat = GroundFogMaterial();
        var gf = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(gf.GetComponent<Collider>());
        gf.name = "GroundFog"; gf.layer = 8;   // exclue de la sonde de réflexion
        gf.transform.SetParent(fogGo.transform, false);
        gf.transform.position = new Vector3(0f, 6f, 0f);
        gf.transform.localScale = new Vector3(80f, 26f, 58f);
        var gfr = gf.GetComponent<MeshRenderer>();
        gfr.sharedMaterial = gfMat;
        gfr.shadowCastingMode = ShadowCastingMode.Off; gfr.receiveShadows = false;
        gfr.lightProbeUsage = LightProbeUsage.Off; gfr.reflectionProbeUsage = ReflectionProbeUsage.Off;

        // Volume « vision troublée » : poids piloté par FogController
        string vp = Gen + "/Fog_Volume.asset";
        AssetDatabase.DeleteAsset(vp);
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, vp);
        var ca = profile.Add<ColorAdjustments>(true); ca.postExposure.Override(1.1f); ca.saturation.Override(-60f); ca.contrast.Override(-30f);
        var vig = profile.Add<Vignette>(true); vig.color.Override(new Color(0.95f, 0.96f, 1f)); vig.intensity.Override(0.45f); vig.smoothness.Override(1f);
        var dof = profile.Add<DepthOfField>(true); dof.mode.Override(DepthOfFieldMode.Gaussian); dof.gaussianStart.Override(0.5f); dof.gaussianEnd.Override(6f); dof.gaussianMaxRadius.Override(1.5f);
        foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
        var vgo = new GameObject("Fog_Volume");
        vgo.transform.SetParent(fogGo.transform, false);
        var vol = vgo.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 10; vol.weight = 0f; vol.sharedProfile = profile;

        var fc = fogGo.AddComponent<FogController>();
        var so = new SerializedObject(fc);
        var wp = so.FindProperty("walls"); wp.arraySize = wrs.Length;
        for (int i = 0; i < wrs.Length; i++) wp.GetArrayElementAtIndex(i).objectReferenceValue = wrs[i];
        so.FindProperty("skirt").objectReferenceValue = sr;
        so.FindProperty("groundFog").objectReferenceValue = gfr;
        so.FindProperty("fogVolume").objectReferenceValue = vol;
        void SetArr(string prop, params string[] paths)
        {
            var a = so.FindProperty(prop); a.arraySize = paths.Length;
            for (int i = 0; i < paths.Length; i++) a.GetArrayElementAtIndex(i).objectReferenceValue = GameObject.Find(paths[i]);
        }
        SetArr("revealAtStage1", "Backdrop/Cliffs");
        SetArr("revealAtStage2", "Backdrop/Hills", "Backdrop/FarShore");
        SetArr("revealAtStage3", "Backdrop/Mountain");
        so.ApplyModifiedPropertiesWithoutUndo();
        return "mur + volume";
    }

    static Material GroundFogMaterial()
    {
        FogMaterial();   // crée la texture de bruit si besoin
        string mPath = Gen + "/M_GroundFog.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(mPath);
        if (m == null) { m = new Material(Shader.Find("KiriNoShima/GroundFog")); AssetDatabase.CreateAsset(m, mPath); }
        m.shader = Shader.Find("KiriNoShima/GroundFog");
        m.SetTexture("_NoiseTex", AssetDatabase.LoadAssetAtPath<Texture2D>(Gen + "/T_FogNoise.png"));
        m.SetColor("_Color", new Color(0.8f, 0.83f, 0.86f));
        // Grotte de la Terre (repères du blockout) : pas de brume au sol à l'intérieur
        var cc = GameObject.Find("Island_Blockout/Hill/Corridor"); var chm = GameObject.Find("Island_Blockout/Hill/Chamber");
        if (cc != null && chm != null)
        {
            var b = new Bounds(cc.transform.position, cc.transform.localScale); b.Encapsulate(new Bounds(chm.transform.position, chm.transform.localScale));
            m.SetVector("_ClearBox", new Vector4(b.min.x + 0.5f, b.min.z + 0.5f, b.max.x - 0.5f, b.max.z - 1.5f));
        }
        else m.SetVector("_ClearBox", Vector4.zero);
        m.renderQueue = 2995;   // après l'eau (2990) et le banc de nuages (2991-2994), avant lueurs et textes (3000)
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material FogMaterial()
    {
        string tPath = Gen + "/T_FogNoise.png";
        if (!System.IO.File.Exists(tPath))
        {
            // Bruit fractal tuilable : somme d'octaves de bruit de valeur périodique
            const int N = 256;
            var rng = new System.Random(4);
            float Hash(int x, int y, int p) { int h = (((x % p) + p) % p) * 73856093 ^ (((y % p) + p) % p) * 19349663 ^ p * 83492791; return ((h & 0x7fffffff) % 10007) / 10007f; }
            float Value(float x, float y, int p)
            {
                int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y); float fx = x - xi, fy = y - yi;
                fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
                return Mathf.Lerp(Mathf.Lerp(Hash(xi, yi, p), Hash(xi + 1, yi, p), fx), Mathf.Lerp(Hash(xi, yi + 1, p), Hash(xi + 1, yi + 1, p), fx), fy);
            }
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float s = 0, amp = 0.5f, sum = 0;
                    for (int o = 0; o < 5; o++) { int p = 4 << o; s += Value(x / (float)N * p, y / (float)N * p, p) * amp; sum += amp; amp *= 0.5f; }
                    byte b = (byte)(Mathf.Clamp01(s / sum) * 255);
                    px[y * N + x] = new Color32(b, b, b, 255);
                }
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true, true);
            tex.SetPixels32(px); tex.Apply();
            System.IO.File.WriteAllBytes(tPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(tPath);
            var ti = (TextureImporter)AssetImporter.GetAtPath(tPath);
            ti.sRGBTexture = false; ti.wrapMode = TextureWrapMode.Repeat; ti.textureCompression = TextureImporterCompression.Compressed;
            ti.SaveAndReimport();
        }
        string mPath = Gen + "/M_FogWall.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(mPath);
        if (m == null) { m = new Material(Shader.Find("KiriNoShima/FogWall")); AssetDatabase.CreateAsset(m, mPath); }
        m.shader = Shader.Find("KiriNoShima/FogWall");
        m.SetTexture("_NoiseTex", AssetDatabase.LoadAssetAtPath<Texture2D>(tPath));
        // Nuages gris : pied et creux gris ardoise, bosses claires
        m.SetColor("_Color", new Color(0.5f, 0.53f, 0.58f));
        m.SetColor("_TopColor", new Color(0.88f, 0.89f, 0.92f));
        m.SetFloat("_NoiseScale", 10f); m.SetFloat("_Speed", 0.01f); m.SetFloat("_Softness", 0.35f); m.SetFloat("_SoftDistance", 2f);
        EditorUtility.SetDirty(m);
        return m;
    }

    // ---------------------------------------------------------------- outils
    static TextMeshPro NewText(string name, Transform parent, Vector3 localPos, Quaternion localRot, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos; go.transform.localRotation = localRot;
        var t = go.AddComponent<TextMeshPro>();
        t.font = jpFont;
        t.rectTransform.sizeDelta = size;
        t.alignment = TextAlignmentOptions.Center;
        t.enableAutoSizing = true; t.fontSizeMin = 0.2f; t.fontSizeMax = 20f;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.text = "水";
        t.color = Color.white;
        return t;
    }

    static ParticleSystem Sparks(Transform parent, Color c)
    {
        var go = new GameObject("Burst");
        go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false; main.loop = false; main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.06f);
        main.startColor = new ParticleSystem.MinMaxGradient(c * 2f, Color.white * 1.5f);
        main.gravityModifier = 0.15f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 80;
        var em = ps.emission; em.rateOverTime = 0f; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 60) });
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(0.15f, 0.45f, 0.02f);
        var col = ps.colorOverLifetime; col.enabled = true;
        var grad = new Gradient(); grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = grad;
        var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = sparkMat; r.shadowCastingMode = ShadowCastingMode.Off;
        return ps;
    }

    static Material AdditiveMaterial(string name)
    {
        string path = Gen + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(m, path); }
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 2f);              // transparent, additif
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.One);
        m.SetFloat("_ZWrite", 0f); m.SetFloat("_ColorMode", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        // Intensité HDR : le bloom fait rayonner le faisceau et les étincelles
        m.SetColor("_BaseColor", new Color(3f, 3f, 3f, 1f));
        m.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(m);
        return m;
    }
}
