#if UNITY_EDITOR
using UnityEngine;

/// <summary>
/// 館の家具と飾り（部屋ごと）。お宝を置く場所（ItemClusters）は家具を置かずに空けてある。
/// ボロい館（Ruin）は、同じ家具に布をかぶせたり倒したりして、がれき・穴・クモの巣・ごみを足す。
/// </summary>
internal static partial class RoomiesMansionArt
{
    /// <summary>お宝 5 個を置く場所（部屋ごとの真ん中。x と z、3×2 に並べる）。MansionMap の配置（4 Layout Map Prefab）と同じ表。</summary>
    internal static readonly (string room, Vector2 center)[] ItemClusters =
    {
        ("Parlor", new Vector2(-8.5f, -4.6f)),
        ("Dining", new Vector2(8.5f, -4.6f)),
        ("Library", new Vector2(-8.4f, 8.4f)),
        ("Study", new Vector2(8.2f, 8.6f)),
    };

    static readonly Color Warm = new Color(1f, .74f, .45f);

    static void Furnish(Ctx c)
    {
        float dim = c.Ruined ? .55f : 1f;
        // ---------------- 大広間
        string g = "Hall";
        Runner(c, g, new Vector2(0, Z0 + .2f), new Vector2(0, -2.3f), 1.6f);
        Runner(c, g, new Vector2(0, 2.3f), new Vector2(0, 8f), 1.6f);
        Runner(c, g, new Vector2(-4.9f, -6f), new Vector2(-.8f, -6f), 1.2f);
        Runner(c, g, new Vector2(.8f, -6f), new Vector2(4.9f, -6f), 1.2f);
        Rug(c, g, new Vector3(0, FL, 0), new Vector2(4.6f, 4.6f), 0);
        RoundTable(c, g, new Vector3(0, FL, 0), .85f, c.Ruined ? 8 : 0);
        // テーブルの上の金の馬と時計（飾り。お宝ではない）
        GoldHorse(c, g, new Vector3(0, FL + .82f, 0), 30f);
        Chandelier(c, g, new Vector3(0, Eave - .2f, 0), 3.4f, c.Ruined ? 14f : 0f);
        PointLight(c, "Chandelier", new Vector3(0, Eave - 3.3f, 0), Warm, 5.5f * dim, 16f, true);
        // 壁の肖像画と燭台
        Painting(c, g, M.Paint0, new Vector3(-4.88f, F2 + 1.9f, -2.5f), 90f, new Vector2(1.3f, 1.7f), c.Ruined ? -6f : 0);
        Painting(c, g, M.Paint1, new Vector3(-2.2f, F2 + 2.0f, 7.88f), 180f, new Vector2(1.2f, 1.6f), 0);
        Painting(c, g, M.Paint2, new Vector3(1.6f, F2 + 2.0f, 7.88f), 180f, new Vector2(2.0f, 1.4f), c.Ruined ? 4f : 0);
        Painting(c, g, M.Paint3, new Vector3(4.88f, F2 + 2.1f, -4.2f), -90f, new Vector2(2.2f, 1.5f), c.Ruined ? -3f : 0);
        foreach (float z in new[] { -6f, 1.5f })
        {
            Sconce(c, g, new Vector3(-4.9f, FL + 2.4f, z), 90f, !c.Ruined || z > 0);
            if (!c.Ruined || z > 0) PointLight(c, "Hall sconce", new Vector3(-4.5f, FL + 2.5f, z), Warm, 1.4f * dim, 6f);
        }
        // 大広間の両脇のコンソールと胸像
        Console(c, g, new Vector3(-4.55f, FL, 4.2f), 90f);
        Bust(c, g, new Vector3(-4.55f, FL + .86f, 4.2f), 90f);
        Pedestal(c, g, new Vector3(-3.9f, FL, -7.3f));
        Urn(c, g, new Vector3(-3.9f, FL + 1.05f, -7.3f), .3f);
        Pedestal(c, g, new Vector3(1.8f, FL, -7.3f));
        Urn(c, g, new Vector3(1.8f, FL + 1.05f, -7.3f), .26f);
        // ギャラリーの上の飾り（地球儀と長椅子）
        Globe(c, "Gallery", new Vector3(-3.6f, F2, 6.9f));
        Bench(c, "Gallery", new Vector3(-.6f, F2, 7.35f), 180f);

        // ---------------- 応接間（x −12〜−5・z −8〜3）
        g = "Parlor";
        Fireplace(c, g, new Vector3(X0 + .15f, FL, .6f), 90f);
        PointLight(c, "Fireplace", new Vector3(X0 + 1.1f, FL + .6f, .6f), new Color(1f, .5f, .2f), (c.Ruined ? .6f : 2.6f), 7f);
        Rug(c, g, new Vector3(-8.4f, FL, .7f), new Vector2(3.6f, 4.4f), 90f);
        Sofa(c, g, new Vector3(-6.1f, FL, .7f), -90f, 2.3f);
        ArmChair(c, g, new Vector3(-8.6f, FL, 2.3f), 160f);
        ArmChair(c, g, new Vector3(-8.6f, FL, -1.0f), 20f);
        LowTable(c, g, new Vector3(-7.8f, FL, .7f), new Vector2(.7f, 1.3f));
        Teaset(c, g, new Vector3(-7.8f, FL + .46f, .7f));
        FloorLamp(c, g, new Vector3(-5.6f, FL, 2.5f));
        PointLight(c, "Parlor lamp", new Vector3(-5.7f, FL + 1.8f, 2.4f), Warm, 1.6f * dim, 7f);
        Curio(c, g, new Vector3(-11.55f, FL, -6.6f), 90f);
        Painting(c, g, M.Paint3, new Vector3(-5.12f, FL + 2.2f, -1.2f), -90f, new Vector2(1.5f, 1.05f), 0);
        PointLight(c, "Parlor fill", new Vector3(-8.5f, F2 - .9f, -4.6f), Warm, 1.2f * dim, 8f);

        // ---------------- 書斎（本の部屋。x −12〜−5・z 3〜14）
        g = "Library";
        for (int i = 0; i < 4; i++) Bookcase(c, g, new Vector3(X0 + .45f, FL, 4.3f + i * 2.25f), 90f, 2.1f, 3.2f);
        for (int i = 0; i < 2; i++) Bookcase(c, g, new Vector3(-10.4f + i * 2.25f, FL, Z1 - .45f), 180f, 2.1f, 3.2f);
        ArmChair(c, g, new Vector3(-6.2f, FL, 12.6f), 225f);
        FloorLamp(c, g, new Vector3(-5.6f, FL, 13.4f));
        Rug(c, g, new Vector3(-8.4f, FL, 8.4f), new Vector2(3.4f, 4.4f), 0);
        PointLight(c, "Library lamp", new Vector3(-8.4f, F2 - .9f, 8.4f), Warm, 1.5f * dim, 8f);
        Ladder(c, g, new Vector3(X0 + .95f, FL, 9.5f));

        // ---------------- 食堂（x 5〜12・z −8〜3）
        g = "Dining";
        Rug(c, g, new Vector3(8.8f, FL, .5f), new Vector2(5.2f, 2.9f), 0);
        DiningTable(c, g, new Vector3(8.8f, FL, .5f), 3.6f, 1.15f);
        for (int i = 0; i < 3; i++)
            foreach (int s in new[] { -1, 1 })
            {
                var p = new Vector3(7.6f + i * 1.2f, FL, .5f + s * .95f);
                if (c.Ruined && i == 1 && s > 0) { DiningChair(c, g, p + new Vector3(.2f, .25f, .6f), 0, 80f); continue; }   // 倒れた椅子
                DiningChair(c, g, p, s > 0 ? 180f : 0f, 0);
            }
        Candelabra(c, g, new Vector3(8.8f, FL + .79f, .5f));
        PointLight(c, "Dining candles", new Vector3(8.8f, FL + 1.6f, .5f), Warm, 2.0f * dim, 7.5f);
        Sideboard(c, g, new Vector3(X1 - .5f, FL, -1.2f), -90f);
        Urn(c, g, new Vector3(X1 - .5f, FL + 1.0f, -2.0f), .24f);
        Urn(c, g, new Vector3(X1 - .5f, FL + 1.0f, -.4f), .2f);
        Painting(c, g, M.Paint2, new Vector3(X1 - .17f, FL + 2.6f, -1.2f), -90f, new Vector2(1.6f, 1.1f), 0);
        PointLight(c, "Dining fill", new Vector3(8.5f, F2 - .9f, -4.6f), Warm, 1.2f * dim, 8f);

        // ---------------- 書き物部屋（x 5〜12・z 3〜14）
        g = "Study";
        Desk(c, g, new Vector3(10.6f, FL, 12.2f), 180f);
        DiningChair(c, g, new Vector3(10.6f, FL, 11.4f), 0f, 0);
        DeskLamp(c, g, new Vector3(11.3f, FL + .8f, 12.5f));
        PointLight(c, "Study lamp", new Vector3(11.2f, FL + 1.3f, 12.2f), Warm, 1.4f * dim, 6f);
        Bookcase(c, g, new Vector3(X1 - .45f, FL, 5.6f), -90f, 2.1f, 3.2f);
        Globe(c, g, new Vector3(6.2f, FL, 12.9f));
        Painting(c, g, M.Paint3, new Vector3(5.12f, FL + 2.1f, 6.5f), 90f, new Vector2(1.6f, 1.1f), c.Ruined ? 8f : 0);
        Rug(c, g, new Vector3(8.2f, FL, 8.6f), new Vector2(3.6f, 3.0f), 90f);
        PointLight(c, "Study fill", new Vector3(8.2f, F2 - .9f, 8.6f), Warm, 1.1f * dim, 8f);

        // ---------------- 奥の廊下（x −5〜5・z 8〜14）
        g = "Back hall";
        Runner(c, g, new Vector2(-4.9f, 11f), new Vector2(4.9f, 11f), 1.3f);
        GrandfatherClock(c, g, new Vector3(0, FL, Z1 - .4f), 180f);
        Console(c, g, new Vector3(-2.6f, FL, Z1 - .45f), 180f);
        Urn(c, g, new Vector3(-2.6f, FL + .86f, Z1 - .45f), .22f);
        Console(c, g, new Vector3(2.6f, FL, Z1 - .45f), 180f);
        Urn(c, g, new Vector3(2.6f, FL + .86f, Z1 - .45f), .2f);
        Bench(c, g, new Vector3(-3.2f, FL, 8.55f), 0f);
        Sconce(c, g, new Vector3(-1.3f, FL + 2.3f, Z1 - .17f), 180f, true);
        Sconce(c, g, new Vector3(1.3f, FL + 2.3f, Z1 - .17f), 180f, !c.Ruined);
        PointLight(c, "Back hall", new Vector3(0, FL + 2.6f, 12.6f), Warm, 1.5f * dim, 7f);

        // 綺麗な館にも「片付けの仕事」らしい箱は少し（ごみはお宝の ゴミ が別に置かれる）
        if (!c.Ruined)
        {
            Crate(c, "Hall", new Vector3(-3.6f, FL, -4.2f), 12f, .55f);
            Crate(c, "Hall", new Vector3(-3.4f, FL + .55f, -4.25f), -8f, .42f);
            Crate(c, "Dining", new Vector3(5.8f, FL, -7.3f), 4f, .6f);
        }
    }

