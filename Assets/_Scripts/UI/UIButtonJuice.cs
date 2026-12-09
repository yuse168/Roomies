using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>ボタンのホバー・プレス・リリースの演出。</summary>
public class UIButtonJuice : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler,
    ISelectHandler, IDeselectHandler
{
    private const float Stiffness = 620f;
    private const float Damping   = 26f;

    private RectTransform cap;
    private float depth;

    private float scale = 1f;
    private float scaleVelocity;
    private float sink;
    private float sinkVelocity;

    private bool hovered;
    private bool pressed;
    private bool selected;

    private Outline border;
    private Color defaultBorder;

    /// <summary>
    /// 押した時にキャンセル音を鳴らす（戻る・閉じる・退出系）。
    /// 既定ではGameObject名とラベルから自動判定するので、個別の配線は不要。
    /// 名前で拾えないボタンだけ、生成側からこの値を立てる。
    /// </summary>
    public bool useCancelSound;

    [Tooltip("この画面だけ別の音にしたいときのキー（例：ui/lobby）。空なら決定/キャンセルの音")]
    public string soundKeyOverride;

    // StyleButton/StylePillはボタンの意味を知らないため、ここで名前から推定する。
    // 網羅ではないので、外した場合は useCancelSound を直接立てる。
    private static readonly string[] CancelNameHints =
        { "Cancel", "Back", "Close", "Leave", "Quit", "Exit", "もどる", "戻る", "やめる" };

    /// <summary>厚みのあるボタンの天面と厚み量を登録する。</summary>
    public void SetCap(RectTransform capRect, float capDepth)
    {
        cap = capRect;
        depth = capDepth;
    }

    private void Awake()
    {
        border = GetComponent<Outline>();
        if (border != null) defaultBorder = border.effectColor;

        if (!useCancelSound) useCancelSound = LooksLikeCancel();
    }

    private bool LooksLikeCancel()
    {
        TMP_Text label = GetComponentInChildren<TMP_Text>(true);
        string labelText = label != null ? label.text : string.Empty;

        foreach (string hint in CancelNameHints)
        {
            if (name.Contains(hint)) return true;
            if (!string.IsNullOrEmpty(labelText) && labelText.Contains(hint)) return true;
        }
        return false;
    }

    public void OnPointerEnter(PointerEventData e) => hovered = true;
    public void OnPointerExit(PointerEventData e)  { hovered = false; pressed = false; }
    public void OnPointerDown(PointerEventData e)
    {
        pressed = true;
        // 離した時より押した瞬間のほうが反応が良く感じるのでDownで鳴らす
        GameAudio.Play(
            !string.IsNullOrEmpty(soundKeyOverride) ? soundKeyOverride
            : useCancelSound ? "ui/cancel"
            : "ui/confirm");
    }

    public void OnPointerUp(PointerEventData e)    => pressed = false;

    public void OnSelect(BaseEventData eventData)
    {
        selected = true;
        if (border != null && border.enabled)
            border.effectColor = new Color(UITheme.Sun.r, UITheme.Sun.g, UITheme.Sun.b, 0.95f);
    }

    public void OnDeselect(BaseEventData eventData)
    {
        selected = false;
        pressed = false;
        if (border != null) border.effectColor = defaultBorder;
    }

    private void OnDisable()
    {
        hovered = pressed = selected = false;
        scale = 1f;
        scaleVelocity = 0f;
        sink = 0f;
        sinkVelocity = 0f;
        transform.localScale = Vector3.one;
        transform.localRotation = Quaternion.identity;
        ApplySink();
        if (border != null) border.effectColor = defaultBorder;
    }

    private void Update()
    {
        bool lifted = hovered || selected;

        float targetScale = pressed ? 0.975f : lifted ? 1.05f : 1f;
        float targetSink  = pressed ? depth : lifted ? -2f : 0f;

        Spring(ref scale, ref scaleVelocity, targetScale);
        Spring(ref sink, ref sinkVelocity, targetSink);

        transform.localScale = new Vector3(scale, scale, 1f);
        ApplySink();
    }

    private static void Spring(ref float value, ref float velocity, float target)
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
        velocity += (target - value) * Stiffness * dt;
        velocity *= Mathf.Exp(-Damping * dt);
        value += velocity * dt;
    }

    private void ApplySink()
    {
        if (cap == null) return;
        cap.offsetMin = new Vector2(cap.offsetMin.x, depth - sink);
        cap.offsetMax = new Vector2(cap.offsetMax.x, -sink);
    }
}
