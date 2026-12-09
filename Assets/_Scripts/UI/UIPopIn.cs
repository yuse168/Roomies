using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>表示時に下から飛び込む演出。</summary>
public class UIPopIn : MonoBehaviour
{
    private const float Stiffness = 520f;
    private const float Damping   = 24f;

    private RectTransform rect;
    private Vector2 restPosition;
    private float offset;
    private float velocity;
    private float wait;
    private bool running;

    public void Play(float delay)
    {
        rect = (RectTransform)transform;
        // 再生中に呼ばれた場合、いまのズレを本来の位置と誤認しないようにする
        if (!running) restPosition = rect.anchoredPosition;
        offset = -46f;
        velocity = 0f;
        wait = delay;
        running = true;
        Apply();
    }

    private void Update()
    {
        if (!running) return;

        float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
        if (wait > 0f)
        {
            wait -= dt;
            return;
        }

        velocity += -offset * Stiffness * dt;
        velocity *= Mathf.Exp(-Damping * dt);
        offset += velocity * dt;

        if (Mathf.Abs(offset) < 0.3f && Mathf.Abs(velocity) < 2f)
        {
            offset = 0f;
            running = false;
        }
        Apply();
    }

    private void Apply()
    {
        if (rect == null) return;
        rect.anchoredPosition = restPosition + new Vector2(0f, offset);
    }
}
