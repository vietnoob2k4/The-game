using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds a spacious 24x15 modern tech startup office (Fantasia-style modular 2:1 tilemap):
/// lobby & reception, print/storage room, glass conference room, server room, break lounge,
/// 6 open-plan developer desk pods, and full pantry/cafe zone.
/// </summary>
[DisallowMultipleComponent]
public class CompanyOfficeMap25D : MonoBehaviour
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

    [System.Serializable]
    private struct GridRect
    {
        public float x0, x1, y0, y1;
        public GridRect(float ax, float bx, float ay, float by) { x0 = ax; x1 = bx; y0 = ay; y1 = by; }
        public bool Contains(float gx, float gy) => gx > x0 && gx < x1 && gy > y0 && gy < y1;
    }

    private readonly List<GridRect> _obstacles = new List<GridRect>();

    // Interaction & NPC anchors
    public Vector2 ExitDoorTriggerLocal => GridToLocal(0.15f, 11.5f);
    public Vector2 ExitDoorSpawnLocal => GridToLocal(1.30f, 11.5f);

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

    private void Awake() => EnsureCollisionTable();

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

        CreateSprite("Mat_Entrance", decor, propDoormat, GridToLocal(0.4f, 11.5f), 0.96f, -15000, false);

        // Back-left wall (gx = -0.5)
        PlaceWall("Wall_L_0", walls, wallPlainSE, -0.5f, 0.5f, -24);
        PlaceWall("Wall_L_Win", walls, wallWindowSE, -0.5f, 2.5f, -24);
        PlaceWall("Wall_L_2", walls, wallPlainSE, -0.5f, 4.5f, -24);
        PlaceWall("Wall_L_3", walls, wallPlainSE, -0.5f, 6.5f, -24);
        PlaceWall("Wall_L_4", walls, wallPlainSE, -0.5f, 8.5f, -24);
        PlaceWall("Door_Exit_EastStreet", walls, wallGlassDoorSE, -0.5f, 11.5f, -24);
        PlaceWall("Wall_L_6", walls, wallPlainSE, -0.5f, 13.5f, -24);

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

        EnsureCollisionTable();
    }

    private void EnsureCollisionTable()
    {
        if (_obstacles.Count > 0) return;
        // Lobby
        _obstacles.Add(new GridRect(2.75f, 4.45f, 9.95f, 11.25f));  // ReceptionDesk
        _obstacles.Add(new GridRect(2.40f, 4.00f, 12.85f, 13.95f)); // LobbySofa
        _obstacles.Add(new GridRect(4.15f, 5.10f, 12.95f, 13.85f)); // LobbyTable
        _obstacles.Add(new GridRect(5.20f, 6.00f, 9.80f, 10.60f));  // LobbyWater
        _obstacles.Add(new GridRect(5.75f, 6.65f, 12.15f, 13.05f)); // LobbyWhiteboard
        _obstacles.Add(new GridRect(0.15f, 1.05f, 9.15f, 10.05f));  // Plant_Lobby_1
        _obstacles.Add(new GridRect(5.45f, 6.35f, 13.35f, 14.25f)); // Plant_Lobby_2

        // Storage & Print
        _obstacles.Add(new GridRect(0.55f, 1.85f, 0.65f, 1.75f));   // Shelf_1
        _obstacles.Add(new GridRect(2.75f, 4.05f, 0.65f, 1.75f));   // Shelf_2
        _obstacles.Add(new GridRect(4.45f, 5.35f, 0.95f, 1.85f));   // FilingCabinet
        _obstacles.Add(new GridRect(0.60f, 1.80f, 3.60f, 4.80f));   // Printer_1
        _obstacles.Add(new GridRect(0.60f, 1.80f, 5.60f, 6.80f));   // Printer_2
        _obstacles.Add(new GridRect(4.70f, 5.70f, 4.10f, 5.10f));   // Boxes_1
        _obstacles.Add(new GridRect(4.30f, 5.30f, 5.70f, 6.70f));   // Boxes_2

        // Conference Room
        _obstacles.Add(new GridRect(8.95f, 11.45f, 2.00f, 3.45f));  // ConferenceTable
        _obstacles.Add(new GridRect(8.15f, 9.05f, 0.85f, 1.75f));   // ConfWhiteboard
        _obstacles.Add(new GridRect(7.15f, 8.05f, 0.75f, 1.65f));   // Plant_Conf

        // Server Room
        _obstacles.Add(new GridRect(14.70f, 15.70f, 0.80f, 1.80f)); // ServerRack_1
        _obstacles.Add(new GridRect(15.90f, 16.90f, 0.80f, 1.80f)); // ServerRack_2
        _obstacles.Add(new GridRect(17.10f, 18.10f, 0.80f, 1.80f)); // ServerRack_3
        _obstacles.Add(new GridRect(17.45f, 18.35f, 3.15f, 4.05f)); // AC_Tower

        // Break Lounge
        _obstacles.Add(new GridRect(19.80f, 21.40f, 0.95f, 2.05f)); // LoungeSofa
        _obstacles.Add(new GridRect(21.35f, 22.30f, 2.05f, 2.95f)); // LoungeTable
        _obstacles.Add(new GridRect(22.35f, 23.25f, 0.75f, 1.65f)); // Plant_Lounge

        // 6 Developer Desk Pods
        Vector2[] pods =
        {
            new Vector2(8.4f, 7.6f), new Vector2(11.8f, 7.6f), new Vector2(15.2f, 7.6f),
            new Vector2(8.4f, 11.4f), new Vector2(11.8f, 11.4f), new Vector2(15.2f, 11.4f),
        };
        for (int i = 0; i < pods.Length; i++)
        {
            _obstacles.Add(new GridRect(pods[i].x - 0.95f, pods[i].x + 0.95f, pods[i].y - 0.75f, pods[i].y + 0.65f));
            _obstacles.Add(new GridRect(pods[i].x - 0.05f, pods[i].x + 0.75f, pods[i].y + 0.65f, pods[i].y + 1.30f));
        }

        // Pantry & Cafe
        _obstacles.Add(new GridRect(19.25f, 21.15f, 6.20f, 7.40f)); // PantryCounter
        _obstacles.Add(new GridRect(21.90f, 22.90f, 6.30f, 7.35f)); // PantryFridge
        _obstacles.Add(new GridRect(19.65f, 21.15f, 9.60f, 10.80f));// PantryTable_1
        _obstacles.Add(new GridRect(21.45f, 22.95f, 11.60f, 12.80f));// PantryTable_2
        _obstacles.Add(new GridRect(18.00f, 19.25f, 7.15f, 8.05f)); // PantryTrash
        _obstacles.Add(new GridRect(22.40f, 23.20f, 8.40f, 9.20f)); // PantryWater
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

        // Storage/Print <-> Lobby wall at gy = 8.5 (gx < 6.5; doorway gx in [1.55, 4.45])
        if (Crossed(a.y, b.y, 8.5f))
        {
            float cx = LerpC(a.x, b.x, a.y, b.y, 8.5f);
            if (cx < 6.5f && (cx < 1.55f || cx > 4.45f)) return false;
        }
        // Conference room left glass wall at gx = 6.5 (gy < 5.5)
        if (Crossed(a.x, b.x, 6.5f))
        {
            float cy = LerpC(a.y, b.y, a.x, b.x, 6.5f);
            if (cy < 5.5f) return false;
        }
        // Conference room <-> Server room glass wall at gx = 13.5 (gy < 5.5)
        if (Crossed(a.x, b.x, 13.5f))
        {
            float cy = LerpC(a.y, b.y, a.x, b.x, 13.5f);
            if (cy < 5.5f) return false;
        }
        // Conference / Server front glass walls at gy = 5.5 (doorways: Conf gx [10.55, 13.45], Server gx [13.6, 16.45])
        if (Crossed(a.y, b.y, 5.5f))
        {
            float cx = LerpC(a.x, b.x, a.y, b.y, 5.5f);
            if (cx >= 6.5f && cx <= 10.5f) return false;
            if (cx >= 16.5f && cx <= 18.5f) return false;
        }
        // Server <-> Break Lounge low wall at gx = 18.5 (gy < 5.5)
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
}
