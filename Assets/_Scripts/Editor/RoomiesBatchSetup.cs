#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>Explicit batch entry point. No automatic startup or Play Mode side effects.</summary>
public static class RoomiesBatchSetup
{
    private const string ReportFolder = "D:/Bonchan/Roomies_save_reports/batch_setup_20261207";
    private static readonly UTF8Encoding Utf8 = new(false);
    [Serializable] private sealed class StepResult
    {
        public string menu, scene, status, detail;
        public List<string> logs = new();
    }
    [Serializable] private sealed class Report
    {
        public string startedUtc, finishedUtc;
        public List<StepResult> steps = new();
    }
    private static Report report;

    public static void RunAll()
    {
        Directory.CreateDirectory(ReportFolder);
        report = new Report { startedUtc = DateTime.UtcNow.ToString("O") };
        try
        {
            Step("01-mansion-scene", null, "Roomies/Mansion/1 Create Mansion Scene", () =>
            {
                Require(AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/_Scenes/MansionJob.unity") != null, "MansionJob scene missing");
                Require(EditorBuildSettings.scenes.Any(s => s.enabled && s.path == "Assets/_Scenes/MansionJob.unity"), "Mansion scene is not enabled in Build Settings");
                var map = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Prefabs/Mansion/MansionMap.prefab");
                Require(map != null, "MansionMap prefab missing");
                Require(map.GetComponentsInChildren<DeliveryItem>(true).Length == 20, "Expected 20 mansion items");
                var so = new SerializedObject(map.GetComponent<MansionJobMap>());
                Require(so.FindProperty("trash").arraySize == 4, "Expected 4 trash items");
                foreach (string field in new[] { "entry", "exit", "truckBed" }) Require(so.FindProperty(field).objectReferenceValue != null, "Map reference missing: " + field);
            });
            Step("02-mansion-flyer", "GameRoom", "Roomies/Mansion/2 Place Job Flyer In Open Scene", () =>
            {
                var flyer = InScene<MansionJob>("GameRoom");
                Require(flyer != null, "Job flyer missing");
                Require(new SerializedObject(flyer).FindProperty("returnAnchor").objectReferenceValue != null, "Return anchor missing");
                Require(PrefabUtility.IsPartOfPrefabInstance(flyer), "Flyer must be a prefab instance");
            });
            Step("03-mansion-ui", "GameRoomUI", "Roomies/Mansion/3 Build Status In Open UI Scene", () =>
            {
                var refs = InScene<GameUIRefs>("GameRoomUI");
                Require(refs != null && refs.MansionUI != null, "Mansion UI reference missing");
                Require(new SerializedObject(refs.MansionUI).FindProperty("status").objectReferenceValue != null, "Mansion status label missing");
            });
            Step("04-delivery-notices", "GameRoomUI", "Roomies/Delivery/4 Build Damage Notices In Open UI Scene", () =>
            {
                var hud = InScene<HudThemer>("GameRoomUI");
                Require(hud != null, "HUD missing");
                var p = new SerializedObject(hud).FindProperty("damageNotices");
                Require(p.arraySize == 4, "Expected 4 damage notice slots");
                for (int i = 0; i < p.arraySize; i++) Require(p.GetArrayElementAtIndex(i).objectReferenceValue != null, "Damage notice missing: " + i);
            });
            Step("05-purchase-previews", "GameRoomUI", "Roomies/PC/4 Add Purchase Previews In Open UI Scene", () =>
            {
                var ui = InScene<RoomComputerUI>("GameRoomUI");
                Require(ui != null, "RoomComputerUI missing");
                var cards = new SerializedObject(ui).FindProperty("furnitureCards");
                Require(cards.arraySize > 0, "Furniture cards missing");
                for (int i = 0; i < cards.arraySize; i++) Require(cards.GetArrayElementAtIndex(i).FindPropertyRelative("purchasePreview").objectReferenceValue != null, "Purchase preview missing: " + i);
            });
            Step("06-friend-guide", "MainMenuSteam", "Roomies/UI/Add Friend Start Guide In Open Menu Scene", () =>
            {
                var lobby = InScene<LobbyUIManager>("MainMenuSteam");
                Require(lobby != null, "Lobby missing");
                var label = new SerializedObject(lobby).FindProperty("friendStartGuide").objectReferenceValue as TMP_Text;
                Require(label != null && label.text.Contains("Steam"), "Friend start guide missing");
            });
            AssetDatabase.SaveAssets();
        }
        catch (Exception ex)
        {
            File.WriteAllText(Path.Combine(ReportFolder, "fatal.txt"), ex.ToString(), Utf8);
            Debug.LogException(ex);
        }
        finally
        {
            report.finishedUtc = DateTime.UtcNow.ToString("O");
            WriteReport();
        }
        EditorApplication.Exit(report.steps.Count == 6 && report.steps.All(s => s.status == "PASS") ? 0 : 1);
    }

    private static void Step(string filename, string sceneName, string menu, Action validate)
    {
        var result = new StepResult { menu = menu, scene = sceneName ?? "new MansionJob", status = "RUNNING" };
        report.steps.Add(result);
        bool errors = false;
        void Capture(string message, string stack, LogType type)
        {
            result.logs.Add($"[{type}] {message}\n{stack}");
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors = true;
        }
        Application.logMessageReceived += Capture;
        try
        {
            if (sceneName == null) EditorSceneManager.OpenScene("Assets/_Scenes/GameRoom.unity", OpenSceneMode.Single);
            else EditorSceneManager.OpenScene("Assets/_Scenes/" + sceneName + ".unity", OpenSceneMode.Single);
            Require(EditorApplication.ExecuteMenuItem(menu), "ExecuteMenuItem returned false");
            validate();
            Require(!errors, "Menu or scene load logged errors; see per-menu log");
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene.isDirty && !string.IsNullOrEmpty(scene.path)) Require(EditorSceneManager.SaveScene(scene), "Could not save " + scene.path);
            }
            AssetDatabase.SaveAssets();
            result.status = "PASS";
            result.detail = "Menu executed; serialized references verified; scene saved.";
        }
        catch (Exception ex) { result.status = "FAIL"; result.detail = ex.ToString(); }
        finally
        {
            Application.logMessageReceived -= Capture;
            File.WriteAllText(Path.Combine(ReportFolder, filename + ".log"), result.status + "\n" + result.menu + "\n" + result.detail + "\n" + string.Join("\n", result.logs), Utf8);
            WriteReport();
            Debug.Log($"[BatchSetup] {result.status}: {menu}");
        }
    }
    private static T InScene<T>(string name) where T : Component =>
        Object.FindObjectsByType<T>(FindObjectsInactive.Include).FirstOrDefault(c => c.gameObject.scene.name == name);
    private static void Require(bool ok, string detail) { if (!ok) throw new InvalidOperationException(detail); }
    private static void WriteReport() => File.WriteAllText(Path.Combine(ReportFolder, "menus.json"), JsonUtility.ToJson(report, true), Utf8);
}
#endif