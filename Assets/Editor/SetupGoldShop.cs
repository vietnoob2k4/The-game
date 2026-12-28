using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Creates GoldShopRoot (interior of the 3-story cream building in Neighborhood),
/// configures Assets/Sprites/GoldShop/GoldShop_Full.png, places GoldShopOwner_NPC
/// behind the L-shaped counter to exchange Fantasia Gold (G) <-> Real-world VNĐ,
/// and wires everything into ZoneTransitionManager25D.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupGoldShop
{
    private const string MarkerPath = "Library/SetupGoldShop_v2.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string GoldShopSpritePath = "Assets/Sprites/GoldShop/GoldShop_Full.png";
    private const string OwnerSheetPath = "Assets/Sprites/GoldShop/GoldShopOwnerSheet.png";
    private const string GoldShopRootName = "GoldShopRoot";

    static SetupGoldShop()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Gold Shop")]
    public static void MenuRunSetup()
    {
        RunSetup(silent: false);
    }

    private static void RunSetup(bool silent)
    {
        if (!File.Exists(GoldShopSpritePath))
        {
            if (!silent) Debug.LogError($"[SetupGoldShop] Missing image: {GoldShopSpritePath}");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        // 1. Configure GoldShop_Full.png importer
        TextureImporter importer = AssetImporter.GetAtPath(GoldShopSpritePath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }
        Sprite shopSprite = AssetDatabase.LoadAssetAtPath<Sprite>(GoldShopSpritePath);
        if (shopSprite == null)
        {
            if (!silent) Debug.LogError("[SetupGoldShop] Failed to load GoldShop_Full sprite.");
            return;
        }

        ZoneTransitionManager25D zm = Object.FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        PlayerInventoryStatus25D inv = Object.FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        CameraFollow25D camFollow = Object.FindAnyObjectByType<CameraFollow25D>(FindObjectsInactive.Include);

        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");
        Sprite ownerSprite = null;
        if (File.Exists(OwnerSheetPath))
        {
            Sprite[][] ownerFrames = SliceCharacterGridSheet(
                OwnerSheetPath, "GoldShopOwner", 120f, startCol: 0, frameCount: 8, cellW: 168f, cellH: 189f,
                rowRectY: new[] { 567f, 378f, 189f, 0f },
                rowPivotY: new[] { 15f / 189f, 15f / 189f, 15f / 189f, 16f / 189f });
            if (ownerFrames != null && ownerFrames.Length > 1 && ownerFrames[1].Length > 0)
            {
                ownerSprite = ownerFrames[1][0]; // SW facing customer over counter
            }
        }
        GameObject skObj = FindByNameInScene("Shopkeeper_NPC");
        if (skObj != null)
        {
            SpriteRenderer skSr = skObj.GetComponent<SpriteRenderer>();
            if (skSr != null)
            {
                if (ownerSprite == null) ownerSprite = skSr.sprite;
                if (skSr.sharedMaterial != null) spriteMat = skSr.sharedMaterial;
            }
        }
        if (ownerSprite == null)
        {
            GameObject nbObj = FindByNameInScene("Neighbor_NPC");
            if (nbObj != null)
            {
                SpriteRenderer nbSr = nbObj.GetComponent<SpriteRenderer>();
                if (nbSr != null) ownerSprite = nbSr.sprite;
            }
        }

        // 2. Create or recreate GoldShopRoot
        GameObject oldRoot = FindByNameInScene(GoldShopRootName);
        if (oldRoot != null) Object.DestroyImmediate(oldRoot);

        GameObject shopRoot = new GameObject(GoldShopRootName);
        shopRoot.transform.position = Vector3.zero;
        if (camFollow != null) shopRoot.transform.rotation = camFollow.transform.rotation;
        shopRoot.AddComponent<Billboard25D>();

        ApartmentWalkBounds25D bounds = shopRoot.AddComponent<ApartmentWalkBounds25D>();
        SerializedObject bSo = new SerializedObject(bounds);
        bSo.FindProperty("zoneType").enumValueIndex = (int)ApartmentWalkBounds25D.ZoneType.GoldShop;
        bSo.ApplyModifiedPropertiesWithoutUndo();

        GameObject bgObj = new GameObject("GoldShop_BG");
        bgObj.transform.SetParent(shopRoot.transform, false);
        SpriteRenderer bgSr = bgObj.AddComponent<SpriteRenderer>();
        bgSr.sprite = shopSprite;
        if (spriteMat != null) bgSr.sharedMaterial = spriteMat;
        bgSr.sortingOrder = -1000;

        // 3. Place GoldShopOwner_NPC behind the L-shaped counter
        GameObject npcObj = new GameObject("GoldShopOwner_NPC");
        npcObj.transform.SetParent(shopRoot.transform, false);
        Vector2 npcPos = bounds.PixelToLocal(610f, 385f);
        npcObj.transform.localPosition = new Vector3(npcPos.x, npcPos.y, 0f);
        npcObj.transform.localScale = Vector3.one * 0.62f;

        SpriteRenderer nSr = npcObj.AddComponent<SpriteRenderer>();
        if (ownerSprite != null) nSr.sprite = ownerSprite;
        if (spriteMat != null) nSr.sharedMaterial = spriteMat;

        GoldShopNPC25D goldNpc = npcObj.AddComponent<GoldShopNPC25D>();
        SerializedObject gSo = new SerializedObject(goldNpc);
        gSo.FindProperty("spriteRenderer").objectReferenceValue = nSr;
        if (player != null) gSo.FindProperty("playerTransform").objectReferenceValue = player.transform;
        if (inv != null) gSo.FindProperty("inventory").objectReferenceValue = inv;
        if (hud != null) gSo.FindProperty("hud").objectReferenceValue = hud;
        gSo.ApplyModifiedPropertiesWithoutUndo();
        goldNpc.UpdateDepthSort();

        shopRoot.SetActive(false);

        // 4. Wire ZoneTransitionManager25D
        if (zm != null)
        {
            SerializedObject zmSo = new SerializedObject(zm);
            zmSo.FindProperty("goldShopRoot").objectReferenceValue = shopRoot;
            zmSo.FindProperty("goldShopBounds").objectReferenceValue = bounds;
            zmSo.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[SetupGoldShop] Created GoldShopRoot & GoldShopOwner_NPC linked to Neighborhood 3-story building.");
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
