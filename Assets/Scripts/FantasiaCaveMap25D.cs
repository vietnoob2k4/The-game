using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds the Elf Merchant's 36x36 Fantasia Cave as a fortified underground Combat Outpost
/// (Căn cứ chiến đấu ngầm):
///  - West Gate & Elf Quartermaster Command Stall (potion stall, alchemy shelf, emerald rug, ramparts)
///  - Central War-Room Plaza (briefing table, runner carpets, braziers, ward crystals, barricades)
///  - North Weapon Forge & Armory Depot (blacksmith forge pavilion, crates, chests, ration sacks)
///  - South Garrison Barracks (resting beds, supply stall, cargo crates, camp signs)
///  - East Crystal Lake Crossing & Rune Bastion (wooden bridges, arcane monolith, twin crystal wards)
/// All props reuse authentic project pixel-art sprites for 100% style cohesion.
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

    [Header("Base Cave Sprites")]
    [SerializeField] private Material spriteMaterial;
    [SerializeField] private Sprite[] floorSprites; // 0=slate, 1=mossy, 2=cobble path
    [SerializeField] private Sprite waterSprite;
    [SerializeField] private Sprite[] propSprites;  // 0=stalagmite, 1=crystal, 2=brazier, 3=mushroom rock
    [SerializeField] private Sprite exitArchSprite;

    [Header("Elf Combat Outpost Base Props")]
    [SerializeField] private Sprite stallSprite;
    [SerializeField] private Sprite forgeSprite;
    [SerializeField] private Sprite tableSprite;
    [SerializeField] private Sprite rugSprite;
    [SerializeField] private Sprite chestSprite;
    [SerializeField] private Sprite cratesSprite;
    [SerializeField] private Sprite bookshelfSprite;
    [SerializeField] private Sprite bedSprite;
    [SerializeField] private Sprite rationSacksSprite;
    [SerializeField] private Sprite signBlankSprite;
    [SerializeField] private Sprite signArrowSprite;
    [SerializeField] private Sprite bridgeSprite;
    [SerializeField] private Sprite runeStoneSprite;
    [SerializeField] private Sprite barricadeRockSprite;
    [SerializeField] private Sprite barricadeLogSprite;

    [Header("Spawn & Exit (Grid Coords)")]
    [SerializeField] private Vector2Int exitGrid = new Vector2Int(5, 18);
    [SerializeField] private Vector2Int spawnGrid = new Vector2Int(7, 18);

    private const string GeneratedContainerName = "GeneratedCave";

    private struct GridRect
    {
        public float x0, x1, y0, y1;
        public GridRect(float ax, float bx, float ay, float by) { x0 = ax; x1 = bx; y0 = ay; y1 = by; }
        public bool Contains(float gx, float gy) => gx > x0 && gx < x1 && gy > y0 && gy < y1;
    }

    private readonly List<GridRect> _obstacles = new List<GridRect>();
    private bool[,] _waterMap;

    public Vector2 SpawnLocalPosition => GridToLocal(spawnGrid.x, spawnGrid.y);
    public Vector2 ExitLocalPosition => GridToLocal(exitGrid.x, exitGrid.y);
    public Vector2 MerchantLocalPosition => GridToLocal(10.0f, 16.5f);

    private void Awake()
    {
        EnsureCollisionTable();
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

    private void EnsureCollisionTable()
    {
        if (_obstacles.Count > 0 && _waterMap != null) return;
        _obstacles.Clear();
        _waterMap = new bool[mapWidth, mapHeight];

        // Mirror crystal lakes so players cannot walk onto deep underground water
        for (int gx = 0; gx < mapWidth; gx++)
        {
            for (int gy = 0; gy < mapHeight; gy++)
            {
                bool isLake = Vector2.Distance(new Vector2(gx, gy), new Vector2(25.5f, 11.5f)) <= 3.5f ||
                              Vector2.Distance(new Vector2(gx, gy), new Vector2(25.5f, 24.5f)) <= 3.5f;
                // Keep carved stone lanes dry
                bool onLane = (gx >= 14 && gx <= 22 && gy >= 13 && gy <= 23) ||
                              (gx >= 22 && gx <= 31 && gy >= 16 && gy <= 20) ||
                              (gx >= 13 && gx <= 21 && gy >= 5 && gy <= 12) ||
                              (gx >= 13 && gx <= 21 && gy >= 24 && gy <= 30) ||
                              (gx >= 22 && gx <= 24 && gy >= 15 && gy <= 21);
                if (isLake && !onLane) _waterMap[gx, gy] = true;
            }
        }

        // West gate & Elf Quartermaster stall
        _obstacles.Add(new GridRect(7.0f, 8.2f, 14.1f, 15.3f));   // Gate_Rampart_N
        _obstacles.Add(new GridRect(7.0f, 8.2f, 20.7f, 21.9f));   // Gate_Rampart_S
        _obstacles.Add(new GridRect(9.2f, 11.2f, 14.1f, 15.4f));  // Elf_Stall
        _obstacles.Add(new GridRect(11.6f, 12.6f, 14.3f, 15.3f)); // Elf_AlchemyShelf
        _obstacles.Add(new GridRect(8.3f, 9.3f, 14.7f, 15.7f));   // Elf_PotionChest
        _obstacles.Add(new GridRect(11.7f, 12.7f, 20.1f, 21.1f)); // Elf_Rations
        _obstacles.Add(new GridRect(10.0f, 11.0f, 20.3f, 21.3f)); // Elf_Crates

        // Central war-room
        _obstacles.Add(new GridRect(17.1f, 18.9f, 17.0f, 18.6f)); // War_BriefingTable
        _obstacles.Add(new GridRect(14.7f, 15.7f, 13.9f, 14.9f)); // War_Chest_W
        _obstacles.Add(new GridRect(20.3f, 21.3f, 13.9f, 14.9f)); // War_Chest_E
        _obstacles.Add(new GridRect(14.3f, 15.3f, 21.3f, 22.3f)); // War_Crates_SW
        _obstacles.Add(new GridRect(20.7f, 21.7f, 21.3f, 22.3f)); // War_Crates_SE
        _obstacles.Add(new GridRect(13.6f, 14.8f, 15.5f, 16.5f)); // War_Log_NW
        _obstacles.Add(new GridRect(21.2f, 22.4f, 15.5f, 16.5f)); // War_Log_NE

        // North weapon forge & armory depot
        _obstacles.Add(new GridRect(15.2f, 18.4f, 5.7f, 8.2f));   // Armory_Forge
        _obstacles.Add(new GridRect(13.3f, 14.3f, 6.9f, 7.9f));   // Armory_Shelf_W
        _obstacles.Add(new GridRect(19.5f, 20.5f, 6.9f, 7.9f));   // Armory_Shelf_E
        _obstacles.Add(new GridRect(13.7f, 14.7f, 9.1f, 10.1f));  // Armory_Chest_1
        _obstacles.Add(new GridRect(19.1f, 20.1f, 9.1f, 10.1f));  // Armory_Chest_2
        _obstacles.Add(new GridRect(13.1f, 14.1f, 10.7f, 11.7f)); // Armory_Crates_1
        _obstacles.Add(new GridRect(19.7f, 20.7f, 10.5f, 11.5f)); // Armory_Rations
        _obstacles.Add(new GridRect(12.0f, 13.2f, 8.0f, 9.2f));   // Armory_Rampart_W
        _obstacles.Add(new GridRect(20.6f, 21.8f, 8.0f, 9.2f));   // Armory_Rampart_E

        // South garrison barracks
        _obstacles.Add(new GridRect(13.4f, 15.0f, 25.5f, 26.9f)); // Barracks_Bed_1
        _obstacles.Add(new GridRect(13.4f, 15.0f, 27.7f, 29.1f)); // Barracks_Bed_2
        _obstacles.Add(new GridRect(18.6f, 20.6f, 26.1f, 27.5f)); // Barracks_SupplyStall
        _obstacles.Add(new GridRect(16.1f, 17.1f, 24.9f, 25.9f)); // Barracks_Chest
        _obstacles.Add(new GridRect(18.9f, 19.9f, 28.5f, 29.5f)); // Barracks_Crates

        // East bastion & lake bridgehead
        _obstacles.Add(new GridRect(22.4f, 23.6f, 14.6f, 15.8f)); // Bridgehead_Rock_N
        _obstacles.Add(new GridRect(22.4f, 23.6f, 20.2f, 21.4f)); // Bridgehead_Rock_S
        _obstacles.Add(new GridRect(28.9f, 29.9f, 17.5f, 18.5f)); // Bastion_Monolith
        _obstacles.Add(new GridRect(26.6f, 27.8f, 15.6f, 16.8f)); // Bastion_Rampart_N
        _obstacles.Add(new GridRect(26.6f, 27.8f, 19.2f, 20.4f)); // Bastion_Rampart_S
        _obstacles.Add(new GridRect(30.6f, 31.8f, 17.5f, 18.5f)); // Bastion_Log_E
    }

    public bool IsWalkableLocal(Vector2 localPos)
    {
        EnsureCollisionTable();
        Vector2 g = LocalToGrid(localPos);
        if (g.x < 4.2f || g.x > 31.8f || g.y < 4.2f || g.y > 31.2f) return false;

        // Restrict inside the carved cross-shaped fortress floor so players stay out of stalagmite walls
        bool inEastWest = g.y >= 13.0f && g.y <= 23.0f;
        bool inNorthSouth = g.x >= 12.2f && g.x <= 22.8f;
        if (!inEastWest && !inNorthSouth) return false;

        int ix = Mathf.Clamp(Mathf.RoundToInt(g.x), 0, mapWidth - 1);
        int iy = Mathf.Clamp(Mathf.RoundToInt(g.y), 0, mapHeight - 1);
        if (_waterMap != null && _waterMap[ix, iy]) return false;

        for (int i = 0; i < _obstacles.Count; i++)
        {
            if (_obstacles[i].Contains(g.x, g.y)) return false;
        }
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

        GameObject decorGroup = new GameObject("FloorDecor");
        decorGroup.transform.SetParent(root.transform, false);

        GameObject propsGroup = new GameObject("Props");
        propsGroup.transform.SetParent(root.transform, false);

        System.Random rng = new System.Random(seed);
        bool[,] isWater = new bool[mapWidth, mapHeight];
        bool[,] isCobble = new bool[mapWidth, mapHeight];
        bool[,] isReserved = new bool[mapWidth, mapHeight];

        // 1. Underground crystal lakes framing the eastern approach
        for (int gx = 0; gx < mapWidth; gx++)
        {
            for (int gy = 0; gy < mapHeight; gy++)
            {
                float dLakeN = Vector2.Distance(new Vector2(gx, gy), new Vector2(25.5f, 11.5f));
                float dLakeS = Vector2.Distance(new Vector2(gx, gy), new Vector2(25.5f, 24.5f));
                if (dLakeN <= 3.5f || dLakeS <= 3.5f) isWater[gx, gy] = true;
            }
        }

        // 2. Carve fortified cobblestone outpost zones & wide tactical roads!
        MarkRect(isCobble, isReserved, isWater, 5, 13, 14, 22);   // West Gate & Elf Command Stall
        MarkRect(isCobble, isReserved, isWater, 14, 22, 13, 23);  // Central War-Room Plaza
        MarkRect(isCobble, isReserved, isWater, 13, 21, 5, 12);   // North Forge & Armory Depot
        MarkRect(isCobble, isReserved, isWater, 13, 21, 24, 30);  // South Garrison Barracks
        MarkRect(isCobble, isReserved, isWater, 22, 31, 16, 20);  // East Forward Road & Rune Bastion
        // Main east-west spine and lake-side north/south patrol paths
        MarkRect(isCobble, isReserved, isWater, 16, 19, 11, 25);
        MarkRect(isCobble, isReserved, isWater, 22, 24, 15, 21);

        // Keep wide buffer clear around every outpost zone so stalagmites don't clip roofs/structures
        for (int gx = 0; gx < mapWidth; gx++)
        {
            for (int gy = 0; gy < mapHeight; gy++)
            {
                if (gx >= 4 && gx <= 32 && gy >= 4 && gy <= 31)
                {
                    if ((gx >= 11 && gx <= 23 && gy >= 4 && gy <= 31) ||
                        (gx >= 4 && gx <= 32 && gy >= 13 && gy <= 23))
                    {
                        isReserved[gx, gy] = true;
                    }
                }
            }
        }

        // 3. Lay floor & underground crystal water tiles in exact painter's order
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
                else if (isCobble[gx, gy] && floorSprites.Length > 2)
                {
                    s = floorSprites[2]; // Carved dungeon cobblestone fortress floor
                }
                else
                {
                    int roll = rng.Next(100);
                    s = (roll < 64 || floorSprites.Length < 2) ? floorSprites[0] : floorSprites[1];
                }
                CreateSpriteObject($"CT_{gx}_{gy}", terrainGroup.transform, s, pos, 1f, order, false);
            }
        }

        // 4. Flat emerald tactical rugs (under props, well above floor)
        if (rugSprite != null)
        {
            PlaceFloorDecor("Rug_ElfCommand", decorGroup.transform, rugSprite, 10.0f, 16.6f, 0.92f, false);
            PlaceFloorDecor("Rug_WarRoom_C", decorGroup.transform, rugSprite, 18.0f, 17.9f, 1.38f, false);
            PlaceFloorDecor("Rug_Barracks", decorGroup.transform, rugSprite, 16.5f, 27.2f, 1.15f, false);
            PlaceFloorDecor("Rug_Bastion", decorGroup.transform, rugSprite, 29.3f, 18.0f, 1.12f, false);
        }

        // 5. Defensive bridgehead ramparts framing the eastern crystal lake approach
        PlaceIf("Bridgehead_Rock_N", propsGroup.transform, barricadeRockSprite, 23.0f, 15.2f, 0.78f, false);
        PlaceIf("Bridgehead_Rock_S", propsGroup.transform, barricadeRockSprite, 23.0f, 20.8f, 0.78f, true);

        // 6. West Gate & Elf Quartermaster Command Post
        if (exitArchSprite != null)
        {
            PlaceDepthProp("Cave_Exit_Arch", propsGroup.transform, exitArchSprite, exitGrid.x - 1.0f, exitGrid.y - 0.5f, 0.74f, false);
        }
        PlaceIf("Gate_Rampart_N", propsGroup.transform, barricadeRockSprite, 7.6f, 14.7f, 0.80f, false);
        PlaceIf("Gate_Rampart_S", propsGroup.transform, barricadeRockSprite, 7.6f, 21.3f, 0.80f, true);
        PlaceIf("Elf_Stall", propsGroup.transform, stallSprite, 10.2f, 14.8f, 0.92f, false);
        PlaceIf("Elf_AlchemyShelf", propsGroup.transform, bookshelfSprite, 12.1f, 14.8f, 0.62f, false);
        PlaceIf("Elf_PotionChest", propsGroup.transform, chestSprite, 8.8f, 15.2f, 0.78f, false);
        PlaceIf("Elf_Rations", propsGroup.transform, rationSacksSprite, 12.2f, 20.6f, 0.80f, false);
        PlaceIf("Elf_Crates", propsGroup.transform, cratesSprite, 10.5f, 20.8f, 0.82f, false);
        PlaceIf("Gate_Sign_Arrow", propsGroup.transform, signArrowSprite, 13.0f, 19.6f, 0.72f, false);

        // 7. Central War-Room Plaza (strategy table, barricades, crystals, supplies)
        PlaceIf("War_BriefingTable", propsGroup.transform, tableSprite, 18.0f, 17.8f, 1.02f, false);
        PlaceIf("War_Chest_W", propsGroup.transform, chestSprite, 15.2f, 14.4f, 0.82f, false);
        PlaceIf("War_Chest_E", propsGroup.transform, chestSprite, 20.8f, 14.4f, 0.82f, true);
        PlaceIf("War_Crates_SW", propsGroup.transform, cratesSprite, 14.8f, 21.8f, 0.86f, false);
        PlaceIf("War_Crates_SE", propsGroup.transform, cratesSprite, 21.2f, 21.8f, 0.86f, true);
        PlaceIf("War_LogBarricade_NW", propsGroup.transform, barricadeLogSprite, 14.2f, 16.0f, 0.74f, false);
        PlaceIf("War_LogBarricade_NE", propsGroup.transform, barricadeLogSprite, 21.8f, 16.0f, 0.74f, true);
        PlaceIf("War_Rations_SE", propsGroup.transform, rationSacksSprite, 20.2f, 22.0f, 0.76f, false);
        PlaceIf("War_Sign", propsGroup.transform, signBlankSprite, 16.2f, 22.4f, 0.70f, false);

        // 8. North Underground Weapon Forge & Armory Depot
        PlaceIf("Armory_Forge", propsGroup.transform, forgeSprite, 16.8f, 7.0f, 1.12f, false);
        PlaceIf("Armory_Shelf_W", propsGroup.transform, bookshelfSprite, 13.8f, 7.4f, 0.64f, false);
        PlaceIf("Armory_Shelf_E", propsGroup.transform, bookshelfSprite, 20.0f, 7.4f, 0.64f, true);
        PlaceIf("Armory_Chest_1", propsGroup.transform, chestSprite, 14.2f, 9.6f, 0.84f, false);
        PlaceIf("Armory_Chest_2", propsGroup.transform, chestSprite, 19.6f, 9.6f, 0.84f, true);
        PlaceIf("Armory_Crates_1", propsGroup.transform, cratesSprite, 13.6f, 11.2f, 0.86f, false);
        PlaceIf("Armory_Rations", propsGroup.transform, rationSacksSprite, 20.2f, 11.0f, 0.82f, false);
        PlaceIf("Armory_Rampart_W", propsGroup.transform, barricadeRockSprite, 12.6f, 8.6f, 0.78f, false);
        PlaceIf("Armory_Rampart_E", propsGroup.transform, barricadeRockSprite, 21.2f, 8.6f, 0.78f, true);

        // 9. South Garrison Barracks & Supply Camp
        PlaceIf("Barracks_Bed_1", propsGroup.transform, bedSprite, 14.2f, 26.2f, 0.90f, false);
        PlaceIf("Barracks_Bed_2", propsGroup.transform, bedSprite, 14.2f, 28.4f, 0.90f, false);
        PlaceIf("Barracks_SupplyStall", propsGroup.transform, stallSprite, 19.6f, 26.8f, 0.90f, true);
        PlaceIf("Barracks_Chest", propsGroup.transform, chestSprite, 16.6f, 25.4f, 0.78f, false);
        PlaceIf("Barracks_Crates", propsGroup.transform, cratesSprite, 19.4f, 29.0f, 0.86f, false);
        PlaceIf("Barracks_Rations", propsGroup.transform, rationSacksSprite, 17.8f, 29.2f, 0.80f, false);
        PlaceIf("Barracks_Sign", propsGroup.transform, signBlankSprite, 15.8f, 29.4f, 0.70f, false);

        // 10. East Forward Rune Bastion
        PlaceIf("Bastion_Monolith", propsGroup.transform, runeStoneSprite, 29.4f, 18.0f, 1.04f, false);
        PlaceIf("Bastion_Rampart_N", propsGroup.transform, barricadeRockSprite, 27.2f, 16.2f, 0.84f, false);
        PlaceIf("Bastion_Rampart_S", propsGroup.transform, barricadeRockSprite, 27.2f, 19.8f, 0.84f, true);
        PlaceIf("Bastion_Log_E", propsGroup.transform, barricadeLogSprite, 31.2f, 18.0f, 0.78f, false);
        PlaceIf("Bastion_Chest", propsGroup.transform, chestSprite, 28.0f, 19.8f, 0.78f, false);

        // 11. Warm Fortress Braziers & Glowing Arcane Ward Crystals
        if (propSprites != null && propSprites.Length > 2)
        {
            Vector2[] braziers =
            {
                // West gate & command stall
                new Vector2(6.6f, 15.8f), new Vector2(6.6f, 20.2f),
                new Vector2(12.8f, 15.8f), new Vector2(12.8f, 20.2f),
                // Central war-room corners
                new Vector2(14.8f, 14.0f), new Vector2(21.2f, 14.0f),
                new Vector2(14.8f, 22.0f), new Vector2(21.2f, 22.0f),
                // North weapon forge
                new Vector2(14.8f, 6.2f), new Vector2(19.0f, 6.2f),
                new Vector2(15.2f, 11.6f), new Vector2(18.8f, 11.6f),
                // South barracks
                new Vector2(13.6f, 24.8f), new Vector2(20.6f, 24.8f),
                new Vector2(16.6f, 29.8f),
                // East bastion
                new Vector2(26.6f, 16.6f), new Vector2(26.6f, 19.4f),
                new Vector2(30.4f, 16.4f), new Vector2(30.4f, 19.6f),
            };
            for (int i = 0; i < braziers.Length; i++)
            {
                PlaceDepthProp($"Brazier_{i + 1}", propsGroup.transform, propSprites[2], braziers[i].x, braziers[i].y, 0.68f, false);
            }

            Vector2[] wards =
            {
                new Vector2(14.0f, 13.0f), new Vector2(22.0f, 13.0f),
                new Vector2(14.0f, 23.0f), new Vector2(22.0f, 23.0f),
                new Vector2(29.4f, 16.0f), new Vector2(29.4f, 20.0f),
                new Vector2(12.8f, 5.2f), new Vector2(21.2f, 5.2f),
            };
            for (int i = 0; i < wards.Length; i++)
            {
                PlaceDepthProp($"WardCrystal_{i + 1}", propsGroup.transform, propSprites[1], wards[i].x, wards[i].y, 0.86f, i % 2 == 1);
            }
        }

        // 12. Dense stalagmite, crystal & mossy boulder cavern perimeter framing the hidden outpost
        if (propSprites != null && propSprites.Length >= 4)
        {
            for (int gx = 0; gx < mapWidth; gx++)
            {
                for (int gy = 0; gy < mapHeight; gy++)
                {
                    if (isWater[gx, gy] || isCobble[gx, gy] || isReserved[gx, gy]) continue;
                    bool nearEdge = gx <= 3 || gy <= 3 || gx >= mapWidth - 4 || gy >= mapHeight - 4;
                    int roll = rng.Next(100);
                    if (nearEdge ? roll < 76 : roll < 28)
                    {
                        int pIdx = roll < 38 ? 0 : (roll < 62 ? 1 : 3);
                        float scale = 0.74f + (float)rng.NextDouble() * 0.36f;
                        Vector2 pos = GridToLocal(gx, gy) + new Vector2((float)(rng.NextDouble() - 0.5) * 0.22f, (float)(rng.NextDouble() - 0.5) * 0.12f);
                        int order = -Mathf.RoundToInt(pos.y * sortScale);
                        CreateSpriteObject($"CP_{gx}_{gy}", propsGroup.transform, propSprites[pIdx], pos, scale, order, rng.Next(2) == 1);
                    }
                }
            }
        }
        EnsureCollisionTable();
    }

    private void MarkRect(bool[,] cobble, bool[,] reserved, bool[,] water, int x0, int x1, int y0, int y1)
    {
        for (int gx = Mathf.Max(0, x0); gx <= Mathf.Min(mapWidth - 1, x1); gx++)
        {
            for (int gy = Mathf.Max(0, y0); gy <= Mathf.Min(mapHeight - 1, y1); gy++)
            {
                cobble[gx, gy] = true;
                reserved[gx, gy] = true;
                water[gx, gy] = false;
            }
        }
    }

    private void PlaceIf(string objName, Transform parent, Sprite sprite, float gx, float gy, float scale, bool flipX)
    {
        if (sprite == null) return;
        PlaceDepthProp(objName, parent, sprite, gx, gy, scale, flipX);
    }

    private void PlaceFloorDecor(string objName, Transform parent, Sprite sprite, float gx, float gy, float scale, bool flipX)
    {
        Vector2 pos = GridToLocal(gx, gy);
        CreateSpriteObject(objName, parent, sprite, pos, scale, -14950, flipX);
    }

    private void PlaceDepthProp(string objName, Transform parent, Sprite sprite, float gx, float gy, float scale, bool flipX, int orderOverride = int.MinValue)
    {
        Vector2 pos = GridToLocal(gx, gy);
        int order = orderOverride != int.MinValue ? orderOverride : -Mathf.RoundToInt(pos.y * sortScale);
        CreateSpriteObject(objName, parent, sprite, pos, scale, order, flipX);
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
}
