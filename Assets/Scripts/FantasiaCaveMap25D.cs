using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds a sprawling 64x64 subterranean Elf City inside FantasiaCaveRoot (>3x larger than the
/// original 36x36 outpost), complete with:
///  - North Sanctum Citadel & Elder Council Terrace (grand Elven Citadel, crystal wards, council rug)
///  - Central Moon-Crystal Fountain Plaza (floating-prism fountain, lamps, glowing Lumina trees)
///  - West Gatehouse & Merchant Bazaar (exit arch back to Fantasia Forest, Elf EXP potion stall)
///  - East Arcane Monolith & Bioluminescent Grove (lush Moon-Crystal & Violet-Moon cave trees)
///  - South Underground Forge, Armory & Garrison Quarter (forge pavilion, supply stall, beds, crates)
///  - 4 Corner Underground Mirror Lakes framed by custom cave-living trees and Elven houses
/// </summary>
[DisallowMultipleComponent]
public class FantasiaCaveMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Cave Grid Size (Massive Subterranean Elf City)")]
    [SerializeField, Min(24)] private int mapWidth = 64;
    [SerializeField, Min(24)] private int mapHeight = 64;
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

    [Header("Elf Base Props")]
    [SerializeField] private Sprite stallSprite;
    [SerializeField] private Sprite forgeSprite;
    [SerializeField] private Sprite tableSprite;
    [SerializeField] private Sprite rugSprite;
    [SerializeField] private Sprite chestSprite;
    [SerializeField] private Sprite cratesSprite;
    [SerializeField] private Sprite bookshelfSprite;
    [SerializeField] private Sprite bedSprite;
    [SerializeField] private Sprite runeStoneSprite;
    [SerializeField] private Sprite barricadeSprite;

    [Header("Subterranean Elf City & Cave-Living Tree Sprites")]
    [SerializeField] private Sprite elfCitadelSprite;
    [SerializeField] private Sprite elfHouseSprite;
    [SerializeField] private Sprite elfFountainSprite;
    [SerializeField] private Sprite elfLampSprite;
    [SerializeField] private Sprite elfTreeTealSprite;
    [SerializeField] private Sprite elfTreeVioletSprite;

    [Header("Spawn & Exit (Grid Coords)")]
    [SerializeField] private Vector2Int exitGrid = new Vector2Int(6, 32);
    [SerializeField] private Vector2Int spawnGrid = new Vector2Int(9, 32);
    [SerializeField] private Vector2 downStairsGrid = new Vector2(32.0f, 56.0f);

    private const string GeneratedContainerName = "GeneratedCave";

    private readonly List<TileMapLiveSync25D.GridRect> _obstacles = new List<TileMapLiveSync25D.GridRect>();
    private bool[,] _waterMap;
    private bool _collisionBuilt;

    public int MapWidth => mapWidth;
    public int MapHeight => mapHeight;
    public Vector2 SpawnLocalPosition => GridToLocal(spawnGrid.x, spawnGrid.y);
    public Vector2 ExitLocalPosition => GridToLocal(exitGrid.x, exitGrid.y);
    public Vector2 DownStairsLocalPosition => GridToLocal(downStairsGrid.x, downStairsGrid.y);
    public Vector2 DownStairsReturnSpawnLocalPosition => GridToLocal(downStairsGrid.x, downStairsGrid.y - 3.0f);
    public Vector2 MerchantLocalPosition => GridToLocal(15.0f, 28.6f);
    public Vector2 LeaderLocalPosition => GridToLocal(32.0f, 17.8f);

    public void CopySpritesTo(FantasiaCaveFloor2Map25D target)
    {
        if (target == null) return;
        target.SetSprites(
            spriteMaterial,
            floorSprites,
            waterSprite,
            propSprites,
            exitArchSprite,
            tableSprite,
            rugSprite,
            chestSprite,
            cratesSprite,
            bookshelfSprite,
            runeStoneSprite,
            barricadeSprite,
            elfFountainSprite,
            elfLampSprite,
            elfTreeTealSprite,
            elfTreeVioletSprite);
    }

    private void EnsureGenerated()
    {
        if (transform.Find(GeneratedContainerName) == null)
        {
            BuildCave();
        }
        else
        {
            EnsureDownStairsArch();
        }
    }

    private void EnsureDownStairsArch()
    {
        Transform propsGroup = transform.Find(GeneratedContainerName + "/Props");
        if (propsGroup == null) return;

        if (propsGroup.Find("Cave_Down_Arch") == null && exitArchSprite != null)
        {
            PlaceDepthProp("Cave_Down_Arch", propsGroup, exitArchSprite, downStairsGrid.x, downStairsGrid.y, 0.90f, true);
        }
        if (propsGroup.Find("DownStairs_Crystal_W") == null && propSprites != null && propSprites.Length > 1)
        {
            PlaceDepthProp("DownStairs_Crystal_W", propsGroup, propSprites[1], downStairsGrid.x - 2.3f, downStairsGrid.y - 0.8f, 0.86f, false);
        }
        if (propsGroup.Find("DownStairs_Crystal_E") == null && propSprites != null && propSprites.Length > 1)
        {
            PlaceDepthProp("DownStairs_Crystal_E", propsGroup, propSprites[1], downStairsGrid.x + 2.3f, downStairsGrid.y - 0.8f, 0.86f, true);
        }
        Transform decorGroup = transform.Find(GeneratedContainerName + "/FloorDecor");
        if (decorGroup != null && decorGroup.Find("Rug_DownStairs") == null && rugSprite != null)
        {
            PlaceFloorDecor("Rug_DownStairs", decorGroup, rugSprite, downStairsGrid.x, downStairsGrid.y - 2.2f, 1.35f, false);
        }
    }

    private void Awake()
    {
        EnsureGenerated();
        EnsureDownStairsArch();
        RefreshCollisionFromScene(true);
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

    private static bool IsLakeTile(int gx, int gy)
    {
        bool inLake =
            Vector2.Distance(new Vector2(gx, gy), new Vector2(14.5f, 14.5f)) <= 4.3f ||
            Vector2.Distance(new Vector2(gx, gy), new Vector2(49.5f, 14.5f)) <= 4.3f ||
            Vector2.Distance(new Vector2(gx, gy), new Vector2(14.5f, 49.5f)) <= 4.3f ||
            Vector2.Distance(new Vector2(gx, gy), new Vector2(49.5f, 49.5f)) <= 4.3f;
        bool onBridgeOrPlaza =
            (gx >= 24 && gx <= 40 && gy >= 24 && gy <= 40) ||
            (gx >= 5 && gx <= 58 && gy >= 29 && gy <= 35) ||
            (gx >= 29 && gx <= 35 && gy >= 5 && gy <= 58) ||
            (gx >= 20 && gx <= 44 && gy >= 7 && gy <= 23) ||
            (gx >= 20 && gx <= 44 && gy >= 42 && gy <= 56) ||
            (gx >= 6 && gx <= 22 && gy >= 23 && gy <= 41) ||
            (gx >= 42 && gx <= 57 && gy >= 22 && gy <= 42);
        return inLake && !onBridgeOrPlaza;
    }

    public void RefreshCollisionFromScene(bool syncVisuals = true)
    {
        _obstacles.Clear();
        _waterMap = new bool[mapWidth, mapHeight];

        for (int gx = 0; gx < mapWidth; gx++)
        {
            for (int gy = 0; gy < mapHeight; gy++)
            {
                if (IsLakeTile(gx, gy)) _waterMap[gx, gy] = true;
            }
        }

        Transform propsRoot = transform.Find(GeneratedContainerName + "/Props");
        bool synced = TileMapLiveSync25D.CollectLiveProps(
            propsRoot, LocalToGrid, ResolvePropSpec, _obstacles, sortScale, syncVisuals);

        if (!synced)
        {
            AddFallbackObstacles();
        }
        _collisionBuilt = true;
    }

    private void EnsureCollisionTable()
    {
        if (_collisionBuilt && _waterMap != null) return;
        EnsureDownStairsArch();
        RefreshCollisionFromScene(true);
    }

    private static TileMapLiveSync25D.PropSpec ResolvePropSpec(string baseName)
    {
        if (baseName.StartsWith("CP_") ||
            baseName.StartsWith("Cave_Exit_Arch") ||
            baseName.StartsWith("Cave_Down_Arch") ||
            baseName.StartsWith("DownStairs_Crystal_") ||
            baseName.StartsWith("Brazier_") ||
            baseName.StartsWith("WardCrystal_") ||
            baseName.StartsWith("ElfLamp_"))
            return TileMapLiveSync25D.PropSpec.NonSolid(0);

        if (baseName.Contains("Citadel")) return TileMapLiveSync25D.PropSpec.Solid(2.90f, 2.75f, 1.18f, 0, -0.75f, -0.75f);
        if (baseName.Contains("ElfHouse")) return TileMapLiveSync25D.PropSpec.Solid(1.80f, 1.75f, 0.90f, 0, -0.55f, -0.55f);
        if (baseName.Contains("Fountain")) return TileMapLiveSync25D.PropSpec.Solid(1.45f, 1.25f, 1.00f);
        if (baseName.Contains("ElfTree")) return TileMapLiveSync25D.PropSpec.Solid(0.75f, 0.65f, 0.92f);
        if (baseName.Contains("Forge")) return TileMapLiveSync25D.PropSpec.Solid(1.85f, 1.75f, 1.04f, 0, -0.60f, -0.60f);
        if (baseName.Contains("Stall")) return TileMapLiveSync25D.PropSpec.Solid(1.15f, 1.10f, 0.88f, 0, -0.45f, -0.45f);
        if (baseName.Contains("BriefingTable") || baseName.Contains("Table")) return TileMapLiveSync25D.PropSpec.Solid(0.90f, 0.78f, 0.96f);
        if (baseName.Contains("Bed")) return TileMapLiveSync25D.PropSpec.Solid(0.80f, 0.68f, 0.88f);
        if (baseName.Contains("Barricade") || baseName.Contains("Rampart") || baseName.Contains("Log") || baseName.Contains("Rock"))
            return TileMapLiveSync25D.PropSpec.Solid(0.58f, 0.56f, 0.74f);
        if (baseName.Contains("Shelf") || baseName.Contains("Chest") || baseName.Contains("Crates") || baseName.Contains("Rations") || baseName.Contains("Monolith"))
            return TileMapLiveSync25D.PropSpec.Solid(0.52f, 0.52f, 0.84f);
        return TileMapLiveSync25D.PropSpec.Solid(0.50f, 0.50f, 0.85f);
    }

    private void AddFallbackObstacles()
    {
        _obstacles.Add(new TileMapLiveSync25D.GridRect(29.0f, 35.0f, 10.0f, 14.5f)); // Citadel
        _obstacles.Add(new TileMapLiveSync25D.GridRect(30.5f, 33.5f, 30.7f, 33.3f)); // Fountain
        _obstacles.Add(new TileMapLiveSync25D.GridRect(14.0f, 16.0f, 25.8f, 27.2f)); // Elf Stall
        _obstacles.Add(new TileMapLiveSync25D.GridRect(23.4f, 26.6f, 46.7f, 49.3f)); // Forge
        _obstacles.Add(new TileMapLiveSync25D.GridRect(51.4f, 52.6f, 31.4f, 32.6f)); // Monolith
    }

    public bool IsWalkableLocal(Vector2 localPos)
    {
        EnsureCollisionTable();
        Vector2 g = LocalToGrid(localPos);
        if (g.x < 5.0f || g.x > mapWidth - 6.0f || g.y < 5.0f || g.y > mapHeight - 6.0f) return false;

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
            Debug.LogWarning("[FantasiaCaveMap25D] Missing floorSprites; cannot build subterranean Elf city.");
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

        // 1. 4 Symmetrical Underground Mirror Lakes framing the city corners
        for (int gx = 0; gx < mapWidth; gx++)
        {
            for (int gy = 0; gy < mapHeight; gy++)
            {
                if (IsLakeTile(gx, gy))
                {
                    isWater[gx, gy] = true;
                    isReserved[gx, gy] = true;
                }
            }
        }

        // 2. Carve expansive cobblestone boulevards, grand plazas & district terraces
        MarkRect(isCobble, isReserved, isWater, 5, 58, 29, 35);    // Grand East-West Avenue
        MarkRect(isCobble, isReserved, isWater, 29, 35, 5, 58);    // Grand North-South Avenue
        MarkRect(isCobble, isReserved, isWater, 24, 40, 24, 40);   // Central Moon-Crystal Fountain Plaza
        MarkRect(isCobble, isReserved, isWater, 20, 44, 7, 23);    // North Sanctum Citadel & Council Quarter
        MarkRect(isCobble, isReserved, isWater, 6, 22, 23, 41);    // West Gatehouse & Merchant Bazaar
        MarkRect(isCobble, isReserved, isWater, 42, 57, 22, 42);   // East Arcane Sanctuary & Grove Plaza
        MarkRect(isCobble, isReserved, isWater, 20, 44, 42, 56);   // South Forge, Armory & Barracks Quarter

        // Ring promenade looping cleanly around the inner residential city blocks
        MarkRect(isCobble, isReserved, isWater, 19, 45, 21, 23);
        MarkRect(isCobble, isReserved, isWater, 19, 45, 41, 43);
        MarkRect(isCobble, isReserved, isWater, 21, 23, 19, 45);
        MarkRect(isCobble, isReserved, isWater, 41, 43, 19, 45);

        // Keep wide buffer around the entire habitable city clear of random boulders
        for (int gx = 5; gx <= mapWidth - 6; gx++)
        {
            for (int gy = 5; gy <= mapHeight - 6; gy++)
            {
                isReserved[gx, gy] = true;
            }
        }

        // 3. Lay cavern floor & glowing underground lake tiles in exact painter's order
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
                    s = floorSprites[2]; // Carved dark-slate Elf city cobblestone
                }
                else
                {
                    int roll = rng.Next(100);
                    s = (roll < 56 || floorSprites.Length < 2) ? floorSprites[0] : floorSprites[1];
                }
                CreateSpriteObject($"CT_{gx}_{gy}", terrainGroup.transform, s, pos, 1f, order, false);
            }
        }

        // 4. Royal purple & gold arcane rune rugs crowning plazas & thresholds
        if (rugSprite != null)
        {
            PlaceFloorDecor("Rug_CitadelEntry", decorGroup.transform, rugSprite, 32.0f, 18.2f, 1.85f, false);
            PlaceFloorDecor("Rug_PlazaW", decorGroup.transform, rugSprite, 27.0f, 32.0f, 1.25f, false);
            PlaceFloorDecor("Rug_PlazaE", decorGroup.transform, rugSprite, 37.0f, 32.0f, 1.25f, false);
            PlaceFloorDecor("Rug_ElfBazaar", decorGroup.transform, rugSprite, 15.0f, 28.8f, 1.25f, false);
            PlaceFloorDecor("Rug_Barracks", decorGroup.transform, rugSprite, 36.0f, 50.5f, 1.35f, false);
            PlaceFloorDecor("Rug_Sanctuary", decorGroup.transform, rugSprite, 52.0f, 32.0f, 1.45f, false);
        }

        // 5. NORTH DISTRICT — Grand Elven Sanctum Citadel & Council Terrace
        PlaceIf("Elf_Citadel", propsGroup.transform, elfCitadelSprite, 32.0f, 12.2f, 1.18f, false);
        PlaceIf("Council_Table_W", propsGroup.transform, tableSprite, 25.0f, 16.5f, 0.90f, false);
        PlaceIf("Council_Table_E", propsGroup.transform, tableSprite, 39.0f, 16.5f, 0.90f, true);
        PlaceIf("Citadel_Chest_W", propsGroup.transform, chestSprite, 27.5f, 14.2f, 0.84f, false);
        PlaceIf("Citadel_Chest_E", propsGroup.transform, chestSprite, 36.5f, 14.2f, 0.84f, true);

        // 6. CENTRAL PLAZA — Moon-Crystal Fountain surrounded by glow lamps & Lumina trees
        PlaceIf("Plaza_Fountain", propsGroup.transform, elfFountainSprite, 32.0f, 32.0f, 1.00f, false);

        // 7. WEST DISTRICT — Gatehouse back to Fantasia Forest & Elf Merchant Bazaar
        if (exitArchSprite != null)
        {
            PlaceDepthProp("Cave_Exit_Arch", propsGroup.transform, exitArchSprite, exitGrid.x - 1.0f, exitGrid.y - 0.5f, 0.88f, false);
        }
        PlaceIf("Gate_Barricade_N", propsGroup.transform, barricadeSprite, 8.2f, 28.0f, 0.78f, false);
        PlaceIf("Gate_Barricade_S", propsGroup.transform, barricadeSprite, 8.2f, 36.0f, 0.78f, true);
        PlaceIf("Elf_Stall", propsGroup.transform, stallSprite, 15.0f, 26.5f, 0.88f, false);
        PlaceIf("Elf_AlchemyShelf", propsGroup.transform, bookshelfSprite, 18.0f, 26.2f, 0.84f, false);
        PlaceIf("Elf_PotionChest", propsGroup.transform, chestSprite, 12.6f, 26.8f, 0.82f, false);
        PlaceIf("Elf_Crates_S1", propsGroup.transform, cratesSprite, 13.8f, 37.5f, 0.84f, false);
        PlaceIf("Elf_Crates_S2", propsGroup.transform, cratesSprite, 16.0f, 37.6f, 0.82f, true);

        // 8. EAST DISTRICT — Ancient Rune Monolith & Bioluminescent Sanctuary
        PlaceIf("Bastion_Monolith", propsGroup.transform, runeStoneSprite, 52.0f, 32.0f, 1.08f, false);
        PlaceIf("Sanctuary_Shelf_N", propsGroup.transform, bookshelfSprite, 49.0f, 26.5f, 0.84f, false);
        PlaceIf("Sanctuary_Chest_S", propsGroup.transform, chestSprite, 49.0f, 37.5f, 0.84f, false);
        PlaceIf("Sanctuary_Barricade_E", propsGroup.transform, barricadeSprite, 55.6f, 32.0f, 0.78f, true);

        // 9. SOUTH DISTRICT — Underground Forge, Armory & Garrison Quarter
        PlaceIf("Armory_Forge", propsGroup.transform, forgeSprite, 25.0f, 48.0f, 1.04f, false);
        PlaceIf("Armory_Shelf_W", propsGroup.transform, bookshelfSprite, 21.8f, 47.6f, 0.84f, false);
        PlaceIf("Armory_Chest_1", propsGroup.transform, chestSprite, 22.8f, 51.6f, 0.82f, false);
        PlaceIf("Armory_Crates_1", propsGroup.transform, cratesSprite, 25.2f, 52.4f, 0.84f, true);
        PlaceIf("Barracks_SupplyStall", propsGroup.transform, stallSprite, 39.0f, 48.0f, 0.86f, true);
        PlaceIf("Barracks_Bed_1", propsGroup.transform, bedSprite, 35.0f, 52.4f, 0.88f, false);
        PlaceIf("Barracks_Bed_2", propsGroup.transform, bedSprite, 38.2f, 52.4f, 0.88f, false);
        PlaceIf("Barracks_Crates", propsGroup.transform, cratesSprite, 42.0f, 51.8f, 0.84f, false);

        // 10. 8 Charming Elven Residence Houses creating true subterranean city neighborhoods!
        Vector3[] houses =
        {
            new Vector3(11.5f, 24.5f, 0f), // West Bazaar N
            new Vector3(11.5f, 39.5f, 1f), // West Bazaar S
            new Vector3(22.0f, 11.5f, 0f), // Citadel West Wing
            new Vector3(42.0f, 11.5f, 1f), // Citadel East Wing
            new Vector3(45.5f, 24.5f, 0f), // East Sanctuary N
            new Vector3(45.5f, 39.5f, 1f), // East Sanctuary S
            new Vector3(22.0f, 54.0f, 0f), // South Forge Quarter
            new Vector3(42.0f, 54.0f, 1f), // South Garrison Quarter
        };
        for (int i = 0; i < houses.Length; i++)
        {
            PlaceIf($"ElfHouse_{i + 1}", propsGroup.transform, elfHouseSprite, houses[i].x, houses[i].y, 0.90f, houses[i].z > 0.5f);
        }

        // 11. Bespoke Subterranean Cave-Living Trees:
        //     - Moon-Crystal Lumina Trees (teal bioluminescent canopy + glowing cyan crystal roots)
        //     - Violet-Moon Lumina Trees (amethyst-lavender canopy variant)
        Vector4[] caveTrees =
        {
            // Framing the Central Moon-Crystal Fountain Plaza corners
            new Vector4(25.5f, 25.5f, 0.88f, 0),
            new Vector4(38.5f, 25.5f, 0.88f, 1),
            new Vector4(25.5f, 38.5f, 0.88f, 1),
            new Vector4(38.5f, 38.5f, 0.88f, 0),
            // Flanking the Grand Elven Sanctum Citadel
            new Vector4(25.5f, 9.2f, 1.00f, 1),
            new Vector4(38.5f, 9.2f, 1.00f, 0),
            new Vector4(21.2f, 16.8f, 0.84f, 0),
            new Vector4(42.8f, 16.8f, 0.84f, 1),
            // Glowing Lakeside Groves encircling the 4 underground mirror lakes
            new Vector4(8.5f, 10.5f, 0.96f, 0),
            new Vector4(19.5f, 8.2f, 0.90f, 1),
            new Vector4(9.0f, 19.2f, 0.86f, 1),
            new Vector4(44.5f, 8.2f, 0.92f, 0),
            new Vector4(55.5f, 10.5f, 0.98f, 1),
            new Vector4(55.0f, 19.2f, 0.86f, 0),
            new Vector4(8.5f, 44.5f, 0.90f, 0),
            new Vector4(9.0f, 54.0f, 0.96f, 1),
            new Vector4(19.5f, 55.8f, 0.88f, 1),
            new Vector4(44.5f, 55.8f, 0.90f, 0),
            new Vector4(55.5f, 44.5f, 0.92f, 1),
            new Vector4(55.0f, 54.0f, 0.98f, 0),
            // Lush East Bioluminescent Moon Grove framing the Rune Monolith
            new Vector4(53.0f, 24.5f, 0.95f, 0),
            new Vector4(56.2f, 27.2f, 0.88f, 1),
            new Vector4(53.0f, 39.5f, 0.95f, 1),
            new Vector4(56.2f, 36.8f, 0.88f, 0),
            // West Bazaar threshold
            new Vector4(7.8f, 24.5f, 0.86f, 1),
            new Vector4(7.8f, 39.5f, 0.86f, 0),
            // Inner residential garden accents
            new Vector4(19.2f, 26.2f, 0.80f, 1),
            new Vector4(19.2f, 38.2f, 0.80f, 0),
            new Vector4(44.2f, 27.5f, 0.82f, 0),
            new Vector4(44.2f, 36.5f, 0.82f, 1),
        };
        for (int i = 0; i < caveTrees.Length; i++)
        {
            Vector4 t = caveTrees[i];
            Sprite treeSp = (t.w < 0.5f || elfTreeVioletSprite == null) ? elfTreeTealSprite : elfTreeVioletSprite;
            if (treeSp != null)
            {
                string kind = t.w < 0.5f ? "Teal" : "Violet";
                PlaceDepthProp($"ElfTree_{kind}_{i + 1}", propsGroup.transform, treeSp, t.x, t.y, t.z, i % 2 == 1);
            }
        }

        // 12. Graceful Elven Crystal-Blossom Glow Lamps lining every avenue & plaza
        if (elfLampSprite != null)
        {
            Vector2[] lamps =
            {
                // Central Plaza ring
                new Vector2(28.5f, 28.5f), new Vector2(35.5f, 28.5f),
                new Vector2(28.5f, 35.5f), new Vector2(35.5f, 35.5f),
                // West Avenue
                new Vector2(10.5f, 29.0f), new Vector2(10.5f, 35.0f),
                new Vector2(18.0f, 29.0f), new Vector2(18.0f, 35.0f),
                new Vector2(23.5f, 29.0f), new Vector2(23.5f, 35.0f),
                // East Avenue & Monolith
                new Vector2(40.5f, 29.0f), new Vector2(40.5f, 35.0f),
                new Vector2(47.5f, 29.0f), new Vector2(47.5f, 35.0f),
                new Vector2(51.0f, 28.5f), new Vector2(51.0f, 35.5f),
                // North Citadel Approach
                new Vector2(29.0f, 16.5f), new Vector2(35.0f, 16.5f),
                new Vector2(29.0f, 23.0f), new Vector2(35.0f, 23.0f),
                // South Forge & Garrison Approach
                new Vector2(29.0f, 41.0f), new Vector2(35.0f, 41.0f),
                new Vector2(29.0f, 48.0f), new Vector2(35.0f, 48.0f),
            };
            for (int i = 0; i < lamps.Length; i++)
            {
                PlaceDepthProp($"ElfLamp_{i + 1}", propsGroup.transform, elfLampSprite, lamps[i].x, lamps[i].y, 0.72f, i % 2 == 1);
            }
        }

        // 13. Warm Braziers & Arcane Ward Crystals at key city junctions
        if (propSprites != null && propSprites.Length > 2)
        {
            Vector2[] braziers =
            {
                new Vector2(7.0f, 29.5f), new Vector2(7.0f, 34.5f),
                new Vector2(27.0f, 15.0f), new Vector2(37.0f, 15.0f),
                new Vector2(23.2f, 46.8f), new Vector2(27.2f, 46.8f),
                new Vector2(36.8f, 46.8f), new Vector2(41.2f, 46.8f),
            };
            for (int i = 0; i < braziers.Length; i++)
            {
                PlaceDepthProp($"Brazier_{i + 1}", propsGroup.transform, propSprites[2], braziers[i].x, braziers[i].y, 0.68f, false);
            }

            Vector2[] wards =
            {
                new Vector2(24.0f, 24.0f), new Vector2(40.0f, 24.0f),
                new Vector2(24.0f, 40.0f), new Vector2(40.0f, 40.0f),
                new Vector2(52.0f, 28.0f), new Vector2(52.0f, 36.0f),
                new Vector2(28.0f, 8.2f), new Vector2(36.0f, 8.2f),
            };
            for (int i = 0; i < wards.Length; i++)
            {
                PlaceDepthProp($"WardCrystal_{i + 1}", propsGroup.transform, propSprites[1], wards[i].x, wards[i].y, 0.88f, i % 2 == 1);
            }
        }

        // 14. Cavern stalagmite, crystal & mossy mushroom boulder perimeter framing the underground Elf city
        if (propSprites != null && propSprites.Length >= 4)
        {
            for (int gx = 0; gx < mapWidth; gx++)
            {
                for (int gy = 0; gy < mapHeight; gy++)
                {
                    if (isWater[gx, gy] || isCobble[gx, gy] || isReserved[gx, gy]) continue;
                    bool nearEdge = gx <= 3 || gy <= 3 || gx >= mapWidth - 4 || gy >= mapHeight - 4;
                    int roll = rng.Next(100);
                    if (nearEdge ? roll < 82 : roll < 38)
                    {
                        int pIdx = roll < 36 ? 0 : (roll < 64 ? 1 : 3);
                        float scale = 0.78f + (float)rng.NextDouble() * 0.42f;
                        Vector2 pos = GridToLocal(gx, gy) + new Vector2((float)(rng.NextDouble() - 0.5) * 0.24f, (float)(rng.NextDouble() - 0.5) * 0.14f);
                        int order = -Mathf.RoundToInt(pos.y * sortScale);
                        CreateSpriteObject($"CP_{gx}_{gy}", propsGroup.transform, propSprites[pIdx], pos, scale, order, rng.Next(2) == 1);
                    }
                }
            }
        }

        EnsureDownStairsArch();
        RefreshCollisionFromScene(true);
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
