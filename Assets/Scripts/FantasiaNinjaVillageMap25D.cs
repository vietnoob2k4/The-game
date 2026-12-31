using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Massive sprawling 84x84 isometric Hidden Ninja Village ("Làng Ninja - Mật Ẩn Thôn"):
/// - Fortified South-West Shinobi Gate returning to Cherry-Blossom Japan
/// - Grand basalt-slate avenue climbing north to the towering Kage Mansion & Dojo Citadel
/// - Twin twilight gorge rivers crossed by 3 dark-cedar arched bridges
/// - 4 distinct districts:
///     1. Central Scroll & Kunai Market Bazaar (stalls, wells, cottages, lanterns)
///     2. West Clan Residential Quarter (clustered charcoal-slate shinobi houses & bamboo)
///     3. East Grand Shinobi Training Grounds (huge courtyard, 12 training dummies, watchtower)
///     4. North Kage / Hokage Sanctuary (elevated stone plaza, dojo citadel, dual lookout towers)
/// - Deep twilight jade-pine, bamboo groves, and crimson autumn maple (momiji) trees.
/// </summary>
[DisallowMultipleComponent]
public class FantasiaNinjaVillageMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Massive Grid Size")]
    [SerializeField, Min(48)] private int mapWidth = 84;
    [SerializeField, Min(48)] private int mapHeight = 84;
    [SerializeField] private int seed = 20260919;

    [Header("Tile Spacing (2:1 Isometric)")]
    [SerializeField] private float tileStepX = 0.94f;
    [SerializeField] private float tileStepY = 0.47f;
    [SerializeField] private float sortScale = 100f;

    [Header("Terrain & Flora")]
    [SerializeField] private Material spriteMaterial;
    [SerializeField] private Sprite[] groundSprites;
    [SerializeField] private Sprite pathSprite;
    [SerializeField] private Sprite waterSprite;
    [SerializeField] private Sprite[] treeSprites;
    [SerializeField] private Sprite[] decorSprites;

    [Header("Shinobi Architecture")]
    [SerializeField] private Sprite gateSprite;
    [SerializeField] private Sprite dojoSprite;
    [SerializeField] private Sprite watchtowerSprite;
    [SerializeField] private Sprite houseSprite;
    [SerializeField] private Sprite stallSprite;
    [SerializeField] private Sprite wellSprite;
    [SerializeField] private Sprite dummySprite;
    [SerializeField] private Sprite lanternSprite;
    [SerializeField] private Sprite bridgeSprite;

    [Header("Key Coordinates")]
    [SerializeField] private Vector2 entryGateGrid = new Vector2(8.0f, 49.0f);
    [SerializeField] private Vector2 spawnGrid = new Vector2(12.0f, 49.0f);
    [SerializeField] private Vector2 dojoGrid = new Vector2(42f, 14.0f);

    private const string GeneratedContainerName = "GeneratedNinjaVillage";
    private const string LayoutVersionMarker = "__SyncGate_v1";
    private static readonly Vector2 SyncedEntryGateGrid = new Vector2(8.0f, 49.0f);
    private static readonly Vector2 SyncedSpawnGrid = new Vector2(12.0f, 49.0f);
    private Transform _cachedExitGate;
    private readonly List<Rect> _blockedRects = new List<Rect>();
    private bool _boundsBuilt;

    public Vector2 SpawnLocalPosition => GridToLocal(spawnGrid.x, spawnGrid.y);
    public Vector2 DojoDoorLocalPosition => GridToLocal(dojoGrid.x, dojoGrid.y + 2.4f);
    public Vector2 DojoExitSpawnLocalPosition => GridToLocal(dojoGrid.x, dojoGrid.y + 5.2f);

    public Vector2 ExitGateLocalPosition
    {
        get
        {
            if (_cachedExitGate == null)
                _cachedExitGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/Ninja_Entry_Gate");
            if (_cachedExitGate != null)
                return new Vector2(_cachedExitGate.localPosition.x, _cachedExitGate.localPosition.y);
            return GridToLocal(entryGateGrid.x, entryGateGrid.y);
        }
    }

    private void SyncGateCoordinates()
    {
        // Enforce compass-synced West return gate (opposite Sakura Japan East exit gate)
        entryGateGrid = SyncedEntryGateGrid;
        spawnGrid = SyncedSpawnGrid;
    }

    private void EnsureGenerated()
    {
        SyncGateCoordinates();
        Transform gen = transform.Find(GeneratedContainerName);
        if (gen == null || gen.Find(LayoutVersionMarker) == null)
        {
            BuildVillage();
        }
    }

    private void Awake()
    {
        EnsureGenerated();
        _cachedExitGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/Ninja_Entry_Gate");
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

    public void BuildVillage()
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
            Debug.LogWarning("[FantasiaNinjaVillageMap25D] Missing ninja groundSprites.");
            return;
        }

        GameObject root = new GameObject(GeneratedContainerName);
        root.transform.SetParent(transform, false);
        new GameObject(LayoutVersionMarker).transform.SetParent(root.transform, false);
        Transform terrain = new GameObject("Terrain").transform; terrain.SetParent(root.transform, false);
        Transform props = new GameObject("StructuresAndFlora").transform; props.SetParent(root.transform, false);

        System.Random rng = new System.Random(seed);
        int cx = mapWidth / 2;

        // 1. Lay massive 84x84 terrain in painter's order
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int sx = Mathf.Max(0, sum - (mapHeight - 1));
            int ex = Mathf.Min(mapWidth - 1, sum);
            for (int gx = sx; gx <= ex; gx++)
            {
                int gy = sum - gx;
                Vector2 pos = GridToLocal(gx, gy);
                int order = -20000 + sum * 2;

                // Twin moody twilight gorge rivers cutting across the valley (continuous under bridges!)
                bool isSouthRiver = gy >= 59 && gy <= 62;
                bool isNorthRiver = gy >= 25 && gy <= 28;
                bool isWater = (isSouthRiver || isNorthRiver) && waterSprite != null;

                // Districts & stone road network
                bool isMainRoad = Mathf.Abs(gx - cx) <= 2 && gy >= 14 && gy <= 78;
                bool isCrossRoadMid = Mathf.Abs(gy - 49) <= 2 && gx >= 5 && gx <= 72;
                bool isCrossRoadUpper = Mathf.Abs(gy - 35) <= 1 && gx >= 12 && gx <= 72;
                bool isWestLane = Mathf.Abs(gx - 22) <= 1 && gy >= 18 && gy <= 52;
                bool isEastLane = Mathf.Abs(gx - 62) <= 1 && gy >= 18 && gy <= 52;

                bool isKagePlaza = Mathf.Abs(gx - cx) <= 11 && gy >= 9 && gy <= 23;
                bool isMarketPlaza = Mathf.Abs(gx - cx) <= 10 && gy >= 44 && gy <= 55;
                bool isTrainingYard = gx >= 54 && gx <= 74 && gy >= 33 && gy <= 47;
                bool isWestCourtyard = (gx >= 11 && gx <= 29 && gy >= 37 && gy <= 48) ||
                                       (gx >= 5 && gx <= 12 && gy >= 46 && gy <= 52);

                Sprite tile;
                if (isWater)
                {
                    tile = waterSprite;
                }
                else if ((isMainRoad || isCrossRoadMid || isCrossRoadUpper || isWestLane || isEastLane ||
                          isKagePlaza || isMarketPlaza || isTrainingYard || isWestCourtyard) && pathSprite != null)
                {
                    tile = pathSprite;
                }
                else
                {
                    tile = groundSprites[rng.Next(groundSprites.Length)];
                }

                CreateSprite($"NT_{gx}_{gy}", terrain, tile, pos, 1f, order);
            }
        }

        // 2. Fortified Village Entry Gate at West road (ninja_gate natively faces SE/NW across crossroad back to Japan E!)
        if (gateSprite != null)
        {
            Vector2 gPos = GridToLocal(entryGateGrid.x, entryGateGrid.y);
            GameObject gateGo = CreateSprite("Ninja_Entry_Gate", props, gateSprite, gPos, 1.18f, -Mathf.RoundToInt(gPos.y * sortScale));
            if (gateGo != null && gateGo.TryGetComponent(out SpriteRenderer gateSr))
                gateSr.flipX = false;
            GateArchSplit25D.Apply(gateGo, sortScale);
        }

        // 3. Towering Kage / Hokage Shinobi Mansion & Dojo Citadel
        if (dojoSprite != null)
        {
            CreateDepthSorted("Ninja_Kage_Dojo", props, dojoSprite, GridToLocal(dojoGrid.x, dojoGrid.y), 1.24f);
        }

        // 4. Four Arched Cedar Gorge Bridges spanning twin rivers (ground layer so players walk ON top!)
        if (bridgeSprite != null)
        {
            CreateSprite("Ninja_Bridge_South", props, bridgeSprite, GridToLocal(cx, 60.5f), 1.26f, GateArchSplit25D.BridgeGroundOrder);
            CreateSprite("Ninja_Bridge_North_W", props, bridgeSprite, GridToLocal(22f, 26.5f), 1.22f, GateArchSplit25D.BridgeGroundOrder);
            CreateSprite("Ninja_Bridge_North_C", props, bridgeSprite, GridToLocal(cx, 26.5f), 1.26f, GateArchSplit25D.BridgeGroundOrder);
            CreateSprite("Ninja_Bridge_North_E", props, bridgeSprite, GridToLocal(62f, 26.5f), 1.22f, GateArchSplit25D.BridgeGroundOrder);
        }

        // 5. Lookout Watchtowers guarding the gate, training grounds & Kage plaza
        if (watchtowerSprite != null)
        {
            Vector2[] towers =
            {
                new Vector2(36.0f, 67.5f), new Vector2(48.0f, 67.5f),
                new Vector2(30.5f, 16.5f), new Vector2(53.5f, 16.5f),
                new Vector2(73.5f, 32.5f), new Vector2(10.5f, 34.0f)
            };
            for (int i = 0; i < towers.Length; i++)
            {
                CreateDepthSorted($"Ninja_Tower_{i + 1}", props, watchtowerSprite, GridToLocal(towers[i].x, towers[i].y), 1.05f);
            }
        }

        // 6. West Clan Residential District + Outer Village Shinobi Cottages (14 houses!)
        if (houseSprite != null)
        {
            Vector2[] houses =
            {
                // West Clan Quarter
                new Vector2(14f, 39f), new Vector2(19f, 39f), new Vector2(26f, 39f),
                new Vector2(14f, 45f), new Vector2(19f, 45f), new Vector2(26f, 45f),
                new Vector2(16f, 54f), new Vector2(25f, 54f),
                // North flank quarters near Kage Sanctuary
                new Vector2(22f, 15f), new Vector2(16f, 18f),
                new Vector2(62f, 15f), new Vector2(68f, 18f),
                // South-East Merchant Cottages
                new Vector2(58f, 54f), new Vector2(67f, 54f)
            };
            for (int i = 0; i < houses.Length; i++)
            {
                CreateDepthSorted($"Ninja_House_{i + 1}", props, houseSprite, GridToLocal(houses[i].x, houses[i].y), 0.96f);
            }
        }

        // 7. Central Scroll, Kunai & Ramen Market Bazaar Stalls
        if (stallSprite != null)
        {
            Vector2[] stalls =
            {
                new Vector2(34.5f, 45.5f), new Vector2(49.5f, 45.5f),
                new Vector2(34.5f, 52.5f), new Vector2(49.5f, 52.5f),
                new Vector2(37.5f, 40.5f), new Vector2(46.5f, 40.5f),
                new Vector2(57.5f, 46.5f), new Vector2(69.5f, 46.5f)
            };
            for (int i = 0; i < stalls.Length; i++)
            {
                CreateDepthSorted($"Ninja_Stall_{i + 1}", props, stallSprite, GridToLocal(stalls[i].x, stalls[i].y), 0.86f);
            }
        }

        // 8. East Grand Shinobi Training Grounds (12 wooden Makiwara training dummies!)
        if (dummySprite != null)
        {
            for (int r = 0; r < 3; r++)
            {
                for (int c = 0; c < 4; c++)
                {
                    float dx = 57.5f + c * 4.2f;
                    float dy = 36.2f + r * 3.4f;
                    CreateDepthSorted($"Ninja_Dummy_{r}_{c}", props, dummySprite, GridToLocal(dx, dy), 0.72f);
                }
            }
        }

        // 9. Stone Village Wells
        if (wellSprite != null)
        {
            CreateDepthSorted("Ninja_Well_Market", props, wellSprite, GridToLocal(cx - 6.0f, 49.0f), 0.82f);
            CreateDepthSorted("Ninja_Well_West", props, wellSprite, GridToLocal(20.0f, 42.0f), 0.80f);
            CreateDepthSorted("Ninja_Well_Kage", props, wellSprite, GridToLocal(cx + 8.0f, 19.5f), 0.80f);
        }

        // 10. Glowing Iron/Stone Lanterns lining roads & plazas
        if (lanternSprite != null)
        {
            float[] roadYs = { 72f, 65f, 56f, 51f, 45f, 39f, 32f, 22f, 17f };
            for (int i = 0; i < roadYs.Length; i++)
            {
                CreateDepthSorted($"Ninja_Lantern_L_{i}", props, lanternSprite, GridToLocal(cx - 3.3f, roadYs[i]), 0.62f);
                CreateDepthSorted($"Ninja_Lantern_R_{i}", props, lanternSprite, GridToLocal(cx + 3.3f, roadYs[i]), 0.62f);
            }
        }

        // 11. Vast outer emerald-pine, dark shinobi bamboo & autumn crimson maple (momiji) forests!
        for (int gx = 1; gx < mapWidth - 1; gx++)
        {
            for (int gy = 1; gy < mapHeight - 1; gy++)
            {
                bool outerRing = gx <= 6 || gy <= 5 || gx >= mapWidth - 7 || gy >= mapHeight - 6;
                bool isRiver = (gy >= 58 && gy <= 63) || (gy >= 24 && gy <= 29);
                bool isRoad = (Mathf.Abs(gx - cx) <= 4 && gy >= 10 && gy <= 79) ||
                              (Mathf.Abs(gy - 49) <= 4 && gx >= 4 && gx <= 74) ||
                              (gx >= 4 && gx <= 13 && gy >= 45 && gy <= 53) ||
                              (Mathf.Abs(gy - 35) <= 3 && gx >= 10 && gx <= 74) ||
                              (Mathf.Abs(gx - 22) <= 3 && gy >= 16 && gy <= 54) ||
                              (Mathf.Abs(gx - 62) <= 3 && gy >= 16 && gy <= 54);
                bool inDistrict = (Mathf.Abs(gx - cx) <= 13 && gy >= 7 && gy <= 24) ||
                                  (Mathf.Abs(gx - cx) <= 12 && gy >= 41 && gy <= 57) ||
                                  (gx >= 52 && gx <= 76 && gy >= 31 && gy <= 56) ||
                                  (gx >= 10 && gx <= 31 && gy >= 35 && gy <= 57) ||
                                  (gx >= 13 && gx <= 27 && gy >= 12 && gy <= 22) ||
                                  (gx >= 57 && gx <= 72 && gy >= 12 && gy <= 22);

                if (isRiver || isRoad || inDistrict) continue;

                int roll = rng.Next(100);
                Vector2 pos = GridToLocal(gx + (float)(rng.NextDouble() - 0.5f) * 0.35f, gy + (float)(rng.NextDouble() - 0.5f) * 0.25f);

                if (treeSprites != null && treeSprites.Length > 0 && (outerRing ? roll < 76 : roll < 24))
                {
                    int tIdx;
                    // Maple groves flanking the north Kage sanctuary, bamboo groves along south-west & east!
                    if (gy < 30 && (rng.Next(100) < 42) && treeSprites.Length > 4)
                        tIdx = rng.Next(2) == 0 ? 1 : 4; // Crimson Maple!
                    else if (gx < 26 && gy > 52 && treeSprites.Length > 3 && rng.Next(100) < 60)
                        tIdx = 3; // Dark Shinobi Bamboo!
                    else
                        tIdx = rng.Next(treeSprites.Length);

                    CreateDepthSorted($"NinjaTree_{gx}_{gy}", props, treeSprites[tIdx], pos, 0.80f + (float)rng.NextDouble() * 0.32f);
                }
                else if (decorSprites != null && decorSprites.Length > 0 && roll >= 24 && roll < 62)
                {
                    int dIdx = rng.Next(decorSprites.Length);
                    CreateDepthSorted($"NinjaDecor_{gx}_{gy}", props, decorSprites[dIdx], pos, 0.56f + (float)rng.NextDouble() * 0.28f);
                }
            }
        }

        _boundsBuilt = false;
        EnsureBounds();
    }

    private void EnsureBounds()
    {
        if (_boundsBuilt) return;
        _blockedRects.Clear();
        // Kage Dojo footprint (bottom-pivot isometric foundation)
        _blockedRects.Add(new Rect(dojoGrid.x - 4.35f, dojoGrid.y - 4.35f, 5.75f, 5.75f));
        // South river banks (open across center bridge cx +/- 2.4)
        _blockedRects.Add(new Rect(0f, 59.2f, 39.4f, 3.6f));
        _blockedRects.Add(new Rect(44.6f, 59.2f, 40.0f, 3.6f));
        // North river banks (open across 3 bridges: x=22, x=42, x=62)
        _blockedRects.Add(new Rect(0f, 25.2f, 19.6f, 3.6f));
        _blockedRects.Add(new Rect(24.4f, 25.2f, 15.0f, 3.6f));
        _blockedRects.Add(new Rect(44.6f, 25.2f, 15.0f, 3.6f));
        _blockedRects.Add(new Rect(64.4f, 25.2f, 20.0f, 3.6f));
        // 6 Watchtowers footprint colliders
        Vector2[] towers =
        {
            new Vector2(36.0f, 67.5f), new Vector2(48.0f, 67.5f),
            new Vector2(30.5f, 16.5f), new Vector2(53.5f, 16.5f),
            new Vector2(73.5f, 32.5f), new Vector2(10.5f, 34.0f)
        };
        for (int i = 0; i < towers.Length; i++)
            _blockedRects.Add(new Rect(towers[i].x - 1.80f, towers[i].y - 1.80f, 2.40f, 2.50f));
        // 14 Shinobi Houses footprint colliders
        Vector2[] houses =
        {
            new Vector2(14f, 39f), new Vector2(19f, 39f), new Vector2(26f, 39f),
            new Vector2(14f, 45f), new Vector2(19f, 45f), new Vector2(26f, 45f),
            new Vector2(16f, 54f), new Vector2(25f, 54f),
            new Vector2(22f, 15f), new Vector2(16f, 18f),
            new Vector2(62f, 15f), new Vector2(68f, 18f),
            new Vector2(58f, 54f), new Vector2(67f, 54f)
        };
        for (int i = 0; i < houses.Length; i++)
            _blockedRects.Add(new Rect(houses[i].x - 2.15f, houses[i].y - 2.15f, 2.85f, 3.00f));
        // 8 Market Bazaar Stalls footprint colliders
        Vector2[] stalls =
        {
            new Vector2(34.5f, 45.5f), new Vector2(49.5f, 45.5f),
            new Vector2(34.5f, 52.5f), new Vector2(49.5f, 52.5f),
            new Vector2(37.5f, 40.5f), new Vector2(46.5f, 40.5f),
            new Vector2(57.5f, 46.5f), new Vector2(69.5f, 46.5f)
        };
        for (int i = 0; i < stalls.Length; i++)
            _blockedRects.Add(new Rect(stalls[i].x - 1.50f, stalls[i].y - 1.50f, 2.50f, 1.85f));
        // 3 Village Wells footprint colliders
        _blockedRects.Add(new Rect(mapWidth * 0.5f - 6.9f, 48.1f, 1.8f, 1.8f));
        _blockedRects.Add(new Rect(19.1f, 41.1f, 1.8f, 1.8f));
        _blockedRects.Add(new Rect(mapWidth * 0.5f + 7.1f, 18.6f, 1.8f, 1.8f));
        _boundsBuilt = true;
    }

    public bool IsWalkableLocal(Vector2 localPos)
    {
        EnsureBounds();
        Vector2 g = LocalToGrid(localPos);
        if (g.x < 4.5f || g.x > mapWidth - 4.5f || g.y < 4.5f || g.y > mapHeight - 4.5f)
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
