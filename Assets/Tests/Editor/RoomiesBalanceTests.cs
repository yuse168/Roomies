using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// 数値まわりの回帰テスト（Play Mode不要）。
/// 夜イベントの難易度スケール・家賃の値上がり・効果音の音量表を見る。
///
/// ゲーム本体は Assembly-CSharp にあり、このテスト用アセンブリからは直接参照できないので、
/// 既存の `RoomiesRegressionTests` と同じくリフレクションで触る。
/// </summary>
public class RoomiesBalanceTests
{
    private readonly List<Object> created = new();

    private static Type GameType(string name) => Type.GetType(name + ", Assembly-CSharp", true);

    private ScriptableObject NewAsset(string typeName)
    {
        var asset = ScriptableObject.CreateInstance(GameType(typeName));
        created.Add(asset);
        return asset;
    }

    private static void Set(object target, string field, object value) =>
        target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.Public)
            .SetValue(target, value);

    private static T Call<T>(object target, string method, params object[] args) =>
        (T)target.GetType()
            .GetMethod(method, BindingFlags.Instance | BindingFlags.Public)
            .Invoke(target, args);

    [TearDown]
    public void TearDown()
    {
        foreach (Object asset in created)
            if (asset != null) Object.DestroyImmediate(asset);
        created.Clear();
    }

    // ---- 家賃の値上がり ----

    [Test]
    public void RentGrowsEachCycleAndStopsAtMax()
    {
        ScriptableObject balance = NewAsset("GameBalance");
        Set(balance, "baseRent", 500);
        Set(balance, "rentIncreasePerCycle", 150);
        Set(balance, "maxRent", 800);

        Assert.That(Call<int>(balance, "RentForCycle", 1), Is.EqualTo(500), "1周目は基本額のまま");
        Assert.That(Call<int>(balance, "RentForCycle", 2), Is.EqualTo(650));
        Assert.That(Call<int>(balance, "RentForCycle", 3), Is.EqualTo(800));
        Assert.That(Call<int>(balance, "RentForCycle", 10), Is.EqualTo(800), "上限を超えない");
    }

    [Test]
    public void RentForCycleHandlesZeroAndNegativeCycles()
    {
        ScriptableObject balance = NewAsset("GameBalance");
        Set(balance, "baseRent", 500);
        Set(balance, "rentIncreasePerCycle", 150);
        Set(balance, "maxRent", 2000);

        Assert.That(Call<int>(balance, "RentForCycle", 0), Is.EqualTo(500));
        Assert.That(Call<int>(balance, "RentForCycle", -5), Is.EqualTo(500));
    }

    [Test]
    public void RentKeepsGentleStartThenGrowsFasterWithoutCap()
    {
        ScriptableObject balance = NewAsset("GameBalance");
        Set(balance, "baseRent", 500);
        Set(balance, "rentIncreasePerCycle", 150);
        Set(balance, "maxRent", 0);
        Set(balance, "rentGentleCycles", 3);
        Set(balance, "rentIncreaseGrowth", 50);

        // 最初の 3 回（Day1〜9）は前と同じ
        Assert.That(Call<int>(balance, "RentForCycle", 1), Is.EqualTo(500));
        Assert.That(Call<int>(balance, "RentForCycle", 2), Is.EqualTo(650));
        Assert.That(Call<int>(balance, "RentForCycle", 3), Is.EqualTo(800));
        // そのあとは上がり幅が 200, 250, 300 … と増える
        Assert.That(Call<int>(balance, "RentForCycle", 4), Is.EqualTo(1000));
        Assert.That(Call<int>(balance, "RentForCycle", 5), Is.EqualTo(1250));
        Assert.That(Call<int>(balance, "RentForCycle", 6), Is.EqualTo(1550));

        int previousStep = 0;
        for (int cycle = 2; cycle <= 30; cycle++)
        {
            int step = Call<int>(balance, "RentForCycle", cycle) - Call<int>(balance, "RentForCycle", cycle - 1);
            Assert.That(step, Is.GreaterThanOrEqualTo(previousStep), $"{cycle}回目で上がり幅が減った");
            previousStep = step;
        }
        Assert.That(Call<int>(balance, "RentForCycle", 30), Is.GreaterThan(2000), "上限 0 なら 2000 で止まらない");
    }

    [Test]
    public void RentDoesNotOverflowOnHugeCycles()
    {
        ScriptableObject balance = NewAsset("GameBalance");
        Set(balance, "maxRent", 0);
        Set(balance, "rentIncreaseGrowth", 1000000);

        Assert.That(Call<int>(balance, "RentForCycle", 100000), Is.EqualTo(int.MaxValue));
    }

    [Test]
    public void ShippedBalanceKeepsFirstThreeRentsAsBefore()
    {
        var shipped = Resources.Load("Balance/GameBalance", GameType("GameBalance"));
        Assert.That(shipped, Is.Not.Null, "Resources/Balance/GameBalance.asset が無い");

        Assert.That(Call<int>(shipped, "RentForCycle", 1), Is.EqualTo(500));
        Assert.That(Call<int>(shipped, "RentForCycle", 2), Is.EqualTo(650));
        Assert.That(Call<int>(shipped, "RentForCycle", 3), Is.EqualTo(800));
        Assert.That(Call<int>(shipped, "RentForCycle", 4), Is.GreaterThan(950), "4回目からは前より速く上がる");
    }

    // ---- 結果画面：いちばん稼いだ人・使った人 ----

    private static string PickTop(string[] names, int[] amounts, out int top)
    {
        MethodInfo method = GameType("RunResult").GetMethod("PickTop", BindingFlags.Static | BindingFlags.Public);
        object[] args = { names, amounts, 0 };
        string result = (string)method.Invoke(null, args);
        top = (int)args[2];
        return result;
    }

    [Test]
    public void RunResultPicksTheLargestAmount()
    {
        string name = PickTop(new[] { "ゆせ", "ぼん", "みなみ" }, new[] { 300, 1200, 800 }, out int top);
        Assert.That(name, Is.EqualTo("ぼん"));
        Assert.That(top, Is.EqualTo(1200));
    }

    [Test]
    public void RunResultJoinsTiedPlayersInOrder()
    {
        string name = PickTop(new[] { "ゆせ", "ぼん", "みなみ" }, new[] { 900, 400, 900 }, out int top);
        Assert.That(name, Is.EqualTo("ゆせ・みなみ"));
        Assert.That(top, Is.EqualTo(900));
    }

    [Test]
    public void RunResultIsEmptyWhenNobodyMovedMoney()
    {
        Assert.That(PickTop(new[] { "ゆせ", "ぼん" }, new[] { 0, 0 }, out int top), Is.EqualTo(""));
        Assert.That(top, Is.EqualTo(0));
        Assert.That(PickTop(new string[0], new int[0], out top), Is.EqualTo(""));
        Assert.That(PickTop(null, null, out top), Is.EqualTo(""));
    }

    [Test]
    public void RunResultNamesBlankPlayersAndIgnoresExtraAmounts()
    {
        Assert.That(PickTop(new[] { "" }, new[] { 50, 999 }, out int top), Is.EqualTo("Player"));
        Assert.That(top, Is.EqualTo(50), "名前の無い額は数えない");
    }

    // ---- 夜イベントの難易度 ----

    [Test]
    public void NightAmountScaleRisesWithDayAndIsCapped()
    {
        ScriptableObject balance = NewAsset("GameBalance");
        Set(balance, "nightAmountScalePerDay", 0.3f);
        Set(balance, "nightAmountScaleMax", 2.5f);

        Assert.That(Call<float>(balance, "NightScale", 1), Is.EqualTo(1f).Within(0.001f), "Day1は等倍");
        Assert.That(Call<float>(balance, "NightScale", 3), Is.EqualTo(1.6f).Within(0.001f));
        Assert.That(Call<float>(balance, "NightScale", 99), Is.EqualTo(2.5f).Within(0.001f), "上限で止まる");
    }

    [Test]
    public void PeaceWeightFallsButNeverReachesZero()
    {
        ScriptableObject balance = NewAsset("GameBalance");
        Set(balance, "peaceWeightDay1", 25);
        Set(balance, "peaceWeightDropPerDay", 7);

        Assert.That(Call<int>(balance, "PeaceWeight", 1), Is.EqualTo(25));
        Assert.That(Call<int>(balance, "PeaceWeight", 2), Is.EqualTo(18));
        Assert.That(Call<int>(balance, "PeaceWeight", 3), Is.EqualTo(11));
        Assert.That(Call<int>(balance, "PeaceWeight", 50), Is.EqualTo(6), "平和な夜が完全には消えない");
    }

    // ---- 効果音の音量表 ----

    [Test]
    public void SfxLevelsReturnsOneForUnknownKeysAndClampsNegatives()
    {
        ScriptableObject levels = NewAsset("SfxLevels");
        Type entryType = GameType("SfxLevels+Entry");

        Array entries = Array.CreateInstance(entryType, 2);
        entries.SetValue(MakeEntry(entryType, "ui/confirm", 0.5f), 0);
        entries.SetValue(MakeEntry(entryType, "broken", -3f), 1);
        Set(levels, "entries", entries);

        Assert.That(Call<float>(levels, "Get", "ui/confirm"), Is.EqualTo(0.5f).Within(0.001f));
        Assert.That(Call<float>(levels, "Get", "ui/unknown"), Is.EqualTo(1f).Within(0.001f),
            "表に無い音も鳴る");
        Assert.That(Call<float>(levels, "Get", (string)null), Is.EqualTo(1f).Within(0.001f));
        Assert.That(Call<float>(levels, "Get", "broken"), Is.EqualTo(0f).Within(0.001f),
            "マイナスの音量は0に丸める");
    }

    private static object MakeEntry(Type entryType, string key, float volume)
    {
        object entry = Activator.CreateInstance(entryType);
        entryType.GetField("key").SetValue(entry, key);
        entryType.GetField("volume").SetValue(entry, volume);
        return entry;
    }

    [TestCase(100, 500, "家賃まで あと ¥400")]
    [TestCase(500, 500, "家賃を確保済み")]
    [TestCase(800, 500, "家賃を確保済み")]
    public void RentHudShowsShortfall(int money, int rent, string expected)
    {
        Assert.That(GameType("HudThemer").GetMethod("RentGapText").Invoke(null, new object[] { money, rent }), Is.EqualTo(expected));
    }
    [TestCase(3, true, false, false)]
    [TestCase(2, true, false, true)]
    [TestCase(1, true, false, true)]
    [TestCase(1, false, false, false)]
    [TestCase(1, true, true, false)]
    public void RentWarningOnlyNearPaymentNight(int days, bool night, bool over, bool expected)
    {
        Assert.That(GameType("HudThemer").GetMethod("IsRentWarningTime").Invoke(null, new object[] { days, night, over }), Is.EqualTo(expected));
    }

    [TestCase(100, 150, 100)]
    [TestCase(100, 20, 20)]
    [TestCase(100, -1, 0)]
    [TestCase(0, 10, 0)]
    public void DeliveryNoticeUsesActualLostValue(int value, int damage, int expected)
    {
        Assert.That(GameType("DeliveryItem").GetMethod("ActualDamage").Invoke(null, new object[] { value, damage }), Is.EqualTo(expected));
    }

    [TestCase(1000, 300, 500, "購入後 ¥700\n家賃より ¥200 余る")]
    [TestCase(800, 300, 500, "購入後 ¥500\n家賃より ¥0 余る")]
    [TestCase(500, 300, 500, "購入後 ¥200\n家賃まで あと ¥300")]
    [TestCase(100, 300, 500, "購入資金 あと ¥200")]
    [TestCase(2147483647, 0, 500, "購入後 ¥2,147,483,647\n家賃より ¥2,147,483,147 余る")]
    public void FurniturePreviewShowsBalanceAndRentGap(int balance, int cost, int rent, string expected)
    {
        Assert.That(GameType("RoomComputerUI").GetMethod("PurchasePreview").Invoke(null, new object[] { balance, cost, rent }), Is.EqualTo(expected));
    }

    [Test]
    public void LobbyGuideExplainsSteamInviteAndHostStart()
    {
        string guide = (string)GameType("LobbyUIManager").GetField("FriendStartGuide").GetRawConstantValue();
        StringAssert.Contains("ホストが部屋を作る", guide);
        StringAssert.Contains("Steam の招待から参加", guide);
        StringAssert.Contains("ホストが開始", guide);
        StringAssert.Contains("全員 Steam の起動・ログインが必要", guide);
    }
}
