using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Rebuilds the main character's apartment (HouseRoot) using the exact same modular
/// 2:1 isometric tilemap workflow as FantasiaForest and FantasiaCave:
/// imports Assets/Sprites/MainHouseTiles with exact pivots from manifest.json,
/// builds MainHouseMap25D, re-anchors Player, WardrobeInteract25D, and Knife_Pickup,
/// and wires ZoneTransitionManager25D & CameraFollow25D.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupMainHouse
{
    private const string MarkerPath = "Library/SetupMainHouse_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string TilesFolder = "Assets/Sprites/MainHouseTiles";
    private const string HouseRootName = "HouseRoot";

    static SetupMainHouse()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Main House (Fantasia Style)")]
    public static void MenuRunSetup()
    {
        RunSetup(silent: false);
    }

    private static void RunSetup(bool silent)
    {
        if (!Directory.Exists(TilesFolder))
        {
            if (!silent) Debug.LogError($"[SetupMainHouse] Missing folder: {TilesFolder}");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        GameObject houseRoot = FindByNameInScene(HouseRootName);
        if (houseRoot == null)
        {
            if (!silent) Debug.LogError($"[SetupMainHouse] Missing {HouseRootName} in {TargetScenePath}.");
            return;
        }

        // 1. Resolve shared unlit sprite material used by the rest of the project
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");
        Transform oldBg = houseRoot.transform.Find("MainHouse_BG");
        if (oldBg != null)
        {
            SpriteRenderer oldSr = oldBg.GetComponent<SpriteRenderer>();
            if (oldSr != null && oldSr.sharedMaterial != null) spriteMat = oldSr.sharedMaterial;
        }

        // 2. Import & configure all modular MainHouse tiles, walls, and props with exact pivots
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        Sprite floorLiving0 = ConfigureTile("floor_living_0.png", new Vector2(0.5f, 0.6f));
        Sprite floorLiving1 = ConfigureTile("floor_living_1.png", new Vector2(0.5f, 0.6f));
        Sprite floorWood0 = ConfigureTile("floor_wood_0.png", new Vector2(0.5f, 0.6f));
        Sprite floorWood1 = ConfigureTile("floor_wood_1.png", new Vector2(0.5f, 0.6f));
        Sprite floorStudy0 = ConfigureTile("floor_study_0.png", new Vector2(0.5f, 0.6f));
        Sprite floorKitchen0 = ConfigureTile("floor_kitchen_0.png", new Vector2(0.5f, 0.6f));
        Sprite floorBath0 = ConfigureTile("floor_bath_0.png", new Vector2(0.5f, 0.6f));
        Sprite floorBalcony0 = ConfigureTile("floor_balcony_0.png", new Vector2(0.5f, 0.6f));

        Sprite wallPlainSE = ConfigureTile("wall_plain_se.png", new Vector2(0.5410f, 0.1493f));
        Sprite wallPlainSW = ConfigureTile("wall_plain_sw.png", new Vector2(0.4535f, 0.1486f));
        Sprite wallDoorSE = ConfigureTile("wall_door_se.png", new Vector2(0.5410f, 0.1486f));
        Sprite wallWindowSW = ConfigureTile("wall_window_sw.png", new Vector2(0.4535f, 0.1493f));
        Sprite wallWindowSE = ConfigureTile("wall_window_se.png", new Vector2(0.5465f, 0.1493f));
        Sprite wallBathSW = ConfigureTile("wall_bath_sw.png", new Vector2(0.4568f, 0.1501f));
        Sprite wallBathSE = ConfigureTile("wall_bath_se.png", new Vector2(0.5432f, 0.1501f));
        Sprite wallLowSE = ConfigureTile("wall_low_se.png", new Vector2(0.5454f, 0.2230f));
        Sprite wallLowSW = ConfigureTile("wall_low_sw.png", new Vector2(0.4546f, 0.2230f));
        Sprite wallGlassDoorSE = ConfigureTile("wall_glass_door_se.png", new Vector2(0.5296f, 0.1470f));
        ConfigureTile("wall_glass_door_sw.png", new Vector2(0.4704f, 0.1470f));
        Sprite railingSE = ConfigureTile("railing_se.png", new Vector2(0.5352f, 0.2161f));
        Sprite railingSW = ConfigureTile("railing_sw.png", new Vector2(0.4648f, 0.2161f));

        Sprite propSofa = ConfigureTile("prop_sofa.png", new Vector2(0.5f, 0.14f));
        Sprite propCoffeeTable = ConfigureTile("prop_coffee_table.png", new Vector2(0.5f, 0.14f));
        Sprite propTvStand = ConfigureTile("prop_tv_stand.png", new Vector2(0.5f, 0.14f));
        Sprite propFan = ConfigureTile("prop_fan.png", new Vector2(0.5f, 0.14f));
        Sprite propShoeRack = ConfigureTile("prop_shoe_rack.png", new Vector2(0.5f, 0.14f));
        Sprite propKitchenCounter = ConfigureTile("prop_kitchen_counter.png", new Vector2(0.5f, 0.14f));
        Sprite propFridge = ConfigureTile("prop_fridge.png", new Vector2(0.5f, 0.14f));
        Sprite propDiningTable = ConfigureTile("prop_dining_table.png", new Vector2(0.5f, 0.14f));
        Sprite propBed = ConfigureTile("prop_bed.png", new Vector2(0.5f, 0.14f));
        Sprite propNightstand = ConfigureTile("prop_nightstand.png", new Vector2(0.5f, 0.14f));
        Sprite propWardrobe = ConfigureTile("prop_wardrobe.png", new Vector2(0.5f, 0.14f));
        Sprite propClothesRack = ConfigureTile("prop_clothes_rack.png", new Vector2(0.5f, 0.14f));
        Sprite propDevDesk = ConfigureTile("prop_dev_desk.png", new Vector2(0.5f, 0.14f));
        Sprite propOfficeChair = ConfigureTile("prop_office_chair.png", new Vector2(0.5f, 0.14f));
        Sprite propBoxes = ConfigureTile("prop_boxes.png", new Vector2(0.5f, 0.14f));
        Sprite propPlantMonstera = ConfigureTile("prop_plant_monstera.png", new Vector2(0.5f, 0.14f));
        Sprite propToilet = ConfigureTile("prop_toilet.png", new Vector2(0.5f, 0.14f));
        Sprite propSinkMirror = ConfigureTile("prop_sink_mirror.png", new Vector2(0.5f, 0.14f));
        Sprite propShower = ConfigureTile("prop_shower.png", new Vector2(0.5f, 0.14f));
        Sprite propWashingMachine = ConfigureTile("prop_washing_machine.png", new Vector2(0.5f, 0.14f));
        Sprite propDryingRack = ConfigureTile("prop_drying_rack.png", new Vector2(0.5f, 0.14f));
        Sprite propPlanterBox = ConfigureTile("prop_planter_box.png", new Vector2(0.5f, 0.14f));
        Sprite propRug = ConfigureTile("prop_rug.png", new Vector2(0.5f, 0.5f));
        Sprite propDoormat = ConfigureTile("prop_doormat.png", new Vector2(0.5f, 0.5f));

        if (floorLiving0 == null)
        {
            if (!silent) Debug.LogError("[SetupMainHouse] Failed to load floor_living_0.png sprite.");
            return;
        }

        // 3. Remove legacy single-image background and cropped props under HouseRoot
        if (oldBg != null) Object.DestroyImmediate(oldBg.gameObject);
        Transform oldProps = houseRoot.transform.Find("Props");
        if (oldProps != null) Object.DestroyImmediate(oldProps.gameObject);

        // Disable legacy pixel-polygon walk bounds on HouseRoot so it cannot interfere
        ApartmentWalkBounds25D legacyBounds = houseRoot.GetComponent<ApartmentWalkBounds25D>();
        if (legacyBounds != null) legacyBounds.enabled = false;

        // 4. Attach & configure MainHouseMap25D and build modular apartment
        MainHouseMap25D map = houseRoot.GetComponent<MainHouseMap25D>();
        if (map == null) map = houseRoot.AddComponent<MainHouseMap25D>();

        SerializedObject mapSo = new SerializedObject(map);
        mapSo.FindProperty("spriteMaterial").objectReferenceValue = spriteMat;
        mapSo.FindProperty("floorLiving0").objectReferenceValue = floorLiving0;
        mapSo.FindProperty("floorLiving1").objectReferenceValue = floorLiving1;
        mapSo.FindProperty("floorWood0").objectReferenceValue = floorWood0;
        mapSo.FindProperty("floorWood1").objectReferenceValue = floorWood1;
        mapSo.FindProperty("floorStudy0").objectReferenceValue = floorStudy0;
        mapSo.FindProperty("floorKitchen0").objectReferenceValue = floorKitchen0;
        mapSo.FindProperty("floorBath0").objectReferenceValue = floorBath0;
        mapSo.FindProperty("floorBalcony0").objectReferenceValue = floorBalcony0;

        mapSo.FindProperty("wallPlainSE").objectReferenceValue = wallPlainSE;
        mapSo.FindProperty("wallPlainSW").objectReferenceValue = wallPlainSW;
        mapSo.FindProperty("wallDoorSE").objectReferenceValue = wallDoorSE;
        mapSo.FindProperty("wallWindowSW").objectReferenceValue = wallWindowSW;
        mapSo.FindProperty("wallWindowSE").objectReferenceValue = wallWindowSE;
        mapSo.FindProperty("wallBathSW").objectReferenceValue = wallBathSW;
        mapSo.FindProperty("wallBathSE").objectReferenceValue = wallBathSE;
        mapSo.FindProperty("wallLowSE").objectReferenceValue = wallLowSE;
        mapSo.FindProperty("wallLowSW").objectReferenceValue = wallLowSW;
        mapSo.FindProperty("wallGlassDoorSE").objectReferenceValue = wallGlassDoorSE;
        mapSo.FindProperty("railingSE").objectReferenceValue = railingSE;
        mapSo.FindProperty("railingSW").objectReferenceValue = railingSW;

        mapSo.FindProperty("propSofa").objectReferenceValue = propSofa;
        mapSo.FindProperty("propCoffeeTable").objectReferenceValue = propCoffeeTable;
        mapSo.FindProperty("propTvStand").objectReferenceValue = propTvStand;
        mapSo.FindProperty("propFan").objectReferenceValue = propFan;
        mapSo.FindProperty("propShoeRack").objectReferenceValue = propShoeRack;
        mapSo.FindProperty("propKitchenCounter").objectReferenceValue = propKitchenCounter;
        mapSo.FindProperty("propFridge").objectReferenceValue = propFridge;
        mapSo.FindProperty("propDiningTable").objectReferenceValue = propDiningTable;
        mapSo.FindProperty("propBed").objectReferenceValue = propBed;
        mapSo.FindProperty("propNightstand").objectReferenceValue = propNightstand;
        mapSo.FindProperty("propWardrobe").objectReferenceValue = propWardrobe;
        mapSo.FindProperty("propClothesRack").objectReferenceValue = propClothesRack;
        mapSo.FindProperty("propDevDesk").objectReferenceValue = propDevDesk;
        mapSo.FindProperty("propOfficeChair").objectReferenceValue = propOfficeChair;
        mapSo.FindProperty("propBoxes").objectReferenceValue = propBoxes;
        mapSo.FindProperty("propPlantMonstera").objectReferenceValue = propPlantMonstera;
        mapSo.FindProperty("propToilet").objectReferenceValue = propToilet;
        mapSo.FindProperty("propSinkMirror").objectReferenceValue = propSinkMirror;
        mapSo.FindProperty("propShower").objectReferenceValue = propShower;
        mapSo.FindProperty("propWashingMachine").objectReferenceValue = propWashingMachine;
        mapSo.FindProperty("propDryingRack").objectReferenceValue = propDryingRack;
        mapSo.FindProperty("propPlanterBox").objectReferenceValue = propPlanterBox;
        mapSo.FindProperty("propRug").objectReferenceValue = propRug;
        mapSo.FindProperty("propDoormat").objectReferenceValue = propDoormat;
        mapSo.ApplyModifiedPropertiesWithoutUndo();

        map.BuildHouse();

        // 5. Re-anchor Player at front door spawn and link MainHouseMap25D collision
        PlayerMover25D playerMover = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        if (playerMover != null && playerMover.transform.parent == houseRoot.transform)
        {
            Vector2 spawn = map.FrontDoorSpawnLocalPosition;
            playerMover.transform.localPosition = new Vector3(spawn.x, spawn.y, 0f);
            playerMover.transform.localScale = Vector3.one * 0.66f;
            playerMover.UpdatePlaneDepthSort();

            SerializedObject moverSo = new SerializedObject(playerMover);
            moverSo.FindProperty("houseTileMap").objectReferenceValue = map;
            moverSo.FindProperty("walkBounds").objectReferenceValue = null;
            moverSo.ApplyModifiedPropertiesWithoutUndo();
        }

        // 6. Re-anchor Knife_Pickup on top of the Coffee Table
        Transform knifeTf = houseRoot.transform.Find("Knife_Pickup");
        if (knifeTf != null)
        {
            Vector2 kp = map.KnifePickupLocalPosition;
            knifeTf.localPosition = new Vector3(kp.x, kp.y, 0f);
            knifeTf.localScale = Vector3.one * 0.24f;
            SpriteRenderer kSr = knifeTf.GetComponent<SpriteRenderer>();
            if (kSr != null)
            {
                kSr.sortingOrder = -Mathf.RoundToInt((kp.y - 0.30f) * 100f) + 40;
            }
        }

        // 6b. Normalize TP_MainHouse Z & sortingOrder
        Transform tpTf = houseRoot.transform.Find("TP_MainHouse");
        if (tpTf != null)
        {
            Vector3 tpPos = tpTf.localPosition;
            tpPos.z = 0f;
            tpTf.localPosition = tpPos;
            SpriteRenderer tpSr = tpTf.GetComponent<SpriteRenderer>();
            if (tpSr != null)
            {
                tpSr.sortingOrder = -Mathf.RoundToInt(tpPos.y * 100f);
            }
        }

        // 7. Wire WardrobeInteract25D to the new bedroom wardrobe anchor
        WardrobeInteract25D wardrobe = houseRoot.GetComponent<WardrobeInteract25D>();
        if (wardrobe != null)
        {
            SerializedObject wSo = new SerializedObject(wardrobe);
            wSo.FindProperty("houseTileMap").objectReferenceValue = map;
            wSo.FindProperty("interactRadius").floatValue = 1.15f;
            wSo.ApplyModifiedPropertiesWithoutUndo();
        }

        // 7b. Attach & wire FridgeInteract25D on HouseRoot with existing food icons
        FridgeInteract25D fridge = houseRoot.GetComponent<FridgeInteract25D>();
        if (fridge == null) fridge = houseRoot.AddComponent<FridgeInteract25D>();
        WireFridgeComponent(fridge, map, playerMover);

        // 8. Wire ZoneTransitionManager25D to MainHouseMap25D
        ZoneTransitionManager25D zm = Object.FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        if (zm != null)
        {
            SerializedObject zmSo = new SerializedObject(zm);
            zmSo.FindProperty("mainHouseMap").objectReferenceValue = map;
            zmSo.FindProperty("mainHouseCameraOrthoSize").floatValue = 4.6f;
            zmSo.FindProperty("mainHouseCameraSmoothTime").floatValue = 0.14f;
            zmSo.ApplyModifiedPropertiesWithoutUndo();
        }

        // 9. Point CameraFollow25D smoothly at the player inside MainHouse (same feel as Fantasia!)
        CameraFollow25D camFollow = Object.FindAnyObjectByType<CameraFollow25D>(FindObjectsInactive.Include);
        if (camFollow != null && playerMover != null && houseRoot.activeSelf)
        {
            SerializedObject cfSo = new SerializedObject(camFollow);
            cfSo.FindProperty("target").objectReferenceValue = playerMover.transform;
            cfSo.FindProperty("orthographicSize").floatValue = 4.6f;
            cfSo.FindProperty("smoothTime").floatValue = 0.14f;
            cfSo.ApplyModifiedPropertiesWithoutUndo();
            camFollow.ApplyViewNow();
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[SetupMainHouse] Rebuilt HouseRoot with modular 16x10 2:1 isometric tilemap (Fantasia style).");
    }

    public static void WireFridgeComponent(FridgeInteract25D fridge, MainHouseMap25D map, PlayerMover25D playerMover)
    {
        if (fridge == null) return;
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        PlayerInventoryStatus25D inv = playerMover != null ? playerMover.GetComponent<PlayerInventoryStatus25D>() : Object.FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);

        SerializedObject fSo = new SerializedObject(fridge);
        fSo.FindProperty("houseTileMap").objectReferenceValue = map;
        fSo.FindProperty("playerTransform").objectReferenceValue = playerMover != null ? playerMover.transform : null;
        fSo.FindProperty("inventory").objectReferenceValue = inv;
        fSo.FindProperty("hud").objectReferenceValue = hud;
        fSo.FindProperty("interactRadius").floatValue = 1.25f;

        SerializedProperty arr = fSo.FindProperty("items");
        var defs = new[]
        {
            ("banh_mi", "Bánh mì thịt", "Hồi 30 HP • 50 Đói", 2, 30, 0, 50, "Assets/Sprites/Items/BanhMi_Icon.png"),
            ("cup_noodles", "Mì ly", "Hồi 25 HP • 35 Đói", 2, 25, 0, 35, "Assets/Sprites/Items/CupNoodles_Icon.png"),
            ("noodle_pack", "Mì gói Hảo Hảo", "Hồi 20 Đói", 3, 0, 0, 20, "Assets/Sprites/Items/NoodlePack_Icon.png"),
            ("coffee", "Cà phê sữa đá", "Hồi 40 TL • 10 Đói", 2, 0, 40, 10, "Assets/Sprites/Apartment/IcedCoffee.png"),
            ("phin_coffee", "Cà phê phin", "Hồi 35 TL", 2, 0, 35, 0, "Assets/Sprites/Apartment/PhinCoffee.png"),
            ("water_bottle", "Nước suối", "Hồi 20 HP • 25 TL", 4, 20, 25, 0, "Assets/Sprites/Items/WaterBottle_Icon.png"),
        };
        arr.arraySize = defs.Length;
        for (int i = 0; i < defs.Length; i++)
        {
            SerializedProperty el = arr.GetArrayElementAtIndex(i);
            el.FindPropertyRelative("id").stringValue = defs[i].Item1;
            el.FindPropertyRelative("displayName").stringValue = defs[i].Item2;
            el.FindPropertyRelative("description").stringValue = defs[i].Item3;
            el.FindPropertyRelative("maxStock").intValue = defs[i].Item4;
            el.FindPropertyRelative("stock").intValue = defs[i].Item4;
            el.FindPropertyRelative("healHp").intValue = defs[i].Item5;
            el.FindPropertyRelative("restoreStamina").intValue = defs[i].Item6;
            el.FindPropertyRelative("restoreHunger").intValue = defs[i].Item7;
            el.FindPropertyRelative("icon").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>(defs[i].Item8);
        }
        fSo.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Sprite ConfigureTile(string fileName, Vector2 pivot)
    {
        string assetPath = $"{TilesFolder}/{fileName}";
        if (!File.Exists(assetPath))
        {
            Debug.LogWarning($"[SetupMainHouse] Missing sprite file: {assetPath}");
            return null;
        }

        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private static GameObject FindByNameInScene(string targetName)
    {
        Scene scene = SceneManager.GetActiveScene();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == targetName) return root;
            Transform[] children = root.GetComponentsInChildren<Transform>(true);
            foreach (Transform t in children)
            {
                if (t.name == targetName) return t.gameObject;
            }
        }
        return null;
    }
}
