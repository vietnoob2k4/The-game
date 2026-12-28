using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Non-destructively slices Darkness's SE/SW/NE/NW walk & attack sheets (8x4) and spawns
/// Darkness_NPC ("Darkness - Thập tự quân Đấu trường") inside FantasiaArenaRoot at (19.0, 24.2).
/// She is a tanky, duel-to-recruit Arena gladiator (CompanionNPC25D, respecting the 4-companion cap)
/// and is also selectable in Rebecca's Arena Matchmaker roster.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupDarknessArena
{
    private const string MarkerPath = "Library/SetupDarknessArena_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string ArenaRootName = "FantasiaArenaRoot";
    private const string NpcObjName = "Darkness_NPC";
    private const string WalkSheetPath = "Assets/Sprites/FantasiaArena/DarknessWalkSheet.png";
    private const string AttackSheetPath = "Assets/Sprites/FantasiaArena/DarknessAttackSheet.png";

    static SetupDarknessArena()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Darkness Arena Gladiator")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    public static CompanionNPC25D EnsureDarknessInScene(bool saveScene, bool silent)
    {
        if (!File.Exists(WalkSheetPath) || !File.Exists(AttackSheetPath))
        {
            if (!silent) Debug.LogError("[SetupDarknessArena] Missing DarknessWalkSheet.png or DarknessAttackSheet.png in Assets/Sprites/FantasiaArena/.");
            return null;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return null;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return null;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        GameObject arenaRoot = FindRoot(ArenaRootName);
        if (arenaRoot == null)
        {
            if (!silent) Debug.LogError($"[SetupDarknessArena] Missing {ArenaRootName} in scene.");
            return null;
        }

        FantasiaArenaMap25D arenaMap = arenaRoot.GetComponent<FantasiaArenaMap25D>();
        if (arenaMap == null)
        {
            if (!silent) Debug.LogError($"[SetupDarknessArena] Missing FantasiaArenaMap25D on {ArenaRootName}.");
            return null;
        }

        Sprite[][] walkFrames = SliceSheet(WalkSheetPath, "DarknessWalk", 7f / 189f);
        Sprite[][] atkFrames = SliceSheet(AttackSheetPath, "DarknessAtk", 7f / 189f);
        if (walkFrames == null || atkFrames == null || walkFrames[0][0] == null || atkFrames[0][0] == null)
        {
            if (!silent) Debug.LogError("[SetupDarknessArena] Failed to slice Darkness sprite sheets.");
            return null;
        }

        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        PlayerInventoryStatus25D inv = Object.FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        Transform old = arenaRoot.transform.Find(NpcObjName);
        if (old != null) Object.DestroyImmediate(old.gameObject);

        GameObject go = new GameObject(NpcObjName);
        go.transform.SetParent(arenaRoot.transform, false);
        // Clear open gladiator training spot along the western sand pit approach (3.69 tiles from props)
        Vector2 pos = arenaMap.GridToLocal(19.0f, 24.2f);
        go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one * 0.46f;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = walkFrames[0][0]; // SE facing arriving challengers from entrance gate
        if (spriteMat != null) sr.sharedMaterial = spriteMat;

        CompanionNPC25D comp = go.AddComponent<CompanionNPC25D>();
        SerializedObject cSo = new SerializedObject(comp);
        cSo.FindProperty("spriteRenderer").objectReferenceValue = sr;
        if (player != null) cSo.FindProperty("playerTransform").objectReferenceValue = player.transform;
        if (inv != null) cSo.FindProperty("inventory").objectReferenceValue = inv;
        if (hud != null) cSo.FindProperty("hud").objectReferenceValue = hud;

        cSo.FindProperty("npcName").stringValue = "Darkness";
        cSo.FindProperty("promptLabel").stringValue = "[E] Darkness";
        cSo.FindProperty("followDistance").floatValue = 0.88f;
        cSo.FindProperty("moveSpeed").floatValue = 2.00f;
        cSo.FindProperty("walkFps").floatValue = 9f;
        cSo.FindProperty("attackFps").floatValue = 13f;
        cSo.FindProperty("attackDamage").intValue = 18;
        cSo.FindProperty("combatSearchRadius").floatValue = 4.2f;
        cSo.FindProperty("attackRange").floatValue = 1.15f;
        cSo.FindProperty("attackCooldown").floatValue = 1.18f;
        cSo.FindProperty("interactRadius").floatValue = 1.15f;
        cSo.FindProperty("fightBeforeRecruit").boolValue = false;
        cSo.FindProperty("recruitMessage").stringValue = "Tốt lắm! Hãy để ta đứng tuyến đầu hứng chịu mọi đòn đánh thay cho ngươi!";

        // Tanky Crusader duel stats (high HP, moderate ATK)
        cSo.FindProperty("requireDuelToRecruit").boolValue = true;
        cSo.FindProperty("duelMaxHp").intValue = 240;
        cSo.FindProperty("duelAttackDamage").intValue = 13;
        cSo.FindProperty("duelMoveSpeed").floatValue = 1.92f;
        cSo.FindProperty("duelAttackRange").floatValue = 1.16f;
        cSo.FindProperty("duelAttackCooldown").floatValue = 1.24f;
        cSo.FindProperty("duelExpReward").intValue = 210;
        cSo.FindProperty("duelGoldReward").intValue = 140;
        cSo.FindProperty("duelLockedRecruitMessage").stringValue = "Khoan đã! Nếu ngươi muốn ta làm lá chắn cho ngươi, hãy đánh hết sức để thắng ta trên võ đài này trước đi!";
        cSo.FindProperty("duelStartMessage").stringValue = "Nào! Đừng nương tay, hãy tung ra đòn mạnh nhất của ngươi đi!";
        cSo.FindProperty("duelVictoryDialogue").stringValue = "Hộc... tuyệt vời quá! Lâu lắm rồi mới được thử sức đã đến vậy. Từ giờ ta sẵn sàng làm đồng hành đỡ đòn cho ngươi!";

        AssignStringArray(cSo.FindProperty("dialogueLines"), new[]
        {
            "Darkness: Ta là Darkness, Thập tự quân tập luyện ngay tại Đấu trường Hoàng gia này!",
            "Darkness: Giáp của ta được rèn dày đặc, càng bị đánh trúng ta càng thấy hưng phấn để rèn luyện ý chí!",
            "Darkness: Ngươi muốn so tài hoặc bảo Rebecca sắp xếp một trận giao đấu với ta chứ?"
        });

        AssignStringArray(cSo.FindProperty("postDuelDialogueLines"), new[]
        {
            "Darkness: Nhát chém của ngươi nặng tay thật đấy... rất đáng ngưỡng mộ!",
            "Darkness: Bất cứ khi nào cần người chắn đòn tuyến đầu ở Fantasia, cứ gọi ta vào đội hình nhé."
        });

        AssignSpriteArray(cSo.FindProperty("walkSE"), walkFrames[0]);
        AssignSpriteArray(cSo.FindProperty("walkSW"), walkFrames[1]);
        AssignSpriteArray(cSo.FindProperty("walkNE"), walkFrames[2]);
        AssignSpriteArray(cSo.FindProperty("walkNW"), walkFrames[3]);
        AssignSpriteArray(cSo.FindProperty("attackSE"), atkFrames[0]);
        AssignSpriteArray(cSo.FindProperty("attackSW"), atkFrames[1]);
        AssignSpriteArray(cSo.FindProperty("attackNE"), atkFrames[2]);
        AssignSpriteArray(cSo.FindProperty("attackNW"), atkFrames[3]);

        cSo.ApplyModifiedPropertiesWithoutUndo();
        comp.UpdateDepthSort();

        if (saveScene)
        {
            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);
        }

        return comp;
    }

    private static void RunSetup(bool silent)
    {
        CompanionNPC25D comp = EnsureDarknessInScene(saveScene: true, silent: silent);
        if (comp == null) return;

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log($"[SetupDarknessArena] Placed {NpcObjName} at (19.0, 24.2) inside {ArenaRootName}.");
    }

    public static Sprite[][] SliceSheet(string assetPath, string namePrefix, float pivotY)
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
            {
                byName.TryGetValue($"{namePrefix}_{dirNames[r]}_{f}", out result[r][f]);
            }
        }
        return result;
    }

    private static void AssignSpriteArray(SerializedProperty prop, Sprite[] sprites)
    {
        prop.arraySize = sprites.Length;
        for (int i = 0; i < sprites.Length; i++)
            prop.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
    }

    private static void AssignStringArray(SerializedProperty prop, string[] lines)
    {
        prop.arraySize = lines.Length;
        for (int i = 0; i < lines.Length; i++)
            prop.GetArrayElementAtIndex(i).stringValue = lines[i];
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
