using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Data-driven schema for the Achievement &amp; Title system.
/// Drop any .json file into Assets/Resources/Achievements/ (either a single AchievementDef
/// object or an AchievementPack { "achievements": [ ... ] }) — AchievementManager25D
/// loads them automatically with zero C# edits required.
/// </summary>
public enum AchievementCategory
{
    Combat = 0,
    Exploration = 1,
    Progression = 2,
    Social = 3,
    Story = 4,
    Life = 5
}

public enum AchievementRarity
{
    Bronze = 0,   // Đồng (10 AP)
    Silver = 1,   // Bạc (25 AP)
    Gold = 2,     // Vàng (50 AP)
    Platinum = 3  // Bạch kim (100 AP)
}

public enum AchievementTrigger
{
    KillEnemy = 0,
    KillBoss = 1,
    WinDuel = 2,
    ReachLevel = 3,
    UnlockSkillCount = 4,
    VisitZone = 5,
    VisitZoneCount = 6,
    TalkUniqueNpcCount = 7,
    TalkNpc = 8,
    AddFriend = 9,
    ReachAffection = 10,
    RecruitCompanion = 11,
    CompleteQuest = 12,
    CollectItem = 13,
    EquipFullSet = 14,
    ExchangeGold = 15,
    ReachGold = 16,
    BuyItem = 17,
    HarvestCrop = 18,
    BuyEquipment = 19,
    ReachPlaytimeMinutes = 20,
    CustomFlag = 21
}

[Serializable]
public class AchievementPack
{
    public AchievementDef[] achievements;
}

[Serializable]
public class AchievementDef
{
    public string id;
    public string category = "Combat";     // Combat, Exploration, Progression, Social, Story, Life
    public string rarity = "Bronze";       // Bronze, Silver, Gold, Platinum
    public string title = "";              // Display name of achievement
    public string description = "";        // Requirement description
    public string trigger = "KillEnemy";   // Matches AchievementTrigger (case-insensitive)
    public string targetId = "*";          // "*", exact ID, or "alias1|alias2"
    public int targetCount = 1;
    public bool countIsThreshold = false;  // true = store max value instead of cumulative sum
    public bool hidden = false;            // Hide name/desc until unlocked
    public int sortOrder = 100;
    public AchievementRewardDef reward;
}

[Serializable]
public class AchievementRewardDef
{
    public int exp = 0;
    public int gold = 0;
    public int moneyVnd = 0;
    public string equipTitle = "";         // Optional equippable title badge unlocked
    public int titleAtk = 0;
    public int titleDef = 0;
    public int titleMaxHp = 0;
    public int titleMaxMp = 0;
    public int titleBlockPct = 0;
    public int titleCritPct = 0;
    public int titleDodgePct = 0;
    public int titleSpeedPct = 0;

    public bool HasTitle => !string.IsNullOrEmpty(equipTitle);
    public bool HasAnyReward => exp > 0 || gold > 0 || moneyVnd > 0 || HasTitle;
}

[Serializable]
public class AchievementProgressRecord
{
    public string achievementId;
    public int currentCount;
    public bool unlocked;
    public bool claimed;
    public string unlockedAtDisplay = "";
}

[Serializable]
public class AchievementSaveData
{
    public int version = 1;
    public string equippedTitleAchievementId = "";
    public List<AchievementProgressRecord> records = new List<AchievementProgressRecord>();
    public List<string> talkedNpcIds = new List<string>();
    public List<string> visitedZones = new List<string>();
    public int totalEnemiesDefeated;
    public int totalBossesDefeated;
    public int totalDuelsWon;
    public int totalItemsBought;
    public int totalCropsHarvested;
    public int totalGoldExchanged;
    public int totalEquipmentBought;
}

public static class AchievementEnumUtil
{
    public static AchievementCategory ParseCategory(string value)
    {
        if (string.IsNullOrEmpty(value)) return AchievementCategory.Combat;
        if (Enum.TryParse(value, true, out AchievementCategory cat)) return cat;
        return AchievementCategory.Combat;
    }

