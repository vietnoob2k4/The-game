using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Smoothly transitions the player between MainHouse <-> Hallway <-> Rooftop
/// with a brief fade-to-black when stepping onto doorway triggers (or pressing E near a door).
/// </summary>
[DisallowMultipleComponent]
public class ZoneTransitionManager25D : MonoBehaviour
{
    public enum ActiveZone
    {
        MainHouse,
        Hallway,
        Rooftop,
        Street,
        Neighborhood,
        GroceryStore,
        GymStreet,
        GymInterior,
        Park,
        EastStreet,
        CompanyOffice,
        FantasiaForest,
        FantasiaHouse,
        GoldShop,
        FantasiaCave,
        FantasiaCity,
        FantasiaCastle,
        FantasiaArena,
        FantasiaDemonRealm
    }

    [Header("Zones")]
    [SerializeField] private GameObject houseRoot;
    [SerializeField] private GameObject hallwayRoot;
    [SerializeField] private GameObject rooftopRoot;
    [SerializeField] private GameObject streetRoot;
    [SerializeField] private GameObject neighborhoodRoot;
    [SerializeField] private GameObject groceryRoot;
    [SerializeField] private GameObject gymStreetRoot;
    [SerializeField] private GameObject gymInteriorRoot;
    [SerializeField] private GameObject parkRoot;
    [SerializeField] private GameObject eastStreetRoot;
    [SerializeField] private GameObject companyOfficeRoot;
    [SerializeField] private GameObject fantasiaForestRoot;
    [SerializeField] private GameObject fantasiaHouseRoot;
    [SerializeField] private ApartmentWalkBounds25D fantasiaHouseBounds;
    [SerializeField] private FantasiaHouseMap25D fantasiaHouseMap;
    [SerializeField] private GameObject goldShopRoot;
    [SerializeField] private ApartmentWalkBounds25D goldShopBounds;
    [SerializeField] private GameObject fantasiaCaveRoot;
    [SerializeField] private FantasiaCaveMap25D fantasiaCaveMap;
    [SerializeField] private GameObject fantasiaCityRoot;
    [SerializeField] private FantasiaCityMap25D fantasiaCityMap;
    [SerializeField] private GameObject fantasiaCastleRoot;
    [SerializeField] private FantasiaCastleInteriorMap25D fantasiaCastleMap;
    [SerializeField] private float castleCameraOrthoSize = 5.4f;
    [SerializeField] private float castlePlayerScale = 0.64f;
    [SerializeField] private GameObject fantasiaArenaRoot;
    [SerializeField] private FantasiaArenaMap25D fantasiaArenaMap;
    [SerializeField] private GameObject fantasiaDemonRealmRoot;
    [SerializeField] private FantasiaDemonRealmMap25D fantasiaDemonRealmMap;
    [SerializeField] private FantasiaForestMap25D fantasiaForestMap;
    [SerializeField] private MainHouseMap25D mainHouseMap;
    [SerializeField] private float mainHouseCameraOrthoSize = 4.4f;
    [SerializeField] private float mainHouseCameraSmoothTime = 0.14f;
    [SerializeField] private HallwayMap25D hallwayMap;
    [SerializeField] private float hallwayCameraOrthoSize = 4.6f;
    [SerializeField] private GymInteriorMap25D gymInteriorMap;
    [SerializeField] private float gymCameraOrthoSize = 4.8f;
    [SerializeField] private CompanyOfficeMap25D companyOfficeMap;
    [SerializeField] private float officeCameraOrthoSize = 4.8f;
    [SerializeField] private GroceryStoreMap25D groceryMap;
    [SerializeField] private float groceryCameraOrthoSize = 4.6f;
    [SerializeField] private ModularCityMap25D goldShopMap;
    [SerializeField] private ModularCityMap25D rooftopMap;
    [SerializeField] private ModularCityMap25D streetMap;
    [SerializeField] private ModularCityMap25D neighborhoodMap;
    [SerializeField] private ModularCityMap25D gymStreetMap;
    [SerializeField] private ModularCityMap25D parkMap;
    [SerializeField] private ModularCityMap25D eastStreetMap;
    [SerializeField] private float goldShopCameraOrthoSize = 4.6f;
    [SerializeField] private float rooftopCameraOrthoSize = 4.6f;
    [SerializeField] private float cityCameraOrthoSize = 5.0f;
    [SerializeField] private float parkCameraOrthoSize = 5.2f;
    [SerializeField] private CameraFollow25D cameraFollow;
    [SerializeField] private ApartmentWalkBounds25D houseBounds;
    [SerializeField] private ApartmentWalkBounds25D hallwayBounds;
    [SerializeField] private ApartmentWalkBounds25D rooftopBounds;
    [SerializeField] private ApartmentWalkBounds25D streetBounds;
    [SerializeField] private ApartmentWalkBounds25D neighborhoodBounds;
    [SerializeField] private ApartmentWalkBounds25D groceryBounds;
    [SerializeField] private ApartmentWalkBounds25D gymStreetBounds;
    [SerializeField] private ApartmentWalkBounds25D gymInteriorBounds;
    [SerializeField] private ApartmentWalkBounds25D parkBounds;
    [SerializeField] private ApartmentWalkBounds25D eastStreetBounds;
    [SerializeField] private ApartmentWalkBounds25D companyOfficeBounds;

    [Header("Player & Bike")]
    [SerializeField] private PlayerMover25D playerMover;
    [SerializeField] private PlayerSpriteAnimator25D playerAnimator;
    [SerializeField] private MotorcycleRide25D motorcycle;
    [SerializeField] private float housePlayerScale = 0.66f;
    [SerializeField] private float hallwayPlayerScale = 0.78f;
    [SerializeField] private float rooftopPlayerScale = 0.68f;
    [SerializeField] private float streetPlayerScale = 0.44f;
    [SerializeField] private float neighborhoodPlayerScale = 0.29f;
    [SerializeField] private float groceryPlayerScale = 0.68f;
    [SerializeField] private float gymStreetPlayerScale = 0.44f;
    [SerializeField] private float gymInteriorPlayerScale = 0.56f;
    [SerializeField] private float parkPlayerScale = 0.31f;
    [SerializeField] private float eastStreetPlayerScale = 0.31f;
    [SerializeField] private float companyOfficePlayerScale = 0.50f;
    [SerializeField] private float fantasiaPlayerScale = 0.38f;
    [SerializeField] private float fantasiaHousePlayerScale = 0.86f;
    [SerializeField] private float goldShopPlayerScale = 0.66f;
    [SerializeField] private Vector2 neighborhoodGoldTriggerPx = new Vector2(355f, 434f);
    [SerializeField] private Vector2 neighborhoodGoldSpawnPx = new Vector2(328f, 466f);
    [SerializeField] private Vector2 goldShopExitTriggerPx = new Vector2(335f, 488f);
    [SerializeField] private Vector2 goldShopSpawnPx = new Vector2(412f, 512f);
    [SerializeField] private Vector2 fantasiaHouseExitPx = new Vector2(362f, 466f);
    [SerializeField] private Vector2 fantasiaHouseSpawnPx = new Vector2(426f, 496f);
    [SerializeField] private float fantasiaCameraOrthoSize = 4.6f;
    [SerializeField] private float fantasiaCameraSmoothTime = 0.14f;
    [SerializeField] private Vector2 streetReturnFromFantasiaPx = new Vector2(688f, 444f);
    [SerializeField] private float streetBikeScale = 0.31f;
    [SerializeField] private float neighborhoodBikeScale = 0.20f;
    [SerializeField] private float gymStreetBikeScale = 0.31f;
    [SerializeField] private float parkBikeScale = 0.22f;
    [SerializeField] private float eastStreetBikeScale = 0.22f;

    [Header("House <-> Hallway Door Coords (1344x756)")]
    [SerializeField] private Vector2 houseDoorTriggerPx = new Vector2(275f, 424f);
    [SerializeField] private Vector2 houseSpawnPx = new Vector2(322f, 466f);
    [SerializeField] private Vector2 hallwayDoorTriggerPx = new Vector2(580f, 368f);
    [SerializeField] private Vector2 hallwaySpawnPx = new Vector2(532f, 404f);

    [Header("Hallway EXIT <-> Rooftop Door Coords (1344x756)")]
    [SerializeField] private Vector2 hallwayExitTriggerPx = new Vector2(1135f, 486f);
    [SerializeField] private Vector2 hallwayExitSpawnPx = new Vector2(1088f, 504f);
    [SerializeField] private Vector2 rooftopDoorTriggerPx = new Vector2(775f, 315f);
    [SerializeField] private Vector2 rooftopSpawnPx = new Vector2(760f, 365f);

    [Header("Hallway Elevator <-> Street Lobby Coords (1344x756)")]
    [SerializeField] private Vector2 hallwayElevatorTriggerPx = new Vector2(766f, 444f);
    [SerializeField] private Vector2 hallwayElevatorSpawnPx = new Vector2(728f, 466f);
    [SerializeField] private Vector2 streetLobbyTriggerPx = new Vector2(538f, 308f);
    [SerializeField] private Vector2 streetLobbySpawnPx = new Vector2(580f, 342f);

