using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Grand multi-room 32x22 2:1 dimetric isometric interior map for the Royal Colosseum Keep ("Đại điện Đấu trường")
/// inside FantasiaArenaRoot's north castle (Arena_Royal_Viewing_Keep).
/// Matches the crimson-and-gold palette of arena_royal_box.png and houses Nữ Hoàng Đấu Trường (ArenaChampion_NPC).
/// Divided into 5 spacious connected rooms with wide 3-tile arched doorways:
///   1. Tiền Sảnh Đấu Trường (West Entry Hall: gx=0..9, gy=8..15)
///   2. Phòng Chiến Thuật & Bảng Đấu (NW Strategy Room: gx=0..9, gy=0..7)
///   3. Đại Sảnh Nhà Vô Địch (Central Champion Hall: gx=10..21, gy=0..12)
///   4. Kho Phần Thưởng & Cửa Xuống Hầm (NE Reward Vault: gx=22..31, gy=0..10)
///   5. Phòng Nghỉ Đấu Sĩ (SE Champions' Lounge: gx=22..31, gy=11..21) + Khán Sảnh Nam (gx=0..21, gy=13..21)
/// </summary>
[DisallowMultipleComponent]
public class FantasiaArenaKeepMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Grid Size")]
    [SerializeField] private int mapWidth = 32;
    [SerializeField] private int mapHeight = 22;
    [SerializeField] private float tileStepX = 1.26f;
    [SerializeField] private float tileStepY = 0.63f;
    [SerializeField] private float sortScale = 100f;
    [SerializeField] private Material spriteMaterial;

    [Header("Floors & Crimson Royal Carpet")]
    [SerializeField] private Sprite floorMarble;
    [SerializeField] private Sprite floorBorder;
    [SerializeField] private Sprite floorDiamond;
    [SerializeField] private Sprite floorMedallion;
    [SerializeField] private Sprite carpetCrimson;

    [Header("Limestone Walls, Windows & Door")]
    [SerializeField] private Sprite wallSE;
    [SerializeField] private Sprite wallSW;
    [SerializeField] private Sprite wallWindowSE;
    [SerializeField] private Sprite wallWindowSW;
    [SerializeField] private Sprite doorSE;
    [SerializeField] private Sprite basementDoorSW;

    [Header("Champion Throne & Colosseum Keep Props")]
    [SerializeField] private Sprite throneSprite;
    [SerializeField] private Sprite pillarSprite;
    [SerializeField] private Sprite brazierSprite;
    [SerializeField] private Sprite lampSprite;
    [SerializeField] private Sprite benchRedSprite;
    [SerializeField] private Sprite urnSprite;
    [SerializeField] private Sprite warTableSprite;
    [SerializeField] private Sprite shelfSprite;
    [SerializeField] private Sprite chestSprite;

    private const string GeneratedContainerName = "GeneratedArenaKeep";
    private const string LayoutVersionTag = "__ArenaKeepRooms_v2_32x22";

    private readonly List<TileMapLiveSync25D.GridRect> _obstacles = new List<TileMapLiveSync25D.GridRect>();
    private readonly List<Rect> _wallRects = new List<Rect>();
    private bool _collisionBuilt;

    public int MapWidth => mapWidth;
    public int MapHeight => mapHeight;
    public Vector2 ExitTriggerLocal => GridToLocal(0.25f, 11.5f);
    public Vector2 ExitSpawnLocal => GridToLocal(2.0f, 11.5f);
    public Vector2 ThroneLocal => GridToLocal(15.5f, 2.2f);
    public Vector2 ChampionLocal => GridToLocal(15.5f, 4.0f);
    public Vector2 CenterLocal => GridToLocal(mapWidth * 0.5f, mapHeight * 0.5f);
    public Vector2 BasementDoorLocalPosition => GridToLocal(26.5f, 0.75f);
    public Vector2 BasementExitSpawnLocalPosition => GridToLocal(26.5f, 2.2f);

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

        // 1. Cream marble hall floor with crimson-gold room borders, central medallion & vault inlays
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
                bool isVault = gx >= 22 && gy <= 10;
                bool isDividerTrim = gx == 9 || gx == 10 || gx == 21 || gx == 22 || (gy == 7 && gx <= 9) || (gy == 10 && gx >= 22);

                Sprite s;
                if (isCenterMedallion && floorMedallion != null) s = floorMedallion;
                else if (isDais && floorDiamond != null) s = floorDiamond;
                else if (isVault && (gx + gy) % 2 == 0 && floorDiamond != null) s = floorDiamond;
                else if ((isOuterBorder || isDividerTrim) && floorBorder != null) s = floorBorder;
                else s = floorMarble != null ? floorMarble : floorBorder;

                CreateSprite($"T_{gx}_{gy}", terrain, s, GridToLocal(gx, gy), 1f, -20000 + sum * 2, false);
            }
        }

        // 2. Crimson & gold velvet carpet runners connecting every room doorway
        if (carpetCrimson != null)
        {
            for (int gx = 1; gx <= 29; gx++)
                CreateSprite($"Carpet_MainX_{gx}", decor, carpetCrimson, GridToLocal(gx + 0.5f, 11.5f), 1.0f, -15000 + gx, false);
            for (int gy = 3; gy <= 19; gy++)
            {
                if (gy == 11) continue;
                CreateSprite($"Carpet_NaveY_{gy}", decor, carpetCrimson, GridToLocal(15.5f, gy + 0.5f), 1.0f, -14800 + gy, false);
            }
            for (int gx = 16; gx <= 26; gx++)
                CreateSprite($"Carpet_Vault_{gx}", decor, carpetCrimson, GridToLocal(gx + 0.5f, 5.5f), 1.0f, -14700 + gx, false);
            for (int gx = 4; gx <= 14; gx++)
                CreateSprite($"Carpet_Strat_{gx}", decor, carpetCrimson, GridToLocal(gx + 0.5f, 4.5f), 1.0f, -14600 + gx, false);
        }

        // 3. Outer limestone walls with crimson banners, stained glass & basement stair door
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
            Sprite ws;
            if (gx == 26 && basementDoorSW != null) ws = basementDoorSW;
            else if (gx == 4 || gx == 10 || gx == 16 || gx == 22) ws = wallWindowSW;
            else ws = wallSW;
            PlaceWall($"Wall_R_{gx}", walls, ws, gx + 0.5f, -0.5f, -24);
        }

        // 4. INTERIOR PARTITION WALLS dividing Keep into 5 spacious rooms (3-tile open doorways)
        int[] westWallYs = { 0, 6, 8, 14 };
        foreach (int gy in westWallYs)
            PlaceWall($"IntWall_W_{gy}", walls, wallSE, 9.5f, gy + 0.5f, -10);

        int[] nwWallXs = { 0, 2, 7 };
        foreach (int gx in nwWallXs)
            PlaceWall($"IntWall_NW_{gx}", walls, wallSW, gx + 0.5f, 7.5f, -10);

        int[] eastWallYs = { 0, 2, 8, 10, 12, 18, 20 };
        foreach (int gy in eastWallYs)
            PlaceWall($"IntWall_E_{gy}", walls, wallSE, 21.5f, gy + 0.5f, -10);

        int[] neWallXs = { 22, 24, 28, 30 };
        foreach (int gx in neWallXs)
            PlaceWall($"IntWall_NE_{gx}", walls, wallSW, gx + 0.5f, 10.5f, -10);

        // 5. ROOM 1 — CENTRAL CHAMPION HALL
        PlaceProp("ChampionThrone", props, throneSprite, 15.5f, 2.2f, 1.18f, false);
        Vector2[] pillars =
        {
            new Vector2(12.2f, 6.8f),  new Vector2(18.8f, 6.8f),
            new Vector2(12.2f, 14.2f), new Vector2(18.8f, 14.2f),
            new Vector2(12.2f, 18.8f), new Vector2(18.8f, 18.8f),
        };
        for (int i = 0; i < pillars.Length; i++)
            PlaceProp($"Pillar_{i + 1}", props, pillarSprite, pillars[i].x, pillars[i].y, 1.18f, false);

        Vector2[] braziers =
        {
            new Vector2(13.0f, 1.8f),  new Vector2(18.0f, 1.8f),
            new Vector2(13.0f, 8.8f),  new Vector2(18.0f, 8.8f),
            new Vector2(13.0f, 16.4f), new Vector2(18.0f, 16.4f),
            new Vector2(2.2f, 9.6f),   new Vector2(2.2f, 13.4f),
            new Vector2(24.2f, 2.0f),  new Vector2(28.8f, 2.0f),
        };
        for (int i = 0; i < braziers.Length; i++)
            PlaceProp($"Brazier_{i + 1}", props, brazierSprite, braziers[i].x, braziers[i].y, 0.76f, false);

        if (lampSprite != null)
        {
            Vector2[] lamps =
            {
                new Vector2(4.2f, 9.6f),  new Vector2(4.2f, 13.4f),
                new Vector2(13.0f, 19.6f), new Vector2(18.0f, 19.6f),
                new Vector2(24.0f, 12.6f), new Vector2(29.8f, 12.6f),
            };
            for (int i = 0; i < lamps.Length; i++)
                PlaceProp($"Lamp_{i + 1}", props, lampSprite, lamps[i].x, lamps[i].y, 0.80f, false);
        }

        // 6. ROOM 2 — NW TOURNAMENT STRATEGY & BRACKET ROOM
        PlaceProp("WarTable", props, warTableSprite, 4.8f, 3.6f, 1.02f, false);
        PlaceProp("Shelf_1", props, shelfSprite, 2.0f, 1.2f, 0.94f, false);
        PlaceProp("Shelf_2", props, shelfSprite, 4.8f, 1.2f, 0.94f, false);
        PlaceProp("Shelf_3", props, shelfSprite, 7.6f, 1.2f, 0.94f, true);
        PlaceProp("Bench_Strat", props, benchRedSprite, 1.8f, 5.4f, 0.96f, false);

        // 7. ROOM 3 — NE CHAMPION REWARD VAULT (with clear walkway to Basement door at 26.5, 0.75!)
        PlaceProp("Chest_1", props, chestSprite, 23.8f, 4.0f, 0.92f, false);
        PlaceProp("Chest_2", props, chestSprite, 29.6f, 3.2f, 0.92f, true);
        PlaceProp("Chest_3", props, chestSprite, 29.6f, 5.4f, 0.92f, true);
        PlaceProp("Chest_4", props, chestSprite, 29.6f, 7.6f, 0.92f, true);
        PlaceProp("Shelf_Vault", props, shelfSprite, 23.4f, 8.2f, 0.90f, false);

        // 8. ROOM 4 — SE CHAMPIONS' LOUNGE
        PlaceProp("WarTable_Lounge", props, warTableSprite, 26.8f, 15.8f, 1.02f, false);
        PlaceProp("Bench_L1", props, benchRedSprite, 24.2f, 13.6f, 0.98f, false);
        PlaceProp("Bench_L2", props, benchRedSprite, 29.4f, 13.6f, 0.98f, true);
        PlaceProp("Bench_L3", props, benchRedSprite, 24.2f, 18.6f, 0.98f, false);
        PlaceProp("Bench_L4", props, benchRedSprite, 29.4f, 18.6f, 0.98f, true);

        // 9. ROOM 5 — WEST ENTRY & SOUTH PROMENADE
        PlaceProp("Bench_W1", props, benchRedSprite, 5.8f, 14.8f, 0.98f, false);
        PlaceProp("Bench_W2", props, benchRedSprite, 3.6f, 18.6f, 0.98f, false);
        PlaceProp("Bench_S1", props, benchRedSprite, 8.2f, 18.6f, 0.98f, false);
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
        Transform champ = transform.Find("ArenaChampion_NPC");
        if (champ != null)
        {
            Vector2 lp = ChampionLocal;
            champ.localPosition = new Vector3(lp.x, lp.y, champ.localPosition.z);
            if (champ.TryGetComponent(out SpriteRenderer sr))
                sr.sortingOrder = -Mathf.RoundToInt(lp.y * sortScale);
        }
    }

    public void RefreshCollisionFromScene(bool syncVisuals = true)
    {
        _obstacles.Clear();
        _wallRects.Clear();

        // Interior partition wall collision strips (matching exact wide doorway gaps!)
        _wallRects.Add(new Rect(9.05f, 0.0f, 0.90f, 2.2f));
        _wallRects.Add(new Rect(9.05f, 6.0f, 0.90f, 3.8f));
        _wallRects.Add(new Rect(9.05f, 13.6f, 0.90f, 2.3f));

        _wallRects.Add(new Rect(0.0f, 7.05f, 3.8f, 0.90f));
        _wallRects.Add(new Rect(6.9f, 7.05f, 2.8f, 0.90f));

        _wallRects.Add(new Rect(21.05f, 0.0f, 0.90f, 3.8f));
        _wallRects.Add(new Rect(21.05f, 7.5f, 0.90f, 6.3f));
        _wallRects.Add(new Rect(21.05f, 17.5f, 0.90f, 4.5f));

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
        if (baseName.StartsWith("ChampionThrone")) return TileMapLiveSync25D.PropSpec.Solid(1.25f, 0.90f, 1.18f);
        if (baseName.StartsWith("Pillar")) return TileMapLiveSync25D.PropSpec.Solid(0.45f, 0.45f, 1.18f);
        if (baseName.StartsWith("Brazier")) return TileMapLiveSync25D.PropSpec.Solid(0.38f, 0.38f, 0.76f);
        if (baseName.StartsWith("Lamp")) return TileMapLiveSync25D.PropSpec.Solid(0.32f, 0.32f, 0.80f);
        if (baseName.StartsWith("WarTable")) return TileMapLiveSync25D.PropSpec.Solid(1.05f, 0.78f, 1.02f);
        if (baseName.StartsWith("Shelf")) return TileMapLiveSync25D.PropSpec.Solid(0.75f, 0.55f, 0.92f);
        if (baseName.StartsWith("Chest")) return TileMapLiveSync25D.PropSpec.Solid(0.62f, 0.55f, 0.92f);
        if (baseName.StartsWith("Bench")) return TileMapLiveSync25D.PropSpec.Solid(0.68f, 0.54f, 0.98f);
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
