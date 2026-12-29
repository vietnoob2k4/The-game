#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// Configures slime sprite sheets under Assets/Resources/FantasiaGrandPlains/
/// as crisp uncompressed non-NPOT textures so runtime 8x4 slicing stays razor sharp
/// in both Unity Editor and Android APK builds.
/// </summary>
public class SlimeTexturePostprocessor : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (string.IsNullOrEmpty(assetPath)) return;
        string normalized = assetPath.Replace('\\', '/');
        if (!normalized.StartsWith("Assets/Resources/FantasiaGrandPlains/") || !normalized.EndsWith(".png"))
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
