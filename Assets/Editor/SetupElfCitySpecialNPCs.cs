using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Non-destructively adds the 2 new animated Elf City characters into FantasiaCaveRoot (64x64 Elf City):
///  - ElfCity_HighElf_NPC ("Tiên nữ Thánh Đô", patrolling GymPatrolNPC25D on Citadel terrace)
///  - ElfCity_Greatsword_NPC ("Kiếm sĩ Trọng kiếm", patrolling GymPatrolNPC25D on South Central Avenue)
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupElfCitySpecialNPCs
{
    private const string MarkerPath = "Library/SetupElfCitySpecialNPCs_v2.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string CaveRootName = "FantasiaCaveRoot";

    private const string HighElfSheetPath = "Assets/Sprites/FantasiaCave/ElfCity/ElfCity_HighElfWalkSheet.png";
    private const string GreatswordSheetPath = "Assets/Sprites/FantasiaCave/ElfCity/ElfCity_GreatswordElfSheet.png";

    static SetupElfCitySpecialNPCs()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Elf City Special NPCs")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    private static void RunSetup(bool silent)
    {
        if (!File.Exists(HighElfSheetPath) || !File.Exists(GreatswordSheetPath))
        {
            if (!silent) Debug.LogError("[SetupElfCitySpecialNPCs] Missing sprites in Assets/Sprites/FantasiaCave/ElfCity/.");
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
            if (!silent) Debug.LogError($"[SetupElfCitySpecialNPCs] Missing {CaveRootName} in scene.");
            return;
        }

        FantasiaCaveMap25D caveMap = caveRoot.GetComponent<FantasiaCaveMap25D>();
        if (caveMap == null)
        {
            if (!silent) Debug.LogError($"[SetupElfCitySpecialNPCs] Missing FantasiaCaveMap25D on {CaveRootName}.");
            return;
        }

        Sprite[][] highElfFrames = SliceSheet(HighElfSheetPath, "ElfHighElf", 8f / 189f);
        Sprite[][] greatswordFrames = SliceSheet(GreatswordSheetPath, "ElfGreatsword", 5f / 189f);
        if (highElfFrames == null || highElfFrames[0][0] == null || greatswordFrames == null || greatswordFrames[0][0] == null)
        {
            if (!silent) Debug.LogError("[SetupElfCitySpecialNPCs] Failed to slice Elf City NPC sheets.");
            return;
        }

        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        // 1. High Elf Noble/Priestess strolling gracefully across the Elven Sanctum Citadel East Terrace
        Transform oldHigh = caveRoot.transform.Find("ElfCity_HighElf_NPC");
        if (oldHigh != null) Object.DestroyImmediate(oldHigh.gameObject);

        Vector2[] highRoute =
        {
            new Vector2(34.2f, 17.8f),
            new Vector2(37.5f, 17.8f),
            new Vector2(37.5f, 19.0f),
            new Vector2(34.2f, 19.0f)
        };

        GameObject highGo = new GameObject("ElfCity_HighElf_NPC");
        highGo.transform.SetParent(caveRoot.transform, false);
        Vector2 highPos = caveMap.GridToLocal(highRoute[0].x, highRoute[0].y);
        highGo.transform.localPosition = new Vector3(highPos.x, highPos.y, 0f);
        highGo.transform.localRotation = Quaternion.identity;
        highGo.transform.localScale = Vector3.one * 0.43f;

        SpriteRenderer highSr = highGo.AddComponent<SpriteRenderer>();
        highSr.sprite = highElfFrames[1][0];
        if (spriteMat != null) highSr.sharedMaterial = spriteMat;

        GymPatrolNPC25D highPatrol = highGo.AddComponent<GymPatrolNPC25D>();
        SerializedObject hSo = new SerializedObject(highPatrol);
        hSo.FindProperty("spriteRenderer").objectReferenceValue = highSr;
        if (player != null) hSo.FindProperty("playerTransform").objectReferenceValue = player.transform;
        if (hud != null) hSo.FindProperty("hud").objectReferenceValue = hud;

        AssignSpriteArray(hSo.FindProperty("walkSE"), highElfFrames[0]);
        AssignSpriteArray(hSo.FindProperty("walkSW"), highElfFrames[1]);
        AssignSpriteArray(hSo.FindProperty("walkNE"), highElfFrames[2]);
        AssignSpriteArray(hSo.FindProperty("walkNW"), highElfFrames[3]);

        SerializedProperty hWp = hSo.FindProperty("waypointsLocal");
        hWp.arraySize = highRoute.Length;
        for (int i = 0; i < highRoute.Length; i++)
            hWp.GetArrayElementAtIndex(i).vector2Value = caveMap.GridToLocal(highRoute[i].x, highRoute[i].y);

        hSo.FindProperty("moveSpeed").floatValue = 0.78f;
        hSo.FindProperty("frameRate").floatValue = 8.5f;
        hSo.FindProperty("pauseMin").floatValue = 1.2f;
        hSo.FindProperty("pauseMax").floatValue = 2.6f;
        hSo.FindProperty("interactRadius").floatValue = 1.35f;
        hSo.FindProperty("promptLabel").stringValue = "[E] Tiên nữ Thánh Đô";

        SerializedProperty hLines = hSo.FindProperty("dialogueLines");
        hLines.arraySize = 3;
        hLines.GetArrayElementAtIndex(0).stringValue = "Tiên nữ Thánh Đô: Chào lữ khách. Ta phụng sự bên cạnh Lãnh đạo tại Điện chính Thánh Đô này.";
        hLines.GetArrayElementAtIndex(1).stringValue = "Tiên nữ Thánh Đô: Thành phố Elf được nuôi dưỡng bởi nguồn sáng dịu nhẹ của bốn hồ pha lê và rừng cây Tinh Thể Nguyệt Quang.";
        hLines.GetArrayElementAtIndex(2).stringValue = "Tiên nữ Thánh Đô: Nếu bạn đi xuống đại lộ phía nam sẽ gặp Kiếm sĩ Trọng kiếm đang canh gác cửa vào quảng trường.";
        hSo.ApplyModifiedPropertiesWithoutUndo();
        highPatrol.UpdateDepthSort();

        // 2. Dark-Elf Greatsword Guardian patrolling the South Central Grand Avenue
        Transform oldGs = caveRoot.transform.Find("ElfCity_Greatsword_NPC");
        if (oldGs != null) Object.DestroyImmediate(oldGs.gameObject);

        Vector2[] route =
        {
            new Vector2(29.8f, 39.2f),
            new Vector2(34.2f, 39.2f),
            new Vector2(34.2f, 43.2f),
            new Vector2(29.8f, 43.2f)
        };

        GameObject gsGo = new GameObject("ElfCity_Greatsword_NPC");
        gsGo.transform.SetParent(caveRoot.transform, false);
        Vector2 startPos = caveMap.GridToLocal(route[0].x, route[0].y);
        gsGo.transform.localPosition = new Vector3(startPos.x, startPos.y, 0f);
        gsGo.transform.localRotation = Quaternion.identity;
        gsGo.transform.localScale = Vector3.one * 0.43f;

        SpriteRenderer gsSr = gsGo.AddComponent<SpriteRenderer>();
        gsSr.sprite = greatswordFrames[0][0];
        if (spriteMat != null) gsSr.sharedMaterial = spriteMat;

        GymPatrolNPC25D patrol = gsGo.AddComponent<GymPatrolNPC25D>();
        SerializedObject pSo = new SerializedObject(patrol);
        pSo.FindProperty("spriteRenderer").objectReferenceValue = gsSr;
        if (player != null) pSo.FindProperty("playerTransform").objectReferenceValue = player.transform;
        if (hud != null) pSo.FindProperty("hud").objectReferenceValue = hud;

        AssignSpriteArray(pSo.FindProperty("walkSE"), greatswordFrames[0]);
        AssignSpriteArray(pSo.FindProperty("walkSW"), greatswordFrames[1]);
        AssignSpriteArray(pSo.FindProperty("walkNE"), greatswordFrames[2]);
        AssignSpriteArray(pSo.FindProperty("walkNW"), greatswordFrames[3]);

        SerializedProperty wp = pSo.FindProperty("waypointsLocal");
        wp.arraySize = route.Length;
        for (int i = 0; i < route.Length; i++)
            wp.GetArrayElementAtIndex(i).vector2Value = caveMap.GridToLocal(route[i].x, route[i].y);

        pSo.FindProperty("moveSpeed").floatValue = 0.86f;
        pSo.FindProperty("frameRate").floatValue = 8.5f;
        pSo.FindProperty("pauseMin").floatValue = 1.0f;
        pSo.FindProperty("pauseMax").floatValue = 2.4f;
        pSo.FindProperty("interactRadius").floatValue = 1.20f;
        pSo.FindProperty("promptLabel").stringValue = "[E] Kiếm sĩ Trọng kiếm";

        SerializedProperty gLines = pSo.FindProperty("dialogueLines");
        gLines.arraySize = 3;
        gLines.GetArrayElementAtIndex(0).stringValue = "Kiếm sĩ Trọng kiếm: Đại lộ phía nam dẫn từ khu lò rèn – doanh trại thẳng lên quảng trường Đài phun nước Pha lê.";
        gLines.GetArrayElementAtIndex(1).stringValue = "Kiếm sĩ Trọng kiếm: Thanh trọng kiếm này được rèn ngay tại lò rèn dưới lòng đất của thành phố Elf đấy.";
        gLines.GetArrayElementAtIndex(2).stringValue = "Kiếm sĩ Trọng kiếm: Cứ yên tâm dạo chơi nhé, ta luôn túc trực canh gác quanh khu trung tâm này.";
        pSo.ApplyModifiedPropertiesWithoutUndo();
        patrol.UpdateDepthSort();

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[SetupElfCitySpecialNPCs] Added ElfCity_HighElf_NPC and ElfCity_Greatsword_NPC into FantasiaCaveRoot.");
    }

    private static Sprite ConfigureSingleSprite(string assetPath, float ppu, Vector2 pivot)
    {
        TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (imp == null) return null;
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = ppu;
        imp.alphaIsTransparency = true;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.mipmapEnabled = false;
        imp.filterMode = FilterMode.Bilinear;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        TextureImporterSettings st = new TextureImporterSettings();
        imp.ReadTextureSettings(st);
        st.spriteAlignment = (int)SpriteAlignment.Custom;
        st.spritePivot = pivot;
        imp.SetTextureSettings(st);
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private static Sprite[][] SliceSheet(string assetPath, string namePrefix, float pivotY)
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
