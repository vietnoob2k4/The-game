using UnityEngine;

/// <summary>
/// Builds a large open isometric Fantasia Cave Dungeon map using the sliced sprites
/// in Assets/Sprites/FantasiaCave. Same 2:1 dimetric painter-ordered floor & Y-depth-sorted
/// props architecture as FantasiaForestMap25D.
/// </summary>
[DisallowMultipleComponent]
public class FantasiaCaveMap25D : MonoBehaviour
{
    [Header("Cave Grid Size")]
    [SerializeField, Min(12)] private int mapWidth = 36;
    [SerializeField, Min(12)] private int mapHeight = 36;
    [SerializeField] private int seed = 90912;

    [Header("Tile Spacing (2:1 Isometric)")]
    [SerializeField] private float tileStepX = 0.94f;
    [SerializeField] private float tileStepY = 0.47f;
    [SerializeField] private float sortScale = 100f;

    [Header("Sprites")]
    [SerializeField] private Material spriteMaterial;
    [SerializeField] private Sprite[] floorSprites; // 0=slate, 1=mossy, 2=cobble path
    [SerializeField] private Sprite waterSprite;
    [SerializeField] private Sprite[] propSprites;  // 0=stalagmite, 1=crystal, 2=brazier, 3=mushroom rock
    [SerializeField] private Sprite exitArchSprite;

    [Header("Spawn & Exit (Grid Coords)")]
    [SerializeField] private Vector2Int exitGrid = new Vector2Int(6, 18);
    [SerializeField] private Vector2Int spawnGrid = new Vector2Int(8, 18);

    private const string GeneratedContainerName = "GeneratedCave";

    public Vector2 SpawnLocalPosition => GridToLocal(spawnGrid.x, spawnGrid.y);
    public Vector2 ExitLocalPosition => GridToLocal(exitGrid.x, exitGrid.y);

    public Vector2 GridToLocal(float gx, float gy)
    {
        float cx = gx - mapWidth * 0.5f;
        float cy = gy - mapHeight * 0.5f;
        float x = (cx - cy) * (tileStepX * 0.5f);
        float y = -(cx + cy) * (tileStepY * 0.5f);
        return new Vector2(x, y);
    }

    public void BuildCave()
    {
        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        if (floorSprites == null || floorSprites.Length == 0)
        {
            Debug.LogWarning("[FantasiaCaveMap25D] Missing floorSprites; cannot build cave.");
            return;
        }

        GameObject root = new GameObject(GeneratedContainerName);
        root.transform.SetParent(transform, false);

        GameObject terrainGroup = new GameObject("Terrain");
        terrainGroup.transform.SetParent(root.transform, false);

        GameObject propsGroup = new GameObject("Props");
        propsGroup.transform.SetParent(root.transform, false);

        System.Random rng = new System.Random(seed);
        bool[,] isWater = new bool[mapWidth, mapHeight];
        bool[,] isPath = new bool[mapWidth, mapHeight];
        bool[,] isClearing = new bool[mapWidth, mapHeight];

        int centerX = mapWidth / 2;
        int centerY = mapHeight / 2;

        // Underground glowing blue crystal lake in the eastern chamber
        for (int gx = 0; gx < mapWidth; gx++)
        {
            for (int gy = 0; gy < mapHeight; gy++)
            {
                float dLake1 = Vector2.Distance(new Vector2(gx, gy), new Vector2(23, 12));
                float dLake2 = Vector2.Distance(new Vector2(gx, gy), new Vector2(24, 24));
                if (dLake1 <= 3.6f || dLake2 <= 3.0f)
                {
                    isWater[gx, gy] = true;
                }
            }
        }

        // Winding carved stone main corridor from cave entrance to deep crystal chamber
        for (int gx = exitGrid.x; gx < mapWidth - 3; gx++)
        {
            int py = Mathf.Clamp(centerY + Mathf.RoundToInt(2.0f * Mathf.Sin((gx - exitGrid.x) * 0.22f)), 3, mapHeight - 4);
            isPath[gx, py] = true;
            isPath[gx, py + 1] = true;
            isWater[gx, py] = false;
            isWater[gx, py + 1] = false;
        }

        // Clearings at entrance & central cavern chamber
        for (int gx = 0; gx < mapWidth; gx++)
        {
            for (int gy = 0; gy < mapHeight; gy++)
            {
                if (Vector2.Distance(new Vector2(gx, gy), new Vector2(spawnGrid.x, spawnGrid.y)) <= 3.2f)
                {
                    isClearing[gx, gy] = true;
                    isWater[gx, gy] = false;
                }
                if (Vector2.Distance(new Vector2(gx, gy), new Vector2(centerX, centerY)) <= 3.8f)
                {
                    isClearing[gx, gy] = true;
                    isWater[gx, gy] = false;
                }
            }
        }

        // 1. Lay all floor & underground water tiles in isometric painter's order
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int startX = Mathf.Max(0, sum - (mapHeight - 1));
            int endX = Mathf.Min(mapWidth - 1, sum);
            for (int gx = startX; gx <= endX; gx++)
            {
                int gy = sum - gx;
                Vector2 pos = GridToLocal(gx, gy);
                int order = -20000 + sum * 2;

                Sprite s;
                if (isWater[gx, gy] && waterSprite != null)
                {
                    s = waterSprite;
                }
                else if (isPath[gx, gy] && floorSprites.Length > 2)
                {
                    s = floorSprites[2]; // Carved dungeon cobble path
                }
                else
                {
                    int roll = rng.Next(100);
                    if (roll < 62 || floorSprites.Length < 2) s = floorSprites[0];
                    else s = floorSprites[1]; // Mossy damp stone floor
                }

                CreateSpriteObject($"CT_{gx}_{gy}", terrainGroup.transform, s, pos, 1f, order);
            }
        }

