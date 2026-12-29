using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Atmospheric 56x56 isometric Minotaur Labyrinth Cave ("Hang Minotaur") accessed from the
/// mossy cavern entrance in deep south-central Amazon Rainforest (grid 40, 84).
/// Features earthy obsidian-slate cavern floors, ancient flagstone walkways, subterranean
/// chasm pools, a central stone bridge, weathered labyrinth pillars, blazing braziers,
/// treasure chests, 6 Minotaur warriors, and the terrifying 4-armed Boss "Minotaur 4 Tay".
/// </summary>
[DisallowMultipleComponent]
public class FantasiaMinotaurCaveMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Map Size")]
    [SerializeField, Min(36)] private int mapWidth = 56;
    [SerializeField, Min(36)] private int mapHeight = 56;
    [SerializeField] private int seed = 20261230;

    [Header("Tile Spacing (2:1 Isometric)")]
    [SerializeField] private float tileStepX = 0.94f;
    [SerializeField] private float tileStepY = 0.47f;
    [SerializeField] private float sortScale = 100f;

    [Header("Cavern Terrain & Props")]
    [SerializeField] private Material spriteMaterial;
    [SerializeField] private Sprite[] floorSprites;
    [SerializeField] private Sprite pathSprite;
    [SerializeField] private Sprite chasmSprite;
    [SerializeField] private Sprite exitCaveSprite;
    [SerializeField] private Sprite basaltSprite;
    [SerializeField] private Sprite pillarSprite;
    [SerializeField] private Sprite brazierSprite;
    [SerializeField] private Sprite chestSprite;
    [SerializeField] private Sprite mossRockSprite;

    [Header("Key Coordinates")]
    [SerializeField] private Vector2 exitGateGrid = new Vector2(28f, 49.0f);
    [SerializeField] private Vector2 spawnGrid = new Vector2(28f, 44.5f);
    [SerializeField] private Vector2 bossAltarGrid = new Vector2(28f, 17.5f);
    [SerializeField] private Vector2 tpPillarGrid = new Vector2(32.8f, 45.2f);

    private const string GeneratedContainerName = "GeneratedMinotaurCave";
    private readonly List<Rect> _blockedRects = new List<Rect>();
    private bool _boundsBuilt;

    public int MapWidth => mapWidth;
    public int MapHeight => mapHeight;
    public Vector2 SpawnLocalPosition => GridToLocal(spawnGrid.x, spawnGrid.y);
    public Vector2 ExitGateLocalPosition => GridToLocal(exitGateGrid.x, exitGateGrid.y);
    public Vector2 BossAltarLocalPosition => GridToLocal(bossAltarGrid.x, bossAltarGrid.y);
    public Vector2 TeleportPillarLocalPosition => GridToLocal(tpPillarGrid.x, tpPillarGrid.y);
    public Vector2 TeleportArrivalLocalPosition => GridToLocal(tpPillarGrid.x - 1.8f, tpPillarGrid.y);
    public Vector2 CenterLocalPosition => GridToLocal(mapWidth * 0.5f, mapHeight * 0.5f);

    private void EnsureGenerated()
    {
        if (transform.Find(GeneratedContainerName) == null)
        {
            BuildMinotaurCave();
        }
    }

    private void Awake()
    {
        EnsureGenerated();
        Transform exitGate = transform.Find(GeneratedContainerName + "/RocksAndProps/MinotaurCave_Exit_Gate");
        if (exitGate != null && exitGate.GetComponent<GateArchSplit25D>() == null)
            GateArchSplit25D.Apply(exitGate.gameObject, sortScale);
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

    public void BuildMinotaurCave()
    {
        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        if (floorSprites == null || floorSprites.Length == 0)
        {
            Debug.LogWarning("[FantasiaMinotaurCaveMap25D] Missing floorSprites.");
            return;
        }

        GameObject root = new GameObject(GeneratedContainerName);
        root.transform.SetParent(transform, false);
        Transform terrain = new GameObject("Terrain").transform;
        terrain.SetParent(root.transform, false);
        Transform props = new GameObject("RocksAndProps").transform;
        props.SetParent(root.transform, false);

        System.Random rng = new System.Random(seed);
        int cx = mapWidth / 2;
        bool[,] isChasm = new bool[mapWidth, mapHeight];
        bool[,] isClear = new bool[mapWidth, mapHeight];

        // 1. Lay 56x56 labyrinth stone floor, flagstone main hall & subterranean dark-water chasm pools
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int sx = Mathf.Max(0, sum - (mapHeight - 1));
            int ex = Mathf.Min(mapWidth - 1, sum);
            for (int gx = sx; gx <= ex; gx++)
            {
                int gy = sum - gx;
                bool edgeChasm = gx <= 3 || gy <= 3 || gx >= mapWidth - 4 || gy >= mapHeight - 4;
                bool moatSouth = gy >= 39 && gy <= 41 && Mathf.Abs(gx - cx) > 3;
                bool westPool = ((gx - 10f) * (gx - 10f)) / 14f + ((gy - 25f) * (gy - 25f)) / 16f <= 1f;
                bool eastPool = ((gx - 46f) * (gx - 46f)) / 14f + ((gy - 25f) * (gy - 25f)) / 16f <= 1f;
                bool northPoolL = ((gx - 13f) * (gx - 13f)) / 15f + ((gy - 11f) * (gy - 11f)) / 11f <= 1f;
                bool northPoolR = ((gx - 43f) * (gx - 43f)) / 15f + ((gy - 11f) * (gy - 11f)) / 11f <= 1f;

                bool chasm = chasmSprite != null && (edgeChasm || moatSouth || westPool || eastPool || northPoolL || northPoolR);
                isChasm[gx, gy] = chasm;

                bool isMainHall = Mathf.Abs(gx - cx) <= 3 && gy >= 12 && gy <= 49;
                bool isSideTrail = Mathf.Abs(gy - 28f) <= 2 && gx >= 14 && gx <= 42;
                bool isBossSanctum = Vector2.Distance(new Vector2(gx, gy), bossAltarGrid) <= 8.2f;
                bool isSpawnPlaza = Vector2.Distance(new Vector2(gx, gy), spawnGrid) <= 5.5f;
                bool isPath = pathSprite != null && (isMainHall || isSideTrail || isBossSanctum || isSpawnPlaza);

                bool clearProps = isSpawnPlaza
                               || (Mathf.Abs(gx - cx) <= 5 && gy >= 11 && gy <= 49)
                               || Vector2.Distance(new Vector2(gx, gy), new Vector2(cx, 28f)) <= 15.0f
                               || Vector2.Distance(new Vector2(gx, gy), bossAltarGrid) <= 10.5f;
                isClear[gx, gy] = clearProps;

                Sprite tile = chasm
                    ? chasmSprite
                    : (isPath ? pathSprite : floorSprites[(gx * 5 + gy * 7 + rng.Next(2)) % floorSprites.Length]);
                CreateSprite($"MC_{gx}_{gy}", terrain, tile, GridToLocal(gx, gy), 1f, -20000 + sum * 2);
            }
        }

        // 2. Mossy Cave Exit Arch at south end (returns to Amazon Rainforest grid 40, 88.2)
        if (exitCaveSprite != null)
        {
            GameObject caveGate = CreateSprite("MinotaurCave_Exit_Gate", props, exitCaveSprite, GridToLocal(exitGateGrid.x, exitGateGrid.y), 1.12f, 0);
            GateArchSplit25D.Apply(caveGate, sortScale);
        }

        // 3. Flaming Braziers lighting the cave entrance bridge, main hall & Boss Sanctum
        if (brazierSprite != null)
        {
            Vector2[] braziers =
            {
                new Vector2(cx - 3.8f, 43.0f), new Vector2(cx + 3.8f, 43.0f),
                new Vector2(cx - 3.8f, 38.0f), new Vector2(cx + 3.8f, 38.0f),
                new Vector2(cx - 8.2f, 20.5f), new Vector2(cx + 8.2f, 20.5f),
                new Vector2(cx - 6.5f, 12.2f), new Vector2(cx + 6.5f, 12.2f),
            };
            for (int i = 0; i < braziers.Length; i++)
                CreateDepthSorted($"Minotaur_Brazier_{i + 1}", props, brazierSprite, GridToLocal(braziers[i].x, braziers[i].y), 0.84f);
        }

        // 4. Weathered Labyrinth Stone Pillars framing the arena (well away from spawn points)
        if (pillarSprite != null)
        {
            Vector2[] pillars =
            {
                new Vector2(cx - 5.5f, 36.2f), new Vector2(cx + 5.5f, 36.2f),
                new Vector2(cx - 10.2f, 30.2f), new Vector2(cx + 10.2f, 30.2f),
                new Vector2(cx - 9.5f, 14.5f), new Vector2(cx + 9.5f, 14.5f),
            };
            for (int i = 0; i < pillars.Length; i++)
                CreateDepthSorted($"Minotaur_Pillar_{i + 1}", props, pillarSprite, GridToLocal(pillars[i].x, pillars[i].y), 1.04f, i % 2 == 1);
        }

        // 5. Ancient Labyrinth Treasure Hoard behind the 4-Armed Minotaur Boss
        if (chestSprite != null)
        {
            Vector2[] chests =
            {
                new Vector2(cx - 3.8f, 10.2f), new Vector2(cx - 1.3f, 9.6f),
                new Vector2(cx + 1.3f, 9.6f),  new Vector2(cx + 3.8f, 10.2f),
            };
            for (int i = 0; i < chests.Length; i++)
                CreateDepthSorted($"Minotaur_Hoard_Chest_{i + 1}", props, chestSprite, GridToLocal(chests[i].x, chests[i].y), 0.94f);
        }

        // 6. Basalt rock spires & mossy boulders ringing the dark cavern walls
        for (int gx = 4; gx < mapWidth - 4; gx += 2)
        {
            for (int gy = 4; gy < mapHeight - 4; gy += 2)
            {
                if (isChasm[gx, gy] || isClear[gx, gy]) continue;
                bool ring = gx <= 7 || gy <= 7 || gx >= mapWidth - 8 || gy >= mapHeight - 8;
                int roll = rng.Next(100);
                Vector2 pos = GridToLocal(gx + (float)(rng.NextDouble() - 0.5f) * 0.4f, gy + (float)(rng.NextDouble() - 0.5f) * 0.3f);

                if (basaltSprite != null && (ring ? roll < 54 : roll < 22))
                {
                    CreateDepthSorted($"Minotaur_Basalt_{gx}_{gy}", props, basaltSprite, pos, 0.88f + (float)rng.NextDouble() * 0.36f);
                }
                else if (mossRockSprite != null && roll >= 54 && roll < 76)
                {
                    CreateDepthSorted($"Minotaur_Rock_{gx}_{gy}", props, mossRockSprite, pos, 0.52f + (float)rng.NextDouble() * 0.22f, rng.Next(2) == 0);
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
        float cx = mapWidth * 0.5f;
        // South underground chasm moat (bridge open at cx +/- 3.4)
        _blockedRects.Add(new Rect(0f, 39.2f, cx - 3.4f, 2.2f));
        _blockedRects.Add(new Rect(cx + 3.4f, 39.2f, mapWidth - (cx + 3.4f), 2.2f));
        // Side pools
        _blockedRects.Add(new Rect(6.5f, 21.5f, 7.2f, 7.0f));
        _blockedRects.Add(new Rect(42.3f, 21.5f, 7.2f, 7.0f));
        _boundsBuilt = true;
    }

    public bool IsWalkableLocal(Vector2 localPos)
    {
        EnsureBounds();
        Vector2 g = LocalToGrid(localPos);
        if (g.x < 4.5f || g.x > mapWidth - 4.5f || g.y < 4.5f || g.y > mapHeight - 4.5f)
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
        if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
        sr.sortingOrder = order;
        sr.flipX = flipX;
        return go;
    }

    private void CreateDepthSorted(string n, Transform p, Sprite s, Vector2 pos, float sc, bool flipX = false)
    {
        CreateSprite(n, p, s, pos, sc, -Mathf.RoundToInt(pos.y * sortScale), flipX);
    }
}
