#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 窓から見える部屋を窓ごとに変える（2026/12/09 ゆせさん「窓からの景色が同じすぎる。場所に合う部屋を増やす。カーテンなどで差をつける。電気の消えた部屋も」）。
/// ・部屋の絵は 1 枚の Texture2DArray（T_InteriorRooms）にまとめ、窓ごとに何枚目を使うかと左右反転を選ぶ
/// ・手前の層（カーテン 3 種・ブラインド・レース・すりガラスはシェーダーで描く。植木・ネコ・障子などは T_InteriorOverlays の絵）を窓ごとに選ぶ
/// ・消灯は窓ごとの乱数と、素材の割合（朝 _OffRatioDay・夜 _OffRatioNight。x 家・y 店・z 事務所・w 倉庫）で決まる。割合は素材のインスペクターで直せる
/// ・選んだ値は、まとめたメッシュ（Town houses / Town facades の Combined）の窓の頂点の UV2・UV3 に焼く。素材は 1 つ（M_Interior_Town）
/// ・選び方は Seed で固定（同じ窓は何度押しても同じ）。場所ごとの部屋と層の重みは下の表
/// ・絵が足りない部屋は表から外す（今ある絵だけで回る）。新しい絵を置いたら「3 Houses And Shops」を押し直す
/// ・まとめ直し（Town/9 Combine For Speed）では UV2・UV3 は残る。町を作り直した（1〜3）あとは「3 Houses And Shops」を押し直す
/// ・消灯の窓は、描いた消灯の絵（〇〇_off.png → T_InteriorRoomsOff の同じ番号）を使う。消灯の絵が無い部屋だけシェーダーで暗くする（UV3.w に +16 で印）
/// ・写真は「5 Capture Window Shots」（RoomiesInteriorShots）
/// 警察署（2 Police Station）は前のまま（1 枚の絵の素材。12/10 から BC7 に圧縮した T_〇〇.asset を使う）。シェーダーは RoomiesInteriorVaried.shadergraph（中は RoomiesInteriorVaried.hlsl）。
/// </summary>
internal static class RoomiesInteriorVariety
{
    const string TexDir = "Assets/_Art/Restyle/Interiors/";
    const string OverlayDir = TexDir + "Overlays/";
    const string RoomArrayPath = TexDir + "T_InteriorRooms.asset";
    const string RoomOffArrayPath = TexDir + "T_InteriorRoomsOff.asset";
    const string OverlayArrayPath = TexDir + "T_InteriorOverlays.asset";
    const string MatPath = "Assets/_Materials/Interiors/M_Interior_Town.mat";
    const string GraphPath = "Assets/_Art/Shaders/Interior/RoomiesInteriorVaried.shadergraph";
    const string NeighborhoodPrefab = "Assets/_Prefabs/Environment/RoomiesNeighborhood.prefab";
    const string ReportDir = @"D:\Bonchan\Roomies_save_reports\windows_variety_20261209\";

    /// <summary>絵 1 枚の大きさ（配列の 1 枚。BC7）。元の絵がこれと違えば縮める・広げる。</summary>
    const int SliceSize = 1024;
    /// <summary>窓ごとの選び方の種。変えると全部の窓の組み合わせが変わる。</summary>
    const int Seed = 20261209;

    enum Place { Home = 0, Shop = 1, Office = 2, Storage = 3 }
    enum Spot { HouseDoor, HouseGround, HouseGroundSide, HouseUpper, HouseUpperSide, HouseAttic, WorksShop, WorksStrip, ExpressOffice, ExpressDoor, Other }

    // 層の番号（シェーダーと同じ）
    const int None = 0, Open = 1, Half = 2, Closed = 3, Blinds = 4, Lace = 5, Frosted = 6, Image = 8;

