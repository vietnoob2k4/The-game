#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Non-destructively moves TP_MainHouse from the middle of the apartment (8.0, 3.6)
/// to the clean unobstructed top-right corner of the kitchen (4.70, 1.35),
/// and updates its arrival waypoint across all TeleportPillar25D instances.
/// </summary>
public static class MoveMainHousePillarToCorner
{
    private const string PillarId = "TP_MainHouse";
    private static readonly Vector2 PillarGrid = new Vector2(4.70f, 1.35f);
    private static readonly Vector2 ArrivalGrid = new Vector2(4.85f, 1.95f);

    [MenuItem("Tools/Move House Teleport Pillar to Corner")]
    public static void Move()
    {
        MainHouseMap25D houseMap = Object.FindAnyObjectByType<MainHouseMap25D>(FindObjectsInactive.Include);
        if (houseMap == null)
        {
            Debug.LogError("[MoveMainHousePillarToCorner] Không tìm thấy MainHouseMap25D trong scene.");
            return;
        }

        Vector2 newPos = houseMap.GridToLocal(PillarGrid.x, PillarGrid.y);
        Vector2 newArr = houseMap.GridToLocal(ArrivalGrid.x, ArrivalGrid.y);

        Transform pillarTr = houseMap.transform.Find(PillarId);
        if (pillarTr == null)
        {
            Debug.LogError($"[MoveMainHousePillarToCorner] Không tìm thấy {PillarId} dưới HouseRoot.");
            return;
        }

        Undo.RecordObject(pillarTr, "Move TP_MainHouse to Corner");
        pillarTr.localPosition = new Vector3(newPos.x, newPos.y, 0f);
        TeleportPillar25D tp = pillarTr.GetComponent<TeleportPillar25D>();
        if (tp != null) tp.UpdateDepthSort();
        EditorUtility.SetDirty(pillarTr.gameObject);

        int updatedEntries = 0;
        TeleportPillar25D[] allPillars = Object.FindObjectsByType<TeleportPillar25D>(FindObjectsInactive.Include);
        for (int i = 0; i < allPillars.Length; i++)
        {
            if (allPillars[i] == null) continue;
            SerializedObject so = new SerializedObject(allPillars[i]);
            SerializedProperty arr = so.FindProperty("allWaypoints");
            if (arr == null || !arr.isArray) continue;
            bool changed = false;
            for (int j = 0; j < arr.arraySize; j++)
            {
                SerializedProperty el = arr.GetArrayElementAtIndex(j);
                SerializedProperty idProp = el.FindPropertyRelative("id");
                if (idProp != null && idProp.stringValue == PillarId)
                {
                    el.FindPropertyRelative("arrivalLocalPos").vector2Value = newArr;
                    updatedEntries++;
                    changed = true;
                }
            }
            if (changed)
            {
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(allPillars[i]);
            }
        }

        EditorSceneManager.MarkSceneDirty(houseMap.gameObject.scene);
        Selection.activeGameObject = pillarTr.gameObject;
        Debug.Log($"[MoveMainHousePillarToCorner] Đã dời {PillarId} vào góc bếp Grid ({PillarGrid.x}, {PillarGrid.y}) / Local ({newPos.x:F3}, {newPos.y:F3}) và cập nhật {updatedEntries} điểm đáp. Nhớ Ctrl+S để lưu scene!");
    }
}
#endif
