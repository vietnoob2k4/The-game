using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Imports Assets/Sprites/FantasiaCity sprites, creates the sprawling 52x52 open
/// FantasiaCityRoot ("Kinh thành Fantasia"), populates it with patrolling city guards
/// & villagers, places the matching City Gatehouse Arch at the far east end of the
/// golden wheat fields (73.5, 35.0), and wires ZoneTransitionManager25D.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupFantasiaCity
{
    private const string MarkerPath = "Library/SetupFantasiaCity_v2.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string CityFolder = "Assets/Sprites/FantasiaCity";
    private const string ForestFolder = "Assets/Sprites/FantasiaForest";
    private const string CityRootName = "FantasiaCityRoot";

    static SetupFantasiaCity()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Fantasia City")]
    public static void MenuRunSetup()
    {
        RunSetup(silent: false);
    }

    private static void RunSetup(bool silent)
    {
        if (!Directory.Exists(CityFolder))
        {
            if (!silent) Debug.LogError($"[SetupFantasiaCity] Missing folder: {CityFolder}");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        Sprite castleSprite = ConfigureSingleSprite($"{CityFolder}/city_castle_00.png", new Vector2(0.5f, 0.14f));
        Sprite fountainSprite = ConfigureSingleSprite($"{CityFolder}/city_fountain_00.png", new Vector2(0.5f, 0.22f));
        Sprite gateSprite = ConfigureSingleSprite($"{CityFolder}/city_gate_00.png", new Vector2(0.5f, 0.16f));
        Sprite townhouseSprite = ConfigureSingleSprite($"{CityFolder}/city_townhouse_00.png", new Vector2(0.5f, 0.14f));

        Sprite grassSprite = ConfigureSingleSprite($"{CityFolder}/city_tile_grass.png", new Vector2(0.5f, 0.50f));
        Sprite grassAltSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ForestFolder}/ground_01.png");
        Sprite plazaMarbleSprite = ConfigureSingleSprite($"{CityFolder}/city_tile_plaza.png", new Vector2(0.5f, 0.50f));
        Sprite cobbleSprite = ConfigureSingleSprite($"{CityFolder}/city_tile_cobble.png", new Vector2(0.5f, 0.50f));
        Sprite dirtSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ForestFolder}/ground_10.png");
        Sprite lampSprite = ConfigureSingleSprite($"{CityFolder}/city_prop_lamp.png", new Vector2(0.5f, 0.08f));
        Sprite benchSprite = ConfigureSingleSprite($"{CityFolder}/city_prop_bench.png", new Vector2(0.5f, 0.14f));
        Sprite urnSprite = ConfigureSingleSprite($"{CityFolder}/city_prop_urn.png", new Vector2(0.5f, 0.10f));
        Sprite innSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ForestFolder}/village_inn_00.png");
        Sprite stallSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ForestFolder}/village_stall_00.png");

        Sprite[] treeSprites = new[]
        {
            AssetDatabase.LoadAssetAtPath<Sprite>($"{ForestFolder}/tree_00.png"),
            AssetDatabase.LoadAssetAtPath<Sprite>($"{ForestFolder}/tree_01.png"),
            AssetDatabase.LoadAssetAtPath<Sprite>($"{ForestFolder}/tree_02.png"),
            AssetDatabase.LoadAssetAtPath<Sprite>($"{ForestFolder}/tree_06.png"),
            AssetDatabase.LoadAssetAtPath<Sprite>($"{ForestFolder}/tree_07.png")
        }.Where(s => s != null).ToArray();

        Sprite[] flowerSprites = new[]
        {
            AssetDatabase.LoadAssetAtPath<Sprite>($"{ForestFolder}/decor_05.png"),
            AssetDatabase.LoadAssetAtPath<Sprite>($"{ForestFolder}/decor_06.png"),
            AssetDatabase.LoadAssetAtPath<Sprite>($"{ForestFolder}/decor_07.png")
        }.Where(s => s != null).ToArray();

        ZoneTransitionManager25D zm = Object.FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        CameraFollow25D camFollow = Object.FindAnyObjectByType<CameraFollow25D>(FindObjectsInactive.Include);
        FantasiaForestMap25D forestMap = Object.FindAnyObjectByType<FantasiaForestMap25D>(FindObjectsInactive.Include);
        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);

        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");
        GameObject nb = FindByNameInScene("Neighbor_NPC");
        if (nb != null)
        {
            SpriteRenderer nbSr = nb.GetComponent<SpriteRenderer>();
            if (nbSr != null && nbSr.sharedMaterial != null) spriteMat = nbSr.sharedMaterial;
        }

        // 1. Create or recreate FantasiaCityRoot
        GameObject oldCity = FindByNameInScene(CityRootName);
        if (oldCity != null) Object.DestroyImmediate(oldCity);

        GameObject cityRoot = new GameObject(CityRootName);
        cityRoot.transform.position = Vector3.zero;
        if (camFollow != null) cityRoot.transform.rotation = camFollow.transform.rotation;
        cityRoot.AddComponent<Billboard25D>();

        FantasiaCityMap25D cityMap = cityRoot.AddComponent<FantasiaCityMap25D>();
        SerializedObject cSo = new SerializedObject(cityMap);
        cSo.FindProperty("spriteMaterial").objectReferenceValue = spriteMat;
        cSo.FindProperty("grassSprite").objectReferenceValue = grassSprite;
        cSo.FindProperty("grassAltSprite").objectReferenceValue = grassAltSprite;
        cSo.FindProperty("cobbleSprite").objectReferenceValue = cobbleSprite;
        cSo.FindProperty("plazaMarbleSprite").objectReferenceValue = plazaMarbleSprite;
        cSo.FindProperty("dirtPathSprite").objectReferenceValue = dirtSprite;
        cSo.FindProperty("lampSprite").objectReferenceValue = lampSprite;
        cSo.FindProperty("benchSprite").objectReferenceValue = benchSprite;
        cSo.FindProperty("urnSprite").objectReferenceValue = urnSprite;
        cSo.FindProperty("castleSprite").objectReferenceValue = castleSprite;
        cSo.FindProperty("fountainSprite").objectReferenceValue = fountainSprite;
        cSo.FindProperty("gateSprite").objectReferenceValue = gateSprite;
        cSo.FindProperty("townhouseSprite").objectReferenceValue = townhouseSprite;
        cSo.FindProperty("innSprite").objectReferenceValue = innSprite;
        cSo.FindProperty("stallSprite").objectReferenceValue = stallSprite;
        AssignSpriteArray(cSo.FindProperty("treeSprites"), treeSprites);
        AssignSpriteArray(cSo.FindProperty("flowerSprites"), flowerSprites);
        cSo.ApplyModifiedPropertiesWithoutUndo();
        cityMap.BuildCity();

        // 2. Populate city with patrolling guards & villagers
        ReplaceCityGuards.SliceGuardSheet();
        SpawnCityPatrollers(cityRoot.transform, cityMap, player, hud, spriteMat,
            $"{CityFolder}/CityGuardKnightSheet.png", "CityGuardKnight", "CityGuard", "[E] Vệ binh kinh thành",
            new[]
            {
                "Vệ binh kinh thành: Chào mừng đến với Kinh thành Fantasia!",
                "Vệ binh kinh thành: Lâu đài Hoàng gia nằm ở cuối đại lộ phía bắc."
            },
            new[]
            {
                new[] { new Vector2(12, 26), new Vector2(20, 26) },
                new[] { new Vector2(23, 22), new Vector2(29, 22), new Vector2(29, 30), new Vector2(23, 30) },
                new[] { new Vector2(26, 15), new Vector2(26, 20) },
                new[] { new Vector2(32, 26), new Vector2(40, 26) }
            });

        SpawnCityPatrollers(cityRoot.transform, cityMap, player, hud, spriteMat,
            $"{ForestFolder}/VillagerSheet.png", "Villager", "CityCitizen", "[E] Người dân kinh thành",
            new[]
            {
                "Người dân kinh thành: Đài phun nước cẩm thạch ở giữa quảng trường đẹp thật đấy!",
                "Người dân kinh thành: Ra khỏi cổng thành phía tây là tới cánh đồng lúa mì vàng."
            },
            new[]
            {
                new[] { new Vector2(18, 28), new Vector2(24, 28), new Vector2(24, 34) },
                new[] { new Vector2(30, 24), new Vector2(34, 20), new Vector2(34, 28) },
                new[] { new Vector2(20, 19), new Vector2(28, 19) },
                new[] { new Vector2(22, 33), new Vector2(31, 33) }
            });

        cityRoot.SetActive(false);

        // 3. Place City Gatehouse Arch at the far east end of the golden wheat fields
        if (forestMap != null && gateSprite != null)
        {
            Transform propsParent = forestMap.transform.Find("GeneratedForest/PropsAndTrees");
            if (propsParent != null)
            {
                Transform oldGate = propsParent.Find("Field_To_City_Gate");
                if (oldGate != null) Object.DestroyImmediate(oldGate.gameObject);
                GameObject gateObj = new GameObject("Field_To_City_Gate");
                gateObj.transform.SetParent(propsParent, false);
                Vector2 gPos = forestMap.GridToLocal(93.5f, 52.5f);
                gateObj.transform.localPosition = new Vector3(gPos.x, gPos.y, 0f);
                gateObj.transform.localScale = Vector3.one * 1.05f;
                SpriteRenderer gSr = gateObj.AddComponent<SpriteRenderer>();
                gSr.sprite = gateSprite;
                if (spriteMat != null) gSr.sharedMaterial = spriteMat;
                gSr.flipX = true; // Align wall parallel to the outer east edge (SW-NE) so road passes straight through arch
                gSr.sortingOrder = -Mathf.RoundToInt(gPos.y * 100f);
            }
        }

        // 4. Wire ZoneTransitionManager25D
        if (zm != null)
        {
            SerializedObject zmSo = new SerializedObject(zm);
            zmSo.FindProperty("fantasiaCityRoot").objectReferenceValue = cityRoot;
            zmSo.FindProperty("fantasiaCityMap").objectReferenceValue = cityMap;
            zmSo.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[SetupFantasiaCity] Built 52x52 Grand Fantasy Capital City and linked gate at end of wheat fields.");
    }

    private static void SpawnCityPatrollers(
        Transform cityRoot,
        FantasiaCityMap25D cityMap,
        PlayerMover25D player,
        GameHUD25D hud,
        Material spriteMat,
        string sheetPath,
        string spritePrefix,
        string objPrefix,
        string prompt,
        string[] dialogue,
        Vector2[][] gridRoutes)
    {
        if (!File.Exists(sheetPath)) return;
        Dictionary<string, Sprite> byName = AssetDatabase.LoadAllAssetsAtPath(sheetPath)
            .OfType<Sprite>()
            .ToDictionary(s => s.name, s => s);

        string[] dirs = { "SE", "SW", "NE", "NW" };
        Sprite[][] sets = new Sprite[4][];
        for (int d = 0; d < 4; d++)
        {
            sets[d] = new Sprite[8];
            for (int f = 0; f < 8; f++)
            {
                byName.TryGetValue($"{spritePrefix}_{dirs[d]}_{f}", out sets[d][f]);
            }
        }
        if (sets[0][0] == null) return;

        for (int i = 0; i < gridRoutes.Length; i++)
        {
            GameObject go = new GameObject($"{objPrefix}_{i + 1}");
            go.transform.SetParent(cityRoot, false);
            Vector2 start = cityMap.GridToLocal(gridRoutes[i][0].x, gridRoutes[i][0].y);
            go.transform.localPosition = new Vector3(start.x, start.y, 0f);
            go.transform.localScale = Vector3.one * 0.42f;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sets[0][0];
            if (spriteMat != null) sr.sharedMaterial = spriteMat;

            GymPatrolNPC25D patrol = go.AddComponent<GymPatrolNPC25D>();
            SerializedObject pSo = new SerializedObject(patrol);
            pSo.FindProperty("spriteRenderer").objectReferenceValue = sr;
            if (player != null) pSo.FindProperty("playerTransform").objectReferenceValue = player.transform;
            if (hud != null) pSo.FindProperty("hud").objectReferenceValue = hud;
            AssignSpriteArray(pSo.FindProperty("walkSE"), sets[0]);
            AssignSpriteArray(pSo.FindProperty("walkSW"), sets[1]);
            AssignSpriteArray(pSo.FindProperty("walkNE"), sets[2]);
            AssignSpriteArray(pSo.FindProperty("walkNW"), sets[3]);

            SerializedProperty wp = pSo.FindProperty("waypointsLocal");
            wp.arraySize = gridRoutes[i].Length;
            for (int w = 0; w < gridRoutes[i].Length; w++)
            {
                wp.GetArrayElementAtIndex(w).vector2Value = cityMap.GridToLocal(gridRoutes[i][w].x, gridRoutes[i][w].y);
            }
            pSo.FindProperty("moveSpeed").floatValue = 0.85f + (i % 3) * 0.08f;
            pSo.FindProperty("frameRate").floatValue = 8.5f;
            pSo.FindProperty("interactRadius").floatValue = 0.90f;
            pSo.FindProperty("promptLabel").stringValue = prompt;
            SerializedProperty lines = pSo.FindProperty("dialogueLines");
            lines.arraySize = dialogue.Length;
            for (int l = 0; l < dialogue.Length; l++)
            {
                lines.GetArrayElementAtIndex(l).stringValue = dialogue[l];
            }
            pSo.ApplyModifiedPropertiesWithoutUndo();
            patrol.UpdateDepthSort();
        }
    }

    private static Sprite ConfigureSingleSprite(string assetPath, Vector2 pivot)
    {
        if (!File.Exists(assetPath)) return null;
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.alphaIsTransparency = true;
            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private static void AssignSpriteArray(SerializedProperty prop, Sprite[] sprites)
    {
        prop.arraySize = sprites.Length;
        for (int i = 0; i < sprites.Length; i++)
        {
            prop.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
        }
    }

    private static GameObject FindByNameInScene(string targetName)
    {
        Scene scene = SceneManager.GetActiveScene();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == targetName) return root;
            Transform[] children = root.GetComponentsInChildren<Transform>(true);
            foreach (Transform t in children)
            {
                if (t.name == targetName) return t.gameObject;
            }
        }
        return null;
    }
}
