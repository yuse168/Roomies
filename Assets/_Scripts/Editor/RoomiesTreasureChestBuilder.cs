#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// レアな宝箱（rare_Box.prefab）の見た目を作り直す（2026/12/14、Claude）。何度実行しても同じ結果。
/// メニュー Roomies/Delivery/5 Build Treasure Chest Look。
/// クルミ材の板張り（木目・摩耗・ノーマル・つやの絵）、かまぼこ形のふた、鉄の帯と鋲、真鍮の角当て・錠前・足、鉄の取っ手。角はすべて丸める。
/// 大きさは今の当たり判定に合わせる（当たり判定・NetworkObject・DeliveryItem・値札の位置は変えない）。触るのは Visual の中だけ。
/// 絵は python ArtSource/Treasure/make_chest_art.py（Assets/_Art/Treasure）。
/// </summary>
internal static class RoomiesTreasureChestBuilder
{
    const string PrefabPath = "Assets/_Prefabs/rare_Box.prefab";
    const string ArtDir = "Assets/_Art/Treasure";
    const string MatDir = "Assets/_Materials/Treasure";
    const string MeshPath = ArtDir + "/ChestMeshes.asset";

    // 素材の並び（サブメッシュの番号）
    const int Wood = 0, Iron = 1, Brass = 2, Velvet = 3, Gem = 4;

    [MenuItem("Roomies/Delivery/5 Build Treasure Chest Look")]
    internal static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        Directory.CreateDirectory(MatDir);
        var mats = Materials();

        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var col = root.GetComponent<BoxCollider>();
            var b = col.bounds;   // プレハブの中の世界座標（m）
            var visual = root.transform.Find("Visual");
            if (visual == null) { visual = new GameObject("Visual").transform; visual.SetParent(root.transform, false); }
            for (int i = visual.childCount - 1; i >= 0; i--) Object.DestroyImmediate(visual.GetChild(i).gameObject);
            // 前の見た目（箱のモデル）はルートの描画を止める。値札（TMP）は残す
            foreach (var r in root.GetComponents<Renderer>()) r.enabled = false;

            var holder = new GameObject("Placeholder").transform;
            holder.SetParent(visual, false);
            holder.position = new Vector3(b.center.x, b.min.y, b.center.z);
            holder.rotation = root.transform.rotation;
            Vector3 ls = visual.lossyScale;
            holder.localScale = new Vector3(1f / ls.x, 1f / ls.y, 1f / ls.z);

