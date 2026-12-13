#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Tpl = RoomiesMaterialFinishBuilder.Tpl;

/// <summary>
/// ショップの家具の見た目を、Blender で作った形に差し替える（2026/12/05 ゆせさん「家具ローポリじゃない？」）。実行時には動かない。
///   Roomies/Furniture/1 Rebuild Looks   … Assets/_Art/Furniture/Models/&lt;id&gt;.fbx がある家具だけ、
///        Resources/RoomiesArt/Furniture/&lt;id&gt;.prefab の見た目の子（前の箱と円柱）を、その形 1 つ（子「Model」）に置き換える。
///        一番上の当たり判定の箱・向き・原点は変えない。形は前の見た目の大きさに合わせ、底の高さをそろえる。
///   Roomies/Furniture/2 Shots (before|after) … 家具を 1 つずつ同じ角度で撮る（Logs/RoomiesFinish/furniture/）。
/// 形は ArtSource/Furniture/blender/build_furniture.py（Blender 5.3 をコマンドで動かす）、ラベルの絵は ArtSource/Furniture/make_furniture_textures.py。
/// 材質は形の材質の枠の名前（fx_〇〇）で決める（下の表）。ふつうの面は部屋と同じテンプレの子（凹凸・ラフネス入り、物体の座標で模様を貼る）、
/// ラベル・看板・光る面は URP Lit（Assets/_Materials/Furniture/）。
/// </summary>
internal static class RoomiesFurnitureArtBuilder
{
    const string PrefabDir = "Assets/Resources/RoomiesArt/Furniture";
    const string ModelDir = "Assets/_Art/Furniture/Models";
    const string TexDir = "Assets/_Art/Furniture/Textures";
    const string MatDir = "Assets/_Materials/Furniture";
    const string ShotDir = "Logs/RoomiesFinish/furniture";

    static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

