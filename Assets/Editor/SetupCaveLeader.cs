using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Non-destructively slices Assets/Sprites/FantasiaCave/ElfCity/DelvaLeaderSheet.png (8x4)
/// and places CaveLeader_NPC ("Delva" - Trưởng làng / Lãnh đạo thành phố Elf) commanding
/// the Sanctum Citadel terrace of FantasiaCaveRoot.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupCaveLeader
{
    private const string MarkerPath = "Library/SetupCaveLeader_v2.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string SheetPath = "Assets/Sprites/FantasiaCave/ElfCity/DelvaLeaderSheet.png";
    private const string CaveRootName = "FantasiaCaveRoot";
    private const string NpcObjName = "CaveLeader_NPC";

    static SetupCaveLeader()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Cave Leader NPC")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    private static void RunSetup(bool silent)
    {
        if (!File.Exists(SheetPath))
        {
            if (!silent) Debug.LogError($"[SetupCaveLeader] Missing sheet: {SheetPath}");
            return;
        }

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
            if (!silent) Debug.LogError($"[SetupCaveLeader] Missing {CaveRootName} in scene.");
            return;
        }

        FantasiaCaveMap25D caveMap = caveRoot.GetComponent<FantasiaCaveMap25D>();
        if (caveMap == null)
        {
            if (!silent) Debug.LogError($"[SetupCaveLeader] Missing FantasiaCaveMap25D on {CaveRootName}.");
            return;
        }

        Sprite[][] frames = SliceSheet();
        if (frames == null || frames[1][0] == null)
        {
            if (!silent) Debug.LogError("[SetupCaveLeader] Failed to slice DelvaLeaderSheet.png.");
            return;
        }

        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        PlayerInventoryStatus25D inv = Object.FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        Transform old = caveRoot.transform.Find(NpcObjName);
        if (old != null) Object.DestroyImmediate(old.gameObject);

        GameObject go = new GameObject(NpcObjName);
        go.transform.SetParent(caveRoot.transform, false);
        // Commanding position directly in front of Elven Sanctum Citadel (32.0, 12.2) facing the fountain plaza
        Vector2 pos = caveMap.LeaderLocalPosition;
        go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one * 0.46f;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = frames[1][0];
        if (spriteMat != null) sr.sharedMaterial = spriteMat;

        NeighborNPC25D npc = go.AddComponent<NeighborNPC25D>();
        SerializedObject so = new SerializedObject(npc);
        so.FindProperty("spriteRenderer").objectReferenceValue = sr;
        if (player != null) so.FindProperty("playerTransform").objectReferenceValue = player.transform;
        if (inv != null) so.FindProperty("inventory").objectReferenceValue = inv;
        if (hud != null) so.FindProperty("hud").objectReferenceValue = hud;
        so.FindProperty("interactRadius").floatValue = 1.4f;
        so.FindProperty("defaultFacing").enumValueIndex = (int)NeighborNPC25D.DefaultFacing.SW;
        so.FindProperty("idleSE").objectReferenceValue = frames[0][0];
        so.FindProperty("idleSW").objectReferenceValue = frames[1][0];
        so.FindProperty("idleNE").objectReferenceValue = frames[2][0];
        so.FindProperty("idleNW").objectReferenceValue = frames[3][0];
        so.FindProperty("promptLabel").stringValue = "[E] Delva";
        so.FindProperty("actionMode").enumValueIndex = (int)NeighborNPC25D.ActionMode.TalkOnly;

        SerializedProperty lines = so.FindProperty("dialogueLines");
        lines.arraySize = 3;
        lines.GetArrayElementAtIndex(0).stringValue = "Delva: Chào lữ khách! Ta là Delva, trưởng làng kiêm người lãnh đạo Thành phố Ngầm của tộc Elf.";
        lines.GetArrayElementAtIndex(1).stringValue = "Delva: Phía tây là cổng rừng và quầy thuốc EXP của Elf, phía nam là lò rèn & doanh trại, phía đông là bia Cổ Ngữ giữa rừng cây Nguyệt Quang.";
        lines.GetArrayElementAtIndex(2).stringValue = "Delva: Chiến binh song rìu đang tuần quanh đài phun nước trung tâm — nếu cần trợ thủ mạnh mẽ, cứ mời cô ấy đồng hành!";

        so.ApplyModifiedPropertiesWithoutUndo();
        npc.UpdateDepthSort();

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log($"[SetupCaveLeader] Placed {NpcObjName} at War-Room Command Dais (18.0, 15.8) inside {CaveRootName}.");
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
        float[] rowPivotY = { 12f / 189f, 12f / 189f, 12f / 189f, 12f / 189f };
        string[] dirNames = { "SE", "SW", "NE", "NW" };

        List<SpriteRect> rects = new List<SpriteRect>(32);
        for (int r = 0; r < 4; r++)
        {
            for (int f = 0; f < 8; f++)
            {
                rects.Add(new SpriteRect
                {
                    name = $"DelvaLeader_{dirNames[r]}_{f}",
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
                byName.TryGetValue($"DelvaLeader_{dirNames[r]}_{f}", out result[r][f]);
            }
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
