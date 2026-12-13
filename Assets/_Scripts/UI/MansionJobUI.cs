using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 片付けバイトの表示（GameRoomUI に置く。ネットワークの状態は持たない。MansionJob を読むだけ）。
///  ・町にいる間：参加の人数や結果を小さな札（status）で
///  ・館にいる間：上の真ん中の板（panel）に、館の種類・残り時間のバー・積荷の額・割った額・帰るの人数・やることの案内
/// 部品は配置ツール「Roomies/Mansion/Art/5 Build Job UI」が置く（実行時には作らない）。
/// </summary>
public sealed class MansionJobUI : MonoBehaviour
{
    [SerializeField] private TMP_Text status;
    [Header("館にいる間の板")]
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text title;
    [SerializeField] private TMP_Text timer;
    [SerializeField] private Image timerFill;
    [SerializeField] private TMP_Text loaded;
    [SerializeField] private TMP_Text lost;
    [SerializeField] private TMP_Text votes;
    [SerializeField] private TMP_Text hint;
    [SerializeField] private Color timerColor = new Color(.98f, .74f, .26f);
    [SerializeField] private Color timerWarnColor = new Color(.95f, .29f, .34f);
    [Tooltip("残りがこの秒数を切ったら赤くして、1 秒ごとに音を鳴らす")]
    [SerializeField, Min(0)] private float warnSeconds = 15f;
    [Tooltip("積荷が増えたときの音（Resources/Audio の名前）")]
    [SerializeField] private string loadedSound = "money/gain";
    [SerializeField] private string warnSound = "store/tick";
    [SerializeField, Min(0.01f)] private float pulseSeconds = .35f;

    private int lastLoaded = -1;
    private int lastWarnSecond = -1;
    private float pulseUntil;

    private void Update()
    {
        var job = MansionJob.Instance;
        bool spawned = job != null && job.IsSpawned;
        bool working = spawned && job.Working;

        if (panel != null && panel.activeSelf != working) panel.SetActive(working);
        if (status != null)
        {
            // 館にいる間は板が出るので、札は町の間だけ（結果も札で出す）
            string s = spawned && !working ? job.Status : "";
            if (status.text != s) status.text = s;
        }
        if (!working) { lastLoaded = -1; lastWarnSecond = -1; return; }

        float left = job.SecondsLeft, total = job.SecondsTotal;
        int sec = Mathf.CeilToInt(left);
        bool warn = left <= warnSeconds;
        if (title != null) title.text = $"片付けバイト<size=75%>　{job.KindName}</size>";
        if (timer != null) { timer.text = $"{sec / 60}:{sec % 60:00}"; timer.color = warn ? timerWarnColor : Color.white; }
        if (timerFill != null) { timerFill.fillAmount = total > 0 ? Mathf.Clamp01(left / total) : 0f; timerFill.color = warn ? timerWarnColor : timerColor; }
        if (loaded != null) loaded.text = $"積荷  <b>¥{job.LoadedValue:N0}</b>";
        if (lost != null) lost.text = $"割った  ¥{job.LostValue:N0}";
        if (votes != null) votes.text = $"帰る  {job.ReadyCount}/{job.TotalCount}";

        if (lastLoaded >= 0 && job.LoadedValue > lastLoaded)
        {
            GameAudio.Play(loadedSound, .8f, .05f);
            pulseUntil = Time.unscaledTime + pulseSeconds;
        }
        lastLoaded = job.LoadedValue;
        if (loaded != null)
        {
            float t = pulseUntil > Time.unscaledTime ? (pulseUntil - Time.unscaledTime) / pulseSeconds : 0f;
            loaded.transform.localScale = Vector3.one * (1f + .18f * t);
        }
        if (warn && sec != lastWarnSecond && sec > 0) GameAudio.Play(warnSound, .6f);
        lastWarnSecond = warn ? sec : -1;
    }

#if UNITY_EDITOR
    public void EditorAssign(TMP_Text statusText, GameObject panelRoot, TMP_Text titleText, TMP_Text timerText, Image fill, TMP_Text loadedText, TMP_Text lostText, TMP_Text votesText, TMP_Text hintText)
    {
        status = statusText; panel = panelRoot; title = titleText; timer = timerText; timerFill = fill;
        loaded = loadedText; lost = lostText; votes = votesText; hint = hintText;
    }
#endif
}
