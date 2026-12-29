using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sunlit 64x64 isometric tribal prairie village ("Làng Nhân Mã" / Centaur Village),
/// accessed from the southwest gate of Đại Đồng Bằng Fantasia (FantasiaGrandPlains).
/// Features custom timber-and-stone Tribal Arch Gate, Grand Chieftain Pavilion, 5 round steppe
/// Yurt lodges, Sacred Bonfire plaza with Horse-Spirit Totems, Nomad Market Stalls, crystal
/// oasis spring, timber palisades, 10 interactive village residents/travelers, and 1 recruitable Centaur companion.
/// Loads all bespoke sprites directly from Assets/Resources/FantasiaCentaur/ (zero scene edits).
/// </summary>
[DisallowMultipleComponent]
public class FantasiaCentaurVillageMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Map Size (Isometric Grid)")]
    [SerializeField, Min(40)] private int mapWidth = 64;
    [SerializeField, Min(40)] private int mapHeight = 64;
    [SerializeField] private int seed = 20261299;

    [Header("Tile Spacing (2:1 Isometric)")]
    [SerializeField] private float tileStepX = 0.94f;
    [SerializeField] private float tileStepY = 0.47f;
    [SerializeField] private float sortScale = 100f;

    [Header("Key Coordinates")]
    [SerializeField] private Vector2 entryGateGrid = new Vector2(32f, 6.0f);
    [SerializeField] private Vector2 spawnGrid = new Vector2(32f, 11.5f);

    private const string GeneratedContainerName = "GeneratedCentaurVillage";
    private const string LayoutVersionTag = "CentaurVillage_v1";

    private struct BlockedEllipse
    {
        public Vector2 center;
        public float rx;
        public float ry;
        public bool Contains(Vector2 p)
        {
            float dx = (p.x - center.x) / rx;
            float dy = (p.y - center.y) / ry;
            return dx * dx + dy * dy <= 1f;
        }
    }

    private Sprite _grass0, _grass1, _pathTile, _plazaTile, _waterTile;
    private Sprite _gateSprite, _yurtSprite, _chiefHallSprite, _totemSprite;
    private Sprite _campfireSprite, _troughSprite, _palisadeSprite, _brazierSprite, _stallSprite;
    private Sprite[] _treeSprites;
    private Sprite[] _bushSprites;
    private Sprite[] _reedSprites;
    private Sprite[] _rockSprites;
    private Material _spriteMaterial;

    private Transform _cachedExitGate;
    private readonly List<Rect> _blockedRects = new List<Rect>();
    private readonly List<BlockedEllipse> _blockedEllipses = new List<BlockedEllipse>();
    private bool _boundsBuilt;

    public int MapWidth => mapWidth;
    public int MapHeight => mapHeight;
    public Vector2 SpawnLocalPosition => GridToLocal(spawnGrid.x, spawnGrid.y);
    public Vector2 CenterLocalPosition => GridToLocal(32f, 30f);

    public Vector2 ExitGateLocalPosition
    {
        get
        {
            if (_cachedExitGate == null)
                _cachedExitGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/Centaur_To_Plains_Gate");
            if (_cachedExitGate != null)
                return new Vector2(_cachedExitGate.localPosition.x, _cachedExitGate.localPosition.y);
            return GridToLocal(entryGateGrid.x, entryGateGrid.y);
        }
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

    private void Awake()
    {
        EnsureGenerated();
        _cachedExitGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/Centaur_To_Plains_Gate");
        if (_cachedExitGate != null) GateArchSplit25D.Apply(_cachedExitGate.gameObject, sortScale);
        EnsureCentaurNPCs();
        EnsureCentaurCompanion();
        _boundsBuilt = false;
        EnsureBounds();
    }

    private void EnsureGenerated()
    {
        Transform gen = transform.Find(GeneratedContainerName);
        if (gen == null || gen.Find(LayoutVersionTag) == null)
        {
            BuildVillage();
        }
    }

    private static Sprite LoadResSprite(string path, Vector2 pivot, float ppu = 100f, FilterMode filter = FilterMode.Bilinear)
    {
        Texture2D tex = Resources.Load<Texture2D>(path);
        if (tex == null) return null;
        tex.filterMode = filter;
        tex.wrapMode = TextureWrapMode.Clamp;
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, ppu);
    }

    private void LoadSprites()
    {
        _grass0 = LoadResSprite("FantasiaCentaur/centaur_grass_00", new Vector2(0.5f, 0.5f), 136f, FilterMode.Point);
        _grass1 = LoadResSprite("FantasiaCentaur/centaur_grass_01", new Vector2(0.5f, 0.5f), 136f, FilterMode.Point);
        _pathTile = LoadResSprite("FantasiaCentaur/centaur_path_00", new Vector2(0.5f, 0.5f), 136f, FilterMode.Point);
        _plazaTile = LoadResSprite("FantasiaCentaur/centaur_plaza_00", new Vector2(0.5f, 0.5f), 136f, FilterMode.Point);
        _gateSprite = LoadResSprite("FantasiaCentaur/centaur_gate_ne", new Vector2(0.5f, 0.14f), 80f);
        _yurtSprite = LoadResSprite("FantasiaCentaur/centaur_yurt_00", new Vector2(0.5f, 0.18f), 82f);
        _chiefHallSprite = LoadResSprite("FantasiaCentaur/centaur_chief_hall", new Vector2(0.5f, 0.19f), 80f);
        _totemSprite = LoadResSprite("FantasiaCentaur/centaur_totem_00", new Vector2(0.5f, 0.09f), 96f);
        _campfireSprite = LoadResSprite("FantasiaCentaur/centaur_campfire_00", new Vector2(0.5f, 0.25f), 88f);
        _troughSprite = LoadResSprite("FantasiaCentaur/centaur_trough_00", new Vector2(0.5f, 0.22f), 98f);
        _palisadeSprite = LoadResSprite("FantasiaCentaur/centaur_palisade_00", new Vector2(0.5f, 0.15f), 84f);
        _brazierSprite = LoadResSprite("FantasiaCentaur/centaur_brazier_00", new Vector2(0.5f, 0.11f), 96f);
        _stallSprite = LoadResSprite("FantasiaCentaur/centaur_stall_00", new Vector2(0.5f, 0.16f), 88f);

        FantasiaForestMap25D forestMap = FindAnyObjectByType<FantasiaForestMap25D>(FindObjectsInactive.Include);
        FantasiaCityMap25D cityMap = FindAnyObjectByType<FantasiaCityMap25D>(FindObjectsInactive.Include);
        _waterTile = (forestMap != null && forestMap.WaterSprites != null && forestMap.WaterSprites.Length > 0)
            ? forestMap.WaterSprites[0]
            : Resources.Load<Sprite>("FantasiaGarden/garden_water_00");

        var trees = new List<Sprite>();
        Sprite oak = Resources.Load<Sprite>("FantasiaGarden/garden_tree_oak");
        if (oak != null) trees.Add(oak);
        if (forestMap != null && forestMap.TreeSprites != null)
        {
            int[] picks = { 0, 1, 6, 7 };
            for (int i = 0; i < picks.Length; i++)
                if (picks[i] < forestMap.TreeSprites.Length && forestMap.TreeSprites[picks[i]] != null)
                    trees.Add(forestMap.TreeSprites[picks[i]]);
        }
        _treeSprites = trees.ToArray();

        var bushes = new List<Sprite>();
        Sprite gb = Resources.Load<Sprite>("FantasiaGarden/garden_bush_empty");
        Sprite gbe = Resources.Load<Sprite>("FantasiaGarden/garden_bush_berry");
        if (gb != null) bushes.Add(gb);
        if (gbe != null) bushes.Add(gbe);
        _bushSprites = bushes.ToArray();

        if (forestMap != null && forestMap.DecorSprites != null && forestMap.DecorSprites.Length > 9)
            _reedSprites = new[] { forestMap.DecorSprites[8], forestMap.DecorSprites[9] };
        if (forestMap != null && forestMap.PropSprites != null)
            _rockSprites = forestMap.PropSprites;

        if (cityMap != null)
        {
            SpriteRenderer sr = cityMap.GetComponentInChildren<SpriteRenderer>(true);
            if (sr != null) _spriteMaterial = sr.sharedMaterial;
        }
    }

    private static bool IsInSpring(float gx, float gy)
    {
        float dx = (gx - 18f) / 4.8f;
        float dy = (gy - 49.5f) / 3.2f;
        return dx * dx + dy * dy <= 1f;
    }

    public void BuildVillage()
    {
        LoadSprites();

        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        if (_grass0 == null)
        {
            Debug.LogWarning("[FantasiaCentaurVillageMap25D] Missing sprites in Assets/Resources/FantasiaCentaur/.");
            return;
        }

        GameObject root = new GameObject(GeneratedContainerName);
        root.transform.SetParent(transform, false);
        new GameObject(LayoutVersionTag).transform.SetParent(root.transform, false);

        GameObject terrain = new GameObject("Terrain");
        terrain.transform.SetParent(root.transform, false);
        GameObject props = new GameObject("StructuresAndFlora");
        props.transform.SetParent(root.transform, false);

        System.Random rng = new System.Random(seed);

        // 1. Isometric painter's order terrain
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int startX = Mathf.Max(0, sum - (mapHeight - 1));
            int endX = Mathf.Min(mapWidth - 1, sum);
            for (int gx = startX; gx <= endX; gx++)
            {
                int gy = sum - gx;
                Vector2 pos = GridToLocal(gx, gy);
                int order = -20000 + sum * 2;

                float dPlaza = Vector2.Distance(new Vector2(gx, gy), new Vector2(32f, 30f));
                bool isEntryRoad = Mathf.Abs(gx - 32f) <= 2.2f && gy >= 6 && gy <= 47;
                bool isCrossRoad = Mathf.Abs(gy - 30f) <= 2.0f && gx >= 14 && gx <= 48;
                bool isChiefPath = Vector2.Distance(new Vector2(gx, gy), new Vector2(22.5f, 25f)) <= 4.0f;

                Sprite tile;
                if (IsInSpring(gx, gy) && _waterTile != null) tile = _waterTile;
                else if (dPlaza <= 6.8f && _plazaTile != null) tile = _plazaTile;
                else if ((isEntryRoad || isCrossRoad || isChiefPath) && _pathTile != null) tile = _pathTile;
                else tile = (rng.Next(100) < 46 && _grass1 != null) ? _grass1 : _grass0;

                CreateSpriteObject($"CV_{gx}_{gy}", terrain.transform, tile, pos, 1f, order);
            }
        }

        // 2. NE Tribal Entrance Gate back to Đại Đồng Bằng Fantasia
        if (_gateSprite != null)
        {
            GameObject gateGo = CreateSpriteObject("Centaur_To_Plains_Gate", props.transform, _gateSprite, GridToLocal(entryGateGrid.x, entryGateGrid.y), 1.05f, 0);
            GateArchSplit25D.Apply(gateGo, sortScale);
            _cachedExitGate = gateGo.transform;
        }

        // Flanking timber palisade walls framing the NE entrance
        if (_palisadeSprite != null)
        {
            float[] leftXs = { 21.5f, 24.0f, 26.5f, 28.8f };
            float[] rightXs = { 35.2f, 37.5f, 40.0f, 42.5f };
            for (int i = 0; i < leftXs.Length; i++)
                CreateDepthSortedObject($"Palisade_L_{i}", props.transform, _palisadeSprite, GridToLocal(leftXs[i], entryGateGrid.y), 1.0f);
            for (int i = 0; i < rightXs.Length; i++)
                CreateDepthSortedObject($"Palisade_R_{i}", props.transform, _palisadeSprite, GridToLocal(rightXs[i], entryGateGrid.y), 1.0f);
        }

        // 3. Central Sacred Plaza: Bonfire, Twin Horse-Spirit Totems & Braziers
        if (_campfireSprite != null)
            CreateDepthSortedObject("Sacred_Bonfire", props.transform, _campfireSprite, GridToLocal(32.0f, 30.0f), 1.08f);
        if (_totemSprite != null)
        {
            CreateDepthSortedObject("Totem_W", props.transform, _totemSprite, GridToLocal(26.2f, 27.6f), 0.96f);
            CreateDepthSortedObject("Totem_E", props.transform, _totemSprite, GridToLocal(37.8f, 27.6f), 0.96f);
        }
        if (_brazierSprite != null)
        {
            Vector2[] braziers =
            {
                new Vector2(29.2f, 9.2f), new Vector2(34.8f, 9.2f),
                new Vector2(26.5f, 33.8f), new Vector2(37.5f, 33.8f),
                new Vector2(29.2f, 23.5f), new Vector2(34.8f, 23.5f),
            };
            for (int i = 0; i < braziers.Length; i++)
                CreateDepthSortedObject($"Centaur_Brazier_{i + 1}", props.transform, _brazierSprite, GridToLocal(braziers[i].x, braziers[i].y), 0.88f);
        }

        // 4. Grand Chieftain Pavilion (NW terrace overlooking the sacred plaza)
        if (_chiefHallSprite != null)
            CreateDepthSortedObject("Centaur_Chief_Hall", props.transform, _chiefHallSprite, GridToLocal(19.5f, 20.5f), 1.08f);

        // 5. Five Tribal Round Yurt Lodges spaced around the prairie clearing
        Vector2[] yurts =
        {
            new Vector2(44.5f, 17.5f),
            new Vector2(48.0f, 30.5f),
            new Vector2(17.5f, 37.5f),
            new Vector2(34.5f, 47.0f),
            new Vector2(45.5f, 43.0f),
        };
        if (_yurtSprite != null)
        {
            for (int i = 0; i < yurts.Length; i++)
                CreateDepthSortedObject($"Centaur_Yurt_{i + 1}", props.transform, _yurtSprite, GridToLocal(yurts[i].x, yurts[i].y), 0.98f);
        }

        // 6. Rustic drinking troughs beside lodges
        if (_troughSprite != null)
        {
            Vector2[] troughs =
            {
                new Vector2(42.0f, 21.0f),
                new Vector2(20.5f, 40.5f),
                new Vector2(42.5f, 46.2f),
            };
            for (int i = 0; i < troughs.Length; i++)
                CreateDepthSortedObject($"Centaur_Trough_{i + 1}", props.transform, _troughSprite, GridToLocal(troughs[i].x, troughs[i].y), 0.86f);
        }

        // 7. Nomad Market Stalls on the east side of the plaza
        if (_stallSprite != null)
        {
            CreateDepthSortedObject("Centaur_Stall_1", props.transform, _stallSprite, GridToLocal(40.2f, 24.8f), 0.94f);
            CreateDepthSortedObject("Centaur_Stall_2", props.transform, _stallSprite, GridToLocal(42.6f, 31.8f), 0.94f);
        }

        // 8. Reeds around the crystal oasis spring
        if (_reedSprites != null && _reedSprites.Length > 0)
        {
            for (int i = 0; i < 12; i++)
            {
                float ang = i * Mathf.PI * 2f / 12f;
                float rx = 18f + Mathf.Cos(ang) * 5.2f;
                float ry = 49.5f + Mathf.Sin(ang) * 3.6f;
                Sprite rsp = _reedSprites[i % _reedSprites.Length];
                if (rsp != null)
                    CreateDepthSortedObject($"Spring_Reed_{i}", props.transform, rsp, GridToLocal(rx, ry), 0.62f + (float)rng.NextDouble() * 0.16f);
            }
        }

        // 9. Natural oak treeline bordering the village (open at NE gate apron)
        if (_treeSprites != null && _treeSprites.Length > 0)
        {
            for (int gx = 2; gx < mapWidth - 2; gx += 3)
            {
                for (int gy = 2; gy < mapHeight - 2; gy += 3)
                {
                    bool onBorder = gx <= 7 || gx >= mapWidth - 8 || gy <= 6 || gy >= mapHeight - 7;
                    if (!onBorder) continue;
                    if (gx >= 20 && gx <= 44 && gy <= 10) continue; // Keep NE palisade & gate open
                    float jx = (float)(rng.NextDouble() - 0.5) * 0.9f;
                    float jy = (float)(rng.NextDouble() - 0.5) * 0.9f;
                    CreateDepthSortedObject($"BorderTree_{gx}_{gy}", props.transform, _treeSprites[rng.Next(_treeSprites.Length)], GridToLocal(gx + jx, gy + jy), 1.15f + (float)rng.NextDouble() * 0.38f);
                }
            }
        }

        // Scattered meadow bushes & small boulders away from roads/plaza/buildings
        for (int gx = 10; gx < mapWidth - 10; gx += 7)
        {
            for (int gy = 14; gy < mapHeight - 10; gy += 7)
            {
                if (Mathf.Abs(gx - 32f) <= 7f || Mathf.Abs(gy - 30f) <= 6f) continue;
                if (Vector2.Distance(new Vector2(gx, gy), new Vector2(19.5f, 20.5f)) < 8f) continue;
                if (IsInSpring(gx, gy)) continue;
                bool nearYurt = false;
                for (int y = 0; y < yurts.Length; y++)
                    if (Vector2.Distance(new Vector2(gx, gy), yurts[y]) < 6.5f) { nearYurt = true; break; }
                if (nearYurt) continue;

                int roll = rng.Next(100);
                Vector2 p = GridToLocal(gx + (float)(rng.NextDouble() - 0.5) * 1.4f, gy + (float)(rng.NextDouble() - 0.5) * 1.4f);
                if (roll < 30 && _bushSprites != null && _bushSprites.Length > 0)
                    CreateDepthSortedObject($"Bush_{gx}_{gy}", props.transform, _bushSprites[rng.Next(_bushSprites.Length)], p, 0.68f);
                else if (roll >= 30 && roll < 48 && _rockSprites != null && _rockSprites.Length > 0)
                    CreateDepthSortedObject($"Rock_{gx}_{gy}", props.transform, _rockSprites[rng.Next(_rockSprites.Length)], p, 0.68f);
            }
        }

        _boundsBuilt = false;
        EnsureBounds();
    }

    private void EnsureCentaurNPCs()
    {
        if (transform.Find("CentaurGoldCommander_NPC") != null) return;

        PlayerMover25D mover = FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        PlayerInventoryStatus25D inv = FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        Transform pTf = mover != null ? mover.transform : null;

        // 1. Red-Armor Spear Guard — NE Gate Left Flank
        SpawnCentaurFromSheet("CentaurGateGuard_L", "Vệ Binh Xích Giáp", "[E] Vệ Binh Xích Giáp",
            "FantasiaCentaur/Residents/Centaur_06_RedSpear",
            CentaurVillagerNPC25D.RoleMode.GateGuard, 28.5f, 11.2f, 0, 0.66f, pTf, inv, hud,
            new[]
            {
                "Vệ Binh Xích Giáp: Chào mừng lữ khách từ Đại Đồng Bằng tới Làng Nhân Mã!",
                "Vệ Binh Xích Giáp: Cổng Đông Bắc luôn có hai chiến binh canh giữ suốt ngày đêm."
            });

        // 2. Blue-Banner Knight Guard — NE Gate Right Flank
        SpawnCentaurFromSheet("CentaurGateGuard_R", "Thủ Kỳ Nhân Mã", "[E] Thủ Kỳ Nhân Mã",
            "FantasiaCentaur/Residents/Centaur_04_BannerKnight",
            CentaurVillagerNPC25D.RoleMode.GateGuard, 35.5f, 11.2f, 0, 0.68f, pTf, inv, hud,
            new[]
            {
                "Thủ Kỳ Nhân Mã: Dưới lá cờ xanh của bộ tộc, không một kẻ xâm phạm nào dám bén mảng lại gần!",
                "Thủ Kỳ Nhân Mã: Tiến thẳng vào quảng trường Lửa Thiêng nếu ngươi muốn gặp Thống Lĩnh Kim Giáp và Công Chúa."
            });

        // 3. Golden-Armor Commander — NW Grand Chieftain Pavilion Courtyard
        SpawnCentaurFromSheet("CentaurGoldCommander_NPC", "Thống Lĩnh Kim Giáp", "[E] Thống Lĩnh Kim Giáp",
            "FantasiaCentaur/Residents/Centaur_08_GoldCommander",
            CentaurVillagerNPC25D.RoleMode.Elder, 22.5f, 25.5f, 1, 0.72f, pTf, inv, hud,
            new[]
            {
                "Thống Lĩnh Kim Giáp: Ta chỉ huy đội cận vệ thảo nguyên bảo vệ Làng Nhân Mã. Chào đón ngươi, người bạn phương xa!",
                "Thống Lĩnh Kim Giáp: Phía đông nam là Rừng Rậm Amazon, nơi một chiến binh của tộc ta đang trấn giữ cổng rừng.",
                "Thống Lĩnh Kim Giáp: Hãy nghỉ ngơi bên bếp Lửa Thiêng và chuẩn bị thật kỹ trước khi băng qua Đại Đồng Bằng!"
            });

        // 4. Crowned Royal Lancer Princess — Beside Chief Pavilion
        SpawnCentaurFromSheet("CentaurPrincess_NPC", "Công Chúa Nhân Mã", "[E] Công Chúa Nhân Mã",
            "FantasiaCentaur/Residents/Centaur_02_RoyalPrincess",
            CentaurVillagerNPC25D.RoleMode.Elder, 25.8f, 23.0f, 1, 0.68f, pTf, inv, hud,
            new[]
            {
                "Công Chúa Nhân Mã: Rất vui được gặp ngươi tại vương thôn thảo nguyên này!",
                "Công Chúa Nhân Mã: Thanh trường thương này được truyền lại qua ba đời hoàng tộc Nhân Mã.",
                "Công Chúa Nhân Mã: Nếu ngươi ghé qua Đại Đồng Bằng vào lúc hoàng hôn, gió đồng cỏ nơi đó đẹp đến nghẹt thở đấy."
            });

        // 5. Red-Uniform Courier Merchant — Nomad Market Stall 1 (sells potions for G)
        SpawnCentaurFromSheet("CentaurMerchant_NPC", "Sứ Giả Thảo Nguyên", "[E] Sứ Giả Thảo Nguyên",
            "FantasiaCentaur/Residents/Centaur_05_RedCourier",
            CentaurVillagerNPC25D.RoleMode.Merchant, 40.6f, 27.6f, 0, 0.66f, pTf, inv, hud,
            new[]
            {
                "Sứ Giả Thảo Nguyên: Ta vừa phi ngựa chuyển thư và dược thảo tươi từ khắp vùng về! Mua bình máu bằng Vàng Fantasia (G) nhé?",
                "Sứ Giả Thảo Nguyên: Hôm nay hàng về nhiều lắm, mang theo vài lọ dự phòng trên đường phiêu lưu là chắc ăn nhất!"
            });

        // 6. Checkered-Barding Jousting Knight — South Plaza Patrol
        SpawnCentaurFromSheet("CentaurJoustKnight_NPC", "Kỵ Sĩ Giải Đấu", "[E] Kỵ Sĩ Giải Đấu",
            "FantasiaCentaur/Residents/Centaur_03_JoustKnight",
            CentaurVillagerNPC25D.RoleMode.Villager, 32.0f, 38.5f, 0, 0.67f, pTf, inv, hud,
            new[]
            {
                "Kỵ Sĩ Giải Đấu: Ta đang tập luyện cho giải đấu thương hằng năm của bộ tộc!",
                "Kỵ Sĩ Giải Đấu: Đấu trường Hoàng gia bên Kinh thành rất náo nhiệt, hôm nào rảnh ta cũng muốn sang tỉ thí."
            },
            new[] { GridToLocal(30.5f, 38.0f), GridToLocal(34.5f, 41.0f) });

        // 7. Silver-Plate Veteran Knight — SE Stall & Forge Side
        SpawnCentaurFromSheet("CentaurVeteran_NPC", "Hiệp Sĩ Thiết Giáp", "[E] Hiệp Sĩ Thiết Giáp",
            "FantasiaCentaur/Residents/Centaur_07_SteelVeteran",
            CentaurVillagerNPC25D.RoleMode.Villager, 43.2f, 34.8f, 0, 0.68f, pTf, inv, hud,
            new[]
            {
                "Hiệp Sĩ Thiết Giáp: Bộ giáp bạc này đã cùng ta đi qua hàng chục trận bảo vệ thảo nguyên.",
                "Hiệp Sĩ Thiết Giáp: Giữ vững nhịp thở và bước chạy, ngươi sẽ không bao giờ gục ngã giữa chiến trận."
            });

        // 8. Curly Blonde Silver-Armor Noblewoman — West Plaza (gentle stroll)
        SpawnCentaurFromSheet("CentaurSilverFlower_NPC", "Tiểu Thư Hoa Tuyết", "[E] Tiểu Thư Hoa Tuyết",
            "FantasiaCentaur/Residents/Centaur_01_SilverFlower",
            CentaurVillagerNPC25D.RoleMode.Villager, 23.6f, 35.0f, 1, 0.66f, pTf, inv, hud,
            new[]
            {
                "Tiểu Thư Hoa Tuyết: Bông hoa cài tóc này là quà từ khu vườn phía bắc. Ngươi thấy hợp với bộ giáp trắng của ta không?",
                "Tiểu Thư Hoa Tuyết: Ánh lửa trại giữa quảng trường lúc hoàng hôn khiến cả ngôi làng ấm áp lắm."
            },
            new[] { GridToLocal(22.5f, 34.5f), GridToLocal(25.2f, 36.8f) });

        // 9. Blonde Elf-Ear Noble Maid — NE Yurt Courtyard
        SpawnCentaurFromSheet("CentaurNobleMaid_NPC", "Quý Cô Thảo Nguyên", "[E] Quý Cô Thảo Nguyên",
            "FantasiaCentaur/Residents/Centaur_09_NobleMaid",
            CentaurVillagerNPC25D.RoleMode.Villager, 39.2f, 21.0f, 0, 0.66f, pTf, inv, hud,
            new[]
            {
                "Quý Cô Thảo Nguyên: Chào buổi sáng! Ta đang chăm lo lều khách và máng nước sạch cho các chiến binh trở về.",
                "Quý Cô Thảo Nguyên: Làng Nhân Mã luôn rộng cửa chào đón những vị khách lịch thiệp như ngươi!"
            });

        // 10. Blue-Cape Blonde Human Traveler — strolls all 4 directions around the Sacred Bonfire plaza
        SpawnCentaurFromSheet("CentaurBlueCapeTraveler_NPC", "Lữ Khách Áo Choàng Lam", "[E] Lữ Khách Áo Choàng Lam",
            "FantasiaCentaur/Residents/Centaur_10_BlueCapeTraveler",
            CentaurVillagerNPC25D.RoleMode.Villager, 32.0f, 34.4f, 0, 0.50f, pTf, inv, hud,
            new[]
            {
                "Lữ Khách Áo Choàng Lam: Chào cậu! Tớ từ Kinh thành băng qua Đại Đồng Bằng ghé thăm Làng Nhân Mã đấy.",
                "Lữ Khách Áo Choàng Lam: Không khí thảo nguyên ở đây trong lành, dạo quanh bếp Lửa Thiêng thích thật!",
                "Lữ Khách Áo Choàng Lam: Cư dân Nhân Mã tuy nghiêm nghị khi canh gác nhưng lại rất hiếu khách với lữ khách."
            },
            new[]
            {
                GridToLocal(32.0f, 34.4f),
                GridToLocal(35.6f, 29.6f),
                GridToLocal(32.0f, 25.8f),
                GridToLocal(28.8f, 29.6f),
            });
    }

    private void EnsureCentaurCompanion()
    {
        if (transform.Find("CentaurCompanion_NPC") != null) return;
        Texture2D walkTex = Resources.Load<Texture2D>("FantasiaCentaur/CentaurCompanion_WalkSheet");
        Texture2D atkTex = Resources.Load<Texture2D>("FantasiaCentaur/CentaurCompanion_AttackSheet");
        if (walkTex == null || atkTex == null) return;

        // CompanionNPC25D expects 8x4 row order: 0=SE, 1=SW, 2=NE, 3=NW (matches raw sheet layout).
        Sprite[][] walkRows = SliceCentaurSheetWithPivot(walkTex, new Vector2(0.5f, 7f / 189f), 120f);
        Sprite[][] atkRows = SliceCentaurSheetWithPivot(atkTex, new Vector2(0.5f, 7f / 189f), 120f);

        GameObject go = new GameObject("CentaurCompanion_NPC");
        go.transform.SetParent(transform, false);
        // Open sunlit entry avenue between NE gate spawn (32, 11.5) and Sacred Bonfire plaza (32, 30).
        Vector2 lp = GridToLocal(34.0f, 17.5f);
        go.transform.localPosition = new Vector3(lp.x, lp.y, 0f);
        go.transform.localScale = Vector3.one * 0.68f;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = walkRows[1][0]; // SW facing down-left along the entry road
        if (_spriteMaterial != null) sr.sharedMaterial = _spriteMaterial;
        sr.sortingOrder = -Mathf.RoundToInt(lp.y * sortScale);

        PlayerMover25D mover = FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        PlayerInventoryStatus25D inv = FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);

        CompanionNPC25D comp = go.AddComponent<CompanionNPC25D>();
        comp.ConfigureCombatCompanion(
            "Nữ Kiếm Khách Nhân Mã",
            "[E] Nữ Kiếm Khách Nhân Mã",
            walkRows[0], walkRows[1], walkRows[2], walkRows[3],
            atkRows[0], atkRows[1], atkRows[2], atkRows[3],
            mover != null ? mover.transform : null,
            inv, hud,
            customAttackDamage: 22,
            customMoveSpeed: 2.25f,
            customAttackRange: 1.22f,
            customAttackCooldown: 0.98f,
            customRecruitMsg: "Được thôi! Bốn vó thảo nguyên và thanh loan đao của ta sẽ phi nước đại sát cánh bảo vệ ngươi khắp Fantasia!",
            customDialogue: new[]
            {
                "Nữ Kiếm Khách Nhân Mã: Chào lữ khách! Ta là chiến binh tự do của Làng Nhân Mã, chuyên săn quái quanh thảo nguyên và bìa rừng.",
                "Nữ Kiếm Khách Nhân Mã: Thanh loan đao và bộ cung sau lưng giúp ta ứng chiến nhanh gọn trong mọi trận phục kích.",
                "Nữ Kiếm Khách Nhân Mã: Nếu ngươi cần thêm một đồng đội dũng mãnh phi cùng tổ đội, cứ lên tiếng mời ta nhé!"
            });
    }

    private static Sprite[][] SliceCentaurSheetWithPivot(Texture2D tex, Vector2 pivot, float ppu)
    {
        int cw = tex.width / 8;
        int ch = tex.height / 4;
        Sprite[][] rows = new Sprite[4][];
        for (int r = 0; r < 4; r++)
        {
            rows[r] = new Sprite[8];
            int y = (3 - r) * ch;
            for (int c = 0; c < 8; c++)
                rows[r][c] = Sprite.Create(tex, new Rect(c * cw, y, cw, ch), pivot, ppu);
        }
        return rows;
    }

    private Sprite[][] SliceCentaurSheet(string resourcePath)
    {
        Texture2D tex = Resources.Load<Texture2D>(resourcePath);
        if (tex == null) return null;
        int cw = tex.width / 8;
        int ch = tex.height / 4;
        Sprite[][] rows = new Sprite[4][];
        // Normalized 1344x756 (8x4) row order: 0=SW, 1=SE, 2=NE, 3=NW
        for (int r = 0; r < 4; r++)
        {
            rows[r] = new Sprite[8];
            int y = (3 - r) * ch;
            for (int c = 0; c < 8; c++)
                rows[r][c] = Sprite.Create(tex, new Rect(c * cw, y, cw, ch), new Vector2(0.5f, 6f / 189f), 120f);
        }
        return rows;
    }

    private void SpawnCentaurFromSheet(
        string goName, string displayName, string prompt, string sheetResPath,
        CentaurVillagerNPC25D.RoleMode mode, float gx, float gy, int defaultFacing, float scale,
        Transform player, PlayerInventoryStatus25D inv, GameHUD25D hud,
        string[] lines, Vector2[] waypoints = null)
    {
        Sprite[][] rows = SliceCentaurSheet(sheetResPath);
        if (rows == null) return;
        SpawnCentaur(goName, displayName, prompt, mode, gx, gy, defaultFacing, Color.white, scale, rows, player, inv, hud, lines, waypoints);
    }

    private void SpawnCentaur(
        string goName, string displayName, string prompt, CentaurVillagerNPC25D.RoleMode mode,
        float gx, float gy, int defaultFacing, Color tint, float scale,
        Sprite[][] rows, Transform player, PlayerInventoryStatus25D inv, GameHUD25D hud,
        string[] lines, Vector2[] waypoints = null)
    {
        GameObject go = new GameObject(goName);
        go.transform.SetParent(transform, false);
        Vector2 lp = GridToLocal(gx, gy);
        go.transform.localPosition = new Vector3(lp.x, lp.y, 0f);
        go.transform.localScale = Vector3.one * scale;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        if (_spriteMaterial != null) sr.sharedMaterial = _spriteMaterial;
        sr.sortingOrder = -Mathf.RoundToInt(lp.y * sortScale);

        CentaurVillagerNPC25D npc = go.AddComponent<CentaurVillagerNPC25D>();
        npc.Configure(displayName, prompt, mode, defaultFacing, tint,
            rows[0], rows[1], rows[2], rows[3],
            player, inv, hud, lines, waypoints);
    }

    private void EnsureBounds()
    {
        if (_boundsBuilt) return;
        _blockedRects.Clear();
        _blockedEllipses.Clear();

        // Flanking NE palisade walls (leave gate corridor gx 29.2..34.8 wide open!)
        _blockedRects.Add(new Rect(20.0f, 4.8f, 9.4f, 2.4f));
        _blockedRects.Add(new Rect(34.6f, 4.8f, 9.4f, 2.4f));

        List<Vector2> protectedPts = new List<Vector2> { SpawnLocalPosition, ExitGateLocalPosition, GridToLocal(27.5f, 32.5f) };
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform ch = transform.GetChild(i);
            if (ch.name == GeneratedContainerName) continue;
            if (ch.GetComponent<SpriteRenderer>() != null || ch.GetComponent<TeleportPillar25D>() != null)
                protectedPts.Add(new Vector2(ch.localPosition.x, ch.localPosition.y));
        }

        Transform props = transform.Find(GeneratedContainerName + "/StructuresAndFlora");
        if (props != null)
        {
            for (int i = 0; i < props.childCount; i++)
            {
                Transform ch = props.GetChild(i);
                string n = ch.name;
                Vector2 p = new Vector2(ch.localPosition.x, ch.localPosition.y);
                float s = Mathf.Max(0.3f, Mathf.Abs(ch.localScale.x));

                if (n == "Centaur_Chief_Hall")
                    TryAddEllipse(p + new Vector2(0f, 0.25f * s), 1.35f * s, 0.65f * s, protectedPts);
                else if (n.StartsWith("Centaur_Yurt_"))
                    TryAddEllipse(p + new Vector2(0f, 0.20f * s), 1.05f * s, 0.52f * s, protectedPts);
                else if (n == "Sacred_Bonfire")
                    TryAddEllipse(p + new Vector2(0f, 0.05f), 0.55f, 0.28f, protectedPts);
                else if (n.StartsWith("Totem_"))
                    TryAddEllipse(p + new Vector2(0f, 0.04f), 0.22f, 0.12f, protectedPts);
                else if (n.StartsWith("Centaur_Stall_"))
                    TryAddEllipse(p + new Vector2(0f, 0.08f * s), 0.66f * s, 0.30f * s, protectedPts);
                else if (n.StartsWith("Centaur_Trough_"))
                    TryAddEllipse(p + new Vector2(0f, 0.05f * s), 0.45f * s, 0.22f * s, protectedPts);
                else if (n.StartsWith("Centaur_Brazier_"))
                    TryAddEllipse(p + new Vector2(0f, 0.03f * s), 0.20f * s, 0.11f * s, protectedPts);
                else if (n.StartsWith("BorderTree_"))
                    TryAddEllipse(p + new Vector2(0f, 0.05f * s), 0.34f * s, 0.18f * s, protectedPts);
                else if (n.StartsWith("Bush_") || n.StartsWith("Rock_"))
                    TryAddEllipse(p + new Vector2(0f, 0.04f * s), 0.28f * s, 0.15f * s, protectedPts);
            }
        }
        _boundsBuilt = true;
    }

    private void TryAddEllipse(Vector2 center, float rx, float ry, List<Vector2> protectedPts)
    {
        float padRx = rx + 0.14f;
        float padRy = ry + 0.10f;
        for (int i = 0; i < protectedPts.Count; i++)
        {
            Vector2 pt = protectedPts[i];
            float dx = (pt.x - center.x) / padRx;
            float dy = (pt.y - center.y) / padRy;
            if (dx * dx + dy * dy <= 1f) return;
        }
        _blockedEllipses.Add(new BlockedEllipse { center = center, rx = rx, ry = ry });
    }

    public bool IsWalkableLocal(Vector2 localPos)
    {
        EnsureBounds();
        Vector2 g = LocalToGrid(localPos);
        bool inGateCorridor = Mathf.Abs(g.x - entryGateGrid.x) <= 2.6f && g.y <= 12f;
        float minY = inGateCorridor ? 5.2f : 7.4f;
        if (g.x < 7.0f || g.x > mapWidth - 7.0f || g.y < minY || g.y > mapHeight - 7.0f) return false;
        if (IsInSpring(g.x, g.y)) return false;
        for (int i = 0; i < _blockedRects.Count; i++)
            if (_blockedRects[i].Contains(g)) return false;
        for (int i = 0; i < _blockedEllipses.Count; i++)
            if (_blockedEllipses[i].Contains(localPos)) return false;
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

    private GameObject CreateSpriteObject(string objName, Transform parent, Sprite sprite, Vector2 localPos, float scale, int sortingOrder)
    {
        GameObject go = new GameObject(objName);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);
        go.transform.localScale = Vector3.one * scale;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        if (_spriteMaterial != null) sr.sharedMaterial = _spriteMaterial;
        sr.sortingOrder = sortingOrder;
        return go;
    }

    private GameObject CreateDepthSortedObject(string objName, Transform parent, Sprite sprite, Vector2 localPos, float scale)
    {
        int order = -Mathf.RoundToInt(localPos.y * sortScale);
        return CreateSpriteObject(objName, parent, sprite, localPos, scale, order);
    }
}
