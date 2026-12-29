using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Configures the 8 animated Teleport Pillar frames in Assets/Sprites/TeleportPillar/
/// and places 7 interconnected Teleport Pillars across Fantasia (96x72), City Street & MainHouse:
///   1. Rừng Khởi Đầu (Spawn/Cottage)
///   2. Làng Khởi Đầu (Village Square)
///   3. Cánh Đồng Lúa Vàng (SE Wheat Kingdom crossroads)
///   4. Cửa Hang Cổ Đại (East Cave Entrance)
///   5. Trại Goblin Tây Nam (SW Goblin Camp)
///   6. Phố Chung Cư (City Street)
///   7. Phòng Của Tôi (MainHouse — Real World)
/// Ensures UpgradeFantasiaForestV2 runs first if its marker isn't present yet.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupTeleportPillars
{
    private const string MarkerPath = "Library/SetupTeleportPillars_v4.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string PillarDir = "Assets/Sprites/TeleportPillar";

    private struct PillarDef
    {
        public string id;
        public string label;
        public string region;
        public GameObject root;
        public ZoneTransitionManager25D.ActiveZone zone;
        public Vector2 pos;
        public Vector2 arr;
        public float sc;
        public float ir;
    }

    static SetupTeleportPillars()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Teleport Pillars")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    private static void RunSetup(bool silent)
    {
        if (!Directory.Exists(PillarDir))
        {
            if (!silent) Debug.LogError($"[SetupTeleportPillars] Missing directory: {PillarDir}");
            return;
        }

        // Ensure FantasiaForest is already expanded to 96x72 before anchoring pillar coordinates!
        if (!File.Exists("Library/UpgradeFantasiaForestV2.done"))
        {
            UpgradeFantasiaForestV2.MenuRunUpgrade();
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        Sprite[] frames = new Sprite[8];
        for (int i = 0; i < 8; i++)
        {
            frames[i] = Cfg($"{PillarDir}/tp_pillar_{i}.png", new Vector2(0.5f, 0.14f));
        }
        if (frames[0] == null)
        {
            if (!silent) Debug.LogError("[SetupTeleportPillars] Missing tp_pillar_0.png.");
            return;
        }

        GameObject forestRoot = FindByNameInScene("FantasiaForestRoot");
        GameObject cityRoot = FindByNameInScene("FantasiaCityRoot");
        GameObject arenaRoot = FindByNameInScene("FantasiaArenaRoot");
        GameObject demonRoot = FindByNameInScene("FantasiaDemonRealmRoot");
        GameObject japanRoot = FindByNameInScene("FantasiaJapanRoot");
        GameObject mikoRoot = FindByNameInScene("FantasiaMikoShrineRoot");
        GameObject ninjaRoot = FindByNameInScene("FantasiaNinjaRoot");
        GameObject skeletonRoot = FindByNameInScene("FantasiaSkeletonRealmRoot");
        GameObject iceForestRoot = FindByNameInScene("FantasiaIceForestRoot");
        GameObject iceCityRoot = FindByNameInScene("FantasiaIceCityRoot");
        GameObject beachRoot = FindByNameInScene("FantasiaBeachRoot");
        GameObject chinaRoot = FindByNameInScene("FantasiaChinaRoot");
        GameObject desertRoot = FindByNameInScene("FantasiaDesertRoot");
        GameObject streetRoot = FindByNameInScene("StreetRoot");
        GameObject houseRoot = FindByNameInScene("HouseRoot");
        GameObject vaultRoot = FindByNameInScene("FantasiaReserveVaultRoot");
        FantasiaForestMap25D forestMap = forestRoot != null ? forestRoot.GetComponent<FantasiaForestMap25D>() : null;
        FantasiaCityMap25D cityMap = cityRoot != null ? cityRoot.GetComponent<FantasiaCityMap25D>() : null;
        FantasiaArenaMap25D arenaMap = arenaRoot != null ? arenaRoot.GetComponent<FantasiaArenaMap25D>() : null;
        FantasiaDemonRealmMap25D demonMap = demonRoot != null ? demonRoot.GetComponent<FantasiaDemonRealmMap25D>() : null;
        FantasiaJapanMap25D japanMap = japanRoot != null ? japanRoot.GetComponent<FantasiaJapanMap25D>() : null;
        FantasiaMikoShrineMap25D mikoMap = mikoRoot != null ? mikoRoot.GetComponent<FantasiaMikoShrineMap25D>() : null;
        FantasiaNinjaVillageMap25D ninjaMap = ninjaRoot != null ? ninjaRoot.GetComponent<FantasiaNinjaVillageMap25D>() : null;
        FantasiaSkeletonRealmMap25D skeletonMap = skeletonRoot != null ? skeletonRoot.GetComponent<FantasiaSkeletonRealmMap25D>() : null;
        FantasiaIceForestMap25D iceForestMap = iceForestRoot != null ? iceForestRoot.GetComponent<FantasiaIceForestMap25D>() : null;
        FantasiaIceCityMap25D iceCityMap = iceCityRoot != null ? iceCityRoot.GetComponent<FantasiaIceCityMap25D>() : null;
        FantasiaBeachMap25D beachMap = beachRoot != null ? beachRoot.GetComponent<FantasiaBeachMap25D>() : null;
        FantasiaChinaMap25D chinaMap = chinaRoot != null ? chinaRoot.GetComponent<FantasiaChinaMap25D>() : null;
        FantasiaDesertMap25D desertMap = desertRoot != null ? desertRoot.GetComponent<FantasiaDesertMap25D>() : null;
        GameObject amazonRoot = FindByNameInScene("FantasiaAmazonRoot");
        FantasiaAmazonMap25D amazonMap = amazonRoot != null ? amazonRoot.GetComponent<FantasiaAmazonMap25D>() : null;
        GameObject minotaurRoot = FindByNameInScene("FantasiaMinotaurCaveRoot");
        FantasiaMinotaurCaveMap25D minotaurMap = minotaurRoot != null ? minotaurRoot.GetComponent<FantasiaMinotaurCaveMap25D>() : null;
        ModularCityMap25D streetMap = streetRoot != null ? streetRoot.GetComponent<ModularCityMap25D>() : null;
        MainHouseMap25D houseMap = houseRoot != null ? houseRoot.GetComponent<MainHouseMap25D>() : null;
        FantasiaReserveVaultMap25D vaultMap = vaultRoot != null ? vaultRoot.GetComponent<FantasiaReserveVaultMap25D>() : null;
        ZoneTransitionManager25D zm = Object.FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        if (forestRoot == null || forestMap == null)
        {
            if (!silent) Debug.LogWarning("[SetupTeleportPillars] Missing FantasiaForestRoot or FantasiaForestMap25D.");
            return;
        }

        Vector2 pSpawn = forestMap.GridToLocal(22f, 20.5f);
        Vector2 aSpawn = forestMap.GridToLocal(22f, 21.9f);
        Vector2 pVillage = forestMap.GridToLocal(45.4f, 37.2f);
        Vector2 aVillage = forestMap.GridToLocal(45.8f, 38.6f);
        Vector2 pField = forestMap.GridToLocal(74f, 51f);
        Vector2 aField = forestMap.GridToLocal(74f, 52.4f);
        Vector2 pCave = forestMap.GridToLocal(67.5f, 11.5f);
        Vector2 aCave = forestMap.GridToLocal(67.5f, 12.9f);
        Vector2 pGoblin = forestMap.GridToLocal(13f, 56f);
        Vector2 aGoblin = forestMap.GridToLocal(13.5f, 57.2f);
        Vector2 pCity = streetMap != null ? streetMap.GridToLocal(14.8f, 3.4f) : new Vector2(0.4f, -0.2f);
        Vector2 aCity = streetMap != null ? streetMap.StreetFantasiaReturnLocal : new Vector2(0.4f, -0.8f);
        Vector2 pHouse = houseMap != null ? houseMap.GridToLocal(8.0f, 3.6f) : new Vector2(0.9f, -0.2f);
        Vector2 aHouse = houseMap != null ? houseMap.GridToLocal(8.0f, 4.6f) : new Vector2(0.27f, -0.515f);
        Vector2 pVault = vaultMap != null ? vaultMap.PillarLocalPosition : new Vector2(-8.46f, -4.23f);
        Vector2 aVault = vaultMap != null ? vaultMap.SpawnLocalPosition : new Vector2(-9.40f, -4.70f);

        var defList = new System.Collections.Generic.List<PillarDef>
        {
            new PillarDef { id = "TP_Fantasia_Spawn",   label = "Rừng Khởi Đầu",               region = "Fantasia",                 root = forestRoot, zone = ZoneTransitionManager25D.ActiveZone.FantasiaForest, pos = pSpawn,   arr = aSpawn,   sc = 0.72f, ir = 1.2f },
            new PillarDef { id = "TP_Fantasia_Village", label = "Làng Khởi Đầu",               region = "Fantasia",                 root = forestRoot, zone = ZoneTransitionManager25D.ActiveZone.FantasiaForest, pos = pVillage, arr = aVillage, sc = 0.72f, ir = 1.2f },
            new PillarDef { id = "TP_Fantasia_Field",   label = "Cánh Đồng Lúa Vàng",          region = "Fantasia",                 root = forestRoot, zone = ZoneTransitionManager25D.ActiveZone.FantasiaForest, pos = pField,   arr = aField,   sc = 0.72f, ir = 1.2f },
            new PillarDef { id = "TP_Fantasia_Cave",    label = "Cửa Hang Cổ Đại",             region = "Fantasia",                 root = forestRoot, zone = ZoneTransitionManager25D.ActiveZone.FantasiaForest, pos = pCave,    arr = aCave,    sc = 0.72f, ir = 1.2f },
            new PillarDef { id = "TP_Fantasia_Goblin",  label = "Trại Goblin Tây Nam",         region = "Fantasia",                 root = forestRoot, zone = ZoneTransitionManager25D.ActiveZone.FantasiaForest, pos = pGoblin,  arr = aGoblin,  sc = 0.72f, ir = 1.2f },
        };
        if (cityRoot != null && cityMap != null)
            defList.Add(new PillarDef { id = "TP_Fantasia_City", label = "Kinh thành Fantasia", region = "Fantasia", root = cityRoot, zone = ZoneTransitionManager25D.ActiveZone.FantasiaCity, pos = cityMap.GridToLocal(12.2f, 24.4f), arr = cityMap.GridToLocal(12.2f, 26.0f), sc = 0.72f, ir = 1.2f });
        if (arenaRoot != null && arenaMap != null)
            defList.Add(new PillarDef { id = "TP_Fantasia_Arena", label = "Đấu Trường", region = "Fantasia", root = arenaRoot, zone = ZoneTransitionManager25D.ActiveZone.FantasiaArena, pos = arenaMap.GridToLocal(13.2f, 25.4f), arr = arenaMap.GridToLocal(13.2f, 27.0f), sc = 0.72f, ir = 1.2f });
        if (demonRoot != null && demonMap != null)
            defList.Add(new PillarDef { id = "TP_Fantasia_DemonRealm", label = "Quỷ Giới", region = "Fantasia", root = demonRoot, zone = ZoneTransitionManager25D.ActiveZone.FantasiaDemonRealm, pos = demonMap.GridToLocal(11.8f, 30.2f), arr = demonMap.GridToLocal(11.8f, 32.0f), sc = 0.72f, ir = 1.25f });
        if (japanRoot != null && japanMap != null)
            defList.Add(new PillarDef { id = "TP_Fantasia_Japan", label = "Vùng Đất Nhật Bản", region = "Fantasia", root = japanRoot, zone = ZoneTransitionManager25D.ActiveZone.FantasiaJapan, pos = japanMap.GridToLocal(25.6f, 43.4f), arr = japanMap.GridToLocal(25.6f, 45.2f), sc = 0.72f, ir = 1.2f });
        if (mikoRoot != null && mikoMap != null)
            defList.Add(new PillarDef { id = "TP_Fantasia_MikoShrine", label = "Đền Thờ Miko", region = "Fantasia", root = mikoRoot, zone = ZoneTransitionManager25D.ActiveZone.FantasiaMikoShrine, pos = mikoMap.GridToLocal(23.6f, 39.2f), arr = mikoMap.GridToLocal(23.6f, 41.0f), sc = 0.72f, ir = 1.2f });
        if (ninjaRoot != null && ninjaMap != null)
            defList.Add(new PillarDef { id = "TP_Fantasia_NinjaVillage", label = "Làng Ninja", region = "Fantasia", root = ninjaRoot, zone = ZoneTransitionManager25D.ActiveZone.FantasiaNinjaVillage, pos = ninjaMap.GridToLocal(39.4f, 69.5f), arr = ninjaMap.GridToLocal(39.4f, 71.5f), sc = 0.72f, ir = 1.25f });
        if (skeletonRoot != null && skeletonMap != null)
            defList.Add(new PillarDef { id = "TP_Fantasia_SkeletonRealm", label = "Lãnh Địa Người Xương", region = "Fantasia", root = skeletonRoot, zone = ZoneTransitionManager25D.ActiveZone.FantasiaSkeletonRealm, pos = skeletonMap.GridToLocal(41.4f, 73.0f), arr = skeletonMap.GridToLocal(41.4f, 75.0f), sc = 0.72f, ir = 1.25f });
        if (iceForestRoot != null && iceForestMap != null)
            defList.Add(new PillarDef { id = "TP_Fantasia_IceForest", label = "Rừng Băng Giá", region = "Fantasia", root = iceForestRoot, zone = ZoneTransitionManager25D.ActiveZone.FantasiaIceForest, pos = iceForestMap.GridToLocal(35.6f, 62.6f), arr = iceForestMap.GridToLocal(35.6f, 64.5f), sc = 0.72f, ir = 1.2f });
        if (iceCityRoot != null && iceCityMap != null)
            defList.Add(new PillarDef { id = "TP_Fantasia_IceCity", label = "Thành Phố Băng Giá", region = "Fantasia", root = iceCityRoot, zone = ZoneTransitionManager25D.ActiveZone.FantasiaIceCity, pos = iceCityMap.GridToLocal(33.6f, 58.6f), arr = iceCityMap.GridToLocal(33.6f, 60.5f), sc = 0.72f, ir = 1.2f });
        if (beachRoot != null && beachMap != null)
            defList.Add(new PillarDef { id = "TP_Fantasia_Beach", label = "Bãi Biển Thiên Đường", region = "Fantasia", root = beachRoot, zone = ZoneTransitionManager25D.ActiveZone.FantasiaBeach, pos = beachMap.GridToLocal(35.6f, 60.6f), arr = beachMap.GridToLocal(35.6f, 62.5f), sc = 0.72f, ir = 1.2f });
        if (chinaRoot != null && chinaMap != null)
            defList.Add(new PillarDef { id = "TP_Fantasia_China", label = "Trung Nguyên Cổ Đại", region = "Fantasia", root = chinaRoot, zone = ZoneTransitionManager25D.ActiveZone.FantasiaChina, pos = chinaMap.GridToLocal(37.6f, 65.5f), arr = chinaMap.GridToLocal(37.6f, 67.5f), sc = 0.72f, ir = 1.2f });
        if (desertRoot != null && desertMap != null)
            defList.Add(new PillarDef { id = "TP_Fantasia_Desert", label = "Sa Mạc Hoàng Kim", region = "Fantasia", root = desertRoot, zone = ZoneTransitionManager25D.ActiveZone.FantasiaDesert, pos = desertMap.GridToLocal(16.8f, 40.2f), arr = desertMap.GridToLocal(16.8f, 42.0f), sc = 0.72f, ir = 1.2f });
        if (amazonRoot != null && amazonMap != null)
            defList.Add(new PillarDef { id = "TP_Fantasia_Amazon", label = "Rừng Rậm Amazon", region = "Fantasia", root = amazonRoot, zone = ZoneTransitionManager25D.ActiveZone.FantasiaAmazon, pos = amazonMap.TeleportPillarLocalPosition, arr = amazonMap.TeleportArrivalLocalPosition, sc = 0.72f, ir = 1.25f });
        if (minotaurRoot != null && minotaurMap != null)
            defList.Add(new PillarDef { id = "TP_Fantasia_MinotaurCave", label = "Hang Minotaur", region = "Fantasia", root = minotaurRoot, zone = ZoneTransitionManager25D.ActiveZone.FantasiaMinotaurCave, pos = minotaurMap.TeleportPillarLocalPosition, arr = minotaurMap.TeleportArrivalLocalPosition, sc = 0.72f, ir = 1.25f });

        defList.Add(new PillarDef { id = "TP_City_Street", label = "Phố Chung Cư", region = "Thành phố", root = streetRoot, zone = ZoneTransitionManager25D.ActiveZone.Street, pos = pCity, arr = aCity, sc = 0.76f, ir = 1.0f });
        defList.Add(new PillarDef { id = "TP_MainHouse", label = "Phòng Của Tôi", region = "Thế giới thực", root = houseRoot, zone = ZoneTransitionManager25D.ActiveZone.MainHouse, pos = pHouse, arr = aHouse, sc = 0.72f, ir = 1.05f });
        if (vaultRoot != null && vaultMap != null)
        {
            defList.Add(new PillarDef { id = "TP_Reserve_Vault", label = "Điện Lưu Trữ (Kho Nhân Vật)", region = "Chỉ đến bằng dịch chuyển", root = vaultRoot, zone = ZoneTransitionManager25D.ActiveZone.FantasiaReserveVault, pos = pVault, arr = aVault, sc = 0.78f, ir = 1.35f });
        }

        // Create/update all pillars cleanly with the complete destination table
        foreach (var d in defList)
        {
            if (d.root == null) continue;
            Transform old = d.root.transform.Find(d.id);
            if (old != null) Object.DestroyImmediate(old.gameObject);

            GameObject go = new GameObject(d.id);
            go.transform.SetParent(d.root.transform, false);
            go.transform.localPosition = new Vector3(d.pos.x, d.pos.y, 0f);
            go.transform.localScale = Vector3.one * d.sc;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = frames[0];
            if (spriteMat != null) sr.sharedMaterial = spriteMat;

            TeleportPillar25D tp = go.AddComponent<TeleportPillar25D>();
            SerializedObject so = new SerializedObject(tp);
            so.FindProperty("waypointId").stringValue = d.id;
            so.FindProperty("displayName").stringValue = d.label;
            so.FindProperty("regionLabel").stringValue = d.region;
            so.FindProperty("spriteRenderer").objectReferenceValue = sr;
            so.FindProperty("interactRadius").floatValue = d.ir;
            if (player != null) so.FindProperty("playerTransform").objectReferenceValue = player.transform;
            if (zm != null) so.FindProperty("zoneManager").objectReferenceValue = zm;
            if (hud != null) so.FindProperty("hud").objectReferenceValue = hud;

            SerializedProperty fArr = so.FindProperty("frames");
            fArr.arraySize = frames.Length;
            for (int i = 0; i < frames.Length; i++) fArr.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];

            SerializedProperty wArr = so.FindProperty("allWaypoints");
            wArr.arraySize = defList.Count;
            for (int i = 0; i < defList.Count; i++)
            {
                SerializedProperty el = wArr.GetArrayElementAtIndex(i);
                el.FindPropertyRelative("id").stringValue = defList[i].id;
                el.FindPropertyRelative("label").stringValue = defList[i].label;
                el.FindPropertyRelative("region").stringValue = defList[i].region;
                el.FindPropertyRelative("zone").enumValueIndex = (int)defList[i].zone;
                el.FindPropertyRelative("arrivalLocalPos").vector2Value = defList[i].arr;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            tp.UpdateDepthSort();
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);
        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log($"[SetupTeleportPillars] Installed {defList.Count} animated Teleport Pillars with synced canonical waypoints.");
    }

    private static Sprite Cfg(string assetPath, Vector2 pivot)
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
