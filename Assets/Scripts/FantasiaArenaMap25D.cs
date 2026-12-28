using UnityEngine;

/// <summary>
/// Builds a MASSIVE 54x54 isometric Grand Royal Colosseum Arena ("Đấu trường Hoàng gia")
/// accessed from the south-east avenue of Fantasia City. Features a sprawling golden sand
/// combat pit, central battle-scarred sandstone dueling ring, imperial crimson-gold royal
/// viewing keep, perimeter sandstone battlement walls, roaring fire braziers, lamps, benches,
/// flower urns, and the monumental entrance gate returning to Fantasia City.
/// </summary>
[DisallowMultipleComponent]
public class FantasiaArenaMap25D : MonoBehaviour
{
    [Header("Arena Grid Size (Huge Colosseum)")]
    [SerializeField, Min(28)] private int mapWidth = 54;
    [SerializeField, Min(28)] private int mapHeight = 54;

    [Header("Tile Spacing (2:1 Isometric)")]
    [SerializeField] private float tileStepX = 0.94f;
    [SerializeField] private float tileStepY = 0.47f;
    [SerializeField] private float sortScale = 100f;

    [Header("Sprites")]
    [SerializeField] private Material spriteMaterial;
    [SerializeField] private Sprite sandTileSprite;
    [SerializeField] private Sprite marbleTileSprite;
    [SerializeField] private Sprite ringTileSprite;
    [SerializeField] private Sprite gateSprite;
    [SerializeField] private Sprite royalBoxSprite;
    [SerializeField] private Sprite wallSegmentSprite;
    [SerializeField] private Sprite brazierSprite;
    [SerializeField] private Sprite lampSprite;
    [SerializeField] private Sprite benchSprite;
    [SerializeField] private Sprite urnSprite;
    [SerializeField] private Sprite barricadeSprite;

    [Header("Spawn & Exit Gate (Grid Coords)")]
    [SerializeField] private Vector2Int gateGrid = new Vector2Int(7, 27);
    [SerializeField] private Vector2Int spawnGrid = new Vector2Int(11, 27);
    [SerializeField] private Vector2Int desertGateGrid = new Vector2Int(47, 27);
    [SerializeField] private Sprite desertGateSprite;

    private const string GeneratedContainerName = "GeneratedArena";
    private Transform _cachedDesertGate;

    public Vector2 SpawnLocalPosition => GridToLocal(spawnGrid.x, spawnGrid.y);
    public Vector2 ExitGateLocalPosition => GridToLocal(gateGrid.x + 0.8f, gateGrid.y);
    public Vector2 CenterLocalPosition => GridToLocal(mapWidth * 0.5f, mapHeight * 0.5f);

    public Vector2 DesertGateLocalPosition
    {
        get
        {
            if (_cachedDesertGate == null)
                _cachedDesertGate = transform.Find(GeneratedContainerName + "/StructuresAndProps/Arena_To_Desert_Gate");
            if (_cachedDesertGate != null)
                return new Vector2(_cachedDesertGate.localPosition.x, _cachedDesertGate.localPosition.y);
            return GridToLocal(desertGateGrid.x - 0.6f, desertGateGrid.y);
        }
    }

    public Vector2 DesertExitSpawnLocalPosition => DesertGateLocalPosition + new Vector2(-1.45f, 0.72f);

    private void EnsureGenerated()
    {
        if (transform.Find(GeneratedContainerName) == null)
        {
            BuildArena();
        }
    }

    private void Awake()
    {
        EnsureGenerated();
        _cachedDesertGate = transform.Find(GeneratedContainerName + "/StructuresAndProps/Arena_To_Desert_Gate");
    }

    public Vector2 GridToLocal(float gx, float gy)
    {
        float cx = gx - mapWidth * 0.5f;
        float cy = gy - mapHeight * 0.5f;
        float x = (cx - cy) * (tileStepX * 0.5f);
        float y = -(cx + cy) * (tileStepY * 0.5f);
        return new Vector2(x, y);
    }

    public Vector2 LocalToGrid(Vector2 localPos)
    {
        float cx = (localPos.x / (tileStepX * 0.5f) - localPos.y / (tileStepY * 0.5f)) * 0.5f;
        float cy = (-localPos.x / (tileStepX * 0.5f) - localPos.y / (tileStepY * 0.5f)) * 0.5f;
        return new Vector2(cx + mapWidth * 0.5f, cy + mapHeight * 0.5f);
    }

