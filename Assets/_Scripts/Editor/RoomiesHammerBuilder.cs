#if UNITY_EDITOR
using System.Linq;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class RoomiesHammerBuilder
{
    private const string PrefabPath = "Assets/_Prefabs/Room/PlayHammer.prefab";
    private const string ScenePath = "Assets/_Scenes/GameRoom.unity";
    private static readonly Vector3 FloorPosition = new Vector3(18.4f, 3.34f, 18.3f);

    [MenuItem("Roomies/Hammer/1 Build Prefab")]
    public static void BuildPrefab()
    {
        var root = new GameObject("PlayHammer");
        try
        {
            root.AddComponent<NetworkObject>();
            root.AddComponent<NetworkTransform>();
            var body = root.AddComponent<Rigidbody>();
            var collider = root.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0f, 0.03f);
            collider.size = new Vector3(0.34f, 0.12f, 0.68f);
            var carry = root.AddComponent<CarryableObject>();
            carry.rb = body;
            carry.objectCollider = collider;
            carry.baseForwardPower = 0f;
            carry.baseUpPower = 0f;
            var carrySettings = new SerializedObject(carry);
            carrySettings.FindProperty("impactMinSpeed").floatValue = 10000f;
            carrySettings.ApplyModifiedPropertiesWithoutUndo();
            var hammer = root.AddComponent<PlayHammer>();
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            var placeholder = new GameObject("Placeholder").transform;
            placeholder.SetParent(visual, false);
            Part(placeholder, "Handle", new Vector3(0f, 0f, -0.06f), new Vector3(.085f, .085f, .52f), "Assets/_Materials/Templates/T_Wood.mat");
            Part(placeholder, "Head", new Vector3(0f, 0f, .25f), new Vector3(.34f, .12f, .13f), "Assets/_Materials/Templates/T_Metal.mat");
            var settings = new SerializedObject(hammer);
            settings.FindProperty("visual").objectReferenceValue = visual;
            settings.ApplyModifiedPropertiesWithoutUndo();
            System.IO.Directory.CreateDirectory("Assets/_Prefabs/Room");
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally { Object.DestroyImmediate(root); }
        AssetDatabase.SaveAssets();
    }

    private static void Part(Transform parent, string name, Vector3 position, Vector3 scale, string materialPath)
    {
        var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = name;
        Object.DestroyImmediate(part.GetComponent<Collider>());
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        part.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
    }

    [MenuItem("Roomies/Hammer/2 Place In Open Scene")]
    public static void PlaceInOpenScene()
    {
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        if (!scene.IsValid() || !scene.isLoaded) throw new System.InvalidOperationException("Open GameRoom first");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null) throw new System.InvalidOperationException("Build hammer prefab first");
        var existing = scene.GetRootGameObjects().Where(g => g.name == "PlayHammer").ToArray();
        foreach (var item in existing) Object.DestroyImmediate(item);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        instance.name = "PlayHammer";
        instance.transform.SetPositionAndRotation(FloorPosition, Quaternion.Euler(0f, 25f, 0f));
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new System.Exception("Could not save GameRoom");
    }

    public static void BuildAndPlaceBatch()
    {
        BuildPrefab();
        EditorSceneManager.OpenScene(ScenePath);
        PlaceInOpenScene();
        AssetDatabase.SaveAssets();
        Debug.Log("[Hammer] prefab and scene saved");
    }

    public static void CapturePlacementBatch()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        RoomiesArtAudit.Render(scene, new Vector3(18.4f, 4.8f, 16.4f), FloorPosition, "hammer-placement", width: 1400, height: 1000);
        System.IO.File.Copy("Temp/RoomiesArt/hammer-placement.png", "D:/Bonchan/Roomies_save_reports/hammer_20261209/hammer-placement.png", true);
    }
}
#endif
