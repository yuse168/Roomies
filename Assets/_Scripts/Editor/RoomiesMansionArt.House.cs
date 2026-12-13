#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// 館の建物（壁・床・天井・階段・ギャラリー・屋根・塔・ポーチ）。座標は館の根元（MapOrigin）から。正面は −Z（町から来た人が +Z を向いて入る）。
/// 間取り（1 階の床の上面 FL）：
///   大広間 x −5〜5・z −8〜8（吹き抜け。奥の z 5〜8 は 2 階のギャラリー、右に大階段）
///   応接間 x −12〜−5・z −8〜3（暖炉）／書斎（本の部屋） x −12〜−5・z 3〜14
///   食堂 x 5〜12・z −8〜3 ／ 書き物部屋 x 5〜12・z 3〜14 ／ 奥の廊下 x −5〜5・z 8〜14（大時計）
///   正面にポーチ（z −11.2〜−8）と階段、左手前の角に丸い塔
/// </summary>
internal static partial class RoomiesMansionArt
{
    internal const float FL = .6f;          // 1 階の床の上面
    internal const float Story = 4.2f;      // 1 階の高さ
    internal const float F2 = FL + Story;   // 2 階の床（= 1 階の天井）
    internal const float Eave = 9.6f;       // 軒
    internal const float X0 = -12f, X1 = 12f, Z0 = -8f, Z1 = 14f;
    const float ExtT = .3f, IntT = .2f;

    internal struct Opening
    {
        public float At, Width, Bottom, Top; public bool Window;
        public Opening(float at, float width, float bottom, float top, bool window) { At = at; Width = width; Bottom = bottom; Top = top; Window = window; }
    }
    static Opening Door(float at, float width = 1.8f, float height = 2.9f) => new Opening(at, width, FL, FL + height, false);
    static Opening Win(float at, float y0, float w = 1.3f, float h = 2.1f) => new Opening(at, w, y0, y0 + h, true);

