#if UNITY_EDITOR
using System.IO;
using UnityEditor;
#if UNITY_ANDROID
using UnityEditor.Android;
#endif
using UnityEditor.Build;
using UnityEngine;

/// <summary>
/// Configures Concept 4 (Rune Frame &amp; Runic Notches) as the game icon across:
/// - Default icon (Desktop / Editor / fallback)
/// - Android Legacy, Round, and Adaptive icons (foreground scaled cleanly into safe zone)
/// Runs once automatically on compile via InitializeOnLoad and can be re-run via Tools menu.
/// </summary>
[InitializeOnLoad]
public static class SetupGameIcon
{
    private const string MarkerPath = "Library/SetupGameIcon_Concept4_v2.done";
    private const string MainIconPath = "Assets/Sprites/UI/AppIcon_Fantasia.png";
    private const string AdaptiveBgPath = "Assets/Sprites/UI/AppIcon_Fantasia_BG.png";
    private const string AdaptiveFgPath = "Assets/Sprites/UI/AppIcon_Fantasia_FG.png";

    static SetupGameIcon()
    {
        if (File.Exists(MarkerPath)) return;
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (Apply(silent: true))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath) ?? "Library");
                File.WriteAllText(MarkerPath, "done");
            }
        };
    }

    [MenuItem("Tools/Apply Game Icon (Concept 4)")]
    public static void ApplyMenu()
    {
        Apply(silent: false);
    }

    public static bool Apply(bool silent)
    {
        ConfigureTexture(MainIconPath, hasAlpha: false);
        ConfigureTexture(AdaptiveBgPath, hasAlpha: false);
        ConfigureTexture(AdaptiveFgPath, hasAlpha: true);

        Texture2D mainIcon = AssetDatabase.LoadAssetAtPath<Texture2D>(MainIconPath);
        Texture2D bgIcon = AssetDatabase.LoadAssetAtPath<Texture2D>(AdaptiveBgPath);
        Texture2D fgIcon = AssetDatabase.LoadAssetAtPath<Texture2D>(AdaptiveFgPath);

        if (mainIcon == null)
        {
            if (!silent) Debug.LogError($"[SetupGameIcon] Missing icon texture: {MainIconPath}");
            return false;
        }

        // 1. Default icon (Standalone / fallback across platforms)
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { mainIcon }, IconKind.Any);

        // 2. Android icons (Adaptive — guarded by UNITY_ANDROID so Windows/iOS builds compile cleanly;
        //    Round & Legacy were removed/obsoleted in Unity 6000.7+; Adaptive requires 3 layers)
#if UNITY_ANDROID
        if (bgIcon != null && fgIcon != null)
        {
            PlatformIcon[] adaptive = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Adaptive);
            if (adaptive != null && adaptive.Length > 0)
            {
                for (int i = 0; i < adaptive.Length; i++)
                {
                    int maxLayers = adaptive[i].maxLayerCount;
                    if (maxLayers == 3)
                        adaptive[i].SetTextures(bgIcon, fgIcon, null);
                    else if (maxLayers > 3)
                    {
                        var texs = new Texture2D[maxLayers];
                        texs[0] = bgIcon;
                        texs[1] = fgIcon;
                        adaptive[i].SetTextures(texs);
                    }
                    else
                        adaptive[i].SetTextures(bgIcon, fgIcon);
                }
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Adaptive, adaptive);
            }
        }
#endif

        AssetDatabase.SaveAssets();
        Debug.Log("[SetupGameIcon] Applied Concept 4 (Rune Frame & Runic Notches) as game icon (Default + Android Adaptive).");
        return true;
    }

    private static void ConfigureTexture(string assetPath, bool hasAlpha)
    {
        if (!File.Exists(assetPath)) return;
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null) return;

        bool changed = false;
        if (importer.textureType != TextureImporterType.Default) { importer.textureType = TextureImporterType.Default; changed = true; }
        // CRITICAL for Unity 6000.7 headless/CI icon export (IconUtility.ExportTextureToImageFile requires CPU-readable uncompressed pixels!)
        if (!importer.isReadable) { importer.isReadable = true; changed = true; }
        if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }
        if (importer.npotScale != TextureImporterNPOTScale.None) { importer.npotScale = TextureImporterNPOTScale.None; changed = true; }
        if (importer.maxTextureSize < 2048) { importer.maxTextureSize = 2048; changed = true; }
        if (importer.alphaIsTransparency != hasAlpha) { importer.alphaIsTransparency = hasAlpha; changed = true; }
        if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }

        // Ensure Android & Standalone overrides don't re-enable compression (keeps CPU export readable)
        string[] platforms = { "DefaultTexturePlatform", "Standalone", "Android", "iPhone" };
        for (int i = 0; i < platforms.Length; i++)
        {
            TextureImporterPlatformSettings ps = importer.GetPlatformTextureSettings(platforms[i]);
            if (ps != null && ps.textureCompression != TextureImporterCompression.Uncompressed)
            {
                ps.textureCompression = TextureImporterCompression.Uncompressed;
                ps.maxTextureSize = 2048;
                importer.SetPlatformTextureSettings(ps);
                changed = true;
            }
        }

        if (changed)
        {
            importer.SaveAndReimport();
        }
    }
}
#endif
