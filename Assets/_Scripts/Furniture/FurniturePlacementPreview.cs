using UnityEngine;

/// <summary>
/// 家具を持っている人の画面だけに出す「置き先のプレビュー」（2026/12/14）。
///  ・半透明の家具（ゴースト）：手を離したときに落ちて着く場所と向き。置ける所は青緑、置けない所は赤
///  ・接地点の輪（marker）：着く面の上に、家具の大きさの輪
/// GameRoom の FurnitureEditController の子に、配置ツール（Roomies/Furniture/3 Build Placement Preview）が置く。
/// ゴーストの形は持っている家具のプレハブから作る（家具は数が実行時に決まる物なので、プレハブを Instantiate する）。
/// </summary>
public class FurniturePlacementPreview : MonoBehaviour
{
    [SerializeField] private Material ghostMaterial;
    [SerializeField] private Transform marker;
    [SerializeField] private Color validColor = new Color(.35f, .95f, .9f, .38f);
    [SerializeField] private Color invalidColor = new Color(1f, .3f, .3f, .38f);
    [SerializeField, Min(0f)] private float markerLift = .015f;

    public static FurniturePlacementPreview Instance { get; private set; }

    private GameObject ghost;
    private int ghostIndex = -1;
    private Renderer[] ghostRenderers;
    private Renderer[] markerRenderers;
    private MaterialPropertyBlock block;

    private void Awake()
    {
        Instance = this;
        block = new MaterialPropertyBlock();
        if (marker != null) { markerRenderers = marker.GetComponentsInChildren<Renderer>(true); marker.gameObject.SetActive(false); }
    }

    private void OnDestroy() { if (Instance == this) Instance = null; }

    /// <summary>プレビューを出す。position は家具のルートの位置（着いたとき）、surfacePoint は着く面の点。</summary>
    public void Show(int catalogIndex, Vector3 position, float yaw, Vector3 surfacePoint, Vector2 footprint, bool valid)
    {
        if (ghostIndex != catalogIndex) BuildGhost(catalogIndex);
        Color color = valid ? validColor : invalidColor;
        block.SetColor("_BaseColor", color);
        if (ghost != null)
        {
            ghost.SetActive(true);
            ghost.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            foreach (var r in ghostRenderers) if (r != null) r.SetPropertyBlock(block);
        }
        if (marker != null)
        {
            marker.gameObject.SetActive(true);
            marker.SetPositionAndRotation(surfacePoint + Vector3.up * markerLift, Quaternion.Euler(0f, yaw, 0f));
            marker.localScale = new Vector3(Mathf.Max(.3f, footprint.x), 1f, Mathf.Max(.3f, footprint.y));
            var mb = new MaterialPropertyBlock();
            mb.SetColor("_BaseColor", new Color(color.r, color.g, color.b, .85f));
            if (markerRenderers != null) foreach (var r in markerRenderers) if (r != null) r.SetPropertyBlock(mb);
        }
    }

    public void Hide()
    {
        if (ghost != null) ghost.SetActive(false);
        if (marker != null) marker.gameObject.SetActive(false);
    }

    private void BuildGhost(int catalogIndex)
    {
        if (ghost != null) Destroy(ghost);
        ghost = null; ghostRenderers = null; ghostIndex = catalogIndex;
        var item = FurnitureCatalog.Get(catalogIndex);
        if (item == null || item.prefab == null || ghostMaterial == null) return;
        ghost = Instantiate(item.prefab, transform);
        ghost.name = "Placement ghost";
        // 形だけを残す（当たり判定・スクリプト・光は消す）
        foreach (var c in ghost.GetComponentsInChildren<Component>(true))
        {
            if (c == null || c is Transform || c is MeshFilter || c is MeshRenderer || c is SkinnedMeshRenderer) continue;
            if (c is Collider col) { Destroy(col); continue; }
            if (c is Behaviour b) b.enabled = false;
            if (c is Light l) l.enabled = false;
        }
        ghostRenderers = ghost.GetComponentsInChildren<Renderer>(true);
        foreach (var r in ghostRenderers)
        {
            var mats = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < mats.Length; i++) mats[i] = ghostMaterial;
            r.sharedMaterials = mats;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
        ghost.SetActive(false);
    }

#if UNITY_EDITOR
    public void EditorAssign(Material ghostMat, Transform markerTransform)
    {
        ghostMaterial = ghostMat;
        marker = markerTransform;
    }
#endif
}
