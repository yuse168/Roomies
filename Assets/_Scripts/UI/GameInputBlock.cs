using UnityEngine;

/// <summary>
/// 画面いっぱいの演出の間、自分の操作を止めるための札（自分の画面で判定。館への移動中も共有状態を読んで止める）。
///  ・<see cref="Movement"/>：移動・視点・操作をすべて止める（導入コミックの間）
///  ・<see cref="Interact"/>：E・F などの「使う」操作だけ止める（貧乏神ずもうの間。歩く・跳ぶはできる）
/// 立てる側（IntroComicUI・BinbouSumoClient）が SetXxx で立てて、終わったら下ろす。
/// 読む側は PlayerMovement・PlayerInteract（EscMenuUI.IsOpen などと同じ並び）。
/// </summary>
public static class GameInputBlock
{
    private static bool comic;
    private static bool sumo;
    private static bool casinoMenu;

    /// <summary>移動・視点・操作をすべて止めるか。</summary>
    public static bool Movement => comic || casinoMenu || MansionJob.Moving;

    /// <summary>「使う」操作（E・F・左クリックで掘るなど）を止めるか。</summary>
    public static bool Interact => comic || sumo || casinoMenu || MansionJob.Moving;

    public static void SetCasinoMenu(bool on) => casinoMenu = on;
    public static void SetComic(bool on) => comic = on;
    public static void SetSumo(bool on) => sumo = on;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        comic = false;
        sumo = false;
        casinoMenu = false;
    }
}
