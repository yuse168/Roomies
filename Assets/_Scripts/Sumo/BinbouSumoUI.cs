using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 貧乏神ずもうの画面（GameRoomUI に置く）。<see cref="BinbouSumoManager"/>（GameRoom）を読んで出すだけ。自分の画面だけ。
///  ・説明（Intro）：ルールの紙と 3・2・1
///  ・試合：上に残り時間と「いまの貧乏神」、右に持っていた秒数の表、下に体当たりのたまり具合。自分が持っているときは画面のふちを紫に
///  ・結果：「今回の貧乏神は……」と順位
/// ホストは Backspace でとばせる（すぐゲームオーバーの画面へ）。
/// 部品は配置ツール `Roomies/Sumo/Build Sumo UI` が置く（実行時に作らない）。
/// </summary>
public sealed class BinbouSumoUI : MonoBehaviour
{
    [System.Serializable]
    public sealed class Row
    {
        public GameObject root;
        public Image dot;
        public TMP_Text name;
        public TMP_Text seconds;
        public Image binbouMark;
    }

    [Header("部品（配置ツールが入れる）")]
    [SerializeField] private CanvasGroup group;
    [SerializeField] private CanvasGroup intro;
    [SerializeField] private TMP_Text countdown;
    [Tooltip("説明の絵の 1 枚目（G1：床がぬけて落ちる）。introArtSeconds 秒たったら消えて、下の 2 枚目（G2：土俵）が見える")]
    [SerializeField] private CanvasGroup introArtFirst;
    [SerializeField, Min(0f)] private float introArtSeconds = 2.4f;
    [SerializeField] private CanvasGroup hud;
    [SerializeField] private TMP_Text timer;
    [SerializeField] private TMP_Text holderLabel;
    [SerializeField] private Image holderDot;
    [SerializeField] private CanvasGroup haunted;
    [SerializeField] private TMP_Text hauntedLabel;
    [SerializeField] private Image shoveFill;
    [SerializeField] private TMP_Text shoveHint;
    [SerializeField] private TMP_Text toast;
    [SerializeField] private Row[] rows = new Row[0];
    [SerializeField] private CanvasGroup result;
    [SerializeField] private TMP_Text resultName;
    [SerializeField] private Row[] resultRows = new Row[0];
    [SerializeField] private TMP_Text skipHint;
    [Tooltip("ずもうの間だけ隠す、ふだんの HUD のキャンバス（日・時計、共同口座・家賃、いまの目標）")]
    [SerializeField] private Canvas[] hideDuringSumo = new Canvas[0];

    [Header("文言")]
    [SerializeField] private string hauntedText = "貧乏神がとり憑いている！\n体当たりで、だれかにうつせ";
    [SerializeField] private string passFormat = "{0} → {1} にうつった！";

    private float toastUntil;
    private float introStartedAt;
    private BinbouSumoManager.Phase lastPhase;
    private readonly Dictionary<ulong, (string name, Color color)> who = new Dictionary<ulong, (string, Color)>();

    private void Awake()
    {
        Set(group, 0f); Set(intro, 0f); Set(hud, 0f); Set(haunted, 0f); Set(result, 0f);
        if (toast != null) toast.text = "";
    }

    private void OnEnable() => BinbouSumoManager.Shoved += OnShoved;
    private void OnDisable() => BinbouSumoManager.Shoved -= OnShoved;

    private static void Set(CanvasGroup g, float a)
    {
        if (g == null) return;
        g.alpha = a; g.interactable = false; g.blocksRaycasts = false;
    }

    private (string name, Color color) Who(ulong id)
    {
        if (!who.TryGetValue(id, out var w))
        {
            w = (BinbouSumoManager.NameOf(id), BinbouSumoManager.ColorOf(id));
            who[id] = w;
        }
        return w;
    }

    private void OnShoved(ulong attacker, ulong target, bool passed)
    {
        if (!passed || toast == null) return;
        toast.text = string.Format(passFormat, Who(attacker).name, Who(target).name);
        toastUntil = Time.time + 2.2f;
    }

