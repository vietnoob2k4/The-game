using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds the grand 20x14 crimson-and-gold Royal Colosseum Keep interior ("Đại điện Đấu trường")
/// in FantasiaArenaKeepRoot, configures exact isometric pivots in Assets/Sprites/FantasiaArenaKeep/,
/// relocates ArenaChampion_NPC ("Nữ Hoàng Đấu Trường") before the Crimson Champion Throne,
/// and wires ZoneTransitionManager25D non-destructively.
/// </summary>
public static class SetupFantasiaArenaKeep
{
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string KeepFolder = "Assets/Sprites/FantasiaArenaKeep";
    private const string KeepRootName = "FantasiaArenaKeepRoot";
    private const string ArenaRootName = "FantasiaArenaRoot";
    private const string ChampionObjName = "ArenaChampion_NPC";

    [MenuItem("Tools/Setup Fantasia Arena Keep Interior")]
    public static void MenuRunSetup() => RunSetup(silent: false, forceOpenScene: false);

    public static void RunBatch() => RunSetup(silent: false, forceOpenScene: true);

    private static void RunSetup(bool silent, bool forceOpenScene)
    {
        if (!Directory.Exists(KeepFolder))
        {
            if (!silent) Debug.LogError($"[SetupFantasiaArenaKeep] Missing folder: {KeepFolder}");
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

        // Configure exact pivots matching FantasiaCastle isometric grid seams
        Sprite floorBorder = ConfigureSingle($"{KeepFolder}/keep_floor_border.png", new Vector2(0.5f, 0.60f));
        Sprite carpetCrimson = ConfigureSingle($"{KeepFolder}/keep_carpet_crimson.png", new Vector2(0.5f, 0.50f));
        Sprite wallSE = ConfigureSingle($"{KeepFolder}/keep_wall_se.png", new Vector2(0.5f, 0.1816f));
        Sprite wallSW = ConfigureSingle($"{KeepFolder}/keep_wall_sw.png", new Vector2(0.5f, 0.1816f));
        Sprite wallWindowSE = ConfigureSingle($"{KeepFolder}/keep_window_se.png", new Vector2(0.5f, 0.1816f));
        Sprite wallWindowSW = ConfigureSingle($"{KeepFolder}/keep_window_sw.png", new Vector2(0.5f, 0.1816f));
        Sprite throne = ConfigureSingle($"{KeepFolder}/keep_throne.png", new Vector2(0.5f, 0.14f));

        // Reuse authentic matching project sprites
        Sprite floorMarble = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaCastle/castle_floor_marble.png");
        Sprite doorSE = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaCastle/castle_door_se.png");
        Sprite basementDoorSW = ConfigureSingle("Assets/Sprites/FantasiaArenaBasement/bsm_door_sw.png", new Vector2(0.5f, 0.1809f));
        Sprite floorDiamond = ConfigureSingle("Assets/Sprites/GoldShopTiles/gold_floor_diamond.png", new Vector2(0.5f, 0.60f));
        Sprite floorMedallion = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/GoldShopTiles/gold_floor_medallion.png");
        Sprite pillar = ConfigureSingle("Assets/Sprites/GoldShopTiles/gold_pillar.png", new Vector2(0.42f, 0.08f));
        Sprite benchRed = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/GoldShopTiles/gold_bench_red.png");
        Sprite brazier = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaArena/arena_prop_brazier.png");
        Sprite lamp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaCity/city_prop_lamp.png");
        Sprite urn = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaCity/city_prop_urn.png");
        Sprite warTable = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaCave/Base/cb_war_table.png");
        Sprite shelf = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaCave/Base/cb_shelf.png");
        Sprite chest = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaCave/Base/cb_chest.png");
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        ZoneTransitionManager25D zm = Object.FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        CameraFollow25D camFollow = Object.FindAnyObjectByType<CameraFollow25D>(FindObjectsInactive.Include);

        // Preserve ArenaChampion_NPC BEFORE rebuilding FantasiaArenaKeepRoot (in case re-run!)
        GameObject oldKeepRoot = FindRoot(KeepRootName);
        GameObject arenaRoot = FindRoot(ArenaRootName);
        Transform champTf = null;
        if (oldKeepRoot != null) champTf = oldKeepRoot.transform.Find(ChampionObjName);
        if (champTf == null && arenaRoot != null) champTf = arenaRoot.transform.Find(ChampionObjName);
        if (champTf != null) champTf.SetParent(null, false);

        if (oldKeepRoot != null) Object.DestroyImmediate(oldKeepRoot);

        GameObject keepRoot = new GameObject(KeepRootName);
        keepRoot.transform.position = Vector3.zero;
        if (camFollow != null) keepRoot.transform.rotation = camFollow.transform.rotation;
        else if (arenaRoot != null) keepRoot.transform.rotation = arenaRoot.transform.rotation;
        keepRoot.AddComponent<Billboard25D>();

        FantasiaArenaKeepMap25D keepMap = keepRoot.AddComponent<FantasiaArenaKeepMap25D>();
        SerializedObject kSo = new SerializedObject(keepMap);
        kSo.FindProperty("spriteMaterial").objectReferenceValue = spriteMat;
        kSo.FindProperty("floorMarble").objectReferenceValue = floorMarble;
        kSo.FindProperty("floorBorder").objectReferenceValue = floorBorder;
        kSo.FindProperty("floorDiamond").objectReferenceValue = floorDiamond;
        kSo.FindProperty("floorMedallion").objectReferenceValue = floorMedallion;
        kSo.FindProperty("carpetCrimson").objectReferenceValue = carpetCrimson;
        kSo.FindProperty("wallSE").objectReferenceValue = wallSE;
        kSo.FindProperty("wallSW").objectReferenceValue = wallSW;
        kSo.FindProperty("wallWindowSE").objectReferenceValue = wallWindowSE;
        kSo.FindProperty("wallWindowSW").objectReferenceValue = wallWindowSW;
        kSo.FindProperty("doorSE").objectReferenceValue = doorSE;
        kSo.FindProperty("basementDoorSW").objectReferenceValue = basementDoorSW;
        kSo.FindProperty("throneSprite").objectReferenceValue = throne;
        kSo.FindProperty("pillarSprite").objectReferenceValue = pillar;
        kSo.FindProperty("brazierSprite").objectReferenceValue = brazier;
        kSo.FindProperty("lampSprite").objectReferenceValue = lamp;
        kSo.FindProperty("benchRedSprite").objectReferenceValue = benchRed;
        kSo.FindProperty("urnSprite").objectReferenceValue = urn;
        kSo.FindProperty("warTableSprite").objectReferenceValue = warTable;
        kSo.FindProperty("shelfSprite").objectReferenceValue = shelf;
        kSo.FindProperty("chestSprite").objectReferenceValue = chest;
        kSo.ApplyModifiedPropertiesWithoutUndo();
        keepMap.BuildMap();

        // Relocate Nữ Hoàng Đấu Trường (ArenaChampion_NPC) into the Crimson Champion Throne Hall
        if (champTf != null)
        {
            champTf.SetParent(keepRoot.transform, false);
            Vector2 cPos = keepMap.ChampionLocal;
            champTf.localPosition = new Vector3(cPos.x, cPos.y, 0f);
            champTf.localRotation = Quaternion.identity;
            champTf.localScale = Vector3.one * 0.72f;

            CompanionNPC25D comp = champTf.GetComponent<CompanionNPC25D>();
            if (comp != null)
            {
                SerializedObject cSo = new SerializedObject(comp);
                cSo.FindProperty("interactRadius").floatValue = 1.65f;
                cSo.ApplyModifiedPropertiesWithoutUndo();
                comp.UpdateDepthSort();
            }
            Debug.Log($"[SetupFantasiaArenaKeep] Moved {ChampionObjName} into {KeepRootName} at ({cPos.x:F2}, {cPos.y:F2}), scale=0.72.");
        }
        else
        {
            Debug.LogWarning($"[SetupFantasiaArenaKeep] {ChampionObjName} not found in scene!");
        }

        keepRoot.SetActive(false);

        if (zm != null)
        {
            SerializedObject zmSo = new SerializedObject(zm);
            zmSo.FindProperty("fantasiaArenaKeepRoot").objectReferenceValue = keepRoot;
            zmSo.FindProperty("fantasiaArenaKeepMap").objectReferenceValue = keepMap;
            zmSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(zm);
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Debug.Log("[SetupFantasiaArenaKeep] Built 20x14 Fantasia Arena Keep Interior and saved SampleScene.unity.");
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
