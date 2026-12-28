using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds the massive 84x84 Hidden Ninja Village ("Làng Ninja - Mật Ẩn Thôn") in FantasiaNinjaRoot,
/// places the fortified Shinobi Gate at the north-east edge of FantasiaJapanRoot (grid 49.5, 12.5)
/// (rebuilding nothing destructive), and wires ZoneTransitionManager25D.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupFantasiaNinjaVillage
{
    private const string MarkerPath = "Library/SetupFantasiaNinjaVillage_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string NinjaFolder = "Assets/Sprites/FantasiaNinja";
    private const string NinjaRootName = "FantasiaNinjaRoot";
    private const string JapanRootName = "FantasiaJapanRoot";

    static SetupFantasiaNinjaVillage()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Ninja Village (84x84)")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    private static void RunSetup(bool silent)
    {
        if (!Directory.Exists(NinjaFolder))
        {
            if (!silent) Debug.LogError($"[SetupFantasiaNinjaVillage] Missing folder: {NinjaFolder}");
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
            ConfigureSingle($"{NinjaFolder}/ninja_ground_00.png", new Vector2(0.5f, 0.50f)),
            ConfigureSingle($"{NinjaFolder}/ninja_ground_01.png", new Vector2(0.5f, 0.50f)),
            ConfigureSingle($"{NinjaFolder}/ninja_ground_02.png", new Vector2(0.5f, 0.50f)),
            ConfigureSingle($"{NinjaFolder}/ninja_ground_03.png", new Vector2(0.5f, 0.50f)),
        };
        Sprite pathSprite = ConfigureSingle($"{NinjaFolder}/ninja_path_00.png", new Vector2(0.5f, 0.50f));
        Sprite waterSprite = ConfigureSingle($"{NinjaFolder}/ninja_water_00.png", new Vector2(0.5f, 0.50f));

        Sprite[] trees =
        {
            ConfigureSingle($"{NinjaFolder}/ninja_tree_00.png", new Vector2(0.5f, 0.14f)),
            ConfigureSingle($"{NinjaFolder}/ninja_tree_01.png", new Vector2(0.5f, 0.12f)),
            ConfigureSingle($"{NinjaFolder}/ninja_tree_02.png", new Vector2(0.5f, 0.12f)),
            ConfigureSingle($"{NinjaFolder}/ninja_tree_03.png", new Vector2(0.5f, 0.12f)),
            ConfigureSingle($"{NinjaFolder}/ninja_tree_04.png", new Vector2(0.5f, 0.14f)),
            ConfigureSingle($"{NinjaFolder}/ninja_tree_05.png", new Vector2(0.5f, 0.14f)),
        };
        Sprite[] decors =
        {
            ConfigureSingle($"{NinjaFolder}/ninja_decor_00.png", new Vector2(0.5f, 0.18f)),
            ConfigureSingle($"{NinjaFolder}/ninja_decor_01.png", new Vector2(0.5f, 0.18f)),
            ConfigureSingle($"{NinjaFolder}/ninja_decor_02.png", new Vector2(0.5f, 0.16f)),
            ConfigureSingle($"{NinjaFolder}/ninja_decor_03.png", new Vector2(0.5f, 0.18f)),
            ConfigureSingle($"{NinjaFolder}/ninja_decor_04.png", new Vector2(0.5f, 0.18f)),
            ConfigureSingle($"{NinjaFolder}/ninja_decor_05.png", new Vector2(0.5f, 0.18f)),
        };

        Sprite gateSprite = ConfigureSingle($"{NinjaFolder}/ninja_gate.png", new Vector2(0.5f, 0.12f));
        Sprite dojoSprite = ConfigureSingle($"{NinjaFolder}/ninja_dojo.png", new Vector2(0.5f, 0.14f));
        Sprite towerSprite = ConfigureSingle($"{NinjaFolder}/ninja_watchtower.png", new Vector2(0.5f, 0.10f));
        Sprite houseSprite = ConfigureSingle($"{NinjaFolder}/ninja_house.png", new Vector2(0.5f, 0.16f));
        Sprite stallSprite = ConfigureSingle($"{NinjaFolder}/ninja_stall.png", new Vector2(0.5f, 0.16f));
        Sprite wellSprite = ConfigureSingle($"{NinjaFolder}/ninja_well.png", new Vector2(0.5f, 0.18f));
        Sprite dummySprite = ConfigureSingle($"{NinjaFolder}/ninja_dummy.png", new Vector2(0.5f, 0.12f));
        Sprite lanternSprite = ConfigureSingle($"{NinjaFolder}/ninja_lantern.png", new Vector2(0.5f, 0.10f));
        Sprite bridgeSprite = ConfigureSingle($"{NinjaFolder}/ninja_bridge.png", new Vector2(0.5f, 0.25f));

        ZoneTransitionManager25D zm = Object.FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        CameraFollow25D camFollow = Object.FindAnyObjectByType<CameraFollow25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        // 1. Build massive 84x84 FantasiaNinjaRoot
        GameObject oldNinja = FindRoot(NinjaRootName);
        if (oldNinja != null) Object.DestroyImmediate(oldNinja);

        GameObject ninjaRoot = new GameObject(NinjaRootName);
        ninjaRoot.transform.position = Vector3.zero;
        if (camFollow != null) ninjaRoot.transform.rotation = camFollow.transform.rotation;
        ninjaRoot.AddComponent<Billboard25D>();
        ninjaRoot.AddComponent<NinjaLeafFall25D>();

        FantasiaNinjaVillageMap25D ninjaMap = ninjaRoot.AddComponent<FantasiaNinjaVillageMap25D>();
        SerializedObject nSo = new SerializedObject(ninjaMap);
        nSo.FindProperty("spriteMaterial").objectReferenceValue = spriteMat;
        AssignSpriteArray(nSo.FindProperty("groundSprites"), grounds);
        nSo.FindProperty("pathSprite").objectReferenceValue = pathSprite;
        nSo.FindProperty("waterSprite").objectReferenceValue = waterSprite;
        AssignSpriteArray(nSo.FindProperty("treeSprites"), trees);
        AssignSpriteArray(nSo.FindProperty("decorSprites"), decors);
        nSo.FindProperty("gateSprite").objectReferenceValue = gateSprite;
        nSo.FindProperty("dojoSprite").objectReferenceValue = dojoSprite;
        nSo.FindProperty("watchtowerSprite").objectReferenceValue = towerSprite;
        nSo.FindProperty("houseSprite").objectReferenceValue = houseSprite;
        nSo.FindProperty("stallSprite").objectReferenceValue = stallSprite;
        nSo.FindProperty("wellSprite").objectReferenceValue = wellSprite;
        nSo.FindProperty("dummySprite").objectReferenceValue = dummySprite;
        nSo.FindProperty("lanternSprite").objectReferenceValue = lanternSprite;
        nSo.FindProperty("bridgeSprite").objectReferenceValue = bridgeSprite;
        nSo.ApplyModifiedPropertiesWithoutUndo();
        ninjaMap.BuildVillage();

        ninjaRoot.SetActive(false);

        // 2. Non-destructively place the Ninja Village Gate at the north-east edge of FantasiaJapanRoot!
        GameObject japanRoot = FindRoot(JapanRootName);
        if (japanRoot != null && gateSprite != null)
        {
            FantasiaJapanMap25D japanMap = japanRoot.GetComponent<FantasiaJapanMap25D>();
            Transform propsTf = japanRoot.transform.Find("GeneratedJapan/StructuresAndFlora");
            if (japanMap != null && propsTf != null)
            {
                Vector2 gateLocal = japanMap.GridToLocal(49.5f, 12.5f);

                // Clear sakura trees blocking the fortified Shinobi Gate entrance
                List<GameObject> toClear = new List<GameObject>();
                for (int i = 0; i < propsTf.childCount; i++)
                {
                    Transform ch = propsTf.GetChild(i);
                    if (ch.name == "Japan_To_Ninja_Gate" || ch.name.StartsWith("Japan_Ninja_Lantern")) continue;
                    Vector2 cp = new Vector2(ch.localPosition.x, ch.localPosition.y);
                    if (Vector2.Distance(cp, gateLocal) <= 2.35f) toClear.Add(ch.gameObject);
                }
                foreach (GameObject g in toClear) Object.DestroyImmediate(g);

                Transform oldGate = propsTf.Find("Japan_To_Ninja_Gate");
                if (oldGate != null) Object.DestroyImmediate(oldGate.gameObject);

                GameObject gObj = new GameObject("Japan_To_Ninja_Gate");
                gObj.transform.SetParent(propsTf, false);
                gObj.transform.localPosition = new Vector3(gateLocal.x, gateLocal.y, 0f);
                gObj.transform.localScale = Vector3.one * 1.06f;
                SpriteRenderer sr = gObj.AddComponent<SpriteRenderer>();
                sr.sprite = gateSprite;
                if (spriteMat != null) sr.sharedMaterial = spriteMat;
                sr.sortingOrder = -Mathf.RoundToInt(gateLocal.y * 100f);

                if (lanternSprite != null)
                {
                    PlaceHelperProp(propsTf, "Japan_Ninja_Lantern_L", lanternSprite, gateLocal + new Vector2(-1.65f, -0.55f), 0.60f, spriteMat);
                    PlaceHelperProp(propsTf, "Japan_Ninja_Lantern_R", lanternSprite, gateLocal + new Vector2(1.65f, -0.55f), 0.60f, spriteMat);
                }
            }
        }

        // 3. Wire ZoneTransitionManager25D
        if (zm != null)
        {
            SerializedObject zmSo = new SerializedObject(zm);
            zmSo.FindProperty("fantasiaNinjaRoot").objectReferenceValue = ninjaRoot;
            zmSo.FindProperty("fantasiaNinjaMap").objectReferenceValue = ninjaMap;
            zmSo.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[SetupFantasiaNinjaVillage] Built massive 84x84 Hidden Ninja Village and linked north-east gate in FantasiaJapanRoot.");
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
