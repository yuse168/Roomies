#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>
/// 館（片付けバイト）の本番の見た目（2026/12/14、Claude）。何度実行しても同じ結果（乱数の種は固定）。
///  ・Roomies/Mansion/Art/1 Build Clean  … 綺麗な館（コンセプト 01）を MansionJob シーンに作る
///  ・Roomies/Mansion/Art/2 Build Ruined … ボロい館（06 を元に 07 の良い所）を MansionJob_Ruined シーンに作る（無ければ 1 のシーンを写して作る）
///  ・Roomies/Mansion/Art/3 Build Gimmick Looks … お宝 5 種・トラック・ゴミ捨て場・帰りのベルの見た目（プレハブの Visual の中だけ）
///  ・Roomies/Mansion/Art/4 Layout Map Prefab … MansionMap プレハブの、お宝・トラック・ゴミ捨て場・ベル・着く場所の位置と向きを新しい間取りに合わせる
/// 見た目は「館の環境」（シーンの Mansion_Clean / Mansion_Ruined。スクリプトなし、歩くための当たり判定だけ）として置く。
/// 寸法・位置はこのファイルと .House / .Furnish / .Outside の表と数字。シーンで手直しした位置は作り直すと消えるので、数字の方を直して実行し直す。
/// 質感の絵は ArtSource/Mansion/make_mansion_art.py（肖像画などは Codex の絵で差し替える。kuro2/image_requests.md）。
/// </summary>
internal static partial class RoomiesMansionArt
{
    internal const string CleanScene = "Assets/_Scenes/MansionJob.unity";
    internal const string RuinedScene = "Assets/_Scenes/MansionJob_Ruined.unity";
    const string ArtDir = "Assets/_Art/Mansion";
    const string MatDir = "Assets/_Materials/Mansion";
    const string TreasureDir = "Assets/_Art/Treasure";
    static readonly Vector3 MapOrigin = new Vector3(1000, 0, 1000);

    // ---------------- 素材（番号はメッシュのサブメッシュの番号）
    internal enum M
    {
        Wall, Floor, Carpet, Siding, Trim, Shingle, Stone, Sand, Gilt, Walnut, Oak, Iron, Velvet,
        Glass, Candle, Fire, Porcelain, Marble, Cloth, BookRed, BookGreen, BookBlue, BookBrown,
        Paint0, Paint1, Paint2, Paint3, Cobweb, Dark, Cactus, Mesa, Plaster, TrashBag, Count
    }

    static Material[] materials;

