using System.Collections;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 夜の終わりの「今日の収支」発表（全員の画面で同じ時刻に進む）。
///
///  1. 暗くなってカードが出る（何日目のしめか・見出し）
///  2. 左の「うちわけ」が 1 行ずつ出て、額がカウントアップ（項目ごとの口座の増減）
///  3. 右の「ひとりずつ」が順に出る（その日の稼ぎ。自分の行には黄色いふち）
///  4. 下の「今日の合計」をカウントアップ → 決めの瞬間
///     黒字：光・きらめき・揺れ・「黒字！」の判子・当たりの音／赤字：赤いふち・ガクッと沈む揺れ・「赤字…」の判子・外れの音
///  5. しばらく見せて消える
///
/// 中身はシーンに**実体として置く**（メニュー `Roomies/UI/Build Day Screens`。行は最大数ぶんを置いておき、使う分だけ出す）。
/// 秒数はインスペクターの `timing` で直せる。サーバーも同じ秒数（<see cref="DurationFor"/>）だけ待つ。
/// ホストは Backspace でとばせる（全員の画面が最後の形まで進んで消える）。
/// </summary>
public class DayResultUI : MonoBehaviour
{
    [System.Serializable]
    public class BreakdownRow
    {
        public RectTransform root;
        public CanvasGroup group;
        public Image dot;
        public TMP_Text label;
        public TMP_Text amount;
    }

    [System.Serializable]
    public class PlayerRow
    {
        public RectTransform root;
        public CanvasGroup group;
        public Image medal;
        public TMP_Text rank;
        public TMP_Text name;
        public TMP_Text amount;
        public Image selfEdge;
    }

    [System.Serializable]
    public class Timing
    {
        [Tooltip("暗くなってカードが出るまで")] public float fadeIn = .35f;
        [Tooltip("うちわけの 1 行目が出る時刻")] public float rowsAt = .6f;
        [Tooltip("うちわけの行の間隔")] public float rowGap = .26f;
        [Tooltip("うちわけの額のカウントアップ")] public float rowCount = .4f;
        [Tooltip("ひとりずつの行の間隔")] public float playerGap = .18f;
        [Tooltip("ひとりずつの額のカウントアップ")] public float playerCount = .35f;
        [Tooltip("最後の行から合計が出るまでの間")] public float totalLead = .3f;
        [Tooltip("合計が出るいちばん早い時刻（人や項目が少ないときに急ぎすぎないため）")] public float totalAtLeast = 1.9f;
        [Tooltip("合計のカウントアップ（ここで決めの瞬間）")] public float totalCount = 1.1f;
        [Tooltip("決めのあとに見せておく時間")] public float hold = 2.6f;
        [Tooltip("消えるまで")] public float fadeOut = .4f;
    }

    [Header("シーンに置いた中身（配置ツールが入れる）")]
    [SerializeField] private CanvasGroup group;
    [SerializeField] private RectTransform card;
    [SerializeField] private TMP_Text caption;
    [SerializeField] private TMP_Text title;
    [SerializeField] private TMP_Text emptyNote;
    [SerializeField] private BreakdownRow[] rows = new BreakdownRow[0];
    [SerializeField] private PlayerRow[] players = new PlayerRow[0];
    [SerializeField] private CanvasGroup totalGroup;
    [SerializeField] private RectTransform totalBar;
    [SerializeField] private Image totalEdge;
    [SerializeField] private TMP_Text totalAmount;
    [SerializeField] private Image totalGlow;
    [SerializeField] private RectTransform stamp;
    [SerializeField] private Image stampFill;
    [SerializeField] private TMP_Text stampLabel;
    [SerializeField] private Image sunburst;
    [SerializeField] private RectTransform[] sparkles = new RectTransform[0];
    [SerializeField] private Image flash;
    [SerializeField] private Image redEdge;
    [SerializeField] private TMP_Text skipHint;

    [Header("色")]
    [SerializeField] private Color plusColor = new Color(.52f, .92f, .36f);
    [SerializeField] private Color minusColor = new Color(1f, .36f, .34f);
    [SerializeField] private Color zeroColor = new Color(1f, 1f, 1f, .7f);
    [SerializeField] private Color gold = new Color(1f, .80f, .20f);
    [SerializeField] private Color silver = new Color(.80f, .84f, .92f);
    [SerializeField] private Color bronze = new Color(.84f, .56f, .32f);
    [SerializeField] private Color otherRank = new Color(.40f, .28f, .64f);