    /// <summary>
    /// 部屋の絵の表。back = 奥の壁の範囲（UV、下が 0）。C_ は 12/8 の絵（測った値は RoomiesInteriorMapping.Rooms）。
    /// D_ は 12/10 に届いた写実寄りの絵（1024×1024。消灯の絵は同じ名前に _off）。範囲は Leica の概算
    /// （Roomies_save_reports/windows_variety_20261209/back_wall_bounds.csv。左・上・右・下を絵の上から測った値）を TopDown で下が 0 に直した物。寝室は目で見て合っていた。
    /// </summary>
    static readonly (string key, string tex, Rect back)[] Rooms =
    {
        ("living_room",  "C_03_living_room",  Rect.zero),
        ("kitchen",      "C_04_kitchen",      Rect.zero),
        ("shop",         "C_05_shop",         Rect.zero),
        ("office",       "C_06_office",       Rect.zero),
        ("warehouse",    "C_07_warehouse",    Rect.zero),
        ("dining",       "D_01_dining",       TopDown(.218f, .28f,  .782f, .71f)),
        ("washitsu",     "D_02_washitsu",     TopDown(.208f, .265f, .792f, .68f)),
        ("entry_hall",   "D_03_entry_hall",   TopDown(.24f,  .27f,  .76f,  .67f)),
        ("bedroom",      "D_04_bedroom",      TopDown(.208f, .285f, .792f, .69f)),
        ("kids_room",    "D_05_kids_room",    TopDown(.19f,  .27f,  .81f,  .70f)),
        ("study",        "D_06_study",        TopDown(.18f,  .28f,  .82f,  .72f)),
        ("teen_room",    "D_07_teen_room",    TopDown(.21f,  .27f,  .79f,  .69f)),
        ("attic",        "D_08_attic",        TopDown(.285f, .305f, .715f, .70f)),
        ("workshop",     "D_09_workshop",     TopDown(.21f,  .295f, .79f,  .75f)),
        ("stockroom",    "D_10_stockroom",    TopDown(.255f, .285f, .745f, .72f)),
        ("break_room",   "D_11_break_room",   TopDown(.22f,  .295f, .78f,  .69f)),
        ("sorting_room", "D_12_sorting_room", TopDown(.21f,  .30f,  .79f,  .69f)),
    };

    /// <summary>絵の上から測った範囲（左・上・右・下）を、UV（下が 0）の範囲にする。</summary>
    static Rect TopDown(float left, float top, float right, float bottom) => Rect.MinMaxRect(left, 1 - bottom, right, 1 - top);

    /// <summary>消灯の絵の名前（点灯の絵の名前 + これ）。無い部屋はシェーダーで暗くする。</summary>
    const string OffSuffix = "_off";

    /// <summary>手前の絵の層の表（透過 PNG。Overlays/ に置く）。</summary>
    static readonly (string key, string tex)[] Overlays =
    {
        ("plant_sill",            "O_01_plant_sill"),
        ("cat_sill",              "O_02_cat_sill"),
        ("shoji",                 "O_03_shoji"),
        ("curtain_floral_open",   "O_04_curtain_floral_open"),
        ("curtain_floral_closed", "O_05_curtain_floral_closed"),
        ("kids_drawings",         "O_06_kids_drawings"),
        ("boxes",                 "O_07_boxes"),
        ("vertical_blinds",       "O_08_vertical_blinds"),
    };

    /// <summary>場所ごとの部屋（重み）。絵の無い部屋は外し、全部無ければ fallback（今ある絵）。</summary>
    static readonly Dictionary<Spot, ((string room, int w)[] pool, string[] fallback, Place place)> RoomPools = new()
    {
        { Spot.HouseDoor,       (new[] { ("entry_hall", 1) }, new[] { "living_room" }, Place.Home) },
        { Spot.HouseGround,     (new[] { ("living_room", 3), ("dining", 2), ("washitsu", 1), ("kitchen", 1) }, new[] { "living_room" }, Place.Home) },
        { Spot.HouseGroundSide, (new[] { ("kitchen", 3), ("dining", 2), ("living_room", 1), ("washitsu", 1) }, new[] { "kitchen" }, Place.Home) },
        { Spot.HouseUpper,      (new[] { ("bedroom", 3), ("kids_room", 2), ("study", 2), ("teen_room", 2), ("living_room", 1) }, new[] { "living_room", "kitchen" }, Place.Home) },
        { Spot.HouseUpperSide,  (new[] { ("bedroom", 2), ("study", 1), ("kids_room", 1), ("teen_room", 1) }, new[] { "living_room", "kitchen" }, Place.Home) },
        { Spot.HouseAttic,      (new[] { ("attic", 3), ("study", 1) }, new[] { "kitchen" }, Place.Home) },
        { Spot.WorksShop,       (new[] { ("shop", 2), ("workshop", 2) }, new[] { "shop" }, Place.Shop) },
        { Spot.WorksStrip,      (new[] { ("stockroom", 1) }, new[] { "office" }, Place.Storage) },
        { Spot.ExpressOffice,   (new[] { ("office", 2), ("break_room", 1) }, new[] { "office" }, Place.Office) },
        { Spot.ExpressDoor,     (new[] { ("sorting_room", 1), ("warehouse", 1) }, new[] { "warehouse" }, Place.Storage) },
        { Spot.Other,           (new[] { ("living_room", 1), ("kitchen", 1) }, new[] { "living_room" }, Place.Home) },
    };

