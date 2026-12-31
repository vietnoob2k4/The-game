using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Holds the main character's RPG stats (HP, MP, Stamina, Hunger, ATK, DEF, Block%, Crit%, Level)
/// and a 24-slot Inventory with 5 equipment slots (Weapon, Armor, Shield, Helmet, Accessory).
/// </summary>
[DisallowMultipleComponent]
public class PlayerInventoryStatus25D : MonoBehaviour
{
    public enum ItemCategory
    {
        Weapon = 0,
        Consumable = 1,
        KeyItem = 2,
        Armor = 3,
        Shield = 4,
        Helmet = 5,
        Accessory = 6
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
        public int maxMpBonus;
        public int blockChanceBonus;
        public int critChanceBonus;
        public int moveSpeedBonus;
        public int rarity;
        public string outfitId;
        public int healHp;
        public int restoreStamina;
        public int restoreHunger;
        public Texture2D icon;
    }

    public enum StatType
    {
        Attack = 0,
        Health = 1,
        Mana = 2,
        Dexterity = 3
    }

    public const int StatPointsPerLevel = 5;
    public const int AtkPerStatPoint = 2;
    public const int HpPerStatPoint = 15;
    public const int MpPerStatPoint = 10;
    public const int CritPerDexPoint = 2;
    public const int DodgePerDexPoint = 2;
    public const int ResetStatsGoldCost = 50;

    [Header("Character Status")]
    [SerializeField] private string characterName = "Nhân vật chính";
    [SerializeField] private int level = 1;
    [SerializeField] private int exp = 20;
    [SerializeField] private int expToNext = 100;
    [SerializeField] private int hp = 100;
    [SerializeField] private int maxHp = 100;
    [SerializeField] private int mp = 60;
    [SerializeField] private int maxMp = 60;
    [SerializeField] private int stamina = 100;
    [SerializeField] private int maxStamina = 100;
    [SerializeField] private int hunger = 85;
    [SerializeField] private int maxHunger = 100;
    [SerializeField] private int baseAttack = 5;
    [SerializeField] private int baseDefense = 4;
    [SerializeField] private int statPoints = 0;
    [SerializeField] private int allocatedAtk = 0;
    [SerializeField] private int allocatedHp = 0;
    [SerializeField] private int allocatedMp = 0;
    [SerializeField] private int allocatedDex = 0;
    [SerializeField] private int money = 5000000;
    [SerializeField] private int fantasiaGold = 0;

    [Header("Inventory & Equipment Slots")]
    [SerializeField] private int maxSlots = 24;
    [SerializeField] private string equippedWeaponId = "";
    [SerializeField] private string equippedArmorId = "";
    [SerializeField] private string equippedShieldId = "";
    [SerializeField] private string equippedHelmetId = "";
    [SerializeField] private string equippedAccessoryId = "";
    [SerializeField] private string quickUseItemId = "";
    [SerializeField] private List<InventoryItem> items = new List<InventoryItem>();

    [Header("Default Item Icons")]
    [SerializeField] private Texture2D coffeeIcon;

    private Texture2D _quickUseCachedIcon;
    private string _quickUseCachedName = "";
    private float _mpRegenBuffer;
    private float _skillDamageReduction; // 0..0.85
    private float _skillBlockBonus;      // 0..100
    private float _skillAttackMult = 1f;
    private bool _skillInvulnerable;

    // Equippable achievement title passive bonuses
    private int _titleAtkBonus;
    private int _titleDefBonus;
    private int _titleMaxHpBonus;
    private int _titleMaxMpBonus;
    private int _titleBlockBonus;
    private int _titleCritBonus;
    private int _titleDodgeBonus;
    private int _titleSpeedBonus;

