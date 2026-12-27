using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Non-destructively adds the Motorbike Repair Shop facade on Đường phố (StreetRoot) at gx=12.5,
/// creates the 20x13 BikeShopInteriorRoot (Fantasia-style modular 2:1 isometric garage),
/// places Thợ máy Hùng and Vy phụ tùng (engine speed upgrades, service, heavy wrench),
/// and wires ZoneTransitionManager25D.
/// </summary>
[InitializeOnLoad]
public static class SetupBikeShop
{
    private const string MarkerPath = "Library/SetupBikeShop_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string MainTiles = "Assets/Sprites/MainHouseTiles";
    private const string GymTiles = "Assets/Sprites/GymInteriorTiles";
    private const string CityTiles = "Assets/Sprites/CityStreetTiles";
    private const string BikeTiles = "Assets/Sprites/BikeShopTiles";
    private const string StreetRootName = "StreetRoot";
    private const string BikeShopRootName = "BikeShopInteriorRoot";

    static SetupBikeShop()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Bike Shop (Đường phố + Interior)")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    private static void RunSetup(bool silent)
    {
        if (!Directory.Exists(BikeTiles))
        {
            if (!silent) Debug.LogError($"[SetupBikeShop] Missing folder: {BikeTiles}");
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
        if (spriteMat == null)
        {
            GameObject gymRoot = FindByNameInScene("GymInteriorRoot");
            if (gymRoot != null)
            {
                SpriteRenderer sr = gymRoot.GetComponentInChildren<SpriteRenderer>(true);
                if (sr != null) spriteMat = sr.sharedMaterial;
            }
        }

        // 1. Configure exterior bike shop facade (matches city_bldg_cafe_sw.png exact size & pivot!)
        Sprite bldgBikeShopSW = ConfigureTile($"{CityTiles}/city_bldg_bikeshop_sw.png", new Vector2(0.42f, 0.14f));

        // 2. Configure interior garage tiles & props
        Sprite floorConcrete = ConfigureTile($"{BikeTiles}/bikeshop_floor_concrete.png", new Vector2(0.5f, 0.6f));
        Sprite floorBay = ConfigureTile($"{BikeTiles}/bikeshop_floor_bay.png", new Vector2(0.5f, 0.6f));
        Sprite floorWarning = ConfigureTile($"{BikeTiles}/bikeshop_floor_warning.png", new Vector2(0.5f, 0.6f));
        Sprite shutterDoorSE = ConfigureTile($"{BikeTiles}/bikeshop_shutter_door_se.png", new Vector2(0.5324f, 0.1514f));
        Sprite propCounter = ConfigureTile($"{BikeTiles}/bikeshop_counter.png", new Vector2(0.5f, 0.14f));
        Sprite propWaitingBench = ConfigureTile($"{BikeTiles}/bikeshop_waiting_bench.png", new Vector2(0.5f, 0.14f));
        Sprite propPartsShelf = ConfigureTile($"{BikeTiles}/bikeshop_parts_shelf.png", new Vector2(0.5f, 0.10f));
        Sprite propLiftCruiser = ConfigureTile($"{BikeTiles}/bikeshop_lift_cruiser.png", new Vector2(0.5f, 0.18f));
        Sprite propLiftScooter = ConfigureTile($"{BikeTiles}/bikeshop_lift_scooter.png", new Vector2(0.5f, 0.18f));
        Sprite propToolChest = ConfigureTile($"{BikeTiles}/bikeshop_tool_chest.png", new Vector2(0.5f, 0.12f));
        Sprite propTireStack = ConfigureTile($"{BikeTiles}/bikeshop_tire_stack.png", new Vector2(0.5f, 0.12f));
        Sprite propOilDrums = ConfigureTile($"{BikeTiles}/bikeshop_oil_drums.png", new Vector2(0.5f, 0.12f));
        Sprite propCompressor = ConfigureTile($"{BikeTiles}/bikeshop_compressor.png", new Vector2(0.5f, 0.14f));
        Sprite propWorkbench = ConfigureTile($"{BikeTiles}/bikeshop_workbench.png", new Vector2(0.5f, 0.14f));
        Sprite propSignWrench = ConfigureTile($"{BikeTiles}/bikeshop_sign_wrench.png", new Vector2(0.5f, 0.50f));

        // 3. Configure 4-direction character sheets (SE, SW, NE, NW)
        Sprite[] hungFrames = ConfigureCharSheet($"{BikeTiles}/MechanicHung_Sheet.png", "MechanicHung");
        Sprite[] vyFrames = ConfigureCharSheet($"{BikeTiles}/PartsClerkVy_Sheet.png", "PartsClerkVy");

        // Shared walls & utility props
        Sprite wallPlainSE = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/wall_plain_se.png");
        Sprite wallPlainSW = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/wall_plain_sw.png");
        Sprite wallWindowSE = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/wall_window_se.png");
        Sprite wallLowSE = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/wall_low_se.png");
        Sprite wallLowSW = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/wall_low_sw.png");
        Sprite propDoormat = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/prop_doormat.png");
        Sprite propSinkMirror = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/prop_sink_mirror.png");
        Sprite wallAcSW = AssetDatabase.LoadAssetAtPath<Sprite>($"{GymTiles}/gym_wall_ac_sw.png");
        Sprite wallAcSE = AssetDatabase.LoadAssetAtPath<Sprite>($"{GymTiles}/gym_wall_ac_se.png");
        Sprite propWaterDispenser = AssetDatabase.LoadAssetAtPath<Sprite>($"{GymTiles}/gym_water_dispenser.png");

        // 4. Non-destructively update StreetRoot facade slot (preserves Perona, motorcycle, teleport pillar!)
        GameObject streetRoot = FindByNameInScene(StreetRootName);
        if (streetRoot != null)
        {
            ModularCityMap25D stMap = streetRoot.GetComponent<ModularCityMap25D>();
            if (stMap != null)
            {
                SerializedObject stSo = new SerializedObject(stMap);
                stSo.FindProperty("bldgBikeShopSW").objectReferenceValue = bldgBikeShopSW;
                stSo.ApplyModifiedPropertiesWithoutUndo();
                stMap.BuildMap();
            }
        }
        else if (!silent)
        {
            Debug.LogWarning("[SetupBikeShop] StreetRoot not found; skipping Đường phố facade update.");
        }

        // 5. Create or rebuild BikeShopInteriorRoot
        GameObject shopRoot = FindByNameInScene(BikeShopRootName);
        if (shopRoot == null)
        {
            shopRoot = new GameObject(BikeShopRootName);
            GameObject gymRef = FindByNameInScene("GymInteriorRoot");
            if (gymRef != null)
            {
                shopRoot.transform.position = gymRef.transform.position;
                shopRoot.transform.rotation = gymRef.transform.rotation;
                shopRoot.transform.localScale = gymRef.transform.localScale;
            }
            else
            {
                shopRoot.transform.position = Vector3.zero;
                shopRoot.transform.rotation = Quaternion.Euler(30f, 45f, 0f);
            }
        }

        if (shopRoot.GetComponent<Billboard25D>() == null)
            shopRoot.AddComponent<Billboard25D>();

        BikeShopInteriorMap25D shopMap = shopRoot.GetComponent<BikeShopInteriorMap25D>();
        if (shopMap == null) shopMap = shopRoot.AddComponent<BikeShopInteriorMap25D>();

        SerializedObject bSo = new SerializedObject(shopMap);
        bSo.FindProperty("spriteMaterial").objectReferenceValue = spriteMat;
        bSo.FindProperty("floorConcrete").objectReferenceValue = floorConcrete;
        bSo.FindProperty("floorBay").objectReferenceValue = floorBay;
        bSo.FindProperty("floorWarning").objectReferenceValue = floorWarning;
        bSo.FindProperty("wallPlainSE").objectReferenceValue = wallPlainSE;
        bSo.FindProperty("wallPlainSW").objectReferenceValue = wallPlainSW;
        bSo.FindProperty("wallWindowSE").objectReferenceValue = wallWindowSE;
        bSo.FindProperty("wallLowSE").objectReferenceValue = wallLowSE;
        bSo.FindProperty("wallLowSW").objectReferenceValue = wallLowSW;
        bSo.FindProperty("wallAcSW").objectReferenceValue = wallAcSW;
        bSo.FindProperty("wallAcSE").objectReferenceValue = wallAcSE;
        bSo.FindProperty("shutterDoorSE").objectReferenceValue = shutterDoorSE;
        bSo.FindProperty("propDoormat").objectReferenceValue = propDoormat;
        bSo.FindProperty("propSinkMirror").objectReferenceValue = propSinkMirror;
        bSo.FindProperty("propWaterDispenser").objectReferenceValue = propWaterDispenser;
        bSo.FindProperty("propCounter").objectReferenceValue = propCounter;
        bSo.FindProperty("propWaitingBench").objectReferenceValue = propWaitingBench;
        bSo.FindProperty("propPartsShelf").objectReferenceValue = propPartsShelf;
        bSo.FindProperty("propLiftCruiser").objectReferenceValue = propLiftCruiser;
        bSo.FindProperty("propLiftScooter").objectReferenceValue = propLiftScooter;
        bSo.FindProperty("propToolChest").objectReferenceValue = propToolChest;
        bSo.FindProperty("propTireStack").objectReferenceValue = propTireStack;
        bSo.FindProperty("propOilDrums").objectReferenceValue = propOilDrums;
        bSo.FindProperty("propCompressor").objectReferenceValue = propCompressor;
        bSo.FindProperty("propWorkbench").objectReferenceValue = propWorkbench;
        bSo.FindProperty("propSignWrench").objectReferenceValue = propSignWrench;
        bSo.ApplyModifiedPropertiesWithoutUndo();
        shopMap.BuildBikeShop();

        // 6. Place Thợ máy Hùng & Cô phụ tùng Vy
        PlayerMover25D playerMover = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        PlayerInventoryStatus25D inv = Object.FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        MotorcycleRide25D moto = Object.FindAnyObjectByType<MotorcycleRide25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);

        PlaceStaffNpc(
            shopRoot.transform,
            "MechanicHung_NPC",
            shopMap.MechanicNpcLocal,
            0.60f,
            spriteMat,
            hungFrames,
            BikeMechanicNPC25D.StaffRole.Mechanic,
            BikeMechanicNPC25D.DefaultFacing.SE,
            "[E] Thợ máy Hùng",
            new[]
            {
                "Thợ máy Hùng: Xe máy chạy hơi ì rồi hả? Đưa lên cầu nâng anh căn chỉnh cho bốc ngay!",
                "Thợ máy Hùng: Độ động cơ tới Cấp 3 là lướt khắp các con phố nhanh như chớp luôn.",
                "Thợ máy Hùng: Muốn thử Cờ-lê hạng nặng đi Fantasia? Cứng cáp lắm đó, +12 ATK!"
            },
            playerMover != null ? playerMover.transform : null,
            inv, moto, hud);

        PlaceStaffNpc(
            shopRoot.transform,
            "PartsClerkVy_NPC",
            shopMap.ClerkNpcLocal,
            0.58f,
            spriteMat,
            vyFrames,
            BikeMechanicNPC25D.StaffRole.PartsClerk,
            BikeMechanicNPC25D.DefaultFacing.SE,
            "[E] Vy phụ tùng",
            new[]
            {
                "Vy phụ tùng: Chào mừng tới Tiệm sửa xe! Bạn cần mua nước bổ hay phụ tùng gì nào?",
                "Vy phụ tùng: Anh Hùng đang trực ở cầu nâng phía trong — cần độ tốc độ xe máy thì cứ gặp ảnh nhé!",
                "Vy phụ tùng: Xe bảo dưỡng định kỳ sẽ chạy êm hơn nhiều đấy nha!"
            },
            playerMover != null ? playerMover.transform : null,
            inv, moto, hud);

        shopRoot.SetActive(false);

        // 7. Wire ZoneTransitionManager25D
        ZoneTransitionManager25D zm = Object.FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        if (zm != null)
        {
            SerializedObject zmSo = new SerializedObject(zm);
            zmSo.FindProperty("bikeShopInteriorRoot").objectReferenceValue = shopRoot;
            zmSo.FindProperty("bikeShopInteriorMap").objectReferenceValue = shopMap;
            zmSo.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);
        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[SetupBikeShop] Added Motorbike Repair Shop on Đường phố and built 20x13 BikeShopInteriorRoot with Thợ máy Hùng & Vy phụ tùng.");
    }

