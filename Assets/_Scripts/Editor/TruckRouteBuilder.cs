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
            (new Vector3(-34f, start.y, 0f), -90f),
            (new Vector3(-38f, start.y, 0f), -90f)
        };
        for (int i=0;i<poses.Length;i++)
        {
            var point = new GameObject($"Waypoint {i+1}").transform;
            point.SetParent(root.transform,false); point.SetPositionAndRotation(poses[i].Item1,Quaternion.Euler(0,poses[i].Item2,0)); points[i]=point;
        }
        var gate = new GameObject("Gate pivot").transform;
        gate.SetParent(root.transform,false); gate.position = new Vector3(-30f,0f,0f);
        var leaf = GameObject.CreatePrimitive(PrimitiveType.Cube);
        leaf.name="Gate leaf"; leaf.transform.SetParent(gate,false);
        leaf.transform.localPosition = new Vector3(0f,2f,0f); leaf.transform.localScale = new Vector3(.25f,4f,7.6f);
        var mat=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Materials/Templates/Variants/PaintedMetal/Town/town_frame_h_navy.mat");
        if(mat!=null) leaf.GetComponent<Renderer>().sharedMaterial=mat;
        var so = new SerializedObject(truck);
        var array=so.FindProperty("driveWaypoints"); array.arraySize=points.Length;
        for(int i=0;i<points.Length;i++) array.GetArrayElementAtIndex(i).objectReferenceValue=points[i];
        so.FindProperty("gatePivot").objectReferenceValue=gate;
        so.FindProperty("driveSeconds").floatValue=20f;
        so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(truck);
        Physics.SyncTransforms();
        var lines=points.Select((p,i)=>$"point {i+1}: {p.position} yaw={p.eulerAngles.y}").ToList();
        lines.Add($"gate={gate.position}, collider={leaf.GetComponent<BoxCollider>() != null}, network control=DeliveryTruck");
        var boundary=scene.GetRootGameObjects().FirstOrDefault(g=>g.name=="Roomies_Boundary");
        lines.Add($"existing boundary={boundary != null}, colliders={(boundary != null ? boundary.GetComponentsInChildren<Collider>().Length : 0)}");
        File.WriteAllLines(@"D:\Bonchan\Roomies_save_reports\fix_20261208\truck_route_check.txt",lines);
    }
}
#endif
