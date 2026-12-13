using System.Collections;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 夜 → 次の日の朝 の場面転換（全員の画面で同じ時刻に進む）。
///
///  1. 画面がゆっくり夜の藍色に沈み、星が出て「1日目」が浮かぶ（ここで真っ暗＝サーバーが日付を進めて全員を戻す）
///  2. 数字がめくれて「2日目」になる
///  3. 下から朝焼けが差して朝日がのぼる。鳥の声と朝の音
///  4. 幕が上がるように消え、ゲームの空（DayManager の夜明け）が明るくなっていくのが見える
///
/// 中身はシーンに**実体として置く**（メニュー `Roomies/UI/Build Day Screens`）。秒数はインスペクターの `timing`。
/// サーバーは <see cref="BlackoutSeconds"/> 待って日付を進め、<see cref="SecondsAfterBlackout"/> 待って朝を始める。
/// ホストは Backspace でとばせる（日付が変わったあとなら、全員の画面ですぐ明ける）。
/// </summary>
public class DayTransitionUI : MonoBehaviour
{
    [System.Serializable]
    public class Timing
    {
        [Tooltip("夜に沈みきるまで（この直後にサーバーが日付を進める）")] public float darken = 1.0f;
        [Tooltip("数字がめくれる時刻")] public float flipAt = 1.25f;
        [Tooltip("数字がめくれる長さ")] public float flip = .45f;
        [Tooltip("朝焼けが差しはじめる時刻")] public float dawnAt = 1.75f;
        [Tooltip("朝焼けが満ちるまで")] public float dawn = 1.0f;
        [Tooltip("朝日がのぼりきるまで")] public float sunRise = 1.4f;
        [Tooltip("幕が上がりはじめる時刻")] public float revealAt = 2.9f;
        [Tooltip("幕が上がりきるまで")] public float reveal = 1.2f;
    }

    [Header("シーンに置いた中身（配置ツールが入れる）")]
    [SerializeField] private CanvasGroup group;
    [SerializeField] private Image night;
    [SerializeField] private RectTransform[] stars = new RectTransform[0];
    [SerializeField] private Image dawn;
    [SerializeField] private Image sun;
    [SerializeField] private Image rays;
    [SerializeField] private RectTransform title;
    [SerializeField] private TMP_Text numberOld;
    [SerializeField] private TMP_Text numberNew;
    [SerializeField] private TMP_Text dayLabel;
    [SerializeField] private TMP_Text nightNote;
    [SerializeField] private RectTransform subChip;
    [SerializeField] private TMP_Text subLabel;
    [SerializeField] private TMP_Text skipHint;

    [Header("動き・音")]
    [SerializeField] private Timing timing = new Timing();
    [SerializeField] private Color sunColor = new Color(1f, .86f, .55f);
    [SerializeField] private Color raysColor = new Color(1f, .9f, .7f, .35f);
    [Tooltip("朝日がのぼる高さ（画面の下からのピクセル。1080 の高さ基準）")]
    [SerializeField] private Vector2 sunFromTo = new Vector2(-260f, 150f);
    [SerializeField, Range(0f, 1f)] private float birdsVolume = .8f;
    [SerializeField, Range(0f, 1f)] private float morningVolume = .7f;

    public const float DefaultBlackoutSeconds = 1.05f;
    public const float DefaultSecondsAfterBlackout = 3.05f;
    public const float SkipFadeSeconds = .5f;

    /// <summary>真っ暗になるまで（サーバーはここで日付を進め、全員を戻す）。</summary>
    public float BlackoutSeconds => timing.darken + .05f;
    /// <summary>日付が変わってから、幕が上がりきるまで。</summary>
    public float SecondsAfterBlackout => Mathf.Max(.5f, timing.revealAt + timing.reveal - BlackoutSeconds);

    public bool IsPlaying { get; private set; }

    private float numberHome = float.NaN;
    private float NumberHomeY => float.IsNaN(numberHome) ? numberHome = numberOld.rectTransform.anchoredPosition.y : numberHome;
    private Vector2? sunHome;
    private bool birdsPlayed;

