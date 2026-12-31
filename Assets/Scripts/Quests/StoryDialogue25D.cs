using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Data-driven "story mode" dialogue.
/// Drop any .json file into Assets/Resources/StoryDialogues/ (a StoryDialoguePack { "entries": [ ... ] })
/// and every NPC that opens the NPCDrawer25D will automatically play the matching scripted conversation
/// while the quest conditions are met - no C# edits per NPC required.
///
/// Entry selection (highest priority wins):
///   npc            alias pattern ("hyori" / "tai cáo|fox"), matched like quest targets (object name OR display name)
///   questId        optional - quest that the conditions below refer to
///   questStatus    Active (default) | Completed | Locked | Any
///   objectivesDone / objectivesNotDone   objective ids of questId
///   flagsAll / flagsNone                 story flags
///   requireItems                         inventory item ids that must be present
///   once           true = plays only once (tracked by the story flag SD_&lt;id&gt;), false = repeats every time
///
/// Special speakers inside a line: "" = the NPC that owns the drawer, "player" = the protagonist ("Tôi"),
/// "narrator" = scene narration (no nameplate), anything else = custom nameplate (cameo).
/// Effects (flags, items taken/given, rewards, toast) are applied when the LAST line is shown.
/// </summary>
[Serializable]
public class StoryDialoguePack
{
    public StoryDialogueEntry[] entries;
}

[Serializable]
public class StoryDialogueLine
{
    public string speaker = "";
    public string text = "";
    public string setFlag = "";       // Optional story flag set silently as soon as this line appears
    public string portraitNpc = "";   // Optional GameObject name for custom bust portrait (or "none")
}

[Serializable]
public class StoryDialogueEntry
{
    public string id;
    public string npc = "";
    public int priority = 0;
    public bool once = true;

    public string questId = "";
    public string questStatus = "Active";
    public string[] objectivesDone;
    public string[] objectivesNotDone;
    public string[] flagsAll;
    public string[] flagsNone;
    public string[] requireItems;

    public StoryDialogueLine[] lines;

    public string[] setFlagsOnFinish;
    public string[] takeItemIds;
    public QuestRewardDef giveRewards;
    public string toastOnFinish = "";
}

public static class StoryDialogue25D
{
    public const string ResourceFolder = "StoryDialogues";
    public const string ResourceFolderEn = "StoryDialoguesEn";
    public const string SeenFlagPrefix = "SD_";

