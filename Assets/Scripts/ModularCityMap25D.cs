using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Unified modular 2:1 dimetric isometric map builder (Fantasia style) for:
/// GoldShop (14x10), Rooftop (16x10), Street (30x14), Neighborhood (30x15),
/// GymStreet (30x14), Park (34x20), and EastStreet (30x14).
/// Exposes exact grid collision, dynamic parked-bike obstacle support, and door/NPC anchors.
/// </summary>
[DisallowMultipleComponent]
public class ModularCityMap25D : MonoBehaviour, IWalkableMap25D
{
    public enum MapPreset
    {
        GoldShop,
        Rooftop,
        Street,
        Neighborhood,
        GymStreet,
        Park,
        EastStreet
    }

    [Header("Preset & Grid")]
    [SerializeField] private MapPreset preset = MapPreset.Street;
    [SerializeField] private int mapWidth = 20;
    [SerializeField] private int mapHeight = 10;
    [SerializeField] private float tileStepX = 1.26f;
    [SerializeField] private float tileStepY = 0.63f;
    [SerializeField] private float sortScale = 100f;
    [SerializeField] private Material spriteMaterial;

    [Header("Shared Terrain")]
    [SerializeField] private Sprite floorSidewalk;
    [SerializeField] private Sprite floorSidewalkAlt;
    [SerializeField] private Sprite floorTactile;
    [SerializeField] private Sprite floorAsphalt0;
    [SerializeField] private Sprite floorAsphalt1;
    [SerializeField] private Sprite floorCrosswalk;
    [SerializeField] private Sprite floorLaneDash;
    [SerializeField] private Sprite floorGrass0;
    [SerializeField] private Sprite floorGrass1;
    [SerializeField] private Sprite floorParkPath;
    [SerializeField] private Sprite floorRoofTerra;
    [SerializeField] private Sprite floorRoofConcrete;
    [SerializeField] private Sprite floorGoldMarble0;
    [SerializeField] private Sprite floorGoldMarble1;
    [SerializeField] private Sprite floorGoldBorder;
    [SerializeField] private Sprite floorGoldMedallion;

    [Header("Shared Walls & Awnings")]
    [SerializeField] private Sprite wallPlainSE;
    [SerializeField] private Sprite wallPlainSW;
    [SerializeField] private Sprite wallWindowSW;
    [SerializeField] private Sprite wallWindowSE;
    [SerializeField] private Sprite wallLowSE;
    [SerializeField] private Sprite wallLowSW;
    [SerializeField] private Sprite railingSE;
    [SerializeField] private Sprite railingSW;
    [SerializeField] private Sprite doorGlassSE;
    [SerializeField] private Sprite doorGlassSW;
    [SerializeField] private Sprite doorExitSW;
    [SerializeField] private Sprite goldWallSE;
    [SerializeField] private Sprite goldWallSW;
    [SerializeField] private Sprite goldDoorSE;
    [SerializeField] private Sprite awningBlueSE;
    [SerializeField] private Sprite awningGoldSW;

    [Header("Props")]
    [SerializeField] private Sprite propDoormat;
    [SerializeField] private Sprite propPlant;
    [SerializeField] private Sprite propBench;
    [SerializeField] private Sprite propWaterDispenser;
    [SerializeField] private Sprite propDryingRack;
    [SerializeField] private Sprite propPlanterBox;
    [SerializeField] private Sprite propRedSnackRack;
    [SerializeField] private Sprite propBoxes;
    [SerializeField] private Sprite propGoldCounter;
    [SerializeField] private Sprite propGoldCounterL;
    [SerializeField] private Sprite propGoldCabinet;
    [SerializeField] private Sprite propGoldCabinet2;
    [SerializeField] private Sprite propGoldCashier;
    [SerializeField] private Sprite propGoldSafe;
    [SerializeField] private Sprite propGoldAltar;
    [SerializeField] private Sprite propGoldBenchRed;
    [SerializeField] private Sprite propGoldStoolRed;
    [SerializeField] private Sprite propGoldAc;
    [SerializeField] private Sprite propGoldClock;
    [SerializeField] private Sprite propGoldScroll;
    [SerializeField] private Sprite propGoldCharm;
    [SerializeField] private Sprite propGoldExtinguisher;
    [SerializeField] private Sprite propCityTree;
    [SerializeField] private Sprite propCityLamp;
    [SerializeField] private Sprite propTeaStall;
    [SerializeField] private Sprite propScooter;
    [SerializeField] private Sprite propGuardBooth;
    [SerializeField] private Sprite propTrashGreen;
    [SerializeField] private Sprite propFountain;
    [SerializeField] private Sprite propGazebo;
    [SerializeField] private Sprite propLotusPond;
    [SerializeField] private Sprite propFitness;
    [SerializeField] private Sprite propParkBench;
    [SerializeField] private Sprite propParkHedge;
    [SerializeField] private Sprite propBush;
    [SerializeField] private Sprite propWaterTank;
    [SerializeField] private Sprite propSolarHeater;
    [SerializeField] private Sprite propAcUnit;
    [SerializeField] private Sprite propVegBox;
    [SerializeField] private Sprite propRoofTeaTable;
    [SerializeField] private Sprite propRoofCrates;

    [Header("Upgraded Multi-Story Facades (SW)")]
    [SerializeField] private Sprite bldgAptSW;
    [SerializeField] private Sprite bldgLobbySW;
    [SerializeField] private Sprite bldgCafeSW;
    [SerializeField] private Sprite bldgGoldSW;
    [SerializeField] private Sprite bldgStoreSW;
    [SerializeField] private Sprite bldgGymSW;
    [SerializeField] private Sprite bldgHospitalSW;
    [SerializeField] private Sprite bldgBikeShopSW;
    [SerializeField] private Sprite bldgNightclubSW;
    [SerializeField] private Sprite bldgOfficeSW;

    [Header("Upgraded Street & Rooftop Garden Props")]
    [SerializeField] private Sprite propBusStop;
    [SerializeField] private Sprite propBobaCart;
    [SerializeField] private Sprite propFlowerBed;
    [SerializeField] private Sprite propMenuStand;
    [SerializeField] private Sprite propTrafficLight;
    [SerializeField] private Sprite propElectricPole;
    [SerializeField] private Sprite propVending;
    [SerializeField] private Sprite propCafeSet;
    [SerializeField] private Sprite propBougainvillea;
    [SerializeField] private Sprite propCitrusPot;
    [SerializeField] private Sprite propPotCluster;
    [SerializeField] private Sprite propPergola;
    [SerializeField] private Sprite propTrellisHedge;
    [SerializeField] private Sprite propTallTree;

    private const string GeneratedContainerName = "GeneratedMap";

    private static readonly Dictionary<string, Sprite> RoadScooterSpriteCache = new Dictionary<string, Sprite>();
    private readonly List<TileMapLiveSync25D.GridRect> _obstacles = new List<TileMapLiveSync25D.GridRect>();
    private readonly Dictionary<string, TileMapLiveSync25D.GridRect> _dynamicObstacles = new Dictionary<string, TileMapLiveSync25D.GridRect>();
    private bool _collisionBuilt;
    private bool _isConnectedCity;
    private int _connectedOriginGx;
    private int _connectedOriginGy;
    private int _connectedSortOrderOffset;

    public MapPreset Preset => preset;
    public int MapWidth => mapWidth;
    public int MapHeight => mapHeight;
    public float SortScale => sortScale;
    public int ConnectedSortOrderOffset => _connectedSortOrderOffset;

    // ===== Anchors (single source of truth) =====
    // GoldShop (14x10)
    public Vector2 GoldExitTriggerLocal => GridToLocal(0.25f, 4.5f);
    public Vector2 GoldExitSpawnLocal => GridToLocal(1.45f, 4.5f);
    public Vector2 GoldOwnerNpcLocal => GridToLocal(6.8f, 2.85f);

    // Rooftop (16x10)
    public Vector2 RooftopExitTriggerLocal => GridToLocal(10.5f, 0.35f);
    public Vector2 RooftopExitSpawnLocal => GridToLocal(10.5f, 1.55f);
    public Vector2 YunaNpcLocal => GridToLocal(4.2f, 5.5f);

    // Street (30x14)
    public Vector2 StreetLobbyTriggerLocal => GridToLocal(12.5f, 0.35f);
    public Vector2 StreetLobbySpawnLocal => GridToLocal(12.5f, 1.85f);
    public Vector2 BikeShopDoorTriggerLocal => GridToLocal(16.5f, 0.35f);
    public Vector2 BikeShopDoorSpawnLocal => GridToLocal(16.5f, 1.85f);
    public Vector2 StreetLeftExitLocal => GridToLocal(0.3f, 9.2f);
    public Vector2 StreetLeftSpawnLocal => GridToLocal(2.0f, 9.2f);
    public Vector2 StreetRightExitLocal => GridToLocal(29.0f, 9.2f);
    public Vector2 StreetRightSpawnLocal => GridToLocal(27.2f, 9.2f);
    public Vector2 PeronaNpcLocal => GridToLocal(14.5f, 2.95f);
    public Vector2 StreetFantasiaReturnLocal => GridToLocal(14.8f, 4.3f);
    public Vector2 StreetBikeSpawnLocal => GridToLocal(19.6f, 7.6f);

    // Neighborhood (30x15)
    public Vector2 NbRightExitLocal => GridToLocal(29.0f, 10.0f);
    public Vector2 NbRightSpawnLocal => GridToLocal(27.0f, 10.0f);
    public Vector2 NbGoldTriggerLocal => GridToLocal(6.5f, 0.5f);
    public Vector2 NbGoldSpawnLocal => GridToLocal(6.5f, 2.1f);
    public Vector2 NbStoreTriggerLocal => GridToLocal(18.5f, 0.5f);
    public Vector2 NbStoreSpawnLocal => GridToLocal(18.5f, 2.1f);
    public Vector2[] SagiriPatrolLocal => new[]
    {
        GridToLocal(16.4f, 3.5f),
        GridToLocal(24.8f, 3.5f),
        GridToLocal(24.8f, 4.9f),
        GridToLocal(3.8f, 4.9f),
        GridToLocal(3.8f, 3.5f),
    };

    // GymStreet (30x14)
    public Vector2 GymStLeftExitLocal => GridToLocal(0.3f, 9.2f);
    public Vector2 GymStLeftSpawnLocal => GridToLocal(2.0f, 9.2f);
    public Vector2 GymStRightExitLocal => GridToLocal(29.0f, 9.2f);
    public Vector2 GymStRightSpawnLocal => GridToLocal(27.2f, 9.2f);
    public Vector2 GymStDoorTriggerLocal => GridToLocal(12.5f, 0.35f);
    public Vector2 GymStDoorSpawnLocal => GridToLocal(12.5f, 1.85f);
    public Vector2 HospitalDoorTriggerLocal => GridToLocal(16.5f, 0.35f);
    public Vector2 HospitalDoorSpawnLocal => GridToLocal(16.5f, 1.85f);
    public Vector2 CatGirlNpcLocal => GridToLocal(14.5f, 3.1f);

    // Park (34x20 base + 14-row northern back expansion gy=-14..-1; road extended to gy=21 when connected)
    public const int ParkBackExtensionRows = 14;
    public Vector2 ParkLeftExitLocal => GridToLocal(0.3f, 17.2f);
    public Vector2 ParkLeftSpawnLocal => GridToLocal(2.2f, 17.2f);
    public Vector2 ParkRightExitLocal => GridToLocal(33.0f, 17.2f);
    public Vector2 ParkRightSpawnLocal => GridToLocal(31.0f, 17.2f);

    // EastStreet (30x14)
    public Vector2 EastLeftExitLocal => GridToLocal(0.3f, 9.2f);
    public Vector2 EastLeftSpawnLocal => GridToLocal(2.0f, 9.2f);
    public Vector2 EastOfficeTriggerLocal => GridToLocal(12.5f, 0.35f);
    public Vector2 EastOfficeSpawnLocal => GridToLocal(12.5f, 1.85f);
    public Vector2 NightclubDoorTriggerLocal => GridToLocal(16.5f, 0.35f);
    public Vector2 NightclubDoorSpawnLocal => GridToLocal(16.5f, 1.85f);

    private void Awake()
    {
        EnsureBusStopOrientation();
        EnsureGrandStreetFacades();
        EnsureClearStreetDoorways();
        EnsureExtraCityGreenery();
        EnsureParkBackExtension();
        EnsureParkPerimeterWalls();
        EnsureBiggerCityTrees();
        EnsureCityCars();
        RefreshCollisionFromScene(true);
    }

    /// <summary>
    /// Moves any legacy SampleScene.unity sidewalk props that overlap a building exit spawn
    /// (specifically EastStreet Bench_1 at (16.2, 1.45) scale 0.92 trapping players exiting Nightclub at (16.5, 1.85)).
    /// </summary>
    private void EnsureClearStreetDoorways()
    {
        if (preset != MapPreset.EastStreet) return;
        Transform propsRoot = transform.Find(GeneratedContainerName + "/Props");
        if (propsRoot == null) return;

        Transform bench1 = propsRoot.Find("Bench_1");
        if (bench1 != null)
        {
            Vector2 bg = LocalToGrid(new Vector2(bench1.localPosition.x, bench1.localPosition.y));
            if (bg.x >= 15.0f && bg.x <= 18.0f && bg.y <= 2.6f)
            {
                Vector2 safePos = GridToLocal(19.0f, 1.55f);
                bench1.localPosition = new Vector3(safePos.x, safePos.y, 0f);
                float signX = bench1.localScale.x < 0f ? -1f : 1f;
                bench1.localScale = new Vector3(0.64f * signX, 0.64f, 1f);
            }
        }
    }

    /// <summary>
    /// Scales city canopy trees, potted tall trees, bougainvillea, and citrus trees noticeably
    /// larger so they tower naturally beside the player (0.48) and doubled 2.0x building facades.
    /// Runs idempotently on both baked SampleScene.unity trees and freshly spawned greenery.
    /// </summary>
    private void EnsureBiggerCityTrees()
    {
        if (preset == MapPreset.GoldShop) return;
        Transform propsRoot = transform.Find(GeneratedContainerName + "/Props");
        if (propsRoot == null) return;

        bool isRooftop = preset == MapPreset.Rooftop;
        for (int i = 0; i < propsRoot.childCount; i++)
        {
            Transform ch = propsRoot.GetChild(i);
            if (ch == null) continue;
            string n = ch.name;
            float cur = Mathf.Abs(ch.localScale.x);
            float target = cur;

            if (n.StartsWith("ParkTree") || n.StartsWith("Tree_"))
            {
                if (cur < 1.20f) target = Mathf.Clamp(cur * 1.46f, 1.28f, 1.44f);
            }
            else if (n.StartsWith("TallTree"))
            {
                float minT = isRooftop ? 1.12f : 1.06f;
                if (cur < minT) target = Mathf.Clamp(cur * 1.32f, minT, isRooftop ? 1.22f : 1.18f);
            }
            else if (n.StartsWith("Boug_"))
            {
                float minB = isRooftop ? 1.04f : 0.90f;
                if (cur < minB) target = Mathf.Clamp(cur * 1.28f, minB, isRooftop ? 1.12f : 1.02f);
            }
            else if (n.StartsWith("Citrus_"))
            {
                float minC = isRooftop ? 1.04f : 0.86f;
                if (cur < minC) target = Mathf.Clamp(cur * 1.28f, minC, isRooftop ? 1.12f : 0.98f);
            }

            if (target > cur + 0.01f)
            {
                float sx = ch.localScale.x < 0f ? -target : target;
                ch.localScale = new Vector3(sx, target, 1f);
            }
        }
    }

