using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Non-destructively slices Assets/Sprites/MainCharacterCodeHoodieSheet.png (8x4, 168x189/cell,
/// point-filtered pixel art matching MainCharacterBrownSheet) and wires the "I ♥ CODE" hoodie
/// outfit frames onto PlayerSpriteAnimator25D so players can cycle into it at the bedroom Wardrobe.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupCodeHoodieOutfit
{
    private const string MarkerPath = "Library/SetupCodeHoodieOutfit_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string SheetPath = "Assets/Sprites/MainCharacterCodeHoodieSheet.png";

    static SetupCodeHoodieOutfit()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Code Hoodie Outfit")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    private static void RunSetup(bool silent)
    {
        if (!File.Exists(SheetPath))
        {
            if (!silent) Debug.LogError($"[SetupCodeHoodieOutfit] Missing sheet: {SheetPath}");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        Sprite[][] frames = SliceSheet();
        if (frames == null || frames[0][0] == null)
        {
            if (!silent) Debug.LogError("[SetupCodeHoodieOutfit] Failed to slice MainCharacterCodeHoodieSheet.png.");
            return;
        }

        PlayerSpriteAnimator25D anim = Object.FindAnyObjectByType<PlayerSpriteAnimator25D>(FindObjectsInactive.Include);
        if (anim == null)
        {
            if (!silent) Debug.LogError("[SetupCodeHoodieOutfit] Could not find PlayerSpriteAnimator25D in scene.");
            return;
        }

        SerializedObject so = new SerializedObject(anim);
        AssignSpriteArray(so.FindProperty("hoodieWalkSE"), frames[0]);
        AssignSpriteArray(so.FindProperty("hoodieWalkSW"), frames[1]);
        AssignSpriteArray(so.FindProperty("hoodieWalkNE"), frames[2]);
        AssignSpriteArray(so.FindProperty("hoodieWalkNW"), frames[3]);
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[SetupCodeHoodieOutfit] Wired 'Hoodie I ♥ CODE' outfit into PlayerSpriteAnimator25D (cycle via bedroom Wardrobe [E]).");
    }

    private static Sprite[][] SliceSheet()
    {
        TextureImporter importer = AssetImporter.GetAtPath(SheetPath) as TextureImporter;
        if (importer == null) return null;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = 120f;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Point; // Matches MainCharacterBrownSheet crisp pixel art
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();

        SpriteDataProviderFactories factory = new SpriteDataProviderFactories();
        factory.Init();
        ISpriteEditorDataProvider provider = factory.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();

        float cellW = 168f;
        float cellH = 189f;
        float[] rowRectY = { 567f, 378f, 189f, 0f };
        // Exact bottom-foot pivot matching MainCharacterBrownSheet.png.meta (15 / 189 = 0.07936508)
        float pivotY = 15f / 189f;
        string[] dirNames = { "SE", "SW", "NE", "NW" };

        List<SpriteRect> rects = new List<SpriteRect>(32);
        for (int r = 0; r < 4; r++)
        {
            for (int f = 0; f < 8; f++)
            {
                rects.Add(new SpriteRect
                {
                    name = $"MainCodeHoodie_{dirNames[r]}_{f}",
                    rect = new Rect(f * cellW, rowRectY[r], cellW, cellH),
                    alignment = SpriteAlignment.Custom,
                    pivot = new Vector2(0.5f, pivotY)
                });
            }
        }

        provider.SetSpriteRects(rects.ToArray());
        provider.Apply();
        importer.SaveAndReimport();

        Dictionary<string, Sprite> byName = AssetDatabase.LoadAllAssetsAtPath(SheetPath)
            .OfType<Sprite>()
            .ToDictionary(s => s.name, s => s);

        Sprite[][] result = new Sprite[4][];
        for (int r = 0; r < 4; r++)
        {
            result[r] = new Sprite[8];
            for (int f = 0; f < 8; f++)
            {
                byName.TryGetValue($"MainCodeHoodie_{dirNames[r]}_{f}", out result[r][f]);
            }
        }
        return result;
    }

    private static void AssignSpriteArray(SerializedProperty prop, Sprite[] sprites)
    {
        prop.arraySize = sprites.Length;
        for (int i = 0; i < sprites.Length; i++)
        {
            prop.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
        }
    }
}
