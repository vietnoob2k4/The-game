using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Cozy 36x36 sunlit isometric Garden Sanctuary ("Vườn Cây").
/// ACCESS: Teleport Pillar ONLY (TP_Fantasia_Garden — no walk-in doors from other maps).
/// Features:
/// - 16 interactive raised soil plots (4x4): plant seeds, water to grow 2x faster, harvest crops into inventory
/// - 8 forageable spots (3 red berry bushes, 3 apple trees, 2 lotus flowers) that regrow over 60s
/// - Cozy greenhouse tool shed to buy extra seeds or sell harvested produce for Fantasia Gold (G)
/// - Animated Teleport Pillar (TP_Fantasia_Garden) copied from existing pillar frames
/// - Full compatibility with FriendshipSystem25D invited wandering NPC guests!
/// </summary>
[DisallowMultipleComponent]
public class FantasiaGardenMap25D : MonoBehaviour, IWalkableMap25D
{
    public enum CropKind { None = 0, Carrot = 1, Strawberry = 2, GoldenWheat = 3, CrystalHerb = 4 }

    [Serializable]
    public class PlotState
    {
        public int index;
        public int cropKind; // CropKind
        public float elapsed;
        public bool watered;
    }

    [Serializable]
    public class GardenSaveData
    {
        public int seedCarrot = 4;
        public int seedStrawberry = 4;
        public int seedWheat = 4;
        public int seedHerb = 4;
        public bool initialized = true;
        public List<PlotState> plots = new List<PlotState>();
    }

    public struct CropDef
    {
        public CropKind kind;
        public string id;
        public string displayName;
        public float growSeconds;
        public int seedCostGold;
        public int sellPriceGold;
        public int healHp;
        public int restoreStamina;
        public int restoreHunger;
        public string iconRes;
        public string stageRes;

        public CropDef(CropKind k, string id, string name, float sec, int seedCost, int sell, int hp, int st, int hg, string icon, string stage)
        {
            this.kind = k; this.id = id; this.displayName = name; this.growSeconds = sec;
            this.seedCostGold = seedCost; this.sellPriceGold = sell;
            this.healHp = hp; this.restoreStamina = st; this.restoreHunger = hg;
            this.iconRes = icon; this.stageRes = stage;
        }
    }

    public static readonly CropDef[] Crops =
    {
        new CropDef(CropKind.Carrot,      "carrot",       "Cà rốt",            20f, 5,  12, 10, 0,  20, "FantasiaGarden/icon_carrot",       "FantasiaGarden/garden_crop_carrot"),
        new CropDef(CropKind.Strawberry,  "strawberry",   "Dâu tây",           35f, 10, 22, 25, 0,  20, "FantasiaGarden/icon_strawberry",   "FantasiaGarden/garden_crop_strawberry"),
        new CropDef(CropKind.GoldenWheat, "golden_wheat", "Lúa vàng",          45f, 12, 30, 0,  30, 25, "FantasiaGarden/icon_golden_wheat", "FantasiaGarden/garden_crop_wheat"),
        new CropDef(CropKind.CrystalHerb, "crystal_herb", "Thảo dược Pha lê",  60f, 20, 50, 65, 35, 0,  "FantasiaGarden/icon_crystal_herb", "FantasiaGarden/garden_crop_herb"),
    };

    private class ForageRuntime
    {
        public int index;
        public string itemId;
        public string displayName;
        public int healHp;
        public int restoreStamina;
        public int restoreHunger;
        public int sellPriceGold;
        public Vector2 gridPos;
        public Vector2 localPos;
        public float cooldown;
        public SpriteRenderer sr;
        public Sprite fullSprite;
        public Sprite emptySprite;
        public string iconRes;
    }

    private class PlotRuntime
    {
        public int index;
        public Vector2 gridPos;
        public Vector2 localPos;
        public SpriteRenderer soilSr;
        public SpriteRenderer cropSr;
    }

    // Persistent static farm state so saves & transitions preserve plots even when Garden root is inactive!
    private static GardenSaveData s_state = new GardenSaveData();

    [Header("Map Size")]
    [SerializeField] private int mapWidth = 36;
    [SerializeField] private int mapHeight = 36;
    [SerializeField] private float tileStepX = 0.94f;
    [SerializeField] private float tileStepY = 0.47f;
    [SerializeField] private float sortScale = 100f;
    [SerializeField] private Material spriteMaterial;

    private const string GeneratedContainerName = "GeneratedGarden";
    private const string LayoutVersionTag = "__GardenOrganic_v2";
    private const string ResPrefix = "FantasiaGarden/";

    private Sprite _grass0, _grass1, _path, _water, _soilDry, _soilWet;
    private Sprite _seedSp, _sproutSp, _bushFull, _bushEmpty, _appleFull, _appleEmpty, _lotusFull, _lotusEmpty;
    private Sprite _shedSp, _wellSp, _fenceSp, _benchSp, _lanternSp, _oakSp;
    private readonly Dictionary<CropKind, Sprite> _cropSprites = new Dictionary<CropKind, Sprite>();

    private readonly List<PlotRuntime> _plots = new List<PlotRuntime>();
    private readonly List<ForageRuntime> _forages = new List<ForageRuntime>();
    private readonly List<Rect> _blockedRects = new List<Rect>();
    private bool _boundsBuilt;
    private bool _built;

    private PlayerMover25D _playerMover;
    private PlayerInventoryStatus25D _inventory;
    private GameHUD25D _hud;

    private int _selectedPlotIdx = -1;
    private bool _seedModalOpen;
    private bool _shedShopOpen;

    private Texture2D _dimTex, _panelTex, _hdrTex, _cardTex, _goldBorder, _slateBorder, _btnGreen, _btnGreenH, _btnGold, _btnGoldH, _btnSlate, _btnSlateH;
    private GUIStyle _titleSt, _subSt, _itemSt, _descSt, _btnSt, _btnGreenSt, _btnGoldSt;

    public static event Action<string, int> OnAnyCropHarvested;

    public Material SpriteMaterial => spriteMaterial;
    public int MapWidth => mapWidth;
    public int MapHeight => mapHeight;
    public Vector2 SpawnLocalPosition => GridToLocal(18f, 14.5f);
    public Vector2 PillarLocalPosition => GridToLocal(18f, 11.8f);
    public Vector2 ShedDoorLocalPosition => GridToLocal(24.8f, 12.6f);