    /// <summary>場所ごとの手前の層（重み）。文字列は Overlays の key（絵が無ければ外す）。</summary>
    static readonly Dictionary<Spot, (object layer, int w)[]> LayerPools = new()
    {
        { Spot.HouseDoor,       new (object, int)[] { (None, 5), (Frosted, 4), (Lace, 1) } },
        { Spot.HouseGround,     new (object, int)[] { (None, 3), (Lace, 3), (Open, 3), (Half, 2), (Closed, 1), (Blinds, 1), ("plant_sill", 2), ("cat_sill", 1), ("curtain_floral_open", 2) } },
        { Spot.HouseGroundSide, new (object, int)[] { (None, 3), (Frosted, 2), (Lace, 2), (Open, 2), (Half, 1), (Blinds, 1), ("plant_sill", 1) } },
        { Spot.HouseUpper,      new (object, int)[] { (None, 2), (Lace, 2), (Open, 2), (Half, 2), (Closed, 3), (Blinds, 2), ("plant_sill", 1), ("cat_sill", 1), ("curtain_floral_open", 1), ("curtain_floral_closed", 2) } },
        { Spot.HouseUpperSide,  new (object, int)[] { (None, 2), (Frosted, 3), (Closed, 2), (Half, 1), (Blinds, 1) } },
        { Spot.HouseAttic,      new (object, int)[] { (None, 3), (Closed, 2), (Half, 1), ("boxes", 1) } },
        { Spot.WorksShop,       new (object, int)[] { (None, 6), (Blinds, 1), ("plant_sill", 1) } },
        { Spot.WorksStrip,      new (object, int)[] { (None, 2), (Blinds, 1), ("boxes", 3) } },
        { Spot.ExpressOffice,   new (object, int)[] { (Blinds, 4), (None, 2), ("vertical_blinds", 2), ("plant_sill", 1) } },
        { Spot.ExpressDoor,     new (object, int)[] { (None, 3), (Frosted, 1), ("boxes", 2) } },
        { Spot.Other,           new (object, int)[] { (None, 3), (Lace, 1), (Open, 1), (Closed, 1) } },
    };

    /// <summary>部屋に合わせて足す層（和室 = 障子、子ども部屋 = 窓の絵）。</summary>
    static readonly Dictionary<string, (object layer, int w)[]> RoomLayerExtras = new()
    {
        { "washitsu",  new (object, int)[] { ("shoji", 6) } },
        { "kids_room", new (object, int)[] { ("kids_drawings", 4) } },
        { "bedroom",   new (object, int)[] { (Closed, 2) } },
    };

    class Win
    {
        public MeshRenderer renderer; public List<int> verts; public Vector3 center, size;
        public int kind; public Spot spot; public string building; public int row;
        public string room; public int slice; public bool flip; public int layer; public string layerName; public float off, seed;
    }

