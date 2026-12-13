#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 形を作る道具（エディタ専用。2026/12/14、Claude）。宝箱と館で使う。
/// 角の丸い箱（RoundBox）・回転体（Lathe）・円柱（Cylinder）・輪（Torus）・球（Sphere）・押し出し（Extrude）・板（Panel）を、
/// 素材ごとのサブメッシュに足していく。UV は実寸（uvScale m で 1）で貼るので、木目やレンガのテクスチャがどの部品でも同じ大きさに見える。
/// 位置は Push/Pop で重ねられる（家具を組むときの「この場所・この向きで」）。
/// </summary>
internal sealed class MeshKit
{
    readonly List<Vector3> v = new List<Vector3>();
    readonly List<Vector3> n = new List<Vector3>();
    readonly List<Vector2> uv = new List<Vector2>();
    readonly List<List<int>> subs = new List<List<int>>();
    Matrix4x4 m = Matrix4x4.identity;
    readonly Stack<Matrix4x4> stack = new Stack<Matrix4x4>();

    public int VertexCount => v.Count;

    List<int> Sub(int index) { while (subs.Count <= index) subs.Add(new List<int>()); return subs[index]; }

    public void Push(Vector3 position, Quaternion rotation, Vector3? scale = null)
    {
        stack.Push(m);
        m = m * Matrix4x4.TRS(position, rotation, scale ?? Vector3.one);
    }
    public void Push(Vector3 position, float yaw = 0) => Push(position, Quaternion.Euler(0, yaw, 0));
    public void Pop() => m = stack.Pop();

    int Add(Vector3 p, Vector3 normal, Vector2 t)
    {
        v.Add(m.MultiplyPoint3x4(p));
        n.Add(m.MultiplyVector(normal).normalized);
        uv.Add(t);
        return v.Count - 1;
    }

    /// <summary>角の丸い箱。radius は角の丸み（m）、seg は丸みの分け数（1 で面取り）。</summary>
    public void RoundBox(int mat, Vector3 center, Vector3 size, float radius, int seg = 2, Quaternion? rotation = null, float uvScale = 1f, Vector2 uvShift = default)
    {
        Vector3 h = size * .5f;
        float r = Mathf.Max(0f, Mathf.Min(radius, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * .95f));
        seg = Mathf.Max(1, seg);
        if (r <= .0005f) seg = 0;   // 角を丸めない箱は、面ごとに 4 点だけ（頂点を減らす）
        Push(center, rotation ?? Quaternion.identity);
        // 軸ごとの区切り：端の丸み（seg 段）を両側に
        float[] Steps(float half)
        {
            if (seg == 0) return new[] { -half, half };
            var list = new List<float>();
            for (int k = 0; k <= seg; k++) { float a = Mathf.PI * .5f * k / seg; list.Add(-half + r - r * Mathf.Cos(a)); }
            for (int k = seg; k >= 0; k--) { float a = Mathf.PI * .5f * k / seg; list.Add(half - r + r * Mathf.Cos(a)); }
            return list.ToArray();
        }
        var sx = Steps(h.x); var sy = Steps(h.y); var sz = Steps(h.z);
        Vector3 Inner(Vector3 p) => new Vector3(Mathf.Clamp(p.x, -h.x + r, h.x - r), Mathf.Clamp(p.y, -h.y + r, h.y - r), Mathf.Clamp(p.z, -h.z + r, h.z - r));
        void Face(Vector3 normal, Vector3 uAxis, Vector3 vAxis, float[] su, float[] sv, float uHalf, float vHalf)
        {
            var list = Sub(mat);
            int start = v.Count;
            for (int j = 0; j < sv.Length; j++)
                for (int i = 0; i < su.Length; i++)
                {
                    Vector3 onFace = normal * Vector3.Dot(h, Abs(normal)) + uAxis * su[i] + vAxis * sv[j];
                    Vector3 inner = Inner(onFace);
                    Vector3 dir = onFace - inner;
                    Vector3 nn = dir.sqrMagnitude > 1e-10f ? dir.normalized : normal;
                    Vector3 p = r > 0 ? inner + nn * r : onFace;
                    Add(p, nn, new Vector2((su[i] + uHalf) / uvScale, (sv[j] + vHalf) / uvScale) + uvShift);
                }
            int w = su.Length;
            for (int j = 0; j < sv.Length - 1; j++)
                for (int i = 0; i < w - 1; i++)
                {
                    int a = start + j * w + i, b = a + 1, c = a + w, d = c + 1;
                    list.AddRange(new[] { a, c, b, b, c, d });
                }
        }
        Face(Vector3.forward, Vector3.left, Vector3.up, sx, sy, h.x, h.y);       // +Z（左手系で外から見て時計回り）
        Face(Vector3.back, Vector3.right, Vector3.up, sx, sy, h.x, h.y);        // −Z
        Face(Vector3.right, Vector3.forward, Vector3.up, sz, sy, h.z, h.y);     // +X
        Face(Vector3.left, Vector3.back, Vector3.up, sz, sy, h.z, h.y);         // −X
        Face(Vector3.up, Vector3.right, Vector3.forward, sx, sz, h.x, h.z);     // 上
        Face(Vector3.down, Vector3.right, Vector3.back, sx, sz, h.x, h.z);      // 下
        Pop();
    }

