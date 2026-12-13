#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// 12/4 の配置ツールをまとめて実行する・確認の写真を撮る（エディタが開いていないときに batchmode で使う。2026/12/04）。
///   Unity.exe -batchmode -projectPath . -executeMethod RoomiesBatchFinish.Build -logFile Temp/RoomiesFinish/build.log -quit
///   Unity.exe -batchmode -projectPath . -executeMethod RoomiesBatchFinish.Shots -logFile Temp/RoomiesFinish/shots.log -quit
/// Build はシーンとプレハブを書きかえて保存する。Shots は撮るだけ（シーンは保存しない）。写真は Logs/RoomiesFinish/shots/。
/// エディタの中からも同じメニュー（Roomies/Finish/Batch …）で実行できる。
/// </summary>
internal static class RoomiesBatchFinish
{
    const string GameRoom = "Assets/_Scenes/GameRoom.unity";
    const string GameRoomUI = "Assets/_Scenes/GameRoomUI.unity";
    const string Menu = "Assets/_Scenes/MainMenuSteam.unity";
    // Temp は Unity が終わるときに消すので、残る Logs に書く（Git の対象外）
    const string ShotDir = "Logs/RoomiesFinish/shots";

    static void Log(string m) => Debug.Log("[BatchFinish] " + m);

    static void OpenRooms()
    {
        EditorSceneManager.OpenScene(GameRoom, OpenSceneMode.Single);
        EditorSceneManager.OpenScene(GameRoomUI, OpenSceneMode.Additive);
    }

    [MenuItem("Roomies/Finish/Batch - Build All (12-04)")]
    internal static void Build()
    {
        int step = 0;
        void Do(string name, Action a)
        {
            step++;
            Log($"{step}. {name}");
            a();
        }
        try
        {
            OpenRooms();
            Do("Place Intro Comic Sync", RoomiesIntroComicBuilder.PlaceSync);
            Do("Sumo Build Stage", RoomiesSumoBuilder.BuildStage);
            Do("Finish 4 Delivery Yard", RoomiesFinishBuilder.DeliveryYard);
            OpenRooms();   // 町のプレハブを書きかえたので開き直す
            Do("Build Intro Comic", RoomiesIntroComicBuilder.Build);
            Do("Build Tutorial UI", RoomiesTutorialBuilder.Build);
            Do("Build Sumo UI", RoomiesSumoBuilder.BuildUI);
            Do("Finish 1 Closet", RoomiesFinishBuilder.Closet);
            Do("Finish 2 Paper Bag", RoomiesFinishBuilder.PaperBag);
            Do("Finish 3 Breaker", RoomiesFinishBuilder.Breaker);
            OpenRooms();
            Do("Finish 5 Breaker Faces Room", RoomiesFinishBuilder.BreakerFacesRoom);
            AssetDatabase.SaveAssets();
            Log("BUILD OK");
        }
        catch (Exception e)
        {
            Debug.LogError($"[BatchFinish] BUILD FAILED at step {step}: {e}");
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }

    // ================================================================ 写真
    [MenuItem("Roomies/Finish/Batch - Shots (12-04)")]
    internal static void Shots()
    {
        Directory.CreateDirectory(ShotDir);
        try
        {
            TitleShot();
            OpenRooms();
            Scene room = SceneManager.GetSceneByName("GameRoom"), ui = SceneManager.GetSceneByName("GameRoomUI");
            var spawn = Find<SpawnPoint>(room).FirstOrDefault();
            Vector3 eye = spawn != null ? spawn.transform.position + Vector3.up * 1.55f : new Vector3(18, 4.8f, 12);
            Vector3 look = eye + (spawn != null ? spawn.transform.forward : Vector3.forward) * 4f;

            ComicShots(room, ui, eye, look);
            TutorialShot(room, ui, eye, look);
            PlaceShots(room);
            SumoShots(room, ui);
            BagShot();
            Log("SHOTS OK");
            // 開いているエディタで撮ったときは、撮るために変えた物（土俵を出す・UI を出す）を残さないよう、シーンをディスクから開き直す
            if (!Application.isBatchMode) OpenRooms();
        }
        catch (Exception e)
        {
            Debug.LogError("[BatchFinish] SHOTS FAILED: " + e);
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }

    static T[] Find<T>(Scene s) where T : Component => s.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true)).ToArray();

