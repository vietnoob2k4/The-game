using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Slices and places the unique resident(s) inside FantasiaJapanRoot (56x56 Cherry-Blossom Japan):
///  - Japan_01_HornedSamurai (Kaede - Kiếm sĩ Sừng Quỷ) patrolling the Grand Pagoda Shrine plaza
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupJapanResidents
{
    private const string MarkerPath = "Library/SetupJapanResidents_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string JapanRootName = "FantasiaJapanRoot";
    private const string SheetFolder = "Assets/Sprites/FantasiaJapan/Residents";

    static SetupJapanResidents()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Japan Residents")]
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

        GameObject japanRoot = FindRoot(JapanRootName);
        if (japanRoot == null)
        {
            if (!silent) Debug.LogError($"[SetupJapanResidents] Missing {JapanRootName} in scene. Run Tools/Setup Cherry-Blossom Japan first.");
            return;
        }

        FantasiaJapanMap25D japanMap = japanRoot.GetComponent<FantasiaJapanMap25D>();
        if (japanMap == null)
        {
            if (!silent) Debug.LogError($"[SetupJapanResidents] Missing FantasiaJapanMap25D on {JapanRootName}.");
            return;
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        string sheetPath = $"{SheetFolder}/Japan_01_HornedSamuraiSheet.png";
        int added = 0;
        if (File.Exists(sheetPath))
        {
            Sprite[][] frames = SliceSheet(sheetPath, "Japan_01_HornedSamurai", 4f);
            if (frames != null && frames[0][0] != null)
            {
                CreateResident(
                    japanRoot.transform, japanMap, player, hud, spriteMat,
                    "Japan_01_HornedSamurai", "[E] Kaede (Nữ Kiếm sĩ Đền Anh Đào)", frames,
                    new[]
                    {
                        new Vector2(25.8f, 14.5f),
                        new Vector2(30.2f, 14.5f),
                        new Vector2(30.2f, 17.2f),
                        new Vector2(25.8f, 17.2f)
                    },
                    0.82f, 9f, 0.46f,
                    new[]
                    {
                        "Kaede: Cánh hoa anh đào rơi quanh ngôi đền ba tầng này quanh năm không dứt.",
                        "Kaede: Đi theo lối đá đông bắc sau rặng trúc hồng, ngươi sẽ tìm thấy cổng vào Mật Ẩn Thôn của các nhẫn giả."
                    });
                added++;
            }
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log($"[SetupJapanResidents] Added {added} unique resident(s) to {JapanRootName}.");
    }

    private static void CreateResident(
        Transform japanRoot,
        FantasiaJapanMap25D japanMap,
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
        Transform existing = japanRoot.Find(objName);
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        GameObject go = new GameObject(objName);
        go.transform.SetParent(japanRoot, false);
        Vector2 startLocal = japanMap.GridToLocal(gridRoute[0].x, gridRoute[0].y);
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
            wp.GetArrayElementAtIndex(i).vector2Value = japanMap.GridToLocal(gridRoute[i].x, gridRoute[i].y);

        so.FindProperty("moveSpeed").floatValue = moveSpeed;
        so.FindProperty("frameRate").floatValue = fps;
        so.FindProperty("pauseMin").floatValue = 1.1f;
        so.FindProperty("pauseMax").floatValue = 2.6f;
        so.FindProperty("interactRadius").floatValue = 1.25f;
        so.FindProperty("promptLabel").stringValue = prompt;

        SerializedProperty lines = so.FindProperty("dialogueLines");
        lines.arraySize = dialogue.Length;
        for (int i = 0; i < dialogue.Length; i++)
            lines.GetArrayElementAtIndex(i).stringValue = dialogue[i];

        so.ApplyModifiedPropertiesWithoutUndo();
        patrol.UpdateDepthSort();
    }

    private static Sprite[][] SliceSheet(string assetPath, string namePrefix, float pivotPadPx)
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
        float pivotY = pivotPadPx / 189f;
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
