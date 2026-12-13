#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 家具の操作感と、持ち方の設定（2026/12/14、Claude）。何度実行しても同じ結果。
///  ・Roomies/Furniture/3 Build Placement Preview … GameRoom の FurnitureEditController の子に、置き先のプレビュー（ゴーストと接地点の印）を置く
///  ・Roomies/Player/Set Hand Hold … ハンマーと宝箱を「右下に手で持つ」設定にする（CarryableObject の handHold）
/// </summary>
internal static class RoomiesFurnitureFeel
{
    const string ArtDir = "Assets/_Art/Furniture";
    const string MatDir = "Assets/_Materials/Furniture";

    [MenuItem("Roomies/Furniture/3 Build Placement Preview")]
    internal static void BuildPreview()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var controller = Object.FindAnyObjectByType<FurnitureEditController>(FindObjectsInactive.Include);
        if (controller == null) { Debug.LogError("[Furniture] FurnitureEditController が見つかりません。GameRoom を開いてください。"); return; }

        Directory.CreateDirectory(ArtDir);
        Directory.CreateDirectory(MatDir);
        var ghostMat = UnlitTransparent("furn_placement_ghost", new Color(.35f, .95f, .9f, .38f));
        var markerMat = UnlitTransparent("furn_placement_marker", new Color(.35f, .95f, .9f, .85f));
        var mesh = MarkerMesh();

        var old = controller.transform.Find("PlacementPreview");
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
        var go = new GameObject("PlacementPreview", typeof(FurniturePlacementPreview));
        Undo.RegisterCreatedObjectUndo(go, "Build placement preview");
        go.transform.SetParent(controller.transform, false);
        var marker = new GameObject("Marker", typeof(MeshFilter), typeof(MeshRenderer));
        marker.transform.SetParent(go.transform, false);
        marker.GetComponent<MeshFilter>().sharedMesh = mesh;
        var mr = marker.GetComponent<MeshRenderer>();
        mr.sharedMaterial = markerMat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        marker.SetActive(false);
        go.GetComponent<FurniturePlacementPreview>().EditorAssign(ghostMat, marker.transform);
        EditorSceneManager.MarkSceneDirty(controller.gameObject.scene);
        Debug.Log("[Furniture] 置き先のプレビューを置きました（GameRoom を保存してください）");
    }

    static Material UnlitTransparent(string name, Color color)
    {
        string path = $"{MatDir}/{name}.mat";
        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
        m.shader = shader;
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0);
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_SrcBlendAlpha", 1); m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0);
        m.SetFloat("_Cull", 0);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent + 10;
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>1m 四方の、細い外枠と四隅のかぎ（大きさは家具に合わせて伸ばす）。</summary>
    static Mesh MarkerMesh()
    {
        string path = $"{ArtDir}/placement_marker.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh == null) { mesh = new Mesh { name = "placement_marker" }; AssetDatabase.CreateAsset(mesh, path); }
        var v = new List<Vector3>(); var t = new List<int>();
        void Rect(float x0, float z0, float x1, float z1)
        {
            int i = v.Count;
            v.Add(new Vector3(x0, 0, z0)); v.Add(new Vector3(x1, 0, z0)); v.Add(new Vector3(x1, 0, z1)); v.Add(new Vector3(x0, 0, z1));
            t.AddRange(new[] { i, i + 2, i + 1, i, i + 3, i + 2 });
        }
        const float h = .5f, line = .018f, corner = .16f, thick = .045f;
        Rect(-h, -h, h, -h + line); Rect(-h, h - line, h, h); Rect(-h, -h, -h + line, h); Rect(h - line, -h, h, h);   // 外枠
        foreach (var sx in new[] { -1f, 1f })
            foreach (var sz in new[] { -1f, 1f })
            {
                float cx = sx * h, cz = sz * h;
                Rect(Mathf.Min(cx, cx - sx * corner), Mathf.Min(cz, cz - sz * thick), Mathf.Max(cx, cx - sx * corner), Mathf.Max(cz, cz - sz * thick));
                Rect(Mathf.Min(cx, cx - sx * thick), Mathf.Min(cz, cz - sz * corner), Mathf.Max(cx, cx - sx * thick), Mathf.Max(cz, cz - sz * corner));
            }
        mesh.Clear(); mesh.SetVertices(v); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    // ---------------- 右下に手で持つ
    internal static readonly (string path, Vector3 offset, Vector3 euler)[] HandHolds =
    {
        // ハンマー：柄を右手で握って、頭を少し前に倒す
        ("Assets/_Prefabs/Room/PlayHammer.prefab", new Vector3(.44f, -.4f, .72f), new Vector3(-8f, -10f, -14f)),
        // 宝箱：両手で抱えて、右下に寄せる（ふたが見える向き。画面の半分をふさがない遠さ）
        ("Assets/_Prefabs/rare_Box.prefab", new Vector3(.38f, -.47f, 1.02f), new Vector3(12f, -24f, 0f)),
    };

    [MenuItem("Roomies/Player/Set Hand Hold")]
    internal static void SetHandHold()
    {
        foreach (var (path, offset, euler) in HandHolds)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var carry = root.GetComponent<CarryableObject>();
                if (carry == null) { Debug.LogWarning("[Player] CarryableObject が無い：" + path); continue; }
                var so = new SerializedObject(carry);
                so.FindProperty("handHold").boolValue = true;
                so.FindProperty("handOffset").vector3Value = offset;
                so.FindProperty("handEuler").vector3Value = euler;
                so.FindProperty("heldVisual").objectReferenceValue = root.transform.Find("Visual");
                so.ApplyModifiedPropertiesWithoutUndo();
                // ハンマーは振る動きを Visual/Model に移す（Visual は手元に固定するので）
                var hammer = root.GetComponent<PlayHammer>();
                if (hammer != null)
                {
                    var model = root.transform.Find("Visual/Model");
                    var hs = new SerializedObject(hammer);
                    hs.FindProperty("visual").objectReferenceValue = model;
                    hs.ApplyModifiedPropertiesWithoutUndo();
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
                Debug.Log($"[Player] {path}: 右下に手で持つ（{offset} / {euler}）");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}
#endif
