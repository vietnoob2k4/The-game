using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Pure-.NET TCP LAN / Direct-IP Online Multiplayer Manager for Fantasia Chronicles.
/// Zero external packages required (uses System.Net.Sockets with length-prefixed UTF-8 JSON).
/// Supports:
///   - Host room (up to 8 players) & Join room by IP:Port (works on LAN, localhost, or forwarded IP)
///   - 2 modes: Co-op (escalating monster & Boss waves) and PvP (free-for-all arena combat)
///   - Free weapon selection & free skill loadout (max 4 skills + 1 normal attack)
///   - Full snapshot/restore of single-player inventory & zone on exit so offline saves stay clean
/// </summary>
[DisallowMultipleComponent]
public class OnlineSessionManager25D : MonoBehaviour
{
    public enum OnlineMode
    {
        CoOp = 0,
        PvP = 1
    }

    public enum PvpSubMode
    {
        Duel1v1 = 0,
        TeamVsTeam = 1,
        BattleRoyale = 2
    }

    public const int TeamNone = 0;
    public const int TeamRed = 1;
    public const int TeamBlue = 2;
    private const int DuelRoundsToWin = 3;
    private const int TeamKillsToWin = 10;
    private const float BrStartRadius = 9.5f;
    private const float BrMinRadius = 1.2f;
    private const float BrShrinkDuration = 90f;

    public enum SessionRole
    {
        None = 0,
        Host = 1,
        Client = 2
    }

    public enum MatchPhase
    {
        Disconnected = 0,
        Lobby = 1,
        Playing = 2
    }

    private class OnlineArenaMapBounds : MonoBehaviour, IWalkableMap25D
    {
        public int mapWidth = 54;
        public int mapHeight = 54;
        public float tileStepX = 0.94f;
        public float tileStepY = 0.47f;

        public Vector2 GridToLocal(float gx, float gy)
        {
            float cx = gx - mapWidth * 0.5f;
            float cy = gy - mapHeight * 0.5f;
            return new Vector2((cx - cy) * (tileStepX * 0.5f), -(cx + cy) * (tileStepY * 0.5f));
        }

        public Vector2 LocalToGrid(Vector2 localPos)
        {
            float cx = (localPos.x / (tileStepX * 0.5f) - localPos.y / (tileStepY * 0.5f)) * 0.5f;
            float cy = (-localPos.x / (tileStepX * 0.5f) - localPos.y / (tileStepY * 0.5f)) * 0.5f;
            return new Vector2(cx + mapWidth * 0.5f, cy + mapHeight * 0.5f);
        }

        public Vector2 CenterLocalPosition => GridToLocal(mapWidth * 0.5f, mapHeight * 0.5f);

        public bool IsWalkableLocal(Vector2 localPos)
        {
            Vector2 g = LocalToGrid(localPos);
            if (g.x < 7.6f || g.x > mapWidth - 7.6f || g.y < 6.0f || g.y > mapHeight - 6.0f) return false;
            float cx = mapWidth * 0.5f;
            if (g.x > cx - 4.8f && g.x < cx + 4.8f && g.y > 2.2f && g.y < 7.6f) return false;
            return true;
        }

        public Vector2 ClampMove(Vector2 currentLocal, Vector2 deltaLocal)
        {
            Vector2 tgt = currentLocal + deltaLocal;
            if (IsWalkableLocal(tgt)) return tgt;
            Vector2 sx = new Vector2(currentLocal.x + deltaLocal.x, currentLocal.y);
            if (IsWalkableLocal(sx)) return sx;
            Vector2 sy = new Vector2(currentLocal.x, currentLocal.y + deltaLocal.y);
            if (IsWalkableLocal(sy)) return sy;
            return currentLocal;
        }
    }

    public const int DefaultPort = 7777;
    public const int MaxPlayers = 8;
    public const int MaxSelectedSkills = 4;
    private const int MaxPacketBytes = 65536;
    private const float StateSendInterval = 0.06f; // ~16.6 Hz
    private const float EnemySyncInterval = 0.10f; // 10 Hz
    private const float RespawnDelaySeconds = 3.0f;
    private const float OnlineNormalAtkCooldown = 0.30f;

    public struct WeaponOption
    {
        public string id;
        public string displayName;
        public string tag;
        public int attackBonus;
        public int critBonus;
        public float range;
        public string iconPath;
    }

    public static readonly WeaponOption[] AvailableWeapons =
    {
        new WeaponOption { id = "knife", displayName = "Dao Găm", tag = "Nhanh • Sát thủ", attackBonus = 10, critBonus = 12, range = 0.85f, iconPath = "Weapons/Knife_Icon" },
        new WeaponOption { id = "iron_sword", displayName = "Kiếm Sắt", tag = "Cân bằng", attackBonus = 16, critBonus = 6, range = 1.05f, iconPath = "Weapons/IronSword_Icon" },
        new WeaponOption { id = "steel_longsword", displayName = "Trường Kiếm Thép", tag = "Tầm xa • Chí mạng", attackBonus = 24, critBonus = 10, range = 1.25f, iconPath = "Weapons/SteelLongsword_Icon" },
        new WeaponOption { id = "wolfking_greatsword", displayName = "Đại Kiếm Vua Sói", tag = "Trọng kiếm • Huyền thoại", attackBonus = 34, critBonus = 15, range = 1.48f, iconPath = "Weapons/WolfKingGreatsword_Icon" }
    };

    private struct EnemyArchetype
    {
        public string key;
        public string displayName;
        public bool isBoss;
        public int baseHp;
        public int baseAtk;
        public float speed;
        public float scale;
        public float hitRadius;
        public float hitCooldown;
        public int scoreValue;
    }

    private static readonly EnemyArchetype[] MinionArchetypes =
    {
        new EnemyArchetype { key = "DungeonRat", displayName = "Chuột Hầm Ngục", isBoss = false, baseHp = 55, baseAtk = 7, speed = 1.55f, scale = 0.36f, hitRadius = 0.65f, hitCooldown = 1.2f, scoreValue = 10 },
        new EnemyArchetype { key = "IceWolf", displayName = "Sói Băng", isBoss = false, baseHp = 80, baseAtk = 10, speed = 1.75f, scale = 0.42f, hitRadius = 0.72f, hitCooldown = 1.1f, scoreValue = 15 },
        new EnemyArchetype { key = "DarkBoneKnight", displayName = "Kỵ Sĩ Xương Đen", isBoss = false, baseHp = 115, baseAtk = 13, speed = 1.38f, scale = 0.46f, hitRadius = 0.80f, hitCooldown = 1.3f, scoreValue = 20 },
        new EnemyArchetype { key = "AncientMummy", displayName = "Xác Ướp Cổ Đại", isBoss = false, baseHp = 125, baseAtk = 12, speed = 1.20f, scale = 0.46f, hitRadius = 0.80f, hitCooldown = 1.4f, scoreValue = 20 },
        new EnemyArchetype { key = "BoneLich", displayName = "Pháp Sư Xương", isBoss = false, baseHp = 105, baseAtk = 16, speed = 1.25f, scale = 0.46f, hitRadius = 0.85f, hitCooldown = 1.5f, scoreValue = 25 },
        new EnemyArchetype { key = "ChainedWraith", displayName = "Oan Hồn Xiềng Xích", isBoss = false, baseHp = 110, baseAtk = 15, speed = 1.60f, scale = 0.45f, hitRadius = 0.80f, hitCooldown = 1.2f, scoreValue = 25 },
        new EnemyArchetype { key = "VenomScorpion", displayName = "Bọ Cạp Độc", isBoss = false, baseHp = 95, baseAtk = 14, speed = 1.68f, scale = 0.42f, hitRadius = 0.74f, hitCooldown = 1.15f, scoreValue = 22 },
        new EnemyArchetype { key = "CrystalGolem", displayName = "Golem Tinh Thể", isBoss = false, baseHp = 190, baseAtk = 18, speed = 1.05f, scale = 0.56f, hitRadius = 0.95f, hitCooldown = 1.55f, scoreValue = 40 },
        new EnemyArchetype { key = "IceGolem", displayName = "Golem Băng Giá", isBoss = false, baseHp = 210, baseAtk = 20, speed = 1.02f, scale = 0.58f, hitRadius = 0.95f, hitCooldown = 1.55f, scoreValue = 45 }
    };

    private static readonly EnemyArchetype[] BossArchetypes =
    {
        new EnemyArchetype { key = "FrostGiantBoss", displayName = "BOSS: Cự Nhân Băng", isBoss = true, baseHp = 520, baseAtk = 24, speed = 1.25f, scale = 0.82f, hitRadius = 1.25f, hitCooldown = 1.55f, scoreValue = 150 },
        new EnemyArchetype { key = "ShadowWardenBoss", displayName = "BOSS: Ngục Trưởng Bóng Tối", isBoss = true, baseHp = 600, baseAtk = 27, speed = 1.38f, scale = 0.80f, hitRadius = 1.22f, hitCooldown = 1.45f, scoreValue = 180 },
        new EnemyArchetype { key = "ReaperLordBoss", displayName = "BOSS: Tử Thần Lưỡi Hái", isBoss = true, baseHp = 680, baseAtk = 30, speed = 1.42f, scale = 0.82f, hitRadius = 1.28f, hitCooldown = 1.40f, scoreValue = 220 },
        new EnemyArchetype { key = "RisenPharaohBoss", displayName = "BOSS: Pharaoh Hồi Sinh", isBoss = true, baseHp = 740, baseAtk = 32, speed = 1.28f, scale = 0.82f, hitRadius = 1.26f, hitCooldown = 1.50f, scoreValue = 250 },
        new EnemyArchetype { key = "MoonCrystalBoss", displayName = "BOSS: Tinh Thể Nguyệt Quang", isBoss = true, baseHp = 820, baseAtk = 34, speed = 1.32f, scale = 0.84f, hitRadius = 1.30f, hitCooldown = 1.45f, scoreValue = 280 }
    };

    [Serializable]
    private class NetMsg
    {
        public string t;
        public int pid;
        public int targetPid;
        public int enemyId;
        public string name;
        public string roomName;
        public string outfitId;
        public string weaponId;
        public string skillId;
        public string text;
        public int mode;
        public int subMode;
        public int diff;
        public int wave;
        public int team;
        public int redScore;
        public int blueScore;
        public float zoneX;
        public float zoneY;
        public float zoneR;
        public float x;
        public float y;
        public int facing;
        public bool moving;
        public int hp;
        public int maxHp;
        public int atk;
        public int dmg;
        public bool crit;
        public bool alive;
        public int score;
        public int deaths;
        public EnemyNetState[] enemies;
    }

    [Serializable]
    private class EnemyNetState
    {
        public int id;
        public string key;
        public string name;
        public bool boss;
        public float x;
        public float y;
        public int facing;
        public int hp;
        public int maxHp;
        public bool atk;
    }

    private struct IncomingPacket
    {
        public int fromClientId; // 0 = host
        public NetMsg msg;
    }

    private class ClientConn
    {
        public int playerId;
        public TcpClient tcp;
        public NetworkStream stream;
        public readonly object writeLock = new object();
        public Thread readThread;
        public volatile bool alive;
    }

    private class RemotePlayerState
    {
        public int playerId;
        public string name = "Player";
        public string outfitId = "black_tactical";
        public string weaponId = "iron_sword";
        public Vector2 targetPos;
        public Vector2 currentPos;
        public int facing;
        public bool moving;
        public int hp = 200;
        public int maxHp = 200;
        public int atk = 20;
        public bool alive = true;
        public int score;
        public int deaths;
        public int team;
        public float animTimer;
        public float hitFlash;
        public float lastSeenTime;
        public float atkAnimTimer;

        public GameObject go;
        public SpriteRenderer sr;
        public SpriteRenderer weaponSr;
        public TextMesh nameTag;
        public Sprite[] walkSE, walkSW, walkNE, walkNW;
        public string loadedOutfitId = "";
        public string loadedWeaponId = "";
    }

    private class OnlineEnemy
    {
        public int netId;
        public string key;
        public string displayName;
        public bool isBoss;
        public int hp;
        public int maxHp;
        public int atk;
        public float speed;
        public float scale;
        public float hitRadius;
        public float hitCooldown;
        public float atkTimer;
        public float atkAnimTimer;
        public int scoreValue;
        public Vector2 pos;
        public Vector2 targetPos;
        public int facing;
        public float animTimer;
        public float hitFlash;
        public GameObject go;
        public SpriteRenderer sr;
        public Sprite[][] walkRows;
        public Sprite[][] atkRows;
    }

    private class FloatingDmg
    {
        public Vector3 worldPos;
        public string text;
        public Color color;
        public float age;
        public float life;
    }

    private struct OfflineBackup
    {
        public bool valid;
        public ZoneTransitionManager25D.ActiveZone zone;
        public Vector2 localPos;
        public PlayerSpriteAnimator25D.FacingDirection facing;
        public PlayerInventoryStatus25D.PlayerStatsSaveData stats;
        public PlayerSkillSystem25D.SkillSaveData skills;
        public string outfitId;
    }

    public static OnlineSessionManager25D Instance { get; private set; }
    public static bool IsSessionActive => Instance != null && Instance.Role != SessionRole.None;
    public static bool IsInLobby => Instance != null && Instance.Phase == MatchPhase.Lobby;
    public static bool IsInActiveMatch => Instance != null && Instance.Phase == MatchPhase.Playing;
    public static bool IsLoadoutModalOpen => Instance != null && Instance._loadoutModalOpen;

    public SessionRole Role { get; private set; } = SessionRole.None;
    public MatchPhase Phase { get; private set; } = MatchPhase.Disconnected;
    public OnlineMode Mode { get; private set; } = OnlineMode.CoOp;
    public PvpSubMode SubMode { get; private set; } = PvpSubMode.Duel1v1;
    public GameSaveSystem25D.GameDifficulty Difficulty { get; private set; } = GameSaveSystem25D.GameDifficulty.Easy;
    public string RoomName { get; private set; } = "Đấu Trường Fantasia";
    public string LocalEndpointInfo { get; private set; } = "";
    public string StatusMessage { get; private set; } = "";
    public bool IsConnecting { get; private set; }
    public int LocalPlayerId { get; private set; }
    public int LocalTeam { get; private set; } = TeamNone;
    public int CurrentWave { get; private set; }
    public int LocalScore { get; private set; }
    public int LocalDeaths { get; private set; }
    public int RedTeamScore { get; private set; }
    public int BlueTeamScore { get; private set; }
    public int RoundNumber { get; private set; } = 1;
    public string RoundWinnerBanner { get; private set; } = "";
    public bool IsEliminated { get; private set; }
    public int ConnectedPlayerCount => (Phase != MatchPhase.Disconnected ? 1 : 0) + _remotes.Count;

