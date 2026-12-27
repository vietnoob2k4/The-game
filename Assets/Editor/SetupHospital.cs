using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Non-destructively adds the Hospital building to Phố Gym (GymStreetRoot) right beside the Gym,
/// creates the spacious 22x14 HospitalInteriorRoot (Fantasia-style modular 2:1 isometric tilemap),
/// places Bác sĩ Minh and Y tá Linh (HP/Stamina healing & medical supplies),
/// and wires ZoneTransitionManager25D.
/// </summary>
[InitializeOnLoad]
public static class SetupHospital
{
    private const string MarkerPath = "Library/SetupHospital_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string MainTiles = "Assets/Sprites/MainHouseTiles";
    private const string GymTiles = "Assets/Sprites/GymInteriorTiles";
    private const string CityTiles = "Assets/Sprites/CityStreetTiles";
    private const string HospTiles = "Assets/Sprites/HospitalInteriorTiles";
    private const string GymStreetRootName = "GymStreetRoot";
    private const string HospitalRootName = "HospitalInteriorRoot";

    static SetupHospital()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Hospital (Phố Gym + Interior)")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    private static void RunSetup(bool silent)
    {
        if (!Directory.Exists(HospTiles))
        {
            if (!silent) Debug.LogError($"[SetupHospital] Missing folder: {HospTiles}");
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

        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");
        if (spriteMat == null)
        {
            GameObject gymRoot = FindByNameInScene("GymInteriorRoot");
            if (gymRoot != null)
            {
                SpriteRenderer sr = gymRoot.GetComponentInChildren<SpriteRenderer>(true);
                if (sr != null) spriteMat = sr.sharedMaterial;
            }
        }

        // 1. Configure Hospital exterior building sprite on Phố Gym (pivot matches gym/apt bottom-right corner offset!)
        Sprite bldgHospitalSW = ConfigureTile($"{CityTiles}/city_bldg_hospital_sw.png", new Vector2(0.34f, 0.14f));

        // 2. Configure Hospital interior tiles & props
        Sprite floorWhite = ConfigureTile($"{HospTiles}/hospital_floor_white.png", new Vector2(0.5f, 0.6f));
        Sprite floorMint = ConfigureTile($"{HospTiles}/hospital_floor_mint.png", new Vector2(0.5f, 0.6f));
        Sprite floorLobby = ConfigureTile($"{HospTiles}/hospital_floor_lobby.png", new Vector2(0.5f, 0.6f));
        Sprite doorGlassSE = ConfigureTile($"{HospTiles}/hospital_door_glass_se.png", new Vector2(0.5324f, 0.1514f));
        Sprite propReceptionDesk = ConfigureTile($"{HospTiles}/hospital_reception_desk.png", new Vector2(0.5f, 0.14f));
        Sprite propWaitingBench = ConfigureTile($"{HospTiles}/hospital_waiting_bench.png", new Vector2(0.5f, 0.14f));
        Sprite propBed = ConfigureTile($"{HospTiles}/hospital_bed.png", new Vector2(0.5f, 0.14f));
        Sprite propIvMonitor = ConfigureTile($"{HospTiles}/hospital_iv_monitor.png", new Vector2(0.5f, 0.08f));
        Sprite propCurtainScreen = ConfigureTile($"{HospTiles}/hospital_curtain_screen.png", new Vector2(0.5f, 0.10f));
        Sprite propPharmacyCabinet = ConfigureTile($"{HospTiles}/hospital_pharmacy_cabinet.png", new Vector2(0.5f, 0.10f));
        Sprite propDoctorDesk = ConfigureTile($"{HospTiles}/hospital_doctor_desk.png", new Vector2(0.5f, 0.14f));
        Sprite propExamTable = ConfigureTile($"{HospTiles}/hospital_exam_table.png", new Vector2(0.5f, 0.14f));
        Sprite propCrossSign = ConfigureTile($"{HospTiles}/hospital_cross_sign.png", new Vector2(0.5f, 0.50f));

        // 3. Configure Doctor & Nurse 4-dir sprite sheets (SE, SW, NE, NW)
        Sprite[] doctorFrames = ConfigureCharSheet($"{HospTiles}/HospitalDoctor_Sheet.png", "HospitalDoctor");
        Sprite[] nurseFrames = ConfigureCharSheet($"{HospTiles}/HospitalNurse_Sheet.png", "HospitalNurse");

        // Shared assets from MainHouseTiles & GymInteriorTiles
        Sprite wallPlainSE = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/wall_plain_se.png");
        Sprite wallPlainSW = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/wall_plain_sw.png");
        Sprite wallWindowSE = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/wall_window_se.png");
        Sprite wallBathSW = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/wall_bath_sw.png");
        Sprite wallLowSE = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/wall_low_se.png");
        Sprite wallLowSW = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/wall_low_sw.png");
        Sprite propDoormat = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/prop_doormat.png");
        Sprite propPlant = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/prop_plant_monstera.png");
        Sprite propSinkMirror = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/prop_sink_mirror.png");
        Sprite wallAcSW = AssetDatabase.LoadAssetAtPath<Sprite>($"{GymTiles}/gym_wall_ac_sw.png");
        Sprite wallAcSE = AssetDatabase.LoadAssetAtPath<Sprite>($"{GymTiles}/gym_wall_ac_se.png");
        Sprite propWaterDispenser = AssetDatabase.LoadAssetAtPath<Sprite>($"{GymTiles}/gym_water_dispenser.png");

        // 4. Non-destructively update GymStreetRoot's hospital facade slot (keeps CatGirl_NPC, motorcycle, etc.)
        GameObject gymStreetRoot = FindByNameInScene(GymStreetRootName);
        if (gymStreetRoot != null)
        {
            ModularCityMap25D gsMap = gymStreetRoot.GetComponent<ModularCityMap25D>();
            if (gsMap != null)
            {
                SerializedObject gsSo = new SerializedObject(gsMap);
                gsSo.FindProperty("bldgHospitalSW").objectReferenceValue = bldgHospitalSW;
                gsSo.ApplyModifiedPropertiesWithoutUndo();
                gsMap.BuildMap();
            }
        }
        else if (!silent)
        {
            Debug.LogWarning("[SetupHospital] GymStreetRoot not found; skipping Phố Gym facade update.");
        }

        // 5. Create or rebuild HospitalInteriorRoot (matches GymInteriorRoot orientation & transform)
        GameObject hospRoot = FindByNameInScene(HospitalRootName);
        if (hospRoot == null)
        {
            hospRoot = new GameObject(HospitalRootName);
            GameObject gymRef = FindByNameInScene("GymInteriorRoot");
            if (gymRef != null)
            {
                hospRoot.transform.position = gymRef.transform.position;
                hospRoot.transform.rotation = gymRef.transform.rotation;
                hospRoot.transform.localScale = gymRef.transform.localScale;
            }
            else
            {
                hospRoot.transform.position = Vector3.zero;
                hospRoot.transform.rotation = Quaternion.Euler(30f, 45f, 0f);
            }
        }

        if (hospRoot.GetComponent<Billboard25D>() == null)
            hospRoot.AddComponent<Billboard25D>();

        HospitalInteriorMap25D hospMap = hospRoot.GetComponent<HospitalInteriorMap25D>();
        if (hospMap == null) hospMap = hospRoot.AddComponent<HospitalInteriorMap25D>();

        SerializedObject hSo = new SerializedObject(hospMap);
        hSo.FindProperty("spriteMaterial").objectReferenceValue = spriteMat;
        hSo.FindProperty("floorWhite").objectReferenceValue = floorWhite;
        hSo.FindProperty("floorMint").objectReferenceValue = floorMint;
        hSo.FindProperty("floorLobby").objectReferenceValue = floorLobby;
        hSo.FindProperty("wallPlainSE").objectReferenceValue = wallPlainSE;
        hSo.FindProperty("wallPlainSW").objectReferenceValue = wallPlainSW;
        hSo.FindProperty("wallWindowSE").objectReferenceValue = wallWindowSE;
        hSo.FindProperty("wallBathSW").objectReferenceValue = wallBathSW;
        hSo.FindProperty("wallLowSE").objectReferenceValue = wallLowSE;
        hSo.FindProperty("wallLowSW").objectReferenceValue = wallLowSW;
        hSo.FindProperty("wallAcSW").objectReferenceValue = wallAcSW;
        hSo.FindProperty("wallAcSE").objectReferenceValue = wallAcSE;
        hSo.FindProperty("doorGlassSE").objectReferenceValue = doorGlassSE;
        hSo.FindProperty("propDoormat").objectReferenceValue = propDoormat;
        hSo.FindProperty("propPlant").objectReferenceValue = propPlant;
        hSo.FindProperty("propSinkMirror").objectReferenceValue = propSinkMirror;
        hSo.FindProperty("propWaterDispenser").objectReferenceValue = propWaterDispenser;
        hSo.FindProperty("propReceptionDesk").objectReferenceValue = propReceptionDesk;
        hSo.FindProperty("propWaitingBench").objectReferenceValue = propWaitingBench;
        hSo.FindProperty("propBed").objectReferenceValue = propBed;
        hSo.FindProperty("propIvMonitor").objectReferenceValue = propIvMonitor;
        hSo.FindProperty("propCurtainScreen").objectReferenceValue = propCurtainScreen;
        hSo.FindProperty("propPharmacyCabinet").objectReferenceValue = propPharmacyCabinet;
        hSo.FindProperty("propDoctorDesk").objectReferenceValue = propDoctorDesk;
        hSo.FindProperty("propExamTable").objectReferenceValue = propExamTable;
        hSo.FindProperty("propCrossSign").objectReferenceValue = propCrossSign;
        hSo.ApplyModifiedPropertiesWithoutUndo();
        hospMap.BuildHospital();

        // 6. Place Bác sĩ Minh & Y tá Linh
        PlayerMover25D playerMover = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        PlayerInventoryStatus25D inv = Object.FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);

        PlaceStaffNpc(
            hospRoot.transform,
            "HospitalDoctor_NPC",
            hospMap.DoctorNpcLocal,
            0.60f,
            spriteMat,
            doctorFrames,
            HospitalDoctorNPC25D.StaffRole.Doctor,
            HospitalDoctorNPC25D.DefaultFacing.SE,
            "[E] Bác sĩ Minh",
            new[]
            {
                "Bác sĩ Minh: Chào bạn! Nhìn bạn hơi mệt đấy, để tôi kiểm tra chỉ số HP cho nhé.",
                "Bác sĩ Minh: Dù đánh nhau ở Fantasia hay tập quá sức ở Phòng Gym, cứ vào đây là khỏe lại ngay!",
                "Bác sĩ Minh: Mang theo Túi sơ cứu khi đi xa nhé — rất hữu ích lúc nguy cấp."
            },
            playerMover != null ? playerMover.transform : null,
            inv,
            hud);

        PlaceStaffNpc(
            hospRoot.transform,
            "HospitalNurse_NPC",
            hospMap.NurseNpcLocal,
            0.58f,
            spriteMat,
            nurseFrames != null && nurseFrames.Length == 4 ? nurseFrames : doctorFrames,
            HospitalDoctorNPC25D.StaffRole.Nurse,
            HospitalDoctorNPC25D.DefaultFacing.SE,
            "[E] Y tá Linh",
            new[]
            {
                "Y tá Linh: Chào mừng đến Bệnh viện Phố Gym! Bạn cần sơ cứu nhanh hay mua thuốc bổ ạ?",
                "Y tá Linh: Phòng khám Bác sĩ Minh nằm ngay phía trong bên trái, khu giường bệnh ở phía sau nhé!",
                "Y tá Linh: Uống đủ nước và nghỉ ngơi đầy đủ thì chiến đấu mới bền sức được nha!"
            },
            playerMover != null ? playerMover.transform : null,
            inv,
            hud);

        hospRoot.SetActive(false);

        // 7. Wire ZoneTransitionManager25D
        ZoneTransitionManager25D zm = Object.FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        if (zm != null)
        {
            SerializedObject zmSo = new SerializedObject(zm);
            zmSo.FindProperty("hospitalInteriorRoot").objectReferenceValue = hospRoot;
            zmSo.FindProperty("hospitalInteriorMap").objectReferenceValue = hospMap;
            zmSo.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);
        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[SetupHospital] Added Hospital building on Phố Gym and built 22x14 HospitalInteriorRoot with Bác sĩ Minh & Y tá Linh.");
    }

