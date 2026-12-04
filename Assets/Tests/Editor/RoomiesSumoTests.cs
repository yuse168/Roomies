using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

/// <summary>
/// 貧乏神ずもうのルール（BinbouSumoRules）。
/// ゲーム本体は Assembly-CSharp にあり、テスト用アセンブリから直接参照できないので、ほかのテストと同じくリフレクションで触る。
/// </summary>
public class RoomiesSumoTests
{
    private static readonly Type Rules = Type.GetType("BinbouSumoRules, Assembly-CSharp", true);

    private static object New(ulong[] players, ulong first) => Activator.CreateInstance(Rules, new object[] { players, first });
    private static object Call(object r, string m, params object[] a) => Rules.GetMethod(m, BindingFlags.Public | BindingFlags.Instance).Invoke(r, a);
    private static ulong Holder(object r) => (ulong)Rules.GetProperty("Holder").GetValue(r);
    private static float Held(object r, ulong p) => (float)Call(r, "HeldSeconds", p);
    private static bool Hit(object r, ulong a, ulong b, float imm) => (bool)Call(r, "OnShoveHit", a, b, imm);

    [Test]
    public void HolderAccumulatesTime_AndShovePasses()
    {
        var r = New(new ulong[] { 0, 1, 2 }, 1);
        Call(r, "Tick", 2f);
        Assert.AreEqual(2f, Held(r, 1), 1e-4);
        Assert.IsFalse(Hit(r, 0, 2, 1.5f), "持っていない人が当てても、うつらない");
        Assert.IsTrue(Hit(r, 1, 2, 1.5f));
        Assert.AreEqual(2UL, Holder(r));
        Call(r, "Tick", 1f);
        Assert.AreEqual(1f, Held(r, 2), 1e-4);
    }

    [Test]
    public void CannotPassBackDuringImmunity()
    {
        var r = New(new ulong[] { 0, 1 }, 0);
        Assert.IsTrue(Hit(r, 0, 1, 1.5f));
        Assert.IsFalse(Hit(r, 1, 0, 1.5f), "うつされた直後は、すぐ返せない");
        Call(r, "Tick", 1.6f);
        Assert.IsTrue(Hit(r, 1, 0, 1.5f), "時間がたてば返せる");
    }

    [Test]
    public void LoserIsLongestHolder_TieGoesToCurrentHolder()
    {
        var r = New(new ulong[] { 0, 1, 2 }, 0);
        Call(r, "Tick", 5f);
        Hit(r, 0, 1, 0f);
        Call(r, "Tick", 3f);
        Assert.AreEqual(0UL, (ulong)Call(r, "Loser"));
        Call(r, "Tick", 2f);   // 1 も 5 秒、いま持っているのは 1
        Assert.AreEqual(1UL, (ulong)Call(r, "Loser"));
        CollectionAssert.AreEqual(new ulong[] { 2, 0, 1 }, ((IEnumerable)Call(r, "Ranking")).Cast<ulong>().ToArray());
    }

    [Test]
    public void LeavingHolderPassesToLeastHeld()
    {
        var r = New(new ulong[] { 0, 1, 2 }, 0);
        Call(r, "Tick", 1f);
        Hit(r, 0, 1, 0f);
        Call(r, "Tick", 3f);
        Call(r, "Remove", 1UL);
        Assert.AreEqual(2UL, Holder(r), "抜けた人が持っていたら、持っていた時間がいちばん短い人へ");
    }
}
