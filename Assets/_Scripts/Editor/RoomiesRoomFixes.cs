#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// 部屋の直し（2026/12/14、Claude）。どれも何度実行しても同じ結果。
///  ・Roomies/Night/Fix Fridge Facing … 冷蔵庫の扉を部屋の内側へ向ける（置いてある冷蔵庫を回すだけ。ほかの家電は触らない）
///  ・Roomies/Mansion/5 Job Flyer As Wall Poster … 部屋の真ん中に浮いていた「怪しい館」の看板をやめ、南の壁に額入りのチラシを貼る。
///    受付の仕組み（MansionJob・NetworkObject・当たり判定・Anchor_Return）はそのまま。見た目は Visual/Placeholder の中だけ。
///    チラシの絵は Codex 製（D:/Bonchan/Roomies_review_20261214/flyer/flyer_final.png）を Assets/_Art/Room/Flyer に取り込む。
/// </summary>
internal static class RoomiesRoomFixes
{
    // ---------------- 冷蔵庫
    // NightFridge.prefab は扉がローカルの −Z 側（RoomiesNightPrefabRestyle の作り）。前は 180° で置いていたので扉が北の壁（約 0.2m 先）を向いていた。
    // 0° にすると扉が南（部屋の内側）を向き、背中が北の壁に付く。
    internal const float FridgeYaw = 0f;

