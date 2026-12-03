using UnityEditor;
using UnityEngine;

namespace Shop.Editor
{
    /// <summary>
    /// Imports the exported art as it was drawn: no filtering, no mipmaps, no compression, no resizing.
    /// Walk masks and height maps stay readable, so WalkMap and Relief can read their pixels, and so do the fish, which
    /// FishArt recolours for each morph, and Satria's and Arlo's sheets, which the fishing view draws pixel by pixel.
    /// </summary>
    sealed class PixelArtImport : AssetPostprocessor
    {
        static readonly string[] Readable = { "Assets/Resources/Art/fish/", "Assets/Resources/Art/chars/courier.png", "Assets/Resources/Art/chars/arlo.png" };

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Resources/Art/")) return;
            var t = (TextureImporter)assetImporter;
            t.textureType = TextureImporterType.Default;
            t.npotScale = TextureImporterNPOTScale.None;
            t.mipmapEnabled = false;
            t.filterMode = FilterMode.Point;
            t.wrapMode = TextureWrapMode.Clamp;
            t.textureCompression = TextureImporterCompression.Uncompressed;
            t.alphaIsTransparency = true;
            t.maxTextureSize = 8192;
            t.isReadable = assetPath.EndsWith("/walk.png") || assetPath.EndsWith("/height.png") || System.Array.Exists(Readable, assetPath.StartsWith);
        }
    }
}
