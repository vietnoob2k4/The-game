using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Grand 20x14 2:1 dimetric isometric interior map for the Royal Colosseum Keep ("Đại điện Đấu trường")
/// inside FantasiaArenaRoot's north castle (Arena_Royal_Viewing_Keep).
/// Matches the crimson-and-gold palette of arena_royal_box.png and houses Nữ Hoàng Đấu Trường (ArenaChampion_NPC).
/// Supports live Scene edits via TileMapLiveSync25D.
/// </summary>
[DisallowMultipleComponent]
public class FantasiaArenaKeepMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Grid Size")]
    [SerializeField] private int mapWidth = 20;
    [SerializeField] private int mapHeight = 14;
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

    private readonly List<TileMapLiveSync25D.GridRect> _obstacles = new List<TileMapLiveSync25D.GridRect>();
    private bool _collisionBuilt;

    public Vector2 ExitTriggerLocal => GridToLocal(0.25f, 6.5f);
    public Vector2 ExitSpawnLocal => GridToLocal(1.90f, 6.5f);
    public Vector2 ThroneLocal => GridToLocal(10.5f, 1.85f);
    public Vector2 ChampionLocal => GridToLocal(10.5f, 3.65f);
    public Vector2 CenterLocal => GridToLocal(mapWidth * 0.5f, mapHeight * 0.5f);
    public Vector2 BasementDoorLocalPosition => GridToLocal(14.5f, 0.75f);
    public Vector2 BasementExitSpawnLocalPosition => GridToLocal(14.5f, 2.0f);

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

        // 1. Cream marble hall floor with crimson-gold border band, throne dais & central medallion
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
                if (isCenterMedallion && floorMedallion != null) s = floorMedallion;
                else if (isDais && floorDiamond != null) s = floorDiamond;
                else if (isBorder && floorBorder != null) s = floorBorder;
                else s = floorMarble != null ? floorMarble : floorBorder;

                CreateSprite($"T_{gx}_{gy}", terrain, s, GridToLocal(gx, gy), 1f, -20000 + sum * 2, false);
            }
        }

        // 2. Seamless royal crimson-and-gold velvet carpet runners meeting at (10.5, 6.5)
        for (int i = 0; i <= 10; i++)
        {
            float gx = 0.5f + i;
            CreateSprite($"Carpet_X_{i}", decor, carpetCrimson, GridToLocal(gx, 6.5f), 1.0f, -15000 + i, false);
        }
        for (int j = 0; j <= 9; j++)
        {
            float gy = 2.5f + j;
            if (Mathf.Abs(gy - 6.5f) < 0.01f) continue;
            CreateSprite($"Carpet_Y_{j}", decor, carpetCrimson, GridToLocal(10.5f, gy), 1.0f, -14800 + j, false);
        }

        // 3. Cream limestone walls with crimson heraldic banners & warm gothic stained-glass windows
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
            if (gx == 14 && basementDoorSW != null) ws = basementDoorSW;
            else if (gx == 4 || gx == 8 || gx == 12 || gx == 16) ws = wallWindowSW;
            else ws = wallSW;
            PlaceWall($"Wall_R_{gx}", walls, ws, gx + 0.5f, -0.5f, -24);
        }

        // 4. Grand Crimson & Gold Arena Champion Throne on the inlaid marble dais
        PlaceProp("ChampionThrone", props, throneSprite, 10.5f, 1.85f, 1.14f, false);

        // 5. Symmetrical ivory-and-gold colonnade framing a wide central dueling court
        Vector2[] pillars =
        {
            new Vector2(6.5f, 4.2f),  new Vector2(14.5f, 4.2f),
            new Vector2(6.5f, 9.2f),  new Vector2(14.5f, 9.2f),
            new Vector2(6.5f, 12.2f), new Vector2(14.5f, 12.2f),
        };
        for (int i = 0; i < pillars.Length; i++)
        {
            PlaceProp($"Pillar_{i + 1}", props, pillarSprite, pillars[i].x, pillars[i].y, 1.16f, false);
        }

        // 6. Roaring bronze colosseum braziers illuminating the throne dais, nave & entrance
        Vector2[] braziers =
        {
            new Vector2(8.2f, 2.0f),  new Vector2(12.8f, 2.0f),
            new Vector2(8.0f, 5.1f),  new Vector2(13.0f, 5.1f),
            new Vector2(8.0f, 10.4f), new Vector2(13.0f, 10.4f),
            new Vector2(1.9f, 5.0f),  new Vector2(1.9f, 8.0f),
        };
        for (int i = 0; i < braziers.Length; i++)
        {
            PlaceProp($"Brazier_{i + 1}", props, brazierSprite, braziers[i].x, braziers[i].y, 0.74f, false);
        }

        // 7. Wrought-iron royal hall lamps flanking the entrance hall & south grand nave
        if (lampSprite != null)
        {
            Vector2[] lamps =
            {
                new Vector2(3.4f, 5.0f), new Vector2(3.4f, 8.0f),
                new Vector2(8.0f, 12.2f), new Vector2(13.0f, 12.2f),
            };
            for (int i = 0; i < lamps.Length; i++)
            {
                PlaceProp($"Lamp_{i + 1}", props, lampSprite, lamps[i].x, lamps[i].y, 0.78f, false);
            }
        }

        // 8. North-West Wing: Gladiator Strategy & Tournament Bracket Study
        PlaceProp("WarTable", props, warTableSprite, 3.8f, 2.9f, 0.98f, false);
        PlaceProp("Shelf_1", props, shelfSprite, 1.9f, 1.0f, 0.92f, false);
        PlaceProp("Shelf_2", props, shelfSprite, 4.9f, 1.0f, 0.92f, false);

        // 9. North-East Wing: Champion Reward Vault
        PlaceProp("Chest_1", props, chestSprite, 15.8f, 1.5f, 0.90f, false);
        PlaceProp("Chest_2", props, chestSprite, 17.5f, 1.5f, 0.90f, false);
        PlaceProp("Chest_3", props, chestSprite, 18.2f, 3.2f, 0.90f, true);
        PlaceProp("Shelf_3", props, shelfSprite, 16.0f, 4.2f, 0.88f, true);

        // 10. Crimson velvet audience benches & ornamental floral urns
        PlaceProp("Bench_W1", props, benchRedSprite, 3.4f, 9.6f, 0.96f, false);
        PlaceProp("Bench_W2", props, benchRedSprite, 4.8f, 11.4f, 0.96f, false);
        PlaceProp("Bench_E1", props, benchRedSprite, 16.6f, 9.0f, 0.96f, true);
        PlaceProp("Bench_E2", props, benchRedSprite, 15.6f, 11.4f, 0.96f, true);

        Vector2[] urns =
        {
            new Vector2(0.95f, 2.2f),  new Vector2(0.95f, 11.8f),
            new Vector2(18.6f, 11.8f), new Vector2(18.6f, 6.2f),
            new Vector2(6.5f, 1.2f),   new Vector2(13.4f, 1.2f),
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
        if (baseName.StartsWith("ChampionThrone")) return TileMapLiveSync25D.PropSpec.Solid(1.25f, 0.90f, 1.14f);
        if (baseName.StartsWith("Pillar")) return TileMapLiveSync25D.PropSpec.Solid(0.45f, 0.45f, 1.16f);
        if (baseName.StartsWith("Brazier")) return TileMapLiveSync25D.PropSpec.Solid(0.38f, 0.38f, 0.74f);
        if (baseName.StartsWith("Lamp")) return TileMapLiveSync25D.PropSpec.Solid(0.32f, 0.32f, 0.78f);
        if (baseName.StartsWith("WarTable")) return TileMapLiveSync25D.PropSpec.Solid(1.05f, 0.78f, 0.98f);
        if (baseName.StartsWith("Shelf")) return TileMapLiveSync25D.PropSpec.Solid(0.75f, 0.55f, 0.92f);
        if (baseName.StartsWith("Chest")) return TileMapLiveSync25D.PropSpec.Solid(0.62f, 0.55f, 0.90f);
        if (baseName.StartsWith("Bench")) return TileMapLiveSync25D.PropSpec.Solid(0.68f, 0.54f, 0.96f);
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
