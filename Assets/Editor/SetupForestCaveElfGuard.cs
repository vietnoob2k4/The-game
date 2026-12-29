using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Editor utility to slice ForestCaveElfGuard_WalkSheet.png &amp; ForestCaveElfGuard_AttackSheet.png
/// (8x4: SE, SW, NE, NW) and bake ForestCaveElfGuard_NPC ("Thủ Vệ Cung Thủ Elf") in front of
/// the Elf Cave entrance ("Hang Tiên") in FantasiaForestRoot at grid (68.4, 12.2).
/// Note: FantasiaForestMap25D also auto-spawns this NPC at runtime if not baked into the scene.
/// </summary>
public static class SetupForestCaveElfGuard
{
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string WalkPath = "Assets/Resources/FantasiaForest/ForestCaveElfGuard_WalkSheet.png";
    private const string AttackPath = "Assets/Resources/FantasiaForest/ForestCaveElfGuard_AttackSheet.png";
    private const string ForestRootName = "FantasiaForestRoot";
    private const string NpcObjName = "ForestCaveElfGuard_NPC";
    private const float GuardGridX = 68.4f;
    private const float GuardGridY = 12.2f;

    [MenuItem("Tools/Setup Forest Cave Elf Guard")]
    public static void MenuRunSetup()
    {
        if (!File.Exists(WalkPath) || !File.Exists(AttackPath))
        {
            Debug.LogError($"[SetupForestCaveElfGuard] Missing sprite sheets in {Path.GetDirectoryName(WalkPath)}.");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        GameObject forestRoot = activeScene.GetRootGameObjects().FirstOrDefault(g => g.name == ForestRootName);
        if (forestRoot == null)
        {
            Debug.LogError($"[SetupForestCaveElfGuard] Missing {ForestRootName}.");
            return;
        }

        FantasiaForestMap25D forestMap = forestRoot.GetComponent<FantasiaForestMap25D>();
        if (forestMap == null)
        {
            Debug.LogError($"[SetupForestCaveElfGuard] Missing FantasiaForestMap25D on {ForestRootName}.");
            return;
        }

        Sprite[][] walk = SliceSheet(WalkPath, "ForestCaveElfGuard_Walk");
        Sprite[][] atk = SliceSheet(AttackPath, "ForestCaveElfGuard_Atk");
        if (walk == null || atk == null || walk[1][0] == null)
        {
            Debug.LogError("[SetupForestCaveElfGuard] Failed to slice sprite sheets.");
            return;
        }

        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        PlayerInventoryStatus25D inv = Object.FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        Transform old = forestRoot.transform.Find(NpcObjName);
        if (old != null) Object.DestroyImmediate(old.gameObject);

        GameObject go = new GameObject(NpcObjName);
        go.transform.SetParent(forestRoot.transform, false);
        Vector2 pos = forestMap.GridToLocal(GuardGridX, GuardGridY);
        go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one * 0.44f;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = walk[1][0];
        if (spriteMat != null) sr.sharedMaterial = spriteMat;

        ForestElfCaveGuardNPC25D guard = go.AddComponent<ForestElfCaveGuardNPC25D>();
        SerializedObject so = new SerializedObject(guard);
        so.FindProperty("spriteRenderer").objectReferenceValue = sr;
        if (player != null) so.FindProperty("playerTransform").objectReferenceValue = player.transform;
        if (inv != null) so.FindProperty("inventory").objectReferenceValue = inv;
        if (hud != null) so.FindProperty("hud").objectReferenceValue = hud;
        so.FindProperty("forestMap").objectReferenceValue = forestMap;
        so.FindProperty("caveAnchorLocal").vector2Value = forestMap.CaveEntranceDoorLocalPosition;

        AssignFrames(so, "framesSE", walk[0]);
        AssignFrames(so, "framesSW", walk[1]);
        AssignFrames(so, "framesNE", walk[2]);
        AssignFrames(so, "framesNW", walk[3]);
        AssignFrames(so, "attackSE", atk[0]);
        AssignFrames(so, "attackSW", atk[1]);
        AssignFrames(so, "attackNE", atk[2]);
        AssignFrames(so, "attackNW", atk[3]);
        so.ApplyModifiedPropertiesWithoutUndo();
        guard.UpdateDepthSort();

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);
        Debug.Log($"[SetupForestCaveElfGuard] Placed {NpcObjName} at grid ({GuardGridX}, {GuardGridY}) local ({pos.x:F2}, {pos.y:F2}).");
    }

    private static void AssignFrames(SerializedObject so, string propName, Sprite[] frames)
    {
        SerializedProperty arr = so.FindProperty(propName);
        if (arr == null || frames == null) return;
        arr.arraySize = frames.Length;
        for (int i = 0; i < frames.Length; i++)
            arr.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
    }

    private static Sprite[][] SliceSheet(string assetPath, string prefix)
    {
        TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (imp == null) return null;

        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Multiple;
        imp.spritePixelsPerUnit = 120f;
        imp.alphaIsTransparency = true;
        imp.filterMode = FilterMode.Bilinear;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.mipmapEnabled = false;
        imp.maxTextureSize = 2048;

        int texW = 1344, texH = 756;
        Texture2D probe = new Texture2D(2, 2);
        if (probe.LoadImage(File.ReadAllBytes(assetPath)))
        {
            texW = probe.width;
            texH = probe.height;
        }
        Object.DestroyImmediate(probe);
        int cw = texW / 8;
        int ch = texH / 4;

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var dataProvider = factory.GetSpriteEditorDataProviderFromObject(imp);
        dataProvider.InitSpriteEditorDataProvider();

        string[] dirNames = { "SE", "SW", "NE", "NW" };
        SpriteRect[] rects = new SpriteRect[32];
        int idx = 0;
        for (int r = 0; r < 4; r++)
        {
            for (int c = 0; c < 8; c++)
            {
                rects[idx++] = new SpriteRect
                {
                    name = $"{prefix}_{dirNames[r]}_{c}",
                    rect = new Rect(c * cw, (3 - r) * ch, cw, ch),
                    alignment = SpriteAlignment.Custom,
                    pivot = new Vector2(0.5f, 0.08f)
                };
            }
        }
        dataProvider.SetSpriteRects(rects);
        dataProvider.Apply();
        imp.SaveAndReimport();

        Sprite[] loaded = AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>().ToArray();
        Sprite[][] outRows = new Sprite[4][];
        for (int r = 0; r < 4; r++)
        {
            outRows[r] = new Sprite[8];
            for (int c = 0; c < 8; c++)
            {
                string nm = $"{prefix}_{dirNames[r]}_{c}";
                outRows[r][c] = loaded.FirstOrDefault(s => s.name == nm);
            }
        }
        return outRows;
    }
}
