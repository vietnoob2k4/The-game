#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// Ensures every texture under Assets/Resources/FantasiaCentaur/ keeps its exact
/// non-NPOT dimensions (never rescaled from 95x65 -> 128x64 or 1344x756 -> 1024x1024!),
/// disables mipmaps, enables alphaIsTransparency, and sets Point filtering for crisp
/// pixel-art tiles/buildings while keeping character sprite sheets Bilinear & sharp.
/// </summary>
public class CentaurTexturePostprocessor : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (string.IsNullOrEmpty(assetPath)) return;
        string normalized = assetPath.Replace('\\', '/');
        if (!normalized.StartsWith("Assets/Resources/FantasiaCentaur/") || !normalized.EndsWith(".png"))
            return;

        TextureImporter importer = assetImporter as TextureImporter;
        if (importer == null) return;

        bool isCharacterSheet = normalized.Contains("/Residents/") || normalized.Contains("Sheet.png");
        importer.textureType = TextureImporterType.Default;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.filterMode = isCharacterSheet ? FilterMode.Bilinear : FilterMode.Point;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = 2048;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
    }
}
#endif
