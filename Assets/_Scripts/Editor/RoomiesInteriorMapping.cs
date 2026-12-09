#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 窓から見える部屋（interior mapping。2026/12/08 ゆせさんの依頼 #12）。
/// シェーダーは Shader Graph の Assets/_Art/Shaders/Interior/RoomiesInterior.shadergraph（中の計算は同じフォルダの RoomiesInterior.hlsl。Custom Function）。
/// 部屋の絵は Codex の画像生成（Assets/_Art/Restyle/Interiors/。絵は加工しない。奥の壁の範囲は絵ごとに Rooms の表の rect で合わせる）。
/// 素材は Assets/_Materials/Interiors/M_Interior_〇〇.mat（町の素材のキー interior_〇〇 で引ける：RoomiesTownMaterials）。
/// 本物の室内がある建物（カジノ・コンビニ・メインの家）には使わない。
///  1 Build Materials   … 絵の取り込みと素材
///  2 Police Station    … 警察署のまとめたメッシュの窓（明るい窓 = 受付、暗い窓 = 事務室）
///  3 Houses And Shops  … 町の家・店の並び・配送の建物。12/9 から窓ごとに部屋・カーテン・消灯を変える（RoomiesInteriorVariety）
/// </summary>
internal static class RoomiesInteriorMapping
{
    const string TexDir = "Assets/_Art/Restyle/Interiors/";
    const string MatDir = "Assets/_Materials/Interiors/";    const string GraphPath = "Assets/_Art/Shaders/Interior/RoomiesInterior.shadergraph";
    const string NeighborhoodPrefab = "Assets/_Prefabs/Environment/RoomiesNeighborhood.prefab";
    const string Report = @"D:\Bonchan\Roomies_save_reports\design_20261208\interior_check.txt";

    internal struct Room { public string key, tex; public Rect back; public float emission, albedo, depth; }
    /// <summary>部屋の表。back = 絵の中の奥の壁の範囲（UV、下が 0）。生成した絵から測った値（中央の 25〜75% から少しずれる絵がある）。警察署の 2 枚は 12/8 夜に描き込んだ版へ差し替え、測り直した。</summary>
    internal static readonly Room[] Rooms =
    {
        new Room { key = "police_reception", tex = "C_01_police_reception", back = Rect.MinMaxRect(.254f, .295f, .748f, .738f), emission = .75f, albedo = .45f, depth = 3f },
        new Room { key = "police_office",    tex = "C_02_police_office",    back = Rect.MinMaxRect(.254f, .280f, .748f, .739f), emission = .3f,  albedo = .4f,  depth = 3f },
        new Room { key = "living_room",      tex = "C_03_living_room",      back = Rect.MinMaxRect(.277f, .342f, .723f, .703f), emission = .75f, albedo = .45f, depth = 3.2f },
        new Room { key = "kitchen",          tex = "C_04_kitchen",          back = Rect.MinMaxRect(.237f, .288f, .766f, .734f), emission = .3f,  albedo = .4f,  depth = 3f },
        new Room { key = "shop",             tex = "C_05_shop",             back = Rect.MinMaxRect(.283f, .258f, .722f, .699f), emission = .9f,  albedo = .45f, depth = 3.5f },
        new Room { key = "office",           tex = "C_06_office",           back = Rect.MinMaxRect(.251f, .336f, .747f, .722f), emission = .35f, albedo = .4f,  depth = 3f },
        new Room { key = "warehouse",        tex = "C_07_warehouse",        back = Rect.MinMaxRect(.301f, .308f, .700f, .695f), emission = .6f,  albedo = .45f, depth = 3.5f },
    };

    /// <summary>町の素材のキー interior_〇〇 から素材を引く（RoomiesTownMaterials から呼ぶ）。</summary>
    internal static Material Material(string key)
    {
        var room = Rooms.First(r => r.key == key);
        string path = MatDir + "M_Interior_" + room.key + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        BuildMaterials();
        return AssetDatabase.LoadAssetAtPath<Material>(path);
    }

