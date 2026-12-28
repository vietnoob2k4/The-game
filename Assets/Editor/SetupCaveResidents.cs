using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Non-destructively slices the 4 cave resident 8x4 walk sprite sheets in Assets/Sprites/FantasiaCave/
/// and places 4 patrolling, interactive GymPatrolNPC25D residents across distinct obstacle-free wings
/// of FantasiaCaveRoot:
///  - CaveResident_GreenElf_NPC ("Lucie" - West Gate & Elf Stall promenade)
///  - CaveResident_BatDemon_NPC ("Phyllis" - South Forge & Barracks promenade)
///  - CaveResident_DarkElf_NPC ("Evelyn" - North Sanctum Citadel Terrace)
///  - CaveResident_RedMage_NPC (East Crystal Lake Bridgehead)
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupCaveResidents
{
    private const string MarkerPath = "Library/SetupCaveResidents_v4.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string CaveRootName = "FantasiaCaveRoot";

    private const string GreenElfSheet = "Assets/Sprites/FantasiaCave/ElfCity/LucieSheet.png";
    private const string BatDemonSheet = "Assets/Sprites/FantasiaCave/ElfCity/PhyllisSheet.png";
    private const string DarkElfSheet = "Assets/Sprites/FantasiaCave/ElfCity/EvelynSheet.png";
    private const string RedMageSheet = "Assets/Sprites/FantasiaCave/CaveResident_RedMageSheet.png";

    static SetupCaveResidents()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Cave Residents")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    private static void RunSetup(bool silent)
    {
        if (!File.Exists(GreenElfSheet) || !File.Exists(BatDemonSheet) || !File.Exists(DarkElfSheet) || !File.Exists(RedMageSheet))
        {
            if (!silent) Debug.LogError("[SetupCaveResidents] Missing one or more CaveResident sprite sheets in Assets/Sprites/FantasiaCave/.");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        GameObject caveRoot = FindRoot(CaveRootName);
        if (caveRoot == null)
        {
            if (!silent) Debug.LogError($"[SetupCaveResidents] Missing {CaveRootName} in scene.");
            return;
        }

        FantasiaCaveMap25D caveMap = caveRoot.GetComponent<FantasiaCaveMap25D>();
        if (caveMap == null)
        {
            if (!silent) Debug.LogError($"[SetupCaveResidents] Missing FantasiaCaveMap25D on {CaveRootName}.");
            return;
        }

        Sprite[][] greenElfFrames = SliceSheet(GreenElfSheet, "CaveResident_GreenElf");
        Sprite[][] batDemonFrames = SliceSheet(BatDemonSheet, "CaveResident_BatDemon");
        Sprite[][] darkElfFrames = SliceSheet(DarkElfSheet, "CaveResident_DarkElf");
        Sprite[][] redMageFrames = SliceSheet(RedMageSheet, "CaveResident_RedMage");

        if (greenElfFrames == null || batDemonFrames == null || darkElfFrames == null || redMageFrames == null ||
            greenElfFrames[0][0] == null || batDemonFrames[0][0] == null || darkElfFrames[0][0] == null || redMageFrames[0][0] == null)
        {
            if (!silent) Debug.LogError("[SetupCaveResidents] Failed to slice one or more cave resident sprite sheets.");
            return;
        }

        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        // 1. Lucie (Green Elf) — West Gate & Merchant Bazaar Avenue (clear of CaveExpMerchant_NPC at 15.0, 28.6)
        CreateResident(
            caveRoot.transform, caveMap, player, hud, spriteMat,
            "CaveResident_GreenElf_NPC", "[E] Lucie", greenElfFrames,
            new[]
            {
                new Vector2(11.5f, 30.8f),
                new Vector2(19.5f, 30.8f),
                new Vector2(19.5f, 33.4f),
                new Vector2(11.5f, 33.4f)
            },
            0.84f, 8.5f, 0.42f,
            new[]
            {
                "Lucie: Chào bạn! Tớ là Lucie, không khí quanh cổng tây mát lành ghê nhờ những cây Tinh Thể Nguyệt Quang đấy.",
                "Lucie: Bạn cần thuốc tăng EXP thì ghé quầy thương nhân Elf ngay gần đây nhé!",
                "Lucie: Thành phố ngầm của tộc Elf tuy khuất sâu trong hang nhưng vừa rộng lớn vừa yên bình lắm."
            });

        // 2. Phyllis (silver-twintail Elf) — South Forge & Garrison Barracks promenade
        CreateResident(
            caveRoot.transform, caveMap, player, hud, spriteMat,
            "CaveResident_BatDemon_NPC", "[E] Phyllis", batDemonFrames,
            new[]
            {
                new Vector2(28.0f, 44.5f),
                new Vector2(36.8f, 44.5f),
                new Vector2(36.8f, 46.8f),
                new Vector2(28.0f, 46.8f)
            },
            0.88f, 9f, 0.42f,
            new[]
            {
                "Phyllis: Hừm, chào lữ khách. Ta là Phyllis — lửa ở lò rèn phía nam ấm áp thật, chẳng bù cho mấy hẻm đá lạnh ngoài kia.",
                "Phyllis: Tụi mình phụ nhau trông coi rương vật tư và trang bị ở khu rèn – doanh trại này.",
                "Phyllis: Dưới tán cây tinh thể nguyệt quang này sống thoải mái không khác gì ngoài mặt đất."
            });

        // 3. Evelyn (Dark Elf) — North Sanctum Citadel Terrace
        CreateResident(
            caveRoot.transform, caveMap, player, hud, spriteMat,
            "CaveResident_DarkElf_NPC", "[E] Evelyn", darkElfFrames,
            new[]
            {
                new Vector2(25.5f, 19.8f),
                new Vector2(38.5f, 19.8f),
                new Vector2(38.5f, 21.8f),
                new Vector2(25.5f, 21.8f)
            },
            0.82f, 8.5f, 0.42f,
            new[]
            {
                "Evelyn: Chào bạn, ta là Evelyn. Điện chính Thánh Đô phía bắc thật nguy nga, ánh đèn tinh thể chiếu sáng cả quảng trường.",
                "Evelyn: Trưởng làng Delva đang đứng chỉ huy ngay trước bậc thềm điện chính đấy.",
                "Evelyn: Những cây Tinh Thể Nguyệt Quang chỉ hút ma lực từ hồ ngầm là tự tỏa sáng xanh dịu quanh năm."
            });

        // 4. Red Mage — East Arcane Sanctuary & Bioluminescent Grove Avenue
        CreateResident(
            caveRoot.transform, caveMap, player, hud, spriteMat,
            "CaveResident_RedMage_NPC", "[E] Pháp sư Hang động", redMageFrames,
            new[]
            {
                new Vector2(42.5f, 30.4f),
                new Vector2(49.0f, 30.4f),
                new Vector2(49.0f, 33.6f),
                new Vector2(42.5f, 33.6f)
            },
            0.80f, 8.5f, 0.42f,
            new[]
            {
                "Pháp sư Hang động: Dòng ma lực từ bia Cổ Ngữ phía đông nuôi dưỡng cả rừng cây nguyệt quang trong hang này đấy.",
                "Pháp sư Hang động: Ta thường đi dạo giữa khu rừng cây phát sáng để kiểm tra kết giới bốn hồ pha lê.",
                "Pháp sư Hang động: Nếu muốn tìm bạn đồng hành thiện chiến, hãy trò chuyện với chiến binh song rìu quanh đài phun nước trung tâm nhé."
            });

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log($"[SetupCaveResidents] Added 4 patrolling cave residents inside {CaveRootName}.");
    }

    private static void CreateResident(
        Transform caveRoot,
        FantasiaCaveMap25D caveMap,
        PlayerMover25D player,
        GameHUD25D hud,
        Material spriteMat,
        string objName,
        string prompt,
        Sprite[][] frames,
        Vector2[] gridRoute,
        float moveSpeed,
        float fps,
        float scale,
        string[] dialogue)
    {
        Transform existing = caveRoot.Find(objName);
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        GameObject go = new GameObject(objName);
        go.transform.SetParent(caveRoot, false);
        Vector2 startLocal = caveMap.GridToLocal(gridRoute[0].x, gridRoute[0].y);
        go.transform.localPosition = new Vector3(startLocal.x, startLocal.y, 0f);
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one * scale;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = frames[0][0];
        if (spriteMat != null) sr.sharedMaterial = spriteMat;

        GymPatrolNPC25D patrol = go.AddComponent<GymPatrolNPC25D>();
        SerializedObject so = new SerializedObject(patrol);
        so.FindProperty("spriteRenderer").objectReferenceValue = sr;
        if (player != null) so.FindProperty("playerTransform").objectReferenceValue = player.transform;
        if (hud != null) so.FindProperty("hud").objectReferenceValue = hud;

        AssignSpriteArray(so.FindProperty("walkSE"), frames[0]);
        AssignSpriteArray(so.FindProperty("walkSW"), frames[1]);
        AssignSpriteArray(so.FindProperty("walkNE"), frames[2]);
        AssignSpriteArray(so.FindProperty("walkNW"), frames[3]);

        SerializedProperty wp = so.FindProperty("waypointsLocal");
        wp.arraySize = gridRoute.Length;
        for (int i = 0; i < gridRoute.Length; i++)
        {
            wp.GetArrayElementAtIndex(i).vector2Value = caveMap.GridToLocal(gridRoute[i].x, gridRoute[i].y);
        }

        so.FindProperty("moveSpeed").floatValue = moveSpeed;
        so.FindProperty("frameRate").floatValue = fps;
        so.FindProperty("pauseMin").floatValue = 1.1f;
        so.FindProperty("pauseMax").floatValue = 2.4f;
        so.FindProperty("interactRadius").floatValue = 1.15f;
        so.FindProperty("promptLabel").stringValue = prompt;

        SerializedProperty lines = so.FindProperty("dialogueLines");
        lines.arraySize = dialogue.Length;
        for (int i = 0; i < dialogue.Length; i++)
        {
            lines.GetArrayElementAtIndex(i).stringValue = dialogue[i];
        }

        so.ApplyModifiedPropertiesWithoutUndo();
        patrol.UpdateDepthSort();
    }

    private static Sprite[][] SliceSheet(string assetPath, string namePrefix)
    {
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null) return null;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = 120f;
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

        float cellW = 168f;
        float cellH = 189f;
        float[] rowRectY = { 567f, 378f, 189f, 0f };
        float pivotY = 10f / 189f;
        string[] dirNames = { "SE", "SW", "NE", "NW" };

        List<SpriteRect> rects = new List<SpriteRect>(32);
        for (int r = 0; r < 4; r++)
        {
            for (int f = 0; f < 8; f++)
            {
                rects.Add(new SpriteRect
                {
                    name = $"{namePrefix}_{dirNames[r]}_{f}",
                    rect = new Rect(f * cellW, rowRectY[r], cellW, cellH),
                    alignment = SpriteAlignment.Custom,
                    pivot = new Vector2(0.5f, pivotY)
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
            result[r] = new Sprite[8];
            for (int f = 0; f < 8; f++)
            {
                byName.TryGetValue($"{namePrefix}_{dirNames[r]}_{f}", out result[r][f]);
            }
        }
        return result;
    }

    private static void AssignSpriteArray(SerializedProperty prop, Sprite[] sprites)
    {
        prop.arraySize = sprites.Length;
        for (int i = 0; i < sprites.Length; i++)
        {
            prop.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
        }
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
