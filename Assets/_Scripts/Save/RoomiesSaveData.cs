using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// セーブデータの中身。ホストの端末にJSONで1ファイル保存する。
///
/// 保存するのは「部屋の進行状況」だけ。
/// 誰が参加しているかは保存せず、続きから始めるときは**1人でも何人でも**始められる。
/// 参加者の所持金は**名前で覚えておき**、同じ名前の人が入ってきたら戻す。
///
/// `JsonUtility` で読み書きするので、フィールドは public、型は単純な物だけにする。
/// </summary>
[System.Serializable]
public class RoomiesSaveData
{
    /// <summary>この形式の版。読み込み時に合わなければ捨てる。</summary>
    public int version = CurrentVersion;
    public const int CurrentVersion = 1;

    /// <summary>保存した時刻（表示用。ISO 8601のUTC）。</summary>
    public string savedAtUtc = "";

    /// <summary>保存したときのホスト名（表示用）。</summary>
    public string hostName = "";

    [Header("進行")]
    public int day = 1;

    /// <summary>0=朝 / 1=夜。</summary>
    public int time;

    /// <summary>そのターンの残り秒。マイナスならターンの頭から始める。</summary>
    public float remainingSeconds = -1f;

    [Header("お金")]
    public int sharedMoney;

    /// <summary>次回家賃への上乗せ額（夜イベントなどの積み上がり）。</summary>
    public int rentSurcharge;

    /// <summary>最後に出発した館の依頼日。既存セーブの 0 は「未参加」と同じ。</summary>
    public int mansionJobUsedDay;

    public bool fridgeStocked;
    public bool fridgeBroken;
    public bool fridgePenaltyPending;
    public bool sleepyMorning;

    [Header("カジノ")]
    /// <summary>買った鍵の数（0〜2）。項目を足しただけなので、前のセーブでは 0 になる（版は上げない）。</summary>
    public int casinoKeysBought;

    /// <summary>エレベーターの鍵穴に挿した鍵の数（0〜2）。行ける階は 1 + この数。</summary>
    public int casinoKeysUsed;

    [Header("株トレード（部屋の PC）")]
    /// <summary>銘柄ごとの値段（GameBalance の並び）。項目を足しただけなので、前のセーブでは空（版は上げない。空なら最初の値段から）。</summary>
    public int[] stockPrices = new int[0];

    /// <summary>銘柄ごとの持ち株（共同）。</summary>
    public int[] stockHoldings = new int[0];

    /// <summary>銘柄ごとの、持ち株を買うのに払った額（手数料込み。損益の計算に使う）。</summary>
    public int[] stockCostBasis = new int[0];

    [Header("置いてある物")]
    public List<SavedFurniture> furniture = new List<SavedFurniture>();

    public List<SavedPlayerMoney> players = new List<SavedPlayerMoney>();

    /// <summary>セーブ選択画面に出す1行（「Day 2 夜 ／ ¥1,200」）。</summary>
    public string Summary =>
        $"Day {Mathf.Max(1, day)} {(time == 1 ? "夜" : "朝")}　／　共同口座 ¥{sharedMoney:N0}" +
        (furniture.Count > 0 ? $"　／　家具 {furniture.Count}個" : "");
}

/// <summary>置いてある家具1つ。カタログの番号と場所だけ覚える。</summary>
[System.Serializable]
public class SavedFurniture
{
    public int catalogIndex;
    public Vector3 position;
    public bool effectActive;

    /// <summary>向き（Y軸の角度）。家具は立っているので他の軸は覚えない。</summary>
    public float yaw;
}

/// <summary>参加者の所持金。名前で突き合わせる。</summary>
[System.Serializable]
public class SavedPlayerMoney
{
    public string name = "";
    public ulong steamId;
    public int earning;

    /// <summary>結果画面用：この回に稼いだ合計（古いセーブには無いので 0 から）。</summary>
    public int earned;

    /// <summary>結果画面用：この回に使った合計（古いセーブには無いので 0 から）。</summary>
    public int spent;

    /// <summary>当日の収支の基準（古いセーブは dayStartDay が 0）。</summary>
    public int dayStartEarning;
    public int dayStartDay;
}
