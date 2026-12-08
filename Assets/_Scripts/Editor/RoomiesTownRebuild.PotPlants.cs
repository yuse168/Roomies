#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// 警察署のロビーと、メインの家の玄関・階段の植木鉢（2026/12/08 ゆせさんの依頼 #13）。
/// 前は鉢の上に丸い円柱（planter_leaf）を載せていた。いまは鉢の上にふちの輪（鉢の上面＝土より 3.5cm 高い）と、葉のカード（RoomiesPlantCards）。
/// 配置ツール（JailStation・MainHouseParts）は PotPlant を呼ぶ。すでにまとめた町のプレハブには「Roomies/Nature/6 Pot Plants To Cards」で直す
/// （まとめたメッシュから丸い葉の三角形だけを外し、ふちと葉を置く。何度実行しても同じ結果）。
/// </summary>
internal static partial class RoomiesTownRebuild
{
    const float PotRimHeight = .035f;

    /// <summary>鉢の上（土の面＝鉢の上面）に、ふちの輪と葉を置く。top は鉢の上面の真ん中、r は鉢の半径。</summary>
    internal static void PotPlant(Transform g, Vector3 top, float r, float leafSize, Material rim)
    {
        var ring = RoomiesPlantCards.Place(g, "Pot rim", RoomiesPlantCards.RingMesh(r + .012f, r - .03f, PotRimHeight), rim, top);
        ring.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        RoomiesPlantCards.PotLeaves(g, top + new Vector3(0, .002f, 0), leafSize, top.x * 37f % 360f);
    }

    // 鉢の位置（JailStation・MainHouseParts の Cyl と同じ）：上面の真ん中・半径・葉の大きさ・グループ
    static IEnumerable<(string group, Vector3 top, float r, float leaf)> TownPots()
    {
        yield return ("Town jail", new Vector3(4.25f, JFloor + .5f, 21.8f), .2f, .62f);
        float gface = HZ0 - HT;
        yield return ("Town main house", new Vector3(19.4f, .6f, gface - .4f), .25f, .7f);
        foreach (var (x, z) in new[] { (StairX0 - .35f, StairZ0 - .45f), (StairX0 + 1.2f, StairZ0 - .45f) })
            yield return ("Town main house", new Vector3(x, .5f, z), .225f, .58f);
    }

    [MenuItem("Roomies/Nature/6 Pot Plants To Cards")]
    internal static void PotPlantsToCards()
    {
        var log = new List<string>();
        var rim = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("town_roof_terra t:Material").First()));
        var root = PrefabUtility.LoadPrefabContents(NeighborhoodPrefab);
        try
        {
            foreach (var groupName in new[] { "Town jail", "Town main house" })
            {
                var g = root.transform.Find(groupName);
                foreach (Transform c in g.Cast<Transform>().ToArray())
                    if (c.name == "Pot rim" || c.name == "Pot leaves") Object.DestroyImmediate(c.gameObject);
                var pots = TownPots().Where(p => p.group == groupName).ToList();
                // まとめたメッシュ（planter_leaf）から、鉢の上の丸い葉の三角形だけを外す
                var combined = g.Find("Combined");
                foreach (var mf in combined.GetComponentsInChildren<MeshFilter>(true).Where(m => m.name.Contains("town_planter_leaf")))
                {
                    var mesh = mf.sharedMesh; var m = mf.transform.localToWorldMatrix; var vs = mesh.vertices;
                    var boxes = pots.Select(p => new Bounds(p.top + new Vector3(0, .25f, 0), new Vector3(p.r * 2 + .5f, 1f, p.r * 2 + .5f))).ToList();
                    int removed = 0;
                    for (int sub = 0; sub < mesh.subMeshCount; sub++)
                    {
                        var tris = mesh.GetTriangles(sub); var keep = new List<int>();
                        for (int i = 0; i < tris.Length; i += 3)
                        {
                            Vector3 a = m.MultiplyPoint3x4(vs[tris[i]]), b = m.MultiplyPoint3x4(vs[tris[i + 1]]), c = m.MultiplyPoint3x4(vs[tris[i + 2]]);
                            if (boxes.Any(bx => bx.Contains(a) && bx.Contains(b) && bx.Contains(c))) { removed++; continue; }
                            keep.Add(tris[i]); keep.Add(tris[i + 1]); keep.Add(tris[i + 2]);
                        }
                        if (keep.Count != tris.Length) mesh.SetTriangles(keep, sub, false);
                    }
                    if (removed > 0) { mesh.RecalculateBounds(); EditorUtility.SetDirty(mesh); }
                    log.Add($"{groupName}/{mf.name}: removed {removed} tris from {AssetDatabase.GetAssetPath(mesh)}");
                }
                foreach (var p in pots) { PotPlant(g, p.top, p.r, p.leaf, rim); log.Add($"{groupName}: pot at {p.top}"); }
            }
            PrefabUtility.SaveAsPrefabAsset(root, NeighborhoodPrefab);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
        File.WriteAllLines(@"D:\Bonchan\Roomies_save_reports\design_20261208\pot_cards_check.txt", log);
    }
}
#endif
