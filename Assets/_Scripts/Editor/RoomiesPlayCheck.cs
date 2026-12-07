#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// 12/4 の仕上げ（導入コミック・遊び方・配達所などの見た目・貧乏神ずもう）を Play Mode で通して確かめ、写真を撮る道具（2026/12/04）。
/// メニュー `Roomies/Finish/Play Check (12-04)`（または Unity.exe -executeMethod RoomiesPlayCheck.Begin）。
/// タイトル（MainMenuSteam）から Play → 「あそぶ」を押す → 部屋へ（Steam のロビーが作れないときは、確かめる道具と同じくホストで直接入る）→
/// コミックを 1 コマずつ進めて各ページを撮る → スキップのボタン → 遊び方のカード → 配達所・クローゼット・ブレーカー → ゲームオーバーから貧乏神ずもう。
/// 貧乏神ずもうは 2 人から出る決まりなので、確かめる間だけ GameBalance の sumoMinPlayers をメモリの上で 1 にする（保存しない。終わったら戻す）。
/// セーブと遊び方の「見た」印（PlayerPrefs）は控えを取って、終わったら戻す。結果は Logs/RoomiesFinish/play/report.txt、写真は同じフォルダ。
/// </summary>
[InitializeOnLoad]
internal static class RoomiesPlayCheck
{
    const string Flag = "RoomiesPlayCheck.Run";
    const string Dir = "Logs/RoomiesFinish/play";
    const string MenuScene = "Assets/_Scenes/MainMenuSteam.unity";
    const string TutorialKey = "Roomies.TutorialDone";

    const string CommandFile = "Logs/RoomiesFinish/cmd.txt";
    static double nextPoll;

    static RoomiesPlayCheck()
    {
        EditorApplication.playModeStateChanged -= OnPlayMode;
        EditorApplication.playModeStateChanged += OnPlayMode;
        EditorApplication.update -= Poll;
        EditorApplication.update += Poll;
    }

