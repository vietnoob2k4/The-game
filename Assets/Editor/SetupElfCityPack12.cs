using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Non-destructively slices all 12 new Elf City 8x4 walk sheets (SE=Right, SW=Left, NE/NW=Back,
/// with left/right orientation fixed across all 5 inverted source sheets: WhiteTwin, GoldKnight,
/// OliveKnight, RedMask, MagentaGold), imports their crisp full-res front-facing portraits for
/// the full-width overlapping NPCDrawer25D, and places all 12 patrolling NPCs on distinct,
/// verified obstacle-free promenades across the 64x64 Elf City (FantasiaCaveRoot).
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupElfCityPack12
{
    private const string MarkerPath = "Library/SetupElfCityPack12_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string CaveRootName = "FantasiaCaveRoot";
    private const string ElfDir = "Assets/Sprites/FantasiaCave/ElfCity";
    private const string PortraitDir = "Assets/Sprites/FantasiaCave/ElfCity/Portraits";

    private struct ElfSpec
    {
        public string key;
        public string objName;
        public string prompt;
        public float scale;
        public float speed;
        public float fps;
        public Vector2[] route;
        public string[] lines;
    }

    static SetupElfCityPack12()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Elf City Pack (12 New Elves)")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    private static void RunSetup(bool silent)
    {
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
            if (!silent) Debug.LogError($"[SetupElfCityPack12] Missing {CaveRootName} in scene.");
            return;
        }

        FantasiaCaveMap25D caveMap = caveRoot.GetComponent<FantasiaCaveMap25D>();
        if (caveMap == null)
        {
            if (!silent) Debug.LogError($"[SetupElfCityPack12] Missing FantasiaCaveMap25D on {CaveRootName}.");
            return;
        }

        ElfSpec[] specs =
        {
            new ElfSpec {
                key = "01_SteelBlonde", objName = "ElfPack_SteelBlonde_NPC", prompt = "[E] Đấu sĩ Giáp Thép",
                scale = 0.43f, speed = 0.86f, fps = 9f,
                route = new[] { new Vector2(21.0f, 14.0f), new Vector2(23.6f, 14.0f), new Vector2(23.6f, 15.2f), new Vector2(21.0f, 15.2f) },
                lines = new[] {
                    "Đấu sĩ Giáp Thép: Chào bạn! Cánh tây Bắc Điện này thoáng đãng lắm, nhìn thấy cả hồ pha lê luôn.",
                    "Đấu sĩ Giáp Thép: Đôi găng tay sắt xanh này giúp mình dọn sạch mọi quái vật bén mảng gần cổng hang."
                }
            },
            new ElfSpec {
                key = "02_MintCape", objName = "ElfPack_MintCape_NPC", prompt = "[E] Kỵ sĩ Áo choàng Bạc",
                scale = 0.44f, speed = 0.84f, fps = 8.5f,
                route = new[] { new Vector2(40.4f, 14.0f), new Vector2(43.0f, 14.0f), new Vector2(43.0f, 15.2f), new Vector2(40.4f, 15.2f) },
                lines = new[] {
                    "Kỵ sĩ Áo choàng Bạc: Ta phụ trách cánh đông Bắc Điện, bảo vệ kho vật tư của trưởng làng Delva.",
                    "Kỵ sĩ Áo choàng Bạc: Gió mát từ hồ ngầm đông bắc thổi qua nghe rất dễ chịu phải không?"
                }
            },
            new ElfSpec {
                key = "03_SunEmpress", objName = "ElfPack_SunEmpress_NPC", prompt = "[E] Nữ hoàng Thái Dương",
                scale = 0.45f, speed = 0.78f, fps = 8.5f,
                route = new[] { new Vector2(29.5f, 15.8f), new Vector2(34.5f, 15.8f), new Vector2(34.5f, 16.8f), new Vector2(29.5f, 16.8f) },
                lines = new[] {
                    "Nữ hoàng Thái Dương: Trước mặt ngươi là Điện chính Thánh Đô — trái tim quyền uy của tộc Elf dưới lòng đất.",
                    "Nữ hoàng Thái Dương: Vương miện mặt trời này soi sáng cho những nhánh cây Nguyệt Quang quanh năm."
                }
            },
            new ElfSpec {
                key = "04_MintGold", objName = "ElfPack_MintGold_NPC", prompt = "[E] Cận vệ Tóc Xanh",
                scale = 0.43f, speed = 0.86f, fps = 9f,
                route = new[] { new Vector2(47.5f, 34.4f), new Vector2(50.8f, 34.4f), new Vector2(50.8f, 36.2f), new Vector2(47.5f, 36.2f) },
                lines = new[] {
                    "Cận vệ Tóc Xanh: Khu phía nam của thánh địa Bia Cổ Ngữ yên tĩnh và an toàn lắm.",
                    "Cận vệ Tóc Xanh: Ma lực tỏa ra từ bia đá giúp cả thành phố Elf luôn rực sáng."
                }
            },
            new ElfSpec {
                key = "05_WhiteTwin", objName = "ElfPack_WhiteTwin_NPC", prompt = "[E] Song Kiếm Tóc Bạc",
                scale = 0.43f, speed = 0.90f, fps = 9f,
                route = new[] { new Vector2(14.2f, 23.8f), new Vector2(18.8f, 23.8f), new Vector2(18.8f, 24.8f), new Vector2(14.2f, 24.8f) },
                lines = new[] {
                    "Song Kiếm Tóc Bạc: Khu chợ phía tây bắc tấp nập nhất thành phố đấy, ghé quầy thuốc EXP ngay bên cạnh nhé!",
                    "Song Kiếm Tóc Bạc: Nếu muốn tìm hiểu về cây Tinh Thể Nguyệt Quang, cứ đi dạo quanh bốn góc hồ nước."
                }
            },
            new ElfSpec {
                key = "06_GoldKnight", objName = "ElfPack_GoldKnight_NPC", prompt = "[E] Hiệp sĩ Giáp Vàng",
                scale = 0.44f, speed = 0.84f, fps = 8.5f,
                route = new[] { new Vector2(29.8f, 20.6f), new Vector2(34.2f, 20.6f), new Vector2(34.2f, 21.8f), new Vector2(29.8f, 21.8f) },
                lines = new[] {
                    "Hiệp sĩ Giáp Vàng: Bộ giáp hoàng kim này là biểu tượng của đội hộ vệ trước bậc thềm của Delva.",
                    "Hiệp sĩ Giáp Vàng: Đi thẳng về phía nam là tới quảng trường Đài phun nước Pha lê tuyệt đẹp!"
                }
            },
            new ElfSpec {
                key = "07_OliveKnight", objName = "ElfPack_OliveKnight_NPC", prompt = "[E] Kiếm sĩ Lá Rừng",
                scale = 0.43f, speed = 0.86f, fps = 9f,
                route = new[] { new Vector2(21.6f, 25.0f), new Vector2(23.6f, 25.0f), new Vector2(23.6f, 28.8f), new Vector2(21.6f, 28.8f) },
                lines = new[] {
                    "Kiếm sĩ Lá Rừng: Đường vòng tây bắc này kết nối thẳng chợ thuốc lên khu vực Bắc Điện.",
                    "Kiếm sĩ Lá Rừng: Giữa lòng đất nhưng chúng mình vẫn giữ nét trang phục xanh lá truyền thống của tộc Elf rừng."
                }
            },
            new ElfSpec {
                key = "08_RedMask", objName = "ElfPack_RedMask_NPC", prompt = "[E] Vệ sĩ Mặt nạ Đỏ",
                scale = 0.44f, speed = 0.88f, fps = 9f,
                route = new[] { new Vector2(40.4f, 25.0f), new Vector2(42.4f, 25.0f), new Vector2(42.4f, 28.8f), new Vector2(40.4f, 28.8f) },
                lines = new[] {
                    "Vệ sĩ Mặt nạ Đỏ: Đừng lo lắng vì chiếc mặt nạ này — ta chỉ giữ kín danh tính khi làm nhiệm vụ tuần tra.",
                    "Vệ sĩ Mặt nạ Đỏ: Phía đông quảng trường là con đường rợp bóng đèn pha lê dẫn tới Bia Cổ Ngữ."
                }
            },
            new ElfSpec {
                key = "09_MagentaGold", objName = "ElfPack_MagentaGold_NPC", prompt = "[E] Sát thủ Song Dao",
                scale = 0.43f, speed = 0.94f, fps = 9.5f,
                route = new[] { new Vector2(21.6f, 35.0f), new Vector2(23.6f, 35.0f), new Vector2(23.6f, 39.0f), new Vector2(21.6f, 39.0f) },
                lines = new[] {
                    "Sát thủ Song Dao: Nè, dạo quanh hành lang tây nam thấy mát ghê phải không?",
                    "Sát thủ Song Dao: Đôi dao ngắn này được mài sắc ngay tại lò rèn phía nam thành phố đấy!"
                }
            },
            new ElfSpec {
                key = "10_BlueWitch", objName = "ElfPack_BlueWitch_NPC", prompt = "[E] Phù thủy Tinh Lam",
                scale = 0.45f, speed = 0.78f, fps = 8.5f,
                route = new[] { new Vector2(40.4f, 35.0f), new Vector2(42.4f, 35.0f), new Vector2(42.4f, 39.0f), new Vector2(40.4f, 39.0f) },
                lines = new[] {
                    "Phù thủy Tinh Lam: Ta nghiên cứu phép phát quang giúp cây Tinh Thể Nguyệt Quang sống khỏe dưới lòng đất.",
                    "Phù thủy Tinh Lam: Chiếc mũ xanh này có gắn đá hấp thụ ma lực từ bốn hồ nước pha lê xung quanh."
                }
            },
            new ElfSpec {
                key = "11_BlackKnight", objName = "ElfPack_BlackKnight_NPC", prompt = "[E] Hắc Kỵ sĩ Elf",
                scale = 0.44f, speed = 0.86f, fps = 9f,
                route = new[] { new Vector2(24.6f, 42.6f), new Vector2(27.4f, 42.6f), new Vector2(27.4f, 45.2f), new Vector2(24.6f, 45.2f) },
                lines = new[] {
                    "Hắc Kỵ sĩ Elf: Ta gác cổng vào khu lò rèn phía nam để giữ trật tự cho thợ rèn làm việc.",
                    "Hắc Kỵ sĩ Elf: Vũ khí rèn từ đá hắc ngầm vừa nhẹ vừa bén lắm đấy!"
                }
            },
            new ElfSpec {
                key = "12_TanBrawler", objName = "ElfPack_TanBrawler_NPC", prompt = "[E] Võ sĩ Găng Sắt",
                scale = 0.44f, speed = 0.90f, fps = 9f,
                route = new[] { new Vector2(36.6f, 42.6f), new Vector2(40.2f, 42.6f), new Vector2(40.2f, 45.2f), new Vector2(36.6f, 45.2f) },
                lines = new[] {
                    "Võ sĩ Găng Sắt: Kiếm hay phép thuật đều hay, nhưng nắm đấm thép của ta mới là nhanh nhất!",
                    "Võ sĩ Găng Sắt: Doanh trại ngay phía nam đây luôn chào đón các chiến binh tới nghỉ ngơi."
                }
            }
        };

        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        int added = 0;
        foreach (ElfSpec sp in specs)
        {
            string sheetPath = $"{ElfDir}/ElfPack_{sp.key}Sheet.png";
            string portraitPath = $"{PortraitDir}/ElfPortrait_{sp.key}.png";
            if (!File.Exists(sheetPath)) continue;

            Sprite[][] frames = SliceSheet(sheetPath, $"ElfPack_{sp.key}", 8f / 189f);
            Sprite portrait = File.Exists(portraitPath) ? ConfigurePortrait(portraitPath) : null;
            if (frames == null || frames[0][0] == null) continue;

            Transform old = caveRoot.transform.Find(sp.objName);
            if (old != null) Object.DestroyImmediate(old.gameObject);

            GameObject go = new GameObject(sp.objName);
            go.transform.SetParent(caveRoot.transform, false);
            Vector2 startLocal = caveMap.GridToLocal(sp.route[0].x, sp.route[0].y);
            go.transform.localPosition = new Vector3(startLocal.x, startLocal.y, 0f);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one * sp.scale;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = frames[0][0];
            if (spriteMat != null) sr.sharedMaterial = spriteMat;

            GymPatrolNPC25D patrol = go.AddComponent<GymPatrolNPC25D>();
            SerializedObject so = new SerializedObject(patrol);
            so.FindProperty("spriteRenderer").objectReferenceValue = sr;
            if (player != null) so.FindProperty("playerTransform").objectReferenceValue = player.transform;
            if (hud != null) so.FindProperty("hud").objectReferenceValue = hud;
            if (portrait != null) so.FindProperty("portraitSprite").objectReferenceValue = portrait;

            AssignSpriteArray(so.FindProperty("walkSE"), frames[0]);
            AssignSpriteArray(so.FindProperty("walkSW"), frames[1]);
            AssignSpriteArray(so.FindProperty("walkNE"), frames[2]);
            AssignSpriteArray(so.FindProperty("walkNW"), frames[3]);

            SerializedProperty wp = so.FindProperty("waypointsLocal");
            wp.arraySize = sp.route.Length;
            for (int i = 0; i < sp.route.Length; i++)
                wp.GetArrayElementAtIndex(i).vector2Value = caveMap.GridToLocal(sp.route[i].x, sp.route[i].y);

            so.FindProperty("moveSpeed").floatValue = sp.speed;
            so.FindProperty("frameRate").floatValue = sp.fps;
            so.FindProperty("pauseMin").floatValue = 1.0f;
            so.FindProperty("pauseMax").floatValue = 2.4f;
            so.FindProperty("interactRadius").floatValue = 1.15f;
            so.FindProperty("promptLabel").stringValue = sp.prompt;

            SerializedProperty lines = so.FindProperty("dialogueLines");
            lines.arraySize = sp.lines.Length;
            for (int i = 0; i < sp.lines.Length; i++)
                lines.GetArrayElementAtIndex(i).stringValue = sp.lines[i];

            so.ApplyModifiedPropertiesWithoutUndo();
            patrol.UpdateDepthSort();
            added++;
        }

        if (added > 0)
        {
            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);
            Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
            File.WriteAllText(MarkerPath, "ok");
        }

        Debug.Log($"[SetupElfCityPack12] Added {added}/12 patrolling Elf City NPCs with fixed L/R directions and crisp front-facing portraits.");
    }

    private static Sprite ConfigurePortrait(string assetPath)
    {
        TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (imp == null) return null;
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = 120f;
        imp.alphaIsTransparency = true;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.mipmapEnabled = false;
        imp.filterMode = FilterMode.Bilinear;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private static Sprite[][] SliceSheet(string assetPath, string namePrefix, float pivotY)
    {
        TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (imp == null) return null;
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Multiple;
        imp.spritePixelsPerUnit = 120f;
        imp.alphaIsTransparency = true;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.mipmapEnabled = false;
        imp.filterMode = FilterMode.Bilinear;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.SaveAndReimport();

        SpriteDataProviderFactories factory = new SpriteDataProviderFactories();
        factory.Init();
        ISpriteEditorDataProvider provider = factory.GetSpriteEditorDataProviderFromObject(imp);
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
        imp.SaveAndReimport();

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
