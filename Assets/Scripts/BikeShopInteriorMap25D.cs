using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds a spacious 20x13 modern 2:1 isometric Motorbike Repair Shop interior:
/// roll-up garage shutter entrance, reception & spare-parts counter,
/// twin hydraulic bike lifts holding a Cruiser & Cub scooter, mechanic workbench,
/// tool chest, tire stacks, air compressor, oil drums, and parts warehouse corner.
/// </summary>
[DisallowMultipleComponent]
public class BikeShopInteriorMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Map Size (Isometric Grid)")]
    [SerializeField, Min(16)] private int mapWidth = 20;
    [SerializeField, Min(10)] private int mapHeight = 13;
    [SerializeField] private float tileStepX = 1.26f;
    [SerializeField] private float tileStepY = 0.63f;
    [SerializeField] private float sortScale = 100f;

    [Header("Material")]
    [SerializeField] private Material spriteMaterial;

    [Header("Floors")]
    [SerializeField] private Sprite floorConcrete;
    [SerializeField] private Sprite floorBay;
    [SerializeField] private Sprite floorWarning;

    [Header("Walls")]
    [SerializeField] private Sprite wallPlainSE;
    [SerializeField] private Sprite wallPlainSW;
    [SerializeField] private Sprite wallWindowSE;
    [SerializeField] private Sprite wallLowSE;
    [SerializeField] private Sprite wallLowSW;
    [SerializeField] private Sprite wallAcSW;
    [SerializeField] private Sprite wallAcSE;
    [SerializeField] private Sprite shutterDoorSE;

    [Header("Garage Props & Equipment")]
    [SerializeField] private Sprite propDoormat;
    [SerializeField] private Sprite propSinkMirror;
    [SerializeField] private Sprite propWaterDispenser;
    [SerializeField] private Sprite propCounter;
    [SerializeField] private Sprite propWaitingBench;
    [SerializeField] private Sprite propPartsShelf;
    [SerializeField] private Sprite propLiftCruiser;
    [SerializeField] private Sprite propLiftScooter;
    [SerializeField] private Sprite propToolChest;
    [SerializeField] private Sprite propTireStack;
    [SerializeField] private Sprite propOilDrums;
    [SerializeField] private Sprite propCompressor;
    [SerializeField] private Sprite propWorkbench;
    [SerializeField] private Sprite propSignWrench;

    private const string GeneratedContainerName = "GeneratedBikeShop";

    private readonly List<TileMapLiveSync25D.GridRect> _obstacles = new List<TileMapLiveSync25D.GridRect>();
    private readonly List<TileMapLiveSync25D.WallSegment> _wallSegments = new List<TileMapLiveSync25D.WallSegment>();
    private bool _collisionBuilt;

    // Anchors (single source of truth)
    public Vector2 ExitDoorTriggerLocal => GridToLocal(0.15f, 8.5f);
    public Vector2 ExitDoorSpawnLocal => GridToLocal(1.30f, 8.6f);
    public Vector2 ClerkNpcLocal => GridToLocal(3.2f, 9.8f);
    public Vector2 MechanicNpcLocal => GridToLocal(6.0f, 3.8f);

    private void Awake()
    {
        EnsureSeamlessWallsAndDoor();
        RefreshCollisionFromScene(true);
    }

    private static Sprite LoadFixedWallSprite(string resourceName, Vector2 pivot)
    {
        Texture2D tex = Resources.Load<Texture2D>($"BikeShop/{resourceName}");
        if (tex == null) return null;
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        Sprite s = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), pivot, 100f, 0, SpriteMeshType.FullRect);
        s.name = resourceName;
        return s;
    }

    /// <summary>
    /// Fixes the broken NW wall gap, misaligned AC walls, and shutter door sprite inside
    /// GeneratedBikeShop/Walls + aligns the entrance mat to gy=8.5 directly at runtime.
    /// </summary>
    private void EnsureSeamlessWallsAndDoor()
    {
        Sprite fixedShutter = LoadFixedWallSprite("bikeshop_shutter_door_se", new Vector2(0.541f, 0.1493f));
        Sprite fixedAcSE = LoadFixedWallSprite("bikeshop_wall_ac_se", new Vector2(0.541f, 0.1493f));
        Sprite fixedAcSW = LoadFixedWallSprite("bikeshop_wall_ac_sw", new Vector2(0.4535f, 0.1486f));

        Transform decor = transform.Find(GeneratedContainerName + "/FloorDecor");
        if (decor != null)
        {
            Transform mat = decor.Find("Mat_Entrance");
            if (mat != null)
            {
                Vector2 mp = GridToLocal(0.35f, 8.5f);
                mat.localPosition = new Vector3(mp.x, mp.y, 0f);
            }
        }

        Transform walls = transform.Find(GeneratedContainerName + "/Walls");
        if (walls == null) return;

        void SetWall(string name, Sprite spr, float gx, float gy, int bias)
        {
            Transform t = walls.Find(name);
            if (t == null)
            {
                PlaceWall(name, walls, spr, gx, gy, bias);
                return;
            }
            Vector2 pos = GridToLocal(gx, gy);
            t.localPosition = new Vector3(pos.x, pos.y, 0f);
            t.localScale = Vector3.one;
            SpriteRenderer sr = t.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                if (spr != null) sr.sprite = spr;
                sr.sortingOrder = -Mathf.RoundToInt(pos.y * sortScale) + bias;
            }
        }

        // Seamless NW wall (gx = -0.5, continuous gy = -0.5 .. 12.5 with ZERO gap!)
        SetWall("Wall_L_0", wallPlainSE, -0.5f, 0.5f, -24);
        SetWall("Wall_L_1", wallPlainSE, -0.5f, 2.5f, -24);
        SetWall("Wall_L_AC", fixedAcSE != null ? fixedAcSE : wallPlainSE, -0.5f, 4.5f, -24);
        SetWall("Wall_L_Win", wallWindowSE != null ? wallWindowSE : wallPlainSE, -0.5f, 6.5f, -24);
        SetWall("Door_Exit_Street", fixedShutter != null ? fixedShutter : shutterDoorSE, -0.5f, 8.5f, -24);
        SetWall("Wall_L_5", wallPlainSE, -0.5f, 10.5f, -24);
        SetWall("Wall_L_6", wallPlainSE, -0.5f, 11.5f, -28);

        // Align NE wall AC panel cleanly with matching baseboard & height
        SetWall("Wall_R_10", fixedAcSW != null ? fixedAcSW : wallPlainSW, 10.5f, -0.5f, -24);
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

    public void BuildBikeShop()
    {
        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        if (floorConcrete == null) return;

        GameObject root = new GameObject(GeneratedContainerName);
        root.transform.SetParent(transform, false);
        Transform terrain = new GameObject("Terrain").transform; terrain.SetParent(root.transform, false);
        Transform decor = new GameObject("FloorDecor").transform; decor.SetParent(root.transform, false);
        Transform walls = new GameObject("Walls").transform; walls.SetParent(root.transform, false);
        Transform props = new GameObject("Props").transform; props.SetParent(root.transform, false);

        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int sx = Mathf.Max(0, sum - (mapHeight - 1));
            int ex = Mathf.Min(mapWidth - 1, sum);
            for (int gx = sx; gx <= ex; gx++)
            {
                int gy = sum - gx;
                Sprite s;
                bool inBay1 = (gx >= 6 && gx <= 9 && gy >= 2 && gy <= 5);
                bool inBay2 = (gx >= 10 && gx <= 13 && gy >= 2 && gy <= 5);
                bool bayBorder = (gx >= 6 && gx <= 13 && gy == 6);
                if ((inBay1 || inBay2) && floorBay != null)
                    s = ((gx + gy) % 2 == 0) ? floorBay : floorConcrete;
                else if (bayBorder && floorWarning != null)
                    s = floorWarning;
                else
                    s = floorConcrete;
                CreateSprite($"T_{gx}_{gy}", terrain, s, GridToLocal(gx, gy), 1f, -20000 + sum * 2, false);
            }
        }

        CreateSprite("Mat_Entrance", decor, propDoormat, GridToLocal(0.35f, 8.5f), 0.95f, -14995, false);

        Sprite fixedShutter = LoadFixedWallSprite("bikeshop_shutter_door_se", new Vector2(0.541f, 0.1493f)) ?? shutterDoorSE;
        Sprite fixedAcSE = LoadFixedWallSprite("bikeshop_wall_ac_se", new Vector2(0.541f, 0.1493f)) ?? wallPlainSE;
        Sprite fixedAcSW = LoadFixedWallSprite("bikeshop_wall_ac_sw", new Vector2(0.4535f, 0.1486f)) ?? wallPlainSW;

        // Back-left NW wall (gx = -0.5, seamless continuous gy = -0.5 .. 12.5)
        PlaceWall("Wall_L_0", walls, wallPlainSE, -0.5f, 0.5f, -24);
        PlaceWall("Wall_L_1", walls, wallPlainSE, -0.5f, 2.5f, -24);
        PlaceWall("Wall_L_AC", walls, fixedAcSE, -0.5f, 4.5f, -24);
        PlaceWall("Wall_L_Win", walls, wallWindowSE != null ? wallWindowSE : wallPlainSE, -0.5f, 6.5f, -24);
        PlaceWall("Door_Exit_Street", walls, fixedShutter, -0.5f, 8.5f, -24);
        PlaceWall("Wall_L_5", walls, wallPlainSE, -0.5f, 10.5f, -24);
        PlaceWall("Wall_L_6", walls, wallPlainSE, -0.5f, 11.5f, -28);

        // Back-right NE wall (gy = -0.5)
        for (int gx = 0; gx < 20; gx += 2)
        {
            Sprite ws = (gx == 10 && fixedAcSW != null) ? fixedAcSW : wallPlainSW;
            PlaceWall($"Wall_R_{gx}", walls, ws, gx + 0.5f, -0.5f, -24);
        }

        // Illuminated wall-mounted wrench signs
        if (propSignWrench != null)
        {
            PlaceWallDecor("WrenchSign_1", walls, propSignWrench, 7.5f, -0.45f, new Vector2(0f, 1.15f), 0.85f, 220);
            PlaceWallDecor("WrenchSign_2", walls, propSignWrench, 15.5f, -0.45f, new Vector2(0f, 1.15f), 0.82f, 220);
        }

        // Low divider separating parts warehouse (gx = 14.5, wide doorway gy = 4.5..7.5)
        if (wallLowSE != null)
        {
            PlaceWall("Div_Wh_0", walls, wallLowSE, 14.5f, 0.5f, -5);
            PlaceWall("Div_Wh_1", walls, wallLowSE, 14.5f, 2.5f, -5);
            PlaceWall("Div_Wh_2", walls, wallLowSE, 14.5f, 8.5f, -5);
            PlaceWall("Div_Wh_3", walls, wallLowSE, 14.5f, 10.5f, -5);
        }

        // === ZONE 1: RECEPTION & WAITING AREA (SW) ===
        PlaceProp("PartsCounter", props, propCounter, 3.2f, 8.6f, 0.98f, false);
        PlaceProp("WaterDispenser", props, propWaterDispenser, 5.1f, 7.8f, 0.94f, false);
        PlaceProp("WaitingBench_1", props, propWaitingBench, 3.2f, 11.4f, 0.96f, false);
        PlaceProp("WaitingBench_2", props, propWaitingBench, 6.8f, 11.4f, 0.96f, false);
        PlaceProp("TireStack_Lobby", props, propTireStack, 1.0f, 11.4f, 0.92f, false);

        // === ZONE 2: REPAIR BAYS & MECHANIC BENCH (NW & Center) ===
        PlaceProp("Workbench_1", props, propWorkbench, 2.5f, 1.4f, 0.98f, false);
        PlaceProp("ToolChest_1", props, propToolChest, 4.4f, 1.2f, 0.96f, false);
        PlaceProp("Compressor", props, propCompressor, 1.1f, 3.5f, 0.96f, false);
        PlaceProp("OilDrums_Bay", props, propOilDrums, 1.2f, 5.4f, 0.95f, false);

        // Twin hydraulic motorbike lifts!
        PlaceProp("Lift_Cruiser", props, propLiftCruiser, 7.8f, 3.4f, 1.02f, false);
        PlaceProp("Lift_Scooter", props, propLiftScooter, 11.8f, 3.4f, 1.02f, false);
        PlaceProp("ToolChest_2", props, propToolChest, 9.8f, 1.5f, 0.95f, false);
        PlaceProp("TireStack_Bay", props, propTireStack, 13.0f, 1.2f, 0.95f, false);

        // Spare parts display corner facing front aisle
        PlaceProp("PartsShelf_Mid", props, propPartsShelf, 10.6f, 10.6f, 0.96f, false);
        PlaceProp("TireStack_Mid", props, propTireStack, 12.6f, 10.8f, 0.95f, false);

        // === ZONE 3: SPARE PARTS WAREHOUSE & WASH CORNER (East) ===
        PlaceProp("PartsShelf_1", props, propPartsShelf, 16.4f, 1.2f, 0.98f, false);
        PlaceProp("PartsShelf_2", props, propPartsShelf, 18.4f, 1.2f, 0.98f, false);
        PlaceProp("OilDrums_Wh", props, propOilDrums, 18.2f, 4.6f, 0.98f, false);
        PlaceProp("TireStack_Wh", props, propTireStack, 16.2f, 9.6f, 0.98f, false);
        PlaceProp("ShopSink", props, propSinkMirror, 18.4f, 10.8f, 0.92f, false);

        RefreshCollisionFromScene(true);
    }

    public void RefreshCollisionFromScene(bool syncVisuals = true)
    {
        _obstacles.Clear();
        _wallSegments.Clear();

        Transform propsRoot = transform.Find(GeneratedContainerName + "/Props");
        Transform wallsRoot = transform.Find(GeneratedContainerName + "/Walls");

        bool syncedProps = TileMapLiveSync25D.CollectLiveProps(
            propsRoot, LocalToGrid, ResolvePropSpec, _obstacles, sortScale, syncVisuals);

        if (wallsRoot != null)
        {
            TileMapLiveSync25D.CollectLiveWalls(
                wallsRoot, LocalToGrid, ResolveWallSpec, _wallSegments, sortScale, syncVisuals);
        }

        if (!syncedProps)
        {
            AddFallbackObstacles();
        }
        _collisionBuilt = true;
    }

    private void EnsureCollisionTable()
    {
        if (_collisionBuilt) return;
        RefreshCollisionFromScene(true);
    }

    private static TileMapLiveSync25D.PropSpec ResolvePropSpec(string baseName)
    {
        if (baseName.StartsWith("PartsCounter")) return TileMapLiveSync25D.PropSpec.Solid(0.82f, 0.62f, 0.98f);
        if (baseName.StartsWith("Lift_")) return TileMapLiveSync25D.PropSpec.Solid(0.92f, 0.92f, 1.02f);
        if (baseName.StartsWith("Workbench")) return TileMapLiveSync25D.PropSpec.Solid(0.90f, 0.64f, 0.98f);
        if (baseName.StartsWith("ToolChest")) return TileMapLiveSync25D.PropSpec.Solid(0.48f, 0.48f, 0.96f);
        if (baseName.StartsWith("Compressor")) return TileMapLiveSync25D.PropSpec.Solid(0.52f, 0.46f, 0.96f);
        if (baseName.StartsWith("OilDrums")) return TileMapLiveSync25D.PropSpec.Solid(0.52f, 0.46f, 0.96f);
        if (baseName.StartsWith("TireStack")) return TileMapLiveSync25D.PropSpec.Solid(0.48f, 0.46f, 0.95f);
        if (baseName.StartsWith("PartsShelf")) return TileMapLiveSync25D.PropSpec.Solid(0.68f, 0.50f, 0.98f);
        if (baseName.StartsWith("WaitingBench")) return TileMapLiveSync25D.PropSpec.Solid(0.72f, 0.44f, 0.96f);
        if (baseName.StartsWith("WaterDispenser")) return TileMapLiveSync25D.PropSpec.Solid(0.42f, 0.44f, 0.94f);
        if (baseName.StartsWith("ShopSink")) return TileMapLiveSync25D.PropSpec.Solid(0.44f, 0.44f, 0.92f);
        return TileMapLiveSync25D.PropSpec.Solid(0.45f, 0.45f, 0.94f);
    }

    private static TileMapLiveSync25D.WallSpec ResolveWallSpec(string baseName)
    {
        if (baseName.StartsWith("Div_Wh_")) return TileMapLiveSync25D.WallSpec.Interior(true, 0.95f, -5, true);
        if (baseName.StartsWith("WrenchSign_")) return TileMapLiveSync25D.WallSpec.Ignore(true, 220);
        if (baseName == "Wall_L_6")
            return TileMapLiveSync25D.WallSpec.Ignore(true, -28);
        if (baseName.StartsWith("Wall_") || baseName.StartsWith("Door_"))
            return TileMapLiveSync25D.WallSpec.Ignore(true, -24);
        return TileMapLiveSync25D.WallSpec.Ignore(false);
    }

    private void AddFallbackObstacles()
    {
        _obstacles.Add(new TileMapLiveSync25D.GridRect(2.35f, 4.05f, 7.95f, 9.25f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(6.85f, 8.75f, 2.45f, 4.35f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(10.85f, 12.75f, 2.45f, 4.35f));
    }

    public bool IsWalkableLocal(Vector2 localPos)
    {
        EnsureCollisionTable();
        Vector2 g = LocalToGrid(localPos);
        if (g.x < -0.1f || g.x > mapWidth - 0.85f || g.y < -0.05f || g.y > mapHeight - 0.75f)
            return false;
        for (int i = 0; i < _obstacles.Count; i++)
            if (_obstacles[i].Contains(g.x, g.y)) return false;
        return true;
    }

    public Vector2 ClampMove(Vector2 currentLocal, Vector2 deltaLocal)
    {
        Vector2 tgt = currentLocal + deltaLocal;
        if (CanStep(currentLocal, tgt)) return tgt;
        Vector2 sx = new Vector2(currentLocal.x + deltaLocal.x, currentLocal.y);
        if (CanStep(currentLocal, sx)) return sx;
        Vector2 sy = new Vector2(currentLocal.x, currentLocal.y + deltaLocal.y);
        if (CanStep(currentLocal, sy)) return sy;
        return currentLocal;
    }

    private bool CanStep(Vector2 fromL, Vector2 toL)
    {
        if (!IsWalkableLocal(toL)) return false;
        Vector2 a = LocalToGrid(fromL);
        Vector2 b = LocalToGrid(toL);
        if (_wallSegments.Count > 0)
            return !TileMapLiveSync25D.AnyWallBlocks(_wallSegments, a, b);

        if ((a.x < 14.5f && b.x >= 14.5f) || (a.x >= 14.5f && b.x < 14.5f))
        {
            float cy = LerpC(a.y, b.y, a.x, b.x, 14.5f);
            if (cy < 4.55f || cy > 7.45f) return false;
        }
        return true;
    }

    private static float LerpC(float u0, float u1, float v0, float v1, float line)
    {
        float d = v1 - v0;
        return Mathf.Abs(d) < 0.0001f ? 0.5f * (u0 + u1) : Mathf.Lerp(u0, u1, Mathf.Clamp01((line - v0) / d));
    }

    private void PlaceWall(string n, Transform p, Sprite s, float gx, float gy, int bias)
    {
        Vector2 pos = GridToLocal(gx, gy);
        CreateSprite(n, p, s, pos, 1f, -Mathf.RoundToInt(pos.y * sortScale) + bias, false);
    }

    private void PlaceWallDecor(string n, Transform p, Sprite s, float gx, float gy, Vector2 offset, float sc, int bias)
    {
        Vector2 basePos = GridToLocal(gx, gy);
        CreateSprite(n, p, s, basePos + offset, sc, -Mathf.RoundToInt(basePos.y * sortScale) + bias, false);
    }

    private void PlaceProp(string n, Transform p, Sprite s, float gx, float gy, float sc, bool fx)
    {
        Vector2 pos = GridToLocal(gx, gy);
        CreateSprite(n, p, s, pos, sc, -Mathf.RoundToInt(pos.y * sortScale), fx);
    }

    private void CreateSprite(string n, Transform p, Sprite s, Vector2 pos, float sc, int order, bool fx)
    {
        if (s == null) return;
        GameObject go = new GameObject(n);
        go.transform.SetParent(p, false);
        go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        go.transform.localScale = Vector3.one * sc;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
        sr.sortingOrder = order;
        sr.flipX = fx;
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        RefreshCollisionFromScene(false);
        TileMapLiveSync25D.DrawCollisionGizmos(transform, GridToLocal, _obstacles, _wallSegments);
    }
#endif
}