    public string CharacterName => characterName;
    public int Level => level;
    public int Exp => exp;
    public int ExpToNext => expToNext;
    public int Hp => hp;
    public int MaxHp => maxHp + allocatedHp * HpPerStatPoint + SumEquippedStat(it => it.maxHpBonus) + _titleMaxHpBonus;
    public int Mp => mp;
    public int MaxMp => maxMp + allocatedMp * MpPerStatPoint + SumEquippedStat(it => it.maxMpBonus) + _titleMaxMpBonus;
    public int StatPoints => statPoints;
    public int AllocatedAtk => allocatedAtk;
    public int AllocatedHp => allocatedHp;
    public int AllocatedMp => allocatedMp;
    public int AllocatedDex => allocatedDex;
    public int TotalAllocatedStatPoints => allocatedAtk + allocatedHp + allocatedMp + allocatedDex;
    public int Stamina => stamina;
    public int MaxStamina => maxStamina;
    public int Hunger => hunger;
    public int MaxHunger => maxHunger;
    public int MaxSlots => maxSlots;
    public int Money => money;
    public int FantasiaGold => fantasiaGold;
    public string EquippedWeaponId => equippedWeaponId;
    public string EquippedArmorId => equippedArmorId;
    public string EquippedShieldId => equippedShieldId;
    public string EquippedHelmetId => equippedHelmetId;
    public string EquippedAccessoryId => equippedAccessoryId;
    public string QuickUseItemId => quickUseItemId;
    public InventoryItem QuickUseItem => FindItem(quickUseItemId);
    public bool LastDamageBlocked { get; private set; }
    public bool LastDamageDodged { get; private set; }
    public int QuickUseQuantity
    {
        get
        {
            InventoryItem q = FindItem(quickUseItemId);
            return q != null ? q.quantity : 0;
        }
    }
    public Texture2D QuickUseDisplayIcon
    {
        get
        {
            InventoryItem q = FindItem(quickUseItemId);
            if (q != null && q.icon != null)
            {
                _quickUseCachedIcon = q.icon;
                return q.icon;
            }
            if (_quickUseCachedIcon != null) return _quickUseCachedIcon;
            return ResolveItemIconFallback(quickUseItemId);
        }
    }
    public string QuickUseDisplayName
    {
        get
        {
            InventoryItem q = FindItem(quickUseItemId);
            if (q != null && !string.IsNullOrEmpty(q.displayName))
            {
                _quickUseCachedName = q.displayName;
                return q.displayName;
            }
            return string.IsNullOrEmpty(_quickUseCachedName) ? quickUseItemId : _quickUseCachedName;
        }
    }
    public IReadOnlyList<InventoryItem> Items => items;

    public bool HasEquippedWeapon => !string.IsNullOrEmpty(equippedWeaponId);
    public bool HasEquippedArmor => !string.IsNullOrEmpty(equippedArmorId);
    public bool HasEquippedShield => !string.IsNullOrEmpty(equippedShieldId);
    public bool HasEquippedHelmet => !string.IsNullOrEmpty(equippedHelmetId);
    public bool HasEquippedAccessory => !string.IsNullOrEmpty(equippedAccessoryId);
    public bool HasQuickUseItem => !string.IsNullOrEmpty(quickUseItemId);
    public bool IsDead => hp <= 0;

    /// <summary>Raised once when HP transitions from > 0 to 0.</summary>
    public event Action OnPlayerDied;
    /// <summary>Raised on level up (passes new level).</summary>
    public event Action<int> OnLevelUp;
    /// <summary>Raised whenever equipped weapon id changes (empty string = unarmed).</summary>
    public event Action<string> OnWeaponChanged;
    /// <summary>Raised whenever equipped armor outfit id changes (empty string = no armor override).</summary>
    public event Action<string> OnArmorOutfitChanged;
    /// <summary>Raised whenever equipped shield id changes.</summary>
    public event Action<string> OnShieldChanged;
    /// <summary>Raised whenever any of the 5 equipment slots changes.</summary>
    public event Action OnEquipmentChanged;
    /// <summary>Raised whenever the Genshin-style quick-use item slot changes.</summary>
    public event Action<string> OnQuickUseChanged;
    public static event Action<string, int> OnAnyItemAdded;

    private int SumEquippedStat(Func<InventoryItem, int> selector)
    {
        int total = 0;
        InventoryItem it;
        if ((it = FindItem(equippedWeaponId)) != null) total += selector(it);
        if ((it = FindItem(equippedArmorId)) != null) total += selector(it);
        if ((it = FindItem(equippedShieldId)) != null) total += selector(it);
        if ((it = FindItem(equippedHelmetId)) != null) total += selector(it);
        if ((it = FindItem(equippedAccessoryId)) != null) total += selector(it);
        return total;
    }

    public string GetEquippedId(ItemCategory cat)
    {
        switch (cat)
        {
            case ItemCategory.Weapon: return equippedWeaponId;
            case ItemCategory.Armor: return equippedArmorId;
            case ItemCategory.Shield: return equippedShieldId;
            case ItemCategory.Helmet: return equippedHelmetId;
            case ItemCategory.Accessory: return equippedAccessoryId;
            default: return "";
        }
    }

    public bool IsItemEquipped(InventoryItem item)
    {
        if (item == null || string.IsNullOrEmpty(item.id)) return false;
        return item.id == equippedWeaponId ||
               item.id == equippedArmorId ||
               item.id == equippedShieldId ||
               item.id == equippedHelmetId ||
               item.id == equippedAccessoryId;
    }

