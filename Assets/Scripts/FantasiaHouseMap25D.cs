using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Modular 2:1 dimetric isometric builder for the player's cozy wooden cottage in Fantasia
/// (14x10 spacious rustic timber room), built entirely from authentic game pixel-art assets
/// in Assets/Sprites/FantasiaHouseTiles/, GoldShopTiles/, and FantasiaForest/.
/// </summary>
[DisallowMultipleComponent]
public class FantasiaHouseMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Grid Size")]
    [SerializeField] private int mapWidth = 14;
    [SerializeField] private int mapHeight = 10;
    [SerializeField] private float tileStepX = 1.26f;
    [SerializeField] private float tileStepY = 0.63f;
    [SerializeField] private float sortScale = 100f;
    [SerializeField] private Material spriteMaterial;

    [Header("Floors")]
    [SerializeField] private Sprite floorOak0;
    [SerializeField] private Sprite floorOak1;
    [SerializeField] private Sprite floorOakDark;

    [Header("Walls & Doors")]
    [SerializeField] private Sprite wallSE;
    [SerializeField] private Sprite wallSW;
    [SerializeField] private Sprite wallWindowSE;
    [SerializeField] private Sprite wallWindowSW;
    [SerializeField] private Sprite doorSE;

    [Header("Cottage Furniture & Decor")]
    [SerializeField] private Sprite propDoormat;
    [SerializeField] private Sprite propRugGreen;
    [SerializeField] private Sprite propBed;
    [SerializeField] private Sprite propNightstand;
    [SerializeField] private Sprite propChest;
    [SerializeField] private Sprite propWardrobe;
    [SerializeField] private Sprite propFireplace;
    [SerializeField] private Sprite propBookshelf;
    [SerializeField] private Sprite propTeaTable;
    [SerializeField] private Sprite propStoolWood;
    [SerializeField] private Sprite propCrates;
    [SerializeField] private Sprite propPlant;

    [Header("Fantasia Pixel Foliage")]
    [SerializeField] private Sprite decorFern;
    [SerializeField] private Sprite decorFrond;
    [SerializeField] private Sprite decorVine;
    [SerializeField] private Sprite decorShrub;
    [SerializeField] private Sprite decorWhiteFlower;
    [SerializeField] private Sprite decorOrangeFlower;
    [SerializeField] private Sprite decorPinkFlower;

    private const string GeneratedContainerName = "GeneratedFantasiaHouse";

    private readonly List<TileMapLiveSync25D.GridRect> _obstacles = new List<TileMapLiveSync25D.GridRect>();
    private bool _collisionBuilt;
    private Transform _cachedWardrobeTransform;

    public Vector2 ExitTriggerLocal => GridToLocal(0.25f, 4.5f);
    public Vector2 ExitSpawnLocal => GridToLocal(1.55f, 4.5f);
    public Vector2 WardrobeLocalPosition
    {
        get
        {
            if (_cachedWardrobeTransform == null)
                _cachedWardrobeTransform = transform.Find(GeneratedContainerName + "/Props/Wardrobe");
            if (_cachedWardrobeTransform != null)
                return new Vector2(_cachedWardrobeTransform.localPosition.x, _cachedWardrobeTransform.localPosition.y);
            return GridToLocal(5.5f, 1.05f);
        }
    }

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

        // 1. Warm honey-oak wooden floor with dark walnut border band
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int sx = Mathf.Max(0, sum - (mapHeight - 1));
            int ex = Mathf.Min(mapWidth - 1, sum);
            for (int gx = sx; gx <= ex; gx++)
            {
                int gy = sum - gx;
                bool border = gx == 0 || gy == 0 || gx == mapWidth - 1 || gy == mapHeight - 1;
                Sprite s = border && floorOakDark != null
                    ? floorOakDark
                    : (((gx + gy) % 2 == 0) ? floorOak0 : floorOak1);
                CreateSprite($"T_{gx}_{gy}", terrain, s, GridToLocal(gx, gy), 1f, -20000 + sum * 2, false);
            }
        }

        // 2. Floor decor (woven doormat at arched door + mossy sage-green hearth rug!)
        CreateSprite("Doormat", decor, propDoormat, GridToLocal(0.55f, 4.5f), 0.98f, -15000, false);
        CreateSprite("Rug_Hearth", decor, propRugGreen, GridToLocal(8.2f, 5.8f), 1.48f, -14800, false);

        // 3. Rustic log-cabin walls, glowing amber sunlit windows & arched wreath door
        for (int gy = 0; gy < mapHeight; gy += 2)
        {
            Sprite ws;
            if (gy == 4) ws = doorSE;
            else if (gy == 2) ws = wallWindowSE;
            else ws = wallSE;
            PlaceWall($"Wall_L_{gy}", walls, ws, -0.5f, gy + 0.5f, -24);
        }
        for (int gx = 0; gx < mapWidth; gx += 2)
        {
            Sprite ws = (gx == 2 || gx == 4) ? wallWindowSW : wallSW;
            PlaceWall($"Wall_R_{gx}", walls, ws, gx + 0.5f, -0.5f, -24);
        }

        // Hanging pixel-art forest vines draping cleanly ON the cottage walls (behind furniture!)
        PlaceWallOffset("Vine_L1", walls, decorVine, -0.45f, 1.3f, new Vector2(0.05f, 0.85f), 220);
        PlaceWallOffset("Vine_R1", walls, decorVine, 4.8f, -0.45f, new Vector2(0f, 0.88f), 220);
        PlaceWallOffset("Vine_R2", walls, decorVine, 10.6f, -0.45f, new Vector2(0f, 0.85f), 220);

        // 4. Bedroom nook (NW)
        PlaceProp("Bed", props, propBed, 2.5f, 1.75f, 1.00f, false);
        PlaceProp("Nightstand", props, propNightstand, 1.15f, 2.55f, 0.98f, false);
        PlaceProp("Chest", props, propChest, 3.85f, 2.95f, 0.92f, false);
        PlaceProp("Wardrobe", props, propWardrobe, 5.5f, 1.05f, 0.98f, false);

        // 5. Hearth fireplace & apothecary library (NE)
        PlaceProp("Fireplace", props, propFireplace, 8.4f, 1.3f, 1.02f, false);
        PlaceProp("Bookshelf", props, propBookshelf, 11.7f, 1.3f, 0.98f, false);
        PlaceProp("Stool_Hearth", props, propStoolWood, 9.6f, 2.8f, 0.95f, false);

        // 6. Cozy tea & dining corner on mossy rug (SE-center)
        PlaceProp("TeaTable", props, propTeaTable, 8.2f, 5.8f, 1.04f, false);
        PlaceProp("Stool_TeaL", props, propStoolWood, 6.45f, 6.3f, 0.92f, false);
        PlaceProp("Stool_TeaR", props, propStoolWood, 10.0f, 5.3f, 0.92f, false);

        // 7. Entrance & rustic greenery corners (authentic Fantasia pixel ferns & blooms!)
        PlaceProp("Plant_Door", props, propPlant, 0.85f, 2.95f, 0.92f, false);
        PlaceProp("Plant_SW", props, propPlant, 0.95f, 7.6f, 0.94f, false);
        PlaceProp("Crates_Corner", props, propCrates, 12.2f, 6.9f, 0.96f, false);
        PlaceProp("Crates_Entry", props, propCrates, 1.2f, 8.6f, 0.86f, true);
        PlaceProp("Fern_1", props, decorFern, 6.8f, 1.15f, 0.66f, false);
        PlaceProp("Frond_1", props, decorFrond, 12.8f, 2.25f, 0.64f, false);
        PlaceProp("Shrub_1", props, decorShrub, 12.6f, 4.4f, 0.66f, false);
        PlaceProp("Flower_W", props, decorWhiteFlower, 4.4f, 8.4f, 0.68f, false);
        PlaceProp("Flower_O", props, decorOrangeFlower, 10.8f, 8.3f, 0.68f, false);
        PlaceProp("Flower_P", props, decorPinkFlower, 2.4f, 8.2f, 0.68f, false);
        PlaceProp("Plant_SE", props, propPlant, 12.4f, 8.35f, 0.92f, false);

        RefreshCollisionFromScene(true);
    }

    public void RefreshCollisionFromScene(bool syncVisuals = true)
    {
        _obstacles.Clear();
        _cachedWardrobeTransform = transform.Find(GeneratedContainerName + "/Props/Wardrobe");
        Transform propsRoot = transform.Find(GeneratedContainerName + "/Props");
        bool synced = TileMapLiveSync25D.CollectLiveProps(
            propsRoot, LocalToGrid, ResolvePropSpec, _obstacles, sortScale, syncVisuals);
        if (!synced)
        {
            _obstacles.Add(new TileMapLiveSync25D.GridRect(0.55f, 1.70f, 1.95f, 3.15f));
            _obstacles.Add(new TileMapLiveSync25D.GridRect(1.55f, 3.65f, 0.65f, 2.85f));
            _obstacles.Add(new TileMapLiveSync25D.GridRect(3.25f, 4.45f, 2.40f, 3.55f));
            _obstacles.Add(new TileMapLiveSync25D.GridRect(4.75f, 6.25f, 0.35f, 1.75f));
            _obstacles.Add(new TileMapLiveSync25D.GridRect(7.35f, 9.45f, 0.35f, 2.15f));
            _obstacles.Add(new TileMapLiveSync25D.GridRect(10.8f, 12.6f, 0.35f, 2.05f));
            _obstacles.Add(new TileMapLiveSync25D.GridRect(7.15f, 9.25f, 4.95f, 6.65f));
            _obstacles.Add(new TileMapLiveSync25D.GridRect(0.35f, 1.35f, 2.45f, 3.40f));
            _obstacles.Add(new TileMapLiveSync25D.GridRect(0.40f, 1.50f, 7.10f, 8.10f));
            _obstacles.Add(new TileMapLiveSync25D.GridRect(11.45f, 12.95f, 6.15f, 7.6f));
            _obstacles.Add(new TileMapLiveSync25D.GridRect(11.9f, 13.0f, 7.8f, 8.9f));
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
        if (baseName.StartsWith("Fern") || baseName.StartsWith("Frond") ||
            baseName.StartsWith("Shrub") || baseName.StartsWith("Flower") ||
            baseName.StartsWith("Stool") || baseName.StartsWith("Crates_Entry"))
            return TileMapLiveSync25D.PropSpec.NonSolid(0);
        if (baseName.StartsWith("Nightstand")) return TileMapLiveSync25D.PropSpec.Solid(0.55f, 0.58f, 0.98f);
        if (baseName.StartsWith("Bed")) return TileMapLiveSync25D.PropSpec.Solid(1.02f, 1.05f, 1.00f);
        if (baseName.StartsWith("Chest")) return TileMapLiveSync25D.PropSpec.Solid(0.58f, 0.55f, 0.92f);
        if (baseName.StartsWith("Wardrobe")) return TileMapLiveSync25D.PropSpec.Solid(0.72f, 0.68f, 0.98f);
        if (baseName.StartsWith("Fireplace")) return TileMapLiveSync25D.PropSpec.Solid(1.00f, 0.88f, 1.02f);
        if (baseName.StartsWith("Bookshelf")) return TileMapLiveSync25D.PropSpec.Solid(0.88f, 0.82f, 0.98f);
        if (baseName.StartsWith("TeaTable")) return TileMapLiveSync25D.PropSpec.Solid(1.00f, 0.82f, 1.04f);
        if (baseName.StartsWith("Plant")) return TileMapLiveSync25D.PropSpec.Solid(0.50f, 0.50f, 0.92f);
        if (baseName.StartsWith("Crates")) return TileMapLiveSync25D.PropSpec.Solid(0.72f, 0.70f, 0.96f);
        return TileMapLiveSync25D.PropSpec.Solid(0.50f, 0.50f, 0.95f);
    }

    public bool IsWalkableLocal(Vector2 localPos)
    {
        EnsureCollisionTable();
        Vector2 g = LocalToGrid(localPos);
        if (g.x < -0.1f || g.x > mapWidth - 0.85f || g.y < 0.0f || g.y > mapHeight - 0.8f)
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

    private void PlaceWall(string n, Transform p, Sprite s, float gx, float gy, int bias)
    {
        Vector2 pos = GridToLocal(gx, gy);
        CreateSprite(n, p, s, pos, 1f, -Mathf.RoundToInt(pos.y * sortScale) + bias, false);
    }

    private void PlaceWallOffset(string n, Transform p, Sprite s, float gx, float gy, Vector2 offset, int bias)
    {
        Vector2 basePos = GridToLocal(gx, gy);
        CreateSprite(n, p, s, basePos + offset, 0.72f, -Mathf.RoundToInt(basePos.y * sortScale) + bias, false);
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
