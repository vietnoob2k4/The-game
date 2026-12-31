using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Real JSON save/load system (6 slots: Slot 0 = Auto-Save, Slots 1..5 = Manual Save)
/// plus PlayerPrefs-backed game settings. Tracks real progress % from discovered zones,
/// character level, recruited companions (max 4), and Arena duels won.
/// </summary>
[DisallowMultipleComponent]
public class GameSaveSystem25D : MonoBehaviour
{
    public const int TotalSlots = 6; // 0 = AUTO, 1..5 = Manual
    public const int AutoSaveSlotIndex = 0;

    public enum GameDifficulty
    {
        Easy = 0,    // Dễ: HP x2.0, ATK x1.0
        Medium = 1,  // Vừa: HP x3.0, ATK x1.5
        Hard = 2,    // Khó: HP x4.5, ATK x2.0
        Extreme = 3  // Cực Khó: HP x7.0, ATK x3.0
    }

    public enum GameMode
    {
        Story = 0,       // Cốt truyện: theo nhiệm vụ, lời thoại kịch bản, mở lối Fantasia qua Perona
        Exploration = 1  // Khám phá: tự do đi khắp hai thế giới, không cần tuân theo cốt truyện
    }

    public const string DefaultPlayerName = "Bạn";
    public const int MaxPlayerNameLength = 20;

    [Serializable]
    public class CompanionSaveRecord
    {
        public string objectName;
        public bool recruited;
        public bool waiting;
        public bool duelWon;
        public string parentName;
        public float posX;
        public float posY;
    }

    [Serializable]
    public class SaveSlotData
    {
        public int slotIndex;
        public bool isAutoSave;
        public string savedAtIso;
        public string savedAtDisplay;
        public float playtimeSeconds;
        public int progressPercent;

        public string zoneName;
        public string zoneLabel;
        public float playerX;
        public float playerY;
        public int facingDir;
        public int outfitType;
        public string equippedOutfitId;
        public string playerName = DefaultPlayerName;
        public int gameMode = (int)GameMode.Story;
        public int difficulty = -1; // -1 = legacy save without per-slot difficulty

        public PlayerInventoryStatus25D.PlayerStatsSaveData stats;
        public List<string> visitedZones = new List<string>();
        public List<CompanionSaveRecord> companions = new List<CompanionSaveRecord>();
        public int recruitedCount;
        public int defeatedDuelistsCount;
        public StoryQuestManager25D.StoryQuestSaveData storyQuest;
        public PlayerSkillSystem25D.SkillSaveData skills;
        public FriendshipSystem25D.FriendshipSaveData friendship;
        public FantasiaGardenMap25D.GardenSaveData garden;
        public AchievementSaveData achievements;
        public List<string> openedChests = new List<string>();
    }

    [Serializable]
    public class GameSettingsData
    {
        public float masterVolume = 0.85f;
        public float musicVolume = 0.72f;
        public float sfxVolume = 0.85f;
        public float ambientVolume = 0.65f;
        public float zoomSensitivity = 0.45f;
        public float uiScale = 1.0f;
        public float cameraSmooth = 0.14f;
        public bool fullscreen = false;
        public bool showHotkeys = true;
        public int touchControlMode = 0; // 0=Auto, 1=AlwaysOn, 2=Off
        public bool allowContents = false;
        public bool autoSelectTarget = false;
        public int difficulty = (int)GameDifficulty.Easy;
        public int language = (int)GameLocalization25D.GameLanguage.Vietnamese; // 0=VI, 1=EN
    }

    private struct CompanionInitialState
    {
        public CompanionNPC25D npc;
        public Transform originalParent;
        public Vector2 originalLocalPos;
    }

    [Header("Scene References")]
    [SerializeField] private ZoneTransitionManager25D zoneManager;
    [SerializeField] private PlayerMover25D playerMover;
    [SerializeField] private PlayerInventoryStatus25D inventory;
    [SerializeField] private PlayerSpriteAnimator25D playerAnimator;
    [SerializeField] private CameraFollow25D cameraFollow;
    [SerializeField] private GameHUD25D hud;

    private const string PrefMasterVol = "Fantasia_MasterVol";
    private const string PrefMusicVol = "Fantasia_MusicVol";
    private const string PrefSfxVol = "Fantasia_SfxVol";
    private const string PrefAmbVol = "Fantasia_AmbVol";
    private const string PrefZoomSens = "Fantasia_ZoomSens";
    private const string PrefUiScale = "Fantasia_UiScale";
    private const string PrefCamSmooth = "Fantasia_CamSmooth";
    private const string PrefFullscreen = "Fantasia_Fullscreen";
    private const string PrefShowHotkeys = "Fantasia_ShowHotkeys";
    private const string PrefTouchMode = "Fantasia_TouchMode";
    private const string PrefAllowContents = "Fantasia_AllowContents";
    private const string PrefAutoSelectTarget = "Fantasia_AutoSelectTarget";
    private const string PrefDifficulty = "Fantasia_Difficulty";

