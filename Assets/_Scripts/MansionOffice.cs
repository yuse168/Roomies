using UnityEngine;
using Unity.Netcode;

/// <summary>町の受付から家と同じ投票へ参加する。投票状態は MansionJob だけが持つ。</summary>
[RequireComponent(typeof(NetworkObject), typeof(BoxCollider))]
public sealed class MansionOffice : HomeAppliance
{
    public static MansionOffice Instance { get; private set; }
    [SerializeField] private string prompt = "館へ出発　参加／取り消し";
    public override string Label => prompt;
    public override bool CanInteract() => IsSpawned && MansionJob.Instance != null && MansionJob.Instance.CanInteract();
    public override void Interact()
    {
        if (CanInteract()) MansionJob.Instance.Interact();
    }

    public override void OnNetworkSpawn() => Instance = this;
    public override void OnNetworkDespawn()
    {
        if (Instance == this) Instance = null;
    }

    public bool NearCounter(ulong clientId) => IsSpawned && ServerIsNear(clientId);
}
