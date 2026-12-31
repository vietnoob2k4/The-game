using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Full 24-hour dynamic Day/Night cycle for both the Real World and Fantasia:
/// - Smooth 5-phase color & darkness curve (Dawn, Day, Sunset, Dusk, Night).
/// - Automatically discovers lampposts, lanterns, braziers, traffic lights, fountains,
///   teleport pillars, village houses, city townhouses, and real-world apartment/shop
///   facades inside the active zone (including lazy-generated maps!) and illuminates
///   them with warm biome-tuned halos and window lights at dusk/night.
/// - Shows a compact clickable clock pill below the top-right Menu button so players
///   can see the time and jump between Morning / Noon / Sunset / Night in one click.
/// - Draws behind WeatherRain25D (GUI.depth = 52 tint, 51 glows) so rain catches the
///   glow while all HUD panels, modals, and text remain 100% bright and readable.
/// </summary>
[DisallowMultipleComponent]
public class DayNightSystem25D : MonoBehaviour
{
    public static DayNightSystem25D Instance { get; private set; }

    private enum ZoneLightMode
    {
        OutdoorFull,
        TwilightRealm, // Caves, Demon Realm, Skeleton Realm: subtle shift + permanent ambient glow
        IndoorCozy,    // Homes, shops, offices, castles: light warm evening tint only
        ClubManaged    // Nightclub: managed by NightclubLights25D
    }

    private enum EmitterKind
    {
        Lamp,
        Lantern,
        Brazier,
        Building,
        Facade,
        TrafficLight,
        Cafe,
        Fountain,
        TeleportPillar
    }

    private struct LightEmitter
    {
        public Transform target;
        public SpriteRenderer renderer;
        public Vector3 worldOffset;
        public float radiusWorld;
        public Color color;
        public float baseIntensity;
        public float flickerSpeed;
        public float phase;
        public EmitterKind kind;
    }

    private struct Firefly
    {
        public float x, y, vx, vy, phase, size;
    }

    [Header("References")]
    [SerializeField] private ZoneTransitionManager25D zoneManager;
    [SerializeField] private GameHUD25D hud;

    [Header("Cycle Settings")]
    [SerializeField, Range(0f, 24f)] private float timeOfDay = 9.5f; // Starts at bright 09:30 morning
    [SerializeField, Min(60f)] private float dayDurationSeconds = 720f; // 12 real minutes = 1 full day
    [SerializeField] private bool paused;
    [SerializeField, Range(0f, 0.72f)] private float maxNightAlpha = 0.48f;
    [SerializeField] private bool showClockPill = true;

    private static readonly float[] PresetHours = { 8.0f, 12.5f, 17.75f, 22.5f };

    private readonly List<LightEmitter> _emitters = new List<LightEmitter>(256);
    private readonly List<int> _visibleIndices = new List<int>(128);
    private readonly List<Transform> _connectedLightRoots = new List<Transform>(8);
    private bool _scannedConnectedCity;
    private Firefly[] _fireflies;

    private Transform _scannedZoneRoot;
    private ZoneTransitionManager25D.ActiveZone _lastZone;
    private bool _hasScannedZone;
    private float _rescanTimer;
    private int _lastDescendantCount;

    private Texture2D _pixelTex;
    private Texture2D _glowSoftTex;
    private Texture2D _glowCoreTex;
    private Texture2D _pillBg;
    private Texture2D _pillHoverBg;
    private Texture2D _borderSlate;
    private Texture2D _borderGold;
    private Texture2D _borderSunset;
    private Texture2D _borderNight;
    private GUIStyle _clockStyle;
    private GUIStyle _dotStyle;

    private Rect _clockRect;
    private float _lastGuiScale = 1f;

    public float TimeOfDay => timeOfDay;
    public bool IsPaused => paused;
    public float NightFactor => ComputeNightAlpha(timeOfDay) / Mathf.Max(0.01f, maxNightAlpha);
    public float LightGlowFactor => ComputeLightGlowFactor(timeOfDay);

    public string FormattedTime
    {
        get
        {
            int totalMinutes = Mathf.FloorToInt(Mathf.Repeat(timeOfDay, 24f) * 60f);
            int hh = (totalMinutes / 60) % 24;
            int mm = totalMinutes % 60;
            return $"{hh:00}:{mm:00}";
        }
    }

    public string PhaseLabel
    {
        get
        {
            float t = Mathf.Repeat(timeOfDay, 24f);
            if (t >= 4.5f && t < 6.5f) return "Bình minh";
            if (t >= 6.5f && t < 11.0f) return "Sáng";
            if (t >= 11.0f && t < 14.0f) return "Trưa";
            if (t >= 14.0f && t < 16.75f) return "Chiều";
            if (t >= 16.75f && t < 18.75f) return "Hoàng hôn";
            if (t >= 18.75f && t < 20.5f) return "Tối";
            return "Đêm";
        }
    }