    static Material[] Materials(bool ruined)
    {
        Directory.CreateDirectory(MatDir);
        string A(string n) => $"{ArtDir}/{n}_albedo.png";
        string N(string n) => $"{ArtDir}/{n}_normal.png";
        string G(string n) => $"{ArtDir}/{n}_mg.png";
        string TA(string n) => $"{TreasureDir}/{n}_albedo.png";
        string TN(string n) => $"{TreasureDir}/{n}_normal.png";
        string TG(string n) => $"{TreasureDir}/{n}_mg.png";
        string w = ruined ? "_worn" : "";
        string r = ruined ? "_ruined" : "";   // 色合いを変える素材は、綺麗な館と別のファイルにする（同じファイルだと後で作った方の色になる）
        var m = new Material[(int)M.Count];
        // 名前に入れた言葉（wood・carpet・stone）で足音が変わる（FootstepSurfaces）
        m[(int)M.Wall] = MeshKit.LitMaterial($"{MatDir}/mansion_wallpaper{(ruined ? "_torn" : "")}.mat", A(ruined ? "wallpaper_torn" : "wallpaper"), N(ruined ? "wallpaper_torn" : "wallpaper"), G(ruined ? "wallpaper_torn" : "wallpaper"), Color.white);
        m[(int)M.Floor] = MeshKit.LitMaterial($"{MatDir}/mansion_floor_wood{w}.mat", A("floorboards" + w), N("floorboards" + w), G("floorboards" + w), Color.white);
        m[(int)M.Carpet] = MeshKit.LitMaterial($"{MatDir}/mansion_carpet{(ruined ? "_torn" : "")}.mat", A(ruined ? "carpet_torn" : "carpet"), N(ruined ? "carpet_torn" : "carpet"), G(ruined ? "carpet_torn" : "carpet"), Color.white);
        m[(int)M.Siding] = MeshKit.LitMaterial($"{MatDir}/mansion_siding_wood{w}.mat", A("siding" + w), N("siding" + w), G("siding" + w), Color.white);
        m[(int)M.Trim] = MeshKit.LitMaterial($"{MatDir}/mansion_trim_wood{w}.mat", A("trim" + w), N("trim" + w), G("trim" + w), Color.white);
        m[(int)M.Shingle] = MeshKit.LitMaterial($"{MatDir}/mansion_shingle{w}.mat", A("shingles" + w), N("shingles" + w), G("shingles" + w), Color.white);
        m[(int)M.Stone] = MeshKit.LitMaterial($"{MatDir}/mansion_stone.mat", A("stone"), N("stone"), G("stone"), Color.white);
        m[(int)M.Sand] = MeshKit.LitMaterial($"{MatDir}/mansion_sand.mat", A("sand"), N("sand"), G("sand"), Color.white);
        m[(int)M.Gilt] = MeshKit.LitMaterial($"{MatDir}/mansion_gilt_metal.mat", A("gilt"), N("gilt"), G("gilt"), Color.white);
        m[(int)M.Walnut] = MeshKit.LitMaterial($"{MatDir}/mansion_walnut_wood{r}.mat", TA("walnut"), TN("walnut"), TG("walnut"), ruined ? new Color(.85f, .82f, .8f) : Color.white);
        m[(int)M.Oak] = MeshKit.LitMaterial($"{MatDir}/mansion_oak_wood.mat", TA("oak"), TN("oak"), TG("oak"), Color.white);
        m[(int)M.Iron] = MeshKit.LitMaterial($"{MatDir}/mansion_iron_metal.mat", TA("iron"), TN("iron"), TG("iron"), Color.white);
        m[(int)M.Velvet] = MeshKit.LitMaterial($"{MatDir}/mansion_velvet.mat", TA("velvet"), TN("velvet"), TG("velvet"), new Color(1.25f, 1.1f, 1.1f));
        m[(int)M.Glass] = Emissive($"{MatDir}/mansion_window_glow{r}.mat", ruined ? new Color(.95f, .9f, .85f) : Color.white, 2.1f, $"{ArtDir}/window_light.png");
        m[(int)M.Candle] = Emissive($"{MatDir}/mansion_candle_glow.mat", new Color(1f, .86f, .6f), 3.5f);
        m[(int)M.Fire] = Emissive($"{MatDir}/mansion_fire_glow.mat", new Color(1f, .45f, .12f), 4f);
        m[(int)M.Porcelain] = MeshKit.LitMaterial($"{MatDir}/mansion_porcelain.mat", A("porcelain"), N("porcelain"), G("porcelain"), Color.white);
        m[(int)M.Marble] = MeshKit.LitMaterial($"{MatDir}/mansion_marble_stone.mat", null, null, null, new Color(.9f, .88f, .85f), .65f);
        m[(int)M.Cloth] = MeshKit.LitMaterial($"{MatDir}/mansion_dust_sheet{r}.mat", "Assets/_Art/Restyle/Textures/Tiles/wall_plaster_albedo.png", "Assets/_Art/Restyle/Textures/Tiles/fabric_normal.png", null, ruined ? new Color(.95f, .9f, .82f) : new Color(1.1f, 1.08f, 1.04f), .1f);
        m[(int)M.BookRed] = MeshKit.LitMaterial($"{MatDir}/mansion_book_red.mat", TA("velvet"), TN("walnut"), null, new Color(1.5f, .9f, .8f), .3f);
        m[(int)M.BookGreen] = MeshKit.LitMaterial($"{MatDir}/mansion_book_green.mat", null, TN("walnut"), null, new Color(.16f, .3f, .2f), .3f);
        m[(int)M.BookBlue] = MeshKit.LitMaterial($"{MatDir}/mansion_book_blue.mat", null, TN("walnut"), null, new Color(.15f, .2f, .38f), .3f);
        m[(int)M.BookBrown] = MeshKit.LitMaterial($"{MatDir}/mansion_book_brown.mat", TA("walnut"), TN("walnut"), null, new Color(1.2f, 1.1f, 1f), .3f);
        string[] paintings = { "portrait_gentleman", "portrait_lady", "landscape_mesa", "landscape_dusk" };
        for (int i = 0; i < 4; i++)
            m[(int)M.Paint0 + i] = MeshKit.LitMaterial($"{MatDir}/mansion_painting_{i}{r}.mat", $"{ArtDir}/Paintings/{paintings[i]}.png", null, null, ruined ? new Color(.8f, .78f, .76f) : Color.white, .35f);
        m[(int)M.Cobweb] = Cutout($"{MatDir}/mansion_cobweb.mat", $"{ArtDir}/cobweb_albedo.png");
        m[(int)M.Dark] = MeshKit.LitMaterial($"{MatDir}/mansion_void.mat", null, null, null, new Color(.02f, .015f, .015f), 0f);
        m[(int)M.Cactus] = MeshKit.LitMaterial($"{MatDir}/mansion_cactus_green.mat", A("sand"), N("trashbag"), null, new Color(.42f, .7f, .42f), .25f);
        m[(int)M.Mesa] = MeshKit.LitMaterial($"{MatDir}/mansion_mesa_rock.mat", A("stone"), N("stone"), null, new Color(1.05f, .72f, .62f), .1f);
        m[(int)M.TrashBag] = TrashBagMat();
        m[(int)M.Plaster] = MeshKit.LitMaterial($"{MatDir}/mansion_ceiling_plaster{r}.mat", "Assets/_Art/Restyle/Textures/Tiles/wall_plaster_albedo.png", "Assets/_Art/Restyle/Textures/Tiles/wall_plaster_normal.png", null, ruined ? new Color(.85f, .78f, .7f) : new Color(1f, .93f, .85f), .15f);
        // 床と木は、つやを抑える（部屋の中で空の映り込みが強く出て灰色に見えたため）
        foreach (var i in new[] { M.Floor, M.Walnut, M.Oak, M.Wall, M.Carpet, M.Siding, M.Trim })
        { m[(int)i].SetFloat("_Smoothness", i == M.Floor ? .6f : .5f); EditorUtility.SetDirty(m[(int)i]); }
        materials = m;
        return m;
    }

