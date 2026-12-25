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
        FantasiaCave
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
    [SerializeField] private GameObject goldShopRoot;
    [SerializeField] private ApartmentWalkBounds25D goldShopBounds;
    [SerializeField] private GameObject fantasiaCaveRoot;
    [SerializeField] private FantasiaCaveMap25D fantasiaCaveMap;
    [SerializeField] private FantasiaForestMap25D fantasiaForestMap;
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
    [SerializeField] private float fantasiaHousePlayerScale = 0.92f;
    [SerializeField] private float goldShopPlayerScale = 0.66f;
    [SerializeField] private Vector2 neighborhoodGoldTriggerPx = new Vector2(355f, 434f);
    [SerializeField] private Vector2 neighborhoodGoldSpawnPx = new Vector2(328f, 466f);
    [SerializeField] private Vector2 goldShopExitTriggerPx = new Vector2(335f, 488f);
    [SerializeField] private Vector2 goldShopSpawnPx = new Vector2(412f, 512f);
    [SerializeField] private Vector2 fantasiaHouseExitPx = new Vector2(392f, 434f);
    [SerializeField] private Vector2 fantasiaHouseSpawnPx = new Vector2(452f, 468f);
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
    public bool IsInFantasia => _currentZone == ActiveZone.FantasiaForest || _currentZone == ActiveZone.FantasiaHouse || _currentZone == ActiveZone.FantasiaCave;
    public string CurrentZoneLabel
    {
        get
        {
            switch (_currentZone)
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
                default: return "Trong nhà";
            }
        }
    }
    private bool _isTransitioning;
    private float _cooldownTimer;
    private float _fadeAlpha;
    private Texture2D _fadeTex;
    private Transform _defaultCameraTarget;
    private float _defaultCameraOrthoSize = 3.95f;
    private float _defaultCameraSmoothTime;

    private void Awake()
    {
        _fadeTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        _fadeTex.SetPixel(0, 0, Color.black);
        _fadeTex.Apply();

        if (cameraFollow == null && Camera.main != null)
        {
            cameraFollow = Camera.main.GetComponent<CameraFollow25D>();
        }
        if (cameraFollow != null)
        {
            _defaultCameraTarget = cameraFollow.Target;
            _defaultCameraOrthoSize = cameraFollow.OrthographicSize;
            _defaultCameraSmoothTime = cameraFollow.SmoothTime;
        }

        if (fantasiaCaveRoot != null && fantasiaCaveRoot.activeSelf)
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
        if (_fadeTex != null)
        {
            Destroy(_fadeTex);
        }
    }

    private void Update()
    {
        if (_isTransitioning || playerMover == null)
        {
            return;
        }

        if (_cooldownTimer > 0f)
        {
            _cooldownTimer -= Time.deltaTime;
            return;
        }

        bool pressInteract = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
        Vector2 playerLocal = new Vector2(playerMover.transform.localPosition.x, playerMover.transform.localPosition.y);

        if (_currentZone == ActiveZone.FantasiaForest)
        {
            if (fantasiaHouseRoot != null && fantasiaForestMap != null)
            {
                float doorDist = Vector2.Distance(playerLocal, fantasiaForestMap.CottageDoorLocalPosition);
                if (doorDist <= 0.72f || (pressInteract && doorDist <= 1.25f))
                {
                    StartCoroutine(DoTransition(ActiveZone.FantasiaHouse, fantasiaHouseSpawnPx, PlayerSpriteAnimator25D.FacingDirection.NE));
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
            if (fantasiaForestRoot != null && CheckDoor(fantasiaHouseBounds, fantasiaHouseExitPx, playerLocal, pressInteract))
            {
                Vector2 outPos = fantasiaForestMap != null ? fantasiaForestMap.CottageExitSpawnLocalPosition : Vector2.zero;
                StartCoroutine(DoTransition(ActiveZone.FantasiaForest, outPos, PlayerSpriteAnimator25D.FacingDirection.SW));
            }
        }
        else if (_currentZone == ActiveZone.MainHouse)
        {
            if (CheckDoor(houseBounds, houseDoorTriggerPx, playerLocal, pressInteract))
            {
                StartCoroutine(DoTransition(ActiveZone.Hallway, hallwaySpawnPx, PlayerSpriteAnimator25D.FacingDirection.SW));
            }
        }
        else if (_currentZone == ActiveZone.Hallway)
        {
            if (CheckDoor(hallwayBounds, hallwayDoorTriggerPx, playerLocal, pressInteract))
            {
                StartCoroutine(DoTransition(ActiveZone.MainHouse, houseSpawnPx, PlayerSpriteAnimator25D.FacingDirection.SE));
            }
            else if (rooftopRoot != null && CheckDoor(hallwayBounds, hallwayExitTriggerPx, playerLocal, pressInteract))
            {
                StartCoroutine(DoTransition(ActiveZone.Rooftop, rooftopSpawnPx, PlayerSpriteAnimator25D.FacingDirection.SW));
            }
            else if (streetRoot != null && CheckDoor(hallwayBounds, hallwayElevatorTriggerPx, playerLocal, pressInteract))
            {
                StartCoroutine(DoTransition(ActiveZone.Street, streetLobbySpawnPx, PlayerSpriteAnimator25D.FacingDirection.SE));
            }
        }
        else if (_currentZone == ActiveZone.Rooftop)
        {
            if (CheckDoor(rooftopBounds, rooftopDoorTriggerPx, playerLocal, pressInteract))
            {
                StartCoroutine(DoTransition(ActiveZone.Hallway, hallwayExitSpawnPx, PlayerSpriteAnimator25D.FacingDirection.SW));
            }
        }
        else if (_currentZone == ActiveZone.Street)
        {
            bool isRiding = motorcycle != null && motorcycle.IsRiding;
            if (!isRiding && CheckDoor(streetBounds, streetLobbyTriggerPx, playerLocal, pressInteract))
            {
                StartCoroutine(DoTransition(ActiveZone.Hallway, hallwayElevatorSpawnPx, PlayerSpriteAnimator25D.FacingDirection.SW));
            }
            else if (neighborhoodRoot != null && CheckDoor(streetBounds, streetLeftExitPx, playerLocal, pressInteract))
            {
                StartCoroutine(DoTransition(ActiveZone.Neighborhood, neighborhoodSpawnPx, PlayerSpriteAnimator25D.FacingDirection.SW));
            }
            else if (gymStreetRoot != null && CheckDoor(streetBounds, streetRightExitPx, playerLocal, pressInteract))
            {
                StartCoroutine(DoTransition(ActiveZone.GymStreet, gymLeftSpawnPx, PlayerSpriteAnimator25D.FacingDirection.NE));
            }
        }
        else if (_currentZone == ActiveZone.GymStreet)
        {
            bool isRiding = motorcycle != null && motorcycle.IsRiding;
            if (CheckDoor(gymStreetBounds, gymLeftExitPx, playerLocal, pressInteract))
            {
                StartCoroutine(DoTransition(ActiveZone.Street, streetRightSpawnPx, PlayerSpriteAnimator25D.FacingDirection.SW));
            }
            else if (parkRoot != null && CheckDoor(gymStreetBounds, gymRightExitPx, playerLocal, pressInteract))
            {
                StartCoroutine(DoTransition(ActiveZone.Park, parkLeftSpawnPx, PlayerSpriteAnimator25D.FacingDirection.NE));
            }
            else if (!isRiding && gymInteriorRoot != null && CheckDoor(gymStreetBounds, gymStreetDoorTriggerPx, playerLocal, pressInteract))
            {
                StartCoroutine(DoTransition(ActiveZone.GymInterior, gymInteriorSpawnPx, PlayerSpriteAnimator25D.FacingDirection.NW));
            }
        }
        else if (_currentZone == ActiveZone.Park)
        {
            if (CheckDoor(parkBounds, parkLeftExitPx, playerLocal, pressInteract))
            {
                StartCoroutine(DoTransition(ActiveZone.GymStreet, gymRightSpawnPx, PlayerSpriteAnimator25D.FacingDirection.SW));
            }
            else if (eastStreetRoot != null && CheckDoor(parkBounds, parkRightExitPx, playerLocal, pressInteract))
            {
                StartCoroutine(DoTransition(ActiveZone.EastStreet, eastLeftSpawnPx, PlayerSpriteAnimator25D.FacingDirection.NE));
            }
        }
        else if (_currentZone == ActiveZone.EastStreet)
        {
            bool isRiding = motorcycle != null && motorcycle.IsRiding;
            if (CheckDoor(eastStreetBounds, eastLeftExitPx, playerLocal, pressInteract))
            {
                StartCoroutine(DoTransition(ActiveZone.Park, parkRightSpawnPx, PlayerSpriteAnimator25D.FacingDirection.SW));
            }
            else if (!isRiding && companyOfficeRoot != null && CheckDoor(eastStreetBounds, eastOfficeTriggerPx, playerLocal, pressInteract))
            {
                StartCoroutine(DoTransition(ActiveZone.CompanyOffice, officeSpawnPx, PlayerSpriteAnimator25D.FacingDirection.NE));
            }
        }
        else if (_currentZone == ActiveZone.CompanyOffice)
        {
            if (CheckDoor(companyOfficeBounds, officeExitTriggerPx, playerLocal, pressInteract))
            {
                StartCoroutine(DoTransition(ActiveZone.EastStreet, eastOfficeSpawnPx, PlayerSpriteAnimator25D.FacingDirection.SW));
            }
        }
        else if (_currentZone == ActiveZone.GymInterior)
        {
            if (CheckDoor(gymInteriorBounds, gymInteriorExitPx, playerLocal, pressInteract))
            {
                StartCoroutine(DoTransition(ActiveZone.GymStreet, gymStreetDoorSpawnPx, PlayerSpriteAnimator25D.FacingDirection.SE));
            }
        }
        else if (_currentZone == ActiveZone.Neighborhood)
        {
            bool isRiding = motorcycle != null && motorcycle.IsRiding;
            if (CheckDoor(neighborhoodBounds, neighborhoodExitPx, playerLocal, pressInteract))
            {
                StartCoroutine(DoTransition(ActiveZone.Street, streetLeftSpawnPx, PlayerSpriteAnimator25D.FacingDirection.NE));
            }
            else if (!isRiding && goldShopRoot != null && CheckDoor(neighborhoodBounds, neighborhoodGoldTriggerPx, playerLocal, pressInteract))
            {
                StartCoroutine(DoTransition(ActiveZone.GoldShop, goldShopSpawnPx, PlayerSpriteAnimator25D.FacingDirection.NE));
            }
            else if (!isRiding && groceryRoot != null && CheckDoor(neighborhoodBounds, neighborhoodStoreTriggerPx, playerLocal, pressInteract))
            {
                StartCoroutine(DoTransition(ActiveZone.GroceryStore, grocerySpawnPx, PlayerSpriteAnimator25D.FacingDirection.NE));
            }
        }
        else if (_currentZone == ActiveZone.GoldShop)
        {
            if (neighborhoodRoot != null && CheckDoor(goldShopBounds, goldShopExitTriggerPx, playerLocal, pressInteract))
            {
                StartCoroutine(DoTransition(ActiveZone.Neighborhood, neighborhoodGoldSpawnPx, PlayerSpriteAnimator25D.FacingDirection.SW));
            }
        }
        else if (_currentZone == ActiveZone.GroceryStore)
        {
            if (CheckDoor(groceryBounds, groceryExitTriggerPx, playerLocal, pressInteract))
            {
                StartCoroutine(DoTransition(ActiveZone.Neighborhood, neighborhoodStoreSpawnPx, PlayerSpriteAnimator25D.FacingDirection.SW));
            }
        }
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

    public void ReturnFromFantasiaToStreet()
    {
        if (_isTransitioning || streetRoot == null) return;
        StartCoroutine(DoTransition(ActiveZone.Street, streetReturnFromFantasiaPx, PlayerSpriteAnimator25D.FacingDirection.SW));
    }

    private IEnumerator DoTransition(ActiveZone targetZone, Vector2 spawnPx, PlayerSpriteAnimator25D.FacingDirection facing)
    {
        _isTransitioning = true;
        playerMover.enabled = false;

        // Fade out
        float t = 0f;
        while (t < fadeDuration)
        {
            t += Time.deltaTime;
            _fadeAlpha = Mathf.Clamp01(t / fadeDuration);
            yield return null;
        }
        _fadeAlpha = 1f;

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

        Transform targetParent;
        ApartmentWalkBounds25D targetBounds;
        float targetScale;
        switch (targetZone)
        {
            case ActiveZone.Hallway:
                targetParent = hallwayRoot != null ? hallwayRoot.transform : null;
                targetBounds = hallwayBounds;
                targetScale = hallwayPlayerScale;
                break;
            case ActiveZone.Rooftop:
                targetParent = rooftopRoot != null ? rooftopRoot.transform : null;
                targetBounds = rooftopBounds;
                targetScale = rooftopPlayerScale;
                break;
            case ActiveZone.Street:
                targetParent = streetRoot != null ? streetRoot.transform : null;
                targetBounds = streetBounds;
                targetScale = streetPlayerScale;
                break;
            case ActiveZone.Neighborhood:
                targetParent = neighborhoodRoot != null ? neighborhoodRoot.transform : null;
                targetBounds = neighborhoodBounds;
                targetScale = neighborhoodPlayerScale;
                break;
            case ActiveZone.GroceryStore:
                targetParent = groceryRoot != null ? groceryRoot.transform : null;
                targetBounds = groceryBounds;
                targetScale = groceryPlayerScale;
                break;
            case ActiveZone.GymStreet:
                targetParent = gymStreetRoot != null ? gymStreetRoot.transform : null;
                targetBounds = gymStreetBounds;
                targetScale = gymStreetPlayerScale;
                break;
            case ActiveZone.GymInterior:
                targetParent = gymInteriorRoot != null ? gymInteriorRoot.transform : null;
                targetBounds = gymInteriorBounds;
                targetScale = gymInteriorPlayerScale;
                break;
            case ActiveZone.Park:
                targetParent = parkRoot != null ? parkRoot.transform : null;
                targetBounds = parkBounds;
                targetScale = parkPlayerScale;
                break;
            case ActiveZone.EastStreet:
                targetParent = eastStreetRoot != null ? eastStreetRoot.transform : null;
                targetBounds = eastStreetBounds;
                targetScale = eastStreetPlayerScale;
                break;
            case ActiveZone.CompanyOffice:
                targetParent = companyOfficeRoot != null ? companyOfficeRoot.transform : null;
                targetBounds = companyOfficeBounds;
                targetScale = companyOfficePlayerScale;
                break;
            case ActiveZone.FantasiaForest:
                targetParent = fantasiaForestRoot != null ? fantasiaForestRoot.transform : null;
                targetBounds = null;
                targetScale = fantasiaPlayerScale;
                break;
            case ActiveZone.FantasiaHouse:
                targetParent = fantasiaHouseRoot != null ? fantasiaHouseRoot.transform : null;
                targetBounds = fantasiaHouseBounds;
                targetScale = fantasiaHousePlayerScale;
                break;
            case ActiveZone.GoldShop:
                targetParent = goldShopRoot != null ? goldShopRoot.transform : null;
                targetBounds = goldShopBounds;
                targetScale = goldShopPlayerScale;
                break;
            case ActiveZone.FantasiaCave:
                targetParent = fantasiaCaveRoot != null ? fantasiaCaveRoot.transform : null;
                targetBounds = null;
                targetScale = fantasiaPlayerScale;
                break;
            default:
                targetParent = houseRoot != null ? houseRoot.transform : null;
                targetBounds = houseBounds;
                targetScale = housePlayerScale;
                break;
        }

        if (targetParent != null)
        {
            playerMover.transform.SetParent(targetParent, false);
        }
        if (targetZone == ActiveZone.FantasiaForest || targetZone == ActiveZone.FantasiaCave)
        {
            playerMover.transform.localPosition = new Vector3(spawnPx.x, spawnPx.y, 0f);
            if (cameraFollow != null)
            {
                cameraFollow.Target = playerMover.transform;
                cameraFollow.OrthographicSize = fantasiaCameraOrthoSize;
                cameraFollow.SmoothTime = fantasiaCameraSmoothTime;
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
        playerMover.UpdatePlaneDepthSort();

        if (playerAnimator != null)
        {
            playerAnimator.SetFacing(facing);
        }

        // Bring the motorcycle seamlessly across Neighborhood <-> Street <-> GymStreet <-> Park <-> EastStreet when mounted!
        if (motorcycle != null && motorcycle.IsRiding &&
            (targetZone == ActiveZone.Street || targetZone == ActiveZone.Neighborhood ||
             targetZone == ActiveZone.GymStreet || targetZone == ActiveZone.Park ||
             targetZone == ActiveZone.EastStreet))
        {
            float bikeScale = targetZone == ActiveZone.Neighborhood
                ? neighborhoodBikeScale
                : ((targetZone == ActiveZone.Park || targetZone == ActiveZone.EastStreet)
                    ? (targetZone == ActiveZone.Park ? parkBikeScale : eastStreetBikeScale)
                    : (targetZone == ActiveZone.GymStreet ? gymStreetBikeScale : streetBikeScale));
            motorcycle.MoveWithPlayerToZone(targetParent, targetBounds, bikeScale, facing);
        }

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
        GUI.color = new Color(0f, 0f, 0f, _fadeAlpha);
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _fadeTex);
        GUI.color = prev;
    }
}
