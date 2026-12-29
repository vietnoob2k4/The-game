using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Slices the 6 Amazon Orc sprite sheets in Assets/Sprites/FantasiaAmazon/
/// (1344x756 RGBA, 8x4 isometric grid, cell 168x189, row order SW, SE, NE, NW)
/// and spawns 6 Chiến binh Orc Rừng + 4 Orc Giáp Sắt + 1 Boss Thủ lĩnh Orc Chùy
/// directly inside FantasiaAmazonRoot in SampleScene.unity.
/// </summary>
public static class SetupAmazonMonsters
{
    private const string MarkerPath = "Library/SetupAmazonMonsters_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string AmazonRootName = "FantasiaAmazonRoot";

    private const string WarriorWalkPath = "Assets/Sprites/FantasiaAmazon/AmazonOrcWarriorWalkSheet.png";
    private const string WarriorAtkPath  = "Assets/Sprites/FantasiaAmazon/AmazonOrcWarriorAttackSheet.png";
    private const string ArmoredWalkPath = "Assets/Sprites/FantasiaAmazon/AmazonOrcArmoredWalkSheet.png";
    private const string ArmoredAtkPath  = "Assets/Sprites/FantasiaAmazon/AmazonOrcArmoredAttackSheet.png";
    private const string BossWalkPath    = "Assets/Sprites/FantasiaAmazon/AmazonOrcBossWalkSheet.png";
    private const string BossAtkPath     = "Assets/Sprites/FantasiaAmazon/AmazonOrcBossAttackSheet.png";

