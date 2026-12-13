using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>保存済み GameRoom の朝夜を撮影。アセット・シーンを保存しない。</summary>
public static class RoomiesBloomCapture
{
    private const string Output = @"D:\Bonchan\Roomies_save_reports\bloom_compare_20261207";
    private const string Web = @"D:\TK230088\Leica\brain\tmp_bloom_compare";

    [MenuItem("Roomies/Effects/Capture Bloom Before After")]
    public static void Capture()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Play Mode を終了してから撮影してください。");
        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (SceneManager.GetSceneAt(i).isDirty)
                throw new InvalidOperationException("未保存シーンがあります。自分で保存してから撮影してください（自動保存はしません）。");
        var setup = EditorSceneManager.GetSceneManagerSetup();
        var temporary = new List<Object>();
        var previousRT = RenderTexture.active;
        bool asyncShaders = ShaderUtil.allowAsyncCompilation;
        try
        {
            ShaderUtil.allowAsyncCompilation = false;
            var scene = EditorSceneManager.OpenScene("Assets/_Scenes/GameRoom.unity", OpenSceneMode.Single);
            T[] All<T>() where T : Component => scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true)).ToArray();
            foreach (var preview in All<RoomiesLookPreview>()) preview.enabled = false;
            var volumes = All<Volume>();
            foreach (var volume in volumes)
            {
                if (volume.sharedProfile == null) continue;
                var copy = ScriptableObject.CreateInstance<VolumeProfile>();
                copy.hideFlags = HideFlags.HideAndDontSave; temporary.Add(copy);
                foreach (var component in volume.sharedProfile.components)
                {
                    var clone = Object.Instantiate(component); clone.hideFlags = HideFlags.HideAndDontSave;
                    copy.components.Add(clone); temporary.Add(clone);
                }
                volume.sharedProfile = copy;
            }
            var day = new SerializedObject(All<DayManager>().First());
            var sun = (Light)day.FindProperty("environmentSun").objectReferenceValue;
            var cameraGo = new GameObject("Bloom Comparison Camera") { hideFlags = HideFlags.HideAndDontSave };
            temporary.Add(cameraGo);
            var camera = cameraGo.AddComponent<Camera>(); camera.enabled = false;
            camera.allowHDR = true; camera.fieldOfView = 55; camera.nearClipPlane = .05f; camera.farClipPlane = 1000;
            camera.clearFlags = CameraClearFlags.Skybox;
            var data = cameraGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true; data.volumeLayerMask = ~0;
            data.antialiasing = AntialiasingMode.None;
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGBHalf);
            temporary.Add(rt); rt.Create(); camera.targetTexture = rt;
            Directory.CreateDirectory(Output); Directory.CreateDirectory(Web);
            var html = new StringBuilder("<!doctype html><html lang='ja'><meta charset='utf-8'><meta name='viewport' content='width=device-width'><title>Roomies Bloom 比較</title><style>body{background:#171923;color:#eee;font:16px sans-serif;max-width:1600px;margin:auto;padding:20px}img{width:100%;height:auto}figure{margin:24px 0}figcaption{margin:8px 0}</style><h1>Roomies Bloom 比較</h1><p>左：変更前（朝 1.1 / 夜 1）　右：変更後 1.5。保存済み GameRoom、固定カメラ、1280×720、朝夜各4か所。</p>");
            var transforms = All<Transform>();
            var pc = All<RoomComputer>().FirstOrDefault();
            var pcTarget = pc != null && pc.AnchorScreen != null ? pc.AnchorScreen.position : new Vector3(22, 4.4f, 17);
            var neon = transforms.FirstOrDefault(t => t.name == "Neon cat sign") ?? transforms.FirstOrDefault(t => t.name == "PC light");
            var neonTarget = neon != null ? neon.position : pcTarget;
            var eyes = new[] { neonTarget + new Vector3(-1.8f, .3f, -2.5f), new Vector3(8, 2, -25), new Vector3(30, 2.4f, -5), pcTarget + new Vector3(-1.5f, .3f, 1) };
            var targets = new[] { neonTarget, new Vector3(8, 3, -13), new Vector3(15, 2, -4), pcTarget };
            var labels = new[] { "neon", "casino", "street", "pc" };
            var manifest = new StringBuilder("Camera positions and targets (world space); left=before, right=after\n");
            for (int time = 0; time < 2; time++)
            {
                bool morning = time == 0; string prefix = morning ? "morning" : "night";
                RenderSettings.skybox = (Material)day.FindProperty(prefix + "SkyMaterial").objectReferenceValue;
                RenderSettings.ambientMode = AmbientMode.Skybox;
                RenderSettings.ambientIntensity = day.FindProperty(prefix + "AmbientIntensity").floatValue;
                RenderSettings.reflectionIntensity = day.FindProperty(prefix + "ReflectionIntensity").floatValue;
                sun.intensity = day.FindProperty(prefix + "SunIntensity").floatValue;
                sun.color = morning ? new Color(1, .94f, .82f) : new Color(.6f, .72f, 1);
                foreach (var lighting in All<RoomTimeOfDayLighting>()) lighting.ApplyImmediate(!morning);
                DynamicGI.UpdateEnvironment();
                for (int view = 0; view < 4; view++)
                {
                    string name = prefix + "_" + labels[view];
                    camera.transform.SetPositionAndRotation(eyes[view], Quaternion.LookRotation(targets[view] - eyes[view]));
                    manifest.AppendLine($"{name}: eye={eyes[view]:F3}, target={targets[view]:F3}, neonTarget={neon?.name}");
                    Texture2D[] shots = new Texture2D[2];
                    try
                    {
                        for (int side = 0; side < 2; side++)
                        {
                            foreach (var volume in volumes)
                                if (volume.sharedProfile != null && volume.sharedProfile.TryGet<Bloom>(out var bloom))
                                    bloom.threshold.Override(side == 0 ? (morning ? 1.1f : 1f) : 1.5f);
                            camera.Render(); camera.Render();
                            RenderTexture.active = rt;
                            var shot = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                            shots[side] = shot; shot.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); shot.Apply();
                            File.WriteAllBytes(Path.Combine(Output, name + (side == 0 ? "_before.png" : "_after.png")), shot.EncodeToPNG());
                        }
                        var pair = new Texture2D(2560, 720, TextureFormat.RGB24, false);
                        try
                        {
                            pair.SetPixels(0, 0, 1280, 720, shots[0].GetPixels());
                            pair.SetPixels(1280, 0, 1280, 720, shots[1].GetPixels()); pair.Apply();
                            File.WriteAllBytes(Path.Combine(Output, name + "_pair.png"), pair.EncodeToPNG());
                            var jpeg = new Texture2D(1600, 450, TextureFormat.RGB24, false);
                            try
                            {
                                var pixels = new Color[1600 * 450];
                                for (int y = 0; y < 450; y++) for (int x = 0; x < 1600; x++)
                                    pixels[y * 1600 + x] = pair.GetPixelBilinear((x + .5f) / 1600, (y + .5f) / 450);
                                jpeg.SetPixels(pixels); jpeg.Apply();
                                File.WriteAllBytes(Path.Combine(Web, name + ".jpg"), jpeg.EncodeToJPG(90));
                            }
                            finally { Object.DestroyImmediate(jpeg); }
                        }
                        finally { Object.DestroyImmediate(pair); }
                    }
                    finally { foreach (var shot in shots) if (shot != null) Object.DestroyImmediate(shot); }
                    html.Append($"<figure><figcaption>{prefix} / {labels[view]} — 左 Before、右 After</figcaption><img src='{name}.jpg' alt='{name} Bloom 比較'></figure>");
                }
            }
            File.WriteAllText(Path.Combine(Output, "cameras.txt"), manifest.ToString(), new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(Web, "index.html"), html.Append("</html>").ToString(), new UTF8Encoding(false));
            Debug.Log("[Bloom Compare] PNG: " + Output + " / JPEG gallery: " + Web);
        }
        finally
        {
            RenderTexture.active = previousRT;
            foreach (var item in temporary) if (item != null) Object.DestroyImmediate(item);
            ShaderUtil.allowAsyncCompilation = asyncShaders;
            // Discard capture-only changes, then restore the previously open saved scenes.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.RestoreSceneManagerSetup(setup);
        }
    }

    // Unity.exe -batchmode -projectPath D:\Bonchan\Roomies_save -executeMethod RoomiesBloomCapture.BatchCapture -quit
    public static void BatchCapture() { Capture(); }
}