    /// <summary>
    /// 壁。alongX なら z=fixedC で x を a0〜a1、そうでなければ x=fixedC で z を a0〜a1。
    /// outerSign：外壁なら外側の向き（+1 / −1）。0 なら部屋どうしの間の壁（両面とも壁紙）。
    /// wainscot：腰板をつける面（+1 / −1 / 2=両面 / 0=なし）。床の高さ（y0）からだけ付ける。
    /// </summary>
    static void Wall(Ctx c, string g, bool alongX, float fixedC, float a0, float a1, float y0, float y1, Opening[] ops, int outerSign, int wainscot, bool crown = true)
    {
        float t = outerSign != 0 ? ExtT : IntT;
        ops = (ops ?? new Opening[0]).OrderBy(o => o.At).ToArray();
        Vector3 P(float along, float y, float across) => alongX ? new Vector3(along, y, fixedC + across) : new Vector3(fixedC + across, y, along);
        void Piece(float s, float e, float ya, float yb)
        {
            if (e - s < .01f || yb - ya < .01f) return;
            // 当たり判定は厚み全部
            Vector3 a = P(s, ya, -t / 2), b = P(e, yb, t / 2);
            Solid(c, Vector3.Min(a, b), Vector3.Max(a, b));
            if (outerSign != 0)
            {
                // 外：下見板（または石の土台）。内：壁紙
                float outA = outerSign > 0 ? t / 2 - .12f : -t / 2, outB = outerSign > 0 ? t / 2 : -t / 2 + .12f;
                float inA = outerSign > 0 ? -t / 2 : -t / 2 + .12f, inB = outerSign > 0 ? t / 2 - .12f : t / 2;
                Vector3 o0 = P(s, ya, outA), o1 = P(e, yb, outB);
                Box(c, g + " outside", M.Siding, Vector3.Min(o0, o1), Vector3.Max(o0, o1), 0f);
                Vector3 i0 = P(s, ya, inA), i1 = P(e, yb, inB);
                Box(c, g, M.Wall, Vector3.Min(i0, i1), Vector3.Max(i0, i1), 0f, 1f);
            }
            else Box(c, g, M.Wall, Vector3.Min(a, b), Vector3.Max(a, b), 0f, 1f);
            foreach (int side in Sides(outerSign == 0 ? 2 : -outerSign))
            {
                if (wainscot == side || wainscot == 2)
                    if (Mathf.Abs(ya - y0) < .01f) Wainscot(c, g, s, e, ya, Mathf.Min(yb, ya + 1.05f), side);
                if (crown && Mathf.Abs(yb - y1) < .01f) Strip(c, g, M.Trim, s, e, y1 - .16f, y1, side, .07f);
            }
        }
        void Wainscot(Ctx cc, string gg, float s, float e, float ya, float yb, int side)
        {
            Strip(cc, gg, M.Walnut, s, e, ya, yb, side, .035f);
            Strip(cc, gg, M.Walnut, s, e, ya, ya + .16f, side, .055f);           // 幅木
            if (yb - ya > .9f) Strip(cc, gg, M.Trim, s, e, yb - .06f, yb + .02f, side, .06f);   // 腰の見切り
            // 腰板の枠（縦の桟）
            for (float x = s + .55f; x < e - .3f; x += .9f) Strip(cc, gg, M.Walnut, x - .04f, x + .04f, ya + .16f, yb - .06f, side, .05f, 0f);
        }
        void Strip(Ctx cc, string gg, M mat, float s, float e, float ya, float yb, int side, float depth, float bevel = .008f)
        {
            if (e - s < .02f) return;
            float face = side * t / 2;
            Vector3 a = P(s, ya, face), b = P(e, yb, face + side * depth);
            Box(cc, gg, mat, Vector3.Min(a, b), Vector3.Max(a, b), bevel);
        }

        // 横に重なる開口（1 階と 2 階の窓など）は 1 つの「列」にまとめ、縦に積む
        var columns = new List<List<Opening>>();
        foreach (var o in ops)
        {
            var last = columns.Count > 0 ? columns[columns.Count - 1] : null;
            if (last != null && o.At - o.Width / 2 < last.Max(q => q.At + q.Width / 2)) last.Add(o);
            else columns.Add(new List<Opening> { o });
        }
        float cur = a0;
        foreach (var col in columns)
        {
            float cs = col.Min(q => q.At - q.Width / 2), ce = col.Max(q => q.At + q.Width / 2);
            Piece(cur, cs, y0, y1);
            float ycur = y0;
            foreach (var q in col.OrderBy(q => q.Bottom))
            {
                float qs = q.At - q.Width / 2, qe = q.At + q.Width / 2;
                Piece(cs, ce, ycur, q.Bottom);
                Piece(cs, qs, q.Bottom, q.Top);
                Piece(qe, ce, q.Bottom, q.Top);
                ycur = q.Top;
            }
            Piece(cs, ce, ycur, y1);
            cur = ce;
        }
        Piece(cur, a1, y0, y1);
        foreach (var o in ops)
        {
            float s = o.At - o.Width / 2, e = o.At + o.Width / 2;
            // 枠（両面）
            foreach (int side in new[] { -1, 1 })
            {
                Strip(c, g, M.Trim, s - .12f, s, o.Bottom, o.Top + .12f, side, .05f);
                Strip(c, g, M.Trim, e, e + .12f, o.Bottom, o.Top + .12f, side, .05f);
                Strip(c, g, M.Trim, s - .2f, e + .2f, o.Top + .12f, o.Top + .28f, side, .08f);   // 上のかまち
                if (o.Window) Strip(c, g, M.Trim, s - .16f, e + .16f, o.Bottom - .07f, o.Bottom, side, .1f);
            }
            if (o.Window)
            {
                // 内側の抱き（壁の厚みの面）
                Vector3 j0 = P(s, o.Bottom, -t / 2), j1 = P(e, o.Bottom + .03f, t / 2);
                Box(c, g, M.Trim, Vector3.Min(j0, j1), Vector3.Max(j0, j1), .005f);
                // 光る窓ガラス（夕方の光）と格子
                var center = P((s + e) / 2, (o.Bottom + o.Top) / 2, 0);
                var size = alongX ? new Vector3(e - s, o.Top - o.Bottom, .03f) : new Vector3(.03f, o.Top - o.Bottom, e - s);
                Box(c, "Glow windows", M.Glass, center - size / 2, center + size / 2, 0, o.Top - o.Bottom);
                Vector3 mh = alongX ? new Vector3(e - s, .05f, .08f) : new Vector3(.08f, .05f, e - s);
                Vector3 mv = alongX ? new Vector3(.05f, o.Top - o.Bottom, .08f) : new Vector3(.08f, o.Top - o.Bottom, .05f);
                Box(c, g, M.Trim, center - mh / 2 + Vector3.up * (o.Top - o.Bottom) * .17f, center + mh / 2 + Vector3.up * (o.Top - o.Bottom) * .17f, .005f);
                Box(c, g, M.Trim, center - mv / 2, center + mv / 2, .005f);
                if (c.Ruined && c.Chance(.75f) && outerSign != 0) BoardUp(c, g + " outside", P((s + e) / 2, (o.Bottom + o.Top) / 2, outerSign * (t / 2 + .04f)), e - s, o.Top - o.Bottom, alongX);
                if (outerSign != 0)
                {
                    int inSide = -outerSign;
                    if (c.Ruined && c.Chance(.45f)) BoardUp(c, g, P((s + e) / 2, (o.Bottom + o.Top) / 2, inSide * (t / 2 + .04f)), e - s, o.Top - o.Bottom, alongX);
                    // 2 階の窓は、大広間（吹き抜け）から見える正面の窓だけ（ほかは部屋の天井の上で見えない）
                    bool seen = o.Bottom < F2 || (alongX && Mathf.Abs(fixedC - Z0) < .01f && Mathf.Abs(o.At) < 5f);
                    if (seen) Drapes(c, g, P, s, e, o.Bottom, o.Top, inSide * (t / 2), inSide, o.Bottom < F2 ? FL + .04f : F2 + .3f);
                }
            }
        }
    }

    static IEnumerable<int> Sides(int which) { if (which == 2) { yield return -1; yield return 1; } else yield return which; }

    /// <summary>窓の内側のカーテン（左右の厚手の布と、上の飾り布・金の棒）。ボロい館は短く破れて、片方が無いこともある。</summary>
    static void Drapes(Ctx c, string g, System.Func<float, float, float, Vector3> P, float s, float e, float bottom, float top, float face, int side, float floorY)
    {
        float rodY = top + .42f;
        var k = c.K(g);
        Vector3 rodA = P(s - .45f, rodY, face + side * .12f), rodB = P(e + .45f, rodY, face + side * .12f);
        k.Cylinder((int)M.Gilt, rodA, rodB, .025f, 8);
        foreach (var end in new[] { rodA, rodB }) k.Sphere((int)M.Gilt, end, .045f, 5, 8);
        foreach (int lr in new[] { -1, 1 })
        {
            if (c.Ruined && c.Chance(.3f)) continue;
            float a0 = lr < 0 ? s - .42f : e + .02f, a1 = lr < 0 ? s - .02f : e + .42f;
            float low = c.Ruined ? Mathf.Max(floorY, bottom - c.R(-.4f, .5f)) : floorY;
            // ひだ（少しずつ前後にずらした 3 枚）
            for (int f = 0; f < 3; f++)
            {
                float f0 = Mathf.Lerp(a0, a1, f / 3f), f1 = Mathf.Lerp(a0, a1, (f + 1) / 3f) + .02f;
                float depth = face + side * (.05f + (f % 2) * .05f);
                Vector3 m0 = P(f0, low, depth), m1 = P(f1, rodY - .02f, depth + side * .07f);
                var center = (m0 + m1) / 2; var size = Vector3.Max(m1 - m0, -(m1 - m0));
                Quaternion tilt = c.Ruined ? Quaternion.Euler(c.R(-2, 2), 0, c.R(-2, 2)) : Quaternion.identity;
                k.RoundBox((int)M.Velvet, center, size, .03f, 1, tilt);
            }
            // タッセル（まとめひも）
            if (!c.Ruined) k.Sphere((int)M.Gilt, P(lr < 0 ? a1 - .05f : a0 + .05f, bottom + .2f, face + side * .17f), .04f, 5, 8);
        }
        // 上の飾り布
        if (!c.Ruined || c.Chance(.5f))
        {
            Vector3 v0 = P(s - .5f, rodY - .05f, face + side * .02f), v1 = P(e + .5f, rodY + .32f, face + side * .2f);
            k.RoundBox((int)M.Velvet, (v0 + v1) / 2, Vector3.Max(v1 - v0, -(v1 - v0)), .05f, 2);
        }
    }

