using UnityEngine;

/// <summary>
/// Builds a MASSIVE 54x54 isometric Grand Royal Colosseum Arena ("Đấu trường Hoàng gia")
/// accessed from the south-east avenue of Fantasia City. Features a sprawling golden sand
/// combat pit, central battle-scarred sandstone dueling ring, imperial crimson-gold royal
/// viewing keep, perimeter sandstone battlement walls, roaring fire braziers, lamps, benches,
/// flower urns, and the monumental entrance gate returning to Fantasia City.
/// </summary>
[DisallowMultipleComponent]
public class FantasiaArenaMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Arena Grid Size (Huge Colosseum)")]
    [SerializeField, Min(28)] private int mapWidth = 54;
    [SerializeField, Min(28)] private int mapHeight = 54;

    [Header("Tile Spacing (2:1 Isometric)")]
    [SerializeField] private float tileStepX = 0.94f;
    [SerializeField] private float tileStepY = 0.47f;
    [SerializeField] private float sortScale = 100f;

    [Header("Sprites")]
    [SerializeField] private Material spriteMaterial;
    [SerializeField] private Sprite sandTileSprite;
    [SerializeField] private Sprite marbleTileSprite;
    [SerializeField] private Sprite ringTileSprite;
    [SerializeField] private Sprite gateSprite;
    [SerializeField] private Sprite royalBoxSprite;
    [SerializeField] private Sprite wallSegmentSprite;
    [SerializeField] private Sprite cornerTurretSprite;
    [SerializeField] private Sprite brazierSprite;
    [SerializeField] private Sprite lampSprite;
    [SerializeField] private Sprite benchSprite;
    [SerializeField] private Sprite urnSprite;
    [SerializeField] private Sprite barricadeSprite;

    [Header("Spawn & Exit Gate (Grid Coords)")]
    [SerializeField] private Vector2Int gateGrid = new Vector2Int(7, 27);
    [SerializeField] private Vector2Int spawnGrid = new Vector2Int(11, 27);
    [SerializeField] private Vector2Int desertGateGrid = new Vector2Int(47, 27);
    [SerializeField] private Sprite desertGateSprite;
    [SerializeField] private Vector2Int amazonGateGrid = new Vector2Int(27, 49);
    [SerializeField] private Sprite amazonGateSprite;

    private const string GeneratedContainerName = "GeneratedArena";
    private Transform _cachedDesertGate;
    private Transform _cachedAmazonGate;

    public Vector2 SpawnLocalPosition => GridToLocal(spawnGrid.x, spawnGrid.y);
    public Vector2 ExitGateLocalPosition => GridToLocal(gateGrid.x + 0.8f, gateGrid.y);
    public Vector2 CenterLocalPosition => GridToLocal(mapWidth * 0.5f, mapHeight * 0.5f);
    public Vector2 KeepDoorLocalPosition => GridToLocal(mapWidth * 0.5f - 0.6f, 6.2f);
    public Vector2 KeepExitSpawnLocalPosition => GridToLocal(mapWidth * 0.5f - 0.6f, 8.2f);

    public Vector2 DesertGateLocalPosition
    {
        get
        {
            if (_cachedDesertGate == null)
                _cachedDesertGate = transform.Find(GeneratedContainerName + "/StructuresAndProps/Arena_To_Desert_Gate");
            if (_cachedDesertGate != null)
                return new Vector2(_cachedDesertGate.localPosition.x, _cachedDesertGate.localPosition.y);
            return GridToLocal(desertGateGrid.x - 0.6f, desertGateGrid.y);
        }
    }

    public Vector2 DesertExitSpawnLocalPosition => DesertGateLocalPosition + new Vector2(-1.45f, 0.72f);

    public Vector2 AmazonGateLocalPosition
    {
        get
        {
            if (_cachedAmazonGate == null)
                _cachedAmazonGate = transform.Find(GeneratedContainerName + "/StructuresAndProps/Arena_To_Amazon_Gate");
            if (_cachedAmazonGate != null)
                return new Vector2(_cachedAmazonGate.localPosition.x, _cachedAmazonGate.localPosition.y);
            return GridToLocal(amazonGateGrid.x, mapHeight - 5.2f);
        }
    }

    public Vector2 AmazonExitSpawnLocalPosition => GridToLocal(amazonGateGrid.x, mapHeight - 8.2f);

    public void EnsureGenerated()
    {
        if (transform.Find(GeneratedContainerName) == null)
        {
            BuildArena();
        }
    }

    public void CopyGridParamsTo(out int w, out int h, out float stepX, out float stepY)
    {
        w = mapWidth;
        h = mapHeight;
        stepX = tileStepX;
        stepY = tileStepY;
    }

    private void Awake()
    {
        EnsureGenerated();
        _cachedDesertGate = transform.Find(GeneratedContainerName + "/StructuresAndProps/Arena_To_Desert_Gate");
        _cachedAmazonGate = transform.Find(GeneratedContainerName + "/StructuresAndProps/Arena_To_Amazon_Gate");
        EnsureArenaPaladinCompanion();
    }

    private void EnsureArenaPaladinCompanion()
    {
        if (transform.Find("ArenaPaladin_NPC") != null) return;
        Texture2D walkTex = Resources.Load<Texture2D>("FantasiaArena/ArenaPaladin_WalkSheet");
        Texture2D atkTex = Resources.Load<Texture2D>("FantasiaArena/ArenaPaladin_AttackSheet");
        if (walkTex == null || atkTex == null) return;

        Sprite[][] walkRows = SliceSheet8x4(walkTex, 120f, new Vector2(0.5f, 0.08f));
        Sprite[][] atkRows = SliceSheet8x4(atkTex, 120f, new Vector2(0.5f, 0.08f));

        GameObject go = new GameObject("ArenaPaladin_NPC");
        go.transform.SetParent(transform, false);
        // Open golden sand flank mirroring Darkness (19.0, 24.2) on the east side of the central ring.
        Vector2 lp = GridToLocal(35.0f, 24.2f);
        go.transform.localPosition = new Vector3(lp.x, lp.y, 0f);
        go.transform.localScale = Vector3.one * 0.46f;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = walkRows[1][0]; // SW facing toward the central dueling ring
        if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
        sr.sortingOrder = -Mathf.RoundToInt(lp.y * sortScale);

        PlayerMover25D mover = FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        PlayerInventoryStatus25D inv = FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);

        CompanionNPC25D comp = go.AddComponent<CompanionNPC25D>();
        comp.ConfigureCombatCompanion(
            "Nữ Hiệp Sĩ Bạch Kim",
            "[E] Nữ Hiệp Sĩ Bạch Kim",
            walkRows[0], walkRows[1], walkRows[2], walkRows[3],
            atkRows[0], atkRows[1], atkRows[2], atkRows[3],
            mover != null ? mover.transform : null,
            inv, hud,
            customAttackDamage: 20,
            customMoveSpeed: 2.10f,
            customAttackRange: 1.15f,
            customAttackCooldown: 1.05f,
            customRecruitMsg: "Vinh hạnh của ta! Từ giờ thanh kiếm và tấm khiên bạch kim này sẽ sát cánh bảo vệ ngươi khắp Fantasia!",
            customDialogue: new[]
            {
                "Nữ Hiệp Sĩ Bạch Kim: Chào lữ khách! Ta đang luyện kiếm bên võ đài Hoàng gia này để chuẩn bị cho những trận chiến lớn.",
                "Nữ Hiệp Sĩ Bạch Kim: Đường kiếm của ta nhanh và chuẩn xác, còn tấm khiên này đủ sức che chắn giữa vòng vây quái vật.",
                "Nữ Hiệp Sĩ Bạch Kim: Bất cứ lúc nào cần người đồng hành đáng tin cậy, cứ mời ta vào tổ đội nhé!"
            });
    }

    private static Sprite[][] SliceSheet8x4(Texture2D tex, float ppu, Vector2 pivot)
    {
        int cw = tex.width / 8;
        int ch = tex.height / 4;
        Sprite[][] rows = new Sprite[4][];
        for (int r = 0; r < 4; r++)
        {
            rows[r] = new Sprite[8];
            int y = (3 - r) * ch;
            for (int c = 0; c < 8; c++)
            {
                rows[r][c] = Sprite.Create(tex, new Rect(c * cw, y, cw, ch), pivot, ppu);
            }
        }
        return rows;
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

    public bool IsWalkableLocal(Vector2 localPos)
    {
        Vector2 g = LocalToGrid(localPos);
        if (g.x < 7.6f || g.x > mapWidth - 7.6f || g.y < 6.0f || g.y > mapHeight - 6.0f) return false;
        // Royal viewing box keep on the north rim
        float cx = mapWidth * 0.5f;
        if (g.x > cx - 4.8f && g.x < cx + 4.8f && g.y > 2.2f && g.y < 7.6f) return false;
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

    public void BuildArena()
    {
        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        if (sandTileSprite == null && marbleTileSprite == null)
        {
            Debug.LogWarning("[FantasiaArenaMap25D] Missing arena floor sprites; cannot build arena.");
            return;
        }

        GameObject root = new GameObject(GeneratedContainerName);
        root.transform.SetParent(transform, false);

        GameObject terrainGroup = new GameObject("Terrain");
        terrainGroup.transform.SetParent(root.transform, false);

        GameObject propsGroup = new GameObject("StructuresAndProps");
        propsGroup.transform.SetParent(root.transform, false);

        int cx = mapWidth / 2;
        int cy = mapHeight / 2;

        // 1. Lay sprawling colosseum floor in exact isometric painter's order (gx + gy ascending)
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int startX = Mathf.Max(0, sum - (mapHeight - 1));
            int endX = Mathf.Min(mapWidth - 1, sum);
            for (int gx = startX; gx <= endX; gx++)
            {
                int gy = sum - gx;
                Vector2 pos = GridToLocal(gx, gy);
                int order = -20000 + sum * 2;

                float dx = gx - cx;
                float dy = gy - cy;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                bool onGrandPath = (Mathf.Abs(gy - cy) <= 2 && gx >= gateGrid.x - 1 && gx <= cx + 19)
                                || (Mathf.Abs(gx - cx) <= 2 && gy >= 7 && gy <= mapHeight - 6);

                Sprite tile;
                // Center dueling ring (battle-scarred sandstone!)
                if (dist <= 6.2f && ringTileSprite != null)
                {
                    tile = ringTileSprite;
                }
                // Royal inner ring trim & cross walkways & outer spectator promenade (marble!)
                else if ((dist >= 6.2f && dist <= 7.2f) || (dist >= 18.8f && dist <= 22.8f) || (dist > 7.2f && onGrandPath && dist > 16.5f))
                {
                    tile = marbleTileSprite != null ? marbleTileSprite : ringTileSprite;
                }
                // Giant golden combat sand arena floor
                else if (dist < 18.8f)
                {
                    tile = sandTileSprite != null ? sandTileSprite : ringTileSprite;
                }
                // Outer raised stone spectator terrace
                else
                {
                    tile = marbleTileSprite != null ? marbleTileSprite : sandTileSprite;
                }

                if (tile != null)
                {
                    CreateSpriteObject($"AT_{gx}_{gy}", terrainGroup.transform, tile, pos, 1f, order, false);
                }
            }
        }

        // 2. Monumental Imperial Crimson & Gold Royal Viewing Keep crowning the north side (flipped SW,
        //    set back to gy=3.2 so its front SW gatehouse facade aligns flush with Wall_N at gy=5.2).
        int keepOrder = 0;
        if (royalBoxSprite != null)
        {
            GameObject keepGo = CreateDepthSortedObject("Arena_Royal_Viewing_Keep", propsGroup.transform, royalBoxSprite, GridToLocal(cx, 3.2f), 1.24f, true);
            keepOrder = keepGo.GetComponent<SpriteRenderer>().sortingOrder;
        }

        // 3. Entrance Colosseum Gatehouse Arch on the NW side (exit back to Fantasia City SE road).
        //    Shift -0.22u in Y so its front wing plinth sits flush on Wall_W's front plinth (wall pivot.y=0.229 vs gate pivot.y=0.16).
        if (gateSprite != null)
        {
            Vector2 wGatePos = GridToLocal(gateGrid.x, gateGrid.y) + new Vector2(0f, -0.22f);
            GameObject gateGo = CreateSpriteObject("Arena_Entrance_Gate", propsGroup.transform, gateSprite, wGatePos, 1.12f, 0, true);
            GateArchSplit25D.Apply(gateGo, sortScale);
        }

        // 3b. Desert Sandstone Gate Arch on the SE side (leads to Sa Mạc Hoàng Kim!).
        //     Shift -0.38u in Y so its front wing plinth matches Wall_E & Entrance Gate
        //     (desert_gate pivot.y=0.12 draws 0.04*3.6*1.12=0.161u higher than arena_gate_00 pivot.y=0.16).
        if (desertGateSprite != null)
        {
            Vector2 dGatePos = GridToLocal(desertGateGrid.x, desertGateGrid.y) + new Vector2(0f, -0.38f);
            GameObject dGateGo = CreateSpriteObject("Arena_To_Desert_Gate", propsGroup.transform, desertGateSprite, dGatePos, 1.12f, 0, true);
            GateArchSplit25D.Apply(dGateGo, sortScale);
        }

        // 3c. Amazon Jungle Temple Gate Arch on the SW side (Wall_S center, leads to Rừng Rậm Amazon!).
        if (amazonGateSprite != null)
        {
            Vector2 aGatePos = GridToLocal(amazonGateGrid.x, mapHeight - 5.2f) + new Vector2(0f, -0.26f);
            GameObject aGateGo = CreateSpriteObject("Arena_To_Amazon_Gate", propsGroup.transform, amazonGateSprite, aGatePos, 1.08f, 0, false);
            GateArchSplit25D.Apply(aGateGo, sortScale);
        }

        // 4. Sandstone Colosseum Perimeter Battlement Walls & 4 Corner Watchtowers
        float westX = gateGrid.x;
        float eastX = desertGateGrid.x;
        float northY = 5.2f;
        float southY = mapHeight - 5.2f;

        if (wallSegmentSprite != null)
        {
            const float wallScale = 0.85f;
            const float maxStep = 2.80f;

            // North wall (joins NW corner -> Royal Keep -> NE corner; flush with keep front SW facade)
            BuildWallSpanX(propsGroup.transform, "Wall_N_L", northY, westX + 0.7f, cx - 3.9f, wallScale, maxStep, false);
            BuildWallSpanX(propsGroup.transform, "Wall_N_R", northY, cx + 2.6f, eastX - 0.7f, wallScale, maxStep, false, royalBoxSprite != null ? keepOrder - 10 : (int?)null);

            // South-West wall (joins SW corner -> Amazon Gate -> SE corner)
            if (amazonGateSprite != null)
            {
                BuildWallSpanX(propsGroup.transform, "Wall_S_L", southY, westX + 0.7f, amazonGateGrid.x - 3.2f, wallScale, maxStep, false);
                BuildWallSpanX(propsGroup.transform, "Wall_S_R", southY, amazonGateGrid.x + 3.2f, eastX - 0.7f, wallScale, maxStep, false);
            }
            else
            {
                BuildWallSpanX(propsGroup.transform, "Wall_S", southY, westX + 0.7f, eastX - 0.7f, wallScale, maxStep, false);
            }

            // West wall (joins NW corner -> Entrance Gate -> SW corner)
            BuildWallSpanY(propsGroup.transform, "Wall_W_N", westX, northY + 0.7f, gateGrid.y - 2.9f, wallScale, maxStep, true);
            BuildWallSpanY(propsGroup.transform, "Wall_W_S", westX, gateGrid.y + 3.45f, southY - 0.7f, wallScale, maxStep, true);

            // East wall (joins NE corner -> Desert Gate -> SE corner)
            BuildWallSpanY(propsGroup.transform, "Wall_E_N", eastX, northY + 0.7f, desertGateGrid.y - 2.9f, wallScale, maxStep, true);
            BuildWallSpanY(propsGroup.transform, "Wall_E_S", eastX, desertGateGrid.y + 3.40f, southY - 0.7f, wallScale, maxStep, true);
        }

        if (cornerTurretSprite != null)
        {
            const float turretScale = 0.98f;
            CreateCornerTurret("Arena_Corner_NW", propsGroup.transform, GridToLocal(westX, northY), turretScale, 85);
            CreateCornerTurret("Arena_Corner_NE", propsGroup.transform, GridToLocal(eastX, northY), turretScale, 85);
            CreateCornerTurret("Arena_Corner_SW", propsGroup.transform, GridToLocal(westX, southY), turretScale, 85);
            CreateCornerTurret("Arena_Corner_SE", propsGroup.transform, GridToLocal(eastX, southY), turretScale, 85);
        }

        // 5. Dramatic ring of 16 Roaring Bronze Fire Braziers around the giant combat sand pit
        if (brazierSprite != null)
        {
            int count = 16;
            float rBrazier = 18.2f;
            for (int i = 0; i < count; i++)
            {
                float angle = (Mathf.PI * 2f * i) / count;
                float bx = cx + Mathf.Cos(angle) * rBrazier;
                float by = cy + Mathf.Sin(angle) * rBrazier;
                CreateDepthSortedObject($"Arena_Brazier_{i + 1}", propsGroup.transform, brazierSprite, GridToLocal(bx, by), 0.86f, false);
            }
            // 4 extra hero braziers framing the inner central dueling ring
            CreateDepthSortedObject("Ring_Brazier_NW", propsGroup.transform, brazierSprite, GridToLocal(cx - 5.2f, cy - 5.2f), 0.78f, false);
            CreateDepthSortedObject("Ring_Brazier_NE", propsGroup.transform, brazierSprite, GridToLocal(cx + 5.2f, cy - 5.2f), 0.78f, false);
            CreateDepthSortedObject("Ring_Brazier_SW", propsGroup.transform, brazierSprite, GridToLocal(cx - 5.2f, cy + 5.2f), 0.78f, false);
            CreateDepthSortedObject("Ring_Brazier_SE", propsGroup.transform, brazierSprite, GridToLocal(cx + 5.2f, cy + 5.2f), 0.78f, false);
        }

        // 6. Royal street lamps, stone spectator benches, flower urns & corner barricades
        if (lampSprite != null)
        {
            Vector2[] lamps =
            {
                new Vector2(gateGrid.x + 3.2f, gateGrid.y - 2.8f), new Vector2(gateGrid.x + 3.2f, gateGrid.y + 2.8f),
                new Vector2(cx - 4.0f, 10.5f), new Vector2(cx + 4.0f, 10.5f),
                new Vector2(cx - 4.0f, mapHeight - 10.5f), new Vector2(cx + 4.0f, mapHeight - 10.5f),
            };
            for (int i = 0; i < lamps.Length; i++)
                CreateDepthSortedObject($"Arena_Lamp_{i + 1}", propsGroup.transform, lampSprite, GridToLocal(lamps[i].x, lamps[i].y), 0.74f, false);
        }

        if (benchSprite != null)
        {
            Vector2[] benches =
            {
                new Vector2(cx - 9.0f, 7.5f), new Vector2(cx + 9.0f, 7.5f),
                new Vector2(cx - 9.0f, mapHeight - 7.5f), new Vector2(cx + 9.0f, mapHeight - 7.5f),
            };
            for (int i = 0; i < benches.Length; i++)
                CreateDepthSortedObject($"Arena_Bench_{i + 1}", propsGroup.transform, benchSprite, GridToLocal(benches[i].x, benches[i].y), 0.72f, false);
        }

        if (urnSprite != null)
        {
            Vector2[] urns =
            {
                new Vector2(cx - 3.6f, 9.2f), new Vector2(cx + 3.6f, 9.2f),
                new Vector2(gateGrid.x + 2.2f, gateGrid.y - 3.0f), new Vector2(gateGrid.x + 2.2f, gateGrid.y + 3.0f),
            };
            for (int i = 0; i < urns.Length; i++)
                CreateDepthSortedObject($"Arena_Urn_{i + 1}", propsGroup.transform, urnSprite, GridToLocal(urns[i].x, urns[i].y), 0.74f, false);
        }

        if (barricadeSprite != null)
        {
            CreateDepthSortedObject("Arena_Barricade_1", propsGroup.transform, barricadeSprite, GridToLocal(cx - 12.5f, cy - 12.5f), 0.78f, false);
            CreateDepthSortedObject("Arena_Barricade_2", propsGroup.transform, barricadeSprite, GridToLocal(cx + 12.5f, cy - 12.5f), 0.78f, true);
            CreateDepthSortedObject("Arena_Barricade_3", propsGroup.transform, barricadeSprite, GridToLocal(cx - 12.5f, cy + 12.5f), 0.78f, false);
            CreateDepthSortedObject("Arena_Barricade_4", propsGroup.transform, barricadeSprite, GridToLocal(cx + 12.5f, cy + 12.5f), 0.78f, true);
        }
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

    private GameObject CreateDepthSortedObject(string objName, Transform parent, Sprite sprite, Vector2 localPos, float scale, bool flipX)
    {
        int order = -Mathf.RoundToInt(localPos.y * sortScale);
        return CreateSpriteObject(objName, parent, sprite, localPos, scale, order, flipX);
    }

    private void BuildWallSpanX(Transform parent, string prefix, float gy, float xStart, float xEnd, float scale, float maxStep, bool flipX, int? firstSegMaxOrder = null)
    {
        float dist = xEnd - xStart;
        if (dist <= 0.1f) return;
        int count = Mathf.Max(1, Mathf.CeilToInt(dist / maxStep));
        float step = dist / count;
        for (int i = 0; i < count; i++)
        {
            float gx = xStart + (i + 0.5f) * step;
            Vector2 localPos = GridToLocal(gx, gy);
            int order = -Mathf.RoundToInt(localPos.y * sortScale);
            if (i == 0 && firstSegMaxOrder.HasValue)
                order = Mathf.Min(order, firstSegMaxOrder.Value);
            CreateSpriteObject($"{prefix}_{i}", parent, wallSegmentSprite, localPos, scale, order, flipX);
        }
    }

    private void BuildWallSpanY(Transform parent, string prefix, float gx, float yStart, float yEnd, float scale, float maxStep, bool flipX)
    {
        float dist = yEnd - yStart;
        if (dist <= 0.1f) return;
        int count = Mathf.Max(1, Mathf.CeilToInt(dist / maxStep));
        float step = dist / count;
        for (int i = 0; i < count; i++)
        {
            float gy = yStart + (i + 0.5f) * step;
            CreateDepthSortedObject($"{prefix}_{i}", parent, wallSegmentSprite, GridToLocal(gx, gy), scale, flipX);
        }
    }

    private void CreateCornerTurret(string objName, Transform parent, Vector2 localPos, float scale, int orderBias)
    {
        int order = -Mathf.RoundToInt(localPos.y * sortScale) + orderBias;
        CreateSpriteObject(objName, parent, cornerTurretSprite, localPos, scale, order, false);
    }
}