    private static bool _allowContentsLoaded;
    private static bool _allowContentsCached;
    private static bool _autoSelectTargetLoaded;
    private static bool _autoSelectTargetCached;
    private static bool _difficultyLoaded;
    private static GameDifficulty _difficultyCached = GameDifficulty.Easy;

    public static event Action<GameDifficulty> OnDifficultyChanged;
    public static event Action<GameMode> OnGameModeChanged;

    public static string PlayerName { get; private set; } = DefaultPlayerName;
    public static bool HasCustomPlayerName =>
        !string.IsNullOrWhiteSpace(PlayerName) &&
        !string.Equals(PlayerName.Trim(), DefaultPlayerName, StringComparison.OrdinalIgnoreCase);

    private static GameMode _currentGameMode = GameMode.Story;
    public static GameMode CurrentGameMode
    {
        get => _currentGameMode;
        private set
        {
            if (_currentGameMode == value) return;
            _currentGameMode = value;
            OnGameModeChanged?.Invoke(_currentGameMode);
        }
    }
    public static bool IsExplorationMode => _currentGameMode == GameMode.Exploration;

    public static string SanitizePlayerName(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return DefaultPlayerName;
        string clean = raw.Replace("\r", "").Replace("\n", "").Replace("\t", " ").Trim();
        while (clean.Contains("  ")) clean = clean.Replace("  ", " ");
        if (clean.Length > MaxPlayerNameLength) clean = clean.Substring(0, MaxPlayerNameLength).Trim();
        return string.IsNullOrEmpty(clean) ? DefaultPlayerName : clean;
    }

    public static void SetPlayerName(string raw) => PlayerName = SanitizePlayerName(raw);

    public static string GetGameModeLabel(GameMode mode)
    {
        return mode == GameMode.Exploration
            ? GameLocalization25D.T("Khám phá", "Exploration")
            : GameLocalization25D.T("Cốt truyện", "Story");
    }

    public static string GetGameModeDescription(GameMode mode)
    {
        return mode == GameMode.Exploration
            ? GameLocalization25D.T(
                "Tự do đi lại, mở sẵn lối tới Fantasia và không bắt buộc làm theo cốt truyện.",
                "Roam freely with Fantasia unlocked immediately — no story gates required.")
            : GameLocalization25D.T(
                "Trải nghiệm mạch truyện từng bước, lời thoại kịch bản và nhiệm vụ Chương 1–2.",
                "Follow the guided story scenes, scripted dialogue, and Chapter 1–2 quests.");
    }

    public static GameDifficulty CurrentDifficulty
    {
        get
        {
            if (!_difficultyLoaded)
            {
                _difficultyCached = (GameDifficulty)Mathf.Clamp(PlayerPrefs.GetInt(PrefDifficulty, (int)GameDifficulty.Easy), 0, 3);
                _difficultyLoaded = true;
            }
            return _difficultyCached;
        }
        private set
        {
            bool changed = !_difficultyLoaded || _difficultyCached != value;
            _difficultyCached = value;
            _difficultyLoaded = true;
            if (changed) OnDifficultyChanged?.Invoke(_difficultyCached);
        }
    }

    public static float EnemyHpMultiplier => GetEnemyHpMultiplier(CurrentDifficulty);
    public static float EnemyAtkMultiplier => GetEnemyAtkMultiplier(CurrentDifficulty);

    public static float GetEnemyHpMultiplier(GameDifficulty d)
    {
        switch (d)
        {
            case GameDifficulty.Medium: return 3.0f;
            case GameDifficulty.Hard: return 4.5f;
            case GameDifficulty.Extreme: return 7.0f;
            default: return 2.0f; // Easy = doubled original HP
        }
    }

    public static float GetEnemyAtkMultiplier(GameDifficulty d)
    {
        switch (d)
        {
            case GameDifficulty.Medium: return 1.5f;
            case GameDifficulty.Hard: return 2.0f;
            case GameDifficulty.Extreme: return 3.0f;
            default: return 1.0f;
        }
    }

    public static int ScaleEnemyHp(int baseHp)
    {
        return Mathf.Max(1, Mathf.RoundToInt(Mathf.Max(1, baseHp) * EnemyHpMultiplier));
    }

