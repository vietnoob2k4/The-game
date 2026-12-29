using UnityEditor;
using UnityEngine;

/// <summary>
/// Automatically applies optimal Unity AudioImporter settings whenever audio clips
/// under Assets/Resources/Audio/ are imported:
/// - BGM/     : CompressedInMemory + Vorbis (0.72 quality) + LoadInBackground + ForceToMono
/// - Ambient/ : CompressedInMemory + Vorbis (0.65 quality) + LoadInBackground + ForceToMono
/// - SFX/     : DecompressOnLoad   + PCM/ADPCM (short clips) + ForceToMono (zero decode latency)
/// </summary>
public class GameAudioImportPostprocessor : AssetPostprocessor
{
    private const string AudioBase = "Assets/Resources/Audio/";

    private void OnPreprocessAudio()
    {
        if (string.IsNullOrEmpty(assetPath) || !assetPath.StartsWith(AudioBase))
            return;

        AudioImporter importer = assetImporter as AudioImporter;
        if (importer == null) return;

        bool isBgm = assetPath.StartsWith(AudioBase + "BGM/");
        bool isAmb = assetPath.StartsWith(AudioBase + "Ambient/");
        bool isSfx = assetPath.StartsWith(AudioBase + "SFX/");
        if (!isBgm && !isAmb && !isSfx) return;

        importer.forceToMono = true;
        importer.loadInBackground = isBgm || isAmb;

        AudioImporterSampleSettings settings = importer.defaultSampleSettings;
        settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;

        if (isBgm)
        {
            settings.loadType = AudioClipLoadType.CompressedInMemory;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.72f;
        }
        else if (isAmb)
        {
            settings.loadType = AudioClipLoadType.CompressedInMemory;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.65f;
        }
        else
        {
            bool isVehicleLoop = assetPath.Contains("sfx_loop_");
            settings.loadType = isVehicleLoop ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = isVehicleLoop ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
            settings.quality = 0.75f;
        }

        importer.defaultSampleSettings = settings;
    }
}
