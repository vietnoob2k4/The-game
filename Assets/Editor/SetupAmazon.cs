using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds the massive 108x108 Amazon Rainforest ("Rừng Rậm Amazon") in FantasiaAmazonRoot,
/// non-destructively adds the mossy Amazon Temple Gate at the SW wall center (Wall_S, grid 27, 48.8)
/// of FantasiaArenaRoot, places a Teleport Pillar inside Amazon, and wires ZoneTransitionManager25D.
/// </summary>
public static class SetupAmazon
{
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string AmazonFolder = "Assets/Sprites/FantasiaAmazon";
    private const string BeachFolder = "Assets/Sprites/FantasiaBeach";
    private const string ForestFolder = "Assets/Sprites/FantasiaForest";
    private const string DesertFolder = "Assets/Sprites/FantasiaDesert";
    private const string ArenaFolder = "Assets/Sprites/FantasiaArena";
    private const string AmazonRootName = "FantasiaAmazonRoot";
    private const string ArenaRootName = "FantasiaArenaRoot";

    [MenuItem("Tools/Setup Amazon Rainforest (108x108)")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    public static void RunSetup(bool silent)
    {
        if (!Directory.Exists(AmazonFolder))
        {
            if (!silent) Debug.LogError($"[SetupAmazon] Missing folder: {AmazonFolder}");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        GameObject arenaRoot = FindRoot(ArenaRootName);
        if (arenaRoot == null)
        {
            if (!silent) Debug.LogWarning($"[SetupAmazon] Missing {ArenaRootName}; cannot attach SW gate.");
            return;
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        // Configure ground tiles (95x65 exact isometric diamond)
        Sprite[] grass =
        {
            ConfigureSingle($"{AmazonFolder}/amazon_floor_00.png", new Vector2(0.5f, 0.50f)),
            ConfigureSingle($"{AmazonFolder}/amazon_floor_01.png", new Vector2(0.5f, 0.50f)),
            ConfigureSingle($"{AmazonFolder}/amazon_floor_02.png", new Vector2(0.5f, 0.50f)),
        };
        Sprite mossFloor = ConfigureSingle($"{AmazonFolder}/amazon_moss_floor.png", new Vector2(0.5f, 0.50f));
        Sprite mudPath = ConfigureSingle($"{AmazonFolder}/amazon_mud_path.png", new Vector2(0.5f, 0.50f));
        Sprite stonePath = ConfigureSingle($"{AmazonFolder}/amazon_stone_path.png", new Vector2(0.5f, 0.50f));
        Sprite[] river =
        {
            ConfigureSingle($"{AmazonFolder}/amazon_river_00.png", new Vector2(0.5f, 0.50f)),
            ConfigureSingle($"{AmazonFolder}/amazon_river_01.png", new Vector2(0.5f, 0.50f)),
        };
        Sprite riverbank = ConfigureSingle($"{AmazonFolder}/amazon_riverbank.png", new Vector2(0.5f, 0.50f));
        Sprite bridgeTile = ConfigureSingle($"{AmazonFolder}/amazon_bridge_tile.png", new Vector2(0.5f, 0.50f));

        // Configure hero Amazon architecture & flora sprites
        Sprite gate = ConfigureSingle($"{AmazonFolder}/amazon_gate.png", new Vector2(0.5f, 0.14f));
        Sprite ziggurat = ConfigureSingle($"{AmazonFolder}/amazon_ziggurat.png", new Vector2(0.5f, 0.12f));
        Sprite totem = ConfigureSingle($"{AmazonFolder}/amazon_totem.png", new Vector2(0.5f, 0.08f));
        Sprite kapok = ConfigureSingle($"{AmazonFolder}/amazon_kapok_tree.png", new Vector2(0.5f, 0.08f));
        Sprite ruinPillar = ConfigureSingle($"{AmazonFolder}/amazon_ruin_pillar.png", new Vector2(0.5f, 0.08f));
        Sprite fern = ConfigureSingle($"{AmazonFolder}/amazon_fern_cluster.png", new Vector2(0.5f, 0.12f));
        Sprite mossRock = ConfigureSingle($"{AmazonFolder}/amazon_moss_rock.png", new Vector2(0.5f, 0.14f));

        // Reuse matching cel-shaded rainforest flora & camp assets already in project
        Sprite hut = AssetDatabase.LoadAssetAtPath<Sprite>($"{ForestFolder}/cottage_00.png");
        Sprite altHut = AssetDatabase.LoadAssetAtPath<Sprite>($"{DesertFolder}/desert_tent.png");
        Sprite banyan = AssetDatabase.LoadAssetAtPath<Sprite>($"{ForestFolder}/tree_00.png");
        Sprite bamboo = AssetDatabase.LoadAssetAtPath<Sprite>($"{ForestFolder}/tree_03.png");
        Sprite palm = AssetDatabase.LoadAssetAtPath<Sprite>($"{BeachFolder}/beach_palm_00.png");
        Sprite banana = AssetDatabase.LoadAssetAtPath<Sprite>($"{BeachFolder}/beach_banana_00.png");
        Sprite brazier = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArenaFolder}/arena_prop_brazier.png");
        Sprite[] bushes = LoadNonNull(
            AssetDatabase.LoadAssetAtPath<Sprite>($"{BeachFolder}/beach_bush_00.png"),
            AssetDatabase.LoadAssetAtPath<Sprite>($"{BeachFolder}/beach_bush_01.png"),
            AssetDatabase.LoadAssetAtPath<Sprite>($"{BeachFolder}/beach_bush_02.png")
        );

        ZoneTransitionManager25D zm = Object.FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        CameraFollow25D camFollow = Object.FindAnyObjectByType<CameraFollow25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        // 1. Build massive 108x108 FantasiaAmazonRoot (inactive on disk like other Fantasia zones)
        GameObject oldAmazon = FindRoot(AmazonRootName);
        if (oldAmazon != null) Object.DestroyImmediate(oldAmazon);

        GameObject amazonRoot = new GameObject(AmazonRootName);
        amazonRoot.transform.position = Vector3.zero;
        amazonRoot.transform.rotation = camFollow != null ? camFollow.transform.rotation : Quaternion.Euler(30f, 45f, 0f);
        amazonRoot.AddComponent<Billboard25D>();

        FantasiaAmazonMap25D amazonMap = amazonRoot.AddComponent<FantasiaAmazonMap25D>();
        SerializedObject aSo = new SerializedObject(amazonMap);
        aSo.FindProperty("spriteMaterial").objectReferenceValue = spriteMat;
        AssignSpriteArray(aSo.FindProperty("grassSprites"), grass);
        aSo.FindProperty("mossFloorSprite").objectReferenceValue = mossFloor;
        aSo.FindProperty("mudPathSprite").objectReferenceValue = mudPath;
        aSo.FindProperty("stonePathSprite").objectReferenceValue = stonePath;
        AssignSpriteArray(aSo.FindProperty("riverSprites"), river);
        aSo.FindProperty("riverbankSprite").objectReferenceValue = riverbank;
        aSo.FindProperty("bridgeTileSprite").objectReferenceValue = bridgeTile;
        aSo.FindProperty("gateSprite").objectReferenceValue = gate;
        aSo.FindProperty("zigguratSprite").objectReferenceValue = ziggurat;
        aSo.FindProperty("hutSprite").objectReferenceValue = hut;
        aSo.FindProperty("altHutSprite").objectReferenceValue = altHut;
        aSo.FindProperty("totemSprite").objectReferenceValue = totem;
        aSo.FindProperty("ruinPillarSprite").objectReferenceValue = ruinPillar;
        aSo.FindProperty("brazierSprite").objectReferenceValue = brazier;
        aSo.FindProperty("kapokTreeSprite").objectReferenceValue = kapok;
        aSo.FindProperty("banyanTreeSprite").objectReferenceValue = banyan;
        aSo.FindProperty("palmSprite").objectReferenceValue = palm;
        aSo.FindProperty("bananaTreeSprite").objectReferenceValue = banana;
        aSo.FindProperty("bambooSprite").objectReferenceValue = bamboo;
        aSo.FindProperty("fernClusterSprite").objectReferenceValue = fern;
        AssignSpriteArray(aSo.FindProperty("bushSprites"), bushes);
        aSo.FindProperty("mossRockSprite").objectReferenceValue = mossRock;
        aSo.ApplyModifiedPropertiesWithoutUndo();
        amazonMap.BuildAmazon();

        // Add Teleport Pillar TP_Fantasia_Amazon inside Amazon by cloning TP_Fantasia_Desert template
        GameObject desertRoot = FindRoot("FantasiaDesertRoot");
        Transform tpTemplate = desertRoot != null ? desertRoot.transform.Find("TP_Fantasia_Desert") : null;
        if (tpTemplate == null)
        {
            TeleportPillar25D anyTp = Object.FindAnyObjectByType<TeleportPillar25D>(FindObjectsInactive.Include);
            if (anyTp != null) tpTemplate = anyTp.transform;
        }
        if (tpTemplate != null)
        {
            GameObject tpGo = Object.Instantiate(tpTemplate.gameObject, amazonRoot.transform);
            tpGo.name = "TP_Fantasia_Amazon";
            Vector2 tpPos = amazonMap.TeleportPillarLocalPosition;
            tpGo.transform.localPosition = new Vector3(tpPos.x, tpPos.y, 0f);
            tpGo.transform.localScale = Vector3.one * 0.72f;
            TeleportPillar25D tp = tpGo.GetComponent<TeleportPillar25D>();
            if (tp != null)
            {
                SerializedObject tpSo = new SerializedObject(tp);
                SerializedProperty idProp = tpSo.FindProperty("waypointId");
                if (idProp != null) idProp.stringValue = "TP_Fantasia_Amazon";
                SerializedProperty lblProp = tpSo.FindProperty("pillarLabel");
                if (lblProp != null) lblProp.stringValue = "Rừng Rậm Amazon";
                tpSo.ApplyModifiedPropertiesWithoutUndo();
                SpriteRenderer tsr = tpGo.GetComponent<SpriteRenderer>();
                if (tsr != null) tsr.sortingOrder = -Mathf.RoundToInt(tpPos.y * 100f);
            }
        }
        amazonRoot.SetActive(false);

        // 2. Non-destructively attach Arena_To_Amazon_Gate on SW wall (Wall_S center, gx=27, gy=48.8)
        FantasiaArenaMap25D arenaMap = arenaRoot.GetComponent<FantasiaArenaMap25D>();
        if (arenaMap != null && gate != null)
        {
            SerializedObject arSo = new SerializedObject(arenaMap);
            arSo.FindProperty("amazonGateSprite").objectReferenceValue = gate;
            arSo.ApplyModifiedPropertiesWithoutUndo();

            Transform propsTf = arenaRoot.transform.Find("GeneratedArena/StructuresAndProps");
            if (propsTf != null)
            {
                Vector2 gateLocal = arenaMap.GridToLocal(27f, 48.8f) + new Vector2(0f, -0.26f);

                List<GameObject> toRemove = new List<GameObject>();
                for (int i = 0; i < propsTf.childCount; i++)
                {
                    Transform ch = propsTf.GetChild(i);
                    string cn = ch.name;
                    if (cn == "Arena_To_Amazon_Gate" || cn.StartsWith("Amazon_Gate_"))
                    {
                        toRemove.Add(ch.gameObject);
                        continue;
                    }
                    if (cn.StartsWith("Wall_S"))
                    {
                        Vector2 cp = new Vector2(ch.localPosition.x, ch.localPosition.y);
                        if (Vector2.Distance(cp, arenaMap.GridToLocal(27f, 48.8f)) <= 2.35f)
                            toRemove.Add(ch.gameObject);
                    }
                }
                foreach (GameObject g in toRemove) Object.DestroyImmediate(g);

                GameObject gObj = new GameObject("Arena_To_Amazon_Gate");
                gObj.transform.SetParent(propsTf, false);
                gObj.transform.localPosition = new Vector3(gateLocal.x, gateLocal.y, 0f);
                gObj.transform.localScale = Vector3.one * 1.08f;
                SpriteRenderer sr = gObj.AddComponent<SpriteRenderer>();
                sr.sprite = gate;
                if (spriteMat != null) sr.sharedMaterial = spriteMat;
                sr.sortingOrder = -Mathf.RoundToInt(gateLocal.y * 100f);
                GateArchSplit25D.Apply(gObj, 100f);

                if (brazier != null)
                {
                    PlaceHelperProp(propsTf, "Amazon_Gate_Brazier_L", brazier, arenaMap.GridToLocal(24.2f, 46.8f), 0.80f, spriteMat);
                    PlaceHelperProp(propsTf, "Amazon_Gate_Brazier_R", brazier, arenaMap.GridToLocal(29.8f, 46.8f), 0.80f, spriteMat);
                }
            }
        }

        // 3. Wire ZoneTransitionManager25D
        if (zm != null)
        {
            SerializedObject zmSo = new SerializedObject(zm);
            zmSo.FindProperty("fantasiaAmazonRoot").objectReferenceValue = amazonRoot;
            zmSo.FindProperty("fantasiaAmazonMap").objectReferenceValue = amazonMap;
            zmSo.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);
        Debug.Log("SETUP_AMAZON_OK");
    }

    private static Sprite[] LoadNonNull(params Sprite[] items)
    {
        var list = new List<Sprite>();
        foreach (var s in items) if (s != null) list.Add(s);
        return list.ToArray();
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