    private void Awake()
    {
        if (group == null || night == null || numberNew == null)
        {
            Debug.LogError(
                "[UI] DayTransitionUI の中身が空です。" +
                "メニュー『Roomies/UI/Rebuild Day Screens』でシーンに置き直してください。", this);
            return;
        }
        group.alpha = 0f;
        ResetVisuals();
    }

    private void Update()
    {
        if (!IsPlaying) return;
        var nm = NetworkManager.Singleton;
        bool host = nm == null || nm.IsServer;
        if (skipHint != null) skipHint.gameObject.SetActive(host);
        if (host && Keyboard.current != null && Keyboard.current.backspaceKey.wasPressedThisFrame && !EscMenuUI.IsOpen)
        {
            if (DayManager.Instance != null && DayManager.Instance.IsSpawned) DayManager.Instance.HostSkipPresentation();
            else FastForward();
        }

        float time = Time.unscaledTime;
        for (int i = 0; i < stars.Length; i++)
        {
            var img = stars[i].GetComponent<Image>();
            if (img == null) continue;
            float tw = .55f + .45f * Mathf.Sin(time * (1.3f + (i % 5) * .37f) + i * 1.7f);
            stars[i].localScale = Vector3.one * (.75f + .25f * tw);
            img.canvasRenderer.SetAlpha(tw);
        }
        if (rays != null) rays.rectTransform.Rotate(0f, 0f, -6f * Time.unscaledDeltaTime);
    }

    /// <summary>演出を始める（全員に同時に届く）。</summary>
    public void Play(int fromDay, int toDay)
    {
        if (group == null) return;
        StopAllCoroutines();
        numberOld.text = fromDay.ToString();
        numberNew.text = toDay.ToString();
        ResetVisuals();
        CenterTitle(numberOld);
        IsPlaying = true;
        birdsPlayed = false;
        group.alpha = 1f;
        StartCoroutine(PlayRoutine());
    }

    /// <summary>前の呼び方（日付だけ）。</summary>
    public void Play(int day) => Play(Mathf.Max(1, day - 1), day);

    /// <summary>ホストがとばした：朝の形にしてすぐ明ける。</summary>
    public void FastForward()
    {
        if (group == null || !IsPlaying) return;
        StopAllCoroutines();
        ShowMorning();
        if (!birdsPlayed) { birdsPlayed = true; GameAudio.Play("day/birds", birdsVolume * .7f); }
        StartCoroutine(RunThen(SkipFadeSeconds, p => group.alpha = 1f - Ease.InOut(p), Finish));
    }

