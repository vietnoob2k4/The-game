using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Central catalog of all purchasable RPG equipment across 5 slots:
/// Vũ khí (Weapon), Áo giáp (Armor), Khiên (Shield), Mũ giáp (Helmet), Trang sức (Accessory).
/// Used by BlacksmithNPC25D, PlayerInventoryStatus25D icon fallbacks, and GameHUD25D.
/// </summary>
public static class EquipmentCatalog25D
{
    public enum Rarity
    {
        Common = 0,     // Phổ thông
        Fine = 1,       // Tinh xảo
        Rare = 2,       // Hiếm
        Legendary = 3   // Huyền thoại
    }

    public struct EquipmentEntry
    {
        public string id;
        public string displayName;
        public string description;
        public PlayerInventoryStatus25D.ItemCategory category;
        public Rarity rarity;
        public int priceGold;
        public int attackBonus;
        public int defenseBonus;
        public int maxHpBonus;
        public int maxMpBonus;
        public int blockChanceBonus;
        public int critChanceBonus;
        public int moveSpeedBonus;
        public string iconResourcePath;
    }

    public static readonly EquipmentEntry[] AllEntries =
    {
        // --- VŨ KHÍ (Weapons) ---
        new EquipmentEntry
        {
            id = "iron_sword", displayName = "Kiếm Sắt",
            description = "Thanh kiếm sắt chắc chắn do thợ rèn làng đúc.",
            category = PlayerInventoryStatus25D.ItemCategory.Weapon, rarity = Rarity.Common,
            priceGold = 80, attackBonus = 8,
            iconResourcePath = "Weapons/IronSword_Icon"
        },
        new EquipmentEntry
        {
            id = "steel_longsword", displayName = "Trường Kiếm Thép",
            description = "Lưỡi thép sắc bén rèn từ lửa than hồng.",
            category = PlayerInventoryStatus25D.ItemCategory.Weapon, rarity = Rarity.Fine,
            priceGold = 180, attackBonus = 14, critChanceBonus = 5,
            iconResourcePath = "Weapons/SteelLongsword_Icon"
        },
        new EquipmentEntry
        {
            id = "wolfking_greatsword", displayName = "Đại Kiếm Vua Sói",
            description = "Trọng kiếm huyền thoại khắc dấu sói hoang băng giá.",
            category = PlayerInventoryStatus25D.ItemCategory.Weapon, rarity = Rarity.Legendary,
            priceGold = 400, attackBonus = 24, critChanceBonus = 10,
            iconResourcePath = "Weapons/WolfKingGreatsword_Icon"
        },

        // --- ÁO GIÁP (Armor) ---
        new EquipmentEntry
        {
            id = "leather_armor", displayName = "Giáp Da Thú",
            description = "Giáp da nhẹ bền bỉ giúp di chuyển linh hoạt trong rừng.",
            category = PlayerInventoryStatus25D.ItemCategory.Armor, rarity = Rarity.Common,
            priceGold = 90, defenseBonus = 5, maxHpBonus = 20,
            iconResourcePath = "Equipment/leather_armor_Icon"
        },
        new EquipmentEntry
        {
            id = "iron_cuirass", displayName = "Giáp Sắt Rèn",
            description = "Giáp ngực sắt dày dặn, chống đỡ hiệu quả đòn đánh thường.",
            category = PlayerInventoryStatus25D.ItemCategory.Armor, rarity = Rarity.Fine,
            priceGold = 220, defenseBonus = 11, maxHpBonus = 45,
            iconResourcePath = "Equipment/iron_cuirass_Icon"
        },
        new EquipmentEntry
        {
            id = "steel_plate", displayName = "Chiến Giáp Thép",
            description = "Bộ giáp thép khảm lam ngọc, gia tăng cả thể phách lẫn nội lực.",
            category = PlayerInventoryStatus25D.ItemCategory.Armor, rarity = Rarity.Rare,
            priceGold = 420, defenseBonus = 18, maxHpBonus = 80, maxMpBonus = 10,
            iconResourcePath = "Equipment/steel_plate_Icon"
        },
        new EquipmentEntry
        {
            id = "dragonscale_armor", displayName = "Giáp Vảy Hỏa Long",
            description = "Bảo giáp dệt từ vảy rồng đỏ, kháng lửa và tăng uy lực chiến đấu.",
            category = PlayerInventoryStatus25D.ItemCategory.Armor, rarity = Rarity.Legendary,
            priceGold = 850, attackBonus = 6, defenseBonus = 28, maxHpBonus = 140, maxMpBonus = 25,
            iconResourcePath = "Equipment/dragonscale_armor_Icon"
        },

        // --- KHIÊN (Shields) ---
        new EquipmentEntry
        {
            id = "wood_buckler", displayName = "Khiên Gỗ Sồi",
            description = "Khiên gỗ nhẹ bọc viền sắt, giúp đỡ bớt đòn cắn bất ngờ.",
            category = PlayerInventoryStatus25D.ItemCategory.Shield, rarity = Rarity.Common,
            priceGold = 70, defenseBonus = 4, blockChanceBonus = 12,
            iconResourcePath = "Equipment/wood_buckler_Icon"
        },
        new EquipmentEntry
        {
            id = "iron_shield", displayName = "Khiên Sắt Hiệp Sĩ",
            description = "Khiên sắt chuẩn mực của vệ binh kinh thành Fantasia.",
            category = PlayerInventoryStatus25D.ItemCategory.Shield, rarity = Rarity.Fine,
            priceGold = 190, defenseBonus = 9, maxHpBonus = 20, blockChanceBonus = 18,
            iconResourcePath = "Equipment/iron_shield_Icon"
        },
        new EquipmentEntry
        {
            id = "emerald_tower_shield", displayName = "Đại Thuẫn Lục Bảo",
            description = "Khiên tháp khảm ngọc lục bảo kiên cố, tỷ lệ đỡ đòn vượt trội.",
            category = PlayerInventoryStatus25D.ItemCategory.Shield, rarity = Rarity.Rare,
            priceGold = 380, defenseBonus = 15, maxHpBonus = 55, blockChanceBonus = 26,
            iconResourcePath = "Equipment/emerald_tower_shield_Icon"
        },
        new EquipmentEntry
        {
            id = "aegis_dragon_shield", displayName = "Khiên Thần Hỏa Long",
            description = "Thần thuẫn cánh rồng khắc cổ tự, chắn vững cả hơi thở của Boss.",
            category = PlayerInventoryStatus25D.ItemCategory.Shield, rarity = Rarity.Legendary,
            priceGold = 780, defenseBonus = 22, maxHpBonus = 90, maxMpBonus = 15, blockChanceBonus = 35,
            iconResourcePath = "Equipment/aegis_dragon_shield_Icon"
        },

        // --- MŨ GIÁP (Helmets) ---
        new EquipmentEntry
        {
            id = "leather_hood", displayName = "Mũ Da Thợ Săn",
            description = "Mũ trùm da giúp giữ tập trung và tăng độ chuẩn xác đòn đánh.",
            category = PlayerInventoryStatus25D.ItemCategory.Helmet, rarity = Rarity.Common,
            priceGold = 65, defenseBonus = 3, maxHpBonus = 15, critChanceBonus = 4,
            iconResourcePath = "Equipment/leather_hood_Icon"
        },
        new EquipmentEntry
        {
            id = "iron_helm", displayName = "Mũ Sắt Chiến Binh",
            description = "Mũ trụ sắt che chắn đầu mặt an toàn trước đòn cận chiến.",
            category = PlayerInventoryStatus25D.ItemCategory.Helmet, rarity = Rarity.Fine,
            priceGold = 160, defenseBonus = 7, maxHpBonus = 30, maxMpBonus = 10,
            iconResourcePath = "Equipment/iron_helm_Icon"
        },
        new EquipmentEntry
        {
            id = "knight_visor", displayName = "Mũ Trụ Hiệp Sĩ",
            description = "Mũ trụ tinh xảo ánh lam, tăng cường cả phòng thủ lẫn nội lực.",
            category = PlayerInventoryStatus25D.ItemCategory.Helmet, rarity = Rarity.Rare,
            priceGold = 320, defenseBonus = 12, maxHpBonus = 50, maxMpBonus = 20, critChanceBonus = 5,
            iconResourcePath = "Equipment/knight_visor_Icon"
        },
        new EquipmentEntry
        {
            id = "dragon_crown_helm", displayName = "Vương Miện Long Hồn",
            description = "Kim quan rồng lửa chứa tinh hoa cổ đại, nâng tầm mọi kỹ năng.",
            category = PlayerInventoryStatus25D.ItemCategory.Helmet, rarity = Rarity.Legendary,
            priceGold = 680, defenseBonus = 18, maxHpBonus = 85, maxMpBonus = 35, critChanceBonus = 10,
            iconResourcePath = "Equipment/dragon_crown_helm_Icon"
        },

        // --- TRANG SỨC (Accessories) ---
        new EquipmentEntry
        {
            id = "copper_ring", displayName = "Nhẫn Đồng May Mắn",
            description = "Chiếc nhẫn đơn giản khảm ngọc xanh, khơi dậy vận may chí mạng.",
            category = PlayerInventoryStatus25D.ItemCategory.Accessory, rarity = Rarity.Common,
            priceGold = 100, attackBonus = 3, critChanceBonus = 5,
            iconResourcePath = "Equipment/copper_ring_Icon"
        },
        new EquipmentEntry
        {
            id = "jade_amulet", displayName = "Ngọc Bội Xuân Phong",
            description = "Ngọc bội xanh mát tỏa hương gió xuân, tăng tốc độ và nội lực.",
            category = PlayerInventoryStatus25D.ItemCategory.Accessory, rarity = Rarity.Fine,
            priceGold = 240, maxHpBonus = 25, maxMpBonus = 20, moveSpeedBonus = 8,
            iconResourcePath = "Equipment/jade_amulet_Icon"
        },
        new EquipmentEntry
        {
            id = "wolf_fang_pendant", displayName = "Dây Chuyền Nanh Sói",
            description = "Kỷ vật từ loài sói đầu đàn, thôi thúc sát khí và bước chân thần tốc.",
            category = PlayerInventoryStatus25D.ItemCategory.Accessory, rarity = Rarity.Rare,
            priceGold = 390, attackBonus = 9, critChanceBonus = 10, moveSpeedBonus = 5,
            iconResourcePath = "Equipment/wolf_fang_pendant_Icon"
        },
        new EquipmentEntry
        {
            id = "dragon_heart_ring", displayName = "Nhẫn Tim Hỏa Long",
            description = "Báu vật cực phẩm rèn từ lõi hỏa long, cộng toàn diện mọi chỉ số.",
            category = PlayerInventoryStatus25D.ItemCategory.Accessory, rarity = Rarity.Legendary,
            priceGold = 820, attackBonus = 14, defenseBonus = 8, maxHpBonus = 60, maxMpBonus = 30, critChanceBonus = 12,
            iconResourcePath = "Equipment/dragon_heart_ring_Icon"
        },
    };

