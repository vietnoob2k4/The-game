using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Regal multi-room 32x22 2:1 dimetric isometric Ancient Vietnamese Imperial Palace interior
/// ("Bên trong Hoàng Cung Vạn Xuân" / Đại Điện Thái Hòa Vạn Xuân).
/// Entered from the grand front steps of VanXuan_Imperial_Hall in FantasiaVanXuanRoot (grid 18.6, 54.0).
/// Divided into 5 opulent connected chambers with wide 3-tile doorways:
///   1. Tiền Sảnh Thái Hòa (West Imperial Vestibule: gx=0..9, gy=8..15)
///   2. Ngự Thư Phòng (NW Imperial Study & Calligraphy Hall: gx=0..9, gy=0..7)
///   3. Chính Điện Thái Hòa (Central Dragon Throne Hall: gx=10..21, gy=0..21)
///   4. Ngự Khố Hoàng Kim (NE Imperial Treasury: gx=22..31, gy=0..10)
///   5. Cấm Vệ Đường & Phòng Ngự Yến (SE Royal Guard Hall + SW Tết Banquet Pavilion)
/// </summary>
[DisallowMultipleComponent]
public class FantasiaVanXuanPalaceMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Grid Size")]
    [SerializeField] private int mapWidth = 32;
    [SerializeField] private int mapHeight = 22;
    [SerializeField] private float tileStepX = 1.26f;
    [SerializeField] private float tileStepY = 0.63f;
    [SerializeField] private float sortScale = 100f;
    [SerializeField] private Material spriteMaterial;

    [Header("Floors & Carpet")]
    [SerializeField] private Sprite floorTerracotta;
    [SerializeField] private Sprite floorJade;
    [SerializeField] private Sprite floorDais;
    [SerializeField] private Sprite carpetImperial;

    [Header("Walls, Windows & Door")]
    [SerializeField] private Sprite wallSE;
    [SerializeField] private Sprite wallSW;
    [SerializeField] private Sprite windowSE;
    [SerializeField] private Sprite windowSW;
    [SerializeField] private Sprite doorSE;

    [Header("Ancient Vietnamese Imperial Props")]
    [SerializeField] private Sprite dragonThroneSprite;
    [SerializeField] private Sprite pillarSprite;
    [SerializeField] private Sprite dongSonDrumSprite;
    [SerializeField] private Sprite incenseBurnerSprite;
    [SerializeField] private Sprite lanternSprite;
    [SerializeField] private Sprite banquetTableSprite;
    [SerializeField] private Sprite scrollDeskSprite;
    [SerializeField] private Sprite treasureChestSprite;
    [SerializeField] private Sprite weaponRackSprite;
    [SerializeField] private Sprite potDaoSprite;
    [SerializeField] private Sprite potMaiSprite;
    [SerializeField] private Sprite potQuatSprite;

    private const string GeneratedContainerName = "GeneratedVanXuanPalaceInterior";
    private const string LayoutVersionTag = "__VanXuanPalaceRooms_v1_32x22";
    private const string ResourcePrefix = "FantasiaVanXuanPalace/";

    private readonly List<Rect> _blockedRects = new List<Rect>();
    private bool _boundsBuilt;

    public int MapWidth => mapWidth;
    public int MapHeight => mapHeight;
    public Vector2 ExitTriggerLocal => GridToLocal(0.25f, 11.5f);
    public Vector2 ExitSpawnLocal => GridToLocal(2.0f, 11.5f);
    public Vector2 ThroneLocal => GridToLocal(15.5f, 2.3f);
    public Vector2 CenterLocal => GridToLocal(mapWidth * 0.5f, mapHeight * 0.5f);

    private void EnforceExpandedDimensions()
    {
        if (mapWidth < 32) mapWidth = 32;
        if (mapHeight < 22) mapHeight = 22;
    }

    private void EnsureSpritesLoaded()
    {
        if (floorTerracotta == null) floorTerracotta = Resources.Load<Sprite>(ResourcePrefix + "vxp_floor_terracotta");
        if (floorJade == null) floorJade = Resources.Load<Sprite>(ResourcePrefix + "vxp_floor_jade");
        if (floorDais == null) floorDais = Resources.Load<Sprite>(ResourcePrefix + "vxp_floor_dais");
        if (carpetImperial == null) carpetImperial = Resources.Load<Sprite>(ResourcePrefix + "vxp_carpet_imperial");
        if (wallSE == null) wallSE = Resources.Load<Sprite>(ResourcePrefix + "vxp_wall_se");
        if (wallSW == null) wallSW = Resources.Load<Sprite>(ResourcePrefix + "vxp_wall_sw");
        if (windowSE == null) windowSE = Resources.Load<Sprite>(ResourcePrefix + "vxp_window_se");
        if (windowSW == null) windowSW = Resources.Load<Sprite>(ResourcePrefix + "vxp_window_sw");
        if (doorSE == null) doorSE = Resources.Load<Sprite>(ResourcePrefix + "vxp_door_se");
        if (dragonThroneSprite == null) dragonThroneSprite = Resources.Load<Sprite>(ResourcePrefix + "vxp_dragon_throne");
        if (pillarSprite == null) pillarSprite = Resources.Load<Sprite>(ResourcePrefix + "vxp_pillar");
        if (dongSonDrumSprite == null) dongSonDrumSprite = Resources.Load<Sprite>(ResourcePrefix + "vxp_dongson_drum");
        if (incenseBurnerSprite == null) incenseBurnerSprite = Resources.Load<Sprite>(ResourcePrefix + "vxp_incense_burner");
        if (lanternSprite == null) lanternSprite = Resources.Load<Sprite>(ResourcePrefix + "vxp_lantern");
        if (banquetTableSprite == null) banquetTableSprite = Resources.Load<Sprite>(ResourcePrefix + "vxp_banquet_table");
        if (scrollDeskSprite == null) scrollDeskSprite = Resources.Load<Sprite>(ResourcePrefix + "vxp_scroll_desk");
        if (treasureChestSprite == null) treasureChestSprite = Resources.Load<Sprite>(ResourcePrefix + "vxp_treasure_chest");
        if (weaponRackSprite == null) weaponRackSprite = Resources.Load<Sprite>(ResourcePrefix + "vxp_weapon_rack");
        if (potDaoSprite == null) potDaoSprite = Resources.Load<Sprite>(ResourcePrefix + "vxp_pot_dao");
        if (potMaiSprite == null) potMaiSprite = Resources.Load<Sprite>(ResourcePrefix + "vxp_pot_mai");
        if (potQuatSprite == null) potQuatSprite = Resources.Load<Sprite>(ResourcePrefix + "vxp_pot_quat");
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

        if (floorTerracotta == null)
        {
            Debug.LogWarning("[FantasiaVanXuanPalaceMap25D] Missing floor sprites in Resources/FantasiaVanXuanPalace/.");
            return;
        }

        GameObject root = new GameObject(GeneratedContainerName);
        root.transform.SetParent(transform, false);
        new GameObject(LayoutVersionTag).transform.SetParent(root.transform, false);
        Transform terrain = new GameObject("Terrain").transform; terrain.SetParent(root.transform, false);
        Transform carpets = new GameObject("Carpets").transform; carpets.SetParent(root.transform, false);
        Transform walls = new GameObject("Walls").transform; walls.SetParent(root.transform, false);
        Transform props = new GameObject("Props").transform; props.SetParent(root.transform, false);

        // 1. Bát Tràng terracotta paving, cream-jade marble chambers & gilded crimson throne dais
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int sx = Mathf.Max(0, sum - (mapHeight - 1));
            int ex = Mathf.Min(mapWidth - 1, sum);
            for (int gx = sx; gx <= ex; gx++)
            {
                int gy = sum - gx;
                bool isThroneDais = gx >= 13 && gx <= 18 && gy >= 1 && gy <= 4;
                bool isStudyHall = gx >= 1 && gx <= 8 && gy >= 1 && gy <= 6;
                bool isCentralMarble = gx >= 11 && gx <= 20 && gy >= 5 && gy <= 15;
                bool isTreasuryVault = gx >= 23 && gx <= 30 && gy >= 1 && gy <= 9;
                bool isGuardHall = gx >= 23 && gx <= 30 && gy >= 12 && gy <= 20;
                bool isBanquetHall = gx >= 2 && gx <= 8 && gy >= 16 && gy <= 20;

                Sprite s;
                if (isThroneDais && floorDais != null) s = floorDais;
                else if ((isStudyHall || isCentralMarble || isTreasuryVault || isGuardHall || isBanquetHall) && floorJade != null) s = floorJade;
                else s = floorTerracotta;

                CreateSprite($"T_{gx}_{gy}", terrain, s, GridToLocal(gx, gy), 1f, -20000 + sum * 2);
            }
        }

        // 2. Crimson-and-gold Đông Sơn imperial carpets leading cleanly through open doorways
        if (carpetImperial != null)
        {
            // Main royal entrance carpet from Grand Palace Doors into Chính Điện Thái Hòa
            for (int gx = 1; gx <= 19; gx++)
                CreateSprite($"Carpet_MainX_{gx}", carpets, carpetImperial, GridToLocal(gx + 0.5f, 11.5f), 1f, -18500 + gx);
            // Central ceremonial nave straight from the Dragon Throne dais
            for (int gy = 4; gy <= 19; gy++)
            {
                if (gy == 11) continue;
                CreateSprite($"Carpet_NaveY_{gy}", carpets, carpetImperial, GridToLocal(15.5f, gy + 0.5f), 1f, -18400 + gy);
            }
            // Branch west into Ngự Thư Phòng (through Doorway W-N: gy=2.2..6.0)
            for (int gx = 5; gx <= 14; gx++)
                CreateSprite($"Carpet_Study_{gx}", carpets, carpetImperial, GridToLocal(gx + 0.5f, 4.5f), 1f, -18300 + gx);
            // Branch east into Ngự Khố Hoàng Kim (through Doorway E-N: gy=3.8..7.5)
            for (int gx = 16; gx <= 27; gx++)
                CreateSprite($"Carpet_Treas_{gx}", carpets, carpetImperial, GridToLocal(gx + 0.5f, 5.5f), 1f, -18200 + gx);
            // Branch southeast into Cấm Vệ Đường (through Doorway E-S: gy=13.8..17.5)
            for (int gx = 16; gx <= 27; gx++)
                CreateSprite($"Carpet_Guard_{gx}", carpets, carpetImperial, GridToLocal(gx + 0.5f, 15.5f), 1f, -18100 + gx);
            // Branch southwest into Phòng Ngự Yến (through wide SW arch: gy=15.9..21.2)
            for (int gx = 8; gx <= 14; gx++)
                CreateSprite($"Carpet_Banquet_{gx}", carpets, carpetImperial, GridToLocal(gx + 0.5f, 18.5f), 1f, -18000 + gx);
        }

        // 3. Outer vermilion-gold imperial walls, sunlit lattice windows & Grand Palace Doors
        for (int gy = 0; gy < mapHeight; gy += 2)
        {
            Sprite ws = (gy == 10) ? doorSE : ((gy == 2 || gy == 6 || gy == 14 || gy == 18) ? windowSE : wallSE);
            PlaceWall($"Wall_L_{gy}", walls, ws, -0.5f, gy + 0.5f, -24);
        }
        for (int gx = 0; gx < mapWidth; gx += 2)
        {
            Sprite ws = (gx == 4 || gx == 10 || gx == 16 || gx == 22 || gx == 28) ? windowSW : wallSW;
            PlaceWall($"Wall_R_{gx}", walls, ws, gx + 0.5f, -0.5f, -24);
        }

        // 4. Interior partition walls (5 imperial chambers with wide 3+ tile doorways)
        int[] westWallYs = { 0, 6, 8, 14 };
        foreach (int gy in westWallYs)
            PlaceWall($"IntWall_W_{gy}", walls, wallSE, 9.5f, gy + 0.5f, -10);

        int[] nwWallXs = { 0, 2, 7 };
        foreach (int gx in nwWallXs)
            PlaceWall($"IntWall_NW_{gx}", walls, windowSW, gx + 0.5f, 7.5f, -10);

        int[] eastWallYs = { 0, 2, 8, 10, 12, 18, 20 };
        foreach (int gy in eastWallYs)
            PlaceWall($"IntWall_E_{gy}", walls, wallSE, 21.5f, gy + 0.5f, -10);

        int[] neWallXs = { 22, 24, 28, 30 };
        foreach (int gx in neWallXs)
            PlaceWall($"IntWall_NE_{gx}", walls, windowSW, gx + 0.5f, 10.5f, -10);

        // 5. ROOM 1 — CHÍNH ĐIỆN THÁI HÒA & TIỀN SẢNH (Central Dragon Throne Hall & Vestibule)
        PlaceProp("VX_Dragon_Throne", props, dragonThroneSprite, 15.5f, 2.3f, 1.16f);

        // Iconic bronze Đông Sơn drums flanking the imperial dais steps (clear of side carpets)
        PlaceProp("VX_DongSon_ThroneL", props, dongSonDrumSprite, 12.2f, 3.2f, 0.94f);
        PlaceProp("VX_DongSon_ThroneR", props, dongSonDrumSprite, 18.8f, 3.2f, 0.94f);

        // Ornate gilded tripod incense censers flanking the throne approach & vestibule arch
        PlaceProp("VX_Incense_HallL", props, incenseBurnerSprite, 12.2f, 9.2f, 0.90f);
        PlaceProp("VX_Incense_HallR", props, incenseBurnerSprite, 18.8f, 9.2f, 0.90f);
        PlaceProp("VX_Incense_VestL", props, incenseBurnerSprite, 7.8f, 9.4f, 0.88f);
        PlaceProp("VX_Incense_VestR", props, incenseBurnerSprite, 7.8f, 13.6f, 0.88f);

        // Vermilion ironwood palace columns with vertical gold couplet plaques
        Vector2[] pillars =
        {
            new Vector2(12.0f, 6.8f),  new Vector2(19.0f, 6.8f),
            new Vector2(12.0f, 13.6f), new Vector2(19.0f, 13.6f),
            new Vector2(12.0f, 19.2f), new Vector2(19.0f, 19.2f),
            new Vector2(5.4f, 9.6f),   new Vector2(5.4f, 13.4f),
        };
        for (int i = 0; i < pillars.Length; i++)
            PlaceProp($"VX_Pillar_{i + 1}", props, pillarSprite, pillars[i].x, pillars[i].y, 1.02f);

        // Warm glowing hexagonal palace floor lanterns (spaced cleanly from censers, pots & weapon racks)
        Vector2[] lanterns =
        {
            new Vector2(13.2f, 1.6f),  new Vector2(17.8f, 1.6f),
            new Vector2(14.0f, 9.8f),  new Vector2(17.0f, 9.8f),
            new Vector2(13.4f, 16.2f), new Vector2(17.6f, 16.2f),
            new Vector2(3.4f, 10.0f),  new Vector2(3.4f, 13.0f),
            new Vector2(7.8f, 1.8f),   new Vector2(23.0f, 1.6f),
            new Vector2(30.2f, 1.6f),  new Vector2(22.8f, 16.8f),
            new Vector2(30.2f, 16.8f), new Vector2(8.2f, 16.6f),
        };
        for (int i = 0; i < lanterns.Length; i++)
            PlaceProp($"VX_Lantern_{i + 1}", props, lanternSprite, lanterns[i].x, lanterns[i].y, 0.80f);

        // Festive Tết Imperial Đào, Mai & Quất blossom pots in the main hall & vestibule
        PlaceProp("VX_PotDao_ThroneL", props, potDaoSprite, 11.4f, 1.8f, 0.86f);
        PlaceProp("VX_PotMai_ThroneR", props, potMaiSprite, 19.6f, 1.8f, 0.86f);
        PlaceProp("VX_PotMai_VestN", props, potMaiSprite, 1.8f, 8.8f, 0.82f);
        PlaceProp("VX_PotDao_VestS", props, potDaoSprite, 1.8f, 14.8f, 0.82f);
        PlaceProp("VX_PotQuat_SouthL", props, potQuatSprite, 13.6f, 20.4f, 0.84f);
        PlaceProp("VX_PotQuat_SouthR", props, potQuatSprite, 17.4f, 20.4f, 0.84f);

        // 6. ROOM 2 — NGỰ THƯ PHÒNG (NW Imperial Study & Calligraphy Hall)
        PlaceProp("VX_ScrollDesk_NW", props, scrollDeskSprite, 4.8f, 2.6f, 1.04f);
        PlaceProp("VX_Incense_NW", props, incenseBurnerSprite, 2.0f, 2.2f, 0.86f);
        PlaceProp("VX_PotDao_NW", props, potDaoSprite, 1.8f, 5.4f, 0.84f);

        // 7. ROOM 3 — NGỰ KHỐ HOÀNG KIM (NE Imperial Treasury)
        PlaceProp("VX_Chest_NE1", props, treasureChestSprite, 24.2f, 2.2f, 0.94f);
        PlaceProp("VX_Chest_NE2", props, treasureChestSprite, 27.0f, 2.2f, 0.94f);
        PlaceProp("VX_Chest_NE3", props, treasureChestSprite, 29.6f, 2.4f, 0.94f);
        PlaceProp("VX_Chest_NE4", props, treasureChestSprite, 29.6f, 5.6f, 0.94f);
        PlaceProp("VX_PotQuat_NE", props, potQuatSprite, 29.6f, 8.6f, 0.84f);
        PlaceProp("VX_DongSon_NE", props, dongSonDrumSprite, 23.6f, 8.4f, 0.92f);

        // 8. ROOM 4 — CẤM VỆ ĐƯỜNG (SE Royal Guard & Ceremonial Arms Hall)
        Vector2[] racks =
        {
            new Vector2(24.0f, 13.4f), new Vector2(29.4f, 13.4f),
            new Vector2(24.0f, 18.8f), new Vector2(29.4f, 18.8f),
        };
        for (int i = 0; i < racks.Length; i++)
            PlaceProp($"VX_WeaponRack_{i + 1}", props, weaponRackSprite, racks[i].x, racks[i].y, 0.96f);
        PlaceProp("VX_DongSon_SE", props, dongSonDrumSprite, 26.8f, 19.2f, 0.94f);

        // 9. ROOM 5 — PHÒNG NGỰ YẾN TẾT CỔ (SW Imperial Tết Banquet Pavilion)
        PlaceProp("VX_BanquetTable_SW", props, banquetTableSprite, 5.0f, 18.4f, 1.06f);
        PlaceProp("VX_PotDao_SW", props, potDaoSprite, 1.8f, 17.4f, 0.82f);
        PlaceProp("VX_PotMai_SW", props, potMaiSprite, 1.8f, 20.0f, 0.82f);
        PlaceProp("VX_PotQuat_SW", props, potQuatSprite, 8.4f, 19.8f, 0.82f);

        _boundsBuilt = false;
        EnsureBounds();
    }

    private void EnsureBounds()
    {
        if (_boundsBuilt) return;
        _blockedRects.Clear();

        // Interior partition walls (matching the wide 3+ tile doorways)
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

        // Imperial Dragon Throne
        _blockedRects.Add(new Rect(14.1f, 1.1f, 2.8f, 2.4f));

        // Pillars
        Vector2[] pillars =
        {
            new Vector2(12.0f, 6.8f),  new Vector2(19.0f, 6.8f),
            new Vector2(12.0f, 13.6f), new Vector2(19.0f, 13.6f),
            new Vector2(12.0f, 19.2f), new Vector2(19.0f, 19.2f),
            new Vector2(5.4f, 9.6f),   new Vector2(5.4f, 13.4f),
        };
        for (int i = 0; i < pillars.Length; i++)
            _blockedRects.Add(new Rect(pillars[i].x - 0.65f, pillars[i].y - 0.65f, 1.3f, 1.3f));

        // Bronze Đông Sơn drums
        Vector2[] drums =
        {
            new Vector2(12.2f, 3.2f), new Vector2(18.8f, 3.2f),
            new Vector2(23.6f, 8.4f), new Vector2(26.8f, 19.2f),
        };
        for (int i = 0; i < drums.Length; i++)
            _blockedRects.Add(new Rect(drums[i].x - 0.68f, drums[i].y - 0.68f, 1.36f, 1.36f));

        // Incense censers
        Vector2[] censers =
        {
            new Vector2(12.2f, 9.2f), new Vector2(18.8f, 9.2f),
            new Vector2(7.8f, 9.4f),  new Vector2(7.8f, 13.6f),
            new Vector2(2.0f, 2.2f),
        };
        for (int i = 0; i < censers.Length; i++)
            _blockedRects.Add(new Rect(censers[i].x - 0.58f, censers[i].y - 0.58f, 1.16f, 1.16f));

        // Study Scroll Desk & SW Banquet Table
        _blockedRects.Add(new Rect(4.8f - 1.1f, 2.6f - 0.85f, 2.2f, 1.7f));
        _blockedRects.Add(new Rect(5.0f - 1.2f, 18.4f - 0.95f, 2.4f, 1.9f));

        // Imperial Treasury Chests
        Vector2[] chests =
        {
            new Vector2(24.2f, 2.2f), new Vector2(27.0f, 2.2f),
            new Vector2(29.6f, 2.4f), new Vector2(29.6f, 5.6f),
        };
        for (int i = 0; i < chests.Length; i++)
            _blockedRects.Add(new Rect(chests[i].x - 0.72f, chests[i].y - 0.72f, 1.44f, 1.44f));

        // Ceremonial Weapon Racks
        Vector2[] racks =
        {
            new Vector2(24.0f, 13.4f), new Vector2(29.4f, 13.4f),
            new Vector2(24.0f, 18.8f), new Vector2(29.4f, 18.8f),
        };
        for (int i = 0; i < racks.Length; i++)
            _blockedRects.Add(new Rect(racks[i].x - 0.75f, racks[i].y - 0.75f, 1.5f, 1.5f));

        // Festive Tết Blossom & Kumquat Pots
        Vector2[] pots =
        {
            new Vector2(11.4f, 1.8f), new Vector2(19.6f, 1.8f),
            new Vector2(1.8f, 8.8f),  new Vector2(1.8f, 14.8f),
            new Vector2(13.6f, 20.4f), new Vector2(17.4f, 20.4f),
            new Vector2(1.8f, 5.4f),  new Vector2(29.6f, 8.6f),
            new Vector2(1.8f, 17.4f), new Vector2(1.8f, 20.0f), new Vector2(8.4f, 19.8f),
        };
        for (int i = 0; i < pots.Length; i++)
            _blockedRects.Add(new Rect(pots[i].x - 0.62f, pots[i].y - 0.62f, 1.24f, 1.24f));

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
