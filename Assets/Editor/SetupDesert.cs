using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds the expansive 84x84 Golden Desert ("Sa Mạc Hoàng Kim") in FantasiaDesertRoot,
/// non-destructively adds the Desert Sandstone Gate at the SE side of FantasiaArenaRoot (grid 47, 27),
/// and wires ZoneTransitionManager25D.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupDesert
{
    private const string MarkerPath = "Library/SetupDesert_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string DesertFolder = "Assets/Sprites/FantasiaDesert";
    private const string BeachFolder = "Assets/Sprites/FantasiaBeach";
    private const string ArenaFolder = "Assets/Sprites/FantasiaArena";
    private const string DesertRootName = "FantasiaDesertRoot";
    private const string ArenaRootName = "FantasiaArenaRoot";

    static SetupDesert()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Desert Realm (84x84)")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    public static void RunSetup(bool silent)
    {
        if (!Directory.Exists(DesertFolder))
        {
            if (!silent) Debug.LogError($"[SetupDesert] Missing folder: {DesertFolder}");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        GameObject arenaRoot = FindRoot(ArenaRootName);
        if (arenaRoot == null)
        {
            if (!silent) Debug.LogWarning($"[SetupDesert] Missing {ArenaRootName}; please run Setup Fantasia Arena first.");
            return;
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        Sprite[] sands =
        {
            ConfigureSingle($"{DesertFolder}/desert_sand_00.png", new Vector2(0.5f, 0.50f)),
            ConfigureSingle($"{DesertFolder}/desert_sand_01.png", new Vector2(0.5f, 0.50f)),
            ConfigureSingle($"{DesertFolder}/desert_sand_02.png", new Vector2(0.5f, 0.50f)),
        };
        Sprite dune = ConfigureSingle($"{DesertFolder}/desert_dune_00.png", new Vector2(0.5f, 0.50f));
        Sprite stonePath = ConfigureSingle($"{DesertFolder}/desert_stone_path.png", new Vector2(0.5f, 0.50f));
        Sprite oasisWater = ConfigureSingle($"{DesertFolder}/desert_oasis_water.png", new Vector2(0.5f, 0.50f));
        Sprite oasisGrass = ConfigureSingle($"{DesertFolder}/desert_oasis_grass.png", new Vector2(0.5f, 0.50f));

        Sprite gate = ConfigureSingle($"{DesertFolder}/desert_gate.png", new Vector2(0.5f, 0.12f));
        Sprite pyramid = ConfigureSingle($"{DesertFolder}/desert_pyramid.png", new Vector2(0.5f, 0.12f));
        Sprite obelisk = ConfigureSingle($"{DesertFolder}/desert_obelisk.png", new Vector2(0.5f, 0.08f));
        Sprite tent = ConfigureSingle($"{DesertFolder}/desert_tent.png", new Vector2(0.5f, 0.14f));
        Sprite cactus = ConfigureSingle($"{DesertFolder}/desert_cactus.png", new Vector2(0.5f, 0.08f));
        Sprite rock = ConfigureSingle($"{DesertFolder}/desert_rock.png", new Vector2(0.5f, 0.14f));
        Sprite ruinPillar = ConfigureSingle($"{DesertFolder}/desert_ruin_pillar.png", new Vector2(0.5f, 0.08f));

        // Reuse date palm from Beach & fire brazier from Arena!
        Sprite palm = AssetDatabase.LoadAssetAtPath<Sprite>($"{BeachFolder}/beach_palm_00.png");
        Sprite brazier = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArenaFolder}/arena_prop_brazier.png");

        ZoneTransitionManager25D zm = Object.FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        CameraFollow25D camFollow = Object.FindAnyObjectByType<CameraFollow25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        // 1. Build 84x84 FantasiaDesertRoot (initially inactive)
        GameObject oldDesert = FindRoot(DesertRootName);
        if (oldDesert != null) Object.DestroyImmediate(oldDesert);

        GameObject desertRoot = new GameObject(DesertRootName);
        desertRoot.transform.position = Vector3.zero;
        desertRoot.transform.rotation = camFollow != null ? camFollow.transform.rotation : Quaternion.Euler(30f, 45f, 0f);
        desertRoot.AddComponent<Billboard25D>();

        FantasiaDesertMap25D desertMap = desertRoot.AddComponent<FantasiaDesertMap25D>();
        SerializedObject dSo = new SerializedObject(desertMap);
        dSo.FindProperty("spriteMaterial").objectReferenceValue = spriteMat;
        AssignSpriteArray(dSo.FindProperty("sandSprites"), sands);
        dSo.FindProperty("duneSprite").objectReferenceValue = dune;
        dSo.FindProperty("stonePathSprite").objectReferenceValue = stonePath;
        dSo.FindProperty("oasisWaterSprite").objectReferenceValue = oasisWater;
        dSo.FindProperty("oasisGrassSprite").objectReferenceValue = oasisGrass;
        dSo.FindProperty("palmSprite").objectReferenceValue = palm;
        dSo.FindProperty("cactusSprite").objectReferenceValue = cactus;
        dSo.FindProperty("gateSprite").objectReferenceValue = gate;
        dSo.FindProperty("pyramidSprite").objectReferenceValue = pyramid;
        dSo.FindProperty("obeliskSprite").objectReferenceValue = obelisk;
        dSo.FindProperty("tentSprite").objectReferenceValue = tent;
        dSo.FindProperty("rockSprite").objectReferenceValue = rock;
        dSo.FindProperty("ruinPillarSprite").objectReferenceValue = ruinPillar;
        dSo.FindProperty("brazierSprite").objectReferenceValue = brazier;
        dSo.ApplyModifiedPropertiesWithoutUndo();
        desertMap.BuildDesert();
        desertRoot.SetActive(false);

        // 2. Non-destructively add Desert Gate on the SE side of FantasiaArenaRoot (grid 47, 27)
        //    (Preserves Rebecca, Darkness, ArenaChampion, and all Arena fighters!)
        FantasiaArenaMap25D arenaMap = arenaRoot.GetComponent<FantasiaArenaMap25D>();
        if (arenaMap != null && gate != null)
        {
            SerializedObject aSo = new SerializedObject(arenaMap);
            aSo.FindProperty("desertGateSprite").objectReferenceValue = gate;
            aSo.ApplyModifiedPropertiesWithoutUndo();

            Transform propsTf = arenaRoot.transform.Find("GeneratedArena/StructuresAndProps");
            if (propsTf != null)
            {
                Vector2 gateLocal = arenaMap.GridToLocal(47f, 27f);

                // Clear overlapping East wall segments near gy=27 so the SE gate passage is completely open!
                List<GameObject> toRemove = new List<GameObject>();
                for (int i = 0; i < propsTf.childCount; i++)
                {
                    Transform ch = propsTf.GetChild(i);
                    string cn = ch.name;
                    if (cn == "Arena_To_Desert_Gate" || cn.StartsWith("Desert_Gate_"))
                    {
                        toRemove.Add(ch.gameObject);
                        continue;
                    }
                    if (cn.StartsWith("Wall_E_"))
                    {
                        Vector2 cp = new Vector2(ch.localPosition.x, ch.localPosition.y);
                        if (Vector2.Distance(cp, gateLocal) <= 2.90f)
                            toRemove.Add(ch.gameObject);
                    }
                }
                foreach (GameObject g in toRemove) Object.DestroyImmediate(g);

                GameObject gObj = new GameObject("Arena_To_Desert_Gate");
                gObj.transform.SetParent(propsTf, false);
                gObj.transform.localPosition = new Vector3(gateLocal.x, gateLocal.y, 0f);
                gObj.transform.localScale = Vector3.one * 1.12f;
                SpriteRenderer sr = gObj.AddComponent<SpriteRenderer>();
                sr.sprite = gate;
                if (spriteMat != null) sr.sharedMaterial = spriteMat;
                sr.sortingOrder = -Mathf.RoundToInt(gateLocal.y * 100f);

                if (brazier != null)
                {
                    PlaceHelperProp(propsTf, "Desert_Gate_Brazier_L", brazier, arenaMap.GridToLocal(45.2f, 24.4f), 0.80f, spriteMat);
                    PlaceHelperProp(propsTf, "Desert_Gate_Brazier_R", brazier, arenaMap.GridToLocal(45.2f, 29.6f), 0.80f, spriteMat);
                }
            }
        }

        // 3. Wire ZoneTransitionManager25D
        if (zm != null)
        {
            SerializedObject zmSo = new SerializedObject(zm);
            zmSo.FindProperty("fantasiaDesertRoot").objectReferenceValue = desertRoot;
            zmSo.FindProperty("fantasiaDesertMap").objectReferenceValue = desertMap;
            zmSo.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);
        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[SetupDesert] Built 84x84 FantasiaDesertRoot and placed Arena_To_Desert_Gate at SE of FantasiaArenaRoot.");
    }

    private static void PlaceHelperProp(Transform parent, string name, Sprite sprite, Vector2 localPos, float scale, Material mat)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);
        go.transform.localScale = Vector3.one * scale;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        if (mat != null) sr.sharedMaterial = mat;
        sr.sortingOrder = -Mathf.RoundToInt(localPos.y * 100f);
    }

    private static void AssignSpriteArray(SerializedProperty prop, Sprite[] sprites)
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

    private static GameObject FindRoot(string targetName)
    {
        Scene scene = SceneManager.GetActiveScene();
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.name == targetName) return root;
        return null;
    }
}
