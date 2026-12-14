using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SlotGame.EditorTools
{
    /// <summary>
    /// Import settings for every texture under Assets/Art and Assets/UI, applied automatically
    /// on import. Settings live in code (and in version control) instead of being hand-set on
    /// each file, so a fresh clone always imports identically.
    /// </summary>
    public sealed class SpriteImportRules : AssetPostprocessor
    {
        private static readonly string[] ManagedFolders = { "Assets/Art/", "Assets/UI/" };

        /// <summary>9-slice borders in source pixels, in Unity's order: left, bottom, right, top.</summary>
        private static readonly Dictionary<string, Vector4> NineSliceBorders = new Dictionary<string, Vector4>
        {
            ["Assets/UI/Sprites/Panel.png"] = new Vector4(72, 86, 72, 72),
            ["Assets/UI/Sprites/DisplayBox.png"] = new Vector4(28, 32, 32, 28),
        };

        private void OnPreprocessTexture()
        {
            if (!IsManaged(assetPath))
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.mipmapEnabled = false; // Screen-space UI is never minified, so mipmaps only waste memory.
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = 2048;

            // Kept lossless: block compression smears the thin lines of the pixel-art cabinet
            // and bands the background gradient. The WebGL build is gzip-compressed anyway.
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            importer.spriteBorder = NineSliceBorders.TryGetValue(assetPath, out Vector4 border) ? border : Vector4.zero;
        }

        private static bool IsManaged(string path)
        {
            foreach (string folder in ManagedFolders)
            {
                if (path.StartsWith(folder))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
