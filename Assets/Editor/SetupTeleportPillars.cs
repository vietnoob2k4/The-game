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
[InitializeOnLoad]
public static class SetupTeleportPillars
{
    private const string MarkerPath = "Library/SetupTeleportPillars_v2.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string PillarDir = "Assets/Sprites/TeleportPillar";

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
        GameObject streetRoot = FindByNameInScene("StreetRoot");
        GameObject houseRoot = FindByNameInScene("HouseRoot");
        FantasiaForestMap25D forestMap = forestRoot != null ? forestRoot.GetComponent<FantasiaForestMap25D>() : null;
        ModularCityMap25D streetMap = streetRoot != null ? streetRoot.GetComponent<ModularCityMap25D>() : null;
        MainHouseMap25D houseMap = houseRoot != null ? houseRoot.GetComponent<MainHouseMap25D>() : null;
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
        Vector2 pCity = streetMap != null ? streetMap.GridToLocal(9.6f, 2.6f) : new Vector2(0.4f, -0.2f);
        Vector2 aCity = streetMap != null ? streetMap.GridToLocal(9.6f, 3.5f) : new Vector2(0.4f, -0.8f);
        Vector2 pHouse = houseMap != null ? houseMap.GridToLocal(8.0f, 3.6f) : new Vector2(0.9f, -0.2f);
        Vector2 aHouse = houseMap != null ? houseMap.GridToLocal(8.0f, 4.6f) : new Vector2(0.27f, -0.515f);

        var defs = new[]
        {
            new { id = "TP_Fantasia_Spawn",   label = "Rừng Khởi Đầu",        region = "Fantasia",       root = forestRoot, zone = ZoneTransitionManager25D.ActiveZone.FantasiaForest, pos = pSpawn,   arr = aSpawn,   sc = 0.72f, ir = 1.2f },
            new { id = "TP_Fantasia_Village", label = "Làng Khởi Đầu",        region = "Fantasia",       root = forestRoot, zone = ZoneTransitionManager25D.ActiveZone.FantasiaForest, pos = pVillage, arr = aVillage, sc = 0.72f, ir = 1.2f },
            new { id = "TP_Fantasia_Field",   label = "Cánh Đồng Lúa Vàng",   region = "Fantasia",       root = forestRoot, zone = ZoneTransitionManager25D.ActiveZone.FantasiaForest, pos = pField,   arr = aField,   sc = 0.72f, ir = 1.2f },
            new { id = "TP_Fantasia_Cave",    label = "Cửa Hang Cổ Đại",      region = "Fantasia",       root = forestRoot, zone = ZoneTransitionManager25D.ActiveZone.FantasiaForest, pos = pCave,    arr = aCave,    sc = 0.72f, ir = 1.2f },
            new { id = "TP_Fantasia_Goblin",  label = "Trại Goblin Tây Nam",  region = "Fantasia",       root = forestRoot, zone = ZoneTransitionManager25D.ActiveZone.FantasiaForest, pos = pGoblin,  arr = aGoblin,  sc = 0.72f, ir = 1.2f },
            new { id = "TP_City_Street",      label = "Phố Chung Cư",         region = "Thành phố",      root = streetRoot, zone = ZoneTransitionManager25D.ActiveZone.Street,         pos = pCity,    arr = aCity,    sc = 0.76f, ir = 1.0f },
            new { id = "TP_MainHouse",        label = "Phòng Của Tôi",        region = "Thế giới thực",  root = houseRoot,  zone = ZoneTransitionManager25D.ActiveZone.MainHouse,      pos = pHouse,   arr = aHouse,   sc = 0.72f, ir = 1.05f },
        };

        // Create/update all 7 pillars cleanly with the complete destination table
        foreach (var d in defs)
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
            wArr.arraySize = defs.Length;
            for (int i = 0; i < defs.Length; i++)
            {
                SerializedProperty el = wArr.GetArrayElementAtIndex(i);
                el.FindPropertyRelative("id").stringValue = defs[i].id;
                el.FindPropertyRelative("label").stringValue = defs[i].label;
                el.FindPropertyRelative("region").stringValue = defs[i].region;
                el.FindPropertyRelative("zone").enumValueIndex = (int)defs[i].zone;
                el.FindPropertyRelative("arrivalLocalPos").vector2Value = defs[i].arr;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            tp.UpdateDepthSort();
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);
        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[SetupTeleportPillars] Installed 7 animated Teleport Pillars across Fantasia, City Street & MainHouse.");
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