    /// <summary>ボロい館の、窓に打ち付けた板（2〜3 枚、斜め）。</summary>
    static void BoardUp(Ctx c, string g, Vector3 center, float w, float h, bool alongX)
    {
        int n = c.Rng.Next(2, 4);
        for (int i = 0; i < n; i++)
        {
            float tilt = c.R(-35f, 35f);
            var rot = alongX ? Quaternion.Euler(0, 0, tilt) : Quaternion.Euler(tilt, 0, 0);
            Vector3 off = Vector3.up * (h * (i + .5f) / n - h / 2);
            Vector3 size = alongX ? new Vector3(w * 1.25f, .17f, .04f) : new Vector3(.04f, .17f, w * 1.25f);
            BoxR(c, g, M.Oak, center + off, size, rot, .01f);
            // 釘
            foreach (float k in new[] { -.5f, .5f })
            {
                Vector3 nail = center + off + rot * (alongX ? new Vector3(k * w * 1.1f, 0, 0) : new Vector3(0, 0, k * w * 1.1f));
                BoxR(c, g, M.Iron, nail, Vector3.one * .035f, rot, .01f);
            }
        }
    }

    static void BuildHouse(Ctx c)
    {
        // ---------------- 土台（石）と 1 階の床
        Box(c, "House exterior", M.Stone, new Vector3(X0 - .25f, -.05f, Z0 - .25f), new Vector3(X1 + .25f, FL - .04f, Z1 + .25f), .03f, 1.2f);
        Solid(c, new Vector3(X0, -.05f, Z0), new Vector3(X1, FL, Z1), "wood");
        // 床板（部屋ごとに少し向きを変えると単調にならないが、ここでは x 方向にそろえる）
        Box(c, "Floor", M.Floor, new Vector3(X0 + .1f, FL - .02f, Z0 + .1f), new Vector3(X1 - .1f, FL, Z1 - .1f), 0, 1.44f);

        // ---------------- 外壁（1 階と 2 階を 1 枚で。窓は 1 階と 2 階）
        float w1 = FL + .95f, w2 = F2 + 1.1f;
        Wall(c, "Front wall", true, Z0, X0, X1, FL, Eave, new[]
        {
            Win(-9.5f, w1), Win(-6.6f, w1), Door(0, 2.4f, 3.1f), Win(6.6f, w1), Win(9.5f, w1),
            Win(-9f, w2), Win(-4.5f, w2, 1.1f, 2.4f), Win(0, w2 + .3f, 1.6f, 2.6f), Win(4.5f, w2, 1.1f, 2.4f), Win(9f, w2),
        }, -1, 1);
        Wall(c, "Back wall", true, Z1, X0, X1, FL, Eave, new[]
        {
            Win(-9.5f, w1), Win(-6.5f, w1), Win(0, w1, 1.8f, 2.3f), Win(6.5f, w1), Win(9.5f, w1),
            Win(-8f, w2), Win(-3f, w2), Win(3f, w2), Win(8f, w2),
        }, 1, -1);
        Wall(c, "West wall", false, X0, Z0, Z1, FL, Eave, new[]
        {
            Win(-4.5f, w1), Win(-.5f, w1), Win(6.5f, w1), Win(10.5f, w1),
            Win(-3f, w2), Win(3f, w2), Win(9f, w2),
        }, -1, 1);
        Wall(c, "East wall", false, X1, Z0, Z1, FL, Eave, new[]
        {
            Win(-4.5f, w1), Win(-.5f, w1), Win(6.5f, w1), Win(10.5f, w1),
            Win(-3f, w2), Win(3f, w2), Win(9f, w2),
        }, 1, -1);

        // ---------------- 部屋の間の壁
        Wall(c, "Hall walls", false, -5, Z0 + ExtT / 2, 8, FL, Eave, new[] { Door(-6f, 1.9f, 3.1f) }, 0, 2);
        Wall(c, "Hall walls", false, 5, Z0 + ExtT / 2, 8, FL, Eave, new[] { Door(-6f, 1.9f, 3.1f) }, 0, 2);
        Wall(c, "Hall walls", true, 8, -5, 5, FL, F2 - .2f, new[] { Door(0, 3f, 3.2f) }, 0, 2);
        Wall(c, "Hall walls", true, 8, -5, 5, F2, Eave, null, 0, -1);      // ギャラリーの奥の壁（肖像画を掛ける）
        Wall(c, "Room walls", true, 3, X0 + ExtT / 2, -5, FL, F2, new[] { Door(-8.5f) }, 0, 2);
        Wall(c, "Room walls", true, 3, 5, X1 - ExtT / 2, FL, F2, new[] { Door(8.5f) }, 0, 2);
        Wall(c, "Room walls", false, -5, 8, Z1 - ExtT / 2, FL, F2, new[] { Door(11f) }, 0, 2);
        Wall(c, "Room walls", false, 5, 8, Z1 - ExtT / 2, FL, F2, new[] { Door(11f) }, 0, 2);

        // ---------------- 天井（部屋は 1 階の高さ、大広間は吹き抜け）
        foreach (var (x0, x1, z0, z1) in new[] { (X0, -5f, Z0, Z1), (5f, X1, Z0, Z1), (-5f, 5f, 8f, Z1) })
        {
            Box(c, "Ceilings", M.Plaster, new Vector3(x0, F2 - .2f, z0), new Vector3(x1, F2, z1), 0, 2f);
            Solid(c, new Vector3(x0, F2 - .2f, z0), new Vector3(x1, F2, z1));
            // 梁
            for (float z = z0 + 1.6f; z < z1 - .8f; z += 2.2f) Box(c, "Ceilings", M.Walnut, new Vector3(x0 + .1f, F2 - .45f, z - .12f), new Vector3(x1 - .1f, F2 - .2f, z + .12f), .02f);
        }
        // 大広間の高い天井（格天井）
        if (!c.Ruined) Box(c, "Hall ceiling", M.Plaster, new Vector3(-5, Eave - .2f, Z0), new Vector3(5, Eave, 8), 0, 2f);
        else
        {
            // 屋根の穴の真下（x −2〜2・z −4〜1）だけ天井が抜けて、空と折れた梁が見える
            Box(c, "Hall ceiling", M.Plaster, new Vector3(-5, Eave - .2f, Z0), new Vector3(-2, Eave, 8), 0, 2f);
            Box(c, "Hall ceiling", M.Plaster, new Vector3(2, Eave - .2f, Z0), new Vector3(5, Eave, 8), 0, 2f);
            Box(c, "Hall ceiling", M.Plaster, new Vector3(-2, Eave - .2f, Z0), new Vector3(2, Eave, -4), 0, 2f);
            Box(c, "Hall ceiling", M.Plaster, new Vector3(-2, Eave - .2f, 1), new Vector3(2, Eave, 8), 0, 2f);
            for (int i = 0; i < 7; i++)   // 穴のふちのぎざぎざ（漆喰と板）
                BoxR(c, "Hall ceiling", i % 2 == 0 ? M.Plaster : M.Oak, new Vector3(c.R(-2f, 2f), Eave - .25f, i < 4 ? -3.85f : .85f), new Vector3(c.R(.3f, .8f), .06f, c.R(.2f, .45f)), Quaternion.Euler(c.R(-15, 15), c.R(-20, 20), c.R(-10, 10)), .01f);
            // 床に落ちた梁
            BoxR(c, "Hall", M.Walnut, new Vector3(-.6f, FL + .3f, -2.2f), new Vector3(.24f, .24f, 3.6f), Quaternion.Euler(8, 25, 14), .02f);
            SolidR(c, new Vector3(-.6f, FL + .3f, -2.2f), new Vector3(.24f, .24f, 3.6f), Quaternion.Euler(8, 25, 14));
            // 屋根の穴から差し込む光
            SpotLight(c, "Light through roof", new Vector3(0, Eave + 3f, -1.5f), new Vector3(80, 10, 0), new Color(1f, .78f, .55f), 7f, 18f, 38f);
        }
        for (float x = -4f; x <= 4.01f; x += 2f) Box(c, "Hall ceiling", M.Walnut, new Vector3(x - .14f, Eave - .55f, Z0 + .15f), new Vector3(x + .14f, Eave - .2f, 8), .02f);
        for (float z = -6f; z <= 6.01f; z += 3f) Box(c, "Hall ceiling", M.Walnut, new Vector3(-5, Eave - .5f, z - .12f), new Vector3(5, Eave - .2f, z + .12f), .02f);

        BuildStairsAndGallery(c);
        BuildFrontDoor(c);
        BuildRoof(c);
        BuildTower(c);
        BuildPorch(c);
    }