    public Vector2 GetGuestSpawnLocal(int idx)
    {
        Vector2[] spots =
        {
            new Vector2(19.5f, 16.5f), new Vector2(22.0f, 18.0f), new Vector2(16.0f, 19.0f),
            new Vector2(19.5f, 22.0f), new Vector2(23.5f, 16.5f), new Vector2(11.5f, 18.0f),
            new Vector2(15.0f, 16.5f), new Vector2(21.0f, 25.5f), new Vector2(18.0f, 28.5f),
            new Vector2(26.5f, 18.5f), new Vector2(9.5f, 19.5f),  new Vector2(13.5f, 29.0f),
        };
        Vector2 g = spots[Mathf.Abs(idx) % spots.Length];
        return GridToLocal(g.x, g.y);
    }

    public static CropDef GetCropDef(CropKind k)
    {
        for (int i = 0; i < Crops.Length; i++)
            if (Crops[i].kind == k) return Crops[i];
        return Crops[0];
    }

    private static void EnsureStatePlots()
    {
        if (s_state == null) s_state = new GardenSaveData();
        if (!s_state.initialized)
        {
            s_state.seedCarrot = 4;
            s_state.seedStrawberry = 4;
            s_state.seedWheat = 4;
            s_state.seedHerb = 4;
            s_state.initialized = true;
        }
        while (s_state.plots.Count < 16)
        {
            s_state.plots.Add(new PlotState { index = s_state.plots.Count });
        }
    }

    private static int GetSeedCount(CropKind k)
    {
        EnsureStatePlots();
        switch (k)
        {
            case CropKind.Carrot: return s_state.seedCarrot;
            case CropKind.Strawberry: return s_state.seedStrawberry;
            case CropKind.GoldenWheat: return s_state.seedWheat;
            case CropKind.CrystalHerb: return s_state.seedHerb;
            default: return 0;
        }
    }

    private static void AddSeedCount(CropKind k, int delta)
    {
        EnsureStatePlots();
        switch (k)
        {
            case CropKind.Carrot: s_state.seedCarrot = Mathf.Max(0, s_state.seedCarrot + delta); break;
            case CropKind.Strawberry: s_state.seedStrawberry = Mathf.Max(0, s_state.seedStrawberry + delta); break;
            case CropKind.GoldenWheat: s_state.seedWheat = Mathf.Max(0, s_state.seedWheat + delta); break;
            case CropKind.CrystalHerb: s_state.seedHerb = Mathf.Max(0, s_state.seedHerb + delta); break;
        }
    }

    public static GardenSaveData ExportSaveData()
    {
        EnsureStatePlots();
        var copy = new GardenSaveData
        {
            seedCarrot = s_state.seedCarrot,
            seedStrawberry = s_state.seedStrawberry,
            seedWheat = s_state.seedWheat,
            seedHerb = s_state.seedHerb,
            initialized = true
        };
        for (int i = 0; i < s_state.plots.Count; i++)
        {
            PlotState p = s_state.plots[i];
            copy.plots.Add(new PlotState { index = p.index, cropKind = p.cropKind, elapsed = p.elapsed, watered = p.watered });
        }
        return copy;
    }

    public static void ImportSaveData(GardenSaveData data)
    {
        if (data == null || !data.initialized)
        {
            ResetForNewGame();
            return;
        }
        s_state = new GardenSaveData
        {
            seedCarrot = Mathf.Max(0, data.seedCarrot),
            seedStrawberry = Mathf.Max(0, data.seedStrawberry),
            seedWheat = Mathf.Max(0, data.seedWheat),
            seedHerb = Mathf.Max(0, data.seedHerb),
            initialized = true,
            plots = data.plots != null ? new List<PlotState>(data.plots) : new List<PlotState>()
        };
        EnsureStatePlots();
    }

