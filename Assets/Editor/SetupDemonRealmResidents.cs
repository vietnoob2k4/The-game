using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Non-destructively slices DemonResidentSheet.png & DemonCrownKnightSheet.png (8x4, SE/SW/NE/NW)
/// and places 4 patrolling Demoness residents/guards plus DemonCrownKnight_NPC across
/// the open boulevards & plazas of FantasiaDemonRealmRoot (64x64 Quỷ Giới).
/// </summary>
[InitializeOnLoad]
public static class SetupDemonRealmResidents
{
    private const string MarkerPath = "Library/SetupDemonRealmResidents_v2.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string DemonRootName = "FantasiaDemonRealmRoot";
    private const string SheetPath = "Assets/Sprites/FantasiaDemonRealm/DemonResidentSheet.png";
    private const string CrownKnightSheetPath = "Assets/Sprites/FantasiaDemonRealm/DemonCrownKnightSheet.png";

    static SetupDemonRealmResidents()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Demon Realm Residents")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    private static void RunSetup(bool silent)
    {
        if (!File.Exists(SheetPath))
        {
            if (!silent) Debug.LogError($"[SetupDemonRealmResidents] Missing sheet: {SheetPath}");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        GameObject demonRoot = FindRoot(DemonRootName);
        if (demonRoot == null)
        {
            if (!silent) Debug.LogError($"[SetupDemonRealmResidents] Missing {DemonRootName} in scene. Run Tools/Setup Demon Realm first.");
            return;
        }

        FantasiaDemonRealmMap25D demonMap = demonRoot.GetComponent<FantasiaDemonRealmMap25D>();
        if (demonMap == null)
        {
            if (!silent) Debug.LogError($"[SetupDemonRealmResidents] Missing FantasiaDemonRealmMap25D on {DemonRootName}.");
            return;
        }

        Sprite[][] frames = SliceSheet(SheetPath, "DemonResident");
        Sprite[][] crownFrames = File.Exists(CrownKnightSheetPath) ? SliceSheet(CrownKnightSheetPath, "DemonCrownKnight") : null;
        if (frames == null || frames[0][0] == null)
        {
            if (!silent) Debug.LogError("[SetupDemonRealmResidents] Failed to slice DemonResidentSheet.png.");
            return;
        }

        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        CreateResident(
            demonRoot.transform, demonMap, player, hud, spriteMat,
            "DemonResident_1", "[E] Vệ binh Quỷ tộc", frames,
            new[] { new Vector2(27.5f, 27.5f), new Vector2(36.5f, 27.5f), new Vector2(36.5f, 36.5f), new Vector2(27.5f, 36.5f) },
            0.88f, 9f, 0.44f,
            new[]
            {
                "Vệ binh Quỷ tộc: Cẩn thận bước chân quanh Đài phun Dung Nham ở trung tâm này nhé, kẻ nhân loại!",
                "Vệ binh Quỷ tộc: Bốn hồ dung nham nuôi dưỡng cả những hàng cây Tro Tàn Huyết Quang lẫn cây Bóng Đêm Hắc Ám đấy.",
                "Vệ binh Quỷ tộc: Nữ Chúa Quỷ Giới đang ngự trước Thành lũy Hắc Diện Thạch ở phía bắc."
            });

        CreateResident(
            demonRoot.transform, demonMap, player, hud, spriteMat,
            "DemonResident_2", "[E] Cư dân Quỷ tộc", frames,
            new[] { new Vector2(12.5f, 30.2f), new Vector2(19.5f, 30.2f), new Vector2(19.5f, 33.8f), new Vector2(12.5f, 33.8f) },
            0.84f, 8.5f, 0.44f,
            new[]
            {
                "Cư dân Quỷ tộc: Hiếm khi thấy người từ Khu rừng Fantasia dám bước qua khe nứt cổng tây lắm đấy.",
                "Cư dân Quỷ tộc: Đừng lo, nếu ngươi không gây rối thì ở Quỷ Giới cũng không ai làm khó ngươi đâu."
            });

        CreateResident(
            demonRoot.transform, demonMap, player, hud, spriteMat,
            "DemonResident_3", "[E] Cư dân Quỷ tộc", frames,
            new[] { new Vector2(25.5f, 19.8f), new Vector2(38.5f, 19.8f), new Vector2(38.5f, 22.0f), new Vector2(25.5f, 22.0f) },
            0.86f, 9f, 0.44f,
            new[]
            {
                "Cư dân Quỷ tộc: Trước mặt ngươi là thềm Thành lũy Hắc Diện Thạch của Nữ Chúa Quỷ Giới.",
                "Cư dân Quỷ tộc: Ánh đèn hỏa ngục chiếu rọi quanh năm khiến kinh thành lúc nào cũng rực đỏ huyền bí."
            });

        CreateResident(
            demonRoot.transform, demonMap, player, hud, spriteMat,
            "DemonResident_4", "[E] Vệ binh Quỷ tộc", frames,
            new[] { new Vector2(42.5f, 30.0f), new Vector2(49.0f, 30.0f), new Vector2(49.0f, 34.0f), new Vector2(42.5f, 34.0f) },
            0.88f, 9f, 0.44f,
            new[]
            {
                "Vệ binh Quỷ tộc: Đại lộ đông dẫn tới Bia Cổ Ngữ Huyết Ấn giữa rừng cây Bóng Đêm.",
                "Vệ binh Quỷ tộc: Khi nào muốn về Rừng Fantasia, cứ quay lại cổng khe nứt phía tây là được."
            });

        if (crownFrames != null && crownFrames[0][0] != null)
        {
            CreateResident(
                demonRoot.transform, demonMap, player, hud, spriteMat,
                "DemonCrownKnight_NPC", "[E] Kỵ sĩ Quỷ Giới", crownFrames,
                new[] { new Vector2(27.0f, 44.5f), new Vector2(37.0f, 44.5f), new Vector2(37.0f, 52.5f), new Vector2(27.0f, 52.5f) },
                0.86f, 9f, 0.46f,
                new[]
                {
                    "Kỵ sĩ Quỷ Giới: Đại sảnh phía nam này là nơi quân đoàn hắc diện thạch tập hợp dưới trướng Nữ Chúa.",
                    "Kỵ sĩ Quỷ Giới: Ánh dung nham soi sáng khắp bốn góc thành, nhưng chỉ kẻ đủ bản lĩnh mới đứng vững nổi ở Quỷ Giới.",
                    "Kỵ sĩ Quỷ Giới: Cứ tự nhiên tham quan, thanh trọng kiếm này sẽ để yên nếu ngươi tôn trọng luật của lãnh địa!"
                });
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log($"[SetupDemonRealmResidents] Added 4 patrolling Demoness residents inside {DemonRootName}.");
    }

    private static void CreateResident(
        Transform demonRoot,
        FantasiaDemonRealmMap25D demonMap,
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
        Transform existing = demonRoot.Find(objName);
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        GameObject go = new GameObject(objName);
        go.transform.SetParent(demonRoot, false);
        Vector2 startLocal = demonMap.GridToLocal(gridRoute[0].x, gridRoute[0].y);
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
            wp.GetArrayElementAtIndex(i).vector2Value = demonMap.GridToLocal(gridRoute[i].x, gridRoute[i].y);

        so.FindProperty("moveSpeed").floatValue = moveSpeed;
        so.FindProperty("frameRate").floatValue = fps;
        so.FindProperty("pauseMin").floatValue = 1.0f;
        so.FindProperty("pauseMax").floatValue = 2.4f;
        so.FindProperty("interactRadius").floatValue = 1.20f;
        so.FindProperty("promptLabel").stringValue = prompt;

        SerializedProperty lines = so.FindProperty("dialogueLines");
        lines.arraySize = dialogue.Length;
        for (int i = 0; i < dialogue.Length; i++)
            lines.GetArrayElementAtIndex(i).stringValue = dialogue[i];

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
        float pivotY = 8f / 189f;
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
                byName.TryGetValue($"{namePrefix}_{dirNames[r]}_{f}", out result[r][f]);
        }
        return result;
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
