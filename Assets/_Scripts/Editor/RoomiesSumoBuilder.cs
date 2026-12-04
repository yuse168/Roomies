#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Kit = RoomiesRestyleKit;

/// <summary>
/// 貧乏神ずもうの配置ツール（2026/12/04。実行時には動かない。何度実行しても同じ結果）。
///   Roomies/Sumo/Build Stage In Open Scene … GameRoom に「Roomies_BinbouSumo」（NetworkObject・BinbouSumoManager）を作り直す。
///        町のはるか上（StagePos）に、奈落の上に浮く丸い土俵：真ん中（崩れない）と 2 つの輪（外から崩れる。石ごとに当たり判定）、
///        ふちの俵、吊り屋根と四房、ちょうちんの明かり、下の岩、まわりに浮かぶがれき（部屋の家具）、奈落の空（中から見る大きな球）と下の雲。
///        貧乏神（Binbou）は土俵とは別に置く（負けた人の頭に、次の回の 1 日目も乗るため）
///   Roomies/Sumo/Build Sumo UI             … GameRoomUI に BinbouSumoUI（BinbouSumoUIBuilder.cs）
/// 寸法と色はここの数字。ルールの数字は GameBalance（sumo〇〇）。
/// 土俵と貧乏神の見た目は Codex の設定画（Docs/comic_art_brief.md の B1・B2）が届いたら合わせ直す。
/// </summary>
internal static partial class RoomiesSumoBuilder
{
    static readonly Vector3 StagePos = new Vector3(0f, 320f, -380f);
    const float CoreR = 3.2f, Ring1R = 4.6f, Ring2R = 6.0f, Thick = .7f;
    const int Ring1Pieces = 10, Ring2Pieces = 14;
    const string TexDir = "Assets/_Art/Sumo";
    const string MatDir = "Assets/_Materials/Sumo";

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Material T(string rel) => AssetDatabase.LoadAssetAtPath<Material>("Assets/_Materials/Templates/Variants/" + rel);

