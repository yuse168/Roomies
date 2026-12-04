#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// メインの部屋の作り直し（2026/12/04 ゆせさんの依頼）：
///  ・天井を高くする（床から 2.65m → 3.25m）。家のプレハブの壁・屋根の当たり判定・梁、外まわりの家（2 階の壁・屋根・煙突）、
///    部屋の作り直し（RoomiesRoomRestyleBuilder の Ceiling）を、同じ <see cref="CeilingRaise"/> で上げる。窓・ドアの高さは変えない。
///  ・最初の部屋はシンプルに（家具を買って並べる楽しみを優先）：GameRoom の部屋は PC の机だけ。タイトルの部屋は前のまま。
///    どれを置くかは RoomiesRoomRestyleBuilder の <c>simpleRoom</c>（GameRoom のときだけ true）。
/// メニュー：
///   Roomies/Room/1 Raise Ceiling (House Prefab) … 町のプレハブ（RoomiesNeighborhood）の家の壁・屋根・梁の高さを合わせる（何度実行しても同じ）
///   Roomies/Room/All (GameRoom + Title)         … 1 → 外まわりの家（Rebuild/2 Main House）→ GameRoom の部屋 → 照り返し → 朝と夜の明かり → タイトルの部屋 → 照り返し
/// </summary>
internal static class RoomiesRoomSimple
{
    /// <summary>天井を上げる量（m）。前の天井は床から 2.65m。</summary>
    internal const float CeilingRaise = .6f;

    const string NeighborhoodPrefab = "Assets/_Prefabs/Environment/RoomiesNeighborhood.prefab";
    const string HouseGroup = "Shared house - lounge and terrace";
    const string GameRoomPath = "Assets/_Scenes/GameRoom.unity";
    const string GameRoomUIPath = "Assets/_Scenes/GameRoomUI.unity";
    const string MenuPath = "Assets/_Scenes/MainMenuSteam.unity";

    [MenuItem("Roomies/Room/1 Raise Ceiling (House Prefab)")]
    internal static void RaiseCeiling()
    {
        const float R = CeilingRaise;
        var root = PrefabUtility.LoadPrefabContents(NeighborhoodPrefab);
        try
        {
            var house = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == HouseGroup);
            if (house == null) { Debug.LogError("[Room] 家のグループが無い：" + HouseGroup); return; }
            int n = 0;
            foreach (var t in house.GetComponentsInChildren<Transform>(true))
            {
                // 前の値（RoomiesEnvironmentBuilder.House の数字）から決めるので、何度実行しても同じ
                switch (t.name)
                {
                    case "Top wall":            // 窓の上の壁：上の端だけ上げる（窓の高さは変えない）
                        Set(t, y: 2.4f + R / 2f, sy: .4f + R); n++; break;
                    case "Front left wall":
                    case "Front right pier":
                        Set(t, y: 4.55f + R / 2f, sy: 2.6f + R); n++; break;
                    case "House roof": Set(t, y: 6.02f + R); n++; break;
                    case "Roof cap": Set(t, y: 6.17f + R); n++; break;
                    case "Ceiling beam": Set(t, y: 5.82f + R); n++; break;
                    case "Ceiling diffuser": Set(t, y: 5.86f + R); n++; break;
                    case "Warm ceiling light": Set(t, y: 5.55f + R); n++; break;
                }
            }
            // ドアの上（まぐさの上）の壁：前は屋根まで 0。上げた分だけ壁を足す
            var left = house.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Front left wall");
            var upper = house.Find("Upper door wall");
            if (upper == null && left != null)
            {
                upper = Object.Instantiate(left.gameObject, house).transform;
                upper.name = "Upper door wall";
            }
            if (upper != null)
            {
                upper.localPosition = new Vector3(20.55f, 5.85f + R / 2f, 13.83f);
                upper.localRotation = Quaternion.identity;
                upper.localScale = new Vector3(2.35f, R, .16f);
                n++;
            }
            PrefabUtility.SaveAsPrefabAsset(root, NeighborhoodPrefab);
            Debug.Log($"[Room] 天井を {R}m 上げた（家の部品 {n} 個）");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static void Set(Transform t, float? y = null, float? sy = null)
    {
        var p = t.localPosition;
        if (y.HasValue) t.localPosition = new Vector3(p.x, y.Value, p.z);
        var s = t.localScale;
        if (sy.HasValue) t.localScale = new Vector3(s.x, sy.Value, s.z);
    }

    [MenuItem("Roomies/Room/All (GameRoom + Title)")]
    internal static void All()
    {
        RaiseCeiling();
        RoomiesTownRebuild.BuildMainHouse();
        EditorSceneManager.OpenScene(GameRoomPath, OpenSceneMode.Single);
        EditorSceneManager.OpenScene(GameRoomUIPath, OpenSceneMode.Additive);
        RoomiesRoomRestyleBuilder.Build();
        RoomiesMaterialFinishBuilder.ApplyLightBounce();
        RoomiesMaterialFinishBuilder.BuildTimeOfDay();
        EditorSceneManager.SaveOpenScenes();
        var menu = EditorSceneManager.OpenScene(MenuPath, OpenSceneMode.Single);
        RoomiesRoomRestyleBuilder.BuildTitle();
        RoomiesMaterialFinishBuilder.ApplyLightBounce();
        EditorSceneManager.SaveScene(menu);
        EditorSceneManager.OpenScene(GameRoomPath, OpenSceneMode.Single);
        EditorSceneManager.OpenScene(GameRoomUIPath, OpenSceneMode.Additive);
        Debug.Log("[Room] ALL OK");
    }
}
#endif
