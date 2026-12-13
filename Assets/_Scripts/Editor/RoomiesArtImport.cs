#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// Codex の絵（ArtSource/Story/make_story_art.py が Assets に写した物）の取り込みの設定をそろえる小さな道具（2026/12/04）。
/// 配置ツール（RoomiesSumoBuilder・RoomiesFinishBuilder）が、使う前に呼ぶ。設定が同じなら何もしない。
/// </summary>
internal static class RoomiesArtImport
{
    /// <summary>くり返して貼るテクスチャ（床・岩・縄・看板の地）。無ければ null。</summary>
    internal static Texture2D Surface(string path, int maxSize, bool repeat = true)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return null;
        var wrap = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        if (imp.textureType != TextureImporterType.Default || imp.maxTextureSize != maxSize || imp.wrapMode != wrap
            || !imp.mipmapEnabled || imp.anisoLevel != 8 || imp.textureCompression != TextureImporterCompression.CompressedHQ || !imp.sRGBTexture)
        {
            imp.textureType = TextureImporterType.Default;
            imp.sRGBTexture = true;
            imp.alphaSource = TextureImporterAlphaSource.None;
            imp.maxTextureSize = maxSize;
            imp.wrapMode = wrap;
            imp.mipmapEnabled = true;
            imp.anisoLevel = 8;
            imp.filterMode = FilterMode.Trilinear;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    /// <summary>空の絵（正距円筒）。横はくり返し、縦は端で止める。ミップなし（遠くの空がぼけて継ぎ目が出ないように）。</summary>
    internal static Texture2D Panorama(string path)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return null;
        if (imp.textureType != TextureImporterType.Default || imp.maxTextureSize != 4096 || imp.mipmapEnabled || imp.wrapModeU != TextureWrapMode.Repeat)
        {
            imp.textureType = TextureImporterType.Default;
            imp.sRGBTexture = true;
            imp.alphaSource = TextureImporterAlphaSource.None;
            imp.maxTextureSize = 4096;
            imp.wrapModeU = TextureWrapMode.Repeat;
            imp.wrapModeV = TextureWrapMode.Clamp;
            imp.mipmapEnabled = false;
            imp.filterMode = FilterMode.Bilinear;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
#endif
