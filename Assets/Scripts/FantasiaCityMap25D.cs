using UnityEngine;

/// <summary>
/// Builds a sprawling open 52x52 isometric Grand Fantasy Capital City ("Kinh thành Fantasia")
/// beyond the eastern end of the golden wheat fields. Features a towering Royal Castle Citadel,
/// Grand Marble Plaza Fountain, fortified City Gatehouse Arch, broad cobblestone avenues,
/// 3-story townhouses/shops, market stalls, inns, royal gardens, trees, and flowerbeds.
/// </summary>
[DisallowMultipleComponent]
public class FantasiaCityMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("City Grid Size")]
    [SerializeField, Min(24)] private int mapWidth = 52;
    [SerializeField, Min(24)] private int mapHeight = 52;
    [SerializeField] private int seed = 7772026;

    [Header("Tile Spacing (2:1 Isometric)")]
    [SerializeField] private float tileStepX = 0.94f;
    [SerializeField] private float tileStepY = 0.47f;
    [SerializeField] private float sortScale = 100f;

    [Header("Sprites")]
    [SerializeField] private Material spriteMaterial;
    [SerializeField] private Sprite grassSprite;
    [SerializeField] private Sprite grassAltSprite;
    [SerializeField] private Sprite cobbleSprite;
    [SerializeField] private Sprite plazaMarbleSprite;
    [SerializeField] private Sprite dirtPathSprite;
    [SerializeField] private Sprite lampSprite;
    [SerializeField] private Sprite benchSprite;
    [SerializeField] private Sprite urnSprite;
    [SerializeField] private Sprite castleSprite;
    [SerializeField] private Sprite fountainSprite;
    [SerializeField] private Sprite gateSprite;
    [SerializeField] private Sprite townhouseSprite;
    [SerializeField] private Sprite innSprite;
    [SerializeField] private Sprite stallSprite;
    [SerializeField] private Sprite[] treeSprites;
    [SerializeField] private Sprite[] flowerSprites;

    [Header("Spawn & Gate (Grid Coords)")]
    [SerializeField] private Vector2Int gateGrid = new Vector2Int(7, 26);
    [SerializeField] private Vector2Int spawnGrid = new Vector2Int(10, 26);

    private const string GeneratedContainerName = "GeneratedCity";

    private Transform _cachedWestGate;
    private Transform _cachedArenaGate;
    private Transform _cachedCastle;
    private Transform _cachedPrison;
    private readonly System.Collections.Generic.List<Rect> _blockedRects = new System.Collections.Generic.List<Rect>();
    private bool _boundsBuilt;

    private void EnsureGenerated()
    {
        if (transform.Find(GeneratedContainerName) == null)
        {
            BuildCity();
        }
    }

    private void Awake()
    {
        EnsureGenerated();
        RefreshLiveGates(true);
    }

    public void RefreshLiveGates(bool syncVisuals = true)
    {
        _cachedWestGate = transform.Find(GeneratedContainerName + "/BuildingsAndDecor/City_West_Gate");
        _cachedArenaGate = transform.Find("PreservedLandmarks/City_To_Arena_Gate")
            ?? transform.Find(GeneratedContainerName + "/BuildingsAndDecor/City_To_Arena_Gate");
        _cachedCastle = transform.Find(GeneratedContainerName + "/BuildingsAndDecor/City_Royal_Castle");
        _cachedPrison = transform.Find(GeneratedContainerName + "/BuildingsAndDecor/City_Royal_Prison");
        if (syncVisuals)
        {
            SyncGateSort(_cachedWestGate, true);
            SyncGateSort(_cachedArenaGate, true);
            SyncGateSort(_cachedCastle, false);
            SyncGateSort(_cachedPrison, false);
        }
    }

    private void SyncGateSort(Transform t, bool splitArch)
    {
        if (t == null) return;
        Vector3 lp = t.localPosition;
        if (Mathf.Abs(lp.z) > 0.0001f) { lp.z = 0f; t.localPosition = lp; }
        SpriteRenderer sr = t.GetComponent<SpriteRenderer>();
        if (sr != null) sr.sortingOrder = -Mathf.RoundToInt(lp.y * sortScale);
        if (splitArch) GateArchSplit25D.Apply(t.gameObject, sortScale);
    }

    public Vector2 SpawnLocalPosition
    {
        get
        {
            if (_cachedWestGate == null)
                _cachedWestGate = transform.Find(GeneratedContainerName + "/BuildingsAndDecor/City_West_Gate");
            if (_cachedWestGate != null)
            {
                Vector2 gate = new Vector2(_cachedWestGate.localPosition.x, _cachedWestGate.localPosition.y);
                Vector2 toCenter = CenterLocalPosition - gate;
                Vector2 dir = toCenter.sqrMagnitude > 0.001f ? toCenter.normalized : Vector2.right;
                return gate + dir * 2.15f;
            }
            return GridToLocal(spawnGrid.x, spawnGrid.y);
        }
    }

    public Vector2 ExitGateLocalPosition
    {
        get
        {
            if (_cachedWestGate == null)
                _cachedWestGate = transform.Find(GeneratedContainerName + "/BuildingsAndDecor/City_West_Gate");
            if (_cachedWestGate != null)
                return new Vector2(_cachedWestGate.localPosition.x, _cachedWestGate.localPosition.y);
            return GridToLocal(gateGrid.x + 0.5f, gateGrid.y);
        }
    }

    public Vector2 ArenaGateLocalPosition
    {
        get
        {
            if (_cachedArenaGate == null)
                _cachedArenaGate = transform.Find("PreservedLandmarks/City_To_Arena_Gate")
                    ?? transform.Find(GeneratedContainerName + "/BuildingsAndDecor/City_To_Arena_Gate");
            if (_cachedArenaGate != null)
                return new Vector2(_cachedArenaGate.localPosition.x, _cachedArenaGate.localPosition.y);
            return GridToLocal(45.5f, 26.0f);
        }
    }

    public Vector2 ArenaExitSpawnLocalPosition
    {
        get
        {
            if (_cachedArenaGate == null)
                _cachedArenaGate = transform.Find("PreservedLandmarks/City_To_Arena_Gate")
                    ?? transform.Find(GeneratedContainerName + "/BuildingsAndDecor/City_To_Arena_Gate");
            if (_cachedArenaGate != null)
            {
                Vector2 gate = new Vector2(_cachedArenaGate.localPosition.x, _cachedArenaGate.localPosition.y);
                Vector2 toCenter = CenterLocalPosition - gate;
                Vector2 dir = toCenter.sqrMagnitude > 0.001f ? toCenter.normalized : Vector2.left;
                return gate + dir * 2.15f;
            }
            return GridToLocal(42.5f, 26.0f);
        }
    }

    /// <summary>
    /// Live local position of the Royal Castle portcullis archway (faces SW on flipped city_castle_00.png).
    /// Pivot of city_castle_00.png (464x520, PPU=100) is (0.5, 0.14); archway threshold center is px (141, 430).
    /// </summary>
    public Vector2 CastleDoorLocalPosition
    {
        get
        {
            if (_cachedCastle == null)
                _cachedCastle = transform.Find(GeneratedContainerName + "/BuildingsAndDecor/City_Royal_Castle");
            if (_cachedCastle != null)
            {
                Vector2 basePos = new Vector2(_cachedCastle.localPosition.x, _cachedCastle.localPosition.y);
                float sx = Mathf.Abs(_cachedCastle.localScale.x);
                float sy = Mathf.Abs(_cachedCastle.localScale.y);
                return basePos + new Vector2(-0.91f * sx, 0.172f * sy);
            }
            return GridToLocal(mapWidth * 0.5f, 9.0f) + new Vector2(-0.91f * 1.38f, 0.172f * 1.38f);
        }
    }

    public Vector2 CastleExitSpawnLocalPosition
    {
        get
        {
            return CastleDoorLocalPosition + new Vector2(-0.894f, -0.447f) * 1.45f;
        }
    }

    /// <summary>
    /// Live local position of the City Prison iron portcullis door (NE corner grid 42.5, 10.5, faces SW).
    /// Pivot of prison_exterior.png (360x470, PPU=100) is (0.5, 0.14); door center is px (114, 386) => (-0.66, 0.182).
    /// </summary>
    public Vector2 PrisonDoorLocalPosition
    {
        get
        {
            if (_cachedPrison == null)
                _cachedPrison = transform.Find(GeneratedContainerName + "/BuildingsAndDecor/City_Royal_Prison");
            if (_cachedPrison != null)
            {
                Vector2 basePos = new Vector2(_cachedPrison.localPosition.x, _cachedPrison.localPosition.y);
                float sx = Mathf.Abs(_cachedPrison.localScale.x);
                float sy = Mathf.Abs(_cachedPrison.localScale.y);
                return basePos + new Vector2(-0.66f * sx, 0.182f * sy);
            }
            return GridToLocal(42.5f, 10.5f) + new Vector2(-0.66f * 1.18f, 0.182f * 1.18f);
        }
    }

    public Vector2 PrisonExitSpawnLocalPosition
    {
        get
        {
            return PrisonDoorLocalPosition + new Vector2(-0.894f, -0.447f) * 1.50f;
        }
    }

    public Vector2 CenterLocalPosition => GridToLocal(mapWidth * 0.5f, mapHeight * 0.5f);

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

    private void EnsureBounds()
    {
        if (_boundsBuilt) return;
        _blockedRects.Clear();
        float cx = mapWidth * 0.5f;
        float cy = mapHeight * 0.5f;

        // Royal Castle footprint split around the SW portcullis archway so players can walk right to the door!
        _blockedRects.Add(new Rect(cx - 5.0f, 4.5f, 2.3f, 5.1f)); // Left (NW) corner tower & wall
        _blockedRects.Add(new Rect(cx - 1.0f, 4.5f, 3.2f, 5.8f)); // Front corner tower & right keep wing
        _blockedRects.Add(new Rect(cx - 2.7f, 4.5f, 1.7f, 3.8f)); // Back keep behind SW archway
        // City Prison fortress at NE corner (grid 42.5, 10.5) — leave SW doorway yard clear!
        _blockedRects.Add(new Rect(39.6f, 6.4f, 5.6f, 4.2f));
        // Grand Marble Plaza Fountain basin
        _blockedRects.Add(new Rect(cx - 1.9f, cy - 1.5f, 3.8f, 3.0f));
        // 10 Grand Townhouses footprint colliders
        Vector2[] townhouses =
        {
            new Vector2(cx - 7.5f, cy - 6.5f), new Vector2(cx - 12.5f, cy - 6.5f),
            new Vector2(cx + 7.5f, cy - 6.5f), new Vector2(cx + 12.5f, cy - 6.5f),
            new Vector2(cx - 7.5f, cy + 7.5f), new Vector2(cx - 12.5f, cy + 7.5f),
            new Vector2(cx + 7.5f, cy + 7.5f), new Vector2(cx + 12.5f, cy + 7.5f),
            new Vector2(cx - 7.5f, 13.5f),     new Vector2(cx + 7.5f, 13.5f)
        };
        for (int i = 0; i < townhouses.Length; i++)
            _blockedRects.Add(new Rect(townhouses[i].x - 2.1f, townhouses[i].y - 1.6f, 4.2f, 2.8f));
        // 2 Guild Inns
        _blockedRects.Add(new Rect(16.0f - 2.3f, cy - 11.5f - 1.7f, 4.6f, 3.0f));
        _blockedRects.Add(new Rect((mapWidth - 15.0f) - 2.3f, cy + 12.5f - 1.7f, 4.6f, 3.0f));
        // 6 Market Stalls
        Vector2[] stalls =
        {
            new Vector2(cx - 5.2f, cy - 3.2f), new Vector2(cx + 5.2f, cy - 3.2f),
            new Vector2(cx - 5.2f, cy + 4.0f), new Vector2(cx + 5.2f, cy + 4.0f),
            new Vector2(cx + 14.0f, cy - 3.2f), new Vector2(cx + 14.0f, cy + 3.2f)
        };
        for (int i = 0; i < stalls.Length; i++)
            _blockedRects.Add(new Rect(stalls[i].x - 1.15f, stalls[i].y - 0.85f, 2.3f, 1.6f));
        _boundsBuilt = true;
    }

    public bool IsWalkableLocal(Vector2 localPos)
    {
        EnsureBounds();
        Vector2 g = LocalToGrid(localPos);
        if (g.x < 3.5f || g.x > mapWidth - 3.5f || g.y < 4.5f || g.y > mapHeight - 3.5f)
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

    public void BuildCity()
    {
        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        if (cobbleSprite == null && grassSprite == null)
        {
            Debug.LogWarning("[FantasiaCityMap25D] Missing terrain sprites; cannot build city.");
            return;
        }

        GameObject root = new GameObject(GeneratedContainerName);
        root.transform.SetParent(transform, false);

        GameObject terrainGroup = new GameObject("Terrain");
        terrainGroup.transform.SetParent(root.transform, false);

        GameObject buildingsGroup = new GameObject("BuildingsAndDecor");
        buildingsGroup.transform.SetParent(root.transform, false);

        System.Random rng = new System.Random(seed);
        int cx = mapWidth / 2;
        int cy = mapHeight / 2;

        // 1. Lay terrain in isometric painter's order (gx + gy ascending)
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int startX = Mathf.Max(0, sum - (mapHeight - 1));
            int endX = Mathf.Min(mapWidth - 1, sum);
            for (int gx = startX; gx <= endX; gx++)
            {
                int gy = sum - gx;
                Vector2 pos = GridToLocal(gx, gy);
                int order = -20000 + sum * 2;

                float dPlaza = Vector2.Distance(new Vector2(gx, gy), new Vector2(cx, cy));
                bool isCastleCourt = Mathf.Abs(gx - cx) <= 4 && gy >= 8 && gy <= 16;
                bool isMainBoulevardX = Mathf.Abs(gy - cy) <= 2 && gx >= gateGrid.x - 2 && gx <= mapWidth - 5;
                bool isMainBoulevardY = Mathf.Abs(gx - cx) <= 2 && gy >= 10 && gy <= mapHeight - 6;
                bool isRingRoad = (Mathf.Abs(gx - 15) <= 1 || Mathf.Abs(gx - (mapWidth - 15)) <= 1) && gy >= 14 && gy <= mapHeight - 10;
                bool isRingCross = (Mathf.Abs(gy - 16) <= 1 || Mathf.Abs(gy - (mapHeight - 13)) <= 1) && gx >= 14 && gx <= mapWidth - 14;
                bool isPrisonYard = gx >= 37 && gx <= 46 && gy >= 10 && gy <= 16;
                bool isInnerCity = gx >= 8 && gx <= mapWidth - 7 && gy >= 6 && gy <= mapHeight - 7;

                Sprite tile;
                if ((dPlaza <= 6.8f || isCastleCourt) && plazaMarbleSprite != null)
                {
                    tile = plazaMarbleSprite;
                }
                else if (dPlaza <= 6.8f || isMainBoulevardX || isMainBoulevardY || isRingRoad || isRingCross || isPrisonYard)
                {
                    tile = cobbleSprite != null ? cobbleSprite : grassSprite;
                }
                else if (isInnerCity && rng.Next(100) < 35 && dirtPathSprite != null)
                {
                    tile = grassAltSprite != null ? grassAltSprite : grassSprite;
                }
                else
                {
                    tile = (rng.Next(100) < 42 && grassAltSprite != null) ? grassAltSprite : grassSprite;
                }

                if (tile != null)
                {
                    CreateSpriteObject($"CT_{gx}_{gy}", terrainGroup.transform, tile, pos, 1f, order);
                }
            }
        }

        // 2. Towering Royal Castle Citadel crowning the north avenue
        if (castleSprite != null)
        {
            CreateDepthSortedObject("City_Royal_Castle", buildingsGroup.transform, castleSprite, GridToLocal(cx, 9.0f), 1.38f);
        }

        // 2b. Grim Medieval City Prison Keep at the NE corner (grid 42.5, 10.5)
        Sprite prisonSprite = Resources.Load<Sprite>("FantasiaPrison/prison_exterior");
        if (prisonSprite != null)
        {
            GameObject pGo = CreateDepthSortedObject("City_Royal_Prison", buildingsGroup.transform, prisonSprite, GridToLocal(42.5f, 10.5f), 1.18f);
            _cachedPrison = pGo != null ? pGo.transform : null;

            Sprite pTorch = Resources.Load<Sprite>("FantasiaPrison/prison_torch");
            if (pTorch != null)
            {
                CreateDepthSortedObject("Prison_Torch_W", buildingsGroup.transform, pTorch, GridToLocal(39.4f, 12.6f), 0.72f);
                CreateDepthSortedObject("Prison_Torch_E", buildingsGroup.transform, pTorch, GridToLocal(42.8f, 13.6f), 0.72f);
            }
        }

        // 3. Grand Marble Plaza Fountain right at the heart of the city
        if (fountainSprite != null)
        {
            CreateDepthSortedObject("City_Grand_Fountain", buildingsGroup.transform, fountainSprite, GridToLocal(cx, cy), 1.02f);
        }

        // 4. Fortified West City Gatehouse Arch (exit back to the Golden Wheat Fields!)
        if (gateSprite != null)
        {
            GameObject gateGo = CreateSpriteObject("City_West_Gate", buildingsGroup.transform, gateSprite, GridToLocal(gateGrid.x, gateGrid.y), 1.08f, 0);
            SpriteRenderer gateSr = gateGo.GetComponent<SpriteRenderer>();
            if (gateSr != null) gateSr.flipX = true; // city_gate_00.png faces SW; flip so NW city gate opens SE down the boulevard
            GateArchSplit25D.Apply(gateGo, sortScale);
        }

        // 5. Grand 3-story Townhouses & Shops lining the boulevards
        if (townhouseSprite != null)
        {
            Vector2[] townhouses =
            {
                new Vector2(cx - 7.5f, cy - 6.5f), new Vector2(cx - 12.5f, cy - 6.5f),
                new Vector2(cx + 7.5f, cy - 6.5f), new Vector2(cx + 12.5f, cy - 6.5f),
                new Vector2(cx - 7.5f, cy + 7.5f), new Vector2(cx - 12.5f, cy + 7.5f),
                new Vector2(cx + 7.5f, cy + 7.5f), new Vector2(cx + 12.5f, cy + 7.5f),
                new Vector2(cx - 7.5f, 13.5f),     new Vector2(cx + 7.5f, 13.5f)
            };
            for (int i = 0; i < townhouses.Length; i++)
            {
                CreateDepthSortedObject($"City_Townhouse_{i + 1}", buildingsGroup.transform, townhouseSprite, GridToLocal(townhouses[i].x, townhouses[i].y), 1.04f);
            }
        }

        // 6. Grand Inns / Guild Halls on the outer plaza corners
        if (innSprite != null)
        {
            CreateDepthSortedObject("City_Guild_Inn_W", buildingsGroup.transform, innSprite, GridToLocal(16.0f, cy - 11.5f), 1.05f);
            CreateDepthSortedObject("City_Guild_Inn_E", buildingsGroup.transform, innSprite, GridToLocal(mapWidth - 15.0f, cy + 12.5f), 1.05f);
        }

        // 7. Bustling Market Stalls framing the Grand Fountain Plaza
        if (stallSprite != null)
        {
            Vector2[] stalls =
            {
                new Vector2(cx - 5.2f, cy - 3.2f),
                new Vector2(cx + 5.2f, cy - 3.2f),
                new Vector2(cx - 5.2f, cy + 4.0f),
                new Vector2(cx + 5.2f, cy + 4.0f),
                new Vector2(cx + 14.0f, cy - 3.2f),
                new Vector2(cx + 14.0f, cy + 3.2f)
            };
            for (int i = 0; i < stalls.Length; i++)
            {
                CreateDepthSortedObject($"City_Stall_{i + 1}", buildingsGroup.transform, stallSprite, GridToLocal(stalls[i].x, stalls[i].y), 0.90f);
            }
        }

        // 8. Royal garden trees & flowers along outer ring & avenues
        if (treeSprites != null && treeSprites.Length > 0)
        {
            for (int gx = 1; gx < mapWidth - 1; gx += 3)
            {
                for (int gy = 1; gy < mapHeight - 1; gy += 3)
                {
                    bool outerBorder = gx <= 4 || gx >= mapWidth - 5 || gy <= 4 || gy >= mapHeight - 5;
                    if (!outerBorder) continue;
                    if (Mathf.Abs(gy - gateGrid.y) <= 3 && gx <= 10) continue; // Keep gate approach clear
                    if (gx >= 36 && gx <= 48 && gy >= 4 && gy <= 17) continue; // Keep NE Prison Keep & yard clear
                    Sprite t = treeSprites[rng.Next(treeSprites.Length)];
                    if (t != null)
                    {
                        Vector2 p = GridToLocal(gx + (float)(rng.NextDouble() - 0.5f) * 0.8f, gy + (float)(rng.NextDouble() - 0.5f) * 0.8f);
                        CreateDepthSortedObject($"City_Tree_{gx}_{gy}", buildingsGroup.transform, t, p, 0.82f + (float)rng.NextDouble() * 0.25f);
                    }
                }
            }
        }

        if (flowerSprites != null && flowerSprites.Length > 0)
        {
            Vector2[] beds =
            {
                new Vector2(cx - 3.8f, cy - 1.5f), new Vector2(cx + 3.8f, cy - 1.5f),
                new Vector2(cx - 3.8f, cy + 1.8f), new Vector2(cx + 3.8f, cy + 1.8f),
                new Vector2(cx - 3.5f, 14.5f),     new Vector2(cx + 3.5f, 14.5f),
                new Vector2(gateGrid.x + 2.5f, gateGrid.y - 3.0f), new Vector2(gateGrid.x + 2.5f, gateGrid.y + 3.0f)
            };
            for (int i = 0; i < beds.Length; i++)
            {
                Sprite f = flowerSprites[i % flowerSprites.Length];
                if (f != null)
                {
                    CreateDepthSortedObject($"City_Flower_{i + 1}", buildingsGroup.transform, f, GridToLocal(beds[i].x, beds[i].y), 0.65f);
                }
            }
        }

        // 9. Street lamps, carved stone benches & decorative flower urns from dedicated city tilemap
        if (lampSprite != null)
        {
            Vector2[] lamps =
            {
                new Vector2(cx - 4.8f, cy - 2.6f), new Vector2(cx + 4.8f, cy - 2.6f),
                new Vector2(cx - 4.8f, cy + 2.6f), new Vector2(cx + 4.8f, cy + 2.6f),
                new Vector2(gateGrid.x + 4.0f, gateGrid.y - 2.4f), new Vector2(gateGrid.x + 4.0f, gateGrid.y + 2.4f),
                new Vector2(cx - 2.8f, 15.0f), new Vector2(cx + 2.8f, 15.0f),
                new Vector2(cx - 2.8f, 19.5f), new Vector2(cx + 2.8f, 19.5f),
                new Vector2(cx + 10.5f, cy - 2.6f), new Vector2(cx + 10.5f, cy + 2.6f)
            };
            for (int i = 0; i < lamps.Length; i++)
            {
                CreateDepthSortedObject($"City_Lamp_{i + 1}", buildingsGroup.transform, lampSprite, GridToLocal(lamps[i].x, lamps[i].y), 0.68f);
            }
        }

        if (benchSprite != null)
        {
            Vector2[] benches =
            {
                new Vector2(cx - 2.8f, cy + 3.2f), new Vector2(cx + 2.8f, cy + 3.2f),
                new Vector2(cx - 2.8f, cy - 3.2f), new Vector2(cx + 2.8f, cy - 3.2f)
            };
            for (int i = 0; i < benches.Length; i++)
            {
                CreateDepthSortedObject($"City_Bench_{i + 1}", buildingsGroup.transform, benchSprite, GridToLocal(benches[i].x, benches[i].y), 0.66f);
            }
        }

        if (urnSprite != null)
        {
            Vector2[] urns =
            {
                new Vector2(cx - 3.6f, 13.0f), new Vector2(cx + 3.6f, 13.0f),
                new Vector2(gateGrid.x + 1.8f, gateGrid.y - 2.4f), new Vector2(gateGrid.x + 1.8f, gateGrid.y + 2.4f),
                new Vector2(cx - 5.8f, cy), new Vector2(cx + 5.8f, cy)
            };
            for (int i = 0; i < urns.Length; i++)
            {
                CreateDepthSortedObject($"City_Urn_{i + 1}", buildingsGroup.transform, urnSprite, GridToLocal(urns[i].x, urns[i].y), 0.66f);
            }
        }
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
