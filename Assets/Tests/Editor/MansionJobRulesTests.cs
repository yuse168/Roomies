using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

public class MansionJobRulesTests
{
    // ゲーム本体のクラスを、テスト実行時に取得する。
    private static T CallRule<T>(string methodName, params object[] args)
    {
        Type type = Type.GetType(
            "MansionJobRules, Assembly-CSharp",
            throwOnError: true
        );

        MethodInfo method = type.GetMethod(
            methodName,
            BindingFlags.Public | BindingFlags.Static
        );

        if (method == null)
        {
            throw new MissingMethodException(type.FullName, methodName);
        }

        return (T)method.Invoke(null, args);
    }

    [Test]
    public void AllReady_RequiresEveryConnectedPlayerAndAtLeastOne()
    {
        var ready = new HashSet<ulong> { 1, 2, 99 };

        Assert.That(CallRule<bool>("AllReady", new ulong[] { 1, 2 }, ready), Is.True);
        Assert.That(CallRule<bool>("AllReady", new ulong[] { 1, 2, 3 }, ready), Is.False);
        Assert.That(CallRule<bool>("AllReady", new ulong[0], ready), Is.False);

        ready.Remove(2);

        Assert.That(CallRule<bool>("AllReady", new ulong[] { 1, 2 }, ready), Is.False);
        Assert.That(CallRule<bool>("AllReady", new ulong[] { 1 }, ready), Is.True);
    }

    [Test]
    public void Values_ClampInvalidInputsAndOverflow()
    {
        Assert.That(CallRule<int>("AddValue", 100, 75), Is.EqualTo(175));
        Assert.That(CallRule<int>("AddValue", int.MaxValue, 1), Is.EqualTo(int.MaxValue));
        Assert.That(CallRule<int>("AddValue", 20, -5), Is.EqualTo(20));
        Assert.That(CallRule<int>("LostValue", 300, 120), Is.EqualTo(180));
        Assert.That(CallRule<int>("LostValue", 300, 0), Is.EqualTo(300));
        Assert.That(CallRule<int>("LostValue", 100, 200), Is.Zero);
    }

    [Test]
    public void Availability_UsesPositiveDayAndInterval()
    {
        Assert.That(CallRule<bool>("IsAvailable", 3, 3), Is.True);
        Assert.That(CallRule<bool>("IsAvailable", 4, 3), Is.False);
        Assert.That(CallRule<bool>("IsAvailable", 0, 3), Is.False);
        Assert.That(CallRule<bool>("IsAvailable", 3, 0), Is.False);
    }
}