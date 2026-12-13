#if UNITY_EDITOR
using UnityEngine;

/// <summary>
/// 配達まわりの仕上げの形（2026/12/08）：大通りの開閉ゲートと、箱が上の筒から落ちてくる集荷シュート。
/// カジノと同じ道具（丸みを付ける Lp・アトラスの色）で作る。足元が原点、正面が +Z。
/// 置くのは RoomiesDeliveryFinishBuilder（Roomies/Delivery/Finish/〜）。
/// </summary>
internal static partial class RoomiesCasinoArt
{
    /// <summary>名前が合う形を CasinoMeshes.asset から外す（作り直しで使わなくなった形の片付け。Begin の前に呼ぶ）。</summary>
    internal static void RemoveMeshes(System.Func<string, bool> match)
    {
        foreach (var m in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(MeshAssetPath))
            if (m is Mesh mesh && match(mesh.name)) { UnityEditor.AssetDatabase.RemoveObjectFromAsset(mesh); Object.DestroyImmediate(mesh, true); }
        begun = false;
    }

    // ================================================================ 大通りのゲート
    /// <summary>ゲートの幅（扉の板。x の向き）と高さ。当たり判定（Pivot_Gate の BoxCollider）と同じ寸法。</summary>
    internal const float GateWidth = 7.6f, GateHeight = 4f, GateThick = .14f;
    /// <summary>柱の高さ：扉が 5m 上がっても（DeliveryTruck.gateLift）上の梁の下に収まる。</summary>
    internal const float GatePostHeight = 9.4f;

    /// <summary>上下に動く扉の板：鉄の枠・縦の格子・下のしま模様・進入禁止の丸い札（両面）。</summary>
    internal static Mesh GateLeaf() => Build("delivery_gate_leaf", lp =>
    {
        float w = GateWidth / 2, h = GateHeight, t = GateThick / 2, rail = .14f;
        // 枠（上・下・左右・真ん中の横桟）
        lp.Box(new Vector3(-w, .02f, -t), new Vector3(w, .02f + rail, t), "steel_dark");
        lp.Box(new Vector3(-w, h - rail, -t), new Vector3(w, h, t), "steel_dark");
        lp.Box(new Vector3(-w, .02f, -t), new Vector3(-w + rail, h, t), "steel_dark");
        lp.Box(new Vector3(w - rail, .02f, -t), new Vector3(w, h, t), "steel_dark");
        lp.Box(new Vector3(-w, 2.3f, -t * .8f), new Vector3(w, 2.3f + rail * .8f, t * .8f), "steel_dark");
        // 縦の格子
        for (float x = -w + .36f; x < w - .2f; x += .3f)
            lp.Box(new Vector3(x - .025f, .9f, -.025f), new Vector3(x + .025f, h - rail, .025f), "metal");
        // 下のしま模様（黄と黒）。板の厚みいっぱいで、両面から見える
        lp.Box(new Vector3(-w + rail, .16f, -t * .7f), new Vector3(w - rail, .9f, t * .7f), "black");
        int n = 0;
        for (float x = -w + rail; x < w - rail - .01f; x += .42f, n++)
            if (n % 2 == 0) lp.Box(new Vector3(x, .18f, -t * .7f - .006f), new Vector3(Mathf.Min(x + .42f, w - rail), .88f, t * .7f + .006f), "yellow");
        // 進入禁止の札（赤い丸と白い横棒）：真ん中の上。両面
        foreach (float s in new[] { -1f, 1f })
        {
            lp.Push(new Vector3(0, 3.1f, s * .03f), new Vector3(90 * s, 0, 0));
            lp.Cyl(Vector3.zero, .5f, .05f, 24, "red");
            lp.Pop();
            lp.Box(new Vector3(-.34f, 3.03f, s > 0 ? .07f : -.09f), new Vector3(.34f, 3.17f, s > 0 ? .09f : -.07f), "white");
        }
    });

