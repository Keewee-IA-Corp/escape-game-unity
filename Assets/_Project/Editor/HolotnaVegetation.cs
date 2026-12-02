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
            tune?.Invoke(m);
            EditorUtility.SetDirty(m);
            return m;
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