    /// <summary>光る物（窓・ろうそく・火）。明かりに左右されない Unlit で、明るさ（HDR）をそのまま出す。</summary>
    static Material Emissive(string path, Color color, float intensity, string texture = null)
    {
        var unlit = Shader.Find("Universal Render Pipeline/Unlit");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(unlit); AssetDatabase.CreateAsset(mat, path); }
        mat.shader = unlit;
        mat.shaderKeywords = new string[0];
        mat.SetTexture("_BaseMap", texture != null ? MeshKit.Tex(texture, false, max: 256) : null);
        var c = color * Mathf.Max(1f, intensity * .55f); c.a = 1f;
        mat.SetColor("_BaseColor", c);
        mat.enableInstancing = true;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Material Cutout(string path, string albedo)
    {
        var mat = MeshKit.LitMaterial(path, albedo, null, null, new Color(1, 1, 1, .8f), .1f);
        mat.SetFloat("_AlphaClip", 1); mat.SetFloat("_Cutoff", .25f); mat.EnableKeyword("_ALPHATEST_ON");
        mat.SetFloat("_Cull", 0);
        mat.renderQueue = (int)RenderQueue.AlphaTest;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // ---------------- 作るときの入れ物
    internal sealed class Ctx
    {
        public bool Ruined;
        public System.Random Rng;
        public readonly Dictionary<string, MeshKit> Groups = new Dictionary<string, MeshKit>();
        public readonly List<(Vector3 center, Vector3 size, Quaternion rot, string surface)> Colliders = new List<(Vector3, Vector3, Quaternion, string)>();
        public readonly List<(string name, Vector3 pos, Color color, float intensity, float range, bool shadows, LightType type, Vector3 euler, float angle)> Lights = new List<(string, Vector3, Color, float, float, bool, LightType, Vector3, float)>();
        public MeshKit K(string group) { if (!Groups.TryGetValue(group, out var k)) Groups[group] = k = new MeshKit(); return k; }
        public float R(float a, float b) => a + (float)Rng.NextDouble() * (b - a);
        public bool Chance(float p) => Rng.NextDouble() < p;
    }

    /// <summary>箱（min〜max）。角を少し丸める。</summary>
    internal static void Box(Ctx c, string g, M mat, Vector3 min, Vector3 max, float bevel = .015f, float uv = 1f)
        => c.K(g).RoundBox((int)mat, (min + max) * .5f, max - min, bevel, 1, null, uv);

    /// <summary>中心・大きさ・向きで箱。</summary>
    internal static void BoxR(Ctx c, string g, M mat, Vector3 center, Vector3 size, Quaternion rot, float bevel = .015f, float uv = 1f)
        => c.K(g).RoundBox((int)mat, center, size, bevel, 1, rot, uv);

    /// <summary>歩くための当たり判定（surface は足音の言葉：wood / carpet / stone / null）。</summary>
    internal static void Solid(Ctx c, Vector3 min, Vector3 max, string surface = null)
        => c.Colliders.Add(((min + max) * .5f, max - min, Quaternion.identity, surface));

    internal static void SolidR(Ctx c, Vector3 center, Vector3 size, Quaternion rot, string surface = null)
        => c.Colliders.Add((center, size, rot, surface));

    internal static void PointLight(Ctx c, string name, Vector3 pos, Color color, float intensity, float range, bool shadows = false)
        => c.Lights.Add((name, pos, color, intensity, range, shadows, LightType.Point, Vector3.zero, 0));

    internal static void SpotLight(Ctx c, string name, Vector3 pos, Vector3 euler, Color color, float intensity, float range, float angle)
        => c.Lights.Add((name, pos, color, intensity, range, true, LightType.Spot, euler, angle));

    // ---------------- メニュー
    [MenuItem("Roomies/Mansion/Art/1 Build Clean")]
    internal static void BuildClean() => Build(false);

    [MenuItem("Roomies/Mansion/Art/2 Build Ruined")]
    internal static void BuildRuined() => Build(true);

    static void Build(bool ruined)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        string path = ruined ? RuinedScene : CleanScene;
        if (ruined && !File.Exists(RuinedScene))
        {
            // 綺麗な館のシーンを写す（お宝などの配置は同じ MansionMap プレハブ。見た目の環境だけを作り分ける）
            if (SceneManager.GetSceneByPath(CleanScene).isLoaded) { Debug.LogError("[Mansion] MansionJob を閉じてから実行してください（写すため）"); return; }
            AssetDatabase.CopyAsset(CleanScene, RuinedScene);
            AssetDatabase.ImportAsset(RuinedScene);
            RegisterScene(RuinedScene);
        }
        var scene = SceneManager.GetSceneByPath(path);
        bool opened = false;
        if (!scene.isLoaded) { scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive); opened = true; }

