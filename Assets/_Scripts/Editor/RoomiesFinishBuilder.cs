#if UNITY_EDITOR
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Kit = RoomiesRestyleKit;

/// <summary>
/// 仮の見た目の残り（2026/12/02 の調査の「仮の見た目」）を本番の見た目にする配置ツール（2026/12/04）。実行時には動かない。何度実行しても同じ結果。
///   Roomies/Finish/1 Closet Look        … Facilities/CharacterCloset.prefab の Visual（角の丸い洋服だんす。扉・鏡板・取っ手・台輪・笠木）
///   Roomies/Finish/2 Paper Bag Look     … Smuggling/PaperBag_Placeholder.prefab の Visual/ModelRoot/Bag（口を折ったクラフト紙の袋）
///   Roomies/Finish/3 Breaker Look       … Night/HouseBreaker.prefab（分電盤。小さなブレーカーの列と、Pivot_Lever の下で倒れる主レバー）
///   Roomies/Finish/4 Delivery Yard      … 開いている GameRoom の配達所：水色の箱を隠し、コンクリートの床・白線・荷物置き場の字・小物。
///                                          町のプレハブ（RoomiesNeighborhood）の英語の看板を日本語に、トラックに隠れていた看板を上へ
///   Roomies/Finish/All                  … 1〜4 を順に
/// 形と寸法はこのファイルの数字。材質は部屋と町のテンプレの子（Assets/_Materials/Templates/Variants）と、配達所の床だけ Restyle の素材。
/// メッシュは部屋の作り直しと同じ RestyleMeshes.asset（RoomiesRestyleKit）。プレハブの決まり（ルートに仕組み・Visual に見た目）は変えない。
/// </summary>
internal static class RoomiesFinishBuilder
{
    const string ClosetPath = "Assets/_Prefabs/Facilities/CharacterCloset.prefab";
    const string BagPath = "Assets/_Prefabs/Smuggling/PaperBag_Placeholder.prefab";
    const string BreakerPath = "Assets/_Prefabs/Night/HouseBreaker.prefab";
    const string TownPath = "Assets/_Prefabs/Environment/RoomiesNeighborhood.prefab";
    const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/MPLUSU-Black SDF.asset";

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    static Material T(string relative)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Materials/Templates/Variants/" + relative);
        if (m == null) Debug.LogWarning("[Finish] 材質が無い：" + relative);
        return m;
    }

    [MenuItem("Roomies/Finish/All")]
    internal static void All()
    {
        Closet();
        PaperBag();
        Breaker();
        DeliveryYard();
    }

    /// <summary>プレハブを開いて、Visual の中を作り直して保存する。</summary>
    static void EditPrefab(string path, System.Action<GameObject> edit)
    {
        var root = PrefabUtility.LoadPrefabContents(path);
        bool wasStatic = Kit.MarkStatic;
        Kit.MarkStatic = false;
        try
        {
            Kit.Begin();
            edit(root);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            AssetDatabase.SaveAssets();
            Debug.Log("[Finish] " + path);
        }
        finally
        {
            Kit.MarkStatic = wasStatic;
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static Transform ClearChild(Transform parent, string name)
    {
        var t = parent.Find(name);
        if (t == null) { t = new GameObject(name).transform; t.SetParent(parent, false); }
        foreach (Transform c in t.Cast<Transform>().ToArray()) Object.DestroyImmediate(c.gameObject);
        return t;
    }

    static void NoShadow(GameObject go) => go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

    // ================================================================ 1. クローゼット
    // ルートは箱の真ん中（高さ 2.1 の真ん中）、正面は -Z（前からのまま。シーンの置き方を変えないため）。当たり判定はルートの箱（1.8×2.1×0.72）
    [MenuItem("Roomies/Finish/1 Closet Look")]
    internal static void Closet() => EditPrefab(ClosetPath, root =>
    {
        var visual = ClearChild(root.transform, "Visual");
        Material body = T("Wood/ClosetBody.mat"), door = T("Wood/ClosetDoor.mat"), handle = T("Metal/ClosetHandle.mat"),
            dark = T("Wood/wood_dark.mat"), back = T("Wood/wood_back.mat");
        var g = Kit.Group(visual, "Wardrobe");

        // 台輪（少し引っ込める）・本体・笠木（少し張り出す）
        Kit.RBox(g, "Plinth", V(0, -1.0f, .02f), V(1.70f, .10f, .62f), .02f, dark);
        Kit.RBox(g, "Carcass", V(0, -.015f, 0), V(1.80f, 1.87f, .70f), .03f, body);
        Kit.RBox(g, "Crown", V(0, .975f, -.01f), V(1.90f, .09f, .76f), .035f, body);
        Kit.RBox(g, "Crown lip", V(0, .925f, -.005f), V(1.84f, .03f, .73f), .012f, dark);
        // 扉 2 枚（真ん中に細い溝）と、それぞれに上下 2 つの鏡板
        foreach (float s in new[] { -1f, 1f })
        {
            float x = s * .445f;
            Kit.RBox(g, s < 0 ? "Door L" : "Door R", V(x, -.02f, -.365f), V(.865f, 1.76f, .035f), .012f, door);
            foreach (float y in new[] { .41f, -.45f })
            {
                Kit.RBox(g, "Door panel", V(x, y, -.387f), V(.66f, y > 0 ? .74f : .70f, .016f), .02f, door);
                Kit.RBox(g, "Panel bead", V(x, y, -.384f), V(.70f, (y > 0 ? .74f : .70f) + .04f, .008f), .006f, dark);
            }
            // 取っ手（縦の棒と、2 つの足）
            float hx = s * .075f;
            Kit.RBox(g, "Handle bar", V(hx, .02f, -.425f), V(.022f, .30f, .022f), .011f, handle);
            foreach (float hy in new[] { -.11f, .15f })
                Kit.RBox(g, "Handle post", V(hx, hy, -.405f), V(.016f, .016f, .04f), .006f, handle);
            // 蝶番（外側のふち）
            foreach (float hy in new[] { -.7f, .65f })
                Kit.Cyl(g, "Hinge", V(s * .885f, hy, -.37f), .018f, .09f, handle);
        }
        // 真ん中の合わせ目と、上の飾りの溝
        NoShadow(Kit.Box(g, "Door gap", V(0, -.02f, -.383f), V(.008f, 1.74f, .004f), dark));
        NoShadow(Kit.Box(g, "Crown groove", V(0, .955f, -.388f), V(1.80f, .012f, .006f), dark));
        // 背板（壁側から見えたとき用）
        NoShadow(Kit.Box(g, "Back", V(0, -.015f, .352f), V(1.76f, 1.83f, .006f), back));
        // 上に箱を 2 つ（部屋の生活感。当たり判定なし）
        var box = T("Cardboard/cardboard.mat");
        Kit.RBox(g, "Box on top", V(-.42f, 1.14f, .02f), V(.52f, .24f, .44f), .015f, box);
        Kit.RBox(g, "Box on top small", V(.18f, 1.10f, .06f), V(.34f, .16f, .30f), .012f, box);

        // 前の仮の部品（Body・LeftDoor など）に付いていた当たり判定は Visual ごと消えた。ルートの箱の当たり判定はそのまま
    });

    // ================================================================ 2. 紙袋（闇バイトの荷物）
    // ルートは袋の真ん中。持つときに SmugglingPlayer が 0.32 倍で手元に出す（前の仮の箱 0.75×1.0×0.36 と同じ大きさ）
    [MenuItem("Roomies/Finish/2 Paper Bag Look")]
    internal static void PaperBag() => EditPrefab(BagPath, root =>
    {
        var visual = root.transform.Find("Visual");
        if (visual == null) { visual = new GameObject("Visual").transform; visual.SetParent(root.transform, false); }
        // 前の仮の箱は消す（AGENTS.md：本物を入れるときは Placeholder を消す）
        var old = visual.Find("Placeholder");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var modelRoot = visual.Find("ModelRoot");
        if (modelRoot == null) { modelRoot = new GameObject("ModelRoot").transform; modelRoot.SetParent(visual, false); }
        var bag = ClearChild(modelRoot, "Bag");
        Material kraft = T("Cardboard/cardboard.mat"), kraftDark = T("Cardboard/cardboard_dark.mat"), tape = T("Plastic/tape.mat"), ink = T("Paper/page_ink.mat");
        // 胴は Codex の S3（紙袋の前の面。make_story_art.py が切り出す）。しわの入ったクラフト紙を、箱の各面に 1 枚ずつ
        var s3 = RoomiesArtImport.Surface("Assets/_Art/Delivery/paperbag_S3.jpg", 1024, false);
        Material bagFace = s3 != null ? Kit.Mat("paperbag_kraft", "FFFFFF", .08f, map: s3) : kraft;
        // 横・上・底は無地のクラフト色（紙の絵を箱の 1 面ずつに縮めて貼ると、細い横の面が木目のように見えたため）
        Material plain = Kit.Mat("paperbag_plain", "B98A5C", .08f), plainDark = Kit.Mat("paperbag_plain_dark", "9C7046", .08f);

        Kit.RBox(bag, "Body", V(0, -.07f, 0), V(.72f, .86f, .34f), .03f, plain);
        // 前と後ろの面にだけ、しわの入った紙の絵（薄い板）
        foreach (float z in new[] { -.1715f, .1715f })
            NoShadow(Kit.Box(bag, z < 0 ? "Front paper" : "Back paper", V(0, -.07f, z), V(.68f, .82f, .003f), bagFace, V(0, z < 0 ? 0 : 180, 0)));
        Kit.RBox(bag, "Bottom", V(0, -.49f, 0), V(.70f, .03f, .32f), .01f, plainDark);
        // 口：2 回折り返した帯と、上の丸まったふち
        Kit.RBox(bag, "Fold 1", V(0, .38f, -.01f), V(.73f, .12f, .30f), .02f, plain, V(-6, 0, 0));
        Kit.RBox(bag, "Fold 2", V(0, .45f, -.035f), V(.72f, .08f, .22f), .02f, plainDark, V(-14, 0, 0));
        Kit.Cyl(bag, "Rolled lip", V(0, .49f, -.05f), .07f, .72f, plain, V(0, 0, 90));
        // 横のまち（縦の折り目）と、前の折り目
        foreach (float s in new[] { -1f, 1f })
            NoShadow(Kit.Box(bag, "Gusset crease", V(s * .362f, -.07f, 0), V(.006f, .82f, .02f), plainDark));
        NoShadow(Kit.Box(bag, "Front crease", V(0, -.40f, -.174f), V(.66f, .008f, .004f), plainDark));
        // 口を止めたテープと、黒いマジックの印（中身は分からない）
        Kit.RBox(bag, "Tape", V(0, .44f, -.12f), V(.16f, .20f, .012f), .004f, tape, V(-14, 0, 0));
        NoShadow(Kit.Box(bag, "Marker X1", V(-.05f, .02f, -.175f), V(.22f, .022f, .003f), ink, V(0, 0, 35)));
        NoShadow(Kit.Box(bag, "Marker X2", V(-.05f, .02f, -.175f), V(.22f, .022f, .003f), ink, V(0, 0, -35)));

        // SmugglingAppearance：仮の見た目は無くなった（ModelRoot に本物がある＝夜の仮の材質の切り替えもしない）
        var appearance = root.GetComponent<SmugglingAppearance>();
        if (appearance != null)
        {
            var so = new SerializedObject(appearance);
            so.FindProperty("modelRoot").objectReferenceValue = modelRoot;
            so.FindProperty("placeholder").objectReferenceValue = null;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    });

    // ================================================================ 3. ブレーカー（分電盤）
    // ルートは箱の真ん中、正面は -Z（壁は +Z 側）。主レバーは Pivot_Lever（ルート直下、y .04・z -.02）の下の Visual で倒れる
    [MenuItem("Roomies/Finish/3 Breaker Look")]
    internal static void Breaker() => EditPrefab(BreakerPath, root =>
    {
        var visual = ClearChild(root.transform, "Visual");
        Material shell = T("PaintedMetal/Town/cream.mat"), face = T("Plastic/plastic_white.mat"), black = T("Plastic/plastic_black.mat"),
            grey = T("Metal/metal_grey.mat"), red = T("Plastic/red.mat"), yellow = T("Plastic/yellow.mat");

        var g = Kit.Group(visual, "Panel");
        Kit.RBox(g, "Shell", V(0, 0, .062f), V(.40f, .52f, .115f), .02f, shell);
        Kit.RBox(g, "Front plate", V(0, .02f, .002f), V(.34f, .40f, .012f), .012f, face);
        // 小さなブレーカーの列（6 つ）。白いつまみが上（入っている）
        for (int i = 0; i < 6; i++)
        {
            float x = -.12f + i * .048f;
            Kit.RBox(g, "Branch breaker", V(x, -.09f, -.012f), V(.042f, .085f, .026f), .006f, black);
            Kit.RBox(g, "Branch toggle", V(x, -.072f, -.03f), V(.016f, .026f, .014f), .004f, face);
        }
        // 名前の札（字は小さな板。文字は入れない）と、黄色い注意のシール
        NoShadow(Kit.Box(g, "Label strip", V(0, -.15f, -.0005f), V(.29f, .022f, .003f), face));
        Kit.RBox(g, "Caution sticker", V(.11f, .17f, -.004f), V(.07f, .045f, .004f), .004f, yellow);
        // 主レバーの台（動かない）
        Kit.RBox(g, "Main housing", V(-.07f, .06f, -.012f), V(.12f, .15f, .028f), .01f, grey);
        // 上の配線の管
        Kit.Cyl(g, "Conduit", V(0, .33f, .06f), .05f, .14f, grey);

        // 主レバー：Pivot_Lever/Visual の中（スクリプトは Pivot_Lever だけを倒す）。前の Visual/Lever は動かない位置にあったので、こちらへ移した
        var pivot = root.transform.Find("Pivot_Lever");
        if (pivot == null) { pivot = new GameObject("Pivot_Lever").transform; pivot.SetParent(root.transform, false); }
        pivot.localPosition = V(-.07f, .04f, -.03f);
        var leverVisual = ClearChild(pivot, "Visual");
        Kit.RBox(leverVisual, "Lever", V(0, .045f, -.012f), V(.05f, .09f, .03f), .012f, red);
        Kit.RBox(leverVisual, "Lever grip", V(0, .09f, -.02f), V(.06f, .025f, .04f), .01f, red);

        var hb = root.GetComponent<HouseBreaker>();
        if (hb != null)
        {
            var so = new SerializedObject(hb);
            so.FindProperty("leverPivot").objectReferenceValue = pivot;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    });

    /// <summary>
    /// GameRoom に置いてあるブレーカーの向きを直す（2026/12/04）。前の仮の箱では裏表が分からず、正面（レバーのある -Z）が家の外を向いて置かれていた。
    /// 正面が部屋の中（いちばん近い SpawnPoint）の方を向いていなければ、箱が同じ所を占めたまま 180° 回す。向いていれば何もしない。
    /// </summary>
    [MenuItem("Roomies/Finish/5 Breaker Faces Room (Open Scene)")]
    internal static void BreakerFacesRoom()
    {
        Scene scene = SceneManager.GetSceneByName("GameRoom");
        if (!scene.IsValid() || !scene.isLoaded) { Debug.LogWarning("[Finish] GameRoom を開いて実行する"); return; }
        Physics.SyncTransforms();
        foreach (var hb in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<HouseBreaker>(true)))
        {
            var t = hb.transform;
            Vector3 front = -t.forward;
            var room = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<SpawnPoint>(true))
                .OrderBy(s => (s.transform.position - t.position).sqrMagnitude).FirstOrDefault();
            if (room == null) { Debug.LogWarning("[Finish] SpawnPoint が無いので、ブレーカーの向きは直さない"); continue; }
            Vector3 toRoom = Vector3.ProjectOnPlane(room.transform.position - t.position, Vector3.up);
            if (Vector3.Dot(front, toRoom) >= 0f) { Debug.Log("[Finish] ブレーカーは部屋の方を向いている（そのまま）：" + t.position); continue; }
            Undo.RecordObject(t, "Breaker faces room");
            Vector3 newPos = t.TransformPoint(new Vector3(0, 0, .12f));   // 箱（ローカル z 0〜0.12）が同じ所を占める位置
            t.SetPositionAndRotation(newPos, t.rotation * Quaternion.Euler(0, 180f, 0));
            EditorUtility.SetDirty(t);
            Debug.Log($"[Finish] ブレーカーの正面が部屋の外を向いていたので 180° 回した → {newPos}");
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    // ================================================================ 4. 配達所
    [MenuItem("Roomies/Finish/4 Delivery Yard")]
    internal static void DeliveryYard()
    {
        Scene scene = SceneManager.GetSceneByName("GameRoom");
        if (!scene.IsValid() || !scene.isLoaded) { Debug.LogWarning("[Finish] GameRoom を開いて実行する"); return; }
        var zone = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<DeliveryZone>(true)).FirstOrDefault();
        if (zone == null) { Debug.LogWarning("[Finish] DeliveryZone が無い"); return; }

        // 水色の箱（配達ゾーンの判定の箱の見た目）を隠す。判定はそのまま
        var zoneRenderer = zone.GetComponent<MeshRenderer>();
        if (zoneRenderer != null) { Undo.RecordObject(zoneRenderer, "Hide delivery zone box"); zoneRenderer.enabled = false; }

        Vector3 c = zone.transform.position;
        Vector3 size = zone.transform.lossyScale;
        float ground = c.y - size.y * .5f;

        bool wasStatic = Kit.MarkStatic;
        Kit.MarkStatic = true;
        try
        {
            Kit.Begin();
            var old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Roomies_DeliveryYard");
            if (old != null) Object.DestroyImmediate(old);
            var yard = new GameObject("Roomies_DeliveryYard");
            SceneManager.MoveGameObjectToScene(yard, scene);
            yard.transform.position = new Vector3(c.x, ground, c.z);
            yard.isStatic = true;
            var y = yard.transform;

            float w = size.x + .4f, d = size.z + .4f;
            // 床：Codex の S2（タイヤの跡・油じみ・角の黄色い線）を床 1 枚に 1 回だけ（くり返すと黄色い線の継ぎ目が出るため）。無ければ計算の絵を 2m ごと
            var s2 = RoomiesArtImport.Surface("Assets/_Art/Delivery/yard_floor_S2.jpg", 2048, false);
            var concrete = s2 != null
                ? Kit.Mat("yard_concrete", "FFFFFF", .08f, 0, map: s2, tiling: Vector2.one)
                : Kit.Mat("yard_concrete", "B9B5AD", .08f, 0, map: ConcreteTexture(), tiling: new Vector2(w / 2f, d / 2f));
            Material paintY = T("Asphalt/Town/mustard.mat"), paintW = Kit.Mat("yard_paint_white", "E9E6DC", .1f);
            Material wood = T("Wood/Town/town_deck_wood.mat"), box = T("Cardboard/cardboard.mat"), cone = T("Plastic/orange.mat"),
                coneWhite = T("Plastic/plastic_white.mat"), kerb = T("Concrete/Town/town_curb_granite.mat");

            // 床（当たり判定なし。歩くのは前からの地面）。ふちの縁石
            NoShadow(Kit.Box(y, "Slab", V(0, .02f, 0), V(w, .04f, d), concrete));
            foreach (float s in new[] { -1f, 1f })
            {
                Kit.Box(y, "Kerb", V(s * (w / 2 + .08f), .05f, 0), V(.16f, .1f, d + .32f), kerb);
                Kit.Box(y, "Kerb", V(0, .05f, s * (d / 2 + .08f)), V(w, .1f, .16f), kerb);
            }
            // 白線：トラックの枠（真ん中の縦長）と、黄色い外の線
            foreach (float s in new[] { -1f, 1f })
            {
                NoShadow(Kit.Box(y, "Bay line", V(s * 1.45f, .042f, .3f), V(.1f, .004f, 6.4f), paintW));
                NoShadow(Kit.Box(y, "Edge line", V(s * (w / 2 - .25f), .042f, 0), V(.12f, .004f, d - .5f), paintY));
                NoShadow(Kit.Box(y, "Edge line", V(0, .042f, s * (d / 2 - .25f)), V(w - .5f, .004f, .12f), paintY));
            }
            NoShadow(Kit.Box(y, "Bay line end", V(0, .042f, 3.45f), V(3.0f, .004f, .1f), paintW));
            // 荷物を置く所（トラックの後ろ）：斜めの縞と字
            var hatch = Kit.Group(y, "Loading hatch", V(0, .043f, -3.05f));
            for (int i = -6; i <= 6; i++)
                NoShadow(Kit.Box(hatch, "Hatch stripe", V(i * .26f, 0, 0), V(.09f, .004f, 1.1f), paintY, V(0, 40, 0)));
            var label = Kit.Text(y, "荷物置き場", V(1.9f, .046f, -2.0f), new Vector2(2.2f, .6f), new Color(.93f, .91f, .85f), 3f, V(90, 180, 0));   // 南（荷物を運んでくる側）から読める向き
            label.name = "Floor text";
            // 車止め（トラックの前）
            foreach (float s in new[] { -.7f, .7f })
                Kit.RBox(y, "Wheel stop", V(s, .07f, 3.25f), V(.9f, .12f, .18f), .03f, kerb);
            // 小物：木のパレットと段ボール、三角コーン
            var pallet = Kit.Group(y, "Pallet", V(-3.0f, 0, 2.6f), 8);
            for (int i = 0; i < 5; i++) Kit.Box(pallet, "Deck board", V(-.48f + i * .24f, .13f, 0), V(.16f, .025f, 1.0f), wood);
            foreach (float z in new[] { -.42f, 0f, .42f }) Kit.Box(pallet, "Stringer", V(0, .06f, z), V(1.2f, .1f, .1f), wood);
            Kit.RBox(pallet, "Box", V(-.25f, .35f, -.2f), V(.5f, .4f, .45f), .02f, box);
            Kit.RBox(pallet, "Box", V(.28f, .3f, .18f), V(.44f, .32f, .4f), .02f, box, V(0, 12, 0));
            Kit.RBox(pallet, "Box", V(-.2f, .67f, -.15f), V(.38f, .25f, .34f), .015f, box, V(0, -8, 0));
            foreach (var (x, z) in new[] { (3.3f, 3.1f), (3.3f, -3.4f), (-3.3f, -3.4f) })
            {
                var coneProfile = new[] { new Vector2(.2f, 0), new Vector2(.2f, .03f), new Vector2(.12f, .05f), new Vector2(.03f, .55f), new Vector2(0, .56f) };
                Kit.Box(y, "Cone base", V(x, .015f, z), V(.38f, .03f, .38f), cone);
                Kit.Lathe(y, "Cone", "yard_cone", coneProfile, V(x, .03f, z), cone, default, 16);
                Kit.Lathe(y, "Cone band", "yard_cone_band", new[] { new Vector2(.098f, .2f), new Vector2(.08f, .3f) }, V(x, .03f, z), coneWhite, default, 16);
            }
        }
        finally
        {
            Kit.MarkStatic = wasStatic;
            AssetDatabase.SaveAssets();
        }

        // 町のプレハブ：看板を日本語に、ゾーンの箱の上に浮いていたふちの線・止めたボタンの台を隠す、トラックに隠れる看板を上へ
        var town = PrefabUtility.LoadPrefabContents(TownPath);
        try
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            // 看板の板：Codex の S1（赤茶の鉄板・ボルト）。字はゲームの側（TextMeshPro）
            var s1 = RoomiesArtImport.Surface("Assets/_Art/Delivery/yard_sign_S1.jpg", 1024, false);
            Material plate = null;
            if (s1 != null)
            {
                Kit.Begin();
                plate = Kit.Mat("yard_sign_plate", "FFFFFF", .25f, .1f, map: s1);
            }
            foreach (var t in town.GetComponentsInChildren<Transform>(true))
            {
                switch (t.name)
                {
                    case "Delivery bay edge":
                    case "Button pedestal":
                        t.gameObject.SetActive(false);
                        break;
                    case "Bay sign":
                        // トラックの屋根の札（3.0〜3.45m）より上に出す
                        t.localPosition = new Vector3(t.localPosition.x, 4.5f, t.localPosition.z);
                        if (plate != null) t.GetComponent<Renderer>().sharedMaterial = plate;
                        break;
                    case "Delivery instruction plate":
                        t.localPosition = new Vector3(t.localPosition.x, .325f, t.localPosition.z);
                        if (plate != null) t.GetComponent<Renderer>().sharedMaterial = plate;
                        break;
                    case "Bay signpost":
                        t.localPosition = new Vector3(t.localPosition.x, 2.2f, t.localPosition.z);
                        t.localScale = new Vector3(t.localScale.x, 4.4f, t.localScale.z);
                        break;
                }
                var tmp = t.GetComponent<TextMeshPro>();
                if (tmp == null) continue;
                if (t.name.StartsWith("Sign - DELIVERY BAY") || t.name == "Sign - 配達センター")
                {
                    tmp.text = "配達センター";
                    tmp.font = font; tmp.fontSharedMaterial = font != null ? font.material : null;
                    t.localPosition = new Vector3(t.localPosition.x, 4.5f, t.localPosition.z);
                    t.name = "Sign - 配達センター";
                }
                else if (t.name.StartsWith("Sign - BOXES HERE") || t.name == "Sign - 荷物はトラックへ")
                {
                    t.localPosition = new Vector3(t.localPosition.x, .325f, t.localPosition.z);
                    tmp.text = "荷物はトラックの荷台へ\n朝の終わりに発車";
                    tmp.font = font; tmp.fontSharedMaterial = font != null ? font.material : null;
                    tmp.textWrappingMode = TextWrappingModes.Normal;
                    t.name = "Sign - 荷物はトラックへ";
                }
            }
            PrefabUtility.SaveAsPrefabAsset(town, TownPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(town); }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Finish] delivery yard built (Roomies_DeliveryYard) and signs translated");
    }

    /// <summary>コンクリートの床（2m ごとの目地・うすいむら・油じみ）。Assets/_Art/Restyle/Textures/yard_concrete.png</summary>
    static Texture2D ConcreteTexture() => Kit.Texture("yard_concrete", 512, (u, v) =>
    {
        float n = Kit.Noise(u, v, 6f) * .5f + Kit.Noise(u, v, 23f, 7f) * .35f + Kit.Noise(u, v, 80f, 3f) * .15f;
        float shade = .86f + (n - .5f) * .22f;
        // 目地（くり返しの境目＝2m ごと）
        float edge = Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(v, 1 - v));
        if (edge < .006f) shade *= .72f;
        // 油じみ（ところどころ）
        float stain = Kit.Noise(u, v, 3f, 11f);
        if (stain > .62f) shade *= 1f - (stain - .62f) * 1.1f;
        return new Color(shade, shade * .985f, shade * .955f, 1f);
    });
}
#endif
