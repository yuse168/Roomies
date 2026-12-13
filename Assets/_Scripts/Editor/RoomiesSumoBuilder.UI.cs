#if UNITY_EDITOR
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using R = RoomiesIntroComicBuilder;

/// <summary>
/// 貧乏神ずもうの画面（GameRoomUI の BinbouSumoUI）を置く。見た目は導入コミックと同じ紙・吹き出し・効果の文字（RoomiesComicArt）と、
/// HUD と同じ角の丸い黒い板（Assets/_Art/UI/Pc）。
/// </summary>
internal static partial class RoomiesSumoBuilder
{
    static readonly Color Ink = new Color(.08f, .07f, .1f, .86f), Cream = new Color(1f, .96f, .88f), Purple = new Color(.55f, .32f, .9f);

    [MenuItem("Roomies/Sumo/Build Sumo UI")]
    internal static void BuildUI()
    {
        Scene scene = SceneManager.GetSceneByName("GameRoomUI");
        if (!scene.IsValid() || !scene.isLoaded) { Debug.LogWarning("[Sumo] GameRoomUI を開いて実行する"); return; }
        RoomiesComicArt.Load();
        var round = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Art/UI/Pc/pc_round_l.png");
        var pill = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Art/UI/Pc/pc_circle.png");

        var old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "BinbouSumoUI");
        if (old != null) Object.DestroyImmediate(old);
        var root = new GameObject("BinbouSumoUI", typeof(RectTransform));
        SceneManager.MoveGameObjectToScene(root, scene);
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 9300;   // PC（9200）より上、導入コミック（9500）・日の切り替え（10000）より下
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;
        var all = root.AddComponent<CanvasGroup>();
        var ui = root.AddComponent<BinbouSumoUI>();

        // ---- 自分が持っているとき：画面のふちの紫
        var haunted = Group(root.transform, "Haunted");
        var vig = R.Stretch(haunted.transform, "Vignette");
        var vigImg = vig.gameObject.AddComponent<Image>(); vigImg.sprite = Vignette(); vigImg.color = Purple; vigImg.raycastTarget = false;
        var hauntedLabel = Sfx(haunted.transform, "Haunted label", "貧乏神がとり憑いている！", 54);
        R.Place(hauntedLabel.rectTransform, new Vector2(.5f, 0f), new Vector2(0, 190), new Vector2(1400, 160), new Vector2(.5f, 0f));
        hauntedLabel.textWrappingMode = TextWrappingModes.Normal;

        // ---- 試合の HUD
        var hud = Group(root.transform, "Hud");
        var timerCard = Panel(hud.transform, "Timer card", round, Ink, new Vector2(.5f, 1f), new Vector2(0, -24), new Vector2(240, 96), new Vector2(.5f, 1f));
        var timer = Label(timerCard, "Timer", "1:00", 64, Color.white, TextAlignmentOptions.Center);
        R.Fit(timer.rectTransform, Vector2.zero, Vector2.zero);
        var holderCard = Panel(hud.transform, "Holder card", pill, Ink, new Vector2(.5f, 1f), new Vector2(0, -132), new Vector2(460, 54), new Vector2(.5f, 1f));
        var holderDot = Panel(holderCard, "Dot", RoomiesComicArt.Bubble, Color.white, new Vector2(0f, .5f), new Vector2(34, 0), new Vector2(30, 30));
        var holder = Label(holderCard, "Holder", "貧乏神：", 28, Cream, TextAlignmentOptions.Left);
        R.Fit(holder.rectTransform, new Vector2(64, 0), new Vector2(-20, 0));

        // 右：持っていた秒数（短いほど勝ち）
        var board = Panel(hud.transform, "Score board", round, Ink, new Vector2(1f, .5f), new Vector2(-28, 60), new Vector2(380, 300), new Vector2(1f, .5f));
        var boardTitle = Label(board, "Title", "貧乏神を持っていた時間", 22, new Color(1f, 1f, 1f, .7f), TextAlignmentOptions.Left);
        R.Place(boardTitle.rectTransform, new Vector2(0, 1), new Vector2(24, -16), new Vector2(340, 30), new Vector2(0, 1));
        var rows = new BinbouSumoUI.Row[4];
        for (int i = 0; i < 4; i++) rows[i] = Row(board, i, new Vector2(24, -62 - i * 56), 340, false);

