using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;

public class SaveSafetyTests
{
    private string directory;

    [SetUp]
    public void SetUp()
    {
        directory = Path.Combine(Path.GetTempPath(), "RoomiesSaveTest_" + Guid.NewGuid());
        Directory.CreateDirectory(directory);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(directory)) Directory.Delete(directory, true);
    }

    private static void Commit(string temp, string path)
    {
        Type.GetType("SaveSystem, Assembly-CSharp", true)
            .GetMethod("CommitTemporaryFile").Invoke(null, new object[] { temp, path });
    }

    [Test]
    public void FailedReplacementKeepsPreviousSave()
    {
        string path = Path.Combine(directory, "save.json");
        File.WriteAllText(path, "previous");
        Assert.Throws<TargetInvocationException>(() => Commit(path + ".missing", path));
        Assert.That(File.ReadAllText(path), Is.EqualTo("previous"));
    }

    [Test]
    public void ReplacementAndFirstSaveCommitCompleteFile()
    {
        string path = Path.Combine(directory, "save.json");
        string temp = path + ".tmp";
        File.WriteAllText(temp, "first");
        Commit(temp, path);
        Assert.That(File.ReadAllText(path), Is.EqualTo("first"));
        File.WriteAllText(temp, "second");
        Commit(temp, path);
        Assert.That(File.ReadAllText(path), Is.EqualTo("second"));
    }
}