    public int TotalAttack => Mathf.RoundToInt((baseAttack + allocatedAtk * AtkPerStatPoint + SumEquippedStat(it => it.attackBonus) + _titleAtkBonus) * Mathf.Max(0.5f, _skillAttackMult));
    public int TotalDefense => baseDefense + SumEquippedStat(it => it.defenseBonus) + _titleDefBonus;
    public int TotalBlockChance => Mathf.Clamp(SumEquippedStat(it => it.blockChanceBonus) + _titleBlockBonus + Mathf.RoundToInt(_skillBlockBonus), 0, 85);
    public int TotalCritChance => Mathf.Clamp(5 + allocatedDex * CritPerDexPoint + SumEquippedStat(it => it.critChanceBonus) + _titleCritBonus, 0, 80);
    public int TotalDodgeChance => Mathf.Clamp(allocatedDex * DodgePerDexPoint + _titleDodgeBonus, 0, 60);
    public float MoveSpeedMultiplier => 1f + Mathf.Clamp(SumEquippedStat(it => it.moveSpeedBonus) + _titleSpeedBonus, 0, 60) / 100f;

    public void SetTitleBonuses(int atk, int def, int maxHpBonus, int maxMpBonus, int blockPct, int critPct, int dodgePct, int speedPct)
    {
        _titleAtkBonus = Mathf.Max(0, atk);
        _titleDefBonus = Mathf.Max(0, def);
        _titleMaxHpBonus = Mathf.Max(0, maxHpBonus);
        _titleMaxMpBonus = Mathf.Max(0, maxMpBonus);
        _titleBlockBonus = Mathf.Max(0, blockPct);
        _titleCritBonus = Mathf.Max(0, critPct);
        _titleDodgeBonus = Mathf.Max(0, dodgePct);
        _titleSpeedBonus = Mathf.Max(0, speedPct);
        hp = Mathf.Clamp(hp, 1, MaxHp);
        mp = Mathf.Clamp(mp, 0, MaxMp);
    }

    public string FormatIncomingHitTag()
    {
        if (LastDamageDodged) return " [Né đòn!]";
        if (LastDamageBlocked) return " [Đỡ đòn!]";
        return "";
    }

    public int GetAllocatedStat(StatType type)
    {
        switch (type)
        {
            case StatType.Attack: return allocatedAtk;
            case StatType.Health: return allocatedHp;
            case StatType.Mana: return allocatedMp;
            case StatType.Dexterity: return allocatedDex;
            default: return 0;
        }
    }

    public bool AllocateStatPoint(StatType type, int count, out string feedback)
    {
        int spend = Mathf.Clamp(count, 1, statPoints);
        if (statPoints <= 0)
        {
            feedback = "Không còn điểm cộng! Hãy lên cấp để nhận +5 điểm.";
            return false;
        }
        statPoints -= spend;
        switch (type)
        {
            case StatType.Attack:
                allocatedAtk += spend;
                feedback = $"Đã cộng +{spend} điểm Tấn công (+{spend * AtkPerStatPoint} ATK)!";
                break;
            case StatType.Health:
                allocatedHp += spend;
                hp = Mathf.Clamp(hp + spend * HpPerStatPoint, 1, MaxHp);
                feedback = $"Đã cộng +{spend} điểm Máu (+{spend * HpPerStatPoint} MaxHP)!";
                break;
            case StatType.Mana:
                allocatedMp += spend;
                mp = Mathf.Clamp(mp + spend * MpPerStatPoint, 0, MaxMp);
                feedback = $"Đã cộng +{spend} điểm Mana (+{spend * MpPerStatPoint} MaxMP)!";
                break;
            case StatType.Dexterity:
                allocatedDex += spend;
                feedback = $"Đã cộng +{spend} điểm Khéo léo (+{spend * CritPerDexPoint}% CM, +{spend * DodgePerDexPoint}% Né)!";
                break;
            default:
                statPoints += spend;
                feedback = "Chỉ số không hợp lệ.";
                return false;
        }
        return true;
    }

    public bool ResetAllocatedStats(int goldCost, out string feedback)
    {
        int invested = TotalAllocatedStatPoints;
        if (invested <= 0)
        {
            feedback = "Chưa có điểm nào đã phân phối để tẩy.";
            return false;
        }
        if (goldCost > 0 && !SpendGold(goldCost))
        {
            feedback = $"Cần {goldCost:N0} G để tẩy điểm (hiện có {fantasiaGold:N0} G).";
            return false;
        }
        allocatedAtk = 0;
        allocatedHp = 0;
        allocatedMp = 0;
        allocatedDex = 0;
        statPoints += invested;
        hp = Mathf.Clamp(hp, 1, MaxHp);
        mp = Mathf.Clamp(mp, 0, MaxMp);
        feedback = goldCost > 0
            ? $"Đã tẩy điểm (-{goldCost:N0} G)! Hoàn lại {invested} điểm cộng."
            : $"Đã tẩy điểm! Hoàn lại {invested} điểm cộng.";
        return true;
    }