    public static bool IsScreenPointOverClock(Vector2 screenPos)
    {
        if (Instance == null || !Instance.showClockPill || Instance._lastGuiScale <= 0.001f) return false;
        if (GameTitleMenu25D.IsOverlayOpen) return false;
        if (Instance.hud != null && (Instance.hud.IsAnyPanelOpen || Instance.hud.IsHiddenForTitle)) return false;
        Vector2 vp = new Vector2(screenPos.x / Instance._lastGuiScale, (Screen.height - screenPos.y) / Instance._lastGuiScale);
        return Instance._clockRect.Contains(vp);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureOnLoad()
    {
        if (Instance != null) return;
        GameObject sys = GameObject.Find("GameSystemRoot");
        if (sys != null)
        {
            if (sys.GetComponent<DayNightSystem25D>() == null)
                sys.AddComponent<DayNightSystem25D>();
            return;
        }
        GameObject go = new GameObject("DayNightSystem25D");
        DontDestroyOnLoad(go);
        go.AddComponent<DayNightSystem25D>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (zoneManager == null) zoneManager = FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        if (hud == null) hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);

        _pixelTex = MakeSolid(Color.white);
        _glowSoftTex = MakeRadialGlow(128, falloffPower: 2.2f);
        _glowCoreTex = MakeRadialGlow(64, falloffPower: 3.6f);
        _pillBg = MakeSolid(new Color(0.08f, 0.10f, 0.15f, 0.90f));
        _pillHoverBg = MakeSolid(new Color(0.14f, 0.18f, 0.26f, 0.96f));
        _borderSlate = MakeSolid(new Color(0.32f, 0.38f, 0.48f, 1f));
        _borderGold = MakeSolid(new Color(0.95f, 0.80f, 0.40f, 1f));
        _borderSunset = MakeSolid(new Color(0.98f, 0.56f, 0.28f, 1f));
        _borderNight = MakeSolid(new Color(0.46f, 0.68f, 0.98f, 1f));

        InitFireflies();
    }

    private void OnEnable()
    {
        if (zoneManager == null) zoneManager = FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        if (zoneManager != null) zoneManager.OnZoneEntered += HandleZoneEntered;
    }

    private void OnDisable()
    {
        if (zoneManager != null) zoneManager.OnZoneEntered -= HandleZoneEntered;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        DestroyTex(_pixelTex);
        DestroyTex(_glowSoftTex);
        DestroyTex(_glowCoreTex);
        DestroyTex(_pillBg);
        DestroyTex(_pillHoverBg);
        DestroyTex(_borderSlate);
        DestroyTex(_borderGold);
        DestroyTex(_borderSunset);
        DestroyTex(_borderNight);
    }

    public void SetTime(float hour)
    {
        timeOfDay = Mathf.Repeat(hour, 24f);
    }

    public void SetPaused(bool shouldPause) => paused = shouldPause;

    public void CycleTimePreset()
    {
        float next = PresetHours[0];
        for (int i = 0; i < PresetHours.Length; i++)
        {
            if (timeOfDay < PresetHours[i] - 0.15f)
            {
                next = PresetHours[i];
                break;
            }
        }
        SetTime(next);
        if (hud != null)
        {
            hud.ShowToast($"Thời gian: {PhaseLabel} ({FormattedTime})", 2.0f);
        }
    }

    private void HandleZoneEntered(ZoneTransitionManager25D.ActiveZone zone)
    {
        bool stayInConnectedCity = _scannedConnectedCity &&
                                   ModernCityWorld25D.IsConnectedCityZone(zone) &&
                                   ModernCityWorld25D.Instance != null &&
                                   ModernCityWorld25D.Instance.IsStitched;
        _lastZone = zone;
        if (!stayInConnectedCity)
        {
            _hasScannedZone = false;
            _rescanTimer = 0.2f;
        }
    }

    private void InitFireflies()
    {
        _fireflies = new Firefly[18];
        for (int i = 0; i < _fireflies.Length; i++)
        {
            _fireflies[i] = new Firefly
            {
                x = Random.value,
                y = Random.Range(0.18f, 0.90f),
                vx = Random.Range(-0.018f, 0.018f),
                vy = Random.Range(-0.012f, 0.012f),
                phase = Random.value * Mathf.PI * 2f,
                size = Random.Range(6f, 12f)
            };
        }
    }

    private void Update()
    {
        if (zoneManager == null)
        {
            zoneManager = FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
            if (zoneManager != null) zoneManager.OnZoneEntered += HandleZoneEntered;
        }
        if (hud == null) hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);

        // Advance clock smoothly (paused on Title screen or if manually paused)
        if (!paused && !GameTitleMenu25D.IsOverlayOpen && dayDurationSeconds > 1f)
        {
            timeOfDay = Mathf.Repeat(timeOfDay + (24f / dayDurationSeconds) * Time.deltaTime, 24f);
        }

