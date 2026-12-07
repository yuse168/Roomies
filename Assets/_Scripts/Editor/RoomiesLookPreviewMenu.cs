using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

internal static class RoomiesLookPreviewMenu
{
    [MenuItem("Roomies/Effects/Add Gameplay Look To Open Scene")]
    [MenuItem("GameObject/Roomies/Gameplay Look", false, 10)]
    private static void Add()
    {
        var scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode ||
            PrefabStageUtility.GetCurrentPrefabStage() != null) return;
        var existing = scene.GetRootGameObjects()
            .SelectMany(g => g.GetComponentsInChildren<RoomiesLookPreview>(true)).FirstOrDefault();
        if (existing != null) { Selection.activeGameObject = existing.gameObject; return; }

        // Snapshot of GameRoom + DayManager.ApplySkyMaterial (2026-12-07).
        // Shared assets only: never edit profiles or skybox materials here.
        T Asset<T>(string guid) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
        var morning = new RoomiesLookPreview.Look
        {
            profile = Asset<VolumeProfile>("9f05473703d336949b2d0a5a9025cb88"),
            skybox = Asset<Material>("7416536dbe0334cfd888dd1beb75a9fb"),
            sunColor = new Color(1, .94f, .82f), sunIntensity = 1.2f,
            ambientIntensity = .9f, reflectionIntensity = .7f,
            fogColor = new Color(.62f, .74f, .88f)
        };
        var night = new RoomiesLookPreview.Look
        {
            profile = Asset<VolumeProfile>("7bf16431bf28cfb418d5f6a493c1f742"),
            skybox = Asset<Material>("9af23ba5fa5364ff598888460e0e2759"),
            sunColor = new Color(.6f, .72f, 1), sunIntensity = .25f,
            ambientIntensity = .3f, reflectionIntensity = .35f,
            fogColor = new Color(.04f, .05f, .12f)
        };
        if (morning.profile == null || night.profile == null || morning.skybox == null || night.skybox == null)
        {
            Debug.LogError("本編の Volume Profile / Skybox が見つかりません。共有アセットも取得してください。");
            return;
        }
        Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Add Gameplay Look");
        var go = new GameObject("Roomies Gameplay Look");
        SceneManager.MoveGameObjectToScene(go, scene);
        Undo.RegisterCreatedObjectUndo(go, "Add Gameplay Look");
        var volumeTarget = Undo.AddComponent<Volume>(go);
        volumeTarget.isGlobal = true; volumeTarget.priority = 100;
        var sunTarget = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Light>(true))
            .FirstOrDefault(l => l.type == LightType.Directional && l.enabled);
        if (sunTarget == null)
        {
            var sunGo = new GameObject("Preview Sun"); sunGo.transform.SetParent(go.transform, false);
            Undo.RegisterCreatedObjectUndo(sunGo, "Add Preview Sun");
            sunTarget = Undo.AddComponent<Light>(sunGo); sunTarget.type = LightType.Directional;
            sunTarget.shadows = LightShadows.Soft;
        }
        Undo.RecordObject(sunTarget, "Preview Sun"); Undo.RecordObject(sunTarget.transform, "Preview Sun");
        Undo.RecordObject(Unsupported.GetRenderSettings(), "Preview Environment");
        var preview = Undo.AddComponent<RoomiesLookPreview>(go);
        preview.Configure(morning, night, sunTarget,
            new Quaternion(.39098036f, -.25180724f, .112111814f, .87815624f),
            true, FogMode.Linear, .01f, 80, 700);
        preview.Apply();
        EditorUtility.SetDirty(preview); EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(group); Selection.activeGameObject = go; SceneView.RepaintAll();
    }
}
