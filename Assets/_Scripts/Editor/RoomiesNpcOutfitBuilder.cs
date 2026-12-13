#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// 警察と売人の新しい衣装（B 案。2026/12/14、Claude）。いまの衣装（12/13 の帽子・バッジ・フードなど）は残し、
/// 別のプレハブ（元のプレハブの Prefab Variant）として作る。何度実行しても同じ結果。
///  ・Roomies/NPC/Build Outfit B (Police and Dealer)
///    → Assets/_Prefabs/Smuggling/Police_OutfitB.prefab・Dealer_OutfitB.prefab
///  警察 B：交通の取り締まりの警官。白い帽子（白黒の市松の帯・黒いつば・銀の記章）、蛍光の黄緑のベスト（銀の反射の帯・背中に POLICE）、
///          肩の無線と巻いたコード、笛と鎖、太い革のベルト（ホルスター・警棒・手錠のケース）
///  売人 B：怪しい仲介人。つば広の中折れ帽（えんじの帯）、丸い色眼鏡（金の縁）、立てたえりのトレンチコート（ダブルの金ボタン・ベルト）、
///          胸の金の鎖とメダル、胸ポケットの赤いチーフ
/// 部品は骨に付ける（帽子・眼鏡は頭の骨、ベスト・コートは胸の骨、ベルトは腰の骨）。座標はモデルの足元から（いまの衣装と同じやり方）。
/// いまの衣装の部品（Headwear・Tailoring・Wardrobe）は Variant の中で表示を切るだけ（元のプレハブは触らない）。
/// 使うには、シーンに置いてある警察・売人を Variant に置き替える（まだ置き替えていない。比べて決める）。
/// </summary>
internal static class RoomiesNpcOutfitBuilder
{
    const string Dir = "Assets/_Prefabs/Smuggling";
    const string ArtDir = "Assets/_Art/Npc";
    const string MatDir = "Assets/_Materials/Npc";
    const string Fabric = "Assets/_Art/Restyle/Textures/Tiles/fabric_normal.png";
    const string Head = "neck_C0_head_jnt", Chest = "spine_C0_2_jnt", Hips = "spine_C0_0_jnt";

    enum P { White, Black, Silver, HiVis, Reflect, Navy, Checker, BackPatch, Leather, Coat, Felt, Ribbon, Gold, Lens, Red, Count }

