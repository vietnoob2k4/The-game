using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Single unified atomic builder that upgrades ALL 9 remaining real-world zones
/// to 100% authentic Nano Banana / official game pixel-art 2:1 isometric tilemaps:
///   - GoldShopRoot (14x10, official GoldShopTilemap.png)
///   - RooftopRoot (16x10, lush AI sky-garden with pergola, bougainvillea, ficus, citrus, trellis)
///   - StreetRoot (20x10, full 3D AI Vietnamese street block + bus stop + coffee cart + traffic light)
///   - NeighborhoodRoot (20x11, Gold Shop + Tiệm Tạp Hóa + cafe block)
///   - GymStreetRoot (20x10, dark-charcoal LED Fitness Center block)
///   - ParkRoot (22x13, octagonal gazebo + stone fountain + lotus pond + fitness bars)
///   - EastStreetRoot (20x10, 3-story glass curtain-wall office towers)
///   - GroceryStoreRoot (14x10, authentic AI Vietnamese tiệm tạp hóa)
///   - CompanyOfficeRoot (24x15, authentic AI modern tech startup office)
/// Preserves MainHouse, Hallway, GymInterior, FantasiaHouse, FantasiaForest, FantasiaCave,
/// all NPC names/shops/drawers, motorcycle riding, and WeatherRain25D outdoor rain!
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupPixelWorldV2
{
    private const string MarkerPath = "Library/SetupPixelWorldV2.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string MainTiles = "Assets/Sprites/MainHouseTiles";
    private const string HallTiles = "Assets/Sprites/HallwayTiles";
    private const string GymTiles = "Assets/Sprites/GymInteriorTiles";
    private const string GoldTiles = "Assets/Sprites/GoldShopTiles";
    private const string CityTiles = "Assets/Sprites/CityStreetTiles";
    private const string StoreTiles = "Assets/Sprites/GroceryStoreTiles";
    private const string OffTiles = "Assets/Sprites/CompanyOfficeTiles";

    static SetupPixelWorldV2()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Pixel World V2 (All AI Pixel Art Maps)")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    private static void RunSetup(bool silent)
    {
        if (!Directory.Exists(CityTiles) || !Directory.Exists(StoreTiles) || !Directory.Exists(OffTiles) || !Directory.Exists(GoldTiles))
        {
            if (!silent) Debug.LogError("[SetupPixelWorldV2] Missing one or more pixel tile directories.");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        // -------- Shared authentic MainHouse / Hallway / Gym pixel art --------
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
        Sprite dGymGlassSE = AssetDatabase.LoadAssetAtPath<Sprite>($"{GymTiles}/gym_door_glass_se.png");
        if (dGymGlassSE == null) dGymGlassSE = dGlassSE;
        Sprite dExitSW = AssetDatabase.LoadAssetAtPath<Sprite>($"{HallTiles}/hw_door_exit_sw.png");
        Sprite pDoormat = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/prop_doormat.png");
        Sprite pPlant = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/prop_plant_monstera.png");
        Sprite pPlanter = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/prop_planter_box.png");
        Sprite pBoxes = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/prop_boxes.png");
        Sprite pBench = AssetDatabase.LoadAssetAtPath<Sprite>($"{HallTiles}/hw_bench.png");
        Sprite pWater = AssetDatabase.LoadAssetAtPath<Sprite>($"{GymTiles}/gym_water_dispenser.png");
        Sprite pFridgeHome = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/prop_fridge.png");
        Sprite pDiningTable = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/prop_dining_table.png");
        Sprite pCoffeeTable = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/prop_coffee_table.png");
        Sprite mFloorLiving0 = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/floor_living_0.png");
        Sprite mFloorLiving1 = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/floor_living_1.png");
        Sprite mFloorKitchen0 = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/floor_kitchen_0.png");

        // -------- GoldShopTiles (official GoldShopTilemap.png pixel art!) --------
        Sprite fGold0 = Cfg($"{GoldTiles}/gold_floor_marble_0.png", new Vector2(0.5f, 0.6f));
        Sprite fGold1 = Cfg($"{GoldTiles}/gold_floor_marble_1.png", new Vector2(0.5f, 0.6f));
        Sprite fGoldB = Cfg($"{GoldTiles}/gold_floor_border.png", new Vector2(0.5f, 0.6f));
        Sprite fGoldM = Cfg($"{GoldTiles}/gold_floor_medallion.png", new Vector2(0.5f, 0.6f));
        Sprite wGoldSE = Cfg($"{GoldTiles}/gold_wall_se.png", new Vector2(0.5f, 0.1816f));
        Sprite wGoldSW = Cfg($"{GoldTiles}/gold_wall_sw.png", new Vector2(0.5f, 0.1816f));
        Sprite dGoldSE = Cfg($"{GoldTiles}/gold_door_se.png", new Vector2(0.5f, 0.1809f));
        Sprite pGoldCntL = Cfg($"{GoldTiles}/gold_counter_L.png", new Vector2(0.5f, 0.20f));
        Sprite pGoldCnt = Cfg($"{GoldTiles}/gold_counter.png", new Vector2(0.5f, 0.22f));
        Sprite pGoldCab1 = Cfg($"{GoldTiles}/gold_cabinet_1.png", new Vector2(0.5f, 0.14f));
        Sprite pGoldCab2 = Cfg($"{GoldTiles}/gold_cabinet_2.png", new Vector2(0.5f, 0.14f));
        Sprite pGoldCash = Cfg($"{GoldTiles}/gold_cashier.png", new Vector2(0.5f, 0.20f));
        Sprite pGoldSafe = Cfg($"{GoldTiles}/gold_safe.png", new Vector2(0.5f, 0.16f));
        Sprite pGoldAltar = Cfg($"{GoldTiles}/gold_altar.png", new Vector2(0.5f, 0.14f));
        Sprite pGoldBench = Cfg($"{GoldTiles}/gold_bench_red.png", new Vector2(0.5f, 0.22f));
        Sprite pGoldStool = Cfg($"{GoldTiles}/gold_stool_red.png", new Vector2(0.5f, 0.18f));
        Sprite pGoldTree = Cfg($"{GoldTiles}/gold_tree_ribbon.png", new Vector2(0.5f, 0.10f));
        Sprite pGoldWater = Cfg($"{GoldTiles}/gold_water.png", new Vector2(0.5f, 0.12f));
        Sprite pGoldAc = Cfg($"{GoldTiles}/gold_ac.png", new Vector2(0.5f, 0.50f));
        Sprite pGoldClock = Cfg($"{GoldTiles}/gold_clock.png", new Vector2(0.5f, 0.50f));
        Sprite pGoldScroll = Cfg($"{GoldTiles}/gold_scroll_red.png", new Vector2(0.5f, 0.85f));
        Sprite pGoldCharm = Cfg($"{GoldTiles}/gold_charm_1.png", new Vector2(0.5f, 0.85f));
        Sprite pGoldExt = Cfg($"{GoldTiles}/gold_extinguisher.png", new Vector2(0.5f, 0.10f));

        // -------- CityStreetTiles (brand-new AI pixel art!) --------
        Sprite fSide = Cfg($"{CityTiles}/city_sidewalk.png", new Vector2(0.5f, 0.6f));
        Sprite fSideAlt = Cfg($"{CityTiles}/city_sidewalk_alt.png", new Vector2(0.5f, 0.6f));
        Sprite fAsph0 = Cfg($"{CityTiles}/city_asphalt_0.png", new Vector2(0.5f, 0.6f));
        Sprite fAsph1 = Cfg($"{CityTiles}/city_asphalt_1.png", new Vector2(0.5f, 0.6f));
        Sprite fLane = Cfg($"{CityTiles}/city_lane_dash.png", new Vector2(0.5f, 0.6f));
        Sprite fCross = Cfg($"{CityTiles}/city_crosswalk.png", new Vector2(0.5f, 0.6f));
        Sprite fGrass0 = Cfg($"{CityTiles}/city_grass_0.png", new Vector2(0.5f, 0.6f));
        Sprite fGrass1 = Cfg($"{CityTiles}/city_grass_1.png", new Vector2(0.5f, 0.6f));
        Sprite fPath = Cfg($"{CityTiles}/city_park_path.png", new Vector2(0.5f, 0.6f));
        Sprite fRoofT = Cfg($"{CityTiles}/roof_terracotta.png", new Vector2(0.5f, 0.6f));
        Sprite fRoofC = Cfg($"{CityTiles}/roof_concrete.png", new Vector2(0.5f, 0.6f));

        Sprite bApt = Cfg($"{CityTiles}/city_bldg_apt_sw.png", new Vector2(0.42f, 0.14f));
        Sprite bLobby = Cfg($"{CityTiles}/city_bldg_lobby_sw.png", new Vector2(0.42f, 0.14f));
        Sprite bCafe = Cfg($"{CityTiles}/city_bldg_cafe_sw.png", new Vector2(0.42f, 0.14f));
        Sprite bGold = Cfg($"{CityTiles}/city_bldg_gold_sw.png", new Vector2(0.42f, 0.14f));
        Sprite bStore = Cfg($"{CityTiles}/city_bldg_store_sw.png", new Vector2(0.42f, 0.14f));
        Sprite bGym = Cfg($"{CityTiles}/city_bldg_gym_sw.png", new Vector2(0.42f, 0.14f));
        Sprite bOffice = Cfg($"{CityTiles}/city_bldg_office_sw.png", new Vector2(0.42f, 0.13f));

        Sprite pBusStop = Cfg($"{CityTiles}/city_bus_stop.png", new Vector2(0.5f, 0.18f));
        Sprite pBoba = Cfg($"{CityTiles}/city_boba_cart.png", new Vector2(0.5f, 0.14f));
        Sprite pGuard = Cfg($"{CityTiles}/city_guard_booth.png", new Vector2(0.5f, 0.16f));
        Sprite pTree = Cfg($"{CityTiles}/city_tree.png", new Vector2(0.5f, 0.10f));
        Sprite pVending = Cfg($"{CityTiles}/city_vending.png", new Vector2(0.5f, 0.14f));
        Sprite pCafeSet = Cfg($"{CityTiles}/city_cafe_set.png", new Vector2(0.5f, 0.22f));
        Sprite pFlowerBed = Cfg($"{CityTiles}/city_flower_bed.png", new Vector2(0.5f, 0.24f));
        Sprite pTrash = Cfg($"{CityTiles}/city_trash_green.png", new Vector2(0.5f, 0.14f));
        Sprite pScooter = Cfg($"{CityTiles}/city_scooter.png", new Vector2(0.5f, 0.18f));
        Sprite pMenu = Cfg($"{CityTiles}/city_menu_stand.png", new Vector2(0.5f, 0.14f));
        Sprite pLamp = Cfg($"{CityTiles}/city_lamp.png", new Vector2(0.5f, 0.08f));
        Sprite pTraffic = Cfg($"{CityTiles}/city_traffic_light.png", new Vector2(0.5f, 0.08f));
        Sprite pElecPole = Cfg($"{CityTiles}/city_electric_pole.png", new Vector2(0.5f, 0.08f));

        Sprite pPergola = Cfg($"{CityTiles}/roof_pergola.png", new Vector2(0.5f, 0.20f));
        Sprite pBoug = Cfg($"{CityTiles}/roof_bougainvillea.png", new Vector2(0.5f, 0.11f));
        Sprite pTallTree = Cfg($"{CityTiles}/roof_tall_tree.png", new Vector2(0.5f, 0.11f));
        Sprite pCitrus = Cfg($"{CityTiles}/roof_citrus_pot.png", new Vector2(0.5f, 0.12f));
        Sprite pTrellis = Cfg($"{CityTiles}/roof_trellis_hedge.png", new Vector2(0.5f, 0.16f));
        Sprite pPotCluster = Cfg($"{CityTiles}/roof_pot_cluster.png", new Vector2(0.5f, 0.16f));
        Sprite pVeg = Cfg($"{CityTiles}/roof_veg_box.png", new Vector2(0.5f, 0.22f));
        Sprite pTank = Cfg($"{CityTiles}/roof_water_tank.png", new Vector2(0.5f, 0.18f));
        Sprite pSolar = Cfg($"{CityTiles}/roof_solar_heater.png", new Vector2(0.5f, 0.18f));
        Sprite pAc = Cfg($"{CityTiles}/roof_ac_unit.png", new Vector2(0.5f, 0.18f));
        Sprite pDrying = Cfg($"{CityTiles}/roof_drying_rack.png", new Vector2(0.5f, 0.16f));
        Sprite pRoofTea = Cfg($"{CityTiles}/roof_tea_table.png", new Vector2(0.5f, 0.26f));
        Sprite pBush = Cfg($"{CityTiles}/park_bush.png", new Vector2(0.5f, 0.20f));
        Sprite pRoofCrates = Cfg($"{CityTiles}/roof_crates.png", new Vector2(0.5f, 0.20f));

        Sprite pGazebo = Cfg($"{CityTiles}/park_gazebo.png", new Vector2(0.5f, 0.18f));
        Sprite pFountain = Cfg($"{CityTiles}/park_fountain.png", new Vector2(0.5f, 0.24f));
        Sprite pLotus = Cfg($"{CityTiles}/park_lotus_pond.png", new Vector2(0.5f, 0.34f));
        Sprite pFitness = Cfg($"{CityTiles}/park_fitness.png", new Vector2(0.5f, 0.14f));
        Sprite pParkBench = Cfg($"{CityTiles}/park_bench.png", new Vector2(0.5f, 0.18f));
        Sprite pParkHedge = Cfg($"{CityTiles}/park_hedge.png", new Vector2(0.5f, 0.22f));

        // -------- GroceryStoreTiles (brand-new AI pixel art!) --------
        Sprite gsSide = Cfg($"{StoreTiles}/gs_floor_sidewalk.png", new Vector2(0.5f, 0.6f));
        Sprite gsTact = Cfg($"{StoreTiles}/gs_floor_tactile.png", new Vector2(0.5f, 0.6f));
        Sprite gsShop0 = Cfg($"{StoreTiles}/gs_floor_shop_0.png", new Vector2(0.5f, 0.6f));
        Sprite gsShop1 = Cfg($"{StoreTiles}/gs_floor_shop_1.png", new Vector2(0.5f, 0.6f));
        Sprite gsAwning = Cfg($"{StoreTiles}/gs_awning_se.png", new Vector2(0.5f, 0.5f));
        Sprite gsShelf = Cfg($"{StoreTiles}/gs_shelf_tall.png", new Vector2(0.5f, 0.16f));
        Sprite gsGondola = Cfg($"{StoreTiles}/gs_gondola_low.png", new Vector2(0.5f, 0.22f));
        Sprite gsFridge = Cfg($"{StoreTiles}/gs_drink_fridge.png", new Vector2(0.5f, 0.13f));
        Sprite gsCheckout = Cfg($"{StoreTiles}/gs_checkout_counter.png", new Vector2(0.5f, 0.20f));
        Sprite gsSnack = Cfg($"{StoreTiles}/gs_red_snack_rack.png", new Vector2(0.5f, 0.14f));
        Sprite gsRice = Cfg($"{StoreTiles}/gs_rice_sacks.png", new Vector2(0.5f, 0.20f));
        Sprite gsCrates = Cfg($"{StoreTiles}/gs_beverage_crates.png", new Vector2(0.5f, 0.16f));
        Sprite gsStool = Cfg($"{StoreTiles}/gs_blue_stool.png", new Vector2(0.5f, 0.18f));

        // -------- CompanyOfficeTiles (brand-new AI pixel art!) --------
        Sprite ofCarp0 = Cfg($"{OffTiles}/office_floor_carpet_0.png", new Vector2(0.5f, 0.6f));
        Sprite ofCarp1 = Cfg($"{OffTiles}/office_floor_carpet_1.png", new Vector2(0.5f, 0.6f));
        Sprite ofSrvFl = Cfg($"{OffTiles}/office_floor_server.png", new Vector2(0.5f, 0.6f));
        Sprite ofWood0 = Cfg($"{OffTiles}/office_floor_wood_0.png", new Vector2(0.5f, 0.6f));
        Sprite ofWood1 = Cfg($"{OffTiles}/office_floor_wood_1.png", new Vector2(0.5f, 0.6f));
        Sprite ofGlassSW = Cfg($"{OffTiles}/office_wall_glass_sw.png", new Vector2(0.5f, 0.16f));
        Sprite ofGlassSE = Cfg($"{OffTiles}/office_wall_glass_se.png", new Vector2(0.5f, 0.16f));
        Sprite ofPod = Cfg($"{OffTiles}/office_desk_pod.png", new Vector2(0.5f, 0.24f));
        Sprite ofConf = Cfg($"{OffTiles}/office_conference_table.png", new Vector2(0.5f, 0.28f));
        Sprite ofRecep = Cfg($"{OffTiles}/office_reception_desk.png", new Vector2(0.5f, 0.22f));
        Sprite ofBoard = Cfg($"{OffTiles}/office_whiteboard.png", new Vector2(0.5f, 0.14f));
        Sprite ofSrv = Cfg($"{OffTiles}/office_server_rack.png", new Vector2(0.5f, 0.14f));
        Sprite ofPrint = Cfg($"{OffTiles}/office_printer.png", new Vector2(0.5f, 0.18f));
        Sprite ofFile = Cfg($"{OffTiles}/office_filing_cabinet.png", new Vector2(0.5f, 0.14f));
        Sprite ofShelf = Cfg($"{OffTiles}/office_storage_shelf.png", new Vector2(0.5f, 0.14f));
        Sprite ofPantry = Cfg($"{OffTiles}/office_pantry.png", new Vector2(0.5f, 0.16f));
        Sprite ofSofa = Cfg($"{OffTiles}/office_sofa.png", new Vector2(0.5f, 0.24f));
        Sprite ofTrash = Cfg($"{OffTiles}/office_trash_trio.png", new Vector2(0.5f, 0.18f));
        Sprite ofChair = Cfg($"{OffTiles}/office_chair.png", new Vector2(0.5f, 0.16f));
        Sprite ofAc = Cfg($"{OffTiles}/office_ac_tower.png", new Vector2(0.5f, 0.12f));

        // 1. Rebuild all 7 ModularCityMap25D presets
        ModularCityMap25D BuildCity(string rootName, string bgName, ModularCityMap25D.MapPreset preset)
        {
            GameObject root = FindByNameInScene(rootName);
            if (root == null) return null;
            Transform oldBg = root.transform.Find(bgName);
            if (oldBg != null) Object.DestroyImmediate(oldBg.gameObject);
            Transform oldProps = root.transform.Find("Props");
            if (oldProps != null) Object.DestroyImmediate(oldProps.gameObject);
            ApartmentWalkBounds25D lb = root.GetComponent<ApartmentWalkBounds25D>();
            if (lb != null) lb.enabled = false;

            ModularCityMap25D m = root.GetComponent<ModularCityMap25D>();
            if (m == null) m = root.AddComponent<ModularCityMap25D>();
            SerializedObject so = new SerializedObject(m);
            so.FindProperty("preset").enumValueIndex = (int)preset;
            so.FindProperty("spriteMaterial").objectReferenceValue = spriteMat;
            so.FindProperty("floorSidewalk").objectReferenceValue = fSide;
            so.FindProperty("floorSidewalkAlt").objectReferenceValue = fSideAlt;
            so.FindProperty("floorTactile").objectReferenceValue = gsTact;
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
            so.FindProperty("floorGoldMedallion").objectReferenceValue = fGoldM;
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
            so.FindProperty("awningBlueSE").objectReferenceValue = gsAwning;
            so.FindProperty("propDoormat").objectReferenceValue = pDoormat;
            so.FindProperty("propPlant").objectReferenceValue = preset == ModularCityMap25D.MapPreset.GoldShop ? pGoldTree : pPlant;
            so.FindProperty("propBench").objectReferenceValue = pBench;
            so.FindProperty("propWaterDispenser").objectReferenceValue = preset == ModularCityMap25D.MapPreset.GoldShop ? pGoldWater : pWater;
            so.FindProperty("propDryingRack").objectReferenceValue = pDrying;
            so.FindProperty("propPlanterBox").objectReferenceValue = pPlanter;
            so.FindProperty("propRedSnackRack").objectReferenceValue = gsSnack;
            so.FindProperty("propBoxes").objectReferenceValue = pBoxes;
            so.FindProperty("propGoldCounter").objectReferenceValue = pGoldCnt;
            so.FindProperty("propGoldCounterL").objectReferenceValue = pGoldCntL;
            so.FindProperty("propGoldCabinet").objectReferenceValue = pGoldCab1;
            so.FindProperty("propGoldCabinet2").objectReferenceValue = pGoldCab2;
            so.FindProperty("propGoldCashier").objectReferenceValue = pGoldCash;
            so.FindProperty("propGoldSafe").objectReferenceValue = pGoldSafe;
            so.FindProperty("propGoldAltar").objectReferenceValue = pGoldAltar;
            so.FindProperty("propGoldBenchRed").objectReferenceValue = pGoldBench;
            so.FindProperty("propGoldStoolRed").objectReferenceValue = pGoldStool;
            so.FindProperty("propGoldAc").objectReferenceValue = pGoldAc;
            so.FindProperty("propGoldClock").objectReferenceValue = pGoldClock;
            so.FindProperty("propGoldScroll").objectReferenceValue = pGoldScroll;
            so.FindProperty("propGoldCharm").objectReferenceValue = pGoldCharm;
            so.FindProperty("propGoldExtinguisher").objectReferenceValue = pGoldExt;
            so.FindProperty("propCityTree").objectReferenceValue = pTree;
            so.FindProperty("propCityLamp").objectReferenceValue = pLamp;
            so.FindProperty("propTeaStall").objectReferenceValue = pRoofTea;
            so.FindProperty("propScooter").objectReferenceValue = pScooter;
            so.FindProperty("propGuardBooth").objectReferenceValue = pGuard;
            so.FindProperty("propTrashGreen").objectReferenceValue = pTrash;
            so.FindProperty("propFountain").objectReferenceValue = pFountain;
            so.FindProperty("propGazebo").objectReferenceValue = pGazebo;
            so.FindProperty("propLotusPond").objectReferenceValue = pLotus;
            so.FindProperty("propFitness").objectReferenceValue = pFitness;
            so.FindProperty("propParkBench").objectReferenceValue = pParkBench;
            so.FindProperty("propParkHedge").objectReferenceValue = pParkHedge;
            so.FindProperty("propBush").objectReferenceValue = pBush;
            so.FindProperty("propWaterTank").objectReferenceValue = pTank;
            so.FindProperty("propSolarHeater").objectReferenceValue = pSolar;
            so.FindProperty("propAcUnit").objectReferenceValue = pAc;
            so.FindProperty("propVegBox").objectReferenceValue = pVeg;
            so.FindProperty("propRoofTeaTable").objectReferenceValue = pRoofTea;
            so.FindProperty("propRoofCrates").objectReferenceValue = pRoofCrates;
            so.FindProperty("bldgAptSW").objectReferenceValue = bApt;
            so.FindProperty("bldgLobbySW").objectReferenceValue = bLobby;
            so.FindProperty("bldgCafeSW").objectReferenceValue = bCafe;
            so.FindProperty("bldgGoldSW").objectReferenceValue = bGold;
            so.FindProperty("bldgStoreSW").objectReferenceValue = bStore;
            so.FindProperty("bldgGymSW").objectReferenceValue = bGym;
            so.FindProperty("bldgOfficeSW").objectReferenceValue = bOffice;
            so.FindProperty("propBusStop").objectReferenceValue = pBusStop;
            so.FindProperty("propBobaCart").objectReferenceValue = pBoba;
            so.FindProperty("propFlowerBed").objectReferenceValue = pFlowerBed;
            so.FindProperty("propMenuStand").objectReferenceValue = pMenu;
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

        ModularCityMap25D goldMap = BuildCity("GoldShopRoot", "GoldShop_BG", ModularCityMap25D.MapPreset.GoldShop);
        ModularCityMap25D roofMap = BuildCity("RooftopRoot", "Rooftop_BG", ModularCityMap25D.MapPreset.Rooftop);
        ModularCityMap25D streetMap = BuildCity("StreetRoot", "Street_BG", ModularCityMap25D.MapPreset.Street);
        ModularCityMap25D nbMap = BuildCity("NeighborhoodRoot", "Neighborhood_BG", ModularCityMap25D.MapPreset.Neighborhood);
        ModularCityMap25D gymStMap = BuildCity("GymStreetRoot", "GymStreet_BG", ModularCityMap25D.MapPreset.GymStreet);
        ModularCityMap25D parkMap = BuildCity("ParkRoot", "Park_BG", ModularCityMap25D.MapPreset.Park);
        ModularCityMap25D eastMap = BuildCity("EastStreetRoot", "EastStreet_BG", ModularCityMap25D.MapPreset.EastStreet);

        // 2. Rebuild GroceryStoreRoot (14x10 authentic AI pixel art!)
        GroceryStoreMap25D groceryMap = null;
        GameObject gsRoot = FindByNameInScene("GroceryStoreRoot");
        if (gsRoot != null)
        {
            Transform bg = gsRoot.transform.Find("GroceryStore_BG"); if (bg != null) Object.DestroyImmediate(bg.gameObject);
            Transform pr = gsRoot.transform.Find("Props"); if (pr != null) Object.DestroyImmediate(pr.gameObject);
            ApartmentWalkBounds25D lb = gsRoot.GetComponent<ApartmentWalkBounds25D>(); if (lb != null) lb.enabled = false;
            groceryMap = gsRoot.GetComponent<GroceryStoreMap25D>();
            if (groceryMap == null) groceryMap = gsRoot.AddComponent<GroceryStoreMap25D>();
            SerializedObject so = new SerializedObject(groceryMap);
            so.FindProperty("spriteMaterial").objectReferenceValue = spriteMat;
            so.FindProperty("floorSidewalk").objectReferenceValue = gsSide;
            so.FindProperty("floorTactile").objectReferenceValue = gsTact;
            so.FindProperty("floorShop0").objectReferenceValue = gsShop0;
            so.FindProperty("floorShop1").objectReferenceValue = gsShop1;
            so.FindProperty("wallPlainSW").objectReferenceValue = wPlainSW;
            so.FindProperty("wallWindowSW").objectReferenceValue = wWinSW;
            so.FindProperty("wallNoticeSW").objectReferenceValue = wPlainSW;
            so.FindProperty("wallSachetsSW").objectReferenceValue = wPlainSW;
            so.FindProperty("wallLowSE").objectReferenceValue = wLowSE;
            so.FindProperty("awningSE").objectReferenceValue = gsAwning;
            so.FindProperty("propDoormat").objectReferenceValue = pDoormat;
            so.FindProperty("propPlant").objectReferenceValue = pPlant;
            so.FindProperty("propBoxes").objectReferenceValue = pBoxes;
            so.FindProperty("propWaterDispenser").objectReferenceValue = pWater;
            so.FindProperty("propShelfTall").objectReferenceValue = gsShelf;
            so.FindProperty("propGondolaLow").objectReferenceValue = gsGondola;
            so.FindProperty("propDrinkFridge").objectReferenceValue = gsFridge;
            so.FindProperty("propCheckoutCounter").objectReferenceValue = gsCheckout;
            so.FindProperty("propRedSnackRack").objectReferenceValue = gsSnack;
            so.FindProperty("propRiceSacks").objectReferenceValue = gsRice;
            so.FindProperty("propBeverageCrates").objectReferenceValue = gsCrates;
            so.FindProperty("propBlueStool").objectReferenceValue = gsStool;
            so.ApplyModifiedPropertiesWithoutUndo();
            groceryMap.BuildStore();
            PlaceNpc("GroceryStoreRoot", "Shopkeeper_NPC", groceryMap.ShopkeeperNpcLocal, 0.66f);
        }

        // 3. Rebuild CompanyOfficeRoot (24x15 authentic AI pixel art!)
        CompanyOfficeMap25D officeMap = null;
        GameObject ofRoot = FindByNameInScene("CompanyOfficeRoot");
        if (ofRoot != null)
        {
            Transform bg = ofRoot.transform.Find("CompanyOffice_BG"); if (bg != null) Object.DestroyImmediate(bg.gameObject);
            Transform pr = ofRoot.transform.Find("Props"); if (pr != null) Object.DestroyImmediate(pr.gameObject);
            ApartmentWalkBounds25D lb = ofRoot.GetComponent<ApartmentWalkBounds25D>(); if (lb != null) lb.enabled = false;
            officeMap = ofRoot.GetComponent<CompanyOfficeMap25D>();
            if (officeMap == null) officeMap = ofRoot.AddComponent<CompanyOfficeMap25D>();
            SerializedObject so = new SerializedObject(officeMap);
            so.FindProperty("spriteMaterial").objectReferenceValue = spriteMat;
            so.FindProperty("floorWood0").objectReferenceValue = ofWood0;
            so.FindProperty("floorWood1").objectReferenceValue = ofWood1;
            so.FindProperty("floorLiving0").objectReferenceValue = mFloorLiving0;
            so.FindProperty("floorLiving1").objectReferenceValue = mFloorLiving1;
            so.FindProperty("floorKitchen0").objectReferenceValue = mFloorKitchen0;
            so.FindProperty("floorCarpet0").objectReferenceValue = ofCarp0;
            so.FindProperty("floorCarpet1").objectReferenceValue = ofCarp1;
            so.FindProperty("floorServer").objectReferenceValue = ofSrvFl;
            so.FindProperty("wallPlainSE").objectReferenceValue = wPlainSE;
            so.FindProperty("wallPlainSW").objectReferenceValue = wPlainSW;
            so.FindProperty("wallWindowSE").objectReferenceValue = wWinSE;
            so.FindProperty("wallWindowSW").objectReferenceValue = wWinSW;
            so.FindProperty("wallLowSE").objectReferenceValue = wLowSE;
            so.FindProperty("wallLowSW").objectReferenceValue = wLowSW;
            so.FindProperty("wallGlassDoorSE").objectReferenceValue = dGymGlassSE;
            so.FindProperty("wallGlassSE").objectReferenceValue = ofGlassSE;
            so.FindProperty("wallGlassSW").objectReferenceValue = ofGlassSW;
            so.FindProperty("wallNoticeSW").objectReferenceValue = wPlainSW;
            so.FindProperty("doorExitSW").objectReferenceValue = dExitSW;
            so.FindProperty("propDoormat").objectReferenceValue = pDoormat;
            so.FindProperty("propReceptionDesk").objectReferenceValue = ofRecep;
            so.FindProperty("propSofa").objectReferenceValue = ofSofa;
            so.FindProperty("propCoffeeTable").objectReferenceValue = pCoffeeTable;
            so.FindProperty("propWaterDispenser").objectReferenceValue = pWater;
            so.FindProperty("propWhiteboard").objectReferenceValue = ofBoard;
            so.FindProperty("propPlant").objectReferenceValue = pPlant;
            so.FindProperty("propStorageShelf").objectReferenceValue = ofShelf;
            so.FindProperty("propFilingCabinet").objectReferenceValue = ofFile;
            so.FindProperty("propPrinter").objectReferenceValue = ofPrint;
            so.FindProperty("propBoxes").objectReferenceValue = pBoxes;
            so.FindProperty("propConferenceTable").objectReferenceValue = ofConf;
            so.FindProperty("propServerRack").objectReferenceValue = ofSrv;
            so.FindProperty("propAcTower").objectReferenceValue = ofAc;
            so.FindProperty("propDevDesk").objectReferenceValue = ofPod;
            so.FindProperty("propOfficeChair").objectReferenceValue = ofChair;
            so.FindProperty("propKitchenCounter").objectReferenceValue = ofPantry;
            so.FindProperty("propFridge").objectReferenceValue = pFridgeHome;
            so.FindProperty("propDiningTable").objectReferenceValue = pDiningTable;
            so.FindProperty("propTrashTrio").objectReferenceValue = ofTrash;
            so.ApplyModifiedPropertiesWithoutUndo();
            officeMap.BuildOffice();
            RewirePatrol(ofRoot.transform, "OfficeLady_NPC", officeMap.OfficeLadyPatrolLocal, 0.56f);
            RewirePatrol(ofRoot.transform, "OfficeIntern_NPC", officeMap.OfficeInternPatrolLocal, 0.56f);
        }

        // 4. Re-anchor NPCs & drivable motorcycle on City/Gold/Rooftop maps
        PlaceNpc("GoldShopRoot", "GoldShopOwner_NPC", goldMap != null ? goldMap.GoldOwnerNpcLocal : Vector2.zero, 0.64f);
        PlaceNpc("RooftopRoot", "Yuna_NPC", roofMap != null ? roofMap.YunaNpcLocal : Vector2.zero, 0.64f);
        PlaceNpc("StreetRoot", "StreetGirl_NPC", streetMap != null ? streetMap.PeronaNpcLocal : Vector2.zero, 0.56f);
        PlaceNpc("GymStreetRoot", "CatGirl_NPC", gymStMap != null ? gymStMap.CatGirlNpcLocal : Vector2.zero, 0.56f);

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

        if (nbMap != null)
        {
            GameObject nbRoot = FindByNameInScene("NeighborhoodRoot");
            Vector2[] wps = nbMap.SagiriPatrolLocal;
            if (nbRoot != null && wps != null && wps.Length > 0)
            {
                RewirePatrol(nbRoot.transform, "Sagiri_NPC", wps, 0.56f);
                Transform hibariTf = nbRoot.transform.Find("Hibari_NPC");
                if (hibariTf != null)
                {
                    Vector2 hp = wps[0] + new Vector2(-0.55f, 0.25f);
                    hibariTf.localPosition = new Vector3(hp.x, hp.y, 0f);
                    hibariTf.localScale = Vector3.one * 0.52f;
                }
            }
        }

        // 5. Wire ZoneTransitionManager25D + WeatherRain25D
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
            zmSo.FindProperty("groceryMap").objectReferenceValue = groceryMap;
            zmSo.FindProperty("companyOfficeMap").objectReferenceValue = officeMap;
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

        Debug.Log("[SetupPixelWorldV2] Rebuilt ALL 9 zones (GoldShop, Rooftop, Street, Neighborhood, GymStreet, Park, EastStreet, GroceryStore, CompanyOffice) with 100% authentic AI pixel art!");
    }

    private static void RewirePatrol(Transform parent, string npcName, Vector2[] localWaypoints, float scale)
    {
        Transform t = parent.Find(npcName);
        if (t == null || localWaypoints == null || localWaypoints.Length == 0) return;
        t.localPosition = new Vector3(localWaypoints[0].x, localWaypoints[0].y, 0f);
        t.localScale = Vector3.one * scale;
        GymPatrolNPC25D p = t.GetComponent<GymPatrolNPC25D>();
        if (p != null)
        {
            SerializedObject pSo = new SerializedObject(p);
            pSo.FindProperty("walkBounds").objectReferenceValue = null;
            SerializedProperty arr = pSo.FindProperty("waypointsLocal");
            arr.arraySize = localWaypoints.Length;
            for (int i = 0; i < localWaypoints.Length; i++)
                arr.GetArrayElementAtIndex(i).vector2Value = localWaypoints[i];
            pSo.ApplyModifiedPropertiesWithoutUndo();
            p.UpdateDepthSort();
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
