#if UNITY_EDITOR
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 遊び方の説明の配置ツール（実行時には動かない）。
///   Roomies/Tutorial/Build Tutorial UI … GameRoomUI に TutorialGuide（説明のカード・光る枠・説明の順番）を作り直す
/// GameRoomUI を開いて実行する。HUD（HudCanvas の StatusCard・MoneyCard・RentChip・ObjectiveCard）を囲む枠の相手にする。
/// 文と順番はここの表（Steps）。シーンのインスペクターで直してもよいが、実行し直すと表の文に戻る。
/// 見た目は HUD の「いまの目標」と同じ紙の色・テープ（art_rules の紙と墨）。板は PC の角の丸い絵（Assets/_Art/UI/Pc）。
/// </summary>
internal static class RoomiesTutorialBuilder
{
    const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/MPLUSU-Black SDF.asset";
    const string ArtDir = "Assets/_Art/UI/Pc";

    static readonly Color PaperEdge = new Color(.80f, .75f, .62f), PaperFace = new Color(.97f, .94f, .86f),
        Ink = new Color(.16f, .17f, .2f), Blue = new Color(.23f, .37f, .71f), Tape = new Color(.86f, .80f, .60f, .92f),
        Pink = new Color(.97f, .40f, .73f);

    // 番号：0 = 左上の時計（StatusCard）、1 = 右上の口座（MoneyCard）、2 = 家賃の行（RentChip）、3 = 左下の目標（ObjectiveCard）
    static TutorialGuide.Step[] Steps() => new[]
    {
        S("まずは歩いてみよう", "{MoveForward}{MoveLeft}{MoveBackward}{MoveRight} で歩く・マウスで見回す。\n{Sprint} でダッシュ、{Jump} でジャンプ。",
          "部屋の中を歩いてみよう", TutorialGuide.Kind.Move, 0, -1),
        S("お金は 3 人でひとつ", "右上は<b>共同口座</b>。だれが稼いでも増えて、だれが使っても減る。\nみんなの財布はひとつだけ。",
          "右上の共同口座を見よう", TutorialGuide.Kind.Info, 8, 1),
        S("家賃は 3 日ごと", "3 日ごとの夜に家賃をはらう。足りないと赤く光る。\n払えなかったら……大家さんに追い出されて<b>ゲームオーバー</b>。",
          "家賃の日をおぼえよう", TutorialGuide.Kind.Info, 8, 2),
        S("朝と夜", "左上の時計がなくなると、朝 → 夜 → 次の日の朝。\n朝は働く時間。夜は遊んで、家具を買う時間。",
          "時計を見よう", TutorialGuide.Kind.Info, 8, 0),
        S("見て {Interact}", "物を見ると、画面の下に案内が出る。\n{Interact} で使う・{Carry} で持つ・{Rotate} で回す。",
          "なにかを見て {Interact} を押してみよう", TutorialGuide.Kind.Interact, 0, -1),
        S("お金を稼ごう", "荷物をトラックに積む・コンビニのレジ打ち・カジノ……\n稼ぎ方は町にいろいろ。右上の口座が増えたら OK。",
          "共同口座を増やそう（荷物をトラックへ）", TutorialGuide.Kind.Earn, 0, 1),
        S("夜になった", "夜は部屋の PC で家具が買える（家具には効果がある）。\nベッドで全員が寝ると朝になる。夜の街では何かが起きるかも……",
          "部屋の PC で家具を見てみよう", TutorialGuide.Kind.Night, 10, -1),
    };

    static TutorialGuide.Step S(string title, string body, string objective, TutorialGuide.Kind kind, float seconds, int highlight) =>
        new TutorialGuide.Step { title = title, body = body, objective = objective, kind = kind, seconds = seconds, highlight = highlight };

    static TMP_FontAsset font;

    // ================================================================ メーター（進み具合の棒）の端
    // 棒は丸い絵（pc_circle。64px・9 スライスのふち 31px）を横に伸ばしている。高さ 8 にふち 31 のままだと、Unity は縦だけふちを
    // 縮めるので、端の丸が横長のだ円になって左右がとがって見えた（12/9 ゆせさん）。絵の 1px を小さく数え（pixelsPerUnitMultiplier）、
    // ふちを高さの半分にすると、端はきれいな半円のまま横に伸びる。
    const float MeterHeight = 8f;

    static void RoundMeterEnds(Image img, float height = MeterHeight)
    {
        img.type = Image.Type.Sliced;
        float border = img.sprite != null ? Mathf.Max(img.sprite.border.x, img.sprite.border.z) : 0f;
        img.pixelsPerUnitMultiplier = border > 0f && height > 0f ? border / (height / 2f) : 1f;
    }

