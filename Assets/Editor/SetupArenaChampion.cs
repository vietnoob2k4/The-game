using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Non-destructively slices the Arena Champion walk & attack 8x4 sprite sheets and spawns
/// ArenaChampion_NPC ("Nữ Hoàng Đấu Trường") right in the center dueling ring of FantasiaArenaRoot.
/// Players can challenge her to a live duel and unlock companion recruitment upon victory.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupArenaChampion
{
    private const string MarkerPath = "Library/SetupArenaChampion_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string WalkSheetPath = "Assets/Sprites/FantasiaArena/ArenaChampionWalkSheet.png";
    private const string AttackSheetPath = "Assets/Sprites/FantasiaArena/ArenaChampionAttackSheet.png";
    private const string ChampionObjName = "ArenaChampion_NPC";

    static SetupArenaChampion()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Arena Champion NPC")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    private static void RunSetup(bool silent)
    {
        if (!File.Exists(WalkSheetPath) || !File.Exists(AttackSheetPath))
        {
            if (!silent) Debug.LogError($"[SetupArenaChampion] Missing champion sprite sheets in Assets/Sprites/FantasiaArena/");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        // 1. Slice 1344x756 (8x4, cell 168x189) Walk & Attack sheets with foot-aligned pivot
        float[] rowY = { 567f, 378f, 189f, 0f };
        float[] pivotY = { 10f / 189f, 10f / 189f, 10f / 189f, 10f / 189f };
        Sprite[][] walkFrames = SliceCharacterGridSheet(
            WalkSheetPath, "ArenaChampWalk", 120f, 0, 8, 168f, 189f, rowY, pivotY);
        Sprite[][] atkFrames = SliceCharacterGridSheet(
            AttackSheetPath, "ArenaChampAtk", 120f, 0, 8, 168f, 189f, rowY, pivotY);

        if (walkFrames == null || atkFrames == null || walkFrames[1][0] == null || atkFrames[0][0] == null)
        {
            if (!silent) Debug.LogError("[SetupArenaChampion] Failed to slice ArenaChampion sprite sheets.");
            return;
        }

        FantasiaArenaMap25D arenaMap = Object.FindAnyObjectByType<FantasiaArenaMap25D>(FindObjectsInactive.Include);
        if (arenaMap == null)
        {
            if (!silent) Debug.LogError("[SetupArenaChampion] Could not find FantasiaArenaMap25D in scene.");
            return;
        }

        Transform arenaRoot = arenaMap.transform;
        Transform existing = arenaRoot.Find(ChampionObjName);
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        PlayerInventoryStatus25D inv = Object.FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        // 2. Spawn Arena Champion proudly in the center dueling ring of the Royal Colosseum
        GameObject champObj = new GameObject(ChampionObjName);
        champObj.transform.SetParent(arenaRoot, false);
        Vector2 centerPos = arenaMap.CenterLocalPosition;
        champObj.transform.localPosition = new Vector3(centerPos.x, centerPos.y, 0f);
        champObj.transform.localScale = Vector3.one * 0.48f;

        SpriteRenderer sr = champObj.AddComponent<SpriteRenderer>();
        sr.sprite = walkFrames[1][0]; // SW facing challengers arriving from the entrance gate
        if (spriteMat != null) sr.sharedMaterial = spriteMat;

        CompanionNPC25D comp = champObj.AddComponent<CompanionNPC25D>();
        SerializedObject cSo = new SerializedObject(comp);
        cSo.FindProperty("spriteRenderer").objectReferenceValue = sr;
        if (player != null) cSo.FindProperty("playerTransform").objectReferenceValue = player.transform;
        if (inv != null) cSo.FindProperty("inventory").objectReferenceValue = inv;
        if (hud != null) cSo.FindProperty("hud").objectReferenceValue = hud;

        cSo.FindProperty("npcName").stringValue = "Nữ Hoàng Đấu Trường";
        cSo.FindProperty("promptLabel").stringValue = "[E] Nữ Hoàng Đấu Trường";
        cSo.FindProperty("followDistance").floatValue = 0.90f;
        cSo.FindProperty("moveSpeed").floatValue = 2.25f;
        cSo.FindProperty("walkFps").floatValue = 9f;
        cSo.FindProperty("attackFps").floatValue = 14f;
        cSo.FindProperty("attackDamage").intValue = 28;
        cSo.FindProperty("combatSearchRadius").floatValue = 4.6f;
        cSo.FindProperty("attackRange").floatValue = 1.15f;
        cSo.FindProperty("attackCooldown").floatValue = 0.92f;
        cSo.FindProperty("interactRadius").floatValue = 1.15f;
        cSo.FindProperty("fightBeforeRecruit").boolValue = false;
        cSo.FindProperty("recruitMessage").stringValue = "Được! Từ giờ thanh kiếm và ngọn thương của ta thuộc về phe ngươi. Hãy dẫn đường đi, nhà vô địch!";

        // Duel Challenge configuration
        cSo.FindProperty("requireDuelToRecruit").boolValue = true;
        cSo.FindProperty("duelMaxHp").intValue = 160;
        cSo.FindProperty("duelAttackDamage").intValue = 15;
        cSo.FindProperty("duelMoveSpeed").floatValue = 2.05f;
        cSo.FindProperty("duelAttackRange").floatValue = 1.15f;
        cSo.FindProperty("duelAttackCooldown").floatValue = 1.15f;
        cSo.FindProperty("duelExpReward").intValue = 250;
        cSo.FindProperty("duelGoldReward").intValue = 150;
        cSo.FindProperty("duelLockedRecruitMessage").stringValue = "Muốn ta đi cùng ư? Hãy chứng minh bản lĩnh bằng cách đánh bại ta trên võ đài này trước đã!";
        cSo.FindProperty("duelStartMessage").stringValue = "Khá lắm! Để ta xem thực lực của ngươi đến đâu!";
        cSo.FindProperty("duelVictoryDialogue").stringValue = "Tuyệt vời! Lâu lắm rồi mới có người đánh bại được ta một cách đường đường chính chính. Nếu ngươi muốn, ta sẵn sàng đồng hành cùng ngươi!";

        AssignStringArray(cSo.FindProperty("dialogueLines"), new[]
        {
            "Nữ Hoàng Đấu Trường: Ta là Quán quân bất bại của Đấu trường Hoàng gia này. Ngươi dám bước lên võ đài khiêu chiến ta sao?",
            "Nữ Hoàng Đấu Trường: Kẻ yếu không xứng đứng cạnh ta. Muốn mời ta đồng hành, hãy thắng ta trước đã!",
            "Nữ Hoàng Đấu Trường: Kiếm và thương này chưa từng khuất phục trước bất kỳ ai ở Fantasia."
        });

        AssignStringArray(cSo.FindProperty("postDuelDialogueLines"), new[]
        {
            "Nữ Hoàng Đấu Trường: Trận tỷ thí vừa rồi thật sự mãn nhãn. Thực lực của ngươi xứng đáng được ta công nhận!",
            "Nữ Hoàng Đấu Trường: Bất cứ khi nào ngươi muốn, ta sẵn sàng theo ngươi chinh phục khắp vùng đất Fantasia.",
            "Nữ Hoàng Đấu Trường: Nếu muốn luyện tay nghề, ta cũng luôn sẵn sàng tái đấu giao hữu!"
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

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[SetupArenaChampion] Placed duelable Arena Champion ('Nữ Hoàng Đấu Trường') at center of FantasiaArenaRoot.");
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

    private static void AssignSpriteArray(SerializedProperty prop, Sprite[] sprites)
    {
        prop.arraySize = sprites.Length;
        for (int i = 0; i < sprites.Length; i++)
        {
            prop.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
        }
    }

    private static void AssignStringArray(SerializedProperty prop, string[] lines)
    {
        prop.arraySize = lines.Length;
        for (int i = 0; i < lines.Length; i++)
        {
            prop.GetArrayElementAtIndex(i).stringValue = lines[i];
        }
    }
}