    public static List<EquipmentEntry> GetByCategory(PlayerInventoryStatus25D.ItemCategory category)
    {
        var list = new List<EquipmentEntry>(6);
        for (int i = 0; i < AllEntries.Length; i++)
        {
            if (AllEntries[i].category == category)
                list.Add(AllEntries[i]);
        }
        return list;
    }

    public static bool TryGet(string itemId, out EquipmentEntry entry)
    {
        for (int i = 0; i < AllEntries.Length; i++)
        {
            if (AllEntries[i].id == itemId)
            {
                entry = AllEntries[i];
                return true;
            }
        }
        entry = default;
        return false;
    }

    public static string GetRarityLabel(Rarity r)
    {
        switch (r)
        {
            case Rarity.Fine: return "TINH XẢO";
            case Rarity.Rare: return "HIẾM";
            case Rarity.Legendary: return "HUYỀN THOẠI";
            default: return "PHỔ THÔNG";
        }
    }

    public static Color GetRarityColor(Rarity r)
    {
        switch (r)
        {
            case Rarity.Fine: return new Color(0.46f, 0.88f, 0.62f, 1f);
            case Rarity.Rare: return new Color(0.44f, 0.82f, 1f, 1f);
            case Rarity.Legendary: return new Color(1f, 0.78f, 0.30f, 1f);
            default: return new Color(0.76f, 0.80f, 0.88f, 1f);
        }
    }

