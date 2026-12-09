using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// 部屋の進行をホストの端末へ保存し、「続きから」を反映する係。
/// GameRoomシーンに**実体として1つ置く**（メニュー `Roomies/Save/Build Save Manager`）。
///
/// ホスト（サーバー）でだけ動く。参加している人数は関係なく、
/// 1人で始めても、あとから友達が入ってきても同じように進む。
///
/// やること：
///  ・開始時：ロビーで選んだセーブ（<see cref="SaveSystem.PendingLoad"/>）を部屋へ反映する
///  ・途中：ターンが変わる・家具が増減する・お金が動くたびに上書き保存する
///  ・参加者が入ってきたら、セーブにある同じ名前の人の所持金を戻す
///
/// 規約（AGENTS.md）：実行時に見た目を作らない。間隔や挙動はインスペクターで変えられる。
/// </summary>
public class RunSaveManager : MonoBehaviour
{
    [Header("オートセーブ")]
    [Tooltip("状態が変わっていないか調べる間隔（秒）。変わっていたときだけ書き込む。")]
    [SerializeField, Min(0.5f)] private float checkInterval = 2f;

    [Tooltip("変化が無くてもこの秒数ごとに保存し直す。0で無効。")]
    [SerializeField, Min(0f)] private float forceSaveInterval = 60f;

    [Tooltip("切ると保存しなくなる（デバッグ用）。")]
    [SerializeField] private bool autoSave = true;

    [Header("ゲームオーバー")]
    [Tooltip("家賃を払えずに負けたら、セーブを消す（その部屋の続きは無くなる）。")]
    [SerializeField] private bool deleteSaveOnGameOver = true;

    [Header("続きから")]
    [Tooltip("参加者の所持金を名前で突き合わせて戻す。")]
    [SerializeField] private bool restorePlayerMoney = true;

    private float nextCheckTime;
    private float nextForceSaveTime;
    private string lastSignature;

    private bool applied;
    private bool deletedForThisRun;
    private readonly List<SavedPlayerMoney> pendingPlayerMoney = new List<SavedPlayerMoney>();
    private readonly Dictionary<ulong, SavedPlayerMoney> connectedPlayerMoney = new Dictionary<ulong, SavedPlayerMoney>();
    private NetworkManager observedNetwork;

    private void OnEnable()
    {
        PlayerNameDisplay.ServerPlayerNamed += OnServerPlayerNamed;
    }

    private void OnDisable()
    {
        PlayerNameDisplay.ServerPlayerNamed -= OnServerPlayerNamed;
        if (observedNetwork != null) observedNetwork.OnClientDisconnectCallback -= OnClientDisconnected;
        observedNetwork = null;
    }

    private void Update()
    {
        if (!IsServer) return;

        if (observedNetwork == null)
        {
            observedNetwork = NetworkManager.Singleton;
            observedNetwork.OnClientDisconnectCallback += OnClientDisconnected;
        }

        if (!applied)
        {
            TryApplyPendingLoad();
            return;
        }

        if (Time.time < nextCheckTime) return;
        nextCheckTime = Time.time + checkInterval;

        DayManager day = DayManager.Instance;
        if (day == null || !day.IsSpawned) return;

        // 負けたらセーブを消す（「負ける直前」から何度も始められないように）。
        // やり直すと IsGameOver が戻るので、そのときはまた保存を始める
        if (day.IsGameOver)
        {
            if (deleteSaveOnGameOver && !deletedForThisRun)
            {
                deletedForThisRun = true;
                lastSignature = null;
                if (SaveSystem.Exists() && SaveSystem.Delete())
                    Debug.Log("[Save] ゲームオーバーなのでセーブを消しました");
            }
            return;
        }

        deletedForThisRun = false;

        if (!autoSave) return;

        RoomiesSaveData data = Capture(day);
        if (data == null) return;

        // 中身が変わっていないときは書かない（ディスクを触る回数を減らす）
        string signature = BuildSignature(data);
        bool forced = forceSaveInterval > 0f && Time.time >= nextForceSaveTime;
        if (signature == lastSignature && !forced) return;

        if (SaveSystem.Write(data))
        {
            lastSignature = signature;
            nextForceSaveTime = Time.time + forceSaveInterval;
        }
    }

    [System.Serializable]
    private sealed class PlayerSaveSignature { public List<SavedPlayerMoney> players; }
    [System.Serializable]
    private sealed class FurnitureSaveSignature { public List<SavedFurniture> furniture; }

    private static string BuildSignature(RoomiesSaveData data) =>
        $"{data.day}/{data.time}/{data.sharedMoney}/{data.rentSurcharge}" +
        $"/{data.casinoKeysBought}/{data.casinoKeysUsed}/{data.mansionJobUsedDay}" +
        $"/{data.fridgeStocked}/{data.fridgeBroken}/{data.fridgePenaltyPending}" +
        $"/{data.sleepyMorning}" +
        $"/{string.Join(",", data.stockHoldings)}" +
        $"/{string.Join(",", data.stockPrices)}" +
        $"/{JsonUtility.ToJson(new PlayerSaveSignature { players = data.players })}" +
        $"/{JsonUtility.ToJson(new FurnitureSaveSignature { furniture = data.furniture })}";