    // ================================================================ 材質の表（枠の名前 → 材質）
    static Material MatFor(string slot)
    {
        string s = slot.Replace("fx_", "");
        if (s.StartsWith("can") && int.TryParse(s.Substring(3), out int ci)) return Textured("furn_can" + ci, "can_" + ci, .55f, .35f);
        switch (s)
        {
            // 貯金箱（陶器）
            case "ceramic": return V(Tpl.Ceramic, "furn_pig_ceramic", "F3A3B6");
            case "ceramic_dark": return V(Tpl.Ceramic, "furn_pig_ceramic_dark", "DB7B93");
            case "eye": return V(Tpl.Ceramic, "furn_eye_black", "121216", m => m.SetFloat("_Smoothness", .85f));
            case "white": return V(Tpl.Ceramic, "furn_white", "FFFFFF");
            case "blush": return V(Tpl.Ceramic, "furn_blush", "FF7F9C");
            case "paint": return V(Tpl.Ceramic, "furn_paint_white", "FFF4EA");
            case "gold": return V(Tpl.Metal, "furn_gold", "E4B64A", m => m.SetFloat("_Smoothness", .7f));
            case "dark": return V(Tpl.Plastic, "furn_dark", "1B1B20");
            // 自販機
            case "body": return V(Tpl.PaintedMetal, "furn_vend_red", "C9343D");
            case "trim": return V(Tpl.PaintedMetal, "furn_vend_trim", "E9E9ED");
            case "trim_dark": return V(Tpl.Plastic, "furn_vend_dark", "25262C");
            case "shelf": return V(Tpl.Metal, "furn_shelf", "C8CAD0");
            case "chrome": return V(Tpl.Metal, "furn_chrome", "DADCE2", m => m.SetFloat("_Smoothness", .8f));
            case "cap": return V(Tpl.Plastic, "furn_cap_red", "E04848");
            case "pet": return V(Tpl.Plastic, "furn_pet_clear", "CDE8F5", m => m.SetFloat("_Smoothness", .85f));
            case "flap": return V(Tpl.Plastic, "furn_flap", "2B2D32");
            case "light": return Glow("furn_vend_backlight", "F4F8FF", 1.4f);
            case "button": return Glow("furn_vend_button", "8FD4FF", 2.2f);
            case "display": return Glow("furn_vend_display", "4CFF8A", 1.8f);
            case "card": return Glow("furn_vend_card", "5C8CFF", 1.2f);
            case "header": return Textured("furn_vend_header", "vend_header", .4f, 0, 1.6f);
            case "side": return Textured("furn_vend_side", "vend_side", .35f, .05f);
            case "price": return Textured("furn_vend_price", "vend_price", .3f, 0, .6f);
            case "glass": return Glass();
            case "glass_tint": return Glass();
            case "red": return V(Tpl.PaintedMetal, "furn_red", "D8202A");
            case "light_panel": return Glow("furn_backlight", "F4F8FF", 1.2f);
            // エナドリ冷蔵庫
            case "fridge": return V(Tpl.PaintedMetal, "furn_fridge_black", "1E1F24");
            case "fridge_header": return Textured("furn_fridge_header", "fridge_header", .4f, 0, 1.8f);
            case "ecan0": return Textured("furn_ecan0", "ecan_0", .55f, .4f);
            case "ecan1": return Textured("furn_ecan1", "ecan_1", .55f, .4f);
            case "ecan2": return Textured("furn_ecan2", "ecan_2", .55f, .4f);
            // コーヒーメーカー
            case "cm_body": return V(Tpl.Plastic, "furn_cm_body", "2A2B30", m => m.SetFloat("_Smoothness", .6f));
            case "coffee": return V(Tpl.Plastic, "furn_coffee", "3A1E0E", m => m.SetFloat("_Smoothness", .9f));
            case "cm_button": return Glow("furn_cm_button", "4FC8FF", 2f);
            case "cm_display": return Glow("furn_cm_display", "6CFF9A", 1.6f);
            // まねきねこ
            case "cushion": return V(Tpl.Fabric, "furn_cat_cushion", "C42634");
            case "cat": return V(Tpl.Ceramic, "furn_cat_white", "FBF8F1");
            case "cat_pink": return V(Tpl.Ceramic, "furn_cat_pink", "FF9DB0");
            case "cat_spot": return V(Tpl.Ceramic, "furn_cat_spot", "3A2E2A");
            case "gold_dark": return V(Tpl.Metal, "furn_gold_dark", "9C7420", m => m.SetFloat("_Smoothness", .6f));
            // ミラーボール
            case "mirror": return V(Tpl.Metal, "furn_mirror", "E6EAF2", m => { m.SetFloat("_Smoothness", .95f); m.SetFloat("_Metallic", 1f); });
            case "grout": return V(Tpl.Plastic, "furn_grout", "2A2B30");
            // アーケード台
            case "arcade_side": return V(Tpl.Wood, "furn_arcade_side", "4B2A8C");
            case "arcade_body": return V(Tpl.Wood, "furn_arcade_body", "17171D");
            case "arcade_dark": return V(Tpl.Plastic, "furn_arcade_dark", "0E0E12");
            case "coin_glow": return Glow("furn_arcade_coin", "FF8A1E", 2.2f);
            case "btn0": return Glow("furn_arcade_btn_red", "FF3B3B", .8f);
            case "btn1": return Glow("furn_arcade_btn_blue", "3B9BFF", .8f);
            case "btn2": return Glow("furn_arcade_btn_yellow", "FFD93B", .8f);
            case "arcade_screen": return Textured("furn_arcade_screen", "arcade_screen", .8f, 0, 1.3f);
            case "arcade_marquee": return Textured("furn_arcade_marquee", "arcade_marquee", .4f, 0, 1.8f);
            // かべ掛け時計
            case "clock_rim": return V(Tpl.Wood, "furn_clock_rim", "8A5A34");
            case "clock_face": return Textured("furn_clock_face", "clock_face", .3f, 0);
            // ベッド
            case "bed_wood": return V(Tpl.Wood, "furn_bed_wood", "9C6B45");
            case "bed_pad": return V(Tpl.Fabric, "furn_bed_pad", "D9C8B4");
            case "sheet": return V(Tpl.Fabric, "furn_bed_sheet", "F4F4F2");
            case "duvet": return V(Tpl.Fabric, "furn_bed_duvet", "7FA0D8");
            case "duvet_light": return V(Tpl.Fabric, "furn_bed_duvet_light", "E6EDF8");
            case "pillow": return V(Tpl.Fabric, "furn_bed_pillow", "FAFAF8");
            // トランポリン
            case "tramp_frame": return V(Tpl.Metal, "furn_tramp_frame", "A7ABB3");
            case "tramp_mat": return V(Tpl.Fabric, "furn_tramp_mat", "141416");
            case "tramp_pad": return V(Tpl.Plastic, "furn_tramp_pad", "2F7DF0");
            // 配達端末
            case "term_dark": return V(Tpl.Plastic, "furn_term_dark", "202228");
            case "term_body": return V(Tpl.PaintedMetal, "furn_term_body", "E6E7EA");
            case "term_screen": return Textured("furn_term_screen", "term_screen", .8f, 0, 1.3f);
            case "term_key": return V(Tpl.Plastic, "furn_term_key", "CFD1D6");
            case "term_lamp": return Glow("furn_term_lamp", "FFA21E", 2.2f);
            case "term_accent": return V(Tpl.PaintedMetal, "furn_term_accent", "FF7A1A");
            case "paper": return V(Tpl.Paper, "furn_paper", "FFFDF6");
            // げんかんマット
            case "mat_rubber": return V(Tpl.Rubber, "furn_mat_rubber", "1E1E1E");
            case "mat_coir": return V(Tpl.Fabric, "furn_mat_coir", "A97B4A");
            case "mat_print": return Textured("furn_mat_print", "mat_print", .1f, 0);
        }
        Debug.LogWarning("[Furniture] 材質の表に無い枠：" + slot);
        return V(Tpl.Plastic, "furn_unknown", "B0B0B0");
    }