    public static string GetCategoryLabel(PlayerInventoryStatus25D.ItemCategory c)
    {
        switch (c)
        {
            case PlayerInventoryStatus25D.ItemCategory.Weapon: return "Vũ khí";
            case PlayerInventoryStatus25D.ItemCategory.Armor: return "Áo giáp";
            case PlayerInventoryStatus25D.ItemCategory.Shield: return "Khiên";
            case PlayerInventoryStatus25D.ItemCategory.Helmet: return "Mũ giáp";
            case PlayerInventoryStatus25D.ItemCategory.Accessory: return "Trang sức";
            case PlayerInventoryStatus25D.ItemCategory.Consumable: return "Tiêu hao";
            default: return "Quan trọng";
        }
    }

    public static string FormatStatSummary(
        int atk, int def, int hp, int mp, int blockPct, int critPct, int speedPct)
    {
        var parts = new List<string>(6);
        if (atk > 0) parts.Add($"+{atk} ATK");
        if (def > 0) parts.Add($"+{def} DEF");
        if (hp > 0) parts.Add($"+{hp} HP");
        if (mp > 0) parts.Add($"+{mp} MP");
        if (blockPct > 0) parts.Add($"+{blockPct}% Đỡ");
        if (critPct > 0) parts.Add($"+{critPct}% CM");
        if (speedPct > 0) parts.Add($"+{speedPct}% Tốc");
        return parts.Count > 0 ? string.Join(" • ", parts) : "";
    }

