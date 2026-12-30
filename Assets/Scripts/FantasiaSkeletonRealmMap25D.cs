using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Massive sprawling 88x88 isometric Skeleton Realm ("Lãnh địa Người Xương") accessed from
/// the north-west edge of the Goblin Camp in Fantasia Forest.
/// Features:
/// - Monumental skull-arch Crypt Entry Gate (south) returning to Fantasia Forest
/// - Twin spectral cyan Soul-Rivers (River Styx) spanned by wide bone-flagstone causeways
/// - 4 expansive districts:
///     1. South Entry Crypt Plaza (44, 72..78)
///     2. West Forgotten Cemetery (10..28, 36..56 — dense mausoleums & gravestones)
///     3. Central Bone Courtyard & East Bone Garrison (32..56, 40..54 & 60..78, 36..56)
///     4. North Necropolis Bone Citadel (44, 14.0) guarded by Skeleton King Boss!
/// - Haunted pale bone-bark trees, 12 ancient mausoleums, 32 glowing soul-fire braziers, 44 gravestone clusters.
/// </summary>
[DisallowMultipleComponent]
public class FantasiaSkeletonRealmMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Massive Grid Size")]
    [SerializeField, Min(48)] private int mapWidth = 88;
    [SerializeField, Min(48)] private int mapHeight = 88;
    [SerializeField] private int seed = 13370666;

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

    [Header("Undead Architecture & Props")]
    [SerializeField] private Sprite gateSprite;
    [SerializeField] private Sprite citadelSprite;
    [SerializeField] private Sprite tombSprite;
    [SerializeField] private Sprite brazierSprite;
    [SerializeField] private Sprite gravestoneSprite;

    [Header("Key Coordinates")]
    [SerializeField] private Vector2 entryGateGrid = new Vector2(78.5f, 35.0f);
    [SerializeField] private Vector2 spawnGrid = new Vector2(74.5f, 35.0f);
    [SerializeField] private Vector2 citadelGrid = new Vector2(44f, 14.0f);

    private const string GeneratedContainerName = "GeneratedSkeletonRealm";
    private const string LayoutVersionMarker = "__SyncGate_v1";
    private static readonly Vector2 SyncedEntryGateGrid = new Vector2(78.5f, 35.0f);
    private static readonly Vector2 SyncedSpawnGrid = new Vector2(74.5f, 35.0f);
    private Transform _cachedExitGate;
    private readonly List<Rect> _blockedRects = new List<Rect>();
    private bool _boundsBuilt;

    public int MapWidth => mapWidth;
    public int MapHeight => mapHeight;
    public Vector2 SpawnLocalPosition => GridToLocal(spawnGrid.x, spawnGrid.y);
    public Vector2 CitadelLocalPosition => GridToLocal(citadelGrid.x, citadelGrid.y);
    public Vector2 CitadelDoorLocalPosition => GridToLocal(citadelGrid.x, citadelGrid.y + 3.0f);
    public Vector2 CitadelExitSpawnLocalPosition => GridToLocal(citadelGrid.x, citadelGrid.y + 4.8f);

    public Vector2 ExitGateLocalPosition
    {
        get
        {
            if (_cachedExitGate == null)
                _cachedExitGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/Skeleton_Exit_Gate");
            if (_cachedExitGate != null)
                return new Vector2(_cachedExitGate.localPosition.x, _cachedExitGate.localPosition.y);
            return GridToLocal(entryGateGrid.x, entryGateGrid.y);
        }
    }

    private void SyncGateCoordinates()
    {
        // Enforce compass-synced East return gate (opposite FantasiaForest West exit gate)
        entryGateGrid = SyncedEntryGateGrid;
        spawnGrid = SyncedSpawnGrid;
    }

    private void EnsureGenerated()
    {
        SyncGateCoordinates();
        Transform gen = transform.Find(GeneratedContainerName);
        if (gen == null || gen.Find(LayoutVersionMarker) == null)
        {
            BuildRealm();
        }
    }

    private void Awake()
    {
        EnsureGenerated();
        _cachedExitGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/Skeleton_Exit_Gate");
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

    public void BuildRealm()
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
            Debug.LogWarning("[FantasiaSkeletonRealmMap25D] Missing skeleton groundSprites.");
            return;
        }

        GameObject root = new GameObject(GeneratedContainerName);
        root.transform.SetParent(transform, false);
        new GameObject(LayoutVersionMarker).transform.SetParent(root.transform, false);
        Transform terrain = new GameObject("Terrain").transform; terrain.SetParent(root.transform, false);
        Transform props = new GameObject("StructuresAndFlora").transform; props.SetParent(root.transform, false);

        System.Random rng = new System.Random(seed);
        int cx = mapWidth / 2;

        // 1. Massive 88x88 cursed terrain in exact painter's order
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int sx = Mathf.Max(0, sum - (mapHeight - 1));
            int ex = Mathf.Min(mapWidth - 1, sum);
            for (int gx = sx; gx <= ex; gx++)
            {
                int gy = sum - gx;
                Vector2 pos = GridToLocal(gx, gy);
                int order = -20000 + sum * 2;

                // Twin spectral soul-rivers with wide stone causeways/bridges
                bool isSouthRiver = gy >= 61 && gy <= 64;
                bool isNorthRiver = gy >= 26 && gy <= 29;
                bool onBridgeS = Mathf.Abs(gx - cx) <= 3 && isSouthRiver;
                bool onBridgeNW = Mathf.Abs(gx - 22) <= 2 && isNorthRiver;
                bool onBridgeNC = Mathf.Abs(gx - cx) <= 3 && isNorthRiver;
                bool onBridgeNE = Mathf.Abs(gx - 66) <= 2 && isNorthRiver;
                bool isWater = ((isSouthRiver && !onBridgeS) ||
                                (isNorthRiver && !onBridgeNW && !onBridgeNC && !onBridgeNE)) && waterSprite != null;

                // Ancient bone-flagstone avenue network & plazas
                bool isMainRoad = Mathf.Abs(gx - cx) <= 3 && gy >= 14 && gy <= 81;
                bool isCrossMid = Mathf.Abs(gy - 47) <= 2 && gx >= 10 && gx <= 78;
                bool isCrossUpper = Mathf.Abs(gy - 35) <= 2 && gx >= 14 && gx <= 81;
                bool isWestLane = Mathf.Abs(gx - 22) <= 1 && gy >= 18 && gy <= 56;
                bool isEastLane = Mathf.Abs(gx - 66) <= 1 && gy >= 18 && gy <= 56;

                bool isCitadelPlaza = Mathf.Abs(gx - cx) <= 13 && gy >= 8 && gy <= 24;
                bool isCenterCourt = Mathf.Abs(gx - cx) <= 10 && gy >= 40 && gy <= 54;
                bool isWestCemetery = gx >= 10 && gx <= 28 && gy >= 37 && gy <= 56;
                bool isEastGarrison = gx >= 60 && gx <= 78 && gy >= 37 && gy <= 56;
                bool isEntryYard = (Mathf.Abs(gx - cx) <= 7 && gy >= 70 && gy <= 81) ||
                                   (gx >= 74 && gx <= 82 && gy >= 32 && gy <= 38);

                Sprite tile;
                if (isWater)
                {
                    tile = waterSprite;
                }
                else if ((isMainRoad || isCrossMid || isCrossUpper || isWestLane || isEastLane ||
                          isCitadelPlaza || isCenterCourt || isEntryYard ||
                          onBridgeS || onBridgeNW || onBridgeNC || onBridgeNE) && pathSprite != null)
                {
                    tile = pathSprite;
                }
                else
                {
                    tile = (isWestCemetery || isEastGarrison) && groundSprites.Length > 1
                        ? (rng.Next(100) < 68 ? groundSprites[1] : groundSprites[0])
                        : groundSprites[rng.Next(groundSprites.Length)];
                }

                CreateSprite($"ST_{gx}_{gy}", terrain, tile, pos, 1f, order);
            }
        }

        // 2. Monumental East Crypt Exit Gate (flipped to face SE/NW across upper crossroad back to Goblin Camp W!)
        if (gateSprite != null)
        {
            Vector2 gPos = GridToLocal(entryGateGrid.x, entryGateGrid.y);
            GameObject gateGo = CreateSprite("Skeleton_Exit_Gate", props, gateSprite, gPos, 1.18f, -Mathf.RoundToInt(gPos.y * sortScale));
            if (gateGo != null && gateGo.TryGetComponent(out SpriteRenderer gateSr))
                gateSr.flipX = true;
            GateArchSplit25D.Apply(gateGo, sortScale);
        }

        // 3. Towering Necropolis Bone Citadel (Skeleton King's throne keep!)
        if (citadelSprite != null)
        {
            CreateDepthSorted("Skeleton_Bone_Citadel", props, citadelSprite, GridToLocal(citadelGrid.x, citadelGrid.y), 1.28f);
        }

        // 4. 12 Ancient Stone Mausoleums across West Cemetery, East Garrison & North Sanctuary flanks
        if (tombSprite != null)
        {
            Vector2[] tombs =
            {
                // West Forgotten Cemetery
                new Vector2(13f, 40f), new Vector2(19f, 40f),
                new Vector2(13f, 52f), new Vector2(19f, 52f),
                // East Bone Garrison
                new Vector2(69f, 40f), new Vector2(75f, 40f),
                new Vector2(69f, 52f), new Vector2(75f, 52f),
                // North Citadel flank crypts
                new Vector2(28f, 15f), new Vector2(60f, 15f),
                // South outer watch crypts
                new Vector2(30f, 71f), new Vector2(58f, 71f),
            };
            for (int i = 0; i < tombs.Length; i++)
            {
                CreateDepthSorted($"Skeleton_Tomb_{i + 1}", props, tombSprite, GridToLocal(tombs[i].x, tombs[i].y), 1.02f);
            }
        }

        // 5. 32 Glowing Icy-Blue Soul-Fire Braziers lining grand bone avenues, bridges & Citadel plaza
        if (brazierSprite != null)
        {
            float[] roadYs = { 76f, 69f, 62.5f, 55f, 49f, 41f, 34f, 27.5f, 22f, 18f };
            for (int i = 0; i < roadYs.Length; i++)
            {
                CreateDepthSorted($"SoulBrazier_L_{i}", props, brazierSprite, GridToLocal(cx - 4.2f, roadYs[i]), 0.72f);
                CreateDepthSorted($"SoulBrazier_R_{i}", props, brazierSprite, GridToLocal(cx + 4.2f, roadYs[i]), 0.72f);
            }
            Vector2[] extraBraziers =
            {
                new Vector2(22f - 3.0f, 27.5f), new Vector2(22f + 3.0f, 27.5f),
                new Vector2(66f - 3.0f, 27.5f), new Vector2(66f + 3.0f, 27.5f),
                new Vector2(cx - 9.5f, 44f), new Vector2(cx + 9.5f, 44f),
                new Vector2(cx - 9.5f, 51f), new Vector2(cx + 9.5f, 51f),
                new Vector2(cx - 9.0f, 15f), new Vector2(cx + 9.0f, 15f),
                new Vector2(15f, 45f), new Vector2(73f, 45f),
            };
            for (int i = 0; i < extraBraziers.Length; i++)
            {
                CreateDepthSorted($"SoulBrazier_X_{i}", props, brazierSprite, GridToLocal(extraBraziers[i].x, extraBraziers[i].y), 0.70f);
            }
        }

        // 6. Haunted Cemetery Gravestones & Bone Piles (44 clusters)
        if (gravestoneSprite != null)
        {
            List<Vector2> graves = new List<Vector2>();
            for (int gx = 12; gx <= 26; gx += 4)
            {
                graves.Add(new Vector2(gx, 43.2f));
                graves.Add(new Vector2(gx, 49.5f));
            }
            for (int gx = 62; gx <= 76; gx += 4)
            {
                graves.Add(new Vector2(gx, 43.2f));
                graves.Add(new Vector2(gx, 49.5f));
            }
            Vector2[] scatterGraves =
            {
                new Vector2(36f, 42f), new Vector2(52f, 42f), new Vector2(36f, 52f), new Vector2(52f, 52f),
                new Vector2(34f, 67f), new Vector2(54f, 67f), new Vector2(34f, 76f), new Vector2(54f, 76f),
                new Vector2(24f, 19f), new Vector2(64f, 19f), new Vector2(30f, 22f), new Vector2(58f, 22f),
                new Vector2(15f, 34f), new Vector2(27f, 34f), new Vector2(61f, 34f), new Vector2(73f, 31.5f),
                new Vector2(12f, 55f), new Vector2(25f, 55f), new Vector2(63f, 55f), new Vector2(76f, 55f),
            };
            graves.AddRange(scatterGraves);
            for (int i = 0; i < graves.Count; i++)
            {
                float sc = 0.62f + (float)rng.NextDouble() * 0.22f;
                CreateDepthSorted($"Skeleton_Grave_{i + 1}", props, gravestoneSprite, GridToLocal(graves[i].x, graves[i].y), sc);
            }
        }

        // 7. Haunted pale ashwood dead trees ringing outer cliffs & wild corridors
        if (treeSprites != null && treeSprites.Length > 0)
        {
            for (int gx = 1; gx < mapWidth - 1; gx += 2)
            {
                for (int gy = 1; gy < mapHeight - 1; gy += 2)
                {
                    bool outerRing = gx <= 6 || gy <= 5 || gx >= mapWidth - 7 || gy >= mapHeight - 6;
                    bool isRiver = (gy >= 60 && gy <= 65) || (gy >= 25 && gy <= 30);
                    bool onRoad = (Mathf.Abs(gx - cx) <= 5 && gy >= 10 && gy <= 82) ||
                                  (Mathf.Abs(gy - 47) <= 4 && gx >= 8 && gx <= 80) ||
                                  (Mathf.Abs(gy - 35) <= 3 && gx >= 12 && gx <= 83) ||
                                  (gx >= 72 && gx <= 84 && gy >= 31 && gy <= 39) ||
                                  (Mathf.Abs(gx - 22) <= 3 && gy >= 16 && gy <= 58) ||
                                  (Mathf.Abs(gx - 66) <= 3 && gy >= 16 && gy <= 58);
                    bool inDistrict = (Mathf.Abs(gx - cx) <= 15 && gy >= 6 && gy <= 25) ||
                                      (Mathf.Abs(gx - cx) <= 12 && gy >= 38 && gy <= 56) ||
                                      (gx >= 9 && gx <= 29 && gy >= 36 && gy <= 58) ||
                                      (gx >= 59 && gx <= 79 && gy >= 36 && gy <= 58) ||
                                      (Mathf.Abs(gx - cx) <= 10 && gy >= 68 && gy <= 82);
                    if (isRiver || onRoad || inDistrict) continue;

                    int roll = rng.Next(100);
                    if (outerRing ? roll < 78 : roll < 42)
                    {
                        Sprite sp = treeSprites[rng.Next(treeSprites.Length)];
                        Vector2 pos = GridToLocal(gx + (float)(rng.NextDouble() - 0.5) * 0.5f, gy + (float)(rng.NextDouble() - 0.5) * 0.5f);
                        CreateDepthSorted($"CryptTree_{gx}_{gy}", props, sp, pos, 0.78f + (float)rng.NextDouble() * 0.34f);
                    }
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
        // Bone Citadel footprint
        _blockedRects.Add(new Rect(citadelGrid.x - 5.2f, citadelGrid.y - 4.0f, 10.4f, 6.2f));
        // South Soul-River banks (open across center bridge cx +/- 3.4)
        _blockedRects.Add(new Rect(0f, 61.2f, 40.4f, 3.6f));
        _blockedRects.Add(new Rect(47.6f, 61.2f, 41.0f, 3.6f));
        // North Soul-River banks (open across 3 bridges: x=22, x=44, x=66)
        _blockedRects.Add(new Rect(0f, 26.2f, 19.6f, 3.6f));
        _blockedRects.Add(new Rect(24.4f, 26.2f, 16.2f, 3.6f));
        _blockedRects.Add(new Rect(47.4f, 26.2f, 16.2f, 3.6f));
        _blockedRects.Add(new Rect(68.4f, 26.2f, 20.0f, 3.6f));
        // 12 Ancient Stone Mausoleums footprint colliders
        Vector2[] tombs =
        {
            new Vector2(13f, 40f), new Vector2(19f, 40f),
            new Vector2(13f, 52f), new Vector2(19f, 52f),
            new Vector2(69f, 40f), new Vector2(75f, 40f),
            new Vector2(69f, 52f), new Vector2(75f, 52f),
            new Vector2(28f, 15f), new Vector2(60f, 15f),
            new Vector2(30f, 71f), new Vector2(58f, 71f),
        };
        for (int i = 0; i < tombs.Length; i++)
            _blockedRects.Add(new Rect(tombs[i].x - 2.05f, tombs[i].y - 2.05f, 2.55f, 3.00f));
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
