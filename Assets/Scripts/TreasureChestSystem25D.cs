using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Universal one-time-only Treasure Chest reward & persistence manager across ALL maps in the game.
/// - Automatically discovers every chest SpriteRenderer in the active zone root (baked scene objects
///   and procedurally built maps including multi-floor pyramids, castles, caves, house, and bike shop).
/// - Every chest grants balanced, map-themed rewards (Gold or VNĐ, EXP, Potions, and real Equipment
///   with icons from EquipmentCatalog25D).
/// - Each chest can be opened strictly ONCE per game/save slot, tracked by stable ID
///   ("<zoneRootName>/<chestObjectName>"), and persisted inside GameSaveSystem25D.SaveSlotData.
/// - Shows a subtle pulsing golden sparkle on unopened chests and dims opened chests visually.
/// </summary>
[DisallowMultipleComponent]
public class TreasureChestSystem25D : MonoBehaviour
{
    public struct ChestReward
    {
        public bool isModernMoney;
        public int money;
        public int gold;
        public int exp;
        public string itemId;
        public string itemFallbackName;
        public int itemQty;
        public string promptLabel;
    }

    private static TreasureChestSystem25D _instance;
    private static readonly HashSet<string> _openedChests = new HashSet<string>();
    private static Sprite _sparkleSprite;

    public static TreasureChestSystem25D Instance => _instance;
    public static int OpenedCount => _openedChests.Count;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        _instance = null;
        _openedChests.Clear();
        _sparkleSprite = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void BootstrapAfterLoad()
    {
        EnsureInstance();
    }

    public static TreasureChestSystem25D EnsureInstance()
    {
        if (_instance != null) return _instance;
        _instance = FindAnyObjectByType<TreasureChestSystem25D>(FindObjectsInactive.Include);
        if (_instance != null) return _instance;

        GameObject go = new GameObject("TreasureChestSystem");
        DontDestroyOnLoad(go);
        _instance = go.AddComponent<TreasureChestSystem25D>();
        return _instance;
    }

    public static bool IsOpened(string chestId)
    {
        return !string.IsNullOrEmpty(chestId) && _openedChests.Contains(chestId);
    }

    public static void MarkOpened(string chestId)
    {
        if (!string.IsNullOrEmpty(chestId))
            _openedChests.Add(chestId);
    }

    public static List<string> ExportOpenedList()
    {
        return new List<string>(_openedChests);
    }

    public static void ImportOpenedList(List<string> savedIds)
    {
        _openedChests.Clear();
        if (savedIds != null)
        {
            for (int i = 0; i < savedIds.Count; i++)
            {
                if (!string.IsNullOrEmpty(savedIds[i]))
                    _openedChests.Add(savedIds[i]);
            }
        }
        RefreshAllLoadedChests();
    }

    public static void ResetForNewGame()
    {
        _openedChests.Clear();
        RefreshAllLoadedChests();
    }

