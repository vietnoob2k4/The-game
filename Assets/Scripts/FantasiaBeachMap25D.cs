using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sun-drenched 76x76 isometric Tropical Paradise Beach ("Bãi Biển Thiên Đường") accessed from
/// the north-east edge of Thành phố Băng Giá (grid 62.5, 10.5).
/// Features:
/// - Lush inland emerald palm terrace with 6 turquoise-roofed beach villas, hibiscus bushes & palms
/// - Broad curving golden-ivory sand beach dotted with 14 striped beach umbrellas & towels
/// - Wooden boardwalk promenade & twin ocean piers stretching out over crystal-turquoise shallow surf
/// - Sparkling deep sapphire ocean waters along the north-east horizon
/// - Arched driftwood lagoon bridge, coastal lanterns, and sunlit coral-ivory entry gate (south-west).
/// </summary>
[DisallowMultipleComponent]
public class FantasiaBeachMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Map Size")]
    [SerializeField, Min(40)] private int mapWidth = 76;
    [SerializeField, Min(40)] private int mapHeight = 76;
    [SerializeField] private int seed = 20260621;

    [Header("Tile Spacing (2:1 Isometric)")]
    [SerializeField] private float tileStepX = 0.94f;
    [SerializeField] private float tileStepY = 0.47f;
    [SerializeField] private float sortScale = 100f;

    [Header("Beach Terrain & Tropical Flora")]
    [SerializeField] private Material spriteMaterial;
    [SerializeField] private Sprite[] sandSprites;
    [SerializeField] private Sprite grassSprite;
    [SerializeField] private Sprite boardwalkSprite;
    [SerializeField] private Sprite shallowWaterSprite;
    [SerializeField] private Sprite oceanWaterSprite;
    [SerializeField] private Sprite palmSprite;
    [SerializeField] private Sprite bananaSprite;
    [SerializeField] private Sprite canopyTreeSprite;
    [SerializeField] private Sprite[] bushSprites;

    [Header("Coastal Architecture & Props")]
    [SerializeField] private Sprite gateSprite;
    [SerializeField] private Sprite houseSprite;
    [SerializeField] private Sprite bridgeSprite;
    [SerializeField] private Sprite lanternSprite;
    [SerializeField] private Sprite[] umbrellaSprites;

    [Header("Key Coordinates")]
    [SerializeField] private Vector2 entryGateGrid = new Vector2(10.0f, 62.0f);
    [SerializeField] private Vector2 spawnGrid = new Vector2(10.0f, 58.0f);

    private const string GeneratedContainerName = "GeneratedBeach";
    private const string LayoutVersionMarker = "__SyncGate_v1";
    private static readonly Vector2 SyncedEntryGateGrid = new Vector2(10.0f, 62.0f);
    private static readonly Vector2 SyncedSpawnGrid = new Vector2(10.0f, 58.0f);
    private Transform _cachedExitGate;
    private Transform _cachedChinaGate;
    private readonly List<Rect> _blockedRects = new List<Rect>();
    private bool _boundsBuilt;

    public int MapWidth => mapWidth;
    public int MapHeight => mapHeight;
    public Vector2 SpawnLocalPosition => GridToLocal(spawnGrid.x, spawnGrid.y);

    public Vector2 ChinaGateLocalPosition
    {
        get
        {
            if (_cachedChinaGate == null)
                _cachedChinaGate = transform.Find("PreservedLandmarks/Beach_To_China_Gate")
                    ?? transform.Find(GeneratedContainerName + "/StructuresAndFlora/Beach_To_China_Gate");
            if (_cachedChinaGate != null)
                return new Vector2(_cachedChinaGate.localPosition.x, _cachedChinaGate.localPosition.y);
            return GridToLocal(70.0f, 46.0f);
        }
    }

    public Vector2 ChinaExitSpawnLocalPosition => ChinaGateLocalPosition + new Vector2(-1.25f, 0.78f);

    public Vector2 ExitGateLocalPosition
    {
        get
        {
            if (_cachedExitGate == null)
                _cachedExitGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/Beach_Exit_Gate");
            if (_cachedExitGate != null)
                return new Vector2(_cachedExitGate.localPosition.x, _cachedExitGate.localPosition.y);
            return GridToLocal(entryGateGrid.x, entryGateGrid.y);
        }
    }

    private void SyncGateCoordinates()
    {
        // Enforce compass-synced West corner return gate (opposite IceCity East exit gate)
        entryGateGrid = SyncedEntryGateGrid;
        spawnGrid = SyncedSpawnGrid;
    }

    private void EnsureGenerated()
    {
        SyncGateCoordinates();
        Transform gen = transform.Find(GeneratedContainerName);
        if (gen == null || gen.Find(LayoutVersionMarker) == null)
        {
            BuildBeach();
        }
    }

    private void Awake()
    {
        EnsureGenerated();
        _cachedExitGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/Beach_Exit_Gate");
        _cachedChinaGate = transform.Find("PreservedLandmarks/Beach_To_China_Gate")
            ?? transform.Find(GeneratedContainerName + "/StructuresAndFlora/Beach_To_China_Gate");
        if (_cachedChinaGate != null) GateArchSplit25D.Apply(_cachedChinaGate.gameObject, sortScale);
        EnsureBounds();
        EnsureSailboat();
    }

    public static float GetShoreCurveGridY(float gx)
    {
        return 25.0f + 4.5f * Mathf.Sin((gx - 12f) * 0.11f) + 2.0f * Mathf.Cos(gx * 0.22f);
    }

    private bool IsOnPierDeck(Vector2 g)
    {
        return (Mathf.Abs(g.x - mapWidth * 0.5f) <= 2.4f && g.y >= 13.7f && g.y <= 46.5f) ||
               (Mathf.Abs(g.x - 20f) <= 1.4f && g.y >= 17.7f && g.y <= 46.5f) ||
               (Mathf.Abs(g.x - 56f) <= 1.4f && g.y >= 17.7f && g.y <= 46.5f);
    }

    private void EnsureSailboat()
    {
        if (transform.Find("Beach_Sailboat") != null) return;
        GameObject boatGo = new GameObject("Beach_Sailboat");
        boatGo.transform.SetParent(transform, false);
        // Moored right beside the east tip of the main center pier (deep turquoise water, clear sightline)
        Vector2 dockPos = GridToLocal(42.2f, 15.0f);
        boatGo.transform.localPosition = new Vector3(dockPos.x, dockPos.y, 0f);
        SailboatRide25D ride = boatGo.AddComponent<SailboatRide25D>();
        ride.Initialize(this, spriteMaterial, PlayerSpriteAnimator25D.FacingDirection.SW);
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

    public void BuildBeach()
    {
        SyncGateCoordinates();
        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        if (sandSprites == null || sandSprites.Length == 0)
        {
            Debug.LogWarning("[FantasiaBeachMap25D] Missing sandSprites.");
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

        // 1. Lay sunlit 76x76 tropical coastline: inland grass -> wooden boardwalk -> golden sand -> turquoise surf -> sapphire sea
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int sx = Mathf.Max(0, sum - (mapHeight - 1));
            int ex = Mathf.Min(mapWidth - 1, sum);
            for (int gx = sx; gx <= ex; gx++)
            {
                int gy = sum - gx;
                Vector2 pos = GridToLocal(gx, gy);
                int order = -20000 + sum * 2;

                // Gentle curving shoreline across the north/north-east half!
                float shoreCurve = 25.0f + 4.5f * Mathf.Sin((gx - 12f) * 0.11f) + 2.0f * Mathf.Cos(gx * 0.22f);
                float grassEdge = 50.0f + 3.0f * Mathf.Sin(gx * 0.13f);

                bool isDeepSea = gy < shoreCurve - 6.0f;
                bool isShallow = gy >= shoreCurve - 6.0f && gy < shoreCurve;
                bool isInlandGrass = gy > grassEdge;

                // Scenic wooden boardwalk promenade & twin ocean piers jutting out over the surf!
                bool isEntryWalk = (Mathf.Abs(gx - cx) <= 2 && gy >= 44 && gy <= 68) ||
                                   (gx >= 8 && gx <= 11 && gy >= 45 && gy <= 64) ||
                                   (gy >= 61 && gy <= 63 && gx >= 8 && gx <= 15);
                bool isPromenade = gy >= 45 && gy <= 47 && gx >= 8 && gx <= 72;
                bool isMainPier = Mathf.Abs(gx - cx) <= 2 && gy >= 14 && gy <= 46;
                bool isWestPier = Mathf.Abs(gx - 20) <= 1 && gy >= 18 && gy <= 46;
                bool isEastPier = Mathf.Abs(gx - 56) <= 1 && gy >= 18 && gy <= 46;
                bool isPierDeck = isMainPier || isWestPier || isEastPier;

                // Side turquoise tidal cove on south-west terrace edge crossed by arched wooden bridge (water continuous underneath!)
                bool isCove = gy >= 56 && gy <= 58 && gx >= 14 && gx <= 34;

                Sprite tile;
                if (isCove && shallowWaterSprite != null)
                    tile = shallowWaterSprite;
                else if (isPierDeck && boardwalkSprite != null)
                    tile = boardwalkSprite;
                else if (isDeepSea && oceanWaterSprite != null)
                    tile = oceanWaterSprite;
                else if (isShallow && shallowWaterSprite != null)
                    tile = shallowWaterSprite;
                else if ((isEntryWalk || isPromenade) && boardwalkSprite != null)
                    tile = boardwalkSprite;
                else if (isInlandGrass && grassSprite != null)
                    tile = grassSprite;
                else
                    tile = sandSprites[rng.Next(sandSprites.Length)];

                CreateSprite($"BT_{gx}_{gy}", terrain, tile, pos, 1f, order);
            }
        }

        // 2. Coral-Ivory Entry Gate at West corner (native SW/NE orientation opening NE along west boardwalk)
        if (gateSprite != null)
        {
            Vector2 gPos = GridToLocal(entryGateGrid.x, entryGateGrid.y);
            GameObject gateGo = CreateSprite("Beach_Exit_Gate", props, gateSprite, gPos, 1.12f, -Mathf.RoundToInt(gPos.y * sortScale));
            GateArchSplit25D.Apply(gateGo, sortScale);
        }

        // 3. Arched Driftwood Lagoon Bridge crossing the west coastal cove (ground layer so players walk ON top!)
        if (bridgeSprite != null)
        {
            CreateSprite("Beach_Lagoon_Bridge", props, bridgeSprite, GridToLocal(24f, 57.0f), 1.18f, GateArchSplit25D.BridgeGroundOrder);
        }

        // 4. 6 Breezy Turquoise-Roofed Beach Villas along the sunlit boardwalk
        if (houseSprite != null)
        {
            Vector2[] villas =
            {
                new Vector2(14f, 52f), new Vector2(28f, 52f),
                new Vector2(48f, 52f), new Vector2(62f, 52f),
                new Vector2(19f, 62f), new Vector2(57f, 62f),
            };
            for (int i = 0; i < villas.Length; i++)
            {
                CreateDepthSorted($"Beach_Villa_{i + 1}", props, houseSprite, GridToLocal(villas[i].x, villas[i].y), 0.96f);
            }
        }

        // 5. 14 Colorful Striped Beach Umbrellas & Towels across the golden sand beach!
        if (umbrellaSprites != null && umbrellaSprites.Length > 0)
        {
            Vector2[] spots =
            {
                new Vector2(12f, 34f), new Vector2(16f, 38f), new Vector2(25f, 35f), new Vector2(29f, 39f),
                new Vector2(33f, 32f), new Vector2(43f, 32f), new Vector2(47f, 39f), new Vector2(51f, 35f),
                new Vector2(60f, 38f), new Vector2(64f, 34f),
                new Vector2(24f, 42f), new Vector2(33f, 42f), new Vector2(43f, 42f), new Vector2(52f, 42f),
            };
            for (int i = 0; i < spots.Length; i++)
            {
                Sprite uSp = umbrellaSprites[i % umbrellaSprites.Length];
                CreateDepthSorted($"Beach_Umbrella_{i + 1}", props, uSp, GridToLocal(spots[i].x, spots[i].y), 0.88f);
            }
        }

        // 6. Coastal Pier Lanterns illuminating the boardwalk & ocean piers
        if (lanternSprite != null)
        {
            float[] pierYs = { 62f, 55f, 48f, 40f, 32f, 24f, 16f };
            for (int i = 0; i < pierYs.Length; i++)
            {
                CreateDepthSorted($"Beach_Lantern_L_{i}", props, lanternSprite, GridToLocal(cx - 2.8f, pierYs[i]), 0.66f);
                CreateDepthSorted($"Beach_Lantern_R_{i}", props, lanternSprite, GridToLocal(cx + 2.8f, pierYs[i]), 0.66f);
            }
            float[] promXs = { 14f, 22f, 30f, 46f, 54f, 62f };
            for (int i = 0; i < promXs.Length; i++)
            {
                CreateDepthSorted($"Beach_PromLantern_{i}", props, lanternSprite, GridToLocal(promXs[i], 47.6f), 0.62f);
            }
        }

        // 7. Tropical Coconut Palms, Banana Palms, Coastal Shade Trees & Pink Hibiscus Bushes!
        for (int gx = 2; gx < mapWidth - 2; gx++)
        {
            for (int gy = 28; gy < mapHeight - 2; gy++)
            {
                float shoreCurve = 25.0f + 4.5f * Mathf.Sin((gx - 12f) * 0.11f) + 2.0f * Mathf.Cos(gx * 0.22f);
                if (gy < shoreCurve + 2.5f) continue;

                bool onProm = (gy >= 44 && gy <= 48 && gx >= 7 && gx <= 74) ||
                              (gx >= 6 && gx <= 13 && gy >= 44 && gy <= 66) ||
                              (Mathf.Abs(gx - cx) <= 4 && gy >= 13 && gy <= 69) ||
                              (Mathf.Abs(gx - 20) <= 3 && gy >= 17 && gy <= 47) ||
                              (Mathf.Abs(gx - 56) <= 3 && gy >= 17 && gy <= 47);
                bool inCove = gy >= 54 && gy <= 60 && gx >= 12 && gx <= 36;
                bool nearVillas = Vector2.Distance(new Vector2(gx, gy), new Vector2(14f, 52f)) <= 4.0f ||
                                  Vector2.Distance(new Vector2(gx, gy), new Vector2(28f, 52f)) <= 4.0f ||
                                  Vector2.Distance(new Vector2(gx, gy), new Vector2(48f, 52f)) <= 4.0f ||
                                  Vector2.Distance(new Vector2(gx, gy), new Vector2(62f, 52f)) <= 4.0f ||
                                  Vector2.Distance(new Vector2(gx, gy), new Vector2(19f, 62f)) <= 4.0f ||
                                  Vector2.Distance(new Vector2(gx, gy), new Vector2(57f, 62f)) <= 4.0f;
                bool nearUmbrellas = gy >= 31 && gy <= 43 && gx >= 11 && gx <= 66;
                if (onProm || inCove || nearVillas || nearUmbrellas) continue;

                bool isGrass = gy > 50;
                bool outerRing = gx <= 6 || gx >= mapWidth - 7 || gy >= mapHeight - 6;
                int roll = rng.Next(100);
                Vector2 pos = GridToLocal(gx + (float)(rng.NextDouble() - 0.5f) * 0.35f, gy + (float)(rng.NextDouble() - 0.5f) * 0.25f);

                if ((isGrass ? (outerRing ? roll < 68 : roll < 22) : roll < 7))
                {
                    Sprite tSp = !isGrass
                        ? palmSprite
                        : (roll < 10 ? palmSprite : (roll < 17 ? bananaSprite : canopyTreeSprite));
                    if (tSp != null)
                        CreateDepthSorted($"BeachTree_{gx}_{gy}", props, tSp, pos, 0.80f + (float)rng.NextDouble() * 0.28f);
                }
                else if (isGrass && bushSprites != null && bushSprites.Length > 0 && roll >= 22 && roll < 52)
                {
                    CreateDepthSorted($"BeachBush_{gx}_{gy}", props, bushSprites[rng.Next(bushSprites.Length)], pos, 0.58f + (float)rng.NextDouble() * 0.24f);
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
        // West lagoon cove (open across bridge x=22..26)
        _blockedRects.Add(new Rect(14f, 56.1f, 7.6f, 2.2f));
        _blockedRects.Add(new Rect(26.4f, 56.1f, 7.6f, 2.2f));
        // 6 Beach villas footprint colliders (matches Beach_Villa_1..6)
        Vector2[] villas =
        {
            new Vector2(14f, 52f), new Vector2(28f, 52f),
            new Vector2(48f, 52f), new Vector2(62f, 52f),
            new Vector2(19f, 62f), new Vector2(57f, 62f),
        };
        for (int i = 0; i < villas.Length; i++)
            _blockedRects.Add(new Rect(villas[i].x - 2.30f, villas[i].y - 2.30f, 3.00f, 3.15f));
        _boundsBuilt = true;
    }

    public bool IsWalkableLocal(Vector2 localPos)
    {
        EnsureBounds();
        Vector2 g = LocalToGrid(localPos);
        if (g.x < 4.0f || g.x > mapWidth - 4.0f || g.y > mapHeight - 4.0f)
            return false;

        // Allow walking out along all 3 ocean piers into the sparkling blue sea!
        bool onPier = (Mathf.Abs(g.x - mapWidth * 0.5f) <= 2.6f && g.y >= 14.2f) ||
                      (Mathf.Abs(g.x - 20f) <= 1.8f && g.y >= 18.2f) ||
                      (Mathf.Abs(g.x - 56f) <= 1.8f && g.y >= 18.2f);
        float shoreCurve = GetShoreCurveGridY(g.x);
        if (!onPier && g.y < shoreCurve - 1.5f)
            return false;

        for (int i = 0; i < _blockedRects.Count; i++)
        {
            if (_blockedRects[i].Contains(g)) return false;
        }
        return true;
    }

    public bool IsWaterSailableLocal(Vector2 localPos)
    {
        Vector2 g = LocalToGrid(localPos);
        if (g.x < 2.2f || g.x > mapWidth - 2.2f || g.y < 2.2f)
            return false;
        float shoreCurve = GetShoreCurveGridY(g.x);
        if (g.y >= shoreCurve - 0.55f)
            return false;
        if (IsOnPierDeck(g))
            return false;
        return true;
    }

    public Vector2 ClampSailMove(Vector2 currentLocal, Vector2 deltaLocal)
    {
        Vector2 tgt = currentLocal + deltaLocal;
        if (IsWaterSailableLocal(tgt)) return tgt;
        Vector2 sx = new Vector2(currentLocal.x + deltaLocal.x, currentLocal.y);
        if (IsWaterSailableLocal(sx)) return sx;
        Vector2 sy = new Vector2(currentLocal.x, currentLocal.y + deltaLocal.y);
        if (IsWaterSailableLocal(sy)) return sy;
        return currentLocal;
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
