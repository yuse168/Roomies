using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// トラックの荷台の目印（2026/12/14）。配達のトラック（DeliveryTruck）と館のトラック（MansionTruck）の根元に付ける。
/// ここに付いた当たり判定にぶつかっても、運ぶ物（DeliveryItem）の値段は下げない。
/// 荷台の中（bedZone の範囲）で、運ぶ物どうしがぶつかったときも下げない（積み重ねて置くと減っていたため）。
/// 落とした・投げたときに地面や壁へ当たったときは、これまでどおり下げる。
/// </summary>
public class CargoBed : MonoBehaviour
{
    [Tooltip("荷台の中を表すトリガー（積んだかどうかの判定に使っている物と同じ）")]
    [SerializeField] private Collider bedZone;

    private static readonly List<CargoBed> all = new();

    private void OnEnable() => all.Add(this);
    private void OnDisable() => all.Remove(this);

    public bool Contains(Vector3 point) => bedZone != null && bedZone.bounds.Contains(point);

    /// <summary>この位置がどれかの荷台の中か。</summary>
    public static bool InAnyBed(Vector3 point)
    {
        for (int i = 0; i < all.Count; i++)
            if (all[i] != null && all[i].Contains(point)) return true;
        return false;
    }

    /// <summary>このぶつかりは荷台によるものか（荷台そのもの、または荷台の中で運ぶ物どうし）。</summary>
    public static bool IsCargoContact(Collision collision, Vector3 selfPosition)
    {
        var other = collision.collider;
        if (other == null) return false;
        if (other.GetComponentInParent<CargoBed>() != null) return true;
        return other.GetComponentInParent<DeliveryItem>() != null && InAnyBed(selfPosition);
    }

#if UNITY_EDITOR
    public void EditorSetZone(Collider zone) => bedZone = zone;
#endif
}
