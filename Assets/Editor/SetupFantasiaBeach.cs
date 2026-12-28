using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds the sun-drenched 76x76 Tropical Paradise Beach ("Bãi Biển Thiên Đường") in FantasiaBeachRoot,
/// places the coral-ivory Coastal Gate at the north-east corner of FantasiaIceCityRoot (grid 62.5, 10.5),
/// and wires ZoneTransitionManager25D.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupFantasiaBeach
{
    private const string MarkerPath = "Library/SetupFantasiaBeach_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string BeachFolder = "Assets/Sprites/FantasiaBeach";
    private const string BeachRootName = "FantasiaBeachRoot";
    private const string IceCityRootName = "FantasiaIceCityRoot";

    static SetupFantasiaBeach()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Tropical Beach (76x76)")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    public static void RunSetup(bool silent)
    {
        if (!Directory.Exists(BeachFolder))
        {
            if (!silent) Debug.LogError($"[SetupFantasiaBeach] Missing folder: {BeachFolder}");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        GameObject iceCityRoot = FindRoot(IceCityRootName);
        if (iceCityRoot == null)
        {
            // Defer cleanly until SetupIceForest finishes building FantasiaIceCityRoot
            if (!silent) Debug.LogWarning($"[SetupFantasiaBeach] Missing {IceCityRootName}; run Setup Frozen Forest first.");
            return;
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        Sprite[] sands =
        {
            ConfigureSingle($"{BeachFolder}/beach_sand_00.png", new Vector2(0.5f, 0.50f)),
            ConfigureSingle($"{BeachFolder}/beach_sand_01.png", new Vector2(0.5f, 0.50f)),
            ConfigureSingle($"{BeachFolder}/beach_sand_02.png", new Vector2(0.5f, 0.50f)),
        };
        Sprite grass = ConfigureSingle($"{BeachFolder}/beach_grass_00.png", new Vector2(0.5f, 0.50f));
        Sprite boardwalk = ConfigureSingle($"{BeachFolder}/beach_boardwalk_00.png", new Vector2(0.5f, 0.50f));
        Sprite shallow = ConfigureSingle($"{BeachFolder}/beach_shallow_00.png", new Vector2(0.5f, 0.50f));
        Sprite ocean = ConfigureSingle($"{BeachFolder}/beach_ocean_00.png", new Vector2(0.5f, 0.50f));

        Sprite palm = ConfigureSingle($"{BeachFolder}/beach_palm_00.png", new Vector2(0.5f, 0.10f));
        Sprite banana = ConfigureSingle($"{BeachFolder}/beach_banana_00.png", new Vector2(0.5f, 0.10f));
        Sprite canopy = ConfigureSingle($"{BeachFolder}/beach_tree_00.png", new Vector2(0.5f, 0.12f));
        Sprite[] bushes =
        {
            ConfigureSingle($"{BeachFolder}/beach_bush_00.png", new Vector2(0.5f, 0.18f)),
            ConfigureSingle($"{BeachFolder}/beach_bush_01.png", new Vector2(0.5f, 0.18f)),
            ConfigureSingle($"{BeachFolder}/beach_bush_02.png", new Vector2(0.5f, 0.18f)),
        };

        Sprite gate = ConfigureSingle($"{BeachFolder}/beach_gate.png", new Vector2(0.5f, 0.12f));
        Sprite house = ConfigureSingle($"{BeachFolder}/beach_house.png", new Vector2(0.5f, 0.14f));
        Sprite bridge = ConfigureSingle($"{BeachFolder}/beach_bridge.png", new Vector2(0.5f, 0.22f));
        Sprite lantern = ConfigureSingle($"{BeachFolder}/beach_lantern.png", new Vector2(0.5f, 0.08f));
        Sprite[] umbrellas =
        {
            ConfigureSingle($"{BeachFolder}/beach_umbrella_00.png", new Vector2(0.5f, 0.22f)),
            ConfigureSingle($"{BeachFolder}/beach_umbrella_01.png", new Vector2(0.5f, 0.22f)),
        };

        ZoneTransitionManager25D zm = Object.FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        CameraFollow25D camFollow = Object.FindAnyObjectByType<CameraFollow25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        // 1. Build 76x76 FantasiaBeachRoot (initially inactive)
        GameObject oldBeach = FindRoot(BeachRootName);
        if (oldBeach != null) Object.DestroyImmediate(oldBeach);

        GameObject beachRoot = new GameObject(BeachRootName);
        beachRoot.transform.position = Vector3.zero;
        if (camFollow != null) beachRoot.transform.rotation = camFollow.transform.rotation;
        beachRoot.AddComponent<Billboard25D>();
        beachRoot.AddComponent<BeachSparkle25D>();

        FantasiaBeachMap25D beachMap = beachRoot.AddComponent<FantasiaBeachMap25D>();
        SerializedObject bSo = new SerializedObject(beachMap);
        bSo.FindProperty("spriteMaterial").objectReferenceValue = spriteMat;
        AssignSpriteArray(bSo.FindProperty("sandSprites"), sands);
        bSo.FindProperty("grassSprite").objectReferenceValue = grass;
        bSo.FindProperty("boardwalkSprite").objectReferenceValue = boardwalk;
        bSo.FindProperty("shallowWaterSprite").objectReferenceValue = shallow;
        bSo.FindProperty("oceanWaterSprite").objectReferenceValue = ocean;
        bSo.FindProperty("palmSprite").objectReferenceValue = palm;
        bSo.FindProperty("bananaSprite").objectReferenceValue = banana;
        bSo.FindProperty("canopyTreeSprite").objectReferenceValue = canopy;
        AssignSpriteArray(bSo.FindProperty("bushSprites"), bushes);
        bSo.FindProperty("gateSprite").objectReferenceValue = gate;
        bSo.FindProperty("houseSprite").objectReferenceValue = house;
        bSo.FindProperty("bridgeSprite").objectReferenceValue = bridge;
        bSo.FindProperty("lanternSprite").objectReferenceValue = lantern;
        AssignSpriteArray(bSo.FindProperty("umbrellaSprites"), umbrellas);
        bSo.ApplyModifiedPropertiesWithoutUndo();
        beachMap.BuildBeach();
        beachRoot.SetActive(false);

        // 2. Non-destructively place the Beach Gate at the NE corner of FantasiaIceCityRoot (grid 62.5, 10.5)
        FantasiaIceCityMap25D iceCityMap = iceCityRoot.GetComponent<FantasiaIceCityMap25D>();
        Transform propsTf = iceCityRoot.transform.Find("GeneratedIceCity/StructuresAndFlora");
        if (iceCityMap != null && propsTf != null && gate != null)
        {
            Vector2 gateLocal = iceCityMap.GridToLocal(62.5f, 10.5f);

            List<GameObject> toClear = new List<GameObject>();
            for (int i = 0; i < propsTf.childCount; i++)
            {
                Transform ch = propsTf.GetChild(i);
                string cn = ch.name;
                if (cn == "IceCity_To_Beach_Gate" || cn.StartsWith("Beach_Gate_")) continue;
                Vector2 cp = new Vector2(ch.localPosition.x, ch.localPosition.y);
                if (Vector2.Distance(cp, gateLocal) <= 2.50f)
                    toClear.Add(ch.gameObject);
            }
            foreach (GameObject g in toClear) Object.DestroyImmediate(g);

            Transform oldGate = propsTf.Find("IceCity_To_Beach_Gate");
            if (oldGate != null) Object.DestroyImmediate(oldGate.gameObject);

            GameObject gObj = new GameObject("IceCity_To_Beach_Gate");
            gObj.transform.SetParent(propsTf, false);
            gObj.transform.localPosition = new Vector3(gateLocal.x, gateLocal.y, 0f);
            gObj.transform.localScale = Vector3.one * 1.10f;
            SpriteRenderer sr = gObj.AddComponent<SpriteRenderer>();
            sr.sprite = gate; // Native SW faces straight back toward the Ice City NE avenue!
            if (spriteMat != null) sr.sharedMaterial = spriteMat;
            sr.sortingOrder = -Mathf.RoundToInt(gateLocal.y * 100f);

            if (lantern != null)
            {
                PlaceHelperProp(propsTf, "Beach_Gate_Lantern_L", lantern, gateLocal + new Vector2(-1.60f, -0.58f), 0.72f, spriteMat);
                PlaceHelperProp(propsTf, "Beach_Gate_Lantern_R", lantern, gateLocal + new Vector2(1.60f, -0.58f), 0.72f, spriteMat);
            }
        }

        // 3. Wire ZoneTransitionManager25D
        if (zm != null)
        {
            SerializedObject zmSo = new SerializedObject(zm);
            zmSo.FindProperty("fantasiaBeachRoot").objectReferenceValue = beachRoot;
            zmSo.FindProperty("fantasiaBeachMap").objectReferenceValue = beachMap;
            zmSo.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[SetupFantasiaBeach] Built 76x76 Tropical Beach ('Bãi Biển Thiên Đường') and placed NE gate in FantasiaIceCityRoot.");

        // Ensure Ancient China builds deterministically right after Beach exists
        SetupFantasiaChina.RunSetup(silent: true);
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
