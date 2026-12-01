using UnityEditor; using UnityEngine;
await Wait.Until(() => { SceneView.RepaintAll(); UnityEditorInternal.InternalEditorUtility.RepaintAllViews(); return !ShaderUtil.anythingCompiling; });
return "shaders ok";
