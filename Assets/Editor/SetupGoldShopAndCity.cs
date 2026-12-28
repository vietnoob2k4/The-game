using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Rebuilds GoldShopRoot, RooftopRoot, StreetRoot, NeighborhoodRoot, GymStreetRoot,
/// ParkRoot, and EastStreetRoot using the Fantasia-style modular 2:1 isometric tilemap,
/// preserves & re-anchors every NPC and the drivable motorcycle, and enables dynamic
/// WeatherRain25D across all outdoor maps!
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupGoldShopAndCity
{
    private const string MarkerPath = "Library/SetupGoldShopAndCity_v2.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string MainTiles = "Assets/Sprites/MainHouseTiles";
    private const string HallTiles = "Assets/Sprites/HallwayTiles";
    private const string GymTiles = "Assets/Sprites/GymInteriorTiles";
    private const string StoreTiles = "Assets/Sprites/GroceryStoreTiles";
    private const string GoldTiles = "Assets/Sprites/GoldShopTiles";
    private const string CityTiles = "Assets/Sprites/CityStreetTiles";

    static SetupGoldShopAndCity()
    {
        // Superseded by RestorePixelArtMaps.cs (authentic pixel-art mode).
    }

    // Superseded by SetupPixelWorldV2.cs.
    public static void MenuRunSetup() => RunSetup(silent: false);

    private static void RunSetup(bool silent)
    {
        if (!Directory.Exists(GoldTiles) || !Directory.Exists(CityTiles))
        {
            if (!silent) Debug.LogError("[SetupGoldShopAndCity] Missing GoldShopTiles or CityStreetTiles folder.");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        // Configure new GoldShop sprites
        Sprite fGold0 = Cfg($"{GoldTiles}/gold_floor_marble_0.png", new Vector2(0.5f, 0.6f));
        Sprite fGold1 = Cfg($"{GoldTiles}/gold_floor_marble_1.png", new Vector2(0.5f, 0.6f));
        Sprite fGoldB = Cfg($"{GoldTiles}/gold_floor_border.png", new Vector2(0.5f, 0.6f));
        Sprite wGoldSE = Cfg($"{GoldTiles}/gold_wall_se.png", new Vector2(0.5410f, 0.1493f));
        Sprite wGoldSW = Cfg($"{GoldTiles}/gold_wall_sw.png", new Vector2(0.4535f, 0.1486f));
        Sprite dGoldSE = Cfg($"{GoldTiles}/gold_door_se.png", new Vector2(0.5296f, 0.1470f));
        Sprite pGoldCounter = Cfg($"{GoldTiles}/gold_counter.png", new Vector2(0.5f, 0.16f));
        Sprite pGoldCabinet = Cfg($"{GoldTiles}/gold_cabinet.png", new Vector2(0.5f, 0.14f));
        Sprite pGoldSafe = Cfg($"{GoldTiles}/gold_safe.png", new Vector2(0.5f, 0.14f));
        Sprite pGoldAltar = Cfg($"{GoldTiles}/gold_altar.png", new Vector2(0.5f, 0.14f));
        Sprite pGoldBench = Cfg($"{GoldTiles}/gold_bench_red.png", new Vector2(0.5f, 0.16f));
        Sprite pGoldStool = Cfg($"{GoldTiles}/gold_stool_red.png", new Vector2(0.5f, 0.16f));

        // Configure new City / Park / Rooftop sprites
        Sprite fAsph0 = Cfg($"{CityTiles}/city_asphalt_0.png", new Vector2(0.5f, 0.6f));
        Sprite fAsph1 = Cfg($"{CityTiles}/city_asphalt_1.png", new Vector2(0.5f, 0.6f));
        Sprite fCross = Cfg($"{CityTiles}/city_crosswalk.png", new Vector2(0.5f, 0.6f));
        Sprite fLane = Cfg($"{CityTiles}/city_lane_dash.png", new Vector2(0.5f, 0.6f));
        Sprite fGrass0 = Cfg($"{CityTiles}/city_grass_0.png", new Vector2(0.5f, 0.6f));
        Sprite fGrass1 = Cfg($"{CityTiles}/city_grass_1.png", new Vector2(0.5f, 0.6f));
        Sprite fPath = Cfg($"{CityTiles}/city_park_path.png", new Vector2(0.5f, 0.6f));
        Sprite fRoofT = Cfg($"{CityTiles}/roof_terracotta.png", new Vector2(0.5f, 0.6f));
        Sprite fRoofC = Cfg($"{CityTiles}/roof_concrete.png", new Vector2(0.5f, 0.6f));
        Sprite awningGoldSW = Cfg($"{CityTiles}/city_awning_gold_sw.png", new Vector2(0.5f, 0.5f));
        Sprite pTree = Cfg($"{CityTiles}/city_tree.png", new Vector2(0.5f, 0.12f));
        Sprite pLamp = Cfg($"{CityTiles}/city_lamp.png", new Vector2(0.5f, 0.10f));
        Sprite pTea = Cfg($"{CityTiles}/city_tea_stall.png", new Vector2(0.5f, 0.16f));
        Sprite pScooter = Cfg($"{CityTiles}/city_scooter.png", new Vector2(0.5f, 0.22f));
        Sprite pGuard = Cfg($"{CityTiles}/city_guard_booth.png", new Vector2(0.5f, 0.14f));
        Sprite pTrash = Cfg($"{CityTiles}/city_trash_green.png", new Vector2(0.5f, 0.14f));
        Sprite pFountain = Cfg($"{CityTiles}/park_fountain.png", new Vector2(0.5f, 0.24f));
        Sprite pBush = Cfg($"{CityTiles}/park_bush.png", new Vector2(0.5f, 0.20f));
        Sprite pTank = Cfg($"{CityTiles}/roof_water_tank.png", new Vector2(0.5f, 0.16f));
        Sprite pSolar = Cfg($"{CityTiles}/roof_solar_heater.png", new Vector2(0.5f, 0.14f));
        Sprite pAc = Cfg($"{CityTiles}/roof_ac_unit.png", new Vector2(0.5f, 0.16f));
        Sprite pVeg = Cfg($"{CityTiles}/roof_veg_box.png", new Vector2(0.5f, 0.18f));

        // Upgraded 2-story facades & rich urban/rooftop garden sprites
        Sprite bApt = Cfg($"{CityTiles}/city_bldg_apt_sw.png", new Vector2(0.5f, 0.1397f));
        Sprite bLobby = Cfg($"{CityTiles}/city_bldg_lobby_sw.png", new Vector2(0.5f, 0.1397f));
        Sprite bCafe = Cfg($"{CityTiles}/city_bldg_cafe_sw.png", new Vector2(0.5f, 0.1397f));
        Sprite bGold = Cfg($"{CityTiles}/city_bldg_gold_sw.png", new Vector2(0.5f, 0.1397f));
        Sprite bStore = Cfg($"{CityTiles}/city_bldg_store_sw.png", new Vector2(0.5f, 0.1397f));
        Sprite bGym = Cfg($"{CityTiles}/city_bldg_gym_sw.png", new Vector2(0.5f, 0.1397f));
        Sprite bOffice = Cfg($"{CityTiles}/city_bldg_office_sw.png", new Vector2(0.5f, 0.1350f));
        Sprite pBusStop = Cfg($"{CityTiles}/city_bus_stop.png", new Vector2(0.5f, 0.14f));
        Sprite pBobaCart = Cfg($"{CityTiles}/city_boba_cart.png", new Vector2(0.5f, 0.14f));
        Sprite pFlowerBed = Cfg($"{CityTiles}/city_flower_bed.png", new Vector2(0.5f, 0.18f));
        Sprite pMenuStand = Cfg($"{CityTiles}/city_menu_stand.png", new Vector2(0.5f, 0.14f));
        Sprite pTraffic = Cfg($"{CityTiles}/city_traffic_light.png", new Vector2(0.5f, 0.10f));
        Sprite pElecPole = Cfg($"{CityTiles}/city_electric_pole.png", new Vector2(0.5f, 0.08f));
        Sprite pVending = Cfg($"{CityTiles}/city_vending.png", new Vector2(0.5f, 0.14f));
        Sprite pCafeSet = Cfg($"{CityTiles}/city_cafe_set.png", new Vector2(0.5f, 0.22f));
        Sprite pBoug = Cfg($"{CityTiles}/roof_bougainvillea.png", new Vector2(0.5f, 0.12f));
        Sprite pCitrus = Cfg($"{CityTiles}/roof_citrus_pot.png", new Vector2(0.5f, 0.12f));
        Sprite pPotCluster = Cfg($"{CityTiles}/roof_pot_cluster.png", new Vector2(0.5f, 0.14f));
        Sprite pPergola = Cfg($"{CityTiles}/roof_pergola.png", new Vector2(0.5f, 0.25f));
        Sprite pTrellis = Cfg($"{CityTiles}/roof_trellis_hedge.png", new Vector2(0.5f, 0.16f));
        Sprite pTallTree = Cfg($"{CityTiles}/roof_tall_tree.png", new Vector2(0.5f, 0.11f));

        // Shared assets from previous tile packs
        Sprite fSidewalk = AssetDatabase.LoadAssetAtPath<Sprite>($"{StoreTiles}/gs_floor_sidewalk.png");
        Sprite fTactile = AssetDatabase.LoadAssetAtPath<Sprite>($"{StoreTiles}/gs_floor_tactile.png");
        Sprite awningBlueSE = AssetDatabase.LoadAssetAtPath<Sprite>($"{StoreTiles}/gs_awning_se.png");
        Sprite pSnackRack = AssetDatabase.LoadAssetAtPath<Sprite>($"{StoreTiles}/gs_red_snack_rack.png");
        Sprite wPlainSE = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/wall_plain_se.png");
        Sprite wPlainSW = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/wall_plain_sw.png");
        Sprite wWinSE = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/wall_window_se.png");
        Sprite wWinSW = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/wall_window_sw.png");
        Sprite wLowSE = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/wall_low_se.png");
        Sprite wLowSW = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/wall_low_sw.png");
        Sprite rSE = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/railing_se.png");
        Sprite rSW = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/railing_sw.png");
        Sprite dGlassSE = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/wall_glass_door_se.png");
        Sprite dGlassSW = AssetDatabase.LoadAssetAtPath<Sprite>($"{GymTiles}/gym_door_glass_sw.png");
        if (dGlassSW == null) dGlassSW = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/wall_glass_door_sw.png");
        Sprite dExitSW = AssetDatabase.LoadAssetAtPath<Sprite>($"{HallTiles}/hw_door_exit_sw.png");
        Sprite pDoormat = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/prop_doormat.png");
        Sprite pPlant = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/prop_plant_monstera.png");
        Sprite pDrying = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/prop_drying_rack.png");
        Sprite pPlanter = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/prop_planter_box.png");
        Sprite pBoxes = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/prop_boxes.png");
        Sprite pBench = AssetDatabase.LoadAssetAtPath<Sprite>($"{HallTiles}/hw_bench.png");
        Sprite pWater = AssetDatabase.LoadAssetAtPath<Sprite>($"{GymTiles}/gym_water_dispenser.png");

        ModularCityMap25D BuildPreset(string rootName, string bgName, ModularCityMap25D.MapPreset preset)
        {
            GameObject root = FindByNameInScene(rootName);
            if (root == null) return null;
            Transform oldBg = root.transform.Find(bgName);
            if (oldBg != null)
            {
                SpriteRenderer osr = oldBg.GetComponent<SpriteRenderer>();
                if (osr != null && osr.sharedMaterial != null) spriteMat = osr.sharedMaterial;
                Object.DestroyImmediate(oldBg.gameObject);
            }
            Transform oldProps = root.transform.Find("Props");
            if (oldProps != null) Object.DestroyImmediate(oldProps.gameObject);
            ApartmentWalkBounds25D lb = root.GetComponent<ApartmentWalkBounds25D>();
            if (lb != null) lb.enabled = false;

            ModularCityMap25D m = root.GetComponent<ModularCityMap25D>();
            if (m == null) m = root.AddComponent<ModularCityMap25D>();
            SerializedObject so = new SerializedObject(m);
            so.FindProperty("preset").enumValueIndex = (int)preset;
            so.FindProperty("spriteMaterial").objectReferenceValue = spriteMat;
            so.FindProperty("floorSidewalk").objectReferenceValue = fSidewalk;
            so.FindProperty("floorTactile").objectReferenceValue = fTactile;
            so.FindProperty("floorAsphalt0").objectReferenceValue = fAsph0;
            so.FindProperty("floorAsphalt1").objectReferenceValue = fAsph1;
            so.FindProperty("floorCrosswalk").objectReferenceValue = fCross;
            so.FindProperty("floorLaneDash").objectReferenceValue = fLane;
            so.FindProperty("floorGrass0").objectReferenceValue = fGrass0;
            so.FindProperty("floorGrass1").objectReferenceValue = fGrass1;
            so.FindProperty("floorParkPath").objectReferenceValue = fPath;
            so.FindProperty("floorRoofTerra").objectReferenceValue = fRoofT;
            so.FindProperty("floorRoofConcrete").objectReferenceValue = fRoofC;
            so.FindProperty("floorGoldMarble0").objectReferenceValue = fGold0;
            so.FindProperty("floorGoldMarble1").objectReferenceValue = fGold1;
            so.FindProperty("floorGoldBorder").objectReferenceValue = fGoldB;
            so.FindProperty("wallPlainSE").objectReferenceValue = wPlainSE;
            so.FindProperty("wallPlainSW").objectReferenceValue = wPlainSW;
            so.FindProperty("wallWindowSW").objectReferenceValue = wWinSW;
            so.FindProperty("wallWindowSE").objectReferenceValue = wWinSE;
            so.FindProperty("wallLowSE").objectReferenceValue = wLowSE;
            so.FindProperty("wallLowSW").objectReferenceValue = wLowSW;
            so.FindProperty("railingSE").objectReferenceValue = rSE;
            so.FindProperty("railingSW").objectReferenceValue = rSW;
            so.FindProperty("doorGlassSE").objectReferenceValue = dGlassSE;
            so.FindProperty("doorGlassSW").objectReferenceValue = dGlassSW;
            so.FindProperty("doorExitSW").objectReferenceValue = dExitSW;
            so.FindProperty("goldWallSE").objectReferenceValue = wGoldSE;
            so.FindProperty("goldWallSW").objectReferenceValue = wGoldSW;
            so.FindProperty("goldDoorSE").objectReferenceValue = dGoldSE;
            so.FindProperty("awningBlueSE").objectReferenceValue = awningBlueSE;
            so.FindProperty("awningGoldSW").objectReferenceValue = awningGoldSW;
            so.FindProperty("propDoormat").objectReferenceValue = pDoormat;
            so.FindProperty("propPlant").objectReferenceValue = pPlant;
            so.FindProperty("propBench").objectReferenceValue = pBench;
            so.FindProperty("propWaterDispenser").objectReferenceValue = pWater;
            so.FindProperty("propDryingRack").objectReferenceValue = pDrying;
            so.FindProperty("propPlanterBox").objectReferenceValue = pPlanter;
            so.FindProperty("propRedSnackRack").objectReferenceValue = pSnackRack;
            so.FindProperty("propBoxes").objectReferenceValue = pBoxes;
            so.FindProperty("propGoldCounter").objectReferenceValue = pGoldCounter;
            so.FindProperty("propGoldCabinet").objectReferenceValue = pGoldCabinet;
            so.FindProperty("propGoldSafe").objectReferenceValue = pGoldSafe;
            so.FindProperty("propGoldAltar").objectReferenceValue = pGoldAltar;
            so.FindProperty("propGoldBenchRed").objectReferenceValue = pGoldBench;
            so.FindProperty("propGoldStoolRed").objectReferenceValue = pGoldStool;
            so.FindProperty("propCityTree").objectReferenceValue = pTree;
            so.FindProperty("propCityLamp").objectReferenceValue = pLamp;
            so.FindProperty("propTeaStall").objectReferenceValue = pTea;
            so.FindProperty("propScooter").objectReferenceValue = pScooter;
            so.FindProperty("propGuardBooth").objectReferenceValue = pGuard;
            so.FindProperty("propTrashGreen").objectReferenceValue = pTrash;
            so.FindProperty("propFountain").objectReferenceValue = pFountain;
            so.FindProperty("propBush").objectReferenceValue = pBush;
            so.FindProperty("propWaterTank").objectReferenceValue = pTank;
            so.FindProperty("propSolarHeater").objectReferenceValue = pSolar;
            so.FindProperty("propAcUnit").objectReferenceValue = pAc;
            so.FindProperty("propVegBox").objectReferenceValue = pVeg;
            so.FindProperty("bldgAptSW").objectReferenceValue = bApt;
            so.FindProperty("bldgLobbySW").objectReferenceValue = bLobby;
            so.FindProperty("bldgCafeSW").objectReferenceValue = bCafe;
            so.FindProperty("bldgGoldSW").objectReferenceValue = bGold;
            so.FindProperty("bldgStoreSW").objectReferenceValue = bStore;
            so.FindProperty("bldgGymSW").objectReferenceValue = bGym;
            so.FindProperty("bldgOfficeSW").objectReferenceValue = bOffice;
            so.FindProperty("propBusStop").objectReferenceValue = pBusStop;
            so.FindProperty("propBobaCart").objectReferenceValue = pBobaCart;
            so.FindProperty("propFlowerBed").objectReferenceValue = pFlowerBed;
            so.FindProperty("propMenuStand").objectReferenceValue = pMenuStand;
            so.FindProperty("propTrafficLight").objectReferenceValue = pTraffic;
            so.FindProperty("propElectricPole").objectReferenceValue = pElecPole;
            so.FindProperty("propVending").objectReferenceValue = pVending;
            so.FindProperty("propCafeSet").objectReferenceValue = pCafeSet;
            so.FindProperty("propBougainvillea").objectReferenceValue = pBoug;
            so.FindProperty("propCitrusPot").objectReferenceValue = pCitrus;
            so.FindProperty("propPotCluster").objectReferenceValue = pPotCluster;
            so.FindProperty("propPergola").objectReferenceValue = pPergola;
            so.FindProperty("propTrellisHedge").objectReferenceValue = pTrellis;
            so.FindProperty("propTallTree").objectReferenceValue = pTallTree;
            so.ApplyModifiedPropertiesWithoutUndo();
            m.BuildMap();
            return m;
        }

        ModularCityMap25D goldMap = BuildPreset("GoldShopRoot", "GoldShop_BG", ModularCityMap25D.MapPreset.GoldShop);
        ModularCityMap25D roofMap = BuildPreset("RooftopRoot", "Rooftop_BG", ModularCityMap25D.MapPreset.Rooftop);
        ModularCityMap25D streetMap = BuildPreset("StreetRoot", "Street_BG", ModularCityMap25D.MapPreset.Street);
        ModularCityMap25D nbMap = BuildPreset("NeighborhoodRoot", "Neighborhood_BG", ModularCityMap25D.MapPreset.Neighborhood);
        ModularCityMap25D gymStMap = BuildPreset("GymStreetRoot", "GymStreet_BG", ModularCityMap25D.MapPreset.GymStreet);
        ModularCityMap25D parkMap = BuildPreset("ParkRoot", "Park_BG", ModularCityMap25D.MapPreset.Park);
        ModularCityMap25D eastMap = BuildPreset("EastStreetRoot", "EastStreet_BG", ModularCityMap25D.MapPreset.EastStreet);

        // Re-anchor NPCs & parked motorcycle
        PlaceStaticNpc("GoldShopRoot", "GoldShopOwner_NPC", goldMap != null ? goldMap.GoldOwnerNpcLocal : Vector2.zero, 0.64f);
        PlaceStaticNpc("RooftopRoot", "Yuna_NPC", roofMap != null ? roofMap.YunaNpcLocal : Vector2.zero, 0.64f);
        PlaceStaticNpc("StreetRoot", "StreetGirl_NPC", streetMap != null ? streetMap.PeronaNpcLocal : Vector2.zero, 0.56f);
        PlaceStaticNpc("GymStreetRoot", "CatGirl_NPC", gymStMap != null ? gymStMap.CatGirlNpcLocal : Vector2.zero, 0.56f);

        // Re-anchor CruiserBike_Parked on StreetRoot
        if (streetMap != null)
        {
            GameObject stRoot = FindByNameInScene("StreetRoot");
            Transform bikeTf = stRoot != null ? stRoot.transform.Find("CruiserBike_Parked") : null;
            if (bikeTf != null)
            {
                Vector2 bp = streetMap.StreetBikeSpawnLocal;
                bikeTf.localPosition = new Vector3(bp.x, bp.y, 0f);
                bikeTf.localScale = Vector3.one * 0.40f;
                MotorcycleRide25D ride = bikeTf.GetComponent<MotorcycleRide25D>();
                if (ride != null)
                {
                    SerializedObject rSo = new SerializedObject(ride);
                    rSo.FindProperty("cityMap").objectReferenceValue = streetMap;
                    rSo.FindProperty("streetBounds").objectReferenceValue = null;
                    rSo.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        // Rewire Sagiri patrol & Hibari follower on NeighborhoodRoot
        if (nbMap != null)
        {
            GameObject nbRoot = FindByNameInScene("NeighborhoodRoot");
            Transform sagiriTf = nbRoot != null ? nbRoot.transform.Find("Sagiri_NPC") : null;
            Transform hibariTf = nbRoot != null ? nbRoot.transform.Find("Hibari_NPC") : null;
            Vector2[] wps = nbMap.SagiriPatrolLocal;
            if (sagiriTf != null && wps != null && wps.Length > 0)
            {
                sagiriTf.localPosition = new Vector3(wps[0].x, wps[0].y, 0f);
                sagiriTf.localScale = Vector3.one * 0.56f;
                GymPatrolNPC25D p = sagiriTf.GetComponent<GymPatrolNPC25D>();
                if (p != null)
                {
                    SerializedObject pSo = new SerializedObject(p);
                    pSo.FindProperty("walkBounds").objectReferenceValue = null;
                    SerializedProperty arr = pSo.FindProperty("waypointsLocal");
                    arr.arraySize = wps.Length;
                    for (int i = 0; i < wps.Length; i++) arr.GetArrayElementAtIndex(i).vector2Value = wps[i];
                    pSo.ApplyModifiedPropertiesWithoutUndo();
                    p.UpdateDepthSort();
                }
            }
            if (hibariTf != null && wps != null && wps.Length > 0)
            {
                Vector2 hp = wps[0] + new Vector2(-0.55f, 0.25f);
                hibariTf.localPosition = new Vector3(hp.x, hp.y, 0f);
                hibariTf.localScale = Vector3.one * 0.52f;
            }
        }

        // Wire ZoneTransitionManager25D + attach WeatherRain25D!
        ZoneTransitionManager25D zm = Object.FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        if (zm != null)
        {
            SerializedObject zmSo = new SerializedObject(zm);
            zmSo.FindProperty("goldShopMap").objectReferenceValue = goldMap;
            zmSo.FindProperty("rooftopMap").objectReferenceValue = roofMap;
            zmSo.FindProperty("streetMap").objectReferenceValue = streetMap;
            zmSo.FindProperty("neighborhoodMap").objectReferenceValue = nbMap;
            zmSo.FindProperty("gymStreetMap").objectReferenceValue = gymStMap;
            zmSo.FindProperty("parkMap").objectReferenceValue = parkMap;
            zmSo.FindProperty("eastStreetMap").objectReferenceValue = eastMap;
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

        Debug.Log("[SetupGoldShopAndCity] Rebuilt GoldShop, Rooftop, Street, Neighborhood, GymStreet, Park, EastStreet + enabled WeatherRain25D.");
    }

    private static void PlaceStaticNpc(string rootName, string npcName, Vector2 pos, float scale)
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