    public static void ResetForNewGame()
    {
        s_state = new GardenSaveData
        {
            seedCarrot = 4,
            seedStrawberry = 4,
            seedWheat = 4,
            seedHerb = 4,
            initialized = true
        };
        EnsureStatePlots();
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

    private void LoadSprites()
    {
        if (_grass0 != null) return;
        _grass0 = Resources.Load<Sprite>(ResPrefix + "garden_grass_00");
        _grass1 = Resources.Load<Sprite>(ResPrefix + "garden_grass_01");
        _path = Resources.Load<Sprite>(ResPrefix + "garden_path_00");
        _water = Resources.Load<Sprite>(ResPrefix + "garden_water_00");
        _soilDry = Resources.Load<Sprite>(ResPrefix + "garden_soil_dry");
        _soilWet = Resources.Load<Sprite>(ResPrefix + "garden_soil_wet");
        _seedSp = Resources.Load<Sprite>(ResPrefix + "garden_stage_seed");
        _sproutSp = Resources.Load<Sprite>(ResPrefix + "garden_stage_sprout");
        _bushFull = Resources.Load<Sprite>(ResPrefix + "garden_bush_berry");
        _bushEmpty = Resources.Load<Sprite>(ResPrefix + "garden_bush_empty");
        _appleFull = Resources.Load<Sprite>(ResPrefix + "garden_tree_apple");
        _appleEmpty = Resources.Load<Sprite>(ResPrefix + "garden_tree_empty");
        _lotusFull = Resources.Load<Sprite>(ResPrefix + "garden_lotus_full");
        _lotusEmpty = Resources.Load<Sprite>(ResPrefix + "garden_lotus_empty");
        _shedSp = Resources.Load<Sprite>(ResPrefix + "garden_shed");
        _wellSp = Resources.Load<Sprite>(ResPrefix + "garden_well");
        _fenceSp = Resources.Load<Sprite>(ResPrefix + "garden_fence");
        _benchSp = Resources.Load<Sprite>(ResPrefix + "garden_bench");
        _lanternSp = Resources.Load<Sprite>(ResPrefix + "garden_lantern");
        _oakSp = Resources.Load<Sprite>(ResPrefix + "garden_tree_oak");
        for (int i = 0; i < Crops.Length; i++)
            _cropSprites[Crops[i].kind] = Resources.Load<Sprite>(Crops[i].stageRes);
    }

    private void Awake()
    {
        EnsureStatePlots();
        LoadSprites();
        if (spriteMaterial == null)
        {
            SpriteRenderer anySr = FindAnyObjectByType<SpriteRenderer>();
            if (anySr != null) spriteMaterial = anySr.sharedMaterial;
        }
        CreateTextures();
        Transform gen = transform.Find(GeneratedContainerName);
        if (!_built || gen == null || gen.Find(LayoutVersionTag) == null) BuildGarden();
    }

    private void OnEnable()
    {
        ResolveRefs();
        if (FriendshipSystem25D.Instance != null)
            FriendshipSystem25D.Instance.SyncGardenGuests();
    }

    private void OnDestroy()
    {
        if ((_seedModalOpen || _shedShopOpen) && _hud != null) _hud.SetExternalPanelOpen(false);
        DestroyTex(_dimTex); DestroyTex(_panelTex); DestroyTex(_hdrTex); DestroyTex(_cardTex);
        DestroyTex(_goldBorder); DestroyTex(_slateBorder);
        DestroyTex(_btnGreen); DestroyTex(_btnGreenH); DestroyTex(_btnGold); DestroyTex(_btnGoldH);
        DestroyTex(_btnSlate); DestroyTex(_btnSlateH);
    }

    private void ResolveRefs()
    {
        if (_playerMover == null) _playerMover = FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        if (_inventory == null) _inventory = FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        if (_hud == null) _hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
    }

    public void BuildGarden()
    {
        LoadSprites();
        EnsureStatePlots();

        Transform old = transform.Find(GeneratedContainerName);
        if (old != null)
        {
            if (Application.isPlaying) Destroy(old.gameObject);
            else DestroyImmediate(old.gameObject);
        }
        _plots.Clear();
        _forages.Clear();

        GameObject root = new GameObject(GeneratedContainerName);
        root.transform.SetParent(transform, false);
        new GameObject(LayoutVersionTag).transform.SetParent(root.transform, false);
        Transform terrain = new GameObject("Terrain").transform; terrain.SetParent(root.transform, false);
        Transform props = new GameObject("PropsAndFlora").transform; props.SetParent(root.transform, false);

        System.Random rng = new System.Random(20261229);

        // 1. Lush sunlit meadow, cobblestone cross-paths & koi pond
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int sx = Mathf.Max(0, sum - (mapHeight - 1));
            int ex = Mathf.Min(mapWidth - 1, sum);
            for (int gx = sx; gx <= ex; gx++)
            {
                int gy = sum - gx;
                Vector2 pos = GridToLocal(gx, gy);
                int order = -20000 + sum * 2;

                bool isPond = gx >= 23 && gx <= 29 && gy >= 21 && gy <= 26;
                bool isCenterPlaza = gx >= 15 && gx <= 21 && gy >= 11 && gy <= 19;
                bool isPathNS = Mathf.Abs(gx - 18) <= 1 && gy >= 11 && gy <= 30;
                bool isPathEW = Mathf.Abs(gy - 18) <= 1 && gx >= 8 && gx <= 28;
                bool isShedWalk = gx >= 21 && gx <= 26 && gy >= 12 && gy <= 15;

                Sprite t;
                if (isPond && _water != null) t = _water;
                else if ((isCenterPlaza || isPathNS || isPathEW || isShedWalk) && _path != null) t = _path;
                else t = (rng.Next(100) < 38 && _grass1 != null) ? _grass1 : _grass0;

                CreateSprite($"GT_{gx}_{gy}", terrain, t, pos, 1f, order);
            }
        }

        // 2. 16 Interactive Raised Farming Soil Plots (4x4 grid in SW sunlit garden bed!)
        int pIdx = 0;
        for (int ry = 0; ry < 4; ry++)
        {
            for (int rx = 0; rx < 4; rx++)
            {
                float gx = 10f + rx * 2f;
                float gy = 21f + ry * 2f;
                Vector2 pLocal = GridToLocal(gx, gy);

                GameObject soilGo = CreateSprite($"GardenPlot_{pIdx:00}", props, _soilDry, pLocal, 1.18f, -15000 + pIdx);
                GameObject cropGo = new GameObject($"GardenCrop_{pIdx:00}");
                cropGo.transform.SetParent(props, false);
                cropGo.transform.localPosition = new Vector3(pLocal.x, pLocal.y + 0.06f, 0f);
                cropGo.transform.localScale = Vector3.one * 0.90f;
                SpriteRenderer cSr = cropGo.AddComponent<SpriteRenderer>();
                if (spriteMaterial != null) cSr.sharedMaterial = spriteMaterial;
                cSr.sortingOrder = -Mathf.RoundToInt(pLocal.y * sortScale) + 2;

                _plots.Add(new PlotRuntime
                {
                    index = pIdx,
                    gridPos = new Vector2(gx, gy),
                    localPos = pLocal,
                    soilSr = soilGo != null ? soilGo.GetComponent<SpriteRenderer>() : null,
                    cropSr = cSr
                });
                pIdx++;
            }
        }

        // 3. Cozy Greenhouse Tool Shed (Seed shop & Sell produce!) + Stone Well + Benches + Lanterns
        if (_shedSp != null) CreateDepthSorted("Garden_Tool_Shed", props, _shedSp, GridToLocal(26f, 11f), 1.05f);
        if (_wellSp != null) CreateDepthSorted("Garden_Stone_Well", props, _wellSp, GridToLocal(11.5f, 14f), 0.90f);
        if (_benchSp != null)
        {
            CreateDepthSorted("Garden_Bench_1", props, _benchSp, GridToLocal(20.5f, 16.0f), 0.78f);
            CreateDepthSorted("Garden_Bench_2", props, _benchSp, GridToLocal(14.5f, 16.0f), 0.78f);
        }
        if (_lanternSp != null)
        {
            Vector2[] lts = { new Vector2(16f, 12.2f), new Vector2(20f, 12.2f), new Vector2(16f, 19.2f), new Vector2(20f, 19.2f), new Vector2(24f, 14.5f) };
            for (int i = 0; i < lts.Length; i++)
                CreateDepthSorted($"Garden_Lantern_{i}", props, _lanternSp, GridToLocal(lts[i].x, lts[i].y), 0.68f);
        }

        // 4. 8 Harvestable Forageable Spots (3 berry bushes, 3 apple trees, 2 pond lotus flowers)
        AddForage(props, "red_berry", "Quả mọng đỏ", 18, 12, 18, 14, new Vector2(8f, 16f), _bushFull, _bushEmpty, 0.92f, "FantasiaGarden/icon_red_berry");
        AddForage(props, "red_berry", "Quả mọng đỏ", 18, 12, 18, 14, new Vector2(29f, 17f), _bushFull, _bushEmpty, 0.92f, "FantasiaGarden/icon_red_berry");
        AddForage(props, "red_berry", "Quả mọng đỏ", 18, 12, 18, 14, new Vector2(21f, 29f), _bushFull, _bushEmpty, 0.92f, "FantasiaGarden/icon_red_berry");
        AddForage(props, "garden_apple", "Táo ngọt vườn", 28, 10, 24, 18, new Vector2(7.0f, 25.0f), _appleFull, _appleEmpty, 1.32f, "FantasiaGarden/icon_garden_apple");
        AddForage(props, "garden_apple", "Táo ngọt vườn", 28, 10, 24, 18, new Vector2(30.2f, 26.2f), _appleFull, _appleEmpty, 1.36f, "FantasiaGarden/icon_garden_apple");
        AddForage(props, "garden_apple", "Táo ngọt vườn", 28, 10, 24, 18, new Vector2(28.4f, 14.8f), _appleFull, _appleEmpty, 1.24f, "FantasiaGarden/icon_garden_apple");
        AddForage(props, "lotus_dew", "Hoa sen sương mai", 40, 35, 0, 32, new Vector2(24.0f, 22.0f), _lotusFull, _lotusEmpty, 0.90f, "FantasiaGarden/icon_lotus_dew");
        AddForage(props, "lotus_dew", "Hoa sen sương mai", 40, 35, 0, 32, new Vector2(25.0f, 25.0f), _lotusFull, _lotusEmpty, 0.90f, "FantasiaGarden/icon_lotus_dew");

        // 5. Organic Randomized Meadow Woodland Border & Decorative Groves (no rigid grid!)
        var treePool = new List<Sprite>();
        if (_oakSp != null) treePool.Add(_oakSp);
        if (_appleEmpty != null) treePool.Add(_appleEmpty);
        if (treePool.Count > 0)
        {
            var placedTrees = new List<Vector2>();
            bool CanPlaceTree(float tx, float ty, float minDist)
            {
                if (tx < 1.5f || tx > mapWidth - 2.0f || ty < 1.5f || ty > mapHeight - 2.0f) return false;
                // Keep interior core (paths, 16 soil plots, pond, shed, well, TP pillar, guest spawns) 100% open
                if (tx >= 7.0f && tx <= 29.5f && ty >= 7.8f && ty <= 29.8f) return false;
                // Keep shed front & pond bank readable
                if (Vector2.Distance(new Vector2(tx, ty), new Vector2(26f, 11f)) < 5.0f) return false;
                if (Vector2.Distance(new Vector2(tx, ty), new Vector2(18f, 11.8f)) < 4.5f) return false;
                for (int k = 0; k < placedTrees.Count; k++)
                    if (Vector2.Distance(placedTrees[k], new Vector2(tx, ty)) < minDist) return false;
                return true;
            }

            // Natural border forest with organic jitter, varied sizes (1.16–1.56x) & random flipX
            int treeIdx = 0;
            for (int attempt = 0; attempt < 420 && placedTrees.Count < 74; attempt++)
            {
                int side = rng.Next(4);
                float gx, gy;
                if (side == 0) { gx = 1.6f + (float)rng.NextDouble() * (mapWidth - 3.6f); gy = 1.6f + (float)rng.NextDouble() * 5.0f; }
                else if (side == 1) { gx = 1.6f + (float)rng.NextDouble() * (mapWidth - 3.6f); gy = mapHeight - 6.2f + (float)rng.NextDouble() * 4.5f; }
                else if (side == 2) { gx = 1.6f + (float)rng.NextDouble() * 4.8f; gy = 4.0f + (float)rng.NextDouble() * (mapHeight - 8.0f); }
                else { gx = mapWidth - 6.2f + (float)rng.NextDouble() * 4.5f; gy = 4.0f + (float)rng.NextDouble() * (mapHeight - 8.0f); }

                if (!CanPlaceTree(gx, gy, 2.35f)) continue;
                placedTrees.Add(new Vector2(gx, gy));
                Sprite tsp = treePool[rng.Next(treePool.Count)];
                float tsc = 1.16f + (float)rng.NextDouble() * 0.40f;
                GameObject tGo = CreateSprite($"GardenOak_{treeIdx++}", props, tsp, GridToLocal(gx, gy), tsc, -Mathf.RoundToInt(GridToLocal(gx, gy).y * sortScale));
                if (tGo != null && tGo.TryGetComponent(out SpriteRenderer tsr)) tsr.flipX = rng.Next(2) == 0;
            }

            // A few cozy accent shrubs & meadow trees tucked into outer lawn corners
            Vector2[] cornerAccents = { new Vector2(8.8f, 10.0f), new Vector2(13.2f, 8.8f), new Vector2(22.2f, 8.9f), new Vector2(8.4f, 29.5f), new Vector2(28.5f, 28.8f) };
            for (int i = 0; i < cornerAccents.Length; i++)
            {
                Vector2 g = cornerAccents[i] + new Vector2(((float)rng.NextDouble() - 0.5f) * 1.1f, ((float)rng.NextDouble() - 0.5f) * 0.9f);
                Sprite tsp = treePool[rng.Next(treePool.Count)];
                GameObject tGo = CreateSprite($"GardenGrove_{i}", props, tsp, GridToLocal(g.x, g.y), 1.08f + (float)rng.NextDouble() * 0.24f, -Mathf.RoundToInt(GridToLocal(g.x, g.y).y * sortScale));
                if (tGo != null && tGo.TryGetComponent(out SpriteRenderer tsr)) tsr.flipX = rng.Next(2) == 0;
            }
        }
        // Scatter a few wild non-forage leafy bushes organically near fences & corners
        if (_bushEmpty != null)
        {
            Vector2[] decorBushes =
            {
                new Vector2(6.6f, 8.4f), new Vector2(14.0f, 7.6f), new Vector2(21.6f, 7.8f),
                new Vector2(29.8f, 9.0f), new Vector2(6.9f, 20.5f), new Vector2(30.4f, 21.8f),
                new Vector2(12.2f, 30.2f), new Vector2(25.2f, 30.1f), new Vector2(16.6f, 30.4f),
            };
            for (int i = 0; i < decorBushes.Length; i++)
            {
                Vector2 bg = decorBushes[i] + new Vector2(((float)rng.NextDouble() - 0.5f) * 0.8f, ((float)rng.NextDouble() - 0.5f) * 0.6f);
                GameObject bGo = CreateSprite($"GardenBushDecor_{i}", props, _bushEmpty, GridToLocal(bg.x, bg.y), 0.78f + (float)rng.NextDouble() * 0.28f, -Mathf.RoundToInt(GridToLocal(bg.x, bg.y).y * sortScale));
                if (bGo != null && bGo.TryGetComponent(out SpriteRenderer bsr)) bsr.flipX = rng.Next(2) == 0;
            }
        }
        if (_fenceSp != null)
        {
            for (int gx = 6; gx <= 30; gx += 3)
            {
                CreateDepthSorted($"Fence_N_{gx}", props, _fenceSp, GridToLocal(gx, 6.2f), 0.85f);
                CreateDepthSorted($"Fence_S_{gx}", props, _fenceSp, GridToLocal(gx, 31.2f), 0.85f);
            }
        }

        // 6. Spawn a live animated Teleport Pillar directly under FantasiaGardenRoot
        // (must share the same parent as playerTransform so TeleportPillar25D detects proximity!).
        SpawnReturnTeleportPillar(transform);

        _boundsBuilt = false;
        EnsureBounds();
        SyncPlotVisuals();
        _built = true;
    }