    // ---------------- 大階段（右手、手前から奥へ上がる）とギャラリー（奥の 2 階）
    internal const float StairX0 = 2.3f, StairX1 = 4.75f, StairZ0 = -3.2f, StairZ1 = 5f;
    static void BuildStairsAndGallery(Ctx c)
    {
        string g = "Stairs";
        int steps = 21;
        float rise = (F2 - FL) / steps, run = (StairZ1 - StairZ0) / steps;
        for (int i = 0; i < steps; i++)
        {
            float z = StairZ0 + i * run, y = FL + (i + 1) * rise;
            if (c.Ruined && (i == 7 || i == 8)) { Box(c, g, M.Dark, new Vector3(StairX0 + .1f, y - rise, z), new Vector3(StairX1 - .1f, y - .06f, z + run), .01f); continue; }
            Box(c, g, M.Walnut, new Vector3(StairX0, y - .06f, z - .03f), new Vector3(StairX1, y, z + run), .015f);          // 踏み板
            Box(c, g, M.Walnut, new Vector3(StairX0 + .05f, y - rise, z - .02f), new Vector3(StairX1 - .05f, y - .06f, z), .005f);     // 蹴込み
            if (!(c.Ruined && i % 4 == 1))
                Box(c, g, M.Carpet, new Vector3(StairX0 + .45f, y, z + .02f), new Vector3(StairX1 - .45f, y + .015f, z + run - .02f), .004f, 2.5f);
        }
        // 階段の下は板でふさぐ（側桁と腰板）
        var slope = Quaternion.Euler(-Mathf.Atan2(F2 - FL, StairZ1 - StairZ0) * Mathf.Rad2Deg, 0, 0);
        float len = Vector2.Distance(new Vector2(StairZ0, FL), new Vector2(StairZ1, F2));
        Vector3 mid = new Vector3(0, (FL + F2) / 2, (StairZ0 + StairZ1) / 2);
        BoxR(c, g, M.Walnut, new Vector3(StairX0 - .06f, mid.y - .15f, mid.z), new Vector3(.12f, .45f, len), slope, .02f);
        // 斜めの坂（歩く当たり判定）
        SolidR(c, new Vector3((StairX0 + StairX1) / 2, mid.y - .1f + rise * .5f, mid.z), new Vector3(StairX1 - StairX0, .2f, len + .2f), slope, "carpet");
        // 階段の下の三角の壁（壁紙）
        for (int i = 0; i < steps; i += 1)
        {
            float z = StairZ0 + i * run, y = FL + (i + 1) * rise;
            Box(c, g, M.Wall, new Vector3(StairX0 - .02f, FL, z), new Vector3(StairX0 + .02f, y - .2f, z + run), 0);
        }
        // 手すり（開いている側 x=StairX0）と手すり子
        for (int i = 0; i <= steps; i++)
        {
            float z = StairZ0 + i * run + run * .5f, y = FL + (i + 1) * rise;
            if (i == steps) break;
            if (c.Ruined && (i % 5 == 2 || i == 8)) continue;   // 抜けた手すり子
            Baluster(c, g, new Vector3(StairX0 + .1f, y, z), .9f);
        }
        float railTilt = Mathf.Atan2(F2 - FL, StairZ1 - StairZ0) * Mathf.Rad2Deg;
        BoxR(c, g, M.Walnut, new Vector3(StairX0 + .1f, mid.y + .95f, mid.z), new Vector3(.1f, .08f, len), slope, .03f);
        SolidR(c, new Vector3(StairX0 + .1f, mid.y + .5f, mid.z), new Vector3(.12f, 1.1f, len), slope);
        // 親柱
        Newel(c, g, new Vector3(StairX0 + .1f, FL, StairZ0 - .1f));
        // 右の壁側の手すり（壁に付ける）
        BoxR(c, g, M.Walnut, new Vector3(StairX1 - .03f, mid.y + .9f, mid.z), new Vector3(.06f, .06f, len), slope, .02f);

        // ギャラリー（奥の 2 階、x −5〜5・z 5〜8）
        g = "Gallery";
        Box(c, g, M.Walnut, new Vector3(-5, F2 - .35f, StairZ1), new Vector3(5, F2, 8), .02f);
        Box(c, g, M.Floor, new Vector3(-4.9f, F2, StairZ1 + .05f), new Vector3(4.9f, F2 + .01f, 7.9f), 0, 1.44f);
        Box(c, g, M.Carpet, new Vector3(-4f, F2 + .01f, 6.1f), new Vector3(4.6f, F2 + .025f, 7.1f), .004f, 2.5f);
        Solid(c, new Vector3(-5, F2 - .35f, StairZ1), new Vector3(5, F2, 8), "wood");
        // ギャラリーの手すり（階段の上がり口 x 2.3〜4.75 は開ける）
        for (float x = -4.8f; x < StairX0 - .1f; x += .32f)
        {
            if (c.Ruined && (Mathf.RoundToInt(x * 3) % 7 == 0)) continue;
            Baluster(c, g, new Vector3(x, F2, StairZ1 + .12f), .95f);
        }
        Box(c, g, M.Walnut, new Vector3(-5f, F2 + .95f, StairZ1 + .05f), new Vector3(StairX0, F2 + 1.05f, StairZ1 + .2f), .03f);
        Solid(c, new Vector3(-5f, F2, StairZ1 + .05f), new Vector3(StairX0, F2 + 1.1f, StairZ1 + .2f));
        Newel(c, g, new Vector3(StairX0 - .05f, F2, StairZ1 + .12f));
        // ギャラリーの床の縁の飾り（下から見える）
        Box(c, g, M.Trim, new Vector3(-5, F2 - .45f, StairZ1 - .06f), new Vector3(5, F2 - .3f, StairZ1 + .02f), .01f);
        // 吹き抜けの 2 階の高さに、壁を回る見切り
        foreach (float x in new[] { -4.9f, 4.9f })
            Box(c, "Hall ceiling", M.Trim, new Vector3(x - .06f, F2 - .1f, Z0 + .2f), new Vector3(x + .06f, F2 + .05f, StairZ1), .01f);
    }