    public static int ScaleEnemyAtk(int baseAtk)
    {
        return Mathf.Max(1, Mathf.RoundToInt(Mathf.Max(1, baseAtk) * EnemyAtkMultiplier));
    }

    public static string GetDifficultyLabel(GameDifficulty d)
    {
        switch (d)
        {
            case GameDifficulty.Medium: return GameLocalization25D.T("Vừa", "Normal");
            case GameDifficulty.Hard: return GameLocalization25D.T("Khó", "Hard");
            case GameDifficulty.Extreme: return GameLocalization25D.T("Cực Khó", "Extreme");
            default: return GameLocalization25D.T("Dễ", "Easy");
        }
    }

    public static string GetDifficultySummary(GameDifficulty d)
    {
        float hp = GetEnemyHpMultiplier(d);
        float atk = GetEnemyAtkMultiplier(d);
        return $"HP ×{hp:0.0}  •  ATK ×{atk:0.0}";
    }

    public static bool IsAllowContentsEnabled
    {
        get
        {
            if (!_allowContentsLoaded)
            {
                _allowContentsCached = PlayerPrefs.GetInt(PrefAllowContents, 0) == 1;
                _allowContentsLoaded = true;
            }
            return _allowContentsCached;
        }
        private set
        {
            _allowContentsCached = value;
            _allowContentsLoaded = true;
        }
    }

    public static bool IsAutoSelectTargetEnabled
    {
        get
        {
            if (!_autoSelectTargetLoaded)
            {
                _autoSelectTargetCached = PlayerPrefs.GetInt(PrefAutoSelectTarget, 0) == 1;
                _autoSelectTargetLoaded = true;
            }
            return _autoSelectTargetCached;
        }
        private set
        {
            _autoSelectTargetCached = value;
            _autoSelectTargetLoaded = true;
        }
    }

    private readonly HashSet<string> _visitedZones = new HashSet<string>();
    private readonly List<CompanionInitialState> _initialCompanions = new List<CompanionInitialState>();
    private SaveSlotData[] _cachedSummaries = new SaveSlotData[TotalSlots];
    private float _playtimeSeconds;
    private bool _sessionStarted;
    private bool _suppressAutoSave;
    private float _lastAutoSaveTime = -999f;

    public GameSettingsData Settings { get; private set; } = new GameSettingsData();
    public float PlaytimeSeconds => _playtimeSeconds;
    public int VisitedZoneCount => _visitedZones.Count;
    public bool HasActiveSession => _sessionStarted;
    public bool IsSuppressingAutoSave => _suppressAutoSave;
    public bool HasVisitedZone(ZoneTransitionManager25D.ActiveZone zone) => _visitedZones.Contains(zone.ToString());

    public bool HasVisitedFantasia
    {
        get
        {
            foreach (string zName in _visitedZones)
            {
                if (Enum.TryParse(zName, out ZoneTransitionManager25D.ActiveZone z)
                    && ZoneTransitionManager25D.IsFantasiaZone(z))
                {
                    return true;
                }
            }
            return false;
        }
    }

    private static string SaveDir => Path.Combine(Application.persistentDataPath, "Saves");

    private void Awake()
    {
        ResolveReferences();
        LoadSettings();
        ApplySettings();
        SnapshotInitialCompanions();
        RefreshSlotCache();

        if (zoneManager != null)
        {
            zoneManager.OnZoneEntered += HandleZoneEntered;
        }
    }

    private void OnDestroy()
    {
        if (zoneManager != null)
        {
            zoneManager.OnZoneEntered -= HandleZoneEntered;
        }
    }

    private void Update()
    {
        if (_sessionStarted && !GameTitleMenu25D.IsOverlayOpen)
        {
            _playtimeSeconds += Time.unscaledDeltaTime;
        }
    }

    public void ResolveReferences()
    {
        if (zoneManager == null) zoneManager = FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        if (playerMover == null) playerMover = FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        if (inventory == null) inventory = FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        if (playerAnimator == null) playerAnimator = FindAnyObjectByType<PlayerSpriteAnimator25D>(FindObjectsInactive.Include);
        if (cameraFollow == null) cameraFollow = FindAnyObjectByType<CameraFollow25D>(FindObjectsInactive.Include);
        if (hud == null) hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
    }

