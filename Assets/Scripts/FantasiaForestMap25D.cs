using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds a large open isometric Fantasia forest map from the sliced tilemap sprites
/// in Assets/Sprites/FantasiaForest. Uses classic 2:1 dimetric placement with
/// painter-ordered ground/water tiles and Y-depth-sorted trees, logs, rocks, and decor.
/// </summary>
[DisallowMultipleComponent]
public class FantasiaForestMap25D : MonoBehaviour
{
    [Header("Map Size (Isometric Grid)")]
    [SerializeField, Min(12)] private int mapWidth = 78;
    [SerializeField, Min(12)] private int mapHeight = 54;
    [SerializeField] private int seed = 202607;

    [Header("Tile Spacing (Local Units, 2:1 Isometric)")]
    [SerializeField] private float tileStepX = 0.94f;
    [SerializeField] private float tileStepY = 0.47f;
    [SerializeField] private float sortScale = 100f;

    [Header("Sprites")]
    [SerializeField] private Material spriteMaterial;
    [SerializeField] private Sprite[] groundSprites;
    [SerializeField] private Sprite[] waterSprites;
    [SerializeField] private Sprite[] treeSprites;
    [SerializeField] private Sprite[] propSprites;
    [SerializeField] private Sprite[] decorSprites;
    [SerializeField] private Sprite cottageSprite;
    [SerializeField] private Sprite villageHouseSprite;
    [SerializeField] private Sprite villageInnSprite;
    [SerializeField] private Sprite villageStallSprite;
    [SerializeField] private Sprite villageWellSprite;
    [SerializeField] private Sprite villageBlacksmithSprite;
    [SerializeField] private Sprite fieldWindmillSprite;
    [SerializeField] private Sprite fieldWindmillSailsSprite;
    [SerializeField] private Sprite fieldWheatSprite;
    [SerializeField] private Sprite[] fieldWheatSwayFrames;
    [SerializeField] private Sprite caveEntranceSprite;

    [Header("Spawn, Guide, Cottage, Village & Fields (Grid Coords)")]
    [SerializeField] private Vector2Int spawnGrid = new Vector2Int(20, 22);
    [SerializeField] private Vector2Int guideGrid = new Vector2Int(19, 21);
    [SerializeField] private Vector2Int cottageGrid = new Vector2Int(24, 18);
    [SerializeField] private Vector2Int villageCenterGrid = new Vector2Int(45, 34);
    [SerializeField] private Vector2Int fieldCenterGrid = new Vector2Int(64, 35);
    [SerializeField] private Vector2Int caveEntranceGrid = new Vector2Int(70, 9);

    private const string GeneratedContainerName = "GeneratedForest";

    public Vector2 SpawnLocalPosition => GridToLocal(spawnGrid.x, spawnGrid.y);
    public Vector2 GuideLocalPosition => GridToLocal(guideGrid.x, guideGrid.y);
    public Vector2 CottageDoorLocalPosition => GridToLocal(cottageGrid.x - 0.7f, cottageGrid.y + 0.85f);
    public Vector2 CottageExitSpawnLocalPosition => GridToLocal(cottageGrid.x - 1.15f, cottageGrid.y + 1.45f);
    public Vector2 CaveEntranceDoorLocalPosition => GridToLocal(caveEntranceGrid.x - 0.3f, caveEntranceGrid.y + 1.2f);
    public Vector2 CaveExitSpawnLocalPosition => GridToLocal(caveEntranceGrid.x - 0.5f, caveEntranceGrid.y + 2.2f);

    public Vector2 GridToLocal(float gx, float gy)
    {
        float cx = gx - mapWidth * 0.5f;
        float cy = gy - mapHeight * 0.5f;
        float x = (cx - cy) * (tileStepX * 0.5f);
        float y = -(cx + cy) * (tileStepY * 0.5f);
        return new Vector2(x, y);
    }

