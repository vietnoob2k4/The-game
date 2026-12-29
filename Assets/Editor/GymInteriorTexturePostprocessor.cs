#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// Configures fixed Gym interior wall sprites and Yaya patrol sheet under
/// Assets/Resources/GymInterior/ as crisp uncompressed non-NPOT textures.
/// </summary>
public class GymInteriorTexturePostprocessor : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (string.IsNullOrEmpty(assetPath)) return;
        string normalized = assetPath.Replace('\\', '/');
        if (!normalized.StartsWith("Assets/Resources/GymInterior/") || !normalized.EndsWith(".png"))
            return;

        TextureImporter importer = assetImporter as TextureImporter;
        if (importer == null) return;

        importer.textureType = TextureImporterType.Default;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.filterMode = FilterMode.Bilinear;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = 2048;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
    }
}
#endif
