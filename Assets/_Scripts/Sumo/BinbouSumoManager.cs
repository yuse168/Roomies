using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// 貧乏神ずもう（ゲームオーバーのあと、全員で奈落の上の土俵へ飛ばされて、貧乏神を押し付け合う）。GameRoom に 1 つ（NetworkObject）。
///
/// 流れ（サーバーが進める）：
///  1. DayManager のゲームオーバー → <see cref="ServerTryStart"/>（人数が足りなければ false → ふつうのゲームオーバーの画面）
///  2. 説明（Intro）：全員を土俵の Anchor_Spawn へ移す。3・2・1
///  3. 試合（Fight）：左クリックで体当たり。貧乏神を持っている人が当てると相手へうつる。落ちたら数秒で土俵へ戻る。終わりの前に土俵のふちが 2 回崩れる
///  4. 結果（Result）：持っていた秒数がいちばん長い人が「今回の貧乏神」。数秒後、全員を部屋へ戻してゲームオーバーの画面（もう一度／メインメニュー）
/// ルールの数字は GameBalance（sumo〇〇）。決め方は <see cref="BinbouSumoRules"/>。
///
/// 通信：体当たりは押した瞬間に 1 回だけ RPC（毎フレームの位置の確かめはしない）。当たったかはサーバーが距離と向きで 1 回だけ確かめる。
///       落ちたかはサーバーが毎フレーム、参加している数人の高さだけを見る。
/// 見た目：土俵（Visual）・崩れるふち（crumbleRings）・貧乏神（binbou）はシーンに置いてある（配置ツール `Roomies/Sumo/Build Stage In Open Scene`）。
///         ここでは出し入れと動きだけ。画面の表示は GameRoomUI の <see cref="BinbouSumoUI"/> がこちらを読む。
/// </summary>
public sealed class BinbouSumoManager : NetworkBehaviour
{
    public enum Phase : byte { Idle, Intro, Fight, Result }

    public static BinbouSumoManager Instance { get; private set; }

    [Header("土俵（配置ツールが入れる）")]
    [Tooltip("土俵の上面の真ん中")]
    [SerializeField] private Transform stageCenter;
    [SerializeField] private Transform[] spawnPoints = Array.Empty<Transform>();
    [Tooltip("崩れるふち（外から順。1 回目に [0]、2 回目に [1] が崩れる）")]
    [SerializeField] private Transform[] crumbleRings = Array.Empty<Transform>();
    [Tooltip("貧乏神（持っている人の頭の上についていく）")]
    [SerializeField] private Transform binbou;
    [Tooltip("土俵の見た目と当たり判定の親（試合の間だけ出す）")]
    [SerializeField] private GameObject stageRoot;

    [Header("貧乏神の動き（見た目だけ）")]
    [SerializeField] private float binbouHeadHeight = 2.05f;
    [SerializeField] private float binbouFollow = 8f;
    [SerializeField] private float binbouBob = .08f;
    [Tooltip("負けた人の頭に、次の回の 1 日目だけ乗せる小さな貧乏神の大きさ")]
    [SerializeField] private float curseScale = .45f;
    [SerializeField] private float crumbleFallSeconds = 1.6f;

    private readonly NetworkVariable<Phase> phase = new NetworkVariable<Phase>(Phase.Idle);
    private readonly NetworkVariable<float> timeLeft = new NetworkVariable<float>(0f);
    private readonly NetworkVariable<ulong> holder = new NetworkVariable<ulong>(ulong.MaxValue);
    private readonly NetworkVariable<ulong> loser = new NetworkVariable<ulong>(ulong.MaxValue);
    private readonly NetworkVariable<int> crumbleLevel = new NetworkVariable<int>(0);
    // 負けた人：次の回の 1 日目だけ、頭に小さな貧乏神（見た目だけ。ゲームの数字には響かない）
    private readonly NetworkVariable<ulong> cursed = new NetworkVariable<ulong>(ulong.MaxValue);
    private NetworkList<SumoScore> scores;

