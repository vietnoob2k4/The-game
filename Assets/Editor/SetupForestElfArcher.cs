using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Non-destructively slices ForestElfArcherSheet.png (8x4) and places ForestElfArcher_NPC
/// ("Nữ Cung Thủ Elf") standing at the cobblestone village square in FantasiaForestRoot
/// beside the village well (grid 46.2, 34.4).
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupForestElfArcher
{
    private const string MarkerPath = "Library/SetupForestElfArcher_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string SheetPath = "Assets/Sprites/FantasiaForest/ForestElfArcherSheet.png";
    private const string ForestRootName = "FantasiaForestRoot";
    private const string NpcObjName = "ForestElfArcher_NPC";

    static SetupForestElfArcher()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Forest Elf Archer NPC")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    private static void RunSetup(bool silent)
    {
        if (!File.Exists(SheetPath))
        {
            if (!silent) Debug.LogError($"[SetupForestElfArcher] Missing sheet: {SheetPath}");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        GameObject forestRoot = FindRoot(ForestRootName);
        if (forestRoot == null)
        {
            if (!silent) Debug.LogError($"[SetupForestElfArcher] Missing {ForestRootName}.");
            return;
        }

        FantasiaForestMap25D forestMap = forestRoot.GetComponent<FantasiaForestMap25D>();
        if (forestMap == null)
        {
            if (!silent) Debug.LogError($"[SetupForestElfArcher] Missing FantasiaForestMap25D on {ForestRootName}.");
            return;
        }

        Sprite[][] frames = SliceSheet(SheetPath, "ForestElfArcher");
        if (frames == null || frames[0][0] == null)
        {
            if (!silent) Debug.LogError("[SetupForestElfArcher] Failed to slice sprite sheet.");
            return;
        }

        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        PlayerInventoryStatus25D inv = Object.FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        Transform old = forestRoot.transform.Find(NpcObjName);
        if (old != null) Object.DestroyImmediate(old.gameObject);

        GameObject go = new GameObject(NpcObjName);
        go.transform.SetParent(forestRoot.transform, false);
        Vector2 pos = forestMap.GridToLocal(46.2f, 34.4f);
        go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one * 0.40f;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = frames[1][0] != null ? frames[1][0] : frames[0][0]; // Stand facing SW toward road/player
        if (spriteMat != null) sr.sharedMaterial = spriteMat;

        NeighborNPC25D npc = go.AddComponent<NeighborNPC25D>();
        SerializedObject so = new SerializedObject(npc);
        so.FindProperty("spriteRenderer").objectReferenceValue = sr;
        if (player != null) so.FindProperty("playerTransform").objectReferenceValue = player.transform;
        if (inv != null) so.FindProperty("inventory").objectReferenceValue = inv;
        if (hud != null) so.FindProperty("hud").objectReferenceValue = hud;
        so.FindProperty("interactRadius").floatValue = 1.25f;
        so.FindProperty("defaultFacing").enumValueIndex = (int)NeighborNPC25D.DefaultFacing.SW;
        so.FindProperty("idleSE").objectReferenceValue = frames[0][0];
        so.FindProperty("idleSW").objectReferenceValue = frames[1][0];
        so.FindProperty("idleNE").objectReferenceValue = frames[2][0];
        so.FindProperty("idleNW").objectReferenceValue = frames[3][0];
        so.FindProperty("promptLabel").stringValue = "[E] Nữ Cung Thủ Elf";
        so.FindProperty("actionMode").enumValueIndex = (int)NeighborNPC25D.ActionMode.TalkOnly;

        SerializedProperty lines = so.FindProperty("dialogueLines");
        lines.arraySize = 3;
        lines.GetArrayElementAtIndex(0).stringValue = "Nữ Cung Thủ Elf: Chào bạn! Làng rừng khởi đầu dạo này có khá nhiều sói hoang và goblin lảng vảng gần bìa rừng.";
        lines.GetArrayElementAtIndex(1).stringValue = "Nữ Cung Thủ Elf: Nếu đi về phía tây qua con đường mòn cũ, cậu sẽ tới được Rừng Băng Giá phủ đầy tuyết trắng đấy.";
        lines.GetArrayElementAtIndex(2).stringValue = "Nữ Cung Thủ Elf: Cây cung này của tớ luôn sẵn sàng canh chừng cho dân làng quanh quảng trường!";
        so.ApplyModifiedPropertiesWithoutUndo();
        npc.UpdateDepthSort();

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[SetupForestElfArcher] Placed ForestElfArcher_NPC ('Nữ Cung Thủ Elf') at Fantasia Village plaza (46.2, 34.4).");
    }

    private static Sprite[][] SliceSheet(string assetPath, string prefix)
    {
        TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (imp == null) return null;
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Multiple;
        imp.spritePixelsPerUnit = 120f;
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
        float[] padPx = { 6f, 6f, 10f, 10f };
        string[] dirNames = { "SE", "SW", "NE", "NW" };

        List<SpriteRect> rects = new List<SpriteRect>(32);
        for (int r = 0; r < 4; r++)
        {
            for (int f = 0; f < 8; f++)
            {
                rects.Add(new SpriteRect
                {
                    name = $"{prefix}_{dirNames[r]}_{f}",
                    rect = new Rect(f * cellW, rowRectY[r], cellW, cellH),
                    alignment = SpriteAlignment.Custom,
                    pivot = new Vector2(0.5f, padPx[r] / 189f)
                });
            }
        }
        provider.SetSpriteRects(rects.ToArray());
        provider.Apply();
        imp.SaveAndReimport();

        Dictionary<string, Sprite> byName = AssetDatabase.LoadAllAssetsAtPath(assetPath)
            .OfType<Sprite>()
            .ToDictionary(s => s.name, s => s);

        Sprite[][] result = new Sprite[4][];
        for (int r = 0; r < 4; r++)
        {
            result[r] = new Sprite[8];
            for (int f = 0; f < 8; f++)
                byName.TryGetValue($"{prefix}_{dirNames[r]}_{f}", out result[r][f]);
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