    [MenuItem("Roomies/Art/Interior/1 Build Materials")]
    internal static void BuildMaterials()
    {
        Directory.CreateDirectory(MatDir);
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(GraphPath);
        if (shader == null) throw new System.Exception("RoomiesInterior.shadergraph が読めない");
        var log = new List<string> { $"shader {shader.name} error={ShaderUtil.ShaderHasError(shader)}" };
        foreach (var msg in ShaderUtil.GetShaderMessages(shader)) log.Add($"  {msg.severity} {msg.message} ({msg.file}:{msg.line})");
        foreach (var room in Rooms)
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + room.tex + ".png");
            if (t != null) log.Add($"  before import {room.tex}: {t.width}x{t.height} {t.format} filter={t.filterMode} aniso={t.anisoLevel}");
        }
        foreach (var room in Rooms)
        {
            string texPath = TexDir + room.tex + ".png";
            // 取り込みの設定（2026/12/10 Leica「1 枚約 8MB は重い。なるべく圧縮」）：
            // 12/8 は 1254 の絵を元の大きさのまま取り込んでいて、圧縮されず RGBA32（ミップ込み約 8MB）だった。
            // この Unity では 2 のべき乗でない大きさ（4 の倍数の 1256 にしても）は、ミップ付きの BC7 にならず RGBA32 のままだった（12/10 に batchmode で確かめた）。
            // いまは 2 のべき乗の 1024 に縮めて（範囲は比率なので変わらない）、高品質の圧縮（BC7）・ミップあり・トライリニア＋異方性 8（ミップ込み約 1.4MB）。
            // 町の家と店の新しい絵（1024）と同じ大きさ。警察署以外の 5 枚の素材は、12/9 から町では使っていない（RoomiesInteriorVariety の配列）。
            var imp = (TextureImporter)AssetImporter.GetAtPath(texPath);
            var ps = imp.GetDefaultPlatformTextureSettings();
            if (imp.maxTextureSize != 1024 || !imp.mipmapEnabled || imp.textureCompression != TextureImporterCompression.CompressedHQ || ps.maxTextureSize != 1024
                || imp.npotScale != TextureImporterNPOTScale.ToNearest || imp.filterMode != FilterMode.Trilinear || imp.anisoLevel != 8 || imp.wrapMode != TextureWrapMode.Clamp)
            {
                imp.textureType = TextureImporterType.Default;
                imp.npotScale = TextureImporterNPOTScale.ToNearest;
                imp.maxTextureSize = 1024;
                imp.textureCompression = TextureImporterCompression.CompressedHQ;
                imp.mipmapEnabled = true;
                imp.filterMode = FilterMode.Trilinear;
                imp.anisoLevel = 8;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.sRGBTexture = true;
                ps.maxTextureSize = 1024; ps.textureCompression = TextureImporterCompression.CompressedHQ; ps.compressionQuality = 100;
                imp.SetPlatformTextureSettings(ps);
                imp.SaveAndReimport();
            }
            var packed = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            Rect back = room.back;
            string path = MatDir + "M_Interior_" + room.key + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            m.SetTexture("_RoomTex", packed);
            m.SetVector("_BackRect", new Vector4(back.xMin, back.yMin, back.xMax, back.yMax));
            m.SetFloat("_RoomDepth", room.depth);
            m.SetColor("_Tint", Color.white);
            m.SetFloat("_Albedo", room.albedo);
            m.SetFloat("_Emission", room.emission);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(m);
            log.Add($"{room.key}: {path} tex {packed.width}x{packed.height} {packed.format} mips={packed.mipmapCount} back {back}");
        }
        AssetDatabase.SaveAssets();
        File.WriteAllLines(Report, log);
    }

    [MenuItem("Roomies/Art/Interior/2 Police Station")]
    internal static void ApplyPolice() => Apply(new Dictionary<string, (string lit, string dark, string shop)>
    {
        { "Town jail", ("police_reception", "police_office", null) },
    });

    /// <summary>
    /// 町の家と店の並びの窓。2026/12/09 から窓ごとに部屋・カーテン・消灯を変える版（RoomiesInteriorVariety。素材は M_Interior_Town 1 つ）。
    /// 12/8 の版（明るい窓 = 居間、暗い窓 = 台所 のように素材で分ける）に戻すときは ApplyOthersSingle。
    /// </summary>
    [MenuItem("Roomies/Art/Interior/3 Houses And Shops")]
    internal static void ApplyOthers() => RoomiesInteriorVariety.Apply();

    internal static void ApplyOthersSingle() => Apply(new Dictionary<string, (string lit, string dark, string shop)>
    {
        { "Town houses", ("living_room", "kitchen", "shop") },
        { "Town facades", ("office", "office", "shop") },
    });

    // 警察署の正面の窓の範囲（Town jail の中の座標。RoomiesTownRebuild.JailStation の正面の窓 x 3.9〜11.8・y 1.15〜2.45、
    // ガラスの板は正面の壁の内側の面 z 13.5 から 3〜5cm 外）。枠・格子は別の素材なので、ここではガラスの板の三角形だけが入る
    static readonly Bounds PoliceFrontGlass = new Bounds(new Vector3(7.85f, 1.8f, 13.46f), new Vector3(8.2f, 1.4f, .12f));

    /// <summary>
    /// 警察署の正面の窓のガラス（部屋の絵の板）を、まとめたメッシュから外す（12/9 ゆせさん「正面からの格子は警察署の外から覗きたいからテクスチャいらない」）。
    /// 格子の窓の奥は面会の廊下、入口の横の細い窓の奥は待合室（どちらも本物の室内）。横と裏の窓、ほかの建物の窓は変えない。
    /// メッシュのアセットをその場で書き換える（町のプレハブとシーンの参照は変わらない）。何度押しても同じ結果。
    /// 表（JailStation の正面の窓）も glass 無しにしたので、Rebuild/1 Jail で作り直したときも同じになる。
    /// </summary>
    [MenuItem("Roomies/Art/Interior/4 Police Front Windows See-Through")]
    internal static void PoliceFrontSeeThrough()
    {
        var root = PrefabUtility.LoadPrefabContents(NeighborhoodPrefab);
        try
        {
            var jail = root.transform.Find("Town jail");
            var combined = jail != null ? jail.Find("Combined") : null;
            if (combined == null) { Debug.LogWarning("[Interior] Town jail/Combined が無い"); return; }
            int total = 0;
            var done = new HashSet<Mesh>();
            foreach (var mf in combined.GetComponentsInChildren<MeshFilter>(true))
            {
                var r = mf.GetComponent<MeshRenderer>();
                var mesh = mf.sharedMesh;
                if (r == null || mesh == null || r.sharedMaterial == null || !r.sharedMaterial.name.StartsWith("M_Interior_police")) continue;
                if (!done.Add(mesh)) continue;
                var m = jail.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                var local = mesh.vertices.Select(p => m.MultiplyPoint3x4(p)).ToArray();
                int removed = 0;
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    var tris = mesh.GetTriangles(sub);
                    var keep = new List<int>(tris.Length);
                    for (int i = 0; i + 2 < tris.Length; i += 3)
                    {
                        if (PoliceFrontGlass.Contains(local[tris[i]]) && PoliceFrontGlass.Contains(local[tris[i + 1]]) && PoliceFrontGlass.Contains(local[tris[i + 2]])) { removed++; continue; }
                        keep.Add(tris[i]); keep.Add(tris[i + 1]); keep.Add(tris[i + 2]);
                    }
                    if (keep.Count != tris.Length) mesh.SetTriangles(keep, sub, false);
                }
                if (removed > 0) { mesh.RecalculateBounds(); EditorUtility.SetDirty(mesh); }
                total += removed;
                Debug.Log($"[Interior] {mf.name} ({r.sharedMaterial.name}): mesh {AssetDatabase.GetAssetPath(mesh)} から正面の窓の三角形 {removed} を外した");
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[Interior] 警察署の正面の窓：{total} 三角形を外した（0 ならもう外してある）");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    /// <summary>
    /// 町のプレハブの、まとめたメッシュ（グループ/Combined）の窓の素材を部屋の素材に替える。
    /// 窓は town_home_window_lit・town_home_window_dark・town_shop_interior_lit の物。何度実行しても同じ結果。
    /// 配送の建物（ROOMIES EXPRESS。x &lt; -17.5）の店のガラスは倉庫にする。
    /// </summary>
    static void Apply(Dictionary<string, (string lit, string dark, string shop)> groups)
    {
        BuildMaterials();
        var log = File.Exists(Report) ? File.ReadAllLines(Report).ToList() : new List<string>();
        var root = PrefabUtility.LoadPrefabContents(NeighborhoodPrefab);
        try
        {
            foreach (var kv in groups)
            {
                var combined = root.transform.Find(kv.Key + "/Combined");
                if (combined == null) { log.Add($"{kv.Key}: Combined not found"); continue; }
                foreach (var r in combined.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var name = r.name;
                    string room = name.Contains("town_home_window_lit") || name.Contains("M_Interior_" + kv.Value.lit) ? kv.Value.lit
                        : name.Contains("town_home_window_dark") || name.Contains("M_Interior_" + kv.Value.dark) ? kv.Value.dark
                        : name.Contains("town_shop_interior_lit") && kv.Value.shop != null ? (r.bounds.center.x < -17.5f ? "warehouse" : kv.Value.shop)
                        : null;
                    if (room == null) continue;
                    var mat = Material(room);
                    if (r.sharedMaterial != mat) { r.sharedMaterial = mat; EditorUtility.SetDirty(r); }
                    log.Add($"{kv.Key}/{name} -> {mat.name} (center {r.bounds.center})");
                }
            }
            PrefabUtility.SaveAsPrefabAsset(root, NeighborhoodPrefab);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        File.WriteAllLines(Report, log);
    }
}
#endif