    public struct SumoScore : INetworkSerializable, IEquatable<SumoScore>
    {
        public ulong ClientId;
        public float Seconds;
        public bool Fallen;
        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
        {
            s.SerializeValue(ref ClientId);
            s.SerializeValue(ref Seconds);
            s.SerializeValue(ref Fallen);
        }
        public bool Equals(SumoScore o) => ClientId == o.ClientId && Seconds.Equals(o.Seconds) && Fallen == o.Fallen;
    }

    // ---- サーバーだけ
    private BinbouSumoRules rules;
    private int pendingRent;
    private float phaseEndsAt;
    private readonly Dictionary<ulong, float> nextShoveAt = new Dictionary<ulong, float>();
    private readonly Dictionary<ulong, float> fallenUntil = new Dictionary<ulong, float>();
    private float scoreSyncAt;

    // ---- 見る側（全員）
    private Transform holderTransform;
    private ulong holderCached = ulong.MaxValue;
    private Transform cursedTransform;
    private ulong cursedCached = ulong.MaxValue;
    private int crumbleShown;
    private readonly List<(Transform t, float start, Vector3 from, Vector3 spin)> crumbling = new List<(Transform, float, Vector3, Vector3)>();
    private float nextLocalShove;

    public Phase CurrentPhase => IsSpawned ? phase.Value : Phase.Idle;
    public bool InMatch => CurrentPhase != Phase.Idle;
    public float TimeLeft => IsSpawned ? timeLeft.Value : 0f;
    public ulong Holder => IsSpawned ? holder.Value : ulong.MaxValue;
    public ulong Loser => IsSpawned ? loser.Value : ulong.MaxValue;
    public IEnumerable<SumoScore> Scores { get { if (scores != null) foreach (var s in scores) yield return s; } }
    public bool LocalIsHolder => NetworkManager != null && Holder == NetworkManager.LocalClientId && InMatch;
    public float LocalShoveReady01 => Mathf.Clamp01(1f - (nextLocalShove - Time.time) / Mathf.Max(.1f, B.sumoShoveCooldown));

    /// <summary>体当たりをした・当たった（全員の画面。UI が受ける）：攻めた人・当てられた人（空振りは ulong.MaxValue）・貧乏神がうつったか。</summary>
    public static event Action<ulong, ulong, bool> Shoved;

    private static GameBalance B => GameBalance.Current;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { Instance = null; Shoved = null; }

    private void Awake()
    {
        scores = new NetworkList<SumoScore>();
        if (Instance != null && Instance != this) { Debug.LogError("[Sumo] BinbouSumoManager が 2 つあります。", this); return; }
        Instance = this;
        foreach (var ring in crumbleRings)
            if (ring != null) foreach (Transform piece in ring) home[piece] = (piece.localPosition, piece.localRotation);
        if (stageRoot != null) stageRoot.SetActive(false);
        if (binbou != null) binbou.gameObject.SetActive(false);
    }

    public override void OnDestroy()
    {
        base.OnDestroy();
        if (Instance == this) Instance = null;
        GameInputBlock.SetSumo(false);
    }

    public override void OnNetworkSpawn()
    {
        phase.OnValueChanged += OnPhaseChanged;
        crumbleLevel.OnValueChanged += OnCrumbleChanged;
        DayManager.OnMorningArrived += OnMorning;
        OnPhaseChanged(Phase.Idle, phase.Value);
        ShowCrumble(crumbleLevel.Value, true);
    }

    public override void OnNetworkDespawn()
    {
        phase.OnValueChanged -= OnPhaseChanged;
        crumbleLevel.OnValueChanged -= OnCrumbleChanged;
        DayManager.OnMorningArrived -= OnMorning;
        GameInputBlock.SetSumo(false);
    }