    internal static void Baluster(Ctx c, string g, Vector3 at, float h)
    {
        var k = c.K(g);
        k.Push(at, Quaternion.identity);
        k.Lathe((int)M.Trim, new[] { (.04f, 0f), (.04f, .08f), (.025f, .12f), (.03f, h * .3f), (.045f, h * .45f), (.03f, h * .6f), (.022f, h * .85f), (.035f, h * .92f), (.035f, h) }, 10, true, false, .5f);
        k.Pop();
    }

    static void Newel(Ctx c, string g, Vector3 at)
    {
        Box(c, g, M.Walnut, at + new Vector3(-.12f, 0, -.12f), at + new Vector3(.12f, 1.15f, .12f), .02f);
        var k = c.K(g);
        k.Push(at + Vector3.up * 1.15f, Quaternion.identity);
        k.Lathe((int)M.Walnut, new[] { (.15f, 0f), (.15f, .05f), (.08f, .09f), (.1f, .16f), (.04f, .24f), (0f, .27f) }, 14, false, true, .5f);
        k.Pop();
    }

    // ---------------- 正面の扉（両開き、内へ開けてある）
    static void BuildFrontDoor(Ctx c)
    {
        foreach (int side in new[] { -1, 1 })
        {
            var k = c.K("Front door");
            float hinge = side * 1.2f;
            k.Push(new Vector3(hinge, FL, Z0 + .1f), Quaternion.Euler(0, side * 100f, 0));
            // 扉の板（ヒンジから −side 向きへ 1.2m）
            k.RoundBox((int)M.Walnut, new Vector3(-side * .6f, 1.55f, 0), new Vector3(1.18f, 3.08f, .08f), .015f, 1);
            k.RoundBox((int)M.Glass, new Vector3(-side * .6f, 2.25f, 0), new Vector3(.6f, 1.0f, .09f), 0, 1);
            foreach (float y in new[] { .9f, 1.6f }) k.RoundBox((int)M.Walnut, new Vector3(-side * .6f, y, 0), new Vector3(.9f, .05f, .11f), .01f, 1);
            k.Sphere((int)M.Gilt, new Vector3(-side * 1.05f, 1.45f, -.08f), .045f, 6, 8);
            k.Pop();
        }
        // 敷居とドアマット
        Box(c, "Front door", M.Stone, new Vector3(-1.3f, FL - .02f, Z0 - .2f), new Vector3(1.3f, FL + .03f, Z0 + .2f), .01f);
    }

