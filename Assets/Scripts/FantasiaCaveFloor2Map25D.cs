using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds a deeper 48x48 subterranean Crystal Sanctum cavern ("Hang Làng Elf - Tầng 2")
/// inside FantasiaCaveFloor2Root, accessed from the South downward archway in FantasiaCaveRoot.
/// Reuses existing Elf Cave sprites copied at runtime from FantasiaCaveMap25D, tinted with a
/// deeper sapphire-violet bioluminescent palette for clear underground depth contrast.
/// </summary>
[DisallowMultipleComponent]
public class FantasiaCaveFloor2Map25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Cave Floor 2 Grid Size")]
    [SerializeField, Min(24)] private int mapWidth = 48;
    [SerializeField, Min(24)] private int mapHeight = 48;
    [SerializeField] private int seed = 90922;

    [Header("Tile Spacing (2:1 Isometric)")]
    [SerializeField] private float tileStepX = 0.94f;
    [SerializeField] private float tileStepY = 0.47f;
    [SerializeField] private float sortScale = 100f;

    [Header("Base Cave Sprites (copied automatically from FantasiaCaveMap25D if null)")]
    [SerializeField] private Material spriteMaterial;
    [SerializeField] private Sprite[] floorSprites;
    [SerializeField] private Sprite waterSprite;
    [SerializeField] private Sprite[] propSprites;
    [SerializeField] private Sprite exitArchSprite;

    [Header("Elf Base Props")]
    [SerializeField] private Sprite tableSprite;
    [SerializeField] private Sprite rugSprite;
    [SerializeField] private Sprite chestSprite;
    [SerializeField] private Sprite cratesSprite;
    [SerializeField] private Sprite bookshelfSprite;
    [SerializeField] private Sprite runeStoneSprite;
    [SerializeField] private Sprite barricadeSprite;

    [Header("Crystal Sanctum & Bioluminescent Tree Sprites")]
    [SerializeField] private Sprite elfFountainSprite;
    [SerializeField] private Sprite elfLampSprite;
    [SerializeField] private Sprite elfTreeTealSprite;
    [SerializeField] private Sprite elfTreeVioletSprite;

    [Header("Spawn & Exit (Grid Coords)")]
    [SerializeField] private Vector2 exitGrid = new Vector2(24.0f, 8.2f);
    [SerializeField] private Vector2 spawnGrid = new Vector2(24.0f, 11.6f);

    private const string GeneratedContainerName = "GeneratedCaveFloor2";

    private readonly List<TileMapLiveSync25D.GridRect> _obstacles = new List<TileMapLiveSync25D.GridRect>();
    private bool[,] _waterMap;
    private bool _collisionBuilt;

    public int MapWidth => mapWidth;
    public int MapHeight => mapHeight;
    public Vector2 SpawnLocalPosition => GridToLocal(spawnGrid.x, spawnGrid.y);
    public Vector2 ExitLocalPosition => GridToLocal(exitGrid.x, exitGrid.y);
    public Vector2 AltarLocalPosition => GridToLocal(24.0f, 38.0f);

    public void SetSprites(
        Material mat,
        Sprite[] floors,
        Sprite water,
        Sprite[] props,
        Sprite exitArch,
        Sprite table,
        Sprite rug,
        Sprite chest,
        Sprite crates,
        Sprite bookshelf,
        Sprite runeStone,
        Sprite barricade,
        Sprite fountain,
        Sprite lamp,
        Sprite treeTeal,
        Sprite treeViolet)
    {
        if (mat != null) spriteMaterial = mat;
        if (floors != null && floors.Length > 0) floorSprites = floors;
        if (water != null) waterSprite = water;
        if (props != null && props.Length > 0) propSprites = props;
        if (exitArch != null) exitArchSprite = exitArch;
        if (table != null) tableSprite = table;
        if (rug != null) rugSprite = rug;
        if (chest != null) chestSprite = chest;
        if (crates != null) cratesSprite = crates;
        if (bookshelf != null) bookshelfSprite = bookshelf;
        if (runeStone != null) runeStoneSprite = runeStone;
        if (barricade != null) barricadeSprite = barricade;
        if (fountain != null) elfFountainSprite = fountain;
        if (lamp != null) elfLampSprite = lamp;
        if (treeTeal != null) elfTreeTealSprite = treeTeal;
        if (treeViolet != null) elfTreeVioletSprite = treeViolet;
    }

    public void EnsureGenerated()
    {
        if (transform.Find(GeneratedContainerName) == null)
        {
            BuildCaveFloor2();
        }
    }

    private void Awake()
    {
        if (floorSprites == null || floorSprites.Length == 0)
        {
            FantasiaCaveMap25D floor1 = FindAnyObjectByType<FantasiaCaveMap25D>(FindObjectsInactive.Include);
            if (floor1 != null) floor1.CopySpritesTo(this);
        }
        EnsureGenerated();
        RefreshCollisionFromScene(true);
        EnsureFloor2Enemies();
    }

    private void EnsureFloor2Enemies()
    {
        DungeonEnemySpawner25D.SpawnDef[] defs =
        {
            new DungeonEnemySpawner25D.SpawnDef { objectName = "CrystalWisp_01", displayName = "Tinh Linh Pha Lê", attackVerb = "phóng tia tinh thể", sheetKey = "CrystalWisp", isBoss = false, gridPos = new Vector2(13.5f, 24.0f), scale = 0.58f, hp = 120, damage = 17, exp = 85, gold = 130, speed = 1.55f, patrolRad = 2.0f, aggroRad = 4.2f, leashRad = 7.5f, hitRad = 0.78f, hitCd = 1.35f, respawnMin = 24f, respawnMax = 0f },
            new DungeonEnemySpawner25D.SpawnDef { objectName = "CrystalWisp_02", displayName = "Tinh Linh Pha Lê", attackVerb = "phóng tia tinh thể", sheetKey = "CrystalWisp", isBoss = false, gridPos = new Vector2(16.5f, 22.5f), scale = 0.58f, hp = 120, damage = 17, exp = 85, gold = 130, speed = 1.55f, patrolRad = 2.0f, aggroRad = 4.2f, leashRad = 7.5f, hitRad = 0.78f, hitCd = 1.35f, respawnMin = 24f, respawnMax = 0f },
            new DungeonEnemySpawner25D.SpawnDef { objectName = "CrystalWisp_03", displayName = "Tinh Linh Pha Lê", attackVerb = "phóng tia tinh thể", sheetKey = "CrystalWisp", isBoss = false, gridPos = new Vector2(31.5f, 22.5f), scale = 0.58f, hp = 120, damage = 17, exp = 85, gold = 130, speed = 1.55f, patrolRad = 2.0f, aggroRad = 4.2f, leashRad = 7.5f, hitRad = 0.78f, hitCd = 1.35f, respawnMin = 24f, respawnMax = 0f },
            new DungeonEnemySpawner25D.SpawnDef { objectName = "CrystalWisp_04", displayName = "Tinh Linh Pha Lê", attackVerb = "phóng tia tinh thể", sheetKey = "CrystalWisp", isBoss = false, gridPos = new Vector2(34.5f, 24.0f), scale = 0.58f, hp = 120, damage = 17, exp = 85, gold = 130, speed = 1.55f, patrolRad = 2.0f, aggroRad = 4.2f, leashRad = 7.5f, hitRad = 0.78f, hitCd = 1.35f, respawnMin = 24f, respawnMax = 0f },
            new DungeonEnemySpawner25D.SpawnDef { objectName = "CrystalWisp_05", displayName = "Tinh Linh Pha Lê", attackVerb = "phóng tia tinh thể", sheetKey = "CrystalWisp", isBoss = false, gridPos = new Vector2(24.0f, 18.5f), scale = 0.58f, hp = 120, damage = 17, exp = 85, gold = 130, speed = 1.55f, patrolRad = 2.0f, aggroRad = 4.2f, leashRad = 7.5f, hitRad = 0.78f, hitCd = 1.35f, respawnMin = 24f, respawnMax = 0f },
            new DungeonEnemySpawner25D.SpawnDef { objectName = "CrystalGolem_01", displayName = "Golem Tinh Thể", attackVerb = "nghiền pha lê", sheetKey = "CrystalGolem", isBoss = false, gridPos = new Vector2(21.0f, 30.5f), scale = 0.76f, hp = 210, damage = 24, exp = 140, gold = 210, speed = 1.15f, patrolRad = 1.6f, aggroRad = 4.0f, leashRad = 7.0f, hitRad = 0.88f, hitCd = 1.60f, respawnMin = 28f, respawnMax = 0f },
            new DungeonEnemySpawner25D.SpawnDef { objectName = "CrystalGolem_02", displayName = "Golem Tinh Thể", attackVerb = "nghiền pha lê", sheetKey = "CrystalGolem", isBoss = false, gridPos = new Vector2(27.0f, 30.5f), scale = 0.76f, hp = 210, damage = 24, exp = 140, gold = 210, speed = 1.15f, patrolRad = 1.6f, aggroRad = 4.0f, leashRad = 7.0f, hitRad = 0.88f, hitCd = 1.60f, respawnMin = 28f, respawnMax = 0f },
            new DungeonEnemySpawner25D.SpawnDef { objectName = "CrystalGolem_03", displayName = "Golem Tinh Thể", attackVerb = "nghiền pha lê", sheetKey = "CrystalGolem", isBoss = false, gridPos = new Vector2(18.5f, 34.5f), scale = 0.76f, hp = 210, damage = 24, exp = 140, gold = 210, speed = 1.15f, patrolRad = 1.6f, aggroRad = 4.0f, leashRad = 7.0f, hitRad = 0.88f, hitCd = 1.60f, respawnMin = 28f, respawnMax = 0f },
            new DungeonEnemySpawner25D.SpawnDef { objectName = "CrystalGolem_04", displayName = "Golem Tinh Thể", attackVerb = "nghiền pha lê", sheetKey = "CrystalGolem", isBoss = false, gridPos = new Vector2(29.5f, 34.5f), scale = 0.76f, hp = 210, damage = 24, exp = 140, gold = 210, speed = 1.15f, patrolRad = 1.6f, aggroRad = 4.0f, leashRad = 7.0f, hitRad = 0.88f, hitCd = 1.60f, respawnMin = 28f, respawnMax = 0f },
            new DungeonEnemySpawner25D.SpawnDef { objectName = "MoonCrystal_Boss", displayName = "Hộ Vệ Nguyệt Tinh", attackVerb = "bùng nổ nguyệt tinh", sheetKey = "MoonCrystalBoss", isBoss = true, gridPos = new Vector2(24.0f, 35.0f), scale = 1.05f, hp = 1150, damage = 42, exp = 850, gold = 1500, speed = 1.32f, patrolRad = 1.8f, aggroRad = 5.2f, leashRad = 9.5f, hitRad = 1.12f, hitCd = 1.65f, respawnMin = 180f, respawnMax = 300f },
        };
        DungeonEnemySpawner25D.EnsureEnemies(transform, "CaveFloor2Enemies", GridToLocal, spriteMaterial, defs);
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
        bool inPool =
            Vector2.Distance(new Vector2(gx, gy), new Vector2(12.5f, 16.5f)) <= 4.0f ||
            Vector2.Distance(new Vector2(gx, gy), new Vector2(35.5f, 16.5f)) <= 4.0f ||
            Vector2.Distance(new Vector2(gx, gy), new Vector2(12.5f, 32.5f)) <= 4.0f ||
            Vector2.Distance(new Vector2(gx, gy), new Vector2(35.5f, 32.5f)) <= 4.0f;

        bool onWalkway =
            (gx >= 20 && gx <= 28 && gy >= 6 && gy <= 42) ||
            (gx >= 6 && gx <= 42 && gy >= 21 && gy <= 27) ||
            (gx >= 17 && gx <= 31 && gy >= 18 && gy <= 30) ||
            (gx >= 15 && gx <= 33 && gy >= 34 && gy <= 42);

        return inPool && !onWalkway;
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
            _obstacles.Add(new TileMapLiveSync25D.GridRect(22.5f, 25.5f, 22.8f, 25.2f));
            _obstacles.Add(new TileMapLiveSync25D.GridRect(23.3f, 24.7f, 37.3f, 38.7f));
        }
        _collisionBuilt = true;
    }

    private void EnsureCollisionTable()
    {
        if (_collisionBuilt && _waterMap != null) return;
        RefreshCollisionFromScene(true);
    }

    private static TileMapLiveSync25D.PropSpec ResolvePropSpec(string baseName)
    {
        if (baseName.StartsWith("CP2_") ||
            baseName.StartsWith("Cave2_Exit_Arch") ||
            baseName.StartsWith("Brazier2_") ||
            baseName.StartsWith("WardCrystal2_") ||
            baseName.StartsWith("ElfLamp2_"))
            return TileMapLiveSync25D.PropSpec.NonSolid(0);

        if (baseName.Contains("Fountain")) return TileMapLiveSync25D.PropSpec.Solid(1.40f, 1.20f, 1.02f);
        if (baseName.Contains("ElfTree")) return TileMapLiveSync25D.PropSpec.Solid(0.72f, 0.62f, 0.90f);
        if (baseName.Contains("Table")) return TileMapLiveSync25D.PropSpec.Solid(0.88f, 0.76f, 0.92f);
        if (baseName.Contains("Barricade")) return TileMapLiveSync25D.PropSpec.Solid(0.58f, 0.56f, 0.76f);
        if (baseName.Contains("Shelf") || baseName.Contains("Chest") || baseName.Contains("Crates") || baseName.Contains("Monolith"))
            return TileMapLiveSync25D.PropSpec.Solid(0.52f, 0.52f, 0.86f);
        return TileMapLiveSync25D.PropSpec.Solid(0.50f, 0.50f, 0.85f);
    }

    public bool IsWalkableLocal(Vector2 localPos)
    {
        EnsureCollisionTable();
        Vector2 g = LocalToGrid(localPos);
        if (g.x < 5.0f || g.x > mapWidth - 6.0f || g.y < 5.5f || g.y > mapHeight - 6.0f) return false;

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

    public void BuildCaveFloor2()
    {
        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        if (floorSprites == null || floorSprites.Length == 0)
        {
            Debug.LogWarning("[FantasiaCaveFloor2Map25D] Missing floorSprites; cannot build Elf Cave Floor 2.");
            return;
        }

        GameObject root = new GameObject(GeneratedContainerName);
        root.transform.SetParent(transform, false);

        Transform terrainGroup = new GameObject("Terrain").transform;
        terrainGroup.SetParent(root.transform, false);

        Transform decorGroup = new GameObject("FloorDecor").transform;
        decorGroup.SetParent(root.transform, false);

        Transform propsGroup = new GameObject("Props").transform;
        propsGroup.SetParent(root.transform, false);

        System.Random rng = new System.Random(seed);
        bool[,] isWater = new bool[mapWidth, mapHeight];
        bool[,] isCobble = new bool[mapWidth, mapHeight];
        bool[,] isReserved = new bool[mapWidth, mapHeight];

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

        // Expansive deep-cavern cobblestone crossways & sanctum plazas
        MarkRect(isCobble, isReserved, isWater, 20, 28, 6, 42);    // North-South Grand Shaft
        MarkRect(isCobble, isReserved, isWater, 6, 42, 21, 27);    // West-East Crossway
        MarkRect(isCobble, isReserved, isWater, 17, 31, 18, 30);   // Central Sunken Prism Plaza
        MarkRect(isCobble, isReserved, isWater, 15, 33, 34, 42);   // South Crystal Sanctum Altar
        MarkRect(isCobble, isReserved, isWater, 17, 31, 6, 15);    // North Entry Chamber
        MarkRect(isCobble, isReserved, isWater, 6, 14, 19, 29);    // West Relic Alcove
        MarkRect(isCobble, isReserved, isWater, 34, 42, 19, 29);   // East Archive Alcove

        for (int gx = 5; gx <= mapWidth - 6; gx++)
        {
            for (int gy = 5; gy <= mapHeight - 6; gy++)
            {
                isReserved[gx, gy] = true;
            }
        }

        // Deeper indigo-teal underground floor tint to visually distinguish Floor 2 from Floor 1
        Color deepFloorTint = new Color(0.70f, 0.76f, 0.96f, 1f);
        Color deepPathTint = new Color(0.78f, 0.74f, 0.98f, 1f);
        Color deepWaterTint = new Color(0.58f, 0.78f, 1.00f, 1f);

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
                Color tint;
                if (isWater[gx, gy] && waterSprite != null)
                {
                    s = waterSprite;
                    tint = deepWaterTint;
                }
                else if (isCobble[gx, gy] && floorSprites.Length > 2)
                {
                    s = floorSprites[2];
                    tint = deepPathTint;
                }
                else
                {
                    int roll = rng.Next(100);
                    s = (roll < 55 || floorSprites.Length < 2) ? floorSprites[0] : floorSprites[1];
                    tint = deepFloorTint;
                }
                CreateSpriteObject($"CT2_{gx}_{gy}", terrainGroup, s, pos, 1f, order, false, tint);
            }
        }

        // Royal arcane rune rugs along the descent, central plaza & altar
        if (rugSprite != null)
        {
            PlaceFloorDecor("Rug2_Entry", decorGroup, rugSprite, 24.0f, 12.2f, 1.45f, false);
            PlaceFloorDecor("Rug2_PlazaW", decorGroup, rugSprite, 19.6f, 24.0f, 1.18f, false);
            PlaceFloorDecor("Rug2_PlazaE", decorGroup, rugSprite, 28.4f, 24.0f, 1.18f, true);
            PlaceFloorDecor("Rug2_Altar", decorGroup, rugSprite, 24.0f, 36.2f, 1.80f, false);
        }

        // NORTH — Return archway back up to Hang Làng Elf (Tầng 1)
        if (exitArchSprite != null)
        {
            PlaceDepthProp("Cave2_Exit_Arch", propsGroup, exitArchSprite, exitGrid.x, exitGrid.y - 0.6f, 0.92f, false);
        }
        PlaceIf("Gate2_Barricade_W", propsGroup, barricadeSprite, 20.6f, 9.6f, 0.78f, false);
        PlaceIf("Gate2_Barricade_E", propsGroup, barricadeSprite, 27.4f, 9.6f, 0.78f, true);

        // CENTER — Sunken Moon-Prism Fountain
        PlaceIf("Sanctum_Fountain", propsGroup, elfFountainSprite, 24.0f, 24.0f, 1.04f, false);

        // WEST — Ancient Relic Alcove
        PlaceIf("West_Table", propsGroup, tableSprite, 9.5f, 24.0f, 0.90f, false);
        PlaceIf("West_Shelf", propsGroup, bookshelfSprite, 8.2f, 20.8f, 0.86f, false);
        PlaceIf("West_Crates", propsGroup, cratesSprite, 8.8f, 27.4f, 0.84f, false);

        // EAST — Subterranean Archive Alcove
        PlaceIf("East_Table", propsGroup, tableSprite, 38.5f, 24.0f, 0.90f, true);
        PlaceIf("East_Shelf", propsGroup, bookshelfSprite, 39.8f, 20.8f, 0.86f, true);
        PlaceIf("East_Crates", propsGroup, cratesSprite, 39.2f, 27.4f, 0.84f, true);

        // SOUTH — Deep Crystal Sanctum Altar & Treasure Hoard
        PlaceIf("Deep_Monolith", propsGroup, runeStoneSprite, 24.0f, 38.0f, 1.18f, false);
        PlaceIf("Deep_Chest_W1", propsGroup, chestSprite, 19.2f, 37.8f, 0.86f, false);
        PlaceIf("Deep_Chest_W2", propsGroup, chestSprite, 21.4f, 39.6f, 0.86f, false);
        PlaceIf("Deep_Chest_E1", propsGroup, chestSprite, 26.6f, 39.6f, 0.86f, true);
        PlaceIf("Deep_Chest_E2", propsGroup, chestSprite, 28.8f, 37.8f, 0.86f, true);

        // Bioluminescent Cave Trees framing the 4 sunken mirror pools & sanctum
        Vector4[] caveTrees =
        {
            new Vector4(18.0f, 19.0f, 0.88f, 1),
            new Vector4(30.0f, 19.0f, 0.88f, 0),
            new Vector4(18.0f, 29.0f, 0.88f, 0),
            new Vector4(30.0f, 29.0f, 0.88f, 1),
            new Vector4(7.8f, 10.5f, 0.94f, 1),
            new Vector4(40.2f, 10.5f, 0.94f, 0),
            new Vector4(7.8f, 39.2f, 0.96f, 0),
            new Vector4(40.2f, 39.2f, 0.96f, 1),
            new Vector4(15.8f, 36.2f, 0.86f, 1),
            new Vector4(32.2f, 36.2f, 0.86f, 0),
        };
        for (int i = 0; i < caveTrees.Length; i++)
        {
            Vector4 t = caveTrees[i];
            Sprite treeSp = (t.w < 0.5f || elfTreeVioletSprite == null) ? elfTreeTealSprite : elfTreeVioletSprite;
            if (treeSp != null)
            {
                string kind = t.w < 0.5f ? "Teal" : "Violet";
                PlaceDepthProp($"ElfTree2_{kind}_{i + 1}", propsGroup, treeSp, t.x, t.y, t.z, i % 2 == 1);
            }
        }

        // Glow lamps lining the subterranean stone bridges
        if (elfLampSprite != null)
        {
            Vector2[] lamps =
            {
                new Vector2(21.2f, 12.6f), new Vector2(26.8f, 12.6f),
                new Vector2(21.2f, 19.8f), new Vector2(26.8f, 19.8f),
                new Vector2(21.2f, 28.2f), new Vector2(26.8f, 28.2f),
                new Vector2(14.5f, 21.8f), new Vector2(14.5f, 26.2f),
                new Vector2(33.5f, 21.8f), new Vector2(33.5f, 26.2f),
                new Vector2(20.5f, 34.4f), new Vector2(27.5f, 34.4f),
            };
            for (int i = 0; i < lamps.Length; i++)
            {
                PlaceDepthProp($"ElfLamp2_{i + 1}", propsGroup, elfLampSprite, lamps[i].x, lamps[i].y, 0.72f, i % 2 == 1);
            }
        }

        // Ward crystals & braziers illuminating the deeper sanctum
        if (propSprites != null && propSprites.Length > 2)
        {
            Vector2[] braziers =
            {
                new Vector2(22.0f, 9.6f), new Vector2(26.0f, 9.6f),
                new Vector2(19.6f, 35.8f), new Vector2(28.4f, 35.8f),
                new Vector2(11.4f, 22.0f), new Vector2(36.6f, 22.0f),
            };
            for (int i = 0; i < braziers.Length; i++)
            {
                PlaceDepthProp($"Brazier2_{i + 1}", propsGroup, propSprites[2], braziers[i].x, braziers[i].y, 0.68f, false);
            }

            Vector2[] wards =
            {
                new Vector2(17.4f, 21.4f), new Vector2(30.6f, 21.4f),
                new Vector2(17.4f, 26.6f), new Vector2(30.6f, 26.6f),
                new Vector2(20.6f, 39.2f), new Vector2(27.4f, 39.2f),
                new Vector2(22.2f, 37.0f), new Vector2(25.8f, 37.0f),
            };
            for (int i = 0; i < wards.Length; i++)
            {
                PlaceDepthProp($"WardCrystal2_{i + 1}", propsGroup, propSprites[1], wards[i].x, wards[i].y, 0.90f, i % 2 == 1);
            }
        }

        // Outer stalagmite, crystal & mushroom boulder perimeter
        if (propSprites != null && propSprites.Length >= 4)
        {
            for (int gx = 0; gx < mapWidth; gx++)
            {
                for (int gy = 0; gy < mapHeight; gy++)
                {
                    if (isWater[gx, gy] || isCobble[gx, gy] || isReserved[gx, gy]) continue;
                    bool nearEdge = gx <= 3 || gy <= 3 || gx >= mapWidth - 4 || gy >= mapHeight - 4;
                    int roll = rng.Next(100);
                    if (nearEdge ? roll < 84 : roll < 42)
                    {
                        int pIdx = roll < 34 ? 0 : (roll < 68 ? 1 : 3);
                        float scale = 0.80f + (float)rng.NextDouble() * 0.44f;
                        Vector2 pos = GridToLocal(gx, gy) + new Vector2((float)(rng.NextDouble() - 0.5) * 0.24f, (float)(rng.NextDouble() - 0.5) * 0.14f);
                        int order = -Mathf.RoundToInt(pos.y * sortScale);
                        CreateSpriteObject($"CP2_{gx}_{gy}", propsGroup, propSprites[pIdx], pos, scale, order, rng.Next(2) == 1, new Color(0.84f, 0.86f, 1.0f, 1f));
                    }
                }
            }
        }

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
        CreateSpriteObject(objName, parent, sprite, pos, scale, -14950, flipX, new Color(0.90f, 0.84f, 1.0f, 1f));
    }

    private void PlaceDepthProp(string objName, Transform parent, Sprite sprite, float gx, float gy, float scale, bool flipX)
    {
        Vector2 pos = GridToLocal(gx, gy);
        int order = -Mathf.RoundToInt(pos.y * sortScale);
        CreateSpriteObject(objName, parent, sprite, pos, scale, order, flipX, Color.white);
    }

    private GameObject CreateSpriteObject(string objName, Transform parent, Sprite sprite, Vector2 localPos, float scale, int sortingOrder, bool flipX, Color tint)
    {
        GameObject go = new GameObject(objName);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);
        go.transform.localScale = Vector3.one * scale;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
        sr.color = tint;
        sr.sortingOrder = sortingOrder;
        sr.flipX = flipX;
        return go;
    }
}
