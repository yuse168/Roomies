#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

internal static partial class RoomiesCasinoArt
{
    /// <summary>
    /// 店の人の形だけを作り直す（2026/12/08）。カジノ（clerk）とコンビニ（clerk_store）の 2 つ。
    /// メッシュは CasinoMeshes.asset の中で置き換わるので、プレハブ（CasinoClerk・StoreClerk）とシーンの参照はそのまま。
    /// ほかのギミックのプレハブは作り直さない（2 Build Gimmick Prefabs を実行しなくてよい）。
    /// </summary>
    [MenuItem("Roomies/Casino/Rebuild Clerk Shapes")]
    internal static void RebuildClerkShapes()
    {
        Begin();
        var casino = Clerk();
        var store = Clerk("clerk_store", "coral", "coral", "coral_dark");
        End();
        Debug.Log($"[Casino] clerk shapes rebuilt: casino {Triangles(casino)} tris, store {Triangles(store)} tris");
    }
}
#endif
