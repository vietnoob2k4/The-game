using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Slices Assets/Sprites/FantasiaAmazon/AmazonCentaurGuardWalkSheet.png and
/// AmazonCentaurGuardAttackSheet.png (1344x756 RGBA, 8x4, cell 168x189, row order SW, SE, NE, NW)
/// and places the Centaur Gate Guard NPC in front of the Amazon Rainforest gate.
/// </summary>
public static class SetupAmazonCentaurGuard
{
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string AmazonRootName = "FantasiaAmazonRoot";
    private const string GuardObjectName = "AmazonCentaurGuard_NPC";
    private const string WalkSheetPath = "Assets/Sprites/FantasiaAmazon/AmazonCentaurGuardWalkSheet.png";
    private const string AttackSheetPath = "Assets/Sprites/FantasiaAmazon/AmazonCentaurGuardAttackSheet.png";

    [MenuItem("Tools/Setup Amazon Centaur Gate Guard")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    public static void RunSetup(bool silent)
    {
        if (!File.Exists(WalkSheetPath) || !File.Exists(AttackSheetPath))
        {
            if (!silent) Debug.LogError("[SetupAmazonCentaurGuard] Missing Centaur sprite sheets in Assets/Sprites/FantasiaAmazon/.");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        GameObject amazonRoot = FindRoot(AmazonRootName);
        if (amazonRoot == null)
        {
            if (!silent) Debug.LogWarning($"[SetupAmazonCentaurGuard] Missing {AmazonRootName}.");
            return;
        }

        FantasiaAmazonMap25D amazonMap = amazonRoot.GetComponent<FantasiaAmazonMap25D>();
        if (amazonMap == null)
        {
            if (!silent) Debug.LogError($"[SetupAmazonCentaurGuard] Missing FantasiaAmazonMap25D on {AmazonRootName}.");
            return;
        }

        bool prevActive = amazonRoot.activeSelf;

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        // Verified 1344x756 (8x4, cell 168x189): row 0=SW, 1=SE, 2=NE, 3=NW (Unity Y inverted)
        // Hoof baseline normalized at top-down y=179 -> Unity bottom-up pivot Y = 9/189.
        float[] rowRectY  = { 567f, 378f, 189f, 0f };
        float[] rowPivotY = { 9f / 189f, 9f / 189f, 9f / 189f, 9f / 189f };

        Sprite[][] walkFrames = SliceSheet(WalkSheetPath, "AmazonCentaurGuardWalk", 120f, 8, 168f, 189f, rowRectY, rowPivotY);
        Sprite[][] atkFrames  = SliceSheet(AttackSheetPath, "AmazonCentaurGuardAtk", 120f, 8, 168f, 189f, rowRectY, rowPivotY);

        if (walkFrames == null || walkFrames[0][0] == null || atkFrames == null || atkFrames[0][0] == null)
        {
            if (!silent) Debug.LogError("[SetupAmazonCentaurGuard] Failed to slice Centaur Guard sheets.");
            return;
        }

        Transform old = amazonRoot.transform.Find(GuardObjectName);
        if (old != null) Object.DestroyImmediate(old.gameObject);

        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        PlayerInventoryStatus25D inv = Object.FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        // Verified dry, walkable, 0.0% head / 0.0% body occluded on main stone road right in front of the Amazon gate
        Vector2 guardGrid = new Vector2(55.6f, 17.5f);
        Vector2 guardLocal = amazonMap.GridToLocal(guardGrid.x, guardGrid.y);

        GameObject go = new GameObject(GuardObjectName);
        go.transform.SetParent(amazonRoot.transform, false);
        go.transform.localPosition = new Vector3(guardLocal.x, guardLocal.y, 0f);
        go.transform.localScale = Vector3.one * 0.68f;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = walkFrames[0][0]; // SW facing down the jungle road
        if (spriteMat != null) sr.sharedMaterial = spriteMat;
        sr.color = Color.white;

        AmazonCentaurGuardNPC25D npc = go.AddComponent<AmazonCentaurGuardNPC25D>();
        SerializedObject so = new SerializedObject(npc);
        so.FindProperty("spriteRenderer").objectReferenceValue = sr;
        if (player != null) so.FindProperty("playerTransform").objectReferenceValue = player.transform;
        if (inv != null) so.FindProperty("inventory").objectReferenceValue = inv;
        if (hud != null) so.FindProperty("hud").objectReferenceValue = hud;
        so.FindProperty("amazonMap").objectReferenceValue = amazonMap;
        so.FindProperty("gateAnchorLocal").vector2Value = amazonMap.ExitGateLocalPosition;

        // Verified sheet row order: [0]=SW, [1]=SE, [2]=NE, [3]=NW
        AssignSpriteArray(so.FindProperty("framesSW"), walkFrames[0]);
        AssignSpriteArray(so.FindProperty("framesSE"), walkFrames[1]);
        AssignSpriteArray(so.FindProperty("framesNE"), walkFrames[2]);
        AssignSpriteArray(so.FindProperty("framesNW"), walkFrames[3]);

        AssignSpriteArray(so.FindProperty("attackSW"), atkFrames[0]);
        AssignSpriteArray(so.FindProperty("attackSE"), atkFrames[1]);
        AssignSpriteArray(so.FindProperty("attackNE"), atkFrames[2]);
        AssignSpriteArray(so.FindProperty("attackNW"), atkFrames[3]);

        so.ApplyModifiedPropertiesWithoutUndo();
        npc.UpdateDepthSort();

        amazonRoot.SetActive(prevActive);
        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Debug.Log($"[SetupAmazonCentaurGuard] Placed {GuardObjectName} at Grid ({guardGrid.x:F1}, {guardGrid.y:F1}) / Local ({guardLocal.x:F2}, {guardLocal.y:F2}).");
    }

    private static Sprite[][] SliceSheet(
        string assetPath,
        string namePrefix,
        float ppu,
        int frameCount,
        float cellW,
        float cellH,
        float[] rowRectY,
        float[] rowPivotY)
    {
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null) return null;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = ppu;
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

        string[] dirNames = { "SW", "SE", "NE", "NW" };
        List<SpriteRect> rects = new List<SpriteRect>(4 * frameCount);
        for (int r = 0; r < 4; r++)
        {
            for (int f = 0; f < frameCount; f++)
            {
                rects.Add(new SpriteRect
                {
                    name = $"{namePrefix}_{dirNames[r]}_{f}",
                    rect = new Rect(f * cellW, rowRectY[r], cellW, cellH),
                    alignment = SpriteAlignment.Custom,
                    pivot = new Vector2(0.5f, rowPivotY[r])
                });
            }
        }

        provider.SetSpriteRects(rects.ToArray());
        provider.Apply();
        importer.SaveAndReimport();

        Dictionary<string, Sprite> byName = AssetDatabase.LoadAllAssetsAtPath(assetPath)
            .OfType<Sprite>()
            .ToDictionary(s => s.name, s => s);

        Sprite[][] result = new Sprite[4][];
        for (int r = 0; r < 4; r++)
        {
            result[r] = new Sprite[frameCount];
            for (int f = 0; f < frameCount; f++)
            {
                byName.TryGetValue($"{namePrefix}_{dirNames[r]}_{f}", out result[r][f]);
            }
        }
        return result;
    }

    private static void AssignSpriteArray(SerializedProperty prop, Sprite[] sprites)
    {
        prop.arraySize = sprites.Length;
        for (int i = 0; i < sprites.Length; i++)
            prop.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
    }

    private static GameObject FindRoot(string targetName)
    {
        Scene scene = SceneManager.GetActiveScene();
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.name == targetName) return root;
        return null;
    }
}
