#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ゲームオーバー画面のプレハブを作り、シーンへ置くツール。
///
/// 規約（AGENTS.md「実行時に作らない」）：
///  ・パネル・文字・ボタンはここで実体として作る。実行時は表示の切り替えだけ。
///  ・色・文言・配置はインスペクターとシーンビューで直せる。
///
/// メニュー：
///  Roomies/UI/Rebuild Game Over Screen
///  Roomies/UI/Place Game Over Screen In Open Scene
///  Roomies/UI/Add Results To Game Over Screen（いまのプレハブに結果の行を足す。シーンは触らない）
/// </summary>
internal static class GameOverScreenBuilder
{
    private const string PrefabFolder = "Assets/_Prefabs/UI";
    private const string PrefabPath = PrefabFolder + "/GameOverScreen.prefab";

    private static readonly Color Ink = new Color(0.10f, 0.11f, 0.16f, 0.96f);
    private static readonly Color Dim = new Color(0f, 0f, 0f, 0.72f);
    private static readonly Color Red = new Color(0.95f, 0.31f, 0.33f);
    private static readonly Color Lime = new Color(0.40f, 0.85f, 0.34f);
    private static readonly Color Paper = new Color(0.97f, 0.96f, 0.93f);

    [MenuItem("Roomies/UI/Rebuild Game Over Screen")]
    private static void RebuildPrefab()
    {
        System.IO.Directory.CreateDirectory(PrefabFolder);

        var root = new GameObject("GameOverScreen");
        try
        {
            GameOverScreen screen = root.AddComponent<GameOverScreen>();

            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 9800;             // 逮捕演出(9500)より前

            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            root.AddComponent<GraphicRaycaster>();

            // 表示本体。実行時はこの Root だけを出し入れする。
            var content = new GameObject("Root", typeof(RectTransform));
            content.transform.SetParent(root.transform, false);
            Stretch((RectTransform)content.transform);

            Image dim = Panel(content.transform, "Dim", Dim);
            Stretch(dim.rectTransform);

            Image card = Panel(content.transform, "Card", Ink);
            RectTransform cardRect = card.rectTransform;
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.sizeDelta = new Vector2(880f, GameOverScreen.CardHeight);

            // 並びは GameOverScreen の定数（理由の文が3行でもボタンに重ならない）
            TextMeshProUGUI title = Label(cardRect, "Title", "GAME OVER", 86f, Red,
                new Vector2(0f, GameOverScreen.TitleTop), new Vector2(820f, GameOverScreen.TitleHeight));
            TextMeshProUGUI reason = Label(cardRect, "Reason",
                "家賃 ¥0 を払えなかった。\n大家さんに追い出されました……",
                34f, Paper, new Vector2(0f, GameOverScreen.ReasonTop),
                new Vector2(760f, GameOverScreen.ReasonHeight));
            reason.fontStyle = FontStyles.Normal;

            Button retry = CreateButton(cardRect, "RetryButton", "もう一度", Lime,
                new Vector2(-180f, GameOverScreen.ButtonBottom));
            Button menu = CreateButton(cardRect, "MenuButton", "メインメニューへ", Paper,
                new Vector2(180f, GameOverScreen.ButtonBottom));

            var serialized = new SerializedObject(screen);
            Assign(serialized, "root", content);
            Assign(serialized, "titleLabel", title);
            Assign(serialized, "reasonLabel", reason);
            Assign(serialized, "retryButton", retry);
            Assign(serialized, "menuButton", menu);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            BuildResults(screen);

            content.SetActive(false);

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[UI] ゲームオーバー画面のプレハブを作りました → {PrefabPath}");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    [MenuItem("Roomies/UI/Place Game Over Screen In Open Scene")]
    private static void PlaceInScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("[UI] Play Modeを抜けてから実行してください。");
            return;
        }

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null)
        {
            Debug.LogError("[UI] 先に Rebuild Game Over Screen を実行してください。");
            return;
        }

        if (Object.FindAnyObjectByType<GameOverScreen>() != null)
        {
            Debug.Log("[UI] このシーンには既にGameOverScreenがあります。");
            return;
        }

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        Undo.RegisterCreatedObjectUndo(instance, "Place game over screen");

