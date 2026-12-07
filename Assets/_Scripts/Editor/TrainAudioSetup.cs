#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class TrainAudioSetup
{
    [MenuItem("Roomies/Audio/Place Train Indoor Volumes")]
    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene("Assets/_Scenes/GameRoom.unity");
        var prior = GameObject.Find("Train indoor volumes");
        if (prior != null) Object.DestroyImmediate(prior);
        var root = new GameObject("Train indoor volumes");
        Add(root.transform, "House", new Vector3(17.9f,3.5f,18.7f), new Vector3(9.5f,7f,9.5f));
        Add(root.transform, "Store", new Vector3(26.1f,1.77f,-13.7f), new Vector3(14.5f,3.3f,9.5f));
        Add(root.transform, "Police", new Vector3(6.625f,1.8f,17.925f), new Vector3(11.1f,3.6f,8.95f));
        Add(root.transform, "Casino", new Vector3(7.8f,6.35f,-13.7f), new Vector3(17.5f,12.5f,11.3f));
        var lines = new System.Collections.Generic.List<string>();
        foreach (var train in Object.FindObjectsByType<BackdropTrain>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var so = new SerializedObject(train);
            var source = so.FindProperty("passSource").objectReferenceValue as AudioSource;
            if (source == null) throw new System.Exception("Train audio source missing: " + train.name);
            float wait = so.FindProperty("minWaitSeconds").floatValue;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = 8f;
            source.maxDistance = wait < 75f ? 120f : 180f;
            EditorUtility.SetDirty(source);
            lines.Add($"train {train.transform.parent.name}: min={source.minDistance} max={source.maxDistance} rolloff={source.rolloffMode} spatial={source.spatialBlend}");
        }
        foreach (var volume in root.GetComponentsInChildren<TrainIndoorVolume>())
        {
            var box = volume.GetComponent<BoxCollider>();
            lines.Add($"volume {volume.name}: position={volume.transform.position} size={box.size} trigger={box.isTrigger}");
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        File.WriteAllLines(@"D:\Bonchan\Roomies_save_reports\fix_20261208\train_audio_check.txt", lines);
    }
    static void Add(Transform parent, string name, Vector3 center, Vector3 size)
    {
        var go = new GameObject(name);
        go.layer = 2;
        go.transform.SetParent(parent, false);
        go.transform.position = center;
        var box = go.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = size;
        go.AddComponent<TrainIndoorVolume>();
    }
}
#endif