    [MenuItem("Roomies/NPC/Build Outfit B (Police and Dealer)")]
    internal static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        Directory.CreateDirectory(MatDir);
        var mats = Materials();
        MakeVariant($"{Dir}/Police_Placeholder.prefab", $"{Dir}/Police_OutfitB.prefab", mats, true);
        MakeVariant($"{Dir}/Dealer_Placeholder.prefab", $"{Dir}/Dealer_OutfitB.prefab", mats, false);
        AssetDatabase.SaveAssets();
        Debug.Log("[NPC] 警察と売人の新しい衣装（B）を作りました：Police_OutfitB.prefab・Dealer_OutfitB.prefab（いまの衣装はそのまま）");
    }

    static Material[] Materials()
    {
        var m = new Material[(int)P.Count];
        Material L(string n, Color c, float s, float metal = 0, string albedo = null, string normal = Fabric, float bump = .6f)
            => MeshKit.LitMaterial($"{MatDir}/{n}.mat", albedo, normal, null, c, s, metal, bump);
        m[(int)P.White] = L("outfitb_cap_white", new Color(.93f, .93f, .9f), .35f);
        m[(int)P.Black] = L("outfitb_gloss_black", new Color(.04f, .04f, .05f), .75f, 0, null, null);
        m[(int)P.Silver] = L("outfitb_silver_metal", new Color(.78f, .8f, .84f), .8f, 1, null, null);
        m[(int)P.HiVis] = L("outfitb_hivis_vest", new Color(.78f, 1f, .12f), .3f);
        m[(int)P.Reflect] = L("outfitb_reflective", new Color(.82f, .84f, .86f), .9f, .6f, null, null);
        m[(int)P.Navy] = L("outfitb_navy", new Color(.08f, .1f, .2f), .3f);
        m[(int)P.Checker] = L("outfitb_cap_checker", Color.white, .3f, 0, $"{ArtDir}/police_checker.png", null);
        m[(int)P.BackPatch] = L("outfitb_police_back", Color.white, .35f, 0, $"{ArtDir}/police_back.png", null);
        m[(int)P.Leather] = L("outfitb_leather", new Color(.07f, .06f, .06f), .55f, 0, null, "Assets/_Art/Treasure/iron_normal.png", .3f);
        m[(int)P.Coat] = L("outfitb_trench_coat", new Color(.6f, .46f, .3f), .25f);
        m[(int)P.Felt] = L("outfitb_hat_felt", new Color(.17f, .16f, .18f), .2f);
        m[(int)P.Ribbon] = L("outfitb_hat_ribbon", new Color(.45f, .07f, .12f), .45f);
        m[(int)P.Gold] = MeshKit.LitMaterial($"{MatDir}/outfitb_gold_metal.mat", "Assets/_Art/Mansion/gilt_albedo.png", null, "Assets/_Art/Mansion/gilt_mg.png", Color.white);
        m[(int)P.Lens] = L("outfitb_lens", new Color(.45f, .18f, .12f), .95f, .2f, null, null);
        m[(int)P.Red] = L("outfitb_pocket_square", new Color(.75f, .1f, .14f), .4f);
        AssetDatabase.SaveAssets();
        return m;
    }

    static void MakeVariant(string basePath, string variantPath, Material[] mats, bool police)
    {
        if (!File.Exists(variantPath))
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(basePath), scene);
                inst.name = Path.GetFileNameWithoutExtension(variantPath);
                PrefabUtility.SaveAsPrefabAsset(inst, variantPath);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
        var root = PrefabUtility.LoadPrefabContents(variantPath);
        try
        {
            var modelRoot = root.transform.Find("Visual/ModelRoot");
            // いまの衣装は表示を切る（消さない）
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == "Headwear" || t.name == "Tailoring" || t.name == "Wardrobe") t.gameObject.SetActive(false);
            string meshPath = $"{ArtDir}/OutfitB_Meshes.asset";
            string who = police ? "police" : "dealer";
            var parts = police ? Police() : Dealer();
            foreach (var (bone, kit) in parts)
            {
                var b = Find(root.transform, bone);
                string group = "OutfitB_" + (bone == Head ? "Head" : bone == Chest ? "Chest" : "Hips");
                var old = b.Find(group);
                if (old != null) Object.DestroyImmediate(old.gameObject);
                var go = new GameObject(group, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(b, false);
                // 足元（ModelRoot）の座標で作った形を、骨に付ける（いまの衣装と同じ）
                go.transform.position = modelRoot.position; go.transform.rotation = modelRoot.rotation;
                var mesh = MeshKit.SaveInto(meshPath, kit.ToCompactMesh($"{who}_{group}", out var used));
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.GetComponent<MeshRenderer>();
                var list = new List<Material>(); foreach (int i in used) list.Add(mats[i]);
                mr.sharedMaterials = list.ToArray();
            }
            PrefabUtility.SaveAsPrefabAsset(root, variantPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static Transform Find(Transform t, string name)
    {
        if (t.name == name) return t;
        foreach (Transform c in t) { var r = Find(c, name); if (r != null) return r; }
        return null;
    }

    // ---------------- 警察 B
    static (string bone, MeshKit kit)[] Police()
    {
        var head = new MeshKit(); var chest = new MeshKit(); var hips = new MeshKit();
        // 帽子：市松の帯・白い山・黒いつば・銀の記章とあご紐
        head.Lathe((int)P.Checker, new[] { (.335f, 1.70f), (.34f, 1.78f), (.345f, 1.85f) }, 32, false, false, .075f);
        head.Lathe((int)P.White, new[] { (.345f, 1.85f), (.37f, 1.90f), (.405f, 1.95f), (.41f, 1.975f), (.36f, 2.0f), (0f, 2.02f) }, 32, false, true, 1f);
        head.Lathe((int)P.Black, new[] { (.338f, 1.695f), (.338f, 1.705f) }, 32, false, false);
        head.Push(new Vector3(0, 1.705f, .24f), Quaternion.Euler(14, 0, 0));
        head.Sphere((int)P.Black, Vector3.zero, .2f, 6, 18, new Vector3(1.55f, .14f, 1.1f));   // つば
        head.Pop();
        head.Push(new Vector3(0, 1.9f, .39f), Quaternion.Euler(-70, 0, 0));
        head.Lathe((int)P.Silver, new[] { (.055f, 0f), (.06f, .01f), (.04f, .02f) }, 12, true, true);   // 記章
        head.Pop();
        head.Sphere((int)P.Silver, new Vector3(0, 1.905f, .395f), .025f, 5, 8);
        head.Cylinder((int)P.Silver, new Vector3(-.28f, 1.74f, .22f), new Vector3(.28f, 1.74f, .22f), .007f, 6);   // あご紐（金具の飾り）
        foreach (int s in new[] { -1, 1 }) head.Sphere((int)P.Silver, new Vector3(s * .29f, 1.745f, .2f), .018f, 4, 6);

        // ベスト：胸と腹をおおう筒（肩へ細く）、反射の帯 2 本、前のファスナー、ポケット、背中の札
        chest.Lathe((int)P.HiVis, new[] { (.515f, .80f), (.52f, .86f), (.505f, 1.0f), (.48f, 1.12f), (.44f, 1.2f), (.37f, 1.27f) }, 36, false, false, 1f);
        foreach (float y in new[] { .9f, 1.04f }) chest.Lathe((int)P.Reflect, new[] { (.524f - (y - .9f) * .1f, y - .02f), (.522f - (y - .9f) * .12f, y + .02f) }, 36, false, false, .3f);
        chest.RoundBox((int)P.Navy, new Vector3(0, 1.03f, .515f), new Vector3(.028f, .42f, .02f), .008f, 1, Quaternion.Euler(-8, 0, 0));   // ファスナー
        foreach (int s in new[] { -1, 1 })
        {
            chest.RoundBox((int)P.HiVis, new Vector3(s * .2f, .9f, .49f), new Vector3(.16f, .13f, .03f), .012f, 1, Quaternion.Euler(-4, s * 22, 0));   // ポケット
            chest.RoundBox((int)P.Navy, new Vector3(s * .2f, .965f, .495f), new Vector3(.17f, .03f, .035f), .01f, 1, Quaternion.Euler(-4, s * 22, 0));   // ふた
            // 肩の帯（ベストの肩）
            chest.RoundBox((int)P.HiVis, new Vector3(s * .28f, 1.25f, 0), new Vector3(.16f, .05f, .55f), .02f, 1, Quaternion.Euler(0, 0, s * -22));
        }
        chest.Panel((int)P.BackPatch, new Vector3(0, 1.0f, -.53f), new Vector2(.52f, .15f), Quaternion.Euler(-6, 0, 0), new Rect(0, 0, 1, 1));
        // 肩の無線（左胸）と巻いたコード・笛と鎖（右胸）
        chest.RoundBox((int)P.Black, new Vector3(-.24f, 1.13f, .45f), new Vector3(.09f, .14f, .05f), .015f, 2, Quaternion.Euler(-14, 18, 0));
        chest.RoundBox((int)P.Silver, new Vector3(-.24f, 1.16f, .48f), new Vector3(.05f, .035f, .01f), .004f, 1, Quaternion.Euler(-14, 18, 0));
        chest.Cylinder((int)P.Black, new Vector3(-.27f, 1.2f, .43f), new Vector3(-.28f, 1.31f, .41f), .008f, 6);
        for (int i = 0; i < 7; i++)
            chest.Torus((int)P.Black, new Vector3(-.2f + i * .012f, 1.07f - i * .03f, .47f - i * .004f), Quaternion.Euler(0, 0, 90), .018f, .004f, 10, 4);
        chest.Cylinder((int)P.Silver, new Vector3(.2f, 1.0f, .5f), new Vector3(.26f, .98f, .5f), .016f, 10);
        for (int i = 0; i < 8; i++)
        {
            float a = i / 7f;
            var p = Vector3.Lerp(new Vector3(.19f, 1.0f, .5f), new Vector3(.14f, 1.18f, .47f), a) + new Vector3(Mathf.Sin(a * Mathf.PI) * .04f, 0, 0);
            chest.Torus((int)P.Silver, p, Quaternion.Euler(i % 2 == 0 ? 0 : 90, 0, 90), .009f, .0025f, 8, 4);
        }

        // ベルト（腰）：太い革・銀のバックル・右にホルスター・左に警棒・後ろに手錠のケース
        hips.Lathe((int)P.Leather, new[] { (.53f, .69f), (.535f, .73f), (.535f, .79f), (.53f, .82f) }, 36, false, false, .5f);
        hips.RoundBox((int)P.Silver, new Vector3(0, .755f, .535f), new Vector3(.13f, .09f, .025f), .012f, 2);
        hips.RoundBox((int)P.Leather, new Vector3(0, .755f, .548f), new Vector3(.08f, .045f, .01f), .006f, 1);
        hips.RoundBox((int)P.Leather, new Vector3(.47f, .66f, .14f), new Vector3(.1f, .22f, .16f), .025f, 2, Quaternion.Euler(0, 20, 0));   // ホルスター
        hips.RoundBox((int)P.Leather, new Vector3(.49f, .79f, .14f), new Vector3(.11f, .05f, .17f), .015f, 1, Quaternion.Euler(0, 20, 0));   // ふた
        hips.Sphere((int)P.Silver, new Vector3(.53f, .76f, .2f), .012f, 4, 6);
        hips.Cylinder((int)P.Black, new Vector3(-.5f, .78f, .08f), new Vector3(-.52f, .42f, .12f), .022f, 8);   // 警棒
        hips.Cylinder((int)P.Black, new Vector3(-.5f, .8f, .08f), new Vector3(-.43f, .8f, .2f), .018f, 8);
        hips.RoundBox((int)P.Leather, new Vector3(-.3f, .73f, -.44f), new Vector3(.14f, .11f, .07f), .02f, 2, Quaternion.Euler(0, 30, 0));   // 手錠のケース
        hips.RoundBox((int)P.Leather, new Vector3(.3f, .73f, -.44f), new Vector3(.12f, .12f, .07f), .02f, 2, Quaternion.Euler(0, -30, 0));
        return new[] { (Head, head), (Chest, chest), (Hips, hips) };
    }

    // ---------------- 売人 B
    static (string bone, MeshKit kit)[] Dealer()
    {
        var head = new MeshKit(); var chest = new MeshKit(); var hips = new MeshKit();
        // 中折れ帽：へこんだ山・えんじの帯・反ったつば
        head.Lathe((int)P.Felt, new[] { (.315f, 1.72f), (.322f, 1.80f), (.31f, 1.9f), (.28f, 1.96f), (.2f, 1.985f), (.1f, 1.965f), (0f, 1.955f) }, 32, false, false, 1f);
        head.Lathe((int)P.Ribbon, new[] { (.325f, 1.725f), (.33f, 1.77f), (.328f, 1.795f) }, 32, false, false, .3f);
        head.Lathe((int)P.Felt, new[] { (.3f, 1.705f), (.44f, 1.71f), (.55f, 1.735f), (.575f, 1.765f), (.56f, 1.778f), (.45f, 1.735f), (.31f, 1.728f) }, 40, false, false, 1f);
        // 前のへこみ（つまみ）
        foreach (int s in new[] { -1, 1 })
            head.RoundBox((int)P.Felt, new Vector3(s * .07f, 1.9f, .25f), new Vector3(.05f, .1f, .08f), .025f, 2, Quaternion.Euler(-25, s * 20, 0));
        // 丸い色眼鏡（金の縁）
        foreach (int s in new[] { -1, 1 })
        {
            var c = new Vector3(s * .12f, 1.53f, .395f);
            head.Push(c, Quaternion.Euler(90, 0, 0));
            head.Lathe((int)P.Lens, new[] { (.07f, -.004f), (.07f, .004f) }, 20, true, true);
            head.Pop();
            head.Torus((int)P.Gold, c, Quaternion.Euler(90, 0, 0), .074f, .008f, 24, 6);
            head.Cylinder((int)P.Gold, c + new Vector3(s * .072f, 0, -.01f), new Vector3(s * .3f, 1.56f, .12f), .006f, 5);   // つる
        }
        head.Cylinder((int)P.Gold, new Vector3(-.05f, 1.545f, .4f), new Vector3(.05f, 1.545f, .4f), .007f, 6);

        // トレンチコート：胴をおおう筒（すそが広がる）・立てたえり・えりの返し・ダブルの金ボタン・ベルト
        chest.Lathe((int)P.Coat, new[] { (.57f, .46f), (.54f, .6f), (.52f, .8f), (.51f, .98f), (.48f, 1.12f), (.43f, 1.2f), (.36f, 1.27f) }, 36, false, false, 1f);
        // 前の合わせ（少し出た板）
        chest.RoundBox((int)P.Coat, new Vector3(-.05f, .84f, .515f), new Vector3(.05f, .68f, .018f), .008f, 1, Quaternion.Euler(-4, 0, 0));
        for (int r = 0; r < 3; r++) foreach (int s in new[] { -1, 1 })
                chest.Sphere((int)P.Gold, new Vector3(s * .11f - .03f, .72f + r * .14f, .535f), .02f, 5, 8);
        // えりの返し（V の 2 枚）
        foreach (int s in new[] { -1, 1 })
            chest.RoundBox((int)P.Coat, new Vector3(s * .12f, 1.11f, .475f), new Vector3(.1f, .34f, .02f), .01f, 1, Quaternion.Euler(-24, s * 16, s * 30));
        // 立てたえり（首の後ろを回る 5 枚）
        for (int i = 0; i < 5; i++)
        {
            float a = Mathf.Lerp(115f, 245f, i / 4f) * Mathf.Deg2Rad;
            var dir = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
            var yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            chest.RoundBox((int)P.Coat, dir * .36f + Vector3.up * 1.33f, new Vector3(.2f, .2f, .035f), .015f, 1, Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(-16, 0, 0));
        }
        // 肩章（トレンチの肩のベルト）
        foreach (int s in new[] { -1, 1 })
        {
            chest.RoundBox((int)P.Coat, new Vector3(s * .33f, 1.215f, 0), new Vector3(.18f, .035f, .09f), .012f, 1, Quaternion.Euler(0, 0, s * -30));
            chest.Sphere((int)P.Gold, new Vector3(s * .25f, 1.26f, 0), .014f, 4, 6);
        }
        // 胸の金の鎖とメダル・胸ポケットの赤いチーフ
        for (int i = 0; i <= 14; i++)
        {
            float a = i / 14f;
            var p = new Vector3(Mathf.Lerp(-.1f, .1f, a), 1.2f - Mathf.Sin(a * Mathf.PI) * .13f, .455f + Mathf.Sin(a * Mathf.PI) * .05f);
            chest.Torus((int)P.Gold, p, Quaternion.Euler(i % 2 == 0 ? 0 : 90, 0, 90), .011f, .0035f, 8, 4);
        }
        chest.Push(new Vector3(0, 1.045f, .508f), Quaternion.Euler(70, 0, 0));
        chest.Lathe((int)P.Gold, new[] { (.035f, 0f), (.04f, .006f), (.03f, .012f) }, 14, true, true);
        chest.Pop();
        chest.RoundBox((int)P.Red, new Vector3(-.27f, 1.07f, .46f), new Vector3(.07f, .05f, .02f), .01f, 1, Quaternion.Euler(-10, -22, 18));
        // ベルト（腰）とバックル
        hips.Lathe((int)P.Coat, new[] { (.535f, .76f), (.54f, .79f), (.54f, .84f), (.535f, .86f) }, 36, false, false, .4f);
        hips.RoundBox((int)P.Gold, new Vector3(0, .81f, .54f), new Vector3(.1f, .08f, .02f), .01f, 2);
        hips.RoundBox((int)P.Coat, new Vector3(.08f, .78f, .545f), new Vector3(.08f, .04f, .02f), .008f, 1, Quaternion.Euler(0, 0, -30));   // 余った帯
        return new[] { (Head, head), (Chest, chest), (Hips, hips) };
    }
}
#endif
