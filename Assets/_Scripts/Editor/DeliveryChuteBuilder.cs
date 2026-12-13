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
        var basePos = new Vector3(spawn.position.x, 0f, spawn.position.z);
        spawn.position = basePos + Vector3.up * 5.45f;
        so.FindProperty("spawnHeight").floatValue = 0f;
        so.FindProperty("spawnJitter").vector2Value = new Vector2(.65f,.65f);
        so.ApplyModifiedPropertiesWithoutUndo();
        // 筒・受け台の見た目と受け台の当たり判定は、決まりの形のプレハブ（2026/12/08。RoomiesDeliveryFinishBuilder）
        string placed = RoomiesDeliveryFinishBuilder.PlaceChute(scene);
        Physics.SyncTransforms();
        bool hit = Physics.Raycast(spawn.position, Vector3.down, out var h, 10f, ~0, QueryTriggerInteraction.Ignore);
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        File.WriteAllText(@"D:\Bonchan\Roomies_save_reports\fix_20261208\delivery_chute_check.txt", $"spawn={spawn.position} height=0 jitter=(.65,.65)\n{placed}\ndownward first hit={(hit ? h.collider.name : "none")} y={(hit ? h.point.y : 0f)}\n");
    }
}
#endif