    private void SpawnReturnTeleportPillar(Transform parent)
    {
        Transform prev = parent.Find("TP_Fantasia_Garden");
        if (prev != null)
        {
            if (Application.isPlaying) Destroy(prev.gameObject);
            else DestroyImmediate(prev.gameObject);
        }

        GameObject pGo = new GameObject("TP_Fantasia_Garden");
        pGo.transform.SetParent(parent, false);
        Vector2 pos = PillarLocalPosition;
        pGo.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        pGo.transform.localScale = Vector3.one * (0.92f * TeleportPillar25D.PillarScaleMultiplier);
        SpriteRenderer sr = pGo.AddComponent<SpriteRenderer>();
        if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
        sr.sortingOrder = -Mathf.RoundToInt(pos.y * sortScale);

        TeleportPillar25D tp = pGo.AddComponent<TeleportPillar25D>();
        var bf = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
        var fFrames = typeof(TeleportPillar25D).GetField("frames", bf);
        if (fFrames != null)
        {
            TeleportPillar25D[] allPillars = FindObjectsByType<TeleportPillar25D>(FindObjectsInactive.Include);
            for (int i = 0; i < allPillars.Length; i++)
            {
                TeleportPillar25D candidate = allPillars[i];
                if (candidate == null || candidate == tp) continue;
                Sprite[] srcFrames = fFrames.GetValue(candidate) as Sprite[];
                if (srcFrames != null && srcFrames.Length > 0)
                {
                    fFrames.SetValue(tp, srcFrames);
                    sr.sprite = srcFrames[0];
                    break;
                }
            }
        }
        ResolveRefs();
        var bfi = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        typeof(TeleportPillar25D).GetField("waypointId", bfi)?.SetValue(tp, "TP_Fantasia_Garden");
        typeof(TeleportPillar25D).GetField("displayName", bfi)?.SetValue(tp, "Vườn Cây");
        typeof(TeleportPillar25D).GetField("regionLabel", bfi)?.SetValue(tp, "Chỉ đến bằng dịch chuyển");
        typeof(TeleportPillar25D).GetField("spriteRenderer", bfi)?.SetValue(tp, sr);
        typeof(TeleportPillar25D).GetField("interactRadius", bfi)?.SetValue(tp, 1.45f);
        if (_playerMover != null) typeof(TeleportPillar25D).GetField("playerTransform", bfi)?.SetValue(tp, _playerMover.transform);
        if (_hud != null) typeof(TeleportPillar25D).GetField("hud", bfi)?.SetValue(tp, _hud);
        ZoneTransitionManager25D zm = FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        if (zm != null) typeof(TeleportPillar25D).GetField("zoneManager", bfi)?.SetValue(tp, zm);
        tp.UpdateDepthSort();
    }

