using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Slices the 4 Minotaur sprite sheets (1344x756 RGBA, 8x4, cell 168x189, row order SW, SE, NE, NW),
/// builds the 56x56 Minotaur Labyrinth Cave ("Hang Minotaur") in FantasiaMinotaurCaveRoot,
/// spawns 6 Quái Minotaur + 1 Boss Minotaur 4 Tay, adds the mossy cave entrance to FantasiaAmazonMap25D,
/// and wires ZoneTransitionManager25D.
/// </summary>
public static class SetupMinotaurCave
{
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string McFolder = "Assets/Sprites/FantasiaMinotaurCave";
    private const string McRootName = "FantasiaMinotaurCaveRoot";

    private const string EntrancePath = McFolder + "/minotaur_cave_entrance.png";
    private const string Floor0Path   = McFolder + "/minotaur_cave_floor_00.png";
    private const string Floor1Path   = McFolder + "/minotaur_cave_floor_01.png";
    private const string Floor2Path   = McFolder + "/minotaur_cave_floor_02.png";
    private const string PathTilePath = McFolder + "/minotaur_cave_path.png";
    private const string ChasmPath    = McFolder + "/minotaur_cave_chasm.png";
    private const string PillarPath   = McFolder + "/minotaur_cave_pillar.png";

    private const string MinoWalkPath = McFolder + "/MinotaurWalkSheet.png";
    private const string MinoAtkPath  = McFolder + "/MinotaurAttackSheet.png";
    private const string BossWalkPath = McFolder + "/MinotaurFourArmBossWalkSheet.png";
    private const string BossAtkPath  = McFolder + "/MinotaurFourArmBossAttackSheet.png";

    [MenuItem("Tools/Setup Minotaur Cave (Hang Minotaur)")]
    public static void MenuRunSetup() => RunSetup(forceOpenScene: false);

    public static void RunBatch() => RunSetup(forceOpenScene: true);

