using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Data-driven Quest & Story Engine.
/// Loads all QuestDef JSON files from Assets/Resources/Quests/ automatically (single quest or QuestPack).
/// Adding a new chapter, side quest, or secret discovery requires ZERO C# changes — just drop a .json file!
///
/// Public extension API:
///   - ReportEvent(ObjectiveType, targetId, amount)
///   - SetStoryFlag(flag) / HasStoryFlag(flag)
///   - RegisterCustomQuest(QuestDef) / UnlockQuest(questId) / PinQuest(questId)
///   - Events: OnQuestUnlocked, OnQuestUpdated, OnQuestCompleted, OnStoryFlagSet
///
/// Maintains full backward compatibility with legacy Chapter 1 save files (v1 -> v2 auto-migration).
/// Includes compact top-right tracker + full [Q] Quest Log modal.
/// </summary>
[DisallowMultipleComponent]
public class StoryQuestManager25D : MonoBehaviour
{
    public const string QuestIdChapter1 = "MQ_CH1_EVERYDAY";
    public const string QuestIdChapter2 = "MQ_CH2_TWO_WORLDS";
    public const string FlagMetPerona = "MET_PERONA";
    private const string QuestIdRealWorldChat = "SQ_REAL_WORLD_CHAT";
    private const string QuestsResourceFolder = "Quests";

    // Kept for backward compatibility with older references/save tools
    public enum Chapter1Stage
    {
        PickKnife = 0,
        TalkNonko = 1,
        RooftopWarnings = 2,
        TalkSchoolgirl = 3,
        BuyFood = 4,
        ExchangeGold = 5,
        MeetPerona = 6,
        Completed = 7
    }

    [Serializable]
    public class StoryQuestSaveData
    {
        // v2 generic data-driven fields
        public int version = 2;
        public string trackedQuestId = QuestIdChapter1;
        public List<QuestProgressRecord> questRecords = new List<QuestProgressRecord>();
        public List<string> storyFlags = new List<string>();
        public bool trackerCollapsed;

        // Legacy v1 Chapter 1 fields (kept synced for backward compatibility & old save migration)
        public string activeQuestId = QuestIdChapter1;
        public int ch1Stage;
        public bool everPickedKnife;
        public bool talkedNonko;
        public bool talkedYuna;
        public bool talkedFoxGirl;
        public bool talkedSchoolgirl;
        public bool everBoughtFood;
        public bool everExchangedGold;
        public bool sideBonusClaimed;
        public bool ch1Completed;
    }

    public static StoryQuestManager25D Instance { get; private set; }

    public static event Action<QuestDef> OnQuestUnlocked;
    public static event Action<QuestDef> OnQuestUpdated;
    public static event Action<QuestDef> OnQuestCompleted;
    public static event Action<string> OnStoryFlagSet;

    [Header("System References (Auto-resolved if null)")]
    [SerializeField] private PlayerInventoryStatus25D inventory;
    [SerializeField] private ZoneTransitionManager25D zoneManager;
    [SerializeField] private GameHUD25D hud;

    private readonly List<QuestDef> _catalog = new List<QuestDef>();
    private readonly Dictionary<string, QuestDef> _catalogById = new Dictionary<string, QuestDef>();
    private readonly Dictionary<string, QuestDef> _enQuestsById = new Dictionary<string, QuestDef>(StringComparer.Ordinal);
    private readonly Dictionary<string, QuestProgressRecord> _records = new Dictionary<string, QuestProgressRecord>();
    private readonly HashSet<string> _storyFlags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    private string _trackedQuestId = "";
    private bool _trackerCollapsed;
    private Rect _trackerRect;
    private float _lastGuiScale = 1f;

    // Quest Log modal ([Q]) state
    private bool _logOpen;
    private int _logTab; // 0=Tất cả, 1=Chính tuyến, 2=Phụ/Khám phá, 3=Hoàn tất
    private string _selectedLogQuestId = "";
    private Vector2 _logListScroll;
    private Vector2 _logDetailScroll;

    // Completion banner state
    private float _bannerTimer;
    private float _bannerDuration = 4.5f;
    private string _bannerEyebrow = "";
    private string _bannerTitle = "";
    private string _bannerSub = "";

    // Standalone Chapter 1 auto-cutscene director state
    private float _cutsceneDelay;
    private readonly HashSet<string> _dismissedCutscenesInSession = new HashSet<string>();
    private ZoneTransitionManager25D.ActiveZone _lastCutsceneZone = ZoneTransitionManager25D.ActiveZone.MainHouse;

    // Cached IMGUI textures & styles
    private Texture2D _texDim, _texBg, _texPanel, _texCard, _texCardSel, _texGold, _texGoldDim, _texSlate, _texTrack, _texFill, _texFillDone, _texBtn, _texBannerBg;
    private GUIStyle _hdrStyle, _titleStyle, _bodyStyle, _subStyle, _toggleStyle;
    private GUIStyle _bannerEyebrowStyle, _bannerTitleStyle, _bannerSubStyle;
    private GUIStyle _logTitleStyle, _logTabStyle, _logTabActiveStyle, _logItemTitleStyle, _logItemSubStyle, _logBodyStyle, _logObjStyle, _logBtnStyle;

    public IReadOnlyList<QuestDef> AllQuests => _catalog;
    public bool IsLogOpen => _logOpen;
    public bool IsBannerVisible => _bannerTimer > 0f;
    public string TrackedQuestId => _trackedQuestId;
    public bool IsChapter1Completed => IsQuestCompleted(QuestIdChapter1);
    public static bool HasMetPerona
    {
        get
        {
            if (GameSaveSystem25D.IsExplorationMode) return true;
            if (Instance == null) return false;
            return Instance.HasStoryFlag(FlagMetPerona)
                || Instance.HasStoryFlag("ENTERED_FANTASIA_PREPARED")
                || Instance.HasStoryFlag("CH1_COMPLETED")
                || Instance.IsQuestCompleted(QuestIdChapter1);
        }
    }

    public Chapter1Stage CurrentStage
    {
        get
        {
            if (IsQuestCompleted(QuestIdChapter1)) return Chapter1Stage.Completed;
            if (HasStoryFlag("CH1_PERONA_READY") || HasStoryFlag("CH1_NIGHT_CALL_DONE")) return Chapter1Stage.MeetPerona;
            if (HasStoryFlag("CH1_ROOFTOP_DONE") || IsObjDone(QuestIdChapter1, "talk_fox_girl")) return Chapter1Stage.TalkSchoolgirl;
            if (HasStoryFlag("CH1_NONKO_ASK_DONE") || IsObjDone(QuestIdChapter1, "talk_nonko")) return Chapter1Stage.RooftopWarnings;
            if (IsObjDone(QuestIdChapter1, "ch1_buy_noodle") || IsObjDone(QuestIdChapter1, "buy_food")) return Chapter1Stage.BuyFood;
            if (HasStoryFlag("CH1_HYORI_MORNING_DONE") || IsObjDone(QuestIdChapter1, "pick_knife")) return Chapter1Stage.TalkNonko;
            return Chapter1Stage.PickKnife;
        }
    }

    public float Chapter1ProgressRatio => GetQuestProgressRatio(QuestIdChapter1);

    /// <summary>Aggregate completion ratio across all Main story quests (used by GameSaveSystem25D).</summary>
    public float MainStoryProgressRatio
    {
        get
        {
            int mainCount = 0;
            float sum = 0f;
            for (int i = 0; i < _catalog.Count; i++)
            {
                QuestDef q = _catalog[i];
                if (QuestEnumUtil.ParseCategory(q.category) != QuestCategory.Main) continue;
                mainCount++;
                sum += GetQuestProgressRatio(q.id);
            }
            return mainCount > 0 ? Mathf.Clamp01(sum / mainCount) : 0f;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null) return;
        StoryQuestManager25D existing = FindAnyObjectByType<StoryQuestManager25D>(FindObjectsInactive.Include);
        if (existing != null)
        {
            Instance = existing;
            return;
        }
        GameObject go = new GameObject("StoryQuestManager25D");
        go.AddComponent<StoryQuestManager25D>();
        DontDestroyOnLoad(go);
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        ResolveReferences();
        BuildTextures();
        LoadCatalogFromResources();
        SubscribeEvents();
        EvaluateUnlocksAndAutoPin(announce: false);
        SyncFromLiveStateSilent();
    }

    private void OnDestroy()
    {
        if (_logOpen && hud != null) hud.SetExternalPanelOpen(false);
        UnsubscribeEvents();
        if (Instance == this) Instance = null;
        DestroyTex(_texDim); DestroyTex(_texBg); DestroyTex(_texPanel);
        DestroyTex(_texCard); DestroyTex(_texCardSel);
        DestroyTex(_texGold); DestroyTex(_texGoldDim); DestroyTex(_texSlate);
        DestroyTex(_texTrack); DestroyTex(_texFill); DestroyTex(_texFillDone);
        DestroyTex(_texBtn); DestroyTex(_texBannerBg);
    }

    private void ResolveReferences()
    {
        if (inventory == null) inventory = FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        if (zoneManager == null) zoneManager = FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        if (hud == null) hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
    }

    // ==================== CATALOG LOADING ====================

    private void LoadCatalogFromResources()
    {
        _catalog.Clear();
        _catalogById.Clear();

        TextAsset[] assets = Resources.LoadAll<TextAsset>(QuestsResourceFolder);
        if (assets != null)
        {
            for (int i = 0; i < assets.Length; i++)
            {
                TextAsset ta = assets[i];
                if (ta == null || string.IsNullOrWhiteSpace(ta.text)) continue;
                ParseQuestTextAsset(ta.text, ta.name);
            }
        }
        SortCatalog();
        LoadEnglishQuestOverlay();
    }

