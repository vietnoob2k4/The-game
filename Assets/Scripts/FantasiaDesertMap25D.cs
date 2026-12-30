using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Expansive 84x84 isometric Golden Desert ("Sa Mạc Hoàng Kim") accessed from the
/// southeast gate of the Royal Arena (FantasiaArenaRoot).
/// Features:
/// - Monumental Golden Sandstone Gate returning to the Royal Arena (west side)
/// - Nomad Merchant Outpost with striped crimson-gold pavilion tents & braziers
/// - Lush Emerald Oasis Lagoon ringed by soft grass, date palms & shade tents
/// - Grand Stepped Great Pyramid sanctuary plaza flanked by 4 golden Obelisks
/// - Amber dune ridges, ancient broken ruin pillars, layered sandstone rocks & Saguaro cacti
/// </summary>
[DisallowMultipleComponent]
public class FantasiaDesertMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Map Size")]
    [SerializeField, Min(48)] private int mapWidth = 84;
    [SerializeField, Min(48)] private int mapHeight = 84;
    [SerializeField] private int seed = 20261227;

    [Header("Tile Spacing (2:1 Isometric)")]
    [SerializeField] private float tileStepX = 0.94f;
    [SerializeField] private float tileStepY = 0.47f;
    [SerializeField] private float sortScale = 100f;

    [Header("Desert Terrain & Flora")]
    [SerializeField] private Material spriteMaterial;
    [SerializeField] private Sprite[] sandSprites;
    [SerializeField] private Sprite duneSprite;
    [SerializeField] private Sprite stonePathSprite;
    [SerializeField] private Sprite oasisWaterSprite;
    [SerializeField] private Sprite oasisGrassSprite;
    [SerializeField] private Sprite palmSprite;
    [SerializeField] private Sprite cactusSprite;

    [Header("Desert Architecture & Props")]
    [SerializeField] private Sprite gateSprite;
    [SerializeField] private Sprite pyramidSprite;
    [SerializeField] private Sprite obeliskSprite;
    [SerializeField] private Sprite tentSprite;
    [SerializeField] private Sprite rockSprite;
    [SerializeField] private Sprite ruinPillarSprite;
    [SerializeField] private Sprite brazierSprite;

    [Header("Key Coordinates")]
    [SerializeField] private Vector2 entryGateGrid = new Vector2(10f, 42f);
    [SerializeField] private Vector2 spawnGrid = new Vector2(14.5f, 42f);

    private const string GeneratedContainerName = "GeneratedDesert";
    private const string LayoutVersionMarker = "__GreatPyramid_v2";
    private Transform _cachedExitGate;
    private readonly List<Rect> _blockedRects = new List<Rect>();
    private bool _boundsBuilt;

    public int MapWidth => mapWidth;
    public int MapHeight => mapHeight;
    public Vector2 SpawnLocalPosition => GridToLocal(spawnGrid.x, spawnGrid.y);
    public Vector2 PyramidDoorLocalPosition => GridToLocal(63.8f, 29.6f);
    public Vector2 PyramidExitSpawnLocalPosition => GridToLocal(63.8f, 31.6f);

    public Vector2 ExitGateLocalPosition
    {
        get
        {
            if (_cachedExitGate == null)
                _cachedExitGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/Desert_Exit_Gate");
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
            BuildDesert();
        }
    }

    private void Awake()
    {
        EnsureGenerated();
        _cachedExitGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/Desert_Exit_Gate");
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

    public void BuildDesert()
    {
        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        if (sandSprites == null || sandSprites.Length == 0)
        {
            Debug.LogWarning("[FantasiaDesertMap25D] Missing sandSprites.");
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
        Vector2 oasisCenter = new Vector2(40f, 56f);
        Vector2 pyrCenter = new Vector2(64f, 24f);

        // 1. Lay 84x84 desert floor in exact isometric painter's order
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int sx = Mathf.Max(0, sum - (mapHeight - 1));
            int ex = Mathf.Min(mapWidth - 1, sum);
            for (int gx = sx; gx <= ex; gx++)
            {
                int gy = sum - gx;
                Vector2 pos = GridToLocal(gx, gy);
                int order = -20000 + sum * 2;

                float odx = (gx - oasisCenter.x) / 9.0f;
                float ody = (gy - oasisCenter.y) / 6.5f;
                float oDist = Mathf.Sqrt(odx * odx + ody * ody);

                float pDist = Mathf.Max(Mathf.Abs(gx - pyrCenter.x), Mathf.Abs(gy - pyrCenter.y));
                bool isMainRoad = (Mathf.Abs(gy - 42f) <= 2 && gx >= 8 && gx <= 65)
                               || (Mathf.Abs(gx - 40f) <= 2 && gy >= 42 && gy <= 52)
                               || (Mathf.Abs(gx - 64f) <= 2 && gy >= 28 && gy <= 44);
                bool isPyrPlaza = pDist <= 11f;
                bool isDuneBand = (Mathf.Sin(gx * 0.14f + gy * 0.09f) + Mathf.Cos(gx * 0.08f - gy * 0.13f)) > 0.72f
                                  || gx < 6 || gx > mapWidth - 7 || gy < 6 || gy > mapHeight - 7;

                Sprite tile;
                if (oDist <= 0.74f && oasisWaterSprite != null)
                    tile = oasisWaterSprite;
                else if (oDist <= 1.24f && oasisGrassSprite != null)
                    tile = oasisGrassSprite;
                else if ((isMainRoad || isPyrPlaza) && stonePathSprite != null)
                    tile = stonePathSprite;
                else if (isDuneBand && duneSprite != null)
                    tile = duneSprite;
                else
                    tile = sandSprites[rng.Next(sandSprites.Length)];

                CreateSprite($"DT_{gx}_{gy}", terrain, tile, pos, 1f, order);
            }
        }

        // 2. Monumental Sandstone Gate (returning to Đấu trường Hoàng gia)
        if (gateSprite != null)
        {
            GameObject gateGo = CreateSprite("Desert_Exit_Gate", props, gateSprite, GridToLocal(entryGateGrid.x, entryGateGrid.y), 1.12f, 0, true);
            GateArchSplit25D.Apply(gateGo, sortScale);
        }

        // 3. Monumental Great Golden Pyramid crowning the northeast sanctuary plaza
        // Pivot (0.5, 0.085) sits at the bottom-front corner (68.5, 28.5) so the diamond base spans
        // gx=[59..68.5], gy=[19..28.5] centered on pyrCenter (64, 24), with SW temple stairs opening onto (63.8, 29.6).
        // Depth-sorted by center-base Y so players walking in front of SW/SE faces draw cleanly in front of the pyramid.
        if (pyramidSprite != null)
        {
            Vector2 pyrAnchor = GridToLocal(68.5f, 28.5f);
            int pyrSortOrder = -Mathf.RoundToInt(GridToLocal(pyrCenter.x, pyrCenter.y).y * sortScale);
            CreateSprite("Desert_Great_Pyramid", props, pyramidSprite, pyrAnchor, 1.48f, pyrSortOrder, false);
        }

        // 4. 4 Gleaming Golden Obelisks guarding the Pyramid Plaza
        if (obeliskSprite != null)
        {
            Vector2[] obelisks =
            {
                new Vector2(pyrCenter.x - 9.5f, pyrCenter.y + 8.5f),
                new Vector2(pyrCenter.x + 9.5f, pyrCenter.y + 8.5f),
                new Vector2(pyrCenter.x - 9.5f, pyrCenter.y - 6.5f),
                new Vector2(pyrCenter.x + 9.5f, pyrCenter.y - 6.5f),
            };
            for (int i = 0; i < obelisks.Length; i++)
                CreateDepthSorted($"Desert_Obelisk_{i + 1}", props, obeliskSprite, GridToLocal(obelisks[i].x, obelisks[i].y), 1.04f, false);
        }

        // 5. Nomad Merchant Outpost & Oasis Camp Tents
        if (tentSprite != null)
        {
            Vector2[] tents =
            {
                new Vector2(18f, 34f), new Vector2(24f, 34f),
                new Vector2(20f, 50f), new Vector2(28f, 50f),
                new Vector2(31f, 61f), new Vector2(50f, 60f),
                new Vector2(52f, 35f),
            };
            for (int i = 0; i < tents.Length; i++)
                CreateDepthSorted($"Desert_Tent_{i + 1}", props, tentSprite, GridToLocal(tents[i].x, tents[i].y), 0.96f, i % 2 == 1);
        }

        // 6. Lush Date Palms ringing the Emerald Oasis
        if (palmSprite != null)
        {
            for (int i = 0; i < 16; i++)
            {
                float ang = (Mathf.PI * 2f * i) / 16f;
                float px = oasisCenter.x + Mathf.Cos(ang) * 10.2f;
                float py = oasisCenter.y + Mathf.Sin(ang) * 7.6f;
                if (Mathf.Abs(px - 40f) <= 2.4f && py < oasisCenter.y) continue; // Keep oasis entry open
                CreateDepthSorted($"Oasis_Palm_{i + 1}", props, palmSprite, GridToLocal(px, py), 0.98f + (float)rng.NextDouble() * 0.22f, i % 2 == 0);
            }
        }

        // 7. Ancient Broken Sandstone Ruin Pillars flanking the desert road
        if (ruinPillarSprite != null)
        {
            Vector2[] pillars =
            {
                new Vector2(28f, 38f), new Vector2(28f, 46f),
                new Vector2(46f, 38f), new Vector2(46f, 46f),
                new Vector2(56f, 38f), new Vector2(56f, 46f),
                new Vector2(61f, 35f), new Vector2(67f, 35f),
            };
            for (int i = 0; i < pillars.Length; i++)
                CreateDepthSorted($"Desert_Pillar_{i + 1}", props, ruinPillarSprite, GridToLocal(pillars[i].x, pillars[i].y), 0.95f, i % 2 == 1);
        }

        // 8. Flaming Braziers guiding travelers from the gate & before the Pyramid
        if (brazierSprite != null)
        {
            Vector2[] braziers =
            {
                new Vector2(entryGateGrid.x + 2.8f, entryGateGrid.y - 2.6f),
                new Vector2(entryGateGrid.x + 2.8f, entryGateGrid.y + 2.6f),
                new Vector2(pyrCenter.x - 3.6f, pyrCenter.y + 10.2f),
                new Vector2(pyrCenter.x + 3.6f, pyrCenter.y + 10.2f),
                new Vector2(37f, 45f), new Vector2(43f, 45f),
            };
            for (int i = 0; i < braziers.Length; i++)
                CreateDepthSorted($"Desert_Brazier_{i + 1}", props, brazierSprite, GridToLocal(braziers[i].x, braziers[i].y), 0.80f, false);
        }

        // 9. Scattered Sandstone Rock Formations & Saguaro Cacti across outer dunes
        for (int i = 0; i < 38; i++)
        {
            float rx = 7f + (float)rng.NextDouble() * (mapWidth - 14f);
            float ry = 7f + (float)rng.NextDouble() * (mapHeight - 14f);
            if (IsReservedArea(rx, ry, oasisCenter, pyrCenter)) continue;
            if (rockSprite != null && i % 3 == 0)
                CreateDepthSorted($"Desert_Rock_{i + 1}", props, rockSprite, GridToLocal(rx, ry), 0.86f + (float)rng.NextDouble() * 0.34f, i % 2 == 0);
            else if (cactusSprite != null)
                CreateDepthSorted($"Desert_Cactus_{i + 1}", props, cactusSprite, GridToLocal(rx, ry), 0.82f + (float)rng.NextDouble() * 0.28f, i % 2 == 1);
        }

        EnsureBounds();
    }

    private bool IsReservedArea(float gx, float gy, Vector2 oasis, Vector2 pyr)
    {
        if (Vector2.Distance(new Vector2(gx, gy), entryGateGrid) < 9.5f) return true;
        if (Vector2.Distance(new Vector2(gx, gy), oasis) < 13.5f) return true;
        if (Mathf.Max(Mathf.Abs(gx - pyr.x), Mathf.Abs(gy - pyr.y)) < 14.5f) return true;
        if (Mathf.Abs(gy - 42f) < 5.5f && gx >= 8 && gx <= 68) return true;
        if (Mathf.Abs(gx - 24f) < 9f && gy >= 30 && gy <= 55) return true;
        return false;
    }

    private void EnsureBounds()
    {
        _blockedRects.Clear();
        // Monumental Great Pyramid diamond footprint (SW temple doorway approach at (63.8, 29.6) stays walkable!)
        _blockedRects.Add(new Rect(59.2f, 19.2f, 9.2f, 9.0f));
        // Oasis inner water ellipse approx
        _blockedRects.Add(new Rect(34.5f, 51.8f, 11.0f, 8.4f));
        // 7 Nomad Camp Tents footprint colliders
        Vector2[] tents =
        {
            new Vector2(18f, 34f), new Vector2(24f, 34f),
            new Vector2(20f, 50f), new Vector2(28f, 50f),
            new Vector2(31f, 61f), new Vector2(50f, 60f),
            new Vector2(52f, 35f),
        };
        for (int i = 0; i < tents.Length; i++)
            _blockedRects.Add(new Rect(tents[i].x - 1.7f, tents[i].y - 1.3f, 3.4f, 2.4f));
        // 4 Golden Obelisks footprint colliders
        Vector2 pyrCenter = new Vector2(64f, 21f);
        Vector2[] obelisks =
        {
            new Vector2(pyrCenter.x - 9.5f, pyrCenter.y + 8.5f),
            new Vector2(pyrCenter.x + 9.5f, pyrCenter.y + 8.5f),
            new Vector2(pyrCenter.x - 9.5f, pyrCenter.y - 6.5f),
            new Vector2(pyrCenter.x + 9.5f, pyrCenter.y - 6.5f),
        };
        for (int i = 0; i < obelisks.Length; i++)
            _blockedRects.Add(new Rect(obelisks[i].x - 1.0f, obelisks[i].y - 0.8f, 2.0f, 1.5f));
        _boundsBuilt = true;
    }

    public bool IsWalkableLocal(Vector2 localPos)
    {
        if (!_boundsBuilt) EnsureBounds();
        Vector2 g = LocalToGrid(localPos);
        if (g.x < 4.5f || g.x > mapWidth - 5.5f || g.y < 4.5f || g.y > mapHeight - 5.5f)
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

    private GameObject CreateSprite(string n, Transform p, Sprite s, Vector2 pos, float sc, int order, bool fx = false)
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
        sr.flipX = fx;
        return go;
    }

    private void CreateDepthSorted(string n, Transform p, Sprite s, Vector2 pos, float sc, bool fx = false)
    {
        CreateSprite(n, p, s, pos, sc, -Mathf.RoundToInt(pos.y * sortScale), fx);
    }
}
