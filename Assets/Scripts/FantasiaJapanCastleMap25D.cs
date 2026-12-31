using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Regal multi-room 32x22 2:1 dimetric isometric Imperial Sakura Pagoda-Castle interior
/// ("Bên trong Thành Hoa Anh Đào" / Đại Điện Tướng Quân).
/// Entered from the grand stone steps of Japan_Grand_Shrine in FantasiaJapanRoot (grid 28, 11.5).
/// Divided into 5 opulent connected chambers with wide 3-tile doorways:
///   1. Tiền Sảnh Hoa Anh Đào (West Imperial Vestibule: gx=0..9, gy=8..15)
///   2. Phòng Trà Đạo Hoàng Gia (NW Imperial Tea & Bonsai Hall: gx=0..9, gy=0..7)
///   3. Đại Điện Tướng Quân (Central Shogun Audience Hall: gx=10..21, gy=0..15)
///   4. Kho Bảo Vật Hoàng Kim (NE Imperial Tansu Treasury: gx=22..31, gy=0..10)
///   5. Võ Quán Samurai & Vườn Bonsai (SE Samurai Armor Gallery + SW Blossom Courtyard Lounge)
/// </summary>
[DisallowMultipleComponent]
public class FantasiaJapanCastleMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Grid Size")]
    [SerializeField] private int mapWidth = 32;
    [SerializeField] private int mapHeight = 22;
    [SerializeField] private float tileStepX = 1.26f;
    [SerializeField] private float tileStepY = 0.63f;
    [SerializeField] private float sortScale = 100f;
    [SerializeField] private Material spriteMaterial;

    [Header("Floors & Carpet")]
    [SerializeField] private Sprite floorCedar;
    [SerializeField] private Sprite floorTatami;
    [SerializeField] private Sprite floorDais;
    [SerializeField] private Sprite carpetSakura;

    [Header("Walls, Shoji & Door")]
    [SerializeField] private Sprite wallSE;
    [SerializeField] private Sprite wallSW;
    [SerializeField] private Sprite shojiSE;
    [SerializeField] private Sprite shojiSW;
    [SerializeField] private Sprite doorSE;

    [Header("Imperial Sakura Castle Props")]
    [SerializeField] private Sprite shogunThroneSprite;
    [SerializeField] private Sprite pillarSprite;
    [SerializeField] private Sprite lanternSprite;
    [SerializeField] private Sprite armorStandSprite;
    [SerializeField] private Sprite teaTableSprite;
    [SerializeField] private Sprite bonsaiStandSprite;
    [SerializeField] private Sprite chestSprite;

    private const string GeneratedContainerName = "GeneratedJapanCastleInterior";
    private const string LayoutVersionTag = "__JapanCastleRooms_v1_32x22";
    private const string ResourcePrefix = "FantasiaJapanCastle/";

    private readonly List<Rect> _blockedRects = new List<Rect>();
    private bool _boundsBuilt;

    public int MapWidth => mapWidth;
    public int MapHeight => mapHeight;
    public Vector2 ExitTriggerLocal => GridToLocal(0.25f, 11.5f);
    public Vector2 ExitSpawnLocal => GridToLocal(2.0f, 11.5f);
    public Vector2 ThroneLocal => GridToLocal(15.5f, 2.2f);
    public Vector2 CenterLocal => GridToLocal(mapWidth * 0.5f, mapHeight * 0.5f);

    private void EnforceExpandedDimensions()
    {
        if (mapWidth < 32) mapWidth = 32;
        if (mapHeight < 22) mapHeight = 22;
    }

    private void EnsureSpritesLoaded()
    {
        if (floorCedar == null) floorCedar = Resources.Load<Sprite>(ResourcePrefix + "jp_floor_cedar");
        if (floorTatami == null) floorTatami = Resources.Load<Sprite>(ResourcePrefix + "jp_floor_tatami");
        if (floorDais == null) floorDais = Resources.Load<Sprite>(ResourcePrefix + "jp_floor_dais");
        if (carpetSakura == null) carpetSakura = Resources.Load<Sprite>(ResourcePrefix + "jp_carpet_sakura");
        if (wallSE == null) wallSE = Resources.Load<Sprite>(ResourcePrefix + "jp_wall_se");
        if (wallSW == null) wallSW = Resources.Load<Sprite>(ResourcePrefix + "jp_wall_sw");
        if (shojiSE == null) shojiSE = Resources.Load<Sprite>(ResourcePrefix + "jp_shoji_se");
        if (shojiSW == null) shojiSW = Resources.Load<Sprite>(ResourcePrefix + "jp_shoji_sw");
        if (doorSE == null) doorSE = Resources.Load<Sprite>(ResourcePrefix + "jp_door_se");
        if (shogunThroneSprite == null) shogunThroneSprite = Resources.Load<Sprite>(ResourcePrefix + "jp_shogun_throne");
        if (pillarSprite == null) pillarSprite = Resources.Load<Sprite>(ResourcePrefix + "jp_pillar");
        if (lanternSprite == null) lanternSprite = Resources.Load<Sprite>(ResourcePrefix + "jp_lantern");
        if (armorStandSprite == null) armorStandSprite = Resources.Load<Sprite>(ResourcePrefix + "jp_armor_stand");
        if (teaTableSprite == null) teaTableSprite = Resources.Load<Sprite>(ResourcePrefix + "jp_tea_table");
        if (bonsaiStandSprite == null) bonsaiStandSprite = Resources.Load<Sprite>(ResourcePrefix + "jp_bonsai_stand");
        if (chestSprite == null) chestSprite = Resources.Load<Sprite>(ResourcePrefix + "jp_chest");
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

        if (floorCedar == null)
        {
            Debug.LogWarning("[FantasiaJapanCastleMap25D] Missing floor sprites in Resources/FantasiaJapanCastle/.");
            return;
        }

        GameObject root = new GameObject(GeneratedContainerName);
        root.transform.SetParent(transform, false);
        new GameObject(LayoutVersionTag).transform.SetParent(root.transform, false);
        Transform terrain = new GameObject("Terrain").transform; terrain.SetParent(root.transform, false);
        Transform carpets = new GameObject("Carpets").transform; carpets.SetParent(root.transform, false);
        Transform walls = new GameObject("Walls").transform; walls.SetParent(root.transform, false);
        Transform props = new GameObject("Props").transform; props.SetParent(root.transform, false);

        // 1. Lacquered keyaki cedar halls, royal tatami tea/samurai chambers & ebony-gold Shogun dais
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int sx = Mathf.Max(0, sum - (mapHeight - 1));
            int ex = Mathf.Min(mapWidth - 1, sum);
            for (int gx = sx; gx <= ex; gx++)
            {
                int gy = sum - gx;
                bool isShogunDais = gx >= 13 && gx <= 18 && gy >= 1 && gy <= 4;
                bool isTeaRoom = gx >= 1 && gx <= 8 && gy >= 1 && gy <= 6;
                bool isAudienceTatami = gx >= 11 && gx <= 20 && gy >= 5 && gy <= 14;
                bool isSamuraiHall = gx >= 23 && gx <= 30 && gy >= 12 && gy <= 20;
                bool isSwLounge = gx >= 2 && gx <= 8 && gy >= 16 && gy <= 20;

                Sprite s;
                if (isShogunDais && floorDais != null) s = floorDais;
                else if ((isTeaRoom || isAudienceTatami || isSamuraiHall || isSwLounge) && floorTatami != null) s = floorTatami;
                else s = floorCedar;

                CreateSprite($"T_{gx}_{gy}", terrain, s, GridToLocal(gx, gy), 1f, -20000 + sum * 2);
            }
        }

        // 2. Imperial sakura-crimson carpets connecting all 5 halls
        if (carpetSakura != null)
        {
            for (int gx = 1; gx <= 29; gx++)
                CreateSprite($"Carpet_MainX_{gx}", carpets, carpetSakura, GridToLocal(gx + 0.5f, 11.5f), 1f, -18500 + gx);
            for (int gy = 3; gy <= 19; gy++)
            {
                if (gy == 11) continue;
                CreateSprite($"Carpet_NaveY_{gy}", carpets, carpetSakura, GridToLocal(15.5f, gy + 0.5f), 1f, -18400 + gy);
            }
            for (int gx = 16; gx <= 27; gx++)
                CreateSprite($"Carpet_Treas_{gx}", carpets, carpetSakura, GridToLocal(gx + 0.5f, 5.5f), 1f, -18300 + gx);
            for (int gx = 4; gx <= 14; gx++)
                CreateSprite($"Carpet_Tea_{gx}", carpets, carpetSakura, GridToLocal(gx + 0.5f, 4.5f), 1f, -18200 + gx);
        }

        // 3. Outer imperial vermilion & gold-leaf mural walls, glowing shoji windows & castle doors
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

        // 4. Interior partition walls (5 royal chambers, 3-tile wide doorways)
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

        // 5. ROOM 1 — CENTRAL SHOGUN AUDIENCE HALL (Đại Điện Tướng Quân)
        PlaceProp("Japan_Shogun_Throne", props, shogunThroneSprite, 15.5f, 2.2f, 1.18f);

        Vector2[] pillars =
        {
            new Vector2(12.2f, 6.8f),  new Vector2(18.8f, 6.8f),
            new Vector2(12.2f, 14.2f), new Vector2(18.8f, 14.2f),
            new Vector2(12.2f, 18.8f), new Vector2(18.8f, 18.8f),
            new Vector2(5.2f, 10.0f),  new Vector2(5.2f, 13.0f),
        };
        for (int i = 0; i < pillars.Length; i++)
            PlaceProp($"JapanPillar_{i + 1}", props, pillarSprite, pillars[i].x, pillars[i].y, 1.04f);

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
            PlaceProp($"JapanLantern_{i + 1}", props, lanternSprite, lanterns[i].x, lanterns[i].y, 0.80f);

        // 6. ROOM 2 — NW IMPERIAL TEA & BONSAI HALL (Phòng Trà Đạo Hoàng Gia)
        PlaceProp("JapanTeaTable_NW", props, teaTableSprite, 5.0f, 3.2f, 1.02f);
        PlaceProp("JapanBonsai_NW1", props, bonsaiStandSprite, 1.8f, 5.2f, 0.94f);
        PlaceProp("JapanBonsai_NW2", props, bonsaiStandSprite, 8.0f, 5.2f, 0.94f);

        // 7. ROOM 3 — NE IMPERIAL TREASURY (Kho Bảo Vật Hoàng Kim)
        PlaceProp("JapanChest_NE1", props, chestSprite, 24.4f, 2.2f, 0.92f);
        PlaceProp("JapanChest_NE2", props, chestSprite, 26.8f, 2.2f, 0.92f);
        PlaceProp("JapanChest_NE3", props, chestSprite, 29.2f, 2.2f, 0.92f);
        PlaceProp("JapanChest_NE4", props, chestSprite, 29.8f, 5.0f, 0.92f);
        PlaceProp("JapanChest_NE5", props, chestSprite, 29.8f, 7.8f, 0.92f);
        PlaceProp("JapanBonsai_NE", props, bonsaiStandSprite, 23.8f, 8.2f, 0.94f);

        // 8. ROOM 4 & 5 — SE SAMURAI ARMOR GALLERY & SW BLOSSOM LOUNGE
        Vector2[] armors =
        {
            new Vector2(24.2f, 13.8f), new Vector2(29.4f, 13.8f),
            new Vector2(24.2f, 18.8f), new Vector2(29.4f, 18.8f),
        };
        for (int i = 0; i < armors.Length; i++)
            PlaceProp($"JapanSamuraiArmor_{i + 1}", props, armorStandSprite, armors[i].x, armors[i].y, 0.98f);

        PlaceProp("JapanBonsai_SE", props, bonsaiStandSprite, 26.8f, 16.2f, 0.98f);
        PlaceProp("JapanTeaTable_SW", props, teaTableSprite, 4.8f, 18.2f, 1.00f);
        PlaceProp("JapanBonsai_SW", props, bonsaiStandSprite, 8.2f, 19.2f, 0.92f);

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

        // Shogun Throne
        _blockedRects.Add(new Rect(14.2f, 1.1f, 2.6f, 2.2f));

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

        // Tea Tables
        Vector2[] tables = { new Vector2(5.0f, 3.2f), new Vector2(4.8f, 18.2f) };
        for (int i = 0; i < tables.Length; i++)
            _blockedRects.Add(new Rect(tables[i].x - 1.1f, tables[i].y - 0.85f, 2.2f, 1.7f));

        // Bonsai Stands
        Vector2[] bonsais =
        {
            new Vector2(1.8f, 5.2f), new Vector2(8.0f, 5.2f),
            new Vector2(23.8f, 8.2f), new Vector2(26.8f, 16.2f), new Vector2(8.2f, 19.2f),
        };
        for (int i = 0; i < bonsais.Length; i++)
            _blockedRects.Add(new Rect(bonsais[i].x - 0.75f, bonsais[i].y - 0.75f, 1.5f, 1.5f));

        // Samurai Armor Stands
        Vector2[] armors =
        {
            new Vector2(24.2f, 13.8f), new Vector2(29.4f, 13.8f),
            new Vector2(24.2f, 18.8f), new Vector2(29.4f, 18.8f),
        };
        for (int i = 0; i < armors.Length; i++)
            _blockedRects.Add(new Rect(armors[i].x - 0.75f, armors[i].y - 0.75f, 1.5f, 1.5f));

        // Imperial Chests
        Vector2[] chests =
        {
            new Vector2(24.4f, 2.2f), new Vector2(26.8f, 2.2f), new Vector2(29.2f, 2.2f),
            new Vector2(29.8f, 5.0f), new Vector2(29.8f, 7.8f),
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
