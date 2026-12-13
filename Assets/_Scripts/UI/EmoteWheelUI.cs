using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EmoteWheelUI : MonoBehaviour
{
    private static EmoteWheelUI instance;
    public static EmoteWheelUI Instance => instance;
    public static void HideIfCreated()
    {
        if (instance != null) instance.Hide();
    }

    [System.Serializable]
    private struct Slot
    {
        public Image plate;
        public TMP_Text caption;
    }

    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text center;
    [SerializeField] private Slot[] slots;
    [SerializeField] private float deadzoneRadius = 20f;
    [SerializeField] private float highlightScale = 1.1f;
    [SerializeField] private string idle = "エモート";
    public bool IsOpen { get; private set; }
    public int CurrentSelectedSlot { get; private set; }
    private Vector2 delta;

    void Awake()
    {
        instance = this;
        Hide();
    }

    void OnDisable() => Hide();
    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    public void Show()
    {
        IsOpen = true;
        delta = Vector2.zero;
        panel.SetActive(true);
        Select(0);
    }

    public void Hide()
    {
        IsOpen = false;
        CurrentSelectedSlot = 0;
        if (panel != null) panel.SetActive(false);
    }

    public void AddMouseInput(Vector2 movement)
    {
        if (!IsOpen) return;
        delta += movement;
        float angle = Mathf.Repeat(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, 360f);
        int index = delta.sqrMagnitude < deadzoneRadius * deadzoneRadius
            ? 0 : 1 + (7 - Mathf.FloorToInt(angle / 60f)) % 6;
        if (index == CurrentSelectedSlot) return;
        if (index > 0 && Application.isPlaying) GameAudio.Play("pc/click", .35f);
        Select(index);
    }

    private void Select(int index)
    {
        CurrentSelectedSlot = index;
        for (int i = 0; i < slots.Length; i++)
        {
            bool active = i + 1 == index;
            var slot = slots[i];
            slot.plate.color = active ? UITheme.Sun : UITheme.MenuInkSoft;
            slot.caption.color = active ? UITheme.MenuInk : Color.white;
            slot.plate.rectTransform.localScale = Vector3.one * (active ? highlightScale : 1f);
        }
        center.text = index == 0 ? idle : slots[index - 1].caption.text;
    }

#if UNITY_EDITOR
    public void EditorBuildUI()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;

        static void Place(RectTransform r, Vector2 size, Vector2 pos)
        {
            r.anchorMin = r.anchorMax = r.pivot = Vector2.one * .5f;
            r.anchoredPosition = pos;
            r.sizeDelta = size;
        }

        var rim = UITheme.Chip(transform, "Wheel", new Color(.03f,.02f,.08f,.69f), 248);
        panel = rim.gameObject;
        Place(rim.rectTransform, new Vector2(496,496), Vector2.zero);
        var hub = UITheme.Chip(rim.transform, "Hub", UITheme.MenuInk, 98);
        Place(hub.rectTransform, new Vector2(196,196), Vector2.zero);
        center = UITheme.Label(hub.transform, "Action", idle, 30, UITheme.Sun, TextAlignmentOptions.Center, true);
        Place(center.rectTransform, new Vector2(186,64), new Vector2(0,14));
        var hint = UITheme.Label(hub.transform, "Hint", "離して決定", 20, Color.white, TextAlignmentOptions.Center);
        Place(hint.rectTransform, new Vector2(160,38), new Vector2(0,-31));
        string[] names = { "ダンス", "拍手", "イヤイヤ", "ジャンプ", "キック", "倒れる" };
        slots = new Slot[names.Length];
        for (int i = 0; i < slots.Length; i++)
        {
            float a = (90 - 60 * i) * Mathf.Deg2Rad;
            var plate = UITheme.Chip(rim.transform, $"Emote_{i+1}", UITheme.MenuInkSoft, 38);
            Place(plate.rectTransform, new Vector2(202,94), new Vector2(253*Mathf.Cos(a),211*Mathf.Sin(a)));
            UITheme.AddShadow(plate.gameObject, .55f, 6);
            var label = UITheme.Label(plate.transform, "Caption", names[i], 30, Color.white, TextAlignmentOptions.Center, true);
            Place(label.rectTransform, new Vector2(144,64), new Vector2(21,0));
            var badge = UITheme.Chip(plate.transform, "Index", UITheme.MenuInk, 21);
            Place(badge.rectTransform, new Vector2(42,42), new Vector2(-65,0));
            var num = UITheme.Label(badge.transform, "Number", (i+1).ToString(), 24, UITheme.Lime, TextAlignmentOptions.Center, true);
            Place(num.rectTransform, new Vector2(42,42), Vector2.zero);
            slots[i] = new Slot { plate = plate, caption = label };
        }
        Hide();
    }
#endif
}
