#if UNITY_EDITOR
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

/// <summary>
/// 町の窓の部屋の写真（2026/12/10 ゆせさん「部屋に実装して写真見せて」）。保存済みの GameRoom を開いて、朝と夜で同じ場所から撮る。
/// シーン・アセットは保存しない（撮ったあとシーンを開き直して、撮影のための変更を捨てる）。保存していないシーンがあれば撮らない。
/// 先に「3 Houses And Shops」を押して窓を焼いておくこと。
/// PNG は Roomies_save_reports/windows_variety_20261209/shots/、スマホで見るページ（JPEG と index.html）は Leica の brain/tmp_roomies_windows_ingame/。
/// 撮る場所は町のプレハブ（RoomiesNeighborhood）の中の座標（家の並びは正面 z = -27、町工場の正面は z = -9.2、配送の奥の壁は z = -18.24。
/// RoomiesTownRebuild.Houses / Facades の表）。
/// </summary>
internal static class RoomiesInteriorShots
{
    const string Output = @"D:\Bonchan\Roomies_save_reports\windows_variety_20261209\shots";
    const string Web = @"D:\TK230088\Leica\brain\tmp_roomies_windows_ingame";
    const string Summary = @"D:\Bonchan\Roomies_save_reports\windows_variety_20261209\bake_summary.txt";
    const int W = 1600, H = 900;

    static readonly (string name, string caption, Vector3 eye, Vector3 target, float fov)[] Shots =
    {
        // 家の前は、カジノの裏の壁（z -19.6）と生け垣（z -24.4）の間が空いている（12/10 の 1 回目は z -11・-16 から撮ってカジノと配送の建物の中に入った）
        ("houses_overview", "家の並びを少し上から（部屋・カーテン・消灯の並び）", new Vector3(-17, 6.5f, -22.5f), new Vector3(-1, 3.4f, -27),    60),
        ("houses_west",     "家の並び・西（斜めから）",                     new Vector3(-22, 1.8f, -22.5f), new Vector3(-34, 3.6f, -27),   55),
        ("houses_mid",      "家の並び・真ん中（斜めから）",                  new Vector3(-12, 1.7f, -18),    new Vector3(-5, 3.6f, -27),    50),
        ("houses_east",     "家の並び・東（斜めから）",                     new Vector3(14, 1.8f, -22.5f),  new Vector3(27, 3.6f, -27),    55),
        ("house_front",     "家 1 軒の正面（玄関のガラス・1 階・2 階）",      new Vector3(-1, 1.65f, -20.5f), new Vector3(-1, 3.2f, -27),    50),
        ("house_upper",     "3 階建ての家の上の窓を近くから",                new Vector3(6, 4.2f, -21.5f),   new Vector3(6, 5.2f, -27),     45),
        ("works_front",     "町工場 NEIGHBORHOOD WORKS の店先と明かり取り",  new Vector3(-8, 1.6f, -2.5f),   new Vector3(-8.2f, 2.3f, -9.2f), 55),
        ("works_oblique",   "町工場を斜めから",                             new Vector3(0.5f, 1.7f, -3),    new Vector3(-9.5f, 2.6f, -9.2f), 50),
        ("express_office",  "配送 ROOMIES EXPRESS の 2 階の事務所と扉",       new Vector3(-24.5f, 2, -11),    new Vector3(-24.5f, 4.2f, -18.2f), 60),
    };

