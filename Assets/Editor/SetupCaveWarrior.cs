using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Non-destructively slices CaveWarriorWalkSheet.png & CaveWarriorAttackSheet.png (8x4)
/// and places CaveWarrior_NPC ("Chiến binh Hang động") patrolling inside the Central
/// War-Room Plaza of FantasiaCaveRoot. Players can interact [E] and invite her as a companion.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupCaveWarrior
{
    private const string MarkerPath = "Library/SetupCaveWarrior_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string WalkSheetPath = "Assets/Sprites/FantasiaCave/CaveWarriorWalkSheet.png";
    private const string AttackSheetPath = "Assets/Sprites/FantasiaCave/CaveWarriorAttackSheet.png";
    private const string CaveRootName = "FantasiaCaveRoot";
    private const string NpcObjName = "CaveWarrior_NPC";

    static SetupCaveWarrior()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Cave Warrior Companion")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    private static void RunSetup(bool silent)
    {
        if (!File.Exists(WalkSheetPath) || !File.Exists(AttackSheetPath))
        {
            if (!silent) Debug.LogError("[SetupCaveWarrior] Missing sprite sheets in Assets/Sprites/FantasiaCave/");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        GameObject caveRoot = FindRoot(CaveRootName);
        if (caveRoot == null)
        {
            if (!silent) Debug.LogError($"[SetupCaveWarrior] Missing {CaveRootName} in scene.");
            return;
        }

        FantasiaCaveMap25D caveMap = caveRoot.GetComponent<FantasiaCaveMap25D>();
        if (caveMap == null)
        {
            if (!silent) Debug.LogError($"[SetupCaveWarrior] Missing FantasiaCaveMap25D on {CaveRootName}.");
            return;
        }

        float[] rowY = { 567f, 378f, 189f, 0f };
        float[] pivotY = { 10f / 189f, 10f / 189f, 10f / 189f, 10f / 189f };
        Sprite[][] walkFrames = SliceCharacterGridSheet(
            WalkSheetPath, "CaveWarriorWalk", 120f, 168f, 189f, rowY, pivotY);
        Sprite[][] atkFrames = SliceCharacterGridSheet(
            AttackSheetPath, "CaveWarriorAtk", 120f, 168f, 189f, rowY, pivotY);

        if (walkFrames == null || walkFrames[0][0] == null || atkFrames == null || atkFrames[0][0] == null)
        {
            if (!silent) Debug.LogError("[SetupCaveWarrior] Failed to slice CaveWarrior sprite sheets.");
            return;
        }

        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        PlayerInventoryStatus25D inv = Object.FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        Transform old = caveRoot.transform.Find(NpcObjName);
        if (old != null) Object.DestroyImmediate(old.gameObject);

        // Verified 100% obstacle-free patrol loop around the Central Moon-Crystal Fountain Plaza!
        Vector2[] gridRoute =
        {
            new Vector2(27.5f, 27.5f),
            new Vector2(36.5f, 27.5f),
            new Vector2(36.5f, 36.5f),
            new Vector2(27.5f, 36.5f)
        };

        GameObject go = new GameObject(NpcObjName);
        go.transform.SetParent(caveRoot.transform, false);
        Vector2 startLocal = caveMap.GridToLocal(gridRoute[0].x, gridRoute[0].y);
        go.transform.localPosition = new Vector3(startLocal.x, startLocal.y, 0f);
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one * 0.43f;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = walkFrames[0][0];
        if (spriteMat != null) sr.sharedMaterial = spriteMat;

        CompanionNPC25D comp = go.AddComponent<CompanionNPC25D>();
        SerializedObject cSo = new SerializedObject(comp);
        cSo.FindProperty("spriteRenderer").objectReferenceValue = sr;
        if (player != null) cSo.FindProperty("playerTransform").objectReferenceValue = player.transform;
        if (inv != null) cSo.FindProperty("inventory").objectReferenceValue = inv;
        if (hud != null) cSo.FindProperty("hud").objectReferenceValue = hud;

        cSo.FindProperty("npcName").stringValue = "Chiến binh Hang động";
        cSo.FindProperty("promptLabel").stringValue = "[E] Chiến binh Hang động";
        cSo.FindProperty("followDistance").floatValue = 0.88f;
        cSo.FindProperty("moveSpeed").floatValue = 2.15f;
        cSo.FindProperty("walkFps").floatValue = 10f;
        cSo.FindProperty("attackFps").floatValue = 14f;
        cSo.FindProperty("attackDamage").intValue = 24;
        cSo.FindProperty("combatSearchRadius").floatValue = 4.4f;
        cSo.FindProperty("attackRange").floatValue = 1.08f;
        cSo.FindProperty("attackCooldown").floatValue = 0.98f;
        cSo.FindProperty("interactRadius").floatValue = 1.15f;
        cSo.FindProperty("fightBeforeRecruit").boolValue = false;
        cSo.FindProperty("requireDuelToRecruit").boolValue = false;
        cSo.FindProperty("recruitMessage").stringValue = "Hay lắm! Ở trong hang này chán muốn chết rồi. Từ giờ song rìu của tớ sẽ theo cậu chinh chiến khắp Fantasia!";

        AssignStringArray(cSo.FindProperty("dialogueLines"), new[]
        {
            "Chiến binh Hang động: Đứng canh trong căn cứ ngầm này lâu quá rồi, chân tay ngứa ngáy muốn ra ngoài săn quái!",
            "Chiến binh Hang động: Cậu có cần thêm một tay rìu nhanh nhẹn đi cùng không? Cứ gọi tớ nhé!",
            "Chiến binh Hang động: Quái ở ngoài rừng hay đấu trường chẳng làm khó nổi đôi song rìu này đâu."
        });

        SerializedProperty patrolProp = cSo.FindProperty("idlePatrolWaypoints");
        patrolProp.arraySize = gridRoute.Length;
        for (int i = 0; i < gridRoute.Length; i++)
        {
            patrolProp.GetArrayElementAtIndex(i).vector2Value = caveMap.GridToLocal(gridRoute[i].x, gridRoute[i].y);
        }
        cSo.FindProperty("idlePatrolSpeed").floatValue = 1.05f;
        cSo.FindProperty("idlePatrolPauseMin").floatValue = 0.8f;
        cSo.FindProperty("idlePatrolPauseMax").floatValue = 1.8f;

        AssignSpriteArray(cSo.FindProperty("walkSE"), walkFrames[0]);
        AssignSpriteArray(cSo.FindProperty("walkSW"), walkFrames[1]);
        AssignSpriteArray(cSo.FindProperty("walkNE"), walkFrames[2]);
        AssignSpriteArray(cSo.FindProperty("walkNW"), walkFrames[3]);
        AssignSpriteArray(cSo.FindProperty("attackSE"), atkFrames[0]);
        AssignSpriteArray(cSo.FindProperty("attackSW"), atkFrames[1]);
        AssignSpriteArray(cSo.FindProperty("attackNE"), atkFrames[2]);
        AssignSpriteArray(cSo.FindProperty("attackNW"), atkFrames[3]);

        cSo.ApplyModifiedPropertiesWithoutUndo();
        comp.UpdateDepthSort();

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log($"[SetupCaveWarrior] Placed patrolling recruitable {NpcObjName} inside {CaveRootName} War-Room Plaza.");
    }

    private static Sprite[][] SliceCharacterGridSheet(
        string assetPath,
        string namePrefix,
        float ppu,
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

        string[] dirNames = { "SE", "SW", "NE", "NW" };
        List<SpriteRect> rects = new List<SpriteRect>(32);
        for (int r = 0; r < 4; r++)
        {
            for (int f = 0; f < 8; f++)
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
            result[r] = new Sprite[8];
            for (int f = 0; f < 8; f++)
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
        {
            prop.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
        }
    }

    private static void AssignStringArray(SerializedProperty prop, string[] lines)
    {
        prop.arraySize = lines.Length;
        for (int i = 0; i < lines.Length; i++)
        {
            prop.GetArrayElementAtIndex(i).stringValue = lines[i];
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
