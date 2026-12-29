using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Optional Editor utility to permanently register FantasiaBrutalCityRoot inside SampleScene.unity.
/// Note: The map & Ice City North portal ALSO auto-bootstrap at runtime from Assets/Resources/FantasiaBrutalCity/
/// so everything works immediately in Play Mode even before running this menu command.
/// </summary>
public static class SetupFantasiaBrutalCity
{
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string BrutalRootName = "FantasiaBrutalCityRoot";

    [MenuItem("Tools/Setup Brutalist City (Thành Phố Bê Tông)")]
    public static void MenuRunSetup()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        ZoneTransitionManager25D zm = Object.FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        CameraFollow25D camFollow = Object.FindAnyObjectByType<CameraFollow25D>(FindObjectsInactive.Include);
        FantasiaIceCityMap25D iceCityMap = Object.FindAnyObjectByType<FantasiaIceCityMap25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        GameObject oldRoot = FindRoot(BrutalRootName);
        if (oldRoot != null) Object.DestroyImmediate(oldRoot);

        GameObject brutalRoot = new GameObject(BrutalRootName);
        brutalRoot.transform.position = Vector3.zero;
        if (iceCityMap != null) brutalRoot.transform.rotation = iceCityMap.transform.rotation;
        else if (camFollow != null) brutalRoot.transform.rotation = camFollow.transform.rotation;
        brutalRoot.AddComponent<Billboard25D>();

        FantasiaBrutalCityMap25D brutalMap = brutalRoot.AddComponent<FantasiaBrutalCityMap25D>();
        SerializedObject so = new SerializedObject(brutalMap);
        so.FindProperty("spriteMaterial").objectReferenceValue = spriteMat;
        so.FindProperty("groundSprites").arraySize = 3;
        so.FindProperty("groundSprites").GetArrayElementAtIndex(0).objectReferenceValue = Resources.Load<Sprite>("FantasiaBrutalCity/brutal_ground_00");
        so.FindProperty("groundSprites").GetArrayElementAtIndex(1).objectReferenceValue = Resources.Load<Sprite>("FantasiaBrutalCity/brutal_ground_01");
        so.FindProperty("groundSprites").GetArrayElementAtIndex(2).objectReferenceValue = Resources.Load<Sprite>("FantasiaBrutalCity/brutal_ground_02");
        so.FindProperty("plazaSprite").objectReferenceValue = Resources.Load<Sprite>("FantasiaBrutalCity/brutal_plaza_00");
        so.FindProperty("pathSprite").objectReferenceValue = Resources.Load<Sprite>("FantasiaBrutalCity/brutal_path_00");
        so.FindProperty("waterSprite").objectReferenceValue = Resources.Load<Sprite>("FantasiaBrutalCity/brutal_water_00");
        so.FindProperty("treeSprites").arraySize = 2;
        so.FindProperty("treeSprites").GetArrayElementAtIndex(0).objectReferenceValue = Resources.Load<Sprite>("FantasiaBrutalCity/brutal_tree_00");
        so.FindProperty("treeSprites").GetArrayElementAtIndex(1).objectReferenceValue = Resources.Load<Sprite>("FantasiaBrutalCity/brutal_tree_01");
        so.FindProperty("gateSprite").objectReferenceValue = Resources.Load<Sprite>("FantasiaBrutalCity/brutal_gate");
        so.FindProperty("citadelSprite").objectReferenceValue = Resources.Load<Sprite>("FantasiaBrutalCity/brutal_citadel");
        so.FindProperty("towerASprite").objectReferenceValue = Resources.Load<Sprite>("FantasiaBrutalCity/brutal_tower_a");
        so.FindProperty("towerBSprite").objectReferenceValue = Resources.Load<Sprite>("FantasiaBrutalCity/brutal_tower_b");
        so.FindProperty("monumentSprite").objectReferenceValue = Resources.Load<Sprite>("FantasiaBrutalCity/brutal_monument");
        so.FindProperty("bridgeSprite").objectReferenceValue = Resources.Load<Sprite>("FantasiaBrutalCity/brutal_bridge");
        so.FindProperty("lampSprite").objectReferenceValue = Resources.Load<Sprite>("FantasiaBrutalCity/brutal_lamp");
        so.FindProperty("benchSprite").objectReferenceValue = Resources.Load<Sprite>("FantasiaBrutalCity/brutal_bench");
        so.FindProperty("planterSprite").objectReferenceValue = Resources.Load<Sprite>("FantasiaBrutalCity/brutal_planter");
        so.ApplyModifiedPropertiesWithoutUndo();

        // Keep root inactive & procedural so SampleScene.unity stays compact!
        brutalRoot.SetActive(false);

        if (zm != null)
        {
            SerializedObject zmSo = new SerializedObject(zm);
            zmSo.FindProperty("fantasiaBrutalCityRoot").objectReferenceValue = brutalRoot;
            zmSo.FindProperty("fantasiaBrutalCityMap").objectReferenceValue = brutalMap;
            zmSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(zm);
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);
        Debug.Log("[SetupFantasiaBrutalCity] Registered 72x72 FantasiaBrutalCityRoot in SampleScene.unity.");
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
