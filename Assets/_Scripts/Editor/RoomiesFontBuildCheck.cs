#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

// Process build scene copies only; never save the user's open scenes.
public sealed class RoomiesFontBuildCheck : IProcessSceneWithReport
{
    public int callbackOrder => 0;

    public void OnProcessScene(Scene scene, BuildReport report)
    {
        foreach (var root in scene.GetRootGameObjects())
        foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
        {
            if (text.font == null) continue;
            var serialized = new SerializedObject(text);
            var cached = serialized.FindProperty("m_fontMaterial");
            var material = cached?.objectReferenceValue as Material;
            if (material == null || material.mainTexture == text.font.atlasTexture) continue;
            cached.objectReferenceValue = null;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log($"[FontBuildCheck] Cleared stale outline atlas: {scene.name}/{text.name}", text);
        }
    }
}
#endif