    // ================================================================ メニュー（RoomiesInteriorMapping の「3 Houses And Shops」から呼ぶ）
    internal static void Apply()
    {
        Directory.CreateDirectory(ReportDir);
        var log = new List<string>();
        var rooms = BuildRoomArray(log, out var roomArray, out var roomOffArray);
        var overlays = BuildOverlayArray(log, out var overlayArray);
        var mat = BuildMaterial(roomArray, roomOffArray, overlayArray, overlays.Count, log);

        var root = PrefabUtility.LoadPrefabContents(NeighborhoodPrefab);
        var wins = new List<Win>();
        try
        {
            foreach (var group in new[] { "Town houses", "Town facades" })
            {
                var combined = root.transform.Find(group + "/Combined");
                if (combined == null) { log.Add($"{group}: Combined が無い"); continue; }
                foreach (var r in combined.GetComponentsInChildren<MeshRenderer>(true))
                {
                    int kind = KindFromName(r.name);
                    bool ours = r.sharedMaterial == mat;
                    if (kind < 0 && !ours && !(r.sharedMaterial != null && r.sharedMaterial.name.StartsWith("M_Interior_"))) continue;
                    var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                    if (mesh == null) continue;
                    var old = new List<Vector4>();
                    if (ours) mesh.GetUVs(3, old);
                    foreach (var w in Windows(mesh))
                    {
                        w.renderer = r;
                        w.kind = kind >= 0 ? kind : old.Count == mesh.vertexCount ? Mathf.RoundToInt(old[w.verts[0]].w) % 4 : KindFromMaterial(r.sharedMaterial);
                        Classify(group, w);
                        wins.Add(w);
                    }
                }
            }
            Choose(wins, rooms, overlays);
            Bake(wins, rooms, mat, log);
            PrefabUtility.SaveAsPrefabAsset(root, NeighborhoodPrefab);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
        WriteReport(wins, rooms, overlays, mat, log);
        Debug.Log($"[Interior] 窓 {wins.Count} 枚に部屋を割り当てた（部屋の絵 {rooms.Count} 枚・手前の絵 {overlays.Count} 枚）。報告は {ReportDir}");
    }

    static int KindFromName(string n) =>
        n.Contains("town_home_window_lit") ? 0 : n.Contains("town_home_window_dark") ? 1 : n.Contains("town_shop_interior_lit") ? 2 : -1;

    /// <summary>12/8 の版の素材が付いたまま、まとめ直した物（名前が M_Interior_〇〇）から元の窓の種類を推す。</summary>
    static int KindFromMaterial(Material m)
    {
        string n = m != null ? m.name : "";
        return n.Contains("shop") || n.Contains("warehouse") ? 2 : n.Contains("kitchen") ? 1 : 0;
    }

    // ================================================================ 窓を見つけて場所を決める
    /// <summary>まとめたメッシュの中の窓（つながった三角形の組 = 窓 1 枚の薄い箱）。座標はグループの中の座標。</summary>
    static IEnumerable<Win> Windows(Mesh mesh)
    {
        var v = mesh.vertices; var t = mesh.triangles;
        var p = Enumerable.Range(0, v.Length).ToArray();
        int F(int x) { while (p[x] != x) { p[x] = p[p[x]]; x = p[x]; } return x; }
        var key = new Dictionary<Vector3Int, int>();
        for (int i = 0; i < v.Length; i++)
        {
            var k = Vector3Int.RoundToInt(v[i] * 1000);
            if (key.TryGetValue(k, out int j)) p[F(i)] = F(j); else key[k] = i;
        }
        for (int i = 0; i + 2 < t.Length; i += 3) { int a = F(t[i]); p[F(t[i + 1])] = a; p[F(t[i + 2])] = a; }
        var comps = new Dictionary<int, HashSet<int>>();
        foreach (int i in t) { int r = F(i); if (!comps.TryGetValue(r, out var s)) comps[r] = s = new HashSet<int>(); s.Add(i); }
        foreach (var c in comps.Values)
        {
            var b = new Bounds(v[c.First()], Vector3.zero);
            foreach (int i in c) b.Encapsulate(v[i]);
            yield return new Win { verts = c.ToList(), center = b.center, size = b.size };
        }
    }

    /// <summary>窓の場所（家の玄関・1 階・2 階・屋根裏・横の窓、町工場の店先・明かり取り、配送の事務所・扉）。寸法は RoomiesTownRebuild.Houses / Facades の表。</summary>
    static void Classify(string group, Win w)
    {
        float width = Mathf.Max(w.size.x, w.size.z), h = w.size.y;
        bool side = w.size.x < w.size.z;
        w.row = Mathf.RoundToInt(w.center.y * 2);
        if (group == "Town houses")
        {
            w.building = "house" + Mathf.RoundToInt((w.center.x + 36f) / 7f);
            if (width < .7f && h < .7f) w.spot = Spot.HouseAttic;
            else if (width < .7f && h < 1.1f && w.center.y < 2.5f) w.spot = Spot.HouseDoor;
            else if (w.center.y < 3f) w.spot = side ? Spot.HouseGroundSide : Spot.HouseGround;
            else w.spot = side ? Spot.HouseUpperSide : Spot.HouseUpper;
        }
        else if (group == "Town facades")
        {
            bool express = w.center.x < -17.5f;
            w.building = express ? "express" : "works";
            w.spot = express ? (w.center.y > 3.5f ? Spot.ExpressOffice : Spot.ExpressDoor) : (h < .6f ? Spot.WorksStrip : Spot.WorksShop);
        }
        else { w.building = group; w.spot = Spot.Other; }
    }

    // ================================================================ 選ぶ（種で固定。同じ建物・同じ高さの隣と同じ部屋にならないように）
    static void Choose(List<Win> wins, List<(string key, Rect back, bool hasOff)> rooms, List<string> overlays)
    {
        var roomIndex = rooms.Select((r, i) => (r.key, i)).ToDictionary(x => x.key, x => x.i);
        var last = new Dictionary<string, (string room, int layer)>();
        foreach (var w in wins.OrderBy(w => w.building).ThenBy(w => w.row).ThenBy(w => w.center.x).ThenBy(w => w.center.z))
        {
            var rnd = new System.Random(Hash(w.center));
            var (pool, fallback, _) = RoomPools[w.spot];
            var avail = pool.Where(x => roomIndex.ContainsKey(x.room)).ToArray();
            if (avail.Length == 0) avail = fallback.Where(roomIndex.ContainsKey).Select(x => (x, 1)).ToArray();
            if (avail.Length == 0) avail = new[] { (rooms[0].key, 1) };
            string rowKey = w.building + "/" + w.row;
            last.TryGetValue(rowKey, out var prev);
            string room = Pick(rnd, avail);
            for (int i = 0; i < 4 && room == prev.room && avail.Length > 1; i++) room = Pick(rnd, avail);

            var layers = LayerPools[w.spot].AsEnumerable();
            if (RoomLayerExtras.TryGetValue(room, out var extra)) layers = layers.Concat(extra);
            var layerAvail = layers.Select(x => (code: LayerCode(x.layer, overlays), x.w)).Where(x => x.code >= 0).ToArray();
            int layer = Pick(rnd, layerAvail);
            if (layer == prev.layer && layer != None) layer = Pick(rnd, layerAvail);

            w.room = room; w.slice = roomIndex[room]; w.layer = layer;
            w.layerName = LayerName(layer, overlays);
            w.flip = rnd.NextDouble() < .5;
            w.off = (float)rnd.NextDouble();
            w.seed = (float)rnd.NextDouble() * .998f;
            last[rowKey] = (room, layer);
        }
    }

    static int LayerCode(object layer, List<string> overlays) =>
        layer is int i ? i : overlays.IndexOf((string)layer) is int k && k >= 0 ? Image + k : -1;

    static string LayerName(int code, List<string> overlays) => code switch
    {
        None => "none", Open => "curtain_open", Half => "curtain_half", Closed => "curtain_closed", Blinds => "blinds", Lace => "lace", Frosted => "frosted",
        _ => code >= Image && code - Image < overlays.Count ? overlays[code - Image] : "?",
    };

    static T Pick<T>(System.Random rnd, (T item, int w)[] pool)
    {
        int total = pool.Sum(x => x.w), r = rnd.Next(total);
        foreach (var (item, w) in pool) { if (r < w) return item; r -= w; }
        return pool[0].item;
    }

    static int Hash(Vector3 c)
    {
        unchecked
        {
            int h = Seed;
            h = h * 486187739 + Mathf.RoundToInt(c.x * 100);
            h = h * 486187739 + Mathf.RoundToInt(c.y * 100);
            h = h * 486187739 + Mathf.RoundToInt(c.z * 100);
            return h;
        }
    }

    // ================================================================ 焼く（UV2 = 奥の壁の範囲、UV3 = 絵・層・消灯・場所）
    static void Bake(List<Win> wins, List<(string key, Rect back, bool hasOff)> rooms, Material mat, List<string> log)
    {
        foreach (var g in wins.GroupBy(w => w.renderer))
        {
            var r = g.Key;
            var mesh = r.GetComponent<MeshFilter>().sharedMesh;
            var uv2 = new Vector4[mesh.vertexCount];
            var uv3 = new Vector4[mesh.vertexCount];
            foreach (var w in g)
            {
                var back = rooms[w.slice].back;
                var a = new Vector4(back.xMin, back.yMin, back.xMax, back.yMax);
                int code = (int)RoomPools[w.spot].place * 4 + w.kind + (rooms[w.slice].hasOff ? 16 : 0);
                var b = new Vector4((w.slice + .5f) * (w.flip ? -1 : 1), w.layer + w.seed, w.off, code);
                foreach (int i in w.verts) { uv2[i] = a; uv3[i] = b; }
            }
            mesh.SetUVs(2, uv2);
            mesh.SetUVs(3, uv3);
            EditorUtility.SetDirty(mesh);
            if (r.sharedMaterial != mat) { r.sharedMaterial = mat; EditorUtility.SetDirty(r); }
            log.Add($"{r.name}: 窓 {g.Count()} 枚 -> {mat.name}");
        }
    }

    // ================================================================ 絵の配列と素材
    /// <summary>部屋の絵を Texture2DArray に。今ある絵だけを表の順に入れる。返り値 = 入れた部屋（配列の順）。</summary>
    static List<(string key, Rect back, bool hasOff)> BuildRoomArray(List<string> log, out Texture2DArray array, out Texture2DArray offArray)
    {
        var list = new List<(string key, Rect back, bool hasOff)>();
        var files = new List<string>();
        var offFiles = new List<string>();
        foreach (var (key, tex, back) in Rooms)
        {
            string path = TexDir + tex + ".png";
            if (!File.Exists(path)) { log.Add($"room {key}: {path} が無い（表から外す）"); continue; }
            string off = TexDir + tex + OffSuffix + ".png";
            bool hasOff = File.Exists(off);
            var b = back == Rect.zero ? RoomiesInteriorMapping.Rooms.First(x => x.key == key).back : back;
            list.Add((key, b, hasOff));
            files.Add(path);
            offFiles.Add(hasOff ? off : path);   // 消灯の絵が無い部屋は点灯の絵を入れておく（シェーダーは読まない）
            log.Add($"room {key}: 消灯の絵 {(hasOff ? "あり" : "なし（シェーダーで暗くする）")}");
        }
        array = BuildArray(files, RoomArrayPath, log);
        offArray = list.Any(r => r.hasOff) ? BuildArray(offFiles, RoomOffArrayPath, log) : null;
        return list;
    }

    static List<string> BuildOverlayArray(List<string> log, out Texture2DArray array)
    {
        var keys = new List<string>();
        var files = new List<string>();
        foreach (var (key, tex) in Overlays)
        {
            string path = OverlayDir + tex + ".png";
            if (!File.Exists(path)) { log.Add($"overlay {key}: {path} が無い（表から外す）"); continue; }
            keys.Add(key); files.Add(path);
        }
        array = files.Count > 0 ? BuildArray(files, OverlayArrayPath, log) : null;
        return keys;
    }

    /// <summary>PNG を SliceSize に合わせ、ミップを作って BC7 にし、Texture2DArray のアセットにする。元の絵とサイズが同じなら作り直さない。</summary>
    static Texture2DArray BuildArray(List<string> files, string path, List<string> log)
    {
        var sig = new StringBuilder($"v1 {SliceSize}");
        foreach (var f in files) { var fi = new FileInfo(f); sig.Append($"|{f}:{fi.Length}:{fi.LastWriteTimeUtc.Ticks}"); }
        var existing = AssetDatabase.LoadAssetAtPath<Texture2DArray>(path);
        var importer = existing != null ? AssetImporter.GetAtPath(path) : null;
        if (existing != null && importer != null && importer.userData == sig.ToString()) { log.Add($"{path}: 変わりなし（{files.Count} 枚）"); return existing; }

        var arr = new Texture2DArray(SliceSize, SliceSize, files.Count, TextureFormat.BC7, true, false)
        { filterMode = FilterMode.Trilinear, anisoLevel = 8, wrapMode = TextureWrapMode.Clamp };
        for (int s = 0; s < files.Count; s++)
        {
            var src = new Texture2D(2, 2, TextureFormat.RGBA32, false, false);
            src.LoadImage(File.ReadAllBytes(files[s]));
            if (src.width != src.height) log.Add($"  注意 {files[s]} が正方形でない（{src.width}x{src.height}）。引き伸ばす");
            var tmp = new Texture2D(SliceSize, SliceSize, TextureFormat.RGBA32, true, false);
            tmp.SetPixels32(Resample(src, SliceSize));
            tmp.Apply(true, false);
            EditorUtility.CompressTexture(tmp, TextureFormat.BC7, TextureCompressionQuality.Best);
            for (int m = 0; m < tmp.mipmapCount; m++) arr.SetPixelData(tmp.GetPixelData<byte>(m), m, s);
            log.Add($"  [{s}] {files[s]} {src.width}x{src.height} -> {SliceSize}");
            Object.DestroyImmediate(src); Object.DestroyImmediate(tmp);
        }
        arr.Apply(false, false);
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(arr, path);
        AssetImporter.GetAtPath(path).userData = sig.ToString();
        AssetDatabase.WriteImportSettingsIfDirty(path);
        log.Add($"{path}: 作り直した（{files.Count} 枚）");
        return AssetDatabase.LoadAssetAtPath<Texture2DArray>(path);
    }

    /// <summary>
    /// 1 枚の絵を、まわりにふちの色をのばして 4 の倍数の大きさにし（縮めない）、ミップを作って BC7 の Texture2D アセットにする（12/8 の版の素材用）。
    /// 元の絵とサイズが同じなら作り直さない。src = 元の大きさ、dst = 足したあとの大きさ（足した分は左右・上下に半分ずつ）。
    /// </summary>
    internal static Texture2D BuildPaddedBC7(string png, string path, List<string> log, out Vector2Int src, out Vector2Int dst)
    {
        var img = new Texture2D(2, 2, TextureFormat.RGBA32, false, false);
        img.LoadImage(File.ReadAllBytes(png));
        int sw = img.width, sh = img.height, dw = (sw + 3) / 4 * 4, dh = (sh + 3) / 4 * 4;
        src = new Vector2Int(sw, sh); dst = new Vector2Int(dw, dh);
        var fi = new FileInfo(png);
        string sig = $"pad v1 {fi.Length}:{fi.LastWriteTimeUtc.Ticks}";
        var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (existing != null && AssetImporter.GetAtPath(path)?.userData == sig) { Object.DestroyImmediate(img); log.Add($"{path}: 変わりなし"); return existing; }

        var s = img.GetPixels32();
        var d = new Color32[dw * dh];
        int ox = (dw - sw) / 2, oy = (dh - sh) / 2;
        for (int y = 0; y < dh; y++)
            for (int x = 0; x < dw; x++)
                d[y * dw + x] = s[Mathf.Clamp(y - oy, 0, sh - 1) * sw + Mathf.Clamp(x - ox, 0, sw - 1)];
        var tex = new Texture2D(dw, dh, TextureFormat.RGBA32, true, false) { filterMode = FilterMode.Trilinear, anisoLevel = 8, wrapMode = TextureWrapMode.Clamp };
        tex.SetPixels32(d);
        tex.Apply(true, false);
        EditorUtility.CompressTexture(tex, TextureFormat.BC7, TextureCompressionQuality.Best);
        tex.Apply(false, false);
        Object.DestroyImmediate(img);
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(tex, path);
        AssetImporter.GetAtPath(path).userData = sig;
        AssetDatabase.WriteImportSettingsIfDirty(path);
        log.Add($"{path}: {sw}x{sh} -> {dw}x{dh} BC7（作り直した）");
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    /// <summary>縮めるときは範囲の平均、広げるときは双線形。</summary>
    static Color32[] Resample(Texture2D src, int size)
    {
        var s = src.GetPixels32(); int sw = src.width, sh = src.height;
        var d = new Color32[size * size];
        float fx = (float)sw / size, fy = (float)sh / size;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                if (fx >= 1 && fy >= 1)
                {
                    int x0 = (int)(x * fx), x1 = Mathf.Max(x0 + 1, (int)((x + 1) * fx)), y0 = (int)(y * fy), y1 = Mathf.Max(y0 + 1, (int)((y + 1) * fy));
                    int r = 0, g = 0, b = 0, a = 0, n = 0;
                    for (int yy = y0; yy < y1 && yy < sh; yy++)
                        for (int xx = x0; xx < x1 && xx < sw; xx++) { var c = s[yy * sw + xx]; r += c.r; g += c.g; b += c.b; a += c.a; n++; }
                    d[y * size + x] = new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), (byte)(a / n));
                }
                else
                {
                    float u = Mathf.Clamp((x + .5f) * fx - .5f, 0, sw - 1), v = Mathf.Clamp((y + .5f) * fy - .5f, 0, sh - 1);
                    int u0 = (int)u, v0 = (int)v, u1 = Mathf.Min(u0 + 1, sw - 1), v1 = Mathf.Min(v0 + 1, sh - 1);
                    float tu = u - u0, tv = v - v0;
                    var top = Color32.Lerp(s[v0 * sw + u0], s[v0 * sw + u1], tu);
                    var bot = Color32.Lerp(s[v1 * sw + u0], s[v1 * sw + u1], tu);
                    d[y * size + x] = Color32.Lerp(top, bot, tv);
                }
            }
        return d;
    }

    /// <summary>素材 M_Interior_Town。絵の配列と枚数だけを入れる（ほかの値はインスペクターで直した値を残す。初めて作るときはシェーダーの既定値）。</summary>
    static Material BuildMaterial(Texture2DArray rooms, Texture2DArray roomsOff, Texture2DArray overlays, int overlayCount, List<string> log)
    {
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(GraphPath);
        if (shader == null) throw new System.Exception("RoomiesInteriorVaried.shadergraph が読めない");
        log.Add($"shader {shader.name} error={ShaderUtil.ShaderHasError(shader)}");
        foreach (var msg in ShaderUtil.GetShaderMessages(shader)) log.Add($"  {msg.severity} {msg.message} ({msg.file}:{msg.line})");
        var m = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, MatPath); }
        m.shader = shader;
        m.SetTexture("_RoomArray", rooms);
        m.SetTexture("_RoomOffArray", roomsOff != null ? roomsOff : rooms);
        m.SetTexture("_OverlayArray", overlays);
        m.SetFloat("_OverlayCount", overlayCount);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(m);
        return m;
    }

    // ================================================================ 報告（窓ごとの表と、くり返しの数）
    static void WriteReport(List<Win> wins, List<(string key, Rect back, bool hasOff)> rooms, List<string> overlays, Material mat, List<string> log)
    {
        Vector4 day = mat.GetVector("_OffRatioDay"), night = mat.GetVector("_OffRatioNight");
        float Ratio(Vector4 v, Place p) => p == Place.Home ? v.x : p == Place.Shop ? v.y : p == Place.Office ? v.z : v.w;
        var csv = new List<string> { "building,spot,center_x,center_y,center_z,room,flip,layer,off_morning,off_night" };
        foreach (var w in wins.OrderBy(w => w.building).ThenBy(w => w.row).ThenBy(w => w.center.x))
        {
            var place = RoomPools[w.spot].place;
            csv.Add($"{w.building},{w.spot},{w.center.x:F2},{w.center.y:F2},{w.center.z:F2},{w.room},{(w.flip ? 1 : 0)},{w.layerName},{(w.off < Ratio(day, place) ? 1 : 0)},{(w.off < Ratio(night, place) ? 1 : 0)}");
        }
        File.WriteAllLines(ReportDir + "bake_windows.csv", csv, new UTF8Encoding(true));
        var sum = new List<string> { $"窓 {wins.Count} 枚 / 部屋の絵 {rooms.Count} 枚 / 手前の絵 {overlays.Count} 枚" };
        sum.Add("部屋ごと: " + string.Join(", ", wins.GroupBy(w => w.room).OrderByDescending(g => g.Count()).Select(g => $"{g.Key} {g.Count()}")));
        sum.Add("層ごと: " + string.Join(", ", wins.GroupBy(w => w.layerName).OrderByDescending(g => g.Count()).Select(g => $"{g.Key} {g.Count()}")));
        var looks = wins.GroupBy(w => (w.room, w.flip, w.layerName)).OrderByDescending(g => g.Count()).ToList();
        sum.Add($"見た目の組み合わせ（部屋・反転・層）: {looks.Count} 種、いちばん多い組み合わせ {looks[0].Key} が {looks[0].Count()} 枚");
        sum.Add($"消灯: 朝 {wins.Count(w => w.off < Ratio(day, RoomPools[w.spot].place))} 枚・夜 {wins.Count(w => w.off < Ratio(night, RoomPools[w.spot].place))} 枚" +
                $"（そのうち描いた消灯の絵を使う窓 朝 {wins.Count(w => rooms[w.slice].hasOff && w.off < Ratio(day, RoomPools[w.spot].place))}・夜 {wins.Count(w => rooms[w.slice].hasOff && w.off < Ratio(night, RoomPools[w.spot].place))}）");
        sum.Add("消灯の絵のある部屋: " + string.Join(", ", rooms.Where(r => r.hasOff).Select(r => r.key)));
        File.WriteAllLines(ReportDir + "bake_summary.txt", sum.Concat(new[] { "" }).Concat(log), new UTF8Encoding(true));
    }
}
#endif
