using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Holds the main character's RPG stats (HP, Stamina, Hunger, ATK, DEF, Level)
/// and a 12-slot Inventory with equip/use support.
/// </summary>
[DisallowMultipleComponent]
public class PlayerInventoryStatus25D : MonoBehaviour
{
    public enum ItemCategory
    {
        Weapon = 0,
        Consumable = 1,
        KeyItem = 2,
        Armor = 3
    }

    [Serializable]
    public class InventoryItem
    {
        public string id;
        public string displayName;
        public string description;
        public ItemCategory category;
        public int quantity = 1;
        public int attackBonus;
        public int defenseBonus;
        public int maxHpBonus;
        public string outfitId;
        public int healHp;
        public int restoreStamina;
        public int restoreHunger;
        public Texture2D icon;
    }

    [Header("Character Status")]
    [SerializeField] private string characterName = "Nhân vật chính";
    [SerializeField] private int level = 1;
    [SerializeField] private int exp = 20;
    [SerializeField] private int expToNext = 100;
    [SerializeField] private int hp = 100;
    [SerializeField] private int maxHp = 100;
    [SerializeField] private int stamina = 100;
    [SerializeField] private int maxStamina = 100;
    [SerializeField] private int hunger = 85;
    [SerializeField] private int maxHunger = 100;
    [SerializeField] private int baseAttack = 5;
    [SerializeField] private int baseDefense = 4;
    [SerializeField] private int money = 5000000;
    [SerializeField] private int fantasiaGold = 0;

    [Header("Inventory")]
    [SerializeField] private int maxSlots = 12;
    [SerializeField] private string equippedWeaponId = "";
    [SerializeField] private string equippedArmorId = "";
    [SerializeField] private List<InventoryItem> items = new List<InventoryItem>();

    [Header("Default Item Icons")]
    [SerializeField] private Texture2D coffeeIcon;

    public string CharacterName => characterName;
    public int Level => level;
    public int Exp => exp;
    public int ExpToNext => expToNext;
    public int Hp => hp;
    public int MaxHp
    {
        get
        {
            InventoryItem a = FindItem(equippedArmorId);
            return maxHp + (a != null ? a.maxHpBonus : 0);
        }
    }
    public int Stamina => stamina;
    public int MaxStamina => maxStamina;
    public int Hunger => hunger;
    public int MaxHunger => maxHunger;
    public int MaxSlots => maxSlots;
    public int Money => money;
    public int FantasiaGold => fantasiaGold;
    public string EquippedWeaponId => equippedWeaponId;
    public string EquippedArmorId => equippedArmorId;
    public IReadOnlyList<InventoryItem> Items => items;

    public bool HasEquippedWeapon => !string.IsNullOrEmpty(equippedWeaponId);
    public bool HasEquippedArmor => !string.IsNullOrEmpty(equippedArmorId);
    public bool IsDead => hp <= 0;

    /// <summary>Raised once when HP transitions from > 0 to 0.</summary>
    public event Action OnPlayerDied;
    /// <summary>Raised whenever equipped weapon id changes (empty string = unarmed).</summary>
    public event Action<string> OnWeaponChanged;
    /// <summary>Raised whenever equipped armor outfit id changes (empty string = no armor override).</summary>
    public event Action<string> OnArmorOutfitChanged;

    public int TotalAttack
    {
        get
        {
            InventoryItem w = FindItem(equippedWeaponId);
            return baseAttack + (w != null ? w.attackBonus : 0);
        }
    }

    public int TotalDefense
    {
        get
        {
            InventoryItem a = FindItem(equippedArmorId);
            return baseDefense + (a != null ? a.defenseBonus : 0);
        }
    }

    public string EquippedWeaponName
    {
        get
        {
            InventoryItem w = FindItem(equippedWeaponId);
            return w != null ? w.displayName : "Tay không";
        }
    }

    public string EquippedArmorName
    {
        get
        {
            InventoryItem a = FindItem(equippedArmorId);
            return a != null ? a.displayName : "Không có";
        }
    }

    private void Awake()
    {
        if (items.Count == 0)
        {
            items.Add(new InventoryItem
            {
                id = "coffee",
                displayName = "Cà phê sữa đá",
                description = "Hồi phục 30 Thể lực và 10 Đói. Rất hợp cho dân code thức khuya.",
                category = ItemCategory.Consumable,
                quantity = 1,
                restoreStamina = 30,
                restoreHunger = 10,
                icon = coffeeIcon
            });
            items.Add(new InventoryItem
            {
                id = "room_key",
                displayName = "Chìa khoá căn hộ",
                description = "Chìa khoá mở cửa chính căn hộ ra hành lang chung cư.",
                category = ItemCategory.KeyItem,
                quantity = 1,
                icon = null
            });
        }
    }

