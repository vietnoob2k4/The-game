using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Data-driven Achievement &amp; Equippable Title system for Fantasia Chronicles.
/// Self-bootstraps via RuntimeInitializeOnLoadMethod (zero scene edits required):
/// - Loads AchievementDef JSON files from Assets/Resources/Achievements/ automatically.
/// - Subscribes to combat, boss, duel, exploration, NPC, friendship, quest, garden, shop,
///   gold, inventory &amp; level events and tracks lifetime counters per save slot.
/// - Awards claimable EXP / Gold / VND rewards + equippable Titles with real passive stat bonuses.
/// - Displays animated top-center unlock banners + responsive [U] Achievement modal (also
///   embeddable inside GameArchiveUI25D and accessible from Pause Menu &amp; Character modal).
/// </summary>
[DisallowMultipleComponent]
public class AchievementManager25D : MonoBehaviour
{
    private const string ResourceFolder = "Achievements";
    private const float BannerDuration = 3.9f;
    private const float SyncInterval = 0.75f;

    public static AchievementManager25D Instance { get; private set; }
    public static event Action<AchievementDef> OnAchievementUnlocked;

    [SerializeField] private PlayerInventoryStatus25D inventory;
    [SerializeField] private ZoneTransitionManager25D zoneManager;
    [SerializeField] private GameSaveSystem25D saveSystem;
    [SerializeField] private GameHUD25D hud;

    private readonly List<AchievementDef> _catalog = new List<AchievementDef>();
    private readonly Dictionary<string, AchievementDef> _catalogById = new Dictionary<string, AchievementDef>();
    private readonly Dictionary<string, AchievementProgressRecord> _records = new Dictionary<string, AchievementProgressRecord>();
    private readonly HashSet<string> _talkedNpcIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _visitedZones = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    private string _equippedTitleAchId = "";
    private int _totalEnemiesDefeated;
    private int _totalBossesDefeated;
    private int _totalDuelsWon;
    private int _totalItemsBought;
    private int _totalCropsHarvested;
    private int _totalGoldExchanged;
    private int _totalEquipmentBought;

    private bool _subscribedZone;
    private bool _subscribedInv;
    private float _syncTimer;

    // UI state
    private bool _panelOpen;
    private int _categoryFilter; // 0 = Tất cả, 1..6 = AchievementCategory + 1
    private int _statusFilter;   // 0 = Tất cả, 1 = Chưa nhận, 2 = Đã mở, 3 = Chưa mở
    private string _searchText = "";
    private Vector2 _scroll;
    private Vector2 _embeddedScroll;

    // Banner queue
    private readonly Queue<AchievementDef> _bannerQueue = new Queue<AchievementDef>();
    private AchievementDef _activeBanner;
    private float _bannerTimer;

    // Cached IMGUI textures & styles
    private Texture2D _texDim, _texPanel, _texHeader, _texCard, _texCardSel, _texCardDone;
    private Texture2D _texBorder, _texGold, _texGoldDim, _texCyan, _texGreen, _texSilver, _texBronze, _texPlatinum;
    private Texture2D _texTrack, _texFillGold, _texFillGreen, _texFillCyan;
    private Texture2D _texBtn, _texBtnHover, _texBtnGold, _texBtnGoldHover, _texBtnGreen, _texBtnGreenHover;
    private Texture2D _texBannerBg, _texBadgeBg;

    // Procedural category icons
    private Texture2D _iconTrophy, _iconLocked;
    private readonly Dictionary<AchievementCategory, Texture2D> _categoryIcons = new Dictionary<AchievementCategory, Texture2D>();

    private GUIStyle _titleStyle, _subStyle, _tabStyle, _tabSelStyle, _pillStyle, _pillSelStyle;
    private GUIStyle _cardTitleStyle, _cardDescStyle, _rewardStyle, _metaStyle, _statValStyle, _statLblStyle;
    private GUIStyle _btnStyle, _btnGoldStyle, _btnGreenStyle, _rarityStyle, _searchStyle;
    private GUIStyle _bannerEyebrowStyle, _bannerTitleStyle, _bannerSubStyle, _progressBarStyle;

    public bool IsPanelOpen => _panelOpen;
    public int TotalCount => _catalog.Count;

    public int UnlockedCount
    {
        get
        {
            int cnt = 0;
            for (int i = 0; i < _catalog.Count; i++)
                if (IsUnlocked(_catalog[i].id)) cnt++;
            return cnt;
        }
    }

    public int UnclaimedCount
    {
        get
        {
            int cnt = 0;
            for (int i = 0; i < _catalog.Count; i++)
            {
                AchievementDef d = _catalog[i];
                if (_records.TryGetValue(d.id, out AchievementProgressRecord r) && r.unlocked && !r.claimed)
                    cnt++;
            }
            return cnt;
        }
    }

    public int EarnedPoints
    {
        get
        {
            int pts = 0;
            for (int i = 0; i < _catalog.Count; i++)
                if (IsUnlocked(_catalog[i].id))
                    pts += AchievementEnumUtil.GetPoints(AchievementEnumUtil.ParseRarity(_catalog[i].rarity));
            return pts;
        }
    }

    public int MaxPoints
    {
        get
        {
            int pts = 0;
            for (int i = 0; i < _catalog.Count; i++)
                pts += AchievementEnumUtil.GetPoints(AchievementEnumUtil.ParseRarity(_catalog[i].rarity));
            return pts;
        }
    }

    public string EquippedTitleLabel
    {
        get
        {
            if (string.IsNullOrEmpty(_equippedTitleAchId)) return "";
            if (_catalogById.TryGetValue(_equippedTitleAchId, out AchievementDef d) && d.reward != null && d.reward.HasTitle)
                return d.reward.equipTitle;
            return "";
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        EnsureInstance();
    }

    public static AchievementManager25D EnsureInstance()
    {
        if (Instance != null) return Instance;
        AchievementManager25D existing = FindAnyObjectByType<AchievementManager25D>(FindObjectsInactive.Include);
        if (existing != null)
        {
            Instance = existing;
            return Instance;
        }
        GameObject go = new GameObject("AchievementManager25D");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<AchievementManager25D>();
        return Instance;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        LoadCatalogFromResources();
        ResolveReferences();
        SubscribeEvents();
        BuildTextures();
        BuildIcons();
        SyncFromLiveState(announce: false);
    }

    private void OnDestroy()
    {
        if (_panelOpen && hud != null) hud.SetExternalPanelOpen(false);
        UnsubscribeEvents();
        if (Instance == this) Instance = null;

        DestroyTex(_texDim); DestroyTex(_texPanel); DestroyTex(_texHeader);
        DestroyTex(_texCard); DestroyTex(_texCardSel); DestroyTex(_texCardDone);
        DestroyTex(_texBorder); DestroyTex(_texGold); DestroyTex(_texGoldDim);
        DestroyTex(_texCyan); DestroyTex(_texGreen); DestroyTex(_texSilver);
        DestroyTex(_texBronze); DestroyTex(_texPlatinum);
        DestroyTex(_texTrack); DestroyTex(_texFillGold); DestroyTex(_texFillGreen); DestroyTex(_texFillCyan);
        DestroyTex(_texBtn); DestroyTex(_texBtnHover); DestroyTex(_texBtnGold); DestroyTex(_texBtnGoldHover);
        DestroyTex(_texBtnGreen); DestroyTex(_texBtnGreenHover);
        DestroyTex(_texBannerBg); DestroyTex(_texBadgeBg);
        DestroyTex(_iconTrophy); DestroyTex(_iconLocked);
        foreach (var kv in _categoryIcons) DestroyTex(kv.Value);
        _categoryIcons.Clear();
    }

    private void ResolveReferences()
    {
        if (inventory == null) inventory = FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        if (zoneManager == null) zoneManager = FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        if (saveSystem == null) saveSystem = FindAnyObjectByType<GameSaveSystem25D>(FindObjectsInactive.Include);
        if (hud == null) hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);

        if (!_subscribedZone && zoneManager != null)
        {
            zoneManager.OnZoneEntered += HandleZoneEntered;
            _subscribedZone = true;
        }
        if (!_subscribedInv && inventory != null)
        {
            inventory.OnLevelUp += HandleLevelUp;
            inventory.OnEquipmentChanged += HandleEquipmentChanged;
            _subscribedInv = true;
            ApplyActiveTitleBonuses();
        }
    }

