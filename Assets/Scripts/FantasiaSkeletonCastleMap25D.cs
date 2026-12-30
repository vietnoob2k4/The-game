using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Grand multi-room 32x22 2:1 dimetric isometric Gothic Bone Citadel interior ("Bên trong Lâu Đài Xương").
/// Entered from the front archway of Skeleton_Bone_Citadel in FantasiaSkeletonRealmRoot (grid 44, 17).
/// Divided into 5 spacious connected rooms with wide 3-tile arched doorways:
///   1. Tiền Sảnh Cổng Sọ (West Skull Gate Vestibule: gx=0..9, gy=8..15)
///   2. Phòng Tế Lễ Hắc Ám (NW Necromancer Ritual Chamber: gx=0..9, gy=0..7)
///   3. Đại Sảnh Ngai Vàng Vua Xương (Central Bone Throne Hall: gx=10..21, gy=0..12)
///   4. Kho Báu Bị Nguyền (NE Cursed Bone Treasury: gx=22..31, gy=0..10)
///   5. Hầm Mộ Hoàng Gia (SE Royal Crypt: gx=22..31, gy=11..21) + Hầm Mộ Tây Nam (gx=0..21, gy=13..21)
/// </summary>
[DisallowMultipleComponent]
public class FantasiaSkeletonCastleMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Grid Size")]
    [SerializeField] private int mapWidth = 32;
    [SerializeField] private int mapHeight = 22;
    [SerializeField] private float tileStepX = 1.26f;
    [SerializeField] private float tileStepY = 0.63f;
    [SerializeField] private float sortScale = 100f;
    [SerializeField] private Material spriteMaterial;

    [Header("Floors & Carpet")]
    [SerializeField] private Sprite floorStone;
    [SerializeField] private Sprite floorBorder;
    [SerializeField] private Sprite floorDais;
    [SerializeField] private Sprite carpetCrimson;

    [Header("Walls & Door")]
    [SerializeField] private Sprite wallSE;
    [SerializeField] private Sprite wallSW;
    [SerializeField] private Sprite windowSE;
    [SerializeField] private Sprite windowSW;
    [SerializeField] private Sprite doorSE;

    [Header("Throne Hall Props")]
    [SerializeField] private Sprite throneSprite;
    [SerializeField] private Sprite pillarSprite;
    [SerializeField] private Sprite brazierSprite;
    [SerializeField] private Sprite sarcophagusSprite;
    [SerializeField] private Sprite altarSprite;
    [SerializeField] private Sprite chestSprite;

    private const string GeneratedContainerName = "GeneratedSkeletonCastleInterior";
    private const string LayoutVersionTag = "__SkeletonCastleRooms_v2_32x22";
    private const string ResourcePrefix = "FantasiaSkeletonCastle/";

    private readonly List<Rect> _blockedRects = new List<Rect>();
    private bool _boundsBuilt;

    public int MapWidth => mapWidth;
    public int MapHeight => mapHeight;
    public Vector2 ExitTriggerLocal => GridToLocal(0.25f, 11.5f);
    public Vector2 ExitSpawnLocal => GridToLocal(2.0f, 11.5f);
    public Vector2 ThroneLocal => GridToLocal(15.5f, 2.2f);
    public Vector2 CenterLocal => GridToLocal(mapWidth * 0.5f, mapHeight * 0.5f);

    private void EnforceExpandedDimensions()
    {
        if (mapWidth < 32) mapWidth = 32;
        if (mapHeight < 22) mapHeight = 22;
    }

    private void EnsureSpritesLoaded()
    {
        if (floorStone == null) floorStone = Resources.Load<Sprite>(ResourcePrefix + "skel_floor_stone");
        if (floorBorder == null) floorBorder = Resources.Load<Sprite>(ResourcePrefix + "skel_floor_border");
        if (floorDais == null) floorDais = Resources.Load<Sprite>(ResourcePrefix + "skel_floor_dais");
        if (carpetCrimson == null) carpetCrimson = Resources.Load<Sprite>(ResourcePrefix + "skel_carpet_crimson");
        if (wallSE == null) wallSE = Resources.Load<Sprite>(ResourcePrefix + "skel_wall_se");
        if (wallSW == null) wallSW = Resources.Load<Sprite>(ResourcePrefix + "skel_wall_sw");
        if (windowSE == null) windowSE = Resources.Load<Sprite>(ResourcePrefix + "skel_window_se");
        if (windowSW == null) windowSW = Resources.Load<Sprite>(ResourcePrefix + "skel_window_sw");
        if (doorSE == null) doorSE = Resources.Load<Sprite>(ResourcePrefix + "skel_door_se");
        if (throneSprite == null) throneSprite = Resources.Load<Sprite>(ResourcePrefix + "skel_throne");
        if (pillarSprite == null) pillarSprite = Resources.Load<Sprite>(ResourcePrefix + "skel_pillar");
        if (brazierSprite == null) brazierSprite = Resources.Load<Sprite>(ResourcePrefix + "skel_brazier");
        if (sarcophagusSprite == null) sarcophagusSprite = Resources.Load<Sprite>(ResourcePrefix + "skel_sarcophagus");
        if (altarSprite == null) altarSprite = Resources.Load<Sprite>(ResourcePrefix + "skel_altar");
        if (chestSprite == null) chestSprite = Resources.Load<Sprite>(ResourcePrefix + "skel_chest");
    }

    private void EnsureGenerated()
    {
        EnforceExpandedDimensions();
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
        EnsureSkeletonCastleEnemies();
    }

    private void EnsureSkeletonCastleEnemies()
    {
        DungeonEnemySpawner25D.SpawnDef[] defs =
        {
            new DungeonEnemySpawner25D.SpawnDef { objectName = "DarkBoneKnight_01", displayName = "Hiệp Sĩ Xương Hắc Ám", attackVerb = "chém hắc kiếm", sheetKey = "DarkBoneKnight", isBoss = false, gridPos = new Vector2(14.2f, 8.8f), scale = 0.82f, hp = 260, damage = 28, exp = 175, gold = 250, speed = 1.40f, patrolRad = 1.6f, aggroRad = 4.2f, leashRad = 7.5f, hitRad = 0.88f, hitCd = 1.45f, respawnMin = 28f, respawnMax = 0f },
            new DungeonEnemySpawner25D.SpawnDef { objectName = "DarkBoneKnight_02", displayName = "Hiệp Sĩ Xương Hắc Ám", attackVerb = "chém hắc kiếm", sheetKey = "DarkBoneKnight", isBoss = false, gridPos = new Vector2(16.8f, 8.8f), scale = 0.82f, hp = 260, damage = 28, exp = 175, gold = 250, speed = 1.40f, patrolRad = 1.6f, aggroRad = 4.2f, leashRad = 7.5f, hitRad = 0.88f, hitCd = 1.45f, respawnMin = 28f, respawnMax = 0f },
            new DungeonEnemySpawner25D.SpawnDef { objectName = "DarkBoneKnight_03", displayName = "Hiệp Sĩ Xương Hắc Ám", attackVerb = "chém hắc kiếm", sheetKey = "DarkBoneKnight", isBoss = false, gridPos = new Vector2(15.5f, 12.2f), scale = 0.82f, hp = 260, damage = 28, exp = 175, gold = 250, speed = 1.40f, patrolRad = 1.6f, aggroRad = 4.2f, leashRad = 7.5f, hitRad = 0.88f, hitCd = 1.45f, respawnMin = 28f, respawnMax = 0f },
            new DungeonEnemySpawner25D.SpawnDef { objectName = "DarkBoneKnight_04", displayName = "Hiệp Sĩ Xương Hắc Ám", attackVerb = "chém hắc kiếm", sheetKey = "DarkBoneKnight", isBoss = false, gridPos = new Vector2(26.5f, 6.2f), scale = 0.82f, hp = 260, damage = 28, exp = 175, gold = 250, speed = 1.40f, patrolRad = 1.6f, aggroRad = 4.2f, leashRad = 7.5f, hitRad = 0.88f, hitCd = 1.45f, respawnMin = 28f, respawnMax = 0f },
            new DungeonEnemySpawner25D.SpawnDef { objectName = "BoneLich_01", displayName = "Pháp Sư Xương", attackVerb = "bắn linh hỏa", sheetKey = "BoneLich", isBoss = false, gridPos = new Vector2(5.0f, 4.8f), scale = 0.82f, hp = 210, damage = 32, exp = 195, gold = 280, speed = 1.25f, patrolRad = 1.4f, aggroRad = 4.4f, leashRad = 7.5f, hitRad = 0.92f, hitCd = 1.60f, respawnMin = 30f, respawnMax = 0f },
            new DungeonEnemySpawner25D.SpawnDef { objectName = "BoneLich_02", displayName = "Pháp Sư Xương", attackVerb = "bắn linh hỏa", sheetKey = "BoneLich", isBoss = false, gridPos = new Vector2(26.5f, 16.5f), scale = 0.82f, hp = 210, damage = 32, exp = 195, gold = 280, speed = 1.25f, patrolRad = 1.4f, aggroRad = 4.4f, leashRad = 7.5f, hitRad = 0.92f, hitCd = 1.60f, respawnMin = 30f, respawnMax = 0f },
            new DungeonEnemySpawner25D.SpawnDef { objectName = "ReaperLord_Boss", displayName = "Đại Tướng Tử Thần", attackVerb = "vung lưỡi hái tử thần", sheetKey = "ReaperLordBoss", isBoss = true, gridPos = new Vector2(15.5f, 4.8f), scale = 1.08f, hp = 1480, damage = 50, exp = 1150, gold = 2100, speed = 1.45f, patrolRad = 1.6f, aggroRad = 5.0f, leashRad = 9.0f, hitRad = 1.15f, hitCd = 1.55f, respawnMin = 180f, respawnMax = 300f },
        };
        DungeonEnemySpawner25D.EnsureEnemies(transform, "SkeletonCastleEnemies", GridToLocal, spriteMaterial, defs);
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
        EnforceExpandedDimensions();
        EnsureSpritesLoaded();

        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        if (floorStone == null)
        {
            Debug.LogWarning("[FantasiaSkeletonCastleMap25D] Missing floor sprites in Resources/FantasiaSkeletonCastle/.");
            return;
        }

        GameObject root = new GameObject(GeneratedContainerName);
        root.transform.SetParent(transform, false);
        new GameObject(LayoutVersionTag).transform.SetParent(root.transform, false);
        Transform terrain = new GameObject("Terrain").transform; terrain.SetParent(root.transform, false);
        Transform carpets = new GameObject("Carpets").transform; carpets.SetParent(root.transform, false);
        Transform walls = new GameObject("Walls").transform; walls.SetParent(root.transform, false);
        Transform props = new GameObject("Props").transform; props.SetParent(root.transform, false);

        // 1. Dark obsidian floor with raised bone dais, crypt room borders & divider trims
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int sx = Mathf.Max(0, sum - (mapHeight - 1));
            int ex = Mathf.Min(mapWidth - 1, sum);
            for (int gx = sx; gx <= ex; gx++)
            {
                int gy = sum - gx;
                bool isOuterBorder = gx == 0 || gy == 0 || gx == mapWidth - 1 || gy == mapHeight - 1;
                bool isDais = gx >= 13 && gx <= 18 && gy >= 1 && gy <= 4;
                bool isRitual = gx >= 2 && gx <= 7 && gy >= 2 && gy <= 5;
                bool isDividerTrim = gx == 9 || gx == 10 || gx == 21 || gx == 22 || (gy == 7 && gx <= 9) || (gy == 10 && gx >= 22);

                Sprite s;
                if ((isDais || (isRitual && (gx + gy) % 2 == 0)) && floorDais != null) s = floorDais;
                else if ((isOuterBorder || isDividerTrim) && floorBorder != null) s = floorBorder;
                else s = floorStone;

                CreateSprite($"T_{gx}_{gy}", terrain, s, GridToLocal(gx, gy), 1f, -20000 + sum * 2);
            }
        }

        // 2. Crimson ceremonial carpets leading cleanly through every doorway
        if (carpetCrimson != null)
        {
            for (int gx = 1; gx <= 29; gx++)
                CreateSprite($"Carpet_MainX_{gx}", carpets, carpetCrimson, GridToLocal(gx + 0.5f, 11.5f), 1f, -18500 + gx);
            for (int gy = 3; gy <= 19; gy++)
            {
                if (gy == 11) continue;
                CreateSprite($"Carpet_NaveY_{gy}", carpets, carpetCrimson, GridToLocal(15.5f, gy + 0.5f), 1f, -18400 + gy);
            }
            for (int gx = 16; gx <= 27; gx++)
                CreateSprite($"Carpet_Treas_{gx}", carpets, carpetCrimson, GridToLocal(gx + 0.5f, 5.5f), 1f, -18300 + gx);
            for (int gx = 4; gx <= 14; gx++)
                CreateSprite($"Carpet_Ritual_{gx}", carpets, carpetCrimson, GridToLocal(gx + 0.5f, 4.5f), 1f, -18200 + gx);
        }

        // 3. Outer gothic walls with cyan stained-glass windows & skull-seal exit door
        for (int gy = 0; gy < mapHeight; gy += 2)
        {
            Sprite ws = (gy == 10) ? doorSE : ((gy == 2 || gy == 6 || gy == 14 || gy == 18) ? windowSE : wallSE);
            PlaceWall($"Wall_L_{gy}", walls, ws, -0.5f, gy + 0.5f, -24);
        }
        for (int gx = 0; gx < mapWidth; gx += 2)
        {
            Sprite ws = (gx == 4 || gx == 10 || gx == 16 || gx == 22 || gx == 28) ? windowSW : wallSW;
            PlaceWall($"Wall_R_{gx}", walls, ws, gx + 0.5f, -0.5f, -24);
        }

        // 4. INTERIOR PARTITION WALLS dividing Bone Citadel into 5 spacious rooms (3-tile open doorways)
        int[] westWallYs = { 0, 6, 8, 14 };
        foreach (int gy in westWallYs)
            PlaceWall($"IntWall_W_{gy}", walls, wallSE, 9.5f, gy + 0.5f, -10);

        int[] nwWallXs = { 0, 2, 7 };
        foreach (int gx in nwWallXs)
            PlaceWall($"IntWall_NW_{gx}", walls, wallSW, gx + 0.5f, 7.5f, -10);

        int[] eastWallYs = { 0, 2, 8, 10, 12, 18, 20 };
        foreach (int gy in eastWallYs)
            PlaceWall($"IntWall_E_{gy}", walls, wallSE, 21.5f, gy + 0.5f, -10);

        int[] neWallXs = { 22, 24, 28, 30 };
        foreach (int gx in neWallXs)
            PlaceWall($"IntWall_NE_{gx}", walls, wallSW, gx + 0.5f, 10.5f, -10);

        // 5. ROOM 1 — CENTRAL BONE THRONE HALL
        PlaceProp("BoneKing_Throne", props, throneSprite, 15.5f, 2.2f, 1.18f);
        Vector2[] pillars =
        {
            new Vector2(12.2f, 6.8f),  new Vector2(18.8f, 6.8f),
            new Vector2(12.2f, 14.2f), new Vector2(18.8f, 14.2f),
            new Vector2(12.2f, 18.8f), new Vector2(18.8f, 18.8f),
            new Vector2(5.2f, 10.0f),  new Vector2(5.2f, 13.0f),
        };
        for (int i = 0; i < pillars.Length; i++)
            PlaceProp($"BonePillar_{i + 1}", props, pillarSprite, pillars[i].x, pillars[i].y, 1.04f);

        Vector2[] braziers =
        {
            new Vector2(13.0f, 1.8f),  new Vector2(18.0f, 1.8f),
            new Vector2(13.0f, 8.8f),  new Vector2(18.0f, 8.8f),
            new Vector2(13.0f, 16.4f), new Vector2(18.0f, 16.4f),
            new Vector2(2.2f, 9.6f),   new Vector2(2.2f, 13.4f),
            new Vector2(2.0f, 2.2f),   new Vector2(7.8f, 2.2f),
            new Vector2(23.6f, 2.0f),  new Vector2(29.4f, 2.0f),
        };
        for (int i = 0; i < braziers.Length; i++)
            PlaceProp($"SoulBrazier_{i + 1}", props, brazierSprite, braziers[i].x, braziers[i].y, 0.80f);

        // 6. ROOM 2 — NW NECROMANCER RITUAL CHAMBER
        PlaceProp("RitualAltar_NW1", props, altarSprite, 3.6f, 2.6f, 0.96f);
        PlaceProp("RitualAltar_NW2", props, altarSprite, 6.4f, 2.6f, 0.96f);
        PlaceProp("BoneSarcophagus_NW", props, sarcophagusSprite, 1.8f, 5.4f, 0.94f);

        // 7. ROOM 3 — NE CURSED BONE TREASURY
        PlaceProp("CursedChest_1", props, chestSprite, 24.4f, 2.2f, 0.92f);
        PlaceProp("CursedChest_2", props, chestSprite, 26.5f, 2.2f, 0.92f);
        PlaceProp("CursedChest_3", props, chestSprite, 28.6f, 2.2f, 0.92f);
        PlaceProp("CursedChest_4", props, chestSprite, 29.8f, 4.8f, 0.92f);
        PlaceProp("CursedChest_5", props, chestSprite, 29.8f, 7.2f, 0.92f);
        PlaceProp("RitualAltar_NE", props, altarSprite, 23.6f, 8.2f, 0.94f);

        // 8. ROOM 4 & 5 — ROYAL CRYPT CHAMBERS (SE & SW)
        Vector2[] sarcophagi =
        {
            new Vector2(24.2f, 13.8f), new Vector2(29.4f, 13.8f),
            new Vector2(24.2f, 18.6f), new Vector2(29.4f, 18.6f),
            new Vector2(2.6f, 18.2f),  new Vector2(6.8f, 18.2f),
        };
        for (int i = 0; i < sarcophagi.Length; i++)
            PlaceProp($"BoneSarcophagus_{i + 1}", props, sarcophagusSprite, sarcophagi[i].x, sarcophagi[i].y, 0.98f);

        PlaceProp("RitualAltar_SE", props, altarSprite, 26.8f, 16.2f, 0.98f);

        _boundsBuilt = false;
        EnsureBounds();
    }

    private void EnsureBounds()
    {
        if (_boundsBuilt) return;
        _blockedRects.Clear();

        // Interior partition wall collision strips (matching exact wide doorway gaps!)
        _blockedRects.Add(new Rect(9.05f, 0.0f, 0.90f, 2.2f));
        _blockedRects.Add(new Rect(9.05f, 6.0f, 0.90f, 3.8f));
        _blockedRects.Add(new Rect(9.05f, 13.6f, 0.90f, 2.3f));

        _blockedRects.Add(new Rect(0.0f, 7.05f, 3.8f, 0.90f));
        _blockedRects.Add(new Rect(6.9f, 7.05f, 2.8f, 0.90f));

        _blockedRects.Add(new Rect(21.05f, 0.0f, 0.90f, 3.8f));
        _blockedRects.Add(new Rect(21.05f, 7.5f, 0.90f, 6.3f));
        _blockedRects.Add(new Rect(21.05f, 17.5f, 0.90f, 4.5f));

        _blockedRects.Add(new Rect(21.5f, 10.05f, 3.4f, 0.90f));
        _blockedRects.Add(new Rect(28.0f, 10.05f, 4.0f, 0.90f));

        // Bone Throne
        _blockedRects.Add(new Rect(14.2f, 1.1f, 2.6f, 2.2f));

        // Pillars
        Vector2[] pillars =
        {
            new Vector2(12.2f, 6.8f),  new Vector2(18.8f, 6.8f),
            new Vector2(12.2f, 14.2f), new Vector2(18.8f, 14.2f),
            new Vector2(12.2f, 18.8f), new Vector2(18.8f, 18.8f),
            new Vector2(5.2f, 10.0f),  new Vector2(5.2f, 13.0f),
        };
        for (int i = 0; i < pillars.Length; i++)
            _blockedRects.Add(new Rect(pillars[i].x - 0.65f, pillars[i].y - 0.65f, 1.3f, 1.3f));

        // Sarcophagi
        Vector2[] sarcophagi =
        {
            new Vector2(1.8f, 5.4f),
            new Vector2(24.2f, 13.8f), new Vector2(29.4f, 13.8f),
            new Vector2(24.2f, 18.6f), new Vector2(29.4f, 18.6f),
            new Vector2(2.6f, 18.2f),  new Vector2(6.8f, 18.2f),
        };
        for (int i = 0; i < sarcophagi.Length; i++)
            _blockedRects.Add(new Rect(sarcophagi[i].x - 1.1f, sarcophagi[i].y - 0.9f, 2.2f, 1.8f));

        // Altars
        Vector2[] altars =
        {
            new Vector2(3.6f, 2.6f), new Vector2(6.4f, 2.6f),
            new Vector2(23.6f, 8.2f), new Vector2(26.8f, 16.2f),
        };
        for (int i = 0; i < altars.Length; i++)
            _blockedRects.Add(new Rect(altars[i].x - 1.05f, altars[i].y - 0.85f, 2.1f, 1.7f));

        // Chests
        Vector2[] chests =
        {
            new Vector2(24.4f, 2.2f), new Vector2(26.5f, 2.2f),
            new Vector2(28.6f, 2.2f), new Vector2(29.8f, 4.8f),
            new Vector2(29.8f, 7.2f),
        };
        for (int i = 0; i < chests.Length; i++)
            _blockedRects.Add(new Rect(chests[i].x - 0.7f, chests[i].y - 0.7f, 1.4f, 1.4f));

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
