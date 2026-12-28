using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Non-destructively sets the protagonist's starting real-world currency (money, VNĐ)
/// to 5,000,000 in SampleScene.unity without affecting Fantasia Gold (G).
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetStartingMoney5M
{
    private const string MarkerPath = "Library/SetStartingMoney5M_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const int StartingMoneyVnd = 5000000;

    static SetStartingMoney5M()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            ApplyStartingMoney(silent: true);
        };
    }

    [MenuItem("Tools/Set Starting Money (5,000,000 VNĐ)")]
    public static void MenuApply() => ApplyStartingMoney(silent: false);

    private static void ApplyStartingMoney(bool silent)
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        PlayerInventoryStatus25D inv = Object.FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        if (inv == null)
        {
            if (!silent) Debug.LogError("[SetStartingMoney5M] Could not find PlayerInventoryStatus25D in scene.");
            return;
        }

        SerializedObject so = new SerializedObject(inv);
        so.FindProperty("money").intValue = StartingMoneyVnd;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log($"[SetStartingMoney5M] Updated starting real-world money (VNĐ) to {StartingMoneyVnd:N0} in {TargetScenePath}.");
    }
}
