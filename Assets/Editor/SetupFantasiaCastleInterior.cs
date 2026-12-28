using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds the grand 20x14 Fantasia Royal Castle interior ("Lâu đài Hoàng gia") in FantasiaCastleInteriorRoot
/// matching city_castle_00.png (cream ashlar limestone, cobalt velvet, antique gold trim),
/// configures exact isometric sprite pivots in Assets/Sprites/FantasiaCastle/,
/// places 4 Royal Honor Guard Knights flanking the Throne Dais and Entrance Door,
/// and wires ZoneTransitionManager25D non-destructively without touching FantasiaCityRoot.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupFantasiaCastleInterior
{
    private const string MarkerPath = "Library/SetupFantasiaCastleInterior_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string CastleFolder = "Assets/Sprites/FantasiaCastle";
    private const string CastleRootName = "FantasiaCastleInteriorRoot";
    private const string GuardSheetPath = "Assets/Sprites/FantasiaCity/CityGuardKnightSheet.png";

    static SetupFantasiaCastleInterior()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Fantasia Castle Interior")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    private static void RunSetup(bool silent)
    {
        if (!Directory.Exists(CastleFolder))
        {
            if (!silent) Debug.LogError($"[SetupFantasiaCastleInterior] Missing folder: {CastleFolder}");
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

        // Configure exact pivots matching GoldShopTiles / FantasiaHouseTiles isometric grid seams
        Sprite floorMarble = ConfigureSingle($"{CastleFolder}/castle_floor_marble.png", new Vector2(0.5f, 0.60f));
        Sprite floorBorder = ConfigureSingle($"{CastleFolder}/castle_floor_border.png", new Vector2(0.5f, 0.60f));
        Sprite carpetRoyal = ConfigureSingle($"{CastleFolder}/castle_carpet_royal.png", new Vector2(0.5f, 0.50f));
        Sprite wallSE = ConfigureSingle($"{CastleFolder}/castle_wall_se.png", new Vector2(0.5f, 0.1816f));
        Sprite wallSW = ConfigureSingle($"{CastleFolder}/castle_wall_sw.png", new Vector2(0.5f, 0.1816f));
        Sprite wallWindowSE = ConfigureSingle($"{CastleFolder}/castle_window_se.png", new Vector2(0.5f, 0.1816f));
        Sprite wallWindowSW = ConfigureSingle($"{CastleFolder}/castle_window_sw.png", new Vector2(0.5f, 0.1816f));
        Sprite doorSE = ConfigureSingle($"{CastleFolder}/castle_door_se.png", new Vector2(0.5f, 0.1809f));
        Sprite throne = ConfigureSingle($"{CastleFolder}/castle_throne.png", new Vector2(0.5f, 0.14f));

        // Reuse authentic matching project sprites
        Sprite floorDiamond = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/GoldShopTiles/gold_floor_diamond.png");
        Sprite pillar = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/GoldShopTiles/gold_pillar.png");
        Sprite brazier = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaArena/arena_prop_brazier.png");
        Sprite bench = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaCity/city_prop_bench.png");
        Sprite urn = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaCity/city_prop_urn.png");
        Sprite warTable = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaCave/Base/cb_war_table.png");
        Sprite shelf = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaCave/Base/cb_shelf.png");
        Sprite chest = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaCave/Base/cb_chest.png");

        ZoneTransitionManager25D zm = Object.FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        CameraFollow25D camFollow = Object.FindAnyObjectByType<CameraFollow25D>(FindObjectsInactive.Include);
        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        PlayerInventoryStatus25D inv = Object.FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        // 1. Build or rebuild FantasiaCastleInteriorRoot (never alters FantasiaCityRoot!)
        GameObject oldRoot = FindRoot(CastleRootName);
        if (oldRoot != null) Object.DestroyImmediate(oldRoot);

        GameObject castleRoot = new GameObject(CastleRootName);
        castleRoot.transform.position = Vector3.zero;
        if (camFollow != null) castleRoot.transform.rotation = camFollow.transform.rotation;
        castleRoot.AddComponent<Billboard25D>();

        FantasiaCastleInteriorMap25D castleMap = castleRoot.AddComponent<FantasiaCastleInteriorMap25D>();
        SerializedObject cSo = new SerializedObject(castleMap);
        cSo.FindProperty("spriteMaterial").objectReferenceValue = spriteMat;
        cSo.FindProperty("floorMarble").objectReferenceValue = floorMarble;
        cSo.FindProperty("floorBorder").objectReferenceValue = floorBorder;
        cSo.FindProperty("floorDiamond").objectReferenceValue = floorDiamond;
        cSo.FindProperty("carpetRoyal").objectReferenceValue = carpetRoyal;
        cSo.FindProperty("wallSE").objectReferenceValue = wallSE;
        cSo.FindProperty("wallSW").objectReferenceValue = wallSW;
        cSo.FindProperty("wallWindowSE").objectReferenceValue = wallWindowSE;
        cSo.FindProperty("wallWindowSW").objectReferenceValue = wallWindowSW;
        cSo.FindProperty("doorSE").objectReferenceValue = doorSE;
        cSo.FindProperty("throneSprite").objectReferenceValue = throne;
        cSo.FindProperty("pillarSprite").objectReferenceValue = pillar;
        cSo.FindProperty("brazierSprite").objectReferenceValue = brazier;
        cSo.FindProperty("benchSprite").objectReferenceValue = bench;
        cSo.FindProperty("urnSprite").objectReferenceValue = urn;
        cSo.FindProperty("warTableSprite").objectReferenceValue = warTable;
        cSo.FindProperty("shelfSprite").objectReferenceValue = shelf;
        cSo.FindProperty("chestSprite").objectReferenceValue = chest;
        cSo.ApplyModifiedPropertiesWithoutUndo();
        castleMap.BuildMap();

        // 2. Place 4 Royal Honor Guard Knights using existing sliced CityGuardKnightSheet sprites
        Dictionary<string, Sprite> guardSprites = AssetDatabase.LoadAllAssetsAtPath(GuardSheetPath)
            .OfType<Sprite>()
            .ToDictionary(s => s.name, s => s);
        if (!guardSprites.ContainsKey("CityGuardKnight_SE_0"))
        {
            ReplaceCityGuards.SliceGuardSheet();
            guardSprites = AssetDatabase.LoadAllAssetsAtPath(GuardSheetPath)
                .OfType<Sprite>()
                .ToDictionary(s => s.name, s => s);
        }

        guardSprites.TryGetValue("CityGuardKnight_SE_0", out Sprite gSE);
        guardSprites.TryGetValue("CityGuardKnight_SW_0", out Sprite gSW);
        guardSprites.TryGetValue("CityGuardKnight_NE_0", out Sprite gNE);
        guardSprites.TryGetValue("CityGuardKnight_NW_0", out Sprite gNW);

        if (gSE != null)
        {
            Vector2[] guardPos = castleMap.RoyalGuardPositionsLocal;
            string[] guardNames =
            {
                "RoyalGuard_Throne_L",
                "RoyalGuard_Throne_R",
                "RoyalGuard_Gate_L",
                "RoyalGuard_Gate_R",
            };
            string[] guardPrompts =
            {
                "[E] Cận vệ Ngai vàng (Trái)",
                "[E] Cận vệ Ngai vàng (Phải)",
                "[E] Vệ binh Hoàng gia",
                "[E] Vệ binh Hoàng gia",
            };
            NeighborNPC25D.DefaultFacing[] guardFacing =
            {
                NeighborNPC25D.DefaultFacing.SW,
                NeighborNPC25D.DefaultFacing.SE,
                NeighborNPC25D.DefaultFacing.SE,
                NeighborNPC25D.DefaultFacing.SW,
            };
            string[][] guardLines =
            {
                new[]
                {
                    "Cận vệ Hoàng gia: Đại điện ngai vàng luôn sẵn sàng đón tiếp những anh hùng đã giúp đỡ Kinh thành Fantasia.",
                    "Cận vệ Hoàng gia: Cánh trái là phòng Hội đồng chiến lược; cánh phải là kho báu Hoàng gia được canh giữ nghiêm ngặt."
                },
                new[]
                {
                    "Cận vệ Hoàng gia: Tộc Elf dưới thành phố ngầm vẫn giữ mối giao hảo tốt đẹp với triều đình dưới sự dẫn dắt của Delva.",
                    "Cận vệ Hoàng gia: Nếu muốn rèn luyện võ nghệ, hãy ghé Đấu trường Hoàng gia ở phía đông nam kinh thành gặp Rebecca."
                },
                new[]
                {
                    "Vệ binh Hoàng gia: Chào mừng quý khách vào Lâu đài Hoàng gia! Xin giữ trật tự trong đại sảnh.",
                    "Vệ binh Hoàng gia: Bước ra cửa gỗ đôi phía tây để quay lại quảng trường Kinh thành."
                },
                new[]
                {
                    "Vệ binh Hoàng gia: Dạo gần đây binh sĩ canh gác chặt hơn vì nghe tin có khe nứt Quỷ Giới xuất hiện ở phía bắc rừng khởi đầu.",
                    "Vệ binh Hoàng gia: Nếu có ý định thám hiểm, hãy chuẩn bị đồng hành thật vững mạnh!"
                }
            };

            for (int i = 0; i < guardPos.Length; i++)
            {
                GameObject gGo = new GameObject(guardNames[i]);
                gGo.transform.SetParent(castleRoot.transform, false);
                gGo.transform.localPosition = new Vector3(guardPos[i].x, guardPos[i].y, 0f);
                gGo.transform.localRotation = Quaternion.identity;
                gGo.transform.localScale = Vector3.one * 0.70f;

                SpriteRenderer gSr = gGo.AddComponent<SpriteRenderer>();
                gSr.sprite = guardFacing[i] == NeighborNPC25D.DefaultFacing.SW && gSW != null ? gSW : gSE;
                if (spriteMat != null) gSr.sharedMaterial = spriteMat;

                NeighborNPC25D npc = gGo.AddComponent<NeighborNPC25D>();
                SerializedObject nSo = new SerializedObject(npc);
                nSo.FindProperty("spriteRenderer").objectReferenceValue = gSr;
                if (player != null) nSo.FindProperty("playerTransform").objectReferenceValue = player.transform;
                if (inv != null) nSo.FindProperty("inventory").objectReferenceValue = inv;
                if (hud != null) nSo.FindProperty("hud").objectReferenceValue = hud;
                nSo.FindProperty("interactRadius").floatValue = 1.45f;
                nSo.FindProperty("defaultFacing").enumValueIndex = (int)guardFacing[i];
                nSo.FindProperty("idleSE").objectReferenceValue = gSE;
                nSo.FindProperty("idleSW").objectReferenceValue = gSW != null ? gSW : gSE;
                nSo.FindProperty("idleNE").objectReferenceValue = gNE != null ? gNE : gSE;
                nSo.FindProperty("idleNW").objectReferenceValue = gNW != null ? gNW : gSE;
                nSo.FindProperty("promptLabel").stringValue = guardPrompts[i];
                nSo.FindProperty("actionMode").enumValueIndex = (int)NeighborNPC25D.ActionMode.TalkOnly;

                SerializedProperty linesProp = nSo.FindProperty("dialogueLines");
                linesProp.arraySize = guardLines[i].Length;
                for (int l = 0; l < guardLines[i].Length; l++)
                {
                    linesProp.GetArrayElementAtIndex(l).stringValue = guardLines[i][l];
                }
                nSo.ApplyModifiedPropertiesWithoutUndo();
                npc.UpdateDepthSort();
            }
        }

        castleRoot.SetActive(false);

        // 3. Wire ZoneTransitionManager25D
        if (zm != null)
        {
            SerializedObject zmSo = new SerializedObject(zm);
            zmSo.FindProperty("fantasiaCastleRoot").objectReferenceValue = castleRoot;
            zmSo.FindProperty("fantasiaCastleMap").objectReferenceValue = castleMap;
            zmSo.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[SetupFantasiaCastleInterior] Built 20x14 Fantasia Royal Castle Interior and linked City_Royal_Castle entrance.");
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
