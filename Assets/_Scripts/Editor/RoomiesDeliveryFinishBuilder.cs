#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Art = RoomiesCasinoArt;

/// <summary>
/// 配達まわりの仕上げ（2026/12/08）。Codex が仮の箱で置いた「大通りのゲート」と「箱が落ちてくる筒・受け台」を、
/// 決まりの形のプレハブ（ルートに当たり判定、Visual に見た目、動く板は Pivot_Gate）にして置き直す。
///  1 Build Prefabs        … Assets/_Prefabs/Delivery/DeliveryGate.prefab・DeliveryChute.prefab を作る
///  2 Place In Open Scene  … GameRoom の仮の物と入れ替える（トラックの gatePivot をつなぎ直す。箱の出る位置・受け台の当たり判定は前と同じ）
/// 形と色は RoomiesCasinoArt.DeliveryFinish.cs。
/// </summary>
public static class RoomiesDeliveryFinishBuilder
{
    internal const string GatePrefabPath = "Assets/_Prefabs/Delivery/DeliveryGate.prefab";
    internal const string ChutePrefabPath = "Assets/_Prefabs/Delivery/DeliveryChute.prefab";
    const string Report = @"D:\Bonchan\Roomies_save_reports\design_20261208\delivery_finish_check.txt";

    /// <summary>受け台の当たり判定（Codex の仮の受け台と同じ：足元から .43 の高さ、4×.2×4、z のまわりに 7°）。</summary>
    internal static readonly Vector3 TrayCenter = new Vector3(0, .43f, 0), TraySize = new Vector3(4f, .2f, 4f);
    internal const float TrayTilt = 7f;
    /// <summary>筒の口（箱の出る位置 5.45 より少し下。箱は筒の中で生まれて、口から落ちる）と、上の端（上の階の床の板 y 8.23 の中へ入れる。元の Demo の筒 pCylinder1 を包む）。</summary>
    internal const float ChuteMouth = 4.85f, ChuteTop = 8.35f;

    [MenuItem("Roomies/Delivery/Finish/1 Build Prefabs")]
    public static void BuildPrefabs()
    {
        Directory.CreateDirectory("Assets/_Prefabs/Delivery");
        // 寸法つきの名前だった試しの形を片付ける（2026/12/08 の作業中に作った物）
        Art.RemoveMeshes(n => n.StartsWith("delivery_chute_tube_") || n.StartsWith("delivery_chute_legs_"));
        Art.Begin();
        BuildGatePrefab();
        BuildChutePrefab();
        Art.End();
        AssetDatabase.SaveAssets();
    }

    static void BuildGatePrefab()
    {
        var root = new GameObject("DeliveryGate");
        try
        {
            // 柱の当たり判定（ルート）
            float w = Art.GateWidth / 2;
            foreach (float s in new[] { -1f, 1f })
            {
                var c = root.AddComponent<BoxCollider>();
                c.center = new Vector3(s * (w + .22f), Art.GatePostHeight / 2, 0); c.size = new Vector3(.44f, Art.GatePostHeight, .6f);
            }
            var visual = Child(root.transform, "Visual");
            Art.Place(visual, "Frame", Art.GateFrame());
            // 動く板：DeliveryTruck が Pivot_Gate だけを上下させる
            var pivot = Child(root.transform, "Pivot_Gate");
            var leafCol = pivot.gameObject.AddComponent<BoxCollider>();
            leafCol.center = new Vector3(0, Art.GateHeight / 2, 0); leafCol.size = new Vector3(Art.GateWidth, Art.GateHeight, .25f);
            Art.Place(Child(pivot, "Visual"), "Leaf", Art.GateLeaf());
            PrefabUtility.SaveAsPrefabAsset(root, GatePrefabPath);
        }
        finally { Object.DestroyImmediate(root); }
    }