    private IEnumerator PlayRoutine()
    {
        var t = timing;

        // 1) 夜に沈む
        // 早めに暗くなりはじめる形（前の画面が消えていくのと重ねたときに、部屋が素で見える時間を作らない）
        StartCoroutine(Run(t.darken, p => night.color = new Color(1, 1, 1, 1f - (1f - p) * (1f - p))));
        StartCoroutine(Run(t.darken * .5f, p => SetStars(p), t.darken * .5f));
        StartCoroutine(Run(t.darken * .55f, p =>
        {
            float e = Ease.Out(p);
            numberOld.alpha = e; dayLabel.alpha = e; nightNote.alpha = e * .7f;
            title.anchoredPosition = new Vector2(title.anchoredPosition.x, Mathf.Lerp(-24f, 0f, e) + TitleY);
        }, t.darken * .4f));

        // 2) 数字がめくれる
        StartCoroutine(Run(t.flip, p =>
        {
            float outE = Ease.In(Mathf.Clamp01(p * 1.4f));
            numberOld.rectTransform.anchoredPosition = new Vector2(numberOld.rectTransform.anchoredPosition.x, NumberHomeY + 190f * outE);
            numberOld.alpha = 1f - outE;
            float inE = Ease.OutBack(Mathf.Clamp01((p - .2f) / .8f));
            numberNew.rectTransform.anchoredPosition = new Vector2(numberNew.rectTransform.anchoredPosition.x, NumberHomeY + Mathf.LerpUnclamped(-190f, 0f, inE));
            numberNew.alpha = Mathf.Clamp01((p - .2f) * 3f);
            if (p > .2f) CenterTitle(numberNew, Mathf.Clamp01((p - .2f) * 2.5f));
        }, t.flipAt, () => GameAudio.Play("comic/page", .9f), true));

        // 3) 朝焼けと朝日
        StartCoroutine(Run(t.dawn, p =>
        {
            float e = Ease.InOut(p);
            dawn.color = new Color(1, 1, 1, e);
            SetStars(1f - Mathf.Clamp01(p * 1.6f));
            nightNote.alpha = .7f * (1f - Mathf.Clamp01(p * 2f));
        }, t.dawnAt, () =>
        {
            birdsPlayed = true;
            GameAudio.Play("day/birds", birdsVolume);
            GameAudio.Play("day/morning", morningVolume);
        }, true));
        StartCoroutine(Run(t.sunRise, p =>
        {
            float e = Ease.Out(p);
            sun.color = new Color(sunColor.r, sunColor.g, sunColor.b, Mathf.Clamp01(p * 2f));
            sun.rectTransform.anchoredPosition = new Vector2(SunHome.x, Mathf.Lerp(sunFromTo.x, sunFromTo.y, e));
            rays.rectTransform.anchoredPosition = sun.rectTransform.anchoredPosition;
            rays.color = new Color(raysColor.r, raysColor.g, raysColor.b, raysColor.a * Mathf.Clamp01(p * 1.5f));
        }, t.dawnAt));
        StartCoroutine(Run(.4f, p =>
        {
            subChip.gameObject.SetActive(true);
            subChip.localScale = Vector3.one * Mathf.LerpUnclamped(.6f, 1f, Ease.OutBack(p));
            subLabel.alpha = Mathf.Clamp01(p * 2f);
            subChip.GetComponent<Image>().canvasRenderer.SetAlpha(Mathf.Clamp01(p * 2f));
        }, t.dawnAt + .35f));

        // 4) 幕が上がる
        yield return new WaitForSecondsRealtime(t.revealAt);
        yield return Run(t.reveal, p =>
        {
            group.alpha = 1f - Ease.InOut(p);
            title.localScale = Vector3.one * Mathf.Lerp(1f, 1.06f, p);
        });
        Finish();
    }

    private void Finish()
    {
        IsPlaying = false;
        group.alpha = 0f;
        ResetVisuals();
    }

    private void ShowMorning()
    {
        night.color = Color.white;
        dawn.color = Color.white;
        SetStars(0f);
        numberOld.alpha = 0f;
        numberNew.alpha = 1f;
        dayLabel.alpha = 1f;
        nightNote.alpha = 0f;
        numberNew.rectTransform.anchoredPosition = new Vector2(numberNew.rectTransform.anchoredPosition.x, NumberHomeY);
        CenterTitle(numberNew);
        sun.color = sunColor;
        sun.rectTransform.anchoredPosition = new Vector2(SunHome.x, sunFromTo.y);
        rays.rectTransform.anchoredPosition = sun.rectTransform.anchoredPosition;
        rays.color = raysColor;
        subChip.gameObject.SetActive(true);
        subChip.localScale = Vector3.one;
        subLabel.alpha = 1f;
        subChip.GetComponent<Image>().canvasRenderer.SetAlpha(1f);
        group.alpha = 1f;
    }

    private void ResetVisuals()
    {
        if (night == null) return;
        night.color = new Color(1, 1, 1, 0);
        dawn.color = new Color(1, 1, 1, 0);
        SetStars(0f);
        numberOld.alpha = 0f;
        numberNew.alpha = 0f;
        dayLabel.alpha = 0f;
        nightNote.alpha = 0f;
        numberOld.rectTransform.anchoredPosition = new Vector2(numberOld.rectTransform.anchoredPosition.x, NumberHomeY);
        numberNew.rectTransform.anchoredPosition = new Vector2(numberNew.rectTransform.anchoredPosition.x, NumberHomeY - 190f);
        title.localScale = Vector3.one;
        title.anchoredPosition = new Vector2(title.anchoredPosition.x, TitleY);
        sun.color = Color.clear;
        sun.rectTransform.anchoredPosition = new Vector2(SunHome.x, sunFromTo.x);
        rays.color = Color.clear;
        subChip.gameObject.SetActive(false);
        if (skipHint != null) skipHint.gameObject.SetActive(false);
    }

