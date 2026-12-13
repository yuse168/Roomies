using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Netcode;
using TMPro;

public class PlayerInteract : NetworkBehaviour
{
    [Header("インタラクト設定")]
    public float interactDistance = 3f;
    public Transform cameraTransform;

    [Header("UI")]
    public TextMeshProUGUI interactText;
    private PlayerMovement playerMovement;

    [Header("持つ設定")]
    public float holdDistance = 2f;
    public float holdRightOffset = 0f;
    public float holdDownOffset = 0.4f;
    public float holdRadius = 0.35f;
    public float wallOffset = 0.25f;
    public float minHoldHeightFromGround = 0.6f;

    [Header("壁・床判定")]
    public LayerMask holdBlockMask;

    private CarryableObject heldObject;
    public CarryableObject HeldObject => heldObject;
    /// <summary>この画面で操作している自分（持ち物の見え方を手元に固定するのに使う）。</summary>
    public static PlayerInteract Local { get; private set; }
    private CarryableObject handPosed;
    public bool HasHeldFurniture => heldFurniture != null;
    private NetworkFurniture heldFurniture;
    private SmugglingPlayer smugglingPlayer;
    private PlayerNameDisplay playerNameDisplay;
    private PlayerEarning playerEarning;
    private float objectPickupPendingUntil;
    private float furnitureYawOffset;
    private float furniturePickupPendingUntil;
    private float furnitureNextSyncTime;

    // インタラクト表示チップ（InteractTextを包む角丸背景）とクロスヘア
    private GameObject interactChip;
    private UnityEngine.UI.Graphic crosshair;
    private Vector3 crosshairBaseScale = Vector3.one;

    // クロスヘアの色（通常時 / 対象あり）
    private static readonly Color CrosshairIdle   = new Color(1f, 1f, 1f, 0.5f);
    private static readonly Color CrosshairActive = new Color(1f, 0.62f, 0.12f);