    private void AddForage(Transform parent, string itemId, string name, int hp, int st, int hg, int sellG,
                           Vector2 grid, Sprite full, Sprite empty, float scale, string iconRes)
    {
        Vector2 pos = GridToLocal(grid.x, grid.y);
        int order = -Mathf.RoundToInt(pos.y * sortScale) + (itemId == "lotus_dew" ? -20 : 0);
        GameObject go = CreateSprite($"Forage_{itemId}_{_forages.Count}", parent, full, pos, scale, order);
        _forages.Add(new ForageRuntime
        {
            index = _forages.Count,
            itemId = itemId,
            displayName = name,
            healHp = hp,
            restoreStamina = st,
            restoreHunger = hg,
            sellPriceGold = sellG,
            gridPos = grid,
            localPos = pos,
            cooldown = 0f,
            sr = go != null ? go.GetComponent<SpriteRenderer>() : null,
            fullSprite = full,
            emptySprite = empty,
            iconRes = iconRes
        });
    }

    private void EnsureBounds()
    {
        if (_boundsBuilt) return;
        _blockedRects.Clear();
        // Garden koi pond (lotus flowers remain reachable from the bank!)
        _blockedRects.Add(new Rect(23.1f, 21.1f, 6.8f, 5.8f));
        // Greenhouse shed & well
        _blockedRects.Add(new Rect(24.2f, 9.2f, 3.6f, 3.2f));
        _blockedRects.Add(new Rect(10.6f, 13.0f, 1.8f, 1.8f));
        _boundsBuilt = true;
    }