    static void BuildChutePrefab()
    {
        var root = new GameObject("DeliveryChute");
        try
        {
            // 受け台の当たり判定（ルートの子。見た目は Visual の中）
            var tray = new GameObject("Tray collider").transform;
            tray.SetParent(root.transform, false);
            tray.localPosition = TrayCenter; tray.localRotation = Quaternion.Euler(0, 0, TrayTilt); tray.localScale = TraySize;
            tray.gameObject.AddComponent<BoxCollider>();
            var visual = Child(root.transform, "Visual");
            var trayArt = Art.Place(visual, "Tray", Art.ChuteTray(), TrayCenter);
            trayArt.transform.localRotation = Quaternion.Euler(0, 0, TrayTilt);
            // 脚：傾いた板の下の面の高さに合わせる
            float[] xs = { -1.7f, 0f, 1.7f };
            var rot = Quaternion.Euler(0, 0, TrayTilt);
            float[] bottoms = xs.Select(x => (TrayCenter + rot * new Vector3(x / Mathf.Cos(TrayTilt * Mathf.Deg2Rad), -TraySize.y / 2, 0)).y).ToArray();
            Art.Place(visual, "Tray legs", Art.ChuteTrayLegs(xs, bottoms));
            Art.Place(visual, "Tube", Art.ChuteTube(ChuteMouth, ChuteTop));
            Art.Place(visual, "Floor mark", Art.ChuteFloorMark(), new Vector3(0, .112f, 0), 0, false, false);   // 床（Demo の箱）の上面 0.10 の少し上
            // 箱が出る位置の目印（DeliveryZone の boxSpawnPoint とそろえる。スクリプトからは使わない）
            Child(root.transform, "Anchor_Drop").localPosition = new Vector3(0, 5.45f, 0);
            PrefabUtility.SaveAsPrefabAsset(root, ChutePrefabPath);
        }
        finally { Object.DestroyImmediate(root); }
    }

    [MenuItem("Roomies/Delivery/Finish/2 Place In Open Scene")]
    public static void PlaceInOpenScene()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.name != "GameRoom") scene = EditorSceneManager.OpenScene("Assets/_Scenes/GameRoom.unity");
        var lines = new System.Collections.Generic.List<string>();
        lines.Add(PlaceGate(scene));
        lines.Add(PlaceChute(scene));
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        File.WriteAllLines(Report, lines);
    }

    /// <summary>仮の Gate pivot（箱）を外し、ゲートのプレハブを置いて、トラックの gatePivot をつなぎ直す。</summary>
    internal static string PlaceGate(Scene scene)
    {
        var truck = Object.FindFirstObjectByType<DeliveryTruck>();
        var route = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Truck departure route");
        if (truck == null || route == null) return "gate: truck or route not found";
        var so = new SerializedObject(truck);
        var prop = so.FindProperty("gatePivot");
        var oldPivot = prop.objectReferenceValue as Transform;
        Vector3 at = oldPivot != null && oldPivot.name == "Gate pivot" ? oldPivot.position : new Vector3(-40.8f, 0f, 0f);
        if (oldPivot != null && oldPivot.name == "Gate pivot") Object.DestroyImmediate(oldPivot.gameObject);
        var old = route.transform.Find("DeliveryGate"); if (old != null) Object.DestroyImmediate(old.gameObject);
        var gate = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(GatePrefabPath), scene);
        gate.transform.SetParent(route.transform, false);
        // 道は x の向き。ゲートの板（ローカル x）を道の幅（z）に向ける
        gate.transform.SetPositionAndRotation(at, Quaternion.Euler(0, 90, 0));
        var pivot = gate.transform.Find("Pivot_Gate");
        prop.objectReferenceValue = pivot;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(truck);
        return $"gate at {gate.transform.position} yaw 90, truck.gatePivot={pivot?.name}";
    }

    /// <summary>仮の「Delivery chute placeholder」を外し、シュートのプレハブを同じ足元に置く（受け台の当たり判定は同じ位置・向き・大きさ）。</summary>
    internal static string PlaceChute(Scene scene)
    {
        var zone = Object.FindFirstObjectByType<DeliveryZone>();
        var spawn = zone != null ? new SerializedObject(zone).FindProperty("boxSpawnPoint").objectReferenceValue as Transform : null;
        if (spawn == null) return "chute: boxSpawnPoint not found";
        var basePos = new Vector3(spawn.position.x, 0f, spawn.position.z);
        var placeholder = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Delivery chute placeholder");
        string before = "";
        if (placeholder != null)
        {
            var oldTray = placeholder.transform.Find("Receiving tray");
            if (oldTray != null) before = $"old tray {oldTray.position} {oldTray.eulerAngles} {oldTray.lossyScale}";
            Object.DestroyImmediate(placeholder);
        }
        var oldChute = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "DeliveryChute"); if (oldChute != null) Object.DestroyImmediate(oldChute);
        var chute = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ChutePrefabPath), scene);
        chute.transform.SetPositionAndRotation(basePos, Quaternion.identity);
        var tray = chute.transform.Find("Tray collider");
        return $"chute at {basePos}; new tray {tray.position} {tray.eulerAngles} {tray.lossyScale}; {before}; spawn {spawn.position}";
    }

    static Transform Child(Transform parent, string name)
    {
        var t = new GameObject(name).transform; t.SetParent(parent, false); return t;
    }
}
#endif
