using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Slices Assets/Sprites/CatGirlSheet.png (4x8 isometric grid) and places patrolling
/// CatGirl_NPC walking along the sidewalk in front of the Gym (GymStreetRoot).
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupCatGirlGymStreet
{
    private const string MarkerPath = "Library/SetupCatGirlGymStreet_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string CatGirlSheetPath = "Assets/Sprites/CatGirlSheet.png";
    private const string GymStreetRootName = "GymStreetRoot";
    private const string NpcName = "CatGirl_NPC";

    static SetupCatGirlGymStreet()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup CatGirl on Gym Street")]
    public static void MenuRunSetup()
    {
        RunSetup(silent: false);
    }

    private static void RunSetup(bool silent)
    {
        if (!File.Exists(CatGirlSheetPath))
        {
            if (!silent) Debug.LogError($"[SetupCatGirlGymStreet] Missing sprite sheet: {CatGirlSheetPath}");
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
        Sprite[][] frames = SliceCharacterGridSheet(
            CatGirlSheetPath, "CatGirl", 120f, startCol: 0, frameCount: 8, cellW: 168f, cellH: 189f,
            rowRectY: stdRowY, rowPivotY: stdPivotY);

        if (frames == null || frames.Length < 4 || frames[0].Length == 0)
        {
            if (!silent) Debug.LogError("[SetupCatGirlGymStreet] Failed to slice CatGirlSheet.png.");
            return;
        }

        GameObject gymStreetRoot = FindByNameInScene(GymStreetRootName);
        if (gymStreetRoot == null)
        {
            if (!silent) Debug.LogError("[SetupCatGirlGymStreet] Could not find GymStreetRoot in SampleScene.");
            return;
        }

        ApartmentWalkBounds25D gsBounds = gymStreetRoot.GetComponent<ApartmentWalkBounds25D>();
        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);

        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");
        GameObject existingNeighbor = FindByNameInScene("Neighbor_NPC");
        if (existingNeighbor != null)
        {
            SpriteRenderer nbSr = existingNeighbor.GetComponent<SpriteRenderer>();
            if (nbSr != null && nbSr.sharedMaterial != null) spriteMat = nbSr.sharedMaterial;
        }

        Transform oldNpc = gymStreetRoot.transform.Find(NpcName);
        if (oldNpc != null) Object.DestroyImmediate(oldNpc.gameObject);

        GameObject npcObj = new GameObject(NpcName);
        npcObj.transform.SetParent(gymStreetRoot.transform, false);
        Vector2 startPos = gsBounds != null
            ? gsBounds.PixelToLocal(705f, 425f)
            : new Vector2(0.33f, -0.47f);
        npcObj.transform.localPosition = new Vector3(startPos.x, startPos.y, 0f);
        npcObj.transform.localRotation = Quaternion.identity;
        npcObj.transform.localScale = Vector3.one * 0.44f;

        SpriteRenderer sr = npcObj.AddComponent<SpriteRenderer>();
        sr.sprite = frames[0][0];
        if (spriteMat != null) sr.sharedMaterial = spriteMat;

        GymPatrolNPC25D patrol = npcObj.AddComponent<GymPatrolNPC25D>();
        SerializedObject pSo = new SerializedObject(patrol);
        pSo.FindProperty("spriteRenderer").objectReferenceValue = sr;
        if (player != null) pSo.FindProperty("playerTransform").objectReferenceValue = player.transform;
        if (hud != null) pSo.FindProperty("hud").objectReferenceValue = hud;
        if (gsBounds != null) pSo.FindProperty("walkBounds").objectReferenceValue = gsBounds;

        AssignSpriteArray(pSo.FindProperty("walkSE"), frames[0]);
        AssignSpriteArray(pSo.FindProperty("walkSW"), frames[1]);
        AssignSpriteArray(pSo.FindProperty("walkNE"), frames[2]);
        AssignSpriteArray(pSo.FindProperty("walkNW"), frames[3]);

        // Verified walkable sidewalk route right in front of the Gym
        SerializedProperty wps = pSo.FindProperty("waypointsPx");
        Vector2[] route =
        {
            new Vector2(530f, 505f),
            new Vector2(705f, 425f),
            new Vector2(915f, 318f),
            new Vector2(705f, 425f)
        };
        wps.arraySize = route.Length;
        for (int i = 0; i < route.Length; i++)
        {
            wps.GetArrayElementAtIndex(i).vector2Value = route[i];
        }

        pSo.FindProperty("moveSpeed").floatValue = 0.92f;
        pSo.FindProperty("frameRate").floatValue = 9f;
        pSo.FindProperty("interactRadius").floatValue = 0.85f;
        pSo.FindProperty("promptLabel").stringValue = "[E] Cô bé áo mèo";

        SerializedProperty lines = pSo.FindProperty("dialogueLines");
        lines.arraySize = 3;
        lines.GetArrayElementAtIndex(0).stringValue = "Cô bé áo mèo: Meow~ Cậu đang trên đường đi tập gym à?";
        lines.GetArrayElementAtIndex(1).stringValue = "Cô bé áo mèo: Áo hoodie tai mèo của tớ ấm lắm đó!";
        lines.GetArrayElementAtIndex(2).stringValue = "Cô bé áo mèo: Đi tiếp sang phải là tới công viên mát mẻ lắm nha.";
        pSo.ApplyModifiedPropertiesWithoutUndo();
        patrol.UpdateDepthSort();

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[SetupCatGirlGymStreet] Placed patrolling CatGirl_NPC on GymStreetRoot.");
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
