using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Slices RedDragonWalkSheet.png & RedDragonAttackSheet.png (8x4: SE, SW, NE, NW),
/// builds the 56x56 Volcanic Dragon Lair ("Hang Rồng") in FantasiaDragonCaveRoot,
/// wires the East corner cave entrance in FantasiaForestMap25D, spawns 4 Red Dragon enemies
/// (including Boss "Hỏa Long Chúa"), and wires ZoneTransitionManager25D.
/// </summary>
public static class SetupDragonCave
{
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string DcFolder = "Assets/Sprites/FantasiaDragonCave";
    private const string DcRootName = "FantasiaDragonCaveRoot";
    private const string WalkSheetPath = "Assets/Sprites/FantasiaDragonCave/RedDragonWalkSheet.png";
    private const string AtkSheetPath = "Assets/Sprites/FantasiaDragonCave/RedDragonAttackSheet.png";
    private const string CaveEntrancePath = "Assets/Sprites/FantasiaDragonCave/dragon_cave_entrance.png";

    [MenuItem("Tools/Setup Dragon Cave (Hang Rong)")]
    public static void MenuRunSetup() => RunSetup(forceOpenScene: false);

    public static void RunBatch() => RunSetup(forceOpenScene: true);

    private static void RunSetup(bool forceOpenScene)
    {
        if (!Directory.Exists(DcFolder))
        {
            Debug.LogError($"[SetupDragonCave] Missing folder: {DcFolder}");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (forceOpenScene || activeScene.path != TargetScenePath)
        {
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        Sprite entranceSp = ConfigureSingle(CaveEntrancePath, new Vector2(0.5f, 0.14f));
        Sprite[][] walk = SliceSheet(WalkSheetPath, "RedDragonWalk", 16f / 189f);
        Sprite[][] atk = SliceSheet(AtkSheetPath, "RedDragonAtk", 16f / 189f);
        if (entranceSp == null || walk == null || atk == null || walk[0][0] == null || atk[0][0] == null)
        {
            Debug.LogError("[SetupDragonCave] Missing dragon sheets or cave entrance sprite.");
            return;
        }

        Sprite f0 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaDemonRealm/demon_floor_00.png");
        Sprite f1 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaDemonRealm/demon_floor_01.png");
        Sprite f2 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaDemonRealm/demon_floor_02.png");
        Sprite lavaSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaDemonRealm/demon_lava_00.png");
        Sprite basaltSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaDemonRealm/demon_prop_basalt.png");
        Sprite crystalSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaDemonRealm/demon_prop_crystal.png");
        Sprite brazierSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaDemonRealm/demon_prop_brazier.png");
        Sprite chestSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaCave/Base/cb_chest.png");
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        ZoneTransitionManager25D zm = Object.FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        CameraFollow25D camFollow = Object.FindAnyObjectByType<CameraFollow25D>(FindObjectsInactive.Include);
        FantasiaForestMap25D forestMap = Object.FindAnyObjectByType<FantasiaForestMap25D>(FindObjectsInactive.Include);
        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        PlayerInventoryStatus25D inv = Object.FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);

        GameObject oldRoot = FindRoot(DcRootName);
        if (oldRoot != null) Object.DestroyImmediate(oldRoot);

        GameObject dcRoot = new GameObject(DcRootName);
        dcRoot.transform.position = Vector3.zero;
        if (camFollow != null) dcRoot.transform.rotation = camFollow.transform.rotation;
        else if (forestMap != null) dcRoot.transform.rotation = forestMap.transform.rotation;
        dcRoot.AddComponent<Billboard25D>();

        FantasiaDragonCaveMap25D dcMap = dcRoot.AddComponent<FantasiaDragonCaveMap25D>();
        SerializedObject dSo = new SerializedObject(dcMap);
        dSo.FindProperty("spriteMaterial").objectReferenceValue = spriteMat;
        AssignArray(dSo.FindProperty("floorSprites"), new[] { f0, f1, f2 }.Where(s => s != null).ToArray());
        dSo.FindProperty("lavaSprite").objectReferenceValue = lavaSp;
        dSo.FindProperty("exitCaveSprite").objectReferenceValue = entranceSp;
        dSo.FindProperty("basaltSprite").objectReferenceValue = basaltSp;
        dSo.FindProperty("crystalSprite").objectReferenceValue = crystalSp;
        dSo.FindProperty("brazierSprite").objectReferenceValue = brazierSp;
        dSo.FindProperty("chestSprite").objectReferenceValue = chestSp;
        dSo.ApplyModifiedPropertiesWithoutUndo();

        // Spawn 4 Red Dragon enemies (including Boss Hỏa Long Chúa) cleanly in open arenas!
        var dragonSpecs = new (string objName, string enemyName, bool isBoss, float gx, float gy, float scale, int maxHp, int atkDmg, int exp, int gold, float speed, float patrolR, float aggroR, float biteR, float biteCd, float respMin, float respMax)[]
        {
            ("DragonBoss_HoaLongChua", "Hỏa Long Chúa",     true,  28.0f, 18.0f, 0.88f, 480, 32, 650, 450, 1.50f, 2.2f, 4.8f, 1.45f, 1.45f, 180f, 300f),
            ("RedDragon_1",            "Hỏa Long Non",      false, 18.5f, 29.0f, 0.58f, 180, 18, 210, 160, 1.65f, 2.0f, 3.8f, 1.12f, 1.30f, 22f,  0f),
            ("RedDragon_2",            "Hỏa Long Non",      false, 37.5f, 29.0f, 0.58f, 180, 18, 210, 160, 1.65f, 2.0f, 3.8f, 1.12f, 1.30f, 22f,  0f),
            ("RedDragon_3",            "Hỏa Long Canh Hang",false, 28.0f, 35.0f, 0.62f, 210, 21, 240, 185, 1.60f, 1.8f, 3.6f, 1.18f, 1.32f, 25f,  0f),
        };

        foreach (var sp in dragonSpecs)
        {
            Vector2 pos = dcMap.GridToLocal(sp.gx, sp.gy);
            GameObject go = new GameObject(sp.objName);
            go.transform.SetParent(dcRoot.transform, false);
            go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one * sp.scale;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = walk[1][0]; // SW facing player entering from south
            if (spriteMat != null) sr.sharedMaterial = spriteMat;
            sr.sortingOrder = -Mathf.RoundToInt(pos.y * 100f);

            WolfEnemy25D enemy = go.AddComponent<WolfEnemy25D>();
            SerializedObject eSo = new SerializedObject(enemy);
            eSo.FindProperty("spriteRenderer").objectReferenceValue = sr;
            if (player != null) eSo.FindProperty("playerTransform").objectReferenceValue = player.transform;
            if (inv != null) eSo.FindProperty("inventory").objectReferenceValue = inv;
            if (hud != null) eSo.FindProperty("hud").objectReferenceValue = hud;

            AssignArray(eSo.FindProperty("framesSE"), walk[0]);
            AssignArray(eSo.FindProperty("framesSW"), walk[1]);
            AssignArray(eSo.FindProperty("framesNE"), walk[2]);
            AssignArray(eSo.FindProperty("framesNW"), walk[3]);
            AssignArray(eSo.FindProperty("attackSE"), atk[0]);
            AssignArray(eSo.FindProperty("attackSW"), atk[1]);
            AssignArray(eSo.FindProperty("attackNE"), atk[2]);
            AssignArray(eSo.FindProperty("attackNW"), atk[3]);
            eSo.FindProperty("fps").floatValue = 9f;
            eSo.FindProperty("attackFps").floatValue = 12f;

            eSo.FindProperty("enemyName").stringValue = sp.enemyName;
            eSo.FindProperty("attackVerb").stringValue = "phun lửa";
            eSo.FindProperty("isBoss").boolValue = sp.isBoss;
            eSo.FindProperty("maxHp").intValue = sp.maxHp;
            eSo.FindProperty("attackDamage").intValue = sp.atkDmg;
            eSo.FindProperty("expReward").intValue = sp.exp;
            eSo.FindProperty("goldReward").intValue = sp.gold;
            eSo.FindProperty("respawnSeconds").floatValue = sp.respMin;
            eSo.FindProperty("respawnMaxSeconds").floatValue = sp.respMax;
            eSo.FindProperty("moveSpeed").floatValue = sp.speed;
            eSo.FindProperty("patrolRadius").floatValue = sp.patrolR;
            eSo.FindProperty("aggroRadius").floatValue = sp.aggroR;
            eSo.FindProperty("leashRadius").floatValue = 8.5f;
            eSo.FindProperty("biteRadius").floatValue = sp.biteR;
            eSo.FindProperty("biteCooldown").floatValue = sp.biteCd;
            eSo.ApplyModifiedPropertiesWithoutUndo();
        }

        // Keep Dragon Cave root inactive & terrain procedural so SampleScene.unity stays compact
        dcRoot.SetActive(false);

        if (forestMap != null)
        {
            SerializedObject fSo = new SerializedObject(forestMap);
            fSo.FindProperty("dragonCaveEntranceSprite").objectReferenceValue = entranceSp;
            fSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(forestMap);
        }

        if (zm != null)
        {
            SerializedObject zmSo = new SerializedObject(zm);
            zmSo.FindProperty("fantasiaDragonCaveRoot").objectReferenceValue = dcRoot;
            zmSo.FindProperty("fantasiaDragonCaveMap").objectReferenceValue = dcMap;
            zmSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(zm);
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);
        Debug.Log($"[SetupDragonCave] Built 56x56 {DcRootName} with {dragonSpecs.Length} Red Dragon enemies and wired Forest East corner cave entrance.");
    }

    private static Sprite ConfigureSingle(string assetPath, Vector2 pivot)
    {
        if (!File.Exists(assetPath)) return null;
        TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (imp != null)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsToUnits = 100f;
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

    private static Sprite[][] SliceSheet(string assetPath, string namePrefix, float pivotY)
    {
        TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (imp == null) return null;

        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Multiple;
        imp.spritePixelsToUnits = 120f;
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
        imp.SaveAndReimport();

        List<Sprite> all = AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>().ToList();
        Sprite[][] result = new Sprite[4][];
        for (int r = 0; r < 4; r++)
        {
            result[r] = new Sprite[8];
            for (int f = 0; f < 8; f++)
            {
                string target = $"{namePrefix}_{dirNames[r]}_{f}";
                result[r][f] = all.FirstOrDefault(s => s.name == target);
            }
        }
        return result;
    }

    private static void AssignArray(SerializedProperty prop, Sprite[] sprites)
    {
        prop.arraySize = sprites.Length;
        for (int i = 0; i < sprites.Length; i++)
            prop.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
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
