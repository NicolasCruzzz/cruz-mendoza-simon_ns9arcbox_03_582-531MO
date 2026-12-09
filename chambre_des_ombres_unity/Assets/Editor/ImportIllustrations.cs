using UnityEditor;
using UnityEngine;

namespace AtelierOmbres
{
    public sealed class ImportIllustrations : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Resources/Images/", System.StringComparison.Ordinal)) return;

            var settings = (TextureImporter)assetImporter;
            settings.maxTextureSize = 4096;
            settings.npotScale = TextureImporterNPOTScale.None;
            settings.textureCompression = TextureImporterCompression.Uncompressed;
            settings.mipmapEnabled = false;
            settings.wrapMode = TextureWrapMode.Clamp;
            settings.filterMode = FilterMode.Bilinear;
            settings.alphaIsTransparency = true;
        }
    }
}
