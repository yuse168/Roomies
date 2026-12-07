using TMPro;
using UnityEngine;

/// <summary>Editor-placed label in GameRoomUI, no network state in the UI scene.</summary>
public sealed class MansionJobUI : MonoBehaviour
{
    [SerializeField] private TMP_Text status;
    private void Update()
    {
        if (status == null) return;
        var job = MansionJob.Instance;
        status.text = job != null && job.IsSpawned ? job.Status : "";
    }
}