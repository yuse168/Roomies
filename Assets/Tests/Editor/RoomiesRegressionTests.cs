using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// The game uses Assembly-CSharp. Reflection keeps tests isolated without moving
// existing scripts into a new runtime assembly or changing their serialized types.
public class RoomiesRegressionTests
{
    private readonly List<GameObject> objects = new();
    private NetworkManager network;
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    private static Type GameType(string name) => Type.GetType(name + ", Assembly-CSharp", true);
    private static object Field(object target, string name) => target.GetType().GetField(name, Private).GetValue(target);
    private static void SetField(object target, string name, object value) => target.GetType().GetField(name, Private).SetValue(target, value);
    private static object Call(object target, string name, params object[] args) =>
        target.GetType().GetMethod(name, Private | BindingFlags.Public).Invoke(target, args);
    private static T Value<T>(object target, string name) => ((NetworkVariable<T>)Field(target, name)).Value;
    private static void SetValue<T>(object target, string name, T value) => ((NetworkVariable<T>)Field(target, name)).Value = value;

    [TestCase(-120, "-¥120")]
    [TestCase(0, "¥0")]
    [TestCase(750, "¥750")]
    public void DayResultPutsSignBeforeCurrency(int value, string expected)
    {
        var format = GameType("DayResultUI").GetMethod("FormatAmount", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.That(format.Invoke(null, new object[] { value }), Is.EqualTo(expected));
    }

    private GameObject NewObject(string name)
    {
        var go = new GameObject("RoomiesTest_" + name);
        objects.Add(go);
        return go;
    }

    private NetworkBehaviour Spawn(string type)
    {
        var go = NewObject(type);
        var no = go.AddComponent<NetworkObject>();
        var behaviour = (NetworkBehaviour)go.AddComponent(GameType(type));
        behaviour.enabled = false; // No runtime UI / random events in these focused tests.
        Wake(go);
        RegisterInstance(behaviour);
        no.Spawn();
        return behaviour;
    }

    [Test]
    public void SaveCapturePreservesPlayersWhoHaveNotRejoined()
    {
        var day = Spawn("DayManager");
        Spawn("SharedMoneyManager");
        var manager = NewObject("SaveManager").AddComponent(GameType("RunSaveManager"));
        var pending = (IList)Field(manager, "pendingPlayerMoney");
        object saved = Activator.CreateInstance(GameType("SavedPlayerMoney"));
        saved.GetType().GetField("name").SetValue(saved, "absent");
        saved.GetType().GetField("earning").SetValue(saved, 1234);
        pending.Add(saved);

        object data = Call(manager, "Capture", day);
        var players = (IList)data.GetType().GetField("players").GetValue(data);
        Assert.That(players.Count, Is.EqualTo(1));
        Assert.That(players[0].GetType().GetField("earning").GetValue(players[0]), Is.EqualTo(1234));
        Assert.That(pending.Count, Is.EqualTo(1), "Capturing must not consume the pending record.");
    }

    [Test]
    public void DisconnectMovesCachedPlayerToPendingRecords()
    {
        var manager = NewObject("SaveManager").AddComponent(GameType("RunSaveManager"));
        SetField(manager, "applied", true);
        var cache = (IDictionary)Field(manager, "connectedPlayerMoney");
        object saved = Activator.CreateInstance(GameType("SavedPlayerMoney"));
        saved.GetType().GetField("name").SetValue(saved, "departed");
        cache.Add((ulong)123, saved);
        Call(manager, "OnClientDisconnected", (ulong)123);
        Assert.That(cache.Count, Is.Zero);
        Assert.That(((IList)Field(manager, "pendingPlayerMoney")).Count, Is.EqualTo(1));
    }

    [Test]
    public void DisconnectingSleeperReleasesBed()
    {
        var bed = Spawn("Bed");
        SetValue(bed, "sleeper", 123UL);
        Call(bed, "OnClientDisconnected", 456UL);
        Assert.That(Value<ulong>(bed, "sleeper"), Is.EqualTo(123UL));
        Call(bed, "OnClientDisconnected", 123UL);
        Assert.That(Value<ulong>(bed, "sleeper"), Is.EqualTo(ulong.MaxValue));
    }

    [Test]
    public void SavedFurnitureRestoresEachEffectState()
    {
        Spawn("SharedMoneyManager");
        var day = Spawn("DayManager");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Prefabs/NetworkFurniture.prefab");
        var template = EditModeTemplate(prefab);
        network.AddNetworkPrefab(template);
        SetField(day, "networkFurniturePrefab", template);
        var data = Activator.CreateInstance(GameType("RoomiesSaveData"));
        var list = (IList)data.GetType().GetField("furniture").GetValue(data);
        for (int i = 0; i < 2; i++)
        {
            var item = Activator.CreateInstance(GameType("SavedFurniture"));
            item.GetType().GetField("catalogIndex").SetValue(item, 0);
            item.GetType().GetField("position").SetValue(item, new Vector3(i * 3, 0, 0));
            item.GetType().GetField("effectActive").SetValue(item, i == 0);
            list.Add(item);
        }
        GameType("SaveSystem").GetMethod("SetPendingLoad").Invoke(null, new[] { data });
        var manager = NewObject("SaveManager").AddComponent(GameType("RunSaveManager"));
        Call(manager, "TryApplyPendingLoad");
        var furniture = Spawned(Object.FindObjectsByType(GameType("NetworkFurniture")));
        foreach (var f in furniture) objects.Add(f.transform.root.gameObject);
        Assert.That(furniture.Length, Is.EqualTo(2));
        int active = 0;
        foreach (var f in furniture) if (Value<bool>(f, "effectActive")) active++;
        Assert.That(active, Is.EqualTo(1));
    }

    [Test]
    public void FurnitureMovementAndRotationChangeSaveSignature()
    {
        var data = Activator.CreateInstance(GameType("RoomiesSaveData"));
        var furniture = Activator.CreateInstance(GameType("SavedFurniture"));
        ((IList)data.GetType().GetField("furniture").GetValue(data)).Add(furniture);
        var signature = GameType("RunSaveManager").GetMethod("BuildSignature", BindingFlags.Static | BindingFlags.NonPublic);
        string initial = (string)signature.Invoke(null, new[] { data });
        furniture.GetType().GetField("position").SetValue(furniture, Vector3.right);
        string moved = (string)signature.Invoke(null, new[] { data });
        furniture.GetType().GetField("yaw").SetValue(furniture, 45f);
        string rotated = (string)signature.Invoke(null, new[] { data });
        Assert.That(moved, Is.Not.EqualTo(initial));
        Assert.That(rotated, Is.Not.EqualTo(moved));
    }

    [Test]
    public void StockPriceChangeTriggersSaveSignature()
    {
        var data = Activator.CreateInstance(GameType("RoomiesSaveData"));
        var prices = data.GetType().GetField("stockPrices");
        prices.SetValue(data, new[] { 100 });
        var signature = GameType("RunSaveManager").GetMethod("BuildSignature", BindingFlags.Static | BindingFlags.NonPublic);
        string initial = (string)signature.Invoke(null, new[] { data });
        prices.SetValue(data, new[] { 101 });
        Assert.That(signature.Invoke(null, new[] { data }), Is.Not.EqualTo(initial));
    }

    [Test]
    public void MansionSaveUsesPreviousDayUntilJobFinishes()
    {
        var go = NewObject("MansionJob");
        go.AddComponent<NetworkObject>();
        var job = go.AddComponent(GameType("MansionJob"));
        SetField(job, "previousUsedDay", 3);
        SetValue(job, "usedDay", 6);
        SetValue(job, "phase", (byte)2);
        var property = job.GetType().GetProperty("UsedDayForSave");
        Assert.That(property.GetValue(job), Is.EqualTo(3));
        SetValue(job, "phase", (byte)3);
        Assert.That(property.GetValue(job), Is.EqualTo(6));
    }

    [Test]
    public void MansionReturnSendsEveryoneHomeAndReleasesAfterTimeout()
    {
        var job = Spawn("MansionJob");
        var player = NewObject("StuckPlayer");
        var playerNo = player.AddComponent<NetworkObject>();
        var sync = (NetworkBehaviour)player.AddComponent(GameType("PlayerSpawnSync")); sync.enabled = false;
        playerNo.SpawnAsPlayerObject(network.LocalClientId);
        Vector3 home = new Vector3(5, 0, 5), stuck = new Vector3(500, 0, 500);
        ((IDictionary)Field(job, "returnPositions"))[network.LocalClientId] = home;
        SetField(job, "mansionScene", "RoomiesTest_NoMansion");
        SetValue(job, "phase", (byte)3);
        int polls = Mathf.CeilToInt((float)Field(job, "returnTimeoutSeconds") / (float)Field(job, "pollSeconds"));
        var routine = (IEnumerator)Call(job, "ReturnHome");
        int steps = 0; bool sentHomeAfterTimeout = false;
        while (true)
        {
            player.transform.position = stuck; // この人の位置は町に届かない
            if (!routine.MoveNext()) break;
            if (++steps <= polls) Assert.That(Value<byte>(job, "phase"), Is.EqualTo((byte)3), "時間前に館を解除しない");
            else if (player.transform.position == home) sentHomeAfterTimeout = true;
            Assert.That(steps, Is.LessThan(polls + 10), "帰宅待ちが終わらない");
        }
        Assert.That(sentHomeAfterTimeout, Is.True);
        Assert.That(Value<byte>(job, "phase"), Is.Zero);
        Assert.That(job.GetType().GetProperty("Moving").GetValue(null), Is.EqualTo(false));
    }

    [Test]
    public void BlackjackRefundsAndFreesTableWhenPlayerLeavesOrDisconnects()
    {
        var money = Spawn("SharedMoneyManager");
        SetValue(money, "sharedMoney", 500);
        var playerGo = NewObject("BlackjackPlayer");
        var playerNo = playerGo.AddComponent<NetworkObject>();
        var earning = playerGo.AddComponent(GameType("PlayerEarning"));
        Wake(playerGo); playerNo.SpawnAsPlayerObject(network.LocalClientId);
        LogAssert.ignoreFailingMessages = true; // 画面の割り当てが無い警告（この確認では画面を使わない）
        var table = Spawn("BlackjackTable");
        LogAssert.ignoreFailingMessages = false;

        void StartTurn(ulong owner)
        {
            SetValue(table, "phase", 1); // PlayerTurn
            SetValue(table, "roundOwnerClientId", owner);
            SetValue(table, "roundPlayerObjectId", playerNo.NetworkObjectId);
            SetValue(table, "activeBet", 100);
        }

        // 退席：台のそばにいる間はそのまま、離れたら賭け金を返して空ける
        StartTurn(network.LocalClientId);
        playerGo.transform.position = table.transform.position + Vector3.right;
        Call(table, "Update");
        Assert.That(Value<int>(table, "phase"), Is.EqualTo(1));
        playerGo.transform.position = table.transform.position + Vector3.right * 20;
        SetField(table, "nextLeaveCheck", 0f);
        Call(table, "Update");
        Assert.That(Value<int>(table, "phase"), Is.Zero, "台が空く");
        Assert.That(Value<ulong>(table, "roundOwnerClientId"), Is.EqualTo(ulong.MaxValue));
        Assert.That(Value<int>(money, "sharedMoney"), Is.EqualTo(600));
        Assert.That(Call(earning, "GetEarning"), Is.EqualTo(100));

        // 切断：ほかの人の切断では何もしない。本人の切断で返して空ける
        StartTurn(77UL);
        Call(table, "OnClientDisconnected", 78UL);
        Assert.That(Value<int>(table, "phase"), Is.EqualTo(1));
        Call(table, "OnClientDisconnected", 77UL);
        Assert.That(Value<int>(table, "phase"), Is.Zero);
        Assert.That(Value<int>(money, "sharedMoney"), Is.EqualTo(700));
    }

    [Test]
    public void RejoinedPlayerKeepsTodayEarningBaseline()
    {
        var day = Spawn("DayManager");
        SetValue(day, "currentDay", 2);
        var go = NewObject("ReturningPlayer");
        var no = go.AddComponent<NetworkObject>();
        var earning = go.AddComponent(GameType("PlayerEarning"));
        var display = go.AddComponent(GameType("PlayerNameDisplay"));
        Wake(go); no.Spawn();
        string name = (string)display.GetType().GetProperty("PlayerName").GetValue(display);
        var saved = Activator.CreateInstance(GameType("SavedPlayerMoney"));
        saved.GetType().GetField("name").SetValue(saved, name);
        saved.GetType().GetField("earning").SetValue(saved, 150);
        saved.GetType().GetField("dayStartEarning").SetValue(saved, 100);
        saved.GetType().GetField("dayStartDay").SetValue(saved, 2);
        var manager = NewObject("SaveManager").AddComponent(GameType("RunSaveManager"));
        SetField(manager, "applied", true);
        ((IList)Field(manager, "pendingPlayerMoney")).Add(saved);
        Call(manager, "OnServerPlayerNamed", display);
        object[] args = { 0 };
        string result = (string)Call(day, "BuildResultData", args);
        Assert.That(result, Does.Contain("|50"));
        Assert.That(Call(earning, "GetEarning"), Is.EqualTo(150));
    }

    [Test]
    public void GameOverResultWaitsForUiToBecomeAvailable()
    {
        var day = Spawn("DayManager");
        Call(day, "RememberGameOver", 500, 3, "A", 100, "B", 50);
        Call(day, "ShowPendingGameOver");
        Assert.That(Field(day, "gameOverDisplayPending"), Is.EqualTo(true));
        var screenGo = NewObject("GameOverScreen");
        var screen = screenGo.AddComponent(GameType("GameOverScreen"));
        Wake(screenGo);
        try
        {
            var root = NewObject("GameOverRoot"); root.SetActive(false);
            SetField(screen, "root", root);
            Call(day, "ShowPendingGameOver");
            Assert.That(root.activeSelf, Is.True);
            Assert.That(Field(day, "gameOverDisplayPending"), Is.EqualTo(false));
        }
        finally
        {
            GameType("GameOverScreen").GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, null);
        }
    }

