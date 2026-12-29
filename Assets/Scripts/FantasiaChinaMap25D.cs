using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Grand 80x80 isometric Ancient China Imperial Realm ("Trung Nguyên Cổ Đại") accessed from
/// the east end of the wooden boardwalk in Bãi Biển Thiên Đường (grid 70.0, 46.0).
/// Features:
/// - Imperial white-gold marble avenues & grand Dragon Terrace Plaza
/// - Twin jade-emerald lotus canals spanned by 4 arched crimson-lacquer bridges
/// - Majestic 3-tier golden-roofed Imperial Palace crowning the northern terrace (40, 13.5)
/// - Ornate crimson-and-gold Paifang Entry Gate (south, returning to Tropical Beach)
/// - 12 traditional golden-tiled courtyard houses, crimson silk lanterns, glowing peony bushes
/// - Lush golden autumn ginkgo groves, emerald jade bamboo, and crimson plum blossom trees
/// - Drifting golden ginkgo & crimson blossom petals (ChinaPetalFall25D).
/// </summary>
[DisallowMultipleComponent]
public class FantasiaChinaMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Map Size")]
    [SerializeField, Min(44)] private int mapWidth = 80;
    [SerializeField, Min(44)] private int mapHeight = 80;
    [SerializeField] private int seed = 20260808;

    [Header("Tile Spacing (2:1 Isometric)")]
    [SerializeField] private float tileStepX = 0.94f;
    [SerializeField] private float tileStepY = 0.47f;
    [SerializeField] private float sortScale = 100f;

    [Header("Imperial Terrain & Flora")]
    [SerializeField] private Material spriteMaterial;
    [SerializeField] private Sprite[] groundSprites;
    [SerializeField] private Sprite pathSprite;
    [SerializeField] private Sprite waterSprite;
    [SerializeField] private Sprite[] treeSprites;
    [SerializeField] private Sprite[] decorSprites;

    [Header("Ancient China Architecture")]
    [SerializeField] private Sprite gateSprite;
    [SerializeField] private Sprite palaceSprite;
    [SerializeField] private Sprite houseSprite;
    [SerializeField] private Sprite bridgeSprite;
    [SerializeField] private Sprite lanternSprite;

    [Header("Key Coordinates")]
    [SerializeField] private Vector2 entryGateGrid = new Vector2(7.5f, 42.0f);
    [SerializeField] private Vector2 spawnGrid = new Vector2(11.5f, 42.0f);
    [SerializeField] private Vector2 palaceGrid = new Vector2(40f, 13.5f);

    private const string GeneratedContainerName = "GeneratedChina";
    private const string LayoutVersionMarker = "__SyncGate_v1";
    private static readonly Vector2 SyncedEntryGateGrid = new Vector2(7.5f, 42.0f);
    private static readonly Vector2 SyncedSpawnGrid = new Vector2(11.5f, 42.0f);
    private Transform _cachedExitGate;
    private readonly List<Rect> _blockedRects = new List<Rect>();
    private bool _boundsBuilt;

    public int MapWidth => mapWidth;
    public int MapHeight => mapHeight;
    public Vector2 SpawnLocalPosition => GridToLocal(spawnGrid.x, spawnGrid.y);
    public Vector2 PalaceLocalPosition => GridToLocal(palaceGrid.x, palaceGrid.y);

    public Vector2 ExitGateLocalPosition
    {
        get
        {
            if (_cachedExitGate == null)
                _cachedExitGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/China_Exit_Gate");
            if (_cachedExitGate != null)
                return new Vector2(_cachedExitGate.localPosition.x, _cachedExitGate.localPosition.y);
            return GridToLocal(entryGateGrid.x, entryGateGrid.y);
        }
    }

    private void SyncGateCoordinates()
    {
        // Enforce compass-synced NW return gate (opposite Beach SE exit gate)
        entryGateGrid = SyncedEntryGateGrid;
        spawnGrid = SyncedSpawnGrid;
    }

    private void EnsureGenerated()
    {
        SyncGateCoordinates();
        Transform gen = transform.Find(GeneratedContainerName);
        if (gen == null || gen.Find(LayoutVersionMarker) == null)
        {
            BuildChinaMap();
        }
    }

    private void Awake()
    {
        EnsureGenerated();
        _cachedExitGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/China_Exit_Gate");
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

    public void BuildChinaMap()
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
            Debug.LogWarning("[FantasiaChinaMap25D] Missing china groundSprites.");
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

        // 1. Lay grand 80x80 imperial jade courtyard lawn, carved marble avenues & lotus canals
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int sx = Mathf.Max(0, sum - (mapHeight - 1));
            int ex = Mathf.Min(mapWidth - 1, sum);
            for (int gx = sx; gx <= ex; gx++)
            {
                int gy = sum - gx;
                Vector2 pos = GridToLocal(gx, gy);
                int order = -20000 + sum * 2;

                bool isSouthCanal = gy >= 55 && gy <= 58;
                bool isNorthCanal = gy >= 24 && gy <= 27;
                bool isWater = (isSouthCanal || isNorthCanal) && waterSprite != null;

                bool isImperialWay = Mathf.Abs(gx - cx) <= 3 && gy >= 14 && gy <= 74;
                bool isCrossMid = Mathf.Abs(gy - 42) <= 2 && gx >= 5 && gx <= 70;
                bool isWestLane = Mathf.Abs(gx - 20) <= 1 && gy >= 16 && gy <= 52;
                bool isEastLane = Mathf.Abs(gx - 60) <= 1 && gy >= 16 && gy <= 52;

                bool isPalacePlaza = Mathf.Abs(gx - cx) <= 12 && gy >= 7 && gy <= 22;
                bool isCenterCourt = Mathf.Abs(gx - cx) <= 10 && gy >= 35 && gy <= 49;
                bool isWestGarden = gx >= 10 && gx <= 26 && gy >= 33 && gy <= 50;
                bool isEastGarden = gx >= 54 && gx <= 70 && gy >= 33 && gy <= 50;
                bool isGateSquare = (Mathf.Abs(gx - cx) <= 7 && gy >= 63 && gy <= 74) ||
                                    (gx >= 5 && gx <= 12 && gy >= 38 && gy <= 46);

                Sprite tile;
                if (isWater)
                    tile = waterSprite;
                else if ((isImperialWay || isCrossMid || isWestLane || isEastLane ||
                          isPalacePlaza || isCenterCourt || isWestGarden || isEastGarden || isGateSquare) && pathSprite != null)
                    tile = pathSprite;
                else
                    tile = groundSprites[rng.Next(groundSprites.Length)];

                CreateSprite($"CT_{gx}_{gy}", terrain, tile, pos, 1f, order);
            }
        }

        // 2. Grand Imperial Paifang Entry Gate on NW road (flipped to face NW/SE across crossroad back to Beach)
        if (gateSprite != null)
        {
            Vector2 gPos = GridToLocal(entryGateGrid.x, entryGateGrid.y);
            GameObject gateGo = CreateSprite("China_Exit_Gate", props, gateSprite, gPos, 1.18f, -Mathf.RoundToInt(gPos.y * sortScale));
            if (gateGo != null && gateGo.TryGetComponent(out SpriteRenderer gateSr))
                gateSr.flipX = true;
            GateArchSplit25D.Apply(gateGo, sortScale);
        }

        // 3. Towering Golden-Roofed Imperial Palace crowning the northern terrace
        if (palaceSprite != null)
        {
            CreateDepthSorted("China_Imperial_Palace", props, palaceSprite, GridToLocal(palaceGrid.x, palaceGrid.y), 1.24f);
        }

        // 4. Four Arched Crimson-and-Gold Imperial Bridges (ground layer so players walk ON top!)
        if (bridgeSprite != null)
        {
            CreateSprite("China_Bridge_S", props, bridgeSprite, GridToLocal(cx, 56.5f), 1.26f, GateArchSplit25D.BridgeGroundOrder);
            CreateSprite("China_Bridge_NW", props, bridgeSprite, GridToLocal(20f, 25.5f), 1.20f, GateArchSplit25D.BridgeGroundOrder);
            CreateSprite("China_Bridge_NC", props, bridgeSprite, GridToLocal(cx, 25.5f), 1.26f, GateArchSplit25D.BridgeGroundOrder);
            CreateSprite("China_Bridge_NE", props, bridgeSprite, GridToLocal(60f, 25.5f), 1.20f, GateArchSplit25D.BridgeGroundOrder);
        }

        // 5. 12 Traditional Golden-Tiled Siheyuan Courtyard Houses
        if (houseSprite != null)
        {
            Vector2[] houses =
            {
                new Vector2(14f, 36f), new Vector2(23f, 36f),
                new Vector2(14f, 47f), new Vector2(23f, 47f),
                new Vector2(57f, 36f), new Vector2(66f, 36f),
                new Vector2(57f, 47f), new Vector2(66f, 47f),
                new Vector2(18f, 15f), new Vector2(62f, 15f),
                new Vector2(28f, 64f), new Vector2(52f, 64f),
            };
            for (int i = 0; i < houses.Length; i++)
            {
                CreateDepthSorted($"China_House_{i + 1}", props, houseSprite, GridToLocal(houses[i].x, houses[i].y), 0.96f);
            }
        }

        // 6. Glowing Crimson Silk Lanterns lining the imperial avenues & bridges
        if (lanternSprite != null)
        {
            float[] lanYs = { 68.5f, 62.5f, 56.5f, 50.5f, 44.5f, 37.5f, 31.0f, 25.5f, 19.5f };
            for (int i = 0; i < lanYs.Length; i++)
            {
                CreateDepthSorted($"China_Lantern_L_{i}", props, lanternSprite, GridToLocal(cx - 4.0f, lanYs[i]), 0.68f);
                CreateDepthSorted($"China_Lantern_R_{i}", props, lanternSprite, GridToLocal(cx + 4.0f, lanYs[i]), 0.68f);
            }
        }

        // 7. Golden Autumn Ginkgo, Emerald Bamboo, Jade Trees, Crimson Plum Blossoms & Peony Bushes!
        for (int gx = 1; gx < mapWidth - 1; gx++)
        {
            for (int gy = 1; gy < mapHeight - 1; gy++)
            {
                bool outerRing = gx <= 6 || gy <= 5 || gx >= mapWidth - 7 || gy >= mapHeight - 6;
                bool isCanal = (gy >= 54 && gy <= 59) || (gy >= 23 && gy <= 28);
                bool inDistrict = (Mathf.Abs(gx - cx) <= 13 && gy >= 6 && gy <= 23) ||
                                  (Mathf.Abs(gx - cx) <= 11 && gy >= 33 && gy <= 51) ||
                                  (gx >= 9 && gx <= 27 && gy >= 32 && gy <= 51) ||
                                  (gx >= 53 && gx <= 71 && gy >= 32 && gy <= 51) ||
                                  (Mathf.Abs(gx - cx) <= 8 && gy >= 61 && gy <= 75) ||
                                  (Mathf.Abs(gx - cx) <= 5 && gy >= 12 && gy <= 75) ||
                                  (Mathf.Abs(gy - 42) <= 3 && gx >= 4 && gx <= 72) ||
                                  (gx >= 4 && gx <= 13 && gy >= 37 && gy <= 47) ||
                                  Vector2.Distance(new Vector2(gx, gy), new Vector2(18f, 15f)) <= 4.0f ||
                                  Vector2.Distance(new Vector2(gx, gy), new Vector2(62f, 15f)) <= 4.0f ||
                                  Vector2.Distance(new Vector2(gx, gy), new Vector2(28f, 64f)) <= 4.0f ||
                                  Vector2.Distance(new Vector2(gx, gy), new Vector2(52f, 64f)) <= 4.0f;
                if (isCanal || inDistrict) continue;

                int roll = rng.Next(100);
                Vector2 pos = GridToLocal(gx + (float)(rng.NextDouble() - 0.5f) * 0.35f, gy + (float)(rng.NextDouble() - 0.5f) * 0.25f);
                if (treeSprites != null && treeSprites.Length > 0 && (outerRing ? roll < 76 : roll < 28))
                {
                    int tIdx;
                    if (gy < 22 && rng.Next(100) < 50)
                        tIdx = 0; // Golden ginkgo flanking the imperial palace!
                    else if ((gx < 18 || gx > 62) && treeSprites.Length > 1 && rng.Next(100) < 48)
                        tIdx = 1; // Lush emerald bamboo forests along outer borders
                    else
                        tIdx = rng.Next(treeSprites.Length);
                    CreateDepthSorted($"ChinaTree_{gx}_{gy}", props, treeSprites[tIdx], pos, 0.80f + (float)rng.NextDouble() * 0.30f);
                }
                else if (decorSprites != null && decorSprites.Length > 0 && roll >= 28 && roll < 64)
                {
                    CreateDepthSorted($"ChinaDecor_{gx}_{gy}", props, decorSprites[rng.Next(decorSprites.Length)], pos, 0.60f + (float)rng.NextDouble() * 0.26f);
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
        // Imperial Palace terrace (bottom-pivot isometric foundation)
        _blockedRects.Add(new Rect(palaceGrid.x - 5.2f, palaceGrid.y - 5.1f, 6.5f, 6.5f));
        // South lotus canal banks (open across center bridge cx +/- 3.2)
        _blockedRects.Add(new Rect(0f, 55.2f, 36.8f, 3.0f));
        _blockedRects.Add(new Rect(43.2f, 55.2f, 37.0f, 3.0f));
        // North lotus canal banks (open across 3 bridges: x=20, x=40, x=60)
        _blockedRects.Add(new Rect(0f, 24.2f, 17.6f, 3.0f));
        _blockedRects.Add(new Rect(22.4f, 24.2f, 14.4f, 3.0f));
        _blockedRects.Add(new Rect(43.2f, 24.2f, 14.4f, 3.0f));
        _blockedRects.Add(new Rect(62.4f, 24.2f, 18.0f, 3.0f));
        // 12 Traditional Siheyuan Courtyard Houses footprint colliders
        Vector2[] houses =
        {
            new Vector2(14f, 36f), new Vector2(23f, 36f),
            new Vector2(14f, 47f), new Vector2(23f, 47f),
            new Vector2(57f, 36f), new Vector2(66f, 36f),
            new Vector2(57f, 47f), new Vector2(66f, 47f),
            new Vector2(18f, 15f), new Vector2(62f, 15f),
            new Vector2(28f, 64f), new Vector2(52f, 64f),
        };
        for (int i = 0; i < houses.Length; i++)
            _blockedRects.Add(new Rect(houses[i].x - 2.45f, houses[i].y - 2.45f, 3.25f, 3.15f));
        _boundsBuilt = true;
    }

    public bool IsWalkableLocal(Vector2 localPos)
    {
        EnsureBounds();
        Vector2 g = LocalToGrid(localPos);
        if (g.x < 4.0f || g.x > mapWidth - 4.0f || g.y < 4.0f || g.y > mapHeight - 4.0f)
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
