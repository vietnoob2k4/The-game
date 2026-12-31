using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Redesigned mobile-first Minimap + World Atlas + Interactive Region Map Viewer:
/// - Corner minimap (top-right): aspect-ratio-preserved live terrain radar with facing arrow,
///   compass marker (B), crisp gate/NPC/companion/enemy/boss icons, and click/tap guard.
/// - World Map ([M] or tap minimap): clean responsive header, zero-overlap touch-friendly
///   card atlas ("Thẻ vùng") AND spacious pannable node graph ("Sơ đồ"), dynamic exact counts.
/// - Interactive Region Preview: tapping ANY region in either view immediately opens that
///   region's detailed terrain map (real baked sprites when present, stylized biome preview
///   fallback when lazy-generated), live NPC/enemy/gate counts, clickable neighbor jumps,
///   pan/zoom controls, and one-tap Teleport button (respecting Allow Contents & motorcycle rules).
/// </summary>
[DisallowMultipleComponent]
public class GameMiniMap25D : MonoBehaviour
{
    public static GameMiniMap25D Instance { get; private set; }
    public static bool IsMapOpen { get; private set; }
    public static float CornerMiniMapBottomY { get; private set; }

    public enum MapTab { CurrentZone = 0, WorldAtlas = 1 }
    private enum AtlasFilter { All = 0, RealWorld = 1, Fantasia = 2 }
    private enum AtlasLayoutMode { Cards = 0, Graph = 1 }

    private struct EntityDot
    {
        public Vector2 localPos;
        public Color color;
        public float radius;
        public bool isDiamond;
        public bool isBoss;
    }

    public struct AtlasNode
    {
        public ZoneTransitionManager25D.ActiveZone zone;
        public string rootName;
        public string shortName;
        public bool isFantasia;
        public Vector2 graphPos; // Virtual canvas coordinates inside 1180x760 (zero overlap!)
        public string desc;
        public string sizeTag;
    }

    public struct AtlasEdge
    {
        public ZoneTransitionManager25D.ActiveZone a;
        public ZoneTransitionManager25D.ActiveZone b;
        public bool isPortal;
    }

    private class CachedMapData
    {
        public Texture2D tex;
        public Rect bounds;
        public bool hasRealTerrain;
        public int gateCount;
        public int npcCount;
        public int compCount;
        public int enemyCount;
        public readonly List<Vector2> gates = new List<Vector2>();
        public readonly List<EntityDot> dots = new List<EntityDot>();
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
    private AtlasLayoutMode _atlasMode = AtlasLayoutMode.Cards;
    private bool _atlasModeInitialized;
    private bool _viewingRegionPreview;
    private ZoneTransitionManager25D.ActiveZone _previewZone;

    // Interactive scrolling / pan / zoom state
    private Vector2 _cardScroll;
    private Vector2 _graphScroll;
    private bool _isDraggingScroll;
    private Vector2 _lastDragMousePos;
    private float _viewZoom = 1f;
    private Vector2 _viewPanOffset;
    private bool _isDraggingView;
    private Vector2 _lastViewMousePos;

    // Corner minimap click-guard rect (in virtual GUI coords)
    private Rect _cornerCardRect;
    private float _lastGuiScale = 1f;

    // Live active zone radar
    private ZoneTransitionManager25D.ActiveZone _bakedZone = (ZoneTransitionManager25D.ActiveZone)(-1);
    private Transform _bakedRoot;
    private CachedMapData _activeMapData;
    private readonly Dictionary<ZoneTransitionManager25D.ActiveZone, CachedMapData> _previewCache =
        new Dictionary<ZoneTransitionManager25D.ActiveZone, CachedMapData>();

    private CompanionNPC25D[] _cachedCompanions = new CompanionNPC25D[0];
    private WolfEnemy25D[] _cachedEnemies = new WolfEnemy25D[0];
    private MonoBehaviour[] _cachedNpcs = new MonoBehaviour[0];
    private float _nextDotRefreshTime;
    private float _nextScanTime;

    // UI textures
    private Texture2D _panelBg;
    private Texture2D _headerBg;
    private Texture2D _cardBg;
    private Texture2D _cardSelBg;
    private Texture2D _mapBg;
    private Texture2D _borderCol;
    private Texture2D _goldCol;
    private Texture2D _cyanCol;
    private Texture2D _emeraldCol;
    private Texture2D _crimsonCol;
    private Texture2D _btnBg;
    private Texture2D _btnActiveBg;
    private Texture2D _btnGoldBg;
    private Texture2D _lockedBg;
    private Texture2D _whiteTex;
    private Texture2D _circleTex;
    private Texture2D _diamondTex;
    private Texture2D _arrowTex;
    private Texture2D _arrowTexNE;
    private Texture2D _arrowTexSE;
    private Texture2D _arrowTexSW;
    private Texture2D _arrowTexNW;

    // GUIStyles
    private GUIStyle _hdrStyle;
    private GUIStyle _smallStyle;
    private GUIStyle _mutedStyle;
    private GUIStyle _tinyStyle;
    private GUIStyle _badgeStyle;
    private GUIStyle _btnStyle;
    private GUIStyle _btnActiveStyle;
    private GUIStyle _btnGoldStyle;
    private GUIStyle _nodeStyle;
    private GUIStyle _titleStyle;
    private GUIStyle _sectionStyle;

    private const float GraphCanvasW = 1260f;
    private const float GraphCanvasH = 888f;
    private const int MapTexRes = 224;

    // Single source of truth: ALL 50 zones (15 Real World + 35 Fantasia) with verified root names & zero-overlap graph layout
    public static readonly AtlasNode[] WorldNodes =
    {
        // === THẾ GIỚI THỰC (15 maps, left half x: 85 .. 460) ===
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.Rooftop,          rootName = "RooftopRoot",          shortName = "Tầng thượng",     isFantasia = false, graphPos = new Vector2(125f, 88f),  sizeTag = "16×10", desc = "Sân thượng chung cư, có Yuna và cô gái cáo tóc trắng đi dạo." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.Hallway,          rootName = "HallwayRoot",          shortName = "Hành lang",       isFantasia = false, graphPos = new Vector2(125f, 186f), sizeTag = "Nội thất", desc = "Hành lang căn hộ cùng hàng xóm và thang máy xuống phố." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.MainHouse,        rootName = "HouseRoot",            shortName = "Trong nhà",       isFantasia = false, graphPos = new Vector2(96f,  296f), sizeTag = "Nội thất", desc = "Căn hộ của nhân vật chính (tủ đồ, tủ lạnh, giường ngủ)." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.Street,           rootName = "StreetRoot",           shortName = "Đường phố",       isFantasia = false, graphPos = new Vector2(236f, 296f), sizeTag = "30×14", desc = "Đại lộ chung cư, xe máy, Tiệm sửa xe & trụ dịch chuyển sang Fantasia." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.BikeShopInterior, rootName = "BikeShopInteriorRoot", shortName = "Tiệm sửa xe",     isFantasia = false, graphPos = new Vector2(265f, 186f), sizeTag = "Nội thất", desc = "Tiệm sửa xe & gara bảo dưỡng xe máy." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.Neighborhood,     rootName = "NeighborhoodRoot",     shortName = "Khu phố",         isFantasia = false, graphPos = new Vector2(150f, 434f), sizeTag = "30×15", desc = "Khu phố thương mại phía tây với Tiệm Vàng và Tiệm tạp hoá." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.GroceryStore,     rootName = "GroceryStoreRoot",     shortName = "Tiệm tạp hoá",    isFantasia = false, graphPos = new Vector2(88f,  548f), sizeTag = "14×10", desc = "Mua đồ ăn và vật phẩm hồi phục bằng tiền Việt (đ)." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.GoldShop,         rootName = "GoldShopRoot",         shortName = "Tiệm Vàng",       isFantasia = false, graphPos = new Vector2(224f, 548f), sizeTag = "14×10", desc = "Mua/bán vàng và quy đổi tiền Việt (đ) sang Vàng Fantasia (G)." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.GymStreet,        rootName = "GymStreetRoot",        shortName = "Phố Gym",         isFantasia = false, graphPos = new Vector2(382f, 296f), sizeTag = "30×14", desc = "Đại lộ dẫn tới Phòng Gym, Bệnh viện và Công viên trung tâm." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.GymInterior,      rootName = "GymInteriorRoot",      shortName = "Phòng Gym",       isFantasia = false, graphPos = new Vector2(396f, 186f), sizeTag = "Nội thất", desc = "Phòng tập thể hình cùng quản lý Yaya, Cammy và Chunli." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.HospitalInterior, rootName = "HospitalInteriorRoot", shortName = "Bệnh viện",       isFantasia = false, graphPos = new Vector2(396f, 88f),  sizeTag = "Nội thất", desc = "Phòng khám & khu nội trú bệnh viện hiện đại." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.HospitalFloor2,   rootName = "HospitalFloor2Root",   shortName = "Bệnh viện T2",    isFantasia = false, graphPos = new Vector2(262f, 88f),  sizeTag = "Nội thất", desc = "Tầng 2 Bệnh viện: Phòng Phẫu thuật, Phòng Xét nghiệm, Khu Hồi sức tích cực (ICU) & Phòng VIP." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.Park,             rootName = "ParkRoot",             shortName = "Công viên",       isFantasia = false, graphPos = new Vector2(382f, 434f), sizeTag = "34×34", desc = "Công viên rộng lớn đã mở rộng về phía sau: 2 đài phun nước, 2 chòi bát giác, 2 hồ sen, khu trà-cà phê và khu tập." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.EastStreet,       rootName = "EastStreetRoot",       shortName = "Phố Đông",        isFantasia = false, graphPos = new Vector2(382f, 548f), sizeTag = "30×14", desc = "Khu cao ốc văn phòng Công ty và Quán Bar Vũ Trường rực rỡ đèn neon." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.CompanyOffice,    rootName = "CompanyOfficeRoot",    shortName = "Công ty",         isFantasia = false, graphPos = new Vector2(288f, 658f), sizeTag = "24×15", desc = "Văn phòng công nghệ nơi làm việc nhận lương." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.NightclubInterior,rootName = "NightclubInteriorRoot",shortName = "Bar Vũ Trường",   isFantasia = false, graphPos = new Vector2(422f, 658f), sizeTag = "32×22", desc = "Bar Vũ Trường cỡ lớn với sàn nhảy disco 12×11, sân khấu DJ, quầy bar dài và 4 khoang VIP." },

        // === THẾ GIỚI FANTASIA (31 maps, right half x: 586 .. 1154, compass-accurate zero-overlap layout) ===
        // Row 1 (North): BrutalCity (N of IceCity), MikoShrine (NW of Japan), ReserveVault [TP]
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaBrutalCity,    rootName = "FantasiaBrutalCityRoot",    shortName = "TP Bê Tông",      isFantasia = true, graphPos = new Vector2(586f,  76f),  sizeTag = "72×72", desc = "Đô thị Brutalism bê tông xám với kênh phản chiếu và tháp Habitat." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaMikoShrine,    rootName = "FantasiaMikoShrineRoot",    shortName = "Đền Miko",        isFantasia = true, graphPos = new Vector2(874f,  76f),  sizeTag = "Đền thờ", desc = "Ngôi đền thần đạo yên tĩnh dưới tán anh đào do Hộ Vệ Miko trấn giữ." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaReserveVault,  rootName = "FantasiaReserveVaultRoot",  shortName = "Kho NPC [TP]",    isFantasia = true, graphPos = new Vector2(1154f, 76f),  sizeTag = "88×88", desc = "Điện Lưu Trữ: chỉ đến bằng Trụ dịch chuyển — cất & xem nhân vật dự bị." },