    private static void PlaceStaffNpc(
        Transform parent,
        string objName,
        Vector2 localPos,
        float scale,
        Material mat,
        Sprite[] frames,
        BikeMechanicNPC25D.StaffRole role,
        BikeMechanicNPC25D.DefaultFacing facing,
        string promptLabel,
        string[] lines,
        Transform playerTf,
        PlayerInventoryStatus25D inv,
        MotorcycleRide25D moto,
        GameHUD25D hud)
    {
        Transform old = parent.Find(objName);
        if (old != null) Object.DestroyImmediate(old.gameObject);

        GameObject go = new GameObject(objName);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);
        go.transform.localScale = Vector3.one * scale;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        if (mat != null) sr.sharedMaterial = mat;
        if (frames != null && frames.Length > 0 && frames[0] != null) sr.sprite = frames[0];

        BikeMechanicNPC25D npc = go.AddComponent<BikeMechanicNPC25D>();
        SerializedObject so = new SerializedObject(npc);
        so.FindProperty("spriteRenderer").objectReferenceValue = sr;
        so.FindProperty("playerTransform").objectReferenceValue = playerTf;
        so.FindProperty("inventory").objectReferenceValue = inv;
        so.FindProperty("motorcycle").objectReferenceValue = moto;
        so.FindProperty("hud").objectReferenceValue = hud;
        so.FindProperty("staffRole").enumValueIndex = (int)role;
        so.FindProperty("defaultFacing").enumValueIndex = (int)facing;
        so.FindProperty("promptLabel").stringValue = promptLabel;
        if (frames != null && frames.Length >= 4)
        {
            so.FindProperty("idleSE").objectReferenceValue = frames[0];
            so.FindProperty("idleSW").objectReferenceValue = frames[1];
            so.FindProperty("idleNE").objectReferenceValue = frames[2];
            so.FindProperty("idleNW").objectReferenceValue = frames[3];
        }
        SerializedProperty arr = so.FindProperty("dialogueLines");
        arr.arraySize = lines.Length;
        for (int i = 0; i < lines.Length; i++)
            arr.GetArrayElementAtIndex(i).stringValue = lines[i];
        so.ApplyModifiedPropertiesWithoutUndo();
        npc.UpdateDepthSort();
    }

    private static Sprite ConfigureTile(string assetPath, Vector2 pivot)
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

    private static Sprite[] ConfigureCharSheet(string assetPath, string prefix)
    {
        if (!File.Exists(assetPath)) return null;
        TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (imp != null)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Multiple;
            imp.spritePixelsPerUnit = 100f;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.filterMode = FilterMode.Bilinear;
            imp.textureCompression = TextureImporterCompression.Uncompressed;

            int cellW = 160;
            int cellH = 224;
            string[] dirs = { "SE", "SW", "NE", "NW" };
            SpriteMetaData[] metas = new SpriteMetaData[4];
            for (int i = 0; i < 4; i++)
            {
                metas[i] = new SpriteMetaData
                {
                    name = $"{prefix}_{dirs[i]}",
                    rect = new Rect(i * cellW, 0, cellW, cellH),
                    alignment = (int)SpriteAlignment.Custom,
                    pivot = new Vector2(0.5f, 0.04f)
                };
            }
#pragma warning disable CS0618
            imp.spritesheet = metas;
#pragma warning restore CS0618
            imp.SaveAndReimport();
        }

        Object[] all = AssetDatabase.LoadAllAssetsAtPath(assetPath);
        Sprite[] ordered = new Sprite[4];
        string[] dnames = { "_SE", "_SW", "_NE", "_NW" };
        foreach (Object o in all)
        {
            if (o is Sprite sp)
            {
                for (int i = 0; i < 4; i++)
                    if (sp.name.EndsWith(dnames[i])) ordered[i] = sp;
            }
        }
        return ordered;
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
