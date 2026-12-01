// Exclut WebGL du niveau de qualité « PC » (renderer Forward+), pour que le build web n'utilise que « Mobile » (Forward).
using UnityEditor; using UnityEngine;
public static class QualityWebGL
{
    public static string Apply()
    {
        var qs = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0];
        var so = new SerializedObject(qs);
        var levels = so.FindProperty("m_QualitySettings");
        string log = "";
        for (int i = 0; i < levels.arraySize; i++)
        {
            var lvl = levels.GetArrayElementAtIndex(i);
            string name = lvl.FindPropertyRelative("name").stringValue;
            var ex = lvl.FindPropertyRelative("excludedTargetPlatforms");
            if (name != "PC") { log += name + " inchangé\n"; continue; }
            bool has = false;
            for (int j = 0; j < ex.arraySize; j++) if (ex.GetArrayElementAtIndex(j).stringValue == "WebGL") has = true;
            if (!has) { ex.InsertArrayElementAtIndex(ex.arraySize); ex.GetArrayElementAtIndex(ex.arraySize - 1).stringValue = "WebGL"; }
            log += name + " : WebGL exclu\n";
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        return log;
    }
}
