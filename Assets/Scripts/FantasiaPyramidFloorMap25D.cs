using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Parameterized multi-floor underground labyrinth builder for the Egyptian Desert Pyramid
/// (B1 through B3). Each floor grows larger with unique sandstone/gold/obsidian-lapis lighting,
/// interactive traps (PyramidTrapSystem25D), escalating Scarab/Mummy/Pharaoh enemies, treasury
/// chests, Anubis guardians, and wide ascending/descending stone staircases.
/// </summary>
[DisallowMultipleComponent]
public class FantasiaPyramidFloorMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Basement Level (1..3)")]
    [SerializeField, Range(1, 3)] private int floorIndex = 1;
    [SerializeField] private int mapWidth = 24;
    [SerializeField] private int mapHeight = 18;
    [SerializeField] private float tileStepX = 1.26f;
    [SerializeField] private float tileStepY = 0.63f;
    [SerializeField] private float sortScale = 100f;
    [SerializeField] private Material spriteMaterial;

    private Sprite _floorSandstone, _floorBorder, _floorGoldDais, _carpetRoyal;
    private Sprite _wallSE, _wallSW, _reliefSE, _reliefSW;
    private Sprite _sarcophagusSprite, _pillarSprite, _anubisSprite, _brazierSprite, _chestSprite, _urnsSprite;
    private Sprite _stairsUpSprite, _stairsDownSprite;

    private readonly List<Rect> _blockedRects = new List<Rect>();
    private bool _boundsBuilt;

    private string GeneratedName => $"GeneratedPyramidFloor_B{floorIndex}";
    private const string LayoutVersionTag = "__PyramidDeep_v1";
    private const string ResourcePrefix = "FantasiaPyramidInterior/";

    public int FloorIndex => floorIndex;
    public int MapWidth => mapWidth;
    public int MapHeight => mapHeight;
    public bool HasStairsDown => floorIndex < 3;

    public Vector2 StairsUpLocal => GridToLocal(2.8f, mapHeight * 0.5f);
    public Vector2 StairsUpSpawnLocal => GridToLocal(5.0f, mapHeight * 0.5f);
    public Vector2 StairsDownLocal => GridToLocal(mapWidth - 3.6f, mapHeight - 3.4f);
    public Vector2 StairsDownSpawnLocal => GridToLocal(mapWidth - 5.8f, mapHeight - 3.4f);
    public Vector2 CenterLocal => GridToLocal(mapWidth * 0.5f, mapHeight * 0.5f);

    public void ConfigureFloor(int level)
    {
        floorIndex = Mathf.Clamp(level, 1, 3);
        switch (floorIndex)
        {
            case 1: mapWidth = 24; mapHeight = 18; break;
            case 2: mapWidth = 26; mapHeight = 20; break;
            default: mapWidth = 28; mapHeight = 20; break;
        }
        _boundsBuilt = false;
    }

    private Color FloorTint
    {
        get
        {
            switch (floorIndex)
            {
                case 1: return new Color(1.00f, 0.90f, 0.74f, 1f); // Amber Scarab Corridor
                case 2: return new Color(0.96f, 0.80f, 0.62f, 1f); // Deep Sunlit Trap Hall
                default: return new Color(0.84f, 0.78f, 0.96f, 1f); // Obsidian-Lapis Anubis Vault
            }
        }
    }

    private Color WallTint
    {
        get
        {
            Color f = FloorTint;
            return new Color(f.r * 0.94f, f.g * 0.94f, f.b * 0.94f, 1f);
        }
    }

    private void EnsureSpritesLoaded()
    {
        if (_floorSandstone == null) _floorSandstone = Resources.Load<Sprite>(ResourcePrefix + "pyr_floor_sandstone");
        if (_floorBorder == null) _floorBorder = Resources.Load<Sprite>(ResourcePrefix + "pyr_floor_border");
        if (_floorGoldDais == null) _floorGoldDais = Resources.Load<Sprite>(ResourcePrefix + "pyr_floor_gold_dais");
        if (_carpetRoyal == null) _carpetRoyal = Resources.Load<Sprite>(ResourcePrefix + "pyr_carpet_royal");
        if (_wallSE == null) _wallSE = Resources.Load<Sprite>(ResourcePrefix + "pyr_wall_se");
        if (_wallSW == null) _wallSW = Resources.Load<Sprite>(ResourcePrefix + "pyr_wall_sw");
        if (_reliefSE == null) _reliefSE = Resources.Load<Sprite>(ResourcePrefix + "pyr_relief_se");
        if (_reliefSW == null) _reliefSW = Resources.Load<Sprite>(ResourcePrefix + "pyr_relief_sw");
        if (_sarcophagusSprite == null) _sarcophagusSprite = Resources.Load<Sprite>(ResourcePrefix + "pyr_sarcophagus");
        if (_pillarSprite == null) _pillarSprite = Resources.Load<Sprite>(ResourcePrefix + "pyr_pillar");
        if (_anubisSprite == null) _anubisSprite = Resources.Load<Sprite>(ResourcePrefix + "pyr_anubis");
        if (_brazierSprite == null) _brazierSprite = Resources.Load<Sprite>(ResourcePrefix + "pyr_brazier");
        if (_chestSprite == null) _chestSprite = Resources.Load<Sprite>(ResourcePrefix + "pyr_chest");
        if (_urnsSprite == null) _urnsSprite = Resources.Load<Sprite>(ResourcePrefix + "pyr_urns");
        if (_stairsUpSprite == null) _stairsUpSprite = Resources.Load<Sprite>("FantasiaPrison/prison_stairs_up");
        if (_stairsDownSprite == null) _stairsDownSprite = Resources.Load<Sprite>("FantasiaPrison/prison_stairs_down");
    }

    private void Awake()
    {
        ConfigureFloor(floorIndex);
        EnsureSpritesLoaded();
        Transform gen = transform.Find(GeneratedName);
        if (gen == null || gen.Find(LayoutVersionTag) == null) BuildMap();
        else EnsureBounds();
        EnsureEnemies();
    }

    private void EnsureEnemies()
    {
        DungeonEnemySpawner25D.SpawnDef[] defs;
        if (floorIndex == 1)
        {
            defs = new[]
            {
                new DungeonEnemySpawner25D.SpawnDef { objectName = "Scarab_B1_01", displayName = "Bọ Hung Vàng", attackVerb = "kẹp càng vàng", sheetKey = "GoldenScarab", isBoss = false, gridPos = new Vector2(9.0f, 6.5f), scale = 0.68f, hp = 150, damage = 21, exp = 110, gold = 175, speed = 1.62f, patrolRad = 1.6f, aggroRad = 4.0f, leashRad = 6.8f, hitRad = 0.78f, hitCd = 1.28f, respawnMin = 24f, respawnMax = 0f },
                new DungeonEnemySpawner25D.SpawnDef { objectName = "Scarab_B1_02", displayName = "Bọ Hung Vàng", attackVerb = "kẹp càng vàng", sheetKey = "GoldenScarab", isBoss = false, gridPos = new Vector2(14.5f, 6.5f), scale = 0.68f, hp = 150, damage = 21, exp = 110, gold = 175, speed = 1.62f, patrolRad = 1.6f, aggroRad = 4.0f, leashRad = 6.8f, hitRad = 0.78f, hitCd = 1.28f, respawnMin = 24f, respawnMax = 0f },
                new DungeonEnemySpawner25D.SpawnDef { objectName = "Scarab_B1_03", displayName = "Bọ Hung Vàng", attackVerb = "kẹp càng vàng", sheetKey = "GoldenScarab", isBoss = false, gridPos = new Vector2(10.5f, 12.2f), scale = 0.68f, hp = 150, damage = 21, exp = 110, gold = 175, speed = 1.62f, patrolRad = 1.6f, aggroRad = 4.0f, leashRad = 6.8f, hitRad = 0.78f, hitCd = 1.28f, respawnMin = 24f, respawnMax = 0f },
                new DungeonEnemySpawner25D.SpawnDef { objectName = "Mummy_B1_01", displayName = "Xác Ướp Cổ Đại", attackVerb = "quấn băng nguyền", sheetKey = "AncientMummy", isBoss = false, gridPos = new Vector2(17.5f, 10.5f), scale = 0.82f, hp = 250, damage = 28, exp = 175, gold = 255, speed = 1.18f, patrolRad = 1.5f, aggroRad = 4.0f, leashRad = 6.8f, hitRad = 0.85f, hitCd = 1.50f, respawnMin = 26f, respawnMax = 0f },
            };
        }
        else if (floorIndex == 2)
        {
            defs = new[]
            {
                new DungeonEnemySpawner25D.SpawnDef { objectName = "Scarab_B2_01", displayName = "Bọ Hung Hoàng Kim", attackVerb = "kẹp càng độc", sheetKey = "GoldenScarab", isBoss = false, gridPos = new Vector2(9.5f, 7.2f), scale = 0.72f, hp = 175, damage = 24, exp = 135, gold = 215, speed = 1.68f, patrolRad = 1.7f, aggroRad = 4.2f, leashRad = 7.2f, hitRad = 0.80f, hitCd = 1.25f, respawnMin = 26f, respawnMax = 0f },
                new DungeonEnemySpawner25D.SpawnDef { objectName = "Mummy_B2_01", displayName = "Xác Ướp Thủ Lăng", attackVerb = "quấn băng nguyền", sheetKey = "AncientMummy", isBoss = false, gridPos = new Vector2(14.5f, 6.2f), scale = 0.84f, hp = 285, damage = 31, exp = 200, gold = 290, speed = 1.20f, patrolRad = 1.6f, aggroRad = 4.2f, leashRad = 7.2f, hitRad = 0.86f, hitCd = 1.48f, respawnMin = 28f, respawnMax = 0f },
                new DungeonEnemySpawner25D.SpawnDef { objectName = "Mummy_B2_02", displayName = "Xác Ướp Thủ Lăng", attackVerb = "quấn băng nguyền", sheetKey = "AncientMummy", isBoss = false, gridPos = new Vector2(14.5f, 13.5f), scale = 0.84f, hp = 285, damage = 31, exp = 200, gold = 290, speed = 1.20f, patrolRad = 1.6f, aggroRad = 4.2f, leashRad = 7.2f, hitRad = 0.86f, hitCd = 1.48f, respawnMin = 28f, respawnMax = 0f },
                new DungeonEnemySpawner25D.SpawnDef { objectName = "Mummy_B2_03", displayName = "Xác Ướp Thủ Lăng", attackVerb = "quấn băng nguyền", sheetKey = "AncientMummy", isBoss = false, gridPos = new Vector2(19.5f, 10.0f), scale = 0.84f, hp = 285, damage = 31, exp = 200, gold = 290, speed = 1.20f, patrolRad = 1.6f, aggroRad = 4.2f, leashRad = 7.2f, hitRad = 0.86f, hitCd = 1.48f, respawnMin = 28f, respawnMax = 0f },
            };
        }
        else
        {
            defs = new[]
            {
                new DungeonEnemySpawner25D.SpawnDef { objectName = "Mummy_B3_01", displayName = "Xác Ướp Cấm Vệ", attackVerb = "quấn băng hắc ám", sheetKey = "AncientMummy", isBoss = false, gridPos = new Vector2(12.0f, 7.0f), scale = 0.86f, hp = 320, damage = 34, exp = 230, gold = 340, speed = 1.24f, patrolRad = 1.7f, aggroRad = 4.5f, leashRad = 7.8f, hitRad = 0.88f, hitCd = 1.42f, respawnMin = 30f, respawnMax = 0f },
                new DungeonEnemySpawner25D.SpawnDef { objectName = "Mummy_B3_02", displayName = "Xác Ướp Cấm Vệ", attackVerb = "quấn băng hắc ám", sheetKey = "AncientMummy", isBoss = false, gridPos = new Vector2(12.0f, 13.0f), scale = 0.86f, hp = 320, damage = 34, exp = 230, gold = 340, speed = 1.24f, patrolRad = 1.7f, aggroRad = 4.5f, leashRad = 7.8f, hitRad = 0.88f, hitCd = 1.42f, respawnMin = 30f, respawnMax = 0f },
                new DungeonEnemySpawner25D.SpawnDef { objectName = "Pharaoh_VaultBoss", displayName = "Đại Pharaoh Bất Tử", attackVerb = "phán xét nhật thực", sheetKey = "RisenPharaohBoss", isBoss = true, gridPos = new Vector2(19.5f, 10.0f), scale = 1.12f, hp = 1950, damage = 58, exp = 1600, gold = 2900, speed = 1.42f, patrolRad = 2.0f, aggroRad = 5.4f, leashRad = 9.5f, hitRad = 1.15f, hitCd = 1.50f, respawnMin = 180f, respawnMax = 300f },
            };
        }
        DungeonEnemySpawner25D.EnsureEnemies(transform, $"PyramidFloorB{floorIndex}Enemies", GridToLocal, spriteMaterial, defs);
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
        ConfigureFloor(floorIndex);
        EnsureSpritesLoaded();

        Transform old = transform.Find(GeneratedName);
        if (old != null)
        {
            if (Application.isPlaying) { old.SetParent(null, false); old.gameObject.SetActive(false); Destroy(old.gameObject); }
            else DestroyImmediate(old.gameObject);
        }
        if (_floorSandstone == null) return;

        if (spriteMaterial == null)
        {
            FantasiaPyramidInteriorMap25D basePyr = FindAnyObjectByType<FantasiaPyramidInteriorMap25D>(FindObjectsInactive.Include);
            if (basePyr != null)
            {
                SpriteRenderer sr = basePyr.GetComponentInChildren<SpriteRenderer>(true);
                if (sr != null) spriteMaterial = sr.sharedMaterial;
            }
        }

        GameObject root = new GameObject(GeneratedName);
        root.transform.SetParent(transform, false);
        new GameObject(LayoutVersionTag).transform.SetParent(root.transform, false);
        Transform terrain = new GameObject("Terrain").transform; terrain.SetParent(root.transform, false);
        Transform carpets = new GameObject("Carpets").transform; carpets.SetParent(root.transform, false);
        Transform walls = new GameObject("Walls").transform; walls.SetParent(root.transform, false);
        Transform props = new GameObject("Props").transform; props.SetParent(root.transform, false);

        Color fTint = FloorTint;
        Color wTint = WallTint;
        int midY = mapHeight / 2;
        int midX = mapWidth / 2;

        // 1. Sandstone floor tiles with border & golden dais
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int sx = Mathf.Max(0, sum - (mapHeight - 1));
            int ex = Mathf.Min(mapWidth - 1, sum);
            for (int gx = sx; gx <= ex; gx++)
            {
                int gy = sum - gx;
                bool isBorder = gx == 0 || gy == 0 || gx == mapWidth - 1 || gy == mapHeight - 1;
                bool isDais = (gx >= midX - 3 && gx <= midX + 3 && gy >= 1 && gy <= 4) ||
                              (floorIndex == 3 && gx >= mapWidth - 9 && gx <= mapWidth - 3 && gy >= midY - 3 && gy <= midY + 3);
                Sprite s = (isDais && _floorGoldDais != null) ? _floorGoldDais : ((isBorder && _floorBorder != null) ? _floorBorder : _floorSandstone);
                CreateSprite($"T_{gx}_{gy}", terrain, s, GridToLocal(gx, gy), 1f, -20000 + sum * 2, false, fTint);
            }
        }

        // 2. Royal carpet runner
        if (_carpetRoyal != null)
        {
            for (int gx = 3; gx <= mapWidth - 5; gx++)
                for (int gy = midY - 1; gy <= midY; gy++)
                    CreateSprite($"Carpet_H_{gx}_{gy}", carpets, _carpetRoyal, GridToLocal(gx, gy), 1f, -18500 + (gx + gy), false, fTint);
        }

        // 3. Perimeter walls with hieroglyphic reliefs
        for (int gy = 0; gy < mapHeight; gy += 2)
        {
            Sprite ws = (gy % 6 == 2 && _reliefSE != null) ? _reliefSE : _wallSE;
            CreateWall($"Wall_L_{gy}", walls, ws, -0.5f, gy + 0.5f, -24, wTint);
        }
        for (int gx = 0; gx < mapWidth; gx += 2)
        {
            Sprite ws = (gx % 6 == 4 && _reliefSW != null) ? _reliefSW : _wallSW;
            CreateWall($"Wall_R_{gx}", walls, ws, gx + 0.5f, -0.5f, -24, wTint);
        }

        // 4. Floor landmarks (sarcophagus / pillars / anubis statues / chests / braziers / urns)
        _blockedRects.Clear();
        if (floorIndex == 3)
        {
            CreateProp("Vault_Sarcophagus", props, _sarcophagusSprite, GridToLocal(mapWidth - 5.2f, midY), 1.22f, false, Color.white);
            _blockedRects.Add(new Rect(mapWidth - 6.7f, midY - 1.3f, 3.0f, 2.6f));
        }
        else
        {
            CreateProp("North_Sarcophagus", props, _sarcophagusSprite, GridToLocal(midX, 2.4f), 1.08f, false, Color.white);
            _blockedRects.Add(new Rect(midX - 1.5f, 1.1f, 3.0f, 2.4f));
        }

        Vector2[] pillars =
        {
            new Vector2(7.5f, 5.2f), new Vector2(mapWidth - 7.5f, 5.2f),
            new Vector2(7.5f, mapHeight - 5.2f), new Vector2(mapWidth - 7.5f, mapHeight - 5.2f),
        };
        for (int i = 0; i < pillars.Length; i++)
        {
            CreateProp($"Pillar_{i + 1}", props, _pillarSprite, GridToLocal(pillars[i].x, pillars[i].y), 1.04f, false, wTint);
            _blockedRects.Add(new Rect(pillars[i].x - 0.65f, pillars[i].y - 0.65f, 1.3f, 1.3f));
        }

        Vector2[] anubis = { new Vector2(midX - 3.8f, 2.8f), new Vector2(midX + 3.8f, 2.8f) };
        for (int i = 0; i < anubis.Length; i++)
        {
            CreateProp($"Anubis_{i + 1}", props, _anubisSprite, GridToLocal(anubis[i].x, anubis[i].y), 0.98f, i == 0, Color.white);
            _blockedRects.Add(new Rect(anubis[i].x - 0.8f, anubis[i].y - 0.75f, 1.6f, 1.5f));
        }

        Vector2[] chests =
        {
            new Vector2(3.5f, 2.5f), new Vector2(3.5f, mapHeight - 2.8f),
            new Vector2(mapWidth - 3.5f, 2.5f),
        };
        for (int i = 0; i < chests.Length; i++)
        {
            CreateProp($"Chest_{i + 1}", props, _chestSprite, GridToLocal(chests[i].x, chests[i].y), 0.94f, false, Color.white);
            _blockedRects.Add(new Rect(chests[i].x - 0.75f, chests[i].y - 0.75f, 1.5f, 1.5f));
        }

        Vector2[] urns = { new Vector2(6.5f, 2.0f), new Vector2(mapWidth - 6.5f, 2.0f) };
        for (int i = 0; i < urns.Length; i++)
        {
            CreateProp($"Urns_{i + 1}", props, _urnsSprite, GridToLocal(urns[i].x, urns[i].y), 0.90f, false, Color.white);
            _blockedRects.Add(new Rect(urns[i].x - 0.7f, urns[i].y - 0.7f, 1.4f, 1.4f));
        }

        Vector2[] braziers =
        {
            new Vector2(5.8f, midY - 2.6f), new Vector2(5.8f, midY + 2.6f),
            new Vector2(midX - 2.5f, midY - 3.2f), new Vector2(midX + 2.5f, midY - 3.2f),
            new Vector2(midX - 2.5f, midY + 3.2f), new Vector2(midX + 2.5f, midY + 3.2f),
            new Vector2(mapWidth - 6.2f, 4.0f), new Vector2(mapWidth - 6.2f, mapHeight - 6.2f),
        };
        for (int i = 0; i < braziers.Length; i++)
            CreateProp($"Brazier_{i + 1}", props, _brazierSprite, GridToLocal(braziers[i].x, braziers[i].y), 0.82f, false, Color.white);

        // 5. Ascending & Descending stone staircases (wide & clear!)
        if (_stairsUpSprite != null)
            CreateProp($"Stairs_Up_B{floorIndex - 1}", props, _stairsUpSprite, StairsUpLocal, 1.60f, false, wTint);
        if (HasStairsDown && _stairsDownSprite != null)
            CreateSprite($"Stairs_Down_B{floorIndex + 1}", props, _stairsDownSprite, StairsDownLocal, 1.65f, -15000, false, wTint);

        // 6. Escalating interactive traps per floor
        PyramidTrapSystem25D traps = GetComponent<PyramidTrapSystem25D>();
        if (traps == null) traps = gameObject.AddComponent<PyramidTrapSystem25D>();
        int dmgBase = 16 + floorIndex * 4;
        var defs = new List<PyramidTrapSystem25D.TrapDef>
        {
            new PyramidTrapSystem25D.TrapDef { type = PyramidTrapSystem25D.TrapType.Spike, localPos = GridToLocal(7.0f, midY), phaseOffset = 0.0f, damage = dmgBase, trapName = "Bẫy gai lăng mộ" },
            new PyramidTrapSystem25D.TrapDef { type = PyramidTrapSystem25D.TrapType.FireJet, localPos = GridToLocal(10.5f, midY - 1.5f), phaseOffset = 0.6f, damage = dmgBase + 4, trapName = "Bẫy lửa Ai Cập" },
            new PyramidTrapSystem25D.TrapDef { type = PyramidTrapSystem25D.TrapType.FireJet, localPos = GridToLocal(10.5f, midY + 1.5f), phaseOffset = 2.0f, damage = dmgBase + 4, trapName = "Bẫy lửa Ai Cập" },
            new PyramidTrapSystem25D.TrapDef { type = PyramidTrapSystem25D.TrapType.PressurePlate, localPos = GridToLocal(midX, midY), damage = dmgBase + 3, trapName = "Bẫy đá lời nguyền" },
            new PyramidTrapSystem25D.TrapDef { type = PyramidTrapSystem25D.TrapType.Spike, localPos = GridToLocal(midX + 3.5f, midY - 2.0f), phaseOffset = 1.2f, damage = dmgBase, trapName = "Bẫy gai lăng mộ" },
            new PyramidTrapSystem25D.TrapDef { type = PyramidTrapSystem25D.TrapType.Spike, localPos = GridToLocal(midX + 3.5f, midY + 2.0f), phaseOffset = 2.4f, damage = dmgBase, trapName = "Bẫy gai lăng mộ" },
        };
        if (floorIndex >= 2)
        {
            defs.Add(new PyramidTrapSystem25D.TrapDef { type = PyramidTrapSystem25D.TrapType.FireJet, localPos = GridToLocal(midX + 6.0f, midY), phaseOffset = 1.0f, damage = dmgBase + 5, trapName = "Bẫy lửa cổ đại" });
            defs.Add(new PyramidTrapSystem25D.TrapDef { type = PyramidTrapSystem25D.TrapType.PressurePlate, localPos = GridToLocal(midX - 4.0f, midY + 3.5f), damage = dmgBase + 4, trapName = "Bẫy đá sọ người" });
        }
        traps.SetupTraps(root.transform, defs, spriteMaterial, sortScale);

        _boundsBuilt = true;
    }

    private void EnsureBounds()
    {
        if (_boundsBuilt) return;
        BuildMap();
    }

    public bool IsWalkableLocal(Vector2 localPos)
    {
        EnsureBounds();
        Vector2 g = LocalToGrid(localPos);
        if (g.x < 0.25f || g.x > mapWidth - 0.85f || g.y < 0.25f || g.y > mapHeight - 0.80f)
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

    private void CreateWall(string n, Transform p, Sprite s, float gx, float gy, int bias, Color tint)
    {
        Vector2 pos = GridToLocal(gx, gy);
        CreateSprite(n, p, s, pos, 1f, -Mathf.RoundToInt(pos.y * sortScale) + bias, false, tint);
    }

    private void CreateProp(string n, Transform p, Sprite s, Vector2 pos, float sc, bool fx, Color tint)
    {
        CreateSprite(n, p, s, pos, sc, -Mathf.RoundToInt(pos.y * sortScale), fx, tint);
    }

    private void CreateSprite(string n, Transform p, Sprite s, Vector2 pos, float sc, int order, bool fx, Color tint)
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
        sr.color = tint;
    }
}
