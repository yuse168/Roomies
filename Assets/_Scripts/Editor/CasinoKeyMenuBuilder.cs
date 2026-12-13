#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// カジノの鍵を買う画面（Codex 2026/12/08 #6、見た目 2026/12/08）。GameRoomUI の「CasinoKeyMenu」。
/// ほかのゲーム中の画面（家賃の支払い RentPaymentUI など）と同じ作り：うす暗い背景・濃い面＋白いフチのカード・上の札・カプセルのボタン。
/// 部品の名前は CasinoKeyMenu のインスペクターの参照でつながる（名前で探さない）。
/// </summary>
public static class CasinoKeyMenuBuilder
{
    static readonly Color CasinoGold = new Color(.96f, .70f, .22f);
    static readonly Color Floor2 = new Color(.86f, .30f, .52f);
    static readonly Color Floor3 = new Color(.48f, .32f, .86f);

    [MenuItem("Roomies/Casino/Build Key Menu")]
    public static void Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != "Assets/_Scenes/GameRoomUI.unity") scene = EditorSceneManager.OpenScene("Assets/_Scenes/GameRoomUI.unity");
        var old = GameObject.Find("CasinoKeyMenu"); if (old != null) Object.DestroyImmediate(old);
        var canvas = UITheme.CreateCanvas(null, "CasinoKeyMenu", 480);
        canvas.gameObject.AddComponent<GraphicRaycaster>();
        var menu = canvas.gameObject.AddComponent<CasinoKeyMenu>();

        var panel = new GameObject("Panel", typeof(RectTransform));
        panel.transform.SetParent(canvas.transform, false);
        Stretch((RectTransform)panel.transform);
        UITheme.StageBackdrop(panel.transform, CasinoGold, .62f);

        var card = UITheme.Surface(panel.transform, "Card", 44f, 7f);
        Place(card.rectTransform, 0, -10, 900, 600);

        var badge = UITheme.Chip(card.transform, "Badge", CasinoGold, 26f);
        Place(badge.rectTransform, 0, 300, 330, 56);
        var badgeText = Label(badge.transform, "Text", "CASHIER ・ 鍵の窓口", 24, UITheme.MenuShade, true);
        Stretch(badgeText.rectTransform);

        var title = Label(card.transform, "Title", "上の階へ行くカギ", 46, Color.white, true);
        Place(title.rectTransform, 0, 210, 780, 64);
        var sub = Label(card.transform, "Subtitle", "代金はみんなの口座から払います", 24, new Color(1f, 1f, 1f, .62f), false);
        Place(sub.rectTransform, 0, 160, 780, 36);

        var (t2, s2, b2) = Row(card.transform, "Floor2Row", "2F", Floor2, 55);
        var (t3, s3, b3) = Row(card.transform, "Floor3Row", "3F", Floor3, -95);

        var close = Pill(card.transform, "Close", "とじる（Esc）", UITheme.DarkButton, UITheme.TextMain, 0, -228, 300, 74, 28);

        var so = new SerializedObject(menu);
        so.FindProperty("panel").objectReferenceValue = panel;
        so.FindProperty("floor2Text").objectReferenceValue = t2;
        so.FindProperty("floor3Text").objectReferenceValue = t3;
        so.FindProperty("floor2State").objectReferenceValue = s2;
        so.FindProperty("floor3State").objectReferenceValue = s3;
        so.FindProperty("floor2Button").objectReferenceValue = b2;
        so.FindProperty("floor3Button").objectReferenceValue = b3;
        so.FindProperty("closeButton").objectReferenceValue = close;
        so.ApplyModifiedPropertiesWithoutUndo();
        panel.SetActive(false);
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
    }

    /// <summary>1 つの階の行：階の札・名前と値段・状態・買うボタン。</summary>
    static (TMP_Text text, TMP_Text state, Button buy) Row(Transform parent, string name, string floor, Color color, float y)
    {
        var row = UITheme.Surface(parent, name, 28f, 3f, UITheme.MenuInkSoft);
        Place(row.rectTransform, 0, y, 800, 128);
        var tag = UITheme.Chip(row.transform, "FloorTag", color, 22f);
        Place(tag.rectTransform, -322, 0, 108, 84);
        var tagText = Label(tag.transform, "Text", floor, 38, Color.white, true);
        Stretch(tagText.rectTransform);
        var text = Label(row.transform, "Name", "", 32, Color.white, true);
        text.alignment = TextAlignmentOptions.Left;
        Place(text.rectTransform, -30, 22, 440, 46);
        var state = Label(row.transform, "State", "", 24, new Color(1f, 1f, 1f, .7f), false);
        state.alignment = TextAlignmentOptions.Left;
        Place(state.rectTransform, -30, -24, 440, 36);
        var buy = Pill(row.transform, "Buy", "買う", UITheme.Pink, Color.white, 290, 0, 170, 78, 30);
        return (text, state, buy);
    }

    static Button Pill(Transform parent, string name, string text, Color bg, Color fg, float x, float y, float w, float h, float size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        Place((RectTransform)go.transform, x, y, w, h);
        Label(go.transform, "Label", text, size, fg, true);
        var button = go.GetComponent<Button>();
        UITheme.StylePill(button, bg, fg, size);
        return button;
    }

    static TextMeshProUGUI Label(Transform parent, string name, string text, float size, Color color, bool bold)
    {
        var label = UITheme.Label(parent, name, text, size, color, TextAlignmentOptions.Center, bold);
        label.enableAutoSizing = true;
        label.fontSizeMin = Mathf.Max(16f, size * .6f);
        label.fontSizeMax = size;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;
        return label;
    }

    static void Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }

    static void Place(RectTransform r, float x, float y, float w, float h)
    { r.anchorMin = r.anchorMax = new Vector2(.5f, .5f); r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(w, h); }
}
#endif