    // ---------------- 家具の部品
    static void Runner(Ctx c, string g, Vector2 a, Vector2 b, float width)
    {
        Vector2 d = b - a; float len = d.magnitude; if (len < .05f) return;
        float yaw = Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg;
        var center = new Vector3((a.x + b.x) / 2, FL + .008f, (a.y + b.y) / 2);
        BoxR(c, g, M.Carpet, center, new Vector3(len, .016f, width), Quaternion.Euler(0, yaw, 0), .004f, width);
    }

    static void Rug(Ctx c, string g, Vector3 at, Vector2 size, float yaw)
        => BoxR(c, g, M.Carpet, at + Vector3.up * .006f, new Vector3(size.x, .012f, size.y), Quaternion.Euler(0, yaw, 0), .003f, size.y);

    static MeshKit At(Ctx c, string g, Vector3 at, float yaw, float tilt = 0)
    {
        var k = c.K(g); k.Push(at, Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(0, 0, tilt)); return k;
    }

    static void TurnedLeg(MeshKit k, M mat, Vector3 at, float h, float r = .035f)
    {
        k.Push(at, Quaternion.identity);
        k.Lathe((int)mat, new[] { (r * .7f, 0f), (r, h * .08f), (r * .75f, h * .3f), (r * 1.25f, h * .55f), (r * .8f, h * .75f), (r, h * .92f), (r * 1.1f, h) }, 10, true, false, .5f);
        k.Pop();
    }

    static void RoundTable(Ctx c, string g, Vector3 at, float r, float tilt)
    {
        var k = At(c, g, at, 0, tilt);
        k.Lathe((int)M.Walnut, new[] { (r * .5f, 0f), (r * .5f, .05f), (.1f, .14f), (.07f, .4f), (.11f, .55f), (.08f, .7f), (.14f, .74f) }, 16, true, false, .6f);
        k.Lathe((int)M.Walnut, new[] { (r, .74f), (r + .02f, .77f), (r, .8f) }, 32, true, true, 1f);
        if (!c.Ruined) k.Lathe((int)M.Cloth, new[] { (r + .08f, .5f), (r + .1f, .6f), (r + .04f, .8f), (.2f, .815f) }, 32, true, false, 1f);   // レースの布
        k.Pop();
    }

