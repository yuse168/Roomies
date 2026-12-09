#if UNITY_EDITOR
using System.Linq;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class RoomiesHammerBuilder
{
    private const string PrefabPath = "Assets/_Prefabs/Room/PlayHammer.prefab";
    private const string ScenePath = "Assets/_Scenes/GameRoom.unity";
    private static readonly Vector3 FloorPosition = new Vector3(18.4f, 3.34f, 18.3f);

    [MenuItem("Roomies/Hammer/1 Build Prefab")]
    public static void BuildPrefab()
    {
        var root = new GameObject("PlayHammer");
        try
        {
            root.AddComponent<NetworkObject>();
            root.AddComponent<NetworkTransform>();
            var body = root.AddComponent<Rigidbody>();
            var collider = root.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0f, 0.03f);
            collider.size = new Vector3(0.34f, 0.12f, 0.68f);
            var carry = root.AddComponent<CarryableObject>();
            carry.rb = body;
            carry.objectCollider = collider;
            carry.baseForwardPower = 0f;
            carry.baseUpPower = 0f;
            var carrySettings = new SerializedObject(carry);
            carrySettings.FindProperty("impactMinSpeed").floatValue = 10000f;
            carrySettings.ApplyModifiedPropertiesWithoutUndo();
            var hammer = root.AddComponent<PlayHammer>();
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            PutModel(visual);
            var settings = new SerializedObject(hammer);
            settings.FindProperty("visual").objectReferenceValue = visual;
            settings.ApplyModifiedPropertiesWithoutUndo();
            System.IO.Directory.CreateDirectory("Assets/_Prefabs/Room");
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally { Object.DestroyImmediate(root); }
        AssetDatabase.SaveAssets();
    }

    // ================================================================ 見た目（2026/12/09 ゆせさん「ハンマーローポリすぎない？」）
    // 形は ArtSource/Hammer/blender/build_hammer.py（Blender 5.3 をコマンドで。家具と同じ書き出し設定）→ Assets/_Art/Props/Hammer/hammer.fbx。
    // 形の原点はルートと同じ所で、当たり判定の箱の中に収めてある（底 = 箱の底）。ここでは位置も大きさも変えずに置くだけ。
    // 材質は形の材質の枠の名前（fx_〇〇）→ 下の表。部屋・家具と同じテンプレの子（Templates/Variants/<型>/Props/）。
    private const string ModelPath = "Assets/_Art/Props/Hammer/hammer.fbx";
    private const string ModelName = "Model";

    private static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

    private static Material MatFor(string slot)
    {
        switch (slot.Replace("fx_", ""))
        {
            case "hammer_wood": return RoomiesMaterialFinishBuilder.Variant(RoomiesMaterialFinishBuilder.Tpl.Wood, "hammer_wood", Hex("C98E55"),
                m => { m.SetFloat("_Smoothness", .32f); m.SetFloat("_TileSize", .35f); }, "Props");
            case "hammer_paint": return RoomiesMaterialFinishBuilder.Variant(RoomiesMaterialFinishBuilder.Tpl.PaintedMetal, "hammer_paint", Hex("D8453B"),
                m => { m.SetFloat("_Smoothness", .45f); m.SetFloat("_Metallic", 0f); m.SetFloat("_TileSize", .4f); }, "Props");
            case "hammer_steel": return RoomiesMaterialFinishBuilder.Variant(RoomiesMaterialFinishBuilder.Tpl.Metal, "hammer_steel", Hex("5A5F68"),
                m => { m.SetFloat("_Smoothness", .55f); m.SetFloat("_Metallic", .9f); m.SetFloat("_TileSize", .25f); }, "Props");
            case "hammer_polish": return RoomiesMaterialFinishBuilder.Variant(RoomiesMaterialFinishBuilder.Tpl.Metal, "hammer_polish", Hex("D9DCE1"),
                m => { m.SetFloat("_Smoothness", .8f); m.SetFloat("_Metallic", 1f); m.SetFloat("_TileSize", .25f); }, "Props");
        }
        Debug.LogWarning("[Hammer] 材質の表に無い枠：" + slot);
        return RoomiesMaterialFinishBuilder.Variant(RoomiesMaterialFinishBuilder.Tpl.Plastic, "hammer_unknown", Color.gray, null, "Props");
    }

    private static GameObject ImportModel()
    {
        AssetDatabase.ImportAsset(ModelPath, ImportAssetOptions.ForceSynchronousImport);
        var imp = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
        if (imp == null) throw new System.InvalidOperationException("Hammer model not found: " + ModelPath);
        if (imp.importAnimation || imp.addCollider || imp.isReadable || imp.meshCompression != ModelImporterMeshCompression.Off || imp.importCameras || imp.importLights)
        {
            imp.importAnimation = false; imp.addCollider = false; imp.isReadable = false; imp.importCameras = false; imp.importLights = false;
            imp.meshCompression = ModelImporterMeshCompression.Off;
            imp.animationType = ModelImporterAnimationType.None;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
    }

    /// <summary>Visual の中を Blender の形 1 つ（子「Model」）にする。仮の形（Placeholder）は消す。Visual の外には触らない。</summary>
    private static void PutModel(Transform visual)
    {
        var model = ImportModel();
        var mf = model.GetComponentInChildren<MeshFilter>();
        var mr = model.GetComponentInChildren<MeshRenderer>();
        if (mf == null || mr == null) throw new System.InvalidOperationException("Hammer model has no mesh");
        foreach (Transform child in visual.Cast<Transform>().ToArray())
            if (child.name == "Placeholder" || child.name == ModelName) Object.DestroyImmediate(child.gameObject);
        var go = new GameObject(ModelName, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(visual, false);
        go.GetComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterials = mr.sharedMaterials.Select(m => MatFor(m != null ? m.name : "")).ToArray();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        Bounds b = mf.sharedMesh.bounds;
        Debug.Log($"[Hammer] model {mf.sharedMesh.vertexCount} verts, {Enumerable.Range(0, mf.sharedMesh.subMeshCount).Sum(i => (long)mf.sharedMesh.GetIndexCount(i)) / 3} tris, bounds min {b.min:F3} max {b.max:F3}");
    }

    [MenuItem("Roomies/Hammer/3 Rebuild Look")]
    public static void RebuildLook()
    {
        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var visual = root.transform.Find("Visual");
            if (visual == null) throw new System.InvalidOperationException("PlayHammer has no Visual");
            PutModel(visual);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
        Debug.Log("[Hammer] LOOK OK");
    }

    [MenuItem("Roomies/Hammer/2 Place In Open Scene")]
    public static void PlaceInOpenScene()
    {
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        if (!scene.IsValid() || !scene.isLoaded) throw new System.InvalidOperationException("Open GameRoom first");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null) throw new System.InvalidOperationException("Build hammer prefab first");
        var existing = scene.GetRootGameObjects().Where(g => g.name == "PlayHammer").ToArray();
        foreach (var item in existing) Object.DestroyImmediate(item);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        instance.name = "PlayHammer";
        instance.transform.SetPositionAndRotation(FloorPosition, Quaternion.Euler(0f, 25f, 0f));
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new System.Exception("Could not save GameRoom");
    }

    public static void BuildAndPlaceBatch()
    {
        BuildPrefab();
        EditorSceneManager.OpenScene(ScenePath);
        PlaceInOpenScene();
        AssetDatabase.SaveAssets();
        Debug.Log("[Hammer] prefab and scene saved");
    }

    public static void CapturePlacementBatch()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        RoomiesArtAudit.Render(scene, new Vector3(18.4f, 4.8f, 16.4f), FloorPosition, "hammer-placement", width: 1400, height: 1000);
        System.IO.File.Copy("Temp/RoomiesArt/hammer-placement.png", "D:/Bonchan/Roomies_save_reports/hammer_20261209/hammer-placement.png", true);
    }
}
#endif
