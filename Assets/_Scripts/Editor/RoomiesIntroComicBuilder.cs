#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 導入コミックの配置ツール（実行時には動かない）。
///   Roomies/Story/Build Intro Comic      … 台本（Assets/_Story/IntroComic.txt）を読んで、GameRoomUI に IntroComicUI（ページ・コマ・吹き出し）を作り直す
///   Roomies/Story/Place Intro Comic Sync … GameRoom に IntroComicSync（何コマ目かを全員に配る係。NetworkObject）を置く
/// 両方のシーンを開いて実行する。Build は開いていれば GameRoom の IntroComicSync のコマ数もそろえる。
///
/// コマの割り付け（ページの中）：ページは本のような縦長で、コマの縦横は絵の縦横（wide 2:1・tall 2:3・square 1:1）。splash は横長のページ全部。
/// 「wide が何枚か＋最後に tall が 1 枚」のページだけ、tall を右の縦の列にする（2 ページ目）。
/// 絵が届いていれば Assets/_Art/Comic/&lt;コマID&gt;.jpg（ArtSource/Story/make_story_art.py が入れる）を貼る。無ければ仮の絵（色の板・網点・コマID・場面の説明）。
/// 吹き出しなどの位置は台本の行の順に自動で決まる。シーンで動かしても、実行し直すと戻る。
/// </summary>
internal static class RoomiesIntroComicBuilder
{
    const string ScriptPath = "Assets/_Story/IntroComic.txt";
    const int SortingOrder = 9500;          // PC の画面（9200）より上、日の切り替え（10000）より下

    // ページの形：ふつうのページは本のような縦長（幅 BaseW。コマの形＝絵の形になるよう高さが決まる）、splash（表紙・最後）は横長。
    // どれも高さ MaxPageH まで（上にページの見出し、下に案内の帯が入る）。高すぎるページは、形を保ったまま縮める
    static readonly Vector2 SplashSize = new Vector2(1680, 945);
    static readonly Vector2 BookSize = new Vector2(1760, 990);
    const float BaseW = 920f, MaxPageH = 940f, MaxPageW = 1760f;
    const float PageY = 0f;
    const float Gutter = 18f;
    const float Margin = 26f;

