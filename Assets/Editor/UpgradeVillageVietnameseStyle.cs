using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Non-destructive upgrade converting the Fantasia Starting Village from ancient Western-style
/// buildings to ancient Vietnamese-style buildings & scenery, and adding 6 new houses
/// (9 residential houses + Đình làng/Quán trọ cổ + Lò rèn cổ = 11 buildings total).
/// Preserves all NPCs, guards, villagers, quests, FantasiaHouseRoot, and other maps untouched.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class UpgradeVillageVietnameseStyle
{
    private const string MarkerPath = "Library/UpgradeVillageVietnameseStyle_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string SpritesFolder = "Assets/Sprites/FantasiaForest";

    static UpgradeVillageVietnameseStyle()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunUpgrade(silent: true);
        };
    }

    [MenuItem("Tools/Upgrade Starting Village to Ancient Vietnamese Style")]
    public static void MenuRunUpgrade() => RunUpgrade(silent: false);

    public static void RunUpgrade(bool silent = false)
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        GameObject forestRoot = FindByNameInScene("FantasiaForestRoot");
        if (forestRoot == null)
        {
            if (!silent) Debug.LogError("[UpgradeVillageVietnameseStyle] FantasiaForestRoot not found.");
            return;
        }

        FantasiaForestMap25D forestMap = forestRoot.GetComponent<FantasiaForestMap25D>();
        if (forestMap == null)
        {
            if (!silent) Debug.LogError("[UpgradeVillageVietnameseStyle] FantasiaForestMap25D component missing.");
            return;
        }

        Sprite houseTile = ConfigureSingleSprite($"{SpritesFolder}/vn_village_house_tile_00.png", new Vector2(0.5f, 0.14f));
        Sprite houseThatch = ConfigureSingleSprite($"{SpritesFolder}/vn_village_house_thatch_00.png", new Vector2(0.5f, 0.14f));
        Sprite inn = ConfigureSingleSprite($"{SpritesFolder}/vn_village_inn_00.png", new Vector2(0.5f, 0.14f));
        Sprite blacksmith = ConfigureSingleSprite($"{SpritesFolder}/vn_village_blacksmith_00.png", new Vector2(0.5f, 0.14f));
        Sprite stall = ConfigureSingleSprite($"{SpritesFolder}/vn_village_stall_00.png", new Vector2(0.5f, 0.14f));
        Sprite well = ConfigureSingleSprite($"{SpritesFolder}/vn_village_well_00.png", new Vector2(0.5f, 0.14f));
        Sprite gate = ConfigureSingleSprite($"{SpritesFolder}/vn_village_gate_00.png", new Vector2(0.5f, 0.08f));
        Sprite haystack = ConfigureSingleSprite($"{SpritesFolder}/vn_village_haystack_00.png", new Vector2(0.5f, 0.10f));
        Sprite riceCenter = ConfigureSingleSprite($"{SpritesFolder}/vn_rice_paddy_00.png", new Vector2(0.5f, 0.45f));
        Sprite riceLeft = ConfigureSingleSprite($"{SpritesFolder}/vn_rice_paddy_01.png", new Vector2(0.5f, 0.45f));
        Sprite riceRight = ConfigureSingleSprite($"{SpritesFolder}/vn_rice_paddy_02.png", new Vector2(0.5f, 0.45f));

        if (houseTile == null || houseThatch == null || inn == null)
        {
            if (!silent) Debug.LogError("[UpgradeVillageVietnameseStyle] Missing Vietnamese village sprites in Assets/Sprites/FantasiaForest.");
            return;
        }

        SerializedObject mapSo = new SerializedObject(forestMap);
        mapSo.FindProperty("cottageSprite").objectReferenceValue = houseTile;
        mapSo.FindProperty("villageHouseSprite").objectReferenceValue = houseTile;
        mapSo.FindProperty("villageHouseThatchSprite").objectReferenceValue = houseThatch;
        mapSo.FindProperty("villageInnSprite").objectReferenceValue = inn;
        mapSo.FindProperty("villageBlacksmithSprite").objectReferenceValue = blacksmith;
        mapSo.FindProperty("villageStallSprite").objectReferenceValue = stall;
        mapSo.FindProperty("villageWellSprite").objectReferenceValue = well;
        mapSo.FindProperty("villageGateSprite").objectReferenceValue = gate;
        mapSo.FindProperty("villageHaystackSprite").objectReferenceValue = haystack;
        mapSo.FindProperty("fieldWindmillSprite").objectReferenceValue = houseThatch;
        mapSo.FindProperty("fieldWindmillSailsSprite").objectReferenceValue = null;
        if (riceCenter != null)
        {
            mapSo.FindProperty("fieldWheatSprite").objectReferenceValue = riceCenter;
            SerializedProperty swayArr = mapSo.FindProperty("fieldWheatSwayFrames");
            Sprite[] riceCycle = { riceLeft ?? riceCenter, riceCenter, riceRight ?? riceCenter, riceCenter };
            swayArr.arraySize = riceCycle.Length;
            for (int i = 0; i < riceCycle.Length; i++)
            {
                swayArr.GetArrayElementAtIndex(i).objectReferenceValue = riceCycle[i];
            }
        }
        mapSo.ApplyModifiedPropertiesWithoutUndo();

        forestMap.BuildForest();

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[UpgradeVillageVietnameseStyle] Converted starting village to Ancient Vietnamese style with 6 additional houses, village gate, banyan trees, bamboo hedges, and haystacks.");
    }

    private static Sprite ConfigureSingleSprite(string assetPath, Vector2 pivot)
    {
        if (!File.Exists(assetPath)) return null;
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null)
        {
            bool changed = false;
            if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; changed = true; }
            if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; changed = true; }
            if (Mathf.Abs(importer.spritePixelsPerUnit - 100f) > 0.01f) { importer.spritePixelsPerUnit = 100f; changed = true; }
            if (importer.wrapMode != TextureWrapMode.Clamp) { importer.wrapMode = TextureWrapMode.Clamp; changed = true; }
            if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; changed = true; }

            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (settings.spriteAlignment != (int)SpriteAlignment.Custom ||
                Vector2.Distance(settings.spritePivot, pivot) > 0.005f)
            {
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = pivot;
                importer.SetTextureSettings(settings);
                changed = true;
            }
            if (changed) importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private static GameObject FindByNameInScene(string objName)
    {
        Scene scene = SceneManager.GetActiveScene();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == objName) return root;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == objName) return t.gameObject;
            }
        }
        return null;
    }
}