    private void LoadEnglishQuestOverlay()
    {
        _enQuestsById.Clear();
        TextAsset[] assets = Resources.LoadAll<TextAsset>("QuestsEn");
        if (assets == null) return;
        for (int i = 0; i < assets.Length; i++)
        {
            TextAsset ta = assets[i];
            if (ta == null || string.IsNullOrWhiteSpace(ta.text)) continue;
            try
            {
                string trimmed = ta.text.Trim();
                if (trimmed.Contains("\"quests\""))
                {
                    QuestPack pack = JsonUtility.FromJson<QuestPack>(trimmed);
                    if (pack != null && pack.quests != null)
                        for (int j = 0; j < pack.quests.Length; j++)
                            if (pack.quests[j] != null && !string.IsNullOrEmpty(pack.quests[j].id))
                                _enQuestsById[pack.quests[j].id] = pack.quests[j];
                }
                else
                {
                    QuestDef q = JsonUtility.FromJson<QuestDef>(trimmed);
                    if (q != null && !string.IsNullOrEmpty(q.id)) _enQuestsById[q.id] = q;
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[StoryQuestManager25D] Error parsing EN quest '{ta.name}': {ex.Message}");
            }
        }
    }

    private QuestDef GetEnQuest(string questId)
    {
        if (!GameLocalization25D.IsEnglish || string.IsNullOrEmpty(questId)) return null;
        _enQuestsById.TryGetValue(questId, out QuestDef q);
        return q;
    }

    private QuestObjectiveDef GetEnObj(string questId, string objId)
    {
        QuestDef en = GetEnQuest(questId);
        if (en == null || en.objectives == null) return null;
        for (int i = 0; i < en.objectives.Length; i++)
            if (en.objectives[i] != null && en.objectives[i].id == objId) return en.objectives[i];
        return null;
    }

    private string QTitle(QuestDef q) { var e = GetEnQuest(q.id); return (e != null && !string.IsNullOrEmpty(e.title)) ? e.title : q.title; }
    private string QChapter(QuestDef q) { var e = GetEnQuest(q.id); return (e != null && !string.IsNullOrEmpty(e.chapterLabel)) ? e.chapterLabel : q.chapterLabel; }
    private string QDesc(QuestDef q) { var e = GetEnQuest(q.id); return (e != null && !string.IsNullOrEmpty(e.description)) ? e.description : q.description; }
    private string QNext(QuestDef q) { var e = GetEnQuest(q.id); return (e != null && !string.IsNullOrEmpty(e.nextHintLabel)) ? e.nextHintLabel : q.nextHintLabel; }
    private string QBanner(QuestDef q) { var e = GetEnQuest(q.id); return (e != null && !string.IsNullOrEmpty(e.bannerEyebrow)) ? e.bannerEyebrow : q.bannerEyebrow; }
    private string OLabel(QuestDef q, QuestObjectiveDef o) { var e = GetEnObj(q.id, o.id); return (e != null && !string.IsNullOrEmpty(e.label)) ? e.label : o.label; }
    private string OHint(QuestDef q, QuestObjectiveDef o) { var e = GetEnObj(q.id, o.id); return (e != null && !string.IsNullOrEmpty(e.hint)) ? e.hint : o.hint; }
    private string OToast(QuestDef q, QuestObjectiveDef o) { var e = GetEnObj(q.id, o.id); return (e != null && !string.IsNullOrEmpty(e.toastOnDone)) ? e.toastOnDone : o.toastOnDone; }

    private void ParseQuestTextAsset(string json, string sourceName)
    {
        try
        {
            string trimmed = json.Trim();
            if (trimmed.Contains("\"quests\""))
            {
                QuestPack pack = JsonUtility.FromJson<QuestPack>(trimmed);
                if (pack != null && pack.quests != null && pack.quests.Length > 0)
                {
                    for (int i = 0; i < pack.quests.Length; i++)
                        RegisterCatalogEntry(pack.quests[i]);
                    return;
                }
            }
            QuestDef single = JsonUtility.FromJson<QuestDef>(trimmed);
            if (single != null && !string.IsNullOrEmpty(single.id))
                RegisterCatalogEntry(single);
            else
                Debug.LogWarning($"[StoryQuestManager25D] Bỏ qua file quest thiếu 'id': {sourceName}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[StoryQuestManager25D] Lỗi parse JSON quest '{sourceName}': {ex.Message}");
        }
    }

    private void RegisterCatalogEntry(QuestDef def)
    {
        if (def == null || string.IsNullOrEmpty(def.id)) return;
        if (def.objectives == null) def.objectives = new QuestObjectiveDef[0];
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

    /// <summary>Register a quest dynamically from code (optional extension point).</summary>
    public void RegisterCustomQuest(QuestDef def)
    {
        if (def == null || string.IsNullOrEmpty(def.id)) return;
        RegisterCatalogEntry(def);
        SortCatalog();
        EvaluateUnlocksAndAutoPin(announce: true);
    }

    // ==================== EVENT SUBSCRIPTIONS ====================

    private void SubscribeEvents()
    {
        KnifePickup25D.OnAnyKnifeCollected += HandleKnifeCollected;
        NPCDrawer25D.OnAnyDrawerOpened += HandleNpcDrawerOpened;
        ShopNPC25D.OnAnyItemPurchased += HandleShopItemPurchased;
        GoldShopNPC25D.OnAnyGoldPurchased += HandleGoldPurchased;
        PlayerInventoryStatus25D.OnAnyItemAdded += HandleItemAdded;
        WolfEnemy25D.OnAnyEnemyDefeated += HandleEnemyDefeated;
        CompanionNPC25D.OnAnyCompanionRecruited += HandleCompanionRecruited;
        CompanionNPC25D.OnAnyDuelWon += HandleDuelWon;
        FantasiaGardenMap25D.OnAnyCropHarvested += HandleCropHarvested;
        FriendshipSystem25D.OnAnyFriendAdded += HandleFriendAdded;
        FriendshipSystem25D.OnAnyAffectionChanged += HandleAffectionChanged;
        if (zoneManager != null) zoneManager.OnZoneEntered += HandleZoneEntered;
        if (inventory != null) inventory.OnWeaponChanged += HandleWeaponChanged;
    }

    private void UnsubscribeEvents()
    {
        KnifePickup25D.OnAnyKnifeCollected -= HandleKnifeCollected;
        NPCDrawer25D.OnAnyDrawerOpened -= HandleNpcDrawerOpened;
        ShopNPC25D.OnAnyItemPurchased -= HandleShopItemPurchased;
        GoldShopNPC25D.OnAnyGoldPurchased -= HandleGoldPurchased;
        PlayerInventoryStatus25D.OnAnyItemAdded -= HandleItemAdded;
        WolfEnemy25D.OnAnyEnemyDefeated -= HandleEnemyDefeated;
        CompanionNPC25D.OnAnyCompanionRecruited -= HandleCompanionRecruited;
        CompanionNPC25D.OnAnyDuelWon -= HandleDuelWon;
        FantasiaGardenMap25D.OnAnyCropHarvested -= HandleCropHarvested;
        FriendshipSystem25D.OnAnyFriendAdded -= HandleFriendAdded;
        FriendshipSystem25D.OnAnyAffectionChanged -= HandleAffectionChanged;
        if (zoneManager != null) zoneManager.OnZoneEntered -= HandleZoneEntered;
        if (inventory != null) inventory.OnWeaponChanged -= HandleWeaponChanged;
    }

    private void HandleKnifeCollected() => ReportEvent(ObjectiveType.CollectItem, "knife", 1);
    private void HandleItemAdded(string itemId, int qty) => ReportEvent(ObjectiveType.CollectItem, itemId, qty);
    private void HandleShopItemPurchased(ShopNPC25D.ShopItem item) => ReportEvent(ObjectiveType.BuyItem, item != null ? item.id : "*", 1, item != null ? item.displayName : null);
    private void HandleGoldPurchased(int goldAmount) { if (goldAmount > 0) ReportEvent(ObjectiveType.ExchangeGold, "*", goldAmount); }
    private void HandleWeaponChanged(string weaponId) { if (!string.IsNullOrEmpty(weaponId)) ReportEvent(ObjectiveType.EquipWeapon, weaponId, 1); }
    private void HandleZoneEntered(ZoneTransitionManager25D.ActiveZone zone)
    {
        if (ZoneTransitionManager25D.IsFantasiaZone(zone))
            SetStoryFlagSilent(FlagMetPerona);
        ReportEvent(ObjectiveType.VisitZone, zone.ToString(), 1);
    }
    private void HandleEnemyDefeated(string goName, string enemyName, bool isBoss) => ReportEvent(ObjectiveType.KillEnemy, goName, 1, enemyName);
    private void HandleCompanionRecruited(string goName, string npcName) => ReportEvent(ObjectiveType.RecruitCompanion, goName, 1, npcName);
    private void HandleDuelWon(string goName, string npcName) => ReportEvent(ObjectiveType.WinDuel, goName, 1, npcName);
    private void HandleCropHarvested(string itemId, int qty) => ReportEvent(ObjectiveType.HarvestCrop, itemId, qty);
    private void HandleFriendAdded(string npcId, string displayName) => ReportEvent(ObjectiveType.AddFriend, npcId, 1, displayName);
    private void HandleAffectionChanged(string npcId, int newValue) => ReportEvent(ObjectiveType.ReachAffection, npcId, newValue);

    private void HandleNpcDrawerOpened(UnityEngine.Object owner, string npcName)
    {
        string ownerId = owner != null ? owner.name : "";
        CheckEarlyHints(ownerId, npcName);
        ReportEvent(ObjectiveType.TalkNpc, ownerId, 1, npcName);
    }

    // ==================== CORE DATA-DRIVEN ENGINE ====================

    /// <summary>Unified event bus — any script can report progress for any ObjectiveType in 1 line.</summary>
    public void ReportEvent(ObjectiveType type, string targetId, int amount = 1, string displayName = null)
    {
        if (GameSaveSystem25D.IsExplorationMode) return;
        if (amount <= 0) return;
        bool anyChange = false;
        List<QuestDef> toComplete = null;

        for (int i = 0; i < _catalog.Count; i++)
        {
            QuestDef q = _catalog[i];
            QuestProgressRecord rec = GetRecord(q.id);
            if (rec == null || rec.status != (int)QuestStatus.Active) continue;

            bool questChanged = false;
            for (int j = 0; j < q.objectives.Length; j++)
            {
                QuestObjectiveDef oDef = q.objectives[j];
                ObjectiveProgressRecord oRec = EnsureObjectiveRecord(rec, oDef.id);
                if (oRec.completed) continue;
                if (QuestEnumUtil.ParseObjectiveType(oDef.type) != type) continue;
                if (!QuestEnumUtil.MatchesTarget(oDef.targetId, targetId, displayName)) continue;
                if (q.isSequential && !ArePreviousObjectivesDone(q, rec, j)) continue;
                if (oDef.onlyWhenOthersDone && !AreAllOtherRequiredDone(q, rec, oDef.id))
                {
                    if (type == ObjectiveType.VisitZone && q.id == _trackedQuestId)
                        ShowToast($"Bạn đã tới khu vực sớm! Hoàn tất các bước còn lại của [{q.title}] để nhận thưởng.", 3.8f);
                    continue;
                }

                int req = Mathf.Max(1, oDef.targetCount);
                int nextVal = oDef.countIsThreshold ? Mathf.Max(oRec.currentCount, amount) : (oRec.currentCount + amount);
                if (nextVal != oRec.currentCount)
                {
                    oRec.currentCount = Mathf.Min(req, nextVal);
                    questChanged = true;
                }

                if (oRec.currentCount >= req && !oRec.completed)
                {
                    oRec.completed = true;
                    questChanged = true;
                    if (oDef.stepExp > 0) AwardExpSilent(oDef.stepExp);
                    string objToast = OToast(q, oDef);
                    if (!string.IsNullOrEmpty(objToast))
                        ShowToast(objToast, 3.2f);
                    else if (!q.hiddenInLog && !AreAllRequiredDone(q, rec))
                    {
                        QuestObjectiveDef nextObj = GetFirstIncompleteObjective(q, rec);
                        if (nextObj != null) ShowToast(GameLocalization25D.T($"✦ Cập nhật nhiệm vụ: {OLabel(q, nextObj)}", $"✦ Quest Updated: {OLabel(q, nextObj)}"), 2.8f);
                    }
                }
            }

            if (questChanged)
            {
                anyChange = true;
                OnQuestUpdated?.Invoke(q);
                if (AreAllRequiredDone(q, rec))
                {
                    if (toComplete == null) toComplete = new List<QuestDef>(2);
                    toComplete.Add(q);
                }
            }
        }

        if (toComplete != null)
        {
            for (int i = 0; i < toComplete.Count; i++)
                CompleteQuest(toComplete[i]);
        }
        if (anyChange) EvaluateUnlocksAndAutoPin(announce: true);
    }

    public void SetStoryFlag(string flag)
    {
        if (string.IsNullOrWhiteSpace(flag)) return;
        if (!_storyFlags.Add(flag.Trim())) return;
        OnStoryFlagSet?.Invoke(flag.Trim());
        ReportEvent(ObjectiveType.StoryFlag, flag.Trim(), 1);
        EvaluateUnlocksAndAutoPin(announce: true);
    }

    /// <summary>Sets a story flag silently (no quest unlock toast). Returns true if newly added.</summary>
    public bool SetStoryFlagSilent(string flag)
    {
        if (string.IsNullOrWhiteSpace(flag)) return false;
        string f = flag.Trim();
        if (!_storyFlags.Add(f)) return false;
        OnStoryFlagSet?.Invoke(f);
        return true;
    }

    public bool HasStoryFlag(string flag) => !string.IsNullOrEmpty(flag) && _storyFlags.Contains(flag.Trim());

    // ---- Helpers used by the story-mode dialogue system (StoryDialogue25D) ----
    public bool IsObjectiveCompleted(string questId, string objectiveId) => IsObjDone(questId, objectiveId);

    public bool HasInventoryItem(string itemId)
    {
        ResolveReferences();
        return inventory != null && !string.IsNullOrEmpty(itemId) && inventory.FindItem(itemId) != null;
    }

    public bool ConsumeInventoryItem(string itemId)
    {
        ResolveReferences();
        return inventory != null && !string.IsNullOrEmpty(itemId) && inventory.ConsumeItemById(itemId);
    }

    public string GrantStoryRewards(QuestRewardDef rewards)
    {
        ResolveReferences();
        return GrantRewards(rewards);
    }

    public void ShowStoryToast(string message, float duration = 3.2f) => ShowToast(message, duration);

    /// <summary>True when every non-final required objective of the quest is done (only the "final" step is left).</summary>
    public bool IsQuestPrepDone(string questId)
    {
        if (!_catalogById.TryGetValue(questId, out QuestDef q)) return true;
        QuestProgressRecord rec = GetRecord(questId);
        if (rec == null) return false;
        if (rec.status == (int)QuestStatus.Completed) return true;
        return AreAllNonFinalRequiredDone(q, rec);
    }

    /// <summary>Perona only opens the way once the Chapter 1 invitation scene finishes (or immediately in Exploration mode).</summary>
    public static bool CanTravelViaPerona => GameSaveSystem25D.IsExplorationMode || Instance == null || HasMetPerona || Instance.HasStoryFlag("CH1_PERONA_READY") || Instance.IsQuestPrepDone(QuestIdChapter1);

    public QuestStatus GetQuestStatus(string questId)
    {
        QuestProgressRecord rec = GetRecord(questId);
        return rec != null ? (QuestStatus)rec.status : QuestStatus.Locked;
    }

    public bool IsQuestCompleted(string questId) => GetQuestStatus(questId) == QuestStatus.Completed;

    public bool UnlockQuest(string questId, bool announce = true)
    {
        if (GameSaveSystem25D.IsExplorationMode) return false;
        if (!_catalogById.TryGetValue(questId, out QuestDef def)) return false;
        QuestProgressRecord rec = EnsureRecord(questId);
        if (rec.status != (int)QuestStatus.Locked) return false;
        rec.status = (int)QuestStatus.Active;
        for (int i = 0; i < def.objectives.Length; i++)
            EnsureObjectiveRecord(rec, def.objectives[i].id);

        if (def.autoPinOnUnlock && (string.IsNullOrEmpty(_trackedQuestId) || IsQuestCompleted(_trackedQuestId) || QuestEnumUtil.ParseCategory(def.category) == QuestCategory.Main))
            _trackedQuestId = def.id;

        OnQuestUnlocked?.Invoke(def);
        if (announce && !def.hiddenInLog)
            ShowToast($"✦ Nhiệm vụ mới: {def.title}", 3.0f);
        return true;
    }

    public static bool IsScreenPointOverQuestUI(Vector2 screenPos)
    {
        if (Instance == null || Instance._logOpen || Instance._lastGuiScale <= 0.001f) return false;
        if (GameTitleMenu25D.IsOverlayOpen) return false;
        if (Instance.hud != null && (Instance.hud.IsAnyPanelOpen || Instance.hud.IsHiddenForTitle)) return false;
        Vector2 vp = new Vector2(screenPos.x / Instance._lastGuiScale, (Screen.height - screenPos.y) / Instance._lastGuiScale);
        return Instance._trackerRect.Contains(vp);
    }

    public QuestObjectiveDef GetNavigationObjective(string questId, string preferredObjId = null)
    {
        if (string.IsNullOrEmpty(questId) || !_catalogById.TryGetValue(questId, out QuestDef q)) return null;
        QuestProgressRecord rec = EnsureRecord(q.id);
        if (rec.status == (int)QuestStatus.Completed) return null;
        if (!string.IsNullOrEmpty(preferredObjId))
        {
            for (int i = 0; i < q.objectives.Length; i++)
            {
                if (q.objectives[i].id == preferredObjId)
                {
                    if (!EnsureObjectiveRecord(rec, q.objectives[i].id).completed)
                        return q.objectives[i];
                    break;
                }
            }
        }
        return GetFirstIncompleteObjective(q, rec);
    }

    public void PinQuest(string questId)
    {
        if (!_catalogById.TryGetValue(questId, out QuestDef def)) return;
        if (def.hiddenInLog && GetQuestStatus(questId) != QuestStatus.Completed) return;
        _trackedQuestId = questId;
        ShowToast($"Đã ghim nhiệm vụ: {def.title}", 2.0f);
    }

    private string HPrep(QuestDef q, QuestEarlyHintDef h)
    {
        var en = GetEnQuest(q.id);
        if (en?.earlyHints != null)
            for (int i = 0; i < en.earlyHints.Length; i++)
                if (en.earlyHints[i] != null && en.earlyHints[i].id == h.id && !string.IsNullOrEmpty(en.earlyHints[i].prepIncompleteToast))
                    return en.earlyHints[i].prepIncompleteToast;
        return h.prepIncompleteToast;
    }

    private string HNoWep(QuestDef q, QuestEarlyHintDef h)
    {
        var en = GetEnQuest(q.id);
        if (en?.earlyHints != null)
            for (int i = 0; i < en.earlyHints.Length; i++)
                if (en.earlyHints[i] != null && en.earlyHints[i].id == h.id && !string.IsNullOrEmpty(en.earlyHints[i].noWeaponToast))
                    return en.earlyHints[i].noWeaponToast;
        return h.noWeaponToast;
    }

    private void CheckEarlyHints(string ownerId, string npcName)
    {
        if (GameSaveSystem25D.IsExplorationMode) return;
        for (int i = 0; i < _catalog.Count; i++)
        {
            QuestDef q = _catalog[i];
            if (q.earlyHints == null || q.earlyHints.Length == 0) continue;
            QuestProgressRecord rec = GetRecord(q.id);
            if (rec == null || rec.status != (int)QuestStatus.Active) continue;

            for (int h = 0; h < q.earlyHints.Length; h++)
            {
                QuestEarlyHintDef hint = q.earlyHints[h];
                if (!QuestEnumUtil.MatchesTarget(hint.targetNpcId, ownerId, npcName)) continue;
                if (hint.once && rec.shownHintIds.Contains(hint.id)) continue;

                bool prepDone = AreAllNonFinalRequiredDone(q, rec);
                bool hasWeapon = inventory != null && inventory.HasEquippedWeapon;
                if (hint.warnIfPrepIncomplete && !prepDone && !string.IsNullOrEmpty(hint.prepIncompleteToast))
                {
                    if (hint.once) rec.shownHintIds.Add(hint.id);
                    ShowToast(HPrep(q, hint), 3.8f);
                }
                else if (hint.warnIfNoWeapon && !hasWeapon && !string.IsNullOrEmpty(hint.noWeaponToast))
                {
                    if (hint.once) rec.shownHintIds.Add(hint.id);
                    ShowToast(HNoWep(q, hint), 3.5f);
                }
            }
        }
    }

    private void EvaluateUnlocksAndAutoPin(bool announce)
    {
        if (GameSaveSystem25D.IsExplorationMode) return;
        for (int i = 0; i < _catalog.Count; i++)
        {
            QuestDef q = _catalog[i];
            if (!q.autoUnlock) continue;
            if (GetQuestStatus(q.id) != QuestStatus.Locked) continue;
            if (ArePrereqsMet(q))
                UnlockQuest(q.id, announce: announce && !string.IsNullOrEmpty(_trackedQuestId));
        }
        EnsureValidTrackedQuest();
    }

    private bool ArePrereqsMet(QuestDef q)
    {
        if (q.prereqQuestIds != null)
        {
            for (int i = 0; i < q.prereqQuestIds.Length; i++)
            {
                string pid = q.prereqQuestIds[i];
                if (!string.IsNullOrEmpty(pid) && !IsQuestCompleted(pid)) return false;
            }
        }
        if (q.prereqFlags != null)
        {
            for (int i = 0; i < q.prereqFlags.Length; i++)
            {
                string f = q.prereqFlags[i];
                if (!string.IsNullOrEmpty(f) && !HasStoryFlag(f)) return false;
            }
        }
        return true;
    }

    private void CompleteQuest(QuestDef q)
    {
        QuestProgressRecord rec = EnsureRecord(q.id);
        if (rec.status == (int)QuestStatus.Completed) return;
        rec.status = (int)QuestStatus.Completed;

        if (q.setFlagsOnComplete != null)
        {
            for (int i = 0; i < q.setFlagsOnComplete.Length; i++)
            {
                string f = q.setFlagsOnComplete[i];
                if (!string.IsNullOrEmpty(f) && _storyFlags.Add(f))
                    OnStoryFlagSet?.Invoke(f);
            }
        }

        ResolveReferences();
        string rewardText = GrantRewards(q.rewards);

        if (q.showBannerOnComplete)
        {
            string bEyebrow = QBanner(q);
            _bannerEyebrow = string.IsNullOrEmpty(bEyebrow) ? GameLocalization25D.T("HOÀN THÀNH NHIỆM VỤ", "QUEST COMPLETE") : bEyebrow;
            _bannerTitle = QTitle(q);
            string nextLbl = QNext(q);
            string nextSuffix = !string.IsNullOrEmpty(nextLbl) ? GameLocalization25D.T($"  —  Tiếp theo: {nextLbl}", $"  —  Next: {nextLbl}") : "";
            _bannerSub = $"{rewardText}{nextSuffix}";
            _bannerDuration = 5.0f;
            _bannerTimer = _bannerDuration;
        }
        if (!string.IsNullOrEmpty(rewardText))
        {
            string prefix = q.category == "Discovery"
                ? GameLocalization25D.T($"Thưởng khám phá ({QTitle(q)}): ", $"Discovery Reward ({QTitle(q)}): ")
                : GameLocalization25D.T($"Hoàn thành [{QTitle(q)}]! Nhận ", $"Completed [{QTitle(q)}]! Received ");
            ShowToast($"{prefix}{rewardText}", 4.0f);
        }

        OnQuestCompleted?.Invoke(q);
        EvaluateUnlocksAndAutoPin(announce: true);
    }

    private string GrantRewards(QuestRewardDef r)
    {
        if (r == null) return "";
        List<string> parts = new List<string>();
        if (inventory != null)
        {
            if (r.exp > 0 || r.moneyVnd > 0)
            {
                bool lvl = inventory.AddExpAndMoney(r.exp, r.moneyVnd);
                if (r.exp > 0) parts.Add($"+{r.exp} EXP" + (lvl ? " (LÊN CẤP!)" : ""));
                if (r.moneyVnd > 0) parts.Add($"+{r.moneyVnd:N0}đ");
            }
            if (r.gold > 0)
            {
                inventory.AddExpAndGold(0, r.gold);
                parts.Add($"+{r.gold} G");
            }
            if (r.restoreHp > 0 || r.restoreStamina > 0 || r.restoreHunger > 0)
            {
                inventory.RestoreVitals(r.restoreHp, r.restoreStamina, r.restoreHunger);
                if (r.restoreHp > 0) parts.Add($"+{r.restoreHp} HP");
                if (r.restoreStamina > 0) parts.Add($"+{r.restoreStamina} Thể lực");
                if (r.restoreHunger > 0) parts.Add($"+{r.restoreHunger} Đói");
            }
            if (r.items != null)
            {
                for (int i = 0; i < r.items.Length; i++)
                {
                    QuestRewardItemDef it = r.items[i];
                    if (it == null || string.IsNullOrEmpty(it.id)) continue;
                    if (EquipmentCatalog25D.TryGet(it.id, out EquipmentCatalog25D.EquipmentEntry eqEntry))
                    {
                        PlayerInventoryStatus25D.InventoryItem eqItem = EquipmentCatalog25D.CreateInventoryItem(eqEntry);
                        eqItem.quantity = Mathf.Max(1, it.quantity);
                        if (!string.IsNullOrEmpty(it.displayName)) eqItem.displayName = it.displayName;
                        if (!string.IsNullOrEmpty(it.description)) eqItem.description = it.description;
                        inventory.AddItem(eqItem);
                        parts.Add(eqItem.displayName);
                    }
                    else
                    {
                        inventory.AddItem(new PlayerInventoryStatus25D.InventoryItem
                        {
                            id = it.id,
                            displayName = string.IsNullOrEmpty(it.displayName) ? it.id : it.displayName,
                            description = it.description ?? "",
                            category = QuestEnumUtil.ParseItemCategory(it.category),
                            quantity = Mathf.Max(1, it.quantity),
                            healHp = it.healHp,
                            restoreStamina = it.restoreStamina,
                            restoreHunger = it.restoreHunger,
                            icon = PlayerInventoryStatus25D.ResolveItemIconFallback(it.id)
                        });
                        parts.Add(it.quantity > 1 ? $"{it.displayName} x{it.quantity}" : it.displayName);
                    }
                }
            }
        }
        return string.Join("  •  ", parts);
    }

    private void SyncFromLiveStateSilent()
    {
        if (zoneManager != null && zoneManager.IsInFantasia)
            SetStoryFlagSilent(FlagMetPerona);
        if (inventory == null) return;
        for (int i = 0; i < _catalog.Count; i++)
        {
            QuestDef q = _catalog[i];
            QuestProgressRecord rec = GetRecord(q.id);
            if (rec == null || rec.status != (int)QuestStatus.Active) continue;
            for (int j = 0; j < q.objectives.Length; j++)
            {
                QuestObjectiveDef oDef = q.objectives[j];
                ObjectiveProgressRecord oRec = EnsureObjectiveRecord(rec, oDef.id);
                if (oRec.completed) continue;
                ObjectiveType ot = QuestEnumUtil.ParseObjectiveType(oDef.type);
                if (ot == ObjectiveType.CollectItem && oDef.targetId != "*")
                {
                    int owned = CountInventoryItem(oDef.targetId);
                    if (owned >= Mathf.Max(1, oDef.targetCount)) { oRec.currentCount = oDef.targetCount; oRec.completed = true; }
                }
                else if (ot == ObjectiveType.ExchangeGold && inventory.FantasiaGold >= Mathf.Max(1, oDef.targetCount))
                {
                    oRec.currentCount = Mathf.Max(1, oDef.targetCount);
                    oRec.completed = true;
                }
                else if (ot == ObjectiveType.RecruitCompanion && oDef.targetId != "*")
                {
                    CompanionNPC25D[] comps = FindObjectsByType<CompanionNPC25D>(FindObjectsInactive.Include);
                    for (int c = 0; c < comps.Length; c++)
                    {
                        if (comps[c] != null && comps[c].IsRecruited &&
                            QuestEnumUtil.MatchesTarget(oDef.targetId, comps[c].gameObject.name, comps[c].NpcName))
                        {
                            oRec.currentCount = Mathf.Max(1, oDef.targetCount);
                            oRec.completed = true;
                            break;
                        }
                    }
                }
            }
        }
    }

    private int CountInventoryItem(string pattern)
    {
        if (inventory == null) return 0;
        int total = 0;
        for (int i = 0; i < inventory.Items.Count; i++)
        {
            var it = inventory.Items[i];
            if (it != null && QuestEnumUtil.MatchesTarget(pattern, it.id, it.displayName))
                total += Mathf.Max(1, it.quantity);
        }
        return total;
    }

    private void EnsureValidTrackedQuest()
    {
        if (!string.IsNullOrEmpty(_trackedQuestId) && _catalogById.TryGetValue(_trackedQuestId, out QuestDef cur))
        {
            if (GetQuestStatus(cur.id) == QuestStatus.Active && !cur.hiddenInLog) return;
        }
        // Prefer active Main quest, then any active visible quest, else last completed Main quest
        for (int i = 0; i < _catalog.Count; i++)
            if (!_catalog[i].hiddenInLog && GetQuestStatus(_catalog[i].id) == QuestStatus.Active && QuestEnumUtil.ParseCategory(_catalog[i].category) == QuestCategory.Main)
            { _trackedQuestId = _catalog[i].id; return; }
        for (int i = 0; i < _catalog.Count; i++)
            if (!_catalog[i].hiddenInLog && GetQuestStatus(_catalog[i].id) == QuestStatus.Active)
            { _trackedQuestId = _catalog[i].id; return; }
        for (int i = _catalog.Count - 1; i >= 0; i--)
            if (!_catalog[i].hiddenInLog && GetQuestStatus(_catalog[i].id) == QuestStatus.Completed && QuestEnumUtil.ParseCategory(_catalog[i].category) == QuestCategory.Main)
            { _trackedQuestId = _catalog[i].id; return; }
        _trackedQuestId = "";
    }

    // ==================== SAVE / LOAD & V1 MIGRATION ====================

    public StoryQuestSaveData ExportSaveData()
    {
        List<QuestProgressRecord> copied = new List<QuestProgressRecord>(_records.Count);
        foreach (var kv in _records)
        {
            QuestProgressRecord r = new QuestProgressRecord
            {
                questId = kv.Value.questId,
                status = kv.Value.status,
                shownHintIds = new List<string>(kv.Value.shownHintIds)
            };
            for (int i = 0; i < kv.Value.objectives.Count; i++)
            {
                var o = kv.Value.objectives[i];
                r.objectives.Add(new ObjectiveProgressRecord
                {
                    objectiveId = o.objectiveId,
                    currentCount = o.currentCount,
                    completed = o.completed
                });
            }
            copied.Add(r);
        }

        bool ch1Done = IsQuestCompleted(QuestIdChapter1);
        return new StoryQuestSaveData
        {
            version = 2,
            trackedQuestId = _trackedQuestId,
            questRecords = copied,
            storyFlags = new List<string>(_storyFlags),
            trackerCollapsed = _trackerCollapsed,
            // Legacy fields synced for backward compatibility
            activeQuestId = string.IsNullOrEmpty(_trackedQuestId) ? QuestIdChapter1 : _trackedQuestId,
            ch1Stage = (int)CurrentStage,
            everPickedKnife = IsObjDone(QuestIdChapter1, "pick_knife"),
            talkedNonko = IsObjDone(QuestIdChapter1, "talk_nonko"),
            talkedYuna = IsObjDone(QuestIdChapter1, "talk_yuna"),
            talkedFoxGirl = IsObjDone(QuestIdChapter1, "talk_fox_girl"),
            talkedSchoolgirl = IsObjDone(QuestIdChapter1, "talk_schoolgirl"),
            everBoughtFood = IsObjDone(QuestIdChapter1, "buy_food"),
            everExchangedGold = IsObjDone(QuestIdChapter1, "exchange_gold"),
            sideBonusClaimed = IsQuestCompleted(QuestIdRealWorldChat),
            ch1Completed = ch1Done
        };
    }

    public void ImportSaveData(StoryQuestSaveData data)
    {
        if (data == null)
        {
            ResetForNewGame();
            return;
        }

        _records.Clear();
        _storyFlags.Clear();
        _bannerTimer = 0f;
        _trackerCollapsed = data.trackerCollapsed;

        if (data.questRecords != null && data.questRecords.Count > 0)
        {
            for (int i = 0; i < data.questRecords.Count; i++)
            {
                QuestProgressRecord src = data.questRecords[i];
                if (src == null || string.IsNullOrEmpty(src.questId)) continue;
                QuestProgressRecord dst = new QuestProgressRecord
                {
                    questId = src.questId,
                    status = src.status,
                    shownHintIds = src.shownHintIds != null ? new List<string>(src.shownHintIds) : new List<string>()
                };
                if (src.objectives != null)
                {
                    for (int j = 0; j < src.objectives.Count; j++)
                    {
                        var o = src.objectives[j];
                        if (o != null && !string.IsNullOrEmpty(o.objectiveId))
                            dst.objectives.Add(new ObjectiveProgressRecord { objectiveId = o.objectiveId, currentCount = o.currentCount, completed = o.completed });
                    }
                }
                _records[dst.questId] = dst;
            }
            if (data.storyFlags != null)
                for (int i = 0; i < data.storyFlags.Count; i++)
                    if (!string.IsNullOrEmpty(data.storyFlags[i])) _storyFlags.Add(data.storyFlags[i]);
            _trackedQuestId = data.trackedQuestId ?? "";
        }
        else
        {
            // Auto-migrate legacy v1 save data into v2 generic records!
            MigrateLegacyV1(data);
        }

        EvaluateUnlocksAndAutoPin(announce: false);
        SyncFromLiveStateSilent();
    }

    private void MigrateLegacyV1(StoryQuestSaveData data)
    {
        if (_catalogById.ContainsKey(QuestIdChapter1))
        {
            QuestProgressRecord ch1 = EnsureRecord(QuestIdChapter1);
            ch1.status = data.ch1Completed ? (int)QuestStatus.Completed : (int)QuestStatus.Active;
            SetObjFlag(ch1, "pick_knife", data.everPickedKnife || data.ch1Completed);
            SetObjFlag(ch1, "talk_nonko", data.talkedNonko || data.ch1Completed);
            SetObjFlag(ch1, "talk_yuna", data.talkedYuna || data.ch1Completed);
            SetObjFlag(ch1, "talk_fox_girl", data.talkedFoxGirl || data.ch1Completed);
            SetObjFlag(ch1, "talk_schoolgirl", data.talkedSchoolgirl || data.ch1Completed);
            SetObjFlag(ch1, "buy_food", data.everBoughtFood || data.ch1Completed);
            SetObjFlag(ch1, "exchange_gold", data.everExchangedGold || data.ch1Completed);
            SetObjFlag(ch1, "enter_fantasia", data.ch1Completed);
            if (data.ch1Completed)
            {
                _storyFlags.Add("CH1_COMPLETED");
                _storyFlags.Add("ENTERED_FANTASIA_PREPARED");
                _storyFlags.Add("CH1_WAKEUP_DONE");
                _storyFlags.Add("CH1_YUNA_NAME_KNOWN");
                _storyFlags.Add("CH1_PERONA_NAME_KNOWN");
                _storyFlags.Add("CH1_ARRIVAL_DONE");
            }
        }
        if (data.sideBonusClaimed && _catalogById.ContainsKey(QuestIdRealWorldChat))
        {
            QuestProgressRecord sq = EnsureRecord(QuestIdRealWorldChat);
            sq.status = (int)QuestStatus.Completed;
            SetObjFlag(sq, "chat_neighbor", true);
            _storyFlags.Add("SQ_REAL_WORLD_CHAT_DONE");
        }
        _trackedQuestId = QuestIdChapter1;
    }

    public void ResetForNewGame()
    {
        _records.Clear();
        _storyFlags.Clear();
        _dismissedCutscenesInSession.Clear();
        _cutsceneDelay = 0f;
        _trackedQuestId = "";
        _trackerCollapsed = false;
        _bannerTimer = 0f;
        SetLogOpen(false);
        QuestNavigation25D.Instance?.StopNavigation(false);
        EvaluateUnlocksAndAutoPin(announce: false);
        SyncFromLiveStateSilent();
    }

    // ==================== HELPERS ====================

    private QuestProgressRecord GetRecord(string questId)
    {
        if (string.IsNullOrEmpty(questId)) return null;
        _records.TryGetValue(questId, out QuestProgressRecord r);
        return r;
    }

    private QuestProgressRecord EnsureRecord(string questId)
    {
        if (!_records.TryGetValue(questId, out QuestProgressRecord r))
        {
            r = new QuestProgressRecord { questId = questId, status = (int)QuestStatus.Locked };
            _records[questId] = r;
        }
        return r;
    }

    private static ObjectiveProgressRecord EnsureObjectiveRecord(QuestProgressRecord rec, string objId)
    {
        for (int i = 0; i < rec.objectives.Count; i++)
            if (rec.objectives[i].objectiveId == objId) return rec.objectives[i];
        var nr = new ObjectiveProgressRecord { objectiveId = objId, currentCount = 0, completed = false };
        rec.objectives.Add(nr);
        return nr;
    }

    private static void SetObjFlag(QuestProgressRecord rec, string objId, bool done)
    {
        var o = EnsureObjectiveRecord(rec, objId);
        o.completed = done;
        o.currentCount = done ? 1 : 0;
    }

    private bool IsObjDone(string questId, string objId)
    {
        QuestProgressRecord rec = GetRecord(questId);
        if (rec == null) return false;
        for (int i = 0; i < rec.objectives.Count; i++)
            if (rec.objectives[i].objectiveId == objId) return rec.objectives[i].completed;
        return false;
    }

    private static bool ArePreviousObjectivesDone(QuestDef q, QuestProgressRecord rec, int idx)
    {
        for (int i = 0; i < idx; i++)
        {
            if (q.objectives[i].optional) continue;
            if (!EnsureObjectiveRecord(rec, q.objectives[i].id).completed) return false;
        }
        return true;
    }

    private static bool AreAllOtherRequiredDone(QuestDef q, QuestProgressRecord rec, string excludeId)
    {
        for (int i = 0; i < q.objectives.Length; i++)
        {
            if (q.objectives[i].optional || q.objectives[i].id == excludeId) continue;
            if (!EnsureObjectiveRecord(rec, q.objectives[i].id).completed) return false;
        }
        return true;
    }

    private static bool AreAllNonFinalRequiredDone(QuestDef q, QuestProgressRecord rec)
    {
        for (int i = 0; i < q.objectives.Length; i++)
        {
            if (q.objectives[i].optional || q.objectives[i].onlyWhenOthersDone) continue;
            if (!EnsureObjectiveRecord(rec, q.objectives[i].id).completed) return false;
        }
        return true;
    }

    private static bool AreAllRequiredDone(QuestDef q, QuestProgressRecord rec)
    {
        for (int i = 0; i < q.objectives.Length; i++)
        {
            if (q.objectives[i].optional) continue;
            if (!EnsureObjectiveRecord(rec, q.objectives[i].id).completed) return false;
        }
        return true;
    }

    private static QuestObjectiveDef GetFirstIncompleteObjective(QuestDef q, QuestProgressRecord rec)
    {
        for (int i = 0; i < q.objectives.Length; i++)
        {
            if (q.objectives[i].optional) continue;
            if (!EnsureObjectiveRecord(rec, q.objectives[i].id).completed) return q.objectives[i];
        }
        return q.objectives.Length > 0 ? q.objectives[0] : null;
    }

    public float GetQuestProgressRatio(string questId)
    {
        if (!_catalogById.TryGetValue(questId, out QuestDef q)) return 0f;
        QuestProgressRecord rec = GetRecord(questId);
        if (rec == null) return 0f;
        if (rec.status == (int)QuestStatus.Completed) return 1f;
        int reqTotal = 0;
        float doneSum = 0f;
        for (int i = 0; i < q.objectives.Length; i++)
        {
            if (q.objectives[i].optional) continue;
            reqTotal++;
            var oRec = EnsureObjectiveRecord(rec, q.objectives[i].id);
            doneSum += oRec.completed ? 1f : Mathf.Clamp01(oRec.currentCount / (float)Mathf.Max(1, q.objectives[i].targetCount));
        }
        return reqTotal > 0 ? Mathf.Clamp01(doneSum / reqTotal) : 0f;
    }

    private void CountRequired(QuestDef q, QuestProgressRecord rec, out int done, out int total)
    {
        done = 0; total = 0;
        for (int i = 0; i < q.objectives.Length; i++)
        {
            if (q.objectives[i].optional) continue;
            total++;
            if (EnsureObjectiveRecord(rec, q.objectives[i].id).completed) done++;
        }
    }

    private string BuildTrackerSubHint(QuestDef q, QuestProgressRecord rec, QuestObjectiveDef activeObj)
    {
        if (activeObj == null) return QNext(q) ?? "";
        if (!string.IsNullOrEmpty(activeObj.groupTag))
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < q.objectives.Length; i++)
            {
                if (q.objectives[i].groupTag != activeObj.groupTag) continue;
                bool done = EnsureObjectiveRecord(rec, q.objectives[i].id).completed;
                string shortName = q.objectives[i].targetId.Split('|')[0];
                if (shortName.Length > 0) shortName = char.ToUpper(shortName[0]) + shortName.Substring(1);
                if (sb.Length > 0) sb.Append("  •  ");
                sb.Append(done ? $"✓ {shortName}" : $"○ {shortName}");
            }
            if (sb.Length > 0) return sb.ToString();
        }
        if (activeObj.targetCount > 1)
        {
            int cur = EnsureObjectiveRecord(rec, activeObj.id).currentCount;
            return $"{OHint(q, activeObj)} ({cur}/{activeObj.targetCount})".Trim();
        }
        return OHint(q, activeObj);
    }