    /// <summary>
    /// Upgrades legacy 1.0x (15-building) street walls saved in SampleScene.unity to the
    /// doubled 2.0x (8/9-building, step=4.0) monumental facade row directly at runtime.
    /// </summary>
    private void EnsureGrandStreetFacades()
    {
        if (preset != MapPreset.Street && preset != MapPreset.Neighborhood &&
            preset != MapPreset.GymStreet && preset != MapPreset.EastStreet)
            return;

        Transform walls = transform.Find(GeneratedContainerName + "/Walls");
        if (walls == null) return;

        int expectedCount = preset == MapPreset.Neighborhood ? 9 : 8;
        Transform first = walls.Find("Facade_0");
        Vector2 expectedFirstPos = GridToLocal(preset == MapPreset.Neighborhood ? -1.5f : 0.5f, StreetFacadeY);
        bool alreadyGrand = walls.childCount == expectedCount &&
                            first != null &&
                            first.localScale.x >= StreetFacadeScale - 0.05f &&
                            Vector2.Distance(new Vector2(first.localPosition.x, first.localPosition.y), expectedFirstPos) <= 0.05f;
        if (alreadyGrand) return;

        for (int i = walls.childCount - 1; i >= 0; i--)
        {
            Transform ch = walls.GetChild(i);
            ch.SetParent(null, false);
            ch.gameObject.SetActive(false);
            if (Application.isPlaying) Destroy(ch.gameObject);
            else DestroyImmediate(ch.gameObject);
        }

        switch (preset)
        {
            case MapPreset.Street:
                PlaceFacadeRow(walls, new[]
                {
                    bldgCafeSW, bldgAptSW, bldgCafeSW,
                    bldgLobbySW,
                    bldgBikeShopSW != null ? bldgBikeShopSW : bldgCafeSW,
                    bldgAptSW, bldgCafeSW, bldgAptSW
                }, 0.5f);
                break;
            case MapPreset.Neighborhood:
                PlaceFacadeRow(walls, new[]
                {
                    bldgAptSW, bldgCafeSW, bldgGoldSW, bldgAptSW, bldgCafeSW,
                    bldgStoreSW, bldgCafeSW, bldgAptSW, bldgCafeSW
                }, -1.5f);
                break;
            case MapPreset.GymStreet:
                PlaceFacadeRow(walls, new[]
                {
                    bldgAptSW, bldgCafeSW, bldgAptSW,
                    bldgGymSW,
                    bldgHospitalSW != null ? bldgHospitalSW : bldgAptSW,
                    bldgCafeSW, bldgAptSW, bldgCafeSW
                }, 0.5f);
                break;
            case MapPreset.EastStreet:
                PlaceFacadeRow(walls, new[]
                {
                    bldgCafeSW, bldgOfficeSW, bldgAptSW,
                    bldgOfficeSW,
                    bldgNightclubSW != null ? bldgNightclubSW : bldgOfficeSW,
                    bldgOfficeSW, bldgCafeSW, bldgOfficeSW
                }, 0.5f);
                break;
        }
    }

    private Sprite LoadRoadScooterSprite(string color)
    {
        if (string.IsNullOrEmpty(color) || color == "red") return propScooter;
        if (RoadScooterSpriteCache.TryGetValue(color, out Sprite cached) && cached != null)
            return cached;

        Texture2D tex = Resources.Load<Texture2D>($"Vehicles/scooter_{color}");
        if (tex == null) return propScooter;

        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        Sprite s = Sprite.Create(
            tex,
            new Rect(0f, 0f, tex.width, tex.height),
            new Vector2(0.5f, 0.18f),
            100f,
            0,
            SpriteMeshType.FullRect
        );
        s.name = $"scooter_{color}";
        RoadScooterSpriteCache[color] = s;
        return s;
    }

    private void EnsureCityCars(Transform propsOverride = null)
    {
        if (preset == MapPreset.GoldShop || preset == MapPreset.Rooftop) return;
        Transform propsRoot = propsOverride != null ? propsOverride : transform.Find(GeneratedContainerName + "/Props");
        if (propsRoot == null) return;

        Material mat = spriteMaterial;
        if (mat == null)
        {
            SpriteRenderer siblingSr = GetComponentInChildren<SpriteRenderer>(true);
            if (siblingSr != null) mat = siblingSr.sharedMaterial;
        }

        // Strip any legacy sidewalk Scooter_* or ParkedCar_* baked in SampleScene.unity before placing roadway vehicles.
        // Unparent immediately so RefreshCollisionFromScene(true) in Awake() sees zero ghost sidewalk colliders!
        for (int i = propsRoot.childCount - 1; i >= 0; i--)
        {
            Transform ch = propsRoot.GetChild(i);
            if (ch == null) continue;
            if (ch.name.StartsWith("ParkedCar") || ch.name.StartsWith("Scooter"))
            {
                ch.SetParent(null, false);
                ch.gameObject.SetActive(false);
                if (Application.isPlaying) Destroy(ch.gameObject);
                else DestroyImmediate(ch.gameObject);
            }
        }

        void AddParkedCar(string name, string color, string dir, float gx, float gy)
        {
            // Legacy blue/orange/white asset files have ne/nw swapped relative to black;
            // red/green/silver car_*_nw.png are now true parallel NW sprites aligned to the roadway.
            string fileDir = (dir == "nw" && (color == "blue" || color == "orange" || color == "white")) ? "ne" : dir;
            Sprite s = CarRide25D.LoadCarSprite(color, fileDir);
            if (s == null) return;
            Vector2 pos = GridToLocal(gx, gy);
            GameObject go = new GameObject(name);
            go.transform.SetParent(propsRoot, false);
            go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
            go.transform.localScale = Vector3.one * CarRide25D.DefaultCarScale;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            if (mat != null) sr.sharedMaterial = mat;
            sr.sortingOrder = -Mathf.RoundToInt(pos.y * sortScale) + _connectedSortOrderOffset;
        }

        void AddRoadScooter(string name, string color, float gx, float gy)
        {
            Sprite s = LoadRoadScooterSprite(color);
            if (s == null) return;
            Vector2 pos = GridToLocal(gx, gy);
            GameObject go = new GameObject(name);
            go.transform.SetParent(propsRoot, false);
            go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
            go.transform.localScale = Vector3.one * 0.58f;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.flipX = true; // Aligns scooter parallel along the NW-SE roadway curb
            if (mat != null) sr.sharedMaterial = mat;
            sr.sortingOrder = -Mathf.RoundToInt(pos.y * sortScale) + _connectedSortOrderOffset;
        }

        // ALL cars (1.725x = 1.5x larger) and scooters are parked strictly PARALLEL ON THE ASPHALT ROADWAY
        // (upper & lower curb lanes, ZERO vehicles on sidewalks or crosswalks, 4.6-tile wide center driving lane!).
        // Black muscle car is strictly reserved for the single drivable PlayerBlackCar on StreetRoot.
        switch (preset)
        {
            case MapPreset.Street:
                // Asphalt roadway gy=5.5..13.5 (sidewalk gy=0..5, center dash gy=9, crosswalks gx=5,14,24, CruiserBike at 19.6,7.6)
                CarRide25D.EnsureSingletonOnStreet(this, mat); // PlayerBlackCar at (7.90, 7.05) SE
                // Upper asphalt curb lane (gy=7.05 -> footprint [5.80..7.10])
                AddParkedCar("ParkedCar_White_1",  "white",  "se",  3.20f,  7.05f);
                AddParkedCar("ParkedCar_Red_1",    "red",    "se", 11.75f,  7.05f);
                AddParkedCar("ParkedCar_Blue_1",   "blue",   "se", 17.30f,  7.05f);
                AddParkedCar("ParkedCar_Yellow_1", "yellow", "se", 27.05f,  7.05f);
                // Lower asphalt curb lane (gy=12.95 -> footprint [11.70..13.00])
                AddParkedCar("ParkedCar_Silver_1", "silver", "nw",  3.10f, 12.95f);
                AddParkedCar("ParkedCar_Orange_1", "orange", "nw",  7.90f, 12.95f);
                AddParkedCar("ParkedCar_Green_1",  "green",  "nw", 11.80f, 12.95f);
                AddParkedCar("ParkedCar_White_2",  "white",  "nw", 17.40f, 12.95f);
                AddParkedCar("ParkedCar_Blue_2",   "blue",   "nw", 21.40f, 12.95f);
                AddParkedCar("ParkedCar_Red_2",    "red",    "nw", 27.35f, 12.95f);
                // Roadway curbside scooters (strictly on asphalt, clear of all 1.725x cars)
                AddRoadScooter("Scooter_1", "red",  20.65f,  6.45f);
                AddRoadScooter("Scooter_2", "blue", 21.75f,  6.45f);
                AddRoadScooter("Scooter_3", "mint", 28.65f,  6.45f);
                AddRoadScooter("Scooter_4", "red",   0.65f, 12.75f);
                AddRoadScooter("Scooter_5", "blue", 15.10f, 12.75f);
                AddRoadScooter("Scooter_6", "mint", 22.85f, 12.75f);
                break;

            case MapPreset.Neighborhood:
                // Asphalt roadway gy=6.5..14.5 (sidewalk gy=0..6, center dash gy=10, crosswalks gx=5,14,24)
                // Upper asphalt curb lane (gy=8.05 -> footprint [6.80..8.10])
                AddParkedCar("ParkedCar_Blue_1",   "blue",   "se",  3.10f,  8.05f);
                AddParkedCar("ParkedCar_Orange_1", "orange", "se",  7.90f,  8.05f);
                AddParkedCar("ParkedCar_Silver_1", "silver", "se", 11.75f,  8.05f);
                AddParkedCar("ParkedCar_White_1",  "white",  "se", 17.30f,  8.05f);
                AddParkedCar("ParkedCar_Green_1",  "green",  "se", 21.30f,  8.05f);
                AddParkedCar("ParkedCar_Red_1",    "red",    "se", 27.30f,  8.05f);
                // Lower asphalt curb lane (gy=13.95 -> footprint [12.70..14.00])
                AddParkedCar("ParkedCar_Yellow_1", "yellow", "nw",  3.15f, 13.95f);
                AddParkedCar("ParkedCar_White_2",  "white",  "nw",  9.90f, 13.95f);
                AddParkedCar("ParkedCar_Red_2",    "red",    "nw", 17.50f, 13.95f);
                AddParkedCar("ParkedCar_Blue_2",   "blue",   "nw", 21.55f, 13.95f);
                AddParkedCar("ParkedCar_Silver_2", "silver", "nw", 27.35f, 13.95f);
                // Roadway curbside scooters
                AddRoadScooter("Scooter_1", "red",   0.65f,  7.45f);
                AddRoadScooter("Scooter_2", "mint", 15.00f,  7.45f);
                AddRoadScooter("Scooter_3", "blue", 22.75f,  7.45f);
                AddRoadScooter("Scooter_4", "red",  12.10f, 13.75f);
                AddRoadScooter("Scooter_5", "blue", 15.10f, 13.75f);
                break;

            case MapPreset.GymStreet:
                // Asphalt roadway gy=5.5..13.5 (sidewalk gy=0..5, center dash gy=9, crosswalks gx=5,14,24)
                // Upper asphalt curb lane (gy=7.05 -> footprint [5.80..7.10])
                AddParkedCar("ParkedCar_Silver_1", "silver", "se",  3.10f,  7.05f);
                AddParkedCar("ParkedCar_Orange_1", "orange", "se",  7.90f,  7.05f);
                AddParkedCar("ParkedCar_Blue_1",   "blue",   "se", 11.75f,  7.05f);
                AddParkedCar("ParkedCar_Red_1",    "red",    "se", 17.30f,  7.05f);
                AddParkedCar("ParkedCar_White_1",  "white",  "se", 21.30f,  7.05f);
                AddParkedCar("ParkedCar_Green_1",  "green",  "se", 27.05f,  7.05f);
                // Lower asphalt curb lane (gy=12.95 -> footprint [11.70..13.00])
                AddParkedCar("ParkedCar_Yellow_1", "yellow", "nw",  3.05f, 12.95f);
                AddParkedCar("ParkedCar_White_2",  "white",  "nw",  9.80f, 12.95f);
                AddParkedCar("ParkedCar_Blue_2",   "blue",   "nw", 17.45f, 12.95f);
                AddParkedCar("ParkedCar_Orange_2", "orange", "nw", 21.50f, 12.95f);
                AddParkedCar("ParkedCar_Silver_2", "silver", "nw", 27.35f, 12.95f);
                // Roadway curbside scooters
                AddRoadScooter("Scooter_1", "blue",  0.65f,  6.45f);
                AddRoadScooter("Scooter_2", "red",  22.70f,  6.45f);
                AddRoadScooter("Scooter_3", "mint", 28.65f,  6.45f);
                AddRoadScooter("Scooter_4", "red",  11.40f, 12.75f);
                AddRoadScooter("Scooter_5", "mint", 12.40f, 12.75f);
                AddRoadScooter("Scooter_6", "blue", 15.10f, 12.75f);
                break;

            case MapPreset.Park:
                // Asphalt roadway gy=13.5..19.5 (or 13.5..21.5 when connected seamlessly), center dash gy=17 when connected
                // Upper asphalt curb lane (gy=15.05 -> footprint [13.80..15.10])
                AddParkedCar("ParkedCar_White_1",  "white",  "se",  3.60f, 15.05f);
                AddParkedCar("ParkedCar_Blue_1",   "blue",   "se",  9.60f, 15.05f);
                AddParkedCar("ParkedCar_Red_1",    "red",    "se", 14.30f, 15.05f);
                AddParkedCar("ParkedCar_Green_1",  "green",  "se", 21.00f, 15.05f);
                AddParkedCar("ParkedCar_Orange_1", "orange", "se", 30.80f, 15.05f);
                // Lower asphalt curb lane (gy=20.95 when connected to match 8-row avenue, else 19.05)
                float parkLowerCarY = _isConnectedCity ? 20.95f : 19.05f;
                float parkLowerScooterY = _isConnectedCity ? 20.75f : 18.85f;
                AddParkedCar("ParkedCar_Yellow_1", "yellow", "nw",  3.70f, parkLowerCarY);
                AddParkedCar("ParkedCar_Silver_1", "silver", "nw", 11.80f, parkLowerCarY);
                AddParkedCar("ParkedCar_White_2",  "white",  "nw", 23.80f, parkLowerCarY);
                AddParkedCar("ParkedCar_Blue_2",   "blue",   "nw", 31.20f, parkLowerCarY);
                // Roadway curbside scooters
                AddRoadScooter("Scooter_1", "red",  23.70f, 14.45f);
                AddRoadScooter("Scooter_2", "mint", 24.80f, 14.45f);
                AddRoadScooter("Scooter_3", "blue",  8.30f, parkLowerScooterY);
                AddRoadScooter("Scooter_4", "red",  19.70f, parkLowerScooterY);
                break;

            case MapPreset.EastStreet:
                // Asphalt roadway gy=5.5..13.5 (sidewalk gy=0..5, center dash gy=9, crosswalks gx=5,14,24)
                // Upper asphalt curb lane (gy=7.05 -> footprint [5.80..7.10])
                AddParkedCar("ParkedCar_Orange_1", "orange", "se",  3.10f,  7.05f);
                AddParkedCar("ParkedCar_White_1",  "white",  "se",  7.90f,  7.05f);
                AddParkedCar("ParkedCar_Silver_1", "silver", "se", 11.75f,  7.05f);
                AddParkedCar("ParkedCar_Blue_1",   "blue",   "se", 17.30f,  7.05f);
                AddParkedCar("ParkedCar_Yellow_1", "yellow", "se", 21.30f,  7.05f);
                AddParkedCar("ParkedCar_Red_1",    "red",    "se", 27.05f,  7.05f);
                // Lower asphalt curb lane (gy=12.95 -> footprint [11.70..13.00])
                AddParkedCar("ParkedCar_Green_1",  "green",  "nw",  3.05f, 12.95f);
                AddParkedCar("ParkedCar_Red_2",    "red",    "nw",  7.90f, 12.95f);
                AddParkedCar("ParkedCar_White_2",  "white",  "nw", 11.80f, 12.95f);
                AddParkedCar("ParkedCar_Silver_2", "silver", "nw", 17.45f, 12.95f);
                AddParkedCar("ParkedCar_Blue_2",   "blue",   "nw", 21.50f, 12.95f);
                AddParkedCar("ParkedCar_Orange_2", "orange", "nw", 27.35f, 12.95f);
                // Roadway curbside scooters
                AddRoadScooter("Scooter_1", "blue",  0.65f,  6.45f);
                AddRoadScooter("Scooter_2", "red",  22.70f,  6.45f);
                AddRoadScooter("Scooter_3", "mint", 28.65f,  6.45f);
                AddRoadScooter("Scooter_4", "mint",  0.65f, 12.75f);
                AddRoadScooter("Scooter_5", "red",  15.10f, 12.75f);
                AddRoadScooter("Scooter_6", "blue", 22.90f, 12.75f);
                break;
        }
    }