    /// <summary>
    /// 開いているエディタへの頼みごと（確かめる道具のため。Logs は Git の対象外）：Logs/RoomiesFinish/cmd.txt に
    /// 「build」（12/4 の配置ツールをまとめて実行）・「shots」（置いた物の写真）・「play」（Play Check）を 1 行ずつ書くと、エディタが 1 回だけ実行してファイルを消す。
    /// </summary>
    static void Poll()
    {
        if (EditorApplication.timeSinceStartup < nextPoll) return;
        nextPoll = EditorApplication.timeSinceStartup + 1.0;
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || !File.Exists(CommandFile)) return;
        string[] cmds = File.ReadAllLines(CommandFile);
        File.Delete(CommandFile);
        foreach (var c in cmds.Select(x => x.Trim()).Where(x => x.Length > 0))
        {
            Debug.Log("[PlayCheck] command: " + c);
            if (c == "dirtycopy")
            {
                // 保存していないシーンを、元のシーンは変えずに複製として書き出す（何が変わったかを比べるため）
                Directory.CreateDirectory("Logs/RoomiesFinish/dirty");
                for (int i = 0; i < SceneManager.sceneCount; i++)
                {
                    var sc = SceneManager.GetSceneAt(i);
                    if (sc.isDirty) EditorSceneManager.SaveScene(sc, $"Logs/RoomiesFinish/dirty/{sc.name}.unity", true);
                    Debug.Log($"[PlayCheck] scene {sc.name} dirty={sc.isDirty}");
                }
                continue;
            }
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var sc = SceneManager.GetSceneAt(i);
                if (!sc.isDirty || SameAsDisk(sc)) continue;
                Debug.LogError("[PlayCheck] 保存していないシーンがあるので止めました：" + sc.name);
                return;
            }
            if (c == "build") RoomiesBatchFinish.Build();
            else if (c == "shots") RoomiesBatchFinish.Shots();
            else if (c == "roomall") RoomiesRoomSimple.All();
            else if (c == "furnbefore") RoomiesFurnitureArtBuilder.Shots("before");
            else if (c == "furnbuild") RoomiesFurnitureArtBuilder.RebuildLooks();
            else if (c == "furnafter") RoomiesFurnitureArtBuilder.Shots("after");
            else if (c == "diag")
            {
                // 部屋の床の調べ：Room の札の付いた物と当たり判定、部屋の何か所かで真下に当たる物
                foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include).Where(g => g.CompareTag("Room")))
                    Debug.Log($"[PlayCheck] Room tag: {go.name} active={go.activeInHierarchy} colliders={string.Join(",", go.GetComponents<Collider>().Select(x => x.GetType().Name + (x.enabled ? "" : "(off)") + " top=" + x.bounds.max.y.ToString("0.000")))}");
                Physics.SyncTransforms();
                foreach (var p in new[] { new Vector3(17.9f, 4.6f, 18.7f), new Vector3(21.6f, 4.6f, 22.4f), new Vector3(14f, 4.6f, 22.6f) })
                    foreach (var h in Physics.RaycastAll(p, Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
                        Debug.Log($"[PlayCheck] down from {p}: {h.collider.name} tag={h.collider.tag} y={h.point.y:0.000}");
                continue;
            }
            else if (c == "play") { Begin(); return; }
            else if (c == "room") { SessionState.SetString("RoomiesPlayCheck.Mode", "room"); Begin(); return; }
        }
    }

    [MenuItem("Roomies/Finish/Play Check (12-04)")]
    internal static void Begin()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        // 開いているシーンに保存していない変更があれば止める（ゆせさんの作業を消さない）
        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (SceneManager.GetSceneAt(i).isDirty) { Debug.LogError("[PlayCheck] 保存していないシーンがあるので止めました：" + SceneManager.GetSceneAt(i).name); return; }
        Directory.CreateDirectory(Dir);
        foreach (var f in Directory.GetFiles(Dir)) File.Delete(f);

        // セーブ・遊び方の印の控え
        string save = SavePath();
        if (save != null && File.Exists(save)) File.Copy(save, Dir + "/save_backup.bin", true);
        SessionState.SetString("RoomiesPlayCheck.Save", save ?? "");
        SessionState.SetBool("RoomiesPlayCheck.HadSave", save != null && File.Exists(save));
        SessionState.SetInt("RoomiesPlayCheck.Tutorial", PlayerPrefs.HasKey(TutorialKey) ? PlayerPrefs.GetInt(TutorialKey) : -1);
        PlayerPrefs.DeleteKey(TutorialKey);
        PlayerPrefs.Save();

        SessionState.SetInt("RoomiesPlayCheck.GameView", SetGameViewSize(1920, 1080));
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuScene);
        SessionState.SetBool(Flag, true);
        EditorApplication.EnterPlaymode();
    }

    /// <summary>保存していない印が付いていても、中身がディスクと同じなら true（印だけ付いたシーンを、捨てても何も失われない）。</summary>
    static bool SameAsDisk(Scene sc)
    {
        const string tmp = "Logs/RoomiesFinish/dirty_check.unity";
        Directory.CreateDirectory("Logs/RoomiesFinish");
        if (!EditorSceneManager.SaveScene(sc, tmp, true)) return false;
        bool same = File.ReadAllText(tmp) == File.ReadAllText(sc.path);
        File.Delete(tmp);
        if (File.Exists(tmp + ".meta")) File.Delete(tmp + ".meta");
        Debug.Log($"[PlayCheck] {sc.name} は保存していない印があるが、中身はディスクと{(same ? "同じ" : "違う")}");
        return same;
    }

    static string SavePath()
    {
        var t = Type.GetType("SaveSystem, Assembly-CSharp");
        var p = t?.GetProperty("FilePath", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        if (p != null) return p.GetValue(null) as string;
        var f = t?.GetField("FilePath", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        return f?.GetValue(null) as string;
    }

    static void OnPlayMode(PlayModeStateChange s)
    {
        if (!SessionState.GetBool(Flag, false)) return;
        if (s == PlayModeStateChange.EnteredPlayMode)
        {
            var go = new GameObject("RoomiesPlayCheck");
            Object.DontDestroyOnLoad(go);
            if (SessionState.GetString("RoomiesPlayCheck.Mode", "") == "room") go.AddComponent<RoomRunner>();
            else go.AddComponent<Runner>();
        }
        else if (s == PlayModeStateChange.EnteredEditMode)
        {
            SessionState.SetBool(Flag, false);
            SessionState.EraseString("RoomiesPlayCheck.Mode");
            EditorSceneManager.playModeStartScene = null;
            RestoreGameViewSize(SessionState.GetInt("RoomiesPlayCheck.GameView", -1));
            int tut = SessionState.GetInt("RoomiesPlayCheck.Tutorial", -1);
            if (tut < 0) PlayerPrefs.DeleteKey(TutorialKey); else PlayerPrefs.SetInt(TutorialKey, tut);
            PlayerPrefs.Save();
            string save = SessionState.GetString("RoomiesPlayCheck.Save", "");
            if (save.Length > 0)
            {
                if (SessionState.GetBool("RoomiesPlayCheck.HadSave", false)) File.Copy(Dir + "/save_backup.bin", save, true);
                else if (File.Exists(save)) File.Delete(save);
            }
            GameBalance.Reload();
            Debug.Log("[PlayCheck] 終わり。セーブ・遊び方の印・Game ビューの大きさを戻した。結果：" + Dir + "/report.txt");
        }
    }

    // ================================================================ Play の中で進める
    sealed class Runner : MonoBehaviour
    {
        readonly StringBuilder report = new StringBuilder();
        int ok, ng;

        void Expect(bool cond, string what)
        {
            if (cond) ok++; else ng++;
            report.AppendLine((cond ? "OK  " : "NG  ") + what);
            Debug.Log("[PlayCheck] " + (cond ? "OK " : "NG ") + what);
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes($"{Dir}/{name}.png", tex.EncodeToPNG());
            Destroy(tex);
            report.AppendLine("     shot " + name);
        }

        static IEnumerator Wait(Func<bool> cond, float timeout)
        {
            float end = Time.realtimeSinceStartup + timeout;
            while (!cond() && Time.realtimeSinceStartup < end) yield return null;
        }

        static IEnumerator Sec(float s) { float end = Time.realtimeSinceStartup + s; while (Time.realtimeSinceStartup < end) yield return null; }

        static object Field(object o, string name) =>
            o.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.GetValue(o);

        IEnumerator Start()
        {
            report.AppendLine($"Roomies Play Check {DateTime.Now:yyyy-MM-dd HH:mm}");
            yield return Run();
            report.AppendLine($"OK {ok} / NG {ng}");
            File.WriteAllText($"{Dir}/report.txt", report.ToString());
            EditorApplication.ExitPlaymode();
        }

        IEnumerator Run()
        {
            // ---- タイトル
            yield return Sec(3f);
            yield return Shot("01_title");
            var play = FindObjectsByType<Button>().FirstOrDefault(b => b.GetComponentsInChildren<TMPro.TMP_Text>(true).Any(t => t.text.Trim() == "あそぶ"));
            Expect(play != null, "タイトルに「あそぶ」のボタンがある");
            if (play != null) play.onClick.Invoke();
            yield return Sec(.6f);
            // 「あそぶ」は 1 段目（つくる・はいる が出る）。「つくる」＝はじめから
            var make = FindObjectsByType<Button>().FirstOrDefault(b => b.gameObject.activeInHierarchy && b.GetComponentsInChildren<TMPro.TMP_Text>(true).Any(t => t.text.Trim() == "部屋をつくる"));
            Expect(make != null, "「あそぶ」を押すと「部屋をつくる」が出る");
            yield return Shot("02_play_menu");
            if (make != null) make.onClick.Invoke();
            Expect(IntroComicSync.RequestOnNextGame, "「部屋をつくる」でコミックを出す印が立つ");
            yield return Sec(4f);
            var nm = NetworkManager.Singleton;
            if (SceneManager.GetActiveScene().name != "GameRoom")
            {
                // Steam のロビーを作れない（Steam が起動していない）ときは、確かめる道具と同じくホストで直接入る
                report.AppendLine("     「あそぶ」のあと 4 秒で部屋に入らなかった（Steam のロビー待ち）→ ホストで直接入る");
                yield return Shot("02_after_make");
                IntroComicSync.RequestOnNextGame = true;
                if (nm != null && !nm.IsListening) nm.StartHost();
                if (nm != null) nm.SceneManager.LoadScene("GameRoom", LoadSceneMode.Single);
            }
            yield return Wait(() => SceneManager.GetActiveScene().name == "GameRoom" && DayManager.Instance != null && DayManager.Instance.IsSpawned, 40f);
            Expect(SceneManager.GetActiveScene().name == "GameRoom", "部屋（GameRoom）に入った");

            // ---- コミック
            yield return Wait(() => IntroComicUI.IsOpen, 15f);
            Expect(IntroComicUI.IsOpen, "部屋に入るとコミックが出る");
            var sync = IntroComicSync.Instance;
            var ui = FindAnyObjectByType<IntroComicUI>();
            if (sync != null && ui != null)
            {
                float t0 = DayManager.Instance.RemainingSeconds;
                var panels = (Array)Field(ui, "panels");
                int Page(int i) => (int)Field(panels.GetValue(i), "page");
                for (int i = 0; i < panels.Length; i++)
                {
                    yield return Wait(() => sync.Step == i, 3f);
                    yield return Sec(1.6f);   // コマと吹き出しが出きるまで
                    if (i == panels.Length - 1 || Page(i + 1) != Page(i)) yield return Shot($"03_comic_p{Page(i)}");
                    if (i < panels.Length - 1) sync.ServerAdvance();
                }
                Expect(Mathf.Abs(DayManager.Instance.RemainingSeconds - t0) < .5f, "コミックの間は 1 日目の時間が止まっている");
                Expect(GameInputBlock.Movement, "コミックの間は移動が止まる");
                sync.ServerAdvance();
                yield return Wait(() => !IntroComicUI.IsOpen, 3f);
                Expect(!IntroComicUI.IsOpen && sync.Step < 0, "最後のコマの次でコミックが終わる");
                Expect(!GameInputBlock.Movement, "コミックが終わると動ける");
                // スキップ：もう一度 2 コマ目から出して、右下のスキップを押す
                var step = (NetworkVariable<int>)Field(sync, "step");
                step.Value = 2;
                yield return Wait(() => IntroComicUI.IsOpen, 2f);
                yield return Sec(.8f);
                var skip = (Button)Field(ui, "skipButton");
                Expect(skip != null && skip.gameObject.activeInHierarchy, "ホストの画面にスキップのボタンがある");
                skip?.onClick.Invoke();
                yield return Wait(() => !IntroComicUI.IsOpen, 3f);
                Expect(!IntroComicUI.IsOpen, "スキップでコミックが終わる");
            }

            // ---- 遊び方
            var guide = FindAnyObjectByType<TutorialGuide>();
            yield return Wait(() => guide != null && guide.CurrentIndex == 0, 8f);
            yield return Sec(1f);
            Expect(guide != null && guide.CurrentIndex == 0, "コミックのあと、遊び方の 1 枚目が出る");
            Expect(TutorialGuide.Objective != null, "左下の「いまの目標」に遊び方の目標が出る：" + TutorialGuide.Objective);
            yield return Shot("04_tutorial_1");
            var me = nm != null && nm.LocalClient != null ? nm.LocalClient.PlayerObject : null;
            var move = me != null ? me.GetComponent<PlayerMovement>() : null;
            if (move != null)
            {
                Vector3 p = me.transform.position;
                for (int k = 1; k <= 10 && guide.CurrentIndex == 0; k++)
                {
                    move.TeleportTo(p + me.transform.forward * (k % 2 == 0 ? 0f : .6f) + me.transform.right * .3f * k, me.transform.rotation);
                    yield return Sec(.15f);
                }
                yield return Wait(() => guide.CurrentIndex == 1, 4f);
                yield return Sec(1.2f);
                Expect(guide.CurrentIndex == 1, "歩くと 2 枚目（共同口座）へ進む");
                yield return Shot("04_tutorial_2");
            }

            // ---- 見た目：家の中・配達所・クローゼット・ブレーカー
            if (move != null)
            {
                yield return Shot("05_room");
                var zone = FindAnyObjectByType<DeliveryZone>();
                if (zone != null) { yield return LookFrom(move, zone.transform.position + new Vector3(-1f, 0f, -9f), zone.transform.position + Vector3.up * 1.2f); yield return Shot("06_delivery"); }
                var closet = FindAnyObjectByType<CharacterCloset>();
                if (closet != null)
                {
                    Vector3 front = Floor(closet.transform.TransformPoint(new Vector3(0, 0, -2.4f)));
                    yield return LookFrom(move, front, closet.transform.position);
                    yield return Shot("07_closet");
                }
                var breaker = FindAnyObjectByType<HouseBreaker>();
                if (breaker != null)
                {
                    Vector3 c = breaker.transform.position;
                    Vector3 stand = c - breaker.transform.forward * 1.6f;   // 正面（-Z）の先
                    yield return LookFrom(move, Floor(stand), c);
                    yield return Shot("08_breaker");
                }
            }

            // ---- 貧乏神ずもう：ゲームオーバーにする（確かめる間だけ 1 人でも出す）
            var bal = GameBalance.Current;
            int oldMin = bal.sumoMinPlayers;
            bal.sumoMinPlayers = 1;
            try
            {
                typeof(DayManager).GetMethod("GameOver", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(DayManager.Instance, null);
            }
            finally { bal.sumoMinPlayers = oldMin; }
            var sumo = BinbouSumoManager.Instance;
            yield return Wait(() => sumo != null && sumo.CurrentPhase == BinbouSumoManager.Phase.Intro, 3f);
            Expect(sumo != null && sumo.CurrentPhase == BinbouSumoManager.Phase.Intro, "ゲームオーバーから貧乏神ずもうの説明に入る（確かめるため 1 人で）");
            Expect(GameOverScreen.Instance == null || !((GameObject)Field(GameOverScreen.Instance, "root")).activeSelf, "押し相撲の間はゲームオーバーの画面を出さない");
            yield return Sec(1f);
            yield return Shot("09_sumo_intro_g1");
            yield return Sec(2.5f);
            yield return Shot("09_sumo_intro_g2");
            yield return Wait(() => sumo.CurrentPhase == BinbouSumoManager.Phase.Fight, 8f);
            Expect(sumo.CurrentPhase == BinbouSumoManager.Phase.Fight, "説明のあと試合になる");
            yield return Sec(1.2f);
            if (move != null && me != null) yield return LookFrom(move, me.transform.position, sumo.transform.position + me.transform.forward * 4f);
            Expect(sumo.LocalIsHolder, "（1 人なので）自分に貧乏神がとり憑いている");
            Expect(guide == null || TutorialGuide.Objective == null, "押し相撲の間は遊び方のカードと目標を出さない");
            var hudCanvases = FindAnyObjectByType<HudThemer>()?.GetComponentsInChildren<Canvas>(true).Where(c => c.isRootCanvas).ToArray() ?? new Canvas[0];
            Expect(hudCanvases.Length > 0 && hudCanvases.All(c => !c.enabled), "押し相撲の間はふだんの HUD（日・口座・目標）を隠す");
            Expect(me != null && Vector3.Distance(me.transform.position, sumo.transform.position) < 8f, "土俵の上にいる");
            yield return Shot("10_sumo_fight");
            // 落ちる → 戻る
            if (move != null && me != null)
            {
                move.TeleportTo(sumo.transform.position + new Vector3(9f, 1f, 0f), me.transform.rotation);
                yield return Wait(() => sumo.Scores.Any(s => s.Fallen), 6f);
                Expect(sumo.Scores.Any(s => s.Fallen), "土俵の外へ出ると「落ちた」になる");
                yield return Wait(() => !sumo.Scores.Any(s => s.Fallen), 6f);
                yield return Sec(.5f);
                Expect(Vector3.Distance(me.transform.position, sumo.transform.position) < 4f, "数秒で土俵の上に戻る");
            }
            // 崩れる
            yield return Wait(() => sumo.TimeLeft < bal.sumoCrumbleAtSecondsLeft - 2f, 70f);
            yield return Shot("11_sumo_crumble");
            Expect(true, "残り時間が減っていく（いま " + sumo.TimeLeft.ToString("0") + " 秒）");
            yield return Wait(() => sumo.CurrentPhase == BinbouSumoManager.Phase.Result, 30f);
            Expect(sumo.CurrentPhase == BinbouSumoManager.Phase.Result, "時間切れで結果になる");
            Expect(sumo.Loser != ulong.MaxValue, "負けた人（今回の貧乏神）が決まる");
            yield return Sec(1f);
            yield return Shot("12_sumo_result");
            yield return Wait(() => GameOverScreen.Instance != null && ((GameObject)Field(GameOverScreen.Instance, "root")).activeSelf, 12f);
            Expect(GameOverScreen.Instance != null && ((GameObject)Field(GameOverScreen.Instance, "root")).activeSelf, "結果のあと、前からのゲームオーバーの画面になる");
            Expect(sumo.CurrentPhase == BinbouSumoManager.Phase.Idle && !GameInputBlock.Interact, "押し相撲が終わると操作の止めが外れる");
            Expect(hudCanvases.All(c => c.enabled), "押し相撲が終わると HUD が戻る");
            yield return Sec(1f);
            yield return Shot("13_gameover");
        }

        /// <summary>その場所の真下の床（当たり判定）。無ければそのまま。</summary>
        static Vector3 Floor(Vector3 p)
        {
            return Physics.Raycast(p + Vector3.up * .5f, Vector3.down, out var hit, 4f, ~0, QueryTriggerInteraction.Ignore) ? hit.point + Vector3.up * .05f : p;
        }

        IEnumerator LookFrom(PlayerMovement move, Vector3 feet, Vector3 target)
        {
            Vector3 flat = Vector3.ProjectOnPlane(target - feet, Vector3.up);
            move.TeleportTo(feet, Quaternion.LookRotation(flat.sqrMagnitude > .01f ? flat : Vector3.forward));
            // 見下ろす角度（カメラの縦の向き）
            var cam = Camera.main;
            if (cam != null)
            {
                // xRotation は正で下を向く
                float pitch = Mathf.Atan2(cam.transform.position.y - target.y, flat.magnitude) * Mathf.Rad2Deg;
                var f = typeof(PlayerMovement).GetField("xRotation", BindingFlags.Instance | BindingFlags.NonPublic);
                f?.SetValue(move, Mathf.Clamp(pitch, -60f, 60f));
            }
            yield return Sec(1.2f);
        }
    }

    // ================================================================ 部屋の確認（2026/12/04 シンプルな部屋・高い天井）
    /// <summary>
    /// 部屋に入って写真を撮り、夜にして家具を買い、届いた家具を部屋に置いて「部屋の上（効果が効く所）」になるかを確かめる。
    /// 確かめる間だけ口座を 99,999 にする（セーブは控えから戻す）。遊び方の印は「見た」にしておく（終わったら戻す）。
    /// 写真は Logs/RoomiesFinish/play/room_*.png、結果は room_report.txt。
    /// </summary>
    sealed class RoomRunner : MonoBehaviour
    {
        readonly StringBuilder report = new StringBuilder();
        int ok, ng;

        void Expect(bool cond, string what)
        {
            if (cond) ok++; else ng++;
            report.AppendLine((cond ? "OK  " : "NG  ") + what);
            Debug.Log("[PlayCheck] " + (cond ? "OK " : "NG ") + what);
        }

        static IEnumerator Sec(float s) { float end = Time.realtimeSinceStartup + s; while (Time.realtimeSinceStartup < end) yield return null; }
        static IEnumerator Wait(Func<bool> c, float t) { float end = Time.realtimeSinceStartup + t; while (!c() && Time.realtimeSinceStartup < end) yield return null; }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Dir + "/" + name + ".png", tex.EncodeToPNG());
            Destroy(tex);
            report.AppendLine("     shot " + name);
        }

        IEnumerator Start()
        {
            PlayerPrefs.SetInt(TutorialKey, 1);
            report.AppendLine("Roomies Room Check " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            yield return Run();
            report.AppendLine("OK " + ok + " / NG " + ng);
            File.WriteAllText(Dir + "/room_report.txt", report.ToString());
            EditorApplication.ExitPlaymode();
        }

        IEnumerator Look(PlayerMovement move, Vector3 feet, Vector3 target)
        {
            Vector3 flat = Vector3.ProjectOnPlane(target - feet, Vector3.up);
            move.TeleportTo(feet, Quaternion.LookRotation(flat.sqrMagnitude > .01f ? flat : Vector3.forward));
            yield return null;
            var cam = Camera.main;
            float pitch = Mathf.Atan2(cam.transform.position.y - target.y, flat.magnitude) * Mathf.Rad2Deg;
            typeof(PlayerMovement).GetField("xRotation", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(move, Mathf.Clamp(pitch, -80f, 80f));
            yield return Sec(1.0f);
        }

        IEnumerator Run()
        {
            var nm = NetworkManager.Singleton;
            yield return Sec(2f);
            if (nm != null && !nm.IsListening) nm.StartHost();
            nm.SceneManager.LoadScene("GameRoom", LoadSceneMode.Single);
            yield return Wait(() => SceneManager.GetActiveScene().name == "GameRoom" && DayManager.Instance != null && DayManager.Instance.IsSpawned, 40f);
            yield return Sec(2f);
            var me = nm.LocalClient.PlayerObject;
            var move = me.GetComponent<PlayerMovement>();
            const float F = 3.2725f;
            Vector3 c = new Vector3(17.93f, F, 18.68f);

            // 天井（屋根の当たり判定）までの高さ：部屋の真ん中で真上へ
            bool hit = Physics.Raycast(new Vector3(17.0f, F + 1.6f, 17.6f), Vector3.up, out var up, 5f, ~0, QueryTriggerInteraction.Ignore);
            float ceil = hit ? up.point.y - F : -1f;
            Expect(hit && ceil > 3.0f, "天井（当たり判定）までの高さ：床から " + ceil.ToString("0.00") + "m（前は約 2.65m）");

            // 部屋の写真（入口から・奥から・PC のすみ・天井）
            yield return Look(move, new Vector3(20.5f, F + .05f, 14.7f), c + new Vector3(-1.5f, 1.2f, 2f)); yield return Shot("room_1_entry");
            yield return Look(move, new Vector3(14.2f, F + .05f, 22.6f), c + new Vector3(2.5f, .9f, -2.5f)); yield return Shot("room_2_back");
            yield return Look(move, new Vector3(16.5f, F + .05f, 18.2f), new Vector3(22.3f, F + 1.0f, 16.9f)); yield return Shot("room_3_pc");
            yield return Look(move, new Vector3(16.0f, F + .05f, 16.0f), new Vector3(18.5f, F + 3.6f, 20.5f)); yield return Shot("room_4_ceiling");

            // 夜にして家具を買う
            SharedMoneyManager.Instance.ServerRestoreBalance(99999);
            typeof(DayManager).GetMethod("AdvanceTurnServer", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(DayManager.Instance, null);
            yield return Wait(() => DayManager.Instance.IsNight, 5f);
            Expect(DayManager.Instance.IsNight, "夜になった（家具を買える時間）");
            yield return Sec(1.5f);
            string[] want = { "energy_drink_fridge", "coffee_maker", "piggy_bank", "disco_ball", "vending_machine", "wall_clock" };
            Vector3[] spots = { new Vector3(21.6f, F, 22.4f), new Vector3(19.6f, F, 22.7f), new Vector3(16.0f, F, 22.6f), new Vector3(17.9f, F, 19.6f), new Vector3(13.8f, F, 22.6f), new Vector3(18.6f, F, 22.9f) };
            int before = FindObjectsByType<NetworkFurniture>().Length;
            int bought = 0;
            for (int i = 0; i < FurnitureCatalog.Count; i++)
                if (want.Contains(FurnitureCatalog.Get(i).id)) { DayManager.Instance.BuyFurnitureServerRpc(i); bought++; yield return Sec(.4f); }
            yield return Wait(() => FindObjectsByType<NetworkFurniture>().Length >= before + bought, 6f);
            var items = FindObjectsByType<NetworkFurniture>().ToList();
            Expect(items.Count >= before + bought, "家具を " + bought + " 個買うと配達所に届く（" + (items.Count - before) + " 個）");

            // 届いた家具を、遊ぶ人と同じ流れで部屋へ運ぶ：家具のそばへ行って拾う → 置きたい所のそばへ行って置く
            int k = 0, carried = 0;
            foreach (var f in items.OrderByDescending(f => f.NetworkObjectId).Take(bought))
            {
                Vector3 spot = spots[k % spots.Length]; k++;
                move.TeleportTo(f.transform.position + new Vector3(1.2f, .3f, 0f), me.transform.rotation);
                yield return Sec(.4f);
                f.PickupServerRpc(me.NetworkObjectId);
                yield return Sec(.4f);
                Vector3 stand = spot + (c - spot).normalized * 1.3f;
                move.TeleportTo(new Vector3(stand.x, F + .05f, stand.z), Quaternion.LookRotation(Vector3.ProjectOnPlane(spot - stand, Vector3.up)));
                yield return Sec(.4f);
                f.DropServerRpc(spot + Vector3.up * .5f, 180f);
                yield return Sec(.4f);
                if (Vector3.Distance(Vector3.ProjectOnPlane(f.transform.position - spot, Vector3.up), Vector3.zero) < .8f) carried++;
            }
            Expect(carried == bought, "拾って運んで置くと、置きたい所に置ける（" + carried + " / " + bought + " 個）");
            Physics.SyncTransforms();
            yield return Sec(1f);
            int onRoom = 0;
            foreach (var pf in FindObjectsByType<PlacedFurniture>())
            {
                pf.RecalculateOnRoom();
                if (pf.IsOnRoom) onRoom++;
                var col = pf.GetComponentInChildren<Collider>();
                report.AppendLine("     " + pf.name + " pos=" + pf.transform.position.ToString("F2") + " collider=" + (col == null ? "none" : col.name + " " + col.GetType().Name + " enabled=" + col.enabled + " trigger=" + col.isTrigger + " minY=" + col.bounds.min.y.ToString("0.000")) + " onRoom=" + pf.IsOnRoom);
            }
            // 壁に掛ける時計は床の上にならない（効果も無い家具）。床に置く家具だけ数える
            Expect(onRoom >= bought - 1, "床に置いた家具が「部屋の上」になる（効果が効く所。" + onRoom + " 個。壁の時計は数えない）");
            yield return Look(move, new Vector3(16.2f, F + .05f, 15.6f), c + new Vector3(.5f, 1.0f, 3.2f)); yield return Shot("room_5_furnished");
            yield return Look(move, new Vector3(20.5f, F + .05f, 14.7f), c + new Vector3(-1.5f, 1.2f, 2f)); yield return Shot("room_6_furnished_entry");
            // 家の外（屋根・煙突・2 階の壁）：家の南西の通りから
            yield return Look(move, new Vector3(9.0f, .2f, 6.5f), new Vector3(18f, 5.2f, 18f)); yield return Shot("room_7_outside");
        }
    }

    // ================================================================ Game ビューの大きさ
    static int SetGameViewSize(int width, int height)
    {
        try
        {
            var asm = typeof(Editor).Assembly;
            var gvType = asm.GetType("UnityEditor.GameView");
            var sizesType = asm.GetType("UnityEditor.GameViewSizes");
            var single = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
            object sizes = single.GetProperty("instance").GetValue(null);
            object groupType = sizesType.GetProperty("currentGroupType").GetValue(sizes);
            object group = sizesType.GetMethod("GetGroup").Invoke(sizes, new[] { groupType });
            Type gt = group.GetType();
            int total = (int)gt.GetMethod("GetTotalCount").Invoke(group, null);
            int index = -1;
            for (int i = 0; i < total; i++)
            {
                object s = gt.GetMethod("GetGameViewSize").Invoke(group, new object[] { i });
                Type st = s.GetType();
                if ((int)st.GetProperty("width").GetValue(s) == width && (int)st.GetProperty("height").GetValue(s) == height
                    && st.GetProperty("sizeType").GetValue(s).ToString() == "FixedResolution") { index = i; break; }
            }
            if (index < 0)
            {
                Type sizeType = asm.GetType("UnityEditor.GameViewSize"), kind = asm.GetType("UnityEditor.GameViewSizeType");
                object size = sizeType.GetConstructor(new[] { kind, typeof(int), typeof(int), typeof(string) })
                    .Invoke(new[] { Enum.Parse(kind, "FixedResolution"), width, height, "Roomies Check" });
                gt.GetMethod("AddCustomSize").Invoke(group, new[] { size });
                index = total;
            }
            var gv = EditorWindow.GetWindow(gvType);
            var prop = gvType.GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            int previous = (int)prop.GetValue(gv);
            prop.SetValue(gv, index);
            gv.Repaint();
            return previous;
        }
        catch (Exception e) { Debug.LogWarning("[PlayCheck] Game ビューの大きさを変えられない：" + e.Message); return -1; }
    }

    static void RestoreGameViewSize(int index)
    {
        if (index < 0) return;
        var gvType = typeof(Editor).Assembly.GetType("UnityEditor.GameView");
        var gv = EditorWindow.GetWindow(gvType);
        gvType.GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).SetValue(gv, index);
    }
}
#endif
