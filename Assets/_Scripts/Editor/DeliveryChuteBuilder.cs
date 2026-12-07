#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class DeliveryChuteBuilder
{
    [MenuItem("Roomies/Delivery/Place Chute")]
    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene("Assets/_Scenes/GameRoom.unity");
        var zone = Object.FindFirstObjectByType<DeliveryZone>();
        if (zone == null) throw new System.Exception("DeliveryZone not found");
        var so = new SerializedObject(zone);
        var spawn = so.FindProperty("boxSpawnPoint").objectReferenceValue as Transform;
        if (spawn == null) throw new System.Exception("boxSpawnPoint not assigned");
        var old = GameObject.Find("Delivery chute placeholder"); if (old != null) Object.DestroyImmediate(old);
        var root = new GameObject("Delivery chute placeholder");
        var basePos = new Vector3(spawn.position.x, 0f, spawn.position.z);
        spawn.position = basePos + Vector3.up * 5.45f;
        so.FindProperty("spawnHeight").floatValue = 0f;
        so.FindProperty("spawnJitter").vector2Value = new Vector2(.65f,.65f);
        so.ApplyModifiedPropertiesWithoutUndo();
        var tube = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        tube.name = "Tube visual"; tube.transform.SetParent(root.transform, false);
        tube.transform.position = basePos + Vector3.up * 6.15f;
        tube.transform.localScale = new Vector3(2.8f,.3f,2.8f);
        Object.DestroyImmediate(tube.GetComponent<Collider>());
        var tray = GameObject.CreatePrimitive(PrimitiveType.Cube);
        tray.name = "Receiving tray"; tray.transform.SetParent(root.transform, false);
        tray.transform.position = basePos + Vector3.up * .43f;
        tray.transform.localScale = new Vector3(4f,.2f,4f);
        tray.transform.rotation = Quaternion.Euler(0,0,7);
        Physics.SyncTransforms();
        bool hit = Physics.Raycast(spawn.position, Vector3.down, out var h, 10f, ~0, QueryTriggerInteraction.Ignore);
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        File.WriteAllText(@"D:\Bonchan\Roomies_save_reports\fix_20261208\delivery_chute_check.txt", $"spawn={spawn.position} height=0 jitter=(.65,.65)\ntube bottom={tube.transform.position.y - tube.transform.localScale.y}\ntray={tray.transform.position} collider={tray.GetComponent<BoxCollider>() != null} angle={tray.transform.eulerAngles}\ndownward first hit={(hit ? h.collider.name : "none")} y={(hit ? h.point.y : 0f)}\n");
    }
}
#endif