    // ---------------- 屋根（x 方向の棟、正面にもう一つの破風）
    static void BuildRoof(Ctx c)
    {
        string g = "Roof";
        float ridgeY = Eave + 4.6f, ridgeZ = (Z0 + Z1) / 2;
        float over = .8f;
        foreach (int side in new[] { -1, 1 })
        {
            float zEave = side < 0 ? Z0 - over : Z1 + over;
            float dz = ridgeZ - zEave, dy = ridgeY - (Eave - .25f);
            float len = Mathf.Sqrt(dz * dz + dy * dy);
            float ang = Mathf.Atan2(dy, Mathf.Abs(dz)) * Mathf.Rad2Deg;
            var rot = Quaternion.Euler(side < 0 ? -ang : ang, 0, 0);
            Vector3 mid = new Vector3(0, (ridgeY + Eave - .25f) / 2 + .1f, (ridgeZ + zEave) / 2);
            // ボロい館は、屋根に穴（板が抜けている所）
            if (c.Ruined && side < 0)
            {
                BoxR(c, g, M.Shingle, mid + rot * new Vector3(-7.4f, 0, 0), new Vector3(10.6f, .22f, len), rot, .03f, 1f);
                BoxR(c, g, M.Shingle, mid + rot * new Vector3(7.4f, 0, 0), new Vector3(10.6f, .22f, len), rot, .03f, 1f);
                BoxR(c, g, M.Shingle, mid + rot * new Vector3(0, 0, -len * .3f), new Vector3(4.2f, .22f, len * .4f), rot, .03f, 1f);
                for (int i = 0; i < 5; i++)   // 折れた垂木
                    BoxR(c, g, M.Oak, mid + rot * new Vector3(-1.6f + i * .8f, -.1f, len * .2f), new Vector3(.12f, .14f, len * .55f), rot * Quaternion.Euler(c.R(-4, 4), 0, c.R(-6, 6)), .02f);
            }
            else BoxR(c, g, M.Shingle, mid, new Vector3(X1 - X0 + 2 * over, .22f, len), rot, .03f, 1f);
            // 軒の飾り板
            Box(c, g, M.Trim, new Vector3(X0 - over, Eave - .5f, zEave - .05f * side), new Vector3(X1 + over, Eave - .2f, zEave + .1f * side), .02f);
        }
        // 棟の飾り（鉄の柵の先）
        Box(c, g, M.Iron, new Vector3(X0 + 1, ridgeY + .1f, ridgeZ - .05f), new Vector3(X1 - 1, ridgeY + .18f, ridgeZ + .05f), .01f);
        for (float x = X0 + 1.5f; x <= X1 - 1.4f; x += 1.5f)
        {
            Box(c, g, M.Iron, new Vector3(x - .03f, ridgeY, ridgeZ - .03f), new Vector3(x + .03f, ridgeY + .6f, ridgeZ + .03f), .005f);
            var k = c.K(g); k.Push(new Vector3(x, ridgeY + .6f, ridgeZ), Quaternion.identity);
            k.Lathe((int)M.Iron, new[] { (.06f, 0f), (.02f, .2f), (0f, .3f) }, 6, false, true, .5f); k.Pop();
        }
        // 両端の三角の壁（下見板）
        foreach (float x in new[] { X0, X1 })
        {
            var k = c.K("Roof gables");
            var tri = new[] { new Vector2(Z0, Eave), new Vector2(Z1, Eave), new Vector2(ridgeZ, ridgeY) };
            // Extrude は xy の多角形を z へ伸ばす。x を z に、y を y に置くため 90 度回す
            k.Push(new Vector3(x, 0, 0), Quaternion.Euler(0, -90, 0));
            k.Extrude((int)M.Siding, tri, -.15f, .15f, 1f);
            k.Pop();
            // 破風の丸窓
            k.Push(new Vector3(x + (x < 0 ? -.17f : .17f), Eave + 1.7f, ridgeZ), Quaternion.Euler(0, 0, 90));
            k.Lathe((int)M.Glass, new[] { (.55f, -.01f), (.55f, .01f) }, 18, true, true);
            k.Pop();
            c.K("Roof gables").Torus((int)M.Trim, new Vector3(x + (x < 0 ? -.18f : .18f), Eave + 1.7f, ridgeZ), Quaternion.Euler(0, 0, 90), .6f, .06f, 20, 6);
        }
        // 正面の破風（ポーチの上、2 階の真ん中の窓の上）
        {
            var k = c.K("Roof gables");
            float y0 = Eave - .2f, top = Eave + 3.2f, half = 3.2f;
            k.Push(new Vector3(0, 0, Z0 - .2f), Quaternion.identity);
            k.Extrude((int)M.Siding, new[] { new Vector2(-half, y0), new Vector2(half, y0), new Vector2(0, top) }, -.15f, .15f, 1f);
            k.Pop();
            foreach (int side in new[] { -1, 1 })
            {
                float dx = half + .6f, dy = top - y0 + .45f;
                float l = Mathf.Sqrt(dx * dx + dy * dy), a = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                // 奥は母屋の屋根の中へ入る（棟の高さが母屋の屋根と交わる所まで）
                Vector3 mid = new Vector3(side * dx / 2, y0 + dy / 2 - .3f, Z0 + 3.6f);
                BoxR(c, g, M.Shingle, mid, new Vector3(l, .2f, 8f), Quaternion.Euler(0, 0, side < 0 ? a : -a), .03f);
                // 破風の飾り板（ジンジャーブレッド）
                BoxR(c, g, M.Trim, new Vector3(side * dx / 2, y0 + dy / 2 - .55f, Z0 - .45f), new Vector3(l, .3f, .1f), Quaternion.Euler(0, 0, side < 0 ? a : -a), .02f);
            }
            // 飾りの扇
            k.Push(new Vector3(0, top - 1.1f, Z0 - .4f), Quaternion.Euler(90, 0, 0));
            k.Lathe((int)M.Trim, new[] { (.75f, 0f), (.75f, .06f) }, 16, true, true);
            k.Pop();
        }
    }

