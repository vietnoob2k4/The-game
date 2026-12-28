using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Slices Assets/Sprites/YunaSheet.png (4x8 isometric grid) and places Yuna_NPC
/// on the Rooftop terracotta deck in SampleScene.unity.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupYunaRooftop
{
    private const string MarkerPath = "Library/SetupYunaRooftop_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string YunaSheetPath = "Assets/Sprites/YunaSheet.png";
    private const string RooftopRootName = "RooftopRoot";
    private const string YunaNpcName = "Yuna_NPC";

    static SetupYunaRooftop()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Yuna on Rooftop")]
    public static void MenuRunSetup()
    {
        RunSetup(silent: false);
    }

    private static void RunSetup(bool silent)
    {
        if (!File.Exists(YunaSheetPath))
        {
            if (!silent) Debug.LogError($"[SetupYunaRooftop] Missing sprite sheet: {YunaSheetPath}");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        // 1. Slice YunaSheet.png (same 4x8 grid as NeighborSheet / StreetGirlSheet)
        float[] stdRowY = { 567f, 378f, 189f, 0f };
        float[] stdPivotY = { 15f / 189f, 15f / 189f, 15f / 189f, 16f / 189f };
        Sprite[][] yunaFrames = SliceCharacterGridSheet(
            YunaSheetPath, "Yuna", 120f, startCol: 0, frameCount: 8, cellW: 168f, cellH: 189f,
            rowRectY: stdRowY, rowPivotY: stdPivotY);

        if (yunaFrames == null || yunaFrames.Length < 4 || yunaFrames[0].Length == 0)
        {
            if (!silent) Debug.LogError("[SetupYunaRooftop] Failed to slice YunaSheet.png.");
            return;
        }

        // 2. Locate RooftopRoot, bounds, player, and sprite material
        GameObject rooftopRoot = FindByNameInScene(RooftopRootName);
        if (rooftopRoot == null)
        {
            if (!silent) Debug.LogError("[SetupYunaRooftop] Could not find RooftopRoot in SampleScene.");
            return;
        }

        ApartmentWalkBounds25D rooftopBounds = rooftopRoot.GetComponent<ApartmentWalkBounds25D>();
        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);

        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");
        GameObject existingNeighbor = FindByNameInScene("Neighbor_NPC");
        if (existingNeighbor != null)
        {
            SpriteRenderer nbSr = existingNeighbor.GetComponent<SpriteRenderer>();
            if (nbSr != null && nbSr.sharedMaterial != null) spriteMat = nbSr.sharedMaterial;
        }

        // 3. Create or refresh Yuna_NPC on the terracotta deck
        Transform oldYuna = rooftopRoot.transform.Find(YunaNpcName);
        if (oldYuna != null)
        {
            Object.DestroyImmediate(oldYuna.gameObject);
        }

        GameObject yunaObj = new GameObject(YunaNpcName);
        yunaObj.transform.SetParent(rooftopRoot.transform, false);
        Vector2 yunaPos = rooftopBounds != null
            ? rooftopBounds.PixelToLocal(620f, 425f)
            : new Vector2(-0.52f, -0.47f);
        yunaObj.transform.localPosition = new Vector3(yunaPos.x, yunaPos.y, 0f);
        yunaObj.transform.localRotation = Quaternion.identity;
        yunaObj.transform.localScale = Vector3.one * 0.68f;

        SpriteRenderer ySr = yunaObj.AddComponent<SpriteRenderer>();
        ySr.sprite = yunaFrames[0][0]; // SE facing
        if (spriteMat != null) ySr.sharedMaterial = spriteMat;

        NeighborNPC25D yNpc = yunaObj.AddComponent<NeighborNPC25D>();
        SerializedObject ySo = new SerializedObject(yNpc);
        ySo.FindProperty("spriteRenderer").objectReferenceValue = ySr;
        if (player != null) ySo.FindProperty("playerTransform").objectReferenceValue = player.transform;
        ySo.FindProperty("interactRadius").floatValue = 0.85f;
        ySo.FindProperty("defaultFacing").enumValueIndex = (int)NeighborNPC25D.DefaultFacing.SE;
        ySo.FindProperty("idleSE").objectReferenceValue = yunaFrames[0][0];
        ySo.FindProperty("idleSW").objectReferenceValue = yunaFrames[1][0];
        ySo.FindProperty("idleNE").objectReferenceValue = yunaFrames[2][0];
        ySo.FindProperty("idleNW").objectReferenceValue = yunaFrames[3][0];
        ySo.FindProperty("promptLabel").stringValue = "[E] Yuna";
        ySo.FindProperty("actionMode").enumValueIndex = (int)NeighborNPC25D.ActionMode.TalkOnly;
        SerializedProperty lines = ySo.FindProperty("dialogueLines");
        lines.arraySize = 3;
        lines.GetArrayElementAtIndex(0).stringValue = "Yuna: Này, nghe mình dặn chút nhé... Nếu có ai rủ cậu đến Fantasia thì nhớ thật cảnh giác!";
        lines.GetArrayElementAtIndex(1).stringValue = "Yuna: Bên đó không yên bình như lời kể đâu — rừng rậm có sói hoang, quái vật, thậm chí cả Vua Sói và hang động nguy hiểm.";
        lines.GetArrayElementAtIndex(2).stringValue = "Yuna: Nếu cậu vẫn nhận lời đến Fantasia, hãy chuẩn bị vũ khí, lương thực và tìm đồng đội đáng tin cậy trước đã.";
        ySo.ApplyModifiedPropertiesWithoutUndo();
        yNpc.UpdateDepthSort();

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[SetupYunaRooftop] Placed Yuna_NPC on RooftopRoot successfully.");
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
