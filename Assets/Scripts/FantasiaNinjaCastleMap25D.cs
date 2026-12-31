using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Grand multi-room 32x22 2:1 dimetric isometric Japanese Shinobi Castle Keep interior
/// ("Bên trong Thành Ninja" / Phủ Ảnh Mật Ẩn).
/// Entered from the front stairs of Ninja_Kage_Dojo in FantasiaNinjaRoot (grid 42, 14).
/// Divided into 5 spacious connected chambers with wide 3-tile doorways:
///   1. Tiền Sảnh Mật Ẩn (West Entrance Vestibule: gx=0..9, gy=8..15)
///   2. Võ Đường Nhẫn Giả (NW Shinobi Training Dojo: gx=0..9, gy=0..7)
///   3. Chính Điện Phủ Ảnh (Central Kage Audience Hall: gx=10..21, gy=0..15)
///   4. Mật Thất Quyển Trục (NE Secret Scroll & Strategy Chamber: gx=22..31, gy=0..10)
///   5. Kho Binh Khí & Mật Đạo (SE Shinobi Armory & Vault: gx=22..31, gy=11..21 + SW Guard Hall)
/// </summary>
[DisallowMultipleComponent]
public class FantasiaNinjaCastleMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Grid Size")]
    [SerializeField] private int mapWidth = 32;
    [SerializeField] private int mapHeight = 22;
    [SerializeField] private float tileStepX = 1.26f;
    [SerializeField] private float tileStepY = 0.63f;
    [SerializeField] private float sortScale = 100f;
    [SerializeField] private Material spriteMaterial;

    [Header("Floors & Carpet")]
    [SerializeField] private Sprite floorWood;
    [SerializeField] private Sprite floorTatami;
    [SerializeField] private Sprite floorDais;
    [SerializeField] private Sprite carpetCrimson;

    [Header("Walls, Shoji & Door")]
    [SerializeField] private Sprite wallSE;
    [SerializeField] private Sprite wallSW;
    [SerializeField] private Sprite shojiSE;
    [SerializeField] private Sprite shojiSW;
    [SerializeField] private Sprite doorSE;

    [Header("Shinobi Castle Props")]
    [SerializeField] private Sprite kageThroneSprite;
    [SerializeField] private Sprite pillarSprite;
    [SerializeField] private Sprite lanternSprite;
    [SerializeField] private Sprite weaponRackSprite;
    [SerializeField] private Sprite scrollTableSprite;
    [SerializeField] private Sprite armorStandSprite;
    [SerializeField] private Sprite chestSprite;

    private const string GeneratedContainerName = "GeneratedNinjaCastleInterior";
    private const string LayoutVersionTag = "__NinjaCastleRooms_v1_32x22";
    private const string ResourcePrefix = "FantasiaNinjaCastle/";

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
        if (floorWood == null) floorWood = Resources.Load<Sprite>(ResourcePrefix + "ninja_floor_wood");
        if (floorTatami == null) floorTatami = Resources.Load<Sprite>(ResourcePrefix + "ninja_floor_tatami");
        if (floorDais == null) floorDais = Resources.Load<Sprite>(ResourcePrefix + "ninja_floor_dais");
        if (carpetCrimson == null) carpetCrimson = Resources.Load<Sprite>(ResourcePrefix + "ninja_carpet_crimson");
        if (wallSE == null) wallSE = Resources.Load<Sprite>(ResourcePrefix + "ninja_wall_se");
        if (wallSW == null) wallSW = Resources.Load<Sprite>(ResourcePrefix + "ninja_wall_sw");
        if (shojiSE == null) shojiSE = Resources.Load<Sprite>(ResourcePrefix + "ninja_shoji_se");
        if (shojiSW == null) shojiSW = Resources.Load<Sprite>(ResourcePrefix + "ninja_shoji_sw");
        if (doorSE == null) doorSE = Resources.Load<Sprite>(ResourcePrefix + "ninja_door_se");
        if (kageThroneSprite == null) kageThroneSprite = Resources.Load<Sprite>(ResourcePrefix + "ninja_kage_throne");
        if (pillarSprite == null) pillarSprite = Resources.Load<Sprite>(ResourcePrefix + "ninja_pillar");
        if (lanternSprite == null) lanternSprite = Resources.Load<Sprite>(ResourcePrefix + "ninja_lantern");
        if (weaponRackSprite == null) weaponRackSprite = Resources.Load<Sprite>(ResourcePrefix + "ninja_weapon_rack");
        if (scrollTableSprite == null) scrollTableSprite = Resources.Load<Sprite>(ResourcePrefix + "ninja_scroll_table");
        if (armorStandSprite == null) armorStandSprite = Resources.Load<Sprite>(ResourcePrefix + "ninja_armor_stand");
        if (chestSprite == null) chestSprite = Resources.Load<Sprite>(ResourcePrefix + "ninja_chest");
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

        if (floorWood == null)
        {
            Debug.LogWarning("[FantasiaNinjaCastleMap25D] Missing floor sprites in Resources/FantasiaNinjaCastle/.");
            return;
        }

        GameObject root = new GameObject(GeneratedContainerName);
        root.transform.SetParent(transform, false);
        new GameObject(LayoutVersionTag).transform.SetParent(root.transform, false);
        Transform terrain = new GameObject("Terrain").transform; terrain.SetParent(root.transform, false);
        Transform carpets = new GameObject("Carpets").transform; carpets.SetParent(root.transform, false);
        Transform walls = new GameObject("Walls").transform; walls.SetParent(root.transform, false);
        Transform props = new GameObject("Props").transform; props.SetParent(root.transform, false);

        // 1. Dark cedar corridors, woven tatami dojo/audience mats & raised Kage dais
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int sx = Mathf.Max(0, sum - (mapHeight - 1));
            int ex = Mathf.Min(mapWidth - 1, sum);
            for (int gx = sx; gx <= ex; gx++)
            {
                int gy = sum - gx;
                bool isDais = gx >= 13 && gx <= 18 && gy >= 1 && gy <= 4;
                bool isDojoMat = gx >= 1 && gx <= 8 && gy >= 1 && gy <= 6;
                bool isAudienceMat = gx >= 11 && gx <= 20 && gy >= 5 && gy <= 14;
                bool isScrollMat = gx >= 23 && gx <= 30 && gy >= 1 && gy <= 9;
                bool isSwGuardMat = gx >= 2 && gx <= 8 && gy >= 16 && gy <= 20;

                Sprite s;
                if (isDais && floorDais != null) s = floorDais;
                else if ((isDojoMat || isAudienceMat || isScrollMat || isSwGuardMat) && floorTatami != null) s = floorTatami;
                else s = floorWood;

                CreateSprite($"T_{gx}_{gy}", terrain, s, GridToLocal(gx, gy), 1f, -20000 + sum * 2);
            }
        }

        // 2. Crimson shinobi ceremonial runners through every doorway
        if (carpetCrimson != null)
        {
            for (int gx = 1; gx <= 29; gx++)
                CreateSprite($"Carpet_MainX_{gx}", carpets, carpetCrimson, GridToLocal(gx + 0.5f, 11.5f), 1f, -18500 + gx);
            for (int gy = 3; gy <= 19; gy++)
            {
                if (gy == 11) continue;
                CreateSprite($"Carpet_NaveY_{gy}", carpets, carpetCrimson, GridToLocal(15.5f, gy + 0.5f), 1f, -18400 + gy);
            }
            for (int gx = 16; gx <= 27; gx++)
                CreateSprite($"Carpet_Scroll_{gx}", carpets, carpetCrimson, GridToLocal(gx + 0.5f, 5.5f), 1f, -18300 + gx);
            for (int gx = 4; gx <= 14; gx++)
                CreateSprite($"Carpet_Dojo_{gx}", carpets, carpetCrimson, GridToLocal(gx + 0.5f, 4.5f), 1f, -18200 + gx);
        }

        // 3. Outer plaster/timber castle walls, glowing shoji screens & exit castle door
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

        // 4. Interior partition walls dividing the Kage Castle into 5 connected chambers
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

        // 5. ROOM 1 — CENTRAL KAGE AUDIENCE HALL (Chính Điện Phủ Ảnh)
        PlaceProp("Ninja_Kage_Throne", props, kageThroneSprite, 15.5f, 2.2f, 1.18f);

        Vector2[] pillars =
        {
            new Vector2(12.2f, 6.8f),  new Vector2(18.8f, 6.8f),
            new Vector2(12.2f, 14.2f), new Vector2(18.8f, 14.2f),
            new Vector2(12.2f, 18.8f), new Vector2(18.8f, 18.8f),
            new Vector2(5.2f, 10.0f),  new Vector2(5.2f, 13.0f),
        };
        for (int i = 0; i < pillars.Length; i++)
            PlaceProp($"NinjaPillar_{i + 1}", props, pillarSprite, pillars[i].x, pillars[i].y, 1.04f);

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
            PlaceProp($"NinjaLantern_{i + 1}", props, lanternSprite, lanterns[i].x, lanterns[i].y, 0.80f);

        // 6. ROOM 2 — NW SHINOBI TRAINING DOJO (Võ Đường Nhẫn Giả)
        PlaceProp("NinjaWeaponRack_NW1", props, weaponRackSprite, 3.6f, 2.4f, 0.96f);
        PlaceProp("NinjaWeaponRack_NW2", props, weaponRackSprite, 6.4f, 2.4f, 0.96f);
        PlaceProp("NinjaArmor_NW", props, armorStandSprite, 1.8f, 5.2f, 0.92f);

        // 7. ROOM 3 — NE SECRET SCROLL & STRATEGY CHAMBER (Mật Thất Quyển Trục)
        PlaceProp("NinjaScrollTable_NE1", props, scrollTableSprite, 25.5f, 3.2f, 1.00f);
        PlaceProp("NinjaScrollTable_NE2", props, scrollTableSprite, 25.5f, 8.0f, 0.96f);
        PlaceProp("NinjaChest_NE1", props, chestSprite, 29.5f, 2.4f, 0.92f);
        PlaceProp("NinjaChest_NE2", props, chestSprite, 29.5f, 5.4f, 0.92f);
        PlaceProp("NinjaChest_NE3", props, chestSprite, 29.5f, 8.2f, 0.92f);

        // 8. ROOM 4 & 5 — SE SHINOBI ARMORY & SW GUARD HALL
        Vector2[] armors =
        {
            new Vector2(24.2f, 13.8f), new Vector2(29.4f, 13.8f),
            new Vector2(24.2f, 18.8f), new Vector2(29.4f, 18.8f),
            new Vector2(2.6f, 18.2f),  new Vector2(6.8f, 18.2f),
        };
        for (int i = 0; i < armors.Length; i++)
            PlaceProp($"NinjaArmorStand_{i + 1}", props, armorStandSprite, armors[i].x, armors[i].y, 0.96f);

        PlaceProp("NinjaWeaponRack_SE", props, weaponRackSprite, 26.8f, 16.4f, 0.98f);
        PlaceProp("NinjaChest_SW", props, chestSprite, 4.7f, 19.6f, 0.92f);

        _boundsBuilt = false;
        EnsureBounds();
    }

    private void EnsureBounds()
    {
        if (_boundsBuilt) return;
        _blockedRects.Clear();

        // Interior partition wall collision strips (wide 3-tile doorways stay completely open!)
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

        // Kage Throne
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

        // Weapon Racks
        Vector2[] racks =
        {
            new Vector2(3.6f, 2.4f), new Vector2(6.4f, 2.4f), new Vector2(26.8f, 16.4f),
        };
        for (int i = 0; i < racks.Length; i++)
            _blockedRects.Add(new Rect(racks[i].x - 0.95f, racks[i].y - 0.75f, 1.9f, 1.5f));

        // Scroll Tables
        Vector2[] tables = { new Vector2(25.5f, 3.2f), new Vector2(25.5f, 8.0f) };
        for (int i = 0; i < tables.Length; i++)
            _blockedRects.Add(new Rect(tables[i].x - 1.05f, tables[i].y - 0.85f, 2.1f, 1.7f));

        // Armor Stands
        Vector2[] armors =
        {
            new Vector2(1.8f, 5.2f),
            new Vector2(24.2f, 13.8f), new Vector2(29.4f, 13.8f),
            new Vector2(24.2f, 18.8f), new Vector2(29.4f, 18.8f),
            new Vector2(2.6f, 18.2f),  new Vector2(6.8f, 18.2f),
        };
        for (int i = 0; i < armors.Length; i++)
            _blockedRects.Add(new Rect(armors[i].x - 0.75f, armors[i].y - 0.75f, 1.5f, 1.5f));

        // Chests
        Vector2[] chests =
        {
            new Vector2(29.5f, 2.4f), new Vector2(29.5f, 5.4f),
            new Vector2(29.5f, 8.2f), new Vector2(4.7f, 19.6f),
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
