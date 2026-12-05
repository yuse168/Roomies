using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

/// <summary>
/// 導入コミックの台本（Assets/_Story/IntroComic.txt）が読めるか。
/// ゲーム本体は Assembly-CSharp にあり、テスト用アセンブリから直接参照できないので、ほかのテストと同じくリフレクションで触る。
/// </summary>
public class RoomiesStoryTests
{
    const string ScriptPath = "Assets/_Story/IntroComic.txt";
    static readonly Type Script = Type.GetType("IntroComicScript, Assembly-CSharp", true);

    static IList Parse(string text, List<string> warnings) => (IList)Script.GetMethod("Parse").Invoke(null, new object[] { text, warnings });
    static object F(object o, string name) => o.GetType().GetField(name).GetValue(o);
    static IEnumerable<object> Panels(IList pages) => pages.Cast<object>().SelectMany(p => ((IEnumerable)F(p, "Panels")).Cast<object>());

    [Test]
    public void IntroComicScript_ReadsTheRealScript()
    {
        var warnings = new List<string>();
        var pages = Parse(File.ReadAllText(ScriptPath), warnings);
        Assert.IsEmpty(warnings, string.Join("\n", warnings));
        Assert.AreEqual(6, pages.Count, "表紙＋5 ページ");
        var panels = Panels(pages).ToList();
        Assert.AreEqual(16, panels.Count, "絵の依頼書（Docs/comic_art_brief.md）と同じ 16 コマ");
        CollectionAssert.AllItemsAreUnique(panels.Select(p => (string)F(p, "Id")).ToList());
        foreach (var panel in panels)
        {
            string id = (string)F(panel, "Id");
            CollectionAssert.Contains(new[] { "wide", "tall", "square", "splash" }, (string)F(panel, "Shape"), id);
            Assert.IsNotEmpty((string)F(panel, "Art"), $"{id} に仮の絵の説明（art:）が無い");
            Assert.IsNotEmpty((IList)F(panel, "Lines"), $"{id} に文が無い");
            Assert.IsTrue(File.Exists($"Assets/_Art/Comic/{id}.jpg"), $"{id} の絵が Assets/_Art/Comic に無い");
        }
    }

    [Test]
    public void IntroComicScript_ParsesKindsAndLineBreaks()
    {
        var pages = Parse("# メモ\n[page 1 見出し です]\n[panel A wide]\ncaption: 一/二\nsay green: やあ\nthink pink: うーん\nsfx: ドン\nart: 説明\n", null);
        Assert.AreEqual(1, pages.Count);
        Assert.AreEqual("見出し です", F(pages[0], "Title"));
        var panel = Panels(pages).Single();
        Assert.AreEqual("A", F(panel, "Id"));
        Assert.AreEqual("wide", F(panel, "Shape"));
        Assert.AreEqual("説明", F(panel, "Art"));
        var lines = ((IList)F(panel, "Lines")).Cast<object>().ToList();
        Assert.AreEqual(4, lines.Count);
        Assert.AreEqual("一\n二", F(lines[0], "Text"));
        Assert.AreEqual("Say", F(lines[1], "Kind").ToString());
        Assert.AreEqual("green", F(lines[1], "Speaker"));
        Assert.AreEqual("Think", F(lines[2], "Kind").ToString());
        Assert.AreEqual("Sfx", F(lines[3], "Kind").ToString());
    }
}