        // Row 2: IceCity (NW of IceForest), Beach (E of IceCity), Japan (NE of Forest), NinjaVillage (E of Japan)
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaIceCity,       rootName = "FantasiaIceCityRoot",       shortName = "TP Băng Giá",     isFantasia = true, graphPos = new Vector2(586f,  152f), sizeTag = "72×72", desc = "Thành phố cẩm thạch băng với cung điện băng và đài phun nước đóng băng." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaBeach,         rootName = "FantasiaBeachRoot",         shortName = "Bãi Biển",        isFantasia = true, graphPos = new Vector2(730f,  152f), sizeTag = "76×76", desc = "Bãi biển thiên đường nắng vàng, nước ngọc lam, cầu tàu gỗ & biệt thự biển." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaJapan,         rootName = "FantasiaJapanRoot",         shortName = "Xứ Anh Đào",      isFantasia = true, graphPos = new Vector2(1014f, 152f), sizeTag = "Lớn", desc = "Thung lũng Nhật Bản rực sắc hoa anh đào, hồ cá koi và đền tháp 3 tầng." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaNinjaVillage,  rootName = "FantasiaNinjaRoot",         shortName = "Làng Ninja",      isFantasia = true, graphPos = new Vector2(1154f, 152f), sizeTag = "84×84", desc = "Mật Ẩn Thôn với lâu đài Kage, bãi tập và 35 cư dân shinobi." },

        // Row 3: IceForest (NW of Forest), China (SE of Beach), DemonRealm (NE of Forest), Cave (NE/E of Forest)
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaIceForest,     rootName = "FantasiaIceForestRoot",     shortName = "Rừng Băng Giá",   isFantasia = true, graphPos = new Vector2(658f,  232f), sizeTag = "76×76", desc = "Rừng tuyết trắng phủ băng giá, cầu gỗ tuyết và tinh thể băng." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaChina,         rootName = "FantasiaChinaRoot",         shortName = "Trung Nguyên",    isFantasia = true, graphPos = new Vector2(802f,  232f), sizeTag = "80×80", desc = "Trung Nguyên Cổ Đại với Hoàng cung mái vàng, cổng Paifang & cây ngân hạnh." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaDemonRealm,    rootName = "FantasiaDemonRealmRoot",    shortName = "Quỷ Giới",        isFantasia = true, graphPos = new Vector2(946f,  232f), sizeTag = "64×64", desc = "Vùng đất dung nham của Nữ Chúa Quỷ Giới và cư dân quỷ tộc." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaCave,          rootName = "FantasiaCaveRoot",          shortName = "Hang Làng Elf",   isFantasia = true, graphPos = new Vector2(1090f, 232f), sizeTag = "Hang động", desc = "Thành phố ngầm phát quang dành riêng cho tộc Elf dưới lòng đất." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaCaveFloor2,    rootName = "FantasiaCaveFloor2Root",    shortName = "Hang Elf T2",     isFantasia = true, graphPos = new Vector2(1214f, 232f), sizeTag = "48×48",     desc = "Tầng 2 sâu hơn dưới Hang Làng Elf: Thánh địa Tinh thể Nguyệt quang, hồ gương ngầm và tế đàn cổ." },

        // Row 4 (Center Hub): SkeletonRealm (W of Forest), Forest (CENTER), DragonCave (E of Forest), Garden [TP]
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaSkeletonRealm, rootName = "FantasiaSkeletonRealmRoot", shortName = "Lãnh địa Xương",  isFantasia = true, graphPos = new Vector2(586f,  328f), sizeTag = "88×88", desc = "Nghĩa địa rộng lớn nơi Chiến binh, Cung thủ Xương và Vua Xương trấn giữ." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaForest,        rootName = "FantasiaForestRoot",        shortName = "Rừng khởi đầu",   isFantasia = true, graphPos = new Vector2(802f,  328f), sizeTag = "Trung tâm", desc = "Trung tâm Fantasia: làng cổ Việt Nam, cánh đồng lúa, bãi sói và trại Goblin." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaDragonCave,    rootName = "FantasiaDragonCaveRoot",    shortName = "Hang Rồng",       isFantasia = true, graphPos = new Vector2(1018f, 328f), sizeTag = "56×56", desc = "Hang núi lửa góc đông Rừng Fantasia, sào huyệt Hỏa Long Chúa." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaGarden,        rootName = "FantasiaGardenRoot",        shortName = "Vườn Cây [TP]",   isFantasia = true, graphPos = new Vector2(1154f, 328f), sizeTag = "36×36", desc = "Vườn Cây (chỉ đến bằng Trụ dịch chuyển): trồng 4 loại cây, tưới nước, hái quả & hoa sen, mời bạn bè [F] đến dạo chơi." },

        // Row 5: VanXuan (SW of Forest), House (near Forest), City (SE of Forest), Prison (City interior)
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaVanXuan,       rootName = "FantasiaVanXuanRoot",       shortName = "Vạn Xuân Thành",  isFantasia = true, graphPos = new Vector2(586f,  424f), sizeTag = "108×108", desc = "Thành phố cổ Việt Nam đón Tết quanh năm: Đào, Quất, Mai, Hồ Xuân Thủy." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaHouse,         rootName = "FantasiaHouseRoot",         shortName = "Nhà gỗ",          isFantasia = true, graphPos = new Vector2(730f,  424f), sizeTag = "22×16", desc = "Nhà gỗ Fantasia rộng rãi: phòng ngủ, lò sưởi, thư viện, bàn bản đồ & rương thay trang phục." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaCity,          rootName = "FantasiaCityRoot",          shortName = "Kinh thành",      isFantasia = true, graphPos = new Vector2(874f,  424f), sizeTag = "Kinh đô", desc = "Thành phố lớn có Thương nhân Thuốc, Đội trưởng Lính gác luyện tập." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaPrison,        rootName = "FantasiaPrisonRoot",        shortName = "Nhà tù",          isFantasia = true, graphPos = new Vector2(1090f, 424f), sizeTag = "30×20", desc = "Nhà tù Kinh thành rộng lớn với 7 phòng giam song sắt, 2 bàn cai ngục và đuốc sắt." },

        // Row 6: GrandPlains (SW of City), Castle (City interior), Arena (SE of City), ArenaKeep (Arena interior)
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaGrandPlains,   rootName = "FantasiaGrandPlainsRoot",   shortName = "Đại Đồng Bằng",   isFantasia = true, graphPos = new Vector2(658f,  520f), sizeTag = "128×128", desc = "Đồng bằng thảo nguyên siêu rộng phía tây nam Kinh thành Fantasia, nối Làng Nhân Mã (TN)." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaCastle,        rootName = "FantasiaCastleInteriorRoot",shortName = "Lâu đài",         isFantasia = true, graphPos = new Vector2(802f,  520f), sizeTag = "32×22", desc = "Lâu đài Hoàng gia rộng lớn gồm 5 phòng: Ngai vàng, Tiền sảnh, Phòng họp, Kho báu & Phòng tiệc." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaArena,         rootName = "FantasiaArenaRoot",         shortName = "Đấu trường",      isFantasia = true, graphPos = new Vector2(946f,  520f), sizeTag = "54×54", desc = "Đấu trường Hoàng gia (Rebecca, Darkness), nối Sa Mạc (ĐN) & Amazon (TN)." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaArenaKeep,     rootName = "FantasiaArenaKeepRoot",     shortName = "Điện Đấu trường", isFantasia = true, graphPos = new Vector2(1090f, 520f), sizeTag = "32×22", desc = "Lâu đài Đấu trường 5 phòng: Đại sảnh vô địch, Chiến thuật, Kho thưởng, Phòng nghỉ & Lối hầm." },

        // Row 7 (South): CentaurVillage (SW of GrandPlains), MinotaurCave (W of Amazon), Amazon (SW of Arena), Desert (SE of Arena), ArenaBasement (below Keep)
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaCentaurVillage, rootName = "FantasiaCentaurVillageRoot", shortName = "Làng Nhân Mã", isFantasia = true, graphPos = new Vector2(586f,  616f), sizeTag = "64×64", desc = "Ngôi làng thảo nguyên của bộ tộc Nhân Mã phía tây nam Đại Đồng Bằng (Tộc Trưởng Chiron, Thương Nhân & Lửa Thiêng)." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaMinotaurCave,  rootName = "FantasiaMinotaurCaveRoot",  shortName = "Hang Minotaur",   isFantasia = true, graphPos = new Vector2(730f,  616f), sizeTag = "56×56", desc = "Hang đá rêu phong trong rừng Amazon: 6 Quái Minotaur & Boss Minotaur 4 Tay." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaAmazon,        rootName = "FantasiaAmazonRoot",        shortName = "Rừng Amazon",     isFantasia = true, graphPos = new Vector2(874f,  616f), sizeTag = "108×108", desc = "Rừng rậm nhiệt đới siêu rộng: sông xanh, 3 cầu gỗ, làng rừng, Đền Mặt Trời & Hang Minotaur." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaDesert,        rootName = "FantasiaDesertRoot",        shortName = "Sa Mạc",          isFantasia = true, graphPos = new Vector2(1018f, 616f), sizeTag = "84×84", desc = "Sa Mạc Hoàng Kim với Đại Kim Tự Tháp, Ốc đảo ngọc bích & bão cát." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaArenaBasement, rootName = "FantasiaArenaBasementRoot", shortName = "Hầm Đấu trường",  isFantasia = true, graphPos = new Vector2(1162f, 616f), sizeTag = "22×16", desc = "Tầng hầm đá dưới lâu đài Đấu trường: lò rèn, chuồng thú và doanh trại." },

        // Row 8: Nhà tù Kinh thành — 5 tầng hầm ngầm (B1 -> B5)
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaPrisonB1,      rootName = "FantasiaPrisonB1Root",      shortName = "Hầm tù B1",       isFantasia = true, graphPos = new Vector2(586f,  720f), sizeTag = "30×20", desc = "Tầng hầm B1 (Khu Giam Thường): ánh trăng lạnh lẽo, 5 phòng giam & lối xuống B2." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaPrisonB2,      rootName = "FantasiaPrisonB2Root",      shortName = "Hầm tù B2",       isFantasia = true, graphPos = new Vector2(728f,  720f), sizeTag = "30×20", desc = "Tầng hầm B2 (Khu Thẩm Vấn): ánh đèn hổ phách, 3 buồng biệt giam & cặp bàn thẩm vấn." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaPrisonB3,      rootName = "FantasiaPrisonB3Root",      shortName = "Hầm tù B3",       isFantasia = true, graphPos = new Vector2(870f,  720f), sizeTag = "32×22", desc = "Tầng hầm B3 (Hành Lang Cấm Kỵ): tường rêu xanh ẩm ướt, 6 buồng giam kẹp hành lang." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaPrisonB4,      rootName = "FantasiaPrisonB4Root",      shortName = "Hầm tù B4",       isFantasia = true, graphPos = new Vector2(1012f, 720f), sizeTag = "32×22", desc = "Tầng hầm B4 (Hầm Biệt Giam Cổ): rỉ sắt đỏ sẫm, 4 buồng góc tối mật & đài gác trung tâm." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaPrisonB5,      rootName = "FantasiaPrisonB5Root",      shortName = "Hầm tù B5",       isFantasia = true, graphPos = new Vector2(1154f, 720f), sizeTag = "36×24", desc = "Tầng hầm B5 (Ngục Tối Tối Cao): đại sảnh boss rộng lớn tím huyền bí, đại lộ đuốc & hầm giam phía đông." },

        // Row 9: Nội thất Thánh điện & Pháo đài cổ (Lâu Đài Xương, Kim Tự Tháp, Thành Nhật Bản/Miko/Ninja)
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaSkeletonCastle,  rootName = "FantasiaSkeletonCastleRoot",  shortName = "Trong LĐ Xương",   isFantasia = true, graphPos = new Vector2(586f,  806f), sizeTag = "32×22", desc = "Lâu Đài Xương 5 phòng: Đại sảnh Vua Xương, Phòng Tế lễ, Kho báu bị nguyền & 2 Hầm mộ cổ." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaJapanCastle,     rootName = "FantasiaJapanCastleRoot",     shortName = "Thành Anh Đào",    isFantasia = true, graphPos = new Vector2(730f,  806f), sizeTag = "32×22", desc = "Bên trong Đại Thành Hoa Anh Đào 5 phòng: Đại điện Tướng Quân, Phòng Trà đạo, Kho bảo vật & Võ quán Samurai." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaAmazonPyramid,   rootName = "FantasiaAmazonPyramidRoot",   shortName = "Kim Tự Tháp AMZ",  isFantasia = true, graphPos = new Vector2(874f,  806f), sizeTag = "26×18", desc = "Thánh điện Mặt Trời giữa rừng Amazon với hành lang bẫy gai, lửa & tượng báo đốm." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaPyramidInterior, rootName = "FantasiaPyramidInteriorRoot", shortName = "Trong Kim Tự Tháp",isFantasia = true, graphPos = new Vector2(1018f, 806f), sizeTag = "22×16", desc = "Lăng mộ Pharaoh hoàng kim với hệ thống bẫy gai, bẫy lửa & bẫy đá cổ đại." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaMikoHall,        rootName = "FantasiaMikoHallRoot",        shortName = "Chính Điện Miko",  isFantasia = true, graphPos = new Vector2(1162f, 806f), sizeTag = "32×22", desc = "Bên trong Chính Điện Đền Miko 5 gian: Điện Gương Thần Honden, Phòng Vũ Điệu Kagura, Thư viện Bùa chú & Tĩnh thất." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaNinjaCastle,     rootName = "FantasiaNinjaCastleRoot",     shortName = "Thành Ninja",      isFantasia = true, graphPos = new Vector2(586f,  892f), sizeTag = "32×22", desc = "Bên trong Phủ Ảnh Mật Ẩn 5 phòng: Chính điện Ảnh Chủ, Võ đường Nhẫn giả, Mật thất Quyển trục & Kho binh khí." },
        new AtlasNode { zone = ZoneTransitionManager25D.ActiveZone.FantasiaVanXuanPalace,   rootName = "FantasiaVanXuanPalaceRoot",   shortName = "Hoàng Cung VX",    isFantasia = true, graphPos = new Vector2(730f,  892f), sizeTag = "32×22", desc = "Bên trong Hoàng Cung Vạn Xuân 5 gian: Chính Điện Thái Hòa, Ngự Thư Phòng, Ngự Khố Hoàng Kim, Cấm Vệ Đường & Phòng Ngự Yến." },
    };

    public static readonly AtlasEdge[] WorldEdges =
    {
        // Real world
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
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.HospitalInterior, b = ZoneTransitionManager25D.ActiveZone.HospitalFloor2 },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.GymStreet, b = ZoneTransitionManager25D.ActiveZone.Park },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.Park, b = ZoneTransitionManager25D.ActiveZone.EastStreet },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.EastStreet, b = ZoneTransitionManager25D.ActiveZone.CompanyOffice },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.EastStreet, b = ZoneTransitionManager25D.ActiveZone.NightclubInterior },

        // Cross-world portal
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.Street, b = ZoneTransitionManager25D.ActiveZone.FantasiaForest, isPortal = true },

        // Fantasia
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaForest, b = ZoneTransitionManager25D.ActiveZone.FantasiaHouse },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaForest, b = ZoneTransitionManager25D.ActiveZone.FantasiaCity },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaForest, b = ZoneTransitionManager25D.ActiveZone.FantasiaVanXuan, isPortal = true },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaVanXuan, b = ZoneTransitionManager25D.ActiveZone.FantasiaVanXuanPalace },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaVanXuan, b = ZoneTransitionManager25D.ActiveZone.FantasiaGrandPlains, isPortal = true },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaForest, b = ZoneTransitionManager25D.ActiveZone.FantasiaDragonCave, isPortal = true },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaForest, b = ZoneTransitionManager25D.ActiveZone.FantasiaSkeletonRealm, isPortal = true },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaSkeletonRealm, b = ZoneTransitionManager25D.ActiveZone.FantasiaSkeletonCastle },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaForest, b = ZoneTransitionManager25D.ActiveZone.FantasiaIceForest, isPortal = true },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaForest, b = ZoneTransitionManager25D.ActiveZone.FantasiaDemonRealm, isPortal = true },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaForest, b = ZoneTransitionManager25D.ActiveZone.FantasiaCave, isPortal = true },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaCave, b = ZoneTransitionManager25D.ActiveZone.FantasiaCaveFloor2, isPortal = true },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaForest, b = ZoneTransitionManager25D.ActiveZone.FantasiaJapan, isPortal = true },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaJapan, b = ZoneTransitionManager25D.ActiveZone.FantasiaJapanCastle },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaJapan, b = ZoneTransitionManager25D.ActiveZone.FantasiaMikoShrine, isPortal = true },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaMikoShrine, b = ZoneTransitionManager25D.ActiveZone.FantasiaMikoHall },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaMikoShrine, b = ZoneTransitionManager25D.ActiveZone.FantasiaChina, isPortal = true },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaJapan, b = ZoneTransitionManager25D.ActiveZone.FantasiaNinjaVillage, isPortal = true },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaNinjaVillage, b = ZoneTransitionManager25D.ActiveZone.FantasiaNinjaCastle },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaCity, b = ZoneTransitionManager25D.ActiveZone.FantasiaCastle },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaCity, b = ZoneTransitionManager25D.ActiveZone.FantasiaPrison },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaPrison, b = ZoneTransitionManager25D.ActiveZone.FantasiaPrisonB1 },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaPrisonB1, b = ZoneTransitionManager25D.ActiveZone.FantasiaPrisonB2 },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaPrisonB2, b = ZoneTransitionManager25D.ActiveZone.FantasiaPrisonB3 },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaPrisonB3, b = ZoneTransitionManager25D.ActiveZone.FantasiaPrisonB4 },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaPrisonB4, b = ZoneTransitionManager25D.ActiveZone.FantasiaPrisonB5 },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaCity, b = ZoneTransitionManager25D.ActiveZone.FantasiaArena },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaCity, b = ZoneTransitionManager25D.ActiveZone.FantasiaGrandPlains, isPortal = true },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaGrandPlains, b = ZoneTransitionManager25D.ActiveZone.FantasiaCentaurVillage, isPortal = true },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaGrandPlains, b = ZoneTransitionManager25D.ActiveZone.FantasiaAmazon, isPortal = true },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaArena, b = ZoneTransitionManager25D.ActiveZone.FantasiaArenaKeep },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaArenaKeep, b = ZoneTransitionManager25D.ActiveZone.FantasiaArenaBasement },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaArena, b = ZoneTransitionManager25D.ActiveZone.FantasiaDesert, isPortal = true },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaDesert, b = ZoneTransitionManager25D.ActiveZone.FantasiaPyramidInterior },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaArena, b = ZoneTransitionManager25D.ActiveZone.FantasiaAmazon, isPortal = true },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaAmazon, b = ZoneTransitionManager25D.ActiveZone.FantasiaMinotaurCave, isPortal = true },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaAmazon, b = ZoneTransitionManager25D.ActiveZone.FantasiaAmazonPyramid },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaIceForest, b = ZoneTransitionManager25D.ActiveZone.FantasiaIceCity, isPortal = true },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaIceForest, b = ZoneTransitionManager25D.ActiveZone.FantasiaChina, isPortal = true },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaIceCity, b = ZoneTransitionManager25D.ActiveZone.FantasiaBeach, isPortal = true },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaIceCity, b = ZoneTransitionManager25D.ActiveZone.FantasiaBrutalCity, isPortal = true },
        new AtlasEdge { a = ZoneTransitionManager25D.ActiveZone.FantasiaBeach, b = ZoneTransitionManager25D.ActiveZone.FantasiaChina, isPortal = true },
    };

    public static bool IsWorldMapOpen => Instance != null && Instance._expanded;

    public static bool IsScreenPointOverMiniMap(Vector2 screenPos)
    {
        if (Instance == null || Instance._expanded || Instance._lastGuiScale <= 0.001f) return false;
        if (Instance.hud != null && (Instance.hud.IsAnyPanelOpen || Instance.hud.IsHiddenForTitle)) return false;
        if (GameTitleMenu25D.IsOverlayOpen) return false;
        Vector2 vp = new Vector2(screenPos.x / Instance._lastGuiScale, (Screen.height - screenPos.y) / Instance._lastGuiScale);
        return Instance._cornerCardRect.Contains(vp);
    }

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
        if (_activeMapData != null && _activeMapData.tex != null) DestroyTex(_activeMapData.tex);
        foreach (var kv in _previewCache)
        {
            if (kv.Value != null && kv.Value.tex != null) DestroyTex(kv.Value.tex);
        }
        _previewCache.Clear();

        DestroyTex(_panelBg);
        DestroyTex(_headerBg);
        DestroyTex(_cardBg);
        DestroyTex(_cardSelBg);
        DestroyTex(_mapBg);
        DestroyTex(_borderCol);
        DestroyTex(_goldCol);
        DestroyTex(_cyanCol);
        DestroyTex(_emeraldCol);
        DestroyTex(_crimsonCol);
        DestroyTex(_btnBg);
        DestroyTex(_btnActiveBg);
        DestroyTex(_btnGoldBg);
        DestroyTex(_lockedBg);
        DestroyTex(_whiteTex);
        DestroyTex(_circleTex);
        DestroyTex(_diamondTex);
        DestroyTex(_arrowTex);
        DestroyTex(_arrowTexNE);
        DestroyTex(_arrowTexSE);
        DestroyTex(_arrowTexSW);
        DestroyTex(_arrowTexNW);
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
            _viewingRegionPreview = false;
            _viewZoom = 1f;
            _viewPanOffset = Vector2.zero;
            if (!_atlasModeInitialized)
            {
                _atlasModeInitialized = true;
                // Mobile / touch / smaller viewports start cleanly in zero-overlap card grid!
                _atlasMode = (Application.isMobilePlatform || MobileControls25D.ShouldShowForPlatform() || Screen.width < 1100)
                    ? AtlasLayoutMode.Cards
                    : AtlasLayoutMode.Graph;
            }
            if (preferredTab.HasValue) _activeTab = preferredTab.Value;
            if (hud != null)
            {
                hud.SetExternalPanelOpen(true);
                _tookExternalLock = true;
            }
            GameAudioManager25D.PlayUiOpen();
        }
        else
        {
            CloseMap();
        }
    }

    public void OpenRegionPreview(ZoneTransitionManager25D.ActiveZone zone)
    {
        _previewZone = zone;
        _viewingRegionPreview = true;
        _activeTab = MapTab.WorldAtlas;
        _viewZoom = 1f;
        _viewPanOffset = Vector2.zero;

        // If inspecting current zone, reuse fresh live active map data
        if (zoneManager != null && zone == zoneManager.CurrentZone && _activeMapData != null)
            return;

        if (!_previewCache.ContainsKey(zone))
        {
            CachedMapData built = BakePreviewForZone(zone);
            _previewCache[zone] = built;
        }
    }

    public void CloseMap()
    {
        bool wasOpen = _expanded;
        _expanded = false;
        _viewingRegionPreview = false;
        _isDraggingScroll = false;
        _isDraggingView = false;
        IsMapOpen = false;
        ReleaseExternalLock();
        if (wasOpen) GameAudioManager25D.PlayUiClose();
    }

    private void ReleaseExternalLock()
    {
        if (_tookExternalLock && hud != null)
            hud.SetExternalPanelOpen(false);
        _tookExternalLock = false;
    }

    private void Update()
    {
        if (zoneManager == null || playerMover == null) ResolveRefs();
        if (zoneManager == null || playerMover == null) return;

        Keyboard kb = Keyboard.current;
        if (kb != null && !GameTitleMenu25D.IsOverlayOpen && (hud == null || !hud.IsHiddenForTitle))
        {
            if (kb.mKey.wasPressedThisFrame) ToggleExpanded();
            else if (kb.escapeKey.wasPressedThisFrame && _expanded)
            {
                if (_viewingRegionPreview) _viewingRegionPreview = false;
                else CloseMap();
            }
        }

        if (_expanded && GameTitleMenu25D.IsOverlayOpen) CloseMap();

        Transform activeRoot = playerMover.transform.parent;
        if (activeRoot != null && (zoneManager.CurrentZone != _bakedZone || activeRoot != _bakedRoot))
        {
            _bakedZone = zoneManager.CurrentZone;
            _bakedRoot = activeRoot;
            if (_activeMapData != null && _activeMapData.tex != null) DestroyTex(_activeMapData.tex);
            _activeMapData = BakeZoneFromRoot(zoneManager.CurrentZone, activeRoot, includeInactive: false);
            ScanZoneEntities(activeRoot);
            // Refresh preview cache entry for this zone now that it's built live!
            if (_previewCache.TryGetValue(_bakedZone, out var oldPrev))
            {
                if (oldPrev != null && oldPrev.tex != null) DestroyTex(oldPrev.tex);
                _previewCache.Remove(_bakedZone);
            }
        }
        else if (activeRoot != null && Time.unscaledTime >= _nextScanTime)
        {
            ScanZoneEntities(activeRoot);
        }

        if (Time.unscaledTime >= _nextDotRefreshTime && _activeMapData != null)
        {
            _nextDotRefreshTime = Time.unscaledTime + 0.14f;
            RefreshActiveDots(activeRoot);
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
            if (mb != null && IsNpcScriptType(mb.GetType().Name))
                npcList.Add(mb);
        }
        _cachedNpcs = npcList.ToArray();
    }

    private static bool IsNpcScriptType(string tn)
    {
        return tn == "NeighborNPC25D" || tn == "GymPatrolNPC25D" || tn == "ShopNPC25D" ||
               tn == "BlacksmithNPC25D" || tn == "FarmerNPC25D" || tn == "GoldShopNPC25D" ||
               tn == "CaveExpMerchantNPC25D" || tn == "PotionMerchantNPC25D" ||
               tn == "ArenaLeaderRebeccaNPC25D" || tn == "CityGuardCaptainNPC25D" || tn == "FollowNPC25D";
    }

    private void RefreshActiveDots(Transform activeRoot)
    {
        if (_activeMapData == null || activeRoot == null) return;
        _activeMapData.dots.Clear();
        int nNpc = 0, nComp = 0, nEnemy = 0;

        for (int i = 0; i < _activeMapData.gates.Count; i++)
        {
            _activeMapData.dots.Add(new EntityDot
            {
                localPos = _activeMapData.gates[i],
                color = new Color(0.98f, 0.78f, 0.28f, 1f),
                radius = 5.4f,
                isDiamond = true
            });
        }

        for (int i = 0; i < _cachedNpcs.Length; i++)
        {
            MonoBehaviour mb = _cachedNpcs[i];
            if (mb == null || !mb.gameObject.activeInHierarchy) continue;
            nNpc++;
            _activeMapData.dots.Add(new EntityDot
            {
                localPos = GetLocalToRoot(mb.transform, activeRoot),
                color = new Color(0.28f, 0.90f, 0.54f, 0.95f),
                radius = 3.2f
            });
        }

        for (int i = 0; i < _cachedCompanions.Length; i++)
        {
            CompanionNPC25D comp = _cachedCompanions[i];
            if (comp == null || !comp.gameObject.activeInHierarchy) continue;
            nComp++;
            _activeMapData.dots.Add(new EntityDot
            {
                localPos = GetLocalToRoot(comp.transform, activeRoot),
                color = new Color(0.30f, 0.92f, 1.0f, 1f),
                radius = comp.IsActivelyFollowing ? 4.4f : 3.6f
            });
        }

        for (int i = 0; i < _cachedEnemies.Length; i++)
        {
            WolfEnemy25D en = _cachedEnemies[i];
            if (en == null || !en.IsAlive) continue;
            nEnemy++;
            bool boss = en.EnemyName.Contains("Vua") || en.gameObject.name.Contains("Boss");
            _activeMapData.dots.Add(new EntityDot
            {
                localPos = GetLocalToRoot(en.transform, activeRoot),
                color = boss ? new Color(1.0f, 0.22f, 0.30f, 1f) : new Color(0.95f, 0.30f, 0.24f, 0.95f),
                radius = boss ? 5.6f : 3.2f,
                isBoss = boss
            });
        }

        _activeMapData.npcCount = nNpc;
        _activeMapData.compCount = nComp;
        _activeMapData.enemyCount = nEnemy;
    }

    public Texture2D GetOrBakePreviewTexture(ZoneTransitionManager25D.ActiveZone zone, out bool hasRealTerrain)
    {
        hasRealTerrain = false;
        if (zoneManager != null && zoneManager.CurrentZone == zone && _activeMapData != null && _activeMapData.tex != null)
        {
            hasRealTerrain = _activeMapData.hasRealTerrain;
            return _activeMapData.tex;
        }
        if (!_previewCache.TryGetValue(zone, out CachedMapData cached) || cached == null || cached.tex == null)
        {
            cached = BakePreviewForZone(zone);
            if (cached != null) _previewCache[zone] = cached;
        }
        if (cached != null && cached.tex != null)
        {
            hasRealTerrain = cached.hasRealTerrain;
            return cached.tex;
        }
        return null;
    }

    private CachedMapData BakePreviewForZone(ZoneTransitionManager25D.ActiveZone zone)
    {
        Transform root = FindRootForZone(zone);
        if (root == null)
            return BuildSchematicPreview(zone);

        // If procedural map hasn't been generated yet on disk, try safe EnsureGenerated / Build once?
        // First read existing SpriteRenderers (including inactive children)
        SpriteRenderer[] existing = root.GetComponentsInChildren<SpriteRenderer>(true);
        if (existing.Length < 12)
        {
            // Keep inactive root untouched on disk; draw clean stylized biome schematic preview!
            CachedMapData schem = BuildSchematicPreview(zone);
            // Still count any saved NPCs & enemies living inside the inactive root!
            PopulateEntityCounts(root, schem, true);
            return schem;
        }

        CachedMapData data = BakeZoneFromRoot(zone, root, includeInactive: true);
        PopulateEntityCounts(root, data, true);
        return data;
    }

    private void PopulateEntityCounts(Transform root, CachedMapData data, bool includeInactive)
    {
        data.npcCount = 0;
        data.compCount = 0;
        data.enemyCount = 0;
        MonoBehaviour[] all = root.GetComponentsInChildren<MonoBehaviour>(includeInactive);
        for (int i = 0; i < all.Length; i++)
        {
            MonoBehaviour mb = all[i];
            if (mb == null) continue;
            if (mb is CompanionNPC25D)
            {
                data.compCount++;
                if (data.hasRealTerrain)
                    data.dots.Add(new EntityDot { localPos = GetLocalToRoot(mb.transform, root), color = new Color(0.30f, 0.92f, 1.0f, 1f), radius = 3.8f });
            }
            else if (mb is WolfEnemy25D en)
            {
                data.enemyCount++;
                bool boss = en.EnemyName.Contains("Vua") || en.gameObject.name.Contains("Boss");
                if (data.hasRealTerrain)
                    data.dots.Add(new EntityDot { localPos = GetLocalToRoot(mb.transform, root), color = new Color(0.96f, 0.28f, 0.24f, 1f), radius = boss ? 5.2f : 3.2f, isBoss = boss });
            }
            else if (IsNpcScriptType(mb.GetType().Name))
            {
                data.npcCount++;
                if (data.hasRealTerrain)
                    data.dots.Add(new EntityDot { localPos = GetLocalToRoot(mb.transform, root), color = new Color(0.28f, 0.90f, 0.54f, 0.95f), radius = 3.2f });
            }
        }
    }

    private CachedMapData BuildSchematicPreview(ZoneTransitionManager25D.ActiveZone zone)
    {
        const int res = 192;
        Texture2D tex = new Texture2D(res, res, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        Color bg = GetBiomeBaseBg(zone);
        Color ground = GetBiomeGroundColor(zone);
        Color path = GetBiomePathColor(zone);
        Color water = GetBiomeWaterColor(zone);
        Color tree = GetBiomeTreeColor(zone);
        Color st = GetBiomeStructureColor(zone);

        Color[] px = new Color[res * res];
        int mid = res / 2;
        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                float dx = Mathf.Abs(x - mid) / (res * 0.42f);
                float dy = Mathf.Abs(y - mid) / (res * 0.42f);
                float d = dx + dy;
                Color c = bg;
                if (d <= 1.0f)
                {
                    float n = Mathf.Sin(x * 0.08f) * Mathf.Cos(y * 0.09f);
                    c = Color.Lerp(ground, Color.Lerp(ground, bg, 0.22f), Mathf.Clamp01(d * 0.45f));
                    if (Mathf.Abs(x - mid) <= 6 || Mathf.Abs(y - mid) <= 6) c = path;
                    else if (Mathf.Abs((y - mid) - Mathf.Sin(x * 0.06f) * 18f) <= 9f && zone != ZoneTransitionManager25D.ActiveZone.FantasiaDesert) c = water;
                    else if (d > 0.72f && n > 0.1f) c = tree;
                    else if (Mathf.Abs(x - mid) < 22 && Mathf.Abs(y - mid) < 18 && d < 0.35f) c = st;
                }
                else if (d <= 1.04f)
                {
                    c = Color.Lerp(bg, new Color(0.92f, 0.74f, 0.36f, 1f), 0.55f);
                }
                px[y * res + x] = c;
            }
        }
        tex.SetPixels(px);
        tex.Apply();

        return new CachedMapData
        {
            tex = tex,
            bounds = new Rect(-10f, -10f, 20f, 20f),
            hasRealTerrain = false
        };
    }

    private CachedMapData BakeZoneFromRoot(ZoneTransitionManager25D.ActiveZone zone, Transform root, bool includeInactive)
    {
        CachedMapData data = new CachedMapData
        {
            hasRealTerrain = true,
            tex = new Texture2D(MapTexRes, MapTexRes, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            }
        };

        Color bgCol = GetBiomeBaseBg(zone);
        Color[] pixels = new Color[MapTexRes * MapTexRes];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = bgCol;

        SpriteRenderer[] srs = root.GetComponentsInChildren<SpriteRenderer>(includeInactive);
        float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
        bool hasAny = false;
        int limit = Mathf.Min(srs.Length, 20000);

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
            if (gn.Contains("Gate") || gn.Contains("Torii") || gn.Contains("Portal") || gn.Contains("CaveEntrance") ||
                (gn.Contains("Door") && !gn.Contains("Mat") && !gn.Contains("Doormat")))
            {
                if (!gn.Contains("Lantern") && !gn.Contains("Brazier") && !gn.Contains("LeftPillar") && !gn.Contains("RightPillar") && !gn.Contains("OverheadArch"))
                    data.gates.Add(new Vector2(lp.x, lp.y));
            }
        }

        if (!hasAny || maxX - minX < 0.8f || maxY - minY < 0.8f)
        {
            data.hasRealTerrain = false;
            DestroyTex(data.tex);
            return BuildSchematicPreview(zone);
        }

        // Preserve generous clean padding
        float padX = Mathf.Max(1.0f, (maxX - minX) * 0.06f);
        float padY = Mathf.Max(1.0f, (maxY - minY) * 0.06f);
        data.bounds = new Rect(minX - padX, minY - padY, (maxX - minX) + padX * 2f, (maxY - minY) + padY * 2f);
        data.gateCount = data.gates.Count;

        for (int i = 0; i < data.gates.Count; i++)
        {
            data.dots.Add(new EntityDot
            {
                localPos = data.gates[i],
                color = new Color(0.98f, 0.78f, 0.28f, 1f),
                radius = 5.0f,
                isDiamond = true
            });
        }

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
                                 sn.Contains("asphalt") || sn.Contains("sidewalk") || sn.Contains("bridge_tile") ||
                                 gn.StartsWith("t_") || gn.StartsWith("st_") || gn.StartsWith("nt_") ||
                                 gn.StartsWith("jt_") || gn.StartsWith("mt_") || gn.StartsWith("az_") || gn.StartsWith("dt_");

                if ((pass == 0 && !isTerrain) || (pass == 1 && isTerrain)) continue;

                Vector3 lp = GetLocalToRoot(t, root);
                int px = Mathf.Clamp(Mathf.RoundToInt((lp.x - data.bounds.x) / data.bounds.width * (MapTexRes - 1)), 0, MapTexRes - 1);
                int py = Mathf.Clamp(Mathf.RoundToInt((lp.y - data.bounds.y) / data.bounds.height * (MapTexRes - 1)), 0, MapTexRes - 1);

                Color c;
                int stamp;
                if (pass == 0)
                {
                    if (sn.Contains("lava") || sn.Contains("magma")) c = new Color(0.92f, 0.34f, 0.14f, 1f);
                    else if (sn.Contains("water") || sn.Contains("pond") || sn.Contains("river") || sn.Contains("pool") || sn.Contains("ocean")) c = defaultWater;
                    else if (sn.Contains("bridge")) c = new Color(0.68f, 0.45f, 0.26f, 1f);
                    else if (sn.Contains("asphalt") || sn.Contains("lane") || sn.Contains("crosswalk")) c = new Color(0.24f, 0.26f, 0.30f, 1f);
                    else if (sn.Contains("sidewalk") || sn.Contains("tactile")) c = new Color(0.76f, 0.56f, 0.44f, 1f);
                    else if (sn.Contains("path") || sn.Contains("road") || sn.Contains("stone") || sn.Contains("plaza") || sn.Contains("cobble") || sn.Contains("mud")) c = defaultPath;
                    else c = defaultGround;
                    stamp = 2;
                }
                else
                {
                    if (sn.Contains("citadel") || sn.Contains("dojo") || sn.Contains("castle") || sn.Contains("shrine") ||
                        sn.Contains("hall") || sn.Contains("house") || sn.Contains("tomb") || sn.Contains("inn") ||
                        sn.Contains("tower") || sn.Contains("arena") || sn.Contains("gate") || sn.Contains("torii") ||
                        sn.Contains("bldg") || sn.Contains("ziggurat") || sn.Contains("pyramid") || sn.Contains("cottage") ||
                        sn.Contains("gazebo") || sn.Contains("tent") || sn.Contains("wall"))
                    {
                        c = defaultStruct;
                        stamp = 3;
                    }
                    else if (sn.Contains("bridge"))
                    {
                        c = new Color(0.76f, 0.50f, 0.30f, 1f);
                        stamp = 2;
                    }
                    else if (sn.Contains("tree") || sn.Contains("kapok") || sn.Contains("palm") || sn.Contains("banana") ||
                             sn.Contains("bamboo") || sn.Contains("sakura") || sn.Contains("bush") || sn.Contains("fern") ||
                             sn.Contains("hedge"))
                    {
                        c = defaultTree;
                        stamp = 1;
                    }
                    else if (sn.Contains("stall") || sn.Contains("well") || sn.Contains("basin") || sn.Contains("fountain") ||
                             sn.Contains("totem") || sn.Contains("obelisk") || sn.Contains("ruin") || sn.Contains("pillar"))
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
                    if (yy < 0 || yy >= MapTexRes) continue;
                    for (int dx = -stamp; dx <= stamp; dx++)
                    {
                        int xx = px + dx;
                        if (xx < 0 || xx >= MapTexRes) continue;
                        pixels[yy * MapTexRes + xx] = c;
                    }
                }
            }
        }

        // Subtle dark border vignette around frame edges
        data.tex.SetPixels(pixels);
        data.tex.Apply();
        return data;
    }

    private static Transform FindRootForZone(ZoneTransitionManager25D.ActiveZone zone)
    {
        if (!TryGetNode(zone, out AtlasNode node) || string.IsNullOrEmpty(node.rootName))
            return null;
        Scene scene = SceneManager.GetActiveScene();
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i].name == node.rootName)
                return roots[i].transform;
        }
        return null;
    }

    private Vector2 GetTeleportArrivalLocal(ZoneTransitionManager25D.ActiveZone zone)
    {
        if (TeleportPillar25D.TryGetArrivalForZone(zone, out Vector2 tpPos))
            return tpPos;

        // Safe walkable spawn fallbacks for modern districts & interior maps without a Teleport Pillar
        Transform root = FindRootForZone(zone);
        if (root != null)
        {
            ModularCityMap25D city = root.GetComponent<ModularCityMap25D>();
            if (city != null)
            {
                switch (zone)
                {
                    case ZoneTransitionManager25D.ActiveZone.GoldShop: return city.GoldExitSpawnLocal;
                    case ZoneTransitionManager25D.ActiveZone.Rooftop: return city.RooftopExitSpawnLocal;
                    case ZoneTransitionManager25D.ActiveZone.Street: return city.StreetLobbySpawnLocal;
                    case ZoneTransitionManager25D.ActiveZone.Neighborhood: return city.NbRightSpawnLocal;
                    case ZoneTransitionManager25D.ActiveZone.GymStreet: return city.GymStLeftSpawnLocal;
                    case ZoneTransitionManager25D.ActiveZone.Park: return city.ParkLeftSpawnLocal;
                    case ZoneTransitionManager25D.ActiveZone.EastStreet: return city.EastLeftSpawnLocal;
                }
            }
            // Check common SpawnLocalPosition / ExitDoorSpawnLocal / ExitSpawnLocal properties
            MonoBehaviour[] mbs = root.GetComponents<MonoBehaviour>();
            string[] propNames = { "SpawnLocalPosition", "ExitDoorSpawnLocal", "ExitSpawnLocal", "AptDoorSpawnLocal", "FrontDoorSpawnLocalPosition" };
            for (int i = 0; i < mbs.Length; i++)
            {
                if (mbs[i] == null) continue;
                var t = mbs[i].GetType();
                for (int p = 0; p < propNames.Length; p++)
                {
                    var pi = t.GetProperty(propNames[p], System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                    if (pi != null && pi.PropertyType == typeof(Vector2))
                    {
                        try { return (Vector2)pi.GetValue(mbs[i]); } catch { }
                    }
                }
            }
        }
        if (zoneManager != null)
            return zoneManager.GetSafeFallbackSpawnLocal(zone);
        return Vector2.zero;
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
            t.GetComponent<PotionMerchantNPC25D>() != null ||
            t.GetComponent<ArenaLeaderRebeccaNPC25D>() != null ||
            t.GetComponent<CityGuardCaptainNPC25D>() != null ||
            t.GetComponent<FollowNPC25D>() != null)
            return true;
        return t.parent != null && t.parent.GetComponent<PlayerMover25D>() != null;
    }

    private static Vector3 GetLocalToRoot(Transform t, Transform root)
    {
        if (t == root) return Vector3.zero;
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

    // ==================== ONGUI ====================
    private void OnGUI()
    {
        if (zoneManager == null || playerMover == null || GameTitleMenu25D.IsOverlayOpen) return;
        if (hud != null && hud.IsHiddenForTitle) return;

        InitStyles();
        GUI.depth = _expanded ? -310 : -120;
        Matrix4x4 prevMatrix = ResponsiveGUI25D.Begin(out float vw, out float vh);
        _lastGuiScale = ResponsiveGUI25D.LastScale;
        Rect safe = ResponsiveGUI25D.GetSafeRect(vw, vh);

        if (!_expanded)
        {
            if (hud == null || !hud.IsAnyPanelOpen)
                DrawCornerMiniMap(safe);
            else
            {
                _cornerCardRect = Rect.zero;
                CornerMiniMapBottomY = 0f;
            }
        }
        else
        {
            CornerMiniMapBottomY = 0f;
            DrawExpandedMapOverlay(vw, vh, safe);
        }

        ResponsiveGUI25D.End(prevMatrix);
    }

    private void DrawCornerMiniMap(Rect safe)
    {
        bool compact = ResponsiveGUI25D.IsCompact(safe);
        float w = compact ? 132f : 166f;
        float h = compact ? 148f : 190f;
        Rect card = new Rect(safe.xMax - w - 14f, safe.y + 56f, w, h);
        _cornerCardRect = card;
        CornerMiniMapBottomY = card.yMax;

        DrawBordered(card, _panelBg, _goldCol, 1.8f);

        // Header strip
        Rect hdrBar = new Rect(card.x + 2f, card.y + 2f, card.width - 4f, 22f);
        GUI.DrawTexture(hdrBar, _headerBg);
        GUI.Label(hdrBar, ShortZoneLabel(zoneManager.CurrentZone), _hdrStyle);

        // Crisp aspect-ratio-preserved radar viewport
        float radarH = h - 52f;
        Rect mapRect = new Rect(card.x + 6f, card.y + 26f, card.width - 12f, radarH);
        DrawMapViewport(_activeMapData, mapRect, showPlayer: true, interactivePanZoom: false);

        // Cardinal North badge ("B") pinned top-center of radar
        Rect nBadge = new Rect(mapRect.center.x - 9f, mapRect.y + 3f, 18f, 15f);
        DrawBordered(nBadge, _headerBg, _goldCol, 1f);
        GUI.Label(nBadge, "B", _tinyStyle);

        // Bottom tap hint
        Rect foot = new Rect(card.x + 6f, mapRect.yMax + 3f, card.width - 12f, 19f);
        GUI.Label(foot, MobileControls25D.IsVisible ? "Chạm mở Bản đồ" : "Bản đồ [M]", _tinyStyle);

        if (GUI.Button(card, GUIContent.none, GUIStyle.none))
        {
            ToggleExpanded(MapTab.CurrentZone);
        }
    }

    private void DrawExpandedMapOverlay(float vw, float vh, Rect safe)
    {
        // Dim scrim
        GUI.color = new Color(0.02f, 0.03f, 0.06f, 0.78f);
        GUI.DrawTexture(new Rect(0f, 0f, vw, vh), _whiteTex);
        GUI.color = Color.white;

        float margin = safe.width < 680f ? 8f : 18f;
        Rect panel = ResponsiveGUI25D.FitModal(safe, 1100f, 680f, margin);
        DrawBordered(panel, _panelBg, _goldCol, 2f);

        // Responsive Header Bar (zero overlap even on narrow mobile widths!)
        float headerH = 52f;
        Rect header = new Rect(panel.x + 2f, panel.y + 2f, panel.width - 4f, headerH);
        GUI.DrawTexture(header, _headerBg);
        GUI.DrawTexture(new Rect(header.x, header.yMax - 1f, header.width, 1f), _borderCol);

        float closeW = panel.width < 640f ? 68f : 96f;
        Rect closeBtn = new Rect(panel.xMax - closeW - 10f, panel.y + 9f, closeW, 34f);
        if (GUI.Button(closeBtn, panel.width < 640f ? "Đóng" : "Đóng [M]", _btnStyle))
        {
            CloseMap();
            return;
        }

        if (_viewingRegionPreview)
        {
            float backW = panel.width < 640f ? 88f : 138f;
            Rect backBtn = new Rect(panel.x + 10f, panel.y + 9f, backW, 34f);
            if (GUI.Button(backBtn, panel.width < 640f ? "← Thế giới" : "← Về Thế giới", _btnStyle))
            {
                _viewingRegionPreview = false;
                _viewZoom = 1f;
                _viewPanOffset = Vector2.zero;
            }
            string pTitle = ZoneTransitionManager25D.GetZoneDisplayName(_previewZone);
            GUI.Label(new Rect(backBtn.xMax + 10f, panel.y + 9f, Mathf.Max(80f, closeBtn.x - backBtn.xMax - 20f), 34f), pTitle, _titleStyle);
        }
        else
        {
            float availTabW = Mathf.Max(156f, closeBtn.x - (panel.x + 18f) - 8f);
            float tabW = Mathf.Clamp((availTabW - 8f) * 0.5f, 74f, 195f);
            Rect tab1 = new Rect(panel.x + 10f, panel.y + 9f, tabW, 34f);
            Rect tab2 = new Rect(tab1.xMax + 8f, panel.y + 9f, tabW, 34f);
            if (GUI.Button(tab1, panel.width < 620f ? "Hiện tại" : "Khu vực hiện tại", _activeTab == MapTab.CurrentZone ? _btnActiveStyle : _btnStyle))
            {
                _activeTab = MapTab.CurrentZone;
                _viewZoom = 1f;
                _viewPanOffset = Vector2.zero;
            }
            if (GUI.Button(tab2, panel.width < 620f ? $"Atlas ({WorldNodes.Length})" : $"Thế giới ({WorldNodes.Length})", _activeTab == MapTab.WorldAtlas ? _btnActiveStyle : _btnStyle))
            {
                _activeTab = MapTab.WorldAtlas;
            }
        }

        Rect body = new Rect(panel.x + 12f, panel.y + headerH + 10f, panel.width - 24f, panel.height - headerH - 22f);
        if (_viewingRegionPreview)
            DrawRegionPreviewTab(body);
        else if (_activeTab == MapTab.CurrentZone)
            DrawCurrentZoneTab(body);
        else
            DrawWorldAtlasTab(body);

        // Tap outside panel to close
        Event ev = Event.current;
        if (ev != null && ev.type == EventType.MouseDown && !panel.Contains(ev.mousePosition))
        {
            CloseMap();
            ev.Use();
        }
    }

    private void DrawCurrentZoneTab(Rect body)
    {
        bool sideBySide = body.width >= 660f;
        Rect mapRect, sideRect;
        if (sideBySide)
        {
            float sideW = Mathf.Clamp(body.width * 0.28f, 200f, 250f);
            mapRect = new Rect(body.x, body.y, body.width - sideW - 12f, body.height);
            sideRect = new Rect(mapRect.xMax + 12f, body.y, sideW, body.height);
        }
        else
        {
            float sideH = 190f;
            mapRect = new Rect(body.x, body.y, body.width, body.height - sideH - 10f);
            sideRect = new Rect(body.x, mapRect.yMax + 10f, body.width, sideH);
        }

        DrawMapViewport(_activeMapData, mapRect, showPlayer: true, interactivePanZoom: true);
        DrawZoomControls(mapRect);

        DrawBordered(sideRect, _cardBg, _borderCol, 1.4f);
        float x = sideRect.x + 12f;
        float w = sideRect.width - 24f;
        float y = sideRect.y + 10f;

        GUI.Label(new Rect(x, y, w, 24f), zoneManager.CurrentZoneLabel, _titleStyle); y += 26f;
        Vector2 lp = playerMover.transform.localPosition;
        string worldTxt = zoneManager.IsInFantasia ? "Fantasia" : "Thế giới thực";
        GUI.Label(new Rect(x, y, w, 18f), $"{worldTxt}  •  ({lp.x:F1}, {lp.y:F1})", _mutedStyle); y += 22f;

        if (_activeMapData != null)
        {
            string statsTxt = sideBySide
                ? $"Cổng: {_activeMapData.gateCount}\nNPC / Shop: {_activeMapData.npcCount}\nĐồng hành: {_activeMapData.compCount}\nQuái / Boss: {_activeMapData.enemyCount}"
                : $"Cổng: {_activeMapData.gateCount}  •  NPC: {_activeMapData.npcCount}  •  Đồng hành: {_activeMapData.compCount}  •  Quái: {_activeMapData.enemyCount}";
            float sh = sideBySide ? 76f : 22f;
            GUI.Label(new Rect(x, y, w, sh), statsTxt, _smallStyle);
            y += sh + 6f;
        }

        if (sideBySide)
        {
            GUI.Label(new Rect(x, y, w, 18f), "CHÚ GIẢI", _sectionStyle); y += 22f;
            DrawLegendRow(x, y, w, new Color(1f, 0.90f, 0.28f), "Vị trí của bạn", false); y += 20f;
            DrawLegendRow(x, y, w, new Color(0.30f, 0.92f, 1.0f), "Đồng hành", false); y += 20f;
            DrawLegendRow(x, y, w, new Color(0.28f, 0.90f, 0.54f), "NPC / Thương nhân", false); y += 20f;
            DrawLegendRow(x, y, w, new Color(0.95f, 0.30f, 0.24f), "Quái vật / Boss", false); y += 20f;
            DrawLegendRow(x, y, w, new Color(0.98f, 0.78f, 0.28f), "Cổng / Lối ra", true);
        }

        Rect atlasBtn = new Rect(x, sideRect.yMax - 44f, w, 34f);
        if (GUI.Button(atlasBtn, "Mở Bản đồ Thế giới →", _btnGoldStyle))
            _activeTab = MapTab.WorldAtlas;
    }

    private void DrawWorldAtlasTab(Rect body)
    {
        int realCount = 0, fanCount = 0;
        for (int i = 0; i < WorldNodes.Length; i++)
        {
            if (WorldNodes[i].isFantasia) fanCount++;
            else realCount++;
        }

        // Responsive filter + layout mode bar (wraps cleanly to 2 rows on narrow screens!)
        float barH = 34f;
        bool compact = body.width < 660f;
        float hintY;
        if (compact)
        {
            float fGap = 6f;
            float fw = (body.width - fGap * 2f) / 3f;
            if (GUI.Button(new Rect(body.x, body.y, fw, barH), $"Tất cả ({WorldNodes.Length})", _atlasFilter == AtlasFilter.All ? _btnActiveStyle : _btnStyle)) _atlasFilter = AtlasFilter.All;
            if (GUI.Button(new Rect(body.x + fw + fGap, body.y, fw, barH), $"Thực ({realCount})", _atlasFilter == AtlasFilter.RealWorld ? _btnActiveStyle : _btnStyle)) _atlasFilter = AtlasFilter.RealWorld;
            if (GUI.Button(new Rect(body.x + (fw + fGap) * 2f, body.y, fw, barH), $"Fantasia ({fanCount})", _atlasFilter == AtlasFilter.Fantasia ? _btnActiveStyle : _btnStyle)) _atlasFilter = AtlasFilter.Fantasia;

            float mw = (body.width - fGap) * 0.5f;
            float row2Y = body.y + barH + 6f;
            if (GUI.Button(new Rect(body.x, row2Y, mw, 30f), "Thẻ vùng", _atlasMode == AtlasLayoutMode.Cards ? _btnActiveStyle : _btnStyle)) _atlasMode = AtlasLayoutMode.Cards;
            if (GUI.Button(new Rect(body.x + mw + fGap, row2Y, mw, 30f), "Sơ đồ nối", _atlasMode == AtlasLayoutMode.Graph ? _btnActiveStyle : _btnStyle)) _atlasMode = AtlasLayoutMode.Graph;
            hintY = row2Y + 34f;
        }
        else
        {
            float fx = body.x;
            float fAllW = 108f;
            float fRealW = 124f;
            float fFanW = 114f;
            if (GUI.Button(new Rect(fx, body.y, fAllW, barH), $"Tất cả ({WorldNodes.Length})", _atlasFilter == AtlasFilter.All ? _btnActiveStyle : _btnStyle)) _atlasFilter = AtlasFilter.All;
            fx += fAllW + 6f;
            if (GUI.Button(new Rect(fx, body.y, fRealW, barH), $"Thế giới thực ({realCount})", _atlasFilter == AtlasFilter.RealWorld ? _btnActiveStyle : _btnStyle)) _atlasFilter = AtlasFilter.RealWorld;
            fx += fRealW + 6f;
            if (GUI.Button(new Rect(fx, body.y, fFanW, barH), $"Fantasia ({fanCount})", _atlasFilter == AtlasFilter.Fantasia ? _btnActiveStyle : _btnStyle)) _atlasFilter = AtlasFilter.Fantasia;

            float modeW = 96f;
            Rect mGraph = new Rect(body.xMax - modeW, body.y, modeW, barH);
            Rect mCards = new Rect(mGraph.x - modeW - 6f, body.y, modeW, barH);
            if (GUI.Button(mCards, "Thẻ vùng", _atlasMode == AtlasLayoutMode.Cards ? _btnActiveStyle : _btnStyle)) _atlasMode = AtlasLayoutMode.Cards;
            if (GUI.Button(mGraph, "Sơ đồ nối", _atlasMode == AtlasLayoutMode.Graph ? _btnActiveStyle : _btnStyle)) _atlasMode = AtlasLayoutMode.Graph;
            hintY = body.y + barH + 6f;
        }

        // Subtle helper cue
        GUI.Label(new Rect(body.x, hintY, body.width, 18f),
            "Chạm / nhấn vào bất kỳ vùng đất nào để mở xem bản đồ chi tiết & dịch chuyển.", _mutedStyle);

        Rect canvas = new Rect(body.x, hintY + 22f, body.width, body.yMax - (hintY + 22f));
        if (_atlasMode == AtlasLayoutMode.Cards)
            DrawAtlasCardGrid(canvas);
        else
            DrawAtlasNodeGraph(canvas);
    }

    private void DrawAtlasCardGrid(Rect canvas)
    {
        DrawBordered(canvas, _mapBg, _borderCol, 1.4f);

        float pad = 10f;
        float viewW = canvas.width - 18f;
        int cols = viewW >= 880f ? 4 : (viewW >= 610f ? 3 : (viewW >= 360f ? 2 : 1));
        float gap = 10f;
        float cardW = (viewW - pad * 2f - gap * (cols - 1)) / cols;
        float cardH = 88f;

        // Partition visible nodes by realm
        List<AtlasNode> realList = new List<AtlasNode>();
        List<AtlasNode> fanList = new List<AtlasNode>();
        for (int i = 0; i < WorldNodes.Length; i++)
        {
            if (_atlasFilter != AtlasFilter.Fantasia && !WorldNodes[i].isFantasia) realList.Add(WorldNodes[i]);
            if (_atlasFilter != AtlasFilter.RealWorld && WorldNodes[i].isFantasia) fanList.Add(WorldNodes[i]);
        }

        float totalH = pad;
        if (realList.Count > 0)
        {
            int rows = Mathf.CeilToInt(realList.Count / (float)cols);
            totalH += 28f + rows * cardH + Mathf.Max(0, rows - 1) * gap + 14f;
        }
        if (fanList.Count > 0)
        {
            int rows = Mathf.CeilToInt(fanList.Count / (float)cols);
            totalH += 28f + rows * cardH + Mathf.Max(0, rows - 1) * gap + pad;
        }

        _cardScroll = TouchScrollView25D.BeginScrollView(canvas, _cardScroll, new Rect(0f, 0f, viewW, Mathf.Max(canvas.height, totalH)));
        float cy = pad;
        ZoneTransitionManager25D.ActiveZone curZone = zoneManager.CurrentZone;

        if (realList.Count > 0)
        {
            GUI.Label(new Rect(pad, cy, viewW - pad * 2f, 22f), $"THẾ GIỚI THỰC ({realList.Count} khu vực)", _sectionStyle);
            cy += 28f;
            cy = DrawCardGroup(realList, pad, cy, cardW, cardH, gap, cols, curZone) + 14f;
        }
        if (fanList.Count > 0)
        {
            GUI.Label(new Rect(pad, cy, viewW - pad * 2f, 22f), $"THẾ GIỚI FANTASIA ({fanList.Count} vùng đất)", _sectionStyle);
            cy += 28f;
            DrawCardGroup(fanList, pad, cy, cardW, cardH, gap, cols, curZone);
        }

        GUI.EndScrollView();
    }

    private float DrawCardGroup(List<AtlasNode> list, float padX, float startY, float cardW, float cardH, float gap, int cols,
        ZoneTransitionManager25D.ActiveZone curZone)
    {
        for (int i = 0; i < list.Count; i++)
        {
            AtlasNode n = list[i];
            int r = i / cols;
            int c = i % cols;
            Rect cr = new Rect(padX + c * (cardW + gap), startY + r * (cardH + gap), cardW, cardH);

            bool isCur = n.zone == curZone;
            bool isLocked = ZoneTransitionManager25D.IsZoneLocked(n.zone, out _, out _);
            bool hovering = Event.current != null && cr.Contains(Event.current.mousePosition);

            Texture2D fill = isLocked ? _lockedBg : (isCur ? _cardSelBg : (hovering ? _btnBg : _cardBg));
            Texture2D border = isCur ? _goldCol : (hovering ? _cyanCol : _borderCol);
            DrawBordered(cr, fill, border, isCur ? 2f : 1.2f);

            // Color-coded biome accent bar along left edge
            Color prev = GUI.color;
            GUI.color = GetBiomeGroundColor(n.zone);
            GUI.DrawTexture(new Rect(cr.x + 2f, cr.y + 2f, 7f, cr.height - 4f), _whiteTex);
            GUI.color = prev;

            float tx = cr.x + 15f;
            float tw = cr.width - 22f;

            // Title + Status pill
            GUI.Label(new Rect(tx, cr.y + 7f, tw - 62f, 22f), n.shortName, _nodeStyle);
            string badge = isCur ? "Ở ĐÂY" : (isLocked ? "KHÓA" : "XEM >");
            Rect br = new Rect(cr.xMax - 64f, cr.y + 8f, 56f, 18f);
            DrawBordered(br, isCur ? _btnGoldBg : (isLocked ? _lockedBg : _headerBg), isCur ? _goldCol : (isLocked ? _crimsonCol : _cyanCol), 1f);
            GUI.Label(br, badge, _badgeStyle);

            // Short description (2 lines max)
            GUI.Label(new Rect(tx, cr.y + 32f, tw, 34f), n.desc, _mutedStyle);

            // Footer tag: size + neighbors count
            int links = CountNeighbors(n.zone);
            string foot = links > 0 ? $"{n.sizeTag}  •  {links} lối nối" : $"{n.sizeTag}  •  Dịch chuyển [TP]";
            GUI.Label(new Rect(tx, cr.yMax - 20f, tw, 16f), foot, _tinyStyle);

            if (GUI.Button(cr, GUIContent.none, GUIStyle.none) && !_isDraggingScroll)
            {
                OpenRegionPreview(n.zone);
            }
        }
        int totalRows = Mathf.CeilToInt(list.Count / (float)cols);
        return startY + totalRows * cardH + Mathf.Max(0, totalRows - 1) * gap;
    }

    private void DrawAtlasNodeGraph(Rect canvas)
    {
        DrawBordered(canvas, _mapBg, _borderCol, 1.4f);

        float contentW = _atlasFilter == AtlasFilter.All ? GraphCanvasW : (_atlasFilter == AtlasFilter.Fantasia ? 820f : 720f);
        float contentH = GraphCanvasH;
        // Center horizontally if viewport is wider than graph
        if (canvas.width > contentW) contentW = canvas.width - 18f;

        _graphScroll = TouchScrollView25D.BeginScrollView(canvas, _graphScroll, new Rect(0f, 0f, contentW, contentH));

        // Realm region frames
        if (_atlasFilter == AtlasFilter.All)
        {
            int realTotal = 0;
            int fanTotal = 0;
            for (int i = 0; i < WorldNodes.Length; i++)
            {
                if (WorldNodes[i].isFantasia) fanTotal++;
                else realTotal++;
            }
            Color prev = GUI.color;
            GUI.color = new Color(0.12f, 0.22f, 0.34f, 0.45f);
            GUI.DrawTexture(new Rect(18f, 16f, 476f, contentH - 32f), _whiteTex);
            GUI.color = new Color(0.24f, 0.17f, 0.12f, 0.45f);
            GUI.DrawTexture(new Rect(516f, 16f, 726f, contentH - 32f), _whiteTex);
            GUI.color = prev;
            GUI.Label(new Rect(34f, 24f, 300f, 22f), $"THẾ GIỚI THỰC ({realTotal})", _sectionStyle);
            GUI.Label(new Rect(532f, 24f, 300f, 22f), $"THẾ GIỚI FANTASIA ({fanTotal})", _sectionStyle);
        }

        // Draw edges cleanly behind nodes
        for (int i = 0; i < WorldEdges.Length; i++)
        {
            AtlasEdge e = WorldEdges[i];
            if (!TryGetNode(e.a, out AtlasNode na) || !TryGetNode(e.b, out AtlasNode nb)) continue;
            if (!NodeMatchesFilter(na) || !NodeMatchesFilter(nb)) continue;
            Vector2 pa = GraphPosForFilter(na, contentW);
            Vector2 pb = GraphPosForFilter(nb, contentW);
            Color lc = e.isPortal
                ? new Color(0.96f, 0.74f, 0.26f, 0.85f)
                : (na.isFantasia ? new Color(0.84f, 0.66f, 0.42f, 0.72f) : new Color(0.42f, 0.76f, 0.96f, 0.72f));
            DrawLine(pa, pb, e.isPortal ? 3.0f : 2.0f, lc);
        }

        ZoneTransitionManager25D.ActiveZone curZone = zoneManager.CurrentZone;
        const float nw = 128f;
        const float nh = 40f;

        for (int i = 0; i < WorldNodes.Length; i++)
        {
            AtlasNode n = WorldNodes[i];
            if (!NodeMatchesFilter(n)) continue;
            Vector2 c = GraphPosForFilter(n, contentW);
            Rect nr = new Rect(c.x - nw * 0.5f, c.y - nh * 0.5f, nw, nh);

            bool isCur = n.zone == curZone;
            bool isLocked = ZoneTransitionManager25D.IsZoneLocked(n.zone, out _, out _);
            bool hovering = Event.current != null && nr.Contains(Event.current.mousePosition);

            Texture2D fill = isLocked ? _lockedBg : (isCur ? _cardSelBg : (hovering ? _btnBg : _panelBg));
            Texture2D border = isCur ? _goldCol : (hovering ? _cyanCol : _borderCol);
            DrawBordered(nr, fill, border, isCur ? 2.4f : 1.2f);

            // Tiny biome dot stripe left
            Color prev = GUI.color;
            GUI.color = GetBiomeGroundColor(n.zone);
            GUI.DrawTexture(new Rect(nr.x + 2f, nr.y + 2f, 5f, nr.height - 4f), _whiteTex);
            GUI.color = prev;

            string lbl = isCur ? $"[O] {n.shortName}" : (isLocked ? $"[K] {n.shortName}" : n.shortName);
            GUI.Label(new Rect(nr.x + 8f, nr.y + 2f, nr.width - 12f, nr.height - 4f), lbl, _nodeStyle);

            if (GUI.Button(nr, GUIContent.none, GUIStyle.none) && !_isDraggingScroll)
            {
                OpenRegionPreview(n.zone);
            }
        }

        GUI.EndScrollView();
    }

    private Vector2 GraphPosForFilter(AtlasNode n, float contentW)
    {
        if (_atlasFilter == AtlasFilter.All) return n.graphPos;
        if (_atlasFilter == AtlasFilter.RealWorld)
        {
            float x = Mathf.Lerp(95f, contentW - 95f, Mathf.InverseLerp(80f, 440f, n.graphPos.x));
            return new Vector2(x, n.graphPos.y);
        }
        float fx = Mathf.Lerp(95f, contentW - 95f, Mathf.InverseLerp(580f, 1170f, n.graphPos.x));
        return new Vector2(fx, n.graphPos.y);
    }

    private void DrawRegionPreviewTab(Rect body)
    {
        bool isCur = zoneManager.CurrentZone == _previewZone;
        CachedMapData mapData = isCur ? _activeMapData : (_previewCache.TryGetValue(_previewZone, out var cached) ? cached : null);
        if (mapData == null)
        {
            mapData = BakePreviewForZone(_previewZone);
            _previewCache[_previewZone] = mapData;
        }

        bool sideBySide = body.width >= 680f;
        Rect mapRect, infoRect;
        if (sideBySide)
        {
            float infoW = Mathf.Clamp(body.width * 0.32f, 230f, 300f);
            mapRect = new Rect(body.x, body.y, body.width - infoW - 12f, body.height);
            infoRect = new Rect(mapRect.xMax + 12f, body.y, infoW, body.height);
        }
        else
        {
            float infoH = 228f;
            mapRect = new Rect(body.x, body.y, body.width, body.height - infoH - 10f);
            infoRect = new Rect(body.x, mapRect.yMax + 10f, body.width, infoH);
        }

        DrawMapViewport(mapData, mapRect, showPlayer: isCur, interactivePanZoom: true);
        DrawZoomControls(mapRect);

        if (mapData != null && !mapData.hasRealTerrain)
        {
            Rect notice = new Rect(mapRect.x + 12f, mapRect.yMax - 36f, Mathf.Min(360f, mapRect.width - 24f), 26f);
            DrawBordered(notice, _headerBg, _goldCol, 1f);
            GUI.Label(notice, "Sơ đồ mô phỏng — dịch chuyển để dựng địa hình thật", _tinyStyle);
        }

        // Info & Navigation Panel
        DrawBordered(infoRect, _cardBg, _borderCol, 1.4f);
        TryGetNode(_previewZone, out AtlasNode node);
        bool locked = ZoneTransitionManager25D.IsZoneLocked(_previewZone, out string lockReason, out _);

        float x = infoRect.x + 12f;
        float w = infoRect.width - 24f;
        float y = infoRect.y + 10f;

        GUI.Label(new Rect(x, y, w, 24f), ZoneTransitionManager25D.GetZoneDisplayName(_previewZone), _titleStyle); y += 26f;

        string realm = node.isFantasia ? "Fantasia" : "Thế giới thực";
        string status = isCur ? "ĐANG Ở ĐÂY" : (locked ? lockReason.ToUpperInvariant() : "MỞ SẴN");
        GUI.Label(new Rect(x, y, w, 18f), $"{realm}  •  {node.sizeTag}  •  {status}", _sectionStyle); y += 22f;

        GUI.Label(new Rect(x, y, w, sideBySide ? 54f : 36f), node.desc ?? "", _smallStyle);
        y += sideBySide ? 58f : 40f;

        // Stats strip
        string counts = mapData != null
            ? $"Cổng: {mapData.gateCount}  •  NPC: {mapData.npcCount}  •  Đ.Hành: {mapData.compCount}  •  Quái: {mapData.enemyCount}"
            : "";
        GUI.Label(new Rect(x, y, w, 20f), counts, _mutedStyle); y += 26f;

        // Clickable Neighbor Region Chips ("Vùng liền kề")
        List<ZoneTransitionManager25D.ActiveZone> neighbors = GetNeighbors(_previewZone);
        if (neighbors.Count > 0)
        {
            GUI.Label(new Rect(x, y, w, 18f), "VÙNG LIỀN KỀ (chạm để xem)", _sectionStyle); y += 22f;
            float cx = x;
            float chipH = 28f;
            float chipGap = 6f;
            for (int i = 0; i < neighbors.Count; i++)
            {
                if (y + chipH > infoRect.yMax - 54f) break;
                string label = ShortZoneLabel(neighbors[i]);
                float chipW = Mathf.Min(w, Mathf.Max(82f, label.Length * 7.8f + 18f));
                if (cx + chipW > x + w)
                {
                    cx = x;
                    y += chipH + chipGap;
                    if (y + chipH > infoRect.yMax - 54f) break;
                }
                if (GUI.Button(new Rect(cx, y, chipW, chipH), label, _btnStyle))
                {
                    OpenRegionPreview(neighbors[i]);
                    return;
                }
                cx += chipW + chipGap;
            }
        }

        // Primary Teleport Action Button pinned to bottom
        Rect tpRect = new Rect(x, infoRect.yMax - 44f, w, 34f);
        if (isCur)
        {
            bool prevEn = GUI.enabled;
            GUI.enabled = false;
            GUI.Button(tpRect, "Bạn đang ở khu vực này", _btnStyle);
            GUI.enabled = prevEn;
        }
        else if (locked)
        {
            bool prevEn = GUI.enabled;
            GUI.enabled = false;
            GUI.Button(tpRect, $"Khóa: {lockReason}", _btnStyle);
            GUI.enabled = prevEn;
        }
        else
        {
            if (GUI.Button(tpRect, "Dịch chuyển tới vùng này", _btnGoldStyle))
            {
                Vector2 dest = GetTeleportArrivalLocal(_previewZone);
                string destName = ZoneTransitionManager25D.GetZoneDisplayName(_previewZone);
                CloseMap();
                zoneManager.TeleportTo(_previewZone, dest, PlayerSpriteAnimator25D.FacingDirection.SE, destName);
            }
        }
    }

    private void DrawZoomControls(Rect mapRect)
    {
        Rect bar = new Rect(mapRect.xMax - 122f, mapRect.y + 8f, 114f, 30f);
        DrawBordered(bar, _panelBg, _borderCol, 1f);
        if (GUI.Button(new Rect(bar.x + 3f, bar.y + 3f, 30f, 24f), "−", _btnStyle))
        {
            _viewZoom = Mathf.Max(1f, _viewZoom - 0.5f);
            if (_viewZoom <= 1.01f) _viewPanOffset = Vector2.zero;
        }
        GUI.Label(new Rect(bar.x + 34f, bar.y + 3f, 44f, 24f), $"{_viewZoom:0.#}×", _tinyStyle);
        if (GUI.Button(new Rect(bar.x + 80f, bar.y + 3f, 30f, 24f), "+", _btnStyle))
        {
            _viewZoom = Mathf.Min(3f, _viewZoom + 0.5f);
        }
    }

    private void DrawMapViewport(CachedMapData data, Rect mapRect, bool showPlayer, bool interactivePanZoom, CachedMapData customData = null)
    {
        CachedMapData d = customData ?? data;
        DrawBordered(mapRect, _mapBg, _borderCol, 1.2f);
        if (d == null || d.tex == null) return;

        // Handle drag pan when zoomed in
        if (interactivePanZoom && _viewZoom > 1.01f)
        {
            Event ev = Event.current;
            if (ev != null)
            {
                if (ev.type == EventType.MouseDown && mapRect.Contains(ev.mousePosition))
                {
                    _isDraggingView = true;
                    _lastViewMousePos = ev.mousePosition;
                }
                else if (ev.type == EventType.MouseDrag && _isDraggingView)
                {
                    _viewPanOffset += (ev.mousePosition - _lastViewMousePos);
                    _lastViewMousePos = ev.mousePosition;
                    ev.Use();
                }
                else if (ev.type == EventType.MouseUp)
                {
                    _isDraggingView = false;
                }
            }
        }

        // Preserve REAL map aspect ratio (never stretch/squash streets!)
        Rect inner = new Rect(mapRect.x + 4f, mapRect.y + 4f, mapRect.width - 8f, mapRect.height - 8f);
        float mapAspect = Mathf.Max(0.25f, d.bounds.width / Mathf.Max(0.1f, d.bounds.height));
        float viewAspect = inner.width / Mathf.Max(1f, inner.height);
        float fitW, fitH;
        if (mapAspect > viewAspect)
        {
            fitW = inner.width;
            fitH = fitW / mapAspect;
        }
        else
        {
            fitH = inner.height;
            fitW = fitH * mapAspect;
        }

        float z = interactivePanZoom ? _viewZoom : 1f;
        float drawW = fitW * z;
        float drawH = fitH * z;
        float maxPanX = Mathf.Max(0f, (drawW - inner.width) * 0.5f + 24f);
        float maxPanY = Mathf.Max(0f, (drawH - inner.height) * 0.5f + 24f);
        if (interactivePanZoom)
        {
            _viewPanOffset.x = Mathf.Clamp(_viewPanOffset.x, -maxPanX, maxPanX);
            _viewPanOffset.y = Mathf.Clamp(_viewPanOffset.y, -maxPanY, maxPanY);
        }
        Vector2 pan = interactivePanZoom ? _viewPanOffset : Vector2.zero;
        Rect drawRect = new Rect(
            inner.center.x - drawW * 0.5f + pan.x,
            inner.center.y - drawH * 0.5f + pan.y,
            drawW, drawH);

        GUI.BeginGroup(inner);
        Rect localDraw = new Rect(drawRect.x - inner.x, drawRect.y - inner.y, drawRect.width, drawRect.height);
        GUI.DrawTexture(localDraw, d.tex, ScaleMode.StretchToFill);

        // Draw entity dots
        Color prev = GUI.color;
        float dotScale = inner.width > 260f ? 1.45f : 0.95f;
        for (int i = 0; i < d.dots.Count; i++)
        {
            EntityDot dot = d.dots[i];
            Vector2 sp = LocalToRect(dot.localPos, d.bounds, localDraw);
            float sz = dot.radius * 2f * dotScale;
            GUI.color = dot.color;
            GUI.DrawTexture(new Rect(sp.x - sz * 0.5f, sp.y - sz * 0.5f, sz, sz), dot.isDiamond ? _diamondTex : _circleTex);
            if (dot.isBoss)
            {
                float ring = sz + 4f * dotScale;
                GUI.color = new Color(1f, 0.90f, 0.35f, 0.90f);
                GUI.DrawTexture(new Rect(sp.x - ring * 0.5f, sp.y - ring * 0.5f, ring, ring), _diamondTex);
                GUI.color = dot.color;
                GUI.DrawTexture(new Rect(sp.x - sz * 0.5f, sp.y - sz * 0.5f, sz, sz), _circleTex);
            }
        }

        // Pulsing Player Arrow reflecting real facing direction
        if (showPlayer && playerMover != null)
        {
            Vector2 pSp = LocalToRect(playerMover.transform.localPosition, d.bounds, localDraw);
            float pulse = 1f + 0.22f * Mathf.Sin(Time.unscaledTime * 5f);
            float halo = 13f * dotScale * pulse;
            GUI.color = new Color(1f, 0.88f, 0.22f, 0.34f);
            GUI.DrawTexture(new Rect(pSp.x - halo * 0.5f, pSp.y - halo * 0.5f, halo, halo), _circleTex);

            PlayerSpriteAnimator25D.FacingDirection fd = playerAnimator != null ? playerAnimator.CurrentFacing : PlayerSpriteAnimator25D.FacingDirection.SE;
            Texture2D arrowTex = GetArrowTexForFacing(fd);
            float aSz = 11f * dotScale;
            GUI.color = new Color(0.08f, 0.08f, 0.12f, 1f);
            GUI.DrawTexture(new Rect(pSp.x - (aSz + 3f) * 0.5f, pSp.y - (aSz + 3f) * 0.5f, aSz + 3f, aSz + 3f), arrowTex);
            GUI.color = new Color(1f, 0.92f, 0.28f, 1f);
            GUI.DrawTexture(new Rect(pSp.x - aSz * 0.5f, pSp.y - aSz * 0.5f, aSz, aSz), arrowTex);
        }

        GUI.color = prev;
        GUI.EndGroup();
    }

    private void HandleDragScroll(Rect area, ref Vector2 scroll, float contentH)
    {
        Event ev = Event.current;
        if (ev == null) return;
        if (ev.type == EventType.MouseDown && area.Contains(ev.mousePosition))
        {
            _isDraggingScroll = false;
            _lastDragMousePos = ev.mousePosition;
        }
        else if (ev.type == EventType.MouseDrag && area.Contains(ev.mousePosition))
        {
            Vector2 delta = ev.mousePosition - _lastDragMousePos;
            if (delta.magnitude > 4f) _isDraggingScroll = true;
            if (_isDraggingScroll)
            {
                scroll -= delta;
                scroll.y = Mathf.Clamp(scroll.y, 0f, Mathf.Max(0f, contentH - area.height));
                _lastDragMousePos = ev.mousePosition;
                ev.Use();
            }
        }
        else if (ev.type == EventType.MouseUp)
        {
            _isDraggingScroll = false;
        }
    }

    private static float FacingToAngleDeg(PlayerSpriteAnimator25D.FacingDirection facing)
    {
        // Arrow texture points UP (0 deg = North)
        switch (facing)
        {
            case PlayerSpriteAnimator25D.FacingDirection.NE: return 45f;
            case PlayerSpriteAnimator25D.FacingDirection.SE: return 135f;
            case PlayerSpriteAnimator25D.FacingDirection.SW: return 225f;
            case PlayerSpriteAnimator25D.FacingDirection.NW: return 315f;
            default: return 135f;
        }
    }

    private static Vector2 LocalToRect(Vector2 localPos, Rect bounds, Rect r)
    {
        float u = Mathf.Clamp01((localPos.x - bounds.x) / Mathf.Max(0.01f, bounds.width));
        float v = Mathf.Clamp01((localPos.y - bounds.y) / Mathf.Max(0.01f, bounds.height));
        return new Vector2(r.x + u * r.width, r.yMax - v * r.height);
    }

    private void DrawLegendRow(float x, float y, float w, Color c, string text, bool diamond)
    {
        Color prev = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(new Rect(x, y + 4f, 11f, 11f), diamond ? _diamondTex : _circleTex);
        GUI.color = prev;
        GUI.Label(new Rect(x + 18f, y, w - 18f, 20f), text, _smallStyle);
    }

    private static List<ZoneTransitionManager25D.ActiveZone> GetNeighbors(ZoneTransitionManager25D.ActiveZone zone)
    {
        List<ZoneTransitionManager25D.ActiveZone> list = new List<ZoneTransitionManager25D.ActiveZone>(6);
        for (int i = 0; i < WorldEdges.Length; i++)
        {
            if (WorldEdges[i].a == zone && !list.Contains(WorldEdges[i].b)) list.Add(WorldEdges[i].b);
            else if (WorldEdges[i].b == zone && !list.Contains(WorldEdges[i].a)) list.Add(WorldEdges[i].a);
        }
        return list;
    }

    private static int CountNeighbors(ZoneTransitionManager25D.ActiveZone zone)
    {
        int n = 0;
        for (int i = 0; i < WorldEdges.Length; i++)
            if (WorldEdges[i].a == zone || WorldEdges[i].b == zone) n++;
        return n;
    }

    private bool NodeMatchesFilter(AtlasNode n)
    {
        if (_atlasFilter == AtlasFilter.RealWorld) return !n.isFantasia;
        if (_atlasFilter == AtlasFilter.Fantasia) return n.isFantasia;
        return true;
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

    // ==================== BIOME PALETTE ====================
    private static Color GetBiomeBaseBg(ZoneTransitionManager25D.ActiveZone z)
    {
        switch (z)
        {
            case ZoneTransitionManager25D.ActiveZone.FantasiaDemonRealm: return new Color(0.14f, 0.08f, 0.10f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaDragonCave: return new Color(0.16f, 0.07f, 0.05f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaSkeletonRealm:
            case ZoneTransitionManager25D.ActiveZone.FantasiaSkeletonCastle: return new Color(0.10f, 0.14f, 0.16f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaIceForest:
            case ZoneTransitionManager25D.ActiveZone.FantasiaIceCity: return new Color(0.14f, 0.20f, 0.28f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaBrutalCity: return new Color(0.14f, 0.15f, 0.18f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaBeach: return new Color(0.10f, 0.36f, 0.58f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaChina: return new Color(0.18f, 0.14f, 0.10f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaDesert:
            case ZoneTransitionManager25D.ActiveZone.FantasiaPyramidInterior: return new Color(0.28f, 0.20f, 0.10f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaAmazon:
            case ZoneTransitionManager25D.ActiveZone.FantasiaAmazonPyramid: return new Color(0.06f, 0.16f, 0.10f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaMinotaurCave: return new Color(0.08f, 0.10f, 0.12f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaReserveVault: return new Color(0.10f, 0.12f, 0.22f, 1f);
            case ZoneTransitionManager25D.ActiveZone.NightclubInterior: return new Color(0.10f, 0.06f, 0.18f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaCave: return new Color(0.08f, 0.12f, 0.19f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaCaveFloor2: return new Color(0.06f, 0.08f, 0.18f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaJapan:
            case ZoneTransitionManager25D.ActiveZone.FantasiaJapanCastle:
            case ZoneTransitionManager25D.ActiveZone.FantasiaMikoShrine:
            case ZoneTransitionManager25D.ActiveZone.FantasiaMikoHall: return new Color(0.24f, 0.18f, 0.22f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaNinjaVillage:
            case ZoneTransitionManager25D.ActiveZone.FantasiaNinjaCastle: return new Color(0.10f, 0.16f, 0.14f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaVanXuanPalace: return new Color(0.24f, 0.10f, 0.10f, 1f);
            default: return new Color(0.08f, 0.11f, 0.15f, 1f);
        }
    }

    private static Color GetBiomeGroundColor(ZoneTransitionManager25D.ActiveZone z)
    {
        switch (z)
        {
            case ZoneTransitionManager25D.ActiveZone.FantasiaJapan:
            case ZoneTransitionManager25D.ActiveZone.FantasiaMikoShrine: return new Color(0.86f, 0.62f, 0.72f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaJapanCastle: return new Color(0.72f, 0.48f, 0.36f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaMikoHall: return new Color(0.82f, 0.66f, 0.46f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaNinjaCastle: return new Color(0.42f, 0.36f, 0.32f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaVanXuanPalace: return new Color(0.76f, 0.44f, 0.30f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaDemonRealm: return new Color(0.42f, 0.22f, 0.26f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaDragonCave: return new Color(0.56f, 0.22f, 0.16f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaSkeletonRealm: return new Color(0.32f, 0.42f, 0.44f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaSkeletonCastle: return new Color(0.26f, 0.30f, 0.38f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaIceForest:
            case ZoneTransitionManager25D.ActiveZone.FantasiaIceCity: return new Color(0.76f, 0.88f, 0.96f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaBrutalCity: return new Color(0.54f, 0.56f, 0.60f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaBeach: return new Color(0.92f, 0.82f, 0.46f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaDesert: return new Color(0.92f, 0.74f, 0.36f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaPyramidInterior: return new Color(0.84f, 0.66f, 0.30f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaAmazon: return new Color(0.24f, 0.54f, 0.26f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaAmazonPyramid: return new Color(0.32f, 0.44f, 0.28f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaMinotaurCave: return new Color(0.32f, 0.28f, 0.26f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaGarden: return new Color(0.42f, 0.72f, 0.34f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaGrandPlains: return new Color(0.46f, 0.76f, 0.34f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaCentaurVillage: return new Color(0.44f, 0.68f, 0.32f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaChina: return new Color(0.38f, 0.60f, 0.32f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaVanXuan: return new Color(0.88f, 0.48f, 0.56f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaReserveVault: return new Color(0.70f, 0.76f, 0.90f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaNinjaVillage: return new Color(0.24f, 0.42f, 0.34f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaCave: return new Color(0.24f, 0.38f, 0.56f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaCaveFloor2: return new Color(0.18f, 0.24f, 0.48f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaCity:
            case ZoneTransitionManager25D.ActiveZone.FantasiaArena: return new Color(0.76f, 0.68f, 0.48f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaPrison: return new Color(0.40f, 0.42f, 0.46f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaPrisonB1: return new Color(0.32f, 0.38f, 0.48f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaPrisonB2: return new Color(0.48f, 0.38f, 0.30f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaPrisonB3: return new Color(0.26f, 0.40f, 0.36f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaPrisonB4: return new Color(0.46f, 0.28f, 0.28f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaPrisonB5: return new Color(0.34f, 0.26f, 0.48f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaCastle:
            case ZoneTransitionManager25D.ActiveZone.FantasiaArenaKeep:
            case ZoneTransitionManager25D.ActiveZone.FantasiaArenaBasement:
            case ZoneTransitionManager25D.ActiveZone.FantasiaHouse: return new Color(0.58f, 0.46f, 0.34f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaForest:
            case ZoneTransitionManager25D.ActiveZone.Park: return new Color(0.30f, 0.60f, 0.32f, 1f);
            case ZoneTransitionManager25D.ActiveZone.NightclubInterior: return new Color(0.54f, 0.24f, 0.78f, 1f);
            case ZoneTransitionManager25D.ActiveZone.GoldShop: return new Color(0.92f, 0.74f, 0.28f, 1f);
            case ZoneTransitionManager25D.ActiveZone.HospitalInterior:
            case ZoneTransitionManager25D.ActiveZone.HospitalFloor2: return new Color(0.78f, 0.88f, 0.94f, 1f);
            default: return new Color(0.40f, 0.52f, 0.66f, 1f);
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
            case ZoneTransitionManager25D.ActiveZone.FantasiaBrutalCity: return new Color(0.30f, 0.32f, 0.35f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaBeach: return new Color(0.76f, 0.62f, 0.42f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaChina: return new Color(0.84f, 0.78f, 0.62f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaDesert: return new Color(0.82f, 0.68f, 0.44f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaAmazon: return new Color(0.62f, 0.50f, 0.32f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaMinotaurCave: return new Color(0.56f, 0.50f, 0.44f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaGarden: return new Color(0.84f, 0.74f, 0.52f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaGrandPlains: return new Color(0.82f, 0.72f, 0.50f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaCentaurVillage: return new Color(0.76f, 0.60f, 0.38f, 1f);
            default: return new Color(0.72f, 0.68f, 0.58f, 1f);
        }
    }

    private static Color GetBiomeWaterColor(ZoneTransitionManager25D.ActiveZone z)
    {
        switch (z)
        {
            case ZoneTransitionManager25D.ActiveZone.FantasiaDemonRealm:
            case ZoneTransitionManager25D.ActiveZone.FantasiaDragonCave: return new Color(0.92f, 0.34f, 0.14f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaAmazon: return new Color(0.14f, 0.60f, 0.62f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaMinotaurCave: return new Color(0.16f, 0.36f, 0.44f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaBeach: return new Color(0.18f, 0.76f, 0.86f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaGarden: return new Color(0.24f, 0.72f, 0.76f, 1f);
            default: return new Color(0.24f, 0.58f, 0.82f, 1f);
        }
    }

    private static Color GetBiomeTreeColor(ZoneTransitionManager25D.ActiveZone z)
    {
        switch (z)
        {
            case ZoneTransitionManager25D.ActiveZone.FantasiaJapan:
            case ZoneTransitionManager25D.ActiveZone.FantasiaMikoShrine: return new Color(0.92f, 0.48f, 0.62f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaDemonRealm: return new Color(0.66f, 0.18f, 0.24f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaIceForest:
            case ZoneTransitionManager25D.ActiveZone.FantasiaIceCity: return new Color(0.92f, 0.96f, 1.0f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaChina: return new Color(0.92f, 0.72f, 0.18f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaAmazon: return new Color(0.12f, 0.36f, 0.16f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaGarden: return new Color(0.22f, 0.54f, 0.22f, 1f);
            default: return new Color(0.18f, 0.40f, 0.20f, 1f);
        }
    }

    private static Color GetBiomeStructureColor(ZoneTransitionManager25D.ActiveZone z)
    {
        switch (z)
        {
            case ZoneTransitionManager25D.ActiveZone.FantasiaJapan:
            case ZoneTransitionManager25D.ActiveZone.FantasiaMikoShrine: return new Color(0.84f, 0.26f, 0.22f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaAmazon: return new Color(0.62f, 0.68f, 0.50f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaChina: return new Color(0.84f, 0.24f, 0.18f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaDesert: return new Color(0.92f, 0.74f, 0.28f, 1f);
            case ZoneTransitionManager25D.ActiveZone.FantasiaGarden: return new Color(0.76f, 0.56f, 0.30f, 1f);
            default: return new Color(0.86f, 0.68f, 0.42f, 1f);
        }
    }

    // ==================== HELPERS & STYLES ====================
    private void DrawLine(Vector2 a, Vector2 b, float thickness, Color color)
    {
        // Axis-aligned orthogonal elbow connectors using pure GUI.DrawTexture:
        // completely immune to Unity IMGUI GUIUtility.RotateAroundPivot bugs under ResponsiveGUI25D scaling on mobile!
        Color prevC = GUI.color;
        GUI.color = color;
        float half = thickness * 0.5f;
        float dx = Mathf.Abs(b.x - a.x);
        float dy = Mathf.Abs(b.y - a.y);

        if (dy < 1.5f)
        {
            GUI.DrawTexture(new Rect(Mathf.Min(a.x, b.x), a.y - half, dx, thickness), _whiteTex);
        }
        else if (dx < 1.5f)
        {
            GUI.DrawTexture(new Rect(a.x - half, Mathf.Min(a.y, b.y), thickness, dy), _whiteTex);
        }
        else if (dx >= dy)
        {
            float midX = (a.x + b.x) * 0.5f;
            GUI.DrawTexture(new Rect(Mathf.Min(a.x, midX) - half, a.y - half, Mathf.Abs(midX - a.x) + thickness, thickness), _whiteTex);
            GUI.DrawTexture(new Rect(midX - half, Mathf.Min(a.y, b.y) - half, thickness, dy + thickness), _whiteTex);
            GUI.DrawTexture(new Rect(Mathf.Min(midX, b.x) - half, b.y - half, Mathf.Abs(b.x - midX) + thickness, thickness), _whiteTex);
        }
        else
        {
            float midY = (a.y + b.y) * 0.5f;
            GUI.DrawTexture(new Rect(a.x - half, Mathf.Min(a.y, midY) - half, thickness, Mathf.Abs(midY - a.y) + thickness), _whiteTex);
            GUI.DrawTexture(new Rect(Mathf.Min(a.x, b.x) - half, midY - half, dx + thickness, thickness), _whiteTex);
            GUI.DrawTexture(new Rect(b.x - half, Mathf.Min(midY, b.y) - half, thickness, Mathf.Abs(b.y - midY) + thickness), _whiteTex);
        }
        GUI.color = prevC;
    }

    private Texture2D GetArrowTexForFacing(PlayerSpriteAnimator25D.FacingDirection facing)
    {
        switch (facing)
        {
            case PlayerSpriteAnimator25D.FacingDirection.NE: return _arrowTexNE != null ? _arrowTexNE : _arrowTex;
            case PlayerSpriteAnimator25D.FacingDirection.SW: return _arrowTexSW != null ? _arrowTexSW : _arrowTex;
            case PlayerSpriteAnimator25D.FacingDirection.NW: return _arrowTexNW != null ? _arrowTexNW : _arrowTex;
            default: return _arrowTexSE != null ? _arrowTexSE : _arrowTex;
        }
    }

    private void DrawBordered(Rect r, Texture2D fill, Texture2D border, float b)
    {
        GUI.DrawTexture(r, border);
        GUI.DrawTexture(new Rect(r.x + b, r.y + b, r.width - b * 2f, r.height - b * 2f), fill);
    }

    private void BuildTextures()
    {
        _panelBg = MakeTex(new Color(0.08f, 0.10f, 0.15f, 0.96f));
        _headerBg = MakeTex(new Color(0.12f, 0.15f, 0.22f, 1f));
        _cardBg = MakeTex(new Color(0.12f, 0.15f, 0.21f, 0.98f));
        _cardSelBg = MakeTex(new Color(0.32f, 0.26f, 0.13f, 1f));
        _mapBg = MakeTex(new Color(0.06f, 0.08f, 0.12f, 0.98f));
        _borderCol = MakeTex(new Color(0.30f, 0.35f, 0.44f, 1f));
        _goldCol = MakeTex(new Color(0.92f, 0.74f, 0.34f, 1f));
        _cyanCol = MakeTex(new Color(0.38f, 0.86f, 0.98f, 1f));
        _emeraldCol = MakeTex(new Color(0.28f, 0.82f, 0.52f, 1f));
        _crimsonCol = MakeTex(new Color(0.88f, 0.32f, 0.34f, 1f));
        _btnBg = MakeTex(new Color(0.20f, 0.25f, 0.35f, 1f));
        _btnActiveBg = MakeTex(new Color(0.36f, 0.30f, 0.15f, 1f));
        _btnGoldBg = MakeTex(new Color(0.85f, 0.65f, 0.22f, 1f));
        _lockedBg = MakeTex(new Color(0.26f, 0.13f, 0.15f, 0.98f));
        _whiteTex = MakeTex(Color.white);
        _circleTex = MakeShapeTex(28, diamond: false);
        _diamondTex = MakeShapeTex(28, diamond: true);
        _arrowTex = MakeArrowTex(28);
        _arrowTexNE = MakeRotatedArrowTex(28, 45f);
        _arrowTexSE = MakeRotatedArrowTex(28, 135f);
        _arrowTexSW = MakeRotatedArrowTex(28, 225f);
        _arrowTexNW = MakeRotatedArrowTex(28, 315f);
    }

    private void InitStyles()
    {
        if (_hdrStyle != null) return;
        _hdrStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 11,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = false,
            normal = { textColor = new Color(0.98f, 0.84f, 0.44f) }
        };
        _smallStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            wordWrap = true,
            normal = { textColor = new Color(0.92f, 0.94f, 0.97f) }
        };
        _mutedStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 11,
            wordWrap = true,
            normal = { textColor = new Color(0.70f, 0.76f, 0.84f) }
        };
        _tinyStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 10,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = false,
            normal = { textColor = new Color(0.78f, 0.84f, 0.92f) }
        };
        _badgeStyle = new GUIStyle(_tinyStyle)
        {
            fontSize = 9,
            fontStyle = FontStyle.Bold,
            normal = { textColor = Color.white }
        };
        _titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 15,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft,
            wordWrap = false,
            normal = { textColor = new Color(0.98f, 0.84f, 0.44f) }
        };
        _sectionStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 11,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft,
            normal = { textColor = new Color(0.46f, 0.88f, 1.0f) }
        };
        _btnStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 12,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = Color.white, background = _btnBg },
            hover = { textColor = new Color(1f, 0.92f, 0.65f), background = _btnActiveBg },
            active = { textColor = Color.white, background = _btnActiveBg }
        };
        _btnActiveStyle = new GUIStyle(_btnStyle)
        {
            normal = { textColor = new Color(1f, 0.90f, 0.56f), background = _btnActiveBg }
        };
        _btnGoldStyle = new GUIStyle(_btnStyle)
        {
            normal = { textColor = new Color(0.08f, 0.09f, 0.12f), background = _btnGoldBg },
            hover = { textColor = Color.black, background = _goldCol },
            active = { textColor = Color.black, background = _goldCol }
        };
        _nodeStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 11,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft,
            wordWrap = false,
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

    private static Texture2D MakeRotatedArrowTex(int sz, float cwAngleDeg)
    {
        // Pre-rotates the crisp chevron arrow at startup so minimap never relies on GUIUtility.RotateAroundPivot on mobile!
        float rad = cwAngleDeg * Mathf.Deg2Rad;
        float c = Mathf.Cos(rad);
        float s = Mathf.Sin(rad);
        Texture2D t = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp;
        float half = (sz - 1) * 0.5f;
        for (int y = 0; y < sz; y++)
        {
            // Screen-space top-left Y down: y=sz-1 is top (-1), y=0 is bottom (+1)
            float sy = (half - y) / half;
            for (int x = 0; x < sz; x++)
            {
                float sx = (x - half) / half;
                // Inverse rotate by cwAngleDeg to sample canonical UP-pointing chevron (tip at ly=-1)
                float lx = sx * c + sy * s;
                float ly = -sx * s + sy * c;
                float u = Mathf.Abs(lx);
                float v = (1f - ly) * 0.5f; // 0 = bottom, 1 = tip (top)
                bool inside = u <= (1f - v) * 0.85f && v >= 0.12f && !(v < 0.32f && u < (0.32f - v) * 1.4f);
                t.SetPixel(x, y, inside ? Color.white : Color.clear);
            }
        }
        t.Apply();
        return t;
    }

    private static Texture2D MakeArrowTex(int sz)
    {
        Texture2D t = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        for (int y = 0; y < sz; y++)
        {
            float v = (sz - 1 - y) / (float)(sz - 1); // 0 = bottom, 1 = tip (top)
            for (int x = 0; x < sz; x++)
            {
                float u = Mathf.Abs(x - (sz - 1) * 0.5f) / ((sz - 1) * 0.5f);
                // Crisp chevron arrow pointing UP
                bool inside = u <= (1f - v) * 0.85f && v >= 0.10f && !(v < 0.30f && u < (0.30f - v) * 1.4f);
                t.SetPixel(x, y, inside ? Color.white : Color.clear);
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