    private void Update()
    {
        var m = BinbouSumoManager.Instance;
        var phase = m != null ? m.CurrentPhase : BinbouSumoManager.Phase.Idle;
        if (phase != lastPhase)
        {
            if (phase == BinbouSumoManager.Phase.Intro) { introStartedAt = Time.time; who.Clear(); }
            lastPhase = phase;
        }
        float dt = Time.unscaledDeltaTime * 6f;
        Fade(group, phase != BinbouSumoManager.Phase.Idle ? 1f : 0f, dt);
        bool showHud = phase == BinbouSumoManager.Phase.Idle;
        foreach (var c in hideDuringSumo)
            if (c != null && c.enabled != showHud) c.enabled = showHud;
        if (phase == BinbouSumoManager.Phase.Idle) return;

        bool isHost = NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer;
        if (skipHint != null) skipHint.text = isHost ? "Backspace でとばす" : "";
        if (isHost && Keyboard.current != null && Keyboard.current.backspaceKey.wasPressedThisFrame && !EscMenuUI.IsOpen) m.ServerSkip();

        Fade(intro, phase == BinbouSumoManager.Phase.Intro ? 1f : 0f, dt);
        Fade(hud, phase == BinbouSumoManager.Phase.Fight ? 1f : 0f, dt);
        Fade(result, phase == BinbouSumoManager.Phase.Result ? 1f : 0f, dt);

        if (introArtFirst != null)
            introArtFirst.alpha = phase == BinbouSumoManager.Phase.Intro ? Mathf.Clamp01(1f - (Time.time - introStartedAt - introArtSeconds) / .5f) : 1f;
        if (phase == BinbouSumoManager.Phase.Intro && countdown != null)
        {
            float left = GameBalance.Current.sumoIntroSeconds - (Time.time - introStartedAt);
            countdown.text = left > 3f ? "" : left > 0f ? Mathf.CeilToInt(left).ToString() : "はっけよい！";
        }

        // 上：残り時間・いまの貧乏神
        if (timer != null)
        {
            float t = m.TimeLeft;
            timer.text = $"{Mathf.FloorToInt(t / 60f)}:{Mathf.FloorToInt(t % 60f):00}";
            timer.color = t <= GameBalance.Current.sumoCrumbleAtSecondsLeft ? new Color(1f, .45f, .45f) : Color.white;
        }
        if (m.Holder != ulong.MaxValue)
        {
            var h = Who(m.Holder);
            if (holderLabel != null) holderLabel.text = $"貧乏神：{h.name}";
            if (holderDot != null) holderDot.color = h.color;
        }

        // 自分が持っているとき：画面のふちを紫に、脈打つ
        bool mine = m.LocalIsHolder && phase == BinbouSumoManager.Phase.Fight;
        if (haunted != null)
        {
            float pulse = mine ? .75f + .25f * Mathf.Sin(Time.time * 6f) : 0f;
            haunted.alpha = Mathf.MoveTowards(haunted.alpha, pulse, dt);
            if (hauntedLabel != null) hauntedLabel.text = hauntedText;
        }
        if (shoveFill != null) shoveFill.rectTransform.anchorMax = new Vector2(m.LocalShoveReady01, 1f);
        if (shoveHint != null) shoveHint.text = m.LocalShoveReady01 >= 1f ? "左クリックで体当たり" : "ためています…";
        if (toast != null && Time.time > toastUntil) toast.text = "";

        // 右：持っていた秒数の表（短い順）
        var list = m.Scores.OrderBy(s => s.Seconds).ToList();
        Fill(rows, list, m.Holder, false);
        if (phase == BinbouSumoManager.Phase.Result)
        {
            Fill(resultRows, list, m.Loser, true);
            if (resultName != null && m.Loser != ulong.MaxValue)
            {
                var l = Who(m.Loser);
                resultName.text = $"<color=#{ColorUtility.ToHtmlStringRGB(l.color)}>{l.name}</color>";
            }
        }
    }

    private void Fill(Row[] target, List<BinbouSumoManager.SumoScore> list, ulong marked, bool final)
    {
        for (int i = 0; i < target.Length; i++)
        {
            var row = target[i];
            if (row == null || row.root == null) continue;
            bool on = i < list.Count;
            if (row.root.activeSelf != on) row.root.SetActive(on);
            if (!on) continue;
            var s = list[i];
            var w = Who(s.ClientId);
            if (row.name != null) row.name.text = (final ? $"{i + 1}. " : "") + w.name + (s.Fallen && !final ? "  <size=70%>(落ちた)</size>" : "");
            if (row.seconds != null) row.seconds.text = $"{s.Seconds:0.0} 秒";
            if (row.dot != null) row.dot.color = w.color;
            if (row.binbouMark != null) row.binbouMark.enabled = s.ClientId == marked;
        }
    }

    private static void Fade(CanvasGroup g, float target, float step)
    {
        if (g == null) return;
        g.alpha = Mathf.MoveTowards(g.alpha, target, step);
    }

#if UNITY_EDITOR
    public void EditorAssignIntroArt(CanvasGroup first)
    {
        introArtFirst = first;
        UnityEditor.EditorUtility.SetDirty(this);
    }

    public void EditorAssignHudToHide(Canvas[] canvases)
    {
        hideDuringSumo = canvases;
        UnityEditor.EditorUtility.SetDirty(this);
    }

    public void EditorAssign(CanvasGroup all, CanvasGroup introGroup, TMP_Text count, CanvasGroup hudGroup, TMP_Text timerText, TMP_Text holderText,
        Image holderColor, CanvasGroup hauntedGroup, TMP_Text hauntedText_, Image fill, TMP_Text hint, TMP_Text toastText, Row[] scoreRows,
        CanvasGroup resultGroup, TMP_Text resultNameText, Row[] finalRows, TMP_Text skip)
    {
        group = all; intro = introGroup; countdown = count; hud = hudGroup; timer = timerText; holderLabel = holderText; holderDot = holderColor;
        haunted = hauntedGroup; hauntedLabel = hauntedText_; shoveFill = fill; shoveHint = hint; toast = toastText; rows = scoreRows;
        result = resultGroup; resultName = resultNameText; resultRows = finalRows; skipHint = skip;
        UnityEditor.EditorUtility.SetDirty(this);
    }
#endif
}