    private void SubscribeEvents()
    {
        WolfEnemy25D.OnAnyEnemyDefeated += HandleEnemyDefeated;
        CompanionNPC25D.OnAnyDuelWon += HandleDuelWon;
        ArenaGladiatorDuelist25D.OnAnyArenaVictory += HandleArenaVictory;
        CompanionNPC25D.OnAnyCompanionRecruited += HandleCompanionRecruited;
        NPCDrawer25D.OnAnyDrawerOpened += HandleDrawerOpened;
        FriendshipSystem25D.OnAnyFriendAdded += HandleFriendAdded;
        FriendshipSystem25D.OnAnyAffectionChanged += HandleAffectionChanged;
        StoryQuestManager25D.OnQuestCompleted += HandleQuestCompleted;
        KnifePickup25D.OnAnyKnifeCollected += HandleKnifeCollected;
        PlayerInventoryStatus25D.OnAnyItemAdded += HandleItemAdded;
        ShopNPC25D.OnAnyItemPurchased += HandleShopItemPurchased;
        GoldShopNPC25D.OnAnyGoldPurchased += HandleGoldPurchased;
        FantasiaGardenMap25D.OnAnyCropHarvested += HandleCropHarvested;
    }

    private void UnsubscribeEvents()
    {
        WolfEnemy25D.OnAnyEnemyDefeated -= HandleEnemyDefeated;
        CompanionNPC25D.OnAnyDuelWon -= HandleDuelWon;
        ArenaGladiatorDuelist25D.OnAnyArenaVictory -= HandleArenaVictory;
        CompanionNPC25D.OnAnyCompanionRecruited -= HandleCompanionRecruited;
        NPCDrawer25D.OnAnyDrawerOpened -= HandleDrawerOpened;
        FriendshipSystem25D.OnAnyFriendAdded -= HandleFriendAdded;
        FriendshipSystem25D.OnAnyAffectionChanged -= HandleAffectionChanged;
        StoryQuestManager25D.OnQuestCompleted -= HandleQuestCompleted;
        KnifePickup25D.OnAnyKnifeCollected -= HandleKnifeCollected;
        PlayerInventoryStatus25D.OnAnyItemAdded -= HandleItemAdded;
        ShopNPC25D.OnAnyItemPurchased -= HandleShopItemPurchased;
        GoldShopNPC25D.OnAnyGoldPurchased -= HandleGoldPurchased;
        FantasiaGardenMap25D.OnAnyCropHarvested -= HandleCropHarvested;
        if (_subscribedZone && zoneManager != null) zoneManager.OnZoneEntered -= HandleZoneEntered;
        if (_subscribedInv && inventory != null)
        {
            inventory.OnLevelUp -= HandleLevelUp;
            inventory.OnEquipmentChanged -= HandleEquipmentChanged;
        }
        _subscribedZone = false;
        _subscribedInv = false;
    }

    // ==================== CATALOG LOADING ====================

    private void LoadCatalogFromResources()
    {
        _catalog.Clear();
        _catalogById.Clear();

        TextAsset[] assets = Resources.LoadAll<TextAsset>(ResourceFolder);
        if (assets != null)
        {
            for (int i = 0; i < assets.Length; i++)
            {
                TextAsset ta = assets[i];
                if (ta == null || string.IsNullOrWhiteSpace(ta.text)) continue;
                ParseAchievementAsset(ta.text, ta.name);
            }
        }
        SortCatalog();
    }

    private void ParseAchievementAsset(string json, string sourceName)
    {
        try
        {
            string trimmed = json.Trim();
            if (trimmed.Contains("\"achievements\""))
            {
                AchievementPack pack = JsonUtility.FromJson<AchievementPack>(trimmed);
                if (pack != null && pack.achievements != null && pack.achievements.Length > 0)
                {
                    for (int i = 0; i < pack.achievements.Length; i++)
                        RegisterCatalogEntry(pack.achievements[i]);
                    return;
                }
            }
            AchievementDef single = JsonUtility.FromJson<AchievementDef>(trimmed);
            if (single != null && !string.IsNullOrEmpty(single.id))
                RegisterCatalogEntry(single);
            else
                Debug.LogWarning($"[AchievementManager25D] Bỏ qua file thành tựu thiếu 'id': {sourceName}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[AchievementManager25D] Lỗi parse JSON thành tựu '{sourceName}': {ex.Message}");
        }
    }

    private void RegisterCatalogEntry(AchievementDef def)
    {
        if (def == null || string.IsNullOrEmpty(def.id)) return;
        if (_catalogById.ContainsKey(def.id))
        {
            for (int i = 0; i < _catalog.Count; i++)
            {
                if (_catalog[i].id == def.id) { _catalog[i] = def; break; }
            }
        }
        else
        {
            _catalog.Add(def);
        }
        _catalogById[def.id] = def;
    }

    private void SortCatalog()
    {
        _catalog.Sort((a, b) =>
        {
            int cmp = a.sortOrder.CompareTo(b.sortOrder);
            return cmp != 0 ? cmp : string.Compare(a.id, b.id, StringComparison.Ordinal);
        });
    }

    // ==================== EVENT HANDLERS ====================

    private bool ShouldAnnounce => !GameTitleMenu25D.IsOverlayOpen && (saveSystem == null || !saveSystem.IsSuppressingAutoSave);

    private void HandleEnemyDefeated(string goName, string enemyName, bool isBoss)
    {
        _totalEnemiesDefeated++;
        ReportTrigger(AchievementTrigger.KillEnemy, "*", _totalEnemiesDefeated, null, ShouldAnnounce);
        ReportTrigger(AchievementTrigger.KillEnemy, goName, 1, enemyName, ShouldAnnounce);
        if (isBoss)
        {
            _totalBossesDefeated++;
            ReportTrigger(AchievementTrigger.KillBoss, goName, 1, enemyName, ShouldAnnounce);
            ReportTrigger(AchievementTrigger.KillBoss, "*", _totalBossesDefeated, null, ShouldAnnounce);
        }
    }

    private void HandleDuelWon(string goName, string npcName)
    {
        _totalDuelsWon++;
        ReportTrigger(AchievementTrigger.WinDuel, "*", _totalDuelsWon, npcName, ShouldAnnounce);
    }

    private void HandleArenaVictory(string fighterId, string fighterName)
    {
        _totalDuelsWon++;
        ReportTrigger(AchievementTrigger.WinDuel, "*", _totalDuelsWon, fighterName, ShouldAnnounce);
    }

    private void HandleCompanionRecruited(string goName, string npcName)
    {
        SyncCompanions(ShouldAnnounce);
    }

    private void HandleZoneEntered(ZoneTransitionManager25D.ActiveZone zone)
    {
        string zName = zone.ToString();
        _visitedZones.Add(zName);
        ReportTrigger(AchievementTrigger.VisitZone, zName, 1, ZoneTransitionManager25D.GetZoneDisplayName(zone), ShouldAnnounce);
        ReportTrigger(AchievementTrigger.VisitZoneCount, "*", _visitedZones.Count, null, ShouldAnnounce);
    }

    private void HandleDrawerOpened(UnityEngine.Object owner, string npcName)
    {
        string key = owner != null ? owner.name : npcName;
        if (!string.IsNullOrEmpty(key))
        {
            _talkedNpcIds.Add(key);
            ReportTrigger(AchievementTrigger.TalkNpc, key, 1, npcName, ShouldAnnounce);
            ReportTrigger(AchievementTrigger.TalkUniqueNpcCount, "*", _talkedNpcIds.Count, null, ShouldAnnounce);
        }
    }

    private void HandleFriendAdded(string npcId, string displayName)
    {
        int cnt = FriendshipSystem25D.Instance != null ? FriendshipSystem25D.Instance.Friends.Count : 1;
        ReportTrigger(AchievementTrigger.AddFriend, "*", cnt, displayName, ShouldAnnounce);
    }

    private void HandleAffectionChanged(string npcId, int newValue)
    {
        ReportTrigger(AchievementTrigger.ReachAffection, npcId, newValue, null, ShouldAnnounce);
    }

    private void HandleQuestCompleted(QuestDef quest)
    {
        if (quest == null || string.IsNullOrEmpty(quest.id)) return;
        ReportTrigger(AchievementTrigger.CompleteQuest, quest.id, 1, quest.title, ShouldAnnounce);
    }

    private void HandleKnifeCollected()
    {
        ReportTrigger(AchievementTrigger.CollectItem, "knife", 1, "Dao bếp", ShouldAnnounce);
    }

    private void HandleItemAdded(string itemId, int qty)
    {
        if (string.IsNullOrEmpty(itemId)) return;
        ReportTrigger(AchievementTrigger.CollectItem, itemId, qty, null, ShouldAnnounce);
    }

    private void HandleShopItemPurchased(ShopNPC25D.ShopItem item)
    {
        _totalItemsBought++;
        ReportTrigger(AchievementTrigger.BuyItem, "*", _totalItemsBought, item != null ? item.displayName : null, ShouldAnnounce);
    }

