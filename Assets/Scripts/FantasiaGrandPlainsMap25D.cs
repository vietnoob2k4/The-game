using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// MASSIVE 128x128 open isometric grassland plain ("Đại Đồng Bằng Fantasia") accessed from
/// the southwest gate (City_To_Plains_Gate) of Kinh thành Fantasia.
/// Deliberately vast & wide open for future monster hunts (no monsters or NPCs placed yet).
/// Reuses existing sprites from FantasiaCityMap25D, FantasiaForestMap25D, Resources/FantasiaCity
/// and Resources/FantasiaGarden — zero new art assets or manual scene wiring required.
/// </summary>
[DisallowMultipleComponent]
public class FantasiaGrandPlainsMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Map Size (Huge Open Plain)")]
    [SerializeField, Min(64)] private int mapWidth = 128;
    [SerializeField, Min(64)] private int mapHeight = 128;
    [SerializeField] private int seed = 20261230;

    [Header("Tile Spacing (2:1 Isometric)")]
    [SerializeField] private float tileStepX = 0.94f;
    [SerializeField] private float tileStepY = 0.47f;
    [SerializeField] private float sortScale = 100f;

    [Header("Key Coordinates")]
    [SerializeField] private Vector2 entryGateGrid = new Vector2(64f, 8.0f);
    [SerializeField] private Vector2 spawnGrid = new Vector2(64f, 13.5f);

    private const string GeneratedContainerName = "GeneratedGrandPlains";
    private const string LayoutVersionTag = "GrandPlains_v1";

    private struct PondDef
    {
        public float cx, cy, rx, ry;
        public PondDef(float cx, float cy, float rx, float ry)
        {
            this.cx = cx; this.cy = cy; this.rx = rx; this.ry = ry;
        }
    }

    private struct BlockedEllipse
    {
        public Vector2 center;
        public float rx;
        public float ry;

        public bool Contains(Vector2 p)
        {
            float dx = (p.x - center.x) / rx;
            float dy = (p.y - center.y) / ry;
            return dx * dx + dy * dy <= 1f;
        }
    }

    private static readonly PondDef[] OasisPonds =
    {
        new PondDef(28f, 34f, 4.6f, 3.2f),
        new PondDef(98f, 42f, 4.4f, 3.0f),
        new PondDef(44f, 96f, 5.0f, 3.5f),
    };

    private Sprite _grassA;
    private Sprite _grassB;
    private Sprite _grassC;
    private Sprite _pathTile;
    private Sprite _cobbleTile;
    private Sprite _waterTile;
    private Sprite _gateSprite;
    private Sprite _wallSW;
    private Sprite _wallBannerSW;
    private Sprite _towerSprite;
    private Sprite _lampSprite;
    private Sprite _signSprite;
    private Sprite _monumentSprite;
    private Sprite[] _treeSprites;
    private Sprite[] _rockSprites;
    private Sprite[] _bushSprites;
    private Sprite[] _flowerSprites;
    private Sprite[] _reedSprites;
    private Material _spriteMaterial;

    private Transform _cachedExitGate;
    private readonly List<Rect> _blockedRects = new List<Rect>();
    private readonly List<BlockedEllipse> _blockedEllipses = new List<BlockedEllipse>();
    private bool _boundsBuilt;

    public int MapWidth => mapWidth;
    public int MapHeight => mapHeight;
    public Vector2 SpawnLocalPosition => GridToLocal(spawnGrid.x, spawnGrid.y);
    public Vector2 CenterLocalPosition => GridToLocal(mapWidth * 0.5f, mapHeight * 0.5f);

    public Vector2 ExitGateLocalPosition
    {
        get
        {
            if (_cachedExitGate == null)
                _cachedExitGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/Plains_To_City_Gate");
            if (_cachedExitGate != null)
                return new Vector2(_cachedExitGate.localPosition.x, _cachedExitGate.localPosition.y);
            return GridToLocal(entryGateGrid.x, entryGateGrid.y);
        }
    }

    public Vector2 GridToLocal(float gx, float gy)
    {
        float cx = gx - mapWidth * 0.5f;
        float cy = gy - mapHeight * 0.5f;
        float x = (cx - cy) * (tileStepX * 0.5f);
        float y = -(cx + cy) * (tileStepY * 0.5f);
        return new Vector2(x, y);
    }

    public Vector2 LocalToGrid(Vector2 localPos)
    {
        float cx = (localPos.x / (tileStepX * 0.5f) - localPos.y / (tileStepY * 0.5f)) * 0.5f;
        float cy = (-localPos.x / (tileStepX * 0.5f) - localPos.y / (tileStepY * 0.5f)) * 0.5f;
        return new Vector2(cx + mapWidth * 0.5f, cy + mapHeight * 0.5f);
    }

    private void Awake()
    {
        EnsureGenerated();
        _cachedExitGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/Plains_To_City_Gate");
        if (_cachedExitGate != null) GateArchSplit25D.Apply(_cachedExitGate.gameObject, sortScale);
        _boundsBuilt = false;
        EnsureBounds();
    }

    private void EnsureGenerated()
    {
        Transform gen = transform.Find(GeneratedContainerName);
        if (gen == null || gen.Find(LayoutVersionTag) == null)
        {
            BuildPlains();
        }
    }

    private void LoadExistingSprites()
    {
        FantasiaCityMap25D cityMap = FindAnyObjectByType<FantasiaCityMap25D>(FindObjectsInactive.Include);
        FantasiaForestMap25D forestMap = FindAnyObjectByType<FantasiaForestMap25D>(FindObjectsInactive.Include);

        Sprite gardenGrass0 = Resources.Load<Sprite>("FantasiaGarden/garden_grass_00");
        Sprite gardenGrass1 = Resources.Load<Sprite>("FantasiaGarden/garden_grass_01");
        Sprite gardenPath = Resources.Load<Sprite>("FantasiaGarden/garden_path_00");
        Sprite gardenWater = Resources.Load<Sprite>("FantasiaGarden/garden_water_00");
        Sprite gardenOak = Resources.Load<Sprite>("FantasiaGarden/garden_tree_oak");
        Sprite gardenBush = Resources.Load<Sprite>("FantasiaGarden/garden_bush_empty");
        Sprite gardenBerry = Resources.Load<Sprite>("FantasiaGarden/garden_bush_berry");
        Sprite gardenLantern = Resources.Load<Sprite>("FantasiaGarden/garden_lantern");

        _wallSW = Resources.Load<Sprite>("FantasiaCity/city_wall_sw");
        _wallBannerSW = Resources.Load<Sprite>("FantasiaCity/city_wall_banner_sw") ?? _wallSW;
        _towerSprite = Resources.Load<Sprite>("FantasiaCity/city_wall_tower");

        _grassA = gardenGrass0 ?? (cityMap != null ? cityMap.GrassSprite : null);
        _grassB = gardenGrass1 ?? (cityMap != null ? cityMap.GrassAltSprite : _grassA);
        _grassC = (forestMap != null && forestMap.GroundSprites != null && forestMap.GroundSprites.Length > 0)
            ? forestMap.GroundSprites[0]
            : _grassA;

        _pathTile = (cityMap != null && cityMap.DirtPathSprite != null) ? cityMap.DirtPathSprite : gardenPath;
        _cobbleTile = (cityMap != null && cityMap.CobbleSprite != null) ? cityMap.CobbleSprite : _pathTile;
        _waterTile = (forestMap != null && forestMap.WaterSprites != null && forestMap.WaterSprites.Length > 0)
            ? forestMap.WaterSprites[0]
            : gardenWater;

        _gateSprite = cityMap != null ? cityMap.GateSprite : null;
        _lampSprite = (cityMap != null && cityMap.LampSprite != null) ? cityMap.LampSprite : gardenLantern;

        if (forestMap != null && forestMap.DecorSprites != null && forestMap.DecorSprites.Length > 13)
        {
            _signSprite = forestMap.DecorSprites[10];
            _monumentSprite = forestMap.DecorSprites[13];
            _reedSprites = new[] { forestMap.DecorSprites[8], forestMap.DecorSprites[9] };
        }

        // Gather lush existing trees (oak/banyan/leafy/pine — no palm/banana for a classic open plain)
        var trees = new List<Sprite>();
        if (gardenOak != null) trees.Add(gardenOak);
        if (forestMap != null && forestMap.TreeSprites != null)
        {
            int[] picks = { 0, 1, 2, 6, 7 };
            for (int i = 0; i < picks.Length; i++)
            {
                if (picks[i] < forestMap.TreeSprites.Length && forestMap.TreeSprites[picks[i]] != null)
                    trees.Add(forestMap.TreeSprites[picks[i]]);
            }
        }
        if (cityMap != null && cityMap.TreeSprites != null)
        {
            for (int i = 0; i < cityMap.TreeSprites.Length; i++)
                if (cityMap.TreeSprites[i] != null) trees.Add(cityMap.TreeSprites[i]);
        }
        _treeSprites = trees.ToArray();

        // Rocks, boulders & fallen logs from Forest propSprites
        var rocks = new List<Sprite>();
        if (forestMap != null && forestMap.PropSprites != null)
        {
            for (int i = 0; i < forestMap.PropSprites.Length; i++)
                if (forestMap.PropSprites[i] != null) rocks.Add(forestMap.PropSprites[i]);
        }
        _rockSprites = rocks.ToArray();

        // Bushes
        var bushes = new List<Sprite>();
        if (gardenBush != null) bushes.Add(gardenBush);
        if (gardenBerry != null) bushes.Add(gardenBerry);
        if (forestMap != null && forestMap.DecorSprites != null && forestMap.DecorSprites.Length > 5 && forestMap.DecorSprites[5] != null)
            bushes.Add(forestMap.DecorSprites[5]);
        _bushSprites = bushes.ToArray();

        // Walkable wildflowers & grass tufts
        var flowers = new List<Sprite>();
        if (cityMap != null && cityMap.FlowerSprites != null)
        {
            for (int i = 0; i < cityMap.FlowerSprites.Length; i++)
                if (cityMap.FlowerSprites[i] != null) flowers.Add(cityMap.FlowerSprites[i]);
        }
        if (forestMap != null && forestMap.DecorSprites != null && forestMap.DecorSprites.Length > 7)
        {
            int[] fIdx = { 0, 1, 3, 4, 6, 7 };
            for (int i = 0; i < fIdx.Length; i++)
                if (fIdx[i] < forestMap.DecorSprites.Length && forestMap.DecorSprites[fIdx[i]] != null)
                    flowers.Add(forestMap.DecorSprites[fIdx[i]]);
        }
        _flowerSprites = flowers.ToArray();

        // Match sprite material if present on Forest or City
        if (cityMap != null)
        {
            SpriteRenderer sr = cityMap.GetComponentInChildren<SpriteRenderer>(true);
            if (sr != null) _spriteMaterial = sr.sharedMaterial;
        }
    }

    private static bool IsInPond(float gx, float gy, out PondDef hit, float margin = 0f)
    {
        for (int i = 0; i < OasisPonds.Length; i++)
        {
            PondDef pd = OasisPonds[i];
            float rx = pd.rx + margin;
            float ry = pd.ry + margin;
            float dx = (gx - pd.cx) / rx;
            float dy = (gy - pd.cy) / ry;
            if (dx * dx + dy * dy <= 1f)
            {
                hit = pd;
                return true;
            }
        }
        hit = default;
        return false;
    }

    public void BuildPlains()
    {
        LoadExistingSprites();

        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        if (_grassA == null)
        {
            Debug.LogWarning("[FantasiaGrandPlainsMap25D] Missing existing meadow sprites; cannot build plains.");
            return;
        }

        GameObject root = new GameObject(GeneratedContainerName);
        root.transform.SetParent(transform, false);

        GameObject tag = new GameObject(LayoutVersionTag);
        tag.transform.SetParent(root.transform, false);

        GameObject terrainGroup = new GameObject("Terrain");
        terrainGroup.transform.SetParent(root.transform, false);

        GameObject propsGroup = new GameObject("StructuresAndFlora");
        propsGroup.transform.SetParent(root.transform, false);

        System.Random rng = new System.Random(seed);
        int cx = mapWidth / 2;
        int cy = mapHeight / 2;

        // 1. Wide open 128x128 sunlit grassland terrain in isometric painter's order
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int startX = Mathf.Max(0, sum - (mapHeight - 1));
            int endX = Mathf.Min(mapWidth - 1, sum);
            for (int gx = startX; gx <= endX; gx++)
            {
                int gy = sum - gx;
                Vector2 pos = GridToLocal(gx, gy);
                int order = -20000 + sum * 2;

                bool inGateApron = gx >= 60 && gx <= 68 && gy >= 7 && gy <= 14;
                bool isMainRoadNS = Mathf.Abs(gx - cx) <= 2 && gy >= 10 && gy <= mapHeight - 8;
                bool isMainRoadEW = Mathf.Abs(gy - cy) <= 2 && gx >= 10 && gx <= mapWidth - 10;
                bool inCrossPlaza = Vector2.Distance(new Vector2(gx, gy), new Vector2(cx, cy)) <= 4.4f;
                bool inPond = IsInPond(gx, gy, out _);

                Sprite tile;
                if (inPond && _waterTile != null)
                {
                    tile = _waterTile;
                }
                else if (inGateApron && _cobbleTile != null)
                {
                    tile = _cobbleTile;
                }
                else if ((isMainRoadNS || isMainRoadEW || inCrossPlaza) && _pathTile != null)
                {
                    tile = _pathTile;
                }
                else
                {
                    // Gentle organic patches of sunlit grass shades
                    float wave = Mathf.Sin(gx * 0.14f) * Mathf.Cos(gy * 0.14f);
                    int r = rng.Next(100);
                    if (wave > 0.25f && _grassC != null && r < 55) tile = _grassC;
                    else if (r < 42 && _grassB != null) tile = _grassB;
                    else tile = _grassA;
                }

                CreateSpriteObject($"GP_{gx}_{gy}", terrainGroup.transform, tile, pos, 1f, order);
            }
        }

        // 2. Monumental NE Return Gate to Kinh thành Fantasia (faces SW inward across the plain)
        if (_gateSprite != null)
        {
            GameObject gateGo = CreateSpriteObject("Plains_To_City_Gate", propsGroup.transform, _gateSprite, GridToLocal(entryGateGrid.x, entryGateGrid.y), 1.08f, 0);
            SpriteRenderer gsr = gateGo.GetComponent<SpriteRenderer>();
            if (gsr != null) gsr.flipX = false; // city_gate_00.png natively faces SW into the plains
            GateArchSplit25D.Apply(gateGo, sortScale);
            _cachedExitGate = gateGo.transform;
        }

        // Short fortified curtain wall apron flanking the return gate (makes the city boundary feel grand)
        if (_wallSW != null)
        {
            int wIdx = 0;
            float[] wallXs = { 56.6f, 58.6f, 69.4f, 71.4f };
            for (int i = 0; i < wallXs.Length; i++)
            {
                Sprite ws = (i == 0 || i == 3) ? _wallBannerSW : _wallSW;
                CreateDepthSortedObject($"Plains_Wall_{wIdx++}", propsGroup.transform, ws, GridToLocal(wallXs[i], entryGateGrid.y), 1.0f);
            }
        }
        if (_towerSprite != null)
        {
            CreateDepthSortedObject("Plains_Tower_L", propsGroup.transform, _towerSprite, GridToLocal(60.6f, entryGateGrid.y), 1.02f);
            CreateDepthSortedObject("Plains_Tower_R", propsGroup.transform, _towerSprite, GridToLocal(67.4f, entryGateGrid.y), 1.02f);
            CreateDepthSortedObject("Plains_Tower_EndL", propsGroup.transform, _towerSprite, GridToLocal(55.0f, entryGateGrid.y), 0.96f);
            CreateDepthSortedObject("Plains_Tower_EndR", propsGroup.transform, _towerSprite, GridToLocal(73.0f, entryGateGrid.y), 0.96f);
        }

        // Trail lanterns & guide signposts along the entrance & crossroads
        if (_lampSprite != null)
        {
            Vector2[] lamps =
            {
                new Vector2(61.5f, 11.8f), new Vector2(66.5f, 11.8f),
                new Vector2(61.2f, 60.5f), new Vector2(66.8f, 60.5f),
                new Vector2(61.2f, 67.5f), new Vector2(66.8f, 67.5f),
            };
            for (int i = 0; i < lamps.Length; i++)
                CreateDepthSortedObject($"Plain_Lamp_{i + 1}", propsGroup.transform, _lampSprite, GridToLocal(lamps[i].x, lamps[i].y), 0.68f);
        }
        if (_signSprite != null)
        {
            CreateDepthSortedObject("Plain_Sign_Entry", propsGroup.transform, _signSprite, GridToLocal(67.2f, 14.5f), 0.74f);
            CreateDepthSortedObject("Plain_Sign_Center", propsGroup.transform, _signSprite, GridToLocal(67.2f, 61.5f), 0.74f);
        }
        if (_monumentSprite != null)
        {
            CreateDepthSortedObject("Plain_Monument_Center", propsGroup.transform, _monumentSprite, GridToLocal(60.5f, 60.5f), 0.92f);
        }

        // 3. Reeds & mossy stones ringing the 3 scenic oasis ponds
        if (_reedSprites != null && _reedSprites.Length > 0)
        {
            for (int p = 0; p < OasisPonds.Length; p++)
            {
                PondDef pd = OasisPonds[p];
                int reedCount = 12;
                for (int r = 0; r < reedCount; r++)
                {
                    float ang = (r / (float)reedCount) * Mathf.PI * 2f + (float)rng.NextDouble() * 0.25f;
                    float rx = pd.cx + Mathf.Cos(ang) * (pd.rx + 0.55f);
                    float ry = pd.cy + Mathf.Sin(ang) * (pd.ry + 0.55f);
                    Sprite rsp = _reedSprites[r % _reedSprites.Length];
                    if (rsp != null)
                        CreateDepthSortedObject($"Pond_Reed_{p}_{r}", propsGroup.transform, rsp, GridToLocal(rx, ry), 0.62f + (float)rng.NextDouble() * 0.18f);
                }
            }
        }

        // 4. Natural dense treeline border framing the massive 128x128 plain (open around NE city wall)
        if (_treeSprites != null && _treeSprites.Length > 0)
        {
            for (int gx = 1; gx < mapWidth - 1; gx += 2)
            {
                for (int gy = 1; gy < mapHeight - 1; gy += 2)
                {
                    bool onBorder = gx <= 4 || gx >= mapWidth - 5 || gy <= 4 || gy >= mapHeight - 5;
                    if (!onBorder) continue;
                    if (gx >= 52 && gx <= 76 && gy <= 11) continue; // Keep NE City Gate wall apron clear

                    float jx = (float)(rng.NextDouble() - 0.5) * 0.7f;
                    float jy = (float)(rng.NextDouble() - 0.5) * 0.7f;
                    Sprite tsp = _treeSprites[rng.Next(_treeSprites.Length)];
                    CreateDepthSortedObject($"BorderTree_{gx}_{gy}", propsGroup.transform, tsp, GridToLocal(gx + jx, gy + jy), 0.85f + (float)rng.NextDouble() * 0.35f);
                }
            }
        }

        // 5. Sparse interior props keeping ~90% of the plain wide open for future monster hunts!
        for (int gx = 8; gx < mapWidth - 8; gx += 5)
        {
            for (int gy = 14; gy < mapHeight - 8; gy += 5)
            {
                // Keep highways, central plaza, entry apron & ponds completely clear
                if (Mathf.Abs(gx - cx) <= 6 || Mathf.Abs(gy - cy) <= 6) continue;
                if (gx >= 54 && gx <= 74 && gy <= 19) continue;
                if (IsInPond(gx, gy, out _, margin: 2.2f)) continue;

                float jx = (float)(rng.NextDouble() - 0.5) * 2.2f;
                float jy = (float)(rng.NextDouble() - 0.5) * 2.2f;
                float tx = gx + jx;
                float ty = gy + jy;
                int roll = rng.Next(100);

                if (roll < 7 && _treeSprites != null && _treeSprites.Length > 0)
                {
                    CreateDepthSortedObject($"Plain_Oak_{gx}_{gy}", propsGroup.transform, _treeSprites[rng.Next(_treeSprites.Length)], GridToLocal(tx, ty), 0.84f + (float)rng.NextDouble() * 0.30f);
                }
                else if (roll >= 7 && roll < 13 && _rockSprites != null && _rockSprites.Length > 0)
                {
                    CreateDepthSortedObject($"Prop_Rock_{gx}_{gy}", propsGroup.transform, _rockSprites[rng.Next(_rockSprites.Length)], GridToLocal(tx, ty), 0.72f + (float)rng.NextDouble() * 0.28f);
                }
                else if (roll >= 13 && roll < 22 && _bushSprites != null && _bushSprites.Length > 0)
                {
                    CreateDepthSortedObject($"Plain_Bush_{gx}_{gy}", propsGroup.transform, _bushSprites[rng.Next(_bushSprites.Length)], GridToLocal(tx, ty), 0.66f + (float)rng.NextDouble() * 0.22f);
                }
                else if (roll >= 22 && roll < 58 && _flowerSprites != null && _flowerSprites.Length > 0)
                {
                    CreateDepthSortedObject($"Flower_{gx}_{gy}", propsGroup.transform, _flowerSprites[rng.Next(_flowerSprites.Length)], GridToLocal(tx, ty), 0.54f + (float)rng.NextDouble() * 0.24f);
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
        _blockedEllipses.Clear();

        // Flanking NE return-gate fortress wings (leave central gate archway gx 61..67 open!)
        _blockedRects.Add(new Rect(53.8f, 6.2f, 7.6f, 3.0f));
        _blockedRects.Add(new Rect(66.6f, 6.2f, 7.6f, 3.0f));

        List<Vector2> protectedPts = new List<Vector2>
        {
            SpawnLocalPosition,
            ExitGateLocalPosition,
            CenterLocalPosition
        };

        Transform container = transform.Find(GeneratedContainerName + "/StructuresAndFlora");
        if (container != null)
        {
            for (int i = 0; i < container.childCount; i++)
            {
                Transform ch = container.GetChild(i);
                string n = ch.name;
                Vector2 p = new Vector2(ch.localPosition.x, ch.localPosition.y);
                float s = Mathf.Max(0.3f, Mathf.Abs(ch.localScale.x));

                if (n.StartsWith("Plain_Oak_") || n.StartsWith("BorderTree_"))
                    TryAddEllipse(p + new Vector2(0f, 0.05f * s), 0.34f * s, 0.18f * s, protectedPts);
                else if (n.StartsWith("Prop_Rock_"))
                    TryAddEllipse(p + new Vector2(0f, 0.05f * s), 0.36f * s, 0.19f * s, protectedPts);
                else if (n.StartsWith("Plain_Bush_"))
                    TryAddEllipse(p + new Vector2(0f, 0.04f * s), 0.30f * s, 0.16f * s, protectedPts);
                else if (n.StartsWith("Plain_Lamp_"))
                    TryAddEllipse(p + new Vector2(0f, 0.03f * s), 0.20f * s, 0.11f * s, protectedPts);
                else if (n.StartsWith("Plain_Sign_"))
                    TryAddEllipse(p + new Vector2(0f, 0.02f * s), 0.16f * s, 0.10f * s, protectedPts);
                else if (n == "Plain_Monument_Center")
                    TryAddEllipse(p + new Vector2(0f, 0.04f * s), 0.26f * s, 0.14f * s, protectedPts);
            }
        }

        _boundsBuilt = true;
    }

    private void TryAddEllipse(Vector2 center, float rx, float ry, List<Vector2> protectedPts)
    {
        float padRx = rx + 0.15f;
        float padRy = ry + 0.10f;
        for (int i = 0; i < protectedPts.Count; i++)
        {
            Vector2 pt = protectedPts[i];
            float dx = (pt.x - center.x) / padRx;
            float dy = (pt.y - center.y) / padRy;
            if (dx * dx + dy * dy <= 1f) return;
        }
        _blockedEllipses.Add(new BlockedEllipse { center = center, rx = rx, ry = ry });
    }

    public bool IsWalkableLocal(Vector2 localPos)
    {
        EnsureBounds();
        Vector2 g = LocalToGrid(localPos);
        bool inGateCorridor = Mathf.Abs(g.x - entryGateGrid.x) <= 2.6f && g.y <= 14f;
        float minY = inGateCorridor ? 7.0f : 9.0f;
        if (g.x < 5.0f || g.x > mapWidth - 5.0f || g.y < minY || g.y > mapHeight - 5.0f)
            return false;
        if (IsInPond(g.x, g.y, out _, margin: -0.2f))
            return false;
        for (int i = 0; i < _blockedRects.Count; i++)
            if (_blockedRects[i].Contains(g)) return false;
        for (int i = 0; i < _blockedEllipses.Count; i++)
            if (_blockedEllipses[i].Contains(localPos)) return false;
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

    private GameObject CreateSpriteObject(string objName, Transform parent, Sprite sprite, Vector2 localPos, float scale, int sortingOrder)
    {
        GameObject go = new GameObject(objName);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);
        go.transform.localScale = Vector3.one * scale;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        if (_spriteMaterial != null) sr.sharedMaterial = _spriteMaterial;
        sr.sortingOrder = sortingOrder;
        return go;
    }

    private GameObject CreateDepthSortedObject(string objName, Transform parent, Sprite sprite, Vector2 localPos, float scale)
    {
        int order = -Mathf.RoundToInt(localPos.y * sortScale);
        return CreateSpriteObject(objName, parent, sprite, localPos, scale, order);
    }
}