    /// <summary>カメラで撮る。overlays は画面に重ねる UI（撮る間だけ ScreenSpaceCamera にする。保存しないので戻さない）。</summary>
    static void Shot(string name, Vector3 pos, Vector3 target, Scene[] scenes, Canvas[] overlays = null, float fov = 55f, Camera use = null)
    {
        const int W = 1600, H = 900;
        var go = new GameObject("Shot Camera");
        SceneManager.MoveGameObjectToScene(go, scenes[0]);
        var cam = go.AddComponent<Camera>();
        if (use != null) { cam.CopyFrom(use); pos = use.transform.position; target = pos + use.transform.forward; fov = use.fieldOfView; }
        ulong mask = 0;
        foreach (var s in scenes) mask |= EditorSceneManager.GetSceneCullingMask(s);
        cam.overrideSceneCullingMask = mask;
        cam.transform.position = pos;
        cam.transform.LookAt(target);
        cam.fieldOfView = fov;
        cam.nearClipPlane = .05f; cam.farClipPlane = 1000f;
        if (use == null) cam.clearFlags = CameraClearFlags.Skybox;
        if (overlays != null)
            foreach (var c in overlays.Where(c => c != null).OrderBy(c => c.sortingOrder))
            {
                c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = .3f - c.sortingOrder * .000001f;
            }
        var rt = new RenderTexture(W, H, 24) { antiAliasing = 4 };
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        var prev = RenderTexture.active;
        try
        {
            cam.targetTexture = rt;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            cam.Render();   // TMP・影の初回を落ち着かせる
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            File.WriteAllBytes($"{ShotDir}/{name}.png", tex.EncodeToPNG());
            Log("shot " + name);
        }
        finally
        {
            RenderTexture.active = prev;
            cam.targetTexture = null;
            Object.DestroyImmediate(tex); Object.DestroyImmediate(rt); Object.DestroyImmediate(go);
        }
    }

    static void Show(CanvasGroup g) { if (g != null) { g.alpha = 1f; g.gameObject.SetActive(true); } }

