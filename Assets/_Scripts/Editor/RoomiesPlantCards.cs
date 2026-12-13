#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 葉・草のカード（2026/12/08 ゆせさんの依頼 #13）。丸いポリゴンの葉の代わりに、透明の絵を貼った板を交差させて置く。
/// 絵は Codex の画像生成（Assets/_Art/Restyle/Nature/Cards/。元は Roomies_save_reports/design_20261208/generated/）。絵そのものは加工せず、
/// 余白は板の UV で切る（Card の表）。素材は風で揺れる「Roomies/Foliage Lit」（両面・アルファの切り抜き）。
/// 形（交差した板）は Assets/_Art/Restyle/Nature/Cards/PlantCards.asset。置くのは：
///  ・小物の鉢（RoomiesArtLibraryBuilder.Planter）・警察署と家の植木鉢（RoomiesTownRebuild.PotPlant）・花壇の草（RoomiesGardenSoilFix）
/// </summary>
internal static class RoomiesPlantCards
{
    const string TexDir = "Assets/_Art/Restyle/Nature/Cards/";
    const string MatDir = "Assets/_Materials/Nature/Cards/";
    const string MeshPath = TexDir + "PlantCards.asset";

    /// <summary>絵ごとの中身の範囲（UV。下が 0）。生成した絵の透明でない所を測った値。青緑の葉は根元が下の端に少し届かないので vMin で合わせる。</summary>
    internal struct Card { public string tex; public Rect uv; public float wind; public bool shadow; }
    internal static readonly Card LeafGreen = new Card { tex = "A_leaf_green", uv = Rect.MinMaxRect(.061f, .0f, .917f, .85f), wind = .03f, shadow = true };
    internal static readonly Card LeafTeal = new Card { tex = "A_leaf_teal", uv = Rect.MinMaxRect(.018f, .0144f, .982f, .911f), wind = .03f, shadow = true };
    internal static readonly Card Grass1 = new Card { tex = "B_grass_1", uv = Rect.MinMaxRect(.005f, .0f, .995f, .316f), wind = .05f, shadow = false };
    internal static readonly Card Grass2 = new Card { tex = "B_grass_2", uv = Rect.MinMaxRect(.005f, .0f, .995f, .327f), wind = .05f, shadow = false };

    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

    /// <summary>絵の取り込みの設定（大きさは生成のまま。Max Size で 1024 に抑える）と、素材。</summary>
    internal static Material Mat(Card c)
    {
        if (mats.TryGetValue(c.tex, out var m) && m != null) return m;
        string texPath = TexDir + c.tex + ".png";
        var imp = (TextureImporter)AssetImporter.GetAtPath(texPath);
        if (imp == null) throw new System.Exception("missing " + texPath);
        bool dirty = imp.alphaIsTransparency != true || imp.maxTextureSize != 1024 || imp.wrapMode != TextureWrapMode.Clamp || !imp.mipmapEnabled || !imp.mipMapsPreserveCoverage;
        if (dirty)
        {
            imp.textureType = TextureImporterType.Default;
            imp.alphaSource = TextureImporterAlphaSource.FromInput;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = true;
            imp.mipMapsPreserveCoverage = true;   // 遠くで葉が痩せて消えないように
            imp.alphaTestReferenceValue = .5f;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.maxTextureSize = 1024;
            imp.SaveAndReimport();
        }
        System.IO.Directory.CreateDirectory(MatDir);
        string path = MatDir + "M_Card_" + c.tex + ".mat";
        m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Roomies/Foliage Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Cutoff", .5f);
        m.SetFloat("_Smoothness", .12f);
        m.SetFloat("_Translucency", .35f);
        m.SetFloat("_WindMode", 1);          // 草：UV の上ほど揺れる
        m.SetFloat("_WindStrength", c.wind);
        m.SetFloat("_WindSpeed", 1.1f);
        m.SetFloat("_WindFadeDistance", 40f);
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        mats[c.tex] = m;
        return m;
    }

