#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class TruckRouteBuilder
{
    [MenuItem("Roomies/Delivery/Place Departure Route")]
    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene("Assets/_Scenes/GameRoom.unity");
        var truck = Object.FindFirstObjectByType<DeliveryTruck>();
        if (truck == null) throw new System.Exception("DeliveryTruck not found");
        Place(scene, truck);
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
    }
    internal static void Place(Scene scene, DeliveryTruck truck)
    {
        var old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Truck departure route");
        if (old != null) Object.DestroyImmediate(old);
        var root = new GameObject("Truck departure route");
        SceneManager.MoveGameObjectToScene(root, scene);
        var points = new Transform[6];
        Vector3 start = truck.transform.position;
        var poses = new[] {
            (start, 0f),
            (new Vector3(start.x, start.y, 3.0f), 0f),
            (new Vector3(-6f, start.y, 0f), -90f),
            (new Vector3(-27f, start.y, 0f), -90f),
            (new Vector3(-39f, start.y, 0f), -90f),
            (new Vector3(-46f, start.y, 0f), -90f)
        };
        for (int i=0;i<poses.Length;i++)
        {
            var point = new GameObject($"Waypoint {i+1}").transform;
            point.SetParent(root.transform,false); point.SetPositionAndRotation(poses[i].Item1,Quaternion.Euler(0,poses[i].Item2,0)); points[i]=point;
        }
        // ゲートは決まりの形のプレハブ（2026/12/08。見た目と当たり判定は RoomiesDeliveryFinishBuilder が作る）
        var gateObj = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(RoomiesDeliveryFinishBuilder.GatePrefabPath), scene);
        gateObj.transform.SetParent(root.transform,false); gateObj.transform.SetPositionAndRotation(new Vector3(-40.8f,0f,0f), Quaternion.Euler(0,90,0));
        var gate = gateObj.transform.Find("Pivot_Gate");
        var leaf = gate.GetComponent<BoxCollider>();
        var so = new SerializedObject(truck);
        var array=so.FindProperty("driveWaypoints"); array.arraySize=points.Length;
        for(int i=0;i<points.Length;i++) array.GetArrayElementAtIndex(i).objectReferenceValue=points[i];
        so.FindProperty("gatePivot").objectReferenceValue=gate;
        so.FindProperty("driveSeconds").floatValue=20f;
        so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(truck);
        Physics.SyncTransforms();
        var lines=points.Select((p,i)=>$"point {i+1}: {p.position} yaw={p.eulerAngles.y}").ToList();
        lines.Add($"gate={gate.position}, collider={leaf != null}, network control=DeliveryTruck");
        var boundary=scene.GetRootGameObjects().FirstOrDefault(g=>g.name=="Roomies_Boundary");
        lines.Add($"existing boundary={boundary != null}, colliders={(boundary != null ? boundary.GetComponentsInChildren<Collider>().Length : 0)}");
        File.WriteAllLines(@"D:\Bonchan\Roomies_save_reports\fix_20261208\truck_route_check.txt",lines);
    }
}
#endif
