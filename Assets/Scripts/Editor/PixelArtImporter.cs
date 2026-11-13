using UnityEditor;
using UnityEngine;

namespace LuckyNumber.EditorTools
{
    /// <summary>
    /// Toute image déposée dans Assets/Art est importée avec les bons réglages pour le pixel art :
    /// Sprite, filtre Point (net, pas flou), sans compression, sans mipmaps, 100 pixels par unité.
    /// Ne s'applique qu'au premier import : tes réglages manuels ensuite sont conservés.
    /// </summary>
    public class PixelArtImporter : AssetPostprocessor
    {
        const string ArtFolder = "Assets/Art/";

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtFolder)) return;

            var importer = (TextureImporter)assetImporter;
            if (!importer.importSettingsMissing) return;
            Apply(importer);
        }

        static void Apply(TextureImporter importer)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
        }
    }
}
