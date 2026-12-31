using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Parameterized procedural 2:1 dimetric isometric underground dungeon builder for
/// all 5 Royal Prison Basement floors (B1 through B5).
/// Reuses cohesive upgraded sprites in Assets/Resources/FantasiaPrison/ with unique floor
/// dimensions, color-graded lighting mood, cell configurations, props, and ascending/descending stairs.
/// </summary>
[DisallowMultipleComponent]
public class FantasiaPrisonBasementMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Basement Level (1..5)")]
    [SerializeField, Range(1, 5)] private int floorIndex = 1;
    [SerializeField] private int mapWidth = 30;
    [SerializeField] private int mapHeight = 20;
    [SerializeField] private float tileStepX = 1.26f;
    [SerializeField] private float tileStepY = 0.63f;
    [SerializeField] private float sortScale = 100f;
    [SerializeField] private Material spriteMaterial;

    private Sprite _floorStone, _floorCell, _floorBorder;
    private Sprite _wallSE, _wallSW, _wallGrateSE, _wallGrateSW;
    private Sprite _barsSE, _barsSW, _cotSprite, _deskSprite, _torchSprite, _cratesSprite;
    private Sprite _stairsUpSprite, _stairsDownSprite;

    private readonly List<Rect> _blockedRects = new List<Rect>();
    private bool _boundsBuilt;

    private string GeneratedName => $"GeneratedPrisonBasement_B{floorIndex}";
    private const string LayoutVersionTag = "__SpaciousPrison_v4";
    private const string ResourcePrefix = "FantasiaPrison/";

    public int FloorIndex => floorIndex;
    public bool HasStairsDown => floorIndex < 5;

    public Vector2 StairsUpLocal => floorIndex <= 2 ? GridToLocal(2.8f, 9.5f) : (floorIndex <= 4 ? GridToLocal(2.8f, 10.5f) : GridToLocal(2.8f, 11.5f));
    public Vector2 StairsUpSpawnLocal => floorIndex <= 2 ? GridToLocal(5.0f, 9.5f) : (floorIndex <= 4 ? GridToLocal(5.0f, 10.5f) : GridToLocal(5.2f, 11.5f));
    public Vector2 StairsDownLocal => floorIndex <= 2 ? GridToLocal(15.0f, 16.6f) : (floorIndex == 4 ? GridToLocal(28.2f, 18.2f) : GridToLocal(28.0f, 18.2f));
    public Vector2 StairsDownSpawnLocal => floorIndex <= 2 ? GridToLocal(15.0f, 14.3f) : (floorIndex == 4 ? GridToLocal(28.2f, 15.6f) : GridToLocal(25.4f, 18.2f));
    public Vector2 CenterLocal => GridToLocal(mapWidth * 0.5f, mapHeight * 0.5f);

    public void ConfigureFloor(int level)
    {
        floorIndex = Mathf.Clamp(level, 1, 5);
        switch (floorIndex)
        {
            case 1:
            case 2:
                mapWidth = 30; mapHeight = 20; break;
            case 3:
            case 4:
                mapWidth = 32; mapHeight = 22; break;
            default:
                mapWidth = 36; mapHeight = 24; break;
        }
        _boundsBuilt = false;
    }

    private Color FloorTint
    {
        get
        {
            switch (floorIndex)
            {
                case 1: return new Color(0.90f, 0.94f, 1.04f, 1f); // Cold damp moonlight
                case 2: return new Color(0.98f, 0.88f, 0.78f, 1f); // Interrogation amber
                case 3: return new Color(0.80f, 0.92f, 0.86f, 1f); // Mossy forbidden corridor
                case 4: return new Color(0.96f, 0.78f, 0.76f, 1f); // Grim iron-rust dungeon
                default: return new Color(0.82f, 0.74f, 0.98f, 1f); // Midnight-violet supreme vault
            }
        }
    }

    private Color WallTint
    {
        get
        {
            Color f = FloorTint;
            return new Color(f.r * 0.96f, f.g * 0.96f, f.b * 0.96f, 1f);
        }
    }

    private void EnsureSpritesLoaded()
    {
        if (_floorStone == null) _floorStone = Resources.Load<Sprite>(ResourcePrefix + "prison_floor_stone");
        if (_floorCell == null) _floorCell = Resources.Load<Sprite>(ResourcePrefix + "prison_floor_cell");
        if (_floorBorder == null) _floorBorder = Resources.Load<Sprite>(ResourcePrefix + "prison_floor_border");
        if (_wallSE == null) _wallSE = Resources.Load<Sprite>(ResourcePrefix + "prison_wall_se");
        if (_wallSW == null) _wallSW = Resources.Load<Sprite>(ResourcePrefix + "prison_wall_sw");
        if (_wallGrateSE == null) _wallGrateSE = Resources.Load<Sprite>(ResourcePrefix + "prison_wall_grate_se");
        if (_wallGrateSW == null) _wallGrateSW = Resources.Load<Sprite>(ResourcePrefix + "prison_wall_grate_sw");
        if (_barsSE == null) _barsSE = Resources.Load<Sprite>(ResourcePrefix + "prison_bars_se");
        if (_barsSW == null) _barsSW = Resources.Load<Sprite>(ResourcePrefix + "prison_bars_sw");
        if (_cotSprite == null) _cotSprite = Resources.Load<Sprite>(ResourcePrefix + "prison_cot");
        if (_deskSprite == null) _deskSprite = Resources.Load<Sprite>(ResourcePrefix + "prison_desk");
        if (_torchSprite == null) _torchSprite = Resources.Load<Sprite>(ResourcePrefix + "prison_torch");
        if (_cratesSprite == null) _cratesSprite = Resources.Load<Sprite>(ResourcePrefix + "prison_crates");
        if (_stairsUpSprite == null) _stairsUpSprite = Resources.Load<Sprite>(ResourcePrefix + "prison_stairs_up");
        if (_stairsDownSprite == null) _stairsDownSprite = Resources.Load<Sprite>(ResourcePrefix + "prison_stairs_down");
    }

    private void Awake()
    {
        ConfigureFloor(floorIndex);
        EnsureSpritesLoaded();
        Transform gen = transform.Find(GeneratedName);
        if (gen == null || gen.Find(LayoutVersionTag) == null) BuildMap();
        else EnsureBounds();
        EnsureBasementEnemies();
    }

    private void EnsureBasementEnemies()
    {
        DungeonEnemySpawner25D.SpawnDef[] defs;
        switch (floorIndex)
        {
            case 1:
                defs = new[]
                {
                    new DungeonEnemySpawner25D.SpawnDef { objectName = "DungeonRat_B1_01", displayName = "Chuột Ngục Khổng Lồ", attackVerb = "cắn độc", sheetKey = "DungeonRat", isBoss = false, gridPos = new Vector2(11.5f, 7.5f), scale = 0.64f, hp = 70, damage = 11, exp = 45, gold = 65, speed = 1.55f, patrolRad = 1.6f, aggroRad = 3.8f, leashRad = 6.5f, hitRad = 0.72f, hitCd = 1.30f, respawnMin = 20f, respawnMax = 0f },
                    new DungeonEnemySpawner25D.SpawnDef { objectName = "DungeonRat_B1_02", displayName = "Chuột Ngục Khổng Lồ", attackVerb = "cắn độc", sheetKey = "DungeonRat", isBoss = false, gridPos = new Vector2(18.0f, 7.5f), scale = 0.64f, hp = 70, damage = 11, exp = 45, gold = 65, speed = 1.55f, patrolRad = 1.6f, aggroRad = 3.8f, leashRad = 6.5f, hitRad = 0.72f, hitCd = 1.30f, respawnMin = 20f, respawnMax = 0f },
                    new DungeonEnemySpawner25D.SpawnDef { objectName = "DungeonRat_B1_03", displayName = "Chuột Ngục Khổng Lồ", attackVerb = "cắn độc", sheetKey = "DungeonRat", isBoss = false, gridPos = new Vector2(11.5f, 13.0f), scale = 0.64f, hp = 70, damage = 11, exp = 45, gold = 65, speed = 1.55f, patrolRad = 1.6f, aggroRad = 3.8f, leashRad = 6.5f, hitRad = 0.72f, hitCd = 1.30f, respawnMin = 20f, respawnMax = 0f },
                    new DungeonEnemySpawner25D.SpawnDef { objectName = "DungeonRat_B1_04", displayName = "Chuột Ngục Khổng Lồ", attackVerb = "cắn độc", sheetKey = "DungeonRat", isBoss = false, gridPos = new Vector2(19.5f, 13.0f), scale = 0.64f, hp = 70, damage = 11, exp = 45, gold = 65, speed = 1.55f, patrolRad = 1.6f, aggroRad = 3.8f, leashRad = 6.5f, hitRad = 0.72f, hitCd = 1.30f, respawnMin = 20f, respawnMax = 0f },
                };
                break;
            case 2:
                defs = new[]
                {
                    new DungeonEnemySpawner25D.SpawnDef { objectName = "PhantomJailer_B2_01", displayName = "Cai Ngục Ma", attackVerb = "vung đèn lồng ma", sheetKey = "PhantomJailer", isBoss = false, gridPos = new Vector2(13.5f, 7.5f), scale = 0.82f, hp = 125, damage = 16, exp = 85, gold = 125, speed = 1.35f, patrolRad = 1.6f, aggroRad = 4.0f, leashRad = 6.8f, hitRad = 0.82f, hitCd = 1.45f, respawnMin = 24f, respawnMax = 0f },
                    new DungeonEnemySpawner25D.SpawnDef { objectName = "PhantomJailer_B2_02", displayName = "Cai Ngục Ma", attackVerb = "vung đèn lồng ma", sheetKey = "PhantomJailer", isBoss = false, gridPos = new Vector2(22.5f, 9.5f), scale = 0.82f, hp = 125, damage = 16, exp = 85, gold = 125, speed = 1.35f, patrolRad = 1.6f, aggroRad = 4.0f, leashRad = 6.8f, hitRad = 0.82f, hitCd = 1.45f, respawnMin = 24f, respawnMax = 0f },
                    new DungeonEnemySpawner25D.SpawnDef { objectName = "PhantomJailer_B2_03", displayName = "Cai Ngục Ma", attackVerb = "vung đèn lồng ma", sheetKey = "PhantomJailer", isBoss = false, gridPos = new Vector2(15.0f, 12.5f), scale = 0.82f, hp = 125, damage = 16, exp = 85, gold = 125, speed = 1.35f, patrolRad = 1.6f, aggroRad = 4.0f, leashRad = 6.8f, hitRad = 0.82f, hitCd = 1.45f, respawnMin = 24f, respawnMax = 0f },
                };
                break;
            case 3:
                defs = new[]
                {
                    new DungeonEnemySpawner25D.SpawnDef { objectName = "ChainedWraith_B3_01", displayName = "Hồn Ma Xiềng Xích", attackVerb = "quất xích oan hồn", sheetKey = "ChainedWraith", isBoss = false, gridPos = new Vector2(11.0f, 9.0f), scale = 0.82f, hp = 175, damage = 22, exp = 120, gold = 175, speed = 1.42f, patrolRad = 1.7f, aggroRad = 4.2f, leashRad = 7.2f, hitRad = 0.85f, hitCd = 1.45f, respawnMin = 26f, respawnMax = 0f },
                    new DungeonEnemySpawner25D.SpawnDef { objectName = "ChainedWraith_B3_02", displayName = "Hồn Ma Xiềng Xích", attackVerb = "quất xích oan hồn", sheetKey = "ChainedWraith", isBoss = false, gridPos = new Vector2(18.0f, 9.0f), scale = 0.82f, hp = 175, damage = 22, exp = 120, gold = 175, speed = 1.42f, patrolRad = 1.7f, aggroRad = 4.2f, leashRad = 7.2f, hitRad = 0.85f, hitCd = 1.45f, respawnMin = 26f, respawnMax = 0f },
                    new DungeonEnemySpawner25D.SpawnDef { objectName = "ChainedWraith_B3_03", displayName = "Hồn Ma Xiềng Xích", attackVerb = "quất xích oan hồn", sheetKey = "ChainedWraith", isBoss = false, gridPos = new Vector2(14.5f, 12.5f), scale = 0.82f, hp = 175, damage = 22, exp = 120, gold = 175, speed = 1.42f, patrolRad = 1.7f, aggroRad = 4.2f, leashRad = 7.2f, hitRad = 0.85f, hitCd = 1.45f, respawnMin = 26f, respawnMax = 0f },
                    new DungeonEnemySpawner25D.SpawnDef { objectName = "ChainedWraith_B3_04", displayName = "Hồn Ma Xiềng Xích", attackVerb = "quất xích oan hồn", sheetKey = "ChainedWraith", isBoss = false, gridPos = new Vector2(23.0f, 12.5f), scale = 0.82f, hp = 175, damage = 22, exp = 120, gold = 175, speed = 1.42f, patrolRad = 1.7f, aggroRad = 4.2f, leashRad = 7.2f, hitRad = 0.85f, hitCd = 1.45f, respawnMin = 26f, respawnMax = 0f },
                };
                break;
            case 4:
                defs = new[]
                {
                    new DungeonEnemySpawner25D.SpawnDef { objectName = "VenomScorpion_B4_01", displayName = "Bọ Cạp Ngục Tối", attackVerb = "chích nọc độc", sheetKey = "VenomScorpion", isBoss = false, gridPos = new Vector2(11.5f, 8.0f), scale = 0.72f, hp = 230, damage = 27, exp = 160, gold = 230, speed = 1.55f, patrolRad = 1.7f, aggroRad = 4.2f, leashRad = 7.2f, hitRad = 0.82f, hitCd = 1.35f, respawnMin = 28f, respawnMax = 0f },
                    new DungeonEnemySpawner25D.SpawnDef { objectName = "VenomScorpion_B4_02", displayName = "Bọ Cạp Ngục Tối", attackVerb = "chích nọc độc", sheetKey = "VenomScorpion", isBoss = false, gridPos = new Vector2(19.0f, 8.0f), scale = 0.72f, hp = 230, damage = 27, exp = 160, gold = 230, speed = 1.55f, patrolRad = 1.7f, aggroRad = 4.2f, leashRad = 7.2f, hitRad = 0.82f, hitCd = 1.35f, respawnMin = 28f, respawnMax = 0f },
                    new DungeonEnemySpawner25D.SpawnDef { objectName = "VenomScorpion_B4_03", displayName = "Bọ Cạp Ngục Tối", attackVerb = "chích nọc độc", sheetKey = "VenomScorpion", isBoss = false, gridPos = new Vector2(11.5f, 13.5f), scale = 0.72f, hp = 230, damage = 27, exp = 160, gold = 230, speed = 1.55f, patrolRad = 1.7f, aggroRad = 4.2f, leashRad = 7.2f, hitRad = 0.82f, hitCd = 1.35f, respawnMin = 28f, respawnMax = 0f },
                    new DungeonEnemySpawner25D.SpawnDef { objectName = "VenomScorpion_B4_04", displayName = "Bọ Cạp Ngục Tối", attackVerb = "chích nọc độc", sheetKey = "VenomScorpion", isBoss = false, gridPos = new Vector2(20.5f, 13.5f), scale = 0.72f, hp = 230, damage = 27, exp = 160, gold = 230, speed = 1.55f, patrolRad = 1.7f, aggroRad = 4.2f, leashRad = 7.2f, hitRad = 0.82f, hitCd = 1.35f, respawnMin = 28f, respawnMax = 0f },
                };
                break;
            default:
                defs = new[]
                {
                    new DungeonEnemySpawner25D.SpawnDef { objectName = "ChainedWraith_B5_01", displayName = "Hồn Ma Xiềng Xích", attackVerb = "quất xích oan hồn", sheetKey = "ChainedWraith", isBoss = false, gridPos = new Vector2(13.5f, 8.5f), scale = 0.84f, hp = 250, damage = 28, exp = 175, gold = 250, speed = 1.45f, patrolRad = 1.8f, aggroRad = 4.5f, leashRad = 7.8f, hitRad = 0.85f, hitCd = 1.40f, respawnMin = 30f, respawnMax = 0f },
                    new DungeonEnemySpawner25D.SpawnDef { objectName = "ChainedWraith_B5_02", displayName = "Hồn Ma Xiềng Xích", attackVerb = "quất xích oan hồn", sheetKey = "ChainedWraith", isBoss = false, gridPos = new Vector2(13.5f, 14.5f), scale = 0.84f, hp = 250, damage = 28, exp = 175, gold = 250, speed = 1.45f, patrolRad = 1.8f, aggroRad = 4.5f, leashRad = 7.8f, hitRad = 0.85f, hitCd = 1.40f, respawnMin = 30f, respawnMax = 0f },
                    new DungeonEnemySpawner25D.SpawnDef { objectName = "ShadowWarden_Boss", displayName = "Ngục Trưởng Bóng Tối", attackVerb = "trảm kích hắc ám", sheetKey = "ShadowWardenBoss", isBoss = true, gridPos = new Vector2(21.5f, 11.5f), scale = 1.08f, hp = 1650, damage = 54, exp = 1350, gold = 2400, speed = 1.42f, patrolRad = 2.0f, aggroRad = 5.5f, leashRad = 9.5f, hitRad = 1.12f, hitCd = 1.55f, respawnMin = 180f, respawnMax = 300f },
                };
                break;
        }
        DungeonEnemySpawner25D.EnsureEnemies(transform, $"PrisonBasementB{floorIndex}Enemies", GridToLocal, spriteMaterial, defs);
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
            if (Application.isPlaying)
            {
                old.SetParent(null, false);
                old.gameObject.SetActive(false);
                Destroy(old.gameObject);
            }
            else DestroyImmediate(old.gameObject);
        }
        if (_floorStone == null) return;

        if (spriteMaterial == null)
        {
            FantasiaPrisonMap25D basePrison = FindAnyObjectByType<FantasiaPrisonMap25D>(FindObjectsInactive.Include);
            if (basePrison != null)
            {
                SpriteRenderer sr = basePrison.GetComponentInChildren<SpriteRenderer>(true);
                if (sr != null) spriteMaterial = sr.sharedMaterial;
            }
        }

        GameObject root = new GameObject(GeneratedName);
        root.transform.SetParent(transform, false);
        new GameObject(LayoutVersionTag).transform.SetParent(root.transform, false);
        Transform terrain = new GameObject("Terrain").transform; terrain.SetParent(root.transform, false);
        Transform walls = new GameObject("Walls").transform; walls.SetParent(root.transform, false);
        Transform props = new GameObject("Props").transform; props.SetParent(root.transform, false);

        Color fTint = FloorTint;
        Color wTint = WallTint;

        // 1. Floor tiles with unique cell layout per floor
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int sx = Mathf.Max(0, sum - (mapHeight - 1));
            int ex = Mathf.Min(mapWidth - 1, sum);
            for (int gx = sx; gx <= ex; gx++)
            {
                int gy = sum - gx;
                bool isBorder = gx == 0 || gy == 0 || gx == mapWidth - 1 || gy == mapHeight - 1;
                bool isCell = IsCellTile(gx, gy);
                Sprite s = (isCell && _floorCell != null) ? _floorCell : ((isBorder && _floorBorder != null) ? _floorBorder : _floorStone);
                CreateSprite($"T_{gx}_{gy}", terrain, s, GridToLocal(gx, gy), 1f, -20000 + sum * 2, false, fTint);
            }
        }

        // 2. Ashlar stone perimeter walls (match FantasiaCastleInteriorMap25D / FantasiaPrisonMap25D flipX=false convention)
        for (int gy = 0; gy < mapHeight; gy += 2)
        {
            bool grate = (gy == 2 || gy == 10 || gy == mapHeight - 4);
            Sprite ws = grate && _wallGrateSE != null ? _wallGrateSE : _wallSE;
            CreateWall($"Wall_L_{gy}", walls, ws, -0.5f, gy + 0.5f, -24, wTint);
        }
        for (int gx = 0; gx < mapWidth; gx += 2)
        {
            bool grate = (gx % 6 == 4) && _wallGrateSW != null;
            Sprite ws = grate ? _wallGrateSW : _wallSW;
            CreateWall($"Wall_R_{gx}", walls, ws, gx + 0.5f, -0.5f, -24, wTint);
        }

        // 3. Floor-specific cells, desks, cots, crates & dramatic torch rings
        BuildFloorLayout(props);

        // 4. Ascending & Descending stone staircases (wide & grand across all dungeon floors)
        if (_stairsUpSprite != null)
            CreateProp($"Stairs_Up_B{floorIndex - 1}", props, _stairsUpSprite, StairsUpLocal, 1.60f, false, Color.white);
        if (HasStairsDown && _stairsDownSprite != null)
            CreateSprite($"Stairs_Down_B{floorIndex + 1}", props, _stairsDownSprite, StairsDownLocal, 1.65f, -15000, false, Color.white);

        _boundsBuilt = false;
        EnsureBounds();
    }

    private bool IsCellTile(int gx, int gy)
    {
        switch (floorIndex)
        {
            case 1: return (gx >= 6 && gx <= 21 && gy <= 4) || (gx >= 24 && gy >= 6 && gy <= 14);
            case 2: return gx >= 7 && gx <= 22 && gy <= 4;
            case 3: return (gx >= 6 && gx <= 23 && gy <= 4) || (gx >= 6 && gx <= 21 && gy >= 16);
            case 4: return (gx >= 5 && gx <= 11 && gy <= 4) || (gx >= 18 && gx <= 24 && gy <= 4) ||
                           (gx >= 5 && gx <= 11 && gy >= 16) || (gx >= 18 && gx <= 24 && gy >= 16);
            default: return gx >= 28 && gy >= 6 && gy <= 17;
        }
    }

    private void BuildFloorLayout(Transform props)
    {
        if (floorIndex == 1)
        {
            // B1 (30x20): Khu Giam Thường — 3 spacious north cells (middle open) + 2 east cells
            PlaceBars(props, "Bars_N1_A", _barsSW, 6.5f, 4.5f);
            PlaceBars(props, "Bars_N1_B", _barsSW, 8.5f, 4.5f);
            PlaceBars(props, "Bars_N1_C", _barsSW, 9.5f, 4.5f);
            PlaceBars(props, "Bars_N3_A", _barsSW, 17.5f, 4.5f);
            PlaceBars(props, "Bars_N3_B", _barsSW, 19.5f, 4.5f);
            PlaceBars(props, "Bars_N3_C", _barsSW, 20.5f, 4.5f);
            float[] ndXs = { 5.5f, 10.5f, 16.5f, 21.5f };
            for (int i = 0; i < ndXs.Length; i++)
            {
                PlaceBars(props, $"Bars_ND{i}_A", _barsSE, ndXs[i], 0.5f);
                PlaceBars(props, $"Bars_ND{i}_B", _barsSE, ndXs[i], 2.5f);
                PlaceBars(props, $"Bars_ND{i}_C", _barsSE, ndXs[i], 3.5f);
            }
            float[] eYs = { 6.5f, 8.5f, 10.5f, 12.5f, 13.5f };
            for (int i = 0; i < eYs.Length; i++)
                PlaceBars(props, $"Bars_E_{i}", _barsSE, 23.5f, eYs[i]);
            float[] eXs = { 24.5f, 26.5f, 28.5f };
            for (int i = 0; i < eXs.Length; i++)
            {
                PlaceBars(props, $"Bars_EN_{i}", _barsSW, eXs[i], 5.5f);
                PlaceBars(props, $"Bars_EM_{i}", _barsSW, eXs[i], 9.5f);
                PlaceBars(props, $"Bars_ES_{i}", _barsSW, eXs[i], 14.5f);
            }
            CreateProp("Cot_N1", props, _cotSprite, GridToLocal(8.0f, 1.5f), 0.94f, false, Color.white);
            CreateProp("Cot_N2", props, _cotSprite, GridToLocal(13.5f, 1.5f), 0.94f, false, Color.white);
            CreateProp("Cot_N3", props, _cotSprite, GridToLocal(19.0f, 1.5f), 0.94f, false, Color.white);
            CreateProp("Cot_E1", props, _cotSprite, GridToLocal(27.0f, 7.5f), 0.94f, false, Color.white);
            CreateProp("Cot_E2", props, _cotSprite, GridToLocal(27.0f, 12.0f), 0.94f, false, Color.white);
            CreateProp("Desk_1", props, _deskSprite, GridToLocal(8.5f, 12.2f), 0.98f, false, Color.white);
            CreateProp("Crates_1", props, _cratesSprite, GridToLocal(2.2f, 16.8f), 0.94f, false, Color.white);
            CreateProp("Crates_2", props, _cratesSprite, GridToLocal(25.8f, 2.5f), 0.92f, false, Color.white);
            PlaceTorches(props, new[] { new Vector2(6.5f, 6.8f), new Vector2(15.0f, 6.8f), new Vector2(21.5f, 6.8f), new Vector2(11.8f, 16.6f), new Vector2(18.2f, 16.6f), new Vector2(21.5f, 13.5f) });
        }
        else if (floorIndex == 2)
        {
            // B2 (30x20): Khu Thẩm Vấn — 3 north solitary cells + twin interrogation desks
            float[] fXs = { 7.5f, 9.5f, 11.5f, 13.5f, 15.5f, 17.5f, 19.5f, 21.5f };
            for (int i = 0; i < fXs.Length; i++)
                PlaceBars(props, $"Bars_NF_{i}", _barsSW, fXs[i], 4.5f);
            float[] dXs = { 6.5f, 11.5f, 16.5f, 22.5f };
            for (int i = 0; i < dXs.Length; i++)
            {
                PlaceBars(props, $"Bars_ND{i}_A", _barsSE, dXs[i], 0.5f);
                PlaceBars(props, $"Bars_ND{i}_B", _barsSE, dXs[i], 2.5f);
                PlaceBars(props, $"Bars_ND{i}_C", _barsSE, dXs[i], 3.5f);
            }
            CreateProp("Cot_N1", props, _cotSprite, GridToLocal(9.0f, 1.5f), 0.94f, false, Color.white);
            CreateProp("Cot_N2", props, _cotSprite, GridToLocal(14.0f, 1.5f), 0.94f, false, Color.white);
            CreateProp("Cot_N3", props, _cotSprite, GridToLocal(19.5f, 1.5f), 0.94f, false, Color.white);
            CreateProp("Desk_L", props, _deskSprite, GridToLocal(9.5f, 10.5f), 1.00f, false, Color.white);
            CreateProp("Desk_R", props, _deskSprite, GridToLocal(20.5f, 10.5f), 1.00f, true, Color.white);
            CreateProp("Crates_1", props, _cratesSprite, GridToLocal(26.5f, 3.0f), 0.96f, false, Color.white);
            CreateProp("Crates_2", props, _cratesSprite, GridToLocal(26.5f, 16.5f), 0.94f, true, Color.white);
            CreateProp("Crates_3", props, _cratesSprite, GridToLocal(2.5f, 16.5f), 0.92f, false, Color.white);
            PlaceTorches(props, new[] { new Vector2(7.5f, 7.2f), new Vector2(22.5f, 7.2f), new Vector2(7.5f, 14.5f), new Vector2(22.5f, 14.5f), new Vector2(15.0f, 7.2f), new Vector2(11.8f, 16.6f), new Vector2(18.2f, 16.6f) });
        }
        else if (floorIndex == 3)
        {
            // B3 (32x22): Hành Lang Cấm Kỵ — 3 north cells (middle open) + 3 south cells
            PlaceBars(props, "Bars_N0_A", _barsSW, 6.5f, 4.5f);
            PlaceBars(props, "Bars_N0_B", _barsSW, 8.5f, 4.5f);
            PlaceBars(props, "Bars_N0_C", _barsSW, 10.5f, 4.5f);
            PlaceBars(props, "Bars_N2_A", _barsSW, 18.5f, 4.5f);
            PlaceBars(props, "Bars_N2_B", _barsSW, 20.5f, 4.5f);
            PlaceBars(props, "Bars_N2_C", _barsSW, 22.5f, 4.5f);
            CreateProp("Cot_N0", props, _cotSprite, GridToLocal(8.5f, 1.5f), 0.94f, false, Color.white);
            CreateProp("Cot_N1", props, _cotSprite, GridToLocal(14.5f, 1.5f), 0.94f, false, Color.white);
            CreateProp("Cot_N2", props, _cotSprite, GridToLocal(20.5f, 1.5f), 0.94f, false, Color.white);
            float[] nDivs = { 5.5f, 11.5f, 17.5f, 23.5f };
            for (int c = 0; c < nDivs.Length; c++)
            {
                PlaceBars(props, $"Bars_ND{c}_A", _barsSE, nDivs[c], 0.5f);
                PlaceBars(props, $"Bars_ND{c}_B", _barsSE, nDivs[c], 2.5f);
                PlaceBars(props, $"Bars_ND{c}_C", _barsSE, nDivs[c], 3.5f);
            }
            float[] sFrontXs = { 6.5f, 8.5f, 10.5f, 12.5f, 14.5f, 16.5f, 18.5f, 20.5f };
            for (int i = 0; i < sFrontXs.Length; i++)
                PlaceBars(props, $"Bars_SF_{i}", _barsSW, sFrontXs[i], 15.5f);
            float[] sDivXs = { 5.5f, 11.0f, 16.5f, 21.5f };
            float[] sDivYs = { 16.5f, 18.5f, 20.5f };
            for (int r = 0; r < sDivXs.Length; r++)
                for (int c = 0; c < sDivYs.Length; c++)
                    PlaceBars(props, $"Bars_SD{r}_{c}", _barsSE, sDivXs[r], sDivYs[c]);
            CreateProp("Cot_S1", props, _cotSprite, GridToLocal(8.2f, 18.5f), 0.94f, false, Color.white);
            CreateProp("Cot_S2", props, _cotSprite, GridToLocal(13.8f, 18.5f), 0.94f, false, Color.white);
            CreateProp("Cot_S3", props, _cotSprite, GridToLocal(19.0f, 18.5f), 0.94f, false, Color.white);
            CreateProp("Desk_1", props, _deskSprite, GridToLocal(27.5f, 9.5f), 0.98f, false, Color.white);
            CreateProp("Crates_1", props, _cratesSprite, GridToLocal(2.5f, 18.5f), 0.96f, false, Color.white);
            PlaceTorches(props, new[] { new Vector2(7.0f, 7.5f), new Vector2(13.5f, 7.5f), new Vector2(20.0f, 7.5f), new Vector2(25.0f, 7.5f), new Vector2(7.0f, 13.5f), new Vector2(13.5f, 13.5f), new Vector2(20.0f, 13.5f), new Vector2(25.0f, 13.5f) });
        }
        else if (floorIndex == 4)
        {
            // B4 (32x22): Hầm Biệt Giam Cổ — 4 fortified corner max-security cells + central watch station
            float[] nwXs = { 5.5f, 7.5f, 9.5f, 10.5f };
            float[] neXs = { 18.5f, 20.5f, 22.5f, 23.5f };
            for (int i = 0; i < nwXs.Length; i++)
            {
                PlaceBars(props, $"Bars_NWF_{i}", _barsSW, nwXs[i], 4.5f);
                PlaceBars(props, $"Bars_SWF_{i}", _barsSW, nwXs[i], 15.5f);
                PlaceBars(props, $"Bars_NEF_{i}", _barsSW, neXs[i], 4.5f);
                PlaceBars(props, $"Bars_SEF_{i}", _barsSW, neXs[i], 15.5f);
            }
            float[] divXs = { 4.5f, 11.5f, 17.5f, 24.5f };
            for (int i = 0; i < divXs.Length; i++)
            {
                PlaceBars(props, $"Bars_ND{i}_A", _barsSE, divXs[i], 0.5f);
                PlaceBars(props, $"Bars_ND{i}_B", _barsSE, divXs[i], 2.5f);
                PlaceBars(props, $"Bars_ND{i}_C", _barsSE, divXs[i], 3.5f);
                PlaceBars(props, $"Bars_SD{i}_A", _barsSE, divXs[i], 16.5f);
                PlaceBars(props, $"Bars_SD{i}_B", _barsSE, divXs[i], 18.5f);
                PlaceBars(props, $"Bars_SD{i}_C", _barsSE, divXs[i], 20.5f);
            }
            CreateProp("Cot_NW", props, _cotSprite, GridToLocal(8.0f, 1.8f), 0.94f, false, Color.white);
            CreateProp("Cot_NE", props, _cotSprite, GridToLocal(21.0f, 1.8f), 0.94f, false, Color.white);
            CreateProp("Cot_SW", props, _cotSprite, GridToLocal(8.0f, 18.5f), 0.94f, false, Color.white);
            CreateProp("Cot_SE", props, _cotSprite, GridToLocal(21.0f, 18.5f), 0.94f, false, Color.white);
            CreateProp("Desk_Center", props, _deskSprite, GridToLocal(15.0f, 10.5f), 1.04f, false, Color.white);
            CreateProp("Crates_N", props, _cratesSprite, GridToLocal(15.0f, 2.5f), 0.94f, false, Color.white);
            CreateProp("Crates_S", props, _cratesSprite, GridToLocal(15.0f, 18.5f), 0.94f, true, Color.white);
            PlaceTorches(props, new[] { new Vector2(12.2f, 7.5f), new Vector2(17.8f, 7.5f), new Vector2(12.2f, 13.5f), new Vector2(17.8f, 13.5f), new Vector2(27.8f, 7.0f), new Vector2(27.8f, 13.2f) });
        }
        else
        {
            // B5 (36x24): Ngục Tối Tối Cao — Grand Boss Arena + Sealed Boss Vault Sanctum at East End
            float[] vfYs = { 6.5f, 8.5f, 10.5f, 12.5f, 14.5f, 16.5f };
            for (int i = 0; i < vfYs.Length; i++)
                PlaceBars(props, $"Bars_VaultF_{i}", _barsSE, 27.5f, vfYs[i]);
            float[] vXs = { 28.5f, 30.5f, 32.5f, 34.5f };
            for (int i = 0; i < vXs.Length; i++)
            {
                PlaceBars(props, $"Bars_VaultN_{i}", _barsSW, vXs[i], 5.5f);
                PlaceBars(props, $"Bars_VaultS_{i}", _barsSW, vXs[i], 17.5f);
            }
            CreateProp("Cot_Vault", props, _cotSprite, GridToLocal(32.0f, 11.5f), 1.00f, false, Color.white);
            CreateProp("Desk_Sanctum", props, _deskSprite, GridToLocal(24.8f, 11.5f), 1.06f, false, Color.white);
            CreateProp("Crates_V1", props, _cratesSprite, GridToLocal(30.5f, 8.5f), 0.96f, false, Color.white);
            CreateProp("Crates_V2", props, _cratesSprite, GridToLocal(30.5f, 14.5f), 0.96f, true, Color.white);
            CreateProp("Crates_NW", props, _cratesSprite, GridToLocal(8.0f, 2.5f), 0.96f, false, Color.white);
            CreateProp("Crates_SW", props, _cratesSprite, GridToLocal(8.0f, 20.5f), 0.96f, true, Color.white);
            CreateProp("Crates_NE", props, _cratesSprite, GridToLocal(22.0f, 2.5f), 0.96f, false, Color.white);
            CreateProp("Crates_SE", props, _cratesSprite, GridToLocal(22.0f, 20.5f), 0.96f, true, Color.white);
            // Grand twin avenue of blazing torches framing the boss hall
            PlaceTorches(props, new[]
            {
                new Vector2(7.0f, 7.2f),  new Vector2(7.0f, 15.8f),
                new Vector2(12.0f, 7.2f), new Vector2(12.0f, 15.8f),
                new Vector2(17.0f, 7.2f), new Vector2(17.0f, 15.8f),
                new Vector2(22.0f, 7.2f), new Vector2(22.0f, 15.8f),
                new Vector2(26.0f, 7.2f), new Vector2(26.0f, 15.8f),
            });
        }
    }

    private void PlaceBars(Transform p, string n, Sprite s, float gx, float gy)
    {
        if (s != null) CreateProp(n, p, s, GridToLocal(gx, gy), 1.0f, false, WallTint);
    }

    private void PlaceTorches(Transform p, Vector2[] coords)
    {
        if (_torchSprite == null) return;
        for (int i = 0; i < coords.Length; i++)
            CreateProp($"Torch_{i + 1}", p, _torchSprite, GridToLocal(coords[i].x, coords[i].y), 0.82f, false, Color.white);
    }

    private void EnsureBounds()
    {
        if (_boundsBuilt) return;
        _blockedRects.Clear();
        if (floorIndex == 1)
        {
            _blockedRects.Add(new Rect(5.2f, 0.0f, 5.6f, 4.9f));
            _blockedRects.Add(new Rect(16.4f, 0.0f, 5.4f, 4.9f));
            _blockedRects.Add(new Rect(10.2f, 0.0f, 0.6f, 4.8f));
            _blockedRects.Add(new Rect(16.2f, 0.0f, 0.6f, 4.8f));
            _blockedRects.Add(new Rect(12.6f, 0.7f, 1.8f, 1.6f));
            _blockedRects.Add(new Rect(23.4f, 5.4f, 6.6f, 9.5f));
            _blockedRects.Add(new Rect(7.6f, 11.4f, 1.8f, 1.6f));
            _blockedRects.Add(new Rect(1.3f, 15.9f, 1.8f, 1.8f));
            _blockedRects.Add(new Rect(24.9f, 1.6f, 1.8f, 1.8f));
        }
        else if (floorIndex == 2)
        {
            _blockedRects.Add(new Rect(6.3f, 0.0f, 16.5f, 4.9f));
            _blockedRects.Add(new Rect(8.6f, 9.7f, 1.8f, 1.6f));
            _blockedRects.Add(new Rect(19.6f, 9.7f, 1.8f, 1.6f));
            _blockedRects.Add(new Rect(25.6f, 2.1f, 1.8f, 1.8f));
            _blockedRects.Add(new Rect(25.6f, 15.6f, 1.8f, 1.8f));
            _blockedRects.Add(new Rect(1.6f, 15.6f, 1.8f, 1.8f));
        }
        else if (floorIndex == 3)
        {
            _blockedRects.Add(new Rect(5.3f, 0.0f, 6.5f, 4.9f));
            _blockedRects.Add(new Rect(17.3f, 0.0f, 6.5f, 4.9f));
            _blockedRects.Add(new Rect(13.6f, 0.7f, 1.8f, 1.6f));
            _blockedRects.Add(new Rect(5.3f, 15.4f, 16.5f, 6.6f));
            _blockedRects.Add(new Rect(26.6f, 8.7f, 1.8f, 1.6f));
            _blockedRects.Add(new Rect(1.6f, 17.6f, 1.8f, 1.8f));
        }
        else if (floorIndex == 4)
        {
            _blockedRects.Add(new Rect(4.3f, 0.0f, 7.5f, 4.9f));
            _blockedRects.Add(new Rect(17.3f, 0.0f, 7.5f, 4.9f));
            _blockedRects.Add(new Rect(4.3f, 15.4f, 7.5f, 6.6f));
            _blockedRects.Add(new Rect(17.3f, 15.4f, 7.5f, 6.6f));
            _blockedRects.Add(new Rect(14.1f, 9.7f, 1.8f, 1.6f));
            _blockedRects.Add(new Rect(14.1f, 1.6f, 1.8f, 1.8f));
            _blockedRects.Add(new Rect(14.1f, 17.6f, 1.8f, 1.8f));
        }
        else
        {
            _blockedRects.Add(new Rect(27.4f, 5.4f, 8.6f, 12.5f));
            _blockedRects.Add(new Rect(23.9f, 10.7f, 1.8f, 1.6f));
            _blockedRects.Add(new Rect(7.1f, 1.6f, 1.8f, 1.8f));
            _blockedRects.Add(new Rect(7.1f, 19.6f, 1.8f, 1.8f));
            _blockedRects.Add(new Rect(21.1f, 1.6f, 1.8f, 1.8f));
            _blockedRects.Add(new Rect(21.1f, 19.6f, 1.8f, 1.8f));
        }
        _boundsBuilt = true;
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