    private void AwardExpSilent(int expGain)
    {
        if (inventory == null || expGain <= 0) return;
        bool leveled = inventory.AddExpAndMoney(expGain, 0);
        if (leveled) ShowToast($"LÊN CẤP! Lv.{inventory.Level}", 2.8f);
    }

    private void ShowToast(string msg, float dur = 2.8f)
    {
        if (hud != null) hud.ShowToast(msg, dur);
    }

    // ==================== INPUT & UI ====================

    private void SetLogOpen(bool open)
    {
        if (_logOpen == open) return;
        _logOpen = open;
        ResolveReferences();
        if (hud != null) hud.SetExternalPanelOpen(open);
        if (open)
        {
            if (string.IsNullOrEmpty(_selectedLogQuestId) && !string.IsNullOrEmpty(_trackedQuestId))
                _selectedLogQuestId = _trackedQuestId;
        }
    }

    private void Update()
    {
        bool drawerOpenNow = NPCDrawer25D.Instance != null && NPCDrawer25D.Instance.IsOpen;
        if (_bannerTimer > 0f && !GameTitleMenu25D.IsOverlayOpen && !drawerOpenNow)
            _bannerTimer -= Time.unscaledDeltaTime;

        if (GameTitleMenu25D.IsOverlayOpen) return;
        if (hud != null && hud.IsHiddenForTitle) return;
        if (Keyboard.current == null) return;

        if (_logOpen)
        {
            if (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.qKey.wasPressedThisFrame)
                SetLogOpen(false);
            return;
        }

        bool otherPanelOpen = (hud != null && hud.IsAnyPanelOpen)
            || GameMiniMap25D.IsMapOpen
            || (NPCDrawer25D.Instance != null && NPCDrawer25D.Instance.IsOpen)
            || (FriendshipSystem25D.Instance != null && FriendshipSystem25D.Instance.IsMenuOpen);
        if (!otherPanelOpen && Keyboard.current.qKey.wasPressedThisFrame)
            SetLogOpen(true);

        UpdateAutoCutscenes(otherPanelOpen);
    }

