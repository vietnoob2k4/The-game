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
        Weapon,
        Consumable,
        KeyItem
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
    [SerializeField] private int money = 200000;
    [SerializeField] private int fantasiaGold = 0;

    [Header("Inventory")]
    [SerializeField] private int maxSlots = 12;
    [SerializeField] private string equippedWeaponId = "";
    [SerializeField] private List<InventoryItem> items = new List<InventoryItem>();

    [Header("Default Item Icons")]
    [SerializeField] private Texture2D coffeeIcon;

    public string CharacterName => characterName;
    public int Level => level;
    public int Exp => exp;
    public int ExpToNext => expToNext;
    public int Hp => hp;
    public int MaxHp => maxHp;
    public int Stamina => stamina;
    public int MaxStamina => maxStamina;
    public int Hunger => hunger;
    public int MaxHunger => maxHunger;
    public int MaxSlots => maxSlots;
    public int Money => money;
    public int FantasiaGold => fantasiaGold;
    public string EquippedWeaponId => equippedWeaponId;
    public IReadOnlyList<InventoryItem> Items => items;

    public bool HasEquippedWeapon => !string.IsNullOrEmpty(equippedWeaponId);

    public int TotalAttack
    {
        get
        {
            InventoryItem w = FindItem(equippedWeaponId);
            return baseAttack + (w != null ? w.attackBonus : 0);
        }
    }

    public int TotalDefense => baseDefense;

    public string EquippedWeaponName
    {
        get
        {
            InventoryItem w = FindItem(equippedWeaponId);
            return w != null ? w.displayName : "Tay không";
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
        int dmg = Mathf.Max(1, rawDamage - baseDefense);
        hp = Mathf.Clamp(hp - dmg, 0, maxHp);
        return dmg;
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

    public bool RestoreStaminaPaid(int cost, int amount)
    {
        if (!SpendMoney(cost)) return false;
        stamina = Mathf.Clamp(stamina + amount, 0, maxStamina);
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
                return $"Đã tháo: {item.displayName}";
            }
            equippedWeaponId = item.id;
            return $"Đã trang bị: {item.displayName} (+{item.attackBonus} ATK)";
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
}