        // 下：体当たりのたまり具合
        var track = Panel(hud.transform, "Shove track", pill, new Color(1, 1, 1, .2f), new Vector2(.5f, 0f), new Vector2(0, 70), new Vector2(360, 14), new Vector2(.5f, 0f));
        var fill = Panel(track, "Fill", pill, new Color(1f, .82f, .3f), new Vector2(0, .5f), Vector2.zero, Vector2.zero);
        fill.anchorMin = Vector2.zero; fill.anchorMax = Vector2.one; fill.offsetMin = fill.offsetMax = Vector2.zero; fill.pivot = new Vector2(0, .5f);
        var hint = Label(hud.transform, "Shove hint", "左クリックで体当たり", 26, Cream, TextAlignmentOptions.Center);
        R.Place(hint.rectTransform, new Vector2(.5f, 0f), new Vector2(0, 92), new Vector2(600, 40), new Vector2(.5f, 0f));
        var toast = Sfx(hud.transform, "Toast", "", 46);
        R.Place(toast.rectTransform, new Vector2(.5f, .5f), new Vector2(0, 220), new Vector2(1400, 120), new Vector2(.5f, .5f));

        // ---- 説明（はじまる前）：コミックの紙のカード
        var intro = Group(root.transform, "Intro");
        var introCard = Paper(intro.transform, "Intro card", new Vector2(1180, 640));
        var artFrame = Panel(introCard, "Art", RoomiesComicArt.Frame, RoomiesComicArt.Ink, new Vector2(0f, .5f), new Vector2(40, 0), new Vector2(520, 560), new Vector2(0f, .5f));
        // 絵：G2（土俵）の上に G1（床がぬけて落ちる）を重ね、G1 を先に見せてから消す（BinbouSumoUI.introArtFirst）。
        // 枠は縦長なので、横長の絵は枠いっぱいに広げて左右を切る（G1 の大家のめがね・G2 の歩く姿勢は、切り抜きで目立たない位置になる）
        var artSprite = RoomiesComicArt.PanelArt("G2");
        var artRect = R.Stretch(artFrame, "Picture", 6);
        artRect.gameObject.AddComponent<RectMask2D>();
        var artImg = artRect.gameObject.AddComponent<Image>();
        artImg.raycastTarget = false;
        CanvasGroup firstGroup = null;
        if (artSprite != null)
        {
            artImg.color = new Color(.1f, .06f, .14f);
            Envelope(artRect, "G2", artSprite, new Vector2(.12f, 0f));
            var g1 = RoomiesComicArt.PanelArt("G1");
            if (g1 != null)
            {
                var firstRect = R.Stretch(artRect, "G1 layer");
                firstGroup = firstRect.gameObject.AddComponent<CanvasGroup>();
                Envelope(firstRect, "G1", g1, new Vector2(-.18f, 0f));
            }
        }
        else
        {
            artImg.sprite = RoomiesComicArt.Shade; artImg.color = new Color(.42f, .3f, .62f);
            var ph = Label(artImg.transform, "Placeholder", "<size=70%>仮の絵</size>  G2\n<size=55%>奈落の上の土俵と貧乏神</size>", 40, new Color(1, 1, 1, .8f), TextAlignmentOptions.Center);
            ph.textWrappingMode = TextWrappingModes.Normal;
            R.Fit(ph.rectTransform, new Vector2(20, 20), new Vector2(-20, -20));
        }
        artFrame.SetAsLastSibling();
        var title = Sfx(introCard, "Title", "貧乏神ずもう", 92);
        R.Place(title.rectTransform, new Vector2(1f, 1f), new Vector2(-40, -30), new Vector2(580, 130), new Vector2(1f, 1f));
        title.rectTransform.localRotation = Quaternion.Euler(0, 0, 3f);
        var rules = Label(introCard, "Rules",
            "・<b>左クリックで体当たり</b>。押して奈落へ落とせ\n" +
            "・貧乏神を持っている人が当てると、相手に<b>うつる</b>\n" +
            "・落ちても数秒で戻る。貧乏神は付いたまま\n" +
            "・終わりが近づくと、土俵のふちが崩れる\n" +
            "・持っていた時間が<b>いちばん長い人の負け</b>", 28, RoomiesComicArt.Ink, TextAlignmentOptions.TopLeft);
        rules.textWrappingMode = TextWrappingModes.Normal;
        rules.lineSpacing = 12;
        R.Place(rules.rectTransform, new Vector2(1f, 1f), new Vector2(-40, -170), new Vector2(560, 360), new Vector2(1f, 1f));
        var count = Sfx(introCard, "Countdown", "", 120);
        R.Place(count.rectTransform, new Vector2(1f, 0f), new Vector2(-40, 30), new Vector2(560, 150), new Vector2(1f, 0f));