    static void GoldHorse(Ctx c, string g, Vector3 at, float yaw)
    {
        var k = At(c, g, at, yaw);
        k.RoundBox((int)M.Walnut, new Vector3(0, .05f, 0), new Vector3(.5f, .1f, .24f), .02f, 1);
        // 胴・首・頭・脚（前足を上げた形）
        k.Sphere((int)M.Gilt, new Vector3(0, .38f, 0), .16f, 8, 12, new Vector3(1.4f, .8f, .7f));
        k.Cylinder((int)M.Gilt, new Vector3(.16f, .42f, 0), new Vector3(.24f, .62f, 0), .06f, 8);
        k.Sphere((int)M.Gilt, new Vector3(.3f, .64f, 0), .07f, 6, 10, new Vector3(1.5f, .8f, .8f));
        foreach (int s in new[] { -1, 1 })
        {
            k.Cylinder((int)M.Gilt, new Vector3(-.13f, .32f, s * .05f), new Vector3(-.17f, .1f, s * .05f), .025f, 6);
            k.Cylinder((int)M.Gilt, new Vector3(.15f, .36f, s * .05f), new Vector3(.27f, .42f + s * .06f, s * .05f), .022f, 6);
        }
        k.Cylinder((int)M.Gilt, new Vector3(-.22f, .4f, 0), new Vector3(-.32f, .22f, 0), .03f, 6);   // 尾
        k.Pop();
    }

    static void Chandelier(Ctx c, string g, Vector3 top, float drop, float tilt)
    {
        var k = c.K(g);
        k.Cylinder((int)M.Gilt, top, top + Vector3.down * (drop - 1.1f), .025f, 6);
        k.Push(top + Vector3.down * drop, Quaternion.Euler(tilt, 0, tilt * .4f));
        k.Lathe((int)M.Gilt, new[] { (0f, -.25f), (.12f, -.18f), (.08f, 0f), (.22f, .25f), (.1f, .5f), (.06f, .9f), (.1f, 1.05f) }, 14, true, false, .4f);
        for (int ring = 0; ring < 2; ring++)
        {
            float R = ring == 0 ? .95f : .55f, y = ring == 0 ? .2f : .6f;
            int arms = ring == 0 ? 8 : 5;
            k.Torus((int)M.Gilt, new Vector3(0, y, 0), Quaternion.identity, R * .55f, .018f, 24, 6);
            for (int i = 0; i < arms; i++)
            {
                float a = (i + ring * .5f) * Mathf.PI * 2 / arms;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Vector3 tip = dir * R + Vector3.up * (y + .05f);
                k.Cylinder((int)M.Gilt, Vector3.up * (y - .02f), dir * R * .5f + Vector3.up * (y - .1f), .016f, 6);
                k.Cylinder((int)M.Gilt, dir * R * .5f + Vector3.up * (y - .1f), tip, .016f, 6);
                k.Push(tip, Quaternion.identity);
                k.Lathe((int)M.Gilt, new[] { (0f, -.02f), (.07f, 0f), (.07f, .02f), (.03f, .04f) }, 10, true, false, .3f);
                k.Pop();
                bool lit = !c.Ruined || i % 3 != 0;
                k.Cylinder((int)M.Trim, tip + Vector3.up * .04f, tip + Vector3.up * (lit ? .18f : .1f), .022f, 8);
                if (lit) k.Sphere((int)M.Candle, tip + Vector3.up * .22f, .028f, 5, 8, new Vector3(.8f, 1.5f, .8f));
                // 水晶のしずく
                if (!c.Ruined || i % 2 == 0) k.Sphere((int)M.Glass, dir * R * .75f + Vector3.up * (y - .22f), .025f, 4, 6, new Vector3(1, 1.6f, 1));
            }
        }
        k.Pop();
    }