    public bool SpendMoney(int amount)
    {
        if (amount < 0 || money < amount) return false;
        money -= amount;
        return true;
    }

    public void AddMoney(int amount)
    {
        if (amount > 0) money += amount;
    }

    public bool SpendGold(int amount)
    {
        if (amount < 0 || fantasiaGold < amount) return false;
        fantasiaGold -= amount;
        return true;
    }

    public void AddGold(int amount)
    {
        if (amount > 0) fantasiaGold += amount;
    }

    public bool AddExpAndGold(int expGain, int goldGain)
    {
        if (goldGain > 0) fantasiaGold += goldGain;
        return AddExpAndMoney(expGain, 0);
    }

    public int TakeDamage(int rawDamage)
    {
        if (hp <= 0) return 0;
        int dmg = Mathf.Max(1, rawDamage - TotalDefense);
        hp = Mathf.Clamp(hp - dmg, 0, MaxHp);
        if (hp <= 0)
        {
            OnPlayerDied?.Invoke();
        }
        return dmg;
    }

    public void ReviveFull()
    {
        hp = MaxHp;
        stamina = maxStamina;
        hunger = Mathf.Max(hunger, Mathf.RoundToInt(maxHunger * 0.5f));
    }

    public bool AddExpAndMoney(int expGain, int moneyGain)
    {
        if (moneyGain > 0) money += moneyGain;
        if (expGain <= 0) return false;
        exp += expGain;
        bool leveledUp = false;
        while (exp >= expToNext)
        {
            exp -= expToNext;
            level++;
            expToNext = Mathf.RoundToInt(expToNext * 1.35f);
            maxHp += 15;
            hp = maxHp;
            maxStamina += 10;
            stamina = maxStamina;
            baseAttack += 2;
            baseDefense += 1;
            leveledUp = true;
        }
        return leveledUp;
    }

    public bool TrainAtGym(int cost, int atkGain, int maxStaminaGain)
    {
        if (!SpendMoney(cost)) return false;
        baseAttack += Mathf.Max(0, atkGain);
        maxStamina += Mathf.Max(0, maxStaminaGain);
        stamina = maxStamina;
        hp = Mathf.Clamp(hp + 15, 0, maxHp);
        return true;
    }

    public bool TrainWithGold(int goldCost, int staminaCost, int atkGain, int defGain, int maxHpGain, int maxStaminaGain, int expGain, out bool leveledUp, out string failReason)
    {
        leveledUp = false;
        failReason = null;
        if (goldCost > 0 && fantasiaGold < goldCost)
        {
            failReason = $"Không đủ Vàng Fantasia! Cần {goldCost:N0} G (hiện có {fantasiaGold:N0} G).";
            return false;
        }
        if (staminaCost > 0 && stamina < staminaCost)
        {
            failReason = $"Thể lực không đủ! Cần {staminaCost} Thể lực (hiện có {stamina}/{maxStamina}).";
            return false;
        }

        if (goldCost > 0) fantasiaGold -= goldCost;
        if (staminaCost > 0) stamina = Mathf.Max(0, stamina - staminaCost);

        baseAttack += Mathf.Max(0, atkGain);
        baseDefense += Mathf.Max(0, defGain);
        if (maxHpGain > 0)
        {
            maxHp += maxHpGain;
            hp = Mathf.Clamp(hp + maxHpGain, 0, maxHp);
        }
        if (maxStaminaGain > 0)
        {
            maxStamina += maxStaminaGain;
            stamina = Mathf.Clamp(stamina + maxStaminaGain, 0, maxStamina);
        }
        leveledUp = AddExpAndMoney(expGain, 0);
        return true;
    }

    public bool RestoreStaminaPaid(int cost, int amount)
    {
        if (!SpendMoney(cost)) return false;
        stamina = Mathf.Clamp(stamina + amount, 0, maxStamina);
        return true;
    }

    public bool RestoreHpPaid(int cost, int amount)
    {
        if (!SpendMoney(cost)) return false;
        hp = Mathf.Clamp(hp + Mathf.Max(0, amount), 0, MaxHp);
        return true;
    }

    public bool HealFullPaid(int cost, bool alsoRestoreStamina)
    {
        if (!SpendMoney(cost)) return false;
        hp = MaxHp;
        if (alsoRestoreStamina) stamina = maxStamina;
        return true;
    }