    private void SnapshotInitialCompanions()
    {
        _initialCompanions.Clear();
        CompanionNPC25D[] all = FindObjectsByType<CompanionNPC25D>(FindObjectsInactive.Include);
        for (int i = 0; i < all.Length; i++)
        {
            CompanionNPC25D c = all[i];
            if (c == null) continue;
            Vector2 origPos = new Vector2(c.transform.localPosition.x, c.transform.localPosition.y);
            c.SetOriginalHome(c.transform.parent, origPos);
            _initialCompanions.Add(new CompanionInitialState
            {
                npc = c,
                originalParent = c.transform.parent,
                originalLocalPos = origPos
            });
        }
    }

    private void HandleZoneEntered(ZoneTransitionManager25D.ActiveZone zone)
    {
        string zName = zone.ToString();
        bool newlyDiscovered = _visitedZones.Add(zName);

        if (_sessionStarted && !_suppressAutoSave && !GameTitleMenu25D.IsOverlayOpen)
        {
            if (newlyDiscovered || (Time.realtimeSinceStartup - _lastAutoSaveTime >= 20f))
            {
                SaveToSlot(AutoSaveSlotIndex, silent: true);
                _lastAutoSaveTime = Time.realtimeSinceStartup;
            }
        }
    }

    public void RefreshSlotCache()
    {
        for (int i = 0; i < TotalSlots; i++)
        {
            _cachedSummaries[i] = ReadSlotFromDisk(i);
        }
    }