    private void UpdateAutoCutscenes(bool otherPanelOpen)
    {
        if (GameSaveSystem25D.IsExplorationMode || _logOpen || otherPanelOpen || zoneManager == null || zoneManager.IsTransitioning)
        {
            _cutsceneDelay = 0f;
            return;
        }

        bool ch1Active = GetQuestStatus(QuestIdChapter1) == QuestStatus.Active;
        bool ch2Active = GetQuestStatus(QuestIdChapter2) == QuestStatus.Active;
        if (!ch1Active && !ch2Active)
        {
            _cutsceneDelay = 0f;
            return;
        }

        var z = zoneManager.CurrentZone;
        if (z != _lastCutsceneZone)
        {
            _lastCutsceneZone = z;
            _cutsceneDelay = 0f;
            _dismissedCutscenesInSession.Remove("CH1_NIGHT_CALL");
            _dismissedCutscenesInSession.Remove("CH1_ARRIVAL_FANTASIA");
            _dismissedCutscenesInSession.Remove("CH2_BACK_TO_HALLWAY");
            _dismissedCutscenesInSession.Remove("CH2_FRIDAY_MORNING");
            _dismissedCutscenesInSession.Remove("CH2_WOLF_TRACE");
            _dismissedCutscenesInSession.Remove("CH2_SOUND_TEST");
            _dismissedCutscenesInSession.Remove("CH2_ELEVATOR_ENDING");
        }

        string entryId = null;
        string portraitObj = null;
        float waitSec = 0.40f;

        if (ch1Active)
        {
            if (z == ZoneTransitionManager25D.ActiveZone.MainHouse && !HasStoryFlag("CH1_WAKEUP_DONE") && !_dismissedCutscenesInSession.Contains("CH1_INTRO_WAKEUP"))
            {
                entryId = "CH1_INTRO_WAKEUP";
                waitSec = 0.45f;
            }
            else if (z == ZoneTransitionManager25D.ActiveZone.MainHouse && HasStoryFlag("CH1_DINNER_DONE") && !HasStoryFlag("CH1_NIGHT_CALL_DONE") && !_dismissedCutscenesInSession.Contains("CH1_NIGHT_CALL"))
            {
                entryId = "CH1_NIGHT_CALL";
                waitSec = 0.35f;
            }
            else if (z == ZoneTransitionManager25D.ActiveZone.FantasiaForest && !HasStoryFlag("CH1_ARRIVAL_DONE") && !_dismissedCutscenesInSession.Contains("CH1_ARRIVAL_FANTASIA"))
            {
                entryId = "CH1_ARRIVAL_FANTASIA";
                portraitObj = "StreetGirl_NPC";
                waitSec = 0.40f;
            }
        }
        else if (ch2Active)
        {
            if (z == ZoneTransitionManager25D.ActiveZone.Hallway && HasStoryFlag("CH2_CHIEF_PLAN_DONE") && !HasStoryFlag("CH2_RETURN_HALLWAY_DONE") && !_dismissedCutscenesInSession.Contains("CH2_BACK_TO_HALLWAY"))
            {
                entryId = "CH2_BACK_TO_HALLWAY";
                waitSec = 0.40f;
            }
            else if (z == ZoneTransitionManager25D.ActiveZone.MainHouse && HasStoryFlag("CH2_RETURN_HALLWAY_DONE") && !HasStoryFlag("CH2_FRIDAY_DONE") && !_dismissedCutscenesInSession.Contains("CH2_FRIDAY_MORNING"))
            {
                entryId = "CH2_FRIDAY_MORNING";
                waitSec = 0.40f;
            }
            else if (z == ZoneTransitionManager25D.ActiveZone.FantasiaForest && HasStoryFlag("CH2_BLACKSMITH_DONE") && IsObjDone(QuestIdChapter2, "hunt_wolves") && !IsObjDone(QuestIdChapter2, "defeat_wolf_king") && !HasStoryFlag("CH2_WOLF_TRACE_DONE") && !_dismissedCutscenesInSession.Contains("CH2_WOLF_TRACE"))
            {
                entryId = "CH2_WOLF_TRACE";
                waitSec = 0.55f;
            }
            else if (z == ZoneTransitionManager25D.ActiveZone.FantasiaForest && HasStoryFlag("CH2_BLACKSMITH_DONE") && IsObjDone(QuestIdChapter2, "defeat_wolf_king") && !HasStoryFlag("CH2_SOUND_TEST_DONE") && !_dismissedCutscenesInSession.Contains("CH2_SOUND_TEST"))
            {
                entryId = "CH2_SOUND_TEST";
                waitSec = 0.55f;
            }
            else if (z == ZoneTransitionManager25D.ActiveZone.Hallway && HasStoryFlag("CH2_CITY_REPORT_DONE") && !HasStoryFlag("CH2_ELEVATOR_DONE") && !_dismissedCutscenesInSession.Contains("CH2_ELEVATOR_ENDING"))
            {
                entryId = "CH2_ELEVATOR_ENDING";
                portraitObj = "Neighbor2_NPC";
                waitSec = 0.45f;
            }
        }

        if (string.IsNullOrEmpty(entryId))
        {
            _cutsceneDelay = 0f;
            return;
        }

        _cutsceneDelay += Time.unscaledDeltaTime;
        if (_cutsceneDelay < waitSec) return;
        _cutsceneDelay = 0f;

        StoryDialogueEntry entry = StoryDialogue25D.FindById(entryId);
        if (entry == null) return;
        Sprite fallbackPortrait = !string.IsNullOrEmpty(portraitObj) ? NpcAvatarLoader25D.GetCustomAvatar(portraitObj) : null;
        string capturedId = entryId;
        NPCDrawer25D.EnsureInstance(hud).OpenStandalone(
            this,
            entry,
            fallbackPortrait,
            onFinished: null,
            onDismissed: () =>
            {
                _dismissedCutscenesInSession.Add(capturedId);
                if (capturedId == "CH1_NIGHT_CALL" && !HasStoryFlag("CH1_NIGHT_CALL_DONE"))
                    ShowToast("Vào lại căn hộ bất cứ lúc nào để nghe tiếp đoạn gọi điện cho Ruri.", 3.0f);
                else if (capturedId == "CH1_ARRIVAL_FANTASIA" && !HasStoryFlag("CH1_ARRIVAL_DONE"))
                    ShowToast("Vào lại Rừng Khởi Đầu để xem tiếp đoạn kết Chương 1.", 3.0f);
                else if (capturedId == "CH2_ELEVATOR_ENDING" && !HasStoryFlag("CH2_ELEVATOR_DONE"))
                    ShowToast("Vào lại Hành lang tầng 3 để nghe nốt đoạn ghi âm cùng chị Nonko.", 3.0f);
            });
    }