    // ---------------- 左手前の丸い塔
    internal static readonly Vector3 TowerAt = new Vector3(X0 + .3f, 0, Z0 - 2.35f);   // 正面の壁の前（家の中に入り込まない）
    static void BuildTower(Ctx c)
    {
        string g = "Tower";
        var k = c.K(g);
        float r = 2.3f, top = Eave + 2.4f;
        k.Push(TowerAt, Quaternion.identity);
        k.Lathe((int)M.Stone, new[] { (r + .15f, -.05f), (r + .15f, FL), (r, FL + .05f) }, 28, false, false, 1.2f);
        k.Lathe((int)M.Siding, new[] { (r, FL), (r, top) }, 28, false, false, 1f);
        // 階ごとの帯
        foreach (float y in new[] { F2, top - .2f }) k.Lathe((int)M.Trim, new[] { (r + .02f, y - .15f), (r + .12f, y - .1f), (r + .12f, y + .1f), (r + .02f, y + .15f) }, 28, false, false, .5f);
        // とがった屋根と風見
        k.Lathe((int)M.Shingle, new[] { (r + .5f, top), (r + .2f, top + .3f), (1.2f, top + 2.6f), (.15f, top + 5.2f), (0f, top + 5.4f) }, 28, false, true, 1f);
        k.Lathe((int)M.Iron, new[] { (.05f, top + 5.3f), (.05f, top + 6.4f) }, 8, true, false);
        k.Sphere((int)M.Gilt, new Vector3(0, top + 6.0f, 0), .12f, 6, 10);
        k.Pop();
        // 風見の馬（板で切り抜いた形）
        {
            var kk = c.K(g);
            kk.Push(TowerAt + new Vector3(0, top + 6.45f, 0), Quaternion.Euler(0, 30, 0));
            var horse = new[] { new Vector2(-.45f, 0), new Vector2(.35f, 0), new Vector2(.5f, .25f), new Vector2(.42f, .42f), new Vector2(.2f, .3f), new Vector2(-.3f, .32f), new Vector2(-.5f, .15f) };
            kk.Extrude((int)M.Iron, horse, -.015f, .015f);
            kk.Pop();
        }
        // 塔の窓（光る縦長の窓をぐるりと 5 つずつ 2 段）
        foreach (float y in new[] { FL + 1.2f, F2 + 1.3f, top - 1.6f })
            for (int i = 0; i < 5; i++)
            {
                float a = -100f + i * 50f;
                var rot = Quaternion.Euler(0, a, 0);
                Vector3 dir = rot * Vector3.back;
                if (dir.z > -.3f && dir.x > -.5f) continue;   // 家に埋まる側は作らない
                Vector3 p = TowerAt + dir * (r + .02f) + Vector3.up * (y + .8f);
                float h = y > top - 2 ? 1.1f : 1.8f;
                BoxR(c, "Glow windows", M.Glass, p, new Vector3(.75f, h, .04f), rot, 0);
                BoxR(c, g, M.Trim, p + dir * .03f + Vector3.up * (h / 2 + .1f), new Vector3(1.05f, .18f, .1f), rot, .02f);
                BoxR(c, g, M.Trim, p + dir * .03f - Vector3.up * (h / 2 + .06f), new Vector3(.95f, .1f, .14f), rot, .02f);
                BoxR(c, g, M.Trim, p + dir * .04f, new Vector3(.05f, h, .06f), rot, .005f);
                if (c.Ruined && i % 2 == 0) BoardUp(c, g, p + dir * .07f, .75f, h, true);
            }
        SolidR(c, TowerAt + Vector3.up * 6f, new Vector3(r * 1.6f, 12f, r * 1.6f), Quaternion.Euler(0, 45, 0));
    }

