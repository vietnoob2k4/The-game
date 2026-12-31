using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Colossal 108x108 isometric Ancient Vietnamese Tet City ("Vạn Xuân Thành") — the largest
/// map in Fantasia Chronicles! Accessed via the Tam Quan Gate on the SW rim of FantasiaForest
/// (grid 46.0, 69.0). Year-round Lunar New Year spring celebration featuring:
/// - Monumental Cổng Tam Quan Vạn Xuân (northeast entry gate returning to FantasiaForest's SW gate)
/// - Endless Orchards of Đào Phai, Đào Bích (Peach Blossoms), Mai Vàng (Apricot Blossoms), and Cây Quất Tết (Kumquats)
/// - Hồ Xuân Thủy (emerald lotus lake inspired by Hồ Gươm) with Tháp Đình island pavilion & crimson arched bridges
/// - Grand Hội Hoa Xuân Plaza (Tết Flower Festival & Chợ Tết Cổ market stalls facing inward)
/// - Hoàng Thành Vạn Xuân (NW Imperial Citadel crowned by Đại Đình Vạn Xuân facing SE across the lotus canal)
/// - Historic Old Quarter streets (every house & artisan forge oriented cleanly toward the street it borders)
/// - Gently drifting pink đào & golden mai blossom petals year-round!
/// </summary>
[DisallowMultipleComponent]
public class FantasiaVanXuanMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Colossal Map Size (108x108 = Largest in Game)")]
    [SerializeField, Min(64)] private int mapWidth = 108;
    [SerializeField, Min(64)] private int mapHeight = 108;
    [SerializeField] private int seed = 20260129;

    [Header("Tile Spacing (2:1 Isometric)")]
    [SerializeField] private float tileStepX = 0.94f;
    [SerializeField] private float tileStepY = 0.47f;
    [SerializeField] private float sortScale = 100f;

    [Header("Terrain & Flora")]
    [SerializeField] private Material spriteMaterial;
    [SerializeField] private Sprite[] groundSprites;
    [SerializeField] private Sprite pathSprite;
    [SerializeField] private Sprite waterSprite;
    [SerializeField] private Sprite[] decorSprites;

    [Header("Signature Tet Trees (Đào, Quất, Mai)")]
    [SerializeField] private Sprite daoPhaiTreeSprite;
    [SerializeField] private Sprite daoBichTreeSprite;
    [SerializeField] private Sprite daoPotSprite;
    [SerializeField] private Sprite maiVangTreeSprite;
    [SerializeField] private Sprite maiPotSprite;
    [SerializeField] private Sprite quatPotSprite;

    [Header("Ancient Vietnamese Architecture")]
    [SerializeField] private Sprite gateSprite;
    [SerializeField] private Sprite palaceSprite;
    [SerializeField] private Sprite innSprite;
    [SerializeField] private Sprite oldTownHouseSprite;
    [SerializeField] private Sprite villageHouseTileSprite;
    [SerializeField] private Sprite blacksmithSprite;
    [SerializeField] private Sprite marketStallSprite;
    [SerializeField] private Sprite wellSprite;
    [SerializeField] private Sprite bridgeSprite;
    [SerializeField] private Sprite lanternSprite;

    [Header("Key Coordinates (Grid Coords)")]
    [SerializeField] private Vector2 entryGateGrid = new Vector2(54f, 5.5f);
    [SerializeField] private Vector2 spawnGrid = new Vector2(54f, 13.5f);
    [SerializeField] private Vector2 palaceGrid = new Vector2(15.5f, 54f);

    private const string GeneratedContainerName = "GeneratedVanXuan";
    private const string LayoutVersionMarker = "__VanXuanRefined_v4";
    private static readonly Vector2 SyncedExitGateGrid = new Vector2(54.0f, 5.5f);
    private static readonly Vector2 SyncedPlainsGateGrid = new Vector2(101.5f, 54.0f);
    private static readonly Vector2 SyncedPlainsSpawnGrid = new Vector2(93.5f, 54.0f);
    private Transform _cachedExitGate;
    private Transform _cachedPlainsGate;
    private readonly List<Rect> _blockedRects = new List<Rect>();
    private bool _boundsBuilt;

    public int MapWidth => mapWidth;
    public int MapHeight => mapHeight;
    public Sprite GateSprite => gateSprite;
    public Sprite LanternSprite => lanternSprite;
    public Sprite DaoPotSprite => daoPotSprite;
    public Sprite MaiPotSprite => maiPotSprite;
    public Sprite QuatPotSprite => quatPotSprite;
    public Vector2 SpawnLocalPosition => GridToLocal(spawnGrid.x, spawnGrid.y);
    public Vector2 CenterLocalPosition => GridToLocal(mapWidth * 0.5f, mapHeight * 0.5f);
    public Vector2 PalaceDoorTriggerLocal => GridToLocal(palaceGrid.x + 2.5f, palaceGrid.y);
    public Vector2 PalaceDoorSpawnLocal => GridToLocal(palaceGrid.x + 5.5f, palaceGrid.y);

    public Vector2 PlainsGateLocalPosition
    {
        get
        {
            if (_cachedPlainsGate == null)
                _cachedPlainsGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/VanXuan_To_Plains_Gate");
            if (_cachedPlainsGate != null)
                return new Vector2(_cachedPlainsGate.localPosition.x, _cachedPlainsGate.localPosition.y);
            return GridToLocal(SyncedPlainsGateGrid.x, SyncedPlainsGateGrid.y);
        }
    }

    public Vector2 PlainsExitSpawnLocalPosition => GridToLocal(SyncedPlainsSpawnGrid.x, SyncedPlainsSpawnGrid.y);

    public Vector2 ExitGateLocalPosition
    {
        get
        {
            if (_cachedExitGate == null)
                _cachedExitGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/VanXuan_Exit_Gate");
            if (_cachedExitGate != null)
                return new Vector2(_cachedExitGate.localPosition.x, _cachedExitGate.localPosition.y);
            return GridToLocal(entryGateGrid.x, entryGateGrid.y);
        }
    }

    private void EnsureGenerated()
    {
        Transform gen = transform.Find(GeneratedContainerName);
        if (gen == null || gen.Find(LayoutVersionMarker) == null)
        {
            BuildVanXuanMap();
        }
    }

    private void Awake()
    {
        entryGateGrid = SyncedExitGateGrid;
        EnsureGenerated();
        _cachedExitGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/VanXuan_Exit_Gate");
        _cachedPlainsGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/VanXuan_To_Plains_Gate");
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

    public void BuildVanXuanMap()
    {
        entryGateGrid = SyncedExitGateGrid;
        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        if (groundSprites == null || groundSprites.Length == 0)
        {
            Debug.LogWarning("[FantasiaVanXuanMap25D] Missing groundSprites.");
            return;
        }

        GameObject root = new GameObject(GeneratedContainerName);
        root.transform.SetParent(transform, false);
        new GameObject(LayoutVersionMarker).transform.SetParent(root.transform, false);
        Transform terrain = new GameObject("Terrain").transform;
        terrain.SetParent(root.transform, false);
        Transform props = new GameObject("StructuresAndFlora").transform;
        props.SetParent(root.transform, false);

        System.Random rng = new System.Random(seed);
        int cx = mapWidth / 2;
        bool[,] isWater = new bool[mapWidth, mapHeight];
        bool[,] isPath = new bool[mapWidth, mapHeight];
        bool[,] isReserved = new bool[mapWidth, mapHeight];

        // 1. Lay colossal 108x108 spring lawns, warm brick avenues, Hồ Xuân Thủy lake & NW citadel canal
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int sx = Mathf.Max(0, sum - (mapHeight - 1));
            int ex = Mathf.Min(mapWidth - 1, sum);
            for (int gx = sx; gx <= ex; gx++)
            {
                int gy = sum - gx;
                Vector2 pos = GridToLocal(gx, gy);
                int order = -20000 + sum * 2;

                // Hồ Xuân Thủy (NE-central oval lake greeting visitors walking SW from the NE gate!)
                float ldx = (gx - cx) / 14.5f;
                float ldy = (gy - 30f) / 7.5f;
                float lakeDist = ldx * ldx + ldy * ldy;
                bool inLake = lakeDist <= 1.0f;
                bool onIsland = (gx - cx) * (gx - cx) / 24f + (gy - 30f) * (gy - 30f) / 10f <= 1.0f;

                // NW Imperial Citadel lotus moat/canal running NE<->SW between Đại Đình and main city.
                // Water flows naturally underneath all 5 arched crimson bridges!
                bool inWestCanal = gx >= 28 && gx <= 31;
                bool water = ((inLake && !onIsland) || inWestCanal) && waterSprite != null;

                // Brick avenues & grand plazas (northPromenade aligns cleanly at gy=18 straight across Bridge_Citadel_N!)
                bool mainAxisNS = Mathf.Abs(gx - cx) <= 3 && gy >= 5 && gy <= 99;
                bool mainAxisEW = Mathf.Abs(gy - cx) <= 2 && gx >= 10 && gx <= 104;
                bool northPromenade = Mathf.Abs(gy - 18) <= 2 && gx >= 18 && gx <= 94;
                bool eastStreet = Mathf.Abs(gx - 82) <= 2 && gy >= 18 && gy <= 98;
                bool southStreet = Mathf.Abs(gy - 84) <= 2 && gx >= 18 && gx <= 96;
                bool citadelWalkway = Mathf.Abs(gx - 21) <= 1 && gy >= 18 && gy <= 86;

                bool gatePlaza = Mathf.Abs(gx - cx) <= 9 && gy >= 5 && gy <= 19;
                bool eastGatePlaza = gx >= 95 && gx <= 104 && Mathf.Abs(gy - cx) <= 5;
                bool flowerPlaza = Mathf.Abs(gx - cx) <= 13 && gy >= 42 && gy <= 66;
                bool citadelPlaza = gx >= 8 && gx <= 25 && Mathf.Abs(gy - cx) <= 16;
                bool eastMarketCourt = gx >= 74 && gx <= 94 && gy >= 47 && gy <= 60;
                bool swGardenCourt = Mathf.Abs(gx - cx) <= 8 && gy >= 89 && gy <= 98;
                bool islandCourt = onIsland;

                bool paved = !water && (mainAxisNS || mainAxisEW || northPromenade || eastStreet ||
                    southStreet || citadelWalkway || gatePlaza || eastGatePlaza || flowerPlaza ||
                    citadelPlaza || eastMarketCourt || swGardenCourt || islandCourt);

                isWater[gx, gy] = water;
                isPath[gx, gy] = paved;

                Sprite tile;
                if (water)
                    tile = waterSprite;
                else if (paved && pathSprite != null)
                    tile = pathSprite;
                else
                    tile = groundSprites[(gx * 7 + gy * 13 + rng.Next(3)) % groundSprites.Length];

                CreateSpriteObject($"VX_{gx}_{gy}", terrain, tile, pos, 1f, order, false);
            }
        }

        // Load cohesive dedicated VanXuan sprites (light-balanced SW variants, gilded palace & exact 2:1 bridges)
        Sprite resGateSW = Resources.Load<Sprite>("FantasiaVanXuan/vx_gate_sw");
        Sprite resPalaceSE = Resources.Load<Sprite>("FantasiaVanXuan/vx_palace_se");
        Sprite resPavilionSW = Resources.Load<Sprite>("FantasiaVanXuan/vx_pavilion_sw");
        Sprite resHouseSW = Resources.Load<Sprite>("FantasiaVanXuan/vx_house_sw");
        Sprite resStallSE = Resources.Load<Sprite>("FantasiaVanXuan/vx_stall_se");
        Sprite resBridgeSE = Resources.Load<Sprite>("FantasiaVanXuan/vx_bridge_se");
        Sprite resBridgeSW = Resources.Load<Sprite>("FantasiaVanXuan/vx_bridge_sw");

        // 2. Monumental Cổng Tam Quan Vạn Xuân — seated FLUSH on North Wall (gy=5.8) between watchtowers
        if (gateSprite != null || resGateSW != null)
        {
            Vector2 gPos = GridToLocal(entryGateGrid.x, entryGateGrid.y);
            Sprite northGateSp = resGateSW != null ? resGateSW : gateSprite;
            GameObject gGo = CreateSpriteObject("VanXuan_Exit_Gate", props, northGateSp, gPos, 1.22f, 0, resGateSW == null);
            GateArchSplit25D.Apply(gGo, sortScale);
            _cachedExitGate = gGo != null ? gGo.transform : null;
            MarkRect(isReserved, entryGateGrid.x - 7, entryGateGrid.y - 3, 14, 9);

            // 2b. SE Gate flush on East Citadel Wall leading to Đại Đồng Bằng Fantasia
            Vector2 pgPos = GridToLocal(SyncedPlainsGateGrid.x, SyncedPlainsGateGrid.y);
            GameObject pgGo = CreateSpriteObject("VanXuan_To_Plains_Gate", props, gateSprite != null ? gateSprite : northGateSp, pgPos, 1.20f, 0, false);
            GateArchSplit25D.Apply(pgGo, sortScale);
            _cachedPlainsGate = pgGo != null ? pgGo.transform : null;
            MarkRect(isReserved, SyncedPlainsGateGrid.x - 8, SyncedPlainsGateGrid.y - 7, 12, 14);
        }

        // 3. Hoàng Thành Vạn Xuân — Distinguished gilded-ridge Đại Đình facing SE straight down the royal axis
        Sprite resolvedPalace = resPalaceSE != null ? resPalaceSE : palaceSprite;
        if (resolvedPalace != null)
        {
            CreateDepthSortedObject("VanXuan_Imperial_Hall", props, resolvedPalace, GridToLocal(palaceGrid.x, palaceGrid.y), 1.42f, false);
            MarkRect(isReserved, palaceGrid.x - 6, palaceGrid.y - 8, 13, 16);
        }
        if (innSprite != null || resPavilionSW != null)
        {
            if (innSprite != null)
            {
                CreateDepthSortedObject("VanXuan_Citadel_Pavilion_N", props, innSprite, GridToLocal(17.5f, 39.0f), 0.94f, false);
                CreateDepthSortedObject("VanXuan_Citadel_Pavilion_S", props, innSprite, GridToLocal(17.5f, 69.0f), 0.94f, false);
                MarkRect(isReserved, 13, 35, 9, 8);
                MarkRect(isReserved, 13, 65, 9, 8);
            }

            // Island Pavilion in Hồ Xuân Thủy facing SW toward the central flower plaza with consistent top-left sunlight
            Sprite lakePav = resPavilionSW != null ? resPavilionSW : innSprite;
            CreateDepthSortedObject("VanXuan_Lake_Pavilion", props, lakePav, GridToLocal(cx, 29.8f), 0.88f, resPavilionSW == null);
            MarkRect(isReserved, cx - 5, 26, 10, 7);
        }

        // 4. Exact 2:1 Isometric Vietnamese Crimson Arched Bridges!
        //    Bridge_Citadel_N sits directly on gy=18 inline with northPromenade (no road dead-end!).
        //    Rendered at BridgeGroundOrder (-14000) so players & NPCs always walk ON TOP of every bridge deck!
        Sprite bSE = resBridgeSE != null ? resBridgeSE : bridgeSprite;
        Sprite bSW = resBridgeSW != null ? resBridgeSW : bridgeSprite;
        bool flipFallbackSE = resBridgeSE == null;
        float bScaleCanal = resBridgeSE != null ? 1.04f : 1.18f;
        float bScaleLake = resBridgeSW != null ? 1.04f : 1.18f;
        if (bSE != null)
        {
            CreateSpriteObject("Bridge_Citadel_N", props, bSE, GridToLocal(29.5f, 18.0f), bScaleCanal, GateArchSplit25D.BridgeGroundOrder, flipFallbackSE);
            CreateSpriteObject("Bridge_Citadel_C", props, bSE, GridToLocal(29.5f, cx), bScaleCanal * 1.04f, GateArchSplit25D.BridgeGroundOrder, flipFallbackSE);
            CreateSpriteObject("Bridge_Citadel_S", props, bSE, GridToLocal(29.5f, 84.0f), bScaleCanal, GateArchSplit25D.BridgeGroundOrder, flipFallbackSE);
            MarkRect(isReserved, 26.5f, 15.5f, 6.5f, 5.0f);
            MarkRect(isReserved, 26.5f, cx - 2.5f, 6.5f, 5.0f);
            MarkRect(isReserved, 26.5f, 81.5f, 6.5f, 5.0f);
        }
        if (bSW != null)
        {
            CreateSpriteObject("Bridge_Lake_N", props, bSW, GridToLocal(cx, 23.8f), bScaleLake, GateArchSplit25D.BridgeGroundOrder, false);
            CreateSpriteObject("Bridge_Lake_S", props, bSW, GridToLocal(cx, 35.9f), bScaleLake, GateArchSplit25D.BridgeGroundOrder, false);
        }

        // 5. Historic Old Quarter Streets — unified orientation per city block (zero 90° clashes in same block!)
        //    SE-facing houses sit neatly along the NW side of eastStreet (gx=82);
        //    SW-facing houses use light-balanced vx_house_sw cleanly along northPromenade, mainAxisEW & southStreet.
        Vector2[] housesFacingSE =
        {
            new Vector2(74.5f, 26.5f), new Vector2(74.5f, 36.5f),
            new Vector2(74.5f, 64.5f), new Vector2(74.5f, 92.5f),
        };
        Vector2[] housesFacingSW =
        {
            // NE side of northPromenade (gy = 18)
            new Vector2(38.5f, 12.0f), new Vector2(70.0f, 12.0f), new Vector2(82.0f, 12.0f),
            // NE side of mainAxisEW (gy = 54)
            new Vector2(38.0f, 46.5f), new Vector2(91.0f, 44.0f),
            // NE side of southStreet (gy = 84)
            new Vector2(38.5f, 77.0f), new Vector2(46.5f, 77.0f), new Vector2(62.5f, 77.0f), new Vector2(91.0f, 77.0f),
        };
        for (int i = 0; i < housesFacingSE.Length; i++)
        {
            Sprite hs = oldTownHouseSprite != null ? oldTownHouseSprite : villageHouseTileSprite;
            if (hs != null)
            {
                float sc = hs == oldTownHouseSprite ? 0.90f : 0.96f;
                CreateDepthSortedObject($"VX_House_E_{i + 1}", props, hs, GridToLocal(housesFacingSE[i].x, housesFacingSE[i].y), sc, false);
                MarkRect(isReserved, housesFacingSE[i].x - 3.0f, housesFacingSE[i].y - 3.0f, 7.0f, 6.0f);
            }
        }
        for (int i = 0; i < housesFacingSW.Length; i++)
        {
            Sprite hs = resHouseSW != null
                ? resHouseSW
                : (oldTownHouseSprite != null ? oldTownHouseSprite : villageHouseTileSprite);
            if (hs != null)
            {
                bool needFlip = resHouseSW == null;
                float sc = hs == oldTownHouseSprite ? 0.90f : 0.96f;
                CreateDepthSortedObject($"VX_House_S_{i + 1}", props, hs, GridToLocal(housesFacingSW[i].x, housesFacingSW[i].y), sc, needFlip);
                MarkRect(isReserved, housesFacingSW[i].x - 3.0f, housesFacingSW[i].y - 3.0f, 6.0f, 7.0f);
            }
        }
        if (blacksmithSprite != null)
        {
            // NW side of mainAxisNS (gx = 54) -> faces SE directly onto the avenue
            CreateDepthSortedObject("VX_Artisan_Forge_SW", props, blacksmithSprite, GridToLocal(46.5f, 92.0f), 0.96f, false);
            MarkRect(isReserved, 43.5f, 89.0f, 7.0f, 6.0f);
        }
        if (wellSprite != null)
        {
            CreateDepthSortedObject("VX_Well_E", props, wellSprite, GridToLocal(86.5f, 59.0f), 0.85f, false);
            CreateDepthSortedObject("VX_Well_SW", props, wellSprite, GridToLocal(cx, 94.0f), 0.85f, false);
        }

        // 6. Chợ Tết Cổ — Symmetric market stalls framing Hội Hoa Xuân Plaza & East Market Court
        //    (cleanly spaced away from VanXuan_To_Plains_Gate so the East Gate plaza breathes!)
        if (marketStallSprite != null || resStallSE != null)
        {
            (Vector2 pos, bool faceSE)[] stalls =
            {
                (new Vector2(43.8f, 47.0f), true),  // NW rim of plaza -> faces SE into plaza
                (new Vector2(43.8f, 61.0f), true),  // NW rim of plaza -> faces SE into plaza
                (new Vector2(47.2f, 43.8f), false), // NE rim of plaza -> faces SW into plaza
                (new Vector2(60.8f, 43.8f), false), // NE rim of plaza -> faces SW into plaza
                (new Vector2(84.0f, 49.0f), false), // NE edge of eastMarketCourt -> faces SW onto mainAxisEW
                (new Vector2(89.5f, 49.0f), false), // NE edge of eastMarketCourt -> faces SW onto mainAxisEW
            };
            for (int i = 0; i < stalls.Length; i++)
            {
                bool useSE = stalls[i].faceSE;
                Sprite sp = useSE
                    ? (resStallSE != null ? resStallSE : marketStallSprite)
                    : (marketStallSprite != null ? marketStallSprite : resStallSE);
                bool flip = useSE && resStallSE == null;
                CreateDepthSortedObject($"VX_TetStall_{i + 1}", props, sp, GridToLocal(stalls[i].pos.x, stalls[i].pos.y), 0.86f, flip);
                MarkRect(isReserved, stalls[i].pos.x - 2.0f, stalls[i].pos.y - 2.0f, 4.0f, 4.0f);
            }
        }

        // 7. Signature Tet Potted Trio Displays (Đào Nhật Tân, Mai Vàng, Quất Tết) framing NE gate, SE gate, plaza & Đại Đình!
        PlacePotDisplay(props, "Gate", entryGateGrid.x - 4.8f, entryGateGrid.y + 2.8f, quatPotSprite, 0.78f);
        PlacePotDisplay(props, "Gate", entryGateGrid.x + 4.8f, entryGateGrid.y + 2.8f, quatPotSprite, 0.78f);
        PlacePotDisplay(props, "Gate", entryGateGrid.x - 7.8f, entryGateGrid.y + 4.2f, maiPotSprite, 0.84f);
        PlacePotDisplay(props, "Gate", entryGateGrid.x + 7.8f, entryGateGrid.y + 4.2f, daoPotSprite, 0.84f);

        // SE Grand Plains gate festive pots framing the approach without occluding the spawn at (93.5, 54.0)
        PlacePotDisplay(props, "Plains", SyncedPlainsGateGrid.x - 3.3f, SyncedPlainsGateGrid.y - 4.0f, quatPotSprite, 0.78f);
        PlacePotDisplay(props, "Plains", SyncedPlainsGateGrid.x - 3.3f, SyncedPlainsGateGrid.y + 4.0f, quatPotSprite, 0.78f);
        PlacePotDisplay(props, "Plains", SyncedPlainsGateGrid.x - 5.8f, SyncedPlainsGateGrid.y - 5.2f, maiPotSprite, 0.82f);
        PlacePotDisplay(props, "Plains", SyncedPlainsGateGrid.x - 5.8f, SyncedPlainsGateGrid.y + 5.2f, daoPotSprite, 0.82f);

        // Hội Hoa Xuân centerpiece showcase: ring of alternate Đào, Quất, Mai pots!
        Sprite[] potRing = { daoPotSprite, quatPotSprite, maiPotSprite };
        for (int i = 0; i < 12; i++)
        {
            float ang = (Mathf.PI * 2f * i) / 12f;
            float px = cx + Mathf.Cos(ang) * 6.8f;
            float py = cx + Mathf.Sin(ang) * 6.0f;
            Sprite ps = potRing[i % potRing.Length];
            if (ps != null) PlacePotDisplay(props, $"Plaza_{i}", px, py, ps, 0.72f);
        }

        // Imperial Hall ceremonial pairs (Đào – Quất – Mai) framing the SE courtyard entrance
        PlacePotDisplay(props, "Palace", 19.5f, cx - 7.8f, maiPotSprite, 0.90f);
        PlacePotDisplay(props, "Palace", 19.5f, cx + 7.8f, daoPotSprite, 0.90f);
        PlacePotDisplay(props, "Palace", 22.8f, cx - 6.2f, quatPotSprite, 0.80f);
        PlacePotDisplay(props, "Palace", 22.8f, cx + 6.2f, quatPotSprite, 0.80f);

        // 8. Glowing Tet Red/Gold Lanterns lining avenues & bridges
        if (lanternSprite != null)
        {
            for (int gy = 16; gy <= 94; gy += 8)
            {
                if ((gy >= 21 && gy <= 39) || (gy >= 42 && gy <= 66)) continue;
                CreateDepthSortedObject($"VX_Lantern_CL_{gy}", props, lanternSprite, GridToLocal(cx - 4.2f, gy), 0.72f, false);
                CreateDepthSortedObject($"VX_Lantern_CR_{gy}", props, lanternSprite, GridToLocal(cx + 4.2f, gy), 0.72f, false);
            }
            for (int gx = 20; gx <= 94; gx += 10)
            {
                if ((gx >= 26 && gx <= 34) || (gx >= 41 && gx <= 67)) continue;
                CreateDepthSortedObject($"VX_Lantern_EWL_{gx}", props, lanternSprite, GridToLocal(gx, cx - 3.2f), 0.70f, false);
                CreateDepthSortedObject($"VX_Lantern_EWR_{gx}", props, lanternSprite, GridToLocal(gx, cx + 3.2f), 0.70f, false);
            }
        }

        // 8b. Ancient Vietnamese Imperial Citadel Walls (Tường Thành Cổ Vạn Xuân) & Curved-Eave Vọng Lâu Watchtowers
        BuildVanXuanPerimeterWalls(props);
        // Reserve the entire perimeter wall strip so Đào/Mai/Quất orchard trees never clip into the brick walls
        MarkRect(isReserved, 3.0f, 3.0f, 5.2f, mapHeight - 6.0f);
        MarkRect(isReserved, 99.0f, 3.0f, 5.2f, mapHeight - 6.0f);
        MarkRect(isReserved, 3.0f, 3.0f, mapWidth - 6.0f, 5.2f);
        MarkRect(isReserved, 3.0f, 99.0f, mapWidth - 6.0f, 5.2f);

        // 9. Massive Surrounding Spring Orchards dominated by Đào (Phai & Bích), Mai Vàng, and Quất Tết!
        Sprite[] treePool = BuildTreePool();
        for (int gx = 2; gx < mapWidth - 2; gx += 2)
        {
            for (int gy = 2; gy < mapHeight - 2; gy += 2)
            {
                if (isWater[gx, gy] || isPath[gx, gy] || isReserved[gx, gy]) continue;
                if (Mathf.Abs(gx - entryGateGrid.x) <= 8 && gy <= entryGateGrid.y + 8) continue;

                // Keep lakeside scenic rim lightly spaced
                float ldx = (gx - cx) / 16.5f;
                float ldy = (gy - 30f) / 9.0f;
                bool nearEdge = gx <= 7 || gy <= 7 || gx >= mapWidth - 8 || gy >= mapHeight - 8;
                bool inOrchardBand = nearEdge || (gx <= 14 || gx >= 94 || gy <= 10 || gy >= 94);

                int density = inOrchardBand ? 86 : (ldx * ldx + ldy * ldy <= 1.25f ? 28 : 42);
                if (rng.Next(100) >= density) continue;

                if (treePool.Length > 0)
                {
                    Sprite ts = PickTetTree(rng, gx, gy, cx);
                    if (ts == null) continue;
                    float jx = (float)(rng.NextDouble() - 0.5) * 0.7f;
                    float jy = (float)(rng.NextDouble() - 0.5) * 0.4f;
                    float sc = (ts == quatPotSprite || ts == daoPotSprite || ts == maiPotSprite)
                        ? (0.62f + (float)rng.NextDouble() * 0.16f)
                        : (0.82f + (float)rng.NextDouble() * 0.30f);
                    CreateDepthSortedObject($"VX_Tree_{gx}_{gy}", props, ts, GridToLocal(gx + jx, gy + jy), sc, rng.Next(2) == 0);
                }
            }
        }

        // Small scattered decorative flowers
        if (decorSprites != null && decorSprites.Length > 0)
        {
            for (int gx = 3; gx < mapWidth - 3; gx += 3)
            {
                for (int gy = 3; gy < mapHeight - 3; gy += 3)
                {
                    if (isWater[gx, gy] || isPath[gx, gy] || isReserved[gx, gy]) continue;
                    if (rng.Next(100) >= 35) continue;
                    Sprite ds = decorSprites[rng.Next(decorSprites.Length)];
                    if (ds != null)
                        CreateDepthSortedObject($"VX_Decor_{gx}_{gy}", props, ds, GridToLocal(gx, gy), 0.62f + (float)rng.NextDouble() * 0.24f, false);
                }
            }
        }

        // Build collision boxes cleanly after placing houses/stalls/palace
        _boundsBuilt = false;
        EnsureBounds();
    }

    private void BuildVanXuanPerimeterWalls(Transform parent)
    {
        Sprite wSW = Resources.Load<Sprite>("FantasiaVanXuan/vx_wall_sw");
        Sprite wSE = Resources.Load<Sprite>("FantasiaVanXuan/vx_wall_se");
        Sprite wbSW = Resources.Load<Sprite>("FantasiaVanXuan/vx_wall_banner_sw") ?? wSW;
        Sprite wbSE = Resources.Load<Sprite>("FantasiaVanXuan/vx_wall_banner_se") ?? wSE;
        Sprite tower = Resources.Load<Sprite>("FantasiaVanXuan/vx_wall_tower");
        if (wSW == null || wSE == null) return;

        const float xW = 5.5f;
        const float xE = 101.5f;
        const float yN = 5.5f;
        const float yS = 101.5f;

        // North & South ancient terracotta brick walls (SW-facing, 48 seamless 2-tile segments)
        // Clean openings for NW Citadel Moat (gx=28..31) & flush Cổng Tam Quan Vạn Xuân (gx=49.5..58.5 on North wall)
        int seg = 0;
        for (float gx = xW + 1.0f; gx <= xE - 0.5f; gx += 2.0f)
        {
            bool inWestMoat = gx > 27.2f && gx < 31.8f;
            if (inWestMoat) { seg++; continue; }

            Sprite ns = (seg % 3 == 1) ? wbSW : wSW;
            if (!(gx > 49.2f && gx < 58.8f))
            {
                CreateDepthSortedObject($"VX_Wall_N_{seg}", parent, ns, GridToLocal(gx, yN), 1.0f, false);
            }
            CreateDepthSortedObject($"VX_Wall_S_{seg}", parent, ns, GridToLocal(gx, yS), 1.0f, false);
            seg++;
        }

        // West & East ancient brick walls (SE-facing, 48 seamless 2-tile segments;
        // flush opening on East wall at gy=49.5..58.5 for VanXuan_To_Plains_Gate)
        seg = 0;
        for (float gy = yN + 1.0f; gy <= yS - 0.5f; gy += 2.0f)
        {
            Sprite ew = (seg % 3 == 1) ? wbSE : wSE;
            CreateDepthSortedObject($"VX_Wall_W_{seg}", parent, ew, GridToLocal(xW, gy), 1.0f, false);
            if (!(gy > 49.2f && gy < 58.8f))
            {
                CreateDepthSortedObject($"VX_Wall_E_{seg}", parent, ew, GridToLocal(xE, gy), 1.0f, false);
            }
            seg++;
        }

        // Corner, Tam Quan barbican, moat-gate & interval curved-eave Vọng Lâu watchtowers (+32 sort bias)
        if (tower != null)
        {
            Vector2[] towers =
            {
                // 4 grand citadel corners
                new Vector2(xW, yN), new Vector2(xE, yN),
                new Vector2(xW, yS), new Vector2(xE, yS),
                // Flanking Cổng Tam Quan Vạn Xuân flush with brick side wings (North gate opening)
                new Vector2(49.5f, yN), new Vector2(58.5f, yN),
                // Flanking SE Grand Plains Gate flush with brick side wings (East gate opening at gy=54)
                new Vector2(xE, 49.5f), new Vector2(xE, 58.5f),
                // Flanking NW Imperial Moat water-gates (North & South)
                new Vector2(27.5f, yN), new Vector2(31.5f, yN),
                new Vector2(27.5f, yS), new Vector2(31.5f, yS),
                // Interval Vọng Lâu bastions along North & South walls
                new Vector2(16.5f, yN), new Vector2(73.5f, yN), new Vector2(87.5f, yN),
                new Vector2(16.5f, yS), new Vector2(53.5f, yS), new Vector2(73.5f, yS), new Vector2(87.5f, yS),
                // Interval Vọng Lâu bastions along West & East walls
                new Vector2(xW, 25.5f), new Vector2(xW, 53.5f), new Vector2(xW, 81.5f),
                new Vector2(xE, 25.5f), new Vector2(xE, 81.5f),
            };
            for (int i = 0; i < towers.Length; i++)
            {
                Vector2 tp = GridToLocal(towers[i].x, towers[i].y);
                CreateSpriteObject($"VX_Wall_Tower_{i + 1}", parent, tower, tp, 0.92f, -Mathf.RoundToInt(tp.y * sortScale) + 32, false);
            }
        }
    }

    private Sprite[] BuildTreePool()
    {
        var list = new List<Sprite>();
        if (daoPhaiTreeSprite != null) list.Add(daoPhaiTreeSprite);
        if (daoBichTreeSprite != null) list.Add(daoBichTreeSprite);
        if (maiVangTreeSprite != null) list.Add(maiVangTreeSprite);
        if (quatPotSprite != null) list.Add(quatPotSprite);
        if (daoPotSprite != null) list.Add(daoPotSprite);
        if (maiPotSprite != null) list.Add(maiPotSprite);
        return list.ToArray();
    }

    private Sprite PickTetTree(System.Random rng, int gx, int gy, int cx)
    {
        // Regional harmony: West leans Đào Nhật Tân, East leans Mai Vàng Phương Nam, South/Center blooms with Quất Tết mix!
        int r = rng.Next(100);
        if (gy > 80)
        {
            if (r < 34 && quatPotSprite != null) return quatPotSprite;
            if (r < 58 && daoBichTreeSprite != null) return daoBichTreeSprite;
            if (r < 80 && maiVangTreeSprite != null) return maiVangTreeSprite;
            return daoPhaiTreeSprite ?? maiVangTreeSprite ?? quatPotSprite;
        }
        if (gx < cx - 8)
        {
            if (r < 34 && daoPhaiTreeSprite != null) return daoPhaiTreeSprite;
            if (r < 64 && daoBichTreeSprite != null) return daoBichTreeSprite;
            if (r < 82 && quatPotSprite != null) return quatPotSprite;
            return maiVangTreeSprite ?? daoPhaiTreeSprite;
        }
        if (gx > cx + 8)
        {
            if (r < 48 && maiVangTreeSprite != null) return maiVangTreeSprite;
            if (r < 72 && quatPotSprite != null) return quatPotSprite;
            if (r < 88 && daoPhaiTreeSprite != null) return daoPhaiTreeSprite;
            return daoBichTreeSprite ?? maiVangTreeSprite;
        }
        // Central festival zone: balanced Đào – Quất – Mai!
        if (r < 28 && daoPhaiTreeSprite != null) return daoPhaiTreeSprite;
        if (r < 50 && daoBichTreeSprite != null) return daoBichTreeSprite;
        if (r < 76 && maiVangTreeSprite != null) return maiVangTreeSprite;
        return quatPotSprite ?? maiVangTreeSprite ?? daoPhaiTreeSprite;
    }

    private void PlacePotDisplay(Transform parent, string tag, float gx, float gy, Sprite sp, float scale)
    {
        if (sp == null) return;
        CreateDepthSortedObject($"VX_Pot_{tag}_{gx:F0}_{gy:F0}", parent, sp, GridToLocal(gx, gy), scale, false);
    }

    private void MarkRect(bool[,] grid, float x, float y, float w, float h)
    {
        int x0 = Mathf.Max(0, Mathf.FloorToInt(x));
        int y0 = Mathf.Max(0, Mathf.FloorToInt(y));
        int x1 = Mathf.Min(mapWidth - 1, Mathf.CeilToInt(x + w));
        int y1 = Mathf.Min(mapHeight - 1, Mathf.CeilToInt(y + h));
        for (int gx = x0; gx <= x1; gx++)
            for (int gy = y0; gy <= y1; gy++)
                grid[gx, gy] = true;
    }

    private void EnsureBounds()
    {
        if (_boundsBuilt) return;
        _blockedRects.Clear();
        float cx = mapWidth * 0.5f;

        // Hoàng Thành Vạn Xuân — Đại Đình (scale 1.42, flipX=false: faces SE)
        _blockedRects.Add(new Rect(palaceGrid.x - 3.6f, palaceGrid.y - 4.0f, 4.9f, 5.9f));

        // Flanking Citadel Pavilions (scale 0.96, flipX=false: face SE)
        _blockedRects.Add(new Rect(17.5f - 2.6f, 39.0f - 2.8f, 3.5f, 4.1f));
        _blockedRects.Add(new Rect(17.5f - 2.6f, 69.0f - 2.8f, 3.5f, 4.1f));

        // Island Pavilion in Hồ Xuân Thủy (scale 0.88, flipX=true: faces SW, bridges remain walkable)
        _blockedRects.Add(new Rect(cx - 2.4f, 29.8f - 2.1f, 3.4f, 2.8f));

        // 4 Old Quarter Houses facing SE (aligned to eastStreet)
        Vector2[] housesFacingSE =
        {
            new Vector2(74.5f, 26.5f), new Vector2(74.5f, 36.5f),
            new Vector2(74.5f, 64.5f), new Vector2(74.5f, 92.5f),
        };
        for (int i = 0; i < housesFacingSE.Length; i++)
            _blockedRects.Add(new Rect(housesFacingSE[i].x - 2.5f, housesFacingSE[i].y - 2.6f, 3.2f, 3.7f));

        // 9 Old Quarter Houses facing SW (aligned to northPromenade, mainAxisEW & southStreet)
        Vector2[] housesFacingSW =
        {
            new Vector2(38.5f, 12.0f), new Vector2(70.0f, 12.0f), new Vector2(82.0f, 12.0f),
            new Vector2(38.0f, 46.5f), new Vector2(91.0f, 44.0f),
            new Vector2(38.5f, 77.0f), new Vector2(46.5f, 77.0f), new Vector2(62.5f, 77.0f), new Vector2(91.0f, 77.0f),
        };
        for (int i = 0; i < housesFacingSW.Length; i++)
            _blockedRects.Add(new Rect(housesFacingSW[i].x - 2.6f, housesFacingSW[i].y - 2.5f, 3.7f, 3.2f));

        // Artisan Forge (scale 0.96, faces SE)
        _blockedRects.Add(new Rect(46.5f - 2.8f, 92.0f - 2.7f, 3.7f, 3.5f));

        // 2 Stone Wells (scale 0.85)
        _blockedRects.Add(new Rect(86.5f - 1.15f, 59.0f - 1.15f, 1.7f, 1.7f));
        _blockedRects.Add(new Rect(cx - 1.15f, 94.0f - 1.15f, 1.7f, 1.7f));

        // 6 Symmetric Market Stalls (scale 0.86)
        (Vector2 pos, bool faceSE)[] stalls =
        {
            (new Vector2(43.8f, 47.0f), true),
            (new Vector2(43.8f, 61.0f), true),
            (new Vector2(47.2f, 43.8f), false),
            (new Vector2(60.8f, 43.8f), false),
            (new Vector2(84.0f, 49.0f), false),
            (new Vector2(89.5f, 49.0f), false),
        };
        for (int i = 0; i < stalls.Length; i++)
        {
            Vector2 sp = stalls[i].pos;
            if (stalls[i].faceSE)
                _blockedRects.Add(new Rect(sp.x - 1.75f, sp.y - 1.75f, 2.15f, 2.25f));
            else
                _blockedRects.Add(new Rect(sp.x - 1.75f, sp.y - 1.75f, 2.25f, 2.15f));
        }

        _boundsBuilt = true;
    }

    public bool IsWalkableLocal(Vector2 localPos)
    {
        EnsureBounds();
        Vector2 g = LocalToGrid(localPos);
        bool inNorthGateCorridor = Mathf.Abs(g.x - entryGateGrid.x) <= 4.0f;
        bool inEastGateCorridor = Mathf.Abs(g.y - SyncedPlainsGateGrid.y) <= 4.0f;
        float minY = inNorthGateCorridor ? 4.2f : 6.4f;
        float maxX = inEastGateCorridor ? 103.5f : 100.6f;
        if (g.x < 6.4f || g.x > maxX || g.y < minY || g.y > 100.6f) return false;

        // Block deep water of Hồ Xuân Thủy (except island & bridges)
        float cx = mapWidth * 0.5f;
        float ldx = (g.x - cx) / 14.5f;
        float ldy = (g.y - 30f) / 7.5f;
        bool inLake = ldx * ldx + ldy * ldy <= 0.96f;
        bool onIsland = (g.x - cx) * (g.x - cx) / 24f + (g.y - 30f) * (g.y - 30f) / 10f <= 1.0f;
        bool onLakeBridge = Mathf.Abs(g.x - cx) <= 2.4f && g.y >= 20f && g.y <= 40f;
        if (inLake && !onIsland && !onLakeBridge) return false;

        // Block NW imperial citadel canal except the 3 arched bridges (gy=18, 54, 84)
        if (g.x >= 28.2f && g.x <= 30.8f)
        {
            bool onBridge = Mathf.Abs(g.y - 18f) <= 2.4f || Mathf.Abs(g.y - cx) <= 3.4f || Mathf.Abs(g.y - 84f) <= 2.4f;
            if (!onBridge) return false;
        }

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

    private GameObject CreateSpriteObject(string objName, Transform parent, Sprite sprite, Vector2 localPos, float scale, int sortingOrder, bool flipX)
    {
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

    private void CreateDepthSortedObject(string objName, Transform parent, Sprite sprite, Vector2 localPos, float scale, bool flipX)
    {
        int order = -Mathf.RoundToInt(localPos.y * sortScale);
        CreateSpriteObject(objName, parent, sprite, localPos, scale, order, flipX);
    }
}
