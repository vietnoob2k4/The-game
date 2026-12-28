using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds the MASSIVE 54x54 Grand Royal Colosseum Arena (FantasiaArenaRoot) accessed
/// from the south-east avenue of FantasiaCityRoot, populates it with honor guards and
/// spectators, attaches City_To_Arena_Gate onto FantasiaCityRoot, and wires ZoneTransitionManager25D.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupFantasiaArena
{
    private const string MarkerPath = "Library/SetupFantasiaArena_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string ArenaFolder = "Assets/Sprites/FantasiaArena";
    private const string CityFolder = "Assets/Sprites/FantasiaCity";
    private const string ForestFolder = "Assets/Sprites/FantasiaForest";
    private const string ArenaRootName = "FantasiaArenaRoot";

    static SetupFantasiaArena()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Fantasia Arena")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    private static void RunSetup(bool silent)
    {
        if (!Directory.Exists(ArenaFolder))
        {
            if (!silent) Debug.LogError($"[SetupFantasiaArena] Missing folder: {ArenaFolder}");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        Sprite sandSprite = ConfigureSingleSprite($"{ArenaFolder}/arena_tile_sand.png", new Vector2(0.5f, 0.50f));
        Sprite marbleSprite = ConfigureSingleSprite($"{ArenaFolder}/arena_tile_marble.png", new Vector2(0.5f, 0.50f));
        Sprite ringSprite = ConfigureSingleSprite($"{ArenaFolder}/arena_tile_ring.png", new Vector2(0.5f, 0.50f));
        Sprite gateSprite = ConfigureSingleSprite($"{ArenaFolder}/arena_gate_00.png", new Vector2(0.5f, 0.16f));
        Sprite royalBoxSprite = ConfigureSingleSprite($"{ArenaFolder}/arena_royal_box.png", new Vector2(0.5f, 0.14f));
        Sprite wallSprite = ConfigureSingleSprite($"{ArenaFolder}/arena_wall_segment.png", new Vector2(0.5f, 0.18f));
        Sprite brazierSprite = ConfigureSingleSprite($"{ArenaFolder}/arena_prop_brazier.png", new Vector2(0.5f, 0.08f));

        Sprite lampSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{CityFolder}/city_prop_lamp.png");
        Sprite benchSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{CityFolder}/city_prop_bench.png");
        Sprite urnSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{CityFolder}/city_prop_urn.png");
        Sprite barricadeSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaCave/Base/cb_barricade.png");

        ZoneTransitionManager25D zm = Object.FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        CameraFollow25D camFollow = Object.FindAnyObjectByType<CameraFollow25D>(FindObjectsInactive.Include);
        FantasiaCityMap25D cityMap = Object.FindAnyObjectByType<FantasiaCityMap25D>(FindObjectsInactive.Include);
        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);

        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        // 1. Create or recreate FantasiaArenaRoot
        GameObject oldArena = FindByNameInScene(ArenaRootName);
        if (oldArena != null) Object.DestroyImmediate(oldArena);

        GameObject arenaRoot = new GameObject(ArenaRootName);
        arenaRoot.transform.position = Vector3.zero;
        if (camFollow != null) arenaRoot.transform.rotation = camFollow.transform.rotation;
        arenaRoot.AddComponent<Billboard25D>();

        FantasiaArenaMap25D arenaMap = arenaRoot.AddComponent<FantasiaArenaMap25D>();
        SerializedObject aSo = new SerializedObject(arenaMap);
        aSo.FindProperty("spriteMaterial").objectReferenceValue = spriteMat;
        aSo.FindProperty("sandTileSprite").objectReferenceValue = sandSprite;
        aSo.FindProperty("marbleTileSprite").objectReferenceValue = marbleSprite;
        aSo.FindProperty("ringTileSprite").objectReferenceValue = ringSprite;
        aSo.FindProperty("gateSprite").objectReferenceValue = gateSprite;
        aSo.FindProperty("royalBoxSprite").objectReferenceValue = royalBoxSprite;
        aSo.FindProperty("wallSegmentSprite").objectReferenceValue = wallSprite;
        aSo.FindProperty("brazierSprite").objectReferenceValue = brazierSprite;
        aSo.FindProperty("lampSprite").objectReferenceValue = lampSprite;
        aSo.FindProperty("benchSprite").objectReferenceValue = benchSprite;
        aSo.FindProperty("urnSprite").objectReferenceValue = urnSprite;
        aSo.FindProperty("barricadeSprite").objectReferenceValue = barricadeSprite;
        aSo.ApplyModifiedPropertiesWithoutUndo();
        arenaMap.BuildArena();

        // 2. Populate arena with Royal Honor Guards & Spectators along the promenade
        SpawnArenaPatrollers(arenaRoot.transform, arenaMap, player, hud, spriteMat,
            $"{ForestFolder}/VillageGuardSheet.png", "VillageGuard", "ArenaGuard", "[E] Vệ binh đấu trường",
            new[]
            {
                "Vệ binh đấu trường: Đây là Đấu trường Hoàng gia rộng lớn nhất Fantasia!",
                "Vệ binh đấu trường: Rất nhiều chiến binh lừng danh từng tỉ thí trên nền cát vàng này."
            },
            new[]
            {
                new[] { new Vector2(12, 24), new Vector2(12, 30) },
                new[] { new Vector2(22, 10), new Vector2(32, 10) },
                new[] { new Vector2(46, 20), new Vector2(46, 34) },
                new[] { new Vector2(22, 44), new Vector2(32, 44) }
            });

        SpawnArenaPatrollers(arenaRoot.transform, arenaMap, player, hud, spriteMat,
            $"{ForestFolder}/VillagerSheet.png", "Villager", "ArenaSpectator", "[E] Khán giả",
            new[]
            {
                "Khán giả: Đấu trường rộng mênh mông! Không biết trận tỷ thí kế tiếp sẽ diễn ra lúc nào!",
                "Khán giả: Đứng trên khán đài đá nhìn xuống võ đài trung tâm đã mắt cực kỳ!"
            },
            new[]
            {
                new[] { new Vector2(14, 14), new Vector2(20, 12) },
                new[] { new Vector2(34, 12), new Vector2(40, 14) },
                new[] { new Vector2(14, 40), new Vector2(20, 42) },
                new[] { new Vector2(34, 42), new Vector2(40, 40) }
            });

        arenaRoot.SetActive(false);

        // 3. Place matching Imperial Crimson & Gold Colosseum Gate at SE boulevard end of FantasiaCityRoot
        if (cityMap != null && gateSprite != null)
        {
            Transform buildingsParent = cityMap.transform.Find("GeneratedCity/BuildingsAndDecor");
            if (buildingsParent != null)
            {
                Transform oldGate = buildingsParent.Find("City_To_Arena_Gate");
                if (oldGate != null) Object.DestroyImmediate(oldGate.gameObject);
                GameObject gateObj = new GameObject("City_To_Arena_Gate");
                gateObj.transform.SetParent(buildingsParent, false);
                Vector2 gPos = cityMap.ArenaGateLocalPosition;
                gateObj.transform.localPosition = new Vector3(gPos.x, gPos.y, 0f);
                gateObj.transform.localScale = Vector3.one * 1.10f;
                SpriteRenderer gSr = gateObj.AddComponent<SpriteRenderer>();
                gSr.sprite = gateSprite;
                if (spriteMat != null) gSr.sharedMaterial = spriteMat;
                gSr.flipX = true;
                gSr.sortingOrder = -Mathf.RoundToInt(gPos.y * 100f);
            }
        }

        // 4. Wire ZoneTransitionManager25D
        if (zm != null)
        {
            SerializedObject zmSo = new SerializedObject(zm);
            zmSo.FindProperty("fantasiaArenaRoot").objectReferenceValue = arenaRoot;
            zmSo.FindProperty("fantasiaArenaMap").objectReferenceValue = arenaMap;
            zmSo.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[SetupFantasiaArena] Built MASSIVE 54x54 Grand Royal Colosseum Arena linked from SE avenue of Fantasia City.");
    }

    private static void SpawnArenaPatrollers(
        Transform arenaRoot,
        FantasiaArenaMap25D arenaMap,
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
                byName.TryGetValue($"{spritePrefix}_{dirs[d]}_{f}", out sets[d][f]);
        }
        if (sets[0][0] == null) return;

        for (int i = 0; i < gridRoutes.Length; i++)
        {
            GameObject go = new GameObject($"{objPrefix}_{i + 1}");
            go.transform.SetParent(arenaRoot, false);
            Vector2 start = arenaMap.GridToLocal(gridRoutes[i][0].x, gridRoutes[i][0].y);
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
                wp.GetArrayElementAtIndex(w).vector2Value = arenaMap.GridToLocal(gridRoutes[i][w].x, gridRoutes[i][w].y);

            pSo.FindProperty("moveSpeed").floatValue = 0.85f + (i % 3) * 0.08f;
            pSo.FindProperty("frameRate").floatValue = 8.5f;
            pSo.FindProperty("interactRadius").floatValue = 0.90f;
            pSo.FindProperty("promptLabel").stringValue = prompt;
            SerializedProperty lines = pSo.FindProperty("dialogueLines");
            lines.arraySize = dialogue.Length;
            for (int l = 0; l < dialogue.Length; l++)
                lines.GetArrayElementAtIndex(l).stringValue = dialogue[l];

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
            prop.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
    }

    private static GameObject FindByNameInScene(string targetName)
    {
        Scene scene = SceneManager.GetActiveScene();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == targetName) return root;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == targetName) return t.gameObject;
        }
        return null;
    }
}
