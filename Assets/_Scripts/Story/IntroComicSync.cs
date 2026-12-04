using Unity.Netcode;
using UnityEngine;

/// <summary>
/// 導入コミック（新しく始めたときだけ、GameRoom に入ってすぐ出る）を全員でそろえて見る係。GameRoom に 1 つ置く。
///
///  ・何コマ目まで出ているか（<see cref="Step"/>）をホストが決めて全員に配る。途中から入った人も今のコマから見る。
///  ・進める・とばすのはホストだけ（ほかの人の画面には「ホストが読み進めています」）。1 人のときは自分がホスト。
///  ・コミックの間は 1 日目の時間を止める（<see cref="HoldsClock"/> を DayManager が見る）。
///  ・「続きから」とゲームオーバーからのやり直しでは出さない。
/// 画面は GameRoomUI の <see cref="IntroComicUI"/>（UI のシーンにはネットワークの物を置かない決まりなので、こちらに分けた）。
/// 置くのは配置ツール `Roomies/Story/Place Intro Comic Sync`。
/// </summary>
public sealed class IntroComicSync : NetworkBehaviour
{
    public static IntroComicSync Instance { get; private set; }

    [Tooltip("コマの総数。配置ツール（Build Intro Comic）が台本から入れる。0 ならコミックを出さない")]
    [SerializeField, Min(0)] private int panelCount = 16;

    [Tooltip("新しく始めたときにコミックを出すか（確かめるときに切れるように）")]
    [SerializeField] private bool playOnNewGame = true;

    [Tooltip("ホストが何もしなくても次のコマへ進むまでの秒数（0 なら自動では進まない）")]
    [SerializeField, Min(0f)] private float autoAdvanceSeconds = 0f;

    // -1 = 出していない。0〜panelCount-1 = そのコマまで出ている
    private readonly NetworkVariable<int> step = new NetworkVariable<int>(
        -1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    private float stepStartedAt;

    /// <summary>いま出ているコマの通し番号（出していなければ -1）。</summary>
    public int Step => IsSpawned ? step.Value : -1;

    /// <summary>コミックが出ているか。</summary>
    public bool Active => IsSpawned && step.Value >= 0;

    public int PanelCount => panelCount;

    /// <summary>コミックの間、1 日目の時間を止めるか（DayManager が見る）。</summary>
    public static bool HoldsClock => Instance != null && Instance.Active;

    /// <summary>コマが変わったとき（全員の画面。UI が受ける）。引数は新しい通し番号（-1 で終わり）。</summary>
    public static event System.Action<int> StepChanged;

    /// <summary>
    /// 次に入る部屋でコミックを出す（タイトルの「あそぶ」が立てる。部屋に入ったら下ろす）。
    /// 確かめる道具は、コミックから確かめたいときにこれを立ててから入る。
    /// </summary>
    public static bool RequestOnNextGame;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
        StepChanged = null;
        RequestOnNextGame = false;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError("[IntroComic] IntroComicSync が 2 つあります。", this);
            return;
        }
        Instance = this;
    }

    public override void OnDestroy()
    {
        base.OnDestroy();
        if (Instance == this) Instance = null;
    }

    public override void OnNetworkSpawn()
    {
        step.OnValueChanged += OnStepChanged;
        if (IsServer)
        {
            // タイトルの「あそぶ」（はじめから）で入ったときだけ。「続きから」は PendingLoad がある。
            // 確かめる道具（Town/Walk など）で直接入ったときは RequestOnNextGame が立っていないので出さない
            bool continuing = SaveSystem.PendingLoad != null;
            bool requested = RequestOnNextGame;
            RequestOnNextGame = false;
            if (playOnNewGame && panelCount > 0 && requested && !continuing)
            {
                step.Value = 0;
                stepStartedAt = Time.time;
            }
        }
        StepChanged?.Invoke(step.Value);
    }

    public override void OnNetworkDespawn()
    {
        step.OnValueChanged -= OnStepChanged;
        StepChanged?.Invoke(-1);
    }

    private void OnStepChanged(int oldValue, int newValue)
    {
        StepChanged?.Invoke(newValue);
    }

    private void Update()
    {
        if (!IsServer || !Active || autoAdvanceSeconds <= 0f) return;
        if (Time.time - stepStartedAt >= autoAdvanceSeconds) ServerAdvance();
    }

    /// <summary>次のコマへ（ホストだけ）。最後のコマの次で終わる。</summary>
    public void ServerAdvance()
    {
        if (!IsServer || !Active) return;
        int next = step.Value + 1;
        step.Value = next >= panelCount ? -1 : next;
        stepStartedAt = Time.time;
    }

    /// <summary>ページの終わりまでとばす（ホストだけ。UI がページの最後のコマの番号を渡す）。</summary>
    public void ServerJumpTo(int target)
    {
        if (!IsServer || !Active) return;
        step.Value = target >= panelCount || target < 0 ? -1 : Mathf.Max(step.Value, target);
        stepStartedAt = Time.time;
    }

    /// <summary>コミックを終える（ホストだけ）。</summary>
    public void ServerSkip()
    {
        if (!IsServer || !Active) return;
        step.Value = -1;
    }

#if UNITY_EDITOR
    /// <summary>配置ツールから：台本のコマの数を入れる。</summary>
    public void EditorSetPanelCount(int count)
    {
        panelCount = Mathf.Max(0, count);
        UnityEditor.EditorUtility.SetDirty(this);
    }
#endif
}