    private float titleY = float.NaN;
    private float TitleY => float.IsNaN(titleY) ? titleY = title.anchoredPosition.y : titleY;
    private Vector2 SunHome => sunHome ??= sun.rectTransform.anchoredPosition;

    private void SetStars(float alpha)
    {
        foreach (var s in stars)
        {
            var img = s != null ? s.GetComponent<Image>() : null;
            if (img != null) img.color = new Color(1f, 1f, 1f, alpha);
        }
    }

    /// <summary>「2」と「日目」の組を画面のまん中へ寄せる（数字の幅は日によって変わるため）。</summary>
    private void CenterTitle(TMP_Text number, float blend = 1f)
    {
        float numberWidth = number.GetPreferredValues(number.text).x;
        float labelWidth = dayLabel.GetPreferredValues(dayLabel.text).x;
        float target = (numberWidth - labelWidth) * .5f;
        title.anchoredPosition = new Vector2(Mathf.Lerp(title.anchoredPosition.x, target, blend), title.anchoredPosition.y);
    }

    // ================================================================
    // 小さな道具
    // ================================================================

    private static IEnumerator Run(float seconds, System.Action<float> step, float delay = 0f,
        System.Action onStart = null, bool startBeforeStep = false)
    {
        if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
        onStart?.Invoke();
        float start = Time.unscaledTime;
        while (true)
        {
            float p = seconds <= 0f ? 1f : Mathf.Clamp01((Time.unscaledTime - start) / seconds);
            step(p);
            if (p >= 1f) yield break;
            yield return null;
        }
    }

    private static IEnumerator RunThen(float seconds, System.Action<float> step, System.Action onEnd)
    {
        yield return Run(seconds, step);
        onEnd?.Invoke();
    }

    private static class Ease
    {
        public static float In(float t) => t * t;
        public static float Out(float t) => 1f - (1f - t) * (1f - t) * (1f - t);
        public static float InOut(float t) => t * t * (3f - 2f * t);
        public static float OutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }
    }

