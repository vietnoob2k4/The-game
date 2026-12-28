using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Non-destructively slices clean, unclipped idle frames (column 4 — zero fox-tail clipping!)
/// from Assets/Sprites/RooftopFoxGirlSheet.png and places RooftopFoxGirl_NPC standing right
/// beside Yuna_NPC on RooftopRoot without altering any manual edits.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupRooftopFoxGirl
{
    private const string MarkerPath = "Library/SetupRooftopFoxGirl_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string SheetPath = "Assets/Sprites/RooftopFoxGirlSheet.png";
    private const string RooftopRootName = "RooftopRoot";
    private const string NpcObjName = "RooftopFoxGirl_NPC";

    static SetupRooftopFoxGirl()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Fox Girl beside Yuna")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    private static void RunSetup(bool silent)
    {
        if (!File.Exists(SheetPath))
        {
            if (!silent) Debug.LogError($"[SetupRooftopFoxGirl] Missing sheet: {SheetPath}");
            return;
        }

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
            if (!silent) Debug.LogError($"[SetupRooftopFoxGirl] Missing {RooftopRootName} in scene.");
            return;
        }

        Sprite[] idleDirs = SliceCleanIdleFrames();
        if (idleDirs == null || idleDirs[1] == null)
        {
            if (!silent) Debug.LogError("[SetupRooftopFoxGirl] Failed to slice RooftopFoxGirlSheet.png.");
            return;
        }

        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        PlayerInventoryStatus25D inv = Object.FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        Transform yunaTf = rooftopRoot.transform.Find("Yuna_NPC");
        Vector3 spawnPos = yunaTf != null
            ? new Vector3(yunaTf.localPosition.x - 0.70f, yunaTf.localPosition.y - 0.50f, 0f)
            : new Vector3(3.21f, 0.66f, 0f);
        float targetScale = yunaTf != null ? yunaTf.localScale.x : 0.64f;

        Transform old = rooftopRoot.transform.Find(NpcObjName);
        if (old != null) Object.DestroyImmediate(old.gameObject);

        GameObject go = new GameObject(NpcObjName);
        go.transform.SetParent(rooftopRoot.transform, false);
        go.transform.localPosition = spawnPos;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one * targetScale;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = idleDirs[1]; // SW facing across terrace
        if (spriteMat != null) sr.sharedMaterial = spriteMat;

        NeighborNPC25D npc = go.AddComponent<NeighborNPC25D>();
        SerializedObject so = new SerializedObject(npc);
        so.FindProperty("spriteRenderer").objectReferenceValue = sr;
        if (player != null) so.FindProperty("playerTransform").objectReferenceValue = player.transform;
        if (inv != null) so.FindProperty("inventory").objectReferenceValue = inv;
        if (hud != null) so.FindProperty("hud").objectReferenceValue = hud;
        so.FindProperty("interactRadius").floatValue = 1.0f;
        so.FindProperty("defaultFacing").enumValueIndex = (int)NeighborNPC25D.DefaultFacing.SW;
        so.FindProperty("idleSE").objectReferenceValue = idleDirs[0];
        so.FindProperty("idleSW").objectReferenceValue = idleDirs[1];
        so.FindProperty("idleNE").objectReferenceValue = idleDirs[2];
        so.FindProperty("idleNW").objectReferenceValue = idleDirs[3];
        so.FindProperty("promptLabel").stringValue = "[E] Cô gái tai cáo";
        so.FindProperty("actionMode").enumValueIndex = (int)NeighborNPC25D.ActionMode.TalkOnly;

        SerializedProperty lines = so.FindProperty("dialogueLines");
        lines.arraySize = 3;
        lines.GetArrayElementAtIndex(0).stringValue = "Cô gái tai cáo: Ừ, mình cũng đồng ý với Yuna đấy. Trước khi nhận lời đến Fantasia, cậu phải thật sự cảnh giác!";
        lines.GetArrayElementAtIndex(1).stringValue = "Cô gái tai cáo: Không phải lời mời nào ở trước cổng chung cư cũng vô tư đâu... Đừng bao giờ mất cảnh giác khi đặt chân sang thế giới bên kia.";
        lines.GetArrayElementAtIndex(2).stringValue = "Cô gái tai cáo: Nhớ chuẩn bị vũ khí, theo dõi thanh máu của mình và luôn cẩn thận nhé!";

        so.ApplyModifiedPropertiesWithoutUndo();
        npc.UpdateDepthSort();

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log($"[SetupRooftopFoxGirl] Placed {NpcObjName} beside Yuna_NPC at {spawnPos}.");
    }

    private static Sprite[] SliceCleanIdleFrames()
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
        float colX = 4f * cellW; // Column 4 has zero tail clipping on all 4 rows
        float[] rowRectY = { 567f, 378f, 189f, 0f };
        float[] rowPivotY = { 1f / 189f, 2f / 189f, 4f / 189f, 4f / 189f };
        string[] dirNames = { "SE", "SW", "NE", "NW" };

        SpriteRect[] rects = new SpriteRect[4];
        for (int r = 0; r < 4; r++)
        {
            rects[r] = new SpriteRect
            {
                name = $"RooftopFoxGirl_{dirNames[r]}",
                rect = new Rect(colX, rowRectY[r], cellW, cellH),
                alignment = SpriteAlignment.Custom,
                pivot = new Vector2(0.5f, rowPivotY[r])
            };
        }

        provider.SetSpriteRects(rects);
        provider.Apply();
        importer.SaveAndReimport();

        Dictionary<string, Sprite> byName = AssetDatabase.LoadAllAssetsAtPath(SheetPath)
            .OfType<Sprite>()
            .ToDictionary(s => s.name, s => s);

        Sprite[] result = new Sprite[4];
        for (int r = 0; r < 4; r++)
        {
            byName.TryGetValue($"RooftopFoxGirl_{dirNames[r]}", out result[r]);
        }
        return result;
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