    private static void RefreshAllLoadedChests()
    {
        ChestInteractable25D[] all = FindObjectsByType<ChestInteractable25D>(FindObjectsInactive.Include);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null) all[i].RefreshVisual();
        }
    }

    private ZoneTransitionManager25D _zm;
    private PlayerMover25D _player;
    private PlayerInventoryStatus25D _inventory;
    private GameHUD25D _hud;
    private Transform _lastActiveRoot;
    private int _lastChildCount = -1;
    private float _nextScanTime;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable()
    {
        ResolveRefs();
        if (_zm != null) _zm.OnZoneEntered += HandleZoneEntered;
    }

    private void OnDisable()
    {
        if (_zm != null) _zm.OnZoneEntered -= HandleZoneEntered;
    }

    private void ResolveRefs()
    {
        if (_zm == null)
        {
            _zm = FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
            if (_zm != null)
            {
                _zm.OnZoneEntered -= HandleZoneEntered;
                _zm.OnZoneEntered += HandleZoneEntered;
            }
        }
        if (_player == null) _player = FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        if (_inventory == null) _inventory = FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        if (_hud == null) _hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
    }

    private void HandleZoneEntered(ZoneTransitionManager25D.ActiveZone zone)
    {
        _lastActiveRoot = null;
        _lastChildCount = -1;
        _nextScanTime = Time.unscaledTime + 0.05f;
    }

    private void Update()
    {
        if (Time.unscaledTime < _nextScanTime) return;
        _nextScanTime = Time.unscaledTime + 0.45f;

        ResolveRefs();
        if (_zm == null) return;

        Transform activeRoot = GetCurrentActiveZoneRoot();
        if (activeRoot == null) return;

        int childCount = CountDirectChildren(activeRoot);
        if (activeRoot == _lastActiveRoot && childCount == _lastChildCount) return;
        _lastActiveRoot = activeRoot;
        _lastChildCount = childCount;

        ScanRootForChests(activeRoot);
    }

    private static int CountDirectChildren(Transform root)
    {
        int total = root.childCount;
        for (int i = 0; i < root.childCount; i++)
            total += root.GetChild(i).childCount;
        return total;
    }

    private Transform GetCurrentActiveZoneRoot()
    {
        if (_player != null && _player.transform.parent != null)
            return _player.transform.parent;
        return null;
    }

    private void ScanRootForChests(Transform root)
    {
        if (root == null) return;
        SpriteRenderer[] renderers = root.GetComponentsInChildren<SpriteRenderer>(true);
        string rootName = root.name;

        for (int i = 0; i < renderers.Length; i++)
        {
            SpriteRenderer sr = renderers[i];
            if (sr == null || sr.sprite == null) continue;
            string goName = sr.gameObject.name;
            if (!IsChestObjectName(goName)) continue;

            // Avoid double-tagging UI/sparkle helpers
            if (goName.IndexOf("Sparkle", StringComparison.OrdinalIgnoreCase) >= 0) continue;

            string chestId = $"{rootName}/{goName}";
            ChestInteractable25D interact = sr.GetComponent<ChestInteractable25D>();
            if (interact == null)
                interact = sr.gameObject.AddComponent<ChestInteractable25D>();

            interact.Configure(chestId, BuildReward(rootName, goName), sr, _player, _inventory, _hud);
        }
    }

    public static bool IsChestObjectName(string name)
    {
        if (string.IsNullOrEmpty(name)) return false;
        return name.IndexOf("Chest", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    public static Sprite GetSparkleSprite()
    {
        if (_sparkleSprite != null) return _sparkleSprite;
        const int sz = 16;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        Color clear = new Color(0, 0, 0, 0);
        float c = (sz - 1) * 0.5f;
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float dx = Mathf.Abs(x - c) / c;
                float dy = Mathf.Abs(y - c) / c;
                float star = Mathf.Min(dx, dy) * 2.2f + Mathf.Max(dx, dy);
                float a = Mathf.Clamp01(1.15f - star);
                a = a * a;
                tex.SetPixel(x, y, a > 0.02f ? new Color(1f, 0.90f, 0.42f, a) : clear);
            }
        }
        tex.Apply();
        _sparkleSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 40f);
        return _sparkleSprite;
    }

    public static ChestReward BuildReward(string rootName, string chestName)
    {
        // Stable deterministic hash per chest so rewards stay consistent across reloads
        int h = Mathf.Abs(StableHash($"{rootName}/{chestName}"));
        string r = rootName ?? "";
        string c = chestName ?? "";

        // 1. Modern world — Bike Shop Tool Chests (VNĐ + Stamina Potion)
        if (r.Contains("BikeShop"))
        {
            return new ChestReward
            {
                isModernMoney = true,
                money = c.Contains("1") ? 180000 : 250000,
                exp = 25,
                itemId = "stamina_potion",
                itemFallbackName = "Bình Thể Lực",
                itemQty = c.Contains("1") ? 1 : 2,
                promptLabel = "Mở hộp đồ nghề"
            };
        }

        // 2. Fantasia House — Starter Cozy Chests
        if (r.Contains("FantasiaHouse"))
        {
            if (c.Contains("Armory"))
                return GoldChest(120, 70, "iron_sword", "Kiếm Sắt", 1);
            if (c.Contains("Study"))
                return GoldChest(95, 65, "hp_potion_small", "Bình Máu Nhỏ", 2);
            if (c.Contains("SW"))
                return GoldChest(85, 55, "stamina_potion", "Bình Thể Lực", 2);
            return GoldChest(75, 50, "hp_potion_small", "Bình Máu Nhỏ", 2);
        }

        // 3. Royal Castle Interior — Treasury Vault
        if (r.Contains("FantasiaCastle"))
        {
            if (c.EndsWith("1")) return GoldChest(240, 120, "iron_shield", "Khiên Sắt Hiệp Sĩ", 1);
            if (c.EndsWith("2")) return GoldChest(260, 130, "hp_potion_medium", "Bình Máu Vừa", 2);
            if (c.EndsWith("3")) return GoldChest(320, 150, "jade_amulet", "Ngọc Bội Xuân Phong", 1);
            if (c.EndsWith("4")) return GoldChest(280, 135, "hp_potion_medium", "Bình Máu Vừa", 3);
            return GoldChest(300, 145, "stamina_potion", "Bình Thể Lực", 2);
        }

        // 4. Arena Keep & Arena Basement Vault
        if (r.Contains("ArenaKeep"))
        {
            if (c.EndsWith("1")) return GoldChest(260, 130, "steel_longsword", "Trường Kiếm Thép", 1);
            if (c.EndsWith("2")) return GoldChest(240, 125, "hp_potion_medium", "Bình Máu Vừa", 2);
            if (c.EndsWith("3")) return GoldChest(300, 145, "iron_cuirass", "Giáp Sắt Rèn", 1);
            return GoldChest(290, 140, "hp_potion_large", "Bình Máu Lớn", 1);
        }
        if (r.Contains("ArenaBasement"))
        {
            if (c.EndsWith("1")) return GoldChest(340, 170, "knight_visor", "Mũ Trụ Hiệp Sĩ", 1);
            if (c.EndsWith("2")) return GoldChest(380, 190, "emerald_tower_shield", "Đại Thuẫn Lục Bảo", 1);
            return GoldChest(360, 180, "hp_potion_large", "Bình Máu Lớn", 2);
        }

        // 5. Fantasia Cave (1F) & Cave Floor 2 (2F)
        if (r.Contains("CaveFloor2"))
        {
            if (c.Contains("W1")) return GoldChest(340, 185, "steel_plate", "Chiến Giáp Thép", 1);
            if (c.Contains("W2")) return GoldChest(300, 165, "hp_potion_large", "Bình Máu Lớn", 2);
            if (c.Contains("E1")) return GoldChest(380, 200, "wolf_fang_pendant", "Dây Chuyền Nanh Sói", 1);
            return GoldChest(320, 175, "hp_potion_large", "Bình Máu Lớn", 2);
        }
        if (r.Contains("FantasiaCave"))
        {
            if (c.Contains("Citadel_Chest_W")) return GoldChest(220, 120, "leather_armor", "Giáp Da Thú", 1);
            if (c.Contains("Citadel_Chest_E")) return GoldChest(240, 130, "copper_ring", "Nhẫn Đồng May Mắn", 1);
            if (c.Contains("Potion")) return GoldChest(160, 95, "hp_potion_medium", "Bình Máu Vừa", 3);
            if (c.Contains("Armory")) return GoldChest(260, 140, "wood_buckler", "Khiên Gỗ Sồi", 1);
            return GoldChest(200, 115, "stamina_potion", "Bình Thể Lực", 2);
        }

        // 6. Dragon Cave (Volcanic Lair — Legendary Hoard)
        if (r.Contains("DragonCave"))
        {
            string[] legPool = { "dragonscale_armor", "aegis_dragon_shield", "dragon_heart_ring", "dragon_crown_helm" };
            int idx = ExtractTrailingIndex(c);
            if (idx >= 1 && idx <= legPool.Length)
                return GoldChest(440 + idx * 35, 220 + idx * 20, legPool[idx - 1], "Bảo vật Hỏa Long", 1);
            return GoldChest(400, 210, "hp_potion_large", "Bình Máu Lớn", 2);
        }

        // 7. Minotaur Cave (Labyrinth Hoard)
        if (r.Contains("MinotaurCave"))
        {
            int idx = ExtractTrailingIndex(c);
            if (idx == 1) return GoldChest(380, 210, "wolfking_greatsword", "Đại Kiếm Vua Sói", 1);
            if (idx == 2) return GoldChest(420, 230, "dragon_crown_helm", "Vương Miện Long Hồn", 1);
            if (idx == 3) return GoldChest(360, 195, "hp_potion_large", "Bình Máu Lớn", 3);
            return GoldChest(400, 220, "emerald_tower_shield", "Đại Thuẫn Lục Bảo", 1);
        }

        // 8. Japanese Castles & Miko Hall & Ninja Castle
        if (r.Contains("JapanCastle"))
        {
            if (c.EndsWith("1")) return GoldChest(260, 140, "steel_longsword", "Trường Kiếm Thép", 1);
            if (c.EndsWith("3")) return GoldChest(300, 160, "jade_amulet", "Ngọc Bội Xuân Phong", 1);
            return GoldChest(240 + (h % 5) * 20, 130, "hp_potion_medium", "Bình Máu Vừa", 2);
        }
        if (r.Contains("MikoHall"))
        {
            if (c.Contains("NE1")) return GoldChest(310, 165, "jade_amulet", "Ngọc Bội Xuân Phong", 1);
            if (c.Contains("SE1")) return GoldChest(340, 175, "hp_potion_large", "Bình Máu Lớn", 2);
            return GoldChest(260 + (h % 4) * 25, 140, "hp_potion_medium", "Bình Máu Vừa", 2);
        }
        if (r.Contains("NinjaCastle"))
        {
            if (c.Contains("NE1")) return GoldChest(330, 170, "wolf_fang_pendant", "Dây Chuyền Nanh Sói", 1);
            if (c.Contains("SW")) return GoldChest(290, 155, "leather_hood", "Mũ Da Thợ Săn", 1);
            return GoldChest(270 + (h % 4) * 25, 150, "hp_potion_large", "Bình Máu Lớn", 2);
        }

        // 9. Skeleton Castle
        if (r.Contains("SkeletonCastle"))
        {
            if (c.EndsWith("1")) return GoldChest(340, 175, "knight_visor", "Mũ Trụ Hiệp Sĩ", 1);
            if (c.EndsWith("3")) return GoldChest(380, 195, "steel_plate", "Chiến Giáp Thép", 1);
            return GoldChest(300 + (h % 4) * 30, 160, "hp_potion_large", "Bình Máu Lớn", 2);
        }

        // 10. Egyptian Desert Pyramid (F1 + B1..B3)
        if (r.Contains("PyramidB3"))
        {
            int idx = ExtractTrailingIndex(c);
            if (idx == 1) return GoldChest(580, 320, "dragon_heart_ring", "Nhẫn Tim Hỏa Long", 1);
            if (idx == 2) return GoldChest(540, 300, "dragon_crown_helm", "Vương Miện Long Hồn", 1);
            return GoldChest(500, 280, "hp_potion_large", "Bình Máu Lớn", 3);
        }
        if (r.Contains("PyramidB2"))
        {
            int idx = ExtractTrailingIndex(c);
            if (idx == 1) return GoldChest(420, 230, "steel_plate", "Chiến Giáp Thép", 1);
            return GoldChest(380 + (h % 3) * 30, 210, "hp_potion_large", "Bình Máu Lớn", 2);
        }
        if (r.Contains("PyramidB1"))
        {
            int idx = ExtractTrailingIndex(c);
            if (idx == 1) return GoldChest(320, 180, "iron_helm", "Mũ Sắt Chiến Binh", 1);
            return GoldChest(290 + (h % 3) * 25, 165, "hp_potion_medium", "Bình Máu Vừa", 2);
        }
        if (r.Contains("FantasiaPyramidInterior"))
        {
            int idx = ExtractTrailingIndex(c);
            if (idx == 1) return GoldChest(280, 150, "iron_cuirass", "Giáp Sắt Rèn", 1);
            if (idx == 4) return GoldChest(320, 175, "copper_ring", "Nhẫn Đồng May Mắn", 1);
            return GoldChest(240 + (h % 3) * 25, 135, "hp_potion_medium", "Bình Máu Vừa", 2);
        }

        // 11. Amazon Sun Pyramid (F1 + B1..B3)
        if (r.Contains("AmazonPyramidB3"))
        {
            int idx = ExtractTrailingIndex(c);
            if (idx == 1) return GoldChest(620, 350, "aegis_dragon_shield", "Khiên Thần Hỏa Long", 1);
            if (idx == 2) return GoldChest(580, 320, "dragonscale_armor", "Giáp Vảy Hỏa Long", 1);
            return GoldChest(520, 290, "hp_potion_large", "Bình Máu Lớn", 3);
        }
        if (r.Contains("AmazonPyramidB2"))
        {
            int idx = ExtractTrailingIndex(c);
            if (idx == 1) return GoldChest(450, 250, "emerald_tower_shield", "Đại Thuẫn Lục Bảo", 1);
            return GoldChest(400 + (h % 3) * 30, 225, "hp_potion_large", "Bình Máu Lớn", 2);
        }
        if (r.Contains("AmazonPyramidB1"))
        {
            int idx = ExtractTrailingIndex(c);
            if (idx == 1) return GoldChest(340, 190, "wolf_fang_pendant", "Dây Chuyền Nanh Sói", 1);
            return GoldChest(310 + (h % 3) * 25, 175, "hp_potion_large", "Bình Máu Lớn", 1);
        }
        if (r.Contains("FantasiaAmazonPyramid"))
        {
            int idx = ExtractTrailingIndex(c);
            if (idx == 1) return GoldChest(300, 165, "jade_amulet", "Ngọc Bội Xuân Phong", 1);
            if (idx == 4) return GoldChest(330, 180, "hp_potion_large", "Bình Máu Lớn", 2);
            return GoldChest(250 + (h % 3) * 25, 145, "hp_potion_medium", "Bình Máu Vừa", 2);
        }

        // 12. Guaranteed fallback for ANY other chest on ANY map
        return GoldChest(180 + (h % 5) * 20, 100, "hp_potion_medium", "Bình Máu Vừa", 2);
    }

    private static ChestReward GoldChest(int gold, int exp, string itemId, string fallbackName, int qty)
    {
        return new ChestReward
        {
            isModernMoney = false,
            gold = gold,
            exp = exp,
            itemId = itemId,
            itemFallbackName = fallbackName,
            itemQty = Mathf.Max(1, qty),
            promptLabel = "Mở rương kho báu"
        };
    }

    private static int ExtractTrailingIndex(string s)
    {
        if (string.IsNullOrEmpty(s)) return 0;
        int end = s.Length - 1;
        while (end >= 0 && char.IsDigit(s[end])) end--;
        if (end < s.Length - 1 && int.TryParse(s.Substring(end + 1), out int val))
            return val;
        return 0;
    }

    private static int StableHash(string s)
    {
        unchecked
        {
            int hash = 23;
            for (int i = 0; i < s.Length; i++)
                hash = hash * 31 + s[i];
            return hash;
        }
    }

    public static PlayerInventoryStatus25D.InventoryItem BuildInventoryItem(string itemId, string fallbackName, int qty)
    {
        if (string.IsNullOrEmpty(itemId)) return null;

        if (EquipmentCatalog25D.TryGet(itemId, out var eq))
            return EquipmentCatalog25D.CreateInventoryItem(eq);

        switch (itemId)
        {
            case "hp_potion_small":
                return new PlayerInventoryStatus25D.InventoryItem
                {
                    id = itemId, displayName = "Bình Máu Nhỏ",
                    description = "Hồi phục 35 HP tức thì.",
                    category = PlayerInventoryStatus25D.ItemCategory.Consumable,
                    quantity = qty, healHp = 35,
                    icon = EquipmentCatalog25D.LoadIcon(itemId)
                };
            case "hp_potion_medium":
                return new PlayerInventoryStatus25D.InventoryItem
                {
                    id = itemId, displayName = "Bình Máu Vừa",
                    description = "Hồi phục 75 HP tức thì.",
                    category = PlayerInventoryStatus25D.ItemCategory.Consumable,
                    quantity = qty, healHp = 75,
                    icon = EquipmentCatalog25D.LoadIcon(itemId)
                };
            case "hp_potion_large":
                return new PlayerInventoryStatus25D.InventoryItem
                {
                    id = itemId, displayName = "Bình Máu Lớn",
                    description = "Hồi phục 140 HP tức thì.",
                    category = PlayerInventoryStatus25D.ItemCategory.Consumable,
                    quantity = qty, healHp = 140,
                    icon = EquipmentCatalog25D.LoadIcon(itemId)
                };
            case "stamina_potion":
                return new PlayerInventoryStatus25D.InventoryItem
                {
                    id = itemId, displayName = "Bình Thể Lực",
                    description = "Hồi phục 60 Thể lực và 20 HP.",
                    category = PlayerInventoryStatus25D.ItemCategory.Consumable,
                    quantity = qty, healHp = 20, restoreStamina = 60,
                    icon = EquipmentCatalog25D.LoadIcon(itemId)
                };
            default:
                return new PlayerInventoryStatus25D.InventoryItem
                {
                    id = itemId, displayName = fallbackName,
                    description = "Phần thưởng từ rương kho báu.",
                    category = PlayerInventoryStatus25D.ItemCategory.Consumable,
                    quantity = qty, healHp = 50
                };
        }
    }
}

