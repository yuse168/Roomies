#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UiImage = UnityEngine.UI.Image;

/// <summary>
/// 「今日の収支」と「朝の切り替え」の画面を組み立てる道具（エディタ専用。実行中は使わない）。
/// HUD と同じ見た目の言葉（濃い面・白く透けたふち・大きな角丸・M PLUS Black）で、
/// 画像はすべて保存してある絵（`Assets/_Art/UI/Pc`・`Assets/_Art/UI/Day`・スロットの光の絵）を使う。
/// 実行時に作った絵はシーンに保存できないため。
/// </summary>
internal sealed class DayScreenKit
{
    public const string DayArtDir = "Assets/_Art/UI/Day";

    public readonly Sprite roundL, roundS, circle, circleRing, vignette, glow, sparkle, sunburst, nightSky, dawnSky, sunDisc;
    public readonly TMP_FontAsset font;

    public struct Part
    {
        public RectTransform rect;
        public UiImage image;
        public UiImage edge;

        public Part Stretch()
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return this;
        }

        public Part At(Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = position; rect.sizeDelta = size;
            return this;
        }

        /// <summary>9 スライスの絵の角の丸みを、画面のピクセルで決める。</summary>
        public Part Radius(float radius)
        {
            if (image == null || image.sprite == null) return this;
            image.type = UiImage.Type.Sliced;
            float border = Mathf.Max(1f, image.sprite.border.x);
            image.pixelsPerUnitMultiplier = Mathf.Clamp(border / Mathf.Max(2f, radius), .05f, 20f);
            return this;
        }
    }

    public DayScreenKit()
    {
        roundL = Load("Assets/_Art/UI/Pc/pc_round_l.png");
        roundS = Load("Assets/_Art/UI/Pc/pc_round_s.png");
        circle = Load("Assets/_Art/UI/Pc/pc_circle.png");
        vignette = Load("Assets/_Art/Sumo/sumo_vignette.png");
        glow = Load("Assets/_Art/Casino/Slot/fx_glow.png");
        sparkle = Load("Assets/_Art/Casino/Slot/fx_sparkle.png");
        sunburst = Load("Assets/_Art/Casino/Slot/fx_sunburst.png");
        circleRing = Load(DayArtDir + "/day_ring.png", new Vector4(31, 31, 31, 31));
        nightSky = Load(DayArtDir + "/day_night_sky.png");
        dawnSky = Load(DayArtDir + "/day_dawn_sky.png");
        sunDisc = Load(DayArtDir + "/day_sun.png");
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/TextMesh Pro/Resources/Fonts & Materials/MPLUSU-Black SDF.asset");
        if (font == null) Debug.LogWarning("[UI] MPLUSU-Black SDF が見つかりません。TMP の既定のフォントで置きます。");
    }

    /// <summary>絵を読む。UI 用の設定になっていなければ直す（`Assets/_Art/UI/Day` の絵は ArtSource/Day/make_day_art.py が作る）。</summary>
    private static Sprite Load(string path, Vector4? border = null)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            Debug.LogWarning($"[UI] 絵が見つかりません: {path}");
            return null;
        }
        bool dirty = false;
        if (importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = TextureWrapMode.Clamp;
            dirty = true;
        }
        if (border.HasValue && importer.spriteBorder != border.Value)
        {
            importer.spriteBorder = border.Value;
            dirty = true;
        }
        if (dirty) importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    public GameObject Canvas(Transform parent, string name, int sortingOrder)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var canvas = go.AddComponent<UnityEngine.Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;
        var group = go.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;
        return go;
    }

    public Part Image(Transform parent, string name, Sprite sprite, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(UiImage));
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<UiImage>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return new Part { rect = (RectTransform)go.transform, image = image };
    }

    /// <summary>HUD と同じ面：外側がふち（edge）、内側に一回り小さい面（Fill）。</summary>
    public Part Panel(Transform parent, string name, Vector2 size, float radius, float edgeWidth, Color edgeColor, Color fillColor)
    {
        var outer = Image(parent, name, roundL, edgeColor).At(Vector2.zero, size).Radius(radius);
        var fill = Image(outer.rect, "Fill", roundL, fillColor).Stretch().Radius(Mathf.Max(4f, radius - edgeWidth));
        fill.rect.offsetMin = new Vector2(edgeWidth, edgeWidth);
        fill.rect.offsetMax = new Vector2(-edgeWidth, -edgeWidth);
        return new Part { rect = outer.rect, image = fill.image, edge = outer.image };
    }

    public TextMeshProUGUI Text(Transform parent, string name, string text, float size, Color color, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var label = go.AddComponent<TextMeshProUGUI>();
        if (font != null) label.font = font;
        label.text = text;
        label.fontSize = size;
        label.fontStyle = FontStyles.Normal;   // Black は元から太い
        label.color = color;
        label.alignment = align;
        label.enableAutoSizing = true;
        label.fontSizeMin = Mathf.Round(size * .55f);
        label.fontSizeMax = size;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;
        return label;
    }

    public void Place(RectTransform rt, Vector2 position, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(.5f, .5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }
}
#endif
