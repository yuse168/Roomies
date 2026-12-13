using System.Collections.Generic;

/// <summary>
/// 導入コミックの台本（Assets/_Story/IntroComic.txt）を読む。書き方は台本のファイルの頭。
/// 配置ツール（RoomiesIntroComicBuilder）がこれでページとコマを組み、シーンに置く。
/// ゲームの実行中は使わない（置いてある物を順に出すだけ）。テストしやすいよう Unity に頼らない形にしている。
/// </summary>
public static class IntroComicScript
{
    public enum LineKind { Caption, Say, Think, Sfx }

    public sealed class Line
    {
        public LineKind Kind;
        public string Speaker = "";   // say / think のときだけ（green / blue / pink / landlord / binbou / all）
        public string Text = "";      // 「/」は改行にしてある
    }

    public sealed class Panel
    {
        public string Id = "";
        public string Shape = "square";   // wide / tall / square / splash
        public string Art = "";           // 仮の絵に出す場面の説明
        public readonly List<Line> Lines = new List<Line>();
    }

    public sealed class Page
    {
        public int Number;
        public string Title = "";
        public readonly List<Panel> Panels = new List<Panel>();
    }

    /// <summary>台本の文を読む。読めなかった行は warnings に入れる（止めない）。</summary>
    public static List<Page> Parse(string source, List<string> warnings = null)
    {
        var pages = new List<Page>();
        if (string.IsNullOrEmpty(source)) return pages;

        Page page = null;
        Panel panel = null;
        string[] rows = source.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        for (int i = 0; i < rows.Length; i++)
        {
            string row = rows[i].Trim();
            if (row.Length == 0 || row.StartsWith("#")) continue;

            if (row.StartsWith("[") && row.EndsWith("]"))
            {
                string[] head = row.Substring(1, row.Length - 2).Trim().Split(new[] { ' ' }, 3, System.StringSplitOptions.RemoveEmptyEntries);
                if (head.Length == 0) continue;
                if (head[0] == "page")
                {
                    page = new Page();
                    if (head.Length > 1) int.TryParse(head[1], out page.Number);
                    if (head.Length > 2) page.Title = head[2];
                    pages.Add(page);
                    panel = null;
                }
                else if (head[0] == "panel")
                {
                    if (page == null) { page = new Page(); pages.Add(page); }
                    panel = new Panel();
                    if (head.Length > 1) panel.Id = head[1];
                    if (head.Length > 2) panel.Shape = head[2].Trim();
                    page.Panels.Add(panel);
                }
                else warnings?.Add($"{i + 1} 行目：知らない見出し {row}");
                continue;
            }

            int colon = row.IndexOf(':');
            if (colon <= 0 || panel == null)
            {
                warnings?.Add($"{i + 1} 行目：コマの外か「:」が無い {row}");
                continue;
            }

            string key = row.Substring(0, colon).Trim();
            string text = row.Substring(colon + 1).Trim().Replace("/", "\n");
            string[] keyParts = key.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            switch (keyParts[0])
            {
                case "caption": panel.Lines.Add(new Line { Kind = LineKind.Caption, Text = text }); break;
                case "sfx": panel.Lines.Add(new Line { Kind = LineKind.Sfx, Text = text }); break;
                case "say":
                case "think":
                    panel.Lines.Add(new Line
                    {
                        Kind = keyParts[0] == "say" ? LineKind.Say : LineKind.Think,
                        Speaker = keyParts.Length > 1 ? keyParts[1] : "",
                        Text = text,
                    });
                    break;
                case "art": panel.Art = text.Replace("\n", "/"); break;
                default: warnings?.Add($"{i + 1} 行目：知らない種類 {keyParts[0]}"); break;
            }
        }
        return pages;
    }

    /// <summary>コマの総数（ページをまたいだ通し番号の数）。</summary>
    public static int CountPanels(List<Page> pages)
    {
        int n = 0;
        foreach (var p in pages) n += p.Panels.Count;
        return n;
    }
}