    void Start()
    {
        if (!IsOwner) return;

        Local = this;
        smugglingPlayer = GetComponent<SmugglingPlayer>();
        playerNameDisplay = GetComponent<PlayerNameDisplay>();
        playerEarning = GetComponent<PlayerEarning>();

        // 自分のプレハブ内から探す
        // （GameObject.Findだと他プレイヤーのプレハブのUIを掴む可能性がある）
        foreach (var t in GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            if (t.gameObject.name == "InteractText")
            {
                interactText = t;
                break;
            }
        }

        // フォールバック：シーン側に置かれている場合
        if (interactText == null)
        {
            GameObject uiObject = GameObject.Find("InteractText");
            if (uiObject != null) interactText = uiObject.GetComponent<TextMeshProUGUI>();
        }

        if (interactText != null)
        {
            // 角丸チップに載せ替えて、表示切り替えはチップごと行う
            interactChip = UITheme.BuildInteractChip(interactText);
            interactChip.SetActive(false);
        }
        else
        {
            Debug.LogWarning("InteractText が見つかりません");
        }

        // クロスヘア（対象に照準が合うと色が変わる）
        foreach (var g in GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
        {
            if (g.gameObject.name == "Crosshair")
            {
                crosshair = g;
                crosshairBaseScale = g.transform.localScale;
                g.color = CrosshairIdle;
                break;
            }
        }
    }

    void Update()
    {
        if (!IsOwner) return;

        if (EscMenuUI.IsOpen || CharacterCloset.IsOpen || RoomComputerUI.IsOpen || GameInputBlock.Interact)
        {
            SetInteractVisible(false);
            return;
        }

        // エモートの三人称の視点の間は、案内も操作も出さない（カメラが体の外にあり、狙った物と違う物に当たるため）。
        // E・F などを押すと PlayerMovement がエモートを止め、一人称に戻ってから使える
        if (playerMovement == null) playerMovement = GetComponent<PlayerMovement>();
        if (playerMovement != null && playerMovement.IsEmoteCameraActive)
        {
            SetInteractVisible(false);
            return;
        }

        if (smugglingPlayer != null && smugglingPlayer.IsControlLocked)
        {
            SetInteractVisible(false);
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        UpdateInteractUI();
        UpdateSlotBetInput();
        UpdateBlackjackBetInput();
        UpdateCasinoGameBetInput();
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame &&
            heldObject == null && heldFurniture == null && cameraTransform != null &&
            Physics.Raycast(cameraTransform.position, cameraTransform.forward, out var miningHit, interactDistance))
        {
            var rock = miningHit.collider.GetComponentInParent<MiningInteractable>();
            if (rock != null && rock.action == MiningAction.Rock) rock.Use(this);
        }

        if (heldObject != null && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            var hammer = heldObject.GetComponent<PlayHammer>();
            if (hammer != null) hammer.SwingServerRpc();
        }

        if (heldObject != null)
        {
            UpdateHeldObjectPosition();
        }

        if (heldFurniture != null)
        {
            UpdateHeldFurniturePosition();
        }

        if (GameSettings.WasPressedThisFrame(GameAction.Interact))
        {
            if (heldObject != null && heldObject.GetComponent<PlayHammer>() != null)
                DropObject();
            else if (heldObject == null && heldFurniture == null && TryInteractionHit(out var hammerHit) &&
                     hammerHit.collider.GetComponentInParent<PlayHammer>() != null)
                TryPickup();
            else
                TryUse();
        }

        if (GameSettings.WasPressedThisFrame(GameAction.Rotate))
        {
            if (heldFurniture != null)
                furnitureYawOffset = Mathf.Repeat(furnitureYawOffset + 45f, 360f);
            else if (!TryCasinoGameSecondary())
                TryStandBlackjack();
        }

        if (GameSettings.WasPressedThisFrame(GameAction.Carry))
        {
            if (heldFurniture != null)
            {
                DropFurniture();
            }
            else if (heldObject != null)
            {
                DropObject();
            }
            else if (!TryDoubleBlackjack() && !TryCasinoGameTertiary())
            {
                TryPickup();
            }
        }
    }

    void UpdateInteractUI()
    {
        if (interactText == null) return;

        string label = null;

        // 持ち中
        if (heldObject != null)
        {
            var ore = heldObject.GetComponent<MiningOre>();
            label = Key(GameAction.Carry) + " 離す" + (ore != null ? " / " + ore.displayName + " " + ore.ValueLabel : "");
            if (ore != null && TryInteractionHit(out var stationHit))
            {
                var station = stationHit.collider.GetComponentInParent<MiningInteractable>();
                if (station != null) label = Key(GameAction.Interact) + " " + station.Label + " / " + Key(GameAction.Carry) + " 離す";
            }
        }
        else if (heldFurniture != null)
        {
            label = Key(GameAction.Carry) + " 設置   " + Key(GameAction.Rotate) + " 45°回転";
        }
        else if (cameraTransform != null)
        {
            Ray ray = new Ray(cameraTransform.position, cameraTransform.forward);

            if (Physics.Raycast(ray, out RaycastHit hit, interactDistance))
            {
                // 持てる物
                SmugglingInteractable smuggling = hit.collider.GetComponentInParent<SmugglingInteractable>();
                CharacterCloset closet = hit.collider.GetComponentInParent<CharacterCloset>();
                var mining = hit.collider.GetComponentInParent<MiningInteractable>();
                // 閉鎖中はここで何ができるか見せない（操作の案内も出さない）
                if (mining != null && MineClosed) mining = null;
                if (mining != null)
                {
                    label = (mining.action == MiningAction.Rock ? "" : Key(GameAction.Interact) + " ") + mining.Label;
                }
                else if (closet != null && closet.CanInteract(playerNameDisplay))
                {
                    label = Key(GameAction.Interact) + " クローゼットを開く";
                }
                // 家の設備（冷蔵庫・ブレーカーなど）
                else if (hit.collider.GetComponentInParent<HomeAppliance>() is HomeAppliance appliance
                         && appliance.CanInteract())
                {
                    label = Key(GameAction.Interact) + " " + appliance.Label;
                }
                else if (smuggling is SmugglingContact contact && contact.Role == SmugglingContact.ContactRole.Dealer)
                {
                    label = contact.CanInteract(smugglingPlayer)
                        ? Key(GameAction.Interact) + " 売人に紙袋を渡す"
                        : "売人";
                }
                else if (smuggling != null && smuggling.CanInteract(smugglingPlayer))
                {
                    label = Key(GameAction.Interact) + " " + smuggling.GetInteractionLabel(smugglingPlayer);
                }
                // 持てる物
                else if (hit.collider.GetComponentInParent<CarryableObject>() is CarryableObject carryable)
                {
                    label = carryable.IsHeld
                        ? "ほかの人が運搬中"
                        : (carryable.GetComponent<PlayHammer>() != null ? Key(GameAction.Interact) : Key(GameAction.Carry)) + " 持つ";
                }
                // 家具
                else if (hit.collider.GetComponentInParent<NetworkFurniture>() is NetworkFurniture furniture)
                {
                    label = furniture.IsHeld
                        ? "ほかの人が移動中"
                        : Key(GameAction.Carry) + " " + furniture.DisplayName + "を持つ";
                }
                // ドア
                else if (hit.collider.GetComponentInParent<DoorInteract>() != null)
                {
                    label = Key(GameAction.Interact) + " 使用";
                }
                // 納品ボタン
                else if (hit.collider.GetComponentInParent<DeliveryButton>() != null)
                {
                    label = Key(GameAction.Interact) + " 納品";
                }
                // スロット
                else if (hit.collider.GetComponentInParent<SlotMachine>() is SlotMachine slot)
                {
                    label = Key(GameAction.Interact) + " SPIN   <color=#FFA31F>WHEEL</color> BET " + slot.CurrentBetLabel;
                }
                // ブラックジャック
                else if (hit.collider.GetComponentInParent<BlackjackTable>() is BlackjackTable blackjack)
                {
                    label = Key(GameAction.Interact) + " " + blackjack.GetInteractionLabel(OwnerClientId);
                }
                // カジノの新しいゲーム（ルーレットなど）。案内の文は、キーの表示も含めてゲームの側が作る
                else if (hit.collider.GetComponentInParent<CasinoGame>() is CasinoGame casinoGame)
                {
                    label = casinoGame.GetLabel(hit.collider, OwnerClientId);
                }
            }
        }

        bool show = label != null;

        if (show) interactText.text = label;

        // チップごと表示切り替え（チップ未生成時はテキスト単体で切り替え）
        if (interactChip != null)
        {
            if (interactChip.activeSelf != show) interactChip.SetActive(show);
        }
        else
        {
            interactText.gameObject.SetActive(show);
        }

        // クロスヘア：対象に照準が合うとオレンジ＋少し拡大
        if (crosshair != null)
        {
            crosshair.color = Color.Lerp(
                crosshair.color,
                show ? CrosshairActive : CrosshairIdle,
                Time.deltaTime * 14f);

            Vector3 targetScale = crosshairBaseScale * (show ? 1.25f : 1f);
            crosshair.transform.localScale = Vector3.Lerp(
                crosshair.transform.localScale, targetScale, Time.deltaTime * 14f);
        }
    }

    private void SetInteractVisible(bool show)
    {
        if (interactChip != null) interactChip.SetActive(show);
        else if (interactText != null) interactText.gameObject.SetActive(show);
    }

    // キー表記をアクセント色で強調する（例：F 持つ → Fがオレンジ）
    private static string Key(GameAction action)
    {
        return $"<color=#FFA31F>{GameSettings.GetKeyLabel(action)}</color>";
    }

    private void UpdateSlotBetInput()
    {
        if (cameraTransform == null) return;

        Ray ray = new Ray(cameraTransform.position, cameraTransform.forward);
        if (!Physics.Raycast(ray, out RaycastHit hit, interactDistance)) return;

        SlotMachine slot = hit.collider.GetComponentInParent<SlotMachine>();
        if (slot == null) return;

        float scroll = Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f;
        bool next = scroll > 0.01f || Keyboard.current.rightArrowKey.wasPressedThisFrame;
        bool previous = scroll < -0.01f || Keyboard.current.leftArrowKey.wasPressedThisFrame;

        if (next) slot.ChangeBet(1);
        else if (previous) slot.ChangeBet(-1);
    }

    private void UpdateBlackjackBetInput()
    {
        if (cameraTransform == null) return;

        Ray ray = new Ray(cameraTransform.position, cameraTransform.forward);
        if (!Physics.Raycast(ray, out RaycastHit hit, interactDistance)) return;

        BlackjackTable blackjack = hit.collider.GetComponentInParent<BlackjackTable>();
        if (blackjack == null || !blackjack.IsIdle) return;

        float scroll = Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f;
        bool next = scroll > 0.01f || Keyboard.current.rightArrowKey.wasPressedThisFrame;
        bool previous = scroll < -0.01f || Keyboard.current.leftArrowKey.wasPressedThisFrame;

        if (next) blackjack.ChangeBet(1);
        else if (previous) blackjack.ChangeBet(-1);
    }

    void TryUse()
    {
        if (cameraTransform == null) return;

        Ray ray = new Ray(cameraTransform.position, cameraTransform.forward);

        if (TryInteractionHit(out RaycastHit hit))
        {
            var mining = hit.collider.GetComponentInParent<MiningInteractable>();
            if (mining != null && !MineClosed) { mining.Use(this); return; }
            CharacterCloset closet = hit.collider.GetComponentInParent<CharacterCloset>();
            if (closet != null)
            {
                closet.Open(playerNameDisplay);
                return;
            }

            // 家の設備（冷蔵庫・ブレーカーなど）
            var appliance = hit.collider.GetComponentInParent<HomeAppliance>();
            if (appliance != null && appliance.CanInteract())
            {
                appliance.Interact();
                return;
            }

            SmugglingInteractable smuggling = hit.collider.GetComponentInParent<SmugglingInteractable>();
            if (smuggling != null && smuggling.CanInteract(smugglingPlayer))
            {
                smuggling.Interact(smugglingPlayer);
                return;
            }

            // ドア
            DoorInteract door = hit.collider.GetComponentInParent<DoorInteract>();

            if (door != null)
            {
                door.ToggleDoorServerRpc();
                return;
            }

            // 納品ボタン
            DeliveryButton deliveryButton = hit.collider.GetComponentInParent<DeliveryButton>();

            if (deliveryButton != null)
            {
                deliveryButton.PressButton(playerEarning);

                return;
            }

            // スロット
            SlotMachine slot = hit.collider.GetComponentInParent<SlotMachine>();

            if (slot != null)
            {
                slot.Interact(playerEarning);

                return;
            }

            // ブラックジャック
            BlackjackTable blackjack = hit.collider.GetComponentInParent<BlackjackTable>();

            if (blackjack != null)
            {
                blackjack.Interact(playerEarning);
                return;
            }

            // カジノの新しいゲーム（ルーレットなど）
            CasinoGame casinoGame = hit.collider.GetComponentInParent<CasinoGame>();

            if (casinoGame != null)
            {
                casinoGame.Interact(hit.collider, playerEarning);
                return;
            }
        }
    }

    // カジノの新しいゲーム：見ている台の賭け金をホイール／←→で変える
    private void UpdateCasinoGameBetInput()
    {
        if (cameraTransform == null) return;

        float scroll = Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f;
        bool next = scroll > 0.01f || Keyboard.current.rightArrowKey.wasPressedThisFrame;
        bool previous = scroll < -0.01f || Keyboard.current.leftArrowKey.wasPressedThisFrame;
        if (!next && !previous) return;

        Ray ray = new Ray(cameraTransform.position, cameraTransform.forward);
        if (!Physics.Raycast(ray, out RaycastHit hit, interactDistance)) return;

        CasinoGame game = hit.collider.GetComponentInParent<CasinoGame>();
        if (game != null) game.ChangeBet(next ? 1 : -1);
    }

    // カジノの新しいゲーム：3 つ目の操作（F）。台を見ていなければ false（ふつうの「持つ」へ進む）
    private bool TryCasinoGameTertiary()
    {
        if (cameraTransform == null) return false;

        Ray ray = new Ray(cameraTransform.position, cameraTransform.forward);
        if (!Physics.Raycast(ray, out RaycastHit hit, interactDistance)) return false;

        CasinoGame game = hit.collider.GetComponentInParent<CasinoGame>();
        if (game == null) return false;

        game.Tertiary(hit.collider, playerEarning);
        return true;
    }

    // カジノの新しいゲーム：2 つ目の操作（R）。台を見ていなければ false
    private bool TryCasinoGameSecondary()
    {
        if (cameraTransform == null) return false;

        Ray ray = new Ray(cameraTransform.position, cameraTransform.forward);
        if (!Physics.Raycast(ray, out RaycastHit hit, interactDistance)) return false;

        CasinoGame game = hit.collider.GetComponentInParent<CasinoGame>();
        if (game == null) return false;

        game.Secondary(hit.collider, playerEarning);
        return true;
    }

    private void TryStandBlackjack()
    {
        if (cameraTransform == null) return;

        Ray ray = new Ray(cameraTransform.position, cameraTransform.forward);
        if (!Physics.Raycast(ray, out RaycastHit hit, interactDistance)) return;

        BlackjackTable blackjack = hit.collider.GetComponentInParent<BlackjackTable>();
        if (blackjack == null || !blackjack.CanLocalPlayerStand(OwnerClientId)) return;

        blackjack.Stand();
    }

    /// <summary>ブラックジャックの台を見ていて、ダブルダウンできるときだけ、持つキーで賭け金を倍にする。</summary>
    private bool TryDoubleBlackjack()
    {
        if (cameraTransform == null) return false;

        Ray ray = new Ray(cameraTransform.position, cameraTransform.forward);
        if (!Physics.Raycast(ray, out RaycastHit hit, interactDistance)) return false;

        BlackjackTable blackjack = hit.collider.GetComponentInParent<BlackjackTable>();
        if (blackjack == null || !blackjack.CanLocalPlayerDouble(OwnerClientId)) return false;

        blackjack.DoubleDown();
        return true;
    }

    // A carried ore sits in front of the camera. Do not let it occlude the sell/lift button.
    /// <summary>採掘場がアップデート待ちで閉鎖中か。閉鎖中は案内も操作も出さない。</summary>
    private static bool MineClosed =>
        MiningSite.Instance != null && MiningSite.Instance.IsServiceClosed;

    private bool TryInteractionHit(out RaycastHit result)
    {
        result = default;
        if (cameraTransform == null) return false;
        float nearest = float.PositiveInfinity;
        foreach (var hit in Physics.RaycastAll(cameraTransform.position, cameraTransform.forward, interactDistance, ~0, QueryTriggerInteraction.UseGlobal))
        {
            if (hit.collider.transform.IsChildOf(transform)) continue;
            if (heldObject != null && hit.collider.GetComponentInParent<CarryableObject>() == heldObject) continue;
            if (hit.distance >= nearest) continue;
            nearest = hit.distance; result = hit;
        }
        return !float.IsPositiveInfinity(nearest);
    }

    void TryPickup()
    {
        if (cameraTransform == null) return;

        Ray ray = new Ray(cameraTransform.position, cameraTransform.forward);

        if (Physics.Raycast(ray, out RaycastHit hit, interactDistance))
        {
            NetworkFurniture furniture =
                hit.collider.GetComponentInParent<NetworkFurniture>();

            if (furniture != null && !furniture.IsHeld)
            {
                heldFurniture = furniture;
                furnitureYawOffset = Mathf.DeltaAngle(
                    cameraTransform.eulerAngles.y,
                    furniture.transform.eulerAngles.y);
                furniturePickupPendingUntil = Time.unscaledTime + 0.75f;
                furnitureNextSyncTime = 0f;
                furniture.PickupServerRpc(NetworkObjectId);
                return;
            }

            CarryableObject carryable = hit.collider.GetComponentInParent<CarryableObject>();

            if (carryable != null && !carryable.IsHeld)
            {
                heldObject = carryable;
                objectPickupPendingUntil = Time.unscaledTime + 0.75f;
                heldObject.PickupServerRpc(OwnerClientId, NetworkObjectId);
            }
        }
    }

    // ---- 家具を持って運ぶ（2026/12/14：なめらかに・壁の手前で止める・置き先のプレビュー）----
    [Header("家具を運ぶ")]
    [Tooltip("家具の位置をサーバーへ送る間隔（秒）。見た目は持っている人の画面で毎フレーム動く")]
    [SerializeField, Min(0.01f)] private float furnitureSendInterval = 1f / 30f;
    [Tooltip("壁から離して止める距離（m）")]
    [SerializeField, Min(0f)] private float furnitureWallGap = .04f;
    private Vector3 furnitureTarget;
    private float furnitureTargetYaw;

    /// <summary>持っている家具の、いまの位置と向き（壁の手前で止める）。</summary>
    private void ComputeFurnitureTarget(out Vector3 position, out float yaw)
    {
        Vector3 flatForward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
        if (flatForward.sqrMagnitude < 0.01f) flatForward = transform.forward;
        float extraDistance = Mathf.Clamp(heldFurniture.BoundingRadius, 0.2f, 1.35f);
        yaw = cameraTransform.eulerAngles.y + furnitureYawOffset;
        Vector3 wanted = cameraTransform.position + flatForward * (holdDistance + extraDistance) - Vector3.up * holdDownOffset;

        // 家具の大きさの箱を、自分の目の前（同じ高さ）から目的の位置へ飛ばし、壁に当たったら手前で止める
        Bounds lb = heldFurniture.LocalBounds;
        Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
        Vector3 centerOffset = rot * lb.center;
        Vector3 start = new Vector3(cameraTransform.position.x, wanted.y, cameraTransform.position.z) + centerOffset;
        Vector3 end = wanted + centerOffset;
        Vector3 dir = end - start;
        float distance = dir.magnitude;
        position = wanted;
        if (distance < 0.001f) return;
        dir /= distance;
        Vector3 half = Vector3.Max(lb.extents * .96f, Vector3.one * .05f);
        float best = distance;
        foreach (var hit in Physics.BoxCastAll(start, half, dir, rot, distance, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider == null || hit.distance <= 0f) continue;                       // 始めから重なっている物（床など）は見ない
            if (Vector3.Dot(hit.normal, Vector3.up) > .6f) continue;                         // 床や台の上の面は止めない
            Transform t = hit.collider.transform;
            if (t.IsChildOf(heldFurniture.transform) || t.IsChildOf(transform)) continue;
            if (hit.collider.GetComponentInParent<PlayerMovement>() != null) continue;
            if (hit.collider.GetComponentInParent<CarryableObject>() != null) continue;
            best = Mathf.Min(best, Mathf.Max(0f, hit.distance - furnitureWallGap));
        }
        position = start + dir * best - centerOffset;
    }

    private void UpdateHeldFurniturePosition()
    {
        if (heldFurniture == null) return;

        if (!heldFurniture.IsHeldBy(OwnerClientId))
        {
            if (Time.unscaledTime >= furniturePickupPendingUntil)
            {
                heldFurniture.CancelPickupServerRpc();
                heldFurniture = null;
            }
            return;
        }

        ComputeFurnitureTarget(out furnitureTarget, out furnitureTargetYaw);
        if (Time.unscaledTime < furnitureNextSyncTime) return;
        furnitureNextSyncTime = Time.unscaledTime + furnitureSendInterval;
        heldFurniture.UpdateHeldTransformServerRpc(furnitureTarget, furnitureTargetYaw);
    }

    private void DropFurniture()
    {
        if (heldFurniture == null) return;
        // 手を離した位置（いま持っている高さ）から落とす
        ComputeFurnitureTarget(out Vector3 dropPosition, out float targetYaw);
        heldFurniture.ClearLocalHeldPose();
        heldFurniture.DropServerRpc(dropPosition, targetYaw);
        heldFurniture = null;
        if (FurniturePlacementPreview.Instance != null) FurniturePlacementPreview.Instance.Hide();
    }

    /// <summary>持っている人の画面だけ：見た目を手元に置き、着く場所のプレビューを出す（毎フレームの最後）。</summary>
    private void UpdateFurniturePreview()
    {
        var preview = FurniturePlacementPreview.Instance;
        if (heldFurniture == null || !heldFurniture.IsHeldBy(OwnerClientId))
        {
            if (preview != null) preview.Hide();
            return;
        }
        heldFurniture.ApplyLocalHeldPose(furnitureTarget, furnitureTargetYaw);
        if (preview == null) return;

        // 真下へ家具の大きさの箱を落として、最初に着く面を探す（床・台・ほかの家具の上）
        Bounds lb = heldFurniture.LocalBounds;
        Quaternion rot = Quaternion.Euler(0f, furnitureTargetYaw, 0f);
        Vector3 center = furnitureTarget + rot * lb.center;
        Vector3 half = new Vector3(lb.extents.x * .9f, .02f, lb.extents.z * .9f);
        Vector3 start = center + Vector3.up * (lb.extents.y - .05f);
        bool found = false;
        RaycastHit landing = default;
        float bestDistance = float.MaxValue;
        foreach (var hit in Physics.BoxCastAll(start, half, Vector3.down, rot, 12f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider == null || hit.distance <= 0f) continue;
            Transform t = hit.collider.transform;
            if (t.IsChildOf(heldFurniture.transform) || t.IsChildOf(transform)) continue;
            if (hit.collider.GetComponentInParent<PlayerMovement>() != null) continue;
            if (hit.collider.GetComponentInParent<CarryableObject>() != null) continue;
            if (hit.distance < bestDistance) { bestDistance = hit.distance; landing = hit; found = true; }
        }
        bool valid = found && Vector3.Dot(landing.normal, Vector3.up) > .45f;
        float bottom = lb.min.y;   // ルートから見た底の高さ
        float landY = found ? landing.point.y - bottom : furnitureTarget.y;
        Vector3 ghostPos = new Vector3(furnitureTarget.x, landY, furnitureTarget.z);
        Vector3 surface = found ? new Vector3(center.x, landing.point.y, center.z) : ghostPos;
        preview.Show(heldFurniture.CatalogIndex, ghostPos, furnitureTargetYaw, surface, new Vector2(lb.size.x, lb.size.z), valid);
    }

    void UpdateHeldObjectPosition()
    {
        if (!heldObject.IsHeldBy(OwnerClientId))
        {
            if (Time.unscaledTime >= objectPickupPendingUntil)
            {
                heldObject.CancelPickupServerRpc();
                heldObject = null;
            }
            return;
        }

        Vector3 targetPosition;
        Quaternion targetRotation;
        if (heldObject.HandHold) GetHandPose(heldObject, out targetPosition, out targetRotation);
        else
        {
            targetPosition = GetSafeHoldPosition();
            targetRotation = Quaternion.LookRotation(cameraTransform.forward);
        }

        heldObject.UpdateHeldPositionServerRpc(targetPosition, targetRotation);
    }

    /// <summary>
    /// 右下に手で持つ物の位置と向き（カメラから見た位置）。壁が近いときは手前に寄せる。
    /// </summary>
    void GetHandPose(CarryableObject obj, out Vector3 position, out Quaternion rotation)
    {
        Vector3 local = obj.HandOffset;
        Vector3 wanted = cameraTransform.TransformPoint(local);
        rotation = cameraTransform.rotation * obj.HandRotation;
        Vector3 origin = cameraTransform.position;
        Vector3 toHand = wanted - origin;
        float distance = toHand.magnitude;
        if (distance > 0.001f && Physics.SphereCast(origin, .08f, toHand / distance, out RaycastHit hit, distance, holdBlockMask, QueryTriggerInteraction.Ignore))
            wanted = origin + toHand / distance * Mathf.Max(.36f, hit.distance - .05f);
        position = wanted;
    }

    void LateUpdate()
    {
        if (!IsOwner || cameraTransform == null) return;
        // 自分が手で持っている物は、見た目を手元に固定する（遅れて追いかけて見えないように）
        CarryableObject posed = heldObject != null && heldObject.HandHold && heldObject.IsHeldBy(OwnerClientId) ? heldObject : null;
        if (handPosed != null && handPosed != posed) handPosed.ClearLocalHandPose();
        handPosed = posed;
        if (posed != null)
        {
            GetHandPose(posed, out Vector3 p, out Quaternion r);
            posed.ApplyLocalHandPose(p, r);
        }
        UpdateFurniturePreview();
    }

    Vector3 GetSafeHoldPosition()
    {
        Vector3 origin = cameraTransform.position;
        Vector3 forward = cameraTransform.forward;
        Vector3 right = cameraTransform.right;
        Vector3 down = -cameraTransform.up;

        Vector3 targetPosition = origin
            + forward * holdDistance
            + right * holdRightOffset
            + down * holdDownOffset;

        if (Physics.SphereCast(
            origin,
            holdRadius,
            forward,
            out RaycastHit hit,
            holdDistance,
            holdBlockMask,
            QueryTriggerInteraction.Ignore))
        {
            targetPosition = origin
                + forward * Mathf.Max(0.3f, hit.distance - wallOffset)
                + right * holdRightOffset
                + down * holdDownOffset;
        }

        float minY = transform.position.y + minHoldHeightFromGround;

        if (targetPosition.y < minY)
        {
            targetPosition.y = minY;
        }

        return targetPosition;
    }

    void DropObject()
    {
        Vector3 dropPosition;
        if (heldObject.HandHold) GetHandPose(heldObject, out dropPosition, out _);
        else dropPosition = GetSafeHoldPosition();
        Vector3 throwDirection = cameraTransform.forward;

        heldObject.DropServerRpc(dropPosition, throwDirection);
        heldObject = null;
    }

    // 重いもの持った時足遅くなる
    public int GetHeldWeightLevel()
    {
        if (heldObject == null) return 0;

        return heldObject.weightLevel;
    }
}