#if UNITY_EDITOR
    /// <summary>
    /// シーンへ実体を置くための組み立て（エディタ専用）。
    /// 配置ツール `Roomies/UI/Build Day Screens`（作り直しは `Rebuild Day Screens`）から呼ぶ。実行中は動かない。
    /// </summary>
    public void EditorBuildUI()
    {
        var k = new DayScreenKit();
        var canvasGo = k.Canvas(transform, "DayTransitionCanvas", 10000);
        group = canvasGo.GetComponent<CanvasGroup>();
        var root = (RectTransform)canvasGo.transform;

        night = k.Image(root, "Night", k.nightSky, Color.white).Stretch().image;

        // 星（位置は決まった乱数。毎回同じ並び）
        var starRoot = new GameObject("Stars", typeof(RectTransform)).GetComponent<RectTransform>();
        starRoot.SetParent(root, false);
        starRoot.anchorMin = Vector2.zero; starRoot.anchorMax = Vector2.one;
        starRoot.offsetMin = starRoot.offsetMax = Vector2.zero;
        var rnd = new System.Random(1213);
        stars = new RectTransform[24];
        for (int i = 0; i < stars.Length; i++)
        {
            float x = (float)rnd.NextDouble() * 1840f - 920f;
            float y = 60f + (float)rnd.NextDouble() * 460f;
            if (Mathf.Abs(x) < 420f && y < 220f) y += 260f;   // 文字の上にかぶらないように
            float size = 14f + (float)rnd.NextDouble() * 26f;
            stars[i] = k.Image(starRoot, $"Star {i + 1}", k.sparkle, Color.white).At(new Vector2(x, y), new Vector2(size, size)).rect;
        }

        dawn = k.Image(root, "Dawn", k.dawnSky, Color.white).Stretch().image;

        var sunPart = k.Image(root, "Sun", k.sunDisc, sunColor);
        sunPart.rect.anchorMin = sunPart.rect.anchorMax = sunPart.rect.pivot = new Vector2(.5f, 0f);
        sunPart.rect.anchoredPosition = new Vector2(0f, sunFromTo.x);
        sunPart.rect.sizeDelta = new Vector2(760f, 760f);
        sun = sunPart.image;
        var raysPart = k.Image(root, "Rays", k.sunburst, raysColor);
        raysPart.rect.anchorMin = raysPart.rect.anchorMax = raysPart.rect.pivot = new Vector2(.5f, 0f);
        raysPart.rect.pivot = new Vector2(.5f, .5f);
        raysPart.rect.anchoredPosition = new Vector2(0f, sunFromTo.x);
        raysPart.rect.sizeDelta = new Vector2(1500f, 1500f);
        rays = raysPart.image;
        raysPart.rect.SetSiblingIndex(sunPart.rect.GetSiblingIndex());
        // 朝日の芯は下の端の位置で決めるので、光の輪は芯の中心に合わせて置き直す
        sunPart.rect.pivot = new Vector2(.5f, .5f);

        // 「2日目」：数字（めくれる 2 枚）＋「日目」
        var titleGo = new GameObject("Title", typeof(RectTransform));
        titleGo.transform.SetParent(root, false);
        title = (RectTransform)titleGo.transform;
        k.Place(title, new Vector2(0, 60), new Vector2(10, 10));
        var mask = new GameObject("Number", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
        mask.SetParent(title, false);
        k.Place(mask, new Vector2(-150, 0), new Vector2(300, 200));
        numberOld = k.Text(mask, "Old", "1", 170, UITheme.Sun, TextAlignmentOptions.Right);
        k.Place(numberOld.rectTransform, new Vector2(0, 0), new Vector2(300, 200));
        numberNew = k.Text(mask, "New", "2", 170, UITheme.Sun, TextAlignmentOptions.Right);
        k.Place(numberNew.rectTransform, new Vector2(0, -190), new Vector2(300, 200));
        dayLabel = k.Text(title, "DayLabel", "日目", 130, Color.white, TextAlignmentOptions.Left);
        k.Place(dayLabel.rectTransform, new Vector2(160, -6), new Vector2(320, 200));
        foreach (var t in new[] { numberOld, numberNew, dayLabel })
        {
            t.enableAutoSizing = false;
            t.characterSpacing = -2f;
            UITheme.AddShadow(t.gameObject, .45f, 6f);
        }

        nightNote = k.Text(root, "NightNote", "おやすみなさい", 32, new Color(.8f, .84f, 1f), TextAlignmentOptions.Center);
        k.Place(nightNote.rectTransform, new Vector2(0, -70), new Vector2(800, 50));

        var chip = k.Image(root, "SubChip", k.circle, UITheme.Sun).At(new Vector2(0, -78), new Vector2(380, 72)).Radius(36f);
        subChip = chip.rect;
        UITheme.AddShadow(chip.rect.gameObject, .35f, 5f);
        subLabel = k.Text(chip.rect, "SubLabel", "あさ になりました", 34, new Color(.18f, .10f, .02f), TextAlignmentOptions.Center);
        k.Place(subLabel.rectTransform, new Vector2(0, 2), new Vector2(340, 64));

        skipHint = k.Text(root, "Skip hint", "Backspace でとばす", 22, new Color(1, 1, 1, .55f), TextAlignmentOptions.Right);
        skipHint.rectTransform.anchorMin = skipHint.rectTransform.anchorMax = skipHint.rectTransform.pivot = new Vector2(1f, 0f);
        skipHint.rectTransform.anchoredPosition = new Vector2(-28, 20);
        skipHint.rectTransform.sizeDelta = new Vector2(400, 32);

        group.alpha = 0f;
        canvasGo.SetActive(true);
    }

    /// <summary>確認用：途中の形をシーンビューで見る（0＝夜、1＝日付が変わった直後、2＝朝日）。</summary>
    public void EditorPreview(int stage)
    {
        if (stage < 0) { group.alpha = 0f; return; }
        ResetVisuals();
        group.alpha = 1f;
        night.color = Color.white;
        SetStars(stage == 2 ? 0f : 1f);
        dayLabel.alpha = 1f;
        var number = stage == 0 ? numberOld : numberNew;
        number.alpha = 1f;
        number.rectTransform.anchoredPosition = new Vector2(number.rectTransform.anchoredPosition.x, NumberHomeY);
        CenterTitle(number);
        nightNote.alpha = stage == 2 ? 0f : .7f;
        if (stage == 2) ShowMorning();
    }
#endif
}
