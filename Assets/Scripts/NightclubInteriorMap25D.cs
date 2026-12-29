using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds a vibrant 22x14 2:1 isometric Nightclub & Cocktail Bar interior:
/// glowing LED magenta-cyan disco dancefloor, DJ Booth & speaker towers,
/// cocktail bar counter with backlit bottle display & bar stools,
/// plush purple VIP lounge booths with champagne tables, and dark-glass VIP entrance.
/// </summary>
[DisallowMultipleComponent]
public class NightclubInteriorMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Map Size (Isometric Grid)")]
    [SerializeField, Min(16)] private int mapWidth = 22;
    [SerializeField, Min(10)] private int mapHeight = 14;
    [SerializeField] private float tileStepX = 1.26f;
    [SerializeField] private float tileStepY = 0.63f;
    [SerializeField] private float sortScale = 100f;

    [Header("Material")]
    [SerializeField] private Material spriteMaterial;

    [Header("Floors")]
    [SerializeField] private Sprite floorDark;
    [SerializeField] private Sprite floorPink;
    [SerializeField] private Sprite floorCyan;
    [SerializeField] private Sprite floorVip;

    [Header("Walls")]
    [SerializeField] private Sprite wallPlainSE;
    [SerializeField] private Sprite wallPlainSW;
    [SerializeField] private Sprite wallLowSE;
    [SerializeField] private Sprite wallLowSW;
    [SerializeField] private Sprite clubDoorSE;

    [Header("Club Props")]
    [SerializeField] private Sprite propDoormat;
    [SerializeField] private Sprite propSinkMirror;
    [SerializeField] private Sprite propPlant;
    [SerializeField] private Sprite propBarCounter;
    [SerializeField] private Sprite propDjBooth;
    [SerializeField] private Sprite propSpeakerTower;
    [SerializeField] private Sprite propVipSofa;
    [SerializeField] private Sprite propVipTable;
    [SerializeField] private Sprite propBarStool;
    [SerializeField] private Sprite propBottleShelf;
    [SerializeField] private Sprite propNeonSign;

    private const string GeneratedContainerName = "GeneratedNightclub";

    private readonly List<TileMapLiveSync25D.GridRect> _obstacles = new List<TileMapLiveSync25D.GridRect>();
    private readonly List<TileMapLiveSync25D.WallSegment> _wallSegments = new List<TileMapLiveSync25D.WallSegment>();
    private bool _collisionBuilt;

    public Vector2 ExitDoorTriggerLocal => GridToLocal(0.15f, 10.5f);
    public Vector2 ExitDoorSpawnLocal => GridToLocal(1.30f, 10.6f);
    public Vector2 BartenderNpcLocal => GridToLocal(3.0f, 3.8f);
    public Vector2 DjNpcLocal => GridToLocal(11.0f, 2.3f);

    private void Awake() => RefreshCollisionFromScene(true);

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

    public void BuildNightclub()
    {
        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        if (floorDark == null) return;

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
                bool isDancefloor = gx >= 7 && gx <= 14 && gy >= 4 && gy <= 10;
                bool isVip = gx >= 16 || (gx >= 0 && gx <= 4 && gy >= 9 && gy <= 11);
                Sprite s;
                if (isDancefloor && floorPink != null && floorCyan != null)
                    s = ((gx + gy) % 2 == 0) ? floorPink : floorCyan;
                else if (isVip && floorVip != null)
                    s = floorVip;
                else
                    s = floorDark;
                CreateSprite($"T_{gx}_{gy}", terrain, s, GridToLocal(gx, gy), 1f, -20000 + sum * 2, false);
            }
        }

        CreateSprite("Mat_Entrance", decor, propDoormat, GridToLocal(0.35f, 10.5f), 0.95f, -14995, false);

        // Dark moody perimeter walls tinted slightly indigo for club atmosphere
        for (int gy = 0; gy < 14; gy += 2)
        {
            Sprite ws = (gy == 10) ? clubDoorSE : wallPlainSE;
            GameObject w = CreateSprite($"Wall_L_{gy}", walls, ws, GridToLocal(-0.5f, gy + 0.5f), 1f, -Mathf.RoundToInt(GridToLocal(-0.5f, gy + 0.5f).y * sortScale) - 24, false);
            if (gy != 10 && w != null) w.GetComponent<SpriteRenderer>().color = new Color(0.55f, 0.45f, 0.72f, 1f);
        }
        for (int gx = 0; gx < 22; gx += 2)
        {
            GameObject w = CreateSprite($"Wall_R_{gx}", walls, wallPlainSW, GridToLocal(gx + 0.5f, -0.5f), 1f, -Mathf.RoundToInt(GridToLocal(gx + 0.5f, -0.5f).y * sortScale) - 24, false);
            if (w != null) w.GetComponent<SpriteRenderer>().color = new Color(0.52f, 0.42f, 0.70f, 1f);
        }

        // Neon wall signs & backlit liquor display shelf
        if (propNeonSign != null)
        {
            PlaceWallDecor("NeonSign_1", walls, propNeonSign, 10.5f, -0.45f, new Vector2(0f, 1.25f), 0.95f, 220);
            PlaceWallDecor("NeonSign_2", walls, propNeonSign, 18.5f, -0.45f, new Vector2(0f, 1.25f), 0.85f, 220);
        }
        if (propBottleShelf != null)
        {
            PlaceWallDecor("BottleShelf_1", walls, propBottleShelf, 2.2f, -0.45f, new Vector2(0f, 0.85f), 0.92f, 200);
            PlaceWallDecor("BottleShelf_2", walls, propBottleShelf, 4.6f, -0.45f, new Vector2(0f, 0.85f), 0.92f, 200);
        }

        // Low VIP divider (gx = 15.5, open doorway gy = 5.5..8.5)
        if (wallLowSE != null)
        {
            PlaceWall("Div_Vip_0", walls, wallLowSE, 15.5f, 0.5f, -5);
            PlaceWall("Div_Vip_1", walls, wallLowSE, 15.5f, 2.5f, -5);
            PlaceWall("Div_Vip_2", walls, wallLowSE, 15.5f, 9.5f, -5);
            PlaceWall("Div_Vip_3", walls, wallLowSE, 15.5f, 11.5f, -5);
        }

        // === ZONE 1: DJ BOOTH & SPEAKERS (North-Center) ===
        PlaceProp("DJBooth", props, propDjBooth, 11.0f, 1.9f, 1.04f, false);
        PlaceProp("Speaker_L", props, propSpeakerTower, 7.6f, 1.4f, 1.04f, false);
        PlaceProp("Speaker_R", props, propSpeakerTower, 14.2f, 1.4f, 1.04f, true);
        PlaceProp("Speaker_SW", props, propSpeakerTower, 6.6f, 12.2f, 0.96f, false);

        // === ZONE 2: COCKTAIL BAR COUNTER (NW) ===
        PlaceProp("BarCounter", props, propBarCounter, 3.0f, 2.9f, 1.08f, false);
        PlaceProp("BarStool_1", props, propBarStool, 1.8f, 4.4f, 0.92f, false);
        PlaceProp("BarStool_2", props, propBarStool, 3.0f, 4.4f, 0.92f, false);
        PlaceProp("BarStool_3", props, propBarStool, 4.2f, 4.4f, 0.92f, false);
        PlaceProp("BarStool_4", props, propBarStool, 5.2f, 3.6f, 0.92f, false);

        // === ZONE 3: VIP ENTRANCE & LOUNGE (SW & South) ===
        PlaceProp("Plant_Entry_1", props, propPlant, 0.6f, 8.6f, 0.90f, false);
        PlaceProp("Plant_Entry_2", props, propPlant, 4.8f, 12.6f, 0.88f, false);
        PlaceProp("VipSofa_S", props, propVipSofa, 10.6f, 12.4f, 0.98f, false);
        PlaceProp("VipTable_S", props, propVipTable, 10.6f, 11.1f, 0.92f, false);

        // === ZONE 4: VIP BOOTH SECTION (East) ===
        PlaceProp("VipSofa_E1", props, propVipSofa, 18.6f, 1.6f, 0.98f, false);
        PlaceProp("VipTable_E1", props, propVipTable, 18.6f, 3.0f, 0.94f, false);
        PlaceProp("VipSofa_E2", props, propVipSofa, 18.6f, 5.2f, 0.98f, false);
        PlaceProp("VipTable_E2", props, propVipTable, 18.6f, 6.6f, 0.94f, false);
        PlaceProp("VipSofa_E3", props, propVipSofa, 18.6f, 9.2f, 0.98f, false);
        PlaceProp("ClubSink", props, propSinkMirror, 20.6f, 12.0f, 0.90f, false);
        PlaceProp("Plant_Vip", props, propPlant, 20.8f, 1.4f, 0.88f, false);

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

        if (!syncedProps) AddFallbackObstacles();
        _collisionBuilt = true;
    }

    private void EnsureCollisionTable()
    {
        if (_collisionBuilt) return;
        RefreshCollisionFromScene(true);
    }

    private static TileMapLiveSync25D.PropSpec ResolvePropSpec(string baseName)
    {
        if (baseName.StartsWith("DJBooth")) return TileMapLiveSync25D.PropSpec.Solid(1.05f, 0.72f, 1.04f);
        if (baseName.StartsWith("BarCounter")) return TileMapLiveSync25D.PropSpec.Solid(0.95f, 0.68f, 1.08f);
        if (baseName.StartsWith("Speaker")) return TileMapLiveSync25D.PropSpec.Solid(0.45f, 0.45f, 1.04f);
        if (baseName.StartsWith("VipSofa")) return TileMapLiveSync25D.PropSpec.Solid(0.75f, 0.48f, 0.98f);
        if (baseName.StartsWith("VipTable")) return TileMapLiveSync25D.PropSpec.Solid(0.48f, 0.48f, 0.94f);
        if (baseName.StartsWith("BarStool")) return TileMapLiveSync25D.PropSpec.Solid(0.28f, 0.28f, 0.92f);
        if (baseName.StartsWith("ClubSink")) return TileMapLiveSync25D.PropSpec.Solid(0.44f, 0.44f, 0.90f);
        if (baseName.StartsWith("Plant")) return TileMapLiveSync25D.PropSpec.Solid(0.42f, 0.42f, 0.90f);
        return TileMapLiveSync25D.PropSpec.Solid(0.45f, 0.45f, 0.94f);
    }

    private static TileMapLiveSync25D.WallSpec ResolveWallSpec(string baseName)
    {
        if (baseName.StartsWith("Div_Vip_")) return TileMapLiveSync25D.WallSpec.Interior(true, 0.95f, -5, true);
        if (baseName.StartsWith("NeonSign_") || baseName.StartsWith("BottleShelf_"))
            return TileMapLiveSync25D.WallSpec.Ignore(true, 210);
        if (baseName.StartsWith("Wall_") || baseName.StartsWith("Door_"))
            return TileMapLiveSync25D.WallSpec.Ignore(true, -24);
        return TileMapLiveSync25D.WallSpec.Ignore(false);
    }

    private void AddFallbackObstacles()
    {
        _obstacles.Add(new TileMapLiveSync25D.GridRect(9.95f, 12.05f, 1.2f, 2.65f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(2.05f, 3.95f, 2.2f, 3.6f));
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
        return true;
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

    private GameObject CreateSprite(string n, Transform p, Sprite s, Vector2 pos, float sc, int order, bool fx)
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

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        RefreshCollisionFromScene(false);
        TileMapLiveSync25D.DrawCollisionGizmos(transform, GridToLocal, _obstacles, _wallSegments);
    }
#endif
}