    /// <summary>動かない枠：左右の柱（扉が通る溝つき）・上の梁と巻き上げの箱・足元の台・柱の下のしま・回転灯。</summary>
    internal static Mesh GateFrame() => Build("delivery_gate_frame", lp =>
    {
        float w = GateWidth / 2, H = GatePostHeight;
        foreach (float s in new[] { -1f, 1f })
        {
            float x0 = s * (w + .02f), x1 = s * (w + .42f);
            float lo = Mathf.Min(x0, x1), hi = Mathf.Max(x0, x1);
            // 柱：溝（扉の板が通る）をはさむ 2 枚の板と、外側の背板
            lp.Box(new Vector3(lo, 0, -.3f), new Vector3(hi, H, -.11f), "steel_dark");
            lp.Box(new Vector3(lo, 0, .11f), new Vector3(hi, H, .3f), "steel_dark");
            float bx0 = s > 0 ? hi - .14f : lo, bx1 = s > 0 ? hi : lo + .14f;
            lp.Box(new Vector3(bx0, 0, -.11f), new Vector3(bx1, H, .11f), "metal_dark");
            // 足元の台
            lp.Box(new Vector3(lo - .12f, 0, -.42f), new Vector3(hi + .12f, .22f, .42f), "stone");
            // 柱の下のしま（黄と黒の帯）
            for (int k = 0; k < 6; k++)
                lp.Box(new Vector3(lo - .008f, .25f + k * .2f, -.308f), new Vector3(hi + .008f, .45f + k * .2f, .308f), k % 2 == 0 ? "yellow" : "black");
            // 回転灯（橙に光る）：柱の外側の上
            float lx = s * (w + .62f);
            lp.Box(new Vector3(lx - .1f, 4.4f, -.1f), new Vector3(lx + .1f, 4.48f, .1f), "metal_dark");
            lp.Push(new Vector3(lx, 4.48f, 0));
            lp.Lathe(new[] { (.08f, 0f), (.085f, .12f), (.06f, .2f), (0f, .22f) }, 16, "orange", 0, false, false, true);
            lp.Pop();
            lp.Box(new Vector3(Mathf.Min(lx, s * (w + .42f)) - .02f, 4.42f, -.05f), new Vector3(Mathf.Max(lx, s * (w + .42f)) + .02f, 4.47f, .05f), "metal_dark");
        }
        // 上の梁と、まん中の巻き上げの箱
        lp.Box(new Vector3(-w - .5f, H, -.34f), new Vector3(w + .5f, H + .5f, .34f), "steel_dark");
        for (int k = 0; k < 10; k++)
        {
            float x = -w - .5f + k * (GateWidth + 1f) / 10f;
            if (k % 2 == 0) lp.Box(new Vector3(x, H + .12f, -.35f), new Vector3(x + (GateWidth + 1f) / 10f, H + .38f, .35f), "yellow");
        }
        lp.Box(new Vector3(-.7f, H + .5f, -.4f), new Vector3(.7f, H + 1.15f, .4f), "metal");
        lp.Box(new Vector3(-.75f, H + 1.15f, -.45f), new Vector3(.75f, H + 1.22f, .45f), "metal_dark");
        lp.Push(new Vector3(.7f, H + .82f, 0), new Vector3(0, 0, -90));
        lp.Cyl(Vector3.zero, .22f, .14f, 16, "metal_dark");
        lp.Pop();
    });

    // ================================================================ 集荷シュート（箱が上の筒から落ちてくる）
    /// <summary>筒：口の高さ mouth（ここから箱が出る）から top まで。中は空洞（箱が中から見えるように内側の面もある）。</summary>
    internal static Mesh ChuteTube(float mouth, float top) => Build("delivery_chute_tube", lp =>
    {
        const float rIn = 1.42f, rOut = 1.52f, lipIn = 1.7f, lipOut = 1.82f;
        // 内側の面（上から下へ。内向き）：まっすぐな筒 → 口で外へ広がるじょうご
        lp.Lathe(new[] { (rIn, top), (rIn, mouth + .42f), (lipIn, mouth) }, 40, b => b == 0 ? "metal_dark" : "yellow", 0, false, false);
        // 口のふち（下向きの輪）
        lp.Lathe(new[] { (lipIn, mouth), (lipOut, mouth) }, 40, "black", 0, false, false);
        // 外側の面（下から上へ）
        lp.Lathe(new[] { (lipOut, mouth), (lipOut, mouth + .16f), (rOut, mouth + .48f), (rOut, top) }, 40, b => b == 0 ? "black" : b == 1 ? "yellow" : "steel", 0, false, false);
        // つなぎ目の帯（少し出っ張る）
        for (float y = mouth + .9f; y < top - .3f; y += 1.1f)
            lp.Lathe(new[] { (rOut - .01f, y), (rOut + .06f, y + .02f), (rOut + .06f, y + .14f), (rOut - .01f, y + .16f) }, 40, "metal_dark", 0, false, false);
        // 上の階の床の板に付くところの、広いつば（天井の取り付け）
        lp.Lathe(new[] { (rOut, top - .42f), (rOut + .32f, top - .3f), (rOut + .32f, top - .12f), (rOut + .32f, top) }, 40, "metal_dark", 0, false, false);
        // 口の横の警告灯（橙に光る）2 つ
        foreach (float a in new[] { 40f, 140f })
        {
            float rad = a * Mathf.Deg2Rad;
            var p = new Vector3(Mathf.Cos(rad) * (rOut + .04f), mouth + .75f, Mathf.Sin(rad) * (rOut + .04f));
            lp.Push(p, new Vector3(0, 90 - a, 0));
            lp.Box(new Vector3(-.12f, -.12f, -.02f), new Vector3(.12f, .12f, .08f), "metal_dark");
            lp.Push(new Vector3(0, 0, .08f), new Vector3(90, 0, 0));
            lp.Lathe(new[] { (.09f, 0f), (.09f, .05f), (.06f, .11f), (0f, .12f) }, 16, "orange", 0, false, false, true);
            lp.Pop();
            lp.Pop();
        }
    });

