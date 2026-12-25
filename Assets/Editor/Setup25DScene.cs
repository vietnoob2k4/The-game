using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds the main character's complete isometric apartment (MainHouse_Full.png) with
/// pixel-aligned walkable room bounds, foreground wall/railing occluders, and the
/// animated 4-direction character inside.
/// </summary>
[InitializeOnLoad]
public static class Setup25DScene
{
    private const string MarkerPath = "Library/Setup25D_v33_office_npc2.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string MaterialsFolder = "Assets/Materials";
    private const string ApartmentSpritesFolder = "Assets/Sprites/Apartment";
    private const string OccludersFolder = "Assets/Sprites/Apartment/Occluders";
    private const string PropsManifestPath = "Assets/Sprites/Props/props_manifest.json";
    private const string ItemsSpritesFolder = "Assets/Sprites/Items";
    private const string MainHousePath = "Assets/Sprites/Apartment/MainHouse_Full.png";
    private const string HallwayPath = "Assets/Sprites/Apartment/Hallway_Full.png";
    private const string RooftopPath = "Assets/Sprites/Apartment/Rooftop_Full.png";
    private const string StreetPath = "Assets/Sprites/Apartment/Street_Full.png";
    private const string NeighborhoodPath = "Assets/Sprites/Apartment/Neighborhood_Full.png";
    private const string GroceryStorePath = "Assets/Sprites/Apartment/GroceryStore_Full.png";
    private const string GymStreetPath = "Assets/Sprites/Apartment/GymStreet_Full.png";
    private const string GymInteriorPath = "Assets/Sprites/Apartment/GymInterior_Full.png";
    private const string ParkPath = "Assets/Sprites/Apartment/Park_Full.png";
    private const string EastStreetPath = "Assets/Sprites/Apartment/EastStreet_Full.png";
    private const string CompanyOfficePath = "Assets/Sprites/Apartment/CompanyOffice_Full.png";
    private const string ShopkeeperSheetPath = "Assets/Sprites/ShopkeeperSheet.png";
    private const string GymGirlBlueSheetPath = "Assets/Sprites/GymGirlBlueSheet.png";
    private const string GymGirlBlondeSheetPath = "Assets/Sprites/GymGirlBlondeSheet.png";
    private const string GymManagerSheetPath = "Assets/Sprites/GymManagerSheet.png";
    private const string OfficeLadySheetPath = "Assets/Sprites/OfficeLadySheet.png";
    private const string OfficeInternSheetPath = "Assets/Sprites/OfficeInternSheet.png";
    private const string KnifeIconPath = "Assets/Sprites/Items/Knife_Icon.png";
    private const string PortraitBlackPath = "Assets/Sprites/Items/Portrait_Black.png";
    private const string PortraitBrownPath = "Assets/Sprites/Items/Portrait_Brown.png";
    private const string CoffeeIconPath = "Assets/Sprites/Apartment/IcedCoffee.png";
    private const string MainCharacterSheetPath = "Assets/Sprites/MainCharacterSheet.png";
    private const string BrownCharacterSheetPath = "Assets/Sprites/MainCharacterBrownSheet.png";
    private const string PunchSheetPath = "Assets/Sprites/MainCharacterPunchSheet.png";
    private const string MeleeSheetPath = "Assets/Sprites/MainCharacterMeleeSheet.png";
    private const string NeighborSheetPath = "Assets/Sprites/NeighborSheet.png";
    private const string HallwayNeighbor2SheetPath = "Assets/Sprites/HallwayNeighbor2Sheet.png";
    private const string StreetGirlSheetPath = "Assets/Sprites/StreetGirlSheet.png";
    private const string VehiclesFolder = "Assets/Sprites/Vehicles";
    private const string EnvironmentRootName = "HouseRoot";
    private const string HallwayRootName = "HallwayRoot";
    private const string RooftopRootName = "RooftopRoot";
    private const string StreetRootName = "StreetRoot";
    private const string NeighborhoodRootName = "NeighborhoodRoot";
    private const string GroceryRootName = "GroceryStoreRoot";
    private const string GymStreetRootName = "GymStreetRoot";
    private const string GymInteriorRootName = "GymInteriorRoot";
    private const string ParkRootName = "ParkRoot";
    private const string EastStreetRootName = "EastStreetRoot";
    private const string CompanyOfficeRootName = "CompanyOfficeRoot";
    private const string ZoneManagerName = "ZoneManager";
    private const string HudName = "GameHUD";
    private const string LegacyEnvName = "Environment_25D";
    private const string PlayerName = "Player";

    private const float HouseWidthPx = 1344f;
    private const float HouseHeightPx = 756f;
    private const float HousePPU = 100f;

    static Setup25DScene()
    {
        if (File.Exists(MarkerPath))
        {
            return;
        }

        EditorApplication.delayCall += RunAutoSetupOnce;
    }

