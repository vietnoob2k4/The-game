using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Atmospheric 22x16 2:1 dimetric isometric underground dungeon beneath the Royal Colosseum Keep
/// ("Tầng hầm Đấu trường"): houses the Gladiator Blacksmith Forge & Armory (NW),
/// Recessed Underground Sparring Pit (Center), Spiked-Timber Beast Pen (NE),
/// Gladiator Barracks (SW), and Locked Armory Vault (SE), linked via the heavy oak
/// cellar door in Đại điện Đấu trường (FantasiaArenaKeepRoot).
/// Supports live Scene edits via TileMapLiveSync25D.
/// </summary>
[DisallowMultipleComponent]
public class FantasiaArenaBasementMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Grid Size")]
    [SerializeField] private int mapWidth = 22;
    [SerializeField] private int mapHeight = 16;
    [SerializeField] private float tileStepX = 1.26f;
    [SerializeField] private float tileStepY = 0.63f;
    [SerializeField] private float sortScale = 100f;
    [SerializeField] private Material spriteMaterial;

    [Header("Dungeon Floors & Runner")]
    [SerializeField] private Sprite floorStone;
    [SerializeField] private Sprite floorPit;
    [SerializeField] private Sprite floorBorder;
    [SerializeField] private Sprite carpetDark;

    [Header("Stone Dungeon Walls, Iron Grates & Exit Door")]
    [SerializeField] private Sprite wallSE;
    [SerializeField] private Sprite wallSW;
    [SerializeField] private Sprite wallGrateSE;
    [SerializeField] private Sprite wallGrateSW;
    [SerializeField] private Sprite doorSE;

    [Header("Underground Arena Props")]
    [SerializeField] private Sprite pillarSprite;
    [SerializeField] private Sprite forgeSprite;
    [SerializeField] private Sprite bedSprite;
    [SerializeField] private Sprite barricadeSprite;
    [SerializeField] private Sprite cratesSprite;
    [SerializeField] private Sprite chestSprite;
    [SerializeField] private Sprite shelfSprite;
    [SerializeField] private Sprite warTableSprite;
    [SerializeField] private Sprite brazierSprite;
    [SerializeField] private Sprite lampSprite;
    [SerializeField] private Sprite benchRedSprite;

    private const string GeneratedContainerName = "GeneratedArenaBasement";

    private readonly List<TileMapLiveSync25D.GridRect> _obstacles = new List<TileMapLiveSync25D.GridRect>();
    private bool _collisionBuilt;

    public Vector2 ExitTriggerLocal => GridToLocal(0.25f, 6.5f);
    public Vector2 ExitSpawnLocal => GridToLocal(1.95f, 6.5f);
    public Vector2 CenterLocal => GridToLocal(mapWidth * 0.5f, mapHeight * 0.5f);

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

        // 1. Dark weathered flagstone dungeon floor with earthen sparring pit & crimson-iron rim
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int sx = Mathf.Max(0, sum - (mapHeight - 1));
            int ex = Mathf.Min(mapWidth - 1, sum);
            for (int gx = sx; gx <= ex; gx++)
            {
                int gy = sum - gx;
                bool isBorder = gx == 0 || gy == 0 || gx == mapWidth - 1 || gy == mapHeight - 1;
                bool isPitRing = gx >= 8 && gx <= 13 && gy >= 5 && gy <= 10;
                bool isBeastPen = gx >= 15 && gx <= 20 && gy >= 1 && gy <= 4;
                Sprite s;
                if ((isPitRing || isBeastPen) && floorPit != null) s = floorPit;
                else if (isBorder && floorBorder != null) s = floorBorder;
                else s = floorStone != null ? floorStone : floorBorder;

                CreateSprite($"T_{gx}_{gy}", terrain, s, GridToLocal(gx, gy), 1f, -20000 + sum * 2, false);
            }
        }

        // 2. Worn dark-burgundy runner carpet from cellar exit door to the sparring pit
        for (int i = 0; i <= 6; i++)
        {
            CreateSprite($"Carpet_X_{i}", decor, carpetDark, GridToLocal(0.5f + i, 6.5f), 1.0f, -15000 + i, false);
        }

        // 3. Stone dungeon walls with tattered crimson banners & iron-barred cell vents
        for (int gy = 0; gy < mapHeight; gy += 2)
        {
            Sprite ws;
            if (gy == 6) ws = doorSE;
            else if (gy == 2 || gy == 10 || gy == 14) ws = wallGrateSE;
            else ws = wallSE;
            PlaceWall($"Wall_L_{gy}", walls, ws, -0.5f, gy + 0.5f, -24);
        }
        for (int gx = 0; gx < mapWidth; gx += 2)
        {
            Sprite ws = (gx == 4 || gx == 10 || gx == 16 || gx == 20) ? wallGrateSW : wallSW;
            PlaceWall($"Wall_R_{gx}", walls, ws, gx + 0.5f, -0.5f, -24);
        }

        // 4. NW Wing: Gladiator Blacksmith Forge & Armory
        PlaceProp("ArmoryForge", props, forgeSprite, 3.0f, 2.0f, 1.00f, false);
        PlaceProp("Shelf_Armory_1", props, shelfSprite, 6.2f, 1.1f, 0.94f, false);
        PlaceProp("Shelf_Armory_2", props, shelfSprite, 8.2f, 1.1f, 0.94f, false);
        PlaceProp("Crates_Armory", props, cratesSprite, 1.4f, 4.0f, 0.90f, false);

        // 5. NE Wing: Underground Beast Pen (fenced by spiked timber barricades!)
        PlaceProp("Pen_Fence_1", props, barricadeSprite, 15.2f, 4.6f, 0.88f, false);
        PlaceProp("Pen_Fence_2", props, barricadeSprite, 17.5f, 4.6f, 0.88f, false);
        PlaceProp("Pen_Fence_3", props, barricadeSprite, 19.6f, 4.6f, 0.88f, false);
        PlaceProp("Pen_Fence_W", props, barricadeSprite, 14.3f, 2.8f, 0.86f, true);
        PlaceProp("Pen_Crates_1", props, cratesSprite, 19.4f, 1.8f, 0.90f, true);
        PlaceProp("Pen_Crates_2", props, cratesSprite, 16.6f, 1.4f, 0.86f, false);

        // 6. Warden's Schedule Desk & Entry Landing
        PlaceProp("WardenTable", props, warTableSprite, 4.4f, 4.6f, 0.94f, false);

        // 7. Heavy basalt stone pillars framing the Central Underground Sparring Pit
        Vector2[] pillars =
        {
            new Vector2(7.0f, 4.2f),  new Vector2(14.5f, 4.2f),
            new Vector2(7.0f, 11.2f), new Vector2(14.5f, 11.2f),
        };
        for (int i = 0; i < pillars.Length; i++)
        {
            PlaceProp($"Pillar_{i + 1}", props, pillarSprite, pillars[i].x, pillars[i].y, 1.18f, false);
        }

        // 8. Roaring bronze braziers & iron corridor lanterns lighting every corner
        Vector2[] braziers =
        {
            new Vector2(1.8f, 5.0f),  new Vector2(1.8f, 8.0f),
            new Vector2(8.2f, 5.3f),  new Vector2(13.2f, 5.3f),
            new Vector2(8.2f, 10.1f), new Vector2(13.2f, 10.1f),
            new Vector2(15.6f, 6.2f), new Vector2(20.2f, 6.2f),
            new Vector2(10.8f, 1.5f), new Vector2(18.0f, 13.8f),
        };
        for (int i = 0; i < braziers.Length; i++)
        {
            PlaceProp($"Brazier_{i + 1}", props, brazierSprite, braziers[i].x, braziers[i].y, 0.74f, false);
        }
        if (lampSprite != null)
        {
            Vector2[] lamps =
            {
                new Vector2(4.2f, 8.4f), new Vector2(10.8f, 13.8f),
            };
            for (int i = 0; i < lamps.Length; i++)
            {
                PlaceProp($"Lamp_{i + 1}", props, lampSprite, lamps[i].x, lamps[i].y, 0.76f, false);
            }
        }

        // 9. SW Wing: Gladiator Resting Barracks
        PlaceProp("Barracks_Bed_1", props, bedSprite, 2.2f, 11.2f, 0.94f, false);
        PlaceProp("Barracks_Bed_2", props, bedSprite, 2.2f, 13.8f, 0.94f, false);
        PlaceProp("Barracks_Bed_3", props, bedSprite, 5.2f, 13.8f, 0.94f, false);
        PlaceProp("Barracks_Bench", props, benchRedSprite, 4.8f, 10.8f, 0.92f, false);

        // 10. SE Wing: Underground Armory & Supply Vault
        PlaceProp("Vault_Chest_1", props, chestSprite, 17.2f, 10.2f, 0.90f, false);
        PlaceProp("Vault_Chest_2", props, chestSprite, 19.2f, 10.2f, 0.90f, false);
        PlaceProp("Vault_Chest_3", props, chestSprite, 19.6f, 12.2f, 0.90f, true);
        PlaceProp("Vault_Shelf", props, shelfSprite, 17.4f, 12.6f, 0.90f, true);
        PlaceProp("Vault_Crates", props, cratesSprite, 16.0f, 14.0f, 0.90f, false);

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
            _obstacles.Add(new TileMapLiveSync25D.GridRect(1.2f, 4.8f, 0.4f, 3.6f));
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
        if (baseName.StartsWith("ArmoryForge")) return TileMapLiveSync25D.PropSpec.Solid(1.75f, 1.55f, 1.00f);
        if (baseName.StartsWith("Pillar")) return TileMapLiveSync25D.PropSpec.Solid(0.45f, 0.45f, 1.18f);
        if (baseName.StartsWith("Brazier")) return TileMapLiveSync25D.PropSpec.Solid(0.38f, 0.38f, 0.74f);
        if (baseName.StartsWith("Lamp")) return TileMapLiveSync25D.PropSpec.Solid(0.32f, 0.32f, 0.76f);
        if (baseName.StartsWith("WardenTable")) return TileMapLiveSync25D.PropSpec.Solid(1.02f, 0.76f, 0.94f);
        if (baseName.StartsWith("Pen_Fence")) return TileMapLiveSync25D.PropSpec.Solid(0.95f, 0.48f, 0.88f);
        if (baseName.StartsWith("Shelf")) return TileMapLiveSync25D.PropSpec.Solid(0.75f, 0.55f, 0.94f);
        if (baseName.StartsWith("Chest")) return TileMapLiveSync25D.PropSpec.Solid(0.62f, 0.55f, 0.90f);
        if (baseName.StartsWith("Crates")) return TileMapLiveSync25D.PropSpec.Solid(0.68f, 0.62f, 0.90f);
        if (baseName.StartsWith("Barracks_Bed")) return TileMapLiveSync25D.PropSpec.Solid(0.98f, 0.92f, 0.94f);
        if (baseName.StartsWith("Barracks_Bench")) return TileMapLiveSync25D.PropSpec.Solid(0.66f, 0.52f, 0.92f);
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