    private void EnsureExtraCityGreenery(Transform propsOverride = null)
    {
        if (preset == MapPreset.GoldShop || preset == MapPreset.Rooftop) return;
        Transform propsRoot = propsOverride != null ? propsOverride : transform.Find(GeneratedContainerName + "/Props");
        if (propsRoot == null) return;

        void AddIfMissing(string name, Sprite sprite, float gx, float gy, float sc, bool flipX = false)
        {
            if (sprite == null || propsRoot.Find(name) != null) return;
            PlaceProp(name, propsRoot, sprite, gx, gy, sc, flipX);
        }

        switch (preset)
        {
            case MapPreset.Street:
                // Clean, uncluttered sidewalk greenery (clear of crosswalks, doorways, props, NPCs & alley mouths)
                AddIfMissing("Tree_Ex2", propCityTree, 25.00f, 3.60f, 0.86f, false);
                AddIfMissing("Tree_Ex3", propCityTree, 26.15f, 4.35f, 0.88f, false);
                AddIfMissing("Tree_Ex7", propCityTree, 23.60f, 4.05f, 0.84f, false);
                AddIfMissing("Tree_Ex8", propCityTree, 1.80f, 2.75f, 0.80f, true);
                AddIfMissing("Bush_Ex1", propBush, 26.05f, 3.05f, 0.72f, false);
                AddIfMissing("FlowerBed_Ex1", propFlowerBed, 15.80f, 4.95f, 0.62f, false);
                AddIfMissing("TallTree_Ex2", propTallTree, 18.85f, 1.95f, 0.82f, true);
                AddIfMissing("TallTree_Ex3", propTallTree, 28.45f, 2.10f, 0.82f, false);
                break;

            case MapPreset.Neighborhood:
                // Clean, uncluttered sidewalk greenery (clear of crosswalks, Sagiri, Hibari & Alley 1 mouth)
                AddIfMissing("Tree_Ex2", propCityTree, 7.45f, 6.00f, 0.90f, false);
                AddIfMissing("Tree_Ex3", propCityTree, 15.40f, 6.00f, 0.86f, true);
                AddIfMissing("Tree_Ex4", propCityTree, 23.45f, 6.00f, 0.88f, false);
                AddIfMissing("Tree_Ex5", propCityTree, 2.20f, 3.55f, 0.84f, false);
                AddIfMissing("Tree_Ex6", propCityTree, 26.60f, 3.45f, 0.84f, true);
                AddIfMissing("Tree_Ex8", propCityTree, 0.45f, 4.65f, 0.84f, true);
                AddIfMissing("Bush_Ex2", propBush, 9.95f, 6.10f, 0.72f, true);
                AddIfMissing("TallTree_Ex1", propTallTree, 2.30f, 2.15f, 0.82f, false);
                AddIfMissing("TallTree_Ex2", propTallTree, 8.05f, 2.15f, 0.82f, true);
                AddIfMissing("Boug_Ex1", propBougainvillea, 10.25f, 2.05f, 0.72f, false);
                AddIfMissing("Boug_Ex2", propBougainvillea, 26.25f, 2.05f, 0.72f, true);
                break;

            case MapPreset.GymStreet:
                // Clean, uncluttered sidewalk greenery (clear of crosswalks, CatGirl_NPC, Bench_2 & alley mouths)
                AddIfMissing("Tree_Ex1", propCityTree, 3.95f, 4.90f, 0.88f, true);
                AddIfMissing("Tree_Ex2", propCityTree, 7.25f, 4.90f, 0.90f, false);
                AddIfMissing("Tree_Ex3", propCityTree, 18.50f, 4.90f, 0.90f, true);
                AddIfMissing("Tree_Ex4", propCityTree, 26.10f, 4.40f, 0.88f, false);
                AddIfMissing("Tree_Ex6", propCityTree, 2.65f, 3.55f, 0.84f, true);
                AddIfMissing("Tree_Ex7", propCityTree, 23.25f, 3.65f, 0.84f, false);
                AddIfMissing("FlowerBed_Ex1", propFlowerBed, 24.45f, 3.65f, 0.62f, false);
                AddIfMissing("Boug_Ex1", propBougainvillea, 3.55f, 1.95f, 0.72f, false);
                AddIfMissing("Boug_Ex3", propBougainvillea, 5.75f, 3.25f, 0.70f, true);
                break;

            case MapPreset.EastStreet:
                // Clean, uncluttered sidewalk greenery (clear of crosswalks, CafeSet_2, MenuStand_1 & Alley 4 mouth)
                AddIfMissing("Tree_Ex1", propCityTree, 2.55f, 4.90f, 0.88f, true);
                AddIfMissing("Tree_Ex2", propCityTree, 6.20f, 2.85f, 0.86f, false);
                AddIfMissing("Tree_Ex3", propCityTree, 10.60f, 2.95f, 0.86f, false);
                AddIfMissing("Tree_Ex4", propCityTree, 20.60f, 3.10f, 0.86f, true);
                AddIfMissing("Tree_Ex5", propCityTree, 26.00f, 4.40f, 0.88f, true);
                AddIfMissing("Tree_Ex7", propCityTree, 4.65f, 3.55f, 0.84f, true);
                AddIfMissing("Tree_Ex8", propCityTree, 23.05f, 3.55f, 0.84f, false);
                AddIfMissing("Tree_Ex9", propCityTree, 29.15f, 3.90f, 0.86f, true);
                AddIfMissing("Bush_Ex2", propBush, 24.55f, 3.35f, 0.72f, false);
                AddIfMissing("Boug_Ex1", propBougainvillea, 4.65f, 1.95f, 0.72f, false);
                AddIfMissing("TallTree_Ex3", propTallTree, 28.65f, 2.05f, 0.82f, false);
                AddIfMissing("Boug_Ex3", propBougainvillea, 2.05f, 2.85f, 0.70f, true);
                break;

            case MapPreset.Park:
                // Lush extra canopy trees along north, west, east, and corner lawns (clear of paths & NPCs)
                AddIfMissing("ParkTree_Ex1", propCityTree, 3.40f, 1.15f, 0.84f, true);
                AddIfMissing("ParkTree_Ex2", propCityTree, 9.20f, 1.15f, 0.84f, false);
                AddIfMissing("ParkTree_Ex3", propCityTree, 13.00f, 1.15f, 0.82f, true);
                AddIfMissing("ParkTree_Ex4", propCityTree, 21.60f, 1.15f, 0.82f, false);
                AddIfMissing("ParkTree_Ex5", propCityTree, 25.80f, 1.25f, 0.84f, true);
                AddIfMissing("ParkTree_Ex6", propCityTree, 30.20f, 1.35f, 0.84f, false);
                AddIfMissing("ParkTree_Ex7", propCityTree, 1.50f, 3.55f, 0.84f, false);
                AddIfMissing("ParkTree_Ex8", propCityTree, 32.10f, 3.70f, 0.84f, true);
                AddIfMissing("ParkTree_Ex9", propCityTree, 1.60f, 7.80f, 0.82f, true);
                AddIfMissing("ParkTree_Ex10", propCityTree, 32.30f, 7.90f, 0.82f, false);
                AddIfMissing("ParkTree_Ex11", propCityTree, 8.60f, 11.15f, 0.82f, false);
                AddIfMissing("ParkTree_Ex12", propCityTree, 23.40f, 11.15f, 0.82f, true);
                AddIfMissing("ParkTree_Ex13", propCityTree, 2.60f, 11.05f, 0.82f, false);
                AddIfMissing("ParkTree_Ex14", propCityTree, 12.60f, 2.40f, 0.80f, true);
                AddIfMissing("ParkTree_Ex15", propCityTree, 21.20f, 2.40f, 0.80f, false);
                AddIfMissing("ParkTree_Ex16", propCityTree, 31.40f, 11.45f, 0.80f, true);
                // Tall leafy & flowering bougainvillea accents framing lawns
                AddIfMissing("TallTree_Ex1", propTallTree, 5.20f, 2.75f, 0.80f, false);
                AddIfMissing("TallTree_Ex2", propTallTree, 10.60f, 2.85f, 0.80f, true);
                AddIfMissing("TallTree_Ex3", propTallTree, 23.50f, 2.85f, 0.80f, false);
                AddIfMissing("TallTree_Ex4", propTallTree, 29.20f, 2.95f, 0.80f, true);
                AddIfMissing("Boug_Ex1", propBougainvillea, 4.40f, 4.95f, 0.72f, false);
                AddIfMissing("Boug_Ex2", propBougainvillea, 29.30f, 5.10f, 0.72f, true);
                AddIfMissing("Boug_Ex3", propBougainvillea, 5.80f, 10.85f, 0.70f, false);
                AddIfMissing("Boug_Ex4", propBougainvillea, 27.60f, 10.85f, 0.70f, true);
                AddIfMissing("Boug_Ex5", propBougainvillea, 1.40f, 11.10f, 0.68f, false);
                AddIfMissing("Boug_Ex6", propBougainvillea, 32.50f, 4.80f, 0.68f, true);
                break;
        }
    }

    private void EnsureBusStopOrientation()
    {
        // city_bus_stop.png natively opens SE; on all NW-SE streets the road lies to the SW, so flipX=true faces SW.
        if (preset == MapPreset.GoldShop || preset == MapPreset.Rooftop) return;
        Transform propsRoot = transform.Find(GeneratedContainerName + "/Props");
        if (propsRoot == null) return;
        for (int i = 0; i < propsRoot.childCount; i++)
        {
            Transform ch = propsRoot.GetChild(i);
            if (ch != null && ch.name.StartsWith("BusStop") && ch.TryGetComponent(out SpriteRenderer sr))
                sr.flipX = true;
        }
    }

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

    public void SetDynamicObstacleLocal(Vector2 localPos, float halfW = 0.65f, float halfH = 0.45f)
    {
        SetDynamicObstacleLocal("default", localPos, halfW, halfH);
    }

    public void SetDynamicObstacleLocal(string key, Vector2 localPos, float halfW = 0.65f, float halfH = 0.45f)
    {
        SetDynamicObstacleRectLocal(key, localPos, 0f, halfW, 0f, halfH);
    }

    public void SetDynamicObstacleRectLocal(string key, Vector2 localPos, float offsetX, float halfW, float offsetY, float halfH)
    {
        if (string.IsNullOrEmpty(key)) key = "default";
        Vector2 g = LocalToGrid(localPos);
        float cx = g.x + offsetX;
        float cy = g.y + offsetY;
        _dynamicObstacles[key] = new TileMapLiveSync25D.GridRect(cx - halfW, cx + halfW, cy - halfH, cy + halfH);
    }

    public void ClearDynamicObstacle()
    {
        ClearDynamicObstacle("default");
    }

    public void ClearDynamicObstacle(string key)
    {
        if (string.IsNullOrEmpty(key)) key = "default";
        _dynamicObstacles.Remove(key);
    }

    public void BuildMap()
    {
        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        switch (preset)
        {
            case MapPreset.GoldShop: mapWidth = 14; mapHeight = 10; break;
            case MapPreset.Rooftop: mapWidth = 16; mapHeight = 10; break;
            case MapPreset.Neighborhood: mapWidth = 30; mapHeight = 15; break;
            case MapPreset.Park: mapWidth = 34; mapHeight = 20; break;
            default: mapWidth = 30; mapHeight = 14; break;
        }

        GameObject root = new GameObject(GeneratedContainerName);
        root.transform.SetParent(transform, false);
        Transform terrain = new GameObject("Terrain").transform; terrain.SetParent(root.transform, false);
        Transform decor = new GameObject("FloorDecor").transform; decor.SetParent(root.transform, false);
        Transform walls = new GameObject("Walls").transform; walls.SetParent(root.transform, false);
        Transform props = new GameObject("Props").transform; props.SetParent(root.transform, false);

        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int sx = Mathf.Max(0, sum - (mapHeight - 1));
            int ex = Mathf.Min(mapWidth - 1, sum);
            for (int gx = sx; gx <= ex; gx++)
            {
                int gy = sum - gx;
                Sprite s = PickFloor(gx, gy);
                CreateSprite($"T_{gx}_{gy}", terrain, s, GridToLocal(gx, gy), 1f, -20000 + sum * 2, false);
            }
        }

        switch (preset)
        {
            case MapPreset.GoldShop: BuildGoldShop(decor, walls, props); break;
            case MapPreset.Rooftop: BuildRooftop(decor, walls, props); break;
            case MapPreset.Street: BuildStreet(decor, walls, props); break;
            case MapPreset.Neighborhood: BuildNeighborhood(decor, walls, props); break;
            case MapPreset.GymStreet: BuildGymStreet(decor, walls, props); break;
            case MapPreset.Park: BuildPark(decor, walls, props); break;
            case MapPreset.EastStreet: BuildEastStreet(decor, walls, props); break;
        }