    /// <summary>交差した板（count 枚を 180/count 度ずつ回す）。根元が原点、幅 width、高さは絵の縦横比から。uSub で絵の横の一部だけを使う。</summary>
    internal static Mesh CardMesh(Card c, float width, int count, float yaw0 = 0f, float lean = 0f, Rect? uSub = null)
    {
        Rect uv = c.uv;
        if (uSub.HasValue) uv = Rect.MinMaxRect(Mathf.Lerp(c.uv.xMin, c.uv.xMax, uSub.Value.xMin), uv.yMin, Mathf.Lerp(c.uv.xMin, c.uv.xMax, uSub.Value.xMax), uv.yMax);
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + c.tex + ".png");
        var imp = (TextureImporter)AssetImporter.GetAtPath(TexDir + c.tex + ".png");
        imp.GetSourceTextureWidthAndHeight(out int tw, out int th);
        float aspect = uv.width * tw / (uv.height * th);
        float height = width / aspect;
        string key = $"card_{c.tex}_{Mathf.RoundToInt(width * 100)}_{count}_{Mathf.RoundToInt(yaw0)}_{Mathf.RoundToInt(lean)}_{Mathf.RoundToInt(uv.xMin * 100)}";
        var mesh = LoadOrCreate(key);
        var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>();
        for (int i = 0; i < count; i++)
        {
            var rot = Quaternion.Euler(0, yaw0 + i * 180f / count, 0) * Quaternion.Euler(lean * (i % 2 == 0 ? 1 : -1), 0, 0);
            Vector3 right = rot * Vector3.right, up = rot * Vector3.up, fwd = rot * Vector3.forward;
            // 葉の向き：板の向きと上を混ぜる（両面で同じ明るさに近づける）
            Vector3 nn = (Vector3.up * .7f + fwd * .3f).normalized;
            int b = v.Count;
            v.Add(-right * width / 2); v.Add(right * width / 2); v.Add(right * width / 2 + up * height); v.Add(-right * width / 2 + up * height);
            u.Add(new Vector2(uv.xMin, uv.yMin)); u.Add(new Vector2(uv.xMax, uv.yMin)); u.Add(new Vector2(uv.xMax, uv.yMax)); u.Add(new Vector2(uv.xMin, uv.yMax));
            for (int k = 0; k < 4; k++) n.Add(nn);
            t.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
        }
        mesh.Clear(); mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, u); mesh.SetTriangles(t, 0);
        mesh.RecalculateTangents(); mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    /// <summary>上が空いた輪（植木鉢のふち）。</summary>
    internal static Mesh RingMesh(float outer, float inner, float height, int segments = 24)
    {
        var mesh = LoadOrCreate($"ring_{Mathf.RoundToInt(outer * 1000)}_{Mathf.RoundToInt(inner * 1000)}_{Mathf.RoundToInt(height * 1000)}");
        var v = new List<Vector3>(); var t = new List<int>(); var u = new List<Vector2>();
        Vector2[] prof = { new Vector2(inner, 0), new Vector2(inner, height), new Vector2(outer, height), new Vector2(outer, 0) };
        for (int j = 0; j < prof.Length - 1; j++)
            for (int i = 0; i < segments; i++)
            {
                float a0 = i * Mathf.PI * 2 / segments, a1 = (i + 1) * Mathf.PI * 2 / segments;
                Vector3 P(Vector2 p, float a) => new Vector3(Mathf.Cos(a) * p.x, p.y, Mathf.Sin(a) * p.x);
                int b = v.Count;
                v.Add(P(prof[j], a0)); v.Add(P(prof[j], a1)); v.Add(P(prof[j + 1], a1)); v.Add(P(prof[j + 1], a0));
                u.Add(new Vector2(i / (float)segments, j / 3f)); u.Add(new Vector2((i + 1f) / segments, j / 3f)); u.Add(new Vector2((i + 1f) / segments, (j + 1) / 3f)); u.Add(new Vector2(i / (float)segments, (j + 1) / 3f));
                t.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
            }
        mesh.Clear(); mesh.SetVertices(v); mesh.SetUVs(0, u); mesh.SetTriangles(t, 0);
        // 向きをそろえる：外向き（内の壁は内向き）になるよう、三角形の向きを直す
        var tris = mesh.triangles; var vs = mesh.vertices;
        for (int i = 0; i < tris.Length; i += 3)
        {
            Vector3 a = vs[tris[i]], bb = vs[tris[i + 1]], c = vs[tris[i + 2]];
            Vector3 nrm = Vector3.Cross(bb - a, c - a), mid = (a + bb + c) / 3;
            float r = new Vector2(mid.x, mid.z).magnitude;
            Vector3 want = Mathf.Abs(nrm.y) > .5f * nrm.magnitude ? Vector3.up : (r < (inner + outer) / 2 ? -new Vector3(mid.x, 0, mid.z) : new Vector3(mid.x, 0, mid.z));
            if (Vector3.Dot(nrm, want) < 0) { tris[i + 1] = tris[i + 1] ^ tris[i + 2]; tris[i + 2] = tris[i + 1] ^ tris[i + 2]; tris[i + 1] = tris[i + 1] ^ tris[i + 2]; }
        }
        mesh.triangles = tris;
        mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    static Mesh LoadOrCreate(string key)
    {
        var all = AssetDatabase.LoadAllAssetsAtPath(MeshPath).OfType<Mesh>().ToList();
        var mesh = all.FirstOrDefault(m => m.name == key);
        if (mesh != null) return mesh;
        mesh = new Mesh { name = key };
        if (AssetDatabase.LoadMainAssetAtPath(MeshPath) == null) AssetDatabase.CreateAsset(mesh, MeshPath);
        else AssetDatabase.AddObjectToAsset(mesh, MeshPath);
        return mesh;
    }

    internal static GameObject Place(Transform parent, string name, Mesh mesh, Material mat, Vector3 localPos, float yaw = 0, float scale = 1, bool shadow = true)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)) { isStatic = true };
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos; go.transform.localRotation = Quaternion.Euler(0, yaw, 0); go.transform.localScale = Vector3.one * scale;
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
        return go;
    }

    /// <summary>
    /// 鉢の上の葉（緑の大きい束と、青緑の小さい束を重ねる）。soil は土の上面の真ん中（親のローカル）、size は葉の幅の目安。
    /// 返すのは置いた物（名前は「Pot leaves」）。
    /// </summary>
    internal static void PotLeaves(Transform parent, Vector3 soil, float size, float yaw = 0)
    {
        Place(parent, "Pot leaves", CardMesh(LeafGreen, size, 3, 0, 8), Mat(LeafGreen), soil, yaw);
        Place(parent, "Pot leaves", CardMesh(LeafTeal, size * .78f, 2, 30, 12), Mat(LeafTeal), soil + new Vector3(0, .005f, 0), yaw + 15);
    }

    /// <summary>花壇の草の束（草の絵の横 1/3 ずつを、2 枚交差させる）。</summary>
    internal static void GrassClump(Transform parent, Vector3 at, int variant, float yaw, float width = .55f)
    {
        var card = variant % 2 == 0 ? Grass1 : Grass2;
        int third = (variant / 2) % 3;
        var sub = Rect.MinMaxRect(third / 3f, 0, (third + 1) / 3f, 1);
        Place(parent, "Garden grass", CardMesh(card, width, 2, 0, 0, sub), Mat(card), at, yaw, 1, false);
    }
}
#endif