    [Test]
    public void UnrelatedSceneLoadDoesNotResetOpenPauseMenu()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        Assert.That(scene.name, Is.Not.EqualTo("GameRoomUI"));
        var type = GameType("EscMenuUI");
        var property = type.GetProperty("IsOpen");
        property.SetValue(null, true);
        try
        {
            type.GetMethod("HandleSceneLoaded", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { scene, UnityEngine.SceneManagement.LoadSceneMode.Additive });
            Assert.That(property.GetValue(null), Is.EqualTo(true));
        }
        finally { property.SetValue(null, false); }
    }

    [Test]
    public void ClosingPauseKeepsCursorForOpenComic()
    {
        var comic = GameType("IntroComicUI").GetProperty("IsOpen");
        var wantsCursor = GameType("EscMenuUI").GetMethod("WantsCursor", BindingFlags.Static | BindingFlags.NonPublic);
        comic.SetValue(null, true);
        try { Assert.That(wantsCursor.Invoke(null, new object[] { false }), Is.EqualTo(true)); }
        finally { comic.SetValue(null, false); }
    }

    [Test]
    public void ComicAdvanceIsBlockedWhilePauseIsOpen()
    {
        var pause = GameType("EscMenuUI").GetProperty("IsOpen");
        var blocked = GameType("IntroComicUI").GetProperty("AdvanceBlocked", BindingFlags.Static | BindingFlags.NonPublic);
        try
        {
            pause.SetValue(null, true);
            Assert.That(blocked.GetValue(null), Is.EqualTo(true));
            pause.SetValue(null, false);
            Assert.That(blocked.GetValue(null), Is.EqualTo(false));
        }
        finally { pause.SetValue(null, false); }
    }

    [Test]
    public void SavedPlayersMatchSteamIdBeforeNameAndKeepLegacyFallback()
    {
        var data = Activator.CreateInstance(GameType("RoomiesSaveData"));
        var players = (IList)data.GetType().GetField("players").GetValue(data);
        foreach (ulong id in new[] { 111UL, 222UL, 0UL })
        {
            var player = Activator.CreateInstance(GameType("SavedPlayerMoney"));
            player.GetType().GetField("name").SetValue(player, "same");
            player.GetType().GetField("steamId").SetValue(player, id);
            players.Add(player);
        }
        string json = JsonUtility.ToJson(data);
        data = JsonUtility.FromJson(json, GameType("RoomiesSaveData"));
        players = (IList)data.GetType().GetField("players").GetValue(data);
        var find = GameType("RunSaveManager").GetMethod("FindSavedPlayer", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.That(find.Invoke(null, new object[] { players, 222UL, "renamed" }), Is.EqualTo(1));
        Assert.That(find.Invoke(null, new object[] { players, 111UL, "same" }), Is.EqualTo(0));
        Assert.That(find.Invoke(null, new object[] { players, 333UL, "same" }), Is.EqualTo(2));
        Assert.That(find.Invoke(null, new object[] { players, 333UL, "other" }), Is.EqualTo(-1));
    }

    [Test]
    public void HammerCannotHitThroughWall()
    {
        var attacker = NewObject("Attacker");
        var victim = NewObject("Victim");
        Vector3 start = new Vector3(1000, 5, 1000), end = start + Vector3.forward * 2;
        attacker.transform.position = start; victim.transform.position = end;
        var sight = GameType("PlayHammer").GetMethod("HasLineOfSight", BindingFlags.Static | BindingFlags.NonPublic);
        var args = new object[] { start, end, attacker.transform, victim.transform };
        Physics.SyncTransforms();
        Assert.That(sight.Invoke(null, args), Is.EqualTo(true));
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); objects.Add(wall);
        wall.transform.position = start + Vector3.forward;
        Physics.SyncTransforms();
        Assert.That(sight.Invoke(null, args), Is.EqualTo(false));
    }

    [Test]
    public void SleepPenaltyUsesSharedStateOnlyDuringMorning()
    {
        var day = Spawn("DayManager");
        var shouldApply = GameType("NightEventManager").GetMethod("ShouldApplySleepPenalty", BindingFlags.Static | BindingFlags.NonPublic);
        Call(day, "ServerSetSleepyMorning", true);
        SetValue(day, "currentTime", 1);
        Assert.That(shouldApply.Invoke(null, new object[] { day }), Is.EqualTo(false));
        SetValue(day, "currentTime", 0);
        Assert.That(shouldApply.Invoke(null, new object[] { day }), Is.EqualTo(true));
        Call(day, "ServerSetSleepyMorning", false);
        Assert.That(shouldApply.Invoke(null, new object[] { day }), Is.EqualTo(false));
    }

    [Test]
    public void CompletedCheckoutIsNotCancelledAfterBuyerIsCleared()
    {
        var type = GameType("StoreShop");
        var phase = type.GetNestedType("Phase", BindingFlags.Public | BindingFlags.NonPublic);
        var shouldCancel = type.GetMethod("ShouldCancelDisconnectedCheckout", BindingFlags.Static | BindingFlags.NonPublic);
        var idle = Enum.Parse(phase, "Idle");
        var bag = Enum.Parse(phase, "Bag");
        Assert.That(shouldCancel.Invoke(null, new[] { idle, (object)false }), Is.EqualTo(false));
        Assert.That(shouldCancel.Invoke(null, new[] { bag, (object)false }), Is.EqualTo(true));
        Assert.That(shouldCancel.Invoke(null, new[] { bag, (object)true }), Is.EqualTo(false));
    }

    [Test]
    public void TutorialTeleportResetsOriginWithoutAddingWalkDistance()
    {
        var guide = NewObject("Tutorial").AddComponent(GameType("TutorialGuide"));
        SetField(guide, "walked", 2f);
        Call(guide, "OnEnable");
        try
        {
            GameType("PlayerMovement").GetMethod("NotifyLocalTeleport").Invoke(null, new object[] { new Vector3(100, 0, 100) });
            Assert.That(Field(guide, "lastPos"), Is.EqualTo(new Vector3(100, 0, 100)));
            Assert.That(Field(guide, "walked"), Is.EqualTo(2f));
        }
        finally { Call(guide, "OnDisable"); }
    }

    [Test]
    public void SteamNameTruncationDoesNotSplitEmoji()
    {
        var truncate = GameType("PlayerNameDisplay").GetMethod("TruncateForFixedString", BindingFlags.Static | BindingFlags.NonPublic);
        // 上限は FixedString128Bytes の 125 バイト（2026/12/14 に 29 バイトから広げた。Steam の名前 32 文字が日本語でも入る）
        string fits = new string('あ', 40) + "😀x";
        Assert.That(truncate.Invoke(null, new object[] { fits }), Is.EqualTo(fits));
        string tooLong = new string('あ', 41) + "😀";
        string result = (string)truncate.Invoke(null, new object[] { tooLong });
        Assert.That(result, Is.EqualTo(new string('あ', 41)));
        Assert.That(System.Text.Encoding.UTF8.GetByteCount(result), Is.LessThanOrEqualTo(125));
        // Steam の名前の最大（32 文字）は日本語でも切らない
        string steamMax = new string('あ', 32);
        Assert.That(truncate.Invoke(null, new object[] { steamMax }), Is.EqualTo(steamMax));
    }

    [Test]
    public void SaveUsesLastPlacedPositionWhileFurnitureIsHeld()
    {
        Spawn("SharedMoneyManager");
        var day = Spawn("DayManager");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Prefabs/NetworkFurniture.prefab");
        network.AddNetworkPrefab(prefab);
        var furniture = Object.Instantiate(prefab); objects.Add(furniture);
        foreach (var nt in furniture.GetComponentsInChildren<Unity.Netcode.Components.NetworkTransform>(true)) nt.Interpolate = false;
        Wake(furniture); furniture.GetComponent<NetworkObject>().Spawn();
        var component = furniture.GetComponent(GameType("NetworkFurniture"));
        Call(component, "ServerSetIndex", 0);
        SetField(component, "lastSafePosition", new Vector3(2, 0, 3));
        SetField(component, "lastSafeYaw", 45f);
        SetValue(component, "isHeld", true);
        furniture.transform.position = new Vector3(8, 3, 9);
        furniture.transform.rotation = Quaternion.Euler(0, 90, 0);
        var manager = NewObject("SaveManager").AddComponent(GameType("RunSaveManager"));
        var data = Call(manager, "Capture", day);
        var saved = ((IList)data.GetType().GetField("furniture").GetValue(data))[0];
        Assert.That(saved.GetType().GetField("position").GetValue(saved), Is.EqualTo(new Vector3(2, 0, 3)));
        Assert.That(saved.GetType().GetField("yaw").GetValue(saved), Is.EqualTo(45f));
    }

    [Test]
    public void TimedOutPickupCanOnlyBeCancelledByItsHolder()
    {
        var carry = Spawn("CarryableObject");
        SetValue(carry, "isHeld", true);
        SetValue(carry, "holderClientId", 123UL);
        Call(carry, "ServerCancelPickup", 456UL);
        Assert.That(Value<bool>(carry, "isHeld"), Is.True);
        Call(carry, "ServerCancelPickup", 123UL);
        Assert.That(Value<bool>(carry, "isHeld"), Is.False);

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Prefabs/NetworkFurniture.prefab");
        network.AddNetworkPrefab(prefab);
        var go = Object.Instantiate(prefab); objects.Add(go);
        foreach (var nt in go.GetComponentsInChildren<Unity.Netcode.Components.NetworkTransform>(true)) nt.Interpolate = false;
        Wake(go); go.GetComponent<NetworkObject>().Spawn();
        var furniture = go.GetComponent(GameType("NetworkFurniture"));
        SetField(furniture, "lastSafePosition", new Vector3(2, 0, 3));
        SetField(furniture, "lastSafeYaw", 45f);
        SetValue(furniture, "holderClientId", 123UL);
        SetValue(furniture, "isHeld", true);
        go.transform.position = Vector3.up;
        Call(furniture, "ServerCancelPickup", 456UL);
        Assert.That(Value<bool>(furniture, "isHeld"), Is.True);
        Call(furniture, "ServerCancelPickup", 123UL);
        Assert.That(Value<bool>(furniture, "isHeld"), Is.False);
        Assert.That(go.transform.position, Is.EqualTo(new Vector3(2, 0, 3)));
    }

    [Test]
    public void BreakerStateAppliesAndRestoresBlackout()
    {
        var managerGo = NewObject("NightEventManager");
        var manager = managerGo.AddComponent(GameType("NightEventManager"));
        Wake(managerGo);
        try
        {
            var breaker = Spawn("HouseBreaker");
            Call(breaker, "OnTrippedChanged", false, true);
            Assert.That(Field(manager, "blackoutActive"), Is.EqualTo(true));
            Call(breaker, "OnTrippedChanged", true, false);
            Assert.That(Field(manager, "blackoutActive"), Is.EqualTo(false));
        }
        finally
        {
            Call(manager, "SyncBlackout", false);
            GameType("NightEventManager").GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, null);
        }
    }

    [Test]
    public void FridgeStockAndPendingPenaltySurviveSaveAndRestore()
    {
        Spawn("SharedMoneyManager");
        var day = Spawn("DayManager");
        var fridge = Spawn("NightFridge");
        var nightGo = NewObject("NightEventManager");
        var night = nightGo.AddComponent(GameType("NightEventManager"));
        Wake(nightGo);
        try
        {
            Call(fridge, "ServerRestore", true, false);
            Call(night, "ServerRestoreFridgePenalty", true);
            var manager = NewObject("SaveManager").AddComponent(GameType("RunSaveManager"));
            var data = Call(manager, "Capture", day);
            Assert.That(data.GetType().GetField("fridgeStocked").GetValue(data), Is.EqualTo(true));
            Assert.That(data.GetType().GetField("fridgePenaltyPending").GetValue(data), Is.EqualTo(true));
            Call(fridge, "ServerRestore", false, true);
            Call(night, "ServerRestoreFridgePenalty", false);
            GameType("SaveSystem").GetMethod("SetPendingLoad").Invoke(null, new[] { data });
            Call(manager, "TryApplyPendingLoad");
            Assert.That(Value<bool>(fridge, "stocked"), Is.True);
            Assert.That(Value<bool>(fridge, "broken"), Is.False);
            Assert.That(Field(night, "fridgeBroken"), Is.EqualTo(true));
        }
        finally
        {
            GameType("NightEventManager").GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, null);
        }
    }

    // EditMode では、MonoBehaviour の Awake が動かない。ゲームも NGO の部品（NetworkTransform・NetworkRigidbody）も、Awake で中身を用意するので、
    // テストで作った物には、ここで Awake を呼ぶ（Play Mode で起きることを、同じ順でなぞる）。
    private static void Wake(GameObject go)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly;
        foreach (var behaviour in go.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (behaviour == null) continue;
            MethodInfo awake = null;
            for (Type t = behaviour.GetType(); t != null && t != typeof(MonoBehaviour) && awake == null; t = t.BaseType)
                awake = t.GetMethod("Awake", flags, null, Type.EmptyTypes, null);
            if (awake != null) awake.Invoke(behaviour, null);
        }
    }

    // ゲームの管理役（SharedMoneyManager・DayManager など）は Awake で static の Instance に自分を入れる。
    // EditMode では Awake が動かないので、ここで入れる（入れないと、ほかの管理役から見つけられず、支払いなどが何も起きない）。後始末は TearDown
    private readonly List<Action> clearInstances = new();
    private void RegisterInstance(NetworkBehaviour behaviour)
    {
        const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        Type type = behaviour.GetType();
        FieldInfo field = type.GetField("Instance", flags) ?? type.GetField("<Instance>k__BackingField", flags);
        if (field == null || !field.FieldType.IsAssignableFrom(type)) return;
        var current = field.GetValue(null) as Object;
        if (current != null && current != behaviour) return;
        field.SetValue(null, behaviour);
        clearInstances.Add(() => field.SetValue(null, null));
    }

    // NGO はメッセージ型の一覧を Play Mode に入るときにしか作らず、抜けるときに空にする。
    // そのため EditMode では一覧が空で StartHost が例外になる。ここで1回だけ登録する。
    private static System.Collections.IList NetcodeMessageTypes =>
        (System.Collections.IList)typeof(NetworkManager).Assembly
            .GetType("Unity.Netcode.ILPPMessageProvider", true)
            .GetField("__network_message_types", BindingFlags.Static | BindingFlags.NonPublic)
            .GetValue(null);
    private bool registeredMessagesHere;

    [OneTimeSetUp]
    public void RegisterNetcodeMessages()
    {
        if (NetcodeMessageTypes.Count > 0) return;
        typeof(NetworkManager).Assembly
            .GetType("__GEN.INetworkMessageHelper", true)
            .GetMethod("InitializeMessages", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
            .Invoke(null, null);
        registeredMessagesHere = true;
    }

    [OneTimeTearDown]
    public void UnregisterNetcodeMessages()
    {
        // 残すとドメインリロード無しで Play Mode に入ったとき二重登録になり、ゲームの StartHost が壊れる
        if (registeredMessagesHere) NetcodeMessageTypes.Clear();
        registeredMessagesHere = false;
    }

    [SetUp]
    public void SetUp()
    {
        Assert.That(NetworkManager.Singleton, Is.Null, "Run outside an active game session.");
        var go = NewObject("Network");
        network = go.AddComponent<NetworkManager>();
        network.NetworkConfig = new NetworkConfig
        {
            NetworkTransport = go.AddComponent<RoomiesTestTransport>(),
            EnableSceneManagement = false,
            ForceSamePrefabs = false
        };
        // EditMode では NetworkManager の Awake / OnEnable が動かないので、NetworkManager.Singleton が空のまま。
        // NetworkObject.Spawn() は Singleton から NetworkManager を探すので、ここで自分で登録する（後始末は TearDown）
        network.SetSingleton();
        Assert.That(network.StartHost(), Is.True);
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        // Shutdown は残っている NetworkObject を Object.Destroy で消す（EditMode ではエラーのログになる）。先に「消さずに」Despawn しておき、下で DestroyImmediate する
        if (network != null && network.SpawnManager != null)
            foreach (var no in new List<NetworkObject>(network.SpawnManager.SpawnedObjectsList))
                if (no != null && no.IsSpawned) { no.Despawn(false); if (!objects.Contains(no.gameObject)) objects.Add(no.gameObject); }
        if (network != null) network.Shutdown();
        double deadline = EditorApplication.timeSinceStartup + 5;
        while (network != null && network.ShutdownInProgress && EditorApplication.timeSinceStartup < deadline)
            yield return null;
        foreach (var clear in clearInstances) clear();
        clearInstances.Clear();
        foreach (var go in objects)
            if (go != null) Object.DestroyImmediate(go);
        // SetUp で登録した Singleton を外す（EditMode では OnDestroy も動かないので、自分で外す。残すとゲームの起動に響く）
        typeof(NetworkManager).GetMethod("ResetSingleton", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
        var effects = GameType("FurnitureEffectManager").GetProperty("InstanceOrNull").GetValue(null) as Component;
        if (effects != null) Object.DestroyImmediate(effects.gameObject);
        objects.Clear();
    }

    // NGO は、Despawn(destroy: true) のとき Object.Destroy を呼ぶ。EditMode では Destroy が使えず、Unity がエラーのログを出す
    //（物は残るが、IsSpawned は false になる）。テストの対象ではないので、そのログが 1 回出ることを見込んでおく
    private static void ExpectEditModeDestroyLog() =>
        LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Destroy may not be called from edit mode"));

    // ゲームのコードが自分で Instantiate する物（家具・配達の箱）には、テストから Awake を呼べない。
    // NetworkTransform は補間の入れ物を Awake で作るので、EditMode ではそのまま出現させると例外になる。
    // そこで、プレハブを写して補間だけ切った「見本」を作り、ゲームにはそれを渡す（写した物も、同じネットワーク用の番号を持つ）。
    // 見本そのものは出現させない（数えるときは、出現した物だけを数える）。
    private GameObject EditModeTemplate(GameObject prefab)
    {
        var template = Object.Instantiate(prefab); objects.Add(template);
        template.name = prefab.name + " (EditMode template)";
        foreach (var nt in template.GetComponentsInChildren<Unity.Netcode.Components.NetworkTransform>(true)) nt.Interpolate = false;
        return template;
    }

    private static Component[] Spawned(Object[] found)
    {
        var list = new List<Component>();
        foreach (var o in found)
        {
            var c = (Component)o;
            var no = c.GetComponentInParent<NetworkObject>();
            if (no != null && no.IsSpawned) list.Add(c);
        }
        return list.ToArray();
    }

    private NetworkBehaviour SpawnOre(int index)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Prefabs/Mining/MiningOre_{index}.prefab");
        network.AddNetworkPrefab(prefab);
        var go = Object.Instantiate(prefab); objects.Add(go);
        // NetworkTransform は、補間の入れ物を Awake で作る。EditMode では Awake が動かないので、補間を切っておく
        // （切らないと、鉱石を持つ・置く（親を替える）ときに、空の入れ物を触って例外になる）
        foreach (var nt in go.GetComponentsInChildren<Unity.Netcode.Components.NetworkTransform>(true)) nt.Interpolate = false;
        Wake(go);
        go.GetComponent<NetworkObject>().Spawn();
        return (NetworkBehaviour)go.GetComponent(GameType("MiningOre"));
    }

    [Test]
    public void MiningSaleCreditsSharedAndIndividualExactlyOnce()
    {
        var money = Spawn("SharedMoneyManager");
        var earner = Spawn("PlayerEarning");
        var ore = SpawnOre(5);
        var carry = ore.GetComponent(GameType("CarryableObject"));
        SetValue(carry, "isHeld", true); SetValue(carry, "holderClientId", network.LocalClientId);
        ExpectEditModeDestroyLog();
        Assert.That(Call(ore, "ServerTrySell", earner), Is.True);
        Assert.That(Value<int>(money, "sharedMoney"), Is.EqualTo(220));
        Assert.That(Call(earner, "GetEarning"), Is.EqualTo(220));
        Assert.That(Call(ore, "ServerTrySell", earner), Is.False);
        Assert.That(Value<int>(money, "sharedMoney"), Is.EqualTo(220));
    }

    [Test]
    public void MiningCannotSellLooseOreOrAnotherPlayersCargo()
    {
        var money = Spawn("SharedMoneyManager"); var earner = Spawn("PlayerEarning");
        var ore = SpawnOre(6); var carry = ore.GetComponent(GameType("CarryableObject"));
        Assert.That(Call(ore, "ServerTrySell", earner), Is.False);
        SetValue(carry, "isHeld", true); SetValue(carry, "holderClientId", 55UL);
        Assert.That(Call(ore, "ServerTrySell", earner), Is.False);
        Assert.That(Value<int>(money, "sharedMoney"), Is.Zero);
        Assert.That(ore.IsSpawned, Is.True);
    }

    [Test]
    public void MiningFailedDepositKeepsOreForRetry()
    {
        var money = Spawn("SharedMoneyManager"); var earner = Spawn("PlayerEarning");
        var ore = SpawnOre(0); var carry = ore.GetComponent(GameType("CarryableObject"));
        SetValue(carry, "isHeld", true); SetValue(carry, "holderClientId", network.LocalClientId);
        SetValue(money, "sharedMoney", int.MaxValue);
        LogAssert.Expect(LogType.Error, "[Money] 入金拒否: int上限超過 amount=10 reason=MiningSale");
        Assert.That(Call(ore, "ServerTrySell", earner), Is.False);
        Assert.That(ore.IsSpawned, Is.True);
        SetValue(money, "sharedMoney", 0);
        ExpectEditModeDestroyLog();
        Assert.That(Call(ore, "ServerTrySell", earner), Is.True);
        Assert.That(Value<int>(money, "sharedMoney"), Is.EqualTo(10));
    }

    [Test]
    public void MiningForcedDropReleasesHolderAndKeepsOrePublic()
    {
        var ore = SpawnOre(7); var carry = ore.GetComponent(GameType("CarryableObject"));
        SetValue(carry, "isHeld", true); SetValue(carry, "holderClientId", network.LocalClientId);
        ore.GetComponent<Rigidbody>().isKinematic = true;
        Call(carry, "ServerRelease");
        Assert.That(Value<bool>(carry, "isHeld"), Is.False);
        Assert.That(Value<ulong>(carry, "holderClientId"), Is.EqualTo(ulong.MaxValue));
        Assert.That(ore.GetComponent<Rigidbody>().isKinematic, Is.False);
        Assert.That(ore.GetComponent<Rigidbody>().mass, Is.EqualTo(5));
        Assert.That(ore.IsSpawned, Is.True);
    }

    [Test]
    public void MiningClosureConfiscatesOnlyUndergroundHeldCargoWithoutChargingMoney()
    {
        var money = Spawn("SharedMoneyManager"); SetValue(money, "sharedMoney", 500);
        var spawnPoint = NewObject("MiningTestSpawn"); spawnPoint.AddComponent(GameType("SpawnPoint"));
        spawnPoint.transform.position = new Vector3(5,1,5);
        var player = NewObject("Miner"); var playerNo = player.AddComponent<NetworkObject>();
        var miner = (NetworkBehaviour)player.AddComponent(GameType("MiningPlayer")); miner.enabled = false;
        var spawn = (NetworkBehaviour)player.AddComponent(GameType("PlayerSpawnSync")); spawn.enabled = false;
        // Keep the test independent of scene spawning and presentation coroutines.
        playerNo.SpawnAsPlayerObject(network.LocalClientId);
        Call(miner, "ServerSetLevel", 2);
        var held = SpawnOre(5); var carry = held.GetComponent(GameType("CarryableObject"));
        SetValue(carry, "isHeld", true); SetValue(carry, "holderClientId", network.LocalClientId);
        var surface = SpawnOre(0); surface.transform.position = Vector3.up;
        var siteGo = NewObject("MineAuthority"); var no = siteGo.AddComponent<NetworkObject>();
        var site = (NetworkBehaviour)siteGo.AddComponent(GameType("MiningSite")); site.enabled = false;
        Wake(siteGo);
        site.GetType().GetField("targets").SetValue(site, Array.CreateInstance(GameType("MiningInteractable"), 0));
        site.GetType().GetField("mineLights").SetValue(site, Array.Empty<Light>());
        var exit = NewObject("Exit").transform; exit.position = new Vector3(5,1,5);
        site.GetType().GetField("surfaceReturn").SetValue(site, exit);
        no.Spawn();
        ExpectEditModeDestroyLog();      // 持っている鉱石 1 つが没収される
        Call(site, "CloseMine");
        Assert.That(held.IsSpawned, Is.False);
        Assert.That(surface.IsSpawned, Is.True);
        Assert.That(miner.GetType().GetProperty("Level").GetValue(miner), Is.Zero);
        Assert.That(player.transform.position, Is.EqualTo(exit.position));
        Assert.That(Value<int>(money, "sharedMoney"), Is.EqualTo(500));
    }

    [Test]
    public void RentCyclesContinueBeyondDayThree()
    {
        var day = Spawn("DayManager");
        int[] expected = { 3, 2, 1, 3, 2, 1, 3 };
        for (int i = 0; i < expected.Length; i++)
        {
            SetValue(day, "currentDay", i + 1);
            Assert.That(day.GetType().GetProperty("DaysUntilRent").GetValue(day), Is.EqualTo(expected[i]));
        }
    }

    [Test]
    public void RentSuccessAdvancesToDayFourAndChargesExactlyOnce()
    {
        var money = Spawn("SharedMoneyManager");
        SetValue(money, "sharedMoney", 900);
        var day = Spawn("DayManager");
        SetValue(day, "currentDay", 3);
        SetValue(day, "currentTime", 1);
        var routine = (IEnumerator)Call(day, "NightEndRoutine", 4, true);
        while (routine.MoveNext()) { } // Advance sequence boundaries without waiting on presentation time.
        Assert.That(Value<int>(money, "sharedMoney"), Is.EqualTo(400));
        Assert.That(Value<int>(day, "currentDay"), Is.EqualTo(4));
        Assert.That(Value<int>(day, "currentTime"), Is.Zero);
        Assert.That(Value<bool>(day, "isGameOver"), Is.False);
    }

    [Test]
    public void RentFailurePreservesBalanceAndEndsGame()
    {
        var money = Spawn("SharedMoneyManager");
        SetValue(money, "sharedMoney", 120);
        var day = Spawn("DayManager");
        SetValue(day, "currentDay", 3);
        SetValue(day, "currentTime", 1);
        var routine = (IEnumerator)Call(day, "NightEndRoutine", 4, true);
        while (routine.MoveNext()) { }
        Assert.That(Value<int>(money, "sharedMoney"), Is.EqualTo(120));
        Assert.That(Value<int>(day, "currentDay"), Is.EqualTo(3));
        Assert.That(Value<bool>(day, "isGameOver"), Is.True);
    }

    [Test]
    public void FurniturePurchaseRejectsDayTransitionAndGameOverWithoutCharging()
    {
        var money = Spawn("SharedMoneyManager");
        SetValue(money, "sharedMoney", 1000);
        var day = Spawn("DayManager");
        AssertPurchase(day, 0, false);
        SetValue(day, "currentTime", 1);
        SetValue(day, "isTransitioning", true);
        AssertPurchase(day, 0, false);
        SetValue(day, "isTransitioning", false);
        SetValue(day, "isGameOver", true);
        AssertPurchase(day, 0, false);
        Assert.That(Value<int>(money, "sharedMoney"), Is.EqualTo(1000));
    }

    [Test]
    public void FurniturePurchasesUseServerDeliveryOrderAndRefuseInsufficientFunds()
    {
        var money = Spawn("SharedMoneyManager");
        SetValue(money, "sharedMoney", 650);
        var day = Spawn("DayManager");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Prefabs/NetworkFurniture.prefab");
        Assert.That(prefab, Is.Not.Null);
        // ゲームは「渡された物が、ネットワーク用プレハブの一覧に入っているか」を確かめるので、見本のほうを一覧に入れる
        var template = EditModeTemplate(prefab);
        network.AddNetworkPrefab(template);
        SetField(day, "networkFurniturePrefab", template);
        var player = NewObject("Player").AddComponent<NetworkObject>();
        player.SpawnAsPlayerObject(network.LocalClientId);
        NewObject("DeliveryPoint").AddComponent(GameType("FurnitureDeliveryPoint"));
        SetValue(day, "currentTime", 1);
        AssertPurchase(day, -1, false);
        AssertPurchase(day, 0, true); // coffee maker: 300
        AssertPurchase(day, 0, true);
        AssertPurchase(day, 0, false);
        Assert.That(Value<int>(money, "sharedMoney"), Is.EqualTo(50));
        Assert.That(Field(day, "furnitureDeliveryCount"), Is.EqualTo(2));
        var furniture = Spawned(Object.FindObjectsByType(GameType("NetworkFurniture")));
        foreach (var f in furniture) objects.Add(f.transform.root.gameObject);      // 後始末
        Assert.That(furniture.Length, Is.EqualTo(2));
        Assert.That(furniture[0].transform.position,
            Is.Not.EqualTo(furniture[1].transform.position));
    }

    [Test]
    public void MissingFurniturePrefabDoesNotCharge()
    {
        var money = Spawn("SharedMoneyManager");
        SetValue(money, "sharedMoney", 1000);
        var day = Spawn("DayManager");
        var player = NewObject("Player").AddComponent<NetworkObject>();
        player.SpawnAsPlayerObject(network.LocalClientId);
        SetValue(day, "currentTime", 1);
        AssertPurchase(day, 0, false);
        Assert.That(Value<int>(money, "sharedMoney"), Is.EqualTo(1000));
    }

    private void AssertPurchase(object day, int index, bool expected)
    {
        object[] args = { network.LocalClientId, index, null };
        bool result = (bool)Call(day, "TryPurchaseFurniture", args);
        Assert.That(result, Is.EqualTo(expected), args[2] as string);
    }

    [Test]
    public void FurniturePlacementUsesFloorLayerAndKeepsSafePosition()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Prefabs/NetworkFurniture.prefab");
        network.AddNetworkPrefab(prefab);
        var furniture = Object.Instantiate(prefab); objects.Add(furniture);
        furniture.transform.position = new Vector3(0, 2, 0);
        foreach (var nt in furniture.GetComponentsInChildren<Unity.Netcode.Components.NetworkTransform>(true)) nt.Interpolate = false;
        var visual = GameObject.CreatePrimitive(PrimitiveType.Cube); visual.transform.SetParent(furniture.transform, false);
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube); objects.Add(floor);
        floor.name = "Placement floor"; floor.layer = LayerMask.NameToLayer("FurnitureSurface"); floor.transform.position = new Vector3(0,-.5f,0); floor.transform.localScale = new Vector3(8,1,8);
        var roof = GameObject.CreatePrimitive(PrimitiveType.Cube); objects.Add(roof);
        roof.name = "Roof not a placement surface"; roof.transform.position = new Vector3(0,3.5f,0); roof.transform.localScale = new Vector3(8,.2f,8);
        Wake(furniture); furniture.GetComponent<NetworkObject>().Spawn();
        Physics.SyncTransforms();
        var component = furniture.GetComponent(GameType("NetworkFurniture"));
        Call(component, "ServerPlaceOnGround");
        Assert.That(furniture.transform.position.y, Is.EqualTo(.51f).Within(.02f));
        Assert.That(furniture.activeSelf && furniture.GetComponent<NetworkObject>().IsSpawned, Is.True);
        var safe = furniture.transform.position;
        furniture.transform.position = new Vector3(30, 2, 30);
        Physics.SyncTransforms();
        Call(component, "ServerPlaceOnGround");
        Assert.That(furniture.transform.position, Is.EqualTo(safe));
        Assert.That(furniture.activeSelf && furniture.GetComponent<NetworkObject>().IsSpawned, Is.True);
    }
    [Test]
    public void DeliveryCreatesInitialBoxesOnNetworkSpawn()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Prefabs/Nomal_Box.prefab");
        Assert.That(prefab, Is.Not.Null);
        network.AddNetworkPrefab(prefab);
        var go = NewObject("Zone");
        var no = go.AddComponent<NetworkObject>();
        var zone = (NetworkBehaviour)go.AddComponent(GameType("DeliveryZone"));
        zone.enabled = false;
        SetField(zone, "normalBoxPrefab", EditModeTemplate(prefab).GetComponent<NetworkObject>());
        SetField(zone, "boxSpawnPoint", NewObject("BoxSpawn").transform);
        SetField(zone, "rarePercent", 0);
        no.Spawn();
        // 出す数は GameBalance で決まる（町に出しておく数。全体の上限は超えない）
        object balance = GameType("GameBalance").GetProperty("Current").GetValue(null);
        int loose = (int)balance.GetType().GetField("deliveryLooseBoxes").GetValue(balance);
        int max = (int)balance.GetType().GetField("deliveryMaxBoxes").GetValue(balance);
        var boxes = Spawned(Object.FindObjectsByType(GameType("DeliveryItem")));
        foreach (var box in boxes) objects.Add(box.transform.root.gameObject);      // 後始末
        Assert.That(boxes.Length, Is.EqualTo(Mathf.Min(loose, max)));
    }

    [Test]
    public void UntaggedChildCollidersRemainDeliverableUntilLastColliderLeaves()
    {
        var go = NewObject("Zone");
        var no = go.AddComponent<NetworkObject>();
        var zone = (NetworkBehaviour)go.AddComponent(GameType("DeliveryZone"));
        zone.enabled = false;
        // 箱のプレハブを割り当てていないので、出現のとき「設定されていません」のエラーが出る（この確認では箱を出さない）。そのログは無視する
        LogAssert.ignoreFailingMessages = true;
        no.Spawn();
        LogAssert.ignoreFailingMessages = false;
        var box = NewObject("Box");
        box.tag = "DeliveryBox";
        box.AddComponent<NetworkObject>().Spawn();
        var first = NewObject("ChildA");
        first.transform.SetParent(box.transform);
        var a = first.AddComponent<BoxCollider>();
        var second = NewObject("ChildB");
        second.transform.SetParent(box.transform);
        var b = second.AddComponent<BoxCollider>();
        Call(zone, "OnTriggerEnter", a);
        Call(zone, "OnTriggerEnter", b);
        Assert.That(Call(zone, "HasBox"), Is.True);
        Call(zone, "OnTriggerExit", a);
        Assert.That(Call(zone, "HasBox"), Is.True);
        Call(zone, "OnTriggerExit", b);
        Assert.That(Call(zone, "HasBox"), Is.False);
    }
}

// Host-only test transport: no sockets, Steam API, or external traffic.
public class RoomiesTestTransport : NetworkTransport
{
    public override ulong ServerClientId => 0;
    public override bool StartClient() => false;
    public override bool StartServer() => true;
    public override void Initialize(NetworkManager networkManager = null) { }
    public override void Shutdown() { }
    public override void Send(ulong clientId, ArraySegment<byte> payload, NetworkDelivery delivery) { }
    public override void DisconnectLocalClient() { }
    public override void DisconnectRemoteClient(ulong clientId) { }
    public override ulong GetCurrentRtt(ulong clientId) => 0;
    public override NetworkEvent PollEvent(out ulong clientId, out ArraySegment<byte> payload, out float receiveTime)
    {
        clientId = 0;
        payload = default;
        receiveTime = Time.realtimeSinceStartup;
        return NetworkEvent.Nothing;
    }
}
