using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>表示時にテキストの縁取りを適用する。</summary>
public class UITextOutline : MonoBehaviour
{
    private float width = 0.2f;
    private Color32 color = new Color32(24, 12, 44, 220);

    public void Configure(float outlineWidth, Color32 outlineColor)
    {
        width = outlineWidth;
        color = outlineColor;
        Apply();
    }

    private void OnEnable() => Apply();

    private void Apply()
    {
        var text = GetComponent<TMP_Text>();
        if (text == null || !isActiveAndEnabled || !text.gameObject.activeInHierarchy) return;
        if (text.font == null || text.fontSharedMaterial == null) return;

        text.outlineWidth = width;
        text.outlineColor = color;
    }
}
