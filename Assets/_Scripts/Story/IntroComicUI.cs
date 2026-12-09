using System;
using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 導入コミックの画面（GameRoomUI に置く）。何コマ目まで出すかは <see cref="IntroComicSync"/>（GameRoom）が全員に配る。
///
/// 規約（AGENTS.md「実行時に作らない」）：
///  ・ページ・コマ・吹き出し・ナレーション・効果の文字は、配置ツール `Roomies/Story/Build Intro Comic` が台本から組んで置いてある。
///    ここでは出し入れと動き（コマがパッと出る・吹き出しがはじける・ページをめくる）だけ。
///  ・文を直すときは台本（Assets/_Story/IntroComic.txt）を直して、配置ツールを実行し直す。
///
/// 操作：ホストはクリック・スペース・Enter・E で次へ。吹き出しが出きっていなければ、先に出しきる。
///       右下の「スキップ」で最後まで。ほかの人は見るだけ（「ホストが読み進めています」）。
/// </summary>
public sealed class IntroComicUI : MonoBehaviour
{
    [Serializable]
    public sealed class PanelRef
    {
        [Tooltip("コマの枠（絵と吹き出しの親）")]
        public RectTransform panel;
        [Tooltip("吹き出し・ナレーション・効果の文字（出る順）")]
        public RectTransform[] pops = Array.Empty<RectTransform>();
        [Tooltip("何ページ目か（pages の番号）")]
        public int page;
    }

    [Header("部品（配置ツールが入れる）")]
    [SerializeField] private CanvasGroup group;
    [SerializeField] private RectTransform[] pages = Array.Empty<RectTransform>();
    [SerializeField] private PanelRef[] panels = Array.Empty<PanelRef>();
    [SerializeField] private TMP_Text hintLabel;
    [SerializeField] private Button skipButton;
    [SerializeField] private TMP_Text pageLabel;

    [Header("動き（秒）")]
    [SerializeField, Min(0.01f)] private float fadeSeconds = 0.35f;
    [SerializeField, Min(0.01f)] private float panelInSeconds = 0.28f;
    [SerializeField, Min(0f)] private float popDelay = 0.22f;
    [SerializeField, Min(0.01f)] private float popSeconds = 0.22f;
    [SerializeField, Min(0.01f)] private float pageTurnSeconds = 0.45f;
    [Tooltip("コマが出てから、次へ進めるようになるまでの秒数（押しっぱなしで飛ばしすぎないように）")]
    [SerializeField, Min(0f)] private float minReadSeconds = 0.25f;

    [Header("文言")]
    [SerializeField] private string hostHint = "クリック・スペースで次へ";
    [SerializeField] private string guestHint = "ホストが読み進めています";

    [Header("音（Resources/Audio のキー。無ければ鳴らさない）")]
    [SerializeField] private string panelSound = "comic/panel";
    [SerializeField] private string popSound = "comic/pop";
    [SerializeField] private string pageSound = "comic/page";

    private int shownStep = -1;
    private int shownPage = -1;
    private bool open;
    private float fade;            // 0〜1
    private float stepShownAt;
    private RectTransform turningPage;
    private float turnStartedAt;
    private readonly List<Anim> anims = new List<Anim>();

    private struct Anim
    {
        public RectTransform Target;
        public float Start;
        public float Duration;
        public bool Pop;     // true = はじける（大きめから）、false = コマ（少し下から）
        public bool Sounded;
    }