    public static void RunSetup(bool forceOpenScene)
    {
        if (!Directory.Exists(McFolder))
        {
            Debug.LogError($"[SetupMinotaurCave] Missing folder: {McFolder}");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (forceOpenScene || activeScene.path != TargetScenePath)
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        Sprite entranceSp = ConfigureSingle(EntrancePath, 100f, new Vector2(0.5f, 0.14f));
        Sprite f0         = ConfigureSingle(Floor0Path, 100f, new Vector2(0.5f, 0.5f));
        Sprite f1         = ConfigureSingle(Floor1Path, 100f, new Vector2(0.5f, 0.5f));
        Sprite f2         = ConfigureSingle(Floor2Path, 100f, new Vector2(0.5f, 0.5f));
        Sprite pathSp     = ConfigureSingle(PathTilePath, 100f, new Vector2(0.5f, 0.5f));
        Sprite chasmSp    = ConfigureSingle(ChasmPath, 100f, new Vector2(0.5f, 0.5f));
        Sprite pillarSp   = ConfigureSingle(PillarPath, 100f, new Vector2(0.5f, 0.08f));

        // Verified 1344x756 (8x4, cell 168x189): row order SW, SE, NE, NW, hoof baseline y=179 -> pivotY=9/189
        float[] rowRectY  = { 567f, 378f, 189f, 0f };
        float[] rowPivotY = { 9f / 189f, 9f / 189f, 9f / 189f, 9f / 189f };
        Sprite[][] minoWalk = SliceSheet(MinoWalkPath, "MinotaurWalk", 120f, 8, 168f, 189f, rowRectY, rowPivotY);
        Sprite[][] minoAtk  = SliceSheet(MinoAtkPath,  "MinotaurAtk",  120f, 8, 168f, 189f, rowRectY, rowPivotY);
        Sprite[][] bossWalk = SliceSheet(BossWalkPath, "MinotaurBoss4ArmWalk", 120f, 8, 168f, 189f, rowRectY, rowPivotY);
        Sprite[][] bossAtk  = SliceSheet(BossAtkPath,  "MinotaurBoss4ArmAtk",  120f, 8, 168f, 189f, rowRectY, rowPivotY);

        if (entranceSp == null || f0 == null || minoWalk == null || minoWalk[0][0] == null || bossWalk == null || bossWalk[0][0] == null)
        {
            Debug.LogError("[SetupMinotaurCave] Failed to load or slice Minotaur Cave sprites.");
            return;
        }

        Sprite basaltSp   = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaDemonRealm/demon_prop_basalt.png");
        Sprite brazierSp  = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaArena/arena_prop_brazier.png");
        Sprite chestSp    = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaCave/Base/cb_chest.png");
        Sprite mossRockSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaAmazon/amazon_moss_rock.png");
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        ZoneTransitionManager25D zm = Object.FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        CameraFollow25D camFollow = Object.FindAnyObjectByType<CameraFollow25D>(FindObjectsInactive.Include);
        FantasiaAmazonMap25D amazonMap = Object.FindAnyObjectByType<FantasiaAmazonMap25D>(FindObjectsInactive.Include);
        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        PlayerInventoryStatus25D inv = Object.FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);

        GameObject oldRoot = FindRoot(McRootName);
        if (oldRoot != null) Object.DestroyImmediate(oldRoot);

        GameObject mcRoot = new GameObject(McRootName);
        mcRoot.transform.position = Vector3.zero;
        if (camFollow != null) mcRoot.transform.rotation = camFollow.transform.rotation;
        else if (amazonMap != null) mcRoot.transform.rotation = amazonMap.transform.rotation;
        mcRoot.AddComponent<Billboard25D>();

        FantasiaMinotaurCaveMap25D mcMap = mcRoot.AddComponent<FantasiaMinotaurCaveMap25D>();
        SerializedObject mSo = new SerializedObject(mcMap);
        mSo.FindProperty("spriteMaterial").objectReferenceValue = spriteMat;
        AssignArray(mSo.FindProperty("floorSprites"), new[] { f0, f1, f2 }.Where(s => s != null).ToArray());
        mSo.FindProperty("pathSprite").objectReferenceValue = pathSp;
        mSo.FindProperty("chasmSprite").objectReferenceValue = chasmSp;
        mSo.FindProperty("exitCaveSprite").objectReferenceValue = entranceSp;
        mSo.FindProperty("basaltSprite").objectReferenceValue = basaltSp;
        mSo.FindProperty("pillarSprite").objectReferenceValue = pillarSp;
        mSo.FindProperty("brazierSprite").objectReferenceValue = brazierSp;
        mSo.FindProperty("chestSprite").objectReferenceValue = chestSp;
        mSo.FindProperty("mossRockSprite").objectReferenceValue = mossRockSp;
        mSo.ApplyModifiedPropertiesWithoutUndo();

        // Build terrain & props so occlusion can be verified immediately (and keeps scene ready)
        mcMap.BuildMinotaurCave();

        // Spawn 6 regular Minotaurs in open labyrinth arena clearings (0% occlusion!)
        Vector2[] minoSpots =
        {
            new Vector2(21f, 31f),
            new Vector2(36f, 34f),
            new Vector2(16f, 26f),
            new Vector2(40f, 26f),
            new Vector2(20f, 22f),
            new Vector2(36f, 22f),
        };
        for (int i = 0; i < minoSpots.Length; i++)
        {
            SpawnEnemy(
                name: $"Minotaur_{i + 1:00}",
                enemyName: "Quái Minotaur",
                attackVerb: "bổ song rìu",
                isBoss: false,
                parent: mcRoot.transform,
                localPos: mcMap.GridToLocal(minoSpots[i].x, minoSpots[i].y),
                scale: 0.64f,
                maxHp: 215,
                atkDmg: 24,
                expReward: 150,
                goldReward: 240,
                moveSpeed: 1.48f,
                patrolR: 2.0f,
                aggroR: 4.3f,
                leashR: 8.2f,
                biteR: 1.02f,
                biteCd: 1.32f,
                respMin: 25f,
                respMax: 0f,
                walk: minoWalk,
                atk: minoAtk,
                player: player,
                inv: inv,
                hud: hud,
                spriteMat: spriteMat);
        }

        // Spawn 1 towering 4-armed Boss "Minotaur 4 Tay" inside the grand northern Boss Sanctum!
        SpawnEnemy(
            name: "MinotaurFourArm_Boss",
            enemyName: "Minotaur 4 Tay",
            attackVerb: "chém tứ rìu",
            isBoss: true,
            parent: mcRoot.transform,
            localPos: mcMap.GridToLocal(28f, 17.5f),
            scale: 0.86f,
            maxHp: 560,
            atkDmg: 34,
            expReward: 520,
            goldReward: 980,
            moveSpeed: 1.56f,
            patrolR: 2.2f,
            aggroR: 5.2f,
            leashR: 9.2f,
            biteR: 1.24f,
            biteCd: 1.30f,
            respMin: 180f,
            respMax: 300f,
            walk: bossWalk,
            atk: bossAtk,
            player: player,
            inv: inv,
            hud: hud,
            spriteMat: spriteMat);

        // Keep root inactive on disk
        mcRoot.SetActive(false);

        // Wire mossy Minotaur cave entrance sprite onto FantasiaAmazonMap25D & refresh GeneratedAmazon only
        // (Preserves all direct child NPCs/Orcs/CentaurGuard/TP_Fantasia_Amazon untouched!)
        if (amazonMap != null)
        {
            bool prevAmazonActive = amazonMap.gameObject.activeSelf;
            SerializedObject aSo = new SerializedObject(amazonMap);
            aSo.FindProperty("minotaurCaveEntranceSprite").objectReferenceValue = entranceSp;
            aSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(amazonMap);
            amazonMap.BuildAmazon();
            amazonMap.gameObject.SetActive(prevAmazonActive);
        }

        // Wire ZoneTransitionManager25D
        if (zm != null)
        {
            SerializedObject zmSo = new SerializedObject(zm);
            zmSo.FindProperty("fantasiaMinotaurCaveRoot").objectReferenceValue = mcRoot;
            zmSo.FindProperty("fantasiaMinotaurCaveMap").objectReferenceValue = mcMap;
            zmSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(zm);
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);
        Debug.Log($"[SetupMinotaurCave] Built 56x56 {McRootName} with 6 Quái Minotaur + 1 Boss Minotaur 4 Tay and wired Amazon cave entrance.");
    }

