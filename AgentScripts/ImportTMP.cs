using UnityEditor;
TMPro.TMP_PackageResourceImporter.ImportResources(true, false, false);
await Wait.Until(() => AssetDatabase.IsValidFolder("Assets/TextMesh Pro"));
AssetDatabase.Refresh();
return string.Join(", ", AssetDatabase.FindAssets("t:TMP_FontAsset", new[] { "Assets" }));
