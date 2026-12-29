#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>Caps imported textures at 2K and enables mobile mipmaps/compression.</summary>
public sealed class Depo4TextureImportSettings : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        TextureImporter importer = (TextureImporter)assetImporter;
        importer.maxTextureSize = 2048;
        importer.mipmapEnabled = true;
        importer.textureCompression = TextureImporterCompression.Compressed;
        importer.compressionQuality = 70;
        importer.filterMode = FilterMode.Bilinear;
        importer.anisoLevel = 4;
    }
}
#endif
