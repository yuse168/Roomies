using System.Collections.Generic;

/// <summary>
/// 家賃を払えなくなったときの結果画面に出す「いちばん稼いだ人」「いちばん使った人」を決める。
/// ネットワークや Unity に触らない計算だけ（EditMode のテストで確かめる）。
/// ホストが DayManager で呼び、決まった文字を全員へ配る（全員の画面で同じ結果になる）。
/// </summary>
public static class RunResult
{
    /// <summary>同じ額で並んだときの名前のつなぎ。</summary>
    public const string TieSeparator = "・";

    /// <summary>
    /// いちばん多い人の名前を返す。同じ額の人が何人もいれば全員を「・」でつなぐ（並びは渡した順）。
    /// 誰も 1 円も動かしていない（最大が 0 以下）か、人がいなければ空の文字を返す。
    /// </summary>
    /// <param name="names">プレイヤーの名前（amounts と同じ順）</param>
    /// <param name="amounts">その人の額（amounts と names の短いほうまで見る）</param>
    /// <param name="topAmount">いちばん多い額（空のときは 0）</param>
    public static string PickTop(IList<string> names, IList<int> amounts, out int topAmount)
    {
        topAmount = 0;
        if (names == null || amounts == null) return "";

        int count = System.Math.Min(names.Count, amounts.Count);
        int best = 0;
        for (int i = 0; i < count; i++)
            if (amounts[i] > best) best = amounts[i];

        if (best <= 0) return "";

        var winners = new List<string>();
        for (int i = 0; i < count; i++)
        {
            if (amounts[i] != best) continue;
            string name = string.IsNullOrEmpty(names[i]) ? "Player" : names[i];
            winners.Add(name);
        }

        topAmount = best;
        return string.Join(TieSeparator, winners);
    }
}