    public static AchievementRarity ParseRarity(string value)
    {
        if (string.IsNullOrEmpty(value)) return AchievementRarity.Bronze;
        if (Enum.TryParse(value, true, out AchievementRarity rar)) return rar;
        return AchievementRarity.Bronze;
    }

    public static AchievementTrigger ParseTrigger(string value)
    {
        if (string.IsNullOrEmpty(value)) return AchievementTrigger.CustomFlag;
        if (Enum.TryParse(value, true, out AchievementTrigger trig)) return trig;
        return AchievementTrigger.CustomFlag;
    }

    public static int GetPoints(AchievementRarity r)
    {
        switch (r)
        {
            case AchievementRarity.Silver: return 25;
            case AchievementRarity.Gold: return 50;
            case AchievementRarity.Platinum: return 100;
            default: return 10;
        }
    }

    public static string GetCategoryLabel(AchievementCategory c)
    {
        switch (c)
        {
            case AchievementCategory.Combat: return "Chiến đấu";
            case AchievementCategory.Exploration: return "Khám phá";
            case AchievementCategory.Progression: return "Sức mạnh";
            case AchievementCategory.Social: return "Xã hội";
            case AchievementCategory.Story: return "Cốt truyện";
            case AchievementCategory.Life: return "Đời sống";
            default: return "Khác";
        }
    }

    public static string GetRarityLabel(AchievementRarity r)
    {
        switch (r)
        {
            case AchievementRarity.Silver: return "BẠC";
            case AchievementRarity.Gold: return "VÀNG";
            case AchievementRarity.Platinum: return "BẠCH KIM";
            default: return "ĐỒNG";
        }
    }

    public static Color GetRarityColor(AchievementRarity r)
    {
        switch (r)
        {
            case AchievementRarity.Silver: return new Color(0.76f, 0.85f, 0.96f, 1f);
            case AchievementRarity.Gold: return new Color(1f, 0.80f, 0.30f, 1f);
            case AchievementRarity.Platinum: return new Color(0.46f, 0.93f, 1f, 1f);
            default: return new Color(0.84f, 0.58f, 0.36f, 1f);
        }
    }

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

    public static string FormatTitleBonusSummary(AchievementRewardDef r)
    {
        if (r == null) return "";
        var parts = new List<string>(6);
        if (r.titleAtk > 0) parts.Add($"+{r.titleAtk} ATK");
        if (r.titleDef > 0) parts.Add($"+{r.titleDef} DEF");
        if (r.titleMaxHp > 0) parts.Add($"+{r.titleMaxHp} HP");
        if (r.titleMaxMp > 0) parts.Add($"+{r.titleMaxMp} MP");
        if (r.titleBlockPct > 0) parts.Add($"+{r.titleBlockPct}% Đỡ");
        if (r.titleCritPct > 0) parts.Add($"+{r.titleCritPct}% CM");
        if (r.titleDodgePct > 0) parts.Add($"+{r.titleDodgePct}% Né");
        if (r.titleSpeedPct > 0) parts.Add($"+{r.titleSpeedPct}% Tốc");
        return string.Join(", ", parts);
    }

    public static string FormatRewardSummary(AchievementRewardDef r, bool compact = false)
    {
        if (r == null) return "";
        var parts = new List<string>(5);
        if (r.exp > 0) parts.Add($"+{r.exp:N0} EXP");
        if (r.gold > 0) parts.Add($"+{r.gold:N0} G");
        if (r.moneyVnd > 0) parts.Add($"+{r.moneyVnd:N0}đ");
        if (r.HasTitle)
        {
            string bonus = FormatTitleBonusSummary(r);
            parts.Add(compact || string.IsNullOrEmpty(bonus)
                ? $"Danh hiệu: {r.equipTitle}"
                : $"Danh hiệu: {r.equipTitle} ({bonus})");
        }
        return string.Join("  •  ", parts);
    }
}
