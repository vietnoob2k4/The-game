using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Non-destructively slices Rebecca's walk & golden-blue slash attack sheets (8x4, SE/SW/NE/NW)
/// and configures Rebecca_NPC ("Rebecca - Lãnh đạo Đấu trường") on FantasiaArenaRoot with
/// ArenaLeaderRebeccaNPC25D and a full 7-fighter matchmaking roster.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupArenaLeaderRebecca
{
    private const string MarkerPath = "Library/SetupArenaLeaderRebecca_v3.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string ArenaRootName = "FantasiaArenaRoot";
    private const string NpcObjName = "Rebecca_NPC";

    private const string RebeccaWalkPath = "Assets/Sprites/FantasiaArena/RebeccaSheet.png";
    private const string RebeccaAttackPath = "Assets/Sprites/FantasiaArena/RebeccaAttackSheet.png";

    static SetupArenaLeaderRebecca()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Rebecca Arena Leader")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    private static void RunSetup(bool silent)
    {
        if (!File.Exists(RebeccaWalkPath) || !File.Exists(RebeccaAttackPath))
        {
            if (!silent) Debug.LogError("[SetupArenaLeaderRebecca] Missing RebeccaSheet.png or RebeccaAttackSheet.png in Assets/Sprites/FantasiaArena/.");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        GameObject arenaRoot = FindRoot(ArenaRootName);
        if (arenaRoot == null)
        {
            if (!silent) Debug.LogError($"[SetupArenaLeaderRebecca] Missing {ArenaRootName} in scene.");
            return;
        }

        FantasiaArenaMap25D arenaMap = arenaRoot.GetComponent<FantasiaArenaMap25D>();
        if (arenaMap == null)
        {
            if (!silent) Debug.LogError($"[SetupArenaLeaderRebecca] Missing FantasiaArenaMap25D on {ArenaRootName}.");
            return;
        }

        Sprite[][] rebeccaWalk = LoadOrSliceSheet(RebeccaWalkPath, "Rebecca", 6f / 189f, forceReslice: true);
        Sprite[][] rebeccaAtk = LoadOrSliceSheet(RebeccaAttackPath, "RebeccaAtk", 7f / 189f, forceReslice: true);
        if (rebeccaWalk == null || rebeccaAtk == null || rebeccaWalk[1][0] == null || rebeccaAtk[1][0] == null)
        {
            if (!silent) Debug.LogError("[SetupArenaLeaderRebecca] Failed to slice Rebecca walk/attack sheets.");
            return;
        }

        // Load or slice every registered Arena fighter (reuses already-sliced sheets non-destructively)
        Sprite[][] champWalk = LoadOrSliceSheet("Assets/Sprites/FantasiaArena/ArenaChampionWalkSheet.png", "ArenaChampWalk", 10f / 189f);
        Sprite[][] champAtk = LoadOrSliceSheet("Assets/Sprites/FantasiaArena/ArenaChampionAttackSheet.png", "ArenaChampAtk", 10f / 189f);
        Sprite[][] boudicaWalk = LoadOrSliceSheet("Assets/Sprites/FantasiaForest/BoudicaWalkSheet.png", "BoudicaWalk", 14f / 189f);
        Sprite[][] boudicaAtk = LoadOrSliceSheet("Assets/Sprites/FantasiaForest/BoudicaAttackSheet.png", "BoudicaAtk", 14f / 189f);
        Sprite[][] caveWarWalk = LoadOrSliceSheet("Assets/Sprites/FantasiaCave/CaveWarriorWalkSheet.png", "CaveWarriorWalk", 10f / 189f);
        Sprite[][] caveWarAtk = LoadOrSliceSheet("Assets/Sprites/FantasiaCave/CaveWarriorAttackSheet.png", "CaveWarriorAtk", 10f / 189f);
        Sprite[][] minoWalk = LoadOrSliceSheet("Assets/Sprites/FantasiaForest/MinotaurWalkSheet.png", "MinotaurWalk", 14f / 189f);
        Sprite[][] minoAtk = LoadOrSliceSheet("Assets/Sprites/FantasiaForest/MinotaurAttackSheet.png", "MinotaurAtk", 14f / 189f);
        Sprite[][] gsWalk = LoadOrSliceSheet("Assets/Sprites/FantasiaForest/GoblinSlayerWalkSheet.png", "GoblinSlayerWalk", 14f / 189f);
        Sprite[][] gsAtk = LoadOrSliceSheet("Assets/Sprites/FantasiaForest/GoblinSlayerAttackSheet.png", "GoblinSlayerAtk", 14f / 189f);
        Sprite[][] gkWalk = LoadOrSliceSheet("Assets/Sprites/FantasiaForest/GoblinKingWalkSheet.png", "GoblinKingWalk", 14f / 189f);
        Sprite[][] gkAtk = LoadOrSliceSheet("Assets/Sprites/FantasiaForest/GoblinKingAttackSheet.png", "GoblinKingAtk", 14f / 189f);
        Sprite[][] darkWalk = LoadOrSliceSheet("Assets/Sprites/FantasiaArena/DarknessWalkSheet.png", "DarknessWalk", 7f / 189f);
        Sprite[][] darkAtk = LoadOrSliceSheet("Assets/Sprites/FantasiaArena/DarknessAttackSheet.png", "DarknessAtk", 7f / 189f);
        Sprite[][] tigerWalk = LoadOrSliceSheet("Assets/Sprites/FantasiaArena/ArenaTigerWalkSheet.png", "ArenaTigerWalk", 17f / 189f);
        Sprite[][] tigerAtk = LoadOrSliceSheet("Assets/Sprites/FantasiaArena/ArenaTigerAttackSheet.png", "ArenaTigerAtk", 17f / 189f);

        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        PlayerInventoryStatus25D inv = Object.FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        Transform champTf = arenaRoot.transform.Find("ArenaChampion_NPC");
        if (champTf == null)
        {
            GameObject keepRoot = FindRoot("FantasiaArenaKeepRoot");
            if (keepRoot != null) champTf = keepRoot.transform.Find("ArenaChampion_NPC");
        }
        CompanionNPC25D arenaChamp = champTf != null ? champTf.GetComponent<CompanionNPC25D>() : null;
        CompanionNPC25D darknessNpc = SetupDarknessArena.EnsureDarknessInScene(saveScene: false, silent: silent);

        Transform old = arenaRoot.transform.Find(NpcObjName);
        if (old != null) Object.DestroyImmediate(old.gameObject);

        GameObject go = new GameObject(NpcObjName);
        go.transform.SetParent(arenaRoot.transform, false);
        // Clear of brazier (27.0, 8.8), keep base, and ArenaGuard_2 patrol (y=10.0)
        Vector2 pos = arenaMap.GridToLocal(27.0f, 12.8f);
        go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one * 0.46f;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = rebeccaWalk[1][0];
        if (spriteMat != null) sr.sharedMaterial = spriteMat;

        ArenaLeaderRebeccaNPC25D rebecca = go.AddComponent<ArenaLeaderRebeccaNPC25D>();
        SerializedObject so = new SerializedObject(rebecca);
        so.FindProperty("spriteRenderer").objectReferenceValue = sr;
        if (player != null) so.FindProperty("playerTransform").objectReferenceValue = player.transform;
        if (inv != null) so.FindProperty("inventory").objectReferenceValue = inv;
        if (hud != null) so.FindProperty("hud").objectReferenceValue = hud;
        so.FindProperty("arenaMap").objectReferenceValue = arenaMap;
        if (arenaChamp != null) so.FindProperty("arenaChampionRef").objectReferenceValue = arenaChamp;
        if (spriteMat != null) so.FindProperty("spriteMaterial").objectReferenceValue = spriteMat;

        AssignSpriteArray(so.FindProperty("walkSE"), rebeccaWalk[0]);
        AssignSpriteArray(so.FindProperty("walkSW"), rebeccaWalk[1]);
        AssignSpriteArray(so.FindProperty("walkNE"), rebeccaWalk[2]);
        AssignSpriteArray(so.FindProperty("walkNW"), rebeccaWalk[3]);
        AssignSpriteArray(so.FindProperty("attackSE"), rebeccaAtk[0]);
        AssignSpriteArray(so.FindProperty("attackSW"), rebeccaAtk[1]);
        AssignSpriteArray(so.FindProperty("attackNE"), rebeccaAtk[2]);
        AssignSpriteArray(so.FindProperty("attackNW"), rebeccaAtk[3]);

        so.FindProperty("npcName").stringValue = "Rebecca";
        so.FindProperty("promptLabel").stringValue = "[E] Rebecca (Lãnh đạo)";
        so.FindProperty("interactRadius").floatValue = 1.45f;

        SerializedProperty lines = so.FindProperty("dialogueLines");
        lines.arraySize = 3;
        lines.GetArrayElementAtIndex(0).stringValue = "Rebecca: Chào mừng đến Đấu trường Hoàng gia! Ta là Rebecca, lãnh đạo kiêm người điều phối mọi trận đấu tại đây.";
        lines.GetArrayElementAtIndex(1).stringValue = "Rebecca: Chọn mục 'Sắp xếp trận đấu' để chọn đấu sĩ trong danh sách — ta sẽ đưa cả hai lên võ đài trung tâm ngay lập tức!";
        lines.GetArrayElementAtIndex(2).stringValue = "Rebecca: Nếu đủ bản lĩnh, ngươi cũng có thể trực tiếp thách đấu ta. Phần thưởng luôn tính bằng Vàng Fantasia (G) và EXP!";

        // Build registered Arena roster (only entries whose sheets exist)
        var entries = new List<ArenaLeaderRebeccaNPC25D.ArenaFighterEntry>
        {
            BuildEntry("rebecca", "Rebecca", "Lãnh đạo Đấu trường", 4, 185, 17, 2.05f, 1.18f, 1.08f, 9f, 14f, 0.46f, 280, 180, true, false, null, rebeccaWalk, rebeccaAtk)
        };
        if (HasValidFrames(champWalk) && HasValidFrames(champAtk))
            entries.Add(BuildEntry("arena_champion", "Nữ Hoàng Đấu Trường", "Quán quân bất bại", 4, 160, 15, 2.05f, 1.15f, 1.15f, 9f, 14f, 0.48f, 250, 150, false, true, arenaChamp, champWalk, champAtk));
        if (HasValidFrames(darkWalk) && HasValidFrames(darkAtk))
            entries.Add(BuildEntry("darkness", "Darkness", "Thập tự quân Đấu trường", 3, 240, 13, 1.92f, 1.16f, 1.24f, 9f, 13f, 0.46f, 210, 140, false, false, darknessNpc, darkWalk, darkAtk));
        if (HasValidFrames(boudicaWalk) && HasValidFrames(boudicaAtk))
            entries.Add(BuildEntry("boudica", "Boudica", "Nữ kiếm sĩ Rừng", 2, 105, 10, 1.95f, 1.02f, 1.22f, 9f, 13f, 0.44f, 110, 65, false, false, null, boudicaWalk, boudicaAtk));
        if (HasValidFrames(caveWarWalk) && HasValidFrames(caveWarAtk))
            entries.Add(BuildEntry("cave_warrior", "Chiến binh Hang động", "Đấu sĩ Song Rìu", 3, 135, 13, 2.00f, 1.08f, 1.16f, 9f, 13f, 0.43f, 160, 95, false, false, null, caveWarWalk, caveWarAtk));
        if (HasValidFrames(minoWalk) && HasValidFrames(minoAtk))
            entries.Add(BuildEntry("minotaur", "Nữ chiến binh Minotaur", "Chiến tướng Rìu Lớn", 3, 145, 14, 1.92f, 1.18f, 1.26f, 9f, 12f, 0.50f, 180, 110, false, false, null, minoWalk, minoAtk));
        if (HasValidFrames(gsWalk) && HasValidFrames(gsAtk))
            entries.Add(BuildEntry("goblin_slayer", "Goblin Slayer", "Thợ săn kỳ cựu", 4, 170, 16, 2.08f, 1.10f, 1.08f, 9f, 14f, 0.50f, 220, 135, false, false, null, gsWalk, gsAtk));
        if (HasValidFrames(gkWalk) && HasValidFrames(gkAtk))
            entries.Add(BuildEntry("goblin_king", "Vua Goblin", "Trùm Đấu trường", 5, 260, 20, 1.72f, 1.38f, 1.35f, 8f, 12f, 0.80f, 380, 260, false, false, null, gkWalk, gkAtk));
        if (HasValidFrames(tigerWalk) && HasValidFrames(tigerAtk))
            entries.Add(BuildEntry("arena_tiger", "Mãnh Hổ Đấu Trường", "Quái thú Hoàng gia", 4, 210, 19, 2.28f, 1.22f, 1.02f, 10f, 14f, 0.62f, 260, 170, false, false, null, tigerWalk, tigerAtk));

        SerializedProperty rosterProp = so.FindProperty("roster");
        rosterProp.arraySize = entries.Count;
        for (int i = 0; i < entries.Count; i++)
        {
            WriteFighterEntry(rosterProp.GetArrayElementAtIndex(i), entries[i]);
        }

        so.ApplyModifiedPropertiesWithoutUndo();
        rebecca.UpdateDepthSort();

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log($"[SetupArenaLeaderRebecca] Upgraded {NpcObjName} at (27.0, 12.8) with slash sheet and {entries.Count}-fighter Arena roster.");
    }

    private static ArenaLeaderRebeccaNPC25D.ArenaFighterEntry BuildEntry(
        string id, string displayName, string title, int stars, int maxHp, int atkDmg,
        float moveSpeed, float atkRange, float atkCd, float walkFps, float atkFps, float scale,
        int exp, int gold, bool isSelf, bool linkChamp, CompanionNPC25D liveNpc, Sprite[][] walk, Sprite[][] atk)
    {
        return new ArenaLeaderRebeccaNPC25D.ArenaFighterEntry
        {
            fighterId = id,
            displayName = displayName,
            title = title,
            difficultyStars = stars,
            maxHp = maxHp,
            attackDamage = atkDmg,
            moveSpeed = moveSpeed,
            attackRange = atkRange,
            attackCooldown = atkCd,
            walkFps = walkFps,
            attackFps = atkFps,
            scale = scale,
            firstWinExp = exp,
            firstWinGold = gold,
            isSelfRebecca = isSelf,
            linksToLiveArenaChampion = linkChamp,
            linkedLiveNpc = liveNpc,
            walkSE = walk[0], walkSW = walk[1], walkNE = walk[2], walkNW = walk[3],
            attackSE = atk[0], attackSW = atk[1], attackNE = atk[2], attackNW = atk[3]
        };
    }

    private static void WriteFighterEntry(SerializedProperty prop, ArenaLeaderRebeccaNPC25D.ArenaFighterEntry e)
    {
        prop.FindPropertyRelative("fighterId").stringValue = e.fighterId;
        prop.FindPropertyRelative("displayName").stringValue = e.displayName;
        prop.FindPropertyRelative("title").stringValue = e.title;
        prop.FindPropertyRelative("difficultyStars").intValue = e.difficultyStars;
        prop.FindPropertyRelative("maxHp").intValue = e.maxHp;
        prop.FindPropertyRelative("attackDamage").intValue = e.attackDamage;
        prop.FindPropertyRelative("moveSpeed").floatValue = e.moveSpeed;
        prop.FindPropertyRelative("attackRange").floatValue = e.attackRange;
        prop.FindPropertyRelative("attackCooldown").floatValue = e.attackCooldown;
        prop.FindPropertyRelative("walkFps").floatValue = e.walkFps;
        prop.FindPropertyRelative("attackFps").floatValue = e.attackFps;
        prop.FindPropertyRelative("scale").floatValue = e.scale;
        prop.FindPropertyRelative("firstWinExp").intValue = e.firstWinExp;
        prop.FindPropertyRelative("firstWinGold").intValue = e.firstWinGold;
        prop.FindPropertyRelative("isSelfRebecca").boolValue = e.isSelfRebecca;
        prop.FindPropertyRelative("linksToLiveArenaChampion").boolValue = e.linksToLiveArenaChampion;
        prop.FindPropertyRelative("linkedLiveNpc").objectReferenceValue = e.linkedLiveNpc;

        AssignSpriteArray(prop.FindPropertyRelative("walkSE"), e.walkSE);
        AssignSpriteArray(prop.FindPropertyRelative("walkSW"), e.walkSW);
        AssignSpriteArray(prop.FindPropertyRelative("walkNE"), e.walkNE);
        AssignSpriteArray(prop.FindPropertyRelative("walkNW"), e.walkNW);
        AssignSpriteArray(prop.FindPropertyRelative("attackSE"), e.attackSE);
        AssignSpriteArray(prop.FindPropertyRelative("attackSW"), e.attackSW);
        AssignSpriteArray(prop.FindPropertyRelative("attackNE"), e.attackNE);
        AssignSpriteArray(prop.FindPropertyRelative("attackNW"), e.attackNW);
    }

    private static bool HasValidFrames(Sprite[][] frames)
    {
        return frames != null && frames.Length == 4 && frames[0] != null && frames[0].Length > 0 && frames[0][0] != null;
    }

    private static Sprite[][] LoadOrSliceSheet(string assetPath, string namePrefix, float pivotY, bool forceReslice = false)
    {
        if (!File.Exists(assetPath)) return null;

        if (!forceReslice)
        {
            Sprite[][] existing = TryReadDirectionalSprites(assetPath);
            if (HasValidFrames(existing)) return existing;
        }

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

        return TryReadDirectionalSprites(assetPath);
    }

    private static Sprite[][] TryReadDirectionalSprites(string assetPath)
    {
        List<Sprite> all = AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>().ToList();
        if (all.Count < 32) return null;

        string[] dirNames = { "SE", "SW", "NE", "NW" };
        Sprite[][] result = new Sprite[4][];
        for (int r = 0; r < 4; r++)
        {
            result[r] = new Sprite[8];
            string marker = $"_{dirNames[r]}_";
            for (int f = 0; f < 8; f++)
            {
                string suffix = $"{marker}{f}";
                Sprite found = all.FirstOrDefault(s => s.name.EndsWith(suffix));
                if (found == null) return null;
                result[r][f] = found;
            }
        }
        return result;
    }

    private static void AssignSpriteArray(SerializedProperty prop, Sprite[] sprites)
    {
        if (sprites == null)
        {
            prop.arraySize = 0;
            return;
        }
        prop.arraySize = sprites.Length;
        for (int i = 0; i < sprites.Length; i++)
        {
            prop.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
        }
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
