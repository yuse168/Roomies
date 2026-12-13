using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using Unity.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Town remains loaded: its money, day, furniture and UI survive the trip.</summary>
public sealed class MansionJob : HomeAppliance
{
    public static MansionJob Instance { get; private set; }
    public static bool Moving => Instance != null && (Instance.phase.Value == 1 || Instance.phase.Value == 3);
    public static bool HoldsClock => Instance != null && Instance.phase.Value != 0;
    [Tooltip("綺麗な館のシーン（コンセプト 01。Roomies/Mansion/Art/1 Build Clean が作る）")]
    [SerializeField] private string cleanScene = "MansionJob";
    [Tooltip("ボロい館のシーン（コンセプト 06 を元に 07 の良い所。Roomies/Mansion/Art/2 Build Ruined が作る）")]
    [SerializeField] private string ruinedScene = "MansionJob";
    private string mansionScene;
    private readonly NetworkVariable<MansionKind> kind = new(MansionKind.Clean);
    public MansionKind Kind => kind.Value;
    public int UsedDay => usedDay.Value;
    public int UsedDayForSave => Working ? previousUsedDay : usedDay.Value;
    public void ServerRestoreUsedDay(int day) { if (IsServer) usedDay.Value = day; }
    [SerializeField] private Transform returnAnchor;
    [SerializeField, Min(0.1f)] private float pollSeconds = .25f;
    [SerializeField, Min(0.5f)] private float returnArrivalDistance = 5;
    [SerializeField, Min(1)] private float resultDisplaySeconds = 8;
    [Tooltip("帰宅できない人がいるとき、館を解除するまで待つ秒数")]
    [SerializeField, Min(1)] private float returnTimeoutSeconds = 30;
    private readonly NetworkVariable<FixedString512Bytes> result = new(default);
    private readonly NetworkVariable<double> resultUntil = new(0);
    private readonly NetworkVariable<byte> phase = new(0); // idle/loading/working/returning
    private readonly NetworkVariable<int> readyCount = new(0);
    private readonly NetworkVariable<int> totalCount = new(0);
    private readonly NetworkVariable<int> usedDay = new(-1);
    private readonly NetworkVariable<double> deadline = new(0);
    private readonly NetworkVariable<int> loadedValue = new(0);
    private readonly NetworkVariable<int> lostValue = new(0);
    private readonly HashSet<ulong> ready = new();
    private readonly Dictionary<ulong, Vector3> returnPositions = new();
    // 出発したときの向き。帰ったときに同じ向きで立たせる（前は 0 度＝町の壁の方を向いて着いていた。2026/12/14）
    private readonly Dictionary<ulong, float> returnYaws = new();
    private int voteDay = -1;
    private int previousUsedDay = -1;
    private int trashValue;
    private float nextPoll;
    private bool unloading;
    private MansionJobMap map;
    public bool Working => phase.Value == 2;
    public bool Available => DayManager.Instance != null && !DayManager.Instance.IsGameOver &&
        !DayManager.Instance.IsNight && usedDay.Value != DayManager.Instance.CurrentDay &&
        MansionJobRules.IsAvailable(DayManager.Instance.CurrentDay, GameBalance.Current.mansionJobIntervalDays);
    private string KindLabel => kind.Value == MansionKind.Ruined ? "汚い館" : "綺麗な館";
    public string Status => phase.Value == 0 && NetworkManager != null && NetworkManager.ServerTime.Time < resultUntil.Value ? result.Value.ToString() : phase.Value == 0 ? (Available ? $"片付けバイト {readyCount.Value}/{totalCount.Value}（{KindLabel}）" : "片付けバイト：本日の受付終了／依頼待ち") :
        phase.Value == 1 ? "片付けバイト：館を準備中…" : phase.Value == 3 ? "片付けバイト：帰宅中…" :
        $"片付けバイト（{KindLabel}） 残り {Mathf.Max(0, Mathf.CeilToInt((float)(deadline.Value - NetworkManager.ServerTime.Time)))}秒\n帰る {readyCount.Value}/{totalCount.Value}  積荷 ¥{loadedValue.Value:N0}  損傷 ¥{lostValue.Value:N0}";
    // 画面の表示（MansionJobUI）用
    public byte Phase => phase.Value;
    public bool IsRuined => kind.Value == MansionKind.Ruined;
    public string KindName => KindLabel;
    public int LoadedValue => loadedValue.Value;
    public int LostValue => lostValue.Value;
    public int ReadyCount => readyCount.Value;
    public int TotalCount => totalCount.Value;
    public float SecondsLeft => NetworkManager == null ? 0f : Mathf.Max(0f, (float)(deadline.Value - NetworkManager.ServerTime.Time));
    public float SecondsTotal => Mathf.Max(10, GameBalance.Current.mansionJobSeconds);
    public bool ShowingResult => phase.Value == 0 && NetworkManager != null && NetworkManager.ServerTime.Time < resultUntil.Value;
    public string ResultText => result.Value.ToString();
    public override string Label => "片付けバイトに参加／取り消し";
    public override bool CanInteract() => IsSpawned && phase.Value == 0 && Available;
    public override void Interact() => VoteRpc(false);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Instance = null;
    public override void OnNetworkSpawn()
    {
        Instance = this;
        if (!IsServer) return;
        usedDay.Value = SaveSystem.PendingLoad != null ? SaveSystem.PendingLoad.mansionJobUsedDay : -1;
        NetworkManager.SceneManager.OnSceneEvent += SceneChanged;
        NetworkManager.OnClientDisconnectCallback += Disconnected;
    }
    public override void OnNetworkDespawn()
    {
        if (IsServer && NetworkManager != null)
        {
            NetworkManager.SceneManager.OnSceneEvent -= SceneChanged;
            NetworkManager.OnClientDisconnectCallback -= Disconnected;
        }
        StopAllCoroutines();
        if (Instance == this) Instance = null;
    }
    private void Disconnected(ulong id) { ready.Remove(id); returnPositions.Remove(id); returnYaws.Remove(id); }
    private bool NearEntrance(ulong sender) =>
        ServerIsNear(sender) || (MansionOffice.Instance != null && MansionOffice.Instance.NearCounter(sender));

