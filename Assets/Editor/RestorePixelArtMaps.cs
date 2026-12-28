using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Eliminates all flat procedural vector art from the project scene by:
/// 1. Rebuilding GoldShopRoot (14x10 modular) with 100% authentic pixel-art sprites sliced from GoldShopTilemap.png.
/// 2. Restoring RooftopRoot, StreetRoot, NeighborhoodRoot, GymStreetRoot, ParkRoot, EastStreetRoot,
///    GroceryStoreRoot, and CompanyOfficeRoot to their original authentic pixel-art *_Full.png maps
///    + pre-sliced Assets/Sprites/Props/* sprites (exact sortLinePy Y-depth-sorting & PolygonCollider2D).
/// 3. Keeping WeatherRain25D active across all outdoor zones, preserving all NPC names/shops/drawers,
///    and keeping MainHouse, Hallway, GymInterior (all authentic AI pixel art!) untouched!
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class RestorePixelArtMaps
{
    private const string MarkerPath = "Library/RestorePixelArtMaps_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string PropsManifestPath = "Assets/Sprites/Props/props_manifest.json";
    private const string GoldTiles = "Assets/Sprites/GoldShopTiles";
    private const float FullWidthPx = 1344f;
    private const float FullHeightPx = 756f;
    private const float FullPPU = 100f;

    [System.Serializable] private class PropManifest { public PropEntry[] props; }
    [System.Serializable] private class PropPoint { public float x; public float y; }
    [System.Serializable]
    private class PropEntry
    {
        public string zone;
        public string id;
        public string assetPath;
        public float bboxX, bboxY, width, height, sortLinePy;
        public bool hasCollider;
        public PropPoint[] colliderPoints;
    }

    static RestorePixelArtMaps()
    {
        // Superseded by SetupPixelWorldV2.cs (full AI pixel-art modular world!).
    }

    // Superseded by SetupPixelWorldV2.cs.
    public static void MenuRunRestore() => RunRestore(silent: false);

    private static void RunRestore(bool silent)
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");
        PropManifest manifest = File.Exists(PropsManifestPath)
            ? JsonUtility.FromJson<PropManifest>(File.ReadAllText(PropsManifestPath))
            : null;

        // 1. Rebuild GoldShopRoot with REAL sliced GoldShopTilemap.png pixel art!
        ModularCityMap25D goldMap = RebuildPixelGoldShop(spriteMat);

        // 2. Restore all 8 maps whose earlier modular packs were flat vector shapes
        RestoreFullMap("RooftopRoot", "Rooftop_BG", "Assets/Sprites/Apartment/Rooftop_Full.png", "Rooftop", spriteMat, manifest);
        RestoreFullMap("StreetRoot", "Street_BG", "Assets/Sprites/Apartment/Street_Full.png", "Street", spriteMat, manifest);
        RestoreFullMap("NeighborhoodRoot", "Neighborhood_BG", "Assets/Sprites/Apartment/Neighborhood_Full.png", "Neighborhood", spriteMat, manifest);
        RestoreFullMap("GymStreetRoot", "GymStreet_BG", "Assets/Sprites/Apartment/GymStreet_Full.png", "GymStreet", spriteMat, manifest);
        RestoreFullMap("ParkRoot", "Park_BG", "Assets/Sprites/Apartment/Park_Full.png", "Park", spriteMat, manifest);
        RestoreFullMap("EastStreetRoot", "EastStreet_BG", "Assets/Sprites/Apartment/EastStreet_Full.png", "EastStreet", spriteMat, manifest);
        RestoreFullMap("GroceryStoreRoot", "GroceryStore_BG", "Assets/Sprites/Apartment/GroceryStore_Full.png", "GroceryStore", spriteMat, manifest);
        RestoreFullMap("CompanyOfficeRoot", "CompanyOffice_BG", "Assets/Sprites/Apartment/CompanyOffice_Full.png", "CompanyOffice", spriteMat, manifest);

        // 3. Re-anchor NPCs & CruiserBike_Parked to exact original pixel-art coordinates
        PlaceNpc("RooftopRoot", "Yuna_NPC", new Vector2(-0.52f, -0.47f), 0.68f);
        PlaceNpc("StreetRoot", "StreetGirl_NPC", new Vector2(0.40f, -0.40f), 0.45f);
        PlaceNpc("GymStreetRoot", "CatGirl_NPC", new Vector2(0.33f, -0.47f), 0.44f);
        PlaceNpc("GroceryStoreRoot", "Shopkeeper_NPC", new Vector2(1.23f, -0.24f), 0.68f);
        PlaceNpc("CompanyOfficeRoot", "OfficeIntern_NPC", new Vector2(3.26f, -0.44f), 0.50f);
        PlaceNpc("CompanyOfficeRoot", "OfficeLady_NPC", new Vector2(0.10f, 1.04f), 0.50f);
        PlaceNpc("NeighborhoodRoot", "Sagiri_NPC", new Vector2(-0.17f, -2.32f), 0.30f);
        PlaceNpc("NeighborhoodRoot", "Hibari_NPC", new Vector2(0.38f, -2.20f), 0.30f);
        PlaceNpc("GoldShopRoot", "GoldShopOwner_NPC", goldMap != null ? goldMap.GoldOwnerNpcLocal : new Vector2(-0.62f, -0.07f), 0.64f);

        // Restore Sagiri patrol bounds on NeighborhoodRoot
        GameObject nbRoot = FindByNameInScene("NeighborhoodRoot");
        if (nbRoot != null)
        {
            ApartmentWalkBounds25D nbBounds = nbRoot.GetComponent<ApartmentWalkBounds25D>();
            Transform sagiriTf = nbRoot.transform.Find("Sagiri_NPC");
            if (sagiriTf != null && nbBounds != null)
            {
                GymPatrolNPC25D p = sagiriTf.GetComponent<GymPatrolNPC25D>();
                if (p != null)
                {
                    SerializedObject pSo = new SerializedObject(p);
                    pSo.FindProperty("walkBounds").objectReferenceValue = nbBounds;
                    SerializedProperty arr = pSo.FindProperty("waypointsLocal");
                    arr.arraySize = 0;
                    pSo.ApplyModifiedPropertiesWithoutUndo();
                    p.UpdateDepthSort();
                }
            }
        }

        // Restore CruiserBike_Parked on StreetRoot
        GameObject stRoot = FindByNameInScene("StreetRoot");
        if (stRoot != null)
        {
            ApartmentWalkBounds25D stBounds = stRoot.GetComponent<ApartmentWalkBounds25D>();
            Transform bikeTf = stRoot.transform.Find("CruiserBike_Parked");
            if (bikeTf != null)
            {
                bikeTf.localPosition = new Vector3(1.66f, -1.42f, 0f);
                bikeTf.localScale = Vector3.one * 0.31f;
                MotorcycleRide25D ride = bikeTf.GetComponent<MotorcycleRide25D>();
                if (ride != null)
                {
                    SerializedObject rSo = new SerializedObject(ride);
                    rSo.FindProperty("cityMap").objectReferenceValue = null;
                    rSo.FindProperty("streetBounds").objectReferenceValue = stBounds;
                    rSo.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        // 4. Wire ZoneTransitionManager25D (keep goldShopMap + WeatherRain25D active; clear flat-vector maps!)
        ZoneTransitionManager25D zm = Object.FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        if (zm != null)
        {
            SerializedObject zmSo = new SerializedObject(zm);
            zmSo.FindProperty("goldShopMap").objectReferenceValue = goldMap;
            zmSo.FindProperty("rooftopMap").objectReferenceValue = null;
            zmSo.FindProperty("streetMap").objectReferenceValue = null;
            zmSo.FindProperty("neighborhoodMap").objectReferenceValue = null;
            zmSo.FindProperty("gymStreetMap").objectReferenceValue = null;
            zmSo.FindProperty("parkMap").objectReferenceValue = null;
            zmSo.FindProperty("eastStreetMap").objectReferenceValue = null;
            zmSo.FindProperty("groceryMap").objectReferenceValue = null;
            zmSo.FindProperty("companyOfficeMap").objectReferenceValue = null;
            zmSo.ApplyModifiedPropertiesWithoutUndo();

            WeatherRain25D weather = zm.GetComponent<WeatherRain25D>();
            if (weather == null) weather = zm.gameObject.AddComponent<WeatherRain25D>();
            SerializedObject wSo = new SerializedObject(weather);
            wSo.FindProperty("zoneManager").objectReferenceValue = zm;
            wSo.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);
        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[RestorePixelArtMaps] GoldShop rebuilt from GoldShopTilemap.png pixel art; 8 maps restored to authentic *_Full.png pixel art + Props + WeatherRain25D.");
    }

    private static ModularCityMap25D RebuildPixelGoldShop(Material spriteMat)
    {
        GameObject root = FindByNameInScene("GoldShopRoot");
        if (root == null) return null;

        Transform oldBg = root.transform.Find("GoldShop_BG");
        if (oldBg != null) Object.DestroyImmediate(oldBg.gameObject);
        ApartmentWalkBounds25D lb = root.GetComponent<ApartmentWalkBounds25D>();
        if (lb != null) lb.enabled = false;

        ModularCityMap25D m = root.GetComponent<ModularCityMap25D>();
        if (m == null) m = root.AddComponent<ModularCityMap25D>();

        Sprite f0 = Cfg($"{GoldTiles}/gold_floor_marble_0.png", new Vector2(0.5f, 0.6f));
        Sprite f1 = Cfg($"{GoldTiles}/gold_floor_marble_1.png", new Vector2(0.5f, 0.6f));
        Sprite fb = Cfg($"{GoldTiles}/gold_floor_border.png", new Vector2(0.5f, 0.6f));
        Sprite fm = Cfg($"{GoldTiles}/gold_floor_medallion.png", new Vector2(0.5f, 0.6f));
        Sprite wSE = Cfg($"{GoldTiles}/gold_wall_se.png", new Vector2(0.5f, 0.1816f));
        Sprite wSW = Cfg($"{GoldTiles}/gold_wall_sw.png", new Vector2(0.5f, 0.1816f));
        Sprite dSE = Cfg($"{GoldTiles}/gold_door_se.png", new Vector2(0.5f, 0.1809f));
        Sprite pCntL = Cfg($"{GoldTiles}/gold_counter_L.png", new Vector2(0.5f, 0.20f));
        Sprite pCnt = Cfg($"{GoldTiles}/gold_counter.png", new Vector2(0.5f, 0.22f));
        Sprite pCab1 = Cfg($"{GoldTiles}/gold_cabinet_1.png", new Vector2(0.5f, 0.14f));
        Sprite pCab2 = Cfg($"{GoldTiles}/gold_cabinet_2.png", new Vector2(0.5f, 0.14f));
        Sprite pCash = Cfg($"{GoldTiles}/gold_cashier.png", new Vector2(0.5f, 0.20f));
        Sprite pSafe = Cfg($"{GoldTiles}/gold_safe.png", new Vector2(0.5f, 0.16f));
        Sprite pAltar = Cfg($"{GoldTiles}/gold_altar.png", new Vector2(0.5f, 0.14f));
        Sprite pBench = Cfg($"{GoldTiles}/gold_bench_red.png", new Vector2(0.5f, 0.22f));
        Sprite pStool = Cfg($"{GoldTiles}/gold_stool_red.png", new Vector2(0.5f, 0.18f));
        Sprite pTree = Cfg($"{GoldTiles}/gold_tree_ribbon.png", new Vector2(0.5f, 0.10f));
        Sprite pWater = Cfg($"{GoldTiles}/gold_water.png", new Vector2(0.5f, 0.12f));
        Sprite pAc = Cfg($"{GoldTiles}/gold_ac.png", new Vector2(0.5f, 0.50f));
        Sprite pClock = Cfg($"{GoldTiles}/gold_clock.png", new Vector2(0.5f, 0.50f));
        Sprite pScroll = Cfg($"{GoldTiles}/gold_scroll_red.png", new Vector2(0.5f, 0.85f));
        Sprite pCharm = Cfg($"{GoldTiles}/gold_charm_1.png", new Vector2(0.5f, 0.85f));
        Sprite pExt = Cfg($"{GoldTiles}/gold_extinguisher.png", new Vector2(0.5f, 0.10f));
        Sprite pDoormat = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/MainHouseTiles/prop_doormat.png");

        SerializedObject so = new SerializedObject(m);
        so.FindProperty("preset").enumValueIndex = (int)ModularCityMap25D.MapPreset.GoldShop;
        so.FindProperty("spriteMaterial").objectReferenceValue = spriteMat;
        so.FindProperty("floorGoldMarble0").objectReferenceValue = f0;
        so.FindProperty("floorGoldMarble1").objectReferenceValue = f1;
        so.FindProperty("floorGoldBorder").objectReferenceValue = fb;
        so.FindProperty("floorGoldMedallion").objectReferenceValue = fm;
        so.FindProperty("goldWallSE").objectReferenceValue = wSE;
        so.FindProperty("goldWallSW").objectReferenceValue = wSW;
        so.FindProperty("goldDoorSE").objectReferenceValue = dSE;
        so.FindProperty("propDoormat").objectReferenceValue = pDoormat;
        so.FindProperty("propPlant").objectReferenceValue = pTree;
        so.FindProperty("propGoldCounterL").objectReferenceValue = pCntL;
        so.FindProperty("propGoldCounter").objectReferenceValue = pCnt;
        so.FindProperty("propGoldCabinet").objectReferenceValue = pCab1;
        so.FindProperty("propGoldCabinet2").objectReferenceValue = pCab2;
        so.FindProperty("propGoldCashier").objectReferenceValue = pCash;
        so.FindProperty("propGoldSafe").objectReferenceValue = pSafe;
        so.FindProperty("propGoldAltar").objectReferenceValue = pAltar;
        so.FindProperty("propGoldBenchRed").objectReferenceValue = pBench;
        so.FindProperty("propGoldStoolRed").objectReferenceValue = pStool;
        so.FindProperty("propWaterDispenser").objectReferenceValue = pWater;
        so.FindProperty("propGoldAc").objectReferenceValue = pAc;
        so.FindProperty("propGoldClock").objectReferenceValue = pClock;
        so.FindProperty("propGoldScroll").objectReferenceValue = pScroll;
        so.FindProperty("propGoldCharm").objectReferenceValue = pCharm;
        so.FindProperty("propGoldExtinguisher").objectReferenceValue = pExt;
        so.ApplyModifiedPropertiesWithoutUndo();
        m.BuildMap();
        return m;
    }

    private static void RestoreFullMap(string rootName, string bgName, string bgPath, string propZone, Material spriteMat, PropManifest manifest)
    {
        GameObject root = FindByNameInScene(rootName);
        if (root == null) return;

        // Remove flat-vector modular containers & builders
        string[] genNames = { "GeneratedMap", "GeneratedStore", "GeneratedOffice" };
        foreach (string gn in genNames)
        {
            Transform g = root.transform.Find(gn);
            if (g != null) Object.DestroyImmediate(g.gameObject);
        }
        ModularCityMap25D city = root.GetComponent<ModularCityMap25D>();
        if (city != null) Object.DestroyImmediate(city);
        GroceryStoreMap25D gStore = root.GetComponent<GroceryStoreMap25D>();
        if (gStore != null) Object.DestroyImmediate(gStore);
        CompanyOfficeMap25D cOff = root.GetComponent<CompanyOfficeMap25D>();
        if (cOff != null) Object.DestroyImmediate(cOff);

        // Re-enable original authentic walk bounds
        ApartmentWalkBounds25D bounds = root.GetComponent<ApartmentWalkBounds25D>();
        if (bounds != null) bounds.enabled = true;

        // Restore *_Full.png background
        Sprite bgSprite = Cfg(bgPath, new Vector2(0.5f, 0.5f));
        Transform oldBg = root.transform.Find(bgName);
        if (oldBg != null) Object.DestroyImmediate(oldBg.gameObject);
        GameObject bgObj = new GameObject(bgName);
        bgObj.transform.SetParent(root.transform, false);
        bgObj.transform.localPosition = Vector3.zero;
        SpriteRenderer bgSr = bgObj.AddComponent<SpriteRenderer>();
        bgSr.sprite = bgSprite;
        if (spriteMat != null) bgSr.sharedMaterial = spriteMat;
        bgSr.sortingOrder = -1000;

        // Rebuild authentic pre-sliced pixel-art Props from props_manifest.json
        Transform oldProps = root.transform.Find("Props");
        if (oldProps != null) Object.DestroyImmediate(oldProps.gameObject);
        if (manifest == null || manifest.props == null) return;

        GameObject propsContainer = new GameObject("Props");
        propsContainer.transform.SetParent(root.transform, false);
        List<PolygonCollider2D> colliders = new List<PolygonCollider2D>();

        foreach (PropEntry entry in manifest.props)
        {
            if (entry == null || entry.zone != propZone) continue;
            Sprite ps = Cfg(entry.assetPath, new Vector2(0.5f, 0.5f));
            if (ps == null) continue;
            float cxPx = entry.bboxX + entry.width * 0.5f;
            float cyPx = entry.bboxY + entry.height * 0.5f;
            Vector3 localCenter = new Vector3((cxPx - FullWidthPx * 0.5f) / FullPPU, (FullHeightPx * 0.5f - cyPx) / FullPPU, 0f);
            GameObject pGo = new GameObject(entry.id);
            pGo.transform.SetParent(propsContainer.transform, false);
            pGo.transform.localPosition = localCenter;
            SpriteRenderer sr = pGo.AddComponent<SpriteRenderer>();
            sr.sprite = ps;
            if (spriteMat != null) sr.sharedMaterial = spriteMat;
            float sortLocalY = (FullHeightPx * 0.5f - entry.sortLinePy) / FullPPU;
            sr.sortingOrder = -Mathf.RoundToInt(sortLocalY * 100f);

            if (entry.hasCollider && entry.colliderPoints != null && entry.colliderPoints.Length >= 3)
            {
                PolygonCollider2D poly = pGo.AddComponent<PolygonCollider2D>();
                Vector2[] pts = new Vector2[entry.colliderPoints.Length];
                for (int p = 0; p < entry.colliderPoints.Length; p++)
                {
                    pts[p] = new Vector2((entry.colliderPoints[p].x - cxPx) / FullPPU, (cyPx - entry.colliderPoints[p].y) / FullPPU);
                }
                poly.SetPath(0, pts);
                colliders.Add(poly);
            }
        }

        if (bounds != null)
        {
            SerializedObject bSo = new SerializedObject(bounds);
            SerializedProperty arr = bSo.FindProperty("propColliders");
            if (arr != null)
            {
                arr.arraySize = colliders.Count;
                for (int i = 0; i < colliders.Count; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = colliders[i];
            }
            bSo.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void PlaceNpc(string rootName, string npcName, Vector2 pos, float scale)
    {
        GameObject root = FindByNameInScene(rootName);
        if (root == null) return;
        Transform t = root.transform.Find(npcName);
        if (t == null) return;
        t.localPosition = new Vector3(pos.x, pos.y, 0f);
        t.localScale = Vector3.one * scale;
        SpriteRenderer sr = t.GetComponent<SpriteRenderer>();
        if (sr != null) sr.sortingOrder = -Mathf.RoundToInt(pos.y * 100f);
    }

    private static Sprite Cfg(string assetPath, Vector2 pivot)
    {
        if (!File.Exists(assetPath)) return null;
        TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (imp != null)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 100f;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.filterMode = FilterMode.Bilinear;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            TextureImporterSettings st = new TextureImporterSettings();
            imp.ReadTextureSettings(st);
            st.spriteAlignment = (int)SpriteAlignment.Custom;
            st.spritePivot = pivot;
            imp.SetTextureSettings(st);
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private static GameObject FindByNameInScene(string targetName)
    {
        Scene scene = SceneManager.GetActiveScene();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == targetName) return root;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == targetName) return t.gameObject;
        }
        return null;
    }
}