    public string SelectedWeaponId { get; private set; } = "steel_longsword";
    public readonly List<string> SelectedSkillIds = new List<string> { "whirlwind", "aegis_guard", "dash_strike", "dragon_cleave" };

    // Networking
    private TcpListener _listener;
    private Thread _acceptThread;
    private TcpClient _clientTcp;
    private NetworkStream _clientStream;
    private Thread _clientReadThread;
    private readonly object _clientWriteLock = new object();
    private volatile bool _netRunning;
    private int _nextClientId = 2;
    private int _nextEnemyNetId = 1;
    private readonly Dictionary<int, ClientConn> _clients = new Dictionary<int, ClientConn>();
    private readonly ConcurrentQueue<IncomingPacket> _inbox = new ConcurrentQueue<IncomingPacket>();
    private readonly ConcurrentQueue<string> _netErrors = new ConcurrentQueue<string>();

    // Live entities
    private readonly Dictionary<int, RemotePlayerState> _remotes = new Dictionary<int, RemotePlayerState>();
    private readonly Dictionary<int, OnlineEnemy> _enemies = new Dictionary<int, OnlineEnemy>();
    private readonly Dictionary<string, (Sprite[][] walk, Sprite[][] atk)> _enemySheetCache = new Dictionary<string, (Sprite[][], Sprite[][])>();
    private readonly List<FloatingDmg> _floaters = new List<FloatingDmg>();

    // References & offline backup
    private ZoneTransitionManager25D _zoneManager;
    private PlayerMover25D _playerMover;
    private PlayerInventoryStatus25D _inventory;
    private PlayerSpriteAnimator25D _animator;
    private PlayerSkillSystem25D _skillSys;
    private GameHUD25D _hud;
    private FantasiaArenaMap25D _arenaMap;
    private GameObject _onlineArenaRoot;
    private OnlineArenaMapBounds _onlineArenaBounds;
    private OfflineBackup _backup;

    // Timers & UI state
    private float _stateSendTimer;
    private float _enemySyncTimer;
    private float _normalAtkCooldown;
    private Vector2 _lastSentLocalPos;
    private float _localRespawnTimer;
    private float _waveNextTimer;
    private bool _waveClearedWaiting;
    private float _roundResetTimer;
    private bool _roundEnded;
    private int _brRoundStartCount;
    private Vector2 _brZoneCenter;
    private float _brZoneRadius = BrStartRadius;
    private float _brZoneDmgTimer;
    private float _brSyncTimer;
    private GameObject _brRingGo;
    private LineRenderer _brRingLine;
    private bool _loadoutModalOpen;
    private bool _scoreboardOpen;
    private Rect _onlineHudRect;
    private float _lastGuiScale = 1f;
    private Texture2D _texBg, _texPanel, _texGold, _texCyan, _texRed, _texBlue, _texHpBg, _texHpFill, _texHpBoss, _texBtn, _texBtnGreen;
    private GUIStyle _hudTitleStyle, _hudBodyStyle, _hudSmallStyle, _btnStyle, _dmgStyle, _nameBarStyle;