    [MenuItem("Roomies/Art/Interior/5 Capture Window Shots")]
    internal static void Capture()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Play Mode を終了してから撮影してください。");
        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (SceneManager.GetSceneAt(i).isDirty)
                throw new InvalidOperationException("保存していないシーンがあります。保存してから撮影してください（自動では保存しません）。");
        var setup = EditorSceneManager.GetSceneManagerSetup();
        var temporary = new List<Object>();
        var previousRT = RenderTexture.active;
        bool asyncShaders = ShaderUtil.allowAsyncCompilation;
        var log = new List<string>();
        try
        {
            ShaderUtil.allowAsyncCompilation = false;
            var scene = EditorSceneManager.OpenScene("Assets/_Scenes/GameRoom.unity", OpenSceneMode.Single);
            T[] All<T>() where T : Component => scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true)).ToArray();
            foreach (var preview in All<RoomiesLookPreview>()) preview.enabled = false;
            var town = All<Transform>().FirstOrDefault(t => t.Find("Town houses") != null && t.Find("Town facades") != null);
            if (town == null) throw new InvalidOperationException("GameRoom に町のプレハブ（Town houses と Town facades を持つ物）が無い");
            log.Add($"town root {town.name} pos {town.position} rot {town.rotation.eulerAngles} scale {town.lossyScale}");

            var dayManager = All<DayManager>().FirstOrDefault();
            var day = dayManager != null ? new SerializedObject(dayManager) : null;
            var sun = day?.FindProperty("environmentSun")?.objectReferenceValue as Light;

            var cameraGo = new GameObject("Window Shots Camera") { hideFlags = HideFlags.HideAndDontSave };
            temporary.Add(cameraGo);
            var camera = cameraGo.AddComponent<Camera>(); camera.enabled = false;
            camera.allowHDR = true; camera.nearClipPlane = .05f; camera.farClipPlane = 1000;
            camera.clearFlags = CameraClearFlags.Skybox;
            var data = cameraGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true; data.volumeLayerMask = ~0;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGBHalf) { antiAliasing = 1 };
            temporary.Add(rt); rt.Create(); camera.targetTexture = rt;
            Directory.CreateDirectory(Output); Directory.CreateDirectory(Web);
            var shot = new Texture2D(W, H, TextureFormat.RGB24, false);
            temporary.Add(shot);

            for (int time = 0; time < 2; time++)
            {
                bool morning = time == 0; string prefix = morning ? "morning" : "night";
                if (day != null)
                {
                    if (day.FindProperty(prefix + "SkyMaterial")?.objectReferenceValue is Material sky) RenderSettings.skybox = sky;
                    RenderSettings.ambientMode = AmbientMode.Skybox;
                    var amb = day.FindProperty(prefix + "AmbientIntensity"); if (amb != null) RenderSettings.ambientIntensity = amb.floatValue;
                    var refl = day.FindProperty(prefix + "ReflectionIntensity"); if (refl != null) RenderSettings.reflectionIntensity = refl.floatValue;
                    var sunI = day.FindProperty(prefix + "SunIntensity"); if (sun != null && sunI != null) sun.intensity = sunI.floatValue;
                    if (sun != null) sun.color = morning ? new Color(1, .94f, .82f) : new Color(.6f, .72f, 1);
                }
                foreach (var lighting in All<RoomTimeOfDayLighting>()) lighting.ApplyImmediate(!morning);
                Shader.SetGlobalFloat("_RoomiesNightAmount", morning ? 0 : 1);
                DynamicGI.UpdateEnvironment();
                foreach (var (name, caption, eye, target, fov) in Shots)
                {
                    Vector3 e = town.TransformPoint(eye), t = town.TransformPoint(target);
                    camera.fieldOfView = fov;
                    camera.transform.SetPositionAndRotation(e, Quaternion.LookRotation(t - e));
                    camera.Render(); camera.Render();
                    RenderTexture.active = rt;
                    shot.ReadPixels(new Rect(0, 0, W, H), 0, 0); shot.Apply();
                    File.WriteAllBytes(Path.Combine(Output, $"{name}_{prefix}.png"), shot.EncodeToPNG());
                    File.WriteAllBytes(Path.Combine(Web, $"{name}_{prefix}.jpg"), shot.EncodeToJPG(84));
                    log.Add($"{name}_{prefix}: eye {e:F2} target {t:F2} fov {fov}");
                }
            }
            File.WriteAllLines(Path.Combine(Output, "cameras.txt"), log, new UTF8Encoding(false));
            WritePage();
            Debug.Log($"[Interior] 窓の写真 {Shots.Length * 2} 枚：{Output} / 確認ページ {Web}\\index.html");
        }
        finally
        {
            RenderTexture.active = previousRT;
            Shader.SetGlobalFloat("_RoomiesNightAmount", 0);
            foreach (var item in temporary) if (item != null) Object.DestroyImmediate(item);
            ShaderUtil.allowAsyncCompilation = asyncShaders;
            // 撮影のための変更（明かり・空・カメラ）を捨てて、前に開いていたシーンに戻す
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (setup.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(setup);
        }
    }

    /// <summary>スマホで見る確認ページ（同じフォルダの JPEG だけを使う。外のファイル・ネットを読まない）。</summary>
    static void WritePage()
    {
        string Esc(string s) => s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
        var summary = File.Exists(Summary) ? File.ReadAllLines(Summary).TakeWhile(l => l.Length > 0).ToArray() : new string[0];
        var h = new StringBuilder();
        h.Append("<!doctype html><html lang='ja'><head><meta charset='utf-8'><meta name='viewport' content='width=device-width,initial-scale=1'>");
        h.Append("<title>窓の部屋 朝と夜</title><style>");
        h.Append(":root{--bg:#f6f4ef;--fg:#1d1d1f;--mute:#5c5c60;--card:#fff;--line:#e3e0d8}");
        h.Append("@media (prefers-color-scheme:dark){:root{--bg:#15161a;--fg:#ececef;--mute:#a3a3ab;--card:#1e2026;--line:#2c2e36}}");
        h.Append("*{box-sizing:border-box}body{margin:0;background:var(--bg);color:var(--fg);font:15px/1.6 system-ui,'Hiragino Sans','Yu Gothic UI',sans-serif}");
        h.Append("main{max-width:1100px;margin:0 auto;padding:20px 16px 48px}h1{font-size:20px;margin:0 0 6px}p{margin:0 0 10px;color:var(--mute)}");
        h.Append("ul{margin:0 0 18px;padding-left:18px;color:var(--mute);font-size:13px}section{background:var(--card);border:1px solid var(--line);border-radius:10px;padding:12px;margin:16px 0}");
        h.Append("h2{font-size:15px;margin:0 0 10px}.pair{display:grid;gap:8px;grid-template-columns:1fr}@media (min-width:760px){.pair{grid-template-columns:1fr 1fr}}");
        h.Append("figure{margin:0}img{display:block;width:100%;height:auto;border-radius:6px}figcaption{font-size:12px;color:var(--mute);margin-top:4px}</style></head><body><main>");
        h.Append("<h1>町の窓の部屋（朝と夜）</h1><p>Unity のエディタで保存済みの GameRoom から撮影。同じ場所の朝（左・上）と夜（右・下）。</p>");
        if (summary.Length > 0) { h.Append("<ul>"); foreach (var l in summary) h.Append($"<li>{Esc(l)}</li>"); h.Append("</ul>"); }
        foreach (var (name, caption, _, _, _) in Shots)
        {
            h.Append($"<section><h2>{Esc(caption)}</h2><div class='pair'>");
            h.Append($"<figure><img src='{name}_morning.jpg' alt='{Esc(caption)} 朝' loading='lazy'><figcaption>朝</figcaption></figure>");
            h.Append($"<figure><img src='{name}_night.jpg' alt='{Esc(caption)} 夜' loading='lazy'><figcaption>夜</figcaption></figure>");
            h.Append("</div></section>");
        }
        h.Append("</main></body></html>");
        File.WriteAllText(Path.Combine(Web, "index.html"), h.ToString(), new UTF8Encoding(false));
    }
}
#endif
