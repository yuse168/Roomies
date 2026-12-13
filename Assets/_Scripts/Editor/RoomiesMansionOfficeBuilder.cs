#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 町の「館 送迎受付」（MansionOffice.prefab）の見た目を作り直す。2026/12/13（Claude）。
/// 怪しい夜のバイトの受付：青緑のペンキがはがれた板張り・錆びた波板の屋根・汚れたガラス・暗い中・
/// 「受」の管が切れかけたネオン・貼り紙・裸電球・待合のベンチ・送迎車のりばの札。
///
/// 触るのは `Visual/Placeholder` の中だけ（AGENTS.md：仮の見た目は Visual/Placeholder）。ルートの当たり判定・
/// NetworkObject・MansionOffice（近づくと参加の表示・館へ行き来）は変えない。何度実行しても同じ結果。
/// 絵は `python ArtSource/Mansion/make_office_art.py` が作る（Assets/_Art/Mansion/Office）。
/// 寸法はこのファイルの数字。直すときは数字を直して実行し直す（プレハブを手で直すと次の実行で消える）。
/// 向き：このプレハブの正面（カウンター）はローカルの −Z（シーンでは 270° 回して +X の配達所の方を向く）。
/// </summary>
internal static class RoomiesMansionOfficeBuilder
{
    const string PrefabPath = "Assets/_Prefabs/Mansion/MansionOffice.prefab";
    const string ArtDir = "Assets/_Art/Mansion/Office";
    const string MatDir = "Assets/_Materials/Dispatch/Office";
    const string MeshPath = ArtDir + "/OfficeMeshes.asset";

    // 看板のアトラスの範囲（make_office_art.py の ATLAS と同じ。左上原点のピクセル、2048 四方）
    static readonly Dictionary<string, RectInt> Atlas = new Dictionary<string, RectInt>
    {
        ["neon"] = new RectInt(0, 0, 1024, 384),
        ["plate"] = new RectInt(1024, 0, 1024, 384),
        ["poster1"] = new RectInt(0, 384, 512, 704),
        ["poster2"] = new RectInt(512, 384, 512, 704),
        ["poster3"] = new RectInt(1024, 384, 512, 704),
        ["poster4"] = new RectInt(1536, 384, 512, 704),
        ["stop"] = new RectInt(0, 1088, 512, 256),
        ["open"] = new RectInt(512, 1088, 512, 192),
        ["tape"] = new RectInt(1024, 1088, 128, 64),
        ["dark"] = new RectInt(1160, 1096, 48, 48),
        ["paperback"] = new RectInt(1224, 1096, 48, 48),
    };

    // ---------------------------------------------------------------- 寸法（m。ローカル。床 0、正面 −Z）
    const float WallX = 1.85f, WallBack = 2.34f, WallFront = -0.1f;
    const float Plinth = .22f;
    const float WindowBottom = 1.0f, WindowTop = 1.98f, WindowHalf = 1.55f;
    const float RoofFrontZ = -.78f, RoofBackZ = 2.78f, RoofFrontY = 2.98f, RoofBackY = 2.66f, RoofHalf = 2.22f;   // 軒は前の見た目（±2.24）の内側。庭の木をよけた位置を変えない
    const float SidingTile = 1.2f, SidingHeight = 2.72f;   // 板張りの絵：横 1.2m ごと、縦は床から 2.72m で 1 枚

    static float RoofY(float z) => Mathf.Lerp(RoofFrontY, RoofBackY, Mathf.InverseLerp(RoofFrontZ, RoofBackZ, z));

    // ---------------------------------------------------------------- メッシュの組み立て
    enum Uv { Wall, Tile, Atlas, Roof }

    sealed class Part
    {
        public readonly List<Vector3> v = new List<Vector3>();
        public readonly List<Vector3> n = new List<Vector3>();
        public readonly List<Vector2> uv = new List<Vector2>();
        public readonly List<int> t = new List<int>();
    }

    static readonly Dictionary<string, Part> parts = new Dictionary<string, Part>();
    static Part P(string mat) => parts.TryGetValue(mat, out var p) ? p : parts[mat] = new Part();