    private static void PlaceStaffNpc(
        Transform parent,
        string objName,
        Vector2 localPos,
        float scale,
        Material mat,
        Sprite[] frames,
        HospitalDoctorNPC25D.StaffRole role,
        HospitalDoctorNPC25D.DefaultFacing facing,
        string promptLabel,
        string[] lines,
        Transform playerTf,
        PlayerInventoryStatus25D inv,
        GameHUD25D hud)
    {
        Transform old = parent.Find(objName);
        if (old != null) Object.DestroyImmediate(old.gameObject);

        GameObject go = new GameObject(objName);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);
        go.transform.localScale = Vector3.one * scale;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        if (mat != null) sr.sharedMaterial = mat;
        if (frames != null && frames.Length > 0 && frames[0] != null) sr.sprite = frames[0];

        HospitalDoctorNPC25D npc = go.AddComponent<HospitalDoctorNPC25D>();
        SerializedObject so = new SerializedObject(npc);
        so.FindProperty("spriteRenderer").objectReferenceValue = sr;
        so.FindProperty("playerTransform").objectReferenceValue = playerTf;
        so.FindProperty("inventory").objectReferenceValue = inv;
        so.FindProperty("hud").objectReferenceValue = hud;
        so.FindProperty("staffRole").enumValueIndex = (int)role;
        so.FindProperty("defaultFacing").enumValueIndex = (int)facing;
        so.FindProperty("promptLabel").stringValue = promptLabel;
        if (frames != null && frames.Length >= 4)
        {
            so.FindProperty("idleSE").objectReferenceValue = frames[0];
            so.FindProperty("idleSW").objectReferenceValue = frames[1];
            so.FindProperty("idleNE").objectReferenceValue = frames[2];
            so.FindProperty("idleNW").objectReferenceValue = frames[3];
        }
        SerializedProperty arr = so.FindProperty("dialogueLines");
        arr.arraySize = lines.Length;
        for (int i = 0; i < lines.Length; i++)
            arr.GetArrayElementAtIndex(i).stringValue = lines[i];
        so.ApplyModifiedPropertiesWithoutUndo();
        npc.UpdateDepthSort();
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

