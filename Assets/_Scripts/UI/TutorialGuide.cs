using System;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 遊び方の説明（はじめて遊ぶ人に、最初の朝から順に出す）。GameRoomUI に置く。自分の画面だけ（ネットワークには関係ない）。
///
///  ・左上の時計の下に説明のカードを 1 枚ずつ出す。カードの言うことをすると次へ（歩く・E を押す・お金を稼ぐなど）。
///    読むだけのカードは <see cref="Step.seconds"/> 秒で次へ。説明しているHUDの場所を光る枠で囲む。
///  ・左下の「いまの目標」にも、いまのカードの目標を出す（HudThemer が <see cref="Objective"/> を見る）。
///  ・H で説明をとじる（とじたら、もう出さない）。全部終えるか、とじると PlayerPrefs に覚える。
///  ・導入コミックが出ている間は待つ。
///
/// 規約（AGENTS.md「実行時に作らない」）：カード・枠は配置ツール `Roomies/Tutorial/Build Tutorial UI` が置く。
/// 説明の文と順番はインスペクターの <see cref="steps"/>（文の中の {Interact} などは、いまのキーの割り当てに置きかわる）。
/// </summary>
public sealed class TutorialGuide : MonoBehaviour
{
    public enum Kind
    {
        Move,       // 歩いた距離が moveMeters を超えたら
        Info,       // seconds 秒たったら
        Interact,   // E（使う）か F（持つ）を押したら
        Earn,       // 共同口座がこのカードを出したときより増えたら
        Night,      // 夜になるまで待ってから出し、seconds 秒で次へ
    }

    [Serializable]
    public sealed class Step
    {
        public string title = "";
        [TextArea(2, 4)] public string body = "";
        [Tooltip("左下の「いまの目標」に出す文（空なら出さない）")]
        public string objective = "";
        public Kind kind = Kind.Info;
        [Min(0f)] public float seconds = 7f;
        [Tooltip("光る枠で囲む物（highlights の番号。-1 で囲まない）")]
        public int highlight = -1;
    }

    private const string DoneKey = "Roomies.TutorialDone";

    [Header("部品（配置ツールが入れる）")]
    [SerializeField] private CanvasGroup card;
    [SerializeField] private TMP_Text titleLabel;
    [SerializeField] private TMP_Text bodyLabel;
    [SerializeField] private TMP_Text countLabel;
    [SerializeField] private TMP_Text closeHint;
    [SerializeField] private Image progressFill;
    [SerializeField] private RectTransform ring;
    [Tooltip("光る枠で囲む HUD の部品（Step.highlight の番号で選ぶ）")]
    [SerializeField] private RectTransform[] highlights = Array.Empty<RectTransform>();

    [Header("説明の順番")]
    [SerializeField] private Step[] steps = Array.Empty<Step>();

    [Header("調整")]
    [Tooltip("「歩いてみよう」を終えるまでに歩く距離（m）")]
    [SerializeField, Min(0.5f)] private float moveMeters = 4f;
    [SerializeField, Min(0.05f)] private float fadeSeconds = 0.3f;
    [Tooltip("カードを終えてから次のカードを出すまでの秒数")]
    [SerializeField, Min(0f)] private float gapSeconds = 0.6f;
    [Tooltip("確かめるとき用：覚えていても毎回出す")]
    [SerializeField] private bool alwaysShow;

    /// <summary>いまのカードの目標（左下の「いまの目標」に出す）。出していなければ null。</summary>
    public static string Objective { get; private set; }

    /// <summary>いま何番目のカードか（出していなければ -1）。確かめる道具が見る。</summary>
    public int CurrentIndex => running ? index : -1;

    private bool running;
    private bool finished;
    private int index = -1;
    private float stepStartedAt;
    private float nextAt;
    private float visible;      // 0〜1（カードの出方）
    private bool cardShown;
    private Vector3 lastPos;
    private float walked;
    private int moneyAtStart;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Objective = null;

