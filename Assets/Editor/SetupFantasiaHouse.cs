using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Rebuilds FantasiaHouseRoot into a spacious 22x16 modular 2:1 isometric wooden cottage
/// using 100% authentic game pixel-art assets from FantasiaHouseTiles/, GoldShopTiles/,
/// FantasiaCave/Base/, and FantasiaForest/. Wires ZoneTransitionManager25D.fantasiaHouseMap automatically!
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupFantasiaHouse
{
    private const string MarkerPath = "Library/SetupFantasiaHouse_v3.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string FHTiles = "Assets/Sprites/FantasiaHouseTiles";
    private const string GoldTiles = "Assets/Sprites/GoldShopTiles";
    private const string CaveBaseDir = "Assets/Sprites/FantasiaCave/Base";
    private const string FFDir = "Assets/Sprites/FantasiaForest";

    static SetupFantasiaHouse()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Fantasia House (Pixel Art)")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    private static void RunSetup(bool silent)
    {
        if (!Directory.Exists(FHTiles))
        {
            if (!silent) Debug.LogError($"[SetupFantasiaHouse] Missing folder: {FHTiles}");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        GameObject fhRoot = FindByNameInScene("FantasiaHouseRoot");
        if (fhRoot == null)
        {
            if (!silent) Debug.LogWarning("[SetupFantasiaHouse] FantasiaHouseRoot not found.");
            return;
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");
        Transform oldBg = fhRoot.transform.Find("FantasiaHouse_BG");
        if (oldBg != null)
        {
            SpriteRenderer osr = oldBg.GetComponent<SpriteRenderer>();
            if (osr != null && osr.sharedMaterial != null) spriteMat = osr.sharedMaterial;
            Object.DestroyImmediate(oldBg.gameObject);
        }
        ApartmentWalkBounds25D oldBounds = fhRoot.GetComponent<ApartmentWalkBounds25D>();
        if (oldBounds != null) oldBounds.enabled = false;

        // Configure FantasiaHouseTiles sprites with EXACT manifest pivots for 0px wall/floor seams
        Sprite f0 = Cfg($"{FHTiles}/fh_floor_oak_0.png", new Vector2(0.5f, 0.6f));
        Sprite f1 = Cfg($"{FHTiles}/fh_floor_oak_1.png", new Vector2(0.5f, 0.6f));
        Sprite fd = Cfg($"{FHTiles}/fh_floor_oak_dark.png", new Vector2(0.5f, 0.6f));
        Sprite wSE = Cfg($"{FHTiles}/fh_wall_se.png", new Vector2(0.541f, 0.1493f));
        Sprite wSW = Cfg($"{FHTiles}/fh_wall_sw.png", new Vector2(0.4535f, 0.1486f));
        Sprite wwSE = Cfg($"{FHTiles}/fh_wall_window_se.png", new Vector2(0.5465f, 0.1493f));
        Sprite wwSW = Cfg($"{FHTiles}/fh_wall_window_sw.png", new Vector2(0.4535f, 0.1493f));
        Sprite dSE = Cfg($"{FHTiles}/fh_door_se.png", new Vector2(0.541f, 0.1493f));
        Sprite pMat = Cfg($"{FHTiles}/fh_doormat.png", new Vector2(0.5f, 0.5f));
        Sprite pRug = Cfg($"{FHTiles}/fh_rug_green.png", new Vector2(0.5f, 0.5f));
        Sprite pBed = Cfg($"{FHTiles}/fh_bed.png", new Vector2(0.5f, 0.14f));
        Sprite pNs = Cfg($"{FHTiles}/fh_nightstand.png", new Vector2(0.5f, 0.14f));
        Sprite pChest = Cfg($"{FHTiles}/fh_chest.png", new Vector2(0.5f, 0.22f));
        Sprite pWard = Cfg($"{FHTiles}/fh_wardrobe.png", new Vector2(0.5f, 0.14f));
        Sprite pFire = Cfg($"{FHTiles}/fh_fireplace.png", new Vector2(0.46f, 0.12f));
        Sprite pBook = Cfg($"{FHTiles}/fh_bookshelf.png", new Vector2(0.5f, 0.14f));
        Sprite pTable = Cfg($"{FHTiles}/fh_tea_table.png", new Vector2(0.5f, 0.14f));
        Sprite pCrates = Cfg($"{FHTiles}/fh_crates.png", new Vector2(0.5f, 0.14f));
        Sprite pPlant = Cfg($"{FHTiles}/fh_plant.png", new Vector2(0.5f, 0.14f));
        Sprite pStool = AssetDatabase.LoadAssetAtPath<Sprite>($"{GoldTiles}/gold_stool_wood.png");
        Sprite pWarTable = AssetDatabase.LoadAssetAtPath<Sprite>($"{CaveBaseDir}/cb_war_table.png");
        Sprite pRugArcane = AssetDatabase.LoadAssetAtPath<Sprite>($"{CaveBaseDir}/cb_rug.png");
        Sprite pChestAlt = AssetDatabase.LoadAssetAtPath<Sprite>($"{CaveBaseDir}/cb_chest.png");

        // Authentic FantasiaForest foliage
        Sprite dFern = AssetDatabase.LoadAssetAtPath<Sprite>($"{FFDir}/decor_00.png");
        Sprite dFrond = AssetDatabase.LoadAssetAtPath<Sprite>($"{FFDir}/decor_01.png");
        Sprite dVine = AssetDatabase.LoadAssetAtPath<Sprite>($"{FFDir}/decor_02.png");
        Sprite dShrub = AssetDatabase.LoadAssetAtPath<Sprite>($"{FFDir}/decor_04.png");
        Sprite dWhite = AssetDatabase.LoadAssetAtPath<Sprite>($"{FFDir}/decor_05.png");
        Sprite dOrange = AssetDatabase.LoadAssetAtPath<Sprite>($"{FFDir}/decor_06.png");
        Sprite dPink = AssetDatabase.LoadAssetAtPath<Sprite>($"{FFDir}/decor_07.png");

        FantasiaHouseMap25D map = fhRoot.GetComponent<FantasiaHouseMap25D>();
        if (map == null) map = fhRoot.AddComponent<FantasiaHouseMap25D>();
        SerializedObject so = new SerializedObject(map);
        so.FindProperty("mapWidth").intValue = 22;
        so.FindProperty("mapHeight").intValue = 16;
        so.FindProperty("spriteMaterial").objectReferenceValue = spriteMat;
        so.FindProperty("floorOak0").objectReferenceValue = f0;
        so.FindProperty("floorOak1").objectReferenceValue = f1;
        so.FindProperty("floorOakDark").objectReferenceValue = fd;
        so.FindProperty("wallSE").objectReferenceValue = wSE;
        so.FindProperty("wallSW").objectReferenceValue = wSW;
        so.FindProperty("wallWindowSE").objectReferenceValue = wwSE;
        so.FindProperty("wallWindowSW").objectReferenceValue = wwSW;
        so.FindProperty("doorSE").objectReferenceValue = dSE;
        so.FindProperty("propDoormat").objectReferenceValue = pMat;
        so.FindProperty("propRugGreen").objectReferenceValue = pRug;
        so.FindProperty("propRugArcane").objectReferenceValue = pRugArcane;
        so.FindProperty("propBed").objectReferenceValue = pBed;
        so.FindProperty("propNightstand").objectReferenceValue = pNs;
        so.FindProperty("propChest").objectReferenceValue = pChest;
        so.FindProperty("propChestAlt").objectReferenceValue = pChestAlt;
        so.FindProperty("propWardrobe").objectReferenceValue = pWard;
        so.FindProperty("propFireplace").objectReferenceValue = pFire;
        so.FindProperty("propBookshelf").objectReferenceValue = pBook;
        so.FindProperty("propTeaTable").objectReferenceValue = pTable;
        so.FindProperty("propWarTable").objectReferenceValue = pWarTable;
        so.FindProperty("propStoolWood").objectReferenceValue = pStool;
        so.FindProperty("propCrates").objectReferenceValue = pCrates;
        so.FindProperty("propPlant").objectReferenceValue = pPlant;
        so.FindProperty("decorFern").objectReferenceValue = dFern;
        so.FindProperty("decorFrond").objectReferenceValue = dFrond;
        so.FindProperty("decorVine").objectReferenceValue = dVine;
        so.FindProperty("decorShrub").objectReferenceValue = dShrub;
        so.FindProperty("decorWhiteFlower").objectReferenceValue = dWhite;
        so.FindProperty("decorOrangeFlower").objectReferenceValue = dOrange;
        so.FindProperty("decorPinkFlower").objectReferenceValue = dPink;
        so.ApplyModifiedPropertiesWithoutUndo();
        map.BuildMap();

        ZoneTransitionManager25D zm = Object.FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        if (zm != null)
        {
            SerializedObject zmSo = new SerializedObject(zm);
            zmSo.FindProperty("fantasiaHouseMap").objectReferenceValue = map;
            zmSo.ApplyModifiedPropertiesWithoutUndo();
        }

        // Attach & wire WardrobeInteract25D so player can change outfits in the Fantasia cottage too
        WardrobeInteract25D wardrobe = fhRoot.GetComponent<WardrobeInteract25D>();
        if (wardrobe == null) wardrobe = fhRoot.AddComponent<WardrobeInteract25D>();
        WireFantasiaWardrobe(wardrobe, map);

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);
        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[SetupFantasiaHouse] Rebuilt FantasiaHouseRoot with spacious 22x16 authentic pixel-art rustic wooden lodge.");
    }

    public static void WireFantasiaWardrobe(WardrobeInteract25D wardrobe, FantasiaHouseMap25D map)
    {
        if (wardrobe == null || map == null) return;
        PlayerMover25D mover = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        PlayerSpriteAnimator25D anim = Object.FindAnyObjectByType<PlayerSpriteAnimator25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        PlayerInventoryStatus25D inv = mover != null ? mover.GetComponent<PlayerInventoryStatus25D>() : Object.FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);

        SerializedObject wSo = new SerializedObject(wardrobe);
        wSo.FindProperty("houseBounds").objectReferenceValue = null;
        wSo.FindProperty("houseTileMap").objectReferenceValue = null;
        wSo.FindProperty("fantasiaHouseTileMap").objectReferenceValue = map;
        wSo.FindProperty("playerTransform").objectReferenceValue = mover != null ? mover.transform : null;
        wSo.FindProperty("playerAnimator").objectReferenceValue = anim;
        wSo.FindProperty("hud").objectReferenceValue = hud;
        wSo.FindProperty("inventory").objectReferenceValue = inv;
        wSo.FindProperty("interactRadius").floatValue = 1.25f;
        wSo.FindProperty("promptLabel").stringValue = "Mở tủ quần áo";
        wSo.ApplyModifiedPropertiesWithoutUndo();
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
