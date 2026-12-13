#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 効果音の音量テーブル `Resources/Audio/SfxLevels.asset` を作る／行を足すツール。
///
/// ・既にある行の値は残す（調整した音量を上書きしない）。
/// ・まだ無いキーだけ既定値で追加する。
/// ・音量の調整はこのツールではなく、できたアセットをインスペクターで開いて行う。
///
/// メニュー：Roomies/Audio/Rebuild Sfx Levels
/// </summary>
internal static class SfxLevelsBuilder
{
    private const string AssetPath = "Assets/Resources/Audio/SfxLevels.asset";

    // 既定値。2026/10/22時点の実測（新しい音源が既存より約10dB大きい）に合わせた目安。
    private static readonly (string key, float volume)[] Defaults =
    {
        ("player/footstep", 0.55f),
        ("player/jump", 0.70f),
        ("player/land", 0.70f),
        ("drop/light", 0.60f),
        ("drop/medium", 0.70f),
        ("drop/heavy", 0.85f),

        ("ui/confirm", 0.50f),
        ("ui/cancel", 0.50f),
        ("ui/emote", 0.50f),
        ("ui/lobby", 0.55f),
        ("ui/logo", 0.70f),

        ("money/gain", 1.00f),
        ("money/spend", 1.00f),

        ("day/morning", 0.60f),
        ("day/night", 0.60f),
        ("day/birds", 0.55f),
        ("day/gameover", 0.70f),

        ("night/trouble", 0.60f),
        ("night/lucky", 0.60f),
        ("night/peace", 0.55f),

        ("slot/spin", 0.50f),
        ("slot/stop", 0.45f),
        ("slot/win", 0.60f),
        ("slot/reel", 0.45f),
        ("slot/lose", 0.50f),
        ("slot/fever", 0.70f),

        ("blackjack/deal", 0.60f),
        ("blackjack/win", 0.70f),
        ("blackjack/lose", 0.60f),
        ("blackjack/push", 0.55f),
        ("blackjack/blackjack", 0.75f),

        ("delivery/complete", 0.50f),

        ("door/open", 0.60f),
        ("door/close", 0.55f),

        ("furniture/pickup", 0.50f),
        ("furniture/place", 0.60f),
        ("furniture/bounce", 0.70f),

        ("rent/paid", 0.70f),
        ("rent/failed", 0.80f),

        ("train/pass", 0.55f),

        ("police/siren", 0.70f),
        ("police/arrest", 0.80f),

        ("mining/hit", 0.60f),
        ("mining/break", 0.60f),
        ("mining/sale", 0.60f),
        ("mining/warning", 0.70f),

        // カジノ（計算で作った音。ArtSource/Casino/Audio/make_casino_sfx.py）
        ("casino/elevator_open", 0.55f),
        ("casino/elevator_close", 0.55f),
        ("casino/elevator_move", 0.45f),
        ("casino/elevator_ding", 0.55f),
        ("casino/elevator_button", 0.45f),
        ("casino/key_sold", 0.55f),
        ("casino/talk", 0.40f),
        ("casino/roulette_spin", 0.60f),
        ("casino/roulette_stop", 0.70f),
        ("casino/chip", 0.60f),
        ("casino/card", 0.60f),
        ("casino/dice", 0.70f),
        ("casino/win", 0.55f),
        ("casino/lose", 0.50f),
        ("casino/cash", 0.55f),
        ("casino/slot_start", 0.55f),
        ("casino/slot_reel", 0.35f),
        ("casino/slot_stopa", 0.60f),
        ("casino/slot_stopb", 0.60f),
        ("casino/slot_stopc", 0.65f),
        ("casino/slot_reach", 0.65f),
        ("casino/slot_reach_miss", 0.50f),
        ("casino/slot_lose", 0.35f),
        ("casino/slot_win_small", 0.50f),
        ("casino/slot_win_mid", 0.60f),
        ("casino/slot_win_big", 0.75f),
        ("casino/slot_jackpot", 0.85f),
        ("casino/slot_coin", 0.45f),
        ("casino/slot_tick", 0.35f),
        ("casino/chips_slide", 0.55f),
        // コンビニ（計算で作った音。ArtSource/Store/Audio/make_store_sfx.py）
        ("store/door_chime", 0.50f),
        ("store/door_slide", 0.35f),
        ("store/pick", 0.55f),
        ("store/putback", 0.45f),
        ("store/basket_full", 0.50f),
        ("store/putdown", 0.50f),
        ("store/scan", 0.45f),
        ("store/tick", 0.30f),
        ("store/register", 0.55f),
        ("store/coins", 0.50f),
        ("store/receipt", 0.40f),
        ("store/bag", 0.50f),
        ("store/timecard", 0.55f),
        ("store/job_good", 0.50f),
        ("store/job_miss", 0.45f),
        ("store/job_end", 0.55f),
        // 部屋の PC（ArtSource/Room/Audio/make_pc_sfx.py）
        ("pc/open", 0.45f),
        ("pc/close", 0.40f),
        ("pc/click", 0.35f),
    };

    [MenuItem("Roomies/Audio/Rebuild Sfx Levels")]
    private static void Rebuild()
    {
        System.IO.Directory.CreateDirectory("Assets/Resources/Audio");

        var levels = AssetDatabase.LoadAssetAtPath<SfxLevels>(AssetPath);
        bool created = levels == null;

        if (created)
        {
            levels = ScriptableObject.CreateInstance<SfxLevels>();
            AssetDatabase.CreateAsset(levels, AssetPath);
        }

        var existing = (levels.entries ?? new SfxLevels.Entry[0])
            .Where(e => e != null && !string.IsNullOrEmpty(e.key))
            .ToDictionary(e => e.key, e => e);

        var result = new List<SfxLevels.Entry>();
        int added = 0;

        foreach ((string key, float volume) in Defaults)
        {
            if (existing.TryGetValue(key, out SfxLevels.Entry entry))
            {
                result.Add(entry);      // 調整済みの値は残す
                existing.Remove(key);
            }
            else
            {
                result.Add(new SfxLevels.Entry { key = key, volume = volume });
                added++;
            }
        }

        // 表に手で足した行も消さずに後ろへ残す
        result.AddRange(existing.Values);

        levels.entries = result.ToArray();
        EditorUtility.SetDirty(levels);
        AssetDatabase.SaveAssets();

        Debug.Log($"[Audio] 音量テーブルを更新しました（{(created ? "新規作成" : "更新")}・追加 {added} 行） → {AssetPath}");
        Selection.activeObject = levels;
    }
}
#endif
