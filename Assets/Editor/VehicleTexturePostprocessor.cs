#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// Automatically configures car sprite PNGs under Assets/Resources/Vehicles/ as crisp
/// non-NPOT-scaled Single Sprites with tire-centered pivot (0.5, 0.22) and 100 PPU.
/// </summary>
public class VehicleTexturePostprocessor : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (string.IsNullOrEmpty(assetPath)) return;
        string normalized = assetPath.Replace('\\', '/');
        if (!normalized.StartsWith("Assets/Resources/Vehicles/") || !normalized.EndsWith(".png"))
            return;

        TextureImporter importer = assetImporter as TextureImporter;
        if (importer == null) return;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsToUnits = 100f;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        bool isScooter = normalized.Contains("/scooter_");
        bool isRider = normalized.Contains("/Rider_");
        importer.filterMode = isScooter ? FilterMode.Bilinear : FilterMode.Point;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.textureCompression = TextureImporterCompression.Uncompressed;

        TextureImporterSettings settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.Custom;
        settings.spritePivot = isRider
            ? new Vector2(0.5f, 0.14f)
            : (isScooter ? new Vector2(0.5f, 0.18f) : new Vector2(0.5f, 0.22f));
        importer.SetTextureSettings(settings);
    }
}
#endif