        EnsureExtraCityGreenery(props);
        EnsureParkBackExtension();
        EnsureParkPerimeterWalls();
        EnsureBiggerCityTrees();
        EnsureCityCars(props);
        RefreshCollisionFromScene(true);
    }

    private Sprite PickFloor(int gx, int gy)
    {
        switch (preset)
        {
            case MapPreset.GoldShop:
                if (gx == 1 || gx == mapWidth - 2 || gy == 1 || gy == mapHeight - 2) return floorGoldBorder != null ? floorGoldBorder : floorGoldMarble0;
                if (gx == 6 && gy == 6 && floorGoldMedallion != null) return floorGoldMedallion;
                if (gx == 7 && gy == 6 && floorGoldMedallion != null) return floorGoldMedallion;
                return (gx + gy) % 2 == 0 ? floorGoldMarble0 : floorGoldMarble1;
            case MapPreset.Rooftop:
                return gx <= 8 ? floorRoofTerra : floorRoofConcrete;
            case MapPreset.Park:
                if (gy >= 14) return PickRoad(gx, gy, 16, new[] { 6, 17, 27 });
                bool path = (gx >= 15 && gx <= 18 && gy <= 13) ||
                            (gy >= 6 && gy <= 7 && gx >= 2 && gx <= 31) ||
                            (gy >= 12 && gy <= 13 && gx >= 1 && gx <= 32) ||
                            ((gx == 7 || gx == 26) && gy >= 6 && gy <= 12) ||
                            Vector2.Distance(new Vector2(gx, gy), new Vector2(17.0f, 6.8f)) <= 4.0f ||
                            Vector2.Distance(new Vector2(gx, gy), new Vector2(7.0f, 5.2f)) <= 2.4f;
                if (path && floorParkPath != null) return floorParkPath;
                return (gx + gy) % 2 == 0 ? floorGrass0 : floorGrass1;
            case MapPreset.Neighborhood:
                if (gy <= 6) return gy == 6 ? floorTactile : (((gx + gy) % 2 == 0 || floorSidewalkAlt == null) ? floorSidewalk : floorSidewalkAlt);
                return PickRoad(gx, gy, 10, new[] { 5, 14, 24 });
            default: // Street, GymStreet, EastStreet
                if (gy <= 5) return gy == 5 ? floorTactile : (((gx + gy) % 2 == 0 || floorSidewalkAlt == null) ? floorSidewalk : floorSidewalkAlt);
                return PickRoad(gx, gy, 9, new[] { 5, 14, 24 });
        }
    }

    private Sprite PickRoad(int gx, int gy, int centerRow, int[] crosswalkCols)
    {
        foreach (int c in crosswalkCols)
            if (gx == c) return floorCrosswalk != null ? floorCrosswalk : floorAsphalt0;
        if (gy == centerRow && gx % 2 == 0) return floorLaneDash != null ? floorLaneDash : floorAsphalt0;
        return (gx + gy) % 2 == 0 ? floorAsphalt0 : floorAsphalt1;
    }

    private void BuildGoldShop(Transform decor, Transform walls, Transform props)
    {
        CreateSprite("Mat_Entrance", decor, propDoormat, GridToLocal(0.45f, 4.5f), 0.96f, -15000, false);
        // Seamless flush 2-tile marble-wainscoting walls (5 on SE covering 0..10, 7 on SW covering 0..14!)
        for (int gy = 0; gy < 10; gy += 2)
            PlaceWall($"Wall_L_{gy}", walls, gy == 4 ? goldDoorSE : goldWallSE, -0.5f, gy + 0.5f, -24);
        for (int gx = 0; gx < 14; gx += 2)
            PlaceWall($"Wall_R_{gx}", walls, goldWallSW, gx + 0.5f, -0.5f, -24);

        // Wall-mounted authentic pixel-art decor lifted cleanly onto the upper marble wall!
        PlaceWallDecor("GoldAC", walls, propGoldAc, 4.2f, -0.45f, new Vector2(0f, 1.05f), 0.86f, 220);
        PlaceWallDecor("GoldClock", walls, propGoldClock, 7.6f, -0.45f, new Vector2(0f, 1.05f), 0.88f, 220);
        PlaceWallDecor("GoldScroll", walls, propGoldScroll, 12.6f, -0.45f, new Vector2(0f, 1.18f), 0.86f, 220);
        PlaceWallDecor("GoldCharm_1", walls, propGoldCharm, 1.8f, -0.45f, new Vector2(0f, 1.12f), 0.78f, 220);
        PlaceWallDecor("GoldCharm_2", walls, propGoldCharm, 9.6f, -0.45f, new Vector2(0f, 1.12f), 0.78f, 220);

        // Potted money trees w/ red bows framing entrance
        PlaceProp("Tree_E1", props, propPlant, 0.85f, 2.8f, 0.96f, false);
        PlaceProp("Tree_E2", props, propPlant, 0.85f, 6.4f, 0.96f, false);

        // Iconic grand L-shaped glass jewelry counter + cashier desk w/ scale!
        PlaceProp("GoldCounter_L", props, propGoldCounterL != null ? propGoldCounterL : propGoldCounter, 6.8f, 4.5f, 1.18f, false);
        PlaceProp("GoldCashier", props, propGoldCashier, 4.8f, 1.85f, 0.94f, false);
        PlaceProp("GoldSafe", props, propGoldSafe, 8.2f, 1.15f, 0.96f, false);

        // Tall gold jewelry display cabinets along NE wall
        PlaceProp("GoldCabinet_1", props, propGoldCabinet, 10.4f, 1.0f, 1.00f, false);
        PlaceProp("GoldCabinet_2", props, propGoldCabinet2 != null ? propGoldCabinet2 : propGoldCabinet, 12.1f, 1.0f, 1.00f, false);

        // God-of-Wealth altar, fire extinguisher, red stools, red velvet bench & water dispenser
        PlaceProp("GoldAltar", props, propGoldAltar, 12.4f, 5.2f, 0.98f, false);
        PlaceProp("GoldExtinguisher", props, propGoldExtinguisher, 13.0f, 6.2f, 0.90f, false);
        PlaceProp("GoldStool_1", props, propGoldStoolRed, 5.5f, 5.9f, 0.96f, false);
        PlaceProp("GoldStool_2", props, propGoldStoolRed, 8.2f, 5.9f, 0.96f, false);
        PlaceProp("GoldBench", props, propGoldBenchRed, 8.5f, 8.2f, 1.02f, false);
        PlaceProp("GoldWater", props, propWaterDispenser, 11.4f, 8.0f, 0.96f, false);
    }

    private void BuildRooftop(Transform decor, Transform walls, Transform props)
    {
        // Flush back parapet walls & railings (0.5..14.5 = zero corner overhang!) + EXIT door at gx=10.5
        for (int gy = 0; gy < 10; gy += 2)
            PlaceWall($"Wall_L_{gy}", walls, railingSE, -0.5f, gy + 0.5f, -12);
        for (int gx = 0; gx < 16; gx += 2)
            PlaceWall($"Wall_R_{gx}", walls, gx == 10 ? doorExitSW : wallLowSW, gx + 0.5f, -0.5f, -16);
        for (int gy = 0; gy < 10; gy += 2)
            PlaceWall($"Rail_E_{gy}", walls, railingSE, 15.5f, gy + 0.5f, 10);
        for (int gx = 0; gx < 16; gx += 2)
            PlaceWall($"Rail_S_{gx}", walls, railingSW, gx + 0.5f, 9.5f, 10);

        // Utilities tucked NW & NE
        PlaceProp("WaterTank", props, propWaterTank, 2.3f, 1.25f, 0.96f, false);
        PlaceProp("SolarHeater", props, propSolarHeater, 1.1f, 3.0f, 0.94f, false);
        PlaceProp("AC_1", props, propAcUnit, 6.2f, 0.9f, 0.95f, false);
        PlaceProp("AC_2", props, propAcUnit, 7.5f, 0.9f, 0.95f, false);
        PlaceProp("DryingRack", props, propDryingRack, 14.0f, 1.75f, 0.94f, false);
        if (propRoofCrates != null) PlaceProp("Crates_N", props, propRoofCrates, 12.6f, 1.45f, 0.90f, false);

        // Privacy vine trellis hedges aligned PARALLEL to every railing & back wall!
        PlaceProp("Trellis_L1", props, propTrellisHedge, 0.55f, 5.2f, 0.96f, true);
        PlaceProp("Trellis_L2", props, propTrellisHedge, 0.55f, 7.2f, 0.96f, true);
        PlaceProp("Trellis_N1", props, propTrellisHedge, 4.3f, 0.55f, 0.96f, false);
        PlaceProp("Trellis_N2", props, propTrellisHedge, 12.6f, 0.55f, 0.96f, false);
        PlaceProp("Trellis_R1", props, propTrellisHedge, 14.2f, 4.3f, 0.96f, true);
        PlaceProp("Trellis_R2", props, propTrellisHedge, 14.2f, 6.3f, 0.96f, true);
        PlaceProp("Trellis_S1", props, propTrellisHedge, 3.3f, 8.25f, 0.94f, false);
        PlaceProp("Trellis_S2", props, propTrellisHedge, 8.3f, 8.25f, 0.94f, false);

        // Cozy fairy-light pergola framing the authentic rooftop tea table (walkable underneath!)
        PlaceProp("TeaStall", props, propRoofTeaTable != null ? propRoofTeaTable : propTeaStall, 3.2f, 6.5f, 0.98f, false);
        PlacePropBias("Pergola", props, propPergola, 3.2f, 6.4f, 1.15f, 18, false);

        // Abundant lush trees, flowering bougainvillea & citrus pots
        PlaceProp("TallTree_NW", props, propTallTree, 0.85f, 1.25f, 1.00f, false);
        PlaceProp("TallTree_NM", props, propTallTree, 4.9f, 1.75f, 0.98f, false);
        PlaceProp("TallTree_N", props, propTallTree, 8.75f, 1.2f, 0.98f, false);
        PlaceProp("Boug_N", props, propBougainvillea, 7.4f, 2.25f, 0.94f, false);
        PlaceProp("Boug_Tea", props, propBougainvillea, 5.3f, 6.5f, 0.98f, false);
        PlaceProp("Boug_SW", props, propBougainvillea, 1.35f, 7.85f, 0.98f, false);
        PlaceProp("Boug_SE", props, propBougainvillea, 14.0f, 7.55f, 1.00f, false);
        PlaceProp("Citrus_NW", props, propCitrusPot, 2.5f, 3.85f, 0.96f, false);
        PlaceProp("Citrus_1", props, propCitrusPot, 5.4f, 3.2f, 0.98f, false);
        PlaceProp("Citrus_2", props, propCitrusPot, 13.7f, 3.3f, 0.98f, false);

        // Tidy vegetable planter beds flanking wide central lane straight from EXIT (gx=10.5)!
        PlaceProp("VegBox_1", props, propVegBox, 6.9f, 4.2f, 0.96f, false);
        PlaceProp("VegBox_2", props, propVegBox, 8.6f, 4.2f, 0.96f, false);
        PlaceProp("VegBox_3", props, propVegBox, 6.9f, 6.2f, 0.96f, false);
        PlaceProp("VegBox_4", props, propVegBox, 8.6f, 6.2f, 0.96f, false);
        PlaceProp("VegBox_5", props, propVegBox, 12.7f, 4.2f, 0.96f, false);
        PlaceProp("VegBox_6", props, propVegBox, 12.7f, 6.2f, 0.96f, false);

        // Extra curated herb pots, flower planters, bushes & tropical monstera
        PlaceProp("PotCluster_1", props, propPotCluster, 3.7f, 2.75f, 0.95f, false);
        PlaceProp("PotCluster_2", props, propPotCluster, 9.4f, 2.4f, 0.94f, false);
        PlaceProp("PotCluster_3", props, propPotCluster, 6.6f, 7.8f, 0.95f, false);
        PlaceProp("PotCluster_4", props, propPotCluster, 12.8f, 7.75f, 0.96f, false);
        PlaceProp("Planter_1", props, propPlanterBox, 5.5f, 8.05f, 0.92f, false);
        PlaceProp("Planter_2", props, propPlanterBox, 11.2f, 8.05f, 0.92f, false);
        PlaceProp("Bush_1", props, propBush, 6.6f, 2.8f, 0.94f, false);
        PlaceProp("Bush_2", props, propBush, 3.8f, 1.45f, 0.94f, false);
        PlaceProp("Bush_3", props, propBush, 12.0f, 8.1f, 0.96f, false);
        PlaceProp("Plant_1", props, propPlant, 1.65f, 5.15f, 0.90f, false);
        PlaceProp("Plant_2", props, propPlant, 12.6f, 2.5f, 0.90f, false);
    }

    private const float StreetFacadeScale = 2.00f;
    private const float StreetFacadeStep = 4.0f;
    private const float StreetFacadeY = -0.48f;
    private const int StreetFacadeSortBias = -75;

    private void PlaceFacadeRow(Transform walls, Sprite[] facades, float startX = 0.5f)
    {
        if (facades == null) return;
        for (int i = 0; i < facades.Length; i++)
        {
            Sprite s = facades[i] != null ? facades[i] : wallPlainSW;
            Vector2 pos = GridToLocal(startX + i * StreetFacadeStep, StreetFacadeY);
            CreateSprite($"Facade_{i}", walls, s, pos, StreetFacadeScale, -Mathf.RoundToInt(pos.y * sortScale) + StreetFacadeSortBias + i + _connectedSortOrderOffset, false);
        }
    }

    private void BuildStreet(Transform decor, Transform walls, Transform props)
    {
        // 8 monumental 2.0x facades at 4-tile spacing [0.5 .. 28.5] — Lobby at idx 3 (12.5), BikeShop at idx 4 (16.5)
        PlaceFacadeRow(walls, new[]
        {
            bldgCafeSW, bldgAptSW, bldgCafeSW,
            bldgLobbySW,
            bldgBikeShopSW != null ? bldgBikeShopSW : bldgCafeSW,
            bldgAptSW, bldgCafeSW, bldgAptSW
        }, 0.5f);

        // Shopfront band (y=1.75..2.50), keeping Lobby [11.0..14.0] & BikeShop [15.0..18.0] wide clear.
        // Scooters & cars are placed cleanly on the asphalt roadway by EnsureCityCars().
        PlaceProp("TeaStall", props, propCafeSet != null ? propCafeSet : propTeaStall, 4.2f, 2.35f, 0.62f, false);
        PlaceProp("CafeSet_1", props, propCafeSet, 5.8f, 2.35f, 0.62f, false);
        PlaceProp("MenuStand_1", props, propMenuStand, 6.9f, 2.05f, 0.56f, false);
        PlaceProp("Bench_1", props, propBench, 7.8f, 1.9f, 0.64f, false);
        PlaceProp("Vending_1", props, propVending, 8.9f, 1.75f, 0.64f, false);
        PlaceProp("GuardBooth", props, propGuardBooth, 10.2f, 1.85f, 0.68f, false);
        PlaceProp("Bench_2", props, propBench, 21.8f, 1.9f, 0.64f, false);
        PlaceProp("BobaCart", props, propBobaCart, 23.0f, 2.35f, 0.66f, false);
        PlaceProp("MenuStand_2", props, propMenuStand, 23.9f, 2.0f, 0.56f, false);
        PlaceProp("CafeSet_2", props, propCafeSet, 24.8f, 2.35f, 0.62f, false);
        PlaceProp("Vending_2", props, propVending, 26.0f, 1.75f, 0.64f, false);
        PlaceProp("BusStop", props, propBusStop, 27.2f, 2.45f, 0.62f, true);

        // Open pedestrian promenade across y=3.0..4.6; curb props sit cleanly at y=4.85..5.45
        PlaceProp("ElectricPole_1", props, propElectricPole, 0.35f, 5.2f, 0.96f, false);
        PlaceProp("Tree_1", props, propCityTree, 1.2f, 4.85f, 0.88f, false);
        PlaceProp("FlowerBed_1", props, propFlowerBed, 3.2f, 4.95f, 0.60f, false);
        PlaceProp("Trash_1", props, propTrashGreen, 4.5f, 5.0f, 0.48f, false);
        PlaceProp("Lamp_1", props, propCityLamp, 4.95f, 5.3f, 0.84f, false);
        PlaceProp("TrafficLight_1", props, propTrafficLight, 5.45f, 5.45f, 0.84f, false);
        PlaceProp("Tree_2", props, propCityTree, 8.2f, 4.9f, 0.86f, false);
        PlaceProp("FlowerBed_2", props, propFlowerBed, 9.8f, 4.95f, 0.60f, false);
        PlaceProp("Lamp_2", props, propCityLamp, 11.2f, 5.35f, 0.84f, false);
        PlaceProp("TrafficLight_2", props, propTrafficLight, 13.8f, 5.45f, 0.84f, false);
        PlaceProp("Lamp_3", props, propCityLamp, 17.6f, 5.35f, 0.84f, false);
        PlaceProp("FlowerBed_3", props, propFlowerBed, 20.2f, 4.95f, 0.60f, false);
        PlaceProp("Tree_3", props, propCityTree, 22.0f, 4.9f, 0.88f, false);
        PlaceProp("Trash_2", props, propTrashGreen, 23.4f, 5.0f, 0.48f, false);
        PlaceProp("TrafficLight_3", props, propTrafficLight, 24.4f, 5.45f, 0.84f, false);
        PlaceProp("Lamp_4", props, propCityLamp, 25.4f, 5.35f, 0.84f, false);
        PlaceProp("FlowerBed_4", props, propFlowerBed, 27.0f, 4.95f, 0.60f, false);
        PlaceProp("Tree_4", props, propCityTree, 28.2f, 4.9f, 0.88f, false);
        PlaceProp("ElectricPole_2", props, propElectricPole, 29.1f, 5.2f, 0.96f, false);
    }

    private void BuildNeighborhood(Transform decor, Transform walls, Transform props)
    {
        // 9 monumental 2.0x facades at 4-tile spacing [-1.5 .. 30.5] — Gold Shop at idx 2 (6.5), Grocery Store at idx 5 (18.5)
        bool hasNewFacades = bldgGoldSW != null && bldgStoreSW != null;
        PlaceFacadeRow(walls, new[]
        {
            bldgAptSW, bldgCafeSW, bldgGoldSW, bldgAptSW, bldgCafeSW,
            bldgStoreSW, bldgCafeSW, bldgAptSW, bldgCafeSW
        }, -1.5f);
        if (!hasNewFacades)
        {
            PlaceWall("GoldAwning", walls, awningGoldSW, 6.5f, 0.25f, 650);
            if (awningBlueSE != null)
            {
                Vector2 gp = GridToLocal(18.5f, 0.25f) + new Vector2(0f, 0.72f);
                CreateSprite("GroceryAwning", walls, awningBlueSE, gp, 1f, 650, false);
            }
        }

        // Sagiri patrol lane occupies y=4.1..5.2, x=3.8..24.8 -> keep that band 100% clear!
        // Scooters & cars are placed cleanly on the asphalt roadway by EnsureCityCars().
        PlaceProp("Tree_L", props, propCityTree, 1.0f, 2.95f, 0.86f, false);
        PlaceProp("BobaCart", props, propBobaCart, 3.6f, 2.35f, 0.66f, false);
        PlaceProp("MenuStand_1", props, propMenuStand, 4.6f, 2.05f, 0.56f, false);
        PlaceProp("CafeSet_1", props, propCafeSet, 9.2f, 2.35f, 0.62f, false);
        PlaceProp("Bench_1", props, propBench, 11.2f, 1.95f, 0.64f, false);
        PlaceProp("Tree_M1", props, propCityTree, 12.6f, 2.65f, 0.84f, false);
        PlaceProp("CafeSet_2", props, propCafeSet, 14.2f, 2.35f, 0.62f, false);
        PlaceProp("Trash_1", props, propTrashGreen, 15.6f, 1.95f, 0.48f, false);
        PlaceProp("Vending_1", props, propVending, 16.6f, 1.75f, 0.64f, false);
        PlaceProp("GrocerySnackRack", props, propRedSnackRack, 20.3f, 1.8f, 0.66f, false);
        PlaceProp("CafeSet_3", props, propCafeSet, 22.2f, 2.35f, 0.62f, false);
        PlaceProp("MenuStand_2", props, propMenuStand, 23.3f, 2.05f, 0.56f, false);
        PlaceProp("Tree_M2", props, propCityTree, 25.0f, 2.65f, 0.84f, false);
        PlaceProp("Tree_R", props, propCityTree, 28.4f, 2.95f, 0.86f, false);

        // Curbside strip (y=5.95..6.45) completely south of Sagiri & Hibari
        PlaceProp("ElectricPole_1", props, propElectricPole, 0.35f, 6.2f, 0.96f, false);
        PlaceProp("FlowerBed_1", props, propFlowerBed, 1.6f, 5.95f, 0.60f, false);
        PlaceProp("TrafficLight_1", props, propTrafficLight, 5.0f, 6.45f, 0.84f, false);
        PlaceProp("Lamp_1", props, propCityLamp, 6.0f, 6.35f, 0.84f, false);
        PlaceProp("FlowerBed_2", props, propFlowerBed, 8.8f, 5.95f, 0.60f, false);
        PlaceProp("Tree_C1", props, propCityTree, 11.2f, 6.0f, 0.86f, false);
        PlaceProp("Lamp_2", props, propCityLamp, 13.2f, 6.35f, 0.84f, false);
        PlaceProp("TrafficLight_2", props, propTrafficLight, 14.4f, 6.45f, 0.84f, false);
        PlaceProp("FlowerBed_3", props, propFlowerBed, 16.6f, 5.95f, 0.60f, false);
        PlaceProp("Tree_C2", props, propCityTree, 20.8f, 6.0f, 0.86f, false);
        PlaceProp("Lamp_3", props, propCityLamp, 22.6f, 6.35f, 0.84f, false);
        PlaceProp("TrafficLight_3", props, propTrafficLight, 24.4f, 6.45f, 0.84f, false);
        PlaceProp("BusStop", props, propBusStop, 26.2f, 5.95f, 0.62f, true);
        PlaceProp("FlowerBed_4", props, propFlowerBed, 28.1f, 5.95f, 0.60f, false);
        PlaceProp("ElectricPole_2", props, propElectricPole, 29.1f, 6.2f, 0.96f, false);
    }

    private void BuildGymStreet(Transform decor, Transform walls, Transform props)
    {
        // 8 monumental 2.0x facades at 4-tile spacing [0.5 .. 28.5] — Gym at idx 3 (12.5), Hospital at idx 4 (16.5)
        PlaceFacadeRow(walls, new[]
        {
            bldgAptSW, bldgCafeSW, bldgAptSW,
            bldgGymSW,
            bldgHospitalSW != null ? bldgHospitalSW : bldgAptSW,
            bldgCafeSW, bldgAptSW, bldgCafeSW
        }, 0.5f);

        // Scooters & cars are placed cleanly on the asphalt roadway by EnsureCityCars().
        PlaceProp("TeaStall", props, propTeaStall, 4.8f, 2.45f, 0.64f, false);
        PlaceProp("CafeSet_1", props, propCafeSet, 6.6f, 2.35f, 0.62f, false);
        PlaceProp("MenuStand_1", props, propMenuStand, 7.6f, 2.05f, 0.56f, false);
        PlaceProp("Bench_1", props, propBench, 8.8f, 1.9f, 0.64f, false);
        PlaceProp("Vending_1", props, propVending, 10.2f, 1.75f, 0.64f, false);
        PlaceProp("Bench_2", props, propBench, 19.6f, 1.9f, 0.64f, false);
        PlaceProp("BobaCart", props, propBobaCart, 21.0f, 2.35f, 0.66f, false);
        PlaceProp("CafeSet_2", props, propCafeSet, 22.6f, 2.35f, 0.62f, false);
        PlaceProp("MenuStand_2", props, propMenuStand, 23.7f, 2.05f, 0.56f, false);
        PlaceProp("BusStop", props, propBusStop, 25.5f, 2.45f, 0.62f, true);

        // Open promenade y=3.0..4.6; curb props sit at y=4.9..5.45
        PlaceProp("ElectricPole_1", props, propElectricPole, 0.35f, 5.2f, 0.96f, false);
        PlaceProp("Tree_L", props, propCityTree, 1.2f, 4.9f, 0.88f, false);
        PlaceProp("FlowerBed_1", props, propFlowerBed, 3.0f, 4.95f, 0.60f, false);
        PlaceProp("TrafficLight_1", props, propTrafficLight, 5.0f, 5.45f, 0.84f, false);
        PlaceProp("Lamp_1", props, propCityLamp, 6.2f, 5.35f, 0.84f, false);
        PlaceProp("Tree_M1", props, propCityTree, 8.6f, 4.9f, 0.86f, false);
        PlaceProp("Trash_1", props, propTrashGreen, 10.4f, 5.0f, 0.48f, false);
        PlaceProp("Lamp_2", props, propCityLamp, 11.2f, 5.35f, 0.84f, false);
        PlaceProp("TrafficLight_2", props, propTrafficLight, 13.8f, 5.45f, 0.84f, false);
        PlaceProp("Lamp_3", props, propCityLamp, 17.6f, 5.35f, 0.84f, false);
        PlaceProp("FlowerBed_2", props, propFlowerBed, 19.6f, 4.95f, 0.60f, false);
        PlaceProp("Tree_M2", props, propCityTree, 21.8f, 4.9f, 0.86f, false);
        PlaceProp("Trash_2", props, propTrashGreen, 23.2f, 5.0f, 0.48f, false);
        PlaceProp("TrafficLight_3", props, propTrafficLight, 24.4f, 5.45f, 0.84f, false);
        PlaceProp("Lamp_4", props, propCityLamp, 25.6f, 5.35f, 0.84f, false);
        PlaceProp("FlowerBed_3", props, propFlowerBed, 27.2f, 4.95f, 0.60f, false);
        PlaceProp("Tree_R", props, propCityTree, 28.4f, 4.9f, 0.88f, false);
        PlaceProp("ElectricPole_2", props, propElectricPole, 29.1f, 5.2f, 0.96f, false);
    }

    private void BuildPark(Transform decor, Transform walls, Transform props)
    {
        Sprite pBench = propParkBench != null ? propParkBench : propBench;

        // Grand Central Water Fountain Plaza (17.0, 6.8)
        PlaceProp("ParkFountain", props, propFountain, 17.0f, 6.8f, 0.90f, false);
        // West Vietnamese Octagonal Gazebo Garden & East Serene Lotus Pond
        if (propGazebo != null) PlaceProp("ParkGazebo", props, propGazebo, 7.0f, 4.6f, 0.84f, false);
        if (propLotusPond != null) PlaceProp("ParkLotusPond", props, propLotusPond, 26.8f, 4.8f, 0.86f, false);
        // North-East Outdoor Fitness Lawn (2 stations!)
        if (propFitness != null)
        {
            PlaceProp("ParkFitness_1", props, propFitness, 22.2f, 2.2f, 0.68f, false);
            PlaceProp("ParkFitness_2", props, propFitness, 24.8f, 2.2f, 0.68f, false);
        }

        // Benches framing fountain plaza, gazebo, lotus pond, and south promenade
        PlaceProp("Bench_W", props, pBench, 12.4f, 6.8f, 0.64f, false);
        PlaceProp("Bench_E", props, pBench, 21.4f, 6.8f, 0.64f, true);
        PlaceProp("Bench_N1", props, pBench, 14.2f, 3.8f, 0.62f, false);
        PlaceProp("Bench_N2", props, pBench, 19.8f, 3.8f, 0.62f, true);
        PlaceProp("Bench_G1", props, pBench, 4.4f, 8.8f, 0.62f, false);
        PlaceProp("Bench_G2", props, pBench, 9.8f, 8.8f, 0.62f, true);
        PlaceProp("Bench_P1", props, pBench, 24.2f, 8.8f, 0.62f, false);
        PlaceProp("Bench_P2", props, pBench, 29.2f, 8.8f, 0.62f, true);
        PlaceProp("Bench_S1", props, pBench, 11.8f, 11.2f, 0.64f, false);
        PlaceProp("Bench_S2", props, pBench, 21.6f, 11.2f, 0.64f, false);

        // Lush perimeter trees, tall canopy trees, bougainvillea & hedges
        Vector2[] trees =
        {
            new Vector2(1.5f, 1.5f), new Vector2(6.5f, 1.2f), new Vector2(11.8f, 1.3f),
            new Vector2(20.2f, 1.3f), new Vector2(28.2f, 1.3f), new Vector2(32.0f, 1.8f),
            new Vector2(1.5f, 5.6f), new Vector2(32.2f, 5.8f),
            new Vector2(1.8f, 9.8f), new Vector2(32.2f, 9.8f),
            new Vector2(4.8f, 11.2f), new Vector2(30.2f, 11.2f)
        };
        for (int i = 0; i < trees.Length; i++)
            PlaceProp($"ParkTree_{i + 1}", props, propCityTree, trees[i].x, trees[i].y, 0.80f, false);
        PlaceProp("TallTree_N", props, propTallTree, 17.0f, 1.1f, 0.82f, false);
        PlaceProp("TallTree_W", props, propTallTree, 3.2f, 2.8f, 0.80f, false);
        PlaceProp("TallTree_E", props, propTallTree, 30.5f, 4.4f, 0.80f, false);
        PlaceProp("Boug_W", props, propBougainvillea, 2.6f, 7.6f, 0.70f, false);
        PlaceProp("Boug_E", props, propBougainvillea, 31.0f, 7.8f, 0.70f, false);

        if (propParkHedge != null)
        {
            PlaceProp("Hedge_N1", props, propParkHedge, 14.4f, 1.6f, 0.68f, false);
            PlaceProp("Hedge_N2", props, propParkHedge, 19.4f, 1.6f, 0.68f, false);
            PlaceProp("Hedge_W", props, propParkHedge, 9.6f, 2.2f, 0.68f, false);
            PlaceProp("Hedge_E", props, propParkHedge, 22.6f, 4.0f, 0.68f, false);
        }

        PlaceProp("FlowerBed_1", props, propFlowerBed, 13.8f, 5.0f, 0.58f, false);
        PlaceProp("FlowerBed_2", props, propFlowerBed, 20.2f, 5.0f, 0.58f, false);
        PlaceProp("FlowerBed_3", props, propFlowerBed, 13.8f, 9.2f, 0.58f, false);
        PlaceProp("FlowerBed_4", props, propFlowerBed, 20.2f, 9.2f, 0.58f, false);
        PlaceProp("FlowerBed_5", props, propFlowerBed, 6.6f, 9.8f, 0.58f, false);
        PlaceProp("FlowerBed_6", props, propFlowerBed, 26.8f, 9.4f, 0.58f, false);
        PlaceProp("PotCluster_1", props, propPotCluster, 14.5f, 10.8f, 0.68f, false);
        PlaceProp("PotCluster_2", props, propPotCluster, 19.5f, 10.8f, 0.68f, false);

        Vector2[] bushes =
        {
            new Vector2(4.2f, 1.8f), new Vector2(11.0f, 4.0f),
            new Vector2(23.0f, 5.4f), new Vector2(3.6f, 10.2f), new Vector2(29.8f, 6.2f)
        };
        for (int i = 0; i < bushes.Length; i++)
            PlaceProp($"Bush_{i + 1}", props, propBush, bushes[i].x, bushes[i].y, 0.68f, false);

        // Refreshments & Cafe Terrace (SE lawn beside south promenade)
        PlaceProp("Vending_1", props, propVending, 30.8f, 2.8f, 0.64f, false);
        PlaceProp("MenuStand_1", props, propMenuStand, 25.0f, 10.6f, 0.56f, false);
        PlaceProp("BobaCart", props, propBobaCart, 26.4f, 10.6f, 0.64f, false);
        PlaceProp("CafeSet_1", props, propCafeSet, 28.4f, 10.4f, 0.62f, false);
        PlaceProp("CafeSet_2", props, propCafeSet, 30.4f, 10.4f, 0.62f, false);

        // Lamps & Road Edge (promenade y=11.8..12.8 stays 100% open!)
        PlaceProp("Lamp_1", props, propCityLamp, 13.8f, 10.0f, 0.78f, false);
        PlaceProp("Lamp_2", props, propCityLamp, 20.2f, 10.0f, 0.78f, false);
        PlaceProp("Lamp_3", props, propCityLamp, 8.6f, 13.2f, 0.78f, false);
        PlaceProp("Lamp_4", props, propCityLamp, 14.6f, 13.2f, 0.78f, false);
        PlaceProp("Lamp_5", props, propCityLamp, 19.4f, 13.2f, 0.78f, false);
        PlaceProp("Lamp_6", props, propCityLamp, 25.2f, 13.2f, 0.78f, false);
        PlaceProp("Lamp_7", props, propCityLamp, 10.2f, 4.6f, 0.78f, false);
        PlaceProp("Lamp_8", props, propCityLamp, 23.8f, 4.6f, 0.78f, false);
        PlaceProp("BusStop", props, propBusStop, 3.2f, 12.2f, 0.60f, true);
        PlaceProp("Trash_1", props, propTrashGreen, 15.4f, 13.1f, 0.48f, false);
        PlaceProp("Trash_2", props, propTrashGreen, 23.4f, 13.1f, 0.48f, false);
        PlaceProp("TrafficLight_1", props, propTrafficLight, 6.0f, 13.5f, 0.78f, false);
        PlaceProp("TrafficLight_2", props, propTrafficLight, 17.0f, 13.5f, 0.78f, false);
        PlaceProp("TrafficLight_3", props, propTrafficLight, 27.0f, 13.5f, 0.78f, false);
        PlaceProp("ElectricPole_1", props, propElectricPole, 0.4f, 13.2f, 0.90f, false);
        PlaceProp("ElectricPole_2", props, propElectricPole, 33.0f, 13.2f, 0.90f, false);
    }

    private void BuildEastStreet(Transform decor, Transform walls, Transform props)
    {
        // 8 monumental 2.0x facades at 4-tile spacing [0.5 .. 28.5] — Company Office at idx 3 (12.5), Nightclub at idx 4 (16.5)
        PlaceFacadeRow(walls, new[]
        {
            bldgCafeSW, bldgOfficeSW, bldgAptSW,
            bldgOfficeSW,
            bldgNightclubSW != null ? bldgNightclubSW : bldgOfficeSW,
            bldgOfficeSW, bldgCafeSW, bldgOfficeSW
        }, 0.5f);

        // Scooters & cars are placed cleanly on the asphalt roadway by EnsureCityCars().
        PlaceProp("BusStop", props, propBusStop, 3.2f, 2.45f, 0.62f, true);
        PlaceProp("CafeSet_1", props, propCafeSet, 8.8f, 2.35f, 0.62f, false);
        PlaceProp("Vending_1", props, propVending, 10.2f, 1.75f, 0.64f, false);
        PlaceProp("MenuStand_1", props, propMenuStand, 19.2f, 2.05f, 0.56f, false);
        PlaceProp("Bench_1", props, propBench, 20.4f, 1.9f, 0.64f, false);
        PlaceProp("Vending_2", props, propVending, 21.8f, 1.75f, 0.64f, false);
        PlaceProp("Bench_2", props, propBench, 23.0f, 1.9f, 0.64f, false);
        PlaceProp("MenuStand_2", props, propMenuStand, 24.0f, 2.05f, 0.56f, false);
        PlaceProp("CafeSet_2", props, propCafeSet, 25.0f, 2.35f, 0.62f, false);

        PlaceProp("ElectricPole_1", props, propElectricPole, 0.35f, 5.2f, 0.96f, false);
        PlaceProp("Tree_L", props, propCityTree, 1.2f, 4.9f, 0.88f, false);
        PlaceProp("FlowerBed_1", props, propFlowerBed, 3.8f, 4.95f, 0.60f, false);
        PlaceProp("TrafficLight_1", props, propTrafficLight, 5.0f, 5.45f, 0.84f, false);
        PlaceProp("Lamp_1", props, propCityLamp, 6.6f, 5.35f, 0.84f, false);
        PlaceProp("FlowerBed_2", props, propFlowerBed, 9.4f, 4.95f, 0.60f, false);
        PlaceProp("Tree_M1", props, propCityTree, 10.8f, 4.9f, 0.86f, false);
        PlaceProp("Lamp_2", props, propCityLamp, 11.8f, 5.35f, 0.84f, false);
        PlaceProp("TrafficLight_2", props, propTrafficLight, 14.4f, 5.45f, 0.84f, false);
        PlaceProp("FlowerBed_3", props, propFlowerBed, 16.2f, 4.95f, 0.60f, false);
        PlaceProp("Lamp_3", props, propCityLamp, 17.4f, 5.35f, 0.84f, false);
        PlaceProp("Tree_M2", props, propCityTree, 21.2f, 4.9f, 0.86f, false);
        PlaceProp("Trash_1", props, propTrashGreen, 22.8f, 5.0f, 0.48f, false);
        PlaceProp("TrafficLight_3", props, propTrafficLight, 24.4f, 5.45f, 0.84f, false);
        PlaceProp("Lamp_4", props, propCityLamp, 25.6f, 5.35f, 0.84f, false);
        PlaceProp("FlowerBed_4", props, propFlowerBed, 27.0f, 4.95f, 0.60f, false);
        PlaceProp("Tree_R", props, propCityTree, 28.3f, 4.9f, 0.88f, false);
        PlaceProp("ElectricPole_2", props, propElectricPole, 29.1f, 5.2f, 0.96f, false);
    }

    public void RefreshCollisionFromScene(bool syncVisuals = true)
    {
        _obstacles.Clear();
        Transform propsRoot = transform.Find(GeneratedContainerName + "/Props");
        bool synced = TileMapLiveSync25D.CollectLiveProps(
            propsRoot, LocalToGrid, ResolvePropSpec, _obstacles, sortScale, syncVisuals, _connectedSortOrderOffset);
        if (!synced)
        {
            AddFallbackObstacles();
        }
        if (preset == MapPreset.Park)
        {
            AddParkPerimeterWallObstacles();
        }
        _collisionBuilt = true;
    }

    public Material ResolveSharedSpriteMaterial()
    {
        if (spriteMaterial != null) return spriteMaterial;
        SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>(true);
        return sr != null ? sr.sharedMaterial : null;
    }

    public Sprite PickConnectedConnectorFloor(int globalGx, int globalGy)
    {
        if (globalGy <= 5)
        {
            if (globalGy == 5) return floorTactile != null ? floorTactile : floorSidewalk;
            return ((globalGx + globalGy) % 2 == 0 || floorSidewalkAlt == null) ? floorSidewalk : floorSidewalkAlt;
        }
        if (globalGy == 9 && (globalGx % 2 == 0))
            return floorLaneDash != null ? floorLaneDash : floorAsphalt0;
        return (globalGx + globalGy) % 2 == 0 ? floorAsphalt0 : floorAsphalt1;
    }

    // Shared sprites exposed for ModernCityWorld25D inter-district alleyways
    public Sprite FloorAlleyConcrete => floorRoofConcrete != null ? floorRoofConcrete : floorSidewalk;
    public Sprite FloorParkPathSprite => floorParkPath != null ? floorParkPath : floorSidewalk;
    public Sprite FloorSidewalkSprite => floorSidewalk;
    public Sprite FloorGrassSprite(int gx, int gy) => (gx + gy) % 2 == 0 ? floorGrass0 : (floorGrass1 != null ? floorGrass1 : floorGrass0);
    public Sprite AlleyWallLowSE => wallLowSE != null ? wallLowSE : wallPlainSE;
    public Sprite AlleyWallLowSW => wallLowSW != null ? wallLowSW : wallPlainSW;
    public Sprite AlleyRailingSE => railingSE != null ? railingSE : wallLowSE;
    public Sprite AlleyPropLamp => propCityLamp;
    public Sprite AlleyPropElectricPole => propElectricPole;
    public Sprite AlleyPropTrash => propTrashGreen;
    public Sprite AlleyPropScooter => propScooter;
    public Sprite AlleyPropVending => propVending;
    public Sprite AlleyPropCafeSet => propCafeSet;
    public Sprite AlleyPropTeaTable => propRoofTeaTable != null ? propRoofTeaTable : propTeaStall;
    public Sprite AlleyPropBench => propParkBench != null ? propParkBench : propBench;
    public Sprite AlleyPropBougainvillea => propBougainvillea;
    public Sprite AlleyPropCitrusPot => propCitrusPot;
    public Sprite AlleyPropPotCluster => propPotCluster;
    public Sprite AlleyPropFlowerBed => propFlowerBed;
    public Sprite AlleyPropTrellisHedge => propTrellisHedge;
    public Sprite AlleyPropAcUnit => propAcUnit;
    public Sprite AlleyPropCrates => propRoofCrates != null ? propRoofCrates : propBoxes;
    public Sprite AlleyPropTallTree => propTallTree != null ? propTallTree : propCityTree;
    public Sprite AlleyPropBush => propBush;

    public void PrepareConnectedMetadata(int originGx, int originGy, int sortOrderOffset)
    {
        _isConnectedCity = true;
        _connectedOriginGx = originGx;
        _connectedOriginGy = originGy;
        _connectedSortOrderOffset = sortOrderOffset;
    }

    /// <summary>
    /// Idempotently prepares this outdoor city map for seamless multi-district connection:
    /// removes overhanging seam facades/trees, aligns Park's south promenade and 8-row avenue,
    /// and updates all baked/runtime SpriteRenderers to unified global sorting orders.
    /// </summary>
    public void UpgradeForConnectedCity(int originGx, int originGy, int sortOrderOffset)
    {
        PrepareConnectedMetadata(originGx, originGy, sortOrderOffset);

        Transform gen = transform.Find(GeneratedContainerName);
        if (gen == null) return;

        Transform terrain = gen.Find("Terrain");
        Transform decor = gen.Find("FloorDecor");
        Transform walls = gen.Find("Walls");
        Transform props = gen.Find("Props");

        // 1. Ensure grand 2.0x facades are freshly rebuilt at StreetFacadeY = -0.48f, and hide Neighborhood's overhanging Facade_8.
        EnsureGrandStreetFacades();
        if (preset == MapPreset.Neighborhood && walls != null)
        {
            Transform f8 = walls.Find("Facade_8");
            if (f8 != null) f8.gameObject.SetActive(false);
        }

        // 2. Open unobstructed pedestrian promenades & alley mouths across internal district seams.
        if (props != null)
        {
            switch (preset)
            {
                case MapPreset.Neighborhood:
                    DisableChildIfPresent(props, "Tree_R");
                    DisableChildIfPresent(props, "Tree_Ex7");
                    DisableChildIfPresent(props, "ElectricPole_2");
                    DisableChildIfPresent(props, "FlowerBed_4");
                    DisableChildIfPresent(props, "Citrus_Ex2");
                    break;
                case MapPreset.Street:
                    DisableChildIfPresent(props, "ElectricPole_1");
                    DisableChildIfPresent(props, "Tree_Ex5");
                    DisableChildIfPresent(props, "TallTree_Ex1");
                    DisableChildIfPresent(props, "ElectricPole_2");
                    DisableChildIfPresent(props, "Tree_Ex4");
                    DisableChildIfPresent(props, "Boug_Ex1");
                    break;
                case MapPreset.GymStreet:
                    DisableChildIfPresent(props, "ElectricPole_1");
                    DisableChildIfPresent(props, "Tree_Ex5");
                    DisableChildIfPresent(props, "TallTree_Ex1");
                    DisableChildIfPresent(props, "ElectricPole_2");
                    DisableChildIfPresent(props, "Tree_Ex8");
                    DisableChildIfPresent(props, "TallTree_Ex3");
                    break;
                case MapPreset.EastStreet:
                    DisableChildIfPresent(props, "ElectricPole_1");
                    DisableChildIfPresent(props, "Tree_Ex6");
                    DisableChildIfPresent(props, "TallTree_Ex1");
                    break;
            }
        }

        // 3. Add a continuous 1-row foundation sidewalk strip behind every building row (gy=-1) so ZERO black gaps ever peek underneath any building!
        if (terrain != null && (preset == MapPreset.Street || preset == MapPreset.Neighborhood ||
                                preset == MapPreset.GymStreet || preset == MapPreset.EastStreet))
        {
            Material mat = ResolveSharedSpriteMaterial();
            int endX = preset == MapPreset.Neighborhood ? mapWidth - 1 : mapWidth;
            for (int gx = 0; gx < endX; gx++)
            {
                string tileName = $"T_{gx}_-1";
                if (terrain.Find(tileName) != null) continue;
                Sprite s = ((gx - 1) % 2 == 0 || floorSidewalkAlt == null) ? floorSidewalk : floorSidewalkAlt;
                if (s == null) continue;
                Vector2 pos = GridToLocal(gx, -1f);
                GameObject go = new GameObject(tileName);
                go.transform.SetParent(terrain, false);
                go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = s;
                if (mat != null) sr.sharedMaterial = mat;
                sr.sortingOrder = -20000 + (gx + originGx - 1 + originGy) * 2;
            }

            // Re-skin Neighborhood's rightmost column (gx=29 -> Global GX=-5) to match Alley 1's concrete & paved mouth!
            if (preset == MapPreset.Neighborhood)
            {
                SetTileSprite(terrain, "T_29_0", FloorAlleyConcrete);
                SetTileSprite(terrain, "T_29_1", FloorAlleyConcrete);
                for (int gy = 2; gy <= 5; gy++)
                    SetTileSprite(terrain, $"T_29_{gy}", FloorParkPathSprite);
            }
        }

        // 4. Align Park's south promenade & 8-row asphalt highway with GymStreet and EastStreet.
        if (preset == MapPreset.Park)
        {
            UpgradeParkRoadForConnectedCity(terrain, props);
        }

        // 5. Recompute absolute unified sorting orders for Terrain, FloorDecor, Walls, and Props.
        if (terrain != null)
        {
            for (int i = 0; i < terrain.childCount; i++)
            {
                Transform ch = terrain.GetChild(i);
                if (ch == null || !ch.TryGetComponent(out SpriteRenderer sr)) continue;
                if (TryParseTileIndices(ch.name, out int gx, out int gy))
                {
                    sr.sortingOrder = -20000 + (gx + originGx + gy + originGy) * 2;
                }
            }
        }

        if (decor != null)
        {
            for (int i = 0; i < decor.childCount; i++)
            {
                Transform ch = decor.GetChild(i);
                if (ch != null && ch.TryGetComponent(out SpriteRenderer sr))
                {
                    sr.sortingOrder = -15000 + sortOrderOffset;
                }
            }
        }

        if (walls != null)
        {
            for (int i = 0; i < walls.childCount; i++)
            {
                Transform ch = walls.GetChild(i);
                if (ch == null || !ch.TryGetComponent(out SpriteRenderer sr)) continue;
                Vector3 lp = ch.localPosition;
                if (ch.name.StartsWith("Facade_") && int.TryParse(ch.name.Substring(7), out int idx))
                {
                    sr.sortingOrder = -Mathf.RoundToInt(lp.y * sortScale) + StreetFacadeSortBias + idx + sortOrderOffset;
                }
                else if (ch.name.StartsWith("ParkRail_"))
                {
                    sr.sortingOrder = -Mathf.RoundToInt(lp.y * sortScale) + 10 + sortOrderOffset;
                }
                else
                {
                    sr.sortingOrder = -Mathf.RoundToInt(lp.y * sortScale) - 24 + sortOrderOffset;
                }
            }
        }

        // Refresh prop colliders (dropping hidden seam trees) and sync prop sorting orders globally.
        RefreshCollisionFromScene(true);
    }

    /// <summary>
    /// Expands ParkRoot northward by 14 rows (local gy = -14..-1 -> 34x34 total, more than
    /// doubling the green garden behind the fountain/gazebo/lotus pond) while preserving
    /// every existing baked coordinate, NPC, patrol route, vehicle, and south road seam.
    /// Idempotent across both SampleScene.unity Awake() and fresh BuildMap().
    /// </summary>
    private void EnsureParkBackExtension()
    {
        if (preset != MapPreset.Park) return;

        Transform gen = transform.Find(GeneratedContainerName);
        if (gen == null) return;
        Transform terrain = gen.Find("Terrain");
        Transform props = gen.Find("Props");
        if (terrain == null || props == null) return;
        if (terrain.Find("T_0_-1") != null) return;

        Material mat = ResolveSharedSpriteMaterial();

        // 1. Open 3 wide natural walkways through the old north border (gx=6..8, 15..18, 25..28).
        DisableChildIfPresent(props, "TallTree_N");
        DisableChildIfPresent(props, "ParkTree_2");
        DisableChildIfPresent(props, "ParkTree_Ex2");
        DisableChildIfPresent(props, "ParkTree_Ex5");
        DisableChildIfPresent(props, "ParkTree_5");

        // 2. Lay 34x14 new grass & paved promenade tiles northward (gy = -14..-1).
        for (int sum = -ParkBackExtensionRows; sum <= (mapWidth - 1) - 1; sum++)
        {
            for (int gy = -ParkBackExtensionRows; gy <= -1; gy++)
            {
                int gx = sum - gy;
                if (gx < 0 || gx >= mapWidth) continue;
                string tileName = $"T_{gx}_{gy}";
                if (terrain.Find(tileName) != null) continue;
                Sprite s = PickParkBackFloor(gx, gy);
                if (s == null) continue;

                Vector2 pos = GridToLocal(gx, gy);
                GameObject go = new GameObject(tileName);
                go.transform.SetParent(terrain, false);
                go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = s;
                if (mat != null) sr.sharedMaterial = mat;
                sr.sortingOrder = -20000 + (gx + _connectedOriginGx + gy + _connectedOriginGy) * 2;
            }
        }

        void AddBackProp(string name, Sprite sprite, float gx, float gy, float sc, bool flipX = false)
        {
            if (sprite == null || props.Find(name) != null) return;
            PlaceProp(name, props, sprite, gx, gy, sc, flipX);
        }

        Sprite pBench = propParkBench != null ? propParkBench : propBench;

        // 3. Scenic North Garden Centerpieces: Royal Back Gazebo, West Lotus Pond, East Fountain
        AddBackProp("ParkGazebo_Back", propGazebo, 17.0f, -7.8f, 0.86f, false);
        AddBackProp("ParkLotusPond_Back", propLotusPond, 7.2f, -7.4f, 0.86f, false);
        AddBackProp("ParkFountain_Back", propFountain, 26.8f, -7.4f, 0.88f, false);

        // East outdoor fitness lawn (south of the east-west loop path)
        AddBackProp("ParkFitness_Back1", propFitness, 21.6f, -3.2f, 0.68f, false);
        AddBackProp("ParkFitness_Back2", propFitness, 23.8f, -3.2f, 0.68f, false);

        // West cozy tea & cafe terrace (north of the lotus pond)
        AddBackProp("Vending_Back", propVending, 11.2f, -11.4f, 0.64f, false);
        AddBackProp("MenuStand_Back", propMenuStand, 4.0f, -10.8f, 0.56f, false);
        AddBackProp("BobaCart_Back", propBobaCart, 5.4f, -10.8f, 0.64f, false);
        AddBackProp("CafeSet_Back1", propCafeSet, 7.6f, -10.8f, 0.62f, false);
        AddBackProp("CafeSet_Back2", propCafeSet, 9.5f, -10.8f, 0.62f, false);

        // Benches framing the north gazebo plaza, west pond, east fountain & walkways
        AddBackProp("Bench_Back1", pBench, 13.0f, -7.8f, 0.62f, false);
        AddBackProp("Bench_Back2", pBench, 21.0f, -7.8f, 0.62f, true);
        AddBackProp("Bench_Back3", pBench, 13.4f, -4.6f, 0.62f, false);
        AddBackProp("Bench_Back4", pBench, 20.6f, -4.6f, 0.62f, true);
        AddBackProp("Bench_Back5", pBench, 4.4f, -4.6f, 0.62f, false);
        AddBackProp("Bench_Back6", pBench, 9.8f, -4.6f, 0.62f, true);
        AddBackProp("Bench_Back7", pBench, 29.4f, -4.6f, 0.62f, true);
        AddBackProp("Bench_Back8", pBench, 25.2f, -10.8f, 0.62f, false);
        AddBackProp("Bench_Back9", pBench, 28.4f, -10.8f, 0.62f, true);

        // Blooming flower beds & decorative pot clusters
        AddBackProp("FlowerBed_Back1", propFlowerBed, 13.4f, -9.8f, 0.58f, false);
        AddBackProp("FlowerBed_Back2", propFlowerBed, 20.6f, -9.8f, 0.58f, false);
        AddBackProp("FlowerBed_Back3", propFlowerBed, 11.4f, -1.6f, 0.58f, false);
        AddBackProp("FlowerBed_Back4", propFlowerBed, 22.6f, -1.6f, 0.58f, false);
        AddBackProp("FlowerBed_Back5", propFlowerBed, 4.4f, -8.8f, 0.58f, false);
        AddBackProp("FlowerBed_Back6", propFlowerBed, 10.2f, -8.8f, 0.58f, false);
        AddBackProp("FlowerBed_Back7", propFlowerBed, 23.6f, -8.8f, 0.58f, false);
        AddBackProp("FlowerBed_Back8", propFlowerBed, 29.8f, -8.8f, 0.58f, false);
        AddBackProp("PotCluster_Back1", propPotCluster, 14.4f, -1.8f, 0.68f, false);
        AddBackProp("PotCluster_Back2", propPotCluster, 19.6f, -1.8f, 0.68f, false);

        // Perimeter hedges enclosing the expanded north, west & east lawn edges
        if (propParkHedge != null)
        {
            AddBackProp("Hedge_Back1", propParkHedge, 14.2f, -12.1f, 0.68f, false);
            AddBackProp("Hedge_Back2", propParkHedge, 19.8f, -12.1f, 0.68f, false);
            AddBackProp("Hedge_Back3", propParkHedge, 3.4f, -12.1f, 0.68f, false);
            AddBackProp("Hedge_Back4", propParkHedge, 30.2f, -12.1f, 0.68f, false);
            AddBackProp("Hedge_Back5", propParkHedge, 1.0f, -2.4f, 0.68f, false);
            AddBackProp("Hedge_Back6", propParkHedge, 1.0f, -6.2f, 0.68f, false);
            AddBackProp("Hedge_Back7", propParkHedge, 1.0f, -10.0f, 0.68f, false);
            AddBackProp("Hedge_Back8", propParkHedge, 32.6f, -2.4f, 0.68f, false);
            AddBackProp("Hedge_Back9", propParkHedge, 32.6f, -6.2f, 0.68f, false);
            AddBackProp("Hedge_Back10", propParkHedge, 32.6f, -10.0f, 0.68f, false);
        }

        // Lush far-north canopy border & flowering bougainvillea accents
        AddBackProp("ParkTree_Back1", propCityTree, 2.0f, -13.0f, 0.84f, false);
        AddBackProp("ParkTree_Back2", propCityTree, 6.0f, -13.1f, 0.84f, true);
        AddBackProp("TallTree_Back1", propTallTree, 9.4f, -13.1f, 0.82f, false);
        AddBackProp("ParkTree_Back3", propCityTree, 12.8f, -13.1f, 0.84f, false);
        AddBackProp("TallTree_Back2", propTallTree, 17.0f, -13.2f, 0.84f, false);
        AddBackProp("ParkTree_Back4", propCityTree, 21.2f, -13.1f, 0.84f, true);
        AddBackProp("TallTree_Back3", propTallTree, 24.6f, -13.1f, 0.82f, true);
        AddBackProp("ParkTree_Back5", propCityTree, 28.0f, -13.1f, 0.84f, false);
        AddBackProp("ParkTree_Back6", propCityTree, 31.6f, -13.0f, 0.84f, true);

        AddBackProp("ParkTree_Back7", propCityTree, 1.6f, -4.2f, 0.82f, false);
        AddBackProp("TallTree_Back4", propTallTree, 1.8f, -8.2f, 0.80f, true);
        AddBackProp("ParkTree_Back8", propCityTree, 1.8f, -11.4f, 0.82f, true);
        AddBackProp("ParkTree_Back9", propCityTree, 32.0f, -4.2f, 0.82f, true);
        AddBackProp("TallTree_Back5", propTallTree, 31.8f, -8.2f, 0.80f, false);
        AddBackProp("ParkTree_Back10", propCityTree, 31.8f, -11.4f, 0.82f, false);

        AddBackProp("Boug_Back1", propBougainvillea, 3.6f, -2.2f, 0.72f, false);
        AddBackProp("Boug_Back2", propBougainvillea, 30.0f, -2.2f, 0.72f, true);
        AddBackProp("Boug_Back3", propBougainvillea, 3.4f, -7.2f, 0.70f, false);
        AddBackProp("Boug_Back4", propBougainvillea, 30.2f, -7.2f, 0.70f, true);
        AddBackProp("Boug_Back5", propBougainvillea, 9.6f, -1.8f, 0.70f, false);
        AddBackProp("Boug_Back6", propBougainvillea, 24.4f, -1.8f, 0.70f, true);

        AddBackProp("Bush_Back1", propBush, 4.8f, -12.9f, 0.68f, false);
        AddBackProp("Bush_Back2", propBush, 14.8f, -12.9f, 0.68f, true);
        AddBackProp("Bush_Back3", propBush, 19.2f, -12.9f, 0.68f, false);
        AddBackProp("Bush_Back4", propBush, 29.2f, -12.9f, 0.68f, true);
        AddBackProp("Bush_Back5", propBush, 10.8f, -3.2f, 0.68f, false);

        // Park lamps (auto-illuminated at night by DayNightSystem25D) & trash cans
        AddBackProp("Lamp_Back1", propCityLamp, 14.4f, -4.6f, 0.78f, false);
        AddBackProp("Lamp_Back2", propCityLamp, 19.6f, -4.6f, 0.78f, false);
        AddBackProp("Lamp_Back3", propCityLamp, 14.4f, -10.4f, 0.78f, false);
        AddBackProp("Lamp_Back4", propCityLamp, 19.6f, -10.4f, 0.78f, false);
        AddBackProp("Lamp_Back5", propCityLamp, 9.8f, -7.2f, 0.78f, false);
        AddBackProp("Lamp_Back6", propCityLamp, 24.0f, -7.2f, 0.78f, false);
        AddBackProp("Trash_Back1", propTrashGreen, 11.8f, -10.6f, 0.48f, false);
        AddBackProp("Trash_Back2", propTrashGreen, 24.2f, -4.6f, 0.48f, false);
    }

    /// <summary>
    /// Encloses the entire Park lawn (gx=0..33, gy=-14..11.55) with matching city perimeter walls:
    /// solid cream-brick low walls along the back North &amp; West edges, see-through wrought-iron
    /// park railings along the foreground East &amp; South edges, and 3 wide open South gates aligned
    /// with the crosswalks &amp; main walkways (West gx=6, Central gx=15..19, East gx=26).
    /// </summary>
    private void EnsureParkPerimeterWalls()
    {
        if (preset != MapPreset.Park) return;

        Transform gen = transform.Find(GeneratedContainerName);
        if (gen == null) return;
        Transform walls = gen.Find("Walls");
        if (walls == null)
        {
            GameObject wallsGo = new GameObject("Walls");
            wallsGo.transform.SetParent(gen, false);
            walls = wallsGo.transform;
        }
        if (walls.Find("ParkWall_N_0") != null) return;

        Material mat = ResolveSharedSpriteMaterial();
        Sprite northWall = wallLowSW != null ? wallLowSW : wallPlainSW;
        Sprite westWall = wallLowSE != null ? wallLowSE : wallPlainSE;
        Sprite eastFence = railingSE != null ? railingSE : westWall;
        Sprite southFence = railingSW != null ? railingSW : northWall;

        void PlaceSegment(string name, Sprite sprite, float gx, float gy, int bias)
        {
            if (sprite == null || walls.Find(name) != null) return;
            Vector2 pos = GridToLocal(gx, gy);
            GameObject go = new GameObject(name);
            go.transform.SetParent(walls, false);
            go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
            go.transform.localScale = Vector3.one;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            if (mat != null) sr.sharedMaterial = mat;
            sr.sortingOrder = -Mathf.RoundToInt(pos.y * sortScale) + bias + _connectedSortOrderOffset;
        }

        // Back North solid wall (gy = -14.5, covering gx = 0..33)
        for (int gx = 0; gx < mapWidth; gx += 2)
        {
            PlaceSegment($"ParkWall_N_{gx}", northWall, gx + 0.5f, -14.5f, -24);
        }

        // Back-left West solid wall (gx = -0.5, covering gy = -14..11.5)
        for (int gy = -ParkBackExtensionRows; gy <= 10; gy += 2)
        {
            PlaceSegment($"ParkWall_W_{gy}", westWall, -0.5f, gy + 0.5f, -24);
        }

        // Foreground East see-through iron railing (gx = 33.5, covering gy = -14..11.5)
        for (int gy = -ParkBackExtensionRows; gy <= 10; gy += 2)
        {
            PlaceSegment($"ParkRail_E_{gy}", eastFence, mapWidth - 0.5f, gy + 0.5f, 10);
        }

        // Foreground South see-through iron railing (gy = 11.55) with 3 wide open gates:
        // West Gate (gx=6), Main Central Gate (gx=16, 18), East Gate (gx=26)
        for (int gx = 0; gx < mapWidth; gx += 2)
        {
            if (gx == 6 || gx == 16 || gx == 18 || gx == 26) continue;
            PlaceSegment($"ParkRail_S_{gx}", southFence, gx + 0.5f, 11.55f, 10);
        }
    }

    private void AddParkPerimeterWallObstacles()
    {
        float minGy = -ParkBackExtensionRows - 0.85f;
        // North, West, and East solid perimeter colliders
        _obstacles.Add(new TileMapLiveSync25D.GridRect(-0.85f, mapWidth - 0.15f, minGy, -ParkBackExtensionRows - 0.05f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(-0.85f, -0.05f, minGy, 11.75f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(mapWidth - 0.90f, mapWidth - 0.15f, minGy, 11.75f));
        // South fence colliders matching the 3 open gates (West 5.45..7.55, Central 15.45..19.55, East 25.45..27.55)
        _obstacles.Add(new TileMapLiveSync25D.GridRect(-0.85f, 5.45f, 11.35f, 11.75f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(7.55f, 15.45f, 11.35f, 11.75f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(19.55f, 25.45f, 11.35f, 11.75f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(27.55f, mapWidth - 0.15f, 11.35f, 11.75f));
    }

    private Sprite PickParkBackFloor(int gx, int gy)
    {
        bool path =
            (gx >= 15 && gx <= 18 && gy >= -11) ||                                // Central grand promenade
            (gx >= 6 && gx <= 8 && gy >= -9) ||                                   // West walkway (Gazebo -> Lotus Pond)
            (gx >= 25 && gx <= 27 && gy >= -9) ||                                 // East walkway (Fitness/Pond -> Fountain)
            (gy >= -7 && gy <= -6 && gx >= 4 && gx <= 29) ||                      // Back East-West loop promenade
            Vector2.Distance(new Vector2(gx, gy), new Vector2(17.0f, -7.8f)) <= 3.6f || // North Gazebo Plaza
            Vector2.Distance(new Vector2(gx, gy), new Vector2(26.8f, -7.4f)) <= 2.6f;   // East Fountain Plaza

        if (path && floorParkPath != null) return floorParkPath;
        return ((gx + gy) & 1) == 0 ? floorGrass0 : (floorGrass1 != null ? floorGrass1 : floorGrass0);
    }

    private void UpgradeParkRoadForConnectedCity(Transform terrain, Transform props)
    {
        Material mat = ResolveSharedSpriteMaterial();

        if (terrain != null)
        {
            // Extend south park promenade to gx=0 and gx=33 so sidewalks join smoothly into connectors.
            if (floorParkPath != null)
            {
                SetTileSprite(terrain, "T_0_12", floorParkPath);
                SetTileSprite(terrain, "T_0_13", floorParkPath);
                SetTileSprite(terrain, "T_33_12", floorParkPath);
                SetTileSprite(terrain, "T_33_13", floorParkPath);
            }

            // Move center lane dash from gy=16 (GY=8) to gy=17 (GY=9) to match all other avenues.
            for (int gx = 0; gx < mapWidth; gx++)
            {
                bool isCrosswalk = gx == 6 || gx == 17 || gx == 27;
                if (!isCrosswalk)
                {
                    Sprite a16 = (gx + 16) % 2 == 0 ? floorAsphalt0 : floorAsphalt1;
                    SetTileSprite(terrain, $"T_{gx}_16", a16);

                    Sprite s17 = (gx % 2 == 0 && floorLaneDash != null)
                        ? floorLaneDash
                        : ((gx + 17) % 2 == 0 ? floorAsphalt0 : floorAsphalt1);
                    SetTileSprite(terrain, $"T_{gx}_17", s17);
                }

                // Append 2 extra asphalt rows (gy=20, 21 -> Global GY=12, 13) so Park highway is 8 rows wide.
                for (int gy = 20; gy <= 21; gy++)
                {
                    string tileName = $"T_{gx}_{gy}";
                    if (terrain.Find(tileName) != null) continue;
                    Sprite s = isCrosswalk
                        ? (floorCrosswalk != null ? floorCrosswalk : floorAsphalt0)
                        : ((gx + gy) % 2 == 0 ? floorAsphalt0 : floorAsphalt1);
                    if (s == null) continue;

                    Vector2 pos = GridToLocal(gx, gy);
                    GameObject go = new GameObject(tileName);
                    go.transform.SetParent(terrain, false);
                    go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
                    SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = s;
                    if (mat != null) sr.sharedMaterial = mat;
                    sr.sortingOrder = -20000 + (gx + _connectedOriginGx + gy + _connectedOriginGy) * 2;
                }
            }
        }

        // Shift Park lower-curb cars (19.05 -> 20.95) and scooters (18.85 -> 20.75) to match 8-row avenue curb.
        if (props != null)
        {
            RelocatePropRow(props, "ParkedCar_Yellow_1", 3.70f, 20.95f);
            RelocatePropRow(props, "ParkedCar_Silver_1", 11.80f, 20.95f);
            RelocatePropRow(props, "ParkedCar_White_2", 23.80f, 20.95f);
            RelocatePropRow(props, "ParkedCar_Blue_2", 31.20f, 20.95f);
            RelocatePropRow(props, "Scooter_3", 8.30f, 20.75f);
            RelocatePropRow(props, "Scooter_4", 19.70f, 20.75f);
        }
    }

    private void RelocatePropRow(Transform props, string childName, float gx, float gy)
    {
        Transform ch = props.Find(childName);
        if (ch == null) return;
        Vector2 pos = GridToLocal(gx, gy);
        ch.localPosition = new Vector3(pos.x, pos.y, 0f);
    }

    private static void SetTileSprite(Transform terrain, string tileName, Sprite sprite)
    {
        if (sprite == null) return;
        Transform t = terrain.Find(tileName);
        if (t != null && t.TryGetComponent(out SpriteRenderer sr))
        {
            sr.sprite = sprite;
        }
    }

    private static void DisableChildIfPresent(Transform parent, string childName)
    {
        Transform ch = parent.Find(childName);
        if (ch != null && ch.gameObject.activeSelf)
        {
            ch.gameObject.SetActive(false);
        }
    }

    private static bool TryParseTileIndices(string tileName, out int gx, out int gy)
    {
        gx = 0;
        gy = 0;
        if (string.IsNullOrEmpty(tileName) || !tileName.StartsWith("T_")) return false;
        int second = tileName.IndexOf('_', 2);
        if (second <= 2 || second >= tileName.Length - 1) return false;
        return int.TryParse(tileName.Substring(2, second - 2), out gx) &&
               int.TryParse(tileName.Substring(second + 1), out gy);
    }

    public bool IsBlockedByObstaclesGrid(float gx, float gy)
    {
        EnsureCollisionTable();
        for (int i = 0; i < _obstacles.Count; i++)
            if (_obstacles[i].Contains(gx, gy)) return true;
        foreach (var kv in _dynamicObstacles)
            if (kv.Value.Contains(gx, gy)) return true;
        return false;
    }

    public bool IsRectBlockedByObstaclesGrid(float x0, float x1, float y0, float y1)
    {
        EnsureCollisionTable();
        for (int i = 0; i < _obstacles.Count; i++)
        {
            TileMapLiveSync25D.GridRect r = _obstacles[i];
            if (x1 > r.x0 && x0 < r.x1 && y1 > r.y0 && y0 < r.y1) return true;
        }
        foreach (var kv in _dynamicObstacles)
        {
            TileMapLiveSync25D.GridRect r = kv.Value;
            if (x1 > r.x0 && x0 < r.x1 && y1 > r.y0 && y0 < r.y1) return true;
        }
        return false;
    }

    public float ComputeObstacleOverlapAreaGrid(float x0, float x1, float y0, float y1)
    {
        EnsureCollisionTable();
        float area = 0f;
        for (int i = 0; i < _obstacles.Count; i++)
        {
            TileMapLiveSync25D.GridRect r = _obstacles[i];
            float ox = Mathf.Min(x1, r.x1) - Mathf.Max(x0, r.x0);
            float oy = Mathf.Min(y1, r.y1) - Mathf.Max(y0, r.y0);
            if (ox > 0f && oy > 0f) area += ox * oy;
        }
        foreach (var kv in _dynamicObstacles)
        {
            TileMapLiveSync25D.GridRect r = kv.Value;
            float ox = Mathf.Min(x1, r.x1) - Mathf.Max(x0, r.x0);
            float oy = Mathf.Min(y1, r.y1) - Mathf.Max(y0, r.y0);
            if (ox > 0f && oy > 0f) area += ox * oy;
        }
        return area;
    }

    private void EnsureCollisionTable()
    {
        if (_collisionBuilt) return;
        RefreshCollisionFromScene(true);
    }

    private TileMapLiveSync25D.PropSpec ResolvePropSpec(string baseName)
    {
        // Non-blocking / overhead / tiny decorative props
        if (baseName.StartsWith("Pergola")) return TileMapLiveSync25D.PropSpec.NonSolid(18);
        if (baseName.StartsWith("MenuStand") ||
            baseName.StartsWith("Lamp") ||
            baseName.StartsWith("TrafficLight") ||
            baseName.StartsWith("ElectricPole") ||
            baseName.StartsWith("Trash") ||
            baseName.StartsWith("GoldExtinguisher") ||
            baseName.StartsWith("Crates_N") ||
            baseName.StartsWith("PotCluster") ||
            baseName.StartsWith("Planter") ||
            baseName.StartsWith("Bush") ||
            baseName == "Plant_1" || baseName == "Plant_2")
        {
            return TileMapLiveSync25D.PropSpec.NonSolid(0);
        }

        // GoldShop props
        if (baseName.StartsWith("GoldCounter")) return TileMapLiveSync25D.PropSpec.Solid(1.85f, 0.78f, 1.18f, 0, 0f, -0.15f);
        if (baseName.StartsWith("GoldCashier")) return TileMapLiveSync25D.PropSpec.Solid(0.75f, 0.52f, 0.94f);
        if (baseName.StartsWith("GoldSafe")) return TileMapLiveSync25D.PropSpec.Solid(0.54f, 0.52f, 0.96f);
        if (baseName.StartsWith("GoldCabinet")) return TileMapLiveSync25D.PropSpec.Solid(0.62f, 0.58f, 1.00f);
        if (baseName.StartsWith("GoldAltar")) return TileMapLiveSync25D.PropSpec.Solid(0.58f, 0.52f, 0.98f);
        if (baseName.StartsWith("GoldBench")) return TileMapLiveSync25D.PropSpec.Solid(0.70f, 0.45f, 1.02f);
        if (baseName.StartsWith("GoldStool")) return TileMapLiveSync25D.PropSpec.Solid(0.32f, 0.32f, 0.96f);
        if (baseName.StartsWith("GoldWater")) return TileMapLiveSync25D.PropSpec.Solid(0.45f, 0.45f, 0.96f);
        if (preset == MapPreset.GoldShop && baseName.StartsWith("Tree_E"))
            return TileMapLiveSync25D.PropSpec.Solid(0.48f, 0.48f, 0.96f);

        // Rooftop props
        if (baseName.StartsWith("WaterTank")) return TileMapLiveSync25D.PropSpec.Solid(0.85f, 0.68f, 0.96f);
        if (baseName.StartsWith("SolarHeater")) return TileMapLiveSync25D.PropSpec.Solid(0.85f, 0.80f, 0.94f);
        if (baseName.StartsWith("AC_")) return TileMapLiveSync25D.PropSpec.Solid(0.58f, 0.52f, 0.95f);
        if (baseName.StartsWith("DryingRack")) return TileMapLiveSync25D.PropSpec.Solid(0.68f, 0.62f, 0.94f);
        if (baseName.StartsWith("Trellis_L") || baseName.StartsWith("Trellis_R"))
            return TileMapLiveSync25D.PropSpec.Solid(0.50f, 0.95f, 0.96f);
        if (baseName.StartsWith("Trellis_"))
            return TileMapLiveSync25D.PropSpec.Solid(0.88f, 0.45f, 0.96f);
        if (baseName.StartsWith("TallTree")) return TileMapLiveSync25D.PropSpec.Solid(preset == MapPreset.Rooftop ? 0.58f : 0.50f, preset == MapPreset.Rooftop ? 0.58f : 0.50f, preset == MapPreset.Rooftop ? 1.18f : 1.12f, 0, preset == MapPreset.Rooftop ? 0f : -0.03f, preset == MapPreset.Rooftop ? 0f : -0.03f);
        if (baseName.StartsWith("Boug_")) return TileMapLiveSync25D.PropSpec.Solid(preset == MapPreset.Rooftop ? 0.52f : 0.38f, preset == MapPreset.Rooftop ? 0.50f : 0.36f, preset == MapPreset.Rooftop ? 1.08f : 0.94f);
        if (baseName.StartsWith("Citrus_")) return TileMapLiveSync25D.PropSpec.Solid(preset == MapPreset.Rooftop ? 0.48f : 0.34f, preset == MapPreset.Rooftop ? 0.48f : 0.34f, preset == MapPreset.Rooftop ? 1.08f : 0.90f);
        if (baseName.StartsWith("VegBox")) return TileMapLiveSync25D.PropSpec.Solid(0.72f, 0.58f, 0.96f);

        // Streets, Neighborhood & Park props (matched to 2.0x grand building facades & 0.48 player scale)
        if (baseName.StartsWith("GuardBooth")) return TileMapLiveSync25D.PropSpec.Solid(0.48f, 0.48f, 0.68f);
        if (baseName.StartsWith("Vending")) return TileMapLiveSync25D.PropSpec.Solid(0.38f, 0.38f, 0.64f);
        if (baseName.StartsWith("Scooter")) return TileMapLiveSync25D.PropSpec.Solid(0.39f, 0.35f, 0.58f);
        if (baseName.StartsWith("TeaStall")) return TileMapLiveSync25D.PropSpec.Solid(0.56f, 0.44f, 0.64f);
        if (baseName.StartsWith("CafeSet")) return TileMapLiveSync25D.PropSpec.Solid(0.46f, 0.36f, 0.62f);
        if (baseName.StartsWith("BobaCart")) return TileMapLiveSync25D.PropSpec.Solid(0.49f, 0.41f, 0.66f);
        if (baseName.StartsWith("BusStop")) return TileMapLiveSync25D.PropSpec.Solid(0.66f, 0.42f, 0.62f);
        if (baseName.StartsWith("FlowerBed")) return TileMapLiveSync25D.PropSpec.Solid(0.45f, 0.29f, 0.60f);
        if (baseName.StartsWith("GrocerySnackRack")) return TileMapLiveSync25D.PropSpec.Solid(0.39f, 0.35f, 0.66f);
        if (baseName.StartsWith("Bench")) return TileMapLiveSync25D.PropSpec.Solid(0.48f, 0.34f, 0.64f);
        if (baseName.StartsWith("Hedge")) return TileMapLiveSync25D.PropSpec.Solid(0.54f, 0.34f, 0.68f);
        if (baseName.StartsWith("ParkFountain")) return TileMapLiveSync25D.PropSpec.Solid(1.06f, 0.88f, 0.90f);
        if (baseName.StartsWith("ParkGazebo")) return TileMapLiveSync25D.PropSpec.Solid(0.98f, 0.90f, 0.84f);
        if (baseName.StartsWith("ParkLotusPond")) return TileMapLiveSync25D.PropSpec.Solid(1.14f, 0.78f, 0.86f);
        if (baseName.StartsWith("ParkFitness")) return TileMapLiveSync25D.PropSpec.Solid(0.58f, 0.44f, 0.68f);
        if (baseName.StartsWith("ParkedCar"))
            return TileMapLiveSync25D.PropSpec.Solid(
                CarRide25D.CarFootprintHalfParallel,
                CarRide25D.CarFootprintHalfCross,
                CarRide25D.DefaultCarScale,
                0,
                CarRide25D.CarFootprintOffsetParallel,
                CarRide25D.CarFootprintOffsetCross);
        if (baseName.StartsWith("ParkTree") || baseName.StartsWith("Tree_"))
            return TileMapLiveSync25D.PropSpec.Solid(0.56f, 0.56f, 1.40f, 0, -0.05f, -0.05f);

        return TileMapLiveSync25D.PropSpec.Solid(0.45f, 0.45f, 0.95f);
    }

    private void AddFallbackObstacles()
    {
        switch (preset)
        {
            case MapPreset.GoldShop:
                _obstacles.Add(new TileMapLiveSync25D.GridRect(0.35f, 1.35f, 2.30f, 3.30f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(0.35f, 1.35f, 5.90f, 6.90f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(4.85f, 8.75f, 3.55f, 5.15f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(4.05f, 5.60f, 1.30f, 2.40f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(7.65f, 8.75f, 0.60f, 1.70f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(9.75f, 12.85f, 0.35f, 1.65f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(11.85f, 13.05f, 4.65f, 5.75f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(7.70f, 9.30f, 7.70f, 8.70f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(10.95f, 11.85f, 7.55f, 8.45f));
                break;
            case MapPreset.Rooftop:
                _obstacles.Add(new TileMapLiveSync25D.GridRect(1.4f, 3.2f, 0.55f, 1.95f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(0.25f, 2.0f, 2.15f, 3.85f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(5.6f, 8.1f, 0.3f, 1.4f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(13.3f, 14.7f, 1.05f, 2.35f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(2.3f, 4.1f, 5.7f, 7.2f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(0.05f, 1.05f, 4.3f, 8.1f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(3.4f, 5.2f, 0.05f, 0.95f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(11.7f, 13.5f, 0.05f, 0.95f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(13.7f, 14.8f, 3.4f, 7.2f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(2.4f, 4.2f, 7.8f, 8.7f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(7.4f, 9.2f, 7.8f, 8.7f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(0.25f, 1.45f, 0.65f, 1.85f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(4.3f, 5.5f, 1.15f, 2.35f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(8.15f, 9.35f, 0.6f, 1.8f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(6.9f, 7.9f, 1.75f, 2.75f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(4.8f, 5.85f, 6.0f, 7.0f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(0.85f, 1.9f, 7.35f, 8.35f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(13.45f, 14.55f, 7.0f, 8.1f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(2.0f, 3.0f, 3.35f, 4.35f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(4.9f, 5.9f, 2.7f, 3.7f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(13.2f, 14.2f, 2.8f, 3.8f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(6.2f, 9.3f, 3.6f, 4.8f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(6.2f, 9.3f, 5.6f, 6.8f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(12.0f, 13.4f, 3.6f, 4.8f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(12.0f, 13.4f, 5.6f, 6.8f));
                break;
            case MapPreset.Street:
                _obstacles.Add(new TileMapLiveSync25D.GridRect(4.3f, 5.7f, 0.6f, 2.0f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(6.0f, 7.0f, 0.65f, 1.75f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(0.9f, 3.5f, 0.8f, 2.0f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(12.1f, 14.8f, 0.8f, 2.0f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(2.8f, 4.4f, 2.5f, 3.8f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(6.6f, 8.0f, 2.3f, 3.4f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(14.2f, 15.6f, 2.4f, 3.65f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(16.2f, 18.2f, 1.7f, 2.95f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(1.4f, 2.8f, 3.35f, 4.2f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(11.7f, 13.1f, 3.4f, 4.25f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(0.35f, 1.55f, 3.1f, 4.25f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(5.2f, 6.4f, 3.2f, 4.3f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(17.6f, 18.8f, 3.2f, 4.3f));
                break;
            case MapPreset.Neighborhood:
                _obstacles.Add(new TileMapLiveSync25D.GridRect(13.45f, 14.55f, 0.65f, 1.65f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(10.45f, 11.55f, 0.65f, 1.65f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(2.1f, 3.5f, 1.0f, 2.25f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(6.2f, 7.6f, 1.25f, 2.4f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(15.1f, 16.5f, 1.65f, 2.8f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(8.3f, 9.7f, 1.35f, 2.35f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(0.4f, 1.6f, 1.55f, 2.7f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(9.2f, 10.4f, 1.7f, 2.8f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(17.6f, 18.8f, 1.55f, 2.7f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(0.6f, 1.8f, 0.8f, 1.85f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(16.6f, 19.0f, 0.85f, 2.0f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(0.6f, 2.0f, 3.35f, 4.25f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(17.5f, 18.9f, 3.35f, 4.25f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(16.3f, 18.3f, 4.65f, 5.75f));
                break;
            case MapPreset.GymStreet:
                _obstacles.Add(new TileMapLiveSync25D.GridRect(6.15f, 7.25f, 0.65f, 1.75f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(3.0f, 4.6f, 2.25f, 3.5f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(4.7f, 6.1f, 1.85f, 2.95f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(14.2f, 15.6f, 2.35f, 3.55f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(12.8f, 14.2f, 0.95f, 1.95f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(0.9f, 3.4f, 0.8f, 2.0f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(15.8f, 18.3f, 0.8f, 2.0f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(1.7f, 3.1f, 3.35f, 4.25f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(12.1f, 13.5f, 3.4f, 4.25f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(0.35f, 1.55f, 3.1f, 4.25f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(17.6f, 18.8f, 3.1f, 4.25f));
                break;
            case MapPreset.Park:
                _obstacles.Add(new TileMapLiveSync25D.GridRect(9.2f, 11.8f, 3.4f, 5.6f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(3.0f, 5.4f, 2.5f, 4.7f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(15.2f, 18.0f, 3.85f, 5.75f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(13.0f, 14.6f, 1.35f, 2.55f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(0.8f, 2.0f, 1.0f, 2.2f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(6.2f, 7.4f, 0.7f, 1.9f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(16.0f, 17.2f, 0.7f, 1.9f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(19.3f, 20.5f, 1.2f, 2.4f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(1.0f, 2.2f, 5.6f, 6.8f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(19.0f, 20.2f, 6.0f, 7.2f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(3.8f, 5.0f, 7.5f, 8.6f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(17.4f, 18.6f, 7.5f, 8.6f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(1.65f, 2.75f, 3.65f, 4.7f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(18.75f, 19.85f, 3.65f, 4.7f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(7.5f, 8.9f, 2.3f, 3.2f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(12.1f, 13.5f, 2.3f, 3.2f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(7.1f, 8.5f, 5.75f, 6.65f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(12.5f, 13.9f, 5.75f, 6.65f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(18.05f, 19.15f, 1.95f, 3.05f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(15.1f, 16.5f, 6.85f, 8.05f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(16.65f, 17.95f, 6.8f, 7.9f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(1.3f, 3.3f, 7.55f, 8.75f));
                break;
            case MapPreset.EastStreet:
                _obstacles.Add(new TileMapLiveSync25D.GridRect(1.8f, 3.8f, 1.85f, 3.1f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(4.0f, 6.5f, 0.8f, 2.0f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(11.65f, 12.75f, 0.65f, 1.75f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(13.0f, 14.4f, 0.9f, 1.9f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(14.95f, 16.25f, 1.95f, 3.05f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(16.3f, 18.8f, 0.8f, 2.0f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(5.5f, 6.9f, 3.35f, 4.25f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(11.3f, 12.7f, 3.35f, 4.25f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(0.35f, 1.55f, 3.1f, 4.25f));
                _obstacles.Add(new TileMapLiveSync25D.GridRect(17.5f, 18.7f, 3.1f, 4.25f));
                break;
        }
    }

    public bool IsWalkableLocal(Vector2 localPos)
    {
        EnsureCollisionTable();
        Vector2 g = LocalToGrid(localPos);
        float minGy = preset == MapPreset.Park ? -ParkBackExtensionRows - 0.05f : -0.05f;
        if (g.x < -0.1f || g.x > mapWidth - 0.85f || g.y < minGy || g.y > mapHeight - 0.75f)
            return false;
        for (int i = 0; i < _obstacles.Count; i++)
            if (_obstacles[i].Contains(g.x, g.y)) return false;
        foreach (var kv in _dynamicObstacles)
            if (kv.Value.Contains(g.x, g.y)) return false;
        return true;
    }

    public Vector2 ClampCarMove(Vector2 currentLocal, Vector2 deltaLocal)
    {
        if (CarRide25D.Instance == null) return ClampMove(currentLocal, deltaLocal);
        CarRide25D.Instance.GetFootprintOffsets(out float ox, out float hx, out float oy, out float hy);
        Vector2 curG = LocalToGrid(currentLocal);
        float curArea = ComputeObstacleOverlapAreaGrid(curG.x + ox - hx, curG.x + ox + hx, curG.y + oy - hy, curG.y + oy + hy);

        Vector2 tgt = currentLocal + deltaLocal;
        if (IsCarFootprintWalkableLocal(tgt, ox, hx, oy, hy, curArea)) return tgt;
        Vector2 sx = new Vector2(currentLocal.x + deltaLocal.x, currentLocal.y);
        if (IsCarFootprintWalkableLocal(sx, ox, hx, oy, hy, curArea)) return sx;
        Vector2 sy = new Vector2(currentLocal.x, currentLocal.y + deltaLocal.y);
        if (IsCarFootprintWalkableLocal(sy, ox, hx, oy, hy, curArea)) return sy;
        return currentLocal;
    }

    public Vector2 ClampMove(Vector2 currentLocal, Vector2 deltaLocal)
    {
        Vector2 target = currentLocal + deltaLocal;
        if (IsWalkableLocal(target)) return target;
        Vector2 slideX = new Vector2(currentLocal.x + deltaLocal.x, currentLocal.y);
        if (IsWalkableLocal(slideX)) return slideX;
        Vector2 slideY = new Vector2(currentLocal.x, currentLocal.y + deltaLocal.y);
        if (IsWalkableLocal(slideY)) return slideY;
        return currentLocal;
    }

    private bool IsCarFootprintWalkableLocal(Vector2 localPos, float ox, float hx, float oy, float hy, float curOverlapArea)
    {
        EnsureCollisionTable();
        Vector2 g = LocalToGrid(localPos);
        float x0 = g.x + ox - hx;
        float x1 = g.x + ox + hx;
        float y0 = g.y + oy - hy;
        float y1 = g.y + oy + hy;
        float minGy = preset == MapPreset.Park ? -ParkBackExtensionRows - 0.05f : -0.05f;
        if (x0 < -0.1f || x1 > mapWidth - 0.85f || y0 < minGy || y1 > mapHeight - 0.75f)
            return false;
        if (!IsRectBlockedByObstaclesGrid(x0, x1, y0, y1))
            return true;
        // Allow escaping only if current footprint already slightly overlaps (e.g. rotated in place beside a curb/car)
        return curOverlapArea > 0.0001f && ComputeObstacleOverlapAreaGrid(x0, x1, y0, y1) < curOverlapArea - 0.0001f;
    }

    private void PlaceWall(string n, Transform p, Sprite s, float gx, float gy, int bias)
    {
        Vector2 pos = GridToLocal(gx, gy);
        CreateSprite(n, p, s, pos, 1f, -Mathf.RoundToInt(pos.y * sortScale) + bias, false);
    }

    private void PlaceWallDecor(string n, Transform p, Sprite s, float gx, float gy, Vector2 offset, float sc, int bias)
    {
        Vector2 basePos = GridToLocal(gx, gy);
        CreateSprite(n, p, s, basePos + offset, sc, -Mathf.RoundToInt(basePos.y * sortScale) + bias, false);
    }

    private void PlaceProp(string n, Transform p, Sprite s, float gx, float gy, float sc, bool fx)
    {
        PlacePropBias(n, p, s, gx, gy, sc, 0, fx);
    }

    private void PlacePropBias(string n, Transform p, Sprite s, float gx, float gy, float sc, int bias, bool fx)
    {
        Vector2 pos = GridToLocal(gx, gy);
        CreateSprite(n, p, s, pos, sc, -Mathf.RoundToInt(pos.y * sortScale) + bias, fx);
    }

    private void CreateSprite(string n, Transform p, Sprite s, Vector2 pos, float sc, int order, bool fx)
    {
        if (s == null) return;
        GameObject go = new GameObject(n);
        go.transform.SetParent(p, false);
        go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        go.transform.localScale = Vector3.one * sc;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
        sr.sortingOrder = order;
        sr.flipX = fx;
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        RefreshCollisionFromScene(false);
        TileMapLiveSync25D.DrawCollisionGizmos(transform, GridToLocal, _obstacles);
    }
#endif
}
