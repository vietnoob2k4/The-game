using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Modular 2:1 dimetric isometric builder for the player's cozy wooden cottage in Fantasia
/// (22x16 spacious rustic timber manor — +151% floor area over the old 14x10 room), built from
/// authentic game pixel-art assets in Assets/Sprites/FantasiaHouseTiles/, GoldShopTiles/,
/// FantasiaCave/Base/, and FantasiaForest/.
/// </summary>
[DisallowMultipleComponent]
public class FantasiaHouseMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Grid Size")]
    [SerializeField] private int mapWidth = 22;
    [SerializeField] private int mapHeight = 16;
    [SerializeField] private float tileStepX = 1.26f;
    [SerializeField] private float tileStepY = 0.63f;
    [SerializeField] private float sortScale = 100f;
    [SerializeField] private Material spriteMaterial;

    [Header("Floors")]
    [SerializeField] private Sprite floorOak0;
    [SerializeField] private Sprite floorOak1;
    [SerializeField] private Sprite floorOakDark;

    [Header("Walls & Doors")]
    [SerializeField] private Sprite wallSE;
    [SerializeField] private Sprite wallSW;
    [SerializeField] private Sprite wallWindowSE;
    [SerializeField] private Sprite wallWindowSW;
    [SerializeField] private Sprite doorSE;

    [Header("Cottage Furniture & Decor")]
    [SerializeField] private Sprite propDoormat;
    [SerializeField] private Sprite propRugGreen;
    [SerializeField] private Sprite propRugArcane;
    [SerializeField] private Sprite propBed;
    [SerializeField] private Sprite propNightstand;
    [SerializeField] private Sprite propChest;
    [SerializeField] private Sprite propChestAlt;
    [SerializeField] private Sprite propWardrobe;
    [SerializeField] private Sprite propFireplace;
    [SerializeField] private Sprite propBookshelf;
    [SerializeField] private Sprite propTeaTable;
    [SerializeField] private Sprite propWarTable;
    [SerializeField] private Sprite propStoolWood;
    [SerializeField] private Sprite propCrates;
    [SerializeField] private Sprite propPlant;

    [Header("Fantasia Pixel Foliage")]
    [SerializeField] private Sprite decorFern;
    [SerializeField] private Sprite decorFrond;
    [SerializeField] private Sprite decorVine;
    [SerializeField] private Sprite decorShrub;
    [SerializeField] private Sprite decorWhiteFlower;
    [SerializeField] private Sprite decorOrangeFlower;
    [SerializeField] private Sprite decorPinkFlower;

    private const string GeneratedContainerName = "GeneratedFantasiaHouse";
    private const string ResPrefix = "FantasiaHouse/";

    // Extra cozy manor furniture loaded automatically from Assets/Resources/FantasiaHouse/
    private Sprite _resSofaGreen, _resDiningTable, _resKitchenStove, _resKitchenCounter;
    private Sprite _resBarrelPair, _resWeaponRack, _resArmorStand, _resAlchemyBench;
    private Sprite _resCandelabra, _resWoodpile, _resRugCrimson, _resTapestryCrest;
    private Sprite _resFlowerVase, _resSackPantry;
    private Sprite _resCbCrates, _resCbShelf, _resCbChest, _resCbWarTable, _resCbRug;

    private readonly List<TileMapLiveSync25D.GridRect> _obstacles = new List<TileMapLiveSync25D.GridRect>();
    private bool _collisionBuilt;
    private Transform _cachedWardrobeTransform;

    public Vector2 ExitTriggerLocal => GridToLocal(0.25f, 6.5f);
    public Vector2 ExitSpawnLocal => GridToLocal(1.75f, 6.5f);
    public Vector2 WardrobeLocalPosition
    {
        get
        {
            if (_cachedWardrobeTransform == null)
                _cachedWardrobeTransform = transform.Find(GeneratedContainerName + "/Props/Wardrobe");
            if (_cachedWardrobeTransform != null)
                return new Vector2(_cachedWardrobeTransform.localPosition.x, _cachedWardrobeTransform.localPosition.y);
            return GridToLocal(6.0f, 1.15f);
        }
    }

    private void Awake()
    {
        EnsureExtraSprites();
        if (transform.Find(GeneratedContainerName) == null)
            BuildMap();
        else
            RefreshCollisionFromScene(true);
    }

    private void EnsureExtraSprites()
    {
        if (_resSofaGreen != null) return;
        _resSofaGreen = Resources.Load<Sprite>(ResPrefix + "fh_sofa_green");
        _resDiningTable = Resources.Load<Sprite>(ResPrefix + "fh_dining_table");
        _resKitchenStove = Resources.Load<Sprite>(ResPrefix + "fh_kitchen_stove");
        _resKitchenCounter = Resources.Load<Sprite>(ResPrefix + "fh_kitchen_counter");
        _resBarrelPair = Resources.Load<Sprite>(ResPrefix + "fh_barrel_pair");
        _resWeaponRack = Resources.Load<Sprite>(ResPrefix + "fh_weapon_rack");
        _resArmorStand = Resources.Load<Sprite>(ResPrefix + "fh_armor_stand");
        _resAlchemyBench = Resources.Load<Sprite>(ResPrefix + "fh_alchemy_bench");
        _resCandelabra = Resources.Load<Sprite>(ResPrefix + "fh_candelabra");
        _resWoodpile = Resources.Load<Sprite>(ResPrefix + "fh_woodpile");
        _resRugCrimson = Resources.Load<Sprite>(ResPrefix + "fh_rug_crimson");
        _resTapestryCrest = Resources.Load<Sprite>(ResPrefix + "fh_tapestry_crest");
        _resFlowerVase = Resources.Load<Sprite>(ResPrefix + "fh_flower_vase");
        _resSackPantry = Resources.Load<Sprite>(ResPrefix + "fh_sack_pantry");
        _resCbCrates = Resources.Load<Sprite>(ResPrefix + "cb_crates");
        _resCbShelf = Resources.Load<Sprite>(ResPrefix + "cb_shelf");
        _resCbChest = Resources.Load<Sprite>(ResPrefix + "cb_chest");
        _resCbWarTable = Resources.Load<Sprite>(ResPrefix + "cb_war_table");
        _resCbRug = Resources.Load<Sprite>(ResPrefix + "cb_rug");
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

    public void BuildMap()
    {
        EnsureExtraSprites();
        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        GameObject root = new GameObject(GeneratedContainerName);
        root.transform.SetParent(transform, false);
        Transform terrain = new GameObject("Terrain").transform; terrain.SetParent(root.transform, false);
        Transform decor = new GameObject("FloorDecor").transform; decor.SetParent(root.transform, false);
        Transform walls = new GameObject("Walls").transform; walls.SetParent(root.transform, false);
        Transform props = new GameObject("Props").transform; props.SetParent(root.transform, false);

        // 1. Warm honey-oak wooden floor with dark walnut border & room zoning inlays
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int sx = Mathf.Max(0, sum - (mapHeight - 1));
            int ex = Mathf.Min(mapWidth - 1, sum);
            for (int gx = sx; gx <= ex; gx++)
            {
                int gy = sum - gx;
                bool border = gx == 0 || gy == 0 || gx == mapWidth - 1 || gy == mapHeight - 1;
                bool bedroomInlay = gx == 7 && gy >= 1 && gy <= 4;
                bool studyInlay = gx == 14 && gy >= 1 && gy <= 6;
                bool kitchenInlay = gy == 9 && gx >= 1 && gx <= 7;
                bool armoryInlay = gx == 15 && gy >= 10 && gy <= 14;
                bool corridorTrim = gy == 7 && ((gx >= 1 && gx <= 4) || (gx >= 18 && gx <= 20));
                Sprite s = (border || bedroomInlay || studyInlay || kitchenInlay || armoryInlay || corridorTrim) && floorOakDark != null
                    ? floorOakDark
                    : (((gx + gy) % 2 == 0) ? floorOak0 : floorOak1);
                CreateSprite($"T_{gx}_{gy}", terrain, s, GridToLocal(gx, gy), 1f, -20000 + sum * 2, false);
            }
        }

        // 2. Layered rugs anchoring EVERY wing (door mat, bedroom, hearth, study, feast dining, armory)
        CreateSprite("Doormat", decor, propDoormat, GridToLocal(0.60f, 6.5f), 0.98f, -15000, false);
        CreateSprite("Rug_Entry", decor, _resRugCrimson != null ? _resRugCrimson : propRugGreen, GridToLocal(4.2f, 6.5f), 1.32f, -14820, false);
        CreateSprite("Rug_Bedroom", decor, propRugGreen, GridToLocal(2.4f, 4.0f), 1.24f, -14810, false);
        CreateSprite("Rug_Hearth", decor, propRugGreen, GridToLocal(10.8f, 4.9f), 1.88f, -14800, false);
        CreateSprite("Rug_Dining", decor, _resRugCrimson != null ? _resRugCrimson : propRugGreen, GridToLocal(11.8f, 11.4f), 1.86f, -14790, false);
        Sprite arcaneRug = propRugArcane != null ? propRugArcane : _resCbRug;
        if (arcaneRug != null)
        {
            CreateSprite("Rug_Study", decor, arcaneRug, GridToLocal(17.6f, 4.9f), 1.56f, -14780, false);
            CreateSprite("Rug_Armory", decor, arcaneRug, GridToLocal(18.2f, 12.2f), 1.28f, -14775, false);
        }

        // 3. Rustic log-cabin walls, glowing amber sunlit windows & arched wreath door
        for (int gy = 0; gy < mapHeight; gy += 2)
        {
            Sprite ws;
            if (gy == 6) ws = doorSE;
            else if (gy == 2 || gy == 10 || gy == 14) ws = wallWindowSE;
            else ws = wallSE;
            PlaceWall($"Wall_L_{gy}", walls, ws, -0.5f, gy + 0.5f, -24);
        }
        for (int gx = 0; gx < mapWidth; gx += 2)
        {
            Sprite ws = (gx == 2 || gx == 4 || gx == 16 || gx == 20) ? wallWindowSW : wallSW;
            PlaceWall($"Wall_R_{gx}", walls, ws, gx + 0.5f, -0.5f, -24);
        }

        // Hanging vines & woven Fantasia crest wall tapestries on bare wall bays
        PlaceWallOffset("Vine_L1", walls, decorVine, -0.45f, 1.3f, new Vector2(0.05f, 0.85f), 220);
        PlaceWallOffset("Vine_L2", walls, decorVine, -0.45f, 12.2f, new Vector2(0.05f, 0.85f), 220);
        PlaceWallOffset("Vine_R1", walls, decorVine, 8.0f, -0.45f, new Vector2(0f, 0.88f), 220);
        PlaceWallOffset("Vine_R2", walls, decorVine, 13.0f, -0.45f, new Vector2(0f, 0.86f), 220);
        PlaceWallOffset("Vine_R3", walls, decorVine, 19.2f, -0.45f, new Vector2(0f, 0.86f), 220);
        if (_resTapestryCrest != null)
        {
            PlaceWallOffset("Tapestry_L", walls, _resTapestryCrest, -0.42f, 4.5f, new Vector2(0.06f, 0.82f), 240);
            PlaceWallOffset("Tapestry_L2", walls, _resTapestryCrest, -0.42f, 8.5f, new Vector2(0.06f, 0.82f), 240);
            PlaceWallOffset("Tapestry_Bed", walls, _resTapestryCrest, 0.8f, -0.42f, new Vector2(0f, 0.86f), 240);
            PlaceWallOffset("Tapestry_HearthL", walls, _resTapestryCrest, 7.8f, -0.42f, new Vector2(0f, 0.86f), 240);
            PlaceWallOffset("Tapestry_Study", walls, _resTapestryCrest, 18.2f, -0.42f, new Vector2(0f, 0.86f), 240);
        }

        // 4. NW Bedroom Wing (wide clear walkway around Bed, Chest & interactive Wardrobe at 6.0, 1.15)
        PlaceProp("Bed", props, propBed, 2.30f, 1.85f, 1.02f, false);
        PlaceProp("Nightstand", props, propNightstand, 0.95f, 2.75f, 0.98f, false);
        PlaceProp("Chest", props, propChest, 3.85f, 2.85f, 0.92f, false);
        PlaceProp("Wardrobe", props, propWardrobe, 6.0f, 1.15f, 1.00f, false);
        PlaceProp("Stool_Bed", props, propStoolWood, 5.2f, 2.85f, 0.92f, false);
        if (_resFlowerVase != null) PlaceProp("FlowerVase_Bed", props, _resFlowerVase, 4.45f, 1.15f, 0.86f, false);
        if (_resCandelabra != null) PlaceProp("Candelabra_Bed", props, _resCandelabra, 7.55f, 1.95f, 0.88f, false);

        // 5. North-Center Grand Hearth & Cozy Sofa Lounge
        PlaceProp("Fireplace", props, propFireplace, 11.0f, 1.30f, 1.10f, false);
        if (_resWoodpile != null) PlaceProp("Woodpile_Hearth", props, _resWoodpile, 8.95f, 1.35f, 0.94f, false);
        if (_resCandelabra != null) PlaceProp("Candelabra_Hearth", props, _resCandelabra, 13.0f, 1.55f, 0.90f, false);
        PlaceProp("TeaTable", props, propTeaTable, 10.8f, 4.35f, 1.04f, false);
        PlaceProp("Stool_HearthL", props, propStoolWood, 8.65f, 4.35f, 0.94f, false);
        PlaceProp("Stool_HearthR", props, propStoolWood, 12.95f, 4.35f, 0.94f, false);
        if (_resSofaGreen != null) PlaceProp("Sofa_Hearth", props, _resSofaGreen, 10.8f, 6.45f, 0.98f, false);

        // 6. NE Apothecary Library, War Table & Alchemy Study
        PlaceProp("Bookshelf_1", props, propBookshelf, 14.5f, 1.30f, 0.98f, false);
        PlaceProp("Bookshelf_2", props, propBookshelf, 18.6f, 1.30f, 0.98f, false);
        Sprite apothShelf = _resCbShelf != null ? _resCbShelf : propBookshelf;
        PlaceProp("ApothecaryShelf", props, apothShelf, 20.4f, 2.75f, 0.94f, false);
        Sprite warTbl = propWarTable != null ? propWarTable : _resCbWarTable;
        if (warTbl != null)
            PlaceProp("WarTable", props, warTbl, 17.5f, 4.75f, 1.04f, false);
        if (_resAlchemyBench != null)
            PlaceProp("AlchemyBench", props, _resAlchemyBench, 19.3f, 6.35f, 0.96f, false);
        Sprite studyChest = propChestAlt != null ? propChestAlt : (_resCbChest != null ? _resCbChest : propChest);
        PlaceProp("Chest_Study", props, studyChest, 20.3f, 4.55f, 0.90f, false);
        PlaceProp("Stool_Study", props, propStoolWood, 15.35f, 4.75f, 0.94f, false);
        if (_resCandelabra != null) PlaceProp("Candelabra_Study", props, _resCandelabra, 15.7f, 2.35f, 0.88f, false);

        // 7. SW Cozy Kitchen & Pantry Wing (tucked cleanly south of door corridor!)
        if (_resKitchenStove != null) PlaceProp("KitchenStove", props, _resKitchenStove, 2.15f, 13.8f, 0.98f, false);
        if (_resKitchenCounter != null) PlaceProp("KitchenCounter", props, _resKitchenCounter, 4.45f, 14.0f, 0.98f, false);
        if (_resSackPantry != null) PlaceProp("SackPantry", props, _resSackPantry, 6.45f, 14.05f, 0.96f, false);
        if (_resBarrelPair != null) PlaceProp("BarrelPair_Kitchen", props, _resBarrelPair, 1.35f, 11.45f, 0.96f, false);
        Sprite cratePack = _resCbCrates != null ? _resCbCrates : propCrates;
        PlaceProp("Crates_Pantry", props, cratePack, 1.55f, 9.75f, 0.90f, false);
        PlaceProp("Chest_SW", props, propChest, 3.15f, 11.4f, 0.90f, true);
        PlaceProp("Stool_Kitchen", props, propStoolWood, 4.75f, 12.1f, 0.92f, false);

        // 8. Center-South Grand Feast Dining Hall (long table + 4 stools on crimson carpet)
        if (_resDiningTable != null)
            PlaceProp("DiningTable", props, _resDiningTable, 11.8f, 11.4f, 1.06f, false);
        else
            PlaceProp("TeaTable_Dining", props, propTeaTable, 11.8f, 11.4f, 1.04f, true);
        PlaceProp("Stool_DiningL", props, propStoolWood, 9.35f, 11.4f, 0.92f, false);
        PlaceProp("Stool_DiningR", props, propStoolWood, 14.25f, 11.4f, 0.92f, false);
        PlaceProp("Stool_DiningN", props, propStoolWood, 11.8f, 9.65f, 0.92f, false);
        PlaceProp("Stool_DiningS", props, propStoolWood, 11.8f, 13.15f, 0.92f, false);
        if (_resCandelabra != null) PlaceProp("Candelabra_Dining", props, _resCandelabra, 8.85f, 9.85f, 0.88f, false);
        if (_resFlowerVase != null) PlaceProp("FlowerVase_Dining", props, _resFlowerVase, 14.75f, 9.85f, 0.86f, false);

        // 9. SE Armory & Trophy Storage Corner
        if (_resWeaponRack != null) PlaceProp("WeaponRack", props, _resWeaponRack, 17.3f, 13.9f, 0.98f, false);
        if (_resArmorStand != null) PlaceProp("ArmorStand", props, _resArmorStand, 19.0f, 13.6f, 0.98f, false);
        PlaceProp("Chest_Armory", props, studyChest, 15.8f, 13.85f, 0.92f, false);
        PlaceProp("Crates_SE1", props, cratePack, 20.15f, 10.6f, 0.92f, false);
        PlaceProp("Crates_SE2", props, propCrates, 20.15f, 12.1f, 0.92f, true);
        if (_resBarrelPair != null) PlaceProp("BarrelPair_SE", props, _resBarrelPair, 18.2f, 9.45f, 0.92f, true);
        if (_resCandelabra != null) PlaceProp("Candelabra_Armory", props, _resCandelabra, 16.5f, 9.4f, 0.88f, false);

        // 10. Entrance greenery framing the arched wreath door + lush wall-side botanical accents
        PlaceProp("Plant_DoorN", props, propPlant, 0.90f, 4.35f, 0.92f, false);
        PlaceProp("Plant_DoorS", props, propPlant, 0.90f, 8.55f, 0.92f, false);
        PlaceProp("Plant_NE", props, propPlant, 20.4f, 1.35f, 0.92f, false);
        PlaceProp("Plant_SE", props, propPlant, 20.4f, 8.2f, 0.92f, false);
        if (_resFlowerVase != null) PlaceProp("FlowerVase_Entry", props, _resFlowerVase, 2.25f, 4.35f, 0.82f, false);

        // Non-solid lush forest ferns, fronds, shrubs & blossoms framing walls & corners
        PlaceProp("Fern_NW", props, decorFern, 7.6f, 1.15f, 0.66f, false);
        PlaceProp("Frond_NE", props, decorFrond, 20.5f, 5.8f, 0.66f, false);
        PlaceProp("Shrub_E", props, decorShrub, 20.5f, 7.0f, 0.64f, false);
        PlaceProp("Fern_S1", props, decorFern, 7.5f, 14.3f, 0.66f, false);
        PlaceProp("Flower_W", props, decorWhiteFlower, 5.6f, 14.4f, 0.64f, false);
        PlaceProp("Flower_P", props, decorPinkFlower, 9.6f, 14.3f, 0.66f, false);
        PlaceProp("Flower_O", props, decorOrangeFlower, 13.8f, 14.3f, 0.66f, false);
        PlaceProp("Flower_SE", props, decorWhiteFlower, 18.6f, 14.4f, 0.64f, false);

        RefreshCollisionFromScene(true);
    }

    public void RefreshCollisionFromScene(bool syncVisuals = true)
    {
        _obstacles.Clear();
        _cachedWardrobeTransform = transform.Find(GeneratedContainerName + "/Props/Wardrobe");
        Transform propsRoot = transform.Find(GeneratedContainerName + "/Props");
        bool synced = TileMapLiveSync25D.CollectLiveProps(
            propsRoot, LocalToGrid, ResolvePropSpec, _obstacles, sortScale, syncVisuals);
        if (!synced)
        {
            _obstacles.Add(new TileMapLiveSync25D.GridRect(1.30f, 3.40f, 0.80f, 2.90f));   // Bed
            _obstacles.Add(new TileMapLiveSync25D.GridRect(0.40f, 1.50f, 2.15f, 3.35f));   // Nightstand
            _obstacles.Add(new TileMapLiveSync25D.GridRect(3.25f, 4.45f, 2.30f, 3.40f));   // Chest
            _obstacles.Add(new TileMapLiveSync25D.GridRect(5.25f, 6.75f, 0.45f, 1.85f));   // Wardrobe
            _obstacles.Add(new TileMapLiveSync25D.GridRect(9.90f, 12.10f, 0.35f, 2.25f));  // Fireplace
            _obstacles.Add(new TileMapLiveSync25D.GridRect(13.60f, 15.40f, 0.45f, 2.15f)); // Bookshelf_1
            _obstacles.Add(new TileMapLiveSync25D.GridRect(17.70f, 19.50f, 0.45f, 2.15f)); // Bookshelf_2
            _obstacles.Add(new TileMapLiveSync25D.GridRect(9.75f, 11.85f, 4.35f, 6.05f));   // TeaTable
            _obstacles.Add(new TileMapLiveSync25D.GridRect(16.60f, 18.60f, 4.15f, 5.85f));  // WarTable
            _obstacles.Add(new TileMapLiveSync25D.GridRect(11.20f, 13.20f, 10.60f, 12.20f)); // TeaTable_Dining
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
        if (baseName.StartsWith("Fern") || baseName.StartsWith("Frond") ||
            baseName.StartsWith("Shrub") || baseName.StartsWith("Flower_") ||
            baseName.StartsWith("Stool") || baseName.StartsWith("Candelabra"))
            return TileMapLiveSync25D.PropSpec.NonSolid(0);
        if (baseName.StartsWith("FlowerVase")) return TileMapLiveSync25D.PropSpec.Solid(0.36f, 0.36f, 0.86f);
        if (baseName.StartsWith("Nightstand")) return TileMapLiveSync25D.PropSpec.Solid(0.55f, 0.58f, 0.98f);
        if (baseName.StartsWith("Bed")) return TileMapLiveSync25D.PropSpec.Solid(1.02f, 1.05f, 1.00f);
        if (baseName.StartsWith("Chest")) return TileMapLiveSync25D.PropSpec.Solid(0.58f, 0.55f, 0.92f);
        if (baseName.StartsWith("Wardrobe")) return TileMapLiveSync25D.PropSpec.Solid(0.72f, 0.68f, 0.98f);
        if (baseName.StartsWith("Fireplace")) return TileMapLiveSync25D.PropSpec.Solid(1.00f, 0.88f, 1.02f);
        if (baseName.StartsWith("Woodpile")) return TileMapLiveSync25D.PropSpec.Solid(0.58f, 0.42f, 0.94f);
        if (baseName.StartsWith("Sofa")) return TileMapLiveSync25D.PropSpec.Solid(1.05f, 0.56f, 0.98f);
        if (baseName.StartsWith("DiningTable")) return TileMapLiveSync25D.PropSpec.Solid(1.22f, 0.72f, 1.06f);
        if (baseName.StartsWith("KitchenStove")) return TileMapLiveSync25D.PropSpec.Solid(0.74f, 0.64f, 0.98f);
        if (baseName.StartsWith("KitchenCounter")) return TileMapLiveSync25D.PropSpec.Solid(0.92f, 0.56f, 0.98f);
        if (baseName.StartsWith("BarrelPair")) return TileMapLiveSync25D.PropSpec.Solid(0.62f, 0.50f, 0.94f);
        if (baseName.StartsWith("SackPantry")) return TileMapLiveSync25D.PropSpec.Solid(0.60f, 0.48f, 0.96f);
        if (baseName.StartsWith("WeaponRack")) return TileMapLiveSync25D.PropSpec.Solid(0.68f, 0.44f, 0.98f);
        if (baseName.StartsWith("ArmorStand")) return TileMapLiveSync25D.PropSpec.Solid(0.48f, 0.46f, 0.98f);
        if (baseName.StartsWith("AlchemyBench")) return TileMapLiveSync25D.PropSpec.Solid(0.94f, 0.58f, 0.96f);
        if (baseName.StartsWith("Bookshelf") || baseName.StartsWith("ApothecaryShelf"))
            return TileMapLiveSync25D.PropSpec.Solid(0.88f, 0.82f, 0.96f);
        if (baseName.StartsWith("TeaTable")) return TileMapLiveSync25D.PropSpec.Solid(0.96f, 0.78f, 1.04f);
        if (baseName.StartsWith("WarTable")) return TileMapLiveSync25D.PropSpec.Solid(0.98f, 0.80f, 1.04f);
        if (baseName.StartsWith("Plant")) return TileMapLiveSync25D.PropSpec.Solid(0.50f, 0.50f, 0.92f);
        if (baseName.StartsWith("Crates")) return TileMapLiveSync25D.PropSpec.Solid(0.72f, 0.68f, 0.92f);
        return TileMapLiveSync25D.PropSpec.Solid(0.50f, 0.50f, 0.95f);
    }

    public bool IsWalkableLocal(Vector2 localPos)
    {
        EnsureCollisionTable();
        Vector2 g = LocalToGrid(localPos);
        if (g.x < -0.1f || g.x > mapWidth - 0.85f || g.y < 0.0f || g.y > mapHeight - 0.8f)
            return false;
        for (int i = 0; i < _obstacles.Count; i++)
            if (_obstacles[i].Contains(g.x, g.y)) return false;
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

    private void PlaceWallOffset(string n, Transform p, Sprite s, float gx, float gy, Vector2 offset, int bias)
    {
        Vector2 basePos = GridToLocal(gx, gy);
        CreateSprite(n, p, s, basePos + offset, 0.72f, -Mathf.RoundToInt(basePos.y * sortScale) + bias, false);
    }

    private void PlaceProp(string n, Transform p, Sprite s, float gx, float gy, float sc, bool fx)
    {
        Vector2 pos = GridToLocal(gx, gy);
        CreateSprite(n, p, s, pos, sc, -Mathf.RoundToInt(pos.y * sortScale), fx);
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
}
