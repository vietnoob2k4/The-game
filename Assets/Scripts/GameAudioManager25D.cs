using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Full-game centralized Audio Engine for Fantasia Chronicles.
/// Self-bootstraps via RuntimeInitializeOnLoadMethod (no scene edits required):
/// - Dual crossfading BGM channels covering 5 Main Menu holiday themes + all 47 game zones
/// - Dual crossfading Environmental Ambience channels (room tone, city, forest, ocean, frost, desert, dungeon)
/// - Live Weather Ambience layer synced to WeatherRain25D (rain, snow gusts, desert sandstorm)
/// - Surface-aware Footstep generator (wood, stone, grass, snow, sand) based on active zone & movement
/// - Dynamic Vehicle Audio loops (motorcycle speed-pitched engine, horse gallop, sailboat glide)
/// - Pooled 8-voice SFX engine with pitch jitter, spam-throttling & milestone BGM ducking
/// - Independent live gain buses (Master, Music, SFX, Ambient) bound to GameSaveSystem25D Settings
/// </summary>
[DisallowMultipleComponent]
public class GameAudioManager25D : MonoBehaviour
{
    private const string BgmPath = "Audio/BGM/";
    private const string AmbPath = "Audio/Ambient/";
    private const string SfxPath = "Audio/SFX/";
    private const int SfxPoolSize = 8;

    public static GameAudioManager25D Instance { get; private set; }

    // Live bus volumes (0..1) controlled by Settings sliders
    private static float _masterVol = 0.85f;
    private static float _musicVol = 0.72f;
    private static float _sfxVol = 0.85f;
    private static float _ambientVol = 0.65f;

    public static float MasterVolume => _masterVol;
    public static float MusicVolume => _musicVol;
    public static float SfxVolume => _sfxVol;
    public static float AmbientVolume => _ambientVol;

    // Channels
    private AudioSource _bgmA;
    private AudioSource _bgmB;
    private bool _bgmUsingA = true;
    private string _currentBgmKey = "";
    private float _bgmFadeT = 1f;
    private float _bgmFadeDuration = 1.15f;
    private float _bgmDuckTimer;
    private float _bgmDuckCurrent = 1f;
    private float _pauseDuckCurrent = 1f;

    private AudioSource _ambA;
    private AudioSource _ambB;
    private bool _ambUsingA = true;
    private string _currentAmbKey = "";
    private float _ambFadeT = 1f;
    private float _ambFadeDuration = 1.4f;

    private AudioSource _weatherSrc;
    private string _currentWeatherKey = "";
    private float _weatherGain;

    private AudioSource _vehicleSrc;
    private string _currentVehicleKey = "";
    private float _vehicleGain;

    private AudioSource[] _sfxPool;
    private int _sfxNextIndex;

    // Caches & throttles
    private readonly Dictionary<string, AudioClip> _clipCache = new Dictionary<string, AudioClip>();
    private readonly Dictionary<string, float> _lastSfxTime = new Dictionary<string, float>();

    // Scene references (auto-resolved lazily)
    private ZoneTransitionManager25D _zoneManager;
    private PlayerInventoryStatus25D _inventory;
    private PlayerMover25D _playerMover;
    private WeatherRain25D _weather;
    private MotorcycleRide25D _motorcycle;
    private HorseRide25D _horse;
    private SailboatRide25D _sailboat;

    private bool _subscribedZone;
    private bool _subscribedInv;