    static void TitleShot()
    {
        var s = EditorSceneManager.OpenScene(Menu, OpenSceneMode.Single);
        var cam = Find<Camera>(s).FirstOrDefault(c => c.enabled && c.gameObject.activeInHierarchy && c.targetTexture == null);
        var canvases = Find<Canvas>(s).Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay && c.gameObject.activeInHierarchy).ToArray();
        Shot("01_title", Vector3.zero, Vector3.forward, new[] { s }, canvases, 55, cam);
    }

    static void ComicShots(Scene room, Scene ui, Vector3 eye, Vector3 look)
    {
        var comic = Find<IntroComicUI>(ui).FirstOrDefault();
        if (comic == null) { Debug.LogWarning("[BatchFinish] IntroComicUI が無い"); return; }
        var so = new SerializedObject(comic);
        var pages = so.FindProperty("pages");
        var panels = so.FindProperty("panels");
        Show(comic.GetComponent<CanvasGroup>());
        var canvas = comic.GetComponent<Canvas>();
        for (int p = 0; p < pages.arraySize; p++)
        {
            for (int k = 0; k < pages.arraySize; k++) ((RectTransform)pages.GetArrayElementAtIndex(k).objectReferenceValue).gameObject.SetActive(k == p);
            for (int i = 0; i < panels.arraySize; i++)
            {
                var e = panels.GetArrayElementAtIndex(i);
                if (e.FindPropertyRelative("page").intValue != p) continue;
                var panel = (RectTransform)e.FindPropertyRelative("panel").objectReferenceValue;
                panel.gameObject.SetActive(true); Show(panel.GetComponent<CanvasGroup>());
                var pops = e.FindPropertyRelative("pops");
                for (int j = 0; j < pops.arraySize; j++)
                {
                    var pop = (RectTransform)pops.GetArrayElementAtIndex(j).objectReferenceValue;
                    pop.gameObject.SetActive(true); Show(pop.GetComponent<CanvasGroup>());
                }
            }
            Shot($"02_comic_p{p}", eye, look, new[] { room, ui }, new[] { canvas });
        }
        comic.GetComponent<CanvasGroup>().alpha = 0f;
    }

    static void TutorialShot(Scene room, Scene ui, Vector3 eye, Vector3 look)
    {
        var guide = Find<TutorialGuide>(ui).FirstOrDefault();
        var hud = Find<HudThemer>(ui).FirstOrDefault();
        if (guide == null) { Debug.LogWarning("[BatchFinish] TutorialGuide が無い"); return; }
        var so = new SerializedObject(guide);
        var steps = so.FindProperty("steps");
        var step = steps.GetArrayElementAtIndex(1);
        Show((CanvasGroup)so.FindProperty("card").objectReferenceValue);
        ((TMP_Text)so.FindProperty("titleLabel").objectReferenceValue).text = step.FindPropertyRelative("title").stringValue;
        ((TMP_Text)so.FindProperty("bodyLabel").objectReferenceValue).text = step.FindPropertyRelative("body").stringValue;
        ((TMP_Text)so.FindProperty("countLabel").objectReferenceValue).text = $"2 / {steps.arraySize}";
        var fill = (Image)so.FindProperty("progressFill").objectReferenceValue;
        fill.rectTransform.anchorMax = new Vector2(.45f, 1f);
        // 光る枠：口座のカードを囲む
        var ring = (RectTransform)so.FindProperty("ring").objectReferenceValue;
        var target = (RectTransform)so.FindProperty("highlights").GetArrayElementAtIndex(1).objectReferenceValue;
        if (ring != null && target != null)
        {
            ring.gameObject.SetActive(true);
            var c = new Vector3[4]; target.GetWorldCorners(c);
            var parent = (RectTransform)ring.parent;
            Vector2 min = parent.InverseTransformPoint(c[0]), max = parent.InverseTransformPoint(c[2]);
            ring.localPosition = (min + max) * .5f; ring.sizeDelta = (max - min) + Vector2.one * 30f;
        }
        var canvases = new[] { guide.GetComponent<Canvas>() }.Concat(hud != null ? hud.GetComponentsInChildren<Canvas>(true).Where(x => x.isRootCanvas) : Enumerable.Empty<Canvas>()).ToArray();
        Shot("03_tutorial", eye, look, new[] { room, ui }, canvases);
    }

    static void PlaceShots(Scene room)
    {
        var zone = Find<DeliveryZone>(room).FirstOrDefault();
        if (zone != null)
        {
            Vector3 c = zone.transform.position;
            Shot("04_delivery", c + new Vector3(5.5f, 3.2f, -9f), c + new Vector3(0, .8f, 1f), new[] { room });
            Shot("04_delivery_sign", c + new Vector3(-1.5f, 2.4f, -6.5f), c + new Vector3(0, 3.2f, 4f), new[] { room });
        }
        var closet = Find<CharacterCloset>(room).FirstOrDefault();
        if (closet != null)
        {
            var t = closet.transform;
            Shot("05_closet", t.TransformPoint(new Vector3(.6f, .3f, -2.6f)), t.position + Vector3.up * .1f, new[] { room }, null, 50);
        }
        var breaker = Find<HouseBreaker>(room).FirstOrDefault();
        if (breaker != null)
        {
            var t = breaker.transform;
            Shot("06_breaker", t.TransformPoint(new Vector3(.15f, .05f, -.85f)), t.position, new[] { room }, null, 45);
        }
    }

    static void SumoShots(Scene room, Scene ui)
    {
        var sumo = Find<BinbouSumoManager>(room).FirstOrDefault();
        if (sumo == null) { Debug.LogWarning("[BatchFinish] BinbouSumoManager が無い"); return; }
        var stage = sumo.transform.Find("Stage");
        var god = sumo.transform.Find("Binbou");
        stage.gameObject.SetActive(true);
        Vector3 c = stage.position;
        if (god != null) { god.gameObject.SetActive(true); god.position = c + new Vector3(1.2f, .02f, .8f); god.rotation = Quaternion.Euler(0, 200, 0); god.localScale = Vector3.one * 1.6f; }
        Shot("07_sumo_stage", c + new Vector3(8.5f, 5.5f, -9.5f), c + new Vector3(0, .3f, 0), new[] { room }, null, 60);
        Shot("07_sumo_low", c + new Vector3(3.2f, 1.6f, -3.6f), c + new Vector3(1.2f, .7f, .8f), new[] { room }, null, 55);
        var sumoUI = Find<BinbouSumoUI>(ui).FirstOrDefault();
        if (sumoUI != null)
        {
            var so = new SerializedObject(sumoUI);
            Show(sumoUI.GetComponent<CanvasGroup>());
            Show((CanvasGroup)so.FindProperty("intro").objectReferenceValue);
            var first = (CanvasGroup)so.FindProperty("introArtFirst").objectReferenceValue;
            if (first != null) first.alpha = 0f;
            ((TMP_Text)so.FindProperty("countdown").objectReferenceValue).text = "3";
            Shot("08_sumo_intro", c + new Vector3(8.5f, 5.5f, -9.5f), c, new[] { room, ui }, new[] { sumoUI.GetComponent<Canvas>() }, 60);
        }
    }

    static void BagShot()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Prefabs/Smuggling/PaperBag_Placeholder.prefab");
        if (prefab == null) return;
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var bag = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            bag.transform.rotation = Quaternion.Euler(0, 200, 0);
            var light = new GameObject("Light").AddComponent<Light>();
            SceneManager.MoveGameObjectToScene(light.gameObject, scene);
            light.type = LightType.Directional; light.intensity = 1.3f; light.transform.rotation = Quaternion.Euler(40, 150, 0);
            var fill = new GameObject("Fill").AddComponent<Light>();
            SceneManager.MoveGameObjectToScene(fill.gameObject, scene);
            fill.type = LightType.Directional; fill.intensity = .5f; fill.transform.rotation = Quaternion.Euler(20, -40, 0);
            RoomiesArtAudit.Render(scene, new Vector3(.9f, .5f, -1.7f), new Vector3(0, -.05f, 0), "09_paperbag", null, 1000, 1000);
            File.Copy("Temp/RoomiesArt/09_paperbag.png", $"{ShotDir}/09_paperbag.png", true);
            Log("shot 09_paperbag");
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }
}
#endif