    [Header("動き・音")]
    [SerializeField] private Timing timing = new Timing();
    [SerializeField, Range(0f, 1f)] private float sfxVolume = .6f;
    [Tooltip("この額以上の黒字は、決めの音を大当たりの音にする")]
    [SerializeField, Min(0)] private int bigWinAmount = 1500;
    [SerializeField, Min(0f)] private float shakePixels = 14f;

    /// <summary>ホストがとばしたあと、最後の形を見せて消えるまでの秒数（サーバーも待つ）。</summary>
    public const float SkipFadeSeconds = .45f;

    private DayResultData shown;
    private bool playing;
    private Vector2 cardHome;
    private Vector2 totalAmountHome;

    private void Awake()
    {
        if (group == null || card == null || totalAmount == null)
        {
            Debug.LogError(
                "[UI] DayResultUI の中身が空です。" +
                "メニュー『Roomies/UI/Rebuild Day Screens』でシーンに置き直してください。", this);
            return;
        }
        cardHome = card.anchoredPosition;
        totalAmountHome = totalAmount.rectTransform.anchoredPosition;
        ResetVisuals();
        group.alpha = 0f;
    }

    private void Update()
    {
        if (!playing) return;
        var nm = NetworkManager.Singleton;
        bool host = nm == null || nm.IsServer;
        if (skipHint != null) skipHint.gameObject.SetActive(host);
        if (host && Keyboard.current != null && Keyboard.current.backspaceKey.wasPressedThisFrame && !EscMenuUI.IsOpen)
        {
            if (DayManager.Instance != null && DayManager.Instance.IsSpawned) DayManager.Instance.HostSkipPresentation();
            else FastForward();   // ネットワークにつないでいない確認用
        }
        if (sunburst != null && sunburst.color.a > 0f) sunburst.rectTransform.Rotate(0f, 0f, -18f * Time.unscaledDeltaTime);
    }

    // ================================================================
    // 秒数（サーバーとクライアントで同じ計算）
    // ================================================================

    /// <summary>最後に消えていく秒数（サーバーが朝の切り替えを重ねはじめる目安）。</summary>
    public float FadeOutSeconds => timing.fadeOut;

    public float DurationFor(string data) => Duration(DayResultData.Parse(data), timing);
    public static float DefaultDuration(string data) => Duration(DayResultData.Parse(data), new Timing());

    private static float Duration(DayResultData d, Timing t)
    {
        Schedule(d, t, out _, out float hitAt);
        return hitAt + t.hold + t.fadeOut;
    }

    /// <summary>ひとりずつの最初の時刻と、決めの瞬間（合計が数え終わる時刻）。</summary>
    private static void Schedule(DayResultData d, Timing t, out float playersAt, out float hitAt)
    {
        int rowCount = Mathf.Max(1, d.categories.Count);
        playersAt = t.rowsAt + rowCount * t.rowGap + .1f;
        float rowsDone = t.rowsAt + (rowCount - 1) * t.rowGap + t.rowCount;
        float playersDone = playersAt + Mathf.Max(0, d.players.Count - 1) * t.playerGap + t.playerCount;
        float totalAt = Mathf.Max(t.totalAtLeast, Mathf.Max(rowsDone, playersDone) + t.totalLead - t.playerCount * .5f);
        hitAt = totalAt + t.totalCount;
    }

    // ================================================================
    // 再生
    // ================================================================

    public void Play(string data)
    {
        if (group == null) return;
        StopAllCoroutines();
        shown = DayResultData.Parse(data);
        Fill(shown);
        playing = true;
        StartCoroutine(PlayRoutine(shown));
    }

    public void Hide()
    {
        StopAllCoroutines();
        playing = false;
        if (group != null) group.alpha = 0f;
        ResetVisuals();
    }

    /// <summary>ホストがとばした：最後の形まで進めて、短く見せて消す（音は鳴らさない）。</summary>
    public void FastForward()
    {
        if (group == null || shown == null) return;
        StopAllCoroutines();
        playing = false;
        ShowFinal(shown);
        StartCoroutine(FadeAway(SkipFadeSeconds));
    }

