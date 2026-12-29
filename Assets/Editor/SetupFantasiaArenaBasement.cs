using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds the atmospheric 22x16 underground Arena Keep Basement ("Tầng hầm Đấu trường")
/// in FantasiaArenaBasementRoot, configures exact isometric pivots in
/// Assets/Sprites/FantasiaArenaBasement/, and wires ZoneTransitionManager25D non-destructively.
/// </summary>
public static class SetupFantasiaArenaBasement
{
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string BsmFolder = "Assets/Sprites/FantasiaArenaBasement";
    private const string BsmRootName = "FantasiaArenaBasementRoot";
    private const string KeepRootName = "FantasiaArenaKeepRoot";

    [MenuItem("Tools/Setup Fantasia Arena Basement")]
    public static void MenuRunSetup() => RunSetup(silent: false, forceOpenScene: false);

    public static void RunBatch() => RunSetup(silent: false, forceOpenScene: true);

    private static void RunSetup(bool silent, bool forceOpenScene)
    {
        if (!Directory.Exists(BsmFolder))
        {
            if (!silent) Debug.LogError($"[SetupFantasiaArenaBasement] Missing folder: {BsmFolder}");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (forceOpenScene || activeScene.path != TargetScenePath)
        {
            if (!forceOpenScene && silent) return;
            if (!forceOpenScene && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        Sprite floorStone = ConfigureSingle($"{BsmFolder}/bsm_floor_stone.png", new Vector2(0.5f, 0.60f));
        Sprite floorPit = ConfigureSingle($"{BsmFolder}/bsm_floor_pit.png", new Vector2(0.5f, 0.60f));
        Sprite floorBorder = ConfigureSingle($"{BsmFolder}/bsm_floor_border.png", new Vector2(0.5f, 0.60f));
        Sprite carpetDark = ConfigureSingle($"{BsmFolder}/bsm_carpet_dark.png", new Vector2(0.5f, 0.50f));
        Sprite wallSE = ConfigureSingle($"{BsmFolder}/bsm_wall_se.png", new Vector2(0.5f, 0.1816f));
        Sprite wallSW = ConfigureSingle($"{BsmFolder}/bsm_wall_sw.png", new Vector2(0.5f, 0.1816f));
        Sprite wallGrateSE = ConfigureSingle($"{BsmFolder}/bsm_wall_grate_se.png", new Vector2(0.5f, 0.1816f));
        Sprite wallGrateSW = ConfigureSingle($"{BsmFolder}/bsm_wall_grate_sw.png", new Vector2(0.5f, 0.1816f));
        Sprite doorSE = ConfigureSingle($"{BsmFolder}/bsm_door_se.png", new Vector2(0.5f, 0.1809f));
        ConfigureSingle($"{BsmFolder}/bsm_door_sw.png", new Vector2(0.5f, 0.1809f));
        Sprite pillar = ConfigureSingle($"{BsmFolder}/bsm_pillar.png", new Vector2(0.42f, 0.08f));

        Sprite forge = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaCave/Base/cb_forge.png");
        Sprite bed = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaCave/Base/cb_bed.png");
        Sprite barricade = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaCave/Base/cb_barricade.png");
        Sprite crates = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaCave/Base/cb_crates.png");
        Sprite chest = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaCave/Base/cb_chest.png");
        Sprite shelf = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaCave/Base/cb_shelf.png");
        Sprite warTable = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaCave/Base/cb_war_table.png");
        Sprite brazier = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaArena/arena_prop_brazier.png");
        Sprite lamp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaCity/city_prop_lamp.png");
        Sprite benchRed = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/GoldShopTiles/gold_bench_red.png");
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        ZoneTransitionManager25D zm = Object.FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        CameraFollow25D camFollow = Object.FindAnyObjectByType<CameraFollow25D>(FindObjectsInactive.Include);
        GameObject keepRoot = FindRoot(KeepRootName);

        GameObject oldRoot = FindRoot(BsmRootName);
        if (oldRoot != null) Object.DestroyImmediate(oldRoot);

        GameObject bsmRoot = new GameObject(BsmRootName);
        bsmRoot.transform.position = Vector3.zero;
        if (camFollow != null) bsmRoot.transform.rotation = camFollow.transform.rotation;
        else if (keepRoot != null) bsmRoot.transform.rotation = keepRoot.transform.rotation;
        bsmRoot.AddComponent<Billboard25D>();

        FantasiaArenaBasementMap25D bsmMap = bsmRoot.AddComponent<FantasiaArenaBasementMap25D>();
        SerializedObject bSo = new SerializedObject(bsmMap);
        bSo.FindProperty("spriteMaterial").objectReferenceValue = spriteMat;
        bSo.FindProperty("floorStone").objectReferenceValue = floorStone;
        bSo.FindProperty("floorPit").objectReferenceValue = floorPit;
        bSo.FindProperty("floorBorder").objectReferenceValue = floorBorder;
        bSo.FindProperty("carpetDark").objectReferenceValue = carpetDark;
        bSo.FindProperty("wallSE").objectReferenceValue = wallSE;
        bSo.FindProperty("wallSW").objectReferenceValue = wallSW;
        bSo.FindProperty("wallGrateSE").objectReferenceValue = wallGrateSE;
        bSo.FindProperty("wallGrateSW").objectReferenceValue = wallGrateSW;
        bSo.FindProperty("doorSE").objectReferenceValue = doorSE;
        bSo.FindProperty("pillarSprite").objectReferenceValue = pillar;
        bSo.FindProperty("forgeSprite").objectReferenceValue = forge;
        bSo.FindProperty("bedSprite").objectReferenceValue = bed;
        bSo.FindProperty("barricadeSprite").objectReferenceValue = barricade;
        bSo.FindProperty("cratesSprite").objectReferenceValue = crates;
        bSo.FindProperty("chestSprite").objectReferenceValue = chest;
        bSo.FindProperty("shelfSprite").objectReferenceValue = shelf;
        bSo.FindProperty("warTableSprite").objectReferenceValue = warTable;
        bSo.FindProperty("brazierSprite").objectReferenceValue = brazier;
        bSo.FindProperty("lampSprite").objectReferenceValue = lamp;
        bSo.FindProperty("benchRedSprite").objectReferenceValue = benchRed;
        bSo.ApplyModifiedPropertiesWithoutUndo();
        bsmMap.BuildMap();

        bsmRoot.SetActive(false);

        if (zm != null)
        {
            SerializedObject zmSo = new SerializedObject(zm);
            zmSo.FindProperty("fantasiaArenaBasementRoot").objectReferenceValue = bsmRoot;
            zmSo.FindProperty("fantasiaArenaBasementMap").objectReferenceValue = bsmMap;
            zmSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(zm);
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Debug.Log("[SetupFantasiaArenaBasement] Built 22x16 Fantasia Arena Basement and saved SampleScene.unity.");
    }

    private static Sprite ConfigureSingle(string assetPath, Vector2 pivot)
    {
        if (!File.Exists(assetPath)) return null;
        TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (imp != null)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsToUnits = 100f;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.filterMode = FilterMode.Bilinear;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            TextureImporterSettings st = new TextureImporterSettings();
            imp.ReadTextureSettings(st);
            st.spriteAlignment = (int)SpriteAlignment.Custom;
            st.spritePivot = pivot;
            imp.SetTextureSettings(st);
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private static GameObject FindRoot(string name)
    {
        Scene scene = SceneManager.GetActiveScene();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == name) return root;
        }
        return null;
    }
}
