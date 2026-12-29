using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Creates and wires the colossal 108x108 Ancient Vietnamese Tet City ("Vạn Xuân Thành")
/// in FantasiaVanXuanRoot (runtime procedural generation keeps SampleScene.unity compact),
/// configures exact isometric pivots in Assets/Sprites/FantasiaVanXuan/, wires
/// ZoneTransitionManager25D, and wires FantasiaForestMap25D.vanXuanLanternSprite.
/// </summary>
public static class SetupFantasiaVanXuan
{
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string VxFolder = "Assets/Sprites/FantasiaVanXuan";
    private const string VxRootName = "FantasiaVanXuanRoot";

    [MenuItem("Tools/Setup Van Xuan Thanh (Tet City)")]
    public static void MenuRunSetup() => RunSetup(silent: false, forceOpenScene: false);

    public static void RunBatch() => RunSetup(silent: false, forceOpenScene: true);

    private static void RunSetup(bool silent, bool forceOpenScene)
    {
        if (!Directory.Exists(VxFolder))
        {
            if (!silent) Debug.LogError($"[SetupFantasiaVanXuan] Missing folder: {VxFolder}");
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

        Sprite g0 = ConfigureSingle($"{VxFolder}/vx_ground_00.png", new Vector2(0.5f, 0.5f));
        Sprite g1 = ConfigureSingle($"{VxFolder}/vx_ground_01.png", new Vector2(0.5f, 0.5f));
        Sprite g2 = ConfigureSingle($"{VxFolder}/vx_ground_02.png", new Vector2(0.5f, 0.5f));
        Sprite pathSp = ConfigureSingle($"{VxFolder}/vx_path_00.png", new Vector2(0.5f, 0.5f));
        Sprite daoPhai = ConfigureSingle($"{VxFolder}/vx_tree_dao_phai.png", new Vector2(0.5f, 0.14f));
        Sprite daoBich = ConfigureSingle($"{VxFolder}/vx_tree_dao_bich.png", new Vector2(0.5f, 0.14f));
        Sprite maiVang = ConfigureSingle($"{VxFolder}/vx_tree_mai_vang.png", new Vector2(0.5f, 0.14f));
        Sprite daoPot = ConfigureSingle($"{VxFolder}/vx_tree_dao_pot.png", new Vector2(0.5f, 0.08f));
        Sprite maiPot = ConfigureSingle($"{VxFolder}/vx_tree_mai_pot.png", new Vector2(0.5f, 0.08f));
        Sprite quatPot = ConfigureSingle($"{VxFolder}/vx_tree_quat.png", new Vector2(0.5f, 0.08f));

        // Reuse authentic Vietnamese & Imperial assets
        Sprite waterSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaChina/china_water_00.png");
        Sprite bridgeSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaChina/china_bridge.png");
        Sprite lanternSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaChina/china_lantern.png");
        Sprite gateSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaForest/vn_village_gate_00.png");
        Sprite innSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaForest/vn_village_inn_00.png");
        Sprite houseTileSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaForest/vn_village_house_tile_00.png");
        Sprite blacksmithSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaForest/vn_village_blacksmith_00.png");
        Sprite stallSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaForest/vn_village_stall_00.png");
        Sprite wellSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaForest/vn_village_well_00.png");
        Sprite d0 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaChina/china_decor_00.png");
        Sprite d1 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaChina/china_decor_01.png");
        Sprite d2 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaChina/china_decor_02.png");
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        ZoneTransitionManager25D zm = Object.FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        CameraFollow25D camFollow = Object.FindAnyObjectByType<CameraFollow25D>(FindObjectsInactive.Include);
        FantasiaForestMap25D forestMap = Object.FindAnyObjectByType<FantasiaForestMap25D>(FindObjectsInactive.Include);

        GameObject oldRoot = FindRoot(VxRootName);
        if (oldRoot != null) Object.DestroyImmediate(oldRoot);

        GameObject vxRoot = new GameObject(VxRootName);
        vxRoot.transform.position = Vector3.zero;
        if (camFollow != null) vxRoot.transform.rotation = camFollow.transform.rotation;
        else if (forestMap != null) vxRoot.transform.rotation = forestMap.transform.rotation;
        vxRoot.AddComponent<Billboard25D>();
        vxRoot.AddComponent<VanXuanPetalFall25D>();

        FantasiaVanXuanMap25D vxMap = vxRoot.AddComponent<FantasiaVanXuanMap25D>();
        SerializedObject so = new SerializedObject(vxMap);
        so.FindProperty("spriteMaterial").objectReferenceValue = spriteMat;
        AssignArray(so.FindProperty("groundSprites"), new[] { g0, g1, g2 });
        so.FindProperty("pathSprite").objectReferenceValue = pathSp;
        so.FindProperty("waterSprite").objectReferenceValue = waterSp;
        AssignArray(so.FindProperty("decorSprites"), new[] { d0, d1, d2 });
        so.FindProperty("daoPhaiTreeSprite").objectReferenceValue = daoPhai;
        so.FindProperty("daoBichTreeSprite").objectReferenceValue = daoBich;
        so.FindProperty("daoPotSprite").objectReferenceValue = daoPot;
        so.FindProperty("maiVangTreeSprite").objectReferenceValue = maiVang;
        so.FindProperty("maiPotSprite").objectReferenceValue = maiPot;
        so.FindProperty("quatPotSprite").objectReferenceValue = quatPot;
        so.FindProperty("gateSprite").objectReferenceValue = gateSp;
        so.FindProperty("palaceSprite").objectReferenceValue = innSp;
        so.FindProperty("innSprite").objectReferenceValue = innSp;
        so.FindProperty("villageHouseTileSprite").objectReferenceValue = houseTileSp;
        so.FindProperty("blacksmithSprite").objectReferenceValue = blacksmithSp;
        so.FindProperty("marketStallSprite").objectReferenceValue = stallSp;
        so.FindProperty("wellSprite").objectReferenceValue = wellSp;
        so.FindProperty("bridgeSprite").objectReferenceValue = bridgeSp;
        so.FindProperty("lanternSprite").objectReferenceValue = lanternSp;
        so.ApplyModifiedPropertiesWithoutUndo();

        // Keep root inactive & procedural (not baked) so SampleScene.unity stays compact!
        vxRoot.SetActive(false);

        if (forestMap != null)
        {
            SerializedObject fSo = new SerializedObject(forestMap);
            fSo.FindProperty("vanXuanLanternSprite").objectReferenceValue = lanternSp;
            fSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(forestMap);
        }

        if (zm != null)
        {
            SerializedObject zmSo = new SerializedObject(zm);
            zmSo.FindProperty("fantasiaVanXuanRoot").objectReferenceValue = vxRoot;
            zmSo.FindProperty("fantasiaVanXuanMap").objectReferenceValue = vxMap;
            zmSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(zm);
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);
        Debug.Log("[SetupFantasiaVanXuan] Created colossal 108x108 FantasiaVanXuanRoot and wired portal/transitions in SampleScene.unity.");
    }

    private static void AssignArray(SerializedProperty prop, Sprite[] sprites)
    {
        prop.arraySize = sprites.Length;
        for (int i = 0; i < sprites.Length; i++)
            prop.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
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
