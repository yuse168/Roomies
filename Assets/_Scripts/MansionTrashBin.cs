using UnityEngine;

public sealed class MansionTrashBin : MonoBehaviour
{
    private void OnTriggerStay(Collider other)
    {
        var job = MansionJob.Instance;
        if (job == null || !job.IsServer || !job.Working) return;
        job.ServerDispose(other.GetComponentInParent<DeliveryItem>());
    }
}