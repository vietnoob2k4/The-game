using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Re-imports the 4 upgraded FantasiaJapan architecture sprites (house, bridge, pagoda shrine, blue-slate Torii gate),
/// builds the serene 52x52 Miko Shrine Sanctuary ("Đền Thờ Miko") in FantasiaMikoShrineRoot,
/// non-destructively places the sacred Miko Gate at the north-west sakura edge of FantasiaJapanRoot
/// (grid 4.5, 20.5, flipped to face SE toward the village & west lotus pool), and wires ZoneTransitionManager25D.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupMikoShrine
{
    private const string MarkerPath = "Library/SetupMikoShrine_v2.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string JapanFolder = "Assets/Sprites/FantasiaJapan";
    private const string MikoFolder = "Assets/Sprites/FantasiaMikoShrine";
    private const string JapanRootName = "FantasiaJapanRoot";
    private const string MikoRootName = "FantasiaMikoShrineRoot";
    private const string GuardianWalkPath = "Assets/Sprites/FantasiaMikoShrine/MikoGuardian_WalkSheet.png";
    private const string GuardianAtkPath = "Assets/Sprites/FantasiaMikoShrine/MikoGuardian_AttackSheet.png";

    static SetupMikoShrine()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Miko Shrine & Refresh Japan Sprites")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    private static void RunSetup(bool silent)
    {
        if (!Directory.Exists(JapanFolder) || !Directory.Exists(MikoFolder))
        {
            if (!silent) Debug.LogError($"[SetupMikoShrine] Missing folder: {JapanFolder} or {MikoFolder}");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        // 1. Re-import the 4 upgraded Japan architecture sprites (preserving GUIDs)
        Sprite toriiGate = ConfigureSingle($"{JapanFolder}/japan_torii_gate.png", new Vector2(0.5f, 0.12f));
        ConfigureSingle($"{JapanFolder}/japan_shrine.png", new Vector2(0.5f, 0.10f));
        Sprite house = ConfigureSingle($"{JapanFolder}/japan_house.png", new Vector2(0.5f, 0.14f));
        Sprite bridge = ConfigureSingle($"{JapanFolder}/japan_bridge.png", new Vector2(0.5f, 0.22f));

        // 2. Configure brand-new Miko Shrine sprites & load shared sakura environment tiles
        Sprite mikoGate = ConfigureSingle($"{MikoFolder}/miko_gate.png", new Vector2(0.5f, 0.12f));
        Sprite mikoHall = ConfigureSingle($"{MikoFolder}/miko_shrine_hall.png", new Vector2(0.5f, 0.14f));

        Sprite[] grounds =
        {
            AssetDatabase.LoadAssetAtPath<Sprite>($"{JapanFolder}/japan_ground_00.png"),
            AssetDatabase.LoadAssetAtPath<Sprite>($"{JapanFolder}/japan_ground_01.png"),
            AssetDatabase.LoadAssetAtPath<Sprite>($"{JapanFolder}/japan_ground_02.png"),
            AssetDatabase.LoadAssetAtPath<Sprite>($"{JapanFolder}/japan_ground_03.png"),
        };
        Sprite pathSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{JapanFolder}/japan_path_00.png");
        Sprite waterSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{JapanFolder}/japan_water_00.png");
        Sprite[] trees =
        {
            AssetDatabase.LoadAssetAtPath<Sprite>($"{JapanFolder}/japan_tree_00.png"),
            AssetDatabase.LoadAssetAtPath<Sprite>($"{JapanFolder}/japan_tree_01.png"),
            AssetDatabase.LoadAssetAtPath<Sprite>($"{JapanFolder}/japan_tree_02.png"),
            AssetDatabase.LoadAssetAtPath<Sprite>($"{JapanFolder}/japan_tree_03.png"),
            AssetDatabase.LoadAssetAtPath<Sprite>($"{JapanFolder}/japan_tree_04.png"),
            AssetDatabase.LoadAssetAtPath<Sprite>($"{JapanFolder}/japan_tree_05.png"),
        };
        Sprite[] decors =
        {
            AssetDatabase.LoadAssetAtPath<Sprite>($"{JapanFolder}/japan_decor_00.png"),
            AssetDatabase.LoadAssetAtPath<Sprite>($"{JapanFolder}/japan_decor_01.png"),
            AssetDatabase.LoadAssetAtPath<Sprite>($"{JapanFolder}/japan_decor_02.png"),
            AssetDatabase.LoadAssetAtPath<Sprite>($"{JapanFolder}/japan_decor_03.png"),
            AssetDatabase.LoadAssetAtPath<Sprite>($"{JapanFolder}/japan_decor_04.png"),
            AssetDatabase.LoadAssetAtPath<Sprite>($"{JapanFolder}/japan_decor_05.png"),
        };
        Sprite basin = AssetDatabase.LoadAssetAtPath<Sprite>($"{JapanFolder}/japan_basin.png");
        Sprite lantern = AssetDatabase.LoadAssetAtPath<Sprite>($"{JapanFolder}/japan_lantern.png");

        ZoneTransitionManager25D zm = Object.FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        CameraFollow25D camFollow = Object.FindAnyObjectByType<CameraFollow25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        // 3. Build serene 52x52 FantasiaMikoShrineRoot (initially inactive)
        GameObject oldMiko = FindRoot(MikoRootName);
        if (oldMiko != null) Object.DestroyImmediate(oldMiko);

        GameObject mikoRoot = new GameObject(MikoRootName);
        mikoRoot.transform.position = Vector3.zero;
        if (camFollow != null) mikoRoot.transform.rotation = camFollow.transform.rotation;
        mikoRoot.AddComponent<Billboard25D>();
        mikoRoot.AddComponent<SakuraPetalFall25D>();

        FantasiaMikoShrineMap25D mikoMap = mikoRoot.AddComponent<FantasiaMikoShrineMap25D>();
        SerializedObject mSo = new SerializedObject(mikoMap);
        mSo.FindProperty("spriteMaterial").objectReferenceValue = spriteMat;
        AssignSpriteArray(mSo.FindProperty("groundSprites"), grounds);
        mSo.FindProperty("pathSprite").objectReferenceValue = pathSprite;
        mSo.FindProperty("waterSprite").objectReferenceValue = waterSprite;
        AssignSpriteArray(mSo.FindProperty("treeSprites"), trees);
        AssignSpriteArray(mSo.FindProperty("decorSprites"), decors);
        mSo.FindProperty("mikoGateSprite").objectReferenceValue = mikoGate;
        mSo.FindProperty("mikoHallSprite").objectReferenceValue = mikoHall;
        mSo.FindProperty("toriiSprite").objectReferenceValue = toriiGate;
        mSo.FindProperty("bridgeSprite").objectReferenceValue = bridge;
        mSo.FindProperty("pavilionSprite").objectReferenceValue = house;
        mSo.FindProperty("basinSprite").objectReferenceValue = basin;
        mSo.FindProperty("lanternSprite").objectReferenceValue = lantern;
        mSo.ApplyModifiedPropertiesWithoutUndo();
        mikoMap.BuildShrine();

        // 3b. Place Miko Shrine Guardian ("Hộ Vệ Đền Miko") standing guard at the sanctuary stairs (recruitable companion!)
        Sprite[][] gWalk = SliceCharacterSheet(GuardianWalkPath, "MikoGuardianW", 5f);
        Sprite[][] gAtk = SliceCharacterSheet(GuardianAtkPath, "MikoGuardianA", 5f);
        if (gWalk != null && gWalk[0][0] != null)
        {
            PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
            PlayerInventoryStatus25D inv = Object.FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
            GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);

            GameObject gGo = new GameObject("MikoGuardian_NPC");
            gGo.transform.SetParent(mikoRoot.transform, false);
            Vector2 guardLocal = mikoMap.GridToLocal(26.0f, 18.0f);
            gGo.transform.localPosition = new Vector3(guardLocal.x, guardLocal.y, 0f);
            gGo.transform.localRotation = Quaternion.identity;
            gGo.transform.localScale = Vector3.one * 0.46f;

            SpriteRenderer gSr = gGo.AddComponent<SpriteRenderer>();
            gSr.sprite = gWalk[1][0] != null ? gWalk[1][0] : gWalk[0][0]; // Face SW down the stairs toward visitor
            if (spriteMat != null) gSr.sharedMaterial = spriteMat;

            CompanionNPC25D comp = gGo.AddComponent<CompanionNPC25D>();
            SerializedObject cSo = new SerializedObject(comp);
            cSo.FindProperty("spriteRenderer").objectReferenceValue = gSr;
            if (player != null) cSo.FindProperty("playerTransform").objectReferenceValue = player.transform;
            if (inv != null) cSo.FindProperty("inventory").objectReferenceValue = inv;
            if (hud != null) cSo.FindProperty("hud").objectReferenceValue = hud;

            cSo.FindProperty("npcName").stringValue = "Hộ Vệ Đền Miko";
            cSo.FindProperty("promptLabel").stringValue = "[E] Hộ Vệ Đền Miko";
            cSo.FindProperty("followDistance").floatValue = 0.90f;
            cSo.FindProperty("moveSpeed").floatValue = 2.20f;
            cSo.FindProperty("walkFps").floatValue = 9f;
            cSo.FindProperty("attackFps").floatValue = 13f;
            cSo.FindProperty("attackDamage").intValue = 28;
            cSo.FindProperty("combatSearchRadius").floatValue = 4.6f;
            cSo.FindProperty("attackRange").floatValue = 1.15f;
            cSo.FindProperty("attackCooldown").floatValue = 1.00f;
            cSo.FindProperty("interactRadius").floatValue = 1.25f;
            cSo.FindProperty("fightBeforeRecruit").boolValue = false;
            cSo.FindProperty("requireDuelToRecruit").boolValue = false;
            cSo.FindProperty("recruitMessage").stringValue = "Đã rõ! Nếu ngươi muốn bảo vệ chốn này và tiến xa hơn, chùy sắt của ta sẽ đi cùng ngươi!";

            AssignStringArray(cSo.FindProperty("dialogueLines"), new[]
            {
                "Hộ Vệ Đền Miko: Ta canh giữ bậc thềm chính điện Ngôi Đền Miko này suốt ngày đêm.",
                "Hộ Vệ Đền Miko: Dưới tán hoa anh đào yên bình vậy thôi, nhưng thế giới ngoài kia đầy rẫy quái vật.",
                "Hộ Vệ Đền Miko: Nếu cần một người đủ sức quét sạch kẻ địch phía trước, hãy mời ta đồng hành cùng ngươi!"
            });

            AssignSpriteArray(cSo.FindProperty("walkSE"), gWalk[0]);
            AssignSpriteArray(cSo.FindProperty("walkSW"), gWalk[1]);
            AssignSpriteArray(cSo.FindProperty("walkNE"), gWalk[2]);
            AssignSpriteArray(cSo.FindProperty("walkNW"), gWalk[3]);
            if (gAtk != null && gAtk[0][0] != null)
            {
                AssignSpriteArray(cSo.FindProperty("attackSE"), gAtk[0]);
                AssignSpriteArray(cSo.FindProperty("attackSW"), gAtk[1]);
                AssignSpriteArray(cSo.FindProperty("attackNE"), gAtk[2]);
                AssignSpriteArray(cSo.FindProperty("attackNW"), gAtk[3]);
            }
            cSo.ApplyModifiedPropertiesWithoutUndo();
        }

        mikoRoot.SetActive(false);

        // 4. Non-destructively place the sacred Miko Gate on the NW sakura edge of FantasiaJapanRoot (grid 4.5, 20.5)
        GameObject japanRoot = FindRoot(JapanRootName);
        if (japanRoot != null && mikoGate != null)
        {
            FantasiaJapanMap25D japanMap = japanRoot.GetComponent<FantasiaJapanMap25D>();
            Transform propsTf = japanRoot.transform.Find("GeneratedJapan/StructuresAndFlora");
            Transform terrainTf = japanRoot.transform.Find("GeneratedJapan/Terrain");
            if (japanMap != null && propsTf != null)
            {
                Vector2 gateLocal = japanMap.GridToLocal(4.5f, 20.5f);

                // Clear sakura trees blocking the Miko Shrine Gate & walkway
                List<GameObject> toClear = new List<GameObject>();
                for (int i = 0; i < propsTf.childCount; i++)
                {
                    Transform ch = propsTf.GetChild(i);
                    string cn = ch.name;
                    if (cn == "Japan_To_Miko_Gate" || cn.StartsWith("Japan_Miko_Lantern_") ||
                        cn == "Japan_To_Ninja_Gate" || cn.StartsWith("Japan_Ninja_Lantern_"))
                        continue;
                    Vector2 cp = new Vector2(ch.localPosition.x, ch.localPosition.y);
                    if (Vector2.Distance(cp, gateLocal) <= 2.40f)
                        toClear.Add(ch.gameObject);
                }
                foreach (GameObject g in toClear) Object.DestroyImmediate(g);

                Transform oldGate = propsTf.Find("Japan_To_Miko_Gate");
                if (oldGate != null) Object.DestroyImmediate(oldGate.gameObject);

                GameObject gObj = new GameObject("Japan_To_Miko_Gate");
                gObj.transform.SetParent(propsTf, false);
                gObj.transform.localPosition = new Vector3(gateLocal.x, gateLocal.y, 0f);
                gObj.transform.localScale = Vector3.one * 1.08f;
                SpriteRenderer sr = gObj.AddComponent<SpriteRenderer>();
                sr.sprite = mikoGate;
                sr.flipX = true; // miko_gate.png natively faces SW; flip to face SE toward west lotus pool & village!
                if (spriteMat != null) sr.sharedMaterial = spriteMat;
                sr.sortingOrder = -Mathf.RoundToInt(gateLocal.y * 100f);

                if (lantern != null)
                {
                    PlaceHelperProp(propsTf, "Japan_Miko_Lantern_L", lantern, gateLocal + new Vector2(-1.42f, -0.58f), 0.62f, spriteMat);
                    PlaceHelperProp(propsTf, "Japan_Miko_Lantern_R", lantern, gateLocal + new Vector2(1.42f, -0.58f), 0.62f, spriteMat);
                }

                // Repaint stone approach tiles connecting NW clearing toward the Miko gate
                if (terrainTf != null && pathSprite != null)
                {
                    for (int gx = 4; gx <= 11; gx++)
                    {
                        for (int gy = 19; gy <= 22; gy++)
                        {
                            Transform tileTf = terrainTf.Find($"JT_{gx}_{gy}");
                            if (tileTf != null && tileTf.TryGetComponent(out SpriteRenderer tSr))
                                tSr.sprite = pathSprite;
                        }
                    }
                }
            }
        }

        // 5. Wire ZoneTransitionManager25D
        if (zm != null)
        {
            SerializedObject zmSo = new SerializedObject(zm);
            zmSo.FindProperty("fantasiaMikoShrineRoot").objectReferenceValue = mikoRoot;
            zmSo.FindProperty("fantasiaMikoShrineMap").objectReferenceValue = mikoMap;
            zmSo.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[SetupMikoShrine] Refreshed 4 Japan architecture sprites, built 52x52 Miko Shrine ('Đền Thờ Miko'), and added NW gate in FantasiaJapanRoot.");
    }

    private static void PlaceHelperProp(Transform parent, string name, Sprite s, Vector2 pos, float sc, Material mat)
    {
        Transform old = parent.Find(name);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        go.transform.localScale = Vector3.one * sc;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        if (mat != null) sr.sharedMaterial = mat;
        sr.sortingOrder = -Mathf.RoundToInt(pos.y * 100f);
    }

    private static Sprite ConfigureSingle(string assetPath, Vector2 pivot)
    {
        if (!File.Exists(assetPath)) return null;
        TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (imp != null)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 100f;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.filterMode = FilterMode.Bilinear;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            TextureImporterSettings st = new TextureImporterSettings();
            imp.ReadTextureSettings(st);
            st.spriteAlignment = (int)SpriteAlignment.Custom;
            st.spritePivot = pivot;
            imp.SetTextureSettings(st);
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private static Sprite[][] SliceCharacterSheet(string assetPath, string prefix, float padPx)
    {
        if (!File.Exists(assetPath)) return null;
        TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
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
        float pivotY = padPx / 189f;
        string[] dirNames = { "SE", "SW", "NE", "NW" };

        List<SpriteRect> rects = new List<SpriteRect>(32);
        for (int r = 0; r < 4; r++)
        {
            for (int f = 0; f < 8; f++)
            {
                rects.Add(new SpriteRect
                {
                    name = $"{prefix}_{dirNames[r]}_{f}",
                    rect = new Rect(f * cellW, rowRectY[r], cellW, cellH),
                    alignment = SpriteAlignment.Custom,
                    pivot = new Vector2(0.5f, pivotY)
                });
            }
        }
        provider.SetSpriteRects(rects.ToArray());
        provider.Apply();
        imp.SaveAndReimport();

        Dictionary<string, Sprite> byName = AssetDatabase.LoadAllAssetsAtPath(assetPath)
            .OfType<Sprite>()
            .ToDictionary(s => s.name, s => s);

        Sprite[][] result = new Sprite[4][];
        for (int r = 0; r < 4; r++)
        {
            result[r] = new Sprite[8];
            for (int f = 0; f < 8; f++)
                byName.TryGetValue($"{prefix}_{dirNames[r]}_{f}", out result[r][f]);
        }
        return result;
    }

    private static void AssignStringArray(SerializedProperty prop, string[] lines)
    {
        prop.arraySize = lines.Length;
        for (int i = 0; i < lines.Length; i++)
            prop.GetArrayElementAtIndex(i).stringValue = lines[i];
    }

    private static void AssignSpriteArray(SerializedProperty prop, Sprite[] sprites)
    {
        prop.arraySize = sprites.Length;
        for (int i = 0; i < sprites.Length; i++)
            prop.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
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
