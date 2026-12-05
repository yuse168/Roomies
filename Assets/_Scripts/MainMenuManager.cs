using TMPro;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Steamworks;

/// <summary>
/// MainMenu画面のUI制御。
/// Host/Joinボタン → SteamLobby経由でロビー作成/参加 → LobbyUIManagerが待機画面を管理。
/// LobbyUIManagerと同じGameObjectに付けるか、Inspectorで参照を繋げること。
/// </summary>
public class MainMenuManager : MonoBehaviour
{
    [Header("Main Menu Panel")]
    [SerializeField] private GameObject mainMenuPanel;

    [Header("Join Panel")]
    [SerializeField] private GameObject   joinPanel;
    [SerializeField] private TMP_InputField joinCodeInput;
    [SerializeField] private Button        confirmJoinButton;
    [SerializeField] private Button        cancelJoinButton;
    [SerializeField] private TMP_Text      joinStatusText;

    [Header("Buttons")]
    [SerializeField] private Button hostButton;
    [SerializeField] private Button joinButton;
    [SerializeField] private Button quitButton;

    [Header("続きから（セーブ）")]
    [Tooltip("セーブがあるときだけ出すボタン。シーンに置いた実体を割り当てる。")]
    [SerializeField] private Button continueButton;

    [Tooltip("ボタンの中の説明文（「Day 2 夜 ／ 共同口座 ¥1,200」が入る）。")]
    [SerializeField] private TMP_Text continueSummaryText;

    [Tooltip("2行目（セーブの内容）の文字の大きさ。1行目に対する％。")]
    [SerializeField, Range(30, 100)] private int continueSummaryScale = 52;

    // 「続きから」で始めるときに読み込んだセーブ。ホスト作成が成功したら引き渡す
    private RoomiesSaveData loadedSave;

    // =========================================================
    // Unity ライフサイクル
    // =========================================================

    private void Awake()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (joinPanel != null) joinPanel.SetActive(false);
        HideStatus();