    public static Texture2D LoadIcon(string itemId)
    {
        if (string.IsNullOrEmpty(itemId)) return null;
        string resPath = null;
        if (TryGet(itemId, out EquipmentEntry e))
        {
            resPath = e.iconResourcePath;
        }
        else if (itemId == "hp_potion_small") resPath = "Items/Potion_Small_Icon";
        else if (itemId == "hp_potion_medium") resPath = "Items/Potion_Medium_Icon";
        else if (itemId == "hp_potion_large") resPath = "Items/Potion_Large_Icon";
        else if (itemId == "stamina_potion") resPath = "Items/Potion_Stamina_Icon";
        else if (itemId == "carrot") resPath = "FantasiaGarden/icon_carrot";
        else if (itemId == "strawberry") resPath = "FantasiaGarden/icon_strawberry";
        else if (itemId == "golden_wheat") resPath = "FantasiaGarden/icon_golden_wheat";
        else if (itemId == "crystal_herb") resPath = "FantasiaGarden/icon_crystal_herb";
        else if (itemId == "red_berry") resPath = "FantasiaGarden/icon_red_berry";
        else if (itemId == "garden_apple") resPath = "FantasiaGarden/icon_garden_apple";
        else if (itemId == "lotus_dew") resPath = "FantasiaGarden/icon_lotus_dew";
        if (string.IsNullOrEmpty(resPath)) return null;

        Texture2D tex = Resources.Load<Texture2D>(resPath);
        if (tex != null)
        {
            bool isSmoothGarden = resPath.StartsWith("FantasiaGarden/");
            tex.filterMode = isSmoothGarden ? FilterMode.Bilinear : FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
        }
        return tex;
    }

    public static PlayerInventoryStatus25D.InventoryItem CreateInventoryItem(EquipmentEntry e)
    {
        string stats = FormatStatSummary(e.attackBonus, e.defenseBonus, e.maxHpBonus, e.maxMpBonus, e.blockChanceBonus, e.critChanceBonus, e.moveSpeedBonus);
        return new PlayerInventoryStatus25D.InventoryItem
        {
            id = e.id,
            displayName = e.displayName,
            description = string.IsNullOrEmpty(stats) ? e.description : $"{e.description} ({stats})",
            category = e.category,
            quantity = 1,
            attackBonus = e.attackBonus,
            defenseBonus = e.defenseBonus,
            maxHpBonus = e.maxHpBonus,
            maxMpBonus = e.maxMpBonus,
            blockChanceBonus = e.blockChanceBonus,
            critChanceBonus = e.critChanceBonus,
            moveSpeedBonus = e.moveSpeedBonus,
            rarity = (int)e.rarity,
            icon = LoadIcon(e.id)
        };
    }
}