    public SaveSlotData GetSlotSummary(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= TotalSlots) return null;
        return _cachedSummaries[slotIndex];
    }

    public int CountOccupiedSlots()
    {
        int cnt = 0;
        for (int i = 0; i < TotalSlots; i++)
        {
            if (_cachedSummaries[i] != null) cnt++;
        }
        return cnt;
    }

    public int GetMostRecentSlotIndex()
    {
        int bestIdx = -1;
        DateTime bestTime = DateTime.MinValue;
        for (int i = 0; i < TotalSlots; i++)
        {
            SaveSlotData d = _cachedSummaries[i];
            if (d == null) continue;
            if (DateTime.TryParse(d.savedAtIso, out DateTime dt))
            {
                if (bestIdx < 0 || dt > bestTime)
                {
                    bestTime = dt;
                    bestIdx = i;
                }
            }
            else if (bestIdx < 0)
            {
                bestIdx = i;
            }
        }
        return bestIdx;
    }

    public int CalculateLiveProgressPercent()
    {
        int totalZones = Enum.GetValues(typeof(ZoneTransitionManager25D.ActiveZone)).Length;
        float zoneRatio = totalZones > 0 ? Mathf.Clamp01(_visitedZones.Count / (float)totalZones) : 0f;

        int lv = inventory != null ? inventory.Level : 1;
        float levelRatio = Mathf.Clamp01((lv - 1) / 9f);

        int recruited = 0;
        int duelsWon = 0;
        CompanionNPC25D[] all = FindObjectsByType<CompanionNPC25D>(FindObjectsInactive.Include);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] == null) continue;
            if (all[i].IsRecruited) recruited++;
            if (all[i].IsDuelWon) duelsWon++;
        }
        float compRatio = Mathf.Clamp01(recruited / (float)CompanionNPC25D.MaxRecruitedCompanions);
        float duelRatio = Mathf.Clamp01(duelsWon / 3f);

        if (IsExplorationMode)
        {
            float expTotal = (zoneRatio * 48f) + (levelRatio * 20f) + (compRatio * 20f) + (duelRatio * 12f);
            return Mathf.Clamp(Mathf.RoundToInt(expTotal), _sessionStarted ? 1 : 0, 100);
        }
        float questRatio = StoryQuestManager25D.Instance != null ? StoryQuestManager25D.Instance.MainStoryProgressRatio : 0f;
        float total = (zoneRatio * 42f) + (levelRatio * 18f) + (compRatio * 18f) + (duelRatio * 12f) + (questRatio * 10f);
        return Mathf.Clamp(Mathf.RoundToInt(total), _sessionStarted ? 1 : 0, 100);
    }

    public void StartNewGame()
    {
        StartNewGame(PlayerName, CurrentGameMode, CurrentDifficulty);
    }

    public void StartNewGame(string playerName, GameMode mode, GameDifficulty difficulty)
    {
        ResolveReferences();
        _suppressAutoSave = true;
        _playtimeSeconds = 0f;
        _visitedZones.Clear();
        _visitedZones.Add(ZoneTransitionManager25D.ActiveZone.MainHouse.ToString());

        PlayerName = SanitizePlayerName(playerName);
        CurrentGameMode = mode;
        Settings.difficulty = Mathf.Clamp((int)difficulty, 0, 3);
        SaveSettings();

        if (inventory != null) inventory.ResetForNewGame();
        PlayerSkillSystem25D skillSys = playerMover != null ? playerMover.GetComponent<PlayerSkillSystem25D>() : null;
        if (skillSys != null) skillSys.ResetForNewGame();
        if (StoryQuestManager25D.Instance != null) StoryQuestManager25D.Instance.ResetForNewGame();
        if (FriendshipSystem25D.Instance != null) FriendshipSystem25D.Instance.ResetForNewGame();
        if (AchievementManager25D.Instance != null) AchievementManager25D.Instance.ResetForNewGame();
        FantasiaGardenMap25D.ResetForNewGame();
        TreasureChestSystem25D.ResetForNewGame();
        if (playerAnimator != null) playerAnimator.SetOutfit(PlayerSpriteAnimator25D.OutfitType.BlackTactical);

        for (int i = 0; i < _initialCompanions.Count; i++)
        {
            CompanionInitialState init = _initialCompanions[i];
            if (init.npc != null) init.npc.ResetForNewGame(init.originalParent, init.originalLocalPos);
        }

        if (zoneManager != null)
        {
            zoneManager.ApplyLoadedZone(
                ZoneTransitionManager25D.ActiveZone.MainHouse,
                zoneManager.GetMainHouseSpawnLocal(),
                PlayerSpriteAnimator25D.FacingDirection.SE,
                relocateCompanions: false);
        }

        _sessionStarted = true;
        _suppressAutoSave = false;

        if (hud != null)
        {
            string modeTxt = mode == GameMode.Exploration
                ? "Chế độ Khám phá — tự do đi khắp hai thế giới!"
                : "Chế độ Cốt truyện (5,000,000đ)";
            hud.ShowToast($"Chào {PlayerName}! {modeTxt} • Độ khó: {GetDifficultyLabel(difficulty)}", 3.6f);
        }
    }

    public bool SaveToSlot(int slotIndex, bool silent = false)
    {
        if (slotIndex < 0 || slotIndex >= TotalSlots) return false;
        if (OnlineSessionManager25D.IsSessionActive)
        {
            if (!silent && hud != null) hud.ShowToast("Không thể lưu tiến độ chơi đơn khi đang ở phòng Online.", 2.6f);
            return false;
        }
        ResolveReferences();

        try
        {
            Directory.CreateDirectory(SaveDir);
            DateTime now = DateTime.Now;
            ZoneTransitionManager25D.ActiveZone curZone = zoneManager != null
                ? zoneManager.CurrentZone
                : ZoneTransitionManager25D.ActiveZone.MainHouse;
            _visitedZones.Add(curZone.ToString());

            SaveSlotData data = new SaveSlotData
            {
                slotIndex = slotIndex,
                isAutoSave = slotIndex == AutoSaveSlotIndex,
                savedAtIso = now.ToString("o"),
                savedAtDisplay = now.ToString("dd/MM/yyyy HH:mm"),
                playtimeSeconds = _playtimeSeconds,
                zoneName = curZone.ToString(),
                zoneLabel = ZoneTransitionManager25D.GetZoneDisplayName(curZone),
                playerX = playerMover != null ? playerMover.transform.localPosition.x : 0f,
                playerY = playerMover != null ? playerMover.transform.localPosition.y : 0f,
                facingDir = playerAnimator != null ? (int)playerAnimator.CurrentFacing : 0,
                outfitType = playerAnimator != null ? (int)playerAnimator.CurrentOutfit : 0,
                equippedOutfitId = playerAnimator != null ? playerAnimator.WardrobeOutfitId : "",
                playerName = PlayerName,
                gameMode = (int)CurrentGameMode,
                difficulty = (int)CurrentDifficulty,
                stats = inventory != null ? inventory.ExportSaveData() : new PlayerInventoryStatus25D.PlayerStatsSaveData(),
                visitedZones = new List<string>(_visitedZones),
                storyQuest = StoryQuestManager25D.Instance != null ? StoryQuestManager25D.Instance.ExportSaveData() : null,
                skills = playerMover != null && playerMover.GetComponent<PlayerSkillSystem25D>() != null
                    ? playerMover.GetComponent<PlayerSkillSystem25D>().ExportSaveData()
                    : null,
                friendship = FriendshipSystem25D.Instance != null ? FriendshipSystem25D.Instance.ExportSaveData() : null,
                garden = FantasiaGardenMap25D.ExportSaveData(),
                achievements = AchievementManager25D.EnsureInstance().ExportSaveData(),
                openedChests = TreasureChestSystem25D.ExportOpenedList()
            };

            int recruited = 0;
            int duelsWon = 0;
            CompanionNPC25D[] all = FindObjectsByType<CompanionNPC25D>(FindObjectsInactive.Include);
            for (int i = 0; i < all.Length; i++)
            {
                CompanionNPC25D c = all[i];
                if (c == null) continue;
                if (c.IsRecruited) recruited++;
                if (c.IsDuelWon) duelsWon++;
                data.companions.Add(new CompanionSaveRecord
                {
                    objectName = c.gameObject.name,
                    recruited = c.IsRecruited,
                    waiting = c.IsWaiting,
                    duelWon = c.IsDuelWon,
                    parentName = c.transform.parent != null ? c.transform.parent.name : "",
                    posX = c.transform.localPosition.x,
                    posY = c.transform.localPosition.y
                });
            }
            data.recruitedCount = recruited;
            data.defeatedDuelistsCount = duelsWon;
            data.progressPercent = CalculateLiveProgressPercent();

            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(GetSlotPath(slotIndex), json);
            _cachedSummaries[slotIndex] = data;

            if (!silent && hud != null)
            {
                string label = slotIndex == AutoSaveSlotIndex ? "Tự động lưu" : $"Ô lưu {slotIndex}";
                hud.ShowToast($"Đã lưu thành công vào [{label}] ({data.progressPercent}% tiến độ)!", 2.8f);
            }
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[GameSaveSystem25D] Save failed for slot {slotIndex}: {ex.Message}");
            if (!silent && hud != null) hud.ShowToast("Lỗi khi lưu game!");
            return false;
        }
    }

    public bool LoadFromSlot(int slotIndex)
    {
        SaveSlotData data = ReadSlotFromDisk(slotIndex);
        if (data == null) return false;

        ResolveReferences();
        _suppressAutoSave = true;

        _playtimeSeconds = Mathf.Max(0f, data.playtimeSeconds);
        PlayerName = SanitizePlayerName(data.playerName);
        CurrentGameMode = (GameMode)Mathf.Clamp(data.gameMode, 0, 1);
        if (IsExplorationMode) QuestNavigation25D.Instance?.StopNavigation(false);
        if (data.difficulty >= 0 && data.difficulty <= 3)
        {
            Settings.difficulty = data.difficulty;
            SaveSettings();
        }
        _visitedZones.Clear();
        if (data.visitedZones != null)
        {
            for (int i = 0; i < data.visitedZones.Count; i++)
            {
                if (!string.IsNullOrEmpty(data.visitedZones[i])) _visitedZones.Add(data.visitedZones[i]);
            }
        }

        if (inventory != null && data.stats != null)
        {
            inventory.ImportSaveData(data.stats);
        }
        PlayerSkillSystem25D loadedSkillSys = playerMover != null ? playerMover.GetComponent<PlayerSkillSystem25D>() : null;
        if (loadedSkillSys != null)
        {
            loadedSkillSys.ImportSaveData(data.skills);
        }
        if (StoryQuestManager25D.Instance != null)
        {
            StoryQuestManager25D.Instance.ImportSaveData(data.storyQuest);
        }
        if (FriendshipSystem25D.Instance != null)
        {
            FriendshipSystem25D.Instance.ImportSaveData(data.friendship);
        }
        AchievementManager25D.EnsureInstance().ImportSaveData(data.achievements);
        FantasiaGardenMap25D.ImportSaveData(data.garden);
        TreasureChestSystem25D.ImportOpenedList(data.openedChests);
        if (playerAnimator != null)
        {
            if (!string.IsNullOrEmpty(data.equippedOutfitId))
                playerAnimator.SetOutfitById(data.equippedOutfitId);
            else
                playerAnimator.SetOutfit((PlayerSpriteAnimator25D.OutfitType)Mathf.Clamp(data.outfitType, 0, 2));
        }

        // Restore companions before/after swapping zone
        Dictionary<string, CompanionSaveRecord> recMap = new Dictionary<string, CompanionSaveRecord>();
        if (data.companions != null)
        {
            for (int i = 0; i < data.companions.Count; i++)
            {
                CompanionSaveRecord r = data.companions[i];
                if (r != null && !string.IsNullOrEmpty(r.objectName)) recMap[r.objectName] = r;
            }
        }

        for (int i = 0; i < _initialCompanions.Count; i++)
        {
            CompanionInitialState init = _initialCompanions[i];
            if (init.npc == null) continue;
            if (recMap.TryGetValue(init.npc.gameObject.name, out CompanionSaveRecord rec))
            {
                GameObject parentGo = !string.IsNullOrEmpty(rec.parentName) ? GameObject.Find(rec.parentName) : null;
                if (parentGo == null) parentGo = init.originalParent != null ? init.originalParent.gameObject : null;
                if (parentGo != null && init.npc.transform.parent != parentGo.transform)
                {
                    init.npc.transform.SetParent(parentGo.transform, false);
                }
                init.npc.transform.localPosition = new Vector3(rec.posX, rec.posY, 0f);
                init.npc.ApplySaveState(rec.recruited, rec.waiting, rec.duelWon);
            }
            else
            {
                init.npc.ResetForNewGame(init.originalParent, init.originalLocalPos);
            }
        }

        if (!Enum.TryParse(data.zoneName, out ZoneTransitionManager25D.ActiveZone zone))
        {
            zone = ZoneTransitionManager25D.ActiveZone.MainHouse;
        }

        Vector2 loadPos = new Vector2(data.playerX, data.playerY);
        bool fellBackFromLocked = false;
        if (!IsExplorationMode && ZoneTransitionManager25D.IsContentGatedZone(zone) && !IsAllowContentsEnabled)
        {
            fellBackFromLocked = true;
            zone = zone == ZoneTransitionManager25D.ActiveZone.FantasiaNinjaVillage
                ? ZoneTransitionManager25D.ActiveZone.FantasiaJapan
                : ZoneTransitionManager25D.ActiveZone.FantasiaForest;
            loadPos = zoneManager != null ? zoneManager.GetSafeFallbackSpawnLocal(zone) : Vector2.zero;
        }
        _visitedZones.Add(zone.ToString());
        if (StoryQuestManager25D.Instance != null && (HasVisitedFantasia || ZoneTransitionManager25D.IsFantasiaZone(zone)))
        {
            StoryQuestManager25D.Instance.SetStoryFlagSilent(StoryQuestManager25D.FlagMetPerona);
        }

        if (zoneManager != null)
        {
            zoneManager.ApplyLoadedZone(
                zone,
                loadPos,
                (PlayerSpriteAnimator25D.FacingDirection)Mathf.Clamp(data.facingDir, 0, 3),
                relocateCompanions: false);
        }

        _cachedSummaries[slotIndex] = data;
        _sessionStarted = true;
        _suppressAutoSave = false;

        if (hud != null)
        {
            if (fellBackFromLocked)
            {
                hud.ShowToast($"Đã đưa về {ZoneTransitionManager25D.GetZoneDisplayName(zone)} (bật Allow Contents trong Cài đặt để vào lại vùng khóa).", 3.8f);
            }
            else
            {
                string label = slotIndex == AutoSaveSlotIndex ? "Tự động lưu" : $"Ô lưu {slotIndex}";
                hud.ShowToast($"Đã tải [{label}] — {data.zoneLabel} ({data.progressPercent}%)", 2.8f);
            }
        }
        return true;
    }

    public bool DeleteSlot(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= TotalSlots) return false;
        try
        {
            string p = GetSlotPath(slotIndex);
            if (File.Exists(p)) File.Delete(p);
            _cachedSummaries[slotIndex] = null;
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[GameSaveSystem25D] Delete failed for slot {slotIndex}: {ex.Message}");
            return false;
        }
    }

    private SaveSlotData ReadSlotFromDisk(int slotIndex)
    {
        try
        {
            string p = GetSlotPath(slotIndex);
            if (!File.Exists(p)) return null;
            string json = File.ReadAllText(p);
            if (string.IsNullOrWhiteSpace(json)) return null;
            return JsonUtility.FromJson<SaveSlotData>(json);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[GameSaveSystem25D] Could not read slot {slotIndex}: {ex.Message}");
            return null;
        }
    }

    private static string GetSlotPath(int slotIndex)
    {
        return Path.Combine(SaveDir, $"slot_{slotIndex}.json");
    }

    public void LoadSettings()
    {
        Settings = new GameSettingsData
        {
            masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMasterVol, 0.85f)),
            musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMusicVol, 0.72f)),
            sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefSfxVol, 0.85f)),
            ambientVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefAmbVol, 0.65f)),
            zoomSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(PrefZoomSens, 0.45f), 0.15f, 1.25f),
            uiScale = Mathf.Clamp(PlayerPrefs.GetFloat(PrefUiScale, 1.0f), 0.85f, 1.20f),
            cameraSmooth = Mathf.Clamp(PlayerPrefs.GetFloat(PrefCamSmooth, 0.14f), 0f, 0.35f),
            fullscreen = PlayerPrefs.GetInt(PrefFullscreen, Screen.fullScreen ? 1 : 0) == 1,
            showHotkeys = PlayerPrefs.GetInt(PrefShowHotkeys, 1) == 1,
            touchControlMode = Mathf.Clamp(PlayerPrefs.GetInt(PrefTouchMode, 0), 0, 2),
            allowContents = PlayerPrefs.GetInt(PrefAllowContents, 0) == 1,
            autoSelectTarget = PlayerPrefs.GetInt(PrefAutoSelectTarget, 0) == 1,
            difficulty = Mathf.Clamp(PlayerPrefs.GetInt(PrefDifficulty, (int)GameDifficulty.Easy), 0, 3),
            language = Mathf.Clamp(PlayerPrefs.GetInt(GameLocalization25D.PrefLanguage, (int)GameLocalization25D.GameLanguage.Vietnamese), 0, 1)
        };
        IsAllowContentsEnabled = Settings.allowContents;
        IsAutoSelectTargetEnabled = Settings.autoSelectTarget;
        CurrentDifficulty = (GameDifficulty)Settings.difficulty;
        GameLocalization25D.SetLanguage((GameLocalization25D.GameLanguage)Settings.language, savePrefs: false);
    }

    public void SaveSettings()
    {
        PlayerPrefs.SetFloat(PrefMasterVol, Settings.masterVolume);
        PlayerPrefs.SetFloat(PrefMusicVol, Settings.musicVolume);
        PlayerPrefs.SetFloat(PrefSfxVol, Settings.sfxVolume);
        PlayerPrefs.SetFloat(PrefAmbVol, Settings.ambientVolume);
        PlayerPrefs.SetFloat(PrefZoomSens, Settings.zoomSensitivity);
        PlayerPrefs.SetFloat(PrefUiScale, Settings.uiScale);
        PlayerPrefs.SetFloat(PrefCamSmooth, Settings.cameraSmooth);
        PlayerPrefs.SetInt(PrefFullscreen, Settings.fullscreen ? 1 : 0);
        PlayerPrefs.SetInt(PrefShowHotkeys, Settings.showHotkeys ? 1 : 0);
        PlayerPrefs.SetInt(PrefTouchMode, Mathf.Clamp(Settings.touchControlMode, 0, 2));
        PlayerPrefs.SetInt(PrefAllowContents, Settings.allowContents ? 1 : 0);
        PlayerPrefs.SetInt(PrefAutoSelectTarget, Settings.autoSelectTarget ? 1 : 0);
        PlayerPrefs.SetInt(PrefDifficulty, Mathf.Clamp(Settings.difficulty, 0, 3));
        PlayerPrefs.SetInt(GameLocalization25D.PrefLanguage, Mathf.Clamp(Settings.language, 0, 1));
        PlayerPrefs.Save();
        ApplySettings();
    }

    public void ResetSettingsDefaults()
    {
        Settings = new GameSettingsData();
        SaveSettings();
    }

    public void ApplySettings()
    {
        IsAllowContentsEnabled = Settings.allowContents;
        IsAutoSelectTargetEnabled = Settings.autoSelectTarget;
        CurrentDifficulty = (GameDifficulty)Mathf.Clamp(Settings.difficulty, 0, 3);
        GameLocalization25D.SetLanguage((GameLocalization25D.GameLanguage)Mathf.Clamp(Settings.language, 0, 1), savePrefs: false);
        AudioListener.volume = Mathf.Clamp01(Settings.masterVolume);
        GameAudioManager25D.SetBusVolumes(Settings.masterVolume, Settings.musicVolume, Settings.sfxVolume, Settings.ambientVolume);
        ResponsiveGUI25D.UserScaleMultiplier = Mathf.Clamp(Settings.uiScale, 0.85f, 1.20f);
        if (cameraFollow != null)
        {
            cameraFollow.ScrollZoomSpeed = Mathf.Clamp(Settings.zoomSensitivity, 0.15f, 1.25f);
            cameraFollow.SmoothTime = Mathf.Clamp(Settings.cameraSmooth, 0f, 0.35f);
        }
        if (hud != null)
        {
            hud.ShowHotkeysHint = Settings.showHotkeys;
        }
        MobileControls25D.CurrentMode = (MobileControls25D.TouchMode)Mathf.Clamp(Settings.touchControlMode, 0, 2);
        if (!Application.isEditor && Screen.fullScreen != Settings.fullscreen)
        {
            Screen.fullScreen = Settings.fullscreen;
        }
    }

    public static string FormatPlaytime(float seconds)
    {
        TimeSpan ts = TimeSpan.FromSeconds(Mathf.Max(0f, seconds));
        return $"{(int)ts.TotalHours:00}:{ts.Minutes:00}:{ts.Seconds:00}";
    }
}