    // ================================================================ サーバー：始める・終える
    /// <summary>ゲームオーバーのときに DayManager から（サーバーだけ）。押し相撲を始めたら true（ゲームオーバーの画面はあとで出す）。</summary>
    public bool ServerTryStart(int rent)
    {
        if (!IsServer || !IsSpawned || phase.Value != Phase.Idle) return false;
        if (stageCenter == null || spawnPoints.Length == 0) return false;
        var players = NetworkManager.ConnectedClientsList.Where(c => c.PlayerObject != null).Select(c => c.ClientId).ToList();
        if (players.Count < Mathf.Max(1, B.sumoMinPlayers)) return false;

        pendingRent = rent;
        // 最初に貧乏神がとり憑くのは、ランダムに 1 人
        rules = new BinbouSumoRules(players, players[UnityEngine.Random.Range(0, players.Count)]);
        nextShoveAt.Clear();
        fallenUntil.Clear();
        scores.Clear();
        foreach (var p in players) scores.Add(new SumoScore { ClientId = p });
        holder.Value = rules.Holder;
        loser.Value = ulong.MaxValue;
        cursed.Value = ulong.MaxValue;
        crumbleLevel.Value = 0;
        timeLeft.Value = B.sumoMatchSeconds;
        phaseEndsAt = Time.time + B.sumoIntroSeconds;
        phase.Value = Phase.Intro;

        for (int i = 0; i < players.Count; i++) TeleportToSpawn(players[i], i);
        return true;
    }

    /// <summary>ホストが「とばす」：すぐに結果を出さずゲームオーバーの画面へ。</summary>
    public void ServerSkip()
    {
        if (!IsServer || phase.Value == Phase.Idle) return;
        Finish();
    }

    private void Finish()
    {
        phase.Value = Phase.Idle;
        crumbleLevel.Value = 0;
        // 部屋へ戻す（牢屋の人は牢屋へ。PlayerSpawnSync の決まりどおり）
        foreach (var c in NetworkManager.ConnectedClientsList)
            c.PlayerObject?.GetComponent<PlayerSpawnSync>()?.ServerRespawn();
        DayManager.Instance?.ServerShowGameOver(pendingRent);
    }

    private void TeleportToSpawn(ulong clientId, int index)
    {
        if (!NetworkManager.ConnectedClients.TryGetValue(clientId, out var client) || client.PlayerObject == null) return;
        var spawn = spawnPoints[index % spawnPoints.Length];
        client.PlayerObject.GetComponent<PlayerSpawnSync>()?.ServerTeleport(spawn.position, spawn.eulerAngles.y);
    }

    private void Update()
    {
        if (IsServer && IsSpawned) ServerUpdate();
        UpdateVisuals();
        if (IsSpawned && InMatch) UpdateLocalInput();
    }

    private void ServerUpdate()
    {
        if (phase.Value == Phase.Idle || rules == null) return;

        // 抜けた人を外す
        foreach (var p in rules.Players.ToList())
            if (!NetworkManager.ConnectedClients.ContainsKey(p)) { rules.Remove(p); RemoveScore(p); }
        if (rules.Players.Count == 0) { Finish(); return; }
        if (holder.Value != rules.Holder) holder.Value = rules.Holder;

        switch (phase.Value)
        {
            case Phase.Intro:
                if (Time.time >= phaseEndsAt)
                {
                    phase.Value = Phase.Fight;
                    for (int i = 0; i < rules.Players.Count; i++) TeleportToSpawn(rules.Players[i], i);
                }
                break;

            case Phase.Fight:
                rules.Tick(Time.deltaTime);
                timeLeft.Value = Mathf.Max(0f, timeLeft.Value - Time.deltaTime);
                if (crumbleLevel.Value < 1 && timeLeft.Value <= B.sumoCrumbleAtSecondsLeft) crumbleLevel.Value = 1;
                if (crumbleLevel.Value < 2 && timeLeft.Value <= B.sumoCrumble2AtSecondsLeft) crumbleLevel.Value = 2;
                CheckFalls();
                if (Time.time >= scoreSyncAt) { SyncScores(); scoreSyncAt = Time.time + .25f; }
                if (timeLeft.Value <= 0f)
                {
                    SyncScores();
                    loser.Value = rules.Loser();
                    cursed.Value = loser.Value;
                    phaseEndsAt = Time.time + B.sumoResultSeconds;
                    phase.Value = Phase.Result;
                    PlayClientRpc("sumo/bell");
                }
                break;

            case Phase.Result:
                if (Time.time >= phaseEndsAt) Finish();
                break;
        }
    }

