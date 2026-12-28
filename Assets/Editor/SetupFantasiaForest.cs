using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// One-click & auto-run editor setup that imports all sliced Fantasia Forest tilemap
/// sprites, builds the large 44x44 isometric FantasiaForestRoot zone in SampleScene,
/// and wires StreetGirl_NPC (in front of the apartment) to guide the player there.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupFantasiaForest
{
    private const string MarkerPath = "Library/SetupFantasiaForest_v22.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string SpritesFolder = "Assets/Sprites/FantasiaForest";
    private const string WolfSheetPath = "Assets/Sprites/FantasiaForest/WolfSheet.png";
    private const string WolfKingSheetPath = "Assets/Sprites/FantasiaForest/WolfKingSheet.png";
    private const string GoblinSheetPath = "Assets/Sprites/FantasiaForest/GoblinSheet.png";
    private const string GoblinAttackSheetPath = "Assets/Sprites/FantasiaForest/GoblinAttackSheet.png";
    private const string GoblinKingWalkPath = "Assets/Sprites/FantasiaForest/GoblinKingWalkSheet.png";
    private const string GoblinKingAttackPath = "Assets/Sprites/FantasiaForest/GoblinKingAttackSheet.png";
    private const string GoblinSlayerWalkPath = "Assets/Sprites/FantasiaForest/GoblinSlayerWalkSheet.png";
    private const string GoblinSlayerAttackPath = "Assets/Sprites/FantasiaForest/GoblinSlayerAttackSheet.png";
    private const string BoudicaWalkPath = "Assets/Sprites/FantasiaForest/BoudicaWalkSheet.png";
    private const string BoudicaAttackPath = "Assets/Sprites/FantasiaForest/BoudicaAttackSheet.png";
    private const string VillageGuardSheetPath = "Assets/Sprites/FantasiaForest/VillageGuardSheet.png";
    private const string VillageChiefSheetPath = "Assets/Sprites/FantasiaForest/VillageChiefSheet.png";
    private const string BlacksmithSheetPath = "Assets/Sprites/FantasiaForest/BlacksmithSheet.png";
    private const string FarmerSheetPath = "Assets/Sprites/FantasiaForest/FarmerSheet.png";
    private const string MinotaurWalkPath = "Assets/Sprites/FantasiaForest/MinotaurWalkSheet.png";
    private const string MinotaurAttackPath = "Assets/Sprites/FantasiaForest/MinotaurAttackSheet.png";
    private const string VillagerSheetPath = "Assets/Sprites/FantasiaForest/VillagerSheet.png";
    private const string FantasiaRootName = "FantasiaForestRoot";
    private const string FantasiaHouseRootName = "FantasiaHouseRoot";
    private const string FantasiaHouseSpritePath = "Assets/Sprites/FantasiaForest/FantasiaHouse_Full.png";
    private const string GuideNpcName = "StreetGirl_Fantasia";

    static SetupFantasiaForest()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    // Menu disabled to prevent overwriting the pixel-art FantasiaHouseRoot. Use Tools/Upgrade Fantasia Forest V2 instead.
    public static void MenuRunSetup()
    {
        RunSetup(silent: false);
    }

    private static void RunSetup(bool silent)
    {
        if (!Directory.Exists(SpritesFolder))
        {
            if (!silent) Debug.LogError($"[SetupFantasiaForest] Missing folder: {SpritesFolder}");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        // 1. Configure all sliced sprite importers
        Sprite[] groundSprites = LoadAndConfigurePrefix("ground_", new Vector2(0.5f, 0.50f));
        Sprite[] waterSprites = LoadAndConfigurePrefix("water_", new Vector2(0.5f, 0.50f));
        Sprite[] treeSprites = LoadAndConfigurePrefix("tree_", new Vector2(0.5f, 0.06f))
            .Where(s => s != null && !s.name.EndsWith("_08")) // Skip overhanging branch pair
            .ToArray();
        Sprite[] propSprites = LoadAndConfigurePrefix("prop_", new Vector2(0.5f, 0.14f));
        Sprite[] decorSprites = LoadAndConfigurePrefix("decor_", new Vector2(0.5f, 0.12f));
        Sprite villageHouseSprite = ConfigureSingleSprite($"{SpritesFolder}/vn_village_house_tile_00.png", new Vector2(0.5f, 0.14f));
        Sprite cottageSprite = villageHouseSprite;
        Sprite villageHouseThatchSprite = ConfigureSingleSprite($"{SpritesFolder}/vn_village_house_thatch_00.png", new Vector2(0.5f, 0.14f));
        Sprite villageInnSprite = ConfigureSingleSprite($"{SpritesFolder}/vn_village_inn_00.png", new Vector2(0.5f, 0.14f));
        Sprite villageStallSprite = ConfigureSingleSprite($"{SpritesFolder}/vn_village_stall_00.png", new Vector2(0.5f, 0.14f));
        Sprite villageWellSprite = ConfigureSingleSprite($"{SpritesFolder}/vn_village_well_00.png", new Vector2(0.5f, 0.14f));
        Sprite villageBlacksmithSprite = ConfigureSingleSprite($"{SpritesFolder}/vn_village_blacksmith_00.png", new Vector2(0.5f, 0.14f));
        Sprite villageGateSprite = ConfigureSingleSprite($"{SpritesFolder}/vn_village_gate_00.png", new Vector2(0.5f, 0.08f));
        Sprite villageHaystackSprite = ConfigureSingleSprite($"{SpritesFolder}/vn_village_haystack_00.png", new Vector2(0.5f, 0.10f));
        Sprite fieldWindmillSprite = villageHouseThatchSprite;
        Sprite fieldWindmillSailsSprite = null;
        Sprite fieldWheatSprite = ConfigureSingleSprite($"{SpritesFolder}/vn_rice_paddy_00.png", new Vector2(0.5f, 0.45f));
        Sprite fieldWheatLeft = ConfigureSingleSprite($"{SpritesFolder}/vn_rice_paddy_01.png", new Vector2(0.5f, 0.45f));
        Sprite fieldWheatRight = ConfigureSingleSprite($"{SpritesFolder}/vn_rice_paddy_02.png", new Vector2(0.5f, 0.45f));
        Sprite[] wheatSwayCycle = new[] { fieldWheatLeft, fieldWheatSprite, fieldWheatRight, fieldWheatSprite }
            .Where(s => s != null)
            .ToArray();

        if (groundSprites.Length == 0)
        {
            if (!silent) Debug.LogError("[SetupFantasiaForest] No ground sprites found after import.");
            return;
        }

        ZoneTransitionManager25D zm = Object.FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        CameraFollow25D camFollow = Object.FindAnyObjectByType<CameraFollow25D>(FindObjectsInactive.Include);

        GameObject streetGirlObj = FindByNameInScene("StreetGirl_NPC");
        Material spriteMat = null;
        Sprite sgSE = null, sgSW = null, sgNE = null, sgNW = null;

        if (streetGirlObj != null)
        {
            SpriteRenderer sgSr = streetGirlObj.GetComponent<SpriteRenderer>();
            if (sgSr != null) spriteMat = sgSr.sharedMaterial;

            NeighborNPC25D sgNpc = streetGirlObj.GetComponent<NeighborNPC25D>();
            if (sgNpc != null)
            {
                SerializedObject sgSo = new SerializedObject(sgNpc);
                sgSE = sgSo.FindProperty("idleSE").objectReferenceValue as Sprite;
                sgSW = sgSo.FindProperty("idleSW").objectReferenceValue as Sprite;
                sgNE = sgSo.FindProperty("idleNE").objectReferenceValue as Sprite;
                sgNW = sgSo.FindProperty("idleNW").objectReferenceValue as Sprite;

                sgSo.FindProperty("actionMode").enumValueIndex = (int)NeighborNPC25D.ActionMode.GoToFantasia;
                sgSo.FindProperty("zoneManager").objectReferenceValue = zm;
                sgSo.FindProperty("returnToCityMode").boolValue = false;
                sgSo.FindProperty("promptLabel").stringValue = "[E] Perona";
                SerializedProperty lines = sgSo.FindProperty("dialogueLines");
                lines.arraySize = 3;
                lines.GetArrayElementAtIndex(0).stringValue = "Perona: Tớ biết lối bí mật dẫn tới Fantasia đấy! Cậu muốn đi tới khu rừng khởi đầu cùng tớ không?";
                lines.GetArrayElementAtIndex(1).stringValue = "Perona: Khu rừng Fantasia rộng lớn lắm, có dòng suối, cầu gỗ và cổ thụ khắp nơi!";
                lines.GetArrayElementAtIndex(2).stringValue = "Perona: Bấm \"Đi tới Fantasia\" bất cứ lúc nào cậu sẵn sàng nhé!";
                sgSo.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        if (spriteMat == null)
        {
            spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");
        }

        // 2. Create or recreate FantasiaForestRoot
        GameObject oldRoot = FindByNameInScene(FantasiaRootName);
        if (oldRoot != null)
        {
            Object.DestroyImmediate(oldRoot);
        }

        GameObject forestRoot = new GameObject(FantasiaRootName);
        forestRoot.transform.position = Vector3.zero;
        if (camFollow != null)
        {
            forestRoot.transform.rotation = camFollow.transform.rotation;
        }
        forestRoot.AddComponent<Billboard25D>();

        FantasiaForestMap25D forestMap = forestRoot.AddComponent<FantasiaForestMap25D>();
        SerializedObject mapSo = new SerializedObject(forestMap);
        mapSo.FindProperty("spriteMaterial").objectReferenceValue = spriteMat;
        AssignSpriteArray(mapSo.FindProperty("groundSprites"), groundSprites);
        AssignSpriteArray(mapSo.FindProperty("waterSprites"), waterSprites);
        AssignSpriteArray(mapSo.FindProperty("treeSprites"), treeSprites);
        AssignSpriteArray(mapSo.FindProperty("propSprites"), propSprites);
        AssignSpriteArray(mapSo.FindProperty("decorSprites"), decorSprites);
        mapSo.FindProperty("cottageSprite").objectReferenceValue = cottageSprite;
        mapSo.FindProperty("villageHouseSprite").objectReferenceValue = villageHouseSprite;
        mapSo.FindProperty("villageHouseThatchSprite").objectReferenceValue = villageHouseThatchSprite;
        mapSo.FindProperty("villageInnSprite").objectReferenceValue = villageInnSprite;
        mapSo.FindProperty("villageStallSprite").objectReferenceValue = villageStallSprite;
        mapSo.FindProperty("villageWellSprite").objectReferenceValue = villageWellSprite;
        mapSo.FindProperty("villageBlacksmithSprite").objectReferenceValue = villageBlacksmithSprite;
        mapSo.FindProperty("villageGateSprite").objectReferenceValue = villageGateSprite;
        mapSo.FindProperty("villageHaystackSprite").objectReferenceValue = villageHaystackSprite;
        mapSo.FindProperty("fieldWindmillSprite").objectReferenceValue = fieldWindmillSprite;
        mapSo.FindProperty("fieldWindmillSailsSprite").objectReferenceValue = fieldWindmillSailsSprite;
        mapSo.FindProperty("fieldWheatSprite").objectReferenceValue = fieldWheatSprite;
        AssignSpriteArray(mapSo.FindProperty("fieldWheatSwayFrames"), wheatSwayCycle);
        mapSo.ApplyModifiedPropertiesWithoutUndo();

        forestMap.BuildForest();

        // 2b. Slice & spawn roaming Wolf monsters inside Fantasia Forest clearings
        SpawnFantasiaWolves(forestRoot.transform, forestMap, player, spriteMat);

        // 2b2. Spawn the Wolf King Boss in the far north-east corner of the forest
        SpawnWolfKingBoss(forestRoot.transform, forestMap, player, spriteMat);

        // 2b3. Slice & spawn Goblin monsters in the north-west quadrant of Fantasia Forest
        SpawnFantasiaGoblins(forestRoot.transform, forestMap, player, spriteMat);

        // 2b4. Spawn Goblin Slayer fighting the Goblins in the north-west quadrant (recruitable companion)
        SpawnGoblinSlayerCompanion(forestRoot.transform, forestMap, player, spriteMat);

        // 2b5. Spawn the Goblin King Boss deep in the far north-west corner behind the Goblin pack
        SpawnGoblinKingBoss(forestRoot.transform, forestMap, player, spriteMat);

        // 2c. Place recruitable companion Boudica outside the cottage
        SpawnBoudicaCompanion(forestRoot.transform, forestMap, player, spriteMat);

        // 2d. Spawn Village Chief + 2 standing honor guards + 7 patrolling guards in the village
        SpawnVillageNPCs(forestRoot.transform, forestMap, player, spriteMat);

        // 2e. Spawn animated Blacksmith weapon shop NPC in front of Village_Blacksmith
        SpawnBlacksmithNPC(forestRoot.transform, forestMap, player, spriteMat);

        // 2f. Spawn Farmer provisions shop NPC at the entrance of the golden wheat fields
        SpawnFarmerNPC(forestRoot.transform, forestMap, player, spriteMat);

        // 2g. Spawn Minotaur warrior companion at the far east end of the golden wheat fields
        SpawnMinotaurCompanion(forestRoot.transform, forestMap, player, spriteMat);

        // 2h. Spawn 5 villagers walking around the village square, stalls & homes
        SpawnVillagers(forestRoot.transform, forestMap, player, spriteMat);

        // 3. Place pink-haired guide NPC in Fantasia so the player can return to the city anytime
        if (sgSE != null)
        {
            GameObject guideObj = new GameObject(GuideNpcName);
            guideObj.transform.SetParent(forestRoot.transform, false);
            Vector2 guidePos = forestMap.GuideLocalPosition;
            guideObj.transform.localPosition = new Vector3(guidePos.x, guidePos.y, 0f);
            guideObj.transform.localScale = Vector3.one * 0.42f;

            SpriteRenderer gSr = guideObj.AddComponent<SpriteRenderer>();
            gSr.sprite = sgSE;
            if (spriteMat != null) gSr.sharedMaterial = spriteMat;

            NeighborNPC25D gNpc = guideObj.AddComponent<NeighborNPC25D>();
            SerializedObject gSo = new SerializedObject(gNpc);
            gSo.FindProperty("spriteRenderer").objectReferenceValue = gSr;
            if (player != null) gSo.FindProperty("playerTransform").objectReferenceValue = player.transform;
            gSo.FindProperty("interactRadius").floatValue = 0.85f;
            gSo.FindProperty("defaultFacing").enumValueIndex = (int)NeighborNPC25D.DefaultFacing.SE;
            gSo.FindProperty("idleSE").objectReferenceValue = sgSE;
            gSo.FindProperty("idleSW").objectReferenceValue = sgSW;
            gSo.FindProperty("idleNE").objectReferenceValue = sgNE;
            gSo.FindProperty("idleNW").objectReferenceValue = sgNW;
            gSo.FindProperty("promptLabel").stringValue = "[E] Perona";
            gSo.FindProperty("actionMode").enumValueIndex = (int)NeighborNPC25D.ActionMode.GoToFantasia;
            gSo.FindProperty("zoneManager").objectReferenceValue = zm;
            gSo.FindProperty("returnToCityMode").boolValue = true;
            SerializedProperty gLines = gSo.FindProperty("dialogueLines");
            gLines.arraySize = 2;
            gLines.GetArrayElementAtIndex(0).stringValue = "Perona: Chào mừng đến với khu rừng khởi đầu của Fantasia! Cứ tự do khám phá nhé.";
            gLines.GetArrayElementAtIndex(1).stringValue = "Perona: Khi nào muốn quay lại thành phố thì gọi tớ nhé!";
            gSo.ApplyModifiedPropertiesWithoutUndo();
            gNpc.UpdateDepthSort();
        }

        forestRoot.SetActive(false);

        // 3b. Create or recreate FantasiaHouseRoot (interior of the forest cottage)
        GameObject oldHouseRoot = FindByNameInScene(FantasiaHouseRootName);
        if (oldHouseRoot != null)
        {
            Object.DestroyImmediate(oldHouseRoot);
        }

        GameObject houseRoot = new GameObject(FantasiaHouseRootName);
        houseRoot.transform.position = Vector3.zero;
        if (camFollow != null)
        {
            houseRoot.transform.rotation = camFollow.transform.rotation;
        }
        houseRoot.AddComponent<Billboard25D>();

        ApartmentWalkBounds25D houseBounds = houseRoot.AddComponent<ApartmentWalkBounds25D>();
        SerializedObject hbSo = new SerializedObject(houseBounds);
        hbSo.FindProperty("zoneType").enumValueIndex = (int)ApartmentWalkBounds25D.ZoneType.FantasiaHouse;
        hbSo.ApplyModifiedPropertiesWithoutUndo();

        Sprite houseSprite = ConfigureSingleSprite(FantasiaHouseSpritePath, new Vector2(0.5f, 0.5f));
        if (houseSprite != null)
        {
            GameObject bgObj = new GameObject("FantasiaHouse_BG");
            bgObj.transform.SetParent(houseRoot.transform, false);
            SpriteRenderer bgSr = bgObj.AddComponent<SpriteRenderer>();
            bgSr.sprite = houseSprite;
            if (spriteMat != null) bgSr.sharedMaterial = spriteMat;
            bgSr.sortingOrder = -1000;
        }
        houseRoot.SetActive(false);

        // 4. Wire ZoneTransitionManager25D
        if (zm != null)
        {
            SerializedObject zmSo = new SerializedObject(zm);
            zmSo.FindProperty("fantasiaForestRoot").objectReferenceValue = forestRoot;
            zmSo.FindProperty("fantasiaHouseRoot").objectReferenceValue = houseRoot;
            zmSo.FindProperty("fantasiaHouseBounds").objectReferenceValue = houseBounds;
            zmSo.FindProperty("fantasiaForestMap").objectReferenceValue = forestMap;
            if (camFollow != null)
            {
                zmSo.FindProperty("cameraFollow").objectReferenceValue = camFollow;
            }
            zmSo.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log($"[SetupFantasiaForest] Built 44x44 Fantasia Forest ({groundSprites.Length} ground, {waterSprites.Length} water, {treeSprites.Length} trees, {propSprites.Length} props, {decorSprites.Length} decor) and wired StreetGirl_NPC.");
    }

    private static Sprite[] LoadAndConfigurePrefix(string prefix, Vector2 pivot)
    {
        string[] files = Directory.GetFiles(SpritesFolder, prefix + "*.png")
            .OrderBy(f => f)
            .ToArray();

        List<Sprite> result = new List<Sprite>();
        foreach (string path in files)
        {
            string assetPath = path.Replace("\\", "/");
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                bool changed = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    changed = true;
                }
                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    changed = true;
                }
                if (Mathf.Abs(importer.spritePixelsPerUnit - 100f) > 0.01f)
                {
                    importer.spritePixelsPerUnit = 100f;
                    changed = true;
                }
                if (importer.wrapMode != TextureWrapMode.Clamp)
                {
                    importer.wrapMode = TextureWrapMode.Clamp;
                    changed = true;
                }
                if (importer.alphaIsTransparency != true)
                {
                    importer.alphaIsTransparency = true;
                    changed = true;
                }

                TextureImporterSettings settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                if (settings.spriteAlignment != (int)SpriteAlignment.Custom ||
                    Vector2.Distance(settings.spritePivot, pivot) > 0.005f)
                {
                    settings.spriteAlignment = (int)SpriteAlignment.Custom;
                    settings.spritePivot = pivot;
                    importer.SetTextureSettings(settings);
                    changed = true;
                }

                if (changed)
                {
                    importer.SaveAndReimport();
                }
            }

            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (sp != null) result.Add(sp);
        }
        return result.ToArray();
    }

    private static void SpawnVillagers(Transform forestRoot, FantasiaForestMap25D forestMap, PlayerMover25D player, Material spriteMat)
    {
        if (!File.Exists(VillagerSheetPath)) return;

        float[] rowY = { 567f, 378f, 189f, 0f };
        float[] pivotY = { 15f / 189f, 15f / 189f, 15f / 189f, 16f / 189f };
        Sprite[][] vFrames = SliceCharacterGridSheet(
            VillagerSheetPath, "Villager", 120f, startCol: 0, frameCount: 8, cellW: 168f, cellH: 189f,
            rowRectY: rowY, rowPivotY: pivotY);

        if (vFrames == null || vFrames.Length < 4 || vFrames[0].Length == 0) return;

        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        int vx = 45;
        int vy = 34;

        Vector2[][] routes =
        {
            new[] { forestMap.GridToLocal(vx - 2.4f, vy + 1.4f), forestMap.GridToLocal(vx + 2.4f, vy + 1.4f), forestMap.GridToLocal(vx + 2.4f, vy - 1.2f) },
            new[] { forestMap.GridToLocal(vx - 5.2f, vy - 1.2f), forestMap.GridToLocal(vx - 2.2f, vy - 2.6f), forestMap.GridToLocal(vx - 4.0f, vy + 2.2f) },
            new[] { forestMap.GridToLocal(vx + 3.8f, vy - 1.4f), forestMap.GridToLocal(vx + 6.4f, vy + 0.8f), forestMap.GridToLocal(vx + 3.2f, vy + 3.6f) },
            new[] { forestMap.GridToLocal(vx - 1.2f, vy + 3.8f), forestMap.GridToLocal(vx + 2.6f, vy + 5.2f) },
            new[] { forestMap.GridToLocal(vx - 6.2f, vy + 1.8f), forestMap.GridToLocal(vx - 2.8f, vy + 0.2f), forestMap.GridToLocal(vx - 5.4f, vy + 4.4f) }
        };

        string[][] dialogues =
        {
            new[] { "Dân làng: Hôm nay trời đẹp quá, đi chợ mua ít đồ ăn thôi!", "Dân làng: Có các lính gác tuần tra nên làng mình rất yên bình." },
            new[] { "Dân làng: Lúa nước ngoài cánh đồng phía đông đang xanh mướt, sắp trổ bông rồi đấy.", "Dân làng: Cần lương thực đi đường thì ra đầu cánh đồng gặp bác nông dân nhé!" },
            new[] { "Dân làng: Tiếng búa gõ của anh thợ rèn lúc nào cũng vang khắp cả góc làng.", "Dân làng: Muốn mua kiếm tốt cứ ghé qua nhà thợ rèn nhé." },
            new[] { "Dân làng: Giếng nước giữa quảng trường mát lắm, lại đây nghỉ chân chút đi!" },
            new[] { "Dân làng: Nghe nói trong rừng phía đông bắc có con Vua Sói dữ tợn lắm, lữ khách nhớ cẩn thận!" }
        };

        for (int i = 0; i < routes.Length; i++)
        {
            GameObject vObj = new GameObject($"Villager_{i + 1}");
            vObj.transform.SetParent(forestRoot, false);
            Vector2 start = routes[i][0];
            vObj.transform.localPosition = new Vector3(start.x, start.y, 0f);
            vObj.transform.localScale = Vector3.one * 0.42f;

            SpriteRenderer vSr = vObj.AddComponent<SpriteRenderer>();
            vSr.sprite = vFrames[0][0];
            if (spriteMat != null) vSr.sharedMaterial = spriteMat;

            GymPatrolNPC25D patrol = vObj.AddComponent<GymPatrolNPC25D>();
            SerializedObject pSo = new SerializedObject(patrol);
            pSo.FindProperty("spriteRenderer").objectReferenceValue = vSr;
            if (player != null) pSo.FindProperty("playerTransform").objectReferenceValue = player.transform;
            if (hud != null) pSo.FindProperty("hud").objectReferenceValue = hud;
            AssignSpriteArray(pSo.FindProperty("walkSE"), vFrames[0]);
            AssignSpriteArray(pSo.FindProperty("walkSW"), vFrames[1]);
            AssignSpriteArray(pSo.FindProperty("walkNE"), vFrames[2]);
            AssignSpriteArray(pSo.FindProperty("walkNW"), vFrames[3]);

            SerializedProperty wpProp = pSo.FindProperty("waypointsLocal");
            wpProp.arraySize = routes[i].Length;
            for (int w = 0; w < routes[i].Length; w++)
            {
                wpProp.GetArrayElementAtIndex(w).vector2Value = routes[i][w];
            }
            pSo.FindProperty("moveSpeed").floatValue = 0.68f + (i % 3) * 0.08f;
            pSo.FindProperty("frameRate").floatValue = 8f;
            pSo.FindProperty("interactRadius").floatValue = 0.85f;
            pSo.FindProperty("promptLabel").stringValue = "[E] Dân làng";

            SerializedProperty lines = pSo.FindProperty("dialogueLines");
            lines.arraySize = dialogues[i].Length;
            for (int l = 0; l < dialogues[i].Length; l++)
            {
                lines.GetArrayElementAtIndex(l).stringValue = dialogues[i][l];
            }
            pSo.ApplyModifiedPropertiesWithoutUndo();
            patrol.UpdateDepthSort();
        }
    }

    private static void SpawnMinotaurCompanion(Transform forestRoot, FantasiaForestMap25D forestMap, PlayerMover25D player, Material spriteMat)
    {
        if (!File.Exists(MinotaurWalkPath) || !File.Exists(MinotaurAttackPath)) return;

        float[] rowY = { 567f, 378f, 189f, 0f };
        float[] pivotY = { 14f / 189f, 14f / 189f, 14f / 189f, 14f / 189f };
        Sprite[][] walkFrames = SliceCharacterGridSheet(
            MinotaurWalkPath, "MinotaurWalk", 120f, startCol: 0, frameCount: 8, cellW: 168f, cellH: 189f,
            rowRectY: rowY, rowPivotY: pivotY);
        Sprite[][] atkFrames = SliceCharacterGridSheet(
            MinotaurAttackPath, "MinotaurAtk", 120f, startCol: 0, frameCount: 8, cellW: 168f, cellH: 189f,
            rowRectY: rowY, rowPivotY: pivotY);

        if (walkFrames == null || atkFrames == null) return;

        GameObject mObj = new GameObject("Minotaur_NPC");
        mObj.transform.SetParent(forestRoot, false);
        // Far east end of the golden wheat fields (fieldCenterGrid = 64, 35)
        Vector2 pos = forestMap.GridToLocal(64 + 6.8f, 35 + 1.2f);
        mObj.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        mObj.transform.localScale = Vector3.one * 0.50f;

        SpriteRenderer mSr = mObj.AddComponent<SpriteRenderer>();
        mSr.sprite = walkFrames[1][0]; // SW facing back across the fields
        if (spriteMat != null) mSr.sharedMaterial = spriteMat;

        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        CompanionNPC25D comp = mObj.AddComponent<CompanionNPC25D>();
        SerializedObject cSo = new SerializedObject(comp);
        cSo.FindProperty("spriteRenderer").objectReferenceValue = mSr;
        if (player != null) cSo.FindProperty("playerTransform").objectReferenceValue = player.transform;
        if (hud != null) cSo.FindProperty("hud").objectReferenceValue = hud;
        cSo.FindProperty("npcName").stringValue = "Nữ chiến binh Minotaur";
        cSo.FindProperty("promptLabel").stringValue = "[E] Nữ chiến binh Minotaur";
        cSo.FindProperty("followDistance").floatValue = 0.92f;
        cSo.FindProperty("moveSpeed").floatValue = 2.0f;
        cSo.FindProperty("attackDamage").intValue = 20;
        cSo.FindProperty("combatSearchRadius").floatValue = 4.2f;
        cSo.FindProperty("attackRange").floatValue = 1.08f;
        cSo.FindProperty("attackCooldown").floatValue = 1.25f;

        SerializedProperty lines = cSo.FindProperty("dialogueLines");
        lines.arraySize = 3;
        lines.GetArrayElementAtIndex(0).stringValue = "Nữ chiến binh Minotaur: Gió trên cánh đồng lúa nước này thật yên bình... nhưng ta lại thích chiến đấu hơn!";
        lines.GetArrayElementAtIndex(1).stringValue = "Nữ chiến binh Minotaur: Nếu cậu định đi săn bầy sói hay Vua Sói, cứ gọi ta đi cùng.";
        lines.GetArrayElementAtIndex(2).stringValue = "Nữ chiến binh Minotaur: Chiếc rìu lửa này luôn sẵn sàng chém bay mọi quái vật!";

        AssignSpriteArray(cSo.FindProperty("walkSE"), walkFrames[0]);
        AssignSpriteArray(cSo.FindProperty("walkSW"), walkFrames[1]);
        AssignSpriteArray(cSo.FindProperty("walkNE"), walkFrames[2]);
        AssignSpriteArray(cSo.FindProperty("walkNW"), walkFrames[3]);
        AssignSpriteArray(cSo.FindProperty("attackSE"), atkFrames[0]);
        AssignSpriteArray(cSo.FindProperty("attackSW"), atkFrames[1]);
        AssignSpriteArray(cSo.FindProperty("attackNE"), atkFrames[2]);
        AssignSpriteArray(cSo.FindProperty("attackNW"), atkFrames[3]);

        cSo.ApplyModifiedPropertiesWithoutUndo();
        comp.UpdateDepthSort();
    }

    private static void SpawnFarmerNPC(Transform forestRoot, FantasiaForestMap25D forestMap, PlayerMover25D player, Material spriteMat)
    {
        if (!File.Exists(FarmerSheetPath)) return;

        float[] rowY = { 567f, 378f, 189f, 0f };
        float[] pivotY = { 15f / 189f, 15f / 189f, 15f / 189f, 16f / 189f };
        Sprite[][] fmFrames = SliceCharacterGridSheet(
            FarmerSheetPath, "Farmer", 120f, startCol: 0, frameCount: 8, cellW: 168f, cellH: 189f,
            rowRectY: rowY, rowPivotY: pivotY);

        if (fmFrames == null || fmFrames.Length < 4 || fmFrames[1].Length == 0) return;

        PlayerInventoryStatus25D inv = Object.FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);

        GameObject fObj = new GameObject("Farmer_NPC");
        fObj.transform.SetParent(forestRoot, false);
        // Place right at the entrance of the golden wheat fields (fieldCenterGrid = 64, 35)
        Vector2 pos = forestMap.GridToLocal(64 - 6.8f, 35 - 0.5f);
        fObj.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        fObj.transform.localScale = Vector3.one * 0.45f;

        SpriteRenderer fSr = fObj.AddComponent<SpriteRenderer>();
        fSr.sprite = fmFrames[1][0]; // SW facing travelers coming from the village
        if (spriteMat != null) fSr.sharedMaterial = spriteMat;

        FarmerNPC25D farmer = fObj.AddComponent<FarmerNPC25D>();
        SerializedObject fSo = new SerializedObject(farmer);
        fSo.FindProperty("spriteRenderer").objectReferenceValue = fSr;
        if (player != null) fSo.FindProperty("playerTransform").objectReferenceValue = player.transform;
        if (inv != null) fSo.FindProperty("inventory").objectReferenceValue = inv;
        if (hud != null) fSo.FindProperty("hud").objectReferenceValue = hud;
        fSo.FindProperty("idleSE").objectReferenceValue = fmFrames[0][0];
        fSo.FindProperty("idleSW").objectReferenceValue = fmFrames[1][0];
        fSo.FindProperty("idleNE").objectReferenceValue = fmFrames[2][0];
        fSo.FindProperty("idleNW").objectReferenceValue = fmFrames[3][0];
        fSo.ApplyModifiedPropertiesWithoutUndo();
        farmer.UpdateDepthSort();
    }

    private static void SpawnBlacksmithNPC(Transform forestRoot, FantasiaForestMap25D forestMap, PlayerMover25D player, Material spriteMat)
    {
        if (!File.Exists(BlacksmithSheetPath)) return;

        float[] rowY = { 567f, 378f, 189f, 0f };
        float[] pivotY = { 16f / 189f, 16f / 189f, 16f / 189f, 16f / 189f };
        Sprite[][] bsFrames = SliceCharacterGridSheet(
            BlacksmithSheetPath, "Blacksmith", 120f, startCol: 0, frameCount: 8, cellW: 168f, cellH: 189f,
            rowRectY: rowY, rowPivotY: pivotY);

        if (bsFrames == null || bsFrames.Length < 2 || bsFrames[1].Length == 0) return;

        PlayerInventoryStatus25D inv = Object.FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);

        GameObject bsObj = new GameObject("Blacksmith_NPC");
        bsObj.transform.SetParent(forestRoot, false);
        // Place visibly on the open ground directly in front of Village_Blacksmith (vx+7.2, vy+5.6)
        Vector2 pos = forestMap.GridToLocal(45 + 7.4f, 34 + 7.8f);
        bsObj.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        bsObj.transform.localScale = Vector3.one * 0.56f;

        SpriteRenderer bsSr = bsObj.AddComponent<SpriteRenderer>();
        bsSr.sprite = bsFrames[1][0]; // SW facing front-left with anvil & sparks
        if (spriteMat != null) bsSr.sharedMaterial = spriteMat;

        BlacksmithNPC25D bs = bsObj.AddComponent<BlacksmithNPC25D>();
        SerializedObject bSo = new SerializedObject(bs);
        bSo.FindProperty("spriteRenderer").objectReferenceValue = bsSr;
        if (player != null) bSo.FindProperty("playerTransform").objectReferenceValue = player.transform;
        if (inv != null) bSo.FindProperty("inventory").objectReferenceValue = inv;
        if (hud != null) bSo.FindProperty("hud").objectReferenceValue = hud;
        AssignSpriteArray(bSo.FindProperty("forgeFrames"), bsFrames[1]);
        bSo.ApplyModifiedPropertiesWithoutUndo();
        bs.UpdateDepthSort();
    }

    private static void SpawnVillageNPCs(Transform forestRoot, FantasiaForestMap25D forestMap, PlayerMover25D player, Material spriteMat)
    {
        if (!File.Exists(VillageGuardSheetPath) || !File.Exists(VillageChiefSheetPath)) return;

        float[] rowY = { 567f, 378f, 189f, 0f };
        float[] pivotY = { 15f / 189f, 15f / 189f, 15f / 189f, 16f / 189f };
        Sprite[][] guardFrames = SliceCharacterGridSheet(
            VillageGuardSheetPath, "VillageGuard", 120f, startCol: 0, frameCount: 8, cellW: 168f, cellH: 189f,
            rowRectY: rowY, rowPivotY: pivotY);
        Sprite[][] chiefFrames = SliceCharacterGridSheet(
            VillageChiefSheetPath, "VillageChief", 120f, startCol: 0, frameCount: 8, cellW: 168f, cellH: 189f,
            rowRectY: rowY, rowPivotY: pivotY);

        if (guardFrames == null || chiefFrames == null) return;

        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        int vx = 45;
        int vy = 34;

        // 1. Village Chief standing proudly in front of the Inn / Guild Hall
        CreateStaticVillageNpc(
            "VillageChief_NPC", forestRoot, chiefFrames, forestMap.GridToLocal(vx, vy - 3.1f),
            0.44f, spriteMat, player, NeighborNPC25D.DefaultFacing.SW, "[E] Trưởng làng",
            new[]
            {
                "Trưởng làng: Chào đón lữ khách đến với Làng Khởi Đầu của vùng đất Fantasia!",
                "Trưởng làng: Gần đây bầy sói hoang và Vua Sói quấy phá bìa rừng phía đông bắc.",
                "Trưởng làng: Các lính gác luôn tuần tra giữ bình yên cho ngôi làng này."
            }
        );

        // 2. Two standing honor guards flanking the Village Chief
        CreateStaticVillageNpc(
            "VillageGuard_Chief_L", forestRoot, guardFrames, forestMap.GridToLocal(vx - 1.35f, vy - 2.8f),
            0.43f, spriteMat, player, NeighborNPC25D.DefaultFacing.SW, "[E] Lính gác",
            new[]
            {
                "Lính gác: Tôi có nhiệm vụ bảo vệ Trưởng làng suốt ngày đêm!",
                "Lính gác: Làng này luôn an toàn khi còn chúng tôi đứng gác."
            }
        );
        CreateStaticVillageNpc(
            "VillageGuard_Chief_R", forestRoot, guardFrames, forestMap.GridToLocal(vx + 1.35f, vy - 2.8f),
            0.43f, spriteMat, player, NeighborNPC25D.DefaultFacing.SE, "[E] Lính gác",
            new[]
            {
                "Lính gác: Mọi việc ở quảng trường đều ổn cả.",
                "Lính gác: Nếu định ra ngoài săn sói, nhớ cẩn thận nhé!"
            }
        );

        // 3. Seven patrolling guards walking distinct routes around the village
        Vector2[][] patrolRoutes =
        {
            new[] { forestMap.GridToLocal(vx - 8.5f, vy - 0.5f), forestMap.GridToLocal(vx - 4.0f, vy - 0.5f) },
            new[] { forestMap.GridToLocal(vx - 3.5f, vy + 0.5f), forestMap.GridToLocal(vx + 3.5f, vy + 0.5f), forestMap.GridToLocal(vx + 3.5f, vy - 1.8f) },
            new[] { forestMap.GridToLocal(vx + 4.5f, vy - 1.2f), forestMap.GridToLocal(vx + 7.2f, vy + 2.5f) },
            new[] { forestMap.GridToLocal(vx - 2.2f, vy + 4.2f), forestMap.GridToLocal(vx + 3.0f, vy + 4.8f) },
            new[] { forestMap.GridToLocal(vx - 6.8f, vy + 2.6f), forestMap.GridToLocal(vx - 2.6f, vy + 5.8f) },
            new[] { forestMap.GridToLocal(vx - 4.5f, vy - 4.2f), forestMap.GridToLocal(vx - 2.0f, vy - 1.8f) },
            new[] { forestMap.GridToLocal(vx + 4.2f, vy - 4.0f), forestMap.GridToLocal(vx + 7.5f, vy - 1.2f) }
        };

        for (int i = 0; i < patrolRoutes.Length; i++)
        {
            GameObject gObj = new GameObject($"VillageGuard_Patrol_{i + 1}");
            gObj.transform.SetParent(forestRoot, false);
            Vector2 start = patrolRoutes[i][0];
            gObj.transform.localPosition = new Vector3(start.x, start.y, 0f);
            gObj.transform.localScale = Vector3.one * 0.43f;

            SpriteRenderer gSr = gObj.AddComponent<SpriteRenderer>();
            gSr.sprite = guardFrames[0][0];
            if (spriteMat != null) gSr.sharedMaterial = spriteMat;

            GymPatrolNPC25D patrol = gObj.AddComponent<GymPatrolNPC25D>();
            SerializedObject pSo = new SerializedObject(patrol);
            pSo.FindProperty("spriteRenderer").objectReferenceValue = gSr;
            if (player != null) pSo.FindProperty("playerTransform").objectReferenceValue = player.transform;
            if (hud != null) pSo.FindProperty("hud").objectReferenceValue = hud;
            AssignSpriteArray(pSo.FindProperty("walkSE"), guardFrames[0]);
            AssignSpriteArray(pSo.FindProperty("walkSW"), guardFrames[1]);
            AssignSpriteArray(pSo.FindProperty("walkNE"), guardFrames[2]);
            AssignSpriteArray(pSo.FindProperty("walkNW"), guardFrames[3]);

            SerializedProperty wpProp = pSo.FindProperty("waypointsLocal");
            wpProp.arraySize = patrolRoutes[i].Length;
            for (int w = 0; w < patrolRoutes[i].Length; w++)
            {
                wpProp.GetArrayElementAtIndex(w).vector2Value = patrolRoutes[i][w];
            }
            pSo.FindProperty("moveSpeed").floatValue = 0.92f + (i % 3) * 0.10f;
            pSo.FindProperty("frameRate").floatValue = 8.5f;
            pSo.FindProperty("interactRadius").floatValue = 0.85f;
            pSo.FindProperty("promptLabel").stringValue = "[E] Lính gác làng";

            SerializedProperty lines = pSo.FindProperty("dialogueLines");
            lines.arraySize = 2;
            lines.GetArrayElementAtIndex(0).stringValue = "Lính gác làng: Mọi thứ trong làng hôm nay đều yên bình!";
            lines.GetArrayElementAtIndex(1).stringValue = "Lính gác làng: Cẩn thận khi đi về phía đông bắc khu rừng, có Vua Sói lảng vảng ở đó.";
            pSo.ApplyModifiedPropertiesWithoutUndo();
            patrol.UpdateDepthSort();
        }
    }

    private static void CreateStaticVillageNpc(
        string objName,
        Transform parent,
        Sprite[][] frames,
        Vector2 localPos,
        float scale,
        Material spriteMat,
        PlayerMover25D player,
        NeighborNPC25D.DefaultFacing facing,
        string prompt,
        string[] dialogue)
    {
        GameObject obj = new GameObject(objName);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);
        obj.transform.localScale = Vector3.one * scale;

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = frames[(int)facing][0];
        if (spriteMat != null) sr.sharedMaterial = spriteMat;

        NeighborNPC25D npc = obj.AddComponent<NeighborNPC25D>();
        SerializedObject so = new SerializedObject(npc);
        so.FindProperty("spriteRenderer").objectReferenceValue = sr;
        if (player != null) so.FindProperty("playerTransform").objectReferenceValue = player.transform;
        so.FindProperty("interactRadius").floatValue = 0.90f;
        so.FindProperty("defaultFacing").enumValueIndex = (int)facing;
        so.FindProperty("idleSE").objectReferenceValue = frames[0][0];
        so.FindProperty("idleSW").objectReferenceValue = frames[1][0];
        so.FindProperty("idleNE").objectReferenceValue = frames[2][0];
        so.FindProperty("idleNW").objectReferenceValue = frames[3][0];
        so.FindProperty("promptLabel").stringValue = prompt;
        so.FindProperty("actionMode").enumValueIndex = (int)NeighborNPC25D.ActionMode.TalkOnly;
        SerializedProperty lines = so.FindProperty("dialogueLines");
        lines.arraySize = dialogue.Length;
        for (int i = 0; i < dialogue.Length; i++)
        {
            lines.GetArrayElementAtIndex(i).stringValue = dialogue[i];
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        npc.UpdateDepthSort();
    }

    private static void SpawnBoudicaCompanion(Transform forestRoot, FantasiaForestMap25D forestMap, PlayerMover25D player, Material spriteMat)
    {
        if (!File.Exists(BoudicaWalkPath) || !File.Exists(BoudicaAttackPath)) return;

        float[] rowY = { 567f, 378f, 189f, 0f };
        float[] pivotY = { 14f / 189f, 14f / 189f, 14f / 189f, 14f / 189f };
        Sprite[][] walkFrames = SliceCharacterGridSheet(
            BoudicaWalkPath, "BoudicaWalk", 120f, startCol: 0, frameCount: 8, cellW: 168f, cellH: 189f,
            rowRectY: rowY, rowPivotY: pivotY);
        Sprite[][] atkFrames = SliceCharacterGridSheet(
            BoudicaAttackPath, "BoudicaAtk", 120f, startCol: 0, frameCount: 8, cellW: 168f, cellH: 189f,
            rowRectY: rowY, rowPivotY: pivotY);

        if (walkFrames == null || atkFrames == null) return;

        GameObject bObj = new GameObject("Boudica_NPC");
        bObj.transform.SetParent(forestRoot, false);
        Vector2 yardPos = forestMap.CottageExitSpawnLocalPosition + new Vector2(0.78f, -0.18f);
        bObj.transform.localPosition = new Vector3(yardPos.x, yardPos.y, 0f);
        bObj.transform.localScale = Vector3.one * 0.44f;

        SpriteRenderer bSr = bObj.AddComponent<SpriteRenderer>();
        bSr.sprite = walkFrames[1][0]; // SW facing
        if (spriteMat != null) bSr.sharedMaterial = spriteMat;

        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        CompanionNPC25D comp = bObj.AddComponent<CompanionNPC25D>();
        SerializedObject cSo = new SerializedObject(comp);
        cSo.FindProperty("spriteRenderer").objectReferenceValue = bSr;
        if (player != null) cSo.FindProperty("playerTransform").objectReferenceValue = player.transform;
        if (hud != null) cSo.FindProperty("hud").objectReferenceValue = hud;

        AssignSpriteArray(cSo.FindProperty("walkSE"), walkFrames[0]);
        AssignSpriteArray(cSo.FindProperty("walkSW"), walkFrames[1]);
        AssignSpriteArray(cSo.FindProperty("walkNE"), walkFrames[2]);
        AssignSpriteArray(cSo.FindProperty("walkNW"), walkFrames[3]);
        AssignSpriteArray(cSo.FindProperty("attackSE"), atkFrames[0]);
        AssignSpriteArray(cSo.FindProperty("attackSW"), atkFrames[1]);
        AssignSpriteArray(cSo.FindProperty("attackNE"), atkFrames[2]);
        AssignSpriteArray(cSo.FindProperty("attackNW"), atkFrames[3]);

        cSo.ApplyModifiedPropertiesWithoutUndo();
        comp.UpdateDepthSort();
    }

    private static void SpawnGoblinSlayerCompanion(Transform forestRoot, FantasiaForestMap25D forestMap, PlayerMover25D player, Material spriteMat)
    {
        if (!File.Exists(GoblinSlayerWalkPath) || !File.Exists(GoblinSlayerAttackPath)) return;

        float[] rowY = { 567f, 378f, 189f, 0f };
        float[] pivotY = { 8f / 189f, 8f / 189f, 8f / 189f, 8f / 189f };
        Sprite[][] walkFrames = SliceCharacterGridSheet(
            GoblinSlayerWalkPath, "GoblinSlayerWalk", 120f, startCol: 0, frameCount: 8, cellW: 168f, cellH: 189f,
            rowRectY: rowY, rowPivotY: pivotY);
        Sprite[][] atkFrames = SliceCharacterGridSheet(
            GoblinSlayerAttackPath, "GoblinSlayerAtk", 120f, startCol: 0, frameCount: 8, cellW: 168f, cellH: 189f,
            rowRectY: rowY, rowPivotY: pivotY);

        if (walkFrames == null || atkFrames == null) return;

        GameObject gsObj = new GameObject("GoblinSlayer_NPC");
        gsObj.transform.SetParent(forestRoot, false);
        // Right in the middle of the north-west Goblin pack so the player finds him actively fighting them
        Vector2 pos = forestMap.GridToLocal(10, 10);
        gsObj.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        gsObj.transform.localScale = Vector3.one * 0.50f;

        SpriteRenderer gsSr = gsObj.AddComponent<SpriteRenderer>();
        gsSr.sprite = walkFrames[0][0];
        if (spriteMat != null) gsSr.sharedMaterial = spriteMat;

        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        CompanionNPC25D comp = gsObj.AddComponent<CompanionNPC25D>();
        SerializedObject cSo = new SerializedObject(comp);
        cSo.FindProperty("spriteRenderer").objectReferenceValue = gsSr;
        if (player != null) cSo.FindProperty("playerTransform").objectReferenceValue = player.transform;
        if (hud != null) cSo.FindProperty("hud").objectReferenceValue = hud;
        cSo.FindProperty("npcName").stringValue = "Goblin Slayer";
        cSo.FindProperty("promptLabel").stringValue = "[E] Goblin Slayer";
        cSo.FindProperty("followDistance").floatValue = 0.85f;
        cSo.FindProperty("moveSpeed").floatValue = 2.15f;
        cSo.FindProperty("walkFps").floatValue = 9f;
        cSo.FindProperty("attackFps").floatValue = 13f;
        cSo.FindProperty("attackDamage").intValue = 14;
        cSo.FindProperty("combatSearchRadius").floatValue = 4.5f;
        cSo.FindProperty("attackRange").floatValue = 0.98f;
        cSo.FindProperty("attackCooldown").floatValue = 0.95f;
        cSo.FindProperty("interactRadius").floatValue = 1.25f;
        cSo.FindProperty("fightBeforeRecruit").boolValue = true;
        cSo.FindProperty("guardRadius").floatValue = 4.2f;
        cSo.FindProperty("preferredTargetName").stringValue = "Goblin";
        cSo.FindProperty("recruitMessage").stringValue = "Được. Nếu trên đường có goblin, ta sẽ đi cùng ngươi.";

        SerializedProperty lines = cSo.FindProperty("dialogueLines");
        lines.arraySize = 3;
        lines.GetArrayElementAtIndex(0).stringValue = "Goblin Slayer: ...Chỉ là một ổ goblin nhỏ thôi. Ta sẽ tiêu diệt hết.";
        lines.GetArrayElementAtIndex(1).stringValue = "Goblin Slayer: Ngươi cũng đi săn ở khu rừng tây bắc này à? Cẩn thận đấy.";
        lines.GetArrayElementAtIndex(2).stringValue = "Goblin Slayer: Goblin không bao giờ dừng lại cho đến khi con cuối cùng ngã xuống.";

        AssignSpriteArray(cSo.FindProperty("walkSE"), walkFrames[0]);
        AssignSpriteArray(cSo.FindProperty("walkSW"), walkFrames[1]);
        AssignSpriteArray(cSo.FindProperty("walkNE"), walkFrames[2]);
        AssignSpriteArray(cSo.FindProperty("walkNW"), walkFrames[3]);
        AssignSpriteArray(cSo.FindProperty("attackSE"), atkFrames[0]);
        AssignSpriteArray(cSo.FindProperty("attackSW"), atkFrames[1]);
        AssignSpriteArray(cSo.FindProperty("attackNE"), atkFrames[2]);
        AssignSpriteArray(cSo.FindProperty("attackNW"), atkFrames[3]);

        cSo.ApplyModifiedPropertiesWithoutUndo();
        comp.UpdateDepthSort();
    }

    private static void SpawnGoblinKingBoss(Transform forestRoot, FantasiaForestMap25D forestMap, PlayerMover25D player, Material spriteMat)
    {
        if (!File.Exists(GoblinKingWalkPath)) return;

        float[] rowY = { 567f, 378f, 189f, 0f };
        float[] pivotY = { 17f / 189f, 17f / 189f, 17f / 189f, 17f / 189f };
        Sprite[][] walkFrames = SliceCharacterGridSheet(
            GoblinKingWalkPath, "GoblinKingWalk", 120f, startCol: 0, frameCount: 8, cellW: 168f, cellH: 189f,
            rowRectY: rowY, rowPivotY: pivotY);

        if (walkFrames == null || walkFrames.Length < 4 || walkFrames[0].Length == 0) return;

        Sprite[][] atkFrames = null;
        if (File.Exists(GoblinKingAttackPath))
        {
            atkFrames = SliceCharacterGridSheet(
                GoblinKingAttackPath, "GoblinKingAtk", 120f, startCol: 0, frameCount: 8, cellW: 168f, cellH: 189f,
                rowRectY: rowY, rowPivotY: pivotY);
        }

        PlayerInventoryStatus25D inv = Object.FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);

        GameObject bossObj = new GameObject("GoblinKing_Boss");
        bossObj.transform.SetParent(forestRoot, false);
        // Far north-west corner behind the Goblin pack and Goblin Slayer
        Vector2 cornerPos = forestMap.GridToLocal(5, 5);
        bossObj.transform.localPosition = new Vector3(cornerPos.x, cornerPos.y, 0f);
        bossObj.transform.localScale = Vector3.one * 0.88f;

        SpriteRenderer bSr = bossObj.AddComponent<SpriteRenderer>();
        bSr.sprite = walkFrames[0][0]; // SE facing toward incoming challengers
        if (spriteMat != null) bSr.sharedMaterial = spriteMat;

        WolfEnemy25D boss = bossObj.AddComponent<WolfEnemy25D>();
        SerializedObject bSo = new SerializedObject(boss);
        bSo.FindProperty("spriteRenderer").objectReferenceValue = bSr;
        if (player != null) bSo.FindProperty("playerTransform").objectReferenceValue = player.transform;
        if (inv != null) bSo.FindProperty("inventory").objectReferenceValue = inv;
        if (hud != null) bSo.FindProperty("hud").objectReferenceValue = hud;
        bSo.FindProperty("enemyName").stringValue = "Vua Goblin";
        bSo.FindProperty("attackVerb").stringValue = "đập";
        bSo.FindProperty("isBoss").boolValue = true;
        bSo.FindProperty("maxHp").intValue = 220;
        bSo.FindProperty("attackDamage").intValue = 20;
        bSo.FindProperty("expReward").intValue = 200;
        bSo.FindProperty("goldReward").intValue = 450;
        bSo.FindProperty("respawnSeconds").floatValue = 45f;
        bSo.FindProperty("moveSpeed").floatValue = 1.45f;
        bSo.FindProperty("patrolRadius").floatValue = 1.3f;
        bSo.FindProperty("aggroRadius").floatValue = 4.2f;
        bSo.FindProperty("leashRadius").floatValue = 8.0f;
        bSo.FindProperty("biteRadius").floatValue = 0.95f;
        AssignSpriteArray(bSo.FindProperty("framesSE"), walkFrames[0]);
        AssignSpriteArray(bSo.FindProperty("framesSW"), walkFrames[1]);
        AssignSpriteArray(bSo.FindProperty("framesNE"), walkFrames[2]);
        AssignSpriteArray(bSo.FindProperty("framesNW"), walkFrames[3]);
        if (atkFrames != null && atkFrames.Length >= 4 && atkFrames[0].Length > 0)
        {
            AssignSpriteArray(bSo.FindProperty("attackSE"), atkFrames[0]);
            AssignSpriteArray(bSo.FindProperty("attackSW"), atkFrames[1]);
            AssignSpriteArray(bSo.FindProperty("attackNE"), atkFrames[2]);
            AssignSpriteArray(bSo.FindProperty("attackNW"), atkFrames[3]);
            bSo.FindProperty("attackFps").floatValue = 12f;
        }
        bSo.ApplyModifiedPropertiesWithoutUndo();
        boss.UpdateDepthSort();
    }

    private static void SpawnWolfKingBoss(Transform forestRoot, FantasiaForestMap25D forestMap, PlayerMover25D player, Material spriteMat)
    {
        if (!File.Exists(WolfKingSheetPath)) return;

        float[] rowY = { 567f, 378f, 189f, 0f };
        float[] pivotY = { 16f / 189f, 16f / 189f, 16f / 189f, 16f / 189f };
        Sprite[][] kingFrames = SliceCharacterGridSheet(
            WolfKingSheetPath, "WolfKing", 120f, startCol: 0, frameCount: 8, cellW: 168f, cellH: 189f,
            rowRectY: rowY, rowPivotY: pivotY);

        if (kingFrames == null || kingFrames.Length < 4 || kingFrames[0].Length == 0) return;

        PlayerInventoryStatus25D inv = Object.FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);

        GameObject bossObj = new GameObject("WolfKing_Boss");
        bossObj.transform.SetParent(forestRoot, false);
        Vector2 cornerPos = forestMap.GridToLocal(37, 8);
        bossObj.transform.localPosition = new Vector3(cornerPos.x, cornerPos.y, 0f);
        bossObj.transform.localScale = Vector3.one * 0.96f;

        SpriteRenderer bSr = bossObj.AddComponent<SpriteRenderer>();
        bSr.sprite = kingFrames[1][0]; // SW facing toward incoming challenger
        if (spriteMat != null) bSr.sharedMaterial = spriteMat;

        WolfEnemy25D boss = bossObj.AddComponent<WolfEnemy25D>();
        SerializedObject bSo = new SerializedObject(boss);
        bSo.FindProperty("spriteRenderer").objectReferenceValue = bSr;
        if (player != null) bSo.FindProperty("playerTransform").objectReferenceValue = player.transform;
        if (inv != null) bSo.FindProperty("inventory").objectReferenceValue = inv;
        if (hud != null) bSo.FindProperty("hud").objectReferenceValue = hud;
        bSo.FindProperty("enemyName").stringValue = "Vua Sói";
        bSo.FindProperty("isBoss").boolValue = true;
        bSo.FindProperty("maxHp").intValue = 180;
        bSo.FindProperty("attackDamage").intValue = 18;
        bSo.FindProperty("expReward").intValue = 150;
        bSo.FindProperty("goldReward").intValue = 350;
        bSo.FindProperty("respawnSeconds").floatValue = 45f;
        bSo.FindProperty("moveSpeed").floatValue = 1.6f;
        bSo.FindProperty("patrolRadius").floatValue = 1.2f;
        bSo.FindProperty("aggroRadius").floatValue = 4.2f;
        bSo.FindProperty("leashRadius").floatValue = 8.0f;
        bSo.FindProperty("biteRadius").floatValue = 0.95f;
        AssignSpriteArray(bSo.FindProperty("framesSE"), kingFrames[0]);
        AssignSpriteArray(bSo.FindProperty("framesSW"), kingFrames[1]);
        AssignSpriteArray(bSo.FindProperty("framesNE"), kingFrames[2]);
        AssignSpriteArray(bSo.FindProperty("framesNW"), kingFrames[3]);
        bSo.ApplyModifiedPropertiesWithoutUndo();
        boss.UpdateDepthSort();
    }

    private static void SpawnFantasiaWolves(Transform forestRoot, FantasiaForestMap25D forestMap, PlayerMover25D player, Material spriteMat)
    {
        if (!File.Exists(WolfSheetPath)) return;

        float[] wolfRowY = { 567f, 378f, 189f, 0f };
        float[] wolfPivotY = { 16f / 189f, 16f / 189f, 16f / 189f, 16f / 189f };
        Sprite[][] wolfFrames = SliceCharacterGridSheet(
            WolfSheetPath, "Wolf", 120f, startCol: 0, frameCount: 8, cellW: 168f, cellH: 189f,
            rowRectY: wolfRowY, rowPivotY: wolfPivotY);

        if (wolfFrames == null || wolfFrames.Length < 4 || wolfFrames[0].Length == 0) return;

        Vector2Int[] spawnSpots =
        {
            new Vector2Int(14, 24),
            new Vector2Int(12, 16),
            new Vector2Int(28, 25),
            new Vector2Int(30, 14),
            new Vector2Int(21, 31),
            new Vector2Int(16, 10)
        };

        PlayerInventoryStatus25D inv = Object.FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);

        for (int i = 0; i < spawnSpots.Length; i++)
        {
            GameObject wolfObj = new GameObject($"Wolf_{i + 1}");
            wolfObj.transform.SetParent(forestRoot, false);
            Vector2 pos = forestMap.GridToLocal(spawnSpots[i].x, spawnSpots[i].y);
            wolfObj.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
            wolfObj.transform.localScale = Vector3.one * 0.56f;

            SpriteRenderer wSr = wolfObj.AddComponent<SpriteRenderer>();
            wSr.sprite = wolfFrames[0][0];
            if (spriteMat != null) wSr.sharedMaterial = spriteMat;

            WolfEnemy25D w = wolfObj.AddComponent<WolfEnemy25D>();
            SerializedObject wSo = new SerializedObject(w);
            wSo.FindProperty("spriteRenderer").objectReferenceValue = wSr;
            if (player != null) wSo.FindProperty("playerTransform").objectReferenceValue = player.transform;
            if (inv != null) wSo.FindProperty("inventory").objectReferenceValue = inv;
            if (hud != null) wSo.FindProperty("hud").objectReferenceValue = hud;
            AssignSpriteArray(wSo.FindProperty("framesSE"), wolfFrames[0]);
            AssignSpriteArray(wSo.FindProperty("framesSW"), wolfFrames[1]);
            AssignSpriteArray(wSo.FindProperty("framesNE"), wolfFrames[2]);
            AssignSpriteArray(wSo.FindProperty("framesNW"), wolfFrames[3]);
            wSo.ApplyModifiedPropertiesWithoutUndo();
            w.UpdateDepthSort();
        }
    }

    private static void SpawnFantasiaGoblins(Transform forestRoot, FantasiaForestMap25D forestMap, PlayerMover25D player, Material spriteMat)
    {
        if (!File.Exists(GoblinSheetPath)) return;

        float[] goblinRowY = { 567f, 378f, 189f, 0f };
        float[] goblinPivotY = { 17f / 189f, 17f / 189f, 17f / 189f, 17f / 189f };
        Sprite[][] goblinFrames = SliceCharacterGridSheet(
            GoblinSheetPath, "Goblin", 120f, startCol: 0, frameCount: 8, cellW: 168f, cellH: 189f,
            rowRectY: goblinRowY, rowPivotY: goblinPivotY);

        if (goblinFrames == null || goblinFrames.Length < 4 || goblinFrames[0].Length == 0) return;

        Sprite[][] goblinAtkFrames = null;
        if (File.Exists(GoblinAttackSheetPath))
        {
            goblinAtkFrames = SliceCharacterGridSheet(
                GoblinAttackSheetPath, "GoblinAtk", 120f, startCol: 0, frameCount: 8, cellW: 168f, cellH: 189f,
                rowRectY: goblinRowY, rowPivotY: goblinPivotY);
        }

        // North-west quadrant of Fantasia Forest (low gx, low gy — bamboo grove area, away from river)
        Vector2Int[] spawnSpots =
        {
            new Vector2Int(8, 8),
            new Vector2Int(11, 10),
            new Vector2Int(13, 8),
            new Vector2Int(10, 14),
            new Vector2Int(7, 12)
        };

        PlayerInventoryStatus25D inv = Object.FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);

        for (int i = 0; i < spawnSpots.Length; i++)
        {
            GameObject goblinObj = new GameObject($"Goblin_{i + 1}");
            goblinObj.transform.SetParent(forestRoot, false);
            Vector2 pos = forestMap.GridToLocal(spawnSpots[i].x, spawnSpots[i].y);
            goblinObj.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
            goblinObj.transform.localScale = Vector3.one * 0.52f;

            SpriteRenderer gSr = goblinObj.AddComponent<SpriteRenderer>();
            gSr.sprite = goblinFrames[0][0];
            if (spriteMat != null) gSr.sharedMaterial = spriteMat;

            WolfEnemy25D g = goblinObj.AddComponent<WolfEnemy25D>();
            SerializedObject gSo = new SerializedObject(g);
            gSo.FindProperty("spriteRenderer").objectReferenceValue = gSr;
            if (player != null) gSo.FindProperty("playerTransform").objectReferenceValue = player.transform;
            if (inv != null) gSo.FindProperty("inventory").objectReferenceValue = inv;
            if (hud != null) gSo.FindProperty("hud").objectReferenceValue = hud;
            gSo.FindProperty("enemyName").stringValue = "Goblin";
            gSo.FindProperty("attackVerb").stringValue = "đánh";
            gSo.FindProperty("maxHp").intValue = 45;
            gSo.FindProperty("attackDamage").intValue = 10;
            gSo.FindProperty("expReward").intValue = 35;
            gSo.FindProperty("goldReward").intValue = 65;
            gSo.FindProperty("respawnSeconds").floatValue = 18f;
            gSo.FindProperty("moveSpeed").floatValue = 1.35f;
            gSo.FindProperty("patrolRadius").floatValue = 1.8f;
            gSo.FindProperty("aggroRadius").floatValue = 3.5f;
            gSo.FindProperty("leashRadius").floatValue = 6.5f;
            gSo.FindProperty("biteRadius").floatValue = 0.72f;
            AssignSpriteArray(gSo.FindProperty("framesSE"), goblinFrames[0]);
            AssignSpriteArray(gSo.FindProperty("framesSW"), goblinFrames[1]);
            AssignSpriteArray(gSo.FindProperty("framesNE"), goblinFrames[2]);
            AssignSpriteArray(gSo.FindProperty("framesNW"), goblinFrames[3]);
            if (goblinAtkFrames != null && goblinAtkFrames.Length >= 4 && goblinAtkFrames[0].Length > 0)
            {
                AssignSpriteArray(gSo.FindProperty("attackSE"), goblinAtkFrames[0]);
                AssignSpriteArray(gSo.FindProperty("attackSW"), goblinAtkFrames[1]);
                AssignSpriteArray(gSo.FindProperty("attackNE"), goblinAtkFrames[2]);
                AssignSpriteArray(gSo.FindProperty("attackNW"), goblinAtkFrames[3]);
                gSo.FindProperty("attackFps").floatValue = 13f;
            }
            gSo.ApplyModifiedPropertiesWithoutUndo();
            g.UpdateDepthSort();
        }
    }

    private static Sprite[][] SliceCharacterGridSheet(
        string assetPath,
        string namePrefix,
        float ppu,
        int startCol,
        int frameCount,
        float cellW,
        float cellH,
        float[] rowRectY,
        float[] rowPivotY)
    {
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null) return null;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = ppu;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();

        SpriteDataProviderFactories factory = new SpriteDataProviderFactories();
        factory.Init();
        ISpriteEditorDataProvider provider = factory.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();

        string[] dirNames = { "SE", "SW", "NE", "NW" };
        List<SpriteRect> rects = new List<SpriteRect>(4 * frameCount);
        for (int r = 0; r < 4; r++)
        {
            for (int f = 0; f < frameCount; f++)
            {
                int col = startCol + f;
                rects.Add(new SpriteRect
                {
                    name = $"{namePrefix}_{dirNames[r]}_{f}",
                    rect = new Rect(col * cellW, rowRectY[r], cellW, cellH),
                    alignment = SpriteAlignment.Custom,
                    pivot = new Vector2(0.5f, rowPivotY[r])
                });
            }
        }

        provider.SetSpriteRects(rects.ToArray());
        provider.Apply();
        importer.SaveAndReimport();

        Dictionary<string, Sprite> byName = AssetDatabase.LoadAllAssetsAtPath(assetPath)
            .OfType<Sprite>()
            .ToDictionary(s => s.name, s => s);

        Sprite[][] result = new Sprite[4][];
        for (int r = 0; r < 4; r++)
        {
            result[r] = new Sprite[frameCount];
            for (int f = 0; f < frameCount; f++)
            {
                byName.TryGetValue($"{namePrefix}_{dirNames[r]}_{f}", out result[r][f]);
            }
        }
        return result;
    }

    private static Sprite ConfigureSingleSprite(string assetPath, Vector2 pivot)
    {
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
