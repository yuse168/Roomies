#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unity.Netcode;

public static class PoliceDoorBuilder
{
    const string ScenePath = "Assets/_Scenes/GameRoom.unity";
    const string PrefabPath = "Assets/_Prefabs/Facilities/PoliceDoor.prefab";
    const string Report = @"D:\Bonchan\Roomies_save_reports\fix_20261208\police_door_check.txt";
    [MenuItem("Roomies/Police/Place Entrance Door")]
    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var original = Object.FindObjectsByType<DoorInteract>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(d => d.name == "DoorPivot");
        if (original == null) throw new System.Exception("Existing DoorPivot was not found");
        Directory.CreateDirectory("Assets/_Prefabs/Facilities");
        var root = Object.Instantiate(original.gameObject);
        root.name = "PoliceDoor";
        foreach (Transform child in root.transform.Cast<Transform>().ToArray()) Object.DestroyImmediate(child.gameObject);
        root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var door = root.GetComponent<DoorInteract>();
        door.doorPivot = root.transform;
        door.openAngle = 90f;
        var leaf = GameObject.CreatePrimitive(PrimitiveType.Cube);
        leaf.name = "Visual";
        leaf.transform.SetParent(root.transform, false);
        leaf.transform.localPosition = new Vector3(.58f, 1.165f, 0f);
        leaf.transform.localScale = new Vector3(1.16f, 2.33f, .035f);
        var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Materials/Templates/Variants/PaintedMetal/Town/town_frame_h_navy.mat");
        if (mat != null) leaf.GetComponent<Renderer>().sharedMaterial = mat;
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        var old = GameObject.Find("PoliceDoor"); if (old != null) Object.DestroyImmediate(old);
        var oldPanel = GameObject.Find("PoliceDoor backing"); if (oldPanel != null) Object.DestroyImmediate(oldPanel);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        instance.transform.SetPositionAndRotation(new Vector3(2.27f, 0f, 13.23f), Quaternion.identity);
        var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        panel.name = "PoliceDoor backing";
        panel.transform.position = new Vector3(2.85f, 1.165f, 13.26f);
        panel.transform.localScale = new Vector3(1.16f, 2.33f, .02f);
        Object.DestroyImmediate(panel.GetComponent<Collider>());
        if (mat != null) panel.GetComponent<Renderer>().sharedMaterial = mat;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Physics.SyncTransforms();
        var component = instance.GetComponent<DoorInteract>();
        var collider = instance.GetComponentInChildren<Collider>();
        bool hit = Physics.Raycast(new Vector3(2.85f,1.2f,12.8f), Vector3.forward, out var h, 1f) && h.collider == collider;
        File.WriteAllText(Report, $"Door={instance.name} position={instance.transform.position}\nDoorInteract={component != null} NetworkObject={instance.GetComponent<NetworkObject>() != null} pivot={component.doorPivot == instance.transform}\nclosed collider={collider != null && collider.enabled} rayHitDoor={hit}\n");
        AssetDatabase.SaveAssets();
    }
}
#endif
