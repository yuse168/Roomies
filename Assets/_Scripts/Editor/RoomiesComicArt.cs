#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>
/// コミック風の画面（導入コミック・貧乏神ずもうの表示）に使う、計算で作る小さな絵と文字の材質。エディタ専用。
/// 絵は Assets/_Art/Comic/UI/ に PNG で書いて、Sprite として取り込む（何度呼んでも同じ物）。
///   comic_paper      … 少し黄ばんだ紙（ページの地）
///   comic_halftone   … 網点（ベンデイ・ドット）。くり返して重ねる
///   comic_frame      … コマの黒い枠（9 スライス）
///   comic_balloon    … 白い吹き出し（角の大きく丸い板、黒いふち。9 スライス）
///   comic_tail       … 吹き出しのしっぽ（下向きの三角）
///   comic_bubble     … 考えている吹き出しの小さな丸
///   comic_caption    … ナレーションの箱（黄色、黒いふち。9 スライス）
///   comic_shade      … 仮の絵の明暗（上が明るい）
/// 文字の材質（Assets/_Materials/Comic/）：効果の文字の太いふち、吹き出しの文字（ふちなし）。
/// </summary>
internal static class RoomiesComicArt
{
    public const string Dir = "Assets/_Art/Comic/UI";
    public const string ArtDir = "Assets/_Art/Comic";
    public const string MatDir = "Assets/_Materials/Comic";
    public const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/MPLUSU-Black SDF.asset";

    public static readonly Color Ink = new Color(.07f, .06f, .08f);
    public static readonly Color Paper = new Color(.96f, .92f, .80f);
    public static readonly Color CaptionYellow = new Color(1f, .87f, .36f);
    public static readonly Color SfxYellow = new Color(1f, .86f, .16f);
    public static readonly Color SfxRed = new Color(.93f, .2f, .22f);

    public static Color Speaker(string who) => who switch
    {
        "green" => new Color(.32f, .76f, .40f),
        "blue" => new Color(.18f, .48f, .92f),
        "pink" => new Color(.92f, .34f, .68f),
        "landlord" => new Color(.35f, .3f, .42f),
        "binbou" => new Color(.55f, .5f, .62f),
        _ => new Color(.95f, .62f, .25f),
    };

    public static Sprite Paper_, Halftone, Frame, Balloon, Tail, Bubble, Caption, Shade;
    public static TMP_FontAsset Font;
    public static Material SfxMaterial, TextMaterial;

    public static void Load()
    {
        Directory.CreateDirectory(Dir);
        Directory.CreateDirectory(MatDir);
        Paper_ = Make("comic_paper.png", 256, 0, false, PaperPixel);
        Halftone = Make("comic_halftone.png", 64, 0, false, HalftonePixel, repeat: true);
        Frame = Make("comic_frame.png", 64, 14, true, FramePixel);
        Balloon = Make("comic_balloon.png", 128, 54, true, BalloonPixel);
        Tail = Make("comic_tail.png", 64, 0, true, TailPixel, version: TailVersion);
        Bubble = Make("comic_bubble.png", 64, 0, true, BubblePixel);
        Caption = Make("comic_caption.png", 64, 14, true, CaptionPixel);
        Shade = Make("comic_shade.png", 64, 0, false, ShadePixel);
        Font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        SfxMaterial = FontMaterial("comic_sfx", m =>
        {
            m.SetFloat("_FaceDilate", .25f);
            m.SetFloat("_OutlineWidth", .32f);
            m.SetColor("_OutlineColor", Ink);
            m.EnableKeyword("UNDERLAY_ON");
            m.SetColor("_UnderlayColor", new Color(.9f, .2f, .25f, 1f));
            m.SetFloat("_UnderlayOffsetX", .6f);
            m.SetFloat("_UnderlayOffsetY", -.6f);
            m.SetFloat("_UnderlayDilate", .4f);
        });
        TextMaterial = FontMaterial("comic_text", m =>
        {
            m.SetFloat("_FaceDilate", 0f);
            m.SetFloat("_OutlineWidth", 0f);
        });
    }

