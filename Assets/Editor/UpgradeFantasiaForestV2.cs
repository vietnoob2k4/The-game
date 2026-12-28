using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Non-destructive upgrade for FantasiaForestRoot:
/// 1. Expands FantasiaForestMap25D to 96x72 with a MASSIVE standalone-sized (36x34)
///    SE Golden Wheat Field Kingdom (2 spinning windmills, ~68 interactive swaying wheat plots)
///    and a cleared SW Goblin Camp corner (matching user's screenshot).
/// 2. Shifts all existing NPCs/guards/villagers/Boudica/wolves/cave anchor seamlessly by exact grid delta
///    so nothing moves off its village tile, cottage yard, or clearing!
/// 3. Moves Goblin_1..5 + GoblinKing_Boss + GoblinSlayer_NPC to the SW corner (+ adds Goblin_6..7),
///    sets normal mobs (Goblin & Wolf) to continuous fast respawn (3.5-5.5s),
///    and sets bosses (GoblinKing & WolfKing) to 3-5 minute respawn (180-300s).
/// 4. Re-anchors Farmer_NPC & Minotaur_NPC cleanly in the huge SE wheat field.
/// Preserves FantasiaHouseRoot (pixel cottage!), FantasiaCaveRoot, and all city maps untouched!
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class UpgradeFantasiaForestV2
{
    private const string MarkerPath = "Library/UpgradeFantasiaForestV2.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const float OldWidth = 78f;
    private const float OldHeight = 54f;
    private const float NewWidth = 96f;
    private const float NewHeight = 72f;
    private const float StepX = 0.94f;
    private const float StepY = 0.47f;

    static UpgradeFantasiaForestV2()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunUpgrade(silent: true);
        };
    }

    [MenuItem("Tools/Upgrade Fantasia Forest V2 (SW Goblins & Huge Wheat Field)")]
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

        GameObject forestRoot = FindByNameInScene("FantasiaForestRoot");
        if (forestRoot == null)
        {
            if (!silent) Debug.LogError("[UpgradeFantasiaForestV2] FantasiaForestRoot not found.");
            return;
        }

        FantasiaForestMap25D forestMap = forestRoot.GetComponent<FantasiaForestMap25D>();
        if (forestMap == null)
        {
            if (!silent) Debug.LogError("[UpgradeFantasiaForestV2] FantasiaForestMap25D component missing.");
            return;
        }

        // Compute exact world-local shift from (78x54) -> (96x72) so existing village/cottage/wolves keep same grid tile!
        SerializedObject mapSo = new SerializedObject(forestMap);
        int curW = mapSo.FindProperty("mapWidth").intValue;
        int curH = mapSo.FindProperty("mapHeight").intValue;
        Vector2 deltaShift = Vector2.zero;
        if (curW != (int)NewWidth || curH != (int)NewHeight)
        {
            float dcx = (curW - NewWidth) * 0.5f;
            float dcy = (curH - NewHeight) * 0.5f;
            deltaShift = new Vector2((dcx - dcy) * (StepX * 0.5f), -(dcx + dcy) * (StepY * 0.5f));
        }

        mapSo.FindProperty("mapWidth").intValue = (int)NewWidth;
        mapSo.FindProperty("mapHeight").intValue = (int)NewHeight;
        mapSo.FindProperty("fieldCenterGrid").vector2IntValue = new Vector2Int(74, 52);
        mapSo.FindProperty("goblinCampGrid").vector2IntValue = new Vector2Int(8, 63);
        mapSo.ApplyModifiedPropertiesWithoutUndo();

        // Rebuild terrain, village, massive SE wheat field (with interactive WheatSway25D), SW Goblin Camp, and Cave entrance
        forestMap.BuildForest();

        // Shift every existing child actor (except GeneratedForest) by deltaShift so they stay pinned to the exact same grid tile!
        if (deltaShift.sqrMagnitude > 0.0001f)
        {
            foreach (Transform child in forestRoot.transform)
            {
                if (child.name == "GeneratedForest") continue;
                child.localPosition += new Vector3(deltaShift.x, deltaShift.y, 0f);
                // Shift patrol waypoints on GymPatrolNPC25D guards/villagers if present
                GymPatrolNPC25D patrol = child.GetComponent<GymPatrolNPC25D>();
                if (patrol != null)
                {
                    SerializedObject pSo = new SerializedObject(patrol);
                    SerializedProperty arr = pSo.FindProperty("waypointsLocal");
                    if (arr != null)
                    {
                        for (int i = 0; i < arr.arraySize; i++)
                        {
                            arr.GetArrayElementAtIndex(i).vector2Value += deltaShift;
                        }
                        pSo.ApplyModifiedPropertiesWithoutUndo();
                    }
                    patrol.UpdateDepthSort();
                }
            }
        }

        // Move SW Goblin Corner camp: GoblinKing_Boss + Goblin_1..5 (+ spawn Goblin_6..7) + GoblinSlayer_NPC!
        Transform kingTf = forestRoot.transform.Find("GoblinKing_Boss");
        if (kingTf != null)
        {
            Vector2 kp = forestMap.GridToLocal(5f, 65f);
            kingTf.localPosition = new Vector3(kp.x, kp.y, 0f);
            SetEnemyRespawn(kingTf, 180f, 300f, isBoss: true);
        }

        Transform gsTf = forestRoot.transform.Find("GoblinSlayer_NPC");
        if (gsTf != null)
        {
            Vector2 gsp = forestMap.GridToLocal(10f, 62f);
            gsTf.localPosition = new Vector3(gsp.x, gsp.y, 0f);
            CompanionNPC25D c = gsTf.GetComponent<CompanionNPC25D>();
            if (c != null) c.UpdateDepthSort();
        }

        Vector2[] gobSpots =
        {
            new Vector2(9f, 64f),
            new Vector2(11f, 61f),
            new Vector2(8f, 59f),
            new Vector2(12f, 65f),
            new Vector2(14f, 62f),
            new Vector2(6f, 61f),
            new Vector2(13f, 59f),
        };
        Transform gobTemplate = forestRoot.transform.Find("Goblin_1");
        for (int i = 0; i < gobSpots.Length; i++)
        {
            string gn = $"Goblin_{i + 1}";
            Transform gTf = forestRoot.transform.Find(gn);
            if (gTf == null && gobTemplate != null)
            {
                GameObject clone = Object.Instantiate(gobTemplate.gameObject, forestRoot.transform);
                clone.name = gn;
                gTf = clone.transform;
            }
            if (gTf != null)
            {
                Vector2 gp = forestMap.GridToLocal(gobSpots[i].x, gobSpots[i].y);
                gTf.localPosition = new Vector3(gp.x, gp.y, 0f);
                SetEnemyRespawn(gTf, 3.5f, 5.5f, isBoss: false);
            }
        }

        // Retune WolfKing_Boss (3-5 min) & Wolf_1..6 (continuous 3.5-5.5s respawn)
        // AND relocate ALL wolves to the deep NE Wolf Forest far from Spawn (20,22), Cottage (24,18), Village (45,34) & Cave (70,9)!
        Transform wolfKingTf = forestRoot.transform.Find("WolfKing_Boss");
        if (wolfKingTf != null)
        {
            Vector2 wkp = forestMap.GridToLocal(50f, 7f);
            wolfKingTf.localPosition = new Vector3(wkp.x, wkp.y, 0f);
            SetEnemyRespawn(wolfKingTf, 180f, 300f, isBoss: true, aggroRadius: 3.6f, patrolRadius: 1.2f);
        }
        Vector2[] wolfSpots =
        {
            new Vector2(38f, 12f),
            new Vector2(42f, 15f),
            new Vector2(48f, 11f),
            new Vector2(52f, 16f),
            new Vector2(44f, 19f),
            new Vector2(55f, 11f),
        };
        for (int i = 0; i < wolfSpots.Length; i++)
        {
            Transform wTf = forestRoot.transform.Find($"Wolf_{i + 1}");
            if (wTf != null)
            {
                Vector2 wp = forestMap.GridToLocal(wolfSpots[i].x, wolfSpots[i].y);
                wTf.localPosition = new Vector3(wp.x, wp.y, 0f);
                SetEnemyRespawn(wTf, 3.5f, 5.5f, isBoss: false, aggroRadius: 2.8f, patrolRadius: 1.5f);
            }
        }
        for (int i = wolfSpots.Length + 1; i <= 10; i++)
        {
            Transform wTf = forestRoot.transform.Find($"Wolf_{i}");
            if (wTf != null) SetEnemyRespawn(wTf, 3.5f, 5.5f, isBoss: false, aggroRadius: 2.8f, patrolRadius: 1.5f);
        }

        // Re-anchor Farmer_NPC (field grand entrance) & Minotaur_NPC (eastern sunlit edge of huge wheat plain!)
        Transform farmerTf = forestRoot.transform.Find("Farmer_NPC");
        if (farmerTf != null)
        {
            Vector2 fp = forestMap.FieldEntranceLocalPosition;
            farmerTf.localPosition = new Vector3(fp.x, fp.y, 0f);
            FarmerNPC25D f = farmerTf.GetComponent<FarmerNPC25D>();
            if (f != null) f.UpdateDepthSort();
        }
        Transform minoTf = forestRoot.transform.Find("Minotaur_NPC");
        if (minoTf != null)
        {
            Vector2 mp = forestMap.FieldEastEdgeLocalPosition;
            minoTf.localPosition = new Vector3(mp.x, mp.y, 0f);
            CompanionNPC25D m = minoTf.GetComponent<CompanionNPC25D>();
            if (m != null) m.UpdateDepthSort();
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);
        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[UpgradeFantasiaForestV2] Expanded Fantasia to 96x72 (huge 36x34 SE wheat field w/ interactive sway), moved Goblin camp & GoblinKing to SW corner (normal mobs 3.5-5.5s respawn, bosses 180-300s).");
    }

    private static void SetEnemyRespawn(Transform t, float minSec, float maxSec, bool isBoss, float aggroRadius = -1f, float patrolRadius = -1f)
    {
        WolfEnemy25D e = t.GetComponent<WolfEnemy25D>();
        if (e == null) return;
        SerializedObject so = new SerializedObject(e);
        so.FindProperty("respawnSeconds").floatValue = minSec;
        so.FindProperty("respawnMaxSeconds").floatValue = maxSec;
        so.FindProperty("isBoss").boolValue = isBoss;
        if (aggroRadius > 0f) so.FindProperty("aggroRadius").floatValue = aggroRadius;
        if (patrolRadius > 0f) so.FindProperty("patrolRadius").floatValue = patrolRadius;
        so.ApplyModifiedPropertiesWithoutUndo();
        e.UpdateDepthSort();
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
