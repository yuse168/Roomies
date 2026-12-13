using System.Collections;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class DayManager : NetworkBehaviour
{
    [Header("スカイドーム")]
    [SerializeField] private Material morningSkyMaterial;
    [SerializeField] private Material nightSkyMaterial;
    [SerializeField, Range(0f, 2f)] private float morningAmbientIntensity = 0.9f;
    [SerializeField, Range(0f, 2f)] private float nightAmbientIntensity = 0.5f;
    [SerializeField, Range(0f, 2f)] private float morningReflectionIntensity = 0.7f;
    [SerializeField, Range(0f, 2f)] private float nightReflectionIntensity = 0.45f;
    [SerializeField] private Light environmentSun;
    [SerializeField, Range(0f, 3f)] private float morningSunIntensity = 1.2f;
    [SerializeField, Range(0f, 1f)] private float nightSunIntensity = 0.12f;

    [Header("Day設定")]
    [SerializeField] private int maxDay = 3;

    [Header("家賃設定")]
    [Tooltip("GameBalance.asset が無いときに使う家賃。通常は Resources/Balance/GameBalance を見る。")]
    [SerializeField] private int rentAmount = 500;

    [Header("ターン時間")]
    [SerializeField, Min(10f)] private float turnDuration = 180f;

    [Header("開発用")]
    [Tooltip("Hostでのみ、Nキーによるターン送りを許可します。Editor と Development Build だけで効きます。")]
    [SerializeField] private bool enableDebugDaySkip = true;

    // UIは別シーン（GameRoomUI）にあるので、読み込まれたら GameUIRefs から受け取る
    private TextMeshProUGUI dayText;
    private TextMeshProUGUI timerText;
    private DayTransitionUI transitionUI;
    private DayResultUI resultUI;
    private RentPaymentUI rentPaymentUI;
    private bool gameOverResultReady;
    private bool gameOverDisplayPending;
    private int resultRent, resultDays, resultTopEarned, resultTopSpent;
    private string resultTopEarner, resultTopSpender;

    [Header("家具のマルチ同期")]
    [Tooltip("NetworkObject + NetworkFurniture を付けた家具プレハブ。NetworkManagerのNetworkPrefabにも登録すること。")]
    [SerializeField] private GameObject networkFurniturePrefab;

    /// <summary>家具をネットワーク同期で生成できるか（プレハブ設定済みか）。</summary>
    public bool CanSpawnNetworkFurniture => networkFurniturePrefab != null;

    // 朝への切り替え演出中フラグ（サーバー側でタイマー・再入を止める）
    private readonly NetworkVariable<bool> isTransitioning = new(false);
    private readonly NetworkVariable<bool> sleepyMorning = new(false);
    public bool SleepyMorning => sleepyMorning.Value;
    public void ServerSetSleepyMorning(bool value) { if (IsServer) sleepyMorning.Value = value; }
    private int furnitureDeliveryCount;

    // 各プレイヤーの「その日の開始時点」の稼ぎ（今日の収支計算用）
    private readonly System.Collections.Generic.Dictionary<ulong, int> dayStartEarning
        = new System.Collections.Generic.Dictionary<ulong, int>();

    // 他スクリプト（家具編集など）から参照するためのアクセサ
    public static DayManager Instance { get; private set; }
    /// <summary>現在が夜ターンかどうか。</summary>
    public bool IsNight => currentTime != null && currentTime.Value == 1;
    public bool IsGameOver => isGameOver.Value;
    public bool CanBuyFurniture => IsSpawned && IsNight && !isGameOver.Value && !isTransitioning.Value;

    /// <summary>朝・夜の切り替え演出中か（BGMの開始待ちなどに使う）。</summary>
    public bool IsTransitioning => isTransitioning != null && isTransitioning.Value;

    /// <summary>残り時間（秒）。HUDの進捗バーなどが参照する。</summary>
    public float RemainingSeconds => remainingTime != null ? remainingTime.Value : 0f;

    /// <summary>1ターンの長さ（秒）。</summary>
    public float TurnDurationSeconds => turnDuration;

    /// <summary>現在のDay（1始まり）。夜イベントの難易度スケールなどが参照する。</summary>
    public int CurrentDay => currentDay != null ? Mathf.Max(1, currentDay.Value) : 1;

    /// <summary>家賃徴収までの日数サイクル（既定3日）。</summary>
    public int MaxDay => Mathf.Max(1, maxDay);

    // 診断用
    public int  DebugDay     => currentDay  != null ? currentDay.Value  : -1;
    public int  DebugTime    => currentTime != null ? currentTime.Value : -1;
    public bool DebugSpawned => NetworkObject != null && NetworkObject.IsSpawned;

    /// <summary>夜→朝に切り替わった瞬間に発火（全クライアント）。家具の配達などに使う。</summary>
    public static event System.Action OnMorningArrived;

    /// <summary>朝→夜に切り替わった瞬間に発火（全クライアント）。夜イベントの抽選などに使う。</summary>
    public static event System.Action OnNightArrived;

    // 夜イベント等による次回家賃への上乗せ額（サーバーのみ管理）
    private readonly NetworkVariable<int> rentSurcharge = new(
        0,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server);

    /// <summary>
    /// 何周目の家賃か（1始まり）。3日ごとに徴収するなら Day1〜3 が1周目、Day4〜6 が2周目。
    /// </summary>
    public int RentCycle => (Mathf.Max(1, CurrentDay) - 1) / MaxDay + 1;

    /// <summary>
    /// この周の基本家賃。`GameBalance.asset` があれば周ごとに上がる（難易度上昇）。
    /// 資産が無いときはインスペクターの `rentAmount` をそのまま使う。
    /// </summary>
    public int BaseRentThisCycle
    {
        get
        {
            GameBalance balance = GameBalance.Current;
            return balance != null ? balance.RentForCycle(RentCycle) : rentAmount;
        }
    }

    /// <summary>次回家賃への上乗せ額。セーブに残して続きから戻す。</summary>
    public int RentSurcharge => rentSurcharge != null ? rentSurcharge.Value : 0;

    /// <summary>次回の家賃徴収額（基本額＋上乗せ）。</summary>
    public int CurrentRentTotal => BaseRentThisCycle + rentSurcharge.Value;
    public int DaysUntilRent
    {
        get
        {
            int interval = Mathf.Max(1, maxDay);
            int day = Mathf.Max(1, DebugDay);
            return interval - ((day - 1) % interval);
        }
    }

    /// <summary>
    /// 夜イベントなどから次回家賃を上乗せ／値引きする（サーバーのみ）。
    /// 負の値を渡すと値引き。値引きは基本家賃の半額までに制限する
    /// （大家の気まぐれで家賃が無くなると3日の緊張感が消えるため）。
    /// </summary>
    public void ServerAddRentSurcharge(int amount)
    {
        if (!IsServer || amount == 0) return;
        int discountFloor = -(BaseRentThisCycle / 2);
        rentSurcharge.Value = Mathf.Max(discountFloor, rentSurcharge.Value + amount);
    }

    private NetworkVariable<int> currentDay = new NetworkVariable<int>(
        1,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    // 0 = 朝
    // 1 = 夜
    private NetworkVariable<int> currentTime = new NetworkVariable<int>(
        0,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private NetworkVariable<bool> isGameOver = new NetworkVariable<bool>(
        false,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private NetworkVariable<float> remainingTime = new NetworkVariable<float>(
        180f,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private void Awake()
    {
        // DayManagerはNetworkObjectと同じGameObjectに1つだけ置く。
        // UIへ誤って追加されたコンポーネントが昼夜状態を上書きしないよう防止する。
        if (GetComponent<NetworkObject>() == null)
        {
            Debug.LogError($"[DayManager] {name} にはNetworkObjectがありません。重複・誤配置として無効化します。");
            enabled = false;
            return;
        }

        if (Instance != null && Instance != this)
        {
            Debug.LogError($"[DayManager] DayManagerが重複しています。{name} を無効化します。");
            enabled = false;
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        if (!enabled) return;

        // 朝の演出・今日の収支・家賃の支払い・HUDの文字はUIシーン（GameRoomUI）にある。
        // UIシーンが読み込まれたら受け取る（足りないときは GameUIRefs が知らせる）
        GameUIRefs.WhenReady(OnGameUIReady);

        // 家具編集と夜イベント管理もシーンに実体で置いてある
        // （メニュー『Roomies/UI/Build Night Banner』が夜イベント管理も一緒に置く）
        if (FindAnyObjectByType<FurnitureEditController>() == null)
        {
            Debug.LogError(
                "[UI] FurnitureEditController がシーンにありません。GameRoom に置いてください。", this);
        }

        if (FindAnyObjectByType<NightEventManager>() == null)
        {
            Debug.LogError(
                "[UI] NightEventManager がシーンにありません。" +
                "メニュー『Roomies/UI/Build Night Banner』で置いてください。", this);
        }

        UpdateDayUI();
        UpdateTimerUI();
        ApplySkyMaterial(currentTime.Value);
        ApplySmugglingTime(currentTime.Value);
    }

    public override void OnNetworkSpawn()
    {
        currentDay.OnValueChanged += OnDayChanged;
        currentTime.OnValueChanged += OnTimeChanged;
        isGameOver.OnValueChanged += OnGameOverChanged;
        if (IsServer)
        {
            if (NetworkManager.SceneManager != null) NetworkManager.SceneManager.OnSceneEvent += OnGameOverSceneEvent;
            remainingTime.Value = turnDuration;
            SnapshotDayStartEarnings();
        }
        UpdateDayUI();
        UpdateTimerUI();
        ApplySkyMaterial(currentTime.Value);
        ApplySmugglingTime(currentTime.Value);
    }

    public override void OnNetworkDespawn()
    {
        StopAllCoroutines();
        if (IsServer && NetworkManager != null && NetworkManager.SceneManager != null)
            NetworkManager.SceneManager.OnSceneEvent -= OnGameOverSceneEvent;
        currentDay.OnValueChanged -= OnDayChanged;
        currentTime.OnValueChanged -= OnTimeChanged;
        isGameOver.OnValueChanged -= OnGameOverChanged;
    }

    public override void OnDestroy()
    {
        base.OnDestroy();

        GameUIRefs.Unsubscribe(OnGameUIReady);
        if (Instance == this) Instance = null;
    }

    private void OnGameUIReady(GameUIRefs ui)
    {
        dayText = ui.DayText;
        timerText = ui.TimerText;
        transitionUI = ui.TransitionUI;
        resultUI = ui.ResultUI;
        rentPaymentUI = ui.RentPaymentUI;
        UpdateDayUI();
        UpdateTimerUI();
    }

    private void Update()
    {
        ShowPendingGameOver();
        if (!IsSpawned || isGameOver.Value) return;
        UpdateSky();

        UpdateTimerUI();

        if (!IsServer) return;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // 開発用のターン送り。製品ビルドでは、インスペクターの設定に関係なく効かない
        if (enableDebugDaySkip &&
            Keyboard.current != null &&
            Keyboard.current.nKey.wasPressedThisFrame)
        {
            AdvanceTurnServer();
        }
#endif

        // 朝への切り替え演出中はタイマーを止める。導入コミック（IntroComicSync）の間も止める
        if (isTransitioning.Value || IntroComicSync.HoldsClock || MansionJob.HoldsClock) return;

        remainingTime.Value -= Time.deltaTime;

        if (remainingTime.Value <= 0f)
        {
            AdvanceTurnServer();
        }
    }

    /// <summary>
    /// 全員が寝たときに夜を切り上げる（サーバーのみ）。
    /// 夜のあいだだけ効く。<see cref="SleepManager"/> から呼ぶ。
    /// </summary>
    public void ServerSkipToMorning()
    {
        if (!IsServer || !IsSpawned) return;
        if (isGameOver.Value || isTransitioning.Value) return;
        if (currentTime.Value != 1) return;

        AdvanceTurnServer();
    }

    private void AdvanceTurnServer()
    {
        if (!IsServer) return;
        if (isGameOver.Value) return;
        if (isTransitioning.Value) return;

        remainingTime.Value = turnDuration;

        // 朝 → 夜（演出なし）
        if (currentTime.Value == 0)
        {
            currentTime.Value = 1;
            return;
        }

        // 夜 → 新しい日の朝。次の日番号を決めてから演出付きで切り替える。
        // 日数はリセットせず、DAY 4、DAY 5…と増え続ける。
        // 家賃だけを指定日数ごと（初期値は3日）に徴収する。
        int nextDay = currentDay.Value + 1;
        bool collectRent = currentDay.Value % Mathf.Max(1, maxDay) == 0;

        StartCoroutine(NightEndRoutine(nextDay, collectRent));
    }

    /// <summary>
    /// 夜終わりのシーケンス（サーバー進行）。
    /// 1) 今日の収支ランキングを全画面でドン！ドン！表示
    /// 2) 続けて「○日目」の朝演出 → 暗転中に日付更新＆全員リスポーン → 朝再開
    /// </summary>
    private IEnumerator NightEndRoutine(int nextDay, bool collectRent)
    {
        isTransitioning.Value = true;
        skipPresentation = false;

        // ---- 1) 今日の収支リザルト（ホストは Backspace でとばせる） ----
        string resultData = BuildResultData(out _);
        ShowDayResultClientRpc(resultData);
        float resultSeconds = resultUI != null
            ? resultUI.DurationFor(resultData)
            : DayResultUI.DefaultDuration(resultData);
        // 家賃の画面をはさまない日は、収支が消えていくのに重ねて夜を落とす（間に何もない時間を作らない）
        float overlap = collectRent ? 0f : (resultUI != null ? resultUI.FadeOutSeconds : .4f) + .2f;
        yield return WaitOrSkip(Mathf.Max(0f, resultSeconds - overlap), () => SkipDayResultClientRpc(),
            collectRent ? DayResultUI.SkipFadeSeconds : 0f);   // とばしたら、消えていく収支に重ねてすぐ夜を落とす
        if (collectRent) HideDayResultClientRpc();

        // ---- 2) 3日目だけ、全員へ家賃支払いフェーズを表示 ----
        if (collectRent)
        {
            int total = CurrentRentTotal;
            SharedMoneyManager money = SharedMoneyManager.Instance;
            int balance = money != null
                ? money.CurrentMoney
                : 0;
            bool canPay = money != null &&
                          money.TrySpend(
                              total,
                              SharedMoneyReason.Rent,
                              $"Day {currentDay.Value}");

            if (canPay)
            {
                rentSurcharge.Value = 0;
                Debug.Log($"家賃支払い成功（¥{total}）");
            }
            else
            {
                Debug.Log("共同口座のお金が足りない！");
            }

            PlayRentPaymentClientRpc(total, balance, canPay);

            float duration = canPay
                ? RentPaymentUI.SuccessDuration
                : RentPaymentUI.FailureDuration;
            // 払えた日は、家賃の画面が自分で消えていくのに重ねて夜を落とす（RentPaymentUI は最後の 0.5 秒で消える）
            yield return new WaitForSecondsRealtime(canPay ? Mathf.Max(0f, duration - .9f) : duration);

            if (!canPay)
            {
                HideRentPaymentClientRpc();
                isTransitioning.Value = false;
                GameOver();
                yield break;
            }
        }

        // ---- 3) 翌朝の演出（暗くなる → 日付が変わる → 朝日で明るくなる） ----
        skipPresentation = false;
        float blackout = transitionUI != null ? transitionUI.BlackoutSeconds : DayTransitionUI.DefaultBlackoutSeconds;
        float afterBlackout = transitionUI != null ? transitionUI.SecondsAfterBlackout : DayTransitionUI.DefaultSecondsAfterBlackout;
        PlayDayTransitionClientRpc(currentDay.Value, nextDay);
        yield return new WaitForSeconds(blackout);

        HideDayResultClientRpc();   // 重ねて落とした収支を、暗いうちに片付ける
        if (collectRent) HideRentPaymentClientRpc();   // 払えた日の家賃の画面も、夜を重ねてから片付ける

        // 暗転中に日付・時間を更新（OnTimeChangedで空も朝に変わる）
        currentDay.Value = nextDay;
        currentTime.Value = 0;
        remainingTime.Value = turnDuration;

        RespawnAllPlayers();
        SnapshotDayStartEarnings();      // 新しい日の基準を記録
        ActivateAllFurnitureEffects();   // 家具の効果を翌朝から有効化（同期）

        // 暗いあいだ（日付が変わる前）に押されたとばしも、ここで効かせる
        yield return WaitOrSkip(afterBlackout, () => SkipDayTransitionClientRpc(), DayTransitionUI.SkipFadeSeconds);

        isTransitioning.Value = false;
    }

    // ---- 演出をとばす（ホストだけ。ホストはサーバーなので RPC は要らない） ----
    private bool skipPresentation;

    /// <summary>収支の発表・朝の切り替えを、ホストがとばす。演出中でなければ何もしない。</summary>
    public void HostSkipPresentation()
    {
        if (!IsServer || !isTransitioning.Value) return;
        skipPresentation = true;
    }

    /// <summary>
    /// 決まった秒数を待つ。途中でホストがとばしたら、全員へ早送りを知らせて短く待つ。
    /// （入れ子の IEnumerator にしておくと、テストが MoveNext で流したときは待たずに進む）
    /// </summary>
    private IEnumerator WaitOrSkip(float seconds, System.Action onSkip, float skipSeconds)
    {
        float end = Time.time + seconds;
        while (Time.time < end)
        {
            if (skipPresentation)
            {
                skipPresentation = false;
                onSkip?.Invoke();
                yield return new WaitForSeconds(Mathf.Min(skipSeconds, end - Time.time));
                yield break;
            }
            yield return null;
        }
    }

    /// <summary>家具の注文の結果（注文した本人の画面でだけ呼ばれる）：成功したか・カタログの番号・メッセージ。</summary>
    public static event System.Action<bool, int, string> FurniturePurchaseResult;

    /// <summary>家具をネットワーク同期で生成する（サーバー権限・代金もここで引く）。</summary>
    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void BuyFurnitureServerRpc(
        int catalogIndex,
        RpcParams rpcParams = default)
    {
        ulong requester = rpcParams.Receive.SenderClientId;
        bool success = TryPurchaseFurniture(requester, catalogIndex, out string message);
        FurniturePurchaseResultClientRpc(requester, success, catalogIndex, message);
    }

    // 金額・時間帯・配達先はServerで確定し、生成に成功した注文だけ決済する。
    private bool TryPurchaseFurniture(ulong requester, int catalogIndex, out string message)
    {
        message = "家具ショップは夜の自由行動中だけ利用できます";
        if (!IsServer || !CanBuyFurniture) return false;

        message = "プレイヤーの準備ができていません";
        if (NetworkManager == null ||
            !NetworkManager.ConnectedClients.TryGetValue(requester, out var client) ||
            client.PlayerObject == null || !client.PlayerObject.IsSpawned)
            return false;

        message = "同期用家具Prefabの設定が不正です";
        if (networkFurniturePrefab == null ||
            networkFurniturePrefab.GetComponent<NetworkObject>() == null ||
            networkFurniturePrefab.GetComponent<NetworkFurniture>() == null ||
            !NetworkManager.NetworkConfig.Prefabs.Contains(networkFurniturePrefab))
            return false;

        var item = FurnitureCatalog.Get(catalogIndex);
        message = "商品データが不正です";
        if (item == null || item.cost <= 0 ||
            !float.IsFinite(item.placeholderSize.x) || item.placeholderSize.x <= 0f ||
            !float.IsFinite(item.placeholderSize.y) || item.placeholderSize.y <= 0f ||
            !float.IsFinite(item.placeholderSize.z) || item.placeholderSize.z <= 0f)
            return false;

        // カタログのPrefabは見た目用。同期ルートの子にNetworkObjectを追加しない。
        if (item.prefab != null && item.prefab.GetComponentInChildren<NetworkObject>(true) != null)
            return false;

        var marker = FindAnyObjectByType<FurnitureDeliveryPoint>();
        message = "家具の配達地点が設定されていません";
        if (marker == null) return false;

        // 注文者ごとのローカルカウンターではなく、全注文で一つの配置順を使う。
        float angle = furnitureDeliveryCount * 1.1f;
        float radius = Mathf.Min(0.4f + 0.25f * furnitureDeliveryCount, 1.6f);
        Vector3 ground = marker.transform.position +
                         new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
        Vector3 center = ground + Vector3.up * (item.placeholderSize.y * 0.5f);
        message = "家具の配達地点が不正です";
        if (!float.IsFinite(center.x) || !float.IsFinite(center.y) || !float.IsFinite(center.z))
            return false;

        var money = SharedMoneyManager.Instance;
        message = $"残高不足（必要 ¥{item.cost}）";
        if (money == null || !money.CanPay(item.cost)) return false;

        GameObject go = null;
        NetworkObject no = null;
        try
        {
            go = Instantiate(networkFurniturePrefab, center, Quaternion.identity);
            no = go.GetComponent<NetworkObject>();
            no.Spawn(true);
            NetworkFurniture furniture = go.GetComponent<NetworkFurniture>();
            furniture.ServerSetIndex(catalogIndex);
            // 見た目が決まってから床へ載せ直す（配達地点の高さのままだと床に埋まる）
            furniture.ServerPlaceOnGround();
        }
        catch (System.Exception exception)
        {
            RemoveFailedFurniture(go, no);
            Debug.LogWarning($"[Furniture] 家具生成に失敗: {exception.Message}");
            message = "家具を配達できませんでした。代金は引かれていません";
            return false;
        }

        if (!money.TrySpend(
                item.cost,
                SharedMoneyReason.FurniturePurchase,
                $"client={requester}, item={item.id}"))
        {
            RemoveFailedFurniture(go, no);
            return false;
        }

        PlayerEarning.ServerAddSpent(requester, item.cost);   // 結果画面の「いちばん使った人」
        furnitureDeliveryCount++;
        message = $"{item.displayName}を配達しました";
        return true;
    }

    private static void RemoveFailedFurniture(GameObject go, NetworkObject no)
    {
        if (no != null && no.IsSpawned) no.Despawn(true);
        else if (go != null) Destroy(go);
    }

    [ClientRpc]
    private void FurniturePurchaseResultClientRpc(
        ulong targetClientId,
        bool success,
        int catalogIndex,
        string message)
    {
        if (NetworkManager.Singleton == null ||
            NetworkManager.Singleton.LocalClientId != targetClientId)
            return;

        // 部屋の PC の家具ショップ（RoomComputerUI）に結果を知らせる（注文した本人の画面だけ）
        FurniturePurchaseResult?.Invoke(success, catalogIndex, message);
    }

    /// <summary>朝に全ての同期家具の効果を有効化する（サーバー）。</summary>
    private void ActivateAllFurnitureEffects()
    {
        if (!IsServer) return;
        foreach (var nf in FindObjectsByType<NetworkFurniture>())
        {
            nf.ServerActivateEffect();
        }
    }

    // 各プレイヤーの現在の稼ぎを「その日の開始値」として記録
    private void SnapshotDayStartEarnings()
    {
        dayStartEarning.Clear();
        if (IsServer) DayLedger.ServerReset();   // 項目ごとのうちわけも、新しい日から数え直す
        var players = FindObjectsByType<PlayerEarning>();
        foreach (var pe in players)
        {
            var no = pe.GetComponent<NetworkObject>();
            if (no != null) dayStartEarning[no.NetworkObjectId] = pe.GetEarning();
        }
    }

    public bool ServerTryGetDayStart(ulong playerObjectId, out int amount)
    {
        amount = 0;
        return IsServer && dayStartEarning.TryGetValue(playerObjectId, out amount);
    }

    public void ServerSetDayStart(ulong playerObjectId, int amount)
    {
        if (IsServer) dayStartEarning[playerObjectId] = amount;
    }

    // 今日の収支（うちわけ・ひとりずつ・合計）を配る文字にする。形は DayResultData を見る
    private string BuildResultData(out int playerCount)
    {
        var data = new DayResultData { day = currentDay.Value };
        var list = data.players;
        var players = FindObjectsByType<PlayerEarning>();

        foreach (var pe in players)
        {
            int baseline = 0;
            var no = pe.GetComponent<NetworkObject>();
            if (no != null) dayStartEarning.TryGetValue(no.NetworkObjectId, out baseline);

            int today = pe.GetEarning() - baseline;

            string name = "Player";
            var nd = pe.GetComponent<PlayerNameDisplay>();
            if (nd != null) name = nd.GetPlayerName();

            list.Add((name, today));
        }

        list.Sort((a, b) => b.amount.CompareTo(a.amount)); // 金額の降順
        if (list.Count > DayResultData.MaxPlayers) list.RemoveRange(DayResultData.MaxPlayers, list.Count - DayResultData.MaxPlayers);

        // うちわけと合計は共同口座の動き（家賃はこのあとに払うので入っていない）
        var ledger = DayLedger.ServerSnapshot();
        long total = 0;
        foreach (var item in ledger) total += item.amount;
        data.total = (int)System.Math.Clamp(total, int.MinValue, int.MaxValue);
        data.SetCategories(ledger);

        playerCount = list.Count;
        return data.Encode();
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void ShowDayResultClientRpc(string data)
    {
        if (resultUI != null) resultUI.Play(data);
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void SkipDayResultClientRpc()
    {
        if (resultUI != null) resultUI.FastForward();
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void SkipDayTransitionClientRpc()
    {
        if (transitionUI != null) transitionUI.FastForward();
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void HideDayResultClientRpc()
    {
        if (resultUI != null) resultUI.Hide();
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void PlayRentPaymentClientRpc(int rent, int balance, bool canPay)
    {
        GameAudio.Play(canPay ? "rent/paid" : "rent/failed");

        if (rentPaymentUI != null)
            rentPaymentUI.Play(rent, balance, canPay);
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void HideRentPaymentClientRpc()
    {
        if (rentPaymentUI != null)
            rentPaymentUI.Hide();
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void PlayDayTransitionClientRpc(int fromDay, int toDay)
    {
        if (transitionUI != null)
        {
            transitionUI.Play(fromDay, toDay);
        }
    }

    /// <summary>接続中の全プレイヤーをスポーン地点へ戻す（サーバーのみ）。</summary>
    private void RespawnAllPlayers()
    {
        if (!IsServer || NetworkManager == null) return;

        foreach (var client in NetworkManager.ConnectedClientsList)
        {
            var playerObj = client.PlayerObject;
            if (playerObj == null) continue;

            var spawnSync = playerObj.GetComponent<PlayerSpawnSync>();
            if (spawnSync != null)
            {
                spawnSync.ServerRespawn();
            }
        }
    }

    // ================================================================
    // 夜イベント連携（NightEventManagerはNetworkBehaviourではないため、
    // シーン配置済みのこのオブジェクトがRPCを中継する）
    // ================================================================

    /// <summary>夜イベントの演出を全クライアントへ送る（サーバーのみ）。</summary>
    public void ServerSendNightEvent(byte eventType, int value)
    {
        if (!IsServer) return;
        NightEventClientRpc(eventType, value);
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void NightEventClientRpc(byte eventType, int value)
    {
        if (NightEventManager.Instance != null)
            NightEventManager.Instance.PlayEventVisual(eventType, value);
    }

    /// <summary>全員にバナー告知を送る（サーバーのみ）。</summary>
    public void ServerSendAnnounce(string title, string body, byte style)
    {
        if (!IsServer) return;
        AnnounceClientRpc(title, body, style);
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void AnnounceClientRpc(string title, string body, byte style)
    {
        if (NightEventManager.Instance != null)
            NightEventManager.Instance.ShowBanner(title, body, style);
    }

    /// <summary>特定プレイヤーだけにバナー告知を送る（サーバーのみ）。</summary>
    public void ServerSendAnnounceTo(ulong clientId, string title, string body, byte style)
    {
        if (!IsServer) return;
        AnnounceToClientRpc(title, body, style,
            RpcTarget.Single(clientId, RpcTargetUse.Temp));
    }

    [Rpc(SendTo.SpecifiedInParams)]
    private void AnnounceToClientRpc(string title, string body, byte style, RpcParams rpcParams = default)
    {
        if (NightEventManager.Instance != null)
            NightEventManager.Instance.ShowBanner(title, body, style);
    }

    /// <summary>全員の画面を揺らす（サーバーのみ）。地震イベント用。</summary>
    public void ServerSendCameraShake(float duration, float magnitude)
    {
        if (!IsServer) return;
        ShakeCameraClientRpc(duration, magnitude);
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void ShakeCameraClientRpc(float duration, float magnitude)
    {
        if (NightEventManager.Instance != null)
            NightEventManager.Instance.ShakeCamera(duration, magnitude);
    }

    private void GameOver()
    {
        if (!IsServer) return;

        gameOverResultReady = false;
        isGameOver.Value = true;

        // 2 人以上なら、ゲームオーバーの画面の前に貧乏神ずもう。終わったら BinbouSumoManager が ServerShowGameOver を呼ぶ
        var sumo = BinbouSumoManager.Instance;
        if (sumo != null && sumo.ServerTryStart(CurrentRentTotal))
        {
            Debug.Log("GAME OVER → 貧乏神ずもう");
            return;
        }

        ServerShowGameOver(CurrentRentTotal);

        Debug.Log("GAME OVER");
    }

    /// <summary>
    /// ゲームオーバー（結果）の画面を全員に出す（サーバーのみ）。貧乏神ずもうが終わったあとにも呼ばれる。
    /// 暮らした日数・いちばん稼いだ人・いちばん使った人はホストで数えて、同じ文字を全員へ配る。
    /// </summary>
    public void ServerShowGameOver(int rent)
    {
        if (!IsServer || !isGameOver.Value) return;

        var names = new System.Collections.Generic.List<string>();
        var earned = new System.Collections.Generic.List<int>();
        var spent = new System.Collections.Generic.List<int>();
        if (NetworkManager != null)
        {
            foreach (var client in NetworkManager.ConnectedClientsList)
            {
                var player = client.PlayerObject;
                var pe = player != null ? player.GetComponent<PlayerEarning>() : null;
                if (pe == null) continue;

                var nd = player.GetComponent<PlayerNameDisplay>();
                names.Add(nd != null ? nd.GetPlayerName() : "Player");
                earned.Add(pe.RunEarned);
                spent.Add(pe.RunSpent);
            }
        }

        string topEarner = RunResult.PickTop(names, earned, out int topEarned);
        string topSpender = RunResult.PickTop(names, spent, out int topSpent);
        Debug.Log($"[Result] {CurrentDay}日 暮らした / 稼いだ {topEarner} ¥{topEarned} / 使った {topSpender} ¥{topSpent}");

        RememberGameOver(rent, CurrentDay, topEarner, topEarned, topSpender, topSpent);
        ShowGameOverClientRpc(rent, CurrentDay, topEarner, topEarned, topSpender, topSpent);
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void ShowGameOverClientRpc(int rent, int daysLived,
                                       string topEarner, int topEarned,
                                       string topSpender, int topSpent)
    {
        RememberGameOver(rent, daysLived, topEarner, topEarned, topSpender, topSpent);
        ShowPendingGameOver();
    }

    private void RememberGameOver(int rent, int days, string earner, int earned, string spender, int spent)
    {
        resultRent = rent; resultDays = days; resultTopEarner = earner; resultTopEarned = earned;
        resultTopSpender = spender; resultTopSpent = spent;
        gameOverResultReady = true;
        gameOverDisplayPending = true;
    }

    private void ShowPendingGameOver()
    {
        if (!gameOverDisplayPending || GameOverScreen.Instance == null) return;
        GameOverScreen.Instance.Show(resultRent, resultDays, resultTopEarner, resultTopEarned, resultTopSpender, resultTopSpent);
        gameOverDisplayPending = false;
    }

    private void OnGameOverSceneEvent(SceneEvent sceneEvent)
    {
        if (!IsServer || !gameOverResultReady || sceneEvent.SceneEventType != SceneEventType.SynchronizeComplete) return;
        ShowGameOverToClientRpc(resultRent, resultDays, resultTopEarner, resultTopEarned, resultTopSpender, resultTopSpent,
            RpcTarget.Single(sceneEvent.ClientId, RpcTargetUse.Temp));
    }

    [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
    private void ShowGameOverToClientRpc(int rent, int days, string earner, int earned, string spender, int spent, RpcParams rpcParams = default)
    {
        RememberGameOver(rent, days, earner, earned, spender, spent);
        ShowPendingGameOver();
    }

    /// <summary>
    /// セーブから進行を戻す（サーバーのみ）。
    /// 続きから始めるときに <see cref="RunSaveManager"/> が1回だけ呼ぶ。
    /// </summary>
    /// <param name="savedDay">Day（1始まり）</param>
    /// <param name="savedTime">0=朝 / 1=夜</param>
    /// <param name="savedRemaining">そのターンの残り秒。0以下ならターンの頭から</param>
    /// <param name="savedSurcharge">次回家賃への上乗せ額</param>
    public void ServerApplySavedState(int savedDay, int savedTime, float savedRemaining, int savedSurcharge)
    {
        if (!IsServer || !IsSpawned) return;

        isGameOver.Value = false;
        isTransitioning.Value = false;
        currentDay.Value = Mathf.Max(1, savedDay);
        currentTime.Value = savedTime == 1 ? 1 : 0;
        rentSurcharge.Value = savedSurcharge;
        remainingTime.Value = savedRemaining > 1f && savedRemaining <= turnDuration
            ? savedRemaining
            : turnDuration;

        ApplySkyMaterial(currentTime.Value);
        ApplySmugglingTime(currentTime.Value);
        UpdateDayUI();
        UpdateTimerUI();
        SnapshotDayStartEarnings();
    }

    /// <summary>
    /// セーブにあった家具を、覚えていた場所へ置き直す（サーバーのみ）。
    /// 買うときと違ってお金は引かない。置けなければ null を返す。
    /// </summary>
    public NetworkFurniture ServerSpawnFurniture(int catalogIndex, Vector3 position, float yaw)
    {
        if (!IsServer || !IsSpawned) return null;
        if (!CanSpawnNetworkFurniture) return null;
        if (FurnitureCatalog.Get(catalogIndex) == null) return null;
        if (!float.IsFinite(position.x) || !float.IsFinite(position.y) || !float.IsFinite(position.z)) return null;

        GameObject go = null;
        NetworkObject no = null;
        try
        {
            go = Instantiate(networkFurniturePrefab, position, Quaternion.Euler(0f, yaw, 0f));
            no = go.GetComponent<NetworkObject>();
            no.Spawn(true);

            NetworkFurniture furniture = go.GetComponent<NetworkFurniture>();
            furniture.ServerSetIndex(catalogIndex);
            furnitureDeliveryCount++;
            return furniture;
        }
        catch (System.Exception exception)
        {
            RemoveFailedFurniture(go, no);
            Debug.LogWarning($"[Save] 家具の復元に失敗: {exception.Message}");
            return null;
        }
    }

    /// <summary>
    /// ゲームオーバー画面の「もう一度」から呼ぶ。Day1の朝からやり直す。
    /// 家具と所持金はそのまま残す（建て直しの楽しみを消さないため）。
    /// </summary>
    public void ServerRestartGame()
    {
        if (!IsSpawned) return;
        if (!IsServer)
        {
            RequestRestartServerRpc();
            return;
        }

        ServerRestartInternal();
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void RequestRestartServerRpc(RpcParams rpcParams = default)
    {
        // やり直せるのはホストだけ（画面側でもボタンを隠しているが、念のため）
        if (rpcParams.Receive.SenderClientId != NetworkManager.ServerClientId) return;
        ServerRestartInternal();
    }

    private void ServerRestartInternal()
    {
        if (!IsServer || !isGameOver.Value) return;

        StopAllCoroutines();

        gameOverResultReady = false;
        gameOverDisplayPending = false;
        sleepyMorning.Value = false;

        isGameOver.Value = false;
        isTransitioning.Value = false;
        rentSurcharge.Value = 0;
        currentDay.Value = 1;
        currentTime.Value = 0;
        remainingTime.Value = turnDuration;
        furnitureDeliveryCount = 0;

        RespawnAllPlayers();
        SnapshotDayStartEarnings();
        foreach (var pe in FindObjectsByType<PlayerEarning>())
            pe.ServerResetRunStats();   // 結果画面の数は Day1 から数え直す
        HideGameOverClientRpc();

        Debug.Log("ゲームをDay1からやり直します");
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void HideGameOverClientRpc()
    {
        gameOverResultReady = false;
        gameOverDisplayPending = false;
        if (GameOverScreen.Instance != null) GameOverScreen.Instance.Hide();
    }

    private void OnDayChanged(int oldDay, int newDay)
    {
        UpdateDayUI();
    }

    private void OnTimeChanged(int oldTime, int newTime)
    {
        UpdateDayUI();
        ApplySkyMaterial(newTime);
        ApplySmugglingTime(newTime);

        // 夜(1)→朝(0) になったら配達などのトリガーを発火
        if (newTime == 0)
        {
            // 朝の切り替えの演出中は、演出が朝日の出る瞬間に鳴らす
            if (transitionUI == null || !transitionUI.IsPlaying) GameAudio.Play("day/morning");
            OnMorningArrived?.Invoke();
        }
        // 朝(0)→夜(1) になったら夜イベントのトリガーを発火
        else if (newTime == 1)
        {
            GameAudio.Play("day/night");
            OnNightArrived?.Invoke();
        }
    }

    /// <summary>運び屋NPCへ時間帯を直接反映する。イベント購読順に依存させない。</summary>
    private void ApplySmugglingTime(int time)
    {
        bool isNight = time == 1;
        int count = SmugglingContact.ApplyNightStateToAll(isNight);
        Debug.Log($"[Smuggling] DayManagerが時間帯を適用: isNight={isNight}, contacts={count}");
    }

    private void OnGameOverChanged(bool oldValue, bool newValue)
    {
        UpdateDayUI();
        UpdateTimerUI();

        if (newValue && !oldValue)
        {
            GameAudio.Play("day/gameover");
            if (GameMusic.Instance != null) GameMusic.Instance.StopMusic();
        }
    }

    private void UpdateDayUI()
    {
        if (dayText == null) return;

        if (isGameOver.Value)
        {
            dayText.text = "GAME OVER";
            return;
        }

        string timeText = currentTime.Value == 0 ? "朝" : "夜";

        dayText.text = "DAY " + currentDay.Value + " " + timeText;
    }

    [SerializeField, Range(.5f, .95f)] private float duskStart = .72f;
    [SerializeField] private Vector2 solarAltitude = new Vector2(17f, 68f);
    [SerializeField] private Vector2 solarAzimuth = new Vector2(-105f, 65f);
    [SerializeField, Range(0f, 30f)] private float sunriseAltitude = 7f;
    [SerializeField] private Color sunriseLight = new Color(1f, .69f, .44f);
    [SerializeField, Range(0f, 1f)] private float sunriseAmbientScale = .58f;
    [SerializeField] private Color sunsetLight = new Color(1f, .53f, .24f);
    [SerializeField, Min(.1f)] private float dawnSeconds = 5f;
    private Material movingSky;
    private float skyProgress = -1f;
    private float dawn = 1f;
    private bool wasNight;
    private int skyBucket = int.MinValue;
    public float NightWeight { get; private set; }

    private void UpdateSky()
    {
        if (movingSky == null) return;
        float target = IsNight ? 1f : Mathf.Clamp01(1f - RemainingSeconds / Mathf.Max(1f, turnDuration));
        if (skyProgress < 0f || (wasNight && !IsNight))
        {
            dawn = skyProgress < 0f ? 1f : 0f;
            skyProgress = target;
        }
        wasNight = IsNight;
        dawn = Mathf.MoveTowards(dawn, 1f, Time.deltaTime / dawnSeconds);
        skyProgress = Mathf.MoveTowards(skyProgress, target, Time.deltaTime / dawnSeconds);
        float t = skyProgress;
        float dusk = Mathf.InverseLerp(duskStart, 1f, t);
        NightWeight = Mathf.Max(1f - Mathf.SmoothStep(0, 1, dawn), Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.38f, 1, dusk)));
        float amber = Mathf.SmoothStep(0, 1, dusk * 1.8f);
        float noon = Mathf.Sin(Mathf.PI * t);
        float morning = 1f - Mathf.SmoothStep(0f, 1f, t * 2f);
        if (environmentSun != null)
        {
            float elevation = Mathf.Lerp(Mathf.Lerp(solarAltitude.x, sunriseAltitude, morning), solarAltitude.y, noon);
            environmentSun.transform.rotation = Quaternion.Euler(elevation, Mathf.Lerp(solarAzimuth.y - 360f, Mathf.Lerp(solarAzimuth.x, solarAzimuth.y, t), dawn), 0);
            environmentSun.intensity = Mathf.Lerp(morningSunIntensity * (.77f + .35f * noon), nightSunIntensity, NightWeight);
            Color day = Color.Lerp(Color.white, sunriseLight, morning);
            environmentSun.color = Color.Lerp(Color.Lerp(day, sunsetLight, amber), new Color(.6f,.72f,1f), NightWeight);
            Shader.SetGlobalVector("_RoomiesSunDir", -environmentSun.transform.forward);
        }
        Shader.SetGlobalVector("_RoomiesSkyPhase", new Vector4(NightWeight, amber, morning, 0));
        float ambient = morningAmbientIntensity * Mathf.Lerp(1f, sunriseAmbientScale, morning);
        RenderSettings.ambientIntensity = Mathf.Lerp(ambient, nightAmbientIntensity, NightWeight);
        RenderSettings.reflectionIntensity = Mathf.Lerp(morningReflectionIntensity, nightReflectionIntensity, NightWeight);
        int bucket = Mathf.RoundToInt((NightWeight - morning) * 4);
        if (bucket != skyBucket) { skyBucket = bucket; DynamicGI.UpdateEnvironment(); }
    }

    private void ApplySkyMaterial(int time)
    {
        if (!IsSpawned) return;
        if (movingSky == null) movingSky = Resources.Load<Material>("RoomiesSky");
        if (movingSky != null)
        {
            RenderSettings.skybox = movingSky;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
            UpdateSky();
            return;
        }
        bool isMorning = time == 0;
        Material skyMaterial = time == 0 ? morningSkyMaterial : nightSkyMaterial;

        if (environmentSun != null)
        {
            environmentSun.intensity = isMorning ? morningSunIntensity : nightSunIntensity;
            environmentSun.color = isMorning ? new Color(1f, .94f, .82f) : new Color(.6f, .72f, 1f);
        }

        if (skyMaterial != null)
        {
            RenderSettings.skybox = skyMaterial;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
            RenderSettings.ambientIntensity =
                isMorning ? morningAmbientIntensity : nightAmbientIntensity;
            RenderSettings.reflectionIntensity =
                isMorning ? morningReflectionIntensity : nightReflectionIntensity;
            DynamicGI.UpdateEnvironment();
        }
    }

    private void UpdateTimerUI()
    {
        if (timerText == null) return;

        if (isGameOver.Value)
        {
            timerText.text = "";
            return;
        }

        int totalSeconds = Mathf.CeilToInt(remainingTime.Value);

        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;

        timerText.text =
            minutes.ToString("00") + ":" +
            seconds.ToString("00");
    }
}