    static Material FontMaterial(string name, System.Action<Material> setup)
    {
        string path = $"{MatDir}/{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (Font == null) return mat;
        if (mat == null)
        {
            mat = new Material(Font.material) { name = name };
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.shader = Font.material.shader;
            mat.SetTexture("_MainTex", Font.material.GetTexture("_MainTex"));
        }
        setup(mat);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    /// <summary>絵が届いていれば（Assets/_Art/Comic/&lt;ID&gt;.jpg か .png。ArtSource/Story/make_story_art.py が入れる）Sprite で返す。無ければ null。</summary>
    public static Sprite PanelArt(string id)
    {
        string path = $"{ArtDir}/{id}.jpg";
        if (AssetImporter.GetAtPath(path) == null) path = $"{ArtDir}/{id}.png";
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return null;
        if (imp.textureType != TextureImporterType.Sprite || imp.maxTextureSize != 2048)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.mipmapEnabled = false;
            imp.maxTextureSize = 2048;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // ================================================================ 絵を作る
    delegate Color Pixel(float x, float y, int size);

    /// <summary>
    /// version を付けた絵は、取り込みの userData に書いた版と違えば描き直す（同じファイルに書くので GUID と参照はそのまま）。
    /// 版の無い絵は、ファイルが無いときだけ描く（前のまま）。
    /// </summary>
    static Sprite Make(string file, int size, int border, bool alpha, Pixel pixel, bool repeat = false, string version = null)
    {
        string path = $"{Dir}/{file}";
        var current = AssetImporter.GetAtPath(path);
        bool stale = version != null && (current == null || current.userData != version);
        if (!File.Exists(path) || stale)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    px[y * size + x] = pixel(x + .5f, y + .5f, size);
            tex.SetPixels(px);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            if (version != null)
            {
                var vi = AssetImporter.GetAtPath(path);
                vi.userData = version;
                vi.SaveAndReimport();
            }
        }
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        if (imp != null && (imp.textureType != TextureImporterType.Sprite || (int)imp.spriteBorder.x != border))
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spriteBorder = new Vector4(border, border, border, border);
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = alpha;
            imp.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            imp.filterMode = FilterMode.Bilinear;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static float Hash(float x, float y) => Mathf.Repeat(Mathf.Sin(x * 12.9898f + y * 78.233f) * 43758.547f, 1f);

    static Color PaperPixel(float x, float y, int s)
    {
        // 紙のむら（粗い粒＋ゆるい波）
        float n = Hash(Mathf.Floor(x), Mathf.Floor(y)) * .05f + Mathf.PerlinNoise(x * .04f, y * .04f) * .06f;
        return new Color(1f - n, 1f - n * 1.1f, 1f - n * 1.6f, 1f);
    }

    static Color HalftonePixel(float x, float y, int s)
    {
        // 16px ごとの丸い点（斜め 45 度の並び）
        float cell = 16f;
        float u = (x + y) / 1.4142f, v = (x - y) / 1.4142f;
        float fu = Mathf.Repeat(u, cell) - cell / 2f, fv = Mathf.Repeat(v, cell) - cell / 2f;
        float d = Mathf.Sqrt(fu * fu + fv * fv);
        float a = Mathf.Clamp01((3.6f - d) * 1.5f);
        return new Color(0f, 0f, 0f, a);
    }

    static float RoundRectDist(float x, float y, int s, float radius, float inset)
    {
        float half = s / 2f - inset;
        float dx = Mathf.Abs(x - s / 2f) - (half - radius);
        float dy = Mathf.Abs(y - s / 2f) - (half - radius);
        float outside = new Vector2(Mathf.Max(dx, 0), Mathf.Max(dy, 0)).magnitude;
        return outside + Mathf.Min(Mathf.Max(dx, dy), 0) - radius;   // < 0 が中
    }

    static Color Fill(float d, float edge, Color inner, Color line)
    {
        // d：ふちからの距離（中が負）。edge：黒いふちの太さ
        float outer = Mathf.Clamp01(.5f - d);
        float inLine = Mathf.Clamp01(-d - edge + .5f);
        Color c = Color.Lerp(line, inner, inLine);
        c.a *= outer;
        return c;
    }

    static Color FramePixel(float x, float y, int s) => Fill(RoundRectDist(x, y, s, 2f, 0f), 7f, new Color(1, 1, 1, 0), Color.black);

    static Color BalloonPixel(float x, float y, int s) => Fill(RoundRectDist(x, y, s, 52f, 2f), 4.5f, Color.white, Color.black);

    static Color CaptionPixel(float x, float y, int s) => Fill(RoundRectDist(x, y, s, 2f, 1f), 4f, Color.white, Color.black);

    static Color BubblePixel(float x, float y, int s)
    {
        float d = Vector2.Distance(new Vector2(x, y), new Vector2(s / 2f, s / 2f)) - (s / 2f - 3f);
        return Fill(d, 4f, Color.white, Color.black);
    }

    // しっぽの絵の版（変えたら描き直す）。tail2：12/9 ゆせさん「枠と▽の間に線」→ 吹き出しの上に重ね、上の白い所で枠の下のふちを隠す
    const string TailVersion = "tail2";

    static Color TailPixel(float x, float y, int s)
    {
        // 上の辺が広く、下の先がとがった三角（上の辺はふち無しで吹き出しにつながる）
        float t = y / s;                       // 0 = 下（先）、1 = 上
        float halfW = Mathf.Lerp(1f, s * .42f, t);
        float cx = s * .5f + (1f - t) * s * .18f;   // 少し右へ曲がる
        float d = Mathf.Abs(x - cx) - halfW;
        if (y < 2f) d = Mathf.Max(d, 2f - y);
        Color c = Fill(d, 4f, Color.white, Color.black);
        // つなぎ目は白。しっぽ（42×48、下へ 34 はみ出す）は吹き出しの上に重ねるので、吹き出しの枠の下のふち
        // （吹き出しの下から 1.5〜5.0。Balloon の線 2〜6.5px ÷ 1.3）より上を白で塗り、ふちの線を切る。
        // 64px の絵で 52px より上 = 吹き出しの下から 5.0 より上。左右の線はそこで枠の線につながる
        if (y > s - 12f && c.a > 0f) c = new Color(1, 1, 1, c.a);
        return c;
    }

    static Color ShadePixel(float x, float y, int s)
    {
        float t = y / s;
        float v = Mathf.Lerp(.55f, 1f, t);
        return new Color(v, v, v, 1f);
    }
}
#endif
