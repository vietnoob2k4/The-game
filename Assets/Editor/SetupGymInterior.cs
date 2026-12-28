using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Rebuilds GymInteriorRoot as a spacious 22x14 flagship fitness center
/// (Fantasia-style modular 2:1 isometric tilemap) and re-anchors Yaya, Chunli, and Cammy.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupGymInterior
{
    private const string MarkerPath = "Library/SetupGymInterior_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string MainTiles = "Assets/Sprites/MainHouseTiles";
    private const string GymTiles = "Assets/Sprites/GymInteriorTiles";
    private const string RootName = "GymInteriorRoot";

    static SetupGymInterior()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Gym Interior (Fantasia Style)")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    private static void RunSetup(bool silent)
    {
        if (!Directory.Exists(GymTiles))
        {
            if (!silent) Debug.LogError($"[SetupGymInterior] Missing folder: {GymTiles}");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        GameObject root = FindByNameInScene(RootName);
        if (root == null)
        {
            if (!silent) Debug.LogError($"[SetupGymInterior] Missing {RootName}.");
            return;
        }

        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");
        Transform oldBg = root.transform.Find("GymInterior_BG");
        if (oldBg != null)
        {
            SpriteRenderer osr = oldBg.GetComponent<SpriteRenderer>();
            if (osr != null && osr.sharedMaterial != null) spriteMat = osr.sharedMaterial;
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        Sprite floorGymDark = ConfigureTile($"{GymTiles}/gym_floor_dark.png", new Vector2(0.5f, 0.6f));
        Sprite floorGymSlate = ConfigureTile($"{GymTiles}/gym_floor_slate.png", new Vector2(0.5f, 0.6f));
        Sprite floorLocker = ConfigureTile($"{GymTiles}/gym_floor_locker.png", new Vector2(0.5f, 0.6f));
        Sprite gymWallMirrorSW = ConfigureTile($"{GymTiles}/gym_wall_mirror_sw.png", new Vector2(0.4699f, 0.18f));
        Sprite gymWallAcSW = ConfigureTile($"{GymTiles}/gym_wall_ac_sw.png", new Vector2(0.4665f, 0.18f));
        Sprite gymWallAcSE = ConfigureTile($"{GymTiles}/gym_wall_ac_se.png", new Vector2(0.5335f, 0.18f));
        Sprite gymDoorGlassSE = ConfigureTile($"{GymTiles}/gym_door_glass_se.png", new Vector2(0.5324f, 0.1514f));
        Sprite gymLowWoodSW = ConfigureTile($"{GymTiles}/gym_low_wood_sw.png", new Vector2(0.4472f, 0.2433f));

        Sprite propLockers = ConfigureTile($"{GymTiles}/gym_lockers.png", new Vector2(0.5f, 0.14f));
        Sprite propPunchingBag = ConfigureTile($"{GymTiles}/gym_punching_bag.png", new Vector2(0.5f, 0.14f));
        Sprite propDumbbellRack = ConfigureTile($"{GymTiles}/gym_dumbbell_rack.png", new Vector2(0.5f, 0.14f));
        Sprite propWeightBench = ConfigureTile($"{GymTiles}/gym_weight_bench.png", new Vector2(0.5f, 0.14f));
        Sprite propSquatRack = ConfigureTile($"{GymTiles}/gym_squat_rack.png", new Vector2(0.5f, 0.14f));
        Sprite propCableMachine = ConfigureTile($"{GymTiles}/gym_cable_machine.png", new Vector2(0.5f, 0.14f));
        Sprite propTreadmill = ConfigureTile($"{GymTiles}/gym_treadmill.png", new Vector2(0.5f, 0.14f));
        Sprite propYogaRack = ConfigureTile($"{GymTiles}/gym_yoga_rack.png", new Vector2(0.5f, 0.14f));
        Sprite propMedballRack = ConfigureTile($"{GymTiles}/gym_medball_rack.png", new Vector2(0.5f, 0.14f));
        Sprite propReceptionDesk = ConfigureTile($"{GymTiles}/gym_reception_desk.png", new Vector2(0.5f, 0.14f));
        Sprite propLockerBench = ConfigureTile($"{GymTiles}/gym_locker_bench.png", new Vector2(0.5f, 0.14f));
        Sprite propWaterDispenser = ConfigureTile($"{GymTiles}/gym_water_dispenser.png", new Vector2(0.5f, 0.14f));
        Sprite propPlateTree = ConfigureTile($"{GymTiles}/gym_plate_tree.png", new Vector2(0.5f, 0.14f));
        Sprite propBodyScale = ConfigureTile($"{GymTiles}/gym_body_scale.png", new Vector2(0.5f, 0.14f));
        Sprite propWaitingBench = ConfigureTile($"{GymTiles}/gym_waiting_bench.png", new Vector2(0.5f, 0.14f));
        Sprite propYogaMatsFlat = ConfigureTile($"{GymTiles}/gym_yoga_mats_flat.png", new Vector2(0.5f, 0.50f));
        Sprite propTowelBasket = ConfigureTile($"{GymTiles}/gym_towel_basket.png", new Vector2(0.5f, 0.14f));

        // Shared MainHouseTiles assets
        Sprite floorWood0 = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/floor_wood_0.png");
        Sprite floorWood1 = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/floor_wood_1.png");
        Sprite wallPlainSE = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/wall_plain_se.png");
        Sprite wallPlainSW = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/wall_plain_sw.png");
        Sprite wallWindowSE = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/wall_window_se.png");
        Sprite wallBathSW = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/wall_bath_sw.png");
        Sprite wallLowSE = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/wall_low_se.png");
        Sprite propDoormat = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/prop_doormat.png");
        Sprite propPlant = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/prop_plant_monstera.png");
        Sprite propSinkMirror = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/prop_sink_mirror.png");
        Sprite propShower = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/prop_shower.png");

        if (floorGymDark == null)
        {
            if (!silent) Debug.LogError("[SetupGymInterior] Failed to load gym_floor_dark.png.");
            return;
        }

        if (oldBg != null) Object.DestroyImmediate(oldBg.gameObject);
        Transform oldProps = root.transform.Find("Props");
        if (oldProps != null) Object.DestroyImmediate(oldProps.gameObject);

        ApartmentWalkBounds25D legacyBounds = root.GetComponent<ApartmentWalkBounds25D>();
        if (legacyBounds != null) legacyBounds.enabled = false;

        GymInteriorMap25D map = root.GetComponent<GymInteriorMap25D>();
        if (map == null) map = root.AddComponent<GymInteriorMap25D>();

        SerializedObject so = new SerializedObject(map);
        so.FindProperty("spriteMaterial").objectReferenceValue = spriteMat;
        so.FindProperty("floorWood0").objectReferenceValue = floorWood0;
        so.FindProperty("floorWood1").objectReferenceValue = floorWood1;
        so.FindProperty("floorGymDark").objectReferenceValue = floorGymDark;
        so.FindProperty("floorGymSlate").objectReferenceValue = floorGymSlate;
        so.FindProperty("floorLocker").objectReferenceValue = floorLocker;
        so.FindProperty("wallPlainSE").objectReferenceValue = wallPlainSE;
        so.FindProperty("wallPlainSW").objectReferenceValue = wallPlainSW;
        so.FindProperty("wallWindowSE").objectReferenceValue = wallWindowSE;
        so.FindProperty("wallBathSW").objectReferenceValue = wallBathSW;
        so.FindProperty("wallLowSE").objectReferenceValue = wallLowSE;
        so.FindProperty("gymWallMirrorSW").objectReferenceValue = gymWallMirrorSW;
        so.FindProperty("gymWallAcSW").objectReferenceValue = gymWallAcSW;
        so.FindProperty("gymWallAcSE").objectReferenceValue = gymWallAcSE;
        so.FindProperty("gymDoorGlassSE").objectReferenceValue = gymDoorGlassSE;
        so.FindProperty("gymLowWoodSW").objectReferenceValue = gymLowWoodSW;
        so.FindProperty("propDoormat").objectReferenceValue = propDoormat;
        so.FindProperty("propPlant").objectReferenceValue = propPlant;
        so.FindProperty("propSinkMirror").objectReferenceValue = propSinkMirror;
        so.FindProperty("propShower").objectReferenceValue = propShower;
        so.FindProperty("propLockers").objectReferenceValue = propLockers;
        so.FindProperty("propPunchingBag").objectReferenceValue = propPunchingBag;
        so.FindProperty("propDumbbellRack").objectReferenceValue = propDumbbellRack;
        so.FindProperty("propWeightBench").objectReferenceValue = propWeightBench;
        so.FindProperty("propSquatRack").objectReferenceValue = propSquatRack;
        so.FindProperty("propCableMachine").objectReferenceValue = propCableMachine;
        so.FindProperty("propTreadmill").objectReferenceValue = propTreadmill;
        so.FindProperty("propYogaRack").objectReferenceValue = propYogaRack;
        so.FindProperty("propMedballRack").objectReferenceValue = propMedballRack;
        so.FindProperty("propReceptionDesk").objectReferenceValue = propReceptionDesk;
        so.FindProperty("propLockerBench").objectReferenceValue = propLockerBench;
        so.FindProperty("propWaterDispenser").objectReferenceValue = propWaterDispenser;
        so.FindProperty("propPlateTree").objectReferenceValue = propPlateTree;
        so.FindProperty("propBodyScale").objectReferenceValue = propBodyScale;
        so.FindProperty("propWaitingBench").objectReferenceValue = propWaitingBench;
        so.FindProperty("propYogaMatsFlat").objectReferenceValue = propYogaMatsFlat;
        so.FindProperty("propTowelBasket").objectReferenceValue = propTowelBasket;
        so.ApplyModifiedPropertiesWithoutUndo();
        map.BuildGym();

        // Re-anchor Yaya (GymManager_NPC)
        Transform yayaTf = root.transform.Find("GymManager_NPC");
        if (yayaTf != null)
        {
            Vector2 yp = map.YayaNpcLocal;
            yayaTf.localPosition = new Vector3(yp.x, yp.y, 0f);
            yayaTf.localScale = Vector3.one * 0.60f;
            NeighborNPC25D yaya = yayaTf.GetComponent<NeighborNPC25D>();
            if (yaya != null) yaya.UpdateDepthSort();
        }

        // Re-anchor Chunli & Cammy patrol paths in local space!
        RewirePatrol(root.transform, "GymGirlBlue_NPC", map.ChunliPatrolLocal, 0.60f);
        RewirePatrol(root.transform, "GymGirlBlonde_NPC", map.CammyPatrolLocal, 0.60f);

        ZoneTransitionManager25D zm = Object.FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        if (zm != null)
        {
            SerializedObject zmSo = new SerializedObject(zm);
            zmSo.FindProperty("gymInteriorMap").objectReferenceValue = map;
            zmSo.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);
        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[SetupGymInterior] Rebuilt GymInteriorRoot as spacious 22x14 2:1 isometric gym.");
    }

    private static void RewirePatrol(Transform parent, string npcName, Vector2[] localWaypoints, float scale)
    {
        Transform t = parent.Find(npcName);
        if (t == null || localWaypoints == null || localWaypoints.Length == 0) return;
        t.localPosition = new Vector3(localWaypoints[0].x, localWaypoints[0].y, 0f);
        t.localScale = Vector3.one * scale;
        GymPatrolNPC25D p = t.GetComponent<GymPatrolNPC25D>();
        if (p != null)
        {
            SerializedObject pSo = new SerializedObject(p);
            pSo.FindProperty("walkBounds").objectReferenceValue = null;
            SerializedProperty arr = pSo.FindProperty("waypointsLocal");
            arr.arraySize = localWaypoints.Length;
            for (int i = 0; i < localWaypoints.Length; i++)
                arr.GetArrayElementAtIndex(i).vector2Value = localWaypoints[i];
            pSo.ApplyModifiedPropertiesWithoutUndo();
            p.UpdateDepthSort();
        }
    }

    private static Sprite ConfigureTile(string assetPath, Vector2 pivot)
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
            imp.filterMode = FilterMode.Bilinear;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            TextureImporterSettings st = new TextureImporterSettings();
            imp.ReadTextureSettings(st);
            st.spriteAlignment = (int)SpriteAlignment.Custom;
            st.spritePivot = pivot;
            imp.SetTextureSettings(st);
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private static GameObject FindByNameInScene(string targetName)
    {
        Scene scene = SceneManager.GetActiveScene();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == targetName) return root;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == targetName) return t.gameObject;
        }
        return null;
    }
}
