using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Non-destructively slices both Park walker 8x4 sprite sheets and adds two strolling,
/// interactive NPCs into ParkRoot along verified obstacle-free park paths:
///  - ParkGirlLollipop_NPC (east promenade near the fountain)
///  - ParkGirlFan_NPC (full scenic loop around the central fountain plaza)
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupParkWalkers
{
    private const string MarkerPath = "Library/SetupParkWalkers_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string LollipopSheetPath = "Assets/Sprites/Park/ParkGirlLollipopSheet.png";
    private const string FanSheetPath = "Assets/Sprites/Park/ParkGirlFanSheet.png";
    private const string ParkRootName = "ParkRoot";

    static SetupParkWalkers()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Park Walkers")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    private static void RunSetup(bool silent)
    {
        if (!File.Exists(LollipopSheetPath) || !File.Exists(FanSheetPath))
        {
            if (!silent) Debug.LogError("[SetupParkWalkers] Missing sprite sheets in Assets/Sprites/Park/");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        GameObject parkRoot = FindRoot(ParkRootName);
        if (parkRoot == null)
        {
            if (!silent) Debug.LogError($"[SetupParkWalkers] Missing {ParkRootName} in scene.");
            return;
        }

        ModularCityMap25D parkMap = parkRoot.GetComponent<ModularCityMap25D>();
        if (parkMap == null)
        {
            if (!silent) Debug.LogError($"[SetupParkWalkers] Missing ModularCityMap25D on {ParkRootName}.");
            return;
        }

        float[] rowY = { 567f, 378f, 189f, 0f };
        Sprite[][] lollipopFrames = SliceCharacterGridSheet(
            LollipopSheetPath, "ParkGirlLollipop", 120f, 168f, 189f, rowY,
            new[] { 4f / 189f, 4f / 189f, 5f / 189f, 6f / 189f });
        Sprite[][] fanFrames = SliceCharacterGridSheet(
            FanSheetPath, "ParkGirlFan", 120f, 168f, 189f, rowY,
            new[] { 5f / 189f, 5f / 189f, 6f / 189f, 7f / 189f });

        if (lollipopFrames == null || lollipopFrames[0][0] == null || fanFrames == null || fanFrames[0][0] == null)
        {
            if (!silent) Debug.LogError("[SetupParkWalkers] Failed to slice Park walker sprite sheets.");
            return;
        }

        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        // 1. Silver-haired girl with purple track jacket & pink lollipop strolling the east park promenade
        CreateWalker(
            parkRoot.transform, parkMap, player, hud, spriteMat,
            "ParkGirlLollipop_NPC", "[E] Cô gái kẹo mút", lollipopFrames,
            new[]
            {
                new Vector2(13.2f, 4.6f),
                new Vector2(17.6f, 4.6f),
                new Vector2(18.2f, 5.5f),
                new Vector2(14.8f, 5.6f),
                new Vector2(13.2f, 5.2f)
            },
            0.92f, 9f, 0.56f,
            new[]
            {
                "Cô gái kẹo mút: Nè, công viên hôm nay thoáng mát ghê luôn!",
                "Cô gái kẹo mút: Tớ đang vừa ăn kẹo mút vừa đi dạo quanh đây nè.",
                "Cô gái kẹo mút: Chỗ góc kia có xe trà sữa trân châu ngon lắm đấy!"
            });

        // 2. Red-haired schoolgirl with purple folding fan walking around the central fountain plaza
        CreateWalker(
            parkRoot.transform, parkMap, player, hud, spriteMat,
            "ParkGirlFan_NPC", "[E] Cô gái cầm quạt", fanFrames,
            new[]
            {
                new Vector2(8.4f, 4.5f),
                new Vector2(8.6f, 3.5f),
                new Vector2(10.5f, 2.6f),
                new Vector2(12.1f, 3.5f),
                new Vector2(12.3f, 5.0f),
                new Vector2(11.2f, 6.3f),
                new Vector2(9.6f, 6.3f),
                new Vector2(8.4f, 5.3f)
            },
            0.84f, 8.5f, 0.56f,
            new[]
            {
                "Cô gái cầm quạt: Đài phun nước ở giữa quảng trường nghe róc rách dễ chịu thật đấy.",
                "Cô gái cầm quạt: Thời tiết hơi nắng nhẹ nên mang theo quạt xếp là chuẩn bài rồi.",
                "Cô gái cầm quạt: Đi hết công viên sang phía đông là tới khu phố văn phòng công ty đó!"
            });

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[SetupParkWalkers] Added ParkGirlLollipop_NPC and ParkGirlFan_NPC walking in ParkRoot.");
    }

    private static void CreateWalker(
        Transform parkRoot,
        ModularCityMap25D parkMap,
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
        Transform existing = parkRoot.Find(objName);
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        GameObject go = new GameObject(objName);
        go.transform.SetParent(parkRoot, false);
        Vector2 startLocal = parkMap.GridToLocal(gridRoute[0].x, gridRoute[0].y);
        go.transform.localPosition = new Vector3(startLocal.x, startLocal.y, 0f);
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
            wp.GetArrayElementAtIndex(i).vector2Value = parkMap.GridToLocal(gridRoute[i].x, gridRoute[i].y);
        }

        so.FindProperty("moveSpeed").floatValue = moveSpeed;
        so.FindProperty("frameRate").floatValue = fps;
        so.FindProperty("interactRadius").floatValue = 1.0f;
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

    private static Sprite[][] SliceCharacterGridSheet(
        string assetPath,
        string namePrefix,
        float ppu,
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
