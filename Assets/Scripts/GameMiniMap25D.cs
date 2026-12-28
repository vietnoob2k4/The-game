using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Responsive live Minimap (top-right, below ≡ Menu) + expandable Full-Screen Map Overlay ([M] or tap)
/// featuring two switchable tabs:
///   1. "Bản đồ hiện tại" — cached live terrain radar built directly from the active zone's SpriteRenderers
///      with real-time markers for Player (gold chevron), Companions (cyan), NPCs (emerald),
///      Enemies/Bosses (crimson), and Gates/Portals (amber/violet diamond).
///   2. "Toàn thế giới" — interactive World Atlas showing all 23 interconnected maps across
///      Thế giới thực (12) and Fantasia (11), current location highlight, Allow Contents lock badges,
///      and clickable map node details.
/// Auto-spawns on AfterSceneLoad just like MobileControls25D (zero scene edits required).
/// </summary>
[DisallowMultipleComponent]
public class GameMiniMap25D : MonoBehaviour
{
    public static GameMiniMap25D Instance { get; private set; }
    public static bool IsMapOpen { get; private set; }

    public enum MapTab { CurrentZone = 0, WorldAtlas = 1 }
    private enum AtlasFilter { All = 0, RealWorld = 1, Fantasia = 2 }

    private struct EntityDot
    {
        public Vector2 localPos;
        public Color color;
        public float radius;
        public bool isDiamond;
        public bool isBoss;
        public string label;
    }

    private struct AtlasNode
    {
        public ZoneTransitionManager25D.ActiveZone zone;
        public string shortName;
        public bool isFantasia;
        public Vector2 normPos; // (0..1, 0..1) inside the atlas canvas
        public string desc;
        public string linksText;
    }

    private struct AtlasEdge
    {
        public ZoneTransitionManager25D.ActiveZone a;
        public ZoneTransitionManager25D.ActiveZone b;
        public bool isPortal;
    }

    [Header("Optional Scene Refs (Auto-resolved)")]
    [SerializeField] private ZoneTransitionManager25D zoneManager;
    [SerializeField] private PlayerMover25D playerMover;
    [SerializeField] private PlayerSpriteAnimator25D playerAnimator;
    [SerializeField] private GameHUD25D hud;

    private bool _expanded;
    private bool _tookExternalLock;
    private MapTab _activeTab = MapTab.CurrentZone;
    private AtlasFilter _atlasFilter = AtlasFilter.All;
    private ZoneTransitionManager25D.ActiveZone _selectedAtlasZone = ZoneTransitionManager25D.ActiveZone.FantasiaForest;

    // Live cached terrain minimap
    private ZoneTransitionManager25D.ActiveZone _bakedZone = (ZoneTransitionManager25D.ActiveZone)(-1);
    private Transform _bakedRoot;
    private Texture2D _zoneTex;
    private Rect _zoneLocalBounds = new Rect(-10f, -10f, 20f, 20f);
    private readonly List<Vector2> _gateLocalPositions = new List<Vector2>();
    private readonly List<EntityDot> _dynamicDots = new List<EntityDot>();
    private float _nextDotRefreshTime;

    // Cached entity refs in current zone (refreshed on zone enter & every ~2s)
    private CompanionNPC25D[] _cachedCompanions = new CompanionNPC25D[0];
    private WolfEnemy25D[] _cachedEnemies = new WolfEnemy25D[0];
    private MonoBehaviour[] _cachedNpcs = new MonoBehaviour[0];
    private float _nextScanTime;

    // UI textures & styles
    private Texture2D _panelBg;
    private Texture2D _mapBg;
    private Texture2D _borderCol;
    private Texture2D _goldCol;
    private Texture2D _btnBg;
    private Texture2D _btnActiveBg;
    private Texture2D _whiteTex;
    private Texture2D _circleTex;
    private Texture2D _diamondTex;
    private Texture2D _lockedBg;

    private GUIStyle _hdrStyle;
    private GUIStyle _smallStyle;
    private GUIStyle _tinyStyle;
    private GUIStyle _btnStyle;
    private GUIStyle _btnActiveStyle;
    private GUIStyle _nodeStyle;
    private GUIStyle _titleStyle;

