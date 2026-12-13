#if UNITY_EDITOR
/// <summary>
/// 窓の部屋のメニューを batchmode から呼ぶ入口（-executeMethod は public の static を呼ぶ）。中身はメニューと同じ。
/// Unity.exe -batchmode -projectPath D:\Bonchan\Roomies_save -executeMethod RoomiesInteriorBatch.HousesAndShops -quit -logFile 〜
/// （PoliceStation・CaptureShots も同じ。撮影は描画が要るので -nographics を付けない）
/// </summary>
public static class RoomiesInteriorBatch
{
    public static void HousesAndShops() => RoomiesInteriorMapping.ApplyOthers();
    public static void PoliceStation() => RoomiesInteriorMapping.ApplyPolice();
    public static void CaptureShots() => RoomiesInteriorShots.Capture();
}
#endif
