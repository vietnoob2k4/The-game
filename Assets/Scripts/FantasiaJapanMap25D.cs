using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds a creative 56x56 isometric Cherry-Blossom Japanese Sanctuary ("Xứ Hoa Anh Đào" / Sakura Japan):
/// - Soft sakura-blush grass & fallen-petal lawns across the entire realm
/// - Cerulean koi pond moat crossed by an arched vermilion Taikobashi drum bridge
/// - Ceremonial vermilion Torii gate avenue ascending from the south-west entry gate to the grand pagoda shrine
/// - Traditional Machiya wooden tea houses, market stalls, stone Tsukubai water basin, and glowing Toro lanterns
/// - Dense sakura oak, willow, pine, and pastel cherry-blossom bamboo groves
/// - Live Torii Exit position lookup so user-moved gates remain synced automatically.
/// </summary>
[DisallowMultipleComponent]
public class FantasiaJapanMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Map Size")]
    [SerializeField, Min(28)] private int mapWidth = 56;
    [SerializeField, Min(28)] private int mapHeight = 56;
    [SerializeField] private int seed = 20260417;

    [Header("Tile Spacing (2:1 Isometric)")]
    [SerializeField] private float tileStepX = 0.94f;
    [SerializeField] private float tileStepY = 0.47f;
    [SerializeField] private float sortScale = 100f;

    [Header("Sakura Ground & Water")]
    [SerializeField] private Material spriteMaterial;
    [SerializeField] private Sprite[] groundSprites;
    [SerializeField] private Sprite pathSprite;
    [SerializeField] private Sprite waterSprite;

    [Header("Sakura Flora")]
    [SerializeField] private Sprite[] treeSprites;
    [SerializeField] private Sprite[] decorSprites;

    [Header("Japanese Architecture")]
    [SerializeField] private Sprite toriiGateSprite;
    [SerializeField] private Sprite shrineSprite;
    [SerializeField] private Sprite houseSprite;
    [SerializeField] private Sprite stallSprite;
    [SerializeField] private Sprite basinSprite;
    [SerializeField] private Sprite lanternSprite;
    [SerializeField] private Sprite bridgeSprite;

    [Header("Key Grid Coordinates")]
    [SerializeField] private Vector2 entryToriiGrid = new Vector2(28f, 48.5f);
    [SerializeField] private Vector2 spawnGrid = new Vector2(28f, 45.2f);
    [SerializeField] private Vector2 shrineGrid = new Vector2(28f, 11.5f);

    private const string GeneratedContainerName = "GeneratedJapan";
    private Transform _cachedExitTorii;
    private Transform _cachedNinjaGate;
    private Transform _cachedMikoGate;
    private readonly List<Rect> _blockedRects = new List<Rect>();
    private bool _boundsBuilt;

    public Vector2 SpawnLocalPosition => GridToLocal(spawnGrid.x, spawnGrid.y);

    public Vector2 NinjaGateLocalPosition
    {
        get
        {
            if (_cachedNinjaGate == null)
                _cachedNinjaGate = transform.Find("PreservedLandmarks/Japan_To_Ninja_Gate")
                    ?? transform.Find(GeneratedContainerName + "/StructuresAndFlora/Japan_To_Ninja_Gate");
            if (_cachedNinjaGate != null)
                return new Vector2(_cachedNinjaGate.localPosition.x, _cachedNinjaGate.localPosition.y);
            return GridToLocal(49.5f, 12.5f);
        }
    }

    public Vector2 NinjaExitSpawnLocalPosition => NinjaGateLocalPosition + new Vector2(-1.15f, -0.95f);

    public Vector2 MikoGateLocalPosition
    {
        get
        {
            if (_cachedMikoGate == null)
                _cachedMikoGate = transform.Find("PreservedLandmarks/Japan_To_Miko_Gate")
                    ?? transform.Find(GeneratedContainerName + "/StructuresAndFlora/Japan_To_Miko_Gate");
            if (_cachedMikoGate != null)
                return new Vector2(_cachedMikoGate.localPosition.x, _cachedMikoGate.localPosition.y);
            return GridToLocal(4.5f, 20.5f);
        }
    }

    public Vector2 MikoExitSpawnLocalPosition => MikoGateLocalPosition + new Vector2(1.20f, -0.82f);

    public Vector2 ExitToriiLocalPosition
    {
        get
        {
            if (_cachedExitTorii == null)
                _cachedExitTorii = transform.Find(GeneratedContainerName + "/StructuresAndFlora/Japan_Entry_Torii");
            if (_cachedExitTorii != null)
                return new Vector2(_cachedExitTorii.localPosition.x, _cachedExitTorii.localPosition.y);
            return GridToLocal(entryToriiGrid.x, entryToriiGrid.y);
        }
    }

    public Vector2 ShrineApproachLocalPosition => GridToLocal(shrineGrid.x, shrineGrid.y + 4.8f);
    public Vector2 ShrineDoorLocalPosition => GridToLocal(shrineGrid.x, shrineGrid.y + 2.3f);
    public Vector2 ShrineExitSpawnLocalPosition => GridToLocal(shrineGrid.x, shrineGrid.y + 5.1f);

    private void EnsureGenerated()
    {
        if (transform.Find(GeneratedContainerName) == null)
        {
            BuildJapanMap();
        }
    }

    private void Awake()
    {
        EnsureGenerated();
        _cachedExitTorii = transform.Find(GeneratedContainerName + "/StructuresAndFlora/Japan_Entry_Torii");
        _cachedNinjaGate = transform.Find("PreservedLandmarks/Japan_To_Ninja_Gate")
            ?? transform.Find(GeneratedContainerName + "/StructuresAndFlora/Japan_To_Ninja_Gate");
        if (_cachedNinjaGate != null) GateArchSplit25D.Apply(_cachedNinjaGate.gameObject, sortScale);
        _cachedMikoGate = transform.Find("PreservedLandmarks/Japan_To_Miko_Gate")
            ?? transform.Find(GeneratedContainerName + "/StructuresAndFlora/Japan_To_Miko_Gate");
        if (_cachedMikoGate != null) GateArchSplit25D.Apply(_cachedMikoGate.gameObject, sortScale);
        EnsureBounds();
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

    public void BuildJapanMap()
    {
        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        if (groundSprites == null || groundSprites.Length == 0)
        {
            Debug.LogWarning("[FantasiaJapanMap25D] Missing sakura groundSprites.");
            return;
        }

        GameObject root = new GameObject(GeneratedContainerName);
        root.transform.SetParent(transform, false);

        Transform terrain = new GameObject("Terrain").transform;
        terrain.SetParent(root.transform, false);

        Transform props = new GameObject("StructuresAndFlora").transform;
        props.SetParent(root.transform, false);

        System.Random rng = new System.Random(seed);
        int cx = mapWidth / 2;

        // 1. Lay dreamy sakura-blush grass, stone approach avenue & tranquil koi pond ring!
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int sx = Mathf.Max(0, sum - (mapHeight - 1));
            int ex = Mathf.Min(mapWidth - 1, sum);
            for (int gx = sx; gx <= ex; gx++)
            {
                int gy = sum - gx;
                Vector2 pos = GridToLocal(gx, gy);
                int order = -20000 + sum * 2;

                // Winding cerulean koi pond across mid-south (gy 31..35, continuous under bridge!) & quiet side lotus pools
                bool isMainRiver = gy >= 31 && gy <= 35;
                bool isWestPool = Vector2.Distance(new Vector2(gx, gy), new Vector2(14f, 20f)) <= 4.1f;
                bool isEastPool = Vector2.Distance(new Vector2(gx, gy), new Vector2(42f, 20f)) <= 4.1f;
                bool isWater = (isMainRiver || isWestPool || isEastPool) && waterSprite != null;

                // Stone pilgrimage avenue (Senbon Torii path) straight north from entry to shrine!
                bool isGrandAvenue = Mathf.Abs(gx - cx) <= 2 && gy >= 12 && gy <= 50;
                bool isShrinePlaza = Mathf.Abs(gx - cx) <= 6 && gy >= 9 && gy <= 19;
                bool isTeaVillageX = Mathf.Abs(gy - 24) <= 1 && gx >= 14 && gx <= 42;
                bool isNinjaTrail = (gx >= 41 && gx <= 50 && gy >= 11 && gy <= 14) ||
                                    (gx >= 42 && gx <= 44 && gy >= 12 && gy <= 24);
                bool isMikoTrail = (gx >= 4 && gx <= 11 && gy >= 19 && gy <= 22) ||
                                   (gx >= 9 && gx <= 16 && gy >= 21 && gy <= 26);
                bool isVillagePlazaW = Vector2.Distance(new Vector2(gx, gy), new Vector2(16f, 26f)) <= 3.6f;
                bool isVillagePlazaE = Vector2.Distance(new Vector2(gx, gy), new Vector2(40f, 26f)) <= 3.6f;

                Sprite tile;
                if (isWater)
                {
                    tile = waterSprite;
                }
                else if ((isGrandAvenue || isShrinePlaza || isTeaVillageX || isNinjaTrail || isMikoTrail || isVillagePlazaW || isVillagePlazaE) && pathSprite != null)
                {
                    tile = pathSprite;
                }
                else
                {
                    tile = groundSprites[rng.Next(groundSprites.Length)];
                }

                CreateSprite($"JT_{gx}_{gy}", terrain, tile, pos, 1f, order);
            }
        }

        // 2. Grand 3-Tier Vermilion Pagoda Shrine crowning the northern terrace
        if (shrineSprite != null)
        {
            CreateDepthSorted("Japan_Grand_Shrine", props, shrineSprite, GridToLocal(shrineGrid.x, shrineGrid.y), 1.15f);
        }

        // 3. Entry Torii Gate (returns to Fantasia Forest) + Ceremonial Senbon Torii Avenue!
        if (toriiGateSprite != null)
        {
            GameObject entryTorii = CreateSprite("Japan_Entry_Torii", props, toriiGateSprite, GridToLocal(entryToriiGrid.x, entryToriiGrid.y), 1.05f, 0);
            GateArchSplit25D.Apply(entryTorii, sortScale);
            float[] avenueYs = { 41.5f, 38.0f, 27.5f, 22.5f, 18.2f };
            for (int i = 0; i < avenueYs.Length; i++)
            {
                GameObject toriiGo = CreateSprite($"Japan_Torii_{i + 1}", props, toriiGateSprite, GridToLocal(cx, avenueYs[i]), 0.96f, 0);
                GateArchSplit25D.Apply(toriiGo, sortScale);
            }
        }

        // 4. Curved Vermilion Drum Bridge crossing the koi pond (ground layer so players walk ON top!)
        if (bridgeSprite != null)
        {
            CreateSprite("Japan_Koi_Bridge", props, bridgeSprite, GridToLocal(cx, 33.0f), 1.24f, GateArchSplit25D.BridgeGroundOrder);
        }

        // 5. Traditional Japanese Machiya Tea Houses (west & east sakura districts)
        if (houseSprite != null)
        {
            Vector2[] houses =
            {
                new Vector2(14.5f, 27.5f), new Vector2(19.0f, 28.0f),
                new Vector2(37.5f, 28.0f), new Vector2(42.0f, 27.5f),
                new Vector2(16.0f, 41.0f), new Vector2(40.0f, 41.0f)
            };
            for (int i = 0; i < houses.Length; i++)
            {
                CreateDepthSorted($"Japan_House_{i + 1}", props, houseSprite, GridToLocal(houses[i].x, houses[i].y), 0.96f);
            }
        }

        // 6. Festival Tea & Dango Market Stalls along the avenue
        if (stallSprite != null)
        {
            Vector2[] stalls =
            {
                new Vector2(22.5f, 43.0f), new Vector2(33.5f, 43.0f),
                new Vector2(22.0f, 25.0f), new Vector2(34.0f, 25.0f)
            };
            for (int i = 0; i < stalls.Length; i++)
            {
                CreateDepthSorted($"Japan_Stall_{i + 1}", props, stallSprite, GridToLocal(stalls[i].x, stalls[i].y), 0.86f);
            }
        }

        // 7. Tsukubai Stone Water Basin flanking the shrine plaza
        if (basinSprite != null)
        {
            CreateDepthSorted("Japan_Basin_W", props, basinSprite, GridToLocal(23.5f, 15.8f), 0.78f);
            CreateDepthSorted("Japan_Basin_E", props, basinSprite, GridToLocal(32.5f, 15.8f), 0.78f);
        }

        // 8. Glowing Stone Toro Lanterns lining the entire pilgrimage avenue & pond banks
        if (lanternSprite != null)
        {
            float[] lanYs = { 46.5f, 43.0f, 39.2f, 36.2f, 29.8f, 25.8f, 20.5f, 16.5f, 13.5f };
            for (int i = 0; i < lanYs.Length; i++)
            {
                CreateDepthSorted($"Japan_Lantern_L_{i}", props, lanternSprite, GridToLocal(cx - 3.2f, lanYs[i]), 0.62f);
                CreateDepthSorted($"Japan_Lantern_R_{i}", props, lanternSprite, GridToLocal(cx + 3.2f, lanYs[i]), 0.62f);
            }
        }

        // 9. Dense Cherry-Blossom Trees, Pastel Sakura Bamboo Groves & Pink Shrubs/Flowers!
        for (int gx = 1; gx < mapWidth - 1; gx++)
        {
            for (int gy = 1; gy < mapHeight - 1; gy++)
            {
                bool outerRing = gx <= 4 || gy <= 4 || gx >= mapWidth - 5 || gy >= mapHeight - 5;
                bool isMainRiver = gy >= 30 && gy <= 36;
                bool isPools = Vector2.Distance(new Vector2(gx, gy), new Vector2(14f, 20f)) <= 5.2f ||
                               Vector2.Distance(new Vector2(gx, gy), new Vector2(42f, 20f)) <= 5.2f;
                bool onAvenue = Mathf.Abs(gx - cx) <= 4.5f && gy >= 10 && gy <= 52;
                bool onNinjaPath = (gx >= 41 && gx <= 53 && gy >= 9 && gy <= 16) ||
                                   (gx >= 41 && gx <= 46 && gy >= 12 && gy <= 25);
                bool onMikoPath = (gx >= 2 && gx <= 11 && gy >= 17 && gy <= 24) ||
                                  (gx >= 8 && gx <= 16 && gy >= 21 && gy <= 26);
                bool nearShrine = Mathf.Abs(gx - cx) <= 7.5f && gy >= 7 && gy <= 19;
                bool nearVillage = Vector2.Distance(new Vector2(gx, gy), new Vector2(16.5f, 27.5f)) <= 5.2f ||
                                   Vector2.Distance(new Vector2(gx, gy), new Vector2(39.5f, 27.5f)) <= 5.2f ||
                                   Vector2.Distance(new Vector2(gx, gy), new Vector2(16f, 41f)) <= 3.6f ||
                                   Vector2.Distance(new Vector2(gx, gy), new Vector2(40f, 41f)) <= 3.6f;

                if (isMainRiver || isPools || onAvenue || onNinjaPath || onMikoPath || nearShrine || nearVillage) continue;

                int roll = rng.Next(100);
                Vector2 pos = GridToLocal(gx + (float)(rng.NextDouble() - 0.5f) * 0.35f, gy + (float)(rng.NextDouble() - 0.5f) * 0.25f);

                if (treeSprites != null && treeSprites.Length > 0 && (outerRing ? roll < 76 : roll < 22))
                {
                    // Concentrate pastel pink sakura bamboo groves along the north-west and north-east flanks!
                    int tIdx;
                    if ((gx < 18 || gx > 38) && gy < 24 && treeSprites.Length > 3 && rng.Next(100) < 55)
                        tIdx = 3; // Sakura Bamboo
                    else
                        tIdx = rng.Next(treeSprites.Length);

                    CreateDepthSorted($"SakuraTree_{gx}_{gy}", props, treeSprites[tIdx], pos, 0.78f + (float)rng.NextDouble() * 0.30f);
                }
                else if (decorSprites != null && decorSprites.Length > 0 && roll >= 22 && roll < 62)
                {
                    int dIdx = rng.Next(decorSprites.Length);
                    CreateDepthSorted($"SakuraDecor_{gx}_{gy}", props, decorSprites[dIdx], pos, 0.56f + (float)rng.NextDouble() * 0.28f);
                }
            }
        }

        _boundsBuilt = false;
        EnsureBounds();
    }

    private void EnsureBounds()
    {
        if (_boundsBuilt) return;
        _blockedRects.Clear();
        // Shrine foundation footprint (bottom-pivot isometric foundation)
        _blockedRects.Add(new Rect(shrineGrid.x - 4.35f, shrineGrid.y - 4.35f, 5.25f, 5.75f));
        // Pond banks (except bridge deck crossing cx +/- 2.4)
        _blockedRects.Add(new Rect(0f, 31.2f, 25.4f, 3.6f));
        _blockedRects.Add(new Rect(30.6f, 31.2f, 25.4f, 3.6f));
        // 6 Traditional Machiya Tea Houses footprint colliders
        Vector2[] houses =
        {
            new Vector2(14.5f, 27.5f), new Vector2(19.0f, 28.0f),
            new Vector2(37.5f, 28.0f), new Vector2(42.0f, 27.5f),
            new Vector2(16.0f, 41.0f), new Vector2(40.0f, 41.0f)
        };
        for (int i = 0; i < houses.Length; i++)
            _blockedRects.Add(new Rect(houses[i].x - 2.40f, houses[i].y - 2.40f, 2.95f, 3.15f));
        // 4 Festival Tea & Dango Market Stalls footprint colliders
        Vector2[] stalls =
        {
            new Vector2(22.5f, 43.0f), new Vector2(33.5f, 43.0f),
            new Vector2(22.0f, 25.0f), new Vector2(34.0f, 25.0f)
        };
        for (int i = 0; i < stalls.Length; i++)
            _blockedRects.Add(new Rect(stalls[i].x - 1.50f, stalls[i].y - 1.50f, 2.50f, 1.85f));
        _boundsBuilt = true;
    }

    public bool IsWalkableLocal(Vector2 localPos)
    {
        EnsureBounds();
        Vector2 g = LocalToGrid(localPos);
        if (g.x < 3.5f || g.x > mapWidth - 3.5f || g.y < 3.5f || g.y > mapHeight - 3.5f)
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