    public bool IsWalkableLocal(Vector2 localPos)
    {
        EnsureBounds();
        Vector2 g = LocalToGrid(localPos);
        if (g.x < 5.5f || g.x > mapWidth - 5.5f || g.y < 6.8f || g.y > mapHeight - 5.2f)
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

    private void Update()
    {
        // Advance crop growth timers
        float dt = Time.deltaTime;
        for (int i = 0; i < s_state.plots.Count; i++)
        {
            PlotState ps = s_state.plots[i];
            if (ps.cropKind != 0)
            {
                CropDef def = GetCropDef((CropKind)ps.cropKind);
                if (ps.elapsed < def.growSeconds)
                    ps.elapsed = Mathf.Min(def.growSeconds, ps.elapsed + dt * (ps.watered ? 2.0f : 1.0f));
            }
        }
        // Advance forageable respawn timers
        for (int i = 0; i < _forages.Count; i++)
        {
            ForageRuntime f = _forages[i];
            if (f.cooldown > 0f)
            {
                f.cooldown -= dt;
                if (f.cooldown <= 0f)
                {
                    f.cooldown = 0f;
                    if (f.sr != null && f.fullSprite != null) f.sr.sprite = f.fullSprite;
                }
            }
        }

        SyncPlotVisuals();

        if (_seedModalOpen || _shedShopOpen)
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                CloseModals();
            return;
        }

        ResolveRefs();
        if (_playerMover == null || _playerMover.transform.parent != transform) return;
        if (_hud != null && _hud.IsAnyPanelOpen) return;

        Vector2 pLocal = new Vector2(_playerMover.transform.localPosition.x, _playerMover.transform.localPosition.y);

        // Register shed interaction
        if (Vector2.Distance(pLocal, ShedDoorLocalPosition) <= 1.75f)
        {
            InteractionMenu25D.EnsureInstance(_hud).Register(this, "Nhà kho Hạt giống & Bán hàng", OpenShedShop);
        }

        // Register nearest plot interaction
        PlotRuntime bestPlot = null;
        float bestPD = 1.15f;
        for (int i = 0; i < _plots.Count; i++)
        {
            float d = Vector2.Distance(pLocal, _plots[i].localPos);
            if (d < bestPD) { bestPD = d; bestPlot = _plots[i]; }
        }
        if (bestPlot != null)
        {
            PlotState st = s_state.plots[bestPlot.index];
            int idx = bestPlot.index;
            if (st.cropKind == 0)
            {
                InteractionMenu25D.EnsureInstance(_hud).Register(bestPlot.soilSr, "Trồng cây (Ô đất trống)", () => OpenSeedModal(idx));
            }
            else
            {
                CropDef def = GetCropDef((CropKind)st.cropKind);
                if (st.elapsed >= def.growSeconds)
                {
                    InteractionMenu25D.EnsureInstance(_hud).Register(bestPlot.soilSr, $"Thu hoạch {def.displayName}", () => HarvestPlot(idx));
                }
                else if (!st.watered)
                {
                    InteractionMenu25D.EnsureInstance(_hud).Register(bestPlot.soilSr, $"Tưới nước ({def.displayName})", () => WaterPlot(idx));
                }
                else
                {
                    int left = Mathf.CeilToInt((def.growSeconds - st.elapsed) * 0.5f);
                    InteractionMenu25D.EnsureInstance(_hud).Register(bestPlot.soilSr, $"{def.displayName} (còn {left}s)", () =>
                    {
                        if (_hud != null) _hud.ShowToast($"{def.displayName} đang lớn nhanh (đã tưới nước, còn ~{left}s)!");
                    });
                }
            }
        }

        // Register nearest forageable interaction
        for (int i = 0; i < _forages.Count; i++)
        {
            ForageRuntime f = _forages[i];
            if (f.cooldown > 0f) continue;
            float rad = f.itemId == "lotus_dew" ? 2.15f : 1.35f;
            if (Vector2.Distance(pLocal, f.localPos) <= rad)
            {
                ForageRuntime cap = f;
                InteractionMenu25D.EnsureInstance(_hud).Register(cap.sr, $"Hái {cap.displayName}", () => HarvestForage(cap));
            }
        }
    }

    private void SyncPlotVisuals()
    {
        for (int i = 0; i < _plots.Count && i < s_state.plots.Count; i++)
        {
            PlotRuntime pr = _plots[i];
            PlotState st = s_state.plots[i];
            if (pr.soilSr != null) pr.soilSr.sprite = st.watered ? _soilWet : _soilDry;
            if (pr.cropSr == null) continue;
            if (st.cropKind == 0)
            {
                pr.cropSr.enabled = false;
                continue;
            }
            pr.cropSr.enabled = true;
            CropDef def = GetCropDef((CropKind)st.cropKind);
            float ratio = Mathf.Clamp01(st.elapsed / Mathf.Max(1f, def.growSeconds));
            if (ratio < 0.35f) pr.cropSr.sprite = _seedSp;
            else if (ratio < 0.99f) pr.cropSr.sprite = _sproutSp;
            else
            {
                _cropSprites.TryGetValue(def.kind, out Sprite ripe);
                pr.cropSr.sprite = ripe ?? _sproutSp;
                // Gentle ripe harvest bob
                pr.cropSr.transform.localPosition = new Vector3(pr.localPos.x, pr.localPos.y + 0.06f + Mathf.Sin(Time.time * 3.5f + i) * 0.03f, 0f);
                continue;
            }
            pr.cropSr.transform.localPosition = new Vector3(pr.localPos.x, pr.localPos.y + 0.06f, 0f);
        }
    }

    private void OpenSeedModal(int plotIdx)
    {
        _selectedPlotIdx = plotIdx;
        _seedModalOpen = true;
        _shedShopOpen = false;
        if (_hud != null) _hud.SetExternalPanelOpen(true);
    }

    private void OpenShedShop()
    {
        _shedShopOpen = true;
        _seedModalOpen = false;
        if (_hud != null) _hud.SetExternalPanelOpen(true);
    }

    private void CloseModals()
    {
        _seedModalOpen = false;
        _shedShopOpen = false;
        _selectedPlotIdx = -1;
        if (_hud != null) _hud.SetExternalPanelOpen(false);
    }

