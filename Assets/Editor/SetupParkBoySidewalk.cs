using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Non-destructively slices Assets/Sprites/Park/ParkBoySidewalkSheet.png (8x4) and adds
/// ParkBoySidewalk_NPC walking along the front sidewalk promenade of ParkRoot.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupParkBoySidewalk
{
    private const string MarkerPath = "Library/SetupParkBoySidewalk_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string SheetPath = "Assets/Sprites/Park/ParkBoySidewalkSheet.png";
    private const string ParkRootName = "ParkRoot";
    private const string NpcObjName = "ParkBoySidewalk_NPC";

    static SetupParkBoySidewalk()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Park Sidewalk Boy")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    private static void RunSetup(bool silent)
    {
        if (!File.Exists(SheetPath))
        {
            if (!silent) Debug.LogError($"[SetupParkBoySidewalk] Missing sheet: {SheetPath}");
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
            if (!silent) Debug.LogError($"[SetupParkBoySidewalk] Missing {ParkRootName} in scene.");
            return;
        }

        ModularCityMap25D parkMap = parkRoot.GetComponent<ModularCityMap25D>();
        if (parkMap == null)
        {
            if (!silent) Debug.LogError($"[SetupParkBoySidewalk] Missing ModularCityMap25D on {ParkRootName}.");
            return;
        }

        Sprite[][] frames = SliceSheet();
        if (frames == null || frames[0][0] == null)
        {
            if (!silent) Debug.LogError("[SetupParkBoySidewalk] Failed to slice ParkBoySidewalkSheet.png.");
            return;
        }

        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        Transform old = parkRoot.transform.Find(NpcObjName);
        if (old != null) Object.DestroyImmediate(old.gameObject);

        Vector2[] gridRoute =
        {
            new Vector2(2.2f, 9.1f),
            new Vector2(7.0f, 9.1f),
            new Vector2(12.5f, 9.1f),
            new Vector2(18.5f, 9.1f),
            new Vector2(18.5f, 9.6f),
            new Vector2(12.5f, 9.6f),
            new Vector2(7.0f, 9.6f),
            new Vector2(2.2f, 9.6f)
        };

        GameObject go = new GameObject(NpcObjName);
        go.transform.SetParent(parkRoot.transform, false);
        Vector2 startLocal = parkMap.GridToLocal(gridRoute[0].x, gridRoute[0].y);
        go.transform.localPosition = new Vector3(startLocal.x, startLocal.y, 0f);
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one * 0.56f;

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

        so.FindProperty("moveSpeed").floatValue = 1.02f;
        so.FindProperty("frameRate").floatValue = 9.5f;
        so.FindProperty("interactRadius").floatValue = 1.0f;
        so.FindProperty("promptLabel").stringValue = "[E] Chàng trai dạo phố";

        SerializedProperty lines = so.FindProperty("dialogueLines");
        lines.arraySize = 3;
        lines.GetArrayElementAtIndex(0).stringValue = "Chàng trai dạo phố: Ê! Hôm nay vỉa hè công viên mát rượi luôn, đi bộ sảng khoái thật!";
        lines.GetArrayElementAtIndex(1).stringValue = "Chàng trai dạo phố: Mình vừa tập thể dục buổi chiều xong, giờ đi dạo hóng gió chút.";
        lines.GetArrayElementAtIndex(2).stringValue = "Chàng trai dạo phố: Bên kia đường có quán trà sữa với ghế đá nghỉ chân thoải mái lắm đó!";

        so.ApplyModifiedPropertiesWithoutUndo();
        patrol.UpdateDepthSort();

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log($"[SetupParkBoySidewalk] Placed patrolling {NpcObjName} along {ParkRootName} sidewalk.");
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
        float[] rowPivotY = { 6f / 189f, 5f / 189f, 5f / 189f, 7f / 189f };
        string[] dirNames = { "SE", "SW", "NE", "NW" };

        List<SpriteRect> rects = new List<SpriteRect>(32);
        for (int r = 0; r < 4; r++)
        {
            for (int f = 0; f < 8; f++)
            {
                rects.Add(new SpriteRect
                {
                    name = $"ParkBoySidewalk_{dirNames[r]}_{f}",
                    rect = new Rect(f * cellW, rowRectY[r], cellW, cellH),
                    alignment = SpriteAlignment.Custom,
                    pivot = new Vector2(0.5f, rowPivotY[r])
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
                byName.TryGetValue($"ParkBoySidewalk_{dirNames[r]}_{f}", out result[r][f]);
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
