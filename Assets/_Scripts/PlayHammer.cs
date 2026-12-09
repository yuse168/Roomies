using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

// 持ち運びと位置同期は CarryableObject が担当する。
[RequireComponent(typeof(CarryableObject))]
public class PlayHammer : NetworkBehaviour
{
    [Header("振る設定")]
    [SerializeField, Min(0.5f)] private float swingInterval = 1.2f;
    [SerializeField, Min(0.1f)] private float reach = 2f;
    [SerializeField, Range(0f, 180f)] private float halfAngle = 55f;
    [SerializeField, Min(0f)] private float knockbackSpeed = 3f;
    [SerializeField, Min(0f)] private float upwardSpeed = 1f;
    [SerializeField, Min(0.5f)] private float targetProtection = 1.5f;
    [SerializeField, Min(0.05f)] private float swingDuration = 0.3f;
    [SerializeField] private Transform visual;

    private CarryableObject carry;
    private double nextSwingTime;
    private readonly Dictionary<ulong, double> protectedUntil = new Dictionary<ulong, double>();
    private Coroutine swingAnimation;
    private Quaternion visualRestRotation;

    private void Awake()
    {
        carry = GetComponent<CarryableObject>();
        if (visual != null) visualRestRotation = visual.localRotation;
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void SwingServerRpc(RpcParams rpcParams = default)
    {
        if (!IsServer || carry == null || !carry.IsHeldBy(rpcParams.Receive.SenderClientId)) return;
        if (!NetworkManager.ConnectedClients.TryGetValue(rpcParams.Receive.SenderClientId, out var client)) return;
        NetworkObject attacker = client.PlayerObject;
        if (attacker == null || !attacker.IsSpawned) return;
        double now = NetworkManager.ServerTime.Time;
        if (!CanSwing(now, nextSwingTime)) return;
        nextSwingTime = now + Mathf.Max(0.5f, swingInterval);

        NetworkObject nearest = null;
        float nearestDistance = float.PositiveInfinity;
        Vector3 origin = attacker.transform.position;
        Vector3 forward = attacker.transform.forward;
        foreach (NetworkObject candidate in NetworkManager.SpawnManager.SpawnedObjectsList)
        {
            if (candidate == attacker || !candidate.IsPlayerObject || !candidate.IsSpawned) continue;
            if (candidate.GetComponent<PlayerMovement>() == null) continue;
            if (protectedUntil.TryGetValue(candidate.NetworkObjectId, out double until) && now < until) continue;
            Vector3 offset = candidate.transform.position - origin;
            if (!IsInReach(offset, forward, reach, halfAngle)) continue;
            if (!HasLineOfSight(origin + Vector3.up, candidate.transform.position + Vector3.up,
                    attacker.transform, candidate.transform)) continue;
            float distance = offset.sqrMagnitude;
            if (distance >= nearestDistance) continue;
            nearestDistance = distance;
            nearest = candidate;
        }

        ulong targetId = ulong.MaxValue;
        Vector3 impulse = Vector3.zero;
        if (nearest != null)
        {
            targetId = nearest.NetworkObjectId;
            protectedUntil[targetId] = now + Mathf.Max(0.5f, targetProtection);
            Vector3 direction = Vector3.ProjectOnPlane(nearest.transform.position - origin, Vector3.up).normalized;
            impulse = direction * Mathf.Max(0f, knockbackSpeed) + Vector3.up * Mathf.Max(0f, upwardSpeed);
        }
        SwingResultRpc(targetId, impulse);
    }

    [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
    private void SwingResultRpc(ulong targetId, Vector3 impulse)
    {
        if (visual != null)
        {
            if (swingAnimation != null) StopCoroutine(swingAnimation);
            visual.localRotation = visualRestRotation;
            swingAnimation = StartCoroutine(AnimateSwing());
        }
        if (targetId == ulong.MaxValue || NetworkManager == null) return;
        if (NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(targetId, out NetworkObject target))
            target.GetComponent<PlayerMovement>()?.ApplyKnockback(impulse);
    }

    private IEnumerator AnimateSwing()
    {
        float elapsed = 0f;
        float duration = Mathf.Max(0.05f, swingDuration);
        while (elapsed < duration && visual != null)
        {
            elapsed += Time.deltaTime;
            float angle = Mathf.Sin(Mathf.Clamp01(elapsed / duration) * Mathf.PI) * -70f;
            visual.localRotation = visualRestRotation * Quaternion.Euler(angle, 0f, 0f);
            yield return null;
        }
        if (visual != null) visual.localRotation = visualRestRotation;
        swingAnimation = null;
    }

    public static bool CanSwing(double now, double nextTime) => now >= nextTime;

    private static bool HasLineOfSight(Vector3 origin, Vector3 target, Transform attacker, Transform victim)
    {
        foreach (var hit in Physics.RaycastAll(origin, target - origin, Vector3.Distance(origin, target), ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider == null || hit.collider.transform.IsChildOf(attacker) || hit.collider.transform.IsChildOf(victim)) continue;
            return false;
        }
        return true;
    }

    public static bool IsInReach(Vector3 offset, Vector3 forward, float reach, float halfAngle)
    {
        Vector3 flatOffset = Vector3.ProjectOnPlane(offset, Vector3.up);
        Vector3 flatForward = Vector3.ProjectOnPlane(forward, Vector3.up);
        if (offset.sqrMagnitude > reach * reach || flatOffset.sqrMagnitude < 0.0001f || flatForward.sqrMagnitude < 0.0001f)
            return false;
        return Vector3.Angle(flatForward, flatOffset) <= halfAngle;
    }
}
