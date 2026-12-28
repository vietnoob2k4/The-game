using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Rebuilds HallwayRoot using the Fantasia-style modular 2:1 isometric tilemap (20x6).
/// Auto-runs once via [InitializeOnLoad] and can be re-run from Tools menu.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupHallway
{
    private const string MarkerPath = "Library/SetupHallway_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string MainTiles = "Assets/Sprites/MainHouseTiles";
    private const string HallTiles = "Assets/Sprites/HallwayTiles";
    private const string RootName = "HallwayRoot";

    static SetupHallway()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Hallway (Fantasia Style)")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    private static void RunSetup(bool silent)
    {
        if (!Directory.Exists(HallTiles))
        {
            if (!silent) Debug.LogError($"[SetupHallway] Missing folder: {HallTiles}");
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
            if (!silent) Debug.LogError($"[SetupHallway] Missing {RootName}.");
            return;
        }

        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");
        Transform oldBg = root.transform.Find("Hallway_BG");
        if (oldBg != null)
        {
            SpriteRenderer osr = oldBg.GetComponent<SpriteRenderer>();
            if (osr != null && osr.sharedMaterial != null) spriteMat = osr.sharedMaterial;
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        Sprite floorMarble = ConfigureTile($"{HallTiles}/hw_floor_marble.png", new Vector2(0.5f, 0.6f));
        Sprite floorRunner = ConfigureTile($"{HallTiles}/hw_floor_runner.png", new Vector2(0.5f, 0.6f));
        Sprite doorAptSW = ConfigureTile($"{HallTiles}/hw_door_apt_sw.png", new Vector2(0.4634f, 0.1530f));
        Sprite elevatorSW = ConfigureTile($"{HallTiles}/hw_elevator_sw.png", new Vector2(0.4634f, 0.1530f));
        Sprite doorExitSW = ConfigureTile($"{HallTiles}/hw_door_exit_sw.png", new Vector2(0.4634f, 0.1538f));
        Sprite fireBox = ConfigureTile($"{HallTiles}/hw_fire_box.png", new Vector2(0.5f, 0.14f));
        Sprite bench = ConfigureTile($"{HallTiles}/hw_bench.png", new Vector2(0.5f, 0.14f));
        Sprite mailboxTrash = ConfigureTile($"{HallTiles}/hw_mailbox_trash.png", new Vector2(0.5f, 0.14f));

        Sprite wallPlainSE = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/wall_plain_se.png");
        Sprite wallWindowSE = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/wall_window_se.png");
        Sprite wallPlainSW = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/wall_plain_sw.png");
        Sprite propDoormat = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/prop_doormat.png");
        Sprite propPlant = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/prop_plant_monstera.png");
        Sprite propShoeRack = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/prop_shoe_rack.png");
        Sprite propBoxes = AssetDatabase.LoadAssetAtPath<Sprite>($"{MainTiles}/prop_boxes.png");

        if (floorMarble == null)
        {
            if (!silent) Debug.LogError("[SetupHallway] Failed to load hw_floor_marble.png.");
            return;
        }

        if (oldBg != null) Object.DestroyImmediate(oldBg.gameObject);
        Transform oldProps = root.transform.Find("Props");
        if (oldProps != null) Object.DestroyImmediate(oldProps.gameObject);

        ApartmentWalkBounds25D legacyBounds = root.GetComponent<ApartmentWalkBounds25D>();
        if (legacyBounds != null) legacyBounds.enabled = false;

        HallwayMap25D map = root.GetComponent<HallwayMap25D>();
        if (map == null) map = root.AddComponent<HallwayMap25D>();

        SerializedObject so = new SerializedObject(map);
        so.FindProperty("spriteMaterial").objectReferenceValue = spriteMat;
        so.FindProperty("floorMarble").objectReferenceValue = floorMarble;
        so.FindProperty("floorRunner").objectReferenceValue = floorRunner;
        so.FindProperty("wallPlainSE").objectReferenceValue = wallPlainSE;
        so.FindProperty("wallWindowSE").objectReferenceValue = wallWindowSE;
        so.FindProperty("wallPlainSW").objectReferenceValue = wallPlainSW;
        so.FindProperty("doorAptSW").objectReferenceValue = doorAptSW;
        so.FindProperty("elevatorSW").objectReferenceValue = elevatorSW;
        so.FindProperty("doorExitSW").objectReferenceValue = doorExitSW;
        so.FindProperty("propDoormat").objectReferenceValue = propDoormat;
        so.FindProperty("propPlant").objectReferenceValue = propPlant;
        so.FindProperty("propShoeRack").objectReferenceValue = propShoeRack;
        so.FindProperty("propBoxes").objectReferenceValue = propBoxes;
        so.FindProperty("propFireBox").objectReferenceValue = fireBox;
        so.FindProperty("propBench").objectReferenceValue = bench;
        so.FindProperty("propMailboxTrash").objectReferenceValue = mailboxTrash;
        so.ApplyModifiedPropertiesWithoutUndo();
        map.BuildHallway();

        // Re-anchor Hyori (Neighbor_NPC) & Nonko (Neighbor2_NPC)
        ReanchorNpc(root.transform, "Neighbor_NPC", map.HyoriNpcLocal, 0.66f);
        ReanchorNpc(root.transform, "Neighbor2_NPC", map.NonkoNpcLocal, 0.66f);

        ZoneTransitionManager25D zm = Object.FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        if (zm != null)
        {
            SerializedObject zmSo = new SerializedObject(zm);
            zmSo.FindProperty("hallwayMap").objectReferenceValue = map;
            zmSo.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);
        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[SetupHallway] Rebuilt HallwayRoot as spacious 20x6 2:1 isometric corridor.");
    }

    private static void ReanchorNpc(Transform parent, string npcName, Vector2 localPos, float scale)
    {
        Transform t = parent.Find(npcName);
        if (t == null) return;
        t.localPosition = new Vector3(localPos.x, localPos.y, 0f);
        t.localScale = Vector3.one * scale;
        NeighborNPC25D npc = t.GetComponent<NeighborNPC25D>();
        if (npc != null) npc.UpdateDepthSort();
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
