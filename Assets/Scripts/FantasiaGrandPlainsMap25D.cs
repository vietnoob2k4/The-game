using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// MASSIVE 128x128 open isometric grassland plain ("Đại Đồng Bằng Fantasia") accessed from
/// the southwest gate (City_To_Plains_Gate) of Kinh thành Fantasia.
/// Vast open grassland plain ("Đại Đồng Bằng Fantasia") accessed from the southwest gate of Kinh thành Fantasia,
/// featuring the SE Slime Colony, SW Centaur Village gate, and a recruitable Arcane Witch companion.
/// Reuses existing sprites from FantasiaCityMap25D, FantasiaForestMap25D, Resources/FantasiaCity
/// and Resources/FantasiaGarden — zero new art assets or manual scene wiring required.
/// </summary>
[DisallowMultipleComponent]
public class FantasiaGrandPlainsMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Map Size (Huge Open Plain)")]
    [SerializeField, Min(64)] private int mapWidth = 128;
    [SerializeField, Min(64)] private int mapHeight = 128;
    [SerializeField] private int seed = 20261230;

    [Header("Tile Spacing (2:1 Isometric)")]
    [SerializeField] private float tileStepX = 0.94f;
    [SerializeField] private float tileStepY = 0.47f;
    [SerializeField] private float sortScale = 100f;

    [Header("Key Coordinates")]
    [SerializeField] private Vector2 entryGateGrid = new Vector2(64f, 8.0f);
    [SerializeField] private Vector2 spawnGrid = new Vector2(64f, 13.5f);
    [SerializeField] private Vector2 centaurGateGrid = new Vector2(64f, 120.0f);
    [SerializeField] private Vector2 vanXuanGateGrid = new Vector2(8.0f, 64.0f);
    [SerializeField] private Vector2 amazonGateGrid = new Vector2(120.0f, 64.0f);

    private const string GeneratedContainerName = "GeneratedGrandPlains";
    private const string LayoutVersionTag = "GrandPlains_v6_CityWalls";
    private const string SlimeContainerName = "SlimeColony";

    // Dedicated Southeast corner ("Đầm Slime") — keeps the rest of the 128x128 plain wide open!
    private static readonly Vector2[] BlueSlimeGridSpots =
    {
        new Vector2(90f, 92f),
        new Vector2(96f, 89f),
        new Vector2(104f, 88f),
        new Vector2(111f, 93f),
        new Vector2(89f, 101f),
        new Vector2(112f, 102f),
        new Vector2(94f, 109f),
        new Vector2(106f, 110f),
    };
    private static readonly Vector2 RedSlimeBossGridSpot = new Vector2(101f, 100f);

    private struct PondDef
    {
        public float cx, cy, rx, ry;
        public PondDef(float cx, float cy, float rx, float ry)
        {
            this.cx = cx; this.cy = cy; this.rx = rx; this.ry = ry;
        }
    }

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

    private static readonly PondDef[] OasisPonds =
    {
        new PondDef(28f, 34f, 4.6f, 3.2f),
        new PondDef(98f, 42f, 4.4f, 3.0f),
        new PondDef(44f, 96f, 5.0f, 3.5f),
    };

    private Sprite _grassA;
    private Sprite _grassB;
    private Sprite _grassC;
    private Sprite _pathTile;
    private Sprite _cobbleTile;
    private Sprite _waterTile;
    private Sprite _gateSprite;
    private Sprite _wallSW;
    private Sprite _wallBannerSW;
    private Sprite _towerSprite;
    private Sprite _lampSprite;
    private Sprite _signSprite;
    private Sprite _monumentSprite;
    private Sprite[] _treeSprites;
    private Sprite[] _rockSprites;
    private Sprite[] _bushSprites;
    private Sprite[] _flowerSprites;
    private Sprite[] _reedSprites;
    private Material _spriteMaterial;

    private Transform _cachedExitGate;
    private Transform _cachedCentaurGate;
    private Transform _cachedVanXuanGate;
    private Transform _cachedAmazonGate;
    private Sprite _centaurGateSprite;
    private Sprite _centaurPalisadeSprite;
    private Sprite _centaurWallSW;
    private Sprite _centaurWallBannerSW;
    private Sprite _centaurTowerSprite;
    private Sprite _centaurBrazierSprite;
    private Sprite _vanXuanGateSprite;
    private Sprite _vanXuanWallSE;
    private Sprite _vanXuanWallBannerSE;
    private Sprite _vanXuanTowerSprite;
    private Sprite _vanXuanLanternSprite;
    private Sprite _vanXuanDaoPotSprite;
    private Sprite _vanXuanMaiPotSprite;
    private Sprite _vanXuanQuatPotSprite;
    private Sprite _amazonGateSprite;
    private Sprite _amazonWallSE;
    private Sprite _amazonWallBannerSE;
    private Sprite _amazonTowerSprite;
    private Sprite _amazonTotemSprite;
    private Sprite _amazonPillarSprite;
    private Sprite _amazonBrazierSprite;
    private Sprite _amazonPalmSprite;
    private readonly List<Rect> _blockedRects = new List<Rect>();
    private readonly List<BlockedEllipse> _blockedEllipses = new List<BlockedEllipse>();
    private bool _boundsBuilt;

    public int MapWidth => mapWidth;
    public int MapHeight => mapHeight;
    public Vector2 SpawnLocalPosition => GridToLocal(spawnGrid.x, spawnGrid.y);
    public Vector2 CenterLocalPosition => GridToLocal(mapWidth * 0.5f, mapHeight * 0.5f);

    public Vector2 ExitGateLocalPosition
    {
        get
        {
            if (_cachedExitGate == null)
                _cachedExitGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/Plains_To_City_Gate");
            if (_cachedExitGate != null)
                return new Vector2(_cachedExitGate.localPosition.x, _cachedExitGate.localPosition.y);
            return GridToLocal(entryGateGrid.x, entryGateGrid.y);
        }
    }

    public Vector2 CentaurGateLocalPosition
    {
        get
        {
            if (_cachedCentaurGate == null)
                _cachedCentaurGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/Plains_To_Centaur_Gate");
            if (_cachedCentaurGate != null)
                return new Vector2(_cachedCentaurGate.localPosition.x, _cachedCentaurGate.localPosition.y);
            return GridToLocal(centaurGateGrid.x, centaurGateGrid.y);
        }
    }

    public Vector2 CentaurExitSpawnLocalPosition => GridToLocal(centaurGateGrid.x, centaurGateGrid.y - 5.5f);

    public Vector2 VanXuanGateLocalPosition
    {
        get
        {
            if (_cachedVanXuanGate == null)
                _cachedVanXuanGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/Plains_To_VanXuan_Gate");
            if (_cachedVanXuanGate != null)
                return new Vector2(_cachedVanXuanGate.localPosition.x, _cachedVanXuanGate.localPosition.y);
            return GridToLocal(vanXuanGateGrid.x, vanXuanGateGrid.y);
        }
    }

    public Vector2 VanXuanExitSpawnLocalPosition => GridToLocal(vanXuanGateGrid.x + 5.5f, vanXuanGateGrid.y);

    public Vector2 AmazonGateLocalPosition
    {
        get
        {
            if (_cachedAmazonGate == null)
                _cachedAmazonGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/Plains_To_Amazon_Gate");
            if (_cachedAmazonGate != null)
                return new Vector2(_cachedAmazonGate.localPosition.x, _cachedAmazonGate.localPosition.y);
            return GridToLocal(amazonGateGrid.x, amazonGateGrid.y);
        }
    }

    public Vector2 AmazonExitSpawnLocalPosition => GridToLocal(amazonGateGrid.x - 7.5f, amazonGateGrid.y);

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
        _cachedExitGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/Plains_To_City_Gate");
        if (_cachedExitGate != null) GateArchSplit25D.Apply(_cachedExitGate.gameObject, sortScale);
        _cachedCentaurGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/Plains_To_Centaur_Gate");
        if (_cachedCentaurGate != null) GateArchSplit25D.Apply(_cachedCentaurGate.gameObject, sortScale);
        _cachedVanXuanGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/Plains_To_VanXuan_Gate");
        if (_cachedVanXuanGate != null) GateArchSplit25D.Apply(_cachedVanXuanGate.gameObject, sortScale);
        _cachedAmazonGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/Plains_To_Amazon_Gate");
        if (_cachedAmazonGate != null) GateArchSplit25D.Apply(_cachedAmazonGate.gameObject, sortScale);
        _boundsBuilt = false;
        EnsureBounds();
        EnsureSlimeColony();
        EnsureWitchCompanion();
    }

    private void EnsureWitchCompanion()
    {
        if (transform.Find("GrandPlainsWitch_NPC") != null) return;
        Texture2D walkTex = Resources.Load<Texture2D>("FantasiaGrandPlains/GrandPlainsWitch_WalkSheet");
        Texture2D atkTex = Resources.Load<Texture2D>("FantasiaGrandPlains/GrandPlainsWitch_AttackSheet");
        if (walkTex == null || atkTex == null) return;

        // CompanionNPC25D expects 8x4 row order: 0=SE, 1=SW, 2=NE, 3=NW (matches raw sheet layout).
        Sprite[][] walkRows = SliceSheet8x4(walkTex, new Vector2(0.5f, 6f / 189f), 120f);
        Sprite[][] atkRows = SliceSheet8x4(atkTex, new Vector2(0.5f, 6f / 189f), 120f);

        GameObject go = new GameObject("GrandPlainsWitch_NPC");
        go.transform.SetParent(transform, false);
        // Open sunlit apron beside the NE entry road, fully clear of lamps, signs & trees.
        Vector2 lp = GridToLocal(62.2f, 17.5f);
        go.transform.localPosition = new Vector3(lp.x, lp.y, 0f);
        go.transform.localScale = Vector3.one * 0.48f;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = walkRows[1][0]; // SW facing across the grand plain
        if (_spriteMaterial == null)
        {
            FantasiaCityMap25D cityMap = FindAnyObjectByType<FantasiaCityMap25D>(FindObjectsInactive.Include);
            if (cityMap != null)
            {
                SpriteRenderer csr = cityMap.GetComponentInChildren<SpriteRenderer>(true);
                if (csr != null) _spriteMaterial = csr.sharedMaterial;
            }
        }
        if (_spriteMaterial != null) sr.sharedMaterial = _spriteMaterial;
        sr.sortingOrder = -Mathf.RoundToInt(lp.y * sortScale);

        PlayerMover25D mover = FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        PlayerInventoryStatus25D inv = FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);

        CompanionNPC25D comp = go.AddComponent<CompanionNPC25D>();
        comp.ConfigureCombatCompanion(
            "Nữ Phù Thủy Ánh Tím",
            "[E] Nữ Phù Thủy Ánh Tím",
            walkRows[0], walkRows[1], walkRows[2], walkRows[3],
            atkRows[0], atkRows[1], atkRows[2], atkRows[3],
            mover != null ? mover.transform : null,
            inv, hud,
            customAttackDamage: 24,
            customMoveSpeed: 2.08f,
            customAttackRange: 2.30f,
            customAttackCooldown: 1.25f,
            customRecruitMsg: "Thú vị đấy! Ta sẽ đồng hành cùng ngươi và dùng ma pháp ánh tím thiêu rụi lũ quái vật trên khắp Đại Đồng Bằng!",
            customDialogue: new[]
            {
                "Nữ Phù Thủy Ánh Tím: Chào lữ khách! Ta đang thu thập ma lực thảo nguyên quanh con đường dẫn xuống Đầm Slime phía đông nam.",
                "Nữ Phù Thủy Ánh Tím: Phép thuật tử tinh của ta có thể công kích từ tầm trung, rất hợp để dọn bầy Slime và hộ vệ ngươi.",
                "Nữ Phù Thủy Ánh Tím: Nếu ngươi muốn mượn sức mạnh ma pháp trong hành trình này, cứ mời ta vào tổ đội nhé!"
            });
    }

    private static Sprite[][] SliceSheet8x4(Texture2D tex, Vector2 pivot, float ppu)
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

    private static Sprite[][] SliceSlimeSheet(string resourcePath)
    {
        Texture2D tex = Resources.Load<Texture2D>(resourcePath);
        if (tex == null) return null;

        int cw = tex.width / 8;
        int ch = tex.height / 4;
        // Row order normalized in PNG: 0=SW (top), 1=SE, 2=NE, 3=NW (bottom)
        // Unity Texture2D rect.y starts from bottom: SW=3*ch, SE=2*ch, NE=1*ch, NW=0
        int[] rowY = { 3 * ch, 2 * ch, ch, 0 };
        Vector2 pivot = new Vector2(0.5f, 18f / 189f);

        Sprite[][] result = new Sprite[4][];
        for (int r = 0; r < 4; r++)
        {
            result[r] = new Sprite[8];
            for (int c = 0; c < 8; c++)
            {
                Sprite s = Sprite.Create(
                    tex,
                    new Rect(c * cw, rowY[r], cw, ch),
                    pivot,
                    120f,
                    0,
                    SpriteMeshType.FullRect
                );
                s.name = $"{resourcePath}_r{r}_c{c}";
                result[r][c] = s;
            }
        }
        return result;
    }

    private void EnsureSlimeColony()
    {
        if (transform.Find(SlimeContainerName) != null) return;

        Sprite[][] blueWalk = SliceSlimeSheet("FantasiaGrandPlains/SlimeBlueWalkSheet");
        Sprite[][] blueAtk = SliceSlimeSheet("FantasiaGrandPlains/SlimeBlueAttackSheet");
        Sprite[][] redWalk = SliceSlimeSheet("FantasiaGrandPlains/SlimeRedBossWalkSheet");
        Sprite[][] redAtk = SliceSlimeSheet("FantasiaGrandPlains/SlimeRedBossAttackSheet");
        if (blueWalk == null || redWalk == null)
        {
            Debug.LogWarning("[FantasiaGrandPlainsMap25D] Missing slime sprite sheets in Resources/FantasiaGrandPlains/.");
            return;
        }

        PlayerMover25D player = FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        PlayerInventoryStatus25D inv = FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        if (_spriteMaterial == null)
        {
            SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>(true);
            if (sr != null) _spriteMaterial = sr.sharedMaterial;
        }

        GameObject colony = new GameObject(SlimeContainerName);
        colony.transform.SetParent(transform, false);

        // 8 Blue Slimes (quái thường) clustered in the SE corner meadow
        for (int i = 0; i < BlueSlimeGridSpots.Length; i++)
        {
            SpawnSlime(
                colony.transform,
                $"SlimeBlue_{i + 1:00}",
                "Slime Xanh",
                "húc nước",
                isBoss: false,
                gridPos: BlueSlimeGridSpots[i],
                scale: 0.56f,
                hp: 55,
                damage: 9,
                exp: 35,
                gold: 60,
                speed: 1.25f,
                patrolRad: 2.0f,
                aggroRad: 3.8f,
                leashRad: 7.0f,
                hitRad: 0.72f,
                hitCd: 1.40f,
                respawnMin: 18f,
                respawnMax: 0f,
                walk: blueWalk,
                atk: blueAtk,
                player: player,
                inv: inv,
                hud: hud
            );
        }

        // 1 Crowned Red Slime Boss (Boss Slime) in the heart of the SE corner
        SpawnSlime(
            colony.transform,
            "SlimeRed_Boss",
            "Vua Slime Đỏ",
            "đâm gai đỏ",
            isBoss: true,
            gridPos: RedSlimeBossGridSpot,
            scale: 0.94f,
            hp: 650,
            damage: 28,
            exp: 450,
            gold: 800,
            speed: 1.55f,
            patrolRad: 2.6f,
            aggroRad: 5.6f,
            leashRad: 11.0f,
            hitRad: 1.05f,
            hitCd: 1.55f,
            respawnMin: 180f,
            respawnMax: 300f,
            walk: redWalk,
            atk: redAtk,
            player: player,
            inv: inv,
            hud: hud
        );
    }

    private void SpawnSlime(
        Transform parent,
        string objName,
        string displayName,
        string attackVerb,
        bool isBoss,
        Vector2 gridPos,
        float scale,
        int hp,
        int damage,
        int exp,
        int gold,
        float speed,
        float patrolRad,
        float aggroRad,
        float leashRad,
        float hitRad,
        float hitCd,
        float respawnMin,
        float respawnMax,
        Sprite[][] walk,
        Sprite[][] atk,
        PlayerMover25D player,
        PlayerInventoryStatus25D inv,
        GameHUD25D hud)
    {
        GameObject go = new GameObject(objName);
        go.transform.SetParent(parent, false);
        Vector2 lp = GridToLocal(gridPos.x, gridPos.y);
        go.transform.localPosition = new Vector3(lp.x, lp.y, 0f);
        go.transform.localScale = Vector3.one * scale;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        if (_spriteMaterial != null) sr.sharedMaterial = _spriteMaterial;

        // SliceSlimeSheet row order: 0=SW, 1=SE, 2=NE, 3=NW
        WolfEnemy25D enemy = go.AddComponent<WolfEnemy25D>();
        enemy.ConfigureRuntime(
            displayName: displayName,
            verb: attackVerb,
            boss: isBoss,
            hp: hp,
            damage: damage,
            exp: exp,
            gold: gold,
            speed: speed,
            patrolRad: patrolRad,
            aggroRad: aggroRad,
            leashRad: leashRad,
            hitRad: hitRad,
            hitCooldown: hitCd,
            respawnMin: respawnMin,
            respawnMax: respawnMax,
            walkSE: walk[1], walkSW: walk[0], walkNE: walk[2], walkNW: walk[3],
            atkSE: atk != null ? atk[1] : null,
            atkSW: atk != null ? atk[0] : null,
            atkNE: atk != null ? atk[2] : null,
            atkNW: atk != null ? atk[3] : null,
            walkFps: 8.5f,
            atkFps: 12f,
            sr: sr,
            player: player != null ? player.transform : null,
            inv: inv,
            gameHud: hud
        );
    }

    private void EnsureGenerated()
    {
        Transform gen = transform.Find(GeneratedContainerName);
        if (gen == null || gen.Find(LayoutVersionTag) == null)
        {
            BuildPlains();
        }
    }

    private void LoadExistingSprites()
    {
        FantasiaCityMap25D cityMap = FindAnyObjectByType<FantasiaCityMap25D>(FindObjectsInactive.Include);
        FantasiaForestMap25D forestMap = FindAnyObjectByType<FantasiaForestMap25D>(FindObjectsInactive.Include);
        FantasiaVanXuanMap25D vanXuanMap = FindAnyObjectByType<FantasiaVanXuanMap25D>(FindObjectsInactive.Include);
        FantasiaAmazonMap25D amazonMap = FindAnyObjectByType<FantasiaAmazonMap25D>(FindObjectsInactive.Include);

        Sprite gardenGrass0 = Resources.Load<Sprite>("FantasiaGarden/garden_grass_00");
        Sprite gardenGrass1 = Resources.Load<Sprite>("FantasiaGarden/garden_grass_01");
        Sprite gardenPath = Resources.Load<Sprite>("FantasiaGarden/garden_path_00");
        Sprite gardenWater = Resources.Load<Sprite>("FantasiaGarden/garden_water_00");
        Sprite gardenOak = Resources.Load<Sprite>("FantasiaGarden/garden_tree_oak");
        Sprite gardenBush = Resources.Load<Sprite>("FantasiaGarden/garden_bush_empty");
        Sprite gardenBerry = Resources.Load<Sprite>("FantasiaGarden/garden_bush_berry");
        Sprite gardenLantern = Resources.Load<Sprite>("FantasiaGarden/garden_lantern");

        _wallSW = Resources.Load<Sprite>("FantasiaCity/city_wall_sw");
        _wallBannerSW = Resources.Load<Sprite>("FantasiaCity/city_wall_banner_sw") ?? _wallSW;
        _towerSprite = Resources.Load<Sprite>("FantasiaCity/city_wall_tower");

        _vanXuanWallSE = Resources.Load<Sprite>("FantasiaVanXuan/vx_wall_se");
        _vanXuanWallBannerSE = Resources.Load<Sprite>("FantasiaVanXuan/vx_wall_banner_se") ?? _vanXuanWallSE;
        _vanXuanTowerSprite = Resources.Load<Sprite>("FantasiaVanXuan/vx_wall_tower");

        _amazonWallSE = Resources.Load<Sprite>("FantasiaAmazon/amazon_wall_se");
        _amazonWallBannerSE = Resources.Load<Sprite>("FantasiaAmazon/amazon_wall_banner_se") ?? _amazonWallSE;
        _amazonTowerSprite = Resources.Load<Sprite>("FantasiaAmazon/amazon_wall_tower");

        _centaurWallSW = Resources.Load<Sprite>("FantasiaCentaur/centaur_wall_sw");
        _centaurWallBannerSW = Resources.Load<Sprite>("FantasiaCentaur/centaur_wall_banner_sw") ?? _centaurWallSW;
        _centaurTowerSprite = Resources.Load<Sprite>("FantasiaCentaur/centaur_wall_tower");
        if (vanXuanMap != null)
        {
            _vanXuanGateSprite = vanXuanMap.GateSprite;
            _vanXuanLanternSprite = vanXuanMap.LanternSprite;
            _vanXuanDaoPotSprite = vanXuanMap.DaoPotSprite;
            _vanXuanMaiPotSprite = vanXuanMap.MaiPotSprite;
            _vanXuanQuatPotSprite = vanXuanMap.QuatPotSprite;
        }
        if (amazonMap != null)
        {
            _amazonGateSprite = amazonMap.GateSprite;
            _amazonTotemSprite = amazonMap.TotemSprite;
            _amazonPillarSprite = amazonMap.RuinPillarSprite;
            _amazonBrazierSprite = amazonMap.BrazierSprite;
            _amazonPalmSprite = amazonMap.PalmSprite;
        }

        Texture2D cgTex = Resources.Load<Texture2D>("FantasiaCentaur/centaur_gate_ne");
        if (cgTex != null)
        {
            cgTex.filterMode = FilterMode.Point;
            _centaurGateSprite = Sprite.Create(cgTex, new Rect(0, 0, cgTex.width, cgTex.height), new Vector2(0.5f, 0.14f), 102f);
            _centaurGateSprite.name = "centaur_gate_ne";
        }
        Texture2D cpTex = Resources.Load<Texture2D>("FantasiaCentaur/centaur_palisade_00");
        if (cpTex != null)
        {
            cpTex.filterMode = FilterMode.Point;
            _centaurPalisadeSprite = Sprite.Create(cpTex, new Rect(0, 0, cpTex.width, cpTex.height), new Vector2(0.5f, 0.28f), 104f);
            _centaurPalisadeSprite.name = "centaur_palisade_00";
        }
        Texture2D cbTex = Resources.Load<Texture2D>("FantasiaCentaur/centaur_brazier_00");
        if (cbTex != null)
        {
            cbTex.filterMode = FilterMode.Point;
            _centaurBrazierSprite = Sprite.Create(cbTex, new Rect(0, 0, cbTex.width, cbTex.height), new Vector2(0.5f, 0.10f), 104f);
            _centaurBrazierSprite.name = "centaur_brazier_00";
        }

        _grassA = gardenGrass0 ?? (cityMap != null ? cityMap.GrassSprite : null);
        _grassB = gardenGrass1 ?? (cityMap != null ? cityMap.GrassAltSprite : _grassA);
        _grassC = (forestMap != null && forestMap.GroundSprites != null && forestMap.GroundSprites.Length > 0)
            ? forestMap.GroundSprites[0]
            : _grassA;

        _pathTile = (cityMap != null && cityMap.DirtPathSprite != null) ? cityMap.DirtPathSprite : gardenPath;
        _cobbleTile = (cityMap != null && cityMap.CobbleSprite != null) ? cityMap.CobbleSprite : _pathTile;
        _waterTile = (forestMap != null && forestMap.WaterSprites != null && forestMap.WaterSprites.Length > 0)
            ? forestMap.WaterSprites[0]
            : gardenWater;

        _gateSprite = cityMap != null ? cityMap.GateSprite : null;
        _lampSprite = (cityMap != null && cityMap.LampSprite != null) ? cityMap.LampSprite : gardenLantern;

        if (forestMap != null && forestMap.DecorSprites != null && forestMap.DecorSprites.Length > 13)
        {
            _signSprite = forestMap.DecorSprites[10];
            _monumentSprite = forestMap.DecorSprites[13];
            _reedSprites = new[] { forestMap.DecorSprites[8], forestMap.DecorSprites[9] };
        }

        // Gather lush existing trees (oak/banyan/leafy/pine — no palm/banana for a classic open plain)
        var trees = new List<Sprite>();
        if (gardenOak != null) trees.Add(gardenOak);
        if (forestMap != null && forestMap.TreeSprites != null)
        {
            int[] picks = { 0, 1, 2, 6, 7 };
            for (int i = 0; i < picks.Length; i++)
            {
                if (picks[i] < forestMap.TreeSprites.Length && forestMap.TreeSprites[picks[i]] != null)
                    trees.Add(forestMap.TreeSprites[picks[i]]);
            }
        }
        if (cityMap != null && cityMap.TreeSprites != null)
        {
            for (int i = 0; i < cityMap.TreeSprites.Length; i++)
                if (cityMap.TreeSprites[i] != null) trees.Add(cityMap.TreeSprites[i]);
        }
        _treeSprites = trees.ToArray();

        // Rocks, boulders & fallen logs from Forest propSprites
        var rocks = new List<Sprite>();
        if (forestMap != null && forestMap.PropSprites != null)
        {
            for (int i = 0; i < forestMap.PropSprites.Length; i++)
                if (forestMap.PropSprites[i] != null) rocks.Add(forestMap.PropSprites[i]);
        }
        _rockSprites = rocks.ToArray();

        // Bushes
        var bushes = new List<Sprite>();
        if (gardenBush != null) bushes.Add(gardenBush);
        if (gardenBerry != null) bushes.Add(gardenBerry);
        if (forestMap != null && forestMap.DecorSprites != null && forestMap.DecorSprites.Length > 5 && forestMap.DecorSprites[5] != null)
            bushes.Add(forestMap.DecorSprites[5]);
        _bushSprites = bushes.ToArray();

        // Walkable wildflowers & grass tufts
        var flowers = new List<Sprite>();
        if (cityMap != null && cityMap.FlowerSprites != null)
        {
            for (int i = 0; i < cityMap.FlowerSprites.Length; i++)
                if (cityMap.FlowerSprites[i] != null) flowers.Add(cityMap.FlowerSprites[i]);
        }
        if (forestMap != null && forestMap.DecorSprites != null && forestMap.DecorSprites.Length > 7)
        {
            int[] fIdx = { 0, 1, 3, 4, 6, 7 };
            for (int i = 0; i < fIdx.Length; i++)
                if (fIdx[i] < forestMap.DecorSprites.Length && forestMap.DecorSprites[fIdx[i]] != null)
                    flowers.Add(forestMap.DecorSprites[fIdx[i]]);
        }
        _flowerSprites = flowers.ToArray();

        // Match sprite material if present on Forest or City
        if (cityMap != null)
        {
            SpriteRenderer sr = cityMap.GetComponentInChildren<SpriteRenderer>(true);
            if (sr != null) _spriteMaterial = sr.sharedMaterial;
        }
    }

    private static bool IsInPond(float gx, float gy, out PondDef hit, float margin = 0f)
    {
        for (int i = 0; i < OasisPonds.Length; i++)
        {
            PondDef pd = OasisPonds[i];
            float rx = pd.rx + margin;
            float ry = pd.ry + margin;
            float dx = (gx - pd.cx) / rx;
            float dy = (gy - pd.cy) / ry;
            if (dx * dx + dy * dy <= 1f)
            {
                hit = pd;
                return true;
            }
        }
        hit = default;
        return false;
    }

    public void BuildPlains()
    {
        LoadExistingSprites();

        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        if (_grassA == null)
        {
            Debug.LogWarning("[FantasiaGrandPlainsMap25D] Missing existing meadow sprites; cannot build plains.");
            return;
        }

        GameObject root = new GameObject(GeneratedContainerName);
        root.transform.SetParent(transform, false);

        GameObject tag = new GameObject(LayoutVersionTag);
        tag.transform.SetParent(root.transform, false);

        GameObject terrainGroup = new GameObject("Terrain");
        terrainGroup.transform.SetParent(root.transform, false);

        GameObject propsGroup = new GameObject("StructuresAndFlora");
        propsGroup.transform.SetParent(root.transform, false);

        System.Random rng = new System.Random(seed);
        int cx = mapWidth / 2;
        int cy = mapHeight / 2;

        // 1. Wide open 128x128 sunlit grassland terrain in isometric painter's order
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int startX = Mathf.Max(0, sum - (mapHeight - 1));
            int endX = Mathf.Min(mapWidth - 1, sum);
            for (int gx = startX; gx <= endX; gx++)
            {
                int gy = sum - gx;
                Vector2 pos = GridToLocal(gx, gy);
                int order = -20000 + sum * 2;

                bool inGateApron = gx >= 60 && gx <= 68 && gy >= 7 && gy <= 14;
                bool inCentaurApron = gx >= 60 && gx <= 68 && gy >= 114 && gy <= 121;
                bool inVanXuanApron = gx >= 7 && gx <= 14 && gy >= 60 && gy <= 68;
                bool inAmazonApron = gx >= 114 && gx <= 121 && gy >= 60 && gy <= 68;
                bool isMainRoadNS = Mathf.Abs(gx - cx) <= 2 && gy >= 10 && gy <= mapHeight - 6;
                bool isMainRoadEW = Mathf.Abs(gy - cy) <= 2 && gx >= 7 && gx <= mapWidth - 7;
                bool inCrossPlaza = Vector2.Distance(new Vector2(gx, gy), new Vector2(cx, cy)) <= 4.4f;
                bool inPond = IsInPond(gx, gy, out _);

                Sprite tile;
                if (inPond && _waterTile != null)
                {
                    tile = _waterTile;
                }
                else if ((inGateApron || inCentaurApron || inVanXuanApron || inAmazonApron) && _cobbleTile != null)
                {
                    tile = _cobbleTile;
                }
                else if ((isMainRoadNS || isMainRoadEW || inCrossPlaza) && _pathTile != null)
                {
                    tile = _pathTile;
                }
                else
                {
                    // Gentle organic patches of sunlit grass shades
                    float wave = Mathf.Sin(gx * 0.14f) * Mathf.Cos(gy * 0.14f);
                    int r = rng.Next(100);
                    if (wave > 0.25f && _grassC != null && r < 55) tile = _grassC;
                    else if (r < 42 && _grassB != null) tile = _grassB;
                    else tile = _grassA;
                }

                CreateSpriteObject($"GP_{gx}_{gy}", terrainGroup.transform, tile, pos, 1f, order);
            }
        }

        // 2. Monumental NE Return Gate to Kinh thành Fantasia (faces SW inward across the plain)
        if (_gateSprite != null)
        {
            GameObject gateGo = CreateSpriteObject("Plains_To_City_Gate", propsGroup.transform, _gateSprite, GridToLocal(entryGateGrid.x, entryGateGrid.y), 1.08f, 0);
            SpriteRenderer gsr = gateGo.GetComponent<SpriteRenderer>();
            if (gsr != null) gsr.flipX = false; // city_gate_00.png natively faces SW into the plains
            GateArchSplit25D.Apply(gateGo, sortScale);
            _cachedExitGate = gateGo.transform;
        }

        // Full fortified NE curtain wall of Kinh thành Fantasia (gx=9..119 along gy=8.0, leaving gate gap 60..68)
        if (_wallSW != null)
        {
            int wIdx = 0;
            for (float gx = 9.0f; gx <= 119.0f; gx += 2.0f)
            {
                if (gx > 60.0f && gx < 68.0f) continue;
                Sprite ws = (wIdx % 3 == 1) ? _wallBannerSW : _wallSW;
                CreateDepthSortedObject($"Plains_Wall_{wIdx++}", propsGroup.transform, ws, GridToLocal(gx, entryGateGrid.y), 1.0f);
            }
        }
        if (_towerSprite != null)
        {
            float[] neTowers = { 8.0f, 22.0f, 36.0f, 50.0f, 60.2f, 67.8f, 78.0f, 92.0f, 106.0f, 120.0f };
            for (int i = 0; i < neTowers.Length; i++)
            {
                Vector2 tp = GridToLocal(neTowers[i], entryGateGrid.y);
                CreateSpriteObject($"Plains_Tower_{i + 1}", propsGroup.transform, _towerSprite, tp, 1.02f, -Mathf.RoundToInt(tp.y * sortScale) + 32);
            }
        }

        // 2b. SW Tribal Timber-Stone Gate & Full Fortified Palisade Wall leading to Làng Nhân Mã (Centaur Village)
        if (_centaurGateSprite != null)
        {
            GameObject cGateGo = CreateSpriteObject("Plains_To_Centaur_Gate", propsGroup.transform, _centaurGateSprite, GridToLocal(centaurGateGrid.x, centaurGateGrid.y), 1.08f, 0);
            GateArchSplit25D.Apply(cGateGo, sortScale);
            _cachedCentaurGate = cGateGo.transform;
        }
        Sprite cWall = _centaurWallSW ?? _centaurPalisadeSprite;
        Sprite cWallBanner = _centaurWallBannerSW ?? cWall;
        if (cWall != null)
        {
            int cwIdx = 0;
            for (float gx = 9.0f; gx <= 119.0f; gx += 2.0f)
            {
                if (gx > 60.0f && gx < 68.0f) continue;
                Sprite ws = (cwIdx % 3 == 1) ? cWallBanner : cWall;
                CreateDepthSortedObject($"Centaur_Wall_{cwIdx++}", propsGroup.transform, ws, GridToLocal(gx, centaurGateGrid.y), 1.0f);
            }
        }
        if (_centaurTowerSprite != null)
        {
            float[] swTowers = { 22.0f, 36.0f, 50.0f, 60.0f, 68.0f, 78.0f, 92.0f, 106.0f };
            for (int i = 0; i < swTowers.Length; i++)
            {
                Vector2 tp = GridToLocal(swTowers[i], centaurGateGrid.y);
                CreateSpriteObject($"Centaur_Tower_{i + 1}", propsGroup.transform, _centaurTowerSprite, tp, 1.02f, -Mathf.RoundToInt(tp.y * sortScale) + 32);
            }
        }
        if (_centaurBrazierSprite != null)
        {
            CreateDepthSortedObject("Centaur_Gate_Brazier_L", propsGroup.transform, _centaurBrazierSprite, GridToLocal(61.0f, centaurGateGrid.y - 2.4f), 0.90f);
            CreateDepthSortedObject("Centaur_Gate_Brazier_R", propsGroup.transform, _centaurBrazierSprite, GridToLocal(67.0f, centaurGateGrid.y - 2.4f), 0.90f);
        }
        if (_signSprite != null)
        {
            CreateDepthSortedObject("Plain_Sign_Centaur", propsGroup.transform, _signSprite, GridToLocal(67.2f, centaurGateGrid.y - 5.2f), 0.76f);
        }

        // 2c. NW Cổng Tam Quan Vạn Xuân & Full Red Terracotta Citadel Wall (gy=9..119 along gx=8.0)
        Sprite resolvedVxGate = _vanXuanGateSprite != null ? _vanXuanGateSprite : _gateSprite;
        if (resolvedVxGate != null)
        {
            GameObject vxGateGo = CreateSpriteObject("Plains_To_VanXuan_Gate", propsGroup.transform, resolvedVxGate, GridToLocal(vanXuanGateGrid.x, vanXuanGateGrid.y), 1.16f, 0);
            GateArchSplit25D.Apply(vxGateGo, sortScale);
            _cachedVanXuanGate = vxGateGo.transform;
        }
        if (_vanXuanWallSE != null)
        {
            int vwIdx = 0;
            for (float gy = 9.0f; gy <= 119.0f; gy += 2.0f)
            {
                if (gy > 58.0f && gy < 70.0f) continue;
                Sprite ws = (vwIdx % 3 == 1) ? _vanXuanWallBannerSE : _vanXuanWallSE;
                CreateDepthSortedObject($"Plains_VX_Wall_{vwIdx++}", propsGroup.transform, ws, GridToLocal(vanXuanGateGrid.x, gy), 1.0f);
            }
        }
        if (_vanXuanTowerSprite != null)
        {
            float[] nwTowers = { 22.0f, 36.0f, 50.0f, 58.6f, 69.4f, 78.0f, 92.0f, 106.0f, 120.0f };
            for (int i = 0; i < nwTowers.Length; i++)
            {
                Vector2 tp = GridToLocal(vanXuanGateGrid.x, nwTowers[i]);
                CreateSpriteObject($"Plains_VX_Tower_{i + 1}", propsGroup.transform, _vanXuanTowerSprite, tp, 1.02f, -Mathf.RoundToInt(tp.y * sortScale) + 32);
            }
        }
        if (_vanXuanQuatPotSprite != null)
        {
            CreateDepthSortedObject("Plains_VX_Pot_N", propsGroup.transform, _vanXuanQuatPotSprite, GridToLocal(vanXuanGateGrid.x + 3.2f, vanXuanGateGrid.y - 3.5f), 0.78f);
            CreateDepthSortedObject("Plains_VX_Pot_S", propsGroup.transform, _vanXuanQuatPotSprite, GridToLocal(vanXuanGateGrid.x + 3.2f, vanXuanGateGrid.y + 3.5f), 0.78f);
        }
        if (_vanXuanMaiPotSprite != null)
            CreateDepthSortedObject("Plains_VX_MaiPot", propsGroup.transform, _vanXuanMaiPotSprite, GridToLocal(vanXuanGateGrid.x + 5.0f, vanXuanGateGrid.y - 4.8f), 0.80f);
        if (_vanXuanDaoPotSprite != null)
            CreateDepthSortedObject("Plains_VX_DaoPot", propsGroup.transform, _vanXuanDaoPotSprite, GridToLocal(vanXuanGateGrid.x + 5.0f, vanXuanGateGrid.y + 4.8f), 0.80f);
        Sprite vxLamp = _vanXuanLanternSprite != null ? _vanXuanLanternSprite : _lampSprite;
        if (vxLamp != null)
        {
            CreateDepthSortedObject("VanXuan_Gate_Lantern_L", propsGroup.transform, vxLamp, GridToLocal(vanXuanGateGrid.x + 4.0f, vanXuanGateGrid.y - 2.6f), 0.70f);
            CreateDepthSortedObject("VanXuan_Gate_Lantern_R", propsGroup.transform, vxLamp, GridToLocal(vanXuanGateGrid.x + 4.0f, vanXuanGateGrid.y + 2.6f), 0.70f);
        }
        if (_signSprite != null)
        {
            CreateDepthSortedObject("Plain_Sign_VanXuan", propsGroup.transform, _signSprite, GridToLocal(vanXuanGateGrid.x + 6.5f, vanXuanGateGrid.y - 3.2f), 0.76f);
        }

        // 2d. SE Mossy Temple Gate & Full Maya/Aztec Stone Wall leading to Rừng Rậm Amazon (gy=9..119 along gx=120.0)
        Sprite resolvedAmzGate = _amazonGateSprite != null ? _amazonGateSprite : _gateSprite;
        if (resolvedAmzGate != null)
        {
            GameObject amzGateGo = CreateSpriteObject("Plains_To_Amazon_Gate", propsGroup.transform, resolvedAmzGate, GridToLocal(amazonGateGrid.x, amazonGateGrid.y), 1.14f, 0);
            if (amzGateGo != null && amzGateGo.TryGetComponent(out SpriteRenderer agSr))
                agSr.flipX = true;
            GateArchSplit25D.Apply(amzGateGo, sortScale);
            _cachedAmazonGate = amzGateGo != null ? amzGateGo.transform : null;
        }
        if (_amazonWallSE != null)
        {
            int awIdx = 0;
            for (float gy = 9.0f; gy <= 119.0f; gy += 2.0f)
            {
                if (gy > 58.0f && gy < 70.0f) continue;
                Sprite ws = (awIdx % 3 == 1) ? _amazonWallBannerSE : _amazonWallSE;
                CreateDepthSortedObject($"Plains_Amz_Wall_{awIdx++}", propsGroup.transform, ws, GridToLocal(amazonGateGrid.x, gy), 1.0f);
            }
        }
        if (_amazonTowerSprite != null)
        {
            float[] seTowers = { 22.0f, 36.0f, 50.0f, 58.8f, 69.2f, 78.0f, 92.0f, 106.0f, 120.0f };
            for (int i = 0; i < seTowers.Length; i++)
            {
                Vector2 tp = GridToLocal(amazonGateGrid.x, seTowers[i]);
                CreateSpriteObject($"Plains_Amz_Tower_{i + 1}", propsGroup.transform, _amazonTowerSprite, tp, 1.02f, -Mathf.RoundToInt(tp.y * sortScale) + 32);
            }
        }
        if (_amazonTotemSprite != null)
        {
            CreateDepthSortedObject("Plains_Amz_Totem_N", propsGroup.transform, _amazonTotemSprite, GridToLocal(amazonGateGrid.x - 3.0f, amazonGateGrid.y - 4.2f), 1.00f);
            CreateDepthSortedObject("Plains_Amz_Totem_S", propsGroup.transform, _amazonTotemSprite, GridToLocal(amazonGateGrid.x - 3.0f, amazonGateGrid.y + 4.2f), 1.00f);
        }
        if (_amazonPillarSprite != null)
        {
            CreateDepthSortedObject("Plains_Amz_Pillar_N", propsGroup.transform, _amazonPillarSprite, GridToLocal(amazonGateGrid.x - 2.2f, amazonGateGrid.y - 7.0f), 0.96f);
            CreateDepthSortedObject("Plains_Amz_Pillar_S", propsGroup.transform, _amazonPillarSprite, GridToLocal(amazonGateGrid.x - 2.2f, amazonGateGrid.y + 7.0f), 0.96f);
        }
        if (_amazonBrazierSprite != null)
        {
            CreateDepthSortedObject("Amazon_Gate_Brazier_L", propsGroup.transform, _amazonBrazierSprite, GridToLocal(amazonGateGrid.x - 3.5f, amazonGateGrid.y - 2.8f), 0.80f);
            CreateDepthSortedObject("Amazon_Gate_Brazier_R", propsGroup.transform, _amazonBrazierSprite, GridToLocal(amazonGateGrid.x - 3.5f, amazonGateGrid.y + 2.8f), 0.80f);
        }
        if (_amazonPalmSprite != null)
        {
            CreateDepthSortedObject("Plains_Amz_Palm_1", propsGroup.transform, _amazonPalmSprite, GridToLocal(amazonGateGrid.x - 3.2f, amazonGateGrid.y - 9.8f), 1.02f);
            CreateDepthSortedObject("Plains_Amz_Palm_2", propsGroup.transform, _amazonPalmSprite, GridToLocal(amazonGateGrid.x - 3.2f, amazonGateGrid.y + 9.8f), 1.02f);
            CreateDepthSortedObject("Plains_Amz_Palm_3", propsGroup.transform, _amazonPalmSprite, GridToLocal(amazonGateGrid.x - 5.2f, amazonGateGrid.y - 7.5f), 0.96f);
            CreateDepthSortedObject("Plains_Amz_Palm_4", propsGroup.transform, _amazonPalmSprite, GridToLocal(amazonGateGrid.x - 5.2f, amazonGateGrid.y + 7.5f), 0.96f);
        }
        if (_signSprite != null)
        {
            CreateDepthSortedObject("Plain_Sign_Amazon", propsGroup.transform, _signSprite, GridToLocal(amazonGateGrid.x - 6.5f, amazonGateGrid.y - 3.5f), 0.76f);
        }

        // Trail lanterns & guide signposts along the entrance & crossroads
        if (_lampSprite != null)
        {
            Vector2[] lamps =
            {
                new Vector2(61.5f, 11.8f), new Vector2(66.5f, 11.8f),
                new Vector2(61.2f, 60.5f), new Vector2(66.8f, 60.5f),
                new Vector2(61.2f, 67.5f), new Vector2(66.8f, 67.5f),
            };
            for (int i = 0; i < lamps.Length; i++)
                CreateDepthSortedObject($"Plain_Lamp_{i + 1}", propsGroup.transform, _lampSprite, GridToLocal(lamps[i].x, lamps[i].y), 0.68f);
        }
        if (_signSprite != null)
        {
            CreateDepthSortedObject("Plain_Sign_Entry", propsGroup.transform, _signSprite, GridToLocal(67.2f, 14.5f), 0.74f);
            CreateDepthSortedObject("Plain_Sign_Center", propsGroup.transform, _signSprite, GridToLocal(67.2f, 61.5f), 0.74f);
        }
        if (_monumentSprite != null)
        {
            CreateDepthSortedObject("Plain_Monument_Center", propsGroup.transform, _monumentSprite, GridToLocal(60.5f, 60.5f), 0.92f);
        }

        // 3. Reeds & mossy stones ringing the 3 scenic oasis ponds
        if (_reedSprites != null && _reedSprites.Length > 0)
        {
            for (int p = 0; p < OasisPonds.Length; p++)
            {
                PondDef pd = OasisPonds[p];
                int reedCount = 12;
                for (int r = 0; r < reedCount; r++)
                {
                    float ang = (r / (float)reedCount) * Mathf.PI * 2f + (float)rng.NextDouble() * 0.25f;
                    float rx = pd.cx + Mathf.Cos(ang) * (pd.rx + 0.55f);
                    float ry = pd.cy + Mathf.Sin(ang) * (pd.ry + 0.55f);
                    Sprite rsp = _reedSprites[r % _reedSprites.Length];
                    if (rsp != null)
                        CreateDepthSortedObject($"Pond_Reed_{p}_{r}", propsGroup.transform, rsp, GridToLocal(rx, ry), 0.62f + (float)rng.NextDouble() * 0.18f);
                }
            }
        }

        // 4. Outer woodland backdrop strictly OUTSIDE all 4 fortified city walls (no clipping into walls!)
        if (_treeSprites != null && _treeSprites.Length > 0)
        {
            for (int gx = 1; gx < mapWidth - 1; gx += 2)
            {
                for (int gy = 1; gy < mapHeight - 1; gy += 2)
                {
                    bool onOuterRim = gx <= 4 || gx >= mapWidth - 4 || gy <= 4 || gy >= mapHeight - 4;
                    if (!onOuterRim) continue;
                    if (gx >= 56 && gx <= 72 && gy <= 6) continue; // Keep NE City Gate approach clear
                    if (gx >= 56 && gx <= 72 && gy >= 122) continue; // Keep SW Centaur Gate approach clear
                    if (gx <= 6 && gy >= 56 && gy <= 72) continue; // Keep NW VanXuan Gate approach clear
                    if (gx >= 122 && gy >= 56 && gy <= 72) continue; // Keep SE Amazon Gate approach clear

                    float jx = (float)(rng.NextDouble() - 0.5) * 0.7f;
                    float jy = (float)(rng.NextDouble() - 0.5) * 0.7f;
                    Sprite tsp = _treeSprites[rng.Next(_treeSprites.Length)];
                    CreateDepthSortedObject($"BorderTree_{gx}_{gy}", propsGroup.transform, tsp, GridToLocal(gx + jx, gy + jy), 0.85f + (float)rng.NextDouble() * 0.35f);
                }
            }
        }

        // 5. Sparse interior props keeping ~90% of the plain wide open for future monster hunts!
        for (int gx = 8; gx < mapWidth - 8; gx += 5)
        {
            for (int gy = 14; gy < mapHeight - 8; gy += 5)
            {
                // Keep highways, central plaza, entry/centaur aprons, ponds & SE Slime Corner clear
                if (Mathf.Abs(gx - cx) <= 6 || Mathf.Abs(gy - cy) <= 6) continue;
                if (gx >= 54 && gx <= 74 && gy <= 19) continue;
                if (gx >= 54 && gx <= 74 && gy >= 110) continue;
                if (gx <= 19 && gy >= 54 && gy <= 74) continue;
                if (gx >= mapWidth - 20 && gy >= 54 && gy <= 74) continue;
                if (gx >= 82 && gx <= 118 && gy >= 82 && gy <= 118) continue;
                if (IsInPond(gx, gy, out _, margin: 2.2f)) continue;

                float jx = (float)(rng.NextDouble() - 0.5) * 2.2f;
                float jy = (float)(rng.NextDouble() - 0.5) * 2.2f;
                float tx = gx + jx;
                float ty = gy + jy;
                int roll = rng.Next(100);

                if (roll < 7 && _treeSprites != null && _treeSprites.Length > 0)
                {
                    CreateDepthSortedObject($"Plain_Oak_{gx}_{gy}", propsGroup.transform, _treeSprites[rng.Next(_treeSprites.Length)], GridToLocal(tx, ty), 0.84f + (float)rng.NextDouble() * 0.30f);
                }
                else if (roll >= 7 && roll < 13 && _rockSprites != null && _rockSprites.Length > 0)
                {
                    CreateDepthSortedObject($"Prop_Rock_{gx}_{gy}", propsGroup.transform, _rockSprites[rng.Next(_rockSprites.Length)], GridToLocal(tx, ty), 0.72f + (float)rng.NextDouble() * 0.28f);
                }
                else if (roll >= 13 && roll < 22 && _bushSprites != null && _bushSprites.Length > 0)
                {
                    CreateDepthSortedObject($"Plain_Bush_{gx}_{gy}", propsGroup.transform, _bushSprites[rng.Next(_bushSprites.Length)], GridToLocal(tx, ty), 0.66f + (float)rng.NextDouble() * 0.22f);
                }
                else if (roll >= 22 && roll < 58 && _flowerSprites != null && _flowerSprites.Length > 0)
                {
                    CreateDepthSortedObject($"Flower_{gx}_{gy}", propsGroup.transform, _flowerSprites[rng.Next(_flowerSprites.Length)], GridToLocal(tx, ty), 0.54f + (float)rng.NextDouble() * 0.24f);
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
        _blockedEllipses.Clear();

        // Full perimeter city walls enclosing the Grand Plains (leave all 4 wide gate archways open!)
        // NE wall — Kinh thành Fantasia (gy=8.0, gate gap gx 60.5..67.5)
        _blockedRects.Add(new Rect(7.0f, 6.2f, 53.5f, 3.0f));
        _blockedRects.Add(new Rect(67.5f, 6.2f, 53.5f, 3.0f));
        // SW wall — Làng Nhân Mã (gy=120.0, gate gap gx 60.5..67.5)
        _blockedRects.Add(new Rect(7.0f, 118.8f, 53.5f, 3.0f));
        _blockedRects.Add(new Rect(67.5f, 118.8f, 53.5f, 3.0f));
        // NW wall — Vạn Xuân (gx=8.0, gate gap gy 59.8..68.2)
        _blockedRects.Add(new Rect(6.2f, 7.0f, 3.0f, 52.8f));
        _blockedRects.Add(new Rect(6.2f, 68.2f, 3.0f, 52.8f));
        // SE wall — Rừng Rậm Amazon (gx=120.0, gate gap gy 59.8..68.2)
        _blockedRects.Add(new Rect(118.8f, 7.0f, 3.0f, 52.8f));
        _blockedRects.Add(new Rect(118.8f, 68.2f, 3.0f, 52.8f));

        List<Vector2> protectedPts = new List<Vector2>
        {
            SpawnLocalPosition,
            ExitGateLocalPosition,
            CentaurGateLocalPosition,
            CentaurExitSpawnLocalPosition,
            VanXuanGateLocalPosition,
            VanXuanExitSpawnLocalPosition,
            AmazonGateLocalPosition,
            AmazonExitSpawnLocalPosition,
            CenterLocalPosition
        };

        Transform container = transform.Find(GeneratedContainerName + "/StructuresAndFlora");
        if (container != null)
        {
            for (int i = 0; i < container.childCount; i++)
            {
                Transform ch = container.GetChild(i);
                string n = ch.name;
                Vector2 p = new Vector2(ch.localPosition.x, ch.localPosition.y);
                float s = Mathf.Max(0.3f, Mathf.Abs(ch.localScale.x));

                if (n.StartsWith("Plain_Oak_") || n.StartsWith("BorderTree_"))
                    TryAddEllipse(p + new Vector2(0f, 0.05f * s), 0.34f * s, 0.18f * s, protectedPts);
                else if (n.StartsWith("Prop_Rock_"))
                    TryAddEllipse(p + new Vector2(0f, 0.05f * s), 0.36f * s, 0.19f * s, protectedPts);
                else if (n.StartsWith("Plain_Bush_"))
                    TryAddEllipse(p + new Vector2(0f, 0.04f * s), 0.30f * s, 0.16f * s, protectedPts);
                else if (n.StartsWith("Plain_Lamp_"))
                    TryAddEllipse(p + new Vector2(0f, 0.03f * s), 0.20f * s, 0.11f * s, protectedPts);
                else if (n.StartsWith("Plain_Sign_"))
                    TryAddEllipse(p + new Vector2(0f, 0.02f * s), 0.16f * s, 0.10f * s, protectedPts);
                else if (n == "Plain_Monument_Center")
                    TryAddEllipse(p + new Vector2(0f, 0.04f * s), 0.26f * s, 0.14f * s, protectedPts);
            }
        }

        _boundsBuilt = true;
    }

    private void TryAddEllipse(Vector2 center, float rx, float ry, List<Vector2> protectedPts)
    {
        float padRx = rx + 0.15f;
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
        bool inGateCorridor = Mathf.Abs(g.x - entryGateGrid.x) <= 2.8f && g.y <= 14f;
        bool inCentaurCorridor = Mathf.Abs(g.x - centaurGateGrid.x) <= 2.8f && g.y >= mapHeight - 14f;
        bool inVanXuanCorridor = Mathf.Abs(g.y - vanXuanGateGrid.y) <= 2.8f && g.x <= 14f;
        bool inAmazonCorridor = Mathf.Abs(g.y - amazonGateGrid.y) <= 2.8f && g.x >= mapWidth - 14f;
        float minX = inVanXuanCorridor ? 7.0f : 9.0f;
        float maxX = inAmazonCorridor ? (mapWidth - 7.0f) : (mapWidth - 9.0f);
        float minY = inGateCorridor ? 7.0f : 9.0f;
        float maxY = inCentaurCorridor ? (mapHeight - 6.8f) : (mapHeight - 9.0f);
        if (g.x < minX || g.x > maxX || g.y < minY || g.y > maxY)
            return false;
        if (IsInPond(g.x, g.y, out _, margin: -0.2f))
            return false;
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
