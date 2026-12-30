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
    private const string LayoutVersionTag = "CitySwGate_v1";

    private Transform _cachedWestGate;
    private Transform _cachedArenaGate;
    private Transform _cachedPlainsGate;
    private Transform _cachedCastle;
    private Transform _cachedPrison;
    private readonly System.Collections.Generic.List<Rect> _blockedRects = new System.Collections.Generic.List<Rect>();
    private bool _boundsBuilt;

    public Sprite GateSprite => gateSprite;
    public Sprite GrassSprite => grassSprite;
    public Sprite GrassAltSprite => grassAltSprite;
    public Sprite CobbleSprite => cobbleSprite;
    public Sprite DirtPathSprite => dirtPathSprite;
    public Sprite LampSprite => lampSprite;
    public Sprite[] FlowerSprites => flowerSprites;
    public Sprite[] TreeSprites => treeSprites;

    private void EnsureGenerated()
    {
        Transform gen = transform.Find(GeneratedContainerName);
        if (gen == null || gen.Find(LayoutVersionTag) == null)
        {
            BuildCity();
        }
    }

    private void Awake()
    {
        EnsureGenerated();
        RefreshLiveGates(true);
        EnsureCityHorseAndVillagers();
        EnsureSwordMaidenHealer();
    }

    private void EnsureSwordMaidenHealer()
    {
        if (transform.Find("SwordMaiden_NPC") != null) return;
        Texture2D walkTex = Resources.Load<Texture2D>("FantasiaCity/SwordMaidenWalkSheet");
        Texture2D healTex = Resources.Load<Texture2D>("FantasiaCity/SwordMaidenHealSheet");
        if (walkTex == null || healTex == null) return;

        Sprite[][] walkRows = SliceSheet8x4(walkTex, 120f, new Vector2(0.5f, 0.08f));
        Sprite[][] healRows = SliceSheet8x4(healTex, 120f, new Vector2(0.5f, 0.08f));

        GameObject go = new GameObject("SwordMaiden_NPC");
        go.transform.SetParent(transform, false);
        Vector2 lp = GridToLocal(26.0f, 30.8f); // Open marble boulevard in front of the Grand Fountain
        go.transform.localPosition = new Vector3(lp.x, lp.y, 0f);
        go.transform.localScale = Vector3.one * 0.44f;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = walkRows[0][0];
        if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
        sr.sortingOrder = -Mathf.RoundToInt(lp.y * sortScale);

        PlayerMover25D mover = FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        PlayerInventoryStatus25D inv = FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);

        CompanionNPC25D comp = go.AddComponent<CompanionNPC25D>();
        comp.ConfigureHealerCompanion(
            "Kiếm Thánh Nữ",
            "[E] Kiếm Thánh Nữ",
            walkRows[0], walkRows[1], walkRows[2], walkRows[3],
            healRows[0], healRows[1], healRows[2], healRows[3],
            mover != null ? mover.transform : null,
            inv, hud,
            customHealAmount: 45,
            customHealStamina: 18,
            customHealCooldown: 6.0f,
            customRecruitMsg: "Ta nguyện đồng hành cùng ngài. Thanh thánh kiếm này chỉ dùng để cầu nguyện chữa lành, không chém giết quái vật.",
            customDialogue: new[]
            {
                "Kiếm Thánh Nữ: Ta là Kiếm Thánh Nữ của Kinh thành Fantasia. Đôi mắt này tuy bịt kín nhưng ta cảm nhận rõ sinh khí của ngài.",
                "Kiếm Thánh Nữ: Khi ngài bước ra khỏi cổng Tây Nam hay Đấu trường, ta có thể đi theo để dùng Thánh Quang hồi máu.",
                "Kiếm Thánh Nữ: Ta không tham gia tấn công quái, nhưng sinh mệnh của ngài sẽ luôn được che chở."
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

    private void EnsureCityHorseAndVillagers()
    {
        // 1. Saddled Royal Horse + Horse Merchant on the wide-open west cobblestone crossroad (0% occlusion)
        HorseRide25D horse = null;
        Transform existingHorse = transform.Find("RoyalHorse_Mount");
        if (existingHorse != null)
        {
            horse = existingHorse.GetComponent<HorseRide25D>();
        }
        else
        {
            GameObject horseGo = new GameObject("RoyalHorse_Mount");
            horseGo.transform.SetParent(transform, false);
            Vector2 hPos = GridToLocal(16.8f, 25.4f);
            horseGo.transform.localPosition = new Vector3(hPos.x, hPos.y, 0f);
            horse = horseGo.AddComponent<HorseRide25D>();
            horse.Initialize(this, spriteMaterial, PlayerSpriteAnimator25D.FacingDirection.SW);
        }

        if (transform.Find("HorseMerchant_NPC") == null)
        {
            GameObject hmGo = new GameObject("HorseMerchant_NPC");
            hmGo.transform.SetParent(transform, false);
            Vector2 mPos = GridToLocal(15.2f, 24.8f);
            hmGo.transform.localPosition = new Vector3(mPos.x, mPos.y, 0f);
            HorseMerchantNPC25D hm = hmGo.AddComponent<HorseMerchantNPC25D>();
            hm.Initialize(horse, spriteMaterial);
        }

        // 2. Strolling Fantasia City townsfolk around the central fountain plaza & main avenues
        (string objName, string dispName, string sheet, float gx, float gy, string[] lines)[] citizens =
        {
            ("CityVillager_Male_1",   "Ông Hans (Dân kinh thành)",   "FantasiaCity/CityVillager_Male_WalkSheet",   22.8f, 25.0f, new[] { "Chào lữ khách! Kinh thành hôm nay thật náo nhiệt.", "Gần cổng Tây có ông lái ngựa mới dắt về một con chiến mã đẹp lắm đấy!" }),
            ("CityVillager_Female_1", "Cô Elena (Dân kinh thành)",   "FantasiaCity/CityVillager_Female_WalkSheet", 29.2f, 25.0f, new[] { "Đài phun nước ở quảng trường mát rượi luôn!", "Mình mới đi chợ về, bánh mì mới ra lò thơm phức." }),
            ("CityVillager_Male_2",   "Bác Martin (Thương khách)",   "FantasiaCity/CityVillager_Male_WalkSheet",   24.0f, 29.2f, new[] { "Muốn đi xa quanh kinh thành, cưỡi ngựa nhanh gấp đôi đi bộ đấy!", "Nhớ ghé Thương nhân Thuốc mua bình máu trước khi ra Đấu trường." }),
            ("CityVillager_Female_2", "Bà Clara (Người đi chợ)",     "FantasiaCity/CityVillager_Female_WalkSheet", 28.0f, 29.2f, new[] { "Hôm nay hoa quả tươi lắm, mua vài giỏ về nhà nào.", "Buổi tối đèn đường quanh quảng trường sáng lung linh đẹp ghê!" }),
            ("CityVillager_Male_3",   "Chú Thomas (Thợ thủ công)",   "FantasiaCity/CityVillager_Male_WalkSheet",   35.2f, 25.6f, new[] { "Đường này dẫn thẳng ra Đấu trường Hoàng gia ở phía đông.", "Nếu muốn phiêu lưu thì chuẩn bị giáp kiếm đầy đủ nhé!" }),
            ("CityVillager_Female_3", "Chị Anna (Khách dạo phố)",    "FantasiaCity/CityVillager_Female_WalkSheet", 26.0f, 35.8f, new[] { "Đại lộ phía nam dẫn ra vùng Đồng bằng rộng lớn.", "Kinh thành bình yên thế này đi dạo thích thật đấy!" }),
        };

        for (int i = 0; i < citizens.Length; i++)
        {
            var c = citizens[i];
            if (transform.Find(c.objName) != null) continue;
            GameObject go = new GameObject(c.objName);
            go.transform.SetParent(transform, false);
            Vector2 p = GridToLocal(c.gx, c.gy);
            go.transform.localPosition = new Vector3(p.x, p.y, 0f);
            CityStrollerNPC25D npc = go.AddComponent<CityStrollerNPC25D>();
            npc.Initialize(c.dispName, c.sheet, c.lines, this, spriteMaterial, 0.48f);
        }
    }

    public void RefreshLiveGates(bool syncVisuals = true)
    {
        _cachedWestGate = transform.Find(GeneratedContainerName + "/BuildingsAndDecor/City_West_Gate");
        _cachedArenaGate = transform.Find("PreservedLandmarks/City_To_Arena_Gate")
            ?? transform.Find(GeneratedContainerName + "/BuildingsAndDecor/City_To_Arena_Gate");
        _cachedPlainsGate = transform.Find("PreservedLandmarks/City_To_Plains_Gate")
            ?? transform.Find(GeneratedContainerName + "/BuildingsAndDecor/City_To_Plains_Gate");
        _cachedCastle = transform.Find(GeneratedContainerName + "/BuildingsAndDecor/City_Royal_Castle");
        _cachedPrison = transform.Find(GeneratedContainerName + "/BuildingsAndDecor/City_Royal_Prison");
        if (syncVisuals)
        {
            SyncGateSort(_cachedWestGate, true);
            SyncGateSort(_cachedArenaGate, true);
            SyncGateSort(_cachedPlainsGate, true);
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

    public Vector2 PlainsGateLocalPosition
    {
        get
        {
            if (_cachedPlainsGate == null)
                _cachedPlainsGate = transform.Find("PreservedLandmarks/City_To_Plains_Gate")
                    ?? transform.Find(GeneratedContainerName + "/BuildingsAndDecor/City_To_Plains_Gate");
            if (_cachedPlainsGate != null)
                return new Vector2(_cachedPlainsGate.localPosition.x, _cachedPlainsGate.localPosition.y);
            return GridToLocal(mapWidth * 0.5f, 47.5f);
        }
    }

    public Vector2 PlainsExitSpawnLocalPosition
    {
        get
        {
            Vector2 gate = PlainsGateLocalPosition;
            Vector2 toCenter = CenterLocalPosition - gate;
            Vector2 dir = toCenter.sqrMagnitude > 0.001f ? toCenter.normalized : Vector2.up;
            return gate + dir * 2.15f;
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
    /// Pivot of prison_exterior.png (396x440, PPU=100) is (0.5, 0.14); door center is px (116, 354) => (-0.82, 0.244).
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
                return basePos + new Vector2(-0.82f * sx, 0.244f * sy);
            }
            return GridToLocal(42.5f, 10.5f) + new Vector2(-0.82f * 1.18f, 0.244f * 1.18f);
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
        // 10 Grand Townhouses footprint colliders (bottom-pivot isometric foundation)
        Vector2[] townhouses =
        {
            new Vector2(cx - 7.5f, cy - 6.5f), new Vector2(cx - 12.5f, cy - 6.5f),
            new Vector2(cx + 7.5f, cy - 6.5f), new Vector2(cx + 12.5f, cy - 6.5f),
            new Vector2(cx - 7.5f, cy + 7.5f), new Vector2(cx - 12.5f, cy + 7.5f),
            new Vector2(cx + 7.5f, cy + 7.5f), new Vector2(cx + 12.5f, cy + 7.5f),
            new Vector2(cx - 7.5f, 13.5f),     new Vector2(cx + 7.5f, 13.5f)
        };
        for (int i = 0; i < townhouses.Length; i++)
            _blockedRects.Add(new Rect(townhouses[i].x - 2.90f, townhouses[i].y - 2.90f, 3.65f, 4.15f));
        // 2 Guild Inns
        _blockedRects.Add(new Rect(16.0f - 3.00f, cy - 11.5f - 3.00f, 3.90f, 4.20f));
        _blockedRects.Add(new Rect((mapWidth - 15.0f) - 3.00f, cy + 12.5f - 3.00f, 3.90f, 4.20f));
        // 6 Market Stalls
        Vector2[] stalls =
        {
            new Vector2(cx - 5.2f, cy - 3.2f), new Vector2(cx + 5.2f, cy - 3.2f),
            new Vector2(cx - 5.2f, cy + 4.0f), new Vector2(cx + 5.2f, cy + 4.0f),
            new Vector2(cx + 14.0f, cy - 3.2f), new Vector2(cx + 14.0f, cy + 3.2f)
        };
        for (int i = 0; i < stalls.Length; i++)
            _blockedRects.Add(new Rect(stalls[i].x - 1.75f, stalls[i].y - 1.75f, 2.25f, 2.15f));
        _boundsBuilt = true;
    }

    public bool IsWalkableLocal(Vector2 localPos)
    {
        EnsureBounds();
        Vector2 g = LocalToGrid(localPos);
        bool inGateCorridor = Mathf.Abs(g.y - gateGrid.y) <= 2.3f;
        bool inSouthGateCorridor = Mathf.Abs(g.x - mapWidth * 0.5f) <= 2.3f;
        float minX = inGateCorridor ? 5.2f : 7.8f;
        float maxX = inGateCorridor ? 47.0f : 44.7f;
        float maxY = inSouthGateCorridor ? 49.0f : 46.7f;
        if (g.x < minX || g.x > maxX || g.y < 5.3f || g.y > maxY)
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

        GameObject tag = new GameObject(LayoutVersionTag);
        tag.transform.SetParent(root.transform, false);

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
                bool isMainBoulevardY = Mathf.Abs(gx - cx) <= 2 && gy >= 10 && gy <= mapHeight - 2;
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

            // 4a. Fortified Southwest City Gatehouse Arch (exit to the vast Grand Plains!)
            GameObject plainsGateGo = CreateSpriteObject("City_To_Plains_Gate", buildingsGroup.transform, gateSprite, GridToLocal(cx, 47.5f), 1.08f, 0);
            SpriteRenderer pgSr = plainsGateGo.GetComponent<SpriteRenderer>();
            if (pgSr != null) pgSr.flipX = false; // city_gate_00.png natively faces SW, matching the southern curtain wall
            GateArchSplit25D.Apply(plainsGateGo, sortScale);
            _cachedPlainsGate = plainsGateGo.transform;
        }

        // 4b. Fortified Royal City Curtain Walls & Watchtowers enclosing [gx 7.0..45.5, gy 4.5..47.5]
        //     Wide clean openings around City_West_Gate (7.0, 26.0), City_To_Arena_Gate (45.5, 26.0) & City_To_Plains_Gate (26.0, 47.5)
        BuildCityPerimeterWalls(buildingsGroup.transform);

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
                    if (Mathf.Abs(gx - cx) <= 4 && gy >= 44) continue; // Keep SW Plains gate approach clear
                    if (gx >= 36 && gx <= 48 && gy >= 4 && gy <= 17) continue; // Keep NE Prison Keep & yard clear
                    // Keep Royal City perimeter wall line completely free of clipping trees
                    if ((gx >= 5 && gx <= 9) || (gx >= 43 && gx <= 48) || (gy >= 3 && gy <= 6) || (gy >= 45 && gy <= 49)) continue;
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

    private void BuildCityPerimeterWalls(Transform parent)
    {
        Sprite wSW = Resources.Load<Sprite>("FantasiaCity/city_wall_sw");
        Sprite wSE = Resources.Load<Sprite>("FantasiaCity/city_wall_se");
        Sprite wbSW = Resources.Load<Sprite>("FantasiaCity/city_wall_banner_sw") ?? wSW;
        Sprite wbSE = Resources.Load<Sprite>("FantasiaCity/city_wall_banner_se") ?? wSE;
        Sprite tower = Resources.Load<Sprite>("FantasiaCity/city_wall_tower");
        if (wSW == null || wSE == null) return;

        const float xW = 7.0f;
        const float xE = 45.5f;
        const float yN = 4.5f;
        const float yS = 47.5f;

        // North & South curtain walls (run along gx, SW-facing; open gap around City_To_Plains_Gate at gx=26 on yS)
        int seg = 0;
        for (float gx = xW + 1.0f; gx <= xE - 0.5f; gx += 2.0f)
        {
            bool useBanner = (seg % 3 == 1);
            Sprite ns = useBanner ? wbSW : wSW;
            CreateDepthSortedObject($"City_Wall_N_{seg}", parent, ns, GridToLocal(gx, yN), 1.0f);
            if (!(gx > 22.8f && gx < 29.2f))
            {
                CreateDepthSortedObject($"City_Wall_S_{seg}", parent, ns, GridToLocal(gx, yS), 1.0f);
            }
            seg++;
        }

        // West & East curtain walls (run along gy, SE-facing; clean openings for West Gate & Arena Gate at gy=26!)
        seg = 0;
        for (float gy = yN + 1.0f; gy <= yS - 0.5f; gy += 2.0f)
        {
            if (gy > 22.2f && gy < 29.8f) continue; // Wide opening for gatehouses at gy=26
            bool useBanner = (seg % 3 == 1);
            Sprite ew = useBanner ? wbSE : wSE;
            CreateDepthSortedObject($"City_Wall_W_{seg}", parent, ew, GridToLocal(xW, gy), 1.0f);
            CreateDepthSortedObject($"City_Wall_E_{seg}", parent, ew, GridToLocal(xE, gy), 1.0f);
            seg++;
        }

        // Corner watchtowers, gate-flanking barbican towers & interval bastion towers
        if (tower != null)
        {
            Vector2[] towers =
            {
                // 4 grand corners
                new Vector2(xW, yN), new Vector2(xE, yN),
                new Vector2(xW, yS), new Vector2(xE, yS),
                // Gate-flanking barbicans (West, East & SW Plains gate)
                new Vector2(xW, 22.6f), new Vector2(xW, 29.4f),
                new Vector2(xE, 22.6f), new Vector2(xE, 29.4f),
                new Vector2(22.6f, yS), new Vector2(29.4f, yS),
                // Interval bastion towers along North/South & West/East walls
                new Vector2(16.5f, yN), new Vector2(35.5f, yN),
                new Vector2(16.5f, yS), new Vector2(35.5f, yS),
                new Vector2(xW, 13.8f), new Vector2(xW, 38.2f),
                new Vector2(xE, 13.8f), new Vector2(xE, 38.2f),
            };
            for (int i = 0; i < towers.Length; i++)
            {
                Vector2 tp = GridToLocal(towers[i].x, towers[i].y);
                CreateSpriteObject($"City_Wall_Tower_{i + 1}", parent, tower, tp, 1.02f, -Mathf.RoundToInt(tp.y * sortScale) + 32);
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
