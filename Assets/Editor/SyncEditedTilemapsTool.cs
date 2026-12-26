using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Non-destructive Editor utility that refreshes live prop colliders, interior divider walls,
/// moved door/gate triggers, 2.5D sortingOrder values, and stray localPosition.z drift
/// across all edited tilemap zones in the currently open scene without regenerating or
/// reverting any manually placed/duplicated objects.
/// </summary>
public static class SyncEditedTilemapsTool
{
    [MenuItem("Tools/Sync Tilemap Colliders & Depth Sort")]
    public static void SyncAllEditedTilemaps()
    {
        int mapsSynced = 0;
        int extrasSynced = 0;

        foreach (MainHouseMap25D m in Object.FindObjectsByType<MainHouseMap25D>(FindObjectsInactive.Include))
        {
            m.RefreshCollisionFromScene(true);
            mapsSynced++;
        }
        foreach (HallwayMap25D m in Object.FindObjectsByType<HallwayMap25D>(FindObjectsInactive.Include))
        {
            m.RefreshCollisionFromScene(true);
            mapsSynced++;
        }
        foreach (CompanyOfficeMap25D m in Object.FindObjectsByType<CompanyOfficeMap25D>(FindObjectsInactive.Include))
        {
            m.RefreshCollisionFromScene(true);
            mapsSynced++;
        }
        foreach (GroceryStoreMap25D m in Object.FindObjectsByType<GroceryStoreMap25D>(FindObjectsInactive.Include))
        {
            m.RefreshCollisionFromScene(true);
            mapsSynced++;
        }
        foreach (GymInteriorMap25D m in Object.FindObjectsByType<GymInteriorMap25D>(FindObjectsInactive.Include))
        {
            m.RefreshCollisionFromScene(true);
            mapsSynced++;
        }
        foreach (ModularCityMap25D m in Object.FindObjectsByType<ModularCityMap25D>(FindObjectsInactive.Include))
        {
            m.RefreshCollisionFromScene(true);
            mapsSynced++;
        }
        foreach (FantasiaHouseMap25D m in Object.FindObjectsByType<FantasiaHouseMap25D>(FindObjectsInactive.Include))
        {
            m.RefreshCollisionFromScene(true);
            mapsSynced++;
        }
        foreach (FantasiaCaveMap25D m in Object.FindObjectsByType<FantasiaCaveMap25D>(FindObjectsInactive.Include))
        {
            m.RefreshCollisionFromScene(true);
            mapsSynced++;
        }
        foreach (FantasiaCityMap25D m in Object.FindObjectsByType<FantasiaCityMap25D>(FindObjectsInactive.Include))
        {
            m.RefreshLiveGates(true);
            mapsSynced++;
        }

        // Also sync sortingOrder & z=0 on moved NPCs, pickups, and parked bike
        extrasSynced += SyncSingleSort<ShopNPC25D>(0);
        extrasSynced += SyncSingleSort<GoldShopNPC25D>(0);
        extrasSynced += SyncSingleSort<NeighborNPC25D>(0);
        extrasSynced += SyncSingleSort<KnifePickup25D>(40);
        extrasSynced += SyncSingleSort<TeleportPillar25D>(0);

        foreach (MotorcycleRide25D bike in Object.FindObjectsByType<MotorcycleRide25D>(FindObjectsInactive.Include))
        {
            Vector3 lp = bike.transform.localPosition;
            if (Mathf.Abs(lp.z) > 0.0001f) { lp.z = 0f; bike.transform.localPosition = lp; }
            SpriteRenderer sr = bike.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.sortingOrder = -Mathf.RoundToInt((lp.y + 0.24f) * 100f);
                extrasSynced++;
            }
        }

        Scene active = SceneManager.GetActiveScene();
        if (active.IsValid())
        {
            EditorSceneManager.MarkSceneDirty(active);
        }

        Debug.Log($"[SyncEditedTilemapsTool] Synced {mapsSynced} tilemap zones and {extrasSynced} NPC/pickup/bike renderers. Press Ctrl+S to save Scene View sorting orders.");
    }

    private static int SyncSingleSort<T>(int bias) where T : MonoBehaviour
    {
        int count = 0;
        foreach (T comp in Object.FindObjectsByType<T>(FindObjectsInactive.Include))
        {
            Vector3 lp = comp.transform.localPosition;
            if (Mathf.Abs(lp.z) > 0.0001f)
            {
                lp.z = 0f;
                comp.transform.localPosition = lp;
            }
            SpriteRenderer sr = comp.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.sortingOrder = -Mathf.RoundToInt(lp.y * 100f) + bias;
                count++;
            }
        }
        return count;
    }
}
