using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Non-destructively adds Thảo (OfficeThao_NPC, 4-dir 8-frame walk patrol)
/// inside CompanyOfficeRoot without touching OfficeLady_NPC or OfficeIntern_NPC.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupOfficeThao
{
    private const string MarkerPath = "Library/SetupOfficeThao_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string SheetPath = "Assets/Sprites/OfficeThaoSheet.png";
    private const string RootName = "CompanyOfficeRoot";
    private const string NpcName = "OfficeThao_NPC";

    static SetupOfficeThao()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Add Thảo to Company Office")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    private static void RunSetup(bool silent)
    {
        if (!File.Exists(SheetPath))
        {
            if (!silent) Debug.LogError($"[SetupOfficeThao] Missing sprite sheet: {SheetPath}");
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
            if (!silent) Debug.LogError($"[SetupOfficeThao] Missing {RootName}.");
            return;
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        Sprite[][] frames = SliceWalkSheet(SheetPath, "OfficeThao");
        if (frames == null || frames[0] == null || frames[0][0] == null)
        {
            if (!silent) Debug.LogError("[SetupOfficeThao] Failed to slice OfficeThaoSheet.png.");
            return;
        }

        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");
        Transform refNpc = root.transform.Find("OfficeLady_NPC");
        if (refNpc != null)
        {
            SpriteRenderer rsr = refNpc.GetComponent<SpriteRenderer>();
            if (rsr != null && rsr.sharedMaterial != null) spriteMat = rsr.sharedMaterial;
        }

        CompanyOfficeMap25D officeMap = root.GetComponent<CompanyOfficeMap25D>();
        Vector2[] patrol = officeMap != null
            ? officeMap.OfficeThaoPatrolLocal
            : new[] { new Vector2(-2.2f, -0.5f), new Vector2(1.4f, -0.5f), new Vector2(1.4f, 0.8f), new Vector2(-2.2f, 0.8f) };

        Transform old = root.transform.Find(NpcName);
        if (old != null) Object.DestroyImmediate(old.gameObject);

        GameObject go = new GameObject(NpcName);
        go.transform.SetParent(root.transform, false);
        go.transform.localPosition = new Vector3(patrol[0].x, patrol[0].y, 0f);
        go.transform.localScale = Vector3.one * 0.56f;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        if (spriteMat != null) sr.sharedMaterial = spriteMat;
        sr.sprite = frames[0][0];

        PlayerMover25D playerMover = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);

        GymPatrolNPC25D patrolNpc = go.AddComponent<GymPatrolNPC25D>();
        SerializedObject so = new SerializedObject(patrolNpc);
        so.FindProperty("spriteRenderer").objectReferenceValue = sr;
        so.FindProperty("playerTransform").objectReferenceValue = playerMover != null ? playerMover.transform : null;
        so.FindProperty("hud").objectReferenceValue = hud;
        so.FindProperty("walkBounds").objectReferenceValue = null;
        so.FindProperty("moveSpeed").floatValue = 1.02f;
        so.FindProperty("frameRate").floatValue = 9f;
        so.FindProperty("pauseMin").floatValue = 1.4f;
        so.FindProperty("pauseMax").floatValue = 3.0f;
        so.FindProperty("portraitSprite").objectReferenceValue = frames[0][0];
        so.FindProperty("promptLabel").stringValue = "[E] Thảo";

        SetSpriteArray(so, "walkSE", frames[0]);
        SetSpriteArray(so, "walkSW", frames[1]);
        SetSpriteArray(so, "walkNE", frames[2]);
        SetSpriteArray(so, "walkNW", frames[3]);

        SerializedProperty wpArr = so.FindProperty("waypointsLocal");
        wpArr.arraySize = patrol.Length;
        for (int i = 0; i < patrol.Length; i++)
            wpArr.GetArrayElementAtIndex(i).vector2Value = patrol[i];

        string[] lines =
        {
            "Thảo: Chào bạn! Hôm nay sprint có kịp deadline không đó?",
            "Thảo: Nếu mệt quá thì ghé qua quầy pantry nghỉ một chút nha!",
            "Thảo: Mình vừa kiểm tra xong thiết kế giao diện ở phòng họp kính rồi."
        };
        SerializedProperty dlgArr = so.FindProperty("dialogueLines");
        dlgArr.arraySize = lines.Length;
        for (int i = 0; i < lines.Length; i++)
            dlgArr.GetArrayElementAtIndex(i).stringValue = lines[i];

        so.ApplyModifiedPropertiesWithoutUndo();
        patrolNpc.UpdateDepthSort();

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);
        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[SetupOfficeThao] Added patrolling OfficeThao_NPC (Thảo) inside CompanyOfficeRoot.");
    }

    private static void SetSpriteArray(SerializedObject so, string propName, Sprite[] list)
    {
        SerializedProperty p = so.FindProperty(propName);
        p.arraySize = list.Length;
        for (int i = 0; i < list.Length; i++)
            p.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
    }

    private static Sprite[][] SliceWalkSheet(string assetPath, string prefix)
    {
        TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (imp != null)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Multiple;
            imp.spritePixelsPerUnit = 120f;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.filterMode = FilterMode.Bilinear;
            imp.textureCompression = TextureImporterCompression.Uncompressed;

            const int cols = 8;
            const int rows = 4;
            const float cellW = 168f;
            const float cellH = 189f;
            string[] dirNames = { "SE", "SW", "NE", "NW" };
            SpriteMetaData[] metas = new SpriteMetaData[rows * cols];

            int idx = 0;
            for (int r = 0; r < rows; r++)
            {
                float rectY = (rows - 1 - r) * cellH; // top row = r=0 (SE)
                for (int c = 0; c < cols; c++)
                {
                    metas[idx++] = new SpriteMetaData
                    {
                        name = $"{prefix}_{dirNames[r]}_{c}",
                        rect = new Rect(c * cellW, rectY, cellW, cellH),
                        alignment = (int)SpriteAlignment.Custom,
                        pivot = new Vector2(0.5f, 12f / cellH)
                    };
                }
            }
#pragma warning disable CS0618
            imp.spritesheet = metas;
#pragma warning restore CS0618
            imp.SaveAndReimport();
        }

        Object[] all = AssetDatabase.LoadAllAssetsAtPath(assetPath);
        Sprite[][] outFrames = new Sprite[4][];
        string[] dirs = { "SE", "SW", "NE", "NW" };
        for (int r = 0; r < 4; r++)
        {
            outFrames[r] = new Sprite[8];
            for (int c = 0; c < 8; c++)
            {
                string target = $"{prefix}_{dirs[r]}_{c}";
                foreach (Object o in all)
                {
                    if (o is Sprite sp && sp.name == target)
                    {
                        outFrames[r][c] = sp;
                        break;
                    }
                }
            }
        }
        return outFrames;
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
