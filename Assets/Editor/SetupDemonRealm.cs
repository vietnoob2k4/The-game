using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds the sprawling 64x64 Volcanic Demon Realm ("Quỷ Giới") in FantasiaDemonRealmRoot,
/// places DemonQueen_NPC ("Nữ Chúa Quỷ Giới") commanding the Obsidian Citadel terrace,
/// places the glowing crimson-violet Demon Realm Rift Gate at the north corner of FantasiaForestRoot
/// (grid 4.5, 4.5) prompting whether to enter Quỷ Giới, and wires ZoneTransitionManager25D.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupDemonRealm
{
    private const string MarkerPath = "Library/SetupDemonRealm_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string DemonFolder = "Assets/Sprites/FantasiaDemonRealm";
    private const string DemonRootName = "FantasiaDemonRealmRoot";
    private const string ForestRootName = "FantasiaForestRoot";
    private const string QueenSheetPath = "Assets/Sprites/FantasiaDemonRealm/DemonQueenSheet.png";

    static SetupDemonRealm()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Demon Realm (Quỷ Giới)")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    private static void RunSetup(bool silent)
    {
        if (!Directory.Exists(DemonFolder))
        {
            if (!silent) Debug.LogError($"[SetupDemonRealm] Missing folder: {DemonFolder}");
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

        Sprite floor0 = ConfigureSingle($"{DemonFolder}/demon_floor_00.png", new Vector2(0.5f, 0.50f));
        Sprite floor1 = ConfigureSingle($"{DemonFolder}/demon_floor_01.png", new Vector2(0.5f, 0.50f));
        Sprite floor2 = ConfigureSingle($"{DemonFolder}/demon_floor_02.png", new Vector2(0.5f, 0.50f));
        Sprite lava = ConfigureSingle($"{DemonFolder}/demon_lava_00.png", new Vector2(0.5f, 0.50f));
        Sprite basalt = ConfigureSingle($"{DemonFolder}/demon_prop_basalt.png", new Vector2(0.5f, 0.14f));
        Sprite bloodCrystal = ConfigureSingle($"{DemonFolder}/demon_prop_crystal.png", new Vector2(0.5f, 0.16f));
        Sprite brazier = ConfigureSingle($"{DemonFolder}/demon_prop_brazier.png", new Vector2(0.5f, 0.10f));
        Sprite portalArch = ConfigureSingle($"{DemonFolder}/demon_portal_arch.png", new Vector2(0.5f, 0.16f));
        Sprite citadel = ConfigureSingle($"{DemonFolder}/demon_citadel.png", new Vector2(0.5f, 0.12f));
        Sprite house = ConfigureSingle($"{DemonFolder}/demon_house.png", new Vector2(0.5f, 0.14f));
        Sprite fountain = ConfigureSingle($"{DemonFolder}/demon_fountain.png", new Vector2(0.5f, 0.22f));
        Sprite lamp = ConfigureSingle($"{DemonFolder}/demon_lamp.png", new Vector2(0.5f, 0.08f));
        Sprite treeCrimson = ConfigureSingle($"{DemonFolder}/demon_tree_01.png", new Vector2(0.5f, 0.10f));
        Sprite treeVoid = ConfigureSingle($"{DemonFolder}/demon_tree_02.png", new Vector2(0.5f, 0.10f));
        Sprite monolith = ConfigureSingle($"{DemonFolder}/demon_monolith.png", new Vector2(0.5f, 0.10f));
        Sprite rug = ConfigureSingle($"{DemonFolder}/demon_rug.png", new Vector2(0.5f, 0.50f));
        Sprite[][] queenFrames = SliceQueenSheet();

        ZoneTransitionManager25D zm = Object.FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        CameraFollow25D camFollow = Object.FindAnyObjectByType<CameraFollow25D>(FindObjectsInactive.Include);
        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        PlayerInventoryStatus25D inv = Object.FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        // 1. Build or rebuild FantasiaDemonRealmRoot
        GameObject oldDemon = FindRoot(DemonRootName);
        if (oldDemon != null) Object.DestroyImmediate(oldDemon);

        GameObject demonRoot = new GameObject(DemonRootName);
        demonRoot.transform.position = Vector3.zero;
        if (camFollow != null) demonRoot.transform.rotation = camFollow.transform.rotation;
        demonRoot.AddComponent<Billboard25D>();

        FantasiaDemonRealmMap25D demonMap = demonRoot.AddComponent<FantasiaDemonRealmMap25D>();
        SerializedObject dSo = new SerializedObject(demonMap);
        dSo.FindProperty("spriteMaterial").objectReferenceValue = spriteMat;
        AssignSpriteArray(dSo.FindProperty("floorSprites"), new[] { floor0, floor1, floor2 });
        dSo.FindProperty("lavaSprite").objectReferenceValue = lava;
        dSo.FindProperty("basaltSprite").objectReferenceValue = basalt;
        dSo.FindProperty("bloodCrystalSprite").objectReferenceValue = bloodCrystal;
        dSo.FindProperty("brazierSprite").objectReferenceValue = brazier;
        dSo.FindProperty("portalArchSprite").objectReferenceValue = portalArch;
        dSo.FindProperty("citadelSprite").objectReferenceValue = citadel;
        dSo.FindProperty("houseSprite").objectReferenceValue = house;
        dSo.FindProperty("fountainSprite").objectReferenceValue = fountain;
        dSo.FindProperty("lampSprite").objectReferenceValue = lamp;
        dSo.FindProperty("treeCrimsonSprite").objectReferenceValue = treeCrimson;
        dSo.FindProperty("treeVoidSprite").objectReferenceValue = treeVoid;
        dSo.FindProperty("monolithSprite").objectReferenceValue = monolith;
        dSo.FindProperty("rugSprite").objectReferenceValue = rug;
        dSo.ApplyModifiedPropertiesWithoutUndo();
        demonMap.BuildDemonRealm();

        // 2. Place Demon Queen ("Nữ Chúa Quỷ Giới") commanding the Obsidian Citadel terrace (32.0, 17.8)
        if (queenFrames != null && queenFrames[0][0] != null)
        {
            GameObject qGo = new GameObject("DemonQueen_NPC");
            qGo.transform.SetParent(demonRoot.transform, false);
            Vector2 qPos = demonMap.QueenLocalPosition;
            qGo.transform.localPosition = new Vector3(qPos.x, qPos.y, 0f);
            qGo.transform.localRotation = Quaternion.identity;
            qGo.transform.localScale = Vector3.one * 0.48f;

            SpriteRenderer qSr = qGo.AddComponent<SpriteRenderer>();
            qSr.sprite = queenFrames[0][0];
            if (spriteMat != null) qSr.sharedMaterial = spriteMat;

            NeighborNPC25D qNpc = qGo.AddComponent<NeighborNPC25D>();
            SerializedObject qSo = new SerializedObject(qNpc);
            qSo.FindProperty("spriteRenderer").objectReferenceValue = qSr;
            if (player != null) qSo.FindProperty("playerTransform").objectReferenceValue = player.transform;
            if (inv != null) qSo.FindProperty("inventory").objectReferenceValue = inv;
            if (hud != null) qSo.FindProperty("hud").objectReferenceValue = hud;
            qSo.FindProperty("interactRadius").floatValue = 1.55f;
            qSo.FindProperty("defaultFacing").enumValueIndex = (int)NeighborNPC25D.DefaultFacing.SE;
            qSo.FindProperty("idleSE").objectReferenceValue = queenFrames[0][0];
            qSo.FindProperty("idleSW").objectReferenceValue = queenFrames[1][0];
            qSo.FindProperty("idleNE").objectReferenceValue = queenFrames[2][0];
            qSo.FindProperty("idleNW").objectReferenceValue = queenFrames[3][0];
            qSo.FindProperty("promptLabel").stringValue = "[E] Nữ Chúa Quỷ Giới";
            qSo.FindProperty("actionMode").enumValueIndex = (int)NeighborNPC25D.ActionMode.TalkOnly;

            SerializedProperty qLines = qSo.FindProperty("dialogueLines");
            qLines.arraySize = 3;
            qLines.GetArrayElementAtIndex(0).stringValue = "Nữ Chúa Quỷ Giới: Ngươi khá gan dạ khi dám bước qua khe nứt phía bắc khu rừng tiến vào lãnh địa Quỷ Giới của ta.";
            qLines.GetArrayElementAtIndex(1).stringValue = "Nữ Chúa Quỷ Giới: Vùng đất này được nuôi dưỡng bởi bốn hồ dung nham và rừng cây Tro Tàn Huyết Quang rực cháy vĩnh cửu.";
            qLines.GetArrayElementAtIndex(2).stringValue = "Nữ Chúa Quỷ Giới: Cổng phía tây luôn mở nếu ngươi muốn quay trở về Rừng Fantasia. Hãy cẩn trọng khi đặt chân sâu hơn vào lãnh thổ quỷ tộc!";
            qSo.ApplyModifiedPropertiesWithoutUndo();
            qNpc.UpdateDepthSort();
        }

        // 3. Exit Rift Portal inside Demon Realm (returns to Fantasia Forest north corner)
        GameObject exitObj = new GameObject("DemonExitPortal");
        exitObj.transform.SetParent(demonRoot.transform, false);
        Vector2 exitPos = demonMap.ExitLocalPosition;
        exitObj.transform.localPosition = new Vector3(exitPos.x, exitPos.y, 0f);
        DemonRealmPortal25D exitPortal = exitObj.AddComponent<DemonRealmPortal25D>();
        WirePortal(exitPortal, DemonRealmPortal25D.PortalDirection.ReturnToFantasiaForest, player, zm, hud, portalArch, "[E] Về Rừng Fantasia");

        demonRoot.SetActive(false);

        // 4. Place the glowing Demonic Rift Arch at the NORTH corner apex of FantasiaForestRoot (grid 4.5, 4.5)
        GameObject forestRoot = FindRoot(ForestRootName);
        if (forestRoot != null)
        {
            FantasiaForestMap25D forestMap = forestRoot.GetComponent<FantasiaForestMap25D>();
            if (forestMap != null)
            {
                Vector2 riftLocal = forestMap.GridToLocal(4.5f, 4.5f);

                // Clear stray dense trees overlapping the north apex so the rift arch stands dramatically visible
                Transform propsTf = forestRoot.transform.Find("GeneratedForest/PropsAndTrees");
                if (propsTf != null)
                {
                    List<GameObject> toClear = new List<GameObject>();
                    for (int i = 0; i < propsTf.childCount; i++)
                    {
                        Transform ch = propsTf.GetChild(i);
                        if (ch.name.StartsWith("Demon_Rift")) continue;
                        Vector2 cp = new Vector2(ch.localPosition.x, ch.localPosition.y);
                        if (Vector2.Distance(cp, riftLocal) <= 1.95f)
                        {
                            toClear.Add(ch.gameObject);
                        }
                    }
                    foreach (GameObject g in toClear) Object.DestroyImmediate(g);
                }

                Transform oldPortal = forestRoot.transform.Find("ForestToDemonPortal");
                if (oldPortal != null) Object.DestroyImmediate(oldPortal.gameObject);

                GameObject fPortalObj = new GameObject("ForestToDemonPortal");
                fPortalObj.transform.SetParent(forestRoot.transform, false);
                fPortalObj.transform.localPosition = new Vector3(riftLocal.x, riftLocal.y, 0f);
                fPortalObj.transform.localRotation = Quaternion.identity;
                fPortalObj.transform.localScale = Vector3.one * 0.92f;

                if (portalArch != null)
                {
                    SpriteRenderer pSr = fPortalObj.AddComponent<SpriteRenderer>();
                    pSr.sprite = portalArch;
                    if (spriteMat != null) pSr.sharedMaterial = spriteMat;
                    pSr.sortingOrder = -Mathf.RoundToInt(riftLocal.y * 100f);
                }

                DemonRealmPortal25D enterPortal = fPortalObj.AddComponent<DemonRealmPortal25D>();
                WirePortal(enterPortal, DemonRealmPortal25D.PortalDirection.EnterDemonRealm, player, zm, hud,
                    (queenFrames != null && queenFrames[0][0] != null) ? queenFrames[0][0] : portalArch,
                    "[E] Cổng Quỷ Giới");
            }
        }

        // 5. Wire ZoneTransitionManager25D
        if (zm != null)
        {
            SerializedObject zmSo = new SerializedObject(zm);
            zmSo.FindProperty("fantasiaDemonRealmRoot").objectReferenceValue = demonRoot;
            zmSo.FindProperty("fantasiaDemonRealmMap").objectReferenceValue = demonMap;
            zmSo.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[SetupDemonRealm] Built 64x64 Volcanic Demon Realm ('Quỷ Giới') with Demon Queen and north forest corner Rift Gate prompt.");
    }

    private static void WirePortal(
        DemonRealmPortal25D portal,
        DemonRealmPortal25D.PortalDirection dir,
        PlayerMover25D player,
        ZoneTransitionManager25D zm,
        GameHUD25D hud,
        Sprite portrait,
        string label)
    {
        SerializedObject so = new SerializedObject(portal);
        so.FindProperty("direction").enumValueIndex = (int)dir;
        if (player != null) so.FindProperty("playerTransform").objectReferenceValue = player.transform;
        if (zm != null) so.FindProperty("zoneManager").objectReferenceValue = zm;
        if (hud != null) so.FindProperty("hud").objectReferenceValue = hud;
        if (portrait != null) so.FindProperty("portraitSprite").objectReferenceValue = portrait;
        so.FindProperty("promptLabel").stringValue = label;
        so.FindProperty("interactRadius").floatValue = 2.0f;
        so.FindProperty("autoPromptRadius").floatValue = 1.25f;
        so.ApplyModifiedPropertiesWithoutUndo();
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

    private static Sprite[][] SliceQueenSheet()
    {
        if (!File.Exists(QueenSheetPath)) return null;
        TextureImporter imp = AssetImporter.GetAtPath(QueenSheetPath) as TextureImporter;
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
        float pivotY = 8f / 189f;
        string[] dirNames = { "SE", "SW", "NE", "NW" };

        List<SpriteRect> rects = new List<SpriteRect>(32);
        for (int r = 0; r < 4; r++)
        {
            for (int f = 0; f < 8; f++)
            {
                rects.Add(new SpriteRect
                {
                    name = $"DemonQueen_{dirNames[r]}_{f}",
                    rect = new Rect(f * cellW, rowRectY[r], cellW, cellH),
                    alignment = SpriteAlignment.Custom,
                    pivot = new Vector2(0.5f, pivotY)
                });
            }
        }
        provider.SetSpriteRects(rects.ToArray());
        provider.Apply();
        imp.SaveAndReimport();

        Dictionary<string, Sprite> byName = AssetDatabase.LoadAllAssetsAtPath(QueenSheetPath)
            .OfType<Sprite>()
            .ToDictionary(s => s.name, s => s);

        Sprite[][] result = new Sprite[4][];
        for (int r = 0; r < 4; r++)
        {
            result[r] = new Sprite[8];
            for (int f = 0; f < 8; f++)
                byName.TryGetValue($"DemonQueen_{dirNames[r]}_{f}", out result[r][f]);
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