    private static void SpawnEnemy(
        string name, string enemyName, string attackVerb, bool isBoss,
        Transform parent, Vector2 localPos, float scale,
        int maxHp, int atkDmg, int expReward, int goldReward,
        float moveSpeed, float patrolR, float aggroR, float leashR,
        float biteR, float biteCd, float respMin, float respMax,
        Sprite[][] walk, Sprite[][] atk,
        PlayerMover25D player, PlayerInventoryStatus25D inv, GameHUD25D hud, Material spriteMat)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);
        go.transform.localScale = Vector3.one * scale;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = walk[0][0]; // SW facing player entering from south
        if (spriteMat != null) sr.sharedMaterial = spriteMat;
        sr.color = Color.white;

        WolfEnemy25D e = go.AddComponent<WolfEnemy25D>();
        SerializedObject so = new SerializedObject(e);
        so.FindProperty("spriteRenderer").objectReferenceValue = sr;
        if (player != null) so.FindProperty("playerTransform").objectReferenceValue = player.transform;
        if (inv != null) so.FindProperty("inventory").objectReferenceValue = inv;
        if (hud != null) so.FindProperty("hud").objectReferenceValue = hud;

        // Verified sheet row order: [0]=SW, [1]=SE, [2]=NE, [3]=NW
        AssignArray(so.FindProperty("framesSW"), walk[0]);
        AssignArray(so.FindProperty("framesSE"), walk[1]);
        AssignArray(so.FindProperty("framesNE"), walk[2]);
        AssignArray(so.FindProperty("framesNW"), walk[3]);
        AssignArray(so.FindProperty("attackSW"), atk[0]);
        AssignArray(so.FindProperty("attackSE"), atk[1]);
        AssignArray(so.FindProperty("attackNE"), atk[2]);
        AssignArray(so.FindProperty("attackNW"), atk[3]);

        so.FindProperty("enemyName").stringValue = enemyName;
        so.FindProperty("attackVerb").stringValue = attackVerb;
        so.FindProperty("isBoss").boolValue = isBoss;
        so.FindProperty("maxHp").intValue = maxHp;
        so.FindProperty("attackDamage").intValue = atkDmg;
        so.FindProperty("expReward").intValue = expReward;
        so.FindProperty("goldReward").intValue = goldReward;
        so.FindProperty("moveSpeed").floatValue = moveSpeed;
        so.FindProperty("patrolRadius").floatValue = patrolR;
        so.FindProperty("aggroRadius").floatValue = aggroR;
        so.FindProperty("leashRadius").floatValue = leashR;
        so.FindProperty("biteRadius").floatValue = biteR;
        so.FindProperty("biteCooldown").floatValue = biteCd;
        so.FindProperty("respawnSeconds").floatValue = respMin;
        so.FindProperty("respawnMaxSeconds").floatValue = respMax;
        so.FindProperty("fps").floatValue = isBoss ? 8.5f : 9.2f;
        so.FindProperty("attackFps").floatValue = isBoss ? 12.5f : 13.0f;

        so.ApplyModifiedPropertiesWithoutUndo();
        e.UpdateDepthSort();
    }

    private static Sprite ConfigureSingle(string assetPath, float ppu, Vector2 pivot)
    {
        if (!File.Exists(assetPath)) return null;
        TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (imp != null)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = ppu;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.filterMode = FilterMode.Bilinear;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            TextureImporterSettings st = new TextureImporterSettings();
            imp.ReadTextureSettings(st);
            st.spriteAlignment = (int)SpriteAlignment.Custom;
            st.spritePivot = pivot;
            imp.SetTextureSettings(st);
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private static Sprite[][] SliceSheet(
        string assetPath, string namePrefix, float ppu, int frameCount,
        float cellW, float cellH, float[] rowRectY, float[] rowPivotY)
    {
        TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (imp == null) return null;

        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Multiple;
        imp.spritePixelsPerUnit = ppu;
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
        imp.SaveAndReimport();

        Dictionary<string, Sprite> byName = AssetDatabase.LoadAllAssetsAtPath(assetPath)
            .OfType<Sprite>()
            .ToDictionary(s => s.name, s => s);

        Sprite[][] result = new Sprite[4][];
        for (int r = 0; r < 4; r++)
        {
            result[r] = new Sprite[frameCount];
            for (int f = 0; f < frameCount; f++)
                byName.TryGetValue($"{namePrefix}_{dirNames[r]}_{f}", out result[r][f]);
        }
        return result;
    }

    private static void AssignArray(SerializedProperty prop, Sprite[] sprites)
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
