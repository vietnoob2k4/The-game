using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Removes all NPC GameObjects from HospitalInteriorRoot, NightclubInteriorRoot,
/// and BikeShopInteriorRoot in SampleScene.unity, keeping map tiles, props, lights, and doors intact.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class RemoveHospitalNightclubBikeShopNPCs
{
    private const string MarkerPath = "Library/RemoveHospitalNightclubBikeShopNPCs_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";

    private static readonly string[] TargetRoots =
    {
        "HospitalInteriorRoot",
        "NightclubInteriorRoot",
        "BikeShopInteriorRoot"
    };

    static RemoveHospitalNightclubBikeShopNPCs()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunRemoval(silent: true);
        };
    }

    [MenuItem("Tools/Remove NPCs from Hospital, Nightclub & BikeShop")]
    public static void MenuRunRemoval() => RunRemoval(silent: false);

    public static void RunRemoval(bool silent = false)
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        int removedCount = 0;
        List<string> removedNames = new List<string>();

        for (int r = 0; r < TargetRoots.Length; r++)
        {
            GameObject root = FindByNameInScene(TargetRoots[r]);
            if (root == null) continue;

            List<GameObject> toRemove = new List<GameObject>();
            MonoBehaviour[] behaviours = root.GetComponentsInChildren<MonoBehaviour>(true);
            for (int i = 0; i < behaviours.Length; i++)
            {
                MonoBehaviour b = behaviours[i];
                if (b == null) continue;
                GameObject go = b.gameObject;
                if (go == root || toRemove.Contains(go)) continue;

                string typeName = b.GetType().Name;
                bool isNpc =
                    b is HospitalDoctorNPC25D ||
                    b is NightclubNPC25D ||
                    b is BikeMechanicNPC25D ||
                    b is NeighborNPC25D ||
                    b is ShopNPC25D ||
                    b is GoldShopNPC25D ||
                    b is BlacksmithNPC25D ||
                    b is FarmerNPC25D ||
                    b is CompanionNPC25D ||
                    b is FollowNPC25D ||
                    b is GymPatrolNPC25D ||
                    b is CaveExpMerchantNPC25D ||
                    b is CityGuardCaptainNPC25D ||
                    b is ArenaLeaderRebeccaNPC25D ||
                    typeName.Contains("NPC") ||
                    typeName.Contains("Villager") ||
                    typeName.Contains("Merchant") ||
                    typeName.Contains("Guard");

                if (isNpc)
                {
                    toRemove.Add(go);
                }
            }

            for (int i = 0; i < toRemove.Count; i++)
            {
                GameObject go = toRemove[i];
                if (go == null) continue;
                removedNames.Add($"{TargetRoots[r]}/{go.name}");
                Object.DestroyImmediate(go);
                removedCount++;
            }
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log($"[RemoveHospitalNightclubBikeShopNPCs] Removed {removedCount} NPC(s): {string.Join(", ", removedNames)}");
    }

    private static GameObject FindByNameInScene(string objName)
    {
        Scene scene = SceneManager.GetActiveScene();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == objName) return root;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == objName) return t.gameObject;
            }
        }
        return null;
    }
}
