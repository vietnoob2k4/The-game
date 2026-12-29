using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Shrinks Assets/Scenes/SampleScene.unity from ~246 MB down to ~10-15 MB by stripping
/// the 15 giant procedurally-generated Fantasia map containers (~96,263 GameObjects)
/// while rescuing externally-placed gates/lanterns/braziers/crystals into a permanent
/// PreservedLandmarks child folder on each map root.
/// Each Fantasia*Map25D component lazily rebuilds its Generated* container on Awake()
/// at runtime when the player enters that zone.
/// </summary>
public static class OptimizeSceneForGitLfs
{
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string PreservedFolderName = "PreservedLandmarks";

    private sealed class MapSpec
    {
        public string rootName;
        public string generatedName;
        public Type componentType;
        public string buildMethodName;
        public string[] rescueNames;
    }

    private static MapSpec[] GetSpecs() => new[]
    {
        new MapSpec
        {
            rootName = "FantasiaForestRoot",
            generatedName = "GeneratedForest",
            componentType = typeof(FantasiaForestMap25D),
            buildMethodName = "BuildForest",
            rescueNames = new[]
            {
                "Forest_To_Japan_Torii", "Forest_Japan_Lantern_L", "Forest_Japan_Lantern_R",
                "Forest_To_Skeleton_Gate", "Skeleton_Gate_Brazier_L", "Skeleton_Gate_Brazier_R",
                "Forest_To_Ice_Gate", "Ice_Gate_Lantern_L", "Ice_Gate_Lantern_R",
                "Field_To_City_Gate"
            }
        },
        new MapSpec
        {
            rootName = "FantasiaNinjaRoot",
            generatedName = "GeneratedNinjaVillage",
            componentType = typeof(FantasiaNinjaVillageMap25D),
            buildMethodName = "BuildVillage",
            rescueNames = Array.Empty<string>()
        },
        new MapSpec
        {
            rootName = "FantasiaChinaRoot",
            generatedName = "GeneratedChina",
            componentType = typeof(FantasiaChinaMap25D),
            buildMethodName = "BuildChinaMap",
            rescueNames = Array.Empty<string>()
        },
        new MapSpec
        {
            rootName = "FantasiaSkeletonRealmRoot",
            generatedName = "GeneratedSkeletonRealm",
            componentType = typeof(FantasiaSkeletonRealmMap25D),
            buildMethodName = "BuildRealm",
            rescueNames = Array.Empty<string>()
        },
        new MapSpec
        {
            rootName = "FantasiaIceForestRoot",
            generatedName = "GeneratedIceForest",
            componentType = typeof(FantasiaIceForestMap25D),
            buildMethodName = "BuildIceForest",
            rescueNames = new[] { "IceForest_To_IceCity_Gate", "IceCity_Gate_Crystal_L", "IceCity_Gate_Crystal_R", "IceCity_Gate_Lantern_L", "IceCity_Gate_Lantern_R" }
        },
        new MapSpec
        {
            rootName = "FantasiaReserveVaultRoot",
            generatedName = "GeneratedReserveVault",
            componentType = typeof(FantasiaReserveVaultMap25D),
            buildMethodName = "BuildVault",
            rescueNames = Array.Empty<string>()
        },
        new MapSpec
        {
            rootName = "FantasiaDesertRoot",
            generatedName = "GeneratedDesert",
            componentType = typeof(FantasiaDesertMap25D),
            buildMethodName = "BuildDesert",
            rescueNames = Array.Empty<string>()
        },
        new MapSpec
        {
            rootName = "FantasiaIceCityRoot",
            generatedName = "GeneratedIceCity",
            componentType = typeof(FantasiaIceCityMap25D),
            buildMethodName = "BuildIceCity",
            rescueNames = new[] { "IceCity_To_Beach_Gate", "Beach_Gate_Lantern_L", "Beach_Gate_Lantern_R" }
        },
        new MapSpec
        {
            rootName = "FantasiaBeachRoot",
            generatedName = "GeneratedBeach",
            componentType = typeof(FantasiaBeachMap25D),
            buildMethodName = "BuildBeach",
            rescueNames = new[] { "Beach_To_China_Gate", "China_Gate_Lantern_L", "China_Gate_Lantern_R" }
        },
        new MapSpec
        {
            rootName = "FantasiaCaveRoot",
            generatedName = "GeneratedCave",
            componentType = typeof(FantasiaCaveMap25D),
            buildMethodName = "BuildCave",
            rescueNames = Array.Empty<string>()
        },
        new MapSpec
        {
            rootName = "FantasiaDemonRealmRoot",
            generatedName = "GeneratedDemonRealm",
            componentType = typeof(FantasiaDemonRealmMap25D),
            buildMethodName = "BuildDemonRealm",
            rescueNames = Array.Empty<string>()
        },
        new MapSpec
        {
            rootName = "FantasiaJapanRoot",
            generatedName = "GeneratedJapan",
            componentType = typeof(FantasiaJapanMap25D),
            buildMethodName = "BuildJapanMap",
            rescueNames = new[] { "Japan_To_Miko_Gate", "Japan_To_Ninja_Gate" }
        },
        new MapSpec
        {
            rootName = "FantasiaMikoShrineRoot",
            generatedName = "GeneratedMikoShrine",
            componentType = typeof(FantasiaMikoShrineMap25D),
            buildMethodName = "BuildShrine",
            rescueNames = Array.Empty<string>()
        },
        new MapSpec
        {
            rootName = "FantasiaArenaRoot",
            generatedName = "GeneratedArena",
            componentType = typeof(FantasiaArenaMap25D),
            buildMethodName = "BuildArena",
            rescueNames = new[] { "Desert_Gate_Brazier_L", "Desert_Gate_Brazier_R" }
        },
        new MapSpec
        {
            rootName = "FantasiaCityRoot",
            generatedName = "GeneratedCity",
            componentType = typeof(FantasiaCityMap25D),
            buildMethodName = "BuildCity",
            rescueNames = new[] { "City_To_Arena_Gate" }
        },
    };