            var mesh = MeshKit.SaveInto(MeshPath, Chest(b.size.x, b.size.y, b.size.z));
            var go = new GameObject("Chest", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(holder, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterials = mats;
            mr.shadowCastingMode = ShadowCastingMode.On;
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Treasure] 宝箱の見た目を作り直しました（{b.size.x:0.00}×{b.size.y:0.00}×{b.size.z:0.00} m、頂点 {mesh.vertexCount}）");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static Material[] Materials()
    {
        string A(string n) => $"{ArtDir}/{n}";
        var wood = MeshKit.LitMaterial($"{MatDir}/chest_walnut.mat", A("walnut_albedo.png"), A("walnut_normal.png"), A("walnut_mg.png"), Color.white, bump: 1.1f);
        var iron = MeshKit.LitMaterial($"{MatDir}/chest_iron.mat", A("iron_albedo.png"), A("iron_normal.png"), A("iron_mg.png"), Color.white, metallic: 1f);
        var brass = MeshKit.LitMaterial($"{MatDir}/chest_brass.mat", A("brass_albedo.png"), A("brass_normal.png"), A("brass_mg.png"), Color.white, metallic: 1f);
        var velvet = MeshKit.LitMaterial($"{MatDir}/chest_velvet.mat", A("velvet_albedo.png"), A("velvet_normal.png"), A("velvet_mg.png"), Color.white);
        var gem = MeshKit.LitMaterial($"{MatDir}/chest_gem.mat", null, null, null, new Color(.55f, .2f, .85f), smoothness: .92f);
        gem.EnableKeyword("_EMISSION");
        gem.SetColor("_EmissionColor", new Color(.9f, .35f, 1.6f));
        gem.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(gem);
        return new[] { wood, iron, brass, velvet, gem };
    }

    /// <summary>宝箱の形（原点＝底の真ん中、正面＝−Z）。W 幅・H 高さ・D 奥行き（m）。</summary>
    internal static Mesh Chest(float W, float H, float D)
    {
        var k = new MeshKit();
        float t = Mathf.Min(W, D) * .07f;          // 板の厚み
        float hb = H * .6f;                          // 本体の高さ
        float hl = H - hb;                           // ふたの高さ
        float r = t * .28f;                          // 角の丸み
        float plinth = H * .07f;

        // 台座（少し大きい）と足
        k.RoundBox(Wood, new Vector3(0, plinth * .5f + H * .035f, 0), new Vector3(W, plinth, D), r * 1.2f, 2, uvScale: .5f);
        foreach (var sx in new[] { -1f, 1f })
            foreach (var sz in new[] { -1f, 1f })
                k.RoundBox(Brass, new Vector3(sx * (W * .5f - t * .9f), H * .018f, sz * (D * .5f - t * .9f)), new Vector3(t * 1.6f, H * .036f, t * 1.6f), t * .35f, 2);

        // 本体の板（前後 3 枚、左右 3 枚。少しすき間をあけて板らしく）
        float y0 = H * .035f + plinth, bodyH = hb - y0;
        int planks = 3;
        float ph = bodyH / planks, gap = Mathf.Min(.003f, ph * .04f);
        for (int i = 0; i < planks; i++)
        {
            float cy = y0 + ph * (i + .5f);
            Vector2 shift = new Vector2(i * .37f, i * .21f);   // 板ごとに木目の位置をずらす
            k.RoundBox(Wood, new Vector3(0, cy, -D * .5f + t * .5f), new Vector3(W - t * .2f, ph - gap, t), r, 2, uvScale: .45f, uvShift: shift);
            k.RoundBox(Wood, new Vector3(0, cy, D * .5f - t * .5f), new Vector3(W - t * .2f, ph - gap, t), r, 2, uvScale: .45f, uvShift: shift + new Vector2(.5f, 0));
            k.RoundBox(Wood, new Vector3(-W * .5f + t * .5f, cy, 0), new Vector3(t, ph - gap, D - t * 1.8f), r, 2, uvScale: .45f, uvShift: shift + new Vector2(.2f, .3f));
            k.RoundBox(Wood, new Vector3(W * .5f - t * .5f, cy, 0), new Vector3(t, ph - gap, D - t * 1.8f), r, 2, uvScale: .45f, uvShift: shift + new Vector2(.7f, .1f));
        }
        // 中の赤いビロード（すき間から少し見える）
        k.RoundBox(Velvet, new Vector3(0, y0 + bodyH * .5f, 0), new Vector3(W - t * 2.1f, bodyH * .96f, D - t * 2.1f), r, 1);

        // ふた：かまぼこ形に板を並べる
        int slats = 7;
        float inner = W - t * 2f;
        Vector2 Arc(float a) => new Vector2(D * .5f * Mathf.Sin(a), hb + hl * Mathf.Cos(a));   // (z, y)
        for (int i = 0; i < slats; i++)
        {
            float a0 = Mathf.Lerp(-Mathf.PI * .5f, Mathf.PI * .5f, i / (float)slats);
            float a1 = Mathf.Lerp(-Mathf.PI * .5f, Mathf.PI * .5f, (i + 1) / (float)slats);
            Vector2 p0 = Arc(a0), p1 = Arc(a1);
            Vector2 mid = (p0 + p1) * .5f, dir = (p1 - p0);
            float len = dir.magnitude;
            Vector2 outward = new Vector2(dir.y, -dir.x).normalized;   // ふたの外側
            if (Vector2.Dot(outward, mid - new Vector2(0, hb)) < 0) outward = -outward;
            Vector2 c = mid - outward * t * .5f;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;  // z→y の傾き
            k.RoundBox(Wood, new Vector3(0, c.y, c.x), new Vector3(inner, t, len + t * .25f), r, 2, Quaternion.Euler(-angle, 0, 0), .45f, new Vector2(i * .29f, .4f));
        }
        // ふたの左右の妻板（半だ円の板を押し出す）
        var poly = Enumerable.Range(0, 13).Select(i => { float a = Mathf.Lerp(Mathf.PI * .5f, -Mathf.PI * .5f, i / 12f); var p = Arc(a); return new Vector2(p.x, p.y); }).ToArray();
        // Extrude は xy の多角形を z へ押し出すので、（z, y）の形を x 方向へ押し出すために 90° 回す
        foreach (var sx in new[] { -1f, 1f })
        {
            k.Push(new Vector3(sx * (W * .5f - t * .5f), 0, 0), Quaternion.Euler(0, sx > 0 ? -90 : 90, 0));
            var p2 = sx > 0 ? poly.Select(p => new Vector2(-p.x, p.y)).Reverse().ToArray() : poly;
            k.Extrude(Wood, p2, -t * .5f, t * .5f, .45f);
            k.Pop();
        }

        // 鉄の帯（左右 2 本）：本体の前・後ろと、ふたの上をぐるりと
        float band = W * .07f, bt = Mathf.Max(.004f, t * .22f);
        foreach (var bx in new[] { -W * .3f, W * .3f })
        {
            k.RoundBox(Iron, new Vector3(bx, (y0 + hb) * .5f, -D * .5f - bt * .5f), new Vector3(band, hb - y0, bt), bt * .4f, 1, uvScale: .3f);
            k.RoundBox(Iron, new Vector3(bx, (y0 + hb) * .5f, D * .5f + bt * .5f), new Vector3(band, hb - y0, bt), bt * .4f, 1, uvScale: .3f);
            int segs = 10;
            for (int i = 0; i < segs; i++)
            {
                float a0 = Mathf.Lerp(-Mathf.PI * .5f, Mathf.PI * .5f, i / (float)segs);
                float a1 = Mathf.Lerp(-Mathf.PI * .5f, Mathf.PI * .5f, (i + 1) / (float)segs);
                Vector2 p0 = Arc(a0), p1 = Arc(a1);
                Vector2 mid = (p0 + p1) * .5f, dir = p1 - p0;
                Vector2 outward = (mid - new Vector2(0, hb)).normalized;
                Vector2 c = mid + outward * bt * .5f;
                float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                k.RoundBox(Iron, new Vector3(bx, c.y, c.x), new Vector3(band, bt, dir.magnitude + bt * .6f), bt * .4f, 1, Quaternion.Euler(-angle, 0, 0), .3f);
                if (i % 2 == 1)
                    k.Sphere(Iron, new Vector3(bx, (p0 + outward * bt).y, (p0 + outward * bt).x), bt * .9f, 5, 8);
            }
            foreach (var fy in new[] { .25f, .5f, .75f })
            {
                float yy = Mathf.Lerp(y0, hb, fy);
                k.Sphere(Iron, new Vector3(bx, yy, -D * .5f - bt), bt * .9f, 5, 8);
                k.Sphere(Iron, new Vector3(bx, yy, D * .5f + bt), bt * .9f, 5, 8);
            }
        }

        // 真鍮の角当て（本体の縦の角 4 本。L 字に 2 枚）
        float guard = W * .085f, gt = bt * 1.1f;
        foreach (var sx in new[] { -1f, 1f })
            foreach (var sz in new[] { -1f, 1f })
            {
                float x = sx * W * .5f, z = sz * D * .5f;
                k.RoundBox(Brass, new Vector3(x - sx * guard * .5f + sx * gt * .5f, (y0 + hb) * .5f, z + sz * gt * .5f), new Vector3(guard, hb - y0 + .004f, gt), gt * .4f, 1, uvScale: .3f);
                k.RoundBox(Brass, new Vector3(x + sx * gt * .5f, (y0 + hb) * .5f, z - sz * guard * .5f + sz * gt * .5f), new Vector3(gt, hb - y0 + .004f, guard), gt * .4f, 1, uvScale: .3f);
                foreach (var fy in new[] { .15f, .85f })
                    k.Sphere(Brass, new Vector3(x - sx * guard * .45f, Mathf.Lerp(y0, hb, fy), z + sz * gt * 1.3f), gt * .8f, 4, 6);
            }

        // 錠前：真鍮の板・ふたから下りる掛け金・鍵穴・紫の石
        float lockW = W * .17f, lockH = H * .2f;
        k.RoundBox(Brass, new Vector3(0, hb - lockH * .55f, -D * .5f - gt * .8f), new Vector3(lockW, lockH, gt * 1.6f), gt * .6f, 2, uvScale: .3f);
        k.RoundBox(Brass, new Vector3(0, hb + H * .02f, -D * .5f - gt * 1.9f), new Vector3(lockW * .42f, H * .16f, gt * 1.2f), gt * .5f, 2, uvScale: .3f);
        k.RoundBox(Iron, new Vector3(0, hb - lockH * .72f, -D * .5f - gt * 1.75f), new Vector3(lockW * .1f, lockH * .26f, gt * .4f), gt * .15f, 1);
        k.Sphere(Gem, new Vector3(0, hb - lockH * .32f, -D * .5f - gt * 1.8f), lockW * .12f, 6, 10, new Vector3(1, 1.25f, .7f));

        // 取っ手（左右）：鉄の留め具と、下に垂れた半円の輪
        foreach (var sx in new[] { -1f, 1f })
        {
            float x = sx * (W * .5f + gt * 1.5f);
            k.RoundBox(Iron, new Vector3(x - sx * gt * .7f, hb * .62f, 0), new Vector3(gt * 1.4f, H * .09f, D * .28f), gt * .5f, 1, uvScale: .3f);
            k.Torus(Iron, new Vector3(x + sx * gt * .4f, hb * .62f, 0), Quaternion.Euler(0, 0, 90) * Quaternion.Euler(0, 0, 0), D * .12f, gt * .55f, 14, 8, 180f);
        }
        return k.ToMesh("rare_chest", 5);
    }
}
#endif