    private static readonly AtlasNode[] WorldNodes =
    {
        // === THẾ GIỚI THỰC (15 maps, left side x: 0.06 .. 0.44) ===
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.Rooftop, shortName = "Tầng thượng", isFantasia = false, normPos = new Vector2(0.14f, 0.14f), desc = "Sân thượng chung cư, có Yuna và cô gái cáo tóc trắng đi dạo.", linksText = "Nối với: Hành lang" },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.Hallway, shortName = "Hành lang", isFantasia = false, normPos = new Vector2(0.14f, 0.34f), desc = "Hành lang căn hộ cùng hàng xóm và thang máy xuống phố.", linksText = "Nối với: Trong nhà, Tầng thượng, Sảnh & Đường phố" },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.MainHouse, shortName = "Trong nhà", isFantasia = false, normPos = new Vector2(0.06f, 0.56f), desc = "Căn hộ của nhân vật chính (tủ đồ, trang phục, giường ngủ).", linksText = "Nối với: Hành lang" },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.Street, shortName = "Đường phố", isFantasia = false, normPos = new Vector2(0.19f, 0.56f), desc = "Sảnh chung cư, đường phố chính, Tiệm sửa xe & cổng dịch chuyển tới Fantasia.", linksText = "Nối với: Hành lang, Khu phố, Tiệm sửa xe, Phố Gym, Rừng Fantasia" },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.BikeShopInterior, shortName = "Tiệm sửa xe", isFantasia = false, normPos = new Vector2(0.21f, 0.36f), desc = "Tiệm sửa xe & độ động cơ xe máy cùng Thợ máy Hùng và Vy phụ tùng.", linksText = "Nối với: Đường phố" },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.Neighborhood, shortName = "Khu phố", isFantasia = false, normPos = new Vector2(0.13f, 0.78f), desc = "Khu phố thương mại phía tây với cửa hàng tiện lợi và tiệm vàng.", linksText = "Nối với: Đường phố, Tiệm tạp hoá, Tiệm Vàng" },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.GroceryStore, shortName = "Tiệm tạp hoá", isFantasia = false, normPos = new Vector2(0.06f, 0.92f), desc = "Mua đồ ăn và vật phẩm hồi phục bằng tiền Việt (đ).", linksText = "Nối với: Khu phố" },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.GoldShop, shortName = "Tiệm Vàng", isFantasia = false, normPos = new Vector2(0.20f, 0.92f), desc = "Mua/bán vàng và quy đổi giữa tiền Việt (đ) với tiền Fantasia (G).", linksText = "Nối với: Khu phố" },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.GymStreet, shortName = "Phố Gym", isFantasia = false, normPos = new Vector2(0.31f, 0.44f), desc = "Con phố dẫn tới phòng tập Gym, Bệnh viện và hướng sang công viên.", linksText = "Nối với: Đường phố, Phòng Gym, Bệnh viện, Công viên" },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.GymInterior, shortName = "Phòng Gym", isFantasia = false, normPos = new Vector2(0.28f, 0.22f), desc = "Phòng tập thể hình cùng quản lý Yaya, Cammy và Chunli.", linksText = "Nối với: Phố Gym" },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.HospitalInterior, shortName = "Bệnh viện", isFantasia = false, normPos = new Vector2(0.40f, 0.28f), desc = "Bệnh viện hiện đại trên Phố Gym: khám chữa hồi đầy HP/Thể lực cùng Bác sĩ Minh và Y tá Linh.", linksText = "Nối với: Phố Gym" },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.Park, shortName = "Công viên", isFantasia = false, normPos = new Vector2(0.38f, 0.64f), desc = "Công viên trung tâm có đài phun nước và lối đi bộ rợp cây.", linksText = "Nối với: Phố Gym, Khu phố Đông" },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.EastStreet, shortName = "Phố Đông", isFantasia = false, normPos = new Vector2(0.42f, 0.84f), desc = "Khu phố Đông dẫn tới tòa nhà văn phòng công ty và Quán Bar Vũ Trường.", linksText = "Nối với: Công viên, Công ty, Bar Vũ Trường" },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.CompanyOffice, shortName = "Công ty", isFantasia = false, normPos = new Vector2(0.31f, 0.88f), desc = "Văn phòng làm việc nơi nhận lương.", linksText = "Nối với: Phố Đông" },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.NightclubInterior, shortName = "Bar Vũ Trường", isFantasia = false, normPos = new Vector2(0.44f, 0.72f), desc = "Quán Bar Vũ Trường rực rỡ ánh đèn neon với Bartender Luna, DJ Kai và sàn nhảy disco.", linksText = "Nối với: Phố Đông" },

        // === THẾ GIỚI FANTASIA (17 maps, right side x: 0.54 .. 0.94) ===
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaReserveVault, shortName = "✦ Kho NPC", isFantasia = true, normPos = new Vector2(0.84f, 0.08f), desc = "Điện Lưu Trữ 88×88: chỉ đến bằng Trụ dịch chuyển — 4 khu đá cẩm thạch rộng và hành lang lớn để cất & xem nhân vật chưa dùng.", linksText = "Chỉ đến bằng: Trụ dịch chuyển (TP)" },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaChina, shortName = "Trung Nguyên", isFantasia = true, normPos = new Vector2(0.84f, 0.94f), desc = "Trung Nguyên Cổ Đại 80×80 với Hoàng cung mái vàng, cổng Paifang đỏ vàng, cây ngân hạnh và hoa mẫu đơn.", linksText = "Nối với: Bãi Biển Thiên Đường (rìa đông)" },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaBeach, shortName = "Bãi Biển", isFantasia = true, normPos = new Vector2(0.64f, 0.94f), desc = "Bãi biển thiên đường 76×76 ngập nắng vàng, nước biển ngọc lam, cầu tàu gỗ, ô dù và biệt thự biển.", linksText = "Nối với: Thành phố Băng Giá (đông bắc), Trung Nguyên Cổ Đại (rìa đông)" },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaIceCity, shortName = "TP Băng Giá", isFantasia = true, normPos = new Vector2(0.54f, 0.80f), desc = "Thành phố băng đá cẩm thạch 72×72 với cung điện băng, đài phun nước đóng băng và khu phố tuyết.", linksText = "Nối với: Rừng Băng Giá (rìa đông), Bãi Biển Thiên Đường (đông bắc)" },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaIceForest, shortName = "Rừng Băng Giá", isFantasia = true, normPos = new Vector2(0.54f, 0.48f), desc = "Rừng tuyết trắng 76×76 với cây cỏ băng trắng, cầu gỗ phủ tuyết và tinh thể băng.", linksText = "Nối với: Rừng khởi đầu (rìa tây), Thành phố Băng Giá" },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaHouse, shortName = "Nhà gỗ", isFantasia = true, normPos = new Vector2(0.56f, 0.72f), desc = "Ngôi nhà gỗ khởi đầu ấm áp ở khu rừng Fantasia.", linksText = "Nối với: Rừng khởi đầu" },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaForest, shortName = "Rừng khởi đầu", isFantasia = true, normPos = new Vector2(0.64f, 0.52f), desc = "Trung tâm Fantasia: làng cổ Việt Nam, cánh đồng lúa nước, bãi sói và trại Goblin.", linksText = "Nối với: Đường phố, Nhà gỗ, Kinh thành, Hang Elf, Quỷ Giới, Xứ Anh Đào, Lãnh địa Xương" },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaSkeletonRealm, shortName = "Lãnh địa Xương", isFantasia = true, normPos = new Vector2(0.55f, 0.30f), desc = "Nghĩa địa khổng lồ 88×88 ở tây bắc trại Goblin, nơi Vua Xương trấn giữ.", linksText = "Nối với: Rừng khởi đầu (tây bắc trại Goblin)" },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaDemonRealm, shortName = "Quỷ Giới", isFantasia = true, normPos = new Vector2(0.63f, 0.14f), desc = "Vùng đất dung nham 64×64 của Nữ Chúa Quỷ Giới và cư dân quỷ tộc.", linksText = "Nối với: Rừng khởi đầu (góc bắc) • Cần Allow Contents" },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaCave, shortName = "Hang Làng Elf", isFantasia = true, normPos = new Vector2(0.75f, 0.24f), desc = "Thành phố ngầm phát quang dành riêng cho tộc Elf dưới lòng đất.", linksText = "Nối với: Rừng khởi đầu (phía bắc) • Cần Allow Contents" },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaJapan, shortName = "Xứ Anh Đào", isFantasia = true, normPos = new Vector2(0.84f, 0.42f), desc = "Thung lũng Nhật Bản rực sắc hoa anh đào, hồ cá koi và đền tháp 3 tầng.", linksText = "Nối với: Rừng khởi đầu, Đền Thờ Miko, Làng Ninja" },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaMikoShrine, shortName = "Đền Miko", isFantasia = true, normPos = new Vector2(0.92f, 0.20f), desc = "Ngôi đền thần đạo yên tĩnh dưới tán anh đào do Hộ Vệ Đền Miko trấn giữ.", linksText = "Nối với: Xứ Anh Đào (góc tây bắc)" },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaNinjaVillage, shortName = "Làng Ninja", isFantasia = true, normPos = new Vector2(0.92f, 0.56f), desc = "Mật Ẩn Thôn 84×84 với lâu đài Kage, bãi tập và 35 cư dân shinobi.", linksText = "Nối với: Xứ Anh Đào (đông bắc) • Cần Allow Contents" },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaCity, shortName = "Kinh thành", isFantasia = true, normPos = new Vector2(0.76f, 0.72f), desc = "Thành phố lớn cuối cánh đồng lúa nước, có đội trưởng lính gác luyện tập.", linksText = "Nối với: Rừng khởi đầu, Lâu đài, Đấu trường" },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaCastle, shortName = "Lâu đài", isFantasia = true, normPos = new Vector2(0.70f, 0.90f), desc = "Đại sảnh hoàng gia tráng lệ bên trong Kinh thành Fantasia.", linksText = "Nối với: Kinh thành" },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaArena, shortName = "Đấu trường", isFantasia = true, normPos = new Vector2(0.84f, 0.80f), desc = "Đấu trường Hoàng gia do Rebecca điều hành cùng Darkness và các đấu sĩ.", linksText = "Nối với: Kinh thành (tây bắc), Sa Mạc Hoàng Kim (đông nam)" },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaDesert, shortName = "Sa Mạc", isFantasia = true, normPos = new Vector2(0.93f, 0.88f), desc = "Sa Mạc Hoàng Kim 84×84 với Đại Kim Tự Tháp, Ốc đảo ngọc bích, lều du mục và cột Obelisk vàng.", linksText = "Nối với: Đấu trường Hoàng gia (tây bắc)" },
    };

    private static readonly AtlasEdge[] WorldEdges =
    {
        // Real world links
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.Rooftop, b = ZoneTransitionManager25D.ActiveZone.Hallway },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.Hallway, b = ZoneTransitionManager25D.ActiveZone.MainHouse },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.Hallway, b = ZoneTransitionManager25D.ActiveZone.Street },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.Street, b = ZoneTransitionManager25D.ActiveZone.Neighborhood },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.Street, b = ZoneTransitionManager25D.ActiveZone.BikeShopInterior },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.Neighborhood, b = ZoneTransitionManager25D.ActiveZone.GroceryStore },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.Neighborhood, b = ZoneTransitionManager25D.ActiveZone.GoldShop },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.Street, b = ZoneTransitionManager25D.ActiveZone.GymStreet },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.GymStreet, b = ZoneTransitionManager25D.ActiveZone.GymInterior },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.GymStreet, b = ZoneTransitionManager25D.ActiveZone.HospitalInterior },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.GymStreet, b = ZoneTransitionManager25D.ActiveZone.Park },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.Park, b = ZoneTransitionManager25D.ActiveZone.EastStreet },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.EastStreet, b = ZoneTransitionManager25D.ActiveZone.CompanyOffice },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.EastStreet, b = ZoneTransitionManager25D.ActiveZone.NightclubInterior },

        // Cross-world portal
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.Street, b = ZoneTransitionManager25D.ActiveZone.FantasiaForest, isPortal = true },

        // Fantasia links
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaForest, b = ZoneTransitionManager25D.ActiveZone.FantasiaHouse },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaForest, b = ZoneTransitionManager25D.ActiveZone.FantasiaCity },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaCity, b = ZoneTransitionManager25D.ActiveZone.FantasiaCastle },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaCity, b = ZoneTransitionManager25D.ActiveZone.FantasiaArena },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaArena, b = ZoneTransitionManager25D.ActiveZone.FantasiaDesert, isPortal = true },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaForest, b = ZoneTransitionManager25D.ActiveZone.FantasiaSkeletonRealm, isPortal = true },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaForest, b = ZoneTransitionManager25D.ActiveZone.FantasiaIceForest, isPortal = true },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaIceForest, b = ZoneTransitionManager25D.ActiveZone.FantasiaIceCity, isPortal = true },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaIceCity, b = ZoneTransitionManager25D.ActiveZone.FantasiaBeach, isPortal = true },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaBeach, b = ZoneTransitionManager25D.ActiveZone.FantasiaChina, isPortal = true },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaForest, b = ZoneTransitionManager25D.ActiveZone.FantasiaDemonRealm, isPortal = true },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaForest, b = ZoneTransitionManager25D.ActiveZone.FantasiaCave, isPortal = true },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaForest, b = ZoneTransitionManager25D.ActiveZone.FantasiaJapan, isPortal = true },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaJapan, b = ZoneTransitionManager25D.ActiveZone.FantasiaMikoShrine, isPortal = true },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaJapan, b = ZoneTransitionManager25D.ActiveZone.FantasiaNinjaVillage, isPortal = true },
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureOnLoad()
    {
        if (Instance != null) return;
        GameObject sys = GameObject.Find("GameSystemRoot");
        if (sys != null)
        {
            if (sys.GetComponent<GameMiniMap25D>() == null)
                sys.AddComponent<GameMiniMap25D>();
            return;
        }
        GameObject go = new GameObject("GameMiniMap25D");
        DontDestroyOnLoad(go);
        go.AddComponent<GameMiniMap25D>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        ResolveRefs();
        BuildTextures();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
            IsMapOpen = false;
        }
        ReleaseExternalLock();
        DestroyTex(_zoneTex);
        DestroyTex(_panelBg);
        DestroyTex(_mapBg);
        DestroyTex(_borderCol);
        DestroyTex(_goldCol);
        DestroyTex(_btnBg);
        DestroyTex(_btnActiveBg);
        DestroyTex(_whiteTex);
        DestroyTex(_circleTex);
        DestroyTex(_diamondTex);
        DestroyTex(_lockedBg);
    }

    private void ResolveRefs()
    {
        if (zoneManager == null) zoneManager = FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        if (playerMover == null) playerMover = FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        if (playerAnimator == null && playerMover != null) playerAnimator = playerMover.GetComponent<PlayerSpriteAnimator25D>();
        if (hud == null) hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
    }

    public void ToggleExpanded(MapTab? preferredTab = null)
    {
        if (GameTitleMenu25D.IsOverlayOpen || (hud != null && hud.IsHiddenForTitle)) return;

        if (!_expanded)
        {
            if (hud != null && hud.IsAnyPanelOpen) return;
            _expanded = true;
            IsMapOpen = true;
            if (preferredTab.HasValue) _activeTab = preferredTab.Value;
            if (zoneManager != null) _selectedAtlasZone = zoneManager.CurrentZone;
            if (hud != null)
            {
                hud.SetExternalPanelOpen(true);
                _tookExternalLock = true;
            }
        }
        else
        {
            CloseMap();
        }
    }

    public void CloseMap()
    {
        _expanded = false;
        IsMapOpen = false;
        ReleaseExternalLock();
    }

    private void ReleaseExternalLock()
    {
        if (_tookExternalLock && hud != null)
        {
            hud.SetExternalPanelOpen(false);
        }
        _tookExternalLock = false;
    }

    private void Update()
    {
        if (zoneManager == null || playerMover == null) ResolveRefs();
        if (zoneManager == null || playerMover == null) return;

        Keyboard kb = Keyboard.current;
        if (kb != null && !GameTitleMenu25D.IsOverlayOpen && (hud == null || !hud.IsHiddenForTitle))
        {
            if (kb.mKey.wasPressedThisFrame)
            {
                ToggleExpanded();
            }
            else if (kb.escapeKey.wasPressedThisFrame && _expanded)
            {
                CloseMap();
            }
        }

        if (_expanded && GameTitleMenu25D.IsOverlayOpen)
        {
            CloseMap();
        }

        Transform activeRoot = playerMover.transform.parent;
        if (activeRoot != null && (zoneManager.CurrentZone != _bakedZone || activeRoot != _bakedRoot))
        {
            BakeZoneMap(zoneManager.CurrentZone, activeRoot);
            ScanZoneEntities(activeRoot);
            _selectedAtlasZone = zoneManager.CurrentZone;
        }
        else if (activeRoot != null && Time.unscaledTime >= _nextScanTime)
        {
            ScanZoneEntities(activeRoot);
        }

        if (Time.unscaledTime >= _nextDotRefreshTime)
        {
            _nextDotRefreshTime = Time.unscaledTime + 0.12f;
            RefreshEntityDots(activeRoot);
        }
    }

    private void ScanZoneEntities(Transform root)
    {
        _nextScanTime = Time.unscaledTime + 2.5f;
        if (root == null) return;
        _cachedCompanions = root.GetComponentsInChildren<CompanionNPC25D>(false);
        _cachedEnemies = root.GetComponentsInChildren<WolfEnemy25D>(false);

        List<MonoBehaviour> npcList = new List<MonoBehaviour>(64);
        MonoBehaviour[] all = root.GetComponentsInChildren<MonoBehaviour>(false);
        for (int i = 0; i < all.Length; i++)
        {
            MonoBehaviour mb = all[i];
            if (mb == null) continue;
            string tn = mb.GetType().Name;
            if (tn == "NeighborNPC25D" || tn == "GymPatrolNPC25D" || tn == "ShopNPC25D" ||
                tn == "BlacksmithNPC25D" || tn == "FarmerNPC25D" || tn == "GoldShopNPC25D" ||
                tn == "CaveExpMerchantNPC25D" || tn == "ArenaLeaderRebeccaNPC25D" ||
                tn == "CityGuardCaptainNPC25D" || tn == "FollowNPC25D")
            {
                npcList.Add(mb);
            }
        }
        _cachedNpcs = npcList.ToArray();
    }

    private void RefreshEntityDots(Transform activeRoot)
    {
        _dynamicDots.Clear();
        if (activeRoot == null) return;

        // Gates / Portals / Doors
        for (int i = 0; i < _gateLocalPositions.Count; i++)
        {
            _dynamicDots.Add(new EntityDot
            {
                localPos = _gateLocalPositions[i],
                color = new Color(0.98f, 0.78f, 0.28f, 1f),
                radius = 5.5f,
                isDiamond = true
            });
        }

        // Friendly NPCs
        for (int i = 0; i < _cachedNpcs.Length; i++)
        {
            MonoBehaviour mb = _cachedNpcs[i];
            if (mb == null || !mb.gameObject.activeInHierarchy || mb.transform.parent != activeRoot) continue;
            _dynamicDots.Add(new EntityDot
            {
                localPos = mb.transform.localPosition,
                color = new Color(0.32f, 0.88f, 0.56f, 0.95f),
                radius = 3.2f
            });
        }

        // Companions
        for (int i = 0; i < _cachedCompanions.Length; i++)
        {
            CompanionNPC25D comp = _cachedCompanions[i];
            if (comp == null || !comp.gameObject.activeInHierarchy || comp.transform.parent != activeRoot) continue;
            _dynamicDots.Add(new EntityDot
            {
                localPos = comp.transform.localPosition,
                color = new Color(0.30f, 0.92f, 0.98f, 1f),
                radius = comp.IsActivelyFollowing ? 4.4f : 3.8f
            });
        }

        // Enemies / Bosses
        for (int i = 0; i < _cachedEnemies.Length; i++)
        {
            WolfEnemy25D en = _cachedEnemies[i];
            if (en == null || !en.IsAlive) continue;
            bool boss = en.EnemyName.Contains("Vua") || en.gameObject.name.Contains("Boss");
            _dynamicDots.Add(new EntityDot
            {
                localPos = en.transform.localPosition,
                color = boss ? new Color(1.0f, 0.26f, 0.34f, 1f) : new Color(0.95f, 0.30f, 0.24f, 0.95f),
                radius = boss ? 5.6f : 3.2f,
                isBoss = boss
            });
        }
    }

    private void BakeZoneMap(ZoneTransitionManager25D.ActiveZone zone, Transform root)
    {
        _bakedZone = zone;
        _bakedRoot = root;
        _gateLocalPositions.Clear();

        const int res = 192;
        if (_zoneTex == null)
        {
            _zoneTex = new Texture2D(res, res, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
        }

        Color bgCol = GetBiomeBaseBg(zone);
        Color[] pixels = new Color[res * res];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = bgCol;

        SpriteRenderer[] srs = root.GetComponentsInChildren<SpriteRenderer>(false);
        float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
        bool hasAny = false;

        // First pass: collect bounds & gate markers (ignore Player/NPCs/Enemies)
        int limit = Mathf.Min(srs.Length, 18000);
        for (int i = 0; i < limit; i++)
        {
            SpriteRenderer sr = srs[i];
            if (sr == null || sr.sprite == null) continue;
            Transform t = sr.transform;
            if (IsDynamicCharacter(t)) continue;

            Vector3 lp = GetLocalToRoot(t, root);
            if (lp.x < minX) minX = lp.x;
            if (lp.x > maxX) maxX = lp.x;
            if (lp.y < minY) minY = lp.y;
            if (lp.y > maxY) maxY = lp.y;
            hasAny = true;

            string gn = t.name;
            if (gn.Contains("Gate") || gn.Contains("Torii") || gn.Contains("Portal") || gn.Contains("CaveEntrance") || gn.Contains("Door"))
            {
                if (!gn.Contains("Lantern") && !gn.Contains("Brazier"))
                    _gateLocalPositions.Add(new Vector2(lp.x, lp.y));
            }
        }

        if (!hasAny || maxX - minX < 1f || maxY - minY < 1f)
        {
            _zoneLocalBounds = new Rect(-8f, -5f, 16f, 10f);
            _zoneTex.SetPixels(pixels);
            _zoneTex.Apply();
            return;
        }

        // Pad bounds cleanly for breathing room
        float padX = Mathf.Max(1.2f, (maxX - minX) * 0.06f);
        float padY = Mathf.Max(1.2f, (maxY - minY) * 0.06f);
        _zoneLocalBounds = new Rect(minX - padX, minY - padY, (maxX - minX) + padX * 2f, (maxY - minY) + padY * 2f);

        // Second pass: paint terrain first (low sortingOrder), then structures/trees on top
        Color defaultGround = GetBiomeGroundColor(zone);
        Color defaultPath = GetBiomePathColor(zone);
        Color defaultWater = GetBiomeWaterColor(zone);
        Color defaultTree = GetBiomeTreeColor(zone);
        Color defaultStruct = GetBiomeStructureColor(zone);

        for (int pass = 0; pass < 2; pass++)
        {
            for (int i = 0; i < limit; i++)
            {
                SpriteRenderer sr = srs[i];
                if (sr == null || sr.sprite == null) continue;
                Transform t = sr.transform;
                if (IsDynamicCharacter(t)) continue;

                string sn = sr.sprite.name.ToLowerInvariant();
                string gn = t.name.ToLowerInvariant();
                bool isTerrain = sr.sortingOrder < -5000 || sn.Contains("ground") || sn.Contains("grass") ||
                                 sn.Contains("floor") || sn.Contains("water") || sn.Contains("lava") ||
                                 sn.Contains("path") || sn.Contains("road") || sn.Contains("tile") ||
                                 gn.StartsWith("st_") || gn.StartsWith("nt_") || gn.StartsWith("jt_") || gn.StartsWith("mt_");

                if ((pass == 0 && !isTerrain) || (pass == 1 && isTerrain)) continue;

                Vector3 lp = GetLocalToRoot(t, root);
                int px = Mathf.Clamp(Mathf.RoundToInt((lp.x - _zoneLocalBounds.x) / _zoneLocalBounds.width * (res - 1)), 0, res - 1);
                int py = Mathf.Clamp(Mathf.RoundToInt((lp.y - _zoneLocalBounds.y) / _zoneLocalBounds.height * (res - 1)), 0, res - 1);

                Color c;
                int stamp = 1;
                if (pass == 0)
                {
                    if (sn.Contains("lava") || sn.Contains("magma")) c = new Color(0.92f, 0.34f, 0.14f, 1f);
                    else if (sn.Contains("water") || sn.Contains("pond") || sn.Contains("river") || sn.Contains("pool")) c = defaultWater;
                    else if (sn.Contains("path") || sn.Contains("road") || sn.Contains("bridge") || sn.Contains("stone") || sn.Contains("plaza") || sn.Contains("cobble")) c = defaultPath;
                    else c = defaultGround;
                    stamp = 2;
                }
                else
                {
                    if (sn.Contains("citadel") || sn.Contains("dojo") || sn.Contains("castle") || sn.Contains("shrine") ||
                        sn.Contains("hall") || sn.Contains("house") || sn.Contains("tomb") || sn.Contains("inn") ||
                        sn.Contains("tower") || sn.Contains("arena") || sn.Contains("gate") || sn.Contains("torii"))
                    {
                        c = defaultStruct;
                        stamp = 3;
                    }
                    else if (sn.Contains("bridge"))
                    {
                        c = new Color(0.76f, 0.44f, 0.30f, 1f);
                        stamp = 2;
                    }
                    else if (sn.Contains("tree") || sn.Contains("bamboo") || sn.Contains("sakura") || sn.Contains("bush") || sn.Contains("decor"))
                    {
                        c = defaultTree;
                        stamp = 1;
                    }
                    else if (sn.Contains("stall") || sn.Contains("well") || sn.Contains("basin") || sn.Contains("fountain") || sn.Contains("grave"))
                    {
                        c = Color.Lerp(defaultPath, defaultStruct, 0.55f);
                        stamp = 1;
                    }
                    else
                    {
                        continue;
                    }
                }

                for (int dy = -stamp; dy <= stamp; dy++)
                {
                    int yy = py + dy;
                    if (yy < 0 || yy >= res) continue;
                    for (int dx = -stamp; dx <= stamp; dx++)
                    {
                        int xx = px + dx;
                        if (xx < 0 || xx >= res) continue;
                        pixels[yy * res + xx] = c;
                    }
                }
            }
        }

        _zoneTex.SetPixels(pixels);
        _zoneTex.Apply();
    }

    private static bool IsDynamicCharacter(Transform t)
    {
        if (t.GetComponent<PlayerMover25D>() != null ||
            t.GetComponent<CompanionNPC25D>() != null ||
            t.GetComponent<WolfEnemy25D>() != null ||
            t.GetComponent<NeighborNPC25D>() != null ||
            t.GetComponent<GymPatrolNPC25D>() != null ||
            t.GetComponent<ShopNPC25D>() != null ||
            t.GetComponent<BlacksmithNPC25D>() != null ||
            t.GetComponent<FarmerNPC25D>() != null ||
            t.GetComponent<GoldShopNPC25D>() != null ||
            t.GetComponent<CaveExpMerchantNPC25D>() != null ||
            t.GetComponent<ArenaLeaderRebeccaNPC25D>() != null ||
            t.GetComponent<CityGuardCaptainNPC25D>() != null ||
            t.GetComponent<FollowNPC25D>() != null)
            return true;
        return t.parent != null && t.parent.GetComponent<PlayerMover25D>() != null;
    }

    private static Vector3 GetLocalToRoot(Transform t, Transform root)
    {
        if (t.parent == root) return t.localPosition;
        Vector3 pos = t.localPosition;
        Transform cur = t.parent;
        while (cur != null && cur != root)
        {
            pos = Vector3.Scale(pos, cur.localScale) + cur.localPosition;
            cur = cur.parent;
        }
        return pos;
    }

    private static Color GetBiomeBaseBg(ZoneTransitionManager25D.ActiveZone z)
    {
        switch (z)
        {
            case ZoneTransitionManager25D.ActiveZone.FantasiaDemonRealm: return new Color(0.14f, 0.08f, 0.10f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaSkeletonRealm: return new Color(0.10f, 0.14f, 0.16f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaIceForest:
            case ZoneTransitionManager25D.ActiveZone.FantasiaIceCity: return new Color(0.14f, 0.20f, 0.28f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaBeach: return new Color(0.10f, 0.36f, 0.58f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaChina: return new Color(0.18f, 0.14f, 0.10f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaDesert: return new Color(0.28f, 0.20f, 0.10f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaReserveVault: return new Color(0.10f, 0.12f, 0.22f, 1f);
            case ZoneTransitionManager25D.ActiveZone.NightclubInterior: return new Color(0.10f, 0.06f, 0.18f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaCave: return new Color(0.08f, 0.12f, 0.19f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaJapan:
            case ZoneTransitionManager25D.ActiveZone.FantasiaMikoShrine: return new Color(0.24f, 0.18f, 0.22f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaNinjaVillage: return new Color(0.10f, 0.16f, 0.14f, 1f);
            default: return new Color(0.10f, 0.13f, 0.17f, 1f);
        }
    }

    private static Color GetBiomeGroundColor(ZoneTransitionManager25D.ActiveZone z)
    {
        switch (z)
        {
            case ZoneTransitionManager25D.ActiveZone.FantasiaJapan:
            case ZoneTransitionManager25D.ActiveZone.FantasiaMikoShrine: return new Color(0.84f, 0.66f, 0.74f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaDemonRealm: return new Color(0.30f, 0.19f, 0.22f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaSkeletonRealm: return new Color(0.28f, 0.34f, 0.35f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaIceForest:
            case ZoneTransitionManager25D.ActiveZone.FantasiaIceCity: return new Color(0.84f, 0.91f, 0.96f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaBeach: return new Color(0.92f, 0.84f, 0.56f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaDesert: return new Color(0.92f, 0.76f, 0.42f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaChina: return new Color(0.32f, 0.54f, 0.30f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaReserveVault: return new Color(0.76f, 0.80f, 0.88f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaNinjaVillage: return new Color(0.22f, 0.36f, 0.29f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaCave: return new Color(0.19f, 0.28f, 0.38f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaCity:
            case ZoneTransitionManager25D.ActiveZone.FantasiaArena: return new Color(0.54f, 0.56f, 0.54f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaCastle:
            case ZoneTransitionManager25D.ActiveZone.FantasiaHouse: return new Color(0.46f, 0.39f, 0.34f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaForest: return new Color(0.30f, 0.54f, 0.30f, 1f);
            case ZoneTransitionManager25D.ActiveZone.NightclubInterior: return new Color(0.24f, 0.14f, 0.36f, 1f);
            default: return new Color(0.32f, 0.35f, 0.40f, 1f);
        }
    }

    private static Color GetBiomePathColor(ZoneTransitionManager25D.ActiveZone z)
    {
        switch (z)
        {
            case ZoneTransitionManager25D.ActiveZone.FantasiaDemonRealm: return new Color(0.46f, 0.34f, 0.38f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaSkeletonRealm: return new Color(0.48f, 0.52f, 0.54f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaIceForest:
            case ZoneTransitionManager25D.ActiveZone.FantasiaIceCity: return new Color(0.68f, 0.78f, 0.88f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaBeach: return new Color(0.76f, 0.62f, 0.42f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaChina: return new Color(0.84f, 0.78f, 0.62f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaDesert: return new Color(0.82f, 0.68f, 0.44f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaJapan:
            case ZoneTransitionManager25D.ActiveZone.FantasiaMikoShrine: return new Color(0.76f, 0.72f, 0.70f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaNinjaVillage: return new Color(0.46f, 0.48f, 0.52f, 1f);
            default: return new Color(0.68f, 0.63f, 0.52f, 1f);
        }
    }

    private static Color GetBiomeWaterColor(ZoneTransitionManager25D.ActiveZone z)
    {
        switch (z)
        {
            case ZoneTransitionManager25D.ActiveZone.FantasiaDemonRealm: return new Color(0.92f, 0.34f, 0.14f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaSkeletonRealm: return new Color(0.24f, 0.62f, 0.72f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaIceForest:
            case ZoneTransitionManager25D.ActiveZone.FantasiaIceCity: return new Color(0.42f, 0.78f, 0.92f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaBeach: return new Color(0.18f, 0.76f, 0.86f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaChina: return new Color(0.20f, 0.62f, 0.54f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaDesert: return new Color(0.16f, 0.72f, 0.68f, 1f);
            default: return new Color(0.24f, 0.56f, 0.80f, 1f);
        }
    }

    private static Color GetBiomeTreeColor(ZoneTransitionManager25D.ActiveZone z)
    {
        switch (z)
        {
            case ZoneTransitionManager25D.ActiveZone.FantasiaJapan:
            case ZoneTransitionManager25D.ActiveZone.FantasiaMikoShrine: return new Color(0.92f, 0.48f, 0.62f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaDemonRealm: return new Color(0.66f, 0.18f, 0.24f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaSkeletonRealm: return new Color(0.46f, 0.58f, 0.62f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaIceForest:
            case ZoneTransitionManager25D.ActiveZone.FantasiaIceCity: return new Color(0.95f, 0.98f, 1.0f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaBeach: return new Color(0.24f, 0.72f, 0.30f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaChina: return new Color(0.92f, 0.72f, 0.18f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaDesert: return new Color(0.24f, 0.64f, 0.28f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaNinjaVillage: return new Color(0.14f, 0.26f, 0.20f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaCave: return new Color(0.32f, 0.76f, 0.84f, 1f);
            default: return new Color(0.18f, 0.38f, 0.18f, 1f);
        }
    }

    private static Color GetBiomeStructureColor(ZoneTransitionManager25D.ActiveZone z)
    {
        switch (z)
        {
            case ZoneTransitionManager25D.ActiveZone.FantasiaJapan:
            case ZoneTransitionManager25D.ActiveZone.FantasiaMikoShrine: return new Color(0.84f, 0.26f, 0.22f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaDemonRealm: return new Color(0.22f, 0.14f, 0.20f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaSkeletonRealm: return new Color(0.80f, 0.82f, 0.78f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaIceForest:
            case ZoneTransitionManager25D.ActiveZone.FantasiaIceCity: return new Color(0.44f, 0.68f, 0.88f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaBeach: return new Color(0.28f, 0.78f, 0.88f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaChina: return new Color(0.84f, 0.24f, 0.18f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaDesert: return new Color(0.90f, 0.72f, 0.28f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaNinjaVillage: return new Color(0.30f, 0.32f, 0.38f, 1f);
            default: return new Color(0.86f, 0.68f, 0.42f, 1f);
        }
    }

    private void OnGUI()
    {
        if (zoneManager == null || playerMover == null || GameTitleMenu25D.IsOverlayOpen) return;
        if (hud != null && hud.IsHiddenForTitle) return;

        InitStyles();
        Matrix4x4 prevMatrix = ResponsiveGUI25D.Begin(out float vw, out float vh);

        if (!_expanded)
        {
            if (hud == null || !hud.IsAnyPanelOpen)
                DrawCornerMiniMap(vw);
        }
        else
        {
            DrawExpandedMapOverlay(vw, vh);
        }

        ResponsiveGUI25D.End(prevMatrix);
    }

    private void DrawCornerMiniMap(float vw)
    {
        const float w = 166f;
        const float h = 190f;
        Rect card = new Rect(vw - w - 14f, 56f, w, h);

        DrawBordered(card, _panelBg, _goldCol, 1.5f);

        // Header zone name
        Rect hdr = new Rect(card.x + 4f, card.y + 3f, card.width - 8f, 20f);
        GUI.Label(hdr, ShortZoneLabel(zoneManager.CurrentZone), _hdrStyle);

        // Map viewport
        Rect mapRect = new Rect(card.x + 6f, card.y + 24f, card.width - 12f, 140f);
        DrawMapViewport(mapRect, showLegendDots: true);

        // Footer button / tap target
        Rect foot = new Rect(card.x + 6f, mapRect.yMax + 3f, card.width - 12f, 19f);
        GUI.Label(foot, "[M] Bản đồ thế giới", _tinyStyle);

        if (GUI.Button(card, GUIContent.none, GUIStyle.none))
        {
            ToggleExpanded(MapTab.CurrentZone);
        }
    }

    private void DrawExpandedMapOverlay(float vw, float vh)
    {
        // Dim scrim
        GUI.color = new Color(0f, 0f, 0f, 0.72f);
        GUI.DrawTexture(new Rect(0f, 0f, vw, vh), _whiteTex);
        GUI.color = Color.white;

        float pw = Mathf.Min(960f, vw - 28f);
        float ph = Mathf.Min(600f, vh - 28f);
        Rect panel = new Rect((vw - pw) * 0.5f, (vh - ph) * 0.5f, pw, ph);
        DrawBordered(panel, _panelBg, _goldCol, 2.2f);

        // Title bar & tabs
        GUI.Label(new Rect(panel.x + 16f, panel.y + 10f, 260f, 30f), "BẢN ĐỒ THẾ GIỚI", _titleStyle);

        Rect tab1 = new Rect(panel.x + 250f, panel.y + 10f, 168f, 30f);
        Rect tab2 = new Rect(tab1.xMax + 8f, panel.y + 10f, 168f, 30f);
        if (GUI.Button(tab1, "Khu vực hiện tại", _activeTab == MapTab.CurrentZone ? _btnActiveStyle : _btnStyle))
            _activeTab = MapTab.CurrentZone;
        if (GUI.Button(tab2, "Toàn thế giới (28)", _activeTab == MapTab.WorldAtlas ? _btnActiveStyle : _btnStyle))
            _activeTab = MapTab.WorldAtlas;

        if (GUI.Button(new Rect(panel.xMax - 88f, panel.y + 10f, 74f, 30f), "Đóng [M]", _btnStyle))
        {
            CloseMap();
            return;
        }

        Rect body = new Rect(panel.x + 14f, panel.y + 50f, panel.width - 28f, panel.height - 64f);
        if (_activeTab == MapTab.CurrentZone)
            DrawCurrentZoneTab(body);
        else
            DrawWorldAtlasTab(body);
    }

    private void DrawCurrentZoneTab(Rect body)
    {
        float sideW = Mathf.Clamp(body.width * 0.28f, 195f, 240f);
        Rect mapRect = new Rect(body.x, body.y, body.width - sideW - 12f, body.height);
        DrawMapViewport(mapRect, showLegendDots: true);

        Rect side = new Rect(mapRect.xMax + 12f, body.y, sideW, body.height);
        DrawBordered(side, _mapBg, _borderCol, 1.5f);

        float x = side.x + 12f;
        float w = side.width - 24f;
        float y = side.y + 12f;

        GUI.Label(new Rect(x, y, w, 24f), zoneManager.CurrentZoneLabel, _titleStyle);
        y += 28f;
        string worldTxt = zoneManager.IsInFantasia ? "Thế giới: Fantasia" : "Thế giới: Thực";
        GUI.Label(new Rect(x, y, w, 20f), worldTxt, _smallStyle);
        y += 22f;
        Vector2 lp = playerMover.transform.localPosition;
        GUI.Label(new Rect(x, y, w, 20f), $"Tọa độ: ({lp.x:F1}, {lp.y:F1})", _smallStyle);
        y += 28f;

        int nNpc = 0, nComp = 0, nEnemy = 0;
        for (int i = 0; i < _dynamicDots.Count; i++)
        {
            EntityDot d = _dynamicDots[i];
            if (d.isDiamond) continue;
            if (d.color.r > 0.85f && d.color.g < 0.4f) nEnemy++;
            else if (d.color.b > 0.9f) nComp++;
            else nNpc++;
        }

        GUI.Label(new Rect(x, y, w, 20f), $"• Cổng / Lối ra: {_gateLocalPositions.Count}", _smallStyle); y += 20f;
        GUI.Label(new Rect(x, y, w, 20f), $"• NPC / Thương nhân: {nNpc}", _smallStyle); y += 20f;
        GUI.Label(new Rect(x, y, w, 20f), $"• Đồng hành: {nComp}", _smallStyle); y += 20f;
        GUI.Label(new Rect(x, y, w, 20f), $"• Quái vật / Boss: {nEnemy}", _smallStyle); y += 30f;

        GUI.Label(new Rect(x, y, w, 20f), "CHÚ GIẢI", _hdrStyle); y += 24f;
        DrawLegendRow(x, y, w, new Color(1f, 0.88f, 0.25f, 1f), "Nhân vật chính (bạn)", false); y += 21f;
        DrawLegendRow(x, y, w, new Color(0.30f, 0.92f, 0.98f, 1f), "Đồng hành chiến đấu", false); y += 21f;
        DrawLegendRow(x, y, w, new Color(0.32f, 0.88f, 0.56f, 1f), "NPC / Cư dân / Shop", false); y += 21f;
        DrawLegendRow(x, y, w, new Color(0.95f, 0.30f, 0.24f, 1f), "Quái vật / Boss", false); y += 21f;
        DrawLegendRow(x, y, w, new Color(0.98f, 0.78f, 0.28f, 1f), "Cổng / Cửa chuyển map", true);

        Rect atlasBtn = new Rect(x, side.yMax - 44f, w, 32f);
        if (GUI.Button(atlasBtn, "Xem Toàn thế giới →", _btnActiveStyle))
            _activeTab = MapTab.WorldAtlas;
    }

    private void DrawLegendRow(float x, float y, float w, Color c, string text, bool diamond)
    {
        Color prev = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(new Rect(x, y + 4f, 11f, 11f), diamond ? _diamondTex : _circleTex);
        GUI.color = prev;
        GUI.Label(new Rect(x + 18f, y, w - 18f, 20f), text, _smallStyle);
    }

    private void DrawMapViewport(Rect mapRect, bool showLegendDots)
    {
        DrawBordered(mapRect, _mapBg, _borderCol, 1f);
        if (_zoneTex != null)
        {
            GUI.DrawTexture(mapRect, _zoneTex, ScaleMode.StretchToFill);
        }

        if (!showLegendDots) return;

        // Draw entity dots
        Color prev = GUI.color;
        float dotScale = mapRect.width > 300f ? 1.55f : 1.0f;
        for (int i = 0; i < _dynamicDots.Count; i++)
        {
            EntityDot d = _dynamicDots[i];
            Vector2 sp = LocalToRect(d.localPos, mapRect);
            float sz = d.radius * 2f * dotScale;
            GUI.color = d.color;
            GUI.DrawTexture(new Rect(sp.x - sz * 0.5f, sp.y - sz * 0.5f, sz, sz), d.isDiamond ? _diamondTex : _circleTex);
            if (d.isBoss)
            {
                float ring = sz + 4f * dotScale;
                GUI.color = new Color(1f, 0.90f, 0.35f, 0.85f);
                GUI.DrawTexture(new Rect(sp.x - ring * 0.5f, sp.y - ring * 0.5f, ring, ring), _diamondTex);
                GUI.color = d.color;
                GUI.DrawTexture(new Rect(sp.x - sz * 0.5f, sp.y - sz * 0.5f, sz, sz), _circleTex);
            }
        }

        // Pulsing player dot
        Vector2 pSp = LocalToRect(playerMover.transform.localPosition, mapRect);
        float pulse = 1f + 0.22f * Mathf.Sin(Time.unscaledTime * 5f);
        float pOuter = 11f * dotScale * pulse;
        float pInner = 6.5f * dotScale;
        GUI.color = new Color(1f, 0.88f, 0.22f, 0.38f);
        GUI.DrawTexture(new Rect(pSp.x - pOuter * 0.5f, pSp.y - pOuter * 0.5f, pOuter, pOuter), _circleTex);
        GUI.color = new Color(0.10f, 0.10f, 0.12f, 1f);
        GUI.DrawTexture(new Rect(pSp.x - (pInner + 2f) * 0.5f, pSp.y - (pInner + 2f) * 0.5f, pInner + 2f, pInner + 2f), _circleTex);
        GUI.color = new Color(1f, 0.92f, 0.30f, 1f);
        GUI.DrawTexture(new Rect(pSp.x - pInner * 0.5f, pSp.y - pInner * 0.5f, pInner, pInner), _circleTex);
        GUI.color = prev;
    }

    private Vector2 LocalToRect(Vector2 localPos, Rect r)
    {
        float u = Mathf.Clamp01((localPos.x - _zoneLocalBounds.x) / Mathf.Max(0.01f, _zoneLocalBounds.width));
        float v = Mathf.Clamp01((localPos.y - _zoneLocalBounds.y) / Mathf.Max(0.01f, _zoneLocalBounds.height));
        return new Vector2(r.x + u * r.width, r.yMax - v * r.height);
    }

    private void DrawWorldAtlasTab(Rect body)
    {
        // Filter strip
        Rect fAll = new Rect(body.x, body.y, 110f, 26f);
        Rect fReal = new Rect(fAll.xMax + 6f, body.y, 130f, 26f);
        Rect fFan = new Rect(fReal.xMax + 6f, body.y, 120f, 26f);
        if (GUI.Button(fAll, "Tất cả (28)", _atlasFilter == AtlasFilter.All ? _btnActiveStyle : _btnStyle)) _atlasFilter = AtlasFilter.All;
        if (GUI.Button(fReal, "Thế giới thực", _atlasFilter == AtlasFilter.RealWorld ? _btnActiveStyle : _btnStyle)) _atlasFilter = AtlasFilter.RealWorld;
        if (GUI.Button(fFan, "Fantasia", _atlasFilter == AtlasFilter.Fantasia ? _btnActiveStyle : _btnStyle)) _atlasFilter = AtlasFilter.Fantasia;

        float infoH = 82f;
        Rect canvas = new Rect(body.x, body.y + 34f, body.width, body.height - infoH - 42f);
        DrawBordered(canvas, _mapBg, _borderCol, 1.5f);

        // Two realm backdrops when viewing All
        if (_atlasFilter == AtlasFilter.All)
        {
            Rect leftBg = new Rect(canvas.x + 6f, canvas.y + 6f, canvas.width * 0.455f - 6f, canvas.height - 12f);
            Rect rightBg = new Rect(canvas.x + canvas.width * 0.475f, canvas.y + 6f, canvas.width * 0.525f - 6f, canvas.height - 12f);
            GUI.color = new Color(0.14f, 0.22f, 0.30f, 0.55f);
            GUI.DrawTexture(leftBg, _whiteTex);
            GUI.color = new Color(0.24f, 0.18f, 0.12f, 0.55f);
            GUI.DrawTexture(rightBg, _whiteTex);
            GUI.color = Color.white;
            GUI.Label(new Rect(leftBg.x + 10f, leftBg.y + 6f, 220f, 20f), "THẾ GIỚI THỰC (12 MAP)", _hdrStyle);
            GUI.Label(new Rect(rightBg.x + 10f, rightBg.y + 6f, 240f, 20f), "THẾ GIỚI FANTASIA (16 MAP)", _hdrStyle);
        }

        // Draw edges
        for (int i = 0; i < WorldEdges.Length; i++)
        {
            AtlasEdge e = WorldEdges[i];
            if (!TryGetNode(e.a, out AtlasNode na) || !TryGetNode(e.b, out AtlasNode nb)) continue;
            if (!NodeMatchesFilter(na) || !NodeMatchesFilter(nb)) continue;
            Vector2 pa = NodeScreenPos(na, canvas);
            Vector2 pb = NodeScreenPos(nb, canvas);
            Color lc = e.isPortal
                ? new Color(0.96f, 0.72f, 0.26f, 0.85f)
                : (na.isFantasia ? new Color(0.86f, 0.68f, 0.42f, 0.65f) : new Color(0.42f, 0.74f, 0.96f, 0.65f));
            DrawLine(pa, pb, e.isPortal ? 2.6f : 1.8f, lc);
        }

        // Draw clickable map nodes
        bool allowContents = GameSaveSystem25D.IsAllowContentsEnabled;
        ZoneTransitionManager25D.ActiveZone curZone = zoneManager.CurrentZone;
        float nw = _atlasFilter == AtlasFilter.All ? Mathf.Clamp(canvas.width * 0.108f, 82f, 108f) : 124f;
        float nh = _atlasFilter == AtlasFilter.All ? 28f : 34f;

        for (int i = 0; i < WorldNodes.Length; i++)
        {
            AtlasNode n = WorldNodes[i];
            if (!NodeMatchesFilter(n)) continue;
            Vector2 center = NodeScreenPos(n, canvas);
            Rect nr = new Rect(center.x - nw * 0.5f, center.y - nh * 0.5f, nw, nh);

            bool isCur = n.zone == curZone;
            bool isSel = n.zone == _selectedAtlasZone;
            bool isLocked = ZoneTransitionManager25D.IsContentGatedZone(n.zone) && !allowContents;

            Texture2D fill = isLocked ? _lockedBg : (isCur ? _btnActiveBg : _panelBg);
            Texture2D border = isCur ? _goldCol : (isSel ? _whiteTex : _borderCol);
            DrawBordered(nr, fill, border, isCur ? 2.5f : (isSel ? 2f : 1f));

            string lbl = isLocked ? $"🔒 {n.shortName}" : n.shortName;
            if (isCur) lbl = $"★ {lbl}";
            GUI.Label(nr, lbl, _nodeStyle);
            if (GUI.Button(nr, GUIContent.none, GUIStyle.none))
            {
                _selectedAtlasZone = n.zone;
            }
        }

        // Selected node info bar
        Rect info = new Rect(body.x, body.yMax - infoH, body.width, infoH);
        DrawBordered(info, _mapBg, _goldCol, 1.5f);
        if (TryGetNode(_selectedAtlasZone, out AtlasNode sel))
        {
            bool locked = ZoneTransitionManager25D.IsContentGatedZone(sel.zone) && !allowContents;
            string status = locked
                ? "  •  [🔒 Cần bật Allow Contents trong Cài đặt]"
                : (sel.zone == curZone ? "  •  [★ VỊ TRÍ HIỆN TẠI]" : "  •  [Mở sẵn]");
            GUI.Label(new Rect(info.x + 14f, info.y + 8f, info.width - 28f, 24f),
                $"{ZoneTransitionManager25D.GetZoneDisplayName(sel.zone)}{status}", _titleStyle);
            GUI.Label(new Rect(info.x + 14f, info.y + 34f, info.width - 28f, 20f), sel.desc, _smallStyle);
            GUI.Label(new Rect(info.x + 14f, info.y + 55f, info.width - 28f, 20f), sel.linksText, _tinyStyle);
        }
    }

    private bool NodeMatchesFilter(AtlasNode n)
    {
        if (_atlasFilter == AtlasFilter.RealWorld) return !n.isFantasia;
        if (_atlasFilter == AtlasFilter.Fantasia) return n.isFantasia;
        return true;
    }

    private Vector2 NodeScreenPos(AtlasNode n, Rect canvas)
    {
        float u = n.normPos.x;
        float v = n.normPos.y;
        if (_atlasFilter == AtlasFilter.RealWorld)
        {
            u = Mathf.InverseLerp(0.03f, 0.46f, u);
            u = Mathf.Lerp(0.08f, 0.92f, u);
        }
        else if (_atlasFilter == AtlasFilter.Fantasia)
        {
            u = Mathf.InverseLerp(0.51f, 0.96f, u);
            u = Mathf.Lerp(0.08f, 0.92f, u);
        }
        return new Vector2(canvas.x + 8f + u * (canvas.width - 16f), canvas.y + 28f + v * (canvas.height - 44f));
    }

    private static bool TryGetNode(ZoneTransitionManager25D.ActiveZone zone, out AtlasNode node)
    {
        for (int i = 0; i < WorldNodes.Length; i++)
        {
            if (WorldNodes[i].zone == zone)
            {
                node = WorldNodes[i];
                return true;
            }
        }
        node = default;
        return false;
    }

    private static string ShortZoneLabel(ZoneTransitionManager25D.ActiveZone z)
    {
        if (TryGetNode(z, out AtlasNode n)) return n.shortName;
        return ZoneTransitionManager25D.GetZoneDisplayName(z);
    }

    private void DrawLine(Vector2 a, Vector2 b, float thickness, Color color)
    {
        Matrix4x4 prevM = GUI.matrix;
        Color prevC = GUI.color;
        float angle = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
        float len = Vector2.Distance(a, b);
        GUI.color = color;
        GUIUtility.RotateAroundPivot(angle, a);
        GUI.DrawTexture(new Rect(a.x, a.y - thickness * 0.5f, len, thickness), _whiteTex);
        GUI.matrix = prevM;
        GUI.color = prevC;
    }

    private void DrawBordered(Rect r, Texture2D fill, Texture2D border, float b)
    {
        GUI.DrawTexture(r, border);
        GUI.DrawTexture(new Rect(r.x + b, r.y + b, r.width - b * 2f, r.height - b * 2f), fill);
    }

    private void BuildTextures()
    {
        _panelBg = MakeTex(new Color(0.09f, 0.11f, 0.16f, 0.94f));
        _mapBg = MakeTex(new Color(0.06f, 0.08f, 0.12f, 0.96f));
        _borderCol = MakeTex(new Color(0.32f, 0.37f, 0.46f, 1f));
        _goldCol = MakeTex(new Color(0.90f, 0.72f, 0.34f, 1f));
        _btnBg = MakeTex(new Color(0.18f, 0.22f, 0.30f, 1f));
        _btnActiveBg = MakeTex(new Color(0.36f, 0.30f, 0.16f, 1f));
        _lockedBg = MakeTex(new Color(0.28f, 0.14f, 0.16f, 1f));
        _whiteTex = MakeTex(Color.white);
        _circleTex = MakeShapeTex(24, diamond: false);
        _diamondTex = MakeShapeTex(24, diamond: true);
    }

    private void InitStyles()
    {
        if (_hdrStyle != null) return;
        _hdrStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 11,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(0.98f, 0.84f, 0.44f) }
        };
        _smallStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            normal = { textColor = new Color(0.92f, 0.94f, 0.97f) }
        };
        _tinyStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 10,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(0.72f, 0.78f, 0.86f) }
        };
        _titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 15,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(0.98f, 0.82f, 0.40f) }
        };
        _btnStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 12,
            fontStyle = FontStyle.Bold,
            normal = { textColor = Color.white, background = _btnBg },
            hover = { textColor = new Color(1f, 0.92f, 0.65f), background = _btnActiveBg }
        };
        _btnActiveStyle = new GUIStyle(_btnStyle)
        {
            normal = { textColor = new Color(1f, 0.90f, 0.56f), background = _btnActiveBg }
        };
        _nodeStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 10,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = false,
            padding = new RectOffset(2, 2, 0, 0),
            normal = { textColor = new Color(0.96f, 0.97f, 0.99f) }
        };
    }

    private static Texture2D MakeTex(Color c)
    {
        Texture2D t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        t.SetPixel(0, 0, c);
        t.Apply();
        return t;
    }

    private static Texture2D MakeShapeTex(int sz, bool diamond)
    {
        Texture2D t = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        float mid = (sz - 1) * 0.5f;
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float dx = Mathf.Abs(x - mid) / mid;
                float dy = Mathf.Abs(y - mid) / mid;
                float d = diamond ? (dx + dy) : Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01((1f - d) * 6f);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        t.Apply();
        return t;
    }

    private static void DestroyTex(Texture2D t)
    {
        if (t != null) Destroy(t);
    }
}