    static Vector3 Abs(Vector3 a) => new Vector3(Mathf.Abs(a.x), Mathf.Abs(a.y), Mathf.Abs(a.z));

    /// <summary>回転体（y 軸まわり）。profile は（半径, 高さ）を下から上へ。</summary>
    public void Lathe(int mat, (float r, float y)[] profile, int sides, bool capTop = true, bool capBottom = false, float uvScale = 1f)
    {
        var list = Sub(mat);
        float length = 0f;
        var vs = new float[profile.Length];
        for (int i = 1; i < profile.Length; i++) { length += Vector2.Distance(new Vector2(profile[i].r, profile[i].y), new Vector2(profile[i - 1].r, profile[i - 1].y)); vs[i] = length; }
        int ring = sides + 1;
        int start = v.Count;
        for (int i = 0; i < profile.Length; i++)
        {
            // 輪ごとの法線（前後の点から）
            Vector2 prev = i > 0 ? new Vector2(profile[i - 1].r, profile[i - 1].y) : new Vector2(profile[i].r, profile[i].y);
            Vector2 next = i < profile.Length - 1 ? new Vector2(profile[i + 1].r, profile[i + 1].y) : new Vector2(profile[i].r, profile[i].y);
            Vector2 tangent = (next - prev).normalized;
            Vector2 outward = new Vector2(tangent.y, -tangent.x);
            for (int s = 0; s <= sides; s++)
            {
                float a = s * Mathf.PI * 2f / sides;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Add(dir * profile[i].r + Vector3.up * profile[i].y, (dir * outward.x + Vector3.up * outward.y).normalized,
                    new Vector2(a * Mathf.Max(.05f, profile[i].r) / uvScale, vs[i] / uvScale));
            }
        }
        for (int i = 0; i < profile.Length - 1; i++)
            for (int s = 0; s < sides; s++)
            {
                int a = start + i * ring + s, b = a + 1, c = a + ring, d = c + 1;
                list.AddRange(new[] { a, c, b, b, c, d });
            }
        if (capTop) Cap(mat, profile[profile.Length - 1].r, profile[profile.Length - 1].y, sides, true, uvScale);
        if (capBottom) Cap(mat, profile[0].r, profile[0].y, sides, false, uvScale);
    }

