using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds the massive 88x88 Skeleton Realm ("Lãnh địa Người Xương") in FantasiaSkeletonRealmRoot,
/// slices all 6 Skeleton Warrior / Archer / King 8x4 walk & attack sheets, spawns 21 enemies
/// (12 Skeleton Warriors, 8 Skeleton Archers, 1 Skeleton King Boss), non-destructively places
/// the Skeleton Crypt Gate at the north-west edge of Goblin Camp in FantasiaForestRoot
/// (grid 3.0, 56.5), and wires ZoneTransitionManager25D.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupSkeletonRealm
{
    private const string MarkerPath = "Library/SetupSkeletonRealm_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string SkeletonFolder = "Assets/Sprites/FantasiaSkeleton";
    private const string UnitsFolder = "Assets/Sprites/FantasiaSkeleton/Units";
    private const string SkeletonRootName = "FantasiaSkeletonRealmRoot";
    private const string ForestRootName = "FantasiaForestRoot";

    static SetupSkeletonRealm()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Skeleton Realm (88x88)")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    private static void RunSetup(bool silent)
    {
        if (!Directory.Exists(SkeletonFolder) || !Directory.Exists(UnitsFolder))
        {
            if (!silent) Debug.LogError($"[SetupSkeletonRealm] Missing folder: {SkeletonFolder} or {UnitsFolder}");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        // 1. Configure all 11 terrain, flora, and architecture sprites
        Sprite[] grounds =
        {
            ConfigureSingle($"{SkeletonFolder}/skeleton_ground_00.png", new Vector2(0.5f, 0.50f)),
            ConfigureSingle($"{SkeletonFolder}/skeleton_ground_01.png", new Vector2(0.5f, 0.50f)),
        };
        Sprite pathSprite = ConfigureSingle($"{SkeletonFolder}/skeleton_path_00.png", new Vector2(0.5f, 0.50f));
        Sprite waterSprite = ConfigureSingle($"{SkeletonFolder}/skeleton_water_00.png", new Vector2(0.5f, 0.50f));
        Sprite[] trees =
        {
            ConfigureSingle($"{SkeletonFolder}/skeleton_tree_00.png", new Vector2(0.5f, 0.12f)),
            ConfigureSingle($"{SkeletonFolder}/skeleton_tree_01.png", new Vector2(0.5f, 0.12f)),
        };
        Sprite gateSprite = ConfigureSingle($"{SkeletonFolder}/skeleton_gate.png", new Vector2(0.5f, 0.12f));
        Sprite citadelSprite = ConfigureSingle($"{SkeletonFolder}/skeleton_citadel.png", new Vector2(0.5f, 0.12f));
        Sprite tombSprite = ConfigureSingle($"{SkeletonFolder}/skeleton_tomb.png", new Vector2(0.5f, 0.14f));
        Sprite brazierSprite = ConfigureSingle($"{SkeletonFolder}/skeleton_brazier.png", new Vector2(0.5f, 0.10f));
        Sprite gravestoneSprite = ConfigureSingle($"{SkeletonFolder}/skeleton_gravestone.png", new Vector2(0.5f, 0.16f));

        // 2. Slice all 6 8x4 Skeleton unit sheets (168x189 cells, ppu=120)
        Sprite[][] warriorWalk = SliceSheet($"{UnitsFolder}/SkeletonWarrior_WalkSheet.png", "SkWarriorW", 10f);
        Sprite[][] warriorAtk = SliceSheet($"{UnitsFolder}/SkeletonWarrior_AttackSheet.png", "SkWarriorA", 10f);
        Sprite[][] archerWalk = SliceSheet($"{UnitsFolder}/SkeletonArcher_WalkSheet.png", "SkArcherW", 10f);
        Sprite[][] archerAtk = SliceSheet($"{UnitsFolder}/SkeletonArcher_AttackSheet.png", "SkArcherA", 10f);
        Sprite[][] kingWalk = SliceSheet($"{UnitsFolder}/SkeletonKing_WalkSheet.png", "SkKingW", 8f);
        Sprite[][] kingAtk = SliceSheet($"{UnitsFolder}/SkeletonKing_AttackSheet.png", "SkKingA", 7f);

        ZoneTransitionManager25D zm = Object.FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        CameraFollow25D camFollow = Object.FindAnyObjectByType<CameraFollow25D>(FindObjectsInactive.Include);
        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        PlayerInventoryStatus25D inv = Object.FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        // 3. Build massive 88x88 FantasiaSkeletonRealmRoot
        GameObject oldRoot = FindRoot(SkeletonRootName);
        if (oldRoot != null) Object.DestroyImmediate(oldRoot);

        GameObject skRoot = new GameObject(SkeletonRootName);
        skRoot.transform.position = Vector3.zero;
        if (camFollow != null) skRoot.transform.rotation = camFollow.transform.rotation;
        skRoot.AddComponent<Billboard25D>();
        skRoot.AddComponent<SkeletonSoulEmber25D>();

        FantasiaSkeletonRealmMap25D skMap = skRoot.AddComponent<FantasiaSkeletonRealmMap25D>();
        SerializedObject mSo = new SerializedObject(skMap);
        mSo.FindProperty("spriteMaterial").objectReferenceValue = spriteMat;
        AssignSpriteArray(mSo.FindProperty("groundSprites"), grounds);
        mSo.FindProperty("pathSprite").objectReferenceValue = pathSprite;
        mSo.FindProperty("waterSprite").objectReferenceValue = waterSprite;
        AssignSpriteArray(mSo.FindProperty("treeSprites"), trees);
        mSo.FindProperty("gateSprite").objectReferenceValue = gateSprite;
        mSo.FindProperty("citadelSprite").objectReferenceValue = citadelSprite;
        mSo.FindProperty("tombSprite").objectReferenceValue = tombSprite;
        mSo.FindProperty("brazierSprite").objectReferenceValue = brazierSprite;
        mSo.FindProperty("gravestoneSprite").objectReferenceValue = gravestoneSprite;
        mSo.ApplyModifiedPropertiesWithoutUndo();
        skMap.BuildRealm();

        // 4. Spawn 21 Skeleton enemies across verified clear districts
        Transform enemiesTf = new GameObject("Enemies").transform;
        enemiesTf.SetParent(skRoot.transform, false);

        // 1 Skeleton King Boss guarding the North Bone Citadel
        SpawnSkeletonEnemy(
            enemiesTf, skMap, spriteMat, player, inv, hud,
            "SkeletonKing_Boss", "Vua Xương", "trảm băng", isBoss: true,
            new Vector2(44f, 21.0f), 0.62f,
            kingWalk, kingAtk, 8f, 12f,
            maxHp: 520, attackDamage: 34, expReward: 420, goldReward: 950,
            respawnMin: 180f, respawnMax: 300f,
            moveSpeed: 1.55f, patrolRadius: 2.2f, aggroRadius: 4.8f, leashRadius: 8.8f, biteRadius: 1.15f, biteCooldown: 1.45f
        );

        // 12 Skeleton Warriors patrolling key plazas, bridges, cemetery & garrison
        Vector2[] warriorCoords =
        {
            new Vector2(39f, 71f), new Vector2(49f, 71f), // Entry Plaza
            new Vector2(44f, 57f),                        // South Bridge North
            new Vector2(39f, 47f), new Vector2(49f, 47f), // Central Courtyard
            new Vector2(16f, 46f), new Vector2(24f, 46f), // West Forgotten Cemetery
            new Vector2(64f, 46f), new Vector2(72f, 46f), // East Bone Garrison
            new Vector2(44f, 35f),                        // Upper Crossroad
            new Vector2(35f, 20f), new Vector2(53f, 20f), // Citadel Plaza Flanks
        };
        for (int i = 0; i < warriorCoords.Length; i++)
        {
            SpawnSkeletonEnemy(
                enemiesTf, skMap, spriteMat, player, inv, hud,
                $"SkeletonWarrior_{i + 1:00}", "Chiến binh Xương", "chém", isBoss: false,
                warriorCoords[i], 0.45f,
                warriorWalk, warriorAtk, 9f, 13f,
                maxHp: 85, attackDamage: 16, expReward: 55, goldReward: 110,
                respawnMin: 22f, respawnMax: 0f,
                moveSpeed: 1.42f, patrolRadius: 2.0f, aggroRadius: 3.4f, leashRadius: 6.8f, biteRadius: 0.78f, biteCooldown: 1.35f
            );
        }

        // 8 Skeleton Archers guarding gate flanks, north bridges, cemetery south & citadel keep flanks
        Vector2[] archerCoords =
        {
            new Vector2(36f, 74f), new Vector2(52f, 74f), // South Gate flanks
            new Vector2(22f, 32f), new Vector2(66f, 32f), // West & East North Bridges
            new Vector2(16f, 54f), new Vector2(72f, 54f), // West Cemetery & East Garrison South
            new Vector2(32f, 16f), new Vector2(56f, 16f), // Citadel Keep flanks
        };
        for (int i = 0; i < archerCoords.Length; i++)
        {
            SpawnSkeletonEnemy(
                enemiesTf, skMap, spriteMat, player, inv, hud,
                $"SkeletonArcher_{i + 1:00}", "Cung thủ Xương", "bắn tên", isBoss: false,
                archerCoords[i], 0.45f,
                archerWalk, archerAtk, 9f, 12f,
                maxHp: 65, attackDamage: 20, expReward: 65, goldReward: 125,
                respawnMin: 24f, respawnMax: 0f,
                moveSpeed: 1.28f, patrolRadius: 1.8f, aggroRadius: 4.6f, leashRadius: 7.8f, biteRadius: 1.85f, biteCooldown: 1.60f
            );
        }

        skRoot.SetActive(false);

        // 5. Non-destructively place Skeleton Crypt Gate at the NW edge of Goblin Camp (grid 3.0, 56.5)
        GameObject forestRoot = FindRoot(ForestRootName);
        if (forestRoot != null && gateSprite != null)
        {
            FantasiaForestMap25D forestMap = forestRoot.GetComponent<FantasiaForestMap25D>();
            Transform propsTf = forestRoot.transform.Find("GeneratedForest/PropsAndTrees");
            if (forestMap != null && propsTf != null)
            {
                Vector2 gateLocal = forestMap.GridToLocal(3.0f, 56.5f);

                List<GameObject> toClear = new List<GameObject>();
                for (int i = 0; i < propsTf.childCount; i++)
                {
                    Transform ch = propsTf.GetChild(i);
                    string cn = ch.name;
                    if (cn == "Forest_To_Skeleton_Gate" || cn.StartsWith("Skeleton_Gate_Brazier_") ||
                        cn == "Forest_To_Japan_Torii" || cn.StartsWith("CaveEntrance") || cn.StartsWith("ForestToDemon"))
                        continue;
                    Vector2 cp = new Vector2(ch.localPosition.x, ch.localPosition.y);
                    if (Vector2.Distance(cp, gateLocal) <= 2.60f)
                        toClear.Add(ch.gameObject);
                }
                foreach (GameObject g in toClear) Object.DestroyImmediate(g);

                Transform oldGate = propsTf.Find("Forest_To_Skeleton_Gate");
                if (oldGate != null) Object.DestroyImmediate(oldGate.gameObject);

                GameObject gObj = new GameObject("Forest_To_Skeleton_Gate");
                gObj.transform.SetParent(propsTf, false);
                gObj.transform.localPosition = new Vector3(gateLocal.x, gateLocal.y, 0f);
                gObj.transform.localScale = Vector3.one * 1.08f;
                SpriteRenderer gSr = gObj.AddComponent<SpriteRenderer>();
                gSr.sprite = gateSprite;
                if (spriteMat != null) gSr.sharedMaterial = spriteMat;
                gSr.sortingOrder = -Mathf.RoundToInt(gateLocal.y * 100f);

                if (brazierSprite != null)
                {
                    PlaceHelperProp(propsTf, "Skeleton_Gate_Brazier_L", brazierSprite, gateLocal + new Vector2(-1.60f, -0.52f), 0.72f, spriteMat);
                    PlaceHelperProp(propsTf, "Skeleton_Gate_Brazier_R", brazierSprite, gateLocal + new Vector2(1.60f, -0.52f), 0.72f, spriteMat);
                }
            }
        }

        // 6. Wire ZoneTransitionManager25D
        if (zm != null)
        {
            SerializedObject zmSo = new SerializedObject(zm);
            zmSo.FindProperty("fantasiaSkeletonRoot").objectReferenceValue = skRoot;
            zmSo.FindProperty("fantasiaSkeletonMap").objectReferenceValue = skMap;
            zmSo.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[SetupSkeletonRealm] Built massive 88x88 Skeleton Realm ('Lãnh địa Người Xương') with 21 enemies and Goblin Camp NW gate.");
    }

    private static void SpawnSkeletonEnemy(
        Transform parent,
        FantasiaSkeletonRealmMap25D map,
        Material spriteMat,
        PlayerMover25D player,
        PlayerInventoryStatus25D inv,
        GameHUD25D hud,
        string objectName,
        string enemyName,
        string attackVerb,
        bool isBoss,
        Vector2 gridPos,
        float scale,
        Sprite[][] walkFrames,
        Sprite[][] atkFrames,
        float walkFps,
        float atkFps,
        int maxHp,
        int attackDamage,
        int expReward,
        int goldReward,
        float respawnMin,
        float respawnMax,
        float moveSpeed,
        float patrolRadius,
        float aggroRadius,
        float leashRadius,
        float biteRadius,
        float biteCooldown)
    {
        if (walkFrames == null || walkFrames[0][0] == null) return;
        GameObject go = new GameObject(objectName);
        go.transform.SetParent(parent, false);
        Vector2 localPos = map.GridToLocal(gridPos.x, gridPos.y);
        go.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one * scale;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = walkFrames[0][0];
        if (spriteMat != null) sr.sharedMaterial = spriteMat;

        WolfEnemy25D enemy = go.AddComponent<WolfEnemy25D>();
        SerializedObject so = new SerializedObject(enemy);
        so.FindProperty("spriteRenderer").objectReferenceValue = sr;
        if (player != null) so.FindProperty("playerTransform").objectReferenceValue = player.transform;
        if (inv != null) so.FindProperty("inventory").objectReferenceValue = inv;
        if (hud != null) so.FindProperty("hud").objectReferenceValue = hud;

        AssignSpriteArray(so.FindProperty("framesSE"), walkFrames[0]);
        AssignSpriteArray(so.FindProperty("framesSW"), walkFrames[1]);
        AssignSpriteArray(so.FindProperty("framesNE"), walkFrames[2]);
        AssignSpriteArray(so.FindProperty("framesNW"), walkFrames[3]);
        so.FindProperty("fps").floatValue = walkFps;

        if (atkFrames != null && atkFrames[0][0] != null)
        {
            AssignSpriteArray(so.FindProperty("attackSE"), atkFrames[0]);
            AssignSpriteArray(so.FindProperty("attackSW"), atkFrames[1]);
            AssignSpriteArray(so.FindProperty("attackNE"), atkFrames[2]);
            AssignSpriteArray(so.FindProperty("attackNW"), atkFrames[3]);
            so.FindProperty("attackFps").floatValue = atkFps;
        }

        so.FindProperty("enemyName").stringValue = enemyName;
        so.FindProperty("attackVerb").stringValue = attackVerb;
        so.FindProperty("isBoss").boolValue = isBoss;
        so.FindProperty("maxHp").intValue = maxHp;
        so.FindProperty("attackDamage").intValue = attackDamage;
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
        so.FindProperty("sortScale").floatValue = 100f;
        so.ApplyModifiedPropertiesWithoutUndo();
        enemy.UpdateDepthSort();
    }

    private static void PlaceHelperProp(Transform parent, string name, Sprite s, Vector2 pos, float sc, Material mat)
    {
        Transform old = parent.Find(name);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        go.transform.localScale = Vector3.one * sc;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        if (mat != null) sr.sharedMaterial = mat;
        sr.sortingOrder = -Mathf.RoundToInt(pos.y * 100f);
    }

    private static Sprite ConfigureSingle(string assetPath, Vector2 pivot)
    {
        if (!File.Exists(assetPath)) return null;
        TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (imp != null)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 100f;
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

    private static Sprite[][] SliceSheet(string assetPath, string prefix, float padPx)
    {
        if (!File.Exists(assetPath)) return null;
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
        float pivotY = padPx / 189f;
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
                    pivot = new Vector2(0.5f, pivotY)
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

    private static void AssignSpriteArray(SerializedProperty prop, Sprite[] sprites)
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