    // ---------------- 正面のポーチ（デッキ・柱・屋根・手すり・階段）
    static void BuildPorch(Ctx c)
    {
        string g = "Porch";
        float pz0 = Z0 - 3.2f, pz1 = Z0, roofY = FL + 3.7f;
        Box(c, g, M.Stone, new Vector3(X0 + 2.9f, -.05f, pz0), new Vector3(X1 - .4f, FL - .05f, pz1), .03f, 1.2f);
        Box(c, g, M.Floor, new Vector3(X0 + 2.8f, FL - .07f, pz0 - .05f), new Vector3(X1 - .3f, FL, pz1), .01f, 1.44f);
        Solid(c, new Vector3(X0 + 2.8f, -.05f, pz0 - .05f), new Vector3(X1 - .3f, FL, pz1), "wood");
        // 階段（真ん中、3 段）と坂の当たり判定
        for (int i = 0; i < 3; i++)
        {
            float y = FL - (i + 1) * .2f + .2f, z = pz0 - (i + 1) * .4f;
            Box(c, g, M.Floor, new Vector3(-2.1f, -.05f, z), new Vector3(2.1f, y, z + .42f), .015f, 1.44f);
        }
        SolidR(c, new Vector3(0, FL / 2 - .12f, pz0 - .6f), new Vector3(4.2f, .2f, 1.5f), Quaternion.Euler(-Mathf.Atan2(FL, 1.2f) * Mathf.Rad2Deg, 0, 0), "wood");
        // 柱（ろくろ挽き）と、柱の間の手すり（階段の所は開ける）
        float[] cols = { X0 + 3.1f, -6.5f, -2.3f, 2.3f, 6.5f, X1 - .6f };
        foreach (float x in cols)
        {
            var k = c.K(g);
            k.Push(new Vector3(x, FL, pz0 + .25f), Quaternion.identity);
            k.RoundBox((int)M.Trim, new Vector3(0, .3f, 0), new Vector3(.36f, .6f, .36f), .02f, 1);
            k.Lathe((int)M.Trim, new[] { (.14f, .6f), (.12f, .75f), (.1f, 1.3f), (.13f, 1.5f), (.09f, 2.4f), (.1f, 2.9f), (.15f, 3.0f), (.15f, 3.1f) }, 12, true, false, .5f);
            k.Pop();
            Solid(c, new Vector3(x - .18f, FL, pz0 + .07f), new Vector3(x + .18f, roofY, pz0 + .43f));
            // 柱の上の飾りの腕木
            foreach (int s in new[] { -1, 1 })
                BoxR(c, g, M.Trim, new Vector3(x + s * .35f, roofY - .35f, pz0 + .25f), new Vector3(.6f, .12f, .1f), Quaternion.Euler(0, 0, s * -40f), .02f);
        }
        for (int i = 0; i < cols.Length - 1; i++)
        {
            float a = cols[i] + .2f, b = cols[i + 1] - .2f;
            if (a < 0 && b > 0) continue;
            Box(c, g, M.Trim, new Vector3(a, FL + .9f, pz0 + .18f), new Vector3(b, FL + 1.0f, pz0 + .32f), .02f);
            Box(c, g, M.Trim, new Vector3(a, FL + .08f, pz0 + .2f), new Vector3(b, FL + .16f, pz0 + .3f), .01f);
            for (float x = a + .18f; x < b - .1f; x += .26f)
            {
                if (c.Ruined && c.Chance(.18f)) continue;
                Baluster(c, g, new Vector3(x, FL + .16f, pz0 + .25f), .74f);
            }
            Solid(c, new Vector3(a, FL, pz0 + .15f), new Vector3(b, FL + 1.05f, pz0 + .35f));
        }
        // ポーチの屋根（少し傾ける）と、その下の飾りの帯
        BoxR(c, g, M.Shingle, new Vector3((X0 + 2.8f + X1 - .3f) / 2, roofY + .45f, (pz0 + pz1) / 2 - .2f), new Vector3(X1 - X0 - 2.5f, .18f, pz1 - pz0 + 1.2f), Quaternion.Euler(-14, 0, 0), .03f);
        Box(c, g, M.Trim, new Vector3(X0 + 2.8f, roofY - .1f, pz0 - .05f), new Vector3(X1 - .3f, roofY + .2f, pz0 + .15f), .02f);
        Box(c, g, M.Walnut, new Vector3(X0 + 2.8f, roofY + .2f, pz0), new Vector3(X1 - .3f, roofY + .26f, pz1), 0);
        // ランプ（扉の両脇）
        foreach (int s in new[] { -1, 1 })
        {
            var at = new Vector3(s * 1.9f, FL + 2.5f, Z0 - .25f);
            var k = c.K(g);
            k.Push(at, Quaternion.identity);
            k.RoundBox((int)M.Iron, new Vector3(0, .38f, 0), new Vector3(.3f, .05f, .3f), .01f, 1);
            k.RoundBox((int)M.Iron, new Vector3(0, -.02f, 0), new Vector3(.22f, .05f, .22f), .01f, 1);
            k.Pop();
            Box(c, "Glow windows", M.Candle, at + new Vector3(-.09f, 0, -.09f), at + new Vector3(.09f, .36f, .09f), .01f);
            if (!c.Ruined || s > 0) PointLight(c, "Porch lamp", at + Vector3.up * .2f + Vector3.back * .3f, new Color(1f, .72f, .42f), c.Ruined ? 1.2f : 2.2f, 7f);
        }
        // ゆり椅子（左）
        RockingChair(c, g, new Vector3(-8.2f, FL, Z0 - 1.4f), 160f);
    }

    internal static void RockingChair(Ctx c, string g, Vector3 at, float yaw)
    {
        var k = c.K(g);
        k.Push(at, Quaternion.Euler(0, yaw, 0));
        foreach (int s in new[] { -1, 1 })
        {
            k.RoundBox((int)M.Oak, new Vector3(s * .25f, .05f, 0), new Vector3(.05f, .06f, .9f), .02f, 1, Quaternion.Euler(0, 0, 0));
            k.Cylinder((int)M.Oak, new Vector3(s * .25f, .05f, -.28f), new Vector3(s * .25f, .48f, -.25f), .025f, 8);
            k.Cylinder((int)M.Oak, new Vector3(s * .25f, .05f, .25f), new Vector3(s * .25f, 1.05f, .32f), .025f, 8);
            k.RoundBox((int)M.Oak, new Vector3(s * .25f, .7f, -.02f), new Vector3(.05f, .04f, .55f), .015f, 1);
        }
        k.RoundBox((int)M.Oak, new Vector3(0, .45f, 0), new Vector3(.56f, .05f, .52f), .02f, 1);
        for (int i = 0; i < 5; i++) k.Cylinder((int)M.Oak, new Vector3(-.2f + i * .1f, .48f, .3f), new Vector3(-.2f + i * .1f, 1.0f, .36f), .015f, 6);
        k.RoundBox((int)M.Oak, new Vector3(0, 1.02f, .35f), new Vector3(.56f, .07f, .05f), .02f, 1);
        k.Pop();
    }
}
#endif
