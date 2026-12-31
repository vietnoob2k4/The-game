using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Serene multi-room 32x22 2:1 dimetric isometric Sacred Miko Shrine Hall interior
/// ("Bên trong Chính Điện Miko" / Honden & Haiden Sanctuary).
/// Entered from the front vermilion steps of Miko_Main_Shrine_Hall in FantasiaMikoShrineRoot (grid 26, 12).
/// Divided into 5 tranquil connected chambers with wide 3-tile doorways:
///   1. Tiền Đường Dâng Lễ (West Worship Vestibule: gx=0..9, gy=8..15)
///   2. Phòng Vũ Điệu Kagura (NW Sacred Dance & Taiko Hall: gx=0..9, gy=0..7)
///   3. Chính Điện Thần Linh (Central Sacred Honden Mirror Sanctum: gx=10..21, gy=0..15)
///   4. Thư Viện Bùa Chú & Tiên Tri (NE Ofuda & Omikuji Blessing Room: gx=22..31, gy=0..10)
///   5. Tĩnh Thất & Kho Bảo Vật Đền (SE Sacred Reliquary & Meditation Hall + SW Purification Alcove)
/// </summary>
[DisallowMultipleComponent]
public class FantasiaMikoHallMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Grid Size")]
    [SerializeField] private int mapWidth = 32;
    [SerializeField] private int mapHeight = 22;
    [SerializeField] private float tileStepX = 1.26f;
    [SerializeField] private float tileStepY = 0.63f;
    [SerializeField] private float sortScale = 100f;
    [SerializeField] private Material spriteMaterial;

    [Header("Floors & Carpet")]
    [SerializeField] private Sprite floorHinoki;
    [SerializeField] private Sprite floorTatami;
    [SerializeField] private Sprite floorSanctum;
    [SerializeField] private Sprite carpetVermilion;

    [Header("Walls, Shoji & Door")]
    [SerializeField] private Sprite wallSE;
    [SerializeField] private Sprite wallSW;
    [SerializeField] private Sprite shojiSE;
    [SerializeField] private Sprite shojiSW;
    [SerializeField] private Sprite doorSE;

    [Header("Sacred Miko Shrine Props")]
    [SerializeField] private Sprite sacredAltarSprite;
    [SerializeField] private Sprite pillarSprite;
    [SerializeField] private Sprite lanternSprite;
    [SerializeField] private Sprite offeringBoxSprite;
    [SerializeField] private Sprite taikoDrumSprite;
    [SerializeField] private Sprite ofudaTableSprite;
    [SerializeField] private Sprite chestSprite;

    private const string GeneratedContainerName = "GeneratedMikoHallInterior";
    private const string LayoutVersionTag = "__MikoHallRooms_v1_32x22";
    private const string ResourcePrefix = "FantasiaMikoHall/";

    private readonly List<Rect> _blockedRects = new List<Rect>();
    private bool _boundsBuilt;

    public int MapWidth => mapWidth;
    public int MapHeight => mapHeight;
    public Vector2 ExitTriggerLocal => GridToLocal(0.25f, 11.5f);
    public Vector2 ExitSpawnLocal => GridToLocal(2.0f, 11.5f);
    public Vector2 AltarLocal => GridToLocal(15.5f, 2.2f);
    public Vector2 CenterLocal => GridToLocal(mapWidth * 0.5f, mapHeight * 0.5f);

    private void EnforceExpandedDimensions()
    {
        if (mapWidth < 32) mapWidth = 32;
        if (mapHeight < 22) mapHeight = 22;
    }

    private void EnsureSpritesLoaded()
    {
        if (floorHinoki == null) floorHinoki = Resources.Load<Sprite>(ResourcePrefix + "miko_floor_hinoki");
        if (floorTatami == null) floorTatami = Resources.Load<Sprite>(ResourcePrefix + "miko_floor_tatami");
        if (floorSanctum == null) floorSanctum = Resources.Load<Sprite>(ResourcePrefix + "miko_floor_sanctum");
        if (carpetVermilion == null) carpetVermilion = Resources.Load<Sprite>(ResourcePrefix + "miko_carpet_vermilion");
        if (wallSE == null) wallSE = Resources.Load<Sprite>(ResourcePrefix + "miko_wall_se");
        if (wallSW == null) wallSW = Resources.Load<Sprite>(ResourcePrefix + "miko_wall_sw");
        if (shojiSE == null) shojiSE = Resources.Load<Sprite>(ResourcePrefix + "miko_shoji_se");
        if (shojiSW == null) shojiSW = Resources.Load<Sprite>(ResourcePrefix + "miko_shoji_sw");
        if (doorSE == null) doorSE = Resources.Load<Sprite>(ResourcePrefix + "miko_door_se");
        if (sacredAltarSprite == null) sacredAltarSprite = Resources.Load<Sprite>(ResourcePrefix + "miko_sacred_altar");
        if (pillarSprite == null) pillarSprite = Resources.Load<Sprite>(ResourcePrefix + "miko_pillar");
        if (lanternSprite == null) lanternSprite = Resources.Load<Sprite>(ResourcePrefix + "miko_lantern");
        if (offeringBoxSprite == null) offeringBoxSprite = Resources.Load<Sprite>(ResourcePrefix + "miko_offering_box");
        if (taikoDrumSprite == null) taikoDrumSprite = Resources.Load<Sprite>(ResourcePrefix + "miko_taiko_drum");
        if (ofudaTableSprite == null) ofudaTableSprite = Resources.Load<Sprite>(ResourcePrefix + "miko_ofuda_table");
        if (chestSprite == null) chestSprite = Resources.Load<Sprite>(ResourcePrefix + "miko_chest");
    }

    private void EnsureGenerated()
    {
        EnforceExpandedDimensions();
        Transform gen = transform.Find(GeneratedContainerName);
        if (gen == null || gen.Find(LayoutVersionTag) == null)
        {
            BuildMap();
        }
    }

    private void Awake()
    {
        EnsureSpritesLoaded();
        EnsureGenerated();
        EnsureBounds();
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
        EnforceExpandedDimensions();
        EnsureSpritesLoaded();

        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        if (floorHinoki == null)
        {
            Debug.LogWarning("[FantasiaMikoHallMap25D] Missing floor sprites in Resources/FantasiaMikoHall/.");
            return;
        }

        GameObject root = new GameObject(GeneratedContainerName);
        root.transform.SetParent(transform, false);
        new GameObject(LayoutVersionTag).transform.SetParent(root.transform, false);
        Transform terrain = new GameObject("Terrain").transform; terrain.SetParent(root.transform, false);
        Transform carpets = new GameObject("Carpets").transform; carpets.SetParent(root.transform, false);
        Transform walls = new GameObject("Walls").transform; walls.SetParent(root.transform, false);
        Transform props = new GameObject("Props").transform; props.SetParent(root.transform, false);

        // 1. Golden hinoki cypress corridors, lush jade-straw tatami rooms & sacred Honden dais
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int sx = Mathf.Max(0, sum - (mapHeight - 1));
            int ex = Mathf.Min(mapWidth - 1, sum);
            for (int gx = sx; gx <= ex; gx++)
            {
                int gy = sum - gx;
                bool isSanctumDais = gx >= 13 && gx <= 18 && gy >= 1 && gy <= 4;
                bool isKaguraMat = gx >= 1 && gx <= 8 && gy >= 1 && gy <= 6;
                bool isOfudaMat = gx >= 23 && gx <= 30 && gy >= 1 && gy <= 9;
                bool isMeditationMat = gx >= 23 && gx <= 30 && gy >= 12 && gy <= 20;
                bool isSwMat = gx >= 2 && gx <= 8 && gy >= 16 && gy <= 20;

                Sprite s;
                if (isSanctumDais && floorSanctum != null) s = floorSanctum;
                else if ((isKaguraMat || isOfudaMat || isMeditationMat || isSwMat) && floorTatami != null) s = floorTatami;
                else s = floorHinoki;

                CreateSprite($"T_{gx}_{gy}", terrain, s, GridToLocal(gx, gy), 1f, -20000 + sum * 2);
            }
        }

        // 2. Vermilion & sakura ceremonial silk runners leading through every chamber
        if (carpetVermilion != null)
        {
            for (int gx = 1; gx <= 29; gx++)
                CreateSprite($"Carpet_MainX_{gx}", carpets, carpetVermilion, GridToLocal(gx + 0.5f, 11.5f), 1f, -18500 + gx);
            for (int gy = 3; gy <= 19; gy++)
            {
                if (gy == 11) continue;
                CreateSprite($"Carpet_NaveY_{gy}", carpets, carpetVermilion, GridToLocal(15.5f, gy + 0.5f), 1f, -18400 + gy);
            }
            for (int gx = 16; gx <= 27; gx++)
                CreateSprite($"Carpet_Ofuda_{gx}", carpets, carpetVermilion, GridToLocal(gx + 0.5f, 5.5f), 1f, -18300 + gx);
            for (int gx = 4; gx <= 14; gx++)
                CreateSprite($"Carpet_Kagura_{gx}", carpets, carpetVermilion, GridToLocal(gx + 0.5f, 4.5f), 1f, -18200 + gx);
        }

        // 3. Outer vermilion & cream shinto walls, sakura shoji screens & exit shrine doors
        for (int gy = 0; gy < mapHeight; gy += 2)
        {
            Sprite ws = (gy == 10) ? doorSE : ((gy == 2 || gy == 6 || gy == 14 || gy == 18) ? shojiSE : wallSE);
            PlaceWall($"Wall_L_{gy}", walls, ws, -0.5f, gy + 0.5f, -24);
        }
        for (int gx = 0; gx < mapWidth; gx += 2)
        {
            Sprite ws = (gx == 4 || gx == 10 || gx == 16 || gx == 22 || gx == 28) ? shojiSW : wallSW;
            PlaceWall($"Wall_R_{gx}", walls, ws, gx + 0.5f, -0.5f, -24);
        }

        // 4. Interior partition walls (5 serene rooms, 3-tile wide open doorways)
        int[] westWallYs = { 0, 6, 8, 14 };
        foreach (int gy in westWallYs)
            PlaceWall($"IntWall_W_{gy}", walls, wallSE, 9.5f, gy + 0.5f, -10);

        int[] nwWallXs = { 0, 2, 7 };
        foreach (int gx in nwWallXs)
            PlaceWall($"IntWall_NW_{gx}", walls, shojiSW, gx + 0.5f, 7.5f, -10);

        int[] eastWallYs = { 0, 2, 8, 10, 12, 18, 20 };
        foreach (int gy in eastWallYs)
            PlaceWall($"IntWall_E_{gy}", walls, wallSE, 21.5f, gy + 0.5f, -10);

        int[] neWallXs = { 22, 24, 28, 30 };
        foreach (int gx in neWallXs)
            PlaceWall($"IntWall_NE_{gx}", walls, shojiSW, gx + 0.5f, 10.5f, -10);

        // 5. ROOM 1 — CENTRAL SACRED HONDEN SANCTUM (Chính Điện Thần Linh)
        PlaceProp("Miko_Sacred_Mirror_Altar", props, sacredAltarSprite, 15.5f, 2.2f, 1.18f);
        PlaceProp("Miko_Offering_Box_Main", props, offeringBoxSprite, 15.5f, 7.6f, 0.94f);

        Vector2[] pillars =
        {
            new Vector2(12.2f, 6.8f),  new Vector2(18.8f, 6.8f),
            new Vector2(12.2f, 14.2f), new Vector2(18.8f, 14.2f),
            new Vector2(12.2f, 18.8f), new Vector2(18.8f, 18.8f),
            new Vector2(5.2f, 10.0f),  new Vector2(5.2f, 13.0f),
        };
        for (int i = 0; i < pillars.Length; i++)
            PlaceProp($"MikoPillar_{i + 1}", props, pillarSprite, pillars[i].x, pillars[i].y, 1.04f);

        Vector2[] lanterns =
        {
            new Vector2(13.0f, 1.8f),  new Vector2(18.0f, 1.8f),
            new Vector2(13.0f, 8.8f),  new Vector2(18.0f, 8.8f),
            new Vector2(13.0f, 16.4f), new Vector2(18.0f, 16.4f),
            new Vector2(2.2f, 9.6f),   new Vector2(2.2f, 13.4f),
            new Vector2(2.0f, 2.2f),   new Vector2(7.8f, 2.2f),
            new Vector2(23.6f, 2.0f),  new Vector2(29.4f, 2.0f),
        };
        for (int i = 0; i < lanterns.Length; i++)
            PlaceProp($"MikoLantern_{i + 1}", props, lanternSprite, lanterns[i].x, lanterns[i].y, 0.80f);

        // 6. ROOM 2 — NW KAGURA SACRED DANCE CHAMBER (Phòng Vũ Điệu Kagura)
        PlaceProp("MikoTaiko_NW1", props, taikoDrumSprite, 3.6f, 2.5f, 0.98f);
        PlaceProp("MikoTaiko_NW2", props, taikoDrumSprite, 6.4f, 2.5f, 0.98f);
        PlaceProp("MikoChest_NW", props, chestSprite, 1.8f, 5.2f, 0.90f);

        // 7. ROOM 3 — NE OFUDA & OMIKUJI BLESSING LIBRARY (Thư Viện Bùa Chú & Tiên Tri)
        PlaceProp("MikoOfudaTable_NE1", props, ofudaTableSprite, 25.5f, 3.2f, 1.00f);
        PlaceProp("MikoOfudaTable_NE2", props, ofudaTableSprite, 25.5f, 8.0f, 0.96f);
        PlaceProp("MikoChest_NE1", props, chestSprite, 29.5f, 2.4f, 0.92f);
        PlaceProp("MikoChest_NE2", props, chestSprite, 29.5f, 5.4f, 0.92f);
        PlaceProp("MikoChest_NE3", props, chestSprite, 29.5f, 8.2f, 0.92f);

        // 8. ROOM 4 & 5 — SE RELIQUARY & MEDITATION HALL + SW PURIFICATION ALCOVE
        PlaceProp("MikoOfudaTable_SE", props, ofudaTableSprite, 26.8f, 16.2f, 0.98f);
        PlaceProp("MikoTaiko_SE1", props, taikoDrumSprite, 24.2f, 13.8f, 0.94f);
        PlaceProp("MikoOfferingBox_SE", props, offeringBoxSprite, 29.2f, 13.8f, 0.92f);
        PlaceProp("MikoChest_SE1", props, chestSprite, 24.2f, 18.8f, 0.92f);
        PlaceProp("MikoChest_SE2", props, chestSprite, 29.2f, 18.8f, 0.92f);
        PlaceProp("MikoOfferingBox_SW1", props, offeringBoxSprite, 2.8f, 18.2f, 0.92f);
        PlaceProp("MikoOfudaTable_SW2", props, ofudaTableSprite, 6.8f, 18.2f, 0.94f);

        _boundsBuilt = false;
        EnsureBounds();
    }

    private void EnsureBounds()
    {
        if (_boundsBuilt) return;
        _blockedRects.Clear();

        // Interior partition walls
        _blockedRects.Add(new Rect(9.05f, 0.0f, 0.90f, 2.2f));
        _blockedRects.Add(new Rect(9.05f, 6.0f, 0.90f, 3.8f));
        _blockedRects.Add(new Rect(9.05f, 13.6f, 0.90f, 2.3f));

        _blockedRects.Add(new Rect(0.0f, 7.05f, 3.8f, 0.90f));
        _blockedRects.Add(new Rect(6.9f, 7.05f, 2.8f, 0.90f));

        _blockedRects.Add(new Rect(21.05f, 0.0f, 0.90f, 3.8f));
        _blockedRects.Add(new Rect(21.05f, 7.5f, 0.90f, 6.3f));
        _blockedRects.Add(new Rect(21.05f, 17.5f, 0.90f, 4.5f));

        _blockedRects.Add(new Rect(21.5f, 10.05f, 3.4f, 0.90f));
        _blockedRects.Add(new Rect(28.0f, 10.05f, 4.0f, 0.90f));

        // Sacred Honden Mirror Altar + Main Offering Box
        _blockedRects.Add(new Rect(14.2f, 1.1f, 2.6f, 2.2f));
        _blockedRects.Add(new Rect(14.6f, 6.9f, 1.8f, 1.4f));

        // Pillars
        Vector2[] pillars =
        {
            new Vector2(12.2f, 6.8f),  new Vector2(18.8f, 6.8f),
            new Vector2(12.2f, 14.2f), new Vector2(18.8f, 14.2f),
            new Vector2(12.2f, 18.8f), new Vector2(18.8f, 18.8f),
            new Vector2(5.2f, 10.0f),  new Vector2(5.2f, 13.0f),
        };
        for (int i = 0; i < pillars.Length; i++)
            _blockedRects.Add(new Rect(pillars[i].x - 0.65f, pillars[i].y - 0.65f, 1.3f, 1.3f));

        // Taiko Drums
        Vector2[] drums = { new Vector2(3.6f, 2.5f), new Vector2(6.4f, 2.5f), new Vector2(24.2f, 13.8f) };
        for (int i = 0; i < drums.Length; i++)
            _blockedRects.Add(new Rect(drums[i].x - 0.85f, drums[i].y - 0.8f, 1.7f, 1.6f));

        // Ofuda Tables
        Vector2[] tables =
        {
            new Vector2(25.5f, 3.2f), new Vector2(25.5f, 8.0f),
            new Vector2(26.8f, 16.2f), new Vector2(6.8f, 18.2f),
        };
        for (int i = 0; i < tables.Length; i++)
            _blockedRects.Add(new Rect(tables[i].x - 1.05f, tables[i].y - 0.85f, 2.1f, 1.7f));

        // Offering Boxes
        Vector2[] boxes = { new Vector2(29.2f, 13.8f), new Vector2(2.8f, 18.2f) };
        for (int i = 0; i < boxes.Length; i++)
            _blockedRects.Add(new Rect(boxes[i].x - 0.85f, boxes[i].y - 0.7f, 1.7f, 1.4f));

        // Chests
        Vector2[] chests =
        {
            new Vector2(1.8f, 5.2f),
            new Vector2(29.5f, 2.4f), new Vector2(29.5f, 5.4f), new Vector2(29.5f, 8.2f),
            new Vector2(24.2f, 18.8f), new Vector2(29.2f, 18.8f),
        };
        for (int i = 0; i < chests.Length; i++)
            _blockedRects.Add(new Rect(chests[i].x - 0.7f, chests[i].y - 0.7f, 1.4f, 1.4f));

        _boundsBuilt = true;
    }

    public bool IsWalkableLocal(Vector2 localPos)
    {
        EnsureBounds();
        Vector2 g = LocalToGrid(localPos);
        if (g.x < -0.15f || g.x > mapWidth - 0.80f || g.y < 0.05f || g.y > mapHeight - 0.75f)
            return false;
        for (int i = 0; i < _blockedRects.Count; i++)
            if (_blockedRects[i].Contains(g)) return false;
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

    private GameObject CreateSprite(string n, Transform p, Sprite s, Vector2 pos, float sc, int order, bool flipX = false)
    {
        if (s == null) return null;
        GameObject go = new GameObject(n);
        go.transform.SetParent(p, false);
        go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        go.transform.localScale = Vector3.one * sc;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        sr.flipX = flipX;
        if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
        sr.sortingOrder = order;
        return go;
    }

    private void PlaceWall(string n, Transform p, Sprite s, float gx, float gy, int bias)
    {
        Vector2 pos = GridToLocal(gx, gy);
        CreateSprite(n, p, s, pos, 1f, -Mathf.RoundToInt(pos.y * sortScale) + bias);
    }

    private void PlaceProp(string n, Transform p, Sprite s, float gx, float gy, float sc)
    {
        Vector2 pos = GridToLocal(gx, gy);
        CreateSprite(n, p, s, pos, sc, -Mathf.RoundToInt(pos.y * sortScale));
    }
}
