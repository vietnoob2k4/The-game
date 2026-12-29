#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Non-destructively removes TP_City_Street from StreetRoot (Khu phố chính / Phố Chung Cư)
/// and strips its waypoint entry from all other TeleportPillar25D objects in the open scene.
/// </summary>
public static class RemoveStreetTeleportPillar
{
    private const string TargetId = "TP_City_Street";

    [MenuItem("Tools/Remove Street Teleport Pillar (TP_City_Street)")]
    public static void Remove()
    {
        bool dirty = false;
        int removedObjects = 0;
        int strippedEntries = 0;

        // 1. Delete TP_City_Street GameObject(s) under StreetRoot (or anywhere in active scene)
        var scene = EditorSceneManager.GetActiveScene();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == TargetId)
            {
                Undo.DestroyObjectImmediate(root);
                removedObjects++;
                dirty = true;
                continue;
            }
            Transform[] children = root.GetComponentsInChildren<Transform>(true);
            for (int i = children.Length - 1; i >= 0; i--)
            {
                if (children[i] != null && children[i].name == TargetId)
                {
                    Undo.DestroyObjectImmediate(children[i].gameObject);
                    removedObjects++;
                    dirty = true;
                }
            }
        }

        // 2. Strip TP_City_Street from all remaining TeleportPillar25D serialized waypoint lists
        TeleportPillar25D[] pillars = Object.FindObjectsByType<TeleportPillar25D>(FindObjectsInactive.Include);
        for (int i = 0; i < pillars.Length; i++)
        {
            if (pillars[i] == null) continue;
            SerializedObject so = new SerializedObject(pillars[i]);
            SerializedProperty arr = so.FindProperty("allWaypoints");
            if (arr == null || !arr.isArray) continue;
            bool changed = false;
            for (int j = arr.arraySize - 1; j >= 0; j--)
            {
                SerializedProperty idProp = arr.GetArrayElementAtIndex(j).FindPropertyRelative("id");
                if (idProp != null && idProp.stringValue == TargetId)
                {
                    arr.DeleteArrayElementAtIndex(j);
                    strippedEntries++;
                    changed = true;
                }
            }
            if (changed)
            {
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(pillars[i]);
                dirty = true;
            }
        }

        if (dirty)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"[RemoveStreetTeleportPillar] Đã gỡ {removedObjects} trụ {TargetId} và xóa {strippedEntries} mục waypoint cũ. Nhớ Ctrl+S để lưu scene!");
        }
        else
        {
            Debug.Log($"[RemoveStreetTeleportPillar] Không còn trụ hoặc waypoint {TargetId} nào trong scene.");
        }
    }
}
#endif