    private IEnumerator FadeAway(float seconds)
    {
        float from = group.alpha;
        for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.Lerp(from, 0f, Ease.InQuad(t / seconds));
            yield return null;
        }
        Hide();
    }

    private IEnumerator PlayRoutine(DayResultData d)
    {
        var t = timing;
        Schedule(d, t, out float playersAt, out float hitAt);
        float totalAt = hitAt - t.totalCount;
        float start = Time.unscaledTime;
        float Now() => Time.unscaledTime - start;

        // 1) 暗くなってカードが出る
        StartCoroutine(Run(t.fadeIn, p =>
        {
            group.alpha = Ease.OutQuad(p);
            card.localScale = Vector3.one * Mathf.LerpUnclamped(.9f, 1f, Ease.OutBack(p));
        }));
        StartCoroutine(Run(.45f, p =>
        {
            title.rectTransform.localScale = Vector3.one * Mathf.LerpUnclamped(1.25f, 1f, Ease.OutBack(p));
            title.alpha = Mathf.Clamp01(p * 2f);
            caption.alpha = Mathf.Clamp01(p * 1.5f - .3f);
        }, .12f));

        // 2) うちわけ
        int rowTotal = d.categories.Count;
        if (rowTotal == 0) StartCoroutine(Run(.3f, p => emptyNote.alpha = p, t.rowsAt));
        for (int i = 0; i < rowTotal && i < rows.Length; i++)
            StartCoroutine(RevealRow(rows[i], d.categories[i].amount, i, t.rowsAt + i * t.rowGap));

        // 3) ひとりずつ
        for (int i = 0; i < d.players.Count && i < players.Length; i++)
            StartCoroutine(RevealPlayer(players[i], d.players[i].amount, i, playersAt + i * t.playerGap));

        // 4) 合計
        while (Now() < totalAt - .25f) yield return null;
        StartCoroutine(Run(.25f, p =>
        {
            totalGroup.alpha = p;
            totalBar.anchoredPosition = new Vector2(totalBar.anchoredPosition.x, Mathf.Lerp(-40f, 0f, Ease.OutQuad(p)) + TotalBarY);
        }));
        while (Now() < totalAt) yield return null;

        int lastShown = int.MinValue;
        float lastTick = -1f;
        totalAmount.color = Color.white;
        for (float c = 0; c < t.totalCount; c = Now() - totalAt)
        {
            float p = Mathf.Clamp01(c / t.totalCount);
            int value = (int)(d.total * (double)Ease.OutQuart(p));
            if (value != lastShown)
            {
                totalAmount.text = FormatAmount(value);
                lastShown = value;
                if (Time.unscaledTime - lastTick > .055f)
                {
                    lastTick = Time.unscaledTime;
                    GameAudio.PlayExclusive("casino/slot_tick", sfxVolume * .55f, 1f + .35f * p);
                }
            }
            totalAmount.rectTransform.localScale = Vector3.one * (1f + .05f * Mathf.Sin(p * Mathf.PI * 7f) * (1f - p));
            yield return null;
        }

        // 決めの瞬間
        totalAmount.text = FormatAmount(d.total);
        StartCoroutine(Hit(d.total));

        while (Now() < hitAt + t.hold) yield return null;

        // 5) 消える
        playing = false;
        yield return FadeAway(t.fadeOut);
    }

    private IEnumerator RevealRow(BreakdownRow row, int amount, int index, float at)
    {
        yield return new WaitForSecondsRealtime(at);
        row.root.gameObject.SetActive(true);
        GameAudio.PlayExclusive("comic/pop", sfxVolume * .7f, (amount >= 0 ? 1f : .82f) + .05f * index);
        Vector2 home = RowHome(row.root);
        yield return Run(timing.rowCount, p =>
        {
            float e = Ease.OutCubic(Mathf.Clamp01(p * 1.6f));
            row.group.alpha = e;
            row.root.anchoredPosition = home + new Vector2(Mathf.Lerp(-36f, 0f, e), 0f);
            row.amount.text = FormatSigned((int)(amount * (double)Ease.OutCubic(p)));
        });
        row.amount.text = FormatSigned(amount);
    }

    private IEnumerator RevealPlayer(PlayerRow row, int amount, int index, float at)
    {
        yield return new WaitForSecondsRealtime(at);
        row.root.gameObject.SetActive(true);
        GameAudio.PlayExclusive("casino/chip", sfxVolume * .6f, 1.1f + .06f * index);
        Vector2 home = RowHome(row.root);
        yield return Run(timing.playerCount, p =>
        {
            float e = Ease.OutBack(Mathf.Clamp01(p * 1.5f));
            row.group.alpha = Mathf.Clamp01(p * 2.5f);
            row.root.anchoredPosition = home + new Vector2(Mathf.LerpUnclamped(30f, 0f, e), 0f);
            row.medal.rectTransform.localScale = Vector3.one * Mathf.LerpUnclamped(.4f, 1f, e);
            row.amount.text = FormatAmount((int)(amount * (double)Ease.OutCubic(p)));
        });
        row.amount.text = FormatAmount(amount);
    }

    private IEnumerator Hit(int total)
    {
        bool plus = total > 0, minus = total < 0;
        Color tone = plus ? plusColor : minus ? minusColor : zeroColor;
        stampLabel.text = plus ? "黒字！" : minus ? "赤字…" : "とんとん";
        stampFill.color = plus ? plusColor : minus ? minusColor : otherRank;
        stampLabel.color = plus ? new Color(.08f, .14f, .04f) : Color.white;
        totalEdge.color = new Color(tone.r, tone.g, tone.b, .9f);

        if (plus)
        {
            GameAudio.Play(total >= bigWinAmount ? "casino/slot_win_big" : "casino/slot_win_mid", sfxVolume);
            GameAudio.Play("store/coins", sfxVolume * .8f);
            StartCoroutine(Sparkles());
            StartCoroutine(Run(.5f, p =>
            {
                sunburst.color = new Color(1f, .93f, .6f, .55f * Ease.OutQuad(p));
                sunburst.rectTransform.localScale = Vector3.one * Mathf.Lerp(.4f, 1f, Ease.OutBack(p));
            }));
        }
        else if (minus) GameAudio.Play("casino/lose", sfxVolume);
        else GameAudio.Play("comic/panel", sfxVolume);

        // 光（黒字は白く、赤字は画面のふちが赤く）
        StartCoroutine(Run(plus ? .45f : .9f, p =>
        {
            float a = 1f - Ease.OutQuad(p);
            if (plus) flash.color = new Color(1f, 1f, .92f, .38f * a);
            if (minus) redEdge.color = new Color(minusColor.r, minusColor.g * .6f, minusColor.b * .6f, .7f * Mathf.Lerp(1f, .35f, p));
            totalGlow.color = new Color(tone.r, tone.g, tone.b, (plus ? .75f : minus ? .55f : .3f) * Mathf.Lerp(1f, .45f, Ease.OutQuad(p)));
        }));

        // 判子（黒字は上からドン、赤字はふらっと落ちて止まる）
        stamp.gameObject.SetActive(true);
        StartCoroutine(Run(minus ? .55f : .32f, p =>
        {
            if (minus)
            {
                float e = Ease.OutBounce(p);
                stamp.localScale = Vector3.one;
                stamp.anchoredPosition = StampHome + new Vector2(0f, Mathf.Lerp(120f, 0f, e));
                stamp.localEulerAngles = new Vector3(0, 0, Mathf.Lerp(18f, 5f, e));
            }
            else
            {
                stamp.anchoredPosition = StampHome;
                stamp.localScale = Vector3.one * Mathf.LerpUnclamped(2.4f, 1f, Ease.OutBack(p));
                stamp.localEulerAngles = new Vector3(0, 0, -7f);
            }
            stampGroupAlpha = Mathf.Clamp01(p * 3f);
            stampFill.canvasRenderer.SetAlpha(stampGroupAlpha);
            stampLabel.alpha = stampGroupAlpha;
        }));

        // 数字と揺れ
        float shake = shakePixels;
        yield return Run(minus ? .6f : .4f, p =>
        {
            float decay = 1f - p;
            if (minus)
            {
                totalAmount.color = Color.Lerp(Color.white, minusColor, Mathf.Clamp01(p * 4f));
                totalAmount.rectTransform.anchoredPosition = totalAmountHome + new Vector2(0f, -16f * Mathf.Sin(Mathf.Min(1f, p * 2f) * Mathf.PI) );
                totalAmount.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.12f, 1f, Ease.OutQuad(p));
                card.anchoredPosition = cardHome + new Vector2(Mathf.Sin(p * Mathf.PI * 5f) * shake * .8f * decay, 0f);
            }
            else
            {
                totalAmount.color = Color.Lerp(Color.white, tone, Mathf.Clamp01(p * 3f));
                totalAmount.rectTransform.localScale = Vector3.one * Mathf.LerpUnclamped(1.4f, 1f, Ease.OutBack(p));
                if (plus)
                    card.anchoredPosition = cardHome + new Vector2(
                        (Mathf.PerlinNoise(p * 30f, 1.3f) - .5f) * 2f * shake * decay,
                        (Mathf.PerlinNoise(2.1f, p * 30f) - .5f) * 2f * shake * decay);
            }
        });
        card.anchoredPosition = cardHome;
        totalAmount.rectTransform.anchoredPosition = totalAmountHome;
        totalAmount.rectTransform.localScale = Vector3.one;
        totalAmount.color = tone == zeroColor ? Color.white : tone;
    }

    private float stampGroupAlpha;

    private IEnumerator Sparkles()
    {
        int n = sparkles.Length;
        if (n == 0) yield break;
        var from = new Vector2[n];
        var to = new Vector2[n];
        var spin = new float[n];
        Vector2 center = SparkleCenter;
        for (int i = 0; i < n; i++)
        {
            float angle = (i + .5f) / n * Mathf.PI * 2f + (i % 2) * .2f;
            float dist = 150f + 110f * ((i * 37) % 7) / 6f;
            from[i] = center;
            to[i] = center + new Vector2(Mathf.Cos(angle) * dist * 1.6f, Mathf.Sin(angle) * dist * .75f);
            spin[i] = (i % 2 == 0 ? 1f : -1f) * (90f + 30f * (i % 3));
            sparkles[i].gameObject.SetActive(true);
        }
        yield return Run(.9f, p =>
        {
            for (int i = 0; i < n; i++)
            {
                float e = Ease.OutCubic(p);
                sparkles[i].anchoredPosition = Vector2.Lerp(from[i], to[i], e);
                float s = Mathf.Sin(Mathf.Min(1f, p * 1.4f) * Mathf.PI) * (.6f + .5f * ((i * 13) % 5) / 4f);
                sparkles[i].localScale = Vector3.one * s;
                sparkles[i].localEulerAngles = new Vector3(0, 0, spin[i] * p);
            }
        });
        foreach (var s in sparkles) s.gameObject.SetActive(false);
    }

    // ================================================================
    // 中身を入れる・最後の形・元に戻す
    // ================================================================

    private void Fill(DayResultData d)
    {
        ResetVisuals();
        caption.text = $"{d.day}日目のしめ";

        for (int i = 0; i < rows.Length; i++)
        {
            bool used = i < d.categories.Count;
            rows[i].root.gameObject.SetActive(false);
            if (!used) continue;
            var (label, amount) = d.categories[i];
            rows[i].label.text = label;
            rows[i].amount.text = FormatSigned(0);
            rows[i].amount.color = AmountColor(amount);
            rows[i].dot.color = AmountColor(amount);
            rows[i].group.alpha = 0f;
        }

        string self = LocalPlayerName();
        for (int i = 0; i < players.Length; i++)
        {
            bool used = i < d.players.Count;
            players[i].root.gameObject.SetActive(false);
            if (!used) continue;
            var (name, amount) = d.players[i];
            var row = players[i];
            row.name.text = name;
            row.amount.text = FormatAmount(0);
            row.amount.color = AmountColor(amount);
            row.rank.text = (i + 1).ToString();
            Color medal = RankColor(i + 1);
            row.medal.color = medal;
            row.rank.color = i < 3 ? new Color(.14f, .08f, .02f) : Color.white;
            if (row.selfEdge != null) row.selfEdge.enabled = self != null && name == self;
            row.group.alpha = 0f;
        }

        totalAmount.text = FormatAmount(0);
    }

    private void ShowFinal(DayResultData d)
    {
        Fill(d);
        group.alpha = 1f;
        title.alpha = 1f;
        caption.alpha = 1f;
        if (d.categories.Count == 0) emptyNote.alpha = 1f;
        for (int i = 0; i < d.categories.Count && i < rows.Length; i++)
        {
            rows[i].root.gameObject.SetActive(true);
            rows[i].group.alpha = 1f;
            rows[i].amount.text = FormatSigned(d.categories[i].amount);
        }
        for (int i = 0; i < d.players.Count && i < players.Length; i++)
        {
            players[i].root.gameObject.SetActive(true);
            players[i].group.alpha = 1f;
            players[i].amount.text = FormatAmount(d.players[i].amount);
        }
        totalGroup.alpha = 1f;
        totalAmount.text = FormatAmount(d.total);
        Color tone = d.total > 0 ? plusColor : d.total < 0 ? minusColor : Color.white;
        totalAmount.color = tone;
        totalEdge.color = new Color(tone.r, tone.g, tone.b, .9f);
        stamp.gameObject.SetActive(true);
        stamp.anchoredPosition = StampHome;
        stamp.localScale = Vector3.one;
        stamp.localEulerAngles = new Vector3(0, 0, d.total < 0 ? 5f : -7f);
        stampLabel.text = d.total > 0 ? "黒字！" : d.total < 0 ? "赤字…" : "とんとん";
        stampFill.color = d.total > 0 ? plusColor : d.total < 0 ? minusColor : otherRank;
        stampFill.canvasRenderer.SetAlpha(1f);
        stampLabel.color = d.total > 0 ? new Color(.08f, .14f, .04f) : Color.white;
        stampLabel.alpha = 1f;
    }

    private void ResetVisuals()
    {
        if (card == null) return;
        card.localScale = Vector3.one;
        card.anchoredPosition = cardHome;
        if (title != null) { title.alpha = 0f; title.rectTransform.localScale = Vector3.one; }
        if (caption != null) caption.alpha = 0f;
        if (emptyNote != null) emptyNote.alpha = 0f;
        foreach (var r in rows) if (r.root != null) { r.root.gameObject.SetActive(false); r.root.anchoredPosition = RowHome(r.root); }
        foreach (var r in players)
            if (r.root != null)
            {
                r.root.gameObject.SetActive(false);
                r.root.anchoredPosition = RowHome(r.root);
                if (r.medal != null) r.medal.rectTransform.localScale = Vector3.one;
            }
        if (totalGroup != null) totalGroup.alpha = 0f;
        if (totalBar != null) totalBar.anchoredPosition = new Vector2(totalBar.anchoredPosition.x, TotalBarY);
        if (totalEdge != null) totalEdge.color = new Color(1f, 1f, 1f, .3f);
        if (totalAmount != null)
        {
            totalAmount.color = Color.white;
            totalAmount.rectTransform.localScale = Vector3.one;
            totalAmount.rectTransform.anchoredPosition = totalAmountHome;
        }
        if (totalGlow != null) totalGlow.color = Color.clear;
        if (stamp != null) stamp.gameObject.SetActive(false);
        if (sunburst != null) sunburst.color = Color.clear;
        foreach (var s in sparkles) if (s != null) s.gameObject.SetActive(false);
        if (flash != null) flash.color = Color.clear;
        if (redEdge != null) redEdge.color = Color.clear;
    }

    // 配置ツールが置いた位置を「家」として覚えておく（動かしたあとに戻すため）
    private readonly System.Collections.Generic.Dictionary<RectTransform, Vector2> homes = new();
    private Vector2 RowHome(RectTransform rt)
    {
        if (!homes.TryGetValue(rt, out var home)) homes[rt] = home = rt.anchoredPosition;
        return home;
    }
    private float totalBarY = float.NaN;
    private float TotalBarY => float.IsNaN(totalBarY) ? totalBarY = totalBar.anchoredPosition.y : totalBarY;
    private Vector2? stampHome;
    private Vector2 StampHome => stampHome ??= stamp.anchoredPosition;
    private Vector2 SparkleCenter => totalBar.anchoredPosition + totalAmountHome + new Vector2(170f, 0f);

    private Color AmountColor(int amount) => amount > 0 ? plusColor : amount < 0 ? minusColor : zeroColor;

    private Color RankColor(int rank) =>
        rank == 1 ? gold : rank == 2 ? silver : rank == 3 ? bronze : otherRank;

    private static string LocalPlayerName()
    {
        var nm = NetworkManager.Singleton;
        var player = nm != null && nm.LocalClient != null ? nm.LocalClient.PlayerObject : null;
        var display = player != null ? player.GetComponent<PlayerNameDisplay>() : null;
        return display != null ? display.GetPlayerName() : null;
    }

    private static string FormatAmount(int amount) =>
        amount < 0 ? $"-¥{-(long)amount:N0}" : $"¥{amount:N0}";

    /// <summary>うちわけ用：増えた額には「+」を付ける（0 はそのまま）。</summary>
    private static string FormatSigned(int amount) =>
        amount > 0 ? "+" + FormatAmount(amount) : FormatAmount(amount);

    // ================================================================
    // 小さな道具
    // ================================================================

    /// <summary>秒数のあいだ、0→1 の進み具合を渡し続ける（時間の止まり＝ポーズの影響を受けない）。</summary>
    private static IEnumerator Run(float seconds, System.Action<float> step, float delay = 0f)
    {
        if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
        float start = Time.unscaledTime;
        while (true)
        {
            float p = seconds <= 0f ? 1f : Mathf.Clamp01((Time.unscaledTime - start) / seconds);
            step(p);
            if (p >= 1f) yield break;
            yield return null;
        }
    }

    private static class Ease
    {
        public static float OutQuad(float t) => 1f - (1f - t) * (1f - t);
        public static float InQuad(float t) => t * t;
        public static float OutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);
        public static float OutQuart(float t) => 1f - Mathf.Pow(1f - t, 4f);
        public static float OutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }
        public static float OutBounce(float t)
        {
            const float n = 7.5625f, d = 2.75f;
            if (t < 1f / d) return n * t * t;
            if (t < 2f / d) return n * (t -= 1.5f / d) * t + .75f;
            if (t < 2.5f / d) return n * (t -= 2.25f / d) * t + .9375f;
            return n * (t -= 2.625f / d) * t + .984375f;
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
        var canvasGo = k.Canvas(transform, "DayResultCanvas", 9000);   // 朝の切り替え(10000)より下、通常UIより上
        group = canvasGo.GetComponent<CanvasGroup>();
        var root = (RectTransform)canvasGo.transform;

        // 背景：部屋がうっすら残る濃い幕 ＋ ふちを暗く
        k.Image(root, "Scrim", null, new Color(.035f, .03f, .06f, .78f)).Stretch();
        k.Image(root, "Vignette", k.vignette, new Color(0f, 0f, 0f, .75f)).Stretch();
        redEdge = k.Image(root, "Red edge", k.vignette, Color.clear).Stretch().image;

        // カード（HUD と同じ：濃い面 ＋ 白く透けたふち ＋ 大きな角丸）
        var cardPart = k.Panel(root, "Card", new Vector2(1480, 880), 40f, 6f, UITheme.MenuEdge,
            new Color(UITheme.MenuInk.r, UITheme.MenuInk.g, UITheme.MenuInk.b, 1f));   // 不透明。UI は線形の色で重なるので、.97 でも後ろの HUD の明るい文字が薄く透ける
        card = cardPart.rect;
        card.anchoredPosition = new Vector2(0f, -6f);
        UITheme.AddShadow(card.gameObject, .45f, 10f);

        caption = k.Text(card, "Caption", "1日目のしめ", 30, UITheme.Sun, TextAlignmentOptions.Center);
        k.Place(caption.rectTransform, new Vector2(0, 382), new Vector2(900, 44));
        title = k.Text(card, "Title", "今日の収支", 70, Color.white, TextAlignmentOptions.Center);
        k.Place(title.rectTransform, new Vector2(0, 318), new Vector2(1000, 90));

        // 左：うちわけ
        var leftHead = k.Text(card, "Breakdown head", "うちわけ", 26, new Color(1, 1, 1, .55f), TextAlignmentOptions.Left);
        k.Place(leftHead.rectTransform, new Vector2(-290, 236), new Vector2(780, 36));
        k.Image(card, "Breakdown rule", null, new Color(1, 1, 1, .12f)).At(new Vector2(-290, 212), new Vector2(780, 2));
        emptyNote = k.Text(card, "Empty note", "今日はお金の出入りがなかった", 30, new Color(1, 1, 1, .6f), TextAlignmentOptions.Left);
        k.Place(emptyNote.rectTransform, new Vector2(-290, 172), new Vector2(780, 54));

        rows = new BreakdownRow[DayResultData.MaxCategories];
        for (int i = 0; i < rows.Length; i++)
        {
            var r = new BreakdownRow();
            var bg = k.Image(card, $"Row {i + 1}", k.roundS, new Color(1, 1, 1, i % 2 == 0 ? .055f : .025f));
            bg.At(new Vector2(-290, 172 - i * 60), new Vector2(780, 54)).Radius(14f);
            r.root = bg.rect;
            r.group = bg.rect.gameObject.AddComponent<CanvasGroup>();
            r.dot = k.Image(bg.rect, "Dot", k.circle, plusColor).At(new Vector2(-360, 0), new Vector2(16, 16)).image;
            r.label = k.Text(bg.rect, "Label", "配達", 32, Color.white, TextAlignmentOptions.Left);
            k.Place(r.label.rectTransform, new Vector2(-90, 0), new Vector2(500, 54));
            r.amount = k.Text(bg.rect, "Amount", "+¥0", 34, plusColor, TextAlignmentOptions.Right);
            k.Place(r.amount.rectTransform, new Vector2(200, 0), new Vector2(340, 54));
            rows[i] = r;
        }

        k.Image(card, "Divider", null, new Color(1, 1, 1, .12f)).At(new Vector2(150, 28), new Vector2(2, 370));

        // 右：ひとりずつ
        var rightHead = k.Text(card, "Players head", "ひとりずつ（今日の稼ぎ）", 26, new Color(1, 1, 1, .55f), TextAlignmentOptions.Left);
        k.Place(rightHead.rectTransform, new Vector2(430, 236), new Vector2(520, 36));
        k.Image(card, "Players rule", null, new Color(1, 1, 1, .12f)).At(new Vector2(430, 212), new Vector2(520, 2));

        players = new PlayerRow[DayResultData.MaxPlayers];
        for (int i = 0; i < players.Length; i++)
        {
            var r = new PlayerRow();
            var bg = k.Image(card, $"Player {i + 1}", k.circle, new Color(1, 1, 1, .06f));
            bg.At(new Vector2(430, 172 - i * 60), new Vector2(520, 54)).Radius(27f);
            r.root = bg.rect;
            r.group = bg.rect.gameObject.AddComponent<CanvasGroup>();
            var edge = k.Image(bg.rect, "Self edge", k.circleRing, UITheme.Sun).Stretch();
            edge.image.type = Image.Type.Sliced; edge.Radius(27f);
            r.selfEdge = edge.image;
            r.selfEdge.enabled = false;
            r.medal = k.Image(bg.rect, "Medal", k.circle, gold).At(new Vector2(-233, 0), new Vector2(44, 44)).image;
            r.rank = k.Text(r.medal.rectTransform, "Rank", (i + 1).ToString(), 26, new Color(.14f, .08f, .02f), TextAlignmentOptions.Center);
            k.Place(r.rank.rectTransform, Vector2.zero, new Vector2(44, 44));
            r.name = k.Text(bg.rect, "Name", "Player", 30, Color.white, TextAlignmentOptions.Left);
            r.name.overflowMode = TextOverflowModes.Ellipsis;
            k.Place(r.name.rectTransform, new Vector2(-60, 0), new Vector2(250, 54));
            r.amount = k.Text(bg.rect, "Amount", "¥0", 30, plusColor, TextAlignmentOptions.Right);
            k.Place(r.amount.rectTransform, new Vector2(150, 0), new Vector2(190, 54));
            players[i] = r;
        }

        // 下：今日の合計
        totalGlow = k.Image(card, "Total glow", k.glow, Color.clear).At(new Vector2(250, -320), new Vector2(1500, 520)).image;
        var bar = k.Panel(card, "Total", new Vector2(1400, 140), 70f, 5f, new Color(1, 1, 1, .3f),
            new Color(.11f, .1f, .15f, 1f));
        totalBar = bar.rect;
        totalBar.anchoredPosition = new Vector2(0, -320);
        totalEdge = bar.edge;
        totalGroup = totalBar.gameObject.AddComponent<CanvasGroup>();
        var totalLabel = k.Text(totalBar, "Label", "今日の合計", 40, new Color(1, 1, 1, .8f), TextAlignmentOptions.Left);
        k.Place(totalLabel.rectTransform, new Vector2(-400, 12), new Vector2(500, 70));
        var sub = k.Text(totalBar, "Note", "共同口座の増減", 22, new Color(1, 1, 1, .45f), TextAlignmentOptions.Left);
        k.Place(sub.rectTransform, new Vector2(-400, -34), new Vector2(500, 30));
        totalAmount = k.Text(totalBar, "Amount", "¥0", 96, Color.white, TextAlignmentOptions.Right);
        k.Place(totalAmount.rectTransform, new Vector2(320, 4), new Vector2(700, 130));

        // 判子と光
        sunburst = k.Image(card, "Sunburst", k.sunburst, Color.clear).At(new Vector2(470, -214), new Vector2(460, 460)).image;
        var stampPart = k.Image(card, "Stamp", k.circle, plusColor).At(new Vector2(470, -214), new Vector2(260, 84)).Radius(42f);
        stamp = stampPart.rect;
        stampFill = stampPart.image;
        UITheme.AddShadow(stamp.gameObject, .5f, 6f);
        stampLabel = k.Text(stamp, "Label", "黒字！", 46, new Color(.08f, .14f, .04f), TextAlignmentOptions.Center);
        k.Place(stampLabel.rectTransform, new Vector2(0, 2), new Vector2(260, 84));
        stamp.localEulerAngles = new Vector3(0, 0, -7f);

        sparkles = new RectTransform[14];
        for (int i = 0; i < sparkles.Length; i++)
        {
            var s = k.Image(card, $"Sparkle {i + 1}", k.sparkle,
                i % 3 == 0 ? new Color(1f, .95f, .7f) : i % 3 == 1 ? new Color(1f, .85f, .35f) : Color.white);
            s.At(new Vector2(320, -320), Vector2.one * (34 + (i % 4) * 10));
            sparkles[i] = s.rect;
            s.rect.gameObject.SetActive(false);
        }

        flash = k.Image(root, "Flash", null, Color.clear).Stretch().image;
        skipHint = k.Text(root, "Skip hint", "Backspace でとばす", 22, new Color(1, 1, 1, .55f), TextAlignmentOptions.Right);
        skipHint.rectTransform.anchorMin = skipHint.rectTransform.anchorMax = skipHint.rectTransform.pivot = new Vector2(1f, 0f);
        skipHint.rectTransform.anchoredPosition = new Vector2(-28, 20);
        skipHint.rectTransform.sizeDelta = new Vector2(400, 32);

        group.alpha = 0f;
        canvasGo.SetActive(true);
    }

    /// <summary>確認用：中身を入れて最後の形を見せる（Play Mode に入らずにシーンビューで見る）。</summary>
    public void EditorPreview(string data, bool show)
    {
        if (!show) { group.alpha = 0f; return; }
        cardHome = card.anchoredPosition;
        totalAmountHome = totalAmount.rectTransform.anchoredPosition;
        ShowFinal(DayResultData.Parse(data));
    }
#endif
}