    [MenuItem("Tools/Setup Amazon Orc Monsters")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    public static void RunSetup(bool silent)
    {
        string[] requiredPaths =
        {
            WarriorWalkPath, WarriorAtkPath,
            ArmoredWalkPath, ArmoredAtkPath,
            BossWalkPath, BossAtkPath,
        };
        foreach (string p in requiredPaths)
        {
            if (!File.Exists(p))
            {
                if (!silent) Debug.LogError($"[SetupAmazonMonsters] Missing sprite sheet: {p}");
                return;
            }
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        GameObject amazonRoot = FindRoot(AmazonRootName);
        if (amazonRoot == null)
        {
            if (!silent) Debug.LogWarning($"[SetupAmazonMonsters] Missing {AmazonRootName}; run Tools -> Setup Amazon Rainforest first.");
            return;
        }

        FantasiaAmazonMap25D amazonMap = amazonRoot.GetComponent<FantasiaAmazonMap25D>();
        if (amazonMap == null)
        {
            if (!silent) Debug.LogError($"[SetupAmazonMonsters] Missing FantasiaAmazonMap25D on {AmazonRootName}.");
            return;
        }

        bool prevActive = amazonRoot.activeSelf;

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        // Verified 1344x756 (8x4, cell 168x189): row 0=SW, 1=SE, 2=NE, 3=NW (Unity Y inverted)
        // All 6 normalized sheets have exact boot baseline at top-down y=179 -> Unity bottom-up pivot Y = 9/189.
        float[] rowRectY  = { 567f, 378f, 189f, 0f };
        float[] rowPivotY = { 9f / 189f, 9f / 189f, 9f / 189f, 9f / 189f };

        Sprite[][] warriorWalk = SliceOrcSheet(WarriorWalkPath, "AmazonOrcWarriorWalk", 120f, 8, 168f, 189f, rowRectY, rowPivotY);
        Sprite[][] warriorAtk  = SliceOrcSheet(WarriorAtkPath,  "AmazonOrcWarriorAtk",  120f, 8, 168f, 189f, rowRectY, rowPivotY);
        Sprite[][] armoredWalk = SliceOrcSheet(ArmoredWalkPath, "AmazonOrcArmoredWalk", 120f, 8, 168f, 189f, rowRectY, rowPivotY);
        Sprite[][] armoredAtk  = SliceOrcSheet(ArmoredAtkPath,  "AmazonOrcArmoredAtk",  120f, 8, 168f, 189f, rowRectY, rowPivotY);
        Sprite[][] bossWalk    = SliceOrcSheet(BossWalkPath,    "AmazonOrcBossWalk",    120f, 8, 168f, 189f, rowRectY, rowPivotY);
        Sprite[][] bossAtk     = SliceOrcSheet(BossAtkPath,     "AmazonOrcBossAtk",     120f, 8, 168f, 189f, rowRectY, rowPivotY);

        if (warriorWalk == null || warriorWalk[0][0] == null ||
            armoredWalk == null || armoredWalk[0][0] == null ||
            bossWalk == null || bossWalk[0][0] == null)
        {
            if (!silent) Debug.LogError("[SetupAmazonMonsters] Failed to slice one or more Amazon Orc sheets.");
            return;
        }

        // Remove previous Amazon Orc monsters so re-running is idempotent
        List<GameObject> toRemove = new List<GameObject>();
        for (int i = 0; i < amazonRoot.transform.childCount; i++)
        {
            Transform ch = amazonRoot.transform.GetChild(i);
            if (ch.name.StartsWith("AmazonOrc"))
                toRemove.Add(ch.gameObject);
        }
        foreach (GameObject g in toRemove) Object.DestroyImmediate(g);

        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        PlayerInventoryStatus25D inv = Object.FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        // All coordinates verified dry, walkable & 0.0% occluded against GeneratedAmazon props.
        // 6 Chiến binh Orc Rừng (regular patrol across north road, village/camp outskirts, west bridge & south trail)
        Vector2[] warriorSpots =
        {
            new Vector2(54f, 32f),
            new Vector2(40f, 30f),
            new Vector2(68f, 30f),
            new Vector2(24f, 42f),
            new Vector2(42f, 72f),
            new Vector2(82f, 44f),
        };

        for (int i = 0; i < warriorSpots.Length; i++)
        {
            SpawnOrcEnemy(
                name: $"AmazonOrcWarrior_{i + 1:00}",
                enemyName: "Chiến binh Orc Rừng",
                attackVerb: "bổ rìu",
                parent: amazonRoot.transform,
                localPos: amazonMap.GridToLocal(warriorSpots[i].x, warriorSpots[i].y),
                scale: 0.56f,
                isBoss: false,
                maxHp: 115,
                atkDmg: 16,
                expReward: 75,
                goldReward: 125,
                moveSpeed: 1.42f,
                patrolRadius: 2.1f,
                aggroRadius: 3.9f,
                leashRadius: 7.2f,
                biteRadius: 0.82f,
                biteCooldown: 1.30f,
                respawnMin: 20f,
                respawnMax: 0f,
                walkFrames: warriorWalk,
                atkFrames: warriorAtk,
                player: player,
                inv: inv,
                hud: hud,
                spriteMat: spriteMat);
        }

        // 4 Orc Giáp Sắt (elite armored guards defending bridges & Sun Temple approaches)
        Vector2[] armoredSpots =
        {
            new Vector2(54f, 64f),
            new Vector2(82f, 64f),
            new Vector2(62f, 79f),
            new Vector2(78f, 68f),
        };

        for (int i = 0; i < armoredSpots.Length; i++)
        {
            SpawnOrcEnemy(
                name: $"AmazonOrcArmored_{i + 1:00}",
                enemyName: "Orc Giáp Sắt",
                attackVerb: "giáng rìu sắt",
                parent: amazonRoot.transform,
                localPos: amazonMap.GridToLocal(armoredSpots[i].x, armoredSpots[i].y),
                scale: 0.62f,
                isBoss: false,
                maxHp: 175,
                atkDmg: 21,
                expReward: 115,
                goldReward: 195,
                moveSpeed: 1.36f,
                patrolRadius: 1.9f,
                aggroRadius: 4.1f,
                leashRadius: 7.6f,
                biteRadius: 0.88f,
                biteCooldown: 1.38f,
                respawnMin: 30f,
                respawnMax: 0f,
                walkFrames: armoredWalk,
                atkFrames: armoredAtk,
                player: player,
                inv: inv,
                hud: hud,
                spriteMat: spriteMat);
        }

        // 1 Boss Thủ lĩnh Orc Chùy commanding the grand Sun Temple plaza framed by flaming braziers
        SpawnOrcEnemy(
            name: "AmazonOrcBoss",
            enemyName: "Thủ lĩnh Orc Chùy",
            attackVerb: "nện chùy gai",
            parent: amazonRoot.transform,
            localPos: amazonMap.GridToLocal(78f, 86f),
            scale: 0.78f,
            isBoss: true,
            maxHp: 360,
            atkDmg: 27,
            expReward: 320,
            goldReward: 650,
            moveSpeed: 1.50f,
            patrolRadius: 2.2f,
            aggroRadius: 4.6f,
            leashRadius: 8.5f,
            biteRadius: 1.04f,
            biteCooldown: 1.28f,
            respawnMin: 180f,
            respawnMax: 300f,
            walkFrames: bossWalk,
            atkFrames: bossAtk,
            player: player,
            inv: inv,
            hud: hud,
            spriteMat: spriteMat);

        amazonRoot.SetActive(prevActive);
        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[SetupAmazonMonsters] Spawned 6 Chiến binh Orc Rừng + 4 Orc Giáp Sắt + 1 Boss Thủ lĩnh Orc Chùy in FantasiaAmazonRoot.");
    }

    private static void SpawnOrcEnemy(
        string name,
        string enemyName,
        string attackVerb,
        Transform parent,
        Vector2 localPos,
        float scale,
        bool isBoss,
        int maxHp,
        int atkDmg,
        int expReward,
        int goldReward,
        float moveSpeed,
        float patrolRadius,
        float aggroRadius,
        float leashRadius,
        float biteRadius,
        float biteCooldown,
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
        sr.sprite = walkFrames[0][0]; // SW idle frame facing front-left
        if (spriteMat != null) sr.sharedMaterial = spriteMat;
        sr.color = Color.white;

        WolfEnemy25D e = go.AddComponent<WolfEnemy25D>();
        SerializedObject so = new SerializedObject(e);
        so.FindProperty("spriteRenderer").objectReferenceValue = sr;
        if (player != null) so.FindProperty("playerTransform").objectReferenceValue = player.transform;
        if (inv != null) so.FindProperty("inventory").objectReferenceValue = inv;
        if (hud != null) so.FindProperty("hud").objectReferenceValue = hud;
        so.FindProperty("enemyName").stringValue = enemyName;
        so.FindProperty("attackVerb").stringValue = attackVerb;
        so.FindProperty("isBoss").boolValue = isBoss;
        so.FindProperty("maxHp").intValue = maxHp;
        so.FindProperty("attackDamage").intValue = atkDmg;
        so.FindProperty("expReward").intValue = expReward;
        so.FindProperty("goldReward").intValue = goldReward;
        so.FindProperty("respawnSeconds").floatValue = respawnMin;
        so.FindProperty("respawnMaxSeconds").floatValue = respawnMax;
        so.FindProperty("moveSpeed").floatValue = moveSpeed;
        so.FindProperty("patrolRadius").floatValue = patrolRadius;
        so.FindProperty("aggroRadius").floatValue = aggroRadius;
        so.FindProperty("leashRadius").floatValue = leashRadius;
        so.FindProperty("biteRadius").floatValue = biteRadius;
        so.FindProperty("biteCooldown").floatValue = biteCooldown;
        so.FindProperty("fps").floatValue = isBoss ? 8.5f : 9.2f;
        so.FindProperty("attackFps").floatValue = isBoss ? 12.5f : 13f;

        // Verified sheet row order: [0]=SW, [1]=SE, [2]=NE, [3]=NW
        AssignSpriteArray(so.FindProperty("framesSW"), walkFrames[0]);
        AssignSpriteArray(so.FindProperty("framesSE"), walkFrames[1]);
        AssignSpriteArray(so.FindProperty("framesNE"), walkFrames[2]);
        AssignSpriteArray(so.FindProperty("framesNW"), walkFrames[3]);

        if (atkFrames != null && atkFrames.Length >= 4 && atkFrames[0].Length > 0)
        {
            AssignSpriteArray(so.FindProperty("attackSW"), atkFrames[0]);
            AssignSpriteArray(so.FindProperty("attackSE"), atkFrames[1]);
            AssignSpriteArray(so.FindProperty("attackNE"), atkFrames[2]);
            AssignSpriteArray(so.FindProperty("attackNW"), atkFrames[3]);
        }

        so.ApplyModifiedPropertiesWithoutUndo();
        e.UpdateDepthSort();
    }

    private static Sprite[][] SliceOrcSheet(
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

        string[] dirNames = { "SW", "SE", "NE", "NW" };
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