    /// <summary>
    /// 開いている GameRoomUI の説明のカードのメーター（Card/Progress と Fill）だけを直す。カードの作り直しはしない。
    /// 押したあと、GameRoomUI を保存する（自動では保存しない）。何度押しても同じ結果。
    /// </summary>
    [MenuItem("Roomies/Tutorial/Fix Meter Ends In Open UI Scene")]
    internal static void FixMeterEnds()
    {
        Scene scene = SceneManager.GetSceneByName("GameRoomUI");
        if (!scene.IsValid() || !scene.isLoaded) { Debug.LogWarning("[Tutorial] GameRoomUI を開いて実行する"); return; }
        var guide = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<TutorialGuide>(true)).FirstOrDefault();
        var track = guide != null ? guide.transform.Find("Card/Progress") : null;
        if (track == null) { Debug.LogWarning("[Tutorial] Card/Progress が無い（Build Tutorial UI を実行する）"); return; }
        int n = 0;
        foreach (var img in new[] { track.GetComponent<Image>(), track.Find("Fill")?.GetComponent<Image>() })
        {
            if (img == null) continue;
            Undo.RecordObject(img, "Fix meter ends");
            RoundMeterEnds(img, ((RectTransform)track).rect.height);
            EditorUtility.SetDirty(img);
            n++;
        }
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"[Tutorial] meter ends fixed ({n} images, pixelsPerUnitMultiplier {track.GetComponent<Image>()?.pixelsPerUnitMultiplier:0.##}). GameRoomUI を保存する");
    }

    [MenuItem("Roomies/Tutorial/Build Tutorial UI")]
    internal static void Build()
    {
        Scene scene = SceneManager.GetSceneByName("GameRoomUI");
        if (!scene.IsValid() || !scene.isLoaded) { Debug.LogWarning("[Tutorial] GameRoomUI を開いて実行する"); return; }
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        var round = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtDir}/pc_round_l.png");
        var roundS = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtDir}/pc_round_s.png");
        var pill = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtDir}/pc_circle.png");
        if (round == null) Debug.LogWarning("[Tutorial] Assets/_Art/UI/Pc の角の丸い絵が無い（先に Roomies/PC/3 Build Desktop UI）");

        var old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "TutorialGuide");
        if (old != null) Object.DestroyImmediate(old);

        var root = new GameObject("TutorialGuide", typeof(RectTransform));
        SceneManager.MoveGameObjectToScene(root, scene);
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 120;   // HUD（100）より上、お知らせの帯（9000）より下
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;
        var guide = root.AddComponent<TutorialGuide>();

        // 光る枠（HUD の部品を囲む。位置と大きさは実行中に相手に合わせる）
        var ring = R.Rect(root.transform, "Ring", new Vector2(.5f, .5f), Vector2.zero, new Vector2(100, 100));
        var ringImg = ring.gameObject.AddComponent<Image>();
        ringImg.sprite = RingSprite(); ringImg.type = Image.Type.Sliced; ringImg.color = Pink; ringImg.raycastTarget = false;
        ring.gameObject.SetActive(false);

        // 説明のカード（左上の時計の下。文字は水平・等倍で表示する）
        var cardRect = R.Rect(root.transform, "Card", new Vector2(0f, 1f), new Vector2(30, -176), new Vector2(520, 214), new Vector2(0f, 1f));
        cardRect.localRotation = Quaternion.identity;
        cardRect.localScale = Vector3.one;
        var cardGroup = cardRect.gameObject.AddComponent<CanvasGroup>();
        cardGroup.alpha = 0f; cardGroup.blocksRaycasts = false; cardGroup.interactable = false;
        var edge = R.Stretch(cardRect, "Edge");
        Panel(edge, PaperEdge, round);
        var face = R.Stretch(cardRect, "Face", 3);
        Panel(face, PaperFace, round);
        var shadow = R.Rect(cardRect, "Shadow", new Vector2(.5f, .5f), new Vector2(6, -8), new Vector2(520, 214));
        Panel(shadow, new Color(0, 0, 0, .28f), round);
        shadow.SetAsFirstSibling();
        var tape = R.Rect(cardRect, "Tape", new Vector2(.5f, 1f), new Vector2(0, 4), new Vector2(120, 30));
        Panel(tape, Tape, roundS);
        tape.localRotation = Quaternion.Euler(0, 0, -4);

        var caption = Text(cardRect, "Caption", "あそびかた", 18, Blue, TextAlignmentOptions.Left);
        Place(caption.rectTransform, new Vector2(0, 1), new Vector2(24, -14), new Vector2(200, 26));
        var count = Text(cardRect, "Count", "1 / 7", 18, new Color(Ink.r, Ink.g, Ink.b, .55f), TextAlignmentOptions.Right);
        Place(count.rectTransform, new Vector2(1, 1), new Vector2(-24, -14), new Vector2(120, 26), new Vector2(1, 1));
        var title = Text(cardRect, "Title", "まずは歩いてみよう", 32, Ink, TextAlignmentOptions.Left);
        Place(title.rectTransform, new Vector2(0, 1), new Vector2(24, -42), new Vector2(472, 44));
        title.enableAutoSizing = true; title.fontSizeMin = 22; title.fontSizeMax = 32;
        var body = Text(cardRect, "Body", "WASD で歩く", 21, new Color(Ink.r, Ink.g, Ink.b, .86f), TextAlignmentOptions.TopLeft);
        body.textWrappingMode = TextWrappingModes.Normal;
        body.lineSpacing = -4;
        Place(body.rectTransform, new Vector2(0, 1), new Vector2(24, -92), new Vector2(472, 84));
        body.enableAutoSizing = true; body.fontSizeMin = 15; body.fontSizeMax = 21;

        var track = R.Rect(cardRect, "Progress", new Vector2(0, 0), new Vector2(24, 22), new Vector2(300, MeterHeight), new Vector2(0, 0));
        var trackImg = Panel(track, new Color(Ink.r, Ink.g, Ink.b, .12f), pill);
        var fill = R.Stretch(track, "Fill");
        fill.anchorMax = new Vector2(0, 1);
        var fillImg = Panel(fill, Pink, pill);
        RoundMeterEnds(trackImg); RoundMeterEnds(fillImg);
        var close = Text(cardRect, "Close", "H で説明をとじる", 16, new Color(Ink.r, Ink.g, Ink.b, .5f), TextAlignmentOptions.Right);
        Place(close.rectTransform, new Vector2(1, 0), new Vector2(-24, 14), new Vector2(200, 24), new Vector2(1, 0));

        // 囲む相手（HUD）
        var hud = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<HudThemer>(true)).FirstOrDefault();
        Transform hudCanvas = hud != null ? hud.transform.Find("HudCanvas") : null;
        RectTransform Find(string path) => hudCanvas != null ? hudCanvas.Find(path) as RectTransform : null;
        var targets = new[] { Find("StatusCard"), Find("MoneyCard"), Find("MoneyCard/RentChip"), Find("ObjectiveCard") };
        if (targets.Any(t => t == null)) Debug.LogWarning("[Tutorial] HUD の部品が見つからない物がある（その説明では枠を出さない）：" +
            string.Join(", ", new[] { "StatusCard", "MoneyCard", "RentChip", "ObjectiveCard" }.Where((n, i) => targets[i] == null)));

        guide.EditorAssign(cardGroup, title, body, count, close, fillImg, ring, targets, Steps());
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Tutorial] built (7 steps)");
    }

    /// <summary>光る枠の絵（ふちだけの角の丸い四角。9 スライス）。Assets/_Art/UI/Tutorial/tutorial_ring.png に作る。</summary>
    static Sprite RingSprite()
    {
        const string dir = "Assets/_Art/UI/Tutorial", path = dir + "/tutorial_ring.png";
        System.IO.Directory.CreateDirectory(dir);
        if (!System.IO.File.Exists(path))
        {
            const int s = 96; const float radius = 26f, line = 6f;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float half = s / 2f - 2f;
                    float dx = Mathf.Abs(x + .5f - s / 2f) - (half - radius), dy = Mathf.Abs(y + .5f - s / 2f) - (half - radius);
                    float d = new Vector2(Mathf.Max(dx, 0), Mathf.Max(dy, 0)).magnitude + Mathf.Min(Mathf.Max(dx, dy), 0) - radius;
                    float a = Mathf.Clamp01(.5f - Mathf.Abs(d + line / 2f) + line / 2f);
                    tex.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            tex.Apply();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
        }
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        if (imp != null && imp.textureType != TextureImporterType.Sprite)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spriteBorder = new Vector4(32, 32, 32, 32);
            imp.mipmapEnabled = false; imp.alphaIsTransparency = true;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Image Panel(RectTransform rt, Color color, Sprite sprite)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite; img.type = Image.Type.Sliced; img.color = color; img.raycastTarget = false;
        return img;
    }

    static TextMeshProUGUI Text(Transform parent, string name, string text, float size, Color color, TextAlignmentOptions align)
    {
        var rt = R.Rect(parent, name, new Vector2(.5f, .5f), Vector2.zero, new Vector2(200, 40));
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = font; t.text = text; t.fontSize = size; t.color = color; t.alignment = align;
        t.textWrappingMode = TextWrappingModes.NoWrap; t.overflowMode = TextOverflowModes.Overflow; t.raycastTarget = false;
        return t;
    }

    static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
    {
        rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot ?? anchor; rt.anchoredPosition = pos; rt.sizeDelta = size;
    }

    // RoomiesIntroComicBuilder の小さな道具を使い回す
    static class R
    {
        public static RectTransform Rect(Transform p, string n, Vector2 a, Vector2 pos, Vector2 size, Vector2? pivot = null) =>
            RoomiesIntroComicBuilder.Rect(p, n, a, pos, size, pivot);
        public static RectTransform Stretch(Transform p, string n, float inset = 0) => RoomiesIntroComicBuilder.Stretch(p, n, inset);
    }
}
#endif