    static Material V(Tpl t, string name, string hex, Action<Material> extra = null) =>
        RoomiesMaterialFinishBuilder.Variant(t, name, Hex(hex), extra, "Furniture");

    static Material Lit(string name)
    {
        Directory.CreateDirectory(MatDir);
        string path = $"{MatDir}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.shader = Shader.Find("Universal Render Pipeline/Lit");
        return m;
    }

    static Material Textured(string name, string tex, float smooth, float metal, float emission = 0)
    {
        var m = Lit(name);
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/{tex}.png");
        m.SetTexture("_BaseMap", t);
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
        if (emission > 0)
        {
            m.EnableKeyword("_EMISSION"); m.SetTexture("_EmissionMap", t); m.SetColor("_EmissionColor", Color.white * emission);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        else { m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); }
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material Glow(string name, string hex, float power)
    {
        var m = Lit(name);
        var c = Hex(hex);
        m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", .5f); m.SetFloat("_Metallic", 0);
        m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * power);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material Glass()
    {
        var m = Lit("furn_glass");
        m.SetColor("_BaseColor", new Color(.75f, .88f, 1f, .16f));
        m.SetFloat("_Smoothness", .95f); m.SetFloat("_Metallic", 0);
        m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0);
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(m);
        return m;
    }

    static void ImportTextures()
    {
        // Blender や絵の道具で書き直したファイルを先に読み込む（エディタが前に出ていないと自動では読み込まれない）
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        foreach (var path in Directory.GetFiles(TexDir, "*.png"))
        {
            var imp = AssetImporter.GetAtPath(path.Replace('\\', '/')) as TextureImporter;
            if (imp == null || (imp.maxTextureSize == 1024 && imp.mipmapEnabled && imp.anisoLevel == 4)) continue;
            imp.textureType = TextureImporterType.Default; imp.maxTextureSize = 1024; imp.mipmapEnabled = true; imp.anisoLevel = 4;
            imp.wrapMode = TextureWrapMode.Repeat; imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
        }
    }

