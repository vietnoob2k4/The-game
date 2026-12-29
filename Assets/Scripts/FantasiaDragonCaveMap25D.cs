using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Atmospheric 56x56 isometric Volcanic Dragon Lair ("Hang Rồng") accessed from the East corner
/// of FantasiaForest (grid 89, 5). Features charred crimson stone plateaus, glowing rivers of
/// molten lava, basalt rock spires, ember crystals, blazing braziers, hoarded treasure chests,
/// and Red Dragon enemies (including the giant Boss "Hỏa Long Chúa").
/// </summary>
[DisallowMultipleComponent]
public class FantasiaDragonCaveMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Map Size")]
    [SerializeField, Min(36)] private int mapWidth = 56;
    [SerializeField, Min(36)] private int mapHeight = 56;
    [SerializeField] private int seed = 20261229;

    [Header("Tile Spacing (2:1 Isometric)")]
    [SerializeField] private float tileStepX = 0.94f;
    [SerializeField] private float tileStepY = 0.47f;
    [SerializeField] private float sortScale = 100f;

    [Header("Volcanic Terrain & Props")]
    [SerializeField] private Material spriteMaterial;
    [SerializeField] private Sprite[] floorSprites;
    [SerializeField] private Sprite lavaSprite;
    [SerializeField] private Sprite exitCaveSprite;
    [SerializeField] private Sprite basaltSprite;
    [SerializeField] private Sprite crystalSprite;
    [SerializeField] private Sprite brazierSprite;
    [SerializeField] private Sprite chestSprite;

    [Header("Key Coordinates")]
    [SerializeField] private Vector2 exitGateGrid = new Vector2(28f, 49.0f);
    [SerializeField] private Vector2 spawnGrid = new Vector2(28f, 44.5f);
    [SerializeField] private Vector2 bossAltarGrid = new Vector2(28f, 18.0f);

    private const string GeneratedContainerName = "GeneratedDragonCave";
    private readonly List<Rect> _blockedRects = new List<Rect>();
    private bool _boundsBuilt;

    public Vector2 SpawnLocalPosition => GridToLocal(spawnGrid.x, spawnGrid.y);
    public Vector2 ExitGateLocalPosition => GridToLocal(exitGateGrid.x, exitGateGrid.y);
    public Vector2 BossAltarLocalPosition => GridToLocal(bossAltarGrid.x, bossAltarGrid.y);
    public Vector2 CenterLocalPosition => GridToLocal(mapWidth * 0.5f, mapHeight * 0.5f);

    private void EnsureGenerated()
    {
        if (transform.Find(GeneratedContainerName) == null)
        {
            BuildDragonCave();
        }
    }

    private void Awake()
    {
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

    public void BuildDragonCave()
    {
        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        if (floorSprites == null || floorSprites.Length == 0)
        {
            Debug.LogWarning("[FantasiaDragonCaveMap25D] Missing floorSprites.");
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
        bool[,] isLava = new bool[mapWidth, mapHeight];
        bool[,] isClear = new bool[mapWidth, mapHeight];

        // 1. Lay volcanic crimson-basalt cavern floor with molten lava moat & side pools
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int sx = Mathf.Max(0, sum - (mapHeight - 1));
            int ex = Mathf.Min(mapWidth - 1, sum);
            for (int gx = sx; gx <= ex; gx++)
            {
                int gy = sum - gx;
                bool edgeLava = gx <= 3 || gy <= 3 || gx >= mapWidth - 4 || gy >= mapHeight - 4;
                bool moatSouth = gy >= 39 && gy <= 41 && Mathf.Abs(gx - cx) > 3;
                bool westPool = (gx - 11f) * (gx - 11f) / 14f + (gy - 22f) * (gy - 22f) / 14f <= 1f;
                bool eastPool = (gx - 45f) * (gx - 45f) / 14f + (gy - 22f) * (gy - 22f) / 14f <= 1f;
                bool northPoolL = (gx - 14f) * (gx - 14f) / 16f + (gy - 11f) * (gy - 11f) / 10f <= 1f;
                bool northPoolR = (gx - 42f) * (gx - 42f) / 16f + (gy - 11f) * (gy - 11f) / 10f <= 1f;

                bool lava = lavaSprite != null && (edgeLava || moatSouth || westPool || eastPool || northPoolL || northPoolR);
                isLava[gx, gy] = lava;

                bool nearSpawn = Vector2.Distance(new Vector2(gx, gy), exitGateGrid) <= 6.5f
                              || (Mathf.Abs(gx - cx) <= 4 && gy >= 14 && gy <= 48);
                bool centerBattle = Vector2.Distance(new Vector2(gx, gy), new Vector2(cx, 28f)) <= 13.5f;
                bool bossArena = Vector2.Distance(new Vector2(gx, gy), bossAltarGrid) <= 9.0f;
                isClear[gx, gy] = nearSpawn || centerBattle || bossArena;

                Sprite tile = lava ? lavaSprite : floorSprites[(gx * 5 + gy * 7 + rng.Next(2)) % floorSprites.Length];
                CreateSprite($"DC_{gx}_{gy}", terrain, tile, GridToLocal(gx, gy), 1f, -20000 + sum * 2);
            }
        }

        // 2. Exit Dragon Cave Arch at south end (returns to FantasiaForest East Corner)
        if (exitCaveSprite != null)
        {
            GameObject caveGate = CreateSprite("DragonCave_Exit_Gate", props, exitCaveSprite, GridToLocal(exitGateGrid.x, exitGateGrid.y), 1.12f, 0);
            GateArchSplit25D.Apply(caveGate, sortScale);
        }

        // 3. Blazing braziers lighting the stone bridge & Boss Altar
        if (brazierSprite != null)
        {
            Vector2[] braziers =
            {
                new Vector2(cx - 3.6f, 42.5f), new Vector2(cx + 3.6f, 42.5f),
                new Vector2(cx - 3.6f, 38.2f), new Vector2(cx + 3.6f, 38.2f),
                new Vector2(cx - 7.5f, 20.5f), new Vector2(cx + 7.5f, 20.5f),
                new Vector2(cx - 6.0f, 12.5f), new Vector2(cx + 6.0f, 12.5f),
            };
            for (int i = 0; i < braziers.Length; i++)
                CreateDepthSorted($"Dragon_Brazier_{i + 1}", props, brazierSprite, GridToLocal(braziers[i].x, braziers[i].y), 0.86f);
        }

        // 4. Dragon's Hoard Treasure Chests behind the Boss Altar
        if (chestSprite != null)
        {
            Vector2[] chests =
            {
                new Vector2(cx - 4.0f, 10.5f), new Vector2(cx - 1.5f, 9.8f),
                new Vector2(cx + 1.5f, 9.8f),  new Vector2(cx + 4.0f, 10.5f),
            };
            for (int i = 0; i < chests.Length; i++)
                CreateDepthSorted($"Dragon_Hoard_Chest_{i + 1}", props, chestSprite, GridToLocal(chests[i].x, chests[i].y), 0.94f);
        }

        // 5. Basalt spire rock walls & glowing ember crystals around the cavern edges
        for (int gx = 4; gx < mapWidth - 4; gx += 2)
        {
            for (int gy = 4; gy < mapHeight - 4; gy += 2)
            {
                if (isLava[gx, gy] || isClear[gx, gy]) continue;
                bool ring = gx <= 7 || gy <= 7 || gx >= mapWidth - 8 || gy >= mapHeight - 8;
                int roll = rng.Next(100);
                Vector2 pos = GridToLocal(gx + (float)(rng.NextDouble() - 0.5f) * 0.5f, gy + (float)(rng.NextDouble() - 0.5f) * 0.35f);

                if (basaltSprite != null && (ring ? roll < 52 : roll < 22))
                {
                    CreateDepthSorted($"Dragon_Basalt_{gx}_{gy}", props, basaltSprite, pos, 0.88f + (float)rng.NextDouble() * 0.40f);
                }
                else if (crystalSprite != null && roll >= 52 && roll < 74)
                {
                    CreateDepthSorted($"Dragon_Crystal_{gx}_{gy}", props, crystalSprite, pos, 0.72f + (float)rng.NextDouble() * 0.30f);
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
        // South magma moat (bridge open at cx +/- 3.4)
        float cx = mapWidth * 0.5f;
        _blockedRects.Add(new Rect(0f, 39.2f, cx - 3.4f, 2.2f));
        _blockedRects.Add(new Rect(cx + 3.4f, 39.2f, mapWidth - (cx + 3.4f), 2.2f));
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
