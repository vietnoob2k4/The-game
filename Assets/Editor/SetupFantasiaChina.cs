using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds the grand 80x80 Ancient China Imperial Realm ("Trung Nguyên Cổ Đại") in FantasiaChinaRoot,
/// places the crimson-and-gold Paifang Gate at the east end of the wooden boardwalk in FantasiaBeachRoot
/// (grid 70.0, 46.0, flipped to face NW back down the boardwalk), and wires ZoneTransitionManager25D.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupFantasiaChina
{
    private const string MarkerPath = "Library/SetupFantasiaChina_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string ChinaFolder = "Assets/Sprites/FantasiaChina";
    private const string ChinaRootName = "FantasiaChinaRoot";
    private const string BeachRootName = "FantasiaBeachRoot";

    static SetupFantasiaChina()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Ancient China (80x80)")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    public static void RunSetup(bool silent)
    {
        if (!Directory.Exists(ChinaFolder))
        {
            if (!silent) Debug.LogError($"[SetupFantasiaChina] Missing folder: {ChinaFolder}");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        GameObject beachRoot = FindRoot(BeachRootName);
        if (beachRoot == null)
        {
            if (!silent) Debug.LogWarning($"[SetupFantasiaChina] Missing {BeachRootName}; run Setup Tropical Beach first.");
            return;
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        Sprite[] grounds =
        {
            ConfigureSingle($"{ChinaFolder}/china_ground_00.png", new Vector2(0.5f, 0.50f)),
            ConfigureSingle($"{ChinaFolder}/china_ground_01.png", new Vector2(0.5f, 0.50f)),
            ConfigureSingle($"{ChinaFolder}/china_ground_02.png", new Vector2(0.5f, 0.50f)),
        };
        Sprite pathSprite = ConfigureSingle($"{ChinaFolder}/china_path_00.png", new Vector2(0.5f, 0.50f));
        Sprite waterSprite = ConfigureSingle($"{ChinaFolder}/china_water_00.png", new Vector2(0.5f, 0.50f));

        Sprite[] trees =
        {
            ConfigureSingle($"{ChinaFolder}/china_tree_00.png", new Vector2(0.5f, 0.14f)),
            ConfigureSingle($"{ChinaFolder}/china_tree_01.png", new Vector2(0.5f, 0.10f)),
            ConfigureSingle($"{ChinaFolder}/china_tree_02.png", new Vector2(0.5f, 0.12f)),
            ConfigureSingle($"{ChinaFolder}/china_tree_03.png", new Vector2(0.5f, 0.14f)),
        };
        Sprite[] decors =
        {
            ConfigureSingle($"{ChinaFolder}/china_decor_00.png", new Vector2(0.5f, 0.18f)),
            ConfigureSingle($"{ChinaFolder}/china_decor_01.png", new Vector2(0.5f, 0.18f)),
            ConfigureSingle($"{ChinaFolder}/china_decor_02.png", new Vector2(0.5f, 0.18f)),
        };

        Sprite gate = ConfigureSingle($"{ChinaFolder}/china_gate.png", new Vector2(0.5f, 0.12f));
        Sprite palace = ConfigureSingle($"{ChinaFolder}/china_palace.png", new Vector2(0.5f, 0.10f));
        Sprite house = ConfigureSingle($"{ChinaFolder}/china_house.png", new Vector2(0.5f, 0.14f));
        Sprite bridge = ConfigureSingle($"{ChinaFolder}/china_bridge.png", new Vector2(0.5f, 0.22f));
        Sprite lantern = ConfigureSingle($"{ChinaFolder}/china_lantern.png", new Vector2(0.5f, 0.08f));

        ZoneTransitionManager25D zm = Object.FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        CameraFollow25D camFollow = Object.FindAnyObjectByType<CameraFollow25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        // 1. Build 80x80 FantasiaChinaRoot (initially inactive)
        GameObject oldChina = FindRoot(ChinaRootName);
        if (oldChina != null) Object.DestroyImmediate(oldChina);

        GameObject chinaRoot = new GameObject(ChinaRootName);
        chinaRoot.transform.position = Vector3.zero;
        if (camFollow != null) chinaRoot.transform.rotation = camFollow.transform.rotation;
        chinaRoot.AddComponent<Billboard25D>();
        chinaRoot.AddComponent<ChinaPetalFall25D>();

        FantasiaChinaMap25D chinaMap = chinaRoot.AddComponent<FantasiaChinaMap25D>();
        SerializedObject cSo = new SerializedObject(chinaMap);
        cSo.FindProperty("spriteMaterial").objectReferenceValue = spriteMat;
        AssignSpriteArray(cSo.FindProperty("groundSprites"), grounds);
        cSo.FindProperty("pathSprite").objectReferenceValue = pathSprite;
        cSo.FindProperty("waterSprite").objectReferenceValue = waterSprite;
        AssignSpriteArray(cSo.FindProperty("treeSprites"), trees);
        AssignSpriteArray(cSo.FindProperty("decorSprites"), decors);
        cSo.FindProperty("gateSprite").objectReferenceValue = gate;
        cSo.FindProperty("palaceSprite").objectReferenceValue = palace;
        cSo.FindProperty("houseSprite").objectReferenceValue = house;
        cSo.FindProperty("bridgeSprite").objectReferenceValue = bridge;
        cSo.FindProperty("lanternSprite").objectReferenceValue = lantern;
        cSo.ApplyModifiedPropertiesWithoutUndo();
        chinaMap.BuildChinaMap();
        chinaRoot.SetActive(false);

        // 2. Non-destructively place the Imperial Paifang Gate at the east boardwalk edge of FantasiaBeachRoot (grid 70.0, 46.0)
        FantasiaBeachMap25D beachMap = beachRoot.GetComponent<FantasiaBeachMap25D>();
        Transform propsTf = beachRoot.transform.Find("GeneratedBeach/StructuresAndFlora");
        if (beachMap != null && propsTf != null && gate != null)
        {
            Vector2 gateLocal = beachMap.GridToLocal(70.0f, 46.0f);

            List<GameObject> toClear = new List<GameObject>();
            for (int i = 0; i < propsTf.childCount; i++)
            {
                Transform ch = propsTf.GetChild(i);
                string cn = ch.name;
                if (cn == "Beach_To_China_Gate" || cn.StartsWith("China_Gate_")) continue;
                Vector2 cp = new Vector2(ch.localPosition.x, ch.localPosition.y);
                if (Vector2.Distance(cp, gateLocal) <= 2.55f)
                    toClear.Add(ch.gameObject);
            }
            foreach (GameObject g in toClear) Object.DestroyImmediate(g);

            Transform oldGate = propsTf.Find("Beach_To_China_Gate");
            if (oldGate != null) Object.DestroyImmediate(oldGate.gameObject);

            GameObject gObj = new GameObject("Beach_To_China_Gate");
            gObj.transform.SetParent(propsTf, false);
            gObj.transform.localPosition = new Vector3(gateLocal.x, gateLocal.y, 0f);
            gObj.transform.localScale = Vector3.one * 1.12f;
            SpriteRenderer sr = gObj.AddComponent<SpriteRenderer>();
            sr.sprite = gate;
            sr.flipX = true; // Native SW -> flip to face NW back down the boardwalk promenade!
            if (spriteMat != null) sr.sharedMaterial = spriteMat;
            sr.sortingOrder = -Mathf.RoundToInt(gateLocal.y * 100f);

            if (lantern != null)
            {
                PlaceHelperProp(propsTf, "China_Gate_Lantern_L", lantern, gateLocal + new Vector2(-1.60f, -0.58f), 0.72f, spriteMat);
                PlaceHelperProp(propsTf, "China_Gate_Lantern_R", lantern, gateLocal + new Vector2(1.60f, -0.58f), 0.72f, spriteMat);
            }
        }

        // 3. Wire ZoneTransitionManager25D
        if (zm != null)
        {
            SerializedObject zmSo = new SerializedObject(zm);
            zmSo.FindProperty("fantasiaChinaRoot").objectReferenceValue = chinaRoot;
            zmSo.FindProperty("fantasiaChinaMap").objectReferenceValue = chinaMap;
            zmSo.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[SetupFantasiaChina] Built 80x80 Ancient China Realm ('Trung Nguyên Cổ Đại') and placed east gate in FantasiaBeachRoot.");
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