        var c = new Ctx { Ruined = ruined, Rng = new System.Random(ruined ? 7707 : 101) };
        var mats = Materials(ruined);
        BuildOutside(c);
        BuildHouse(c);
        Furnish(c);
        if (ruined) Ruin(c);

        string rootName = ruined ? "Mansion_Ruined" : "Mansion_Clean";
        foreach (var go in scene.GetRootGameObjects())
            if (go.name == rootName || go.name == "Mansion_Clean" || go.name == "Mansion_Ruined") Object.DestroyImmediate(go);
        var root = new GameObject(rootName);
        SceneManager.MoveGameObjectToScene(root, scene);
        root.transform.position = MapOrigin;
        var visual = new GameObject("Visual").transform; visual.SetParent(root.transform, false);
        string meshPath = $"{ArtDir}/{(ruined ? "MansionRuinedMeshes" : "MansionCleanMeshes")}.asset";
        int verts = 0;
        foreach (var kv in c.Groups.OrderBy(k => k.Key))
        {
            var mesh = MeshKit.SaveInto(meshPath, kv.Value.ToCompactMesh(kv.Key, out var used));
            verts += mesh.vertexCount;
            var go = new GameObject(kv.Key, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(visual, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterials = used.Select(i => mats[i]).ToArray();
            mr.shadowCastingMode = kv.Key.StartsWith("Glow") || kv.Key.StartsWith("Web") ? ShadowCastingMode.Off : ShadowCastingMode.On;
            mr.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
        }
        if (ruined) AddDust(visual);

        // 歩くための当たり判定（見た目と別に、単純な箱だけ）
        var col = new GameObject("Collision").transform; col.SetParent(root.transform, false);
        int n = 0;
        foreach (var (center, size, rot, surface) in c.Colliders)
        {
            var go = new GameObject($"Solid {n++}" + (surface != null ? $" ({surface})" : ""), typeof(BoxCollider));
            go.transform.SetParent(col, false);
            go.transform.localPosition = center; go.transform.localRotation = rot;
            go.GetComponent<BoxCollider>().size = size;
            go.isStatic = true;
            if (surface != null)
            {
                // 足音は当たった物の Renderer の素材名で決まる（FootstepAudio）。描かない Renderer に素材だけ持たせる
                var r = go.AddComponent<MeshRenderer>();
                r.enabled = false;
                r.sharedMaterial = surface == "carpet" ? mats[(int)M.Carpet] : surface == "stone" ? mats[(int)M.Stone] : mats[(int)M.Floor];
            }
        }

        // 明かり（数は少なめ。影は大広間のシャンデリアだけ）
        var lights = new GameObject("Lights").transform; lights.SetParent(root.transform, false);
        foreach (var l in c.Lights)
        {
            var go = new GameObject(l.name, typeof(Light));
            go.transform.SetParent(lights, false);
            go.transform.localPosition = l.pos; go.transform.localRotation = Quaternion.Euler(l.euler);
            var light = go.GetComponent<Light>();
            light.type = l.type; light.color = l.color; light.intensity = l.intensity; light.range = l.range;
            if (l.type == LightType.Spot) { light.spotAngle = l.angle; light.innerSpotAngle = l.angle * .6f; }
            light.shadows = l.shadows ? LightShadows.Soft : LightShadows.None;
            light.lightmapBakeType = LightmapBakeType.Realtime;
            light.renderMode = LightRenderMode.Auto;
        }
        var probe = new GameObject("Reflection probe (hall)", typeof(ReflectionProbe));
        probe.transform.SetParent(lights, false); probe.transform.localPosition = new Vector3(0, 3, 0);
        var rp = probe.GetComponent<ReflectionProbe>();
        rp.size = new Vector3(26, 12, 26); rp.center = new Vector3(0, 2, 3); rp.intensity = ruined ? .6f : .85f; rp.boxProjection = true;
        rp.resolution = 128;
        // 作ったときに 1 回だけ写して保存する（Custom。実行中は写し直さないので軽い）
        rp.mode = ReflectionProbeMode.Custom;
        string probePath = $"{ArtDir}/{(ruined ? "probe_ruined" : "probe_clean")}.exr";
        if (UnityEditor.Lightmapping.BakeReflectionProbe(rp, probePath))
        {
            AssetDatabase.ImportAsset(probePath);
            rp.customBakedTexture = AssetDatabase.LoadAssetAtPath<Texture>(probePath);
        }
        else Debug.LogWarning("[Mansion] 反射プローブを写せませんでした：" + probePath);

        // 古い仮の見た目（MansionMap の Visual/Placeholder）は表示と当たり判定を切る
        HidePlaceholder(scene);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (opened) EditorSceneManager.CloseScene(scene, true);
        Debug.Log($"[Mansion] {(ruined ? "ボロい" : "綺麗な")}館を作りました（部品のまとまり {c.Groups.Count}、頂点 {verts}、当たり判定 {c.Colliders.Count}、明かり {c.Lights.Count}）。シーンを保存しました。");
    }

    static void HidePlaceholder(Scene scene)
    {
        foreach (var map in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MansionJobMap>(true)))
        {
            var ph = map.transform.Find("Visual/Placeholder");
            if (ph != null && ph.gameObject.activeSelf) { ph.gameObject.SetActive(false); EditorUtility.SetDirty(ph.gameObject); }
        }
    }

