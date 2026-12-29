using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// One-click and CLI Windows x64 (.exe) builder for Fantasia Chronicles.
/// Uses Mono scripting backend so Linux Docker CI (unityci/editor:*-windows-mono-*)
/// can cross-compile Builds/Windows/FantasiaChronicles.exe cleanly.
/// </summary>
public static class BuildWindowsExe
{
    public const string OutputDir = "Builds/Windows";
    public const string OutputExePath = "Builds/Windows/FantasiaChronicles.exe";
    private const string PrimaryScenePath = "Assets/Scenes/SampleScene.unity";

    [MenuItem("Tools/Build Windows EXE (Release)")]
    public static void BuildReleaseMenu()
    {
        BuildExe(development: false, revealInFinder: true);
    }

    [MenuItem("Tools/Build Windows EXE (Debug)")]
    public static void BuildDebugMenu()
    {
        BuildExe(development: true, revealInFinder: true);
    }

    public static void BuildFromCommandLine()
    {
        bool dev = Environment.GetCommandLineArgs().Contains("-devBuild");
        bool ok = BuildExe(development: dev, revealInFinder: false);
        if (!ok)
        {
            EditorApplication.Exit(1);
        }
    }

    private static bool BuildExe(bool development, bool revealInFinder)
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64)
        {
            bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
            if (!switched)
            {
                Debug.LogError("[BuildWindowsExe] Failed to switch active build target to StandaloneWindows64.");
                return false;
            }
        }

        if (string.IsNullOrEmpty(PlayerSettings.companyName) || PlayerSettings.companyName == "DefaultCompany")
            PlayerSettings.companyName = "Fantasia";
        if (string.IsNullOrEmpty(PlayerSettings.productName) || PlayerSettings.productName == "My project")
            PlayerSettings.productName = "Fantasia Chronicles";

        NamedBuildTarget standaloneTarget = NamedBuildTarget.Standalone;
        PlayerSettings.SetScriptingBackend(standaloneTarget, ScriptingImplementation.Mono2x);
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;

        string[] scenes = EditorBuildSettings.scenes
            .Where(s => s.enabled && File.Exists(s.path))
            .Select(s => s.path)
            .ToArray();
        if (scenes.Length == 0)
        {
            if (!File.Exists(PrimaryScenePath))
            {
                Debug.LogError($"[BuildWindowsExe] Missing scene: {PrimaryScenePath}");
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

        string fullExePath = Path.GetFullPath(OutputExePath);
        BuildPlayerOptions opts = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = OutputExePath,
            target = BuildTarget.StandaloneWindows64,
            options = development
                ? (BuildOptions.Development | BuildOptions.AllowDebugging)
                : BuildOptions.None
        };

        Debug.Log($"[BuildWindowsExe] Starting {(development ? "DEBUG" : "RELEASE")} Windows x64 build -> {fullExePath}");
        BuildReport report = BuildPipeline.BuildPlayer(opts);
        BuildSummary summary = report.summary;

        if (summary.result == BuildResult.Succeeded)
        {
            // Strip *_DoNotShip debug info directories to keep the downloadable zip compact.
            foreach (string subDir in Directory.GetDirectories(fullOutputDir, "*_DoNotShip"))
            {
                try { Directory.Delete(subDir, recursive: true); } catch { }
            }

            double mb = summary.totalSize / (1024.0 * 1024.0);
            Debug.Log($"[BuildWindowsExe] SUCCEEDED! EXE: {fullExePath} ({mb:F1} MB, {summary.totalTime.TotalSeconds:F1}s)");
            if (revealInFinder && File.Exists(fullExePath))
                EditorUtility.RevealInFinder(fullExePath);
            return true;
        }

        Debug.LogError($"[BuildWindowsExe] FAILED: {summary.result} (errors: {summary.totalErrors}, warnings: {summary.totalWarnings})");
        return false;
    }
}
