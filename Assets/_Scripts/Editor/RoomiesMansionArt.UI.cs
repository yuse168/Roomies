#if UNITY_EDITOR
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// 片付けバイトの画面の板（GameRoomUI の MansionJobUI の中）と、館の種類ごとのシーン名（JobFlyer の MansionJob）。
///  ・Roomies/Mansion/Art/5 Build Job UI … GameRoom と GameRoomUI を開いて実行する。GameRoomUI を保存する
/// </summary>
internal static partial class RoomiesMansionArt
{
    const string UiFont = "Assets/TextMesh Pro/Resources/Fonts & Materials/MPLUSU-Black SDF.asset";
    const string PanelSprite = "Assets/_Art/UI/RoomiesPanel.png";

    [MenuItem("Roomies/Mansion/Art/5 Build Job UI")]
    internal static void BuildJobUI()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var ui = Object.FindObjectsByType<MansionJobUI>(FindObjectsInactive.Include).FirstOrDefault(u => u.gameObject.scene.name == "GameRoomUI");
        if (ui == null) { Debug.LogError("[Mansion] GameRoomUI の MansionJobUI が見つかりません（3 Build Status In Open UI Scene を先に）"); return; }
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiFont);
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PanelSprite);
        var status = ui.transform.Find("Status")?.GetComponent<TMP_Text>();

        var old = ui.transform.Find("Job panel");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var panel = new GameObject("Job panel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(ui.transform, false);
        var pr = (RectTransform)panel.transform;
        pr.anchorMin = pr.anchorMax = new Vector2(.5f, 1); pr.pivot = new Vector2(.5f, 1);
        pr.anchoredPosition = new Vector2(0, -22); pr.sizeDelta = new Vector2(640, 158);
        var bg = panel.GetComponent<Image>(); bg.sprite = sprite; bg.type = Image.Type.Sliced; bg.color = new Color(.07f, .045f, .07f, .93f); bg.raycastTarget = false;
        // 金の細い縁
        var edge = Img(panel.transform, "Edge", sprite, new Color(.86f, .62f, .26f, .9f));
        Stretch(edge.rectTransform, -3, -3, -3, -3); edge.transform.SetAsFirstSibling();
        var fillBg = Img(panel.transform, "Inner", sprite, new Color(.07f, .045f, .07f, 1f));
        Stretch(fillBg.rectTransform, 0, 0, 0, 0); fillBg.transform.SetSiblingIndex(1);

        TMP_Text Text(string name, string s, float size, TextAlignmentOptions align, Color color, Vector2 pos, Vector2 sz)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(panel.transform, false);
            var t = go.GetComponent<TextMeshProUGUI>();
            t.font = font; t.text = s; t.fontSize = size; t.alignment = align; t.color = color; t.raycastTarget = false;
            t.enableWordWrapping = false; t.overflowMode = TextOverflowModes.Overflow;
            var r = t.rectTransform; r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(0, 1);
            r.anchoredPosition = pos; r.sizeDelta = sz;
            return t;
        }
        var cream = new Color(.98f, .92f, .8f);
        var title = Text("Title", "片付けバイト<size=75%>　綺麗な館</size>", 30, TextAlignmentOptions.MidlineLeft, cream, new Vector2(24, -8), new Vector2(440, 50));
        var timer = Text("Timer", "2:30", 40, TextAlignmentOptions.MidlineRight, Color.white, new Vector2(456, -2), new Vector2(160, 58));
        // 残り時間のバー
        var barBg = Img(panel.transform, "Timer bar", sprite, new Color(1, 1, 1, .12f));
        Place(barBg.rectTransform, new Vector2(24, -60), new Vector2(592, 14));
        var fill = Img(barBg.transform, "Fill", sprite, new Color(.98f, .74f, .26f));
        Stretch(fill.rectTransform, 0, 0, 0, 0);
        fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal; fill.fillOrigin = 0; fill.fillAmount = .7f;
        var loaded = Text("Loaded", "積荷  <b>¥0</b>", 26, TextAlignmentOptions.MidlineLeft, new Color(.55f, .92f, .45f), new Vector2(24, -82), new Vector2(240, 44));
        var lost = Text("Lost", "割った  ¥0", 22, TextAlignmentOptions.Midline, new Color(1f, .55f, .52f), new Vector2(250, -84), new Vector2(200, 34));
        var votes = Text("Votes", "帰る  0/4", 22, TextAlignmentOptions.MidlineRight, cream, new Vector2(436, -84), new Vector2(180, 34));
        var hint = Text("Hint", "お宝 → トラックの荷台　／　ゴミ → ゴミ捨て場　／　帰る → ベル", 17, TextAlignmentOptions.Midline, new Color(.85f, .78f, .7f, .85f), new Vector2(24, -120), new Vector2(592, 28));
        ((RectTransform)loaded.transform).pivot = new Vector2(0, .5f);
        loaded.rectTransform.anchoredPosition = new Vector2(24, -100);

        Undo.RegisterCreatedObjectUndo(panel, "Build mansion job UI");
        ui.EditorAssign(status, panel, title, timer, fill, loaded, lost, votes, hint);
        EditorUtility.SetDirty(ui);
        panel.SetActive(false);
        EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
        Debug.Log("[Mansion] 片付けバイトの板を置きました（GameRoomUI を保存してください）。");
    }

    static Image Img(Transform parent, string name, Sprite sprite, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>(); img.sprite = sprite; img.type = Image.Type.Sliced; img.color = color; img.raycastTarget = false;
        return img;
    }

    static void Stretch(RectTransform r, float l, float t, float rr, float b)
    { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(l, b); r.offsetMax = new Vector2(-rr, -t); }

    static void Place(RectTransform r, Vector2 pos, Vector2 size)
    { r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(0, 1); r.anchoredPosition = pos; r.sizeDelta = size; }

    /// <summary>JobFlyer（GameRoom の入口）の館の種類ごとのシーン名を、新しいボロい館のシーンへ向ける。</summary>
    [MenuItem("Roomies/Mansion/Art/6 Point Flyer To Scenes")]
    internal static void PointFlyer()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        const string path = "Assets/_Prefabs/Mansion/JobFlyer.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var so = new SerializedObject(root.GetComponent<MansionJob>());
            so.FindProperty("cleanScene").stringValue = "MansionJob";
            so.FindProperty("ruinedScene").stringValue = "MansionJob_Ruined";
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        // シーンの方で上書きしていたら外す
        foreach (var job in Object.FindObjectsByType<MansionJob>(FindObjectsInactive.Include))
        {
            if (!PrefabUtility.IsPartOfPrefabInstance(job)) continue;
            var so = new SerializedObject(job);
            foreach (var name in new[] { "cleanScene", "ruinedScene" })
            {
                var p = so.FindProperty(name);
                if (p.prefabOverride) PrefabUtility.RevertPropertyOverride(p, InteractionMode.AutomatedAction);
            }
            EditorSceneManager.MarkSceneDirty(job.gameObject.scene);
        }
        RegisterScene(RuinedScene);
        Debug.Log("[Mansion] 入口の館のシーンを MansionJob（綺麗）・MansionJob_Ruined（ボロい）にしました。");
    }
}
#endif