    /// <summary>ボロい館の舞うほこり（見た目だけのパーティクル）。</summary>
    static void AddDust(Transform parent)
    {
        var go = new GameObject("Dust motes", typeof(ParticleSystem));
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0, 3.5f, 2);
        var ps = go.GetComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true; main.startLifetime = 9f; main.startSpeed = .03f; main.startSize = new ParticleSystem.MinMaxCurve(.015f, .035f);
        main.maxParticles = 260; main.startColor = new Color(1f, .9f, .75f, .55f); main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = -.002f;
        var em = ps.emission; em.rateOverTime = 26;
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(22, 6, 20);
        var noiseM = ps.noise; noiseM.enabled = true; noiseM.strength = .08f; noiseM.frequency = .2f;
        var col = ps.colorOverLifetime; col.enabled = true;
        var grad = new Gradient(); grad.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .3f), new GradientAlphaKey(0, 1) });
        col.color = grad;
        var r = go.GetComponent<ParticleSystemRenderer>();
        var dustPath = $"{MatDir}/mansion_dust_particle.mat";
        var dust = AssetDatabase.LoadAssetAtPath<Material>(dustPath);
        if (dust == null) { dust = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(dust, dustPath); }
        dust.SetFloat("_Surface", 1); dust.SetFloat("_Blend", 2);   // 透明・加算
        dust.SetOverrideTag("RenderType", "Transparent");
        dust.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); dust.SetFloat("_DstBlend", (float)BlendMode.One); dust.SetFloat("_ZWrite", 0);
        dust.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        dust.SetColor("_BaseColor", new Color(1f, .9f, .75f, .5f));
        dust.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(dust);
        r.sharedMaterial = dust;
        r.shadowCastingMode = ShadowCastingMode.Off;
    }

    internal static void RegisterScene(string path)
    {
        var scenes = EditorBuildSettings.scenes.ToList();
        var current = scenes.FirstOrDefault(s => s.path == path);
        if (current == null) scenes.Add(new EditorBuildSettingsScene(path, true)); else current.enabled = true;
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
#endif