/// <summary>
/// Attached automatically onto every chest GameObject in active maps.
/// Registers with InteractionMenu25D when unopened and within range; disables permanently once opened.
/// </summary>
[DisallowMultipleComponent]
public class ChestInteractable25D : MonoBehaviour
{
    private const float InteractRadius = 2.15f;

    private string _chestId;
    private TreasureChestSystem25D.ChestReward _reward;
    private SpriteRenderer _sr;
    private Color _origColor = Color.white;
    private bool _origColorCaptured;
    private Transform _playerTransform;
    private PlayerInventoryStatus25D _inventory;
    private GameHUD25D _hud;
    private SpriteRenderer _sparkleSr;

    public string ChestId => _chestId;
    public bool IsOpened => TreasureChestSystem25D.IsOpened(_chestId);

    public void Configure(
        string chestId,
        TreasureChestSystem25D.ChestReward reward,
        SpriteRenderer sr,
        PlayerMover25D player,
        PlayerInventoryStatus25D inventory,
        GameHUD25D hud)
    {
        _chestId = chestId;
        _reward = reward;
        _sr = sr;
        if (_sr != null && !_origColorCaptured)
        {
            _origColor = _sr.color;
            _origColorCaptured = true;
        }
        _playerTransform = player != null ? player.transform : null;
        _inventory = inventory;
        _hud = hud;
        RefreshVisual();
    }

