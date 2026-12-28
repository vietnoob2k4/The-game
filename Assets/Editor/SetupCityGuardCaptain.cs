using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Non-destructively slices Assets/Sprites/FantasiaCity/CityGuardCaptainSheet.png (8x4)
/// and places CityGuardCaptain_NPC ("Đội trưởng Lính gác") on the Royal Castle courtyard
/// in FantasiaCityRoot so players can train combat stats using Fantasia Gold (G).
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupCityGuardCaptain
{
    private const string MarkerPath = "Library/SetupCityGuardCaptain_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string CaptainSheetPath = "Assets/Sprites/FantasiaCity/CityGuardCaptainSheet.png";
    private const string CityRootName = "FantasiaCityRoot";
    private const string CaptainObjName = "CityGuardCaptain_NPC";

    static SetupCityGuardCaptain()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup City Guard Captain NPC")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    private static void RunSetup(bool silent)
    {
        if (!File.Exists(CaptainSheetPath))
        {
            if (!silent) Debug.LogError($"[SetupCityGuardCaptain] Missing sheet: {CaptainSheetPath}");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        GameObject cityRoot = FindRoot(CityRootName);
        if (cityRoot == null)
        {
            if (!silent) Debug.LogError($"[SetupCityGuardCaptain] Missing {CityRootName} in scene.");
            return;
        }

        FantasiaCityMap25D cityMap = cityRoot.GetComponent<FantasiaCityMap25D>();
        if (cityMap == null)
        {
            if (!silent) Debug.LogError($"[SetupCityGuardCaptain] Missing FantasiaCityMap25D on {CityRootName}.");
            return;
        }

        Sprite[][] frames = SliceSheet();
        if (frames == null || frames[1][0] == null)
        {
            if (!silent) Debug.LogError("[SetupCityGuardCaptain] Failed to slice CityGuardCaptainSheet.png.");
            return;
        }

        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        PlayerInventoryStatus25D inv = Object.FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        Transform old = cityRoot.transform.Find(CaptainObjName);
        if (old != null) Object.DestroyImmediate(old.gameObject);

        GameObject go = new GameObject(CaptainObjName);
        go.transform.SetParent(cityRoot.transform, false);
        // Stand proudly on the Royal Castle marble courtyard, left of CityGuard_3's patrol lane (26,15->20)
        Vector2 pos = cityMap.GridToLocal(24.0f, 14.5f);
        go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        go.transform.localScale = Vector3.one * 0.44f;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = frames[1][0];
        if (spriteMat != null) sr.sharedMaterial = spriteMat;

        CityGuardCaptainNPC25D npc = go.AddComponent<CityGuardCaptainNPC25D>();
        SerializedObject so = new SerializedObject(npc);
        so.FindProperty("spriteRenderer").objectReferenceValue = sr;
        if (player != null) so.FindProperty("playerTransform").objectReferenceValue = player.transform;
        if (inv != null) so.FindProperty("inventory").objectReferenceValue = inv;
        if (hud != null) so.FindProperty("hud").objectReferenceValue = hud;
        so.FindProperty("idleSE").objectReferenceValue = frames[0][0];
        so.FindProperty("idleSW").objectReferenceValue = frames[1][0];
        so.FindProperty("idleNE").objectReferenceValue = frames[2][0];
        so.FindProperty("idleNW").objectReferenceValue = frames[3][0];
        so.ApplyModifiedPropertiesWithoutUndo();
        npc.UpdateDepthSort();

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[SetupCityGuardCaptain] Placed interactive CityGuardCaptain_NPC in FantasiaCityRoot courtyard.");
    }

    private static Sprite[][] SliceSheet()
    {
        TextureImporter importer = AssetImporter.GetAtPath(CaptainSheetPath) as TextureImporter;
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
        float[] rowPivotY = { 6f / 189f, 6f / 189f, 7f / 189f, 6f / 189f };
        string[] dirNames = { "SE", "SW", "NE", "NW" };

        List<SpriteRect> rects = new List<SpriteRect>(32);
        for (int r = 0; r < 4; r++)
        {
            for (int f = 0; f < 8; f++)
            {
                rects.Add(new SpriteRect
                {
                    name = $"CityGuardCaptain_{dirNames[r]}_{f}",
                    rect = new Rect(f * cellW, rowRectY[r], cellW, cellH),
                    alignment = SpriteAlignment.Custom,
                    pivot = new Vector2(0.5f, rowPivotY[r])
                });
            }
        }

        provider.SetSpriteRects(rects.ToArray());
        provider.Apply();
        importer.SaveAndReimport();

        Dictionary<string, Sprite> byName = AssetDatabase.LoadAllAssetsAtPath(CaptainSheetPath)
            .OfType<Sprite>()
            .ToDictionary(s => s.name, s => s);

        Sprite[][] result = new Sprite[4][];
        for (int r = 0; r < 4; r++)
        {
            result[r] = new Sprite[8];
            for (int f = 0; f < 8; f++)
            {
                byName.TryGetValue($"CityGuardCaptain_{dirNames[r]}_{f}", out result[r][f]);
            }
        }
        return result;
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