    private static Sprite[] ConfigureCharSheet(string assetPath, string prefix)
    {
        if (!File.Exists(assetPath)) return null;
        TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (imp != null)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Multiple;
            imp.spritePixelsPerUnit = 100f;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.filterMode = FilterMode.Bilinear;
            imp.textureCompression = TextureImporterCompression.Uncompressed;

            int cellW = 160;
            int cellH = 224;
            string[] dirs = { "SE", "SW", "NE", "NW" };
            SpriteMetaData[] metas = new SpriteMetaData[4];
            for (int i = 0; i < 4; i++)
            {
                metas[i] = new SpriteMetaData
                {
                    name = $"{prefix}_{dirs[i]}",
                    rect = new Rect(i * cellW, 0, cellW, cellH),
                    alignment = (int)SpriteAlignment.Custom,
                    pivot = new Vector2(0.5f, 0.04f)
                };
            }
#pragma warning disable CS0618
            imp.spritesheet = metas;
#pragma warning restore CS0618
            imp.SaveAndReimport();
        }

        Object[] all = AssetDatabase.LoadAllAssetsAtPath(assetPath);
        Sprite[] ordered = new Sprite[4];
        string[] dnames = { "_SE", "_SW", "_NE", "_NW" };
        foreach (Object o in all)
        {
            if (o is Sprite sp)
            {
                for (int i = 0; i < 4; i++)
                    if (sp.name.EndsWith(dnames[i])) ordered[i] = sp;
            }
        }
        return ordered;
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
