using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

public class MansionJobRulesTests
{
    // Match this asmdef's existing tests: Assembly-CSharp cannot be referenced directly.
    // ゲーム本体のクラスを、テスト実行時に取得する。
    private static class Rules
    {
        private static object Call(string name, params object[] args)
        {
            var type = System.Type.GetType("MansionJobRules, Assembly-CSharp", true);
            var method = type.GetMethod(name, BindingFlags.Public | BindingFlags.Static);
            if (method == null) throw new System.MissingMethodException(type.FullName, name);
            return method.Invoke(null, args);
        }
        public static bool AllReady(IEnumerable<ulong> connected, ISet<ulong> ready) => (bool)Call("AllReady", connected, ready);
        public static int AddValue(int total, int value) => (int)Call("AddValue", total, value);
        public static int LostValue(int original, int current) => (int)Call("LostValue", original, current);
        public static bool IsAvailable(int day, int interval) => (bool)Call("IsAvailable", day, interval);
    }
    [Test]
    public void AllReady_RequiresEveryConnectedPlayerAndAtLeastOne()
    {
        var ready = new HashSet<ulong> { 1, 2, 99 };
        Assert.That(Rules.AllReady(new ulong[] { 1, 2 }, ready), Is.True);
        Assert.That(Rules.AllReady(new ulong[] { 1, 2, 3 }, ready), Is.False);
        Assert.That(Rules.AllReady(new ulong[0], ready), Is.False);
        ready.Remove(2);
        Assert.That(Rules.AllReady(new ulong[] { 1, 2 }, ready), Is.False);
        Assert.That(Rules.AllReady(new ulong[] { 1 }, ready), Is.True);
    }

    [Test]
    public void Values_ClampInvalidInputsAndOverflow()
    {
        Assert.That(Rules.AddValue(100, 75), Is.EqualTo(175));
        Assert.That(Rules.AddValue(int.MaxValue, 1), Is.EqualTo(int.MaxValue));
        Assert.That(Rules.AddValue(20, -5), Is.EqualTo(20));
        Assert.That(Rules.LostValue(300, 120), Is.EqualTo(180));
        Assert.That(Rules.LostValue(300, 0), Is.EqualTo(300));
        Assert.That(Rules.LostValue(100, 200), Is.Zero);
    }

    [Test]
    public void Availability_UsesPositiveDayAndInterval()
    {
        Assert.That(Rules.IsAvailable(3, 3), Is.True);
        Assert.That(Rules.IsAvailable(4, 3), Is.False);
        Assert.That(Rules.IsAvailable(0, 3), Is.False);
        Assert.That(Rules.IsAvailable(3, 0), Is.False);
    }
}