    // Footstep tracking
    private Vector3 _lastPlayerLocalPos;
    private Transform _lastPlayerParent;
    private bool _hasLastPlayerPos;
    private float _stepAccum;
    private float _refResolveTimer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        EnsureInstance();
    }

    public static GameAudioManager25D EnsureInstance()
    {
        if (Instance != null) return Instance;
        Instance = FindAnyObjectByType<GameAudioManager25D>(FindObjectsInactive.Include);
        if (Instance != null) return Instance;
        GameObject go = new GameObject("GameAudioManager25D");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<GameAudioManager25D>();
        return Instance;
    }

    public static void SetBusVolumes(float master, float music, float sfx, float ambient)
    {
        _masterVol = Mathf.Clamp01(master);
        _musicVol = Mathf.Clamp01(music);
        _sfxVol = Mathf.Clamp01(sfx);
        _ambientVol = Mathf.Clamp01(ambient);
        AudioListener.volume = _masterVol;
        if (Instance != null) Instance.ApplyChannelVolumesImmediate();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        LoadSavedVolumesFallback();
        EnsureAudioListener();
        BuildSources();
        SubscribeStaticEvents();
        ResolveSceneReferences();
    }

    private void OnDestroy()
    {
        UnsubscribeStaticEvents();
        UnsubscribeInstanceEvents();
        if (Instance == this) Instance = null;
    }

    private void LoadSavedVolumesFallback()
    {
        _masterVol = Mathf.Clamp01(PlayerPrefs.GetFloat("Fantasia_MasterVol", 0.85f));
        _musicVol = Mathf.Clamp01(PlayerPrefs.GetFloat("Fantasia_MusicVol", 0.72f));
        _sfxVol = Mathf.Clamp01(PlayerPrefs.GetFloat("Fantasia_SfxVol", 0.85f));
        _ambientVol = Mathf.Clamp01(PlayerPrefs.GetFloat("Fantasia_AmbVol", 0.65f));
        AudioListener.volume = _masterVol;
    }

    private void EnsureAudioListener()
    {
        if (FindAnyObjectByType<AudioListener>(FindObjectsInactive.Include) != null) return;
        Camera cam = Camera.main;
        if (cam != null) cam.gameObject.AddComponent<AudioListener>();
        else gameObject.AddComponent<AudioListener>();
    }

    private AudioSource CreateChannel(string childName, bool loop, int priority)
    {
        GameObject go = new GameObject(childName);
        go.transform.SetParent(transform, false);
        AudioSource src = go.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = loop;
        src.spatialBlend = 0f; // Pure crisp 2D mix
        src.priority = priority;
        src.volume = 0f;
        return src;
    }

    private void BuildSources()
    {
        _bgmA = CreateChannel("BGM_A", true, 16);
        _bgmB = CreateChannel("BGM_B", true, 16);
        _ambA = CreateChannel("Ambient_A", true, 64);
        _ambB = CreateChannel("Ambient_B", true, 64);
        _weatherSrc = CreateChannel("WeatherLoop", true, 72);
        _vehicleSrc = CreateChannel("VehicleLoop", true, 80);

        _sfxPool = new AudioSource[SfxPoolSize];
        for (int i = 0; i < SfxPoolSize; i++)
        {
            _sfxPool[i] = CreateChannel($"SFX_{i}", false, 110);
        }
    }

    private void SubscribeStaticEvents()
    {
        WolfEnemy25D.OnAnyEnemyDefeated += HandleEnemyDefeated;
        KnifePickup25D.OnAnyKnifeCollected += HandleKnifeCollected;
        CompanionNPC25D.OnAnyCompanionRecruited += HandleCompanionRecruited;
        CompanionNPC25D.OnAnyDuelWon += HandleCompanionDuelWon;
        FriendshipSystem25D.OnAnyFriendAdded += HandleFriendAdded;
        FantasiaGardenMap25D.OnAnyCropHarvested += HandleCropHarvested;
        NPCDrawer25D.OnAnyDrawerOpened += HandleDrawerOpened;
        StoryQuestManager25D.OnQuestCompleted += HandleQuestCompleted;
        StoryQuestManager25D.OnQuestUpdated += HandleQuestUpdated;
    }

    private void UnsubscribeStaticEvents()
    {
        WolfEnemy25D.OnAnyEnemyDefeated -= HandleEnemyDefeated;
        KnifePickup25D.OnAnyKnifeCollected -= HandleKnifeCollected;
        CompanionNPC25D.OnAnyCompanionRecruited -= HandleCompanionRecruited;
        CompanionNPC25D.OnAnyDuelWon -= HandleCompanionDuelWon;
        FriendshipSystem25D.OnAnyFriendAdded -= HandleFriendAdded;
        FantasiaGardenMap25D.OnAnyCropHarvested -= HandleCropHarvested;
        NPCDrawer25D.OnAnyDrawerOpened -= HandleDrawerOpened;
        StoryQuestManager25D.OnQuestCompleted -= HandleQuestCompleted;
        StoryQuestManager25D.OnQuestUpdated -= HandleQuestUpdated;
    }

    private void UnsubscribeInstanceEvents()
    {
        if (_subscribedZone && _zoneManager != null) _zoneManager.OnZoneEntered -= HandleZoneEntered;
        if (_subscribedInv && _inventory != null)
        {
            _inventory.OnLevelUp -= HandleLevelUp;
            _inventory.OnPlayerDied -= HandlePlayerDied;
            _inventory.OnEquipmentChanged -= HandleEquipmentChanged;
        }
        _subscribedZone = _subscribedInv = false;
    }

    private void ResolveSceneReferences()
    {
        if (_zoneManager == null) _zoneManager = FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        if (_zoneManager != null && !_subscribedZone)
        {
            _zoneManager.OnZoneEntered += HandleZoneEntered;
            _subscribedZone = true;
        }

        if (_inventory == null) _inventory = FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        if (_inventory != null && !_subscribedInv)
        {
            _inventory.OnLevelUp += HandleLevelUp;
            _inventory.OnPlayerDied += HandlePlayerDied;
            _inventory.OnEquipmentChanged += HandleEquipmentChanged;
            _subscribedInv = true;
        }

        if (_playerMover == null) _playerMover = FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        if (_weather == null) _weather = FindAnyObjectByType<WeatherRain25D>(FindObjectsInactive.Include);
        if (_motorcycle == null) _motorcycle = FindAnyObjectByType<MotorcycleRide25D>(FindObjectsInactive.Include);
        if (_horse == null) _horse = FindAnyObjectByType<HorseRide25D>(FindObjectsInactive.Include);
        if (_sailboat == null) _sailboat = FindAnyObjectByType<SailboatRide25D>(FindObjectsInactive.Include);
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        _refResolveTimer -= dt;
        if (_refResolveTimer <= 0f)
        {
            _refResolveTimer = 1.5f;
            ResolveSceneReferences();
        }

        // 1. Determine desired BGM & Ambient keys (Title Screen vs Active Gameplay Zone)
        bool onTitleMusic = GameTitleMenu25D.IsShowingTitleBackdrop;
        bool isPaused = GameTitleMenu25D.IsOverlayOpen && !onTitleMusic;

        string desiredBgm;
        string desiredAmb;
        if (onTitleMusic)
        {
            desiredBgm = GetTitleThemeBgmKey(GameTitleMenu25D.ActiveTitleTheme);
            desiredAmb = "";
        }
        else
        {
            ZoneTransitionManager25D.ActiveZone zone = _zoneManager != null
                ? _zoneManager.CurrentZone
                : ZoneTransitionManager25D.ActiveZone.MainHouse;
            desiredBgm = GetZoneBgmKey(zone);
            desiredAmb = GetZoneAmbientKey(zone);
        }

        if (desiredBgm != _currentBgmKey) SwitchBgm(desiredBgm);
        if (desiredAmb != _currentAmbKey) SwitchAmbient(desiredAmb);

        // 2. Smooth crossfades & ducking (unscaled time so menus/pause fade cleanly)
        if (_bgmFadeT < 1f) _bgmFadeT = Mathf.Min(1f, _bgmFadeT + dt / Mathf.Max(0.1f, _bgmFadeDuration));
        if (_ambFadeT < 1f) _ambFadeT = Mathf.Min(1f, _ambFadeT + dt / Mathf.Max(0.1f, _ambFadeDuration));

        if (_bgmDuckTimer > 0f) _bgmDuckTimer = Mathf.Max(0f, _bgmDuckTimer - dt);
        float targetDuck = _bgmDuckTimer > 0f ? 0.50f : 1f;
        _bgmDuckCurrent = Mathf.MoveTowards(_bgmDuckCurrent, targetDuck, dt * 2.4f);

        float targetPauseDuck = isPaused ? 0.45f : 1f;
        _pauseDuckCurrent = Mathf.MoveTowards(_pauseDuckCurrent, targetPauseDuck, dt * 3.0f);

        // 3. Weather layer (rain / blizzard / desert storm)
        UpdateWeatherAudio(dt, onTitleMusic || isPaused);

        // 4. Footsteps & vehicle loops during live gameplay
        UpdateMovementAndVehicleAudio(dt, onTitleMusic || isPaused);

        ApplyChannelVolumesImmediate();
    }

    private void ApplyChannelVolumesImmediate()
    {
        // BGM crossfade
        float bgmBase = _musicVol * 0.62f * _bgmDuckCurrent * _pauseDuckCurrent;
        AudioSource bgmIn = _bgmUsingA ? _bgmA : _bgmB;
        AudioSource bgmOut = _bgmUsingA ? _bgmB : _bgmA;
        if (bgmIn != null) bgmIn.volume = bgmBase * Mathf.SmoothStep(0f, 1f, _bgmFadeT);
        if (bgmOut != null)
        {
            float outVol = bgmBase * (1f - Mathf.SmoothStep(0f, 1f, _bgmFadeT));
            bgmOut.volume = outVol;
            if (_bgmFadeT >= 1f && bgmOut.isPlaying) bgmOut.Stop();
        }

        // Ambient crossfade
        float ambBase = _ambientVol * 0.44f * _pauseDuckCurrent;
        AudioSource ambIn = _ambUsingA ? _ambA : _ambB;
        AudioSource ambOut = _ambUsingA ? _ambB : _ambA;
        if (ambIn != null) ambIn.volume = string.IsNullOrEmpty(_currentAmbKey) ? 0f : ambBase * Mathf.SmoothStep(0f, 1f, _ambFadeT);
        if (ambOut != null)
        {
            float outVol = ambBase * (1f - Mathf.SmoothStep(0f, 1f, _ambFadeT));
            ambOut.volume = outVol;
            if (_ambFadeT >= 1f && ambOut.isPlaying) ambOut.Stop();
        }

        // Weather & Vehicle
        if (_weatherSrc != null) _weatherSrc.volume = _ambientVol * 0.48f * _weatherGain;
        if (_vehicleSrc != null) _vehicleSrc.volume = _sfxVol * 0.40f * _vehicleGain;
    }

    private void SwitchBgm(string key)
    {
        _currentBgmKey = key ?? "";
        _bgmUsingA = !_bgmUsingA;
        _bgmFadeT = 0f;
        AudioSource target = _bgmUsingA ? _bgmA : _bgmB;
        if (target == null) return;

        if (string.IsNullOrEmpty(_currentBgmKey))
        {
            target.Stop();
            target.clip = null;
            return;
        }
        AudioClip clip = LoadClip(BgmPath + _currentBgmKey);
        if (clip != null)
        {
            target.clip = clip;
            target.volume = 0f;
            target.Play();
        }
    }

    private void SwitchAmbient(string key)
    {
        _currentAmbKey = key ?? "";
        _ambUsingA = !_ambUsingA;
        _ambFadeT = 0f;
        AudioSource target = _ambUsingA ? _ambA : _ambB;
        if (target == null) return;

        if (string.IsNullOrEmpty(_currentAmbKey))
        {
            target.Stop();
            target.clip = null;
            return;
        }
        AudioClip clip = LoadClip(AmbPath + _currentAmbKey);
        if (clip != null)
        {
            target.clip = clip;
            target.volume = 0f;
            target.Play();
        }
    }

    private void UpdateWeatherAudio(float dt, bool mutedByOverlay)
    {
        if (_weatherSrc == null) return;
        string want = "";
        if (!mutedByOverlay && _weather != null)
        {
            if (_weather.IsRaining) want = "amb_rain";
            else if (_weather.IsSnowingHeavy) want = "amb_cold_wind";
            else if (_weather.IsDesertWind) want = "amb_desert_wind";
        }

        if (!string.IsNullOrEmpty(want) && want != _currentWeatherKey)
        {
            AudioClip clip = LoadClip(AmbPath + want);
            if (clip != null)
            {
                _currentWeatherKey = want;
                _weatherSrc.clip = clip;
                if (!_weatherSrc.isPlaying) _weatherSrc.Play();
            }
        }

        float target = string.IsNullOrEmpty(want) ? 0f : 1f;
        _weatherGain = Mathf.MoveTowards(_weatherGain, target, dt * 0.75f);
        if (_weatherGain <= 0.002f && _weatherSrc.isPlaying)
        {
            _weatherSrc.Stop();
            _currentWeatherKey = "";
        }
    }

    private void UpdateMovementAndVehicleAudio(float dt, bool blockedByOverlay)
    {
        if (_playerMover == null || !_playerMover.gameObject.activeInHierarchy || blockedByOverlay || Time.timeScale <= 0.01f)
        {
            _hasLastPlayerPos = false;
            FadeOutVehicle(dt);
            return;
        }

        Transform pt = _playerMover.transform;
        if (!_hasLastPlayerPos || _lastPlayerParent != pt.parent)
        {
            _lastPlayerLocalPos = pt.localPosition;
            _lastPlayerParent = pt.parent;
            _hasLastPlayerPos = true;
            _stepAccum = 0f;
            return;
        }

        float moved = Vector2.Distance(_lastPlayerLocalPos, pt.localPosition);
        _lastPlayerLocalPos = pt.localPosition;

        // Ignore sudden teleports/spawns
        if (moved > 1.2f)
        {
            _stepAccum = 0f;
            return;
        }

        float speed = moved / Mathf.Max(0.001f, Time.deltaTime);
        bool isMoto = _motorcycle != null && _motorcycle.IsRiding;
        bool isCar = CarRide25D.Instance != null && CarRide25D.Instance.IsDriving;
        bool isHorse = _horse != null && _horse.IsRiding;
        bool isBoat = _sailboat != null && _sailboat.IsSailing;

        if (isMoto || isCar || isHorse || isBoat)
        {
            _stepAccum = 0f;
            string vKey = (isMoto || isCar) ? "sfx_loop_moto" : (isHorse ? "sfx_loop_horse" : "sfx_loop_boat");
            if (_currentVehicleKey != vKey)
            {
                AudioClip c = LoadClip(SfxPath + vKey);
                if (c != null)
                {
                    _currentVehicleKey = vKey;
                    _vehicleSrc.clip = c;
                    if (!_vehicleSrc.isPlaying) _vehicleSrc.Play();
                }
            }
            bool moving = speed > 0.25f;
            float targetGain = isCar ? (moving ? 0.85f : 0.32f) : (isMoto ? (moving ? 0.95f : 0.42f) : (moving ? 0.90f : (isBoat ? 0.35f : 0f)));
            _vehicleGain = Mathf.MoveTowards(_vehicleGain, targetGain, dt * 4.0f);
            if (_vehicleSrc != null)
            {
                _vehicleSrc.pitch = isCar
                    ? Mathf.Lerp(0.58f, 0.92f, Mathf.Clamp01(speed / 7.0f))
                    : (isMoto
                        ? Mathf.Lerp(0.86f, 1.26f, Mathf.Clamp01(speed / 5.5f))
                        : (isHorse ? Mathf.Lerp(0.92f, 1.15f, Mathf.Clamp01(speed / 5.0f)) : 1.0f));
            }
            return;
        }

        FadeOutVehicle(dt);

        // Footsteps while walking
        if (moved > 0.001f && (_zoneManager == null || !_zoneManager.IsTransitioning))
        {
            _stepAccum += moved;
            if (_stepAccum >= 0.46f)
            {
                _stepAccum = 0f;
                string stepKey = GetZoneFootstepKey(_zoneManager != null ? _zoneManager.CurrentZone : ZoneTransitionManager25D.ActiveZone.MainHouse);
                PlaySfxInternal(stepKey, 0.34f, 0.90f, 1.12f, 0.16f);
            }
        }
    }

    private void FadeOutVehicle(float dt)
    {
        if (_vehicleSrc == null) return;
        _vehicleGain = Mathf.MoveTowards(_vehicleGain, 0f, dt * 5.0f);
        if (_vehicleGain <= 0.002f && _vehicleSrc.isPlaying)
        {
            _vehicleSrc.Stop();
            _currentVehicleKey = "";
        }
    }

    // ==================== EVENT HANDLERS ====================
    private void HandleZoneEntered(ZoneTransitionManager25D.ActiveZone zone)
    {
        _hasLastPlayerPos = false;
        _stepAccum = 0f;
    }

    private void HandleLevelUp(int level)
    {
        DuckBgm(1.25f);
        PlaySfxInternal("sfx_level_up", 0.92f, 0.98f, 1.02f, 0.35f);
    }

    private void HandlePlayerDied()
    {
        DuckBgm(1.5f);
        PlaySfxInternal("sfx_player_defeat", 0.90f, 0.98f, 1.02f, 0.5f);
    }

    private void HandleEquipmentChanged() => PlaySfxInternal("sfx_equip_gear", 0.72f, 0.94f, 1.06f, 0.08f);

    private void HandleEnemyDefeated(string goName, string enemyName, bool isBoss)
    {
        if (isBoss)
        {
            DuckBgm(1.6f);
            PlaySfxInternal("sfx_boss_defeat", 0.95f, 0.99f, 1.01f, 0.4f);
        }
        else
        {
            PlaySfxInternal("sfx_enemy_defeat", 0.72f, 0.92f, 1.08f, 0.12f);
        }
    }

    private void HandleKnifeCollected() => PlayPickup();
    private void HandleCompanionRecruited(string id, string name) { DuckBgm(0.9f); PlaySfxInternal("sfx_companion_join", 0.85f, 0.98f, 1.03f, 0.25f); }
    private void HandleCompanionDuelWon(string id, string name) { DuckBgm(1.0f); PlaySfxInternal("sfx_quest_complete", 0.85f, 0.98f, 1.03f, 0.30f); }
    private void HandleFriendAdded(string id, string name) => PlayFriendHeart();
    private void HandleCropHarvested(string itemId, int qty) => PlaySfxInternal("sfx_garden_harvest", 0.78f, 0.92f, 1.10f, 0.10f);
    private void HandleQuestCompleted(QuestDef q) { DuckBgm(1.2f); PlaySfxInternal("sfx_quest_complete", 0.88f, 0.98f, 1.02f, 0.35f); }
    private void HandleQuestUpdated(QuestDef q) => PlayQuestProgress();
    private void HandleDrawerOpened(UnityEngine.Object owner, string npcName) => PlaySfxInternal("sfx_npc_talk", 0.62f, 0.95f, 1.06f, 0.12f);

    private void DuckBgm(float duration)
    {
        _bgmDuckTimer = Mathf.Max(_bgmDuckTimer, duration);
    }

    // ==================== CORE SFX PLAYBACK ====================
    private AudioClip LoadClip(string resourcePath)
    {
        if (string.IsNullOrEmpty(resourcePath)) return null;
        if (_clipCache.TryGetValue(resourcePath, out AudioClip cached)) return cached;
        AudioClip clip = Resources.Load<AudioClip>(resourcePath);
        _clipCache[resourcePath] = clip;
        return clip;
    }

    private void PlaySfxInternal(string key, float gain = 0.8f, float pitchMin = 0.95f, float pitchMax = 1.05f, float minInterval = 0.04f)
    {
        if (_sfxVol <= 0.001f || _masterVol <= 0.001f || _sfxPool == null || string.IsNullOrEmpty(key)) return;

        float now = Time.realtimeSinceStartup;
        if (minInterval > 0f && _lastSfxTime.TryGetValue(key, out float last) && (now - last) < minInterval)
            return;
        _lastSfxTime[key] = now;

        AudioClip clip = LoadClip(SfxPath + key);
        if (clip == null) return;

        AudioSource src = _sfxPool[_sfxNextIndex];
        _sfxNextIndex = (_sfxNextIndex + 1) % _sfxPool.Length;
        src.Stop();
        src.clip = clip;
        src.pitch = Random.Range(pitchMin, pitchMax);
        src.volume = Mathf.Clamp01(gain * _sfxVol);
        src.Play();
    }

    // ==================== PUBLIC STATIC SFX TRIGGERS ====================
    public static void PlayUiClick()       => EnsureInstance().PlaySfxInternal("sfx_ui_click", 0.58f, 0.96f, 1.05f, 0.04f);
    public static void PlayUiHover()       => EnsureInstance().PlaySfxInternal("sfx_ui_hover", 0.32f, 0.97f, 1.05f, 0.06f);
    public static void PlayUiOpen()        => EnsureInstance().PlaySfxInternal("sfx_ui_open", 0.60f, 0.97f, 1.04f, 0.08f);
    public static void PlayUiClose()       => EnsureInstance().PlaySfxInternal("sfx_ui_close", 0.56f, 0.96f, 1.04f, 0.08f);
    public static void PlayUiError()       => EnsureInstance().PlaySfxInternal("sfx_ui_error", 0.65f, 0.97f, 1.03f, 0.14f);
    public static void PlayPickup()        => EnsureInstance().PlaySfxInternal("sfx_pickup_item", 0.78f, 0.92f, 1.08f, 0.08f);
    public static void PlayCoin()          => EnsureInstance().PlaySfxInternal("sfx_coin_trade", 0.74f, 0.94f, 1.08f, 0.08f);
    public static void PlayDrinkPotion()   => EnsureInstance().PlaySfxInternal("sfx_drink_potion", 0.76f, 0.95f, 1.06f, 0.12f);
    public static void PlayEatFood()       => EnsureInstance().PlaySfxInternal("sfx_eat_food", 0.72f, 0.94f, 1.08f, 0.12f);
    public static void PlayFriendHeart()   => EnsureInstance().PlaySfxInternal("sfx_friend_heart", 0.76f, 0.96f, 1.05f, 0.15f);
    public static void PlayQuestProgress() => EnsureInstance().PlaySfxInternal("sfx_quest_progress", 0.74f, 0.98f, 1.04f, 0.20f);
    public static void PlayAchievementUnlocked()
    {
        var inst = EnsureInstance();
        inst.DuckBgm(1.1f);
        inst.PlaySfxInternal("sfx_quest_complete", 0.90f, 0.98f, 1.03f, 0.25f);
    }
    public static void PlayDoor()          => EnsureInstance().PlaySfxInternal("sfx_door_open", 0.68f, 0.94f, 1.06f, 0.25f);
    public static void PlayTeleport()      => EnsureInstance().PlaySfxInternal("sfx_teleport_warp", 0.86f, 0.97f, 1.04f, 0.35f);
    public static void PlayGardenPlant()   => EnsureInstance().PlaySfxInternal("sfx_garden_plant", 0.72f, 0.92f, 1.08f, 0.10f);
    public static void PlayGardenWater()   => EnsureInstance().PlaySfxInternal("sfx_garden_water", 0.76f, 0.94f, 1.08f, 0.12f);
    public static void PlayVehicleMount()  => EnsureInstance().PlaySfxInternal("sfx_vehicle_mount", 0.74f, 0.95f, 1.06f, 0.25f);

    public static void PlayPunchSwing()    => EnsureInstance().PlaySfxInternal("sfx_punch_swing", 0.68f, 0.90f, 1.12f, 0.09f);
    public static void PlayMeleeSwing()    => EnsureInstance().PlaySfxInternal("sfx_melee_swing", 0.74f, 0.92f, 1.10f, 0.09f);
    public static void PlayHit(bool crit = false) => EnsureInstance().PlaySfxInternal(crit ? "sfx_hit_crit" : "sfx_hit_flesh", crit ? 0.88f : 0.76f, 0.92f, 1.10f, 0.06f);
    public static void PlayPlayerHurt()    => EnsureInstance().PlaySfxInternal("sfx_player_hurt", 0.78f, 0.92f, 1.08f, 0.12f);
    public static void PlayShieldBlock()   => EnsureInstance().PlaySfxInternal("sfx_shield_block", 0.82f, 0.94f, 1.08f, 0.10f);
    public static void PlayDodge()         => EnsureInstance().PlaySfxInternal("sfx_dodge_whoosh", 0.68f, 0.95f, 1.10f, 0.12f);
    public static void PlayEnemyAttack()   => EnsureInstance().PlaySfxInternal("sfx_enemy_attack", 0.66f, 0.88f, 1.12f, 0.14f);

    public static void PlaySkill(string skillId)
    {
        string key;
        switch (skillId)
        {
            case "whirlwind":     key = "sfx_skill_whirlwind"; break;
            case "aegis_guard":   key = "sfx_skill_aegis"; break;
            case "dash_strike":   key = "sfx_skill_dash"; break;
            case "war_cry":       key = "sfx_skill_warcry"; break;
            case "vital_surge":   key = "sfx_skill_vitalsurge"; break;
            case "dragon_cleave": key = "sfx_skill_dragoncleave"; break;
            default:              key = "sfx_skill_whirlwind"; break;
        }
        EnsureInstance().PlaySfxInternal(key, 0.88f, 0.96f, 1.05f, 0.12f);
    }

    // ==================== ZONE & THEME AUDIO MAPPING ====================
    private static string GetTitleThemeBgmKey(GameTitleMenu25D.TitleTheme theme)
    {
        switch (theme)
        {
            case GameTitleMenu25D.TitleTheme.Tet:       return "bgm_title_tet";
            case GameTitleMenu25D.TitleTheme.Christmas: return "bgm_title_christmas";
            case GameTitleMenu25D.TitleTheme.Halloween: return "bgm_title_halloween";
            case GameTitleMenu25D.TitleTheme.NewYear:   return "bgm_title_newyear";
            default:                                    return "bgm_title_default";
        }
    }

    private static string GetZoneBgmKey(ZoneTransitionManager25D.ActiveZone z)
    {
        switch (z)
        {
            case ZoneTransitionManager25D.ActiveZone.MainHouse:
            case ZoneTransitionManager25D.ActiveZone.Hallway:
            case ZoneTransitionManager25D.ActiveZone.GroceryStore:
            case ZoneTransitionManager25D.ActiveZone.GoldShop:
            case ZoneTransitionManager25D.ActiveZone.HospitalInterior:
            case ZoneTransitionManager25D.ActiveZone.HospitalFloor2:
            case ZoneTransitionManager25D.ActiveZone.BikeShopInterior:
            case ZoneTransitionManager25D.ActiveZone.CompanyOffice:
                return "bgm_real_home";

            case ZoneTransitionManager25D.ActiveZone.Street:
            case ZoneTransitionManager25D.ActiveZone.Neighborhood:
            case ZoneTransitionManager25D.ActiveZone.GymStreet:
            case ZoneTransitionManager25D.ActiveZone.GymInterior:
            case ZoneTransitionManager25D.ActiveZone.Park:
            case ZoneTransitionManager25D.ActiveZone.EastStreet:
            case ZoneTransitionManager25D.ActiveZone.Rooftop:
                return "bgm_real_city";

            case ZoneTransitionManager25D.ActiveZone.NightclubInterior:
                return "bgm_real_nightclub";

            case ZoneTransitionManager25D.ActiveZone.FantasiaForest:
            case ZoneTransitionManager25D.ActiveZone.FantasiaHouse:
            case ZoneTransitionManager25D.ActiveZone.FantasiaGarden:
            case ZoneTransitionManager25D.ActiveZone.FantasiaGrandPlains:
            case ZoneTransitionManager25D.ActiveZone.FantasiaCentaurVillage:
                return "bgm_fantasia_peaceful";

            case ZoneTransitionManager25D.ActiveZone.FantasiaCity:
            case ZoneTransitionManager25D.ActiveZone.FantasiaCastle:
            case ZoneTransitionManager25D.ActiveZone.FantasiaReserveVault:
                return "bgm_fantasia_city";

            case ZoneTransitionManager25D.ActiveZone.FantasiaJapan:
            case ZoneTransitionManager25D.ActiveZone.FantasiaJapanCastle:
            case ZoneTransitionManager25D.ActiveZone.FantasiaMikoShrine:
            case ZoneTransitionManager25D.ActiveZone.FantasiaMikoHall:
            case ZoneTransitionManager25D.ActiveZone.FantasiaNinjaVillage:
            case ZoneTransitionManager25D.ActiveZone.FantasiaNinjaCastle:
            case ZoneTransitionManager25D.ActiveZone.FantasiaChina:
            case ZoneTransitionManager25D.ActiveZone.FantasiaVanXuan:
            case ZoneTransitionManager25D.ActiveZone.FantasiaVanXuanPalace:
                return "bgm_fantasia_eastern";

            case ZoneTransitionManager25D.ActiveZone.FantasiaBeach:
            case ZoneTransitionManager25D.ActiveZone.FantasiaAmazon:
                return "bgm_fantasia_beach";

            case ZoneTransitionManager25D.ActiveZone.FantasiaIceForest:
            case ZoneTransitionManager25D.ActiveZone.FantasiaIceCity:
            case ZoneTransitionManager25D.ActiveZone.FantasiaBrutalCity:
            case ZoneTransitionManager25D.ActiveZone.FantasiaDesert:
                return "bgm_fantasia_frost_desert";

            case ZoneTransitionManager25D.ActiveZone.FantasiaArena:
            case ZoneTransitionManager25D.ActiveZone.FantasiaArenaKeep:
                return "bgm_fantasia_arena";

            case ZoneTransitionManager25D.ActiveZone.FantasiaCave:
            case ZoneTransitionManager25D.ActiveZone.FantasiaCaveFloor2:
            case ZoneTransitionManager25D.ActiveZone.FantasiaPrison:
            case ZoneTransitionManager25D.ActiveZone.FantasiaPrisonB1:
            case ZoneTransitionManager25D.ActiveZone.FantasiaPrisonB2:
            case ZoneTransitionManager25D.ActiveZone.FantasiaPrisonB3:
            case ZoneTransitionManager25D.ActiveZone.FantasiaPrisonB4:
            case ZoneTransitionManager25D.ActiveZone.FantasiaPrisonB5:
            case ZoneTransitionManager25D.ActiveZone.FantasiaArenaBasement:
            case ZoneTransitionManager25D.ActiveZone.FantasiaSkeletonRealm:
            case ZoneTransitionManager25D.ActiveZone.FantasiaSkeletonCastle:
            case ZoneTransitionManager25D.ActiveZone.FantasiaPyramidInterior:
            case ZoneTransitionManager25D.ActiveZone.FantasiaAmazonPyramid:
            case ZoneTransitionManager25D.ActiveZone.FantasiaMinotaurCave:
            case ZoneTransitionManager25D.ActiveZone.FantasiaDragonCave:
            case ZoneTransitionManager25D.ActiveZone.FantasiaDemonRealm:
                return "bgm_fantasia_dungeon";

            default:
                return "bgm_fantasia_peaceful";
        }
    }

    private static string GetZoneAmbientKey(ZoneTransitionManager25D.ActiveZone z)
    {
        switch (z)
        {
            case ZoneTransitionManager25D.ActiveZone.MainHouse:
            case ZoneTransitionManager25D.ActiveZone.Hallway:
            case ZoneTransitionManager25D.ActiveZone.GroceryStore:
            case ZoneTransitionManager25D.ActiveZone.GoldShop:
            case ZoneTransitionManager25D.ActiveZone.GymInterior:
            case ZoneTransitionManager25D.ActiveZone.HospitalInterior:
            case ZoneTransitionManager25D.ActiveZone.HospitalFloor2:
            case ZoneTransitionManager25D.ActiveZone.BikeShopInterior:
            case ZoneTransitionManager25D.ActiveZone.CompanyOffice:
            case ZoneTransitionManager25D.ActiveZone.FantasiaHouse:
            case ZoneTransitionManager25D.ActiveZone.FantasiaCastle:
            case ZoneTransitionManager25D.ActiveZone.FantasiaArenaKeep:
            case ZoneTransitionManager25D.ActiveZone.FantasiaJapanCastle:
            case ZoneTransitionManager25D.ActiveZone.FantasiaMikoHall:
            case ZoneTransitionManager25D.ActiveZone.FantasiaNinjaCastle:
            case ZoneTransitionManager25D.ActiveZone.FantasiaVanXuanPalace:
            case ZoneTransitionManager25D.ActiveZone.FantasiaReserveVault:
                return "amb_room_tone";

            case ZoneTransitionManager25D.ActiveZone.NightclubInterior:
                return "";

            case ZoneTransitionManager25D.ActiveZone.Street:
            case ZoneTransitionManager25D.ActiveZone.Neighborhood:
            case ZoneTransitionManager25D.ActiveZone.GymStreet:
            case ZoneTransitionManager25D.ActiveZone.EastStreet:
            case ZoneTransitionManager25D.ActiveZone.Rooftop:
            case ZoneTransitionManager25D.ActiveZone.FantasiaCity:
            case ZoneTransitionManager25D.ActiveZone.FantasiaArena:
                return "amb_city_breeze";

            case ZoneTransitionManager25D.ActiveZone.Park:
            case ZoneTransitionManager25D.ActiveZone.FantasiaForest:
            case ZoneTransitionManager25D.ActiveZone.FantasiaGarden:
            case ZoneTransitionManager25D.ActiveZone.FantasiaGrandPlains:
            case ZoneTransitionManager25D.ActiveZone.FantasiaCentaurVillage:
            case ZoneTransitionManager25D.ActiveZone.FantasiaJapan:
            case ZoneTransitionManager25D.ActiveZone.FantasiaMikoShrine:
            case ZoneTransitionManager25D.ActiveZone.FantasiaNinjaVillage:
            case ZoneTransitionManager25D.ActiveZone.FantasiaChina:
            case ZoneTransitionManager25D.ActiveZone.FantasiaVanXuan:
            case ZoneTransitionManager25D.ActiveZone.FantasiaAmazon:
                return "amb_forest_nature";

            case ZoneTransitionManager25D.ActiveZone.FantasiaBeach:
                return "amb_ocean_waves";

            case ZoneTransitionManager25D.ActiveZone.FantasiaIceForest:
            case ZoneTransitionManager25D.ActiveZone.FantasiaIceCity:
            case ZoneTransitionManager25D.ActiveZone.FantasiaBrutalCity:
                return "amb_cold_wind";

            case ZoneTransitionManager25D.ActiveZone.FantasiaDesert:
                return "amb_desert_wind";

            default:
                return "amb_dungeon_drip";
        }
    }

    private static string GetZoneFootstepKey(ZoneTransitionManager25D.ActiveZone z)
    {
        switch (z)
        {
            case ZoneTransitionManager25D.ActiveZone.MainHouse:
            case ZoneTransitionManager25D.ActiveZone.FantasiaHouse:
            case ZoneTransitionManager25D.ActiveZone.GroceryStore:
            case ZoneTransitionManager25D.ActiveZone.GoldShop:
                return "sfx_step_wood";

            case ZoneTransitionManager25D.ActiveZone.Park:
            case ZoneTransitionManager25D.ActiveZone.FantasiaForest:
            case ZoneTransitionManager25D.ActiveZone.FantasiaGarden:
            case ZoneTransitionManager25D.ActiveZone.FantasiaGrandPlains:
            case ZoneTransitionManager25D.ActiveZone.FantasiaCentaurVillage:
            case ZoneTransitionManager25D.ActiveZone.FantasiaJapan:
            case ZoneTransitionManager25D.ActiveZone.FantasiaMikoShrine:
            case ZoneTransitionManager25D.ActiveZone.FantasiaNinjaVillage:
            case ZoneTransitionManager25D.ActiveZone.FantasiaChina:
            case ZoneTransitionManager25D.ActiveZone.FantasiaVanXuan:
            case ZoneTransitionManager25D.ActiveZone.FantasiaAmazon:
                return "sfx_step_grass";

            case ZoneTransitionManager25D.ActiveZone.FantasiaIceForest:
            case ZoneTransitionManager25D.ActiveZone.FantasiaIceCity:
                return "sfx_step_snow";

            case ZoneTransitionManager25D.ActiveZone.FantasiaBeach:
            case ZoneTransitionManager25D.ActiveZone.FantasiaDesert:
                return "sfx_step_sand";

            default:
                return "sfx_step_stone";
        }
    }
}