    private void OnGUI()
    {
        if (GameTitleMenu25D.IsOverlayOpen) return;
        if (hud != null && hud.IsHiddenForTitle) return;

        GUI.depth = _logOpen ? -300 : -120;
        InitStyles();
        Matrix4x4 prevMatrix = ResponsiveGUI25D.Begin(out float vw, out float vh);
        _lastGuiScale = ResponsiveGUI25D.LastScale;
        Rect safe = ResponsiveGUI25D.GetSafeRect(vw, vh);

        if (_logOpen)
        {
            _trackerRect = Rect.zero;
            DrawQuestLogModal(vw, vh, safe);
            ResponsiveGUI25D.End(prevMatrix);
            return;
        }

        bool blocked = (hud != null && hud.IsAnyPanelOpen)
            || GameMiniMap25D.IsMapOpen
            || (NPCDrawer25D.Instance != null && NPCDrawer25D.Instance.IsOpen)
            || (FriendshipSystem25D.Instance != null && FriendshipSystem25D.Instance.IsMenuOpen);

        if (!blocked && !GameSaveSystem25D.IsExplorationMode)
        {
            DrawQuestTracker(safe);
            if (_bannerTimer > 0f) DrawCompletionBanner(safe);
        }
        else
        {
            _trackerRect = Rect.zero;
        }

        ResponsiveGUI25D.End(prevMatrix);
    }

