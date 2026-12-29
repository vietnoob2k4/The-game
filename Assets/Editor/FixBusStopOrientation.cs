#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Flips all 5 outdoor BusStop props (Street, Neighborhood, GymStreet, Park, EastStreet)
/// to flipX = true so their open front & bench face SW toward the road instead of SE.
/// </summary>
public static class FixBusStopOrientation
{
    [MenuItem("Tools/Fix Bus Stop Orientation (Face SW)")]
    public static void Run()
    {
        ModularCityMap25D[] allMaps = Object.FindObjectsByType<ModularCityMap25D>(FindObjectsInactive.Include);
        int fixedCount = 0;

        for (int i = 0; i < allMaps.Length; i++)
        {
            ModularCityMap25D map = allMaps[i];
            if (map == null || map.Preset == ModularCityMap25D.MapPreset.GoldShop || map.Preset == ModularCityMap25D.MapPreset.Rooftop)
                continue;

            Transform propsRoot = map.transform.Find("GeneratedMap/Props");
            if (propsRoot == null) continue;

            for (int c = 0; c < propsRoot.childCount; c++)
            {
                Transform ch = propsRoot.GetChild(c);
                if (ch != null && ch.name.StartsWith("BusStop") && ch.TryGetComponent(out SpriteRenderer sr) && !sr.flipX)
                {
                    Undo.RecordObject(sr, "Flip BusStop to Face SW");
                    sr.flipX = true;
                    EditorUtility.SetDirty(sr);
                    fixedCount++;
                }
            }
        }

        if (fixedCount > 0)
        {
            EditorSceneManager.MarkAllScenesDirty();
            Debug.Log($"[FixBusStopOrientation] Đã xoay {fixedCount} trạm xe buýt sang hướng Tây Nam (flipX = true). Nhấn Ctrl+S để lưu scene!");
        }
        else
        {
            Debug.Log("[FixBusStopOrientation] Tất cả trạm xe buýt đã hướng Tây Nam rồi.");
        }
    }
}
#endif
