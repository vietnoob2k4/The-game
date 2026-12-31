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
        HospitalInterior,
        HospitalFloor2,
        BikeShopInterior,
        Park,
        EastStreet,
        CompanyOffice,
        NightclubInterior,
        FantasiaForest,
        FantasiaHouse,
        GoldShop,
        FantasiaCave,
        FantasiaCaveFloor2,
        FantasiaCity,
        FantasiaCastle,
        FantasiaArena,
        FantasiaDemonRealm,
        FantasiaJapan,
        FantasiaMikoShrine,
        FantasiaNinjaVillage,
        FantasiaSkeletonRealm,
        FantasiaIceForest,
        FantasiaIceCity,
        FantasiaBeach,
        FantasiaChina,
        FantasiaDesert,
        FantasiaReserveVault,
        FantasiaArenaKeep,
        FantasiaArenaBasement,
        FantasiaVanXuan,
        FantasiaBrutalCity,
        FantasiaDragonCave,
        FantasiaAmazon,
        FantasiaMinotaurCave,
        FantasiaPrison,
        FantasiaPrisonB1,
        FantasiaPrisonB2,
        FantasiaPrisonB3,
        FantasiaPrisonB4,
        FantasiaPrisonB5,
        FantasiaGarden,
        FantasiaGrandPlains,
        FantasiaCentaurVillage,
        FantasiaSkeletonCastle,
        FantasiaPyramidInterior,
        FantasiaPyramidB1,
        FantasiaPyramidB2,
        FantasiaPyramidB3,
        FantasiaAmazonPyramid,
        FantasiaAmazonPyramidB1,
        FantasiaAmazonPyramidB2,
        FantasiaAmazonPyramidB3,
        FantasiaJapanCastle,
        FantasiaMikoHall,
        FantasiaNinjaCastle,
        FantasiaVanXuanPalace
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
    [SerializeField] private GameObject hospitalInteriorRoot;
    [SerializeField] private GameObject hospitalFloor2Root;
    [SerializeField] private GameObject bikeShopInteriorRoot;
    [SerializeField] private GameObject parkRoot;
    [SerializeField] private GameObject eastStreetRoot;
    [SerializeField] private GameObject companyOfficeRoot;
    [SerializeField] private GameObject nightclubInteriorRoot;
    [SerializeField] private GameObject fantasiaForestRoot;
    [SerializeField] private GameObject fantasiaHouseRoot;
    [SerializeField] private ApartmentWalkBounds25D fantasiaHouseBounds;
    [SerializeField] private FantasiaHouseMap25D fantasiaHouseMap;
    [SerializeField] private GameObject goldShopRoot;
    [SerializeField] private ApartmentWalkBounds25D goldShopBounds;
    [SerializeField] private GameObject fantasiaCaveRoot;
    [SerializeField] private FantasiaCaveMap25D fantasiaCaveMap;
    [SerializeField] private GameObject fantasiaCaveFloor2Root;
    [SerializeField] private FantasiaCaveFloor2Map25D fantasiaCaveFloor2Map;
    [SerializeField] private GameObject fantasiaCityRoot;
    [SerializeField] private FantasiaCityMap25D fantasiaCityMap;
    [SerializeField] private GameObject fantasiaCastleRoot;
    [SerializeField] private FantasiaCastleInteriorMap25D fantasiaCastleMap;
    [SerializeField] private GameObject fantasiaPrisonRoot;
    [SerializeField] private FantasiaPrisonMap25D fantasiaPrisonMap;
    [SerializeField] private GameObject[] fantasiaPrisonBasementRoots = new GameObject[5];
    [SerializeField] private FantasiaPrisonBasementMap25D[] fantasiaPrisonBasementMaps = new FantasiaPrisonBasementMap25D[5];
    [SerializeField] private GameObject fantasiaGardenRoot;
    [SerializeField] private FantasiaGardenMap25D fantasiaGardenMap;
    [SerializeField] private float castleCameraOrthoSize = 5.4f;
    [SerializeField] private float castlePlayerScale = 0.64f;
    [SerializeField] private GameObject fantasiaArenaRoot;
    [SerializeField] private FantasiaArenaMap25D fantasiaArenaMap;
    [SerializeField] private GameObject fantasiaArenaKeepRoot;
    [SerializeField] private FantasiaArenaKeepMap25D fantasiaArenaKeepMap;
    [SerializeField] private GameObject fantasiaArenaBasementRoot;
    [SerializeField] private FantasiaArenaBasementMap25D fantasiaArenaBasementMap;
    [SerializeField] private GameObject fantasiaVanXuanRoot;
    [SerializeField] private FantasiaVanXuanMap25D fantasiaVanXuanMap;
    [SerializeField] private GameObject fantasiaVanXuanPalaceRoot;
    [SerializeField] private FantasiaVanXuanPalaceMap25D fantasiaVanXuanPalaceMap;
    [SerializeField] private GameObject fantasiaDragonCaveRoot;
    [SerializeField] private FantasiaDragonCaveMap25D fantasiaDragonCaveMap;
    [SerializeField] private GameObject fantasiaDemonRealmRoot;
    [SerializeField] private FantasiaDemonRealmMap25D fantasiaDemonRealmMap;
    [SerializeField] private GameObject fantasiaJapanRoot;
    [SerializeField] private FantasiaJapanMap25D fantasiaJapanMap;
    [SerializeField] private GameObject fantasiaJapanCastleRoot;
    [SerializeField] private FantasiaJapanCastleMap25D fantasiaJapanCastleMap;
    [SerializeField] private GameObject fantasiaMikoShrineRoot;
    [SerializeField] private FantasiaMikoShrineMap25D fantasiaMikoShrineMap;
    [SerializeField] private GameObject fantasiaMikoHallRoot;
    [SerializeField] private FantasiaMikoHallMap25D fantasiaMikoHallMap;
    [SerializeField] private GameObject fantasiaNinjaRoot;
    [SerializeField] private FantasiaNinjaVillageMap25D fantasiaNinjaMap;
    [SerializeField] private GameObject fantasiaNinjaCastleRoot;
    [SerializeField] private FantasiaNinjaCastleMap25D fantasiaNinjaCastleMap;
    [SerializeField] private GameObject fantasiaSkeletonRoot;
    [SerializeField] private FantasiaSkeletonRealmMap25D fantasiaSkeletonMap;
    [SerializeField] private GameObject fantasiaSkeletonCastleRoot;
    [SerializeField] private FantasiaSkeletonCastleMap25D fantasiaSkeletonCastleMap;
    [SerializeField] private GameObject fantasiaIceForestRoot;
    [SerializeField] private FantasiaIceForestMap25D fantasiaIceForestMap;
    [SerializeField] private GameObject fantasiaIceCityRoot;
    [SerializeField] private FantasiaIceCityMap25D fantasiaIceCityMap;
    [SerializeField] private GameObject fantasiaBrutalCityRoot;
    [SerializeField] private FantasiaBrutalCityMap25D fantasiaBrutalCityMap;
    [SerializeField] private GameObject fantasiaGrandPlainsRoot;
    [SerializeField] private FantasiaGrandPlainsMap25D fantasiaGrandPlainsMap;
    [SerializeField] private GameObject fantasiaCentaurVillageRoot;
    [SerializeField] private FantasiaCentaurVillageMap25D fantasiaCentaurVillageMap;
    [SerializeField] private GameObject fantasiaBeachRoot;
    [SerializeField] private FantasiaBeachMap25D fantasiaBeachMap;
    [SerializeField] private GameObject fantasiaChinaRoot;
    [SerializeField] private FantasiaChinaMap25D fantasiaChinaMap;
    [SerializeField] private GameObject fantasiaDesertRoot;
    [SerializeField] private FantasiaDesertMap25D fantasiaDesertMap;
    [SerializeField] private GameObject fantasiaPyramidInteriorRoot;
    [SerializeField] private FantasiaPyramidInteriorMap25D fantasiaPyramidInteriorMap;
    private GameObject[] _pyramidFloorRoots = new GameObject[3];
    private FantasiaPyramidFloorMap25D[] _pyramidFloorMaps = new FantasiaPyramidFloorMap25D[3];
    [SerializeField] private GameObject fantasiaAmazonRoot;
    [SerializeField] private FantasiaAmazonMap25D fantasiaAmazonMap;
    [SerializeField] private GameObject fantasiaAmazonPyramidRoot;
    [SerializeField] private FantasiaAmazonPyramidMap25D fantasiaAmazonPyramidMap;
    private GameObject[] _amazonPyramidFloorRoots = new GameObject[3];
    private FantasiaAmazonPyramidFloorMap25D[] _amazonPyramidFloorMaps = new FantasiaAmazonPyramidFloorMap25D[3];
    [SerializeField] private GameObject fantasiaMinotaurCaveRoot;
    [SerializeField] private FantasiaMinotaurCaveMap25D fantasiaMinotaurCaveMap;
    [SerializeField] private GameObject fantasiaReserveVaultRoot;
    [SerializeField] private FantasiaReserveVaultMap25D fantasiaReserveVaultMap;
    [SerializeField] private FantasiaForestMap25D fantasiaForestMap;
    [SerializeField] private MainHouseMap25D mainHouseMap;
    [SerializeField] private float mainHouseCameraOrthoSize = 4.4f;
    [SerializeField] private float mainHouseCameraSmoothTime = 0.14f;
    [SerializeField] private HallwayMap25D hallwayMap;
    [SerializeField] private float hallwayCameraOrthoSize = 4.6f;
    [SerializeField] private GymInteriorMap25D gymInteriorMap;
    [SerializeField] private float gymCameraOrthoSize = 4.8f;
    [SerializeField] private HospitalInteriorMap25D hospitalInteriorMap;
    [SerializeField] private HospitalFloor2Map25D hospitalFloor2Map;
    [SerializeField] private float hospitalCameraOrthoSize = 4.8f;
    [SerializeField] private BikeShopInteriorMap25D bikeShopInteriorMap;
    [SerializeField] private float bikeShopCameraOrthoSize = 4.8f;
    [SerializeField] private CompanyOfficeMap25D companyOfficeMap;
    [SerializeField] private float officeCameraOrthoSize = 4.8f;
    [SerializeField] private NightclubInteriorMap25D nightclubInteriorMap;
    [SerializeField] private float nightclubCameraOrthoSize = 4.8f;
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
    [SerializeField] private float fantasiaHouseCameraOrthoSize = 5.4f;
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
    [SerializeField] private float streetPlayerScale = 0.48f;
    [SerializeField] private float neighborhoodPlayerScale = 0.48f;
    [SerializeField] private float groceryPlayerScale = 0.68f;
    [SerializeField] private float gymStreetPlayerScale = 0.48f;
    [SerializeField] private float gymInteriorPlayerScale = 0.56f;
    [SerializeField] private float hospitalPlayerScale = 0.60f;
    [SerializeField] private float bikeShopPlayerScale = 0.60f;
    [SerializeField] private float parkPlayerScale = 0.48f;
    [SerializeField] private float eastStreetPlayerScale = 0.48f;
    [SerializeField] private float companyOfficePlayerScale = 0.50f;
    [SerializeField] private float nightclubPlayerScale = 0.60f;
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
    [SerializeField] private float streetBikeScale = 0.25f;
    [SerializeField] private float neighborhoodBikeScale = 0.25f;
    [SerializeField] private float gymStreetBikeScale = 0.25f;
    [SerializeField] private float parkBikeScale = 0.25f;
    [SerializeField] private float eastStreetBikeScale = 0.25f;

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
    public bool IsInFantasia => IsFantasiaZone(_currentZone);

    public static bool IsFantasiaZone(ActiveZone targetZone)
    {
        return targetZone == ActiveZone.FantasiaForest ||
               targetZone == ActiveZone.FantasiaHouse ||
               targetZone == ActiveZone.FantasiaCave ||
               targetZone == ActiveZone.FantasiaCaveFloor2 ||
               targetZone == ActiveZone.FantasiaCity ||
               targetZone == ActiveZone.FantasiaCastle ||
               targetZone == ActiveZone.FantasiaPrison ||
               IsPrisonBasementZone(targetZone) ||
               targetZone == ActiveZone.FantasiaGarden ||
               targetZone == ActiveZone.FantasiaArena ||
               targetZone == ActiveZone.FantasiaArenaKeep ||
               targetZone == ActiveZone.FantasiaArenaBasement ||
               targetZone == ActiveZone.FantasiaVanXuan ||
               targetZone == ActiveZone.FantasiaVanXuanPalace ||
               targetZone == ActiveZone.FantasiaDragonCave ||
               targetZone == ActiveZone.FantasiaDemonRealm ||
               targetZone == ActiveZone.FantasiaJapan ||
               targetZone == ActiveZone.FantasiaJapanCastle ||
               targetZone == ActiveZone.FantasiaMikoShrine ||
               targetZone == ActiveZone.FantasiaMikoHall ||
               targetZone == ActiveZone.FantasiaNinjaVillage ||
               targetZone == ActiveZone.FantasiaNinjaCastle ||
               targetZone == ActiveZone.FantasiaSkeletonRealm ||
               targetZone == ActiveZone.FantasiaSkeletonCastle ||
               targetZone == ActiveZone.FantasiaIceForest ||
               targetZone == ActiveZone.FantasiaIceCity ||
               targetZone == ActiveZone.FantasiaBrutalCity ||
               targetZone == ActiveZone.FantasiaBeach ||
               targetZone == ActiveZone.FantasiaChina ||
               targetZone == ActiveZone.FantasiaDesert ||
               targetZone == ActiveZone.FantasiaPyramidInterior ||
               IsPyramidFloorZone(targetZone) ||
               targetZone == ActiveZone.FantasiaAmazon ||
               targetZone == ActiveZone.FantasiaAmazonPyramid ||
               IsAmazonPyramidFloorZone(targetZone) ||
               targetZone == ActiveZone.FantasiaMinotaurCave ||
               targetZone == ActiveZone.FantasiaReserveVault ||
               targetZone == ActiveZone.FantasiaGrandPlains ||
               targetZone == ActiveZone.FantasiaCentaurVillage;
    }
    public bool IsSnowZone =>
        _currentZone == ActiveZone.FantasiaIceForest ||
        _currentZone == ActiveZone.FantasiaIceCity;
    public bool IsDesertZone =>
        _currentZone == ActiveZone.FantasiaDesert;
    public bool IsSakuraZone =>
        _currentZone == ActiveZone.FantasiaJapan ||
        _currentZone == ActiveZone.FantasiaMikoShrine;
    public bool IsOutdoorZone =>
        _currentZone == ActiveZone.Rooftop ||
        _currentZone == ActiveZone.Street ||
        _currentZone == ActiveZone.Neighborhood ||
        _currentZone == ActiveZone.GymStreet ||
        _currentZone == ActiveZone.Park ||
        _currentZone == ActiveZone.EastStreet ||
        _currentZone == ActiveZone.FantasiaForest ||
        _currentZone == ActiveZone.FantasiaJapan ||
        _currentZone == ActiveZone.FantasiaMikoShrine ||
        _currentZone == ActiveZone.FantasiaNinjaVillage ||
        _currentZone == ActiveZone.FantasiaSkeletonRealm ||
        _currentZone == ActiveZone.FantasiaIceForest ||
        _currentZone == ActiveZone.FantasiaIceCity ||
        _currentZone == ActiveZone.FantasiaBrutalCity ||
        _currentZone == ActiveZone.FantasiaBeach ||
        _currentZone == ActiveZone.FantasiaChina ||
        _currentZone == ActiveZone.FantasiaDesert ||
        _currentZone == ActiveZone.FantasiaAmazon ||
        _currentZone == ActiveZone.FantasiaMinotaurCave ||
        _currentZone == ActiveZone.FantasiaGarden ||
        _currentZone == ActiveZone.FantasiaGrandPlains ||
        _currentZone == ActiveZone.FantasiaCentaurVillage;
    public bool IsInFantasiaCombatZone => IsFantasiaCombatZone(_currentZone);
    public Transform CurrentPlayerZoneRoot => playerMover != null ? playerMover.transform.parent : null;

    public static float GetExpectedPlayerScaleForRoot(Transform root, float fallback = 0.38f)
    {
        if (root == null) return fallback;
        ZoneTransitionManager25D zm = FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        if (zm != null && zm.TryGetZoneForRoot(root, out ActiveZone zone))
            return zm.GetPlayerScaleForZone(zone);

        string rn = root.name;
        if (rn == "FantasiaCastleInteriorRoot" || rn == "FantasiaArenaKeepRoot" ||
            rn == "FantasiaArenaBasementRoot" || rn == "FantasiaPrisonRoot" ||
            rn == "FantasiaSkeletonCastleRoot" || rn == "FantasiaPyramidInteriorRoot" ||
            rn == "FantasiaAmazonPyramidRoot" || rn == "FantasiaJapanCastleRoot" ||
            rn == "FantasiaMikoHallRoot" || rn == "FantasiaNinjaCastleRoot" ||
            rn == "FantasiaVanXuanPalaceRoot" ||
            rn.StartsWith("FantasiaPrisonB"))
            return zm != null ? zm.castlePlayerScale : 0.64f;
        if (rn == "FantasiaHouseRoot") return 0.66f;
        if (rn == "MainHouseRoot") return zm != null ? zm.housePlayerScale : 0.66f;
        if (rn == "HallwayRoot" || rn == "GroceryStoreRoot") return 0.66f;
        if (rn == "RooftopRoot" || rn == "GoldShopRoot") return 0.64f;
        if (rn == "GymInteriorRoot" || rn == "HospitalInteriorRoot" || rn == "HospitalFloor2Root" || rn == "BikeShopInteriorRoot" || rn == "NightclubInteriorRoot") return 0.60f;
        if (rn == "CompanyOfficeRoot") return 0.58f;
        if (rn == "StreetRoot" || rn == "NeighborhoodRoot" || rn == "GymStreetRoot" || rn == "ParkRoot" || rn == "EastStreetRoot") return 0.48f;
        if (rn.StartsWith("Fantasia")) return zm != null ? zm.fantasiaPlayerScale : 0.38f;
        return fallback;
    }

    public bool TryGetZoneForRoot(Transform root, out ActiveZone zone)
    {
        zone = ActiveZone.MainHouse;
        if (root == null) return false;
        GameObject go = root.gameObject;
        if (go == houseRoot) { zone = ActiveZone.MainHouse; return true; }
        if (go == hallwayRoot) { zone = ActiveZone.Hallway; return true; }
        if (go == rooftopRoot) { zone = ActiveZone.Rooftop; return true; }
        if (go == streetRoot) { zone = ActiveZone.Street; return true; }
        if (go == neighborhoodRoot) { zone = ActiveZone.Neighborhood; return true; }
        if (go == groceryRoot) { zone = ActiveZone.GroceryStore; return true; }
        if (go == gymStreetRoot) { zone = ActiveZone.GymStreet; return true; }
        if (go == gymInteriorRoot) { zone = ActiveZone.GymInterior; return true; }
        if (go == hospitalInteriorRoot) { zone = ActiveZone.HospitalInterior; return true; }
        if (go == hospitalFloor2Root) { zone = ActiveZone.HospitalFloor2; return true; }
        if (go == bikeShopInteriorRoot) { zone = ActiveZone.BikeShopInterior; return true; }
        if (go == parkRoot) { zone = ActiveZone.Park; return true; }
        if (go == eastStreetRoot) { zone = ActiveZone.EastStreet; return true; }
        if (go == companyOfficeRoot) { zone = ActiveZone.CompanyOffice; return true; }
        if (go == nightclubInteriorRoot) { zone = ActiveZone.NightclubInterior; return true; }
        if (go == goldShopRoot) { zone = ActiveZone.GoldShop; return true; }
        if (go == fantasiaHouseRoot) { zone = ActiveZone.FantasiaHouse; return true; }
        if (go == fantasiaForestRoot) { zone = ActiveZone.FantasiaForest; return true; }
        if (go == fantasiaCaveRoot) { zone = ActiveZone.FantasiaCave; return true; }
        if (go == fantasiaCaveFloor2Root) { zone = ActiveZone.FantasiaCaveFloor2; return true; }
        if (go == fantasiaCityRoot) { zone = ActiveZone.FantasiaCity; return true; }
        if (go == fantasiaCastleRoot) { zone = ActiveZone.FantasiaCastle; return true; }
        if (go == fantasiaPrisonRoot) { zone = ActiveZone.FantasiaPrison; return true; }
        EnsurePrisonBasementArrays();
        for (int i = 0; i < 5; i++)
        {
            if (fantasiaPrisonBasementRoots[i] != null && go == fantasiaPrisonBasementRoots[i])
            {
                zone = GetPrisonBasementZone(i + 1);
                return true;
            }
        }
        if (go == fantasiaGardenRoot) { zone = ActiveZone.FantasiaGarden; return true; }
        if (go == fantasiaArenaRoot) { zone = ActiveZone.FantasiaArena; return true; }
        if (go == fantasiaArenaKeepRoot) { zone = ActiveZone.FantasiaArenaKeep; return true; }
        if (go == fantasiaArenaBasementRoot) { zone = ActiveZone.FantasiaArenaBasement; return true; }
        if (go == fantasiaVanXuanRoot) { zone = ActiveZone.FantasiaVanXuan; return true; }
        if (go == fantasiaVanXuanPalaceRoot) { zone = ActiveZone.FantasiaVanXuanPalace; return true; }
        if (go == fantasiaDragonCaveRoot) { zone = ActiveZone.FantasiaDragonCave; return true; }
        if (go == fantasiaDemonRealmRoot) { zone = ActiveZone.FantasiaDemonRealm; return true; }
        if (go == fantasiaJapanRoot) { zone = ActiveZone.FantasiaJapan; return true; }
        if (go == fantasiaJapanCastleRoot) { zone = ActiveZone.FantasiaJapanCastle; return true; }
        if (go == fantasiaMikoShrineRoot) { zone = ActiveZone.FantasiaMikoShrine; return true; }
        if (go == fantasiaMikoHallRoot) { zone = ActiveZone.FantasiaMikoHall; return true; }
        if (go == fantasiaNinjaRoot) { zone = ActiveZone.FantasiaNinjaVillage; return true; }
        if (go == fantasiaNinjaCastleRoot) { zone = ActiveZone.FantasiaNinjaCastle; return true; }
        if (go == fantasiaSkeletonRoot) { zone = ActiveZone.FantasiaSkeletonRealm; return true; }
        if (go == fantasiaSkeletonCastleRoot) { zone = ActiveZone.FantasiaSkeletonCastle; return true; }
        if (go == fantasiaIceForestRoot) { zone = ActiveZone.FantasiaIceForest; return true; }
        if (go == fantasiaIceCityRoot) { zone = ActiveZone.FantasiaIceCity; return true; }
        if (go == fantasiaBrutalCityRoot) { zone = ActiveZone.FantasiaBrutalCity; return true; }
        if (go == fantasiaBeachRoot) { zone = ActiveZone.FantasiaBeach; return true; }
        if (go == fantasiaChinaRoot) { zone = ActiveZone.FantasiaChina; return true; }
        if (go == fantasiaDesertRoot) { zone = ActiveZone.FantasiaDesert; return true; }
        if (go == fantasiaPyramidInteriorRoot) { zone = ActiveZone.FantasiaPyramidInterior; return true; }
        if (go == fantasiaAmazonRoot) { zone = ActiveZone.FantasiaAmazon; return true; }
        if (go == fantasiaAmazonPyramidRoot) { zone = ActiveZone.FantasiaAmazonPyramid; return true; }
        if (go == fantasiaMinotaurCaveRoot) { zone = ActiveZone.FantasiaMinotaurCave; return true; }
        if (go == fantasiaGrandPlainsRoot) { zone = ActiveZone.FantasiaGrandPlains; return true; }
        if (go == fantasiaCentaurVillageRoot) { zone = ActiveZone.FantasiaCentaurVillage; return true; }
        if (go == fantasiaReserveVaultRoot) { zone = ActiveZone.FantasiaReserveVault; return true; }
        return false;
    }

    public float GetPlayerScaleForZone(ActiveZone targetZone)
    {
        switch (targetZone)
        {
            case ActiveZone.Hallway: return hallwayMap != null ? 0.66f : hallwayPlayerScale;
            case ActiveZone.Rooftop: return rooftopMap != null ? 0.64f : rooftopPlayerScale;
            case ActiveZone.Street: return streetMap != null ? 0.48f : streetPlayerScale;
            case ActiveZone.Neighborhood: return neighborhoodMap != null ? 0.48f : neighborhoodPlayerScale;
            case ActiveZone.GroceryStore: return groceryMap != null ? 0.66f : groceryPlayerScale;
            case ActiveZone.GymStreet: return gymStreetMap != null ? 0.48f : gymStreetPlayerScale;
            case ActiveZone.GymInterior: return gymInteriorMap != null ? 0.60f : gymInteriorPlayerScale;
            case ActiveZone.HospitalInterior: return hospitalPlayerScale;
            case ActiveZone.HospitalFloor2: return hospitalPlayerScale;
            case ActiveZone.BikeShopInterior: return bikeShopPlayerScale;
            case ActiveZone.Park: return parkMap != null ? 0.48f : parkPlayerScale;
            case ActiveZone.EastStreet: return eastStreetMap != null ? 0.48f : eastStreetPlayerScale;
            case ActiveZone.CompanyOffice: return companyOfficeMap != null ? 0.58f : companyOfficePlayerScale;
            case ActiveZone.NightclubInterior: return nightclubPlayerScale;
            case ActiveZone.FantasiaHouse: return fantasiaHouseMap != null ? 0.66f : fantasiaHousePlayerScale;
            case ActiveZone.GoldShop: return goldShopMap != null ? 0.64f : goldShopPlayerScale;
            case ActiveZone.FantasiaCastle:
            case ActiveZone.FantasiaPrison:
            case ActiveZone.FantasiaPrisonB1:
            case ActiveZone.FantasiaPrisonB2:
            case ActiveZone.FantasiaPrisonB3:
            case ActiveZone.FantasiaPrisonB4:
            case ActiveZone.FantasiaPrisonB5:
            case ActiveZone.FantasiaArenaKeep:
            case ActiveZone.FantasiaArenaBasement:
            case ActiveZone.FantasiaSkeletonCastle:
            case ActiveZone.FantasiaPyramidInterior:
            case ActiveZone.FantasiaPyramidB1:
            case ActiveZone.FantasiaPyramidB2:
            case ActiveZone.FantasiaPyramidB3:
            case ActiveZone.FantasiaAmazonPyramid:
            case ActiveZone.FantasiaAmazonPyramidB1:
            case ActiveZone.FantasiaAmazonPyramidB2:
            case ActiveZone.FantasiaAmazonPyramidB3:
            case ActiveZone.FantasiaJapanCastle:
            case ActiveZone.FantasiaMikoHall:
            case ActiveZone.FantasiaNinjaCastle:
            case ActiveZone.FantasiaVanXuanPalace:
                return castlePlayerScale;
            case ActiveZone.MainHouse:
                return housePlayerScale;
            default:
                return fantasiaPlayerScale;
        }
    }

    public static bool IsFantasiaCombatZone(ActiveZone targetZone)
    {
        return targetZone == ActiveZone.FantasiaForest ||
               targetZone == ActiveZone.FantasiaCity ||
               targetZone == ActiveZone.FantasiaCastle ||
               targetZone == ActiveZone.FantasiaPrison ||
               IsPrisonBasementZone(targetZone) ||
               targetZone == ActiveZone.FantasiaArena ||
               targetZone == ActiveZone.FantasiaArenaKeep ||
               targetZone == ActiveZone.FantasiaArenaBasement ||
               targetZone == ActiveZone.FantasiaVanXuan ||
               targetZone == ActiveZone.FantasiaVanXuanPalace ||
               targetZone == ActiveZone.FantasiaDragonCave ||
               targetZone == ActiveZone.FantasiaCave ||
               targetZone == ActiveZone.FantasiaCaveFloor2 ||
               targetZone == ActiveZone.FantasiaDemonRealm ||
               targetZone == ActiveZone.FantasiaJapan ||
               targetZone == ActiveZone.FantasiaJapanCastle ||
               targetZone == ActiveZone.FantasiaMikoShrine ||
               targetZone == ActiveZone.FantasiaMikoHall ||
               targetZone == ActiveZone.FantasiaNinjaVillage ||
               targetZone == ActiveZone.FantasiaNinjaCastle ||
               targetZone == ActiveZone.FantasiaSkeletonRealm ||
               targetZone == ActiveZone.FantasiaSkeletonCastle ||
               targetZone == ActiveZone.FantasiaIceForest ||
               targetZone == ActiveZone.FantasiaIceCity ||
               targetZone == ActiveZone.FantasiaBrutalCity ||
               targetZone == ActiveZone.FantasiaBeach ||
               targetZone == ActiveZone.FantasiaChina ||
               targetZone == ActiveZone.FantasiaDesert ||
               targetZone == ActiveZone.FantasiaPyramidInterior ||
               IsPyramidFloorZone(targetZone) ||
               targetZone == ActiveZone.FantasiaAmazon ||
               targetZone == ActiveZone.FantasiaAmazonPyramid ||
               IsAmazonPyramidFloorZone(targetZone) ||
               targetZone == ActiveZone.FantasiaMinotaurCave ||
               targetZone == ActiveZone.FantasiaReserveVault ||
               targetZone == ActiveZone.FantasiaGarden ||
               targetZone == ActiveZone.FantasiaGrandPlains ||
               targetZone == ActiveZone.FantasiaCentaurVillage;
    }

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
            case ActiveZone.HospitalInterior: return "Bệnh viện";
            case ActiveZone.HospitalFloor2: return "Bệnh viện (Tầng 2)";
            case ActiveZone.BikeShopInterior: return "Tiệm sửa xe";
            case ActiveZone.Park: return "Công viên";
            case ActiveZone.EastStreet: return "Khu phố Đông";
            case ActiveZone.CompanyOffice: return "Công ty";
            case ActiveZone.NightclubInterior: return "Quán Bar Vũ Trường";
            case ActiveZone.FantasiaForest: return "Fantasia - Khu rừng khởi đầu";
            case ActiveZone.FantasiaHouse: return "Fantasia - Trong nhà gỗ";
            case ActiveZone.GoldShop: return "Tiệm Vàng";
            case ActiveZone.FantasiaCave: return "Fantasia - Hang động cổ đại";
            case ActiveZone.FantasiaCaveFloor2: return "Fantasia - Hang Làng Elf (Tầng 2)";
            case ActiveZone.FantasiaCity: return "Fantasia - Kinh thành";
            case ActiveZone.FantasiaCastle: return "Fantasia - Bên trong Lâu đài";
            case ActiveZone.FantasiaPrison: return "Fantasia - Nhà tù Kinh thành";
            case ActiveZone.FantasiaPrisonB1: return "Nhà tù - Tầng hầm B1 (Khu Giam Thường)";
            case ActiveZone.FantasiaPrisonB2: return "Nhà tù - Tầng hầm B2 (Khu Thẩm Vấn)";
            case ActiveZone.FantasiaPrisonB3: return "Nhà tù - Tầng hầm B3 (Hành Lang Cấm Kỵ)";
            case ActiveZone.FantasiaPrisonB4: return "Nhà tù - Tầng hầm B4 (Hầm Biệt Giam Cổ)";
            case ActiveZone.FantasiaPrisonB5: return "Nhà tù - Tầng hầm B5 (Ngục Tối Tối Cao)";
            case ActiveZone.FantasiaArena: return "Fantasia - Đấu trường Hoàng gia";
            case ActiveZone.FantasiaArenaKeep: return "Fantasia - Đại điện Đấu trường";
            case ActiveZone.FantasiaArenaBasement: return "Fantasia - Tầng hầm Đấu trường";
            case ActiveZone.FantasiaVanXuan: return "Vạn Xuân Thành (Tết Cổ)";
            case ActiveZone.FantasiaVanXuanPalace: return "Bên trong Hoàng Cung Vạn Xuân";
            case ActiveZone.FantasiaDragonCave: return "Hang Rồng (Hỏa Long Động)";
            case ActiveZone.FantasiaDemonRealm: return "Quỷ Giới";
            case ActiveZone.FantasiaJapan: return "Nhật Bản - Xứ Hoa Anh Đào";
            case ActiveZone.FantasiaJapanCastle: return "Bên trong Thành Hoa Anh Đào";
            case ActiveZone.FantasiaMikoShrine: return "Đền Thờ Miko";
            case ActiveZone.FantasiaMikoHall: return "Bên trong Chính Điện Miko";
            case ActiveZone.FantasiaNinjaVillage: return "Làng Ninja - Mật Ẩn Thôn";
            case ActiveZone.FantasiaNinjaCastle: return "Bên trong Thành Ninja";
            case ActiveZone.FantasiaSkeletonRealm: return "Lãnh địa Người Xương";
            case ActiveZone.FantasiaSkeletonCastle: return "Bên trong Lâu Đài Xương";
            case ActiveZone.FantasiaIceForest: return "Rừng Băng Giá";
            case ActiveZone.FantasiaIceCity: return "Thành phố Băng Giá";
            case ActiveZone.FantasiaBrutalCity: return "Thành Phố Bê Tông (Brutalism)";
            case ActiveZone.FantasiaBeach: return "Bãi Biển Thiên Đường";
            case ActiveZone.FantasiaChina: return "Trung Nguyên Cổ Đại";
            case ActiveZone.FantasiaDesert: return "Sa Mạc Hoàng Kim";
            case ActiveZone.FantasiaPyramidInterior: return "Bên trong Kim Tự Tháp (Tầng 1)";
            case ActiveZone.FantasiaPyramidB1: return "Kim Tự Tháp - Tầng hầm B1 (Hành Lang Bọ Hung)";
            case ActiveZone.FantasiaPyramidB2: return "Kim Tự Tháp - Tầng hầm B2 (Phòng Bẫy Cát Vàng)";
            case ActiveZone.FantasiaPyramidB3: return "Kim Tự Tháp - Tầng hầm B3 (Mật Thất Anubis)";
            case ActiveZone.FantasiaAmazon: return "Rừng Rậm Amazon";
            case ActiveZone.FantasiaAmazonPyramid: return "Bên trong Kim Tự Tháp Amazon (Tầng 1)";
            case ActiveZone.FantasiaAmazonPyramidB1: return "Kim Tự Tháp Amazon - Tầng hầm B1 (Mê Cung Đá Rêu)";
            case ActiveZone.FantasiaAmazonPyramidB2: return "Kim Tự Tháp Amazon - Tầng hầm B2 (Đầm Lầy Thần Rắn)";
            case ActiveZone.FantasiaAmazonPyramidB3: return "Kim Tự Tháp Amazon - Tầng hầm B3 (Kho Báu Hoàng Kim)";
            case ActiveZone.FantasiaMinotaurCave: return "Hang Minotaur";
            case ActiveZone.FantasiaReserveVault: return "Điện Lưu Trữ (Kho Nhân Vật)";
            case ActiveZone.FantasiaGarden: return "Vườn Cây (Nông trại)";
            case ActiveZone.FantasiaGrandPlains: return "Đại Đồng Bằng Fantasia";
            case ActiveZone.FantasiaCentaurVillage: return "Làng Nhân Mã";
            default: return "Trong nhà";
        }
    }

    public event System.Action<ActiveZone> OnZoneEntered;

    public Vector2 GetMainHouseSpawnLocal()
    {
        return mainHouseMap != null ? mainHouseMap.FrontDoorSpawnLocalPosition : houseSpawnPx;
    }

    public Vector2 GetSafeFallbackSpawnLocal(ActiveZone zone)
    {
        if (zone == ActiveZone.FantasiaJapan && fantasiaJapanMap != null)
            return fantasiaJapanMap.SpawnLocalPosition;
        if (zone == ActiveZone.FantasiaForest && fantasiaForestMap != null)
            return fantasiaForestMap.SpawnLocalPosition;
        return GetMainHouseSpawnLocal();
    }

    public static bool IsContentGatedZone(ActiveZone zone)
    {
        return zone == ActiveZone.FantasiaCave ||
               zone == ActiveZone.FantasiaCaveFloor2 ||
               zone == ActiveZone.FantasiaDemonRealm ||
               zone == ActiveZone.FantasiaNinjaVillage;
    }

    public static bool IsPeronaGatedZone(ActiveZone zone)
    {
        return IsFantasiaZone(zone) && !StoryQuestManager25D.HasMetPerona;
    }

    public static bool IsZoneLocked(ActiveZone zone, out string shortReason, out string fullToast)
    {
        if (GameSaveSystem25D.IsExplorationMode)
        {
            shortReason = "";
            fullToast = "";
            return false;
        }
        if (IsPeronaGatedZone(zone))
        {
            shortReason = "Cần Perona dẫn đường";
            fullToast = $"[{GetZoneDisplayName(zone)}] đang khóa! Hãy hoàn tất những việc dở trong ngày rồi nhờ Perona (góc phố trước cổng chung cư) dẫn đường tới Fantasia.";
            return true;
        }
        if (IsContentGatedZone(zone) && !GameSaveSystem25D.IsAllowContentsEnabled)
        {
            shortReason = "Cần bật Allow Contents";
            fullToast = $"[{GetZoneDisplayName(zone)}] đang khóa! Hãy bật \"Allow Contents\" trong Cài đặt.";
            return true;
        }
        shortReason = "";
        fullToast = "";
        return false;
    }

    private bool CanEnterZoneOrNotify(ActiveZone zone)
    {
        if (!IsZoneLocked(zone, out _, out string toast))
            return true;

        GameHUD25D activeHud = FindAnyObjectByType<GameHUD25D>();
        if (activeHud != null)
        {
            activeHud.ShowToast(toast, 3.2f);
        }
        _cooldownTimer = 1.15f;
        return false;
    }
    private bool _isTransitioning;
    private bool _isRespawning;
    private float _cooldownTimer;
    private Vector2 _lastRoadLandLocal;
    private bool _roadExitNeedsMove;
    private GameHUD25D _cachedHud;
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
    private ModernCityWorld25D _modernCityWorld;

    public ActiveZone CurrentZone => _currentZone;
    public bool IsTransitioning => _isTransitioning || _isRespawning;
    public bool IsMotorcycleRiding => motorcycle != null && motorcycle.IsRiding;
    public bool IsCarRiding => CarRide25D.Instance != null && CarRide25D.Instance.IsDriving;
    private bool IsRoadVehicleRiding => IsMotorcycleRiding || IsCarRiding;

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

        if (fantasiaBrutalCityRoot == null)
        {
            if (fantasiaBrutalCityMap == null)
                fantasiaBrutalCityMap = FindAnyObjectByType<FantasiaBrutalCityMap25D>(FindObjectsInactive.Include);
            if (fantasiaBrutalCityMap != null)
            {
                fantasiaBrutalCityRoot = fantasiaBrutalCityMap.gameObject;
            }
            else
            {
                fantasiaBrutalCityRoot = new GameObject("FantasiaBrutalCityRoot");
                fantasiaBrutalCityRoot.transform.position = Vector3.zero;
                if (fantasiaIceCityRoot != null) fantasiaBrutalCityRoot.transform.rotation = fantasiaIceCityRoot.transform.rotation;
                else if (cameraFollow != null) fantasiaBrutalCityRoot.transform.rotation = cameraFollow.transform.rotation;
                fantasiaBrutalCityRoot.AddComponent<Billboard25D>();
                fantasiaBrutalCityMap = fantasiaBrutalCityRoot.AddComponent<FantasiaBrutalCityMap25D>();
                fantasiaBrutalCityRoot.SetActive(false);
            }
        }

        if (fantasiaGrandPlainsRoot == null)
        {
            if (fantasiaGrandPlainsMap == null)
                fantasiaGrandPlainsMap = FindAnyObjectByType<FantasiaGrandPlainsMap25D>(FindObjectsInactive.Include);
            if (fantasiaGrandPlainsMap != null)
            {
                fantasiaGrandPlainsRoot = fantasiaGrandPlainsMap.gameObject;
            }
            else
            {
                fantasiaGrandPlainsRoot = new GameObject("FantasiaGrandPlainsRoot");
                fantasiaGrandPlainsRoot.transform.position = Vector3.zero;
                if (fantasiaCityRoot != null) fantasiaGrandPlainsRoot.transform.rotation = fantasiaCityRoot.transform.rotation;
                else if (cameraFollow != null) fantasiaGrandPlainsRoot.transform.rotation = cameraFollow.transform.rotation;
                fantasiaGrandPlainsRoot.AddComponent<Billboard25D>();
                fantasiaGrandPlainsMap = fantasiaGrandPlainsRoot.AddComponent<FantasiaGrandPlainsMap25D>();
                fantasiaGrandPlainsRoot.SetActive(false);
            }
        }
        if (fantasiaCentaurVillageRoot == null)
        {
            if (fantasiaCentaurVillageMap == null)
                fantasiaCentaurVillageMap = FindAnyObjectByType<FantasiaCentaurVillageMap25D>(FindObjectsInactive.Include);
            if (fantasiaCentaurVillageMap != null)
            {
                fantasiaCentaurVillageRoot = fantasiaCentaurVillageMap.gameObject;
            }
            else
            {
                fantasiaCentaurVillageRoot = new GameObject("FantasiaCentaurVillageRoot");
                fantasiaCentaurVillageRoot.transform.position = Vector3.zero;
                if (fantasiaCityRoot != null) fantasiaCentaurVillageRoot.transform.rotation = fantasiaCityRoot.transform.rotation;
                else if (cameraFollow != null) fantasiaCentaurVillageRoot.transform.rotation = cameraFollow.transform.rotation;
                fantasiaCentaurVillageRoot.AddComponent<Billboard25D>();
                fantasiaCentaurVillageMap = fantasiaCentaurVillageRoot.AddComponent<FantasiaCentaurVillageMap25D>();
                fantasiaCentaurVillageRoot.SetActive(false);
            }
        }

        if (fantasiaPrisonRoot == null)
        {
            if (fantasiaPrisonMap == null)
                fantasiaPrisonMap = FindAnyObjectByType<FantasiaPrisonMap25D>(FindObjectsInactive.Include);
            if (fantasiaPrisonMap != null)
            {
                fantasiaPrisonRoot = fantasiaPrisonMap.gameObject;
            }
            else
            {
                fantasiaPrisonRoot = new GameObject("FantasiaPrisonRoot");
                fantasiaPrisonRoot.transform.position = Vector3.zero;
                if (fantasiaCastleRoot != null) fantasiaPrisonRoot.transform.rotation = fantasiaCastleRoot.transform.rotation;
                else if (cameraFollow != null) fantasiaPrisonRoot.transform.rotation = cameraFollow.transform.rotation;
                fantasiaPrisonRoot.AddComponent<Billboard25D>();
                fantasiaPrisonMap = fantasiaPrisonRoot.AddComponent<FantasiaPrisonMap25D>();
                fantasiaPrisonRoot.SetActive(false);
            }
        }

        EnsurePrisonBasementArrays();
        for (int lvl = 1; lvl <= 5; lvl++)
        {
            EnsurePrisonBasementRoot(lvl);
        }

        if (fantasiaCaveRoot == null)
        {
            if (fantasiaCaveMap == null)
                fantasiaCaveMap = FindAnyObjectByType<FantasiaCaveMap25D>(FindObjectsInactive.Include);
            if (fantasiaCaveMap != null) fantasiaCaveRoot = fantasiaCaveMap.gameObject;
        }
        if (fantasiaCaveFloor2Root == null)
        {
            if (fantasiaCaveFloor2Map == null)
                fantasiaCaveFloor2Map = FindAnyObjectByType<FantasiaCaveFloor2Map25D>(FindObjectsInactive.Include);
            if (fantasiaCaveFloor2Map != null)
            {
                fantasiaCaveFloor2Root = fantasiaCaveFloor2Map.gameObject;
            }
            else
            {
                fantasiaCaveFloor2Root = new GameObject("FantasiaCaveFloor2Root");
                fantasiaCaveFloor2Root.transform.position = Vector3.zero;
                if (fantasiaCaveRoot != null) fantasiaCaveFloor2Root.transform.rotation = fantasiaCaveRoot.transform.rotation;
                else if (cameraFollow != null) fantasiaCaveFloor2Root.transform.rotation = cameraFollow.transform.rotation;
                fantasiaCaveFloor2Root.AddComponent<Billboard25D>();
                fantasiaCaveFloor2Map = fantasiaCaveFloor2Root.AddComponent<FantasiaCaveFloor2Map25D>();
                if (fantasiaCaveMap != null) fantasiaCaveMap.CopySpritesTo(fantasiaCaveFloor2Map);
                fantasiaCaveFloor2Map.EnsureGenerated();
                fantasiaCaveFloor2Root.SetActive(false);
            }
        }
        if (hospitalFloor2Root == null)
        {
            if (hospitalFloor2Map == null)
                hospitalFloor2Map = FindAnyObjectByType<HospitalFloor2Map25D>(FindObjectsInactive.Include);
            if (hospitalFloor2Map != null)
            {
                hospitalFloor2Root = hospitalFloor2Map.gameObject;
            }
            else
            {
                hospitalFloor2Root = new GameObject("HospitalFloor2Root");
                hospitalFloor2Root.transform.position = Vector3.zero;
                if (hospitalInteriorRoot != null) hospitalFloor2Root.transform.rotation = hospitalInteriorRoot.transform.rotation;
                else if (cameraFollow != null) hospitalFloor2Root.transform.rotation = cameraFollow.transform.rotation;
                hospitalFloor2Root.AddComponent<Billboard25D>();
                hospitalFloor2Map = hospitalFloor2Root.AddComponent<HospitalFloor2Map25D>();
                if (hospitalInteriorMap != null) hospitalInteriorMap.CopySpritesTo(hospitalFloor2Map);
                hospitalFloor2Map.EnsureGenerated();
                hospitalFloor2Root.SetActive(false);
            }
        }

        if (fantasiaGardenRoot == null)
        {
            if (fantasiaGardenMap == null)
                fantasiaGardenMap = FindAnyObjectByType<FantasiaGardenMap25D>(FindObjectsInactive.Include);
            if (fantasiaGardenMap != null)
            {
                fantasiaGardenRoot = fantasiaGardenMap.gameObject;
            }
            else
            {
                fantasiaGardenRoot = new GameObject("FantasiaGardenRoot");
                fantasiaGardenRoot.transform.position = Vector3.zero;
                if (fantasiaForestRoot != null) fantasiaGardenRoot.transform.rotation = fantasiaForestRoot.transform.rotation;
                else if (cameraFollow != null) fantasiaGardenRoot.transform.rotation = cameraFollow.transform.rotation;
                fantasiaGardenRoot.AddComponent<Billboard25D>();
                fantasiaGardenMap = fantasiaGardenRoot.AddComponent<FantasiaGardenMap25D>();
                fantasiaGardenRoot.SetActive(false);
            }
        }

        if (fantasiaSkeletonCastleRoot == null)
        {
            if (fantasiaSkeletonCastleMap == null)
                fantasiaSkeletonCastleMap = FindAnyObjectByType<FantasiaSkeletonCastleMap25D>(FindObjectsInactive.Include);
            if (fantasiaSkeletonCastleMap != null)
            {
                fantasiaSkeletonCastleRoot = fantasiaSkeletonCastleMap.gameObject;
            }
            else
            {
                fantasiaSkeletonCastleRoot = new GameObject("FantasiaSkeletonCastleRoot");
                fantasiaSkeletonCastleRoot.transform.position = Vector3.zero;
                if (fantasiaSkeletonRoot != null) fantasiaSkeletonCastleRoot.transform.rotation = fantasiaSkeletonRoot.transform.rotation;
                else if (fantasiaCastleRoot != null) fantasiaSkeletonCastleRoot.transform.rotation = fantasiaCastleRoot.transform.rotation;
                else if (cameraFollow != null) fantasiaSkeletonCastleRoot.transform.rotation = cameraFollow.transform.rotation;
                fantasiaSkeletonCastleRoot.AddComponent<Billboard25D>();
                fantasiaSkeletonCastleMap = fantasiaSkeletonCastleRoot.AddComponent<FantasiaSkeletonCastleMap25D>();
                fantasiaSkeletonCastleRoot.SetActive(false);
            }
        }

        if (fantasiaPyramidInteriorRoot == null)
        {
            if (fantasiaPyramidInteriorMap == null)
                fantasiaPyramidInteriorMap = FindAnyObjectByType<FantasiaPyramidInteriorMap25D>(FindObjectsInactive.Include);
            if (fantasiaPyramidInteriorMap != null)
            {
                fantasiaPyramidInteriorRoot = fantasiaPyramidInteriorMap.gameObject;
            }
            else
            {
                fantasiaPyramidInteriorRoot = new GameObject("FantasiaPyramidInteriorRoot");
                fantasiaPyramidInteriorRoot.transform.position = Vector3.zero;
                if (fantasiaDesertRoot != null) fantasiaPyramidInteriorRoot.transform.rotation = fantasiaDesertRoot.transform.rotation;
                else if (fantasiaCastleRoot != null) fantasiaPyramidInteriorRoot.transform.rotation = fantasiaCastleRoot.transform.rotation;
                else if (cameraFollow != null) fantasiaPyramidInteriorRoot.transform.rotation = cameraFollow.transform.rotation;
                fantasiaPyramidInteriorRoot.AddComponent<Billboard25D>();
                fantasiaPyramidInteriorMap = fantasiaPyramidInteriorRoot.AddComponent<FantasiaPyramidInteriorMap25D>();
                fantasiaPyramidInteriorRoot.SetActive(false);
            }
        }

        if (fantasiaAmazonPyramidRoot == null)
        {
            if (fantasiaAmazonPyramidMap == null)
                fantasiaAmazonPyramidMap = FindAnyObjectByType<FantasiaAmazonPyramidMap25D>(FindObjectsInactive.Include);
            if (fantasiaAmazonPyramidMap != null)
            {
                fantasiaAmazonPyramidRoot = fantasiaAmazonPyramidMap.gameObject;
            }
            else
            {
                fantasiaAmazonPyramidRoot = new GameObject("FantasiaAmazonPyramidRoot");
                fantasiaAmazonPyramidRoot.transform.position = Vector3.zero;
                if (fantasiaAmazonRoot != null) fantasiaAmazonPyramidRoot.transform.rotation = fantasiaAmazonRoot.transform.rotation;
                else if (fantasiaCastleRoot != null) fantasiaAmazonPyramidRoot.transform.rotation = fantasiaCastleRoot.transform.rotation;
                else if (cameraFollow != null) fantasiaAmazonPyramidRoot.transform.rotation = cameraFollow.transform.rotation;
                fantasiaAmazonPyramidRoot.AddComponent<Billboard25D>();
                fantasiaAmazonPyramidMap = fantasiaAmazonPyramidRoot.AddComponent<FantasiaAmazonPyramidMap25D>();
                fantasiaAmazonPyramidRoot.SetActive(false);
            }
        }
        EnsurePyramidFloorRoots();
        EnsureAmazonPyramidFloorRoots();

        if (fantasiaJapanCastleRoot == null)
        {
            if (fantasiaJapanCastleMap == null)
                fantasiaJapanCastleMap = FindAnyObjectByType<FantasiaJapanCastleMap25D>(FindObjectsInactive.Include);
            if (fantasiaJapanCastleMap != null)
            {
                fantasiaJapanCastleRoot = fantasiaJapanCastleMap.gameObject;
            }
            else
            {
                fantasiaJapanCastleRoot = new GameObject("FantasiaJapanCastleRoot");
                fantasiaJapanCastleRoot.transform.position = Vector3.zero;
                if (fantasiaJapanRoot != null) fantasiaJapanCastleRoot.transform.rotation = fantasiaJapanRoot.transform.rotation;
                else if (fantasiaCastleRoot != null) fantasiaJapanCastleRoot.transform.rotation = fantasiaCastleRoot.transform.rotation;
                else if (cameraFollow != null) fantasiaJapanCastleRoot.transform.rotation = cameraFollow.transform.rotation;
                fantasiaJapanCastleRoot.AddComponent<Billboard25D>();
                fantasiaJapanCastleMap = fantasiaJapanCastleRoot.AddComponent<FantasiaJapanCastleMap25D>();
                fantasiaJapanCastleRoot.SetActive(false);
            }
        }

        if (fantasiaMikoHallRoot == null)
        {
            if (fantasiaMikoHallMap == null)
                fantasiaMikoHallMap = FindAnyObjectByType<FantasiaMikoHallMap25D>(FindObjectsInactive.Include);
            if (fantasiaMikoHallMap != null)
            {
                fantasiaMikoHallRoot = fantasiaMikoHallMap.gameObject;
            }
            else
            {
                fantasiaMikoHallRoot = new GameObject("FantasiaMikoHallRoot");
                fantasiaMikoHallRoot.transform.position = Vector3.zero;
                if (fantasiaMikoShrineRoot != null) fantasiaMikoHallRoot.transform.rotation = fantasiaMikoShrineRoot.transform.rotation;
                else if (fantasiaCastleRoot != null) fantasiaMikoHallRoot.transform.rotation = fantasiaCastleRoot.transform.rotation;
                else if (cameraFollow != null) fantasiaMikoHallRoot.transform.rotation = cameraFollow.transform.rotation;
                fantasiaMikoHallRoot.AddComponent<Billboard25D>();
                fantasiaMikoHallMap = fantasiaMikoHallRoot.AddComponent<FantasiaMikoHallMap25D>();
                fantasiaMikoHallRoot.SetActive(false);
            }
        }

        if (fantasiaNinjaCastleRoot == null)
        {
            if (fantasiaNinjaCastleMap == null)
                fantasiaNinjaCastleMap = FindAnyObjectByType<FantasiaNinjaCastleMap25D>(FindObjectsInactive.Include);
            if (fantasiaNinjaCastleMap != null)
            {
                fantasiaNinjaCastleRoot = fantasiaNinjaCastleMap.gameObject;
            }
            else
            {
                fantasiaNinjaCastleRoot = new GameObject("FantasiaNinjaCastleRoot");
                fantasiaNinjaCastleRoot.transform.position = Vector3.zero;
                if (fantasiaNinjaRoot != null) fantasiaNinjaCastleRoot.transform.rotation = fantasiaNinjaRoot.transform.rotation;
                else if (fantasiaCastleRoot != null) fantasiaNinjaCastleRoot.transform.rotation = fantasiaCastleRoot.transform.rotation;
                else if (cameraFollow != null) fantasiaNinjaCastleRoot.transform.rotation = cameraFollow.transform.rotation;
                fantasiaNinjaCastleRoot.AddComponent<Billboard25D>();
                fantasiaNinjaCastleMap = fantasiaNinjaCastleRoot.AddComponent<FantasiaNinjaCastleMap25D>();
                fantasiaNinjaCastleRoot.SetActive(false);
            }
        }

        if (fantasiaVanXuanPalaceRoot == null)
        {
            if (fantasiaVanXuanPalaceMap == null)
                fantasiaVanXuanPalaceMap = FindAnyObjectByType<FantasiaVanXuanPalaceMap25D>(FindObjectsInactive.Include);
            if (fantasiaVanXuanPalaceMap != null)
            {
                fantasiaVanXuanPalaceRoot = fantasiaVanXuanPalaceMap.gameObject;
            }
            else
            {
                fantasiaVanXuanPalaceRoot = new GameObject("FantasiaVanXuanPalaceRoot");
                fantasiaVanXuanPalaceRoot.transform.position = Vector3.zero;
                if (fantasiaVanXuanRoot != null) fantasiaVanXuanPalaceRoot.transform.rotation = fantasiaVanXuanRoot.transform.rotation;
                else if (fantasiaCastleRoot != null) fantasiaVanXuanPalaceRoot.transform.rotation = fantasiaCastleRoot.transform.rotation;
                else if (cameraFollow != null) fantasiaVanXuanPalaceRoot.transform.rotation = cameraFollow.transform.rotation;
                fantasiaVanXuanPalaceRoot.AddComponent<Billboard25D>();
                fantasiaVanXuanPalaceMap = fantasiaVanXuanPalaceRoot.AddComponent<FantasiaVanXuanPalaceMap25D>();
                fantasiaVanXuanPalaceRoot.SetActive(false);
            }
        }

        AssignedNpcSpawner25D.EnsureAssignedNpcs(forceRetry: true);

        if (fantasiaGardenRoot != null && fantasiaGardenRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaGarden;
        else if (fantasiaReserveVaultRoot != null && fantasiaReserveVaultRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaReserveVault;
        else if (fantasiaMinotaurCaveRoot != null && fantasiaMinotaurCaveRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaMinotaurCave;
        else if (fantasiaAmazonPyramidRoot != null && fantasiaAmazonPyramidRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaAmazonPyramid;
        else if (fantasiaAmazonRoot != null && fantasiaAmazonRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaAmazon;
        else if (fantasiaPyramidInteriorRoot != null && fantasiaPyramidInteriorRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaPyramidInterior;
        else if (fantasiaDesertRoot != null && fantasiaDesertRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaDesert;
        else if (fantasiaChinaRoot != null && fantasiaChinaRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaChina;
        else if (fantasiaBeachRoot != null && fantasiaBeachRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaBeach;
        else if (fantasiaGrandPlainsRoot != null && fantasiaGrandPlainsRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaGrandPlains;
        else if (fantasiaCentaurVillageRoot != null && fantasiaCentaurVillageRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaCentaurVillage;
        else if (fantasiaBrutalCityRoot != null && fantasiaBrutalCityRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaBrutalCity;
        else if (fantasiaIceCityRoot != null && fantasiaIceCityRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaIceCity;
        else if (fantasiaIceForestRoot != null && fantasiaIceForestRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaIceForest;
        else if (fantasiaSkeletonCastleRoot != null && fantasiaSkeletonCastleRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaSkeletonCastle;
        else if (fantasiaSkeletonRoot != null && fantasiaSkeletonRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaSkeletonRealm;
        else if (fantasiaNinjaCastleRoot != null && fantasiaNinjaCastleRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaNinjaCastle;
        else if (fantasiaNinjaRoot != null && fantasiaNinjaRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaNinjaVillage;
        else if (fantasiaMikoHallRoot != null && fantasiaMikoHallRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaMikoHall;
        else if (fantasiaMikoShrineRoot != null && fantasiaMikoShrineRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaMikoShrine;
        else if (fantasiaJapanCastleRoot != null && fantasiaJapanCastleRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaJapanCastle;
        else if (fantasiaJapanRoot != null && fantasiaJapanRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaJapan;
        else if (fantasiaDemonRealmRoot != null && fantasiaDemonRealmRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaDemonRealm;
        else if (fantasiaDragonCaveRoot != null && fantasiaDragonCaveRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaDragonCave;
        else if (fantasiaVanXuanPalaceRoot != null && fantasiaVanXuanPalaceRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaVanXuanPalace;
        else if (fantasiaVanXuanRoot != null && fantasiaVanXuanRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaVanXuan;
        else if (fantasiaArenaBasementRoot != null && fantasiaArenaBasementRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaArenaBasement;
        else if (fantasiaArenaKeepRoot != null && fantasiaArenaKeepRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaArenaKeep;
        else if (fantasiaArenaRoot != null && fantasiaArenaRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaArena;
        else if (fantasiaCastleRoot != null && fantasiaCastleRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaCastle;
        else if (fantasiaPrisonRoot != null && fantasiaPrisonRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaPrison;
        else if (TryFindActivePrisonBasementZone(out ActiveZone activePrisonBasement))
            _currentZone = activePrisonBasement;
        else if (fantasiaCityRoot != null && fantasiaCityRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaCity;
        else if (fantasiaCaveFloor2Root != null && fantasiaCaveFloor2Root.activeSelf)
            _currentZone = ActiveZone.FantasiaCaveFloor2;
        else if (fantasiaCaveRoot != null && fantasiaCaveRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaCave;
        else if (goldShopRoot != null && goldShopRoot.activeSelf)
            _currentZone = ActiveZone.GoldShop;
        else if (fantasiaHouseRoot != null && fantasiaHouseRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaHouse;
        else if (fantasiaForestRoot != null && fantasiaForestRoot.activeSelf)
            _currentZone = ActiveZone.FantasiaForest;
        else if (nightclubInteriorRoot != null && nightclubInteriorRoot.activeSelf)
            _currentZone = ActiveZone.NightclubInterior;
        else if (companyOfficeRoot != null && companyOfficeRoot.activeSelf)
            _currentZone = ActiveZone.CompanyOffice;
        else if (eastStreetRoot != null && eastStreetRoot.activeSelf)
            _currentZone = ActiveZone.EastStreet;
        else if (parkRoot != null && parkRoot.activeSelf)
            _currentZone = ActiveZone.Park;
        else if (bikeShopInteriorRoot != null && bikeShopInteriorRoot.activeSelf)
            _currentZone = ActiveZone.BikeShopInterior;
        else if (hospitalFloor2Root != null && hospitalFloor2Root.activeSelf)
            _currentZone = ActiveZone.HospitalFloor2;
        else if (hospitalInteriorRoot != null && hospitalInteriorRoot.activeSelf)
            _currentZone = ActiveZone.HospitalInterior;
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

        EnsureModernCityWorld();
        if (_modernCityWorld != null && ModernCityWorld25D.IsConnectedCityZone(_currentZone))
        {
            _modernCityWorld.ActivateConnectedCity();
            if (playerMover != null)
            {
                playerMover.SetModernCityWorld(_modernCityWorld);
                playerMover.UpdatePlaneDepthSort();
            }
        }
    }

    private void Start()
    {
        // During Awake() in Unity 6000.7, Scene.isLoaded can still be false so CollectSceneRoots()
        // returns empty; retry here once the scene is fully loaded so all 317 Vault NPCs spawn.
        AssignedNpcSpawner25D.EnsureAssignedNpcs(forceRetry: false);
    }

    private void EnsureModernCityWorld()
    {
        if (streetMap == null && streetRoot != null) streetMap = streetRoot.GetComponent<ModularCityMap25D>();
        if (neighborhoodMap == null && neighborhoodRoot != null) neighborhoodMap = neighborhoodRoot.GetComponent<ModularCityMap25D>();
        if (gymStreetMap == null && gymStreetRoot != null) gymStreetMap = gymStreetRoot.GetComponent<ModularCityMap25D>();
        if (parkMap == null && parkRoot != null) parkMap = parkRoot.GetComponent<ModularCityMap25D>();
        if (eastStreetMap == null && eastStreetRoot != null) eastStreetMap = eastStreetRoot.GetComponent<ModularCityMap25D>();

        if (_modernCityWorld == null)
        {
            _modernCityWorld = GetComponent<ModernCityWorld25D>();
            if (_modernCityWorld == null) _modernCityWorld = gameObject.AddComponent<ModernCityWorld25D>();
        }
        _modernCityWorld.Configure(this, playerMover, neighborhoodMap, streetMap, gymStreetMap, parkMap, eastStreetMap);
    }

    /// <summary>
    /// Seamlessly updates the active modern outdoor district when the player walks or drives
    /// across a connected street/park seam (zero fade-to-black, zero camera snap, zero pause).
    /// </summary>
    public void SwitchConnectedCityZoneSilently(ActiveZone targetZone)
    {
        if (_isTransitioning || _isRespawning || playerMover == null) return;
        if (!ModernCityWorld25D.IsConnectedCityZone(targetZone) || targetZone == _currentZone) return;
        if (_modernCityWorld == null || !_modernCityWorld.IsStitched) return;

        GameObject targetRootGo = GetZoneRoot(targetZone);
        if (targetRootGo == null) return;

        Vector2 oldLocal = new Vector2(playerMover.transform.localPosition.x, playerMover.transform.localPosition.y);
        if (!_modernCityWorld.TryConvertLocalBetweenZones(_currentZone, oldLocal, targetZone, out Vector2 newLocal))
            return;

        Transform targetParent = targetRootGo.transform;
        ModularCityMap25D targetCityMap = _modernCityWorld.GetMapForZone(targetZone);

        playerMover.transform.SetParent(targetParent, false);
        playerMover.transform.localPosition = new Vector3(newLocal.x, newLocal.y, 0f);
        playerMover.SetCityTileMap(targetCityMap);
        playerMover.SetModernCityWorld(_modernCityWorld);
        playerMover.UpdatePlaneDepthSort();

        if (motorcycle != null && motorcycle.IsRiding)
        {
            motorcycle.SyncConnectedCityZone(targetParent, targetCityMap);
        }
        if (CarRide25D.Instance != null && CarRide25D.Instance.IsDriving)
        {
            CarRide25D.Instance.SyncConnectedCityZone(targetParent, targetCityMap);
        }

        _currentZone = targetZone;
        OnZoneEntered?.Invoke(targetZone);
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
        if (OnlineSessionManager25D.IsInActiveMatch) return;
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
        if (OnlineSessionManager25D.IsSessionActive)
        {
            return;
        }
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

        if (_modernCityWorld != null && _modernCityWorld.IsStitched && ModernCityWorld25D.IsConnectedCityZone(_currentZone))
        {
            _modernCityWorld.UpdatePlayerZoneTracking();
        }

        if (_cooldownTimer > 0f)
        {
            _cooldownTimer -= Time.deltaTime;
            return;
        }

        bool canPrompt = !(NPCDrawer25D.Instance != null && NPCDrawer25D.Instance.IsOpen);
        Vector2 playerLocal = new Vector2(playerMover.transform.localPosition.x, playerMover.transform.localPosition.y);

        if (_currentZone == ActiveZone.FantasiaForest)
        {
            if (fantasiaHouseRoot != null && fantasiaForestMap != null)
            {
                Vector2 fhSpawn = fantasiaHouseMap != null ? fantasiaHouseMap.ExitSpawnLocal : fantasiaHouseSpawnPx;
                HandleDoor("door_fh", "Vào Nhà gỗ Fantasia", fantasiaForestMap.CottageDoorLocalPosition, playerLocal, 0.72f, 1.45f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaHouse, fhSpawn, PlayerSpriteAnimator25D.FacingDirection.NE)));
            }
            if (fantasiaCaveRoot != null && fantasiaForestMap != null)
            {
                bool caveLocked = IsZoneLocked(ActiveZone.FantasiaCave, out _, out _);
                string caveLabel = caveLocked ? "🔒 Hang động Elf (Bật Allow Contents)" : "Vào Hang động Elf";
                Vector2 caveSpawn = fantasiaCaveMap != null ? fantasiaCaveMap.SpawnLocalPosition : Vector2.zero;
                HandleDoor("door_cave", caveLabel, fantasiaForestMap.CaveEntranceDoorLocalPosition, playerLocal, 0.92f, 1.85f, canPrompt,
                    () =>
                    {
                        if (!CanEnterZoneOrNotify(ActiveZone.FantasiaCave)) return;
                        StartCoroutine(DoTransition(ActiveZone.FantasiaCave, caveSpawn, PlayerSpriteAnimator25D.FacingDirection.SE));
                    }, allowAutoWalk: !caveLocked);
            }
            if (fantasiaCityRoot != null && fantasiaForestMap != null)
            {
                Vector2 citySpawn = fantasiaCityMap != null ? fantasiaCityMap.SpawnLocalPosition : Vector2.zero;
                HandleDoor("door_city", "Vào Kinh thành Fantasia", fantasiaForestMap.CityGateLocalPosition, playerLocal, 1.15f, 2.25f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaCity, citySpawn, PlayerSpriteAnimator25D.FacingDirection.SE)));
            }
            if (fantasiaJapanRoot != null && fantasiaForestMap != null)
            {
                Vector2 jpSpawn = fantasiaJapanMap != null ? fantasiaJapanMap.SpawnLocalPosition : Vector2.zero;
                HandleDoor("door_japan", "Qua Cổng Torii (Nhật Bản)", fantasiaForestMap.JapanToriiLocalPosition, playerLocal, 1.05f, 2.25f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaJapan, jpSpawn, PlayerSpriteAnimator25D.FacingDirection.NE)));
            }
            if (fantasiaSkeletonRoot != null && fantasiaForestMap != null)
            {
                Vector2 skSpawn = fantasiaSkeletonMap != null ? fantasiaSkeletonMap.SpawnLocalPosition : Vector2.zero;
                HandleDoor("door_skeleton_in", "Vào Lãnh địa Người Xương", fantasiaForestMap.SkeletonGateLocalPosition, playerLocal, 1.15f, 2.40f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaSkeletonRealm, skSpawn, PlayerSpriteAnimator25D.FacingDirection.NW)));
            }
            if (fantasiaIceForestRoot != null && fantasiaForestMap != null)
            {
                Vector2 iceSpawn = fantasiaIceForestMap != null ? fantasiaIceForestMap.SpawnLocalPosition : Vector2.zero;
                HandleDoor("door_ice_in", "Vào Rừng Băng Giá", fantasiaForestMap.IceGateLocalPosition, playerLocal, 1.15f, 2.40f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaIceForest, iceSpawn, PlayerSpriteAnimator25D.FacingDirection.NW)));
            }
            if (fantasiaVanXuanRoot != null && fantasiaForestMap != null)
            {
                Vector2 vxSpawn = fantasiaVanXuanMap != null ? fantasiaVanXuanMap.SpawnLocalPosition : Vector2.zero;
                HandleDoor("door_vanxuan_in", "Vào Vạn Xuân Thành (Tết Cổ)", fantasiaForestMap.VanXuanGateLocalPosition, playerLocal, 1.35f, 2.65f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaVanXuan, vxSpawn, PlayerSpriteAnimator25D.FacingDirection.SW)));
            }
            if (fantasiaDragonCaveRoot != null && fantasiaForestMap != null)
            {
                Vector2 dcSpawn = fantasiaDragonCaveMap != null ? fantasiaDragonCaveMap.SpawnLocalPosition : Vector2.zero;
                HandleDoor("door_dragon_cave_in", "Vào Hang Rồng (Nguy hiểm)", fantasiaForestMap.DragonCaveLocalPosition, playerLocal, 1.25f, 2.55f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaDragonCave, dcSpawn, PlayerSpriteAnimator25D.FacingDirection.NE)));
            }
        }
        else if (_currentZone == ActiveZone.FantasiaDragonCave)
        {
            if (fantasiaForestRoot != null && fantasiaDragonCaveMap != null)
            {
                Vector2 retForest = fantasiaForestMap != null ? fantasiaForestMap.DragonCaveExitSpawnLocalPosition : Vector2.zero;
                HandleDoor("door_dragon_cave_out", "Ra Rừng Fantasia", fantasiaDragonCaveMap.ExitGateLocalPosition, playerLocal, 1.25f, 2.55f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaForest, retForest, PlayerSpriteAnimator25D.FacingDirection.SW)));
            }
        }
        else if (_currentZone == ActiveZone.FantasiaVanXuan)
        {
            if (fantasiaForestRoot != null && fantasiaVanXuanMap != null)
            {
                Vector2 retForest = fantasiaForestMap != null ? fantasiaForestMap.VanXuanExitSpawnLocalPosition : Vector2.zero;
                HandleDoor("door_vanxuan_out", "Về Rừng Fantasia", fantasiaVanXuanMap.ExitGateLocalPosition, playerLocal, 1.35f, 2.65f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaForest, retForest, PlayerSpriteAnimator25D.FacingDirection.NE)));
            }
            if (fantasiaGrandPlainsRoot != null && fantasiaVanXuanMap != null)
            {
                Vector2 plSpawn = fantasiaGrandPlainsMap != null ? fantasiaGrandPlainsMap.VanXuanExitSpawnLocalPosition : Vector2.zero;
                HandleDoor("door_vanxuan_to_plains", "Ra Đại Đồng Bằng Fantasia", fantasiaVanXuanMap.PlainsGateLocalPosition, playerLocal, 1.35f, 2.65f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaGrandPlains, plSpawn, PlayerSpriteAnimator25D.FacingDirection.SE)));
            }
            if (fantasiaVanXuanPalaceRoot != null && fantasiaVanXuanMap != null)
            {
                Vector2 vxpSpawn = fantasiaVanXuanPalaceMap != null ? fantasiaVanXuanPalaceMap.ExitSpawnLocal : Vector2.zero;
                HandleDoor("door_vanxuan_palace_in", "Vào Hoàng Cung Vạn Xuân", fantasiaVanXuanMap.PalaceDoorTriggerLocal, playerLocal, 1.15f, 2.40f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaVanXuanPalace, vxpSpawn, PlayerSpriteAnimator25D.FacingDirection.SE)));
            }
        }
        else if (_currentZone == ActiveZone.FantasiaVanXuanPalace)
        {
            if (fantasiaVanXuanRoot != null && fantasiaVanXuanPalaceMap != null)
            {
                Vector2 outVx = fantasiaVanXuanMap != null ? fantasiaVanXuanMap.PalaceDoorSpawnLocal : Vector2.zero;
                HandleDoor("door_vanxuan_palace_out", "Ra Vạn Xuân Thành", fantasiaVanXuanPalaceMap.ExitTriggerLocal, playerLocal, 0.65f, 1.50f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaVanXuan, outVx, PlayerSpriteAnimator25D.FacingDirection.SE)));
            }
        }
        else if (_currentZone == ActiveZone.FantasiaIceForest)
        {
            if (fantasiaForestRoot != null && fantasiaIceForestMap != null)
            {
                Vector2 retForest = fantasiaForestMap != null ? fantasiaForestMap.IceExitSpawnLocalPosition : Vector2.zero;
                HandleDoor("door_ice_out", "Về Rừng Fantasia", fantasiaIceForestMap.ExitGateLocalPosition, playerLocal, 1.15f, 2.40f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaForest, retForest, PlayerSpriteAnimator25D.FacingDirection.SE)));
            }
            if (fantasiaIceCityRoot != null && fantasiaIceForestMap != null)
            {
                Vector2 citySpawn = fantasiaIceCityMap != null ? fantasiaIceCityMap.SpawnLocalPosition : Vector2.zero;
                HandleDoor("door_ice_city_in", "Vào Thành phố Băng Giá", fantasiaIceForestMap.IceCityGateLocalPosition, playerLocal, 1.15f, 2.40f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaIceCity, citySpawn, PlayerSpriteAnimator25D.FacingDirection.NW)));
            }
            if (fantasiaChinaRoot != null && fantasiaIceForestMap != null)
            {
                Vector2 chinaSpawn = fantasiaChinaMap != null ? fantasiaChinaMap.IceForestExitSpawnLocalPosition : Vector2.zero;
                HandleDoor("door_ice_forest_to_china", "Vào Trung Nguyên Cổ Đại", fantasiaIceForestMap.ChinaGateLocalPosition, playerLocal, 1.15f, 2.40f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaChina, chinaSpawn, PlayerSpriteAnimator25D.FacingDirection.NE)));
            }
        }
        else if (_currentZone == ActiveZone.FantasiaIceCity)
        {
            if (fantasiaIceForestRoot != null && fantasiaIceCityMap != null)
            {
                Vector2 retIceForest = fantasiaIceForestMap != null ? fantasiaIceForestMap.IceCityExitSpawnLocalPosition : Vector2.zero;
                HandleDoor("door_ice_city_out", "Về Rừng Băng Giá", fantasiaIceCityMap.ExitGateLocalPosition, playerLocal, 1.15f, 2.40f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaIceForest, retIceForest, PlayerSpriteAnimator25D.FacingDirection.SE)));
            }
            if (fantasiaBeachRoot != null && fantasiaIceCityMap != null)
            {
                Vector2 bSpawn = fantasiaBeachMap != null ? fantasiaBeachMap.SpawnLocalPosition : Vector2.zero;
                HandleDoor("door_beach_in", "Ra Bãi Biển Thiên Đường", fantasiaIceCityMap.BeachGateLocalPosition, playerLocal, 1.15f, 2.40f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaBeach, bSpawn, PlayerSpriteAnimator25D.FacingDirection.NE)));
            }
            if (fantasiaBrutalCityRoot != null && fantasiaIceCityMap != null)
            {
                Vector2 brSpawn = fantasiaBrutalCityMap != null ? fantasiaBrutalCityMap.SpawnLocalPosition : Vector2.zero;
                HandleDoor("door_brutal_in", "Vào Thành Phố Bê Tông (Brutalism)", fantasiaIceCityMap.BrutalGateLocalPosition, playerLocal, 1.25f, 2.60f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaBrutalCity, brSpawn, PlayerSpriteAnimator25D.FacingDirection.NW)));
            }
        }
        else if (_currentZone == ActiveZone.FantasiaBrutalCity)
        {
            if (fantasiaIceCityRoot != null && fantasiaBrutalCityMap != null)
            {
                Vector2 retIceCity = fantasiaIceCityMap != null ? fantasiaIceCityMap.BrutalExitSpawnLocalPosition : Vector2.zero;
                HandleDoor("door_brutal_out", "Về Thành phố Băng Giá", fantasiaBrutalCityMap.ExitGateLocalPosition, playerLocal, 1.25f, 2.60f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaIceCity, retIceCity, PlayerSpriteAnimator25D.FacingDirection.SE)));
            }
        }
        else if (_currentZone == ActiveZone.FantasiaBeach)
        {
            if (fantasiaIceCityRoot != null && fantasiaBeachMap != null)
            {
                Vector2 retIceCity = fantasiaIceCityMap != null ? fantasiaIceCityMap.BeachExitSpawnLocalPosition : Vector2.zero;
                HandleDoor("door_beach_out", "Về Thành phố Băng Giá", fantasiaBeachMap.ExitGateLocalPosition, playerLocal, 1.15f, 2.40f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaIceCity, retIceCity, PlayerSpriteAnimator25D.FacingDirection.SW)));
            }
            if (fantasiaChinaRoot != null && fantasiaBeachMap != null)
            {
                Vector2 cSpawn = fantasiaChinaMap != null ? fantasiaChinaMap.SpawnLocalPosition : Vector2.zero;
                HandleDoor("door_china_in", "Vào Trung Nguyên Cổ Đại", fantasiaBeachMap.ChinaGateLocalPosition, playerLocal, 1.15f, 2.40f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaChina, cSpawn, PlayerSpriteAnimator25D.FacingDirection.SE)));
            }
        }
        else if (_currentZone == ActiveZone.FantasiaChina)
        {
            if (fantasiaBeachRoot != null && fantasiaChinaMap != null)
            {
                Vector2 retBeach = fantasiaBeachMap != null ? fantasiaBeachMap.ChinaExitSpawnLocalPosition : Vector2.zero;
                HandleDoor("door_china_out", "Về Bãi Biển Thiên Đường", fantasiaChinaMap.ExitGateLocalPosition, playerLocal, 1.15f, 2.40f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaBeach, retBeach, PlayerSpriteAnimator25D.FacingDirection.NW)));
            }
            if (fantasiaIceForestRoot != null && fantasiaChinaMap != null)
            {
                Vector2 iceSpawn = fantasiaIceForestMap != null ? fantasiaIceForestMap.ChinaExitSpawnLocalPosition : Vector2.zero;
                HandleDoor("door_china_to_ice_forest", "Vào Rừng Băng Giá", fantasiaChinaMap.IceForestGateLocalPosition, playerLocal, 1.15f, 2.40f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaIceForest, iceSpawn, PlayerSpriteAnimator25D.FacingDirection.SW)));
            }
            if (fantasiaMikoShrineRoot != null && fantasiaChinaMap != null)
            {
                Vector2 mikoSpawn = fantasiaMikoShrineMap != null ? fantasiaMikoShrineMap.ChinaExitSpawnLocalPosition : Vector2.zero;
                HandleDoor("door_china_to_miko", "Vào Đền Thờ Miko", fantasiaChinaMap.MikoGateLocalPosition, playerLocal, 1.15f, 2.40f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaMikoShrine, mikoSpawn, PlayerSpriteAnimator25D.FacingDirection.NE)));
            }
        }
        else if (_currentZone == ActiveZone.FantasiaSkeletonRealm)
        {
            if (fantasiaForestRoot != null && fantasiaSkeletonMap != null)
            {
                Vector2 retForest = fantasiaForestMap != null ? fantasiaForestMap.SkeletonExitSpawnLocalPosition : Vector2.zero;
                HandleDoor("door_skeleton_out", "Về Trại Goblin (Rừng)", fantasiaSkeletonMap.ExitGateLocalPosition, playerLocal, 1.15f, 2.40f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaForest, retForest, PlayerSpriteAnimator25D.FacingDirection.SE)));
            }
            if (fantasiaSkeletonCastleRoot != null && fantasiaSkeletonMap != null)
            {
                Vector2 scSpawn = fantasiaSkeletonCastleMap != null ? fantasiaSkeletonCastleMap.ExitSpawnLocal : Vector2.zero;
                HandleDoor("door_skeleton_castle_in", "Vào Lâu Đài Xương", fantasiaSkeletonMap.CitadelDoorLocalPosition, playerLocal, 1.35f, 2.60f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaSkeletonCastle, scSpawn, PlayerSpriteAnimator25D.FacingDirection.SE)));
            }
        }
        else if (_currentZone == ActiveZone.FantasiaSkeletonCastle)
        {
            if (fantasiaSkeletonRoot != null && fantasiaSkeletonCastleMap != null)
            {
                Vector2 outSkel = fantasiaSkeletonMap != null ? fantasiaSkeletonMap.CitadelExitSpawnLocalPosition : Vector2.zero;
                HandleDoor("door_skeleton_castle_out", "Ra Lãnh địa Người Xương", fantasiaSkeletonCastleMap.ExitTriggerLocal, playerLocal, 0.65f, 1.50f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaSkeletonRealm, outSkel, PlayerSpriteAnimator25D.FacingDirection.SW)));
            }
        }
        else if (_currentZone == ActiveZone.FantasiaJapan)
        {
            if (fantasiaForestRoot != null && fantasiaJapanMap != null)
            {
                Vector2 retPos = fantasiaForestMap != null ? fantasiaForestMap.JapanToriiExitSpawnLocalPosition : Vector2.zero;
                HandleDoor("door_japan_out", "Về Rừng Fantasia", fantasiaJapanMap.ExitToriiLocalPosition, playerLocal, 1.05f, 2.25f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaForest, retPos, PlayerSpriteAnimator25D.FacingDirection.SW)));
            }
            if (fantasiaNinjaRoot != null && fantasiaJapanMap != null)
            {
                bool ninjaLocked = IsZoneLocked(ActiveZone.FantasiaNinjaVillage, out _, out _);
                string ninjaLabel = ninjaLocked ? "🔒 Làng Ninja (Bật Allow Contents)" : "Vào Làng Ninja";
                Vector2 nSpawn = fantasiaNinjaMap != null ? fantasiaNinjaMap.SpawnLocalPosition : Vector2.zero;
                HandleDoor("door_ninja_in", ninjaLabel, fantasiaJapanMap.NinjaGateLocalPosition, playerLocal, 1.15f, 2.40f, canPrompt,
                    () =>
                    {
                        if (!CanEnterZoneOrNotify(ActiveZone.FantasiaNinjaVillage)) return;
                        StartCoroutine(DoTransition(ActiveZone.FantasiaNinjaVillage, nSpawn, PlayerSpriteAnimator25D.FacingDirection.SE));
                    }, allowAutoWalk: !ninjaLocked);
            }
            if (fantasiaMikoShrineRoot != null && fantasiaJapanMap != null)
            {
                Vector2 mSpawn = fantasiaMikoShrineMap != null ? fantasiaMikoShrineMap.SpawnLocalPosition : Vector2.zero;
                HandleDoor("door_miko_in", "Vào Ngôi Đền Miko", fantasiaJapanMap.MikoGateLocalPosition, playerLocal, 1.15f, 2.40f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaMikoShrine, mSpawn, PlayerSpriteAnimator25D.FacingDirection.NW)));
            }
            if (fantasiaJapanCastleRoot != null && fantasiaJapanMap != null)
            {
                Vector2 jcSpawn = fantasiaJapanCastleMap != null ? fantasiaJapanCastleMap.ExitSpawnLocal : Vector2.zero;
                HandleDoor("door_japan_castle_in", "Vào Thành Hoa Anh Đào", fantasiaJapanMap.ShrineDoorLocalPosition, playerLocal, 1.25f, 2.50f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaJapanCastle, jcSpawn, PlayerSpriteAnimator25D.FacingDirection.SE)));
            }
        }
        else if (_currentZone == ActiveZone.FantasiaJapanCastle)
        {
            if (fantasiaJapanRoot != null && fantasiaJapanCastleMap != null)
            {
                Vector2 outJp = fantasiaJapanMap != null ? fantasiaJapanMap.ShrineExitSpawnLocalPosition : Vector2.zero;
                HandleDoor("door_japan_castle_out", "Ra Xứ Hoa Anh Đào", fantasiaJapanCastleMap.ExitTriggerLocal, playerLocal, 0.65f, 1.50f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaJapan, outJp, PlayerSpriteAnimator25D.FacingDirection.SW)));
            }
        }
        else if (_currentZone == ActiveZone.FantasiaMikoShrine)
        {
            if (fantasiaJapanRoot != null && fantasiaMikoShrineMap != null)
            {
                Vector2 retJapan = fantasiaJapanMap != null ? fantasiaJapanMap.MikoExitSpawnLocalPosition : Vector2.zero;
                HandleDoor("door_miko_out", "Về Xứ Hoa Anh Đào", fantasiaMikoShrineMap.ExitGateLocalPosition, playerLocal, 1.15f, 2.40f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaJapan, retJapan, PlayerSpriteAnimator25D.FacingDirection.SE)));
            }
            if (fantasiaChinaRoot != null && fantasiaMikoShrineMap != null)
            {
                Vector2 chinaSpawn = fantasiaChinaMap != null ? fantasiaChinaMap.MikoExitSpawnLocalPosition : Vector2.zero;
                HandleDoor("door_miko_to_china", "Vào Trung Nguyên Cổ Đại", fantasiaMikoShrineMap.ChinaGateLocalPosition, playerLocal, 1.15f, 2.40f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaChina, chinaSpawn, PlayerSpriteAnimator25D.FacingDirection.SW)));
            }
            if (fantasiaMikoHallRoot != null && fantasiaMikoShrineMap != null)
            {
                Vector2 mhSpawn = fantasiaMikoHallMap != null ? fantasiaMikoHallMap.ExitSpawnLocal : Vector2.zero;
                HandleDoor("door_miko_hall_in", "Vào Chính Điện Miko", fantasiaMikoShrineMap.MainHallDoorLocalPosition, playerLocal, 1.25f, 2.50f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaMikoHall, mhSpawn, PlayerSpriteAnimator25D.FacingDirection.SE)));
            }
        }
        else if (_currentZone == ActiveZone.FantasiaMikoHall)
        {
            if (fantasiaMikoShrineRoot != null && fantasiaMikoHallMap != null)
            {
                Vector2 outMiko = fantasiaMikoShrineMap != null ? fantasiaMikoShrineMap.MainHallExitSpawnLocalPosition : Vector2.zero;
                HandleDoor("door_miko_hall_out", "Ra Đền Thờ Miko", fantasiaMikoHallMap.ExitTriggerLocal, playerLocal, 0.65f, 1.50f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaMikoShrine, outMiko, PlayerSpriteAnimator25D.FacingDirection.SW)));
            }
        }
        else if (_currentZone == ActiveZone.FantasiaNinjaVillage)
        {
            if (fantasiaJapanRoot != null && fantasiaNinjaMap != null)
            {
                Vector2 retJapan = fantasiaJapanMap != null ? fantasiaJapanMap.NinjaExitSpawnLocalPosition : Vector2.zero;
                HandleDoor("door_ninja_out", "Về Xứ Hoa Anh Đào", fantasiaNinjaMap.ExitGateLocalPosition, playerLocal, 1.15f, 2.40f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaJapan, retJapan, PlayerSpriteAnimator25D.FacingDirection.SW)));
            }
            if (fantasiaNinjaCastleRoot != null && fantasiaNinjaMap != null)
            {
                Vector2 ncSpawn = fantasiaNinjaCastleMap != null ? fantasiaNinjaCastleMap.ExitSpawnLocal : Vector2.zero;
                HandleDoor("door_ninja_castle_in", "Vào Thành Ninja (Phủ Ảnh)", fantasiaNinjaMap.DojoDoorLocalPosition, playerLocal, 1.25f, 2.50f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaNinjaCastle, ncSpawn, PlayerSpriteAnimator25D.FacingDirection.SE)));
            }
        }
        else if (_currentZone == ActiveZone.FantasiaNinjaCastle)
        {
            if (fantasiaNinjaRoot != null && fantasiaNinjaCastleMap != null)
            {
                Vector2 outNinja = fantasiaNinjaMap != null ? fantasiaNinjaMap.DojoExitSpawnLocalPosition : Vector2.zero;
                HandleDoor("door_ninja_castle_out", "Ra Làng Ninja", fantasiaNinjaCastleMap.ExitTriggerLocal, playerLocal, 0.65f, 1.50f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaNinjaVillage, outNinja, PlayerSpriteAnimator25D.FacingDirection.SW)));
            }
        }
        else if (_currentZone == ActiveZone.FantasiaCity)
        {
            if (fantasiaForestRoot != null && fantasiaCityMap != null)
            {
                Vector2 outPos = fantasiaForestMap != null ? fantasiaForestMap.CityGateExitSpawnLocalPosition : Vector2.zero;
                HandleDoor("door_city_out", "Ra Cánh đồng & Rừng", fantasiaCityMap.ExitGateLocalPosition, playerLocal, 1.15f, 2.25f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaForest, outPos, PlayerSpriteAnimator25D.FacingDirection.NW)));
            }
            if (fantasiaArenaRoot != null && fantasiaCityMap != null)
            {
                Vector2 aSpawn = fantasiaArenaMap != null ? fantasiaArenaMap.SpawnLocalPosition : Vector2.zero;
                HandleDoor("door_arena", "Vào Đấu trường Hoàng gia", fantasiaCityMap.ArenaGateLocalPosition, playerLocal, 1.25f, 2.35f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaArena, aSpawn, PlayerSpriteAnimator25D.FacingDirection.SE)));
            }
            if (fantasiaCastleRoot != null && fantasiaCityMap != null)
            {
                Vector2 cSpawn = fantasiaCastleMap != null ? fantasiaCastleMap.ExitSpawnLocal : Vector2.zero;
                HandleDoor("door_castle", "Vào Lâu đài Hoàng gia", fantasiaCityMap.CastleDoorLocalPosition, playerLocal, 1.25f, 2.40f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaCastle, cSpawn, PlayerSpriteAnimator25D.FacingDirection.SE)));
            }
            if (fantasiaPrisonRoot != null && fantasiaCityMap != null)
            {
                Vector2 pSpawn = fantasiaPrisonMap != null ? fantasiaPrisonMap.ExitSpawnLocal : Vector2.zero;
                HandleDoor("door_prison_in", "Vào Nhà tù Kinh thành", fantasiaCityMap.PrisonDoorLocalPosition, playerLocal, 1.25f, 2.40f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaPrison, pSpawn, PlayerSpriteAnimator25D.FacingDirection.SE)));
            }
            if (fantasiaGrandPlainsRoot != null && fantasiaCityMap != null)
            {
                Vector2 plSpawn = fantasiaGrandPlainsMap != null ? fantasiaGrandPlainsMap.SpawnLocalPosition : Vector2.zero;
                HandleDoor("door_city_to_plains", "Ra Đại Đồng Bằng Fantasia", fantasiaCityMap.PlainsGateLocalPosition, playerLocal, 1.25f, 2.55f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaGrandPlains, plSpawn, PlayerSpriteAnimator25D.FacingDirection.SW)));
            }
        }
        else if (_currentZone == ActiveZone.FantasiaGrandPlains)
        {
            if (fantasiaCityRoot != null && fantasiaGrandPlainsMap != null)
            {
                Vector2 outPos = fantasiaCityMap != null ? fantasiaCityMap.PlainsExitSpawnLocalPosition : Vector2.zero;
                HandleDoor("door_plains_to_city", "Về Kinh thành Fantasia", fantasiaGrandPlainsMap.ExitGateLocalPosition, playerLocal, 1.30f, 2.65f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaCity, outPos, PlayerSpriteAnimator25D.FacingDirection.NE)));
            }
            if (fantasiaCentaurVillageRoot != null && fantasiaGrandPlainsMap != null)
            {
                Vector2 cvSpawn = fantasiaCentaurVillageMap != null ? fantasiaCentaurVillageMap.SpawnLocalPosition : Vector2.zero;
                HandleDoor("door_plains_to_centaur", "Vào Làng Nhân Mã", fantasiaGrandPlainsMap.CentaurGateLocalPosition, playerLocal, 1.35f, 2.75f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaCentaurVillage, cvSpawn, PlayerSpriteAnimator25D.FacingDirection.SW)));
            }
            if (fantasiaVanXuanRoot != null && fantasiaGrandPlainsMap != null)
            {
                Vector2 vxSpawn = fantasiaVanXuanMap != null ? fantasiaVanXuanMap.PlainsExitSpawnLocalPosition : Vector2.zero;
                HandleDoor("door_plains_to_vanxuan", "Vào Vạn Xuân Thành", fantasiaGrandPlainsMap.VanXuanGateLocalPosition, playerLocal, 1.35f, 2.75f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaVanXuan, vxSpawn, PlayerSpriteAnimator25D.FacingDirection.NW)));
            }
            if (fantasiaAmazonRoot != null && fantasiaGrandPlainsMap != null)
            {
                Vector2 amzSpawn = fantasiaAmazonMap != null ? fantasiaAmazonMap.PlainsExitSpawnLocalPosition : Vector2.zero;
                HandleDoor("door_plains_to_amazon", "Vào Rừng Rậm Amazon", fantasiaGrandPlainsMap.AmazonGateLocalPosition, playerLocal, 1.35f, 2.75f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaAmazon, amzSpawn, PlayerSpriteAnimator25D.FacingDirection.SE)));
            }
        }
        else if (_currentZone == ActiveZone.FantasiaCentaurVillage)
        {
            if (fantasiaGrandPlainsRoot != null && fantasiaCentaurVillageMap != null)
            {
                Vector2 plBack = fantasiaGrandPlainsMap != null ? fantasiaGrandPlainsMap.CentaurExitSpawnLocalPosition : Vector2.zero;
                HandleDoor("door_centaur_to_plains", "Ra Đại Đồng Bằng Fantasia", fantasiaCentaurVillageMap.ExitGateLocalPosition, playerLocal, 1.35f, 2.75f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaGrandPlains, plBack, PlayerSpriteAnimator25D.FacingDirection.NE)));
            }
        }
        else if (_currentZone == ActiveZone.FantasiaPrison)
        {
            if (fantasiaCityRoot != null && fantasiaPrisonMap != null)
            {
                Vector2 outPos = fantasiaCityMap != null ? fantasiaCityMap.PrisonExitSpawnLocalPosition : Vector2.zero;
                HandleDoor("door_prison_out", "Ra Kinh thành Fantasia", fantasiaPrisonMap.ExitTriggerLocal, playerLocal, 0.65f, 1.45f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaCity, outPos, PlayerSpriteAnimator25D.FacingDirection.SW)));
            }
            if (fantasiaPrisonMap != null)
            {
                FantasiaPrisonBasementMap25D b1Map = GetPrisonBasementMap(1);
                if (b1Map != null)
                {
                    Vector2 downSpawn = b1Map.StairsUpSpawnLocal;
                    HandleDoor("stairs_prison_b0_down", "Xuống Tầng hầm B1 (Khu Giam Thường)", fantasiaPrisonMap.StairsDownLocal, playerLocal, 1.05f, 2.25f, canPrompt,
                        () => StartCoroutine(DoTransition(ActiveZone.FantasiaPrisonB1, downSpawn, PlayerSpriteAnimator25D.FacingDirection.SE)));
                }
            }
        }
        else if (IsPrisonBasementZone(_currentZone))
        {
            int lvl = GetPrisonBasementLevel(_currentZone);
            FantasiaPrisonBasementMap25D curMap = GetPrisonBasementMap(lvl);
            if (curMap != null)
            {
                if (lvl == 1 && fantasiaPrisonMap != null)
                {
                    Vector2 upSpawn = fantasiaPrisonMap.StairsDownSpawnLocal;
                    HandleDoor("stairs_prison_b1_up", "Lên Nhà tù Kinh thành (B0)", curMap.StairsUpLocal, playerLocal, 1.05f, 2.25f, canPrompt,
                        () => StartCoroutine(DoTransition(ActiveZone.FantasiaPrison, upSpawn, PlayerSpriteAnimator25D.FacingDirection.SW)));
                }
                else if (lvl > 1)
                {
                    FantasiaPrisonBasementMap25D prevMap = GetPrisonBasementMap(lvl - 1);
                    if (prevMap != null)
                    {
                        ActiveZone prevZone = GetPrisonBasementZone(lvl - 1);
                        Vector2 upSpawn = prevMap.StairsDownSpawnLocal;
                        HandleDoor($"stairs_prison_b{lvl}_up", $"Lên Tầng hầm B{lvl - 1}", curMap.StairsUpLocal, playerLocal, 1.05f, 2.25f, canPrompt,
                            () => StartCoroutine(DoTransition(prevZone, upSpawn, PlayerSpriteAnimator25D.FacingDirection.SW)));
                    }
                }
                if (curMap.HasStairsDown && lvl < 5)
                {
                    FantasiaPrisonBasementMap25D nextMap = GetPrisonBasementMap(lvl + 1);
                    if (nextMap != null)
                    {
                        ActiveZone nextZone = GetPrisonBasementZone(lvl + 1);
                        Vector2 downSpawn = nextMap.StairsUpSpawnLocal;
                        HandleDoor($"stairs_prison_b{lvl}_down", $"Xuống Tầng hầm B{lvl + 1}", curMap.StairsDownLocal, playerLocal, 1.05f, 2.25f, canPrompt,
                            () => StartCoroutine(DoTransition(nextZone, downSpawn, PlayerSpriteAnimator25D.FacingDirection.SE)));
                    }
                }
            }
        }
        else if (_currentZone == ActiveZone.FantasiaCastle)
        {
            if (fantasiaCityRoot != null && fantasiaCastleMap != null)
            {
                Vector2 outPos = fantasiaCityMap != null ? fantasiaCityMap.CastleExitSpawnLocalPosition : Vector2.zero;
                HandleDoor("door_castle_out", "Ra Kinh thành Fantasia", fantasiaCastleMap.ExitTriggerLocal, playerLocal, 0.60f, 1.40f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaCity, outPos, PlayerSpriteAnimator25D.FacingDirection.SW)));
            }
        }
        else if (_currentZone == ActiveZone.FantasiaArena)
        {
            if (fantasiaCityRoot != null && fantasiaArenaMap != null)
            {
                Vector2 outPos = fantasiaCityMap != null ? fantasiaCityMap.ArenaExitSpawnLocalPosition : Vector2.zero;
                HandleDoor("door_arena_out", "Ra Kinh thành Fantasia", fantasiaArenaMap.ExitGateLocalPosition, playerLocal, 1.25f, 2.35f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaCity, outPos, PlayerSpriteAnimator25D.FacingDirection.NW)));
            }
            if (fantasiaDesertRoot != null && fantasiaArenaMap != null)
            {
                Vector2 dSpawn = fantasiaDesertMap != null ? fantasiaDesertMap.SpawnLocalPosition : Vector2.zero;
                HandleDoor("door_desert_in", "Vào Sa Mạc Hoàng Kim", fantasiaArenaMap.DesertGateLocalPosition, playerLocal, 1.25f, 2.50f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaDesert, dSpawn, PlayerSpriteAnimator25D.FacingDirection.SE)));
            }
            if (fantasiaAmazonRoot != null && fantasiaArenaMap != null)
            {
                Vector2 amSpawn = fantasiaAmazonMap != null ? fantasiaAmazonMap.SpawnLocalPosition : Vector2.zero;
                HandleDoor("door_amazon_in", "Vào Rừng Rậm Amazon", fantasiaArenaMap.AmazonGateLocalPosition, playerLocal, 1.55f, 2.85f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaAmazon, amSpawn, PlayerSpriteAnimator25D.FacingDirection.SW)));
            }
            if (fantasiaArenaKeepRoot != null && fantasiaArenaMap != null)
            {
                Vector2 kSpawn = fantasiaArenaKeepMap != null ? fantasiaArenaKeepMap.ExitSpawnLocal : Vector2.zero;
                HandleDoor("door_arena_keep_in", "Vào Lâu đài Đấu trường", fantasiaArenaMap.KeepDoorLocalPosition, playerLocal, 1.45f, 2.65f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaArenaKeep, kSpawn, PlayerSpriteAnimator25D.FacingDirection.SE)));
            }
        }
        else if (_currentZone == ActiveZone.FantasiaArenaKeep)
        {
            if (fantasiaArenaRoot != null && fantasiaArenaKeepMap != null)
            {
                Vector2 outPos = fantasiaArenaMap != null ? fantasiaArenaMap.KeepExitSpawnLocalPosition : Vector2.zero;
                HandleDoor("door_arena_keep_out", "Ra Đấu trường Hoàng gia", fantasiaArenaKeepMap.ExitTriggerLocal, playerLocal, 0.60f, 1.45f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaArena, outPos, PlayerSpriteAnimator25D.FacingDirection.SW)));
            }
            if (fantasiaArenaBasementRoot != null && fantasiaArenaKeepMap != null)
            {
                Vector2 bSpawn = fantasiaArenaBasementMap != null ? fantasiaArenaBasementMap.ExitSpawnLocal : Vector2.zero;
                HandleDoor("door_arena_basement_in", "Xuống Tầng hầm Đấu trường", fantasiaArenaKeepMap.BasementDoorLocalPosition, playerLocal, 0.72f, 1.65f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaArenaBasement, bSpawn, PlayerSpriteAnimator25D.FacingDirection.SE)));
            }
        }
        else if (_currentZone == ActiveZone.FantasiaArenaBasement)
        {
            if (fantasiaArenaKeepRoot != null && fantasiaArenaBasementMap != null)
            {
                Vector2 outPos = fantasiaArenaKeepMap != null ? fantasiaArenaKeepMap.BasementExitSpawnLocalPosition : Vector2.zero;
                HandleDoor("door_arena_basement_out", "Lên Đại điện Đấu trường", fantasiaArenaBasementMap.ExitTriggerLocal, playerLocal, 0.60f, 1.45f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaArenaKeep, outPos, PlayerSpriteAnimator25D.FacingDirection.SW)));
            }
        }
        else if (_currentZone == ActiveZone.FantasiaDesert)
        {
            if (fantasiaArenaRoot != null && fantasiaDesertMap != null)
            {
                Vector2 retArena = fantasiaArenaMap != null ? fantasiaArenaMap.DesertExitSpawnLocalPosition : Vector2.zero;
                HandleDoor("door_desert_out", "Về Đấu trường Hoàng gia", fantasiaDesertMap.ExitGateLocalPosition, playerLocal, 1.25f, 2.50f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaArena, retArena, PlayerSpriteAnimator25D.FacingDirection.NW)));
            }
            if (fantasiaPyramidInteriorRoot != null && fantasiaDesertMap != null)
            {
                Vector2 pyrSpawn = fantasiaPyramidInteriorMap != null ? fantasiaPyramidInteriorMap.ExitSpawnLocal : Vector2.zero;
                HandleDoor("door_pyramid_in", "Vào Kim Tự Tháp", fantasiaDesertMap.PyramidDoorLocalPosition, playerLocal, 1.40f, 2.75f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaPyramidInterior, pyrSpawn, PlayerSpriteAnimator25D.FacingDirection.SE)));
            }
        }
        else if (_currentZone == ActiveZone.FantasiaPyramidInterior)
        {
            if (fantasiaDesertRoot != null && fantasiaPyramidInteriorMap != null)
            {
                Vector2 outDesert = fantasiaDesertMap != null ? fantasiaDesertMap.PyramidExitSpawnLocalPosition : Vector2.zero;
                HandleDoor("door_pyramid_out", "Ra Sa Mạc Hoàng Kim", fantasiaPyramidInteriorMap.ExitTriggerLocal, playerLocal, 0.65f, 1.50f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaDesert, outDesert, PlayerSpriteAnimator25D.FacingDirection.SW)));
            }
            if (fantasiaPyramidInteriorMap != null)
            {
                EnsurePyramidFloorRoots();
                var b1 = GetPyramidFloorMap(1);
                if (b1 != null)
                {
                    Vector2 downSpawn = b1.StairsUpSpawnLocal;
                    HandleDoor("stairs_pyramid_f1_down", "Xuống Tầng hầm B1 (Hành Lang Bọ Hung)", fantasiaPyramidInteriorMap.StairsDownLocal, playerLocal, 1.05f, 2.25f, canPrompt,
                        () => StartCoroutine(DoTransition(ActiveZone.FantasiaPyramidB1, downSpawn, PlayerSpriteAnimator25D.FacingDirection.SE)));
                }
            }
        }
        else if (IsPyramidFloorZone(_currentZone))
        {
            EnsurePyramidFloorRoots();
            int lvl = GetPyramidFloorLevel(_currentZone);
            var curMap = GetPyramidFloorMap(lvl);
            if (curMap != null)
            {
                if (lvl == 1 && fantasiaPyramidInteriorMap != null)
                {
                    Vector2 upSpawn = fantasiaPyramidInteriorMap.StairsDownSpawnLocal;
                    HandleDoor("stairs_pyramid_b1_up", "Lên Đại Sảnh Lăng Mộ (Tầng 1)", curMap.StairsUpLocal, playerLocal, 1.05f, 2.25f, canPrompt,
                        () => StartCoroutine(DoTransition(ActiveZone.FantasiaPyramidInterior, upSpawn, PlayerSpriteAnimator25D.FacingDirection.SW)));
                }
                else if (lvl > 1)
                {
                    var prevMap = GetPyramidFloorMap(lvl - 1);
                    if (prevMap != null)
                    {
                        ActiveZone prevZone = GetPyramidFloorZone(lvl - 1);
                        Vector2 upSpawn = prevMap.StairsDownSpawnLocal;
                        HandleDoor($"stairs_pyramid_b{lvl}_up", $"Lên Tầng hầm B{lvl - 1}", curMap.StairsUpLocal, playerLocal, 1.05f, 2.25f, canPrompt,
                            () => StartCoroutine(DoTransition(prevZone, upSpawn, PlayerSpriteAnimator25D.FacingDirection.SW)));
                    }
                }
                if (curMap.HasStairsDown && lvl < 3)
                {
                    var nextMap = GetPyramidFloorMap(lvl + 1);
                    if (nextMap != null)
                    {
                        ActiveZone nextZone = GetPyramidFloorZone(lvl + 1);
                        Vector2 downSpawn = nextMap.StairsUpSpawnLocal;
                        HandleDoor($"stairs_pyramid_b{lvl}_down", $"Xuống Tầng hầm B{lvl + 1}", curMap.StairsDownLocal, playerLocal, 1.05f, 2.25f, canPrompt,
                            () => StartCoroutine(DoTransition(nextZone, downSpawn, PlayerSpriteAnimator25D.FacingDirection.SE)));
                    }
                }
            }
        }
        else if (_currentZone == ActiveZone.FantasiaAmazon)
        {
            if (fantasiaArenaRoot != null && fantasiaAmazonMap != null)
            {
                Vector2 retArena = fantasiaArenaMap != null ? fantasiaArenaMap.AmazonExitSpawnLocalPosition : Vector2.zero;
                HandleDoor("door_amazon_out", "Về Đấu trường Hoàng gia", fantasiaAmazonMap.ExitGateLocalPosition, playerLocal, 1.55f, 2.85f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaArena, retArena, PlayerSpriteAnimator25D.FacingDirection.NE)));
            }
            if (fantasiaMinotaurCaveRoot != null && fantasiaAmazonMap != null)
            {
                Vector2 mcSpawn = fantasiaMinotaurCaveMap != null ? fantasiaMinotaurCaveMap.SpawnLocalPosition : Vector2.zero;
                HandleDoor("door_minotaur_cave_in", "Vào Hang Minotaur", fantasiaAmazonMap.MinotaurCaveLocalPosition, playerLocal, 1.55f, 2.95f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaMinotaurCave, mcSpawn, PlayerSpriteAnimator25D.FacingDirection.NE)));
            }
            if (fantasiaAmazonPyramidRoot != null && fantasiaAmazonMap != null)
            {
                Vector2 apSpawn = fantasiaAmazonPyramidMap != null ? fantasiaAmazonPyramidMap.ExitSpawnLocal : Vector2.zero;
                HandleDoor("door_amazon_pyramid_in", "Vào Kim Tự Tháp Amazon", fantasiaAmazonMap.ZigguratDoorLocalPosition, playerLocal, 1.55f, 2.95f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaAmazonPyramid, apSpawn, PlayerSpriteAnimator25D.FacingDirection.SE)));
            }
            if (fantasiaGrandPlainsRoot != null && fantasiaAmazonMap != null)
            {
                Vector2 plSpawn = fantasiaGrandPlainsMap != null ? fantasiaGrandPlainsMap.AmazonExitSpawnLocalPosition : Vector2.zero;
                HandleDoor("door_amazon_to_plains", "Ra Đại Đồng Bằng Fantasia", fantasiaAmazonMap.PlainsGateLocalPosition, playerLocal, 1.45f, 2.85f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaGrandPlains, plSpawn, PlayerSpriteAnimator25D.FacingDirection.NW)));
            }
        }
        else if (_currentZone == ActiveZone.FantasiaAmazonPyramid)
        {
            if (fantasiaAmazonRoot != null && fantasiaAmazonPyramidMap != null)
            {
                Vector2 outAmz = fantasiaAmazonMap != null ? fantasiaAmazonMap.ZigguratExitSpawnLocalPosition : Vector2.zero;
                HandleDoor("door_amazon_pyramid_out", "Ra Rừng Rậm Amazon", fantasiaAmazonPyramidMap.ExitTriggerLocal, playerLocal, 0.65f, 1.50f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaAmazon, outAmz, PlayerSpriteAnimator25D.FacingDirection.SW)));
            }
            if (fantasiaAmazonPyramidMap != null)
            {
                EnsureAmazonPyramidFloorRoots();
                var b1 = GetAmazonPyramidFloorMap(1);
                if (b1 != null)
                {
                    Vector2 downSpawn = b1.StairsUpSpawnLocal;
                    HandleDoor("stairs_amz_pyr_f1_down", "Xuống Tầng hầm B1 (Mê Cung Đá Rêu)", fantasiaAmazonPyramidMap.StairsDownLocal, playerLocal, 1.05f, 2.25f, canPrompt,
                        () => StartCoroutine(DoTransition(ActiveZone.FantasiaAmazonPyramidB1, downSpawn, PlayerSpriteAnimator25D.FacingDirection.SE)));
                }
            }
        }
        else if (IsAmazonPyramidFloorZone(_currentZone))
        {
            EnsureAmazonPyramidFloorRoots();
            int lvl = GetAmazonPyramidFloorLevel(_currentZone);
            var curMap = GetAmazonPyramidFloorMap(lvl);
            if (curMap != null)
            {
                if (lvl == 1 && fantasiaAmazonPyramidMap != null)
                {
                    Vector2 upSpawn = fantasiaAmazonPyramidMap.StairsDownSpawnLocal;
                    HandleDoor("stairs_amz_pyr_b1_up", "Lên Điện Mặt Trời (Tầng 1)", curMap.StairsUpLocal, playerLocal, 1.05f, 2.25f, canPrompt,
                        () => StartCoroutine(DoTransition(ActiveZone.FantasiaAmazonPyramid, upSpawn, PlayerSpriteAnimator25D.FacingDirection.SW)));
                }
                else if (lvl > 1)
                {
                    var prevMap = GetAmazonPyramidFloorMap(lvl - 1);
                    if (prevMap != null)
                    {
                        ActiveZone prevZone = GetAmazonPyramidFloorZone(lvl - 1);
                        Vector2 upSpawn = prevMap.StairsDownSpawnLocal;
                        HandleDoor($"stairs_amz_pyr_b{lvl}_up", $"Lên Tầng hầm B{lvl - 1}", curMap.StairsUpLocal, playerLocal, 1.05f, 2.25f, canPrompt,
                            () => StartCoroutine(DoTransition(prevZone, upSpawn, PlayerSpriteAnimator25D.FacingDirection.SW)));
                    }
                }
                if (curMap.HasStairsDown && lvl < 3)
                {
                    var nextMap = GetAmazonPyramidFloorMap(lvl + 1);
                    if (nextMap != null)
                    {
                        ActiveZone nextZone = GetAmazonPyramidFloorZone(lvl + 1);
                        Vector2 downSpawn = nextMap.StairsUpSpawnLocal;
                        HandleDoor($"stairs_amz_pyr_b{lvl}_down", $"Xuống Tầng hầm B{lvl + 1}", curMap.StairsDownLocal, playerLocal, 1.05f, 2.25f, canPrompt,
                            () => StartCoroutine(DoTransition(nextZone, downSpawn, PlayerSpriteAnimator25D.FacingDirection.SE)));
                    }
                }
            }
        }
        else if (_currentZone == ActiveZone.FantasiaMinotaurCave)
        {
            if (fantasiaAmazonRoot != null && fantasiaMinotaurCaveMap != null)
            {
                Vector2 outAmazon = fantasiaAmazonMap != null ? fantasiaAmazonMap.MinotaurCaveExitSpawnLocalPosition : Vector2.zero;
                HandleDoor("door_minotaur_cave_out", "Ra Rừng Rậm Amazon", fantasiaMinotaurCaveMap.ExitGateLocalPosition, playerLocal, 1.55f, 2.95f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaAmazon, outAmazon, PlayerSpriteAnimator25D.FacingDirection.SW)));
            }
        }
        else if (_currentZone == ActiveZone.FantasiaCave)
        {
            if (fantasiaForestRoot != null && fantasiaCaveMap != null)
            {
                Vector2 outPos = fantasiaForestMap != null ? fantasiaForestMap.CaveExitSpawnLocalPosition : Vector2.zero;
                HandleDoor("door_cave_out", "Ra Rừng Fantasia", fantasiaCaveMap.ExitLocalPosition, playerLocal, 0.92f, 1.85f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaForest, outPos, PlayerSpriteAnimator25D.FacingDirection.SW)));
            }
            if (fantasiaCaveFloor2Root != null && fantasiaCaveMap != null)
            {
                Vector2 downSpawn = fantasiaCaveFloor2Map != null ? fantasiaCaveFloor2Map.SpawnLocalPosition : Vector2.zero;
                HandleDoor("door_cave_down_f2", "Xuống Tầng 2 Hang Elf", fantasiaCaveMap.DownStairsLocalPosition, playerLocal, 1.15f, 2.25f, canPrompt,
                    () =>
                    {
                        if (!CanEnterZoneOrNotify(ActiveZone.FantasiaCaveFloor2)) return;
                        StartCoroutine(DoTransition(ActiveZone.FantasiaCaveFloor2, downSpawn, PlayerSpriteAnimator25D.FacingDirection.SE));
                    });
            }
        }
        else if (_currentZone == ActiveZone.FantasiaCaveFloor2)
        {
            if (fantasiaCaveRoot != null && fantasiaCaveFloor2Map != null)
            {
                Vector2 upSpawn = fantasiaCaveMap != null ? fantasiaCaveMap.DownStairsReturnSpawnLocalPosition : Vector2.zero;
                HandleDoor("door_cave_f2_up", "Lên Tầng 1 Hang Elf", fantasiaCaveFloor2Map.ExitLocalPosition, playerLocal, 1.15f, 2.25f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaCave, upSpawn, PlayerSpriteAnimator25D.FacingDirection.NW)));
            }
        }
        else if (_currentZone == ActiveZone.FantasiaHouse)
        {
            if (fantasiaForestRoot != null)
            {
                Vector2 outPos = fantasiaForestMap != null ? fantasiaForestMap.CottageExitSpawnLocalPosition : Vector2.zero;
                Vector2 trig = fantasiaHouseMap != null ? fantasiaHouseMap.ExitTriggerLocal : BoundsTrigger(fantasiaHouseBounds, fantasiaHouseExitPx);
                HandleDoor("door_fh_out", "Ra Rừng Fantasia", trig, playerLocal, 0.60f, 1.35f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.FantasiaForest, outPos, PlayerSpriteAnimator25D.FacingDirection.SW)));
            }
        }
        else if (_currentZone == ActiveZone.MainHouse)
        {
            Vector2 hallEntry = hallwayMap != null ? hallwayMap.AptDoorSpawnLocal : hallwaySpawnPx;
            Vector2 trig = mainHouseMap != null ? mainHouseMap.FrontDoorLocalPosition : BoundsTrigger(houseBounds, houseDoorTriggerPx);
            HandleDoor("door_apt_out", "Ra Hành lang", trig, playerLocal, 0.62f, 1.35f, canPrompt,
                () => StartCoroutine(DoTransition(ActiveZone.Hallway, hallEntry, PlayerSpriteAnimator25D.FacingDirection.SW)));
        }
        else if (_currentZone == ActiveZone.Hallway)
        {
            Vector2 entryPos = mainHouseMap != null ? mainHouseMap.FrontDoorSpawnLocalPosition : houseSpawnPx;
            Vector2 aptTrig = hallwayMap != null ? hallwayMap.AptDoorTriggerLocal : BoundsTrigger(hallwayBounds, hallwayDoorTriggerPx);
            HandleDoor("door_apt_in", "Vào Căn hộ", aptTrig, playerLocal, 0.68f, 1.45f, canPrompt,
                () => StartCoroutine(DoTransition(ActiveZone.MainHouse, entryPos, PlayerSpriteAnimator25D.FacingDirection.SE)));

            if (rooftopRoot != null)
            {
                Vector2 rSpawn = rooftopMap != null ? rooftopMap.RooftopExitSpawnLocal : rooftopSpawnPx;
                Vector2 rTrig = hallwayMap != null ? hallwayMap.ExitDoorTriggerLocal : BoundsTrigger(hallwayBounds, hallwayExitTriggerPx);
                HandleDoor("door_roof_in", "Lên Tầng thượng", rTrig, playerLocal, 0.68f, 1.45f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.Rooftop, rSpawn, PlayerSpriteAnimator25D.FacingDirection.SW)));
            }
            if (streetRoot != null)
            {
                Vector2 sSpawn = streetMap != null ? streetMap.StreetLobbySpawnLocal : streetLobbySpawnPx;
                Vector2 eTrig = hallwayMap != null ? hallwayMap.ElevatorTriggerLocal : BoundsTrigger(hallwayBounds, hallwayElevatorTriggerPx);
                HandleDoor("door_elev_down", "Xuống Sảnh & Phố", eTrig, playerLocal, 0.68f, 1.45f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.Street, sSpawn, PlayerSpriteAnimator25D.FacingDirection.SE)));
            }
        }
        else if (_currentZone == ActiveZone.Rooftop)
        {
            Vector2 hallExit = hallwayMap != null ? hallwayMap.ExitDoorSpawnLocal : hallwayExitSpawnPx;
            Vector2 trig = rooftopMap != null ? rooftopMap.RooftopExitTriggerLocal : BoundsTrigger(rooftopBounds, rooftopDoorTriggerPx);
            HandleDoor("door_roof_out", "Xuống Hành lang", trig, playerLocal, 0.60f, 1.35f, canPrompt,
                () => StartCoroutine(DoTransition(ActiveZone.Hallway, hallExit, PlayerSpriteAnimator25D.FacingDirection.SW)));
        }
        else if (_currentZone == ActiveZone.Street)
        {
            bool isRiding = IsRoadVehicleRiding;
            bool seamlessCity = _modernCityWorld != null && _modernCityWorld.IsStitched;
            if (!isRiding)
            {
                Vector2 hallElev = hallwayMap != null ? hallwayMap.ElevatorSpawnLocal : hallwayElevatorSpawnPx;
                Vector2 trig = streetMap != null ? streetMap.StreetLobbyTriggerLocal : BoundsTrigger(streetBounds, streetLobbyTriggerPx);
                HandleDoor("door_lobby_in", "Vào Chung cư (Hành lang)", trig, playerLocal, 0.60f, 1.35f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.Hallway, hallElev, PlayerSpriteAnimator25D.FacingDirection.SW)));

                if (bikeShopInteriorRoot != null && streetMap != null)
                {
                    Vector2 bsSpawn = bikeShopInteriorMap != null ? bikeShopInteriorMap.ExitDoorSpawnLocal : Vector2.zero;
                    Vector2 bsTrig = streetMap.BikeShopDoorTriggerLocal;
                    HandleDoor("door_bikeshop_in", "Vào Tiệm sửa xe", bsTrig, playerLocal, 0.60f, 1.45f, canPrompt,
                        () => StartCoroutine(DoTransition(ActiveZone.BikeShopInterior, bsSpawn, PlayerSpriteAnimator25D.FacingDirection.SE)));
                }
            }
            if (!seamlessCity && neighborhoodRoot != null)
            {
                Vector2 nbSpawn = neighborhoodMap != null ? neighborhoodMap.NbRightSpawnLocal : neighborhoodSpawnPx;
                Vector2 trig = streetMap != null ? streetMap.StreetLeftExitLocal : BoundsTrigger(streetBounds, streetLeftExitPx);
                HandleRoadExit("road_street_nb", "Sang Khu phố (Bên trái)", trig, playerLocal, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.Neighborhood, nbSpawn, PlayerSpriteAnimator25D.FacingDirection.SW)));
            }
            if (!seamlessCity && gymStreetRoot != null)
            {
                Vector2 gsSpawn = gymStreetMap != null ? gymStreetMap.GymStLeftSpawnLocal : gymLeftSpawnPx;
                Vector2 trig = streetMap != null ? streetMap.StreetRightExitLocal : BoundsTrigger(streetBounds, streetRightExitPx);
                HandleRoadExit("road_street_gym", "Sang Phố Phòng Gym", trig, playerLocal, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.GymStreet, gsSpawn, PlayerSpriteAnimator25D.FacingDirection.NE)));
            }
        }
        else if (_currentZone == ActiveZone.GymStreet)
        {
            bool isRiding = IsRoadVehicleRiding;
            bool seamlessCity = _modernCityWorld != null && _modernCityWorld.IsStitched;
            if (!seamlessCity)
            {
                Vector2 sSpawn = streetMap != null ? streetMap.StreetRightSpawnLocal : streetRightSpawnPx;
                Vector2 lTrig = gymStreetMap != null ? gymStreetMap.GymStLeftExitLocal : BoundsTrigger(gymStreetBounds, gymLeftExitPx);
                HandleRoadExit("road_gym_street", "Về Sảnh & Đường phố", lTrig, playerLocal, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.Street, sSpawn, PlayerSpriteAnimator25D.FacingDirection.SW)));

                if (parkRoot != null)
                {
                    Vector2 pSpawn = parkMap != null ? parkMap.ParkLeftSpawnLocal : parkLeftSpawnPx;
                    Vector2 rTrig = gymStreetMap != null ? gymStreetMap.GymStRightExitLocal : BoundsTrigger(gymStreetBounds, gymRightExitPx);
                    HandleRoadExit("road_gym_park", "Sang Công viên", rTrig, playerLocal, canPrompt,
                        () => StartCoroutine(DoTransition(ActiveZone.Park, pSpawn, PlayerSpriteAnimator25D.FacingDirection.NE)));
                }
            }
            if (!isRiding && gymInteriorRoot != null)
            {
                Vector2 gymSpawn = gymInteriorMap != null ? gymInteriorMap.ExitDoorSpawnLocal : gymInteriorSpawnPx;
                Vector2 dTrig = gymStreetMap != null ? gymStreetMap.GymStDoorTriggerLocal : BoundsTrigger(gymStreetBounds, gymStreetDoorTriggerPx);
                HandleDoor("door_gym_in", "Vào Phòng Gym", dTrig, playerLocal, 0.60f, 1.35f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.GymInterior, gymSpawn, PlayerSpriteAnimator25D.FacingDirection.SE)));
            }
            if (!isRiding && hospitalInteriorRoot != null && gymStreetMap != null)
            {
                Vector2 hospSpawn = hospitalInteriorMap != null ? hospitalInteriorMap.ExitDoorSpawnLocal : Vector2.zero;
                Vector2 hTrig = gymStreetMap.HospitalDoorTriggerLocal;
                HandleDoor("door_hospital_in", "Vào Bệnh viện", hTrig, playerLocal, 0.60f, 1.45f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.HospitalInterior, hospSpawn, PlayerSpriteAnimator25D.FacingDirection.SE)));
            }
        }
        else if (_currentZone == ActiveZone.Park)
        {
            bool seamlessCity = _modernCityWorld != null && _modernCityWorld.IsStitched;
            if (!seamlessCity)
            {
                Vector2 gsSpawn = gymStreetMap != null ? gymStreetMap.GymStRightSpawnLocal : gymRightSpawnPx;
                Vector2 lTrig = parkMap != null ? parkMap.ParkLeftExitLocal : BoundsTrigger(parkBounds, parkLeftExitPx);
                HandleRoadExit("road_park_gym", "Về Phố Phòng Gym", lTrig, playerLocal, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.GymStreet, gsSpawn, PlayerSpriteAnimator25D.FacingDirection.SW)));

                if (eastStreetRoot != null)
                {
                    Vector2 eSpawn = eastStreetMap != null ? eastStreetMap.EastLeftSpawnLocal : eastLeftSpawnPx;
                    Vector2 rTrig = parkMap != null ? parkMap.ParkRightExitLocal : BoundsTrigger(parkBounds, parkRightExitPx);
                    HandleRoadExit("road_park_east", "Sang Khu phố Đông", rTrig, playerLocal, canPrompt,
                        () => StartCoroutine(DoTransition(ActiveZone.EastStreet, eSpawn, PlayerSpriteAnimator25D.FacingDirection.NE)));
                }
            }
        }
        else if (_currentZone == ActiveZone.EastStreet)
        {
            bool isRiding = IsRoadVehicleRiding;
            bool seamlessCity = _modernCityWorld != null && _modernCityWorld.IsStitched;
            if (!seamlessCity)
            {
                Vector2 pSpawn = parkMap != null ? parkMap.ParkRightSpawnLocal : parkRightSpawnPx;
                Vector2 lTrig = eastStreetMap != null ? eastStreetMap.EastLeftExitLocal : BoundsTrigger(eastStreetBounds, eastLeftExitPx);
                HandleRoadExit("road_east_park", "Về Công viên", lTrig, playerLocal, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.Park, pSpawn, PlayerSpriteAnimator25D.FacingDirection.SW)));
            }

            if (!isRiding && companyOfficeRoot != null)
            {
                Vector2 offSpawn = companyOfficeMap != null ? companyOfficeMap.ExitDoorSpawnLocal : officeSpawnPx;
                Vector2 dTrig = eastStreetMap != null ? eastStreetMap.EastOfficeTriggerLocal : BoundsTrigger(eastStreetBounds, eastOfficeTriggerPx);
                HandleDoor("door_office_in", "Vào Công ty", dTrig, playerLocal, 0.60f, 1.35f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.CompanyOffice, offSpawn, PlayerSpriteAnimator25D.FacingDirection.SE)));
            }
            if (!isRiding && nightclubInteriorRoot != null && eastStreetMap != null)
            {
                Vector2 ncSpawn = nightclubInteriorMap != null ? nightclubInteriorMap.ExitDoorSpawnLocal : Vector2.zero;
                Vector2 nTrig = eastStreetMap.NightclubDoorTriggerLocal;
                HandleDoor("door_nightclub_in", "Vào Quán Bar Vũ Trường", nTrig, playerLocal, 0.60f, 1.45f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.NightclubInterior, ncSpawn, PlayerSpriteAnimator25D.FacingDirection.SE)));
            }
        }
        else if (_currentZone == ActiveZone.CompanyOffice)
        {
            Vector2 eSpawn = eastStreetMap != null ? eastStreetMap.EastOfficeSpawnLocal : eastOfficeSpawnPx;
            Vector2 trig = companyOfficeMap != null ? companyOfficeMap.ExitDoorTriggerLocal : BoundsTrigger(companyOfficeBounds, officeExitTriggerPx);
            HandleDoor("door_office_out", "Ra Khu phố Đông", trig, playerLocal, 0.72f, 1.45f, canPrompt,
                () => StartCoroutine(DoTransition(ActiveZone.EastStreet, eSpawn, PlayerSpriteAnimator25D.FacingDirection.SW)));
        }
        else if (_currentZone == ActiveZone.NightclubInterior)
        {
            Vector2 eSpawn = eastStreetMap != null ? eastStreetMap.NightclubDoorSpawnLocal : eastOfficeSpawnPx;
            Vector2 trig = nightclubInteriorMap != null ? nightclubInteriorMap.ExitDoorTriggerLocal : Vector2.zero;
            HandleDoor("door_nightclub_out", "Ra Khu phố Đông", trig, playerLocal, 0.72f, 1.45f, canPrompt,
                () => StartCoroutine(DoTransition(ActiveZone.EastStreet, eSpawn, PlayerSpriteAnimator25D.FacingDirection.SE)));
        }
        else if (_currentZone == ActiveZone.GymInterior)
        {
            Vector2 gsSpawn = gymStreetMap != null ? gymStreetMap.GymStDoorSpawnLocal : gymStreetDoorSpawnPx;
            Vector2 trig = gymInteriorMap != null ? gymInteriorMap.ExitDoorTriggerLocal : BoundsTrigger(gymInteriorBounds, gymInteriorExitPx);
            HandleDoor("door_gym_out", "Ra Phố Phòng Gym", trig, playerLocal, 0.72f, 1.45f, canPrompt,
                () => StartCoroutine(DoTransition(ActiveZone.GymStreet, gsSpawn, PlayerSpriteAnimator25D.FacingDirection.SE)));
        }
        else if (_currentZone == ActiveZone.HospitalInterior)
        {
            Vector2 gsSpawn = gymStreetMap != null ? gymStreetMap.HospitalDoorSpawnLocal : gymStreetDoorSpawnPx;
            Vector2 trig = hospitalInteriorMap != null ? hospitalInteriorMap.ExitDoorTriggerLocal : Vector2.zero;
            HandleDoor("door_hospital_out", "Ra Phố Phòng Gym", trig, playerLocal, 0.72f, 1.45f, canPrompt,
                () => StartCoroutine(DoTransition(ActiveZone.GymStreet, gsSpawn, PlayerSpriteAnimator25D.FacingDirection.SE)));
            if (hospitalFloor2Root != null && hospitalInteriorMap != null)
            {
                Vector2 f2Spawn = hospitalFloor2Map != null ? hospitalFloor2Map.ExitElevatorSpawnLocal : Vector2.zero;
                HandleDoor("door_hospital_to_f2", "Lên Tầng 2 Bệnh viện", hospitalInteriorMap.Floor2ElevatorTriggerLocal, playerLocal, 0.72f, 1.45f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.HospitalFloor2, f2Spawn, PlayerSpriteAnimator25D.FacingDirection.SW)));
            }
        }
        else if (_currentZone == ActiveZone.HospitalFloor2)
        {
            if (hospitalInteriorRoot != null && hospitalFloor2Map != null)
            {
                Vector2 f1Spawn = hospitalInteriorMap != null ? hospitalInteriorMap.Floor2ElevatorSpawnLocal : Vector2.zero;
                HandleDoor("door_hospital_f2_to_f1", "Xuống Tầng 1 Bệnh viện", hospitalFloor2Map.ExitElevatorTriggerLocal, playerLocal, 0.72f, 1.45f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.HospitalInterior, f1Spawn, PlayerSpriteAnimator25D.FacingDirection.SW)));
            }
        }
        else if (_currentZone == ActiveZone.BikeShopInterior)
        {
            Vector2 stSpawn = streetMap != null ? streetMap.BikeShopDoorSpawnLocal : streetLobbySpawnPx;
            Vector2 trig = bikeShopInteriorMap != null ? bikeShopInteriorMap.ExitDoorTriggerLocal : Vector2.zero;
            HandleDoor("door_bikeshop_out", "Ra Sảnh & Đường phố", trig, playerLocal, 0.72f, 1.45f, canPrompt,
                () => StartCoroutine(DoTransition(ActiveZone.Street, stSpawn, PlayerSpriteAnimator25D.FacingDirection.SE)));
        }
        else if (_currentZone == ActiveZone.Neighborhood)
        {
            bool isRiding = IsRoadVehicleRiding;
            bool seamlessCity = _modernCityWorld != null && _modernCityWorld.IsStitched;
            if (!seamlessCity)
            {
                Vector2 sSpawn = streetMap != null ? streetMap.StreetLeftSpawnLocal : streetLeftSpawnPx;
                Vector2 rTrig = neighborhoodMap != null ? neighborhoodMap.NbRightExitLocal : BoundsTrigger(neighborhoodBounds, neighborhoodExitPx);
                HandleRoadExit("road_nb_street", "Về Sảnh & Đường phố", rTrig, playerLocal, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.Street, sSpawn, PlayerSpriteAnimator25D.FacingDirection.NE)));
            }

            if (!isRiding && goldShopRoot != null)
            {
                Vector2 gsSpawn = goldShopMap != null ? goldShopMap.GoldExitSpawnLocal : goldShopSpawnPx;
                Vector2 gTrig = neighborhoodMap != null ? neighborhoodMap.NbGoldTriggerLocal : BoundsTrigger(neighborhoodBounds, neighborhoodGoldTriggerPx);
                HandleDoor("door_gold_in", "Vào Tiệm Vàng", gTrig, playerLocal, 0.60f, 1.35f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.GoldShop, gsSpawn, PlayerSpriteAnimator25D.FacingDirection.SE)));
            }
            if (!isRiding && groceryRoot != null)
            {
                Vector2 gSpawn = groceryMap != null ? groceryMap.ExitDoorSpawnLocal : grocerySpawnPx;
                Vector2 sTrig = neighborhoodMap != null ? neighborhoodMap.NbStoreTriggerLocal : BoundsTrigger(neighborhoodBounds, neighborhoodStoreTriggerPx);
                HandleDoor("door_store_in", "Vào Tiệm tạp hoá", sTrig, playerLocal, 0.60f, 1.35f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.GroceryStore, gSpawn, PlayerSpriteAnimator25D.FacingDirection.SE)));
            }
        }
        else if (_currentZone == ActiveZone.GoldShop)
        {
            if (neighborhoodRoot != null)
            {
                Vector2 nbSpawn = neighborhoodMap != null ? neighborhoodMap.NbGoldSpawnLocal : neighborhoodGoldSpawnPx;
                Vector2 trig = goldShopMap != null ? goldShopMap.GoldExitTriggerLocal : BoundsTrigger(goldShopBounds, goldShopExitTriggerPx);
                HandleDoor("door_gold_out", "Ra Khu phố", trig, playerLocal, 0.60f, 1.35f, canPrompt,
                    () => StartCoroutine(DoTransition(ActiveZone.Neighborhood, nbSpawn, PlayerSpriteAnimator25D.FacingDirection.SW)));
            }
        }
        else if (_currentZone == ActiveZone.GroceryStore)
        {
            Vector2 nbSpawn = neighborhoodMap != null ? neighborhoodMap.NbStoreSpawnLocal : neighborhoodStoreSpawnPx;
            Vector2 trig = groceryMap != null ? groceryMap.ExitDoorTriggerLocal : BoundsTrigger(groceryBounds, groceryExitTriggerPx);
            HandleDoor("door_store_out", "Ra Khu phố", trig, playerLocal, 0.72f, 1.45f, canPrompt,
                () => StartCoroutine(DoTransition(ActiveZone.Neighborhood, nbSpawn, PlayerSpriteAnimator25D.FacingDirection.SW)));
        }
    }

    public GameObject GetZoneRoot(ActiveZone zone)
    {
        switch (zone)
        {
            case ActiveZone.MainHouse: return houseRoot;
            case ActiveZone.Hallway: return hallwayRoot;
            case ActiveZone.Rooftop: return rooftopRoot;
            case ActiveZone.Street: return streetRoot;
            case ActiveZone.Neighborhood: return neighborhoodRoot;
            case ActiveZone.GroceryStore: return groceryRoot;
            case ActiveZone.GoldShop: return goldShopRoot;
            case ActiveZone.GymStreet: return gymStreetRoot;
            case ActiveZone.GymInterior: return gymInteriorRoot;
            case ActiveZone.HospitalInterior: return hospitalInteriorRoot;
            case ActiveZone.HospitalFloor2: return hospitalFloor2Root;
            case ActiveZone.BikeShopInterior: return bikeShopInteriorRoot;
            case ActiveZone.Park: return parkRoot;
            case ActiveZone.EastStreet: return eastStreetRoot;
            case ActiveZone.CompanyOffice: return companyOfficeRoot;
            case ActiveZone.NightclubInterior: return nightclubInteriorRoot;
            case ActiveZone.FantasiaForest: return fantasiaForestRoot;
            case ActiveZone.FantasiaHouse: return fantasiaHouseRoot;
            case ActiveZone.FantasiaCave: return fantasiaCaveRoot;
            case ActiveZone.FantasiaCaveFloor2: return fantasiaCaveFloor2Root;
            case ActiveZone.FantasiaCity: return fantasiaCityRoot;
            case ActiveZone.FantasiaCastle: return fantasiaCastleRoot;
            case ActiveZone.FantasiaPrison: return fantasiaPrisonRoot;
            case ActiveZone.FantasiaPrisonB1:
            case ActiveZone.FantasiaPrisonB2:
            case ActiveZone.FantasiaPrisonB3:
            case ActiveZone.FantasiaPrisonB4:
            case ActiveZone.FantasiaPrisonB5:
                return GetPrisonBasementRoot(GetPrisonBasementLevel(zone));
            case ActiveZone.FantasiaGarden: return fantasiaGardenRoot;
            case ActiveZone.FantasiaArena: return fantasiaArenaRoot;
            case ActiveZone.FantasiaArenaKeep: return fantasiaArenaKeepRoot;
            case ActiveZone.FantasiaArenaBasement: return fantasiaArenaBasementRoot;
            case ActiveZone.FantasiaVanXuan: return fantasiaVanXuanRoot;
            case ActiveZone.FantasiaVanXuanPalace: return fantasiaVanXuanPalaceRoot;
            case ActiveZone.FantasiaDragonCave: return fantasiaDragonCaveRoot;
            case ActiveZone.FantasiaDemonRealm: return fantasiaDemonRealmRoot;
            case ActiveZone.FantasiaJapan: return fantasiaJapanRoot;
            case ActiveZone.FantasiaMikoShrine: return fantasiaMikoShrineRoot;
            case ActiveZone.FantasiaNinjaVillage: return fantasiaNinjaRoot;
            case ActiveZone.FantasiaSkeletonRealm: return fantasiaSkeletonRoot;
            case ActiveZone.FantasiaIceForest: return fantasiaIceForestRoot;
            case ActiveZone.FantasiaIceCity: return fantasiaIceCityRoot;
            case ActiveZone.FantasiaBrutalCity: return fantasiaBrutalCityRoot;
            case ActiveZone.FantasiaGrandPlains: return fantasiaGrandPlainsRoot;
            case ActiveZone.FantasiaCentaurVillage: return fantasiaCentaurVillageRoot;
            case ActiveZone.FantasiaBeach: return fantasiaBeachRoot;
            case ActiveZone.FantasiaChina: return fantasiaChinaRoot;
            case ActiveZone.FantasiaDesert: return fantasiaDesertRoot;
            case ActiveZone.FantasiaAmazon: return fantasiaAmazonRoot;
            case ActiveZone.FantasiaMinotaurCave: return fantasiaMinotaurCaveRoot;
            case ActiveZone.FantasiaReserveVault: return fantasiaReserveVaultRoot;
            default: return null;
        }
    }

    public bool TryGetPortalToZone(ActiveZone fromZone, ActiveZone toZone, out Vector2 triggerLocal, out string label)
    {
        triggerLocal = Vector2.zero;
        label = GetZoneDisplayName(toZone);

        switch (fromZone)
        {
            case ActiveZone.MainHouse:
                if (toZone == ActiveZone.Hallway)
                {
                    triggerLocal = mainHouseMap != null ? mainHouseMap.FrontDoorLocalPosition : BoundsTrigger(houseBounds, houseDoorTriggerPx);
                    label = "Ra Hành lang";
                    return true;
                }
                break;
            case ActiveZone.Hallway:
                if (toZone == ActiveZone.MainHouse)
                {
                    triggerLocal = hallwayMap != null ? hallwayMap.AptDoorTriggerLocal : BoundsTrigger(hallwayBounds, hallwayDoorTriggerPx);
                    label = "Vào Căn hộ";
                    return true;
                }
                if (toZone == ActiveZone.Rooftop)
                {
                    triggerLocal = hallwayMap != null ? hallwayMap.ExitDoorTriggerLocal : BoundsTrigger(hallwayBounds, hallwayExitTriggerPx);
                    label = "Lên Tầng thượng";
                    return true;
                }
                if (toZone == ActiveZone.Street)
                {
                    triggerLocal = hallwayMap != null ? hallwayMap.ElevatorTriggerLocal : BoundsTrigger(hallwayBounds, hallwayElevatorTriggerPx);
                    label = "Xuống Phố";
                    return true;
                }
                break;
            case ActiveZone.Rooftop:
                if (toZone == ActiveZone.Hallway)
                {
                    triggerLocal = rooftopMap != null ? rooftopMap.RooftopExitTriggerLocal : BoundsTrigger(rooftopBounds, rooftopDoorTriggerPx);
                    label = "Xuống Hành lang";
                    return true;
                }
                break;
            case ActiveZone.Street:
                if (toZone == ActiveZone.Hallway)
                {
                    triggerLocal = streetMap != null ? streetMap.StreetLobbyTriggerLocal : BoundsTrigger(streetBounds, streetLobbyTriggerPx);
                    label = "Vào Chung cư";
                    return true;
                }
                if (toZone == ActiveZone.Neighborhood)
                {
                    triggerLocal = streetMap != null ? streetMap.StreetLeftExitLocal : BoundsTrigger(streetBounds, streetLeftExitPx);
                    label = "Sang Khu phố";
                    return true;
                }
                if (toZone == ActiveZone.GymStreet)
                {
                    triggerLocal = streetMap != null ? streetMap.StreetRightExitLocal : BoundsTrigger(streetBounds, streetRightExitPx);
                    label = "Sang Phố Gym";
                    return true;
                }
                if (toZone == ActiveZone.BikeShopInterior && streetMap != null)
                {
                    triggerLocal = streetMap.BikeShopDoorTriggerLocal;
                    label = "Vào Tiệm sửa xe";
                    return true;
                }
                if (toZone == ActiveZone.FantasiaForest)
                {
                    triggerLocal = streetMap != null ? streetMap.PeronaNpcLocal : BoundsTrigger(streetBounds, streetReturnFromFantasiaPx);
                    label = StoryQuestManager25D.HasMetPerona ? "Gặp Perona (Fantasia)" : "Gặp Cô gái đội mũ";
                    return true;
                }
                break;
            case ActiveZone.Neighborhood:
                if (toZone == ActiveZone.Street)
                {
                    triggerLocal = neighborhoodMap != null ? neighborhoodMap.NbRightExitLocal : BoundsTrigger(neighborhoodBounds, neighborhoodExitPx);
                    label = "Về Đường phố";
                    return true;
                }
                if (toZone == ActiveZone.GroceryStore)
                {
                    triggerLocal = neighborhoodMap != null ? neighborhoodMap.NbStoreTriggerLocal : BoundsTrigger(neighborhoodBounds, neighborhoodStoreTriggerPx);
                    label = "Vào Tiệm tạp hoá";
                    return true;
                }
                if (toZone == ActiveZone.GoldShop)
                {
                    triggerLocal = neighborhoodMap != null ? neighborhoodMap.NbGoldTriggerLocal : BoundsTrigger(neighborhoodBounds, neighborhoodGoldTriggerPx);
                    label = "Vào Tiệm Vàng";
                    return true;
                }
                break;
            case ActiveZone.GroceryStore:
                if (toZone == ActiveZone.Neighborhood)
                {
                    triggerLocal = groceryMap != null ? groceryMap.ExitDoorTriggerLocal : BoundsTrigger(groceryBounds, groceryExitTriggerPx);
                    label = "Ra Khu phố";
                    return true;
                }
                break;
            case ActiveZone.GoldShop:
                if (toZone == ActiveZone.Neighborhood)
                {
                    triggerLocal = goldShopMap != null ? goldShopMap.GoldExitTriggerLocal : BoundsTrigger(goldShopBounds, goldShopExitTriggerPx);
                    label = "Ra Khu phố";
                    return true;
                }
                break;
            case ActiveZone.GymStreet:
                if (toZone == ActiveZone.Street)
                {
                    triggerLocal = gymStreetMap != null ? gymStreetMap.GymStLeftExitLocal : BoundsTrigger(gymStreetBounds, gymLeftExitPx);
                    label = "Về Đường phố";
                    return true;
                }
                if (toZone == ActiveZone.Park)
                {
                    triggerLocal = gymStreetMap != null ? gymStreetMap.GymStRightExitLocal : BoundsTrigger(gymStreetBounds, gymRightExitPx);
                    label = "Sang Công viên";
                    return true;
                }
                if (toZone == ActiveZone.GymInterior)
                {
                    triggerLocal = gymStreetMap != null ? gymStreetMap.GymStDoorTriggerLocal : BoundsTrigger(gymStreetBounds, gymStreetDoorTriggerPx);
                    label = "Vào Phòng Gym";
                    return true;
                }
                if (toZone == ActiveZone.HospitalInterior && gymStreetMap != null)
                {
                    triggerLocal = gymStreetMap.HospitalDoorTriggerLocal;
                    label = "Vào Bệnh viện";
                    return true;
                }
                break;
            case ActiveZone.GymInterior:
                if (toZone == ActiveZone.GymStreet)
                {
                    triggerLocal = gymInteriorMap != null ? gymInteriorMap.ExitDoorTriggerLocal : BoundsTrigger(gymInteriorBounds, gymInteriorExitPx);
                    label = "Ra Phố Gym";
                    return true;
                }
                break;
            case ActiveZone.HospitalInterior:
                if (hospitalInteriorMap != null)
                {
                    if (toZone == ActiveZone.GymStreet)
                    {
                        triggerLocal = hospitalInteriorMap.ExitDoorTriggerLocal;
                        label = "Ra Phố Gym";
                        return true;
                    }
                    if (toZone == ActiveZone.HospitalFloor2)
                    {
                        triggerLocal = hospitalInteriorMap.Floor2ElevatorTriggerLocal;
                        label = "Lên Tầng 2 Bệnh viện";
                        return true;
                    }
                }
                break;
            case ActiveZone.HospitalFloor2:
                if (toZone == ActiveZone.HospitalInterior && hospitalFloor2Map != null)
                {
                    triggerLocal = hospitalFloor2Map.ExitElevatorTriggerLocal;
                    label = "Xuống Tầng 1 Bệnh viện";
                    return true;
                }
                break;
            case ActiveZone.BikeShopInterior:
                if (toZone == ActiveZone.Street && bikeShopInteriorMap != null)
                {
                    triggerLocal = bikeShopInteriorMap.ExitDoorTriggerLocal;
                    label = "Ra Đường phố";
                    return true;
                }
                break;
            case ActiveZone.Park:
                if (toZone == ActiveZone.GymStreet)
                {
                    triggerLocal = parkMap != null ? parkMap.ParkLeftExitLocal : BoundsTrigger(parkBounds, parkLeftExitPx);
                    label = "Về Phố Gym";
                    return true;
                }
                if (toZone == ActiveZone.EastStreet)
                {
                    triggerLocal = parkMap != null ? parkMap.ParkRightExitLocal : BoundsTrigger(parkBounds, parkRightExitPx);
                    label = "Sang Phố Đông";
                    return true;
                }
                break;
            case ActiveZone.EastStreet:
                if (toZone == ActiveZone.Park)
                {
                    triggerLocal = eastStreetMap != null ? eastStreetMap.EastLeftExitLocal : BoundsTrigger(eastStreetBounds, eastLeftExitPx);
                    label = "Về Công viên";
                    return true;
                }
                if (toZone == ActiveZone.CompanyOffice)
                {
                    triggerLocal = eastStreetMap != null ? eastStreetMap.EastOfficeTriggerLocal : BoundsTrigger(eastStreetBounds, eastOfficeTriggerPx);
                    label = "Vào Công ty";
                    return true;
                }
                if (toZone == ActiveZone.NightclubInterior && eastStreetMap != null)
                {
                    triggerLocal = eastStreetMap.NightclubDoorTriggerLocal;
                    label = "Vào Bar Vũ Trường";
                    return true;
                }
                break;
            case ActiveZone.CompanyOffice:
                if (toZone == ActiveZone.EastStreet)
                {
                    triggerLocal = companyOfficeMap != null ? companyOfficeMap.ExitDoorTriggerLocal : BoundsTrigger(companyOfficeBounds, officeExitTriggerPx);
                    label = "Ra Phố Đông";
                    return true;
                }
                break;
            case ActiveZone.NightclubInterior:
                if (toZone == ActiveZone.EastStreet && nightclubInteriorMap != null)
                {
                    triggerLocal = nightclubInteriorMap.ExitDoorTriggerLocal;
                    label = "Ra Phố Đông";
                    return true;
                }
                break;
            case ActiveZone.FantasiaForest:
                if (fantasiaForestMap != null)
                {
                    if (toZone == ActiveZone.Street) { triggerLocal = fantasiaForestMap.SpawnLocalPosition; label = "Gặp Perona (Về phố)"; return true; }
                    if (toZone == ActiveZone.FantasiaHouse) { triggerLocal = fantasiaForestMap.CottageDoorLocalPosition; label = "Vào Nhà gỗ"; return true; }
                    if (toZone == ActiveZone.FantasiaCave) { triggerLocal = fantasiaForestMap.CaveEntranceDoorLocalPosition; label = "Vào Hang Elf"; return true; }
                    if (toZone == ActiveZone.FantasiaCity) { triggerLocal = fantasiaForestMap.CityGateLocalPosition; label = "Vào Kinh thành"; return true; }
                    if (toZone == ActiveZone.FantasiaJapan) { triggerLocal = fantasiaForestMap.JapanToriiLocalPosition; label = "Qua Cổng Torii"; return true; }
                    if (toZone == ActiveZone.FantasiaSkeletonRealm) { triggerLocal = fantasiaForestMap.SkeletonGateLocalPosition; label = "Vào Lãnh địa Xương"; return true; }
                    if (toZone == ActiveZone.FantasiaIceForest) { triggerLocal = fantasiaForestMap.IceGateLocalPosition; label = "Vào Rừng Băng"; return true; }
                    if (toZone == ActiveZone.FantasiaVanXuan) { triggerLocal = fantasiaForestMap.VanXuanGateLocalPosition; label = "Vào Vạn Xuân Thành"; return true; }
                    if (toZone == ActiveZone.FantasiaDragonCave) { triggerLocal = fantasiaForestMap.DragonCaveLocalPosition; label = "Vào Hang Rồng"; return true; }
                }
                break;
            case ActiveZone.FantasiaHouse:
                if (toZone == ActiveZone.FantasiaForest)
                {
                    triggerLocal = fantasiaHouseMap != null ? fantasiaHouseMap.ExitTriggerLocal : BoundsTrigger(fantasiaHouseBounds, fantasiaHouseExitPx);
                    label = "Ra Rừng Fantasia";
                    return true;
                }
                break;
            case ActiveZone.FantasiaCave:
                if (fantasiaCaveMap != null)
                {
                    if (toZone == ActiveZone.FantasiaForest) { triggerLocal = fantasiaCaveMap.ExitLocalPosition; label = "Ra Rừng Fantasia"; return true; }
                    if (toZone == ActiveZone.FantasiaCaveFloor2) { triggerLocal = fantasiaCaveMap.DownStairsLocalPosition; label = "Xuống Tầng 2 Hang Elf"; return true; }
                }
                break;
            case ActiveZone.FantasiaCaveFloor2:
                if (toZone == ActiveZone.FantasiaCave && fantasiaCaveFloor2Map != null) { triggerLocal = fantasiaCaveFloor2Map.ExitLocalPosition; label = "Lên Tầng 1 Hang Elf"; return true; }
                break;
            case ActiveZone.FantasiaDragonCave:
                if (toZone == ActiveZone.FantasiaForest && fantasiaDragonCaveMap != null) { triggerLocal = fantasiaDragonCaveMap.ExitGateLocalPosition; label = "Ra Rừng Fantasia"; return true; }
                break;
            case ActiveZone.FantasiaVanXuan:
                if (fantasiaVanXuanMap != null)
                {
                    if (toZone == ActiveZone.FantasiaForest) { triggerLocal = fantasiaVanXuanMap.ExitGateLocalPosition; label = "Về Rừng Fantasia"; return true; }
                    if (toZone == ActiveZone.FantasiaGrandPlains) { triggerLocal = fantasiaVanXuanMap.PlainsGateLocalPosition; label = "Ra Đại Đồng Bằng"; return true; }
                    if (toZone == ActiveZone.FantasiaVanXuanPalace) { triggerLocal = fantasiaVanXuanMap.PalaceDoorTriggerLocal; label = "Vào Hoàng Cung Vạn Xuân"; return true; }
                }
                break;
            case ActiveZone.FantasiaVanXuanPalace:
                if (toZone == ActiveZone.FantasiaVanXuan && fantasiaVanXuanPalaceMap != null) { triggerLocal = fantasiaVanXuanPalaceMap.ExitTriggerLocal; label = "Ra Vạn Xuân Thành"; return true; }
                break;
            case ActiveZone.FantasiaIceForest:
                if (fantasiaIceForestMap != null)
                {
                    if (toZone == ActiveZone.FantasiaForest) { triggerLocal = fantasiaIceForestMap.ExitGateLocalPosition; label = "Về Rừng Fantasia"; return true; }
                    if (toZone == ActiveZone.FantasiaIceCity) { triggerLocal = fantasiaIceForestMap.IceCityGateLocalPosition; label = "Vào TP Băng Giá"; return true; }
                    if (toZone == ActiveZone.FantasiaChina) { triggerLocal = fantasiaIceForestMap.ChinaGateLocalPosition; label = "Vào Trung Nguyên"; return true; }
                }
                break;
            case ActiveZone.FantasiaIceCity:
                if (fantasiaIceCityMap != null)
                {
                    if (toZone == ActiveZone.FantasiaIceForest) { triggerLocal = fantasiaIceCityMap.ExitGateLocalPosition; label = "Về Rừng Băng Giá"; return true; }
                    if (toZone == ActiveZone.FantasiaBeach) { triggerLocal = fantasiaIceCityMap.BeachGateLocalPosition; label = "Ra Bãi Biển"; return true; }
                    if (toZone == ActiveZone.FantasiaBrutalCity) { triggerLocal = fantasiaIceCityMap.BrutalGateLocalPosition; label = "Vào TP Bê Tông"; return true; }
                }
                break;
            case ActiveZone.FantasiaBrutalCity:
                if (toZone == ActiveZone.FantasiaIceCity && fantasiaBrutalCityMap != null) { triggerLocal = fantasiaBrutalCityMap.ExitGateLocalPosition; label = "Về TP Băng Giá"; return true; }
                break;
            case ActiveZone.FantasiaBeach:
                if (fantasiaBeachMap != null)
                {
                    if (toZone == ActiveZone.FantasiaIceCity) { triggerLocal = fantasiaBeachMap.ExitGateLocalPosition; label = "Về TP Băng Giá"; return true; }
                    if (toZone == ActiveZone.FantasiaChina) { triggerLocal = fantasiaBeachMap.ChinaGateLocalPosition; label = "Vào Trung Nguyên"; return true; }
                }
                break;
            case ActiveZone.FantasiaChina:
                if (fantasiaChinaMap != null)
                {
                    if (toZone == ActiveZone.FantasiaBeach) { triggerLocal = fantasiaChinaMap.ExitGateLocalPosition; label = "Về Bãi Biển"; return true; }
                    if (toZone == ActiveZone.FantasiaIceForest) { triggerLocal = fantasiaChinaMap.IceForestGateLocalPosition; label = "Vào Rừng Băng Giá"; return true; }
                    if (toZone == ActiveZone.FantasiaMikoShrine) { triggerLocal = fantasiaChinaMap.MikoGateLocalPosition; label = "Vào Đền Miko"; return true; }
                }
                break;
            case ActiveZone.FantasiaSkeletonRealm:
                if (fantasiaSkeletonMap != null)
                {
                    if (toZone == ActiveZone.FantasiaForest) { triggerLocal = fantasiaSkeletonMap.ExitGateLocalPosition; label = "Về Rừng Fantasia"; return true; }
                    if (toZone == ActiveZone.FantasiaSkeletonCastle) { triggerLocal = fantasiaSkeletonMap.CitadelDoorLocalPosition; label = "Vào Lâu Đài Xương"; return true; }
                }
                break;
            case ActiveZone.FantasiaSkeletonCastle:
                if (toZone == ActiveZone.FantasiaSkeletonRealm && fantasiaSkeletonCastleMap != null) { triggerLocal = fantasiaSkeletonCastleMap.ExitTriggerLocal; label = "Ra Lãnh địa Xương"; return true; }
                break;
            case ActiveZone.FantasiaJapan:
                if (fantasiaJapanMap != null)
                {
                    if (toZone == ActiveZone.FantasiaForest) { triggerLocal = fantasiaJapanMap.ExitToriiLocalPosition; label = "Về Rừng Fantasia"; return true; }
                    if (toZone == ActiveZone.FantasiaNinjaVillage) { triggerLocal = fantasiaJapanMap.NinjaGateLocalPosition; label = "Vào Làng Ninja"; return true; }
                    if (toZone == ActiveZone.FantasiaMikoShrine) { triggerLocal = fantasiaJapanMap.MikoGateLocalPosition; label = "Vào Đền Miko"; return true; }
                    if (toZone == ActiveZone.FantasiaJapanCastle) { triggerLocal = fantasiaJapanMap.ShrineDoorLocalPosition; label = "Vào Thành Hoa Anh Đào"; return true; }
                }
                break;
            case ActiveZone.FantasiaJapanCastle:
                if (toZone == ActiveZone.FantasiaJapan && fantasiaJapanCastleMap != null) { triggerLocal = fantasiaJapanCastleMap.ExitTriggerLocal; label = "Ra Xứ Hoa Anh Đào"; return true; }
                break;
            case ActiveZone.FantasiaMikoShrine:
                if (fantasiaMikoShrineMap != null)
                {
                    if (toZone == ActiveZone.FantasiaJapan) { triggerLocal = fantasiaMikoShrineMap.ExitGateLocalPosition; label = "Về Xứ Anh Đào"; return true; }
                    if (toZone == ActiveZone.FantasiaChina) { triggerLocal = fantasiaMikoShrineMap.ChinaGateLocalPosition; label = "Vào Trung Nguyên"; return true; }
                    if (toZone == ActiveZone.FantasiaMikoHall) { triggerLocal = fantasiaMikoShrineMap.MainHallDoorLocalPosition; label = "Vào Chính Điện Miko"; return true; }
                }
                break;
            case ActiveZone.FantasiaMikoHall:
                if (toZone == ActiveZone.FantasiaMikoShrine && fantasiaMikoHallMap != null) { triggerLocal = fantasiaMikoHallMap.ExitTriggerLocal; label = "Ra Đền Thờ Miko"; return true; }
                break;
            case ActiveZone.FantasiaNinjaVillage:
                if (fantasiaNinjaMap != null)
                {
                    if (toZone == ActiveZone.FantasiaJapan) { triggerLocal = fantasiaNinjaMap.ExitGateLocalPosition; label = "Về Xứ Anh Đào"; return true; }
                    if (toZone == ActiveZone.FantasiaNinjaCastle) { triggerLocal = fantasiaNinjaMap.DojoDoorLocalPosition; label = "Vào Thành Ninja"; return true; }
                }
                break;
            case ActiveZone.FantasiaNinjaCastle:
                if (toZone == ActiveZone.FantasiaNinjaVillage && fantasiaNinjaCastleMap != null) { triggerLocal = fantasiaNinjaCastleMap.ExitTriggerLocal; label = "Ra Làng Ninja"; return true; }
                break;
            case ActiveZone.FantasiaCity:
                if (fantasiaCityMap != null)
                {
                    if (toZone == ActiveZone.FantasiaForest) { triggerLocal = fantasiaCityMap.ExitGateLocalPosition; label = "Ra Rừng Fantasia"; return true; }
                    if (toZone == ActiveZone.FantasiaArena) { triggerLocal = fantasiaCityMap.ArenaGateLocalPosition; label = "Vào Đấu trường"; return true; }
                    if (toZone == ActiveZone.FantasiaCastle) { triggerLocal = fantasiaCityMap.CastleDoorLocalPosition; label = "Vào Lâu đài"; return true; }
                    if (toZone == ActiveZone.FantasiaPrison) { triggerLocal = fantasiaCityMap.PrisonDoorLocalPosition; label = "Vào Nhà tù"; return true; }
                    if (toZone == ActiveZone.FantasiaGrandPlains) { triggerLocal = fantasiaCityMap.PlainsGateLocalPosition; label = "Ra Đại Đồng Bằng"; return true; }
                }
                break;
            case ActiveZone.FantasiaGrandPlains:
                if (fantasiaGrandPlainsMap != null)
                {
                    if (toZone == ActiveZone.FantasiaCity) { triggerLocal = fantasiaGrandPlainsMap.ExitGateLocalPosition; label = "Về Kinh thành"; return true; }
                    if (toZone == ActiveZone.FantasiaCentaurVillage) { triggerLocal = fantasiaGrandPlainsMap.CentaurGateLocalPosition; label = "Vào Làng Nhân Mã"; return true; }
                    if (toZone == ActiveZone.FantasiaVanXuan) { triggerLocal = fantasiaGrandPlainsMap.VanXuanGateLocalPosition; label = "Vào Vạn Xuân Thành"; return true; }
                    if (toZone == ActiveZone.FantasiaAmazon) { triggerLocal = fantasiaGrandPlainsMap.AmazonGateLocalPosition; label = "Vào Rừng Amazon"; return true; }
                }
                break;
            case ActiveZone.FantasiaCentaurVillage:
                if (toZone == ActiveZone.FantasiaGrandPlains && fantasiaCentaurVillageMap != null) { triggerLocal = fantasiaCentaurVillageMap.ExitGateLocalPosition; label = "Ra Đại Đồng Bằng"; return true; }
                break;
            case ActiveZone.FantasiaPrison:
                if (fantasiaPrisonMap != null)
                {
                    if (toZone == ActiveZone.FantasiaCity) { triggerLocal = fantasiaPrisonMap.ExitTriggerLocal; label = "Ra Kinh thành"; return true; }
                    if (toZone == ActiveZone.FantasiaPrisonB1) { triggerLocal = fantasiaPrisonMap.StairsDownLocal; label = "Xuống hầm B1"; return true; }
                }
                break;
            case ActiveZone.FantasiaPrisonB1:
            case ActiveZone.FantasiaPrisonB2:
            case ActiveZone.FantasiaPrisonB3:
            case ActiveZone.FantasiaPrisonB4:
            case ActiveZone.FantasiaPrisonB5:
            {
                int lvl = GetPrisonBasementLevel(fromZone);
                FantasiaPrisonBasementMap25D bMap = GetPrisonBasementMap(lvl);
                if (bMap != null)
                {
                    ActiveZone upZone = lvl == 1 ? ActiveZone.FantasiaPrison : GetPrisonBasementZone(lvl - 1);
                    if (toZone == upZone) { triggerLocal = bMap.StairsUpLocal; label = lvl == 1 ? "Lên Nhà tù B0" : $"Lên hầm B{lvl - 1}"; return true; }
                    if (bMap.HasStairsDown && lvl < 5 && toZone == GetPrisonBasementZone(lvl + 1)) { triggerLocal = bMap.StairsDownLocal; label = $"Xuống hầm B{lvl + 1}"; return true; }
                }
                break;
            }
            case ActiveZone.FantasiaCastle:
                if (toZone == ActiveZone.FantasiaCity && fantasiaCastleMap != null) { triggerLocal = fantasiaCastleMap.ExitTriggerLocal; label = "Ra Kinh thành"; return true; }
                break;
            case ActiveZone.FantasiaArena:
                if (fantasiaArenaMap != null)
                {
                    if (toZone == ActiveZone.FantasiaCity) { triggerLocal = fantasiaArenaMap.ExitGateLocalPosition; label = "Ra Kinh thành"; return true; }
                    if (toZone == ActiveZone.FantasiaDesert) { triggerLocal = fantasiaArenaMap.DesertGateLocalPosition; label = "Vào Sa Mạc"; return true; }
                    if (toZone == ActiveZone.FantasiaAmazon) { triggerLocal = fantasiaArenaMap.AmazonGateLocalPosition; label = "Vào Rừng Amazon"; return true; }
                    if (toZone == ActiveZone.FantasiaArenaKeep) { triggerLocal = fantasiaArenaMap.KeepDoorLocalPosition; label = "Vào Lâu đài Đấu trường"; return true; }
                }
                break;
            case ActiveZone.FantasiaArenaKeep:
                if (fantasiaArenaKeepMap != null)
                {
                    if (toZone == ActiveZone.FantasiaArena) { triggerLocal = fantasiaArenaKeepMap.ExitTriggerLocal; label = "Ra Đấu trường"; return true; }
                    if (toZone == ActiveZone.FantasiaArenaBasement) { triggerLocal = fantasiaArenaKeepMap.BasementDoorLocalPosition; label = "Xuống Tầng hầm"; return true; }
                }
                break;
            case ActiveZone.FantasiaArenaBasement:
                if (toZone == ActiveZone.FantasiaArenaKeep && fantasiaArenaBasementMap != null) { triggerLocal = fantasiaArenaBasementMap.ExitTriggerLocal; label = "Lên Đại điện"; return true; }
                break;
            case ActiveZone.FantasiaDesert:
                if (fantasiaDesertMap != null)
                {
                    if (toZone == ActiveZone.FantasiaArena) { triggerLocal = fantasiaDesertMap.ExitGateLocalPosition; label = "Về Đấu trường"; return true; }
                    if (toZone == ActiveZone.FantasiaPyramidInterior) { triggerLocal = fantasiaDesertMap.PyramidDoorLocalPosition; label = "Vào Kim Tự Tháp"; return true; }
                }
                break;
            case ActiveZone.FantasiaPyramidInterior:
                if (toZone == ActiveZone.FantasiaDesert && fantasiaPyramidInteriorMap != null) { triggerLocal = fantasiaPyramidInteriorMap.ExitTriggerLocal; label = "Ra Sa Mạc"; return true; }
                break;
            case ActiveZone.FantasiaAmazon:
                if (fantasiaAmazonMap != null)
                {
                    if (toZone == ActiveZone.FantasiaArena) { triggerLocal = fantasiaAmazonMap.ExitGateLocalPosition; label = "Về Đấu trường"; return true; }
                    if (toZone == ActiveZone.FantasiaMinotaurCave) { triggerLocal = fantasiaAmazonMap.MinotaurCaveLocalPosition; label = "Vào Hang Minotaur"; return true; }
                    if (toZone == ActiveZone.FantasiaAmazonPyramid) { triggerLocal = fantasiaAmazonMap.ZigguratDoorLocalPosition; label = "Vào Kim Tự Tháp Amazon"; return true; }
                    if (toZone == ActiveZone.FantasiaGrandPlains) { triggerLocal = fantasiaAmazonMap.PlainsGateLocalPosition; label = "Ra Đại Đồng Bằng"; return true; }
                }
                break;
            case ActiveZone.FantasiaAmazonPyramid:
                if (toZone == ActiveZone.FantasiaAmazon && fantasiaAmazonPyramidMap != null) { triggerLocal = fantasiaAmazonPyramidMap.ExitTriggerLocal; label = "Ra Rừng Amazon"; return true; }
                break;
            case ActiveZone.FantasiaMinotaurCave:
                if (toZone == ActiveZone.FantasiaAmazon && fantasiaMinotaurCaveMap != null) { triggerLocal = fantasiaMinotaurCaveMap.ExitGateLocalPosition; label = "Ra Rừng Amazon"; return true; }
                break;
        }
        return false;
    }

    private Vector2 BoundsTrigger(ApartmentWalkBounds25D bounds, Vector2 px)
    {
        if (bounds == null) return new Vector2(-9999f, -9999f);
        Vector3 l = bounds.PixelToLocal(px.x, px.y);
        return new Vector2(l.x, l.y);
    }

    private void HandleDoor(string key, string label, Vector2 triggerLocal, Vector2 playerLocal, float autoWalkDist, float promptDist, bool canPrompt, System.Action onEnter, bool allowAutoWalk = true)
    {
        if (_isTransitioning || onEnter == null) return;
        float dist = Vector2.Distance(playerLocal, triggerLocal);
        float interactDist = Mathf.Max(promptDist, autoWalkDist);
        if (canPrompt && dist <= interactDist)
        {
            InteractionMenu25D.EnsureInstance().Register(key, label, onEnter);
        }
    }

    private void HandleRoadExit(string key, string label, Vector2 triggerLocal, Vector2 playerLocal, bool canPrompt, System.Action onEnter)
    {
        if (_isTransitioning || onEnter == null || !canPrompt) return;
        if (_cachedHud == null) _cachedHud = FindAnyObjectByType<GameHUD25D>();
        if (_cachedHud != null && _cachedHud.IsAnyPanelOpen) return;

        if (_roadExitNeedsMove)
        {
            if (Vector2.Distance(playerLocal, _lastRoadLandLocal) < 0.25f) return;
            _roadExitNeedsMove = false;
        }

        // Auto-transition directly between outdoor modern city streets without confirmation.
        // Only entering houses/buildings (HandleDoor) asks the player to confirm.
        float dist = Vector2.Distance(playerLocal, triggerLocal);
        if (dist <= 0.88f)
        {
            _roadExitNeedsMove = true;
            _lastRoadLandLocal = playerLocal;
            onEnter();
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
                     b is FollowNPC25D || b is GymPatrolNPC25D || b is CaveExpMerchantNPC25D || b is PotionMerchantNPC25D ||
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
        if (!CanEnterZoneOrNotify(ActiveZone.FantasiaForest)) return;
        Vector2 spawn = fantasiaForestMap != null ? fantasiaForestMap.SpawnLocalPosition : Vector2.zero;
        StartCoroutine(DoWarpTransitionRoutine(ActiveZone.FantasiaForest, spawn, PlayerSpriteAnimator25D.FacingDirection.SE, TeleportVfx25D.Theme.ArcaneCyan, null));
    }

    public void GoToDemonRealm()
    {
        if (_isTransitioning || fantasiaDemonRealmRoot == null) return;
        if (!CanEnterZoneOrNotify(ActiveZone.FantasiaDemonRealm)) return;
        Vector2 spawn = fantasiaDemonRealmMap != null ? fantasiaDemonRealmMap.SpawnLocalPosition : Vector2.zero;
        StartCoroutine(DoWarpTransitionRoutine(ActiveZone.FantasiaDemonRealm, spawn, PlayerSpriteAnimator25D.FacingDirection.SE, TeleportVfx25D.Theme.AbyssCrimson, null));
    }

    public void ReturnFromDemonRealmToForest()
    {
        if (_isTransitioning || fantasiaForestRoot == null) return;
        Vector2 ret = fantasiaForestMap != null ? fantasiaForestMap.GridToLocal(6.0f, 6.0f) : Vector2.zero;
        StartCoroutine(DoWarpTransitionRoutine(ActiveZone.FantasiaForest, ret, PlayerSpriteAnimator25D.FacingDirection.SE, TeleportVfx25D.Theme.AbyssCrimson, null));
    }

    public void ReturnFromFantasiaToStreet()
    {
        if (_isTransitioning || streetRoot == null) return;
        Vector2 ret = streetMap != null ? streetMap.StreetFantasiaReturnLocal : streetReturnFromFantasiaPx;
        StartCoroutine(DoWarpTransitionRoutine(ActiveZone.Street, ret, PlayerSpriteAnimator25D.FacingDirection.SW, TeleportVfx25D.Theme.ArcaneCyan, null));
    }

    /// <summary>
    /// Warps the player to any Teleport Pillar waypoint (same-zone or cross-zone)
    /// with a full arcane rune-circle, light pillar, vortex veil & arrival shockwave VFX.
    /// </summary>
    public void TeleportTo(
        ActiveZone targetZone,
        Vector2 targetLocalPos,
        PlayerSpriteAnimator25D.FacingDirection facing,
        string destinationLabel = null)
    {
        if (_isTransitioning || playerMover == null) return;
        if (!CanEnterZoneOrNotify(targetZone)) return;
        if (IsMotorcycleRiding || (playerMover != null && playerMover.IsRiding))
        {
            GameHUD25D activeHud = FindAnyObjectByType<GameHUD25D>();
            if (activeHud != null) activeHud.ShowToast("Hãy xuống phương tiện trước khi dùng Trụ dịch chuyển!");
            return;
        }
        StartCoroutine(DoWarpTransitionRoutine(targetZone, targetLocalPos, facing, TeleportVfx25D.Theme.ArcaneCyan, destinationLabel));
    }

    private IEnumerator DoWarpTransitionRoutine(
        ActiveZone targetZone,
        Vector2 targetLocalPos,
        PlayerSpriteAnimator25D.FacingDirection facing,
        TeleportVfx25D.Theme theme,
        string destinationLabel)
    {
        _isTransitioning = true;
        _fadeAlpha = 0f;
        _fadeColor = Color.black;
        if (playerMover != null) playerMover.enabled = false;

        TeleportVfx25D vfx = TeleportVfx25D.EnsureInstance();
        yield return StartCoroutine(vfx.PlayTeleportSequence(
            playerMover != null ? playerMover.transform : null,
            theme,
            onSwapZone: () => SwapToZoneImmediate(targetZone, targetLocalPos, facing, true),
            onFinished: null));

        _cooldownTimer = cooldownAfterSpawn;
        if (playerMover != null) playerMover.enabled = true;
        _isTransitioning = false;
        _fadeColor = Color.black;
        _fadeAlpha = 0f;

        if (!string.IsNullOrEmpty(destinationLabel))
        {
            GameHUD25D activeHud = FindAnyObjectByType<GameHUD25D>();
            if (activeHud != null) activeHud.ShowToast($"Đã dịch chuyển tới {destinationLabel}!");
        }
    }

    /// <summary>Switches the active viewport cleanly to the cloned OnlineArenaRoot (zero single-player NPCs/doors/pillars).</summary>
    public void EnterOnlineArenaView(Transform onlineRoot, Vector2 spawnLocal, IWalkableMap25D onlineBounds, PlayerSpriteAnimator25D.FacingDirection facing = PlayerSpriteAnimator25D.FacingDirection.SE)
    {
        StopAllCoroutines();
        if (TeleportVfx25D.Instance != null)
            TeleportVfx25D.Instance.CancelAndReset(playerMover != null ? playerMover.transform : null);
        _isTransitioning = false;
        _isRespawning = false;
        _fadeAlpha = 0f;
        _deathBannerAlpha = 0f;
        _fadeColor = Color.black;

        EnsureModernCityWorld();
        if (houseRoot != null) houseRoot.SetActive(false);
        if (hallwayRoot != null) hallwayRoot.SetActive(false);
        if (rooftopRoot != null) rooftopRoot.SetActive(false);
        if (groceryRoot != null) groceryRoot.SetActive(false);
        if (gymInteriorRoot != null) gymInteriorRoot.SetActive(false);
        if (hospitalInteriorRoot != null) hospitalInteriorRoot.SetActive(false);
        if (hospitalFloor2Root != null) hospitalFloor2Root.SetActive(false);
        if (bikeShopInteriorRoot != null) bikeShopInteriorRoot.SetActive(false);
        if (companyOfficeRoot != null) companyOfficeRoot.SetActive(false);
        if (nightclubInteriorRoot != null) nightclubInteriorRoot.SetActive(false);
        if (_modernCityWorld != null) _modernCityWorld.DeactivateConnectedCity();
        else
        {
            if (streetRoot != null) streetRoot.SetActive(false);
            if (neighborhoodRoot != null) neighborhoodRoot.SetActive(false);
            if (gymStreetRoot != null) gymStreetRoot.SetActive(false);
            if (parkRoot != null) parkRoot.SetActive(false);
            if (eastStreetRoot != null) eastStreetRoot.SetActive(false);
        }
        if (fantasiaForestRoot != null) fantasiaForestRoot.SetActive(false);
        if (fantasiaHouseRoot != null) fantasiaHouseRoot.SetActive(false);
        if (goldShopRoot != null) goldShopRoot.SetActive(false);
        if (fantasiaCaveRoot != null) fantasiaCaveRoot.SetActive(false);
        if (fantasiaCaveFloor2Root != null) fantasiaCaveFloor2Root.SetActive(false);
        if (fantasiaCityRoot != null) fantasiaCityRoot.SetActive(false);
        if (fantasiaCastleRoot != null) fantasiaCastleRoot.SetActive(false);
        if (fantasiaPrisonRoot != null) fantasiaPrisonRoot.SetActive(false);
        EnsurePrisonBasementArrays();
        for (int i = 0; i < 5; i++)
            if (fantasiaPrisonBasementRoots[i] != null) fantasiaPrisonBasementRoots[i].SetActive(false);
        if (fantasiaGardenRoot != null) fantasiaGardenRoot.SetActive(false);
        if (fantasiaArenaRoot != null) fantasiaArenaRoot.SetActive(false);
        if (fantasiaArenaKeepRoot != null) fantasiaArenaKeepRoot.SetActive(false);
        if (fantasiaArenaBasementRoot != null) fantasiaArenaBasementRoot.SetActive(false);
        if (fantasiaVanXuanRoot != null) fantasiaVanXuanRoot.SetActive(false);
        if (fantasiaVanXuanPalaceRoot != null) fantasiaVanXuanPalaceRoot.SetActive(false);
        if (fantasiaDragonCaveRoot != null) fantasiaDragonCaveRoot.SetActive(false);
        if (fantasiaDemonRealmRoot != null) fantasiaDemonRealmRoot.SetActive(false);
        if (fantasiaJapanRoot != null) fantasiaJapanRoot.SetActive(false);
        if (fantasiaJapanCastleRoot != null) fantasiaJapanCastleRoot.SetActive(false);
        if (fantasiaMikoShrineRoot != null) fantasiaMikoShrineRoot.SetActive(false);
        if (fantasiaMikoHallRoot != null) fantasiaMikoHallRoot.SetActive(false);
        if (fantasiaNinjaRoot != null) fantasiaNinjaRoot.SetActive(false);
        if (fantasiaNinjaCastleRoot != null) fantasiaNinjaCastleRoot.SetActive(false);
        if (fantasiaSkeletonRoot != null) fantasiaSkeletonRoot.SetActive(false);
        if (fantasiaSkeletonCastleRoot != null) fantasiaSkeletonCastleRoot.SetActive(false);
        if (fantasiaIceForestRoot != null) fantasiaIceForestRoot.SetActive(false);
        if (fantasiaIceCityRoot != null) fantasiaIceCityRoot.SetActive(false);
        if (fantasiaBrutalCityRoot != null) fantasiaBrutalCityRoot.SetActive(false);
        if (fantasiaGrandPlainsRoot != null) fantasiaGrandPlainsRoot.SetActive(false);
        if (fantasiaCentaurVillageRoot != null) fantasiaCentaurVillageRoot.SetActive(false);
        if (fantasiaBeachRoot != null) fantasiaBeachRoot.SetActive(false);
        if (fantasiaChinaRoot != null) fantasiaChinaRoot.SetActive(false);
        if (fantasiaDesertRoot != null) fantasiaDesertRoot.SetActive(false);
        if (fantasiaPyramidInteriorRoot != null) fantasiaPyramidInteriorRoot.SetActive(false);
        EnsurePyramidFloorRoots();
        for (int i = 0; i < 3; i++)
            if (_pyramidFloorRoots[i] != null) _pyramidFloorRoots[i].SetActive(false);
        if (fantasiaAmazonRoot != null) fantasiaAmazonRoot.SetActive(false);
        if (fantasiaAmazonPyramidRoot != null) fantasiaAmazonPyramidRoot.SetActive(false);
        EnsureAmazonPyramidFloorRoots();
        for (int i = 0; i < 3; i++)
            if (_amazonPyramidFloorRoots[i] != null) _amazonPyramidFloorRoots[i].SetActive(false);
        if (fantasiaMinotaurCaveRoot != null) fantasiaMinotaurCaveRoot.SetActive(false);
        if (fantasiaReserveVaultRoot != null) fantasiaReserveVaultRoot.SetActive(false);

        if (onlineRoot != null) onlineRoot.gameObject.SetActive(true);
        if (playerMover != null && onlineRoot != null)
        {
            playerMover.transform.SetParent(onlineRoot, false);
            playerMover.transform.localPosition = new Vector3(spawnLocal.x, spawnLocal.y, 0f);
            playerMover.transform.localRotation = Quaternion.identity;
            playerMover.transform.localScale = Vector3.one * fantasiaPlayerScale;
            playerMover.SetWalkBounds(null);
            playerMover.SetFantasiaForestTileMap(null);
            playerMover.SetFantasiaArenaTileMap(null);
            playerMover.SetOverrideWalkableMap(onlineBounds);
            playerMover.UpdatePlaneDepthSort();
            playerMover.enabled = true;
        }
        if (playerAnimator != null) playerAnimator.SetFacing(facing);
        if (cameraFollow != null && playerMover != null)
        {
            cameraFollow.Target = playerMover.transform;
            cameraFollow.OrthographicSize = fantasiaCameraOrthoSize;
            cameraFollow.SmoothTime = fantasiaCameraSmoothTime;
            cameraFollow.ApplyViewNow();
        }
    }

    public void ApplyLoadedZone(ActiveZone targetZone, Vector2 localPos, PlayerSpriteAnimator25D.FacingDirection facing, bool relocateCompanions = true)
    {
        StopAllCoroutines();
        if (TeleportVfx25D.Instance != null)
            TeleportVfx25D.Instance.CancelAndReset(playerMover != null ? playerMover.transform : null);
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
        EnsureModernCityWorld();
        bool enteringConnectedCity = _modernCityWorld != null && ModernCityWorld25D.IsConnectedCityZone(targetZone);

        _currentZone = targetZone;
        if (houseRoot != null) houseRoot.SetActive(targetZone == ActiveZone.MainHouse);
        if (hallwayRoot != null) hallwayRoot.SetActive(targetZone == ActiveZone.Hallway);
        if (rooftopRoot != null) rooftopRoot.SetActive(targetZone == ActiveZone.Rooftop);
        if (groceryRoot != null) groceryRoot.SetActive(targetZone == ActiveZone.GroceryStore);
        if (gymInteriorRoot != null) gymInteriorRoot.SetActive(targetZone == ActiveZone.GymInterior);
        if (hospitalInteriorRoot != null) hospitalInteriorRoot.SetActive(targetZone == ActiveZone.HospitalInterior);
        if (hospitalFloor2Root != null) hospitalFloor2Root.SetActive(targetZone == ActiveZone.HospitalFloor2);
        if (bikeShopInteriorRoot != null) bikeShopInteriorRoot.SetActive(targetZone == ActiveZone.BikeShopInterior);
        if (companyOfficeRoot != null) companyOfficeRoot.SetActive(targetZone == ActiveZone.CompanyOffice);
        if (nightclubInteriorRoot != null) nightclubInteriorRoot.SetActive(targetZone == ActiveZone.NightclubInterior);

        if (enteringConnectedCity)
        {
            _modernCityWorld.ActivateConnectedCity();
        }
        else
        {
            if (_modernCityWorld != null) _modernCityWorld.DeactivateConnectedCity();
            else
            {
                if (streetRoot != null) streetRoot.SetActive(false);
                if (neighborhoodRoot != null) neighborhoodRoot.SetActive(false);
                if (gymStreetRoot != null) gymStreetRoot.SetActive(false);
                if (parkRoot != null) parkRoot.SetActive(false);
                if (eastStreetRoot != null) eastStreetRoot.SetActive(false);
            }
        }
        if (fantasiaForestRoot != null) fantasiaForestRoot.SetActive(targetZone == ActiveZone.FantasiaForest);
        if (fantasiaHouseRoot != null) fantasiaHouseRoot.SetActive(targetZone == ActiveZone.FantasiaHouse);
        if (goldShopRoot != null) goldShopRoot.SetActive(targetZone == ActiveZone.GoldShop);
        if (fantasiaCaveRoot != null) fantasiaCaveRoot.SetActive(targetZone == ActiveZone.FantasiaCave);
        if (fantasiaCaveFloor2Root != null) fantasiaCaveFloor2Root.SetActive(targetZone == ActiveZone.FantasiaCaveFloor2);
        if (fantasiaCityRoot != null) fantasiaCityRoot.SetActive(targetZone == ActiveZone.FantasiaCity);
        if (fantasiaCastleRoot != null) fantasiaCastleRoot.SetActive(targetZone == ActiveZone.FantasiaCastle);
        if (fantasiaPrisonRoot != null) fantasiaPrisonRoot.SetActive(targetZone == ActiveZone.FantasiaPrison);
        EnsurePrisonBasementArrays();
        for (int i = 0; i < 5; i++)
        {
            if (fantasiaPrisonBasementRoots[i] != null)
                fantasiaPrisonBasementRoots[i].SetActive(targetZone == GetPrisonBasementZone(i + 1));
        }
        if (fantasiaGardenRoot != null) fantasiaGardenRoot.SetActive(targetZone == ActiveZone.FantasiaGarden);
        if (fantasiaArenaRoot != null) fantasiaArenaRoot.SetActive(targetZone == ActiveZone.FantasiaArena);
        if (fantasiaArenaKeepRoot != null) fantasiaArenaKeepRoot.SetActive(targetZone == ActiveZone.FantasiaArenaKeep);
        if (fantasiaArenaBasementRoot != null) fantasiaArenaBasementRoot.SetActive(targetZone == ActiveZone.FantasiaArenaBasement);
        if (fantasiaVanXuanRoot != null) fantasiaVanXuanRoot.SetActive(targetZone == ActiveZone.FantasiaVanXuan);
        if (fantasiaVanXuanPalaceRoot != null) fantasiaVanXuanPalaceRoot.SetActive(targetZone == ActiveZone.FantasiaVanXuanPalace);
        if (fantasiaDragonCaveRoot != null) fantasiaDragonCaveRoot.SetActive(targetZone == ActiveZone.FantasiaDragonCave);
        if (fantasiaDemonRealmRoot != null) fantasiaDemonRealmRoot.SetActive(targetZone == ActiveZone.FantasiaDemonRealm);
        if (fantasiaJapanRoot != null) fantasiaJapanRoot.SetActive(targetZone == ActiveZone.FantasiaJapan);
        if (fantasiaJapanCastleRoot != null) fantasiaJapanCastleRoot.SetActive(targetZone == ActiveZone.FantasiaJapanCastle);
        if (fantasiaMikoShrineRoot != null) fantasiaMikoShrineRoot.SetActive(targetZone == ActiveZone.FantasiaMikoShrine);
        if (fantasiaMikoHallRoot != null) fantasiaMikoHallRoot.SetActive(targetZone == ActiveZone.FantasiaMikoHall);
        if (fantasiaNinjaRoot != null) fantasiaNinjaRoot.SetActive(targetZone == ActiveZone.FantasiaNinjaVillage);
        if (fantasiaNinjaCastleRoot != null) fantasiaNinjaCastleRoot.SetActive(targetZone == ActiveZone.FantasiaNinjaCastle);
        if (fantasiaSkeletonRoot != null) fantasiaSkeletonRoot.SetActive(targetZone == ActiveZone.FantasiaSkeletonRealm);
        if (fantasiaSkeletonCastleRoot != null) fantasiaSkeletonCastleRoot.SetActive(targetZone == ActiveZone.FantasiaSkeletonCastle);
        if (fantasiaIceForestRoot != null) fantasiaIceForestRoot.SetActive(targetZone == ActiveZone.FantasiaIceForest);
        if (fantasiaIceCityRoot != null) fantasiaIceCityRoot.SetActive(targetZone == ActiveZone.FantasiaIceCity);
        if (fantasiaBrutalCityRoot != null) fantasiaBrutalCityRoot.SetActive(targetZone == ActiveZone.FantasiaBrutalCity);
        if (fantasiaGrandPlainsRoot != null) fantasiaGrandPlainsRoot.SetActive(targetZone == ActiveZone.FantasiaGrandPlains);
        if (fantasiaCentaurVillageRoot != null) fantasiaCentaurVillageRoot.SetActive(targetZone == ActiveZone.FantasiaCentaurVillage);
        if (fantasiaBeachRoot != null) fantasiaBeachRoot.SetActive(targetZone == ActiveZone.FantasiaBeach);
        if (fantasiaChinaRoot != null) fantasiaChinaRoot.SetActive(targetZone == ActiveZone.FantasiaChina);
        if (fantasiaDesertRoot != null) fantasiaDesertRoot.SetActive(targetZone == ActiveZone.FantasiaDesert);
        if (fantasiaPyramidInteriorRoot != null) fantasiaPyramidInteriorRoot.SetActive(targetZone == ActiveZone.FantasiaPyramidInterior);
        EnsurePyramidFloorRoots();
        for (int i = 0; i < 3; i++)
            if (_pyramidFloorRoots[i] != null) _pyramidFloorRoots[i].SetActive(targetZone == GetPyramidFloorZone(i + 1));
        if (fantasiaAmazonRoot != null) fantasiaAmazonRoot.SetActive(targetZone == ActiveZone.FantasiaAmazon);
        if (fantasiaAmazonPyramidRoot != null) fantasiaAmazonPyramidRoot.SetActive(targetZone == ActiveZone.FantasiaAmazonPyramid);
        EnsureAmazonPyramidFloorRoots();
        for (int i = 0; i < 3; i++)
            if (_amazonPyramidFloorRoots[i] != null) _amazonPyramidFloorRoots[i].SetActive(targetZone == GetAmazonPyramidFloorZone(i + 1));
        if (fantasiaMinotaurCaveRoot != null) fantasiaMinotaurCaveRoot.SetActive(targetZone == ActiveZone.FantasiaMinotaurCave);
        if (fantasiaReserveVaultRoot != null) fantasiaReserveVaultRoot.SetActive(targetZone == ActiveZone.FantasiaReserveVault);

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
                targetScale = streetMap != null ? 0.48f : streetPlayerScale;
                break;
            case ActiveZone.Neighborhood:
                targetParent = neighborhoodRoot != null ? neighborhoodRoot.transform : null;
                targetBounds = neighborhoodMap != null ? null : neighborhoodBounds;
                targetScale = neighborhoodMap != null ? 0.48f : neighborhoodPlayerScale;
                break;
            case ActiveZone.GroceryStore:
                targetParent = groceryRoot != null ? groceryRoot.transform : null;
                targetBounds = groceryMap != null ? null : groceryBounds;
                targetScale = groceryMap != null ? 0.66f : groceryPlayerScale;
                break;
            case ActiveZone.GymStreet:
                targetParent = gymStreetRoot != null ? gymStreetRoot.transform : null;
                targetBounds = gymStreetMap != null ? null : gymStreetBounds;
                targetScale = gymStreetMap != null ? 0.48f : gymStreetPlayerScale;
                break;
            case ActiveZone.GymInterior:
                targetParent = gymInteriorRoot != null ? gymInteriorRoot.transform : null;
                targetBounds = gymInteriorMap != null ? null : gymInteriorBounds;
                targetScale = gymInteriorMap != null ? 0.60f : gymInteriorPlayerScale;
                break;
            case ActiveZone.HospitalInterior:
                targetParent = hospitalInteriorRoot != null ? hospitalInteriorRoot.transform : null;
                targetBounds = null;
                targetScale = hospitalPlayerScale;
                break;
            case ActiveZone.HospitalFloor2:
                targetParent = hospitalFloor2Root != null ? hospitalFloor2Root.transform : null;
                targetBounds = null;
                targetScale = hospitalPlayerScale;
                break;
            case ActiveZone.BikeShopInterior:
                targetParent = bikeShopInteriorRoot != null ? bikeShopInteriorRoot.transform : null;
                targetBounds = null;
                targetScale = bikeShopPlayerScale;
                break;
            case ActiveZone.Park:
                targetParent = parkRoot != null ? parkRoot.transform : null;
                targetBounds = parkMap != null ? null : parkBounds;
                targetScale = parkMap != null ? 0.48f : parkPlayerScale;
                break;
            case ActiveZone.EastStreet:
                targetParent = eastStreetRoot != null ? eastStreetRoot.transform : null;
                targetBounds = eastStreetMap != null ? null : eastStreetBounds;
                targetScale = eastStreetMap != null ? 0.48f : eastStreetPlayerScale;
                break;
            case ActiveZone.CompanyOffice:
                targetParent = companyOfficeRoot != null ? companyOfficeRoot.transform : null;
                targetBounds = companyOfficeMap != null ? null : companyOfficeBounds;
                targetScale = companyOfficeMap != null ? 0.58f : companyOfficePlayerScale;
                break;
            case ActiveZone.NightclubInterior:
                targetParent = nightclubInteriorRoot != null ? nightclubInteriorRoot.transform : null;
                targetBounds = null;
                targetScale = nightclubPlayerScale;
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
            case ActiveZone.FantasiaCaveFloor2:
                if (fantasiaCaveFloor2Map != null && fantasiaCaveMap != null)
                {
                    fantasiaCaveMap.CopySpritesTo(fantasiaCaveFloor2Map);
                    fantasiaCaveFloor2Map.EnsureGenerated();
                }
                targetParent = fantasiaCaveFloor2Root != null ? fantasiaCaveFloor2Root.transform : null;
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
            case ActiveZone.FantasiaPrison:
                targetParent = fantasiaPrisonRoot != null ? fantasiaPrisonRoot.transform : null;
                targetBounds = null;
                targetScale = castlePlayerScale;
                break;
            case ActiveZone.FantasiaPrisonB1:
            case ActiveZone.FantasiaPrisonB2:
            case ActiveZone.FantasiaPrisonB3:
            case ActiveZone.FantasiaPrisonB4:
            case ActiveZone.FantasiaPrisonB5:
            {
                GameObject bRoot = GetPrisonBasementRoot(GetPrisonBasementLevel(targetZone));
                targetParent = bRoot != null ? bRoot.transform : null;
                targetBounds = null;
                targetScale = castlePlayerScale;
                break;
            }
            case ActiveZone.FantasiaGarden:
                targetParent = fantasiaGardenRoot != null ? fantasiaGardenRoot.transform : null;
                targetBounds = null;
                targetScale = fantasiaPlayerScale;
                break;
            case ActiveZone.FantasiaArena:
                targetParent = fantasiaArenaRoot != null ? fantasiaArenaRoot.transform : null;
                targetBounds = null;
                targetScale = fantasiaPlayerScale;
                break;
            case ActiveZone.FantasiaArenaKeep:
                targetParent = fantasiaArenaKeepRoot != null ? fantasiaArenaKeepRoot.transform : null;
                targetBounds = null;
                targetScale = castlePlayerScale;
                break;
            case ActiveZone.FantasiaArenaBasement:
                targetParent = fantasiaArenaBasementRoot != null ? fantasiaArenaBasementRoot.transform : null;
                targetBounds = null;
                targetScale = castlePlayerScale;
                break;
            case ActiveZone.FantasiaVanXuan:
                targetParent = fantasiaVanXuanRoot != null ? fantasiaVanXuanRoot.transform : null;
                targetBounds = null;
                targetScale = fantasiaPlayerScale;
                break;
            case ActiveZone.FantasiaVanXuanPalace:
                targetParent = fantasiaVanXuanPalaceRoot != null ? fantasiaVanXuanPalaceRoot.transform : null;
                targetBounds = null;
                targetScale = castlePlayerScale;
                break;
            case ActiveZone.FantasiaDragonCave:
                targetParent = fantasiaDragonCaveRoot != null ? fantasiaDragonCaveRoot.transform : null;
                targetBounds = null;
                targetScale = fantasiaPlayerScale;
                break;
            case ActiveZone.FantasiaDemonRealm:
                targetParent = fantasiaDemonRealmRoot != null ? fantasiaDemonRealmRoot.transform : null;
                targetBounds = null;
                targetScale = fantasiaPlayerScale;
                break;
            case ActiveZone.FantasiaJapan:
                targetParent = fantasiaJapanRoot != null ? fantasiaJapanRoot.transform : null;
                targetBounds = null;
                targetScale = fantasiaPlayerScale;
                break;
            case ActiveZone.FantasiaJapanCastle:
                targetParent = fantasiaJapanCastleRoot != null ? fantasiaJapanCastleRoot.transform : null;
                targetBounds = null;
                targetScale = castlePlayerScale;
                break;
            case ActiveZone.FantasiaMikoShrine:
                targetParent = fantasiaMikoShrineRoot != null ? fantasiaMikoShrineRoot.transform : null;
                targetBounds = null;
                targetScale = fantasiaPlayerScale;
                break;
            case ActiveZone.FantasiaMikoHall:
                targetParent = fantasiaMikoHallRoot != null ? fantasiaMikoHallRoot.transform : null;
                targetBounds = null;
                targetScale = castlePlayerScale;
                break;
            case ActiveZone.FantasiaNinjaVillage:
                targetParent = fantasiaNinjaRoot != null ? fantasiaNinjaRoot.transform : null;
                targetBounds = null;
                targetScale = fantasiaPlayerScale;
                break;
            case ActiveZone.FantasiaNinjaCastle:
                targetParent = fantasiaNinjaCastleRoot != null ? fantasiaNinjaCastleRoot.transform : null;
                targetBounds = null;
                targetScale = castlePlayerScale;
                break;
            case ActiveZone.FantasiaSkeletonRealm:
                targetParent = fantasiaSkeletonRoot != null ? fantasiaSkeletonRoot.transform : null;
                targetBounds = null;
                targetScale = fantasiaPlayerScale;
                break;
            case ActiveZone.FantasiaSkeletonCastle:
                targetParent = fantasiaSkeletonCastleRoot != null ? fantasiaSkeletonCastleRoot.transform : null;
                targetBounds = null;
                targetScale = castlePlayerScale;
                break;
            case ActiveZone.FantasiaIceForest:
                targetParent = fantasiaIceForestRoot != null ? fantasiaIceForestRoot.transform : null;
                targetBounds = null;
                targetScale = fantasiaPlayerScale;
                break;
            case ActiveZone.FantasiaIceCity:
                targetParent = fantasiaIceCityRoot != null ? fantasiaIceCityRoot.transform : null;
                targetBounds = null;
                targetScale = fantasiaPlayerScale;
                break;
            case ActiveZone.FantasiaBrutalCity:
                targetParent = fantasiaBrutalCityRoot != null ? fantasiaBrutalCityRoot.transform : null;
                targetBounds = null;
                targetScale = fantasiaPlayerScale;
                break;
            case ActiveZone.FantasiaGrandPlains:
                targetParent = fantasiaGrandPlainsRoot != null ? fantasiaGrandPlainsRoot.transform : null;
                targetBounds = null;
                targetScale = fantasiaPlayerScale;
                break;
            case ActiveZone.FantasiaCentaurVillage:
                targetParent = fantasiaCentaurVillageRoot != null ? fantasiaCentaurVillageRoot.transform : null;
                targetBounds = null;
                targetScale = fantasiaPlayerScale;
                break;
            case ActiveZone.FantasiaBeach:
                targetParent = fantasiaBeachRoot != null ? fantasiaBeachRoot.transform : null;
                targetBounds = null;
                targetScale = fantasiaPlayerScale;
                break;
            case ActiveZone.FantasiaChina:
                targetParent = fantasiaChinaRoot != null ? fantasiaChinaRoot.transform : null;
                targetBounds = null;
                targetScale = fantasiaPlayerScale;
                break;
            case ActiveZone.FantasiaDesert:
                targetParent = fantasiaDesertRoot != null ? fantasiaDesertRoot.transform : null;
                targetBounds = null;
                targetScale = fantasiaPlayerScale;
                break;
            case ActiveZone.FantasiaPyramidInterior:
                targetParent = fantasiaPyramidInteriorRoot != null ? fantasiaPyramidInteriorRoot.transform : null;
                targetBounds = null;
                targetScale = castlePlayerScale;
                break;
            case ActiveZone.FantasiaPyramidB1:
            case ActiveZone.FantasiaPyramidB2:
            case ActiveZone.FantasiaPyramidB3:
            {
                EnsurePyramidFloorRoots();
                GameObject pr = GetPyramidFloorRoot(GetPyramidFloorLevel(targetZone));
                targetParent = pr != null ? pr.transform : null;
                targetBounds = null;
                targetScale = castlePlayerScale;
                break;
            }
            case ActiveZone.FantasiaAmazon:
                targetParent = fantasiaAmazonRoot != null ? fantasiaAmazonRoot.transform : null;
                targetBounds = null;
                targetScale = fantasiaPlayerScale;
                break;
            case ActiveZone.FantasiaAmazonPyramid:
                targetParent = fantasiaAmazonPyramidRoot != null ? fantasiaAmazonPyramidRoot.transform : null;
                targetBounds = null;
                targetScale = castlePlayerScale;
                break;
            case ActiveZone.FantasiaAmazonPyramidB1:
            case ActiveZone.FantasiaAmazonPyramidB2:
            case ActiveZone.FantasiaAmazonPyramidB3:
            {
                EnsureAmazonPyramidFloorRoots();
                GameObject apr = GetAmazonPyramidFloorRoot(GetAmazonPyramidFloorLevel(targetZone));
                targetParent = apr != null ? apr.transform : null;
                targetBounds = null;
                targetScale = castlePlayerScale;
                break;
            }
            case ActiveZone.FantasiaMinotaurCave:
                targetParent = fantasiaMinotaurCaveRoot != null ? fantasiaMinotaurCaveRoot.transform : null;
                targetBounds = null;
                targetScale = fantasiaPlayerScale;
                break;
            case ActiveZone.FantasiaReserveVault:
                targetParent = fantasiaReserveVaultRoot != null ? fantasiaReserveVaultRoot.transform : null;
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
        bool useHospitalTileMap = targetZone == ActiveZone.HospitalInterior && hospitalInteriorMap != null;
        bool useHospitalFloor2TileMap = targetZone == ActiveZone.HospitalFloor2 && hospitalFloor2Map != null;
        bool useBikeShopTileMap = targetZone == ActiveZone.BikeShopInterior && bikeShopInteriorMap != null;
        bool useNightclubTileMap = targetZone == ActiveZone.NightclubInterior && nightclubInteriorMap != null;
        bool useOfficeTileMap = targetZone == ActiveZone.CompanyOffice && companyOfficeMap != null;
        bool useGroceryTileMap = targetZone == ActiveZone.GroceryStore && groceryMap != null;
        bool useFantasiaHouseTileMap = targetZone == ActiveZone.FantasiaHouse && fantasiaHouseMap != null;
        bool useCastleTileMap = targetZone == ActiveZone.FantasiaCastle && fantasiaCastleMap != null;
        bool usePrisonTileMap = targetZone == ActiveZone.FantasiaPrison && fantasiaPrisonMap != null;
        int activeBasementLvl = GetPrisonBasementLevel(targetZone);
        FantasiaPrisonBasementMap25D activeBasementMap = activeBasementLvl > 0 ? GetPrisonBasementMap(activeBasementLvl) : null;
        bool usePrisonBasementTileMap = activeBasementMap != null;
        bool useArenaKeepTileMap = targetZone == ActiveZone.FantasiaArenaKeep && fantasiaArenaKeepMap != null;
        bool useArenaBasementTileMap = targetZone == ActiveZone.FantasiaArenaBasement && fantasiaArenaBasementMap != null;
        bool useSkeletonCastleTileMap = targetZone == ActiveZone.FantasiaSkeletonCastle && fantasiaSkeletonCastleMap != null;
        bool usePyramidInteriorTileMap = targetZone == ActiveZone.FantasiaPyramidInterior && fantasiaPyramidInteriorMap != null;
        int activePyrLvl = GetPyramidFloorLevel(targetZone);
        FantasiaPyramidFloorMap25D activePyrFloorMap = activePyrLvl > 0 ? GetPyramidFloorMap(activePyrLvl) : null;
        bool usePyramidFloorTileMap = activePyrFloorMap != null;
        bool useAmazonPyramidTileMap = targetZone == ActiveZone.FantasiaAmazonPyramid && fantasiaAmazonPyramidMap != null;
        int activeAmzPyrLvl = GetAmazonPyramidFloorLevel(targetZone);
        FantasiaAmazonPyramidFloorMap25D activeAmzPyrFloorMap = activeAmzPyrLvl > 0 ? GetAmazonPyramidFloorMap(activeAmzPyrLvl) : null;
        bool useAmazonPyramidFloorTileMap = activeAmzPyrFloorMap != null;
        bool useJapanCastleTileMap = targetZone == ActiveZone.FantasiaJapanCastle && fantasiaJapanCastleMap != null;
        bool useMikoHallTileMap = targetZone == ActiveZone.FantasiaMikoHall && fantasiaMikoHallMap != null;
        bool useNinjaCastleTileMap = targetZone == ActiveZone.FantasiaNinjaCastle && fantasiaNinjaCastleMap != null;
        bool useVanXuanPalaceTileMap = targetZone == ActiveZone.FantasiaVanXuanPalace && fantasiaVanXuanPalaceMap != null;
        ModularCityMap25D targetCityMap = targetZone == ActiveZone.GoldShop ? goldShopMap
            : (targetZone == ActiveZone.Rooftop ? rooftopMap
                : (targetZone == ActiveZone.Street ? streetMap
                    : (targetZone == ActiveZone.Neighborhood ? neighborhoodMap
                        : (targetZone == ActiveZone.GymStreet ? gymStreetMap
                            : (targetZone == ActiveZone.Park ? parkMap
                                : (targetZone == ActiveZone.EastStreet ? eastStreetMap : null))))));
        bool useLocalFollowMap = targetZone == ActiveZone.FantasiaForest || targetZone == ActiveZone.FantasiaCave || targetZone == ActiveZone.FantasiaCaveFloor2 || targetZone == ActiveZone.FantasiaCity || targetZone == ActiveZone.FantasiaArena || targetZone == ActiveZone.FantasiaVanXuan || targetZone == ActiveZone.FantasiaDragonCave || targetZone == ActiveZone.FantasiaDemonRealm || targetZone == ActiveZone.FantasiaJapan || targetZone == ActiveZone.FantasiaMikoShrine || targetZone == ActiveZone.FantasiaNinjaVillage || targetZone == ActiveZone.FantasiaSkeletonRealm || targetZone == ActiveZone.FantasiaIceForest || targetZone == ActiveZone.FantasiaIceCity || targetZone == ActiveZone.FantasiaBrutalCity || targetZone == ActiveZone.FantasiaBeach || targetZone == ActiveZone.FantasiaChina || targetZone == ActiveZone.FantasiaDesert || targetZone == ActiveZone.FantasiaAmazon || targetZone == ActiveZone.FantasiaMinotaurCave || targetZone == ActiveZone.FantasiaReserveVault || targetZone == ActiveZone.FantasiaGarden || targetZone == ActiveZone.FantasiaGrandPlains || targetZone == ActiveZone.FantasiaCentaurVillage
            || useMainHouseTileMap || useHallwayTileMap || useGymTileMap || useHospitalTileMap || useHospitalFloor2TileMap || useBikeShopTileMap || useNightclubTileMap || useOfficeTileMap || useGroceryTileMap
            || useFantasiaHouseTileMap || useCastleTileMap || usePrisonTileMap || usePrisonBasementTileMap || useArenaKeepTileMap || useArenaBasementTileMap || useSkeletonCastleTileMap || usePyramidInteriorTileMap || usePyramidFloorTileMap || useAmazonPyramidTileMap || useAmazonPyramidFloorTileMap || useJapanCastleTileMap || useMikoHallTileMap || useNinjaCastleTileMap || useVanXuanPalaceTileMap || targetCityMap != null;
        if (useLocalFollowMap)
        {
            playerMover.transform.localPosition = new Vector3(spawnPx.x, spawnPx.y, 0f);
            if (cameraFollow != null)
            {
                cameraFollow.Target = playerMover.transform;
                cameraFollow.OrthographicSize = useMainHouseTileMap ? mainHouseCameraOrthoSize
                    : (useHallwayTileMap ? hallwayCameraOrthoSize
                        : (useGymTileMap ? gymCameraOrthoSize
                            : ((useHospitalTileMap || useHospitalFloor2TileMap) ? hospitalCameraOrthoSize
                                : (useBikeShopTileMap ? bikeShopCameraOrthoSize
                                    : (useNightclubTileMap ? nightclubCameraOrthoSize
                                        : (useOfficeTileMap ? officeCameraOrthoSize
                                            : (useGroceryTileMap ? groceryCameraOrthoSize
                                                : (useFantasiaHouseTileMap ? fantasiaHouseCameraOrthoSize
                                                    : ((useCastleTileMap || usePrisonTileMap || usePrisonBasementTileMap || useArenaKeepTileMap || useArenaBasementTileMap || useSkeletonCastleTileMap || usePyramidInteriorTileMap || usePyramidFloorTileMap || useAmazonPyramidTileMap || useAmazonPyramidFloorTileMap || useJapanCastleTileMap || useMikoHallTileMap || useNinjaCastleTileMap || useVanXuanPalaceTileMap) ? castleCameraOrthoSize
                                                        : (targetZone == ActiveZone.GoldShop ? goldShopCameraOrthoSize
                                                            : (targetZone == ActiveZone.Rooftop ? rooftopCameraOrthoSize
                                                                : (targetZone == ActiveZone.Park ? parkCameraOrthoSize
                                                                    : (targetCityMap != null ? cityCameraOrthoSize : fantasiaCameraOrthoSize)))))))))))));
                cameraFollow.SmoothTime = (useMainHouseTileMap || useHallwayTileMap || useGymTileMap || useHospitalTileMap || useHospitalFloor2TileMap || useBikeShopTileMap || useNightclubTileMap || useOfficeTileMap || useGroceryTileMap || useFantasiaHouseTileMap || useCastleTileMap || usePrisonTileMap || usePrisonBasementTileMap || useArenaKeepTileMap || useArenaBasementTileMap || useSkeletonCastleTileMap || usePyramidInteriorTileMap || useAmazonPyramidTileMap || useJapanCastleTileMap || useMikoHallTileMap || useNinjaCastleTileMap || useVanXuanPalaceTileMap || targetCityMap != null)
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
        _lastRoadLandLocal = new Vector2(playerMover.transform.localPosition.x, playerMover.transform.localPosition.y);
        _roadExitNeedsMove = true;
        playerMover.SetWalkBounds(targetBounds);
        playerMover.SetHouseTileMap(useMainHouseTileMap ? mainHouseMap : null);
        playerMover.SetHallwayTileMap(useHallwayTileMap ? hallwayMap : null);
        playerMover.SetGymTileMap(useGymTileMap ? gymInteriorMap : null);
        playerMover.SetHospitalTileMap(useHospitalTileMap ? hospitalInteriorMap : null);
        playerMover.SetHospitalFloor2TileMap(useHospitalFloor2TileMap ? hospitalFloor2Map : null);
        playerMover.SetBikeShopTileMap(useBikeShopTileMap ? bikeShopInteriorMap : null);
        playerMover.SetNightclubTileMap(useNightclubTileMap ? nightclubInteriorMap : null);
        playerMover.SetOfficeTileMap(useOfficeTileMap ? companyOfficeMap : null);
        playerMover.SetGroceryTileMap(useGroceryTileMap ? groceryMap : null);
        playerMover.SetCityTileMap(targetCityMap);
        playerMover.SetModernCityWorld(enteringConnectedCity ? _modernCityWorld : null);
        playerMover.SetFantasiaHouseTileMap(useFantasiaHouseTileMap ? fantasiaHouseMap : null);
        playerMover.SetCastleTileMap(useCastleTileMap ? fantasiaCastleMap : null);
        playerMover.SetPrisonTileMap(usePrisonTileMap ? fantasiaPrisonMap : null);
        playerMover.SetPrisonBasementTileMap(activeBasementMap);
        playerMover.SetGardenTileMap(targetZone == ActiveZone.FantasiaGarden ? fantasiaGardenMap : null);
        playerMover.SetJapanTileMap(targetZone == ActiveZone.FantasiaJapan ? fantasiaJapanMap : null);
        playerMover.SetJapanCastleTileMap(useJapanCastleTileMap ? fantasiaJapanCastleMap : null);
        playerMover.SetMikoShrineTileMap(targetZone == ActiveZone.FantasiaMikoShrine ? fantasiaMikoShrineMap : null);
        playerMover.SetMikoHallTileMap(useMikoHallTileMap ? fantasiaMikoHallMap : null);
        playerMover.SetNinjaTileMap(targetZone == ActiveZone.FantasiaNinjaVillage ? fantasiaNinjaMap : null);
        playerMover.SetNinjaCastleTileMap(useNinjaCastleTileMap ? fantasiaNinjaCastleMap : null);
        playerMover.SetSkeletonTileMap(targetZone == ActiveZone.FantasiaSkeletonRealm ? fantasiaSkeletonMap : null);
        playerMover.SetSkeletonCastleTileMap(useSkeletonCastleTileMap ? fantasiaSkeletonCastleMap : null);
        playerMover.SetIceForestTileMap(targetZone == ActiveZone.FantasiaIceForest ? fantasiaIceForestMap : null);
        playerMover.SetIceCityTileMap(targetZone == ActiveZone.FantasiaIceCity ? fantasiaIceCityMap : null);
        playerMover.SetBrutalCityTileMap(targetZone == ActiveZone.FantasiaBrutalCity ? fantasiaBrutalCityMap : null);
        playerMover.SetBeachTileMap(targetZone == ActiveZone.FantasiaBeach ? fantasiaBeachMap : null);
        playerMover.SetChinaTileMap(targetZone == ActiveZone.FantasiaChina ? fantasiaChinaMap : null);
        playerMover.SetDesertTileMap(targetZone == ActiveZone.FantasiaDesert ? fantasiaDesertMap : null);
        playerMover.SetPyramidInteriorTileMap(usePyramidInteriorTileMap ? fantasiaPyramidInteriorMap : null);
        playerMover.SetAmazonTileMap(targetZone == ActiveZone.FantasiaAmazon ? fantasiaAmazonMap : null);
        playerMover.SetAmazonPyramidTileMap(useAmazonPyramidTileMap ? fantasiaAmazonPyramidMap : null);
        if (usePyramidFloorTileMap) playerMover.SetOverrideWalkableMap(activePyrFloorMap);
        else if (useAmazonPyramidFloorTileMap) playerMover.SetOverrideWalkableMap(activeAmzPyrFloorMap);
        playerMover.SetMinotaurCaveTileMap(targetZone == ActiveZone.FantasiaMinotaurCave ? fantasiaMinotaurCaveMap : null);
        playerMover.SetReserveVaultTileMap(targetZone == ActiveZone.FantasiaReserveVault ? fantasiaReserveVaultMap : null);
        playerMover.SetCaveTileMap(targetZone == ActiveZone.FantasiaCave ? fantasiaCaveMap : null);
        playerMover.SetCaveFloor2TileMap(targetZone == ActiveZone.FantasiaCaveFloor2 ? fantasiaCaveFloor2Map : null);
        playerMover.SetDemonRealmTileMap(targetZone == ActiveZone.FantasiaDemonRealm ? fantasiaDemonRealmMap : null);
        playerMover.SetFantasiaForestTileMap(targetZone == ActiveZone.FantasiaForest ? fantasiaForestMap : null);
        playerMover.SetFantasiaCityTileMap(targetZone == ActiveZone.FantasiaCity ? fantasiaCityMap : null);
        playerMover.SetGrandPlainsTileMap(targetZone == ActiveZone.FantasiaGrandPlains ? fantasiaGrandPlainsMap : null);
        playerMover.SetCentaurVillageTileMap(targetZone == ActiveZone.FantasiaCentaurVillage ? fantasiaCentaurVillageMap : null);
        playerMover.SetFantasiaArenaTileMap(targetZone == ActiveZone.FantasiaArena ? fantasiaArenaMap : null);
        playerMover.SetArenaKeepTileMap(useArenaKeepTileMap ? fantasiaArenaKeepMap : null);
        playerMover.SetArenaBasementTileMap(useArenaBasementTileMap ? fantasiaArenaBasementMap : null);
        playerMover.SetVanXuanTileMap(targetZone == ActiveZone.FantasiaVanXuan ? fantasiaVanXuanMap : null);
        playerMover.SetVanXuanPalaceTileMap(useVanXuanPalaceTileMap ? fantasiaVanXuanPalaceMap : null);
        playerMover.SetDragonCaveTileMap(targetZone == ActiveZone.FantasiaDragonCave ? fantasiaDragonCaveMap : null);
        playerMover.UpdatePlaneDepthSort();

        if (playerAnimator != null)
        {
            playerAnimator.SetFacing(facing);
        }

        // Bring actively following Fantasia companions (e.g. Arena Champion, Boudica, Minotaur, Goblin Slayer)
        // seamlessly across all outdoor/dungeon Fantasia zones!
        bool isFantasiaCombatZone = IsFantasiaCombatZone(targetZone);
        if (relocateCompanions && isFantasiaCombatZone && targetParent != null)
        {
            CompanionNPC25D[] allCompanions = FindObjectsByType<CompanionNPC25D>(FindObjectsInactive.Include);
            Vector2[] fanOffsets =
            {
                new Vector2(-1.06f, -0.22f),
                new Vector2( 1.06f, -0.22f),
                new Vector2(-0.70f,  0.74f),
                new Vector2( 0.70f,  0.74f),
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
                ? MotorcycleRide25D.DefaultCityBikeScale
                : (targetZone == ActiveZone.Neighborhood
                    ? neighborhoodBikeScale
                    : ((targetZone == ActiveZone.Park || targetZone == ActiveZone.EastStreet)
                        ? (targetZone == ActiveZone.Park ? parkBikeScale : eastStreetBikeScale)
                        : (targetZone == ActiveZone.GymStreet ? gymStreetBikeScale : streetBikeScale)));
            motorcycle.MoveWithPlayerToZone(targetParent, targetBounds, bikeScale, facing, targetCityMap);
        }

        // Bring the player's black muscle car seamlessly across outdoor city streets when driving!
        if (CarRide25D.Instance != null && CarRide25D.Instance.IsDriving &&
            (targetZone == ActiveZone.Street || targetZone == ActiveZone.Neighborhood ||
             targetZone == ActiveZone.GymStreet || targetZone == ActiveZone.Park ||
             targetZone == ActiveZone.EastStreet))
        {
            CarRide25D.Instance.MoveWithPlayerToZone(targetParent, CarRide25D.DefaultCarScale, facing, targetCityMap);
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
            GameAudioManager25D.PlayDoor();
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
            Matrix4x4 prevMatrix = ResponsiveGUI25D.Begin(out float vw, out float vh);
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
            float cy = vh * 0.5f;
            GUI.Label(new Rect(0f, cy - 42f, vw, 48f), "BẠN ĐÃ GỤC NGÃ", _deathTitleStyle);
            GUI.Label(new Rect(0f, cy + 12f, vw, 30f), "Đang hồi sinh về điểm xuất phát...", _deathSubStyle);
            ResponsiveGUI25D.End(prevMatrix);
        }
    }

    public static bool IsPrisonBasementZone(ActiveZone z)
    {
        return z == ActiveZone.FantasiaPrisonB1 ||
               z == ActiveZone.FantasiaPrisonB2 ||
               z == ActiveZone.FantasiaPrisonB3 ||
               z == ActiveZone.FantasiaPrisonB4 ||
               z == ActiveZone.FantasiaPrisonB5;
    }

    public static int GetPrisonBasementLevel(ActiveZone z)
    {
        switch (z)
        {
            case ActiveZone.FantasiaPrisonB1: return 1;
            case ActiveZone.FantasiaPrisonB2: return 2;
            case ActiveZone.FantasiaPrisonB3: return 3;
            case ActiveZone.FantasiaPrisonB4: return 4;
            case ActiveZone.FantasiaPrisonB5: return 5;
            default: return 0;
        }
    }

    public static ActiveZone GetPrisonBasementZone(int level)
    {
        switch (level)
        {
            case 1: return ActiveZone.FantasiaPrisonB1;
            case 2: return ActiveZone.FantasiaPrisonB2;
            case 3: return ActiveZone.FantasiaPrisonB3;
            case 4: return ActiveZone.FantasiaPrisonB4;
            case 5: return ActiveZone.FantasiaPrisonB5;
            default: return ActiveZone.FantasiaPrison;
        }
    }

    private void EnsurePrisonBasementArrays()
    {
        if (fantasiaPrisonBasementRoots == null || fantasiaPrisonBasementRoots.Length != 5)
        {
            GameObject[] nextRoots = new GameObject[5];
            if (fantasiaPrisonBasementRoots != null)
            {
                for (int i = 0; i < Mathf.Min(5, fantasiaPrisonBasementRoots.Length); i++)
                    nextRoots[i] = fantasiaPrisonBasementRoots[i];
            }
            fantasiaPrisonBasementRoots = nextRoots;
        }
        if (fantasiaPrisonBasementMaps == null || fantasiaPrisonBasementMaps.Length != 5)
        {
            FantasiaPrisonBasementMap25D[] nextMaps = new FantasiaPrisonBasementMap25D[5];
            if (fantasiaPrisonBasementMaps != null)
            {
                for (int i = 0; i < Mathf.Min(5, fantasiaPrisonBasementMaps.Length); i++)
                    nextMaps[i] = fantasiaPrisonBasementMaps[i];
            }
            fantasiaPrisonBasementMaps = nextMaps;
        }
    }

    private void EnsurePrisonBasementRoot(int level)
    {
        EnsurePrisonBasementArrays();
        int idx = level - 1;
        if (idx < 0 || idx >= 5) return;

        if (fantasiaPrisonBasementRoots[idx] != null)
        {
            if (fantasiaPrisonBasementMaps[idx] == null)
                fantasiaPrisonBasementMaps[idx] = fantasiaPrisonBasementRoots[idx].GetComponent<FantasiaPrisonBasementMap25D>();
            if (fantasiaPrisonBasementMaps[idx] != null)
                fantasiaPrisonBasementMaps[idx].ConfigureFloor(level);
            return;
        }

        if (fantasiaPrisonBasementMaps[idx] == null)
        {
            FantasiaPrisonBasementMap25D[] found = FindObjectsByType<FantasiaPrisonBasementMap25D>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < found.Length; i++)
            {
                if (found[i] != null && found[i].FloorIndex == level)
                {
                    fantasiaPrisonBasementMaps[idx] = found[i];
                    break;
                }
            }
        }

        if (fantasiaPrisonBasementMaps[idx] != null)
        {
            fantasiaPrisonBasementRoots[idx] = fantasiaPrisonBasementMaps[idx].gameObject;
            fantasiaPrisonBasementMaps[idx].ConfigureFloor(level);
            return;
        }

        GameObject go = new GameObject($"FantasiaPrisonB{level}Root");
        go.transform.position = Vector3.zero;
        if (fantasiaPrisonRoot != null) go.transform.rotation = fantasiaPrisonRoot.transform.rotation;
        else if (fantasiaCastleRoot != null) go.transform.rotation = fantasiaCastleRoot.transform.rotation;
        else if (cameraFollow != null) go.transform.rotation = cameraFollow.transform.rotation;
        go.AddComponent<Billboard25D>();
        FantasiaPrisonBasementMap25D map = go.AddComponent<FantasiaPrisonBasementMap25D>();
        map.ConfigureFloor(level);
        go.SetActive(false);

        fantasiaPrisonBasementRoots[idx] = go;
        fantasiaPrisonBasementMaps[idx] = map;
    }

    private GameObject GetPrisonBasementRoot(int level)
    {
        EnsurePrisonBasementArrays();
        int idx = level - 1;
        return (idx >= 0 && idx < 5) ? fantasiaPrisonBasementRoots[idx] : null;
    }

    private FantasiaPrisonBasementMap25D GetPrisonBasementMap(int level)
    {
        EnsurePrisonBasementArrays();
        int idx = level - 1;
        return (idx >= 0 && idx < 5) ? fantasiaPrisonBasementMaps[idx] : null;
    }

    private bool TryFindActivePrisonBasementZone(out ActiveZone zone)
    {
        EnsurePrisonBasementArrays();
        for (int i = 0; i < 5; i++)
        {
            if (fantasiaPrisonBasementRoots[i] != null && fantasiaPrisonBasementRoots[i].activeSelf)
            {
                zone = GetPrisonBasementZone(i + 1);
                return true;
            }
        }
        zone = ActiveZone.FantasiaPrison;
        return false;
    }

    public static bool IsPyramidFloorZone(ActiveZone z) =>
        z == ActiveZone.FantasiaPyramidB1 || z == ActiveZone.FantasiaPyramidB2 || z == ActiveZone.FantasiaPyramidB3;

    public static int GetPyramidFloorLevel(ActiveZone z) =>
        z == ActiveZone.FantasiaPyramidB1 ? 1 : (z == ActiveZone.FantasiaPyramidB2 ? 2 : (z == ActiveZone.FantasiaPyramidB3 ? 3 : 0));

    public static ActiveZone GetPyramidFloorZone(int level) =>
        level == 1 ? ActiveZone.FantasiaPyramidB1 : (level == 2 ? ActiveZone.FantasiaPyramidB2 : (level == 3 ? ActiveZone.FantasiaPyramidB3 : ActiveZone.FantasiaPyramidInterior));

    private void EnsurePyramidFloorRoots()
    {
        if (_pyramidFloorRoots == null || _pyramidFloorRoots.Length != 3) _pyramidFloorRoots = new GameObject[3];
        if (_pyramidFloorMaps == null || _pyramidFloorMaps.Length != 3) _pyramidFloorMaps = new FantasiaPyramidFloorMap25D[3];
        for (int i = 0; i < 3; i++)
        {
            int lvl = i + 1;
            if (_pyramidFloorRoots[i] != null) continue;
            GameObject go = new GameObject($"FantasiaPyramidB{lvl}Root");
            go.transform.position = Vector3.zero;
            if (fantasiaPyramidInteriorRoot != null) go.transform.rotation = fantasiaPyramidInteriorRoot.transform.rotation;
            else if (fantasiaCastleRoot != null) go.transform.rotation = fantasiaCastleRoot.transform.rotation;
            else if (cameraFollow != null) go.transform.rotation = cameraFollow.transform.rotation;
            go.AddComponent<Billboard25D>();
            var map = go.AddComponent<FantasiaPyramidFloorMap25D>();
            map.ConfigureFloor(lvl);
            go.SetActive(false);
            _pyramidFloorRoots[i] = go;
            _pyramidFloorMaps[i] = map;
        }
    }

    private GameObject GetPyramidFloorRoot(int level) => (level >= 1 && level <= 3) ? _pyramidFloorRoots[level - 1] : null;
    private FantasiaPyramidFloorMap25D GetPyramidFloorMap(int level) => (level >= 1 && level <= 3) ? _pyramidFloorMaps[level - 1] : null;

    public static bool IsAmazonPyramidFloorZone(ActiveZone z) =>
        z == ActiveZone.FantasiaAmazonPyramidB1 || z == ActiveZone.FantasiaAmazonPyramidB2 || z == ActiveZone.FantasiaAmazonPyramidB3;

    public static int GetAmazonPyramidFloorLevel(ActiveZone z) =>
        z == ActiveZone.FantasiaAmazonPyramidB1 ? 1 : (z == ActiveZone.FantasiaAmazonPyramidB2 ? 2 : (z == ActiveZone.FantasiaAmazonPyramidB3 ? 3 : 0));

    public static ActiveZone GetAmazonPyramidFloorZone(int level) =>
        level == 1 ? ActiveZone.FantasiaAmazonPyramidB1 : (level == 2 ? ActiveZone.FantasiaAmazonPyramidB2 : (level == 3 ? ActiveZone.FantasiaAmazonPyramidB3 : ActiveZone.FantasiaAmazonPyramid));

    private void EnsureAmazonPyramidFloorRoots()
    {
        if (_amazonPyramidFloorRoots == null || _amazonPyramidFloorRoots.Length != 3) _amazonPyramidFloorRoots = new GameObject[3];
        if (_amazonPyramidFloorMaps == null || _amazonPyramidFloorMaps.Length != 3) _amazonPyramidFloorMaps = new FantasiaAmazonPyramidFloorMap25D[3];
        for (int i = 0; i < 3; i++)
        {
            int lvl = i + 1;
            if (_amazonPyramidFloorRoots[i] != null) continue;
            GameObject go = new GameObject($"FantasiaAmazonPyramidB{lvl}Root");
            go.transform.position = Vector3.zero;
            if (fantasiaAmazonPyramidRoot != null) go.transform.rotation = fantasiaAmazonPyramidRoot.transform.rotation;
            else if (fantasiaCastleRoot != null) go.transform.rotation = fantasiaCastleRoot.transform.rotation;
            else if (cameraFollow != null) go.transform.rotation = cameraFollow.transform.rotation;
            go.AddComponent<Billboard25D>();
            var map = go.AddComponent<FantasiaAmazonPyramidFloorMap25D>();
            map.ConfigureFloor(lvl);
            go.SetActive(false);
            _amazonPyramidFloorRoots[i] = go;
            _amazonPyramidFloorMaps[i] = map;
        }
    }

    private GameObject GetAmazonPyramidFloorRoot(int level) => (level >= 1 && level <= 3) ? _amazonPyramidFloorRoots[level - 1] : null;
    private FantasiaAmazonPyramidFloorMap25D GetAmazonPyramidFloorMap(int level) => (level >= 1 && level <= 3) ? _amazonPyramidFloorMaps[level - 1] : null;
}
