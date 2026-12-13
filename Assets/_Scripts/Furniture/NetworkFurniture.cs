using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

/// <summary>
/// マルチ同期される家具。サーバーが Spawn し、catalogIndex を同期する。
/// 各クライアントはインデックスから共有カタログを引いて同じ見た目・効果を復元する。
/// 効果の有効/無効（翌朝から）も NetworkVariable で同期する。
///
/// このコンポーネントは「NetworkFurniture プレハブ」に付ける：
///   空GameObject + NetworkObject + NetworkFurniture
/// 見た目（仮ブロック）は実行時に子として生成する。
/// </summary>
[RequireComponent(typeof(NetworkObject), typeof(NetworkTransform))]
public class NetworkFurniture : NetworkBehaviour
{
    private readonly NetworkVariable<int> catalogIndex =
        new NetworkVariable<int>(-1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    private readonly NetworkVariable<bool> effectActive =
        new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    private readonly NetworkVariable<bool> isHeld =
        new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    private readonly NetworkVariable<ulong> holderClientId =
        new NetworkVariable<ulong>(ulong.MaxValue, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    private readonly NetworkVariable<ulong> holderPlayerObjectId =
        new NetworkVariable<ulong>(ulong.MaxValue, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    [SerializeField] private LayerMask placementSurfaceMask = 1 << 7;
    private Vector3 lastSafePosition;
    private float lastSafeYaw;
    private bool built;
    private PlacedFurniture placed;
    private Collider[] furnitureColliders;
    private float disconnectCheckTimer;

    public bool IsHeld => isHeld.Value;
    public int CatalogIndex => catalogIndex.Value;
    public bool EffectActive => effectActive.Value;
    public Vector3 SavePosition => isHeld.Value || dropping ? lastSafePosition : transform.position;
    public float SaveYaw => isHeld.Value || dropping ? lastSafeYaw : transform.eulerAngles.y;

    // ---- 手を離したら物理で落ちて置かれる（2026/12/14）----
    [Header("手を離したときの落下")]
    [Tooltip("この速さより遅くなったら止まったとみなす（m/s）")]
    [SerializeField, Min(0.01f)] private float settleSpeed = .12f;
    [Tooltip("止まったとみなすまでの時間（秒）")]
    [SerializeField, Min(0f)] private float settleTime = .25f;
    [Tooltip("落ちはじめてから、必ず止めるまでの時間（秒）")]
    [SerializeField, Min(.5f)] private float dropTimeout = 4f;
    [Tooltip("落ちはじめた所からこれ以上下へ落ちたら、元の場所へ戻す（m）")]
    [SerializeField, Min(1f)] private float fallLimit = 12f;
    private Rigidbody body;
    private bool dropping;
    private float dropStarted, settledFor;
    private Vector3 dropOrigin;

    // ---- 持っている人の画面だけ、見た目を手元に固定する（カクつき対策）----
    private Transform visualRoot;
    private bool visualMoved;
    private Bounds localBounds;
    private bool localBoundsReady;

    /// <summary>家具の見た目の大きさ（ルートの向きで見た箱。中心はルートからのずれ）。</summary>
    public Bounds LocalBounds
    {
        get
        {
            if (!localBoundsReady) ComputeLocalBounds();
            return localBounds;
        }
    }

    public bool IsDropping => dropping;

    private void ComputeLocalBounds()
    {
        var rs = GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) { localBounds = new Bounds(Vector3.up * .25f, Vector3.one * .5f); localBoundsReady = true; return; }
        var toLocal = transform.worldToLocalMatrix;
        bool first = true;
        foreach (var r in rs)
        {
            var lb = r.localBounds;
            var m = toLocal * r.transform.localToWorldMatrix;
            for (int i = 0; i < 8; i++)
            {
                var c = lb.center + Vector3.Scale(lb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                var p = m.MultiplyPoint3x4(c);
                if (first) { localBounds = new Bounds(p, Vector3.zero); first = false; } else localBounds.Encapsulate(p);
            }
        }
        localBoundsReady = true;
    }

    /// <summary>持っている人の画面だけ：見た目を、手元で計算した位置と向きに置く。</summary>
    public void ApplyLocalHeldPose(Vector3 position, float yaw)
    {
        if (visualRoot == null) visualRoot = transform.Find("Visual");
        if (visualRoot == null) return;
        visualMoved = true;
        visualRoot.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
    }

    public void ClearLocalHeldPose()
    {
        if (!visualMoved || visualRoot == null) return;
        visualRoot.localPosition = Vector3.zero;
        visualRoot.localRotation = Quaternion.identity;
        visualMoved = false;
    }
    public string DisplayName
    {
        get
        {
            FurnitureItem item = FurnitureCatalog.Get(catalogIndex.Value);
            return item != null ? item.displayName : "家具";
        }
    }

    public bool IsHeldBy(ulong clientId)
    {
        return isHeld.Value && holderClientId.Value == clientId;
    }

    public float BoundingRadius
    {
        get
        {
            Bounds bounds = GetVisualBounds();
            return Mathf.Max(bounds.extents.x, bounds.extents.z);
        }
    }

    public override void OnNetworkSpawn()
    {
        if (IsServer) { lastSafePosition = transform.position; lastSafeYaw = transform.eulerAngles.y; }
        catalogIndex.OnValueChanged += OnIndexChanged;
        effectActive.OnValueChanged += OnActiveChanged;
        isHeld.OnValueChanged += OnHeldChanged;

        if (catalogIndex.Value >= 0) BuildVisual(catalogIndex.Value);
        ApplyHeldState(isHeld.Value);
    }

    public override void OnNetworkDespawn()
    {
        catalogIndex.OnValueChanged -= OnIndexChanged;
        effectActive.OnValueChanged -= OnActiveChanged;
        isHeld.OnValueChanged -= OnHeldChanged;
    }

    // ---- サーバー操作 ----

    /// <summary>サーバーがSpawn直後に呼ぶ。カタログindexを同期。</summary>
    public void ServerSetIndex(int index)
    {
        if (!IsServer) return;
        catalogIndex.Value = index;
    }

    /// <summary>サーバーが朝に呼ぶ。効果を有効化（全員に同期）。</summary>
    public void ServerActivateEffect()
    {
        if (!IsServer) return;
        effectActive.Value = true;
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void PickupServerRpc(
        ulong playerObjectId,
        RpcParams rpcParams = default)
    {
        if (isHeld.Value || !TryGetRequestingPlayer(
                playerObjectId,
                rpcParams.Receive.SenderClientId,
                out NetworkObject playerObject))
            return;

        if (Vector3.Distance(playerObject.transform.position, transform.position) > 4f)
        {
            Debug.LogWarning("[Furniture] 遠すぎる家具の持ち上げ要求を拒否しました。");
            return;
        }

        lastSafePosition = transform.position;
        lastSafeYaw = transform.eulerAngles.y;
        holderClientId.Value = rpcParams.Receive.SenderClientId;
        holderPlayerObjectId.Value = playerObjectId;
        isHeld.Value = true;
        ApplyHeldState(true);
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void CancelPickupServerRpc(RpcParams rpcParams = default)
    {
        ServerCancelPickup(rpcParams.Receive.SenderClientId);
    }

    private void ServerCancelPickup(ulong clientId)
    {
        if (!IsServer || !IsHeldBy(clientId)) return;
        transform.SetPositionAndRotation(lastSafePosition, Quaternion.Euler(0f, lastSafeYaw, 0f));
        isHeld.Value = false;
        holderClientId.Value = ulong.MaxValue;
        holderPlayerObjectId.Value = ulong.MaxValue;
        ApplyHeldState(false);
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void UpdateHeldTransformServerRpc(
        Vector3 requestedPosition,
        float requestedYaw,
        RpcParams rpcParams = default)
    {
        if (!IsValidHolder(rpcParams.Receive.SenderClientId)) return;
        if (!IsFinite(requestedPosition) || !float.IsFinite(requestedYaw)) return;
        if (!TryGetHolderPlayer(out NetworkObject playerObject)) return;

        Vector3 offset = requestedPosition - playerObject.transform.position;
        if (offset.sqrMagnitude > 20.25f)
            requestedPosition = playerObject.transform.position + offset.normalized * 4.5f;

        transform.SetPositionAndRotation(
            requestedPosition,
            Quaternion.Euler(0f, requestedYaw, 0f));
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void DropServerRpc(
        Vector3 requestedPosition,
        float requestedYaw,
        RpcParams rpcParams = default)
    {
        if (!IsValidHolder(rpcParams.Receive.SenderClientId)) return;
        if (!IsFinite(requestedPosition) || !float.IsFinite(requestedYaw)) return;
        if (!TryGetHolderPlayer(out NetworkObject playerObject)) return;

        Vector3 offset = requestedPosition - playerObject.transform.position;
        if (offset.sqrMagnitude > 20.25f)
            requestedPosition = playerObject.transform.position + offset.normalized * 4.5f;

        // 手を離した高さから、物理で下に落とす（着いた面に止まったら固定する）
        transform.SetPositionAndRotation(
            requestedPosition,
            Quaternion.Euler(0f, requestedYaw, 0f));

        isHeld.Value = false;
        holderClientId.Value = ulong.MaxValue;
        holderPlayerObjectId.Value = ulong.MaxValue;
        ApplyHeldState(false);
        StartFall();
    }

    private void StartFall()
    {
        if (!IsServer) return;
        if (body == null) body = GetComponent<Rigidbody>();
        if (body == null) body = gameObject.AddComponent<Rigidbody>();
        var b = LocalBounds;
        body.mass = Mathf.Clamp(b.size.x * b.size.y * b.size.z * 40f, 2f, 80f);
        body.constraints = RigidbodyConstraints.FreezeRotation;   // 倒れずにまっすぐ落ちる
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.isKinematic = false;
        body.useGravity = true;
        body.linearVelocity = Vector3.zero;
        dropping = true;
        dropStarted = Time.time;
        settledFor = 0f;
        dropOrigin = transform.position;
        if (placed != null) placed.SetMoving(true);
    }

    private void FixedUpdate()
    {
        if (!IsServer || !dropping || body == null) return;
        if (transform.position.y < dropOrigin.y - fallLimit)
        {
            // 床の外へ落ちた：元の場所へ戻す
            FinishFall(lastSafePosition, lastSafeYaw);
            return;
        }
        settledFor = body.linearVelocity.magnitude < settleSpeed ? settledFor + Time.fixedDeltaTime : 0f;
        if (settledFor >= settleTime || Time.time - dropStarted > dropTimeout)
            FinishFall(transform.position, transform.eulerAngles.y);
    }

    private void FinishFall(Vector3 position, float yaw)
    {
        dropping = false;
        if (body != null) { body.linearVelocity = Vector3.zero; body.isKinematic = true; }
        transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        lastSafePosition = position;
        lastSafeYaw = yaw;
        if (placed != null) placed.SetMoving(false);
        LandedRpc(position);
    }

    [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
    private void LandedRpc(Vector3 position)
    {
        GameAudio.PlayAt("furniture/place", position);
    }

    // ---- 同期コールバック ----

    private void OnIndexChanged(int oldValue, int newValue)
    {
        if (newValue >= 0) BuildVisual(newValue);
    }

    private void OnActiveChanged(bool oldValue, bool newValue)
    {
        if (placed != null) placed.SetEffectActive(newValue);
    }

    private void OnHeldChanged(bool oldValue, bool newValue)
    {
        // 持ち上げの音（家具の位置から鳴らす）。置いた音は落ちて着いたときに鳴らす（LandedRpc）
        if (newValue && !oldValue)
            GameAudio.PlayAt("furniture/pickup", transform.position);
        if (!newValue) ClearLocalHeldPose();

        ApplyHeldState(newValue);
    }

    // ---- 見た目・効果の構築 ----

    private void BuildVisual(int index)
    {
        if (built) return;
        var item = FurnitureCatalog.Get(index);
        if (item == null) return;
        built = true;

        GameObject visual;
        if (item.prefab != null)
        {
            visual = Instantiate(item.prefab, transform);
            visual.name = "Visual";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
        }
        else
        {
            visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visual.name = "Visual";
            visual.transform.SetParent(transform, false);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localScale = item.placeholderSize;
            SetColor(visual.GetComponent<Renderer>(), item.placeholderColor);
        }

        // 効果ホルダ（Room判定・FurnitureEffectManager登録はPlacedFurnitureが行う）
        placed = GetComponent<PlacedFurniture>();
        if (placed == null) placed = gameObject.AddComponent<PlacedFurniture>();
        placed.itemId      = item.id;
        placed.displayName = item.displayName;
        placed.effect      = item.effect;
        placed.effectValue = item.effectValue;
        placed.SetEffectActive(effectActive.Value);
        placed.SetMoving(isHeld.Value);

        furnitureColliders = GetComponentsInChildren<Collider>(true);
        visualRoot = visual.transform;
        localBoundsReady = false;
        ApplyHeldState(isHeld.Value);
        gameObject.name = "Furniture_" + item.id;
    }

    private void Update()
    {
        if (!IsServer || !isHeld.Value) return;

        disconnectCheckTimer += Time.deltaTime;
        if (disconnectCheckTimer < 0.5f) return;
        disconnectCheckTimer = 0f;

        if (!TryGetHolderPlayer(out _))
        {
            transform.position = lastSafePosition;
            isHeld.Value = false;
            holderClientId.Value = ulong.MaxValue;
            holderPlayerObjectId.Value = ulong.MaxValue;
            ApplyHeldState(false);
        }
    }

    private void ApplyHeldState(bool held)
    {
        if (furnitureColliders == null || furnitureColliders.Length == 0)
            furnitureColliders = GetComponentsInChildren<Collider>(true);

        foreach (Collider furnitureCollider in furnitureColliders)
        {
            if (furnitureCollider != null)
                furnitureCollider.enabled = !held;
        }

        if (placed != null) placed.SetMoving(held || dropping);
        // 持ち上げたら落下を止める（落ちている途中で持ってもよい）
        if (held && IsServer && body != null) { dropping = false; body.isKinematic = true; }
    }

    private bool TryGetRequestingPlayer(
        ulong playerObjectId,
        ulong senderClientId,
        out NetworkObject playerObject)
    {
        playerObject = null;
        if (NetworkManager.Singleton == null) return false;

        if (!NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(
                playerObjectId,
                out playerObject))
            return false;

        return playerObject.OwnerClientId == senderClientId;
    }

    private bool TryGetHolderPlayer(out NetworkObject playerObject)
    {
        playerObject = null;
        return NetworkManager.Singleton != null &&
               NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(
                   holderPlayerObjectId.Value,
                   out playerObject) &&
               playerObject.OwnerClientId == holderClientId.Value;
    }

    private bool IsValidHolder(ulong senderClientId)
    {
        return isHeld.Value && holderClientId.Value == senderClientId;
    }

    /// <summary>
    /// いまの位置から真下の床を探して、その上に載せ直す（サーバーのみ）。
    /// 買った家具が配達地点の高さのまま床に埋まるのを防ぐ。
    /// </summary>
    public void ServerRelease()
    {
        if (!IsServer || !isHeld.Value) return;
        transform.position = SnapPositionToGround(transform.position, null);
        isHeld.Value = false;
        holderClientId.Value = ulong.MaxValue;
        holderPlayerObjectId.Value = ulong.MaxValue;
        ApplyHeldState(false);
    }

    public void ServerPlaceOnGround()
    {
        if (!IsServer) return;
        transform.position = SnapPositionToGround(transform.position, null);
    }

    private Vector3 SnapPositionToGround(
        Vector3 requestedPosition,
        NetworkObject playerObject)
    {
        float bottomOffset = GetBottomOffset();
        Vector3 origin = requestedPosition + Vector3.up * 2.5f;
        RaycastHit[] hits = Physics.RaycastAll(
            origin,
            Vector3.down,
            8f,
            placementSurfaceMask | (1 << 0),
            QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider == null) continue;
            if (hit.collider.transform.IsChildOf(transform)) continue;
            if (playerObject != null &&
                hit.collider.transform.IsChildOf(playerObject.transform))
                continue;
            // Default レイヤーは購入家具だけを受け入れる。プレイヤーや小物を床と誤認しない。
            if ((placementSurfaceMask.value & (1 << hit.collider.gameObject.layer)) == 0)
            {
                var supportingFurniture = hit.collider.GetComponentInParent<NetworkFurniture>();
                if (supportingFurniture == null || supportingFurniture == this || supportingFurniture.IsHeld)
                    continue;
            }
            if (Vector3.Dot(hit.normal, Vector3.up) < 0.45f) continue;

            lastSafePosition = new Vector3(
                requestedPosition.x,
                hit.point.y + bottomOffset + 0.01f,
                requestedPosition.z);
            return lastSafePosition;
        }

        return lastSafePosition;
    }

    private float GetBottomOffset()
    {
        Bounds bounds = GetVisualBounds();
        return Mathf.Max(0.05f, transform.position.y - bounds.min.y);
    }

    private Bounds GetVisualBounds()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
            return new Bounds(transform.position, Vector3.one * 0.5f);

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    private static bool IsFinite(Vector3 value)
    {
        return float.IsFinite(value.x) &&
               float.IsFinite(value.y) &&
               float.IsFinite(value.z);
    }

    private static void SetColor(Renderer r, Color c)
    {
        if (r == null) return;
        var m = r.material;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color"))     m.SetColor("_Color", c);
        m.color = c;
    }
}