    public void BuildForest()
    {
        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying)
            {
                Destroy(existing.gameObject);
            }
            else
            {
                DestroyImmediate(existing.gameObject);
            }
        }

        if (groundSprites == null || groundSprites.Length == 0)
        {
            Debug.LogWarning("[FantasiaForestMap25D] Missing groundSprites; cannot build forest.");
            return;
        }

        GameObject root = new GameObject(GeneratedContainerName);
        root.transform.SetParent(transform, false);

        GameObject terrainGroup = new GameObject("Terrain");
        terrainGroup.transform.SetParent(root.transform, false);

        GameObject propsGroup = new GameObject("PropsAndTrees");
        propsGroup.transform.SetParent(root.transform, false);

        System.Random rng = new System.Random(seed);

        bool[,] isWater = new bool[mapWidth, mapHeight];
        bool[,] isPath = new bool[mapWidth, mapHeight];
        bool[,] isClearing = new bool[mapWidth, mapHeight];
        bool[,] isBridge = new bool[mapWidth, mapHeight];

        int centerX = mapWidth / 2;
        int centerY = mapHeight / 2;

        // 1. Mark winding river curving north-east to south-west across the map
        for (int gx = 0; gx < mapWidth; gx++)
        {
            float riverCenter = centerY + 6.5f * Mathf.Sin((gx - centerX) * 0.17f) + 2.2f * Mathf.Cos(gx * 0.31f);
            int rMin = Mathf.FloorToInt(riverCenter - 1.15f);
            int rMax = Mathf.CeilToInt(riverCenter + 1.15f);
            for (int gy = Mathf.Max(0, rMin); gy <= Mathf.Min(mapHeight - 1, rMax); gy++)
            {
                if (Mathf.Abs(gy - riverCenter) <= 1.35f)
                {
                    isWater[gx, gy] = true;
                }
            }
        }

        // 2. Mark main forest paths crossing through spawn clearing and river
        // Path A: straight along gy = spawnGrid.y with gentle meander
        for (int gx = 1; gx < mapWidth - 1; gx++)
        {
            int py = Mathf.Clamp(
                spawnGrid.y + Mathf.RoundToInt(1.2f * Mathf.Sin((gx - spawnGrid.x) * 0.14f)),
                2, mapHeight - 3
            );
            isPath[gx, py] = true;
            if (isWater[gx, py])
            {
                isBridge[gx, py] = true;
            }
        }

        // Path B: orthogonal cross-road near the center clearing
        for (int gy = 1; gy < mapHeight - 1; gy++)
        {
            int px = Mathf.Clamp(
                centerX + Mathf.RoundToInt(1.1f * Mathf.Sin((gy - centerY) * 0.16f)),
                2, mapWidth - 3
            );
            isPath[px, gy] = true;
            if (isWater[px, gy])
            {
                isBridge[px, gy] = true;
            }
        }

        // Path C: Road extending south-right from spawn clearing directly into Fantasia Village!
        int roadX = spawnGrid.x;
        int roadY = spawnGrid.y;
        while (roadX < villageCenterGrid.x || roadY < villageCenterGrid.y)
        {
            if (roadX >= 0 && roadX < mapWidth && roadY >= 0 && roadY < mapHeight)
            {
                isPath[roadX, roadY] = true;
                if (isWater[roadX, roadY]) isBridge[roadX, roadY] = true;
            }
            if (roadX < villageCenterGrid.x && (roadY >= villageCenterGrid.y || (roadX + roadY) % 2 == 0))
            {
                roadX++;
            }
            else if (roadY < villageCenterGrid.y)
            {
                roadY++;
            }
        }

        // Path D: Road connecting Fantasia Village directly east into the Golden Farmland & Windmill!
        for (int gx = villageCenterGrid.x; gx <= fieldCenterGrid.x; gx++)
        {
            int py = Mathf.Clamp(villageCenterGrid.y + Mathf.RoundToInt(0.6f * Mathf.Sin((gx - villageCenterGrid.x) * 0.25f)), 2, mapHeight - 3);
            isPath[gx, py] = true;
            isWater[gx, py] = false;
            isBridge[gx, py] = false;
        }

        // 3. Carve spawn clearing, central stone plaza, cottage yard, Village, and Open Golden Fields
        for (int gx = 0; gx < mapWidth; gx++)
        {
            for (int gy = 0; gy < mapHeight; gy++)
            {
                float dSpawn = Vector2.Distance(new Vector2(gx, gy), new Vector2(spawnGrid.x, spawnGrid.y));
                float dCenter = Vector2.Distance(new Vector2(gx, gy), new Vector2(centerX, centerY));
                float dCottage = Vector2.Distance(new Vector2(gx, gy), new Vector2(cottageGrid.x, cottageGrid.y));
                float dVillage = Vector2.Distance(new Vector2(gx, gy), new Vector2(villageCenterGrid.x, villageCenterGrid.y));
                float dField = Vector2.Distance(new Vector2(gx, gy), new Vector2(fieldCenterGrid.x, fieldCenterGrid.y));
                if (dSpawn <= 3.1f)
                {
                    isClearing[gx, gy] = true;
                    isWater[gx, gy] = false;
                    isBridge[gx, gy] = false;
                }
                if (dCenter <= 2.4f && !isWater[gx, gy])
                {
                    isClearing[gx, gy] = true;
                }
                if (dCottage <= 3.6f)
                {
                    isClearing[gx, gy] = true;
                    isWater[gx, gy] = false;
                    isBridge[gx, gy] = false;
                }
                if (dVillage <= 10.5f || dField <= 11.5f)
                {
                    isClearing[gx, gy] = true;
                    isWater[gx, gy] = false;
                    isBridge[gx, gy] = false;
                }
                if (Vector2.Distance(new Vector2(gx, gy), new Vector2(caveEntranceGrid.x, caveEntranceGrid.y)) <= 3.6f)
                {
                    isClearing[gx, gy] = true;
                    isWater[gx, gy] = false;
                    isBridge[gx, gy] = false;
                }
            }
        }

        // Ensure spawn & guide tiles are dry clear ground
        isWater[spawnGrid.x, spawnGrid.y] = false;
        isWater[guideGrid.x, guideGrid.y] = false;

        // 4. Spawn all terrain tiles in isometric painter's order (gx + gy ascending)
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int startX = Mathf.Max(0, sum - (mapHeight - 1));
            int endX = Mathf.Min(mapWidth - 1, sum);
            for (int gx = startX; gx <= endX; gx++)
            {
                int gy = sum - gx;
                Vector2 pos = GridToLocal(gx, gy);
                int order = -20000 + sum * 2;

                Sprite tileSprite;
                if (isWater[gx, gy] && waterSprites != null && waterSprites.Length > 0)
                {
                    bool hasDryNorth = gy > 0 && !isWater[gx, gy - 1];
                    bool hasDrySouth = gy < mapHeight - 1 && !isWater[gx, gy + 1];
                    if (isBridge[gx, gy] && waterSprites.Length > 8)
                    {
                        // Stepping stone water tile underneath the wooden bridge
                        tileSprite = waterSprites[8];
                    }
                    else if ((hasDryNorth || hasDrySouth) && waterSprites.Length > 6)
                    {
                        int pick = rng.Next(4);
                        tileSprite = pick == 0 ? waterSprites[5]
                            : pick == 1 ? waterSprites[6]
                            : pick == 2 ? waterSprites[9 < waterSprites.Length ? 9 : 5]
                            : waterSprites[10 < waterSprites.Length ? 10 : 6];
                    }
                    else
                    {
                        int pick = rng.Next(100);
                        if (pick < 42) tileSprite = waterSprites[0];
                        else if (pick < 76 && waterSprites.Length > 1) tileSprite = waterSprites[1];
                        else if (pick < 90 && waterSprites.Length > 2) tileSprite = waterSprites[2];
                        else tileSprite = waterSprites[Mathf.Min(8, waterSprites.Length - 1)];
                    }
                }
                else
                {
                    float dCenter = Vector2.Distance(new Vector2(gx, gy), new Vector2(centerX, centerY));
                    float dCottageYard = Vector2.Distance(new Vector2(gx, gy), new Vector2(cottageGrid.x - 0.5f, cottageGrid.y + 1.2f));
                    float dVillageSquare = Vector2.Distance(new Vector2(gx, gy), new Vector2(villageCenterGrid.x, villageCenterGrid.y));
                    if ((dCenter <= 1.85f || dCottageYard <= 1.6f || dVillageSquare <= 3.8f) && groundSprites.Length > 9)
                    {
                        tileSprite = groundSprites[9]; // Ancient stone pavers / village cobblestone square
                    }
                    else if (isPath[gx, gy])
                    {
                        bool n = gy > 0 && isPath[gx, gy - 1];
                        bool s = gy < mapHeight - 1 && isPath[gx, gy + 1];
                        bool e = gx < mapWidth - 1 && isPath[gx + 1, gy];
                        bool w = gx > 0 && isPath[gx - 1, gy];
                        int count = (n ? 1 : 0) + (s ? 1 : 0) + (e ? 1 : 0) + (w ? 1 : 0);

                        if (count >= 4 && groundSprites.Length > 6) tileSprite = groundSprites[6];
                        else if (count == 3 && groundSprites.Length > 5) tileSprite = groundSprites[5];
                        else if (n || s)
                        {
                            tileSprite = (rng.Next(2) == 0 && groundSprites.Length > 4) ? groundSprites[4] : groundSprites[Mathf.Min(7, groundSprites.Length - 1)];
                        }
                        else
                        {
                            tileSprite = (rng.Next(3) == 0 && groundSprites.Length > 8) ? groundSprites[8] : groundSprites[Mathf.Min(3, groundSprites.Length - 1)];
                        }
                    }
                    else
                    {
                        int pick = rng.Next(100);
                        if (pick < 50) tileSprite = groundSprites[0];
                        else if (pick < 84 && groundSprites.Length > 1) tileSprite = groundSprites[1];
                        else if (pick < 94 && groundSprites.Length > 10) tileSprite = groundSprites[10];
                        else tileSprite = groundSprites[Mathf.Min(1, groundSprites.Length - 1)];
                    }
                }

                CreateSpriteObject(
                    $"T_{gx}_{gy}",
                    terrainGroup.transform,
                    tileSprite,
                    pos,
                    1f,
                    order
                );

                // Place wooden bridge deck over river path intersections
                if (isBridge[gx, gy] && decorSprites != null && decorSprites.Length > 12)
                {
                    CreateSpriteObject(
                        $"Bridge_{gx}_{gy}",
                        terrainGroup.transform,
                        decorSprites[12],
                        pos + new Vector2(0f, -0.02f),
                        0.95f,
                        order + 1
                    );
                }
            }
        }

        // 5. Place landmark props around spawn clearing, central plaza & cottage
        if (decorSprites != null && decorSprites.Length > 13)
        {
            Vector2 signPos = GridToLocal(spawnGrid.x + 1.4f, spawnGrid.y - 1.2f);
            CreateDepthSortedObject("Signpost_Entrance", propsGroup.transform, decorSprites[11], signPos, 0.72f);

            Vector2 monumentPos = GridToLocal(centerX - 1.3f, centerY - 1.3f);
            CreateDepthSortedObject("Ancient_Monument", propsGroup.transform, decorSprites[13], monumentPos, 0.85f);
        }

        if (cottageSprite != null)
        {
            Vector2 cottagePos = GridToLocal(cottageGrid.x, cottageGrid.y);
            CreateDepthSortedObject("Fantasia_Forest_Cottage", propsGroup.transform, cottageSprite, cottagePos, 0.92f);

            // Cozy flowers & lantern-side greenery framing the cottage yard
            if (decorSprites != null && decorSprites.Length >= 10)
            {
                CreateDepthSortedObject("Cottage_Flower_L", propsGroup.transform, decorSprites[6], GridToLocal(cottageGrid.x - 2.1f, cottageGrid.y + 0.8f), 0.62f);
                CreateDepthSortedObject("Cottage_Flower_R", propsGroup.transform, decorSprites[7], GridToLocal(cottageGrid.x + 1.9f, cottageGrid.y + 0.9f), 0.62f);
                CreateDepthSortedObject("Cottage_Bush", propsGroup.transform, decorSprites[5], GridToLocal(cottageGrid.x - 2.3f, cottageGrid.y - 0.6f), 0.72f);
            }
            if (decorSprites != null && decorSprites.Length > 10)
            {
                CreateDepthSortedObject("Cottage_Signpost", propsGroup.transform, decorSprites[10], GridToLocal(cottageGrid.x - 1.8f, cottageGrid.y + 2.2f), 0.68f);
            }
        }

        // 5b. Build Fantasia Starting Village on the south-right side of the forest!
        int vx = villageCenterGrid.x;
        int vy = villageCenterGrid.y;
        if (villageWellSprite != null)
        {
            CreateDepthSortedObject("Village_Well", propsGroup.transform, villageWellSprite, GridToLocal(vx, vy), 0.85f);
        }
        if (villageBlacksmithSprite != null)
        {
            CreateDepthSortedObject("Village_Blacksmith", propsGroup.transform, villageBlacksmithSprite, GridToLocal(vx + 7.2f, vy + 5.6f), 0.98f);
        }
        if (villageInnSprite != null)
        {
            CreateDepthSortedObject("Village_Inn", propsGroup.transform, villageInnSprite, GridToLocal(vx, vy - 5.2f), 1.05f);
        }
        if (villageHouseSprite != null)
        {
            CreateDepthSortedObject("Village_House_W", propsGroup.transform, villageHouseSprite, GridToLocal(vx - 6.0f, vy - 3.0f), 0.96f);
            CreateDepthSortedObject("Village_House_E", propsGroup.transform, villageHouseSprite, GridToLocal(vx + 6.0f, vy - 2.6f), 0.96f);
            CreateDepthSortedObject("Village_House_S", propsGroup.transform, villageHouseSprite, GridToLocal(vx - 5.0f, vy + 5.0f), 0.94f);
        }
        if (villageStallSprite != null)
        {
            CreateDepthSortedObject("Village_Stall_E", propsGroup.transform, villageStallSprite, GridToLocal(vx + 3.4f, vy + 1.8f), 0.88f);
            CreateDepthSortedObject("Village_Stall_W", propsGroup.transform, villageStallSprite, GridToLocal(vx - 2.8f, vy + 2.6f), 0.86f);
        }
        if (decorSprites != null && decorSprites.Length >= 12)
        {
            CreateDepthSortedObject("Village_Entrance_Sign", propsGroup.transform, decorSprites[11], GridToLocal(vx - 9.2f, vy - 0.5f), 0.72f);
            CreateDepthSortedObject("Village_Flower_1", propsGroup.transform, decorSprites[6], GridToLocal(vx - 3.2f, vy - 3.6f), 0.62f);
            CreateDepthSortedObject("Village_Flower_2", propsGroup.transform, decorSprites[7], GridToLocal(vx + 3.2f, vy - 3.4f), 0.62f);
            CreateDepthSortedObject("Village_Flower_3", propsGroup.transform, decorSprites[6], GridToLocal(vx + 4.8f, vy + 4.2f), 0.62f);
            CreateDepthSortedObject("Village_Bush_1", propsGroup.transform, decorSprites[5], GridToLocal(vx - 8.2f, vy + 3.0f), 0.72f);
            CreateDepthSortedObject("Village_Bush_2", propsGroup.transform, decorSprites[5], GridToLocal(vx + 7.6f, vy + 1.2f), 0.72f);
        }

        // 5c. Golden Farmland & Windmill Meadow right next to the village!
        int fx = fieldCenterGrid.x;
        int fy = fieldCenterGrid.y;
        if (fieldWindmillSprite != null)
        {
            GameObject wmObj = CreateDepthSortedObject("Field_Windmill", propsGroup.transform, fieldWindmillSprite, GridToLocal(fx + 2.5f, fy - 4.8f), 1.05f);
            if (fieldWindmillSailsSprite != null)
            {
                SpriteRenderer wmSr = wmObj.GetComponent<SpriteRenderer>();
                GameObject sailsObj = new GameObject("Windmill_Sails");
                sailsObj.transform.SetParent(wmObj.transform, false);
                sailsObj.transform.localPosition = new Vector3(-0.46f, 2.13f, 0f);
                sailsObj.transform.localScale = new Vector3(0.92f, 1.0f, 1.0f);
                SpriteRenderer sSr = sailsObj.AddComponent<SpriteRenderer>();
                sSr.sprite = fieldWindmillSailsSprite;
                if (spriteMaterial != null) sSr.sharedMaterial = spriteMaterial;
                sSr.sortingOrder = (wmSr != null ? wmSr.sortingOrder : 0) + 1;
                sailsObj.AddComponent<WindmillSpin25D>();
            }
        }
        if (fieldWheatSprite != null)
        {
            Vector2[] wheatPlots =
            {
                new Vector2(fx - 5.2f, fy - 3.2f), new Vector2(fx - 2.6f, fy - 3.2f), new Vector2(fx + 0.0f, fy - 3.2f),
                new Vector2(fx - 5.2f, fy + 2.4f), new Vector2(fx - 2.6f, fy + 2.4f), new Vector2(fx + 0.0f, fy + 2.4f),
                new Vector2(fx + 2.6f, fy + 2.4f), new Vector2(fx + 5.2f, fy + 2.4f),
                new Vector2(fx - 2.6f, fy + 5.2f), new Vector2(fx + 0.0f, fy + 5.2f), new Vector2(fx + 2.6f, fy + 5.2f),
                new Vector2(fx + 5.2f, fy - 1.2f)
            };
            for (int i = 0; i < wheatPlots.Length; i++)
            {
                Vector2 wp = GridToLocal(wheatPlots[i].x, wheatPlots[i].y);
                GameObject plotObj = CreateSpriteObject($"WheatPlot_{i + 1}", terrainGroup.transform, fieldWheatSprite, wp, 0.96f, -15000 + Mathf.RoundToInt((wheatPlots[i].x + wheatPlots[i].y) * 2));
                if (fieldWheatSwayFrames != null && fieldWheatSwayFrames.Length >= 2)
                {
                    WheatSway25D sway = plotObj.AddComponent<WheatSway25D>();
                    sway.Setup(plotObj.GetComponent<SpriteRenderer>(), fieldWheatSwayFrames, i * 0.7f);
                }
            }
        }
        if (decorSprites != null && decorSprites.Length >= 12)
        {
            CreateDepthSortedObject("Field_Signpost", propsGroup.transform, decorSprites[10], GridToLocal(fx - 7.8f, fy - 0.8f), 0.72f);
            CreateDepthSortedObject("Field_Flower_1", propsGroup.transform, decorSprites[6], GridToLocal(fx - 6.8f, fy + 4.4f), 0.62f);
            CreateDepthSortedObject("Field_Flower_2", propsGroup.transform, decorSprites[7], GridToLocal(fx + 7.2f, fy + 4.6f), 0.62f);
            CreateDepthSortedObject("Field_Flower_3", propsGroup.transform, decorSprites[6], GridToLocal(fx + 6.4f, fy - 3.6f), 0.62f);
        }

        // 5d. Cave Entrance in the far-east corner of Fantasia Forest
        if (caveEntranceSprite != null)
        {
            CreateDepthSortedObject("Forest_Cave_Entrance", propsGroup.transform, caveEntranceSprite, GridToLocal(caveEntranceGrid.x, caveEntranceGrid.y), 0.96f);
        }

        // 6. Scatter lush trees, bamboo groves, stumps, logs, rocks, flowers, ferns, and reeds
        bool[,] occupied = new bool[mapWidth, mapHeight];
        occupied[spawnGrid.x, spawnGrid.y] = true;
        occupied[guideGrid.x, guideGrid.y] = true;

        for (int gx = 0; gx < mapWidth; gx++)
        {
            for (int gy = 0; gy < mapHeight; gy++)
            {
                if (isWater[gx, gy] || isPath[gx, gy] || isClearing[gx, gy] || occupied[gx, gy])
                {
                    continue;
                }

                bool nearWater = HasWaterNeighbor(isWater, gx, gy, 1);
                bool nearEdge = gx <= 2 || gy <= 2 || gx >= mapWidth - 3 || gy >= mapHeight - 3;
                Vector2 basePos = GridToLocal(gx, gy);
                Vector2 jitter = new Vector2((float)(rng.NextDouble() - 0.5) * 0.28f, (float)(rng.NextDouble() - 0.5) * 0.14f);
                Vector2 pos = basePos + jitter;

                int roll = rng.Next(100);

                // Denser ancient forest ring near outer borders so the forest feels endless
                if (treeSprites != null && treeSprites.Length >= 8 && (nearEdge ? roll < 78 : roll < 26))
                {
                    int treeIdx = PickTreeIndex(rng, gx, gy, nearWater);
                    float scale = 0.72f + (float)rng.NextDouble() * 0.34f;
                    CreateDepthSortedObject($"Tree_{gx}_{gy}", propsGroup.transform, treeSprites[treeIdx], pos, scale);
                    occupied[gx, gy] = true;
                    continue;
                }

                // Reeds & ferns along the riverbanks
                if (nearWater && decorSprites != null && decorSprites.Length >= 10 && roll < 62)
                {
                    int dIdx = rng.Next(3) == 0 ? 8 : (rng.Next(2) == 0 ? 9 : 1);
                    CreateDepthSortedObject($"Reed_{gx}_{gy}", propsGroup.transform, decorSprites[dIdx], pos, 0.58f + (float)rng.NextDouble() * 0.25f);
                    continue;
                }

                // Stumps, hollow logs, fallen branches, and mossy boulders
                if (propSprites != null && propSprites.Length > 0 && roll >= 26 && roll < 38)
                {
                    int pIdx = rng.Next(propSprites.Length);
                    float scale = 0.62f + (float)rng.NextDouble() * 0.26f;
                    CreateDepthSortedObject($"Prop_{gx}_{gy}", propsGroup.transform, propSprites[pIdx], pos, scale);
                    continue;
                }

                // Bushes, flowers, ferns, and grass tufts
                if (decorSprites != null && decorSprites.Length >= 10 && roll >= 38 && roll < 72)
                {
                    int[] decorPool = { 0, 1, 3, 4, 5, 6, 7, 8, 9 };
                    int dIdx = decorPool[rng.Next(decorPool.Length)];
                    float scale = 0.52f + (float)rng.NextDouble() * 0.28f;
                    CreateDepthSortedObject($"Decor_{gx}_{gy}", propsGroup.transform, decorSprites[dIdx], pos, scale);
                }
            }
        }
    }

    private int PickTreeIndex(System.Random rng, int gx, int gy, bool nearWater)
    {
        // Bamboo grove cluster in the north-west quadrant
        if (gx < mapWidth / 2 - 3 && gy < mapHeight / 2 - 2 && rng.Next(100) < 65)
        {
            return 3; // Bamboo
        }
        // Banana & palm near the riverbanks
        if (nearWater && rng.Next(100) < 50)
        {
            return rng.Next(2) == 0 ? 4 : 5; // Banana or Palm
        }
        // Mix of banyan (0), oak (1), pine (2), leafy (6), round (7)
        int[] pool = { 0, 1, 1, 2, 2, 6, 7 };
        return pool[rng.Next(pool.Length)];
    }

    private bool HasWaterNeighbor(bool[,] isWater, int gx, int gy, int radius)
    {
        for (int dx = -radius; dx <= radius; dx++)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                if (dx == 0 && dy == 0) continue;
                int nx = gx + dx;
                int ny = gy + dy;
                if (nx >= 0 && ny >= 0 && nx < mapWidth && ny < mapHeight && isWater[nx, ny])
                {
                    return true;
                }
            }
        }
        return false;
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