        // ---- 結果
        var result = Group(root.transform, "Result");
        var resultCard = Paper(result.transform, "Result card", new Vector2(900, 620));
        var head = Label(resultCard, "Head", "今回の貧乏神は……", 40, RoomiesComicArt.Ink, TextAlignmentOptions.Center);
        R.Place(head.rectTransform, new Vector2(.5f, 1f), new Vector2(0, -40), new Vector2(800, 60), new Vector2(.5f, 1f));
        var resultName = Sfx(resultCard, "Loser", "", 96);
        R.Place(resultName.rectTransform, new Vector2(.5f, 1f), new Vector2(0, -110), new Vector2(820, 140), new Vector2(.5f, 1f));
        resultName.rectTransform.localRotation = Quaternion.Euler(0, 0, -3f);
        var resultRows = new BinbouSumoUI.Row[4];
        for (int i = 0; i < 4; i++) resultRows[i] = Row(resultCard, i, new Vector2(150, -280 - i * 64), 600, true);
        var back = Label(resultCard, "Back", "まもなく部屋にもどります", 22, new Color(RoomiesComicArt.Ink.r, RoomiesComicArt.Ink.g, RoomiesComicArt.Ink.b, .55f), TextAlignmentOptions.Center);
        R.Place(back.rectTransform, new Vector2(.5f, 0f), new Vector2(0, 24), new Vector2(800, 36), new Vector2(.5f, 0f));

        var skip = Label(root.transform, "Skip hint", "Backspace でとばす", 22, new Color(1, 1, 1, .6f), TextAlignmentOptions.Right);
        R.Place(skip.rectTransform, new Vector2(1f, 0f), new Vector2(-28, 20), new Vector2(400, 32), new Vector2(1f, 0f));

