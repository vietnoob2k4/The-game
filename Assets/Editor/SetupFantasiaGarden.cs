#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Optional editor setup menu for FantasiaGardenRoot ("Vườn Cây" — Teleport-only farming sanctuary).
/// Note: ZoneTransitionManager25D also auto-bootstraps FantasiaGardenRoot at runtime if absent in scene.
/// </summary>
public static class SetupFantasiaGarden
{
    [MenuItem("Tools/Setup Garden Sanctuary (Vườn Cây)")]
    public static void Setup()
    {
        ZoneTransitionManager25D zm = Object.FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        if (zm == null)
        {
            Debug.LogError("[SetupFantasiaGarden] Không tìm thấy ZoneTransitionManager25D trong scene hiện tại.");
            return;
        }

        FantasiaGardenMap25D existing = Object.FindAnyObjectByType<FantasiaGardenMap25D>(FindObjectsInactive.Include);
        GameObject root;
        if (existing != null)
        {
            root = existing.gameObject;
        }
        else
        {
            root = new GameObject("FantasiaGardenRoot");
            root.transform.position = Vector3.zero;
            FantasiaForestMap25D forest = Object.FindAnyObjectByType<FantasiaForestMap25D>(FindObjectsInactive.Include);
            if (forest != null) root.transform.rotation = forest.transform.rotation;
            root.AddComponent<Billboard25D>();
            existing = root.AddComponent<FantasiaGardenMap25D>();
            root.SetActive(false);
        }

        SerializedObject so = new SerializedObject(zm);
        SerializedProperty pRoot = so.FindProperty("fantasiaGardenRoot");
        SerializedProperty pMap = so.FindProperty("fantasiaGardenMap");
        if (pRoot != null) pRoot.objectReferenceValue = root;
        if (pMap != null) pMap.objectReferenceValue = existing;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(root);
        EditorUtility.SetDirty(zm);
        EditorSceneManager.MarkSceneDirty(root.scene);
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("[SetupFantasiaGarden] Đã thiết lập FantasiaGardenRoot (Vườn Cây - chỉ đến bằng TP_Fantasia_Garden) và lưu scene.");
    }
}
#endif
