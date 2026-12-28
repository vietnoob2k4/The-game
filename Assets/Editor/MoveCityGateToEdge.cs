using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Non-destructively moves Field_To_City_Gate to the outer eastern map edge (93.5, 52.5)
/// where the golden wheat field dirt road meets the border trees, clears blocking border
/// trees/props in that gateway opening, and extends the dirt path tiles right through to the gate.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class MoveCityGateToEdge
{
    private const string MarkerPath = "Library/MoveCityGateToEdge_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";

    static MoveCityGateToEdge()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunMove(silent: true);
        };
    }

    [MenuItem("Tools/Move City Gate To Field Edge")]
    public static void MenuRunMove() => RunMove(silent: false);

    private static void RunMove(bool silent)
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        FantasiaForestMap25D forestMap = Object.FindAnyObjectByType<FantasiaForestMap25D>(FindObjectsInactive.Include);
        if (forestMap == null)
        {
            if (!silent) Debug.LogWarning("[MoveCityGateToEdge] Missing FantasiaForestMap25D.");
            return;
        }

        Transform propsParent = forestMap.transform.Find("GeneratedForest/PropsAndTrees");
        Transform terrainParent = forestMap.transform.Find("GeneratedForest/Terrain");
        if (propsParent == null)
        {
            if (!silent) Debug.LogWarning("[MoveCityGateToEdge] Missing GeneratedForest/PropsAndTrees.");
            return;
        }

        // 1. Clear border trees / rocks / bushes blocking the eastern gateway road (gx: 90..95, gy: 49..56)
        int removed = 0;
        for (int i = propsParent.childCount - 1; i >= 0; i--)
        {
            Transform child = propsParent.GetChild(i);
            string n = child.name;
            if (!n.StartsWith("Tree_") && !n.StartsWith("Prop_") && !n.StartsWith("Decor_") && !n.StartsWith("Reed_"))
            {
                continue;
            }
            string[] parts = n.Split('_');
            if (parts.Length >= 3 && int.TryParse(parts[1], out int gx) && int.TryParse(parts[2], out int gy))
            {
                if (gx >= 90 && gx <= 95 && gy >= 49 && gy <= 56)
                {
                    Object.DestroyImmediate(child.gameObject);
                    removed++;
                }
            }
        }

        // 2. Extend dirt road tiles cleanly right up to the outer eastern map edge (gx: 91..95, gy: 52..53)
        if (terrainParent != null)
        {
            Sprite dirtTile = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaForest/ground_03.png");
            if (dirtTile != null)
            {
                for (int gx = 91; gx <= 95; gx++)
                {
                    for (int gy = 52; gy <= 53; gy++)
                    {
                        Transform tileTf = terrainParent.Find($"T_{gx}_{gy}");
                        if (tileTf != null)
                        {
                            SpriteRenderer tSr = tileTf.GetComponent<SpriteRenderer>();
                            if (tSr != null) tSr.sprite = dirtTile;
                        }
                    }
                }
            }
        }

        // 3. Move or create Field_To_City_Gate right at the outer eastern rim of the map
        Sprite gateSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/FantasiaCity/city_gate_00.png");
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");
        GameObject nb = GameObject.Find("Neighbor_NPC");
        if (nb != null)
        {
            SpriteRenderer nbSr = nb.GetComponent<SpriteRenderer>();
            if (nbSr != null && nbSr.sharedMaterial != null) spriteMat = nbSr.sharedMaterial;
        }

        Transform gateTf = propsParent.Find("Field_To_City_Gate");
        GameObject gateObj;
        if (gateTf != null)
        {
            gateObj = gateTf.gameObject;
        }
        else
        {
            gateObj = new GameObject("Field_To_City_Gate");
            gateObj.transform.SetParent(propsParent, false);
        }

        Vector2 gatePos = forestMap.CityGateLocalPosition;
        gateObj.transform.localPosition = new Vector3(gatePos.x, gatePos.y, 0f);
        gateObj.transform.localScale = Vector3.one * 1.05f;
        SpriteRenderer gSr = gateObj.GetComponent<SpriteRenderer>();
        if (gSr == null) gSr = gateObj.AddComponent<SpriteRenderer>();
        if (gateSprite != null) gSr.sprite = gateSprite;
        if (gSr.sharedMaterial == null && spriteMat != null) gSr.sharedMaterial = spriteMat;
        gSr.flipX = true; // Align wall parallel to the outer east edge (SW-NE) so road passes straight through arch
        gSr.sortingOrder = -Mathf.RoundToInt(gatePos.y * 100f);

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log($"[MoveCityGateToEdge] Moved Field_To_City_Gate to outer east edge (93.5, 52.5), cleared {removed} blocking border props, and extended dirt road tiles.");
    }
}
