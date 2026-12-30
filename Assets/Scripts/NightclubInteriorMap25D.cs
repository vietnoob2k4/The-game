using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Grand 32x22 2:1 isometric Nightclub & Cocktail Bar interior ("Quán Bar Vũ Trường"):
///   - Huge 12x11 glowing LED magenta-cyan disco dancefloor in the center
///   - Raised DJ Stage with DJ booth & 4 speaker towers (North-Center)
///   - Expansive Cocktail Bar with backlit liquor shelves & 6 bar stools (NW)
///   - Luxurious East VIP Lounge Wing with 4 plush purple booths & champagne tables
///     (low divider wall at gx=21.5 with two wide 4-tile entryways)
///   - Spacious Entry Vestibule & South Lounge seating
/// </summary>
[DisallowMultipleComponent]
public class NightclubInteriorMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Map Size (Isometric Grid)")]
    [SerializeField, Min(16)] private int mapWidth = 32;
    [SerializeField, Min(10)] private int mapHeight = 22;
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
    private const string LayoutVersionTag = "__Nightclub_v2_32x22";

    private readonly List<TileMapLiveSync25D.GridRect> _obstacles = new List<TileMapLiveSync25D.GridRect>();
    private readonly List<TileMapLiveSync25D.WallSegment> _wallSegments = new List<TileMapLiveSync25D.WallSegment>();
    private bool _collisionBuilt;

    public int MapWidth => mapWidth;
    public int MapHeight => mapHeight;
    public Vector2 ExitDoorTriggerLocal => GridToLocal(0.15f, 11.5f);
    public Vector2 ExitDoorSpawnLocal => GridToLocal(1.85f, 11.5f);
    public Vector2 BartenderNpcLocal => GridToLocal(4.6f, 4.2f);
    public Vector2 DjNpcLocal => GridToLocal(15.5f, 2.8f);
    public Vector2 CenterLocal => GridToLocal(mapWidth * 0.5f, mapHeight * 0.5f);

    private void EnforceExpandedDimensions()
    {
        if (mapWidth < 32) mapWidth = 32;
        if (mapHeight < 22) mapHeight = 22;
    }

    private void EnsureGenerated()
    {
        EnforceExpandedDimensions();
        Transform gen = transform.Find(GeneratedContainerName);
        if (gen == null || gen.Find(LayoutVersionTag) == null)
        {
            BuildNightclub();
        }
    }

    private void Awake()
    {
        EnsureGenerated();
        RefreshCollisionFromScene(true);
        RepositionClubNpcsIfNeeded();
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

    public void BuildNightclub()
    {
        EnforceExpandedDimensions();

        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        if (floorDark == null) return;

        GameObject root = new GameObject(GeneratedContainerName);
        root.transform.SetParent(transform, false);
        new GameObject(LayoutVersionTag).transform.SetParent(root.transform, false);
        Transform terrain = new GameObject("Terrain").transform; terrain.SetParent(root.transform, false);
        Transform decor = new GameObject("FloorDecor").transform; decor.SetParent(root.transform, false);
        Transform walls = new GameObject("Walls").transform; walls.SetParent(root.transform, false);
        Transform props = new GameObject("Props").transform; props.SetParent(root.transform, false);

        // 1. Spacious 32x22 floor: huge central LED dancefloor, VIP east wing & dark club perimeter
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int sx = Mathf.Max(0, sum - (mapHeight - 1));
            int ex = Mathf.Min(mapWidth - 1, sum);
            for (int gx = sx; gx <= ex; gx++)
            {
                int gy = sum - gx;
                bool isDancefloor = gx >= 10 && gx <= 20 && gy >= 5 && gy <= 15;
                bool isVip = gx >= 22 || (gx >= 0 && gx <= 5 && gy >= 10 && gy <= 13);
                bool isStage = gx >= 12 && gx <= 19 && gy >= 0 && gy <= 3;
                Sprite s;
                if (isDancefloor && floorPink != null && floorCyan != null)
                    s = ((gx + gy) % 2 == 0) ? floorPink : floorCyan;
                else if ((isVip || isStage) && floorVip != null)
                    s = floorVip;
                else
                    s = floorDark;
                CreateSprite($"T_{gx}_{gy}", terrain, s, GridToLocal(gx, gy), 1f, -20000 + sum * 2, false);
            }
        }

        CreateSprite("Mat_Entrance", decor, propDoormat, GridToLocal(0.35f, 11.5f), 0.96f, -14995, false);

        // 2. Moody indigo-tinted outer perimeter walls
        for (int gy = 0; gy < mapHeight; gy += 2)
        {
            Sprite ws = (gy == 10) ? clubDoorSE : wallPlainSE;
            GameObject w = CreateSprite($"Wall_L_{gy}", walls, ws, GridToLocal(-0.5f, gy + 0.5f), 1f,
                -Mathf.RoundToInt(GridToLocal(-0.5f, gy + 0.5f).y * sortScale) - 24, false);
            if (gy != 10 && w != null) w.GetComponent<SpriteRenderer>().color = new Color(0.55f, 0.45f, 0.72f, 1f);
        }
        for (int gx = 0; gx < mapWidth; gx += 2)
        {
            GameObject w = CreateSprite($"Wall_R_{gx}", walls, wallPlainSW, GridToLocal(gx + 0.5f, -0.5f), 1f,
                -Mathf.RoundToInt(GridToLocal(gx + 0.5f, -0.5f).y * sortScale) - 24, false);
            if (w != null) w.GetComponent<SpriteRenderer>().color = new Color(0.52f, 0.42f, 0.70f, 1f);
        }

        // 3. Neon wall signs & wide backlit liquor display shelves
        if (propNeonSign != null)
        {
            PlaceWallDecor("NeonSign_1", walls, propNeonSign, 13.5f, -0.45f, new Vector2(0f, 1.25f), 0.96f, 220);
            PlaceWallDecor("NeonSign_2", walls, propNeonSign, 17.8f, -0.45f, new Vector2(0f, 1.25f), 0.96f, 220);
            PlaceWallDecor("NeonSign_3", walls, propNeonSign, 26.5f, -0.45f, new Vector2(0f, 1.25f), 0.92f, 220);
        }
        if (propBottleShelf != null)
        {
            PlaceWallDecor("BottleShelf_1", walls, propBottleShelf, 2.0f, -0.45f, new Vector2(0f, 0.85f), 0.94f, 200);
            PlaceWallDecor("BottleShelf_2", walls, propBottleShelf, 4.4f, -0.45f, new Vector2(0f, 0.85f), 0.94f, 200);
            PlaceWallDecor("BottleShelf_3", walls, propBottleShelf, 6.8f, -0.45f, new Vector2(0f, 0.85f), 0.94f, 200);
        }

        // 4. Low VIP divider wall at gx = 21.5 with TWO wide open entryways (gy=[5..8] & gy=[14..17])
        if (wallLowSE != null)
        {
            PlaceWall("Div_Vip_0", walls, wallLowSE, 21.5f, 0.5f, -5);
            PlaceWall("Div_Vip_1", walls, wallLowSE, 21.5f, 2.5f, -5);
            PlaceWall("Div_Vip_2", walls, wallLowSE, 21.5f, 9.5f, -5);
            PlaceWall("Div_Vip_3", walls, wallLowSE, 21.5f, 11.5f, -5);
            PlaceWall("Div_Vip_4", walls, wallLowSE, 21.5f, 18.5f, -5);
            PlaceWall("Div_Vip_5", walls, wallLowSE, 21.5f, 20.5f, -5);
        }

        // === ZONE 1: GRAND DJ STAGE & SPEAKER STACKS (North-Center) ===
        PlaceProp("DJBooth", props, propDjBooth, 15.5f, 2.1f, 1.12f, false);
        PlaceProp("Speaker_L1", props, propSpeakerTower, 11.2f, 1.6f, 1.08f, false);
        PlaceProp("Speaker_L2", props, propSpeakerTower, 12.6f, 1.6f, 0.98f, false);
        PlaceProp("Speaker_R1", props, propSpeakerTower, 18.4f, 1.6f, 0.98f, true);
        PlaceProp("Speaker_R2", props, propSpeakerTower, 19.8f, 1.6f, 1.08f, true);
        PlaceProp("Speaker_SW", props, propSpeakerTower, 8.6f, 18.2f, 1.00f, false);
        PlaceProp("Speaker_SE", props, propSpeakerTower, 20.2f, 18.2f, 1.00f, true);

        // === ZONE 2: EXPANSIVE COCKTAIL BAR (NW) ===
        PlaceProp("BarCounter_1", props, propBarCounter, 3.0f, 3.1f, 1.10f, false);
        PlaceProp("BarCounter_2", props, propBarCounter, 6.4f, 3.1f, 1.10f, true);
        PlaceProp("BarStool_1", props, propBarStool, 1.8f, 4.8f, 0.92f, false);
        PlaceProp("BarStool_2", props, propBarStool, 3.0f, 4.8f, 0.92f, false);
        PlaceProp("BarStool_3", props, propBarStool, 4.2f, 4.8f, 0.92f, false);
        PlaceProp("BarStool_4", props, propBarStool, 5.6f, 4.8f, 0.92f, false);
        PlaceProp("BarStool_5", props, propBarStool, 6.8f, 4.8f, 0.92f, false);
        PlaceProp("BarStool_6", props, propBarStool, 8.0f, 4.8f, 0.92f, false);

        // === ZONE 3: ENTRY VESTIBULE & SOUTH LOUNGE ===
        PlaceProp("Plant_Entry_1", props, propPlant, 0.8f, 9.2f, 0.92f, false);
        PlaceProp("Plant_Entry_2", props, propPlant, 0.8f, 14.2f, 0.92f, false);
        PlaceProp("VipSofa_SW", props, propVipSofa, 4.6f, 19.2f, 1.00f, false);
        PlaceProp("VipTable_SW", props, propVipTable, 4.6f, 17.6f, 0.94f, false);
        PlaceProp("VipSofa_S1", props, propVipSofa, 12.6f, 19.2f, 1.00f, false);
        PlaceProp("VipTable_S1", props, propVipTable, 12.6f, 17.6f, 0.94f, false);
        PlaceProp("VipSofa_S2", props, propVipSofa, 17.4f, 19.2f, 1.00f, false);
        PlaceProp("VipTable_S2", props, propVipTable, 17.4f, 17.6f, 0.94f, false);

        // === ZONE 4: EAST VIP LOUNGE WING (4 Luxury Booths) ===
        PlaceProp("VipSofa_E1", props, propVipSofa, 27.2f, 2.0f, 1.02f, false);
        PlaceProp("VipTable_E1", props, propVipTable, 27.2f, 3.6f, 0.96f, false);
        PlaceProp("VipSofa_E2", props, propVipSofa, 27.2f, 6.8f, 1.02f, false);
        PlaceProp("VipTable_E2", props, propVipTable, 27.2f, 8.4f, 0.96f, false);
        PlaceProp("VipSofa_E3", props, propVipSofa, 27.2f, 12.2f, 1.02f, false);
        PlaceProp("VipTable_E3", props, propVipTable, 27.2f, 13.8f, 0.96f, false);
        PlaceProp("VipSofa_E4", props, propVipSofa, 27.2f, 17.2f, 1.02f, false);
        PlaceProp("VipTable_E4", props, propVipTable, 27.2f, 18.8f, 0.96f, false);
        PlaceProp("ClubSink", props, propSinkMirror, 30.4f, 19.4f, 0.92f, false);
        PlaceProp("Plant_Vip_N", props, propPlant, 30.4f, 1.6f, 0.92f, false);
        PlaceProp("Plant_Vip_M", props, propPlant, 30.4f, 10.6f, 0.92f, false);

        RefreshCollisionFromScene(true);
    }

    private void RepositionClubNpcsIfNeeded()
    {
        // Spread all 19 club NPCs gracefully across the dancefloor, bar, VIP booths & south lounge (zero overlap/occlusion)
        var placements = new Dictionary<string, Vector2>
        {
            { "Ninja_31_PinkWingBunny",          new Vector2(18.6f, 7.6f) },
            { "Ninja_21_GlassesRedBunny",        new Vector2(16.2f, 6.8f) },
            { "Vault_209_PinkSunsetRuffleSkirt", new Vector2(15.2f, 9.6f) },
            { "Vault_224_PinkPopDivaMic",        new Vector2(12.8f, 11.4f) },
            { "Vault_05_BunnyGirl",              new Vector2(8.0f, 8.6f) },
            { "Vault_192_OrangeRedBunny",        new Vector2(14.8f, 12.2f) },
            { "Vault_184_WhiteBobRedJacketBunny",new Vector2(11.8f, 8.4f) },
            { "Ninja_15_TanBunnyWhiteHair",      new Vector2(13.8f, 6.8f) },
            { "Vault_286_BlackCatLatexAgent",    new Vector2(17.8f, 12.8f) },
            { "Ninja_11_PinkCheerMega",          new Vector2(11.2f, 6.2f) },
            { "Vault_282_PinkBunnyTwinTail",     new Vector2(14.2f, 14.4f) },
            { "Vault_281_MintBunnyBlackSuit",    new Vector2(11.6f, 13.8f) },
            { "Vault_41_BunnyWaitress",          new Vector2(24.2f, 6.8f) },
            { "Vault_147_BlueDressWaitress",     new Vector2(24.2f, 14.6f) },
            { "Vault_205_BlueBunGalaDress",      new Vector2(6.2f, 12.2f) },
            { "Ninja_10_GlassesBunny",           new Vector2(9.2f, 6.8f) },
            { "Vault_185_BlondeGlassesRoseBunny",new Vector2(18.2f, 10.2f) },
            { "Vault_127_PinkBunnyElf",          new Vector2(13.2f, 9.2f) },
            { "Ninja_06_BlueBunnyMage",          new Vector2(5.2f, 7.2f) },
        };

        for (int i = 0; i < transform.childCount; i++)
        {
            Transform ch = transform.GetChild(i);
            if (ch == null) continue;
            if (placements.TryGetValue(ch.name, out Vector2 grid))
            {
                Vector2 lp = GridToLocal(grid.x, grid.y);
                ch.localPosition = new Vector3(lp.x, lp.y, ch.localPosition.z);
                if (ch.TryGetComponent(out SpriteRenderer sr))
                    sr.sortingOrder = -Mathf.RoundToInt(lp.y * sortScale);
            }
        }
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
        if (baseName.StartsWith("DJBooth")) return TileMapLiveSync25D.PropSpec.Solid(1.10f, 0.76f, 1.12f);
        if (baseName.StartsWith("BarCounter")) return TileMapLiveSync25D.PropSpec.Solid(1.05f, 0.70f, 1.10f);
        if (baseName.StartsWith("Speaker")) return TileMapLiveSync25D.PropSpec.Solid(0.45f, 0.45f, 1.04f);
        if (baseName.StartsWith("VipSofa")) return TileMapLiveSync25D.PropSpec.Solid(0.78f, 0.50f, 1.00f);
        if (baseName.StartsWith("VipTable")) return TileMapLiveSync25D.PropSpec.Solid(0.50f, 0.50f, 0.96f);
        if (baseName.StartsWith("BarStool")) return TileMapLiveSync25D.PropSpec.Solid(0.28f, 0.28f, 0.92f);
        if (baseName.StartsWith("ClubSink")) return TileMapLiveSync25D.PropSpec.Solid(0.44f, 0.44f, 0.92f);
        if (baseName.StartsWith("Plant")) return TileMapLiveSync25D.PropSpec.Solid(0.42f, 0.42f, 0.92f);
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
        _obstacles.Add(new TileMapLiveSync25D.GridRect(14.4f, 16.6f, 1.3f, 2.9f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(2.0f, 7.4f, 2.4f, 3.8f));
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