    public void RefreshVisual()
    {
        bool opened = IsOpened;
        if (_sr != null && _origColorCaptured)
        {
            _sr.color = opened
                ? new Color(_origColor.r * 0.52f, _origColor.g * 0.50f, _origColor.b * 0.46f, 0.94f)
                : _origColor;
        }

        if (opened)
        {
            if (_sparkleSr != null) _sparkleSr.gameObject.SetActive(false);
        }
        else if (_sr != null)
        {
            if (_sparkleSr == null)
            {
                GameObject sgo = new GameObject("ChestSparkle");
                sgo.transform.SetParent(transform, false);
                sgo.transform.localPosition = new Vector3(0.08f, 0.72f, 0f);
                _sparkleSr = sgo.AddComponent<SpriteRenderer>();
                _sparkleSr.sprite = TreasureChestSystem25D.GetSparkleSprite();
                if (_sr.sharedMaterial != null) _sparkleSr.sharedMaterial = _sr.sharedMaterial;
            }
            _sparkleSr.gameObject.SetActive(true);
            _sparkleSr.sortingOrder = _sr.sortingOrder + 8;
        }
    }

    private void Update()
    {
        if (IsOpened) return;

        // Gentle pulsing sparkle hint so players spot unopened treasure chests easily
        if (_sparkleSr != null && _sparkleSr.gameObject.activeSelf)
        {
            float t = Time.unscaledTime * 3.2f + transform.position.x * 1.3f;
            float pulse = 0.55f + 0.45f * Mathf.Sin(t);
            _sparkleSr.color = new Color(1f, 0.92f, 0.48f, pulse);
            _sparkleSr.transform.localScale = Vector3.one * (0.75f + 0.35f * pulse);
        }

        if (_playerTransform == null)
        {
            PlayerMover25D pm = FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
            if (pm != null) _playerTransform = pm.transform;
            if (_playerTransform == null) return;
        }
        if (_hud == null) _hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        if (_inventory == null) _inventory = FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        if (_hud != null && _hud.IsAnyPanelOpen) return;

        float dist = Vector3.Distance(_playerTransform.position, transform.position);
        if (dist <= InteractRadius)
        {
            string label = string.IsNullOrEmpty(_reward.promptLabel) ? "Mở rương kho báu" : _reward.promptLabel;
            InteractionMenu25D.EnsureInstance(_hud).Register(this, label, TryOpen);
        }
    }

