using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Non-destructively slices Assets/Sprites/FantasiaCity/CityGuardKnightSheet.png (8x4)
/// and swaps the walk sprites on all CityGuard_* NPCs inside FantasiaCityRoot without
/// rebuilding the city or altering any manual edits (such as moved gates/props).
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class ReplaceCityGuards
{
    private const string MarkerPath = "Library/ReplaceCityGuards_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string GuardSheetPath = "Assets/Sprites/FantasiaCity/CityGuardKnightSheet.png";
    private const string GuardSpritePrefix = "CityGuardKnight";
    private const string CityRootName = "FantasiaCityRoot";

    static ReplaceCityGuards()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunReplace(silent: true);
        };
    }

    [MenuItem("Tools/Replace City Guards with Knight")]
    public static void MenuRunReplace() => RunReplace(silent: false);

    public static Sprite[][] SliceGuardSheet()
    {
        if (!File.Exists(GuardSheetPath)) return null;

        TextureImporter importer = AssetImporter.GetAtPath(GuardSheetPath) as TextureImporter;
        if (importer == null) return null;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = 120f;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();

        SpriteDataProviderFactories factory = new SpriteDataProviderFactories();
        factory.Init();
        ISpriteEditorDataProvider provider = factory.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();

        float cellW = 168f;
        float cellH = 189f;
        float[] rowRectY = { 567f, 378f, 189f, 0f };
        float[] rowPivotY = { 6f / 189f, 6f / 189f, 6f / 189f, 8f / 189f };
        string[] dirNames = { "SE", "SW", "NE", "NW" };

        List<SpriteRect> rects = new List<SpriteRect>(32);
        for (int r = 0; r < 4; r++)
        {
            for (int f = 0; f < 8; f++)
            {
                rects.Add(new SpriteRect
                {
                    name = $"{GuardSpritePrefix}_{dirNames[r]}_{f}",
                    rect = new Rect(f * cellW, rowRectY[r], cellW, cellH),
                    alignment = SpriteAlignment.Custom,
                    pivot = new Vector2(0.5f, rowPivotY[r])
                });
            }
        }

        provider.SetSpriteRects(rects.ToArray());
        provider.Apply();
        importer.SaveAndReimport();

        Dictionary<string, Sprite> byName = AssetDatabase.LoadAllAssetsAtPath(GuardSheetPath)
            .OfType<Sprite>()
            .ToDictionary(s => s.name, s => s);

        Sprite[][] result = new Sprite[4][];
        for (int r = 0; r < 4; r++)
        {
            result[r] = new Sprite[8];
            for (int f = 0; f < 8; f++)
            {
                byName.TryGetValue($"{GuardSpritePrefix}_{dirNames[r]}_{f}", out result[r][f]);
            }
        }
        return result;
    }

    private static void RunReplace(bool silent)
    {
        if (!File.Exists(GuardSheetPath))
        {
            if (!silent) Debug.LogError($"[ReplaceCityGuards] Missing sheet: {GuardSheetPath}");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        Sprite[][] frames = SliceGuardSheet();
        if (frames == null || frames[0][0] == null)
        {
            if (!silent) Debug.LogError("[ReplaceCityGuards] Failed to slice CityGuardKnightSheet.png.");
            return;
        }

        GameObject cityRoot = FindRoot(CityRootName);
        if (cityRoot == null)
        {
            if (!silent) Debug.LogError($"[ReplaceCityGuards] Missing {CityRootName} in scene.");
            return;
        }

        int replaced = 0;
        GymPatrolNPC25D[] npcs = cityRoot.GetComponentsInChildren<GymPatrolNPC25D>(true);
        foreach (GymPatrolNPC25D npc in npcs)
        {
            if (npc == null || !npc.gameObject.name.StartsWith("CityGuard")) continue;

            SpriteRenderer sr = npc.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.sprite = frames[0][0];
            }
            npc.transform.localScale = Vector3.one * 0.43f;

            SerializedObject so = new SerializedObject(npc);
            AssignSpriteArray(so.FindProperty("walkSE"), frames[0]);
            AssignSpriteArray(so.FindProperty("walkSW"), frames[1]);
            AssignSpriteArray(so.FindProperty("walkNE"), frames[2]);
            AssignSpriteArray(so.FindProperty("walkNW"), frames[3]);
            so.ApplyModifiedPropertiesWithoutUndo();

            npc.UpdateDepthSort();
            replaced++;
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log($"[ReplaceCityGuards] Replaced {replaced} city guard(s) in {CityRootName} with CityGuardKnightSheet.png.");
    }

    private static void AssignSpriteArray(SerializedProperty prop, Sprite[] sprites)
    {
        prop.arraySize = sprites.Length;
        for (int i = 0; i < sprites.Length; i++)
        {
            prop.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
        }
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
