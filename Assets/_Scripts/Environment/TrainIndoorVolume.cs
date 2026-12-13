using System.Collections.Generic;
using UnityEngine;

/// <summary>建物内の電車音を抑える範囲。ローカルの AudioListener の位置で判定する。</summary>
[RequireComponent(typeof(BoxCollider))]
public sealed class TrainIndoorVolume : MonoBehaviour
{
    private static readonly HashSet<TrainIndoorVolume> Active = new();
    private BoxCollider area;
    private void OnEnable() { area = GetComponent<BoxCollider>(); Active.Add(this); }
    private void OnDisable() { Active.Remove(this); }
    public static bool Contains(Vector3 position)
    {
        foreach (var volume in Active)
            if (volume != null && volume.area != null && volume.area.enabled && volume.area.bounds.Contains(position)) return true;
        return false;
    }
}