    private void PlantSeed(int plotIdx, CropKind kind)
    {
        if (plotIdx < 0 || plotIdx >= s_state.plots.Count) return;
        if (GetSeedCount(kind) <= 0)
        {
            if (_hud != null) _hud.ShowToast("Hết hạt giống! Hãy mua thêm ở Nhà kho Hạt giống.");
            return;
        }
        AddSeedCount(kind, -1);
        PlotState ps = s_state.plots[plotIdx];
        ps.cropKind = (int)kind;
        ps.elapsed = 0f;
        ps.watered = false;
        CropDef def = GetCropDef(kind);
        GameAudioManager25D.PlayGardenPlant();
        if (_hud != null) _hud.ShowToast($"Đã gieo {def.displayName}! Tưới nước để lớn nhanh gấp đôi.");
        CloseModals();
        SyncPlotVisuals();
    }

    private void WaterPlot(int plotIdx)
    {
        if (plotIdx < 0 || plotIdx >= s_state.plots.Count) return;
        PlotState ps = s_state.plots[plotIdx];
        ps.watered = true;
        CropDef def = GetCropDef((CropKind)ps.cropKind);
        GameAudioManager25D.PlayGardenWater();
        if (_hud != null) _hud.ShowToast($"Đã tưới nước cho {def.displayName}! (Tốc độ lớn x2)");
        SyncPlotVisuals();
    }

    private void HarvestPlot(int plotIdx)
    {
        if (plotIdx < 0 || plotIdx >= s_state.plots.Count) return;
        PlotState ps = s_state.plots[plotIdx];
        CropDef def = GetCropDef((CropKind)ps.cropKind);
        if (_inventory != null)
        {
            Texture2D icon = Resources.Load<Texture2D>(def.iconRes);
            bool added = _inventory.AddItem(new PlayerInventoryStatus25D.InventoryItem
            {
                id = def.id,
                displayName = def.displayName,
                description = $"Nông sản tươi từ Vườn Cây. Hồi {def.healHp} HP, {def.restoreStamina} TL, {def.restoreHunger} Đói. Bán được {def.sellPriceGold} G.",
                category = PlayerInventoryStatus25D.ItemCategory.Consumable,
                quantity = 1,
                healHp = def.healHp,
                restoreStamina = def.restoreStamina,
                restoreHunger = def.restoreHunger,
                icon = icon
            });
            if (!added)
            {
                if (_hud != null) _hud.ShowToast("Túi đồ đã đầy! Dùng hoặc bán bớt nông sản.");
                return;
            }
            _inventory.AddExpAndGold(15, 0);
        }
        ps.cropKind = 0;
        ps.elapsed = 0f;
        ps.watered = false;
        OnAnyCropHarvested?.Invoke(def.id, 1);
        if (_hud != null) _hud.ShowToast($"Đã thu hoạch {def.displayName} (+15 EXP)!");
        SyncPlotVisuals();
    }

    private void HarvestForage(ForageRuntime f)
    {
        if (_inventory != null)
        {
            Texture2D icon = Resources.Load<Texture2D>(f.iconRes);
            bool added = _inventory.AddItem(new PlayerInventoryStatus25D.InventoryItem
            {
                id = f.itemId,
                displayName = f.displayName,
                description = $"Hái lượm từ Vườn Cây. Hồi {f.healHp} HP, {f.restoreStamina} TL, {f.restoreHunger} Đói. Bán được {f.sellPriceGold} G.",
                category = PlayerInventoryStatus25D.ItemCategory.Consumable,
                quantity = 1,
                healHp = f.healHp,
                restoreStamina = f.restoreStamina,
                restoreHunger = f.restoreHunger,
                icon = icon
            });
            if (!added)
            {
                if (_hud != null) _hud.ShowToast("Túi đồ đã đầy!");
                return;
            }
            _inventory.AddExpAndGold(8, 0);
        }
        f.cooldown = 60f;
        if (f.sr != null && f.emptySprite != null) f.sr.sprite = f.emptySprite;
        OnAnyCropHarvested?.Invoke(f.itemId, 1);
        if (_hud != null) _hud.ShowToast($"Đã hái {f.displayName} (+8 EXP) • Mọc lại sau 60s");
    }

    private void CreateTextures()
    {
        _dimTex = MakeTex(new Color(0.02f, 0.03f, 0.05f, 0.65f));
        _panelTex = MakeTex(new Color(0.09f, 0.12f, 0.11f, 0.97f));
        _hdrTex = MakeTex(new Color(0.13f, 0.20f, 0.15f, 1f));
        _cardTex = MakeTex(new Color(0.14f, 0.18f, 0.16f, 0.98f));
        _goldBorder = MakeTex(new Color(0.92f, 0.74f, 0.34f, 1f));
        _slateBorder = MakeTex(new Color(0.32f, 0.42f, 0.36f, 1f));
        _btnGreen = MakeTex(new Color(0.18f, 0.50f, 0.32f, 1f));
        _btnGreenH = MakeTex(new Color(0.26f, 0.64f, 0.42f, 1f));
        _btnGold = MakeTex(new Color(0.76f, 0.56f, 0.20f, 1f));
        _btnGoldH = MakeTex(new Color(0.90f, 0.68f, 0.28f, 1f));
        _btnSlate = MakeTex(new Color(0.24f, 0.30f, 0.28f, 1f));
        _btnSlateH = MakeTex(new Color(0.32f, 0.40f, 0.38f, 1f));
    }