    void Cap(int mat, float r, float y, int sides, bool up, float uvScale)
    {
        if (r <= 0.0001f) return;
        var list = Sub(mat);
        int c = Add(new Vector3(0, y, 0), up ? Vector3.up : Vector3.down, new Vector2(.5f, .5f));
        int first = v.Count;
        for (int s = 0; s <= sides; s++)
        {
            float a = s * Mathf.PI * 2f / sides;
            Add(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), up ? Vector3.up : Vector3.down, new Vector2(Mathf.Cos(a) * r / uvScale + .5f, Mathf.Sin(a) * r / uvScale + .5f));
        }
        for (int s = 0; s < sides; s++)
            list.AddRange(up ? new[] { c, first + s + 1, first + s } : new[] { c, first + s, first + s + 1 });
    }

    /// <summary>2 点を結ぶ円柱。</summary>
    public void Cylinder(int mat, Vector3 a, Vector3 b, float radius, int sides = 12, bool caps = true, float uvScale = 1f)
    {
        Vector3 dir = b - a;
        float len = dir.magnitude;
        if (len < 1e-5f) return;
        Push(a, Quaternion.FromToRotation(Vector3.up, dir / len));
        Lathe(mat, new[] { (radius, 0f), (radius, len) }, sides, caps, caps, uvScale);
        Pop();
    }

    /// <summary>輪（ドーナツ）。中心・向き（輪の面の法線が up）・大きい半径・太さ。</summary>
    public void Torus(int mat, Vector3 center, Quaternion rotation, float R, float r, int seg = 16, int sides = 8, float arc = 360f)
    {
        var list = Sub(mat);
        Push(center, rotation);
        int start = v.Count;
        int ring = sides + 1;
        for (int i = 0; i <= seg; i++)
        {
            float u = i * arc * Mathf.Deg2Rad / seg;
            Vector3 c = new Vector3(Mathf.Cos(u) * R, 0, Mathf.Sin(u) * R);
            Vector3 outDir = new Vector3(Mathf.Cos(u), 0, Mathf.Sin(u));
            for (int s = 0; s <= sides; s++)
            {
                float t = s * Mathf.PI * 2f / sides;
                Vector3 nn = outDir * Mathf.Cos(t) + Vector3.up * Mathf.Sin(t);
                Add(c + nn * r, nn, new Vector2((float)i / seg, (float)s / sides));
            }
        }
        for (int i = 0; i < seg; i++)
            for (int s = 0; s < sides; s++)
            {
                int a = start + i * ring + s, b = a + 1, c2 = a + ring, d = c2 + 1;
                list.AddRange(new[] { a, b, c2, b, d, c2 });
            }
        Pop();
    }

    public void Sphere(int mat, Vector3 center, float radius, int lat = 8, int lon = 12, Vector3? scale = null)
    {
        var list = Sub(mat);
        Push(center, Quaternion.identity, scale);
        int start = v.Count;
        for (int i = 0; i <= lat; i++)
        {
            float th = Mathf.PI * i / lat;
            for (int j = 0; j <= lon; j++)
            {
                float ph = 2 * Mathf.PI * j / lon;
                Vector3 d = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                Add(d * radius, d, new Vector2((float)j / lon, 1f - (float)i / lat));
            }
        }
        for (int i = 0; i < lat; i++)
            for (int j = 0; j < lon; j++)
            {
                int a = start + i * (lon + 1) + j, b = a + 1, c = a + lon + 1, d = c + 1;
                list.AddRange(new[] { a, b, c, b, d, c });
            }
        Pop();
    }

    /// <summary>凸の多角形（xy 平面、反時計回り）を z0〜z1 に押し出す。</summary>
    public void Extrude(int mat, Vector2[] poly, float z0, float z1, float uvScale = 1f)
    {
        var list = Sub(mat);
        // 前（−Z）と後ろ（+Z）
        for (int side = 0; side < 2; side++)
        {
            float z = side == 0 ? z0 : z1;
            Vector3 nn = side == 0 ? Vector3.back : Vector3.forward;
            int start = v.Count;
            foreach (var p in poly) Add(new Vector3(p.x, p.y, z), nn, p / uvScale);
            for (int i = 1; i < poly.Length - 1; i++)
                list.AddRange(side == 0 ? new[] { start, start + i + 1, start + i } : new[] { start, start + i, start + i + 1 });
        }
        for (int i = 0; i < poly.Length; i++)
        {
            Vector2 a = poly[i], b = poly[(i + 1) % poly.Length];
            Vector2 e = b - a;
            Vector3 nn = new Vector3(e.y, -e.x, 0).normalized;
            float len = e.magnitude;
            int s = v.Count;
            Add(new Vector3(a.x, a.y, z0), nn, new Vector2(0, 0)); Add(new Vector3(b.x, b.y, z0), nn, new Vector2(len / uvScale, 0));
            Add(new Vector3(a.x, a.y, z1), nn, new Vector2(0, (z1 - z0) / uvScale)); Add(new Vector3(b.x, b.y, z1), nn, new Vector2(len / uvScale, (z1 - z0) / uvScale));
            list.AddRange(new[] { s, s + 1, s + 2, s + 1, s + 3, s + 2 });
        }
    }

    /// <summary>四角い板（絵・看板）。正面は −Z。uv は貼る範囲。</summary>
    public void Panel(int mat, Vector3 center, Vector2 size, Quaternion rotation, Rect uvRect)
    {
        var list = Sub(mat);
        Push(center, rotation);
        float x = size.x * .5f, y = size.y * .5f;
        int s = v.Count;
        Add(new Vector3(-x, -y, 0), Vector3.back, new Vector2(uvRect.xMin, uvRect.yMin));
        Add(new Vector3(x, -y, 0), Vector3.back, new Vector2(uvRect.xMax, uvRect.yMin));
        Add(new Vector3(-x, y, 0), Vector3.back, new Vector2(uvRect.xMin, uvRect.yMax));
        Add(new Vector3(x, y, 0), Vector3.back, new Vector2(uvRect.xMax, uvRect.yMax));
        list.AddRange(new[] { s, s + 2, s + 1, s + 1, s + 2, s + 3 });
        Pop();
    }

    /// <summary>メッシュにする（材料の数だけサブメッシュ）。path に保存する（同じ名前は上書き）。</summary>
    public Mesh ToMesh(string name, int materialCount)
    {
        var mesh = new Mesh { name = name, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
        mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv);
        mesh.subMeshCount = materialCount;
        for (int i = 0; i < materialCount; i++) mesh.SetTriangles(i < subs.Count ? subs[i] : new List<int>(), i);
        mesh.RecalculateBounds();
        mesh.RecalculateTangents();
        return mesh;
    }

    /// <summary>使った素材だけのサブメッシュにする（館のように素材の多い組で、空の描画を作らない）。used は元の素材の番号。</summary>
    public Mesh ToCompactMesh(string name, out int[] used)
    {
        var keep = new List<int>();
        for (int i = 0; i < subs.Count; i++) if (subs[i].Count > 0) keep.Add(i);
        used = keep.ToArray();
        var mesh = new Mesh { name = name, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
        mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv);
        mesh.subMeshCount = keep.Count;
        for (int i = 0; i < keep.Count; i++) mesh.SetTriangles(subs[keep[i]], i);
        mesh.RecalculateBounds();
        mesh.RecalculateTangents();
        return mesh;
    }

    // ---------------- 保存の道具
    /// <summary>メッシュを 1 つのファイル（.asset）にまとめて保存する。同じ名前のメッシュは中身を入れ替える（参照は切れない）。</summary>
    internal static Mesh SaveInto(string assetPath, Mesh mesh)
    {
        var existing = AssetDatabase.LoadAllAssetsAtPath(assetPath);
        foreach (var o in existing)
            if (o is Mesh old && old.name == mesh.name)
            {
                old.Clear();
                old.indexFormat = mesh.indexFormat;
                old.SetVertices(mesh.vertices); old.SetNormals(mesh.normals); old.SetUVs(0, mesh.uv); old.SetTangents(mesh.tangents);
                old.subMeshCount = mesh.subMeshCount;
                for (int i = 0; i < mesh.subMeshCount; i++) old.SetTriangles(mesh.GetTriangles(i), i);
                old.RecalculateBounds();
                EditorUtility.SetDirty(old);
                UnityEngine.Object.DestroyImmediate(mesh);
                return old;
            }
        if (!System.IO.File.Exists(assetPath)) AssetDatabase.CreateAsset(mesh, assetPath);
        else AssetDatabase.AddObjectToAsset(mesh, assetPath);
        return mesh;
    }

    /// <summary>URP Lit（質感つき）。albedo・normal・metallic（R=金属、A=つや）を貼る。</summary>
    internal static Material LitMaterial(string path, string albedo, string normal, string metallicGloss, Color tint, float smoothness = .3f, float metallic = 0f, float bump = 1f)
    {
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(lit); AssetDatabase.CreateAsset(mat, path); }
        mat.shader = lit;
        mat.shaderKeywords = new string[0];
        mat.SetColor("_BaseColor", tint);
        mat.SetTexture("_BaseMap", albedo != null ? Tex(albedo, false) : null);
        mat.SetTexture("_BumpMap", null);
        mat.SetTexture("_MetallicGlossMap", null);
        if (normal != null) { mat.SetTexture("_BumpMap", Tex(normal, true)); mat.SetFloat("_BumpScale", bump); mat.EnableKeyword("_NORMALMAP"); }
        if (metallicGloss != null)
        {
            mat.SetTexture("_MetallicGlossMap", Tex(metallicGloss, false, linear: true));
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat.SetFloat("_Smoothness", 1f);   // つやは絵の A をそのまま使う
        }
        else mat.SetFloat("_Smoothness", smoothness);
        mat.SetFloat("_Metallic", metallic);
        mat.enableInstancing = true;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    internal static Texture2D Tex(string path, bool normal, bool linear = false, int max = 1024)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) { Debug.LogError("[MeshKit] 絵がありません：" + path); return null; }
        bool dirty = false;
        var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        if (imp.textureType != type) { imp.textureType = type; dirty = true; }
        if (!normal && imp.sRGBTexture == linear) { imp.sRGBTexture = !linear; dirty = true; }
        if (imp.maxTextureSize != max) { imp.maxTextureSize = max; dirty = true; }
        if (!imp.mipmapEnabled) { imp.mipmapEnabled = true; dirty = true; }
        if (imp.anisoLevel < 4) { imp.anisoLevel = 4; dirty = true; }
        if (imp.wrapMode != TextureWrapMode.Repeat) { imp.wrapMode = TextureWrapMode.Repeat; dirty = true; }
        if (dirty) imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
#endif