    public void VoteReturn() => VoteRpc(true);
    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void VoteRpc(bool returning, RpcParams rpc = default)
    {
        ulong sender = rpc.Receive.SenderClientId;
        if (!NetworkManager.ConnectedClients.ContainsKey(sender)) return;
        if (returning ? !Working || map == null || !map.NearExit(sender) : !CanInteract() || !NearEntrance(sender)) return;
        if (!returning)
            foreach (var obj in NetworkManager.SpawnManager.SpawnedObjectsList)
            {
                var furniture = obj.GetComponent<NetworkFurniture>();
                if (furniture == null || !furniture.IsHeldBy(sender)) continue;
                DayManager.Instance.ServerSendAnnounceTo(sender, "家具を置いてから参加", "家具は町に置いて出発します。", NightEventManager.StyleInfo);
                return;
            }
        if (!ready.Add(sender)) ready.Remove(sender);
        RefreshVotes();
    }
    private void RefreshVotes()
    {
        ready.RemoveWhere(id => !NetworkManager.ConnectedClients.ContainsKey(id));
        readyCount.Value = ready.Count;
        totalCount.Value = NetworkManager.ConnectedClientsIds.Count;
    }
    private void Update()
    {
        if (!IsSpawned || !IsServer || Time.unscaledTime < nextPoll) return;
        nextPoll = Time.unscaledTime + pollSeconds;
        RefreshVotes();
        if (phase.Value == 0)
        {
            int day = DayManager.Instance != null ? DayManager.Instance.CurrentDay : -1;
            if (usedDay.Value > day) usedDay.Value = -1; // new run after game over
            var kinds = GameBalance.Current.mansionJobKinds;
            int index = Mathf.Max(0, day / Mathf.Max(1, GameBalance.Current.mansionJobIntervalDays) - 1);
            kind.Value = kinds != null && kinds.Length > 0 ? kinds[index % kinds.Length] : MansionKind.Clean;
            if (voteDay != day || !Available) { ready.Clear(); voteDay = day; RefreshVotes(); }
            if (Available && MansionJobRules.AllReady(NetworkManager.ConnectedClientsIds, ready)) Begin();
        }
        else if (Working)
        {
            Tally();
            if (NetworkManager.ServerTime.Time >= deadline.Value || MansionJobRules.AllReady(NetworkManager.ConnectedClientsIds, ready)) Finish();
        }
    }
    private void Begin()
    {
        if (SharedMoneyManager.Instance == null || !NetworkManager.NetworkConfig.EnableSceneManagement)
        { ready.Clear(); RefreshVotes(); return; }
        mansionScene = kind.Value == MansionKind.Ruined ? ruinedScene : cleanScene;
        if (SceneManager.GetSceneByName(mansionScene).isLoaded)
        {
            ready.Clear(); RefreshVotes();
            Announce("館が開いたままです", "Play Mode に入る前に館のシーンを閉じ、GameRoom と GameRoomUI で開始してください。", NightEventManager.StyleInfo);
            return;
        }
        var status = NetworkManager.SceneManager.LoadScene(mansionScene, LoadSceneMode.Additive);
        if (status != SceneEventProgressStatus.Started)
        {
            ready.Clear(); RefreshVotes();
            Announce("館を開けません", $"配置メニューと Build Settings を確認してください ({status})", NightEventManager.StyleInfo);
            return;
        }
        phase.Value = 1;
        ready.Clear(); returnPositions.Clear(); returnYaws.Clear(); trashValue = 0; loadedValue.Value = 0; lostValue.Value = 0;
        foreach (var client in NetworkManager.ConnectedClientsList)
            if (client.PlayerObject != null)
            {
                returnPositions[client.ClientId] = client.PlayerObject.transform.position;
                returnYaws[client.ClientId] = client.PlayerObject.transform.eulerAngles.y;
            }
    }
    private void SceneChanged(SceneEvent e)
    {
        if (e.SceneEventType == SceneEventType.LoadEventCompleted && e.SceneName == mansionScene && phase.Value == 1)
        {
            map = FindAnyObjectByType<MansionJobMap>();
            if (e.ClientsThatTimedOut != null && e.ClientsThatTimedOut.Count > 0)
            {
                Announce("館への移動を中止", "読み込みが完了しなかった人がいるため、町へ戻ります。", NightEventManager.StyleInfo);
                phase.Value = 3; StartCoroutine(ReturnHome()); return;
            }
            if (map == null) { phase.Value = 3; StartCoroutine(ReturnHome()); return; }
            previousUsedDay = usedDay.Value;
            usedDay.Value = DayManager.Instance.CurrentDay;
            deadline.Value = NetworkManager.ServerTime.Time + Mathf.Max(10, GameBalance.Current.mansionJobSeconds);
            phase.Value = 2;
            ReleaseCarriedItems();
            foreach (var client in NetworkManager.ConnectedClientsList) MoveToMansion(client.ClientId);
            Announce($"{KindLabel}に到着", "お宝はトラックの荷台へ。ゴミはゴミ捨て場へ。\n全員が帰りのベルを鳴らすか、時間が来ると町へ帰ります。", NightEventManager.StyleInfo);
        }
        else if (e.SceneEventType == SceneEventType.SynchronizeComplete && Working) MoveToMansion(e.ClientId);
        else if (e.SceneEventType == SceneEventType.UnloadEventCompleted && e.SceneName == mansionScene)
        {
            ServerReleaseMansion();
            resultUntil.Value = NetworkManager.ServerTime.Time + resultDisplaySeconds;
        }
    }
    private void MoveToMansion(ulong id)
    {
        if (map == null || !NetworkManager.ConnectedClients.TryGetValue(id, out var c) || c.PlayerObject == null) return;
        if (!returnPositions.ContainsKey(id)) returnPositions[id] = returnAnchor != null ? returnAnchor.position : transform.position + Vector3.right * 2;
        c.PlayerObject.GetComponent<PlayerInteract>()?.HeldObject?.ServerRelease();
        c.PlayerObject.GetComponent<PlayerSpawnSync>()?.ServerTeleport(map.Entry.position + Vector3.right * (id % 4), map.Entry.eulerAngles.y);
    }
    private void Tally()
    {
        int value = trashValue, loss = 0;
        foreach (var item in map.Items)
        {
            if (item == null) continue;
            loss = MansionJobRules.AddValue(loss, MansionJobRules.LostValue(item.StartValue, item.CurrentValue));
            if (item.IsSpawned && !item.IsBroken && !item.GetComponent<CarryableObject>().IsHeld && map.InTruck(item.transform.position))
                value = MansionJobRules.AddValue(value, item.CurrentValue);
        }
        loadedValue.Value = value; lostValue.Value = loss;
    }
    public void ServerDispose(DeliveryItem item)
    {
        if (!IsServer || !Working || item == null || !map.IsTrash(item) || !item.IsSpawned || item.GetComponent<CarryableObject>().IsHeld) return;
        trashValue = MansionJobRules.AddValue(trashValue, GameBalance.Current.mansionTrashReward);
        item.ServerRemove();
    }
    private void Finish()
    {
        Tally();
        var money = SharedMoneyManager.Instance;
        if (money == null) return;
        int payout = Mathf.Min(loadedValue.Value, int.MaxValue - money.CurrentMoney);
        if (payout > 0 && !money.TryAdd(payout, SharedMoneyReason.DeliveryReward, "怪しい館の片付けバイト")) return;
        phase.Value = 3; ready.Clear(); RefreshVotes();
        result.Value = new FixedString512Bytes($"片付けバイト 結果\n運んだ額 ¥{payout:N0}（ゴミ含む）／割った額 ¥{lostValue.Value:N0}");
        Announce("片付けバイト 結果", $"運んだ額 ¥{payout:N0}（ゴミ含む）／割った額 ¥{lostValue.Value:N0}", NightEventManager.StyleInfo);
        StartCoroutine(ReturnHome());
    }
    private void ReleaseCarriedItems()
    {
        foreach (var obj in NetworkManager.SpawnManager.SpawnedObjectsList)
        {
            var carry = obj.GetComponent<CarryableObject>();
            if (carry != null && carry.IsHeld) carry.ServerRelease();
            var furniture = obj.GetComponent<NetworkFurniture>();
            if (furniture != null && furniture.IsHeld) furniture.ServerRelease();
        }
    }
    private void SendEveryoneHome()
    {
        ReleaseCarriedItems();
        foreach (var c in NetworkManager.ConnectedClientsList)
        {
            if (c.PlayerObject == null) continue;
            c.PlayerObject.GetComponent<PlayerInteract>()?.HeldObject?.ServerRelease();
            Vector3 p = returnPositions.TryGetValue(c.ClientId, out var saved) ? saved : returnAnchor != null ? returnAnchor.position : transform.position + Vector3.right * 2;
            float yaw = returnYaws.TryGetValue(c.ClientId, out var savedYaw) ? savedYaw : returnAnchor != null ? returnAnchor.eulerAngles.y : transform.eulerAngles.y;
            c.PlayerObject.GetComponent<PlayerSpawnSync>()?.ServerTeleport(p, yaw);
        }
    }
    private bool EveryoneArrived()
    {
        foreach (var c in NetworkManager.ConnectedClientsList)
            if (c.PlayerObject != null && returnPositions.TryGetValue(c.ClientId, out var destination) &&
                (c.PlayerObject.transform.position - destination).sqrMagnitude > returnArrivalDistance * returnArrivalDistance) return false;
        return true;
    }
    private void ServerReleaseMansion()
    {
        phase.Value = 0; unloading = false; map = null; ready.Clear(); RefreshVotes();
    }
    private IEnumerator ReturnHome()
    {
        SendEveryoneHome();
        // Wait for owner-authoritative transforms to reach town before removing the floor.
        yield return new WaitForSecondsRealtime(1);
        float waited = 0;
        while (phase.Value == 3)
        {
            // 帰れない人がいても待ち続けない：時間が来たら未到着の人も家へ送り直し、館を解除する
            bool timedOut = waited >= returnTimeoutSeconds;
            if (!unloading && (timedOut || EveryoneArrived()))
            {
                if (timedOut)
                {
                    Announce("全員で帰宅", "戻れない人がいたため、全員を家に戻しました。", NightEventManager.StyleInfo);
                    SendEveryoneHome();
                    yield return new WaitForSecondsRealtime(1);
                    if (phase.Value != 3) yield break;
                }
                var scene = SceneManager.GetSceneByName(mansionScene);
                if (!scene.IsValid() || !scene.isLoaded) { ServerReleaseMansion(); yield break; }
                unloading = NetworkManager.SceneManager.UnloadScene(scene) == SceneEventProgressStatus.Started;
            }
            // 読み込み解除が始まらない・終わらないときも、館の状態だけは解除して操作と時計を戻す
            if (timedOut) { if (phase.Value == 3) ServerReleaseMansion(); yield break; }
            yield return new WaitForSecondsRealtime(pollSeconds);
            waited += pollSeconds;
        }
    }
}
