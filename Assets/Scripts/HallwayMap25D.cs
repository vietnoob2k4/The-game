using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds a spacious 20x6 isometric apartment hallway (Fantasia-style modular 2:1 tilemap):
/// marble corridor with taupe runner, doors 301/302/303, stainless-steel elevator,
/// stairwell EXIT door, mailboxes, waiting benches, shoe racks, fire box, and plants.
/// </summary>
[DisallowMultipleComponent]
public class HallwayMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Map Size (Isometric Grid)")]
    [SerializeField, Min(12)] private int mapWidth = 20;
    [SerializeField, Min(4)] private int mapHeight = 6;
    [SerializeField] private float tileStepX = 1.26f;
    [SerializeField] private float tileStepY = 0.63f;
    [SerializeField] private float sortScale = 100f;

    [Header("Material")]
    [SerializeField] private Material spriteMaterial;

    [Header("Sprites")]
    [SerializeField] private Sprite floorMarble;
    [SerializeField] private Sprite floorRunner;
    [SerializeField] private Sprite wallPlainSE;
    [SerializeField] private Sprite wallWindowSE;
    [SerializeField] private Sprite wallPlainSW;
    [SerializeField] private Sprite doorAptSW;
    [SerializeField] private Sprite elevatorSW;
    [SerializeField] private Sprite doorExitSW;
    [SerializeField] private Sprite propDoormat;
    [SerializeField] private Sprite propPlant;
    [SerializeField] private Sprite propShoeRack;
    [SerializeField] private Sprite propBoxes;
    [SerializeField] private Sprite propFireBox;
    [SerializeField] private Sprite propBench;
    [SerializeField] private Sprite propMailboxTrash;

    private const string GeneratedContainerName = "GeneratedHallway";

    private readonly List<TileMapLiveSync25D.GridRect> _obstacles = new List<TileMapLiveSync25D.GridRect>();
    private bool _collisionBuilt;

    // Interaction anchors in local plane space (single source of truth)
    public Sprite ElevatorSprite => elevatorSW;
    public Vector2 AptDoorTriggerLocal => GridToLocal(6.5f, 0.25f);
    public Vector2 AptDoorSpawnLocal => GridToLocal(6.5f, 1.35f);
    public Vector2 ElevatorTriggerLocal => GridToLocal(10.5f, 0.25f);
    public Vector2 ElevatorSpawnLocal => GridToLocal(10.5f, 1.35f);
    public Vector2 ExitDoorTriggerLocal => GridToLocal(18.5f, 0.25f);
    public Vector2 ExitDoorSpawnLocal => GridToLocal(18.5f, 1.35f);

    public Vector2 NonkoNpcLocal => GridToLocal(1.2f, 1.35f);
    public Vector2 HyoriNpcLocal => GridToLocal(14.2f, 1.35f);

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

    public void BuildHallway()
    {
        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        if (floorMarble == null) return;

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
                Sprite s = (gy == 2 || gy == 3) && floorRunner != null ? floorRunner : floorMarble;
                CreateSprite($"T_{gx}_{gy}", terrain, s, GridToLocal(gx, gy), 1f, -20000 + sum * 2, false);
            }
        }

        // Flat doormats
        CreateSprite("Mat_301", decor, propDoormat, GridToLocal(0.5f, 0.30f), 0.85f, -15000, false);
        CreateSprite("Mat_302", decor, propDoormat, GridToLocal(6.5f, 0.30f), 0.85f, -15000, false);
        CreateSprite("Mat_303", decor, propDoormat, GridToLocal(14.5f, 0.30f), 0.85f, -15000, false);

        // End wall (gx = -0.5)
        PlaceWall("Wall_End_0", walls, wallPlainSE, -0.5f, 0.5f, -24);
        PlaceWall("Wall_End_Win", walls, wallWindowSE, -0.5f, 2.5f, -24);
        PlaceWall("Wall_End_2", walls, wallPlainSE, -0.5f, 4.5f, -24);

        // Main corridor back wall (gy = -0.5)
        PlaceWall("Door_301_Nonko", walls, doorAptSW, 0.5f, -0.5f, -24);
        PlaceWall("Wall_Cor_1", walls, wallPlainSW, 2.5f, -0.5f, -24);
        PlaceWall("Wall_Cor_2", walls, wallPlainSW, 4.5f, -0.5f, -24);
        PlaceWall("Door_302_MainHouse", walls, doorAptSW, 6.5f, -0.5f, -24);
        PlaceWall("Wall_Cor_4", walls, wallPlainSW, 8.5f, -0.5f, -24);
        PlaceWall("Door_Elevator_Street", walls, elevatorSW, 10.5f, -0.5f, -24);
        PlaceWall("Wall_Cor_6", walls, wallPlainSW, 12.5f, -0.5f, -24);
        PlaceWall("Door_303_Hyori", walls, doorAptSW, 14.5f, -0.5f, -24);
        PlaceWall("Wall_Cor_8", walls, wallPlainSW, 16.5f, -0.5f, -24);
        PlaceWall("Door_Exit_Rooftop", walls, doorExitSW, 18.5f, -0.5f, -24);

        // Corridor props
        PlaceProp("Plant_Left", props, propPlant, 0.1f, 4.4f, 0.88f, false);
        PlaceProp("Mailbox_Trash", props, propMailboxTrash, 2.6f, 0.55f, 0.90f, false);
        PlaceProp("ShoeRack_302", props, propShoeRack, 4.8f, 0.45f, 0.90f, true);
        PlaceProp("FireBox", props, propFireBox, 8.2f, 0.05f, 0.95f, false, 12);
        PlaceProp("CardboardBoxes", props, propBoxes, 9.2f, 0.72f, 0.78f, false);
        PlaceProp("Bench_Elevator", props, propBench, 12.6f, 0.65f, 0.92f, false);
        PlaceProp("ShoeRack_303", props, propShoeRack, 15.8f, 0.45f, 0.88f, true);
        PlaceProp("Plant_Right", props, propPlant, 19.2f, 0.75f, 0.88f, false);
        PlaceProp("Bench_Front", props, propBench, 16.6f, 4.75f, 0.88f, false);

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
            _obstacles.Add(new TileMapLiveSync25D.GridRect(-0.2f, 0.6f, 3.9f, 4.9f));
            _obstacles.Add(new TileMapLiveSync25D.GridRect(1.9f, 3.25f, -0.1f, 1.05f));
            _obstacles.Add(new TileMapLiveSync25D.GridRect(4.25f, 5.35f, -0.1f, 0.95f));
            _obstacles.Add(new TileMapLiveSync25D.GridRect(8.7f, 9.65f, 0.25f, 1.15f));
            _obstacles.Add(new TileMapLiveSync25D.GridRect(11.9f, 13.3f, 0.2f, 1.15f));
            _obstacles.Add(new TileMapLiveSync25D.GridRect(15.25f, 16.35f, -0.1f, 0.95f));
            _obstacles.Add(new TileMapLiveSync25D.GridRect(18.7f, 19.7f, 0.25f, 1.25f));
            _obstacles.Add(new TileMapLiveSync25D.GridRect(15.9f, 17.3f, 4.3f, 5.25f));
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
        if (baseName.StartsWith("FireBox")) return TileMapLiveSync25D.PropSpec.NonSolid(12);
        if (baseName.StartsWith("Plant")) return TileMapLiveSync25D.PropSpec.Solid(0.45f, 0.45f, 0.88f);
        if (baseName.StartsWith("Mailbox")) return TileMapLiveSync25D.PropSpec.Solid(0.62f, 0.50f, 0.90f);
        if (baseName.StartsWith("ShoeRack")) return TileMapLiveSync25D.PropSpec.Solid(0.52f, 0.46f, 0.90f);
        if (baseName.StartsWith("CardboardBoxes")) return TileMapLiveSync25D.PropSpec.Solid(0.45f, 0.42f, 0.78f);
        if (baseName.StartsWith("Bench")) return TileMapLiveSync25D.PropSpec.Solid(0.65f, 0.44f, 0.90f);
        return TileMapLiveSync25D.PropSpec.Solid(0.45f, 0.45f, 0.90f);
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

    private void PlaceProp(string n, Transform p, Sprite s, float gx, float gy, float sc, bool fx, int bias = 0)
    {
        Vector2 pos = GridToLocal(gx, gy);
        CreateSprite(n, p, s, pos, sc, -Mathf.RoundToInt(pos.y * sortScale) + bias, fx);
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
        TileMapLiveSync25D.DrawCollisionGizmos(transform, GridToLocal, _obstacles);
    }
#endif
}