        // 2. Exit arch at entrance tunnel
        if (exitArchSprite != null)
        {
            CreateDepthSortedObject("Cave_Exit_Arch", propsGroup.transform, exitArchSprite, GridToLocal(exitGrid.x - 1.2f, exitGrid.y - 0.6f), 0.72f);
        }

        // 3. Place warm flickering braziers framing the entrance & central chamber
        if (propSprites != null && propSprites.Length > 2)
        {
            Vector2Int[] torches =
            {
                new Vector2Int(7, 16), new Vector2Int(7, 20),
                new Vector2Int(15, 16), new Vector2Int(15, 20),
                new Vector2Int(20, 15), new Vector2Int(20, 21),
                new Vector2Int(28, 16), new Vector2Int(28, 20)
            };
            for (int i = 0; i < torches.Length; i++)
            {
                CreateDepthSortedObject($"Brazier_{i + 1}", propsGroup.transform, propSprites[2], GridToLocal(torches[i].x, torches[i].y), 0.66f);
            }
        }

        // 4. Scatter stalagmites, glowing cyan crystals, and mushroom boulders
        if (propSprites != null && propSprites.Length >= 4)
        {
            for (int gx = 0; gx < mapWidth; gx++)
            {
                for (int gy = 0; gy < mapHeight; gy++)
                {
                    if (isWater[gx, gy] || isPath[gx, gy] || isClearing[gx, gy]) continue;
                    bool nearEdge = gx <= 2 || gy <= 2 || gx >= mapWidth - 3 || gy >= mapHeight - 3;
                    int roll = rng.Next(100);
                    if (nearEdge ? roll < 68 : roll < 16)
                    {
                        int pIdx = roll < 28 ? 0 : (roll < 52 ? 1 : 3);
                        float scale = 0.72f + (float)rng.NextDouble() * 0.34f;
                        Vector2 pos = GridToLocal(gx, gy) + new Vector2((float)(rng.NextDouble() - 0.5) * 0.22f, (float)(rng.NextDouble() - 0.5) * 0.12f);
                        CreateDepthSortedObject($"CP_{gx}_{gy}", propsGroup.transform, propSprites[pIdx], pos, scale);
                    }
                }
            }
        }
    }

    private GameObject CreateSpriteObject(string objName, Transform parent, Sprite sprite, Vector2 localPos, float scale, int sortingOrder)
    {
        GameObject go = new GameObject(objName);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);
        go.transform.localScale = Vector3.one * scale;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
        sr.sortingOrder = sortingOrder;
        return go;
    }

    private GameObject CreateDepthSortedObject(string objName, Transform parent, Sprite sprite, Vector2 localPos, float scale)
    {
        int order = -Mathf.RoundToInt(localPos.y * sortScale);
        return CreateSpriteObject(objName, parent, sprite, localPos, scale, order);
    }
}
