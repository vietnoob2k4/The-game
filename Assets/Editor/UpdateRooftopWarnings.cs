using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Non-destructively updates dialogueLines on both white-haired rooftop NPCs
/// (Yuna_NPC and RooftopFoxGirl_NPC) so they warn the player to stay cautious
/// when accepting the invitation to go to Fantasia.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class UpdateRooftopWarnings
{
    private const string MarkerPath = "Library/UpdateRooftopWarnings_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string RooftopRootName = "RooftopRoot";

    static UpdateRooftopWarnings()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            ApplyWarnings(silent: true);
        };
    }

    [MenuItem("Tools/Update Rooftop Fantasia Warnings")]
    public static void MenuApplyWarnings() => ApplyWarnings(silent: false);

    private static void ApplyWarnings(bool silent)
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        GameObject rooftopRoot = null;
        foreach (GameObject root in activeScene.GetRootGameObjects())
        {
            if (root.name == RooftopRootName) { rooftopRoot = root; break; }
        }
        if (rooftopRoot == null)
        {
            if (!silent) Debug.LogError($"[UpdateRooftopWarnings] Missing {RooftopRootName} in scene.");
            return;
        }

        int updated = 0;
        updated += SetNpcDialogue(rooftopRoot.transform.Find("Yuna_NPC"), new[]
        {
            "Yuna: Này, nghe mình dặn chút nhé... Nếu có ai rủ cậu đến Fantasia thì nhớ thật cảnh giác!",
            "Yuna: Bên đó không yên bình như lời kể đâu — rừng rậm có sói hoang, quái vật, thậm chí cả Vua Sói và hang động nguy hiểm.",
            "Yuna: Nếu cậu vẫn nhận lời đến Fantasia, hãy chuẩn bị vũ khí, lương thực và tìm đồng đội đáng tin cậy trước đã."
        });

        updated += SetNpcDialogue(rooftopRoot.transform.Find("RooftopFoxGirl_NPC"), new[]
        {
            "Cô gái tai cáo: Ừ, mình cũng đồng ý với Yuna đấy. Trước khi nhận lời đến Fantasia, cậu phải thật sự cảnh giác!",
            "Cô gái tai cáo: Không phải lời mời nào ở trước cổng chung cư cũng vô tư đâu... Đừng bao giờ mất cảnh giác khi đặt chân sang thế giới bên kia.",
            "Cô gái tai cáo: Nhớ chuẩn bị vũ khí, theo dõi thanh máu của mình và luôn cẩn thận nhé!"
        });

        if (updated == 0)
        {
            if (!silent) Debug.LogWarning("[UpdateRooftopWarnings] No rooftop NPCs found yet.");
            return;
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        // Only write the marker once both NPCs are present and updated
        if (updated >= 2)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
            File.WriteAllText(MarkerPath, "ok");
        }

        Debug.Log($"[UpdateRooftopWarnings] Updated Fantasia warning dialogue on {updated} rooftop NPC(s).");
    }

    private static int SetNpcDialogue(Transform npcTf, string[] newLines)
    {
        if (npcTf == null) return 0;
        NeighborNPC25D npc = npcTf.GetComponent<NeighborNPC25D>();
        if (npc == null) return 0;

        SerializedObject so = new SerializedObject(npc);
        SerializedProperty lines = so.FindProperty("dialogueLines");
        lines.arraySize = newLines.Length;
        for (int i = 0; i < newLines.Length; i++)
        {
            lines.GetArrayElementAtIndex(i).stringValue = newLines[i];
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        return 1;
    }
}
