using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Slices Assets/Sprites/FantasiaVanXuan/VanXuanGuardSheet.png (8x4: SE, SW, NE, NW)
/// and places 6 patrolling Ancient Vietnamese Guards ("Lính gác Vạn Xuân") across
/// wide unobstructed brick plazas and avenues of FantasiaVanXuanRoot.
/// </summary>
public static class SetupVanXuanGuards
{
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string SheetPath = "Assets/Sprites/FantasiaVanXuan/VanXuanGuardSheet.png";
    private const string RootName = "FantasiaVanXuanRoot";

    [MenuItem("Tools/Setup Van Xuan Guards")]
    public static void MenuRunSetup() => RunSetup(forceOpenScene: false);

    public static void RunBatch() => RunSetup(forceOpenScene: true);

    private static void RunSetup(bool forceOpenScene)
    {
        if (!File.Exists(SheetPath))
        {
            Debug.LogError($"[SetupVanXuanGuards] Missing sheet: {SheetPath}");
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
            Debug.LogError("[SetupVanXuanGuards] Failed to slice VanXuanGuardSheet.png.");
            return;
        }

        GameObject vxRoot = FindRoot(RootName);
        if (vxRoot == null)
        {
            Debug.LogError($"[SetupVanXuanGuards] Missing {RootName} in scene.");
            return;
        }
        FantasiaVanXuanMap25D vxMap = vxRoot.GetComponent<FantasiaVanXuanMap25D>();
        if (vxMap == null)
        {
            Debug.LogError($"[SetupVanXuanGuards] Missing FantasiaVanXuanMap25D on {RootName}.");
            return;
        }

        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        // Remove any previous VanXuanGuard_* before creating fresh ones
        List<GameObject> toRemove = new List<GameObject>();
        for (int i = 0; i < vxRoot.transform.childCount; i++)
        {
            Transform ch = vxRoot.transform.GetChild(i);
            if (ch.name.StartsWith("VanXuanGuard_")) toRemove.Add(ch.gameObject);
        }
        foreach (GameObject old in toRemove) Object.DestroyImmediate(old);

        var specs = new (string name, string label, Vector2 wpA, Vector2 wpB, string[] lines)[]
        {
            (
                "VanXuanGuard_1", "[E] Lính gác Vạn Xuân (Đông Bắc)",
                new Vector2(51.8f, 16.5f), new Vector2(51.8f, 19.5f),
                new[]
                {
                    "Lính gác Vạn Xuân: Chào lữ khách! Chúc mừng năm mới an khang thịnh vượng tại Vạn Xuân Thành!",
                    "Lính gác Vạn Xuân: Đi thẳng qua Hồ Xuân Thủy phía trước là đến quảng trường Hội Hoa Xuân và Chợ Tết Cổ."
                }
            ),
            (
                "VanXuanGuard_2", "[E] Lính gác Vạn Xuân (Đông Bắc)",
                new Vector2(56.2f, 16.5f), new Vector2(56.2f, 19.5f),
                new[]
                {
                    "Lính gác Vạn Xuân: Thành phố chúng ta quanh năm rực rỡ sắc Đào, Quất, Mai — không bao giờ tắt hương Tết!",
                    "Lính gác Vạn Xuân: Nếu muốn về lại Rừng Fantasia, cứ đi qua Cổng Tam Quan Đông Bắc phía sau lưng ta."
                }
            ),
            (
                "VanXuanGuard_3", "[E] Lính gác Hồ Xuân Thủy",
                new Vector2(52.5f, 42.5f), new Vector2(55.5f, 42.5f),
                new[]
                {
                    "Lính gác Hồ Xuân Thủy: Đứng trên cầu son ngắm Đình Giữa Hồ mùa hoa nở là đẹp nhất cả xứ này đấy!",
                    "Lính gác Hồ Xuân Thủy: Ngay phía trước là quảng trường Hội Hoa Xuân rực rỡ Đào, Quất, Mai và sạp chợ Tết."
                }
            ),
            (
                "VanXuanGuard_4", "[E] Cận vệ Đại Đình",
                new Vector2(23.0f, 51.6f), new Vector2(23.0f, 56.4f),
                new[]
                {
                    "Cận vệ Đại Đình: Nơi đây là Hoàng Thành Vạn Xuân — giữ gìn trật tự trước thềm Đại Đình linh thiêng.",
                    "Cận vệ Đại Đình: Hướng mặt về quảng trường Đông Nam, ba nhịp cầu son dẫn thẳng vào đại lộ Hội Hoa Xuân."
                }
            ),
            (
                "VanXuanGuard_5", "[E] Lính tuần Phố Đông",
                new Vector2(82.0f, 35.0f), new Vector2(82.0f, 42.0f),
                new[]
                {
                    "Lính tuần Phố Đông: Phố Đông ngợp sắc Mai Vàng phương Nam và chậu Quất Tết trĩu quả.",
                    "Lính tuần Phố Đông: Mọi ngôi nhà đều quay mặt thẳng ra đại lộ đèn lồng rực rỡ!"
                }
            ),
            (
                "VanXuanGuard_6", "[E] Lính tuần Phố Nam",
                new Vector2(50.0f, 84.0f), new Vector2(58.0f, 84.0f),
                new[]
                {
                    "Lính tuần Phố Nam: Phố Nam nổi tiếng với lò rèn cổ và dãy nhà ngói rêu phong ven đại lộ.",
                    "Lính tuần Phố Nam: Đi về phía Đông Bắc sẽ gặp quảng trường Hội Hoa Xuân và Hồ Xuân Thủy."
                }
            ),
        };

        foreach (var sp in specs)
        {
            Vector2 pA = vxMap.GridToLocal(sp.wpA.x, sp.wpA.y);
            Vector2 pB = vxMap.GridToLocal(sp.wpB.x, sp.wpB.y);

            GameObject go = new GameObject(sp.name);
            go.transform.SetParent(vxRoot.transform, false);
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
        Debug.Log($"[SetupVanXuanGuards] Placed {specs.Length} patrolling guards in {RootName} and saved SampleScene.unity.");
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
                    name = $"VanXuanGuard_{dirNames[r]}_{f}",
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
                string target = $"VanXuanGuard_{dirNames[r]}_{f}";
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