    public string EquippedWeaponName => GetEquippedNameOr(equippedWeaponId, "Tay không");
    public string EquippedArmorName => GetEquippedNameOr(equippedArmorId, "Không có");
    public string EquippedShieldName => GetEquippedNameOr(equippedShieldId, "Không có");
    public string EquippedHelmetName => GetEquippedNameOr(equippedHelmetId, "Không có");
    public string EquippedAccessoryName => GetEquippedNameOr(equippedAccessoryId, "Không có");

    private string GetEquippedNameOr(string id, string fallback)
    {
        InventoryItem it = FindItem(id);
        return it != null ? it.displayName : fallback;
    }

    public void SetSkillBuffs(float damageReduction, float blockBonus, float attackMult, bool invulnerable)
    {
        _skillDamageReduction = Mathf.Clamp(damageReduction, 0f, 0.85f);
        _skillBlockBonus = Mathf.Clamp(blockBonus, 0f, 80f);
        _skillAttackMult = Mathf.Max(0.5f, attackMult);
        _skillInvulnerable = invulnerable;
    }

    public bool SpendMp(int cost)
    {
        if (cost <= 0) return true;
        if (mp < cost) return false;
        mp -= cost;
        return true;
    }

    public void RestoreMp(int amount)
    {
        if (amount > 0) mp = Mathf.Clamp(mp + amount, 0, MaxMp);
    }

    public int RollAttackDamage(int rawAttack, out bool isCrit)
    {
        isCrit = UnityEngine.Random.Range(0, 100) < TotalCritChance;
        return isCrit ? Mathf.RoundToInt(rawAttack * 1.65f) : rawAttack;
    }

