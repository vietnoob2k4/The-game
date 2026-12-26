using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Non-destructively upgrades FantasiaCaveRoot into the fortified underground
/// Elf Combat Outpost (Căn cứ chiến đấu ngầm) by wiring all authentic pixel-art
/// base props into FantasiaCaveMap25D, rebuilding GeneratedCave, and re-anchoring
/// CaveExpMerchant_NPC cleanly at her command stall.
/// Does NOT touch FantasiaForestRoot or any other zone.
/// </summary>
[InitializeOnLoad]
public static class UpgradeFantasiaCaveBase
{
    private const string MarkerPath = "Library/UpgradeFantasiaCaveBase_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";

    static UpgradeFantasiaCaveBase()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunUpgrade(silent: true);
        };
    }

    [MenuItem("Tools/Upgrade Fantasia Cave (Elf Combat Base)")]
    public static void MenuRunUpgrade() => RunUpgrade(silent: false);

    private static void RunUpgrade(bool silent)
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        GameObject caveRoot = FindByNameInScene("FantasiaCaveRoot");
        FantasiaCaveMap25D caveMap = caveRoot != null ? caveRoot.GetComponent<FantasiaCaveMap25D>() : null;
        if (caveRoot == null || caveMap == null)
        {
            if (!silent) Debug.LogWarning("[UpgradeFantasiaCaveBase] Missing FantasiaCaveRoot or FantasiaCaveMap25D.");
            return;
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        SerializedObject so = new SerializedObject(caveMap);
        SetProp(so, "stallSprite",         "Assets/Sprites/FantasiaForest/village_stall_00.png",      new Vector2(0.5f, 0.14f));
        SetProp(so, "forgeSprite",         "Assets/Sprites/FantasiaForest/village_blacksmith_00.png", new Vector2(0.5f, 0.16f));
        SetProp(so, "tableSprite",         "Assets/Sprites/FantasiaHouseTiles/fh_tea_table.png",      new Vector2(0.5f, 0.16f));
        SetProp(so, "rugSprite",           "Assets/Sprites/FantasiaHouseTiles/fh_rug_green.png",      new Vector2(0.5f, 0.50f));
        SetProp(so, "chestSprite",         "Assets/Sprites/FantasiaHouseTiles/fh_chest.png",          new Vector2(0.5f, 0.18f));
        SetProp(so, "cratesSprite",        "Assets/Sprites/FantasiaHouseTiles/fh_crates.png",         new Vector2(0.5f, 0.18f));
        SetProp(so, "bookshelfSprite",     "Assets/Sprites/FantasiaHouseTiles/fh_bookshelf.png",      new Vector2(0.5f, 0.10f));
        SetProp(so, "bedSprite",           "Assets/Sprites/FantasiaHouseTiles/fh_bed.png",            new Vector2(0.5f, 0.16f));
        SetProp(so, "rationSacksSprite",   "Assets/Sprites/GroceryStoreTiles/gs_rice_sacks.png",      new Vector2(0.5f, 0.18f));
        SetProp(so, "signBlankSprite",     "Assets/Sprites/FantasiaForest/decor_10.png",              new Vector2(0.5f, 0.10f));
        SetProp(so, "signArrowSprite",     "Assets/Sprites/FantasiaForest/decor_11.png",              new Vector2(0.5f, 0.10f));
        SetProp(so, "bridgeSprite",        "Assets/Sprites/FantasiaForest/decor_12.png",              new Vector2(0.5f, 0.45f));
        SetProp(so, "runeStoneSprite",     "Assets/Sprites/FantasiaForest/decor_13.png",              new Vector2(0.5f, 0.12f));
        SetProp(so, "barricadeRockSprite", "Assets/Sprites/FantasiaForest/prop_08.png",               new Vector2(0.5f, 0.16f));
        SetProp(so, "barricadeLogSprite",  "Assets/Sprites/FantasiaForest/prop_02.png",               new Vector2(0.5f, 0.18f));
        so.FindProperty("exitGrid").vector2IntValue = new Vector2Int(5, 18);
        so.FindProperty("spawnGrid").vector2IntValue = new Vector2Int(7, 18);
        so.ApplyModifiedPropertiesWithoutUndo();

        caveMap.BuildCave();

        // Re-anchor Elf Merchant cleanly in front of her Quartermaster Command Stall
        Transform merchantTf = caveRoot.transform.Find("CaveExpMerchant_NPC");
        if (merchantTf != null)
        {
            Vector2 mp = caveMap.MerchantLocalPosition;
            merchantTf.localPosition = new Vector3(mp.x, mp.y, 0f);
            CaveExpMerchantNPC25D npc = merchantTf.GetComponent<CaveExpMerchantNPC25D>();
            if (npc != null) npc.UpdateDepthSort();
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);
        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[UpgradeFantasiaCaveBase] Upgraded FantasiaCave into the Elf Combat Outpost Base (Command Stall, War-Room, North Forge, South Barracks, East Rune Bastion).");
    }

    private static void SetProp(SerializedObject so, string propName, string assetPath, Vector2 pivot)
    {
        Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        if (s == null && File.Exists(assetPath))
        {
            TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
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
                st.spritePivot = pivot;
                imp.SetTextureSettings(st);
                imp.SaveAndReimport();
            }
            s = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }
        SerializedProperty p = so.FindProperty(propName);
        if (p != null && s != null) p.objectReferenceValue = s;
    }

    private static GameObject FindByNameInScene(string targetName)
    {
        Scene scene = SceneManager.GetActiveScene();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == targetName) return root;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == targetName) return t.gameObject;
        }
        return null;
    }
}