    [MenuItem("Roomies/Sumo/Build Stage In Open Scene")]
    internal static void BuildStage()
    {
        Scene scene = SceneManager.GetSceneByName("GameRoom");
        if (!scene.IsValid() || !scene.isLoaded) { Debug.LogWarning("[Sumo] GameRoom を開いて実行する"); return; }
        System.IO.Directory.CreateDirectory(TexDir);
        System.IO.Directory.CreateDirectory(MatDir);

        bool wasStatic = Kit.MarkStatic;
        Kit.MarkStatic = false;
        try
        {
            Kit.Begin();
            clayMat = rockMat = strawMat = null;
            var old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Roomies_BinbouSumo");
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject("Roomies_BinbouSumo");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.transform.position = StagePos;
            root.AddComponent<NetworkObject>();
            var manager = root.AddComponent<BinbouSumoManager>();

            var stage = Kit.Group(root.transform, "Stage");
            var center = new GameObject("Anchor_Center").transform;
            center.SetParent(stage, false);

            Material clay = ClayMaterial(), rock = RockMaterial();
            // ---- 床：真ん中（崩れない）と 2 つの輪
            var core = Kit.Group(stage, "Core");
            for (int i = 0; i < 8; i++) Piece(core, $"Core {i}", 0f, CoreR, i * 45f, (i + 1) * 45f, clay, rock, false);
            var ring1 = Kit.Group(stage, "Crumble ring 2 (inner)");
            for (int i = 0; i < Ring1Pieces; i++) Piece(ring1, $"Stone {i}", CoreR, Ring1R, i * 360f / Ring1Pieces, (i + 1) * 360f / Ring1Pieces, clay, rock, false);
            var ring2 = Kit.Group(stage, "Crumble ring 1 (outer)");
            for (int i = 0; i < Ring2Pieces; i++) Piece(ring2, $"Stone {i}", Ring1R, Ring2R, i * 360f / Ring2Pieces, (i + 1) * 360f / Ring2Pieces, clay, rock, true);
            // 土俵の白い仕切り線（2 本）。真ん中の石に乗せる
            var white = Kit.Mat("sumo_line", "EEE8DA", .1f);
            foreach (float x in new[] { -.55f, .55f })
            {
                var line = Kit.Box(core, "Shikiri line", V(x, .006f, 0), V(.07f, .012f, .9f), white);
                line.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }

            // ---- 下の岩（真ん中の下だけ。輪の下の岩は石ごとに付いていて、一緒に落ちる）
            Kit.MeshPart(stage, "Rock core", RockMesh("sumo_rock_core", CoreR + .05f, 7.5f, 11), new[] { rock }, V(0, -Thick, 0));

            // ---- 吊り屋根と四房（青・赤・白・黒）、ちょうちん
            Roof(stage);

            // ---- がれき（部屋から一緒に落ちてきた物）と、奈落の空・雲
            Debris(stage);
            Abyss(stage);

            // ---- 出てくる所（真ん中の石の上、外を向かず真ん中を向く）
            var spawns = new List<Transform>();
            for (int i = 0; i < 4; i++)
            {
                float a = (45f + i * 90f) * Mathf.Deg2Rad;
                var s = new GameObject($"Anchor_Spawn_{i}").transform;
                s.SetParent(stage, false);
                s.localPosition = V(Mathf.Cos(a) * 2.4f, .05f, Mathf.Sin(a) * 2.4f);
                s.LookAt(stage.TransformPoint(V(0, .05f, 0)));
                spawns.Add(s);
            }

            // ---- 貧乏神（土俵とは別。最初は隠す）
            var god = BuildBinbou(root.transform);

            manager.EditorAssign(stage.gameObject, center, spawns.ToArray(), new[] { ring2, ring1 }, god);
            stage.gameObject.SetActive(false);
            god.gameObject.SetActive(false);
        }
        finally
        {
            Kit.MarkStatic = wasStatic;
            AssetDatabase.SaveAssets();
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[Sumo] stage built at {StagePos}");
    }

    // ================================================================ 床の石（扇形の板。上は土、横と下は岩。石ごとに当たり判定）
    static void Piece(Transform parent, string name, float r0, float r1, float a0, float a1, Material top, Material side, bool rope)
    {
        // 石ごとに別のメッシュ（上の土の模様を土俵全体でつなげるため、UV は回したあとの位置で付ける）
        string key = $"sumo_piece_{Mathf.RoundToInt(r0 * 10)}_{Mathf.RoundToInt(r1 * 10)}_{Mathf.RoundToInt(a0)}";
        var mesh = Kit.CustomMesh(key, m => FillSector(m, r0, r1, 0f, (a1 - a0) * Mathf.Deg2Rad, Thick, r0 > 0f, a0 * Mathf.Deg2Rad));
        var go = Kit.MeshPart(parent, name, mesh, new[] { top, side }, Vector3.zero, V(0, -a0, 0));
        var col = go.AddComponent<MeshCollider>();
        col.sharedMesh = mesh;
        col.convex = true;
        // 輪の石の下に、岩のかたまり（一緒に落ちる）
        if (r0 > 0f)
        {
            float rm = (r0 + r1) * .5f;
            var chunk = Kit.MeshPart(go.transform, "Under rock", RockMesh($"sumo_chunk_{Mathf.RoundToInt(r1 * 10)}", (r1 - r0) * .55f, 1.6f + (r1 - r0), 5 + Mathf.RoundToInt(r1)),
                new[] { side }, Vector3.zero);
            float la = (a1 - a0) * .5f * Mathf.Deg2Rad;
            chunk.transform.localPosition = V(Mathf.Cos(la) * rm, -Thick, Mathf.Sin(la) * rm);
        }
        // 外の輪：ふちの俵（太い縄）
        if (rope)
        {
            if (strawMat == null)
            {
                var rope2 = RoomiesArtImport.Surface("Assets/_Art/Sumo/sumo_rope_T2.jpg", 1024);
                strawMat = Kit.Mat("sumo_straw", rope2 != null ? "FFFFFF" : "CDB57A", .05f, map: rope2 != null ? rope2 : StrawTexture(), tiling: new Vector2(1, 1));
            }
            var straw = strawMat;
            int n = 7;
            var path = new Vector3[n];
            float span = (a1 - a0) * Mathf.Deg2Rad;
            for (int i = 0; i < n; i++)
            {
                float a = span * i / (n - 1);
                path[i] = V(Mathf.Cos(a) * (r1 - .3f), .1f, Mathf.Sin(a) * (r1 - .3f));
            }
            Kit.MeshPart(go.transform, "Tawara", RopeMesh($"sumo_tawara_{Mathf.RoundToInt(r1 * 10)}_{Mathf.RoundToInt(a1 - a0)}", path, .13f), new[] { straw }, Vector3.zero);
        }
    }

    /// <summary>扇形の板：上の面（サブメッシュ 0）と、外・内・両端・下の面（サブメッシュ 1）。角度は 0〜span（Y 軸まわり、+X から +Z へ）。</summary>
    static void FillSector(Mesh m, float r0, float r1, float y0, float span, float thick, bool inner, float uvAngle)
    {
        int seg = Mathf.Max(3, Mathf.CeilToInt(span / (6f * Mathf.Deg2Rad)));
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var t0 = new List<int>(); var t1 = new List<int>();
        Vector3 P(float r, float a, float y) => new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
        void Quad(List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0) { (b, d) = (d, b); (ub, ud) = (ud, ub); }
            int i = v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(d); uv.Add(ua); uv.Add(ub); uv.Add(uc); uv.Add(ud);
            t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
        }
        // 上の面の UV：土俵の上で回したあとの位置（石の向き uvAngle だけ回す）。4m で 1 枚
        float ca = Mathf.Cos(uvAngle), sa = Mathf.Sin(uvAngle);
        Vector2 Top(Vector3 p) => new Vector2((p.x * ca - p.z * sa) / 4f, (p.x * sa + p.z * ca) / 4f);
        float yt = y0, yb = y0 - thick;
        for (int s = 0; s < seg; s++)
        {
            float a = span * s / seg, b = span * (s + 1) / seg;
            Vector3 i0 = P(r0, a, yt), i1 = P(r0, b, yt), o0 = P(r1, a, yt), o1 = P(r1, b, yt);
            Quad(t0, i0, o0, o1, i1, Vector3.up, Top(i0), Top(o0), Top(o1), Top(i1));
            Vector3 bi0 = P(r0, a, yb), bi1 = P(r0, b, yb), bo0 = P(r1, a, yb), bo1 = P(r1, b, yb);
            Quad(t1, bi0, bo0, bo1, bi1, Vector3.down, Top(bi0), Top(bo0), Top(bo1), Top(bi1));
            Vector3 outN = P(1, (a + b) * .5f, 0);
            float u0 = a * r1 / 2f, u1 = b * r1 / 2f;
            Quad(t1, o0, o1, bo1, bo0, outN, new Vector2(u0, 1), new Vector2(u1, 1), new Vector2(u1, 1 - thick / 2f), new Vector2(u0, 1 - thick / 2f));
            if (inner) Quad(t1, i0, i1, bi1, bi0, -outN, new Vector2(u0, 1), new Vector2(u1, 1), new Vector2(u1, 1 - thick / 2f), new Vector2(u0, 1 - thick / 2f));
        }
        // 両端の切り口
        foreach (float a in new[] { 0f, span })
        {
            Vector3 n = a == 0f ? P(1, -Mathf.PI / 2f, 0) : P(1, span + Mathf.PI / 2f, 0);
            Vector3 p0 = P(r0, a, yt), p1 = P(r1, a, yt), p2 = P(r1, a, yb), p3 = P(r0, a, yb);
            Quad(t1, p0, p1, p2, p3, n, new Vector2(r0 / 2f, 1), new Vector2(r1 / 2f, 1), new Vector2(r1 / 2f, 1 - thick / 2f), new Vector2(r0 / 2f, 1 - thick / 2f));
        }
        m.SetVertices(v); m.SetUVs(0, uv);
        m.subMeshCount = 2; m.SetTriangles(t0, 0); m.SetTriangles(t1, 1);
        m.RecalculateNormals(); m.RecalculateTangents();
    }