    public void TryOpen()
    {
        if (IsOpened) return;
        if (_inventory == null) _inventory = FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        if (_hud == null) _hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        if (_inventory == null) return;

        PlayerInventoryStatus25D.InventoryItem rewardItem =
            TreasureChestSystem25D.BuildInventoryItem(_reward.itemId, _reward.itemFallbackName, _reward.itemQty);
        bool convertedDuplicateToGold = false;
        int bonusGold = 0;

        if (rewardItem != null)
        {
            bool isConsumable = rewardItem.category == PlayerInventoryStatus25D.ItemCategory.Consumable;
            bool alreadyOwned = _inventory.FindItem(rewardItem.id) != null;

            if (!isConsumable && alreadyOwned)
            {
                // Convert duplicate unique equipment into bonus gold instead of cluttering inventory
                convertedDuplicateToGold = true;
                if (EquipmentCatalog25D.TryGet(rewardItem.id, out var eq))
                    bonusGold = Mathf.Max(80, eq.priceGold / 2);
                else
                    bonusGold = 120;
            }
            else if (!(isConsumable && alreadyOwned) && _inventory.Items.Count >= _inventory.MaxSlots)
            {
                GameAudioManager25D.PlayUiError();
                if (_hud != null)
                    _hud.ShowToast("Hành trang đã đầy! Hãy dọn trống 1 ô trước khi mở rương.", 2.6f);
                return;
            }
        }

        // Mark opened FIRST so rapid double-clicks / double-presses can never grant twice
        TreasureChestSystem25D.MarkOpened(_chestId);

        var parts = new List<string>(4);
        if (_reward.isModernMoney)
        {
            if (_reward.money > 0)
            {
                _inventory.AddMoney(_reward.money);
                parts.Add($"+{_reward.money:N0}đ");
            }
            if (_reward.exp > 0)
            {
                _inventory.AddExpAndMoney(_reward.exp, 0);
                parts.Add($"+{_reward.exp} EXP");
            }
        }
        else
        {
            int totalGold = _reward.gold + bonusGold;
            _inventory.AddExpAndGold(_reward.exp, totalGold);
            if (totalGold > 0) parts.Add($"+{totalGold} Vàng");
            if (_reward.exp > 0) parts.Add($"+{_reward.exp} EXP");
        }

        if (rewardItem != null && !convertedDuplicateToGold)
        {
            _inventory.AddItem(rewardItem);
            string qtyTxt = rewardItem.quantity > 1 ? $" x{rewardItem.quantity}" : "";
            parts.Add($"[{rewardItem.displayName}{qtyTxt}]");
        }
        else if (convertedDuplicateToGold)
        {
            parts.Add($"(Quy đổi đồ trùng +{bonusGold} Vàng)");
        }

        GameAudioManager25D.PlayCoin();
        GameAudioManager25D.PlayPickup();
        RefreshVisual();

        if (_hud != null)
        {
            string summary = string.Join(", ", parts);
            _hud.ShowToast($"Mở rương thành công: {summary}!", 3.6f);
        }
    }
}
