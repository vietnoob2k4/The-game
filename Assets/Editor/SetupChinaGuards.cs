using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Slices Assets/Sprites/FantasiaChina/ChinaGuardSheet.png (8x4: SE, SW, NE, NW)
/// and places 6 patrolling Ancient Chinese Imperial Guards ("Lính gác Trung Nguyên")
/// across wide unobstructed marble avenues of FantasiaChinaRoot.
/// </summary>
public static class SetupChinaGuards
{
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string SheetPath = "Assets/Sprites/FantasiaChina/ChinaGuardSheet.png";
    private const string RootName = "FantasiaChinaRoot";

    [MenuItem("Tools/Setup China Guards")]
    public static void MenuRunSetup() => RunSetup(forceOpenScene: false);

    public static void RunBatch() => RunSetup(forceOpenScene: true);

    private static void RunSetup(bool forceOpenScene)
    {
        if (!File.Exists(SheetPath))
        {
            Debug.LogError($"[SetupChinaGuards] Missing sheet: {SheetPath}");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (forceOpenScene || activeScene.path != TargetScenePath)
        {
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        Sprite[][] frames = SliceSheet();
        if (frames == null || frames[0][0] == null)
        {
            Debug.LogError("[SetupChinaGuards] Failed to slice ChinaGuardSheet.png.");
            return;
        }

        GameObject cRoot = FindRoot(RootName);
        if (cRoot == null)
        {
            Debug.LogError($"[SetupChinaGuards] Missing {RootName} in scene.");
            return;
        }
        FantasiaChinaMap25D cMap = cRoot.GetComponent<FantasiaChinaMap25D>();
        if (cMap == null)
        {
            Debug.LogError($"[SetupChinaGuards] Missing FantasiaChinaMap25D on {RootName}.");
            return;
        }

        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        List<GameObject> toRemove = new List<GameObject>();
        for (int i = 0; i < cRoot.transform.childCount; i++)
        {
            Transform ch = cRoot.transform.GetChild(i);
            if (ch.name.StartsWith("ChinaGuard_")) toRemove.Add(ch.gameObject);
        }
        foreach (GameObject old in toRemove) Object.DestroyImmediate(old);

        // Verified wide marble avenues clear of lanterns (gx=36/44), TP pillar (37.6,67.5), canals (y=55..58, 24..27), gate (40,72) & palace (40,13.5)
        var specs = new (string name, string label, Vector2 wpA, Vector2 wpB, string[] lines)[]
        {
            (
                "ChinaGuard_1", "[E] Lính gác Cổng Thành",
                new Vector2(38.0f, 64.5f), new Vector2(38.0f, 60.5f),
                new[]
                {
                    "Lính gác Cổng Thành: Chào đón lữ khách đến với Trung Nguyên Cổ Đại! Xin giữ gìn trật tự nơi thành môn.",
                    "Lính gác Cổng Thành: Qua cầu đá son phía trước là Đại điện Hoàng cung và hai khu vườn Tứ hợp viện."
                }
            ),
            (
                "ChinaGuard_2", "[E] Lính gác Cổng Thành",
                new Vector2(42.0f, 64.5f), new Vector2(42.0f, 60.5f),
                new[]
                {
                    "Lính gác Cổng Thành: Đường sau lưng thông về Bãi Biển Thiên Đường; ngọc bích và ngân hạnh nơi đây quanh năm rực rỡ.",
                    "Lính gác Cổng Thành: Mùa thu lá ngân hạnh vàng phủ kín cả bậc thềm hoàng cung, rất đáng chiêm ngưỡng."
                }
            ),
            (
                "ChinaGuard_3", "[E] Cấm vệ Hoàng Cung",
                new Vector2(38.0f, 20.5f), new Vector2(38.0f, 22.8f),
                new[]
                {
                    "Cấm vệ Hoàng Cung: Phía trước là Đại Điện Hoàng Thành mái ngói lưu ly vàng — nơi trọng yếu cấm tự ý xâm nhập.",
                    "Cấm vệ Hoàng Cung: Quân cấm vệ ngày đêm canh gác hai bên cầu đá bắc qua hào sen."
                }
            ),
            (
                "ChinaGuard_4", "[E] Cấm vệ Hoàng Cung",
                new Vector2(42.0f, 20.5f), new Vector2(42.0f, 22.8f),
                new[]
                {
                    "Cấm vệ Hoàng Cung: Đứng từ đây nhìn xuống trục đường đèn lồng đỏ dài thẳng tắp đến tận cổng Bài Phường!",
                    "Cấm vệ Hoàng Cung: Khách phương xa cứ tự nhiên thưởng ngoạn cảnh sắc Trung Nguyên."
                }
            ),
            (
                "ChinaGuard_5", "[E] Lính tuần Phố Tây",
                new Vector2(31.0f, 42.0f), new Vector2(24.0f, 42.0f),
                new[]
                {
                    "Lính tuần Phố Tây: Dãy Tứ hợp viện phía tây yên tĩnh và có rừng trúc ngọc bích bao bọc.",
                    "Lính tuần Phố Tây: Đi thẳng về hướng đông sẽ gặp quảng trường trung tâm và Phố Đông."
                }
            ),
            (
                "ChinaGuard_6", "[E] Lính tuần Phố Đông",
                new Vector2(49.0f, 42.0f), new Vector2(56.0f, 42.0f),
                new[]
                {
                    "Lính tuần Phố Đông: Phía đông trồng nhiều ngân hạnh vàng và mai đỏ, đi dạo rất mát mẻ.",
                    "Lính tuần Phố Đông: Chúc ngươi có chuyến du ngoạn bình an tại Trung Nguyên Cổ Đại!"
                }
            ),
        };

        foreach (var sp in specs)
        {
            Vector2 pA = cMap.GridToLocal(sp.wpA.x, sp.wpA.y);
            Vector2 pB = cMap.GridToLocal(sp.wpB.x, sp.wpB.y);

            GameObject go = new GameObject(sp.name);
            go.transform.SetParent(cRoot.transform, false);
            go.transform.localPosition = new Vector3(pA.x, pA.y, 0f);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one * 0.48f;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = frames[1][0]; // SW facing
            if (spriteMat != null) sr.sharedMaterial = spriteMat;

            GymPatrolNPC25D npc = go.AddComponent<GymPatrolNPC25D>();
            SerializedObject nSo = new SerializedObject(npc);
            nSo.FindProperty("spriteRenderer").objectReferenceValue = sr;
            if (player != null) nSo.FindProperty("playerTransform").objectReferenceValue = player.transform;
            if (hud != null) nSo.FindProperty("hud").objectReferenceValue = hud;

            AssignArray(nSo.FindProperty("walkSE"), frames[0]);
            AssignArray(nSo.FindProperty("walkSW"), frames[1]);
            AssignArray(nSo.FindProperty("walkNE"), frames[2]);
            AssignArray(nSo.FindProperty("walkNW"), frames[3]);

            SerializedProperty wpProp = nSo.FindProperty("waypointsLocal");
            wpProp.arraySize = 2;
            wpProp.GetArrayElementAtIndex(0).vector2Value = pA;
            wpProp.GetArrayElementAtIndex(1).vector2Value = pB;

            nSo.FindProperty("moveSpeed").floatValue = 1.05f;
            nSo.FindProperty("frameRate").floatValue = 9f;
            nSo.FindProperty("pauseMin").floatValue = 1.4f;
            nSo.FindProperty("pauseMax").floatValue = 2.8f;
            nSo.FindProperty("portraitSprite").objectReferenceValue = frames[1][0];
            nSo.FindProperty("interactRadius").floatValue = 1.15f;
            nSo.FindProperty("promptLabel").stringValue = sp.label;

            SerializedProperty linesProp = nSo.FindProperty("dialogueLines");
            linesProp.arraySize = sp.lines.Length;
            for (int i = 0; i < sp.lines.Length; i++)
                linesProp.GetArrayElementAtIndex(i).stringValue = sp.lines[i];

            nSo.ApplyModifiedPropertiesWithoutUndo();
            npc.UpdateDepthSort();
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);
        Debug.Log($"[SetupChinaGuards] Placed {specs.Length} patrolling guards in {RootName} and saved SampleScene.unity.");
    }

    private static Sprite[][] SliceSheet()
    {
        TextureImporter imp = AssetImporter.GetAtPath(SheetPath) as TextureImporter;
        if (imp == null) return null;

        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Multiple;
        imp.spritePixelsToUnits = 120f;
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
        float pivotY = 10f / 189f;
        string[] dirNames = { "SE", "SW", "NE", "NW" };

        List<SpriteRect> rects = new List<SpriteRect>(32);
        for (int r = 0; r < 4; r++)
        {
            for (int f = 0; f < 8; f++)
            {
                rects.Add(new SpriteRect
                {
                    name = $"ChinaGuard_{dirNames[r]}_{f}",
                    rect = new Rect(f * cellW, rowRectY[r], cellW, cellH),
                    alignment = SpriteAlignment.Custom,
                    pivot = new Vector2(0.5f, pivotY)
                });
            }
        }

        provider.SetSpriteRects(rects.ToArray());
        provider.Apply();
        imp.SaveAndReimport();

        List<Sprite> all = AssetDatabase.LoadAllAssetsAtPath(SheetPath).OfType<Sprite>().ToList();
        Sprite[][] result = new Sprite[4][];
        for (int r = 0; r < 4; r++)
        {
            result[r] = new Sprite[8];
            for (int f = 0; f < 8; f++)
            {
                string target = $"ChinaGuard_{dirNames[r]}_{f}";
                result[r][f] = all.FirstOrDefault(s => s.name == target);
            }
        }
        return result;
    }

    private static void AssignArray(SerializedProperty prop, Sprite[] sprites)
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
