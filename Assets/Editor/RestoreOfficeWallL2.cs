#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Non-destructively restores the missing Wall_L_2 segment inside
/// CompanyOfficeRoot/GeneratedOffice/Walls without touching any other moved wall, prop, or NPC.
/// </summary>
public static class RestoreOfficeWallL2
{
    private const string OfficeRootName = "CompanyOfficeRoot";
    private const string WallsRelPath = "GeneratedOffice/Walls";
    private const string TargetName = "Wall_L_2";

    [MenuItem("Tools/Restore Missing Office Wall (Wall_L_2)")]
    public static void Restore()
    {
        GameObject officeRoot = FindRoot(OfficeRootName);
        if (officeRoot == null)
        {
            Debug.LogError($"[RestoreOfficeWallL2] Không tìm thấy {OfficeRootName} trong scene hiện tại.");
            return;
        }

        Transform walls = officeRoot.transform.Find(WallsRelPath);
        if (walls == null)
        {
            Debug.LogError($"[RestoreOfficeWallL2] Không tìm thấy {OfficeRootName}/{WallsRelPath}.");
            return;
        }

        Transform existing = walls.Find(TargetName);
        if (existing != null)
        {
            Debug.Log($"[RestoreOfficeWallL2] {TargetName} đã tồn tại tại {existing.localPosition}.");
            Selection.activeGameObject = existing.gameObject;
            return;
        }

        Transform refWall = walls.Find("Wall_L_3") ?? walls.Find("Wall_L_0");
        SpriteRenderer refSr = refWall != null ? refWall.GetComponent<SpriteRenderer>() : null;

        Sprite wallSprite = refSr != null && refSr.sprite != null
            ? refSr.sprite
            : AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/MainHouseTiles/wall_plain_se.png");
        Material wallMat = refSr != null && refSr.sharedMaterial != null
            ? refSr.sharedMaterial
            : AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        if (wallSprite == null)
        {
            Debug.LogError("[RestoreOfficeWallL2] Không load được sprite wall_plain_se.png.");
            return;
        }

        CompanyOfficeMap25D officeMap = officeRoot.GetComponent<CompanyOfficeMap25D>();
        Vector2 pos = officeMap != null
            ? officeMap.GridToLocal(-0.5f, 4.5f)
            : new Vector2(-5.985f, 4.8825f);

        GameObject go = new GameObject(TargetName);
        Undo.RegisterCreatedObjectUndo(go, "Restore Office Wall_L_2");
        go.transform.SetParent(walls, false);
        go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        go.transform.localScale = Vector3.one;

        // Place right between Wall_L_Win and Wall_L_3 in hierarchy for neatness
        Transform wallLWin = walls.Find("Wall_L_Win");
        if (wallLWin != null)
            go.transform.SetSiblingIndex(wallLWin.GetSiblingIndex() + 1);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = wallSprite;
        if (wallMat != null) sr.sharedMaterial = wallMat;
        sr.sortingOrder = -Mathf.RoundToInt(pos.y * 100f) - 24;

        if (officeMap != null)
        {
            officeMap.RefreshCollisionFromScene(true);
            EditorUtility.SetDirty(officeMap);
        }

        EditorSceneManager.MarkSceneDirty(officeRoot.scene);
        Selection.activeGameObject = go;
        Debug.Log($"[RestoreOfficeWallL2] Đã khôi phục {TargetName} tại Grid (-0.5, 4.5) / Local ({pos.x:F3}, {pos.y:F4}), order={sr.sortingOrder}. Nhớ Ctrl+S để lưu scene!");
    }

    private static GameObject FindRoot(string rootName)
    {
        var scene = EditorSceneManager.GetActiveScene();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == rootName) return root;
        }
        return null;
    }
}
#endif