    /// <summary>4 点の面（左下・右下・右上・左上の順、表から見て反時計回り）。</summary>
    static void Quad(string mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
    {
        var p = P(mat);
        var nrm = Vector3.Cross(d - a, b - a).normalized;   // 表から見て時計回りの三角形 (a,c,b)・(a,d,c) と同じ向き
        int i = p.v.Count;
        p.v.AddRange(new[] { a, b, c, d });
        p.n.AddRange(new[] { nrm, nrm, nrm, nrm });
        p.uv.AddRange(new[] { ua, ub, uc, ud });
        p.t.AddRange(new[] { i, i + 2, i + 1, i, i + 3, i + 2 });
    }

    static Vector2 AtlasUv(string key, float u, float v)
    {
        var r = Atlas[key];
        return new Vector2((r.x + u * r.width) / 2048f, 1f - (r.y + (1f - v) * r.height) / 2048f);
    }

    /// <summary>面の 4 点に、張り方ごとの UV を付けて足す。</summary>
    static void Face(string mat, Uv mode, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float tile = 1f, string key = null)
    {
        Vector2 U(Vector3 p, Vector3 origin, Vector3 right, Vector3 up)
        {
            var q = p - origin;
            switch (mode)
            {
                case Uv.Wall: return new Vector2(Vector3.Dot(q, right) / SidingTile, (p.y) / SidingHeight);
                case Uv.Roof: return new Vector2(Vector3.Dot(q, right) / 1.1f, Vector3.Dot(q, up) / Vector3.Distance(a, d));
                default: return new Vector2(Vector3.Dot(q, right) / tile, Vector3.Dot(q, up) / tile);
            }
        }
        if (mode == Uv.Atlas)
        {
            Quad(mat, a, b, c, d, AtlasUv(key, 0, 0), AtlasUv(key, 1, 0), AtlasUv(key, 1, 1), AtlasUv(key, 0, 1));
            return;
        }
        var rightDir = (b - a).normalized;
        var upDir = (d - a).normalized;
        // 世界の位置で揃える（壁がとなり合っても板の幅がつながる）
        var o = mode == Uv.Wall ? new Vector3(-10f, 0, -10f) : a;
        if (mode == Uv.Wall) o = a - rightDir * (Vector3.Dot(a, rightDir) % SidingTile);
        Quad(mat, a, b, c, d, U(a, o, rightDir, upDir), U(b, o, rightDir, upDir), U(c, o, rightDir, upDir), U(d, o, rightDir, upDir));
    }

    /// <summary>軸に沿った箱。faces を絞ると見えない面を省ける。atlas を渡すと正面（−Z）だけ絵、ほかは暗い面。</summary>
    static void Box(string mat, Uv mode, Vector3 min, Vector3 max, float tile = 1f, string frontKey = null, string sideKey = "dark")
    {
        Vector3 p(float x, float y, float z) => new Vector3(x, y, z);
        float x0 = min.x, y0 = min.y, z0 = min.z, x1 = max.x, y1 = max.y, z1 = max.z;
        void F(Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool front)
        {
            if (frontKey != null) Face(mat, Uv.Atlas, a, b, c, d, key: front ? frontKey : sideKey);
            else Face(mat, mode, a, b, c, d, tile);
        }
        F(p(x0, y0, z0), p(x1, y0, z0), p(x1, y1, z0), p(x0, y1, z0), true);    // −Z（正面）
        F(p(x1, y0, z1), p(x0, y0, z1), p(x0, y1, z1), p(x1, y1, z1), false);   // +Z
        F(p(x0, y0, z1), p(x0, y0, z0), p(x0, y1, z0), p(x0, y1, z1), false);   // −X
        F(p(x1, y0, z0), p(x1, y0, z1), p(x1, y1, z1), p(x1, y1, z0), false);   // +X
        F(p(x0, y1, z0), p(x1, y1, z0), p(x1, y1, z1), p(x0, y1, z1), false);   // 上
        F(p(x0, y0, z1), p(x1, y0, z1), p(x1, y0, z0), p(x0, y0, z0), false);   // 下
    }

    /// <summary>平らな絵（貼り紙・札）。中心・右向き・上向き・幅・高さ。</summary>
    static void Decal(string mat, string key, Vector3 center, Vector3 right, Vector3 up, float w, float h)
    {
        right = right.normalized * (w / 2); up = up.normalized * (h / 2);
        Face(mat, Uv.Atlas, center - right - up, center + right - up, center + right + up, center - right + up, key: key);
    }

    /// <summary>上が斜めの側壁（屋根の線に合わせる）。x0..x1 の厚み、z0..z1 の奥行き。</summary>
    static void SideWall(float x0, float x1, float z0, float z1)
    {
        float ya = RoofY(z0) - .04f, yb = RoofY(z1) - .04f;
        Vector3 p(float x, float y, float z) => new Vector3(x, y, z);
        Face("Siding", Uv.Wall, p(x0, Plinth, z1), p(x0, Plinth, z0), p(x0, ya, z0), p(x0, yb, z1));   // −X 面
        Face("Siding", Uv.Wall, p(x1, Plinth, z0), p(x1, Plinth, z1), p(x1, yb, z1), p(x1, ya, z0));   // +X 面
        Face("Siding", Uv.Wall, p(x0, Plinth, z0), p(x1, Plinth, z0), p(x1, ya, z0), p(x0, ya, z0));   // 前
        Face("Siding", Uv.Wall, p(x1, Plinth, z1), p(x0, Plinth, z1), p(x0, yb, z1), p(x1, yb, z1));   // 後ろ
    }

    /// <summary>低い多面体の玉（電球）。</summary>
    static void Bulb(string mat, Vector3 c, float r)
    {
        var p = P(mat);
        int seg = 8, rings = 5, start = p.v.Count;
        for (int i = 0; i <= rings; i++)
            for (int j = 0; j <= seg; j++)
            {
                float th = Mathf.PI * i / rings, ph = 2 * Mathf.PI * j / seg;
                var dir = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                p.v.Add(c + dir * r); p.n.Add(dir); p.uv.Add(new Vector2((float)j / seg, (float)i / rings));
            }
        for (int i = 0; i < rings; i++)
            for (int j = 0; j < seg; j++)
            {
                int a = start + i * (seg + 1) + j, b = a + seg + 1;
                p.t.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b });
            }
    }

    // ---------------------------------------------------------------- 形の表
    static void BuildShapes()
    {
        parts.Clear();
        Vector3 v(float x, float y, float z) => new Vector3(x, y, z);

        // 土台
        Box("Concrete", Uv.Tile, v(-WallX - .05f, 0, WallFront - .15f), v(WallX + .05f, Plinth, WallBack + .06f), 1.2f);

        // 壁（板張り）
        Box("Siding", Uv.Wall, v(-WallX, Plinth, WallBack - .12f), v(WallX, RoofY(WallBack) - .04f, WallBack));            // 後ろ
        SideWall(-WallX, -WallX + .12f, WallFront, WallBack - .12f);                                                      // 左
        SideWall(WallX - .12f, WallX, WallFront, WallBack - .12f);                                                        // 右
        Box("Siding", Uv.Wall, v(-WallX + .12f, Plinth, WallFront), v(WallX - .12f, WindowBottom, WallFront + .12f));       // 正面の腰
        Box("Siding", Uv.Wall, v(-WallX + .12f, WindowTop, WallFront), v(WallX - .12f, RoofY(WallFront) - .04f, WallFront + .12f)); // 正面の上
        Box("Siding", Uv.Wall, v(-WallX + .12f, WindowBottom, WallFront), v(-WindowHalf, WindowTop, WallFront + .12f));
        Box("Siding", Uv.Wall, v(WindowHalf, WindowBottom, WallFront), v(WallX - .12f, WindowTop, WallFront + .12f));

        // 角の柱・幅木（黒い鉄）
        foreach (float x in new[] { -WallX - .03f, WallX - .07f })
            foreach (float z in new[] { WallFront - .04f, WallBack - .06f })
                Box("Iron", Uv.Tile, v(x, Plinth, z), v(x + .1f, RoofY(z) - .02f, z + .1f), .6f);
        Box("Iron", Uv.Tile, v(-WallX - .02f, Plinth, WallFront - .03f), v(WallX + .02f, Plinth + .08f, WallFront + .01f), .6f);

        // 窓：中の絵・ガラス 3 枚（右の 1 枚は少し開いている）・桟
        Face("Interior", Uv.Tile, v(-WindowHalf, WindowBottom - .05f, 1.55f), v(WindowHalf, WindowBottom - .05f, 1.55f),
            v(WindowHalf, WindowTop + .25f, 1.55f), v(-WindowHalf, WindowTop + .25f, 1.55f), 1f);
        P("Interior"); FixInteriorUv();
        float paneW = WindowHalf * 2 / 3f;
        for (int i = 0; i < 3; i++)
        {
            float x0 = -WindowHalf + i * paneW + (i == 2 ? -.32f : 0), z = WallFront + (i % 2 == 0 ? .02f : .06f);
            Face("Glass", Uv.Tile, v(x0, WindowBottom + .07f, z), v(x0 + paneW, WindowBottom + .07f, z),
                v(x0 + paneW, WindowTop - .02f, z), v(x0, WindowTop - .02f, z));
            FixGlassUv(i);
            Box("Iron", Uv.Tile, v(x0, WindowBottom + .06f, z - .015f), v(x0 + .035f, WindowTop, z + .015f), .5f);
            Box("Iron", Uv.Tile, v(x0 + paneW - .035f, WindowBottom + .06f, z - .015f), v(x0 + paneW, WindowTop, z + .015f), .5f);
        }
        Box("Iron", Uv.Tile, v(-WindowHalf, WindowTop - .04f, WallFront - .01f), v(WindowHalf, WindowTop + .02f, WallFront + .1f), .5f);

        // カウンターと腕木
        Box("Wood", Uv.Tile, v(-WallX + .05f, WindowBottom, WallFront - .4f), v(WallX - .05f, WindowBottom + .07f, WallFront + .2f), 1.4f);
        foreach (float x in new[] { -1.25f, 0f, 1.25f })
            Box("Iron", Uv.Tile, v(x - .025f, WindowBottom - .26f, WallFront - .36f), v(x + .025f, WindowBottom, WallFront - .1f), .5f);

        // 屋根（錆びた波板）：上の面・裏・ふち。前の鼻隠しと後ろの雨どい・たて樋
        float t = .05f;
        Vector3 fl = v(-RoofHalf, RoofFrontY, RoofFrontZ), fr = v(RoofHalf, RoofFrontY, RoofFrontZ);
        Vector3 bl = v(-RoofHalf, RoofBackY, RoofBackZ), br = v(RoofHalf, RoofBackY, RoofBackZ);
        Face("Roof", Uv.Roof, br, bl, fl, fr);                                             // 上（軒先＝後ろが v=0）
        Vector3 d = Vector3.down * t;
        Face("Iron", Uv.Tile, fr + d, fl + d, bl + d, br + d, .8f);                         // 裏（下向き）
        Face("Iron", Uv.Tile, fl + d, fr + d, fr, fl, .8f);                                 // 前のふち
        Face("Iron", Uv.Tile, br + d, bl + d, bl, br, .8f);                                 // 後ろのふち
        Face("Iron", Uv.Tile, bl + d, fl + d, fl, bl, .8f);                                 // 左
        Face("Iron", Uv.Tile, fr + d, br + d, br, fr, .8f);                                 // 右
        Box("Wood", Uv.Tile, v(-RoofHalf - .02f, RoofFrontY - .24f, RoofFrontZ - .04f), v(RoofHalf + .02f, RoofFrontY + .01f, RoofFrontZ + .02f), 1.4f);
        Box("Iron", Uv.Tile, v(-RoofHalf, RoofBackY - .14f, RoofBackZ - .02f), v(RoofHalf, RoofBackY - .04f, RoofBackZ + .1f), .6f);
        // たて樋は壁ぎわを下り、上でひじを曲げて雨どいへつなぐ
        Box("Iron", Uv.Tile, v(1.6f, Plinth, WallBack + .02f), v(1.68f, RoofBackY - .2f, WallBack + .1f), .6f);
        Box("Iron", Uv.Tile, v(1.6f, RoofBackY - .26f, WallBack + .02f), v(1.68f, RoofBackY - .18f, RoofBackZ + .02f), .6f);
        Box("Concrete", Uv.Tile, v(1.5f, 0, WallBack + .02f), v(1.78f, .05f, WallBack + .36f), .6f);

        // ネオン看板（暗い板。発光は絵の中）・片付けバイトの札・営業中（窓の中に下げる）
        Box("Signs", Uv.Atlas, v(-1.22f, WindowTop + .03f, WallFront - .1f), v(1.22f, WindowTop + .93f, WallFront - .04f), frontKey: "neon");
        Box("Signs", Uv.Atlas, v(-.86f, .3f, WallFront - .05f), v(.86f, .94f, WallFront - .02f), frontKey: "plate");
        Box("Signs", Uv.Atlas, v(-1.45f, 1.6f, WallFront + .16f), v(-.85f, 1.83f, WallFront + .18f), frontKey: "open");
        Box("Iron", Uv.Tile, v(-1.4f, 1.83f, WallFront + .165f), v(-1.39f, WindowTop, WallFront + .175f), .3f);
        Box("Iron", Uv.Tile, v(-.91f, 1.83f, WallFront + .165f), v(-.9f, WindowTop, WallFront + .175f), .3f);

        // 貼り紙（少し傾けて、テープで留める）
        Poster("poster1", v(WallX + .006f, 1.55f, .85f), Vector3.forward, 3f, .5f);         // 右の壁（ベンチ側）
        Poster("poster3", v(WallX + .006f, 1.38f, 1.6f), Vector3.forward, -4f, .46f);
        Poster("poster2", v(-WallX - .006f, 1.5f, 1.05f), Vector3.back, -2f, .5f);    // 左の壁（坂道側）
        Poster("poster2", v(.55f, 1.45f, WallBack + .006f), Vector3.left, 2.5f, .5f);    // 後ろ（階段から歩いてくる側）
        Poster("poster4", v(-.6f, 1.5f, WallBack + .006f), Vector3.left, -1.5f, .44f);
        Poster("poster1", v(1.25f, .62f, WallFront - .006f - .03f), Vector3.right, 4f, .3f); // 正面の腰の右（小さく）

        // 裸電球（左右）と鉄のかご
        foreach (float x in new[] { -1.62f, 1.62f })
        {
            Vector3 c = v(x, 2.62f, WallFront - .42f);
            Bulb("Bulb", c, .07f);
            Box("Iron", Uv.Tile, v(x - .012f, c.y + .06f, c.z - .012f), v(x + .012f, RoofY(c.z) - .04f, c.z + .012f), .3f);
            for (int k = 0; k < 4; k++)
            {
                float a = k * Mathf.PI / 2 + Mathf.PI / 4;
                var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * .1f;
                Box("Iron", Uv.Tile, c + o + v(-.008f, -.11f, -.008f), c + o + v(.008f, .09f, .008f), .3f);
            }
        }

        // 待合のベンチ（右の壁の外。座面と背もたれは木、脚は鉄）
        float bx0 = 2.4f, bx1 = 3.9f;
        for (int k = 0; k < 3; k++) Box("Wood", Uv.Tile, v(bx0, .43f, -.42f + k * .14f), v(bx1, .47f, -.31f + k * .14f), 1.2f);
        for (int k = 0; k < 2; k++) Box("Wood", Uv.Tile, v(bx0, .58f + k * .17f, .03f), v(bx1, .7f + k * .17f, .07f), 1.2f);
        foreach (float x in new[] { bx0 + .1f, bx1 - .14f })
        {
            Box("Iron", Uv.Tile, v(x, 0, -.4f), v(x + .04f, .43f, -.36f), .4f);
            Box("Iron", Uv.Tile, v(x, 0, .02f), v(x + .04f, .95f, .06f), .4f);
            Box("Iron", Uv.Tile, v(x, .38f, -.4f), v(x + .04f, .42f, .06f), .4f);
        }

        // 送迎車のりばの札（柱と両面の板）と木箱
        Vector3 pole = v(3.05f, 0, -1.25f);
        Box("Iron", Uv.Tile, pole + v(-.03f, 0, -.03f), pole + v(.03f, 2.2f, .03f), .5f);
        Box("Concrete", Uv.Tile, pole + v(-.16f, 0, -.16f), pole + v(.16f, .08f, .16f), .6f);
        Decal("Signs", "stop", pole + v(0, 1.92f, -.035f), Vector3.right, Vector3.up, .8f, .4f);
        Decal("Signs", "stop", pole + v(0, 1.92f, .035f), Vector3.left, Vector3.up, .8f, .4f);
        Box("Wood", Uv.Tile, v(2.3f, 0, 1.55f), v(2.85f, .5f, 2.1f), .6f);
        Box("Wood", Uv.Tile, v(2.38f, .5f, 1.62f), v(2.78f, .86f, 2.02f), .6f);
    }

    static void Poster(string key, Vector3 center, Vector3 right, float tiltDeg, float width)
    {
        var normal = Vector3.Cross(right, Vector3.up).normalized;      // 右と上から決まる表の向き
        var q = Quaternion.AngleAxis(tiltDeg, -normal);
        var r = q * right; var u = q * Vector3.up;
        float h = width * 704f / 512f;
        Decal("Signs", key, center, r, u, width, h);
        // テープ（上の 2 つの角）
        foreach (float s in new[] { -1f, 1f })
        {
            var c = center + r * (s * width * .42f) + u * (h * .5f) - normal * .002f;
            Decal("Signs", "tape", c, Quaternion.AngleAxis(s * 30f, -normal) * r, Quaternion.AngleAxis(s * 30f, -normal) * u, .09f, .045f);
        }
    }

    // 中の絵とガラスは面いっぱいに 1 枚（Tile の UV を 0..1 に置き直す）
    static void FixInteriorUv() => Normalize(P("Interior"), 4);
    /// <summary>ガラスは 3 枚で 1 枚の絵（左から 1/3 ずつ）。文字が 1 回だけ出る。</summary>
    static void FixGlassUv(int pane)
    {
        var p = P("Glass");
        int s = p.uv.Count - 4;
        float u0 = pane / 3f, u1 = (pane + 1) / 3f;
        p.uv[s] = new Vector2(u0, 0); p.uv[s + 1] = new Vector2(u1, 0); p.uv[s + 2] = new Vector2(u1, 1); p.uv[s + 3] = new Vector2(u0, 1);
    }
    static void Normalize(Part p, int count)
    {
        int s = p.uv.Count - count;
        p.uv[s] = new Vector2(0, 0); p.uv[s + 1] = new Vector2(1, 0); p.uv[s + 2] = new Vector2(1, 1); p.uv[s + 3] = new Vector2(0, 1);
    }

    // ---------------------------------------------------------------- 絵とマテリアル
    static Texture2D Tex(string file, bool normal = false, bool repeat = true, int max = 1024)
    {
        string path = $"{ArtDir}/{file}";
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        if (imp == null) { Debug.LogError($"[Office] 絵がありません: {path}（python ArtSource/Mansion/make_office_art.py）"); return null; }
        bool dirty = false;
        var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        if (imp.textureType != type) { imp.textureType = type; dirty = true; }
        var wrap = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        if (imp.wrapMode != wrap) { imp.wrapMode = wrap; dirty = true; }
        if (imp.maxTextureSize != max) { imp.maxTextureSize = max; dirty = true; }
        if (!imp.mipmapEnabled) { imp.mipmapEnabled = true; dirty = true; }
        if (imp.anisoLevel != 4) { imp.anisoLevel = 4; dirty = true; }
        if (dirty) imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material Mat(string name, System.Action<Material> setup)
    {
        Directory.CreateDirectory(MatDir);
        string path = $"{MatDir}/Office_{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        if (m == null) { m = new Material(lit); AssetDatabase.CreateAsset(m, path); }
        m.shader = lit;
        m.shaderKeywords = new string[0];
        m.SetFloat("_Surface", 0); m.SetFloat("_AlphaClip", 0); m.SetFloat("_Cull", 2); m.SetFloat("_Metallic", 0); m.SetFloat("_Smoothness", .2f);
        m.SetColor("_BaseColor", Color.white); m.SetColor("_EmissionColor", Color.black);
        m.SetTexture("_EmissionMap", null); m.SetTexture("_BumpMap", null);
        m.SetOverrideTag("RenderType", "Opaque");
        m.renderQueue = (int)RenderQueue.Geometry;
        m.SetFloat("_SrcBlend", 1); m.SetFloat("_DstBlend", 0); m.SetFloat("_SrcBlendAlpha", 1); m.SetFloat("_DstBlendAlpha", 0); m.SetFloat("_ZWrite", 1);
        m.SetShaderPassEnabled("DepthOnly", true); m.SetShaderPassEnabled("SHADOWCASTER", true);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        m.enableInstancing = true;
        setup(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    static void Surface(Material m, string albedo, string normal, float metallic, float smooth, float bump = 1f)
    {
        m.SetTexture("_BaseMap", Tex(albedo)); m.SetTexture("_MainTex", m.GetTexture("_BaseMap"));
        if (normal != null) { m.SetTexture("_BumpMap", Tex(normal, true)); m.SetFloat("_BumpScale", bump); m.EnableKeyword("_NORMALMAP"); }
        m.SetFloat("_Metallic", metallic); m.SetFloat("_Smoothness", smooth);
    }

    static void Glow(Material m, Texture emission, Color color)
    {
        m.SetTexture("_EmissionMap", emission);
        m.SetColor("_EmissionColor", color);
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
    }

    static Dictionary<string, Material> BuildMaterials() => new Dictionary<string, Material>
    {
        ["Siding"] = Mat("Siding", m => Surface(m, "office_siding_albedo.png", "office_siding_normal.png", 0, .18f)),
        ["Roof"] = Mat("Roof", m => Surface(m, "office_roof_albedo.png", "office_roof_normal.png", .45f, .38f, 1.2f)),
        ["Wood"] = Mat("Wood", m => Surface(m, "office_wood_albedo.png", "office_wood_normal.png", 0, .28f)),
        ["Iron"] = Mat("Iron", m => Surface(m, "office_iron_albedo.png", "office_iron_normal.png", .55f, .32f)),
        ["Concrete"] = Mat("Concrete", m => Surface(m, "office_concrete_albedo.png", "office_concrete_normal.png", 0, .1f)),
        ["Interior"] = Mat("Interior", m =>
        {
            var t = Tex("office_interior.png", repeat: false);
            m.SetTexture("_BaseMap", t); m.SetColor("_BaseColor", new Color(.5f, .5f, .5f)); m.SetFloat("_Smoothness", 0);
            Glow(m, t, new Color(1.15f, .95f, .78f));
        }),
        ["Glass"] = Mat("Glass", m =>
        {
            m.SetTexture("_BaseMap", Tex("office_glass.png", repeat: false));
            m.SetFloat("_Smoothness", .88f); m.SetFloat("_Metallic", 0);
            m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0);
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetFloat("_SrcBlend", 5); m.SetFloat("_DstBlend", 10); m.SetFloat("_SrcBlendAlpha", 1); m.SetFloat("_DstBlendAlpha", 10); m.SetFloat("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetShaderPassEnabled("DepthOnly", false); m.SetShaderPassEnabled("SHADOWCASTER", false);
        }),
        ["Signs"] = Mat("Signs", m =>
        {
            m.SetTexture("_BaseMap", Tex("office_signs.png", repeat: false, max: 2048));
            m.SetFloat("_Smoothness", .3f);
            m.SetFloat("_AlphaClip", 1); m.SetFloat("_Cutoff", .5f); m.EnableKeyword("_ALPHATEST_ON");
            m.renderQueue = (int)RenderQueue.AlphaTest;
            m.SetOverrideTag("RenderType", "TransparentCutout");
            Glow(m, Tex("office_signs_emit.png", repeat: false, max: 2048), new Color(3f, 3f, 3f));
        }),
        ["Bulb"] = Mat("Bulb", m =>
        {
            m.SetColor("_BaseColor", new Color(1f, .9f, .7f));
            Glow(m, null, new Color(4f, 2.6f, 1.2f));
            m.SetFloat("_Cull", 0);   // 低い多面体の玉なので両面
        }),
    };

    // ---------------------------------------------------------------- 実行
    [MenuItem("Roomies/Mansion/4 Build Town Office Visual")]
    internal static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("[Office] Play Mode を抜けてから実行してください。"); return; }
        BuildShapes();
        var mats = BuildMaterials();

        // メッシュは 1 つのファイルにまとめる（材料ごとに 1 つ）
        var old = AssetDatabase.LoadAllAssetsAtPath(MeshPath).OfType<Mesh>().ToDictionary(m => m.name);
        var meshes = new Dictionary<string, Mesh>();
        foreach (var kv in parts.OrderBy(k => k.Key))
        {
            string name = "Office_" + kv.Key;
            if (!old.TryGetValue(name, out var mesh)) mesh = new Mesh { name = name };
            mesh.Clear();
            mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(kv.Value.v); mesh.SetNormals(kv.Value.n); mesh.SetUVs(0, kv.Value.uv); mesh.SetTriangles(kv.Value.t, 0);
            mesh.RecalculateTangents(); mesh.RecalculateBounds();
            if (!AssetDatabase.Contains(mesh))
            {
                if (!File.Exists(MeshPath)) AssetDatabase.CreateAsset(mesh, MeshPath);
                else AssetDatabase.AddObjectToAsset(mesh, MeshPath);
            }
            EditorUtility.SetDirty(mesh);
            meshes[kv.Key] = mesh;
        }
        foreach (var kv in old) if (!meshes.ContainsKey(kv.Key.Replace("Office_", ""))) Object.DestroyImmediate(kv.Value, true);
        AssetDatabase.SaveAssets();

        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var visual = root.transform.Find("Visual");
            if (visual == null) { visual = new GameObject("Visual").transform; visual.SetParent(root.transform, false); }
            var before = new Bounds(); bool any = false;
            foreach (var r in visual.GetComponentsInChildren<Renderer>(true)) { if (!any) { before = r.bounds; any = true; } else before.Encapsulate(r.bounds); }
            for (int i = visual.childCount - 1; i >= 0; i--) Object.DestroyImmediate(visual.GetChild(i).gameObject);

            var holder = new GameObject("Placeholder").transform;
            holder.SetParent(visual, false);
            foreach (var kv in meshes)
            {
                var go = new GameObject(kv.Key, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(holder, false);
                go.GetComponent<MeshFilter>().sharedMesh = kv.Value;
                var mr = go.GetComponent<MeshRenderer>();
                mr.sharedMaterial = mats[kv.Key];
                bool glow = kv.Key == "Bulb" || kv.Key == "Interior" || kv.Key == "Glass";
                mr.shadowCastingMode = glow ? ShadowCastingMode.Off : ShadowCastingMode.On;
                mr.lightProbeUsage = LightProbeUsage.BlendProbes;
            }

            // 裸電球のあかり（影なし・弱め。朝も消さない＝昼は目立たない強さ）
            var lamp = new GameObject("Bulb light", typeof(Light));
            lamp.transform.SetParent(holder, false);
            lamp.transform.localPosition = new Vector3(0, 2.45f, WallFront - .75f);
            var light = lamp.GetComponent<Light>();
            light.type = LightType.Point; light.range = 4.5f; light.intensity = 1.8f;
            light.color = new Color(1f, .74f, .45f); light.shadows = LightShadows.None;
            light.renderMode = LightRenderMode.ForcePixel;

            // ぶつかるだけの当たり判定（ベンチ・木箱・札の柱）。見た目と一緒に替わるので Visual の中
            Col(holder, "Bench collider", new Vector3(3.15f, .47f, -.17f), new Vector3(1.5f, .94f, .55f));
            Col(holder, "Crates collider", new Vector3(2.575f, .43f, 1.825f), new Vector3(.55f, .86f, .55f));
            Col(holder, "Sign pole collider", new Vector3(3.05f, 1.1f, -1.25f), new Vector3(.12f, 2.2f, .12f));

            var after = new Bounds(); any = false;
            foreach (var r in holder.GetComponentsInChildren<Renderer>(true)) { if (!any) { after = r.bounds; any = true; } else after.Encapsulate(r.bounds); }
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            int tris = meshes.Values.Sum(m => m.triangles.Length / 3);
            Debug.Log($"[Office] 送迎受付の見た目を作り直しました（材料 {meshes.Count}・三角形 {tris}）。前の範囲 {before.min}〜{before.max} → いま {after.min}〜{after.max}");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static void Col(Transform parent, string name, Vector3 center, Vector3 size)
    {
        var go = new GameObject(name, typeof(BoxCollider));
        go.transform.SetParent(parent, false);
        // 「Ignore Raycast」：歩くときはぶつかるが、見ても受付の案内（館へ出発）は出ない（PlayerInteract は既定のマスクで光線を飛ばす）
        go.layer = 2;
        var c = go.GetComponent<BoxCollider>();
        c.center = center; c.size = size;
    }
}
#endif
