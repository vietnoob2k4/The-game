using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds the creative 56x56 Cherry-Blossom Japanese Sanctuary ("Nhật Bản - Xứ Hoa Anh Đào")
/// in FantasiaJapanRoot with all sakura-pink trees, bamboo, grass, flowers, cerulean koi pond,
/// vermilion drum bridge, Senbon Torii avenue, grand pagoda shrine, tea houses, stone lanterns,
/// and falling sakura petals. Non-destructively places the vermilion Torii gate at the north-east
/// bamboo edge of FantasiaForestRoot (grid 36, 2.5) and wires ZoneTransitionManager25D.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupFantasiaJapan
{
    private const string MarkerPath = "Library/SetupFantasiaJapan_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string JapanFolder = "Assets/Sprites/FantasiaJapan";
    private const string JapanRootName = "FantasiaJapanRoot";
    private const string ForestRootName = "FantasiaForestRoot";

    static SetupFantasiaJapan()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Fantasia Japan (Sakura)")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    private static void RunSetup(bool silent)
    {
        if (!Directory.Exists(JapanFolder))
        {
            if (!silent) Debug.LogError($"[SetupFantasiaJapan] Missing folder: {JapanFolder}");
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
            ConfigureSingle($"{JapanFolder}/japan_ground_00.png", new Vector2(0.5f, 0.50f)),
            ConfigureSingle($"{JapanFolder}/japan_ground_01.png", new Vector2(0.5f, 0.50f)),
            ConfigureSingle($"{JapanFolder}/japan_ground_02.png", new Vector2(0.5f, 0.50f)),
            ConfigureSingle($"{JapanFolder}/japan_ground_03.png", new Vector2(0.5f, 0.50f)),
        };
        Sprite pathSprite = ConfigureSingle($"{JapanFolder}/japan_path_00.png", new Vector2(0.5f, 0.50f));
        Sprite waterSprite = ConfigureSingle($"{JapanFolder}/japan_water_00.png", new Vector2(0.5f, 0.50f));

        Sprite[] trees =
        {
            ConfigureSingle($"{JapanFolder}/japan_tree_00.png", new Vector2(0.5f, 0.14f)),
            ConfigureSingle($"{JapanFolder}/japan_tree_01.png", new Vector2(0.5f, 0.12f)),
            ConfigureSingle($"{JapanFolder}/japan_tree_02.png", new Vector2(0.5f, 0.12f)),
            ConfigureSingle($"{JapanFolder}/japan_tree_03.png", new Vector2(0.5f, 0.12f)),
            ConfigureSingle($"{JapanFolder}/japan_tree_04.png", new Vector2(0.5f, 0.14f)),
            ConfigureSingle($"{JapanFolder}/japan_tree_05.png", new Vector2(0.5f, 0.14f)),
        };

        Sprite[] decors =
        {
            ConfigureSingle($"{JapanFolder}/japan_decor_00.png", new Vector2(0.5f, 0.18f)),
            ConfigureSingle($"{JapanFolder}/japan_decor_01.png", new Vector2(0.5f, 0.18f)),
            ConfigureSingle($"{JapanFolder}/japan_decor_02.png", new Vector2(0.5f, 0.16f)),
            ConfigureSingle($"{JapanFolder}/japan_decor_03.png", new Vector2(0.5f, 0.18f)),
            ConfigureSingle($"{JapanFolder}/japan_decor_04.png", new Vector2(0.5f, 0.18f)),
            ConfigureSingle($"{JapanFolder}/japan_decor_05.png", new Vector2(0.5f, 0.18f)),
        };

        Sprite toriiGate = ConfigureSingle($"{JapanFolder}/japan_torii_gate.png", new Vector2(0.5f, 0.12f));
        Sprite shrine = ConfigureSingle($"{JapanFolder}/japan_shrine.png", new Vector2(0.5f, 0.14f));
        Sprite house = ConfigureSingle($"{JapanFolder}/japan_house.png", new Vector2(0.5f, 0.16f));
        Sprite stall = ConfigureSingle($"{JapanFolder}/japan_stall.png", new Vector2(0.5f, 0.16f));
        Sprite basin = ConfigureSingle($"{JapanFolder}/japan_basin.png", new Vector2(0.5f, 0.18f));
        Sprite lantern = ConfigureSingle($"{JapanFolder}/japan_lantern.png", new Vector2(0.5f, 0.10f));
        Sprite bridge = ConfigureSingle($"{JapanFolder}/japan_bridge.png", new Vector2(0.5f, 0.25f));

        ZoneTransitionManager25D zm = Object.FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        CameraFollow25D camFollow = Object.FindAnyObjectByType<CameraFollow25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        // 1. Build or rebuild FantasiaJapanRoot (initially inactive)
        GameObject oldJapan = FindRoot(JapanRootName);
        if (oldJapan != null) Object.DestroyImmediate(oldJapan);

        GameObject japanRoot = new GameObject(JapanRootName);
        japanRoot.transform.position = Vector3.zero;
        if (camFollow != null) japanRoot.transform.rotation = camFollow.transform.rotation;
        japanRoot.AddComponent<Billboard25D>();
        japanRoot.AddComponent<SakuraPetalFall25D>();

        FantasiaJapanMap25D japanMap = japanRoot.AddComponent<FantasiaJapanMap25D>();
        SerializedObject jSo = new SerializedObject(japanMap);
        jSo.FindProperty("spriteMaterial").objectReferenceValue = spriteMat;
        AssignSpriteArray(jSo.FindProperty("groundSprites"), grounds);
        jSo.FindProperty("pathSprite").objectReferenceValue = pathSprite;
        jSo.FindProperty("waterSprite").objectReferenceValue = waterSprite;
        AssignSpriteArray(jSo.FindProperty("treeSprites"), trees);
        AssignSpriteArray(jSo.FindProperty("decorSprites"), decors);
        jSo.FindProperty("toriiGateSprite").objectReferenceValue = toriiGate;
        jSo.FindProperty("shrineSprite").objectReferenceValue = shrine;
        jSo.FindProperty("houseSprite").objectReferenceValue = house;
        jSo.FindProperty("stallSprite").objectReferenceValue = stall;
        jSo.FindProperty("basinSprite").objectReferenceValue = basin;
        jSo.FindProperty("lanternSprite").objectReferenceValue = lantern;
        jSo.FindProperty("bridgeSprite").objectReferenceValue = bridge;
        jSo.ApplyModifiedPropertiesWithoutUndo();
        japanMap.BuildJapanMap();

        japanRoot.SetActive(false);

        // 2. Non-destructively place the vermilion Torii Gate on the north-east bamboo edge of FantasiaForestRoot!
        GameObject forestRoot = FindRoot(ForestRootName);
        if (forestRoot != null && toriiGate != null)
        {
            FantasiaForestMap25D forestMap = forestRoot.GetComponent<FantasiaForestMap25D>();
            Transform propsTf = forestRoot.transform.Find("GeneratedForest/PropsAndTrees");
            if (forestMap != null && propsTf != null)
            {
                Vector2 toriiLocal = forestMap.GridToLocal(36f, 2.5f);

                // Clear dense bamboo/trees overlapping the Torii gate doorway so it stands unmistakably visible!
                List<GameObject> toClear = new List<GameObject>();
                for (int i = 0; i < propsTf.childCount; i++)
                {
                    Transform ch = propsTf.GetChild(i);
                    if (ch.name == "Forest_To_Japan_Torii" || ch.name.StartsWith("Forest_Japan_Lantern")) continue;
                    Vector2 cp = new Vector2(ch.localPosition.x, ch.localPosition.y);
                    if (Vector2.Distance(cp, toriiLocal) <= 2.15f)
                    {
                        toClear.Add(ch.gameObject);
                    }
                }
                foreach (GameObject g in toClear) Object.DestroyImmediate(g);

                Transform oldTorii = propsTf.Find("Forest_To_Japan_Torii");
                if (oldTorii != null) Object.DestroyImmediate(oldTorii.gameObject);

                GameObject toriiObj = new GameObject("Forest_To_Japan_Torii");
                toriiObj.transform.SetParent(propsTf, false);
                toriiObj.transform.localPosition = new Vector3(toriiLocal.x, toriiLocal.y, 0f);
                toriiObj.transform.localRotation = Quaternion.identity;
                toriiObj.transform.localScale = Vector3.one * 0.98f;
                SpriteRenderer tSr = toriiObj.AddComponent<SpriteRenderer>();
                tSr.sprite = toriiGate;
                if (spriteMat != null) tSr.sharedMaterial = spriteMat;
                tSr.sortingOrder = -Mathf.RoundToInt(toriiLocal.y * 100f);

                // Frame the forest Torii entrance with two glowing Japanese stone lanterns!
                if (lantern != null)
                {
                    PlaceHelperProp(propsTf, "Forest_Japan_Lantern_L", lantern, toriiLocal + new Vector2(-1.45f, -0.55f), 0.58f, spriteMat);
                    PlaceHelperProp(propsTf, "Forest_Japan_Lantern_R", lantern, toriiLocal + new Vector2(1.45f, -0.55f), 0.58f, spriteMat);
                }
            }
        }

        // 3. Wire ZoneTransitionManager25D
        if (zm != null)
        {
            SerializedObject zmSo = new SerializedObject(zm);
            zmSo.FindProperty("fantasiaJapanRoot").objectReferenceValue = japanRoot;
            zmSo.FindProperty("fantasiaJapanMap").objectReferenceValue = japanMap;
            zmSo.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[SetupFantasiaJapan] Built 56x56 Sakura Japan map ('Nhật Bản - Xứ Hoa Anh Đào') and placed Torii gate at FantasiaForest north-east edge.");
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