    private void Awake()
    {
        if (card != null) { card.alpha = 0f; card.blocksRaycasts = false; card.interactable = false; }
        if (ring != null) ring.gameObject.SetActive(false);
        finished = !alwaysShow && PlayerPrefs.GetInt(DoneKey, 0) == 1;
    }

    private void OnEnable()
    {
        PlayerMovement.LocalTeleported += OnLocalTeleported;
    }

    private void OnDisable()
    {
        PlayerMovement.LocalTeleported -= OnLocalTeleported;
        Objective = null;
    }

    private void OnLocalTeleported(Vector3 position) => lastPos = position;

    private static Transform LocalPlayer()
    {
        var nm = NetworkManager.Singleton;
        var po = nm != null && nm.LocalClient != null ? nm.LocalClient.PlayerObject : null;
        return po != null ? po.transform : null;
    }

    private void Update()
    {
        UpdateCardFade();
        if (finished) return;

        var player = LocalPlayer();
        if (player == null || DayManager.Instance == null) return;
        // コミックの間・ゲームオーバー（貧乏神ずもう）の間は出さない（いまのカードは覚えておき、やり直したら続きから）
        if (IntroComicUI.IsOpen || DayManager.Instance.IsGameOver)
        {
            HideCard();
            Objective = null;
            if (running && index >= 0) nextAt = Time.time + gapSeconds;
            return;
        }

        if (Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame && running && !EscMenuUI.IsOpen && !RoomComputerUI.IsOpen)
        {
            Finish();
            return;
        }

        if (!running)
        {
            running = true;
            index = -1;
            nextAt = Time.time + 1.2f;   // 部屋に入ってすぐは少し待つ
        }

        if (index < 0 || (cardShown == false && Time.time >= nextAt))
        {
            if (Time.time < nextAt) return;
            if (!TryBegin(index < 0 ? 0 : index, player)) return;
        }

        if (!cardShown) return;
        var step = steps[index];
        float elapsed = Time.time - stepStartedAt;
        bool done = false;
        switch (step.kind)
        {
            case Kind.Move:
                Vector3 p = player.position;
                walked += Vector3.ProjectOnPlane(p - lastPos, Vector3.up).magnitude;
                lastPos = p;
                done = walked >= moveMeters;
                SetProgress(walked / moveMeters);
                break;
            case Kind.Info:
            case Kind.Night:
                done = elapsed >= step.seconds;
                SetProgress(elapsed / Mathf.Max(0.01f, step.seconds));
                break;
            case Kind.Interact:
                done = elapsed > 0.5f && (GameSettings.WasPressedThisFrame(GameAction.Interact) || GameSettings.WasPressedThisFrame(GameAction.Carry));
                SetProgress(0f);
                break;
            case Kind.Earn:
                var money = SharedMoneyManager.Instance;
                done = money != null && money.CurrentMoney > moneyAtStart;
                SetProgress(0f);
                break;
        }
        UpdateRing(step);

        if (done)
        {
            GameAudio.Play("ui/confirm", 0.6f);
            int next = index + 1;
            HideCard();
            if (next >= steps.Length) { Finish(); return; }
            index = next;
            nextAt = Time.time + gapSeconds;
        }
    }

    /// <summary>index のカードを出す。夜を待つカードは、夜になるまで false。</summary>
    private bool TryBegin(int i, Transform player)
    {
        if (steps.Length == 0) { Finish(); return false; }
        index = i;
        var step = steps[i];
        if (step.kind == Kind.Night && !DayManager.Instance.IsNight) { Objective = null; return false; }
        if (DayManager.Instance.IsTransitioning || DayManager.Instance.IsGameOver) return false;

        stepStartedAt = Time.time;
        walked = 0f;
        lastPos = player.position;
        moneyAtStart = SharedMoneyManager.Instance != null ? SharedMoneyManager.Instance.CurrentMoney : 0;
        if (titleLabel != null) titleLabel.text = Keys(step.title);
        if (bodyLabel != null) bodyLabel.text = Keys(step.body);
        if (countLabel != null) countLabel.text = $"{i + 1} / {steps.Length}";
        if (closeHint != null) closeHint.text = "H で説明をとじる";
        Objective = string.IsNullOrEmpty(step.objective) ? null : Keys(step.objective);
        cardShown = true;
        SetProgress(0f);
        GameAudio.Play("ui/lobby", 0.5f);
        return true;
    }

