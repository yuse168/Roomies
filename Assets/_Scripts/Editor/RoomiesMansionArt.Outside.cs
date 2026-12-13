#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>
/// 館のまわり（砂漠・メサ・サボテン・給水塔・柵・小道）と、ギミック付きプレハブの見た目（お宝 5 種・トラック・ゴミ捨て場・帰りのベル）、
/// MansionMap プレハブの配置（着く場所の向き・お宝の位置）。
/// 遊べる範囲は x −20〜20・z −26〜20（柵と見えない壁）。町から来た人は Anchor_Entry（z −22、+Z を向く＝館の正面を見る）に着く。
/// </summary>
internal static partial class RoomiesMansionArt
{
    const float BX0 = -20f, BX1 = 20f, BZ0 = -26f, BZ1 = 20f;
    internal static readonly Vector3 EntryAt = new Vector3(0, .1f, -22f);
    internal static readonly Vector3 TruckAt = new Vector3(9f, 0, -20.4f);   // 荷台の坂の後ろに 4m 空ける（ポーチとの間で荷物を投げ入れられる）
    internal static readonly Vector3 BinAt = new Vector3(-8f, 0, -15.5f);
    internal static readonly Vector3 BellAt = new Vector3(3.4f, 0, -13.8f);

    static void BuildOutside(Ctx c)
    {
        string g = "Desert";
        Box(c, g, M.Sand, new Vector3(-90, -.4f, -90), new Vector3(90, 0, 90), 0, 4f);
        // 地面の当たり判定は厚く（薄いと、めり込んだ人や物が下へ押し出されて抜けることがある）
        Solid(c, new Vector3(-90, -4f, -90), new Vector3(90, 0, 90));
        // 小道（入口から正面の階段まで、平たい石）
        for (float z = BZ0 + 4.5f; z < Z0 - 4.4f; z += .9f)
            BoxR(c, g, M.Stone, new Vector3(c.R(-.15f, .15f), .02f, z), new Vector3(c.R(1.3f, 1.7f), .05f, c.R(.65f, .8f)), Quaternion.Euler(0, c.R(-8, 8), 0), .03f, 1.2f);
        // 柵（遊べる範囲の縁）と見えない壁
        string f = "Fence";
        void FenceRun(Vector3 a, Vector3 b)
        {
            float len = Vector3.Distance(a, b); int posts = Mathf.CeilToInt(len / 3f);
            Vector3 dir = (b - a).normalized;
            for (int i = 0; i <= posts; i++)
            {
                var p = a + dir * (len * i / posts);
                if (c.Ruined && c.Chance(.15f)) continue;
                BoxR(c, f, M.Oak, p + Vector3.up * .6f, new Vector3(.14f, 1.2f, .14f), Quaternion.Euler(c.Ruined ? c.R(-8, 8) : 0, 0, c.Ruined ? c.R(-8, 8) : 0), .02f);
            }
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            foreach (float y in new[] { .45f, .95f })
                for (int i = 0; i < posts; i++)
                {
                    if (c.Ruined && c.Chance(.2f)) continue;
                    var p = a + dir * (len * (i + .5f) / posts) + Vector3.up * y;
                    BoxR(c, f, M.Oak, p, new Vector3(.05f, .1f, len / posts + .1f), Quaternion.Euler(c.Ruined ? c.R(-4, 4) : 0, yaw, 0), .015f);
                }
            Vector3 mid = (a + b) / 2 + Vector3.up * 1.5f;
            SolidR(c, mid, new Vector3(.3f, 3f, len), Quaternion.Euler(0, yaw, 0));
        }
        FenceRun(new Vector3(BX0, 0, BZ0), new Vector3(BX1, 0, BZ0));
        FenceRun(new Vector3(BX1, 0, BZ0), new Vector3(BX1, 0, BZ1));
        FenceRun(new Vector3(BX1, 0, BZ1), new Vector3(BX0, 0, BZ1));
        FenceRun(new Vector3(BX0, 0, BZ1), new Vector3(BX0, 0, BZ0));
        // 門（入口の後ろ）
        foreach (int s in new[] { -1, 1 })
            BoxR(c, f, M.Oak, new Vector3(s * 1.6f, 1.6f, BZ0 + .1f), new Vector3(.22f, 3.2f, .22f), Quaternion.identity, .03f);
        BoxR(c, f, M.Oak, new Vector3(0, 3.1f, BZ0 + .1f), new Vector3(3.8f, .3f, .2f), Quaternion.Euler(0, 0, c.Ruined ? 4 : 0), .03f);

        // サボテン・岩・メサ（遠く）・給水塔
        var rng = c.Rng;
        string far = "Desert far";
        foreach (var (p, h) in new[] { (new Vector3(-15f, 0, -20f), 2.6f), (new Vector3(15.5f, 0, -21f), 3.2f), (new Vector3(-17f, 0, 4f), 2.2f), (new Vector3(17f, 0, 9f), 2.8f), (new Vector3(-13f, 0, 17f), 3.4f), (new Vector3(14f, 0, 17.5f), 2.4f), (new Vector3(-26f, 0, -18f), 3.6f), (new Vector3(28f, 0, -5f), 3f), (new Vector3(-30f, 0, 12f), 4f), (new Vector3(24f, 0, 26f), 3.5f) })
            Cactus(c, Mathf.Abs(p.x) > 21 || Mathf.Abs(p.z) > 21 ? far : g, p, h);
        for (int i = 0; i < 26; i++)
        {
            float a = (float)rng.NextDouble() * Mathf.PI * 2, r = 22f + (float)rng.NextDouble() * 30f;
            var p = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r + 2);
            float s = c.R(.4f, 1.6f);
            c.K(far).Sphere((int)M.Mesa, p + Vector3.up * s * .3f, s, 6, 9, new Vector3(c.R(1f, 1.6f), c.R(.5f, .8f), c.R(.9f, 1.4f)));
        }
        for (int i = 0; i < 12; i++)
        {
            var p = new Vector3(c.R(BX0 + 1, BX1 - 1), 0, c.R(BZ0 + 1, BZ1 - 1));
            if (p.x > X0 - 3 && p.x < X1 + 3 && p.z > Z0 - 6 && p.z < Z1 + 2) continue;
            float s = c.R(.15f, .4f);
            c.K(g).Sphere((int)M.Mesa, p, s, 5, 8, new Vector3(c.R(1f, 1.5f), .6f, c.R(.9f, 1.3f)));
        }
        foreach (var (p, w, h) in new[] { (new Vector3(-70, 0, 60), 34f, 16f), (new Vector3(10, 0, 82), 46f, 22f), (new Vector3(75, 0, 30), 30f, 14f), (new Vector3(-80, 0, -20), 26f, 18f), (new Vector3(60, 0, -70), 40f, 12f), (new Vector3(-40, 0, -85), 30f, 20f) })
            Mesa(c, p, w, h);
        WaterTower(c, new Vector3(-26f, 0, -6f));
        // ポーチの横の樽と荷車の車輪（コンセプト 01）
        foreach (var p in new[] { new Vector3(-8.7f, 0, -12.5f), new Vector3(-7.9f, 0, -12.9f), new Vector3(-8.3f, .9f, -12.7f) }) Barrel(c, g, p);
        {
            var k = c.K(g);
            k.Push(new Vector3(-6.4f, .9f, -12.4f), Quaternion.Euler(0, 20, 80));
            k.Torus((int)M.Oak, Vector3.zero, Quaternion.identity, .85f, .06f, 28, 6);
            k.Lathe((int)M.Oak, new[] { (.14f, -.12f), (.14f, .12f) }, 10, true, true);
            for (int i = 0; i < 10; i++) { float a = i * Mathf.PI / 5; k.Cylinder((int)M.Oak, Vector3.zero, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * .82f, .025f, 5); }
            k.Pop();
        }
    }

    static void Cactus(Ctx c, string g, Vector3 at, float h)
    {
        var k = c.K(g);
        float r = h * .09f;
        k.Push(at, Quaternion.Euler(0, c.R(0, 360), 0));
        k.Lathe((int)M.Cactus, new[] { (r * .9f, 0f), (r, h * .1f), (r, h * .85f), (r * .7f, h * .97f), (0f, h) }, 10, false, false, .6f);
        int arms = c.Rng.Next(1, 3);
        for (int i = 0; i < arms; i++)
        {
            float side = i == 0 ? 1 : -1, y = h * c.R(.35f, .55f), ar = r * .7f, reach = h * .18f, up = h * c.R(.2f, .3f);
            k.Cylinder((int)M.Cactus, new Vector3(0, y, 0), new Vector3(side * reach, y + ar, 0), ar, 8, false);
            k.Cylinder((int)M.Cactus, new Vector3(side * reach, y, 0), new Vector3(side * reach, y + up, 0), ar, 8, false);
            k.Sphere((int)M.Cactus, new Vector3(side * reach, y + up, 0), ar, 5, 8);
        }
        k.Pop();
        if (Mathf.Abs(at.x) < 21 && Mathf.Abs(at.z) < 21) SolidR(c, at + Vector3.up * h / 2, new Vector3(r * 2, h, r * 2), Quaternion.identity);
    }

    static void Mesa(Ctx c, Vector3 at, float w, float h)
    {
        var k = c.K("Desert far");
        k.Push(at, Quaternion.Euler(0, c.R(0, 90), 0));
        k.Lathe((int)M.Mesa, new[] { (w * .75f, -1f), (w * .62f, h * .25f), (w * .52f, h * .45f), (w * .5f, h * .9f), (w * .45f, h) }, 9, true, false, 6f);
        k.Lathe((int)M.Sand, new[] { (w * .47f, h), (w * .44f, h + .3f) }, 9, true, false, 6f);
        k.Pop();
    }

    static void WaterTower(Ctx c, Vector3 at)
    {
        var k = c.K("Desert far");
        k.Push(at, Quaternion.identity);
        foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 })
                k.Cylinder((int)M.Oak, new Vector3(sx * 2.2f, 0, sz * 2.2f), new Vector3(sx * 1.6f, 9f, sz * 1.6f), .14f, 6);
        for (int i = 0; i < 3; i++)
        {
            float y = 2.5f + i * 2.6f;
            k.RoundBox((int)M.Oak, new Vector3(0, y, -2.0f + i * .2f), new Vector3(4.2f, .12f, .12f), .02f, 1, Quaternion.Euler(0, 0, i % 2 == 0 ? 30 : -30));
        }
        k.Lathe((int)M.Oak, new[] { (2.3f, 9f), (2.3f, 12.5f) }, 18, false, true, 1.5f);
        foreach (float y in new[] { 9.6f, 11f, 12.2f }) k.Lathe((int)M.Iron, new[] { (2.33f, y - .05f), (2.33f, y + .05f) }, 18, false, false, .5f);
        k.Lathe((int)M.Shingle, new[] { (2.6f, 12.5f), (0f, 14.2f) }, 18, false, true, 1f);
        k.Pop();
    }

    static void Barrel(Ctx c, string g, Vector3 at)
    {
        var k = c.K(g);
        k.Push(at, Quaternion.Euler(0, c.R(0, 360), 0));
        k.Lathe((int)M.Oak, new[] { (.32f, 0f), (.38f, .22f), (.4f, .45f), (.38f, .68f), (.32f, .9f) }, 16, true, true, .8f);
        foreach (float y in new[] { .12f, .78f }) k.Lathe((int)M.Iron, new[] { (y < .5f ? .36f : .36f, y - .03f), (.37f, y + .03f) }, 16, false, false, .4f);
        k.Pop();
        SolidR(c, at + Vector3.up * .45f, new Vector3(.8f, .9f, .8f), Quaternion.identity);
    }

    // ================================================================ ギミック付きプレハブの見た目
    const string MansionPrefabs = "Assets/_Prefabs/Mansion";

    [MenuItem("Roomies/Mansion/Art/3 Build Gimmick Looks")]
    internal static void BuildGimmickLooks()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var mats = Materials(false);
        string meshPath = $"{ArtDir}/MansionGimmickMeshes.asset";
        // お宝（見た目は Visual の中だけ。当たり判定・値段・持ち方はルートのまま）
        for (int kind = 0; kind < 5; kind++)
        {
            var c = new Ctx { Rng = new System.Random(500 + kind) };
            string g = "Model";
            switch (kind)
            {
                case 0:   // 壺（青い花の磁器、金の縁）
                {
                    var k = c.K(g);
                    k.Lathe((int)M.Porcelain, new[] { (.1f, 0f), (.13f, .02f), (.15f, .06f), (.25f, .22f), (.27f, .32f), (.22f, .44f), (.1f, .52f), (.08f, .58f), (.12f, .64f) }, 28, false, true, 1.7f);
                    k.Lathe((int)M.Gilt, new[] { (.125f, .64f), (.13f, .66f), (.09f, .67f) }, 28, true, false);
                    k.Lathe((int)M.Gilt, new[] { (.11f, -.002f), (.135f, .025f) }, 28, false, false);
                    break;
                }
                case 1:   // 皿（大皿を木の台に立てる）
                {
                    var k = c.K(g);
                    k.Push(new Vector3(0, .3f, .02f), Quaternion.Euler(-78, 0, 0));
                    k.Lathe((int)M.Porcelain, new[] { (0f, -.01f), (.16f, -.01f), (.26f, .02f), (.28f, .035f), (.27f, .045f), (.17f, .015f), (0f, .015f) }, 32, false, false, .6f);
                    k.Lathe((int)M.Gilt, new[] { (.275f, .03f), (.285f, .04f), (.27f, .05f) }, 32, false, false);
                    k.Pop();
                    k.RoundBox((int)M.Walnut, new Vector3(0, .025f, .04f), new Vector3(.42f, .05f, .2f), .015f, 2);
                    k.RoundBox((int)M.Walnut, new Vector3(0, .22f, .13f), new Vector3(.06f, .42f, .03f), .01f, 1, Quaternion.Euler(-14, 0, 0));
                    break;
                }
                case 2:   // 絵（金の額の風景画）
                {
                    var k = c.K(g);
                    Vector2 size = new Vector2(.62f, .44f);
                    k.Push(new Vector3(0, .36f, 0), Quaternion.identity);
                    k.Panel((int)M.Paint2, new Vector3(0, 0, -.025f), size, Quaternion.identity, new Rect(0, 0, 1, 1));
                    k.RoundBox((int)M.Walnut, new Vector3(0, 0, .01f), new Vector3(size.x, size.y, .03f), 0, 1);
                    float fw = .08f;
                    k.RoundBox((int)M.Gilt, new Vector3(0, size.y / 2 + fw / 2, -.01f), new Vector3(size.x + fw * 2, fw, .06f), .015f, 2);
                    k.RoundBox((int)M.Gilt, new Vector3(0, -size.y / 2 - fw / 2, -.01f), new Vector3(size.x + fw * 2, fw, .06f), .015f, 2);
                    k.RoundBox((int)M.Gilt, new Vector3(-size.x / 2 - fw / 2, 0, -.01f), new Vector3(fw, size.y, .06f), .015f, 2);
                    k.RoundBox((int)M.Gilt, new Vector3(size.x / 2 + fw / 2, 0, -.01f), new Vector3(fw, size.y, .06f), .015f, 2);
                    foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 }) k.Sphere((int)M.Gilt, new Vector3(sx * (size.x / 2 + fw / 2), sy * (size.y / 2 + fw / 2), -.04f), .045f, 5, 8);
                    k.Pop();
                    break;
                }
                case 3:   // 置物（金の馬の像、木の台）
                {
                    GoldHorse(c, g, new Vector3(0, 0, 0), 0);
                    break;
                }
                case 4:   // ゴミ（黒いゴミ袋、結び目）
                {
                    break;
                }
            }
            if (kind == 4) BuildTrashBag(c);
            var mesh = MeshKit.SaveInto(meshPath, c.K("Model").ToCompactMesh("item_" + kind, out var used));
            SetModel($"{MansionPrefabs}/Item_{kind}.prefab", mesh, used.Select(i => kind == 4 && i == (int)M.Velvet ? TrashBagMat() : mats[i]).ToArray(), Vector3.zero);
        }

        // ゴミ捨て場（木の箱、口が開いている。当たり判定は Visual の中の「ぶつかるだけ」の板）
        {
            var c = new Ctx { Rng = new System.Random(600) };
            var k = c.K("Model");
            k.RoundBox((int)M.Oak, new Vector3(0, .06f, 0), new Vector3(2.1f, .12f, 2.1f), .02f, 1, null, .6f);
            foreach (var (p, s) in new[] { (new Vector3(0, .45f, 1.0f), new Vector3(2.1f, .8f, .1f)), (new Vector3(-1.0f, .45f, 0), new Vector3(.1f, .8f, 2.1f)), (new Vector3(1.0f, .45f, 0), new Vector3(.1f, .8f, 2.1f)), (new Vector3(0, .3f, -1.0f), new Vector3(2.1f, .5f, .1f)) })
                k.RoundBox((int)M.Oak, p, s, .02f, 1, null, .6f);
            foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) k.RoundBox((int)M.Iron, new Vector3(sx * 1.02f, .45f, sz * 1.02f), new Vector3(.12f, .86f, .12f), .015f, 1);
            k.RoundBox((int)M.Trim, new Vector3(0, 1.3f, 1.05f), new Vector3(1.6f, .55f, .06f), .02f, 1);   // 看板の板（文字は Anchor_Sign）
            foreach (int sx in new[] { -1, 1 }) k.RoundBox((int)M.Oak, new Vector3(sx * .7f, 1.05f, 1.05f), new Vector3(.08f, 1.1f, .08f), .01f, 1);
            var mesh = MeshKit.SaveInto(meshPath, k.ToCompactMesh("trash_bin", out var used));
            SetModel($"{MansionPrefabs}/TrashBin.prefab", mesh, used.Select(i => mats[i]).ToArray(), new Vector3(0, -.8f, 0),
                new[] { (new Vector3(0, .45f, 1.0f), new Vector3(2.1f, .8f, .1f)), (new Vector3(-1.0f, .45f, 0), new Vector3(.1f, .8f, 2.1f)), (new Vector3(1.0f, .45f, 0), new Vector3(.1f, .8f, 2.1f)), (new Vector3(0, .3f, -1.0f), new Vector3(2.1f, .5f, .1f)), (new Vector3(0, .06f, 0), new Vector3(2.1f, .12f, 2.1f)) },
                signAt: new Vector3(0, .5f, .98f));
        }

        // 帰りのベル（柱に吊った真鍮の鐘と小さな屋根）
        {
            var c = new Ctx { Rng = new System.Random(700) };
            var k = c.K("Model");
            k.RoundBox((int)M.Stone, new Vector3(0, .1f, 0), new Vector3(.6f, .2f, .6f), .03f, 1);
            k.RoundBox((int)M.Walnut, new Vector3(0, 1.2f, 0), new Vector3(.16f, 2.1f, .16f), .02f, 1);
            k.RoundBox((int)M.Walnut, new Vector3(0, 2.15f, -.25f), new Vector3(.1f, .1f, .6f), .02f, 1);
            k.Push(new Vector3(0, 2.32f, -.15f), Quaternion.identity);
            k.RoundBox((int)M.Shingle, new Vector3(-.2f, 0, 0), new Vector3(.5f, .05f, .7f), .01f, 1, Quaternion.Euler(0, 0, 25));
            k.RoundBox((int)M.Shingle, new Vector3(.2f, 0, 0), new Vector3(.5f, .05f, .7f), .01f, 1, Quaternion.Euler(0, 0, -25));
            k.Pop();
            k.Push(new Vector3(0, 1.72f, -.45f), Quaternion.identity);
            k.Lathe((int)M.Gilt, new[] { (.2f, 0f), (.19f, .03f), (.14f, .12f), (.11f, .28f), (.06f, .36f), (0f, .38f) }, 20, false, true, .4f);
            k.Lathe((int)M.Iron, new[] { (.015f, .38f), (.015f, .43f) }, 6, true, false);
            k.Sphere((int)M.Iron, new Vector3(0, -.03f, 0), .04f, 5, 8);
            k.Pop();
            k.RoundBox((int)M.Trim, new Vector3(0, 1.3f, -.06f), new Vector3(.95f, .55f, .04f), .02f, 1);   // 札（文字は Anchor_Sign）
            var mesh = MeshKit.SaveInto(meshPath, k.ToCompactMesh("return_bell", out var used));
            SetModel($"{MansionPrefabs}/ReturnBell.prefab", mesh, used.Select(i => mats[i]).ToArray(), Vector3.zero, null, signAt: new Vector3(0, 1.3f, -.1f));
        }

        // 館のトラック（古いピックアップ。運転台は −Z、荷台は原点のまわり、+Z に坂）
        {
            var c = new Ctx { Rng = new System.Random(800) };
            BuildTruckLook(c);
            var mesh = MeshKit.SaveInto(meshPath, c.K("Model").ToCompactMesh("mansion_truck", out var used));
            SetModel($"{MansionPrefabs}/MansionTruck.prefab", mesh, used.Select(i => i == (int)M.Velvet ? TruckPaint() : mats[i]).ToArray(), Vector3.zero,
                new[] { (new Vector3(0, .45f, 0), new Vector3(3f, .3f, 4.2f)), (new Vector3(-1.48f, 1.0f, 0), new Vector3(.12f, .9f, 4.2f)), (new Vector3(1.48f, 1.0f, 0), new Vector3(.12f, .9f, 4.2f)), (new Vector3(0, 1.1f, -3.1f), new Vector3(2.6f, 2.2f, 2.0f)), (new Vector3(0, 1.0f, -2.08f), new Vector3(3f, 1f, .12f)), (new Vector3(0, .95f, -4.3f), new Vector3(1.9f, .8f, 1.9f)) },   // 最後はボンネット（前は当たり判定が無く、荷物が通り抜けて地面に落ちていた）
                rampFrom: new Vector3(0, .6f, 2.1f), rampTo: new Vector3(0, 0, 4.4f), signAt: new Vector3(0, 2.9f, -2.04f), signYaw: 180f);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[Mansion] お宝 5 種・ゴミ捨て場・帰りのベル・トラックの見た目を作り直しました（プレハブの Visual の中だけ）。");
    }

    static void BuildTrashBag(Ctx c)
    {
        var k = c.K("Model");
        // ゴミ袋は Velvet の番号に「ゴミ袋の素材」を入れる（下の used の置き換え）
        k.Sphere((int)M.Velvet, new Vector3(0, .27f, 0), .3f, 10, 14, new Vector3(1.05f, .9f, 1f));
        k.Sphere((int)M.Velvet, new Vector3(.05f, .16f, .05f), .26f, 8, 12, new Vector3(1.1f, .6f, 1.05f));
        k.Lathe((int)M.Velvet, new[] { (.07f, .5f), (.04f, .56f), (.06f, .6f), (.1f, .64f), (.02f, .66f) }, 10, true, false, .3f);
        k.Lathe((int)M.Iron, new[] { (.035f, .02f), (.035f, .14f) }, 10, true, false, .3f);   // 袋の横の空き缶（少し見える）
    }

    static Material TrashBagMat()
        => MeshKit.LitMaterial($"{MatDir}/mansion_trash_bag.mat", $"{ArtDir}/trashbag_albedo.png", $"{ArtDir}/trashbag_normal.png", $"{ArtDir}/trashbag_mg.png", Color.white);

    static Material TruckPaint()
        => MeshKit.LitMaterial($"{MatDir}/mansion_truck_paint_metal.mat", null, $"{TreasureDir}/iron_normal.png", null, new Color(.33f, .12f, .14f), .55f, .35f, .25f);

    static void BuildTruckLook(Ctx c)
    {
        var k = c.K("Model");
        const int paint = (int)M.Velvet;   // 塗装（TruckPaint に置き換える）
        // 車台と荷台（木の床と、横の柵）
        k.RoundBox((int)M.Iron, new Vector3(0, .45f, -.9f), new Vector3(1.6f, .2f, 6.4f), .03f, 1);
        k.RoundBox((int)M.Oak, new Vector3(0, .57f, 0), new Vector3(2.9f, .08f, 4.2f), .01f, 1, null, .6f);
        for (float x = -1.3f; x <= 1.31f; x += .26f) k.RoundBox((int)M.Iron, new Vector3(x, .62f, 0), new Vector3(.02f, .01f, 4.2f), 0, 1);
        foreach (int s in new[] { -1, 1 })
        {
            for (int i = 0; i < 5; i++) k.RoundBox((int)M.Oak, new Vector3(s * 1.45f, .9f + i * 0f, -1.9f + i * .95f), new Vector3(.1f, .9f, .1f), .015f, 1);
            foreach (float y in new[] { .8f, 1.15f, 1.42f }) k.RoundBox((int)M.Oak, new Vector3(s * 1.47f, y, 0), new Vector3(.06f, .16f, 4.2f), .015f, 1, null, .6f);
        }
        k.RoundBox((int)M.Oak, new Vector3(0, 1.0f, -2.08f), new Vector3(3f, .9f, .1f), .015f, 1, null, .6f);
        // 運転台（丸い屋根）とボンネット・ふくらんだフェンダー
        k.RoundBox(paint, new Vector3(0, 1.25f, -2.85f), new Vector3(2.3f, 1.4f, 1.3f), .28f, 3);
        k.RoundBox((int)M.Glass, new Vector3(0, 1.62f, -3.5f), new Vector3(1.9f, .55f, .02f), 0, 1, Quaternion.Euler(-12, 0, 0));
        foreach (int s in new[] { -1, 1 }) k.RoundBox((int)M.Dark, new Vector3(s * 1.16f, 1.55f, -2.85f), new Vector3(.02f, .5f, .8f), 0, 1);
        k.RoundBox(paint, new Vector3(0, .95f, -4.3f), new Vector3(1.6f, .8f, 1.8f), .22f, 3);
        k.RoundBox((int)M.Gilt, new Vector3(0, .9f, -5.22f), new Vector3(1.0f, .6f, .06f), .04f, 2);   // 前のグリル
        for (int i = -3; i <= 3; i++) k.RoundBox((int)M.Iron, new Vector3(i * .12f, .9f, -5.25f), new Vector3(.03f, .55f, .03f), .005f, 1);
        foreach (int s in new[] { -1, 1 })
        {
            k.Sphere(paint, new Vector3(s * .95f, .72f, -4.2f), .5f, 8, 12, new Vector3(.7f, .85f, 1.5f));    // 前のフェンダー
            k.Sphere(paint, new Vector3(s * 1.35f, .72f, 1.1f), .5f, 8, 12, new Vector3(.55f, .85f, 1.45f));  // 後ろのフェンダー
            k.Push(new Vector3(s * .7f, 1.0f, -5.15f), Quaternion.Euler(90, 0, 0));
            k.Lathe((int)M.Gilt, new[] { (.16f, 0f), (.17f, .05f), (.14f, .1f) }, 16, false, false);
            k.Pop();
            k.Push(new Vector3(s * .7f, 1.0f, -5.22f), Quaternion.Euler(-90, 0, 0));
            k.Lathe((int)M.Candle, new[] { (.13f, 0f), (.13f, .01f) }, 16, true, false);
            k.Pop();
            // 車輪
            foreach (float z in new[] { -4.2f, 1.1f })
            {
                k.Push(new Vector3(s * 1.12f, .45f, z), Quaternion.Euler(0, 0, 90));
                k.Lathe((int)M.Dark, new[] { (.32f, -.15f), (.44f, -.12f), (.46f, 0f), (.44f, .12f), (.32f, .15f) }, 20, false, false);
                k.Lathe((int)M.Trim, new[] { (.3f, .1f * s), (.3f, .14f * s) }, 16, true, true);
                k.Lathe((int)M.Gilt, new[] { (.08f, .14f * s), (.08f, .17f * s) }, 10, true, true);
                k.Pop();
            }
            // 踏み板
            k.RoundBox((int)M.Iron, new Vector3(s * 1.12f, .42f, -2.9f), new Vector3(.3f, .05f, 1.6f), .01f, 1);
        }
        // 後ろの坂（木の板 2 枚）
        foreach (int s in new[] { -1, 1 })
            k.RoundBox((int)M.Oak, new Vector3(s * .6f, .3f, 3.25f), new Vector3(.9f, .06f, 2.4f), .01f, 1, Quaternion.Euler(Mathf.Atan2(.6f, 2.3f) * Mathf.Rad2Deg, 0, 0), .6f);
        // 屋根の上の看板の板（文字は Anchor_Sign）
        k.RoundBox((int)M.Trim, new Vector3(0, 2.9f, -2.1f), new Vector3(2.6f, .7f, .06f), .02f, 1);
        foreach (int s in new[] { -1, 1 }) k.RoundBox((int)M.Iron, new Vector3(s * 1.1f, 2.3f, -2.1f), new Vector3(.05f, .6f, .05f), .01f, 1);
    }

    /// <summary>プレハブの Visual/Placeholder を、1 つのメッシュ（Visual/Model）に替える。colliders は Visual の中の「ぶつかるだけ」の箱。</summary>
    static void SetModel(string prefabPath, Mesh mesh, Material[] mats, Vector3 offset, (Vector3 c, Vector3 s)[] colliders = null, Vector3? rampFrom = null, Vector3? rampTo = null, Vector3? signAt = null, float signYaw = 0f)
    {
        var root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            var visual = root.transform.Find("Visual");
            if (visual == null) { visual = new GameObject("Visual").transform; visual.SetParent(root.transform, false); }
            var ph = visual.Find("Placeholder");
            if (ph != null) Object.DestroyImmediate(ph.gameObject);
            var old = visual.Find("Model");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var model = new GameObject("Model", typeof(MeshFilter), typeof(MeshRenderer));
            model.transform.SetParent(visual, false);
            model.transform.localPosition = offset;
            model.GetComponent<MeshFilter>().sharedMesh = mesh;
            var mr = model.GetComponent<MeshRenderer>();
            mr.sharedMaterials = mats;
            if (colliders != null || rampFrom != null)
            {
                var col = new GameObject("Collision").transform; col.SetParent(model.transform, false);
                if (colliders != null)
                    foreach (var (cc, s) in colliders)
                    {
                        var go = new GameObject("Box", typeof(BoxCollider)); go.transform.SetParent(col, false);
                        go.transform.localPosition = cc; go.GetComponent<BoxCollider>().size = s;
                    }
                if (rampFrom != null && rampTo != null)
                {
                    var a = rampFrom.Value; var b = rampTo.Value; var d = b - a;
                    var go = new GameObject("Ramp", typeof(BoxCollider)); go.transform.SetParent(col, false);
                    go.transform.localPosition = (a + b) / 2 + Quaternion.LookRotation(d.normalized, Vector3.up) * Vector3.down * .2f;
                    go.transform.localRotation = Quaternion.LookRotation(d.normalized, Vector3.up);
                    go.GetComponent<BoxCollider>().size = new Vector3(2.2f, .4f, d.magnitude);   // 厚く（上の面の高さは前と同じ）
                }
            }
            if (signAt != null)
            {
                var sign = root.transform.Find("Anchor_Sign");
                if (sign != null) { sign.localPosition = signAt.Value; sign.localRotation = Quaternion.Euler(0, signYaw, 0); }
            }
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    // ================================================================ MansionMap プレハブの配置
    [MenuItem("Roomies/Mansion/Art/4 Layout Map Prefab")]
    internal static void LayoutMap()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        string path = $"{MansionPrefabs}/MansionMap.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var map = root.GetComponent<MansionJobMap>();
            var so = new SerializedObject(map);
            var entry = so.FindProperty("entry").objectReferenceValue as Transform;
            entry.localPosition = EntryAt; entry.localRotation = Quaternion.identity;   // +Z（館の正面）を向いて着く
            var items = so.FindProperty("items");
            for (int i = 0; i < items.arraySize; i++)
            {
                var item = items.GetArrayElementAtIndex(i).objectReferenceValue as DeliveryItem;
                if (item == null) continue;
                int room = i / 5, kind = i % 5;
                var center = ItemClusters[Mathf.Min(room, ItemClusters.Length - 1)].center;
                item.transform.localPosition = new Vector3(center.x + (kind % 3 - 1) * 1.3f, FL + .03f, center.y + (kind / 3) * 1.8f - .9f);
                item.transform.localRotation = Quaternion.Euler(0, (kind * 37 + room * 53) % 60 - 30, 0);
            }
            var exit = so.FindProperty("exit").objectReferenceValue as Transform;
            if (exit != null) { exit.localPosition = BellAt; exit.localRotation = Quaternion.Euler(0, 180, 0); }
            var bed = so.FindProperty("truckBed").objectReferenceValue as BoxCollider;
            if (bed != null) { bed.transform.localPosition = TruckAt; bed.transform.localRotation = Quaternion.identity; }
            var bin = root.GetComponentInChildren<MansionTrashBin>(true);
            if (bin != null) { bin.transform.localPosition = BinAt + Vector3.up * .8f; bin.transform.localRotation = Quaternion.identity; }
            var ph = root.transform.Find("Visual/Placeholder");
            if (ph != null) ph.gameObject.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Debug.Log("[Mansion] MansionMap の配置を新しい館に合わせました（着く場所 z −22 で館を向く・お宝は 4 部屋の真ん中・トラック・ゴミ捨て場・ベル）。");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
}
#endif