    private void HandleGoldPurchased(int goldAmount)
    {
        if (goldAmount <= 0) return;
        _totalGoldExchanged += goldAmount;
        ReportTrigger(AchievementTrigger.ExchangeGold, "*", _totalGoldExchanged, null, ShouldAnnounce);
        if (inventory != null)
            ReportTrigger(AchievementTrigger.ReachGold, "*", inventory.FantasiaGold, null, ShouldAnnounce);
    }

    private void HandleCropHarvested(string itemId, int qty)
    {
        _totalCropsHarvested += Mathf.Max(1, qty);
        ReportTrigger(AchievementTrigger.HarvestCrop, "*", _totalCropsHarvested, null, ShouldAnnounce);
    }

    private void HandleLevelUp(int newLevel)
    {
        ReportTrigger(AchievementTrigger.ReachLevel, "*", newLevel, null, ShouldAnnounce);
    }

    private void HandleEquipmentChanged()
    {
        SyncEquipment(ShouldAnnounce);
    }

    /// <summary>Public hook for future features (e.g. blacksmith crafting, custom events).</summary>
    public void ReportEquipmentBought(string itemId = "*")
    {
        _totalEquipmentBought++;
        ReportTrigger(AchievementTrigger.BuyEquipment, itemId, _totalEquipmentBought, null, ShouldAnnounce);
    }

    public void ReportCustomFlag(string flagId, int amount = 1)
    {
        ReportTrigger(AchievementTrigger.CustomFlag, flagId, amount, null, ShouldAnnounce);
    }

    // ==================== CORE PROGRESS ENGINE ====================

    private AchievementProgressRecord EnsureRecord(string id)
    {
        if (!_records.TryGetValue(id, out AchievementProgressRecord rec))
        {
            rec = new AchievementProgressRecord { achievementId = id };
            _records[id] = rec;
        }
        return rec;
    }

    public bool IsUnlocked(string achievementId)
    {
        return _records.TryGetValue(achievementId, out AchievementProgressRecord r) && r.unlocked;
    }

    private void ReportTrigger(AchievementTrigger trig, string targetId, int amount, string displayName, bool announce)
    {
        if (amount <= 0) return;

        for (int i = 0; i < _catalog.Count; i++)
        {
            AchievementDef d = _catalog[i];
            if (AchievementEnumUtil.ParseTrigger(d.trigger) != trig) continue;
            if (!AchievementEnumUtil.MatchesTarget(d.targetId, targetId, displayName)) continue;

            AchievementProgressRecord rec = EnsureRecord(d.id);
            if (rec.unlocked) continue;

            int req = Mathf.Max(1, d.targetCount);
            int nextVal;
            if (d.countIsThreshold)
            {
                nextVal = Mathf.Max(rec.currentCount, amount);
            }
            else if (trig == AchievementTrigger.KillEnemy && d.targetId == "*" && targetId == "*")
            {
                nextVal = Mathf.Max(rec.currentCount, amount);
            }
            else if (trig == AchievementTrigger.KillBoss && d.targetId == "*" && targetId == "*")
            {
                nextVal = Mathf.Max(rec.currentCount, amount);
            }
            else
            {
                // Avoid double-incrementing wildcard threshold-like counters when specific ID call arrives
                if ((trig == AchievementTrigger.KillEnemy || trig == AchievementTrigger.KillBoss) && d.targetId == "*" && targetId != "*")
                    continue;
                nextVal = rec.currentCount + amount;
            }

            if (nextVal != rec.currentCount)
                rec.currentCount = Mathf.Min(req, nextVal);

            if (rec.currentCount >= req && !rec.unlocked)
            {
                rec.unlocked = true;
                rec.unlockedAtDisplay = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
                OnAchievementUnlocked?.Invoke(d);
                if (announce)
                {
                    _bannerQueue.Enqueue(d);
                    GameAudioManager25D.PlayAchievementUnlocked();
                }
            }
        }
    }

    public void SyncFromLiveState(bool announce)
    {
        ResolveReferences();

        if (inventory != null)
        {
            ReportTrigger(AchievementTrigger.ReachLevel, "*", inventory.Level, null, announce);
            ReportTrigger(AchievementTrigger.ReachGold, "*", inventory.FantasiaGold, null, announce);
            if (inventory.FindItem("knife") != null)
                ReportTrigger(AchievementTrigger.CollectItem, "knife", 1, "Dao bếp", announce);
            SyncEquipment(announce);

            PlayerSkillSystem25D sk = inventory.GetComponent<PlayerSkillSystem25D>();
            if (sk != null)
            {
                int unlockedSkills = 0;
                for (int i = 0; i < PlayerSkillSystem25D.SkillDefs.Length; i++)
                {
                    if (sk.GetSkillLevel(PlayerSkillSystem25D.SkillDefs[i].id) > 0) unlockedSkills++;
                }
                ReportTrigger(AchievementTrigger.UnlockSkillCount, "*", unlockedSkills, null, announce);
            }
        }

        if (saveSystem != null)
        {
            foreach (ZoneTransitionManager25D.ActiveZone z in Enum.GetValues(typeof(ZoneTransitionManager25D.ActiveZone)))
            {
                if (saveSystem.HasVisitedZone(z))
                {
                    string zn = z.ToString();
                    _visitedZones.Add(zn);
                    ReportTrigger(AchievementTrigger.VisitZone, zn, 1, null, announce);
                }
            }
            if (_visitedZones.Count > 0)
                ReportTrigger(AchievementTrigger.VisitZoneCount, "*", _visitedZones.Count, null, announce);

            int minutes = Mathf.FloorToInt(saveSystem.PlaytimeSeconds / 60f);
            if (minutes > 0)
                ReportTrigger(AchievementTrigger.ReachPlaytimeMinutes, "*", minutes, null, announce);
        }

        if (zoneManager != null)
        {
            string cur = zoneManager.CurrentZone.ToString();
            _visitedZones.Add(cur);
            ReportTrigger(AchievementTrigger.VisitZone, cur, 1, null, announce);
            ReportTrigger(AchievementTrigger.VisitZoneCount, "*", _visitedZones.Count, null, announce);
        }

        SyncCompanions(announce);

        if (FriendshipSystem25D.Instance != null)
        {
            var friends = FriendshipSystem25D.Instance.Friends;
            if (friends != null && friends.Count > 0)
            {
                ReportTrigger(AchievementTrigger.AddFriend, "*", friends.Count, null, announce);
                int maxAff = 0;
                for (int i = 0; i < friends.Count; i++)
                {
                    if (friends[i] != null && friends[i].affection > maxAff)
                        maxAff = friends[i].affection;
                }
                if (maxAff > 0)
                    ReportTrigger(AchievementTrigger.ReachAffection, "*", maxAff, null, announce);
            }
        }

        if (StoryQuestManager25D.Instance != null)
        {
            var quests = StoryQuestManager25D.Instance.AllQuests;
            for (int i = 0; i < quests.Count; i++)
            {
                if (StoryQuestManager25D.Instance.IsQuestCompleted(quests[i].id))
                    ReportTrigger(AchievementTrigger.CompleteQuest, quests[i].id, 1, quests[i].title, announce);
            }
        }

        // Lifetime counters persisted across loads
        if (_totalEnemiesDefeated > 0) ReportTrigger(AchievementTrigger.KillEnemy, "*", _totalEnemiesDefeated, null, announce);
        if (_totalBossesDefeated > 0) ReportTrigger(AchievementTrigger.KillBoss, "*", _totalBossesDefeated, null, announce);
        if (_totalDuelsWon > 0) ReportTrigger(AchievementTrigger.WinDuel, "*", _totalDuelsWon, null, announce);
        if (_totalItemsBought > 0) ReportTrigger(AchievementTrigger.BuyItem, "*", _totalItemsBought, null, announce);
        if (_totalCropsHarvested > 0) ReportTrigger(AchievementTrigger.HarvestCrop, "*", _totalCropsHarvested, null, announce);
        if (_totalGoldExchanged > 0) ReportTrigger(AchievementTrigger.ExchangeGold, "*", _totalGoldExchanged, null, announce);
        if (_talkedNpcIds.Count > 0) ReportTrigger(AchievementTrigger.TalkUniqueNpcCount, "*", _talkedNpcIds.Count, null, announce);
    }

    private void SyncEquipment(bool announce)
    {
        if (inventory == null) return;
        int slots = 0;
        if (inventory.HasEquippedWeapon) slots++;
        if (inventory.HasEquippedArmor) slots++;
        if (inventory.HasEquippedShield) slots++;
        if (inventory.HasEquippedHelmet) slots++;
        if (inventory.HasEquippedAccessory) slots++;
        if (slots > 0)
            ReportTrigger(AchievementTrigger.EquipFullSet, "*", slots, null, announce);
    }

