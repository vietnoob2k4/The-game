using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Serene 52x52 isometric Miko Shrine Sanctuary ("Ngôi Đền Miko") accessed from the
/// north-west sakura edge of FantasiaJapanRoot (grid 4.5, 20.5).
/// Features:
/// - Sacred vermilion-and-white Miko Entrance Gate (south-west) returning to Sakura Japan
/// - Twin cerulean lotus purification ponds crossed by a vermilion Taikobashi drum bridge
/// - Ceremonial stone Torii path lined with glowing Toro lanterns and sakura cherry trees
/// - Elevated Sacred Miko Main Shrine Hall (Honden / Haiden) crowning the northern terrace
/// - Side Kagura rest pavilions, Tsukubai stone water basins, sakura bamboo & blossom carpets.
/// </summary>
[DisallowMultipleComponent]
public class FantasiaMikoShrineMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Map Size")]
    [SerializeField, Min(32)] private int mapWidth = 52;
    [SerializeField, Min(32)] private int mapHeight = 52;
    [SerializeField] private int seed = 20260777;

    [Header("Tile Spacing (2:1 Isometric)")]
    [SerializeField] private float tileStepX = 0.94f;
    [SerializeField] private float tileStepY = 0.47f;
    [SerializeField] private float sortScale = 100f;

    [Header("Sakura Terrain & Flora")]
    [SerializeField] private Material spriteMaterial;
    [SerializeField] private Sprite[] groundSprites;
    [SerializeField] private Sprite pathSprite;
    [SerializeField] private Sprite waterSprite;
    [SerializeField] private Sprite[] treeSprites;
    [SerializeField] private Sprite[] decorSprites;

    [Header("Sacred Miko Architecture")]
    [SerializeField] private Sprite mikoGateSprite;
    [SerializeField] private Sprite chinaGateSprite;
    [SerializeField] private Sprite mikoHallSprite;
    [SerializeField] private Sprite toriiSprite;
    [SerializeField] private Sprite bridgeSprite;
    [SerializeField] private Sprite pavilionSprite;
    [SerializeField] private Sprite basinSprite;
    [SerializeField] private Sprite lanternSprite;

    [Header("Key Coordinates")]
    [SerializeField] private Vector2 entryGateGrid = new Vector2(45.5f, 35.5f);
    [SerializeField] private Vector2 spawnGrid = new Vector2(41.5f, 35.5f);
    [SerializeField] private Vector2 mainHallGrid = new Vector2(26f, 12.0f);

    private const string GeneratedContainerName = "GeneratedMikoShrine";
    private const string LayoutVersionMarker = "__SyncGate_v2";
    private static readonly Vector2 SyncedEntryGateGrid = new Vector2(45.5f, 35.5f);
    private static readonly Vector2 SyncedSpawnGrid = new Vector2(41.5f, 35.5f);
    private static readonly Vector2 SyncedChinaGateGrid = new Vector2(26.0f, 46.5f);
    private static readonly Vector2 SyncedChinaSpawnGrid = new Vector2(26.0f, 41.5f);
    private Transform _cachedExitGate;
    private Transform _cachedChinaGate;
    private readonly List<Rect> _blockedRects = new List<Rect>();
    private bool _boundsBuilt;

    public Sprite MikoGateSprite => mikoGateSprite;
    public Sprite LanternSprite => lanternSprite;
    public Vector2 SpawnLocalPosition => GridToLocal(spawnGrid.x, spawnGrid.y);
    public Vector2 MainHallLocalPosition => GridToLocal(mainHallGrid.x, mainHallGrid.y);
    public Vector2 MainHallDoorLocalPosition => GridToLocal(mainHallGrid.x, mainHallGrid.y + 2.9f);
    public Vector2 MainHallExitSpawnLocalPosition => GridToLocal(mainHallGrid.x, mainHallGrid.y + 5.6f);

    public Vector2 ChinaGateLocalPosition
    {
        get
        {
            if (_cachedChinaGate == null)
                _cachedChinaGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/Miko_To_China_Gate");
            if (_cachedChinaGate != null)
                return new Vector2(_cachedChinaGate.localPosition.x, _cachedChinaGate.localPosition.y);
            return GridToLocal(SyncedChinaGateGrid.x, SyncedChinaGateGrid.y);
        }
    }

    public Vector2 ChinaExitSpawnLocalPosition => GridToLocal(SyncedChinaSpawnGrid.x, SyncedChinaSpawnGrid.y);

    public Vector2 ExitGateLocalPosition
    {
        get
        {
            if (_cachedExitGate == null)
                _cachedExitGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/Miko_Exit_Gate");
            if (_cachedExitGate != null)
                return new Vector2(_cachedExitGate.localPosition.x, _cachedExitGate.localPosition.y);
            return GridToLocal(entryGateGrid.x, entryGateGrid.y);
        }
    }

    private void SyncGateCoordinates()
    {
        // Enforce compass-synced SE return gate (opposite Sakura Japan NW exit gate)
        entryGateGrid = SyncedEntryGateGrid;
        spawnGrid = SyncedSpawnGrid;
    }

    private void EnsureGenerated()
    {
        SyncGateCoordinates();
        Transform gen = transform.Find(GeneratedContainerName);
        if (gen == null || gen.Find(LayoutVersionMarker) == null)
        {
            BuildShrine();
        }
    }

    private void Awake()
    {
        EnsureGenerated();
        _cachedExitGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/Miko_Exit_Gate");
        _cachedChinaGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/Miko_To_China_Gate");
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

    public void BuildShrine()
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
            Debug.LogWarning("[FantasiaMikoShrineMap25D] Missing sakura groundSprites.");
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

        // 1. Lay sunlit sakura-petal courtyard & sacred purification moat
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int sx = Mathf.Max(0, sum - (mapHeight - 1));
            int ex = Mathf.Min(mapWidth - 1, sum);
            for (int gx = sx; gx <= ex; gx++)
            {
                int gy = sum - gx;
                Vector2 pos = GridToLocal(gx, gy);
                int order = -20000 + sum * 2;

                bool isMoat = gy >= 28 && gy <= 31;
                bool isLotusW = Vector2.Distance(new Vector2(gx, gy), new Vector2(12f, 17f)) <= 3.6f;
                bool isLotusE = Vector2.Distance(new Vector2(gx, gy), new Vector2(40f, 17f)) <= 3.6f;
                bool isWater = (isMoat || isLotusW || isLotusE) && waterSprite != null;

                bool isGrandWalk = Mathf.Abs(gx - cx) <= 2 && gy >= 13 && gy <= 48;
                bool isInnerSanctum = Mathf.Abs(gx - cx) <= 8 && gy >= 9 && gy <= 21;
                bool isOuterCourt = Mathf.Abs(gx - cx) <= 7 && gy >= 34 && gy <= 42;
                bool isSwGateApron = Mathf.Abs(gx - cx) <= 4 && gy >= 43 && gy <= 49;
                bool isCrossWalk = Mathf.Abs(gy - 23) <= 1 && gx >= 11 && gx <= 41;
                bool isSeGateRoad = gy >= 34 && gy <= 37 && gx >= 32 && gx <= 47;

                Sprite tile;
                if (isWater)
                    tile = waterSprite;
                else if ((isGrandWalk || isInnerSanctum || isOuterCourt || isSwGateApron || isCrossWalk || isSeGateRoad) && pathSprite != null)
                    tile = pathSprite;
                else
                    tile = groundSprites[rng.Next(groundSprites.Length)];

                CreateSprite($"MT_{gx}_{gy}", terrain, tile, pos, 1f, order);
            }
        }

        // 2. Sacred Miko Exit Gate at SE spur road (flipped to face SE/NW across stone spur back to Sakura Japan)
        if (mikoGateSprite != null)
        {
            Vector2 gPos = GridToLocal(entryGateGrid.x, entryGateGrid.y);
            GameObject gateGo = CreateSprite("Miko_Exit_Gate", props, mikoGateSprite, gPos, 1.12f, -Mathf.RoundToInt(gPos.y * sortScale));
            if (gateGo != null && gateGo.TryGetComponent(out SpriteRenderer gateSr))
                gateSr.flipX = true;
            GateArchSplit25D.Apply(gateGo, sortScale);
        }

        // 2b. Imperial Paifang Gate at SW foot of the Grand Torii Walk (native SW/NE orientation leading to Trung Nguyên Cổ Đại)
        FantasiaChinaMap25D chinaRef = Object.FindAnyObjectByType<FantasiaChinaMap25D>(FindObjectsInactive.Include);
        Sprite resolvedChinaGate = chinaGateSprite != null
            ? chinaGateSprite
            : (chinaRef != null && chinaRef.GateSprite != null ? chinaRef.GateSprite : mikoGateSprite);
        if (resolvedChinaGate != null)
        {
            Vector2 cgPos = GridToLocal(SyncedChinaGateGrid.x, SyncedChinaGateGrid.y);
            GameObject chinaGateGo = CreateSprite("Miko_To_China_Gate", props, resolvedChinaGate, cgPos, 1.14f, -Mathf.RoundToInt(cgPos.y * sortScale));
            GateArchSplit25D.Apply(chinaGateGo, sortScale);
            _cachedChinaGate = chinaGateGo != null ? chinaGateGo.transform : null;

            Sprite resolvedChinaLantern = chinaRef != null && chinaRef.LanternSprite != null ? chinaRef.LanternSprite : lanternSprite;
            if (resolvedChinaLantern != null)
            {
                CreateDepthSorted("Miko_China_Gate_Lantern_L", props, resolvedChinaLantern, GridToLocal(SyncedChinaGateGrid.x - 3.3f, SyncedChinaGateGrid.y - 1.7f), 0.66f);
                CreateDepthSorted("Miko_China_Gate_Lantern_R", props, resolvedChinaLantern, GridToLocal(SyncedChinaGateGrid.x + 3.3f, SyncedChinaGateGrid.y - 1.7f), 0.66f);
            }
        }

        // 3. Majestic Sacred Miko Main Shrine Hall (Honden / Haiden)
        if (mikoHallSprite != null)
        {
            CreateDepthSorted("Miko_Main_Shrine_Hall", props, mikoHallSprite, GridToLocal(mainHallGrid.x, mainHallGrid.y), 1.16f);
        }

        // 4. Vermilion Drum Bridge crossing purification moat (ground layer so players walk ON top!)
        if (bridgeSprite != null)
        {
            CreateSprite("Miko_Purification_Bridge", props, bridgeSprite, GridToLocal(cx, 29.5f), 1.24f, GateArchSplit25D.BridgeGroundOrder);
        }

        // 5. Ceremonial Torii Gates framing the approach to the Inner Sanctum
        if (toriiSprite != null)
        {
            GateArchSplit25D.Apply(CreateSprite("Miko_Torii_1", props, toriiSprite, GridToLocal(cx, 36.2f), 1.00f, 0), sortScale);
            GateArchSplit25D.Apply(CreateSprite("Miko_Torii_2", props, toriiSprite, GridToLocal(cx, 24.5f), 0.98f, 0), sortScale);
            GateArchSplit25D.Apply(CreateSprite("Miko_Torii_3", props, toriiSprite, GridToLocal(cx, 19.6f), 0.95f, 0), sortScale);
        }

        // 6. Side Kagura & Prayer Pavilions
        if (pavilionSprite != null)
        {
            CreateDepthSorted("Miko_Pavilion_W", props, pavilionSprite, GridToLocal(14.5f, 23.0f), 0.94f);
            CreateDepthSorted("Miko_Pavilion_E", props, pavilionSprite, GridToLocal(37.5f, 23.0f), 0.94f);
            CreateDepthSorted("Miko_TeaHouse_SW", props, pavilionSprite, GridToLocal(15.5f, 38.0f), 0.90f);
            CreateDepthSorted("Miko_TeaHouse_SE", props, pavilionSprite, GridToLocal(36.5f, 40.5f), 0.90f);
        }

        // 7. Tsukubai Purification Stone Water Basins flanking the stairs
        if (basinSprite != null)
        {
            CreateDepthSorted("Miko_Basin_W", props, basinSprite, GridToLocal(cx - 4.8f, 17.5f), 0.80f);
            CreateDepthSorted("Miko_Basin_E", props, basinSprite, GridToLocal(cx + 4.8f, 17.5f), 0.80f);
        }

        // 8. Glowing Stone Toro Lanterns
        if (lanternSprite != null)
        {
            float[] lanYs = { 42.2f, 38.8f, 34.0f, 32.0f, 26.8f, 22.0f, 17.2f, 14.5f };
            for (int i = 0; i < lanYs.Length; i++)
            {
                CreateDepthSorted($"Miko_Lantern_L_{i}", props, lanternSprite, GridToLocal(cx - 3.3f, lanYs[i]), 0.64f);
                CreateDepthSorted($"Miko_Lantern_R_{i}", props, lanternSprite, GridToLocal(cx + 3.3f, lanYs[i]), 0.64f);
            }
        }

        // 9. Sacred Pink Sakura Groves & Blossom Carpet
        for (int gx = 1; gx < mapWidth - 1; gx++)
        {
            for (int gy = 1; gy < mapHeight - 1; gy++)
            {
                bool outerRing = gx <= 4 || gy <= 4 || gx >= mapWidth - 5 || gy >= mapHeight - 5;
                bool isMoatZone = gy >= 27 && gy <= 32;
                bool isPools = Vector2.Distance(new Vector2(gx, gy), new Vector2(12f, 17f)) <= 4.6f ||
                               Vector2.Distance(new Vector2(gx, gy), new Vector2(40f, 17f)) <= 4.6f;
                bool onWalk = Mathf.Abs(gx - cx) <= 4.5f && gy >= 10 && gy <= 50;
                bool onCross = Mathf.Abs(gy - 23) <= 2.5f && gx >= 10 && gx <= 42;
                bool nearHall = Mathf.Abs(gx - cx) <= 9.0f && gy >= 7 && gy <= 22;
                bool nearCourt = (Mathf.Abs(gx - cx) <= 8.0f && gy >= 33 && gy <= 43) ||
                                 (gx >= 32 && gx <= 48 && gy >= 32 && gy <= 39) ||
                                 Vector2.Distance(new Vector2(gx, gy), SyncedChinaGateGrid) <= 5.5f;
                bool nearPav = Vector2.Distance(new Vector2(gx, gy), new Vector2(14.5f, 23f)) <= 4.0f ||
                               Vector2.Distance(new Vector2(gx, gy), new Vector2(37.5f, 23f)) <= 4.0f ||
                               Vector2.Distance(new Vector2(gx, gy), new Vector2(15.5f, 38f)) <= 4.0f ||
                               Vector2.Distance(new Vector2(gx, gy), new Vector2(36.5f, 40.5f)) <= 4.0f;

                if (isMoatZone || isPools || onWalk || onCross || nearHall || nearCourt || nearPav) continue;

                int roll = rng.Next(100);
                Vector2 pos = GridToLocal(gx + (float)(rng.NextDouble() - 0.5f) * 0.35f, gy + (float)(rng.NextDouble() - 0.5f) * 0.25f);
                if (treeSprites != null && treeSprites.Length > 0 && (outerRing ? roll < 80 : roll < 26))
                {
                    int tIdx = (gy < 20 && treeSprites.Length > 3 && rng.Next(100) < 45) ? 3 : rng.Next(treeSprites.Length);
                    CreateDepthSorted($"MikoSakura_{gx}_{gy}", props, treeSprites[tIdx], pos, 0.80f + (float)rng.NextDouble() * 0.30f);
                }
                else if (decorSprites != null && decorSprites.Length > 0 && roll >= 26 && roll < 66)
                {
                    CreateDepthSorted($"MikoDecor_{gx}_{gy}", props, decorSprites[rng.Next(decorSprites.Length)], pos, 0.58f + (float)rng.NextDouble() * 0.26f);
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
        // Main Shrine Hall footprint
        _blockedRects.Add(new Rect(mainHallGrid.x - 4.8f, mainHallGrid.y - 3.6f, 9.6f, 5.8f));
        // Purification moat banks (open across center bridge cx +/- 2.6)
        _blockedRects.Add(new Rect(0f, 28.2f, 23.4f, 3.4f));
        _blockedRects.Add(new Rect(28.6f, 28.2f, 23.4f, 3.4f));
        // 4 Side Pavilions & Tea Houses footprint colliders
        Vector2[] pavilions =
        {
            new Vector2(14.5f, 23.0f), new Vector2(37.5f, 23.0f),
            new Vector2(15.5f, 38.0f), new Vector2(36.5f, 40.5f),
        };
        for (int i = 0; i < pavilions.Length; i++)
            _blockedRects.Add(new Rect(pavilions[i].x - 2.40f, pavilions[i].y - 2.40f, 3.00f, 3.15f));
        _boundsBuilt = true;
    }

    public bool IsWalkableLocal(Vector2 localPos)
    {
        EnsureBounds();
        Vector2 g = LocalToGrid(localPos);
        if (g.x < 3.5f || g.x > mapWidth - 3.5f || g.y < 3.5f || g.y > mapHeight - 3.5f)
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