    static void Painting(Ctx c, string g, M canvas, Vector3 center, float yaw, Vector2 size, float tilt)
    {
        var k = c.K(g);
        // yaw：絵の正面が向く方位（0 = −Z を向く…Panel の正面は −Z）
        k.Push(center, Quaternion.Euler(0, yaw + 180f, 0) * Quaternion.Euler(0, 0, tilt));
        float fw = .12f;
        k.Panel((int)canvas, new Vector3(0, 0, -.02f), size, Quaternion.identity, new Rect(0, 0, 1, 1));
        k.RoundBox((int)M.Walnut, new Vector3(0, 0, .02f), new Vector3(size.x, size.y, .04f), 0, 1);
        k.RoundBox((int)M.Gilt, new Vector3(0, size.y / 2 + fw / 2, -.03f), new Vector3(size.x + fw * 2, fw, .07f), .02f, 1);
        k.RoundBox((int)M.Gilt, new Vector3(0, -size.y / 2 - fw / 2, -.03f), new Vector3(size.x + fw * 2, fw, .07f), .02f, 1);
        k.RoundBox((int)M.Gilt, new Vector3(-size.x / 2 - fw / 2, 0, -.03f), new Vector3(fw, size.y, .07f), .02f, 1);
        k.RoundBox((int)M.Gilt, new Vector3(size.x / 2 + fw / 2, 0, -.03f), new Vector3(fw, size.y, .07f), .02f, 1);
        // 四隅の飾り
        foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 })
                k.Sphere((int)M.Gilt, new Vector3(sx * (size.x / 2 + fw / 2), sy * (size.y / 2 + fw / 2), -.07f), .06f, 5, 8);
        k.Pop();
    }

    static void Sconce(Ctx c, string g, Vector3 at, float yaw, bool lit)
    {
        var k = At(c, g, at, yaw);
        // 壁から +Z（向き）へ出る
        k.RoundBox((int)M.Gilt, new Vector3(0, 0, .02f), new Vector3(.18f, .3f, .04f), .02f, 1);
        foreach (int s in new[] { -1, 1 })
        {
            k.Cylinder((int)M.Gilt, new Vector3(0, -.05f, .04f), new Vector3(s * .16f, .05f, .2f), .014f, 6);
            k.Cylinder((int)M.Trim, new Vector3(s * .16f, .06f, .2f), new Vector3(s * .16f, .2f, .2f), .02f, 8);
            if (lit) k.Sphere((int)M.Candle, new Vector3(s * .16f, .24f, .2f), .024f, 5, 8, new Vector3(.8f, 1.5f, .8f));
        }
        k.Pop();
    }

    static void Console(Ctx c, string g, Vector3 at, float yaw)
    {
        var k = At(c, g, at, yaw);
        k.RoundBox((int)M.Walnut, new Vector3(0, .82f, 0), new Vector3(1.3f, .05f, .5f), .02f, 2);
        k.RoundBox((int)M.Walnut, new Vector3(0, .72f, 0), new Vector3(1.2f, .14f, .44f), .01f, 1);
        foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) TurnedLeg(k, M.Walnut, new Vector3(sx * .55f, 0, sz * .18f), .65f, .03f);
        k.Pop();
        Solid(c, at + new Vector3(-.6f, 0, -.6f), at + new Vector3(.6f, .85f, .6f));
    }

    static void Bust(Ctx c, string g, Vector3 at, float yaw)
    {
        var k = At(c, g, at, yaw);
        k.Lathe((int)M.Marble, new[] { (.12f, 0f), (.12f, .05f), (.06f, .1f), (.08f, .14f) }, 12, true, false);
        k.Sphere((int)M.Marble, new Vector3(0, .26f, 0), .16f, 8, 12, new Vector3(1.4f, .8f, .8f));
        k.Cylinder((int)M.Marble, new Vector3(0, .3f, 0), new Vector3(0, .42f, 0), .05f, 8);
        k.Sphere((int)M.Marble, new Vector3(0, .52f, .01f), .1f, 8, 12, new Vector3(.85f, 1.1f, .95f));
        k.Pop();
    }

    static void Pedestal(Ctx c, string g, Vector3 at)
    {
        var k = c.K(g);
        k.Push(at, Quaternion.identity);
        k.RoundBox((int)M.Marble, new Vector3(0, .05f, 0), new Vector3(.5f, .1f, .5f), .02f, 1);
        k.Lathe((int)M.Marble, new[] { (.17f, .1f), (.14f, .2f), (.12f, .85f), (.16f, .95f) }, 16, false, false, .5f);
        k.RoundBox((int)M.Marble, new Vector3(0, 1.0f, 0), new Vector3(.44f, .1f, .44f), .02f, 1);
        k.Pop();
        Solid(c, at + new Vector3(-.25f, 0, -.25f), at + new Vector3(.25f, 1.05f, .25f));
    }

    internal static void Urn(Ctx c, string g, Vector3 at, float r)
    {
        var k = c.K(g);
        k.Push(at, Quaternion.identity, Vector3.one * (r / .3f));
        k.Lathe((int)M.Porcelain, new[] { (.12f, 0f), (.14f, .03f), (.2f, .15f), (.3f, .32f), (.28f, .48f), (.14f, .62f), (.11f, .7f), (.15f, .76f) }, 20, false, true, 1.5f);
        k.Lathe((int)M.Gilt, new[] { (.15f, .76f), (.16f, .78f), (.11f, .79f) }, 20, true, false);
        k.Pop();
    }

    static void Globe(Ctx c, string g, Vector3 at)
    {
        var k = c.K(g);
        k.Push(at, Quaternion.identity);
        foreach (int i in new[] { 0, 1, 2 })
        {
            float a = i * 120f * Mathf.Deg2Rad;
            k.Cylinder((int)M.Walnut, new Vector3(Mathf.Cos(a) * .25f, 0, Mathf.Sin(a) * .25f), new Vector3(0, .45f, 0), .025f, 6);
        }
        k.Sphere((int)M.Paint2, new Vector3(0, .82f, 0), .3f, 12, 18);
        k.Torus((int)M.Gilt, new Vector3(0, .82f, 0), Quaternion.Euler(90, 0, 23), .33f, .014f, 28, 6);
        k.Cylinder((int)M.Walnut, new Vector3(0, .45f, 0), new Vector3(0, .5f, 0), .06f, 10);
        k.Pop();
        Solid(c, at + new Vector3(-.3f, 0, -.3f), at + new Vector3(.3f, 1.1f, .3f));
    }

    static void Bench(Ctx c, string g, Vector3 at, float yaw)
    {
        var k = At(c, g, at, yaw);
        k.RoundBox((int)M.Velvet, new Vector3(0, .48f, 0), new Vector3(1.6f, .14f, .5f), .06f, 3);
        k.RoundBox((int)M.Walnut, new Vector3(0, .38f, 0), new Vector3(1.6f, .08f, .5f), .015f, 1);
        foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) TurnedLeg(k, M.Walnut, new Vector3(sx * .7f, 0, sz * .19f), .34f, .03f);
        k.Pop();
    }

    static void Fireplace(Ctx c, string g, Vector3 at, float yaw)
    {
        var k = At(c, g, at, yaw);   // 正面は +Z（部屋の内側）
        k.RoundBox((int)M.Marble, new Vector3(0, .65f, .2f), new Vector3(2.3f, 1.3f, .4f), .02f, 1);
        k.RoundBox((int)M.Dark, new Vector3(0, .5f, .38f), new Vector3(1.1f, .85f, .06f), 0, 1);
        k.RoundBox((int)M.Walnut, new Vector3(0, 1.36f, .25f), new Vector3(2.6f, .12f, .55f), .02f, 2);   // マントル
        k.RoundBox((int)M.Marble, new Vector3(0, .04f, .55f), new Vector3(2.4f, .08f, .5f), .01f, 1);    // 炉床
        k.RoundBox((int)M.Wall, new Vector3(0, 2.6f, .12f), new Vector3(1.9f, 2.4f, .24f), .01f, 1);      // 煙突の胸
        foreach (int s in new[] { -1, 1 }) k.RoundBox((int)M.Marble, new Vector3(s * .95f, .65f, .42f), new Vector3(.22f, 1.3f, .1f), .02f, 1);
        // 薪と火
        if (!c.Ruined)
        {
            for (int i = 0; i < 3; i++) k.Cylinder((int)M.Oak, new Vector3(-.35f, .18f + i * .05f, .3f + i * .03f), new Vector3(.35f, .2f + i * .04f, .34f - i * .02f), .06f, 8);
            k.Sphere((int)M.Fire, new Vector3(0, .35f, .35f), .22f, 6, 10, new Vector3(1.6f, 1.1f, .6f));
        }
        else k.RoundBox((int)M.Iron, new Vector3(0, .12f, .32f), new Vector3(.7f, .06f, .3f), .01f, 1);   // 冷えた灰
        // マントルの上の時計と燭台
        k.RoundBox((int)M.Walnut, new Vector3(0, 1.62f, .25f), new Vector3(.36f, .42f, .16f), .03f, 2);
        k.Push(new Vector3(0, 1.66f, .34f), Quaternion.Euler(90, 0, 0));
        k.Lathe((int)M.Trim, new[] { (.11f, 0f), (.11f, .01f) }, 18, true, false);
        k.Pop();
        k.Pop();
        SolidR(c, at + Quaternion.Euler(0, yaw, 0) * new Vector3(0, .72f, .4f), new Vector3(2.6f, 1.45f, .8f), Quaternion.Euler(0, yaw, 0));
    }

    static void Sofa(Ctx c, string g, Vector3 at, float yaw, float len)
    {
        if (c.Ruined) { SheetLump(c, g, at, yaw, new Vector3(len + .2f, .95f, 1.0f)); return; }
        var k = At(c, g, at, yaw);   // 正面（座る向き）は +Z
        k.RoundBox((int)M.Walnut, new Vector3(0, .22f, 0), new Vector3(len, .2f, .9f), .03f, 1);
        int seats = 3;
        for (int i = 0; i < seats; i++)
            k.RoundBox((int)M.Velvet, new Vector3(-len / 2 + .2f + (len - .4f) * (i + .5f) / seats, .42f, .06f), new Vector3((len - .4f) / seats - .02f, .18f, .72f), .07f, 3);
        k.RoundBox((int)M.Velvet, new Vector3(0, .72f, -.36f), new Vector3(len - .2f, .6f, .2f), .09f, 3);
        foreach (int s in new[] { -1, 1 })
        {
            k.RoundBox((int)M.Velvet, new Vector3(s * (len / 2 - .1f), .45f, 0), new Vector3(.2f, .5f, .9f), .06f, 2);
            k.Cylinder((int)M.Velvet, new Vector3(s * (len / 2 - .1f), .7f, -.45f), new Vector3(s * (len / 2 - .1f), .7f, .45f), .13f, 12);
            foreach (int z in new[] { -1, 1 }) TurnedLeg(k, M.Walnut, new Vector3(s * (len / 2 - .12f), 0, z * .36f), .12f, .03f);
        }
        k.Pop();
        SolidR(c, at + Vector3.up * .45f, new Vector3(len, .9f, .9f), Quaternion.Euler(0, yaw, 0));
    }

    static void SheetLump(Ctx c, string g, Vector3 at, float yaw, Vector3 size)
    {
        var k = At(c, g, at, yaw);
        k.RoundBox((int)M.Cloth, new Vector3(0, size.y * .5f, 0), size, .2f, 3);
        k.RoundBox((int)M.Cloth, new Vector3(0, .05f, 0), new Vector3(size.x + .15f, .1f, size.z + .15f), .05f, 2);
        k.Pop();
        SolidR(c, at + Vector3.up * size.y * .5f, size, Quaternion.Euler(0, yaw, 0));
    }

    static void ArmChair(Ctx c, string g, Vector3 at, float yaw)
    {
        if (c.Ruined && c.Chance(.5f)) { SheetLump(c, g, at, yaw, new Vector3(1.0f, 1.15f, .95f)); return; }
        var k = At(c, g, at, yaw);
        k.RoundBox((int)M.Walnut, new Vector3(0, .22f, 0), new Vector3(.9f, .18f, .85f), .03f, 1);
        k.RoundBox((int)M.Velvet, new Vector3(0, .4f, .06f), new Vector3(.62f, .17f, .7f), .07f, 3);
        k.RoundBox((int)M.Velvet, new Vector3(0, .82f, -.34f), new Vector3(.8f, .95f, .18f), .09f, 3);
        foreach (int s in new[] { -1, 1 })
        {
            k.RoundBox((int)M.Velvet, new Vector3(s * .38f, .5f, 0), new Vector3(.16f, .36f, .8f), .06f, 2);
            k.RoundBox((int)M.Velvet, new Vector3(s * .38f, .95f, -.26f), new Vector3(.12f, .6f, .3f), .05f, 2);   // 袖
            foreach (int z in new[] { -1, 1 }) TurnedLeg(k, M.Walnut, new Vector3(s * .36f, 0, z * .34f), .13f, .028f);
        }
        k.Pop();
        SolidR(c, at + Vector3.up * .5f, new Vector3(.9f, 1f, .85f), Quaternion.Euler(0, yaw, 0));
    }

    static void LowTable(Ctx c, string g, Vector3 at, Vector2 size)
    {
        var k = At(c, g, at, 0);
        k.RoundBox((int)M.Walnut, new Vector3(0, .42f, 0), new Vector3(size.x, .05f, size.y), .02f, 2);
        foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) TurnedLeg(k, M.Walnut, new Vector3(sx * (size.x / 2 - .07f), 0, sz * (size.y / 2 - .07f)), .4f, .025f);
        k.Pop();
        Solid(c, at + new Vector3(-size.x / 2, 0, -size.y / 2), at + new Vector3(size.x / 2, .45f, size.y / 2));
    }

    static void Teaset(Ctx c, string g, Vector3 at)
    {
        var k = c.K(g);
        k.Push(at, Quaternion.identity);
        k.Lathe((int)M.Porcelain, new[] { (.05f, 0f), (.08f, .04f), (.08f, .1f), (.04f, .14f), (.05f, .16f) }, 14, true, true, .6f);
        foreach (var p in new[] { new Vector3(.17f, 0, .12f), new Vector3(-.15f, 0, -.16f) })
        {
            k.Push(p, Quaternion.identity);
            k.Lathe((int)M.Porcelain, new[] { (.07f, 0f), (.075f, .01f) }, 14, true, true, .6f);
            k.Lathe((int)M.Porcelain, new[] { (.025f, .01f), (.04f, .06f) }, 12, false, true, .6f);
            k.Pop();
        }
        k.Pop();
    }

    static void FloorLamp(Ctx c, string g, Vector3 at)
    {
        var k = c.K(g);
        k.Push(at, Quaternion.identity);
        k.Lathe((int)M.Gilt, new[] { (.18f, 0f), (.17f, .03f), (.04f, .08f), (.02f, .2f), (.02f, 1.45f), (.04f, 1.5f) }, 14, true, false, .5f);
        k.Lathe((int)M.Velvet, new[] { (.3f, 1.42f), (.16f, 1.78f) }, 16, false, false, .5f);
        k.Sphere((int)M.Candle, new Vector3(0, 1.55f, 0), .07f, 6, 10);
        k.Pop();
    }

    static void Curio(Ctx c, string g, Vector3 at, float yaw)
    {
        var k = At(c, g, at, yaw);
        k.RoundBox((int)M.Walnut, new Vector3(0, 1.0f, 0), new Vector3(1.1f, 2.0f, .45f), .02f, 1);
        k.RoundBox((int)M.Dark, new Vector3(0, 1.05f, .2f), new Vector3(.95f, 1.6f, .06f), 0, 1);
        for (int i = 0; i < 3; i++)
        {
            float y = .45f + i * .52f;
            k.RoundBox((int)M.Walnut, new Vector3(0, y, .1f), new Vector3(.95f, .03f, .3f), .005f, 1);
            k.Pop(); Urn(c, g, at + Quaternion.Euler(0, yaw, 0) * new Vector3(-.25f, y + .02f, .12f), .09f); Urn(c, g, at + Quaternion.Euler(0, yaw, 0) * new Vector3(.25f, y + .02f, .12f), .07f); k = At(c, g, at, yaw);
        }
        k.RoundBox((int)M.Walnut, new Vector3(0, 2.06f, .02f), new Vector3(1.2f, .12f, .5f), .02f, 1);
        k.Pop();
        SolidR(c, at + Vector3.up, new Vector3(1.1f, 2f, .45f), Quaternion.Euler(0, yaw, 0));
    }

    static readonly M[] BookMats = { M.BookRed, M.BookGreen, M.BookBlue, M.BookBrown };
    static void Bookcase(Ctx c, string g, Vector3 at, float yaw, float w, float h)
    {
        var k = At(c, g, at, yaw);   // 正面は +Z
        float d = .42f;
        k.RoundBox((int)M.Walnut, new Vector3(0, h / 2, -d / 2 + .02f), new Vector3(w, h, .04f), 0, 1);
        foreach (int s in new[] { -1, 1 }) k.RoundBox((int)M.Walnut, new Vector3(s * (w / 2 - .03f), h / 2, 0), new Vector3(.06f, h, d), .01f, 1);
        k.RoundBox((int)M.Walnut, new Vector3(0, h + .06f, .02f), new Vector3(w + .14f, .12f, d + .06f), .02f, 1);
        k.RoundBox((int)M.Walnut, new Vector3(0, .06f, .01f), new Vector3(w, .12f, d), .01f, 1);
        int shelves = 5;
        bool toppled = c.Ruined && c.Chance(.35f);
        for (int i = 0; i < shelves; i++)
        {
            float y = .12f + i * (h - .2f) / shelves;
            k.RoundBox((int)M.Walnut, new Vector3(0, y, 0), new Vector3(w - .1f, .035f, d - .04f), .005f, 1);
            float x = -w / 2 + .1f;
            while (x < w / 2 - .14f)
            {
                float bw = c.R(.035f, .075f), bh = c.R(.22f, .36f), bd = c.R(.2f, .28f);
                if (c.Ruined && c.Chance(.3f)) { x += bw; continue; }   // 抜けた本
                float lean = (c.Ruined || c.Chance(.06f)) && c.Chance(.25f) ? c.R(-18f, 18f) : 0f;
                var mat = BookMats[c.Rng.Next(BookMats.Length)];
                k.RoundBox((int)mat, new Vector3(x + bw / 2, y + .02f + bh / 2, .02f), new Vector3(bw - .004f, bh, bd), 0f, 1, Quaternion.Euler(0, 0, lean));
                x += bw;
                if (c.Chance(.04f)) x += c.R(.08f, .2f);   // すき間
            }
        }
        k.Pop();
        SolidR(c, at + Vector3.up * h / 2, new Vector3(w, h, d), Quaternion.Euler(0, yaw, 0));
        // ボロい館：床に散らばった本
        if (toppled)
            for (int i = 0; i < 9; i++)
            {
                var p = at + Quaternion.Euler(0, yaw, 0) * new Vector3(c.R(-w / 2, w / 2), .02f, c.R(.4f, 1.1f));
                BoxR(c, g, BookMats[c.Rng.Next(BookMats.Length)], p, new Vector3(.25f, .04f, .18f), Quaternion.Euler(0, c.R(0, 360), 0), .006f);
            }
    }

    static void Ladder(Ctx c, string g, Vector3 at)
    {
        var k = c.K(g);
        k.Push(at, Quaternion.Euler(-14, 90, 0));
        foreach (int s in new[] { -1, 1 }) k.RoundBox((int)M.Oak, new Vector3(s * .22f, 1.4f, 0), new Vector3(.05f, 2.8f, .06f), .01f, 1);
        for (int i = 0; i < 8; i++) k.Cylinder((int)M.Oak, new Vector3(-.22f, .3f + i * .33f, 0), new Vector3(.22f, .3f + i * .33f, 0), .018f, 6);
        k.Pop();
    }

    static void DiningTable(Ctx c, string g, Vector3 at, float len, float w)
    {
        var k = At(c, g, at, 0);
        k.RoundBox((int)M.Walnut, new Vector3(0, .76f, 0), new Vector3(len, .06f, w), .025f, 2);
        k.RoundBox((int)M.Walnut, new Vector3(0, .67f, 0), new Vector3(len - .2f, .12f, w - .2f), .01f, 1);
        foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) TurnedLeg(k, M.Walnut, new Vector3(sx * (len / 2 - .15f), 0, sz * (w / 2 - .12f)), .7f, .045f);
        if (!c.Ruined) k.RoundBox((int)M.Cloth, new Vector3(0, .795f, 0), new Vector3(len * .55f, .01f, w + .12f), .005f, 1);   // テーブルランナー
        // 皿の並び
        for (int i = 0; i < 3; i++) foreach (int s in new[] { -1, 1 })
            {
                if (c.Ruined && c.Chance(.5f)) continue;
                k.Push(new Vector3(-1.2f + i * 1.2f, .79f, s * .38f), Quaternion.identity);
                k.Lathe((int)M.Porcelain, new[] { (.05f, 0f), (.12f, .008f), (.14f, .02f) }, 18, true, true, .6f);
                k.Pop();
            }
        k.Pop();
        Solid(c, at + new Vector3(-len / 2, 0, -w / 2), at + new Vector3(len / 2, .8f, w / 2));
    }

    static void DiningChair(Ctx c, string g, Vector3 at, float yaw, float fall)
    {
        var k = c.K(g);
        k.Push(at, Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(fall, 0, 0));   // 正面（座る人の向き）は +Z、背もたれは −Z
        k.RoundBox((int)M.Velvet, new Vector3(0, .48f, 0), new Vector3(.46f, .08f, .44f), .03f, 2);
        k.RoundBox((int)M.Walnut, new Vector3(0, .43f, 0), new Vector3(.46f, .05f, .44f), .01f, 1);
        foreach (int s in new[] { -1, 1 })
        {
            TurnedLeg(k, M.Walnut, new Vector3(s * .19f, 0, .18f), .42f, .022f);
            k.RoundBox((int)M.Walnut, new Vector3(s * .19f, .5f, -.2f), new Vector3(.05f, 1.0f, .05f), .01f, 1);
        }
        k.RoundBox((int)M.Walnut, new Vector3(0, .97f, -.2f), new Vector3(.48f, .08f, .05f), .02f, 1);
        k.RoundBox((int)M.Walnut, new Vector3(0, .72f, -.2f), new Vector3(.14f, .45f, .03f), .01f, 1);
        k.Pop();
    }

    static void Candelabra(Ctx c, string g, Vector3 at)
    {
        var k = c.K(g);
        k.Push(at, Quaternion.identity);
        k.Lathe((int)M.Gilt, new[] { (.1f, 0f), (.09f, .02f), (.03f, .06f), (.02f, .3f), (.04f, .33f) }, 12, true, false, .4f);
        foreach (int s in new[] { -1, 0, 1 })
        {
            Vector3 tip = new Vector3(s * .18f, s == 0 ? .42f : .36f, 0);
            if (s != 0) k.Cylinder((int)M.Gilt, new Vector3(0, .26f, 0), tip - Vector3.up * .02f, .012f, 6);
            k.Cylinder((int)M.Trim, tip, tip + Vector3.up * (c.Ruined ? .06f : .14f), .016f, 8);
            if (!c.Ruined || s == 0) k.Sphere((int)M.Candle, tip + Vector3.up * (c.Ruined ? .09f : .17f), .02f, 5, 8, new Vector3(.8f, 1.6f, .8f));
        }
        k.Pop();
    }

    static void Sideboard(Ctx c, string g, Vector3 at, float yaw)
    {
        var k = At(c, g, at, yaw);
        k.RoundBox((int)M.Walnut, new Vector3(0, .5f, 0), new Vector3(2.2f, .8f, .55f), .02f, 1);
        k.RoundBox((int)M.Walnut, new Vector3(0, .93f, .01f), new Vector3(2.3f, .06f, .6f), .02f, 2);
        for (int i = 0; i < 3; i++) k.RoundBox((int)M.Walnut, new Vector3(-.72f + i * .72f, .5f, .28f), new Vector3(.64f, .66f, .03f), .02f, 1);
        for (int i = 0; i < 3; i++) k.Sphere((int)M.Gilt, new Vector3(-.72f + i * .72f, .6f, .31f), .025f, 5, 8);
        foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) TurnedLeg(k, M.Walnut, new Vector3(sx * 1.0f, 0, sz * .22f), .12f, .03f);
        k.Pop();
        SolidR(c, at + Vector3.up * .48f, new Vector3(2.3f, .96f, .6f), Quaternion.Euler(0, yaw, 0));
    }

    static void Desk(Ctx c, string g, Vector3 at, float yaw)
    {
        var k = At(c, g, at, yaw);
        k.RoundBox((int)M.Walnut, new Vector3(0, .76f, 0), new Vector3(1.6f, .05f, .8f), .02f, 2);
        k.RoundBox((int)M.Velvet, new Vector3(0, .787f, 0), new Vector3(1.1f, .006f, .5f), .002f, 1);
        foreach (int s in new[] { -1, 1 })
        {
            k.RoundBox((int)M.Walnut, new Vector3(s * .55f, .37f, 0), new Vector3(.44f, .74f, .74f), .015f, 1);
            for (int i = 0; i < 3; i++)
            {
                k.RoundBox((int)M.Walnut, new Vector3(s * .55f, .15f + i * .22f, -.375f), new Vector3(.38f, .18f, .02f), .01f, 1);
                k.Sphere((int)M.Gilt, new Vector3(s * .55f, .15f + i * .22f, -.39f), .02f, 4, 6);
            }
        }
        // 机の上（インク壺・本・紙）
        k.RoundBox((int)M.BookRed, new Vector3(-.45f, .82f, .1f), new Vector3(.24f, .05f, .32f), .006f, 1);
        k.RoundBox((int)M.Plaster, new Vector3(.05f, .795f, -.05f), new Vector3(.3f, .004f, .22f), 0, 1, Quaternion.Euler(0, 12, 0));
        k.Lathe((int)M.Dark, new[] { (.04f, .79f), (.04f, .84f), (.015f, .86f) }, 10, true, false);
        k.Pop();
        SolidR(c, at + Vector3.up * .4f, new Vector3(1.6f, .8f, .8f), Quaternion.Euler(0, yaw, 0));
    }

    static void DeskLamp(Ctx c, string g, Vector3 at)
    {
        var k = c.K(g);
        k.Push(at, Quaternion.identity);
        k.Lathe((int)M.Gilt, new[] { (.09f, 0f), (.08f, .02f), (.015f, .05f), (.015f, .38f) }, 12, true, false, .4f);
        k.Lathe((int)M.BookGreen, new[] { (.17f, .32f), (.08f, .45f) }, 14, false, false, .4f);
        k.Sphere((int)M.Candle, new Vector3(0, .38f, 0), .04f, 5, 8);
        k.Pop();
    }

    static void GrandfatherClock(Ctx c, string g, Vector3 at, float yaw)
    {
        var k = At(c, g, at, yaw);   // 正面 +Z
        k.RoundBox((int)M.Walnut, new Vector3(0, .25f, 0), new Vector3(.66f, .5f, .45f), .02f, 1);
        k.RoundBox((int)M.Walnut, new Vector3(0, 1.15f, 0), new Vector3(.5f, 1.3f, .36f), .02f, 1);
        k.RoundBox((int)M.Glass, new Vector3(0, 1.1f, .185f), new Vector3(.3f, .95f, .01f), 0, 1);
        k.Cylinder((int)M.Gilt, new Vector3(0, 1.5f, .15f), new Vector3(0, .85f, .15f), .008f, 6);
        k.Push(new Vector3(0, .8f, .16f), Quaternion.Euler(90, 0, 0)); k.Lathe((int)M.Gilt, new[] { (.08f, 0f), (.08f, .02f) }, 16, true, true); k.Pop();
        k.RoundBox((int)M.Walnut, new Vector3(0, 2.1f, 0), new Vector3(.66f, .62f, .45f), .03f, 2);
        k.Push(new Vector3(0, 2.1f, .23f), Quaternion.Euler(90, 0, 0));
        k.Lathe((int)M.Trim, new[] { (.22f, 0f), (.22f, .015f) }, 24, true, false);
        k.Pop();
        k.Torus((int)M.Gilt, new Vector3(0, 2.1f, .235f), Quaternion.Euler(90, 0, 0), .225f, .02f, 24, 6);
        k.RoundBox((int)M.Iron, new Vector3(0, 2.15f, .25f), new Vector3(.012f, .15f, .005f), 0, 1);
        k.RoundBox((int)M.Iron, new Vector3(.05f, 2.1f, .25f), new Vector3(.11f, .012f, .005f), 0, 1, Quaternion.Euler(0, 0, 20));
        k.RoundBox((int)M.Walnut, new Vector3(0, 2.5f, 0), new Vector3(.74f, .16f, .5f), .03f, 2);
        k.Sphere((int)M.Gilt, new Vector3(0, 2.66f, .05f), .07f, 5, 8);
        k.Pop();
        SolidR(c, at + Vector3.up * 1.3f, new Vector3(.74f, 2.6f, .5f), Quaternion.Euler(0, yaw, 0));
    }

    static void Crate(Ctx c, string g, Vector3 at, float yaw, float s)
    {
        var k = At(c, g, at, yaw);
        k.RoundBox((int)M.Oak, new Vector3(0, s / 2, 0), Vector3.one * s, .015f, 1, null, .5f);
        foreach (int sy in new[] { -1, 1 }) k.RoundBox((int)M.Oak, new Vector3(0, s / 2 + sy * s * .35f, 0), new Vector3(s + .02f, .05f, s + .02f), .01f, 1);
        k.Pop();
        SolidR(c, at + Vector3.up * s / 2, Vector3.one * s, Quaternion.Euler(0, yaw, 0));
    }

    // ---------------- ボロい館の仕上げ（がれき・床の穴・クモの巣・ごみ・落ちた漆喰）
    static void Ruin(Ctx c)
    {
        string g = "Ruin";
        // 床の穴（黒い穴と、まわりの折れた板。当たり判定はそのまま＝落ちない）
        foreach (var p in new[] { new Vector3(-2.6f, 0, -3.6f), new Vector3(2.2f, 0, 6.6f), new Vector3(-9.6f, 0, 5.2f), new Vector3(10.6f, 0, -6.8f), new Vector3(-1.2f, 0, 11.6f) })
        {
            var at = p + Vector3.up * FL;
            float w = c.R(.9f, 1.4f), d = c.R(.6f, 1.0f);
            BoxR(c, g, M.Dark, at + Vector3.up * .006f, new Vector3(w, .012f, d), Quaternion.Euler(0, c.R(-10, 10), 0), 0);
            for (int i = 0; i < 6; i++)
            {
                float side = i % 2 == 0 ? -1 : 1;
                var piece = at + new Vector3(c.R(-w / 2, w / 2), .04f, side * d / 2);
                BoxR(c, g, M.Floor, piece, new Vector3(c.R(.12f, .2f), .04f, c.R(.3f, .6f)), Quaternion.Euler(c.R(-25, 25), c.R(-30, 30), c.R(-10, 10)), .01f, 1.44f);
            }
        }
        // がれき（折れた板と漆喰のかたまり）の山
        foreach (var p in new[] { new Vector3(-4f, 0, -1f), new Vector3(4.1f, 0, -6.8f), new Vector3(-11f, 0, -7f), new Vector3(11f, 0, 12.8f), new Vector3(-6f, 0, 13.2f), new Vector3(3.6f, 0, 9f) })
        {
            var at = p + Vector3.up * FL;
            for (int i = 0; i < 9; i++)
                BoxR(c, g, M.Oak, at + new Vector3(c.R(-.6f, .6f), c.R(.03f, .25f), c.R(-.6f, .6f)), new Vector3(c.R(.06f, .12f), c.R(.03f, .05f), c.R(.5f, 1.4f)), Quaternion.Euler(c.R(-20, 20), c.R(0, 360), c.R(-30, 30)), .01f);
            for (int i = 0; i < 6; i++)
                BoxR(c, g, M.Plaster, at + new Vector3(c.R(-.7f, .7f), .04f, c.R(-.7f, .7f)), new Vector3(c.R(.1f, .3f), c.R(.03f, .08f), c.R(.1f, .3f)), Quaternion.Euler(c.R(-15, 15), c.R(0, 360), c.R(-15, 15)), .02f, 2f);
        }
        // 散らかったごみ（缶・紙・袋）。お宝の ゴミ とは別の飾り
        for (int i = 0; i < 40; i++)
        {
            var at = new Vector3(c.R(X0 + 1, X1 - 1), FL, c.R(Z0 + 1, Z1 - 1));
            if (Mathf.Abs(at.x) < 1f && at.z < 2) continue;   // 正面の通り道は空ける
            bool inItems = false;
            foreach (var cl in ItemClusters) if (Mathf.Abs(at.x - cl.center.x) < 2.2f && Mathf.Abs(at.z - cl.center.y) < 1.6f) inItems = true;
            if (inItems) continue;
            int kind = c.Rng.Next(3);
            if (kind == 0) { var k = c.K(g); k.Push(at + Vector3.up * .035f, Quaternion.Euler(90, c.R(0, 360), 0)); k.Lathe((int)M.Iron, new[] { (.033f, -.06f), (.033f, .06f) }, 10, true, true, .3f); k.Pop(); }
            else if (kind == 1) BoxR(c, g, M.Plaster, at + Vector3.up * .01f, new Vector3(c.R(.15f, .3f), .01f, c.R(.12f, .25f)), Quaternion.Euler(c.R(-8, 8), c.R(0, 360), c.R(-8, 8)), .004f, 2f);
            else { var k = c.K(g); k.Sphere((int)M.Iron, at + Vector3.up * .05f, .07f, 5, 8, new Vector3(1.2f, .7f, 1f)); }
        }
        // はがれて垂れた壁紙（大広間の両側の壁）
        foreach (float x in new[] { -4.88f, 4.88f })
            for (int i = 0; i < 6; i++)
            {
                float z = -7f + i * 2.4f + c.R(-.4f, .4f), y = c.R(FL + 2.6f, Eave - 1.5f), len = c.R(.6f, 1.6f);
                var top = new Vector3(x + (x < 0 ? .03f : -.03f), y, z);
                var rot = Quaternion.Euler(0, 0, x < 0 ? -c.R(8, 28) : c.R(8, 28));
                BoxR(c, g, M.Wall, top + rot * new Vector3(0, -len / 2, 0), new Vector3(.008f, len, c.R(.25f, .5f)), rot, 0);
            }
        // ゴミ袋の山（入口のそばと部屋の隅。コンセプト 07）
        foreach (var (p, n) in new[] { (new Vector3(-3.8f, 0, -6.9f), 6), (new Vector3(3.9f, 0, -7.0f), 4), (new Vector3(-10.8f, 0, 12.6f), 4), (new Vector3(10.9f, 0, -6.8f), 5) })
            for (int i = 0; i < n; i++)
            {
                var at = p + new Vector3(c.R(-.6f, .6f), FL + .22f + (i > 3 ? .3f : 0), c.R(-.5f, .5f));
                float r = c.R(.22f, .32f);
                var k = c.K(g);
                k.Sphere((int)M.TrashBag, at, r, 7, 10, new Vector3(c.R(1f, 1.2f), c.R(.75f, .95f), c.R(.9f, 1.1f)));
                k.Push(at + Vector3.up * r * .8f, Quaternion.identity);
                k.Lathe((int)M.TrashBag, new[] { (.05f, 0f), (.03f, .05f), (.06f, .09f), (0f, .1f) }, 8, false, true, .3f);
                k.Pop();
            }
        // 落ちた額（壁に立てかけた絵）
        Painting(c, g, M.Paint1, new Vector3(-11.5f, FL + .55f, 6.2f), 90f + 10f, new Vector2(.9f, 1.15f), 0);
        // クモの巣（部屋の上の隅）
        var corners = new[]
        {
            (new Vector3(X0 + .16f, F2 - .2f, Z0 + .16f), 45f), (new Vector3(-5.1f, F2 - .2f, 2.9f), 225f), (new Vector3(X0 + .16f, F2 - .2f, Z1 - .16f), 135f),
            (new Vector3(X1 - .16f, F2 - .2f, Z0 + .16f), -45f), (new Vector3(X1 - .16f, F2 - .2f, Z1 - .16f), -135f), (new Vector3(5.1f, F2 - .2f, 3.1f), -45f),
            (new Vector3(-4.85f, Eave - .25f, Z0 + .2f), 45f), (new Vector3(4.85f, Eave - .25f, Z0 + .2f), -45f), (new Vector3(-4.85f, Eave - .25f, 7.85f), 135f),
            (new Vector3(-4.9f, F2 - .3f, 13.85f), 135f), (new Vector3(4.9f, F2 - .3f, 13.85f), -135f),
        };
        foreach (var (p, yaw) in corners)
        {
            float s = c.R(1.0f, 1.6f);
            var k = c.K("Web");
            // 隅の 2 枚の壁に、壁に沿って貼る（絵の左上＝クモの巣の中心を、隅の上に合わせる）。yaw は部屋の内側への向き
            float sx = Mathf.Sign(Mathf.Sin(yaw * Mathf.Deg2Rad)), sz = Mathf.Sign(Mathf.Cos(yaw * Mathf.Deg2Rad));
            foreach (bool onXWall in new[] { true, false })
            {
                Vector3 normal = onXWall ? new Vector3(sx, 0, 0) : new Vector3(0, 0, sz);
                Vector3 along = onXWall ? new Vector3(0, 0, sz) : new Vector3(sx, 0, 0);
                float panelYaw = Mathf.Atan2(-normal.x, -normal.z) * Mathf.Rad2Deg;   // 板の正面（−Z）を部屋の内側へ
                Vector3 localX = Quaternion.Euler(0, panelYaw, 0) * Vector3.right;
                bool flip = Vector3.Dot(localX, along) < 0;
                var center = p + along * (s * .5f) + normal * .02f + Vector3.down * (s * .5f);
                k.Panel((int)M.Cobweb, center, new Vector2(s, s), Quaternion.Euler(0, panelYaw, 0), flip ? new Rect(1, 0, -1, 1) : new Rect(0, 0, 1, 1));
            }
        }
        // 階段と手すりにかかった布（コンセプトの垂れた布）
        foreach (float x in new[] { -3.8f, -1.2f, 1.2f })
            BoxR(c, g, M.Velvet, new Vector3(x, F2 + .5f, StairZ1 + .02f), new Vector3(.7f, 1.2f, .03f), Quaternion.Euler(c.R(-6, 6), 0, c.R(-5, 5)), .02f);
        // 傾いた家具の前のこぼれた皿の破片
        for (int i = 0; i < 10; i++)
            BoxR(c, g, M.Porcelain, new Vector3(c.R(7.2f, 10.2f), FL + .01f, c.R(1.4f, 2.2f)), new Vector3(c.R(.04f, .1f), .01f, c.R(.03f, .08f)), Quaternion.Euler(0, c.R(0, 360), 0), .003f, .3f);
    }
}
#endif