    /// <summary>縄（線に沿った管。UV：u は長さ、v は周り。縄の絵 1 枚＝周りの長さの 4 倍）。</summary>
    static Mesh RopeMesh(string key, Vector3[] path, float radius, int sides = 10) => Kit.CustomMesh(key, m =>
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var tris = new List<int>();
        float circ = Mathf.PI * 2f * radius, dist = 0f;
        for (int i = 0; i < path.Length; i++)
        {
            if (i > 0) dist += Vector3.Distance(path[i], path[i - 1]);
            Vector3 tangent = (path[Mathf.Min(i + 1, path.Length - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
            Vector3 side = Vector3.Cross(tangent, Vector3.up).normalized;
            Vector3 up = Vector3.Cross(side, tangent);
            for (int s = 0; s <= sides; s++)
            {
                float a = s * Mathf.PI * 2f / sides;
                v.Add(path[i] + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * radius);
                uv.Add(new Vector2(dist / (circ * 4f), (float)s / sides));
            }
        }
        for (int i = 0; i < path.Length - 1; i++)
            for (int s = 0; s < sides; s++)
            {
                int a = i * (sides + 1) + s, b = a + 1, c = a + sides + 1, d = c + 1;
                tris.Add(a); tris.Add(c); tris.Add(b); tris.Add(b); tris.Add(c); tris.Add(d);
            }
        m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tris, 0); m.RecalculateNormals();
    });

    /// <summary>下へとがった岩（上が広い。半径にむらを付けた回転体）。</summary>
    static Mesh RockMesh(string key, float radius, float depth, int seed) => Kit.CustomMesh(key, m =>
    {
        const int sides = 14, rings = 7;
        var rnd = new System.Random(seed);
        var v = new List<Vector3>(); var tris = new List<int>(); var uv = new List<Vector2>();
        var wobble = new float[sides];
        for (int s = 0; s < sides; s++) wobble[s] = .82f + (float)rnd.NextDouble() * .3f;
        for (int r = 0; r <= rings; r++)
        {
            float t = (float)r / rings;
            float rr = radius * Mathf.Pow(1f - t, .8f) * (r == 0 ? 1f : .9f + (float)rnd.NextDouble() * .15f);
            for (int s = 0; s < sides; s++)
            {
                float a = s * Mathf.PI * 2f / sides;
                float w = r == 0 ? 1f : wobble[(s + r) % sides];
                v.Add(new Vector3(Mathf.Cos(a) * rr * w, -t * depth, Mathf.Sin(a) * rr * w));
                uv.Add(new Vector2(s / (float)sides * 3f, t * depth / 2f));
            }
        }
        for (int r = 0; r < rings; r++)
            for (int s = 0; s < sides; s++)
            {
                int a = r * sides + s, b = r * sides + (s + 1) % sides, c = (r + 1) * sides + s, d = (r + 1) * sides + (s + 1) % sides;
                tris.Add(a); tris.Add(b); tris.Add(c); tris.Add(b); tris.Add(d); tris.Add(c);
            }
        // 上のふた
        int center = v.Count; v.Add(Vector3.zero); uv.Add(Vector2.zero);
        for (int s = 0; s < sides; s++) { tris.Add(center); tris.Add((s + 1) % sides); tris.Add(s); }
        m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tris, 0); m.RecalculateNormals();
    });

