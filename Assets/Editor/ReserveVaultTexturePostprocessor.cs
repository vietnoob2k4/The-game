#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// Configures extra Vault character sprite sheets under Assets/Resources/FantasiaReserveVault/
/// as crisp uncompressed non-NPOT textures so runtime 8x4 slicing stays sharp
/// in both Unity Editor and Android APK builds.
/// </summary>
public class ReserveVaultTexturePostprocessor : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (string.IsNullOrEmpty(assetPath)) return;
        string normalized = assetPath.Replace('\\', '/');
        if (!normalized.StartsWith("Assets/Resources/FantasiaReserveVault/") || !normalized.EndsWith(".png"))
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
