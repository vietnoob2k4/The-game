using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// One-click and CLI iOS Xcode project exporter for Fantasia Chronicles.
/// Linux CI exports Builds/iOS; macOS CI compiles it with xcodebuild (unsigned for sideloading)
/// and packages Payload/*.app into Builds/FantasiaChronicles.ipa.
/// </summary>
public static class BuildIosIpa
{
    public const string OutputDir = "Builds/iOS";
    private const string PrimaryScenePath = "Assets/Scenes/SampleScene.unity";

    [MenuItem("Tools/Export iOS Xcode Project (Release)")]
    public static void BuildReleaseMenu()
    {
        ExportXcode(development: false, revealInFinder: true);
    }

    [MenuItem("Tools/Export iOS Xcode Project (Debug)")]
    public static void BuildDebugMenu()
    {
        ExportXcode(development: true, revealInFinder: true);
    }

    public static void BuildFromCommandLine()
    {
        bool dev = Environment.GetCommandLineArgs().Contains("-devBuild");
        bool ok = ExportXcode(development: dev, revealInFinder: false);
        if (!ok)
        {
            EditorApplication.Exit(1);
        }
    }

    private static bool ExportXcode(bool development, bool revealInFinder)
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.iOS)
        {
            bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.iOS, BuildTarget.iOS);
            if (!switched)
            {
                Debug.LogError("[BuildIosIpa] Failed to switch active build target to iOS.");
                return false;
            }
        }

        if (string.IsNullOrEmpty(PlayerSettings.companyName) || PlayerSettings.companyName == "DefaultCompany")
            PlayerSettings.companyName = "Fantasia";
        if (string.IsNullOrEmpty(PlayerSettings.productName) || PlayerSettings.productName == "My project")
            PlayerSettings.productName = "Fantasia Chronicles";

        NamedBuildTarget iosTarget = NamedBuildTarget.iOS;
        string currentId = PlayerSettings.GetApplicationIdentifier(iosTarget);
        if (string.IsNullOrEmpty(currentId) || currentId.StartsWith("com.DefaultCompany.", StringComparison.OrdinalIgnoreCase))
            PlayerSettings.SetApplicationIdentifier(iosTarget, "com.fantasia.chronicles");

        // Lock orientation to Landscape to match Android & 16:9 UI layout
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;

        PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
        PlayerSettings.iOS.targetOSVersionString = "16.0";
        PlayerSettings.iOS.appleEnableAutomaticSigning = false;
        PlayerSettings.SetScriptingBackend(iosTarget, ScriptingImplementation.IL2CPP);

        string[] scenes = EditorBuildSettings.scenes
            .Where(s => s.enabled && File.Exists(s.path))
            .Select(s => s.path)
            .ToArray();
        if (scenes.Length == 0)
        {
            if (!File.Exists(PrimaryScenePath))
            {
                Debug.LogError($"[BuildIosIpa] Missing scene: {PrimaryScenePath}");
                return false;
            }
            scenes = new[] { PrimaryScenePath };
        }

        string fullOutputDir = Path.GetFullPath(OutputDir);
        if (Directory.Exists(fullOutputDir))
            Directory.Delete(fullOutputDir, recursive: true);
        Directory.CreateDirectory(fullOutputDir);

        SetupGameIcon.Apply(silent: true);
        AssetDatabase.SaveAssets();

        BuildPlayerOptions opts = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = OutputDir,
            target = BuildTarget.iOS,
            options = development
                ? (BuildOptions.Development | BuildOptions.AllowDebugging)
                : BuildOptions.None
        };

        Debug.Log($"[BuildIosIpa] Starting {(development ? "DEBUG" : "RELEASE")} iOS Xcode export -> {fullOutputDir}");
        BuildReport report = BuildPipeline.BuildPlayer(opts);
        BuildSummary summary = report.summary;

        if (summary.result == BuildResult.Succeeded)
        {
            double mb = summary.totalSize / (1024.0 * 1024.0);
            Debug.Log($"[BuildIosIpa] SUCCEEDED! Xcode project: {fullOutputDir} ({mb:F1} MB, {summary.totalTime.TotalSeconds:F1}s)");
            if (revealInFinder && Directory.Exists(fullOutputDir))
                EditorUtility.RevealInFinder(fullOutputDir);
            return true;
        }

        Debug.LogError($"[BuildIosIpa] FAILED: {summary.result} (errors: {summary.totalErrors}, warnings: {summary.totalWarnings})");
        return false;
    }
}