    // ================================================================ 屋根・四房・ちょうちん
    static void Roof(Transform stage)
    {
        Material wood = T("Wood/wood_dark.mat"), roofMat = Kit.Mat("sumo_roof", "3A2F3E", .2f), purple = Kit.Mat("sumo_curtain", "5B3E86", .1f);
        var roof = Kit.Group(stage, "Tsuriyane", V(0, 7.2f, 0));
        Kit.RBox(roof, "Roof board", V(0, 0, 0), V(8.6f, .22f, 8.6f), .06f, roofMat);
        Kit.RBox(roof, "Roof ridge", V(0, .45f, 0), V(5.6f, .7f, 5.6f), .08f, roofMat);
        Kit.RBox(roof, "Roof cap", V(0, .9f, 0), V(2.2f, .3f, 2.2f), .06f, wood);
        // 幕（屋根のふちの紫の布）
        foreach (var (pos, size) in new[] { (V(0, -.35f, 4.25f), V(8.4f, .5f, .04f)), (V(0, -.35f, -4.25f), V(8.4f, .5f, .04f)), (V(4.25f, -.35f, 0), V(.04f, .5f, 8.4f)), (V(-4.25f, -.35f, 0), V(.04f, .5f, 8.4f)) })
            Kit.Box(roof, "Maku", pos, size, purple);
        // 四房：四すみに色の違う房（青・赤・白・黒）
        var colors = new[] { ("blue", "2F5DA8"), ("red", "B83236"), ("white", "EDE7DA"), ("black", "222028") };
        for (int i = 0; i < 4; i++)
        {
            float x = i == 0 || i == 3 ? -4.1f : 4.1f, z = i < 2 ? 4.1f : -4.1f;
            var mat = Kit.Mat("sumo_fusa_" + colors[i].Item1, colors[i].Item2, .1f);
            Kit.Cyl(roof, "Fusa cord", V(x, -.6f, z), .05f, 1.0f, mat);
            Kit.Lathe(roof, "Fusa", "sumo_fusa", new[] { new Vector2(.02f, 0), new Vector2(.16f, -.12f), new Vector2(.22f, -.6f), new Vector2(.2f, -.9f), new Vector2(0, -.92f) }, V(x, -1.1f, z), mat, default, 16);
        }
        // ちょうちん 4 つ（屋根から吊る。明かりは 2 つだけ）
        Material lantern = Kit.Mat("sumo_lantern", "E9A24A", .2f, emission: "FF9A3C", emissionPower: 1.6f), cap = T("Wood/wood_dark.mat");
        for (int i = 0; i < 4; i++)
        {
            float a = (i * 90f) * Mathf.Deg2Rad;
            var p = V(Mathf.Cos(a) * 3.0f, -1.3f, Mathf.Sin(a) * 3.0f);
            Kit.Cyl(roof, "Lantern cord", p + V(0, .55f, 0), .02f, .7f, cap);
            Kit.Lathe(roof, "Lantern", "sumo_lantern", new[] { new Vector2(.12f, -.25f), new Vector2(.22f, -.15f), new Vector2(.25f, 0), new Vector2(.22f, .15f), new Vector2(.12f, .25f) }, p, lantern, default, 16);
            Kit.Cyl(roof, "Lantern cap", p + V(0, .27f, 0), .26f, .05f, cap);
            Kit.Cyl(roof, "Lantern base", p + V(0, -.27f, 0), .26f, .05f, cap);
        }
        Kit.Lamp(roof, "Lantern light A", V(2.2f, -1.6f, 0), new Color(1f, .74f, .45f), 6f, 14f, true);
        Kit.Lamp(roof, "Lantern light B", V(-2.2f, -1.6f, 0), new Color(1f, .74f, .45f), 6f, 14f);
        // 下からの紫の照り返し（奈落の光）
        Kit.Lamp(stage, "Abyss glow", V(0, -6f, 0), new Color(.6f, .35f, 1f), 4f, 20f);
    }

