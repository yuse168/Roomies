using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

/// <summary>導入コミックの台本（Assets/_Story/IntroComic.txt）が読めるか。</summary>
public class RoomiesStoryTests
{
    const string ScriptPath = "Assets/_Story/IntroComic.txt";

    [Test]
    public void IntroComicScript_ReadsTheRealScript()
    {
        var warnings = new List<string>();
        var pages = IntroComicScript.Parse(File.ReadAllText(ScriptPath), warnings);
        Assert.IsEmpty(warnings, string.Join("\n", warnings));
        Assert.AreEqual(6, pages.Count, "表紙＋5 ページ");
        Assert.AreEqual(16, IntroComicScript.CountPanels(pages), "絵の依頼書（Docs/comic_art_brief.md）と同じ 16 コマ");
        var ids = pages.SelectMany(p => p.Panels).Select(p => p.Id).ToList();
        CollectionAssert.AllItemsAreUnique(ids);
        foreach (var panel in pages.SelectMany(p => p.Panels))
        {
            CollectionAssert.Contains(new[] { "wide", "tall", "square", "splash" }, panel.Shape, panel.Id);
            Assert.IsNotEmpty(panel.Art, $"{panel.Id} に仮の絵の説明（art:）が無い");
            Assert.IsNotEmpty(panel.Lines, $"{panel.Id} に文が無い");
        }
    }

    [Test]
    public void IntroComicScript_ParsesKindsAndLineBreaks()
    {
        var pages = IntroComicScript.Parse(
            "# メモ\n[page 1 見出し です]\n[panel A wide]\ncaption: 一/二\nsay green: やあ\nthink pink: うーん\nsfx: ドン\nart: 説明\n");
        Assert.AreEqual(1, pages.Count);
        Assert.AreEqual("見出し です", pages[0].Title);
        var panel = pages[0].Panels.Single();
        Assert.AreEqual("A", panel.Id);
        Assert.AreEqual("wide", panel.Shape);
        Assert.AreEqual("説明", panel.Art);
        Assert.AreEqual(4, panel.Lines.Count);
        Assert.AreEqual("一\n二", panel.Lines[0].Text);
        Assert.AreEqual(IntroComicScript.LineKind.Say, panel.Lines[1].Kind);
        Assert.AreEqual("green", panel.Lines[1].Speaker);
        Assert.AreEqual(IntroComicScript.LineKind.Think, panel.Lines[2].Kind);
        Assert.AreEqual(IntroComicScript.LineKind.Sfx, panel.Lines[3].Kind);
    }
}