    private void InitStyles()
    {
        if (_titleSt != null) return;
        _titleSt = new GUIStyle(GUI.skin.label) { fontSize = 17, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.98f, 0.86f, 0.46f) } };
        _subSt = new GUIStyle(GUI.skin.label) { fontSize = 12, normal = { textColor = new Color(0.78f, 0.88f, 0.80f) } };
        _itemSt = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
        _descSt = new GUIStyle(GUI.skin.label) { fontSize = 11, normal = { textColor = new Color(0.74f, 0.82f, 0.76f) } };
        _btnSt = new GUIStyle(GUI.skin.button) { fontSize = 12, fontStyle = FontStyle.Bold, normal = { textColor = Color.white, background = _btnSlate }, hover = { textColor = Color.white, background = _btnSlateH } };
        _btnGreenSt = new GUIStyle(_btnSt) { normal = { textColor = Color.white, background = _btnGreen }, hover = { textColor = Color.white, background = _btnGreenH } };
        _btnGoldSt = new GUIStyle(_btnSt) { normal = { textColor = Color.white, background = _btnGold }, hover = { textColor = Color.white, background = _btnGoldH } };
    }

    private void OnGUI()
    {
        if ((!_seedModalOpen && !_shedShopOpen) || GameTitleMenu25D.IsOverlayOpen) return;
        InitStyles();
        GUI.depth = -210;
        Matrix4x4 prev = ResponsiveGUI25D.Begin(out float vw, out float vh);
        GUI.DrawTexture(new Rect(0, 0, vw, vh), _dimTex);

        Rect safe = ResponsiveGUI25D.GetSafeRect(vw, vh);
        Rect panel = ResponsiveGUI25D.FitModal(safe, 560f, _shedShopOpen ? 520f : 390f, 14f);
        float pw = panel.width;
        float ph = panel.height;
        if (Event.current.type == EventType.MouseDown && !panel.Contains(Event.current.mousePosition))
            Event.current.Use();

        DrawFrame(panel, _panelTex, _goldBorder, 2f);
        GUI.DrawTexture(new Rect(panel.x + 2, panel.y + 2, panel.width - 4, 58), _hdrTex);
        string title = _seedModalOpen ? "CHỌN HẠT GIỐNG GIEO TRỒNG" : "NHÀ KHO HẠT GIỐNG & BÁN NÔNG SẢN";
        int gold = _inventory != null ? _inventory.FantasiaGold : 0;
        GUI.Label(new Rect(panel.x + 18, panel.y + 10, pw - 110, 24), title, _titleSt);
        GUI.Label(new Rect(panel.x + 18, panel.y + 34, pw - 110, 18), $"Vàng Fantasia hiện có: {gold:N0} G", _subSt);
        if (GUI.Button(new Rect(panel.xMax - 82, panel.y + 14, 66, 28), "Đóng", _btnSt))
            CloseModals();

        float cy = panel.y + 74f;
        for (int i = 0; i < Crops.Length; i++)
        {
            CropDef c = Crops[i];
            Rect row = new Rect(panel.x + 16f, cy, pw - 32f, 64f);
            DrawFrame(row, _cardTex, _slateBorder, 1f);
            Texture2D ic = Resources.Load<Texture2D>(c.iconRes);
            if (ic != null) GUI.DrawTexture(new Rect(row.x + 8, row.y + 8, 48, 48), ic, ScaleMode.ScaleToFit, true);

            int seeds = GetSeedCount(c.kind);
            GUI.Label(new Rect(row.x + 66, row.y + 8, 260, 20), $"{c.displayName}  (Hạt: {seeds})", _itemSt);
            GUI.Label(new Rect(row.x + 66, row.y + 30, 300, 20), $"Lớn {c.growSeconds:0}s • Bán {c.sellPriceGold} G • Hồi {c.healHp}HP/{c.restoreStamina}TL/{c.restoreHunger}Đói", _descSt);

            if (_seedModalOpen)
            {
                if (GUI.Button(new Rect(row.xMax - 118, row.y + 16, 106, 32), "Gieo ngay", _btnGreenSt))
                    PlantSeed(_selectedPlotIdx, c.kind);
            }
            else
            {
                if (GUI.Button(new Rect(row.xMax - 208, row.y + 16, 98, 32), $"Mua hạt {c.seedCostGold}G", _btnGreenSt))
                {
                    if (_inventory != null && _inventory.SpendGold(c.seedCostGold))
                    {
                        AddSeedCount(c.kind, 1);
                        if (_hud != null) _hud.ShowToast($"Đã mua +1 hạt {c.displayName} (-{c.seedCostGold} G)");
                    }
                    else if (_hud != null) _hud.ShowToast($"Không đủ {c.seedCostGold} G!");
                }
                int owned = (_inventory != null && _inventory.FindItem(c.id) != null) ? _inventory.FindItem(c.id).quantity : 0;
                if (GUI.Button(new Rect(row.xMax - 102, row.y + 16, 92, 32), $"Bán ({owned})", _btnGoldSt))
                {
                    if (owned > 0 && _inventory.ConsumeItemById(c.id))
                    {
                        _inventory.AddGold(c.sellPriceGold);
                        if (_hud != null) _hud.ShowToast($"Đã bán 1 {c.displayName} (+{c.sellPriceGold} G)");
                    }
                }
            }
            cy += 72f;
        }

        if (_shedShopOpen)
        {
            // Quick-sell row for foraged wild items
            var wild = new (string id, string nm, int g)[]
            {
                ("red_berry", "Quả mọng", 14),
                ("garden_apple", "Táo ngọt", 18),
                ("lotus_dew", "Hoa sen", 32),
            };
            float bx = panel.x + 16f;
            float bw = (pw - 48f) / 3f;
            for (int i = 0; i < wild.Length; i++)
            {
                var w = wild[i];
                int owned = (_inventory != null && _inventory.FindItem(w.id) != null) ? _inventory.FindItem(w.id).quantity : 0;
                if (GUI.Button(new Rect(bx + i * (bw + 8f), cy + 6f, bw, 34f), $"Bán {w.nm} ({owned}) +{w.g}G", _btnGoldSt))
                {
                    if (owned > 0 && _inventory.ConsumeItemById(w.id))
                    {
                        _inventory.AddGold(w.g);
                        if (_hud != null) _hud.ShowToast($"Đã bán 1 {w.nm} (+{w.g} G)");
                    }
                }
            }
            if (GUI.Button(new Rect(panel.x + 16f, panel.yMax - 48f, pw - 32f, 32f), "Mở Danh sách Bạn bè & Mời về Vườn [F]", _btnSt))
            {
                CloseModals();
                if (FriendshipSystem25D.Instance != null) FriendshipSystem25D.Instance.SetMenuOpen(true);
            }
        }

        GUI.matrix = prev;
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

    private static void DrawFrame(Rect r, Texture2D bg, Texture2D b, float t)
    {
        GUI.DrawTexture(r, bg);
        GUI.DrawTexture(new Rect(r.x, r.y, r.width, t), b);
        GUI.DrawTexture(new Rect(r.x, r.yMax - t, r.width, t), b);
        GUI.DrawTexture(new Rect(r.x, r.y, t, r.height), b);
        GUI.DrawTexture(new Rect(r.xMax - t, r.y, t, r.height), b);
    }

    private static Texture2D MakeTex(Color c)
    {
        var t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        t.SetPixel(0, 0, c);
        t.Apply();
        return t;
    }

    private static void DestroyTex(Texture2D t)
    {
        if (t != null) Destroy(t);
    }
}
