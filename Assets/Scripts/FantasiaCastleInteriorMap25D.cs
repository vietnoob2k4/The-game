using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Grand 20x14 2:1 dimetric isometric interior map for Fantasia's Royal Castle ("Lâu đài Hoàng gia").
/// Palette and assets match city_castle_00.png: cream ashlar limestone walls, cobalt-blue & antique-gold
/// velvet carpets and banners, warm amber gothic stained-glass windows, marble colonnade pillars,
/// roaring bronze braziers, Royal Council Strategy Study (NW), and Royal Treasury Wing (NE).
/// Supports live Scene edits via TileMapLiveSync25D.
/// </summary>
[DisallowMultipleComponent]
public class FantasiaCastleInteriorMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Grid Size")]
    [SerializeField] private int mapWidth = 20;
    [SerializeField] private int mapHeight = 14;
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

    private readonly List<TileMapLiveSync25D.GridRect> _obstacles = new List<TileMapLiveSync25D.GridRect>();
    private bool _collisionBuilt;

    public Vector2 ExitTriggerLocal => GridToLocal(0.25f, 6.5f);
    public Vector2 ExitSpawnLocal => GridToLocal(1.85f, 6.5f);
    public Vector2 ThroneLocal => GridToLocal(10.5f, 1.85f);

    public Vector2[] RoyalGuardPositionsLocal => new[]
    {
        GridToLocal(8.3f, 2.85f),
        GridToLocal(12.7f, 2.85f),
        GridToLocal(3.25f, 5.15f),
        GridToLocal(3.25f, 7.85f),
    };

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

    public void BuildMap()
    {
        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        GameObject root = new GameObject(GeneratedContainerName);
        root.transform.SetParent(transform, false);
        Transform terrain = new GameObject("Terrain").transform; terrain.SetParent(root.transform, false);
        Transform decor = new GameObject("FloorDecor").transform; decor.SetParent(root.transform, false);
        Transform walls = new GameObject("Walls").transform; walls.SetParent(root.transform, false);
        Transform props = new GameObject("Props").transform; props.SetParent(root.transform, false);

        // 1. Cream marble hall floor with cobalt-and-gold border band & inlaid diamond dais
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int sx = Mathf.Max(0, sum - (mapHeight - 1));
            int ex = Mathf.Min(mapWidth - 1, sum);
            for (int gx = sx; gx <= ex; gx++)
            {
                int gy = sum - gx;
                bool isBorder = gx == 0 || gy == 0 || gx == mapWidth - 1 || gy == mapHeight - 1;
                bool isDais = gx >= 8 && gx <= 13 && gy >= 1 && gy <= 3;
                bool isCenterMedallion = (gx == 10 || gx == 11) && (gy == 6 || gy == 7);
                Sprite s;
                if (isDais && floorDiamond != null) s = floorDiamond;
                else if (isCenterMedallion && floorDiamond != null) s = floorDiamond;
                else if (isBorder && floorBorder != null) s = floorBorder;
                else s = floorMarble != null ? floorMarble : floorBorder;

                CreateSprite($"T_{gx}_{gy}", terrain, s, GridToLocal(gx, gy), 1f, -20000 + sum * 2, false);
            }
        }

        // 2. Seamless royal cobalt-blue & antique-gold velvet carpet runners
        // Exact integer+0.5f alignment so cross-aisle and throne nave lock edge-to-edge at (10.5, 6.5)!
        for (int i = 0; i <= 10; i++)
        {
            float gx = 0.5f + i;
            CreateSprite($"Carpet_X_{i}", decor, carpetRoyal, GridToLocal(gx, 6.5f), 1.0f, -15000 + i, false);
        }
        // Grand throne nave carpet descending from the dais to the south hall gallery
        for (int j = 0; j <= 9; j++)
        {
            float gy = 2.5f + j;
            if (Mathf.Abs(gy - 6.5f) < 0.01f) continue; // Already laid at cross-junction (10.5, 6.5)
            CreateSprite($"Carpet_Y_{j}", decor, carpetRoyal, GridToLocal(10.5f, gy), 1.0f, -14800 + j, false);
        }

        // 3. Cream limestone walls alternating heraldic blue banners & amber gothic stained-glass windows
        for (int gy = 0; gy < mapHeight; gy += 2)
        {
            Sprite ws;
            if (gy == 6) ws = doorSE;
            else if (gy == 2 || gy == 10) ws = wallWindowSE;
            else ws = wallSE;
            PlaceWall($"Wall_L_{gy}", walls, ws, -0.5f, gy + 0.5f, -24);
        }
        for (int gx = 0; gx < mapWidth; gx += 2)
        {
            Sprite ws;
            if (gx == 4 || gx == 8 || gx == 12 || gx == 16) ws = wallWindowSW;
            else ws = wallSW;
            PlaceWall($"Wall_R_{gx}", walls, ws, gx + 0.5f, -0.5f, -24);
        }

        // 4. Grand Royal Throne centerpiece on inlaid marble dais
        PlaceProp("RoyalThrone", props, throneSprite, 10.5f, 1.85f, 1.12f, false);

        // 5. Symmetrical ivory-and-gold colonnade framing the central nave
        Vector2[] pillars =
        {
            new Vector2(7.5f, 4.2f),  new Vector2(13.5f, 4.2f),
            new Vector2(7.5f, 8.8f),  new Vector2(13.5f, 8.8f),
            new Vector2(7.5f, 12.2f), new Vector2(13.5f, 12.2f),
        };
        for (int i = 0; i < pillars.Length; i++)
        {
            PlaceProp($"Pillar_{i + 1}", props, pillarSprite, pillars[i].x, pillars[i].y, 1.18f, false);
        }

        // 6. Roaring bronze royal braziers illuminating the dais, nave & doorway
        Vector2[] braziers =
        {
            new Vector2(8.3f, 1.5f),  new Vector2(12.7f, 1.5f),
            new Vector2(8.4f, 5.2f),  new Vector2(12.6f, 5.2f),
            new Vector2(8.4f, 10.4f), new Vector2(12.6f, 10.4f),
            new Vector2(1.9f, 5.1f),  new Vector2(1.9f, 7.9f),
        };
        for (int i = 0; i < braziers.Length; i++)
        {
            PlaceProp($"Brazier_{i + 1}", props, brazierSprite, braziers[i].x, braziers[i].y, 0.72f, false);
        }

        // 7. North-West Wing: Royal Council & Strategy Study
        PlaceProp("WarTable", props, warTableSprite, 4.2f, 2.9f, 0.96f, false);
        PlaceProp("Shelf_1", props, shelfSprite, 2.2f, 1.0f, 0.92f, false);
        PlaceProp("Shelf_2", props, shelfSprite, 5.2f, 1.0f, 0.92f, false);

        // 8. North-East Wing: Royal Treasury Vault
        PlaceProp("Chest_1", props, chestSprite, 15.6f, 1.5f, 0.88f, false);
        PlaceProp("Chest_2", props, chestSprite, 17.3f, 1.5f, 0.88f, false);
        PlaceProp("Chest_3", props, chestSprite, 18.0f, 3.1f, 0.88f, true);
        PlaceProp("Shelf_3", props, shelfSprite, 15.8f, 4.8f, 0.88f, true);

        // 9. Side Gallery Benches & Ornamental Flower Urns
        PlaceProp("Bench_W1", props, benchSprite, 3.6f, 9.6f, 0.88f, false);
        PlaceProp("Bench_W2", props, benchSprite, 5.2f, 11.4f, 0.88f, false);
        PlaceProp("Bench_E1", props, benchSprite, 16.4f, 8.6f, 0.88f, true);
        PlaceProp("Bench_E2", props, benchSprite, 15.4f, 11.2f, 0.88f, true);

        Vector2[] urns =
        {
            new Vector2(0.95f, 2.2f),   new Vector2(0.95f, 11.8f),
            new Vector2(18.6f, 11.8f),  new Vector2(18.6f, 6.2f),
            new Vector2(6.5f, 1.2f),    new Vector2(14.5f, 1.2f),
        };
        for (int i = 0; i < urns.Length; i++)
        {
            PlaceProp($"Urn_{i + 1}", props, urnSprite, urns[i].x, urns[i].y, 0.80f, false);
        }

        RefreshCollisionFromScene(true);
    }

    public void RefreshCollisionFromScene(bool syncVisuals = true)
    {
        _obstacles.Clear();
        Transform propsRoot = transform.Find(GeneratedContainerName + "/Props");
        bool synced = TileMapLiveSync25D.CollectLiveProps(
            propsRoot, LocalToGrid, ResolvePropSpec, _obstacles, sortScale, syncVisuals);
        if (!synced)
        {
            _obstacles.Add(new TileMapLiveSync25D.GridRect(9.2f, 11.8f, 0.8f, 2.7f));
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
        if (baseName.StartsWith("RoyalThrone")) return TileMapLiveSync25D.PropSpec.Solid(1.25f, 0.90f, 1.12f);
        if (baseName.StartsWith("Pillar")) return TileMapLiveSync25D.PropSpec.Solid(0.45f, 0.45f, 1.18f);
        if (baseName.StartsWith("Brazier")) return TileMapLiveSync25D.PropSpec.Solid(0.38f, 0.38f, 0.72f);
        if (baseName.StartsWith("WarTable")) return TileMapLiveSync25D.PropSpec.Solid(1.05f, 0.78f, 0.96f);
        if (baseName.StartsWith("Shelf")) return TileMapLiveSync25D.PropSpec.Solid(0.75f, 0.55f, 0.92f);
        if (baseName.StartsWith("Chest")) return TileMapLiveSync25D.PropSpec.Solid(0.62f, 0.55f, 0.88f);
        if (baseName.StartsWith("Bench")) return TileMapLiveSync25D.PropSpec.Solid(0.62f, 0.52f, 0.88f);
        if (baseName.StartsWith("Urn")) return TileMapLiveSync25D.PropSpec.Solid(0.40f, 0.40f, 0.80f);
        return TileMapLiveSync25D.PropSpec.Solid(0.45f, 0.45f, 1.0f);
    }

    public bool IsWalkableLocal(Vector2 localPos)
    {
        EnsureCollisionTable();
        Vector2 g = LocalToGrid(localPos);
        if (g.x < -0.15f || g.x > mapWidth - 0.80f || g.y < 0.05f || g.y > mapHeight - 0.75f)
            return false;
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