    static GameObject ImportModel(string id)
    {
        string path = $"{ModelDir}/{id}.fbx";
        var imp = AssetImporter.GetAtPath(path) as ModelImporter;
        if (imp == null) return null;
        if (imp.importAnimation || imp.addCollider || imp.isReadable || imp.meshCompression != ModelImporterMeshCompression.Off || imp.importCameras || imp.importLights)
        {
            imp.importAnimation = false; imp.addCollider = false; imp.isReadable = false; imp.importCameras = false; imp.importLights = false;
            imp.meshCompression = ModelImporterMeshCompression.Off;
            imp.animationType = ModelImporterAnimationType.None;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    // ================================================================ 1. 見た目を差し替える
    [MenuItem("Roomies/Furniture/1 Rebuild Looks")]
    internal static void RebuildLooks()
    {
        ImportTextures();
        int n = 0;
        foreach (var fbx in Directory.GetFiles(ModelDir, "*.fbx"))
        {
            string id = Path.GetFileNameWithoutExtension(fbx);
            string prefabPath = $"{PrefabDir}/{id}.prefab";
            var model = ImportModel(id);
            if (model == null || AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null) { Debug.LogWarning("[Furniture] 形かプレハブが無い：" + id); continue; }
            var mf = model.GetComponentInChildren<MeshFilter>();
            var mr = model.GetComponentInChildren<MeshRenderer>();
            if (mf == null || mr == null) { Debug.LogWarning("[Furniture] 形にメッシュが無い：" + id); continue; }

            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                // 前の見た目の大きさ（ルートから見た箱）。もう差し替えてあれば、そのときに覚えた箱
                var fit = root.transform.Find("Model") == null ? LocalBounds(root.transform) : Remembered(root);
                foreach (Transform c in root.transform.Cast<Transform>().ToArray()) Object.DestroyImmediate(c.gameObject);

                var go = new GameObject("Model", typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(root.transform, false);
                go.GetComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                var r = go.GetComponent<MeshRenderer>();
                r.sharedMaterials = mr.sharedMaterials.Select(m => MatFor(m != null ? m.name : "")).ToArray();
                r.shadowCastingMode = ShadowCastingMode.On;
                // 前の見た目の箱に入るいちばん大きな大きさ（縦横の比は変えない）、底と真ん中をそろえる
                Bounds mb = mf.sharedMesh.bounds;
                Vector3 mt = Vector3.Scale(mb.size, model.transform.localScale);
                float scale = Mathf.Min(fit.size.x / Mathf.Max(1e-4f, mb.size.x), Mathf.Min(fit.size.y / Mathf.Max(1e-4f, mb.size.y), fit.size.z / Mathf.Max(1e-4f, mb.size.z)));
                go.transform.localScale = Vector3.one * scale;
                Vector3 c0 = mb.center * scale;
                go.transform.localPosition = new Vector3(fit.center.x - c0.x, fit.min.y - (mb.min.y * scale), fit.center.z - c0.z);
                // 次に作り直すときのため、前の見た目の箱を覚えておく
                var mark = new GameObject("Fit box (editor)");
                mark.transform.SetParent(root.transform, false);
                mark.transform.localPosition = fit.center; mark.transform.localScale = fit.size;
                mark.tag = "EditorOnly";
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                n++;
                Debug.Log($"[Furniture] {id}: {mf.sharedMesh.vertexCount} verts, {mf.sharedMesh.subMeshCount} materials, fit {fit.size} scale {scale:0.000}");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"[Furniture] LOOKS OK ({n})");
    }

    static Bounds LocalBounds(Transform root)
    {
        var rs = root.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) return new Bounds(Vector3.zero, Vector3.one * .5f);
        Bounds b = default; bool first = true;
        foreach (var r in rs)
        {
            var lb = r.localBounds;
            var m = root.worldToLocalMatrix * r.transform.localToWorldMatrix;
            foreach (var corner in Corners(lb))
            {
                var p = m.MultiplyPoint3x4(corner);
                if (first) { b = new Bounds(p, Vector3.zero); first = false; } else b.Encapsulate(p);
            }
        }
        return b;
    }

    static Bounds Remembered(GameObject root)
    {
        var mark = root.transform.Find("Fit box (editor)");
        return mark != null ? new Bounds(mark.localPosition, mark.localScale) : LocalBounds(root.transform);
    }

    static IEnumerable<Vector3> Corners(Bounds b)
    {
        for (int i = 0; i < 8; i++)
            yield return b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
    }

    // ================================================================ 2. 写真（前と後を同じ角度で）
    internal static void Shots(string prefix)
    {
        Directory.CreateDirectory(ShotDir);
        foreach (var path in Directory.GetFiles(PrefabDir, "*.prefab"))
        {
            string id = Path.GetFileNameWithoutExtension(path);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path.Replace('\\', '/'));
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                var b = LocalBounds(go.transform);
                var floor = GameObject.CreatePrimitive(PrimitiveType.Quad);
                SceneManager.MoveGameObjectToScene(floor, scene);
                floor.transform.SetPositionAndRotation(new Vector3(0, b.min.y, 0), Quaternion.Euler(90, 0, 0));
                floor.transform.localScale = Vector3.one * 20;
                floor.GetComponent<Renderer>().sharedMaterial = RoomiesMaterialFinishBuilder.Variant(Tpl.Wood, "floor_planks_preview", new Color(.62f, .42f, .28f), null, "Furniture");
                AddLight(scene, LightType.Directional, new Vector3(45, 150, 0), 1.25f, new Color(1f, .95f, .88f));
                AddLight(scene, LightType.Directional, new Vector3(20, -40, 0), .45f, new Color(.75f, .82f, 1f));
                float size = b.size.magnitude;
                Vector3 target = b.center;
                Vector3 eye = target + new Vector3(.75f, .5f, 1.3f).normalized * size * 1.6f;
                RoomiesArtAudit.Render(scene, eye, target, $"furn_{prefix}_{id}", null, 900, 900);
                File.Copy($"Temp/RoomiesArt/furn_{prefix}_{id}.png", $"{ShotDir}/{prefix}_{id}.png", true);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
        Debug.Log("[Furniture] SHOTS OK " + prefix);
    }

    static void AddLight(Scene scene, LightType type, Vector3 euler, float intensity, Color color)
    {
        var l = new GameObject("Light").AddComponent<Light>();
        SceneManager.MoveGameObjectToScene(l.gameObject, scene);
        l.type = type; l.intensity = intensity; l.color = color; l.shadows = LightShadows.Soft;
        l.transform.rotation = Quaternion.Euler(euler);
    }

    [MenuItem("Roomies/Furniture/2 Shots (before)")] static void ShotsBefore() => Shots("before");
    [MenuItem("Roomies/Furniture/2 Shots (after)")] static void ShotsAfter() => Shots("after");
}
#endif