    // ================================================================ 浮かぶがれき（部屋から落ちてきた家具と岩）
    static void Debris(Transform stage)
    {
        var g = Kit.Group(stage, "Debris");
        Material sofa = T("Fabric/sofa_yellow.mat"), sofaDark = T("Fabric/sofa_yellow_dark.mat"), fridge = T("PaintedMetal/fridge_green.mat"),
            box = T("Cardboard/cardboard.mat"), rock = RockMaterial(), wood = T("Wood/wood_mid.mat");
        // 黄色いソファ（傾いて浮く）
        var s = Kit.Group(g, "Sofa", V(10.5f, 1.4f, 4.5f), 30);
        s.localEulerAngles = V(12, 30, -18);
        Kit.RBox(s, "Seat", V(0, .3f, 0), V(1.9f, .4f, .85f), .12f, sofa);
        Kit.RBox(s, "Back", V(0, .75f, .35f), V(1.9f, .6f, .2f), .1f, sofaDark);
        foreach (float x in new[] { -1f, 1f }) Kit.RBox(s, "Arm", V(x * .95f, .55f, 0), V(.2f, .55f, .85f), .08f, sofaDark);
        // 冷蔵庫
        var f = Kit.Group(g, "Fridge", V(-9.5f, -2.4f, 7.5f), -40);
        f.localEulerAngles = V(-20, -40, 25);
        Kit.RBox(f, "Body", V(0, .8f, 0), V(.7f, 1.6f, .65f), .06f, fridge);
        // ピザの箱と段ボール
        for (int i = 0; i < 5; i++)
        {
            float a = (i * 72f + 20f) * Mathf.Deg2Rad;
            var b = Kit.RBox(g, i % 2 == 0 ? "Pizza box" : "Box", V(Mathf.Cos(a) * (8.5f + i), -1f + i * .9f, Mathf.Sin(a) * (8.5f + i)),
                i % 2 == 0 ? V(.5f, .06f, .5f) : V(.5f, .4f, .45f), .02f, box);
            b.transform.localEulerAngles = V(i * 23f, i * 47f, i * 31f);
        }
        // 椅子
        var c = Kit.Group(g, "Chair", V(-7f, 2.6f, -9f), 70);
        c.localEulerAngles = V(35, 70, 10);
        Kit.RBox(c, "Seat", V(0, .45f, 0), V(.45f, .05f, .45f), .02f, wood);
        Kit.RBox(c, "Back", V(0, .75f, -.2f), V(.45f, .55f, .04f), .02f, wood);
        foreach (float x in new[] { -.19f, .19f }) foreach (float z in new[] { -.19f, .19f }) Kit.Box(c, "Leg", V(x, .22f, z), V(.04f, .45f, .04f), wood);
        // 岩（大小 9 つ）
        for (int i = 0; i < 9; i++)
        {
            float a = (i * 40f + 7f) * Mathf.Deg2Rad, r = 12f + (i % 3) * 5f;
            var rk = Kit.MeshPart(g, "Rock", RockMesh($"sumo_float_rock_{i % 3}", .7f + (i % 3) * .5f, 1.6f + (i % 3), 30 + i % 3), new[] { rock },
                V(Mathf.Cos(a) * r, -3f + (i % 4) * 2.2f, Mathf.Sin(a) * r));
            rk.transform.localEulerAngles = V(0, i * 37f, 0);
        }
    }