    private void Awake()
    {
        maxSlots = Mathf.Max(maxSlots, 24);
        if (maxMp < 40) maxMp = 60;
        if (mp <= 0) mp = MaxMp;
        // Auto-attach PlayerSkillSystem25D so SampleScene.unity doesn't require manual wiring
        if (GetComponent<PlayerSkillSystem25D>() == null)
        {
            gameObject.AddComponent<PlayerSkillSystem25D>();
        }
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
                icon = ResolveItemIconFallback("room_key")
            });
        }
        else
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] != null && items[i].icon == null)
                    items[i].icon = ResolveItemIconFallback(items[i].id);
            }
        }
    }

    public bool SpendMoney(int amount)
    {
        if (amount < 0 || money < amount) return false;
        money -= amount;
        if (amount > 0) GameAudioManager25D.PlayCoin();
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
        if (amount > 0) GameAudioManager25D.PlayCoin();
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

    private void Update()
    {
        if (IsDead || GameTitleMenu25D.IsOverlayOpen) return;
        int mMp = MaxMp;
        if (mp < mMp)
        {
            _mpRegenBuffer += Time.deltaTime * 2.2f;
            if (_mpRegenBuffer >= 1f)
            {
                int add = Mathf.FloorToInt(_mpRegenBuffer);
                _mpRegenBuffer -= add;
                mp = Mathf.Clamp(mp + add, 0, mMp);
            }
        }
        else
        {
            _mpRegenBuffer = 0f;
        }
    }

    public int TakeDamage(int rawDamage)
    {
        LastDamageBlocked = false;
        LastDamageDodged = false;
        if (hp <= 0) return 0;
        if (_skillInvulnerable)
        {
            LastDamageBlocked = true;
            GameAudioManager25D.PlayShieldBlock();
            return 0;
        }
        int dodgePct = TotalDodgeChance;
        if (dodgePct > 0 && UnityEngine.Random.Range(0, 100) < dodgePct)
        {
            LastDamageDodged = true;
            GameAudioManager25D.PlayDodge();
            return 0;
        }
        float afterDef = Mathf.Max(1, rawDamage - TotalDefense);
        if (_skillDamageReduction > 0f)
        {
            afterDef *= (1f - _skillDamageReduction);
        }
        int blockPct = TotalBlockChance;
        if (blockPct > 0 && UnityEngine.Random.Range(0, 100) < blockPct)
        {
            LastDamageBlocked = true;
            afterDef *= 0.40f; // Shield block absorbs 60% of remaining damage!
        }
        int dmg = Mathf.Max(1, Mathf.RoundToInt(afterDef));
        hp = Mathf.Clamp(hp - dmg, 0, MaxHp);
        if (LastDamageBlocked) GameAudioManager25D.PlayShieldBlock();
        else GameAudioManager25D.PlayPlayerHurt();
        if (hp <= 0)
        {
            OnPlayerDied?.Invoke();
        }
        return dmg;
    }

    public void ReviveFull()
    {
        hp = MaxHp;
        mp = MaxMp;
        stamina = maxStamina;
        hunger = Mathf.Max(hunger, Mathf.RoundToInt(maxHunger * 0.5f));
    }

    /// <summary>Temporarily overrides baseline stats for fair Online PvP/Co-op matches (restored on leave).</summary>
    public void ApplyOnlineStatsBaseline(int onlineHp, int onlineMp, int onlineAtk, int onlineDef)
    {
        maxHp = Mathf.Max(100, onlineHp);
        maxMp = Mathf.Max(60, onlineMp);
        baseAttack = Mathf.Max(5, onlineAtk);
        baseDefense = Mathf.Max(0, onlineDef);
        hp = MaxHp;
        mp = MaxMp;
        stamina = maxStamina;
        hunger = maxHunger;
        OnEquipmentChanged?.Invoke();
    }

    public void RestoreVitals(int healHp, int restoreStamina, int restoreHunger, int restoreMp = 0)
    {
        hp = Mathf.Clamp(hp + Mathf.Max(0, healHp), 0, MaxHp);
        stamina = Mathf.Clamp(stamina + Mathf.Max(0, restoreStamina), 0, maxStamina);
        hunger = Mathf.Clamp(hunger + Mathf.Max(0, restoreHunger), 0, maxHunger);
        if (restoreMp > 0) mp = Mathf.Clamp(mp + restoreMp, 0, MaxMp);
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
            hp = MaxHp;
            maxMp += 10;
            mp = MaxMp;
            maxStamina += 10;
            stamina = maxStamina;
            baseAttack += 2;
            baseDefense += 1;
            statPoints += StatPointsPerLevel;
            leveledUp = true;
            OnLevelUp?.Invoke(level);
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
        if (newItem.icon == null) newItem.icon = ResolveItemIconFallback(newItem.id);
        InventoryItem existing = FindItem(newItem.id);
        if (existing != null && newItem.category == ItemCategory.Consumable)
        {
            existing.quantity += Mathf.Max(1, newItem.quantity);
            if (existing.icon == null && newItem.icon != null) existing.icon = newItem.icon;
            if (existing.id == quickUseItemId)
            {
                if (existing.icon != null) _quickUseCachedIcon = existing.icon;
                if (!string.IsNullOrEmpty(existing.displayName)) _quickUseCachedName = existing.displayName;
            }
            OnAnyItemAdded?.Invoke(newItem.id, Mathf.Max(1, newItem.quantity));
            return true;
        }
        if (items.Count >= maxSlots) return false;
        items.Add(newItem);
        if (newItem.id == quickUseItemId)
        {
            if (newItem.icon != null) _quickUseCachedIcon = newItem.icon;
            if (!string.IsNullOrEmpty(newItem.displayName)) _quickUseCachedName = newItem.displayName;
        }
        OnAnyItemAdded?.Invoke(newItem.id, Mathf.Max(1, newItem.quantity));
        return true;
    }

    public bool SetQuickUseItem(string itemId)
    {
        if (string.IsNullOrEmpty(itemId))
        {
            quickUseItemId = "";
            _quickUseCachedIcon = null;
            _quickUseCachedName = "";
            OnQuickUseChanged?.Invoke("");
            return true;
        }
        InventoryItem found = FindItem(itemId);
        if (found == null || found.category != ItemCategory.Consumable)
            return false;
        quickUseItemId = found.id;
        _quickUseCachedIcon = found.icon != null ? found.icon : ResolveItemIconFallback(found.id);
        _quickUseCachedName = found.displayName;
        OnQuickUseChanged?.Invoke(quickUseItemId);
        return true;
    }

    public string UseQuickItem()
    {
        return UseQuickItem(out _);
    }

    public string UseQuickItem(out bool consumed)
    {
        consumed = false;
        if (IsDead) return "Bạn đã gục ngã — không thể dùng vật phẩm!";
        if (string.IsNullOrEmpty(quickUseItemId))
            return "Chưa gán vật phẩm nhanh [Z] — mở [I] hoặc ghé Thương nhân Thuốc!";

        int idx = -1;
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i].id == quickUseItemId)
            {
                idx = i;
                break;
            }
        }
        if (idx < 0 || items[idx].quantity <= 0)
            return $"Hết {QuickUseDisplayName}! Mua thêm tại Thương nhân Thuốc.";

        InventoryItem item = items[idx];
        if (item.category != ItemCategory.Consumable)
            return $"{item.displayName} không phải vật phẩm dùng nhanh.";

        bool needsHp = item.healHp > 0 && hp < MaxHp;
        bool needsStam = item.restoreStamina > 0 && stamina < maxStamina;
        bool needsHunger = item.restoreHunger > 0 && hunger < maxHunger;
        if (!needsHp && !needsStam && !needsHunger)
            return $"{item.displayName}: chỉ số đã đầy!";

        _quickUseCachedIcon = item.icon != null ? item.icon : ResolveItemIconFallback(item.id);
        _quickUseCachedName = item.displayName;

        int oldHp = hp;
        int oldStam = stamina;
        int oldHunger = hunger;
        RestoreVitals(item.healHp, item.restoreStamina, item.restoreHunger);

        item.quantity--;
        int left = item.quantity;
        string name = item.displayName;
        if (left <= 0)
        {
            items.RemoveAt(idx);
        }
        consumed = true;

        var parts = new List<string>(3);
        if (hp > oldHp) parts.Add($"+{hp - oldHp} HP");
        if (stamina > oldStam) parts.Add($"+{stamina - oldStam} TL");
        if (hunger > oldHunger) parts.Add($"+{hunger - oldHunger} Đói");
        string deltaText = parts.Count > 0 ? $" ({string.Join(", ", parts)})" : "";
        return left > 0
            ? $"Đã dùng {name}{deltaText}  •  Còn x{left}"
            : $"Đã dùng {name}{deltaText}  •  Đã hết!";
    }

    public string UnequipSlot(ItemCategory slot)
    {
        switch (slot)
        {
            case ItemCategory.Weapon:
                if (string.IsNullOrEmpty(equippedWeaponId)) return null;
                string wn = EquippedWeaponName;
                equippedWeaponId = "";
                OnWeaponChanged?.Invoke("");
                OnEquipmentChanged?.Invoke();
                return $"Đã tháo vũ khí: {wn}";
            case ItemCategory.Armor:
                if (string.IsNullOrEmpty(equippedArmorId)) return null;
                string an = EquippedArmorName;
                equippedArmorId = "";
                hp = Mathf.Clamp(hp, 1, MaxHp);
                mp = Mathf.Clamp(mp, 0, MaxMp);
                OnArmorOutfitChanged?.Invoke("");
                OnEquipmentChanged?.Invoke();
                return $"Đã tháo giáp: {an}";
            case ItemCategory.Shield:
                if (string.IsNullOrEmpty(equippedShieldId)) return null;
                string sn = EquippedShieldName;
                equippedShieldId = "";
                hp = Mathf.Clamp(hp, 1, MaxHp);
                mp = Mathf.Clamp(mp, 0, MaxMp);
                OnShieldChanged?.Invoke("");
                OnEquipmentChanged?.Invoke();
                return $"Đã tháo khiên: {sn}";
            case ItemCategory.Helmet:
                if (string.IsNullOrEmpty(equippedHelmetId)) return null;
                string hn = EquippedHelmetName;
                equippedHelmetId = "";
                hp = Mathf.Clamp(hp, 1, MaxHp);
                mp = Mathf.Clamp(mp, 0, MaxMp);
                OnEquipmentChanged?.Invoke();
                return $"Đã tháo mũ giáp: {hn}";
            case ItemCategory.Accessory:
                if (string.IsNullOrEmpty(equippedAccessoryId)) return null;
                string acn = EquippedAccessoryName;
                equippedAccessoryId = "";
                hp = Mathf.Clamp(hp, 1, MaxHp);
                mp = Mathf.Clamp(mp, 0, MaxMp);
                OnEquipmentChanged?.Invoke();
                return $"Đã tháo trang sức: {acn}";
            default:
                return null;
        }
    }

    public string UseOrEquipItem(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= items.Count) return null;
        InventoryItem item = items[slotIndex];

        if (item.category == ItemCategory.Weapon ||
            item.category == ItemCategory.Armor ||
            item.category == ItemCategory.Shield ||
            item.category == ItemCategory.Helmet ||
            item.category == ItemCategory.Accessory)
        {
            if (GetEquippedId(item.category) == item.id)
            {
                return UnequipSlot(item.category);
            }

            switch (item.category)
            {
                case ItemCategory.Weapon:
                    equippedWeaponId = item.id;
                    OnWeaponChanged?.Invoke(equippedWeaponId);
                    break;
                case ItemCategory.Armor:
                    equippedArmorId = item.id;
                    OnArmorOutfitChanged?.Invoke(item.outfitId ?? "");
                    break;
                case ItemCategory.Shield:
                    equippedShieldId = item.id;
                    OnShieldChanged?.Invoke(equippedShieldId);
                    break;
                case ItemCategory.Helmet:
                    equippedHelmetId = item.id;
                    break;
                case ItemCategory.Accessory:
                    equippedAccessoryId = item.id;
                    break;
            }
            hp = Mathf.Clamp(hp + Mathf.Max(0, item.maxHpBonus), 1, MaxHp);
            mp = Mathf.Clamp(mp + Mathf.Max(0, item.maxMpBonus), 0, MaxMp);
            OnEquipmentChanged?.Invoke();

            string summary = EquipmentCatalog25D.FormatStatSummary(
                item.attackBonus, item.defenseBonus, item.maxHpBonus, item.maxMpBonus,
                item.blockChanceBonus, item.critChanceBonus, item.moveSpeedBonus);
            string suffix = !string.IsNullOrEmpty(summary) ? $" ({summary})" : "";
            return $"Đã trang bị {EquipmentCatalog25D.GetCategoryLabel(item.category).ToLower()}: {item.displayName}{suffix}";
        }

        if (item.category == ItemCategory.Consumable)
        {
            RestoreVitals(item.healHp, item.restoreStamina, item.restoreHunger);
            bool isDrink = item.id != null && (item.id.Contains("potion") || item.id.Contains("coffee") || item.id.Contains("water") || item.id.Contains("drink") || item.id.Contains("dew") || item.id.Contains("cocktail"));
            if (isDrink) GameAudioManager25D.PlayDrinkPotion();
            else GameAudioManager25D.PlayEatFood();
            item.quantity--;
            string msg = $"Đã dùng: {item.displayName}";
            if (item.quantity <= 0)
            {
                if (item.id == quickUseItemId)
                {
                    _quickUseCachedIcon = item.icon != null ? item.icon : ResolveItemIconFallback(item.id);
                    _quickUseCachedName = item.displayName;
                }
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
        public int maxMpBonus;
        public int blockChanceBonus;
        public int critChanceBonus;
        public int moveSpeedBonus;
        public int rarity;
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
        public int mp;
        public int maxMp;
        public int stamina;
        public int maxStamina;
        public int hunger;
        public int maxHunger;
        public int baseAttack;
        public int baseDefense;
        public int statPoints;
        public int allocatedAtk;
        public int allocatedHp;
        public int allocatedMp;
        public int allocatedDex;
        public int money;
        public int fantasiaGold;
        public string equippedWeaponId;
        public string equippedArmorId;
        public string equippedShieldId;
        public string equippedHelmetId;
        public string equippedAccessoryId;
        public string quickUseItemId;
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
            mp = mp,
            maxMp = maxMp,
            stamina = stamina,
            maxStamina = maxStamina,
            hunger = hunger,
            maxHunger = maxHunger,
            baseAttack = baseAttack,
            baseDefense = baseDefense,
            statPoints = statPoints,
            allocatedAtk = allocatedAtk,
            allocatedHp = allocatedHp,
            allocatedMp = allocatedMp,
            allocatedDex = allocatedDex,
            money = money,
            fantasiaGold = fantasiaGold,
            equippedWeaponId = equippedWeaponId,
            equippedArmorId = equippedArmorId,
            equippedShieldId = equippedShieldId,
            equippedHelmetId = equippedHelmetId,
            equippedAccessoryId = equippedAccessoryId,
            quickUseItemId = quickUseItemId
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
                maxMpBonus = it.maxMpBonus,
                blockChanceBonus = it.blockChanceBonus,
                critChanceBonus = it.critChanceBonus,
                moveSpeedBonus = it.moveSpeedBonus,
                rarity = it.rarity,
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
        maxSlots = Mathf.Max(maxSlots, 24);
        maxHp = Mathf.Max(10, data.maxHp);
        hp = Mathf.Clamp(data.hp, 1, maxHp);
        maxMp = data.maxMp > 0 ? Mathf.Max(20, data.maxMp) : 60 + (level - 1) * 10;
        mp = data.maxMp > 0 ? Mathf.Clamp(data.mp, 0, maxMp) : maxMp;
        maxStamina = Mathf.Max(10, data.maxStamina);
        stamina = Mathf.Clamp(data.stamina, 0, maxStamina);
        maxHunger = Mathf.Max(10, data.maxHunger);
        hunger = Mathf.Clamp(data.hunger, 0, maxHunger);
        baseAttack = Mathf.Max(1, data.baseAttack);
        baseDefense = Mathf.Max(0, data.baseDefense);
        allocatedAtk = Mathf.Max(0, data.allocatedAtk);
        allocatedHp = Mathf.Max(0, data.allocatedHp);
        allocatedMp = Mathf.Max(0, data.allocatedMp);
        allocatedDex = Mathf.Max(0, data.allocatedDex);
        int invested = allocatedAtk + allocatedHp + allocatedMp + allocatedDex;
        if (data.statPoints == 0 && invested == 0 && level > 1)
            statPoints = (level - 1) * StatPointsPerLevel; // Retroactive grant for older saves
        else
            statPoints = Mathf.Max(0, data.statPoints);
        money = Mathf.Max(0, data.money);
        fantasiaGold = Mathf.Max(0, data.fantasiaGold);
        equippedWeaponId = data.equippedWeaponId ?? "";
        equippedArmorId = data.equippedArmorId ?? "";
        equippedShieldId = data.equippedShieldId ?? "";
        equippedHelmetId = data.equippedHelmetId ?? "";
        equippedAccessoryId = data.equippedAccessoryId ?? "";
        quickUseItemId = data.quickUseItemId ?? "";
        _quickUseCachedIcon = null;
        _quickUseCachedName = "";

        items.Clear();
        if (data.items != null)
        {
            for (int i = 0; i < data.items.Count; i++)
            {
                SavedItemRecord rec = data.items[i];
                if (rec == null || string.IsNullOrEmpty(rec.id)) continue;
                iconsById.TryGetValue(rec.id, out Texture2D iconTex);
                if (iconTex == null) iconTex = ResolveItemIconFallback(rec.id);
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
                    maxMpBonus = rec.maxMpBonus,
                    blockChanceBonus = rec.blockChanceBonus,
                    critChanceBonus = rec.critChanceBonus,
                    moveSpeedBonus = rec.moveSpeedBonus,
                    rarity = rec.rarity,
                    outfitId = rec.outfitId,
                    healHp = rec.healHp,
                    restoreStamina = rec.restoreStamina,
                    restoreHunger = rec.restoreHunger,
                    icon = iconTex
                });
            }
        }
        hp = Mathf.Clamp(hp, 1, MaxHp);
        mp = Mathf.Clamp(mp, 0, MaxMp);
        InventoryItem eqArmor = FindItem(equippedArmorId);
        InventoryItem quItem = FindItem(quickUseItemId);
        if (quItem != null)
        {
            _quickUseCachedIcon = quItem.icon != null ? quItem.icon : ResolveItemIconFallback(quItem.id);
            _quickUseCachedName = quItem.displayName;
        }
        OnWeaponChanged?.Invoke(equippedWeaponId);
        OnArmorOutfitChanged?.Invoke(eqArmor != null ? (eqArmor.outfitId ?? "") : "");
        OnShieldChanged?.Invoke(equippedShieldId);
        OnEquipmentChanged?.Invoke();
        OnQuickUseChanged?.Invoke(quickUseItemId);
    }

    public static Texture2D ResolveItemIconFallback(string itemId)
    {
        if (itemId == "room_key")
            return Resources.Load<Texture2D>("Items/RoomKey_Icon");
        return EquipmentCatalog25D.LoadIcon(itemId);
    }

    public void ResetForNewGame()
    {
        level = 1;
        exp = 20;
        expToNext = 100;
        maxHp = 100;
        hp = 100;
        maxMp = 60;
        mp = 60;
        maxStamina = 100;
        stamina = 100;
        maxHunger = 100;
        hunger = 85;
        baseAttack = 5;
        baseDefense = 4;
        statPoints = 0;
        allocatedAtk = 0;
        allocatedHp = 0;
        allocatedMp = 0;
        allocatedDex = 0;
        money = 5000000;
        fantasiaGold = 0;
        maxSlots = Mathf.Max(maxSlots, 24);
        equippedWeaponId = "";
        equippedArmorId = "";
        equippedShieldId = "";
        equippedHelmetId = "";
        equippedAccessoryId = "";
        quickUseItemId = "";
        _quickUseCachedIcon = null;
        _quickUseCachedName = "";
        _skillDamageReduction = 0f;
        _skillBlockBonus = 0f;
        _skillAttackMult = 1f;
        _skillInvulnerable = false;
        _titleAtkBonus = 0;
        _titleDefBonus = 0;
        _titleMaxHpBonus = 0;
        _titleMaxMpBonus = 0;
        _titleBlockBonus = 0;
        _titleCritBonus = 0;
        _titleDodgeBonus = 0;
        _titleSpeedBonus = 0;
        OnWeaponChanged?.Invoke("");
        OnArmorOutfitChanged?.Invoke("");
        OnShieldChanged?.Invoke("");
        OnEquipmentChanged?.Invoke();
        OnQuickUseChanged?.Invoke("");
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
            icon = ResolveItemIconFallback("room_key")
        });
    }
}