    [MenuItem("Roomies/Story/Build Intro Comic")]
    internal static void Build()
    {
        Scene ui = SceneManager.GetSceneByName("GameRoomUI");
        if (!ui.IsValid() || !ui.isLoaded) { Debug.LogWarning("[IntroComic] GameRoomUI を開いて実行する"); return; }
        var src = AssetDatabase.LoadAssetAtPath<TextAsset>(ScriptPath);
        if (src == null) { Debug.LogError($"[IntroComic] 台本が無い：{ScriptPath}"); return; }
        var warnings = new List<string>();
        var pages = IntroComicScript.Parse(src.text, warnings);
        foreach (var w in warnings) Debug.LogWarning("[IntroComic] 台本：" + w);
        if (pages.Count == 0) { Debug.LogError("[IntroComic] 台本にページが無い"); return; }

        RoomiesComicArt.Load();

        var old = ui.GetRootGameObjects().FirstOrDefault(g => g.name == "IntroComicUI");
        if (old != null) Object.DestroyImmediate(old);

        var root = new GameObject("IntroComicUI", typeof(RectTransform));
        measureParent = root.transform;
        SceneManager.MoveGameObjectToScene(root, ui);
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = SortingOrder;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;
        root.AddComponent<GraphicRaycaster>();
        var group = root.AddComponent<CanvasGroup>();
        group.alpha = 0f; group.interactable = false; group.blocksRaycasts = false;
        var comic = root.AddComponent<IntroComicUI>();

        // 後ろ（部屋）を暗く。クリックを部屋へ通さない
        var dim = Stretch(root.transform, "Dim");
        var dimImg = dim.gameObject.AddComponent<Image>();
        dimImg.color = new Color(.05f, .04f, .07f, .985f);   // HUD の紙（目標）が透けて案内の字と重ならない濃さ
        dimImg.raycastTarget = true;
        // 網点をうすく重ねる（印刷物の感じ）
        var dots = Stretch(root.transform, "Dim dots");
        var dotsImg = dots.gameObject.AddComponent<Image>();
        dotsImg.sprite = RoomiesComicArt.Halftone; dotsImg.type = Image.Type.Tiled; dotsImg.pixelsPerUnitMultiplier = 1.4f;
        dotsImg.color = new Color(.35f, .25f, .5f, .18f); dotsImg.raycastTarget = false;

        var book = Rect(root.transform, "Book", new Vector2(.5f, .5f), new Vector2(0, PageY), BookSize);
        var pageRoots = new List<RectTransform>();
        var panelRefs = new List<IntroComicUI.PanelRef>();
        int seed = 7;

        for (int pi = 0; pi < pages.Count; pi++)
        {
            var page = pages[pi];
            var (rects, pageSize) = Layout(page.Panels.Select(p => p.Shape).ToList());
            // ページ：真ん中に置き、左の真ん中を軸に（めくるとき左へたたむ）
            var pr = Rect(book, $"Page {pi}", new Vector2(.5f, .5f), new Vector2(-pageSize.x / 2f, 0f), pageSize, new Vector2(0f, .5f));
            pr.gameObject.AddComponent<CanvasGroup>();
            var shadow = Rect(pr, "Shadow", new Vector2(.5f, .5f), new Vector2(10, -12), pageSize);
            var shImg = shadow.gameObject.AddComponent<Image>(); shImg.color = new Color(0, 0, 0, .45f); shImg.raycastTarget = false;
            var paper = Stretch(pr, "Paper");
            var paperImg = paper.gameObject.AddComponent<Image>();
            paperImg.sprite = RoomiesComicArt.Paper_; paperImg.type = Image.Type.Tiled; paperImg.color = RoomiesComicArt.Paper;
            paperImg.raycastTarget = false;
            pr.gameObject.SetActive(false);
            pageRoots.Add(pr);

            for (int k = 0; k < page.Panels.Count; k++)
            {
                var panel = page.Panels[k];
                var r = rects[k];
                var pref = BuildPanel(pr, panel, r, ref seed);
                pref.page = pi;
                panelRefs.Add(pref);
            }

            // ページの見出し（左上の黄色い帯。見出しが無いページは出さない）
            if (!string.IsNullOrEmpty(page.Title))
            {
                var tag = Rect(pr, "Title", new Vector2(0f, 1f), new Vector2(Margin - 6, 14), new Vector2(10, 52), new Vector2(0f, 0f));
                var tagImg = tag.gameObject.AddComponent<Image>();
                tagImg.sprite = RoomiesComicArt.Caption; tagImg.type = Image.Type.Sliced; tagImg.color = RoomiesComicArt.Ink; tagImg.raycastTarget = false;
                var t = Text(tag, "Label", page.Title, 28, RoomiesComicArt.CaptionYellow, TextAlignmentOptions.Left);
                float w = Measure(page.Title, 28, 2000, false).x;
                tag.sizeDelta = new Vector2(w + 40, 52);
                Fit(t.rectTransform, new Vector2(20, 0), new Vector2(-20, 0));
                tag.localRotation = Quaternion.Euler(0, 0, 1.2f);
            }
        }

        // 下の帯：案内（左）・ページ（真ん中）・スキップ（右。ホストだけ）
        var hint = Text(root.transform, "Hint", "クリック・スペースで次へ", 26, new Color(1f, .96f, .86f, .9f), TextAlignmentOptions.Left);
        Place(hint.rectTransform, new Vector2(0f, 0f), new Vector2(80, 24), new Vector2(900, 44), new Vector2(0f, 0f));
        var pageLabel = Text(root.transform, "Page", "", 24, new Color(1f, .96f, .86f, .6f), TextAlignmentOptions.Center);
        Place(pageLabel.rectTransform, new Vector2(.5f, 0f), new Vector2(0, 24), new Vector2(300, 44), new Vector2(.5f, 0f));
        var skipRect = Rect(root.transform, "Skip", new Vector2(1f, 0f), new Vector2(-80, 20), new Vector2(200, 56), new Vector2(1f, 0f));
        var skipImg = skipRect.gameObject.AddComponent<Image>();
        skipImg.sprite = RoomiesComicArt.Balloon; skipImg.type = Image.Type.Sliced; skipImg.pixelsPerUnitMultiplier = 2f;
        skipImg.color = new Color(1f, .96f, .86f);
        var skip = skipRect.gameObject.AddComponent<Button>();
        skip.targetGraphic = skipImg;
        var skipText = Text(skipRect, "Label", "スキップ  >>", 26, RoomiesComicArt.Ink, TextAlignmentOptions.Center);
        Fit(skipText.rectTransform, Vector2.zero, Vector2.zero);

        comic.EditorAssign(group, pageRoots.ToArray(), panelRefs.ToArray(), hint, skip, pageLabel);
        EditorSceneManager.MarkSceneDirty(ui);
        EditorSceneManager.SaveScene(ui);

        // GameRoom の IntroComicSync のコマ数をそろえる（開いていれば）
        Scene room = SceneManager.GetSceneByName("GameRoom");
        var sync = room.IsValid() && room.isLoaded
            ? room.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<IntroComicSync>(true)).FirstOrDefault()
            : null;
        if (sync != null)
        {
            sync.EditorSetPanelCount(panelRefs.Count);
            EditorSceneManager.MarkSceneDirty(sync.gameObject.scene);
            EditorSceneManager.SaveScene(sync.gameObject.scene);
        }
        else Debug.LogWarning("[IntroComic] GameRoom に IntroComicSync が無い（Place Intro Comic Sync を実行する）");