    // ================================================================ 奈落：中から見る大きな球（上は紫、下は黒）と、下の光る雲
    static void Abyss(Transform stage)
    {
        // 空の球：Codex の T4（正距円筒）があればそれを。球の UV は正距円筒と同じ並び（u = 経度、v = 緯度）
        var t4 = RoomiesArtImport.Panorama("Assets/_Art/Sumo/sumo_abyss_T4.jpg");
        var sky = Kit.Ball(stage, "Abyss sky", V(0, 0, 0), Vector3.one * 300f, UnlitMaterial("sumo_abyss_sky", t4 != null ? t4 : SkyTexture(), false));
        sky.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        var cloudMesh = Kit.LatheMesh("sumo_cloud_sea", new[] { new Vector2(0, 0), new Vector2(30, 0), new Vector2(70, 0), new Vector2(140, 0) }, 32);
        var clouds = Kit.MeshPart(stage, "Cloud sea", cloudMesh, new[] { UnlitMaterial("sumo_cloud_sea", CloudTexture(), true) }, V(0, -38f, 0), default, 1f, false);
        clouds.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    static Material UnlitMaterial(string name, Texture2D tex, bool transparent)
    {
        string path = $"{MatDir}/{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(mat, path); }
        mat.SetTexture("_BaseMap", tex);
        mat.SetColor("_BaseColor", Color.white);
        mat.SetFloat("_Cull", 0);
        if (transparent)
        {
            mat.SetFloat("_Surface", 1); mat.SetFloat("_Blend", 0);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // ================================================================ テクスチャ（計算で作る。Assets/_Art/Restyle/Textures/sumo_*.png）
    static Material clayMat, rockMat, strawMat;
    // Codex の絵（T1 土・T3 岩）があればそれを、無ければ計算で作った絵を使う
    static Material ClayMaterial()
    {
        if (clayMat != null) return clayMat;
        var t1 = RoomiesArtImport.Surface("Assets/_Art/Sumo/sumo_clay_T1.jpg", 2048);
        return clayMat = t1 != null ? Kit.Mat("sumo_clay", "E6D2BE", .06f, map: t1) : ClayFallback();
    }

    static Material RockMaterial()
    {
        if (rockMat != null) return rockMat;
        var t3 = RoomiesArtImport.Surface("Assets/_Art/Sumo/sumo_rock_T3.jpg", 2048);
        return rockMat = t3 != null ? Kit.Mat("sumo_rock", "C8C2CE", .12f, map: t3, tiling: new Vector2(1.5f, 1.5f)) : RockFallback();
    }

    static Material ClayFallback() => Kit.Mat("sumo_clay", "C9A27A", .06f, map: Kit.Texture("sumo_clay", 512, (u, v) =>
    {
        float n = Kit.Noise(u, v, 8f) * .5f + Kit.Noise(u, v, 30f, 5f) * .3f + Kit.Noise(u, v, 90f, 9f) * .2f;
        float broom = Mathf.Sin((u * 40f + Kit.Noise(u, v, 4f, 2f) * 6f) * Mathf.PI) * .03f;   // ほうきの跡
        float s = .9f + (n - .5f) * .25f + broom;
        return new Color(s, s * .97f, s * .92f, 1f);
    }));

    static Material RockFallback() => Kit.Mat("sumo_rock", "5A4F63", .12f, map: Kit.Texture("sumo_rock", 512, (u, v) =>
    {
        float n = Kit.Noise(u, v, 5f) * .45f + Kit.Noise(u, v, 18f, 3f) * .35f + Kit.Noise(u, v, 60f, 8f) * .2f;
        float crack = Mathf.Abs(Kit.Noise(u, v, 9f, 13f) - .5f) < .02f ? .6f : 1f;
        float s = (.78f + (n - .5f) * .5f) * crack;
        return new Color(s, s, s * 1.05f, 1f);
    }));

    static Texture2D StrawTexture() => Kit.Texture("sumo_straw", 256, (u, v) =>
    {
        float twist = Mathf.Sin((u * 10f + v * 3f) * Mathf.PI * 2f) * .5f + .5f;
        float s = .8f + twist * .2f + (Kit.Noise(u, v, 40f) - .5f) * .1f;
        return new Color(s, s * .95f, s * .8f, 1f);
    });

    static Texture2D SkyTexture() => Kit.Texture("sumo_abyss_sky", 256, (u, v) =>
    {
        // v：0 = 真下、1 = 真上。下は黒、地平のあたりに紫の光、上は濃い紫
        Color deep = new Color(.02f, .01f, .04f), glow = new Color(.45f, .22f, .62f), top = new Color(.13f, .07f, .24f);
        float n = Kit.Noise(u, v, 6f) * .15f;
        Color c = v < .45f ? Color.Lerp(deep, glow, Mathf.Pow(v / .45f, 2.2f)) : Color.Lerp(glow, top, Mathf.Pow((v - .45f) / .55f, .6f));
        return c * (1f + n);
    });

    static Texture2D CloudTexture() => Kit.Texture("sumo_cloud_sea", 256, (u, v) =>
    {
        // v：0 = 真ん中、1 = いちばん外。真ん中が明るく、外は消える。u は角度（もくもくのむら）
        float n = Kit.Noise(u, v, 7f) * .6f + Kit.Noise(u, v, 21f, 4f) * .4f;
        float a = Mathf.Clamp01((1f - v) * 1.4f) * (.35f + n * .65f) * .85f;
        return new Color(.75f, .55f, 1f, a);
    });
}
#endif