    [Header("Street Left Road <-> Neighborhood Corner Coords (1344x756)")]
    [SerializeField] private Vector2 streetLeftExitPx = new Vector2(590f, 622f);
    [SerializeField] private Vector2 streetLeftSpawnPx = new Vector2(665f, 580f);
    [SerializeField] private Vector2 neighborhoodExitPx = new Vector2(1135f, 375f);
    [SerializeField] private Vector2 neighborhoodSpawnPx = new Vector2(1045f, 415f);

    [Header("Neighborhood <-> Grocery Store Coords (1344x756)")]
    [SerializeField] private Vector2 neighborhoodStoreTriggerPx = new Vector2(462f, 448f);
    [SerializeField] private Vector2 neighborhoodStoreSpawnPx = new Vector2(430f, 486f);
    [SerializeField] private Vector2 groceryExitTriggerPx = new Vector2(412f, 498f);
    [SerializeField] private Vector2 grocerySpawnPx = new Vector2(488f, 468f);

    [Header("Street Right Road <-> Gym Street Coords (1344x756)")]
    [SerializeField] private Vector2 streetRightExitPx = new Vector2(1100f, 368f);
    [SerializeField] private Vector2 streetRightSpawnPx = new Vector2(1015f, 412f);
    [SerializeField] private Vector2 gymLeftExitPx = new Vector2(618f, 616f);
    [SerializeField] private Vector2 gymLeftSpawnPx = new Vector2(690f, 580f);

    [Header("Gym Street Door <-> Gym Interior Coords (1344x756)")]
    [SerializeField] private Vector2 gymStreetDoorTriggerPx = new Vector2(640f, 396f);
    [SerializeField] private Vector2 gymStreetDoorSpawnPx = new Vector2(680f, 428f);
    [SerializeField] private Vector2 gymInteriorExitPx = new Vector2(792f, 502f);
    [SerializeField] private Vector2 gymInteriorSpawnPx = new Vector2(738f, 462f);

    [Header("Gym Street Right Road <-> Park Coords (1344x756)")]
    [SerializeField] private Vector2 gymRightExitPx = new Vector2(1100f, 368f);
    [SerializeField] private Vector2 gymRightSpawnPx = new Vector2(1015f, 412f);
    [SerializeField] private Vector2 parkLeftExitPx = new Vector2(832f, 682f);
    [SerializeField] private Vector2 parkLeftSpawnPx = new Vector2(905f, 646f);

    [Header("Park Right Road <-> East Street Coords (1344x756)")]
    [SerializeField] private Vector2 parkRightExitPx = new Vector2(1178f, 468f);
    [SerializeField] private Vector2 parkRightSpawnPx = new Vector2(1105f, 505f);
    [SerializeField] private Vector2 eastLeftExitPx = new Vector2(625f, 672f);
    [SerializeField] private Vector2 eastLeftSpawnPx = new Vector2(705f, 632f);

    [Header("East Street Office Door <-> Company Office Coords (1344x756)")]
    [SerializeField] private Vector2 eastOfficeTriggerPx = new Vector2(405f, 520f);
    [SerializeField] private Vector2 eastOfficeSpawnPx = new Vector2(365f, 542f);
    [SerializeField] private Vector2 officeExitTriggerPx = new Vector2(382f, 578f);
    [SerializeField] private Vector2 officeSpawnPx = new Vector2(448f, 560f);

    [Header("Timing & Radius")]
    [SerializeField, Min(0.1f)] private float triggerRadius = 0.36f;
    [SerializeField, Min(0.05f)] private float fadeDuration = 0.22f;
    [SerializeField, Min(0.1f)] private float cooldownAfterSpawn = 0.85f;

    private ActiveZone _currentZone = ActiveZone.MainHouse;
    public bool IsInFantasia => _currentZone == ActiveZone.FantasiaForest || _currentZone == ActiveZone.FantasiaHouse || _currentZone == ActiveZone.FantasiaCave || _currentZone == ActiveZone.FantasiaCity || _currentZone == ActiveZone.FantasiaCastle || _currentZone == ActiveZone.FantasiaArena || _currentZone == ActiveZone.FantasiaDemonRealm;
    public bool IsOutdoorZone =>
        _currentZone == ActiveZone.Rooftop ||
        _currentZone == ActiveZone.Street ||
        _currentZone == ActiveZone.Neighborhood ||
        _currentZone == ActiveZone.GymStreet ||
        _currentZone == ActiveZone.Park ||
        _currentZone == ActiveZone.EastStreet ||
        _currentZone == ActiveZone.FantasiaForest;
    public string CurrentZoneLabel => GetZoneDisplayName(_currentZone);

    public static string GetZoneDisplayName(ActiveZone zone)
    {
        switch (zone)
        {
            case ActiveZone.Hallway: return "Hành lang";
            case ActiveZone.Rooftop: return "Tầng thượng";
            case ActiveZone.Street: return "Sảnh & Đường phố";
            case ActiveZone.Neighborhood: return "Khu phố";
            case ActiveZone.GroceryStore: return "Tiệm tạp hoá";
            case ActiveZone.GymStreet: return "Phố Phòng Gym";
            case ActiveZone.GymInterior: return "Phòng Gym";
            case ActiveZone.Park: return "Công viên";
            case ActiveZone.EastStreet: return "Khu phố Đông";
            case ActiveZone.CompanyOffice: return "Công ty";
            case ActiveZone.FantasiaForest: return "Fantasia - Khu rừng khởi đầu";
            case ActiveZone.FantasiaHouse: return "Fantasia - Trong nhà gỗ";
            case ActiveZone.GoldShop: return "Tiệm Vàng";
            case ActiveZone.FantasiaCave: return "Fantasia - Hang động cổ đại";
            case ActiveZone.FantasiaCity: return "Fantasia - Kinh thành";
            case ActiveZone.FantasiaCastle: return "Fantasia - Bên trong Lâu đài";
            case ActiveZone.FantasiaArena: return "Fantasia - Đấu trường Hoàng gia";
            case ActiveZone.FantasiaDemonRealm: return "Quỷ Giới";
            default: return "Trong nhà";
        }
    }

    public event System.Action<ActiveZone> OnZoneEntered;

    public Vector2 GetMainHouseSpawnLocal()
    {
        return mainHouseMap != null ? mainHouseMap.FrontDoorSpawnLocalPosition : houseSpawnPx;
    }
    private bool _isTransitioning;
    private bool _isRespawning;
    private float _cooldownTimer;
    private float _fadeAlpha;
    private float _deathBannerAlpha;
    private Color _fadeColor = Color.black;
    private Texture2D _fadeTex;
    private GUIStyle _deathTitleStyle;
    private GUIStyle _deathSubStyle;
    private PlayerInventoryStatus25D _inventory;
    private Transform _defaultCameraTarget;
    private float _defaultCameraOrthoSize = 3.95f;
    private float _defaultCameraSmoothTime;

    public ActiveZone CurrentZone => _currentZone;
    public bool IsTransitioning => _isTransitioning || _isRespawning;
    public bool IsMotorcycleRiding => motorcycle != null && motorcycle.IsRiding;

