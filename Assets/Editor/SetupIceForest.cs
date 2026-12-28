using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds the expansive 76x76 Frozen Forest ("Rừng Băng Giá") in FantasiaIceForestRoot
/// with snow-white trees, silver bamboo, white frost grass/bushes, glowing ice crystals,
/// snow-blanketed cabins, frozen wooden bridges, and falling snow.
/// Non-destructively places the frosted marble Ice Gate at the west edge of FantasiaForestRoot
/// (end of Path A, grid 3.0, 21.0, flipped to face SE into the forest) and wires ZoneTransitionManager25D.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupIceForest
{
    private const string MarkerPath = "Library/SetupIceForest_v2.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string IceFolder = "Assets/Sprites/FantasiaIceForest";
    private const string IceCityFolder = "Assets/Sprites/FantasiaIceCity";
    private const string IceRootName = "FantasiaIceForestRoot";
    private const string IceCityRootName = "FantasiaIceCityRoot";
    private const string ForestRootName = "FantasiaForestRoot";

    static SetupIceForest()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Frozen Forest (76x76)")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    private static void RunSetup(bool silent)
    {
        if (!Directory.Exists(IceFolder))
        {
            if (!silent) Debug.LogError($"[SetupIceForest] Missing folder: {IceFolder}");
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

        Sprite[] grounds =
        {
            ConfigureSingle($"{IceFolder}/ice_ground_00.png", new Vector2(0.5f, 0.50f)),
            ConfigureSingle($"{IceFolder}/ice_ground_01.png", new Vector2(0.5f, 0.50f)),
            ConfigureSingle($"{IceFolder}/ice_ground_02.png", new Vector2(0.5f, 0.50f)),
            ConfigureSingle($"{IceFolder}/ice_ground_03.png", new Vector2(0.5f, 0.50f)),
        };
        Sprite pathSprite = ConfigureSingle($"{IceFolder}/ice_path_00.png", new Vector2(0.5f, 0.50f));
        Sprite waterSprite = ConfigureSingle($"{IceFolder}/ice_water_00.png", new Vector2(0.5f, 0.50f));

        Sprite[] trees =
        {
            ConfigureSingle($"{IceFolder}/ice_tree_00.png", new Vector2(0.5f, 0.12f)),
            ConfigureSingle($"{IceFolder}/ice_tree_01.png", new Vector2(0.5f, 0.12f)),
            ConfigureSingle($"{IceFolder}/ice_tree_02.png", new Vector2(0.5f, 0.10f)),
            ConfigureSingle($"{IceFolder}/ice_tree_03.png", new Vector2(0.5f, 0.10f)),
            ConfigureSingle($"{IceFolder}/ice_tree_04.png", new Vector2(0.5f, 0.10f)),
            ConfigureSingle($"{IceFolder}/ice_tree_05.png", new Vector2(0.5f, 0.12f)),
        };

        Sprite[] decors =
        {
            ConfigureSingle($"{IceFolder}/ice_decor_00.png", new Vector2(0.5f, 0.18f)),
            ConfigureSingle($"{IceFolder}/ice_decor_01.png", new Vector2(0.5f, 0.18f)),
            ConfigureSingle($"{IceFolder}/ice_decor_02.png", new Vector2(0.5f, 0.18f)),
            ConfigureSingle($"{IceFolder}/ice_decor_03.png", new Vector2(0.5f, 0.18f)),
            ConfigureSingle($"{IceFolder}/ice_decor_04.png", new Vector2(0.5f, 0.18f)),
            ConfigureSingle($"{IceFolder}/ice_decor_05.png", new Vector2(0.5f, 0.18f)),
        };

        Sprite gateSprite = ConfigureSingle($"{IceFolder}/ice_gate.png", new Vector2(0.5f, 0.12f));
        Sprite cabinSprite = ConfigureSingle($"{IceFolder}/ice_cabin.png", new Vector2(0.5f, 0.14f));
        Sprite crystalSprite = ConfigureSingle($"{IceFolder}/ice_crystal.png", new Vector2(0.5f, 0.14f));
        Sprite bridgeSprite = ConfigureSingle($"{IceFolder}/ice_bridge.png", new Vector2(0.5f, 0.22f));
        Sprite lanternSprite = ConfigureSingle($"{IceFolder}/ice_lantern.png", new Vector2(0.5f, 0.08f));

        // 1b. Configure Ice City glacier-marble architecture sprites
        Sprite iceCastle = ConfigureSingle($"{IceCityFolder}/ice_castle.png", new Vector2(0.5f, 0.12f));
        Sprite iceTownhouse = ConfigureSingle($"{IceCityFolder}/ice_townhouse.png", new Vector2(0.5f, 0.12f));
        Sprite iceFountain = ConfigureSingle($"{IceCityFolder}/ice_fountain.png", new Vector2(0.5f, 0.20f));
        Sprite icePlaza = ConfigureSingle($"{IceCityFolder}/ice_plaza.png", new Vector2(0.5f, 0.50f));
        Sprite iceBench = ConfigureSingle($"{IceCityFolder}/ice_bench.png", new Vector2(0.5f, 0.16f));
        Sprite iceUrn = ConfigureSingle($"{IceCityFolder}/ice_urn.png", new Vector2(0.5f, 0.12f));

        ZoneTransitionManager25D zm = Object.FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        CameraFollow25D camFollow = Object.FindAnyObjectByType<CameraFollow25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        // 1. Build 76x76 FantasiaIceForestRoot (initially inactive)
        GameObject oldIce = FindRoot(IceRootName);
        if (oldIce != null) Object.DestroyImmediate(oldIce);

        GameObject iceRoot = new GameObject(IceRootName);
        iceRoot.transform.position = Vector3.zero;
        if (camFollow != null) iceRoot.transform.rotation = camFollow.transform.rotation;
        iceRoot.AddComponent<Billboard25D>();
        iceRoot.AddComponent<FrostSnowFall25D>();

        FantasiaIceForestMap25D iceMap = iceRoot.AddComponent<FantasiaIceForestMap25D>();
        SerializedObject iSo = new SerializedObject(iceMap);
        iSo.FindProperty("spriteMaterial").objectReferenceValue = spriteMat;
        AssignSpriteArray(iSo.FindProperty("groundSprites"), grounds);
        iSo.FindProperty("pathSprite").objectReferenceValue = pathSprite;
        iSo.FindProperty("waterSprite").objectReferenceValue = waterSprite;
        AssignSpriteArray(iSo.FindProperty("treeSprites"), trees);
        AssignSpriteArray(iSo.FindProperty("decorSprites"), decors);
        iSo.FindProperty("gateSprite").objectReferenceValue = gateSprite;
        iSo.FindProperty("cabinSprite").objectReferenceValue = cabinSprite;
        iSo.FindProperty("crystalSprite").objectReferenceValue = crystalSprite;
        iSo.FindProperty("bridgeSprite").objectReferenceValue = bridgeSprite;
        iSo.FindProperty("lanternSprite").objectReferenceValue = lanternSprite;
        iSo.ApplyModifiedPropertiesWithoutUndo();
        iceMap.BuildIceForest();

        // 1c. Place Ice City Gate at the east corner road of Frozen Forest (grid 70.5, 40.0, flipped to face NW down crossroad!)
        Transform iceProps = iceRoot.transform.Find("GeneratedIceForest/StructuresAndFlora");
        if (iceProps != null && gateSprite != null)
        {
            Vector2 cityGateLocal = iceMap.GridToLocal(70.5f, 40.0f);
            List<GameObject> toClearIce = new List<GameObject>();
            for (int i = 0; i < iceProps.childCount; i++)
            {
                Transform ch = iceProps.GetChild(i);
                if (ch.name == "IceForest_To_IceCity_Gate" || ch.name.StartsWith("IceCity_Gate_")) continue;
                Vector2 cp = new Vector2(ch.localPosition.x, ch.localPosition.y);
                if (Vector2.Distance(cp, cityGateLocal) <= 2.65f)
                    toClearIce.Add(ch.gameObject);
            }
            foreach (GameObject g in toClearIce) Object.DestroyImmediate(g);

            GameObject cgObj = new GameObject("IceForest_To_IceCity_Gate");
            cgObj.transform.SetParent(iceProps, false);
            cgObj.transform.localPosition = new Vector3(cityGateLocal.x, cityGateLocal.y, 0f);
            cgObj.transform.localScale = Vector3.one * 1.12f;
            SpriteRenderer cgSr = cgObj.AddComponent<SpriteRenderer>();
            cgSr.sprite = gateSprite;
            cgSr.flipX = true; // Native SW -> flip to face NW back along the east crossroad
            if (spriteMat != null) cgSr.sharedMaterial = spriteMat;
            cgSr.sortingOrder = -Mathf.RoundToInt(cityGateLocal.y * 100f);

            if (lanternSprite != null)
            {
                PlaceHelperProp(iceProps, "IceCity_Gate_Lantern_L", lanternSprite, cityGateLocal + new Vector2(-1.62f, -0.58f), 0.72f, spriteMat);
                PlaceHelperProp(iceProps, "IceCity_Gate_Lantern_R", lanternSprite, cityGateLocal + new Vector2(1.62f, -0.58f), 0.72f, spriteMat);
            }
            if (crystalSprite != null)
            {
                PlaceHelperProp(iceProps, "IceCity_Gate_Crystal_L", crystalSprite, cityGateLocal + new Vector2(-2.25f, 0.25f), 0.84f, spriteMat);
                PlaceHelperProp(iceProps, "IceCity_Gate_Crystal_R", crystalSprite, cityGateLocal + new Vector2(2.25f, 0.25f), 0.84f, spriteMat);
            }
        }
        iceRoot.SetActive(false);

        // 1d. Build grand 72x72 FantasiaIceCityRoot (initially inactive)
        GameObject oldIceCity = FindRoot(IceCityRootName);
        if (oldIceCity != null) Object.DestroyImmediate(oldIceCity);

        GameObject iceCityRoot = new GameObject(IceCityRootName);
        iceCityRoot.transform.position = Vector3.zero;
        if (camFollow != null) iceCityRoot.transform.rotation = camFollow.transform.rotation;
        iceCityRoot.AddComponent<Billboard25D>();
        iceCityRoot.AddComponent<FrostSnowFall25D>();

        FantasiaIceCityMap25D iceCityMap = iceCityRoot.AddComponent<FantasiaIceCityMap25D>();
        SerializedObject cSo = new SerializedObject(iceCityMap);
        cSo.FindProperty("spriteMaterial").objectReferenceValue = spriteMat;
        AssignSpriteArray(cSo.FindProperty("groundSprites"), grounds);
        cSo.FindProperty("plazaSprite").objectReferenceValue = icePlaza;
        cSo.FindProperty("pathSprite").objectReferenceValue = pathSprite;
        cSo.FindProperty("waterSprite").objectReferenceValue = waterSprite;
        AssignSpriteArray(cSo.FindProperty("treeSprites"), trees);
        AssignSpriteArray(cSo.FindProperty("decorSprites"), decors);
        cSo.FindProperty("gateSprite").objectReferenceValue = gateSprite;
        cSo.FindProperty("castleSprite").objectReferenceValue = iceCastle;
        cSo.FindProperty("townhouseSprite").objectReferenceValue = iceTownhouse;
        cSo.FindProperty("cabinSprite").objectReferenceValue = cabinSprite;
        cSo.FindProperty("fountainSprite").objectReferenceValue = iceFountain;
        cSo.FindProperty("bridgeSprite").objectReferenceValue = bridgeSprite;
        cSo.FindProperty("crystalSprite").objectReferenceValue = crystalSprite;
        cSo.FindProperty("lanternSprite").objectReferenceValue = lanternSprite;
        cSo.FindProperty("benchSprite").objectReferenceValue = iceBench;
        cSo.FindProperty("urnSprite").objectReferenceValue = iceUrn;
        cSo.ApplyModifiedPropertiesWithoutUndo();
        iceCityMap.BuildIceCity();
        iceCityRoot.SetActive(false);

        // 2. Non-destructively place the Ice Gate at the west edge of FantasiaForestRoot (Path A end: grid 3.0, 21.0)
        GameObject forestRoot = FindRoot(ForestRootName);
        if (forestRoot != null && gateSprite != null)
        {
            FantasiaForestMap25D forestMap = forestRoot.GetComponent<FantasiaForestMap25D>();
            Transform propsTf = forestRoot.transform.Find("GeneratedForest/PropsAndTrees");
            if (forestMap != null && propsTf != null)
            {
                Vector2 gateLocal = forestMap.GridToLocal(3.0f, 21.0f);

                List<GameObject> toClear = new List<GameObject>();
                for (int i = 0; i < propsTf.childCount; i++)
                {
                    Transform ch = propsTf.GetChild(i);
                    string cn = ch.name;
                    if (cn == "Forest_To_Ice_Gate" || cn.StartsWith("Ice_Gate_Lantern_") ||
                        cn == "Forest_To_Skeleton_Gate" || cn.StartsWith("Skeleton_Gate_Brazier_") ||
                        cn == "Forest_To_Japan_Torii" || cn.StartsWith("CaveEntrance") || cn.StartsWith("ForestToDemon"))
                        continue;
                    Vector2 cp = new Vector2(ch.localPosition.x, ch.localPosition.y);
                    if (Vector2.Distance(cp, gateLocal) <= 2.45f)
                        toClear.Add(ch.gameObject);
                }
                foreach (GameObject g in toClear) Object.DestroyImmediate(g);

                Transform oldGate = propsTf.Find("Forest_To_Ice_Gate");
                if (oldGate != null) Object.DestroyImmediate(oldGate.gameObject);

                GameObject gObj = new GameObject("Forest_To_Ice_Gate");
                gObj.transform.SetParent(propsTf, false);
                gObj.transform.localPosition = new Vector3(gateLocal.x, gateLocal.y, 0f);
                gObj.transform.localScale = Vector3.one * 1.06f;
                SpriteRenderer gSr = gObj.AddComponent<SpriteRenderer>();
                gSr.sprite = gateSprite;
                gSr.flipX = true; // Native SW -> flip to face SE welcoming players along Path A
                if (spriteMat != null) gSr.sharedMaterial = spriteMat;
                gSr.sortingOrder = -Mathf.RoundToInt(gateLocal.y * 100f);

                if (lanternSprite != null)
                {
                    PlaceHelperProp(propsTf, "Ice_Gate_Lantern_L", lanternSprite, gateLocal + new Vector2(-1.60f, -0.58f), 0.72f, spriteMat);
                    PlaceHelperProp(propsTf, "Ice_Gate_Lantern_R", lanternSprite, gateLocal + new Vector2(1.60f, -0.58f), 0.72f, spriteMat);
                }
            }
        }

        // 3. Wire ZoneTransitionManager25D
        if (zm != null)
        {
            SerializedObject zmSo = new SerializedObject(zm);
            zmSo.FindProperty("fantasiaIceForestRoot").objectReferenceValue = iceRoot;
            zmSo.FindProperty("fantasiaIceForestMap").objectReferenceValue = iceMap;
            zmSo.FindProperty("fantasiaIceCityRoot").objectReferenceValue = iceCityRoot;
            zmSo.FindProperty("fantasiaIceCityMap").objectReferenceValue = iceCityMap;
            zmSo.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[SetupIceForest] Built 76x76 Frozen Forest ('Rừng Băng Giá') with white snow trees/grass and west forest gate.");

        // Ensure the linked Tropical Beach builds deterministically right after Ice City exists
        SetupFantasiaBeach.RunSetup(silent: true);
    }

    private static void PlaceHelperProp(Transform parent, string name, Sprite s, Vector2 pos, float sc, Material mat)
    {
        Transform old = parent.Find(name);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        go.transform.localScale = Vector3.one * sc;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        if (mat != null) sr.sharedMaterial = mat;
        sr.sortingOrder = -Mathf.RoundToInt(pos.y * 100f);
    }

    private static Sprite ConfigureSingle(string assetPath, Vector2 pivot)
    {
        if (!File.Exists(assetPath)) return null;
        TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (imp != null)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 100f;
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

    private static void AssignSpriteArray(SerializedProperty prop, Sprite[] sprites)
    {
        prop.arraySize = sprites.Length;
        for (int i = 0; i < sprites.Length; i++)
            prop.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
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
