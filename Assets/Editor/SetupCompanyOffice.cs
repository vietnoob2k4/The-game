using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Rebuilds CompanyOfficeRoot as a spacious 24x15 modern tech startup office
/// (Fantasia-style modular 2:1 isometric tilemap) and re-anchors OfficeLady & OfficeIntern patrols.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupCompanyOffice
{
    private const string MarkerPath = "Library/SetupCompanyOffice_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string MainTiles = "Assets/Sprites/MainHouseTiles";
    private const string HallTiles = "Assets/Sprites/HallwayTiles";
    private const string GymTiles = "Assets/Sprites/GymInteriorTiles";
    private const string OffTiles = "Assets/Sprites/CompanyOfficeTiles";
    private const string RootName = "CompanyOfficeRoot";

    static SetupCompanyOffice()
    {
        // Superseded by RestorePixelArtMaps.cs (authentic pixel-art mode).
    }

    // Superseded by SetupPixelWorldV2.cs.
    public static void MenuRunSetup() => RunSetup(silent: false);

    private static void RunSetup(bool silent)
    {
        if (!Directory.Exists(OffTiles))
        {
            if (!silent) Debug.LogError($"[SetupCompanyOffice] Missing folder: {OffTiles}");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        GameObject root = FindByNameInScene(RootName);
        if (root == null)
        {
            if (!silent) Debug.LogError($"[SetupCompanyOffice] Missing {RootName}.");
            return;
        }

        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");
        Transform oldBg = root.transform.Find("CompanyOffice_BG");
        if (oldBg != null)
        {
            SpriteRenderer osr = oldBg.GetComponent<SpriteRenderer>();
            if (osr != null && osr.sharedMaterial != null) spriteMat = osr.sharedMaterial;
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        Sprite floorCarpet0 = ConfigureTile($"{OffTiles}/office_floor_carpet_0.png", new Vector2(0.5f, 0.6f));
        Sprite floorCarpet1 = ConfigureTile($"{OffTiles}/office_floor_carpet_1.png", new Vector2(0.5f, 0.6f));
        Sprite floorServer = ConfigureTile($"{OffTiles}/office_floor_server.png", new Vector2(0.5f, 0.6f));
        Sprite wallGlassSE = ConfigureTile($"{OffTiles}/office_wall_glass_se.png", new Vector2(0.5296f, 0.1470f));
        Sprite wallGlassSW = ConfigureTile($"{OffTiles}/office_wall_glass_sw.png", new Vector2(0.4704f, 0.1470f));
        Sprite wallNoticeSW = ConfigureTile($"{OffTiles}/office_wall_notice_sw.png", new Vector2(0.4535f, 0.1486f));
        Sprite propServerRack = ConfigureTile($"{OffTiles}/office_server_rack.png", new Vector2(0.5f, 0.14f));
        Sprite propFilingCabinet = ConfigureTile($"{OffTiles}/office_filing_cabinet.png", new Vector2(0.5f, 0.14f));
        Sprite propPrinter = ConfigureTile($"{OffTiles}/office_printer.png", new Vector2(0.5f, 0.14f));
        Sprite propStorageShelf = ConfigureTile($"{OffTiles}/office_storage_shelf.png", new Vector2(0.5f, 0.14f));
        Sprite propWhiteboard = ConfigureTile($"{OffTiles}/office_whiteboard.png", new Vector2(0.5f, 0.14f));
        Sprite propConferenceTable = ConfigureTile($"{OffTiles}/office_conference_table.png", new Vector2(0.5f, 0.16f));
        Sprite propTrashTrio = ConfigureTile($"{OffTiles}/office_trash_trio.png", new Vector2(0.5f, 0.14f));
        Sprite propAcTower = ConfigureTile($"{OffTiles}/office_ac_tower.png", new Vector2(0.5f, 0.14f));

        // Shared crisp assets from MainHouse / Hallway / Gym
        Sprite floorWood0 = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/floor_wood_0.png");
        Sprite floorWood1 = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/floor_wood_1.png");
        Sprite floorLiving0 = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/floor_living_0.png");
        Sprite floorLiving1 = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/floor_living_1.png");
        Sprite floorKitchen0 = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/floor_kitchen_0.png");
        Sprite wallPlainSE = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/wall_plain_se.png");
        Sprite wallPlainSW = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/wall_plain_sw.png");
        Sprite wallWindowSE = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/wall_window_se.png");
        Sprite wallWindowSW = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/wall_window_sw.png");
        Sprite wallLowSE = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/wall_low_se.png");
        Sprite wallLowSW = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/wall_low_sw.png");
        Sprite doorGlassSE = AssetDatabase.LoadAssetAtPath<Sprite>($"{GymTiles}/gym_door_glass_se.png");
        if (doorGlassSE == null) doorGlassSE = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/wall_glass_door_se.png");
        Sprite doorExitSW = AssetDatabase.LoadAssetAtPath<Sprite>($"{HallTiles}/hw_door_exit_sw.png");

        Sprite propDoormat = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/prop_doormat.png");
        Sprite propReceptionDesk = AssetDatabase.LoadAssetAtPath<Sprite>($"{GymTiles}/gym_reception_desk.png");
        Sprite propSofa = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/prop_sofa.png");
        Sprite propCoffeeTable = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/prop_coffee_table.png");
        Sprite propWaterDispenser = AssetDatabase.LoadAssetAtPath<Sprite>($"{GymTiles}/gym_water_dispenser.png");
        Sprite propPlant = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/prop_plant_monstera.png");
        Sprite propBoxes = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/prop_boxes.png");
        Sprite propDevDesk = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/prop_dev_desk.png");
        Sprite propOfficeChair = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/prop_office_chair.png");
        Sprite propKitchenCounter = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/prop_kitchen_counter.png");
        Sprite propFridge = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/prop_fridge.png");
        Sprite propDiningTable = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/prop_dining_table.png");

        if (floorCarpet0 == null)
        {
            if (!silent) Debug.LogError("[SetupCompanyOffice] Failed to load office_floor_carpet_0.png.");
            return;
        }

        if (oldBg != null) Object.DestroyImmediate(oldBg.gameObject);
        Transform oldProps = root.transform.Find("Props");
        if (oldProps != null) Object.DestroyImmediate(oldProps.gameObject);

        ApartmentWalkBounds25D legacyBounds = root.GetComponent<ApartmentWalkBounds25D>();
        if (legacyBounds != null) legacyBounds.enabled = false;

        CompanyOfficeMap25D map = root.GetComponent<CompanyOfficeMap25D>();
        if (map == null) map = root.AddComponent<CompanyOfficeMap25D>();

        SerializedObject so = new SerializedObject(map);
        so.FindProperty("spriteMaterial").objectReferenceValue = spriteMat;
        so.FindProperty("floorWood0").objectReferenceValue = floorWood0;
        so.FindProperty("floorWood1").objectReferenceValue = floorWood1;
        so.FindProperty("floorLiving0").objectReferenceValue = floorLiving0;
        so.FindProperty("floorLiving1").objectReferenceValue = floorLiving1;
        so.FindProperty("floorKitchen0").objectReferenceValue = floorKitchen0;
        so.FindProperty("floorCarpet0").objectReferenceValue = floorCarpet0;
        so.FindProperty("floorCarpet1").objectReferenceValue = floorCarpet1;
        so.FindProperty("floorServer").objectReferenceValue = floorServer;
        so.FindProperty("wallPlainSE").objectReferenceValue = wallPlainSE;
        so.FindProperty("wallPlainSW").objectReferenceValue = wallPlainSW;
        so.FindProperty("wallWindowSE").objectReferenceValue = wallWindowSE;
        so.FindProperty("wallWindowSW").objectReferenceValue = wallWindowSW;
        so.FindProperty("wallLowSE").objectReferenceValue = wallLowSE;
        so.FindProperty("wallLowSW").objectReferenceValue = wallLowSW;
        so.FindProperty("wallGlassDoorSE").objectReferenceValue = doorGlassSE;
        so.FindProperty("wallGlassSE").objectReferenceValue = wallGlassSE;
        so.FindProperty("wallGlassSW").objectReferenceValue = wallGlassSW;
        so.FindProperty("wallNoticeSW").objectReferenceValue = wallNoticeSW;
        so.FindProperty("doorExitSW").objectReferenceValue = doorExitSW;
        so.FindProperty("propDoormat").objectReferenceValue = propDoormat;
        so.FindProperty("propReceptionDesk").objectReferenceValue = propReceptionDesk;
        so.FindProperty("propSofa").objectReferenceValue = propSofa;
        so.FindProperty("propCoffeeTable").objectReferenceValue = propCoffeeTable;
        so.FindProperty("propWaterDispenser").objectReferenceValue = propWaterDispenser;
        so.FindProperty("propWhiteboard").objectReferenceValue = propWhiteboard;
        so.FindProperty("propPlant").objectReferenceValue = propPlant;
        so.FindProperty("propStorageShelf").objectReferenceValue = propStorageShelf;
        so.FindProperty("propFilingCabinet").objectReferenceValue = propFilingCabinet;
        so.FindProperty("propPrinter").objectReferenceValue = propPrinter;
        so.FindProperty("propBoxes").objectReferenceValue = propBoxes;
        so.FindProperty("propConferenceTable").objectReferenceValue = propConferenceTable;
        so.FindProperty("propServerRack").objectReferenceValue = propServerRack;
        so.FindProperty("propAcTower").objectReferenceValue = propAcTower;
        so.FindProperty("propDevDesk").objectReferenceValue = propDevDesk;
        so.FindProperty("propOfficeChair").objectReferenceValue = propOfficeChair;
        so.FindProperty("propKitchenCounter").objectReferenceValue = propKitchenCounter;
        so.FindProperty("propFridge").objectReferenceValue = propFridge;
        so.FindProperty("propDiningTable").objectReferenceValue = propDiningTable;
        so.FindProperty("propTrashTrio").objectReferenceValue = propTrashTrio;
        so.ApplyModifiedPropertiesWithoutUndo();
        map.BuildOffice();

        RewirePatrol(root.transform, "OfficeLady_NPC", map.OfficeLadyPatrolLocal, 0.56f);
        RewirePatrol(root.transform, "OfficeIntern_NPC", map.OfficeInternPatrolLocal, 0.56f);

        ZoneTransitionManager25D zm = Object.FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        if (zm != null)
        {
            SerializedObject zmSo = new SerializedObject(zm);
            zmSo.FindProperty("companyOfficeMap").objectReferenceValue = map;
            zmSo.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);
        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[SetupCompanyOffice] Rebuilt CompanyOfficeRoot as spacious 24x15 2:1 isometric office.");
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