    private void Awake()
    {
        _fadeTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        _fadeTex.SetPixel(0, 0, Color.white);
        _fadeTex.Apply();

        _inventory = playerMover != null ? playerMover.GetComponent<PlayerInventoryStatus25D>() : null;
        if (_inventory == null) _inventory = FindAnyObjectByType<PlayerInventoryStatus25D>();
        if (_inventory != null) _inventory.OnPlayerDied += HandlePlayerDied;

        if (cameraFollow == null && Camera.main != null)
        {
            cameraFollow = Camera.main.GetComponent<CameraFollow25D>();
        }
        if (cameraFollow != null)
        {
            bool startedFollowingPlayer = playerMover != null && cameraFollow.Target == playerMover.transform;
            _defaultCameraTarget = startedFollowingPlayer && houseRoot != null ? houseRoot.transform : cameraFollow.Target;
            _defaultCameraOrthoSize = startedFollowingPlayer ? 3.95f : cameraFollow.OrthographicSize;
            _defaultCameraSmoothTime = startedFollowingPlayer ? 0f : cameraFollow.SmoothTime;
        }

        if (fantasiaDemonRealmRoot != null && fantasiaDemonRealmRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaDemonRealm;
        else if (fantasiaArenaRoot != null && fantasiaArenaRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaArena;
        else if (fantasiaCastleRoot != null && fantasiaCastleRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaCastle;
        else if (fantasiaCityRoot != null && fantasiaCityRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaCity;
        else if (fantasiaCaveRoot != null && fantasiaCaveRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaCave;
        else if (goldShopRoot != null && goldShopRoot.activeSelf)
            _currentZone = ActiveZone.GoldShop;
        else if (fantasiaHouseRoot != null && fantasiaHouseRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaHouse;
        else if (fantasiaForestRoot != null && fantasiaForestRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaForest;
        else if (companyOfficeRoot != null && companyOfficeRoot.activeSelf)
            _currentZone = ActiveZone.CompanyOffice;
        else if (eastStreetRoot != null && eastStreetRoot.activeSelf)
            _currentZone = ActiveZone.EastStreet;
        else if (parkRoot != null && parkRoot.activeSelf)
            _currentZone = ActiveZone.Park;
        else if (gymInteriorRoot != null && gymInteriorRoot.activeSelf)
            _currentZone = ActiveZone.GymInterior;
        else if (gymStreetRoot != null && gymStreetRoot.activeSelf)
            _currentZone = ActiveZone.GymStreet;
        else if (groceryRoot != null && groceryRoot.activeSelf)
            _currentZone = ActiveZone.GroceryStore;
        else if (neighborhoodRoot != null && neighborhoodRoot.activeSelf)
            _currentZone = ActiveZone.Neighborhood;
        else if (streetRoot != null && streetRoot.activeSelf)
            _currentZone = ActiveZone.Street;
        else if (rooftopRoot != null && rooftopRoot.activeSelf)
            _currentZone = ActiveZone.Rooftop;
        else if (hallwayRoot != null && hallwayRoot.activeSelf)
            _currentZone = ActiveZone.Hallway;
        else
            _currentZone = ActiveZone.MainHouse;
    }

    private void OnDestroy()
    {
        if (_inventory != null)
        {
            _inventory.OnPlayerDied -= HandlePlayerDied;
        }
        if (_fadeTex != null)
        {
            Destroy(_fadeTex);
        }
    }

    private void HandlePlayerDied()
    {
        if (_isRespawning || playerMover == null) return;
        StartCoroutine(DoRespawnRoutine());
    }

    private IEnumerator DoRespawnRoutine()
    {
        _isRespawning = true;
        playerMover.enabled = false;
        if (NPCDrawer25D.Instance != null) NPCDrawer25D.Instance.Close();

        // Wait cleanly if a door/teleport fade is currently finishing
        while (_isTransitioning)
        {
            yield return null;
        }

        // 1. Fade to deep crimson-black with defeat notice
        _fadeColor = new Color(0.18f, 0.02f, 0.03f, 1f);
        float t = 0f;
        float outDur = 0.40f;
        while (t < outDur)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / outDur);
            _fadeAlpha = k;
            _deathBannerAlpha = k;
            yield return null;
        }
        _fadeAlpha = 1f;
        _deathBannerAlpha = 1f;

        yield return new WaitForSecondsRealtime(1.0f);

        // 2. Determine safe spawnpoint (Fantasia starting clearing vs Real-world MainHouse)
        ActiveZone respawnZone;
        Vector2 respawnPos;
        if (IsInFantasia && fantasiaForestRoot != null)
        {
            respawnZone = ActiveZone.FantasiaForest;
            respawnPos = fantasiaForestMap != null ? fantasiaForestMap.SpawnLocalPosition : Vector2.zero;
        }
        else
        {
            respawnZone = ActiveZone.MainHouse;
            respawnPos = mainHouseMap != null ? mainHouseMap.FrontDoorSpawnLocalPosition : houseSpawnPx;
        }

        // Restore full HP & stamina before re-appearing
        if (_inventory == null) _inventory = FindAnyObjectByType<PlayerInventoryStatus25D>();
        if (_inventory != null) _inventory.ReviveFull();

        // 3. Transition smoothly to spawnpoint (skips duplicate fade-out by jumping straight to zone swap)
        _deathBannerAlpha = 0f;
        _fadeColor = Color.black;
        yield return StartCoroutine(DoTransition(respawnZone, respawnPos, PlayerSpriteAnimator25D.FacingDirection.SE));

        GameHUD25D hud = FindAnyObjectByType<GameHUD25D>();
        if (hud != null)
        {
            string where = respawnZone == ActiveZone.FantasiaForest ? "bãi xuất phát rừng Fantasia" : "nhà ở thế giới thực";
            hud.ShowToast($"Đã hồi sinh tại {where} (HP đầy)!");
        }

        _isRespawning = false;
    }

    private void Update()
    {
        if (_isRespawning)
        {
            return;
        }

        // Fallback check in case HP was reduced to 0 outside TakeDamage (e.g., Inspector/debug)
        if (_inventory == null && playerMover != null)
        {
            _inventory = playerMover.GetComponent<PlayerInventoryStatus25D>();
            if (_inventory != null) _inventory.OnPlayerDied += HandlePlayerDied;
        }
        if (_inventory != null && _inventory.IsDead)
        {
            HandlePlayerDied();
            return;
        }

        if (_isTransitioning || playerMover == null || GameTitleMenu25D.IsOverlayOpen)
        {
            return;
        }

        if (_cooldownTimer > 0f)
        {
            _cooldownTimer -= Time.deltaTime;
            return;
        }

        bool pressInteract = (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) ||
                             MobileControls25D.InteractPressedThisFrame;
        if (NPCDrawer25D.Instance != null && NPCDrawer25D.Instance.IsOpen)
        {
            pressInteract = false;
        }
        Vector2 playerLocal = new Vector2(playerMover.transform.localPosition.x, playerMover.transform.localPosition.y);
        if (pressInteract && IsNearAnyInteractable(playerLocal))
        {
            pressInteract = false;
        }

        if (_currentZone == ActiveZone.FantasiaForest)
        {
            if (fantasiaHouseRoot != null && fantasiaForestMap != null)
            {
                float doorDist = Vector2.Distance(playerLocal, fantasiaForestMap.CottageDoorLocalPosition);
                if (doorDist <= 0.72f || (pressInteract && doorDist <= 1.25f))
                {
                    Vector2 fhSpawn = fantasiaHouseMap != null ? fantasiaHouseMap.ExitSpawnLocal : fantasiaHouseSpawnPx;
                    StartCoroutine(DoTransition(ActiveZone.FantasiaHouse, fhSpawn, PlayerSpriteAnimator25D.FacingDirection.NE));
                }
            }
            if (fantasiaCaveRoot != null && fantasiaForestMap != null)
            {
                float caveDist = Vector2.Distance(playerLocal, fantasiaForestMap.CaveEntranceDoorLocalPosition);
                if (caveDist <= 0.92f || (pressInteract && caveDist <= 1.65f))
                {
                    Vector2 caveSpawn = fantasiaCaveMap != null ? fantasiaCaveMap.SpawnLocalPosition : Vector2.zero;
                    StartCoroutine(DoTransition(ActiveZone.FantasiaCave, caveSpawn, PlayerSpriteAnimator25D.FacingDirection.SE));
                }
            }
            if (fantasiaCityRoot != null && fantasiaForestMap != null)
            {
                float gateDist = Vector2.Distance(playerLocal, fantasiaForestMap.CityGateLocalPosition);
                if (gateDist <= 1.15f || (pressInteract && gateDist <= 1.95f))
                {
                    Vector2 citySpawn = fantasiaCityMap != null ? fantasiaCityMap.SpawnLocalPosition : Vector2.zero;
                    StartCoroutine(DoTransition(ActiveZone.FantasiaCity, citySpawn, PlayerSpriteAnimator25D.FacingDirection.SE));
                }
            }
        }
        else if (_currentZone == ActiveZone.FantasiaCity)
        {
            if (fantasiaForestRoot != null && fantasiaCityMap != null)
            {
                float exitDist = Vector2.Distance(playerLocal, fantasiaCityMap.ExitGateLocalPosition);
                if (exitDist <= 1.15f || (pressInteract && exitDist <= 1.95f))
                {
                    Vector2 outPos = fantasiaForestMap != null ? fantasiaForestMap.CityGateExitSpawnLocalPosition : Vector2.zero;
                    StartCoroutine(DoTransition(ActiveZone.FantasiaForest, outPos, PlayerSpriteAnimator25D.FacingDirection.SW));
                }
            }
            if (fantasiaArenaRoot != null && fantasiaCityMap != null)
            {
                float arenaDist = Vector2.Distance(playerLocal, fantasiaCityMap.ArenaGateLocalPosition);
                if (arenaDist <= 1.25f || (pressInteract && arenaDist <= 2.15f))
                {
                    Vector2 aSpawn = fantasiaArenaMap != null ? fantasiaArenaMap.SpawnLocalPosition : Vector2.zero;
                    StartCoroutine(DoTransition(ActiveZone.FantasiaArena, aSpawn, PlayerSpriteAnimator25D.FacingDirection.SE));
                }
            }
            if (fantasiaCastleRoot != null && fantasiaCityMap != null)
            {
                float castleDist = Vector2.Distance(playerLocal, fantasiaCityMap.CastleDoorLocalPosition);
                if (castleDist <= 1.25f || (pressInteract && castleDist <= 2.15f))
                {
                    Vector2 cSpawn = fantasiaCastleMap != null ? fantasiaCastleMap.ExitSpawnLocal : Vector2.zero;
                    StartCoroutine(DoTransition(ActiveZone.FantasiaCastle, cSpawn, PlayerSpriteAnimator25D.FacingDirection.SE));
                }
            }
        }
        else if (_currentZone == ActiveZone.FantasiaCastle)
        {
            if (fantasiaCityRoot != null && fantasiaCastleMap != null && CheckLocal(fantasiaCastleMap.ExitTriggerLocal, playerLocal, pressInteract))
            {
                Vector2 outPos = fantasiaCityMap != null ? fantasiaCityMap.CastleExitSpawnLocalPosition : Vector2.zero;
                StartCoroutine(DoTransition(ActiveZone.FantasiaCity, outPos, PlayerSpriteAnimator25D.FacingDirection.SE));
            }
        }
        else if (_currentZone == ActiveZone.FantasiaArena)
        {
            if (fantasiaCityRoot != null && fantasiaArenaMap != null)
            {
                float exitDist = Vector2.Distance(playerLocal, fantasiaArenaMap.ExitGateLocalPosition);
                if (exitDist <= 1.25f || (pressInteract && exitDist <= 2.15f))
                {
                    Vector2 outPos = fantasiaCityMap != null ? fantasiaCityMap.ArenaExitSpawnLocalPosition : Vector2.zero;
                    StartCoroutine(DoTransition(ActiveZone.FantasiaCity, outPos, PlayerSpriteAnimator25D.FacingDirection.SW));
                }
            }
        }
        else if (_currentZone == ActiveZone.FantasiaCave)
        {
            if (fantasiaForestRoot != null && fantasiaCaveMap != null)
            {
                float exitDist = Vector2.Distance(playerLocal, fantasiaCaveMap.ExitLocalPosition);
                if (exitDist <= 0.92f || (pressInteract && exitDist <= 1.65f))
                {
                    Vector2 outPos = fantasiaForestMap != null ? fantasiaForestMap.CaveExitSpawnLocalPosition : Vector2.zero;
                    StartCoroutine(DoTransition(ActiveZone.FantasiaForest, outPos, PlayerSpriteAnimator25D.FacingDirection.SW));
                }
            }
        }
        else if (_currentZone == ActiveZone.FantasiaHouse)
        {
            bool fhExit = fantasiaHouseMap != null
                ? CheckLocal(fantasiaHouseMap.ExitTriggerLocal, playerLocal, pressInteract)
                : CheckDoor(fantasiaHouseBounds, fantasiaHouseExitPx, playerLocal, pressInteract);
            if (fantasiaForestRoot != null && fhExit)
            {
                Vector2 outPos = fantasiaForestMap != null ? fantasiaForestMap.CottageExitSpawnLocalPosition : Vector2.zero;
                StartCoroutine(DoTransition(ActiveZone.FantasiaForest, outPos, PlayerSpriteAnimator25D.FacingDirection.SW));
            }
        }
        else if (_currentZone == ActiveZone.MainHouse)
        {
            if (mainHouseMap != null)
            {
                float doorDist = Vector2.Distance(playerLocal, mainHouseMap.FrontDoorLocalPosition);
                if (doorDist <= 0.62f || (pressInteract && doorDist <= 1.25f))
                {
                    Vector2 hallEntry = hallwayMap != null ? hallwayMap.AptDoorSpawnLocal : hallwaySpawnPx;
                    StartCoroutine(DoTransition(ActiveZone.Hallway, hallEntry, PlayerSpriteAnimator25D.FacingDirection.SW));
                }
            }
            else if (CheckDoor(houseBounds, houseDoorTriggerPx, playerLocal, pressInteract))
            {
                Vector2 hallEntry = hallwayMap != null ? hallwayMap.AptDoorSpawnLocal : hallwaySpawnPx;
                StartCoroutine(DoTransition(ActiveZone.Hallway, hallEntry, PlayerSpriteAnimator25D.FacingDirection.SW));
            }
        }
        else if (_currentZone == ActiveZone.Hallway)
        {
            if (hallwayMap != null)
            {
                float aptDist = Vector2.Distance(playerLocal, hallwayMap.AptDoorTriggerLocal);
                float elevDist = Vector2.Distance(playerLocal, hallwayMap.ElevatorTriggerLocal);
                float exitDist = Vector2.Distance(playerLocal, hallwayMap.ExitDoorTriggerLocal);
                if (aptDist <= 0.68f || (pressInteract && aptDist <= 1.35f))
                {
                    Vector2 entryPos = mainHouseMap != null ? mainHouseMap.FrontDoorSpawnLocalPosition : houseSpawnPx;
                    StartCoroutine(DoTransition(ActiveZone.MainHouse, entryPos, PlayerSpriteAnimator25D.FacingDirection.SE));
                }
                else if (rooftopRoot != null && (exitDist <= 0.68f || (pressInteract && exitDist <= 1.35f)))
                {
                    Vector2 rSpawn = rooftopMap != null ? rooftopMap.RooftopExitSpawnLocal : rooftopSpawnPx;
                    StartCoroutine(DoTransition(ActiveZone.Rooftop, rSpawn, PlayerSpriteAnimator25D.FacingDirection.SW));
                }
                else if (streetRoot != null && (elevDist <= 0.68f || (pressInteract && elevDist <= 1.35f)))
                {
                    Vector2 sSpawn = streetMap != null ? streetMap.StreetLobbySpawnLocal : streetLobbySpawnPx;
                    StartCoroutine(DoTransition(ActiveZone.Street, sSpawn, PlayerSpriteAnimator25D.FacingDirection.SE));
                }
            }
            else if (CheckDoor(hallwayBounds, hallwayDoorTriggerPx, playerLocal, pressInteract))
            {
                Vector2 entryPos = mainHouseMap != null ? mainHouseMap.FrontDoorSpawnLocalPosition : houseSpawnPx;
                StartCoroutine(DoTransition(ActiveZone.MainHouse, entryPos, PlayerSpriteAnimator25D.FacingDirection.SE));
            }
            else if (rooftopRoot != null && CheckDoor(hallwayBounds, hallwayExitTriggerPx, playerLocal, pressInteract))
            {
                Vector2 rSpawn = rooftopMap != null ? rooftopMap.RooftopExitSpawnLocal : rooftopSpawnPx;
                StartCoroutine(DoTransition(ActiveZone.Rooftop, rSpawn, PlayerSpriteAnimator25D.FacingDirection.SW));
            }
            else if (streetRoot != null && CheckDoor(hallwayBounds, hallwayElevatorTriggerPx, playerLocal, pressInteract))
            {
                Vector2 sSpawn = streetMap != null ? streetMap.StreetLobbySpawnLocal : streetLobbySpawnPx;
                StartCoroutine(DoTransition(ActiveZone.Street, sSpawn, PlayerSpriteAnimator25D.FacingDirection.SE));
            }
        }
        else if (_currentZone == ActiveZone.Rooftop)
        {
            bool trig = rooftopMap != null
                ? CheckLocal(rooftopMap.RooftopExitTriggerLocal, playerLocal, pressInteract)
                : CheckDoor(rooftopBounds, rooftopDoorTriggerPx, playerLocal, pressInteract);
            if (trig)
            {
                Vector2 hallExit = hallwayMap != null ? hallwayMap.ExitDoorSpawnLocal : hallwayExitSpawnPx;
                StartCoroutine(DoTransition(ActiveZone.Hallway, hallExit, PlayerSpriteAnimator25D.FacingDirection.SW));
            }
        }
        else if (_currentZone == ActiveZone.Street)
        {
            bool isRiding = motorcycle != null && motorcycle.IsRiding;
            if (streetMap != null)
            {
                if (!isRiding && CheckLocal(streetMap.StreetLobbyTriggerLocal, playerLocal, pressInteract))
                {
                    Vector2 hallElev = hallwayMap != null ? hallwayMap.ElevatorSpawnLocal : hallwayElevatorSpawnPx;
                    StartCoroutine(DoTransition(ActiveZone.Hallway, hallElev, PlayerSpriteAnimator25D.FacingDirection.SW));
                }
                else if (neighborhoodRoot != null && CheckRoadExit(streetMap.StreetLeftExitLocal, playerLocal))
                {
                    Vector2 nbSpawn = neighborhoodMap != null ? neighborhoodMap.NbRightSpawnLocal : neighborhoodSpawnPx;
                    StartCoroutine(DoTransition(ActiveZone.Neighborhood, nbSpawn, PlayerSpriteAnimator25D.FacingDirection.SW));
                }
                else if (gymStreetRoot != null && CheckRoadExit(streetMap.StreetRightExitLocal, playerLocal))
                {
                    Vector2 gsSpawn = gymStreetMap != null ? gymStreetMap.GymStLeftSpawnLocal : gymLeftSpawnPx;
                    StartCoroutine(DoTransition(ActiveZone.GymStreet, gsSpawn, PlayerSpriteAnimator25D.FacingDirection.NE));
                }
            }
            else if (!isRiding && CheckDoor(streetBounds, streetLobbyTriggerPx, playerLocal, pressInteract))
            {
                Vector2 hallElev = hallwayMap != null ? hallwayMap.ElevatorSpawnLocal : hallwayElevatorSpawnPx;
                StartCoroutine(DoTransition(ActiveZone.Hallway, hallElev, PlayerSpriteAnimator25D.FacingDirection.SW));
            }
            else if (neighborhoodRoot != null && CheckDoor(streetBounds, streetLeftExitPx, playerLocal, pressInteract))
            {
                Vector2 nbSpawn = neighborhoodMap != null ? neighborhoodMap.NbRightSpawnLocal : neighborhoodSpawnPx;
                StartCoroutine(DoTransition(ActiveZone.Neighborhood, nbSpawn, PlayerSpriteAnimator25D.FacingDirection.SW));
            }
            else if (gymStreetRoot != null && CheckDoor(streetBounds, streetRightExitPx, playerLocal, pressInteract))
            {
                Vector2 gsSpawn = gymStreetMap != null ? gymStreetMap.GymStLeftSpawnLocal : gymLeftSpawnPx;
                StartCoroutine(DoTransition(ActiveZone.GymStreet, gsSpawn, PlayerSpriteAnimator25D.FacingDirection.NE));
            }
        }
        else if (_currentZone == ActiveZone.GymStreet)
        {
            bool isRiding = motorcycle != null && motorcycle.IsRiding;
            if (gymStreetMap != null)
            {
                if (CheckRoadExit(gymStreetMap.GymStLeftExitLocal, playerLocal))
                {
                    Vector2 sSpawn = streetMap != null ? streetMap.StreetRightSpawnLocal : streetRightSpawnPx;
                    StartCoroutine(DoTransition(ActiveZone.Street, sSpawn, PlayerSpriteAnimator25D.FacingDirection.SW));
                }
                else if (parkRoot != null && CheckRoadExit(gymStreetMap.GymStRightExitLocal, playerLocal))
                {
                    Vector2 pSpawn = parkMap != null ? parkMap.ParkLeftSpawnLocal : parkLeftSpawnPx;
                    StartCoroutine(DoTransition(ActiveZone.Park, pSpawn, PlayerSpriteAnimator25D.FacingDirection.NE));
                }
                else if (!isRiding && gymInteriorRoot != null && CheckLocal(gymStreetMap.GymStDoorTriggerLocal, playerLocal, pressInteract))
                {
                    Vector2 gymSpawn = gymInteriorMap != null ? gymInteriorMap.ExitDoorSpawnLocal : gymInteriorSpawnPx;
                    StartCoroutine(DoTransition(ActiveZone.GymInterior, gymSpawn, PlayerSpriteAnimator25D.FacingDirection.SE));
                }
            }
            else if (CheckDoor(gymStreetBounds, gymLeftExitPx, playerLocal, pressInteract))
            {
                Vector2 sSpawn = streetMap != null ? streetMap.StreetRightSpawnLocal : streetRightSpawnPx;
                StartCoroutine(DoTransition(ActiveZone.Street, sSpawn, PlayerSpriteAnimator25D.FacingDirection.SW));
            }
            else if (parkRoot != null && CheckDoor(gymStreetBounds, gymRightExitPx, playerLocal, pressInteract))
            {
                Vector2 pSpawn = parkMap != null ? parkMap.ParkLeftSpawnLocal : parkLeftSpawnPx;
                StartCoroutine(DoTransition(ActiveZone.Park, pSpawn, PlayerSpriteAnimator25D.FacingDirection.NE));
            }
            else if (!isRiding && gymInteriorRoot != null && CheckDoor(gymStreetBounds, gymStreetDoorTriggerPx, playerLocal, pressInteract))
            {
                Vector2 gymSpawn = gymInteriorMap != null ? gymInteriorMap.ExitDoorSpawnLocal : gymInteriorSpawnPx;
                StartCoroutine(DoTransition(ActiveZone.GymInterior, gymSpawn, PlayerSpriteAnimator25D.FacingDirection.SE));
            }
        }
        else if (_currentZone == ActiveZone.Park)
        {
            if (parkMap != null)
            {
                if (CheckRoadExit(parkMap.ParkLeftExitLocal, playerLocal))
                {
                    Vector2 gsSpawn = gymStreetMap != null ? gymStreetMap.GymStRightSpawnLocal : gymRightSpawnPx;
                    StartCoroutine(DoTransition(ActiveZone.GymStreet, gsSpawn, PlayerSpriteAnimator25D.FacingDirection.SW));
                }
                else if (eastStreetRoot != null && CheckRoadExit(parkMap.ParkRightExitLocal, playerLocal))
                {
                    Vector2 eSpawn = eastStreetMap != null ? eastStreetMap.EastLeftSpawnLocal : eastLeftSpawnPx;
                    StartCoroutine(DoTransition(ActiveZone.EastStreet, eSpawn, PlayerSpriteAnimator25D.FacingDirection.NE));
                }
            }
            else if (CheckDoor(parkBounds, parkLeftExitPx, playerLocal, pressInteract))
            {
                Vector2 gsSpawn = gymStreetMap != null ? gymStreetMap.GymStRightSpawnLocal : gymRightSpawnPx;
                StartCoroutine(DoTransition(ActiveZone.GymStreet, gsSpawn, PlayerSpriteAnimator25D.FacingDirection.SW));
            }
            else if (eastStreetRoot != null && CheckDoor(parkBounds, parkRightExitPx, playerLocal, pressInteract))
            {
                Vector2 eSpawn = eastStreetMap != null ? eastStreetMap.EastLeftSpawnLocal : eastLeftSpawnPx;
                StartCoroutine(DoTransition(ActiveZone.EastStreet, eSpawn, PlayerSpriteAnimator25D.FacingDirection.NE));
            }
        }
        else if (_currentZone == ActiveZone.EastStreet)
        {
            bool isRiding = motorcycle != null && motorcycle.IsRiding;
            if (eastStreetMap != null)
            {
                if (CheckRoadExit(eastStreetMap.EastLeftExitLocal, playerLocal))
                {
                    Vector2 pSpawn = parkMap != null ? parkMap.ParkRightSpawnLocal : parkRightSpawnPx;
                    StartCoroutine(DoTransition(ActiveZone.Park, pSpawn, PlayerSpriteAnimator25D.FacingDirection.SW));
                }
                else if (!isRiding && companyOfficeRoot != null && CheckLocal(eastStreetMap.EastOfficeTriggerLocal, playerLocal, pressInteract))
                {
                    Vector2 offSpawn = companyOfficeMap != null ? companyOfficeMap.ExitDoorSpawnLocal : officeSpawnPx;
                    StartCoroutine(DoTransition(ActiveZone.CompanyOffice, offSpawn, PlayerSpriteAnimator25D.FacingDirection.SE));
                }
            }
            else if (CheckDoor(eastStreetBounds, eastLeftExitPx, playerLocal, pressInteract))
            {
                Vector2 pSpawn = parkMap != null ? parkMap.ParkRightSpawnLocal : parkRightSpawnPx;
                StartCoroutine(DoTransition(ActiveZone.Park, pSpawn, PlayerSpriteAnimator25D.FacingDirection.SW));
            }
            else if (!isRiding && companyOfficeRoot != null && CheckDoor(eastStreetBounds, eastOfficeTriggerPx, playerLocal, pressInteract))
            {
                Vector2 offSpawn = companyOfficeMap != null ? companyOfficeMap.ExitDoorSpawnLocal : officeSpawnPx;
                StartCoroutine(DoTransition(ActiveZone.CompanyOffice, offSpawn, PlayerSpriteAnimator25D.FacingDirection.SE));
            }
        }
        else if (_currentZone == ActiveZone.CompanyOffice)
        {
            if (companyOfficeMap != null)
            {
                float d = Vector2.Distance(playerLocal, companyOfficeMap.ExitDoorTriggerLocal);
                if (d <= 0.72f || (pressInteract && d <= 1.45f))
                {
                    Vector2 eSpawn = eastStreetMap != null ? eastStreetMap.EastOfficeSpawnLocal : eastOfficeSpawnPx;
                    StartCoroutine(DoTransition(ActiveZone.EastStreet, eSpawn, PlayerSpriteAnimator25D.FacingDirection.SW));
                }
            }
            else if (CheckDoor(companyOfficeBounds, officeExitTriggerPx, playerLocal, pressInteract))
            {
                Vector2 eSpawn = eastStreetMap != null ? eastStreetMap.EastOfficeSpawnLocal : eastOfficeSpawnPx;
                StartCoroutine(DoTransition(ActiveZone.EastStreet, eSpawn, PlayerSpriteAnimator25D.FacingDirection.SW));
            }
        }
        else if (_currentZone == ActiveZone.GymInterior)
        {
            if (gymInteriorMap != null)
            {
                float d = Vector2.Distance(playerLocal, gymInteriorMap.ExitDoorTriggerLocal);
                if (d <= 0.72f || (pressInteract && d <= 1.45f))
                {
                    Vector2 gsSpawn = gymStreetMap != null ? gymStreetMap.GymStDoorSpawnLocal : gymStreetDoorSpawnPx;
                    StartCoroutine(DoTransition(ActiveZone.GymStreet, gsSpawn, PlayerSpriteAnimator25D.FacingDirection.SE));
                }
            }
            else if (CheckDoor(gymInteriorBounds, gymInteriorExitPx, playerLocal, pressInteract))
            {
                Vector2 gsSpawn = gymStreetMap != null ? gymStreetMap.GymStDoorSpawnLocal : gymStreetDoorSpawnPx;
                StartCoroutine(DoTransition(ActiveZone.GymStreet, gsSpawn, PlayerSpriteAnimator25D.FacingDirection.SE));
            }
        }
        else if (_currentZone == ActiveZone.Neighborhood)
        {
            bool isRiding = motorcycle != null && motorcycle.IsRiding;
            if (neighborhoodMap != null)
            {
                if (CheckRoadExit(neighborhoodMap.NbRightExitLocal, playerLocal))
                {
                    Vector2 sSpawn = streetMap != null ? streetMap.StreetLeftSpawnLocal : streetLeftSpawnPx;
                    StartCoroutine(DoTransition(ActiveZone.Street, sSpawn, PlayerSpriteAnimator25D.FacingDirection.NE));
                }
                else if (!isRiding && goldShopRoot != null && CheckLocal(neighborhoodMap.NbGoldTriggerLocal, playerLocal, pressInteract))
                {
                    Vector2 gsSpawn = goldShopMap != null ? goldShopMap.GoldExitSpawnLocal : goldShopSpawnPx;
                    StartCoroutine(DoTransition(ActiveZone.GoldShop, gsSpawn, PlayerSpriteAnimator25D.FacingDirection.SE));
                }
                else if (!isRiding && groceryRoot != null && CheckLocal(neighborhoodMap.NbStoreTriggerLocal, playerLocal, pressInteract))
                {
                    Vector2 gSpawn = groceryMap != null ? groceryMap.ExitDoorSpawnLocal : grocerySpawnPx;
                    StartCoroutine(DoTransition(ActiveZone.GroceryStore, gSpawn, PlayerSpriteAnimator25D.FacingDirection.SE));
                }
            }
            else if (CheckDoor(neighborhoodBounds, neighborhoodExitPx, playerLocal, pressInteract))
            {
                Vector2 sSpawn = streetMap != null ? streetMap.StreetLeftSpawnLocal : streetLeftSpawnPx;
                StartCoroutine(DoTransition(ActiveZone.Street, sSpawn, PlayerSpriteAnimator25D.FacingDirection.NE));
            }
            else if (!isRiding && goldShopRoot != null && CheckDoor(neighborhoodBounds, neighborhoodGoldTriggerPx, playerLocal, pressInteract))
            {
                Vector2 gsSpawn = goldShopMap != null ? goldShopMap.GoldExitSpawnLocal : goldShopSpawnPx;
                StartCoroutine(DoTransition(ActiveZone.GoldShop, gsSpawn, PlayerSpriteAnimator25D.FacingDirection.SE));
            }
            else if (!isRiding && groceryRoot != null && CheckDoor(neighborhoodBounds, neighborhoodStoreTriggerPx, playerLocal, pressInteract))
            {
                Vector2 gSpawn = groceryMap != null ? groceryMap.ExitDoorSpawnLocal : grocerySpawnPx;
                StartCoroutine(DoTransition(ActiveZone.GroceryStore, gSpawn, PlayerSpriteAnimator25D.FacingDirection.SE));
            }
        }
        else if (_currentZone == ActiveZone.GoldShop)
        {
            bool trig = goldShopMap != null
                ? CheckLocal(goldShopMap.GoldExitTriggerLocal, playerLocal, pressInteract)
                : CheckDoor(goldShopBounds, goldShopExitTriggerPx, playerLocal, pressInteract);
            if (neighborhoodRoot != null && trig)
            {
                Vector2 nbSpawn = neighborhoodMap != null ? neighborhoodMap.NbGoldSpawnLocal : neighborhoodGoldSpawnPx;
                StartCoroutine(DoTransition(ActiveZone.Neighborhood, nbSpawn, PlayerSpriteAnimator25D.FacingDirection.SW));
            }
        }
        else if (_currentZone == ActiveZone.GroceryStore)
        {
            if (groceryMap != null)
            {
                float d = Vector2.Distance(playerLocal, groceryMap.ExitDoorTriggerLocal);
                if (d <= 0.72f || (pressInteract && d <= 1.45f))
                {
                    Vector2 nbSpawn = neighborhoodMap != null ? neighborhoodMap.NbStoreSpawnLocal : neighborhoodStoreSpawnPx;
                    StartCoroutine(DoTransition(ActiveZone.Neighborhood, nbSpawn, PlayerSpriteAnimator25D.FacingDirection.SW));
                }
            }
            else if (CheckDoor(groceryBounds, groceryExitTriggerPx, playerLocal, pressInteract))
            {
                Vector2 nbSpawn = neighborhoodMap != null ? neighborhoodMap.NbStoreSpawnLocal : neighborhoodStoreSpawnPx;
                StartCoroutine(DoTransition(ActiveZone.Neighborhood, nbSpawn, PlayerSpriteAnimator25D.FacingDirection.SW));
            }
        }
    }

    private bool IsNearAnyInteractable(Vector2 playerLocal)
    {
        Transform parent = playerMover != null ? playerMover.transform.parent : null;
        if (parent == null) return false;
        MonoBehaviour[] behaviours = parent.GetComponentsInChildren<MonoBehaviour>(false);
        for (int i = 0; i < behaviours.Length; i++)
        {
            MonoBehaviour b = behaviours[i];
            if (b == null) continue;
            float radius = 0f;
            if (b is TeleportPillar25D tp) radius = tp.InteractRadius + 0.15f;
            else if (b is NeighborNPC25D || b is ShopNPC25D || b is GoldShopNPC25D ||
                     b is BlacksmithNPC25D || b is FarmerNPC25D || b is CompanionNPC25D ||
                     b is FollowNPC25D || b is GymPatrolNPC25D || b is CaveExpMerchantNPC25D ||
                     b is CityGuardCaptainNPC25D || b is ArenaLeaderRebeccaNPC25D || b is DemonRealmPortal25D || b is KnifePickup25D)
                radius = 1.25f;
            else continue;

            Vector2 bp = new Vector2(b.transform.localPosition.x, b.transform.localPosition.y);
            if (Vector2.Distance(playerLocal, bp) <= radius) return true;
        }
        return false;
    }

    private bool CheckLocal(Vector2 triggerLocal, Vector2 playerLocal, bool pressInteract)
    {
        float dist = Vector2.Distance(playerLocal, triggerLocal);
        return dist <= 0.60f || (pressInteract && dist <= 0.95f);
    }

    private bool CheckRoadExit(Vector2 triggerLocal, Vector2 playerLocal)
    {
        return Vector2.Distance(playerLocal, triggerLocal) <= 0.90f;
    }

    private bool CheckDoor(ApartmentWalkBounds25D bounds, Vector2 triggerPx, Vector2 playerLocal, bool pressInteract)
    {
        if (bounds == null) return false;
        Vector3 trig = bounds.PixelToLocal(triggerPx.x, triggerPx.y);
        float dist = Vector2.Distance(playerLocal, new Vector2(trig.x, trig.y));
        return dist <= triggerRadius || (pressInteract && dist <= triggerRadius * 2.1f);
    }

    public void GoToFantasiaForest()
    {
        if (_isTransitioning || fantasiaForestRoot == null) return;
        Vector2 spawn = fantasiaForestMap != null ? fantasiaForestMap.SpawnLocalPosition : Vector2.zero;
        StartCoroutine(DoTransition(ActiveZone.FantasiaForest, spawn, PlayerSpriteAnimator25D.FacingDirection.SE));
    }

    public void GoToDemonRealm()
    {
        if (_isTransitioning || fantasiaDemonRealmRoot == null) return;
        Vector2 spawn = fantasiaDemonRealmMap != null ? fantasiaDemonRealmMap.SpawnLocalPosition : Vector2.zero;
        _fadeColor = new Color(0.18f, 0.02f, 0.08f, 1f);
        StartCoroutine(DoDemonTransitionRoutine(ActiveZone.FantasiaDemonRealm, spawn, PlayerSpriteAnimator25D.FacingDirection.SE));
    }

    public void ReturnFromDemonRealmToForest()
    {
        if (_isTransitioning || fantasiaForestRoot == null) return;
        Vector2 ret = fantasiaForestMap != null ? fantasiaForestMap.GridToLocal(6.0f, 6.0f) : Vector2.zero;
        _fadeColor = new Color(0.18f, 0.02f, 0.08f, 1f);
        StartCoroutine(DoDemonTransitionRoutine(ActiveZone.FantasiaForest, ret, PlayerSpriteAnimator25D.FacingDirection.SE));
    }

    private IEnumerator DoDemonTransitionRoutine(ActiveZone targetZone, Vector2 pos, PlayerSpriteAnimator25D.FacingDirection facing)
    {
        yield return StartCoroutine(DoTransition(targetZone, pos, facing));
        _fadeColor = Color.black;
    }

    public void ReturnFromFantasiaToStreet()
    {
        if (_isTransitioning || streetRoot == null) return;
        Vector2 ret = streetMap != null ? streetMap.StreetFantasiaReturnLocal : streetReturnFromFantasiaPx;
        StartCoroutine(DoTransition(ActiveZone.Street, ret, PlayerSpriteAnimator25D.FacingDirection.SW));
    }

    /// <summary>
    /// Warps the player to any Teleport Pillar waypoint (same-zone or cross-zone)
    /// with a brief glowing cyan magic flash fade.
    /// </summary>
    public void TeleportTo(
        ActiveZone targetZone,
        Vector2 targetLocalPos,
        PlayerSpriteAnimator25D.FacingDirection facing,
        string destinationLabel = null)
    {
        if (_isTransitioning || playerMover == null) return;
        if (IsMotorcycleRiding)
        {
            GameHUD25D activeHud = FindAnyObjectByType<GameHUD25D>();
            if (activeHud != null) activeHud.ShowToast("Hãy xuống xe trước khi dùng Trụ dịch chuyển!");
            return;
        }
        StartCoroutine(DoTeleportRoutine(targetZone, targetLocalPos, facing, destinationLabel));
    }

    private IEnumerator DoTeleportRoutine(
        ActiveZone targetZone,
        Vector2 targetLocalPos,
        PlayerSpriteAnimator25D.FacingDirection facing,
        string destinationLabel)
    {
        _fadeColor = new Color(0.62f, 0.94f, 1.0f, 1f);
        yield return StartCoroutine(DoTransition(targetZone, targetLocalPos, facing));
        _fadeColor = Color.black;
        if (!string.IsNullOrEmpty(destinationLabel))
        {
            GameHUD25D activeHud = FindAnyObjectByType<GameHUD25D>();
            if (activeHud != null) activeHud.ShowToast($"Đã dịch chuyển tới {destinationLabel}!");
        }
    }

    public void ApplyLoadedZone(ActiveZone targetZone, Vector2 localPos, PlayerSpriteAnimator25D.FacingDirection facing, bool relocateCompanions = true)
    {
        StopAllCoroutines();
        _isTransitioning = false;
        _isRespawning = false;
        _fadeAlpha = 0f;
        _deathBannerAlpha = 0f;
        _fadeColor = Color.black;
        SwapToZoneImmediate(targetZone, localPos, facing, relocateCompanions);
        _cooldownTimer = cooldownAfterSpawn;
        if (playerMover != null) playerMover.enabled = true;
    }

    private void SwapToZoneImmediate(ActiveZone targetZone, Vector2 spawnPx, PlayerSpriteAnimator25D.FacingDirection facing, bool relocateCompanions = true)
    {
        // Swap zone
        _currentZone = targetZone;
        if (houseRoot != null) houseRoot.SetActive(targetZone == ActiveZone.MainHouse);
        if (hallwayRoot != null) hallwayRoot.SetActive(targetZone == ActiveZone.Hallway);
        if (rooftopRoot != null) rooftopRoot.SetActive(targetZone == ActiveZone.Rooftop);
        if (streetRoot != null) streetRoot.SetActive(targetZone == ActiveZone.Street);
        if (neighborhoodRoot != null) neighborhoodRoot.SetActive(targetZone == ActiveZone.Neighborhood);
        if (groceryRoot != null) groceryRoot.SetActive(targetZone == ActiveZone.GroceryStore);
        if (gymStreetRoot != null) gymStreetRoot.SetActive(targetZone == ActiveZone.GymStreet);
        if (gymInteriorRoot != null) gymInteriorRoot.SetActive(targetZone == ActiveZone.GymInterior);
        if (parkRoot != null) parkRoot.SetActive(targetZone == ActiveZone.Park);
        if (eastStreetRoot != null) eastStreetRoot.SetActive(targetZone == ActiveZone.EastStreet);
        if (companyOfficeRoot != null) companyOfficeRoot.SetActive(targetZone == ActiveZone.CompanyOffice);
        if (fantasiaForestRoot != null) fantasiaForestRoot.SetActive(targetZone == ActiveZone.FantasiaForest);
        if (fantasiaHouseRoot != null) fantasiaHouseRoot.SetActive(targetZone == ActiveZone.FantasiaHouse);
        if (goldShopRoot != null) goldShopRoot.SetActive(targetZone == ActiveZone.GoldShop);
        if (fantasiaCaveRoot != null) fantasiaCaveRoot.SetActive(targetZone == ActiveZone.FantasiaCave);
        if (fantasiaCityRoot != null) fantasiaCityRoot.SetActive(targetZone == ActiveZone.FantasiaCity);
        if (fantasiaCastleRoot != null) fantasiaCastleRoot.SetActive(targetZone == ActiveZone.FantasiaCastle);
        if (fantasiaArenaRoot != null) fantasiaArenaRoot.SetActive(targetZone == ActiveZone.FantasiaArena);
        if (fantasiaDemonRealmRoot != null) fantasiaDemonRealmRoot.SetActive(targetZone == ActiveZone.FantasiaDemonRealm);

        Transform targetParent;
        ApartmentWalkBounds25D targetBounds;
        float targetScale;
        switch (targetZone)
        {
            case ActiveZone.Hallway:
                targetParent = hallwayRoot != null ? hallwayRoot.transform : null;
                targetBounds = hallwayMap != null ? null : hallwayBounds;
                targetScale = hallwayMap != null ? 0.66f : hallwayPlayerScale;
                break;
            case ActiveZone.Rooftop:
                targetParent = rooftopRoot != null ? rooftopRoot.transform : null;
                targetBounds = rooftopMap != null ? null : rooftopBounds;
                targetScale = rooftopMap != null ? 0.64f : rooftopPlayerScale;
                break;
            case ActiveZone.Street:
                targetParent = streetRoot != null ? streetRoot.transform : null;
                targetBounds = streetMap != null ? null : streetBounds;
                targetScale = streetMap != null ? 0.56f : streetPlayerScale;
                break;
            case ActiveZone.Neighborhood:
                targetParent = neighborhoodRoot != null ? neighborhoodRoot.transform : null;
                targetBounds = neighborhoodMap != null ? null : neighborhoodBounds;
                targetScale = neighborhoodMap != null ? 0.56f : neighborhoodPlayerScale;
                break;
            case ActiveZone.GroceryStore:
                targetParent = groceryRoot != null ? groceryRoot.transform : null;
                targetBounds = groceryMap != null ? null : groceryBounds;
                targetScale = groceryMap != null ? 0.66f : groceryPlayerScale;
                break;
            case ActiveZone.GymStreet:
                targetParent = gymStreetRoot != null ? gymStreetRoot.transform : null;
                targetBounds = gymStreetMap != null ? null : gymStreetBounds;
                targetScale = gymStreetMap != null ? 0.56f : gymStreetPlayerScale;
                break;
            case ActiveZone.GymInterior:
                targetParent = gymInteriorRoot != null ? gymInteriorRoot.transform : null;
                targetBounds = gymInteriorMap != null ? null : gymInteriorBounds;
                targetScale = gymInteriorMap != null ? 0.60f : gymInteriorPlayerScale;
                break;
            case ActiveZone.Park:
                targetParent = parkRoot != null ? parkRoot.transform : null;
                targetBounds = parkMap != null ? null : parkBounds;
                targetScale = parkMap != null ? 0.56f : parkPlayerScale;
                break;
            case ActiveZone.EastStreet:
                targetParent = eastStreetRoot != null ? eastStreetRoot.transform : null;
                targetBounds = eastStreetMap != null ? null : eastStreetBounds;
                targetScale = eastStreetMap != null ? 0.56f : eastStreetPlayerScale;
                break;
            case ActiveZone.CompanyOffice:
                targetParent = companyOfficeRoot != null ? companyOfficeRoot.transform : null;
                targetBounds = companyOfficeMap != null ? null : companyOfficeBounds;
                targetScale = companyOfficeMap != null ? 0.58f : companyOfficePlayerScale;
                break;
            case ActiveZone.FantasiaForest:
                targetParent = fantasiaForestRoot != null ? fantasiaForestRoot.transform : null;
                targetBounds = null;
                targetScale = fantasiaPlayerScale;
                break;
            case ActiveZone.FantasiaHouse:
                targetParent = fantasiaHouseRoot != null ? fantasiaHouseRoot.transform : null;
                targetBounds = fantasiaHouseMap != null ? null : fantasiaHouseBounds;
                targetScale = fantasiaHouseMap != null ? 0.66f : fantasiaHousePlayerScale;
                break;
            case ActiveZone.GoldShop:
                targetParent = goldShopRoot != null ? goldShopRoot.transform : null;
                targetBounds = goldShopMap != null ? null : goldShopBounds;
                targetScale = goldShopMap != null ? 0.64f : goldShopPlayerScale;
                break;
            case ActiveZone.FantasiaCave:
                targetParent = fantasiaCaveRoot != null ? fantasiaCaveRoot.transform : null;
                targetBounds = null;
                targetScale = fantasiaPlayerScale;
                break;
            case ActiveZone.FantasiaCity:
                targetParent = fantasiaCityRoot != null ? fantasiaCityRoot.transform : null;
                targetBounds = null;
                targetScale = fantasiaPlayerScale;
                break;
            case ActiveZone.FantasiaCastle:
                targetParent = fantasiaCastleRoot != null ? fantasiaCastleRoot.transform : null;
                targetBounds = null;
                targetScale = castlePlayerScale;
                break;
            case ActiveZone.FantasiaArena:
                targetParent = fantasiaArenaRoot != null ? fantasiaArenaRoot.transform : null;
                targetBounds = null;
                targetScale = fantasiaPlayerScale;
                break;
            case ActiveZone.FantasiaDemonRealm:
                targetParent = fantasiaDemonRealmRoot != null ? fantasiaDemonRealmRoot.transform : null;
                targetBounds = null;
                targetScale = fantasiaPlayerScale;
                break;
            default:
                targetParent = houseRoot != null ? houseRoot.transform : null;
                targetBounds = mainHouseMap != null ? null : houseBounds;
                targetScale = housePlayerScale;
                break;
        }

        if (targetParent != null)
        {
            playerMover.transform.SetParent(targetParent, false);
        }
        bool useMainHouseTileMap = targetZone == ActiveZone.MainHouse && mainHouseMap != null;
        bool useHallwayTileMap = targetZone == ActiveZone.Hallway && hallwayMap != null;
        bool useGymTileMap = targetZone == ActiveZone.GymInterior && gymInteriorMap != null;
        bool useOfficeTileMap = targetZone == ActiveZone.CompanyOffice && companyOfficeMap != null;
        bool useGroceryTileMap = targetZone == ActiveZone.GroceryStore && groceryMap != null;
        bool useFantasiaHouseTileMap = targetZone == ActiveZone.FantasiaHouse && fantasiaHouseMap != null;
        bool useCastleTileMap = targetZone == ActiveZone.FantasiaCastle && fantasiaCastleMap != null;
        ModularCityMap25D targetCityMap = targetZone == ActiveZone.GoldShop ? goldShopMap
            : (targetZone == ActiveZone.Rooftop ? rooftopMap
                : (targetZone == ActiveZone.Street ? streetMap
                    : (targetZone == ActiveZone.Neighborhood ? neighborhoodMap
                        : (targetZone == ActiveZone.GymStreet ? gymStreetMap
                            : (targetZone == ActiveZone.Park ? parkMap
                                : (targetZone == ActiveZone.EastStreet ? eastStreetMap : null))))));
        bool useLocalFollowMap = targetZone == ActiveZone.FantasiaForest || targetZone == ActiveZone.FantasiaCave || targetZone == ActiveZone.FantasiaCity || targetZone == ActiveZone.FantasiaArena || targetZone == ActiveZone.FantasiaDemonRealm
            || useMainHouseTileMap || useHallwayTileMap || useGymTileMap || useOfficeTileMap || useGroceryTileMap
            || useFantasiaHouseTileMap || useCastleTileMap || targetCityMap != null;
        if (useLocalFollowMap)
        {
            playerMover.transform.localPosition = new Vector3(spawnPx.x, spawnPx.y, 0f);
            if (cameraFollow != null)
            {
                cameraFollow.Target = playerMover.transform;
                cameraFollow.OrthographicSize = useMainHouseTileMap ? mainHouseCameraOrthoSize
                    : (useHallwayTileMap ? hallwayCameraOrthoSize
                        : (useGymTileMap ? gymCameraOrthoSize
                            : (useOfficeTileMap ? officeCameraOrthoSize
                                : (useGroceryTileMap ? groceryCameraOrthoSize
                                    : (useFantasiaHouseTileMap ? goldShopCameraOrthoSize
                                        : (useCastleTileMap ? castleCameraOrthoSize
                                            : (targetZone == ActiveZone.GoldShop ? goldShopCameraOrthoSize
                                                : (targetZone == ActiveZone.Rooftop ? rooftopCameraOrthoSize
                                                    : (targetZone == ActiveZone.Park ? parkCameraOrthoSize
                                                        : (targetCityMap != null ? cityCameraOrthoSize : fantasiaCameraOrthoSize))))))))));
                cameraFollow.SmoothTime = (useMainHouseTileMap || useHallwayTileMap || useGymTileMap || useOfficeTileMap || useGroceryTileMap || useFantasiaHouseTileMap || useCastleTileMap || targetCityMap != null)
                    ? mainHouseCameraSmoothTime
                    : fantasiaCameraSmoothTime;
                cameraFollow.ApplyViewNow();
            }
        }
        else
        {
            if (targetBounds != null)
            {
                playerMover.transform.localPosition = targetBounds.PixelToLocal(spawnPx.x, spawnPx.y);
            }
            if (cameraFollow != null && _defaultCameraTarget != null)
            {
                cameraFollow.Target = _defaultCameraTarget;
                cameraFollow.OrthographicSize = _defaultCameraOrthoSize;
                cameraFollow.SmoothTime = _defaultCameraSmoothTime;
                cameraFollow.ApplyViewNow();
            }
        }
        playerMover.transform.localRotation = Quaternion.identity;
        playerMover.transform.localScale = Vector3.one * targetScale;
        playerMover.SetWalkBounds(targetBounds);
        playerMover.SetHouseTileMap(useMainHouseTileMap ? mainHouseMap : null);
        playerMover.SetHallwayTileMap(useHallwayTileMap ? hallwayMap : null);
        playerMover.SetGymTileMap(useGymTileMap ? gymInteriorMap : null);
        playerMover.SetOfficeTileMap(useOfficeTileMap ? companyOfficeMap : null);
        playerMover.SetGroceryTileMap(useGroceryTileMap ? groceryMap : null);
        playerMover.SetCityTileMap(targetCityMap);
        playerMover.SetFantasiaHouseTileMap(useFantasiaHouseTileMap ? fantasiaHouseMap : null);
        playerMover.SetCastleTileMap(useCastleTileMap ? fantasiaCastleMap : null);
        playerMover.SetCaveTileMap(targetZone == ActiveZone.FantasiaCave ? fantasiaCaveMap : null);
        playerMover.SetDemonRealmTileMap(targetZone == ActiveZone.FantasiaDemonRealm ? fantasiaDemonRealmMap : null);
        playerMover.UpdatePlaneDepthSort();

        if (playerAnimator != null)
        {
            playerAnimator.SetFacing(facing);
        }

        // Bring actively following Fantasia companions (e.g. Arena Champion, Boudica, Minotaur, Goblin Slayer)
        // seamlessly across all outdoor/dungeon Fantasia zones!
        bool isFantasiaCombatZone = targetZone == ActiveZone.FantasiaForest ||
                                    targetZone == ActiveZone.FantasiaCity ||
                                    targetZone == ActiveZone.FantasiaCastle ||
                                    targetZone == ActiveZone.FantasiaArena ||
                                    targetZone == ActiveZone.FantasiaCave ||
                                    targetZone == ActiveZone.FantasiaDemonRealm;
        if (relocateCompanions && isFantasiaCombatZone && targetParent != null)
        {
            CompanionNPC25D[] allCompanions = FindObjectsByType<CompanionNPC25D>(FindObjectsInactive.Include);
            Vector2[] fanOffsets =
            {
                new Vector2(-0.78f, -0.32f),
                new Vector2( 0.78f, -0.32f),
                new Vector2(-0.78f,  0.38f),
                new Vector2( 0.78f,  0.38f),
            };
            int followIdx = 0;
            for (int i = 0; i < allCompanions.Length; i++)
            {
                CompanionNPC25D comp = allCompanions[i];
                if (comp == null || !comp.IsActivelyFollowing) continue;
                Vector2 off = fanOffsets[followIdx % fanOffsets.Length];
                followIdx++;
                Vector2 arrival = new Vector2(playerMover.transform.localPosition.x, playerMover.transform.localPosition.y) + off;
                comp.RelocateToZone(targetParent, arrival);
            }
        }

        // Bring the motorcycle seamlessly across Neighborhood <-> Street <-> GymStreet <-> Park <-> EastStreet when mounted!
        if (motorcycle != null && motorcycle.IsRiding &&
            (targetZone == ActiveZone.Street || targetZone == ActiveZone.Neighborhood ||
             targetZone == ActiveZone.GymStreet || targetZone == ActiveZone.Park ||
             targetZone == ActiveZone.EastStreet))
        {
            float bikeScale = targetCityMap != null
                ? 0.40f
                : (targetZone == ActiveZone.Neighborhood
                    ? neighborhoodBikeScale
                    : ((targetZone == ActiveZone.Park || targetZone == ActiveZone.EastStreet)
                        ? (targetZone == ActiveZone.Park ? parkBikeScale : eastStreetBikeScale)
                        : (targetZone == ActiveZone.GymStreet ? gymStreetBikeScale : streetBikeScale)));
            motorcycle.MoveWithPlayerToZone(targetParent, targetBounds, bikeScale, facing, targetCityMap);
        }

        OnZoneEntered?.Invoke(targetZone);
    }

    private IEnumerator DoTransition(ActiveZone targetZone, Vector2 spawnPx, PlayerSpriteAnimator25D.FacingDirection facing)
    {
        _isTransitioning = true;
        playerMover.enabled = false;

        // Fade out (skip extra wait if already fully faded by respawn screen)
        float t = 0f;
        if (_fadeAlpha < 0.99f)
        {
            while (t < fadeDuration)
            {
                t += Time.deltaTime;
                _fadeAlpha = Mathf.Clamp01(t / fadeDuration);
                yield return null;
            }
        }
        _fadeAlpha = 1f;

        SwapToZoneImmediate(targetZone, spawnPx, facing, true);

        // Fade in
        t = 0f;
        while (t < fadeDuration)
        {
            t += Time.deltaTime;
            _fadeAlpha = 1f - Mathf.Clamp01(t / fadeDuration);
            yield return null;
        }
        _fadeAlpha = 0f;

        _cooldownTimer = cooldownAfterSpawn;
        playerMover.enabled = true;
        _isTransitioning = false;
    }

    private void OnGUI()
    {
        if (_fadeAlpha <= 0.001f || _fadeTex == null)
        {
            return;
        }
        Color prev = GUI.color;
        GUI.color = new Color(_fadeColor.r, _fadeColor.g, _fadeColor.b, _fadeAlpha);
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _fadeTex);
        GUI.color = prev;

        if (_deathBannerAlpha > 0.01f)
        {
            if (_deathTitleStyle == null)
            {
                _deathTitleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 36,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                _deathSubStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 18,
                    alignment = TextAnchor.MiddleCenter
                };
            }
            _deathTitleStyle.normal.textColor = new Color(1f, 0.34f, 0.30f, _deathBannerAlpha);
            _deathSubStyle.normal.textColor = new Color(0.95f, 0.90f, 0.86f, _deathBannerAlpha);
            float cy = Screen.height * 0.5f;
            GUI.Label(new Rect(0f, cy - 42f, Screen.width, 48f), "BẠN ĐÃ GỤC NGÃ", _deathTitleStyle);
            GUI.Label(new Rect(0f, cy + 12f, Screen.width, 30f), "Đang hồi sinh về điểm xuất phát...", _deathSubStyle);
        }
    }
}