    private void CheckFalls()
    {
        float floorY = stageCenter.position.y;
        for (int i = 0; i < rules.Players.Count; i++)
        {
            ulong id = rules.Players[i];
            if (fallenUntil.TryGetValue(id, out float until))
            {
                if (Time.time >= until) { fallenUntil.Remove(id); TeleportToSpawn(id, i); SetFallen(id, false); }
                continue;
            }
            if (!NetworkManager.ConnectedClients.TryGetValue(id, out var c) || c.PlayerObject == null) continue;
            if (c.PlayerObject.transform.position.y < floorY - B.sumoFallDepth)
            {
                fallenUntil[id] = Time.time + B.sumoRespawnSeconds;
                SetFallen(id, true);
                PlayClientRpc("sumo/fall");
            }
        }
    }

    private void SyncScores()
    {
        for (int i = 0; i < scores.Count; i++)
        {
            var s = scores[i];
            float sec = Mathf.Round(rules.HeldSeconds(s.ClientId) * 10f) / 10f;
            if (!Mathf.Approximately(s.Seconds, sec)) { s.Seconds = sec; scores[i] = s; }
        }
    }

    private void SetFallen(ulong id, bool fallen)
    {
        for (int i = 0; i < scores.Count; i++)
            if (scores[i].ClientId == id) { var s = scores[i]; s.Fallen = fallen; scores[i] = s; }
    }

    private void RemoveScore(ulong id)
    {
        for (int i = scores.Count - 1; i >= 0; i--) if (scores[i].ClientId == id) scores.RemoveAt(i);
    }

