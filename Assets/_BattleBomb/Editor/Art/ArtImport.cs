using UnityEditor;
using UnityEngine;

namespace BattleBomb.Editor.Art
{
    /// <summary>
    /// How a big drawing is stored. Unity compresses a picture that has smaller copies of itself only when its sides are powers of
    /// two, and says nothing when it does not. So one that would at least halve is stretched to that; its card gives it its shape
    /// back. Rooms are left alone: they are drawn at their full size or more, where a stretch can be seen.
    /// </summary>
    internal sealed class ArtImport : AssetPostprocessor
    {
        private const string Art = "Assets/_BattleBomb/Art/";
        private const string Rooms = Art + "environments/";
        private const string Strips = "Assets/_BattleBomb/Data/Materials/Effects/";
        private const int Big = 512 * 512;

        /// <summary>A head is drawn at most half this wide, on the title at 4K, and there are two dozen of them.</summary>
        private const int HeadSize = 1024;

        public override uint GetVersion() => 1;

        private void OnPreprocessTexture()
        {
            var importer = (TextureImporter)assetImporter;
            if ((!assetPath.StartsWith(Art) && !assetPath.StartsWith(Strips)) || assetPath.StartsWith(Rooms)
                || importer.textureType != TextureImporterType.Default || !importer.mipmapEnabled || !importer.sRGBTexture
                || importer.GetDefaultPlatformTextureSettings().format != TextureImporterFormat.Automatic)
            {
                return;
            }

            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            int most = assetPath.Contains("-head-") ? HeadSize : 2048;
            int stretched = Mathf.Min(most, Mathf.NextPowerOfTwo(width)) * Mathf.Min(most, Mathf.NextPowerOfTwo(height));
            if (width * height <= Big || stretched * 2 > width * height * 4 || (Mathf.IsPowerOfTwo(width) && Mathf.IsPowerOfTwo(height)))
            {
                return;
            }

            importer.npotScale = TextureImporterNPOTScale.ToLarger;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.maxTextureSize = most;
        }

        /// <summary>The size it was drawn at, which gives a card its shape.</summary>
        internal static Vector2Int DrawnSize(Texture texture)
        {
            ((TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture))).GetSourceTextureWidthAndHeight(out int width, out int height);
            return new Vector2Int(width, height);
        }
    }
}