        // Update drifting fireflies at night outdoors
        float night = NightFactor;
        if (night > 0.20f && _fireflies != null)
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < _fireflies.Length; i++)
            {
                _fireflies[i].x += _fireflies[i].vx * dt;
                _fireflies[i].y += (_fireflies[i].vy + Mathf.Sin(Time.time * 1.6f + _fireflies[i].phase) * 0.008f) * dt;
                if (_fireflies[i].x < -0.04f) _fireflies[i].x = 1.04f;
                if (_fireflies[i].x > 1.04f) _fireflies[i].x = -0.04f;
                if (_fireflies[i].y < 0.10f) _fireflies[i].y = 0.92f;
                if (_fireflies[i].y > 0.94f) _fireflies[i].y = 0.14f;
            }
        }

        // Keep light emitters synced to the currently active zone (also detects lazy-generated maps!)
        if (zoneManager != null)
        {
            ZoneTransitionManager25D.ActiveZone curZone = zoneManager.CurrentZone;
            if (curZone != _lastZone)
            {
                bool stayInConnectedCity = _scannedConnectedCity &&
                                           ModernCityWorld25D.IsConnectedCityZone(curZone) &&
                                           ModernCityWorld25D.Instance != null &&
                                           ModernCityWorld25D.Instance.IsStitched;
                _lastZone = curZone;
                if (!stayInConnectedCity)
                {
                    _hasScannedZone = false;
                    _rescanTimer = 0.05f;
                }
            }
        }

        _rescanTimer -= Time.deltaTime;
        if (!_hasScannedZone || _rescanTimer <= 0f)
        {
            bool useConnectedCity = ModernCityWorld25D.IsConnectedCityZone(_lastZone) &&
                                    ModernCityWorld25D.Instance != null &&
                                    ModernCityWorld25D.Instance.IsStitched;
            if (useConnectedCity)
            {
                ModernCityWorld25D.GetConnectedRoots(_connectedLightRoots);
                int totalDesc = 0;
                for (int i = 0; i < _connectedLightRoots.Count; i++)
                    totalDesc += CountDirectGroupChildren(_connectedLightRoots[i]);
                if (!_hasScannedZone || !_scannedConnectedCity || totalDesc != _lastDescendantCount)
                {
                    ScanConnectedCityLights(_connectedLightRoots, _lastZone);
                    _scannedZoneRoot = _connectedLightRoots.Count > 0 ? _connectedLightRoots[0] : null;
                    _scannedConnectedCity = true;
                    _lastDescendantCount = totalDesc;
                    _hasScannedZone = true;
                }
            }
            else
            {
                Transform activeRoot = FindActiveZoneRoot();
                if (activeRoot != null)
                {
                    int descCount = CountDirectGroupChildren(activeRoot);
                    if (!_hasScannedZone || _scannedConnectedCity || activeRoot != _scannedZoneRoot || descCount != _lastDescendantCount)
                    {
                        ScanZoneLights(activeRoot, _lastZone);
                        _scannedZoneRoot = activeRoot;
                        _scannedConnectedCity = false;
                        _lastDescendantCount = descCount;
                        _hasScannedZone = true;
                    }
                }
            }
            _rescanTimer = 1.25f;
        }
    }

    private Transform FindActiveZoneRoot()
    {
        if (zoneManager == null) return null;
        string rootName = GetRootNameForZone(zoneManager.CurrentZone);
        if (string.IsNullOrEmpty(rootName)) return null;
        GameObject go = GameObject.Find(rootName);
        return go != null ? go.transform : null;
    }

    private static string GetRootNameForZone(ZoneTransitionManager25D.ActiveZone zone)
    {
        switch (zone)
        {
            case ZoneTransitionManager25D.ActiveZone.MainHouse: return "HouseRoot";
            case ZoneTransitionManager25D.ActiveZone.Hallway: return "HallwayRoot";
            case ZoneTransitionManager25D.ActiveZone.Rooftop: return "RooftopRoot";
            case ZoneTransitionManager25D.ActiveZone.Street: return "StreetRoot";
            case ZoneTransitionManager25D.ActiveZone.Neighborhood: return "NeighborhoodRoot";
            case ZoneTransitionManager25D.ActiveZone.GroceryStore: return "GroceryStoreRoot";
            case ZoneTransitionManager25D.ActiveZone.GymStreet: return "GymStreetRoot";
            case ZoneTransitionManager25D.ActiveZone.GymInterior: return "GymInteriorRoot";
            case ZoneTransitionManager25D.ActiveZone.HospitalInterior: return "HospitalInteriorRoot";
            case ZoneTransitionManager25D.ActiveZone.HospitalFloor2: return "HospitalFloor2Root";
            case ZoneTransitionManager25D.ActiveZone.BikeShopInterior: return "BikeShopInteriorRoot";
            case ZoneTransitionManager25D.ActiveZone.Park: return "ParkRoot";
            case ZoneTransitionManager25D.ActiveZone.EastStreet: return "EastStreetRoot";
            case ZoneTransitionManager25D.ActiveZone.CompanyOffice: return "CompanyOfficeRoot";
            case ZoneTransitionManager25D.ActiveZone.NightclubInterior: return "NightclubInteriorRoot";
            case ZoneTransitionManager25D.ActiveZone.FantasiaForest: return "FantasiaForestRoot";
            case ZoneTransitionManager25D.ActiveZone.FantasiaHouse: return "FantasiaHouseRoot";
            case ZoneTransitionManager25D.ActiveZone.GoldShop: return "GoldShopRoot";
            case ZoneTransitionManager25D.ActiveZone.FantasiaCave: return "FantasiaCaveRoot";
            case ZoneTransitionManager25D.ActiveZone.FantasiaCaveFloor2: return "FantasiaCaveFloor2Root";
            case ZoneTransitionManager25D.ActiveZone.FantasiaCity: return "FantasiaCityRoot";
            case ZoneTransitionManager25D.ActiveZone.FantasiaCastle: return "FantasiaCastleRoot";
            case ZoneTransitionManager25D.ActiveZone.FantasiaArena: return "FantasiaArenaRoot";
            case ZoneTransitionManager25D.ActiveZone.FantasiaArenaKeep: return "FantasiaArenaKeepRoot";
            case ZoneTransitionManager25D.ActiveZone.FantasiaArenaBasement: return "FantasiaArenaBasementRoot";
            case ZoneTransitionManager25D.ActiveZone.FantasiaVanXuan: return "FantasiaVanXuanRoot";
            case ZoneTransitionManager25D.ActiveZone.FantasiaVanXuanPalace: return "FantasiaVanXuanPalaceRoot";
            case ZoneTransitionManager25D.ActiveZone.FantasiaDragonCave: return "FantasiaDragonCaveRoot";
            case ZoneTransitionManager25D.ActiveZone.FantasiaDemonRealm: return "FantasiaDemonRealmRoot";
            case ZoneTransitionManager25D.ActiveZone.FantasiaJapan: return "FantasiaJapanRoot";
            case ZoneTransitionManager25D.ActiveZone.FantasiaJapanCastle: return "FantasiaJapanCastleRoot";
            case ZoneTransitionManager25D.ActiveZone.FantasiaMikoShrine: return "FantasiaMikoShrineRoot";
            case ZoneTransitionManager25D.ActiveZone.FantasiaMikoHall: return "FantasiaMikoHallRoot";
            case ZoneTransitionManager25D.ActiveZone.FantasiaNinjaVillage: return "FantasiaNinjaVillageRoot";
            case ZoneTransitionManager25D.ActiveZone.FantasiaNinjaCastle: return "FantasiaNinjaCastleRoot";
            case ZoneTransitionManager25D.ActiveZone.FantasiaSkeletonRealm: return "FantasiaSkeletonRealmRoot";
            case ZoneTransitionManager25D.ActiveZone.FantasiaSkeletonCastle: return "FantasiaSkeletonCastleRoot";
            case ZoneTransitionManager25D.ActiveZone.FantasiaIceForest: return "FantasiaIceForestRoot";
            case ZoneTransitionManager25D.ActiveZone.FantasiaIceCity: return "FantasiaIceCityRoot";
            case ZoneTransitionManager25D.ActiveZone.FantasiaBeach: return "FantasiaBeachRoot";
            case ZoneTransitionManager25D.ActiveZone.FantasiaChina: return "FantasiaChinaRoot";
            case ZoneTransitionManager25D.ActiveZone.FantasiaDesert: return "FantasiaDesertRoot";
            case ZoneTransitionManager25D.ActiveZone.FantasiaPyramidInterior: return "FantasiaPyramidInteriorRoot";
            case ZoneTransitionManager25D.ActiveZone.FantasiaAmazon: return "FantasiaAmazonRoot";
            case ZoneTransitionManager25D.ActiveZone.FantasiaAmazonPyramid: return "FantasiaAmazonPyramidRoot";
            case ZoneTransitionManager25D.ActiveZone.FantasiaMinotaurCave: return "FantasiaMinotaurCaveRoot";
            case ZoneTransitionManager25D.ActiveZone.FantasiaReserveVault: return "FantasiaReserveVaultRoot";
            case ZoneTransitionManager25D.ActiveZone.FantasiaGrandPlains: return "FantasiaGrandPlainsRoot";
            case ZoneTransitionManager25D.ActiveZone.FantasiaCentaurVillage: return "FantasiaCentaurVillageRoot";
            default: return null;
        }
    }

    private static ZoneLightMode GetZoneLightMode(ZoneTransitionManager25D.ActiveZone zone)
    {
        switch (zone)
        {
            case ZoneTransitionManager25D.ActiveZone.NightclubInterior:
                return ZoneLightMode.ClubManaged;
            case ZoneTransitionManager25D.ActiveZone.FantasiaCave:
            case ZoneTransitionManager25D.ActiveZone.FantasiaCaveFloor2:
            case ZoneTransitionManager25D.ActiveZone.FantasiaDemonRealm:
            case ZoneTransitionManager25D.ActiveZone.FantasiaSkeletonRealm:
            case ZoneTransitionManager25D.ActiveZone.FantasiaSkeletonCastle:
            case ZoneTransitionManager25D.ActiveZone.FantasiaDragonCave:
            case ZoneTransitionManager25D.ActiveZone.FantasiaMinotaurCave:
                return ZoneLightMode.TwilightRealm;
            case ZoneTransitionManager25D.ActiveZone.MainHouse:
            case ZoneTransitionManager25D.ActiveZone.Hallway:
            case ZoneTransitionManager25D.ActiveZone.GroceryStore:
            case ZoneTransitionManager25D.ActiveZone.GymInterior:
            case ZoneTransitionManager25D.ActiveZone.HospitalInterior:
            case ZoneTransitionManager25D.ActiveZone.HospitalFloor2:
            case ZoneTransitionManager25D.ActiveZone.BikeShopInterior:
            case ZoneTransitionManager25D.ActiveZone.CompanyOffice:
            case ZoneTransitionManager25D.ActiveZone.FantasiaHouse:
            case ZoneTransitionManager25D.ActiveZone.GoldShop:
            case ZoneTransitionManager25D.ActiveZone.FantasiaCastle:
            case ZoneTransitionManager25D.ActiveZone.FantasiaArenaKeep:
            case ZoneTransitionManager25D.ActiveZone.FantasiaArenaBasement:
            case ZoneTransitionManager25D.ActiveZone.FantasiaPyramidInterior:
            case ZoneTransitionManager25D.ActiveZone.FantasiaAmazonPyramid:
            case ZoneTransitionManager25D.ActiveZone.FantasiaJapanCastle:
            case ZoneTransitionManager25D.ActiveZone.FantasiaMikoHall:
            case ZoneTransitionManager25D.ActiveZone.FantasiaNinjaCastle:
            case ZoneTransitionManager25D.ActiveZone.FantasiaVanXuanPalace:
            case ZoneTransitionManager25D.ActiveZone.FantasiaReserveVault:
                return ZoneLightMode.IndoorCozy;
            default:
                return ZoneLightMode.OutdoorFull;
        }
    }

    private static int CountDirectGroupChildren(Transform root)
    {
        int n = root.childCount;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform ch = root.GetChild(i);
            n += ch.childCount;
            for (int j = 0; j < ch.childCount; j++)
            {
                n += ch.GetChild(j).childCount;
            }
        }
        return n;
    }

    private void ScanConnectedCityLights(List<Transform> roots, ZoneTransitionManager25D.ActiveZone zone)
    {
        _emitters.Clear();
        if (roots == null || roots.Count == 0) return;

        int facadeCounter = 0;
        for (int r = 0; r < roots.Count; r++)
        {
            Transform zoneRoot = roots[r];
            if (zoneRoot == null) continue;
            AppendZoneLights(zoneRoot, zone, ref facadeCounter);
        }
    }

    private void ScanZoneLights(Transform zoneRoot, ZoneTransitionManager25D.ActiveZone zone)
    {
        _emitters.Clear();
        if (zoneRoot == null) return;

        ZoneLightMode mode = GetZoneLightMode(zone);
        if (mode == ZoneLightMode.IndoorCozy || mode == ZoneLightMode.ClubManaged)
        {
            return;
        }

        int facadeCounter = 0;
        AppendZoneLights(zoneRoot, zone, ref facadeCounter);
    }

    private void AppendZoneLights(Transform zoneRoot, ZoneTransitionManager25D.ActiveZone zone, ref int facadeCounter)
    {
        SpriteRenderer[] renderers = zoneRoot.GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            SpriteRenderer sr = renderers[i];
            if (sr == null || sr.sprite == null) continue;
            GameObject go = sr.gameObject;
            if (!go.activeInHierarchy) continue;

            string name = go.name;
            string low = name.ToLowerInvariant();
            if (low.StartsWith("t_") || low.StartsWith("tile_") || low.Contains("tree") || low.Contains("flower") || low.Contains("grass") || low.Contains("rock"))
                continue;

            if (TryClassifyEmitter(sr, low, zone, ref facadeCounter, out LightEmitter emitter))
            {
                _emitters.Add(emitter);
            }
        }
    }

    private static bool TryClassifyEmitter(
        SpriteRenderer sr,
        string low,
        ZoneTransitionManager25D.ActiveZone zone,
        ref int facadeCounter,
        out LightEmitter emitter)
    {
        emitter = default;
        Bounds b = sr.bounds;
        float h = Mathf.Max(0.4f, b.size.y);
        float w = Mathf.Max(0.4f, b.size.x);
        float hash = Mathf.Abs(sr.gameObject.name.GetHashCode() % 1000) * 0.006283f;

        // 1. Teleport pillars (mystical cyan glow)
        if (low.StartsWith("tp_"))
        {
            emitter = MakeEmitter(sr, new Vector3(0f, h * 0.48f, 0f), 1.9f, new Color(0.36f, 0.88f, 1.0f, 1f), 0.70f, 2.2f, hash, EmitterKind.TeleportPillar);
            return true;
        }

        // 2. Street / Park / City / Elf / Demon / Arena Lamps
        if (low.Contains("lamp") || low.Contains("streetlight"))
        {
            Color col = new Color(1.0f, 0.82f, 0.42f, 1f); // Classic warm golden streetlight
            float rad = 3.1f;
            float inten = 0.95f;
            if (low.Contains("elf") || zone == ZoneTransitionManager25D.ActiveZone.FantasiaCave)
            {
                col = new Color(0.38f, 0.92f, 1.0f, 1f);
                rad = 2.85f;
            }
            else if (low.Contains("demon") || zone == ZoneTransitionManager25D.ActiveZone.FantasiaDemonRealm)
            {
                col = new Color(1.0f, 0.40f, 0.18f, 1f);
                rad = 2.95f;
            }
            emitter = MakeEmitter(sr, new Vector3(0f, h * 0.78f, 0f), rad, col, inten, 1.4f, hash, EmitterKind.Lamp);
            return true;
        }

        // 3. Hanging / stone lanterns (Japan, Miko, Ninja, China, Ice, Beach)
        if (low.Contains("lantern"))
        {
            Color col;
            if (low.Contains("ice") || zone == ZoneTransitionManager25D.ActiveZone.FantasiaIceCity || zone == ZoneTransitionManager25D.ActiveZone.FantasiaIceForest)
                col = new Color(0.54f, 0.88f, 1.0f, 1f);
            else if (low.Contains("china") || low.Contains("miko"))
                col = new Color(1.0f, 0.56f, 0.28f, 1f);
            else
                col = new Color(1.0f, 0.74f, 0.38f, 1f);

            emitter = MakeEmitter(sr, new Vector3(0f, h * 0.62f, 0f), 2.55f, col, 0.86f, 2.4f, hash, EmitterKind.Lantern);
            return true;
        }

        // 4. Braziers, torches, campfires
        if (low.Contains("brazier") || low.Contains("torch") || low.Contains("campfire") || low.Contains("candle"))
        {
            Color col = (low.Contains("soul") || zone == ZoneTransitionManager25D.ActiveZone.FantasiaSkeletonRealm)
                ? new Color(0.30f, 0.92f, 0.86f, 1f)
                : new Color(1.0f, 0.54f, 0.18f, 1f);
            emitter = MakeEmitter(sr, new Vector3(0f, h * 0.68f, 0f), 2.75f, col, 0.90f, 6.2f, hash, EmitterKind.Brazier);
            return true;
        }

        // 5. Traffic Lights
        if (low.Contains("trafficlight"))
        {
            emitter = MakeEmitter(sr, new Vector3(0f, h * 0.76f, 0f), 1.15f, new Color(0.32f, 1.0f, 0.56f, 1f), 0.72f, 0.35f, hash, EmitterKind.TrafficLight);
            return true;
        }

        // 6. Park / City Fountains (subtle glowing aqua uplight)
        if (low.Contains("fountain"))
        {
            emitter = MakeEmitter(sr, new Vector3(0f, h * 0.42f, 0f), 2.65f, new Color(0.46f, 0.84f, 1.0f, 1f), 0.48f, 1.5f, hash, EmitterKind.Fountain);
            return true;
        }

        // 7. Cozy sidewalk cafes & tea stalls
        if (low.Contains("cafeset") || low.Contains("teastall"))
        {
            emitter = MakeEmitter(sr, new Vector3(0f, h * 0.52f, 0f), 2.15f, new Color(1.0f, 0.72f, 0.34f, 1f), 0.58f, 1.1f, hash, EmitterKind.Cafe);
            return true;
        }

        // 8. Real-world City Facades (apartments, shops, offices, hospitals, etc.)
        if (low.StartsWith("facade_"))
        {
            facadeCounter++;
            // Alternate warm shopfront glow vs softer apartment window glow so streets feel alive
            bool brightShop = (facadeCounter % 2 == 1);
            Color col = brightShop
                ? new Color(1.0f, 0.78f, 0.40f, 1f)
                : new Color(0.96f, 0.72f, 0.44f, 1f);
            float rad = brightShop ? 3.55f : 2.85f;
            float inten = brightShop ? 0.56f : 0.40f;
            emitter = MakeEmitter(sr, new Vector3(0f, h * 0.40f, 0f), rad, col, inten, 0.4f, hash, EmitterKind.Facade);
            return true;
        }

        // 9. Houses, Townhouses, Villas, Inns, Shops, Blacksmith, Temples, Citadels, Palaces, Towers, Tombs
        if (low.Contains("house") || low.Contains("townhouse") || low.Contains("villa") ||
            low.Contains("inn") || low.Contains("blacksmith") || low.Contains("shop") ||
            low.Contains("stall") || low.Contains("dojo") || low.Contains("shrine") ||
            low.Contains("temple") || low.Contains("citadel") || low.Contains("palace") ||
            low.Contains("castle") || low.Contains("tower") || low.Contains("tomb") ||
            low.Contains("cottage") || low.Contains("apartment") || low.Contains("building"))
        {
            float size = Mathf.Clamp(Mathf.Max(w, h) * 0.92f, 2.3f, 4.6f);
            Color col;
            if (zone == ZoneTransitionManager25D.ActiveZone.FantasiaDemonRealm)
                col = new Color(1.0f, 0.46f, 0.24f, 1f);
            else if (zone == ZoneTransitionManager25D.ActiveZone.FantasiaIceCity || zone == ZoneTransitionManager25D.ActiveZone.FantasiaIceForest)
                col = new Color(0.68f, 0.88f, 1.0f, 1f);
            else if (zone == ZoneTransitionManager25D.ActiveZone.FantasiaSkeletonRealm)
                col = new Color(0.40f, 0.86f, 0.88f, 1f);
            else
                col = new Color(1.0f, 0.78f, 0.40f, 1f);

            emitter = MakeEmitter(sr, new Vector3(0f, h * 0.36f, 0f), size, col, 0.56f, 0.65f, hash, EmitterKind.Building);
            return true;
        }

        return false;
    }

    private static LightEmitter MakeEmitter(
        SpriteRenderer sr, Vector3 localBoundsOffset, float radiusWorld,
        Color color, float intensity, float flickerSpeed, float phase, EmitterKind kind)
    {
        return new LightEmitter
        {
            target = sr.transform,
            renderer = sr,
            worldOffset = localBoundsOffset,
            radiusWorld = radiusWorld,
            color = color,
            baseIntensity = intensity,
            flickerSpeed = flickerSpeed,
            phase = phase,
            kind = kind
        };
    }

    private void OnGUI()
    {
        Event ev = Event.current;
        if (ev == null) return;

        // 1. Background atmospheric tint + glowing night lights (Repaint only, behind rain & all UI!)
        if (ev.type == EventType.Repaint && !GameTitleMenu25D.IsOverlayOpen && _pixelTex != null)
        {
            DrawLightingLayer();
        }

        // 2. Clickable compact Clock Pill right below the top-right Menu button
        if (showClockPill && !GameTitleMenu25D.IsOverlayOpen &&
            (hud == null || (!hud.IsAnyPanelOpen && !hud.IsHiddenForTitle)))
        {
            DrawClockPill();
        }
    }

    private void DrawLightingLayer()
    {
        ZoneTransitionManager25D.ActiveZone zone = zoneManager != null
            ? zoneManager.CurrentZone
            : ZoneTransitionManager25D.ActiveZone.MainHouse;
        ZoneLightMode mode = GetZoneLightMode(zone);
        if (mode == ZoneLightMode.ClubManaged) return;

        Color tint = ComputeAmbientTint(timeOfDay);
        float glowStrength = ComputeLightGlowFactor(timeOfDay);

        if (mode == ZoneLightMode.IndoorCozy)
        {
            tint.a *= 0.20f;
            // Keep cozy rooms warmly lit rather than cold blue
            tint.r = Mathf.Lerp(tint.r, 0.36f, 0.45f);
            tint.g = Mathf.Lerp(tint.g, 0.24f, 0.45f);
            tint.b = Mathf.Lerp(tint.b, 0.14f, 0.45f);
        }
        else if (mode == ZoneLightMode.TwilightRealm)
        {
            tint.a *= 0.30f;
            glowStrength = Mathf.Max(glowStrength, 0.55f);
        }

        int prevDepth = GUI.depth;
        Color prevColor = GUI.color;
        float sw = Screen.width;
        float sh = Screen.height;

        // Pass A: Ambient tint behind rain & HUD (GUI.depth = 52)
        if (tint.a > 0.004f)
        {
            GUI.depth = 52;
            GUI.color = tint;
            GUI.DrawTexture(new Rect(0f, 0f, sw, sh), _pixelTex);
        }

        // Pass B: Luminous halos over lamps, lanterns, braziers, city facades & houses (GUI.depth = 51)
        if (glowStrength > 0.01f && _glowSoftTex != null && (mode == ZoneLightMode.OutdoorFull || mode == ZoneLightMode.TwilightRealm))
        {
            Camera cam = Camera.main;
            if (cam != null && _emitters.Count > 0)
            {
                GUI.depth = 51;
                float pxPerWorld = ComputePixelsPerWorldUnit(cam);
                float tNow = Time.time;

                _visibleIndices.Clear();
                for (int i = 0; i < _emitters.Count; i++)
                {
                    LightEmitter em = _emitters[i];
                    if (em.target == null || em.renderer == null || !em.target.gameObject.activeInHierarchy) continue;
                    Vector3 wp = em.renderer.bounds.min + new Vector3(em.renderer.bounds.extents.x, em.worldOffset.y, em.renderer.bounds.extents.z);
                    Vector3 sp = cam.WorldToScreenPoint(wp);
                    if (sp.z < -20f) continue;
                    float radPx = em.radiusWorld * pxPerWorld;
                    if (sp.x + radPx < -20f || sp.x - radPx > sw + 20f || sp.y + radPx < -20f || sp.y - radPx > sh + 20f)
                        continue;
                    _visibleIndices.Add(i);
                    if (_visibleIndices.Count >= 96) break;
                }

                for (int k = 0; k < _visibleIndices.Count; k++)
                {
                    LightEmitter em = _emitters[_visibleIndices[k]];
                    Vector3 wp = em.renderer.bounds.min + new Vector3(em.renderer.bounds.extents.x, em.worldOffset.y, em.renderer.bounds.extents.z);
                    Vector3 sp = cam.WorldToScreenPoint(wp);
                    float sx = sp.x;
                    float sy = sh - sp.y;

                    float flicker = 1f;
                    Color col = em.color;
                    if (em.kind == EmitterKind.Brazier)
                    {
                        flicker = 0.88f + 0.12f * Mathf.Sin(tNow * em.flickerSpeed + em.phase) * Mathf.Cos(tNow * 3.7f + em.phase * 1.9f);
                    }
                    else if (em.kind == EmitterKind.Lantern || em.kind == EmitterKind.Lamp || em.kind == EmitterKind.TeleportPillar)
                    {
                        flicker = 0.94f + 0.06f * Mathf.Sin(tNow * em.flickerSpeed + em.phase);
                    }
                    else if (em.kind == EmitterKind.TrafficLight)
                    {
                        int cycle = Mathf.FloorToInt((tNow + em.phase * 3f) * 0.25f) % 3;
                        col = cycle == 0 ? new Color(0.28f, 1.0f, 0.48f, 1f)
                            : (cycle == 1 ? new Color(1.0f, 0.82f, 0.24f, 1f) : new Color(1.0f, 0.28f, 0.26f, 1f));
                    }

                    float radPx = em.radiusWorld * pxPerWorld * (0.96f + 0.04f * flicker);
                    float outerAlpha = em.baseIntensity * glowStrength * flicker * 0.28f;

                    // Soft wide halo illuminating street / building surround
                    GUI.color = new Color(col.r, col.g, col.b, outerAlpha);
                    GUI.DrawTexture(new Rect(sx - radPx, sy - radPx * 0.82f, radPx * 2f, radPx * 1.64f), _glowSoftTex);

                    // Crisp luminous core for lamps, lanterns, braziers, traffic lights, pillars
                    if (em.kind == EmitterKind.Lamp || em.kind == EmitterKind.Lantern ||
                        em.kind == EmitterKind.Brazier || em.kind == EmitterKind.TrafficLight ||
                        em.kind == EmitterKind.TeleportPillar)
                    {
                        float coreR = radPx * 0.30f;
                        GUI.color = new Color(
                            Mathf.Lerp(col.r, 1f, 0.55f),
                            Mathf.Lerp(col.g, 1f, 0.55f),
                            Mathf.Lerp(col.b, 1f, 0.40f),
                            em.baseIntensity * glowStrength * flicker * 0.54f);
                        GUI.DrawTexture(new Rect(sx - coreR, sy - coreR, coreR * 2f, coreR * 2f), _glowCoreTex);
                    }
                    else if (em.kind == EmitterKind.Facade || em.kind == EmitterKind.Building)
                    {
                        // Soft warm window-light core pools on cities & village houses
                        float winR = radPx * 0.24f;
                        GUI.color = new Color(
                            Mathf.Lerp(col.r, 1f, 0.42f),
                            Mathf.Lerp(col.g, 1f, 0.36f),
                            Mathf.Lerp(col.b, 1f, 0.16f),
                            em.baseIntensity * glowStrength * 0.38f);
                        GUI.DrawTexture(new Rect(sx - winR * 1.45f, sy - winR * 0.9f, winR * 1.5f, winR * 1.2f), _glowCoreTex);
                        GUI.DrawTexture(new Rect(sx + winR * 0.15f, sy - winR * 0.7f, winR * 1.4f, winR * 1.1f), _glowCoreTex);
                    }
                }
            }

            // Subtle twinkling golden fireflies in outdoor zones during deep night
            float night = NightFactor;
            if (mode == ZoneLightMode.OutdoorFull && night > 0.35f && _fireflies != null && _glowCoreTex != null)
            {
                GUI.depth = 51;
                for (int i = 0; i < _fireflies.Length; i++)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 2.8f + _fireflies[i].phase);
                    float a = (night - 0.35f) * 0.95f * pulse;
                    float fx = _fireflies[i].x * sw;
                    float fy = _fireflies[i].y * sh;
                    float fs = _fireflies[i].size;
                    GUI.color = new Color(1.0f, 0.92f, 0.50f, a * 0.75f);
                    GUI.DrawTexture(new Rect(fx - fs * 0.5f, fy - fs * 0.5f, fs, fs), _glowCoreTex);
                }
            }
        }

        GUI.color = prevColor;
        GUI.depth = prevDepth;
    }

    private void DrawClockPill()
    {
        if (_clockStyle == null)
        {
            _clockStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.96f, 0.97f, 0.99f, 1f) }
            };
            _dotStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
        }

        int prevDepth = GUI.depth;
        GUI.depth = 0;
        Matrix4x4 prevMatrix = ResponsiveGUI25D.Begin(out float vw, out float vh);
        _lastGuiScale = ResponsiveGUI25D.LastScale;
        Rect safe = ResponsiveGUI25D.GetSafeRect(vw, vh);

        float pillW = safe.width < 680f ? 90f : 108f;
        float rightEdge = GameHUD25D.LastMenuButtonRect.width > 0f
            ? GameHUD25D.LastMenuButtonRect.x - 8f
            : safe.xMax - 122f;
        float pillX = Mathf.Max(safe.x + 14f, rightEdge - pillW);
        Rect pill = new Rect(pillX, safe.y + 14f, pillW, 34f);
        _clockRect = pill;
        bool hover = Event.current != null && pill.Contains(Event.current.mousePosition);

        float t = Mathf.Repeat(timeOfDay, 24f);
        bool isNight = t >= 19.0f || t < 5.5f;
        bool isSunset = (t >= 16.75f && t < 19.0f) || (t >= 5.5f && t < 6.75f);

        Texture2D border = isNight ? _borderNight : (isSunset ? _borderSunset : _borderGold);
        Color dotCol = isNight
            ? new Color(0.62f, 0.80f, 1.0f, 1f)
            : (isSunset ? new Color(1.0f, 0.62f, 0.30f, 1f) : new Color(1.0f, 0.88f, 0.42f, 1f));

        GUI.DrawTexture(pill, hover ? border : _borderSlate);
        GUI.DrawTexture(new Rect(pill.x + 1.5f, pill.y + 1.5f, pill.width - 3f, pill.height - 3f), hover ? _pillHoverBg : _pillBg);

        _dotStyle.normal.textColor = dotCol;
        GUI.Label(new Rect(pill.x + 4f, pill.y, 16f, pill.height), "●", _dotStyle);
        string label = hover ? "Đổi giờ" : $"{ShortPhaseLabel(t)} {FormattedTime}";
        GUI.Label(new Rect(pill.x + 18f, pill.y, pill.width - 22f, pill.height), label, _clockStyle);

        if (GUI.Button(pill, GUIContent.none, GUIStyle.none))
        {
            CycleTimePreset();
        }

        ResponsiveGUI25D.End(prevMatrix);
        GUI.depth = prevDepth;
    }

    private static string ShortPhaseLabel(float t)
    {
        if (t >= 4.5f && t < 6.5f) return "B.Minh";
        if (t >= 6.5f && t < 11.0f) return "Sáng";
        if (t >= 11.0f && t < 14.0f) return "Trưa";
        if (t >= 14.0f && t < 16.75f) return "Chiều";
        if (t >= 16.75f && t < 18.75f) return "H.Hôn";
        if (t >= 18.75f && t < 20.5f) return "Tối";
        return "Đêm";
    }

    private static float ComputePixelsPerWorldUnit(Camera cam)
    {
        if (cam.orthographic && cam.orthographicSize > 0.01f)
            return Screen.height / (cam.orthographicSize * 2f);
        return Screen.height / 10f;
    }

    private float ComputeNightAlpha(float hour)
    {
        return ComputeAmbientTint(hour).a;
    }

    private Color ComputeAmbientTint(float hour)
    {
        float t = Mathf.Repeat(hour, 24f);
        Color clear = new Color(0f, 0f, 0f, 0f);
        Color dawn = new Color(0.86f, 0.48f, 0.34f, maxNightAlpha * 0.36f);
        Color sunset = new Color(0.95f, 0.44f, 0.16f, maxNightAlpha * 0.44f);
        Color dusk = new Color(0.20f, 0.14f, 0.38f, maxNightAlpha * 0.72f);
        Color night = new Color(0.04f, 0.07f, 0.22f, maxNightAlpha);

        if (t >= 6.5f && t < 16.5f) return clear;
        if (t >= 16.5f && t < 18.25f) return Color.Lerp(clear, sunset, (t - 16.5f) / 1.75f);
        if (t >= 18.25f && t < 19.75f) return Color.Lerp(sunset, dusk, (t - 18.25f) / 1.5f);
        if (t >= 19.75f && t < 21.0f) return Color.Lerp(dusk, night, (t - 19.75f) / 1.25f);
        if (t >= 21.0f || t < 4.5f) return night;
        if (t >= 4.5f && t < 5.5f) return Color.Lerp(night, dawn, t - 4.5f);
        return Color.Lerp(dawn, clear, t - 5.5f);
    }

    private static float ComputeLightGlowFactor(float hour)
    {
        float t = Mathf.Repeat(hour, 24f);
        if (t >= 19.25f || t < 5.25f) return 1.0f;
        if (t >= 17.0f && t < 19.25f) return Mathf.SmoothStep(0f, 1f, (t - 17.0f) / 2.25f);
        if (t >= 5.25f && t < 7.0f) return Mathf.SmoothStep(1f, 0f, (t - 5.25f) / 1.75f);
        return 0f;
    }

    private static Texture2D MakeSolid(Color c)
    {
        Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, c);
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeRadialGlow(int size, float falloffPower)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        float c = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                float a = Mathf.Clamp01(1f - d);
                a = Mathf.Pow(a, falloffPower);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        return tex;
    }

    private static void DestroyTex(Texture2D t)
    {
        if (t != null) Destroy(t);
    }
}
