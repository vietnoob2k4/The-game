using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Editor utility to slice ArenaPaladin_WalkSheet.png &amp; ArenaPaladin_AttackSheet.png (8x4: SE, SW, NE, NW)
/// and bake ArenaPaladin_NPC ("Nữ Hiệp Sĩ Bạch Kim") into FantasiaArenaRoot at grid (35.0, 24.2).
/// She is a directly recruitable combat CompanionNPC25D (respects the 4-companion cap).
/// Note: FantasiaArenaMap25D also auto-spawns her at runtime if not baked into SampleScene.unity.
/// </summary>
public static class SetupArenaPaladin
{
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string ArenaRootName = "FantasiaArenaRoot";
    private const string NpcObjName = "ArenaPaladin_NPC";
    private const string WalkSheetPath = "Assets/Resources/FantasiaArena/ArenaPaladin_WalkSheet.png";
    private const string AttackSheetPath = "Assets/Resources/FantasiaArena/ArenaPaladin_AttackSheet.png";
    private const float GuardGridX = 35.0f;
    private const float GuardGridY = 24.2f;

    [MenuItem("Tools/Setup Arena Paladin Companion")]
    public static void MenuRunSetup()
    {
        if (!File.Exists(WalkSheetPath) || !File.Exists(AttackSheetPath))
        {
            Debug.LogError("[SetupArenaPaladin] Missing sprite sheets in Assets/Resources/FantasiaArena/.");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        GameObject arenaRoot = activeScene.GetRootGameObjects().FirstOrDefault(g => g.name == ArenaRootName);
        if (arenaRoot == null)
        {
            Debug.LogError($"[SetupArenaPaladin] Missing {ArenaRootName} in scene.");
            return;
        }

        FantasiaArenaMap25D arenaMap = arenaRoot.GetComponent<FantasiaArenaMap25D>();
        if (arenaMap == null)
        {
            Debug.LogError($"[SetupArenaPaladin] Missing FantasiaArenaMap25D on {ArenaRootName}.");
            return;
        }

        Sprite[][] walk = SliceSheet(WalkSheetPath, "ArenaPaladin_Walk");
        Sprite[][] atk = SliceSheet(AttackSheetPath, "ArenaPaladin_Atk");
        if (walk == null || atk == null || walk[1][0] == null)
        {
            Debug.LogError("[SetupArenaPaladin] Failed to slice sprite sheets.");
            return;
        }

        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        PlayerInventoryStatus25D inv = Object.FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        Transform old = arenaRoot.transform.Find(NpcObjName);
        if (old != null) Object.DestroyImmediate(old.gameObject);

        GameObject go = new GameObject(NpcObjName);
        go.transform.SetParent(arenaRoot.transform, false);
        Vector2 pos = arenaMap.GridToLocal(GuardGridX, GuardGridY);
        go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one * 0.46f;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = walk[1][0];
        if (spriteMat != null) sr.sharedMaterial = spriteMat;

        CompanionNPC25D comp = go.AddComponent<CompanionNPC25D>();
        SerializedObject cSo = new SerializedObject(comp);
        cSo.FindProperty("spriteRenderer").objectReferenceValue = sr;
        if (player != null) cSo.FindProperty("playerTransform").objectReferenceValue = player.transform;
        if (inv != null) cSo.FindProperty("inventory").objectReferenceValue = inv;
        if (hud != null) cSo.FindProperty("hud").objectReferenceValue = hud;

        cSo.FindProperty("npcName").stringValue = "Nữ Hiệp Sĩ Bạch Kim";
        cSo.FindProperty("promptLabel").stringValue = "[E] Nữ Hiệp Sĩ Bạch Kim";
        cSo.FindProperty("followDistance").floatValue = 0.88f;
        cSo.FindProperty("moveSpeed").floatValue = 2.10f;
        cSo.FindProperty("walkFps").floatValue = 9.5f;
        cSo.FindProperty("attackFps").floatValue = 13.5f;
        cSo.FindProperty("attackDamage").intValue = 20;
        cSo.FindProperty("combatSearchRadius").floatValue = 4.5f;
        cSo.FindProperty("attackRange").floatValue = 1.15f;
        cSo.FindProperty("attackCooldown").floatValue = 1.05f;
        cSo.FindProperty("interactRadius").floatValue = 1.25f;
        cSo.FindProperty("fightBeforeRecruit").boolValue = false;
        cSo.FindProperty("requireDuelToRecruit").boolValue = false;
        cSo.FindProperty("recruitMessage").stringValue = "Vinh hạnh của ta! Từ giờ thanh kiếm và tấm khiên bạch kim này sẽ sát cánh bảo vệ ngươi khắp Fantasia!";

        AssignStringArray(cSo.FindProperty("dialogueLines"), new[]
        {
            "Nữ Hiệp Sĩ Bạch Kim: Chào lữ khách! Ta đang luyện kiếm bên võ đài Hoàng gia này để chuẩn bị cho những trận chiến lớn.",
            "Nữ Hiệp Sĩ Bạch Kim: Đường kiếm của ta nhanh và chuẩn xác, còn tấm khiên này đủ sức che chắn giữa vòng vây quái vật.",
            "Nữ Hiệp Sĩ Bạch Kim: Bất cứ lúc nào cần người đồng hành đáng tin cậy, cứ mời ta vào tổ đội nhé!"
        });

        AssignSpriteArray(cSo.FindProperty("walkSE"), walk[0]);
        AssignSpriteArray(cSo.FindProperty("walkSW"), walk[1]);
        AssignSpriteArray(cSo.FindProperty("walkNE"), walk[2]);
        AssignSpriteArray(cSo.FindProperty("walkNW"), walk[3]);
        AssignSpriteArray(cSo.FindProperty("attackSE"), atk[0]);
        AssignSpriteArray(cSo.FindProperty("attackSW"), atk[1]);
        AssignSpriteArray(cSo.FindProperty("attackNE"), atk[2]);
        AssignSpriteArray(cSo.FindProperty("attackNW"), atk[3]);

        cSo.ApplyModifiedPropertiesWithoutUndo();
        comp.UpdateDepthSort();

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);
        Debug.Log($"[SetupArenaPaladin] Placed {NpcObjName} at grid ({GuardGridX}, {GuardGridY}) local ({pos.x:F2}, {pos.y:F2}).");
    }

    private static void AssignStringArray(SerializedProperty prop, string[] values)
    {
        if (prop == null || values == null) return;
        prop.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            prop.GetArrayElementAtIndex(i).stringValue = values[i];
    }

    private static void AssignSpriteArray(SerializedProperty prop, Sprite[] frames)
    {
        if (prop == null || frames == null) return;
        prop.arraySize = frames.Length;
        for (int i = 0; i < frames.Length; i++)
            prop.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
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
