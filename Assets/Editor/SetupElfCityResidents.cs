using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Non-destructively slices Assets/Sprites/FantasiaCave/ElfCity/ElfCityResidentSheet.png (8x4, SE/SW/NE/NW)
/// and spawns 4 patrolling, interactive Elf City residents/sentinels (GymPatrolNPC25D) across the
/// 4 quiet corner ring promenades of the 64x64 subterranean Elf City (FantasiaCaveRoot).
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupElfCityResidents
{
    private const string MarkerPath = "Library/SetupElfCityResidents_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string CaveRootName = "FantasiaCaveRoot";
    private const string SheetPath = "Assets/Sprites/FantasiaCave/ElfCity/ElfCityResidentSheet.png";

    static SetupElfCityResidents()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Elf City Residents")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    private static void RunSetup(bool silent)
    {
        if (!File.Exists(SheetPath))
        {
            if (!silent) Debug.LogError($"[SetupElfCityResidents] Missing sheet: {SheetPath}");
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
            if (!silent) Debug.LogError($"[SetupElfCityResidents] Missing {CaveRootName} in scene.");
            return;
        }

        FantasiaCaveMap25D caveMap = caveRoot.GetComponent<FantasiaCaveMap25D>();
        if (caveMap == null)
        {
            if (!silent) Debug.LogError($"[SetupElfCityResidents] Missing FantasiaCaveMap25D on {CaveRootName}.");
            return;
        }

        Sprite[][] frames = SliceSheet();
        if (frames == null || frames[0][0] == null)
        {
            if (!silent) Debug.LogError("[SetupElfCityResidents] Failed to slice ElfCityResidentSheet.png.");
            return;
        }

        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        // 4 distinct obstacle-free corner ring promenades (margin >= 0.45 from all props, trees & lakes)
        CreateResident(
            caveRoot.transform, caveMap, player, hud, spriteMat,
            "ElfCityResident_1", "[E] Cư dân Elf", frames,
            new[] { new Vector2(21.0f, 21.8f), new Vector2(24.0f, 21.8f), new Vector2(24.0f, 23.8f), new Vector2(21.0f, 23.8f) },
            0.84f, 8.5f, 0.42f,
            new[]
            {
                "Cư dân Elf: Chào mừng bạn đến Thành phố Ngầm của tộc Elf!",
                "Cư dân Elf: Những hàng cây Tinh Thể Nguyệt Quang tỏa sáng suốt ngày đêm nhờ ma lực bốn hồ ngầm.",
                "Cư dân Elf: Lối tây bắc này nối thẳng lên sân Điện chính Thánh Đô đấy."
            });

        CreateResident(
            caveRoot.transform, caveMap, player, hud, spriteMat,
            "ElfCityResident_2", "[E] Chiến binh Elf", frames,
            new[] { new Vector2(40.0f, 21.8f), new Vector2(43.0f, 21.8f), new Vector2(43.0f, 23.8f), new Vector2(40.0f, 23.8f) },
            0.88f, 9f, 0.42f,
            new[]
            {
                "Chiến binh Elf: Ta phụ trách tuần tra góc đông bắc, bảo vệ khu nhà ở và hồ pha lê.",
                "Chiến binh Elf: Thành phố tuy ẩn mình dưới lòng đất nhưng lúc nào cũng yên bình và rực rỡ.",
                "Chiến binh Elf: Đi thẳng về phía đông là tới khu rừng cây phát sáng quanh Bia Cổ Ngữ!"
            });

        CreateResident(
            caveRoot.transform, caveMap, player, hud, spriteMat,
            "ElfCityResident_3", "[E] Cư dân Elf", frames,
            new[] { new Vector2(21.0f, 40.5f), new Vector2(24.0f, 40.5f), new Vector2(24.0f, 43.0f), new Vector2(21.0f, 43.0f) },
            0.80f, 8.5f, 0.42f,
            new[]
            {
                "Cư dân Elf: Khu tây nam này mát mẻ lắm, đứng ngay giữa chợ thuốc và khu lò rèn phía nam.",
                "Cư dân Elf: Đèn hoa pha lê dọc đường là do các nghệ nhân Elf chế tác từ tinh thể hang động đấy."
            });

        CreateResident(
            caveRoot.transform, caveMap, player, hud, spriteMat,
            "ElfCityResident_4", "[E] Chiến binh Elf", frames,
            new[] { new Vector2(40.0f, 40.5f), new Vector2(43.0f, 40.5f), new Vector2(43.0f, 43.0f), new Vector2(40.0f, 43.0f) },
            0.86f, 9f, 0.42f,
            new[]
            {
                "Chiến binh Elf: Góc đông nam này gần doanh trại và khu nhà ở yên tĩnh nhất thành phố.",
                "Chiến binh Elf: Nếu bạn thích ngắm cảnh, hãy ghé quảng trường Đài phun nước Pha lê ngay trung tâm nhé!"
            });

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log($"[SetupElfCityResidents] Added 4 patrolling Elf City residents inside {CaveRootName}.");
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
        so.FindProperty("pauseMin").floatValue = 1.0f;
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

    private static Sprite[][] SliceSheet()
    {
        TextureImporter importer = AssetImporter.GetAtPath(SheetPath) as TextureImporter;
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
        float pivotY = 6f / 189f;
        string[] dirNames = { "SE", "SW", "NE", "NW" };

        List<SpriteRect> rects = new List<SpriteRect>(32);
        for (int r = 0; r < 4; r++)
        {
            for (int f = 0; f < 8; f++)
            {
                rects.Add(new SpriteRect
                {
                    name = $"ElfCityResident_{dirNames[r]}_{f}",
                    rect = new Rect(f * cellW, rowRectY[r], cellW, cellH),
                    alignment = SpriteAlignment.Custom,
                    pivot = new Vector2(0.5f, pivotY)
                });
            }
        }

        provider.SetSpriteRects(rects.ToArray());
        provider.Apply();
        importer.SaveAndReimport();

        Dictionary<string, Sprite> byName = AssetDatabase.LoadAllAssetsAtPath(SheetPath)
            .OfType<Sprite>()
            .ToDictionary(s => s.name, s => s);

        Sprite[][] result = new Sprite[4][];
        for (int r = 0; r < 4; r++)
        {
            result[r] = new Sprite[8];
            for (int f = 0; f < 8; f++)
            {
                byName.TryGetValue($"ElfCityResident_{dirNames[r]}_{f}", out result[r][f]);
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
