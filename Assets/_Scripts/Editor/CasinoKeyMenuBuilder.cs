#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public static class CasinoKeyMenuBuilder
{
    [MenuItem("Roomies/Casino/Build Key Menu")]
    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene("Assets/_Scenes/GameRoomUI.unity");
        var old = GameObject.Find("CasinoKeyMenu"); if (old != null) Object.DestroyImmediate(old);
        var canvas = UITheme.CreateCanvas(null, "CasinoKeyMenu", 480);
        var menu = canvas.gameObject.AddComponent<CasinoKeyMenu>();
        var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvas.transform, false);
        var rect = panel.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = new Vector2(.5f,.5f); rect.sizeDelta = new Vector2(760,480);
        panel.GetComponent<Image>().color = UITheme.Panel;
        var title = UITheme.Label(panel.transform, "Title", "カジノのカギ", 38, UITheme.TextMain, TextAlignmentOptions.Center, true);
        Place(title.rectTransform, 0, 175, 700, 60);
        var t2 = UITheme.Label(panel.transform, "Floor2", "", 27, UITheme.TextMain, TextAlignmentOptions.Left);
        Place(t2.rectTransform,-120,75,450,90);
        var t3 = UITheme.Label(panel.transform, "Floor3", "", 27, UITheme.TextMain, TextAlignmentOptions.Left);
        Place(t3.rectTransform,-120,-35,450,90);
        var b2 = ButtonAt(panel.transform,"Buy2","買う",250,75);
        var b3 = ButtonAt(panel.transform,"Buy3","買う",250,-35);
        var close = ButtonAt(panel.transform,"Close","とじる",0,-160);
        var so = new SerializedObject(menu);
        so.FindProperty("panel").objectReferenceValue = panel;
        so.FindProperty("floor2Text").objectReferenceValue = t2;
        so.FindProperty("floor3Text").objectReferenceValue = t3;
        so.FindProperty("floor2Button").objectReferenceValue = b2;
        so.FindProperty("floor3Button").objectReferenceValue = b3;
        so.FindProperty("closeButton").objectReferenceValue = close;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
    }
    static Button ButtonAt(Transform parent,string name,string text,float x,float y)
    {
        var go = new GameObject(name,typeof(RectTransform),typeof(Image),typeof(Button));
        go.transform.SetParent(parent,false); Place(go.GetComponent<RectTransform>(),x,y,160,65);
        go.GetComponent<Image>().color = UITheme.Blue;
        var label = UITheme.Label(go.transform,"Label",text,25,Color.white,TextAlignmentOptions.Center,true);
        label.rectTransform.anchorMin = Vector2.zero; label.rectTransform.anchorMax = Vector2.one; label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
        return go.GetComponent<Button>();
    }
    static void Place(RectTransform r,float x,float y,float w,float h)
    { r.anchorMin = r.anchorMax = new Vector2(.5f,.5f); r.anchoredPosition = new Vector2(x,y); r.sizeDelta = new Vector2(w,h); }
}
#endif