    // ================================================================ 体当たり
    private void UpdateLocalInput()
    {
        if (phase.Value != Phase.Fight) return;
        var mouse = UnityEngine.InputSystem.Mouse.current;
        if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;
        if (EscMenuUI.IsOpen || Time.time < nextLocalShove) return;
        var me = NetworkManager.LocalClient != null ? NetworkManager.LocalClient.PlayerObject : null;
        if (me == null) return;
        nextLocalShove = Time.time + B.sumoShoveCooldown;

        // 正面にいる、いちばん近い人（押した瞬間に 1 回だけ探す）
        ulong target = ulong.MaxValue;
        float best = float.MaxValue;
        Vector3 forward = Vector3.ProjectOnPlane(me.transform.forward, Vector3.up).normalized;
        foreach (var s in scores)
        {
            if (s.ClientId == NetworkManager.LocalClientId) continue;
            var other = FindPlayer(s.ClientId);
            if (other == null) continue;
            Vector3 to = other.position - me.transform.position;
            Vector3 flat = Vector3.ProjectOnPlane(to, Vector3.up);
            if (flat.magnitude > B.sumoShoveRange || Mathf.Abs(to.y) > 1.6f) continue;
            if (Vector3.Angle(forward, flat) > B.sumoShoveAngle) continue;
            if (flat.magnitude < best) { best = flat.magnitude; target = s.ClientId; }
        }
        // 自分も少し前へ出る（押した手ごたえ）
        me.GetComponent<PlayerMovement>()?.ApplyKnockback(forward * 4.5f);
        ShoveServerRpc(target);
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void ShoveServerRpc(ulong target, RpcParams rpcParams = default)
    {
        if (phase.Value != Phase.Fight || rules == null) return;
        ulong attacker = rpcParams.Receive.SenderClientId;
        if (!rules.Players.Contains(attacker)) return;
        if (nextShoveAt.TryGetValue(attacker, out float t) && Time.time < t - .1f) return;
        nextShoveAt[attacker] = Time.time + B.sumoShoveCooldown;

        bool hit = false, passed = false;
        if (target != ulong.MaxValue && rules.Players.Contains(target) && !fallenUntil.ContainsKey(target)
            && NetworkManager.ConnectedClients.TryGetValue(attacker, out var a) && a.PlayerObject != null
            && NetworkManager.ConnectedClients.TryGetValue(target, out var b) && b.PlayerObject != null)
        {
            Vector3 flat = Vector3.ProjectOnPlane(b.PlayerObject.transform.position - a.PlayerObject.transform.position, Vector3.up);
            // 位置は少し遅れて届くので、届く距離に余裕をみる（1 回だけの確かめ）
            if (flat.magnitude <= B.sumoShoveRange + .9f)
            {
                hit = true;
                Vector3 dir = flat.sqrMagnitude > .0001f ? flat.normalized : a.PlayerObject.transform.forward;
                KnockbackOwnerRpc(dir * B.sumoShoveSpeed + Vector3.up * B.sumoShoveLift, RpcTarget.Single(target, RpcTargetUse.Temp));
                passed = rules.OnShoveHit(attacker, target, B.sumoPassImmunity);
                if (passed) holder.Value = rules.Holder;
            }
        }
        ShovedClientRpc(attacker, hit ? target : ulong.MaxValue, passed);
    }

    [Rpc(SendTo.SpecifiedInParams)]
    private void KnockbackOwnerRpc(Vector3 velocity, RpcParams rpcParams = default)
    {
        var me = NetworkManager.LocalClient != null ? NetworkManager.LocalClient.PlayerObject : null;
        me?.GetComponent<PlayerMovement>()?.ApplyKnockback(velocity);
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void ShovedClientRpc(ulong attacker, ulong target, bool passed)
    {
        GameAudio.Play(target == ulong.MaxValue ? "sumo/whiff" : "sumo/shove", 1f, .08f);
        if (passed) { GameAudio.Play("sumo/swap"); GameAudio.Play("sumo/laugh", .8f); }
        Shoved?.Invoke(attacker, target, passed);
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void PlayClientRpc(string key) => GameAudio.Play(key);

    // ================================================================ 見た目（全員の画面）
    private void OnPhaseChanged(Phase old, Phase now)
    {
        bool on = now != Phase.Idle;
        if (stageRoot != null) stageRoot.SetActive(on);
        GameInputBlock.SetSumo(on);
        if (now == Phase.Intro) { GameAudio.Play("sumo/laugh"); crumbleShown = 0; ShowCrumble(0, true); }
        if (now == Phase.Fight) { GameAudio.Play("sumo/bell"); nextLocalShove = Time.time + .3f; }
        if (now == Phase.Idle) { crumbling.Clear(); ShowCrumble(0, true); }
        holderCached = ulong.MaxValue;
    }

    private void OnCrumbleChanged(int old, int level) => ShowCrumble(level, false);

    /// <summary>崩れるふち：level より外の輪を落とす（当たり判定はすぐ消す。見た目は少し落ちてから消える）。</summary>
    private void ShowCrumble(int level, bool instant)
    {
        for (int i = 0; i < crumbleRings.Length; i++)
        {
            var ring = crumbleRings[i];
            if (ring == null) continue;
            bool gone = i < level;
            foreach (var col in ring.GetComponentsInChildren<Collider>(true)) col.enabled = !gone;
            if (!gone || instant)
            {
                ring.gameObject.SetActive(!gone);
                if (!gone) ResetPieces(ring);
                continue;
            }
            if (i >= crumbleShown)
            {
                GameAudio.Play("sumo/crumble");
                int k = 0;
                foreach (Transform piece in ring)
                {
                    // 石の原点は土俵の真ん中なので、大きく回すと振り回される。少しだけ傾けて落とす
                    var spin = new Vector3(UnityEngine.Random.Range(-6f, 6f), 0f, UnityEngine.Random.Range(-6f, 6f));
                    crumbling.Add((piece, Time.time + (k++ % 6) * .08f, piece.localPosition, spin));
                }
            }
        }
        crumbleShown = Mathf.Max(crumbleShown, level);
        if (level == 0) crumbleShown = 0;
    }

    /// <summary>崩れたふちの石を元の位置へ（配置ツールが置いた位置は、各石の localPosition の y = 0・回転なし）。</summary>
    private void ResetPieces(Transform ring)
    {
        crumbling.RemoveAll(c => c.t != null && c.t.parent == ring);
        foreach (Transform piece in ring)
        {
            piece.gameObject.SetActive(true);
            if (home.TryGetValue(piece, out var pose)) piece.SetLocalPositionAndRotation(pose.pos, pose.rot);
        }
    }

    // 崩れる石の、置いてあった位置と向き（Awake で覚える）
    private readonly Dictionary<Transform, (Vector3 pos, Quaternion rot)> home = new Dictionary<Transform, (Vector3, Quaternion)>();

    private void UpdateVisuals()
    {
        // 崩れたふちの石が落ちていく
        for (int i = crumbling.Count - 1; i >= 0; i--)
        {
            var (t, start, from, spin) = crumbling[i];
            if (t == null) { crumbling.RemoveAt(i); continue; }
            float e = Time.time - start;
            if (e < 0f) continue;
            t.localPosition = from + Vector3.down * (4.9f * e * e);
            t.localRotation = (home.TryGetValue(t, out var pose) ? pose.rot : Quaternion.identity) * Quaternion.Euler(spin * e);
            if (e >= crumbleFallSeconds) { crumbling.RemoveAt(i); t.gameObject.SetActive(false); }
        }

        if (binbou == null) return;
        // 試合中：持っている人の頭の上。そうでなければ、負けた人の頭に小さく（次の回の 1 日目だけ）
        ulong follow = InMatch ? Holder : (IsSpawned ? cursed.Value : ulong.MaxValue);
        Transform target = null;
        if (InMatch)
        {
            if (follow != holderCached) { holderTransform = FindPlayer(follow); holderCached = follow; }
            target = holderTransform;
        }
        else if (follow != ulong.MaxValue)
        {
            if (follow != cursedCached) { cursedTransform = FindPlayer(follow); cursedCached = follow; }
            target = cursedTransform;
        }
        bool show = target != null;
        if (binbou.gameObject.activeSelf != show) binbou.gameObject.SetActive(show);
        if (!show) return;
        float scale = InMatch ? 1f : curseScale;
        binbou.localScale = Vector3.one * scale;
        Vector3 want = target.position + Vector3.up * (binbouHeadHeight * (InMatch ? 1f : .92f) + Mathf.Sin(Time.time * 3.1f) * binbouBob);
        binbou.position = Vector3.Lerp(binbou.position, want, 1f - Mathf.Exp(-binbouFollow * Time.deltaTime));
        if ((binbou.position - want).sqrMagnitude > 25f) binbou.position = want;   // 遠くへ飛んだら（移った・戻った）すぐ追いつく
        binbou.rotation = Quaternion.Slerp(binbou.rotation, Quaternion.Euler(0f, target.eulerAngles.y, 0f), 1f - Mathf.Exp(-6f * Time.deltaTime));
    }

    private void OnMorning()
    {
        // 次の回の 2 日目の朝で、負けた人の小さな貧乏神は帰る
        if (IsServer && DayManager.Instance != null && DayManager.Instance.CurrentDay >= 2) cursed.Value = ulong.MaxValue;
    }

    /// <summary>そのプレイヤーの体（持ち主の番号から。持ち主が変わったときだけ探す）。</summary>
    private Transform FindPlayer(ulong clientId)
    {
        if (clientId == ulong.MaxValue || NetworkManager == null) return null;
        foreach (var sync in FindObjectsByType<PlayerSpawnSync>())
            if (sync.OwnerClientId == clientId) return sync.transform;
        return null;
    }

    /// <summary>プレイヤーの名前（UI 用）。</summary>
    public static string NameOf(ulong clientId)
    {
        foreach (var p in FindObjectsByType<PlayerNameDisplay>())
            if (p.OwnerClientId == clientId) return string.IsNullOrEmpty(p.PlayerName) ? $"Player {clientId}" : p.PlayerName;
        return $"Player {clientId}";
    }

    /// <summary>プレイヤーの色（UI 用）。</summary>
    public static Color ColorOf(ulong clientId)
    {
        foreach (var p in FindObjectsByType<PlayerNameDisplay>())
            if (p.OwnerClientId == clientId)
                return PlayerNameDisplay.CharacterColors[Mathf.Clamp(p.CurrentColorIndex, 0, PlayerNameDisplay.CharacterColors.Length - 1)];
        return Color.white;
    }

#if UNITY_EDITOR
    /// <summary>配置ツールから：土俵の部品を入れる。</summary>
    public void EditorAssign(GameObject root, Transform center, Transform[] spawns, Transform[] rings, Transform god)
    {
        stageRoot = root; stageCenter = center; spawnPoints = spawns; crumbleRings = rings; binbou = god;
        UnityEditor.EditorUtility.SetDirty(this);
    }
#endif
}
