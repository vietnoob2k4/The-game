using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Non-destructively restores the missing Forest_Cave_Entrance sprite and GameObject
/// at caveEntranceGrid (70, 9) in FantasiaForestRoot, clears blocking trees in front
/// of the cave mouth, and lays a clean dirt/pebble threshold path leading into it.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class RestoreCaveEntrance
{
    private const string MarkerPath = "Library/RestoreCaveEntrance_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string CaveEntrancePath = "Assets/Sprites/FantasiaCave/cave_entrance_00.png";

    static RestoreCaveEntrance()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunRestore(silent: true);
        };
    }

    [MenuItem("Tools/Restore Forest Cave Entrance")]
    public static void MenuRunRestore() => RunRestore(silent: false);

    private static void RunRestore(bool silent)
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        FantasiaForestMap25D forestMap = Object.FindAnyObjectByType<FantasiaForestMap25D>(FindObjectsInactive.Include);
        if (forestMap == null)
        {
            if (!silent) Debug.LogWarning("[RestoreCaveEntrance] Missing FantasiaForestMap25D.");
            return;
        }

        Sprite entranceSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CaveEntrancePath);
        if (entranceSprite == null && File.Exists(CaveEntrancePath))
        {
            TextureImporter imp = AssetImporter.GetAtPath(CaveEntrancePath) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = 100f;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.alphaIsTransparency = true;
                TextureImporterSettings st = new TextureImporterSettings();
                imp.ReadTextureSettings(st);
                st.spriteAlignment = (int)SpriteAlignment.Custom;
                st.spritePivot = new Vector2(0.5f, 0.14f);
                imp.SetTextureSettings(st);
                imp.SaveAndReimport();
            }
            entranceSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CaveEntrancePath);
        }

        if (entranceSprite == null)
        {
            if (!silent) Debug.LogError($"[RestoreCaveEntrance] Could not load sprite: {CaveEntrancePath}");
            return;
        }

        // 1. Bind caveEntranceSprite onto FantasiaForestMap25D so future rebuilds keep it
        SerializedObject fSo = new SerializedObject(forestMap);
        SerializedProperty gridProp = fSo.FindProperty("caveEntranceGrid");
        Vector2Int caveGrid = gridProp != null ? gridProp.vector2IntValue : new Vector2Int(70, 9);
        SerializedProperty spriteProp = fSo.FindProperty("caveEntranceSprite");
        if (spriteProp != null) spriteProp.objectReferenceValue = entranceSprite;
        fSo.ApplyModifiedPropertiesWithoutUndo();

        Transform propsParent = forestMap.transform.Find("GeneratedForest/PropsAndTrees");
        Transform terrainParent = forestMap.transform.Find("GeneratedForest/Terrain");
        if (propsParent == null)
        {
            if (!silent) Debug.LogWarning("[RestoreCaveEntrance] Missing GeneratedForest/PropsAndTrees.");
            return;
        }

        // 2. Clear any trees/rocks/bushes obscuring the cave mouth clearing
        int removed = 0;
        for (int i = propsParent.childCount - 1; i >= 0; i--)
        {
            Transform child = propsParent.GetChild(i);
            string n = child.name;
            if (!n.StartsWith("Tree_") && !n.StartsWith("Prop_") && !n.StartsWith("Decor_") && !n.StartsWith("Reed_"))
            {
                continue;
            }
            string[] parts = n.Split('_');
            if (parts.Length >= 3 && int.TryParse(parts[1], out int gx) && int.TryParse(parts[2], out int gy))
            {
                if (Vector2.Distance(new Vector2(gx, gy), new Vector2(caveGrid.x, caveGrid.y + 0.5f)) <= 4.0f)
                {
                    Object.DestroyImmediate(child.gameObject);
                    removed++;
                }
            }
        }

        // 3. Paint a clear stone/dirt threshold right in front of the cave mouth
        if (terrainParent != null)
        {
            Sprite pathTile = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaForest/ground_10.png");
            if (pathTile != null)
            {
                for (int gx = caveGrid.x - 2; gx <= caveGrid.x + 2; gx++)
                {
                    for (int gy = caveGrid.y + 1; gy <= caveGrid.y + 3; gy++)
                    {
                        Transform tileTf = terrainParent.Find($"T_{gx}_{gy}");
                        if (tileTf != null)
                        {
                            SpriteRenderer tSr = tileTf.GetComponent<SpriteRenderer>();
                            if (tSr != null) tSr.sprite = pathTile;
                        }
                    }
                }
            }
        }

        // 4. Create/reposition Forest_Cave_Entrance prominently at caveGrid
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");
        Transform oldEnt = propsParent.Find("Forest_Cave_Entrance");
        GameObject entObj = oldEnt != null ? oldEnt.gameObject : new GameObject("Forest_Cave_Entrance");
        if (oldEnt == null) entObj.transform.SetParent(propsParent, false);

        Vector2 pos = forestMap.GridToLocal(caveGrid.x, caveGrid.y);
        entObj.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        entObj.transform.localScale = Vector3.one * 1.15f;

        SpriteRenderer sr = entObj.GetComponent<SpriteRenderer>();
        if (sr == null) sr = entObj.AddComponent<SpriteRenderer>();
        sr.sprite = entranceSprite;
        if (sr.sharedMaterial == null && spriteMat != null) sr.sharedMaterial = spriteMat;
        sr.sortingOrder = -Mathf.RoundToInt(pos.y * 100f) + 20;

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log($"[RestoreCaveEntrance] Restored Forest_Cave_Entrance at ({caveGrid.x}, {caveGrid.y}) and cleared {removed} blocking props.");
    }
}