    private void OnClientDisconnected(ulong clientId)
    {
        if (!IsServer || !applied) return;
        if (observedNetwork != null && observedNetwork.ConnectedClients.TryGetValue(clientId, out var client) &&
            TryCapturePlayer(client.PlayerObject, out var current))
            connectedPlayerMoney[clientId] = current;
        if (connectedPlayerMoney.TryGetValue(clientId, out var saved))
        {
            pendingPlayerMoney.Add(saved);
            connectedPlayerMoney.Remove(clientId);
            lastSignature = null;
        }
    }

    private static bool IsServer
    {
        get
        {
            NetworkManager nm = NetworkManager.Singleton;
            return nm != null && nm.IsListening && nm.IsServer;
        }
    }

    // ---- 続きから ----

    /// <summary>
    /// ロビーで選んだセーブを部屋へ反映する。
    /// DayManagerと口座がそろうまで毎フレーム待つ（シーンの準備が終わるのを待つだけ）。
    /// </summary>
    private void TryApplyPendingLoad()
    {
        DayManager day = DayManager.Instance;
        SharedMoneyManager money = SharedMoneyManager.Instance;
        if (day == null || !day.IsSpawned || money == null || !money.IsSpawned) return;

        // カジノの鍵の持ち主（シーンにあれば）も準備ができるまで待つ
        CasinoAccess casino = CasinoAccess.Instance;
        if (casino != null && !casino.IsSpawned) return;

        // 株の市場（シーンにあれば）も準備ができるまで待つ
        StockMarket stocks = StockMarket.Instance;
        if (stocks != null && !stocks.IsSpawned) return;
        NightFridge fridge = NightFridge.Instance;
        if (fridge != null && !fridge.IsSpawned) return;

        RoomiesSaveData data = SaveSystem.PendingLoad;
        applied = true;
        nextCheckTime = Time.time + checkInterval;
        nextForceSaveTime = Time.time + forceSaveInterval;

        if (data == null)
        {
            // 新しく始めた場合。いまの状態をそのまま1枠目として保存する
            Debug.Log("[Save] 新規で開始しました（この部屋の進行をこれから保存します）");
            return;
        }

        SaveSystem.ClearPendingLoad();

        day.ServerApplySavedState(data.day, data.time, data.remainingSeconds, data.rentSurcharge);
        day.ServerSetSleepyMorning(data.sleepyMorning);
        money.ServerRestoreBalance(data.sharedMoney);
        MansionJob.Instance?.ServerRestoreUsedDay(data.mansionJobUsedDay);
        if (casino != null) casino.ServerRestore(data.casinoKeysBought, data.casinoKeysUsed);
        if (stocks != null) stocks.ServerRestore(data.stockPrices, data.stockHoldings, data.stockCostBasis);
        if (fridge != null) fridge.ServerRestore(data.fridgeStocked, data.fridgeBroken);
        NightEventManager.Instance?.ServerRestoreFridgePenalty(data.fridgePenaltyPending);

        int spawned = 0;
        foreach (SavedFurniture saved in data.furniture)
        {
            var furniture = day.ServerSpawnFurniture(saved.catalogIndex, saved.position, saved.yaw);
            if (furniture == null) continue;
            if (saved.effectActive) furniture.ServerActivateEffect();
            spawned++;
        }

        pendingPlayerMoney.Clear();
        if (restorePlayerMoney && data.players != null) pendingPlayerMoney.AddRange(data.players);

        // すでに入っている人（ホスト自身など）にも戻す
        RestoreAlreadySpawnedPlayers();

        Debug.Log($"[Save] 続きから開始: Day{data.day} {(data.time == 1 ? "夜" : "朝")} " +
                  $"口座¥{data.sharedMoney} 家具{spawned}/{data.furniture.Count}個");
    }

    private void RestoreAlreadySpawnedPlayers()
    {
        NetworkManager nm = NetworkManager.Singleton;
        if (nm == null) return;

        foreach (var client in nm.ConnectedClientsList)
        {
            if (client.PlayerObject == null) continue;
            var display = client.PlayerObject.GetComponent<PlayerNameDisplay>();
            if (display != null) OnServerPlayerNamed(display);
        }
    }

