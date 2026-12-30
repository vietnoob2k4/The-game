using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Grand multi-room 32x22 2:1 dimetric isometric interior map for Fantasia's Royal Castle ("Lâu đài Hoàng gia").
/// Palette matches city_castle_00.png: cream ashlar limestone walls, cobalt-blue & antique-gold
/// velvet carpets, amber gothic stained-glass windows, marble colonnade pillars & bronze braziers.
/// Divided into 5 spacious connected rooms with wide 3-tile arched doorways:
///   1. Tiền Sảnh Cổng Chính (West Entry Vestibule: gx=0..9, gy=8..15)
///   2. Phòng Họp Chiến Lược (NW War Council Room: gx=0..9, gy=0..7)
///   3. Đại Sảnh Ngai Vàng (Central Throne Hall: gx=10..21, gy=0..12)
///   4. Phòng Kho Báu Hoàng Gia (NE Royal Treasury Vault: gx=22..31, gy=0..10)
///   5. Phòng Tiệc & Tiếp Khách (SE Banquet Gallery: gx=22..31, gy=11..21) + Sảnh Nam (gx=0..21, gy=13..21)
/// </summary>
[DisallowMultipleComponent]
public class FantasiaCastleInteriorMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Grid Size")]
    [SerializeField] private int mapWidth = 32;
    [SerializeField] private int mapHeight = 22;
    [SerializeField] private float tileStepX = 1.26f;
    [SerializeField] private float tileStepY = 0.63f;
    [SerializeField] private float sortScale = 100f;
    [SerializeField] private Material spriteMaterial;

    [Header("Floors & Royal Carpet")]
    [SerializeField] private Sprite floorMarble;
    [SerializeField] private Sprite floorBorder;
    [SerializeField] private Sprite floorDiamond;
    [SerializeField] private Sprite carpetRoyal;

    [Header("Limestone Walls, Windows & Door")]
    [SerializeField] private Sprite wallSE;
    [SerializeField] private Sprite wallSW;
    [SerializeField] private Sprite wallWindowSE;
    [SerializeField] private Sprite wallWindowSW;
    [SerializeField] private Sprite doorSE;

    [Header("Royal Throne & Props")]
    [SerializeField] private Sprite throneSprite;
    [SerializeField] private Sprite pillarSprite;
    [SerializeField] private Sprite brazierSprite;
    [SerializeField] private Sprite benchSprite;
    [SerializeField] private Sprite urnSprite;
    [SerializeField] private Sprite warTableSprite;
    [SerializeField] private Sprite shelfSprite;
    [SerializeField] private Sprite chestSprite;

    private const string GeneratedContainerName = "GeneratedCastleInterior";
    private const string LayoutVersionTag = "__CastleRooms_v2_32x22";

    private readonly List<TileMapLiveSync25D.GridRect> _obstacles = new List<TileMapLiveSync25D.GridRect>();
    private readonly List<Rect> _wallRects = new List<Rect>();
    private bool _collisionBuilt;

    public int MapWidth => mapWidth;
    public int MapHeight => mapHeight;
    public Vector2 ExitTriggerLocal => GridToLocal(0.25f, 11.5f);
    public Vector2 ExitSpawnLocal => GridToLocal(2.0f, 11.5f);
    public Vector2 ThroneLocal => GridToLocal(15.5f, 2.2f);
    public Vector2 CenterLocal => GridToLocal(mapWidth * 0.5f, mapHeight * 0.5f);

    public Vector2[] RoyalGuardPositionsLocal => new[]
    {
        GridToLocal(12.8f, 3.4f),
        GridToLocal(18.2f, 3.4f),
        GridToLocal(3.6f, 9.8f),
        GridToLocal(3.6f, 13.2f),
    };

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
            BuildMap();
        }
    }

    private void Awake()
    {
        EnsureGenerated();
        RefreshCollisionFromScene(true);
        RepositionRoomNpcsIfNeeded();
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

    public void BuildMap()
    {
        EnforceExpandedDimensions();

        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        GameObject root = new GameObject(GeneratedContainerName);
        root.transform.SetParent(transform, false);
        new GameObject(LayoutVersionTag).transform.SetParent(root.transform, false);
        Transform terrain = new GameObject("Terrain").transform; terrain.SetParent(root.transform, false);
        Transform decor = new GameObject("FloorDecor").transform; decor.SetParent(root.transform, false);
        Transform walls = new GameObject("Walls").transform; walls.SetParent(root.transform, false);
        Transform props = new GameObject("Props").transform; props.SetParent(root.transform, false);

        // 1. Cream marble floor with room-specific inlays (Dais, Treasury diamond floor, Gallery border)
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int sx = Mathf.Max(0, sum - (mapHeight - 1));
            int ex = Mathf.Min(mapWidth - 1, sum);
            for (int gx = sx; gx <= ex; gx++)
            {
                int gy = sum - gx;
                bool isOuterBorder = gx == 0 || gy == 0 || gx == mapWidth - 1 || gy == mapHeight - 1;
                bool isDais = gx >= 13 && gx <= 18 && gy >= 1 && gy <= 4;
                bool isCenterMedallion = gx >= 14 && gx <= 17 && gy >= 10 && gy <= 12;
                bool isTreasury = gx >= 22 && gy <= 10;
                bool isWarRoom = gx <= 9 && gy <= 7;
                bool isBanquet = gx >= 22 && gy >= 11;
                bool isDividerTrim = gx == 9 || gx == 10 || gx == 21 || gx == 22 || (gy == 7 && gx <= 9) || (gy == 10 && gx >= 22);

                Sprite s;
                if ((isDais || isCenterMedallion) && floorDiamond != null) s = floorDiamond;
                else if (isTreasury && (gx + gy) % 2 == 0 && floorDiamond != null) s = floorDiamond;
                else if ((isOuterBorder || isDividerTrim) && floorBorder != null) s = floorBorder;
                else if ((isWarRoom || isBanquet) && floorBorder != null && (gx == 1 || gy == 1 || gx == 30 || gy == 20)) s = floorBorder;
                else s = floorMarble != null ? floorMarble : floorBorder;

                CreateSprite($"T_{gx}_{gy}", terrain, s, GridToLocal(gx, gy), 1f, -20000 + sum * 2, false);
            }
        }

        // 2. Royal cobalt-blue & gold velvet carpet cross-aisles linking every doorway smoothly
        if (carpetRoyal != null)
        {
            // Main East-West carpet from entry door -> Throne Hall -> Banquet Hall door
            for (int gx = 1; gx <= 29; gx++)
            {
                CreateSprite($"Carpet_MainX_{gx}", decor, carpetRoyal, GridToLocal(gx + 0.5f, 11.5f), 1.0f, -15000 + gx, false);
            }
            // Grand North-South Throne Nave carpet from Throne Dais down to South Gallery
            for (int gy = 3; gy <= 19; gy++)
            {
                if (gy == 11) continue;
                CreateSprite($"Carpet_NaveY_{gy}", decor, carpetRoyal, GridToLocal(15.5f, gy + 0.5f), 1.0f, -14800 + gy, false);
            }
            // Treasury side corridor runner
            for (int gx = 16; gx <= 27; gx++)
            {
                CreateSprite($"Carpet_Treas_{gx}", decor, carpetRoyal, GridToLocal(gx + 0.5f, 5.5f), 1.0f, -14700 + gx, false);
            }
            // War Council corridor runner
            for (int gx = 4; gx <= 14; gx++)
            {
                CreateSprite($"Carpet_War_{gx}", decor, carpetRoyal, GridToLocal(gx + 0.5f, 4.5f), 1.0f, -14600 + gx, false);
            }
        }

        // 3. Outer limestone perimeter walls with stained-glass windows & main West exit door
        for (int gy = 0; gy < mapHeight; gy += 2)
        {
            Sprite ws;
            if (gy == 10) ws = doorSE;
            else if (gy == 2 || gy == 6 || gy == 14 || gy == 18) ws = wallWindowSE;
            else ws = wallSE;
            PlaceWall($"Wall_L_{gy}", walls, ws, -0.5f, gy + 0.5f, -24);
        }
        for (int gx = 0; gx < mapWidth; gx += 2)
        {
            Sprite ws = (gx == 4 || gx == 10 || gx == 16 || gx == 22 || gx == 28) ? wallWindowSW : wallSW;
            PlaceWall($"Wall_R_{gx}", walls, ws, gx + 0.5f, -0.5f, -24);
        }

        // 4. INTERIOR PARTITION WALLS dividing the castle into 5 spacious rooms (with wide 3-tile arched doorways!)
        // A. West vertical partition at gx = 9.5 separating War Council + Entry Vestibule from Central Throne Hall
        //    Open doorways: gy=[3..5] (into War Council) and gy=[10..12] (main entrance into Throne Hall)
        int[] westWallYs = { 0, 6, 8, 14 };
        foreach (int gy in westWallYs)
        {
            PlaceWall($"IntWall_W_{gy}", walls, wallSE, 9.5f, gy + 0.5f, -10);
        }
        // B. NW horizontal partition at gy = 7.5 separating War Council (NW) from Entry Vestibule (W)
        //    Open doorway: gx=[4..6]
        int[] nwWallXs = { 0, 2, 7 };
        foreach (int gx in nwWallXs)
        {
            PlaceWall($"IntWall_NW_{gx}", walls, wallSW, gx + 0.5f, 7.5f, -10);
        }
        // C. East vertical partition at gx = 21.5 separating Central Throne Hall from Treasury (NE) & Banquet Hall (SE)
        //    Open doorways: gy=[4..6] (into Treasury) and gy=[14..16] (into Banquet Hall)
        int[] eastWallYs = { 0, 2, 8, 10, 12, 18, 20 };
        foreach (int gy in eastWallYs)
        {
            PlaceWall($"IntWall_E_{gy}", walls, wallSE, 21.5f, gy + 0.5f, -10);
        }
        // D. NE horizontal partition at gy = 10.5 separating Treasury (NE) from Banquet Hall (SE)
        //    Open doorway: gx=[25..27]
        int[] neWallXs = { 22, 24, 28, 30 };
        foreach (int gx in neWallXs)
        {
            PlaceWall($"IntWall_NE_{gx}", walls, wallSW, gx + 0.5f, 10.5f, -10);
        }

        // 5. ROOM 1 — GRAND THRONE HALL (gx=10..21, gy=0..12)
        PlaceProp("RoyalThrone", props, throneSprite, 15.5f, 2.2f, 1.18f, false);
        Vector2[] hallPillars =
        {
            new Vector2(12.2f, 6.8f),  new Vector2(18.8f, 6.8f),
            new Vector2(12.2f, 14.2f), new Vector2(18.8f, 14.2f),
            new Vector2(12.2f, 18.8f), new Vector2(18.8f, 18.8f),
        };
        for (int i = 0; i < hallPillars.Length; i++)
            PlaceProp($"Pillar_{i + 1}", props, pillarSprite, hallPillars[i].x, hallPillars[i].y, 1.20f, false);

        Vector2[] braziers =
        {
            new Vector2(13.0f, 1.8f),  new Vector2(18.0f, 1.8f),
            new Vector2(13.0f, 8.8f),  new Vector2(18.0f, 8.8f),
            new Vector2(13.0f, 16.4f), new Vector2(18.0f, 16.4f),
            new Vector2(2.2f, 9.6f),   new Vector2(2.2f, 13.4f),
            new Vector2(23.6f, 2.0f),  new Vector2(29.4f, 2.0f),
        };
        for (int i = 0; i < braziers.Length; i++)
            PlaceProp($"Brazier_{i + 1}", props, brazierSprite, braziers[i].x, braziers[i].y, 0.74f, false);

        // 6. ROOM 2 — NW WAR COUNCIL & STRATEGY STUDY (gx=0..9, gy=0..7)
        PlaceProp("WarTable", props, warTableSprite, 4.8f, 3.6f, 1.02f, false);
        PlaceProp("Shelf_War1", props, shelfSprite, 2.0f, 1.2f, 0.94f, false);
        PlaceProp("Shelf_War2", props, shelfSprite, 4.8f, 1.2f, 0.94f, false);
        PlaceProp("Shelf_War3", props, shelfSprite, 7.6f, 1.2f, 0.94f, true);
        PlaceProp("Bench_War", props, benchSprite, 1.8f, 5.4f, 0.90f, false);

        // 7. ROOM 3 — NE ROYAL TREASURY VAULT (gx=22..31, gy=0..10)
        PlaceProp("Chest_1", props, chestSprite, 24.4f, 2.2f, 0.92f, false);
        PlaceProp("Chest_2", props, chestSprite, 26.5f, 2.2f, 0.92f, false);
        PlaceProp("Chest_3", props, chestSprite, 28.6f, 2.2f, 0.92f, false);
        PlaceProp("Chest_4", props, chestSprite, 29.8f, 4.8f, 0.90f, true);
        PlaceProp("Chest_5", props, chestSprite, 29.8f, 7.2f, 0.90f, true);
        PlaceProp("Shelf_Treas1", props, shelfSprite, 23.6f, 8.6f, 0.90f, false);
        PlaceProp("Shelf_Treas2", props, shelfSprite, 29.8f, 9.0f, 0.90f, true);

        // 8. ROOM 4 — SE ROYAL BANQUET & RECEPTION GALLERY (gx=22..31, gy=11..21)
        PlaceProp("WarTable_Banquet", props, warTableSprite, 26.8f, 15.8f, 1.04f, false);
        PlaceProp("Bench_Banq1", props, benchSprite, 24.2f, 13.6f, 0.92f, false);
        PlaceProp("Bench_Banq2", props, benchSprite, 29.4f, 13.6f, 0.92f, true);
        PlaceProp("Bench_Banq3", props, benchSprite, 24.2f, 18.6f, 0.92f, false);
        PlaceProp("Bench_Banq4", props, benchSprite, 29.4f, 18.6f, 0.92f, true);
        PlaceProp("Shelf_Banq", props, shelfSprite, 30.2f, 12.2f, 0.90f, true);

        // 9. ROOM 5 — WEST VESTIBULE & SOUTH PROMENADE
        PlaceProp("Bench_W1", props, benchSprite, 5.8f, 14.8f, 0.90f, false);
        PlaceProp("Bench_W2", props, benchSprite, 3.6f, 18.6f, 0.90f, false);
        PlaceProp("Bench_S1", props, benchSprite, 8.2f, 18.6f, 0.90f, false);
        PlaceProp("Shelf_S1", props, shelfSprite, 1.6f, 17.6f, 0.92f, false);

        Vector2[] urns =
        {
            new Vector2(1.0f, 2.0f),   new Vector2(1.0f, 20.0f),
            new Vector2(10.8f, 1.4f),  new Vector2(20.2f, 1.4f),
            new Vector2(23.0f, 19.8f), new Vector2(30.4f, 19.8f),
            new Vector2(20.4f, 19.8f), new Vector2(11.0f, 19.8f),
        };
        for (int i = 0; i < urns.Length; i++)
            PlaceProp($"Urn_{i + 1}", props, urnSprite, urns[i].x, urns[i].y, 0.82f, false);

        RefreshCollisionFromScene(true);
    }

    private void RepositionRoomNpcsIfNeeded()
    {
        // Keep every NPC inside its proper room and well clear of the new interior partition walls!
        var placements = new Dictionary<string, Vector2>
        {
            { "CastleQueen_NPC",                new Vector2(15.5f, 3.9f) },
            { "RoyalGuard_Throne_L",            new Vector2(12.8f, 3.4f) },
            { "RoyalGuard_Throne_R",            new Vector2(18.2f, 3.4f) },
            { "RoyalGuard_Gate_L",              new Vector2(3.6f, 9.8f) },
            { "RoyalGuard_Gate_R",              new Vector2(3.6f, 13.2f) },
            { "Ninja_33_BlackRoseVampire",      new Vector2(13.8f, 9.2f) },
            { "Ninja_27_WhiteBridePrincess",    new Vector2(7.0f, 5.2f) },
            { "Vault_170_BlondeBlueBride",      new Vector2(17.4f, 9.2f) },
            { "Vault_01_SuitSwordGirl",         new Vector2(14.0f, 12.6f) },
            { "Vault_164_MintHairMaid",         new Vector2(25.0f, 13.0f) },
            { "Vault_197_NavyBraidPistolMaid",  new Vector2(28.2f, 16.8f) },
            { "Vault_64_BlondeGoldCapeLady",    new Vector2(26.5f, 6.2f) },
            { "Vault_169_PurpleEyepatchButler", new Vector2(17.4f, 12.8f) },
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
        _wallRects.Clear();

        // Interior partition wall collision strips (matching exact wide doorway gaps!)
        // West vertical wall gx=9.5 (open gy=[2.4..5.9] and gy=[9.9..13.5])
        _wallRects.Add(new Rect(9.05f, 0.0f, 0.90f, 2.2f));
        _wallRects.Add(new Rect(9.05f, 6.0f, 0.90f, 3.8f));
        _wallRects.Add(new Rect(9.05f, 13.6f, 0.90f, 2.3f));
        // NW horizontal wall gy=7.5 (open gx=[3.9..6.8])
        _wallRects.Add(new Rect(0.0f, 7.05f, 3.8f, 0.90f));
        _wallRects.Add(new Rect(6.9f, 7.05f, 2.8f, 0.90f));
        // East vertical wall gx=21.5 (open gy=[3.9..7.4] and gy=[13.9..17.4])
        _wallRects.Add(new Rect(21.05f, 0.0f, 0.90f, 3.8f));
        _wallRects.Add(new Rect(21.05f, 7.5f, 0.90f, 6.3f));
        _wallRects.Add(new Rect(21.05f, 17.5f, 0.90f, 4.5f));
        // NE horizontal wall gy=10.5 (open gx=[25.0..27.9])
        _wallRects.Add(new Rect(21.5f, 10.05f, 3.4f, 0.90f));
        _wallRects.Add(new Rect(28.0f, 10.05f, 4.0f, 0.90f));

        Transform propsRoot = transform.Find(GeneratedContainerName + "/Props");
        TileMapLiveSync25D.CollectLiveProps(
            propsRoot, LocalToGrid, ResolvePropSpec, _obstacles, sortScale, syncVisuals);
        _collisionBuilt = true;
    }

    private void EnsureCollisionTable()
    {
        if (_collisionBuilt) return;
        RefreshCollisionFromScene(true);
    }

    private static TileMapLiveSync25D.PropSpec ResolvePropSpec(string baseName)
    {
        if (baseName.StartsWith("RoyalThrone")) return TileMapLiveSync25D.PropSpec.Solid(1.25f, 0.90f, 1.18f);
        if (baseName.StartsWith("Pillar")) return TileMapLiveSync25D.PropSpec.Solid(0.45f, 0.45f, 1.20f);
        if (baseName.StartsWith("Brazier")) return TileMapLiveSync25D.PropSpec.Solid(0.38f, 0.38f, 0.74f);
        if (baseName.StartsWith("WarTable")) return TileMapLiveSync25D.PropSpec.Solid(1.05f, 0.78f, 1.02f);
        if (baseName.StartsWith("Shelf")) return TileMapLiveSync25D.PropSpec.Solid(0.75f, 0.55f, 0.92f);
        if (baseName.StartsWith("Chest")) return TileMapLiveSync25D.PropSpec.Solid(0.62f, 0.55f, 0.90f);
        if (baseName.StartsWith("Bench")) return TileMapLiveSync25D.PropSpec.Solid(0.62f, 0.52f, 0.90f);
        if (baseName.StartsWith("Urn")) return TileMapLiveSync25D.PropSpec.Solid(0.40f, 0.40f, 0.82f);
        return TileMapLiveSync25D.PropSpec.Solid(0.45f, 0.45f, 1.0f);
    }

    public bool IsWalkableLocal(Vector2 localPos)
    {
        EnsureCollisionTable();
        Vector2 g = LocalToGrid(localPos);
        if (g.x < -0.15f || g.x > mapWidth - 0.80f || g.y < 0.05f || g.y > mapHeight - 0.75f)
            return false;
        for (int i = 0; i < _wallRects.Count; i++)
            if (_wallRects[i].Contains(g)) return false;
        for (int i = 0; i < _obstacles.Count; i++)
            if (_obstacles[i].Contains(g.x, g.y)) return false;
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

    private void OnDrawGizmosSelected()
    {
        if (!_collisionBuilt) RefreshCollisionFromScene(false);
        TileMapLiveSync25D.DrawCollisionGizmos(transform, GridToLocal, _obstacles);
    }

    private void PlaceWall(string n, Transform p, Sprite s, float gx, float gy, int bias)
    {
        Vector2 pos = GridToLocal(gx, gy);
        CreateSprite(n, p, s, pos, 1f, -Mathf.RoundToInt(pos.y * sortScale) + bias, false);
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
}
