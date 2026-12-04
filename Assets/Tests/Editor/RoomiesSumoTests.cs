using NUnit.Framework;

/// <summary>貧乏神ずもうのルール（BinbouSumoRules）。</summary>
public class RoomiesSumoTests
{
    [Test]
    public void HolderAccumulatesTime_AndShovePasses()
    {
        var r = new BinbouSumoRules(new ulong[] { 0, 1, 2 }, 1);
        r.Tick(2f);
        Assert.AreEqual(2f, r.HeldSeconds(1), 1e-4);
        Assert.IsFalse(r.OnShoveHit(0, 2, 1.5f), "持っていない人が当てても、うつらない");
        Assert.IsTrue(r.OnShoveHit(1, 2, 1.5f));
        Assert.AreEqual(2UL, r.Holder);
        r.Tick(1f);
        Assert.AreEqual(1f, r.HeldSeconds(2), 1e-4);
    }

    [Test]
    public void CannotPassBackDuringImmunity()
    {
        var r = new BinbouSumoRules(new ulong[] { 0, 1 }, 0);
        Assert.IsTrue(r.OnShoveHit(0, 1, 1.5f));
        Assert.IsFalse(r.OnShoveHit(1, 0, 1.5f), "うつされた直後は、すぐ返せない");
        r.Tick(1.6f);
        Assert.IsTrue(r.OnShoveHit(1, 0, 1.5f), "時間がたてば返せる");
    }

    [Test]
    public void LoserIsLongestHolder_TieGoesToCurrentHolder()
    {
        var r = new BinbouSumoRules(new ulong[] { 0, 1, 2 }, 0);
        r.Tick(5f);
        r.OnShoveHit(0, 1, 0f);
        r.Tick(3f);
        Assert.AreEqual(0UL, r.Loser());
        r.Tick(2f);   // 1 も 5 秒、いま持っているのは 1
        Assert.AreEqual(1UL, r.Loser());
        CollectionAssert.AreEqual(new ulong[] { 2, 0, 1 }, r.Ranking());
    }

    [Test]
    public void LeavingHolderPassesToLeastHeld()
    {
        var r = new BinbouSumoRules(new ulong[] { 0, 1, 2 }, 0);
        r.Tick(1f);
        r.OnShoveHit(0, 1, 0f);
        r.Tick(3f);
        r.Remove(1);
        Assert.AreEqual(2UL, r.Holder, "抜けた人が持っていたら、持っていた時間がいちばん短い人へ");
    }
}