    public bool IsWalkableLocal(Vector2 localPos)
    {
        Vector2 g = LocalToGrid(localPos);
        if (g.x < 4.5f || g.x > mapWidth - 5.5f || g.y < 6.0f || g.y > mapHeight - 5.5f) return false;
        // Royal viewing box keep on the north rim
        float cx = mapWidth * 0.5f;
        if (g.x > cx - 4.8f && g.x < cx + 4.8f && g.y > 2.2f && g.y < 7.6f) return false;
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

    public void BuildArena()
    {
        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        if (sandTileSprite == null && marbleTileSprite == null)
        {
            Debug.LogWarning("[FantasiaArenaMap25D] Missing arena floor sprites; cannot build arena.");
            return;
        }

        GameObject root = new GameObject(GeneratedContainerName);
        root.transform.SetParent(transform, false);

        GameObject terrainGroup = new GameObject("Terrain");
        terrainGroup.transform.SetParent(root.transform, false);

        GameObject propsGroup = new GameObject("StructuresAndProps");
        propsGroup.transform.SetParent(root.transform, false);

        int cx = mapWidth / 2;
        int cy = mapHeight / 2;

        // 1. Lay sprawling colosseum floor in exact isometric painter's order (gx + gy ascending)
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int startX = Mathf.Max(0, sum - (mapHeight - 1));
            int endX = Mathf.Min(mapWidth - 1, sum);
            for (int gx = startX; gx <= endX; gx++)
            {
                int gy = sum - gx;
                Vector2 pos = GridToLocal(gx, gy);
                int order = -20000 + sum * 2;

                float dx = gx - cx;
                float dy = gy - cy;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                bool onGrandPath = (Mathf.Abs(gy - cy) <= 2 && gx >= gateGrid.x - 1 && gx <= cx + 19)
                                || (Mathf.Abs(gx - cx) <= 2 && gy >= 7 && gy <= mapHeight - 6);

                Sprite tile;
                // Center dueling ring (battle-scarred sandstone!)
                if (dist <= 6.2f && ringTileSprite != null)
                {
                    tile = ringTileSprite;
                }
                // Royal inner ring trim & cross walkways & outer spectator promenade (marble!)
                else if ((dist >= 6.2f && dist <= 7.2f) || (dist >= 18.8f && dist <= 22.8f) || (dist > 7.2f && onGrandPath && dist > 16.5f))
                {
                    tile = marbleTileSprite != null ? marbleTileSprite : ringTileSprite;
                }
                // Giant golden combat sand arena floor
                else if (dist < 18.8f)
                {
                    tile = sandTileSprite != null ? sandTileSprite : ringTileSprite;
                }
                // Outer raised stone spectator terrace
                else
                {
                    tile = marbleTileSprite != null ? marbleTileSprite : sandTileSprite;
                }

                if (tile != null)
                {
                    CreateSpriteObject($"AT_{gx}_{gy}", terrainGroup.transform, tile, pos, 1f, order, false);
                }
            }
        }

        // 2. Monumental Imperial Crimson & Gold Royal Viewing Keep crowning the north side
        if (royalBoxSprite != null)
        {
            CreateDepthSortedObject("Arena_Royal_Viewing_Keep", propsGroup.transform, royalBoxSprite, GridToLocal(cx, 5.2f), 1.24f, false);
        }

        // 3. Entrance Colosseum Gatehouse Arch on the NW side (exit back to Fantasia City SE road)
        if (gateSprite != null)
        {
            GameObject gateGo = CreateSpriteObject("Arena_Entrance_Gate", propsGroup.transform, gateSprite, GridToLocal(gateGrid.x, gateGrid.y), 1.12f, 0, true);
            GateArchSplit25D.Apply(gateGo, sortScale);
        }

        // 3b. Desert Sandstone Gate Arch on the SE side (leads to Sa Mạc Hoàng Kim!)
        if (desertGateSprite != null)
        {
            GameObject dGateGo = CreateSpriteObject("Arena_To_Desert_Gate", propsGroup.transform, desertGateSprite, GridToLocal(desertGateGrid.x, desertGateGrid.y), 1.12f, 0, false);
            GateArchSplit25D.Apply(dGateGo, sortScale);
        }

        // 4. Sandstone Colosseum Perimeter Battlement Walls (framing outer oval cleanly)
        if (wallSegmentSprite != null)
        {
            // North & South edges (SW-NE / NW-SE walls matching exact isometric orientation)
            for (int gx = 10; gx <= mapWidth - 10; gx += 4)
            {
                if (Mathf.Abs(gx - cx) <= 6) continue; // Keep royal keep clear
                CreateDepthSortedObject($"Wall_N_{gx}", propsGroup.transform, wallSegmentSprite, GridToLocal(gx, 4.2f), 1.0f, false);
                CreateDepthSortedObject($"Wall_S_{gx}", propsGroup.transform, wallSegmentSprite, GridToLocal(gx, mapHeight - 4.2f), 1.0f, false);
            }
            // West & East edges (skip entrance gate & SE desert gate openings!)
            for (int gy = 9; gy <= mapHeight - 9; gy += 4)
            {
                if (Mathf.Abs(gy - gateGrid.y) <= 4) continue; // Keep entrance gate open
                CreateDepthSortedObject($"Wall_W_{gy}", propsGroup.transform, wallSegmentSprite, GridToLocal(4.8f, gy), 1.0f, true);
                if (Mathf.Abs(gy - desertGateGrid.y) <= 4) continue; // Keep SE desert gate open
                CreateDepthSortedObject($"Wall_E_{gy}", propsGroup.transform, wallSegmentSprite, GridToLocal(mapWidth - 4.8f, gy), 1.0f, true);
            }
        }

        // 5. Dramatic ring of 16 Roaring Bronze Fire Braziers around the giant combat sand pit
        if (brazierSprite != null)
        {
            int count = 16;
            float rBrazier = 18.2f;
            for (int i = 0; i < count; i++)
            {
                float angle = (Mathf.PI * 2f * i) / count;
                float bx = cx + Mathf.Cos(angle) * rBrazier;
                float by = cy + Mathf.Sin(angle) * rBrazier;
                CreateDepthSortedObject($"Arena_Brazier_{i + 1}", propsGroup.transform, brazierSprite, GridToLocal(bx, by), 0.86f, false);
            }
            // 4 extra hero braziers framing the inner central dueling ring
            CreateDepthSortedObject("Ring_Brazier_NW", propsGroup.transform, brazierSprite, GridToLocal(cx - 5.2f, cy - 5.2f), 0.78f, false);
            CreateDepthSortedObject("Ring_Brazier_NE", propsGroup.transform, brazierSprite, GridToLocal(cx + 5.2f, cy - 5.2f), 0.78f, false);
            CreateDepthSortedObject("Ring_Brazier_SW", propsGroup.transform, brazierSprite, GridToLocal(cx - 5.2f, cy + 5.2f), 0.78f, false);
            CreateDepthSortedObject("Ring_Brazier_SE", propsGroup.transform, brazierSprite, GridToLocal(cx + 5.2f, cy + 5.2f), 0.78f, false);
        }

        // 6. Royal street lamps, stone spectator benches, flower urns & corner barricades
        if (lampSprite != null)
        {
            Vector2[] lamps =
            {
                new Vector2(gateGrid.x + 3.2f, gateGrid.y - 2.8f), new Vector2(gateGrid.x + 3.2f, gateGrid.y + 2.8f),
                new Vector2(cx - 4.0f, 10.5f), new Vector2(cx + 4.0f, 10.5f),
                new Vector2(cx - 4.0f, mapHeight - 10.5f), new Vector2(cx + 4.0f, mapHeight - 10.5f),
            };
            for (int i = 0; i < lamps.Length; i++)
                CreateDepthSortedObject($"Arena_Lamp_{i + 1}", propsGroup.transform, lampSprite, GridToLocal(lamps[i].x, lamps[i].y), 0.74f, false);
        }

        if (benchSprite != null)
        {
            Vector2[] benches =
            {
                new Vector2(cx - 9.0f, 7.5f), new Vector2(cx + 9.0f, 7.5f),
                new Vector2(cx - 9.0f, mapHeight - 7.5f), new Vector2(cx + 9.0f, mapHeight - 7.5f),
            };
            for (int i = 0; i < benches.Length; i++)
                CreateDepthSortedObject($"Arena_Bench_{i + 1}", propsGroup.transform, benchSprite, GridToLocal(benches[i].x, benches[i].y), 0.72f, false);
        }

        if (urnSprite != null)
        {
            Vector2[] urns =
            {
                new Vector2(cx - 3.6f, 9.2f), new Vector2(cx + 3.6f, 9.2f),
                new Vector2(gateGrid.x + 2.2f, gateGrid.y - 3.0f), new Vector2(gateGrid.x + 2.2f, gateGrid.y + 3.0f),
            };
            for (int i = 0; i < urns.Length; i++)
                CreateDepthSortedObject($"Arena_Urn_{i + 1}", propsGroup.transform, urnSprite, GridToLocal(urns[i].x, urns[i].y), 0.74f, false);
        }

        if (barricadeSprite != null)
        {
            CreateDepthSortedObject("Arena_Barricade_1", propsGroup.transform, barricadeSprite, GridToLocal(cx - 12.5f, cy - 12.5f), 0.78f, false);
            CreateDepthSortedObject("Arena_Barricade_2", propsGroup.transform, barricadeSprite, GridToLocal(cx + 12.5f, cy - 12.5f), 0.78f, true);
            CreateDepthSortedObject("Arena_Barricade_3", propsGroup.transform, barricadeSprite, GridToLocal(cx - 12.5f, cy + 12.5f), 0.78f, false);
            CreateDepthSortedObject("Arena_Barricade_4", propsGroup.transform, barricadeSprite, GridToLocal(cx + 12.5f, cy + 12.5f), 0.78f, true);
        }
    }

    private GameObject CreateSpriteObject(string objName, Transform parent, Sprite sprite, Vector2 localPos, float scale, int sortingOrder, bool flipX)
    {
        GameObject go = new GameObject(objName);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);
        go.transform.localScale = Vector3.one * scale;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
        sr.sortingOrder = sortingOrder;
        sr.flipX = flipX;
        return go;
    }

    private GameObject CreateDepthSortedObject(string objName, Transform parent, Sprite sprite, Vector2 localPos, float scale, bool flipX)
    {
        int order = -Mathf.RoundToInt(localPos.y * sortScale);
        return CreateSpriteObject(objName, parent, sprite, localPos, scale, order, flipX);
    }
}
