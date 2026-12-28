using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Non-destructively expands FantasiaCaveRoot into the sprawling 64x64 subterranean Elf City
/// (>3x larger than the original 36x36 outpost), wires the new bespoke Elven Citadel, House,
/// Moon-Crystal Fountain, Glow Lamp, and cave-living Lumina Tree sprites, rebuilds GeneratedCave,
/// and re-anchors all 7 cave NPCs onto verified obstacle-free Elf City avenues and plazas.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class UpgradeFantasiaCaveElfCity
{
    private const string MarkerPath = "Library/UpgradeFantasiaCaveElfCity_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string CaveRootName = "FantasiaCaveRoot";
    private const string ElfCityFolder = "Assets/Sprites/FantasiaCave/ElfCity";

    static UpgradeFantasiaCaveElfCity()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunUpgrade(silent: true);
        };
    }

    [MenuItem("Tools/Upgrade Fantasia Cave (Elf City 64x64)")]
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

        GameObject caveRoot = FindRoot(CaveRootName);
        FantasiaCaveMap25D caveMap = caveRoot != null ? caveRoot.GetComponent<FantasiaCaveMap25D>() : null;
        if (caveRoot == null || caveMap == null)
        {
            if (!silent) Debug.LogError("[UpgradeFantasiaCaveElfCity] Missing FantasiaCaveRoot or FantasiaCaveMap25D.");
            return;
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        SerializedObject so = new SerializedObject(caveMap);
        so.FindProperty("mapWidth").intValue = 64;
        so.FindProperty("mapHeight").intValue = 64;
        so.FindProperty("exitGrid").vector2IntValue = new Vector2Int(6, 32);
        so.FindProperty("spawnGrid").vector2IntValue = new Vector2Int(9, 32);

        // Existing base cave props
        SetSprite(so, "stallSprite",     "Assets/Sprites/FantasiaCave/Base/cb_elf_stall.png", new Vector2(0.5f, 0.14f));
        SetSprite(so, "forgeSprite",     "Assets/Sprites/FantasiaCave/Base/cb_forge.png",     new Vector2(0.5f, 0.14f));
        SetSprite(so, "tableSprite",     "Assets/Sprites/FantasiaCave/Base/cb_war_table.png", new Vector2(0.5f, 0.16f));
        SetSprite(so, "rugSprite",       "Assets/Sprites/FantasiaCave/Base/cb_rug.png",       new Vector2(0.5f, 0.50f));
        SetSprite(so, "chestSprite",     "Assets/Sprites/FantasiaCave/Base/cb_chest.png",     new Vector2(0.5f, 0.16f));
        SetSprite(so, "cratesSprite",    "Assets/Sprites/FantasiaCave/Base/cb_crates.png",    new Vector2(0.5f, 0.14f));
        SetSprite(so, "bookshelfSprite", "Assets/Sprites/FantasiaCave/Base/cb_shelf.png",     new Vector2(0.5f, 0.10f));
        SetSprite(so, "bedSprite",       "Assets/Sprites/FantasiaCave/Base/cb_bed.png",       new Vector2(0.5f, 0.16f));
        SetSprite(so, "runeStoneSprite", "Assets/Sprites/FantasiaCave/Base/cb_monolith.png",  new Vector2(0.5f, 0.10f));
        SetSprite(so, "barricadeSprite", "Assets/Sprites/FantasiaCave/Base/cb_barricade.png", new Vector2(0.5f, 0.16f));

        // New bespoke subterranean Elf City & cave-living tree sprites
        SetSprite(so, "elfCitadelSprite",    $"{ElfCityFolder}/elf_cave_citadel.png",  new Vector2(0.5f, 0.12f));
        SetSprite(so, "elfHouseSprite",      $"{ElfCityFolder}/elf_cave_house.png",    new Vector2(0.5f, 0.14f));
        SetSprite(so, "elfFountainSprite",   $"{ElfCityFolder}/elf_cave_fountain.png", new Vector2(0.5f, 0.22f));
        SetSprite(so, "elfLampSprite",       $"{ElfCityFolder}/elf_cave_lamp.png",     new Vector2(0.5f, 0.08f));
        SetSprite(so, "elfTreeTealSprite",   $"{ElfCityFolder}/elf_cave_tree_01.png",  new Vector2(0.5f, 0.10f));
        SetSprite(so, "elfTreeVioletSprite", $"{ElfCityFolder}/elf_cave_tree_02.png",  new Vector2(0.5f, 0.10f));
        so.ApplyModifiedPropertiesWithoutUndo();

        caveMap.BuildCave();

        // Re-anchor all 7 cave NPCs cleanly onto verified 64x64 Elf City coordinates
        ReanchorStaticNpc(caveRoot.transform, "CaveExpMerchant_NPC", caveMap.MerchantLocalPosition);
        ReanchorStaticNpc(caveRoot.transform, "CaveLeader_NPC", caveMap.LeaderLocalPosition);

        ReanchorCompanionPatrol(caveRoot.transform, "CaveWarrior_NPC", caveMap, new[]
        {
            new Vector2(27.5f, 27.5f),
            new Vector2(36.5f, 27.5f),
            new Vector2(36.5f, 36.5f),
            new Vector2(27.5f, 36.5f)
        });

        ReanchorPatrolNpc(caveRoot.transform, "CaveResident_GreenElf_NPC", caveMap, new[]
        {
            new Vector2(11.5f, 30.8f),
            new Vector2(19.5f, 30.8f),
            new Vector2(19.5f, 33.4f),
            new Vector2(11.5f, 33.4f)
        });
        ReanchorPatrolNpc(caveRoot.transform, "CaveResident_BatDemon_NPC", caveMap, new[]
        {
            new Vector2(28.0f, 44.5f),
            new Vector2(36.8f, 44.5f),
            new Vector2(36.8f, 46.8f),
            new Vector2(28.0f, 46.8f)
        });
        ReanchorPatrolNpc(caveRoot.transform, "CaveResident_DarkElf_NPC", caveMap, new[]
        {
            new Vector2(25.5f, 19.8f),
            new Vector2(38.5f, 19.8f),
            new Vector2(38.5f, 21.8f),
            new Vector2(25.5f, 21.8f)
        });
        ReanchorPatrolNpc(caveRoot.transform, "CaveResident_RedMage_NPC", caveMap, new[]
        {
            new Vector2(42.5f, 30.4f),
            new Vector2(49.0f, 30.4f),
            new Vector2(49.0f, 33.6f),
            new Vector2(42.5f, 33.6f)
        });

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[UpgradeFantasiaCaveElfCity] Expanded FantasiaCaveRoot into 64x64 Subterranean Elf City with Moon-Crystal Lumina Trees and re-anchored NPCs.");
    }

    private static void ReanchorStaticNpc(Transform caveRoot, string npcName, Vector2 localPos)
    {
        Transform tf = caveRoot.Find(npcName);
        if (tf == null) return;
        tf.localPosition = new Vector3(localPos.x, localPos.y, 0f);
        CaveExpMerchantNPC25D merch = tf.GetComponent<CaveExpMerchantNPC25D>();
        if (merch != null) merch.UpdateDepthSort();
        NeighborNPC25D neigh = tf.GetComponent<NeighborNPC25D>();
        if (neigh != null) neigh.UpdateDepthSort();
    }

    private static void ReanchorCompanionPatrol(Transform caveRoot, string npcName, FantasiaCaveMap25D caveMap, Vector2[] gridRoute)
    {
        Transform tf = caveRoot.Find(npcName);
        if (tf == null || gridRoute == null || gridRoute.Length == 0) return;
        Vector2 start = caveMap.GridToLocal(gridRoute[0].x, gridRoute[0].y);
        tf.localPosition = new Vector3(start.x, start.y, 0f);
        CompanionNPC25D comp = tf.GetComponent<CompanionNPC25D>();
        if (comp == null) return;
        SerializedObject cSo = new SerializedObject(comp);
        SerializedProperty wp = cSo.FindProperty("idlePatrolWaypoints");
        wp.arraySize = gridRoute.Length;
        for (int i = 0; i < gridRoute.Length; i++)
            wp.GetArrayElementAtIndex(i).vector2Value = caveMap.GridToLocal(gridRoute[i].x, gridRoute[i].y);
        cSo.ApplyModifiedPropertiesWithoutUndo();
        comp.UpdateDepthSort();
    }

    private static void ReanchorPatrolNpc(Transform caveRoot, string npcName, FantasiaCaveMap25D caveMap, Vector2[] gridRoute)
    {
        Transform tf = caveRoot.Find(npcName);
        if (tf == null || gridRoute == null || gridRoute.Length == 0) return;
        Vector2 start = caveMap.GridToLocal(gridRoute[0].x, gridRoute[0].y);
        tf.localPosition = new Vector3(start.x, start.y, 0f);
        GymPatrolNPC25D patrol = tf.GetComponent<GymPatrolNPC25D>();
        if (patrol == null) return;
        SerializedObject pSo = new SerializedObject(patrol);
        SerializedProperty wp = pSo.FindProperty("waypointsLocal");
        wp.arraySize = gridRoute.Length;
        for (int i = 0; i < gridRoute.Length; i++)
            wp.GetArrayElementAtIndex(i).vector2Value = caveMap.GridToLocal(gridRoute[i].x, gridRoute[i].y);
        pSo.ApplyModifiedPropertiesWithoutUndo();
        patrol.UpdateDepthSort();
    }

    private static void SetSprite(SerializedObject so, string propName, string assetPath, Vector2 pivot)
    {
        if (!File.Exists(assetPath)) return;
        TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (imp != null)
        {
            bool dirty = false;
            if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; dirty = true; }
            if (imp.spriteImportMode != SpriteImportMode.Single) { imp.spriteImportMode = SpriteImportMode.Single; dirty = true; }
            if (Mathf.Abs(imp.spritePixelsPerUnit - 100f) > 0.1f) { imp.spritePixelsPerUnit = 100f; dirty = true; }
            if (imp.wrapMode != TextureWrapMode.Clamp) { imp.wrapMode = TextureWrapMode.Clamp; dirty = true; }
            if (!imp.alphaIsTransparency) { imp.alphaIsTransparency = true; dirty = true; }
            if (imp.mipmapEnabled) { imp.mipmapEnabled = false; dirty = true; }
            TextureImporterSettings st = new TextureImporterSettings();
            imp.ReadTextureSettings(st);
            if (st.spriteAlignment != (int)SpriteAlignment.Custom || Vector2.Distance(st.spritePivot, pivot) > 0.005f)
            {
                st.spriteAlignment = (int)SpriteAlignment.Custom;
                st.spritePivot = pivot;
                imp.SetTextureSettings(st);
                dirty = true;
            }
            if (dirty) imp.SaveAndReimport();
        }
        Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        SerializedProperty p = so.FindProperty(propName);
        if (p != null && s != null) p.objectReferenceValue = s;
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
