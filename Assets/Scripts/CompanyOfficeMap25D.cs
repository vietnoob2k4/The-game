using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds a spacious 24x15 modern tech startup office (Fantasia-style modular 2:1 tilemap):
/// lobby & reception, print/storage room, glass conference room, server room, break lounge,
/// 6 open-plan developer desk pods, and full pantry/cafe zone.
/// </summary>
[DisallowMultipleComponent]
public class CompanyOfficeMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Map Size (Isometric Grid)")]
    [SerializeField, Min(18)] private int mapWidth = 24;
    [SerializeField, Min(12)] private int mapHeight = 15;
    [SerializeField] private float tileStepX = 1.26f;
    [SerializeField] private float tileStepY = 0.63f;
    [SerializeField] private float sortScale = 100f;

    [Header("Material")]
    [SerializeField] private Material spriteMaterial;

    [Header("Floors")]
    [SerializeField] private Sprite floorWood0;
    [SerializeField] private Sprite floorWood1;
    [SerializeField] private Sprite floorLiving0;
    [SerializeField] private Sprite floorLiving1;
    [SerializeField] private Sprite floorKitchen0;
    [SerializeField] private Sprite floorCarpet0;
    [SerializeField] private Sprite floorCarpet1;
    [SerializeField] private Sprite floorServer;

    [Header("Walls")]
    [SerializeField] private Sprite wallPlainSE;
    [SerializeField] private Sprite wallPlainSW;
    [SerializeField] private Sprite wallWindowSE;
    [SerializeField] private Sprite wallWindowSW;
    [SerializeField] private Sprite wallLowSE;
    [SerializeField] private Sprite wallLowSW;
    [SerializeField] private Sprite wallGlassDoorSE;
    [SerializeField] private Sprite wallGlassSE;
    [SerializeField] private Sprite wallGlassSW;
    [SerializeField] private Sprite wallNoticeSW;
    [SerializeField] private Sprite doorExitSW;

    [Header("Props")]
    [SerializeField] private Sprite propDoormat;
    [SerializeField] private Sprite propReceptionDesk;
    [SerializeField] private Sprite propSofa;
    [SerializeField] private Sprite propCoffeeTable;
    [SerializeField] private Sprite propWaterDispenser;
    [SerializeField] private Sprite propWhiteboard;
    [SerializeField] private Sprite propPlant;
    [SerializeField] private Sprite propStorageShelf;
    [SerializeField] private Sprite propFilingCabinet;
    [SerializeField] private Sprite propPrinter;
    [SerializeField] private Sprite propBoxes;
    [SerializeField] private Sprite propConferenceTable;
    [SerializeField] private Sprite propServerRack;
    [SerializeField] private Sprite propAcTower;
    [SerializeField] private Sprite propDevDesk;
    [SerializeField] private Sprite propOfficeChair;
    [SerializeField] private Sprite propKitchenCounter;
    [SerializeField] private Sprite propFridge;
    [SerializeField] private Sprite propDiningTable;
    [SerializeField] private Sprite propTrashTrio;

    private const string GeneratedContainerName = "GeneratedOffice";

    private readonly List<TileMapLiveSync25D.GridRect> _obstacles = new List<TileMapLiveSync25D.GridRect>();
    private readonly List<TileMapLiveSync25D.WallSegment> _wallSegments = new List<TileMapLiveSync25D.WallSegment>();
    private bool _collisionBuilt;
    private Transform _cachedExitDoorTransform;

    // Interaction & NPC anchors (synced to live moved Exit door!)
    public Vector2 ExitDoorTriggerLocal
    {
        get
        {
            if (_cachedExitDoorTransform == null)
                _cachedExitDoorTransform = transform.Find(GeneratedContainerName + "/Walls/Door_Exit_EastStreet");
            if (_cachedExitDoorTransform != null)
            {
                Vector2 g = LocalToGrid(new Vector2(_cachedExitDoorTransform.localPosition.x, _cachedExitDoorTransform.localPosition.y));
                return GridToLocal(g.x + 0.65f, g.y);
            }
            return GridToLocal(0.15f, 11.5f);
        }
    }
    public Vector2 ExitDoorSpawnLocal
    {
        get
        {
            if (_cachedExitDoorTransform == null)
                _cachedExitDoorTransform = transform.Find(GeneratedContainerName + "/Walls/Door_Exit_EastStreet");
            if (_cachedExitDoorTransform != null)
            {
                Vector2 g = LocalToGrid(new Vector2(_cachedExitDoorTransform.localPosition.x, _cachedExitDoorTransform.localPosition.y));
                return GridToLocal(g.x + 1.80f, g.y);
            }
            return GridToLocal(1.30f, 11.5f);
        }
    }

    public Vector2[] OfficeLadyPatrolLocal => new[]
    {
        GridToLocal(10.2f, 9.9f),
        GridToLocal(13.6f, 9.9f),
        GridToLocal(17.2f, 9.9f),
        GridToLocal(17.2f, 13.6f),
        GridToLocal(10.2f, 13.6f),
        GridToLocal(10.2f, 6.2f),
        GridToLocal(11.6f, 4.6f),
        GridToLocal(15.6f, 4.6f),
        GridToLocal(13.6f, 9.9f),
    };

    public Vector2[] OfficeInternPatrolLocal => new[]
    {
        GridToLocal(18.6f, 9.4f),
        GridToLocal(22.2f, 10.6f),
        GridToLocal(19.6f, 13.4f),
        GridToLocal(13.6f, 13.4f),
        GridToLocal(7.0f, 10.8f),
        GridToLocal(3.4f, 8.6f),
        GridToLocal(3.4f, 5.2f),
        GridToLocal(3.4f, 8.6f),
        GridToLocal(10.2f, 9.9f),
        GridToLocal(18.6f, 9.4f),
    };

    public Vector2[] OfficeThaoPatrolLocal => new[]
    {
        GridToLocal(6.8f, 9.2f),
        GridToLocal(6.8f, 6.4f),
        GridToLocal(11.6f, 6.4f),
        GridToLocal(16.8f, 6.4f),
        GridToLocal(19.6f, 4.2f),
        GridToLocal(21.2f, 4.2f),
        GridToLocal(19.6f, 6.4f),
        GridToLocal(16.8f, 9.6f),
        GridToLocal(11.6f, 9.6f),
    };

    private void Awake()
    {
        EnsureTidyOfficeWalls();
        RefreshCollisionFromScene(true);
    }

    /// <summary>
    /// Restores the missing NW wall panel (Wall_L_2), closes the exit-door gap along gx=-0.5,
    /// and snaps drifted interior dividers (Div_Srv_2, Srv_Glass_F) back onto the exact grid.
    /// </summary>
    private void EnsureTidyOfficeWalls()
    {
        Transform decor = transform.Find(GeneratedContainerName + "/FloorDecor");
        if (decor != null)
        {
            Transform mat = decor.Find("Mat_Entrance");
            if (mat != null)
            {
                Vector2 mp = GridToLocal(0.4f, 10.5f);
                mat.localPosition = new Vector3(mp.x, mp.y, 0f);
            }
        }

        Transform walls = transform.Find(GeneratedContainerName + "/Walls");
        if (walls == null) return;

        void AlignWall(string name, Sprite spr, float gx, float gy, int bias)
        {
            Transform t = walls.Find(name);
            if (t == null)
            {
                if (spr != null) PlaceWall(name, walls, spr, gx, gy, bias);
                return;
            }
            Vector2 pos = GridToLocal(gx, gy);
            t.localPosition = new Vector3(pos.x, pos.y, 0f);
            t.localScale = Vector3.one;
            SpriteRenderer sr = t.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                if (spr != null) sr.sprite = spr;
                sr.sortingOrder = -Mathf.RoundToInt(pos.y * sortScale) + bias;
            }
        }

        // Seamless NW wall (gx = -0.5, continuous gy = -0.5 .. 14.5 with ZERO gaps!)
        AlignWall("Wall_L_0", wallPlainSE, -0.5f, 0.5f, -24);
        AlignWall("Wall_L_Win", wallWindowSE, -0.5f, 2.5f, -24);
        AlignWall("Wall_L_2", wallPlainSE, -0.5f, 4.5f, -24);
        AlignWall("Wall_L_3", wallPlainSE, -0.5f, 6.5f, -24);
        AlignWall("Wall_L_4", wallPlainSE, -0.5f, 8.5f, -24);
        AlignWall("Door_Exit_EastStreet", wallGlassDoorSE, -0.5f, 10.5f, -24);
        AlignWall("Wall_L_6", wallPlainSE, -0.5f, 12.5f, -24);
        AlignWall("Wall_L_7", wallPlainSE, -0.5f, 13.5f, -28);

        // Straight back-right NE wall (gy = -0.5)
        for (int gx = 0; gx < 24; gx += 2)
        {
            Sprite ws = gx == 2 ? wallNoticeSW : ((gx == 8 || gx == 12 || gx == 20) ? wallWindowSW : (gx == 16 ? doorExitSW : wallPlainSW));
            AlignWall($"Wall_R_{gx}", ws, gx + 0.5f, -0.5f, -24);
        }

        // Glass Conference Room walls
        AlignWall("Conf_Glass_L0", wallGlassSE, 6.5f, 0.5f, -10);
        AlignWall("Conf_Glass_L1", wallGlassSE, 6.5f, 2.5f, -10);
        AlignWall("Conf_Glass_F0", wallGlassSW, 7.5f, 5.5f, -6);
        AlignWall("Conf_Glass_F1", wallGlassSW, 9.5f, 5.5f, -6);
        AlignWall("Conf_Glass_R0", wallGlassSE, 13.5f, 0.5f, -10);
        AlignWall("Conf_Glass_R1", wallGlassSE, 13.5f, 2.5f, -10);

        // Server Room glass front + low divider (snaps drifted Srv_Glass_F and Div_Srv_2 straight!)
        AlignWall("Srv_Glass_F", wallGlassSW, 17.5f, 5.5f, -6);
        AlignWall("Div_Srv_0", wallLowSE, 18.5f, 0.5f, -6);
        AlignWall("Div_Srv_1", wallLowSE, 18.5f, 2.5f, -6);
        AlignWall("Div_Srv_2", wallLowSE, 18.5f, 4.5f, -6);

        // Print/Storage divider
        AlignWall("Div_St_0", wallLowSW, 0.5f, 8.5f, -5);
        AlignWall("Div_St_1", wallLowSW, 5.5f, 8.5f, -5);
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

    public void BuildOffice()
    {
        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        if (floorCarpet0 == null) return;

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
                Sprite s;
                if (gx <= 6 && gy >= 9) s = ((gx + gy) % 2 == 0 || floorWood1 == null) ? floorWood0 : floorWood1;
                else if (gx <= 6 && gy <= 8) s = ((gx + gy) % 2 == 0 || floorLiving1 == null) ? floorLiving0 : floorLiving1;
                else if (gx >= 14 && gx <= 18 && gy <= 5) s = floorServer != null ? floorServer : floorCarpet0;
                else if (gx >= 18 && gy >= 6) s = floorKitchen0 != null ? floorKitchen0 : floorLiving0;
                else s = ((gx + gy) % 2 == 0 || floorCarpet1 == null) ? floorCarpet0 : floorCarpet1;
                CreateSprite($"T_{gx}_{gy}", terrain, s, GridToLocal(gx, gy), 1f, -20000 + sum * 2, false);
            }
        }

        CreateSprite("Mat_Entrance", decor, propDoormat, GridToLocal(0.4f, 10.5f), 0.96f, -15000, false);

        // Back-left wall (gx = -0.5, seamless continuous gy = -0.5 .. 14.5)
        PlaceWall("Wall_L_0", walls, wallPlainSE, -0.5f, 0.5f, -24);
        PlaceWall("Wall_L_Win", walls, wallWindowSE, -0.5f, 2.5f, -24);
        PlaceWall("Wall_L_2", walls, wallPlainSE, -0.5f, 4.5f, -24);
        PlaceWall("Wall_L_3", walls, wallPlainSE, -0.5f, 6.5f, -24);
        PlaceWall("Wall_L_4", walls, wallPlainSE, -0.5f, 8.5f, -24);
        PlaceWall("Door_Exit_EastStreet", walls, wallGlassDoorSE, -0.5f, 10.5f, -24);
        PlaceWall("Wall_L_6", walls, wallPlainSE, -0.5f, 12.5f, -24);
        PlaceWall("Wall_L_7", walls, wallPlainSE, -0.5f, 13.5f, -28);

        // Back-right wall (gy = -0.5)
        for (int gx = 0; gx < 24; gx += 2)
        {
            Sprite ws = gx == 2 ? wallNoticeSW : ((gx == 8 || gx == 12 || gx == 20) ? wallWindowSW : (gx == 16 ? doorExitSW : wallPlainSW));
            PlaceWall($"Wall_R_{gx}", walls, ws, gx + 0.5f, -0.5f, -24);
        }

        // Glass Conference Room walls (gx = 6.5..13.5, gy = 0..5.5; open door gx = 10.5..13.5)
        PlaceWall("Conf_Glass_L0", walls, wallGlassSE, 6.5f, 0.5f, -10);
        PlaceWall("Conf_Glass_L1", walls, wallGlassSE, 6.5f, 2.5f, -10);
        PlaceWall("Conf_Glass_F0", walls, wallGlassSW, 7.5f, 5.5f, -6);
        PlaceWall("Conf_Glass_F1", walls, wallGlassSW, 9.5f, 5.5f, -6);
        PlaceWall("Conf_Glass_R0", walls, wallGlassSE, 13.5f, 0.5f, -10);
        PlaceWall("Conf_Glass_R1", walls, wallGlassSE, 13.5f, 2.5f, -10);

        // Server Room glass front + low divider (gx = 14..18, gy = 5.5; open door gx = 14.2..16.5)
        PlaceWall("Srv_Glass_F", walls, wallGlassSW, 17.5f, 5.5f, -6);
        PlaceWall("Div_Srv_0", walls, wallLowSE, 18.5f, 0.5f, -6);
        PlaceWall("Div_Srv_1", walls, wallLowSE, 18.5f, 2.5f, -6);
        PlaceWall("Div_Srv_2", walls, wallLowSE, 18.5f, 4.5f, -6);

        // Print/Storage divider (gy = 8.5, open doorway gx = 1.6..4.5)
        PlaceWall("Div_St_0", walls, wallLowSW, 0.5f, 8.5f, -5);
        PlaceWall("Div_St_1", walls, wallLowSW, 5.5f, 8.5f, -5);

        // Reception & Lobby
        PlaceProp("ReceptionDesk", props, propReceptionDesk, 3.6f, 10.6f, 0.98f, false);
        PlaceProp("LobbySofa", props, propSofa, 3.2f, 13.4f, 0.92f, false);
        PlaceProp("LobbyTable", props, propCoffeeTable, 4.6f, 13.4f, 0.85f, false);
        PlaceProp("LobbyWater", props, propWaterDispenser, 5.6f, 10.2f, 0.92f, false);
        PlaceProp("LobbyWhiteboard", props, propWhiteboard, 6.2f, 12.6f, 0.92f, false);
        PlaceProp("Plant_Lobby_1", props, propPlant, 0.6f, 9.6f, 0.92f, false);
        PlaceProp("Plant_Lobby_2", props, propPlant, 5.9f, 13.8f, 0.88f, false);

        // Storage & Print Room
        PlaceProp("Shelf_1", props, propStorageShelf, 1.2f, 1.2f, 0.98f, false);
        PlaceProp("Shelf_2", props, propStorageShelf, 3.4f, 1.2f, 0.98f, false);
        PlaceProp("FilingCabinet", props, propFilingCabinet, 4.9f, 1.4f, 0.96f, false);
        PlaceProp("Printer_1", props, propPrinter, 1.2f, 4.2f, 0.98f, false);
        PlaceProp("Printer_2", props, propPrinter, 1.2f, 6.2f, 0.96f, false);
        PlaceProp("Boxes_1", props, propBoxes, 5.2f, 4.6f, 0.86f, false);
        PlaceProp("Boxes_2", props, propBoxes, 4.8f, 6.2f, 0.80f, false);

        // Glass Conference Room
        PlaceProp("ConferenceTable", props, propConferenceTable, 10.2f, 2.7f, 0.96f, false);
        PlaceProp("ConfWhiteboard", props, propWhiteboard, 8.6f, 1.3f, 0.90f, false);
        PlaceProp("Plant_Conf", props, propPlant, 7.6f, 1.2f, 0.88f, false);

        // Server Room
        PlaceProp("ServerRack_1", props, propServerRack, 15.2f, 1.3f, 0.96f, false);
        PlaceProp("ServerRack_2", props, propServerRack, 16.4f, 1.3f, 0.96f, false);
        PlaceProp("ServerRack_3", props, propServerRack, 17.6f, 1.3f, 0.96f, false);
        PlaceProp("AC_Tower", props, propAcTower, 17.9f, 3.6f, 0.94f, false);

        // Break Lounge
        PlaceProp("LoungeSofa", props, propSofa, 20.6f, 1.5f, 0.92f, false);
        PlaceProp("LoungeTable", props, propCoffeeTable, 21.8f, 2.5f, 0.88f, false);
        PlaceProp("Plant_Lounge", props, propPlant, 22.8f, 1.2f, 0.90f, false);

        // Open-Plan Developer Workspace (6 spacious dual-monitor L-desk pods!)
        Vector2[] pods =
        {
            new Vector2(8.4f, 7.6f), new Vector2(11.8f, 7.6f), new Vector2(15.2f, 7.6f),
            new Vector2(8.4f, 11.4f), new Vector2(11.8f, 11.4f), new Vector2(15.2f, 11.4f),
        };
        for (int i = 0; i < pods.Length; i++)
        {
            PlaceProp($"DeskPod_{i + 1}", props, propDevDesk, pods[i].x, pods[i].y, 0.94f, false);
            PlaceProp($"DeskChair_{i + 1}", props, propOfficeChair, pods[i].x + 0.35f, pods[i].y + 0.95f, 0.88f, false);
        }

        // Pantry & Cafe
        PlaceProp("PantryCounter", props, propKitchenCounter, 20.2f, 6.8f, 1.00f, false);
        PlaceProp("PantryFridge", props, propFridge, 22.4f, 6.8f, 0.92f, false);
        PlaceProp("PantryTable_1", props, propDiningTable, 20.4f, 10.2f, 0.96f, false);
        PlaceProp("PantryTable_2", props, propDiningTable, 22.2f, 12.2f, 0.94f, false);
        PlaceProp("PantryTrash", props, propTrashTrio, 18.6f, 7.6f, 0.92f, false);
        PlaceProp("PantryWater", props, propWaterDispenser, 22.8f, 8.8f, 0.90f, false);

        RefreshCollisionFromScene(true);
    }

    public void RefreshCollisionFromScene(bool syncVisuals = true)
    {
        _obstacles.Clear();
        _wallSegments.Clear();
        _cachedExitDoorTransform = transform.Find(GeneratedContainerName + "/Walls/Door_Exit_EastStreet");

        Transform propsRoot = transform.Find(GeneratedContainerName + "/Props");
        Transform wallsRoot = transform.Find(GeneratedContainerName + "/Walls");

        bool syncedProps = TileMapLiveSync25D.CollectLiveProps(
            propsRoot, LocalToGrid, ResolvePropSpec, _obstacles, sortScale, syncVisuals);

        if (wallsRoot != null)
        {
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
        if (baseName.StartsWith("ReceptionDesk")) return TileMapLiveSync25D.PropSpec.Solid(0.82f, 0.62f, 0.98f);
        if (baseName.StartsWith("LobbySofa") || baseName.StartsWith("LoungeSofa")) return TileMapLiveSync25D.PropSpec.Solid(0.78f, 0.54f, 0.92f);
        if (baseName.StartsWith("LobbyTable") || baseName.StartsWith("LoungeTable")) return TileMapLiveSync25D.PropSpec.Solid(0.46f, 0.44f, 0.86f);
        if (baseName.StartsWith("LobbyWater") || baseName.StartsWith("PantryWater")) return TileMapLiveSync25D.PropSpec.Solid(0.38f, 0.38f, 0.91f);
        if (baseName.StartsWith("LobbyWhiteboard") || baseName.StartsWith("ConfWhiteboard")) return TileMapLiveSync25D.PropSpec.Solid(0.44f, 0.44f, 0.91f);
        if (baseName.StartsWith("Plant")) return TileMapLiveSync25D.PropSpec.Solid(0.42f, 0.42f, 0.90f);
        if (baseName.StartsWith("Shelf")) return TileMapLiveSync25D.PropSpec.Solid(0.64f, 0.54f, 0.98f);
        if (baseName.StartsWith("FilingCabinet")) return TileMapLiveSync25D.PropSpec.Solid(0.44f, 0.44f, 0.96f);
        if (baseName.StartsWith("Printer")) return TileMapLiveSync25D.PropSpec.Solid(0.56f, 0.56f, 0.97f);
        if (baseName.StartsWith("Boxes")) return TileMapLiveSync25D.PropSpec.Solid(0.46f, 0.46f, 0.83f);
        if (baseName.StartsWith("ConferenceTable")) return TileMapLiveSync25D.PropSpec.Solid(1.22f, 0.72f, 0.96f);
        if (baseName.StartsWith("ServerRack")) return TileMapLiveSync25D.PropSpec.Solid(0.48f, 0.48f, 0.96f);
        if (baseName.StartsWith("AC_Tower")) return TileMapLiveSync25D.PropSpec.Solid(0.44f, 0.44f, 0.94f);
        if (baseName.StartsWith("DeskPod")) return TileMapLiveSync25D.PropSpec.Solid(0.92f, 0.68f, 0.94f);
        if (baseName.StartsWith("DeskChair")) return TileMapLiveSync25D.PropSpec.Solid(0.38f, 0.32f, 0.88f);
        if (baseName.StartsWith("PantryCounter")) return TileMapLiveSync25D.PropSpec.Solid(0.94f, 0.58f, 1.00f);
        if (baseName.StartsWith("PantryFridge")) return TileMapLiveSync25D.PropSpec.Solid(0.48f, 0.50f, 0.92f);
        if (baseName.StartsWith("PantryTable")) return TileMapLiveSync25D.PropSpec.Solid(0.72f, 0.56f, 0.95f);
        if (baseName.StartsWith("PantryTrash")) return TileMapLiveSync25D.PropSpec.Solid(0.58f, 0.44f, 0.92f);
        return TileMapLiveSync25D.PropSpec.Solid(0.45f, 0.45f, 0.92f);
    }

    private static TileMapLiveSync25D.WallSpec ResolveWallSpec(string baseName)
    {
        if (baseName.StartsWith("Div_St_")) return TileMapLiveSync25D.WallSpec.Interior(false, 0.95f, -5, true);
        if (baseName.StartsWith("Conf_Glass_F") || baseName.StartsWith("Srv_Glass_"))
            return TileMapLiveSync25D.WallSpec.Interior(false, 0.95f, -6, true);
        if (baseName.StartsWith("Conf_Glass_L") || baseName.StartsWith("Conf_Glass_R"))
            return TileMapLiveSync25D.WallSpec.Interior(true, 0.95f, -10, true);
        if (baseName.StartsWith("Div_Srv_"))
            return TileMapLiveSync25D.WallSpec.Interior(true, 0.95f, -6, true);
        if (baseName == "Wall_L_7")
            return TileMapLiveSync25D.WallSpec.Ignore(true, -28);
        if (baseName.StartsWith("Wall_") || baseName.StartsWith("Door_"))
            return TileMapLiveSync25D.WallSpec.Ignore(true, -24);
        return TileMapLiveSync25D.WallSpec.Ignore(false);
    }

    private void AddFallbackObstacles()
    {
        _obstacles.Add(new TileMapLiveSync25D.GridRect(2.75f, 4.45f, 9.95f, 11.25f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(2.40f, 4.00f, 12.85f, 13.95f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(4.15f, 5.10f, 12.95f, 13.85f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(5.20f, 6.00f, 9.80f, 10.60f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(5.75f, 6.65f, 12.15f, 13.05f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(0.15f, 1.05f, 9.15f, 10.05f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(5.45f, 6.35f, 13.35f, 14.25f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(0.55f, 1.85f, 0.65f, 1.75f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(2.75f, 4.05f, 0.65f, 1.75f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(4.45f, 5.35f, 0.95f, 1.85f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(0.60f, 1.80f, 3.60f, 4.80f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(0.60f, 1.80f, 5.60f, 6.80f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(4.70f, 5.70f, 4.10f, 5.10f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(4.30f, 5.30f, 5.70f, 6.70f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(8.95f, 11.45f, 2.00f, 3.45f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(8.15f, 9.05f, 0.85f, 1.75f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(7.15f, 8.05f, 0.75f, 1.65f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(14.70f, 15.70f, 0.80f, 1.80f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(15.90f, 16.90f, 0.80f, 1.80f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(17.10f, 18.10f, 0.80f, 1.80f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(17.45f, 18.35f, 3.15f, 4.05f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(19.80f, 21.40f, 0.95f, 2.05f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(21.35f, 22.30f, 2.05f, 2.95f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(22.35f, 23.25f, 0.75f, 1.65f));
        Vector2[] pods =
        {
            new Vector2(8.4f, 7.6f), new Vector2(11.8f, 7.6f), new Vector2(15.2f, 7.6f),
            new Vector2(8.4f, 11.4f), new Vector2(11.8f, 11.4f), new Vector2(15.2f, 11.4f),
        };
        for (int i = 0; i < pods.Length; i++)
        {
            _obstacles.Add(new TileMapLiveSync25D.GridRect(pods[i].x - 0.95f, pods[i].x + 0.95f, pods[i].y - 0.75f, pods[i].y + 0.65f));
            _obstacles.Add(new TileMapLiveSync25D.GridRect(pods[i].x - 0.05f, pods[i].x + 0.75f, pods[i].y + 0.65f, pods[i].y + 1.30f));
        }
        _obstacles.Add(new TileMapLiveSync25D.GridRect(19.25f, 21.15f, 6.20f, 7.40f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(21.90f, 22.90f, 6.30f, 7.35f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(19.65f, 21.15f, 9.60f, 10.80f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(21.45f, 22.95f, 11.60f, 12.80f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(18.00f, 19.25f, 7.15f, 8.05f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(22.40f, 23.20f, 8.40f, 9.20f));
    }

    public bool IsWalkableLocal(Vector2 localPos)
    {
        EnsureCollisionTable();
        Vector2 g = LocalToGrid(localPos);
        if (g.x < -0.1f || g.x > mapWidth - 0.85f || g.y < -0.05f || g.y > mapHeight - 0.75f)
            return false;
        for (int i = 0; i < _obstacles.Count; i++)
            if (_obstacles[i].Contains(g.x, g.y)) return false;
        return true;
    }

    public Vector2 ClampMove(Vector2 currentLocal, Vector2 deltaLocal)
    {
        Vector2 tgt = currentLocal + deltaLocal;
        if (CanStep(currentLocal, tgt)) return tgt;
        Vector2 sx = new Vector2(currentLocal.x + deltaLocal.x, currentLocal.y);
        if (CanStep(currentLocal, sx)) return sx;
        Vector2 sy = new Vector2(currentLocal.x, currentLocal.y + deltaLocal.y);
        if (CanStep(currentLocal, sy)) return sy;
        return currentLocal;
    }

    private bool CanStep(Vector2 fromL, Vector2 toL)
    {
        if (!IsWalkableLocal(toL)) return false;
        Vector2 a = LocalToGrid(fromL);
        Vector2 b = LocalToGrid(toL);

        if (_wallSegments.Count > 0)
        {
            return !TileMapLiveSync25D.AnyWallBlocks(_wallSegments, a, b);
        }

        // Fallback interior walls when GeneratedOffice/Walls is absent
        if (Crossed(a.y, b.y, 8.5f))
        {
            float cx = LerpC(a.x, b.x, a.y, b.y, 8.5f);
            if (cx < 6.5f && (cx < 1.55f || cx > 4.45f)) return false;
        }
        if (Crossed(a.x, b.x, 6.5f))
        {
            float cy = LerpC(a.y, b.y, a.x, b.x, 6.5f);
            if (cy < 5.5f) return false;
        }
        if (Crossed(a.x, b.x, 13.5f))
        {
            float cy = LerpC(a.y, b.y, a.x, b.x, 13.5f);
            if (cy < 5.5f) return false;
        }
        if (Crossed(a.y, b.y, 5.5f))
        {
            float cx = LerpC(a.x, b.x, a.y, b.y, 5.5f);
            if (cx >= 6.5f && cx <= 10.5f) return false;
            if (cx >= 16.5f && cx <= 18.5f) return false;
        }
        if (Crossed(a.x, b.x, 18.5f))
        {
            float cy = LerpC(a.y, b.y, a.x, b.x, 18.5f);
            if (cy < 5.5f) return false;
        }
        return true;
    }

    private static bool Crossed(float a, float b, float line) => (a < line && b >= line) || (a >= line && b < line);
    private static float LerpC(float u0, float u1, float v0, float v1, float line)
    {
        float d = v1 - v0;
        return Mathf.Abs(d) < 0.0001f ? 0.5f * (u0 + u1) : Mathf.Lerp(u0, u1, Mathf.Clamp01((line - v0) / d));
    }

    private void PlaceWall(string n, Transform p, Sprite s, float gx, float gy, int bias)
    {
        Vector2 pos = GridToLocal(gx, gy);
        CreateSprite(n, p, s, pos, 1f, -Mathf.RoundToInt(pos.y * sortScale) + bias, false);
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

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        RefreshCollisionFromScene(false);
        TileMapLiveSync25D.DrawCollisionGizmos(transform, GridToLocal, _obstacles, _wallSegments);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.TransformPoint(ExitDoorTriggerLocal), 0.35f);
    }
#endif
}
