using System.Collections.Generic;
using NUnit.Framework;

public class MansionJobRulesTests
{
    [Test]
    public void AllReady_RequiresEveryConnectedPlayerAndAtLeastOne()
    {
        var ready = new HashSet<ulong> { 1, 2, 99 };
        Assert.That(MansionJobRules.AllReady(new ulong[] { 1, 2 }, ready), Is.True);
        Assert.That(MansionJobRules.AllReady(new ulong[] { 1, 2, 3 }, ready), Is.False);
        Assert.That(MansionJobRules.AllReady(new ulong[0], ready), Is.False);
        ready.Remove(2);
        Assert.That(MansionJobRules.AllReady(new ulong[] { 1, 2 }, ready), Is.False);
        Assert.That(MansionJobRules.AllReady(new ulong[] { 1 }, ready), Is.True);
    }

    [Test]
    public void Values_ClampInvalidInputsAndOverflow()
    {
        Assert.That(MansionJobRules.AddValue(100, 75), Is.EqualTo(175));
        Assert.That(MansionJobRules.AddValue(int.MaxValue, 1), Is.EqualTo(int.MaxValue));
        Assert.That(MansionJobRules.AddValue(20, -5), Is.EqualTo(20));
        Assert.That(MansionJobRules.LostValue(300, 120), Is.EqualTo(180));
        Assert.That(MansionJobRules.LostValue(300, 0), Is.EqualTo(300));
        Assert.That(MansionJobRules.LostValue(100, 200), Is.Zero);
    }

    [Test]
    public void Availability_UsesPositiveDayAndInterval()
    {
        Assert.That(MansionJobRules.IsAvailable(3, 3), Is.True);
        Assert.That(MansionJobRules.IsAvailable(4, 3), Is.False);
        Assert.That(MansionJobRules.IsAvailable(0, 3), Is.False);
        Assert.That(MansionJobRules.IsAvailable(3, 0), Is.False);
    }
}