        int arts = panelRefs.Count(p => p.panel.Find("Art/Picture") != null);
        Debug.Log($"[IntroComic] built: {pages.Count} pages, {panelRefs.Count} panels, 絵 {arts} 枚（残りは仮の絵）");
    }

    [MenuItem("Roomies/Story/Place Intro Comic Sync")]
    internal static void PlaceSync()
    {
        Scene scene = SceneManager.GetSceneByName("GameRoom");
        if (!scene.IsValid() || !scene.isLoaded) { Debug.LogWarning("[IntroComic] GameRoom を開いて実行する"); return; }
        var go = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "IntroComicSync");
        if (go == null) { go = new GameObject("IntroComicSync"); SceneManager.MoveGameObjectToScene(go, scene); }
        if (go.GetComponent<NetworkObject>() == null) go.AddComponent<NetworkObject>();
        var sync = go.GetComponent<IntroComicSync>();
        if (sync == null) sync = go.AddComponent<IntroComicSync>();
        var src = AssetDatabase.LoadAssetAtPath<TextAsset>(ScriptPath);
        if (src != null) sync.EditorSetPanelCount(IntroComicScript.CountPanels(IntroComicScript.Parse(src.text)));
        EditorUtility.SetDirty(go);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[IntroComic] IntroComicSync placed in GameRoom");
    }

    // ================================================================ コマの割り付け
    /// <summary>
    /// ページの中のコマの四角（ページの左下が 0,0）と、ページの大きさ。コマの縦横は絵の縦横に合わせる
    /// （wide 2:1・tall 2:3・square 1:1。絵を切らずに枠いっぱいに貼れるように）。
    ///  ・splash（か 1 コマだけ）：横長のページ全部
    ///  ・「wide が何枚か＋最後に tall 1 枚」：wide を左に縦に積み、tall を右の列に（2 ページ目）
    ///  ・ほか：wide は 1 行を使い、続く tall・square は同じ行に並べる
    /// </summary>
    internal static (List<Rect> rects, Vector2 size) Layout(List<string> shapes)
    {
        var result = new List<Rect>();
        if (shapes.Count == 0) return (result, new Vector2(BaseW, BaseW));
        if (shapes.Contains("splash") || shapes.Count == 1)
        {
            var area = new Rect(Margin, Margin, SplashSize.x - Margin * 2, SplashSize.y - Margin * 2);
            foreach (var _ in shapes) result.Add(area);
            return (result, SplashSize);
        }

        float W = BaseW - Margin * 2;
        // 上から測った四角（x, 上からの y, 幅, 高さ）
        var cells = new Rect[shapes.Count];
        float height;
        int tallCount = shapes.Count(s => s == "tall");
        if (tallCount == 1 && shapes[shapes.Count - 1] == "tall" && shapes.Take(shapes.Count - 1).All(s => s == "wide"))
        {
            // 左の wide n 枚の高さの合計 = 右の tall の高さ になる幅を解く
            int n = shapes.Count - 1;
            float wl = (W - Gutter - (2f / 3f) * (n - 1) * Gutter) / (1f + n / 3f);
            float hw = wl / 2f;
            height = n * hw + (n - 1) * Gutter;
            for (int i = 0; i < n; i++) cells[i] = new Rect(0, (hw + Gutter) * i, wl, hw);
            cells[n] = new Rect(wl + Gutter, 0, W - wl - Gutter, height);
        }
        else
        {
            var rows = new List<List<int>>();
            for (int i = 0; i < shapes.Count; i++)
            {
                if (shapes[i] == "wide" || rows.Count == 0 || shapes[rows[rows.Count - 1][0]] == "wide") rows.Add(new List<int>());
                rows[rows.Count - 1].Add(i);
            }
            float top = 0f;
            foreach (var row in rows)
            {
                int n = row.Count;
                float w = (W - Gutter * (n - 1)) / n;
                float h = shapes[row[0]] == "wide" ? W / 2f : w * (row.Any(i => shapes[i] == "tall") ? 1.5f : 1f);
                for (int k = 0; k < n; k++) cells[row[k]] = new Rect((w + Gutter) * k, top, w, h);
                top += h + Gutter;
            }
            height = top - Gutter;
        }

        // 形を保ったまま、画面に入るいちばん大きな大きさにする（高さ MaxPageH・幅 MaxPageW まで）
        float scale = Mathf.Min((MaxPageH - Margin * 2) / height, (MaxPageW - Margin * 2) / W);
        var size = new Vector2(W * scale + Margin * 2, height * scale + Margin * 2);
        foreach (var c in cells)
            result.Add(new Rect(Margin + c.x * scale, size.y - Margin - (c.y + c.height) * scale, c.width * scale, c.height * scale));
        return (result, size);
    }

    // ================================================================ コマ
    static IntroComicUI.PanelRef BuildPanel(RectTransform page, IntroComicScript.Panel panel, Rect r, ref int seed)
    {
        var pref = new IntroComicUI.PanelRef();
        var root = Rect(page, $"Panel {panel.Id}", new Vector2(0, 0), new Vector2(r.x, r.y), new Vector2(r.width, r.height), new Vector2(0, 0));
        root.gameObject.AddComponent<CanvasGroup>();
        root.gameObject.SetActive(false);
        pref.panel = root;

        // 絵（枠の内側で切り抜く）
        var art = Stretch(root, "Art", 5);
        var artBg = art.gameObject.AddComponent<Image>();
        artBg.color = Color.white; artBg.raycastTarget = false;
        art.gameObject.AddComponent<RectMask2D>();
        Sprite sprite = RoomiesComicArt.PanelArt(panel.Id);
        if (sprite != null)
        {
            var pic = Stretch(art, "Picture");
            var img = pic.gameObject.AddComponent<Image>();
            img.sprite = sprite; img.raycastTarget = false;
            var fit = pic.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = sprite.rect.width / sprite.rect.height;
        }
        else Placeholder(art, panel, r);

        // 黒い枠
        var frame = Stretch(root, "Frame");
        var frameImg = frame.gameObject.AddComponent<Image>();
        frameImg.sprite = RoomiesComicArt.Frame; frameImg.type = Image.Type.Sliced; frameImg.color = RoomiesComicArt.Ink;
        frameImg.raycastTarget = false;

        // 吹き出し・ナレーション・効果の文字
        var pops = new List<RectTransform>();
        var placed = new List<Rect>();          // 置いた吹き出しの四角（コマの左上が 0,0、下が負）
        float captionTop = -16f;
        int balloons = panel.Lines.Count(l => l.Kind == IntroComicScript.LineKind.Say || l.Kind == IntroComicScript.LineKind.Think);
        int balloonIndex = 0, sfxIndex = 0;
        bool splash = panel.Shape == "splash";
        bool small = r.width < 420f;   // 細いコマ（1 ページに 3 つ並ぶ四角など）は字を小さく
        foreach (var line in panel.Lines)
        {
            seed = seed * 1103515245 + 12345;
            float jitter = ((seed >> 8) & 0xff) / 255f - .5f;
            switch (line.Kind)
            {
                case IntroComicScript.LineKind.Caption:
                {
                    var cap = CaptionBox(root, line.Text, splash ? 40 : small ? 22 : 26, r.width * (splash ? .7f : .86f));
                    cap.anchorMin = cap.anchorMax = new Vector2(0, 1); cap.pivot = new Vector2(0, 1);
                    cap.anchoredPosition = new Vector2(16, captionTop);
                    if (splash && panel.Lines.IndexOf(line) == panel.Lines.Count - 1 && panel.Lines.Count > 1)
                    {
                        // splash の最後のナレーションは下の真ん中に大きく（締めの一言）
                        cap.anchorMin = cap.anchorMax = new Vector2(.5f, 0); cap.pivot = new Vector2(.5f, 0);
                        cap.anchoredPosition = new Vector2(0, 40);
                    }
                    else { placed.Add(new Rect(16, captionTop - cap.sizeDelta.y, cap.sizeDelta.x, cap.sizeDelta.y)); captionTop -= cap.sizeDelta.y + 10; }
                    cap.localRotation = Quaternion.Euler(0, 0, jitter * 1.5f);
                    pops.Add(cap);
                    break;
                }
                case IntroComicScript.LineKind.Say:
                case IntroComicScript.LineKind.Think:
                {
                    bool think = line.Kind == IntroComicScript.LineKind.Think;
                    var b = BalloonBox(root, line.Text, line.Speaker, think, splash ? 36 : small ? 24 : 30, Mathf.Min(r.width * (small ? .92f : .8f), 520));
                    // 横に並べる（話す順に左から）。ナレーションの下から。前の吹き出しと重なるなら、その下へずらす（細いコマでは縦に並ぶ）
                    float slot = (balloonIndex + .5f) / Mathf.Max(1, balloons);
                    float x = Mathf.Lerp(b.sizeDelta.x * .5f + 20, r.width - b.sizeDelta.x * .5f - 20, balloons == 1 ? .55f : slot);
                    // 同じ行の吹き出しは上をそろえる（12/9 ゆせさん「吹き出しがずれてる」：前は 1 つおきに 26 下げていた）
                    float y = captionTop - 14;
                    var box = new Rect(x - b.sizeDelta.x * .5f, y - b.sizeDelta.y, b.sizeDelta.x, b.sizeDelta.y + 40);   // 下のしっぽの分も
                    for (int guard = 0; guard < 8; guard++)
                    {
                        var hit = placed.Where(o => o.Overlaps(box)).ToList();
                        if (hit.Count == 0) break;
                        y = hit.Min(o => o.yMin) - 10;
                        box.y = y - b.sizeDelta.y;
                    }
                    placed.Add(box);
                    b.anchorMin = b.anchorMax = new Vector2(0, 1); b.pivot = new Vector2(.5f, 1);
                    b.anchoredPosition = new Vector2(x, y);
                    if (r.height + y - b.sizeDelta.y < 40) Debug.LogWarning($"[IntroComic] {panel.Id} の吹き出しがコマに入りきらない（台本の文を短くするか、コマの形を変える）");
                    balloonIndex++;
                    pops.Add(b);
                    break;
                }
                case IntroComicScript.LineKind.Sfx:
                {
                    var s = Sfx(root, line.Text, Mathf.Clamp(Mathf.Min(r.width, r.height) * .2f, 70, splash ? 150 : 120));
                    float sx = sfxIndex % 2 == 0 ? .68f : .3f;
                    s.anchorMin = s.anchorMax = new Vector2(sx + jitter * .1f, .3f + jitter * .08f);
                    s.anchoredPosition = Vector2.zero;
                    s.localRotation = Quaternion.Euler(0, 0, (sfxIndex % 2 == 0 ? -9f : 8f) + jitter * 6f);
                    sfxIndex++;
                    pops.Add(s);
                    break;
                }
            }
        }
        foreach (var p in pops)
        {
            p.gameObject.AddComponent<CanvasGroup>();
            p.gameObject.SetActive(false);
        }
        pref.pops = pops.ToArray();
        return pref;
    }

    /// <summary>仮の絵：話す人の色の板に明暗と網点、真ん中にコマIDと場面の説明。</summary>
    static void Placeholder(RectTransform art, IntroComicScript.Panel panel, Rect r)
    {
        var speakers = panel.Lines.Where(l => l.Speaker.Length > 0 && l.Speaker != "all").Select(l => l.Speaker).Distinct().ToList();
        Color baseColor = speakers.Count > 0 ? RoomiesComicArt.Speaker(speakers[0]) : new Color(.42f, .36f, .62f);
        var bg = Stretch(art, "Placeholder");
        var bgImg = bg.gameObject.AddComponent<Image>();
        bgImg.sprite = RoomiesComicArt.Shade; bgImg.color = Color.Lerp(baseColor, Color.white, .1f); bgImg.raycastTarget = false;
        // 2 人目・3 人目の色を斜めの帯で
        for (int i = 1; i < speakers.Count; i++)
        {
            var band = Rect(bg, "Band " + speakers[i], new Vector2(.5f, .5f), new Vector2(-r.width * .1f + i * r.width * .28f, 0), new Vector2(r.width * .22f, r.height * 2.2f));
            band.localRotation = Quaternion.Euler(0, 0, -24);
            var bi = band.gameObject.AddComponent<Image>(); bi.color = RoomiesComicArt.Speaker(speakers[i]); bi.raycastTarget = false;
        }
        var dots = Stretch(art, "Dots");
        var di = dots.gameObject.AddComponent<Image>();
        di.sprite = RoomiesComicArt.Halftone; di.type = Image.Type.Tiled; di.pixelsPerUnitMultiplier = 1f;
        di.color = new Color(0, 0, 0, .22f); di.raycastTarget = false;
        var label = Text(art, "Placeholder label", $"<size=70%>仮の絵</size>  {panel.Id}\n<size=62%>{panel.Art}</size>", 40,
            new Color(1, 1, 1, .78f), TextAlignmentOptions.Center);
        label.textWrappingMode = TextWrappingModes.Normal;
        Fit(label.rectTransform, new Vector2(30, 30), new Vector2(-30, -30));
    }

    static RectTransform CaptionBox(RectTransform parent, string text, float size, float maxWidth)
    {
        var box = Rect(parent, "Caption", new Vector2(0, 1), Vector2.zero, new Vector2(100, 50), new Vector2(0, 1));
        var img = box.gameObject.AddComponent<Image>();
        img.sprite = RoomiesComicArt.Caption; img.type = Image.Type.Sliced; img.color = RoomiesComicArt.CaptionYellow; img.raycastTarget = false;
        var t = Text(box, "Text", text, size, RoomiesComicArt.Ink, TextAlignmentOptions.Left);
        t.textWrappingMode = TextWrappingModes.Normal;
        Vector2 pref = Measure(text, size, maxWidth - 36, true);
        box.sizeDelta = new Vector2(Mathf.Min(maxWidth, pref.x + 36), pref.y + 22);
        Fit(t.rectTransform, new Vector2(18, 10), new Vector2(-18, -12));
        return box;
    }

    static RectTransform BalloonBox(RectTransform parent, string text, string speaker, bool think, float size, float maxWidth)
    {
        var box = Rect(parent, (think ? "Think " : "Say ") + speaker, new Vector2(0, 1), Vector2.zero, new Vector2(100, 60), new Vector2(.5f, 1));
        Vector2 pref = Measure(text, size, maxWidth - 70, true);
        box.sizeDelta = new Vector2(Mathf.Max(120, pref.x + 70), pref.y + 50);

        var body = Stretch(box, "Body");
        var img = body.gameObject.AddComponent<Image>();
        img.sprite = RoomiesComicArt.Balloon; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = think ? 1f : 1.3f;
        img.color = Color.white; img.raycastTarget = false;
        // しっぽ（下へ）。考えているときは小さな丸 2 つ
        // しっぽは吹き出しの上に重ねる（12/9 ゆせさん「枠と▽の間に線」：前は下に置いたので、枠の下のふちがしっぽの口を横切っていた）。
        // しっぽの上の白い所（RoomiesComicArt.TailPixel）が枠の下のふちを隠して、枠としっぽが一続きの線になる
        if (think)
        {
            for (int i = 0; i < 2; i++)
            {
                var b = Rect(box, "Bubble " + i, new Vector2(.42f, 0), new Vector2(-10 - i * 18, -16 - i * 26), Vector2.one * (24 - i * 9));
                var bi = b.gameObject.AddComponent<Image>(); bi.sprite = RoomiesComicArt.Bubble; bi.raycastTarget = false;
            }
        }
        else
        {
            var tail = Rect(box, "Tail", new Vector2(.4f, 0), new Vector2(0, -34), new Vector2(42, 48), new Vector2(.5f, 0));
            var ti = tail.gameObject.AddComponent<Image>(); ti.sprite = RoomiesComicArt.Tail; ti.raycastTarget = false;
        }
        // 話す人の色のしるし（左上の小さな丸。誰のせりふか分かるように）。枠の角の丸みの内側に入れる（前は枠の線の上に乗っていた）
        if (speaker.Length > 0)
        {
            var dot = Rect(box, "Speaker", new Vector2(0, 1), think ? new Vector2(30, -30) : new Vector2(24, -24), new Vector2(18, 18));
            var di = dot.gameObject.AddComponent<Image>(); di.sprite = RoomiesComicArt.Bubble; di.color = RoomiesComicArt.Speaker(speaker); di.raycastTarget = false;
        }
        var t = Text(box, "Text", text, size, RoomiesComicArt.Ink, TextAlignmentOptions.Center);
        t.textWrappingMode = TextWrappingModes.Normal;
        Fit(t.rectTransform, new Vector2(35, 22), new Vector2(-35, -24));
        return box;
    }

    static RectTransform Sfx(RectTransform parent, string text, float size)
    {
        var t = Text(parent, "Sfx " + text, text, size, RoomiesComicArt.SfxYellow, TextAlignmentOptions.Center);
        if (RoomiesComicArt.SfxMaterial != null) t.fontSharedMaterial = RoomiesComicArt.SfxMaterial;
        t.characterSpacing = -6;
        var rt = t.rectTransform;
        Vector2 pref = Measure(text, size, 3000, false, RoomiesComicArt.SfxMaterial, -6);
        rt.sizeDelta = pref + new Vector2(30, 20);
        rt.pivot = new Vector2(.5f, .5f);
        return rt;
    }

    // ================================================================ 小さな道具
    static Transform measureParent;

    /// <summary>
    /// 文の大きさを測る。コマやページは作るとすぐ非表示にするので、その下の TMP では折り返しのある文の幅が 0 になる
    /// （2026/12/04 の batchmode の写真で、字が縦に 1 文字ずつ並んだ）。表示している親（キャンバスのルート）の下に一時的な文を作って測る。
    /// </summary>
    static Vector2 Measure(string text, float size, float maxWidth, bool wrap, Material mat = null, float spacing = 0f)
    {
        var t = Text(measureParent, "measure", text, size, Color.white, TextAlignmentOptions.TopLeft);
        if (mat != null) t.fontSharedMaterial = mat;
        t.characterSpacing = spacing;
        t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        t.rectTransform.sizeDelta = new Vector2(maxWidth, 2000);
        t.ForceMeshUpdate(true, true);
        Vector2 pref = t.GetPreferredValues(text, maxWidth, 2000);
        Object.DestroyImmediate(t.gameObject);
        return new Vector2(Mathf.Min(pref.x, maxWidth), pref.y);
    }
    internal static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot ?? new Vector2(.5f, .5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    internal static RectTransform Stretch(Transform parent, string name, float inset = 0)
    {
        var rt = Rect(parent, name, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset, inset); rt.offsetMax = new Vector2(-inset, -inset);
        return rt;
    }

    internal static void Fit(RectTransform rt, Vector2 offsetMin, Vector2 offsetMax)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(.5f, .5f);
        rt.offsetMin = offsetMin; rt.offsetMax = offsetMax;
    }

    internal static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size, Vector2 pivot)
    {
        rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot; rt.anchoredPosition = pos; rt.sizeDelta = size;
    }

    internal static TextMeshProUGUI Text(Transform parent, string name, string text, float size, Color color, TextAlignmentOptions align)
    {
        var rt = Rect(parent, name, new Vector2(.5f, .5f), Vector2.zero, new Vector2(200, 50));
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = RoomiesComicArt.Font;
        if (RoomiesComicArt.TextMaterial != null) t.fontSharedMaterial = RoomiesComicArt.TextMaterial;
        t.text = text; t.fontSize = size; t.color = color; t.alignment = align;
        t.textWrappingMode = TextWrappingModes.NoWrap; t.overflowMode = TextOverflowModes.Overflow; t.raycastTarget = false;
        t.lineSpacing = -8;
        return t;
    }
}
#endif