    /// <summary>
    /// 名前が届いた人に、セーブにあった同じ名前の所持金を戻す。
    /// 1件は1回だけ使う（同じ名前が2人いても二重にはならない）。
    /// </summary>
    private void OnServerPlayerNamed(PlayerNameDisplay display)
    {
        if (!IsServer || !applied || display == null) return;

        string name = display.PlayerName;
        if (string.IsNullOrEmpty(name)) return;

        int match = FindSavedPlayer(pendingPlayerMoney, display.ServerSteamId, name);
        if (match >= 0)
        {
            SavedPlayerMoney saved = pendingPlayerMoney[match];
            int amount = Mathf.Max(0, saved.earning);
            var earning = display.GetComponent<PlayerEarning>();
            if (earning == null) return;
            pendingPlayerMoney.RemoveAt(match);

            // 所持金は「稼いだ」に数えずに戻す。結果画面の数（稼いだ・使った）もそのまま戻す
            earning.ServerRestoreSaved(amount, saved.earned, saved.spent);
            var day = DayManager.Instance;
            if (day != null)
                day.ServerSetDayStart(display.NetworkObjectId,
                    saved.dayStartDay == day.CurrentDay ? saved.dayStartEarning : earning.GetEarning());
            if (TryCapturePlayer(display.NetworkObject, out var restored))
                connectedPlayerMoney[display.OwnerClientId] = restored;
            Debug.Log($"[Save] {name} の所持金 ¥{amount} を戻しました");
            return;
        }

        var currentDay = DayManager.Instance;
        if (currentDay != null && !currentDay.ServerTryGetDayStart(display.NetworkObjectId, out _))
            currentDay.ServerSetDayStart(display.NetworkObjectId, display.GetComponent<PlayerEarning>()?.GetEarning() ?? 0);
        if (TryCapturePlayer(display.NetworkObject, out var current))
            connectedPlayerMoney[display.OwnerClientId] = current;
    }

    private static int FindSavedPlayer(List<SavedPlayerMoney> saved, ulong steamId, string name)
    {
        if (steamId != 0)
            for (int i = 0; i < saved.Count; i++)
                if (saved[i].steamId == steamId) return i;
        for (int i = 0; i < saved.Count; i++)
            if (saved[i].steamId == 0 && saved[i].name == name) return i;
        return -1;
    }

    // ---- いまの状態を集める ----

    private RoomiesSaveData Capture(DayManager day)
    {
        SharedMoneyManager money = SharedMoneyManager.Instance;
        if (money == null) return null;

        var data = new RoomiesSaveData
        {
            day = day.CurrentDay,
            time = day.IsNight ? 1 : 0,
            remainingSeconds = day.RemainingSeconds,
            sharedMoney = money.CurrentMoney,
            rentSurcharge = day.RentSurcharge,
            sleepyMorning = day.SleepyMorning,
            hostName = LocalPlayerName(),
        };

        CasinoAccess casino = CasinoAccess.Instance;
        if (casino != null && casino.IsSpawned)
        {
            data.casinoKeysBought = casino.KeysBought;
            data.casinoKeysUsed = casino.KeysUsed;
        }

        StockMarket stocks = StockMarket.Instance;
        if (stocks != null && stocks.IsSpawned) stocks.ServerCapture(data);

        data.mansionJobUsedDay = MansionJob.Instance != null ? MansionJob.Instance.UsedDayForSave : 0;
        var fridge = NightFridge.Instance;
        if (fridge != null && fridge.IsSpawned)
        {
            data.fridgeStocked = fridge.IsStocked;
            data.fridgeBroken = fridge.IsBroken;
        }
        data.fridgePenaltyPending = NightEventManager.Instance != null && NightEventManager.Instance.FridgePenaltyPending;

        foreach (NetworkFurniture furniture in FindObjectsByType<NetworkFurniture>(FindObjectsSortMode.None))
        {
            if (furniture == null || !furniture.IsSpawned) continue;
            if (furniture.CatalogIndex < 0) continue;

            data.furniture.Add(new SavedFurniture
            {
                catalogIndex = furniture.CatalogIndex,
                position = furniture.SavePosition,
                yaw = furniture.SaveYaw,
                effectActive = furniture.EffectActive,
            });
        }

        data.players.AddRange(pendingPlayerMoney);
        NetworkManager nm = NetworkManager.Singleton;
        if (nm != null)
        {
            foreach (var client in nm.ConnectedClientsList)
            {
                if (!TryCapturePlayer(client.PlayerObject, out var saved)) continue;
                connectedPlayerMoney[client.ClientId] = saved;
                data.players.Add(saved);
            }
        }

        return data;
    }

    private static bool TryCapturePlayer(NetworkObject player, out SavedPlayerMoney saved)
    {
        saved = null;
        if (player == null) return false;
        var display = player.GetComponent<PlayerNameDisplay>();
        var earning = player.GetComponent<PlayerEarning>();
        if (display == null || earning == null || string.IsNullOrEmpty(display.PlayerName)) return false;
        saved = new SavedPlayerMoney { name = display.PlayerName, steamId = display.ServerSteamId, earning = earning.GetEarning(), earned = earning.RunEarned, spent = earning.RunSpent };
        var day = DayManager.Instance;
        if (day != null && day.ServerTryGetDayStart(player.NetworkObjectId, out int baseline))
        {
            saved.dayStartEarning = baseline;
            saved.dayStartDay = day.CurrentDay;
        }
        return true;
    }

    private static string LocalPlayerName()
    {
        NetworkManager nm = NetworkManager.Singleton;
        var player = nm != null && nm.LocalClient != null ? nm.LocalClient.PlayerObject : null;
        var display = player != null ? player.GetComponent<PlayerNameDisplay>() : null;
        return display != null ? display.PlayerName : "";
    }
}
