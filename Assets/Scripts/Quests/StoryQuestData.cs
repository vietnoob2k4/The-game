using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Data-driven schema for Story & Side Quests.
/// Drop any .json file into Assets/Resources/Quests/ (either a single QuestDef JSON object
/// or a QuestPack { "quests": [ ... ] }) — StoryQuestManager25D loads them automatically
/// with zero C# edits required.
///
/// Supported ObjectiveType values (case-insensitive):
///   CollectItem, TalkNpc, BuyItem, ExchangeGold, EquipWeapon, VisitZone,
///   KillEnemy, RecruitCompanion, WinDuel, HarvestCrop, AddFriend, ReachAffection, StoryFlag
/// </summary>
public enum QuestCategory
{
    Main = 0,
    Side = 1,
    Discovery = 2,
    Daily = 3
}

public enum QuestStatus
{
    Locked = 0,
    Active = 1,
    Completed = 2
}

public enum ObjectiveType
{
    CollectItem = 0,
    TalkNpc = 1,
    BuyItem = 2,
    ExchangeGold = 3,
    EquipWeapon = 4,
    VisitZone = 5,
    KillEnemy = 6,
    RecruitCompanion = 7,
    WinDuel = 8,
    HarvestCrop = 9,
    AddFriend = 10,
    ReachAffection = 11,
    StoryFlag = 12
}

[Serializable]
public class QuestPack
{
    public QuestDef[] quests;
}

[Serializable]
public class QuestDef
{
    public string id;
    public string category = "Main";       // Main, Side, Discovery, Daily
    public string chapterLabel = "";       // e.g. "CHƯƠNG 1"
    public string title = "";              // e.g. "Một Ngày Bình Thường?"
    public string description = "";
    public string nextHintLabel = "";      // Shown after completion on tracker/banner
    public string bannerEyebrow = "";      // e.g. "HOÀN THÀNH CHƯƠNG 1"
    public int sortOrder = 100;

    public bool autoUnlock = true;         // Auto-unlocks once prereqQuestIds & prereqFlags pass
    public bool autoPinOnUnlock = true;    // Automatically pin if Main or no active tracked quest
    public bool hiddenInLog = false;       // Hide until completed (great for secret discoveries)
    public bool isSequential = false;      // true = must complete objectives in order; false = out-of-order OK
    public bool showBannerOnComplete = true;

    public string[] prereqQuestIds;
    public string[] prereqFlags;
    public string[] setFlagsOnComplete;

    public QuestObjectiveDef[] objectives;
    public QuestEarlyHintDef[] earlyHints;
    public QuestRewardDef rewards;
}

[Serializable]
public class QuestObjectiveDef
{
    public string id;
    public string type = "TalkNpc";        // Matches ObjectiveType (case-insensitive)
    public string targetId = "*";          // ID, enum name, or "alias1|alias2" ("*" = any)
    public int targetCount = 1;            // Required count or threshold (e.g. affection/gold)
    public bool countIsThreshold = false;  // true = store max value (e.g. affection >= N) rather than sum
    public bool optional = false;
    public bool onlyWhenOthersDone = false; // true = final step (e.g. enter Fantasia after prep)
    public string label = "";              // Short text shown on tracker & quest log
    public string hint = "";               // Sub-hint shown below tracker objective
    public int stepExp = 0;                // Optional EXP awarded when this objective finishes
    public string toastOnDone = "";        // Optional toast when completed alone
    public string groupTag = "";           // Optional tag to group multi-step hints (e.g. "rooftop")
    public string navZone = "";            // Optional explicit ActiveZone override for GPS navigation
    public string navLabel = "";           // Optional explicit short beacon label for GPS navigation
    public string navTarget = "";          // Optional explicit NPC/item target override for StoryFlag GPS navigation
}

