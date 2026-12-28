using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Rebuilds GroceryStoreRoot as a spacious 14x10 Vietnamese grocery store (tiệm tạp hóa)
/// using the Fantasia-style modular 2:1 isometric tilemap while preserving Shopkeeper_NPC
/// and all shop items/prices.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupGroceryStore
{
    private const string MarkerPath = "Library/SetupGroceryStore_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string MainTiles = "Assets/Sprites/MainHouseTiles";
    private const string GymTiles = "Assets/Sprites/GymInteriorTiles";
    private const string OffTiles = "Assets/Sprites/CompanyOfficeTiles";
    private const string StoreTiles = "Assets/Sprites/GroceryStoreTiles";
    private const string RootName = "GroceryStoreRoot";

    static SetupGroceryStore()
    {
        // Superseded by RestorePixelArtMaps.cs (authentic pixel-art mode).
    }

    // Superseded by SetupPixelWorldV2.cs.
    public static void MenuRunSetup() => RunSetup(silent: false);

    private static void RunSetup(bool silent)
    {
        if (!Directory.Exists(StoreTiles))
        {
            if (!silent) Debug.LogError($"[SetupGroceryStore] Missing folder: {StoreTiles}");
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
            if (!silent) Debug.LogError($"[SetupGroceryStore] Missing {RootName}.");
            return;
        }

        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");
        Transform oldBg = root.transform.Find("GroceryStore_BG");
        if (oldBg != null)
        {
            SpriteRenderer osr = oldBg.GetComponent<SpriteRenderer>();
            if (osr != null && osr.sharedMaterial != null) spriteMat = osr.sharedMaterial;
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        Sprite floorSidewalk = ConfigureTile($"{StoreTiles}/gs_floor_sidewalk.png", new Vector2(0.5f, 0.6f));
        Sprite floorTactile = ConfigureTile($"{StoreTiles}/gs_floor_tactile.png", new Vector2(0.5f, 0.6f));
        Sprite floorShop0 = ConfigureTile($"{StoreTiles}/gs_floor_shop_0.png", new Vector2(0.5f, 0.6f));
        Sprite floorShop1 = ConfigureTile($"{StoreTiles}/gs_floor_shop_1.png", new Vector2(0.5f, 0.6f));
        Sprite wallSachetsSW = ConfigureTile($"{StoreTiles}/gs_wall_sachets_sw.png", new Vector2(0.4535f, 0.1486f));
        Sprite awningSE = ConfigureTile($"{StoreTiles}/gs_awning_se.png", new Vector2(0.5f, 0.5f));
        Sprite propShelfTall = ConfigureTile($"{StoreTiles}/gs_shelf_tall.png", new Vector2(0.5f, 0.16f));
        Sprite propGondolaLow = ConfigureTile($"{StoreTiles}/gs_gondola_low.png", new Vector2(0.5f, 0.16f));
        Sprite propDrinkFridge = ConfigureTile($"{StoreTiles}/gs_drink_fridge.png", new Vector2(0.5f, 0.14f));
        Sprite propCheckoutCounter = ConfigureTile($"{StoreTiles}/gs_checkout_counter.png", new Vector2(0.5f, 0.16f));
        Sprite propRedSnackRack = ConfigureTile($"{StoreTiles}/gs_red_snack_rack.png", new Vector2(0.5f, 0.14f));
        Sprite propRiceSacks = ConfigureTile($"{StoreTiles}/gs_rice_sacks.png", new Vector2(0.5f, 0.18f));
        Sprite propBeverageCrates = ConfigureTile($"{StoreTiles}/gs_beverage_crates.png", new Vector2(0.5f, 0.14f));
        Sprite propBlueStool = ConfigureTile($"{StoreTiles}/gs_blue_stool.png", new Vector2(0.5f, 0.16f));

        // Shared assets
        Sprite wallPlainSW = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/wall_plain_sw.png");
        Sprite wallWindowSW = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/wall_window_sw.png");
        Sprite wallLowSE = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/wall_low_se.png");
        Sprite wallNoticeSW = AssetDatabase.LoadAssetAtPath<Sprite>($"{OffTiles}/office_wall_notice_sw.png");
        Sprite propDoormat = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/prop_doormat.png");
        Sprite propPlant = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/prop_plant_monstera.png");
        Sprite propBoxes = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/prop_boxes.png");
        Sprite propWaterDispenser = AssetDatabase.LoadAssetAtPath<Sprite>($"{GymTiles}/gym_water_dispenser.png");

        if (floorShop0 == null)
        {
            if (!silent) Debug.LogError("[SetupGroceryStore] Failed to load gs_floor_shop_0.png.");
            return;
        }

        if (oldBg != null) Object.DestroyImmediate(oldBg.gameObject);
        Transform oldProps = root.transform.Find("Props");
        if (oldProps != null) Object.DestroyImmediate(oldProps.gameObject);

        ApartmentWalkBounds25D legacyBounds = root.GetComponent<ApartmentWalkBounds25D>();
        if (legacyBounds != null) legacyBounds.enabled = false;

        GroceryStoreMap25D map = root.GetComponent<GroceryStoreMap25D>();
        if (map == null) map = root.AddComponent<GroceryStoreMap25D>();

        SerializedObject so = new SerializedObject(map);
        so.FindProperty("spriteMaterial").objectReferenceValue = spriteMat;
        so.FindProperty("floorSidewalk").objectReferenceValue = floorSidewalk;
        so.FindProperty("floorTactile").objectReferenceValue = floorTactile;
        so.FindProperty("floorShop0").objectReferenceValue = floorShop0;
        so.FindProperty("floorShop1").objectReferenceValue = floorShop1;
        so.FindProperty("wallPlainSW").objectReferenceValue = wallPlainSW;
        so.FindProperty("wallWindowSW").objectReferenceValue = wallWindowSW;
        so.FindProperty("wallNoticeSW").objectReferenceValue = wallNoticeSW;
        so.FindProperty("wallSachetsSW").objectReferenceValue = wallSachetsSW;
        so.FindProperty("wallLowSE").objectReferenceValue = wallLowSE;
        so.FindProperty("awningSE").objectReferenceValue = awningSE;
        so.FindProperty("propDoormat").objectReferenceValue = propDoormat;
        so.FindProperty("propPlant").objectReferenceValue = propPlant;
        so.FindProperty("propBoxes").objectReferenceValue = propBoxes;
        so.FindProperty("propWaterDispenser").objectReferenceValue = propWaterDispenser;
        so.FindProperty("propShelfTall").objectReferenceValue = propShelfTall;
        so.FindProperty("propGondolaLow").objectReferenceValue = propGondolaLow;
        so.FindProperty("propDrinkFridge").objectReferenceValue = propDrinkFridge;
        so.FindProperty("propCheckoutCounter").objectReferenceValue = propCheckoutCounter;
        so.FindProperty("propRedSnackRack").objectReferenceValue = propRedSnackRack;
        so.FindProperty("propRiceSacks").objectReferenceValue = propRiceSacks;
        so.FindProperty("propBeverageCrates").objectReferenceValue = propBeverageCrates;
        so.FindProperty("propBlueStool").objectReferenceValue = propBlueStool;
        so.ApplyModifiedPropertiesWithoutUndo();
        map.BuildStore();

        // Re-anchor Shopkeeper_NPC right behind the checkout counter (keeps entire catalog intact!)
        Transform shopNpcTf = root.transform.Find("Shopkeeper_NPC");
        if (shopNpcTf != null)
        {
            Vector2 sp = map.ShopkeeperNpcLocal;
            shopNpcTf.localPosition = new Vector3(sp.x, sp.y, 0f);
            shopNpcTf.localScale = Vector3.one * 0.66f;
            SpriteRenderer ssr = shopNpcTf.GetComponent<SpriteRenderer>();
            if (ssr != null) ssr.sortingOrder = -Mathf.RoundToInt(sp.y * 100f);
        }

        ZoneTransitionManager25D zm = Object.FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        if (zm != null)
        {
            SerializedObject zmSo = new SerializedObject(zm);
            zmSo.FindProperty("groceryMap").objectReferenceValue = map;
            zmSo.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);
        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[SetupGroceryStore] Rebuilt GroceryStoreRoot as spacious 14x10 2:1 isometric Vietnamese grocery store.");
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
