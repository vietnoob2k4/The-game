using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// One-click and CLI Android APK builder for Fantasia Chronicles.
/// Configures landscape orientation, APK output (not AAB), clean app name/package ID,
/// and builds Assets/Scenes/SampleScene.unity to Builds/FantasiaChronicles.apk.
/// </summary>
public static class BuildAndroidApk
{
    public const string OutputApkPath = "Builds/FantasiaChronicles.apk";
    private const string PrimaryScenePath = "Assets/Scenes/SampleScene.unity";

    [MenuItem("Tools/Build Android APK (Release)")]
    public static void BuildReleaseMenu()
    {
        BuildApk(development: false, revealInFinder: true);
    }

    [MenuItem("Tools/Build Android APK (Debug)")]
    public static void BuildDebugMenu()
    {
        BuildApk(development: true, revealInFinder: true);
    }

    /// <summary>
    /// Entry point for headless CLI builds:
    /// Unity.exe -batchmode -quit -projectPath "d:\The-game" -buildTarget Android -executeMethod BuildAndroidApk.BuildFromCommandLine
    /// </summary>
    public static void BuildFromCommandLine()
    {
        bool dev = Environment.GetCommandLineArgs().Contains("-devBuild");
        bool ok = BuildApk(development: dev, revealInFinder: false);
        if (!ok)
        {
            EditorApplication.Exit(1);
        }
    }

    private static bool BuildApk(bool development, bool revealInFinder)
    {
        // 1. Ensure Android build target is active
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            if (!switched)
            {
                Debug.LogError("[BuildAndroidApk] Failed to switch active build target to Android.");
                return false;
            }
        }

        // 2. Apply clean mobile-friendly Player Settings (keeps any custom name/ID already chosen)
        if (string.IsNullOrEmpty(PlayerSettings.companyName) || PlayerSettings.companyName == "DefaultCompany")
        {
            PlayerSettings.companyName = "Fantasia";
        }
        if (string.IsNullOrEmpty(PlayerSettings.productName) || PlayerSettings.productName == "My project")
        {
            PlayerSettings.productName = "Fantasia Chronicles";
        }

        NamedBuildTarget androidTarget = NamedBuildTarget.Android;
        string currentId = PlayerSettings.GetApplicationIdentifier(androidTarget);
        if (string.IsNullOrEmpty(currentId) || currentId.StartsWith("com.DefaultCompany.", StringComparison.OrdinalIgnoreCase))
        {
            PlayerSettings.SetApplicationIdentifier(androidTarget, "com.fantasia.chronicles");
        }

        // Lock orientation to Landscape so the 16:9 title screen & touch controls never flip vertically
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;

        // Output installable APK (not AAB) using default debug keystore
        EditorUserBuildSettings.buildAppBundle = false;
        PlayerSettings.Android.useCustomKeystore = false;

        // Ensure Android scripting & architecture are mobile-ready
        PlayerSettings.SetScriptingBackend(androidTarget, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        if ((int)PlayerSettings.Android.minSdkVersion < 26)
        {
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        }

        // 3. Collect enabled scenes (fallback to SampleScene.unity)
        string[] scenes = EditorBuildSettings.scenes
            .Where(s => s.enabled && File.Exists(s.path))
            .Select(s => s.path)
            .ToArray();
        if (scenes.Length == 0)
        {
            if (!File.Exists(PrimaryScenePath))
            {
                Debug.LogError($"[BuildAndroidApk] Missing scene: {PrimaryScenePath}");
                return false;
            }
            scenes = new[] { PrimaryScenePath };
        }

        // 4. Create output directory
        string fullOutputPath = Path.GetFullPath(OutputApkPath);
        string dir = Path.GetDirectoryName(fullOutputPath);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

        // Save pending assets/settings first and ensure Concept 4 app icon is readable & wired
        SetupGameIcon.Apply(silent: false);
        AssetDatabase.SaveAssets();

        BuildPlayerOptions opts = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = OutputApkPath,
            target = BuildTarget.Android,
            options = development
                ? (BuildOptions.Development | BuildOptions.AllowDebugging)
                : BuildOptions.None
        };

        Debug.Log($"[BuildAndroidApk] Starting {(development ? "DEBUG" : "RELEASE")} APK build -> {fullOutputPath}");
        BuildReport report = BuildPipeline.BuildPlayer(opts);
        BuildSummary summary = report.summary;

        if (summary.result == BuildResult.Succeeded)
        {
            double mb = summary.totalSize / (1024.0 * 1024.0);
            Debug.Log($"[BuildAndroidApk] SUCCEEDED! APK: {fullOutputPath} ({mb:F1} MB, {summary.totalTime.TotalSeconds:F1}s)");
            if (revealInFinder && File.Exists(fullOutputPath))
            {
                EditorUtility.RevealInFinder(fullOutputPath);
            }
            return true;
        }

        Debug.LogError($"[BuildAndroidApk] FAILED: {summary.result} (errors: {summary.totalErrors}, warnings: {summary.totalWarnings})");
        return false;
    }
}