        EditorSceneManager.MarkSceneDirty(instance.scene);
        Selection.activeGameObject = instance;
        Debug.Log($"[UI] {instance.scene.name} にゲームオーバー画面を置きました（シーンを保存してください）");
    }

    // ---- 結果（暮らした日数・いちばん稼いだ人・いちばん使った人） ----

    private const string HudFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/MPLUSU-Black SDF.asset";

    /// <summary>
    /// プレハブの中身だけを書き換えて、結果の行を足す（シーンには触らない。シーンの画面はプレハブのインスタンスなので一緒に変わる）。
    /// 何度実行しても同じ結果（前の Results は作り直す）。カードの色とフォントは HUD に合わせる。
    /// </summary>
    [MenuItem("Roomies/UI/Add Results To Game Over Screen")]
    private static void AddResultsToPrefab()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("[UI] Play Modeを抜けてから実行してください。");
            return;
        }

        GameObject contents = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            GameOverScreen screen = contents.GetComponent<GameOverScreen>();
            if (screen == null)
            {
                Debug.LogError($"[UI] {PrefabPath} に GameOverScreen がありません。");
                return;
            }

            if (!BuildResults(screen)) return;
            PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath);
            Debug.Log($"[UI] ゲームオーバー画面に結果の行を足しました → {PrefabPath}");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }
    }

    /// <summary>batchmode の -executeMethod GameOverScreenBuilder.BatchAddResults から呼ぶ（中身はメニューと同じ）。</summary>
    public static void BatchAddResults() => AddResultsToPrefab();

    private static bool BuildResults(GameOverScreen screen)
    {
        var serialized = new SerializedObject(screen);
        var title = serialized.FindProperty("titleLabel").objectReferenceValue as TextMeshProUGUI;
        if (title == null || !(title.transform.parent is RectTransform card))
        {
            Debug.LogError("[UI] GameOverScreen の Title（カードの子）が見つかりません。");
            return false;
        }

        // 前に置いた結果は作り直す
        Transform old = card.Find("Results");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        var group = new GameObject("Results", typeof(RectTransform));
        group.transform.SetParent(card, false);
        var groupRect = (RectTransform)group.transform;
        groupRect.anchorMin = groupRect.anchorMax = groupRect.pivot = new Vector2(0.5f, 1f);
        groupRect.sizeDelta = new Vector2(760f, GameOverScreen.ResultsHeight);
        groupRect.anchoredPosition = new Vector2(0f, GameOverScreen.ResultsTop);
        // 理由の文より後ろ・ボタンより前に並べる
        group.transform.SetSiblingIndex(title.transform.GetSiblingIndex() + 2);

        // 暮らした日数：大きく真ん中に
        Label(groupRect, "DaysCaption", "暮らした日数", 26f,
            new Color(1f, 1f, 1f, 0.72f), new Vector2(0f, 0f), new Vector2(760f, 36f));
        TextMeshProUGUI daysValue = Label(groupRect, "DaysValue", "0日", 80f, UITheme.Sun,
            new Vector2(0f, -34f), new Vector2(760f, 96f));

        TextMeshProUGUI earner = ResultRow(groupRect, "TopEarnerRow", "いちばん稼いだ人", UITheme.Lime, -146f);
        TextMeshProUGUI spender = ResultRow(groupRect, "TopSpenderRow", "いちばん使った人", UITheme.Pink, -242f);

        // HUD と同じ面の色・縁・フォントにそろえる（名前と参照は変えない）
        Image cardImage = card.GetComponent<Image>();
        if (cardImage != null) cardImage.color = UITheme.MenuInk;
        Outline edge = card.GetComponent<Outline>();
        if (edge == null) edge = card.gameObject.AddComponent<Outline>();
        edge.effectColor = UITheme.MenuEdge;
        edge.effectDistance = new Vector2(3f, -3f);

        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(HudFontPath);
        foreach (TMP_Text text in card.GetComponentsInChildren<TMP_Text>(true))
        {
            if (font != null) text.font = font;
            text.fontStyle = FontStyles.Normal;   // Black は元から太い
        }
        title.color = UITheme.Red;

        Assign(serialized, "resultsGroup", groupRect);
        Assign(serialized, "daysValueLabel", daysValue);
        Assign(serialized, "topEarnerValueLabel", earner);
        Assign(serialized, "topSpenderValueLabel", spender);
        serialized.ApplyModifiedPropertiesWithoutUndo();

        // カードの高さと、見出し・理由・結果・ボタンの並びを GameOverScreen の定数にそろえる
        screen.EditorFixLayout();
        return true;
    }

    /// <summary>左に見出し、右に「名前 ¥金額」の 1 行。値の文字を返す。</summary>
    private static TextMeshProUGUI ResultRow(RectTransform parent, string name, string caption, Color accent, float top)
    {
        Image row = Panel(parent, name, UITheme.MenuInkSoft);
        RectTransform rect = row.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
        rect.sizeDelta = new Vector2(760f, 84f);
        rect.anchoredPosition = new Vector2(0f, top);

        Image bar = Panel(rect, "Accent", accent);
        RectTransform barRect = bar.rectTransform;
        barRect.anchorMin = new Vector2(0f, 0f);
        barRect.anchorMax = new Vector2(0f, 1f);
        barRect.pivot = new Vector2(0f, 0.5f);
        barRect.sizeDelta = new Vector2(10f, 0f);
        barRect.anchoredPosition = Vector2.zero;

        TextMeshProUGUI captionLabel = Label(rect, "Caption", caption, 26f, accent,
            Vector2.zero, Vector2.zero);
        RectTransform c = captionLabel.rectTransform;
        c.anchorMin = new Vector2(0f, 0f); c.anchorMax = new Vector2(0f, 1f); c.pivot = new Vector2(0f, 0.5f);
        c.sizeDelta = new Vector2(250f, 0f); c.anchoredPosition = new Vector2(34f, 0f);
        captionLabel.alignment = TextAlignmentOptions.MidlineLeft;

        TextMeshProUGUI value = Label(rect, "Value", "なまえ  ¥0", 36f, Paper, Vector2.zero, Vector2.zero);
        RectTransform v = value.rectTransform;
        v.anchorMin = new Vector2(0f, 0f); v.anchorMax = new Vector2(1f, 1f); v.pivot = new Vector2(1f, 0.5f);
        v.offsetMin = new Vector2(300f, 0f); v.offsetMax = new Vector2(-28f, 0f);
        value.alignment = TextAlignmentOptions.MidlineRight;
        value.enableAutoSizing = true;     // 名前が長い・同点で何人も並ぶときは縮める
        value.fontSizeMin = RoomiesRoomFixes.LongNameMinFont;   // 32 文字の名前も入るように（2026/12/14。前は 20）
        value.fontSizeMax = 36f;
        value.textWrappingMode = TextWrappingModes.NoWrap;
        value.overflowMode = TextOverflowModes.Ellipsis;
        return value;
    }

    // ---- 部品 ----

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static Image Panel(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.color = color;
        return image;
    }

    private static TextMeshProUGUI Label(Transform parent, string name, string text,
                                         float size, Color color,
                                         Vector2 anchoredPosition, Vector2 sizeDelta)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        var label = go.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = size;
        label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.fontStyle = FontStyles.Bold;
        label.raycastTarget = false;

        RectTransform rect = label.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.sizeDelta = sizeDelta;
        rect.anchoredPosition = anchoredPosition;
        return label;
    }

    private static Button CreateButton(Transform parent, string name, string text,
                                       Color color, Vector2 anchoredPosition)
    {
        Image background = Panel(parent, name, color);
        RectTransform rect = background.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.sizeDelta = new Vector2(320f, 84f);
        rect.anchoredPosition = anchoredPosition;

        var button = background.gameObject.AddComponent<Button>();
        button.targetGraphic = background;

        var labelGo = new GameObject("Label", typeof(RectTransform));
        labelGo.transform.SetParent(background.transform, false);
        var label = labelGo.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = 30f;
        label.color = new Color(0.10f, 0.11f, 0.16f);
        label.alignment = TextAlignmentOptions.Center;
        label.fontStyle = FontStyles.Bold;
        label.raycastTarget = false;
        Stretch(label.rectTransform);

        return button;
    }

    private static void Assign(SerializedObject serialized, string field, Object value)
    {
        SerializedProperty property = serialized.FindProperty(field);
        if (property == null)
        {
            Debug.LogWarning($"[UI] {field} が見つかりません。");
            return;
        }
        property.objectReferenceValue = value;
    }
}
#endif
