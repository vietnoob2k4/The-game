#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// One-click Editor tool to persist PriestessLyra_NPC directly into SampleScene.unity
/// under FantasiaForestRoot (she also auto-spawns at runtime via FantasiaForestMap25D.Awake()).
/// </summary>
public static class SetupPriestessCompanion
{
    private const string WalkPath = "Assets/Resources/FantasiaForest/PriestessWalkSheet.png";
    private const string HealPath = "Assets/Resources/FantasiaForest/PriestessHealSheet.png";

    [MenuItem("Tools/Add Priestess Healer Companion to Village")]
    public static void Install()
    {
        ConfigureSheet(WalkPath);
        ConfigureSheet(HealPath);

        FantasiaForestMap25D forestMap = Object.FindAnyObjectByType<FantasiaForestMap25D>(FindObjectsInactive.Include);
        if (forestMap == null)
        {
            EditorUtility.DisplayDialog("Setup Priestess", "Không tìm thấy FantasiaForestMap25D trong scene.", "OK");
            return;
        }

        Transform existing = forestMap.transform.Find("PriestessLyra_NPC");
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        Sprite[][] walkRows = LoadSliced(WalkPath);
        Sprite[][] healRows = LoadSliced(HealPath);
        if (walkRows[0].Length < 8 || healRows[0].Length < 8)
        {
            EditorUtility.DisplayDialog("Setup Priestess", "Không đủ frame 8x4 sau khi import sprite sheet.", "OK");
            return;
        }

        GameObject go = new GameObject("PriestessLyra_NPC");
        go.transform.SetParent(forestMap.transform, false);
        Vector2 lp = forestMap.GridToLocal(48.8f, 44.2f);
        go.transform.localPosition = new Vector3(lp.x, lp.y, 0f);
        go.transform.localScale = Vector3.one * 0.44f;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = walkRows[0][0];
        sr.sortingOrder = -Mathf.RoundToInt(lp.y * 100f);

        PlayerMover25D mover = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        PlayerInventoryStatus25D inv = Object.FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);

        CompanionNPC25D comp = go.AddComponent<CompanionNPC25D>();
        comp.ConfigureHealerCompanion(
            "Nữ Tu Sĩ Lyra",
            "[E] Nữ Tu Sĩ Lyra",
            walkRows[0], walkRows[1], walkRows[2], walkRows[3],
            healRows[0], healRows[1], healRows[2], healRows[3],
            mover != null ? mover.transform : null,
            inv, hud);

        EditorUtility.SetDirty(go);
        EditorSceneManager.MarkSceneDirty(forestMap.gameObject.scene);
        Selection.activeGameObject = go;
        EditorUtility.DisplayDialog("Setup Priestess", "Đã thêm Nữ Tu Sĩ Lyra vào Làng Khởi Đầu (Grid 48.8, 44.2 — trước cây đa đầu làng). Nhớ nhấn Ctrl+S để lưu scene!", "OK");
    }

    private static void ConfigureSheet(string assetPath)
    {
        TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (ti == null) return;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Multiple;
        ti.spritePixelsToUnits = 120f;
        ti.filterMode = FilterMode.Bilinear;
        ti.maxTextureSize = 2048;
        ti.alphaIsTransparency = true;
        ti.mipmapEnabled = false;

        int cw = 1344 / 8;
        int ch = 756 / 4;
        var metas = new List<SpriteMetaData>(32);
        string[] dirs = { "SE", "SW", "NE", "NW" };
        for (int r = 0; r < 4; r++)
        {
            int y = (3 - r) * ch;
            for (int c = 0; c < 8; c++)
            {
                metas.Add(new SpriteMetaData
                {
                    name = $"{System.IO.Path.GetFileNameWithoutExtension(assetPath)}_{dirs[r]}_{c}",
                    rect = new Rect(c * cw, y, cw, ch),
                    alignment = (int)SpriteAlignment.Custom,
                    pivot = new Vector2(0.5f, 0.08f)
                });
            }
        }
#pragma warning disable 618
        ti.spritesheet = metas.ToArray();
#pragma warning restore 618
        ti.SaveAndReimport();
    }

    private static Sprite[][] LoadSliced(string assetPath)
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
        string[] dirs = { "SE", "SW", "NE", "NW" };
        Sprite[][] rows = new Sprite[4][];
        for (int r = 0; r < 4; r++)
        {
            var list = new List<Sprite>(8);
            for (int c = 0; c < 8; c++)
            {
                string target = $"{System.IO.Path.GetFileNameWithoutExtension(assetPath)}_{dirs[r]}_{c}";
                for (int i = 0; i < assets.Length; i++)
                {
                    if (assets[i] is Sprite s && s.name == target) { list.Add(s); break; }
                }
            }
            rows[r] = list.ToArray();
        }
        return rows;
    }
}
#endif
