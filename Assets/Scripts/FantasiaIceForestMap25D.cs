using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Expansive 76x76 isometric Frozen Forest ("Rừng Băng Giá") accessed from the west edge
/// of FantasiaForestRoot (Path A end, grid 3.0, 21.0).
/// Features:
/// - Sparkling snow-white & glacier-blue meadows with crisp white trees, frost bamboo, and snow flora
/// - Twin frozen glacial rivers spanned by 3 snow-dusted arched wooden bridges
/// - Frosted marble Ice Entry Gate (south) returning to Fantasia Forest
/// - Cozy winter cabins with glowing warm amber windows nestled in snow clearings
/// - Northern Glacier Crystal Sanctuary plaza crowned by towering luminous cyan ice crystals
/// - Gentle continuous falling snow overlay (FrostSnowFall25D).
/// </summary>
[DisallowMultipleComponent]
public class FantasiaIceForestMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Map Size")]
    [SerializeField, Min(40)] private int mapWidth = 76;
    [SerializeField, Min(40)] private int mapHeight = 76;
    [SerializeField] private int seed = 20261227;

    [Header("Tile Spacing (2:1 Isometric)")]
    [SerializeField] private float tileStepX = 0.94f;
    [SerializeField] private float tileStepY = 0.47f;
    [SerializeField] private float sortScale = 100f;

    [Header("Snow Terrain & White Flora")]
    [SerializeField] private Material spriteMaterial;
    [SerializeField] private Sprite[] groundSprites;
    [SerializeField] private Sprite pathSprite;
    [SerializeField] private Sprite waterSprite;
    [SerializeField] private Sprite[] treeSprites;
    [SerializeField] private Sprite[] decorSprites;

    [Header("Glacier Architecture & Props")]
    [SerializeField] private Sprite gateSprite;
    [SerializeField] private Sprite chinaGateSprite;
    [SerializeField] private Sprite cabinSprite;
    [SerializeField] private Sprite crystalSprite;
    [SerializeField] private Sprite bridgeSprite;
    [SerializeField] private Sprite lanternSprite;

    [Header("Key Coordinates")]
    [SerializeField] private Vector2 entryGateGrid = new Vector2(69.5f, 40.0f);
    [SerializeField] private Vector2 spawnGrid = new Vector2(65.5f, 40.0f);
    [SerializeField] private Vector2 sanctuaryGrid = new Vector2(38f, 13.5f);

    private const string GeneratedContainerName = "GeneratedIceForest";
    private const string LayoutVersionMarker = "__SyncGate_v2";
    private static readonly Vector2 SyncedEntryGateGrid = new Vector2(69.5f, 40.0f);
    private static readonly Vector2 SyncedSpawnGrid = new Vector2(65.5f, 40.0f);
    private static readonly Vector2 SyncedIceCityGateGrid = new Vector2(6.5f, 40.0f);
    private static readonly Vector2 SyncedIceCitySpawnGrid = new Vector2(10.5f, 40.0f);
    private static readonly Vector2 SyncedChinaGateGrid = new Vector2(60.0f, 6.5f);
    private static readonly Vector2 SyncedChinaSpawnGrid = new Vector2(60.0f, 10.5f);
    private Transform _cachedExitGate;
    private Transform _cachedIceCityGate;
    private Transform _cachedChinaGate;
    private readonly List<Rect> _blockedRects = new List<Rect>();
    private bool _boundsBuilt;

    public int MapWidth => mapWidth;
    public int MapHeight => mapHeight;
    public Sprite GateSprite => gateSprite;
    public Sprite LanternSprite => lanternSprite;
    public Sprite CrystalSprite => crystalSprite;
    public Vector2 SpawnLocalPosition => GridToLocal(spawnGrid.x, spawnGrid.y);
    public Vector2 SanctuaryLocalPosition => GridToLocal(sanctuaryGrid.x, sanctuaryGrid.y);

    public Vector2 ChinaGateLocalPosition
    {
        get
        {
            if (_cachedChinaGate == null)
                _cachedChinaGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/IceForest_To_China_Gate");
            if (_cachedChinaGate != null)
                return new Vector2(_cachedChinaGate.localPosition.x, _cachedChinaGate.localPosition.y);
            return GridToLocal(SyncedChinaGateGrid.x, SyncedChinaGateGrid.y);
        }
    }

    public Vector2 ChinaExitSpawnLocalPosition => GridToLocal(SyncedChinaSpawnGrid.x, SyncedChinaSpawnGrid.y);

    public Vector2 IceCityGateLocalPosition
    {
        get
        {
            if (_cachedIceCityGate == null)
                _cachedIceCityGate = transform.Find("PreservedLandmarks/IceForest_To_IceCity_Gate")
                    ?? transform.Find(GeneratedContainerName + "/StructuresAndFlora/IceForest_To_IceCity_Gate");
            if (_cachedIceCityGate != null)
                return new Vector2(_cachedIceCityGate.localPosition.x, _cachedIceCityGate.localPosition.y);
            return GridToLocal(SyncedIceCityGateGrid.x, SyncedIceCityGateGrid.y);
        }
    }

    public Vector2 IceCityExitSpawnLocalPosition => GridToLocal(SyncedIceCitySpawnGrid.x, SyncedIceCitySpawnGrid.y);

    public Vector2 ExitGateLocalPosition
    {
        get
        {
            if (_cachedExitGate == null)
                _cachedExitGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/Ice_Exit_Gate");
            if (_cachedExitGate != null)
                return new Vector2(_cachedExitGate.localPosition.x, _cachedExitGate.localPosition.y);
            return GridToLocal(entryGateGrid.x, entryGateGrid.y);
        }
    }

    private void SyncGateCoordinates()
    {
        // Enforce compass-synced SE return gate (to Forest NW) & NW IceCity exit gate
        entryGateGrid = SyncedEntryGateGrid;
        spawnGrid = SyncedSpawnGrid;
    }

    private void RelocatePreservedIceCityGate()
    {
        _cachedIceCityGate = transform.Find("PreservedLandmarks/IceForest_To_IceCity_Gate")
            ?? transform.Find(GeneratedContainerName + "/StructuresAndFlora/IceForest_To_IceCity_Gate");
        if (_cachedIceCityGate != null)
        {
            Vector2 nwPos = GridToLocal(SyncedIceCityGateGrid.x, SyncedIceCityGateGrid.y);
            _cachedIceCityGate.localPosition = new Vector3(nwPos.x, nwPos.y, 0f);
            if (_cachedIceCityGate.TryGetComponent(out SpriteRenderer gsr))
            {
                gsr.flipX = true;
                gsr.sortingOrder = -Mathf.RoundToInt(nwPos.y * sortScale);
            }
            GateArchSplit25D.Apply(_cachedIceCityGate.gameObject, sortScale);
        }

        Transform preserved = transform.Find("PreservedLandmarks");
        if (preserved != null)
        {
            Transform cL = preserved.Find("IceCity_Gate_Crystal_L");
            if (cL != null)
            {
                Vector2 pL = GridToLocal(SyncedIceCityGateGrid.x + 2.0f, SyncedIceCityGateGrid.y - 3.2f);
                cL.localPosition = new Vector3(pL.x, pL.y, 0f);
                if (cL.TryGetComponent(out SpriteRenderer srL)) srL.sortingOrder = -Mathf.RoundToInt(pL.y * sortScale);
            }
            Transform cR = preserved.Find("IceCity_Gate_Crystal_R");
            if (cR != null)
            {
                Vector2 pR = GridToLocal(SyncedIceCityGateGrid.x + 2.0f, SyncedIceCityGateGrid.y + 3.2f);
                cR.localPosition = new Vector3(pR.x, pR.y, 0f);
                if (cR.TryGetComponent(out SpriteRenderer srR)) srR.sortingOrder = -Mathf.RoundToInt(pR.y * sortScale);
            }
        }
    }

    private void EnsureGenerated()
    {
        SyncGateCoordinates();
        Transform gen = transform.Find(GeneratedContainerName);
        if (gen == null || gen.Find(LayoutVersionMarker) == null)
        {
            BuildIceForest();
        }
    }

    private void Awake()
    {
        EnsureGenerated();
        _cachedExitGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/Ice_Exit_Gate");
        _cachedChinaGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/IceForest_To_China_Gate");
        RelocatePreservedIceCityGate();
        EnsureBounds();
        EnsureIceForestEnemies();
    }

    private void EnsureIceForestEnemies()
    {
        DungeonEnemySpawner25D.SpawnDef[] defs =
        {
            new DungeonEnemySpawner25D.SpawnDef { objectName = "IceWolf_01", displayName = "Sói Băng", attackVerb = "cắn băng", sheetKey = "IceWolf", isBoss = false, gridPos = new Vector2(46.0f, 12.0f), scale = 0.62f, hp = 95, damage = 14, exp = 65, gold = 95, speed = 1.65f, patrolRad = 2.2f, aggroRad = 4.2f, leashRad = 7.5f, hitRad = 0.78f, hitCd = 1.35f, respawnMin = 22f, respawnMax = 0f },
            new DungeonEnemySpawner25D.SpawnDef { objectName = "IceWolf_02", displayName = "Sói Băng", attackVerb = "cắn băng", sheetKey = "IceWolf", isBoss = false, gridPos = new Vector2(49.0f, 15.0f), scale = 0.62f, hp = 95, damage = 14, exp = 65, gold = 95, speed = 1.65f, patrolRad = 2.2f, aggroRad = 4.2f, leashRad = 7.5f, hitRad = 0.78f, hitCd = 1.35f, respawnMin = 22f, respawnMax = 0f },
            new DungeonEnemySpawner25D.SpawnDef { objectName = "IceWolf_03", displayName = "Sói Băng", attackVerb = "cắn băng", sheetKey = "IceWolf", isBoss = false, gridPos = new Vector2(45.0f, 18.0f), scale = 0.62f, hp = 95, damage = 14, exp = 65, gold = 95, speed = 1.65f, patrolRad = 2.2f, aggroRad = 4.2f, leashRad = 7.5f, hitRad = 0.78f, hitCd = 1.35f, respawnMin = 22f, respawnMax = 0f },
            new DungeonEnemySpawner25D.SpawnDef { objectName = "IceWolf_04", displayName = "Sói Băng", attackVerb = "cắn băng", sheetKey = "IceWolf", isBoss = false, gridPos = new Vector2(51.0f, 21.0f), scale = 0.62f, hp = 95, damage = 14, exp = 65, gold = 95, speed = 1.65f, patrolRad = 2.2f, aggroRad = 4.2f, leashRad = 7.5f, hitRad = 0.78f, hitCd = 1.35f, respawnMin = 22f, respawnMax = 0f },
            new DungeonEnemySpawner25D.SpawnDef { objectName = "IceWolf_05", displayName = "Sói Băng", attackVerb = "cắn băng", sheetKey = "IceWolf", isBoss = false, gridPos = new Vector2(42.0f, 20.0f), scale = 0.62f, hp = 95, damage = 14, exp = 65, gold = 95, speed = 1.65f, patrolRad = 2.2f, aggroRad = 4.2f, leashRad = 7.5f, hitRad = 0.78f, hitCd = 1.35f, respawnMin = 22f, respawnMax = 0f },
            new DungeonEnemySpawner25D.SpawnDef { objectName = "IceGolem_01", displayName = "Golem Băng", attackVerb = "đập băng", sheetKey = "IceGolem", isBoss = false, gridPos = new Vector2(29.0f, 12.0f), scale = 0.78f, hp = 160, damage = 20, exp = 110, gold = 160, speed = 1.15f, patrolRad = 1.8f, aggroRad = 4.0f, leashRad = 7.0f, hitRad = 0.88f, hitCd = 1.65f, respawnMin = 28f, respawnMax = 0f },
            new DungeonEnemySpawner25D.SpawnDef { objectName = "IceGolem_02", displayName = "Golem Băng", attackVerb = "đập băng", sheetKey = "IceGolem", isBoss = false, gridPos = new Vector2(32.0f, 16.0f), scale = 0.78f, hp = 160, damage = 20, exp = 110, gold = 160, speed = 1.15f, patrolRad = 1.8f, aggroRad = 4.0f, leashRad = 7.0f, hitRad = 0.88f, hitCd = 1.65f, respawnMin = 28f, respawnMax = 0f },
            new DungeonEnemySpawner25D.SpawnDef { objectName = "IceGolem_03", displayName = "Golem Băng", attackVerb = "đập băng", sheetKey = "IceGolem", isBoss = false, gridPos = new Vector2(28.0f, 19.0f), scale = 0.78f, hp = 160, damage = 20, exp = 110, gold = 160, speed = 1.15f, patrolRad = 1.8f, aggroRad = 4.0f, leashRad = 7.0f, hitRad = 0.88f, hitCd = 1.65f, respawnMin = 28f, respawnMax = 0f },
            new DungeonEnemySpawner25D.SpawnDef { objectName = "IceGolem_04", displayName = "Golem Băng", attackVerb = "đập băng", sheetKey = "IceGolem", isBoss = false, gridPos = new Vector2(34.0f, 21.0f), scale = 0.78f, hp = 160, damage = 20, exp = 110, gold = 160, speed = 1.15f, patrolRad = 1.8f, aggroRad = 4.0f, leashRad = 7.0f, hitRad = 0.88f, hitCd = 1.65f, respawnMin = 28f, respawnMax = 0f },
            new DungeonEnemySpawner25D.SpawnDef { objectName = "FrostGiant_Boss", displayName = "Khổng Lồ Băng", attackVerb = "giáng búa băng", sheetKey = "FrostGiantBoss", isBoss = true, gridPos = new Vector2(38.0f, 18.5f), scale = 1.08f, hp = 920, damage = 36, exp = 680, gold = 1200, speed = 1.30f, patrolRad = 2.0f, aggroRad = 5.4f, leashRad = 10.0f, hitRad = 1.15f, hitCd = 1.70f, respawnMin = 180f, respawnMax = 300f },
        };
        DungeonEnemySpawner25D.EnsureEnemies(transform, "IceForestEnemies", GridToLocal, spriteMaterial, defs);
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

    public void BuildIceForest()
    {
        SyncGateCoordinates();
        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        if (groundSprites == null || groundSprites.Length == 0)
        {
            Debug.LogWarning("[FantasiaIceForestMap25D] Missing snow groundSprites.");
            return;
        }

        GameObject root = new GameObject(GeneratedContainerName);
        root.transform.SetParent(transform, false);
        new GameObject(LayoutVersionMarker).transform.SetParent(root.transform, false);
        Transform terrain = new GameObject("Terrain").transform;
        terrain.SetParent(root.transform, false);
        Transform props = new GameObject("StructuresAndFlora").transform;
        props.SetParent(root.transform, false);

        System.Random rng = new System.Random(seed);
        int cx = mapWidth / 2;

        // 1. Lay crisp 76x76 snowy meadows, frosted cobble trails & frozen glacial rivers
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int sx = Mathf.Max(0, sum - (mapHeight - 1));
            int ex = Mathf.Min(mapWidth - 1, sum);
            for (int gx = sx; gx <= ex; gx++)
            {
                int gy = sum - gx;
                Vector2 pos = GridToLocal(gx, gy);
                int order = -20000 + sum * 2;

                bool isSouthIceRiver = gy >= 52 && gy <= 55;
                bool isNorthIceRiver = gy >= 25 && gy <= 28;
                bool isWater = (isSouthIceRiver || isNorthIceRiver) && waterSprite != null;

                bool isMainRoad = Mathf.Abs(gx - cx) <= 2 && gy >= 12 && gy <= 70;
                bool isCrossMid = Mathf.Abs(gy - 40) <= 2 && gx >= 4 && gx <= 72;
                bool isWestLane = Mathf.Abs(gx - 20) <= 1 && gy >= 18 && gy <= 46;
                bool isEastLane = Mathf.Abs(gx - 56) <= 1 && gy >= 18 && gy <= 46;
                bool isChinaRoad = (Mathf.Abs(gx - 60) <= 2 && gy >= 4 && gy <= 22) ||
                                   (Mathf.Abs(gy - 21) <= 1 && gx >= 55 && gx <= 61);
                bool isSanctuary = Vector2.Distance(new Vector2(gx, gy), sanctuaryGrid) <= 9.5f;
                bool isCenterGlade = Vector2.Distance(new Vector2(gx, gy), new Vector2(cx, 40f)) <= 8.0f;
                bool isEntryPlaza = (Mathf.Abs(gx - cx) <= 6 && gy >= 62 && gy <= 70) ||
                                    (gx >= 64 && gx <= 72 && gy >= 36 && gy <= 44) ||
                                    (gx >= 4 && gx <= 12 && gy >= 36 && gy <= 44) ||
                                    (gx >= 56 && gx <= 64 && gy >= 4 && gy <= 12);

                Sprite tile;
                if (isWater)
                    tile = waterSprite;
                else if ((isMainRoad || isCrossMid || isWestLane || isEastLane || isChinaRoad ||
                          isSanctuary || isCenterGlade || isEntryPlaza) && pathSprite != null)
                    tile = pathSprite;
                else
                    tile = groundSprites[rng.Next(groundSprites.Length)];

                CreateSprite($"IT_{gx}_{gy}", terrain, tile, pos, 1f, order);
            }
        }

        // 2. Marble Ice Entry Gate on SE road (flipped to face SE/NW across crossroad back to Fantasia Forest)
        if (gateSprite != null)
        {
            Vector2 gPos = GridToLocal(entryGateGrid.x, entryGateGrid.y);
            GameObject gateGo = CreateSprite("Ice_Exit_Gate", props, gateSprite, gPos, 1.12f, -Mathf.RoundToInt(gPos.y * sortScale));
            if (gateGo != null && gateGo.TryGetComponent(out SpriteRenderer gateSr))
                gateSr.flipX = true;
            GateArchSplit25D.Apply(gateGo, sortScale);
        }

        // 2b. Imperial Paifang Gate on NE spur road (native SW/NE orientation leading to Trung Nguyên Cổ Đại)
        FantasiaChinaMap25D chinaRef = Object.FindAnyObjectByType<FantasiaChinaMap25D>(FindObjectsInactive.Include);
        Sprite resolvedChinaGate = chinaGateSprite != null
            ? chinaGateSprite
            : (chinaRef != null && chinaRef.GateSprite != null ? chinaRef.GateSprite : gateSprite);
        if (resolvedChinaGate != null)
        {
            Vector2 cgPos = GridToLocal(SyncedChinaGateGrid.x, SyncedChinaGateGrid.y);
            GameObject chinaGateGo = CreateSprite("IceForest_To_China_Gate", props, resolvedChinaGate, cgPos, 1.16f, -Mathf.RoundToInt(cgPos.y * sortScale));
            GateArchSplit25D.Apply(chinaGateGo, sortScale);
            _cachedChinaGate = chinaGateGo != null ? chinaGateGo.transform : null;

            Sprite resolvedChinaLantern = chinaRef != null && chinaRef.LanternSprite != null ? chinaRef.LanternSprite : lanternSprite;
            if (resolvedChinaLantern != null)
            {
                CreateDepthSorted("IceForest_China_Gate_Lantern_L", props, resolvedChinaLantern, GridToLocal(SyncedChinaGateGrid.x - 3.4f, SyncedChinaGateGrid.y + 2.0f), 0.70f);
                CreateDepthSorted("IceForest_China_Gate_Lantern_R", props, resolvedChinaLantern, GridToLocal(SyncedChinaGateGrid.x + 3.4f, SyncedChinaGateGrid.y + 2.0f), 0.70f);
            }
        }

        // 3. Frozen Arched Wooden Bridges spanning both glacial rivers (ground layer so players walk ON top!)
        if (bridgeSprite != null)
        {
            CreateSprite("Ice_Bridge_South", props, bridgeSprite, GridToLocal(cx, 53.5f), 1.24f, GateArchSplit25D.BridgeGroundOrder);
            CreateSprite("Ice_Bridge_North_W", props, bridgeSprite, GridToLocal(20f, 26.5f), 1.20f, GateArchSplit25D.BridgeGroundOrder);
            CreateSprite("Ice_Bridge_North_C", props, bridgeSprite, GridToLocal(cx, 26.5f), 1.24f, GateArchSplit25D.BridgeGroundOrder);
            CreateSprite("Ice_Bridge_North_E", props, bridgeSprite, GridToLocal(56f, 26.5f), 1.20f, GateArchSplit25D.BridgeGroundOrder);
        }

        // 4. Northern Glacier Crystal Sanctuary centerpiece
        if (crystalSprite != null)
        {
            CreateDepthSorted("Ice_Sanctuary_Core", props, crystalSprite, GridToLocal(sanctuaryGrid.x, sanctuaryGrid.y), 1.85f);
            Vector2[] ring =
            {
                new Vector2(cx - 5.5f, 12f), new Vector2(cx + 5.5f, 12f),
                new Vector2(cx - 6.8f, 17f), new Vector2(cx + 6.8f, 17f),
                new Vector2(cx - 7.5f, 38f), new Vector2(cx + 7.5f, 38f),
                new Vector2(14f, 36f), new Vector2(62f, 36f),
                new Vector2(16f, 60f), new Vector2(60f, 60f),
                new Vector2(28f, 66f), new Vector2(48f, 66f),
            };
            for (int i = 0; i < ring.Length; i++)
            {
                CreateDepthSorted($"Ice_Crystal_{i + 1}", props, crystalSprite, GridToLocal(ring[i].x, ring[i].y), 0.85f + (float)rng.NextDouble() * 0.30f);
            }
        }

        // 5. Cozy Snow-Blanketed Winter Cabins with glowing amber windows
        if (cabinSprite != null)
        {
            Vector2[] cabins =
            {
                new Vector2(14f, 44f), new Vector2(26f, 45f),
                new Vector2(50f, 45f), new Vector2(62f, 44f),
                new Vector2(22f, 18f), new Vector2(54f, 18f),
            };
            for (int i = 0; i < cabins.Length; i++)
            {
                CreateDepthSorted($"Ice_Cabin_{i + 1}", props, cabinSprite, GridToLocal(cabins[i].x, cabins[i].y), 0.96f);
            }
        }

        // 6. Glowing Frost-Cyan Lanterns along the main snow avenue & bridges
        if (lanternSprite != null)
        {
            float[] lanYs = { 65.5f, 59.5f, 53.5f, 47.5f, 41.5f, 34.5f, 26.5f, 20.5f, 16.5f };
            for (int i = 0; i < lanYs.Length; i++)
            {
                CreateDepthSorted($"Ice_Lantern_L_{i}", props, lanternSprite, GridToLocal(cx - 3.4f, lanYs[i]), 0.68f);
                CreateDepthSorted($"Ice_Lantern_R_{i}", props, lanternSprite, GridToLocal(cx + 3.4f, lanYs[i]), 0.68f);
            }
        }

        // 7. Dense White Snow Trees, Silver Frost Bamboo & Crisp White Frost Grass / Bushes!
        for (int gx = 1; gx < mapWidth - 1; gx++)
        {
            for (int gy = 1; gy < mapHeight - 1; gy++)
            {
                bool outerRing = gx <= 5 || gy <= 5 || gx >= mapWidth - 6 || gy >= mapHeight - 6;
                bool isRiver = (gy >= 51 && gy <= 56) || (gy >= 24 && gy <= 29);
                bool onRoad = (Mathf.Abs(gx - cx) <= 4.5f && gy >= 10 && gy <= 71) ||
                              (Mathf.Abs(gy - 40) <= 3.5f && gx >= 3 && gx <= 74) ||
                              (Mathf.Abs(gx - 20) <= 2.5f && gy >= 16 && gy <= 47) ||
                              (Mathf.Abs(gx - 56) <= 2.5f && gy >= 16 && gy <= 47) ||
                              (Mathf.Abs(gx - 60) <= 3.5f && gy >= 3 && gy <= 23) ||
                              (Mathf.Abs(gy - 21) <= 2.5f && gx >= 54 && gx <= 62);
                bool inDistrict = Vector2.Distance(new Vector2(gx, gy), sanctuaryGrid) <= 10.5f ||
                                  Vector2.Distance(new Vector2(gx, gy), new Vector2(cx, 40f)) <= 8.8f ||
                                  (Mathf.Abs(gx - cx) <= 7.5f && gy >= 61 && gy <= 71) ||
                                  Vector2.Distance(new Vector2(gx, gy), entryGateGrid) <= 5.5f ||
                                  Vector2.Distance(new Vector2(gx, gy), SyncedIceCityGateGrid) <= 5.5f ||
                                  Vector2.Distance(new Vector2(gx, gy), SyncedChinaGateGrid) <= 5.5f ||
                                  Vector2.Distance(new Vector2(gx, gy), new Vector2(14f, 44f)) <= 4.0f ||
                                  Vector2.Distance(new Vector2(gx, gy), new Vector2(26f, 45f)) <= 4.0f ||
                                  Vector2.Distance(new Vector2(gx, gy), new Vector2(50f, 45f)) <= 4.0f ||
                                  Vector2.Distance(new Vector2(gx, gy), new Vector2(62f, 44f)) <= 4.0f ||
                                  Vector2.Distance(new Vector2(gx, gy), new Vector2(22f, 18f)) <= 4.0f ||
                                  Vector2.Distance(new Vector2(gx, gy), new Vector2(54f, 18f)) <= 4.0f;
                if (isRiver || onRoad || inDistrict) continue;

                int roll = rng.Next(100);
                Vector2 pos = GridToLocal(gx + (float)(rng.NextDouble() - 0.5f) * 0.38f, gy + (float)(rng.NextDouble() - 0.5f) * 0.28f);

                if (treeSprites != null && treeSprites.Length > 0 && (outerRing ? roll < 78 : roll < 26))
                {
                    int tIdx;
                    if ((gx < 18 || gx > 58) && treeSprites.Length > 3 && rng.Next(100) < 42)
                        tIdx = 3; // Silver-white frost bamboo groves along outer wings
                    else
                        tIdx = rng.Next(treeSprites.Length);
                    CreateDepthSorted($"WhiteTree_{gx}_{gy}", props, treeSprites[tIdx], pos, 0.80f + (float)rng.NextDouble() * 0.32f);
                }
                else if (decorSprites != null && decorSprites.Length > 0 && roll >= 26 && roll < 70)
                {
                    CreateDepthSorted($"WhiteGrass_{gx}_{gy}", props, decorSprites[rng.Next(decorSprites.Length)], pos, 0.62f + (float)rng.NextDouble() * 0.30f);
                }
            }
        }

        _boundsBuilt = false;
        EnsureBounds();
        EnsureIceForestEnemies();
    }

    private void EnsureBounds()
    {
        if (_boundsBuilt) return;
        _blockedRects.Clear();
        // Sanctuary crystal core pedestal
        _blockedRects.Add(new Rect(sanctuaryGrid.x - 1.8f, sanctuaryGrid.y - 1.4f, 3.6f, 2.8f));
        // South glacial river banks (open across center bridge cx +/- 2.6)
        _blockedRects.Add(new Rect(0f, 52.2f, 35.4f, 3.0f));
        _blockedRects.Add(new Rect(40.6f, 52.2f, 36.0f, 3.0f));
        // North glacial river banks (open across 3 bridges: x=20, x=38, x=56)
        _blockedRects.Add(new Rect(0f, 25.2f, 17.6f, 3.0f));
        _blockedRects.Add(new Rect(22.4f, 25.2f, 13.0f, 3.0f));
        _blockedRects.Add(new Rect(40.6f, 25.2f, 13.0f, 3.0f));
        _blockedRects.Add(new Rect(58.4f, 25.2f, 18.0f, 3.0f));
        // 6 Winter Cabins footprint colliders
        Vector2[] cabins =
        {
            new Vector2(14f, 44f), new Vector2(26f, 45f),
            new Vector2(50f, 45f), new Vector2(62f, 44f),
            new Vector2(22f, 18f), new Vector2(54f, 18f),
        };
        for (int i = 0; i < cabins.Length; i++)
            _blockedRects.Add(new Rect(cabins[i].x - 2.30f, cabins[i].y - 2.30f, 3.00f, 3.15f));
        _boundsBuilt = true;
    }

    public bool IsWalkableLocal(Vector2 localPos)
    {
        EnsureBounds();
        Vector2 g = LocalToGrid(localPos);
        if (g.x < 4.0f || g.x > mapWidth - 4.0f || g.y < 4.0f || g.y > mapHeight - 4.0f)
            return false;
        for (int i = 0; i < _blockedRects.Count; i++)
        {
            if (_blockedRects[i].Contains(g)) return false;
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

    private GameObject CreateSprite(string n, Transform p, Sprite s, Vector2 pos, float sc, int order)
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
        return go;
    }

    private void CreateDepthSorted(string n, Transform p, Sprite s, Vector2 pos, float sc)
    {
        CreateSprite(n, p, s, pos, sc, -Mathf.RoundToInt(pos.y * sortScale));
    }
}
