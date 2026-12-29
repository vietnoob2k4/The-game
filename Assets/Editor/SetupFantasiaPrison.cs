using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Optional Editor utility to permanently register FantasiaPrisonRoot inside SampleScene.unity.
/// Note: Both City_Royal_Prison in FantasiaCity and FantasiaPrisonRoot also auto-bootstrap
/// at runtime from Assets/Resources/FantasiaPrison/ so everything works immediately in Play Mode.
/// </summary>
public static class SetupFantasiaPrison
{
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string PrisonRootName = "FantasiaPrisonRoot";

    [MenuItem("Tools/Setup City Prison (Nhà tù Kinh thành)")]
    public static void MenuRunSetup()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        ZoneTransitionManager25D zm = Object.FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        FantasiaCastleInteriorMap25D castleMap = Object.FindAnyObjectByType<FantasiaCastleInteriorMap25D>(FindObjectsInactive.Include);
        CameraFollow25D camFollow = Object.FindAnyObjectByType<CameraFollow25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        GameObject oldRoot = FindRoot(PrisonRootName);
        if (oldRoot != null) Object.DestroyImmediate(oldRoot);

        GameObject prisonRoot = new GameObject(PrisonRootName);
        prisonRoot.transform.position = Vector3.zero;
        if (castleMap != null) prisonRoot.transform.rotation = castleMap.transform.rotation;
        else if (camFollow != null) prisonRoot.transform.rotation = camFollow.transform.rotation;
        prisonRoot.AddComponent<Billboard25D>();

        FantasiaPrisonMap25D prisonMap = prisonRoot.AddComponent<FantasiaPrisonMap25D>();
        SerializedObject so = new SerializedObject(prisonMap);
        so.FindProperty("spriteMaterial").objectReferenceValue = spriteMat;
        so.FindProperty("floorStone").objectReferenceValue = Resources.Load<Sprite>("FantasiaPrison/prison_floor_stone");
        so.FindProperty("floorCell").objectReferenceValue = Resources.Load<Sprite>("FantasiaPrison/prison_floor_cell");
        so.FindProperty("floorBorder").objectReferenceValue = Resources.Load<Sprite>("FantasiaPrison/prison_floor_border");
        so.FindProperty("wallSE").objectReferenceValue = Resources.Load<Sprite>("FantasiaPrison/prison_wall_se");
        so.FindProperty("wallSW").objectReferenceValue = Resources.Load<Sprite>("FantasiaPrison/prison_wall_sw");
        so.FindProperty("wallGrateSE").objectReferenceValue = Resources.Load<Sprite>("FantasiaPrison/prison_wall_grate_se");
        so.FindProperty("wallGrateSW").objectReferenceValue = Resources.Load<Sprite>("FantasiaPrison/prison_wall_grate_sw");
        so.FindProperty("doorSE").objectReferenceValue = Resources.Load<Sprite>("FantasiaPrison/prison_door_se");
        so.FindProperty("barsSE").objectReferenceValue = Resources.Load<Sprite>("FantasiaPrison/prison_bars_se");
        so.FindProperty("barsSW").objectReferenceValue = Resources.Load<Sprite>("FantasiaPrison/prison_bars_sw");
        so.FindProperty("cotSprite").objectReferenceValue = Resources.Load<Sprite>("FantasiaPrison/prison_cot");
        so.FindProperty("deskSprite").objectReferenceValue = Resources.Load<Sprite>("FantasiaPrison/prison_desk");
        so.FindProperty("torchSprite").objectReferenceValue = Resources.Load<Sprite>("FantasiaPrison/prison_torch");
        so.FindProperty("cratesSprite").objectReferenceValue = Resources.Load<Sprite>("FantasiaPrison/prison_crates");
        so.ApplyModifiedPropertiesWithoutUndo();

        prisonRoot.SetActive(false);

        if (zm != null)
        {
            SerializedObject zmSo = new SerializedObject(zm);
            zmSo.FindProperty("fantasiaPrisonRoot").objectReferenceValue = prisonRoot;
            zmSo.FindProperty("fantasiaPrisonMap").objectReferenceValue = prisonMap;
            zmSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(zm);
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);
        Debug.Log("[SetupFantasiaPrison] Registered 20x14 FantasiaPrisonRoot in SampleScene.unity.");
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