    /// <summary>コミックが画面に出ているか（自分の画面）。</summary>
    public static bool IsOpen { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => IsOpen = false;

    private void Awake()
    {
        SetVisible(false, true);
        if (skipButton != null) skipButton.onClick.AddListener(OnSkip);
    }

    private void OnEnable()
    {
        IntroComicSync.StepChanged += OnStepChanged;
        if (IntroComicSync.Instance != null) OnStepChanged(IntroComicSync.Instance.Step);
    }

    private void OnDisable()
    {
        IntroComicSync.StepChanged -= OnStepChanged;
        if (open) Close();
    }

    private static bool IsHost => NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer;

    private void OnStepChanged(int step)
    {
        if (step < 0 || panels.Length == 0)
        {
            if (open) Close();
            return;
        }
        step = Mathf.Min(step, panels.Length - 1);
        if (!open) Open();
        ShowStep(step);
    }

    private void Open()
    {
        open = true;
        IsOpen = true;
        GameInputBlock.SetComic(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        foreach (var p in pages) if (p != null) p.gameObject.SetActive(false);
        foreach (var p in panels)
        {
            if (p.panel != null) p.panel.gameObject.SetActive(false);
            foreach (var pop in p.pops) if (pop != null) pop.gameObject.SetActive(false);
        }
        shownStep = -1;
        shownPage = -1;
        anims.Clear();
        if (group != null) { group.interactable = true; group.blocksRaycasts = true; }
        bool host = IsHost;
        if (hintLabel != null) hintLabel.text = host ? hostHint : guestHint;
        if (skipButton != null) skipButton.gameObject.SetActive(host);
    }

    private void Close()
    {
        open = false;
        IsOpen = false;
        GameInputBlock.SetComic(false);
        anims.Clear();
        if (group != null) { group.interactable = false; group.blocksRaycasts = false; }
        // ポーズや PC が開いていなければ、部屋の操作に戻す
        if (!EscMenuUI.IsOpen && !RoomComputerUI.IsOpen)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void ShowStep(int step)
    {
        int page = panels[step].page;
        float now = Time.unscaledTime;

        if (page != shownPage)
        {
            // ページをめくる：前のページを左の端を軸にたたむ。新しいページは前のコマから出し直す
            if (shownPage >= 0 && shownPage < pages.Length && pages[shownPage] != null)
            {
                turningPage = pages[shownPage];
                turnStartedAt = now;
                turningPage.SetAsLastSibling();
                Play(pageSound);
            }
            if (page < pages.Length && pages[page] != null)
            {
                pages[page].gameObject.SetActive(true);
                pages[page].localScale = Vector3.one;
                if (turningPage != null) pages[page].SetSiblingIndex(Mathf.Max(0, turningPage.GetSiblingIndex() - 1));
            }
            if (pageLabel != null) pageLabel.text = page == 0 ? "" : $"{page} / {pages.Length - 1}";
            shownPage = page;
            // このページの、step より前のコマはすぐ出す（途中から入った人）
            for (int i = 0; i < step; i++) if (panels[i].page == page) Reveal(i, now, true);
        }

        float delay = turningPage != null ? pageTurnSeconds * 0.6f : 0f;
        for (int i = Mathf.Max(0, shownStep + 1); i <= step; i++)
        {
            if (panels[i].page != page) continue;
            Reveal(i, now + delay, i < step);
        }
        shownStep = step;
        stepShownAt = now;
    }

    private void Reveal(int index, float start, bool instant)
    {
        var p = panels[index];
        if (p.panel != null)
        {
            p.panel.gameObject.SetActive(true);
            if (instant) Finish(p.panel, false);
            else anims.Add(new Anim { Target = p.panel, Start = start, Duration = panelInSeconds, Pop = false });
        }
        for (int k = 0; k < p.pops.Length; k++)
        {
            var pop = p.pops[k];
            if (pop == null) continue;
            pop.gameObject.SetActive(true);
            if (instant) Finish(pop, true);
            else anims.Add(new Anim { Target = pop, Start = start + panelInSeconds * 0.7f + popDelay * k, Duration = popSeconds, Pop = true });
        }
    }

    private void Update()
    {
        float target = open ? 1f : 0f;
        if (!Mathf.Approximately(fade, target))
        {
            fade = Mathf.MoveTowards(fade, target, Time.unscaledDeltaTime / fadeSeconds);
            SetVisible(fade > 0f, false);
        }
        if (!open && fade <= 0f) return;

        float now = Time.unscaledTime;
        UpdatePageTurn(now);
        UpdateAnims(now);

        if (open && IsHost && WantsNext()) OnNext();
    }

    private bool WantsNext()
    {
        if (AdvanceBlocked) return false;
        if (Time.unscaledTime - stepShownAt < minReadSeconds) return false;
        var keyboard = Keyboard.current;
        var mouse = Mouse.current;
        if (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame ||
                                 keyboard.numpadEnterKey.wasPressedThisFrame || GameSettings.WasPressedThisFrame(GameAction.Interact)))
            return true;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame)
        {
            // スキップのボタンの上のクリックは、ボタンに任せる
            var es = EventSystem.current;
            if (es != null && skipButton != null && es.IsPointerOverGameObject())
            {
                var data = new PointerEventData(es) { position = mouse.position.ReadValue() };
                var hits = new List<RaycastResult>();
                es.RaycastAll(data, hits);
                foreach (var h in hits) if (h.gameObject.transform.IsChildOf(skipButton.transform)) return false;
            }
            return true;
        }
        return false;
    }

    private static bool AdvanceBlocked => EscMenuUI.IsOpen;

    private void OnNext()
    {
        // 吹き出しが出ている途中なら、先に出しきる（次のコマへは進まない）
        if (anims.Count > 0)
        {
            foreach (var a in anims) Finish(a.Target, a.Pop);
            anims.Clear();
            stepShownAt = Time.unscaledTime;
            return;
        }
        var sync = IntroComicSync.Instance;
        if (sync != null) sync.ServerAdvance();
    }

    private void OnSkip()
    {
        if (!IsHost) return;
        var sync = IntroComicSync.Instance;
        if (sync != null) sync.ServerSkip();
    }

    private void UpdatePageTurn(float now)
    {
        if (turningPage == null) return;
        float t = Mathf.Clamp01((now - turnStartedAt) / pageTurnSeconds);
        float e = t * t * (3f - 2f * t);
        // 左の端を軸にしてたたむ（ページの pivot は左の真ん中に置いてある）
        turningPage.localScale = new Vector3(Mathf.Lerp(1f, 0f, e), 1f, 1f);
        var g = turningPage.GetComponent<CanvasGroup>();
        if (g != null) g.alpha = 1f - e * 0.3f;
        if (t >= 1f)
        {
            turningPage.gameObject.SetActive(false);
            turningPage.localScale = Vector3.one;
            if (g != null) g.alpha = 1f;
            turningPage = null;
        }
    }

    private void UpdateAnims(float now)
    {
        for (int i = anims.Count - 1; i >= 0; i--)
        {
            var a = anims[i];
            if (a.Target == null) { anims.RemoveAt(i); continue; }
            float t = (now - a.Start) / a.Duration;
            if (t < 0f) { Apply(a.Target, a.Pop, 0f); continue; }
            if (!a.Sounded)
            {
                Play(a.Pop ? popSound : panelSound);
                a.Sounded = true;
                anims[i] = a;
            }
            if (t >= 1f) { Finish(a.Target, a.Pop); anims.RemoveAt(i); continue; }
            Apply(a.Target, a.Pop, t);
        }
    }

    private static void Apply(RectTransform target, bool pop, float t)
    {
        var g = target.GetComponent<CanvasGroup>();
        if (pop)
        {
            // はじける：0 → 1.15 → 1（少し行きすぎて戻る）
            float s = t < 0.6f ? Mathf.Lerp(0.2f, 1.15f, t / 0.6f) : Mathf.Lerp(1.15f, 1f, (t - 0.6f) / 0.4f);
            target.localScale = Vector3.one * s;
            if (g != null) g.alpha = Mathf.Clamp01(t * 3f);
        }
        else
        {
            float e = 1f - (1f - t) * (1f - t);
            target.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, e);
            if (g != null) g.alpha = e;
        }
    }

    private static void Finish(RectTransform target, bool pop)
    {
        target.localScale = Vector3.one;
        var g = target.GetComponent<CanvasGroup>();
        if (g != null) g.alpha = 1f;
    }

    private void SetVisible(bool on, bool immediate)
    {
        if (group == null) return;
        if (immediate) fade = on ? 1f : 0f;
        group.alpha = fade;
        if (!on)
        {
            group.interactable = false;
            group.blocksRaycasts = false;
        }
    }

    private static void Play(string key)
    {
        if (!string.IsNullOrEmpty(key) && GameAudio.Has(key)) GameAudio.Play(key);
    }

#if UNITY_EDITOR
    /// <summary>配置ツールから：部品を入れる。</summary>
    public void EditorAssign(CanvasGroup canvasGroup, RectTransform[] pageRoots, PanelRef[] panelRefs, TMP_Text hint, Button skip, TMP_Text pageText)
    {
        group = canvasGroup;
        pages = pageRoots;
        panels = panelRefs;
        hintLabel = hint;
        skipButton = skip;
        pageLabel = pageText;
        UnityEditor.EditorUtility.SetDirty(this);
    }
#endif
}
