using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Non-destructively slices and adds 3 more patrolling, interactive residents/warriors
/// into the 64x64 subterranean Elf City (FantasiaCaveRoot):
///  - ElfCity_Spear_NPC ("Thương binh Elf", Citadel West Terrace)
///  - ElfCity_Blade_NPC ("Chiến sĩ Elf", South Forge & Barracks Courtyard)
///  - ElfCity_Pink_NPC ("Trinh sát Tiên bóng tối", East Sanctuary Grove)
///  - ElfCity_Paladin_NPC ("Hiệp sĩ Elf", West-to-Central Grand Avenue)
///  - ElfCity_CrimsonKnight_NPC ("Kỵ sĩ Huyết Kiếm", North-Central Citadel Avenue)
///  - ElfCity_RedCape_NPC ("Kiếm sĩ Áo choàng Đỏ", East-Central Grand Avenue)
///  - ElfCity_NightElf_NPC ("Chiến binh Tiên Đêm", South West Bazaar Promenade)
///  - ElfCity_SpearGate_NPC ("Lính gác Cổng Tây", West Gatehouse Entrance)
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupElfCityMoreNPCs
{
    private const string MarkerPath = "Library/SetupElfCityMoreNPCs_v4.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string CaveRootName = "FantasiaCaveRoot";

    private const string SpearSheet = "Assets/Sprites/FantasiaCave/ElfCity/ElfCity_SpearElfSheet.png";
    private const string BladeSheet = "Assets/Sprites/FantasiaCave/ElfCity/ElfCity_BladeElfSheet.png";
    private const string PinkSheet = "Assets/Sprites/FantasiaCave/ElfCity/ElfCity_PinkElfSheet.png";
    private const string PaladinSheet = "Assets/Sprites/FantasiaCave/ElfCity/ElfCity_PaladinElfSheet.png";
    private const string CrimsonSheet = "Assets/Sprites/FantasiaCave/ElfCity/ElfCity_CrimsonKnightSheet.png";
    private const string RedCapeSheet = "Assets/Sprites/FantasiaCave/ElfCity/ElfCity_RedCapeElfSheet.png";
    private const string NightElfSheet = "Assets/Sprites/FantasiaCave/ElfCity/ElfCity_NightElfSheet.png";

    static SetupElfCityMoreNPCs()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Elf City Extra Residents")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    private static void RunSetup(bool silent)
    {
        if (!File.Exists(SpearSheet) || !File.Exists(BladeSheet) || !File.Exists(PinkSheet) || !File.Exists(PaladinSheet) || !File.Exists(CrimsonSheet) || !File.Exists(RedCapeSheet) || !File.Exists(NightElfSheet))
        {
            if (!silent) Debug.LogError("[SetupElfCityMoreNPCs] Missing one or more sheets in Assets/Sprites/FantasiaCave/ElfCity/.");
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
            if (!silent) Debug.LogError($"[SetupElfCityMoreNPCs] Missing {CaveRootName} in scene.");
            return;
        }

        FantasiaCaveMap25D caveMap = caveRoot.GetComponent<FantasiaCaveMap25D>();
        if (caveMap == null)
        {
            if (!silent) Debug.LogError($"[SetupElfCityMoreNPCs] Missing FantasiaCaveMap25D on {CaveRootName}.");
            return;
        }

        Sprite[][] spearFrames = SliceSheet(SpearSheet, "ElfSpear", 8f / 189f);
        Sprite[][] bladeFrames = SliceSheet(BladeSheet, "ElfBlade", 6f / 189f);
        Sprite[][] pinkFrames = SliceSheet(PinkSheet, "ElfPink", 7f / 189f);
        Sprite[][] paladinFrames = SliceSheet(PaladinSheet, "ElfPaladin", 7f / 189f);
        Sprite[][] crimsonFrames = SliceSheet(CrimsonSheet, "ElfCrimsonKnight", 5f / 189f);
        Sprite[][] redCapeFrames = SliceSheet(RedCapeSheet, "ElfRedCape", 8f / 189f);
        Sprite[][] nightElfFrames = SliceSheet(NightElfSheet, "ElfNight", 8f / 189f);
        if (spearFrames == null || bladeFrames == null || pinkFrames == null || paladinFrames == null || crimsonFrames == null || redCapeFrames == null || nightElfFrames == null ||
            spearFrames[0][0] == null || bladeFrames[0][0] == null || pinkFrames[0][0] == null || paladinFrames[0][0] == null || crimsonFrames[0][0] == null || redCapeFrames[0][0] == null || nightElfFrames[0][0] == null)
        {
            if (!silent) Debug.LogError("[SetupElfCityMoreNPCs] Failed to slice one or more sheets.");
            return;
        }

        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        CreateResident(
            caveRoot.transform, caveMap, player, hud, spriteMat,
            "ElfCity_Spear_NPC", "[E] Thương binh Elf", spearFrames,
            new[]
            {
                new Vector2(26.2f, 17.8f),
                new Vector2(29.8f, 17.8f),
                new Vector2(29.8f, 19.2f),
                new Vector2(26.2f, 19.2f)
            },
            0.85f, 8.5f, 0.43f,
            new[]
            {
                "Thương binh Elf: Ta canh giữ cánh tây Điện chính Thánh Đô, đối xứng với Tiên nữ ở phía đông.",
                "Thương binh Elf: Mũi thương đính tinh thể này tự sáng lên mỗi khi có ma vật lại gần cổng hang!",
                "Thương binh Elf: Khách quý đến gặp Lãnh đạo cứ đi thẳng lên bậc thềm chính giữa nhé."
            });

        CreateResident(
            caveRoot.transform, caveMap, player, hud, spriteMat,
            "ElfCity_Blade_NPC", "[E] Chiến sĩ Elf", bladeFrames,
            new[]
            {
                new Vector2(28.0f, 50.0f),
                new Vector2(33.0f, 50.0f),
                new Vector2(33.0f, 54.8f),
                new Vector2(28.0f, 54.8f)
            },
            0.88f, 9f, 0.43f,
            new[]
            {
                "Chiến sĩ Elf: Khu lò rèn và doanh trại phía nam lúc nào cũng rộn ràng tiếng búa.",
                "Chiến sĩ Elf: Bọn ta luân phiên tập luyện quanh đây để bảo vệ sự bình yên cho toàn thành phố Elf.",
                "Chiến sĩ Elf: Có chuyện cần giúp thì cứ tìm Lãnh đạo hoặc Kiếm sĩ Trọng kiếm ở đại lộ trung tâm."
            });

        CreateResident(
            caveRoot.transform, caveMap, player, hud, spriteMat,
            "ElfCity_Pink_NPC", "[E] Trinh sát Tiên bóng tối", pinkFrames,
            new[]
            {
                new Vector2(47.5f, 28.0f),
                new Vector2(50.8f, 28.0f),
                new Vector2(50.8f, 30.0f),
                new Vector2(47.5f, 30.0f)
            },
            0.94f, 9.5f, 0.42f,
            new[]
            {
                "Trinh sát Tiên bóng tối: Rừng cây Tinh Thể Nguyệt Quang phía đông yên tĩnh mà đẹp mê hồn phải không?",
                "Trinh sát Tiên bóng tối: Ta thường đi dạo kiểm tra kết giới quanh Bia Cổ Ngữ cùng Pháp sư Hang động.",
                "Trinh sát Tiên bóng tối: Đừng đụng vào ấn chú trên bia đá nếu chưa hiểu rõ ma lực của nó nhé!"
            });

        CreateResident(
            caveRoot.transform, caveMap, player, hud, spriteMat,
            "ElfCity_Paladin_NPC", "[E] Hiệp sĩ Elf", paladinFrames,
            new[]
            {
                new Vector2(20.8f, 30.0f),
                new Vector2(25.2f, 30.0f),
                new Vector2(25.2f, 34.0f),
                new Vector2(20.8f, 34.0f)
            },
            0.84f, 8.5f, 0.43f,
            new[]
            {
                "Hiệp sĩ Elf: Đại lộ tây này dẫn thẳng từ cổng hang và khu chợ thuốc vào quảng trường Đài phun nước Pha lê.",
                "Hiệp sĩ Elf: Ta tuần tra giữ trật tự cho các lữ khách mới bước chân vào Thành phố Ngầm.",
                "Hiệp sĩ Elf: Nếu cần mua thuốc tăng EXP, hãy ghé quầy thương nhân Elf ngay phía tây sau lưng ta."
            });

        CreateResident(
            caveRoot.transform, caveMap, player, hud, spriteMat,
            "ElfCity_CrimsonKnight_NPC", "[E] Kỵ sĩ Huyết Kiếm", crimsonFrames,
            new[]
            {
                new Vector2(29.8f, 22.8f),
                new Vector2(34.2f, 22.8f),
                new Vector2(34.2f, 25.2f),
                new Vector2(29.8f, 25.2f)
            },
            0.82f, 8.5f, 0.45f,
            new[]
            {
                "Kỵ sĩ Huyết Kiếm: Đại lộ bắc dẫn thẳng từ quảng trường Đài phun nước lên Điện chính Thánh Đô.",
                "Kỵ sĩ Huyết Kiếm: Bất cứ ai có ý đồ xấu với thành phố Elf đều phải bước qua thanh cự kiếm này trước đã!",
                "Kỵ sĩ Huyết Kiếm: Đừng ngại chào hỏi cư dân quanh đây — mọi người đều rất thân thiện với lữ khách."
            });

        CreateResident(
            caveRoot.transform, caveMap, player, hud, spriteMat,
            "ElfCity_RedCape_NPC", "[E] Kiếm sĩ Áo choàng Đỏ", redCapeFrames,
            new[]
            {
                new Vector2(38.0f, 29.8f),
                new Vector2(41.8f, 29.8f),
                new Vector2(41.8f, 34.2f),
                new Vector2(38.0f, 34.2f)
            },
            0.88f, 9f, 0.43f,
            new[]
            {
                "Kiếm sĩ Áo choàng Đỏ: Con đường phía đông này dẫn tới thánh địa Bia Cổ Ngữ giữa rừng cây Nguyệt Quang.",
                "Kiếm sĩ Áo choàng Đỏ: Phía sau là Đài phun nước Pha lê — nơi mát lành nhất của cả thành phố ngầm!"
            });

        CreateResident(
            caveRoot.transform, caveMap, player, hud, spriteMat,
            "ElfCity_NightElf_NPC", "[E] Chiến binh Tiên Đêm", nightElfFrames,
            new[]
            {
                new Vector2(13.2f, 34.6f),
                new Vector2(17.5f, 34.6f),
                new Vector2(17.5f, 36.2f),
                new Vector2(13.2f, 36.2f)
            },
            0.84f, 8.5f, 0.43f,
            new[]
            {
                "Chiến binh Tiên Đêm: Cả tộc Tiên bóng tối và tộc Elf đều chung sống hòa thuận dưới mái vòm pha lê này.",
                "Chiến binh Tiên Đêm: Đi dạo khu chợ phía tây nhớ ghé xem hàng hóa và thuốc tăng EXP nhé!"
            });

        // Second Spear sentinel guarding the West Gatehouse Entrance (same sprite sheet as ElfCity_Spear_NPC)
        CreateResident(
            caveRoot.transform, caveMap, player, hud, spriteMat,
            "ElfCity_SpearGate_NPC", "[E] Lính gác Cổng Tây", spearFrames,
            new[]
            {
                new Vector2(9.5f, 30.4f),
                new Vector2(11.2f, 30.4f),
                new Vector2(11.2f, 33.6f),
                new Vector2(9.5f, 33.6f)
            },
            0.84f, 8.5f, 0.43f,
            new[]
            {
                "Lính gác Cổng Tây: Chào mừng đến Thành phố Ngầm của tộc Elf! Cứ đi thẳng vào trong để ngắm Đài phun nước trung tâm.",
                "Lính gác Cổng Tây: Ta trực canh ngay cửa hang nối ra khu rừng Fantasia."
            });

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log($"[SetupElfCityMoreNPCs] Added Spear, Blade, and Pink Elf residents inside {CaveRootName}.");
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
            wp.GetArrayElementAtIndex(i).vector2Value = caveMap.GridToLocal(gridRoute[i].x, gridRoute[i].y);

        so.FindProperty("moveSpeed").floatValue = moveSpeed;
        so.FindProperty("frameRate").floatValue = fps;
        so.FindProperty("pauseMin").floatValue = 1.0f;
        so.FindProperty("pauseMax").floatValue = 2.4f;
        so.FindProperty("interactRadius").floatValue = 1.15f;
        so.FindProperty("promptLabel").stringValue = prompt;

        SerializedProperty lines = so.FindProperty("dialogueLines");
        lines.arraySize = dialogue.Length;
        for (int i = 0; i < dialogue.Length; i++)
            lines.GetArrayElementAtIndex(i).stringValue = dialogue[i];

        so.ApplyModifiedPropertiesWithoutUndo();
        patrol.UpdateDepthSort();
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
