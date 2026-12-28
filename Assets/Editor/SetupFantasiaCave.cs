using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Imports Assets/Sprites/FantasiaCave sprites, creates FantasiaCaveRoot (36x36 open
/// isometric cave dungeon), adds Cave_Entrance to FantasiaForestRoot at (70, 9),
/// and wires transitions on ZoneTransitionManager25D.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupFantasiaCave
{
    private const string MarkerPath = "Library/SetupFantasiaCave_v2.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string CaveFolder = "Assets/Sprites/FantasiaCave";
    private const string MerchantSheetPath = "Assets/Sprites/FantasiaCave/CaveMerchantSheet.png";
    private const string CaveRootName = "FantasiaCaveRoot";

    static SetupFantasiaCave()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Fantasia Cave")]
    public static void MenuRunSetup()
    {
        RunSetup(silent: false);
    }

    private static void RunSetup(bool silent)
    {
        if (!Directory.Exists(CaveFolder))
        {
            if (!silent) Debug.LogError($"[SetupFantasiaCave] Missing folder: {CaveFolder}");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        Sprite entranceSprite = ConfigureSingleSprite($"{CaveFolder}/cave_entrance_00.png", new Vector2(0.5f, 0.14f));
        Sprite[] floorSprites = new[]
        {
            ConfigureSingleSprite($"{CaveFolder}/cave_floor_00.png", new Vector2(0.5f, 0.50f)),
            ConfigureSingleSprite($"{CaveFolder}/cave_floor_01.png", new Vector2(0.5f, 0.50f)),
            ConfigureSingleSprite($"{CaveFolder}/cave_floor_02.png", new Vector2(0.5f, 0.50f))
        }.Where(s => s != null).ToArray();
        Sprite waterSprite = ConfigureSingleSprite($"{CaveFolder}/cave_water_00.png", new Vector2(0.5f, 0.50f));
        Sprite[] propSprites = new[]
        {
            ConfigureSingleSprite($"{CaveFolder}/cave_prop_00.png", new Vector2(0.5f, 0.10f)),
            ConfigureSingleSprite($"{CaveFolder}/cave_prop_01.png", new Vector2(0.5f, 0.12f)),
            ConfigureSingleSprite($"{CaveFolder}/cave_prop_02.png", new Vector2(0.5f, 0.08f)),
            ConfigureSingleSprite($"{CaveFolder}/cave_prop_03.png", new Vector2(0.5f, 0.12f))
        }.Where(s => s != null).ToArray();

        if (floorSprites.Length == 0)
        {
            if (!silent) Debug.LogError("[SetupFantasiaCave] Missing cave floor sprites.");
            return;
        }

        ZoneTransitionManager25D zm = Object.FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        CameraFollow25D camFollow = Object.FindAnyObjectByType<CameraFollow25D>(FindObjectsInactive.Include);
        FantasiaForestMap25D forestMap = Object.FindAnyObjectByType<FantasiaForestMap25D>(FindObjectsInactive.Include);

        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");
        GameObject nb = FindByNameInScene("Neighbor_NPC");
        if (nb != null)
        {
            SpriteRenderer nbSr = nb.GetComponent<SpriteRenderer>();
            if (nbSr != null && nbSr.sharedMaterial != null) spriteMat = nbSr.sharedMaterial;
        }

        // 1. Create or recreate FantasiaCaveRoot
        GameObject oldCave = FindByNameInScene(CaveRootName);
        if (oldCave != null) Object.DestroyImmediate(oldCave);

        GameObject caveRoot = new GameObject(CaveRootName);
        caveRoot.transform.position = Vector3.zero;
        if (camFollow != null) caveRoot.transform.rotation = camFollow.transform.rotation;
        caveRoot.AddComponent<Billboard25D>();

        FantasiaCaveMap25D caveMap = caveRoot.AddComponent<FantasiaCaveMap25D>();
        SerializedObject cSo = new SerializedObject(caveMap);
        cSo.FindProperty("spriteMaterial").objectReferenceValue = spriteMat;
        AssignSpriteArray(cSo.FindProperty("floorSprites"), floorSprites);
        cSo.FindProperty("waterSprite").objectReferenceValue = waterSprite;
        AssignSpriteArray(cSo.FindProperty("propSprites"), propSprites);
        cSo.FindProperty("exitArchSprite").objectReferenceValue = entranceSprite;
        cSo.FindProperty("stallSprite").objectReferenceValue = ConfigureSingleSprite($"{CaveFolder}/Base/cb_elf_stall.png", new Vector2(0.5f, 0.14f));
        cSo.FindProperty("forgeSprite").objectReferenceValue = ConfigureSingleSprite($"{CaveFolder}/Base/cb_forge.png", new Vector2(0.5f, 0.14f));
        cSo.FindProperty("tableSprite").objectReferenceValue = ConfigureSingleSprite($"{CaveFolder}/Base/cb_war_table.png", new Vector2(0.5f, 0.16f));
        cSo.FindProperty("rugSprite").objectReferenceValue = ConfigureSingleSprite($"{CaveFolder}/Base/cb_rug.png", new Vector2(0.5f, 0.50f));
        cSo.FindProperty("chestSprite").objectReferenceValue = ConfigureSingleSprite($"{CaveFolder}/Base/cb_chest.png", new Vector2(0.5f, 0.16f));
        cSo.FindProperty("cratesSprite").objectReferenceValue = ConfigureSingleSprite($"{CaveFolder}/Base/cb_crates.png", new Vector2(0.5f, 0.14f));
        cSo.FindProperty("bookshelfSprite").objectReferenceValue = ConfigureSingleSprite($"{CaveFolder}/Base/cb_shelf.png", new Vector2(0.5f, 0.10f));
        cSo.FindProperty("bedSprite").objectReferenceValue = ConfigureSingleSprite($"{CaveFolder}/Base/cb_bed.png", new Vector2(0.5f, 0.16f));
        cSo.FindProperty("runeStoneSprite").objectReferenceValue = ConfigureSingleSprite($"{CaveFolder}/Base/cb_monolith.png", new Vector2(0.5f, 0.10f));
        cSo.FindProperty("barricadeSprite").objectReferenceValue = ConfigureSingleSprite($"{CaveFolder}/Base/cb_barricade.png", new Vector2(0.5f, 0.16f));
        cSo.ApplyModifiedPropertiesWithoutUndo();
        caveMap.BuildCave();

        // 1b. Place Elf XP Potion Merchant NPC inside right near the cave entrance
        SpawnCaveMerchant(caveRoot.transform, caveMap, spriteMat);

        caveRoot.SetActive(false);

        // 2. Attach Cave Entrance to FantasiaForestRoot and place immediately
        if (forestMap != null && entranceSprite != null)
        {
            SerializedObject fSo = new SerializedObject(forestMap);
            fSo.FindProperty("caveEntranceSprite").objectReferenceValue = entranceSprite;
            fSo.ApplyModifiedPropertiesWithoutUndo();

            Transform existingGen = forestMap.transform.Find("GeneratedForest/PropsAndTrees");
            if (existingGen != null)
            {
                Transform oldEnt = existingGen.Find("Forest_Cave_Entrance");
                if (oldEnt != null) Object.DestroyImmediate(oldEnt.gameObject);
                GameObject entObj = new GameObject("Forest_Cave_Entrance");
                entObj.transform.SetParent(existingGen, false);
                Vector2 entPos = forestMap.GridToLocal(70, 9);
                entObj.transform.localPosition = new Vector3(entPos.x, entPos.y, 0f);
                entObj.transform.localScale = Vector3.one * 0.96f;
                SpriteRenderer eSr = entObj.AddComponent<SpriteRenderer>();
                eSr.sprite = entranceSprite;
                if (spriteMat != null) eSr.sharedMaterial = spriteMat;
                eSr.sortingOrder = -Mathf.RoundToInt(entPos.y * 100f);
            }
        }

        // 3. Wire ZoneTransitionManager25D
        if (zm != null)
        {
            SerializedObject zmSo = new SerializedObject(zm);
            zmSo.FindProperty("fantasiaCaveRoot").objectReferenceValue = caveRoot;
            zmSo.FindProperty("fantasiaCaveMap").objectReferenceValue = caveMap;
            zmSo.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[SetupFantasiaCave] Built 36x36 Fantasia Cave Dungeon and linked Forest_Cave_Entrance.");
    }

    private static void SpawnCaveMerchant(Transform caveRoot, FantasiaCaveMap25D caveMap, Material spriteMat)
    {
        if (!File.Exists(MerchantSheetPath)) return;

        float[] rowY = { 567f, 378f, 189f, 0f };
        float[] pivotY = { 14f / 189f, 14f / 189f, 14f / 189f, 14f / 189f };
        Sprite[][] frames = SliceCharacterGridSheet(
            MerchantSheetPath, "CaveElfMerchant", 120f, startCol: 0, frameCount: 8, cellW: 168f, cellH: 189f,
            rowRectY: rowY, rowPivotY: pivotY);

        if (frames == null || frames.Length < 4 || frames[0].Length == 0) return;

        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        PlayerInventoryStatus25D inv = Object.FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);

        GameObject mObj = new GameObject("CaveExpMerchant_NPC");
        mObj.transform.SetParent(caveRoot, false);
        Vector2 pos = caveMap.MerchantLocalPosition;
        mObj.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        mObj.transform.localScale = Vector3.one * 0.48f;

        SpriteRenderer mSr = mObj.AddComponent<SpriteRenderer>();
        mSr.sprite = frames[0][0]; // SE facing arriving players
        if (spriteMat != null) mSr.sharedMaterial = spriteMat;

        CaveExpMerchantNPC25D npc = mObj.AddComponent<CaveExpMerchantNPC25D>();
        SerializedObject nSo = new SerializedObject(npc);
        nSo.FindProperty("spriteRenderer").objectReferenceValue = mSr;
        if (player != null) nSo.FindProperty("playerTransform").objectReferenceValue = player.transform;
        if (inv != null) nSo.FindProperty("inventory").objectReferenceValue = inv;
        if (hud != null) nSo.FindProperty("hud").objectReferenceValue = hud;
        nSo.FindProperty("idleSE").objectReferenceValue = frames[0][0];
        nSo.FindProperty("idleSW").objectReferenceValue = frames[1][0];
        nSo.FindProperty("idleNE").objectReferenceValue = frames[2][0];
        nSo.FindProperty("idleNW").objectReferenceValue = frames[3][0];
        nSo.ApplyModifiedPropertiesWithoutUndo();
        npc.UpdateDepthSort();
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

    private static Sprite ConfigureSingleSprite(string assetPath, Vector2 pivot)
    {
        if (!File.Exists(assetPath)) return null;
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.alphaIsTransparency = true;
            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private static void AssignSpriteArray(SerializedProperty prop, Sprite[] sprites)
    {
        prop.arraySize = sprites.Length;
        for (int i = 0; i < sprites.Length; i++)
        {
            prop.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
        }
    }

    private static GameObject FindByNameInScene(string targetName)
    {
        Scene scene = SceneManager.GetActiveScene();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == targetName) return root;
            Transform[] children = root.GetComponentsInChildren<Transform>(true);
            foreach (Transform t in children)
            {
                if (t.name == targetName) return t.gameObject;
            }
        }
        return null;
    }
}