    private void HideCard()
    {
        cardShown = false;
        if (ring != null) ring.gameObject.SetActive(false);
    }

    private void Finish()
    {
        HideCard();
        running = false;
        finished = true;
        Objective = null;
        PlayerPrefs.SetInt(DoneKey, 1);
        PlayerPrefs.Save();
    }

    /// <summary>文の中の {Interact} などを、いまのキーの名前にする（キーの設定を変えていても合うように）。</summary>
    private static string Keys(string text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        foreach (GameAction a in Enum.GetValues(typeof(GameAction)))
        {
            string tag = "{" + a + "}";
            if (text.Contains(tag)) text = text.Replace(tag, $"<color=#3B5EB5>{GameSettings.GetKeyLabel(a)}</color>");
        }
        return text;
    }

    private void SetProgress(float t)
    {
        if (progressFill == null) return;
        var rt = progressFill.rectTransform;
        rt.anchorMax = new Vector2(Mathf.Clamp01(t), 1f);
    }

    private void UpdateCardFade()
    {
        if (card == null) return;
        float target = cardShown ? 1f : 0f;
        visible = Mathf.MoveTowards(visible, target, Time.unscaledDeltaTime / fadeSeconds);
        card.alpha = visible;

    }

    private void UpdateRing(Step step)
    {
        if (ring == null) return;
        RectTransform target = step.highlight >= 0 && step.highlight < highlights.Length ? highlights[step.highlight] : null;
        bool on = target != null && target.gameObject.activeInHierarchy;
        ring.gameObject.SetActive(on);
        if (!on) return;
        // 囲む物の四隅を、枠のキャンバスの中の位置に直す（どちらも画面に重ねるキャンバス）
        var corners = new Vector3[4];
        target.GetWorldCorners(corners);
        var parent = (RectTransform)ring.parent;
        Vector2 min = parent.InverseTransformPoint(corners[0]);
        Vector2 max = parent.InverseTransformPoint(corners[2]);
        float pad = 14f + Mathf.Sin(Time.unscaledTime * 5f) * 4f;
        ring.anchorMin = ring.anchorMax = new Vector2(.5f, .5f);
        ring.pivot = new Vector2(.5f, .5f);
        ring.localPosition = (min + max) * .5f;
        ring.sizeDelta = (max - min) + Vector2.one * pad * 2f;
    }

#if UNITY_EDITOR
    /// <summary>配置ツールから：部品と説明の順番を入れる。</summary>
    public void EditorAssign(CanvasGroup cardGroup, TMP_Text title, TMP_Text body, TMP_Text count, TMP_Text close,
        Image fill, RectTransform ringRect, RectTransform[] targets, Step[] stepList)
    {
        card = cardGroup; titleLabel = title; bodyLabel = body; countLabel = count; closeHint = close;
        progressFill = fill; ring = ringRect; highlights = targets; steps = stepList;
        UnityEditor.EditorUtility.SetDirty(this);
    }

    [UnityEditor.MenuItem("Roomies/Tutorial/Reset Done Flag (show again)")]
    private static void EditorResetDone()
    {
        PlayerPrefs.DeleteKey(DoneKey);
        PlayerPrefs.Save();
        Debug.Log("[Tutorial] 次に部屋へ入ったとき、遊び方の説明をはじめから出します");
    }
#endif
}
