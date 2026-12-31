using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Grand 22x16 2:1 dimetric isometric Ancient Egyptian Pharaoh Burial Chamber ("Bên trong Kim Tự Tháp").
/// Entered from the SW temple portal of Desert_Great_Pyramid in FantasiaDesertRoot (grid 63.8, 29.6).
/// Features:
/// - Warm sandstone flagstones with lapis-gold frieze border & radiant Golden Dais at the North end
/// - Deep royal lapis-blue & gold ceremonial cross-carpet from the solar portal to the Pharaoh Sarcophagus
/// - Monumental Golden Pharaoh Sarcophagus & Nemes burial mask on a stepped lapis shrine
/// - 6 towering Egyptian Lotus-Capital Columns painted in turquoise, lapis & carnelian bands
/// - 4 Obsidian Anubis Jackal Guardian Statues watching over the burial chamber
/// - 8 blazing Golden Temple Braziers casting warm amber firelight across the sandstone hall
/// - 4 Pharaoh Treasury Chests & 4 Canopic Jar Sanctuary Plinths
/// - Auto-loads all sprites from Resources/FantasiaPyramidInterior/.
/// </summary>
[DisallowMultipleComponent]
public class FantasiaPyramidInteriorMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Grid Size")]
    [SerializeField] private int mapWidth = 22;
    [SerializeField] private int mapHeight = 16;
    [SerializeField] private float tileStepX = 1.26f;
    [SerializeField] private float tileStepY = 0.63f;
    [SerializeField] private float sortScale = 100f;
    [SerializeField] private Material spriteMaterial;

    [Header("Floors & Carpet")]
    [SerializeField] private Sprite floorSandstone;
    [SerializeField] private Sprite floorBorder;
    [SerializeField] private Sprite floorGoldDais;
    [SerializeField] private Sprite carpetRoyal;

    [Header("Walls & Door")]
    [SerializeField] private Sprite wallSE;
    [SerializeField] private Sprite wallSW;
    [SerializeField] private Sprite reliefSE;
    [SerializeField] private Sprite reliefSW;
    [SerializeField] private Sprite doorSE;

    [Header("Burial Chamber Props")]
    [SerializeField] private Sprite sarcophagusSprite;
    [SerializeField] private Sprite pillarSprite;
    [SerializeField] private Sprite anubisSprite;
    [SerializeField] private Sprite brazierSprite;
    [SerializeField] private Sprite chestSprite;
    [SerializeField] private Sprite urnsSprite;

    private const string GeneratedContainerName = "GeneratedPyramidInterior";
    private const string LayoutVersionTag = "__PyramidInterior_v3_Stairs";
    private const string ResourcePrefix = "FantasiaPyramidInterior/";

    private readonly List<Rect> _blockedRects = new List<Rect>();
    private bool _boundsBuilt;

    public int MapWidth => mapWidth;
    public int MapHeight => mapHeight;
    public Vector2 ExitTriggerLocal => GridToLocal(0.25f, 7.5f);
    public Vector2 ExitSpawnLocal => GridToLocal(1.95f, 7.5f);
    public Vector2 StairsDownLocal => GridToLocal(11.5f, 13.4f);
    public Vector2 StairsDownSpawnLocal => GridToLocal(11.5f, 11.4f);
    public Vector2 SarcophagusLocal => GridToLocal(11.5f, 2.4f);
    public Vector2 CenterLocal => GridToLocal(mapWidth * 0.5f, mapHeight * 0.5f);

    private void EnsureSpritesLoaded()
    {
        if (floorSandstone == null) floorSandstone = Resources.Load<Sprite>(ResourcePrefix + "pyr_floor_sandstone");
        if (floorBorder == null) floorBorder = Resources.Load<Sprite>(ResourcePrefix + "pyr_floor_border");
        if (floorGoldDais == null) floorGoldDais = Resources.Load<Sprite>(ResourcePrefix + "pyr_floor_gold_dais");
        if (carpetRoyal == null) carpetRoyal = Resources.Load<Sprite>(ResourcePrefix + "pyr_carpet_royal");
        if (wallSE == null) wallSE = Resources.Load<Sprite>(ResourcePrefix + "pyr_wall_se");
        if (wallSW == null) wallSW = Resources.Load<Sprite>(ResourcePrefix + "pyr_wall_sw");
        if (reliefSE == null) reliefSE = Resources.Load<Sprite>(ResourcePrefix + "pyr_relief_se");
        if (reliefSW == null) reliefSW = Resources.Load<Sprite>(ResourcePrefix + "pyr_relief_sw");
        if (doorSE == null) doorSE = Resources.Load<Sprite>(ResourcePrefix + "pyr_door_se");
        if (sarcophagusSprite == null) sarcophagusSprite = Resources.Load<Sprite>(ResourcePrefix + "pyr_sarcophagus");
        if (pillarSprite == null) pillarSprite = Resources.Load<Sprite>(ResourcePrefix + "pyr_pillar");
        if (anubisSprite == null) anubisSprite = Resources.Load<Sprite>(ResourcePrefix + "pyr_anubis");
        if (brazierSprite == null) brazierSprite = Resources.Load<Sprite>(ResourcePrefix + "pyr_brazier");
        if (chestSprite == null) chestSprite = Resources.Load<Sprite>(ResourcePrefix + "pyr_chest");
        if (urnsSprite == null) urnsSprite = Resources.Load<Sprite>(ResourcePrefix + "pyr_urns");
    }

    private void EnsureGenerated()
    {
        Transform gen = transform.Find(GeneratedContainerName);
        if (gen == null || gen.Find(LayoutVersionTag) == null)
        {
            BuildMap();
        }
    }

    private void Awake()
    {
        EnsureSpritesLoaded();
        EnsureGenerated();
        EnsureBounds();
        EnsurePyramidEnemies();
    }

    private void EnsurePyramidEnemies()
    {
        DungeonEnemySpawner25D.SpawnDef[] defs =
        {
            new DungeonEnemySpawner25D.SpawnDef { objectName = "GoldenScarab_01", displayName = "Bọ Hung Vàng", attackVerb = "kẹp càng vàng", sheetKey = "GoldenScarab", isBoss = false, gridPos = new Vector2(8.5f, 7.5f), scale = 0.68f, hp = 135, damage = 19, exp = 95, gold = 150, speed = 1.60f, patrolRad = 1.5f, aggroRad = 3.8f, leashRad = 6.5f, hitRad = 0.78f, hitCd = 1.30f, respawnMin = 24f, respawnMax = 0f },
            new DungeonEnemySpawner25D.SpawnDef { objectName = "GoldenScarab_02", displayName = "Bọ Hung Vàng", attackVerb = "kẹp càng vàng", sheetKey = "GoldenScarab", isBoss = false, gridPos = new Vector2(10.5f, 10.5f), scale = 0.68f, hp = 135, damage = 19, exp = 95, gold = 150, speed = 1.60f, patrolRad = 1.5f, aggroRad = 3.8f, leashRad = 6.5f, hitRad = 0.78f, hitCd = 1.30f, respawnMin = 24f, respawnMax = 0f },
            new DungeonEnemySpawner25D.SpawnDef { objectName = "GoldenScarab_03", displayName = "Bọ Hung Vàng", attackVerb = "kẹp càng vàng", sheetKey = "GoldenScarab", isBoss = false, gridPos = new Vector2(13.5f, 10.5f), scale = 0.68f, hp = 135, damage = 19, exp = 95, gold = 150, speed = 1.60f, patrolRad = 1.5f, aggroRad = 3.8f, leashRad = 6.5f, hitRad = 0.78f, hitCd = 1.30f, respawnMin = 24f, respawnMax = 0f },
            new DungeonEnemySpawner25D.SpawnDef { objectName = "GoldenScarab_04", displayName = "Bọ Hung Vàng", attackVerb = "kẹp càng vàng", sheetKey = "GoldenScarab", isBoss = false, gridPos = new Vector2(14.5f, 7.5f), scale = 0.68f, hp = 135, damage = 19, exp = 95, gold = 150, speed = 1.60f, patrolRad = 1.5f, aggroRad = 3.8f, leashRad = 6.5f, hitRad = 0.78f, hitCd = 1.30f, respawnMin = 24f, respawnMax = 0f },
            new DungeonEnemySpawner25D.SpawnDef { objectName = "AncientMummy_01", displayName = "Xác Ướp Cổ Đại", attackVerb = "quấn băng nguyền", sheetKey = "AncientMummy", isBoss = false, gridPos = new Vector2(9.5f, 5.2f), scale = 0.80f, hp = 230, damage = 26, exp = 155, gold = 230, speed = 1.15f, patrolRad = 1.4f, aggroRad = 3.8f, leashRad = 6.5f, hitRad = 0.85f, hitCd = 1.55f, respawnMin = 28f, respawnMax = 0f },
            new DungeonEnemySpawner25D.SpawnDef { objectName = "AncientMummy_02", displayName = "Xác Ướp Cổ Đại", attackVerb = "quấn băng nguyền", sheetKey = "AncientMummy", isBoss = false, gridPos = new Vector2(13.5f, 5.2f), scale = 0.80f, hp = 230, damage = 26, exp = 155, gold = 230, speed = 1.15f, patrolRad = 1.4f, aggroRad = 3.8f, leashRad = 6.5f, hitRad = 0.85f, hitCd = 1.55f, respawnMin = 28f, respawnMax = 0f },
            new DungeonEnemySpawner25D.SpawnDef { objectName = "AncientMummy_03", displayName = "Xác Ướp Cổ Đại", attackVerb = "quấn băng nguyền", sheetKey = "AncientMummy", isBoss = false, gridPos = new Vector2(17.5f, 7.5f), scale = 0.80f, hp = 230, damage = 26, exp = 155, gold = 230, speed = 1.15f, patrolRad = 1.4f, aggroRad = 3.8f, leashRad = 6.5f, hitRad = 0.85f, hitCd = 1.55f, respawnMin = 28f, respawnMax = 0f },
            new DungeonEnemySpawner25D.SpawnDef { objectName = "AncientMummy_04", displayName = "Xác Ướp Cổ Đại", attackVerb = "quấn băng nguyền", sheetKey = "AncientMummy", isBoss = false, gridPos = new Vector2(12.0f, 12.2f), scale = 0.80f, hp = 230, damage = 26, exp = 155, gold = 230, speed = 1.15f, patrolRad = 1.4f, aggroRad = 3.8f, leashRad = 6.5f, hitRad = 0.85f, hitCd = 1.55f, respawnMin = 28f, respawnMax = 0f },
            new DungeonEnemySpawner25D.SpawnDef { objectName = "RisenPharaoh_Boss", displayName = "Pharaoh Hồi Sinh", attackVerb = "nguyền rủa hoàng kim", sheetKey = "RisenPharaohBoss", isBoss = true, gridPos = new Vector2(11.5f, 4.6f), scale = 1.02f, hp = 1280, damage = 44, exp = 950, gold = 1750, speed = 1.35f, patrolRad = 1.5f, aggroRad = 4.8f, leashRad = 8.5f, hitRad = 1.08f, hitCd = 1.60f, respawnMin = 180f, respawnMax = 300f },
        };
        DungeonEnemySpawner25D.EnsureEnemies(transform, "PyramidEnemies", GridToLocal, spriteMaterial, defs);
    }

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
        EnsureSpritesLoaded();

        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying) { existing.SetParent(null, false); existing.gameObject.SetActive(false); Destroy(existing.gameObject); }
            else DestroyImmediate(existing.gameObject);
        }

        if (floorSandstone == null)
        {
            Debug.LogWarning("[FantasiaPyramidInteriorMap25D] Missing floor sprites in Resources/FantasiaPyramidInterior/.");
            return;
        }

        GameObject root = new GameObject(GeneratedContainerName);
        root.transform.SetParent(transform, false);
        new GameObject(LayoutVersionTag).transform.SetParent(root.transform, false);
        Transform terrain = new GameObject("Terrain").transform; terrain.SetParent(root.transform, false);
        Transform carpets = new GameObject("Carpets").transform; carpets.SetParent(root.transform, false);
        Transform walls = new GameObject("Walls").transform; walls.SetParent(root.transform, false);
        Transform props = new GameObject("Props").transform; props.SetParent(root.transform, false);

        // 1. Warm Egyptian sandstone flagstones with lapis-gold frieze border & Golden Pharaoh Dais
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int sx = Mathf.Max(0, sum - (mapHeight - 1));
            int ex = Mathf.Min(mapWidth - 1, sum);
            for (int gx = sx; gx <= ex; gx++)
            {
                int gy = sum - gx;
                bool isBorder = gx == 0 || gy == 0 || gx == mapWidth - 1 || gy == mapHeight - 1;
                bool isDais = gx >= 8 && gx <= 14 && gy >= 1 && gy <= 4;
                Sprite s;
                if (isDais && floorGoldDais != null) s = floorGoldDais;
                else if (isBorder && floorBorder != null) s = floorBorder;
                else s = floorSandstone;

                CreateSprite($"T_{gx}_{gy}", terrain, s, GridToLocal(gx, gy), 1f, -20000 + sum * 2);
            }
        }

        // 2. Royal Lapis & Gold Runner Carpet
        if (carpetRoyal != null)
        {
            for (int gx = 1; gx <= 18; gx++)
            {
                for (int gy = 7; gy <= 8; gy++)
                {
                    CreateSprite($"Carpet_H_{gx}_{gy}", carpets, carpetRoyal, GridToLocal(gx, gy), 1f, -18500 + (gx + gy));
                }
            }
            for (int gy = 4; gy <= 13; gy++)
            {
                for (int gx = 11; gx <= 12; gx++)
                {
                    if (gy >= 7 && gy <= 8) continue;
                    CreateSprite($"Carpet_V_{gx}_{gy}", carpets, carpetRoyal, GridToLocal(gx, gy), 1f, -18500 + (gx + gy));
                }
            }
        }

        // 3. Carved Egyptian sandstone perimeter walls with Eye-of-Horus hieroglyphic reliefs & solar portal door
        for (int gy = 0; gy < mapHeight; gy += 2)
        {
            Sprite ws = (gy == 6) ? doorSE : ((gy == 2 || gy == 12) ? reliefSE : wallSE);
            PlaceWall($"Wall_L_{gy}", walls, ws, -0.5f, gy + 0.5f, -24);
        }
        for (int gx = 0; gx < mapWidth; gx += 2)
        {
            Sprite ws = (gx == 4 || gx == 10 || gx == 16) ? reliefSW : wallSW;
            PlaceWall($"Wall_R_{gx}", walls, ws, gx + 0.5f, -0.5f, -24);
        }

        // 4. Monumental Golden Pharaoh Sarcophagus crowning the North Royal Dais
        PlaceProp("Pharaoh_Sarcophagus", props, sarcophagusSprite, 11.5f, 2.2f, 1.15f);

        // 5. 6 Towering Egyptian Lotus-Capital Columns
        Vector2[] pillars =
        {
            new Vector2(6.5f, 4.8f),  new Vector2(16.5f, 4.8f),
            new Vector2(6.5f, 10.6f), new Vector2(16.5f, 10.6f),
            new Vector2(19.5f, 5.2f), new Vector2(19.5f, 10.2f),
        };
        for (int i = 0; i < pillars.Length; i++)
            PlaceProp($"LotusPillar_{i + 1}", props, pillarSprite, pillars[i].x, pillars[i].y, 1.02f);

        // 6. 4 Obsidian Anubis Guardian Statues flanking the Pharaoh Dais & East Treasury Shrine
        PlaceProp("Anubis_Dais_W", props, anubisSprite, 8.2f, 2.6f, 0.98f, flipX: true);
        PlaceProp("Anubis_Dais_E", props, anubisSprite, 14.8f, 2.6f, 0.98f, flipX: false);
        PlaceProp("Anubis_Nave_SW", props, anubisSprite, 8.2f, 13.0f, 0.95f, flipX: true);
        PlaceProp("Anubis_Nave_SE", props, anubisSprite, 14.8f, 13.0f, 0.95f, flipX: false);

        // 7. 8 Blazing Golden Temple Braziers
        Vector2[] braziers =
        {
            new Vector2(2.4f, 5.6f),  new Vector2(2.4f, 9.6f),
            new Vector2(9.0f, 4.4f),  new Vector2(14.0f, 4.4f),
            new Vector2(9.2f, 10.2f), new Vector2(13.8f, 10.2f),
            new Vector2(18.0f, 3.0f), new Vector2(18.0f, 12.6f),
        };
        for (int i = 0; i < braziers.Length; i++)
            PlaceProp($"SolarBrazier_{i + 1}", props, brazierSprite, braziers[i].x, braziers[i].y, 0.80f);

        // 8. 4 Pharaoh Golden Treasury Chests
        PlaceProp("PharaohChest_1", props, chestSprite, 3.2f, 2.2f, 0.92f);
        PlaceProp("PharaohChest_2", props, chestSprite, 3.2f, 13.0f, 0.92f);
        PlaceProp("PharaohChest_3", props, chestSprite, 19.6f, 2.4f, 0.92f);
        PlaceProp("PharaohChest_4", props, chestSprite, 19.8f, 7.6f, 0.94f);

        // 9. 4 Sacred Canopic Jar & Offering Plinths
        PlaceProp("CanopicUrns_1", props, urnsSprite, 5.8f, 1.8f, 0.88f);
        PlaceProp("CanopicUrns_2", props, urnsSprite, 17.2f, 1.8f, 0.88f);
        PlaceProp("CanopicUrns_3", props, urnsSprite, 5.8f, 13.4f, 0.88f);
        PlaceProp("CanopicUrns_4", props, urnsSprite, 19.4f, 13.0f, 0.88f);

        // 9.5. Wide descending stone staircase leading to Pyramid Basement B1
        Sprite stairsDown = Resources.Load<Sprite>("FantasiaPrison/prison_stairs_down");
        if (stairsDown != null)
            CreateSprite("Stairs_Down_B1", props, stairsDown, StairsDownLocal, 1.65f, -15000);

        // 10. INTERACTIVE PIXEL-ART PHARAOH TRAPS (12 traps: Spikes, Fire Jets & Skull Pressure Plates!)
        PyramidTrapSystem25D traps = GetComponent<PyramidTrapSystem25D>();
        if (traps == null) traps = gameObject.AddComponent<PyramidTrapSystem25D>();
        var defs = new List<PyramidTrapSystem25D.TrapDef>
        {
            new PyramidTrapSystem25D.TrapDef { type = PyramidTrapSystem25D.TrapType.Spike, localPos = GridToLocal(4.4f, 7.5f),  phaseOffset = 0.0f, damage = 14, trapName = "Bẫy gai Pharaoh" },
            new PyramidTrapSystem25D.TrapDef { type = PyramidTrapSystem25D.TrapType.Spike, localPos = GridToLocal(6.6f, 6.4f),  phaseOffset = 1.1f, damage = 14, trapName = "Bẫy gai Pharaoh" },
            new PyramidTrapSystem25D.TrapDef { type = PyramidTrapSystem25D.TrapType.Spike, localPos = GridToLocal(6.6f, 8.8f),  phaseOffset = 2.2f, damage = 14, trapName = "Bẫy gai Pharaoh" },
            new PyramidTrapSystem25D.TrapDef { type = PyramidTrapSystem25D.TrapType.FireJet, localPos = GridToLocal(9.6f, 7.5f), phaseOffset = 0.5f, damage = 18, trapName = "Bẫy lửa Ai Cập" },
            new PyramidTrapSystem25D.TrapDef { type = PyramidTrapSystem25D.TrapType.FireJet, localPos = GridToLocal(13.4f, 7.5f), phaseOffset = 2.1f, damage = 18, trapName = "Bẫy lửa Ai Cập" },
            new PyramidTrapSystem25D.TrapDef { type = PyramidTrapSystem25D.TrapType.FireJet, localPos = GridToLocal(11.5f, 5.2f), phaseOffset = 1.2f, damage = 18, trapName = "Bẫy lửa Ai Cập" },
            new PyramidTrapSystem25D.TrapDef { type = PyramidTrapSystem25D.TrapType.Spike, localPos = GridToLocal(17.8f, 6.2f), phaseOffset = 0.8f, damage = 15, trapName = "Bẫy gai Kho Báu" },
            new PyramidTrapSystem25D.TrapDef { type = PyramidTrapSystem25D.TrapType.Spike, localPos = GridToLocal(17.8f, 9.0f), phaseOffset = 2.0f, damage = 15, trapName = "Bẫy gai Kho Báu" },
            new PyramidTrapSystem25D.TrapDef { type = PyramidTrapSystem25D.TrapType.FireJet, localPos = GridToLocal(18.6f, 3.8f), phaseOffset = 0.0f, damage = 18, trapName = "Bẫy lửa Lăng Mộ" },
            new PyramidTrapSystem25D.TrapDef { type = PyramidTrapSystem25D.TrapType.PressurePlate, localPos = GridToLocal(8.2f, 7.5f), damage = 16, trapName = "Bẫy đá lời nguyền" },
            new PyramidTrapSystem25D.TrapDef { type = PyramidTrapSystem25D.TrapType.PressurePlate, localPos = GridToLocal(11.5f, 10.6f), damage = 16, trapName = "Bẫy đá lời nguyền" },
            new PyramidTrapSystem25D.TrapDef { type = PyramidTrapSystem25D.TrapType.PressurePlate, localPos = GridToLocal(15.8f, 7.5f), damage = 16, trapName = "Bẫy đá lời nguyền" },
        };
        traps.SetupTraps(root.transform, defs, spriteMaterial, sortScale);

        _boundsBuilt = false;
        EnsureBounds();
    }

    private void EnsureBounds()
    {
        if (_boundsBuilt) return;
        _blockedRects.Clear();

        // Pharaoh Sarcophagus shrine
        _blockedRects.Add(new Rect(10.1f, 1.0f, 2.8f, 2.4f));

        // 6 Lotus Pillars
        Vector2[] pillars =
        {
            new Vector2(6.5f, 4.8f),  new Vector2(16.5f, 4.8f),
            new Vector2(6.5f, 10.6f), new Vector2(16.5f, 10.6f),
            new Vector2(19.5f, 5.2f), new Vector2(19.5f, 10.2f),
        };
        for (int i = 0; i < pillars.Length; i++)
            _blockedRects.Add(new Rect(pillars[i].x - 0.65f, pillars[i].y - 0.65f, 1.3f, 1.3f));

        // 4 Anubis Statues
        Vector2[] anubis =
        {
            new Vector2(8.2f, 2.6f),  new Vector2(14.8f, 2.6f),
            new Vector2(8.2f, 13.0f), new Vector2(14.8f, 13.0f),
        };
        for (int i = 0; i < anubis.Length; i++)
            _blockedRects.Add(new Rect(anubis[i].x - 0.8f, anubis[i].y - 0.75f, 1.6f, 1.5f));

        // 4 Treasury Chests
        Vector2[] chests =
        {
            new Vector2(3.2f, 2.2f),  new Vector2(3.2f, 13.0f),
            new Vector2(19.6f, 2.4f), new Vector2(19.8f, 7.6f),
        };
        for (int i = 0; i < chests.Length; i++)
            _blockedRects.Add(new Rect(chests[i].x - 0.75f, chests[i].y - 0.75f, 1.5f, 1.5f));

        // 4 Canopic Urn Plinths
        Vector2[] urns =
        {
            new Vector2(5.8f, 1.8f),  new Vector2(17.2f, 1.8f),
            new Vector2(5.8f, 13.4f), new Vector2(19.4f, 13.0f),
        };
        for (int i = 0; i < urns.Length; i++)
            _blockedRects.Add(new Rect(urns[i].x - 0.7f, urns[i].y - 0.7f, 1.4f, 1.4f));

        _boundsBuilt = true;
    }

    public bool IsWalkableLocal(Vector2 localPos)
    {
        EnsureBounds();
        Vector2 g = LocalToGrid(localPos);
        if (g.x < -0.15f || g.x > mapWidth - 0.80f || g.y < 0.05f || g.y > mapHeight - 0.75f)
            return false;
        for (int i = 0; i < _blockedRects.Count; i++)
            if (_blockedRects[i].Contains(g)) return false;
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

    private GameObject CreateSprite(string n, Transform p, Sprite s, Vector2 pos, float sc, int order, bool flipX = false)
    {
        if (s == null) return null;
        GameObject go = new GameObject(n);
        go.transform.SetParent(p, false);
        go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        go.transform.localScale = Vector3.one * sc;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
        sr.sortingOrder = order;
        sr.flipX = flipX;
        return go;
    }

    private void PlaceWall(string n, Transform p, Sprite s, float gx, float gy, int bias = 0, bool flipX = false)
    {
        Vector2 pos = GridToLocal(gx, gy);
        CreateSprite(n, p, s, pos, 1f, -Mathf.RoundToInt(pos.y * sortScale) + bias, flipX);
    }

    private void PlaceProp(string n, Transform p, Sprite s, float gx, float gy, float sc, bool flipX = false)
    {
        Vector2 pos = GridToLocal(gx, gy);
        CreateSprite(n, p, s, pos, sc, -Mathf.RoundToInt(pos.y * sortScale), flipX);
    }
}
