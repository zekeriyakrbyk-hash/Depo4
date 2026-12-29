#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>Caps imported textures at 1K and enables mobile mipmaps/compression.</summary>
public sealed class Depo4TextureImportSettings : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        TextureImporter importer = (TextureImporter)assetImporter;
        importer.maxTextureSize = 1024;
        importer.mipmapEnabled = true;
        importer.textureCompression = TextureImporterCompression.Compressed;
        importer.compressionQuality = 50;
        importer.filterMode = FilterMode.Bilinear;
        importer.anisoLevel = 2;
    }
}
#endif
