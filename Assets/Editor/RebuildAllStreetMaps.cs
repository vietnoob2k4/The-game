#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Rebuilds all outdoor Real World street/park maps (Street, Neighborhood, GymStreet, Park, EastStreet)
/// with realistic 1.5x grand building facades, proportionally scaled street props, unified street NPC
/// scales (0.41f; Hibari 0.38f), and matched CruiserBike / TeleportPillar scales.
/// Saves the active scene cleanly after rebuilding.
/// </summary>
public static class RebuildAllStreetMaps
{
    [MenuItem("Tools/Rebuild All Street Maps (Fix Building Scale)")]
    public static void Run()
    {
        ModularCityMap25D[] allMaps = Object.FindObjectsByType<ModularCityMap25D>(FindObjectsInactive.Include);
        int rebuilt = 0;

        for (int i = 0; i < allMaps.Length; i++)
        {
            ModularCityMap25D map = allMaps[i];
            if (map == null) continue;
            if (map.Preset == ModularCityMap25D.MapPreset.GoldShop ||
                map.Preset == ModularCityMap25D.MapPreset.Rooftop)
                continue;

            Undo.RecordObject(map, "Rebuild Street Map");
            map.BuildMap();
            EditorUtility.SetDirty(map);
            rebuilt++;

            // Rescale street/park NPCs & world objects cleanly to match player = 0.46f (~0.64u)
            Transform root = map.transform;
            for (int c = 0; c < root.childCount; c++)
            {
                Transform ch = root.GetChild(c);
                if (ch == null || ch.name == "GeneratedMap") continue;

                if (ch.name == "TP_City_Street")
                {
                    Undo.RecordObject(ch, "Scale TP_City_Street");
                    ch.localScale = Vector3.one * 0.64f;
                    EditorUtility.SetDirty(ch);
                }
                else if (ch.name == "CruiserBike_Parked")
                {
                    Undo.RecordObject(ch, "Scale CruiserBike_Parked");
                    ch.localScale = Vector3.one * MotorcycleRide25D.DefaultCityBikeScale;
                    EditorUtility.SetDirty(ch);
                }
                else if (ch.name.Contains("_NPC"))
                {
                    float npcScale = ch.name == "Hibari_NPC" ? 0.40f : 0.43f;
                    Undo.RecordObject(ch, "Scale Street NPC");
                    ch.localScale = Vector3.one * npcScale;
                    if (ch.name == "CatGirl_NPC")
                    {
                        Vector2 p = map.CatGirlNpcLocal;
                        ch.localPosition = new Vector3(p.x, p.y, 0f);
                    }
                    else if (ch.name == "Perona_NPC")
                    {
                        Vector2 p = map.PeronaNpcLocal;
                        ch.localPosition = new Vector3(p.x, p.y, 0f);
                    }
                    EditorUtility.SetDirty(ch);
                }
            }
        }

        ZoneTransitionManager25D zm = Object.FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        if (zm != null)
        {
            SerializedObject so = new SerializedObject(zm);
            SetFloat(so, "streetPlayerScale", 0.48f);
            SetFloat(so, "neighborhoodPlayerScale", 0.48f);
            SetFloat(so, "gymStreetPlayerScale", 0.48f);
            SetFloat(so, "parkPlayerScale", 0.48f);
            SetFloat(so, "eastStreetPlayerScale", 0.48f);
            SetFloat(so, "streetBikeScale", MotorcycleRide25D.DefaultCityBikeScale);
            SetFloat(so, "neighborhoodBikeScale", MotorcycleRide25D.DefaultCityBikeScale);
            SetFloat(so, "gymStreetBikeScale", MotorcycleRide25D.DefaultCityBikeScale);
            SetFloat(so, "parkBikeScale", MotorcycleRide25D.DefaultCityBikeScale);
            SetFloat(so, "eastStreetBikeScale", MotorcycleRide25D.DefaultCityBikeScale);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(zm);
        }

        EditorSceneManager.MarkAllScenesDirty();
        EditorSceneManager.SaveOpenScenes();
        Debug.Log($"[RebuildAllStreetMaps] Đã rebuild {rebuilt} map (Street, Neighborhood, GymStreet, Park, EastStreet) với nhà 2.0x (step=4.0), vật thể cân đối, NPC=0.43f, Player=0.48f, Bike=0.34f và lưu scene!");
    }

    private static void SetFloat(SerializedObject so, string propName, float val)
    {
        SerializedProperty p = so.FindProperty(propName);
        if (p != null) p.floatValue = val;
    }
}
#endif
