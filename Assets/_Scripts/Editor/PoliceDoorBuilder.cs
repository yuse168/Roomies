#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unity.Netcode;

/// <summary>
/// 警察署の入口の開く扉（Codex 2026/12/08 #2、見た目の仕上げ 2026/12/08）。
/// プレハブ Assets/_Prefabs/Facilities/PoliceDoor.prefab：
///  ルート … NetworkObject・DoorInteract（蝶番の位置。正面 = -Z が通りの側）
///  Pivot_Door … DoorInteract が回す軸。閉じたときの当たり判定（BoxCollider）
///  Pivot_Door/Visual … 扉の板・窓（カーテンの絵の町の素材）・取っ手・けり板。元の外壁の扉（RoomiesTownRebuild の Kind.Door）と同じ寸法・素材
/// 元の外壁の扉は動かない見た目だったので、外壁の表では Kind.Doorway（枠と段だけ）にし、
/// すでにまとめたメッシュ（Town jail/Combined）からは扉の板・窓・取っ手の三角形だけを外す（RemoveStaticLeaf）。
/// </summary>
public static class PoliceDoorBuilder
{
    const string ScenePath = "Assets/_Scenes/GameRoom.unity";
    const string PrefabPath = "Assets/_Prefabs/Facilities/PoliceDoor.prefab";
    const string Report = @"D:\Bonchan\Roomies_save_reports\design_20261208\police_door_check.txt";

    // 元の外壁の扉と同じ寸法（RoomiesTownRebuild.JailStation：入口 x 2.2〜3.5・高さ 2.4、枠 0.07）
    const float LeafW = 1.16f, LeafH = 2.33f, LeafT = .05f;
    /// <summary>蝶番の位置（ワールド）。扉の板は外壁の面から 0.25m 奥（元の扉と同じ）。</summary>
    static readonly Vector3 Hinge = new Vector3(2.27f, 0f, 13.455f);
    /// <summary>外す三角形の範囲（元の扉の板・窓・取っ手。枠と段は残る）。</summary>
    static readonly Bounds StaticLeaf = new Bounds(new Vector3(2.85f, 1.16f, 13.42f), new Vector3(1.2f, 2.35f, .14f));

