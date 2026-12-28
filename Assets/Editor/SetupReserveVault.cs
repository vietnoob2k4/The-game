using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds the clean 88x88 floating marble NPC Reserve Vault ("Điện Lưu Trữ / Kho Nhân Vật")
/// in FantasiaReserveVaultRoot — reachable EXCLUSIVELY via Teleport Pillars (no walking doors).
/// Features 4 wide, uncluttered color-coded marble showcase bays plus outer grand marble wings
/// and places an animated Return Teleport Pillar wired to all hub waypoints.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupReserveVault
{
    private const string MarkerPath = "Library/SetupReserveVault_v2.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string VaultFolder = "Assets/Sprites/FantasiaReserveVault";
    private const string PillarFolder = "Assets/Sprites/TeleportPillar";
    private const string IceFolder = "Assets/Sprites/FantasiaIceForest";
    private const string IceCityFolder = "Assets/Sprites/FantasiaIceCity";
    private const string VaultRootName = "FantasiaReserveVaultRoot";

    static SetupReserveVault()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Reserve NPC Vault (88x88)")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    public static void RunSetup(bool silent)
    {
        if (!Directory.Exists(VaultFolder))
        {
            if (!silent) Debug.LogError($"[SetupReserveVault] Missing folder: {VaultFolder}");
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

        Sprite floorMain = ConfigureSingle($"{VaultFolder}/vault_floor_main.png", new Vector2(0.5f, 0.50f));
        Sprite bayBlue = ConfigureSingle($"{VaultFolder}/vault_bay_blue.png", new Vector2(0.5f, 0.50f));
        Sprite bayGold = ConfigureSingle($"{VaultFolder}/vault_bay_gold.png", new Vector2(0.5f, 0.50f));
        Sprite bayJade = ConfigureSingle($"{VaultFolder}/vault_bay_jade.png", new Vector2(0.5f, 0.50f));
        Sprite bayViolet = ConfigureSingle($"{VaultFolder}/vault_bay_violet.png", new Vector2(0.5f, 0.50f));

        Sprite crystal = AssetDatabase.LoadAssetAtPath<Sprite>($"{IceFolder}/ice_crystal.png");
        Sprite lantern = AssetDatabase.LoadAssetAtPath<Sprite>($"{IceFolder}/ice_lantern.png");
        Sprite bench = AssetDatabase.LoadAssetAtPath<Sprite>($"{IceCityFolder}/ice_bench.png");
        Sprite urn = AssetDatabase.LoadAssetAtPath<Sprite>($"{IceCityFolder}/ice_urn.png");
        Sprite fountain = AssetDatabase.LoadAssetAtPath<Sprite>($"{IceCityFolder}/ice_fountain.png");

        ZoneTransitionManager25D zm = Object.FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        CameraFollow25D camFollow = Object.FindAnyObjectByType<CameraFollow25D>(FindObjectsInactive.Include);
        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        // 1. Copy hub waypoints from any existing TeleportPillar BEFORE touching scene
        List<TeleportPillar25D.WaypointEntry> existingWps = new List<TeleportPillar25D.WaypointEntry>();
        TeleportPillar25D[] allPillars = Object.FindObjectsByType<TeleportPillar25D>(FindObjectsInactive.Include);
        foreach (TeleportPillar25D p in allPillars)
        {
            SerializedObject pSo = new SerializedObject(p);
            SerializedProperty arr = pSo.FindProperty("allWaypoints");
            if (arr != null && arr.arraySize > 0)
            {
                for (int i = 0; i < arr.arraySize; i++)
                {
                    SerializedProperty el = arr.GetArrayElementAtIndex(i);
                    string id = el.FindPropertyRelative("id").stringValue;
                    if (id == "TP_Reserve_Vault") continue;
                    existingWps.Add(new TeleportPillar25D.WaypointEntry
                    {
                        id = id,
                        label = el.FindPropertyRelative("label").stringValue,
                        region = el.FindPropertyRelative("region").stringValue,
                        zone = (ZoneTransitionManager25D.ActiveZone)el.FindPropertyRelative("zone").enumValueIndex,
                        arrivalLocalPos = el.FindPropertyRelative("arrivalLocalPos").vector2Value,
                    });
                }
                break;
            }
        }

        // 2. Build 64x64 FantasiaReserveVaultRoot (initially inactive)
        GameObject oldVault = FindRoot(VaultRootName);
        if (oldVault != null) Object.DestroyImmediate(oldVault);

        GameObject vaultRoot = new GameObject(VaultRootName);
        vaultRoot.transform.position = Vector3.zero;
        if (camFollow != null) vaultRoot.transform.rotation = camFollow.transform.rotation;
        vaultRoot.AddComponent<Billboard25D>();
        vaultRoot.AddComponent<VaultStarDust25D>();

        FantasiaReserveVaultMap25D vaultMap = vaultRoot.AddComponent<FantasiaReserveVaultMap25D>();
        SerializedObject vSo = new SerializedObject(vaultMap);
        vSo.FindProperty("spriteMaterial").objectReferenceValue = spriteMat;
        vSo.FindProperty("floorMainSprite").objectReferenceValue = floorMain;
        vSo.FindProperty("bayBlueSprite").objectReferenceValue = bayBlue;
        vSo.FindProperty("bayGoldSprite").objectReferenceValue = bayGold;
        vSo.FindProperty("bayJadeSprite").objectReferenceValue = bayJade;
        vSo.FindProperty("bayVioletSprite").objectReferenceValue = bayViolet;
        vSo.FindProperty("crystalSprite").objectReferenceValue = crystal;
        vSo.FindProperty("lanternSprite").objectReferenceValue = lantern;
        vSo.FindProperty("benchSprite").objectReferenceValue = bench;
        vSo.FindProperty("urnSprite").objectReferenceValue = urn;
        vSo.FindProperty("fountainSprite").objectReferenceValue = fountain;
        vSo.ApplyModifiedPropertiesWithoutUndo();
        vaultMap.BuildVault();

        // 3. Place the Return Teleport Pillar inside South Bay at grid (32, 50.0)
        Sprite[] frames = new Sprite[8];
        for (int i = 0; i < 8; i++)
            frames[i] = AssetDatabase.LoadAssetAtPath<Sprite>($"{PillarFolder}/tp_pillar_{i}.png");

        existingWps.Add(new TeleportPillar25D.WaypointEntry
        {
            id = "TP_Reserve_Vault",
            label = "Điện Lưu Trữ (Kho Nhân Vật)",
            region = "Chỉ đến bằng dịch chuyển",
            zone = ZoneTransitionManager25D.ActiveZone.FantasiaReserveVault,
            arrivalLocalPos = vaultMap.SpawnLocalPosition,
        });

        GameObject tpGo = new GameObject("TP_Reserve_Vault");
        tpGo.transform.SetParent(vaultRoot.transform, false);
        Vector2 pPos = vaultMap.PillarLocalPosition;
        tpGo.transform.localPosition = new Vector3(pPos.x, pPos.y, 0f);
        tpGo.transform.localScale = Vector3.one * 0.78f;

        SpriteRenderer tpSr = tpGo.AddComponent<SpriteRenderer>();
        if (frames[0] != null) tpSr.sprite = frames[0];
        if (spriteMat != null) tpSr.sharedMaterial = spriteMat;

        TeleportPillar25D tp = tpGo.AddComponent<TeleportPillar25D>();
        SerializedObject tpSo = new SerializedObject(tp);
        tpSo.FindProperty("waypointId").stringValue = "TP_Reserve_Vault";
        tpSo.FindProperty("displayName").stringValue = "Điện Lưu Trữ";
        tpSo.FindProperty("regionLabel").stringValue = "Kho Nhân Vật";
        tpSo.FindProperty("spriteRenderer").objectReferenceValue = tpSr;
        tpSo.FindProperty("interactRadius").floatValue = 1.35f;
        if (player != null) tpSo.FindProperty("playerTransform").objectReferenceValue = player.transform;
        if (zm != null) tpSo.FindProperty("zoneManager").objectReferenceValue = zm;
        if (hud != null) tpSo.FindProperty("hud").objectReferenceValue = hud;

        SerializedProperty fArr = tpSo.FindProperty("frames");
        fArr.arraySize = frames.Length;
        for (int i = 0; i < frames.Length; i++)
            fArr.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];

        SerializedProperty wArr = tpSo.FindProperty("allWaypoints");
        wArr.arraySize = existingWps.Count;
        for (int i = 0; i < existingWps.Count; i++)
        {
            SerializedProperty el = wArr.GetArrayElementAtIndex(i);
            el.FindPropertyRelative("id").stringValue = existingWps[i].id;
            el.FindPropertyRelative("label").stringValue = existingWps[i].label;
            el.FindPropertyRelative("region").stringValue = existingWps[i].region;
            el.FindPropertyRelative("zone").enumValueIndex = (int)existingWps[i].zone;
            el.FindPropertyRelative("arrivalLocalPos").vector2Value = existingWps[i].arrivalLocalPos;
        }
        tpSo.ApplyModifiedPropertiesWithoutUndo();
        tp.UpdateDepthSort();

        vaultRoot.SetActive(false);

        // 4. Wire ZoneTransitionManager25D
        if (zm != null)
        {
            SerializedObject zmSo = new SerializedObject(zm);
            zmSo.FindProperty("fantasiaReserveVaultRoot").objectReferenceValue = vaultRoot;
            zmSo.FindProperty("fantasiaReserveVaultMap").objectReferenceValue = vaultMap;
            zmSo.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[SetupReserveVault] Built 88x88 Reserve NPC Vault ('Điện Lưu Trữ') accessible exclusively via Teleport Pillars.");

        // Place all stored reserve characters deterministically right after the vault exists
        SetupReserveVaultNPCs.RunSetup(silent: true);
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
