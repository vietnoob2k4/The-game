using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Unified modular 2:1 dimetric isometric map builder (Fantasia style) for:
/// GoldShop (14x10), Rooftop (16x10), Street (20x10), Neighborhood (20x11),
/// GymStreet (20x10), Park (22x13), and EastStreet (20x10).
/// Exposes exact grid collision, dynamic parked-bike obstacle support, and door/NPC anchors.
/// </summary>
[DisallowMultipleComponent]
public class ModularCityMap25D : MonoBehaviour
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

    private readonly List<TileMapLiveSync25D.GridRect> _obstacles = new List<TileMapLiveSync25D.GridRect>();
    private TileMapLiveSync25D.GridRect? _dynamicObstacle;
    private bool _collisionBuilt;

    public MapPreset Preset => preset;

    // ===== Anchors (single source of truth) =====
    // GoldShop (14x10)
    public Vector2 GoldExitTriggerLocal => GridToLocal(0.25f, 4.5f);
    public Vector2 GoldExitSpawnLocal => GridToLocal(1.45f, 4.5f);
    public Vector2 GoldOwnerNpcLocal => GridToLocal(6.8f, 2.85f);

    // Rooftop (16x10)
    public Vector2 RooftopExitTriggerLocal => GridToLocal(10.5f, 0.35f);
    public Vector2 RooftopExitSpawnLocal => GridToLocal(10.5f, 1.55f);
    public Vector2 YunaNpcLocal => GridToLocal(4.2f, 5.5f);

    // Street (20x10)
    public Vector2 StreetLobbyTriggerLocal => GridToLocal(8.5f, 0.35f);
    public Vector2 StreetLobbySpawnLocal => GridToLocal(8.5f, 1.65f);
    public Vector2 BikeShopDoorTriggerLocal => GridToLocal(12.5f, 0.35f);
    public Vector2 BikeShopDoorSpawnLocal => GridToLocal(12.5f, 1.75f);
    public Vector2 StreetLeftExitLocal => GridToLocal(0.3f, 7.2f);
    public Vector2 StreetLeftSpawnLocal => GridToLocal(1.8f, 7.2f);
    public Vector2 StreetRightExitLocal => GridToLocal(19.0f, 7.2f);
    public Vector2 StreetRightSpawnLocal => GridToLocal(17.4f, 7.2f);
    public Vector2 PeronaNpcLocal => GridToLocal(11.6f, 2.7f);
    public Vector2 StreetFantasiaReturnLocal => GridToLocal(9.6f, 3.4f);
    public Vector2 StreetBikeSpawnLocal => GridToLocal(13.6f, 5.8f);

    // Neighborhood (20x11)
    public Vector2 NbRightExitLocal => GridToLocal(19.0f, 7.6f);
    public Vector2 NbRightSpawnLocal => GridToLocal(17.3f, 7.6f);
    public Vector2 NbGoldTriggerLocal => GridToLocal(4.5f, 0.6f);
    public Vector2 NbGoldSpawnLocal => GridToLocal(4.5f, 2.0f);
    public Vector2 NbStoreTriggerLocal => GridToLocal(12.5f, 0.6f);
    public Vector2 NbStoreSpawnLocal => GridToLocal(12.5f, 2.0f);
    public Vector2[] SagiriPatrolLocal => new[]
    {
        GridToLocal(8.5f, 3.6f),
        GridToLocal(16.0f, 3.6f),
        GridToLocal(16.0f, 5.0f),
        GridToLocal(3.2f, 5.0f),
        GridToLocal(3.2f, 3.6f),
    };

    // GymStreet (20x10)
    public Vector2 GymStLeftExitLocal => GridToLocal(0.3f, 7.2f);
    public Vector2 GymStLeftSpawnLocal => GridToLocal(1.8f, 7.2f);
    public Vector2 GymStRightExitLocal => GridToLocal(19.0f, 7.2f);
    public Vector2 GymStRightSpawnLocal => GridToLocal(17.4f, 7.2f);
    public Vector2 GymStDoorTriggerLocal => GridToLocal(8.5f, 0.35f);
    public Vector2 GymStDoorSpawnLocal => GridToLocal(8.5f, 1.7f);
    public Vector2 HospitalDoorTriggerLocal => GridToLocal(10.5f, 0.35f);
    public Vector2 HospitalDoorSpawnLocal => GridToLocal(10.5f, 1.7f);
    public Vector2 CatGirlNpcLocal => GridToLocal(11.6f, 2.6f);

    // Park (22x13)
    public Vector2 ParkLeftExitLocal => GridToLocal(0.3f, 10.6f);
    public Vector2 ParkLeftSpawnLocal => GridToLocal(1.9f, 10.6f);
    public Vector2 ParkRightExitLocal => GridToLocal(21.0f, 10.6f);
    public Vector2 ParkRightSpawnLocal => GridToLocal(19.3f, 10.6f);

    // EastStreet (20x10)
    public Vector2 EastLeftExitLocal => GridToLocal(0.3f, 7.2f);
    public Vector2 EastLeftSpawnLocal => GridToLocal(1.8f, 7.2f);
    public Vector2 EastOfficeTriggerLocal => GridToLocal(8.5f, 0.35f);
    public Vector2 EastOfficeSpawnLocal => GridToLocal(8.5f, 1.7f);
    public Vector2 NightclubDoorTriggerLocal => GridToLocal(10.5f, 0.35f);
    public Vector2 NightclubDoorSpawnLocal => GridToLocal(10.5f, 1.75f);

    private void Awake() => RefreshCollisionFromScene(true);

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
        Vector2 g = LocalToGrid(localPos);
        _dynamicObstacle = new TileMapLiveSync25D.GridRect(g.x - halfW, g.x + halfW, g.y - halfH, g.y + halfH);
    }

    public void ClearDynamicObstacle()
    {
        _dynamicObstacle = null;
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
            case MapPreset.Neighborhood: mapWidth = 20; mapHeight = 11; break;
            case MapPreset.Park: mapWidth = 22; mapHeight = 13; break;
            default: mapWidth = 20; mapHeight = 10; break;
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
                if (gy >= 9) return PickRoad(gx, gy, 10, new[] { 4, 17 });
                bool path = (gx >= 9 && gx <= 12) || (gy >= 4 && gy <= 5) || Vector2.Distance(new Vector2(gx, gy), new Vector2(10.5f, 4.5f)) <= 3.1f;
                if (path && floorParkPath != null) return floorParkPath;
                return (gx + gy) % 2 == 0 ? floorGrass0 : floorGrass1;
            case MapPreset.Neighborhood:
                if (gy <= 5) return gy == 5 ? floorTactile : (((gx + gy) % 2 == 0 || floorSidewalkAlt == null) ? floorSidewalk : floorSidewalkAlt);
                return PickRoad(gx, gy, 8, new[] { 3, 15 });
            default: // Street, GymStreet, EastStreet
                if (gy <= 4) return gy == 4 ? floorTactile : (((gx + gy) % 2 == 0 || floorSidewalkAlt == null) ? floorSidewalk : floorSidewalkAlt);
                return PickRoad(gx, gy, 7, new[] { 4, 15 });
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

    private void PlaceFacadeRow(Transform walls, Sprite[] facades)
    {
        // Exact 10-module span covering [-0.5 .. 19.5] aligned cleanly behind the sidewalk!
        float[] xs = { 0.5f, 2.5f, 4.5f, 6.5f, 8.5f, 10.5f, 12.5f, 14.5f, 16.5f, 18.5f };
        for (int i = 0; i < xs.Length; i++)
        {
            Sprite s = (facades != null && i < facades.Length && facades[i] != null) ? facades[i] : wallPlainSW;
            PlaceWall($"Facade_{i}", walls, s, xs[i], -0.45f, -32 + i);
        }
    }

    private void BuildStreet(Transform decor, Transform walls, Transform props)
    {
        PlaceFacadeRow(walls, new[]
        {
            bldgCafeSW, bldgAptSW, bldgAptSW, bldgCafeSW, bldgLobbySW,
            bldgAptSW, bldgBikeShopSW != null ? bldgBikeShopSW : bldgCafeSW, bldgAptSW, bldgAptSW, bldgCafeSW
        });

        PlaceProp("GuardBooth", props, propGuardBooth, 5.0f, 1.3f, 0.96f, false);
        PlaceProp("Vending_1", props, propVending, 6.5f, 1.2f, 0.94f, false);
        PlaceProp("Scooter_1", props, propScooter, 1.5f, 1.4f, 0.98f, false);
        PlaceProp("Scooter_2", props, propScooter, 2.8f, 1.4f, 0.98f, false);
        PlaceProp("Scooter_3", props, propScooter, 10.9f, 1.4f, 0.98f, false);
        PlaceProp("Scooter_4", props, propScooter, 14.1f, 1.4f, 0.98f, false);
        // Street's TeaStall uses authentic AI iced-coffee table set!
        PlaceProp("TeaStall", props, propCafeSet != null ? propCafeSet : propTeaStall, 3.6f, 3.2f, 0.96f, false);
        PlaceProp("CafeSet_1", props, propCafeSet, 7.3f, 2.85f, 0.94f, false);
        PlaceProp("MenuStand_1", props, propMenuStand, 7.3f, 1.95f, 0.92f, false);
        PlaceProp("BobaCart", props, propBobaCart, 14.9f, 3.05f, 0.94f, false);
        PlaceProp("BusStop", props, propBusStop, 17.2f, 2.35f, 0.96f, false);
        PlaceProp("FlowerBed_1", props, propFlowerBed, 2.1f, 3.8f, 0.96f, false);
        PlaceProp("FlowerBed_2", props, propFlowerBed, 12.4f, 3.85f, 0.96f, false);
        PlaceProp("Tree_1", props, propCityTree, 0.95f, 3.7f, 0.98f, false);
        PlaceProp("Tree_2", props, propCityTree, 5.8f, 3.8f, 0.96f, false);
        PlaceProp("Tree_3", props, propCityTree, 18.2f, 3.8f, 0.98f, false);
        PlaceProp("Trash_1", props, propTrashGreen, 4.7f, 3.85f, 0.92f, false);
        PlaceProp("Trash_2", props, propTrashGreen, 16.5f, 3.85f, 0.92f, false);
        PlaceProp("Lamp_1", props, propCityLamp, 4.1f, 4.25f, 0.96f, false);
        PlaceProp("Lamp_2", props, propCityLamp, 10.6f, 4.25f, 0.96f, false);
        PlaceProp("Lamp_3", props, propCityLamp, 16.0f, 4.25f, 0.96f, false);
        PlaceProp("TrafficLight_1", props, propTrafficLight, 4.4f, 4.45f, 0.96f, false);
        PlaceProp("TrafficLight_2", props, propTrafficLight, 15.4f, 4.45f, 0.96f, false);
        PlaceProp("ElectricPole_1", props, propElectricPole, 0.3f, 4.25f, 0.98f, false);
        PlaceProp("ElectricPole_2", props, propElectricPole, 19.2f, 4.35f, 0.98f, false);
    }

    private void BuildNeighborhood(Transform decor, Transform walls, Transform props)
    {
        // Flush 10-module facades: Gold Shop centered at gx=4.5 & Grocery Store centered at gx=12.5
        bool hasNewFacades = bldgGoldSW != null && bldgStoreSW != null;
        PlaceFacadeRow(walls, new[]
        {
            bldgAptSW, bldgCafeSW, bldgGoldSW, bldgCafeSW, bldgAptSW,
            bldgAptSW, bldgStoreSW, bldgCafeSW, bldgAptSW, bldgAptSW
        });
        if (!hasNewFacades)
        {
            PlaceWall("GoldAwning", walls, awningGoldSW, 4.5f, 0.25f, 650);
            if (awningBlueSE != null)
            {
                Vector2 gp = GridToLocal(12.5f, 0.25f) + new Vector2(0f, 0.72f);
                CreateSprite("GroceryAwning", walls, awningBlueSE, gp, 1f, 650, false);
            }
        }

        // Sagiri patrol lane occupies y=3.6..5.0, x=3.2..16.0 -> keep that band 100% clear!
        PlaceProp("GrocerySnackRack", props, propRedSnackRack, 14.0f, 1.15f, 0.94f, false);
        PlaceProp("Vending_1", props, propVending, 11.0f, 1.15f, 0.94f, false);
        PlaceProp("BobaCart", props, propBobaCart, 2.8f, 1.65f, 0.94f, false);
        PlaceProp("CafeSet_1", props, propCafeSet, 6.9f, 1.85f, 0.94f, false);
        PlaceProp("CafeSet_2", props, propCafeSet, 15.8f, 2.25f, 0.94f, false);
        PlaceProp("MenuStand_1", props, propMenuStand, 7.9f, 1.65f, 0.92f, false);
        PlaceProp("Bench_1", props, propBench, 9.0f, 1.85f, 0.92f, false);
        PlaceProp("Trash_1", props, propTrashGreen, 10.3f, 1.35f, 0.92f, false);
        PlaceProp("Tree_L", props, propCityTree, 1.0f, 2.15f, 0.96f, false);
        PlaceProp("Tree_M", props, propCityTree, 9.8f, 2.25f, 0.94f, false);
        PlaceProp("Tree_R", props, propCityTree, 18.2f, 2.15f, 0.96f, false);
        PlaceProp("Scooter_1", props, propScooter, 1.2f, 1.35f, 0.96f, false);
        PlaceProp("Scooter_2", props, propScooter, 17.2f, 1.45f, 0.96f, false);
        PlaceProp("Scooter_3", props, propScooter, 18.5f, 1.45f, 0.96f, false);
        PlaceProp("FlowerBed_1", props, propFlowerBed, 1.3f, 3.8f, 0.96f, false);
        PlaceProp("FlowerBed_2", props, propFlowerBed, 18.2f, 3.8f, 0.96f, false);
        PlaceProp("BusStop", props, propBusStop, 17.3f, 5.2f, 0.95f, false);
        PlaceProp("Lamp_1", props, propCityLamp, 5.8f, 5.55f, 0.96f, false);
        PlaceProp("Lamp_2", props, propCityLamp, 13.2f, 5.55f, 0.96f, false);
        PlaceProp("TrafficLight_1", props, propTrafficLight, 3.2f, 5.55f, 0.96f, false);
        PlaceProp("TrafficLight_2", props, propTrafficLight, 15.1f, 5.55f, 0.96f, false);
        PlaceProp("ElectricPole_1", props, propElectricPole, 0.3f, 5.55f, 0.98f, false);
        PlaceProp("ElectricPole_2", props, propElectricPole, 19.2f, 5.55f, 0.98f, false);
    }

    private void BuildGymStreet(Transform decor, Transform walls, Transform props)
    {
        PlaceFacadeRow(walls, new[]
        {
            bldgAptSW, bldgCafeSW, bldgAptSW, bldgCafeSW, bldgGymSW,
            bldgHospitalSW != null ? bldgHospitalSW : bldgAptSW, bldgCafeSW, bldgAptSW, bldgAptSW, bldgCafeSW
        });

        PlaceProp("Vending_1", props, propVending, 6.7f, 1.2f, 0.94f, false);
        PlaceProp("TeaStall", props, propTeaStall, 3.8f, 2.9f, 0.94f, false);
        PlaceProp("CafeSet_1", props, propCafeSet, 5.4f, 2.4f, 0.94f, false);
        PlaceProp("MenuStand_1", props, propMenuStand, 6.2f, 1.9f, 0.92f, false);
        PlaceProp("BobaCart", props, propBobaCart, 14.9f, 2.95f, 0.94f, false);
        PlaceProp("Bench_1", props, propBench, 13.5f, 1.45f, 0.92f, false);
        PlaceProp("Scooter_1", props, propScooter, 1.5f, 1.4f, 0.96f, false);
        PlaceProp("Scooter_2", props, propScooter, 2.8f, 1.4f, 0.96f, false);
        PlaceProp("Scooter_3", props, propScooter, 16.4f, 1.4f, 0.96f, false);
        PlaceProp("Scooter_4", props, propScooter, 17.7f, 1.4f, 0.96f, false);
        PlaceProp("FlowerBed_1", props, propFlowerBed, 2.4f, 3.8f, 0.96f, false);
        PlaceProp("FlowerBed_2", props, propFlowerBed, 12.8f, 3.85f, 0.96f, false);
        PlaceProp("Tree_L", props, propCityTree, 0.95f, 3.7f, 0.98f, false);
        PlaceProp("Tree_R", props, propCityTree, 18.2f, 3.7f, 0.98f, false);
        PlaceProp("Trash_1", props, propTrashGreen, 11.4f, 3.85f, 0.92f, false);
        PlaceProp("Lamp_1", props, propCityLamp, 5.6f, 4.25f, 0.96f, false);
        PlaceProp("Lamp_2", props, propCityLamp, 14.2f, 4.25f, 0.96f, false);
        PlaceProp("TrafficLight_1", props, propTrafficLight, 4.4f, 4.45f, 0.96f, false);
        PlaceProp("TrafficLight_2", props, propTrafficLight, 15.4f, 4.45f, 0.96f, false);
        PlaceProp("ElectricPole_1", props, propElectricPole, 0.3f, 4.25f, 0.98f, false);
        PlaceProp("ElectricPole_2", props, propElectricPole, 19.2f, 4.35f, 0.98f, false);
    }

    private void BuildPark(Transform decor, Transform walls, Transform props)
    {
        Sprite pBench = propParkBench != null ? propParkBench : propBench;

        // Iconic central water fountain plaza!
        PlaceProp("ParkFountain", props, propFountain, 10.5f, 4.5f, 1.02f, false);
        // West Vietnamese octagonal gazebo & East serene lotus pond!
        if (propGazebo != null) PlaceProp("ParkGazebo", props, propGazebo, 4.2f, 3.6f, 0.98f, false);
        if (propLotusPond != null) PlaceProp("ParkLotusPond", props, propLotusPond, 16.6f, 4.8f, 0.98f, false);
        // Outdoor park fitness pull-up & exercise bars
        if (propFitness != null) PlaceProp("ParkFitness", props, propFitness, 13.8f, 1.95f, 0.94f, false);

        PlaceProp("Bench_W", props, pBench, 6.8f, 4.5f, 0.92f, false);
        PlaceProp("Bench_E", props, pBench, 13.8f, 4.5f, 0.92f, true);
        PlaceProp("Bench_S1", props, pBench, 7.6f, 7.6f, 0.92f, false);
        PlaceProp("Bench_S2", props, pBench, 13.4f, 7.6f, 0.92f, false);

        // Lush park trees, tall canopy trees, bougainvillea, flowering hedges & flower beds!
        Vector2[] trees =
        {
            new Vector2(1.4f, 1.6f), new Vector2(6.8f, 1.3f), new Vector2(16.6f, 1.3f), new Vector2(19.9f, 1.8f),
            new Vector2(1.6f, 6.2f), new Vector2(19.6f, 6.6f), new Vector2(4.4f, 8.1f), new Vector2(18.0f, 8.1f)
        };
        for (int i = 0; i < trees.Length; i++)
            PlaceProp($"ParkTree_{i + 1}", props, propCityTree, trees[i].x, trees[i].y, 0.96f, false);
        PlaceProp("TallTree_N", props, propTallTree, 10.5f, 1.1f, 0.96f, false);
        PlaceProp("Boug_W", props, propBougainvillea, 2.2f, 4.2f, 0.96f, false);
        PlaceProp("Boug_E", props, propBougainvillea, 19.3f, 4.2f, 0.96f, false);
        if (propParkHedge != null)
        {
            PlaceProp("Hedge_N1", props, propParkHedge, 8.6f, 1.55f, 0.94f, false);
            PlaceProp("Hedge_N2", props, propParkHedge, 12.1f, 1.55f, 0.94f, false);
            PlaceProp("Hedge_S1", props, propParkHedge, 5.4f, 6.3f, 0.94f, false);
        }
        PlaceProp("FlowerBed_1", props, propFlowerBed, 8.2f, 2.75f, 0.94f, false);
        PlaceProp("FlowerBed_2", props, propFlowerBed, 12.8f, 2.75f, 0.94f, false);
        PlaceProp("FlowerBed_3", props, propFlowerBed, 7.8f, 6.2f, 0.94f, false);
        PlaceProp("FlowerBed_4", props, propFlowerBed, 13.2f, 6.2f, 0.94f, false);
        PlaceProp("PotCluster_1", props, propPotCluster, 9.1f, 7.4f, 0.90f, false);
        PlaceProp("PotCluster_2", props, propPotCluster, 11.9f, 7.4f, 0.90f, false);

        Vector2[] bushes =
        {
            new Vector2(3.4f, 1.6f), new Vector2(14.8f, 3.0f),
            new Vector2(3.4f, 6.8f), new Vector2(17.6f, 6.6f)
        };
        for (int i = 0; i < bushes.Length; i++)
            PlaceProp($"Bush_{i + 1}", props, propBush, bushes[i].x, bushes[i].y, 0.94f, false);

        PlaceProp("Lamp_1", props, propCityLamp, 8.4f, 6.8f, 0.96f, false);
        PlaceProp("Lamp_2", props, propCityLamp, 12.6f, 6.8f, 0.96f, false);
        PlaceProp("Lamp_3", props, propCityLamp, 5.8f, 8.35f, 0.96f, false);
        PlaceProp("Lamp_4", props, propCityLamp, 14.8f, 8.35f, 0.96f, false);
        PlaceProp("Trash_1", props, propTrashGreen, 11.8f, 8.4f, 0.90f, false);
        PlaceProp("Vending_1", props, propVending, 18.6f, 2.5f, 0.94f, false);
        PlaceProp("BobaCart", props, propBobaCart, 15.8f, 7.45f, 0.94f, false);
        PlaceProp("MenuStand_1", props, propMenuStand, 14.6f, 7.45f, 0.92f, false);
        PlaceProp("CafeSet_1", props, propCafeSet, 17.3f, 7.35f, 0.92f, false);
        PlaceProp("BusStop", props, propBusStop, 2.3f, 8.2f, 0.95f, false);
        PlaceProp("TrafficLight_1", props, propTrafficLight, 4.4f, 8.65f, 0.96f, false);
        PlaceProp("TrafficLight_2", props, propTrafficLight, 17.4f, 8.65f, 0.96f, false);
    }

    private void BuildEastStreet(Transform decor, Transform walls, Transform props)
    {
        PlaceFacadeRow(walls, new[]
        {
            bldgCafeSW, bldgAptSW, bldgOfficeSW, bldgOfficeSW, bldgLobbySW,
            bldgNightclubSW != null ? bldgNightclubSW : bldgOfficeSW, bldgOfficeSW, bldgCafeSW, bldgAptSW, bldgCafeSW
        });

        PlaceProp("BusStop", props, propBusStop, 2.8f, 2.5f, 0.96f, false);
        PlaceProp("Scooter_1", props, propScooter, 4.6f, 1.4f, 0.96f, false);
        PlaceProp("Scooter_2", props, propScooter, 5.9f, 1.4f, 0.96f, false);
        PlaceProp("Vending_1", props, propVending, 12.2f, 1.2f, 0.94f, false);
        PlaceProp("Bench_1", props, propBench, 13.7f, 1.4f, 0.92f, false);
        PlaceProp("MenuStand_1", props, propMenuStand, 14.6f, 2.1f, 0.92f, false);
        PlaceProp("CafeSet_1", props, propCafeSet, 15.6f, 2.5f, 0.94f, false);
        PlaceProp("Scooter_3", props, propScooter, 16.9f, 1.4f, 0.96f, false);
        PlaceProp("Scooter_4", props, propScooter, 18.2f, 1.4f, 0.96f, false);
        PlaceProp("FlowerBed_1", props, propFlowerBed, 6.2f, 3.8f, 0.96f, false);
        PlaceProp("FlowerBed_2", props, propFlowerBed, 12.0f, 3.8f, 0.96f, false);
        PlaceProp("Tree_L", props, propCityTree, 0.95f, 3.7f, 0.98f, false);
        PlaceProp("Tree_R", props, propCityTree, 18.1f, 3.7f, 0.98f, false);
        PlaceProp("Trash_1", props, propTrashGreen, 13.6f, 3.85f, 0.92f, false);
        PlaceProp("Lamp_1", props, propCityLamp, 5.4f, 4.25f, 0.96f, false);
        PlaceProp("Lamp_2", props, propCityLamp, 14.4f, 4.25f, 0.96f, false);
        PlaceProp("TrafficLight_1", props, propTrafficLight, 4.4f, 4.45f, 0.96f, false);
        PlaceProp("TrafficLight_2", props, propTrafficLight, 15.4f, 4.45f, 0.96f, false);
        PlaceProp("ElectricPole_1", props, propElectricPole, 0.3f, 4.25f, 0.98f, false);
        PlaceProp("ElectricPole_2", props, propElectricPole, 19.2f, 4.35f, 0.98f, false);
    }

    public void RefreshCollisionFromScene(bool syncVisuals = true)
    {
        _obstacles.Clear();
        Transform propsRoot = transform.Find(GeneratedContainerName + "/Props");
        bool synced = TileMapLiveSync25D.CollectLiveProps(
            propsRoot, LocalToGrid, ResolvePropSpec, _obstacles, sortScale, syncVisuals);
        if (!synced)
        {
            AddFallbackObstacles();
        }
        _collisionBuilt = true;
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
        if (baseName.StartsWith("Tree_E")) return TileMapLiveSync25D.PropSpec.Solid(0.48f, 0.48f, 0.96f);

        // Rooftop props
        if (baseName.StartsWith("WaterTank")) return TileMapLiveSync25D.PropSpec.Solid(0.85f, 0.68f, 0.96f);
        if (baseName.StartsWith("SolarHeater")) return TileMapLiveSync25D.PropSpec.Solid(0.85f, 0.80f, 0.94f);
        if (baseName.StartsWith("AC_")) return TileMapLiveSync25D.PropSpec.Solid(0.58f, 0.52f, 0.95f);
        if (baseName.StartsWith("DryingRack")) return TileMapLiveSync25D.PropSpec.Solid(0.68f, 0.62f, 0.94f);
        if (baseName.StartsWith("Trellis_L") || baseName.StartsWith("Trellis_R"))
            return TileMapLiveSync25D.PropSpec.Solid(0.50f, 0.95f, 0.96f);
        if (baseName.StartsWith("Trellis_"))
            return TileMapLiveSync25D.PropSpec.Solid(0.88f, 0.45f, 0.96f);
        if (baseName.StartsWith("TallTree")) return TileMapLiveSync25D.PropSpec.Solid(0.58f, 0.58f, 0.98f);
        if (baseName.StartsWith("Boug_")) return TileMapLiveSync25D.PropSpec.Solid(0.52f, 0.50f, 0.96f);
        if (baseName.StartsWith("Citrus_")) return TileMapLiveSync25D.PropSpec.Solid(0.48f, 0.48f, 0.98f);
        if (baseName.StartsWith("VegBox")) return TileMapLiveSync25D.PropSpec.Solid(0.72f, 0.58f, 0.96f);

        // Streets, Neighborhood & Park props
        if (baseName.StartsWith("GuardBooth")) return TileMapLiveSync25D.PropSpec.Solid(0.68f, 0.68f, 0.96f);
        if (baseName.StartsWith("Vending")) return TileMapLiveSync25D.PropSpec.Solid(0.52f, 0.52f, 0.94f);
        if (baseName.StartsWith("Scooter")) return TileMapLiveSync25D.PropSpec.Solid(0.58f, 0.52f, 0.96f);
        if (baseName.StartsWith("TeaStall")) return TileMapLiveSync25D.PropSpec.Solid(0.80f, 0.64f, 0.96f);
        if (baseName.StartsWith("CafeSet")) return TileMapLiveSync25D.PropSpec.Solid(0.65f, 0.52f, 0.94f);
        if (baseName.StartsWith("BobaCart")) return TileMapLiveSync25D.PropSpec.Solid(0.68f, 0.58f, 0.94f);
        if (baseName.StartsWith("BusStop")) return TileMapLiveSync25D.PropSpec.Solid(0.95f, 0.58f, 0.95f);
        if (baseName.StartsWith("FlowerBed")) return TileMapLiveSync25D.PropSpec.Solid(0.68f, 0.42f, 0.96f);
        if (baseName.StartsWith("GrocerySnackRack")) return TileMapLiveSync25D.PropSpec.Solid(0.52f, 0.48f, 0.94f);
        if (baseName.StartsWith("Bench")) return TileMapLiveSync25D.PropSpec.Solid(0.65f, 0.45f, 0.92f);
        if (baseName.StartsWith("Hedge")) return TileMapLiveSync25D.PropSpec.Solid(0.72f, 0.44f, 0.94f);
        if (baseName.StartsWith("ParkFountain")) return TileMapLiveSync25D.PropSpec.Solid(1.28f, 1.08f, 1.02f);
        if (baseName.StartsWith("ParkGazebo")) return TileMapLiveSync25D.PropSpec.Solid(1.18f, 1.08f, 0.98f);
        if (baseName.StartsWith("ParkLotusPond")) return TileMapLiveSync25D.PropSpec.Solid(1.35f, 0.92f, 0.98f);
        if (baseName.StartsWith("ParkFitness")) return TileMapLiveSync25D.PropSpec.Solid(0.78f, 0.58f, 0.94f);
        if (baseName.StartsWith("ParkTree") || baseName.StartsWith("Tree_"))
            return TileMapLiveSync25D.PropSpec.Solid(0.58f, 0.56f, 0.96f);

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
        if (g.x < -0.1f || g.x > mapWidth - 0.85f || g.y < -0.05f || g.y > mapHeight - 0.75f)
            return false;
        for (int i = 0; i < _obstacles.Count; i++)
            if (_obstacles[i].Contains(g.x, g.y)) return false;
        if (_dynamicObstacle.HasValue && _dynamicObstacle.Value.Contains(g.x, g.y))
            return false;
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