    [MenuItem("Roomies/Police/Place Entrance Door")]
    public static void Run()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath);
        var log = new List<string>();
        BuildPrefab(log);

        // シーン：プレハブの置き場所を元の扉の位置へ。Codex の仮の板（PoliceDoor backing）は外す
        var instance = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "PoliceDoor");
        if (instance == null)
        {
            instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), scene);
            log.Add("instance created");
        }
        instance.transform.SetPositionAndRotation(Hinge, Quaternion.identity);
        var backing = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "PoliceDoor backing");
        if (backing != null) { Object.DestroyImmediate(backing); log.Add("removed PoliceDoor backing"); }

        RemoveStaticLeaf(scene, log);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Physics.SyncTransforms();
        var door = instance.GetComponent<DoorInteract>();
        var col = instance.GetComponentInChildren<BoxCollider>();
        bool hit = Physics.Raycast(new Vector3(2.85f, 1.2f, 12.6f), Vector3.forward, out var h, 1.5f) && h.collider == col;
        log.Add($"door={instance.transform.position} DoorInteract={door != null} NetworkObject={instance.GetComponent<NetworkObject>() != null} pivot={(door != null && door.doorPivot != null ? door.doorPivot.name : "none")}");
        log.Add($"closed collider on {(col != null ? col.name : "none")} rayHitDoor={hit}");
        File.WriteAllLines(Report, log);
    }

    static void BuildPrefab(List<string> log)
    {
        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            foreach (Transform child in root.transform.Cast<Transform>().ToArray()) Object.DestroyImmediate(child.gameObject);
            foreach (var c in root.GetComponents<Collider>()) Object.DestroyImmediate(c);
            var navy = Mat("town_frame_h_navy"); var glass = Mat("town_home_window_lit"); var handle = Mat("town_handle"); var dark = Mat("town_metal_dark");

            var pivot = new GameObject("Pivot_Door").transform; pivot.SetParent(root.transform, false);
            var col = pivot.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(LeafW / 2, LeafH / 2, 0); col.size = new Vector3(LeafW, LeafH, LeafT);
            var v = new GameObject("Visual").transform; v.SetParent(pivot, false);

            // 板
            Box(v, "Leaf", 0, LeafW, 0, LeafH, -LeafT / 2, LeafT / 2, navy);
            foreach (float s in new[] { -1f, 1f })   // -1 = 通りの側、+1 = 中
            {
                float f0 = s * LeafT / 2, f1 = s * (LeafT / 2 + .012f), f2 = s * (LeafT / 2 + .004f);
                // 窓（元の扉：x .12〜1.04、y 1.0〜2.19）と、まわりの縁
                Box(v, "Window glazing", .12f, 1.04f, 1.0f, 2.19f, f0, f2, glass);
                Box(v, "Window trim", .08f, 1.08f, .96f, 1.0f, f0, f1, navy);
                Box(v, "Window trim", .08f, 1.08f, 2.19f, 2.23f, f0, f1, navy);
                Box(v, "Window trim", .08f, .12f, 1.0f, 2.19f, f0, f1, navy);
                Box(v, "Window trim", 1.04f, 1.08f, 1.0f, 2.19f, f0, f1, navy);
                // 窓の下の飾りの縁（へこんだ板に見えるように 4 本）
                Box(v, "Panel moulding", .16f, 1.0f, .78f, .81f, f0, f1, navy);
                Box(v, "Panel moulding", .16f, 1.0f, .24f, .27f, f0, f1, navy);
                Box(v, "Panel moulding", .16f, .19f, .27f, .78f, f0, f1, navy);
                Box(v, "Panel moulding", .97f, 1.0f, .27f, .78f, f0, f1, navy);
                // けり板
                Box(v, "Kick plate", .04f, LeafW - .04f, .02f, .17f, f0, s * (LeafT / 2 + .003f), dark);
                // 取っ手（蝶番の反対の端）：台座と横向きのレバー
                Box(v, "Handle plate", LeafW - .15f, LeafW - .09f, .9f, 1.12f, f0, s * (LeafT / 2 + .01f), handle);
                Box(v, "Handle lever", LeafW - .27f, LeafW - .1f, 1.02f, 1.05f, s * (LeafT / 2 + .03f), s * (LeafT / 2 + .055f), handle);
                Box(v, "Handle neck", LeafW - .13f, LeafW - .11f, 1.015f, 1.055f, s * (LeafT / 2 + .01f), s * (LeafT / 2 + .03f), handle);
            }
            // 蝶番（3 つ）
            foreach (float y in new[] { .25f, 1.15f, 2.05f })
                Box(v, "Hinge", -.015f, .02f, y, y + .12f, -LeafT / 2 - .006f, LeafT / 2 + .006f, dark);

            var door = root.GetComponent<DoorInteract>();
            door.doorPivot = pivot;
            door.openAngle = 90f;
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            log.Add("prefab rebuilt: Pivot_Door + Visual");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    /// <summary>
    /// まとめた警察署のメッシュから、元の扉の板・窓・取っ手（StaticLeaf の中に全部の頂点がある三角形）を外す。
    /// メッシュのアセットをその場で書き換えるので、町のプレハブとシーンの参照は変わらない。何度実行しても同じ結果。
    /// </summary>
    internal static void RemoveStaticLeaf(UnityEngine.SceneManagement.Scene scene, List<string> log)
    {
        var art = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Roomies_EnvironmentArt");
        var combined = art != null ? art.transform.Find("Town jail/Combined") : null;
        if (combined == null) { log.Add("Town jail/Combined not found"); return; }
        var done = new HashSet<Mesh>();
        foreach (var mf in combined.GetComponentsInChildren<MeshFilter>(true))
        {
            var mesh = mf.sharedMesh;
            if (mesh == null || !done.Add(mesh) || !mf.GetComponent<Renderer>().bounds.Intersects(StaticLeaf)) continue;
            var m = mf.transform.localToWorldMatrix;
            var verts = mesh.vertices;
            var world = verts.Select(p => m.MultiplyPoint3x4(p)).ToArray();
            bool Inside(Vector3 p) => StaticLeaf.Contains(p);
            int removed = 0;
            for (int sub = 0; sub < mesh.subMeshCount; sub++)
            {
                var tris = mesh.GetTriangles(sub);
                var keep = new List<int>(tris.Length);
                for (int i = 0; i + 2 < tris.Length; i += 3)
                {
                    if (Inside(world[tris[i]]) && Inside(world[tris[i + 1]]) && Inside(world[tris[i + 2]])) { removed++; continue; }
                    keep.Add(tris[i]); keep.Add(tris[i + 1]); keep.Add(tris[i + 2]);
                }
                if (keep.Count != tris.Length) mesh.SetTriangles(keep, sub, false);
            }
            if (removed > 0) { mesh.RecalculateBounds(); EditorUtility.SetDirty(mesh); }
            log.Add($"{mf.name}: mesh {mesh.name} ({AssetDatabase.GetAssetPath(mesh)}) removed {removed} tris");
        }
    }

    static Material Mat(string name)
    {
        var guid = AssetDatabase.FindAssets(name + " t:Material", new[] { "Assets/_Materials/Templates/Variants" })
            .FirstOrDefault(g => Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(g)) == name);
        return guid != null ? AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid)) : null;
    }

    static void Box(Transform p, string name, float x0, float x1, float y0, float y1, float z0, float z1, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(p, false);
        go.transform.localPosition = new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2);
        go.transform.localScale = new Vector3(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), Mathf.Abs(z1 - z0));
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }
}
#endif