    public static OnlineSessionManager25D EnsureInstance()
    {
        if (Instance != null) return Instance;
        OnlineSessionManager25D existing = FindAnyObjectByType<OnlineSessionManager25D>(FindObjectsInactive.Include);
        if (existing != null) { Instance = existing; return existing; }
        GameObject go = new GameObject("OnlineSessionManager25D");
        Instance = go.AddComponent<OnlineSessionManager25D>();
        DontDestroyOnLoad(go);
        return Instance;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        BuildTextures();
        ResolveRefs();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            ShutdownSockets();
            ClearEntities();
            Instance = null;
        }
        DestroyTex(_texBg); DestroyTex(_texPanel); DestroyTex(_texGold);
        DestroyTex(_texCyan); DestroyTex(_texRed); DestroyTex(_texBlue); DestroyTex(_texHpBg);
        DestroyTex(_texHpFill); DestroyTex(_texHpBoss); DestroyTex(_texBtn); DestroyTex(_texBtnGreen);
        DestroyBrRing();
    }

    private void ResolveRefs()
    {
        if (_zoneManager == null) _zoneManager = FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        if (_playerMover == null) _playerMover = FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        if (_inventory == null) _inventory = FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        if (_animator == null) _animator = FindAnyObjectByType<PlayerSpriteAnimator25D>(FindObjectsInactive.Include);
        if (_skillSys == null) _skillSys = FindAnyObjectByType<PlayerSkillSystem25D>(FindObjectsInactive.Include);
        if (_hud == null) _hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        if (_arenaMap == null) _arenaMap = FindAnyObjectByType<FantasiaArenaMap25D>(FindObjectsInactive.Include);
    }

    public static string GetLocalLanIPv4()
    {
        try
        {
            foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up) continue;
                if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                foreach (UnicastIPAddressInformation ua in ni.GetIPProperties().UnicastAddresses)
                {
                    if (ua.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ua.Address))
                        return ua.Address.ToString();
                }
            }
        }
        catch { }
        return "127.0.0.1";
    }

    public static WeaponOption GetWeaponOption(string id)
    {
        for (int i = 0; i < AvailableWeapons.Length; i++)
            if (AvailableWeapons[i].id == id) return AvailableWeapons[i];
        return AvailableWeapons[1];
    }

    public void SetSelectedWeapon(string weaponId)
    {
        SelectedWeaponId = GetWeaponOption(weaponId).id;
        if (Phase == MatchPhase.Playing) ApplyLoadoutToLocalPlayer();
    }

    public bool ToggleSelectedSkill(string skillId)
    {
        if (string.IsNullOrEmpty(skillId)) return false;
        int idx = SelectedSkillIds.IndexOf(skillId);
        if (idx >= 0)
        {
            SelectedSkillIds.RemoveAt(idx);
            if (Phase == MatchPhase.Playing) ApplyLoadoutToLocalPlayer();
            return true;
        }
        if (SelectedSkillIds.Count >= MaxSelectedSkills)
        {
            if (_hud != null) _hud.ShowToast($"Chỉ được mang tối đa {MaxSelectedSkills} kỹ năng (+1 Đánh thường)!", 2.4f);
            return false;
        }
        SelectedSkillIds.Add(skillId);
        if (Phase == MatchPhase.Playing) ApplyLoadoutToLocalPlayer();
        return true;
    }

    public int GetOnlineSkillSlot(string skillId) => SelectedSkillIds.IndexOf(skillId);

    public static string GetPvpSubModeLabel(PvpSubMode sm)
    {
        switch (sm)
        {
            case PvpSubMode.TeamVsTeam: return "Team v Team";
            case PvpSubMode.BattleRoyale: return "Battle Royale";
            default: return "1v1";
        }
    }

    public static string GetTeamLabel(int team)
    {
        return team == TeamRed ? "Đỏ" : (team == TeamBlue ? "Xanh" : "Tự do");
    }

    public bool HostRoom(string roomName, OnlineMode mode, GameSaveSystem25D.GameDifficulty diff, int port, string playerName, out string error)
    {
        return HostRoom(roomName, mode, PvpSubMode.Duel1v1, diff, port, playerName, out error);
    }

    public bool HostRoom(string roomName, OnlineMode mode, PvpSubMode pvpSubMode, GameSaveSystem25D.GameDifficulty diff, int port, string playerName, out string error)
    {
        error = "";
        ShutdownSockets();
        ClearEntities();
        ResolveRefs();

        port = Mathf.Clamp(port, 1024, 65535);
        RoomName = string.IsNullOrWhiteSpace(roomName) ? "Đấu Trường Fantasia" : roomName.Trim();
        Mode = mode;
        SubMode = pvpSubMode;
        Difficulty = diff;
        GameSaveSystem25D.SetPlayerName(playerName);

        try
        {
            _listener = new TcpListener(IPAddress.Any, port);
            _listener.Start();
            _netRunning = true;
            Role = SessionRole.Host;
            LocalPlayerId = 1;
            _nextClientId = 2;
            LocalEndpointInfo = $"{GetLocalLanIPv4()}:{port}";
            StatusMessage = $"Đang mở phòng ({LocalEndpointInfo})";

            _acceptThread = new Thread(HostAcceptLoop) { IsBackground = true };
            _acceptThread.Start();

            EnterOnlineArena(isHost: true);
            return true;
        }
        catch (Exception ex)
        {
            error = $"Không mở được cổng {port}: {ex.Message}";
            StatusMessage = error;
            ShutdownSockets();
            Role = SessionRole.None;
            return false;
        }
    }

    public void JoinRoom(string ip, int port, string playerName, Action<bool, string> onComplete)
    {
        ShutdownSockets();
        ClearEntities();
        ResolveRefs();

        ip = string.IsNullOrWhiteSpace(ip) ? "127.0.0.1" : ip.Trim();
        port = Mathf.Clamp(port, 1024, 65535);
        GameSaveSystem25D.SetPlayerName(playerName);
        IsConnecting = true;
        StatusMessage = $"Đang kết nối tới {ip}:{port}...";
        LocalEndpointInfo = $"{ip}:{port}";

        Thread connectThread = new Thread(() =>
        {
            try
            {
                TcpClient tcp = new TcpClient();
                IAsyncResult ar = tcp.BeginConnect(ip, port, null, null);
                if (!ar.AsyncWaitHandle.WaitOne(TimeSpan.FromSeconds(4.5)))
                {
                    tcp.Close();
                    _netErrors.Enqueue($"Hết thời gian chờ khi kết nối tới {ip}:{port}.");
                    return;
                }
                tcp.EndConnect(ar);
                tcp.NoDelay = true;

                _clientTcp = tcp;
                _clientStream = tcp.GetStream();
                _netRunning = true;
                Role = SessionRole.Client;

                NetMsg join = new NetMsg
                {
                    t = "join",
                    name = GameSaveSystem25D.PlayerName,
                    outfitId = _animator != null ? _animator.CurrentOutfitId : "black_tactical",
                    weaponId = SelectedWeaponId
                };
                SendRaw(_clientStream, _clientWriteLock, join);

                _clientReadThread = new Thread(ClientReadLoop) { IsBackground = true };
                _clientReadThread.Start();
            }
            catch (Exception ex)
            {
                _netErrors.Enqueue($"Không kết nối được {ip}:{port}: {ex.Message}");
            }
        }) { IsBackground = true };
        connectThread.Start();
        _pendingJoinCallback = onComplete;
    }

    private Action<bool, string> _pendingJoinCallback;

    public void LeaveRoom(bool returnToTitle = true)
    {
        if (Role == SessionRole.Client && _netRunning)
        {
            SendRawSafe(_clientStream, _clientWriteLock, new NetMsg { t = "leave", pid = LocalPlayerId });
        }
        else if (Role == SessionRole.Host && _netRunning)
        {
            BroadcastFromHost(new NetMsg { t = "leave", pid = 1, text = "Chủ phòng đã đóng phòng." });
        }

        ShutdownSockets();
        ClearEntities();
        Role = SessionRole.None;
        Phase = MatchPhase.Disconnected;
        IsConnecting = false;
        _loadoutModalOpen = false;
        _scoreboardOpen = false;
        _localRespawnTimer = 0f;
        CurrentWave = 0;
        LocalScore = 0;
        LocalDeaths = 0;
        RedTeamScore = 0;
        BlueTeamScore = 0;
        LocalTeam = TeamNone;
        IsEliminated = false;
        _roundEnded = false;
        RoundWinnerBanner = "";
        RoundNumber = 1;
        DestroyBrRing();
        DestroyOnlineArenaClone();
        StatusMessage = "";
        _pendingJoinCallback = null;

        RestoreOfflineBackup();

        if (returnToTitle && GameTitleMenu25D.Instance != null)
        {
            GameTitleMenu25D.Instance.OpenTitleFromExternal();
        }
        if (_hud != null) _hud.ShowToast("Đã rời phòng Online.", 2.2f);
    }

    private GameObject EnsureOnlineArenaClone()
    {
        if (_onlineArenaRoot != null) return _onlineArenaRoot;
        ResolveRefs();
        GameObject srcRoot = _zoneManager != null
            ? _zoneManager.GetZoneRoot(ZoneTransitionManager25D.ActiveZone.FantasiaArena)
            : null;
        if (srcRoot == null && _arenaMap != null) srcRoot = _arenaMap.gameObject;

        _onlineArenaRoot = new GameObject("OnlineArenaRoot");
        if (srcRoot != null)
        {
            _onlineArenaRoot.transform.position = srcRoot.transform.position;
            _onlineArenaRoot.transform.rotation = srcRoot.transform.rotation;
            if (srcRoot.GetComponent<Billboard25D>() != null)
                _onlineArenaRoot.AddComponent<Billboard25D>();
        }

        _onlineArenaBounds = _onlineArenaRoot.AddComponent<OnlineArenaMapBounds>();
        if (_arenaMap != null)
        {
            _arenaMap.EnsureGenerated();
            _arenaMap.CopyGridParamsTo(
                out _onlineArenaBounds.mapWidth,
                out _onlineArenaBounds.mapHeight,
                out _onlineArenaBounds.tileStepX,
                out _onlineArenaBounds.tileStepY);
        }

        if (srcRoot != null)
        {
            Transform genArena = srcRoot.transform.Find("GeneratedArena");
            if (genArena != null)
            {
                GameObject copy = Instantiate(genArena.gameObject, _onlineArenaRoot.transform, false);
                copy.name = "GeneratedArena";
                // Hide single-player exit gates so the Online Arena is a clean self-contained colosseum.
                Transform desertGate = copy.transform.Find("StructuresAndProps/Arena_To_Desert_Gate");
                if (desertGate != null) desertGate.gameObject.SetActive(false);
                Transform amazonGate = copy.transform.Find("StructuresAndProps/Arena_To_Amazon_Gate");
                if (amazonGate != null) amazonGate.gameObject.SetActive(false);
            }
        }
        return _onlineArenaRoot;
    }

    private void DestroyOnlineArenaClone()
    {
        if (_onlineArenaRoot != null) Destroy(_onlineArenaRoot);
        _onlineArenaRoot = null;
        _onlineArenaBounds = null;
    }

    private Vector2 ArenaCenterLocal => _onlineArenaBounds != null
        ? _onlineArenaBounds.CenterLocalPosition
        : (_arenaMap != null ? _arenaMap.CenterLocalPosition : Vector2.zero);

    private Vector2 ArenaClampMove(Vector2 current, Vector2 delta) => _onlineArenaBounds != null
        ? _onlineArenaBounds.ClampMove(current, delta)
        : (_arenaMap != null ? _arenaMap.ClampMove(current, delta) : (current + delta));

    private void EnterOnlineArena(bool isHost)
    {
        ResolveRefs();
        SaveOfflineBackup();
        EnsureOnlineArenaClone();

        Phase = MatchPhase.Lobby;
        LocalScore = 0;
        LocalDeaths = 0;
        CurrentWave = 0;
        RedTeamScore = 0;
        BlueTeamScore = 0;
        RoundNumber = 1;
        _roundEnded = false;
        IsEliminated = false;
        RoundWinnerBanner = "";
        _localRespawnTimer = 0f;
        _waveClearedWaiting = false;
        _waveNextTimer = 0f;

        if (Mode == OnlineMode.PvP && SubMode == PvpSubMode.TeamVsTeam)
            LocalTeam = (LocalPlayerId % 2 == 1) ? TeamRed : TeamBlue;
        else
            LocalTeam = TeamNone;

        Vector2 spawn = GetSpawnLocalForPlayer(LocalPlayerId, LocalTeam);
        if (_zoneManager != null && _onlineArenaRoot != null)
        {
            _zoneManager.EnterOnlineArenaView(_onlineArenaRoot.transform, spawn, _onlineArenaBounds);
        }

        ApplyLoadoutToLocalPlayer();

        if (_hud != null)
        {
            string msg = isHost
                ? "Đã tạo Phòng chờ (Đấu trường Online)! Bấm \"Bắt đầu trò chơi\" khi sẵn sàng."
                : "Đã vào Phòng chờ (Đấu trường Online)! Chờ chủ phòng bắt đầu...";
            _hud.ShowToast(msg, 3.8f);
        }
    }

    public void StartMatchByHost()
    {
        if (Role != SessionRole.Host || Phase != MatchPhase.Lobby) return;
        ClearEnemies();
        DestroyBrRing();
        BeginMatchLocal(isHost: true, wave: 0, round: 1, brCenter: Vector2.zero, brRadius: BrStartRadius);

        BroadcastFromHost(new NetMsg
        {
            t = "match_start",
            mode = (int)Mode,
            subMode = (int)SubMode,
            diff = (int)Difficulty,
            wave = CurrentWave,
            zoneX = _brZoneCenter.x,
            zoneY = _brZoneCenter.y,
            zoneR = _brZoneRadius,
            text = Mode == OnlineMode.CoOp
                ? $"⚔ Trận Co-op bắt đầu! Đợt {CurrentWave}"
                : $"⚔ Trận PvP ({GetPvpSubModeLabel(SubMode)}) bắt đầu!"
        });
    }

    public void ReturnToLobbyByHost()
    {
        if (Role != SessionRole.Host || Phase != MatchPhase.Playing) return;
        EnterLobbyStateLocal("Chủ phòng đã đưa mọi người về Phòng chờ.");
        BroadcastFromHost(new NetMsg
        {
            t = "to_lobby",
            mode = (int)Mode,
            subMode = (int)SubMode,
            diff = (int)Difficulty,
            text = "Chủ phòng đã đưa mọi người về Phòng chờ."
        });
    }

    private void BeginMatchLocal(bool isHost, int wave, int round, Vector2 brCenter, float brRadius)
    {
        Phase = MatchPhase.Playing;
        CurrentWave = wave;
        RoundNumber = Mathf.Max(1, round);
        ResetRoundStateLocal(resetMatchScores: true);

        if (Mode == OnlineMode.CoOp)
        {
            if (isHost) StartNextWave();
        }
        else if (SubMode == PvpSubMode.BattleRoyale)
        {
            if (brCenter != Vector2.zero) _brZoneCenter = brCenter;
            if (isHost) InitBattleRoyaleRound(true);
            else { _brZoneRadius = brRadius > 0.1f ? brRadius : BrStartRadius; EnsureBrRingVisual(); }
        }

        if (_hud != null)
        {
            string mLabel = Mode == OnlineMode.CoOp ? "Co-op (Đánh Boss & Quái)" : $"PvP • {GetPvpSubModeLabel(SubMode)}";
            _hud.ShowToast($"⚔ TRẬN ĐẤU BẮT ĐẦU — {mLabel}!", 3.2f);
        }
    }

    private void EnterLobbyStateLocal(string toastMsg)
    {
        ClearEnemies();
        DestroyBrRing();
        Phase = MatchPhase.Lobby;
        CurrentWave = 0;
        _waveClearedWaiting = false;
        _roundEnded = false;
        _roundResetTimer = 0f;
        IsEliminated = false;
        _localRespawnTimer = 0f;
        RoundWinnerBanner = "";
        if (_inventory != null) _inventory.ReviveFull();
        if (_playerMover != null) _playerMover.enabled = true;
        if (_hud != null && !string.IsNullOrEmpty(toastMsg)) _hud.ShowToast(toastMsg, 2.8f);
    }

    private Vector2 GetSpawnLocalForPlayer(int pid, int team)
    {
        Vector2 center = ArenaCenterLocal;
        if (Mode == OnlineMode.PvP && SubMode == PvpSubMode.Duel1v1)
        {
            float side = (pid % 2 == 1) ? -3.4f : 3.4f;
            return center + new Vector2(side, 0f);
        }
        if (Mode == OnlineMode.PvP && SubMode == PvpSubMode.TeamVsTeam)
        {
            float side = team == TeamBlue ? 3.8f : -3.8f;
            float spreadY = ((pid % 4) - 1.5f) * 0.95f;
            return center + new Vector2(side, spreadY);
        }
        float radius = (Mode == OnlineMode.PvP && SubMode == PvpSubMode.BattleRoyale) ? 5.6f : 2.6f;
        float angle = ((pid - 1) % MaxPlayers) * (Mathf.PI * 2f / Mathf.Max(2, MaxPlayers));
        return center + new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius * 0.65f);
    }

    private void InitBattleRoyaleRound(bool resetCenter)
    {
        Vector2 center = _arenaMap != null ? _arenaMap.CenterLocalPosition : Vector2.zero;
        if (resetCenter || _brZoneCenter == Vector2.zero)
            _brZoneCenter = center + new Vector2(UnityEngine.Random.Range(-1.4f, 1.4f), UnityEngine.Random.Range(-0.8f, 0.8f));
        _brZoneRadius = BrStartRadius;
        _brZoneDmgTimer = 0f;
        _brRoundStartCount = ConnectedPlayerCount;
        EnsureBrRingVisual();
    }

    private void SaveOfflineBackup()
    {
        if (_backup.valid) return;
        _backup = new OfflineBackup
        {
            valid = true,
            zone = _zoneManager != null ? _zoneManager.CurrentZone : ZoneTransitionManager25D.ActiveZone.MainHouse,
            localPos = _playerMover != null ? (Vector2)_playerMover.transform.localPosition : Vector2.zero,
            facing = _animator != null ? _animator.CurrentFacing : PlayerSpriteAnimator25D.FacingDirection.SE,
            stats = _inventory != null ? _inventory.ExportSaveData() : null,
            skills = _skillSys != null ? _skillSys.ExportSaveData() : null,
            outfitId = _animator != null ? _animator.WardrobeOutfitId : ""
        };
    }

    private void RestoreOfflineBackup()
    {
        if (!_backup.valid) return;
        ResolveRefs();
        if (_inventory != null && _backup.stats != null) _inventory.ImportSaveData(_backup.stats);
        if (_skillSys != null && _backup.skills != null) _skillSys.ImportSaveData(_backup.skills);
        if (_animator != null && !string.IsNullOrEmpty(_backup.outfitId)) _animator.SetOutfitById(_backup.outfitId);
        if (_zoneManager != null) _zoneManager.ApplyLoadedZone(_backup.zone, _backup.localPos, _backup.facing, relocateCompanions: false);
        if (_playerMover != null) _playerMover.enabled = true;
        _backup.valid = false;
    }

    private void ApplyLoadoutToLocalPlayer()
    {
        ResolveRefs();
        if (_inventory == null) return;

        WeaponOption wp = GetWeaponOption(SelectedWeaponId);
        PlayerInventoryStatus25D.InventoryItem existing = _inventory.FindItem(wp.id);
        if (existing == null)
        {
            PlayerInventoryStatus25D.InventoryItem granted = new PlayerInventoryStatus25D.InventoryItem
            {
                id = wp.id,
                displayName = wp.displayName,
                description = wp.tag,
                category = PlayerInventoryStatus25D.ItemCategory.Weapon,
                quantity = 1,
                attackBonus = wp.attackBonus,
                critChanceBonus = wp.critBonus,
                icon = Resources.Load<Texture2D>(wp.iconPath)
            };
            _inventory.AddItem(granted);
        }

        // Equip selected free weapon directly via index lookup
        int slotIdx = -1;
        for (int i = 0; i < _inventory.Items.Count; i++)
        {
            if (_inventory.Items[i] != null && _inventory.Items[i].id == wp.id) { slotIdx = i; break; }
        }
        if (slotIdx >= 0 && _inventory.EquippedWeaponId != wp.id)
        {
            _inventory.UseOrEquipItem(slotIdx);
        }

        // Keep online fighters balanced & well-resourced so fights feel awesome
        _inventory.ApplyOnlineStatsBaseline(onlineHp: 320, onlineMp: 160, onlineAtk: 14, onlineDef: 6);
        if (_localRespawnTimer <= 0f) _inventory.ReviveFull();
    }

    public void SwitchModeByHost(OnlineMode newMode)
    {
        SwitchModeByHost(newMode, SubMode);
    }

    public void SwitchModeByHost(OnlineMode newMode, PvpSubMode newSubMode)
    {
        if (Role != SessionRole.Host || Phase == MatchPhase.Disconnected) return;
        Mode = newMode;
        SubMode = newSubMode;
        ClearEnemies();
        DestroyBrRing();
        CurrentWave = 0;
        _waveClearedWaiting = false;
        ResetRoundStateLocal(resetMatchScores: true);

        if (Phase == MatchPhase.Playing)
        {
            if (Mode == OnlineMode.CoOp)
                StartNextWave();
            else if (SubMode == PvpSubMode.BattleRoyale)
                InitBattleRoyaleRound(true);
        }

        string desc = Mode == OnlineMode.CoOp
            ? "Chuyển sang chế độ Co-op (Đánh Boss & Quái)!"
            : $"Chuyển sang chế độ PvP — {GetPvpSubModeLabel(SubMode)}!";
        BroadcastFromHost(new NetMsg
        {
            t = "mode",
            mode = (int)Mode,
            subMode = (int)SubMode,
            diff = (int)Difficulty,
            wave = CurrentWave,
            zoneX = _brZoneCenter.x,
            zoneY = _brZoneCenter.y,
            zoneR = _brZoneRadius,
            text = desc
        });
        if (_hud != null) _hud.ShowToast(desc, 2.8f);
    }

    public void RestartRoundByHost(bool resetMatchScores)
    {
        if (Role != SessionRole.Host || Phase != MatchPhase.Playing) return;
        if (resetMatchScores) RoundNumber = 1;
        else RoundNumber++;
        ResetRoundStateLocal(resetMatchScores);
        if (Mode == OnlineMode.PvP && SubMode == PvpSubMode.BattleRoyale) InitBattleRoyaleRound(true);
        string msg = Mode == OnlineMode.PvP
            ? $"⚔ Bắt đầu ván {RoundNumber} — {GetPvpSubModeLabel(SubMode)}!"
            : "Đã làm mới trận đấu!";
        BroadcastFromHost(new NetMsg
        {
            t = "round_reset",
            mode = (int)Mode,
            subMode = (int)SubMode,
            wave = RoundNumber,
            score = resetMatchScores ? 1 : 0,
            zoneX = _brZoneCenter.x,
            zoneY = _brZoneCenter.y,
            zoneR = _brZoneRadius,
            text = msg
        });
        if (_hud != null) _hud.ShowToast(msg, 2.6f);
    }

    private void ResetRoundStateLocal(bool resetMatchScores)
    {
        IsEliminated = false;
        _localRespawnTimer = 0f;
        _roundEnded = false;
        _roundResetTimer = 0f;
        RoundWinnerBanner = "";
        if (resetMatchScores)
        {
            LocalScore = 0;
            LocalDeaths = 0;
            RedTeamScore = 0;
            BlueTeamScore = 0;
            foreach (var kv in _remotes) { kv.Value.score = 0; kv.Value.deaths = 0; }
        }
        if (Mode == OnlineMode.PvP && SubMode == PvpSubMode.TeamVsTeam)
        {
            if (LocalTeam != TeamRed && LocalTeam != TeamBlue)
                LocalTeam = (LocalPlayerId % 2 == 1) ? TeamRed : TeamBlue;
        }
        else
        {
            LocalTeam = TeamNone;
        }
        if (_inventory != null) _inventory.ReviveFull();
        if (_playerMover != null)
        {
            Vector2 sp = GetSpawnLocalForPlayer(LocalPlayerId, LocalTeam);
            _playerMover.transform.localPosition = new Vector3(sp.x, sp.y, 0f);
            _playerMover.enabled = true;
            _playerMover.UpdatePlaneDepthSort();
        }
        if (Mode == OnlineMode.PvP && SubMode == PvpSubMode.BattleRoyale)
            EnsureBrRingVisual();
        else
            DestroyBrRing();
    }

    public void SwapLocalTeam()
    {
        if (Mode != OnlineMode.PvP || SubMode != PvpSubMode.TeamVsTeam) return;
        LocalTeam = LocalTeam == TeamRed ? TeamBlue : TeamRed;
        if (_hud != null) _hud.ShowToast($"Đã đổi sang Đội {GetTeamLabel(LocalTeam)}!", 2.0f);
        SendLocalState();
    }

    public void TriggerWaveByHost()
    {
        if (Role != SessionRole.Host || Phase != MatchPhase.Playing) return;
        if (Mode != OnlineMode.CoOp) SwitchModeByHost(OnlineMode.CoOp);
        else StartNextWave();
    }

    public void TriggerBossByHost()
    {
        if (Role != SessionRole.Host || Phase != MatchPhase.Playing) return;
        if (Mode != OnlineMode.CoOp) Mode = OnlineMode.CoOp;
        EnemyArchetype boss = BossArchetypes[UnityEngine.Random.Range(0, BossArchetypes.Length)];
        SpawnEnemyAuthoritative(boss, CurrentWave <= 0 ? 1 : CurrentWave);
        string msg = $"⚠ {boss.displayName} đã xuất hiện trong Đấu trường!";
        BroadcastFromHost(new NetMsg { t = "chat", name = "HỆ THỐNG", text = msg });
        if (_hud != null) _hud.ShowToast(msg, 3.2f);
    }

    private void StartNextWave()
    {
        if (Role != SessionRole.Host || Mode != OnlineMode.CoOp) return;
        CurrentWave++;
        _waveClearedWaiting = false;

        int minionCount = Mathf.Min(12, 3 + CurrentWave * 2);
        int maxIdx = Mathf.Clamp(2 + CurrentWave, 2, MinionArchetypes.Length);
        for (int i = 0; i < minionCount; i++)
        {
            EnemyArchetype arch = MinionArchetypes[UnityEngine.Random.Range(0, maxIdx)];
            SpawnEnemyAuthoritative(arch, CurrentWave);
        }

        // Spawn a Boss every wave from Wave 2+, or on Wave 1 spawn a tougher mini-boss pack
        if (CurrentWave >= 2)
        {
            EnemyArchetype boss = BossArchetypes[(CurrentWave - 2) % BossArchetypes.Length];
            SpawnEnemyAuthoritative(boss, CurrentWave);
        }

        string txt = CurrentWave >= 2
            ? $"⚔ ĐỢT {CurrentWave}: Quái + Boss xuất hiện!"
            : $"⚔ ĐỢT {CurrentWave}: {minionCount} quái đã xuất hiện!";
        BroadcastFromHost(new NetMsg { t = "wave", wave = CurrentWave, text = txt });
        if (_hud != null) _hud.ShowToast(txt, 3.2f);
    }

    private float GetDifficultyScale()
    {
        switch (Difficulty)
        {
            case GameSaveSystem25D.GameDifficulty.Medium: return 1.35f;
            case GameSaveSystem25D.GameDifficulty.Hard: return 1.75f;
            case GameSaveSystem25D.GameDifficulty.Extreme: return 2.35f;
            default: return 1.0f;
        }
    }

    private void SpawnEnemyAuthoritative(EnemyArchetype arch, int wave)
    {
        Vector2 center = ArenaCenterLocal;
        float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        float dist = UnityEngine.Random.Range(3.2f, 6.2f);
        Vector2 pos = ArenaClampMove(center, new Vector2(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist * 0.65f));

        float scaleDiff = GetDifficultyScale() * (1f + (wave - 1) * 0.14f);
        int maxHp = Mathf.Max(20, Mathf.RoundToInt(arch.baseHp * scaleDiff));
        int atk = Mathf.Max(4, Mathf.RoundToInt(arch.baseAtk * (0.9f + 0.12f * (wave - 1)) * Mathf.Lerp(1f, GetDifficultyScale(), 0.55f)));

        OnlineEnemy en = new OnlineEnemy
        {
            netId = _nextEnemyNetId++,
            key = arch.key,
            displayName = arch.displayName,
            isBoss = arch.isBoss,
            hp = maxHp,
            maxHp = maxHp,
            atk = atk,
            speed = arch.speed,
            scale = arch.scale,
            hitRadius = arch.hitRadius,
            hitCooldown = arch.hitCooldown,
            scoreValue = arch.scoreValue,
            pos = pos,
            targetPos = pos
        };
        CreateEnemyVisual(en);
        _enemies[en.netId] = en;
    }

    // ==================== COMBAT HOOKS (Normal Attack & Skills) ====================

    public void OnLocalSkillAreaHit(Vector2 centerLocal, float radius, int baseDmg, string skillLabel, Color tint)
    {
        if (Phase != MatchPhase.Playing || _localRespawnTimer > 0f || IsEliminated) return;
        PerformOnlineHitCheck(centerLocal, radius, baseDmg, skillLabel, tint);
    }

    private void UpdateLocalNormalAttack()
    {
        if (Phase != MatchPhase.Playing || _localRespawnTimer > 0f || IsEliminated) return;
        if (_loadoutModalOpen || GameTitleMenu25D.IsOverlayOpen) return;
        if (_hud != null && _hud.IsAnyPanelOpen) return;
        if (_normalAtkCooldown > 0f) { _normalAtkCooldown -= Time.deltaTime; return; }

        bool pressed = false;
        Keyboard kb = Keyboard.current;
        if (kb != null && (kb.jKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) pressed = true;
        if (MobileControls25D.AttackPressedThisFrame) pressed = true;
        if (!pressed && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            Vector2 sp = Mouse.current.position.ReadValue();
            bool overOnlineHud = false;
            if (_lastGuiScale > 0.001f)
            {
                Vector2 vp = new Vector2(sp.x / _lastGuiScale, (Screen.height - sp.y) / _lastGuiScale);
                overOnlineHud = _onlineHudRect.Contains(vp);
            }
            if (!overOnlineHud &&
                !(_skillSys != null && _skillSys.IsScreenPointOverSkillBar(sp)) &&
                !(_hud != null && _hud.IsScreenPointOverHudControls(sp)))
            {
                pressed = true;
            }
        }
        if (!pressed || _playerMover == null || _inventory == null) return;

        _normalAtkCooldown = OnlineNormalAtkCooldown;
        if (_animator != null) _animator.PlayMelee();
        GameAudioManager25D.PlayMeleeSwing();

        WeaponOption wp = GetWeaponOption(SelectedWeaponId);
        Vector2 pPos = _playerMover.transform.localPosition;
        Vector2 dir = GetFacingVector();
        Vector2 hitCenter = pPos + dir * (wp.range * 0.55f);
        PerformOnlineHitCheck(hitCenter, wp.range, _inventory.TotalAttack, wp.displayName, new Color(1f, 0.92f, 0.55f));
    }

    private void PerformOnlineHitCheck(Vector2 centerLocal, float radius, int baseDmg, string label, Color tint)
    {
        if (_inventory == null) return;

        // 1. Co-op: hit spawned enemies & bosses
        if (Mode == OnlineMode.CoOp)
        {
            List<int> hitEnemyIds = new List<int>();
            foreach (var kv in _enemies)
            {
                OnlineEnemy e = kv.Value;
                if (e.hp <= 0) continue;
                float hitDist = radius + (e.isBoss ? 0.55f : 0.25f);
                if (Vector2.Distance(centerLocal, e.pos) <= hitDist) hitEnemyIds.Add(e.netId);
            }
            for (int i = 0; i < hitEnemyIds.Count; i++)
            {
                int eid = hitEnemyIds[i];
                if (!_enemies.TryGetValue(eid, out OnlineEnemy e)) continue;
                int dmg = _inventory.RollAttackDamage(baseDmg, out bool crit);
                SpawnFloater(GetEnemyWorldPos(e) + Vector3.up * 0.55f, crit ? $"CRIT {dmg}!" : $"-{dmg}", crit ? new Color(1f, 0.86f, 0.25f) : tint);
                e.hitFlash = 0.14f;
                if (Role == SessionRole.Host)
                {
                    ApplyEnemyDamageAuthoritative(eid, dmg, LocalPlayerId, label, crit);
                }
                else
                {
                    SendFromClient(new NetMsg { t = "coop_hit", enemyId = eid, dmg = dmg, crit = crit, skillId = label, pid = LocalPlayerId });
                }
            }
        }
        // 2. PvP: hit other players (no friendly fire in Team v Team!)
        else if (Mode == OnlineMode.PvP)
        {
            if (_roundEnded) return;
            foreach (var kv in _remotes)
            {
                RemotePlayerState r = kv.Value;
                if (!r.alive) continue;
                if (SubMode == PvpSubMode.TeamVsTeam && LocalTeam != TeamNone && r.team == LocalTeam) continue;
                if (Vector2.Distance(centerLocal, r.currentPos) <= radius + 0.35f)
                {
                    int dmg = _inventory.RollAttackDamage(baseDmg, out bool crit);
                    r.hitFlash = 0.14f;
                    SpawnFloater(GetRemoteWorldPos(r) + Vector3.up * 0.55f, crit ? $"CRIT {dmg}!" : $"-{dmg}", crit ? new Color(1f, 0.86f, 0.25f) : new Color(1f, 0.45f, 0.40f));
                    NetMsg hit = new NetMsg { t = "pvp_hit", targetPid = r.playerId, pid = LocalPlayerId, dmg = dmg, crit = crit, skillId = label };
                    if (Role == SessionRole.Host) RelayPvpHit(hit);
                    else SendFromClient(hit);
                }
            }
        }
    }

    private void ApplyEnemyDamageAuthoritative(int enemyId, int dmg, int attackerPid, string label, bool crit)
    {
        if (!_enemies.TryGetValue(enemyId, out OnlineEnemy e) || e.hp <= 0) return;
        e.hp = Mathf.Max(0, e.hp - dmg);
        e.hitFlash = 0.14f;
        if (e.hp <= 0)
        {
            if (attackerPid == LocalPlayerId)
            {
                LocalScore += e.scoreValue;
                if (_inventory != null) _inventory.RestoreVitals(e.isBoss ? 80 : 14, 10, 0, e.isBoss ? 40 : 8);
            }
            else if (_remotes.TryGetValue(attackerPid, out RemotePlayerState rp))
            {
                rp.score += e.scoreValue;
            }

            if (e.isBoss)
            {
                string killer = attackerPid == LocalPlayerId ? GameSaveSystem25D.PlayerName : (_remotes.TryGetValue(attackerPid, out var rr) ? rr.name : "Đồng đội");
                string msg = $"★ {killer} đã hạ gục {e.displayName}! (+{e.scoreValue} điểm)";
                BroadcastFromHost(new NetMsg { t = "chat", name = "HỆ THỐNG", text = msg });
                if (_hud != null) _hud.ShowToast(msg, 3.6f);
            }
            DestroyEnemyVisual(e);
            _enemies.Remove(enemyId);

            if (_enemies.Count == 0 && Mode == OnlineMode.CoOp && !_waveClearedWaiting)
            {
                _waveClearedWaiting = true;
                _waveNextTimer = 3.5f;
                string clr = $"✓ Đã quét sạch Đợt {CurrentWave}! Đợt tiếp theo sau 3.5 giây...";
                BroadcastFromHost(new NetMsg { t = "wave", wave = CurrentWave, text = clr });
                if (_hud != null) _hud.ShowToast(clr, 3.0f);
            }
        }
    }

    private void RelayPvpHit(NetMsg hit)
    {
        if (hit.targetPid == LocalPlayerId)
        {
            ApplyIncomingDamageToLocal(hit.dmg, hit.pid, hit.skillId, hit.crit, isEnemy: false);
        }
        else if (_clients.TryGetValue(hit.targetPid, out ClientConn conn))
        {
            SendRawSafe(conn.stream, conn.writeLock, hit);
        }
    }

    private void ApplyIncomingDamageToLocal(int rawDmg, int attackerPid, string label, bool crit, bool isEnemy)
    {
        if (_inventory == null || _localRespawnTimer > 0f) return;
        int dealt = _inventory.TakeDamage(rawDmg);
        if (_playerMover != null)
        {
            Color col = isEnemy ? new Color(1f, 0.42f, 0.32f) : (crit ? new Color(1f, 0.85f, 0.2f) : new Color(1f, 0.35f, 0.35f));
            SpawnFloater(_playerMover.transform.position + Vector3.up * 0.55f, dealt > 0 ? $"-{dealt}" : "ĐỠ!", col);
        }

        if (_inventory.Hp <= 0)
        {
            LocalDeaths++;
            if (_playerMover != null) _playerMover.enabled = false;
            bool noRespawnRound = Mode == OnlineMode.PvP && (SubMode == PvpSubMode.Duel1v1 || SubMode == PvpSubMode.BattleRoyale);
            if (noRespawnRound)
            {
                IsEliminated = true;
                _localRespawnTimer = 0f;
            }
            else
            {
                _localRespawnTimer = RespawnDelaySeconds;
            }

            string killer = isEnemy ? label : (_remotes.TryGetValue(attackerPid, out var rp) ? rp.name : "Đối thủ");
            string deathMsg = isEnemy
                ? (noRespawnRound ? $"{GameSaveSystem25D.PlayerName} đã bị loại bởi {killer}!" : $"{GameSaveSystem25D.PlayerName} đã bị {killer} hạ gục! Hồi sinh sau 3s...")
                : (noRespawnRound ? $"{killer} đã loại {GameSaveSystem25D.PlayerName} bằng {label}!" : $"{killer} đã hạ gục {GameSaveSystem25D.PlayerName} bằng {label}!");
            if (_hud != null) _hud.ShowToast(deathMsg, 3.2f);
            if (Role == SessionRole.Host)
            {
                if (!isEnemy) AwardPvpKillAuthoritative(attackerPid, LocalTeam);
                BroadcastFromHost(new NetMsg { t = "chat", name = "HỆ THỐNG", text = deathMsg });
            }
            else
            {
                SendFromClient(new NetMsg { t = "chat", name = "HỆ THỐNG", text = deathMsg });
                if (!isEnemy) SendFromClient(new NetMsg { t = "score_add", pid = attackerPid, score = 1, team = LocalTeam });
            }
        }
    }

    private void AwardPvpKillAuthoritative(int killerPid, int victimTeam)
    {
        if (SubMode != PvpSubMode.Duel1v1)
        {
            if (killerPid == LocalPlayerId) LocalScore += 1;
            else if (_remotes.TryGetValue(killerPid, out var kr)) kr.score += 1;
        }

        if (Mode == OnlineMode.PvP && SubMode == PvpSubMode.TeamVsTeam)
        {
            if (victimTeam == TeamRed) BlueTeamScore++;
            else if (victimTeam == TeamBlue) RedTeamScore++;
            BroadcastFromHost(new NetMsg { t = "team_score", redScore = RedTeamScore, blueScore = BlueTeamScore });
            if (RedTeamScore >= TeamKillsToWin || BlueTeamScore >= TeamKillsToWin)
            {
                string winTeam = RedTeamScore >= TeamKillsToWin ? "ĐỘI ĐỎ" : "ĐỘI XANH";
                AnnounceRoundWinner($"{winTeam} CHIẾN THẮNG! ({RedTeamScore} – {BlueTeamScore})", autoNextRound: false);
            }
        }
    }

    private void AnnounceRoundWinner(string banner, bool autoNextRound)
    {
        _roundEnded = true;
        RoundWinnerBanner = banner;
        _roundResetTimer = autoNextRound ? 3.5f : 0f;
        BroadcastFromHost(new NetMsg { t = "round_end", text = banner, wave = RoundNumber });
        if (_hud != null) _hud.ShowToast($"👑 {banner}", 4.2f);
    }

    // ==================== MAIN UPDATE LOOP ====================

    private void Update()
    {
        DrainNetworkErrors();
        DrainInbox();

        if (Phase == MatchPhase.Disconnected) return;

        // Toggle quick online loadout ([L]) & scoreboard ([Tab])
        Keyboard kb = Keyboard.current;
        if (kb != null && !GameTitleMenu25D.IsOverlayOpen)
        {
            if (kb.lKey.wasPressedThisFrame)
            {
                _loadoutModalOpen = !_loadoutModalOpen;
                if (_hud != null) _hud.SetExternalPanelOpen(_loadoutModalOpen);
            }
            else if (kb.escapeKey.wasPressedThisFrame && _loadoutModalOpen)
            {
                _loadoutModalOpen = false;
                if (_hud != null) _hud.SetExternalPanelOpen(false);
            }
            _scoreboardOpen = kb.tabKey.isPressed;
        }

        if (Phase == MatchPhase.Playing)
        {
            // Respawn countdown (disabled when eliminated in 1v1 / Battle Royale)
            if (_localRespawnTimer > 0f && !IsEliminated)
            {
                _localRespawnTimer -= Time.deltaTime;
                if (_localRespawnTimer <= 0f)
                {
                    RespawnLocalPlayerInArena();
                }
            }

            UpdateLocalNormalAttack();
            UpdateEnemySimulationAndVisuals();
            UpdatePvpRulesAndZone();
        }
        UpdateRemoteVisuals();
        UpdateFloaters();

        // Broadcast local player state
        _stateSendTimer -= Time.deltaTime;
        if (_stateSendTimer <= 0f)
        {
            _stateSendTimer = StateSendInterval;
            SendLocalState();
        }
    }

    private void RespawnLocalPlayerInArena()
    {
        if (_inventory != null) _inventory.ReviveFull();
        if (_playerMover != null)
        {
            Vector2 sp = GetSpawnLocalForPlayer(LocalPlayerId, LocalTeam);
            _playerMover.transform.localPosition = new Vector3(sp.x, sp.y, 0f);
            _playerMover.enabled = true;
            _playerMover.UpdatePlaneDepthSort();
        }
        if (_hud != null) _hud.ShowToast("Đã hồi sinh!", 1.5f);
    }

    private void UpdatePvpRulesAndZone()
    {
        if (Mode != OnlineMode.PvP) return;

        // 1. Battle Royale shrinking safe zone & out-of-zone damage
        if (SubMode == PvpSubMode.BattleRoyale)
        {
            if (Role == SessionRole.Host && !_roundEnded)
            {
                float shrinkRate = (BrStartRadius - BrMinRadius) / BrShrinkDuration;
                _brZoneRadius = Mathf.Max(BrMinRadius, _brZoneRadius - shrinkRate * Time.deltaTime);
                _brSyncTimer -= Time.deltaTime;
                if (_brSyncTimer <= 0f && _clients.Count > 0)
                {
                    _brSyncTimer = 0.25f;
                    BroadcastFromHost(new NetMsg { t = "br_sync", zoneX = _brZoneCenter.x, zoneY = _brZoneCenter.y, zoneR = _brZoneRadius });
                }
            }
            UpdateBrRingVisual();

            if (!IsEliminated && !_roundEnded && _playerMover != null)
            {
                Vector2 myPos = _playerMover.transform.localPosition;
                if (Vector2.Distance(myPos, _brZoneCenter) > _brZoneRadius)
                {
                    _brZoneDmgTimer -= Time.deltaTime;
                    if (_brZoneDmgTimer <= 0f)
                    {
                        _brZoneDmgTimer = 1.0f;
                        int tickDmg = Mathf.RoundToInt(Mathf.Lerp(26f, 12f, Mathf.InverseLerp(BrMinRadius, BrStartRadius, _brZoneRadius)));
                        ApplyIncomingDamageToLocal(tickDmg, 0, "Vòng bo", false, isEnemy: true);
                        if (_hud != null) _hud.ShowToast("⚠ Bạn đang ở ngoài Vòng bo!", 1.2f);
                    }
                }
                else
                {
                    _brZoneDmgTimer = 0.25f;
                }
            }
        }

        // 2. Host round-end checks (1v1 & Battle Royale)
        if (Role != SessionRole.Host) return;
        if (_roundEnded)
        {
            if (_roundResetTimer > 0f)
            {
                _roundResetTimer -= Time.deltaTime;
                if (_roundResetTimer <= 0f) RestartRoundByHost(resetMatchScores: false);
            }
            return;
        }

        if (_remotes.Count == 0) return;

        int aliveCount = (!IsEliminated && _localRespawnTimer <= 0f) ? 1 : 0;
        string lastAliveName = (!IsEliminated && _localRespawnTimer <= 0f) ? GameSaveSystem25D.PlayerName : "";
        int lastAlivePid = (!IsEliminated && _localRespawnTimer <= 0f) ? LocalPlayerId : -1;
        foreach (var kv in _remotes)
        {
            if (kv.Value.alive)
            {
                aliveCount++;
                lastAliveName = kv.Value.name;
                lastAlivePid = kv.Key;
            }
        }

        if (SubMode == PvpSubMode.Duel1v1 && aliveCount <= 1)
        {
            if (lastAlivePid == LocalPlayerId) LocalScore++;
            else if (_remotes.TryGetValue(lastAlivePid, out var wr)) wr.score++;

            int topScore = Mathf.Max(LocalScore, 0);
            foreach (var kv in _remotes) if (kv.Value.score > topScore) topScore = kv.Value.score;
            if (topScore >= DuelRoundsToWin)
            {
                AnnounceRoundWinner($"★ {lastAliveName} CHIẾN THẮNG 1V1 ({topScore}/{DuelRoundsToWin} hiệp)!", autoNextRound: false);
            }
            else
            {
                AnnounceRoundWinner($"{lastAliveName} thắng hiệp {RoundNumber}! Chuẩn bị hiệp mới...", autoNextRound: true);
            }
        }
        else if (SubMode == PvpSubMode.BattleRoyale && _brRoundStartCount >= 2 && aliveCount <= 1)
        {
            string winTxt = aliveCount == 1
                ? $"👑 TOP 1: {lastAliveName} CHIẾN THẮNG BATTLE ROYALE!"
                : "Hoà! Không còn ai sống sót!";
            AnnounceRoundWinner(winTxt, autoNextRound: false);
        }
    }

    private void EnsureBrRingVisual()
    {
        if (_brRingGo != null) return;
        Transform parent = EnsureOnlineArenaClone().transform;
        if (parent == null) return;
        _brRingGo = new GameObject("Online_BR_SafeZoneRing");
        _brRingGo.transform.SetParent(parent, false);
        _brRingLine = _brRingGo.AddComponent<LineRenderer>();
        _brRingLine.loop = true;
        _brRingLine.useWorldSpace = false;
        _brRingLine.positionCount = 64;
        _brRingLine.startWidth = 0.14f;
        _brRingLine.endWidth = 0.14f;
        Material mat = new Material(Shader.Find("Sprites/Default"));
        _brRingLine.material = mat;
        _brRingLine.startColor = new Color(1f, 0.28f, 0.20f, 0.92f);
        _brRingLine.endColor = new Color(1f, 0.52f, 0.20f, 0.92f);
        _brRingLine.sortingOrder = 500;
        UpdateBrRingVisual();
    }

    private void UpdateBrRingVisual()
    {
        if (_brRingLine == null) return;
        int n = _brRingLine.positionCount;
        for (int i = 0; i < n; i++)
        {
            float a = (i / (float)n) * Mathf.PI * 2f;
            _brRingLine.SetPosition(i, new Vector3(_brZoneCenter.x + Mathf.Cos(a) * _brZoneRadius, _brZoneCenter.y + Mathf.Sin(a) * _brZoneRadius * 0.65f, 0f));
        }
    }

    private void DestroyBrRing()
    {
        if (_brRingGo != null) Destroy(_brRingGo);
        _brRingGo = null;
        _brRingLine = null;
    }

    private void DrainNetworkErrors()
    {
        while (_netErrors.TryDequeue(out string err))
        {
            IsConnecting = false;
            StatusMessage = err;
            Action<bool, string> cb = _pendingJoinCallback;
            _pendingJoinCallback = null;
            cb?.Invoke(false, err);
            if (Phase == MatchPhase.Playing && Role == SessionRole.Client)
            {
                LeaveRoom(returnToTitle: true);
                if (_hud != null) _hud.ShowToast(err, 3.6f);
            }
        }
    }

    private void DrainInbox()
    {
        while (_inbox.TryDequeue(out IncomingPacket pkt))
        {
            NetMsg m = pkt.msg;
            if (m == null || string.IsNullOrEmpty(m.t)) continue;

            if (Role == SessionRole.Host) HandleHostMsg(pkt.fromClientId, m);
            else if (Role == SessionRole.Client) HandleClientMsg(m);
        }
    }

    private void HandleHostMsg(int fromId, NetMsg m)
    {
        switch (m.t)
        {
            case "join":
                if (_clients.TryGetValue(fromId, out ClientConn conn))
                {
                    RemotePlayerState rp = EnsureRemote(fromId);
                    rp.name = GameSaveSystem25D.SanitizePlayerName(m.name);
                    rp.outfitId = string.IsNullOrEmpty(m.outfitId) ? "black_tactical" : m.outfitId;
                    rp.weaponId = string.IsNullOrEmpty(m.weaponId) ? "iron_sword" : m.weaponId;
                    if (Mode == OnlineMode.PvP && SubMode == PvpSubMode.TeamVsTeam)
                        rp.team = (fromId % 2 == 1) ? TeamRed : TeamBlue;
                    else
                        rp.team = TeamNone;
                    if (Mode == OnlineMode.PvP && SubMode == PvpSubMode.BattleRoyale && !_roundEnded)
                        _brRoundStartCount = Mathf.Max(_brRoundStartCount, ConnectedPlayerCount);

                    SendRawSafe(conn.stream, conn.writeLock, new NetMsg
                    {
                        t = "welcome",
                        pid = fromId,
                        roomName = RoomName,
                        mode = (int)Mode,
                        subMode = (int)SubMode,
                        diff = (int)Difficulty,
                        wave = CurrentWave,
                        team = rp.team,
                        redScore = RedTeamScore,
                        blueScore = BlueTeamScore,
                        score = Phase == MatchPhase.Playing ? 1 : 0,
                        zoneX = _brZoneCenter.x,
                        zoneY = _brZoneCenter.y,
                        zoneR = _brZoneRadius,
                        name = GameSaveSystem25D.PlayerName
                    });
                    string extra = (Mode == OnlineMode.PvP && SubMode == PvpSubMode.Duel1v1 && ConnectedPlayerCount > 2)
                        ? " (Lưu ý: 1v1 hợp nhất với 2 người — Host có thể đổi sang Team v Team / Battle Royale!)"
                        : "";
                    string joinedMsg = $"✦ {rp.name} đã vào phòng!{extra}";
                    BroadcastFromHost(new NetMsg { t = "chat", name = "HỆ THỐNG", text = joinedMsg });
                    if (_hud != null) _hud.ShowToast(joinedMsg, 3.2f);
                }
                break;
            case "state":
                UpdateRemoteStateFromMsg(fromId, m);
                m.pid = fromId;
                BroadcastFromHost(m, excludePid: fromId);
                break;
            case "pvp_hit":
                m.pid = fromId;
                RelayPvpHit(m);
                break;
            case "coop_hit":
                ApplyEnemyDamageAuthoritative(m.enemyId, m.dmg, fromId, m.skillId, m.crit);
                break;
            case "score_add":
                AwardPvpKillAuthoritative(m.pid, m.team);
                break;
            case "chat":
                BroadcastFromHost(m);
                if (_hud != null && !string.IsNullOrEmpty(m.text)) _hud.ShowToast(m.text, 2.8f);
                break;
            case "leave":
                RemoveClient(fromId);
                break;
        }
    }

    private void HandleClientMsg(NetMsg m)
    {
        switch (m.t)
        {
            case "welcome":
                IsConnecting = false;
                LocalPlayerId = m.pid;
                RoomName = string.IsNullOrEmpty(m.roomName) ? "Phòng Online" : m.roomName;
                Mode = (OnlineMode)Mathf.Clamp(m.mode, 0, 1);
                SubMode = (PvpSubMode)Mathf.Clamp(m.subMode, 0, 2);
                Difficulty = (GameSaveSystem25D.GameDifficulty)Mathf.Clamp(m.diff, 0, 3);
                CurrentWave = m.wave;
                LocalTeam = m.team;
                RedTeamScore = m.redScore;
                BlueTeamScore = m.blueScore;
                if (m.zoneR > 0.1f) { _brZoneCenter = new Vector2(m.zoneX, m.zoneY); _brZoneRadius = m.zoneR; }
                StatusMessage = $"Đã vào phòng {RoomName}";
                EnterOnlineArena(isHost: false);
                if (m.score == 1)
                    BeginMatchLocal(isHost: false, m.wave, 1, new Vector2(m.zoneX, m.zoneY), m.zoneR);
                var cb = _pendingJoinCallback;
                _pendingJoinCallback = null;
                cb?.Invoke(true, StatusMessage);
                break;
            case "match_start":
                Mode = (OnlineMode)Mathf.Clamp(m.mode, 0, 1);
                SubMode = (PvpSubMode)Mathf.Clamp(m.subMode, 0, 2);
                Difficulty = (GameSaveSystem25D.GameDifficulty)Mathf.Clamp(m.diff, 0, 3);
                ClearEnemies();
                DestroyBrRing();
                BeginMatchLocal(isHost: false, m.wave, 1, new Vector2(m.zoneX, m.zoneY), m.zoneR);
                break;
            case "to_lobby":
                Mode = (OnlineMode)Mathf.Clamp(m.mode, 0, 1);
                SubMode = (PvpSubMode)Mathf.Clamp(m.subMode, 0, 2);
                Difficulty = (GameSaveSystem25D.GameDifficulty)Mathf.Clamp(m.diff, 0, 3);
                EnterLobbyStateLocal(m.text);
                break;
            case "state":
                if (m.pid != LocalPlayerId) UpdateRemoteStateFromMsg(m.pid, m);
                break;
            case "pvp_hit":
                if (m.targetPid == LocalPlayerId)
                    ApplyIncomingDamageToLocal(m.dmg, m.pid, m.skillId, m.crit, isEnemy: m.pid == 0);
                break;
            case "coop_sync":
                ApplyEnemySyncSnapshot(m.enemies);
                break;
            case "br_sync":
                _brZoneCenter = new Vector2(m.zoneX, m.zoneY);
                _brZoneRadius = m.zoneR;
                break;
            case "team_score":
                RedTeamScore = m.redScore;
                BlueTeamScore = m.blueScore;
                break;
            case "round_end":
                _roundEnded = true;
                RoundWinnerBanner = m.text ?? "";
                if (_hud != null && !string.IsNullOrEmpty(m.text)) _hud.ShowToast($"👑 {m.text}", 4.2f);
                break;
            case "round_reset":
                Mode = (OnlineMode)Mathf.Clamp(m.mode, 0, 1);
                SubMode = (PvpSubMode)Mathf.Clamp(m.subMode, 0, 2);
                RoundNumber = Mathf.Max(1, m.wave);
                if (m.zoneR > 0.1f) { _brZoneCenter = new Vector2(m.zoneX, m.zoneY); _brZoneRadius = m.zoneR; }
                ResetRoundStateLocal(resetMatchScores: m.score == 1);
                if (_hud != null && !string.IsNullOrEmpty(m.text)) _hud.ShowToast(m.text, 2.8f);
                break;
            case "wave":
                CurrentWave = m.wave;
                if (_hud != null && !string.IsNullOrEmpty(m.text)) _hud.ShowToast(m.text, 3.0f);
                break;
            case "mode":
                Mode = (OnlineMode)Mathf.Clamp(m.mode, 0, 1);
                SubMode = (PvpSubMode)Mathf.Clamp(m.subMode, 0, 2);
                Difficulty = (GameSaveSystem25D.GameDifficulty)Mathf.Clamp(m.diff, 0, 3);
                CurrentWave = m.wave;
                if (m.zoneR > 0.1f) { _brZoneCenter = new Vector2(m.zoneX, m.zoneY); _brZoneRadius = m.zoneR; }
                if (Mode != OnlineMode.CoOp) ClearEnemies();
                if (Phase == MatchPhase.Playing) ResetRoundStateLocal(resetMatchScores: true);
                if (_hud != null && !string.IsNullOrEmpty(m.text)) _hud.ShowToast(m.text, 3.0f);
                break;
            case "chat":
                if (_hud != null && !string.IsNullOrEmpty(m.text)) _hud.ShowToast(m.text, 3.0f);
                break;
            case "leave":
                if (m.pid == 1)
                {
                    if (_hud != null) _hud.ShowToast("Chủ phòng đã đóng phòng!", 3.2f);
                    LeaveRoom(returnToTitle: true);
                }
                else
                {
                    RemoveRemote(m.pid);
                }
                break;
        }
    }

    private void SendLocalState()
    {
        if (Phase == MatchPhase.Disconnected || _playerMover == null || _inventory == null) return;
        Vector2 pos = _playerMover.transform.localPosition;
        bool isMoving = Vector2.Distance(pos, _lastSentLocalPos) > 0.008f;
        _lastSentLocalPos = pos;
        NetMsg st = new NetMsg
        {
            t = "state",
            pid = LocalPlayerId,
            name = GameSaveSystem25D.PlayerName,
            x = pos.x,
            y = pos.y,
            facing = _animator != null ? (int)_animator.CurrentFacing : 0,
            moving = isMoving,
            outfitId = _animator != null ? _animator.CurrentOutfitId : "black_tactical",
            weaponId = SelectedWeaponId,
            hp = _inventory.Hp,
            maxHp = _inventory.MaxHp,
            atk = _inventory.TotalAttack,
            alive = !IsEliminated && _localRespawnTimer <= 0f,
            score = LocalScore,
            deaths = LocalDeaths,
            team = LocalTeam
        };
        if (Role == SessionRole.Host) BroadcastFromHost(st);
        else if (Role == SessionRole.Client) SendFromClient(st);
    }

    // ==================== ENEMY AI (HOST) & RENDERING ====================

    private void UpdateEnemySimulationAndVisuals()
    {
        if (Mode != OnlineMode.CoOp) return;

        if (Role == SessionRole.Host)
        {
            if (_waveClearedWaiting)
            {
                _waveNextTimer -= Time.deltaTime;
                if (_waveNextTimer <= 0f) StartNextWave();
            }

            List<int> alivePids = new List<int>();
            List<Vector2> alivePositions = new List<Vector2>();
            if (_localRespawnTimer <= 0f && _playerMover != null)
            {
                alivePids.Add(LocalPlayerId);
                alivePositions.Add(_playerMover.transform.localPosition);
            }
            foreach (var kv in _remotes)
            {
                if (kv.Value.alive)
                {
                    alivePids.Add(kv.Key);
                    alivePositions.Add(kv.Value.currentPos);
                }
            }

            foreach (var kv in _enemies)
            {
                OnlineEnemy e = kv.Value;
                if (e.hp <= 0) continue;
                if (e.atkTimer > 0f) e.atkTimer -= Time.deltaTime;
                if (e.atkAnimTimer > 0f) e.atkAnimTimer -= Time.deltaTime;
                if (e.hitFlash > 0f) e.hitFlash -= Time.deltaTime;

                if (alivePids.Count > 0)
                {
                    int bestIdx = 0;
                    float bestDist = Vector2.Distance(e.pos, alivePositions[0]);
                    for (int i = 1; i < alivePositions.Count; i++)
                    {
                        float d = Vector2.Distance(e.pos, alivePositions[i]);
                        if (d < bestDist) { bestDist = d; bestIdx = i; }
                    }
                    Vector2 target = alivePositions[bestIdx];
                    Vector2 diff = target - e.pos;
                    if (bestDist > e.hitRadius * 0.85f)
                    {
                        Vector2 step = diff.normalized * e.speed * Time.deltaTime;
                        e.pos = ArenaClampMove(e.pos, step);
                        e.animTimer += Time.deltaTime * 8.5f;
                    }
                    else if (e.atkTimer <= 0f)
                    {
                        e.atkTimer = e.hitCooldown;
                        e.atkAnimTimer = 0.42f;
                        int tPid = alivePids[bestIdx];
                        if (tPid == LocalPlayerId)
                            ApplyIncomingDamageToLocal(e.atk, 0, e.displayName, false, isEnemy: true);
                        else if (_clients.TryGetValue(tPid, out ClientConn conn))
                            SendRawSafe(conn.stream, conn.writeLock, new NetMsg { t = "pvp_hit", targetPid = tPid, pid = 0, dmg = e.atk, skillId = e.displayName });
                    }
                    e.facing = VectorToFacingIndex(diff);
                }
                SyncEnemyVisualTransform(e);
            }

            _enemySyncTimer -= Time.deltaTime;
            if (_enemySyncTimer <= 0f && _clients.Count > 0)
            {
                _enemySyncTimer = EnemySyncInterval;
                List<EnemyNetState> snap = new List<EnemyNetState>(_enemies.Count);
                foreach (var kv in _enemies)
                {
                    OnlineEnemy e = kv.Value;
                    snap.Add(new EnemyNetState
                    {
                        id = e.netId, key = e.key, name = e.displayName, boss = e.isBoss,
                        x = e.pos.x, y = e.pos.y, facing = e.facing, hp = e.hp, maxHp = e.maxHp,
                        atk = e.atkAnimTimer > 0f
                    });
                }
                BroadcastFromHost(new NetMsg { t = "coop_sync", enemies = snap.ToArray() });
            }
        }
        else if (Role == SessionRole.Client)
        {
            foreach (var kv in _enemies)
            {
                OnlineEnemy e = kv.Value;
                if (e.hitFlash > 0f) e.hitFlash -= Time.deltaTime;
                if (e.atkAnimTimer > 0f) e.atkAnimTimer -= Time.deltaTime;
                Vector2 delta = e.targetPos - e.pos;
                if (delta.magnitude > 0.03f) e.animTimer += Time.deltaTime * 8.5f;
                e.pos = Vector2.Lerp(e.pos, e.targetPos, Mathf.Clamp01(Time.deltaTime * 10f));
                SyncEnemyVisualTransform(e);
            }
        }
    }

    private void ApplyEnemySyncSnapshot(EnemyNetState[] list)
    {
        HashSet<int> aliveIds = new HashSet<int>();
        if (list != null)
        {
            for (int i = 0; i < list.Length; i++)
            {
                EnemyNetState s = list[i];
                if (s == null) continue;
                aliveIds.Add(s.id);
                if (!_enemies.TryGetValue(s.id, out OnlineEnemy e))
                {
                    e = new OnlineEnemy
                    {
                        netId = s.id, key = s.key, displayName = s.name, isBoss = s.boss,
                        hp = s.hp, maxHp = s.maxHp, pos = new Vector2(s.x, s.y), targetPos = new Vector2(s.x, s.y),
                        scale = s.boss ? 0.82f : 0.45f
                    };
                    CreateEnemyVisual(e);
                    _enemies[s.id] = e;
                }
                e.targetPos = new Vector2(s.x, s.y);
                e.facing = s.facing;
                e.hp = s.hp;
                e.maxHp = Mathf.Max(1, s.maxHp);
                if (s.atk) e.atkAnimTimer = 0.25f;
            }
        }
        List<int> removeIds = new List<int>();
        foreach (var kv in _enemies)
            if (!aliveIds.Contains(kv.Key)) removeIds.Add(kv.Key);
        for (int i = 0; i < removeIds.Count; i++)
        {
            DestroyEnemyVisual(_enemies[removeIds[i]]);
            _enemies.Remove(removeIds[i]);
        }
    }

    private void CreateEnemyVisual(OnlineEnemy e)
    {
        Transform parent = EnsureOnlineArenaClone().transform;
        if (parent == null) return;
        e.go = new GameObject($"OnlineEnemy_{e.key}_{e.netId}");
        e.go.transform.SetParent(parent, false);
        e.go.transform.localPosition = new Vector3(e.pos.x, e.pos.y, 0f);
        e.go.transform.localScale = Vector3.one * e.scale;
        e.sr = e.go.AddComponent<SpriteRenderer>();
        var sheets = LoadEnemySheets(e.key);
        e.walkRows = sheets.walk;
        e.atkRows = sheets.atk;
        if (e.walkRows != null && e.walkRows.Length > 0 && e.walkRows[0].Length > 0)
            e.sr.sprite = e.walkRows[0][0];
        SyncEnemyVisualTransform(e);
    }

    private void SyncEnemyVisualTransform(OnlineEnemy e)
    {
        if (e.go == null || e.sr == null) return;
        e.go.transform.localPosition = new Vector3(e.pos.x, e.pos.y, 0f);
        e.sr.sortingOrder = -Mathf.RoundToInt(e.pos.y * 100f);
        e.sr.color = e.hitFlash > 0f ? new Color(1f, 0.45f, 0.45f) : Color.white;
        Sprite[][] rows = (e.atkAnimTimer > 0f && e.atkRows != null) ? e.atkRows : e.walkRows;
        if (rows != null && rows.Length == 4)
        {
            int r = Mathf.Clamp(e.facing, 0, 3);
            Sprite[] frames = rows[r];
            if (frames != null && frames.Length > 0)
            {
                int idx = Mathf.FloorToInt(e.animTimer) % frames.Length;
                e.sr.sprite = frames[idx];
            }
        }
    }

    private (Sprite[][] walk, Sprite[][] atk) LoadEnemySheets(string key)
    {
        if (_enemySheetCache.TryGetValue(key, out var cached)) return cached;
        Texture2D wTex = Resources.Load<Texture2D>($"Enemies/{key}_WalkSheet");
        Texture2D aTex = Resources.Load<Texture2D>($"Enemies/{key}_AttackSheet");
        Sprite[][] walk = Slice8x4(wTex);
        Sprite[][] atk = Slice8x4(aTex);
        cached = (walk, atk);
        _enemySheetCache[key] = cached;
        return cached;
    }

    private static Sprite[][] Slice8x4(Texture2D tex)
    {
        if (tex == null) return null;
        int cols = 8, rows = 4;
        float cw = tex.width / (float)cols;
        float ch = tex.height / (float)rows;
        Sprite[][] outRows = new Sprite[rows][];
        for (int r = 0; r < rows; r++)
        {
            outRows[r] = new Sprite[cols];
            float y = tex.height - (r + 1) * ch;
            for (int c = 0; c < cols; c++)
            {
                outRows[r][c] = Sprite.Create(tex, new Rect(c * cw, y, cw, ch), new Vector2(0.5f, 0.08f), 120f);
            }
        }
        return outRows;
    }

    private static void DestroyEnemyVisual(OnlineEnemy e)
    {
        if (e != null && e.go != null) Destroy(e.go);
    }

    private void ClearEnemies()
    {
        foreach (var kv in _enemies) DestroyEnemyVisual(kv.Value);
        _enemies.Clear();
    }

    // ==================== REMOTE PLAYER AVATARS ====================

    private RemotePlayerState EnsureRemote(int pid)
    {
        if (_remotes.TryGetValue(pid, out RemotePlayerState rp)) return rp;
        rp = new RemotePlayerState { playerId = pid, lastSeenTime = Time.unscaledTime };
        _remotes[pid] = rp;
        return rp;
    }

    private void UpdateRemoteStateFromMsg(int pid, NetMsg m)
    {
        RemotePlayerState rp = EnsureRemote(pid);
        rp.name = string.IsNullOrEmpty(m.name) ? $"Player {pid}" : m.name;
        rp.outfitId = string.IsNullOrEmpty(m.outfitId) ? "black_tactical" : m.outfitId;
        rp.weaponId = string.IsNullOrEmpty(m.weaponId) ? "iron_sword" : m.weaponId;
        rp.targetPos = new Vector2(m.x, m.y);
        if (rp.go == null)
        {
            rp.currentPos = rp.targetPos;
            CreateRemoteAvatar(rp);
        }
        rp.facing = m.facing;
        rp.moving = m.moving;
        rp.hp = m.hp;
        rp.maxHp = Mathf.Max(1, m.maxHp);
        rp.atk = m.atk;
        rp.alive = m.alive;
        rp.score = m.score;
        rp.deaths = m.deaths;
        rp.team = m.team;
        rp.lastSeenTime = Time.unscaledTime;
    }

    private void CreateRemoteAvatar(RemotePlayerState rp)
    {
        Transform parent = EnsureOnlineArenaClone().transform;
        if (parent == null) return;
        rp.go = new GameObject($"RemotePlayer_{rp.playerId}");
        rp.go.transform.SetParent(parent, false);
        rp.go.transform.localPosition = new Vector3(rp.currentPos.x, rp.currentPos.y, 0f);
        rp.go.transform.localScale = Vector3.one * 0.38f;
        rp.sr = rp.go.AddComponent<SpriteRenderer>();
        if (_animator != null)
        {
            Sprite s = _animator.GetOutfitPreviewSprite(rp.outfitId, PlayerSpriteAnimator25D.FacingDirection.SE, 0);
            if (s != null) rp.sr.sprite = s;
        }
        rp.loadedOutfitId = rp.outfitId;
    }

    private void UpdateRemoteVisuals()
    {
        foreach (var kv in _remotes)
        {
            RemotePlayerState rp = kv.Value;
            if (rp.go == null) continue;
            if (rp.hitFlash > 0f) rp.hitFlash -= Time.deltaTime;
            rp.currentPos = Vector2.Lerp(rp.currentPos, rp.targetPos, Mathf.Clamp01(Time.deltaTime * 14f));
            rp.go.transform.localPosition = new Vector3(rp.currentPos.x, rp.currentPos.y, 0f);
            rp.go.SetActive(rp.alive);
            if (rp.sr != null)
            {
                rp.sr.sortingOrder = -Mathf.RoundToInt(rp.currentPos.y * 100f);
                rp.sr.color = rp.hitFlash > 0f ? new Color(1f, 0.45f, 0.45f) : Color.white;
                if (_animator != null)
                {
                    if (rp.moving) rp.animTimer += Time.deltaTime * 9.0f;
                    int frame = rp.moving ? Mathf.FloorToInt(rp.animTimer) % 8 : 0;
                    Sprite s = _animator.GetOutfitPreviewSprite(rp.outfitId, (PlayerSpriteAnimator25D.FacingDirection)Mathf.Clamp(rp.facing, 0, 3), frame);
                    if (s != null) rp.sr.sprite = s;
                }
            }
        }
    }

    private void RemoveRemote(int pid)
    {
        if (_remotes.TryGetValue(pid, out RemotePlayerState rp))
        {
            if (rp.go != null) Destroy(rp.go);
            _remotes.Remove(pid);
        }
    }

    private void RemoveClient(int pid)
    {
        if (_clients.TryGetValue(pid, out ClientConn conn))
        {
            conn.alive = false;
            try { conn.tcp.Close(); } catch { }
            _clients.Remove(pid);
        }
        string leftName = _remotes.TryGetValue(pid, out var rp) ? rp.name : $"Player {pid}";
        RemoveRemote(pid);
        BroadcastFromHost(new NetMsg { t = "leave", pid = pid });
        if (_hud != null) _hud.ShowToast($"{leftName} đã rời phòng.", 2.4f);
    }

    private void ClearEntities()
    {
        foreach (var kv in _remotes)
            if (kv.Value.go != null) Destroy(kv.Value.go);
        _remotes.Clear();
        ClearEnemies();
        _floaters.Clear();
    }

    // ==================== TCP SOCKET LOOPS ====================

    private void HostAcceptLoop()
    {
        while (_netRunning && _listener != null)
        {
            try
            {
                TcpClient tcp = _listener.AcceptTcpClient();
                if (!_netRunning || _clients.Count >= MaxPlayers - 1)
                {
                    tcp.Close();
                    continue;
                }
                tcp.NoDelay = true;
                int pid = _nextClientId++;
                ClientConn conn = new ClientConn { playerId = pid, tcp = tcp, stream = tcp.GetStream(), alive = true };
                lock (_clients) _clients[pid] = conn;
                conn.readThread = new Thread(() => HostClientReadLoop(conn)) { IsBackground = true };
                conn.readThread.Start();
            }
            catch { if (_netRunning) Thread.Sleep(50); }
        }
    }

    private void HostClientReadLoop(ClientConn conn)
    {
        try
        {
            while (_netRunning && conn.alive)
            {
                NetMsg m = ReadPacket(conn.stream);
                if (m == null) break;
                _inbox.Enqueue(new IncomingPacket { fromClientId = conn.playerId, msg = m });
            }
        }
        catch { }
        finally
        {
            conn.alive = false;
            _inbox.Enqueue(new IncomingPacket { fromClientId = conn.playerId, msg = new NetMsg { t = "leave", pid = conn.playerId } });
        }
    }

    private void ClientReadLoop()
    {
        try
        {
            while (_netRunning && _clientStream != null)
            {
                NetMsg m = ReadPacket(_clientStream);
                if (m == null) break;
                _inbox.Enqueue(new IncomingPacket { fromClientId = 0, msg = m });
            }
        }
        catch { }
        finally
        {
            if (_netRunning) _netErrors.Enqueue("Mất kết nối với chủ phòng.");
        }
    }

    private void BroadcastFromHost(NetMsg msg, int excludePid = -1)
    {
        lock (_clients)
        {
            foreach (var kv in _clients)
            {
                if (kv.Key == excludePid || !kv.Value.alive) continue;
                SendRawSafe(kv.Value.stream, kv.Value.writeLock, msg);
            }
        }
    }

    private void SendFromClient(NetMsg msg)
    {
        if (!_netRunning || _clientStream == null) return;
        SendRawSafe(_clientStream, _clientWriteLock, msg);
    }

    private static void SendRawSafe(NetworkStream stream, object writeLock, NetMsg msg)
    {
        try { if (stream != null) SendRaw(stream, writeLock, msg); } catch { }
    }

    private static void SendRaw(NetworkStream stream, object writeLock, NetMsg msg)
    {
        byte[] payload = Encoding.UTF8.GetBytes(JsonUtility.ToJson(msg));
        if (payload.Length > MaxPacketBytes) return;
        byte[] lenBytes = BitConverter.GetBytes(payload.Length);
        lock (writeLock)
        {
            stream.Write(lenBytes, 0, 4);
            stream.Write(payload, 0, payload.Length);
            stream.Flush();
        }
    }

    private static NetMsg ReadPacket(NetworkStream stream)
    {
        byte[] lenBuf = ReadExact(stream, 4);
        if (lenBuf == null) return null;
        int len = BitConverter.ToInt32(lenBuf, 0);
        if (len <= 0 || len > MaxPacketBytes) return null;
        byte[] body = ReadExact(stream, len);
        if (body == null) return null;
        string json = Encoding.UTF8.GetString(body);
        return JsonUtility.FromJson<NetMsg>(json);
    }

    private static byte[] ReadExact(NetworkStream stream, int count)
    {
        byte[] buf = new byte[count];
        int offset = 0;
        while (offset < count)
        {
            int read = stream.Read(buf, offset, count - offset);
            if (read <= 0) return null;
            offset += read;
        }
        return buf;
    }

    private void ShutdownSockets()
    {
        _netRunning = false;
        try { _listener?.Stop(); } catch { }
        _listener = null;
        lock (_clients)
        {
            foreach (var kv in _clients)
            {
                kv.Value.alive = false;
                try { kv.Value.tcp.Close(); } catch { }
            }
            _clients.Clear();
        }
        try { _clientTcp?.Close(); } catch { }
        _clientTcp = null;
        _clientStream = null;
    }

    // ==================== VFX & IN-MATCH HUD ====================

    private Vector2 GetFacingVector()
    {
        if (_animator == null) return new Vector2(0.85f, -0.52f).normalized;
        switch (_animator.CurrentFacing)
        {
            case PlayerSpriteAnimator25D.FacingDirection.SW: return new Vector2(-0.85f, -0.52f).normalized;
            case PlayerSpriteAnimator25D.FacingDirection.NE: return new Vector2(0.85f, 0.52f).normalized;
            case PlayerSpriteAnimator25D.FacingDirection.NW: return new Vector2(-0.85f, 0.52f).normalized;
            default: return new Vector2(0.85f, -0.52f).normalized;
        }
    }

    private static int VectorToFacingIndex(Vector2 d)
    {
        if (d.y >= 0f) return d.x >= 0f ? 2 : 3;
        return d.x >= 0f ? 0 : 1;
    }

    private Vector3 GetEnemyWorldPos(OnlineEnemy e) => e.go != null ? e.go.transform.position : Vector3.zero;
    private Vector3 GetRemoteWorldPos(RemotePlayerState r) => r.go != null ? r.go.transform.position : Vector3.zero;

    private void SpawnFloater(Vector3 worldPos, string text, Color col)
    {
        _floaters.Add(new FloatingDmg { worldPos = worldPos, text = text, color = col, age = 0f, life = 0.85f });
    }

    private void UpdateFloaters()
    {
        for (int i = _floaters.Count - 1; i >= 0; i--)
        {
            _floaters[i].age += Time.deltaTime;
            _floaters[i].worldPos += Vector3.up * (Time.deltaTime * 0.9f);
            if (_floaters[i].age >= _floaters[i].life) _floaters.RemoveAt(i);
        }
    }

    private void OnGUI()
    {
        if (Phase == MatchPhase.Disconnected || GameTitleMenu25D.IsOverlayOpen) return;
        InitStyles();
        Matrix4x4 prev = ResponsiveGUI25D.Begin(out float vw, out float vh);
        _lastGuiScale = ResponsiveGUI25D.LastScale;
        Rect safe = ResponsiveGUI25D.GetSafeRect(vw, vh);

        DrawWorldBars(vw, vh);
        if (Phase == MatchPhase.Lobby)
            DrawLobbyPanel(safe);
        else
            DrawCompactOnlineHud(safe);
        if (_scoreboardOpen) DrawScoreboard(vw, vh, safe);
        if (_loadoutModalOpen) OnlineMenuUI25D.DrawInMatchLoadoutModal(vw, vh, this, () =>
        {
            _loadoutModalOpen = false;
            if (_hud != null) _hud.SetExternalPanelOpen(false);
        });

        if (Phase == MatchPhase.Playing)
        {
            if (_roundEnded && !string.IsNullOrEmpty(RoundWinnerBanner))
            {
                Rect banner = new Rect(safe.center.x - 220f, safe.y + 84f, 440f, 52f);
                DrawBox(banner, _texBg, _texGold, 2f);
                GUIStyle winSt = new GUIStyle(_hudTitleStyle) { fontSize = 14, alignment = TextAnchor.MiddleCenter };
                GUI.Label(banner, RoundWinnerBanner, winSt);
            }
            else if (IsEliminated)
            {
                Rect banner = new Rect(safe.center.x - 190f, safe.y + 84f, 380f, 46f);
                DrawBox(banner, _texBg, _texRed, 2f);
                GUIStyle elSt = new GUIStyle(_hudTitleStyle) { alignment = TextAnchor.MiddleCenter };
                GUI.Label(banner, "BẠN ĐÃ BỊ LOẠI — Chờ ván mới...", elSt);
            }
            else if (_localRespawnTimer > 0f)
            {
                Rect banner = new Rect(safe.center.x - 180f, safe.y + 84f, 360f, 48f);
                DrawBox(banner, _texBg, _texRed, 2f);
                GUI.Label(banner, $"ĐANG HỒI SINH...  {_localRespawnTimer:F1}s", _hudTitleStyle);
            }
        }

        ResponsiveGUI25D.End(prev);
    }

    private void DrawLobbyPanel(Rect safe)
    {
        bool isHost = Role == SessionRole.Host;
        bool isTvT = Mode == OnlineMode.PvP && SubMode == PvpSubMode.TeamVsTeam;
        int playerRows = Mathf.Clamp(ConnectedPlayerCount, 1, 8);
        float w = 290f;
        float h = 166f + playerRows * 20f + (isTvT ? 26f : 0f) + (isHost ? 66f : 26f);
        Rect card = new Rect(safe.xMax - w - 14f, safe.y + 56f, w, Mathf.Min(h, safe.height - 72f));
        _onlineHudRect = card;
        DrawBox(card, _texPanel, _texGold, 2f);

        float x = card.x + 10f, cw = w - 20f, y = card.y + 8f;
        string modeDesc = Mode == OnlineMode.CoOp ? $"CO-OP ({GameSaveSystem25D.GetDifficultyLabel(Difficulty)})" : $"PVP • {GetPvpSubModeLabel(SubMode).ToUpperInvariant()}";
        GUI.Label(new Rect(x, y, cw, 20f), $"✦ PHÒNG CHỜ — {RoomName}", _hudTitleStyle); y += 20f;
        GUI.Label(new Rect(x, y, cw, 16f), $"{modeDesc}  •  Đấu trường Online", _hudSmallStyle); y += 17f;
        GUI.Label(new Rect(x, y, cw - 66f, 18f), $"IP: {LocalEndpointInfo}  •  {ConnectedPlayerCount}/{MaxPlayers}", _hudBodyStyle);
        if (GUI.Button(new Rect(card.xMax - 70f, y, 60f, 18f), "Copy IP", _btnStyle))
        {
            GUIUtility.systemCopyBuffer = LocalEndpointInfo;
            if (_hud != null) _hud.ShowToast($"Đã sao chép {LocalEndpointInfo}!", 2.0f);
        }
        y += 24f;

        GUI.Label(new Rect(x, y, cw, 16f), "NGƯỜI CHƠI TRONG PHÒNG:", _hudSmallStyle); y += 18f;
        string selfTag = LocalPlayerId == 1 ? "[HOST] " : "";
        string selfTeam = isTvT ? $"[{GetTeamLabel(LocalTeam)}] " : "";
        GUI.Label(new Rect(x, y, cw, 18f), $"• {selfTag}{selfTeam}{GameSaveSystem25D.PlayerName} ({GetWeaponOption(SelectedWeaponId).displayName})", _hudBodyStyle); y += 20f;
        foreach (var kv in _remotes)
        {
            RemotePlayerState rp = kv.Value;
            string rTag = rp.playerId == 1 ? "[HOST] " : "";
            string rTeam = isTvT ? $"[{GetTeamLabel(rp.team)}] " : "";
            GUI.Label(new Rect(x, y, cw, 18f), $"• {rTag}{rTeam}{rp.name} ({GetWeaponOption(rp.weaponId).displayName})", _hudBodyStyle); y += 20f;
        }
        y += 6f;

        float halfW = (cw - 6f) * 0.5f;
        if (GUI.Button(new Rect(x, y, halfW, 22f), "Đồ & Skill [L]", _btnStyle))
        {
            _loadoutModalOpen = !_loadoutModalOpen;
            if (_hud != null) _hud.SetExternalPanelOpen(_loadoutModalOpen);
        }
        if (GUI.Button(new Rect(x + halfW + 6f, y, halfW, 22f), "Rời phòng", _btnStyle))
        {
            LeaveRoom(returnToTitle: true);
            return;
        }
        y += 26f;

        if (isTvT)
        {
            if (GUI.Button(new Rect(x, y, cw, 22f), $"Đổi đội (Đang ở Đội {GetTeamLabel(LocalTeam)})", _btnStyle))
                SwapLocalTeam();
            y += 26f;
        }

        if (isHost)
        {
            float qGap = 4f;
            float qW = (cw - qGap * 3f) / 4f;
            if (GUI.Button(new Rect(x, y, qW, 22f), "Co-op", _btnStyle)) SwitchModeByHost(OnlineMode.CoOp, SubMode);
            if (GUI.Button(new Rect(x + (qW + qGap), y, qW, 22f), "1v1", _btnStyle)) SwitchModeByHost(OnlineMode.PvP, PvpSubMode.Duel1v1);
            if (GUI.Button(new Rect(x + (qW + qGap) * 2f, y, qW, 22f), "TvT", _btnStyle)) SwitchModeByHost(OnlineMode.PvP, PvpSubMode.TeamVsTeam);
            if (GUI.Button(new Rect(x + (qW + qGap) * 3f, y, qW, 22f), "BR", _btnStyle)) SwitchModeByHost(OnlineMode.PvP, PvpSubMode.BattleRoyale);
            y += 28f;

            DrawBox(new Rect(x, y, cw, 32f), _texBtnGreen, _texGold, 1.5f);
            GUIStyle startLbl = new GUIStyle(_hudTitleStyle) { fontSize = 12, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            if (GUI.Button(new Rect(x, y, cw, 32f), "✦ BẮT ĐẦU TRÒ CHƠI", startLbl))
            {
                StartMatchByHost();
                return;
            }
        }
        else
        {
            GUI.Label(new Rect(x, y + 2f, cw, 22f), "⏳ Chờ chủ phòng bắt đầu trò chơi...", _hudTitleStyle);
        }
    }

    private void DrawWorldBars(float vw, float vh)
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        float sx = Screen.width > 0 ? vw / Screen.width : 1f;
        float sy = Screen.height > 0 ? vh / Screen.height : 1f;

        // Remote player HP & Name
        foreach (var kv in _remotes)
        {
            RemotePlayerState r = kv.Value;
            if (!r.alive || r.go == null) continue;
            Vector3 sp = cam.WorldToScreenPoint(r.go.transform.position + Vector3.up * 0.85f);
            if (sp.z <= 0f) continue;
            float x = sp.x * sx, y = (Screen.height - sp.y) * sy;
            float bw = 72f;
            string tag = (Mode == OnlineMode.PvP && SubMode == PvpSubMode.TeamVsTeam)
                ? $"[{GetTeamLabel(r.team)}] {r.name}"
                : r.name;
            GUI.Label(new Rect(x - 75f, y - 22f, 150f, 16f), tag, _nameBarStyle);
            GUI.DrawTexture(new Rect(x - bw * 0.5f, y - 5f, bw, 6f), _texHpBg);
            Texture2D barFill = Mode == OnlineMode.CoOp
                ? _texHpFill
                : (SubMode == PvpSubMode.TeamVsTeam
                    ? (r.team == TeamBlue ? _texBlue : _texRed)
                    : _texRed);
            GUI.DrawTexture(new Rect(x - bw * 0.5f, y - 5f, bw * Mathf.Clamp01(r.hp / (float)Mathf.Max(1, r.maxHp)), 6f), barFill);
        }

        // Co-op enemy HP bars
        foreach (var kv in _enemies)
        {
            OnlineEnemy e = kv.Value;
            if (e.hp <= 0 || e.go == null) continue;
            float hOff = e.isBoss ? 1.45f : 0.78f;
            Vector3 sp = cam.WorldToScreenPoint(e.go.transform.position + Vector3.up * hOff);
            if (sp.z <= 0f) continue;
            float x = sp.x * sx, y = (Screen.height - sp.y) * sy;
            float bw = e.isBoss ? 116f : 56f;
            if (e.isBoss) GUI.Label(new Rect(x - 95f, y - 22f, 190f, 16f), e.displayName, _nameBarStyle);
            GUI.DrawTexture(new Rect(x - bw * 0.5f, y - 5f, bw, e.isBoss ? 8f : 5f), _texHpBg);
            GUI.DrawTexture(new Rect(x - bw * 0.5f, y - 5f, bw * Mathf.Clamp01(e.hp / (float)Mathf.Max(1, e.maxHp)), e.isBoss ? 8f : 5f),
                e.isBoss ? _texHpBoss : _texRed);
        }

        // Floating damage numbers
        for (int i = 0; i < _floaters.Count; i++)
        {
            FloatingDmg f = _floaters[i];
            Vector3 sp = cam.WorldToScreenPoint(f.worldPos);
            if (sp.z <= 0f) continue;
            float x = sp.x * sx, y = (Screen.height - sp.y) * sy;
            Color old = _dmgStyle.normal.textColor;
            float alpha = Mathf.Clamp01(1f - f.age / f.life);
            _dmgStyle.normal.textColor = new Color(f.color.r, f.color.g, f.color.b, alpha);
            GUI.Label(new Rect(x - 50f, y - 10f, 100f, 20f), f.text, _dmgStyle);
            _dmgStyle.normal.textColor = old;
        }
    }

    private void DrawCompactOnlineHud(Rect safe)
    {
        float w = 248f;
        bool isHost = Role == SessionRole.Host;
        bool isTvT = Mode == OnlineMode.PvP && SubMode == PvpSubMode.TeamVsTeam;
        float h = isHost ? (isTvT ? 202f : 176f) : (isTvT ? 140f : 114f);
        Rect card = new Rect(safe.xMax - w - 14f, safe.y + 56f, w, h);
        _onlineHudRect = card;
        DrawBox(card, _texPanel, Mode == OnlineMode.PvP ? _texRed : _texCyan, 1.5f);

        string roleTxt = isHost ? "HOST" : "CLIENT";
        string modeTxt = Mode == OnlineMode.CoOp
            ? $"CO-OP • ĐỢT {CurrentWave}"
            : $"PVP • {GetPvpSubModeLabel(SubMode).ToUpperInvariant()}";
        GUI.Label(new Rect(card.x + 8f, card.y + 6f, w - 16f, 18f), $"✦ {modeTxt} ({roleTxt})", _hudTitleStyle);
        GUI.Label(new Rect(card.x + 8f, card.y + 24f, w - 16f, 16f), $"{LocalEndpointInfo}  •  {ConnectedPlayerCount}/{MaxPlayers} người", _hudSmallStyle);

        string line3;
        if (Mode == OnlineMode.CoOp)
            line3 = $"Điểm: {LocalScore}  •  Gục: {LocalDeaths}  •  Quái: {_enemies.Count}";
        else if (SubMode == PvpSubMode.TeamVsTeam)
            line3 = $"Đỏ {RedTeamScore} – {BlueTeamScore} Xanh  •  Đội: {GetTeamLabel(LocalTeam)}";
        else if (SubMode == PvpSubMode.BattleRoyale)
        {
            int aliveCnt = (!IsEliminated && _localRespawnTimer <= 0f) ? 1 : 0;
            foreach (var kv in _remotes) if (kv.Value.alive) aliveCnt++;
            line3 = $"Còn sống: {aliveCnt}  •  Vòng bo: {_brZoneRadius:F1}m";
        }
        else
            line3 = $"Hiệp {RoundNumber}  •  Thắng: {LocalScore}/{DuelRoundsToWin}  •  Gục: {LocalDeaths}";
        GUI.Label(new Rect(card.x + 8f, card.y + 42f, w - 16f, 16f), line3, _hudBodyStyle);

        float by = card.y + 64f;
        float halfW = (w - 22f) * 0.5f;
        if (GUI.Button(new Rect(card.x + 8f, by, halfW, 22f), "Đồ & Skill [L]", _btnStyle))
        {
            _loadoutModalOpen = !_loadoutModalOpen;
            if (_hud != null) _hud.SetExternalPanelOpen(_loadoutModalOpen);
        }
        if (GUI.Button(new Rect(card.x + 14f + halfW, by, halfW, 22f), "Rời phòng", _btnStyle))
        {
            LeaveRoom(returnToTitle: true);
            return;
        }
        by += 26f;

        if (isTvT)
        {
            if (GUI.Button(new Rect(card.x + 8f, by, w - 16f, 22f), $"Đổi đội (Đang ở Đội {GetTeamLabel(LocalTeam)})", _btnStyle))
                SwapLocalTeam();
            by += 26f;
        }

        if (isHost)
        {
            if (Mode == OnlineMode.CoOp)
            {
                float tGap = 4f;
                float tW = (w - 16f - tGap * 2f) / 3f;
                if (GUI.Button(new Rect(card.x + 8f, by, tW, 22f), "+ Đợt", _btnStyle)) TriggerWaveByHost();
                if (GUI.Button(new Rect(card.x + 8f + (tW + tGap), by, tW, 22f), "Gọi Boss", _btnStyle)) TriggerBossByHost();
                if (GUI.Button(new Rect(card.x + 8f + (tW + tGap) * 2f, by, tW, 22f), "Phòng chờ", _btnStyle)) ReturnToLobbyByHost();
            }
            else
            {
                if (GUI.Button(new Rect(card.x + 8f, by, halfW, 22f), "Ván mới", _btnStyle)) RestartRoundByHost(resetMatchScores: _roundEnded);
                if (GUI.Button(new Rect(card.x + 14f + halfW, by, halfW, 22f), "Phòng chờ", _btnStyle)) ReturnToLobbyByHost();
            }
            by += 26f;

            // Quick switch between Co-op, 1v1, Team v Team, and Battle Royale
            float qGap = 4f;
            float qW = (w - 16f - qGap * 3f) / 4f;
            if (GUI.Button(new Rect(card.x + 8f, by, qW, 22f), "Co-op", _btnStyle)) SwitchModeByHost(OnlineMode.CoOp, SubMode);
            if (GUI.Button(new Rect(card.x + 8f + (qW + qGap), by, qW, 22f), "1v1", _btnStyle)) SwitchModeByHost(OnlineMode.PvP, PvpSubMode.Duel1v1);
            if (GUI.Button(new Rect(card.x + 8f + (qW + qGap) * 2f, by, qW, 22f), "TvT", _btnStyle)) SwitchModeByHost(OnlineMode.PvP, PvpSubMode.TeamVsTeam);
            if (GUI.Button(new Rect(card.x + 8f + (qW + qGap) * 3f, by, qW, 22f), "BR", _btnStyle)) SwitchModeByHost(OnlineMode.PvP, PvpSubMode.BattleRoyale);
        }
        else
        {
            GUI.Label(new Rect(card.x + 8f, by, w - 16f, 18f), "[Tab] Bảng điểm  •  [1-4] Skill", _hudSmallStyle);
        }
    }

    private void DrawScoreboard(float vw, float vh, Rect safe)
    {
        float w = Mathf.Min(500f, safe.width - 40f);
        float h = Mathf.Min(340f, 98f + ConnectedPlayerCount * 28f);
        Rect r = new Rect(safe.center.x - w * 0.5f, safe.center.y - h * 0.5f, w, h);
        DrawBox(r, _texPanel, _texGold, 2f);
        string subTitle = Mode == OnlineMode.CoOp ? "Co-op" : $"PvP • {GetPvpSubModeLabel(SubMode)}";
        GUI.Label(new Rect(r.x + 14f, r.y + 10f, w - 28f, 24f), $"BẢNG ĐIỂM — {RoomName} ({subTitle})", _hudTitleStyle);
        float y = r.y + 44f;
        string selfTag = Mode == OnlineMode.PvP && SubMode == PvpSubMode.TeamVsTeam
            ? $"[{GetTeamLabel(LocalTeam)}] "
            : (Mode == OnlineMode.PvP && SubMode == PvpSubMode.BattleRoyale ? (IsEliminated ? "[Loại] " : "[Sống] ") : "");
        GUI.Label(new Rect(r.x + 14f, y, w - 28f, 20f), $"{selfTag}{GameSaveSystem25D.PlayerName} (Bạn)  •  {GetWeaponOption(SelectedWeaponId).displayName}  •  Điểm: {LocalScore}  •  Gục: {LocalDeaths}", _hudBodyStyle);
        y += 26f;
        foreach (var kv in _remotes)
        {
            RemotePlayerState rp = kv.Value;
            string rTag = Mode == OnlineMode.PvP && SubMode == PvpSubMode.TeamVsTeam
                ? $"[{GetTeamLabel(rp.team)}] "
                : (Mode == OnlineMode.PvP && SubMode == PvpSubMode.BattleRoyale ? (!rp.alive ? "[Loại] " : "[Sống] ") : "");
            GUI.Label(new Rect(r.x + 14f, y, w - 28f, 20f), $"{rTag}{rp.name}  •  {GetWeaponOption(rp.weaponId).displayName}  •  Điểm: {rp.score}  •  Gục: {rp.deaths}", _hudBodyStyle);
            y += 26f;
        }
    }

    private void InitStyles()
    {
        if (_hudTitleStyle != null) return;
        _hudTitleStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, normal = { textColor = new Color(1f, 0.88f, 0.45f) } };
        _hudBodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, alignment = TextAnchor.MiddleLeft, normal = { textColor = Color.white } };
        _hudSmallStyle = new GUIStyle(GUI.skin.label) { fontSize = 10, alignment = TextAnchor.MiddleLeft, normal = { textColor = new Color(0.75f, 0.85f, 0.96f) } };
        _btnStyle = new GUIStyle(GUI.skin.button) { fontSize = 10, fontStyle = FontStyle.Bold, normal = { textColor = Color.white, background = _texBtn } };
        _dmgStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        _nameBarStyle = new GUIStyle(GUI.skin.label) { fontSize = 10, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
    }

    private void BuildTextures()
    {
        _texBg = MakeTex(new Color(0.05f, 0.06f, 0.11f, 0.92f));
        _texPanel = MakeTex(new Color(0.06f, 0.08f, 0.14f, 0.88f));
        _texGold = MakeTex(new Color(0.88f, 0.72f, 0.34f, 0.95f));
        _texCyan = MakeTex(new Color(0.32f, 0.82f, 0.96f, 0.95f));
        _texRed = MakeTex(new Color(0.92f, 0.30f, 0.30f, 0.95f));
        _texBlue = MakeTex(new Color(0.28f, 0.62f, 0.98f, 0.95f));
        _texHpBg = MakeTex(new Color(0.12f, 0.10f, 0.14f, 0.92f));
        _texHpFill = MakeTex(new Color(0.32f, 0.88f, 0.46f, 1f));
        _texHpBoss = MakeTex(new Color(0.98f, 0.56f, 0.18f, 1f));
        _texBtn = MakeTex(new Color(0.18f, 0.24f, 0.36f, 0.96f));
        _texBtnGreen = MakeTex(new Color(0.16f, 0.50f, 0.34f, 0.98f));
    }

    private static void DrawBox(Rect r, Texture2D bg, Texture2D border, float t)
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

    private static void DestroyTex(Texture2D t) { if (t != null) Destroy(t); }
}
