using System.Collections.Generic;
using System.Text;

/// <summary>
/// その日の共同口座の出入りを「項目ごと」に数える帳簿（サーバーだけが数える。配らない）。
///
/// `SharedMoneyManager` が入出金のたびに <see cref="ServerRecord"/> を呼び、
/// `DayManager` が日の始まりに <see cref="ServerReset"/> する。
/// 夜の終わりに `DayManager` が中身を <see cref="DayResultData"/> にして全員へ配る（今日の収支の「うちわけ」）。
/// 家賃は収支の発表のあとに払うので、ここには入れない（その日の口座の動きだけを見せる）。
/// </summary>
public static class DayLedger
{
    /// <summary>表示の項目。並びは発表で同じ額のときの順番。</summary>
    public enum Category
    {
        Delivery,      // 配達
        Mansion,       // 館のバイト（入金の理由は配達と同じなので、文脈の文字で分ける）
        Store,         // コンビニのバイト
        Smuggling,     // 運び屋（罰金も入れる）
        Mining,        // 鉱石
        Casino,        // カジノ（賭け金・払い戻し・鍵）
        Stocks,        // 株
        Furniture,     // 家具（買う・使う・家具からの収入）
        Request,       // 今日のおねがい
        Night,         // 夜のできごと
        Living,        // 電気代・食費
        Other,         // そのほか（開発用の入金など）
    }

    public const int CategoryCount = (int)Category.Other + 1;

    private static readonly int[] net = new int[CategoryCount];
    private static readonly bool[] touched = new bool[CategoryCount];

    /// <summary>日の始まりに 0 へ戻す（サーバーのみ）。</summary>
    public static void ServerReset()
    {
        System.Array.Clear(net, 0, net.Length);
        System.Array.Clear(touched, 0, touched.Length);
    }

    /// <summary>入出金を 1 件数える。<paramref name="signedAmount"/> は口座の実際の増減。</summary>
    public static void ServerRecord(SharedMoneyReason reason, int signedAmount, string context = null)
    {
        if (reason == SharedMoneyReason.Rent || signedAmount == 0) return;
        int i = (int)Classify(reason, context);
        net[i] = (int)System.Math.Clamp((long)net[i] + signedAmount, int.MinValue, int.MaxValue);
        touched[i] = true;
    }

    public static Category Classify(SharedMoneyReason reason, string context = null)
    {
        switch (reason)
        {
            case SharedMoneyReason.DeliveryReward:
                return context != null && context.Contains("館") ? Category.Mansion : Category.Delivery;
            case SharedMoneyReason.DeliveryDamagePenalty: return Category.Delivery;
            case SharedMoneyReason.StoreWage:             return Category.Store;
            case SharedMoneyReason.SmugglingReward:
            case SharedMoneyReason.ArrestFine:            return Category.Smuggling;
            case SharedMoneyReason.MiningSale:            return Category.Mining;
            case SharedMoneyReason.SlotBet:
            case SharedMoneyReason.SlotReward:
            case SharedMoneyReason.BlackjackBet:
            case SharedMoneyReason.BlackjackPayout:
            case SharedMoneyReason.CasinoBet:
            case SharedMoneyReason.CasinoPayout:
            case SharedMoneyReason.CasinoKey:             return Category.Casino;
            case SharedMoneyReason.StockBuy:
            case SharedMoneyReason.StockSell:             return Category.Stocks;
            case SharedMoneyReason.FurniturePurchase:
            case SharedMoneyReason.FurniturePassiveIncome:
            case SharedMoneyReason.FurnitureUse:          return Category.Furniture;
            case SharedMoneyReason.DailyRequest:          return Category.Request;
            case SharedMoneyReason.NightTrouble:
            case SharedMoneyReason.NightLuck:             return Category.Night;
            case SharedMoneyReason.UtilityBill:
            case SharedMoneyReason.FoodBill:              return Category.Living;
            default:                                      return Category.Other;
        }
    }