[Serializable]
public class QuestEarlyHintDef
{
    public string id;
    public string targetNpcId = "";        // NPC alias/ID triggering this reminder
    public bool warnIfPrepIncomplete = true;
    public bool warnIfNoWeapon = false;
    public string prepIncompleteToast = "";
    public string noWeaponToast = "";
    public bool once = true;
}

[Serializable]
public class QuestRewardDef
{
    public int exp = 0;
    public int moneyVnd = 0;
    public int gold = 0;
    public int restoreHp = 0;
    public int restoreStamina = 0;
    public int restoreHunger = 0;
    public QuestRewardItemDef[] items;
}

[Serializable]
public class QuestRewardItemDef
{
    public string id;
    public string displayName;
    public string description;
    public string category = "KeyItem";    // Consumable, Weapon, Armor, Shield, Helmet, Accessory, KeyItem
    public int quantity = 1;
    public int healHp = 0;
    public int restoreStamina = 0;
    public int restoreHunger = 0;
}

[Serializable]
public class ObjectiveProgressRecord
{
    public string objectiveId;
    public int currentCount;
    public bool completed;
}

[Serializable]
public class QuestProgressRecord
{
    public string questId;
    public int status;                     // QuestStatus
    public List<ObjectiveProgressRecord> objectives = new List<ObjectiveProgressRecord>();
    public List<string> shownHintIds = new List<string>();
}

public static class QuestEnumUtil
{
    public static QuestCategory ParseCategory(string value)
    {
        if (string.IsNullOrEmpty(value)) return QuestCategory.Side;
        if (Enum.TryParse(value, true, out QuestCategory cat)) return cat;
        return QuestCategory.Side;
    }

    public static ObjectiveType ParseObjectiveType(string value)
    {
        if (string.IsNullOrEmpty(value)) return ObjectiveType.StoryFlag;
        if (Enum.TryParse(value, true, out ObjectiveType ot)) return ot;
        return ObjectiveType.StoryFlag;
    }

    public static PlayerInventoryStatus25D.ItemCategory ParseItemCategory(string value)
    {
        if (string.IsNullOrEmpty(value)) return PlayerInventoryStatus25D.ItemCategory.KeyItem;
        if (Enum.TryParse(value, true, out PlayerInventoryStatus25D.ItemCategory cat)) return cat;
        return PlayerInventoryStatus25D.ItemCategory.KeyItem;
    }

    /// <summary>
    /// Flexible target matcher:
    /// 1) "*" matches anything.
    /// 2) Pipe-separated aliases ("nonko|chị nonko") match exact ID first, then case-insensitive contains.
    /// </summary>
    public static bool MatchesTarget(string pattern, string candidateId, string candidateName = null)
    {
        if (string.IsNullOrEmpty(pattern) || pattern == "*") return true;
        string idLow = (candidateId ?? "").Trim().ToLowerInvariant();
        string nameLow = (candidateName ?? "").Trim().ToLowerInvariant();
        string[] tokens = pattern.Split('|');
        for (int i = 0; i < tokens.Length; i++)
        {
            string tok = tokens[i].Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(tok)) continue;
            if (idLow == tok || nameLow == tok) return true;
            if (!string.IsNullOrEmpty(idLow) && idLow.Contains(tok)) return true;
            if (!string.IsNullOrEmpty(nameLow) && nameLow.Contains(tok)) return true;
        }
        return false;
    }

    public static string GetCategoryLabel(QuestCategory cat)
    {
        switch (cat)
        {
            case QuestCategory.Main: return GameLocalization25D.T("Chính tuyến", "Main Quest");
            case QuestCategory.Side: return GameLocalization25D.T("Nhiệm vụ phụ", "Side Quest");
            case QuestCategory.Discovery: return GameLocalization25D.T("Khám phá", "Discovery");
            case QuestCategory.Daily: return GameLocalization25D.T("Hàng ngày", "Daily");
            default: return GameLocalization25D.T("Nhiệm vụ", "Quest");
        }
    }
}