    [MenuItem("Roomies/Night/Fix Fridge Facing")]
    internal static void FixFridgeFacing()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var fridge = Object.FindAnyObjectByType<NightFridge>(FindObjectsInactive.Include);
        if (fridge == null) { Debug.LogError("[Room] 冷蔵庫（NightFridge）が見つかりません。GameRoom を開いてください。"); return; }
        var t = fridge.transform;
        Undo.RecordObject(t, "Fix fridge facing");
        t.rotation = Quaternion.Euler(0f, FridgeYaw, 0f);
        EditorSceneManager.MarkSceneDirty(fridge.gameObject.scene);
        Debug.Log($"[Room] 冷蔵庫の向きを {FridgeYaw}° にしました（扉が部屋の内側）。位置 {t.position}");
    }

    // ---------------- 館のチラシ
    const string FlyerSource = "D:/Bonchan/Roomies_review_20261214/flyer/flyer_final.png";
    const string FlyerSourceFlat = "D:/Bonchan/Roomies_review_20261214/flyer/flyer_final_flat.png";
    const string FlyerDir = "Assets/_Art/Room/Flyer";
    const string FlyerTex = FlyerDir + "/mansion_flyer.png";
    const string FlyerTexFlat = FlyerDir + "/mansion_flyer_flat.png";
    const string FlyerMatDir = "Assets/_Materials/Room";
    const string JobFlyerPrefab = "Assets/_Prefabs/Mansion/JobFlyer.prefab";

    // 南の壁（面は z=13.91）、ベランダの出口（x 19.5〜21）の左。床 y=3.3。向きは 180°（正面＝ローカル −Z が部屋の内側 +Z）
    static readonly Vector3 PosterRoot = new Vector3(17.6f, 3.3f, 13.915f);
    const float PosterYaw = 180f;
    // チラシの大きさ（A 判の比 1:1.414）と、貼る高さ（ルート＝床から）
    const float PaperW = .62f, PaperH = .877f, CenterY = 1.6f;

    [MenuItem("Roomies/Mansion/5 Job Flyer As Wall Poster")]
    internal static void BuildPoster()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        Directory.CreateDirectory(FlyerDir);
        Directory.CreateDirectory(FlyerMatDir);
        if (File.Exists(FlyerSource)) File.Copy(FlyerSource, FlyerTex, true);
        if (File.Exists(FlyerSourceFlat)) File.Copy(FlyerSourceFlat, FlyerTexFlat, true);
        AssetDatabase.ImportAsset(FlyerTex);
        AssetDatabase.ImportAsset(FlyerTexFlat);
        var imp = AssetImporter.GetAtPath(FlyerTex) as TextureImporter;
        if (imp == null) { Debug.LogError("[Room] チラシの絵がありません：" + FlyerSource); return; }
        imp.textureType = TextureImporterType.Default; imp.sRGBTexture = true; imp.maxTextureSize = 2048;
        imp.mipmapEnabled = true; imp.anisoLevel = 4; imp.wrapMode = TextureWrapMode.Clamp;
        imp.textureCompression = TextureImporterCompression.CompressedHQ;
        imp.SaveAndReimport();

        var paper = Mat("flyer_mansion", m =>
        {
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(FlyerTex));
            m.SetFloat("_Smoothness", .12f);
        });
        var frame = Mat("flyer_frame_wood", m =>
        {
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Art/Mansion/Office/office_wood_albedo.png"));
            var n = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Art/Mansion/Office/office_wood_normal.png");
            if (n != null) { m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP"); }
            m.SetColor("_BaseColor", new Color(.72f, .58f, .46f));
            m.SetFloat("_Smoothness", .32f);
        });
        var cork = Mat("flyer_cork", m => { m.SetColor("_BaseColor", new Color(.58f, .42f, .27f)); m.SetFloat("_Smoothness", .05f); });
        var pin = Mat("flyer_pin_red", m => { m.SetColor("_BaseColor", new Color(.78f, .12f, .12f)); m.SetFloat("_Smoothness", .7f); });
        var brass = Mat("flyer_pin_brass", m => { m.SetColor("_BaseColor", new Color(.8f, .66f, .35f)); m.SetFloat("_Metallic", .9f); m.SetFloat("_Smoothness", .6f); });

        var root = PrefabUtility.LoadPrefabContents(JobFlyerPrefab);
        try
        {
            var visual = root.transform.Find("Visual") ?? new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            var holder = visual.Find("Placeholder") ?? new GameObject("Placeholder").transform;
            holder.SetParent(visual, false);
            for (int i = holder.childCount - 1; i >= 0; i--) Object.DestroyImmediate(holder.GetChild(i).gameObject);
            var sign = root.transform.Find("Anchor_Sign");
            if (sign != null) Object.DestroyImmediate(sign.gameObject);

            // 正面はローカル −Z（部屋の内側）。z=0 が壁の面
            float bw = PaperW + .12f, bh = PaperH + .12f, depth = .035f;
            Cube(holder, "Cork board", new Vector3(0, CenterY, -depth * .5f), new Vector3(bw - .06f, bh - .06f, depth), cork);
            float t = .045f, fd = .05f;
            Cube(holder, "Frame top", new Vector3(0, CenterY + bh * .5f - t * .5f, -fd * .5f), new Vector3(bw, t, fd), frame);
            Cube(holder, "Frame bottom", new Vector3(0, CenterY - bh * .5f + t * .5f, -fd * .5f), new Vector3(bw, t, fd), frame);
            Cube(holder, "Frame left", new Vector3(-bw * .5f + t * .5f, CenterY, -fd * .5f), new Vector3(t, bh - 2 * t, fd), frame);
            Cube(holder, "Frame right", new Vector3(bw * .5f - t * .5f, CenterY, -fd * .5f), new Vector3(t, bh - 2 * t, fd), frame);
            // チラシ（わずかに右へ傾けて、ピンで留めた感じ）
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.name = "Flyer paper";
            quad.transform.SetParent(holder, false);
            quad.transform.localPosition = new Vector3(0, CenterY, -depth - .002f);
            quad.transform.localRotation = Quaternion.Euler(0, 0, -1.2f);   // Quad の表は −Z
            quad.transform.localScale = new Vector3(PaperW, PaperH, 1);
            var qr = quad.GetComponent<MeshRenderer>();
            qr.sharedMaterial = paper; qr.shadowCastingMode = ShadowCastingMode.Off;
            foreach (var p in new[] { new Vector2(-.27f, .4f), new Vector2(.27f, .4f), new Vector2(-.26f, -.4f), new Vector2(.27f, -.41f) })
            {
                Sphere(holder, "Pin head", new Vector3(p.x, CenterY + p.y, -depth - .012f), .022f, p.y > 0 ? pin : brass);
            }

            var col = root.GetComponent<BoxCollider>();
            if (col != null) { col.center = new Vector3(0, CenterY, -.03f); col.size = new Vector3(bw, bh, .08f); }
            PrefabUtility.SaveAsPrefabAsset(root, JobFlyerPrefab);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }

        // シーンの看板を壁へ移す
        var job = Object.FindObjectsByType<MansionJob>(FindObjectsInactive.Include).FirstOrDefault(j => j.gameObject.scene.name == "GameRoom");
        if (job == null) { Debug.LogError("[Room] GameRoom に MansionJob が見つかりません。"); return; }
        Undo.RecordObject(job.transform, "Move job flyer");
        job.transform.SetPositionAndRotation(PosterRoot, Quaternion.Euler(0, PosterYaw, 0));
        EditorSceneManager.MarkSceneDirty(job.gameObject.scene);
        Debug.Log($"[Room] 館のチラシを南の壁に貼りました（{PosterRoot}）。GameRoom を保存してください。");
    }

    static Material Mat(string name, System.Action<Material> setup)
    {
        string path = $"{FlyerMatDir}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        if (m == null) { m = new Material(lit); AssetDatabase.CreateAsset(m, path); }
        m.shader = lit;
        m.SetColor("_BaseColor", Color.white); m.SetFloat("_Metallic", 0); m.SetFloat("_Smoothness", .2f);
        setup(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    static void Cube(Transform parent, string name, Vector3 pos, Vector3 size, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos; go.transform.localScale = size;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }

    static void Sphere(Transform parent, string name, Vector3 pos, float d, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos; go.transform.localScale = Vector3.one * d;
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off;
    }
    // ---------------- 長い名前（Steam の名前は最大 32 文字）
    internal const float LongNameMinFont = 14f;

    /// <summary>ゲームオーバー画面の「いちばん稼いだ人／使った人」の欄で、長い名前を縮めて収める下限を下げる（プレハブだけを直す）。</summary>
    [MenuItem("Roomies/UI/Fit Long Names (Game Over)")]
    internal static void FitGameOverNames()
    {
        const string path = "Assets/_Prefabs/UI/GameOverScreen.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var screen = root.GetComponentInChildren<GameOverScreen>(true);
            var so = new SerializedObject(screen);
            int n = 0;
            foreach (var field in new[] { "topEarnerValueLabel", "topSpenderValueLabel" })
            {
                var label = so.FindProperty(field).objectReferenceValue as TMPro.TextMeshProUGUI;
                if (label == null) continue;
                label.enableAutoSizing = true;
                label.fontSizeMin = LongNameMinFont;
                n++;
            }
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Debug.Log($"[Room] ゲームオーバー画面の名前の欄 {n} つを、{LongNameMinFont}pt まで縮めて収めるようにしました。");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
    // ---------------- トラックの荷台（CargoBed）
    /// <summary>配達のトラックと館のトラックの根元に CargoBed を付け、荷台のトリガーを渡す。何度実行しても同じ結果。</summary>
    [MenuItem("Roomies/Delivery/4 Add Cargo Bed (no damage on truck)")]
    internal static void AddCargoBeds()
    {
        foreach (var path in new[] { "Assets/_Prefabs/Delivery/DeliveryTruck.prefab", "Assets/_Prefabs/Mansion/MansionTruck.prefab" })
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var zone = root.GetComponentsInChildren<Collider>(true).Where(c => c.isTrigger).OrderByDescending(c => c.transform == root.transform).FirstOrDefault();
                var bed = root.GetComponent<CargoBed>() ?? root.AddComponent<CargoBed>();
                bed.EditorSetZone(zone);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                Debug.Log($"[Delivery] {path}: CargoBed（荷台のトリガー {(zone != null ? zone.name : "なし")}）");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}
#endif