    [MenuItem("Tools/LFS Optimization/Strip Generated Maps (Shrink SampleScene)")]
    public static void StripMenu()
    {
        if (!EditorUtility.DisplayDialog(
            "Strip Generated Maps for Git LFS",
            "This will rescue all externally-placed gates/lanterns/braziers/crystals into PreservedLandmarks/ and remove the 15 procedural Generated* map containers from SampleScene.unity.\n\nEach map will automatically rebuild itself lazily at runtime on Awake().\n\nContinue?",
            "Strip & Save", "Cancel"))
        {
            return;
        }
        StripGeneratedMaps();
    }

    public static void StripFromCommandLine()
    {
        try
        {
            bool ok = StripGeneratedMaps();
            if (!ok) EditorApplication.Exit(1);
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
            EditorApplication.Exit(1);
        }
    }

    public static bool StripGeneratedMaps()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != TargetScenePath)
        {
            scene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        long beforeBytes = File.Exists(TargetScenePath) ? new FileInfo(TargetScenePath).Length : 0;
        int strippedMaps = 0;
        int strippedObjects = 0;
        int rescuedCount = 0;

        foreach (MapSpec spec in GetSpecs())
        {
            GameObject root = FindRoot(scene, spec.rootName);
            if (root == null)
            {
                Debug.LogWarning($"[OptimizeSceneForGitLfs] Root not found: {spec.rootName}");
                continue;
            }

            Component mapComp = root.GetComponent(spec.componentType);
            if (mapComp == null)
            {
                Debug.LogWarning($"[OptimizeSceneForGitLfs] Missing {spec.componentType.Name} on {spec.rootName}; skipping.");
                continue;
            }

            Transform generated = root.transform.Find(spec.generatedName);
            if (generated == null)
            {
                Debug.Log($"[OptimizeSceneForGitLfs] Already stripped: {spec.rootName}/{spec.generatedName}");
                continue;
            }

            // Rescue externally-placed gates/lanterns/braziers/crystals (and any non-procedural MonoBehaviours)
            HashSet<string> rescueSet = new HashSet<string>(spec.rescueNames);
            Transform preserved = root.transform.Find(PreservedFolderName);

            List<Transform> toRescue = new List<Transform>();
            foreach (Transform t in generated.GetComponentsInChildren<Transform>(true))
            {
                if (t == generated) continue;
                bool namedLandmark = rescueSet.Contains(t.name);
                bool hasUnexpectedMb = false;
                if (!namedLandmark)
                {
                    foreach (MonoBehaviour mb in t.GetComponents<MonoBehaviour>())
                    {
                        if (mb == null) continue;
                        string tn = mb.GetType().Name;
                        if (tn != "WheatSway25D" && tn != "WindmillSpin25D")
                        {
                            hasUnexpectedMb = true;
                            break;
                        }
                    }
                }
                if (namedLandmark || hasUnexpectedMb)
                {
                    toRescue.Add(t);
                }
            }

            foreach (Transform t in toRescue)
            {
                if (t == null || t == generated) continue;
                if (preserved == null)
                {
                    GameObject pgo = new GameObject(PreservedFolderName);
                    pgo.transform.SetParent(root.transform, false);
                    preserved = pgo.transform;
                }
                if (preserved.Find(t.name) != null) continue;

                t.SetParent(preserved, worldPositionStays: true);
                Vector3 lp = t.localPosition;
                if (Mathf.Abs(lp.z) < 0.001f) lp.z = 0f;
                t.localPosition = lp;
                rescuedCount++;
                Debug.Log($"[OptimizeSceneForGitLfs] Rescued {spec.rootName}/{PreservedFolderName}/{t.name}");
            }

            int count = generated.GetComponentsInChildren<Transform>(true).Length;
            UnityEngine.Object.DestroyImmediate(generated.gameObject);
            strippedMaps++;
            strippedObjects += count;
            Debug.Log($"[OptimizeSceneForGitLfs] Stripped {spec.rootName}/{spec.generatedName} ({count:N0} objects)");
        }

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene);
        if (!saved)
        {
            Debug.LogError("[OptimizeSceneForGitLfs] Failed to save SampleScene.unity!");
            return false;
        }

        long afterBytes = File.Exists(TargetScenePath) ? new FileInfo(TargetScenePath).Length : 0;
        double beforeMb = beforeBytes / (1024.0 * 1024.0);
        double afterMb = afterBytes / (1024.0 * 1024.0);
        Debug.Log($"[OptimizeSceneForGitLfs] DONE! Stripped {strippedMaps} maps ({strippedObjects:N0} objects), rescued {rescuedCount} landmarks. SampleScene.unity: {beforeMb:F2} MB -> {afterMb:F2} MB");
        return true;
    }

    [MenuItem("Tools/LFS Optimization/Restore Generated Maps (Preview in Editor)")]
    public static void RestoreMenu()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != TargetScenePath)
        {
            scene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        int restored = 0;
        foreach (MapSpec spec in GetSpecs())
        {
            GameObject root = FindRoot(scene, spec.rootName);
            if (root == null) continue;
            Component comp = root.GetComponent(spec.componentType);
            if (comp == null) continue;
            if (root.transform.Find(spec.generatedName) != null) continue;

            MethodInfo mi = spec.componentType.GetMethod(spec.buildMethodName, BindingFlags.Public | BindingFlags.Instance);
            if (mi != null)
            {
                mi.Invoke(comp, null);
                restored++;
                Debug.Log($"[OptimizeSceneForGitLfs] Restored preview for {spec.rootName}/{spec.generatedName}");
            }
        }
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"[OptimizeSceneForGitLfs] Restored {restored} map preview(s). Remember NOT to save stripped maps back into Git if you want small commits (or run Strip Generated Maps before committing).");
    }

    private static GameObject FindRoot(Scene scene, string objName)
    {
        foreach (GameObject go in scene.GetRootGameObjects())
        {
            if (go.name == objName) return go;
        }
        return null;
    }
}