    private static void RunAutoSetupOnce()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += RunAutoSetupOnce;
            return;
        }

        if (File.Exists(MarkerPath))
        {
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            return;
        }

        Directory.CreateDirectory("Library");
        File.WriteAllText(MarkerPath, "done");

        BuildDemo25DScene();
    }

    [MenuItem("Tools/2.5D Setup/Build Main House Scene")]
    public static void BuildDemo25DScene()
    {
        EnsureFolder(MaterialsFolder);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        // 1. Configure main house + hallway + rooftop + street + item icons
        Sprite mainHouseSprite = ConfigureHouseSprite(MainHousePath);
        Sprite hallwaySprite = ConfigureHouseSprite(HallwayPath);
        Sprite rooftopSprite = ConfigureHouseSprite(RooftopPath);
        Sprite streetSprite = ConfigureHouseSprite(StreetPath);
        Sprite neighborhoodSprite = ConfigureHouseSprite(NeighborhoodPath);
        Sprite grocerySprite = ConfigureHouseSprite(GroceryStorePath);
        Sprite gymStreetSprite = ConfigureHouseSprite(GymStreetPath);
        Sprite gymInteriorSprite = ConfigureHouseSprite(GymInteriorPath);
        Sprite parkSprite = ConfigureHouseSprite(ParkPath);
        Sprite eastStreetSprite = ConfigureHouseSprite(EastStreetPath);
        Sprite companyOfficeSprite = ConfigureHouseSprite(CompanyOfficePath);
        Texture2D cupNoodlesTex = ConfigureUITexture($"{ItemsSpritesFolder}/CupNoodles_Icon.png");
        Texture2D noodlePackTex = ConfigureUITexture($"{ItemsSpritesFolder}/NoodlePack_Icon.png");
        Texture2D phinCoffeeTex = ConfigureUITexture($"{ApartmentSpritesFolder}/PhinCoffee.png");
        Texture2D waterBottleTex = ConfigureUITexture($"{ItemsSpritesFolder}/WaterBottle_Icon.png");
        Texture2D banhMiTex = ConfigureUITexture($"{ItemsSpritesFolder}/BanhMi_Icon.png");
        Sprite knifeSprite = ConfigureHouseSprite(KnifeIconPath);
        Sprite knifeSE = ConfigureHeldKnifeSprite($"{ItemsSpritesFolder}/Knife_SE.png");
        Sprite knifeSW = ConfigureHeldKnifeSprite($"{ItemsSpritesFolder}/Knife_SW.png");
        Sprite knifeNE = ConfigureHeldKnifeSprite($"{ItemsSpritesFolder}/Knife_NE.png");
        Sprite knifeNW = ConfigureHeldKnifeSprite($"{ItemsSpritesFolder}/Knife_NW.png");
        Sprite bikeSE = ConfigureBottomPivotSprite($"{VehiclesFolder}/CruiserBike_SE.png", HousePPU);
        Sprite bikeSW = ConfigureBottomPivotSprite($"{VehiclesFolder}/CruiserBike_SW.png", HousePPU);
        Sprite bikeNE = ConfigureBottomPivotSprite($"{VehiclesFolder}/CruiserBike_NE.png", HousePPU);
        Sprite bikeNW = ConfigureBottomPivotSprite($"{VehiclesFolder}/CruiserBike_NW.png", HousePPU);
        Sprite mountedSE = ConfigureCustomPivotSprite($"{VehiclesFolder}/MountedBike_SE.png", HousePPU, new Vector2(0.5f, 10f / 320f));
        Sprite mountedSW = ConfigureCustomPivotSprite($"{VehiclesFolder}/MountedBike_SW.png", HousePPU, new Vector2(0.5f, 10f / 320f));
        Sprite mountedNE = ConfigureCustomPivotSprite($"{VehiclesFolder}/MountedBike_NE.png", HousePPU, new Vector2(0.5f, 10f / 320f));
        Sprite mountedNW = ConfigureCustomPivotSprite($"{VehiclesFolder}/MountedBike_NW.png", HousePPU, new Vector2(0.5f, 10f / 320f));
        Texture2D knifeTex = ConfigureUITexture(KnifeIconPath);
        Texture2D portraitBlackTex = ConfigureUITexture(PortraitBlackPath);
        Texture2D portraitBrownTex = ConfigureUITexture(PortraitBrownPath);
        Texture2D coffeeTex = ConfigureUITexture(CoffeeIconPath);

        // 2. Slice all 4 character sheets (Black Walk, Brown Jacket Walk, Unarmed Punch, Melee Swing)
        Sprite[][] blackWalk = SliceCharacterGridSheet(
            MainCharacterSheetPath, "Player", 135f, startCol: 0, frameCount: 8, cellW: 250f, cellH: 214f,
            rowRectY: new[] { 636f, 422f, 208f, 0f },
            rowPivotY: new[] { 25f / 214f, 25f / 214f, 24f / 214f, 18f / 214f });

        float[] stdRowY = { 567f, 378f, 189f, 0f };
        float[] stdPivotY = { 15f / 189f, 15f / 189f, 15f / 189f, 16f / 189f };
        Sprite[][] brownWalk = SliceCharacterGridSheet(
            BrownCharacterSheetPath, "Brown", 120f, startCol: 0, frameCount: 8, cellW: 168f, cellH: 189f,
            rowRectY: stdRowY, rowPivotY: stdPivotY);
        Sprite[][] punchFrames = SliceCharacterGridSheet(
            PunchSheetPath, "Punch", 120f, startCol: 1, frameCount: 6, cellW: 168f, cellH: 189f,
            rowRectY: stdRowY, rowPivotY: stdPivotY);
        Sprite[][] meleeFrames = SliceCharacterGridSheet(
            MeleeSheetPath, "Melee", 120f, startCol: 1, frameCount: 6, cellW: 168f, cellH: 189f,
            rowRectY: stdRowY, rowPivotY: stdPivotY);
        Sprite[][] neighborFrames = SliceCharacterGridSheet(
            NeighborSheetPath, "Neighbor", 120f, startCol: 0, frameCount: 8, cellW: 168f, cellH: 189f,
            rowRectY: stdRowY, rowPivotY: stdPivotY);
        Sprite[][] hallNeighbor2Frames = SliceCharacterGridSheet(
            HallwayNeighbor2SheetPath, "HallNeighbor2", 120f, startCol: 0, frameCount: 8, cellW: 168f, cellH: 189f,
            rowRectY: stdRowY, rowPivotY: stdPivotY);
        Sprite[][] streetGirlFrames = SliceCharacterGridSheet(
            StreetGirlSheetPath, "StreetGirl", 120f, startCol: 0, frameCount: 8, cellW: 168f, cellH: 189f,
            rowRectY: stdRowY, rowPivotY: stdPivotY);
        Sprite[][] shopkeeperFrames = SliceCharacterGridSheet(
            ShopkeeperSheetPath, "Shopkeeper", 120f, startCol: 0, frameCount: 8, cellW: 168f, cellH: 189f,
            rowRectY: stdRowY, rowPivotY: stdPivotY);
        float[] gymPivotY = { 5f / 189f, 6f / 189f, 6f / 189f, 6f / 189f };
        Sprite[][] gymBlueFrames = SliceCharacterGridSheet(
            GymGirlBlueSheetPath, "GymGirlBlue", 120f, startCol: 0, frameCount: 8, cellW: 168f, cellH: 189f,
            rowRectY: stdRowY, rowPivotY: gymPivotY);
        Sprite[][] gymBlondeFrames = SliceCharacterGridSheet(
            GymGirlBlondeSheetPath, "GymGirlBlonde", 120f, startCol: 0, frameCount: 8, cellW: 168f, cellH: 189f,
            rowRectY: stdRowY, rowPivotY: gymPivotY);
        float[] mgrPivotY = { 3f / 189f, 5f / 189f, 5f / 189f, 5f / 189f };
        Sprite[][] gymManagerFrames = SliceCharacterGridSheet(
            GymManagerSheetPath, "GymManager", 120f, startCol: 0, frameCount: 8, cellW: 168f, cellH: 189f,
            rowRectY: stdRowY, rowPivotY: mgrPivotY);
        float[] officePivotY = { 7f / 189f, 6f / 189f, 6f / 189f, 6f / 189f };
        Sprite[][] officeLadyFrames = SliceCharacterGridSheet(
            OfficeLadySheetPath, "OfficeLady", 120f, startCol: 0, frameCount: 8, cellW: 168f, cellH: 189f,
            rowRectY: stdRowY, rowPivotY: officePivotY);
        float[] internPivotY = { 5f / 189f, 4f / 189f, 5f / 189f, 6f / 189f };
        Sprite[][] officeInternFrames = SliceCharacterGridSheet(
            OfficeInternSheetPath, "OfficeIntern", 120f, startCol: 0, frameCount: 8, cellW: 168f, cellH: 189f,
            rowRectY: stdRowY, rowPivotY: internPivotY);

        bool hasCharacterSheet = blackWalk != null && blackWalk.Length == 4 && blackWalk[0].Length == 8;

        // 3. Shared clean overlay material (all sprites on HouseRoot sort strictly by sortingOrder)
        Material overlayMat = CreateOrUpdateOverlaySpriteMaterial(MatPath("Sprite25D_House.mat"), 3000);

        // 4. Remove previous roots
        DestroyIfExists(LegacyEnvName);
        DestroyIfExists(EnvironmentRootName);
        DestroyIfExists(HallwayRootName);
        DestroyIfExists(RooftopRootName);
        DestroyIfExists(StreetRootName);
        DestroyIfExists(NeighborhoodRootName);
        DestroyIfExists(GroceryRootName);
        DestroyIfExists(GymStreetRootName);
        DestroyIfExists(GymInteriorRootName);
        DestroyIfExists(ParkRootName);
        DestroyIfExists(EastStreetRootName);
        DestroyIfExists(CompanyOfficeRootName);
        DestroyIfExists(ZoneManagerName);
        DestroyIfExists(HudName);
        DestroyIfExists(PlayerName);
        DestroyIfExists("Global Light 2D");

        // 5. Create HouseRoot facing Main Camera (2:1 isometric Pitch 30, Yaw 45)
        GameObject houseRoot = new GameObject(EnvironmentRootName);
        Undo.RegisterCreatedObjectUndo(houseRoot, "Create Main House");
        houseRoot.transform.position = Vector3.zero;
        houseRoot.transform.rotation = Quaternion.Euler(30f, 45f, 0f);
        houseRoot.AddComponent<Billboard25D>();

        ApartmentWalkBounds25D walkBounds = houseRoot.AddComponent<ApartmentWalkBounds25D>();
        SerializedObject houseBoundsSo = new SerializedObject(walkBounds);
        houseBoundsSo.FindProperty("zoneType").enumValueIndex = (int)ApartmentWalkBounds25D.ZoneType.MainHouse;
        houseBoundsSo.ApplyModifiedPropertiesWithoutUndo();

        // Background: complete pixel-perfect house diorama
        if (mainHouseSprite != null)
        {
            GameObject bgObj = new GameObject("MainHouse_BG");
            bgObj.transform.SetParent(houseRoot.transform, false);
            bgObj.transform.localPosition = Vector3.zero;
            SpriteRenderer bgSr = bgObj.AddComponent<SpriteRenderer>();
            bgSr.sprite = mainHouseSprite;
            bgSr.sharedMaterial = overlayMat;
            bgSr.sortingOrder = -500;
        }
        else
        {
            Debug.LogWarning($"[2.5D Setup] Missing {MainHousePath}");
        }

        // Load pixel-tight standalone props + base PolygonCollider2D definitions for all 11 maps
        PropManifest propManifest = LoadPropManifest();

        // Individual tightly-cut prop sprites + PolygonCollider2D colliders for MainHouse
        AttachZoneProps("MainHouse", houseRoot.transform, overlayMat, walkBounds, propManifest);

        // 5b. Create HallwayRoot (starts inactive; activated seamlessly when walking out front door!)
        GameObject hallwayRoot = new GameObject(HallwayRootName);
        Undo.RegisterCreatedObjectUndo(hallwayRoot, "Create Hallway");
        hallwayRoot.transform.position = Vector3.zero;
        hallwayRoot.transform.rotation = Quaternion.Euler(30f, 45f, 0f);
        hallwayRoot.AddComponent<Billboard25D>();

        ApartmentWalkBounds25D hallwayBounds = hallwayRoot.AddComponent<ApartmentWalkBounds25D>();
        SerializedObject hallBoundsSo = new SerializedObject(hallwayBounds);
        hallBoundsSo.FindProperty("zoneType").enumValueIndex = (int)ApartmentWalkBounds25D.ZoneType.Hallway;
        hallBoundsSo.ApplyModifiedPropertiesWithoutUndo();

        if (hallwaySprite != null)
        {
            GameObject hallBg = new GameObject("Hallway_BG");
            hallBg.transform.SetParent(hallwayRoot.transform, false);
            hallBg.transform.localPosition = Vector3.zero;
            SpriteRenderer hallSr = hallBg.AddComponent<SpriteRenderer>();
            hallSr.sprite = hallwaySprite;
            hallSr.sharedMaterial = overlayMat;
            hallSr.sortingOrder = -500;
        }
        else
        {
            Debug.LogWarning($"[2.5D Setup] Missing {HallwayPath}");
        }
        AttachZoneProps("Hallway", hallwayRoot.transform, overlayMat, hallwayBounds, propManifest);
        hallwayRoot.SetActive(false);

        // 5c. Create RooftopRoot (starts inactive; accessed via EXIT staircase door in Hallway!)
        GameObject rooftopRoot = new GameObject(RooftopRootName);
        Undo.RegisterCreatedObjectUndo(rooftopRoot, "Create Rooftop");
        rooftopRoot.transform.position = Vector3.zero;
        rooftopRoot.transform.rotation = Quaternion.Euler(30f, 45f, 0f);
        rooftopRoot.AddComponent<Billboard25D>();

        ApartmentWalkBounds25D rooftopBounds = rooftopRoot.AddComponent<ApartmentWalkBounds25D>();
        SerializedObject roofBoundsSo = new SerializedObject(rooftopBounds);
        roofBoundsSo.FindProperty("zoneType").enumValueIndex = (int)ApartmentWalkBounds25D.ZoneType.Rooftop;
        roofBoundsSo.ApplyModifiedPropertiesWithoutUndo();

        if (rooftopSprite != null)
        {
            GameObject roofBg = new GameObject("Rooftop_BG");
            roofBg.transform.SetParent(rooftopRoot.transform, false);
            roofBg.transform.localPosition = Vector3.zero;
            SpriteRenderer roofSr = roofBg.AddComponent<SpriteRenderer>();
            roofSr.sprite = rooftopSprite;
            roofSr.sharedMaterial = overlayMat;
            roofSr.sortingOrder = -500;
        }
        else
        {
            Debug.LogWarning($"[2.5D Setup] Missing {RooftopPath}");
        }
        AttachZoneProps("Rooftop", rooftopRoot.transform, overlayMat, rooftopBounds, propManifest);
        rooftopRoot.SetActive(false);

        // 5d. Create StreetRoot (starts inactive; accessed via Hallway Elevator!)
        GameObject streetRoot = new GameObject(StreetRootName);
        Undo.RegisterCreatedObjectUndo(streetRoot, "Create Street");
        streetRoot.transform.position = Vector3.zero;
        streetRoot.transform.rotation = Quaternion.Euler(30f, 45f, 0f);
        streetRoot.AddComponent<Billboard25D>();

        ApartmentWalkBounds25D streetBounds = streetRoot.AddComponent<ApartmentWalkBounds25D>();
        SerializedObject streetBoundsSo = new SerializedObject(streetBounds);
        streetBoundsSo.FindProperty("zoneType").enumValueIndex = (int)ApartmentWalkBounds25D.ZoneType.Street;
        streetBoundsSo.ApplyModifiedPropertiesWithoutUndo();

        if (streetSprite != null)
        {
            GameObject stBg = new GameObject("Street_BG");
            stBg.transform.SetParent(streetRoot.transform, false);
            stBg.transform.localPosition = Vector3.zero;
            SpriteRenderer stSr = stBg.AddComponent<SpriteRenderer>();
            stSr.sprite = streetSprite;
            stSr.sharedMaterial = overlayMat;
            stSr.sortingOrder = -500;
        }
        else
        {
            Debug.LogWarning($"[2.5D Setup] Missing {StreetPath}");
        }
        AttachZoneProps("Street", streetRoot.transform, overlayMat, streetBounds, propManifest);

        // Parked black cruiser motorcycle along the asphalt road curb (press E to mount & drive!)
        GameObject bikeObj = null;
        SpriteRenderer bikeSr = null;
        if (bikeNE != null)
        {
            bikeObj = new GameObject("CruiserBike_Parked");
            bikeObj.transform.SetParent(streetRoot.transform, false);
            bikeObj.transform.localPosition = streetBounds.PixelToLocal(838f, 520f);
            bikeObj.transform.localRotation = Quaternion.identity;
            bikeObj.transform.localScale = Vector3.one * 0.31f;

            bikeSr = bikeObj.AddComponent<SpriteRenderer>();
            bikeSr.sprite = bikeNE;
            bikeSr.sharedMaterial = overlayMat;
            float sortLocalY = (HouseHeightPx * 0.5f - 492f) / HousePPU;
            bikeSr.sortingOrder = -Mathf.RoundToInt(sortLocalY * 100f);
        }

        streetRoot.SetActive(false);

        // 5e. Create NeighborhoodRoot (accessed from left end of Street road — on foot OR riding motorcycle!)
        GameObject neighborhoodRoot = new GameObject(NeighborhoodRootName);
        Undo.RegisterCreatedObjectUndo(neighborhoodRoot, "Create Neighborhood");
        neighborhoodRoot.transform.position = Vector3.zero;
        neighborhoodRoot.transform.rotation = Quaternion.Euler(30f, 45f, 0f);
        neighborhoodRoot.AddComponent<Billboard25D>();

        ApartmentWalkBounds25D neighborhoodBounds = neighborhoodRoot.AddComponent<ApartmentWalkBounds25D>();
        SerializedObject nbBoundsSo = new SerializedObject(neighborhoodBounds);
        nbBoundsSo.FindProperty("zoneType").enumValueIndex = (int)ApartmentWalkBounds25D.ZoneType.Neighborhood;
        nbBoundsSo.ApplyModifiedPropertiesWithoutUndo();

        if (neighborhoodSprite != null)
        {
            GameObject nbBg = new GameObject("Neighborhood_BG");
            nbBg.transform.SetParent(neighborhoodRoot.transform, false);
            nbBg.transform.localPosition = Vector3.zero;
            SpriteRenderer nbBgSr = nbBg.AddComponent<SpriteRenderer>();
            nbBgSr.sprite = neighborhoodSprite;
            nbBgSr.sharedMaterial = overlayMat;
            nbBgSr.sortingOrder = -500;
        }
        else
        {
            Debug.LogWarning($"[2.5D Setup] Missing {NeighborhoodPath}");
        }
        AttachZoneProps("Neighborhood", neighborhoodRoot.transform, overlayMat, neighborhoodBounds, propManifest);
        neighborhoodRoot.SetActive(false);

        // 5f. Create GroceryStoreRoot (accessed via striped-awning store entrance in Neighborhood!)
        GameObject groceryRoot = new GameObject(GroceryRootName);
        Undo.RegisterCreatedObjectUndo(groceryRoot, "Create Grocery Store");
        groceryRoot.transform.position = Vector3.zero;
        groceryRoot.transform.rotation = Quaternion.Euler(30f, 45f, 0f);
        groceryRoot.AddComponent<Billboard25D>();

        ApartmentWalkBounds25D groceryBounds = groceryRoot.AddComponent<ApartmentWalkBounds25D>();
        SerializedObject gBoundsSo = new SerializedObject(groceryBounds);
        gBoundsSo.FindProperty("zoneType").enumValueIndex = (int)ApartmentWalkBounds25D.ZoneType.GroceryStore;
        gBoundsSo.ApplyModifiedPropertiesWithoutUndo();

        if (grocerySprite != null)
        {
            GameObject gBg = new GameObject("GroceryStore_BG");
            gBg.transform.SetParent(groceryRoot.transform, false);
            gBg.transform.localPosition = Vector3.zero;
            SpriteRenderer gSr = gBg.AddComponent<SpriteRenderer>();
            gSr.sprite = grocerySprite;
            gSr.sharedMaterial = overlayMat;
            gSr.sortingOrder = -500;
        }
        AttachZoneProps("GroceryStore", groceryRoot.transform, overlayMat, groceryBounds, propManifest);
        groceryRoot.SetActive(false);

        // 5g. Create GymStreetRoot (accessed from right end of Street road — on foot OR riding motorcycle!)
        GameObject gymStreetRoot = new GameObject(GymStreetRootName);
        Undo.RegisterCreatedObjectUndo(gymStreetRoot, "Create Gym Street");
        gymStreetRoot.transform.position = Vector3.zero;
        gymStreetRoot.transform.rotation = Quaternion.Euler(30f, 45f, 0f);
        gymStreetRoot.AddComponent<Billboard25D>();

        ApartmentWalkBounds25D gymStreetBounds = gymStreetRoot.AddComponent<ApartmentWalkBounds25D>();
        SerializedObject gsBoundsSo = new SerializedObject(gymStreetBounds);
        gsBoundsSo.FindProperty("zoneType").enumValueIndex = (int)ApartmentWalkBounds25D.ZoneType.GymStreet;
        gsBoundsSo.ApplyModifiedPropertiesWithoutUndo();

        if (gymStreetSprite != null)
        {
            GameObject gsBg = new GameObject("GymStreet_BG");
            gsBg.transform.SetParent(gymStreetRoot.transform, false);
            gsBg.transform.localPosition = Vector3.zero;
            SpriteRenderer gsSr = gsBg.AddComponent<SpriteRenderer>();
            gsSr.sprite = gymStreetSprite;
            gsSr.sharedMaterial = overlayMat;
            gsSr.sortingOrder = -500;
        }
        else
        {
            Debug.LogWarning($"[2.5D Setup] Missing {GymStreetPath}");
        }
        AttachZoneProps("GymStreet", gymStreetRoot.transform, overlayMat, gymStreetBounds, propManifest);
        gymStreetRoot.SetActive(false);

        // 5h. Create GymInteriorRoot (zoomed-in Gym interior entered via glass double door on GymStreet!)
        GameObject gymInteriorRoot = new GameObject(GymInteriorRootName);
        Undo.RegisterCreatedObjectUndo(gymInteriorRoot, "Create Gym Interior");
        gymInteriorRoot.transform.position = Vector3.zero;
        gymInteriorRoot.transform.rotation = Quaternion.Euler(30f, 45f, 0f);
        gymInteriorRoot.AddComponent<Billboard25D>();

        ApartmentWalkBounds25D gymInteriorBounds = gymInteriorRoot.AddComponent<ApartmentWalkBounds25D>();
        SerializedObject giBoundsSo = new SerializedObject(gymInteriorBounds);
        giBoundsSo.FindProperty("zoneType").enumValueIndex = (int)ApartmentWalkBounds25D.ZoneType.GymInterior;
        giBoundsSo.ApplyModifiedPropertiesWithoutUndo();

        if (gymInteriorSprite != null)
        {
            GameObject giBg = new GameObject("GymInterior_BG");
            giBg.transform.SetParent(gymInteriorRoot.transform, false);
            giBg.transform.localPosition = Vector3.zero;
            SpriteRenderer giSr = giBg.AddComponent<SpriteRenderer>();
            giSr.sprite = gymInteriorSprite;
            giSr.sharedMaterial = overlayMat;
            giSr.sortingOrder = -500;
        }
        else
        {
            Debug.LogWarning($"[2.5D Setup] Missing {GymInteriorPath}");
        }
        AttachZoneProps("GymInterior", gymInteriorRoot.transform, overlayMat, gymInteriorBounds, propManifest);
        gymInteriorRoot.SetActive(false);

        // 5i. Create ParkRoot (east of GymStreet road — walkable park + road on foot OR motorcycle!)
        GameObject parkRoot = new GameObject(ParkRootName);
        Undo.RegisterCreatedObjectUndo(parkRoot, "Create Park");
        parkRoot.transform.position = Vector3.zero;
        parkRoot.transform.rotation = Quaternion.Euler(30f, 45f, 0f);
        parkRoot.AddComponent<Billboard25D>();

        ApartmentWalkBounds25D parkBounds = parkRoot.AddComponent<ApartmentWalkBounds25D>();
        SerializedObject pkBoundsSo = new SerializedObject(parkBounds);
        pkBoundsSo.FindProperty("zoneType").enumValueIndex = (int)ApartmentWalkBounds25D.ZoneType.Park;
        pkBoundsSo.ApplyModifiedPropertiesWithoutUndo();

        if (parkSprite != null)
        {
            GameObject pkBg = new GameObject("Park_BG");
            pkBg.transform.SetParent(parkRoot.transform, false);
            pkBg.transform.localPosition = Vector3.zero;
            SpriteRenderer pkSr = pkBg.AddComponent<SpriteRenderer>();
            pkSr.sprite = parkSprite;
            pkSr.sharedMaterial = overlayMat;
            pkSr.sortingOrder = -500;
        }
        else
        {
            Debug.LogWarning($"[2.5D Setup] Missing {ParkPath}");
        }
        AttachZoneProps("Park", parkRoot.transform, overlayMat, parkBounds, propManifest);
        parkRoot.SetActive(false);

        // 5j. Create EastStreetRoot (east of Park road — office building & town block on foot OR motorcycle!)
        GameObject eastStreetRoot = new GameObject(EastStreetRootName);
        Undo.RegisterCreatedObjectUndo(eastStreetRoot, "Create East Street");
        eastStreetRoot.transform.position = Vector3.zero;
        eastStreetRoot.transform.rotation = Quaternion.Euler(30f, 45f, 0f);
        eastStreetRoot.AddComponent<Billboard25D>();

        ApartmentWalkBounds25D eastStreetBounds = eastStreetRoot.AddComponent<ApartmentWalkBounds25D>();
        SerializedObject esBoundsSo = new SerializedObject(eastStreetBounds);
        esBoundsSo.FindProperty("zoneType").enumValueIndex = (int)ApartmentWalkBounds25D.ZoneType.EastStreet;
        esBoundsSo.ApplyModifiedPropertiesWithoutUndo();

        if (eastStreetSprite != null)
        {
            GameObject esBg = new GameObject("EastStreet_BG");
            esBg.transform.SetParent(eastStreetRoot.transform, false);
            esBg.transform.localPosition = Vector3.zero;
            SpriteRenderer esSr = esBg.AddComponent<SpriteRenderer>();
            esSr.sprite = eastStreetSprite;
            esSr.sharedMaterial = overlayMat;
            esSr.sortingOrder = -500;
        }
        else
        {
            Debug.LogWarning($"[2.5D Setup] Missing {EastStreetPath}");
        }
        AttachZoneProps("EastStreet", eastStreetRoot.transform, overlayMat, eastStreetBounds, propManifest);
        eastStreetRoot.SetActive(false);

        // 5k. Create CompanyOfficeRoot (entered via modern glass office doors on EastStreet!)
        GameObject companyOfficeRoot = new GameObject(CompanyOfficeRootName);
        Undo.RegisterCreatedObjectUndo(companyOfficeRoot, "Create Company Office");
        companyOfficeRoot.transform.position = Vector3.zero;
        companyOfficeRoot.transform.rotation = Quaternion.Euler(30f, 45f, 0f);
        companyOfficeRoot.AddComponent<Billboard25D>();

        ApartmentWalkBounds25D companyOfficeBounds = companyOfficeRoot.AddComponent<ApartmentWalkBounds25D>();
        SerializedObject coBoundsSo = new SerializedObject(companyOfficeBounds);
        coBoundsSo.FindProperty("zoneType").enumValueIndex = (int)ApartmentWalkBounds25D.ZoneType.CompanyOffice;
        coBoundsSo.ApplyModifiedPropertiesWithoutUndo();

        if (companyOfficeSprite != null)
        {
            GameObject coBg = new GameObject("CompanyOffice_BG");
            coBg.transform.SetParent(companyOfficeRoot.transform, false);
            coBg.transform.localPosition = Vector3.zero;
            SpriteRenderer coSr = coBg.AddComponent<SpriteRenderer>();
            coSr.sprite = companyOfficeSprite;
            coSr.sharedMaterial = overlayMat;
            coSr.sortingOrder = -500;
        }
        else
        {
            Debug.LogWarning($"[2.5D Setup] Missing {CompanyOfficePath}");
        }
        AttachZoneProps("CompanyOffice", companyOfficeRoot.transform, overlayMat, companyOfficeBounds, propManifest);
        companyOfficeRoot.SetActive(false);

        // 6. Main Character inside HouseRoot, scaled realistically (~89px tall vs 110px front door!)
        GameObject player = new GameObject(PlayerName);
        player.transform.SetParent(houseRoot.transform, false);
        player.transform.localPosition = walkBounds.PixelToLocal(310f, 458f);
        player.transform.localRotation = Quaternion.identity;
        player.transform.localScale = Vector3.one * 0.66f;

        SpriteRenderer playerSr = player.AddComponent<SpriteRenderer>();
        playerSr.sprite = hasCharacterSheet ? blackWalk[0][0] : null;
        playerSr.sharedMaterial = overlayMat;

        PlayerSpriteAnimator25D animator = null;
        if (hasCharacterSheet)
        {
            animator = player.AddComponent<PlayerSpriteAnimator25D>();
            SerializedObject animSo = new SerializedObject(animator);
            animSo.FindProperty("spriteRenderer").objectReferenceValue = playerSr;
            animSo.FindProperty("walkFps").floatValue = 10f;
            animSo.FindProperty("attackFps").floatValue = 12f;
            animSo.FindProperty("currentFacing").enumValueIndex = (int)PlayerSpriteAnimator25D.FacingDirection.SE;
            animSo.FindProperty("currentOutfit").enumValueIndex = (int)PlayerSpriteAnimator25D.OutfitType.BlackTactical;
            AssignSpriteArray(animSo.FindProperty("walkSE"), blackWalk[0]);
            AssignSpriteArray(animSo.FindProperty("walkSW"), blackWalk[1]);
            AssignSpriteArray(animSo.FindProperty("walkNE"), blackWalk[2]);
            AssignSpriteArray(animSo.FindProperty("walkNW"), blackWalk[3]);
            if (brownWalk != null)
            {
                AssignSpriteArray(animSo.FindProperty("brownWalkSE"), brownWalk[0]);
                AssignSpriteArray(animSo.FindProperty("brownWalkSW"), brownWalk[1]);
                AssignSpriteArray(animSo.FindProperty("brownWalkNE"), brownWalk[2]);
                AssignSpriteArray(animSo.FindProperty("brownWalkNW"), brownWalk[3]);
            }
            if (punchFrames != null)
            {
                AssignSpriteArray(animSo.FindProperty("punchSE"), punchFrames[0]);
                AssignSpriteArray(animSo.FindProperty("punchSW"), punchFrames[1]);
                AssignSpriteArray(animSo.FindProperty("punchNE"), punchFrames[2]);
                AssignSpriteArray(animSo.FindProperty("punchNW"), punchFrames[3]);
            }
            if (meleeFrames != null)
            {
                AssignSpriteArray(animSo.FindProperty("meleeSE"), meleeFrames[0]);
                AssignSpriteArray(animSo.FindProperty("meleeSW"), meleeFrames[1]);
                AssignSpriteArray(animSo.FindProperty("meleeNE"), meleeFrames[2]);
                AssignSpriteArray(animSo.FindProperty("meleeNW"), meleeFrames[3]);
            }
            animSo.ApplyModifiedPropertiesWithoutUndo();
        }

        // 6a. Wardrobe outfit switcher in Bedroom (press E near Wardrobe)
        WardrobeInteract25D wardrobe = houseRoot.AddComponent<WardrobeInteract25D>();
        SerializedObject wdSo = new SerializedObject(wardrobe);
        wdSo.FindProperty("houseBounds").objectReferenceValue = walkBounds;
        wdSo.FindProperty("playerTransform").objectReferenceValue = player.transform;
        wdSo.FindProperty("playerAnimator").objectReferenceValue = animator;
        wdSo.FindProperty("wardrobePointPx").vector2Value = new Vector2(655f, 290f);
        wdSo.FindProperty("interactRadius").floatValue = 0.72f;
        wdSo.ApplyModifiedPropertiesWithoutUndo();

        PlayerInventoryStatus25D inventory = player.AddComponent<PlayerInventoryStatus25D>();
        SerializedObject invSo = new SerializedObject(inventory);
        invSo.FindProperty("coffeeIcon").objectReferenceValue = coffeeTex;
        invSo.ApplyModifiedPropertiesWithoutUndo();

        // Visible held knife attached to Player hand (shown when Knife is equipped!)
        GameObject heldKnifeObj = new GameObject("HeldWeapon");
        heldKnifeObj.transform.SetParent(player.transform, false);
        heldKnifeObj.transform.localPosition = new Vector3(0.20f, 0.56f, 0f);
        SpriteRenderer heldKnifeSr = heldKnifeObj.AddComponent<SpriteRenderer>();
        heldKnifeSr.sprite = knifeSE;
        heldKnifeSr.sharedMaterial = overlayMat;
        heldKnifeSr.enabled = false;

        if (animator != null)
        {
            SerializedObject animLinkSo = new SerializedObject(animator);
            animLinkSo.FindProperty("inventory").objectReferenceValue = inventory;
            animLinkSo.FindProperty("heldWeaponRenderer").objectReferenceValue = heldKnifeSr;
            animLinkSo.FindProperty("knifeSE").objectReferenceValue = knifeSE;
            animLinkSo.FindProperty("knifeSW").objectReferenceValue = knifeSW;
            animLinkSo.FindProperty("knifeNE").objectReferenceValue = knifeNE;
            animLinkSo.FindProperty("knifeNW").objectReferenceValue = knifeNW;
            animLinkSo.ApplyModifiedPropertiesWithoutUndo();
        }

        PlayerMover25D mover = player.AddComponent<PlayerMover25D>();
        SerializedObject moverSo = new SerializedObject(mover);
        moverSo.FindProperty("moveSpeed").floatValue = 2.6f;
        moverSo.FindProperty("verticalSpeedScale").floatValue = 0.58f;
        moverSo.FindProperty("moveInLocalPlane").boolValue = true;
        moverSo.FindProperty("sortScale").floatValue = 100f;
        moverSo.FindProperty("walkBounds").objectReferenceValue = walkBounds;
        moverSo.FindProperty("spriteRenderer").objectReferenceValue = playerSr;
        moverSo.FindProperty("spriteAnimator").objectReferenceValue = animator;
        moverSo.FindProperty("inventory").objectReferenceValue = inventory;
        moverSo.ApplyModifiedPropertiesWithoutUndo();
        mover.UpdatePlaneDepthSort();

        // 6b. Neighbor NPC standing outside her apartment door in the Hallway
        if (neighborFrames != null && neighborFrames.Length == 4)
        {
            GameObject neighborObj = new GameObject("Neighbor_NPC");
            neighborObj.transform.SetParent(hallwayRoot.transform, false);
            neighborObj.transform.localPosition = hallwayBounds.PixelToLocal(415f, 326f);
            neighborObj.transform.localRotation = Quaternion.identity;
            neighborObj.transform.localScale = Vector3.one * 0.76f;

            SpriteRenderer nbSr = neighborObj.AddComponent<SpriteRenderer>();
            nbSr.sprite = neighborFrames[0][0];
            nbSr.sharedMaterial = overlayMat;

            NeighborNPC25D nb = neighborObj.AddComponent<NeighborNPC25D>();
            SerializedObject nbSo = new SerializedObject(nb);
            nbSo.FindProperty("spriteRenderer").objectReferenceValue = nbSr;
            nbSo.FindProperty("playerTransform").objectReferenceValue = player.transform;
            nbSo.FindProperty("idleSE").objectReferenceValue = neighborFrames[0][0];
            nbSo.FindProperty("idleSW").objectReferenceValue = neighborFrames[1][0];
            nbSo.FindProperty("idleNE").objectReferenceValue = neighborFrames[2][0];
            nbSo.FindProperty("idleNW").objectReferenceValue = neighborFrames[3][0];
            nbSo.ApplyModifiedPropertiesWithoutUndo();
            nb.UpdateDepthSort();
        }

        // 6b1. Second Hallway Neighbor NPC outside the right apartment door
        if (hallNeighbor2Frames != null && hallNeighbor2Frames.Length == 4)
        {
            GameObject nb2Obj = new GameObject("Neighbor2_NPC");
            nb2Obj.transform.SetParent(hallwayRoot.transform, false);
            nb2Obj.transform.localPosition = hallwayBounds.PixelToLocal(855f, 515f);
            nb2Obj.transform.localRotation = Quaternion.identity;
            nb2Obj.transform.localScale = Vector3.one * 0.76f;

            SpriteRenderer nb2Sr = nb2Obj.AddComponent<SpriteRenderer>();
            nb2Sr.sprite = hallNeighbor2Frames[1][0];
            nb2Sr.sharedMaterial = overlayMat;

            NeighborNPC25D nb2 = nb2Obj.AddComponent<NeighborNPC25D>();
            SerializedObject nb2So = new SerializedObject(nb2);
            nb2So.FindProperty("spriteRenderer").objectReferenceValue = nb2Sr;
            nb2So.FindProperty("playerTransform").objectReferenceValue = player.transform;
            nb2So.FindProperty("defaultFacing").enumValueIndex = (int)NeighborNPC25D.DefaultFacing.SW;
            nb2So.FindProperty("idleSE").objectReferenceValue = hallNeighbor2Frames[0][0];
            nb2So.FindProperty("idleSW").objectReferenceValue = hallNeighbor2Frames[1][0];
            nb2So.FindProperty("idleNE").objectReferenceValue = hallNeighbor2Frames[2][0];
            nb2So.FindProperty("idleNW").objectReferenceValue = hallNeighbor2Frames[3][0];
            nb2So.FindProperty("promptLabel").stringValue = "[E] Hàng xóm phòng bên";
            SerializedProperty nb2Lines = nb2So.FindProperty("dialogueLines");
            nb2Lines.arraySize = 3;
            nb2Lines.GetArrayElementAtIndex(0).stringValue = "Hàng xóm phòng bên: Ơ chào em... làm một ngụm không?";
            nb2Lines.GetArrayElementAtIndex(1).stringValue = "Hàng xóm phòng bên: Chìa khoá chị đâu rồi nhỉ... nãy mới cầm đây mà.";
            nb2Lines.GetArrayElementAtIndex(2).stringValue = "Hàng xóm phòng bên: Thang máy hôm nay hơi chậm, đi cầu thang lên tầng thượng hóng gió đi!";
            nb2So.ApplyModifiedPropertiesWithoutUndo();
            nb2.UpdateDepthSort();
        }

        // 6b2. Street NPC standing on the red-brick sidewalk outside the lobby
        if (streetGirlFrames != null && streetGirlFrames.Length == 4)
        {
            GameObject streetGirlObj = new GameObject("StreetGirl_NPC");
            streetGirlObj.transform.SetParent(streetRoot.transform, false);
            streetGirlObj.transform.localPosition = streetBounds.PixelToLocal(712f, 418f);
            streetGirlObj.transform.localRotation = Quaternion.identity;
            streetGirlObj.transform.localScale = Vector3.one * 0.45f;

            SpriteRenderer sgSr = streetGirlObj.AddComponent<SpriteRenderer>();
            sgSr.sprite = streetGirlFrames[0][0];
            sgSr.sharedMaterial = overlayMat;

            NeighborNPC25D sg = streetGirlObj.AddComponent<NeighborNPC25D>();
            SerializedObject sgSo = new SerializedObject(sg);
            sgSo.FindProperty("spriteRenderer").objectReferenceValue = sgSr;
            sgSo.FindProperty("playerTransform").objectReferenceValue = player.transform;
            sgSo.FindProperty("interactRadius").floatValue = 0.65f;
            sgSo.FindProperty("idleSE").objectReferenceValue = streetGirlFrames[0][0];
            sgSo.FindProperty("idleSW").objectReferenceValue = streetGirlFrames[1][0];
            sgSo.FindProperty("idleNE").objectReferenceValue = streetGirlFrames[2][0];
            sgSo.FindProperty("idleNW").objectReferenceValue = streetGirlFrames[3][0];
            sgSo.FindProperty("promptLabel").stringValue = "[E] Cô gái tóc hồng";
            SerializedProperty linesProp = sgSo.FindProperty("dialogueLines");
            linesProp.arraySize = 3;
            linesProp.GetArrayElementAtIndex(0).stringValue = "Cô gái tóc hồng: Này! Trời hôm nay mát thật đấy, ra phố chơi à?";
            linesProp.GetArrayElementAtIndex(1).stringValue = "Cô gái tóc hồng: Tớ đang đợi bạn ở quán trà đá góc đường.";
            linesProp.GetArrayElementAtIndex(2).stringValue = "Cô gái tóc hồng: Cái mũ này đẹp chứ? Đừng chọc vào nó đấy!";
            sgSo.ApplyModifiedPropertiesWithoutUndo();
            sg.UpdateDepthSort();
        }

        // 6c. Zone Transition Manager (House <-> Hallway <-> Rooftop)
        GameObject zoneManagerObj = new GameObject(ZoneManagerName);
        Undo.RegisterCreatedObjectUndo(zoneManagerObj, "Create ZoneManager");
        ZoneTransitionManager25D zoneManager = zoneManagerObj.AddComponent<ZoneTransitionManager25D>();
        SerializedObject zmSo = new SerializedObject(zoneManager);
        zmSo.FindProperty("houseRoot").objectReferenceValue = houseRoot;
        zmSo.FindProperty("hallwayRoot").objectReferenceValue = hallwayRoot;
        zmSo.FindProperty("rooftopRoot").objectReferenceValue = rooftopRoot;
        zmSo.FindProperty("streetRoot").objectReferenceValue = streetRoot;
        zmSo.FindProperty("neighborhoodRoot").objectReferenceValue = neighborhoodRoot;
        zmSo.FindProperty("groceryRoot").objectReferenceValue = groceryRoot;
        zmSo.FindProperty("gymStreetRoot").objectReferenceValue = gymStreetRoot;
        zmSo.FindProperty("gymInteriorRoot").objectReferenceValue = gymInteriorRoot;
        zmSo.FindProperty("parkRoot").objectReferenceValue = parkRoot;
        zmSo.FindProperty("eastStreetRoot").objectReferenceValue = eastStreetRoot;
        zmSo.FindProperty("companyOfficeRoot").objectReferenceValue = companyOfficeRoot;
        zmSo.FindProperty("houseBounds").objectReferenceValue = walkBounds;
        zmSo.FindProperty("hallwayBounds").objectReferenceValue = hallwayBounds;
        zmSo.FindProperty("rooftopBounds").objectReferenceValue = rooftopBounds;
        zmSo.FindProperty("streetBounds").objectReferenceValue = streetBounds;
        zmSo.FindProperty("neighborhoodBounds").objectReferenceValue = neighborhoodBounds;
        zmSo.FindProperty("groceryBounds").objectReferenceValue = groceryBounds;
        zmSo.FindProperty("gymStreetBounds").objectReferenceValue = gymStreetBounds;
        zmSo.FindProperty("gymInteriorBounds").objectReferenceValue = gymInteriorBounds;
        zmSo.FindProperty("parkBounds").objectReferenceValue = parkBounds;
        zmSo.FindProperty("eastStreetBounds").objectReferenceValue = eastStreetBounds;
        zmSo.FindProperty("companyOfficeBounds").objectReferenceValue = companyOfficeBounds;
        zmSo.FindProperty("playerMover").objectReferenceValue = mover;
        zmSo.FindProperty("playerAnimator").objectReferenceValue = animator;
        zmSo.FindProperty("housePlayerScale").floatValue = 0.66f;
        zmSo.FindProperty("hallwayPlayerScale").floatValue = 0.78f;
        zmSo.FindProperty("rooftopPlayerScale").floatValue = 0.68f;
        zmSo.FindProperty("streetPlayerScale").floatValue = 0.44f;
        zmSo.FindProperty("neighborhoodPlayerScale").floatValue = 0.29f;
        zmSo.FindProperty("streetBikeScale").floatValue = 0.31f;
        zmSo.FindProperty("neighborhoodBikeScale").floatValue = 0.20f;
        zmSo.FindProperty("houseDoorTriggerPx").vector2Value = new Vector2(275f, 424f);
        zmSo.FindProperty("houseSpawnPx").vector2Value = new Vector2(322f, 466f);
        zmSo.FindProperty("hallwayDoorTriggerPx").vector2Value = new Vector2(580f, 368f);
        zmSo.FindProperty("hallwaySpawnPx").vector2Value = new Vector2(532f, 404f);
        zmSo.FindProperty("hallwayExitTriggerPx").vector2Value = new Vector2(1135f, 486f);
        zmSo.FindProperty("hallwayExitSpawnPx").vector2Value = new Vector2(1088f, 504f);
        zmSo.FindProperty("rooftopDoorTriggerPx").vector2Value = new Vector2(775f, 315f);
        zmSo.FindProperty("rooftopSpawnPx").vector2Value = new Vector2(760f, 365f);
        zmSo.FindProperty("hallwayElevatorTriggerPx").vector2Value = new Vector2(766f, 444f);
        zmSo.FindProperty("hallwayElevatorSpawnPx").vector2Value = new Vector2(728f, 466f);
        zmSo.FindProperty("streetLobbyTriggerPx").vector2Value = new Vector2(538f, 308f);
        zmSo.FindProperty("streetLobbySpawnPx").vector2Value = new Vector2(580f, 342f);
        zmSo.FindProperty("streetLeftExitPx").vector2Value = new Vector2(590f, 622f);
        zmSo.FindProperty("streetLeftSpawnPx").vector2Value = new Vector2(665f, 580f);
        zmSo.FindProperty("neighborhoodExitPx").vector2Value = new Vector2(1135f, 375f);
        zmSo.FindProperty("neighborhoodSpawnPx").vector2Value = new Vector2(1045f, 415f);
        zmSo.FindProperty("neighborhoodStoreTriggerPx").vector2Value = new Vector2(462f, 448f);
        zmSo.FindProperty("neighborhoodStoreSpawnPx").vector2Value = new Vector2(430f, 486f);
        zmSo.FindProperty("groceryExitTriggerPx").vector2Value = new Vector2(412f, 498f);
        zmSo.FindProperty("grocerySpawnPx").vector2Value = new Vector2(488f, 468f);
        zmSo.FindProperty("groceryPlayerScale").floatValue = 0.68f;
        zmSo.FindProperty("gymStreetPlayerScale").floatValue = 0.44f;
        zmSo.FindProperty("gymInteriorPlayerScale").floatValue = 0.56f;
        zmSo.FindProperty("parkPlayerScale").floatValue = 0.31f;
        zmSo.FindProperty("eastStreetPlayerScale").floatValue = 0.31f;
        zmSo.FindProperty("companyOfficePlayerScale").floatValue = 0.50f;
        zmSo.FindProperty("gymStreetBikeScale").floatValue = 0.31f;
        zmSo.FindProperty("parkBikeScale").floatValue = 0.22f;
        zmSo.FindProperty("eastStreetBikeScale").floatValue = 0.22f;
        zmSo.FindProperty("streetRightExitPx").vector2Value = new Vector2(1100f, 368f);
        zmSo.FindProperty("streetRightSpawnPx").vector2Value = new Vector2(1015f, 412f);
        zmSo.FindProperty("gymLeftExitPx").vector2Value = new Vector2(618f, 616f);
        zmSo.FindProperty("gymLeftSpawnPx").vector2Value = new Vector2(690f, 580f);
        zmSo.FindProperty("gymStreetDoorTriggerPx").vector2Value = new Vector2(640f, 396f);
        zmSo.FindProperty("gymStreetDoorSpawnPx").vector2Value = new Vector2(680f, 428f);
        zmSo.FindProperty("gymInteriorExitPx").vector2Value = new Vector2(792f, 502f);
        zmSo.FindProperty("gymInteriorSpawnPx").vector2Value = new Vector2(738f, 462f);
        zmSo.FindProperty("gymRightExitPx").vector2Value = new Vector2(1100f, 368f);
        zmSo.FindProperty("gymRightSpawnPx").vector2Value = new Vector2(1015f, 412f);
        zmSo.FindProperty("parkLeftExitPx").vector2Value = new Vector2(832f, 682f);
        zmSo.FindProperty("parkLeftSpawnPx").vector2Value = new Vector2(905f, 646f);
        zmSo.FindProperty("parkRightExitPx").vector2Value = new Vector2(1178f, 468f);
        zmSo.FindProperty("parkRightSpawnPx").vector2Value = new Vector2(1105f, 505f);
        zmSo.FindProperty("eastLeftExitPx").vector2Value = new Vector2(625f, 672f);
        zmSo.FindProperty("eastLeftSpawnPx").vector2Value = new Vector2(705f, 632f);
        zmSo.FindProperty("eastOfficeTriggerPx").vector2Value = new Vector2(405f, 520f);
        zmSo.FindProperty("eastOfficeSpawnPx").vector2Value = new Vector2(365f, 542f);
        zmSo.FindProperty("officeExitTriggerPx").vector2Value = new Vector2(382f, 578f);
        zmSo.FindProperty("officeSpawnPx").vector2Value = new Vector2(448f, 560f);
        zmSo.FindProperty("triggerRadius").floatValue = 0.36f;
        zmSo.ApplyModifiedPropertiesWithoutUndo();

        // 6d. GameHUD (Top-left Status card + [I] Inventory + [C] Status)
        GameObject hudObj = new GameObject(HudName);
        Undo.RegisterCreatedObjectUndo(hudObj, "Create GameHUD");
        GameHUD25D hud = hudObj.AddComponent<GameHUD25D>();
        SerializedObject hudSo = new SerializedObject(hud);
        hudSo.FindProperty("stats").objectReferenceValue = inventory;
        hudSo.FindProperty("animator").objectReferenceValue = animator;
        hudSo.FindProperty("zoneManager").objectReferenceValue = zoneManager;
        hudSo.FindProperty("portraitBlack").objectReferenceValue = portraitBlackTex;
        hudSo.FindProperty("portraitBrown").objectReferenceValue = portraitBrownTex;
        hudSo.ApplyModifiedPropertiesWithoutUndo();

        // Unified bottom slide-up dialogue & action drawer shared by all NPCs
        NPCDrawer25D drawer = hudObj.AddComponent<NPCDrawer25D>();
        SerializedObject drawerSo = new SerializedObject(drawer);
        drawerSo.FindProperty("hud").objectReferenceValue = hud;
        drawerSo.ApplyModifiedPropertiesWithoutUndo();

        // Link HUD back to PlayerMover so UI clicks don't trigger punches
        moverSo.Update();
        moverSo.FindProperty("hud").objectReferenceValue = hud;
        moverSo.ApplyModifiedPropertiesWithoutUndo();

        // 6d1. Shopkeeper NPC behind the checkout counter inside GroceryStoreRoot
        if (shopkeeperFrames != null && shopkeeperFrames.Length == 4)
        {
            GameObject skObj = new GameObject("Shopkeeper_NPC");
            skObj.transform.SetParent(groceryRoot.transform, false);
            skObj.transform.localPosition = groceryBounds.PixelToLocal(795f, 402f);
            skObj.transform.localRotation = Quaternion.identity;
            skObj.transform.localScale = Vector3.one * 0.68f;

            SpriteRenderer skSr = skObj.AddComponent<SpriteRenderer>();
            skSr.sprite = shopkeeperFrames[1][0]; // SW facing the customer
            skSr.sharedMaterial = overlayMat;

            ShopNPC25D shop = skObj.AddComponent<ShopNPC25D>();
            SerializedObject shopSo = new SerializedObject(shop);
            shopSo.FindProperty("playerTransform").objectReferenceValue = player.transform;
            shopSo.FindProperty("inventory").objectReferenceValue = inventory;
            shopSo.FindProperty("hud").objectReferenceValue = hud;
            shopSo.FindProperty("spriteRenderer").objectReferenceValue = skSr;
            shopSo.FindProperty("interactRadius").floatValue = 1.85f;

            SerializedProperty cat = shopSo.FindProperty("catalog");
            cat.arraySize = 6;
            SetShopCatalogEntry(cat.GetArrayElementAtIndex(0), "cup_noodles", "Mì ly", "Hồi 25 HP • 35 Đói", 15000, 25, 0, 35, cupNoodlesTex);
            SetShopCatalogEntry(cat.GetArrayElementAtIndex(1), "noodle_pack", "Mì gói Hảo Hảo", "Hồi 20 Đói", 8000, 0, 0, 20, noodlePackTex);
            SetShopCatalogEntry(cat.GetArrayElementAtIndex(2), "coffee", "Cà phê sữa đá", "Hồi 40 TL • 10 Đói", 20000, 0, 40, 10, coffeeTex);
            SetShopCatalogEntry(cat.GetArrayElementAtIndex(3), "phin_coffee", "Cà phê phin", "Hồi 35 TL", 18000, 0, 35, 0, phinCoffeeTex);
            SetShopCatalogEntry(cat.GetArrayElementAtIndex(4), "water_bottle", "Nước suối", "Hồi 20 HP • 25 TL", 10000, 20, 25, 0, waterBottleTex);
            SetShopCatalogEntry(cat.GetArrayElementAtIndex(5), "banh_mi", "Bánh mì thịt", "Hồi 30 HP • 50 Đói", 25000, 30, 0, 50, banhMiTex);
            shopSo.ApplyModifiedPropertiesWithoutUndo();
        }

        // 6d1b. Two patrolling gym members inside GymInteriorRoot
        CreateGymPatrolNpc(
            "GymGirlBlue_NPC",
            gymInteriorRoot.transform,
            gymInteriorBounds,
            overlayMat,
            player.transform,
            hud,
            gymBlueFrames,
            new[]
            {
                new Vector2(348f, 468f),
                new Vector2(470f, 412f),
                new Vector2(525f, 440f),
                new Vector2(568f, 472f),
                new Vector2(628f, 520f),
                new Vector2(675f, 422f),
                new Vector2(568f, 472f),
                new Vector2(525f, 440f),
                new Vector2(470f, 412f),
            },
            0.56f,
            1.05f,
            "[E] Võ sĩ áo xanh",
            new[]
            {
                "Võ sĩ áo xanh: Chào bạn! Hôm nay bạn định tập bao cát hay đẩy tạ?",
                "Võ sĩ áo xanh: Muốn khỏe nhanh thì nhớ khởi động kỹ trước khi nâng nặng nhé.",
                "Võ sĩ áo xanh: Nếu cần người tập cùng thì cứ gọi mình!"
            });

        CreateGymPatrolNpc(
            "GymGirlBlonde_NPC",
            gymInteriorRoot.transform,
            gymInteriorBounds,
            overlayMat,
            player.transform,
            hud,
            gymBlondeFrames,
            new[]
            {
                new Vector2(722f, 275f),
                new Vector2(782f, 232f),
                new Vector2(780f, 325f),
                new Vector2(690f, 425f),
                new Vector2(595f, 445f),
                new Vector2(742f, 345f),
            },
            0.56f,
            0.95f,
            "[E] Cô gái tóc vàng",
            new[]
            {
                "Cô gái tóc vàng: Ôi, nhạc ở phòng gym hôm nay sôi động quá!",
                "Cô gái tóc vàng: Mình vừa tập xong máy kéo cáp, giờ đi bộ thả lỏng một chút.",
                "Cô gái tóc vàng: Phòng thay đồ ở góc phải kia kìa, tiện lắm đấy."
            });

        // 6d1c. Gym Manager NPC behind the reception desk inside GymInteriorRoot
        if (gymManagerFrames != null && gymManagerFrames.Length == 4)
        {
            GameObject mgrObj = new GameObject("GymManager_NPC");
            mgrObj.transform.SetParent(gymInteriorRoot.transform, false);
            mgrObj.transform.localPosition = gymInteriorBounds.PixelToLocal(428f, 574f);
            mgrObj.transform.localRotation = Quaternion.identity;
            mgrObj.transform.localScale = Vector3.one * 0.56f;

            SpriteRenderer mgrSr = mgrObj.AddComponent<SpriteRenderer>();
            mgrSr.sprite = gymManagerFrames[0][0]; // SE facing welcome mat
            mgrSr.sharedMaterial = overlayMat;

            NeighborNPC25D mgr = mgrObj.AddComponent<NeighborNPC25D>();
            SerializedObject mgrSo = new SerializedObject(mgr);
            mgrSo.FindProperty("spriteRenderer").objectReferenceValue = mgrSr;
            mgrSo.FindProperty("playerTransform").objectReferenceValue = player.transform;
            mgrSo.FindProperty("inventory").objectReferenceValue = inventory;
            mgrSo.FindProperty("hud").objectReferenceValue = hud;
            mgrSo.FindProperty("actionMode").enumValueIndex = (int)NeighborNPC25D.ActionMode.GymServices;
            mgrSo.FindProperty("interactRadius").floatValue = 1.25f;
            mgrSo.FindProperty("idleSE").objectReferenceValue = gymManagerFrames[0][0];
            mgrSo.FindProperty("idleSW").objectReferenceValue = gymManagerFrames[1][0];
            mgrSo.FindProperty("idleNE").objectReferenceValue = gymManagerFrames[2][0];
            mgrSo.FindProperty("idleNW").objectReferenceValue = gymManagerFrames[3][0];
            mgrSo.FindProperty("promptLabel").stringValue = "[E] Quản lý phòng gym";
            SerializedProperty mgrLines = mgrSo.FindProperty("dialogueLines");
            mgrLines.arraySize = 3;
            mgrLines.GetArrayElementAtIndex(0).stringValue = "Quản lý phòng gym: Chào mừng bạn đến phòng tập! Hôm nay muốn tập bài gì nào?";
            mgrLines.GetArrayElementAtIndex(1).stringValue = "Quản lý phòng gym: Khu tạ và bao cát bên trong, còn tủ đồ ở góc phải nhé.";
            mgrLines.GetArrayElementAtIndex(2).stringValue = "Quản lý phòng gym: Tập đều mỗi ngày sẽ khoẻ và tăng sức mạnh rất nhanh đấy!";
            mgrSo.ApplyModifiedPropertiesWithoutUndo();
            mgr.UpdateDepthSort();
        }

        // 6d1d. Patrolling red-haired office boss/colleague inside CompanyOfficeRoot
        CreateGymPatrolNpc(
            "OfficeLady_NPC",
            companyOfficeRoot.transform,
            companyOfficeBounds,
            overlayMat,
            player.transform,
            hud,
            officeLadyFrames,
            new[]
            {
                new Vector2(682f, 274f),
                new Vector2(782f, 270f),
                new Vector2(782f, 258f),
                new Vector2(818f, 306f),
                new Vector2(882f, 346f),
                new Vector2(998f, 394f),
                new Vector2(998f, 422f),
                new Vector2(710f, 562f),
                new Vector2(578f, 522f),
                new Vector2(502f, 566f),
                new Vector2(822f, 350f),
                new Vector2(822f, 342f),
                new Vector2(774f, 306f),
                new Vector2(650f, 366f),
            },
            0.50f,
            1.00f,
            "[E] Sếp tóc đỏ",
            new[]
            {
                "Sếp tóc đỏ: Chào em, hôm nay tiến độ sprint thế nào rồi?",
                "Sếp tóc đỏ: Nhớ kiểm tra lại phòng server trước khi deploy bản mới nhé.",
                "Sếp tóc đỏ: Mệt thì ra khu pantry pha ly cà phê rồi quay lại làm tiếp."
            });

        CreateGymPatrolNpc(
            "OfficeIntern_NPC",
            companyOfficeRoot.transform,
            companyOfficeBounds,
            overlayMat,
            player.transform,
            hud,
            officeInternFrames,
            new[]
            {
                new Vector2(998f, 422f),
                new Vector2(710f, 562f),
                new Vector2(578f, 522f),
                new Vector2(450f, 562f),
                new Vector2(822f, 350f),
                new Vector2(822f, 342f),
                new Vector2(774f, 306f),
                new Vector2(650f, 366f),
                new Vector2(778f, 306f),
                new Vector2(822f, 342f),
                new Vector2(966f, 366f),
            },
            0.50f,
            0.92f,
            "[E] Đồng nghiệp tóc ngắn",
            new[]
            {
                "Đồng nghiệp tóc ngắn: Cà phê ở khu pantry hôm nay thơm lắm anh ơi!",
                "Đồng nghiệp tóc ngắn: Em đang đem tài liệu qua phòng họp kính cho sếp.",
                "Đồng nghiệp tóc ngắn: Lát nữa anh có đi ăn trưa cùng team không?"
            });

        // 6d2. Link drivable motorcycle component (press E near bike to mount/dismount!)
        if (bikeObj != null && bikeSr != null)
        {
            MotorcycleRide25D ride = bikeObj.AddComponent<MotorcycleRide25D>();
            SerializedObject rideSo = new SerializedObject(ride);
            rideSo.FindProperty("bikeRenderer").objectReferenceValue = bikeSr;
            rideSo.FindProperty("playerTransform").objectReferenceValue = player.transform;
            rideSo.FindProperty("playerRenderer").objectReferenceValue = playerSr;
            rideSo.FindProperty("playerMover").objectReferenceValue = mover;
            rideSo.FindProperty("playerAnimator").objectReferenceValue = animator;
            rideSo.FindProperty("streetBounds").objectReferenceValue = streetBounds;
            rideSo.FindProperty("hud").objectReferenceValue = hud;
            rideSo.FindProperty("parkedSE").objectReferenceValue = bikeSE;
            rideSo.FindProperty("parkedSW").objectReferenceValue = bikeSW;
            rideSo.FindProperty("parkedNE").objectReferenceValue = bikeNE;
            rideSo.FindProperty("parkedNW").objectReferenceValue = bikeNW;
            rideSo.FindProperty("mountedSE").objectReferenceValue = mountedSE;
            rideSo.FindProperty("mountedSW").objectReferenceValue = mountedSW;
            rideSo.FindProperty("mountedNE").objectReferenceValue = mountedNE;
            rideSo.FindProperty("mountedNW").objectReferenceValue = mountedNW;
            rideSo.FindProperty("facing").enumValueIndex = (int)PlayerSpriteAnimator25D.FacingDirection.NE;
            rideSo.ApplyModifiedPropertiesWithoutUndo();

            zmSo.Update();
            zmSo.FindProperty("motorcycle").objectReferenceValue = ride;
            zmSo.ApplyModifiedPropertiesWithoutUndo();
        }

        // 6e. Collectible Knife pickup inside MainHouse (on Coffee Table near living room spawn)
        if (knifeSprite != null)
        {
            GameObject knifeObj = new GameObject("Knife_Pickup");
            knifeObj.transform.SetParent(houseRoot.transform, false);
            knifeObj.transform.localPosition = walkBounds.PixelToLocal(518f, 566f);
            knifeObj.transform.localRotation = Quaternion.identity;
            knifeObj.transform.localScale = Vector3.one * 0.25f;

            SpriteRenderer kSr = knifeObj.AddComponent<SpriteRenderer>();
            kSr.sprite = knifeSprite;
            kSr.sharedMaterial = overlayMat;
            kSr.sortingOrder = 250;

            KnifePickup25D kp = knifeObj.AddComponent<KnifePickup25D>();
            SerializedObject kpSo = new SerializedObject(kp);
            kpSo.FindProperty("playerTransform").objectReferenceValue = player.transform;
            kpSo.FindProperty("inventory").objectReferenceValue = inventory;
            kpSo.FindProperty("knifeIconTexture").objectReferenceValue = knifeTex;
            kpSo.FindProperty("hud").objectReferenceValue = hud;
            kpSo.FindProperty("interactRadius").floatValue = 0.85f;
            kpSo.ApplyModifiedPropertiesWithoutUndo();
        }

        // 7. Configure Main Camera (Orthographic, Pitch 30, Yaw 45, frames entire 13.44 x 7.56 house cleanly!)
        Camera mainCam = Camera.main;
        if (mainCam == null)
        {
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Undo.RegisterCreatedObjectUndo(camObj, "Create Main Camera");
            mainCam = camObj.AddComponent<Camera>();
            camObj.AddComponent<AudioListener>();
        }

        mainCam.orthographic = true;
        mainCam.orthographicSize = 3.95f;
        mainCam.nearClipPlane = 0.1f;
        mainCam.farClipPlane = 120f;
        mainCam.clearFlags = CameraClearFlags.SolidColor;
        mainCam.backgroundColor = new Color(0.141f, 0.153f, 0.180f); // exact #24272E dark slate

        CameraFollow25D follow = mainCam.GetComponent<CameraFollow25D>();
        if (follow == null)
        {
            follow = mainCam.gameObject.AddComponent<CameraFollow25D>();
        }
        SerializedObject followSo = new SerializedObject(follow);
        followSo.FindProperty("target").objectReferenceValue = houseRoot.transform;
        followSo.FindProperty("focusOffset").vector3Value = Vector3.zero;
        followSo.FindProperty("orthographic").boolValue = true;
        followSo.FindProperty("orthographicSize").floatValue = 3.95f;
        followSo.FindProperty("pitch").floatValue = 30f;
        followSo.FindProperty("yaw").floatValue = 45f;
        followSo.FindProperty("distance").floatValue = 28f;
        followSo.FindProperty("smoothTime").floatValue = 0f;
        followSo.ApplyModifiedPropertiesWithoutUndo();
        follow.ApplyViewNow();

        // 8. Save assets & scene
        AssetDatabase.SaveAssets();
        Scene scene = SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        int totalProps = propManifest != null && propManifest.props != null ? propManifest.props.Length : 0;
        Debug.Log($"[2.5D Setup] Built v33 scene: {scene.rootCount} clean roots, 11 zones, {totalProps} tight props + 2 patrolling NPCs in CompanyOffice!");
    }

    [System.Serializable]
    private class PropManifest
    {
        public PropEntry[] props;
    }

    [System.Serializable]
    private class PropEntry
    {
        public string zone;
        public string id;
        public string assetPath;
        public float bboxX;
        public float bboxY;
        public float width;
        public float height;
        public float sortLinePy;
        public bool hasCollider;
        public PropPoint[] colliderPoints;
    }

    [System.Serializable]
    private class PropPoint
    {
        public float x;
        public float y;
    }

    private static PropManifest LoadPropManifest()
    {
        if (!File.Exists(PropsManifestPath))
        {
            Debug.LogWarning($"[2.5D Setup] Missing prop manifest at {PropsManifestPath}");
            return null;
        }
        string json = File.ReadAllText(PropsManifestPath);
        return JsonUtility.FromJson<PropManifest>(json);
    }

    private static void AttachZoneProps(
        string zoneName,
        Transform zoneParent,
        Material mat,
        ApartmentWalkBounds25D bounds,
        PropManifest manifest)
    {
        if (manifest == null || manifest.props == null || zoneParent == null)
        {
            return;
        }

        GameObject propsContainer = new GameObject("Props");
        propsContainer.transform.SetParent(zoneParent, false);
        propsContainer.transform.localPosition = Vector3.zero;
        propsContainer.transform.localRotation = Quaternion.identity;
        propsContainer.transform.localScale = Vector3.one;

        List<PolygonCollider2D> colliders = new List<PolygonCollider2D>();

        for (int i = 0; i < manifest.props.Length; i++)
        {
            PropEntry entry = manifest.props[i];
            if (entry == null || entry.zone != zoneName) continue;

            Sprite sprite = ConfigureHouseSprite(entry.assetPath);
            if (sprite == null)
            {
                Debug.LogWarning($"[2.5D Setup] Missing prop sprite: {entry.assetPath}");
                continue;
            }

            // Place prop at exact center pixel of its tightly-cropped PNG
            float cxPx = entry.bboxX + entry.width * 0.5f;
            float cyPx = entry.bboxY + entry.height * 0.5f;
            Vector3 localCenter = new Vector3(
                (cxPx - HouseWidthPx * 0.5f) / HousePPU,
                (HouseHeightPx * 0.5f - cyPx) / HousePPU,
                0f
            );

            GameObject propGo = new GameObject(entry.id);
            propGo.transform.SetParent(propsContainer.transform, false);
            propGo.transform.localPosition = localCenter;
            propGo.transform.localRotation = Quaternion.identity;
            propGo.transform.localScale = Vector3.one;

            SpriteRenderer sr = propGo.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = mat;
            float sortLocalY = (HouseHeightPx * 0.5f - entry.sortLinePy) / HousePPU;
            sr.sortingOrder = -Mathf.RoundToInt(sortLocalY * 100f);

            if (entry.hasCollider && entry.colliderPoints != null && entry.colliderPoints.Length >= 3)
            {
                PolygonCollider2D polyCol = propGo.AddComponent<PolygonCollider2D>();
                Vector2[] pts = new Vector2[entry.colliderPoints.Length];
                for (int p = 0; p < entry.colliderPoints.Length; p++)
                {
                    float lx = (entry.colliderPoints[p].x - cxPx) / HousePPU;
                    float ly = (cyPx - entry.colliderPoints[p].y) / HousePPU;
                    pts[p] = new Vector2(lx, ly);
                }
                polyCol.SetPath(0, pts);
                colliders.Add(polyCol);
            }
        }

        if (bounds != null)
        {
            SerializedObject bSo = new SerializedObject(bounds);
            SerializedProperty arr = bSo.FindProperty("propColliders");
            if (arr != null)
            {
                arr.arraySize = colliders.Count;
                for (int i = 0; i < colliders.Count; i++)
                {
                    arr.GetArrayElementAtIndex(i).objectReferenceValue = colliders[i];
                }
                bSo.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }

    private static Sprite ConfigureHouseSprite(string assetPath)
    {
        if (!File.Exists(assetPath))
        {
            return null;
        }

        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
        {
            return null;
        }

        TextureImporterSettings settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);

        bool alreadyConfigured =
            importer.textureType == TextureImporterType.Sprite &&
            importer.spriteImportMode == SpriteImportMode.Single &&
            Mathf.Approximately(importer.spritePixelsPerUnit, HousePPU) &&
            importer.filterMode == FilterMode.Point &&
            !importer.mipmapEnabled &&
            importer.textureCompression == TextureImporterCompression.Uncompressed &&
            importer.alphaIsTransparency &&
            importer.maxTextureSize == 2048 &&
            settings.spriteAlignment == (int)SpriteAlignment.Center &&
            settings.spritePivot == new Vector2(0.5f, 0.5f);

        if (!alreadyConfigured)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = HousePPU;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 2048;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spritePivot = new Vector2(0.5f, 0.5f);
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private static Sprite ConfigureCustomPivotSprite(string assetPath, float pixelsPerUnit, Vector2 pivot)
    {
        if (!File.Exists(assetPath))
        {
            return null;
        }
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
        {
            return null;
        }
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = pixelsPerUnit;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.alphaIsTransparency = true;

        TextureImporterSettings settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.Custom;
        settings.spritePivot = pivot;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private static Sprite ConfigureBottomPivotSprite(string assetPath, float pixelsPerUnit)
    {
        if (!File.Exists(assetPath))
        {
            return null;
        }
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
        {
            return null;
        }
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = pixelsPerUnit;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.alphaIsTransparency = true;

        TextureImporterSettings settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.Custom;
        settings.spritePivot = new Vector2(0.5f, 0f);
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private static Sprite ConfigureHeldKnifeSprite(string assetPath)
    {
        if (!File.Exists(assetPath))
        {
            return null;
        }
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
        {
            return null;
        }
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 380f;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.alphaIsTransparency = true;

        TextureImporterSettings settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.Center;
        settings.spritePivot = new Vector2(0.5f, 0.5f);
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private static void CreateGymPatrolNpc(
        string name,
        Transform parent,
        ApartmentWalkBounds25D bounds,
        Material mat,
        Transform playerTransform,
        GameHUD25D hud,
        Sprite[][] frames,
        Vector2[] waypointsPx,
        float scale,
        float speed,
        string promptLabel,
        string[] lines)
    {
        if (frames == null || frames.Length != 4 || waypointsPx == null || waypointsPx.Length == 0)
        {
            return;
        }
        GameObject npcObj = new GameObject(name);
        npcObj.transform.SetParent(parent, false);
        npcObj.transform.localPosition = bounds.PixelToLocal(waypointsPx[0].x, waypointsPx[0].y);
        npcObj.transform.localRotation = Quaternion.identity;
        npcObj.transform.localScale = Vector3.one * scale;

        SpriteRenderer sr = npcObj.AddComponent<SpriteRenderer>();
        sr.sprite = frames[0][0];
        sr.sharedMaterial = mat;

        GymPatrolNPC25D patrol = npcObj.AddComponent<GymPatrolNPC25D>();
        SerializedObject so = new SerializedObject(patrol);
        so.FindProperty("spriteRenderer").objectReferenceValue = sr;
        so.FindProperty("playerTransform").objectReferenceValue = playerTransform;
        so.FindProperty("hud").objectReferenceValue = hud;
        so.FindProperty("walkBounds").objectReferenceValue = bounds;
        AssignSpriteArray(so.FindProperty("walkSE"), frames[0]);
        AssignSpriteArray(so.FindProperty("walkSW"), frames[1]);
        AssignSpriteArray(so.FindProperty("walkNE"), frames[2]);
        AssignSpriteArray(so.FindProperty("walkNW"), frames[3]);

        SerializedProperty wpProp = so.FindProperty("waypointsPx");
        wpProp.arraySize = waypointsPx.Length;
        for (int i = 0; i < waypointsPx.Length; i++)
        {
            wpProp.GetArrayElementAtIndex(i).vector2Value = waypointsPx[i];
        }

        so.FindProperty("moveSpeed").floatValue = speed;
        so.FindProperty("promptLabel").stringValue = promptLabel;
        SerializedProperty linesProp = so.FindProperty("dialogueLines");
        linesProp.arraySize = lines.Length;
        for (int i = 0; i < lines.Length; i++)
        {
            linesProp.GetArrayElementAtIndex(i).stringValue = lines[i];
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        patrol.UpdateDepthSort();
    }

    private static void SetShopCatalogEntry(
        SerializedProperty el,
        string id,
        string displayName,
        string description,
        int price,
        int healHp,
        int restoreStamina,
        int restoreHunger,
        Texture2D icon)
    {
        el.FindPropertyRelative("id").stringValue = id;
        el.FindPropertyRelative("displayName").stringValue = displayName;
        el.FindPropertyRelative("description").stringValue = description;
        el.FindPropertyRelative("price").intValue = price;
        el.FindPropertyRelative("healHp").intValue = healHp;
        el.FindPropertyRelative("restoreStamina").intValue = restoreStamina;
        el.FindPropertyRelative("restoreHunger").intValue = restoreHunger;
        el.FindPropertyRelative("icon").objectReferenceValue = icon;
    }

    private static Texture2D ConfigureUITexture(string assetPath)
    {
        if (!File.Exists(assetPath))
        {
            return null;
        }
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null)
        {
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
    }

    private static Sprite[][] SliceCharacterGridSheet(
        string assetPath,
        string prefix,
        float pixelsPerUnit,
        int startCol,
        int frameCount,
        float cellW,
        float cellH,
        float[] rowRectY,
        float[] rowPivotY)
    {
        if (!File.Exists(assetPath))
        {
            Debug.LogWarning($"[2.5D Setup] Character sheet not found at {assetPath}");
            return null;
        }

        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
        {
            Debug.LogWarning($"[2.5D Setup] Could not load TextureImporter for {assetPath}");
            return null;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = pixelsPerUnit;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.alphaIsTransparency = true;
        importer.maxTextureSize = 2048;
        importer.SaveAndReimport();

        SpriteDataProviderFactories factory = new SpriteDataProviderFactories();
        factory.Init();
        ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
        if (dataProvider == null)
        {
            Debug.LogWarning($"[2.5D Setup] ISpriteEditorDataProvider unavailable for {assetPath}");
            return null;
        }
        dataProvider.InitSpriteEditorDataProvider();

        ISpriteFrameEditCapability editCapability = dataProvider.GetDataProvider<ISpriteFrameEditCapability>();
        if (editCapability == null)
        {
            Debug.LogWarning($"[2.5D Setup] Edit capability not supported for {assetPath}. Aborting slice.");
            return null;
        }

        EditCapability capability = editCapability.GetEditCapability();
        if (!capability.HasCapability(EEditCapability.CreateAndDeleteSprite) ||
            !capability.HasCapability(EEditCapability.EditSpriteName) ||
            !capability.HasCapability(EEditCapability.EditSpriteRect) ||
            !capability.HasCapability(EEditCapability.EditPivot))
        {
            Debug.LogWarning($"[2.5D Setup] Importer lacks required sprite editing capabilities for {assetPath}. Aborting slice.");
            return null;
        }

        string[] dirNames = { "SE", "SW", "NE", "NW" };
        // Preserve existing spriteIDs so scene references never break on rebuild!
        Dictionary<string, GUID> existingIds = new Dictionary<string, GUID>();
        SpriteRect[] prevRects = dataProvider.GetSpriteRects();
        if (prevRects != null)
        {
            foreach (SpriteRect pr in prevRects)
            {
                if (!string.IsNullOrEmpty(pr.name) && !existingIds.ContainsKey(pr.name))
                {
                    existingIds[pr.name] = pr.spriteID;
                }
            }
        }

        List<SpriteRect> rects = new List<SpriteRect>(frameCount * dirNames.Length);
        List<SpriteNameFileIdPair> pairs = new List<SpriteNameFileIdPair>(frameCount * dirNames.Length);

        for (int r = 0; r < dirNames.Length; r++)
        {
            for (int f = 0; f < frameCount; f++)
            {
                int col = startCol + f;
                string spriteName = $"{prefix}_{dirNames[r]}_{f}";
                if (!existingIds.TryGetValue(spriteName, out GUID spriteId))
                {
                    spriteId = GUID.Generate();
                }
                SpriteRect rect = new SpriteRect
                {
                    name = spriteName,
                    spriteID = spriteId,
                    rect = new Rect(col * cellW, rowRectY[r], cellW, cellH),
                    alignment = SpriteAlignment.Custom,
                    pivot = new Vector2(0.5f, rowPivotY[r]),
                    border = Vector4.zero
                };
                rects.Add(rect);
                pairs.Add(new SpriteNameFileIdPair(spriteName, spriteId));
            }
        }

        ISpriteNameFileIdDataProvider nameFileIdProvider = dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        if (nameFileIdProvider != null)
        {
            nameFileIdProvider.SetNameFileIdPairs(pairs);
        }

        dataProvider.SetSpriteRects(rects.ToArray());
        dataProvider.Apply();
        importer.SaveAndReimport();

        Dictionary<string, Sprite> spriteMap = AssetDatabase.LoadAllAssetsAtPath(assetPath)
            .OfType<Sprite>()
            .ToDictionary(s => s.name, s => s);

        Sprite[][] result = new Sprite[dirNames.Length][];
        for (int r = 0; r < dirNames.Length; r++)
        {
            result[r] = new Sprite[frameCount];
            for (int f = 0; f < frameCount; f++)
            {
                spriteMap.TryGetValue($"{prefix}_{dirNames[r]}_{f}", out result[r][f]);
            }
        }
        return result;
    }

    private static void AssignSpriteArray(SerializedProperty prop, Sprite[] sprites)
    {
        prop.arraySize = sprites.Length;
        for (int i = 0; i < sprites.Length; i++)
        {
            prop.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
        }
    }

    private static void DestroyIfExists(string name)
    {
        // GameObject.Find skips inactive roots — scan ALL root GameObjects in the scene so stale duplicates are cleaned up!
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid()) return;
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = roots.Length - 1; i >= 0; i--)
        {
            if (roots[i] != null && roots[i].name == name)
            {
                Undo.DestroyObjectImmediate(roots[i]);
            }
        }
    }

    private static string MatPath(string name) => Path.Combine(MaterialsFolder, name).Replace('\\', '/');

    private static void EnsureFolder(string folderPath)
    {
        if (AssetDatabase.IsValidFolder(folderPath)) return;
        string parent = Path.GetDirectoryName(folderPath).Replace('\\', '/');
        string name = Path.GetFileName(folderPath);
        AssetDatabase.CreateFolder(parent, name);
    }

    private static Material CreateOrUpdateOverlaySpriteMaterial(string assetPath, int renderQueue)
    {
        Shader shader = Shader.Find("Custom/Sprite25D_Overlay");
        if (shader == null)
        {
            shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        }

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, assetPath);
        }
        else if (mat.shader != shader)
        {
            mat.shader = shader;
        }

        mat.renderQueue = renderQueue;
        EditorUtility.SetDirty(mat);
        return mat;
    }
}
