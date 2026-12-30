using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Grand 72x72 isometric Frozen City ("Thành phố Băng Giá") accessed from the eastern
/// corner road of Rừng Băng Giá (grid 70.5, 40.0).
/// Features:
/// - Frost-white marble avenues, central crystal fountain square, royal citadel terrace
/// - Twin frozen crystal canals spanned by 4 arched snow-dusted bridges
/// - Towering Glacier Ice Palace (ice_castle) crowning the northern terrace
/// - 14 snow-roofed frost townhouses + 4 cozy outer winter cabins with warm amber windows
/// - Glowing ice lanterns, crystal spires, marble benches, urns & outer white-snow forest park
/// - Gentle continuous snowfall overlay (FrostSnowFall25D).
/// </summary>
[DisallowMultipleComponent]
public class FantasiaIceCityMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Map Size")]
    [SerializeField, Min(40)] private int mapWidth = 72;
    [SerializeField, Min(40)] private int mapHeight = 72;
    [SerializeField] private int seed = 20261228;

    [Header("Tile Spacing (2:1 Isometric)")]
    [SerializeField] private float tileStepX = 0.94f;
    [SerializeField] private float tileStepY = 0.47f;
    [SerializeField] private float sortScale = 100f;

    [Header("Terrain & White Flora")]
    [SerializeField] private Material spriteMaterial;
    [SerializeField] private Sprite[] groundSprites;
    [SerializeField] private Sprite plazaSprite;
    [SerializeField] private Sprite pathSprite;
    [SerializeField] private Sprite waterSprite;
    [SerializeField] private Sprite[] treeSprites;
    [SerializeField] private Sprite[] decorSprites;

    [Header("Ice City Architecture & Props")]
    [SerializeField] private Sprite gateSprite;
    [SerializeField] private Sprite castleSprite;
    [SerializeField] private Sprite townhouseSprite;
    [SerializeField] private Sprite cabinSprite;
    [SerializeField] private Sprite fountainSprite;
    [SerializeField] private Sprite bridgeSprite;
    [SerializeField] private Sprite crystalSprite;
    [SerializeField] private Sprite lanternSprite;
    [SerializeField] private Sprite benchSprite;
    [SerializeField] private Sprite urnSprite;

    [Header("Key Coordinates")]
    [SerializeField] private Vector2 entryGateGrid = new Vector2(64.5f, 36.0f);
    [SerializeField] private Vector2 spawnGrid = new Vector2(60.5f, 36.0f);
    [SerializeField] private Vector2 fountainGrid = new Vector2(36f, 36.0f);
    [SerializeField] private Vector2 castleGrid = new Vector2(36f, 13.0f);

    private const string GeneratedContainerName = "GeneratedIceCity";
    private const string LayoutVersionMarker = "__CityWalls_v2";
    private static readonly Vector2 SyncedEntryGateGrid = new Vector2(64.5f, 36.0f);
    private static readonly Vector2 SyncedSpawnGrid = new Vector2(60.5f, 36.0f);
    private Transform _cachedExitGate;
    private Transform _cachedBeachGate;
    private Transform _cachedBrutalGate;
    private readonly List<Rect> _blockedRects = new List<Rect>();
    private bool _boundsBuilt;

    public int MapWidth => mapWidth;
    public int MapHeight => mapHeight;
    public Vector2 SpawnLocalPosition => GridToLocal(spawnGrid.x, spawnGrid.y);
    public Vector2 CastleLocalPosition => GridToLocal(castleGrid.x, castleGrid.y);
    public Vector2 FountainLocalPosition => GridToLocal(fountainGrid.x, fountainGrid.y);

    public Vector2 BeachGateLocalPosition
    {
        get
        {
            if (_cachedBeachGate == null)
                _cachedBeachGate = transform.Find("PreservedLandmarks/IceCity_To_Beach_Gate")
                    ?? transform.Find(GeneratedContainerName + "/StructuresAndFlora/IceCity_To_Beach_Gate");
            if (_cachedBeachGate != null)
                return new Vector2(_cachedBeachGate.localPosition.x, _cachedBeachGate.localPosition.y);
            return GridToLocal(62.5f, 10.5f);
        }
    }

    public Vector2 BeachExitSpawnLocalPosition => BeachGateLocalPosition + new Vector2(-1.10f, -0.88f);

    public Vector2 BrutalGateLocalPosition
    {
        get
        {
            if (_cachedBrutalGate == null)
                _cachedBrutalGate = transform.Find("PreservedLandmarks/IceCity_To_Brutal_Gate")
                    ?? transform.Find(GeneratedContainerName + "/StructuresAndFlora/IceCity_To_Brutal_Gate");
            if (_cachedBrutalGate != null)
                return new Vector2(_cachedBrutalGate.localPosition.x, _cachedBrutalGate.localPosition.y);
            return GridToLocal(8.5f, 8.5f);
        }
    }

    public Vector2 BrutalExitSpawnLocalPosition => GridToLocal(11.8f, 9.5f);

    public Vector2 ExitGateLocalPosition
    {
        get
        {
            if (_cachedExitGate == null)
                _cachedExitGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/IceCity_Exit_Gate");
            if (_cachedExitGate != null)
                return new Vector2(_cachedExitGate.localPosition.x, _cachedExitGate.localPosition.y);
            return GridToLocal(entryGateGrid.x, entryGateGrid.y);
        }
    }

    private void SyncGateCoordinates()
    {
        // Enforce compass-synced SE return gate (matching IceForest NW exit gate)
        entryGateGrid = SyncedEntryGateGrid;
        spawnGrid = SyncedSpawnGrid;
    }

    private void EnsureGenerated()
    {
        SyncGateCoordinates();
        Transform gen = transform.Find(GeneratedContainerName);
        if (gen == null || gen.Find(LayoutVersionMarker) == null)
        {
            BuildIceCity();
        }
    }

    private void Awake()
    {
        EnsureGenerated();
        _cachedExitGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/IceCity_Exit_Gate");
        _cachedBeachGate = transform.Find("PreservedLandmarks/IceCity_To_Beach_Gate")
            ?? transform.Find(GeneratedContainerName + "/StructuresAndFlora/IceCity_To_Beach_Gate");
        if (_cachedBeachGate != null) GateArchSplit25D.Apply(_cachedBeachGate.gameObject, sortScale);
        _cachedBrutalGate = transform.Find("PreservedLandmarks/IceCity_To_Brutal_Gate")
            ?? transform.Find(GeneratedContainerName + "/StructuresAndFlora/IceCity_To_Brutal_Gate");
        if (_cachedBrutalGate != null) GateArchSplit25D.Apply(_cachedBrutalGate.gameObject, sortScale);
        if (GetComponent<FrostSnowFall25D>() == null)
            gameObject.AddComponent<FrostSnowFall25D>();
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

    public void BuildIceCity()
    {
        SyncGateCoordinates();
        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        if (groundSprites == null || groundSprites.Length == 0)
        {
            Debug.LogWarning("[FantasiaIceCityMap25D] Missing snow groundSprites.");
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

        // 1. Lay glistening 72x72 frost-marble avenues, plazas, canals & snowy park perimeter
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int sx = Mathf.Max(0, sum - (mapHeight - 1));
            int ex = Mathf.Min(mapWidth - 1, sum);
            for (int gx = sx; gx <= ex; gx++)
            {
                int gy = sum - gx;
                Vector2 pos = GridToLocal(gx, gy);
                int order = -20000 + sum * 2;

                bool isSouthCanal = gy >= 49 && gy <= 51;
                bool isNorthCanal = gy >= 22 && gy <= 24;
                bool isWater = (isSouthCanal || isNorthCanal) && waterSprite != null;

                bool isGrandAvenue = Mathf.Abs(gx - cx) <= 3 && gy >= 14 && gy <= 66;
                bool isCrossMid = Mathf.Abs(gy - 36) <= 2 && gx >= 10 && gx <= 67;
                bool isWestSt = Mathf.Abs(gx - 18) <= 1 && gy >= 16 && gy <= 46;
                bool isEastSt = Mathf.Abs(gx - 54) <= 1 && gy >= 16 && gy <= 46;

                bool isCastlePlaza = Mathf.Abs(gx - cx) <= 11 && gy >= 7 && gy <= 21;
                bool isCenterSquare = Mathf.Abs(gx - cx) <= 9 && gy >= 29 && gy <= 43;
                bool isWestDistrict = gx >= 10 && gx <= 25 && gy >= 29 && gy <= 44;
                bool isEastDistrict = gx >= 47 && gx <= 62 && gy >= 29 && gy <= 44;
                bool isGateYard = (Mathf.Abs(gx - cx) <= 7 && gy >= 56 && gy <= 66) ||
                                  (gx >= 61 && gx <= 67 && gy >= 32 && gy <= 40);
                bool isBeachRoad = gx >= 53 && gx <= 64 && gy >= 9 && gy <= 16;
                bool isBrutalPlaza = gx >= 6 && gx <= 12 && gy >= 6 && gy <= 12;
                bool isBrutalRoad = gx >= 9 && gx <= 28 && gy >= 8 && gy <= 11;

                Sprite tile;
                if (isWater)
                {
                    tile = waterSprite;
                }
                else if (isBrutalPlaza || isBrutalRoad)
                {
                    Sprite concTile = Resources.Load<Sprite>(isBrutalPlaza ? "FantasiaBrutalCity/brutal_plaza_00" : "FantasiaBrutalCity/brutal_path_00");
                    tile = concTile != null ? concTile : (pathSprite != null ? pathSprite : plazaSprite);
                }
                else if ((isCastlePlaza || isCenterSquare || isGateYard) && plazaSprite != null)
                {
                    tile = plazaSprite;
                }
                else if ((isGrandAvenue || isCrossMid || isWestSt || isEastSt || isBeachRoad ||
                          isWestDistrict || isEastDistrict) && (pathSprite != null || plazaSprite != null))
                {
                    tile = pathSprite != null ? pathSprite : plazaSprite;
                }
                else
                {
                    tile = groundSprites[rng.Next(groundSprites.Length)];
                }

                CreateSprite($"IC_{gx}_{gy}", terrain, tile, pos, 1f, order);
            }
        }

        // 2. Frost-Marble Entry Gate on SE road (flipped to face SE/NW across crossroad back to Rừng Băng Giá)
        if (gateSprite != null)
        {
            Vector2 gPos = GridToLocal(entryGateGrid.x, entryGateGrid.y);
            GameObject gateGo = CreateSprite("IceCity_Exit_Gate", props, gateSprite, gPos, 1.18f, -Mathf.RoundToInt(gPos.y * sortScale));
            if (gateGo != null && gateGo.TryGetComponent(out SpriteRenderer gateSr))
                gateSr.flipX = true;
            GateArchSplit25D.Apply(gateGo, sortScale);
        }

        // 2b. Brutalist Concrete Portal Gate at the North corner (gx=8.5, gy=8.5) leading to Thành Phố Bê Tông
        Sprite brutalGateSp = Resources.Load<Sprite>("FantasiaBrutalCity/brutal_gate");
        if (brutalGateSp != null)
        {
            Vector2 bgPos = GridToLocal(8.5f, 8.5f);
            GameObject bgGo = CreateSprite("IceCity_To_Brutal_Gate", props, brutalGateSp, bgPos, 1.08f, -Mathf.RoundToInt(bgPos.y * sortScale));
            if (bgGo != null && bgGo.TryGetComponent(out SpriteRenderer bgSr))
                bgSr.flipX = true; // opens SE straight down the brutalist spur road toward Castle Plaza
            GateArchSplit25D.Apply(bgGo, sortScale);
            _cachedBrutalGate = bgGo != null ? bgGo.transform : null;

            Sprite brutalLampSp = Resources.Load<Sprite>("FantasiaBrutalCity/brutal_lamp");
            if (brutalLampSp != null)
            {
                CreateDepthSorted("Brutal_Gate_Lamp_L", props, brutalLampSp, GridToLocal(10.8f, 6.8f), 0.72f);
                CreateDepthSorted("Brutal_Gate_Lamp_R", props, brutalLampSp, GridToLocal(7.0f, 11.4f), 0.72f);
            }
        }

        // 3. Towering Glacier Ice Palace crowning the north terrace
        if (castleSprite != null)
        {
            CreateDepthSorted("IceCity_Royal_Palace", props, castleSprite, GridToLocal(castleGrid.x, castleGrid.y), 1.24f);
        }

        // 4. Grand Frozen Crystal Fountain centerpiece
        if (fountainSprite != null)
        {
            CreateDepthSorted("IceCity_Central_Fountain", props, fountainSprite, GridToLocal(fountainGrid.x, fountainGrid.y), 1.06f);
        }

        // 5. Four Snow-Dusted Arched Bridges spanning both frozen canals (ground layer so players walk ON top!)
        if (bridgeSprite != null)
        {
            CreateSprite("IceCity_Bridge_S", props, bridgeSprite, GridToLocal(cx, 50.0f), 1.24f, GateArchSplit25D.BridgeGroundOrder);
            CreateSprite("IceCity_Bridge_NW", props, bridgeSprite, GridToLocal(18f, 23.0f), 1.18f, GateArchSplit25D.BridgeGroundOrder);
            CreateSprite("IceCity_Bridge_NC", props, bridgeSprite, GridToLocal(cx, 23.0f), 1.24f, GateArchSplit25D.BridgeGroundOrder);
            CreateSprite("IceCity_Bridge_NE", props, bridgeSprite, GridToLocal(54f, 23.0f), 1.18f, GateArchSplit25D.BridgeGroundOrder);
        }

        // 6. 14 Frost Townhouses lining West, East & South avenues
        if (townhouseSprite != null)
        {
            Vector2[] houses =
            {
                // West Quarter
                new Vector2(13f, 32f), new Vector2(22f, 32f),
                new Vector2(13f, 41f), new Vector2(22f, 41f),
                // East Quarter
                new Vector2(50f, 32f), new Vector2(59f, 32f),
                new Vector2(50f, 41f), new Vector2(59f, 41f),
                // North Citadel Flank Manors
                new Vector2(16f, 15f), new Vector2(23f, 15f),
                new Vector2(49f, 15f), new Vector2(56f, 15f),
                // South Market Gatehouses
                new Vector2(26f, 57f), new Vector2(46f, 57f),
            };
            for (int i = 0; i < houses.Length; i++)
            {
                CreateDepthSorted($"IceCity_Townhouse_{i + 1}", props, townhouseSprite, GridToLocal(houses[i].x, houses[i].y), 0.96f);
            }
        }

        // 7. 4 Cozy Outer Winter Cabins nestled in snow-tree parks
        if (cabinSprite != null)
        {
            Vector2[] cabins =
            {
                new Vector2(13f, 56f), new Vector2(59f, 56f),
                new Vector2(10f, 18f), new Vector2(62f, 18f),
            };
            for (int i = 0; i < cabins.Length; i++)
            {
                CreateDepthSorted($"IceCity_Cabin_{i + 1}", props, cabinSprite, GridToLocal(cabins[i].x, cabins[i].y), 0.90f);
            }
        }

        // 8. Radiant Ice Crystal Spires decorating Palace Terrace & Fountain Square
        if (crystalSprite != null)
        {
            Vector2[] crystals =
            {
                new Vector2(cx - 8.5f, 16f), new Vector2(cx + 8.5f, 16f),
                new Vector2(cx - 7.5f, 30f), new Vector2(cx + 7.5f, 30f),
                new Vector2(cx - 7.5f, 42f), new Vector2(cx + 7.5f, 42f),
                new Vector2(cx - 6.5f, 61f), new Vector2(cx + 6.5f, 61f),
            };
            for (int i = 0; i < crystals.Length; i++)
            {
                CreateDepthSorted($"IceCity_Crystal_{i + 1}", props, crystalSprite, GridToLocal(crystals[i].x, crystals[i].y), 0.88f);
            }
        }

        // 9. Frosted Marble Benches & Snow Urns encircling the Central Fountain
        if (benchSprite != null)
        {
            Vector2[] benches =
            {
                new Vector2(cx - 4.4f, 34f), new Vector2(cx + 4.4f, 34f),
                new Vector2(cx - 4.4f, 38.2f), new Vector2(cx + 4.4f, 38.2f),
            };
            for (int i = 0; i < benches.Length; i++)
            {
                CreateDepthSorted($"IceCity_Bench_{i + 1}", props, benchSprite, GridToLocal(benches[i].x, benches[i].y), 0.72f);
            }
        }
        if (urnSprite != null)
        {
            Vector2[] urns =
            {
                new Vector2(cx - 5.2f, 19.5f), new Vector2(cx + 5.2f, 19.5f),
                new Vector2(cx - 5.2f, 31.2f), new Vector2(cx + 5.2f, 31.2f),
                new Vector2(cx - 5.2f, 41.2f), new Vector2(cx + 5.2f, 41.2f),
            };
            for (int i = 0; i < urns.Length; i++)
            {
                CreateDepthSorted($"IceCity_Urn_{i + 1}", props, urnSprite, GridToLocal(urns[i].x, urns[i].y), 0.68f);
            }
        }

        // 10. Glowing Frost-Cyan Lanterns along avenues & bridges
        if (lanternSprite != null)
        {
            float[] lanYs = { 61.5f, 55.5f, 50.0f, 45.0f, 40.5f, 32.0f, 27.5f, 23.0f, 19.0f };
            for (int i = 0; i < lanYs.Length; i++)
            {
                CreateDepthSorted($"IceCity_Lantern_L_{i}", props, lanternSprite, GridToLocal(cx - 4.0f, lanYs[i]), 0.68f);
                CreateDepthSorted($"IceCity_Lantern_R_{i}", props, lanternSprite, GridToLocal(cx + 4.0f, lanYs[i]), 0.68f);
            }
        }

        // 11. White Snow Trees & Frost Grass lining the outer winter park belt
        for (int gx = 1; gx < mapWidth - 1; gx++)
        {
            for (int gy = 1; gy < mapHeight - 1; gy++)
            {
                bool outerRing = gx <= 6 || gy <= 5 || gx >= mapWidth - 7 || gy >= mapHeight - 6;
                bool isCanal = (gy >= 48 && gy <= 52) || (gy >= 21 && gy <= 25);
                bool inCityCore = (gx >= 9 && gx <= 63 && gy >= 27 && gy <= 46) ||
                                  (gx >= 60 && gx <= 69 && gy >= 30 && gy <= 42) ||
                                  (Mathf.Abs(gx - cx) <= 13 && gy >= 6 && gy <= 23) ||
                                  (Mathf.Abs(gx - cx) <= 9 && gy >= 54 && gy <= 67) ||
                                  (Mathf.Abs(gx - cx) <= 5 && gy >= 10 && gy <= 67) ||
                                  (gx >= 8 && gx <= 26 && gy >= 12 && gy <= 21) ||
                                  (gx >= 46 && gx <= 66 && gy >= 8 && gy <= 21) ||
                                  (gx >= 4 && gx <= 14 && gy >= 4 && gy <= 14) ||
                                  (gx >= 8 && gx <= 29 && gy >= 7 && gy <= 12) ||
                                  Vector2.Distance(new Vector2(gx, gy), new Vector2(26f, 57f)) <= 4.2f ||
                                  Vector2.Distance(new Vector2(gx, gy), new Vector2(46f, 57f)) <= 4.2f ||
                                  Vector2.Distance(new Vector2(gx, gy), new Vector2(13f, 56f)) <= 4.0f ||
                                  Vector2.Distance(new Vector2(gx, gy), new Vector2(59f, 56f)) <= 4.0f;
                bool onWallStrip = Mathf.Abs(gx - 5.5f) <= 2.2f || Mathf.Abs(gx - 65.5f) <= 2.2f ||
                                   Mathf.Abs(gy - 5.5f) <= 2.2f || Mathf.Abs(gy - 65.5f) <= 2.2f;
                if (isCanal || inCityCore || onWallStrip) continue;

                int roll = rng.Next(100);
                Vector2 pos = GridToLocal(gx + (float)(rng.NextDouble() - 0.5f) * 0.35f, gy + (float)(rng.NextDouble() - 0.5f) * 0.25f);
                if (treeSprites != null && treeSprites.Length > 0 && (outerRing ? roll < 76 : roll < 30))
                {
                    int tIdx = rng.Next(treeSprites.Length);
                    CreateDepthSorted($"IceCityTree_{gx}_{gy}", props, treeSprites[tIdx], pos, 0.78f + (float)rng.NextDouble() * 0.30f);
                }
                else if (decorSprites != null && decorSprites.Length > 0 && roll >= 30 && roll < 68)
                {
                    CreateDepthSorted($"IceCityGrass_{gx}_{gy}", props, decorSprites[rng.Next(decorSprites.Length)], pos, 0.58f + (float)rng.NextDouble() * 0.26f);
                }
            }
        }

        // 12. Frost-Marble City Perimeter Walls & Glacier Watchtowers (matching ice_castle.png)
        BuildIcePerimeterWalls(props);

        _boundsBuilt = false;
        EnsureBounds();
    }

    private void BuildIcePerimeterWalls(Transform parent)
    {
        Sprite wSW = Resources.Load<Sprite>("FantasiaIceCity/ice_wall_sw");
        Sprite wSE = Resources.Load<Sprite>("FantasiaIceCity/ice_wall_se");
        Sprite wbSW = Resources.Load<Sprite>("FantasiaIceCity/ice_wall_banner_sw") ?? wSW;
        Sprite wbSE = Resources.Load<Sprite>("FantasiaIceCity/ice_wall_banner_se") ?? wSE;
        Sprite tower = Resources.Load<Sprite>("FantasiaIceCity/ice_wall_tower");
        if (wSW == null || wSE == null) return;

        const float xW = 5.5f;
        const float xE = 65.5f;
        const float yN = 5.5f;
        const float yS = 65.5f;

        // North & South frost-marble curtain walls (SW-facing, 30 seamless 2-tile segments)
        int seg = 0;
        for (float gx = xW + 1.0f; gx <= xE - 0.5f; gx += 2.0f)
        {
            Sprite ns = (seg % 3 == 1) ? wbSW : wSW;
            CreateDepthSorted($"IceCity_Wall_N_{seg}", parent, ns, GridToLocal(gx, yN), 1.0f);
            CreateDepthSorted($"IceCity_Wall_S_{seg}", parent, ns, GridToLocal(gx, yS), 1.0f);
            seg++;
        }

        // West & East curtain walls (SE-facing; clean openings for both frozen canals & East Exit Gate at gy=36!)
        seg = 0;
        for (float gy = yN + 1.0f; gy <= yS - 0.5f; gy += 2.0f)
        {
            bool inNorthCanal = gy > 21.2f && gy < 24.8f;
            bool inSouthCanal = gy > 48.2f && gy < 51.8f;
            if (inNorthCanal || inSouthCanal) { seg++; continue; }

            Sprite ew = (seg % 3 == 1) ? wbSE : wSE;
            CreateDepthSorted($"IceCity_Wall_W_{seg}", parent, ew, GridToLocal(xW, gy), 1.0f);
            if (!(gy > 31.8f && gy < 40.2f))
            {
                CreateDepthSorted($"IceCity_Wall_E_{seg}", parent, ew, GridToLocal(xE, gy), 1.0f);
            }
            seg++;
        }

        // Corner, gate-flanking barbican, canal-gate & interval glacier watchtowers (+32 sort bias for seamless corner lock)
        if (tower != null)
        {
            Vector2[] towers =
            {
                // 4 grand corners
                new Vector2(xW, yN), new Vector2(xE, yN),
                new Vector2(xW, yS), new Vector2(xE, yS),
                // East Exit Gate barbicans (gy=36)
                new Vector2(xE, 32.0f), new Vector2(xE, 40.0f),
                // Twin canal water-gate bastions (West & East)
                new Vector2(xW, 21.5f), new Vector2(xW, 25.0f),
                new Vector2(xW, 48.5f), new Vector2(xW, 52.0f),
                new Vector2(xE, 21.5f), new Vector2(xE, 25.0f),
                new Vector2(xE, 48.5f), new Vector2(xE, 52.0f),
                // Interval bastions along North, South & West walls
                new Vector2(20.5f, yN), new Vector2(50.5f, yN),
                new Vector2(20.5f, yS), new Vector2(35.5f, yS), new Vector2(50.5f, yS),
                new Vector2(xW, 35.5f),
            };
            for (int i = 0; i < towers.Length; i++)
            {
                Vector2 tp = GridToLocal(towers[i].x, towers[i].y);
                CreateSprite($"IceCity_Wall_Tower_{i + 1}", parent, tower, tp, 1.02f, -Mathf.RoundToInt(tp.y * sortScale) + 32);
            }
        }
    }

    private void EnsureBounds()
    {
        if (_boundsBuilt) return;
        _blockedRects.Clear();
        // Royal Ice Palace footprint (bottom-pivot isometric foundation)
        _blockedRects.Add(new Rect(castleGrid.x - 5.4f, castleGrid.y - 5.4f, 6.4f, 6.9f));
        // Central fountain basin
        _blockedRects.Add(new Rect(fountainGrid.x - 1.9f, fountainGrid.y - 1.5f, 3.8f, 3.0f));
        // South canal banks (open across center bridge cx +/- 3.2)
        _blockedRects.Add(new Rect(0f, 49.1f, 32.8f, 2.0f));
        _blockedRects.Add(new Rect(39.2f, 49.1f, 33.0f, 2.0f));
        // North canal banks (open across 3 bridges: x=18, x=36, x=54)
        _blockedRects.Add(new Rect(0f, 22.1f, 15.6f, 2.0f));
        _blockedRects.Add(new Rect(20.4f, 22.1f, 12.6f, 2.0f));
        _blockedRects.Add(new Rect(39.2f, 22.1f, 12.4f, 2.0f));
        _blockedRects.Add(new Rect(56.4f, 22.1f, 16.0f, 2.0f));
        // 14 Frost Townhouses footprint colliders
        Vector2[] houses =
        {
            new Vector2(13f, 32f), new Vector2(22f, 32f),
            new Vector2(13f, 41f), new Vector2(22f, 41f),
            new Vector2(50f, 32f), new Vector2(59f, 32f),
            new Vector2(50f, 41f), new Vector2(59f, 41f),
            new Vector2(16f, 15f), new Vector2(23f, 15f),
            new Vector2(49f, 15f), new Vector2(56f, 15f),
            new Vector2(26f, 57f), new Vector2(46f, 57f),
        };
        for (int i = 0; i < houses.Length; i++)
            _blockedRects.Add(new Rect(houses[i].x - 2.90f, houses[i].y - 2.90f, 3.45f, 3.90f));
        // 4 Outer Winter Cabins footprint colliders
        Vector2[] cabins =
        {
            new Vector2(13f, 56f), new Vector2(59f, 56f),
            new Vector2(10f, 18f), new Vector2(62f, 18f),
        };
        for (int i = 0; i < cabins.Length; i++)
            _blockedRects.Add(new Rect(cabins[i].x - 2.30f, cabins[i].y - 2.30f, 3.00f, 3.15f));
        _boundsBuilt = true;
    }

    public bool IsWalkableLocal(Vector2 localPos)
    {
        EnsureBounds();
        Vector2 g = LocalToGrid(localPos);
        bool inEastGateCorridor = Mathf.Abs(g.y - entryGateGrid.y) <= 3.0f;
        float maxX = inEastGateCorridor ? 67.0f : 64.6f;
        if (g.x < 6.4f || g.x > maxX || g.y < 6.4f || g.y > 64.6f)
            return false;
        for (int i = 0; i < _blockedRects.Count; i++)
        {
            if (_blockedRects[i].Contains(g)) return false;
        }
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

    private GameObject CreateSprite(string n, Transform p, Sprite s, Vector2 pos, float sc, int order)
    {
        if (s == null) return null;
        GameObject go = new GameObject(n);
        go.transform.SetParent(p, false);
        go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        go.transform.localScale = Vector3.one * sc;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
        sr.sortingOrder = order;
        return go;
    }

    private void CreateDepthSorted(string n, Transform p, Sprite s, Vector2 pos, float sc)
    {
        CreateSprite(n, p, s, pos, sc, -Mathf.RoundToInt(pos.y * sortScale));
    }
}
