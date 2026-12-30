using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Non-destructively adds the Neon Nightclub & Bar facade on Khu phố Đông (EastStreetRoot) at gx=10.5,
/// builds the 22x14 NightclubInteriorRoot with dynamic disco lights (NightclubLights25D),
/// and wires ZoneTransitionManager25D.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupNightclub
{
    private const string MarkerPath = "Library/SetupNightclub_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string MainTiles = "Assets/Sprites/MainHouseTiles";
    private const string CityTiles = "Assets/Sprites/CityStreetTiles";
    private const string ClubTiles = "Assets/Sprites/NightclubTiles";
    private const string EastStreetRootName = "EastStreetRoot";
    private const string ClubRootName = "NightclubInteriorRoot";

    static SetupNightclub()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Nightclub Bar (Khu phố Đông + Interior)")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    private static void RunSetup(bool silent)
    {
        if (!Directory.Exists(ClubTiles))
        {
            if (!silent) Debug.LogError($"[SetupNightclub] Missing folder: {ClubTiles}");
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

        // 1. Exterior neon nightclub facade (exact size & pivot of city_bldg_gym_sw.png!)
        Sprite bldgNightclubSW = ConfigureTile($"{CityTiles}/city_bldg_nightclub_sw.png", new Vector2(0.42f, 0.14f));

        // 2. Interior tiles & props
        Sprite floorDark = ConfigureTile($"{ClubTiles}/club_floor_dark.png", new Vector2(0.5f, 0.6f));
        Sprite floorPink = ConfigureTile($"{ClubTiles}/club_floor_pink.png", new Vector2(0.5f, 0.6f));
        Sprite floorCyan = ConfigureTile($"{ClubTiles}/club_floor_cyan.png", new Vector2(0.5f, 0.6f));
        Sprite floorVip = ConfigureTile($"{ClubTiles}/club_floor_vip.png", new Vector2(0.5f, 0.6f));
        Sprite clubDoorSE = ConfigureTile($"{ClubTiles}/club_door_se.png", new Vector2(0.5324f, 0.1514f));
        Sprite propBarCounter = ConfigureTile($"{ClubTiles}/club_bar_counter.png", new Vector2(0.5f, 0.14f));
        Sprite propDjBooth = ConfigureTile($"{ClubTiles}/club_dj_booth.png", new Vector2(0.5f, 0.16f));
        Sprite propSpeakerTower = ConfigureTile($"{ClubTiles}/club_speaker_tower.png", new Vector2(0.5f, 0.12f));
        Sprite propVipSofa = ConfigureTile($"{ClubTiles}/club_vip_sofa.png", new Vector2(0.5f, 0.14f));
        Sprite propVipTable = ConfigureTile($"{ClubTiles}/club_vip_table.png", new Vector2(0.5f, 0.18f));
        Sprite propBarStool = ConfigureTile($"{ClubTiles}/club_bar_stool.png", new Vector2(0.5f, 0.12f));
        Sprite propBottleShelf = ConfigureTile($"{ClubTiles}/club_bottle_shelf.png", new Vector2(0.5f, 0.50f));
        Sprite propNeonSign = ConfigureTile($"{ClubTiles}/club_neon_sign.png", new Vector2(0.5f, 0.50f));

        Sprite wallPlainSE = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/wall_plain_se.png");
        Sprite wallPlainSW = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/wall_plain_sw.png");
        Sprite wallLowSE = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/wall_low_se.png");
        Sprite wallLowSW = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/wall_low_sw.png");
        Sprite propDoormat = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/prop_doormat.png");
        Sprite propPlant = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/prop_plant_monstera.png");
        Sprite propSinkMirror = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/prop_sink_mirror.png");

        // 3. Non-destructively update EastStreetRoot facade slot
        GameObject eastRoot = FindByNameInScene(EastStreetRootName);
        if (eastRoot != null)
        {
            ModularCityMap25D eMap = eastRoot.GetComponent<ModularCityMap25D>();
            if (eMap != null)
            {
                SerializedObject eSo = new SerializedObject(eMap);
                eSo.FindProperty("bldgNightclubSW").objectReferenceValue = bldgNightclubSW;
                eSo.ApplyModifiedPropertiesWithoutUndo();
                eMap.BuildMap();
            }
        }
        else if (!silent)
        {
            Debug.LogWarning("[SetupNightclub] EastStreetRoot not found; skipping Khu phố Đông facade update.");
        }

        // 4. Create or rebuild NightclubInteriorRoot
        GameObject clubRoot = FindByNameInScene(ClubRootName);
        if (clubRoot == null)
        {
            clubRoot = new GameObject(ClubRootName);
            GameObject gymRef = FindByNameInScene("GymInteriorRoot");
            if (gymRef != null)
            {
                clubRoot.transform.position = gymRef.transform.position;
                clubRoot.transform.rotation = gymRef.transform.rotation;
                clubRoot.transform.localScale = gymRef.transform.localScale;
            }
            else
            {
                clubRoot.transform.position = Vector3.zero;
                clubRoot.transform.rotation = Quaternion.Euler(30f, 45f, 0f);
            }
        }

        if (clubRoot.GetComponent<Billboard25D>() == null)
            clubRoot.AddComponent<Billboard25D>();

        NightclubLights25D clubLights = clubRoot.GetComponent<NightclubLights25D>();
        if (clubLights == null) clubLights = clubRoot.AddComponent<NightclubLights25D>();

        NightclubInteriorMap25D clubMap = clubRoot.GetComponent<NightclubInteriorMap25D>();
        if (clubMap == null) clubMap = clubRoot.AddComponent<NightclubInteriorMap25D>();

        SerializedObject cSo = new SerializedObject(clubMap);
        cSo.FindProperty("spriteMaterial").objectReferenceValue = spriteMat;
        cSo.FindProperty("floorDark").objectReferenceValue = floorDark;
        cSo.FindProperty("floorPink").objectReferenceValue = floorPink;
        cSo.FindProperty("floorCyan").objectReferenceValue = floorCyan;
        cSo.FindProperty("floorVip").objectReferenceValue = floorVip;
        cSo.FindProperty("wallPlainSE").objectReferenceValue = wallPlainSE;
        cSo.FindProperty("wallPlainSW").objectReferenceValue = wallPlainSW;
        cSo.FindProperty("wallLowSE").objectReferenceValue = wallLowSE;
        cSo.FindProperty("wallLowSW").objectReferenceValue = wallLowSW;
        cSo.FindProperty("clubDoorSE").objectReferenceValue = clubDoorSE;
        cSo.FindProperty("propDoormat").objectReferenceValue = propDoormat;
        cSo.FindProperty("propSinkMirror").objectReferenceValue = propSinkMirror;
        cSo.FindProperty("propPlant").objectReferenceValue = propPlant;
        cSo.FindProperty("propBarCounter").objectReferenceValue = propBarCounter;
        cSo.FindProperty("propDjBooth").objectReferenceValue = propDjBooth;
        cSo.FindProperty("propSpeakerTower").objectReferenceValue = propSpeakerTower;
        cSo.FindProperty("propVipSofa").objectReferenceValue = propVipSofa;
        cSo.FindProperty("propVipTable").objectReferenceValue = propVipTable;
        cSo.FindProperty("propBarStool").objectReferenceValue = propBarStool;
        cSo.FindProperty("propBottleShelf").objectReferenceValue = propBottleShelf;
        cSo.FindProperty("propNeonSign").objectReferenceValue = propNeonSign;
        cSo.ApplyModifiedPropertiesWithoutUndo();
        clubMap.BuildNightclub();

        // NPCs removed per user request (no longer spawned here).
        clubRoot.SetActive(false);

        // 6. Wire ZoneTransitionManager25D
        ZoneTransitionManager25D zm = Object.FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        if (zm != null)
        {
            SerializedObject zmSo = new SerializedObject(zm);
            zmSo.FindProperty("nightclubInteriorRoot").objectReferenceValue = clubRoot;
            zmSo.FindProperty("nightclubInteriorMap").objectReferenceValue = clubMap;
            zmSo.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);
        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[SetupNightclub] Added Neon Club facade on Khu phố Đông and built 22x14 NightclubInteriorRoot.");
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
