using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Slices Assets/Sprites/SagiriSheet.png and Assets/Sprites/HibariSheet.png (4x8 grids)
/// and places Sagiri_NPC patrolling NeighborhoodRoot with Hibari_NPC following behind her.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupHibariNeighborhood
{
    private const string MarkerPath = "Library/SetupHibariNeighborhood_v2.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string SagiriSheetPath = "Assets/Sprites/SagiriSheet.png";
    private const string HibariSheetPath = "Assets/Sprites/HibariSheet.png";
    private const string NeighborhoodRootName = "NeighborhoodRoot";
    private const string SagiriNpcName = "Sagiri_NPC";
    private const string HibariNpcName = "Hibari_NPC";

    static SetupHibariNeighborhood()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Hibari on Neighborhood Street")]
    public static void MenuRunSetup()
    {
        RunSetup(silent: false);
    }

    private static void RunSetup(bool silent)
    {
        if (!File.Exists(HibariSheetPath) || !File.Exists(SagiriSheetPath))
        {
            if (!silent) Debug.LogError($"[SetupHibariNeighborhood] Missing sprite sheets: {SagiriSheetPath} / {HibariSheetPath}");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        float[] stdRowY = { 567f, 378f, 189f, 0f };
        float[] stdPivotY = { 15f / 189f, 15f / 189f, 15f / 189f, 16f / 189f };
        Sprite[][] sagiriFrames = SliceCharacterGridSheet(
            SagiriSheetPath, "Sagiri", 120f, startCol: 0, frameCount: 8, cellW: 168f, cellH: 189f,
            rowRectY: stdRowY, rowPivotY: stdPivotY);
        Sprite[][] hibariFrames = SliceCharacterGridSheet(
            HibariSheetPath, "Hibari", 120f, startCol: 0, frameCount: 8, cellW: 168f, cellH: 189f,
            rowRectY: stdRowY, rowPivotY: stdPivotY);

        if (sagiriFrames == null || sagiriFrames.Length < 4 || sagiriFrames[0].Length == 0 ||
            hibariFrames == null || hibariFrames.Length < 4 || hibariFrames[0].Length == 0)
        {
            if (!silent) Debug.LogError("[SetupHibariNeighborhood] Failed to slice SagiriSheet/HibariSheet.");
            return;
        }

        GameObject neighborhoodRoot = FindByNameInScene(NeighborhoodRootName);
        if (neighborhoodRoot == null)
        {
            if (!silent) Debug.LogError("[SetupHibariNeighborhood] Could not find NeighborhoodRoot in SampleScene.");
            return;
        }

        ApartmentWalkBounds25D nbBounds = neighborhoodRoot.GetComponent<ApartmentWalkBounds25D>();
        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);

        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");
        GameObject existingNeighbor = FindByNameInScene("Neighbor_NPC");
        if (existingNeighbor != null)
        {
            SpriteRenderer nbSr = existingNeighbor.GetComponent<SpriteRenderer>();
            if (nbSr != null && nbSr.sharedMaterial != null) spriteMat = nbSr.sharedMaterial;
        }

        Transform oldSagiri = neighborhoodRoot.transform.Find(SagiriNpcName);
        if (oldSagiri != null) Object.DestroyImmediate(oldSagiri.gameObject);
        Transform oldHibari = neighborhoodRoot.transform.Find(HibariNpcName);
        if (oldHibari != null) Object.DestroyImmediate(oldHibari.gameObject);

        // 1. Place Sagiri_NPC patrolling the grocery store street
        GameObject sagiriObj = new GameObject(SagiriNpcName);
        sagiriObj.transform.SetParent(neighborhoodRoot.transform, false);
        Vector2 startPos = nbBounds != null
            ? nbBounds.PixelToLocal(655f, 610f)
            : new Vector2(-0.17f, -2.32f);
        sagiriObj.transform.localPosition = new Vector3(startPos.x, startPos.y, 0f);
        sagiriObj.transform.localRotation = Quaternion.identity;
        sagiriObj.transform.localScale = Vector3.one * 0.30f;

        SpriteRenderer sSr = sagiriObj.AddComponent<SpriteRenderer>();
        sSr.sprite = sagiriFrames[0][0];
        if (spriteMat != null) sSr.sharedMaterial = spriteMat;

        GymPatrolNPC25D patrol = sagiriObj.AddComponent<GymPatrolNPC25D>();
        SerializedObject sSo = new SerializedObject(patrol);
        sSo.FindProperty("spriteRenderer").objectReferenceValue = sSr;
        if (player != null) sSo.FindProperty("playerTransform").objectReferenceValue = player.transform;
        if (hud != null) sSo.FindProperty("hud").objectReferenceValue = hud;
        if (nbBounds != null) sSo.FindProperty("walkBounds").objectReferenceValue = nbBounds;

        AssignSpriteArray(sSo.FindProperty("walkSE"), sagiriFrames[0]);
        AssignSpriteArray(sSo.FindProperty("walkSW"), sagiriFrames[1]);
        AssignSpriteArray(sSo.FindProperty("walkNE"), sagiriFrames[2]);
        AssignSpriteArray(sSo.FindProperty("walkNW"), sagiriFrames[3]);

        SerializedProperty wps = sSo.FindProperty("waypointsPx");
        Vector2[] route =
        {
            new Vector2(655f, 610f),
            new Vector2(475f, 455f),
            new Vector2(655f, 610f),
            new Vector2(925f, 465f)
        };
        wps.arraySize = route.Length;
        for (int i = 0; i < route.Length; i++)
        {
            wps.GetArrayElementAtIndex(i).vector2Value = route[i];
        }

        sSo.FindProperty("moveSpeed").floatValue = 0.85f;
        sSo.FindProperty("frameRate").floatValue = 9f;
        sSo.FindProperty("interactRadius").floatValue = 0.72f;
        sSo.FindProperty("promptLabel").stringValue = "[E] Sagiri";

        SerializedProperty sLines = sSo.FindProperty("dialogueLines");
        sLines.arraySize = 3;
        sLines.GetArrayElementAtIndex(0).stringValue = "Sagiri: Chào cậu! Tớ đang dẫn Hibari đi dạo qua tiệm tạp hóa.";
        sLines.GetArrayElementAtIndex(1).stringValue = "Sagiri: Con bé cứ lẽo đẽo đi sau tớ suốt từ nãy đến giờ ấy!";
        sLines.GetArrayElementAtIndex(2).stringValue = "Sagiri: Cậu nhớ ăn uống đầy đủ nhé, khu phố hôm nay mát trời lắm.";
        sSo.ApplyModifiedPropertiesWithoutUndo();
        patrol.UpdateDepthSort();

        // 2. Place Hibari_NPC smoothly following behind Sagiri_NPC
        GameObject hibariObj = new GameObject(HibariNpcName);
        hibariObj.transform.SetParent(neighborhoodRoot.transform, false);
        hibariObj.transform.localPosition = new Vector3(startPos.x + 0.55f, startPos.y + 0.12f, 0f);
        hibariObj.transform.localRotation = Quaternion.identity;
        hibariObj.transform.localScale = Vector3.one * 0.30f;

        SpriteRenderer hSr = hibariObj.AddComponent<SpriteRenderer>();
        hSr.sprite = hibariFrames[0][0];
        if (spriteMat != null) hSr.sharedMaterial = spriteMat;

        FollowNPC25D follower = hibariObj.AddComponent<FollowNPC25D>();
        SerializedObject hSo = new SerializedObject(follower);
        hSo.FindProperty("spriteRenderer").objectReferenceValue = hSr;
        hSo.FindProperty("leaderTransform").objectReferenceValue = sagiriObj.transform;
        if (player != null) hSo.FindProperty("playerTransform").objectReferenceValue = player.transform;
        if (hud != null) hSo.FindProperty("hud").objectReferenceValue = hud;

        AssignSpriteArray(hSo.FindProperty("walkSE"), hibariFrames[0]);
        AssignSpriteArray(hSo.FindProperty("walkSW"), hibariFrames[1]);
        AssignSpriteArray(hSo.FindProperty("walkNE"), hibariFrames[2]);
        AssignSpriteArray(hSo.FindProperty("walkNW"), hibariFrames[3]);

        hSo.FindProperty("followDistance").floatValue = 0.56f;
        hSo.FindProperty("moveSpeed").floatValue = 1.0f;
        hSo.FindProperty("frameRate").floatValue = 9f;
        hSo.FindProperty("interactRadius").floatValue = 0.72f;
        hSo.FindProperty("promptLabel").stringValue = "[E] Hibari";

        SerializedProperty hLines = hSo.FindProperty("dialogueLines");
        hLines.arraySize = 3;
        hLines.GetArrayElementAtIndex(0).stringValue = "Hibari: Sagiri đi nhanh quá, đợi tớ với!";
        hLines.GetArrayElementAtIndex(1).stringValue = "Hibari: Chào cậu! Tớ đang đi cùng Sagiri qua tiệm tạp hóa mua đồ.";
        hLines.GetArrayElementAtIndex(2).stringValue = "Hibari: Mì ly với cà phê sữa đá ở tiệm tạp hóa ngon cực đấy!";
        hSo.ApplyModifiedPropertiesWithoutUndo();
        follower.UpdateDepthSort();

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[SetupHibariNeighborhood] Placed Sagiri_NPC (patrolling) + Hibari_NPC (following Sagiri) on NeighborhoodRoot.");
    }

    private static void AssignSpriteArray(SerializedProperty prop, Sprite[] sprites)
    {
        prop.arraySize = sprites.Length;
        for (int i = 0; i < sprites.Length; i++)
        {
            prop.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
        }
    }

    private static Sprite[][] SliceCharacterGridSheet(
        string assetPath,
        string namePrefix,
        float ppu,
        int startCol,
        int frameCount,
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
        List<SpriteRect> rects = new List<SpriteRect>(4 * frameCount);
        for (int r = 0; r < 4; r++)
        {
            for (int f = 0; f < frameCount; f++)
            {
                int col = startCol + f;
                rects.Add(new SpriteRect
                {
                    name = $"{namePrefix}_{dirNames[r]}_{f}",
                    rect = new Rect(col * cellW, rowRectY[r], cellW, cellH),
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
            result[r] = new Sprite[frameCount];
            for (int f = 0; f < frameCount; f++)
            {
                byName.TryGetValue($"{namePrefix}_{dirNames[r]}_{f}", out result[r][f]);
            }
        }
        return result;
    }

    private static GameObject FindByNameInScene(string targetName)
    {
        Scene scene = SceneManager.GetActiveScene();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == targetName) return root;
            Transform[] children = root.GetComponentsInChildren<Transform>(true);
            foreach (Transform t in children)
            {
                if (t.name == targetName) return t.gameObject;
            }
        }
        return null;
    }
}
