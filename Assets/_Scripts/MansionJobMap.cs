using Unity.Netcode;
using UnityEngine;

public sealed class MansionJobMap : MonoBehaviour
{
    [SerializeField] private Transform entry;
    [SerializeField] private Transform exit;
    [SerializeField] private BoxCollider truckBed;
    [SerializeField] private DeliveryItem[] items;
    [SerializeField] private DeliveryItem[] trash;
    [SerializeField, Min(1)] private float exitDistance = 5;
    public Transform Entry => entry;
    public DeliveryItem[] Items => items;
    public bool InTruck(Vector3 p) => truckBed.bounds.Contains(p);
    public bool IsTrash(DeliveryItem item) => System.Array.IndexOf(trash, item) >= 0;
    public bool NearExit(ulong id) => NetworkManager.Singleton.ConnectedClients.TryGetValue(id, out var c) &&
        c.PlayerObject != null && (c.PlayerObject.transform.position - exit.position).sqrMagnitude <= exitDistance * exitDistance;
}