using TMPro;
using Unity.Netcode;
using UnityEngine;

public class PlayerEarning : NetworkBehaviour
{
    [Header("個人の稼ぎ記録")]
    [SerializeField] private int startEarning = 0;

    private NetworkVariable<int> earning = new NetworkVariable<int>(
        0,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    // ---- 結果画面用（サーバーだけが数える。配らない） ----
    // 「稼いだ額」は入ってきたお金の合計、「使った額」は出ていったお金の合計。
    // 差し引きの earning とは別に数える（賭けで勝っても負けても、両方に積み上がる）。
    // 結果はホストが DayManager でまとめて、全員へ同じ文字で配る。
    private long runEarned;
    private long runSpent;

    /// <summary>この回（Day1 から今まで）に稼いだ合計。サーバーでだけ正しい。</summary>
    public int RunEarned => (int)System.Math.Min(runEarned, int.MaxValue);

    /// <summary>この回（Day1 から今まで）に使った合計。サーバーでだけ正しい。</summary>
    public int RunSpent => (int)System.Math.Min(runSpent, int.MaxValue);

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            earning.Value = startEarning;
        }
    }

    public int GetEarning()
    {
        return earning.Value;
    }

    public void AddEarning(int amount)
    {
        if (!IsServer) return;
        earning.Value += amount;
        if (amount > 0) runEarned += amount;
    }

    public void SpendEarning(int amount)
    {
        if (!IsServer) return;
        earning.Value -= amount;
        if (amount > 0) runSpent += amount;
    }

    /// <summary>
    /// 共同口座から払ったが、個人の稼ぎ（earning）は減らさない支払いを「使った額」にだけ足す（サーバーのみ）。
    /// 家具・鍵・株・食材など。
    /// </summary>
    public void AddSpent(int amount)
    {
        if (!IsServer || amount <= 0) return;
        runSpent += amount;
    }

    /// <summary>賭け金をそのまま戻す（サーバーのみ）。稼ぎには数えず、使った額から引く。</summary>
    public void RefundSpent(int amount)
    {
        if (!IsServer || amount <= 0) return;
        earning.Value += amount;
        runSpent = System.Math.Max(0, runSpent - amount);
    }

    /// <summary>「もう一度」で Day1 に戻るとき、結果画面の数を 0 に戻す（サーバーのみ）。</summary>
    public void ServerResetRunStats()
    {
        if (!IsServer) return;
        runEarned = 0;
        runSpent = 0;
    }

    /// <summary>
    /// セーブから戻す（サーバーのみ）。所持金は稼ぎとして数えずに戻し、結果画面の数はそのまま入れる。
    /// </summary>
    public void ServerRestoreSaved(int savedEarning, int savedEarned, int savedSpent)
    {
        if (!IsServer) return;
        earning.Value += Mathf.Max(0, savedEarning);
        runEarned = Mathf.Max(0, savedEarned);
        runSpent = Mathf.Max(0, savedSpent);
    }

    /// <summary>接続中のプレイヤーの PlayerEarning を探す（サーバーのみ。見つからなければ null）。</summary>
    public static PlayerEarning ServerFind(ulong clientId)
    {
        NetworkManager nm = NetworkManager.Singleton;
        if (nm == null || !nm.IsServer) return null;
        if (!nm.ConnectedClients.TryGetValue(clientId, out var client) || client.PlayerObject == null) return null;
        return client.PlayerObject.GetComponent<PlayerEarning>();
    }

    /// <summary>そのプレイヤーの「使った額」に足す（サーバーのみ）。見つからなければ何もしない。</summary>
    public static void ServerAddSpent(ulong clientId, int amount)
    {
        PlayerEarning earning = ServerFind(clientId);
        if (earning != null) earning.AddSpent(amount);
    }
}