    private void SyncCompanions(bool announce)
    {
        CompanionNPC25D[] all = FindObjectsByType<CompanionNPC25D>(FindObjectsInactive.Include);
        int recruited = 0;
        int duelsWon = 0;
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] == null) continue;
            if (all[i].IsRecruited) recruited++;
            if (all[i].IsDuelWon) duelsWon++;
        }
        if (recruited > 0)
            ReportTrigger(AchievementTrigger.RecruitCompanion, "*", recruited, null, announce);
        if (duelsWon > _totalDuelsWon)
        {
            _totalDuelsWon = duelsWon;
            ReportTrigger(AchievementTrigger.WinDuel, "*", _totalDuelsWon, null, announce);
        }
    }

    // ==================== CLAIMING & TITLES ====================

    public bool TryClaimReward(string achievementId, out string feedback)
    {
        if (!_catalogById.TryGetValue(achievementId, out AchievementDef d))
        {
            feedback = "Không tìm thấy thành tựu.";
            return false;
        }
        AchievementProgressRecord rec = EnsureRecord(d.id);
        if (!rec.unlocked)
        {
            feedback = "Thành tựu chưa được mở khóa.";
            return false;
        }
        if (rec.claimed)
        {
            feedback = "Bạn đã nhận phần thưởng thành tựu này rồi.";
            return false;
        }

        rec.claimed = true;
        ResolveReferences();
        AchievementRewardDef r = d.reward;
        if (r != null && inventory != null)
        {
            if (r.gold > 0) inventory.AddGold(r.gold);
            if (r.exp > 0 || r.moneyVnd > 0) inventory.AddExpAndMoney(r.exp, r.moneyVnd);
        }
        GameAudioManager25D.PlayCoin();
        string sum = AchievementEnumUtil.FormatRewardSummary(r, compact: true);
        feedback = string.IsNullOrEmpty(sum)
            ? $"Đã xác nhận thành tựu [{d.title}]!"
            : $"Đã nhận thưởng [{d.title}]: {sum}";
        if (hud != null) hud.ShowToast(feedback, 3.0f);
        return true;
    }

    public int ClaimAllRewards()
    {
        ResolveReferences();
        int count = 0;
        int sumExp = 0, sumGold = 0, sumVnd = 0;
        for (int i = 0; i < _catalog.Count; i++)
        {
            AchievementDef d = _catalog[i];
            if (!_records.TryGetValue(d.id, out AchievementProgressRecord rec)) continue;
            if (!rec.unlocked || rec.claimed) continue;
            rec.claimed = true;
            count++;
            if (d.reward != null)
            {
                sumExp += d.reward.exp;
                sumGold += d.reward.gold;
                sumVnd += d.reward.moneyVnd;
            }
        }
        if (count > 0)
        {
            if (inventory != null)
            {
                if (sumGold > 0) inventory.AddGold(sumGold);
                if (sumExp > 0 || sumVnd > 0) inventory.AddExpAndMoney(sumExp, sumVnd);
            }
            GameAudioManager25D.PlayCoin();
            if (hud != null)
            {
                var p = new List<string>(3);
                if (sumExp > 0) p.Add($"+{sumExp:N0} EXP");
                if (sumGold > 0) p.Add($"+{sumGold:N0} G");
                if (sumVnd > 0) p.Add($"+{sumVnd:N0}đ");
                string note = p.Count > 0 ? $" ({string.Join(" • ", p)})" : "";
                hud.ShowToast($"Đã nhận thưởng {count} thành tựu{note}!", 3.2f);
            }
        }
        return count;
    }

    public void ToggleEquipTitle(string achievementId)
    {
        if (_equippedTitleAchId == achievementId)
        {
            _equippedTitleAchId = "";
            ApplyActiveTitleBonuses();
            GameAudioManager25D.PlayUiClick();
            if (hud != null) hud.ShowToast("Đã gỡ danh hiệu.", 2.0f);
            return;
        }
        if (!_catalogById.TryGetValue(achievementId, out AchievementDef d) || d.reward == null || !d.reward.HasTitle) return;
        if (!IsUnlocked(achievementId)) return;
        _equippedTitleAchId = achievementId;
        ApplyActiveTitleBonuses();
        GameAudioManager25D.PlayPickup();
        string bonus = AchievementEnumUtil.FormatTitleBonusSummary(d.reward);
        if (hud != null)
        {
            hud.ShowToast(string.IsNullOrEmpty(bonus)
                ? $"Đã đeo danh hiệu [{d.reward.equipTitle}]!"
                : $"Đã đeo danh hiệu [{d.reward.equipTitle}] ({bonus})!", 2.8f);
        }
    }

    public void ApplyActiveTitleBonuses()
    {
        if (inventory == null) inventory = FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        if (inventory == null) return;

        if (!string.IsNullOrEmpty(_equippedTitleAchId)
            && IsUnlocked(_equippedTitleAchId)
            && _catalogById.TryGetValue(_equippedTitleAchId, out AchievementDef d)
            && d.reward != null && d.reward.HasTitle)
        {
            var r = d.reward;
            inventory.SetTitleBonuses(r.titleAtk, r.titleDef, r.titleMaxHp, r.titleMaxMp,
                r.titleBlockPct, r.titleCritPct, r.titleDodgePct, r.titleSpeedPct);
        }
        else
        {
            inventory.SetTitleBonuses(0, 0, 0, 0, 0, 0, 0, 0);
        }
    }

    // ==================== SAVE / LOAD / RESET ====================

    public AchievementSaveData ExportSaveData()
    {
        AchievementSaveData data = new AchievementSaveData
        {
            version = 1,
            equippedTitleAchievementId = _equippedTitleAchId ?? "",
            totalEnemiesDefeated = _totalEnemiesDefeated,
            totalBossesDefeated = _totalBossesDefeated,
            totalDuelsWon = _totalDuelsWon,
            totalItemsBought = _totalItemsBought,
            totalCropsHarvested = _totalCropsHarvested,
            totalGoldExchanged = _totalGoldExchanged,
            totalEquipmentBought = _totalEquipmentBought
        };
        foreach (string id in _talkedNpcIds) data.talkedNpcIds.Add(id);
        foreach (string z in _visitedZones) data.visitedZones.Add(z);
        foreach (var kv in _records)
        {
            AchievementProgressRecord r = kv.Value;
            if (r == null) continue;
            data.records.Add(new AchievementProgressRecord
            {
                achievementId = r.achievementId,
                currentCount = r.currentCount,
                unlocked = r.unlocked,
                claimed = r.claimed,
                unlockedAtDisplay = r.unlockedAtDisplay
            });
        }
        return data;
    }

    public void ImportSaveData(AchievementSaveData data)
    {
        _records.Clear();
        _talkedNpcIds.Clear();
        _visitedZones.Clear();
        _bannerQueue.Clear();
        _activeBanner = null;
        _bannerTimer = 0f;

        if (data == null)
        {
            _equippedTitleAchId = "";
            _totalEnemiesDefeated = 0;
            _totalBossesDefeated = 0;
            _totalDuelsWon = 0;
            _totalItemsBought = 0;
            _totalCropsHarvested = 0;
            _totalGoldExchanged = 0;
            _totalEquipmentBought = 0;
            SyncFromLiveState(announce: false);
            ApplyActiveTitleBonuses();
            return;
        }

        _equippedTitleAchId = data.equippedTitleAchievementId ?? "";
        _totalEnemiesDefeated = Mathf.Max(0, data.totalEnemiesDefeated);
        _totalBossesDefeated = Mathf.Max(0, data.totalBossesDefeated);
        _totalDuelsWon = Mathf.Max(0, data.totalDuelsWon);
        _totalItemsBought = Mathf.Max(0, data.totalItemsBought);
        _totalCropsHarvested = Mathf.Max(0, data.totalCropsHarvested);
        _totalGoldExchanged = Mathf.Max(0, data.totalGoldExchanged);
        _totalEquipmentBought = Mathf.Max(0, data.totalEquipmentBought);

        if (data.talkedNpcIds != null)
            for (int i = 0; i < data.talkedNpcIds.Count; i++)
                if (!string.IsNullOrEmpty(data.talkedNpcIds[i])) _talkedNpcIds.Add(data.talkedNpcIds[i]);

        if (data.visitedZones != null)
            for (int i = 0; i < data.visitedZones.Count; i++)
                if (!string.IsNullOrEmpty(data.visitedZones[i])) _visitedZones.Add(data.visitedZones[i]);

        if (data.records != null)
        {
            for (int i = 0; i < data.records.Count; i++)
            {
                AchievementProgressRecord r = data.records[i];
                if (r == null || string.IsNullOrEmpty(r.achievementId)) continue;
                _records[r.achievementId] = new AchievementProgressRecord
                {
                    achievementId = r.achievementId,
                    currentCount = Mathf.Max(0, r.currentCount),
                    unlocked = r.unlocked,
                    claimed = r.claimed,
                    unlockedAtDisplay = r.unlockedAtDisplay ?? ""
                };
            }
        }

        SyncFromLiveState(announce: false);
        ApplyActiveTitleBonuses();
    }

    public void ResetForNewGame()
    {
        _records.Clear();
        _talkedNpcIds.Clear();
        _visitedZones.Clear();
        _bannerQueue.Clear();
        _activeBanner = null;
        _bannerTimer = 0f;
        _equippedTitleAchId = "";
        _totalEnemiesDefeated = 0;
        _totalBossesDefeated = 0;
        _totalDuelsWon = 0;
        _totalItemsBought = 0;
        _totalCropsHarvested = 0;
        _totalGoldExchanged = 0;
        _totalEquipmentBought = 0;
        ApplyActiveTitleBonuses();
    }

    // ==================== UPDATE & INPUT ====================

    public void OpenPanel() => SetPanelOpen(true);
    public void ClosePanel() => SetPanelOpen(false);

    public void SetPanelOpen(bool open)
    {
        ResolveReferences();
        if (_panelOpen == open) return;
        _panelOpen = open;
        if (open)
        {
            SyncFromLiveState(announce: false);
            GameAudioManager25D.PlayUiOpen();
        }
        else
        {
            GameAudioManager25D.PlayUiClose();
        }
        if (hud != null) hud.SetExternalPanelOpen(open);
    }

    private void Update()
    {
        // Advance unlock banner queue smoothly (unscaled so banners work right after claiming/level-up)
        if (_activeBanner != null)
        {
            _bannerTimer -= Time.unscaledDeltaTime;
            if (_bannerTimer <= 0f)
            {
                _activeBanner = null;
            }
        }
        else if (_bannerQueue.Count > 0 && !GameTitleMenu25D.IsOverlayOpen)
        {
            _activeBanner = _bannerQueue.Dequeue();
            _bannerTimer = BannerDuration;
        }

        // Periodic live state check for thresholds without dedicated events (skills, gold, playtime)
        if (!GameTitleMenu25D.IsOverlayOpen)
        {
            _syncTimer += Time.unscaledDeltaTime;
            if (_syncTimer >= SyncInterval)
            {
                _syncTimer = 0f;
                SyncFromLiveState(announce: ShouldAnnounce);
            }
        }

        if (GameTitleMenu25D.IsOverlayOpen) return;
        if (hud != null && hud.IsHiddenForTitle) return;
        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        if (_panelOpen)
        {
            if (kb.escapeKey.wasPressedThisFrame || kb.uKey.wasPressedThisFrame)
                SetPanelOpen(false);
            return;
        }

        bool blocked = (hud != null && hud.IsAnyPanelOpen)
            || GameMiniMap25D.IsMapOpen
            || (NPCDrawer25D.Instance != null && NPCDrawer25D.Instance.IsOpen)
            || (FriendshipSystem25D.Instance != null && FriendshipSystem25D.Instance.IsMenuOpen);
        if (!blocked && kb.uKey.wasPressedThisFrame)
            SetPanelOpen(true);
    }

    // ==================== IMGUI RENDERING ====================

    private void OnGUI()
    {
        if (GameTitleMenu25D.IsOverlayOpen) return;
        if (hud != null && hud.IsHiddenForTitle) return;

        bool showBanner = _activeBanner != null && !_panelOpen;
        if (!_panelOpen && !showBanner) return;

        GUI.depth = _panelOpen ? -320 : -260;
        InitStyles();
        Matrix4x4 prev = ResponsiveGUI25D.Begin(out float vw, out float vh);
        Rect safe = ResponsiveGUI25D.GetSafeRect(vw, vh);

        if (_panelOpen)
        {
            GUI.DrawTexture(new Rect(0f, 0f, vw, vh), _texDim);
            Rect win = ResponsiveGUI25D.FitModal(safe, 1020f, 640f, safe.width < 680f ? 8f : 16f);
            DrawFrame(win, _texPanel, _texGold, 2f);
            DrawModalHeader(win, () => SetPanelOpen(false));
            Rect body = new Rect(win.x + 14f, win.y + 68f, win.width - 28f, win.height - 82f);
            DrawContentArea(body, ref _scroll, showSearch: true, externalSearch: null);

            Event ev = Event.current;
            if (ev != null && ev.type == EventType.MouseDown && !win.Contains(ev.mousePosition))
            {
                SetPanelOpen(false);
                ev.Use();
            }
        }
        else if (showBanner)
        {
            DrawUnlockBanner(safe);
        }

        ResponsiveGUI25D.End(prev);
    }

    /// <summary>Draw the Achievement panel embedded inside GameArchiveUI25D or Pause menu.</summary>
    public void DrawEmbedded(Rect area, string externalSearch)
    {
        InitStyles();
        SyncFromLiveState(announce: false);
        DrawContentArea(area, ref _embeddedScroll, showSearch: false, externalSearch: externalSearch);
    }

    /// <summary>Draw the standalone full-modal Achievement screen inside GameTitleMenu25D.</summary>
    public void DrawModalFromMenu(float vw, float vh, Action onBack)
    {
        InitStyles();
        SyncFromLiveState(announce: false);
        Rect safe = ResponsiveGUI25D.GetSafeRect(vw, vh);
        Rect win = ResponsiveGUI25D.FitModal(safe, 1020f, 640f, safe.width < 680f ? 8f : 16f);
        DrawFrame(win, _texPanel, _texGold, 2f);
        DrawModalHeader(win, onBack);
        Rect body = new Rect(win.x + 14f, win.y + 68f, win.width - 28f, win.height - 82f);
        DrawContentArea(body, ref _scroll, showSearch: true, externalSearch: null);
    }

    private void DrawModalHeader(Rect win, Action onClose)
    {
        Rect hdr = new Rect(win.x + 2f, win.y + 2f, win.width - 4f, 60f);
        GUI.DrawTexture(hdr, _texHeader);
        GUI.DrawTexture(new Rect(hdr.x, hdr.yMax - 1f, hdr.width, 1f), _texGoldDim);

        if (_iconTrophy != null)
            GUI.DrawTexture(new Rect(win.x + 14f, win.y + 12f, 36f, 36f), _iconTrophy, ScaleMode.ScaleToFit, true);

        int unlocked = UnlockedCount;
        int total = _catalog.Count;
        int ap = EarnedPoints;
        int maxAp = MaxPoints;
        float closeW = win.width < 560f ? 70f : 90f;

        GUI.Label(new Rect(win.x + 56f, win.y + 8f, win.width - closeW - 84f, 26f),
            win.width < 560f ? "THÀNH TỰU" : "THÀNH TỰU & DANH HIỆU  [U]", _titleStyle);
        string activeTitle = EquippedTitleLabel;
        string titlePart = string.IsNullOrEmpty(activeTitle) ? "Chưa đeo danh hiệu" : $"Danh hiệu: [{activeTitle}]";
        GUI.Label(new Rect(win.x + 56f, win.y + 34f, win.width - closeW - 84f, 18f),
            $"Đã mở: {unlocked}/{total}  •  Điểm: {ap}/{maxAp} AP  •  {titlePart}", _subStyle);

        if (GUI.Button(new Rect(win.xMax - closeW - 14f, win.y + 16f, closeW, 28f), "Đóng", _btnStyle))
        {
            onClose?.Invoke();
        }
    }

    private void DrawContentArea(Rect area, ref Vector2 scroll, bool showSearch, string externalSearch)
    {
        bool compact = area.width < 660f;
        int unlocked = UnlockedCount;
        int total = _catalog.Count;
        int unclaimed = UnclaimedCount;
        int ap = EarnedPoints;
        int maxAp = MaxPoints;
        float ratio = total > 0 ? Mathf.Clamp01(unlocked / (float)total) : 0f;

        // Summary bar with completion progress & Claim All button
        float sumH = compact ? 58f : 48f;
        Rect sumR = new Rect(area.x, area.y, area.width, sumH);
        DrawFrame(sumR, _texCard, _texGoldDim, 1.2f);

        float claimW = unclaimed > 0 ? (compact ? 128f : 158f) : 0f;
        float barX = sumR.x + 12f;
        float barW = Mathf.Max(120f, sumR.width - 24f - (claimW > 0f ? claimW + 12f : 0f));

        GUI.Label(new Rect(barX, sumR.y + 5f, barW, 18f),
            $"Tiến độ: {unlocked}/{total} ({Mathf.RoundToInt(ratio * 100f)}%)  •  {ap}/{maxAp} AP" +
            (string.IsNullOrEmpty(EquippedTitleLabel) ? "" : $"  •  Đang đeo: [{EquippedTitleLabel}]"),
            _metaStyle);
        Rect track = new Rect(barX, sumR.y + 26f, barW, 14f);
        GUI.DrawTexture(track, _texTrack);
        if (ratio > 0f)
            GUI.DrawTexture(new Rect(track.x + 1f, track.y + 1f, (track.width - 2f) * ratio, track.height - 2f), ratio >= 1f ? _texFillCyan : _texFillGold);
        GUI.Label(track, $"{unlocked} / {total} thành tựu", _progressBarStyle);

        if (unclaimed > 0)
        {
            Rect claimAllR = new Rect(sumR.xMax - claimW - 10f, sumR.y + (sumH - 30f) * 0.5f, claimW, 30f);
            DrawFrame(claimAllR, _texBtnGold, _texGold, 1.2f);
            if (GUI.Button(claimAllR, $"★ Nhận tất cả ({unclaimed})", _btnGoldStyle))
            {
                ClaimAllRewards();
            }
        }

        // Category tabs row
        float catY = sumR.yMax + 8f;
        string[] catLabels = compact
            ? new[] { "Tất cả", "Đánh", "Đi", "Cấp", "Xã hội", "Cốt truyện", "Đời sống" }
            : new[] { "Tất cả", "Chiến đấu", "Khám phá", "Sức mạnh", "Xã hội", "Cốt truyện", "Đời sống" };
        float catGap = 5f;
        int catCols = compact ? 4 : catLabels.Length;
        float catW = (area.width - catGap * (catCols - 1)) / catCols;
        int catRows = Mathf.CeilToInt(catLabels.Length / (float)catCols);
        for (int i = 0; i < catLabels.Length; i++)
        {
            int r = i / catCols;
            int c = i % catCols;
            Rect tr = new Rect(area.x + c * (catW + catGap), catY + r * 30f, catW, 26f);
            if (GUI.Button(tr, catLabels[i], _categoryFilter == i ? _tabSelStyle : _tabStyle))
            {
                _categoryFilter = i;
                scroll = Vector2.zero;
            }
        }

        // Status pills + optional search box
        float filY = catY + catRows * 30f + 4f;
        string[] statusLabels = { "Tất cả", unclaimed > 0 ? $"Chưa nhận ({unclaimed})" : "Chưa nhận", "Đã mở", "Chưa mở" };
        float sx = area.x;
        for (int i = 0; i < statusLabels.Length; i++)
        {
            float pw = Mathf.Clamp(statusLabels[i].Length * 7.6f + 22f, 68f, 128f);
            if (sx + pw > area.xMax - (showSearch && !compact ? 210f : 0f)) break;
            if (GUI.Button(new Rect(sx, filY, pw, 24f), statusLabels[i], _statusFilter == i ? _pillSelStyle : _pillStyle))
            {
                _statusFilter = i;
                scroll = Vector2.zero;
            }
            sx += pw + 5f;
        }
        if (showSearch && !compact)
        {
            float sw = 190f;
            GUI.Label(new Rect(area.xMax - sw - 36f, filY + 3f, 34f, 18f), "Tìm:", _metaStyle);
            string ns = GUI.TextField(new Rect(area.xMax - sw, filY, sw, 24f), _searchText ?? "", _searchStyle);
            if (ns != _searchText)
            {
                _searchText = ns;
                scroll = Vector2.zero;
            }
        }

        // Filter entries
        string q = ((externalSearch ?? _searchText) ?? "").Trim().ToLowerInvariant();
        List<AchievementDef> list = new List<AchievementDef>(_catalog.Count);
        for (int i = 0; i < _catalog.Count; i++)
        {
            AchievementDef d = _catalog[i];
            AchievementCategory cat = AchievementEnumUtil.ParseCategory(d.category);
            if (_categoryFilter > 0 && (int)cat != _categoryFilter - 1) continue;

            AchievementProgressRecord rec = EnsureRecord(d.id);
            if (_statusFilter == 1 && !(rec.unlocked && !rec.claimed)) continue;
            if (_statusFilter == 2 && !rec.unlocked) continue;
            if (_statusFilter == 3 && rec.unlocked) continue;

            if (!string.IsNullOrEmpty(q))
            {
                bool isHiddenLocked = d.hidden && !rec.unlocked;
                string hay = isHiddenLocked ? "bi mat secret" : $"{d.title} {d.description} {(d.reward != null ? d.reward.equipTitle : "")}".ToLowerInvariant();
                if (!hay.Contains(q)) continue;
            }
            list.Add(d);
        }

        // Sort: Unclaimed first, then Unlocked, then Locked (preserving sortOrder within group)
        list.Sort((a, b) =>
        {
            AchievementProgressRecord ra = EnsureRecord(a.id);
            AchievementProgressRecord rb = EnsureRecord(b.id);
            int ga = (ra.unlocked && !ra.claimed) ? 0 : (ra.unlocked ? 1 : 2);
            int gb = (rb.unlocked && !rb.claimed) ? 0 : (rb.unlocked ? 1 : 2);
            if (ga != gb) return ga.CompareTo(gb);
            return a.sortOrder.CompareTo(b.sortOrder);
        });

        // Scrollable card grid
        float listY = filY + 32f;
        Rect outer = new Rect(area.x, listY, area.width, Mathf.Max(80f, area.yMax - listY));
        DrawFrame(outer, _texTrack, _texBorder, 1f);

        int cols = outer.width >= 720f ? 2 : 1;
        float gap = 8f;
        float pad = 8f;
        float innerW = outer.width - 20f - pad * 2f;
        float cardW = (innerW - gap * (cols - 1)) / cols;
        float cardH = 104f;
        int rows = Mathf.CeilToInt(list.Count / (float)cols);
        float contentH = Mathf.Max(outer.height - 8f, rows * (cardH + gap) + pad * 2f);

        scroll = TouchScrollView25D.BeginScrollView(new Rect(outer.x + 2f, outer.y + 2f, outer.width - 4f, outer.height - 4f),
            scroll, new Rect(0f, 0f, outer.width - 20f, contentH));

        if (list.Count == 0)
        {
            GUI.Label(new Rect(20f, 24f, outer.width - 60f, 32f), "Không có thành tựu nào phù hợp với bộ lọc hiện tại.", _subStyle);
        }
        else
        {
            for (int i = 0; i < list.Count; i++)
            {
                int r = i / cols;
                int c = i % cols;
                Rect cr = new Rect(pad + c * (cardW + gap), pad + r * (cardH + gap), cardW, cardH);
                DrawAchievementCard(cr, list[i]);
            }
        }

        GUI.EndScrollView();
    }

    private void DrawAchievementCard(Rect cr, AchievementDef d)
    {
        AchievementProgressRecord rec = EnsureRecord(d.id);
        AchievementCategory cat = AchievementEnumUtil.ParseCategory(d.category);
        AchievementRarity rar = AchievementEnumUtil.ParseRarity(d.rarity);
        bool hiddenLocked = d.hidden && !rec.unlocked;
        bool unclaimed = rec.unlocked && !rec.claimed;

        Texture2D bg = unclaimed ? _texCardSel : (rec.unlocked ? _texCardDone : _texCard);
        Texture2D bdr = unclaimed ? _texGold : (rec.unlocked ? GetRarityBorderTex(rar) : _texBorder);
        DrawFrame(cr, bg, bdr, unclaimed ? 2f : 1.2f);

        // Left category emblem box
        float iconSz = 50f;
        Rect ir = new Rect(cr.x + 10f, cr.y + 12f, iconSz, iconSz);
        DrawFrame(ir, _texBadgeBg, rec.unlocked ? GetRarityBorderTex(rar) : _texBorder, 1.4f);
        Texture2D iconTex = hiddenLocked ? _iconLocked : (_categoryIcons.TryGetValue(cat, out Texture2D ci) ? ci : _iconTrophy);
        if (iconTex != null)
        {
            Color pc = GUI.color;
            GUI.color = rec.unlocked ? Color.white : new Color(0.55f, 0.58f, 0.66f, 0.72f);
            GUI.DrawTexture(new Rect(ir.x + 7f, ir.y + 7f, ir.width - 14f, ir.height - 14f), iconTex, ScaleMode.ScaleToFit, true);
            GUI.color = pc;
        }

        // Points badge below icon
        int ap = AchievementEnumUtil.GetPoints(rar);
        _rarityStyle.normal.textColor = AchievementEnumUtil.GetRarityColor(rar);
        GUI.Label(new Rect(ir.x - 4f, ir.yMax + 4f, ir.width + 8f, 15f), $"{AchievementEnumUtil.GetRarityLabel(rar)} • {ap}", _rarityStyle);

        // Right-side action button width
        float actionW = 104f;
        float tx = ir.xMax + 10f;
        float tw = Mathf.Max(100f, cr.xMax - tx - actionW - 14f);

        string displayTitle = hiddenLocked ? "???  (Thành tựu bí mật)" : d.title;
        string displayDesc = hiddenLocked ? "Hãy khám phá thế giới để hé lộ bí mật này." : d.description;

        GUI.Label(new Rect(tx, cr.y + 7f, tw, 20f), displayTitle, _cardTitleStyle);
        GUI.Label(new Rect(tx, cr.y + 26f, tw, 30f), displayDesc, _cardDescStyle);

        // Progress bar
        int req = Mathf.Max(1, d.targetCount);
        int cur = rec.unlocked ? req : Mathf.Clamp(rec.currentCount, 0, req);
        float pct = Mathf.Clamp01(cur / (float)req);
        Rect pTrack = new Rect(tx, cr.y + 60f, tw, 12f);
        GUI.DrawTexture(pTrack, _texTrack);
        if (pct > 0f)
            GUI.DrawTexture(new Rect(pTrack.x + 1f, pTrack.y + 1f, (pTrack.width - 2f) * pct, pTrack.height - 2f), rec.unlocked ? _texFillGreen : _texFillGold);
        GUI.Label(pTrack, rec.unlocked ? (string.IsNullOrEmpty(rec.unlockedAtDisplay) ? "Hoàn thành" : $"Đạt {rec.unlockedAtDisplay}") : $"{cur} / {req}", _progressBarStyle);

        // Reward preview line
        string rewTxt = hiddenLocked ? "Phần thưởng bí mật" : AchievementEnumUtil.FormatRewardSummary(d.reward, compact: false);
        GUI.Label(new Rect(tx, cr.y + 76f, cr.xMax - tx - 10f, 22f), rewTxt, _rewardStyle);

        // Action column
        float ax = cr.xMax - actionW - 8f;
        if (unclaimed)
        {
            Rect br = new Rect(ax, cr.y + 20f, actionW, 34f);
            DrawFrame(br, _texBtnGold, _texGold, 1.2f);
            if (GUI.Button(br, "Nhận thưởng", _btnGoldStyle))
            {
                TryClaimReward(d.id, out _);
            }
        }
        else if (rec.unlocked)
        {
            bool hasTitle = d.reward != null && d.reward.HasTitle;
            if (hasTitle)
            {
                bool equipped = _equippedTitleAchId == d.id;
                Rect br = new Rect(ax, cr.y + 22f, actionW, 28f);
                DrawFrame(br, equipped ? _texBtnGreen : _texBtn, equipped ? _texGreen : _texGoldDim, 1.2f);
                if (GUI.Button(br, equipped ? "✓ Đang đeo" : "Đeo danh hiệu", equipped ? _btnGreenStyle : _btnStyle))
                {
                    ToggleEquipTitle(d.id);
                }
                GUI.Label(new Rect(ax, br.yMax + 3f, actionW, 16f), "Đã nhận thưởng", _metaStyle);
            }
            else
            {
                GUI.Label(new Rect(ax, cr.y + 28f, actionW, 24f), "✓ Đã nhận", _btnGreenStyle);
            }
        }
        else
        {
            GUI.Label(new Rect(ax, cr.y + 28f, actionW, 24f), hiddenLocked ? "Bí mật" : "Chưa mở", _metaStyle);
        }
    }

    private void DrawUnlockBanner(Rect safe)
    {
        if (_activeBanner == null) return;
        AchievementDef d = _activeBanner;
        AchievementRarity rar = AchievementEnumUtil.ParseRarity(d.rarity);
        Color rCol = AchievementEnumUtil.GetRarityColor(rar);
        AchievementCategory cat = AchievementEnumUtil.ParseCategory(d.category);

        float elapsed = BannerDuration - _bannerTimer;
        float slideIn = Mathf.Clamp01(elapsed / 0.30f);
        float ease = 1f - Mathf.Pow(1f - slideIn, 3f);
        float fadeOut = Mathf.Clamp01(_bannerTimer / 0.42f);
        float alpha = Mathf.Min(1f, slideIn * 2.2f) * fadeOut;

        float bw = Mathf.Min(430f, safe.width - 28f);
        float bh = 74f;
        float restY = (StoryQuestManager25D.Instance != null && StoryQuestManager25D.Instance.IsBannerVisible)
            ? safe.y + 150f
            : safe.y + 64f;
        float curY = Mathf.Lerp(safe.y - bh - 10f, restY, ease);
        Rect br = new Rect(safe.x + (safe.width - bw) * 0.5f, curY, bw, bh);

        Color prev = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, alpha);
        DrawFrame(br, _texBannerBg, GetRarityBorderTex(rar), 2f);

        Rect ir = new Rect(br.x + 12f, br.y + 12f, 50f, 50f);
        DrawFrame(ir, _texBadgeBg, GetRarityBorderTex(rar), 1.4f);
        Texture2D iconTex = _categoryIcons.TryGetValue(cat, out Texture2D ci) ? ci : _iconTrophy;
        if (iconTex != null)
            GUI.DrawTexture(new Rect(ir.x + 7f, ir.y + 7f, ir.width - 14f, ir.height - 14f), iconTex, ScaleMode.ScaleToFit, true);

        _bannerEyebrowStyle.normal.textColor = rCol;
        GUI.Label(new Rect(ir.xMax + 10f, br.y + 7f, br.xMax - ir.xMax - 20f, 16f),
            $"★ MỞ KHÓA THÀNH TỰU  •  {AchievementEnumUtil.GetRarityLabel(rar)} (+{AchievementEnumUtil.GetPoints(rar)} AP)", _bannerEyebrowStyle);
        GUI.Label(new Rect(ir.xMax + 10f, br.y + 23f, br.xMax - ir.xMax - 20f, 24f), d.title, _bannerTitleStyle);
        string sub = AchievementEnumUtil.FormatRewardSummary(d.reward, compact: true);
        GUI.Label(new Rect(ir.xMax + 10f, br.y + 47f, br.xMax - ir.xMax - 20f, 18f),
            string.IsNullOrEmpty(sub) ? "Nhấn [U] để xem thành tựu!" : $"{sub}  •  Nhấn để mở [U]", _bannerSubStyle);

        if (GUI.Button(br, GUIContent.none, GUIStyle.none))
        {
            _activeBanner = null;
            _bannerTimer = 0f;
            SetPanelOpen(true);
        }
        GUI.color = prev;
    }

    private Texture2D GetRarityBorderTex(AchievementRarity r)
    {
        switch (r)
        {
            case AchievementRarity.Silver: return _texSilver;
            case AchievementRarity.Gold: return _texGold;
            case AchievementRarity.Platinum: return _texPlatinum;
            default: return _texBronze;
        }
    }

    // ==================== TEXTURES, STYLES & PROCEDURAL ICONS ====================

    private void BuildTextures()
    {
        _texDim = MakeTex(new Color(0.02f, 0.03f, 0.06f, 0.68f));
        _texPanel = MakeTex(new Color(0.07f, 0.09f, 0.14f, 0.97f));
        _texHeader = MakeTex(new Color(0.11f, 0.14f, 0.21f, 1f));
        _texCard = MakeTex(new Color(0.10f, 0.13f, 0.19f, 0.96f));
        _texCardSel = MakeTex(new Color(0.20f, 0.18f, 0.11f, 0.98f));
        _texCardDone = MakeTex(new Color(0.10f, 0.17f, 0.15f, 0.96f));
        _texBorder = MakeTex(new Color(0.28f, 0.34f, 0.45f, 0.95f));
        _texGold = MakeTex(AchievementEnumUtil.GetRarityColor(AchievementRarity.Gold));
        _texGoldDim = MakeTex(new Color(0.68f, 0.54f, 0.24f, 0.90f));
        _texSilver = MakeTex(AchievementEnumUtil.GetRarityColor(AchievementRarity.Silver));
        _texBronze = MakeTex(AchievementEnumUtil.GetRarityColor(AchievementRarity.Bronze));
        _texPlatinum = MakeTex(AchievementEnumUtil.GetRarityColor(AchievementRarity.Platinum));
        _texCyan = MakeTex(new Color(0.42f, 0.90f, 1f, 1f));
        _texGreen = MakeTex(new Color(0.42f, 0.88f, 0.56f, 1f));
        _texTrack = MakeTex(new Color(0.04f, 0.05f, 0.08f, 0.95f));
        _texFillGold = MakeTex(new Color(0.95f, 0.74f, 0.28f, 1f));
        _texFillGreen = MakeTex(new Color(0.34f, 0.84f, 0.52f, 1f));
        _texFillCyan = MakeTex(new Color(0.42f, 0.90f, 1f, 1f));
        _texBtn = MakeTex(new Color(0.18f, 0.23f, 0.32f, 1f));
        _texBtnHover = MakeTex(new Color(0.26f, 0.33f, 0.45f, 1f));
        _texBtnGold = MakeTex(new Color(0.84f, 0.62f, 0.18f, 1f));
        _texBtnGoldHover = MakeTex(new Color(0.96f, 0.76f, 0.30f, 1f));
        _texBtnGreen = MakeTex(new Color(0.18f, 0.48f, 0.32f, 1f));
        _texBtnGreenHover = MakeTex(new Color(0.25f, 0.60f, 0.40f, 1f));
        _texBannerBg = MakeTex(new Color(0.06f, 0.08f, 0.13f, 0.95f));
        _texBadgeBg = MakeTex(new Color(0.05f, 0.07f, 0.11f, 1f));
    }

    private void InitStyles()
    {
        if (_titleStyle != null) return;
        _titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, 0.88f, 0.48f) } };
        _subStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, normal = { textColor = new Color(0.74f, 0.80f, 0.92f) } };
        _tabStyle = new GUIStyle(GUI.skin.button) { fontSize = 11, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.84f, 0.89f, 0.96f), background = _texBtn }, hover = { textColor = Color.white, background = _texBtnHover } };
        _tabSelStyle = new GUIStyle(_tabStyle) { normal = { textColor = new Color(1f, 0.92f, 0.60f), background = _texGoldDim } };
        _pillStyle = new GUIStyle(_tabStyle) { fontSize = 10 };
        _pillSelStyle = new GUIStyle(_tabSelStyle) { fontSize = 10 };
        _cardTitleStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold, wordWrap = false, normal = { textColor = new Color(1f, 0.95f, 0.80f) } };
        _cardDescStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, wordWrap = true, normal = { textColor = new Color(0.82f, 0.86f, 0.94f) } };
        _rewardStyle = new GUIStyle(GUI.skin.label) { fontSize = 10, fontStyle = FontStyle.Bold, wordWrap = true, normal = { textColor = new Color(1f, 0.84f, 0.42f) } };
        _metaStyle = new GUIStyle(GUI.skin.label) { fontSize = 10, alignment = TextAnchor.MiddleCenter, wordWrap = false, normal = { textColor = new Color(0.76f, 0.82f, 0.92f) } };
        _statValStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
        _statLblStyle = new GUIStyle(GUI.skin.label) { fontSize = 10, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(0.66f, 0.72f, 0.84f) } };
        _btnStyle = new GUIStyle(GUI.skin.button) { fontSize = 11, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white, background = _texBtn }, hover = { textColor = new Color(1f, 0.92f, 0.62f), background = _texBtnHover } };
        _btnGoldStyle = new GUIStyle(_btnStyle) { normal = { textColor = new Color(0.08f, 0.08f, 0.12f), background = _texBtnGold }, hover = { textColor = Color.black, background = _texBtnGoldHover } };
        _btnGreenStyle = new GUIStyle(_btnStyle) { normal = { textColor = Color.white, background = _texBtnGreen }, hover = { textColor = Color.white, background = _texBtnGreenHover } };
        _rarityStyle = new GUIStyle(GUI.skin.label) { fontSize = 9, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
        _searchStyle = new GUIStyle(GUI.skin.textField) { fontSize = 11, alignment = TextAnchor.MiddleLeft, normal = { textColor = Color.white, background = _texTrack } };
        _bannerEyebrowStyle = new GUIStyle(GUI.skin.label) { fontSize = 10, fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, 0.84f, 0.42f) } };
        _bannerTitleStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
        _bannerSubStyle = new GUIStyle(GUI.skin.label) { fontSize = 10, normal = { textColor = new Color(0.86f, 0.90f, 0.98f) } };
        _progressBarStyle = new GUIStyle(GUI.skin.label) { fontSize = 9, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
    }

    private void BuildIcons()
    {
        _iconTrophy = MakeIcon(new Color(1f, 0.82f, 0.28f), (x, y) =>
        {
            if (y >= 11 && y <= 24 && x >= 9 && x <= 22) return !(y > 20 && (x < 11 || x > 20));
            if (y >= 17 && y <= 22 && ((x >= 6 && x <= 8) || (x >= 23 && x <= 25))) return (y == 17 || y == 22 || x == 6 || x == 25);
            if (x >= 14 && x <= 17 && y >= 7 && y <= 11) return true;
            if (x >= 10 && x <= 21 && y >= 5 && y <= 7) return true;
            return false;
        });

        _iconLocked = MakeIcon(new Color(0.58f, 0.64f, 0.76f), (x, y) =>
        {
            if (y >= 6 && y <= 15 && x >= 10 && x <= 21) return true;
            bool arch = y >= 15 && y <= 23 && ((x >= 11 && x <= 13) || (x >= 18 && x <= 20));
            if (y >= 22 && y <= 24 && x >= 12 && x <= 19) return true;
            return arch;
        });

        _categoryIcons[AchievementCategory.Combat] = MakeIcon(new Color(0.98f, 0.42f, 0.36f), (x, y) =>
        {
            bool d1 = Mathf.Abs(x - y) <= 2 && x >= 6 && x <= 25;
            bool d2 = Mathf.Abs(x - (31 - y)) <= 2 && x >= 6 && x <= 25;
            return d1 || d2;
        });

        _categoryIcons[AchievementCategory.Exploration] = MakeIcon(new Color(0.38f, 0.88f, 1f), (x, y) =>
        {
            int dx = Mathf.Abs(x - 15), dy = Mathf.Abs(y - 15);
            return (dx + dy <= 4) || (dx <= 2 && dy <= 11) || (dy <= 2 && dx <= 11);
        });

        _categoryIcons[AchievementCategory.Progression] = MakeIcon(new Color(1f, 0.72f, 0.28f), (x, y) =>
        {
            if (x >= 13 && x <= 18 && y >= 6 && y <= 18) return true;
            if (y >= 15 && y <= 25 && Mathf.Abs(x - 15.5f) <= (26 - y) * 0.85f) return true;
            return false;
        });

        _categoryIcons[AchievementCategory.Social] = MakeIcon(new Color(0.96f, 0.44f, 0.62f), (x, y) =>
        {
            float fx = (x - 15.5f) / 8.5f;
            float fy = (y - 13.5f) / 8.5f;
            float eq = Mathf.Pow(fx * fx + fy * fy - 1f, 3f) - fx * fx * fy * fy * fy;
            return eq <= 0.1f;
        });

        _categoryIcons[AchievementCategory.Story] = MakeIcon(new Color(0.96f, 0.84f, 0.40f), (x, y) =>
        {
            bool body = x >= 8 && x <= 23 && y >= 7 && y <= 24;
            bool line = (y == 19 || y == 15 || y == 11) && x >= 11 && x <= 20;
            return body && !line;
        });

        _categoryIcons[AchievementCategory.Life] = MakeIcon(new Color(0.42f, 0.90f, 0.56f), (x, y) =>
        {
            float dx = (x - 16f) / 8f;
            float dy = (y - 16f) / 10f;
            bool leaf = (dx * dx + dy * dy <= 0.95f) && !(x < 16 && y < 12);
            bool stem = x >= 14 && x <= 16 && y >= 5 && y <= 12;
            return leaf || stem;
        });
    }

    private static Texture2D MakeIcon(Color col, Func<int, int, bool> mask)
    {
        const int sz = 32;
        Texture2D t = new Texture2D(sz, sz, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                if (mask(x, y))
                {
                    float shade = Mathf.Lerp(0.80f, 1.12f, y / (float)(sz - 1));
                    t.SetPixel(x, y, new Color(Mathf.Clamp01(col.r * shade), Mathf.Clamp01(col.g * shade), Mathf.Clamp01(col.b * shade), 1f));
                }
                else
                {
                    t.SetPixel(x, y, Color.clear);
                }
            }
        }
        t.Apply();
        return t;
    }

    private static void DrawFrame(Rect r, Texture2D bg, Texture2D border, float t)
    {
        GUI.DrawTexture(r, border);
        GUI.DrawTexture(new Rect(r.x + t, r.y + t, r.width - t * 2f, r.height - t * 2f), bg);
    }

    private static Texture2D MakeTex(Color c)
    {
        Texture2D t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        t.SetPixel(0, 0, c);
        t.Apply();
        return t;
    }

    private static void DestroyTex(Texture2D t)
    {
        if (t != null) Destroy(t);
    }
}