    public bool ConsumeItemById(string id)
    {
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i].id == id && items[i].category == ItemCategory.Consumable)
            {
                items[i].quantity--;
                if (items[i].quantity <= 0) items.RemoveAt(i);
                return true;
            }
        }
        return false;
    }

    public InventoryItem FindItem(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i].id == id) return items[i];
        }
        return null;
    }

    public bool AddItem(InventoryItem newItem)
    {
        if (newItem == null) return false;
        InventoryItem existing = FindItem(newItem.id);
        if (existing != null && newItem.category == ItemCategory.Consumable)
        {
            existing.quantity += Mathf.Max(1, newItem.quantity);
            return true;
        }
        if (items.Count >= maxSlots) return false;
        items.Add(newItem);
        return true;
    }

    public string UseOrEquipItem(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= items.Count) return null;
        InventoryItem item = items[slotIndex];

        if (item.category == ItemCategory.Weapon)
        {
            if (equippedWeaponId == item.id)
            {
                equippedWeaponId = "";
                OnWeaponChanged?.Invoke("");
                return $"Đã tháo: {item.displayName}";
            }
            equippedWeaponId = item.id;
            OnWeaponChanged?.Invoke(equippedWeaponId);
            return $"Đã trang bị: {item.displayName} (+{item.attackBonus} ATK)";
        }

        if (item.category == ItemCategory.Armor)
        {
            if (equippedArmorId == item.id)
            {
                equippedArmorId = "";
                hp = Mathf.Clamp(hp, 1, MaxHp);
                OnArmorOutfitChanged?.Invoke("");
                return $"Đã tháo giáp: {item.displayName}";
            }
            equippedArmorId = item.id;
            hp = Mathf.Clamp(hp + Mathf.Max(0, item.maxHpBonus), 1, MaxHp);
            OnArmorOutfitChanged?.Invoke(item.outfitId ?? "");
            string bonus = item.maxHpBonus > 0 ? $" (+{item.defenseBonus} DEF, +{item.maxHpBonus} HP)" : $" (+{item.defenseBonus} DEF)";
            return $"Đã mặc giáp: {item.displayName}{bonus}";
        }

        if (item.category == ItemCategory.Consumable)
        {
            hp = Mathf.Clamp(hp + item.healHp, 0, maxHp);
            stamina = Mathf.Clamp(stamina + item.restoreStamina, 0, maxStamina);
            hunger = Mathf.Clamp(hunger + item.restoreHunger, 0, maxHunger);
            item.quantity--;
            string msg = $"Đã dùng: {item.displayName}";
            if (item.quantity <= 0)
            {
                items.RemoveAt(slotIndex);
            }
            return msg;
        }

        return $"{item.displayName} không thể dùng trực tiếp.";
    }

    [Serializable]
    public class SavedItemRecord
    {
        public string id;
        public string displayName;
        public string description;
        public int category;
        public int quantity;
        public int attackBonus;
        public int defenseBonus;
        public int maxHpBonus;
        public string outfitId;
        public int healHp;
        public int restoreStamina;
        public int restoreHunger;
    }

    [Serializable]
    public class PlayerStatsSaveData
    {
        public string characterName;
        public int level;
        public int exp;
        public int expToNext;
        public int hp;
        public int maxHp;
        public int stamina;
        public int maxStamina;
        public int hunger;
        public int maxHunger;
        public int baseAttack;
        public int baseDefense;
        public int money;
        public int fantasiaGold;
        public string equippedWeaponId;
        public string equippedArmorId;
        public List<SavedItemRecord> items = new List<SavedItemRecord>();
    }

    public PlayerStatsSaveData ExportSaveData()
    {
        PlayerStatsSaveData data = new PlayerStatsSaveData
        {
            characterName = characterName,
            level = level,
            exp = exp,
            expToNext = expToNext,
            hp = hp,
            maxHp = maxHp,
            stamina = stamina,
            maxStamina = maxStamina,
            hunger = hunger,
            maxHunger = maxHunger,
            baseAttack = baseAttack,
            baseDefense = baseDefense,
            money = money,
            fantasiaGold = fantasiaGold,
            equippedWeaponId = equippedWeaponId,
            equippedArmorId = equippedArmorId
        };
        for (int i = 0; i < items.Count; i++)
        {
            InventoryItem it = items[i];
            data.items.Add(new SavedItemRecord
            {
                id = it.id,
                displayName = it.displayName,
                description = it.description,
                category = (int)it.category,
                quantity = it.quantity,
                attackBonus = it.attackBonus,
                defenseBonus = it.defenseBonus,
                maxHpBonus = it.maxHpBonus,
                outfitId = it.outfitId,
                healHp = it.healHp,
                restoreStamina = it.restoreStamina,
                restoreHunger = it.restoreHunger
            });
        }
        return data;
    }

    public void ImportSaveData(PlayerStatsSaveData data)
    {
        if (data == null) return;

        // Preserve any already-assigned icon textures by item id
        Dictionary<string, Texture2D> iconsById = new Dictionary<string, Texture2D>();
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i] != null && !string.IsNullOrEmpty(items[i].id) && items[i].icon != null)
                iconsById[items[i].id] = items[i].icon;
        }
        if (coffeeIcon != null && !iconsById.ContainsKey("coffee"))
            iconsById["coffee"] = coffeeIcon;

        characterName = string.IsNullOrEmpty(data.characterName) ? "Nhân vật chính" : data.characterName;
        level = Mathf.Max(1, data.level);
        exp = Mathf.Max(0, data.exp);
        expToNext = Mathf.Max(10, data.expToNext);
        maxHp = Mathf.Max(10, data.maxHp);
        hp = Mathf.Clamp(data.hp, 1, maxHp);
        maxStamina = Mathf.Max(10, data.maxStamina);
        stamina = Mathf.Clamp(data.stamina, 0, maxStamina);
        maxHunger = Mathf.Max(10, data.maxHunger);
        hunger = Mathf.Clamp(data.hunger, 0, maxHunger);
        baseAttack = Mathf.Max(1, data.baseAttack);
        baseDefense = Mathf.Max(0, data.baseDefense);
        money = Mathf.Max(0, data.money);
        fantasiaGold = Mathf.Max(0, data.fantasiaGold);
        equippedWeaponId = data.equippedWeaponId ?? "";
        equippedArmorId = data.equippedArmorId ?? "";

        items.Clear();
        if (data.items != null)
        {
            for (int i = 0; i < data.items.Count; i++)
            {
                SavedItemRecord rec = data.items[i];
                if (rec == null || string.IsNullOrEmpty(rec.id)) continue;
                iconsById.TryGetValue(rec.id, out Texture2D iconTex);
                items.Add(new InventoryItem
                {
                    id = rec.id,
                    displayName = rec.displayName,
                    description = rec.description,
                    category = (ItemCategory)rec.category,
                    quantity = Mathf.Max(1, rec.quantity),
                    attackBonus = rec.attackBonus,
                    defenseBonus = rec.defenseBonus,
                    maxHpBonus = rec.maxHpBonus,
                    outfitId = rec.outfitId,
                    healHp = rec.healHp,
                    restoreStamina = rec.restoreStamina,
                    restoreHunger = rec.restoreHunger,
                    icon = iconTex
                });
            }
        }
        hp = Mathf.Clamp(hp, 1, MaxHp);
        InventoryItem eqArmor = FindItem(equippedArmorId);
        OnWeaponChanged?.Invoke(equippedWeaponId);
        OnArmorOutfitChanged?.Invoke(eqArmor != null ? (eqArmor.outfitId ?? "") : "");
    }

    public void ResetForNewGame()
    {
        level = 1;
        exp = 20;
        expToNext = 100;
        maxHp = 100;
        hp = 100;
        maxStamina = 100;
        stamina = 100;
        maxHunger = 100;
        hunger = 85;
        baseAttack = 5;
        baseDefense = 4;
        money = 5000000;
        fantasiaGold = 0;
        equippedWeaponId = "";
        equippedArmorId = "";
        OnWeaponChanged?.Invoke("");
        OnArmorOutfitChanged?.Invoke("");
        items.Clear();
        items.Add(new InventoryItem
        {
            id = "coffee",
            displayName = "Cà phê sữa đá",
            description = "Hồi phục 30 Thể lực và 10 Đói. Rất hợp cho dân code thức khuya.",
            category = ItemCategory.Consumable,
            quantity = 1,
            restoreStamina = 30,
            restoreHunger = 10,
            icon = coffeeIcon
        });
        items.Add(new InventoryItem
        {
            id = "room_key",
            displayName = "Chìa khoá căn hộ",
            description = "Chìa khoá mở cửa chính căn hộ ra hành lang chung cư.",
            category = ItemCategory.KeyItem,
            quantity = 1,
            icon = null
        });
    }
}
