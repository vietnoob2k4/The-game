using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Converts Yuna_NPC and RooftopFoxGirl_NPC on RooftopRoot from static NeighborNPC25D
/// to smooth 4-direction patrolling GymPatrolNPC25D characters while preserving their
/// Fantasia warning dialogues.
/// - YunaSheet.png: full 8-frame walk cycle per direction (zero clipping)
/// - RooftopFoxGirlSheet.png: uses strictly unclipped frames per row in an 8-step ping-pong cycle
///   (cols 3..7 on SE/SW/NW, cols 0..4 on NE) so the fox tail never clips.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupRooftopPatrol
{
    private const string MarkerPath = "Library/SetupRooftopPatrol_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string RooftopRootName = "RooftopRoot";
    private const string YunaSheetPath = "Assets/Sprites/YunaSheet.png";
    private const string FoxSheetPath = "Assets/Sprites/RooftopFoxGirlSheet.png";

    static SetupRooftopPatrol()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Make Yuna & Fox Girl Patrol on Rooftop")]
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

        GameObject rooftopRoot = FindRoot(RooftopRootName);
        if (rooftopRoot == null)
        {
            if (!silent) Debug.LogError($"[SetupRooftopPatrol] Missing {RooftopRootName} in scene.");
            return;
        }

        ModularCityMap25D rooftopMap = rooftopRoot.GetComponent<ModularCityMap25D>();
        if (rooftopMap == null)
        {
            if (!silent) Debug.LogError("[SetupRooftopPatrol] Missing ModularCityMap25D on RooftopRoot.");
            return;
        }

        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        float[] yunaPivots = { 6f / 189f, 5f / 189f, 5f / 189f, 5f / 189f };
        Sprite[][] yunaAll = SliceSheet(YunaSheetPath, "Yuna", yunaPivots);

        float[] foxPivots = { 2f / 189f, 2f / 189f, 4f / 189f, 4f / 189f };
        Sprite[][] foxRaw = SliceSheet(FoxSheetPath, "RooftopFoxGirl", foxPivots);

        if (yunaAll == null || foxRaw == null)
        {
            if (!silent) Debug.LogError("[SetupRooftopPatrol] Failed to slice Yuna or Fox Girl sheet.");
            return;
        }

        // Build unclipped 8-frame ping-pong walk cycle for Fox Girl
        Sprite[][] foxWalk =
        {
            PingPongFrom(foxRaw[0], new[] { 3, 4, 5, 6, 7, 6, 5, 4 }), // SE
            PingPongFrom(foxRaw[1], new[] { 3, 4, 5, 6, 7, 6, 5, 4 }), // SW
            PingPongFrom(foxRaw[2], new[] { 4, 3, 2, 1, 0, 1, 2, 3 }), // NE
            PingPongFrom(foxRaw[3], new[] { 3, 4, 5, 6, 7, 6, 5, 4 }), // NW
        };

        string[] yunaLines =
        {
            "Yuna: Này, nghe mình dặn chút nhé... Nếu có ai rủ cậu đến Fantasia thì nhớ thật cảnh giác!",
            "Yuna: Bên đó không yên bình như lời kể đâu — rừng rậm có sói hoang, quái vật, thậm chí cả Vua Sói và hang động nguy hiểm.",
            "Yuna: Nếu cậu vẫn nhận lời đến Fantasia, hãy chuẩn bị vũ khí, lương thực và tìm đồng đội đáng tin cậy trước đã."
        };

        string[] foxLines =
        {
            "Cô gái tai cáo: Ừ, mình cũng đồng ý với Yuna đấy. Trước khi nhận lời đến Fantasia, cậu phải thật sự cảnh giác!",
            "Cô gái tai cáo: Không phải lời mời nào ở trước cổng chung cư cũng vô tư đâu... Đừng bao giờ mất cảnh giác khi đặt chân sang thế giới bên kia.",
            "Cô gái tai cáo: Nhớ chuẩn bị vũ khí, theo dõi thanh máu của mình và luôn cẩn thận nhé!"
        };

        ConvertToPatrol(
            rooftopRoot.transform, rooftopMap, player, hud, spriteMat,
            "Yuna_NPC", "[E] Yuna", yunaAll,
            new[]
            {
                new Vector2(10.5f, 2.2f),
                new Vector2(10.5f, 7.1f),
                new Vector2(11.2f, 7.1f),
                new Vector2(11.2f, 2.2f)
            },
            0.84f, 8.5f, 0.64f, yunaLines);

        ConvertToPatrol(
            rooftopRoot.transform, rooftopMap, player, hud, spriteMat,
            "RooftopFoxGirl_NPC", "[E] Cô gái tai cáo", foxWalk,
            new[]
            {
                new Vector2(6.5f, 5.2f),
                new Vector2(11.4f, 5.2f),
                new Vector2(11.4f, 5.3f),
                new Vector2(6.5f, 5.3f)
            },
            0.88f, 8.0f, 0.64f, foxLines);

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[SetupRooftopPatrol] Converted Yuna_NPC and RooftopFoxGirl_NPC to patrolling GymPatrolNPC25D!");
    }

    private static Sprite[] PingPongFrom(Sprite[] src, int[] order)
    {
        Sprite[] res = new Sprite[order.Length];
        for (int i = 0; i < order.Length; i++)
            res[i] = src[order[i]];
        return res;
    }

    private static void ConvertToPatrol(
        Transform parent,
        ModularCityMap25D map,
        PlayerMover25D player,
        GameHUD25D hud,
        Material spriteMat,
        string objName,
        string prompt,
        Sprite[][] frames,
        Vector2[] gridRoute,
        float speed,
        float fps,
        float fallbackScale,
        string[] lines)
    {
        Transform existing = parent.Find(objName);
        float keepScale = fallbackScale;
        if (existing != null)
        {
            if (existing.localScale.x > 0.1f) keepScale = existing.localScale.x;
            Object.DestroyImmediate(existing.gameObject);
        }

        GameObject go = new GameObject(objName);
        go.transform.SetParent(parent, false);
        Vector2 startLocal = map.GridToLocal(gridRoute[0].x, gridRoute[0].y);
        go.transform.localPosition = new Vector3(startLocal.x, startLocal.y, 0f);
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one * keepScale;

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
            wp.GetArrayElementAtIndex(i).vector2Value = map.GridToLocal(gridRoute[i].x, gridRoute[i].y);

        so.FindProperty("moveSpeed").floatValue = speed;
        so.FindProperty("frameRate").floatValue = fps;
        so.FindProperty("pauseMin").floatValue = 1.0f;
        so.FindProperty("pauseMax").floatValue = 2.4f;
        so.FindProperty("interactRadius").floatValue = 1.15f;
        so.FindProperty("promptLabel").stringValue = prompt;

        SerializedProperty dl = so.FindProperty("dialogueLines");
        dl.arraySize = lines.Length;
        for (int i = 0; i < lines.Length; i++)
            dl.GetArrayElementAtIndex(i).stringValue = lines[i];

        so.ApplyModifiedPropertiesWithoutUndo();
        patrol.UpdateDepthSort();
    }

    private static Sprite[][] SliceSheet(string assetPath, string namePrefix, float[] rowPivotY)
    {
        if (!File.Exists(assetPath)) return null;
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