    private static List<StoryDialogueEntry> _entries;
    private static Dictionary<string, StoryDialogueEntry> _enById;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _entries = null;
        _enById = null;
    }

    public static void Reload()
    {
        _entries = null;
        _enById = null;
    }

    private static void EnsureLoaded()
    {
        if (_entries != null) return;
        _entries = new List<StoryDialogueEntry>();
        TextAsset[] assets = Resources.LoadAll<TextAsset>(ResourceFolder);
        if (assets != null)
        {
            for (int i = 0; i < assets.Length; i++)
            {
                TextAsset ta = assets[i];
                if (ta == null || string.IsNullOrWhiteSpace(ta.text)) continue;
                try
                {
                    StoryDialoguePack pack = JsonUtility.FromJson<StoryDialoguePack>(ta.text.Trim());
                    if (pack == null || pack.entries == null) continue;
                    for (int j = 0; j < pack.entries.Length; j++)
                    {
                        StoryDialogueEntry e = pack.entries[j];
                        if (e == null || string.IsNullOrEmpty(e.id) || string.IsNullOrEmpty(e.npc)) continue;
                        if (e.lines == null || e.lines.Length == 0) continue;
                        _entries.Add(e);
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[StoryDialogue25D] Lỗi parse JSON thoại '{ta.name}': {ex.Message}");
                }
            }
        }

        _enById = new Dictionary<string, StoryDialogueEntry>(StringComparer.Ordinal);
        TextAsset[] enAssets = Resources.LoadAll<TextAsset>(ResourceFolderEn);
        if (enAssets != null)
        {
            for (int i = 0; i < enAssets.Length; i++)
            {
                TextAsset ta = enAssets[i];
                if (ta == null || string.IsNullOrWhiteSpace(ta.text)) continue;
                try
                {
                    StoryDialoguePack pack = JsonUtility.FromJson<StoryDialoguePack>(ta.text.Trim());
                    if (pack == null || pack.entries == null) continue;
                    for (int j = 0; j < pack.entries.Length; j++)
                    {
                        StoryDialogueEntry e = pack.entries[j];
                        if (e != null && !string.IsNullOrEmpty(e.id))
                            _enById[e.id] = e;
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[StoryDialogue25D] Error parsing EN dialogue '{ta.name}': {ex.Message}");
                }
            }
        }
    }

    public static void GetLocalizedLine(StoryDialogueEntry entry, int index, out string speaker, out string text)
    {
        StoryDialogueLine baseLine = entry.lines[index];
        speaker = baseLine.speaker ?? "";
        text = baseLine.text ?? "";
        if (!GameLocalization25D.IsEnglish) return;
        EnsureLoaded();
        if (_enById != null && _enById.TryGetValue(entry.id, out StoryDialogueEntry enEntry) &&
            enEntry.lines != null && index >= 0 && index < enEntry.lines.Length)
        {
            StoryDialogueLine enLine = enEntry.lines[index];
            if (enLine != null)
            {
                if (!string.IsNullOrEmpty(enLine.text)) text = enLine.text;
                if (enLine.speaker != null) speaker = enLine.speaker;
            }
        }
    }

    public static string GetLocalizedToast(StoryDialogueEntry entry)
    {
        if (entry == null) return "";
        if (!GameLocalization25D.IsEnglish) return entry.toastOnFinish ?? "";
        EnsureLoaded();
        if (_enById != null && _enById.TryGetValue(entry.id, out StoryDialogueEntry enEntry) &&
            !string.IsNullOrEmpty(enEntry.toastOnFinish))
        {
            return enEntry.toastOnFinish;
        }
        return entry.toastOnFinish ?? "";
    }

    public static string TranslateSpeakerName(string raw)
    {
        if (!GameLocalization25D.IsEnglish || string.IsNullOrEmpty(raw)) return raw ?? "";
        switch (raw)
        {
            case "Cô gái áo đỏ": return "Girl in Red";
            case "Cô gái đội mũ": return "Girl in the Hat";
            case "Cô gái tai cáo": return "Fox-Eared Girl";
            case "Cô gái cầm kiếm": return "Girl with a Sword";
            case "Trưởng làng": return "Village Chief";
            case "Thợ rèn": return "Blacksmith";
            case "Chủ tiệm tạp hoá": return "Shopkeeper";
            case "Nữ sinh đi học": return "Schoolgirl";
            case "Đội trưởng Lính gác": return "Guard Captain";
            case "Lính gác": return "Guard";
            case "Giọng phụ nữ": return "Female Voice";
            case "Giọng bạn (ghi âm)": return "Your Voice (Recording)";
            case "Giọng con gái (ghi âm)": return "Girl's Voice (Recording)";
            case "Giọng lạ (trong thang máy)": return "Strange Voice (Elevator)";
            case "Tôi": return "Me";
            default: return raw;
        }
    }

    /// <summary>Returns a story dialogue entry by exact ID (used for standalone auto-cutscenes).</summary>
    public static StoryDialogueEntry FindById(string entryId)
    {
        if (string.IsNullOrEmpty(entryId)) return null;
        EnsureLoaded();
        for (int i = 0; i < _entries.Count; i++)
        {
            if (_entries[i].id == entryId) return _entries[i];
        }
        return null;
    }

    /// <summary>
    /// Hides true names until revealed by Chapter 1 dialogue in Story mode
    /// ("Cô gái áo đỏ" -> "Yuna", "Cô gái đội mũ" -> "Perona").
    /// </summary>
    public static string ResolveNpcDisplayName(UnityEngine.Object owner, string fallbackName)
    {
        if (GameSaveSystem25D.IsExplorationMode) return fallbackName ?? "";
        StoryQuestManager25D sqm = StoryQuestManager25D.Instance;
        if (sqm == null || owner == null) return fallbackName ?? "";

        string ownerName = owner.name;
        if (ownerName == "Yuna_NPC" && !sqm.HasStoryFlag("CH1_YUNA_NAME_KNOWN") && !sqm.HasStoryFlag("CH1_COMPLETED"))
            return GameLocalization25D.T("Cô gái áo đỏ", "Girl in Red");
        if (ownerName == "StreetGirl_NPC" && !sqm.HasStoryFlag("CH1_PERONA_NAME_KNOWN") && !sqm.HasStoryFlag("CH1_COMPLETED"))
            return GameLocalization25D.T("Cô gái đội mũ", "Girl in the Hat");
        if (ownerName == "Boudica_NPC" && !sqm.HasStoryFlag("CH2_BOUDICA_NAME_KNOWN") && !sqm.HasStoryFlag("CH2_COMPLETED"))
            return GameLocalization25D.T("Cô gái cầm kiếm", "Girl with a Sword");
        return TranslateSpeakerName(fallbackName ?? "");
    }

    /// <summary>Returns the best matching scripted conversation for this NPC right now, or null.</summary>
    public static StoryDialogueEntry Find(UnityEngine.Object owner, string npcName)
    {
        if (GameSaveSystem25D.IsExplorationMode) return null;
        StoryQuestManager25D sqm = StoryQuestManager25D.Instance;
        if (sqm == null) return null;
        EnsureLoaded();

        string ownerName = owner != null ? owner.name : "";
        StoryDialogueEntry best = null;
        for (int i = 0; i < _entries.Count; i++)
        {
            StoryDialogueEntry e = _entries[i];
            if (best != null && e.priority <= best.priority) continue;
            if (!QuestEnumUtil.MatchesTarget(e.npc, ownerName, npcName)) continue;
            if (e.once && sqm.HasStoryFlag(SeenFlagPrefix + e.id)) continue;
            if (!ConditionsMet(sqm, e)) continue;
            best = e;
        }
        return best;
    }

    private static bool ConditionsMet(StoryQuestManager25D sqm, StoryDialogueEntry e)
    {
        if (!string.IsNullOrEmpty(e.questId))
        {
            string need = string.IsNullOrEmpty(e.questStatus) ? "Active" : e.questStatus;
            if (!need.Equals("Any", StringComparison.OrdinalIgnoreCase) &&
                !sqm.GetQuestStatus(e.questId).ToString().Equals(need, StringComparison.OrdinalIgnoreCase))
                return false;

            if (e.objectivesDone != null)
                for (int i = 0; i < e.objectivesDone.Length; i++)
                    if (!sqm.IsObjectiveCompleted(e.questId, e.objectivesDone[i])) return false;
            if (e.objectivesNotDone != null)
                for (int i = 0; i < e.objectivesNotDone.Length; i++)
                    if (sqm.IsObjectiveCompleted(e.questId, e.objectivesNotDone[i])) return false;
        }
        if (e.flagsAll != null)
            for (int i = 0; i < e.flagsAll.Length; i++)
                if (!sqm.HasStoryFlag(e.flagsAll[i])) return false;
        if (e.flagsNone != null)
            for (int i = 0; i < e.flagsNone.Length; i++)
                if (sqm.HasStoryFlag(e.flagsNone[i])) return false;
        if (e.requireItems != null)
            for (int i = 0; i < e.requireItems.Length; i++)
                if (!sqm.HasInventoryItem(e.requireItems[i])) return false;
        return true;
    }

    /// <summary>Applies flags / items / rewards of a conversation once its last line has been shown.</summary>
    public static void ApplyFinish(StoryDialogueEntry e)
    {
        StoryQuestManager25D sqm = StoryQuestManager25D.Instance;
        if (e == null || sqm == null) return;

        sqm.SetStoryFlagSilent(SeenFlagPrefix + e.id);

        if (e.takeItemIds != null)
            for (int i = 0; i < e.takeItemIds.Length; i++)
                sqm.ConsumeInventoryItem(e.takeItemIds[i]);

        string rewardText = e.giveRewards != null ? sqm.GrantStoryRewards(e.giveRewards) : "";

        if (e.setFlagsOnFinish != null)
            for (int i = 0; i < e.setFlagsOnFinish.Length; i++)
                if (!string.IsNullOrWhiteSpace(e.setFlagsOnFinish[i])) sqm.SetStoryFlag(e.setFlagsOnFinish[i]);

        string toast = GetLocalizedToast(e);
        if (!string.IsNullOrEmpty(toast)) sqm.ShowStoryToast(toast, 3.6f);
        else if (!string.IsNullOrEmpty(rewardText)) sqm.ShowStoryToast(GameLocalization25D.T($"Nhận: {rewardText}", $"Received: {rewardText}"), 3.2f);
    }
}
