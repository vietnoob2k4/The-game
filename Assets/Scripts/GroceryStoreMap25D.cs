using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds a spacious 14x10 Vietnamese grocery store (tiệm tạp hóa) using the Fantasia-style
/// modular 2:1 isometric tilemap architecture: red-brick sidewalk entrance with blue-white
/// striped awning, snack/noodle shelves, center gondolas, glowing beverage fridges,
/// wooden checkout counter with green dial scale, rice sacks, stools & Shopkeeper_NPC.
/// </summary>
[DisallowMultipleComponent]
public class GroceryStoreMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Map Size (Isometric Grid)")]
    [SerializeField, Min(10)] private int mapWidth = 14;
    [SerializeField, Min(8)] private int mapHeight = 10;
    [SerializeField] private float tileStepX = 1.26f;
    [SerializeField] private float tileStepY = 0.63f;
    [SerializeField] private float sortScale = 100f;

    [Header("Material")]
    [SerializeField] private Material spriteMaterial;

    [Header("Floors")]
    [SerializeField] private Sprite floorSidewalk;
    [SerializeField] private Sprite floorTactile;
    [SerializeField] private Sprite floorShop0;
    [SerializeField] private Sprite floorShop1;

    [Header("Walls & Awning")]
    [SerializeField] private Sprite wallPlainSW;
    [SerializeField] private Sprite wallWindowSW;
    [SerializeField] private Sprite wallNoticeSW;
    [SerializeField] private Sprite wallSachetsSW;
    [SerializeField] private Sprite wallLowSE;
    [SerializeField] private Sprite awningSE;

    [Header("Props")]
    [SerializeField] private Sprite propDoormat;
    [SerializeField] private Sprite propPlant;
    [SerializeField] private Sprite propBoxes;
    [SerializeField] private Sprite propWaterDispenser;
    [SerializeField] private Sprite propShelfTall;
    [SerializeField] private Sprite propGondolaLow;
    [SerializeField] private Sprite propDrinkFridge;
    [SerializeField] private Sprite propCheckoutCounter;
    [SerializeField] private Sprite propRedSnackRack;
    [SerializeField] private Sprite propRiceSacks;
    [SerializeField] private Sprite propBeverageCrates;
    [SerializeField] private Sprite propBlueStool;

    private const string GeneratedContainerName = "GeneratedGrocery";

    private readonly List<TileMapLiveSync25D.GridRect> _obstacles = new List<TileMapLiveSync25D.GridRect>();
    private readonly List<TileMapLiveSync25D.WallSegment> _wallSegments = new List<TileMapLiveSync25D.WallSegment>();
    private bool _collisionBuilt;

    // Interaction anchors in local plane space (single source of truth)
    public Vector2 ExitDoorTriggerLocal => GridToLocal(0.5f, 5.1f);
    public Vector2 ExitDoorSpawnLocal => GridToLocal(2.7f, 5.1f);
    public Vector2 ShopkeeperNpcLocal => GridToLocal(10.8f, 5.3f);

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

    public void BuildStore()
    {
        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        if (floorShop0 == null) return;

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
                if (gx == 0) s = (gy >= 4 && gy <= 6 && floorTactile != null) ? floorTactile : floorSidewalk;
                else if (gx == 1) s = floorSidewalk;
                else s = ((gx + gy) % 2 == 0 || floorShop1 == null) ? floorShop0 : floorShop1;
                CreateSprite($"T_{gx}_{gy}", terrain, s, GridToLocal(gx, gy), 1f, -20000 + sum * 2, false);
            }
        }

        CreateSprite("Mat_Entrance", decor, propDoormat, GridToLocal(2.0f, 5.1f), 0.96f, -15000, false);

        // Back wall (gy = -0.5, gx = 2..14) — pure authentic pixel-art walls (no vector notice wall!)
        PlaceWall("Wall_B_0", walls, wallPlainSW, 2.5f, -0.5f, -24);
        PlaceWall("Wall_B_1", walls, wallPlainSW, 4.5f, -0.5f, -24);
        PlaceWall("Wall_B_Win1", walls, wallWindowSW, 6.5f, -0.5f, -24);
        PlaceWall("Wall_B_3", walls, wallPlainSW, 8.5f, -0.5f, -24);
        PlaceWall("Wall_B_4", walls, wallPlainSW, 10.5f, -0.5f, -24);
        PlaceWall("Wall_B_Win2", walls, wallWindowSW, 12.5f, -0.5f, -24);

        // Storefront low divider walls along gx = 1.5 (wide open entrance gy = 3.5..6.8!)
        PlaceWall("Front_L_0", walls, wallLowSE, 1.5f, 0.5f, -8);
        PlaceWall("Front_L_1", walls, wallLowSE, 1.5f, 2.5f, -8);
        PlaceWall("Front_L_2", walls, wallLowSE, 1.5f, 7.5f, -6);
        PlaceWall("Front_L_3", walls, wallLowSE, 1.5f, 8.5f, -6);

        // Blue-and-white striped overhead awning floating cleanly above the entrance
        if (awningSE != null)
        {
            Vector2 a1 = GridToLocal(1.25f, 4.5f) + new Vector2(0f, 1.15f);
            Vector2 a2 = GridToLocal(1.25f, 6.5f) + new Vector2(0f, 1.15f);
            CreateSprite("Awning_1", walls, awningSE, a1, 0.88f, 650, false);
            CreateSprite("Awning_2", walls, awningSE, a2, 0.88f, 650, false);
        }

        // Sidewalk props
        PlaceProp("Sidewalk_Plant", props, propPlant, 0.65f, 0.85f, 0.88f, false);
        PlaceProp("Sidewalk_SnackRack", props, propRedSnackRack, 0.75f, 2.2f, 0.95f, false);
        PlaceProp("Sidewalk_Stool", props, propBlueStool, 0.75f, 6.8f, 0.92f, false);
        PlaceProp("Sidewalk_Crates", props, propBeverageCrates, 0.65f, 8.2f, 0.94f, false);

        // Back wall tall shelves
        PlaceProp("Shelf_1", props, propShelfTall, 3.2f, 0.75f, 0.98f, false);
        PlaceProp("Shelf_2", props, propShelfTall, 5.4f, 0.75f, 0.98f, false);
        PlaceProp("Shelf_3", props, propShelfTall, 7.6f, 0.75f, 0.98f, false);

        // Cold drink fridges & crates
        PlaceProp("DrinkFridge_1", props, propDrinkFridge, 10.2f, 0.85f, 0.98f, false);
        PlaceProp("DrinkFridge_2", props, propDrinkFridge, 11.7f, 0.85f, 0.98f, false);
        PlaceProp("Crates_Back", props, propBeverageCrates, 12.9f, 2.4f, 0.96f, false);
        PlaceProp("Boxes_Back", props, propBoxes, 12.8f, 3.8f, 0.84f, false);

        // 3 Center gondola display racks
        PlaceProp("Gondola_1", props, propGondolaLow, 5.6f, 3.8f, 0.96f, false);
        PlaceProp("Gondola_2", props, propGondolaLow, 5.6f, 6.7f, 0.96f, false);
        PlaceProp("Gondola_3", props, propGondolaLow, 8.5f, 3.8f, 0.96f, false);

        // Checkout counter, rice sacks & shop details
        PlaceProp("CheckoutCounter", props, propCheckoutCounter, 10.3f, 6.2f, 1.00f, false);
        PlaceProp("RiceSacks", props, propRiceSacks, 8.8f, 6.8f, 0.98f, false);
        PlaceProp("CounterStool", props, propBlueStool, 11.7f, 6.4f, 0.92f, false);
        PlaceProp("Boxes_Front", props, propBoxes, 3.1f, 8.2f, 0.84f, false);
        PlaceProp("SnackRack_Inner", props, propRedSnackRack, 7.2f, 8.4f, 0.94f, false);
        PlaceProp("Crates_Front", props, propBeverageCrates, 12.6f, 7.2f, 0.94f, false);
        PlaceProp("WaterDispenser", props, propWaterDispenser, 12.9f, 5.2f, 0.92f, false);
        PlaceProp("Plant_Inner", props, propPlant, 12.7f, 8.4f, 0.88f, false);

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
        if (baseName.StartsWith("Sidewalk_Plant") || baseName.StartsWith("Plant_")) return TileMapLiveSync25D.PropSpec.Solid(0.42f, 0.42f, 0.88f);
        if (baseName.StartsWith("Sidewalk_SnackRack") || baseName.StartsWith("SnackRack")) return TileMapLiveSync25D.PropSpec.Solid(0.42f, 0.42f, 0.95f);
        if (baseName.StartsWith("Sidewalk_Stool") || baseName.StartsWith("CounterStool")) return TileMapLiveSync25D.PropSpec.Solid(0.34f, 0.34f, 0.92f);
        if (baseName.StartsWith("Sidewalk_Crates") || baseName.StartsWith("Crates")) return TileMapLiveSync25D.PropSpec.Solid(0.46f, 0.46f, 0.95f);
        if (baseName.StartsWith("Shelf")) return TileMapLiveSync25D.PropSpec.Solid(0.75f, 0.56f, 0.98f);
        if (baseName.StartsWith("DrinkFridge")) return TileMapLiveSync25D.PropSpec.Solid(0.56f, 0.58f, 0.98f);
        if (baseName.StartsWith("Boxes")) return TileMapLiveSync25D.PropSpec.Solid(0.44f, 0.44f, 0.84f);
        if (baseName.StartsWith("Gondola")) return TileMapLiveSync25D.PropSpec.Solid(0.76f, 0.56f, 0.96f);
        if (baseName.StartsWith("CheckoutCounter")) return TileMapLiveSync25D.PropSpec.Solid(0.82f, 0.62f, 1.00f);
        if (baseName.StartsWith("RiceSacks")) return TileMapLiveSync25D.PropSpec.Solid(0.48f, 0.48f, 0.98f);
        if (baseName.StartsWith("WaterDispenser")) return TileMapLiveSync25D.PropSpec.Solid(0.42f, 0.42f, 0.92f);
        return TileMapLiveSync25D.PropSpec.Solid(0.45f, 0.45f, 0.94f);
    }

    private static TileMapLiveSync25D.WallSpec ResolveWallSpec(string baseName)
    {
        if (baseName.StartsWith("Front_L_")) return TileMapLiveSync25D.WallSpec.Interior(true, 0.95f, -7, true);
        if (baseName.StartsWith("Wall_B_")) return TileMapLiveSync25D.WallSpec.Ignore(true, -24);
        return TileMapLiveSync25D.WallSpec.Ignore(false);
    }

    private void AddFallbackObstacles()
    {
        _obstacles.Add(new TileMapLiveSync25D.GridRect(0.20f, 1.10f, 0.40f, 1.30f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(0.30f, 1.20f, 1.75f, 2.65f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(0.40f, 1.10f, 6.45f, 7.15f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(0.20f, 1.10f, 7.75f, 8.65f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(2.35f, 4.05f, 0.15f, 1.35f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(4.55f, 6.25f, 0.15f, 1.35f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(6.75f, 8.45f, 0.15f, 1.35f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(9.55f, 10.85f, 0.20f, 1.50f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(11.05f, 12.35f, 0.20f, 1.50f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(12.35f, 13.35f, 1.90f, 2.90f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(12.30f, 13.30f, 3.30f, 4.30f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(4.75f, 6.45f, 3.15f, 4.45f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(4.75f, 6.45f, 6.05f, 7.35f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(7.65f, 9.35f, 3.15f, 4.45f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(9.45f, 11.15f, 5.55f, 6.85f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(8.30f, 9.30f, 6.30f, 7.30f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(11.35f, 12.05f, 6.05f, 6.75f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(2.60f, 3.60f, 7.70f, 8.70f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(6.75f, 7.65f, 7.95f, 8.85f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(12.10f, 13.10f, 6.70f, 7.70f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(12.45f, 13.35f, 4.75f, 5.65f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(12.25f, 13.15f, 7.95f, 8.85f));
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
        {
            return !TileMapLiveSync25D.AnyWallBlocks(_wallSegments, a, b);
        }
        // Fallback storefront wall at gx = 1.5 (wide open doorway gy in [3.5, 6.75])
        if ((a.x < 1.5f && b.x >= 1.5f) || (a.x >= 1.5f && b.x < 1.5f))
        {
            float d = b.x - a.x;
            float cy = Mathf.Abs(d) < 0.0001f ? 0.5f * (a.y + b.y) : Mathf.Lerp(a.y, b.y, Mathf.Clamp01((1.5f - a.x) / d));
            if (cy < 3.55f || cy > 6.75f) return false;
        }
        return true;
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

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        RefreshCollisionFromScene(false);
        TileMapLiveSync25D.DrawCollisionGizmos(transform, GridToLocal, _obstacles, _wallSegments);
    }
#endif
}
