using System;
using NUnit.Framework;
using UnityEngine;

public class PlayHammerTests
{
    private static object Call(string name, params object[] args) =>
        Type.GetType("PlayHammer, Assembly-CSharp", true).GetMethod(name).Invoke(null, args);

    [Test]
    public void SwingInterval_RejectsBeforeDeadlineAndAcceptsAtDeadline()
    {
        Assert.That((bool)Call("CanSwing", 10.9d, 11d), Is.False);
        Assert.That((bool)Call("CanSwing", 11d, 11d), Is.True);
        Assert.That((bool)Call("CanSwing", 12d, 11d), Is.True);
    }

    [Test]
    public void HitRange_RequiresNearbyTargetInFront()
    {
        Assert.That((bool)Call("IsInReach", new Vector3(0, 0, 1.5f), Vector3.forward, 2f, 55f), Is.True);
        Assert.That((bool)Call("IsInReach", new Vector3(0, 0, -1f), Vector3.forward, 2f, 55f), Is.False);
        Assert.That((bool)Call("IsInReach", new Vector3(0, 0, 2.1f), Vector3.forward, 2f, 55f), Is.False);
        Assert.That((bool)Call("IsInReach", new Vector3(2, 0, 0), Vector3.forward, 2f, 55f), Is.False);
        Assert.That((bool)Call("IsInReach", Vector3.zero, Vector3.forward, 2f, 55f), Is.False);
        Assert.That((bool)Call("IsInReach", new Vector3(0, 2, 1), Vector3.forward, 2f, 55f), Is.False);
    }
}
