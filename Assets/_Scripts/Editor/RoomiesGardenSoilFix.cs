#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 2026/12/08 ゆせさんの依頼（#13）：土の上面を、花壇（植樹枡）や鉢のふちより数 cm 低くする。木の根元も土に合わせる。
///  ・町のプレハブの「Pocket gardens and distant silhouettes」の花壇 8 つ：中まで詰まった板（Garden bed）を、ふち 4 本（Garden bed rim、上面 0.26）に替え、
///    土（Soil）を上面 0.22 の詰まった箱にする。鉢（planter）と庭の木（Town trees/Garden tree）は土の上面 0.22 に置く。
///  ・小物の鉢（Resources/RoomiesArt/Props/planter）：ふちを空洞の輪にして、土をふちより 3cm 下げる（作り直しは planter だけ。家具の焼き直しはしない）。
/// 元の配置ツール（RoomiesEnvironmentBuilder.Garden・RoomiesNature の GardenTrees）の数字も同じにしてある。何度実行しても同じ結果。
/// </summary>
internal static class RoomiesGardenSoilFix
{
    const string NeighborhoodPrefab = "Assets/_Prefabs/Environment/RoomiesNeighborhood.prefab";
    const string Gardens = "Pocket gardens and distant silhouettes";
    internal const float RimTop = .26f, RimWidth = .12f, SoilTop = .22f;
    internal static readonly Vector2 BedSize = new Vector2(3.3f, 2.5f);
    const string Report = @"D:\Bonchan\Roomies_save_reports\design_20261208\garden_soil_check.txt";

    [MenuItem("Roomies/Nature/5 Sink Garden Soil Below Rims")]
    internal static void Run()
    {
        var log = new List<string>();
        RoomiesArtLibraryBuilder.RebakePlanter();
        log.Add("planter rebaked");
        var root = PrefabUtility.LoadPrefabContents(NeighborhoodPrefab);
        try
        {
            var g = root.transform.Find(Gardens);
            var trees = root.transform.Find("Town trees");
            var beds = g.Cast<Transform>().Where(t => t.name == "Garden bed").ToList();
            var rims = g.Cast<Transform>().Where(t => t.name == "Garden bed rim").ToList();
            // 花壇の中心（床の高さ 0）は土（Soil）の位置。土は花壇ごとに 1 つ
            var centers = g.Cast<Transform>().Where(t => t.name == "Soil").Select(t => new Vector3(t.localPosition.x, 0, t.localPosition.z)).ToList();
            Material wood = beds.Count > 0 ? beds[0].GetComponent<Renderer>().sharedMaterial : rims.FirstOrDefault()?.GetComponent<Renderer>().sharedMaterial;
            foreach (var b in beds) Object.DestroyImmediate(b.gameObject);
            foreach (Transform c in g.Cast<Transform>().Where(t => t.name == "Garden grass").ToArray()) Object.DestroyImmediate(c.gameObject);
            foreach (var r in rims) Object.DestroyImmediate(r.gameObject);
            foreach (var p in centers)
            {
                float hx = BedSize.x / 2, hz = BedSize.y / 2, w = RimWidth;
                Rim(g, p, new Vector3(0, 0, hz - w / 2), new Vector3(BedSize.x, RimTop, w), wood);
                Rim(g, p, new Vector3(0, 0, -hz + w / 2), new Vector3(BedSize.x, RimTop, w), wood);
                Rim(g, p, new Vector3(hx - w / 2, 0, 0), new Vector3(w, RimTop, BedSize.y - 2 * w), wood);
                Rim(g, p, new Vector3(-hx + w / 2, 0, 0), new Vector3(w, RimTop, BedSize.y - 2 * w), wood);
                // 土：ふちの内側いっぱい、上面 SoilTop
                var soil = Near(g, "Soil", p, 1f);
                if (soil != null)
                {
                    soil.localPosition = new Vector3(p.x, SoilTop / 2, p.z);
                    soil.localScale = new Vector3(BedSize.x - 2 * w + .02f, SoilTop, BedSize.y - 2 * w + .02f);
                }
                var planter = Near(g, "planter", p, 2.5f);
                if (planter != null) planter.localPosition = new Vector3(planter.localPosition.x, SoilTop, planter.localPosition.z);
                var tree = trees != null ? Near(trees, "Garden tree", p, 1f) : null;
                if (tree != null) tree.localPosition = new Vector3(tree.localPosition.x, SoilTop, tree.localPosition.z);
                // 土の上の草の束（草の絵のカード。木の根元と鉢のまわりはあける）
                int k = 0;
                foreach (var (at, yaw) in GrassSpots(p)) RoomiesPlantCards.GrassClump(g, at, k++, yaw);
                log.Add($"bed {p}: soil={(soil != null)} planter={(planter != null ? planter.localPosition.ToString() : "none")} tree={(tree != null ? tree.localPosition.ToString() : "none")}");
            }
            PrefabUtility.SaveAsPrefabAsset(root, NeighborhoodPrefab);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
        File.WriteAllLines(Report, log);
    }

    /// <summary>花壇 1 つの草の束の位置（土の上面の高さ。花壇の位置から決まるので、何度実行しても同じ）。</summary>
    internal static IEnumerable<(Vector3 at, float yaw)> GrassSpots(Vector3 bed)
    {
        var rnd = new System.Random(Mathf.RoundToInt(bed.x * 31 + bed.z * 17) & 0x7fffffff);
        int placed = 0;
        for (int tries = 0; placed < 9 && tries < 80; tries++)
        {
            float x = (float)(rnd.NextDouble() * 2 - 1) * 1.25f, z = (float)(rnd.NextDouble() * 2 - 1) * .85f;
            if (new Vector2(x, z).magnitude < .45f) continue;                  // 木の根元
            if (new Vector2(x - 1.15f, z - .6f).magnitude < .45f) continue;    // 鉢
            placed++;
            yield return (bed + new Vector3(x, SoilTop, z), (float)rnd.NextDouble() * 180f);
        }
    }

    static void Rim(Transform g, Vector3 bed, Vector3 offset, Vector3 size, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Garden bed rim";
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(g, false);
        go.transform.localPosition = bed + offset + new Vector3(0, size.y / 2, 0);
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        go.isStatic = true;
    }

    static Transform Near(Transform parent, string name, Vector3 p, float within)
        => parent.Cast<Transform>().Where(t => t.name == name)
            .OrderBy(t => new Vector2(t.localPosition.x - p.x, t.localPosition.z - p.z).magnitude)
            .FirstOrDefault(t => new Vector2(t.localPosition.x - p.x, t.localPosition.z - p.z).magnitude < within);
}
#endif