    private void DrawQuestTracker(Rect safe)
    {
        if (string.IsNullOrEmpty(_trackedQuestId) || !_catalogById.TryGetValue(_trackedQuestId, out QuestDef q))
        {
            _trackerRect = Rect.zero;
            return;
        }
        QuestProgressRecord rec = EnsureRecord(q.id);
        bool done = rec.status == (int)QuestStatus.Completed;
        CountRequired(q, rec, out int doneCnt, out int totalCnt);

        bool compact = ResponsiveGUI25D.IsCompact(safe);
        float w = compact ? Mathf.Min(196f, safe.width * 0.40f) : 228f;
        float topY = GameMiniMap25D.CornerMiniMapBottomY > 0f
            ? GameMiniMap25D.CornerMiniMapBottomY + 8f
            : safe.y + 254f;
        bool autoCollapse = compact && (topY + 124f > safe.yMax - (MobileControls25D.IsVisible ? 200f : 60f));
        bool collapsed = _trackerCollapsed || autoCollapse;
        float h = collapsed ? 28f : (done ? 76f : 124f);
        Rect card = new Rect(safe.xMax - w - 14f, topY, w, h);
        _trackerRect = card;

        DrawBordered(card, _texBg, done ? _texGoldDim : _texGold, 1.2f);

        string chLbl = QChapter(q);
        string tag = string.IsNullOrEmpty(chLbl) ? QuestEnumUtil.GetCategoryLabel(QuestEnumUtil.ParseCategory(q.category)).ToUpperInvariant() : chLbl;
        string hdr = done ? GameLocalization25D.T($"✓  {tag} • XONG", $"✓  {tag} • DONE") : $"✦  {tag}  ({doneCnt}/{Mathf.Max(1, totalCnt)})";
        GUI.Label(new Rect(card.x + 8f, card.y + 4f, card.width - 60f, 20f), hdr, _hdrStyle);

        if (GUI.Button(new Rect(card.xMax - 48f, card.y + 5f, 22f, 17f), "Q", _toggleStyle))
            SetLogOpen(true);
        if (GUI.Button(new Rect(card.xMax - 24f, card.y + 5f, 18f, 17f), collapsed ? "+" : "−", _toggleStyle))
            _trackerCollapsed = !_trackerCollapsed;
        if (collapsed) return;

        GUI.Label(new Rect(card.x + 8f, card.y + 22f, card.width - 16f, 18f), QTitle(q), _titleStyle);
        if (done)
        {
            string nLbl = QNext(q);
            string doneText = string.IsNullOrEmpty(nLbl) ? GameLocalization25D.T("Đã hoàn thành nhiệm vụ.", "Quest completed.") : GameLocalization25D.T($"Tiếp theo: {nLbl}", $"Next: {nLbl}");
            GUI.Label(new Rect(card.x + 8f, card.y + 41f, card.width - 16f, 28f), doneText, _bodyStyle);
            return;
        }

        QuestObjectiveDef activeObj = GetFirstIncompleteObjective(q, rec);
        GUI.Label(new Rect(card.x + 8f, card.y + 39f, card.width - 16f, 30f), activeObj != null ? OLabel(q, activeObj) : "", _bodyStyle);
        GUI.Label(new Rect(card.x + 8f, card.y + 68f, card.width - 16f, 16f), BuildTrackerSubHint(q, rec, activeObj), _subStyle);

        var nav = QuestNavigation25D.EnsureInstance();
        bool navActive = nav != null && nav.IsNavigating && nav.ActiveQuestId == q.id;
        Rect navBtn = new Rect(card.x + 8f, card.y + 87f, card.width - 16f, 24f);
        DrawBordered(navBtn, navActive ? _texGoldDim : _texBtn, navActive ? _texGold : _texSlate, 1f);
        string navText = navActive
            ? GameLocalization25D.T("✕  Hủy dẫn đường", "✕  Stop Tracking")
            : GameLocalization25D.T("➤  Dẫn đường tới mục tiêu", "➤  Navigate to Goal");
        if (GUI.Button(navBtn, navText, _toggleStyle))
        {
            nav.ToggleNavigation(q.id, activeObj != null ? activeObj.id : null);
        }

        Rect track = new Rect(card.x + 8f, card.yMax - 8f, card.width - 16f, 4f);
        GUI.DrawTexture(track, _texTrack);
        float pct = GetQuestProgressRatio(q.id);
        if (pct > 0f) GUI.DrawTexture(new Rect(track.x, track.y, track.width * pct, track.height), _texFill);
    }

