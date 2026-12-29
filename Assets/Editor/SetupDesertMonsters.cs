using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Slices Assets/Sprites/FantasiaDesert/CactusMonsterWalkSheet.png and
/// CactusMonsterAttackSheet.png (8x4 isometric grid: SE, SW, NE, NW) and spawns
/// 6 roaming Quái Xương Rồng + 1 Boss Vua Xương Rồng inside FantasiaDesertRoot.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupDesertMonsters
{
    private const string MarkerPath = "Library/SetupDesertMonsters_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string DesertRootName = "FantasiaDesertRoot";
    private const string WalkSheetPath = "Assets/Sprites/FantasiaDesert/CactusMonsterWalkSheet.png";
    private const string AttackSheetPath = "Assets/Sprites/FantasiaDesert/CactusMonsterAttackSheet.png";

    [MenuItem("Tools/Setup Desert Cactus Monsters")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    public static void RunSetup(bool silent)
    {
        if (!File.Exists(WalkSheetPath) || !File.Exists(AttackSheetPath))
        {
            if (!silent) Debug.LogError($"[SetupDesertMonsters] Missing sprite sheets in Assets/Sprites/FantasiaDesert/.");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        GameObject desertRoot = FindRoot(DesertRootName);
        if (desertRoot == null)
        {
            if (!silent) Debug.LogWarning($"[SetupDesertMonsters] Missing {DesertRootName}; run Tools -> Setup Desert Realm (84x84) first.");
            return;
        }

        FantasiaDesertMap25D desertMap = desertRoot.GetComponent<FantasiaDesertMap25D>();
        if (desertMap == null)
        {
            if (!silent) Debug.LogError($"[SetupDesertMonsters] Missing FantasiaDesertMap25D on {DesertRootName}.");
            return;
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        // Standard 1344x756 (8x4, cell 168x189): row 0=SE, 1=SW, 2=NE, 3=NW (Unity Y inverted)
        float[] rowRectY = { 567f, 378f, 189f, 0f };
        float[] rowPivotY = { 6f / 189f, 4f / 189f, 6f / 189f, 5f / 189f };

        Sprite[][] walkFrames = SliceCharacterGridSheet(
            WalkSheetPath, "CactusMonsterWalk", 120f, 8, 168f, 189f, rowRectY, rowPivotY);
        Sprite[][] atkFrames = SliceCharacterGridSheet(
            AttackSheetPath, "CactusMonsterAtk", 120f, 8, 168f, 189f, rowRectY, rowPivotY);

        if (walkFrames == null || walkFrames[0] == null || walkFrames[0].Length == 0)
        {
            if (!silent) Debug.LogError("[SetupDesertMonsters] Failed to slice CactusMonsterWalkSheet.png.");
            return;
        }

        // Remove previous cactus monsters so re-running is idempotent
        List<GameObject> toRemove = new List<GameObject>();
        for (int i = 0; i < desertRoot.transform.childCount; i++)
        {
            Transform ch = desertRoot.transform.GetChild(i);
            if (ch.name.StartsWith("CactusMonster_") || ch.name == "CactusKing_Boss")
                toRemove.Add(ch.gameObject);
        }
        foreach (GameObject g in toRemove) Object.DestroyImmediate(g);

        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        PlayerInventoryStatus25D inv = Object.FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        // 6 roaming Cactus Monsters on open desert dunes (safe away from entry gate, road, tents, oasis, pyramid)
        Vector2[] spots =
        {
            new Vector2(32f, 22f),
            new Vector2(48f, 24f),
            new Vector2(58f, 52f),
            new Vector2(68f, 62f),
            new Vector2(28f, 70f),
            new Vector2(44f, 72f),
        };

        for (int i = 0; i < spots.Length; i++)
        {
            SpawnCactusEnemy(
                name: $"CactusMonster_{i + 1:00}",
                enemyName: "Quái Xương Rồng",
                parent: desertRoot.transform,
                localPos: desertMap.GridToLocal(spots[i].x, spots[i].y),
                scale: 0.56f,
                isBoss: false,
                maxHp: 95,
                atkDmg: 15,
                expReward: 65,
                goldReward: 110,
                moveSpeed: 1.38f,
                respawnMin: 20f,
                respawnMax: 0f,
                walkFrames: walkFrames,
                atkFrames: atkFrames,
                player: player,
                inv: inv,
                hud: hud,
                spriteMat: spriteMat);
        }

        // 1 Boss Vua Xương Rồng guarding the eastern dune flank of the Great Pyramid
        SpawnCactusEnemy(
            name: "CactusKing_Boss",
            enemyName: "Vua Xương Rồng",
            parent: desertRoot.transform,
            localPos: desertMap.GridToLocal(72f, 36f),
            scale: 0.72f,
            isBoss: true,
            maxHp: 280,
            atkDmg: 22,
            expReward: 240,
            goldReward: 480,
            moveSpeed: 1.52f,
            respawnMin: 180f,
            respawnMax: 300f,
            walkFrames: walkFrames,
            atkFrames: atkFrames,
            player: player,
            inv: inv,
            hud: hud,
            spriteMat: spriteMat);

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);
        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[SetupDesertMonsters] Spawned 6 Quái Xương Rồng + 1 Boss Vua Xương Rồng in FantasiaDesertRoot.");
    }

    private static void SpawnCactusEnemy(
        string name,
        string enemyName,
        Transform parent,
        Vector2 localPos,
        float scale,
        bool isBoss,
        int maxHp,
        int atkDmg,
        int expReward,
        int goldReward,
        float moveSpeed,
        float respawnMin,
        float respawnMax,
        Sprite[][] walkFrames,
        Sprite[][] atkFrames,
        PlayerMover25D player,
        PlayerInventoryStatus25D inv,
        GameHUD25D hud,
        Material spriteMat)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);
        go.transform.localScale = Vector3.one * scale;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = walkFrames[0][0];
        if (spriteMat != null) sr.sharedMaterial = spriteMat;
        if (isBoss) sr.color = new Color(1.0f, 0.90f, 0.72f, 1f); // Subtle golden desert-king aura tint

        WolfEnemy25D e = go.AddComponent<WolfEnemy25D>();
        SerializedObject so = new SerializedObject(e);
        so.FindProperty("spriteRenderer").objectReferenceValue = sr;
        if (player != null) so.FindProperty("playerTransform").objectReferenceValue = player.transform;
        if (inv != null) so.FindProperty("inventory").objectReferenceValue = inv;
        if (hud != null) so.FindProperty("hud").objectReferenceValue = hud;
        so.FindProperty("enemyName").stringValue = enemyName;
        so.FindProperty("attackVerb").stringValue = isBoss ? "giáng đấm gai" : "đấm gai";
        so.FindProperty("isBoss").boolValue = isBoss;
        so.FindProperty("maxHp").intValue = maxHp;
        so.FindProperty("attackDamage").intValue = atkDmg;
        so.FindProperty("expReward").intValue = expReward;
        so.FindProperty("goldReward").intValue = goldReward;
        so.FindProperty("respawnSeconds").floatValue = respawnMin;
        so.FindProperty("respawnMaxSeconds").floatValue = respawnMax;
        so.FindProperty("moveSpeed").floatValue = moveSpeed;
        so.FindProperty("patrolRadius").floatValue = isBoss ? 2.4f : 2.0f;
        so.FindProperty("aggroRadius").floatValue = isBoss ? 4.4f : 3.8f;
        so.FindProperty("leashRadius").floatValue = isBoss ? 8.2f : 7.0f;
        so.FindProperty("biteRadius").floatValue = isBoss ? 0.98f : 0.80f;
        so.FindProperty("biteCooldown").floatValue = isBoss ? 1.25f : 1.35f;
        so.FindProperty("fps").floatValue = isBoss ? 8.5f : 9f;
        so.FindProperty("attackFps").floatValue = 13f;

        AssignSpriteArray(so.FindProperty("framesSE"), walkFrames[0]);
        AssignSpriteArray(so.FindProperty("framesSW"), walkFrames[1]);
        AssignSpriteArray(so.FindProperty("framesNE"), walkFrames[2]);
        AssignSpriteArray(so.FindProperty("framesNW"), walkFrames[3]);

        if (atkFrames != null && atkFrames.Length >= 4 && atkFrames[0].Length > 0)
        {
            AssignSpriteArray(so.FindProperty("attackSE"), atkFrames[0]);
            AssignSpriteArray(so.FindProperty("attackSW"), atkFrames[1]);
            AssignSpriteArray(so.FindProperty("attackNE"), atkFrames[2]);
            AssignSpriteArray(so.FindProperty("attackNW"), atkFrames[3]);
        }

        so.ApplyModifiedPropertiesWithoutUndo();
        e.UpdateDepthSort();
    }

    private static Sprite[][] SliceCharacterGridSheet(
        string assetPath,
        string namePrefix,
        float ppu,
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
                rects.Add(new SpriteRect
                {
                    name = $"{namePrefix}_{dirNames[r]}_{f}",
                    rect = new Rect(f * cellW, rowRectY[r], cellW, cellH),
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
            prop.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
    }

    private static GameObject FindRoot(string targetName)
    {
        Scene scene = SceneManager.GetActiveScene();
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.name == targetName) return root;
        return null;
    }
}
