// Végétation stylisée Holotna « Mountain » (Asset Store, licence standard) : outils partagés par les
// générateurs AgentScripts/DressTrees.cs et AgentScripts/DressIsland.cs.
// - Les matériaux du package ne sont jamais modifiés : on en fait des copies dans Art/Generated/Holotna.
// - Les prefabs sont instanciés (LODGroup conservé) puis débarrassés de leurs collisions :
//   le jeu garde ses propres collisions (troncs du blockout), le feuillage ne doit rien bloquer.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace KiriNoShima.EditorTools
{
    public static class HolotnaVegetation
    {
        public const string Root = "Assets/Holotna/Mountain";
        public const string MatDir = "Assets/_Project/Art/Generated/Holotna";

        public static GameObject Prefab(string name) =>
            AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Prefabs/{name}.prefab");

        /// <summary>Copie (ou met à jour) un matériau du package, puis applique les réglages donnés.</summary>
        public static Material Mat(string copyName, string source, System.Action<Material> tune = null)
        {
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/_Project/Art/Generated", "Holotna");
            var src = AssetDatabase.LoadAssetAtPath<Material>($"{Root}/Materials/{source}.mat");
            string path = $"{MatDir}/{copyName}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(src); AssetDatabase.CreateAsset(m, path); }
            else m.CopyPropertiesFromMaterial(src);
            m.enableInstancing = true;
            // Rochers : couleur avec le relief « cuit » (sinon, à l'ombre, la carte de normales ne se voit plus et la pierre paraît lisse)
            if (source.StartsWith("Rock01") && m.HasProperty("_Albedo")) { var relief = RockReliefAlbedo(); if (relief != null) m.SetTexture("_Albedo", relief); }
            tune?.Invoke(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>
        /// Copie de Rock01_ALB où le relief de Rock01_NRM est ajouté à la couleur (lumière douce venant d'en haut à gauche,
        /// creux assombris). Générée une fois dans Assets/_Project/Art/Generated ; le fichier du pack n'est pas modifié.
        /// </summary>
        public static Texture2D RockReliefAlbedo()
        {
            const string dst = "Assets/_Project/Art/Generated/T_Rock01_Relief.png";
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(dst);
            if (t != null) return t;
            string alb = $"{Root}/Textures/Rock01_ALB.png", nrm = $"{Root}/Textures/Rock01_NRM.png";
            if (!System.IO.File.Exists(alb) || !System.IO.File.Exists(nrm)) return null;
            var a = new Texture2D(2, 2, TextureFormat.RGBA32, false); a.LoadImage(System.IO.File.ReadAllBytes(alb));
            var n = new Texture2D(2, 2, TextureFormat.RGBA32, false); n.LoadImage(System.IO.File.ReadAllBytes(nrm));
            int w = a.width, h = a.height;
            var ap = a.GetPixels(); var np = n.width == w && n.height == h ? n.GetPixels() : null;
            var light = new Vector3(-0.45f, 0.55f, 0.7f).normalized;
            var outp = new Color[ap.Length];
            for (int i = 0; i < ap.Length; i++)
            {
                float k = 1f;
                if (np != null)
                {
                    var nn = new Vector3(np[i].r * 2f - 1f, np[i].g * 2f - 1f, np[i].b * 2f - 1f).normalized;
                    float l = Mathf.Clamp01(Vector3.Dot(nn, light));
                    float cav = Mathf.Clamp01(nn.z);
                    k = Mathf.Lerp(0.6f, 1.12f, l) * Mathf.Lerp(0.75f, 1f, cav * cav);
                }
                var c = ap[i] * k; c.a = ap[i].a; outp[i] = c;
            }
            var o = new Texture2D(w, h, TextureFormat.RGBA32, true); o.SetPixels(outp); o.Apply();
            System.IO.File.WriteAllBytes(dst, o.EncodeToPNG());
            Object.DestroyImmediate(a); Object.DestroyImmediate(n); Object.DestroyImmediate(o);
            AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceSynchronousImport);
            if (AssetImporter.GetAtPath(dst) is TextureImporter ti) { ti.maxTextureSize = 1024; ti.SaveAndReimport(); }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(dst);
        }

        /// <summary>Instancie un prefab, retire ses collisions et remplace ses matériaux (par nom de matériau source).</summary>
        public static GameObject Place(string prefab, Transform parent, string name, Vector3 pos, float yaw, Vector3 scale,
            Dictionary<string, Material> remap, bool castShadows = true)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Prefab(prefab), parent);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = name;
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            go.transform.localScale = scale;
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] != null && remap != null && remap.TryGetValue(mats[i].name, out var m)) mats[i] = m;
                r.sharedMaterials = mats;
                r.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                // Feuillage animé par le vent : éclairé par les sondes, pas par les lightmaps
                r.receiveGI = ReceiveGI.LightProbes;
            }
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject,
                    StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            return go;
        }

        // Couleurs accordées au terrain et au soleil doré de l'île. Le vent garde les valeurs du package :
        // il est calculé dans l'espace de l'objet (hauteur du sommet au-dessus du pivot), donc ces objets
        // ne doivent JAMAIS être fusionnés (sinon la flexion dépend de l'altitude : traînées de plusieurs mètres).
        public static void TuneGrass(Material m)
        {
            // Vert vif et légèrement varié (référence References/herbes.png), un peu plus sombre que la pointe
            var c = m.name.EndsWith("A") ? new Color(0.36f, 0.66f, 0.14f) : m.name.EndsWith("B") ? new Color(0.3f, 0.6f, 0.12f) : new Color(0.42f, 0.7f, 0.17f);
            if (m.HasProperty("_Color") && m.name.Contains("Grass")) m.SetColor("_Color", c);
        }

        /// <summary>Lupins : bleu ciel (Flower01A) ou lavande (Flower01B), tiges vertes.</summary>
        public static void TuneFlower(Material m)
        {
            m.SetColor("_Primary_Color", m.name.EndsWith("A") ? new Color(0.25f, 0.66f, 0.98f) : new Color(0.62f, 0.45f, 0.98f));
            m.SetColor("_Secondary_Color", new Color(0.26f, 0.52f, 0.1f));
        }

        public static void TuneBush(Material m)
        {
            m.SetColor("_Primary_Color", new Color(0.2f, 0.43f, 0.09f));
            m.SetColor("_Secondary_Color", new Color(0.3f, 0.27f, 0.16f));
        }

        /// <summary>Raccourcit les distances des LOD (petits objets : herbe, fleurs).</summary>
        public static void ScaleLods(GameObject go, float factor)
        {
            var lg = go.GetComponent<LODGroup>(); if (lg == null) return;
            var lods = lg.GetLODs();
            for (int i = 0; i < lods.Length; i++) lods[i].screenRelativeTransitionHeight = Mathf.Clamp01(lods[i].screenRelativeTransitionHeight * factor);
            lg.SetLODs(lods);
        }
    }
}