    private void DrawQuestLogModal(float vw, float vh, Rect safe)
    {
        GUI.DrawTexture(new Rect(0, 0, vw, vh), _texDim);
        Rect win = ResponsiveGUI25D.FitModal(safe, 820f, 540f, safe.width < 680f ? 8f : 18f);
        DrawBordered(win, _texPanel, _texGold, 2f);

        // Header
        string modalHdr = GameSaveSystem25D.IsExplorationMode
            ? (win.width < 520f ? GameLocalization25D.T("✦ KHÁM PHÁ [Q]", "✦ EXPLORE [Q]") : GameLocalization25D.T("✦ NHIỆM VỤ [Q]  •  CHẾ ĐỘ KHÁM PHÁ (TỰ DO)", "✦ QUESTS [Q]  •  EXPLORATION MODE"))
            : (win.width < 520f ? GameLocalization25D.T("✦ NHIỆM VỤ [Q]", "✦ QUESTS [Q]") : GameLocalization25D.T("✦ NHẬT KÝ NHIỆM VỤ & CỐT TRUYỆN [Q]", "✦ QUEST LOG & STORY [Q]"));
        GUI.Label(new Rect(win.x + 18f, win.y + 12f, win.width - 110f, 28f), modalHdr, _logTitleStyle);
        if (GUI.Button(new Rect(win.xMax - 82f, win.y + 13f, 66f, 26f), GameLocalization25D.T("Đóng", "Close"), _logBtnStyle))
            SetLogOpen(false);

        // Filter tabs (auto-fit evenly on narrow screens!)
        string[] tabs = win.width < 500f
            ? new[] { GameLocalization25D.T("Tất cả", "All"), GameLocalization25D.T("Chính", "Main"), GameLocalization25D.T("Phụ", "Side"), GameLocalization25D.T("Xong", "Done") }
            : new[] { GameLocalization25D.T("Tất cả", "All"), GameLocalization25D.T("Chính tuyến", "Main"), GameLocalization25D.T("Phụ / Khám phá", "Side / Discovery"), GameLocalization25D.T("Đã xong", "Completed") };
        float tabGap = 6f;
        float availTabs = win.width - 36f;
        bool fixedOk = availTabs >= 440f;
        float tx = win.x + 18f;
        for (int i = 0; i < tabs.Length; i++)
        {
            float tw = fixedOk ? (i == 2 ? 124f : 96f) : (availTabs - tabGap * (tabs.Length - 1)) / tabs.Length;
            if (GUI.Button(new Rect(tx, win.y + 46f, tw, 26f), tabs[i], _logTab == i ? _logTabActiveStyle : _logTabStyle))
                _logTab = i;
            tx += tw + tabGap;
        }

        // Filter visible quests
        List<QuestDef> filtered = new List<QuestDef>();
        for (int i = 0; i < _catalog.Count; i++)
        {
            QuestDef q = _catalog[i];
            QuestStatus st = GetQuestStatus(q.id);
            if (st == QuestStatus.Locked) continue;
            if (q.hiddenInLog && st != QuestStatus.Completed) continue;
            QuestCategory cat = QuestEnumUtil.ParseCategory(q.category);
            if (_logTab == 1 && cat != QuestCategory.Main) continue;
            if (_logTab == 2 && cat == QuestCategory.Main) continue;
            if (_logTab == 3 && st != QuestStatus.Completed) continue;
            filtered.Add(q);
        }

        float bodyY = win.y + 82f;
        float bodyH = win.height - 96f;
        float leftW = Mathf.Clamp(win.width * 0.37f, 200f, 300f);

        // Left list panel
        Rect leftPane = new Rect(win.x + 18f, bodyY, leftW, bodyH);
        DrawBordered(leftPane, _texBg, _texSlate, 1f);
        Rect viewRect = new Rect(0, 0, leftW - 22f, Mathf.Max(bodyH - 12f, filtered.Count * 62f + 8f));
        _logListScroll = TouchScrollView25D.BeginScrollView(new Rect(leftPane.x + 4f, leftPane.y + 4f, leftPane.width - 8f, leftPane.height - 8f), _logListScroll, viewRect);
        if (filtered.Count == 0)
        {
            string emptyMsg = GameSaveSystem25D.IsExplorationMode
                ? "Chế độ Khám phá — tự do đi khắp bản đồ, không bắt buộc làm nhiệm vụ."
                : "Chưa có nhiệm vụ nào ở mục này.";
            GUI.Label(new Rect(8f, 12f, viewRect.width - 16f, 48f), emptyMsg, _subStyle);
        }
        else
        {
            if (!filtered.Exists(x => x.id == _selectedLogQuestId))
                _selectedLogQuestId = filtered[0].id;
            for (int i = 0; i < filtered.Count; i++)
            {
                QuestDef q = filtered[i];
                bool sel = q.id == _selectedLogQuestId;
                bool done = IsQuestCompleted(q.id);
                bool pinned = q.id == _trackedQuestId;
                Rect itemR = new Rect(4f, 4f + i * 62f, viewRect.width - 6f, 56f);
                DrawBordered(itemR, sel ? _texCardSel : _texCard, sel ? _texGold : (done ? _texGoldDim : _texSlate), sel ? 1.5f : 1f);
                string statusTag = done ? GameLocalization25D.T("✓ Xong", "✓ Done") : (pinned ? GameLocalization25D.T("★ Đang ghim", "★ Pinned") : QuestEnumUtil.GetCategoryLabel(QuestEnumUtil.ParseCategory(q.category)));
                GUI.Label(new Rect(itemR.x + 8f, itemR.y + 6f, itemR.width - 16f, 18f), QTitle(q), _logItemTitleStyle);
                GUI.Label(new Rect(itemR.x + 8f, itemR.y + 26f, itemR.width - 16f, 16f), statusTag, _logItemSubStyle);
                Rect bar = new Rect(itemR.x + 8f, itemR.yMax - 8f, itemR.width - 16f, 3f);
                GUI.DrawTexture(bar, _texTrack);
                GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * GetQuestProgressRatio(q.id), bar.height), done ? _texFillDone : _texFill);
                if (GUI.Button(itemR, GUIContent.none, GUIStyle.none))
                    _selectedLogQuestId = q.id;
            }
        }
        GUI.EndScrollView();

        // Right detail panel
        Rect rightPane = new Rect(leftPane.xMax + 14f, bodyY, win.xMax - 18f - (leftPane.xMax + 14f), bodyH);
        DrawBordered(rightPane, _texBg, _texSlate, 1f);
        if (!string.IsNullOrEmpty(_selectedLogQuestId) && _catalogById.TryGetValue(_selectedLogQuestId, out QuestDef selQ))
        {
            QuestProgressRecord rec = EnsureRecord(selQ.id);
            bool done = rec.status == (int)QuestStatus.Completed;
            float innerW = rightPane.width - 34f;
            float contentH = 232f + selQ.objectives.Length * 32f + (selQ.rewards != null ? 90f : 0f);
            _logDetailScroll = TouchScrollView25D.BeginScrollView(new Rect(rightPane.x + 8f, rightPane.y + 8f, rightPane.width - 16f, rightPane.height - 16f), _logDetailScroll, new Rect(0, 0, innerW, Mathf.Max(rightPane.height - 20f, contentH)));

            float y = 6f;
            string chSel = QChapter(selQ);
            string catTxt = (string.IsNullOrEmpty(chSel) ? "" : chSel + "  •  ") + QuestEnumUtil.GetCategoryLabel(QuestEnumUtil.ParseCategory(selQ.category));
            GUI.Label(new Rect(6f, y, innerW - 236f, 18f), catTxt, _hdrStyle);
            var nav = QuestNavigation25D.EnsureInstance();
            if (!done && _trackedQuestId != selQ.id)
            {
                if (GUI.Button(new Rect(innerW - 118f, y - 2f, 114f, 24f), GameLocalization25D.T("★ Ghim theo dõi", "★ Pin Quest"), _logBtnStyle))
                    PinQuest(selQ.id);
            }
            else if (_trackedQuestId == selQ.id)
            {
                GUI.Label(new Rect(innerW - 118f, y, 114f, 20f), GameLocalization25D.T("★ Đang theo dõi", "★ Pinned"), _subStyle);
            }
            y += 22f;
            GUI.Label(new Rect(6f, y, innerW - 12f, 26f), QTitle(selQ), _logTitleStyle);
            y += 28f;
            GUI.Label(new Rect(6f, y, innerW - 12f, 44f), QDesc(selQ) ?? "", _logBodyStyle);
            y += 48f;

            if (!done)
            {
                QuestObjectiveDef firstInc = GetFirstIncompleteObjective(selQ, rec);
                bool isNavSel = nav != null && nav.IsNavigating && nav.ActiveQuestId == selQ.id;
                Rect mainNavBtn = new Rect(6f, y, Mathf.Min(250f, innerW - 12f), 28f);
                DrawBordered(mainNavBtn, isNavSel ? _texGoldDim : _texCardSel, _texGold, 1.2f);
                if (GUI.Button(mainNavBtn, isNavSel ? GameLocalization25D.T("✕  Hủy dẫn đường hiện tại", "✕  Stop Current Navigation") : GameLocalization25D.T("➤  Dẫn đường tới mục tiêu", "➤  Navigate to Goal"), _logBtnStyle))
                {
                    if (isNavSel)
                    {
                        nav.StopNavigation(true);
                    }
                    else
                    {
                        _trackedQuestId = selQ.id;
                        nav.StartNavigation(selQ.id, firstInc != null ? firstInc.id : null, true);
                        SetLogOpen(false);
                    }
                }
                y += 38f;
            }

            GUI.Label(new Rect(6f, y, innerW - 12f, 20f), GameLocalization25D.T("MỤC TIÊU", "OBJECTIVES"), _hdrStyle);
            y += 22f;
            for (int i = 0; i < selQ.objectives.Length; i++)
            {
                QuestObjectiveDef oDef = selQ.objectives[i];
                ObjectiveProgressRecord oRec = EnsureObjectiveRecord(rec, oDef.id);
                string mark = oRec.completed ? "✓" : "○";
                string cnt = oDef.targetCount > 1 ? $" ({oRec.currentCount}/{oDef.targetCount})" : "";
                string opt = oDef.optional ? GameLocalization25D.T(" [Tùy chọn]", " [Optional]") : "";
                bool showObjNav = !done && !oRec.completed;
                float textW = showObjNav ? innerW - 102f : innerW - 18f;
                Color prevC = GUI.contentColor;
                GUI.contentColor = oRec.completed ? new Color(0.56f, 0.94f, 0.64f) : Color.white;
                GUI.Label(new Rect(10f, y, textW, 26f), $"{mark}  {OLabel(selQ, oDef)}{cnt}{opt}", _logObjStyle);
                GUI.contentColor = prevC;
                if (showObjNav)
                {
                    bool objNavActive = nav != null && nav.IsNavigating && nav.ActiveQuestId == selQ.id && nav.ActiveObjectiveId == oDef.id;
                    if (GUI.Button(new Rect(innerW - 86f, y + 1f, 80f, 22f), objNavActive ? GameLocalization25D.T("Đang dẫn", "Active") : GameLocalization25D.T("➤ Dẫn", "➤ Go"), _logBtnStyle))
                    {
                        _trackedQuestId = selQ.id;
                        nav.StartNavigation(selQ.id, oDef.id, true);
                        SetLogOpen(false);
                    }
                }
                y += 28f;
            }

            if (selQ.rewards != null)
            {
                y += 10f;
                GUI.Label(new Rect(6f, y, innerW - 12f, 20f), GameLocalization25D.T("PHẦN THƯỞNG", "REWARDS"), _hdrStyle);
                y += 22f;
                GUI.Label(new Rect(10f, y, innerW - 18f, 48f), FormatRewardPreview(selQ.rewards), _logBodyStyle);
            }
            GUI.EndScrollView();
        }
        else
        {
            GUI.Label(new Rect(rightPane.x + 20f, rightPane.y + 20f, rightPane.width - 40f, 30f), "Chọn một nhiệm vụ để xem chi tiết.", _subStyle);
        }
    }

    private static string FormatRewardPreview(QuestRewardDef r)
    {
        List<string> p = new List<string>();
        if (r.exp > 0) p.Add($"{r.exp} EXP");
        if (r.moneyVnd > 0) p.Add($"{r.moneyVnd:N0}đ");
        if (r.gold > 0) p.Add($"{r.gold} G");
        if (r.restoreHp > 0) p.Add($"+{r.restoreHp} HP");
        if (r.restoreStamina > 0) p.Add($"+{r.restoreStamina} Thể lực");
        if (r.restoreHunger > 0) p.Add($"+{r.restoreHunger} Đói");
        if (r.items != null)
            for (int i = 0; i < r.items.Length; i++)
                if (r.items[i] != null && !string.IsNullOrEmpty(r.items[i].displayName))
                    p.Add($"{r.items[i].displayName} x{Mathf.Max(1, r.items[i].quantity)}");
        return p.Count > 0 ? string.Join("  •  ", p) : "Không có";
    }

    private void DrawCompletionBanner(Rect safe)
    {
        float t = _bannerTimer;
        float alpha = Mathf.Clamp01(Mathf.Min(t / 0.6f, (_bannerDuration - t + 0.1f) / 0.35f));
        float bw = Mathf.Min(560f, safe.width - 32f);
        float bh = 78f;
        Rect r = new Rect(safe.x + (safe.width - bw) * 0.5f, safe.y + 64f, bw, bh);

        Color prev = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, alpha);
        DrawBordered(r, _texBannerBg, _texGold, 2f);
        GUI.Label(new Rect(r.x + 12f, r.y + 8f, r.width - 24f, 18f), _bannerEyebrow, _bannerEyebrowStyle);
        GUI.Label(new Rect(r.x + 12f, r.y + 24f, r.width - 24f, 28f), _bannerTitle, _bannerTitleStyle);
        GUI.Label(new Rect(r.x + 12f, r.y + 52f, r.width - 24f, 20f), _bannerSub, _bannerSubStyle);
        GUI.color = prev;
    }

    private void BuildTextures()
    {
        _texDim = MakeTex(new Color(0f, 0f, 0f, 0.58f));
        _texBg = MakeTex(new Color(0.055f, 0.070f, 0.125f, 0.90f));
        _texPanel = MakeTex(new Color(0.070f, 0.088f, 0.145f, 0.97f));
        _texCard = MakeTex(new Color(0.095f, 0.118f, 0.185f, 0.94f));
        _texCardSel = MakeTex(new Color(0.145f, 0.175f, 0.275f, 0.98f));
        _texGold = MakeTex(new Color(0.93f, 0.77f, 0.38f, 0.96f));
        _texGoldDim = MakeTex(new Color(0.68f, 0.54f, 0.25f, 0.80f));
        _texSlate = MakeTex(new Color(0.32f, 0.38f, 0.52f, 0.72f));
        _texTrack = MakeTex(new Color(0.03f, 0.04f, 0.07f, 0.92f));
        _texFill = MakeTex(new Color(0.32f, 0.82f, 0.92f, 1f));
        _texFillDone = MakeTex(new Color(0.38f, 0.86f, 0.52f, 1f));
        _texBtn = MakeTex(new Color(0.14f, 0.17f, 0.25f, 0.95f));
        _texBannerBg = MakeTex(new Color(0.05f, 0.06f, 0.11f, 0.92f));
    }

    private void InitStyles()
    {
        if (_hdrStyle != null) return;
        _hdrStyle = new GUIStyle(GUI.skin.label) { fontSize = 10, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.98f, 0.84f, 0.45f, 1f) } };
        _titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.96f, 0.96f, 0.99f, 1f) } };
        _bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, wordWrap = true, normal = { textColor = new Color(0.90f, 0.93f, 0.98f, 1f) } };
        _subStyle = new GUIStyle(GUI.skin.label) { fontSize = 10, wordWrap = true, normal = { textColor = new Color(0.72f, 0.78f, 0.90f, 0.92f) } };
        _toggleStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 10, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter,
            padding = new RectOffset(0, 0, 0, 0),
            normal = { textColor = new Color(0.96f, 0.86f, 0.56f), background = _texBtn },
            hover = { textColor = Color.white, background = _texGoldDim }
        };
        _bannerEyebrowStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(0.42f, 0.88f, 0.98f, 1f) } };
        _bannerTitleStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(1f, 0.90f, 0.56f, 1f) } };
        _bannerSubStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(0.90f, 0.94f, 0.99f, 0.96f) } };
        _logTitleStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, 0.89f, 0.54f, 1f) } };
        _logTabStyle = new GUIStyle(GUI.skin.button) { fontSize = 11, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(0.84f, 0.88f, 0.96f), background = _texCard }, hover = { textColor = Color.white, background = _texCardSel } };
        _logTabActiveStyle = new GUIStyle(_logTabStyle) { normal = { textColor = new Color(1f, 0.92f, 0.62f), background = _texGoldDim } };
        _logItemTitleStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
        _logItemSubStyle = new GUIStyle(GUI.skin.label) { fontSize = 10, normal = { textColor = new Color(0.76f, 0.82f, 0.94f) } };
        _logBodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true, normal = { textColor = new Color(0.88f, 0.91f, 0.97f) } };
        _logObjStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true, normal = { textColor = Color.white } };
        _logBtnStyle = new GUIStyle(GUI.skin.button) { fontSize = 11, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(1f, 0.90f, 0.56f), background = _texBtn }, hover = { textColor = Color.white, background = _texGoldDim } };
    }

    private static void DrawBordered(Rect r, Texture2D bg, Texture2D border, float t)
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
