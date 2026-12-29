using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds the main character's apartment using the exact same modular 2:1 dimetric
/// isometric tilemap architecture as FantasiaForestMap25D and FantasiaCaveMap25D:
/// painter-ordered floor tiles, seam-aligned 2-tile wall modules, Y-depth-sorted
/// furniture/props, and single-source-of-truth grid collision & interaction anchors.
/// </summary>
[DisallowMultipleComponent]
public class MainHouseMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Map Size (Isometric Grid)")]
    [SerializeField, Min(8)] private int mapWidth = 16;
    [SerializeField, Min(8)] private int mapHeight = 10;

    [Header("Tile Spacing (Local Units, Exact 2:1 Isometric)")]
    [SerializeField] private float tileStepX = 1.26f;
    [SerializeField] private float tileStepY = 0.63f;
    [SerializeField] private float sortScale = 100f;

    [Header("Material")]
    [SerializeField] private Material spriteMaterial;

    [Header("Floor Tiles (128x80 RGBA, 126x63 Top Diamond)")]
    [SerializeField] private Sprite floorLiving0;
    [SerializeField] private Sprite floorLiving1;
    [SerializeField] private Sprite floorWood0;
    [SerializeField] private Sprite floorWood1;
    [SerializeField] private Sprite floorStudy0;
    [SerializeField] private Sprite floorKitchen0;
    [SerializeField] private Sprite floorBath0;
    [SerializeField] private Sprite floorBalcony0;

    [Header("Wall Modules (2-Tile Span = 126x63 Front Face)")]
    [SerializeField] private Sprite wallPlainSE;
    [SerializeField] private Sprite wallPlainSW;
    [SerializeField] private Sprite wallDoorSE;
    [SerializeField] private Sprite wallWindowSW;
    [SerializeField] private Sprite wallWindowSE;
    [SerializeField] private Sprite wallBathSW;
    [SerializeField] private Sprite wallBathSE;
    [SerializeField] private Sprite wallLowSE;
    [SerializeField] private Sprite wallLowSW;
    [SerializeField] private Sprite wallGlassDoorSE;
    [SerializeField] private Sprite railingSE;
    [SerializeField] private Sprite railingSW;

    [Header("Furniture & Decor Props")]
    [SerializeField] private Sprite propSofa;
    [SerializeField] private Sprite propCoffeeTable;
    [SerializeField] private Sprite propTvStand;
    [SerializeField] private Sprite propFan;
    [SerializeField] private Sprite propShoeRack;
    [SerializeField] private Sprite propKitchenCounter;
    [SerializeField] private Sprite propFridge;
    [SerializeField] private Sprite propDiningTable;
    [SerializeField] private Sprite propBed;
    [SerializeField] private Sprite propNightstand;
    [SerializeField] private Sprite propWardrobe;
    [SerializeField] private Sprite propClothesRack;
    [SerializeField] private Sprite propDevDesk;
    [SerializeField] private Sprite propOfficeChair;
    [SerializeField] private Sprite propBoxes;
    [SerializeField] private Sprite propPlantMonstera;
    [SerializeField] private Sprite propToilet;
    [SerializeField] private Sprite propSinkMirror;
    [SerializeField] private Sprite propShower;
    [SerializeField] private Sprite propWashingMachine;
    [SerializeField] private Sprite propDryingRack;
    [SerializeField] private Sprite propPlanterBox;
    [SerializeField] private Sprite propRug;
    [SerializeField] private Sprite propDoormat;

    private const string GeneratedContainerName = "GeneratedHouse";

    // Tight furniture footprints & interior wall segments synced from live scene Transforms
    private readonly List<TileMapLiveSync25D.GridRect> _obstacles = new List<TileMapLiveSync25D.GridRect>();
    private readonly List<TileMapLiveSync25D.WallSegment> _wallSegments = new List<TileMapLiveSync25D.WallSegment>();
    private bool _collisionBuilt;
    private bool _hasBalconyDoorOverride;
    private Vector2 _balconyDoorGrid;
    private Transform _cachedWardrobeTransform;
    private Transform _cachedFridgeTransform;
    private Transform _cachedFrontDoorTransform;
    private Transform _cachedCoffeeTableTransform;

    // Interaction anchors in local plane space (single source of truth, synced to live moved props!)
    public Vector2 FrontDoorLocalPosition
    {
        get
        {
            if (_cachedFrontDoorTransform == null)
                _cachedFrontDoorTransform = transform.Find(GeneratedContainerName + "/Walls/Wall_FrontDoor");
            if (_cachedFrontDoorTransform != null)
            {
                Vector2 g = LocalToGrid(new Vector2(_cachedFrontDoorTransform.localPosition.x, _cachedFrontDoorTransform.localPosition.y));
                return GridToLocal(g.x + 0.55f, g.y);
            }
            return GridToLocal(0.05f, 6.5f);
        }
    }
    public Vector2 FrontDoorSpawnLocalPosition => GridToLocal(0.85f, 6.20f);
    public Vector2 WardrobeLocalPosition
    {
        get
        {
            if (_cachedWardrobeTransform == null)
                _cachedWardrobeTransform = transform.Find(GeneratedContainerName + "/Props/Wardrobe");
            if (_cachedWardrobeTransform != null)
                return new Vector2(_cachedWardrobeTransform.localPosition.x, _cachedWardrobeTransform.localPosition.y);
            return GridToLocal(10.05f, 0.50f);
        }
    }
    public Vector2 FridgeLocalPosition
    {
        get
        {
            if (_cachedFridgeTransform == null)
                _cachedFridgeTransform = transform.Find(GeneratedContainerName + "/Props/Fridge");
            if (_cachedFridgeTransform != null)
                return new Vector2(_cachedFridgeTransform.localPosition.x, _cachedFridgeTransform.localPosition.y);
            return GridToLocal(0.55f, 0.45f);
        }
    }
    public Vector2 KnifePickupLocalPosition
    {
        get
        {
            if (_cachedCoffeeTableTransform == null)
                _cachedCoffeeTableTransform = transform.Find(GeneratedContainerName + "/Props/CoffeeTable");
            if (_cachedCoffeeTableTransform != null)
                return new Vector2(_cachedCoffeeTableTransform.localPosition.x, _cachedCoffeeTableTransform.localPosition.y) + new Vector2(0f, 0.30f);
            return GridToLocal(3.25f, 7.95f) + new Vector2(0f, 0.30f);
        }
    }

    private void Awake()
    {
        RefreshCollisionFromScene(true);
    }

    public Vector2 GridToLocal(float gx, float gy)
    {
        float cx = gx - mapWidth * 0.5f;
        float cy = gy - mapHeight * 0.5f;
        float x = (cx - cy) * (tileStepX * 0.5f);
        float y = -(cx + cy) * (tileStepY * 0.5f);
        return new Vector2(x, y);
    }

    public Vector2 LocalToGrid(Vector2 localPos)
    {
        float cx = (localPos.x / (tileStepX * 0.5f) - localPos.y / (tileStepY * 0.5f)) * 0.5f;
        float cy = (-localPos.x / (tileStepX * 0.5f) - localPos.y / (tileStepY * 0.5f)) * 0.5f;
        return new Vector2(cx + mapWidth * 0.5f, cy + mapHeight * 0.5f);
    }

    public void BuildHouse()
    {
        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        if (floorLiving0 == null)
        {
            Debug.LogWarning("[MainHouseMap25D] Missing floorLiving0; cannot build house.");
            return;
        }

        GameObject root = new GameObject(GeneratedContainerName);
        root.transform.SetParent(transform, false);

        GameObject terrainGroup = new GameObject("Terrain");
        terrainGroup.transform.SetParent(root.transform, false);

        GameObject decorGroup = new GameObject("FloorDecor");
        decorGroup.transform.SetParent(root.transform, false);

        GameObject wallsGroup = new GameObject("Walls");
        wallsGroup.transform.SetParent(root.transform, false);

        GameObject propsGroup = new GameObject("Props");
        propsGroup.transform.SetParent(root.transform, false);

        // 1. Lay all floor tiles in isometric painter's order (gx + gy ascending)
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int startX = Mathf.Max(0, sum - (mapHeight - 1));
            int endX = Mathf.Min(mapWidth - 1, sum);
            for (int gx = startX; gx <= endX; gx++)
            {
                int gy = sum - gx;
                Sprite s = PickRoomFloor(gx, gy);
                if (s == null) continue;
                CreateSpriteObject($"T_{gx}_{gy}", terrainGroup.transform, s, GridToLocal(gx, gy), 1f, -20000 + sum * 2, false);
            }
        }

        // 2. Flat floor rugs / doormat (above floor tiles, well below player/furniture)
        CreateSpriteObject("Decor_Doormat", decorGroup.transform, propDoormat, GridToLocal(0.20f, 6.50f), 0.88f, -15000, false);
        CreateSpriteObject("Decor_LivingRug", decorGroup.transform, propRug, GridToLocal(3.25f, 7.95f), 1.02f, -14990, false);

        // 3. Outer Back-Left Wall (gx = -0.5, facing SE, gy = -0.5..9.5)
        PlaceWall("Wall_BackL_0", wallsGroup.transform, wallPlainSE, -0.5f, 0.5f, -24);
        PlaceWall("Wall_BackL_Win", wallsGroup.transform, wallWindowSE, -0.5f, 2.5f, -24);
        PlaceWall("Wall_BackL_2", wallsGroup.transform, wallPlainSE, -0.5f, 4.5f, -24);
        PlaceWall("Wall_FrontDoor", wallsGroup.transform, wallDoorSE, -0.5f, 6.5f, -24);
        PlaceWall("Wall_BackL_4", wallsGroup.transform, wallPlainSE, -0.5f, 8.5f, -24);

        // 4. Outer Back-Right Wall (gy = -0.5, facing SW, gx = -0.5..15.5)
        PlaceWall("Wall_BackR_0", wallsGroup.transform, wallPlainSW, 0.5f, -0.5f, -24);
        PlaceWall("Wall_Kitchen_Win", wallsGroup.transform, wallWindowSW, 2.5f, -0.5f, -24);
        PlaceWall("Wall_BackR_2", wallsGroup.transform, wallPlainSW, 4.5f, -0.5f, -24);
        PlaceWall("Wall_BackR_3", wallsGroup.transform, wallPlainSW, 6.5f, -0.5f, -24);
        PlaceWall("Wall_Bedroom_Win", wallsGroup.transform, wallWindowSW, 8.5f, -0.5f, -24);
        PlaceWall("Wall_BackR_5", wallsGroup.transform, wallPlainSW, 10.5f, -0.5f, -24);
        PlaceWall("Wall_Bath_0", wallsGroup.transform, wallBathSW, 12.5f, -0.5f, -24);
        PlaceWall("Wall_Bath_1", wallsGroup.transform, wallBathSW, 14.5f, -0.5f, -24);

        // 5. Interior Cutaway Divider Walls (with wide 2+ tile doorways!)
        // Kitchen <-> Living (gy = 3.5, open doorway gx = 1.5..3.5)
        PlaceWall("Div_KL_0", wallsGroup.transform, wallLowSW, 0.5f, 3.5f, -5);
        PlaceWall("Div_KL_1", wallsGroup.transform, wallLowSW, 4.5f, 3.5f, -5);

        // Left rooms <-> Center rooms (gx = 5.5, open doors gy = 1.5..3.5 and gy = 5.5..7.5)
        PlaceWall("Div_LC_0", wallsGroup.transform, wallLowSE, 5.5f, 0.5f, -5);
        PlaceWall("Div_LC_1", wallsGroup.transform, wallLowSE, 5.5f, 4.5f, -5);
        PlaceWall("Div_LC_2", wallsGroup.transform, wallLowSE, 5.5f, 8.5f, -5);

        // Bedroom <-> Study (gy = 4.5, wide open entry gx = 5.5..9.5)
        PlaceWall("Div_BS_0", wallsGroup.transform, wallLowSW, 10.5f, 4.5f, -5);

        // Center rooms <-> Bathroom & Balcony (gx = 11.5)
        PlaceWall("Wall_Bath_Div", wallsGroup.transform, wallBathSE, 11.5f, 0.5f, -18);
        PlaceWall("Div_Balc_0", wallsGroup.transform, wallLowSE, 11.5f, 5.5f, -5);
        PlaceWall("Div_Balc_1", wallsGroup.transform, wallLowSE, 11.5f, 6.5f, -5);
        PlaceWall("Door_Balcony_Glass", wallsGroup.transform, wallGlassDoorSE, 11.5f, 8.5f, -8);

        // Bathroom <-> Balcony (gy = 4.5)
        PlaceWall("Div_BB_0", wallsGroup.transform, wallLowSW, 12.5f, 4.5f, -5);
        PlaceWall("Div_BB_1", wallsGroup.transform, wallLowSW, 14.5f, 4.5f, -5);

        // 6. Outer Balcony Railings (flush corner at 15.5, 9.5)
        PlaceWall("Rail_SE_0", wallsGroup.transform, railingSE, 15.5f, 5.5f, 10);
        PlaceWall("Rail_SE_1", wallsGroup.transform, railingSE, 15.5f, 6.5f, 10);
        PlaceWall("Rail_SE_2", wallsGroup.transform, railingSE, 15.5f, 8.5f, 10);
        PlaceWall("Rail_SW_0", wallsGroup.transform, railingSW, 12.5f, 9.5f, 10);
        PlaceWall("Rail_SW_1", wallsGroup.transform, railingSW, 14.5f, 9.5f, 10);

        // 7. Furniture & Props (Y-depth-sorted, aligned flush to walls & railings!)
        // Kitchen & Dining
        PlaceProp("Fridge", propsGroup.transform, propFridge, 0.55f, 0.45f, 0.90f, false);
        PlaceProp("KitchenCounter", propsGroup.transform, propKitchenCounter, 2.55f, 0.55f, 0.96f, true);
        PlaceProp("DiningTable", propsGroup.transform, propDiningTable, 3.55f, 2.45f, 0.94f, false);
        PlaceProp("KitchenBoxes", propsGroup.transform, propBoxes, 0.55f, 2.15f, 0.78f, false);

        // Living Room & Entry (Sofa -> CoffeeTable -> TVStand aligned on gy = 7.95)
        PlaceProp("ShoeRack", propsGroup.transform, propShoeRack, 0.15f, 8.50f, 0.90f, false);
        PlaceProp("LivingPlant", propsGroup.transform, propPlantMonstera, 4.55f, 4.65f, 0.88f, false);
        PlaceProp("StandingFan", propsGroup.transform, propFan, 1.15f, 4.65f, 0.92f, false);
        PlaceProp("Sofa", propsGroup.transform, propSofa, 1.90f, 7.95f, 0.96f, false);
        PlaceProp("CoffeeTable", propsGroup.transform, propCoffeeTable, 3.25f, 7.95f, 0.95f, false);
        PlaceProp("TVStand", propsGroup.transform, propTvStand, 4.60f, 7.95f, 0.94f, false);

        // Bedroom
        PlaceProp("Nightstand", propsGroup.transform, propNightstand, 6.65f, 1.05f, 0.90f, true);
        PlaceProp("Bed", propsGroup.transform, propBed, 8.15f, 0.90f, 0.96f, true);
        PlaceProp("Wardrobe", propsGroup.transform, propWardrobe, 10.05f, 0.50f, 0.94f, true);
        PlaceProp("ClothesRack", propsGroup.transform, propClothesRack, 10.65f, 2.85f, 0.90f, false);

        // Study / Dev Room
        PlaceProp("DevDesk", propsGroup.transform, propDevDesk, 8.20f, 6.45f, 0.98f, false);
        PlaceProp("OfficeChair", propsGroup.transform, propOfficeChair, 8.65f, 7.50f, 0.92f, false);
        PlaceProp("StudyBoxes", propsGroup.transform, propBoxes, 6.75f, 8.55f, 0.80f, false);
        PlaceProp("StudyPlant", propsGroup.transform, propPlantMonstera, 10.50f, 5.55f, 0.86f, false);

        // Bathroom (Shower tucked into NW corner, Toilet & Sink lined along tiled back wall)
        PlaceProp("Shower", propsGroup.transform, propShower, 12.20f, 0.45f, 0.92f, false);
        PlaceProp("Toilet", propsGroup.transform, propToilet, 13.65f, 0.45f, 0.92f, true);
        PlaceProp("SinkMirror", propsGroup.transform, propSinkMirror, 14.85f, 0.45f, 0.90f, true);

        // Balcony (PlanterBoxes aligned parallel to railings)
        PlaceProp("WashingMachine", propsGroup.transform, propWashingMachine, 12.55f, 5.55f, 0.92f, true);
        PlaceProp("DryingRack", propsGroup.transform, propDryingRack, 14.20f, 6.00f, 0.90f, false);
        PlaceProp("PlanterBox_1", propsGroup.transform, propPlanterBox, 13.80f, 8.95f, 0.90f, true);
        PlaceProp("PlanterBox_2", propsGroup.transform, propPlanterBox, 14.95f, 7.45f, 0.88f, false);

        RefreshCollisionFromScene(true);
    }

    public void RefreshCollisionFromScene(bool syncVisuals = true)
    {
        _obstacles.Clear();
        _wallSegments.Clear();
        _hasBalconyDoorOverride = false;
        _cachedWardrobeTransform = transform.Find(GeneratedContainerName + "/Props/Wardrobe");
        _cachedFridgeTransform = transform.Find(GeneratedContainerName + "/Props/Fridge");
        _cachedFrontDoorTransform = transform.Find(GeneratedContainerName + "/Walls/Wall_FrontDoor");
        _cachedCoffeeTableTransform = transform.Find(GeneratedContainerName + "/Props/CoffeeTable");

        Transform propsRoot = transform.Find(GeneratedContainerName + "/Props");
        Transform wallsRoot = transform.Find(GeneratedContainerName + "/Walls");

        bool syncedProps = TileMapLiveSync25D.CollectLiveProps(
            propsRoot, LocalToGrid, ResolvePropSpec, _obstacles, sortScale, syncVisuals);

        if (wallsRoot != null)
        {
            Transform balcDoor = wallsRoot.Find("Door_Balcony_Glass");
            if (balcDoor != null && balcDoor.gameObject.activeInHierarchy)
            {
                _hasBalconyDoorOverride = true;
                _balconyDoorGrid = LocalToGrid(new Vector2(balcDoor.localPosition.x, balcDoor.localPosition.y));
            }
            TileMapLiveSync25D.CollectLiveWalls(
                wallsRoot, LocalToGrid, ResolveWallSpec, _wallSegments, sortScale, syncVisuals);
        }

        if (!syncedProps)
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

    private static TileMapLiveSync25D.PropSpec ResolvePropSpec(string baseName)
    {
        if (baseName.StartsWith("Fridge")) return TileMapLiveSync25D.PropSpec.Solid(0.58f, 0.56f, 0.90f);
        if (baseName.StartsWith("KitchenCounter")) return TileMapLiveSync25D.PropSpec.Solid(1.00f, 0.62f, 0.96f);
        if (baseName.StartsWith("DiningTable")) return TileMapLiveSync25D.PropSpec.Solid(0.78f, 0.58f, 0.94f);
        if (baseName.StartsWith("KitchenBoxes") || baseName.StartsWith("StudyBoxes")) return TileMapLiveSync25D.PropSpec.Solid(0.46f, 0.46f, 0.80f);
        if (baseName.StartsWith("ShoeRack")) return TileMapLiveSync25D.PropSpec.Solid(0.42f, 0.55f, 0.94f);
        if (baseName.StartsWith("LivingPlant") || baseName.StartsWith("StudyPlant")) return TileMapLiveSync25D.PropSpec.Solid(0.44f, 0.44f, 0.88f);
        if (baseName.StartsWith("Sofa")) return TileMapLiveSync25D.PropSpec.Solid(0.84f, 0.58f, 0.96f);
        if (baseName.StartsWith("CoffeeTable")) return TileMapLiveSync25D.PropSpec.Solid(0.58f, 0.44f, 0.95f);
        if (baseName.StartsWith("TVStand")) return TileMapLiveSync25D.PropSpec.Solid(0.65f, 0.48f, 0.96f);
        if (baseName.StartsWith("StandingFan")) return TileMapLiveSync25D.PropSpec.Solid(0.35f, 0.35f, 0.92f);
        if (baseName.StartsWith("Nightstand")) return TileMapLiveSync25D.PropSpec.Solid(0.42f, 0.45f, 0.92f);
        if (baseName.StartsWith("Bed")) return TileMapLiveSync25D.PropSpec.Solid(1.08f, 0.90f, 0.98f);
        if (baseName.StartsWith("Wardrobe")) return TileMapLiveSync25D.PropSpec.Solid(0.56f, 0.56f, 0.96f);
        if (baseName.StartsWith("ClothesRack")) return TileMapLiveSync25D.PropSpec.Solid(0.50f, 0.56f, 0.92f);
        if (baseName.StartsWith("DevDesk")) return TileMapLiveSync25D.PropSpec.Solid(1.06f, 0.72f, 1.00f);
        if (baseName.StartsWith("OfficeChair")) return TileMapLiveSync25D.PropSpec.Solid(0.42f, 0.38f, 0.94f);
        if (baseName.StartsWith("Toilet")) return TileMapLiveSync25D.PropSpec.Solid(0.48f, 0.48f, 0.92f);
        if (baseName.StartsWith("SinkMirror")) return TileMapLiveSync25D.PropSpec.Solid(0.48f, 0.50f, 0.90f);
        if (baseName.StartsWith("Shower")) return TileMapLiveSync25D.PropSpec.Solid(0.65f, 0.62f, 0.90f);
        if (baseName.StartsWith("WashingMachine")) return TileMapLiveSync25D.PropSpec.Solid(0.48f, 0.50f, 0.92f);
        if (baseName.StartsWith("DryingRack")) return TileMapLiveSync25D.PropSpec.Solid(0.58f, 0.58f, 0.92f);
        if (baseName.StartsWith("PlanterBox_1")) return TileMapLiveSync25D.PropSpec.Solid(0.46f, 0.66f, 0.90f);
        if (baseName.StartsWith("PlanterBox")) return TileMapLiveSync25D.PropSpec.Solid(0.66f, 0.44f, 0.88f);
        return TileMapLiveSync25D.PropSpec.Solid(0.45f, 0.45f, 0.95f);
    }

    private static TileMapLiveSync25D.WallSpec ResolveWallSpec(string baseName)
    {
        if (baseName.StartsWith("Door_Balcony_Glass")) return TileMapLiveSync25D.WallSpec.Ignore(true, -8);
        if (baseName.StartsWith("Div_KL_") || baseName.StartsWith("Div_BS_") || baseName.StartsWith("Div_BB_"))
            return TileMapLiveSync25D.WallSpec.Interior(false, 0.95f, -5, true);
        if (baseName.StartsWith("Div_LC_") || baseName.StartsWith("Div_Balc_"))
            return TileMapLiveSync25D.WallSpec.Interior(true, 0.95f, -5, true);
        if (baseName.StartsWith("Wall_Bath_Div"))
            return TileMapLiveSync25D.WallSpec.Interior(true, 0.95f, -18, true);
        if (baseName.StartsWith("Rail_"))
            return TileMapLiveSync25D.WallSpec.Ignore(true, 10);
        if (baseName.StartsWith("Wall_"))
            return TileMapLiveSync25D.WallSpec.Ignore(true, -24);
        return TileMapLiveSync25D.WallSpec.Ignore(false);
    }

    private void AddFallbackObstacles()
    {
        // Kitchen & Dining
        _obstacles.Add(new TileMapLiveSync25D.GridRect(-0.05f, 1.15f, -0.10f, 1.05f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(1.50f, 3.60f, -0.10f, 1.20f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(2.75f, 4.35f, 1.85f, 3.05f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(0.05f, 1.05f, 1.65f, 2.65f));
        // Living Room & Entry
        _obstacles.Add(new TileMapLiveSync25D.GridRect(-0.10f, 0.65f, 7.90f, 9.10f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(4.10f, 5.00f, 4.20f, 5.10f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(0.80f, 1.50f, 4.30f, 5.00f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(1.05f, 2.75f, 7.35f, 8.55f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(2.65f, 3.85f, 7.50f, 8.40f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(3.95f, 5.25f, 7.45f, 8.45f));
        // Bedroom
        _obstacles.Add(new TileMapLiveSync25D.GridRect(6.20f, 7.10f, 0.60f, 1.50f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(7.10f, 9.20f, 0.00f, 1.80f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(9.45f, 10.65f, -0.10f, 1.10f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(10.15f, 11.15f, 2.25f, 3.45f));
        // Study / Dev Room
        _obstacles.Add(new TileMapLiveSync25D.GridRect(7.15f, 9.25f, 5.75f, 7.15f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(8.20f, 9.10f, 7.10f, 7.90f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(6.25f, 7.25f, 8.05f, 9.05f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(10.05f, 10.95f, 5.10f, 6.00f));
        // Bathroom
        _obstacles.Add(new TileMapLiveSync25D.GridRect(11.60f, 12.85f, -0.15f, 1.10f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(13.15f, 14.15f, -0.05f, 0.95f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(14.35f, 15.35f, -0.05f, 0.95f));
        // Balcony
        _obstacles.Add(new TileMapLiveSync25D.GridRect(12.05f, 13.05f, 5.05f, 6.05f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(13.60f, 14.80f, 5.40f, 6.60f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(13.30f, 14.30f, 8.25f, 9.45f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(14.25f, 15.65f, 7.00f, 7.90f));
    }

    public bool IsWalkableLocal(Vector2 localPos)
    {
        EnsureCollisionTable();
        Vector2 g = LocalToGrid(localPos);
        float gx = g.x;
        float gy = g.y;

        // Outer bounds (stay inside apartment floor & balcony railing)
        if (gx < -0.15f || gx > mapWidth - 0.85f || gy < -0.15f || gy > mapHeight - 0.75f)
        {
            return false;
        }

        // Furniture obstacles
        for (int i = 0; i < _obstacles.Count; i++)
        {
            if (_obstacles[i].Contains(gx, gy))
            {
                return false;
            }
        }
        return true;
    }

    public Vector2 ClampMove(Vector2 currentLocal, Vector2 deltaLocal)
    {
        Vector2 target = currentLocal + deltaLocal;
        if (CanStepBetween(currentLocal, target))
        {
            return target;
        }

        Vector2 slideX = new Vector2(currentLocal.x + deltaLocal.x, currentLocal.y);
        if (CanStepBetween(currentLocal, slideX))
        {
            return slideX;
        }

        Vector2 slideY = new Vector2(currentLocal.x, currentLocal.y + deltaLocal.y);
        if (CanStepBetween(currentLocal, slideY))
        {
            return slideY;
        }

        return currentLocal;
    }

    private bool CanStepBetween(Vector2 fromLocal, Vector2 toLocal)
    {
        if (!IsWalkableLocal(toLocal))
        {
            return false;
        }

        Vector2 a = LocalToGrid(fromLocal);
        Vector2 b = LocalToGrid(toLocal);

        if (_wallSegments.Count > 0)
        {
            for (int i = 0; i < _wallSegments.Count; i++)
            {
                TileMapLiveSync25D.WallSegment seg = _wallSegments[i];
                if (!seg.BlocksStep(a, b)) continue;

                // Keep the Balcony sliding glass door opening walkable wherever Door_Balcony_Glass is placed
                if (_hasBalconyDoorOverride && seg.alongY && Mathf.Abs(seg.lineCoord - _balconyDoorGrid.x) < 0.45f)
                {
                    float cy = TileMapLiveSync25D.LerpAtCross(a.y, b.y, a.x, b.x, seg.lineCoord);
                    if (Mathf.Abs(cy - _balconyDoorGrid.y) <= 0.85f) continue;
                }
                return false;
            }
            return true;
        }

        // Fallback interior wall crossings when GeneratedHouse/Walls is absent
        if (CrossedLine(a.y, b.y, 3.5f))
        {
            float cx = LerpAtCross(a.x, b.x, a.y, b.y, 3.5f);
            if (cx < 5.5f && (cx < 1.55f || cx > 3.45f)) return false;
        }
        if (CrossedLine(a.x, b.x, 5.5f))
        {
            float cy = LerpAtCross(a.y, b.y, a.x, b.x, 5.5f);
            bool inDoor1 = cy >= 1.55f && cy <= 3.45f;
            bool inDoor2 = cy >= 5.55f && cy <= 7.45f;
            if (!inDoor1 && !inDoor2) return false;
        }
        if (CrossedLine(a.y, b.y, 4.5f))
        {
            float cx = LerpAtCross(a.x, b.x, a.y, b.y, 4.5f);
            if (cx > 9.55f) return false;
        }
        if (CrossedLine(a.x, b.x, 11.5f))
        {
            float cy = LerpAtCross(a.y, b.y, a.x, b.x, 11.5f);
            bool inBathDoor = cy >= 1.55f && cy <= 4.35f;
            bool inBalconyDoor = cy >= 7.55f && cy <= 9.35f;
            if (!inBathDoor && !inBalconyDoor) return false;
        }

        return true;
    }

    private static bool CrossedLine(float a, float b, float line)
    {
        return (a < line && b >= line) || (a >= line && b < line);
    }

    private static float LerpAtCross(float u0, float u1, float v0, float v1, float line)
    {
        float denom = v1 - v0;
        if (Mathf.Abs(denom) < 0.0001f) return 0.5f * (u0 + u1);
        float t = Mathf.Clamp01((line - v0) / denom);
        return Mathf.Lerp(u0, u1, t);
    }

    private Sprite PickRoomFloor(int gx, int gy)
    {
        if (gx <= 5 && gy <= 3) return floorKitchen0 != null ? floorKitchen0 : floorLiving0;
        if (gx <= 5 && gy >= 4) return ((gx + gy) % 2 == 0 || floorLiving1 == null) ? floorLiving0 : floorLiving1;
        if (gx <= 11 && gy <= 4) return ((gx + gy) % 2 == 0 || floorWood1 == null) ? floorWood0 : floorWood1;
        if (gx <= 11 && gy >= 5) return floorStudy0 != null ? floorStudy0 : floorWood0;
        if (gy <= 4) return floorBath0 != null ? floorBath0 : floorLiving0;
        return floorBalcony0 != null ? floorBalcony0 : floorLiving0;
    }

    private void PlaceWall(string objName, Transform parent, Sprite sprite, float gx, float gy, int depthBias)
    {
        if (sprite == null) return;
        Vector2 pos = GridToLocal(gx, gy);
        int order = -Mathf.RoundToInt(pos.y * sortScale) + depthBias;
        CreateSpriteObject(objName, parent, sprite, pos, 1f, order, false);
    }

    private void PlaceProp(string objName, Transform parent, Sprite sprite, float gx, float gy, float scale, bool flipX)
    {
        if (sprite == null) return;
        Vector2 pos = GridToLocal(gx, gy);
        int order = -Mathf.RoundToInt(pos.y * sortScale);
        CreateSpriteObject(objName, parent, sprite, pos, scale, order, flipX);
    }

    private GameObject CreateSpriteObject(string objName, Transform parent, Sprite sprite, Vector2 localPos, float scale, int sortingOrder, bool flipX)
    {
        if (sprite == null) return null;
        GameObject go = new GameObject(objName);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);
        go.transform.localScale = Vector3.one * scale;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
        sr.sortingOrder = sortingOrder;
        sr.flipX = flipX;
        return go;
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        RefreshCollisionFromScene(false);
        TileMapLiveSync25D.DrawCollisionGizmos(transform, GridToLocal, _obstacles, _wallSegments);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.TransformPoint(WardrobeLocalPosition), 0.35f);
        Gizmos.DrawWireSphere(transform.TransformPoint(FridgeLocalPosition), 0.35f);
        Gizmos.DrawWireSphere(transform.TransformPoint(FrontDoorLocalPosition), 0.35f);
    }
#endif
}