    public static string Label(Category c)
    {
        switch (c)
        {
            case Category.Delivery:  return "配達";
            case Category.Mansion:   return "館のバイト";
            case Category.Store:     return "コンビニのバイト";
            case Category.Smuggling: return "運び屋";
            case Category.Mining:    return "鉱石";
            case Category.Casino:    return "カジノ";
            case Category.Stocks:    return "株";
            case Category.Furniture: return "家具";
            case Category.Request:   return "今日のおねがい";
            case Category.Night:     return "夜のできごと";
            case Category.Living:    return "電気代・食費";
            default:                 return "そのほか";
        }
    }

    /// <summary>今日動いた項目を (項目, 差し引き) で返す。差し引きが 0 の項目は出さない。</summary>
    public static List<(Category category, int amount)> ServerSnapshot()
    {
        var list = new List<(Category, int)>();
        for (int i = 0; i < CategoryCount; i++)
            if (touched[i] && net[i] != 0) list.Add(((Category)i, net[i]));
        return list;
    }
}

/// <summary>
/// 「今日の収支」の発表に配る中身。サーバーが作って文字にし、全員が同じ文字から同じ演出を組む。
/// 文字の形（1 行 1 件）：
///   D|日            … 何日目のしめか
///   C|項目名|額      … うちわけ（口座の増減。項目は多い順）
///   P|名前|額        … ひとりずつの稼ぎ（多い順）
///   T|額            … 今日の合計（口座の増減）
/// </summary>
public sealed class DayResultData
{
    public const int MaxCategories = 6;   // 画面に並べる数。超えた分は「そのほか」にまとめる
    public const int MaxPlayers = 6;

    public int day = 1;
    public readonly List<(string label, int amount)> categories = new();
    public readonly List<(string name, int amount)> players = new();
    public int total;

    /// <summary>うちわけを並べる（入ったもの → 出たもの。それぞれ額の大きい順）。多すぎる分は「そのほか」へ。</summary>
    public void SetCategories(List<(DayLedger.Category category, int amount)> items)
    {
        categories.Clear();
        items.Sort((a, b) =>
        {
            bool ap = a.amount > 0, bp = b.amount > 0;
            if (ap != bp) return ap ? -1 : 1;
            int byAbs = System.Math.Abs((long)b.amount).CompareTo(System.Math.Abs((long)a.amount));
            return byAbs != 0 ? byAbs : a.category.CompareTo(b.category);
        });

        long rest = 0;
        for (int i = 0; i < items.Count; i++)
        {
            if (i < MaxCategories - 1 || items.Count == MaxCategories)
                categories.Add((DayLedger.Label(items[i].category), items[i].amount));
            else rest += items[i].amount;
        }
        if (items.Count > MaxCategories && rest != 0)
            categories.Add(("そのほか", (int)System.Math.Clamp(rest, int.MinValue, int.MaxValue)));
    }

    public string Encode()
    {
        var sb = new StringBuilder();
        sb.Append("D|").Append(day).Append('\n');
        foreach (var c in categories) sb.Append("C|").Append(Clean(c.label)).Append('|').Append(c.amount).Append('\n');
        foreach (var p in players) sb.Append("P|").Append(Clean(p.name)).Append('|').Append(p.amount).Append('\n');
        sb.Append("T|").Append(total);
        return sb.ToString();
    }

    /// <summary>名前に区切りの文字が入っていても壊れないようにする。</summary>
    private static string Clean(string s) =>
        string.IsNullOrEmpty(s) ? "?" : s.Replace('\n', ' ').Replace('\r', ' ').Replace('|', '/');

    public static DayResultData Parse(string data)
    {
        var result = new DayResultData();
        if (string.IsNullOrWhiteSpace(data)) return result;

        foreach (string raw in data.Replace("\r", "").Split('\n'))
        {
            if (raw.Length < 2 || raw[1] != '|') continue;
            string body = raw.Substring(2);
            switch (raw[0])
            {
                case 'D': int.TryParse(body, out result.day); break;
                case 'T': int.TryParse(body, out result.total); break;
                case 'C':
                case 'P':
                {
                    int sep = body.LastIndexOf('|');
                    if (sep < 0) break;
                    int.TryParse(body.Substring(sep + 1), out int amount);
                    string name = body.Substring(0, sep);
                    if (raw[0] == 'C') { if (result.categories.Count < MaxCategories) result.categories.Add((name, amount)); }
                    else if (result.players.Count < MaxPlayers) result.players.Add((name, amount));
                    break;
                }
            }
        }
        return result;
    }
}
