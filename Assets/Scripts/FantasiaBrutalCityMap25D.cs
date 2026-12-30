using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Monumental 72x72 isometric Brutalist Concrete City ("Thành Phố Bê Tông")
/// accessed from the North corner portal of Thành phố Băng Giá (grid 8.5, 8.5).
/// Features:
/// - Board-formed concrete plazas, dark basalt boulevards & twin steel-grey reflecting canals
/// - 4 concrete slab bridges with continuous canal water underneath
/// - Towering Central Ministry Citadel (brutal_citadel) crowning the northern terrace
/// - Central plaza amber beacon monolith (brutal_monument)
/// - 12 alternating residential slab towers & Habitat-67 modular cube blocks
/// - Amber sodium-vapor streetlamps, walnut-slat concrete benches, planters & architectural trees
/// - Auto-loads sprites from Resources/FantasiaBrutalCity/ if Inspector slots are empty.
/// </summary>
[DisallowMultipleComponent]
public class FantasiaBrutalCityMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Map Size")]
    [SerializeField, Min(40)] private int mapWidth = 72;
    [SerializeField, Min(40)] private int mapHeight = 72;
    [SerializeField] private int seed = 20261229;

    [Header("Tile Spacing (2:1 Isometric)")]
    [SerializeField] private float tileStepX = 0.94f;
    [SerializeField] private float tileStepY = 0.47f;
    [SerializeField] private float sortScale = 100f;

    [Header("Concrete Terrain & Flora")]
    [SerializeField] private Material spriteMaterial;
    [SerializeField] private Sprite[] groundSprites;
    [SerializeField] private Sprite plazaSprite;
    [SerializeField] private Sprite pathSprite;
    [SerializeField] private Sprite waterSprite;
    [SerializeField] private Sprite[] treeSprites;

    [Header("Brutalist Architecture & Props")]
    [SerializeField] private Sprite gateSprite;
    [SerializeField] private Sprite citadelSprite;
    [SerializeField] private Sprite towerASprite;
    [SerializeField] private Sprite towerBSprite;
    [SerializeField] private Sprite monumentSprite;
    [SerializeField] private Sprite bridgeSprite;
    [SerializeField] private Sprite lampSprite;
    [SerializeField] private Sprite benchSprite;
    [SerializeField] private Sprite planterSprite;

    [Header("Key Coordinates")]
    [SerializeField] private Vector2 entryGateGrid = new Vector2(62.5f, 62.5f);
    [SerializeField] private Vector2 spawnGrid = new Vector2(58.5f, 58.5f);
    [SerializeField] private Vector2 monumentGrid = new Vector2(36f, 36.0f);
    [SerializeField] private Vector2 citadelGrid = new Vector2(36f, 12.5f);

    private const string GeneratedContainerName = "GeneratedBrutalCity";
    private const string LayoutVersionMarker = "__CityWalls_v2";
    private static readonly Vector2 SyncedEntryGateGrid = new Vector2(62.5f, 62.5f);
    private static readonly Vector2 SyncedSpawnGrid = new Vector2(58.5f, 58.5f);
    private const string ResourcePrefix = "FantasiaBrutalCity/";

    private Transform _cachedExitGate;
    private readonly List<Rect> _blockedRects = new List<Rect>();
    private bool _boundsBuilt;

    public int MapWidth => mapWidth;
    public int MapHeight => mapHeight;
    public Vector2 SpawnLocalPosition => GridToLocal(spawnGrid.x, spawnGrid.y);
    public Vector2 CitadelLocalPosition => GridToLocal(citadelGrid.x, citadelGrid.y);
    public Vector2 MonumentLocalPosition => GridToLocal(monumentGrid.x, monumentGrid.y);

    public Vector2 ExitGateLocalPosition
    {
        get
        {
            if (_cachedExitGate == null)
                _cachedExitGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/Brutal_Exit_Gate");
            if (_cachedExitGate != null)
                return new Vector2(_cachedExitGate.localPosition.x, _cachedExitGate.localPosition.y);
            return GridToLocal(entryGateGrid.x, entryGateGrid.y);
        }
    }

    private void EnsureSpritesLoaded()
    {
        if (groundSprites == null || groundSprites.Length == 0 || groundSprites[0] == null)
        {
            groundSprites = new[]
            {
                Resources.Load<Sprite>(ResourcePrefix + "brutal_ground_00"),
                Resources.Load<Sprite>(ResourcePrefix + "brutal_ground_01"),
                Resources.Load<Sprite>(ResourcePrefix + "brutal_ground_02"),
            };
        }
        if (plazaSprite == null) plazaSprite = Resources.Load<Sprite>(ResourcePrefix + "brutal_plaza_00");
        if (pathSprite == null) pathSprite = Resources.Load<Sprite>(ResourcePrefix + "brutal_path_00");
        if (waterSprite == null) waterSprite = Resources.Load<Sprite>(ResourcePrefix + "brutal_water_00");
        if (treeSprites == null || treeSprites.Length == 0 || treeSprites[0] == null)
        {
            treeSprites = new[]
            {
                Resources.Load<Sprite>(ResourcePrefix + "brutal_tree_00"),
                Resources.Load<Sprite>(ResourcePrefix + "brutal_tree_01"),
            };
        }
        if (gateSprite == null) gateSprite = Resources.Load<Sprite>(ResourcePrefix + "brutal_gate");
        if (citadelSprite == null) citadelSprite = Resources.Load<Sprite>(ResourcePrefix + "brutal_citadel");
        if (towerASprite == null) towerASprite = Resources.Load<Sprite>(ResourcePrefix + "brutal_tower_a");
        if (towerBSprite == null) towerBSprite = Resources.Load<Sprite>(ResourcePrefix + "brutal_tower_b");
        if (monumentSprite == null) monumentSprite = Resources.Load<Sprite>(ResourcePrefix + "brutal_monument");
        if (bridgeSprite == null) bridgeSprite = Resources.Load<Sprite>(ResourcePrefix + "brutal_bridge");
        if (lampSprite == null) lampSprite = Resources.Load<Sprite>(ResourcePrefix + "brutal_lamp");
        if (benchSprite == null) benchSprite = Resources.Load<Sprite>(ResourcePrefix + "brutal_bench");
        if (planterSprite == null) planterSprite = Resources.Load<Sprite>(ResourcePrefix + "brutal_planter");
    }

    private void SyncGateCoordinates()
    {
        // Enforce compass-synced South corner return gate (opposite IceCity North exit gate)
        entryGateGrid = SyncedEntryGateGrid;
        spawnGrid = SyncedSpawnGrid;
    }

    private void EnsureGenerated()
    {
        SyncGateCoordinates();
        Transform gen = transform.Find(GeneratedContainerName);
        if (gen == null || gen.Find(LayoutVersionMarker) == null)
        {
            BuildBrutalCity();
        }
    }

    private void Awake()
    {
        EnsureSpritesLoaded();
        EnsureGenerated();
        _cachedExitGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/Brutal_Exit_Gate");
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

    public void BuildBrutalCity()
    {
        SyncGateCoordinates();
        EnsureSpritesLoaded();

        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        if (groundSprites == null || groundSprites.Length == 0 || groundSprites[0] == null)
        {
            Debug.LogWarning("[FantasiaBrutalCityMap25D] Missing concrete ground sprites in Resources/FantasiaBrutalCity/.");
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

        // 1. Poured concrete grounds, coffered plazas, dark basalt boulevards & twin reflecting canals
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int sx = Mathf.Max(0, sum - (mapHeight - 1));
            int ex = Mathf.Min(mapWidth - 1, sum);
            for (int gx = sx; gx <= ex; gx++)
            {
                int gy = sum - gx;
                Vector2 pos = GridToLocal(gx, gy);
                int order = -20000 + sum * 2;

                // Continuous steel-grey water underneath all 4 concrete bridges!
                bool isSouthCanal = gy >= 49 && gy <= 51;
                bool isNorthCanal = gy >= 22 && gy <= 24;
                bool isWater = (isSouthCanal || isNorthCanal) && waterSprite != null;

                bool isGrandAvenue = Mathf.Abs(gx - cx) <= 3 && gy >= 14 && gy <= 66;
                bool isCrossMid = Mathf.Abs(gy - 36) <= 2 && gx >= 10 && gx <= 62;
                bool isWestSt = Mathf.Abs(gx - 18) <= 1 && gy >= 16 && gy <= 46;
                bool isEastSt = Mathf.Abs(gx - 54) <= 1 && gy >= 16 && gy <= 46;

                bool isCitadelPlaza = Mathf.Abs(gx - cx) <= 11 && gy >= 7 && gy <= 21;
                bool isCenterSquare = Mathf.Abs(gx - cx) <= 9 && gy >= 29 && gy <= 43;
                bool isGateYard = (Mathf.Abs(gx - cx) <= 7 && gy >= 56 && gy <= 66) ||
                                  (gx >= 57 && gx <= 66 && gy >= 57 && gy <= 66);
                bool isSouthGateRoad = gy >= 60 && gy <= 64 && gx >= 36 && gx <= 62;
                bool isWestDistrict = gx >= 10 && gx <= 25 && gy >= 29 && gy <= 44;
                bool isEastDistrict = gx >= 47 && gx <= 62 && gy >= 29 && gy <= 44;

                Sprite tile;
                if (isWater)
                {
                    tile = waterSprite;
                }
                else if ((isCitadelPlaza || isCenterSquare || isGateYard) && plazaSprite != null)
                {
                    tile = plazaSprite;
                }
                else if ((isGrandAvenue || isCrossMid || isWestSt || isEastSt || isWestDistrict || isEastDistrict || isSouthGateRoad) && pathSprite != null)
                {
                    tile = pathSprite;
                }
                else
                {
                    Sprite picked = groundSprites[rng.Next(groundSprites.Length)];
                    tile = picked != null ? picked : groundSprites[0];
                }

                CreateSprite($"BC_{gx}_{gy}", terrain, tile, pos, 1f, order);
            }
        }

        // 2. Monumental Brutalist Portal Gate at South corner (flipped to align across NW-SE South Connector back to Ice City)
        if (gateSprite != null)
        {
            Vector2 gPos = GridToLocal(entryGateGrid.x, entryGateGrid.y);
            GameObject gateGo = CreateSprite("Brutal_Exit_Gate", props, gateSprite, gPos, 1.18f, -Mathf.RoundToInt(gPos.y * sortScale));
            if (gateGo != null && gateGo.TryGetComponent(out SpriteRenderer gateSr))
                gateSr.flipX = true;
            GateArchSplit25D.Apply(gateGo, sortScale);
        }

        // 3. Towering Central Ministry Citadel crowning the north terrace
        if (citadelSprite != null)
        {
            CreateDepthSorted("Brutal_Ministry_Citadel", props, citadelSprite, GridToLocal(citadelGrid.x, citadelGrid.y), 1.28f);
        }

        // 4. Central Plaza Reflecting Obelisk & Amber Light Beacon
        if (monumentSprite != null)
        {
            CreateDepthSorted("Brutal_Central_Monument", props, monumentSprite, GridToLocal(monumentGrid.x, monumentGrid.y), 1.12f);
        }

        // 5. Four Concrete Slab Bridges spanning both sunken reflecting canals
        if (bridgeSprite != null)
        {
            CreateSprite("Brutal_Bridge_S", props, bridgeSprite, GridToLocal(cx, 50.0f), 1.24f, GateArchSplit25D.BridgeGroundOrder);
            CreateSprite("Brutal_Bridge_NW", props, bridgeSprite, GridToLocal(18f, 23.0f), 1.18f, GateArchSplit25D.BridgeGroundOrder);
            CreateSprite("Brutal_Bridge_NC", props, bridgeSprite, GridToLocal(cx, 23.0f), 1.24f, GateArchSplit25D.BridgeGroundOrder);
            CreateSprite("Brutal_Bridge_NE", props, bridgeSprite, GridToLocal(54f, 23.0f), 1.18f, GateArchSplit25D.BridgeGroundOrder);
        }

        // 6. 12 Alternating Brutalist Slab Towers & Habitat-67 Modular Blocks
        Vector2[] towers =
        {
            // West Quarter
            new Vector2(13f, 32f), new Vector2(22f, 32f),
            new Vector2(13f, 41f), new Vector2(22f, 41f),
            // East Quarter
            new Vector2(50f, 32f), new Vector2(59f, 32f),
            new Vector2(50f, 41f), new Vector2(59f, 41f),
            // North Ministry Flanks
            new Vector2(17f, 14.5f), new Vector2(55f, 14.5f),
            // South Gate Flank Towers
            new Vector2(25f, 57f), new Vector2(47f, 57f),
        };
        for (int i = 0; i < towers.Length; i++)
        {
            Sprite sp = (i % 2 == 0 ? towerASprite : towerBSprite) ?? towerASprite ?? towerBSprite;
            if (sp != null)
            {
                float sc = (i >= 8 && i <= 9) ? 1.04f : 0.96f;
                CreateDepthSorted($"Brutal_Tower_{i + 1}", props, sp, GridToLocal(towers[i].x, towers[i].y), sc);
            }
        }

        // 7. Heavy Cast-Concrete Benches with Dark-Walnut Slats framing the Central Monument Plaza
        if (benchSprite != null)
        {
            Vector2[] benches =
            {
                new Vector2(cx - 4.8f, 33.8f), new Vector2(cx + 4.8f, 33.8f),
                new Vector2(cx - 4.8f, 38.4f), new Vector2(cx + 4.8f, 38.4f),
                new Vector2(cx - 5.8f, 18.8f), new Vector2(cx + 5.8f, 18.8f),
            };
            for (int i = 0; i < benches.Length; i++)
            {
                CreateDepthSorted($"Brutal_Bench_{i + 1}", props, benchSprite, GridToLocal(benches[i].x, benches[i].y), 0.78f);
            }
        }

        // 8. Geometric Concrete Planters with Trimmed Olive-Sage Boxwoods
        if (planterSprite != null)
        {
            Vector2[] planters =
            {
                new Vector2(cx - 7.8f, 16.5f), new Vector2(cx + 7.8f, 16.5f),
                new Vector2(cx - 7.2f, 30.8f), new Vector2(cx + 7.2f, 30.8f),
                new Vector2(cx - 7.2f, 41.2f), new Vector2(cx + 7.2f, 41.2f),
                new Vector2(cx - 6.2f, 60.5f), new Vector2(cx + 6.2f, 60.5f),
                new Vector2(12f, 56f), new Vector2(54f, 56f),
            };
            for (int i = 0; i < planters.Length; i++)
            {
                CreateDepthSorted($"Brutal_Planter_{i + 1}", props, planterSprite, GridToLocal(planters[i].x, planters[i].y), 0.80f);
            }
        }

        // 9. Amber Sodium-Vapor Cantilever Streetlamps along the Grand Boulevard
        if (lampSprite != null)
        {
            float[] lanYs = { 61.5f, 55.5f, 45.5f, 40.5f, 31.8f, 27.5f, 19.2f };
            for (int i = 0; i < lanYs.Length; i++)
            {
                CreateDepthSorted($"Brutal_Lamp_L_{i}", props, lampSprite, GridToLocal(cx - 4.0f, lanYs[i]), 0.74f);
                CreateDepthSorted($"Brutal_Lamp_R_{i}", props, lampSprite, GridToLocal(cx + 4.0f, lanYs[i]), 0.74f);
            }
        }

        // 10. Minimalist Architectural Urban Trees framing the outer brutalist park belt
        if (treeSprites != null && treeSprites.Length > 0)
        {
            for (int gx = 2; gx < mapWidth - 2; gx++)
            {
                for (int gy = 2; gy < mapHeight - 2; gy++)
                {
                    bool outerRing = gx <= 6 || gy <= 5 || gx >= mapWidth - 7 || gy >= mapHeight - 6;
                    bool isCanal = (gy >= 48 && gy <= 52) || (gy >= 21 && gy <= 25);
                    bool inCityCore = (gx >= 9 && gx <= 63 && gy >= 27 && gy <= 46) ||
                                      (Mathf.Abs(gx - cx) <= 13 && gy >= 6 && gy <= 23) ||
                                      (Mathf.Abs(gx - cx) <= 9 && gy >= 54 && gy <= 67) ||
                                      (Mathf.Abs(gx - cx) <= 5 && gy >= 10 && gy <= 67) ||
                                      (gx >= 13 && gx <= 22 && gy >= 11 && gy <= 19) ||
                                      (gx >= 50 && gx <= 60 && gy >= 11 && gy <= 19) ||
                                      (gx >= 55 && gx <= 68 && gy >= 55 && gy <= 68) ||
                                      (gx >= 34 && gx <= 64 && gy >= 58 && gy <= 66) ||
                                      Vector2.Distance(new Vector2(gx, gy), new Vector2(25f, 57f)) <= 4.4f ||
                                      Vector2.Distance(new Vector2(gx, gy), new Vector2(47f, 57f)) <= 4.4f;
                    bool onWallStrip = Mathf.Abs(gx - 5.5f) <= 2.2f || Mathf.Abs(gx - 65.5f) <= 2.2f ||
                                       Mathf.Abs(gy - 5.5f) <= 2.2f || Mathf.Abs(gy - 65.5f) <= 2.2f;
                    if (isCanal || inCityCore || onWallStrip) continue;

                    // Crisp rhythmic spacing suited to Brutalist urban planning
                    if ((gx + gy) % 2 != 0 && !outerRing) continue;
                    int roll = rng.Next(100);
                    if (outerRing ? roll < 42 : roll < 16)
                    {
                        Sprite sp = treeSprites[rng.Next(treeSprites.Length)];
                        if (sp != null)
                        {
                            Vector2 pos = GridToLocal(gx + (float)(rng.NextDouble() - 0.5f) * 0.25f, gy + (float)(rng.NextDouble() - 0.5f) * 0.20f);
                            CreateDepthSorted($"BrutalTree_{gx}_{gy}", props, sp, pos, 0.80f + (float)rng.NextDouble() * 0.22f);
                        }
                    }
                }
            }
        }

        // 11. Monumental Board-Formed Concrete Brutalist Perimeter Walls & Bastion Pylons
        BuildBrutalPerimeterWalls(props);

        _boundsBuilt = false;
        EnsureBounds();
    }

    private void BuildBrutalPerimeterWalls(Transform parent)
    {
        Sprite wSW = Resources.Load<Sprite>(ResourcePrefix + "brutal_wall_sw");
        Sprite wSE = Resources.Load<Sprite>(ResourcePrefix + "brutal_wall_se");
        Sprite wbSW = Resources.Load<Sprite>(ResourcePrefix + "brutal_wall_banner_sw") ?? wSW;
        Sprite wbSE = Resources.Load<Sprite>(ResourcePrefix + "brutal_wall_banner_se") ?? wSE;
        Sprite tower = Resources.Load<Sprite>(ResourcePrefix + "brutal_wall_tower");
        if (wSW == null || wSE == null) return;

        const float xW = 5.5f;
        const float xE = 65.5f;
        const float yN = 5.5f;
        const float yS = 65.5f;

        // North & South monolithic concrete curtain walls (SW-facing, 30 seamless 2-tile segments)
        int seg = 0;
        for (float gx = xW + 1.0f; gx <= xE - 0.5f; gx += 2.0f)
        {
            Sprite ns = (seg % 3 == 1) ? wbSW : wSW;
            CreateDepthSorted($"Brutal_Wall_N_{seg}", parent, ns, GridToLocal(gx, yN), 1.0f);
            CreateDepthSorted($"Brutal_Wall_S_{seg}", parent, ns, GridToLocal(gx, yS), 1.0f);
            seg++;
        }

        // West & East concrete curtain walls (SE-facing; clean openings at both reflecting canals & SE gate portal!)
        seg = 0;
        for (float gy = yN + 1.0f; gy <= yS - 0.5f; gy += 2.0f)
        {
            bool inNorthCanal = gy > 21.2f && gy < 24.8f;
            bool inSouthCanal = gy > 48.2f && gy < 51.8f;
            if (inNorthCanal || inSouthCanal) { seg++; continue; }

            Sprite ew = (seg % 3 == 1) ? wbSE : wSE;
            CreateDepthSorted($"Brutal_Wall_W_{seg}", parent, ew, GridToLocal(xW, gy), 1.0f);
            if (!(gy > 59.5f && gy < 65.0f))
            {
                CreateDepthSorted($"Brutal_Wall_E_{seg}", parent, ew, GridToLocal(xE, gy), 1.0f);
            }
            seg++;
        }

        // Corner, canal-gate, portal-flanking & interval Brutalist concrete bastion pylons (+32 sort bias)
        if (tower != null)
        {
            Vector2[] pylons =
            {
                // 4 grand corners
                new Vector2(xW, yN), new Vector2(xE, yN),
                new Vector2(xW, yS), new Vector2(xE, yS),
                // SE Portal Gate flanking pylon
                new Vector2(xE, 59.5f),
                // Twin canal culvert concrete pylons (West & East)
                new Vector2(xW, 21.5f), new Vector2(xW, 25.0f),
                new Vector2(xW, 48.5f), new Vector2(xW, 52.0f),
                new Vector2(xE, 21.5f), new Vector2(xE, 25.0f),
                new Vector2(xE, 48.5f), new Vector2(xE, 52.0f),
                // Interval concrete bastions
                new Vector2(20.5f, yN), new Vector2(50.5f, yN),
                new Vector2(20.5f, yS), new Vector2(35.5f, yS), new Vector2(50.5f, yS),
                new Vector2(xW, 35.5f), new Vector2(xE, 35.5f),
            };
            for (int i = 0; i < pylons.Length; i++)
            {
                Vector2 tp = GridToLocal(pylons[i].x, pylons[i].y);
                CreateSprite($"Brutal_Wall_Tower_{i + 1}", parent, tower, tp, 1.02f, -Mathf.RoundToInt(tp.y * sortScale) + 32);
            }
        }
    }

    private void EnsureBounds()
    {
        if (_boundsBuilt) return;
        _blockedRects.Clear();
        // Central Ministry Citadel footprint
        _blockedRects.Add(new Rect(citadelGrid.x - 5.2f, citadelGrid.y - 4.0f, 10.4f, 6.2f));
        // Central Reflecting Obelisk basin
        _blockedRects.Add(new Rect(monumentGrid.x - 2.2f, monumentGrid.y - 1.8f, 4.4f, 3.6f));
        // South canal banks (open across center bridge cx +/- 3.2)
        _blockedRects.Add(new Rect(0f, 49.1f, 32.8f, 2.0f));
        _blockedRects.Add(new Rect(39.2f, 49.1f, 33.0f, 2.0f));
        // North canal banks (open across 3 bridges: x=18, x=36, x=54)
        _blockedRects.Add(new Rect(0f, 22.1f, 15.6f, 2.0f));
        _blockedRects.Add(new Rect(20.4f, 22.1f, 12.6f, 2.0f));
        _blockedRects.Add(new Rect(39.2f, 22.1f, 12.4f, 2.0f));
        _blockedRects.Add(new Rect(56.4f, 22.1f, 16.0f, 2.0f));
        // 12 Residential Towers & Habitat Blocks footprint colliders
        Vector2[] towers =
        {
            new Vector2(13f, 32f), new Vector2(22f, 32f),
            new Vector2(13f, 41f), new Vector2(22f, 41f),
            new Vector2(50f, 32f), new Vector2(59f, 32f),
            new Vector2(50f, 41f), new Vector2(59f, 41f),
            new Vector2(17f, 14.5f), new Vector2(55f, 14.5f),
            new Vector2(25f, 57f), new Vector2(47f, 57f),
        };
        for (int i = 0; i < towers.Length; i++)
            _blockedRects.Add(new Rect(towers[i].x - 2.1f, towers[i].y - 1.6f, 4.2f, 2.9f));
        _boundsBuilt = true;
    }

    public bool IsWalkableLocal(Vector2 localPos)
    {
        EnsureBounds();
        Vector2 g = LocalToGrid(localPos);
        bool inExitPlaza = g.x >= 59.0f && g.y >= 59.0f;
        float maxX = inExitPlaza ? 66.2f : 64.6f;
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
