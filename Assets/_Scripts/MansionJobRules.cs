using System;
using System.Collections.Generic;

/// <summary>片付けバイトのサーバー判定で使う、Unity に依存しない計算。</summary>
public static class MansionJobRules
{
    public static bool AllReady(IEnumerable<ulong> connected, ISet<ulong> ready)
    {
        if (connected == null || ready == null) return false;
        int count = 0;
        foreach (ulong id in connected)
        {
            count++;
            if (!ready.Contains(id)) return false;
        }
        return count > 0;
    }

    public static int AddValue(int total, int value)
    {
        long sum = (long)Math.Max(0, total) + Math.Max(0, value);
        return (int)Math.Min(int.MaxValue, sum);
    }

    public static int LostValue(int originalValue, int currentValue)
    {
        return Math.Max(0, Math.Max(0, originalValue) - Math.Max(0, currentValue));
    }

    public static bool IsAvailable(int day, int interval)
    {
        return day > 0 && interval > 0 && day % interval == 0;
    }
}
