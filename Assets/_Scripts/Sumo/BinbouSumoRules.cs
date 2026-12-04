using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 貧乏神ずもうのルール（数え方と決め方だけ。Unity にもネットワークにも頼らない。サーバーの <see cref="BinbouSumoManager"/> が使う）。
///
/// ルール（2026/12/04 決定）：
///  ・始まりに貧乏神が 1 人にとり憑く。体当たりを当てると、当てた人が持っていれば相手へうつる（押し付け合う）。
///  ・うつった直後は、うつした相手へすぐには戻せない（immunity 秒）。
///  ・落ちても貧乏神は付いたまま。
///  ・終わったとき、貧乏神を持っていた合計の秒数がいちばん長い人の負け（「今回の貧乏神」）。同じ秒数なら、最後に持っていた人。
/// </summary>
public sealed class BinbouSumoRules
{
    private readonly Dictionary<ulong, float> held = new Dictionary<ulong, float>();
    private readonly List<ulong> order = new List<ulong>();
    private ulong lastGiver = ulong.MaxValue;
    private float immunityLeft;

    public ulong Holder { get; private set; } = ulong.MaxValue;
    public bool HasHolder => Holder != ulong.MaxValue;
    public IReadOnlyList<ulong> Players => order;

    public BinbouSumoRules(IEnumerable<ulong> players, ulong firstHolder)
    {
        foreach (var p in players)
            if (!held.ContainsKey(p)) { held[p] = 0f; order.Add(p); }
        Holder = held.ContainsKey(firstHolder) ? firstHolder : (order.Count > 0 ? order[0] : ulong.MaxValue);
    }

    /// <summary>時間を進める（持っている人の秒数を足す）。</summary>
    public void Tick(float dt)
    {
        if (dt <= 0f) return;
        if (HasHolder && held.ContainsKey(Holder)) held[Holder] += dt;
        if (immunityLeft > 0f) immunityLeft -= dt;
    }

    /// <summary>
    /// attacker が target に体当たりを当てた。貧乏神がうつれば true。
    /// うつるのは、attacker が持っていて、target が直前にうつしてきた相手でない（または immunity が切れた）とき。
    /// </summary>
    public bool OnShoveHit(ulong attacker, ulong target, float immunitySeconds)
    {
        if (attacker == target || !held.ContainsKey(target) || attacker != Holder) return false;
        if (target == lastGiver && immunityLeft > 0f) return false;
        lastGiver = attacker;
        immunityLeft = immunitySeconds;
        Holder = target;
        return true;
    }

    /// <summary>人が抜けたとき。持っていたら、残りのうち持っていた秒数がいちばん短い人へうつす。</summary>
    public void Remove(ulong player)
    {
        if (!held.Remove(player)) return;
        order.Remove(player);
        if (Holder == player)
            Holder = order.Count > 0 ? order.OrderBy(p => held[p]).First() : ulong.MaxValue;
    }

    public float HeldSeconds(ulong player) => held.TryGetValue(player, out var s) ? s : 0f;

    /// <summary>負けた人（持っていた秒数がいちばん長い人。同じなら最後に持っていた人）。</summary>
    public ulong Loser()
    {
        if (order.Count == 0) return ulong.MaxValue;
        float max = order.Max(p => held[p]);
        var top = order.Where(p => held[p] >= max - 0.05f).ToList();
        return top.Contains(Holder) ? Holder : top[0];
    }

    /// <summary>順位（持っていた秒数の短い順＝勝った順）。</summary>
    public List<ulong> Ranking() => order.OrderBy(p => held[p]).ThenBy(p => p == Holder ? 1 : 0).ToList();
}
