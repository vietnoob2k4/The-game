using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Non-destructively slices Assets/Sprites/FantasiaCastle/RoyalQueenSheet.png (8x4)
/// and places the Royal Queen ("Nữ Vương Fantasia") standing before the throne inside
/// FantasiaCastleInteriorRoot without rebuilding the castle or touching any manual edits.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupCastleQueen
{
    private const string MarkerPath = "Library/SetupCastleQueen_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string SheetPath = "Assets/Sprites/FantasiaCastle/RoyalQueenSheet.png";
    private const string CastleRootName = "FantasiaCastleInteriorRoot";
    private const string QueenObjectName = "CastleQueen_NPC";

    static SetupCastleQueen()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Castle Queen (Nữ Vương)")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    private static void RunSetup(bool silent)
    {
        if (!File.Exists(SheetPath))
        {
            if (!silent) Debug.LogError($"[SetupCastleQueen] Missing sprite sheet: {SheetPath}");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        GameObject castleRoot = FindRoot(CastleRootName);
        if (castleRoot == null)
        {
            if (!silent) Debug.LogError($"[SetupCastleQueen] Missing {CastleRootName}. Run Tools/Setup Fantasia Castle Interior first.");
            return;
        }

        FantasiaCastleInteriorMap25D castleMap = castleRoot.GetComponent<FantasiaCastleInteriorMap25D>();
        if (castleMap == null)
        {
            if (!silent) Debug.LogError($"[SetupCastleQueen] Missing FantasiaCastleInteriorMap25D on {CastleRootName}.");
            return;
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        Sprite[][] frames = SliceQueenSheet();
        if (frames == null || frames[0][0] == null)
        {
            if (!silent) Debug.LogError("[SetupCastleQueen] Failed to slice RoyalQueenSheet.png.");
            return;
        }

        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        PlayerInventoryStatus25D inv = Object.FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        Transform oldQueen = castleRoot.transform.Find(QueenObjectName);
        if (oldQueen != null) Object.DestroyImmediate(oldQueen.gameObject);

        GameObject qGo = new GameObject(QueenObjectName);
        qGo.transform.SetParent(castleRoot.transform, false);

        // Stand majestically right in front of the Royal Throne dais on the central royal carpet runner
        Vector2 qPos = castleMap.GridToLocal(10.5f, 3.25f);
        qGo.transform.localPosition = new Vector3(qPos.x, qPos.y, 0f);
        qGo.transform.localRotation = Quaternion.identity;
        qGo.transform.localScale = Vector3.one * 0.72f;

        SpriteRenderer qSr = qGo.AddComponent<SpriteRenderer>();
        qSr.sprite = frames[1][0] != null ? frames[1][0] : frames[0][0];
        if (spriteMat != null) qSr.sharedMaterial = spriteMat;

        NeighborNPC25D npc = qGo.AddComponent<NeighborNPC25D>();
        SerializedObject nSo = new SerializedObject(npc);
        nSo.FindProperty("spriteRenderer").objectReferenceValue = qSr;
        if (player != null) nSo.FindProperty("playerTransform").objectReferenceValue = player.transform;
        if (inv != null) nSo.FindProperty("inventory").objectReferenceValue = inv;
        if (hud != null) nSo.FindProperty("hud").objectReferenceValue = hud;
        nSo.FindProperty("interactRadius").floatValue = 1.65f;
        nSo.FindProperty("defaultFacing").enumValueIndex = (int)NeighborNPC25D.DefaultFacing.SW;
        nSo.FindProperty("idleSE").objectReferenceValue = frames[0][0];
        nSo.FindProperty("idleSW").objectReferenceValue = frames[1][0] != null ? frames[1][0] : frames[0][0];
        nSo.FindProperty("idleNE").objectReferenceValue = frames[2][0] != null ? frames[2][0] : frames[0][0];
        nSo.FindProperty("idleNW").objectReferenceValue = frames[3][0] != null ? frames[3][0] : frames[0][0];
        nSo.FindProperty("promptLabel").stringValue = "[E] Nữ Vương Fantasia";
        nSo.FindProperty("actionMode").enumValueIndex = (int)NeighborNPC25D.ActionMode.TalkOnly;

        SerializedProperty linesProp = nSo.FindProperty("dialogueLines");
        string[] lines =
        {
            "Nữ Vương Fantasia: Chào mừng nhà lữ hành đến với Đại điện Hoàng gia của Kinh thành Fantasia!",
            "Nữ Vương Fantasia: Gần đây vùng biên phía bắc khu rừng khởi đầu xuất hiện khe nứt dẫn sang Quỷ Giới. Các cận vệ hoàng gia đang ngày đêm cảnh giác.",
            "Nữ Vương Fantasia: Dưới lòng đất có thành phố Elf do Delva trị vì, còn phía đông nam kinh thành là Đấu trường Hoàng gia của Rebecca.",
            "Nữ Vương Fantasia: Hãy rèn luyện thật vững mạnh và chiêu mộ những đồng hành đáng tin cậy — cánh cửa Lâu đài luôn rộng mở chào đón ngươi!"
        };
        linesProp.arraySize = lines.Length;
        for (int i = 0; i < lines.Length; i++)
        {
            linesProp.GetArrayElementAtIndex(i).stringValue = lines[i];
        }
        nSo.ApplyModifiedPropertiesWithoutUndo();
        npc.UpdateDepthSort();

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[SetupCastleQueen] Placed Royal Queen ('Nữ Vương Fantasia') in front of the throne inside FantasiaCastleInteriorRoot.");
    }

    private static Sprite[][] SliceQueenSheet()
    {
        TextureImporter imp = AssetImporter.GetAtPath(SheetPath) as TextureImporter;
        if (imp == null) return null;

        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Multiple;
        imp.spritePixelsPerUnit = 120f;
        imp.alphaIsTransparency = true;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.mipmapEnabled = false;
        imp.filterMode = FilterMode.Bilinear;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.SaveAndReimport();

        SpriteDataProviderFactories factory = new SpriteDataProviderFactories();
        factory.Init();
        ISpriteEditorDataProvider provider = factory.GetSpriteEditorDataProviderFromObject(imp);
        provider.InitSpriteEditorDataProvider();

        float cellW = 168f;
        float cellH = 189f;
        float[] rowRectY = { 567f, 378f, 189f, 0f };
        float pivotY = 10f / 189f;
        string[] dirNames = { "SE", "SW", "NE", "NW" };

        List<SpriteRect> rects = new List<SpriteRect>(32);
        for (int r = 0; r < 4; r++)
        {
            for (int f = 0; f < 8; f++)
            {
                rects.Add(new SpriteRect
                {
                    name = $"RoyalQueen_{dirNames[r]}_{f}",
                    rect = new Rect(f * cellW, rowRectY[r], cellW, cellH),
                    alignment = SpriteAlignment.Custom,
                    pivot = new Vector2(0.5f, pivotY)
                });
            }
        }

        provider.SetSpriteRects(rects.ToArray());
        provider.Apply();
        imp.SaveAndReimport();

        Dictionary<string, Sprite> byName = AssetDatabase.LoadAllAssetsAtPath(SheetPath)
            .OfType<Sprite>()
            .ToDictionary(s => s.name, s => s);

        Sprite[][] result = new Sprite[4][];
        for (int r = 0; r < 4; r++)
        {
            result[r] = new Sprite[8];
            for (int f = 0; f < 8; f++)
                byName.TryGetValue($"RoyalQueen_{dirNames[r]}_{f}", out result[r][f]);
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