        ui.EditorAssign(all, intro, count, hud, timer, holder, holderDot.GetComponent<Image>(), haunted, hauntedLabel, fill.GetComponent<Image>(), hint, toast, rows,
            result, resultName, resultRows, skip);
        ui.EditorAssignIntroArt(firstGroup);
        // ずもうの間に隠す、ふだんの HUD（HudThemer の下のキャンバス。日・時計・共同口座・家賃・いまの目標）
        var hudThemer = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<HudThemer>(true)).FirstOrDefault();
        var hudCanvases = hudThemer != null ? hudThemer.GetComponentsInChildren<Canvas>(true).Where(c => c.isRootCanvas).ToArray() : new Canvas[0];
        if (hudCanvases.Length == 0) Debug.LogWarning("[Sumo] HUD のキャンバスが見つからない（ずもうの間も HUD が出る）");
        ui.EditorAssignHudToHide(hudCanvases);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Sumo] UI built");
    }

    /// <summary>絵を枠いっぱいに広げて置く（はみ出た所は枠で切る）。shift は枠の幅に対する横のずらし（-.5〜.5）。</summary>
    static void Envelope(RectTransform frame, string name, Sprite sprite, Vector2 shift)
    {
        var rt = R.Stretch(frame, name);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite; img.raycastTarget = false;
        var fit = rt.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = sprite.rect.width / sprite.rect.height;
        rt.anchoredPosition = new Vector2(shift.x * 520f, shift.y);
    }

    static CanvasGroup Group(Transform parent, string name)
    {
        var rt = R.Stretch(parent, name);
        var g = rt.gameObject.AddComponent<CanvasGroup>();
        g.alpha = 0f; g.interactable = false; g.blocksRaycasts = false;
        return g;
    }

    static RectTransform Panel(Transform parent, string name, Sprite sprite, Color color, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
    {
        var rt = R.Rect(parent, name, anchor, pos, size, pivot);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite; img.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        img.color = color; img.raycastTarget = false;
        return rt;
    }

    /// <summary>コミックの紙のカード（真ん中。黒い枠・網点の影）。</summary>
    static RectTransform Paper(Transform parent, string name, Vector2 size)
    {
        var shadow = Panel(parent, name + " shadow", RoomiesComicArt.Caption, new Color(0, 0, 0, .55f), new Vector2(.5f, .5f), new Vector2(12, -14), size);
        var card = Panel(parent, name, RoomiesComicArt.Caption, RoomiesComicArt.Paper, new Vector2(.5f, .5f), Vector2.zero, size);
        var dots = R.Stretch(card, "Dots", 6).gameObject.AddComponent<Image>();
        dots.sprite = RoomiesComicArt.Halftone; dots.type = Image.Type.Tiled; dots.color = new Color(.3f, .2f, .5f, .07f); dots.raycastTarget = false;
        card.localRotation = Quaternion.Euler(0, 0, -.8f);
        shadow.localRotation = card.localRotation;
        return card;
    }

    static TextMeshProUGUI Label(Transform parent, string name, string text, float size, Color color, TextAlignmentOptions align)
    {
        var t = R.Text(parent, name, text, size, color, align);
        t.lineSpacing = 0;
        return t;
    }

    static TextMeshProUGUI Sfx(Transform parent, string name, string text, float size)
    {
        var t = R.Text(parent, name, text, size, RoomiesComicArt.SfxYellow, TextAlignmentOptions.Center);
        if (RoomiesComicArt.SfxMaterial != null) t.fontSharedMaterial = RoomiesComicArt.SfxMaterial;
        t.characterSpacing = -4;
        return t;
    }

    static BinbouSumoUI.Row Row(Transform parent, int i, Vector2 pos, float width, bool onPaper)
    {
        var rt = R.Rect(parent, $"Row {i}", new Vector2(0, 1), pos, new Vector2(width, 48), new Vector2(0, 1));
        var row = new BinbouSumoUI.Row { root = rt.gameObject };
        row.dot = Panel(rt, "Dot", RoomiesComicArt.Bubble, Color.white, new Vector2(0, .5f), new Vector2(16, 0), new Vector2(24, 24)).GetComponent<Image>();
        Color text = onPaper ? RoomiesComicArt.Ink : Cream;
        row.name = Label(rt, "Name", "Player", onPaper ? 32 : 26, text, TextAlignmentOptions.Left);
        R.Place(row.name.rectTransform, new Vector2(0, .5f), new Vector2(40, 0), new Vector2(width - 170, 48), new Vector2(0, .5f));
        row.seconds = Label(rt, "Seconds", "0.0 秒", onPaper ? 30 : 26, text, TextAlignmentOptions.Right);
        R.Place(row.seconds.rectTransform, new Vector2(1, .5f), new Vector2(-46, 0), new Vector2(130, 48), new Vector2(1, .5f));
        // 貧乏神のしるし（いま持っている人・負けた人）：紫の丸に「貧」
        var mark = Panel(rt, "Binbou mark", RoomiesComicArt.Bubble, Purple, new Vector2(1, .5f), new Vector2(-4, 0), new Vector2(36, 36), new Vector2(1, .5f));
        var markText = Label(mark, "Glyph", "貧", 20, Color.white, TextAlignmentOptions.Center);
        R.Fit(markText.rectTransform, Vector2.zero, Vector2.zero);
        row.binbouMark = mark.GetComponent<Image>();
        return row;
    }

    /// <summary>画面のふちの紫（真ん中が透明、ふちが濃い）。Assets/_Art/Sumo/sumo_vignette.png</summary>
    static Sprite Vignette()
    {
        string path = TexDir + "/sumo_vignette.png";
        System.IO.Directory.CreateDirectory(TexDir);
        if (!System.IO.File.Exists(path))
        {
            const int w = 256, h = 144;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = (x + .5f) / w * 2f - 1f, v = (y + .5f) / h * 2f - 1f;
                    float d = Mathf.Sqrt(u * u * .9f + v * v * 1.1f);
                    tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01((d - .62f) / .5f) * .85f));
                }
            tex.Apply();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
        }
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        if (imp != null && imp.textureType != TextureImporterType.Sprite)
        {
            imp.textureType = TextureImporterType.Sprite; imp.spriteImportMode = SpriteImportMode.Single;
            imp.mipmapEnabled = false; imp.alphaIsTransparency = true; imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
#endif
