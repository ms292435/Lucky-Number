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

        /// <summary>Secours : force les réglages pixel art sur toutes les images d'Assets/Art.</summary>
        [MenuItem("Lucky Number/Appliquer les réglages pixel art (Assets/Art)", false, 23)]
        static void ApplyToAll()
        {
            int count = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is not TextureImporter importer) continue;
                Apply(importer);
                importer.SaveAndReimport();
                count++;
            }
            Debug.Log($"[Lucky Number] Réglages pixel art appliqués à {count} image(s).");
        }

        internal static void Apply(TextureImporter importer)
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