    /// <summary>受け台：当たり判定の板（4×0.2×4、z のまわりに 7° 傾いた箱）の見た目。上面にローラー、ふちに黄色の縁。脚は別（ChuteTrayLegs）。</summary>
    internal static Mesh ChuteTray() => Build("delivery_chute_tray", lp =>
    {
        const float half = 2f, th = .2f;
        // 本体（上面は当たり判定より 3cm 低い。ローラーの上が当たり判定の上面になる）
        lp.Box(new Vector3(-half, -th / 2, -half), new Vector3(half, th / 2 - .03f, half), "metal_dark");
        // ローラー（z の向きに長い丸棒）
        for (float x = -half + .17f; x < half - .1f; x += .2f)
        {
            lp.Push(new Vector3(x, th / 2 - .04f, -half + .14f), new Vector3(90, 0, 0));
            lp.Lathe(new[] { (.038f, 0f), (.04f, .01f), (.04f, 2 * half - .3f), (.038f, 2 * half - .28f) }, 12, "steel", 0, true, true);
            lp.Pop();
        }
        // 左右のふち（黄と黒のしま）と、高い側の端の板
        foreach (float s in new[] { -1f, 1f })
        {
            float z0 = s * (half - .12f), z1 = s * (half + .02f);
            lp.Box(new Vector3(-half, th / 2 - .03f, Mathf.Min(z0, z1)), new Vector3(half, th / 2 + .02f, Mathf.Max(z0, z1)), "black");
            for (int k = 0; k < 10; k += 2)
                lp.Box(new Vector3(-half + k * .4f, th / 2 - .03f, Mathf.Min(z0, z1) - .004f), new Vector3(-half + k * .4f + .4f, th / 2 + .024f, Mathf.Max(z0, z1) + .004f), "yellow");
        }
        lp.Box(new Vector3(half - .1f, -th / 2, -half), new Vector3(half + .04f, th / 2 + .02f, half), "yellow");
    });

    /// <summary>受け台の脚（地面 0 から、傾いた板の下まで）。cx は脚の x、bottomY は板の下の高さ。</summary>
    internal static Mesh ChuteTrayLegs(float[] xs, float[] bottoms) => Build("delivery_chute_legs", lp =>
    {
        for (int i = 0; i < xs.Length; i++)
            foreach (float z in new[] { -1.75f, 1.75f })
            {
                lp.Box(new Vector3(xs[i] - .09f, 0, z - .09f), new Vector3(xs[i] + .09f, bottoms[i], z + .09f), "steel_dark");
                lp.Box(new Vector3(xs[i] - .16f, 0, z - .16f), new Vector3(xs[i] + .16f, .05f, z + .16f), "metal_dark");
            }
        // 脚どうしをつなぐ横の棒
        foreach (float z in new[] { -1.75f, 1.75f })
            lp.Box(new Vector3(xs[0], .1f, z - .04f), new Vector3(xs[xs.Length - 1], .18f, z + .04f), "steel_dark");
    });

    /// <summary>床の「ここに落ちてくる」しま模様（受け台のまわりの帯）。y は床の上面から少し上。</summary>
    internal static Mesh ChuteFloorMark() => Build("delivery_chute_floor_mark", lp =>
    {
        const float inner = 2.35f, outer = 2.75f;
        lp.Sharp = true;
        int k = 0;
        for (float a = -outer; a < outer - .01f; a += .4f, k++)
        {
            string c = k % 2 == 0 ? "yellow" : "black";
            float b = Mathf.Min(a + .4f, outer);
            lp.Box(new Vector3(a, 0, inner), new Vector3(b, .01f, outer), c);
            lp.Box(new Vector3(a, 0, -outer), new Vector3(b, .01f, -inner), c);
        }
        k = 0;
        for (float a = -inner; a < inner - .01f; a += .4f, k++)
        {
            string c = k % 2 == 0 ? "black" : "yellow";
            float b = Mathf.Min(a + .4f, inner);
            lp.Box(new Vector3(inner, 0, a), new Vector3(outer, .01f, b), c);
            lp.Box(new Vector3(-outer, 0, a), new Vector3(-inner, .01f, b), c);
        }
        lp.Sharp = false;
    });
}
#endif