        if (SteamLobby.Instance != null)
            SteamLobby.Instance.PrepareForMainMenu();
    }

    private void OnEnable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (quitButton == null)
        {
            GameObject quitObject = UITheme.FindDeep("QuitButton");
            if (quitObject != null) quitButton = quitObject.GetComponent<Button>();
        }
        if (SteamLobby.Instance != null)
        {
            SteamLobby.Instance.BusyStateChanged += OnBusyChanged;
            SteamLobby.Instance.OnJoinFailed     += OnJoinFailed;
        }

        // ボタン登録
        if (hostButton != null)
        {
            hostButton.onClick.RemoveAllListeners();
            hostButton.onClick.AddListener(OnNewGameClicked);
        }
        if (joinButton != null)
        {
            joinButton.onClick.RemoveAllListeners();
            joinButton.onClick.AddListener(OnJoinClicked);
        }
        if (confirmJoinButton != null)
        {
            confirmJoinButton.onClick.RemoveAllListeners();
            confirmJoinButton.onClick.AddListener(OnConfirmJoin);
        }
        if (cancelJoinButton != null)
        {
            cancelJoinButton.onClick.RemoveAllListeners();
            cancelJoinButton.onClick.AddListener(OnCancelJoin);
        }
        if (quitButton != null)
        {
            quitButton.onClick.RemoveAllListeners();
            quitButton.onClick.AddListener(Quit);
        }
        if (continueButton != null)
        {
            continueButton.onClick.RemoveAllListeners();
            continueButton.onClick.AddListener(OnContinueClicked);
        }

        RefreshContinueButton();

        UpdateButtons();
        StartCoroutine(RefreshMenuStateNextFrame());

        if (!SteamManager.Initialized)
        {
            ShowStatus(SteamManager.InitializationError ?? "Steamが起動していません");
        }
    }

    private void OnDisable()
    {
        if (SteamLobby.Instance != null)
        {
            SteamLobby.Instance.BusyStateChanged -= OnBusyChanged;
            SteamLobby.Instance.OnJoinFailed     -= OnJoinFailed;
        }
    }

    // =========================================================
    // ボタン処理
    // =========================================================

    /// <summary>
    /// 「はじめから」。前回のセーブは読み込まず、まっさらな部屋でホストを作る
    /// （セーブファイルは消さない。次のオートセーブで上書きされる）。
    /// </summary>
    private void OnNewGameClicked()
    {
        SaveSystem.ClearPendingLoad();
        loadedSave = null;
        IntroComicSync.RequestOnNextGame = true;   // 入ったら導入コミックから（確かめる道具で直接入るときは出さない）
        OnHostClicked();
    }

    /// <summary>
    /// セーブがあるときだけ「続きから」を出し、中身を1行で見せる。
    /// セーブはホストの端末にあるので、押した人がそのままホストになる。
    /// </summary>
    private void RefreshContinueButton()
    {
        if (continueButton == null) return;

        RoomiesSaveData data = SaveSystem.Load();
        bool hasSave = data != null;

        continueButton.gameObject.SetActive(hasSave);
        if (!hasSave) return;

        // ボタンの文字そのものに続きの内容を出す（別のラベルを足すと位置合わせが要るため）
        if (continueSummaryText != null)
            continueSummaryText.text = "続きから" + System.Environment.NewLine +
                                       "<size=" + continueSummaryScale + "%>" + data.Summary + "</size>";
    }

    /// <summary>
    /// 「続きから」。セーブを読んでからホストを作る。
    /// 1人で始めても、あとから友達が入ってきても同じ続きで遊べる。
    /// </summary>
    private void OnContinueClicked()
    {
        loadedSave = SaveSystem.Load();
        if (loadedSave == null)
        {
            ShowStatus("セーブが読めませんでした");
            RefreshContinueButton();
            return;
        }

        SaveSystem.SetPendingLoad(loadedSave);
        OnHostClicked();
    }

    private void OnHostClicked()
    {
        // 診断ログ
        Debug.Log($"[MainMenuManager] OnHostClicked — SteamLobby.Instance={SteamLobby.Instance != null}, " +
                  $"SteamManager.Initialized={SteamManager.Initialized}");

        if (SteamLobby.Instance == null)
        {
            ShowStatus("SteamLobbyが見つかりません");
            Debug.LogError("[MainMenuManager] SteamLobby.Instance is null");
            return;
        }
        if (!SteamManager.Initialized)
        {
            ShowStatus(SteamManager.InitializationError ?? "Steamが起動していません");
            Debug.LogWarning("[MainMenuManager] Steam未起動のためホスト作成を行いません");
            return;
        }
        if (SteamLobby.Instance.IsBusy)
        {
            ShowStatus("処理中...");
            return;
        }

        HideStatus();
        ShowStatus(loadedSave != null ? "続きからロビーを作成中..." : "ロビーを作成中...");
        SteamLobby.Instance.CreateLobby();
    }

    private void OnJoinClicked()
    {
        // 参加する側はホストのセーブで遊ぶので、自分のセーブは使わない
        SaveSystem.ClearPendingLoad();
        loadedSave = null;

        if (!SteamManager.Initialized)
        {
            ShowStatus(SteamManager.InitializationError ?? "Steamが起動していません");
            return;
        }
        if (SteamLobby.Instance == null)
        {
            ShowStatus("Steamが起動していません");
            return;
        }
        if (SteamLobby.Instance.IsBusy)
        {
            ShowStatus("処理中...");
            return;
        }

        HideStatus();

        // Join入力パネルを表示
        if (joinPanel != null) joinPanel.SetActive(true);
        if (joinCodeInput != null) joinCodeInput.text = "";
        UpdateButtons();
    }

    private void OnConfirmJoin()
    {
        if (joinCodeInput == null || SteamLobby.Instance == null) return;
        if (!SteamManager.Initialized)
        {
            ShowStatus(SteamManager.InitializationError ?? "Steamが起動していません");
            return;
        }

        string code = joinCodeInput.text.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(code))
        {
            ShowStatus("コードを入力してください");
            return;
        }

        // 18桁以上のulongはLobbyID直接参加（デバッグ用）
        if (code.Length >= 10 && ulong.TryParse(code, out ulong lobbyId))
        {
            Debug.Log($"[MainMenuManager] LobbyID直接参加: {lobbyId}");
            if (joinPanel != null) joinPanel.SetActive(false);
            ShowStatus("参加中...");
            SteamLobby.Instance.JoinLobby(new CSteamID(lobbyId));
        }
        else
        {
            if (joinPanel != null) joinPanel.SetActive(false);
            ShowStatus("ロビーを検索中...");
            SteamLobby.Instance.JoinLobbyWithCode(code);
        }
    }

    private void OnCancelJoin()
    {
        if (joinPanel != null) joinPanel.SetActive(false);
        HideStatus();
        UpdateButtons();
    }

    // =========================================================
    // イベントハンドラ
    // =========================================================

    private void OnBusyChanged(bool isBusy)
    {
        UpdateButtons();
        if (!isBusy) HideStatus();
    }

    private void OnJoinFailed(string reason)
    {
        ShowStatus($"参加失敗: {reason}");
        if (joinPanel != null) joinPanel.SetActive(false);
        UpdateButtons();
    }

    // =========================================================
    // UI ユーティリティ
    // =========================================================

    private void UpdateButtons()
    {
        bool busy = SteamLobby.Instance != null && SteamLobby.Instance.IsBusy;
        bool joinOpen = joinPanel != null && joinPanel.activeSelf;
        bool steamAvailable = SteamManager.Initialized;

        if (hostButton != null) hostButton.interactable = steamAvailable && !busy && !joinOpen;
        if (joinButton != null) joinButton.interactable = steamAvailable && !busy && !joinOpen;
    }

    private IEnumerator RefreshMenuStateNextFrame()
    {
        float timeout = Time.realtimeSinceStartup + 1.5f;
        do
        {
            yield return null;
        }
        while (SteamLobby.Instance != null &&
               SteamLobby.Instance.IsBusy &&
               Time.realtimeSinceStartup < timeout);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        UpdateButtons();
    }

    private void ShowStatus(string msg)
    {
        if (joinStatusText == null) return;
        joinStatusText.text = msg;
        joinStatusText.gameObject.SetActive(true);
    }

    private void HideStatus()
    {
        if (joinStatusText != null)
            joinStatusText.gameObject.SetActive(false);
    }

    public void ShowConnectionStatus(string message) => ShowStatus(message);

    public void Quit()
    {
        SteamLobby.Instance?.LeaveLobby();
        SteamManager.ShutdownAndQuit();
    }
}
