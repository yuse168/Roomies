using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>ローカル専用の鍵購入画面。購入の決定は店員を通してサーバーが行う。</summary>
public sealed class CasinoKeyMenu : MonoBehaviour
{
    public static CasinoKeyMenu Instance { get; private set; }
    public static bool IsOpen { get; private set; }
    public static bool ConsumedEscapeThisFrame => escapeFrame == Time.frameCount;
    private static int escapeFrame = -1;
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text floor2Text, floor3Text;
    [SerializeField] private Button floor2Button, floor3Button, closeButton;
    private CasinoClerk clerk;
    private void Awake()
    {
        Instance = this;
        floor2Button.onClick.AddListener(() => Buy(2));
        floor3Button.onClick.AddListener(() => Buy(3));
        closeButton.onClick.AddListener(Close);
        panel.SetActive(false);
    }
    private void OnDestroy() { if (Instance == this) Instance = null; if (IsOpen) Close(); }
    public void Open(CasinoClerk target)
    {
        if (IsOpen || target == null) return;
        clerk = target; IsOpen = true; GameInputBlock.SetCasinoMenu(true);
        panel.SetActive(true); Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        Refresh();
    }
    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false; GameInputBlock.SetCasinoMenu(false); clerk = null;
        panel.SetActive(false); Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
    }
    private void Update()
    {
        if (!IsOpen) return;
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        { escapeFrame = Time.frameCount; Close(); return; }
        if (clerk == null || !clerk.IsSpawned) { Close(); return; }
        Refresh();
    }
    private void Buy(int floor) { if (clerk != null && clerk.IsSpawned) clerk.BuyKeyServerRpc(floor); }
    private void Refresh() { UpdateRow(2, floor2Text, floor2Button); UpdateRow(3, floor3Text, floor3Button); }
    private static void UpdateRow(int floor, TMP_Text label, Button button)
    {
        var access = CasinoAccess.Instance;
        int price = CasinoAccess.KeyPrice(floor);
        string state;
        bool available = false;
        if (access == null || !access.IsSpawned) state = "利用できません";
        else if (access.HasBoughtKeyFor(floor)) state = "購入済み";
        else if (floor > 2 && !access.HasBoughtKeyFor(floor - 1)) state = "先に下の階を購入";
        else if (SharedMoneyManager.Instance == null || !SharedMoneyManager.Instance.CanPay(price)) state = "お金が足りません";
        else { state = "購入できます"; available = true; }
        label.text = $"{floor}階の鍵　¥{price:N0}\n{state}";
        button.interactable = available;
    }
}
