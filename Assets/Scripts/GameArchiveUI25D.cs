using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Full-screen RPG Archive / Encyclopedia (Bách Khoa Toàn Thư) opened from Main Menu or Pause Menu:
/// - Bản đồ (all Real-World & Fantasia maps with live NPC/enemy counts, connections & discovery status)
/// - Nhân vật NPC (all NPCs scanned live from the scene with sprite portraits, roles, maps, coords, stats & dialogue)
/// - Kẻ địch (all monsters, bosses & arena challengers with HP/ATK/Speed/Aggro/Respawn/EXP/Gold rewards)
/// - Vũ khí & Trang bị (all EquipmentCatalog25D entries + starter Dao bếp with rarity & full stat bonuses)
/// - Vật phẩm (potions, grocery food/drinks, farmer rations, garden crops & forage with effects & prices)
/// - Kỹ năng (all active skills with MP/CD/unlock requirements & Lv.1–Lv.5 scaling)
/// </summary>
public class GameArchiveUI25D
{
    public enum ArchiveTab
    {
        Maps = 0,
        Npcs = 1,
        Enemies = 2,
        Equipment = 3,
        Items = 4,
        Skills = 5,
        Achievements = 6
    }

    private sealed class MapRecord
    {
        public ZoneTransitionManager25D.ActiveZone zone;
        public string name;
        public string shortName;
        public string rootName;
        public bool isFantasia;
        public string sizeTag;
        public string desc;
        public int npcCount;
        public int enemyCount;
        public int bossCount;
        public string connections;
    }

    private sealed class NpcRecord
    {
        public string name;
        public string objectName;
        public string role;
        public string category; // "Đồng hành", "Cửa hàng", "Thế giới thực", "Fantasia"
        public string mapName;
        public bool isFantasia;
        public Vector2 localPos;
        public Sprite portrait;
        public Sprite[][] walkDirs;   // [0]=SE, [1]=SW, [2]=NE, [3]=NW
        public Sprite[][] attackDirs; // [0]=SE, [1]=SW, [2]=NE, [3]=NW
        public Sprite[] idleDirs;     // [0]=SE, [1]=SW, [2]=NE, [3]=NW
        public bool hasWalkAnim;
        public bool hasAttackAnim;
        public bool hasMultiDirIdle;
        public string statsSummary;
        public string dialogue;
        public int hp;
        public int atk;
        public float moveSpeed;
        public float interactRadius;
        public bool isCompanion;
        public bool isMerchant;
    }

    private sealed class EnemyRecord
    {
        public string name;
        public string mapName;
        public bool isBoss;
        public bool isArena;
        public int spawnCount;
        public int maxHp;
        public int attackDamage;
        public int expReward;
        public int goldReward;
        public float moveSpeed;
        public float aggroRadius;
        public float biteRadius;
        public float biteCooldown;
        public float respawnMin;
        public float respawnMax;
        public string attackVerb;
        public Sprite sprite;
        public Sprite[][] walkDirs;   // [0]=SE, [1]=SW, [2]=NE, [3]=NW
        public Sprite[][] attackDirs; // [0]=SE, [1]=SW, [2]=NE, [3]=NW
        public bool hasWalkAnim;
        public bool hasAttackAnim;
        public string sourceTag;
    }

    private sealed class ItemRecord
    {
        public string id;
        public string name;
        public string source;
        public string group; // "Thuốc & Hồi phục", "Đồ ăn / Tạp hoá", "Nông sản"
        public string description;
        public string priceLabel;
        public int sellGold;
        public int healHp;
        public int restoreMp;
        public int restoreStamina;
        public int restoreHunger;
        public Texture2D icon;
    }

    private sealed class EquipRecord
    {
        public string id;
        public string name;
        public PlayerInventoryStatus25D.ItemCategory category;
        public EquipmentCatalog25D.Rarity rarity;
        public int priceGold;
        public int atk;
        public int def;
        public int maxHp;
        public int maxMp;
        public int blockChance;
        public int critChance;
        public int moveSpeed;
        public string description;
        public Texture2D icon;
    }

    private static readonly string[] TabLabels =
    {
        "Bản đồ",
        "Nhân vật NPC",
        "Kẻ địch",
        "Vũ khí & Trang bị",
        "Vật phẩm",
        "Kỹ năng",
        "Thành tựu"
    };

    private static readonly string[] NpcScriptKeywords =
    {
        "NPC", "Duelist", "Villager", "Companion", "Follower", "Merchant", "Guard", "Shop", "Mechanic"
    };

    private bool _loaded;
    private ArchiveTab _tab = ArchiveTab.Maps;
    private int _subFilter;
    private string _search = "";
    private int _selectedIndex;
    private Vector2 _listScroll;
    private Vector2 _detailScroll;
    private int _mapViewMode;       // 0 = real diorama thumb, 1 = live 2D minimap radar
    private int _mapsSubMode;       // 0 = Danh sách, 1 = Cây bản đồ (connection graph)
    private float _treeZoom = 0.88f;
    private Vector2 _treePan = Vector2.zero;
    private bool _treeInitialized;
    private Vector2 _lastTreeCanvasSize;
    private bool _treeDragging;
    private bool _treeMoved;
    private Vector2 _treePressPos;
    private Vector2 _treeLastMouse;
    private int _treePinchId0 = -1;
    private int _treePinchId1 = -1;
    private float _treePrevPinchDist;
    private bool _treePinching;
    private ZoneTransitionManager25D.ActiveZone _treeSelectedZone = ZoneTransitionManager25D.ActiveZone.FantasiaForest;
    private float _treeLastClickTime;
    private ZoneTransitionManager25D.ActiveZone _treeLastClickZone;
    private int _previewDir;        // 0=SE, 1=SW, 2=NE, 3=NW
    private bool _previewPlay = true;
    private static readonly string[] DirLabels = { "SE", "SW", "NE", "NW" };
    private readonly Dictionary<string, Texture2D> _mapThumbCache = new Dictionary<string, Texture2D>();
    private ArchiveMapViewer25D _mapViewer;

    public bool IsMapViewerOpen => _mapViewer != null && _mapViewer.IsOpen;

    public bool TryCloseMapViewer()
    {
        if (_mapViewer != null && _mapViewer.IsOpen)
        {
            if (_mapViewer.TryCloseEntityDrawer()) return true;
            _mapViewer.Close();
            return true;
        }
        return false;
    }

    private readonly List<MapRecord> _maps = new List<MapRecord>();
    private readonly List<NpcRecord> _npcs = new List<NpcRecord>();
    private readonly List<EnemyRecord> _enemies = new List<EnemyRecord>();
    private readonly List<EquipRecord> _equips = new List<EquipRecord>();
    private readonly List<ItemRecord> _items = new List<ItemRecord>();
    private int _totalEnemyInstances;
    private PlayerSkillSystem25D _skillSys;

    private Texture2D _texPanel, _texCard, _texCardSel, _texBorder, _texGold, _texGoldDim, _texCyan, _texRed, _texGreen;
    private Texture2D _texBtn, _texBtnActive, _texStatBg;
    private GUIStyle _titleSt, _tabSt, _tabSelSt, _rowTitleSt, _rowSubSt, _detailTitleSt, _labelSt, _mutedSt, _statValSt, _statLblSt, _badgeSt, _searchSt, _btnSt;

    public void EnsureLoaded()
    {
        if (_loaded) return;
        RebuildCatalogs();
    }

    public void Dispose()
    {
        _mapViewer?.Close();
        DestroyTex(_texPanel); DestroyTex(_texCard); DestroyTex(_texCardSel);
        DestroyTex(_texBorder); DestroyTex(_texGold); DestroyTex(_texGoldDim);
        DestroyTex(_texCyan); DestroyTex(_texRed); DestroyTex(_texGreen);
        DestroyTex(_texBtn); DestroyTex(_texBtnActive); DestroyTex(_texStatBg);
    }

    private void InitStyles()
    {
        if (_texPanel != null) return;
        _texPanel = MakeTex(new Color(0.06f, 0.08f, 0.13f, 0.97f));
        _texCard = MakeTex(new Color(0.10f, 0.13f, 0.20f, 0.95f));
        _texCardSel = MakeTex(new Color(0.18f, 0.22f, 0.34f, 0.98f));
        _texBorder = MakeTex(new Color(0.28f, 0.33f, 0.44f, 0.95f));
        _texGold = MakeTex(new Color(0.95f, 0.78f, 0.38f, 1f));
        _texGoldDim = MakeTex(new Color(0.68f, 0.54f, 0.24f, 0.85f));
        _texCyan = MakeTex(new Color(0.38f, 0.88f, 0.98f, 1f));
        _texRed = MakeTex(new Color(0.92f, 0.34f, 0.34f, 1f));
        _texGreen = MakeTex(new Color(0.42f, 0.88f, 0.56f, 1f));
        _texBtn = MakeTex(new Color(0.12f, 0.15f, 0.23f, 0.96f));
        _texBtnActive = MakeTex(new Color(0.48f, 0.36f, 0.12f, 0.96f));
        _texStatBg = MakeTex(new Color(0.07f, 0.09f, 0.14f, 0.96f));

        _titleSt = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.99f, 0.86f, 0.48f) } };
        _tabSt = new GUIStyle(GUI.skin.button) { fontSize = 12, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.86f, 0.90f, 0.96f), background = _texBtn }, hover = { textColor = new Color(1f, 0.92f, 0.64f), background = _texCardSel } };
        _tabSelSt = new GUIStyle(_tabSt) { normal = { textColor = new Color(1f, 0.95f, 0.78f), background = _texBtnActive } };
        _rowTitleSt = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold, wordWrap = false, normal = { textColor = new Color(0.97f, 0.93f, 0.76f) } };
        _rowSubSt = new GUIStyle(GUI.skin.label) { fontSize = 11, wordWrap = false, normal = { textColor = new Color(0.68f, 0.74f, 0.86f) } };
        _detailTitleSt = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, wordWrap = true, normal = { textColor = new Color(1f, 0.88f, 0.50f) } };
        _labelSt = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true, normal = { textColor = new Color(0.92f, 0.94f, 0.98f) } };
        _mutedSt = new GUIStyle(GUI.skin.label) { fontSize = 11, wordWrap = true, normal = { textColor = new Color(0.68f, 0.74f, 0.86f) } };
        _statValSt = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(0.99f, 0.94f, 0.76f) } };
        _statLblSt = new GUIStyle(GUI.skin.label) { fontSize = 10, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(0.64f, 0.72f, 0.84f) } };
        _badgeSt = new GUIStyle(GUI.skin.label) { fontSize = 10, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
        _searchSt = new GUIStyle(GUI.skin.textField) { fontSize = 12, alignment = TextAnchor.MiddleLeft, normal = { textColor = Color.white, background = _texStatBg } };
        _btnSt = new GUIStyle(_tabSt) { fontSize = 12 };
    }

    public void Draw(float vw, float vh, GameSaveSystem25D saveSystem, Action onBack)
    {
        EnsureLoaded();
        InitStyles();

        if (_mapViewer != null && _mapViewer.IsOpen)
        {
            _mapViewer.DrawFullScreenViewer(vw, vh, () => _mapViewer.Close());
            return;
        }

        Rect safe = ResponsiveGUI25D.GetSafeRect(vw, vh);
        Rect panel = ResponsiveGUI25D.FitModal(safe, 1180f, 670f, safe.width < 680f ? 8f : 16f);
        float pw = panel.width;
        float ph = panel.height;
        DrawFrame(panel, _texPanel, _texGold, 2f);

        // Header
        float btnRefreshW = pw < 560f ? 68f : 94f;
        float btnBackW = pw < 560f ? 68f : 88f;
        float titleMaxW = Mathf.Max(120f, pw - btnRefreshW - btnBackW - 58f);
        GUI.Label(new Rect(panel.x + 18f, panel.y + 12f, titleMaxW, 28f),
            pw < 560f ? "ARCHIVE" : "ARCHIVE  —  BÁCH KHOA TOÀN THƯ", _titleSt);
        var achMgr = AchievementManager25D.EnsureInstance();
        string summary = $"{_maps.Count} Bản đồ  •  {_npcs.Count} NPC  •  {_totalEnemyInstances} Kẻ địch ({_enemies.Count} loại)  •  {_equips.Count} Trang bị  •  {_items.Count} Vật phẩm  •  {achMgr.UnlockedCount}/{achMgr.TotalCount} Thành tựu";
        GUI.Label(new Rect(panel.x + 18f, panel.y + 39f, titleMaxW, 18f), summary, _mutedSt);

        if (GUI.Button(new Rect(panel.xMax - 18f - btnBackW - 8f - btnRefreshW, panel.y + 14f, btnRefreshW, 28f), pw < 560f ? "↻" : "↻ Làm mới", _btnSt))
        {
            RebuildCatalogs();
        }
        if (GUI.Button(new Rect(panel.xMax - 18f - btnBackW, panel.y + 14f, btnBackW, 28f), "Quay lại", _btnSt))
        {
            onBack?.Invoke();
            return;
        }
        GUI.DrawTexture(new Rect(panel.x + 18f, panel.y + 62f, pw - 36f, 1.5f), _texGoldDim);

        // Responsive tabs row (wraps cleanly on narrow screens!)
        float tabY = panel.y + 70f;
        float tabGap = 6f;
        bool wrapTabs = pw < 820f;
        int tabCols = wrapTabs ? 4 : TabLabels.Length;
        int tabRows = Mathf.CeilToInt(TabLabels.Length / (float)tabCols);
        float tabW = (pw - 36f - tabGap * (tabCols - 1)) / tabCols;
        for (int i = 0; i < TabLabels.Length; i++)
        {
            int cnt = i == 0 ? _maps.Count
                : (i == 1 ? _npcs.Count
                : (i == 2 ? _enemies.Count
                : (i == 3 ? _equips.Count
                : (i == 4 ? _items.Count
                : (i == 5 ? PlayerSkillSystem25D.SkillDefs.Length : achMgr.TotalCount)))));
            int trRow = i / tabCols;
            int trCol = i % tabCols;
            Rect tr = new Rect(panel.x + 18f + trCol * (tabW + tabGap), tabY + trRow * 34f, tabW, 30f);
            bool active = (int)_tab == i;
            if (GUI.Button(tr, $"{TabLabels[i]} ({cnt})", active ? _tabSelSt : _tabSt))
            {
                _tab = (ArchiveTab)i;
                _subFilter = 0;
                _selectedIndex = 0;
                _listScroll = Vector2.zero;
                _detailScroll = Vector2.zero;
            }
        }

        // Search + sub-filter bar (wraps cleanly to 2 rows on narrow mobile screens!)
        float barY = tabY + tabRows * 34f + 4f;
        bool wrapMapBar = _tab == ArchiveTab.Maps && pw < 760f;
        float bodyY;
        if (wrapMapBar)
        {
            float swX = panel.xMax - 18f - 190f;
            float searchW = Mathf.Max(90f, swX - (panel.x + 58f));
            GUI.Label(new Rect(panel.x + 18f, barY + 4f, 40f, 20f), "Tìm:", _mutedSt);
            string newSearch = GUI.TextField(new Rect(panel.x + 52f, barY, searchW, 26f), _search ?? "", _searchSt);
            if (newSearch != _search)
            {
                _search = newSearch;
                _selectedIndex = 0;
                _listScroll = Vector2.zero;
            }
            if (GUI.Button(new Rect(swX, barY, 88f, 26f), "Danh sách", _mapsSubMode == 0 ? _tabSelSt : _tabSt))
                _mapsSubMode = 0;
            if (GUI.Button(new Rect(swX + 92f, barY, 98f, 26f), "Cây bản đồ", _mapsSubMode == 1 ? _tabSelSt : _tabSt))
                _mapsSubMode = 1;

            float pillY = barY + 32f;
            DrawFilterPills(new Rect(panel.x + 18f, pillY, pw - 36f, 26f));
            bodyY = pillY + 34f;
        }
        else
        {
            float searchW = Mathf.Min(250f, pw * 0.28f);
            GUI.Label(new Rect(panel.x + 18f, barY + 4f, 44f, 20f), "Tìm:", _mutedSt);
            string newSearch = GUI.TextField(new Rect(panel.x + 52f, barY, searchW, 26f), _search ?? "", _searchSt);
            if (newSearch != _search)
            {
                _search = newSearch;
                _selectedIndex = 0;
                _listScroll = Vector2.zero;
            }

            if (_tab != ArchiveTab.Achievements)
                DrawFilterPills(new Rect(panel.x + 62f + searchW, barY, Mathf.Max(60f, panel.xMax - 18f - (panel.x + 62f + searchW) - (_tab == ArchiveTab.Maps ? 196f : 0f)), 26f));

            // Right-aligned view toggle on Maps tab: Danh sách | Cây bản đồ
            if (_tab == ArchiveTab.Maps)
            {
                float swX = panel.xMax - 18f - 190f;
                if (GUI.Button(new Rect(swX, barY, 88f, 26f), "Danh sách", _mapsSubMode == 0 ? _tabSelSt : _tabSt))
                    _mapsSubMode = 0;
                if (GUI.Button(new Rect(swX + 92f, barY, 98f, 26f), "Cây bản đồ", _mapsSubMode == 1 ? _tabSelSt : _tabSt))
                    _mapsSubMode = 1;
            }
            bodyY = barY + 34f;
        }

        // Body layout: full-width graph when Maps -> Cây bản đồ, otherwise split list + detail
        float bodyH = panel.yMax - bodyY - 14f;
        string q = (_search ?? "").Trim().ToLowerInvariant();
        if (_tab == ArchiveTab.Achievements)
        {
            Rect fullBody = new Rect(panel.x + 18f, bodyY, pw - 36f, bodyH);
            achMgr.DrawEmbedded(fullBody, q);
            return;
        }
        if (_tab == ArchiveTab.Maps && _mapsSubMode == 1)
        {
            Rect fullBody = new Rect(panel.x + 18f, bodyY, pw - 36f, bodyH);
            DrawMapTreeView(fullBody, q, saveSystem);
            return;
        }

        Rect listArea, detailArea;
        if (pw >= 640f)
        {
            float leftW = Mathf.Clamp(pw * 0.48f, 240f, 520f);
            listArea = new Rect(panel.x + 18f, bodyY, leftW, bodyH);
            detailArea = new Rect(listArea.xMax + 14f, bodyY, panel.xMax - 18f - (listArea.xMax + 14f), bodyH);
        }
        else
        {
            float listH = Mathf.Max(110f, bodyH * 0.44f);
            listArea = new Rect(panel.x + 18f, bodyY, pw - 36f, listH);
            detailArea = new Rect(panel.x + 18f, listArea.yMax + 10f, pw - 36f, Mathf.Max(110f, bodyH - listH - 10f));
        }

        DrawFrame(listArea, _texStatBg, _texBorder, 1f);
        DrawFrame(detailArea, _texCard, _texGoldDim, 1.2f);

        switch (_tab)
        {
            case ArchiveTab.Maps: DrawMapsTab(listArea, detailArea, q, saveSystem); break;
            case ArchiveTab.Npcs: DrawNpcsTab(listArea, detailArea, q); break;
            case ArchiveTab.Enemies: DrawEnemiesTab(listArea, detailArea, q); break;
            case ArchiveTab.Equipment: DrawEquipTab(listArea, detailArea, q); break;
            case ArchiveTab.Items: DrawItemsTab(listArea, detailArea, q); break;
            case ArchiveTab.Skills: DrawSkillsTab(listArea, detailArea, q); break;
        }
    }

    private void DrawFilterPills(Rect r)
    {
        string[] pills;
        switch (_tab)
        {
            case ArchiveTab.Maps: pills = new[] { "Tất cả", "Thế giới thực", "Fantasia" }; break;
            case ArchiveTab.Npcs: pills = new[] { "Tất cả", "Đồng hành", "Cửa hàng", "Thế giới thực", "Fantasia" }; break;
            case ArchiveTab.Enemies: pills = new[] { "Tất cả", "Boss", "Quái thường", "Đấu trường" }; break;
            case ArchiveTab.Equipment: pills = new[] { "Tất cả", "Vũ khí", "Áo giáp", "Khiên", "Mũ", "Trang sức" }; break;
            case ArchiveTab.Items: pills = new[] { "Tất cả", "Thuốc", "Đồ ăn", "Nông sản" }; break;
            default: pills = new[] { "Tất cả" }; break;
        }

        float x = r.x;
        float gap = 5f;
        for (int i = 0; i < pills.Length; i++)
        {
            float w = Mathf.Clamp(pills[i].Length * 8.2f + 22f, 58f, 118f);
            if (x + w > r.xMax) break;
            bool sel = _subFilter == i;
            if (GUI.Button(new Rect(x, r.y, w, r.height), pills[i], sel ? _tabSelSt : _tabSt))
            {
                _subFilter = i;
                _selectedIndex = 0;
                _listScroll = Vector2.zero;
            }
            x += w + gap;
        }
    }

    // ==================== TAB 1: MAPS ====================
    private void DrawMapsTab(Rect listArea, Rect detailArea, string q, GameSaveSystem25D saveSystem)
    {
        var list = new List<MapRecord>();
        for (int i = 0; i < _maps.Count; i++)
        {
            MapRecord m = _maps[i];
            if (_subFilter == 1 && m.isFantasia) continue;
            if (_subFilter == 2 && !m.isFantasia) continue;
            if (!Matches(q, m.name, m.shortName, m.desc, m.sizeTag)) continue;
            list.Add(m);
        }

        DrawVirtualizedList(listArea, list.Count, 58f, (idx, row) =>
        {
            MapRecord m = list[idx];
            bool sel = idx == _selectedIndex;
            DrawFrame(row, sel ? _texCardSel : _texCard, sel ? _texGold : _texBorder, sel ? 1.5f : 1f);
            Texture2D thumb = LoadArchiveMapThumb(m.rootName);
            Rect thumbR = new Rect(row.x + 6f, row.y + 8f, 74f, 42f);
            DrawFrame(thumbR, _texStatBg, sel ? _texGoldDim : _texBorder, 1f);
            if (thumb != null) GUI.DrawTexture(new Rect(thumbR.x + 1f, thumbR.y + 1f, thumbR.width - 2f, thumbR.height - 2f), thumb, ScaleMode.ScaleAndCrop);
            else GUI.Label(thumbR, "?", _statLblSt);

            Color badgeCol = m.isFantasia ? new Color(0.24f, 0.56f, 0.72f) : new Color(0.42f, 0.50f, 0.34f);
            DrawPill(new Rect(row.x + 88f, row.y + 7f, 62f, 15f), m.isFantasia ? "FANTASIA" : "THỰC TẠI", badgeCol);
            GUI.Label(new Rect(row.x + 156f, row.y + 5f, row.width - 226f, 20f), m.shortName, _rowTitleSt);
            GUI.Label(new Rect(row.xMax - 68f, row.y + 6f, 60f, 18f), m.sizeTag, _rowSubSt);
            bool visited = saveSystem != null && saveSystem.HasVisitedZone(m.zone);
            string visTxt = visited ? "✓ Đã đến" : "Chưa đến";
            GUI.Label(new Rect(row.x + 88f, row.y + 30f, row.width - 96f, 18f),
                $"NPC: {m.npcCount}  •  Quái: {m.enemyCount}{(m.bossCount > 0 ? $" ({m.bossCount} Boss)" : "")}  •  {visTxt}", _rowSubSt);
            if (GUI.Button(row, GUIContent.none, GUIStyle.none)) { _selectedIndex = idx; _detailScroll = Vector2.zero; }
        });

        if (list.Count == 0) { DrawEmpty(detailArea, "Không có bản đồ phù hợp."); return; }
        _selectedIndex = Mathf.Clamp(_selectedIndex, 0, list.Count - 1);
        MapRecord d = list[_selectedIndex];
        Rect inner = BeginDetailScroll(detailArea);
        float y = 0f;
        GUI.Label(new Rect(0f, y, inner.width, 28f), d.name, _detailTitleSt); y += 30f;
        DrawPill(new Rect(0f, y, 108f, 20f), d.isFantasia ? "THẾ GIỚI FANTASIA" : "THẾ GIỚI THỰC", d.isFantasia ? new Color(0.20f, 0.50f, 0.72f) : new Color(0.36f, 0.52f, 0.30f));
        DrawPill(new Rect(116f, y, 82f, 20f), d.sizeTag, new Color(0.34f, 0.30f, 0.48f));
        bool vis = saveSystem != null && saveSystem.HasVisitedZone(d.zone);
        DrawPill(new Rect(206f, y, 96f, 20f), vis ? "ĐÃ KHÁM PHÁ" : "CHƯA ĐẾN", vis ? new Color(0.18f, 0.54f, 0.34f) : new Color(0.36f, 0.38f, 0.44f));
        y += 28f;

        // Large visual Map Showcase (real isometric diorama preview <-> live 2D minimap radar)
        float previewH = Mathf.Clamp(inner.width * 0.50f, 180f, 250f);
        Rect pvBox = new Rect(0f, y, inner.width, previewH);
        DrawFrame(pvBox, _texStatBg, _texGoldDim, 1.4f);

        bool canShowLive = GameMiniMap25D.Instance != null;
        if (_mapViewMode == 1 && canShowLive)
        {
            Texture2D radar = GameMiniMap25D.Instance.GetOrBakePreviewTexture(d.zone, out bool hasReal);
            if (radar != null)
                GUI.DrawTexture(new Rect(pvBox.x + 2f, pvBox.y + 2f, pvBox.width - 4f, pvBox.height - 4f), radar, ScaleMode.ScaleToFit, false);
            else
                GUI.Label(pvBox, "Chưa dựng dữ liệu bản đồ 2D.", _mutedSt);

            DrawPill(new Rect(pvBox.x + 8f, pvBox.y + 8f, hasReal ? 156f : 148f, 18f),
                hasReal ? "ĐỊA HÌNH 2D THỰC TẾ" : "SƠ ĐỒ BIOME 2D",
                hasReal ? new Color(0.16f, 0.52f, 0.38f, 0.92f) : new Color(0.38f, 0.34f, 0.56f, 0.92f));
        }
        else
        {
            Texture2D art = LoadArchiveMapThumb(d.rootName);
            if (art != null)
                GUI.DrawTexture(new Rect(pvBox.x + 2f, pvBox.y + 2f, pvBox.width - 4f, pvBox.height - 4f), art, ScaleMode.ScaleToFit, false);
            else if (canShowLive)
            {
                Texture2D radar = GameMiniMap25D.Instance.GetOrBakePreviewTexture(d.zone, out _);
                if (radar != null) GUI.DrawTexture(new Rect(pvBox.x + 2f, pvBox.y + 2f, pvBox.width - 4f, pvBox.height - 4f), radar, ScaleMode.ScaleToFit, false);
            }
            else
            {
                GUI.Label(pvBox, "Chưa có ảnh minh họa bản đồ.", _mutedSt);
            }
            DrawPill(new Rect(pvBox.x + 8f, pvBox.y + 8f, 128f, 18f), "ẢNH MINH HỌA MAP", new Color(0.18f, 0.38f, 0.56f, 0.92f));
        }

        if (canShowLive)
        {
            if (GUI.Button(new Rect(pvBox.xMax - 178f, pvBox.y + 6f, 82f, 22f), "Ảnh Map", _mapViewMode == 0 ? _tabSelSt : _tabSt))
                _mapViewMode = 0;
            if (GUI.Button(new Rect(pvBox.xMax - 92f, pvBox.y + 6f, 84f, 22f), "Bản đồ 2D", _mapViewMode == 1 ? _tabSelSt : _tabSt))
                _mapViewMode = 1;
        }

        // Click directly on preview OR press the prominent action button to open exact 1:1 in-game map viewer!
        Rect clickArea = new Rect(pvBox.x, pvBox.y + 30f, pvBox.width, Mathf.Max(20f, pvBox.height - 30f));
        if (GUI.Button(clickArea, GUIContent.none, GUIStyle.none))
        {
            OpenDetailedMapViewer(d);
        }
        y += previewH + 6f;

        if (GUI.Button(new Rect(0f, y, inner.width, 32f), "✦  XEM BẢN ĐỒ CHI TIẾT  (Y hệt trong game  •  Zoom & Di chuyển)", _tabSelSt))
        {
            OpenDetailedMapViewer(d);
        }
        y += 40f;

        y = DrawStatGrid(inner.width, y, new[]
        {
            ("SỐ NPC", d.npcCount.ToString()),
            ("SỐ QUÁI", d.enemyCount.ToString()),
            ("BOSS", d.bossCount.ToString()),
            ("KÍCH THƯỚC", d.sizeTag)
        });

        GUI.Label(new Rect(0f, y, inner.width, 20f), "MÔ TẢ", _rowTitleSt); y += 22f;
        y = DrawWrapped(inner.width, y, d.desc, _labelSt) + 12f;

        GUI.Label(new Rect(0f, y, inner.width, 20f), "CỔNG & LỐI KẾT NỐI", _rowTitleSt); y += 22f;
        y = DrawWrapped(inner.width, y, string.IsNullOrEmpty(d.connections) ? "Chỉ di chuyển qua Trụ dịch chuyển." : d.connections, _mutedSt) + 12f;

        EndDetailScroll(y);
    }

    // ==================== TAB 2: NPCS ====================
    private void DrawNpcsTab(Rect listArea, Rect detailArea, string q)
    {
        var list = new List<NpcRecord>();
        for (int i = 0; i < _npcs.Count; i++)
        {
            NpcRecord n = _npcs[i];
            if (_subFilter == 1 && !n.isCompanion) continue;
            if (_subFilter == 2 && !n.isMerchant) continue;
            if (_subFilter == 3 && n.isFantasia) continue;
            if (_subFilter == 4 && !n.isFantasia) continue;
            if (!Matches(q, n.name, n.role, n.mapName, n.objectName)) continue;
            list.Add(n);
        }

        DrawVirtualizedList(listArea, list.Count, 58f, (idx, row) =>
        {
            NpcRecord n = list[idx];
            bool sel = idx == _selectedIndex;
            DrawFrame(row, sel ? _texCardSel : _texCard, sel ? _texGold : _texBorder, sel ? 1.5f : 1f);
            DrawSpritePortrait(new Rect(row.x + 6f, row.y + 6f, 46f, 46f), n.portrait, n.isCompanion ? _texCyan : _texBorder);
            float rightChips = (n.hasAttackAnim ? 42f : 0f) + (n.hasWalkAnim ? 30f : 0f);
            GUI.Label(new Rect(row.x + 60f, row.y + 6f, row.width - 70f - rightChips, 20f), n.name, _rowTitleSt);
            float cx = row.xMax - 8f;
            if (n.hasAttackAnim) { cx -= 38f; DrawPill(new Rect(cx, row.y + 7f, 38f, 15f), "ĐÁNH", new Color(0.66f, 0.22f, 0.22f)); cx -= 4f; }
            if (n.hasWalkAnim) { cx -= 26f; DrawPill(new Rect(cx, row.y + 7f, 26f, 15f), "ĐI", new Color(0.20f, 0.48f, 0.62f)); }
            GUI.Label(new Rect(row.x + 60f, row.y + 25f, row.width - 70f, 16f), $"{n.role}  •  {n.mapName}", _rowSubSt);
            if (!string.IsNullOrEmpty(n.statsSummary))
                GUI.Label(new Rect(row.x + 60f, row.y + 40f, row.width - 70f, 14f), n.statsSummary, _rowSubSt);
            if (GUI.Button(row, GUIContent.none, GUIStyle.none)) { _selectedIndex = idx; _detailScroll = Vector2.zero; }
        });

        if (list.Count == 0) { DrawEmpty(detailArea, "Không có NPC phù hợp."); return; }
        _selectedIndex = Mathf.Clamp(_selectedIndex, 0, list.Count - 1);
        NpcRecord d = list[_selectedIndex];
        Rect inner = BeginDetailScroll(detailArea);
        float y = 0f;

        DrawSpritePortrait(new Rect(0f, y, 82f, 82f), d.portrait, d.isCompanion ? _texCyan : _texGoldDim);
        GUI.Label(new Rect(96f, y + 2f, inner.width - 96f, 26f), d.name, _detailTitleSt);
        Color roleCol = d.isCompanion ? new Color(0.18f, 0.56f, 0.72f) : (d.isMerchant ? new Color(0.62f, 0.44f, 0.14f) : new Color(0.32f, 0.36f, 0.46f));
        DrawPill(new Rect(96f, y + 32f, 118f, 19f), d.role.ToUpperInvariant(), roleCol);
        GUI.Label(new Rect(96f, y + 55f, inner.width - 96f, 18f), $"Khu vực: {d.mapName}", _labelSt);
        GUI.Label(new Rect(96f, y + 72f, inner.width - 96f, 16f), $"Local: ({d.localPos.x:F2}, {d.localPos.y:F2})  •  ID: {d.objectName}", _mutedSt);
        y += 96f;

        y = DrawAnimationShowcase(inner.width, y, d.portrait, d.walkDirs, d.attackDirs, d.idleDirs, d.hasWalkAnim, d.hasAttackAnim, d.hasMultiDirIdle);

        var tiles = new List<(string, string)>();
        if (d.hp > 0) tiles.Add(("HP ĐẤU", d.hp.ToString()));
        if (d.atk > 0) tiles.Add(("ATK", d.atk.ToString()));
        if (d.moveSpeed > 0.01f) tiles.Add(("TỐC CHẠY", d.moveSpeed.ToString("F2")));
        if (d.interactRadius > 0.01f) tiles.Add(("TẦM TƯƠNG TÁC", $"{d.interactRadius:F2}m"));
        if (tiles.Count > 0) y = DrawStatGrid(inner.width, y, tiles.ToArray());

        if (FriendshipSystem25D.Instance != null)
        {
            var fr = FriendshipSystem25D.Instance.FindFriend(d.objectName)
                ?? FriendshipSystem25D.Instance.FindFriend(d.name);
            if (fr != null)
            {
                GUI.Label(new Rect(0f, y, inner.width, 20f), $"ĐỘ THÂN THIỆN: {fr.affection}  {(fr.invitedToGarden ? "• Đang mời vào Vườn Cây" : "")}", _rowTitleSt);
                y += 24f;
            }
        }

        if (!string.IsNullOrEmpty(d.dialogue))
        {
            GUI.Label(new Rect(0f, y, inner.width, 20f), "THOẠI MẪU", _rowTitleSt); y += 22f;
            y = DrawWrapped(inner.width, y, $"“{d.dialogue}”", _mutedSt) + 12f;
        }
        EndDetailScroll(y);
    }

    // ==================== TAB 3: ENEMIES ====================
    private void DrawEnemiesTab(Rect listArea, Rect detailArea, string q)
    {
        var list = new List<EnemyRecord>();
        for (int i = 0; i < _enemies.Count; i++)
        {
            EnemyRecord e = _enemies[i];
            if (_subFilter == 1 && !e.isBoss) continue;
            if (_subFilter == 2 && (e.isBoss || e.isArena)) continue;
            if (_subFilter == 3 && !e.isArena) continue;
            if (!Matches(q, e.name, e.mapName, e.sourceTag)) continue;
            list.Add(e);
        }

        DrawVirtualizedList(listArea, list.Count, 58f, (idx, row) =>
        {
            EnemyRecord e = list[idx];
            bool sel = idx == _selectedIndex;
            DrawFrame(row, sel ? _texCardSel : _texCard, sel ? (e.isBoss ? _texRed : _texGold) : _texBorder, sel ? 1.5f : 1f);
            DrawSpritePortrait(new Rect(row.x + 6f, row.y + 6f, 46f, 46f), e.sprite, e.isBoss ? _texRed : _texBorder);
            GUI.Label(new Rect(row.x + 60f, row.y + 6f, row.width - 130f, 20f), e.name + (e.spawnCount > 1 ? $"  ×{e.spawnCount}" : ""), _rowTitleSt);
            DrawPill(new Rect(row.xMax - 68f, row.y + 7f, 60f, 16f), e.isBoss ? "BOSS" : (e.isArena ? "ARENA" : "QUÁI"), e.isBoss ? new Color(0.76f, 0.16f, 0.16f) : (e.isArena ? new Color(0.62f, 0.36f, 0.14f) : new Color(0.32f, 0.42f, 0.36f)));
            GUI.Label(new Rect(row.x + 60f, row.y + 26f, row.width - 70f, 16f), $"HP {e.maxHp}  •  ATK {e.attackDamage}  •  +{e.expReward} EXP / +{e.goldReward} G", _rowSubSt);
            GUI.Label(new Rect(row.x + 60f, row.y + 41f, row.width - 70f, 14f), e.mapName, _rowSubSt);
            if (GUI.Button(row, GUIContent.none, GUIStyle.none)) { _selectedIndex = idx; _detailScroll = Vector2.zero; }
        });

        if (list.Count == 0) { DrawEmpty(detailArea, "Không có kẻ địch phù hợp."); return; }
        _selectedIndex = Mathf.Clamp(_selectedIndex, 0, list.Count - 1);
        EnemyRecord d = list[_selectedIndex];
        Rect inner = BeginDetailScroll(detailArea);
        float y = 0f;

        DrawSpritePortrait(new Rect(0f, y, 86f, 86f), d.sprite, d.isBoss ? _texRed : _texGoldDim);
        GUI.Label(new Rect(100f, y + 2f, inner.width - 100f, 26f), d.name, _detailTitleSt);
        DrawPill(new Rect(100f, y + 32f, 88f, 19f), d.isBoss ? "BOSS" : (d.isArena ? "ĐẤU TRƯỜNG" : "QUÁI THƯỜNG"), d.isBoss ? new Color(0.76f, 0.16f, 0.16f) : (d.isArena ? new Color(0.64f, 0.38f, 0.14f) : new Color(0.28f, 0.44f, 0.34f)));
        GUI.Label(new Rect(100f, y + 56f, inner.width - 100f, 18f), $"Bản đồ: {d.mapName}", _labelSt);
        GUI.Label(new Rect(100f, y + 73f, inner.width - 100f, 16f), $"Số lượng: {d.spawnCount} cá thể  •  Đòn: {d.attackVerb}", _mutedSt);
        y += 98f;

        y = DrawAnimationShowcase(inner.width, y, d.sprite, d.walkDirs, d.attackDirs, null, d.hasWalkAnim, d.hasAttackAnim, false);

        y = DrawStatGrid(inner.width, y, new[]
        {
            ("MÁU (HP)", d.maxHp.ToString("N0")),
            ("TẤN CÔNG", d.attackDamage.ToString("N0")),
            ("EXP THƯỞNG", d.expReward > 0 ? $"+{d.expReward:N0}" : "—"),
            ("VÀNG (G)", d.goldReward > 0 ? $"+{d.goldReward:N0} G" : "—"),
        });
        y = DrawStatGrid(inner.width, y, new[]
        {
            ("TỐC CHẠY", d.moveSpeed > 0f ? d.moveSpeed.ToString("F2") : "—"),
            ("TẦM PHÁT HIỆN", d.aggroRadius > 0f ? $"{d.aggroRadius:F1}m" : "—"),
            ("TẦM ĐÁNH", d.biteRadius > 0f ? $"{d.biteRadius:F2}m" : "—"),
            ("HỒI CHIÊU", d.biteCooldown > 0f ? $"{d.biteCooldown:F2}s" : "—"),
        });

        string resp = d.respawnMax > d.respawnMin + 0.1f
            ? $"{d.respawnMin:F0}s – {d.respawnMax:F0}s"
            : (d.respawnMin > 0f ? $"{d.respawnMin:F0}s" : "Khi thách đấu lại");
        GUI.Label(new Rect(0f, y, inner.width, 20f), $"THỜI GIAN HỒI SINH: {resp}", _rowTitleSt); y += 26f;
        GUI.Label(new Rect(0f, y, inner.width, 20f), $"Phân loại: {d.sourceTag}", _mutedSt); y += 22f;
        EndDetailScroll(y);
    }

    // ==================== TAB 4: EQUIPMENT & WEAPONS ====================
    private void DrawEquipTab(Rect listArea, Rect detailArea, string q)
    {
        var list = new List<EquipRecord>();
        for (int i = 0; i < _equips.Count; i++)
        {
            EquipRecord e = _equips[i];
            if (_subFilter == 1 && e.category != PlayerInventoryStatus25D.ItemCategory.Weapon) continue;
            if (_subFilter == 2 && e.category != PlayerInventoryStatus25D.ItemCategory.Armor) continue;
            if (_subFilter == 3 && e.category != PlayerInventoryStatus25D.ItemCategory.Shield) continue;
            if (_subFilter == 4 && e.category != PlayerInventoryStatus25D.ItemCategory.Helmet) continue;
            if (_subFilter == 5 && e.category != PlayerInventoryStatus25D.ItemCategory.Accessory) continue;
            if (!Matches(q, e.name, e.description, EquipmentCatalog25D.GetCategoryLabel(e.category))) continue;
            list.Add(e);
        }

        DrawVirtualizedList(listArea, list.Count, 58f, (idx, row) =>
        {
            EquipRecord e = list[idx];
            bool sel = idx == _selectedIndex;
            DrawFrame(row, sel ? _texCardSel : _texCard, sel ? _texGold : _texBorder, sel ? 1.5f : 1f);
            DrawIconBox(new Rect(row.x + 6f, row.y + 6f, 46f, 46f), e.icon, _texBorder);
            GUI.Label(new Rect(row.x + 60f, row.y + 6f, row.width - 140f, 20f), e.name, _rowTitleSt);
            DrawPill(new Rect(row.xMax - 82f, row.y + 7f, 74f, 16f), EquipmentCatalog25D.GetRarityLabel(e.rarity), EquipmentCatalog25D.GetRarityColor(e.rarity) * 0.72f);
            GUI.Label(new Rect(row.x + 60f, row.y + 26f, row.width - 70f, 16f), $"{EquipmentCatalog25D.GetCategoryLabel(e.category)}  •  {(e.priceGold > 0 ? $"{e.priceGold:N0} G" : "Nhặt trong nhà")}", _rowSubSt);
            GUI.Label(new Rect(row.x + 60f, row.y + 41f, row.width - 70f, 14f), BuildEquipInlineStats(e), _rowSubSt);
            if (GUI.Button(row, GUIContent.none, GUIStyle.none)) { _selectedIndex = idx; _detailScroll = Vector2.zero; }
        });

        if (list.Count == 0) { DrawEmpty(detailArea, "Không có trang bị phù hợp."); return; }
        _selectedIndex = Mathf.Clamp(_selectedIndex, 0, list.Count - 1);
        EquipRecord d = list[_selectedIndex];
        Rect inner = BeginDetailScroll(detailArea);
        float y = 0f;

        DrawIconBox(new Rect(0f, y, 88f, 88f), d.icon, _texGoldDim);
        GUI.Label(new Rect(102f, y + 4f, inner.width - 102f, 28f), d.name, _detailTitleSt);
        DrawPill(new Rect(102f, y + 36f, 92f, 20f), EquipmentCatalog25D.GetRarityLabel(d.rarity), EquipmentCatalog25D.GetRarityColor(d.rarity) * 0.78f);
        DrawPill(new Rect(200f, y + 36f, 90f, 20f), EquipmentCatalog25D.GetCategoryLabel(d.category), new Color(0.28f, 0.36f, 0.50f));
        GUI.Label(new Rect(102f, y + 63f, inner.width - 102f, 20f), d.priceGold > 0 ? $"Giá mua: {d.priceGold:N0} G (Lò Rèn)" : "Nhặt miễn phí trong căn hộ chính", _labelSt);
        y += 102f;

        var tiles = new List<(string, string)>();
        if (d.atk != 0) tiles.Add(("TẤN CÔNG", $"+{d.atk}"));
        if (d.def != 0) tiles.Add(("PHÒNG THỦ", $"+{d.def}"));
        if (d.maxHp != 0) tiles.Add(("MÁU TỐI ĐA", $"+{d.maxHp}"));
        if (d.maxMp != 0) tiles.Add(("MP TỐI ĐA", $"+{d.maxMp}"));
        if (d.blockChance != 0) tiles.Add(("ĐỠ ĐÒN", $"+{d.blockChance}%"));
        if (d.critChance != 0) tiles.Add(("CHÍ MẠNG", $"+{d.critChance}%"));
        if (d.moveSpeed != 0) tiles.Add(("TỐC CHẠY", $"+{d.moveSpeed}%"));
        if (tiles.Count > 0) y = DrawStatGrid(inner.width, y, tiles.ToArray());

        GUI.Label(new Rect(0f, y, inner.width, 20f), "MÔ TẢ", _rowTitleSt); y += 22f;
        y = DrawWrapped(inner.width, y, d.description, _labelSt) + 12f;
        EndDetailScroll(y);
    }

    // ==================== TAB 5: ITEMS ====================
    private void DrawItemsTab(Rect listArea, Rect detailArea, string q)
    {
        var list = new List<ItemRecord>();
        for (int i = 0; i < _items.Count; i++)
        {
            ItemRecord it = _items[i];
            if (_subFilter == 1 && it.group != "Thuốc & Hồi phục") continue;
            if (_subFilter == 2 && it.group != "Đồ ăn / Tạp hoá") continue;
            if (_subFilter == 3 && it.group != "Nông sản") continue;
            if (!Matches(q, it.name, it.source, it.description)) continue;
            list.Add(it);
        }

        DrawVirtualizedList(listArea, list.Count, 56f, (idx, row) =>
        {
            ItemRecord it = list[idx];
            bool sel = idx == _selectedIndex;
            DrawFrame(row, sel ? _texCardSel : _texCard, sel ? _texGold : _texBorder, sel ? 1.5f : 1f);
            DrawIconBox(new Rect(row.x + 6f, row.y + 6f, 44f, 44f), it.icon, _texBorder);
            GUI.Label(new Rect(row.x + 58f, row.y + 6f, row.width - 68f, 20f), it.name, _rowTitleSt);
            GUI.Label(new Rect(row.x + 58f, row.y + 26f, row.width - 68f, 16f), $"{it.source}  •  {it.priceLabel}", _rowSubSt);
            if (GUI.Button(row, GUIContent.none, GUIStyle.none)) { _selectedIndex = idx; _detailScroll = Vector2.zero; }
        });

        if (list.Count == 0) { DrawEmpty(detailArea, "Không có vật phẩm phù hợp."); return; }
        _selectedIndex = Mathf.Clamp(_selectedIndex, 0, list.Count - 1);
        ItemRecord d = list[_selectedIndex];
        Rect inner = BeginDetailScroll(detailArea);
        float y = 0f;

        DrawIconBox(new Rect(0f, y, 82f, 82f), d.icon, _texGreen);
        GUI.Label(new Rect(96f, y + 4f, inner.width - 96f, 28f), d.name, _detailTitleSt);
        DrawPill(new Rect(96f, y + 36f, 118f, 20f), d.group.ToUpperInvariant(), new Color(0.22f, 0.48f, 0.36f));
        GUI.Label(new Rect(96f, y + 62f, inner.width - 96f, 18f), $"Nguồn: {d.source}  •  {d.priceLabel}", _labelSt);
        y += 96f;

        var tiles = new List<(string, string)>();
        if (d.healHp > 0) tiles.Add(("HỒI HP", $"+{d.healHp}"));
        if (d.restoreMp > 0) tiles.Add(("HỒI MP", $"+{d.restoreMp}"));
        if (d.restoreStamina > 0) tiles.Add(("THỂ LỰC", $"+{d.restoreStamina}"));
        if (d.restoreHunger > 0) tiles.Add(("ĐỘ NO", $"+{d.restoreHunger}"));
        if (d.sellGold > 0) tiles.Add(("GIÁ BÁN", $"{d.sellGold} G"));
        if (tiles.Count > 0) y = DrawStatGrid(inner.width, y, tiles.ToArray());

        GUI.Label(new Rect(0f, y, inner.width, 20f), "MÔ TẢ", _rowTitleSt); y += 22f;
        y = DrawWrapped(inner.width, y, d.description, _labelSt) + 12f;
        EndDetailScroll(y);
    }

    // ==================== TAB 6: SKILLS ====================
    private void DrawSkillsTab(Rect listArea, Rect detailArea, string q)
    {
        var list = new List<PlayerSkillSystem25D.SkillDef>();
        for (int i = 0; i < PlayerSkillSystem25D.SkillDefs.Length; i++)
        {
            var s = PlayerSkillSystem25D.SkillDefs[i];
            if (!Matches(q, s.name, s.shortDesc, s.id)) continue;
            list.Add(s);
        }

        DrawVirtualizedList(listArea, list.Count, 58f, (idx, row) =>
        {
            var s = list[idx];
            bool sel = idx == _selectedIndex;
            DrawFrame(row, sel ? _texCardSel : _texCard, sel ? _texCyan : _texBorder, sel ? 1.5f : 1f);
            Texture2D ic = Resources.Load<Texture2D>(s.iconResourcePath);
            DrawIconBox(new Rect(row.x + 6f, row.y + 6f, 46f, 46f), ic, _texCyan);
            GUI.Label(new Rect(row.x + 60f, row.y + 6f, row.width - 68f, 20f), $"[{s.hotkeyNum}] {s.name}", _rowTitleSt);
            GUI.Label(new Rect(row.x + 60f, row.y + 26f, row.width - 68f, 16f), $"{s.mpCost} MP  •  CD {s.cooldown:F1}s  •  Mở: Lv.{s.unlockLevel}", _rowSubSt);
            GUI.Label(new Rect(row.x + 60f, row.y + 41f, row.width - 68f, 14f), s.starterUnlocked ? "Kỹ năng khởi đầu" : $"Mở bằng 1 SP hoặc {s.unlockGoldCost} G", _rowSubSt);
            if (GUI.Button(row, GUIContent.none, GUIStyle.none)) { _selectedIndex = idx; _detailScroll = Vector2.zero; }
        });

        if (list.Count == 0) { DrawEmpty(detailArea, "Không có kỹ năng phù hợp."); return; }
        _selectedIndex = Mathf.Clamp(_selectedIndex, 0, list.Count - 1);
        var d = list[_selectedIndex];
        Rect inner = BeginDetailScroll(detailArea);
        float y = 0f;

        Texture2D dic = Resources.Load<Texture2D>(d.iconResourcePath);
        DrawIconBox(new Rect(0f, y, 86f, 86f), dic, _texCyan);
        GUI.Label(new Rect(100f, y + 4f, inner.width - 100f, 28f), $"[{d.hotkeyNum}] {d.name}", _detailTitleSt);
        DrawPill(new Rect(100f, y + 36f, 108f, 20f), d.starterUnlocked ? "KHỞI ĐẦU" : $"MỞ TẠI LV.{d.unlockLevel}", d.starterUnlocked ? new Color(0.20f, 0.54f, 0.36f) : new Color(0.58f, 0.38f, 0.14f));
        GUI.Label(new Rect(100f, y + 62f, inner.width - 100f, 18f), "Yêu cầu: Đã từng đến Fantasia để kích hoạt", _mutedSt);
        y += 100f;

        y = DrawStatGrid(inner.width, y, new[]
        {
            ("TIÊU HAO MP", $"{d.mpCost} MP"),
            ("HỒI CHIÊU", $"{d.cooldown:F1}s"),
            ("CẤP TỐI ĐA", $"Lv.{PlayerSkillSystem25D.MaxSkillLevel}"),
            ("MỞ KHÓA", d.starterUnlocked ? "Miễn phí" : $"{d.unlockGoldCost} G / 1 SP")
        });

        GUI.Label(new Rect(0f, y, inner.width, 20f), "MÔ TẢ KỸ NĂNG", _rowTitleSt); y += 22f;
        y = DrawWrapped(inner.width, y, d.shortDesc, _labelSt) + 12f;

        GUI.Label(new Rect(0f, y, inner.width, 20f), "HIỆU QUẢ THEO CẤP (Lv.1 → Lv.5)", _rowTitleSt); y += 24f;
        for (int lv = 1; lv <= PlayerSkillSystem25D.MaxSkillLevel; lv++)
        {
            string eff = _skillSys != null ? _skillSys.GetScaledEffectLabel(d, lv) : "";
            DrawFrame(new Rect(0f, y, inner.width, 24f), _texStatBg, _texBorder, 1f);
            GUI.Label(new Rect(10f, y + 3f, 52f, 18f), $"Lv.{lv}", _rowTitleSt);
            GUI.Label(new Rect(64f, y + 3f, inner.width - 74f, 18f), eff, _labelSt);
            y += 28f;
        }
        EndDetailScroll(y);
    }

    // ==================== LIVE DATA SCANNING ====================
    public void RebuildCatalogs()
    {
        _maps.Clear();
        _npcs.Clear();
        _enemies.Clear();
        _equips.Clear();
        _items.Clear();
        _totalEnemyInstances = 0;
        _skillSys = UnityEngine.Object.FindAnyObjectByType<PlayerSkillSystem25D>(FindObjectsInactive.Include);
        FantasiaReserveVaultMap25D vaultMap = UnityEngine.Object.FindAnyObjectByType<FantasiaReserveVaultMap25D>(FindObjectsInactive.Include);
        if (vaultMap != null) vaultMap.EnsureExtraVaultNPCs();
        AssignedNpcSpawner25D.EnsureAssignedNpcs();

        ScanEnemies();
        ScanNpcs();
        BuildMaps();
        BuildEquipment();
        BuildItems();
        _loaded = true;
    }

    private void BuildMaps()
    {
        var nodes = GameMiniMap25D.WorldNodes;
        var edges = GameMiniMap25D.WorldEdges;

        var npcByMap = new Dictionary<string, int>();
        var enemyByMap = new Dictionary<string, int>();
        var bossByMap = new Dictionary<string, int>();

        for (int i = 0; i < _npcs.Count; i++)
        {
            string k = _npcs[i].mapName;
            npcByMap[k] = npcByMap.TryGetValue(k, out int c) ? c + 1 : 1;
        }
        for (int i = 0; i < _enemies.Count; i++)
        {
            string k = _enemies[i].mapName;
            enemyByMap[k] = enemyByMap.TryGetValue(k, out int c) ? c + _enemies[i].spawnCount : _enemies[i].spawnCount;
            if (_enemies[i].isBoss)
                bossByMap[k] = bossByMap.TryGetValue(k, out int b) ? b + _enemies[i].spawnCount : _enemies[i].spawnCount;
        }

        for (int i = 0; i < nodes.Length; i++)
        {
            var n = nodes[i];
            string fullName = ZoneTransitionManager25D.GetZoneDisplayName(n.zone);
            var conns = new List<string>();
            for (int e = 0; e < edges.Length; e++)
            {
                if (edges[e].a == n.zone) conns.Add(ZoneTransitionManager25D.GetZoneDisplayName(edges[e].b));
                else if (edges[e].b == n.zone) conns.Add(ZoneTransitionManager25D.GetZoneDisplayName(edges[e].a));
            }
            npcByMap.TryGetValue(fullName, out int nc);
            enemyByMap.TryGetValue(fullName, out int ec);
            bossByMap.TryGetValue(fullName, out int bc);
            _maps.Add(new MapRecord
            {
                zone = n.zone,
                name = fullName,
                shortName = n.shortName,
                rootName = n.rootName,
                isFantasia = n.isFantasia,
                sizeTag = n.sizeTag,
                desc = n.desc,
                npcCount = nc,
                enemyCount = ec,
                bossCount = bc,
                connections = string.Join("  •  ", conns)
            });
        }
    }

    private void ScanEnemies()
    {
        var grouped = new Dictionary<string, EnemyRecord>();

        WolfEnemy25D[] wolves = UnityEngine.Object.FindObjectsByType<WolfEnemy25D>(FindObjectsInactive.Include);
        for (int i = 0; i < wolves.Length; i++)
        {
            WolfEnemy25D w = wolves[i];
            if (w == null) continue;
            string mapName = ResolveZoneDisplayName(w.transform, out _);
            int mhp = GameSaveSystem25D.ScaleEnemyHp(GetInt(w, "maxHp", w.BaseMaxHp));
            int atk = GameSaveSystem25D.ScaleEnemyAtk(GetInt(w, "attackDamage", w.BaseAttackDamage));
            int exp = GetInt(w, "expReward", 25);
            int gold = GetInt(w, "goldReward", 50);
            float spd = GetFloat(w, "moveSpeed", 1.45f);
            float aggro = GetFloat(w, "aggroRadius", 3.2f);
            float biteR = GetFloat(w, "biteRadius", 0.68f);
            float biteCd = GetFloat(w, "biteCooldown", 1.35f);
            float rMin = GetFloat(w, "respawnSeconds", 15f);
            float rMax = GetFloat(w, "respawnMaxSeconds", 0f);
            string verb = GetStr(w, "attackVerb", "tấn công");
            bool boss = GetBool(w, "isBoss", w.IsBoss);

            _totalEnemyInstances++;
            string key = $"{mapName}|{w.EnemyName}|{mhp}|{atk}|{boss}";
            if (grouped.TryGetValue(key, out EnemyRecord ex))
            {
                ex.spawnCount++;
                continue;
            }
            SpriteRenderer sr = w.SpriteRenderer != null ? w.SpriteRenderer : w.GetComponentInChildren<SpriteRenderer>(true);
            CaptureAnimSets(w, out Sprite[][] wDirs, out Sprite[][] aDirs, out _, out bool hasW, out bool hasA, out _);
            grouped[key] = new EnemyRecord
            {
                name = w.EnemyName,
                mapName = mapName,
                isBoss = boss,
                isArena = false,
                spawnCount = 1,
                maxHp = mhp,
                attackDamage = atk,
                expReward = exp,
                goldReward = gold,
                moveSpeed = spd,
                aggroRadius = aggro,
                biteRadius = biteR,
                biteCooldown = biteCd,
                respawnMin = rMin,
                respawnMax = rMax,
                attackVerb = verb,
                sprite = sr != null ? sr.sprite : FirstAnySprite(wDirs),
                walkDirs = wDirs,
                attackDirs = aDirs,
                hasWalkAnim = hasW,
                hasAttackAnim = hasA,
                sourceTag = "Quái bản đồ (WolfEnemy25D)"
            };
        }

        // Also scan ArenaLeaderRebeccaNPC25D roster fighters (e.g. Gladiator, Tiger, Rebecca!)
        ArenaLeaderRebeccaNPC25D[] leaders = UnityEngine.Object.FindObjectsByType<ArenaLeaderRebeccaNPC25D>(FindObjectsInactive.Include);
        for (int i = 0; i < leaders.Length; i++)
        {
            var l = leaders[i];
            if (l == null) continue;
            string mapName = ResolveZoneDisplayName(l.transform, out _);
            SpriteRenderer lsr = l.SpriteRenderer != null ? l.SpriteRenderer : l.GetComponentInChildren<SpriteRenderer>(true);
            string rebeccaName = GetStr(l, "npcName", "Rebecca");
            int selfHp = GameSaveSystem25D.ScaleEnemyHp(GetInt(l, "selfDuelHp", 160));
            int selfAtk = GameSaveSystem25D.ScaleEnemyAtk(GetInt(l, "selfDuelAttack", 16));
            int selfExp = GetInt(l, "selfDuelExpReward", 90);
            int selfGold = GetInt(l, "selfDuelGoldReward", 150);
            CaptureAnimSets(l, out Sprite[][] rwDirs, out Sprite[][] raDirs, out _, out bool rHasW, out bool rHasA, out _);
            grouped[$"{mapName}|{rebeccaName}|self"] = new EnemyRecord
            {
                name = $"{rebeccaName} (Thách đấu)",
                mapName = mapName,
                isBoss = true,
                isArena = true,
                spawnCount = 1,
                maxHp = selfHp,
                attackDamage = selfAtk,
                expReward = selfExp,
                goldReward = selfGold,
                moveSpeed = GetFloat(l, "selfDuelSpeed", 2.0f),
                aggroRadius = 0f,
                biteRadius = 1.0f,
                biteCooldown = 1.15f,
                attackVerb = "đánh kiếm",
                sprite = lsr != null ? lsr.sprite : FirstAnySprite(rwDirs),
                walkDirs = rwDirs,
                attackDirs = raDirs,
                hasWalkAnim = rHasW,
                hasAttackAnim = rHasA,
                sourceTag = "Thủ lĩnh Đấu trường"
            };
            _totalEnemyInstances++;

            // Inspect serialized fighters[] array inside Rebecca NPC
            FieldInfo ff = l.GetType().GetField("fighters", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (ff != null && ff.GetValue(l) is Array arr)
            {
                for (int k = 0; k < arr.Length; k++)
                {
                    object f = arr.GetValue(k);
                    if (f == null) continue;
                    string fn = GetStr(f, "displayName", "");
                    if (string.IsNullOrEmpty(fn)) continue;
                    int fh = GameSaveSystem25D.ScaleEnemyHp(GetInt(f, "maxHp", 120));
                    int fa = GameSaveSystem25D.ScaleEnemyAtk(GetInt(f, "attackDamage", 12));
                    float fspd = GetFloat(f, "moveSpeed", 1.95f);
                    CaptureAnimSets(f, out Sprite[][] fwDirs, out Sprite[][] faDirs, out _, out bool fHasW, out bool fHasA, out _);
                    Sprite fspr = FirstSprite(f, "walkSE") ?? FirstAnySprite(fwDirs);
                    grouped[$"{mapName}|{fn}|arena"] = new EnemyRecord
                    {
                        name = fn,
                        mapName = mapName,
                        isBoss = fn.ToLowerInvariant().Contains("hổ") || fn.ToLowerInvariant().Contains("boss"),
                        isArena = true,
                        spawnCount = 1,
                        maxHp = fh,
                        attackDamage = fa,
                        expReward = GetInt(f, "expReward", 60),
                        goldReward = GetInt(f, "goldReward", 100),
                        moveSpeed = fspd,
                        aggroRadius = 0f,
                        biteRadius = 0.95f,
                        biteCooldown = 1.15f,
                        attackVerb = "tấn công",
                        sprite = fspr,
                        walkDirs = fwDirs,
                        attackDirs = faDirs,
                        hasWalkAnim = fHasW,
                        hasAttackAnim = fHasA,
                        sourceTag = "Đấu sĩ Đấu trường"
                    };
                    _totalEnemyInstances++;
                }
            }
        }

        _enemies.AddRange(grouped.Values);
        _enemies.Sort((a, b) =>
        {
            if (a.isBoss != b.isBoss) return b.isBoss.CompareTo(a.isBoss);
            int c = b.maxHp.CompareTo(a.maxHp);
            return c != 0 ? c : string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase);
        });
    }

    private void ScanNpcs()
    {
        var seenGos = new HashSet<GameObject>();
        MonoBehaviour[] all = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include);
        for (int i = 0; i < all.Length; i++)
        {
            MonoBehaviour mb = all[i];
            if (mb == null || mb is WolfEnemy25D || mb is ArenaGladiatorDuelist25D) continue;
            string tName = mb.GetType().Name;
            if (!IsNpcScriptName(tName)) continue;
            if (!seenGos.Add(mb.gameObject)) continue;

            string mapName = ResolveZoneDisplayName(mb.transform, out bool isFantasia);
            string disp = FirstNonEmpty(
                GetStr(mb, "npcName", ""),
                GetStr(mb, "npcDisplayName", ""),
                GetStr(mb, "displayName", ""),
                GetStr(mb, "promptLabel", "").Replace("[E]", "").Trim(),
                mb.gameObject.name.Replace("_NPC", "").Replace("_", " "));

            string role = ClassifyNpcRole(tName, out bool isComp, out bool isMerch);
            SpriteRenderer sr = mb.GetComponentInChildren<SpriteRenderer>(true);
            Sprite portrait = NpcAvatarLoader25D.GetCustomAvatar(mb.gameObject.name);
            if (portrait == null && mb is CompanionNPC25D comp) portrait = comp.GetPortraitSprite();
            if (portrait == null && sr != null) portrait = sr.sprite;

            int hp = GetInt(mb, "duelMaxHp", 0);
            int atk = GetInt(mb, "attackDamage", 0);
            float spd = GetFloat(mb, "moveSpeed", 0f);
            float ir = GetFloat(mb, "interactRadius", 0f);

            string statsLine = "";
            if (mb is CompanionNPC25D hc && hc.IsHealerOnly) statsLine = $"Hồi +{hc.HealAmount} HP (Không đánh)";
            else if (hp > 0 && atk > 0) statsLine = $"HP {hp} • ATK {atk}";
            else if (hp > 0) statsLine = $"HP {hp}";
            else if (atk > 0) statsLine = $"ATK {atk}";
            else if (spd > 0.01f) statsLine = $"Tốc chạy {spd:F2}";

            CaptureAnimSets(mb, out Sprite[][] nwDirs, out Sprite[][] naDirs, out Sprite[] nIdleDirs, out bool nHasW, out bool nHasA, out bool nHasMulti);
            string dlg = FirstDialogue(mb);
            _npcs.Add(new NpcRecord
            {
                name = disp,
                objectName = mb.gameObject.name,
                role = role,
                mapName = mapName,
                isFantasia = isFantasia,
                localPos = new Vector2(mb.transform.localPosition.x, mb.transform.localPosition.y),
                portrait = portrait ?? FirstAnySprite(nwDirs),
                walkDirs = nwDirs,
                attackDirs = naDirs,
                idleDirs = nIdleDirs,
                hasWalkAnim = nHasW,
                hasAttackAnim = nHasA,
                hasMultiDirIdle = nHasMulti,
                statsSummary = statsLine,
                dialogue = dlg,
                hp = hp,
                atk = atk,
                moveSpeed = spd,
                interactRadius = ir,
                isCompanion = isComp,
                isMerchant = isMerch
            });
        }

        _npcs.Sort((a, b) =>
        {
            if (a.isCompanion != b.isCompanion) return b.isCompanion.CompareTo(a.isCompanion);
            if (a.isMerchant != b.isMerchant) return b.isMerchant.CompareTo(a.isMerchant);
            int mc = string.Compare(a.mapName, b.mapName, StringComparison.OrdinalIgnoreCase);
            return mc != 0 ? mc : string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase);
        });
    }

    private void BuildEquipment()
    {
        // Starter kitchen knife pickup inside MainHouse
        Texture2D knifeIcon = PlayerInventoryStatus25D.ResolveItemIconFallback("knife");
        _equips.Add(new EquipRecord
        {
            id = "knife",
            name = "Dao bếp",
            category = PlayerInventoryStatus25D.ItemCategory.Weapon,
            rarity = EquipmentCatalog25D.Rarity.Common,
            priceGold = 0,
            atk = 12,
            description = "Con dao sắc lấy từ trong căn hộ chính. Trang bị trong túi đồ [I] để tăng sát thương và chém quái.",
            icon = knifeIcon
        });

        for (int i = 0; i < EquipmentCatalog25D.AllEntries.Length; i++)
        {
            var e = EquipmentCatalog25D.AllEntries[i];
            _equips.Add(new EquipRecord
            {
                id = e.id,
                name = e.displayName,
                category = e.category,
                rarity = e.rarity,
                priceGold = e.priceGold,
                atk = e.attackBonus,
                def = e.defenseBonus,
                maxHp = e.maxHpBonus,
                maxMp = e.maxMpBonus,
                blockChance = e.blockChanceBonus,
                critChance = e.critChanceBonus,
                moveSpeed = e.moveSpeedBonus,
                description = e.description,
                icon = Resources.Load<Texture2D>(e.iconResourcePath)
            });
        }
    }

    private void BuildItems()
    {
        var seen = new HashSet<string>();
        void AddItem(ItemRecord r)
        {
            if (string.IsNullOrEmpty(r.id) || !seen.Add(r.id)) return;
            if (r.icon == null) r.icon = PlayerInventoryStatus25D.ResolveItemIconFallback(r.id);
            _items.Add(r);
        }

        // 1. Potions (live catalog if found, else exact defaults from PotionMerchantNPC25D)
        bool foundPotions = false;
        PotionMerchantNPC25D pm = UnityEngine.Object.FindAnyObjectByType<PotionMerchantNPC25D>(FindObjectsInactive.Include);
        if (pm != null)
        {
            FieldInfo f = pm.GetType().GetField("catalog", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (f != null && f.GetValue(pm) is PotionMerchantNPC25D.PotionOffer[] arr && arr.Length > 0)
            {
                foundPotions = true;
                for (int i = 0; i < arr.Length; i++)
                {
                    var o = arr[i];
                    if (o == null) continue;
                    AddItem(new ItemRecord
                    {
                        id = o.id, name = o.displayName, source = "Thương nhân Thuốc", group = "Thuốc & Hồi phục",
                        description = o.description, priceLabel = $"{o.priceGold:N0} G",
                        healHp = o.healHp, restoreStamina = o.restoreStamina, restoreHunger = o.restoreHunger, icon = o.icon
                    });
                }
            }
        }
        if (!foundPotions)
        {
            AddItem(new ItemRecord { id = "hp_potion_small", name = "Bình Máu Nhỏ", source = "Thương nhân Thuốc", group = "Thuốc & Hồi phục", description = "Hồi phục 40 HP ngay lập tức.", priceLabel = "25 G", healHp = 40 });
            AddItem(new ItemRecord { id = "hp_potion_medium", name = "Bình Máu Trung", source = "Thương nhân Thuốc", group = "Thuốc & Hồi phục", description = "Hồi phục 90 HP.", priceLabel = "55 G", healHp = 90 });
            AddItem(new ItemRecord { id = "hp_potion_large", name = "Bình Máu Đại", source = "Thương nhân Thuốc", group = "Thuốc & Hồi phục", description = "Hồi phục 180 HP.", priceLabel = "110 G", healHp = 180 });
            AddItem(new ItemRecord { id = "stamina_potion", name = "Bình Thể Lực", source = "Thương nhân Thuốc", group = "Thuốc & Hồi phục", description = "Hồi phục 60 Thể lực (TL).", priceLabel = "35 G", restoreStamina = 60 });
        }

        // 2. Grocery shop items (live scanned from SampleScene ShopNPC25D)
        ShopNPC25D[] shops = UnityEngine.Object.FindObjectsByType<ShopNPC25D>(FindObjectsInactive.Include);
        for (int s = 0; s < shops.Length; s++)
        {
            FieldInfo f = shops[s].GetType().GetField("catalog", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (f != null && f.GetValue(shops[s]) is ShopNPC25D.ShopItem[] arr)
            {
                for (int i = 0; i < arr.Length; i++)
                {
                    var o = arr[i];
                    if (o == null) continue;
                    AddItem(new ItemRecord
                    {
                        id = o.id, name = o.displayName, source = "Tiệm tạp hoá", group = "Đồ ăn / Tạp hoá",
                        description = o.description, priceLabel = $"{o.price:N0}đ",
                        healHp = o.healHp, restoreStamina = o.restoreStamina, restoreHunger = o.restoreHunger, icon = o.icon
                    });
                }
            }
        }

        // 3. Farmer village rations
        AddItem(new ItemRecord { id = "wheat_bread", name = "Cơm nắm muối vừng", source = "Nông dân Làng Khởi Đầu", group = "Đồ ăn / Tạp hoá", description = "Cơm nắm dẻo thơm hương lúa mới.", priceLabel = "15 G", healHp = 15, restoreHunger = 35 });
        AddItem(new ItemRecord { id = "fresh_wheat_ration", name = "Xôi nếp làng", source = "Nông dân Làng Khởi Đầu", group = "Đồ ăn / Tạp hoá", description = "Xôi nếp gạo mới giúp hồi sức nhanh.", priceLabel = "25 G", restoreStamina = 25, restoreHunger = 50 });
        AddItem(new ItemRecord { id = "village_food_basket", name = "Giỏ lương thực làng", source = "Nông dân Làng Khởi Đầu", group = "Đồ ăn / Tạp hoá", description = "Đầy đủ bánh mì, trái cây và nước suối.", priceLabel = "45 G", healHp = 50, restoreStamina = 40, restoreHunger = 80 });

        // 4. Garden crops & forage
        for (int i = 0; i < FantasiaGardenMap25D.Crops.Length; i++)
        {
            var c = FantasiaGardenMap25D.Crops[i];
            AddItem(new ItemRecord
            {
                id = c.id, name = c.displayName, source = "Vườn Cây (Trồng trọt)", group = "Nông sản",
                description = $"Thời gian lớn: {c.growSeconds:0}s. Hạt giống {c.seedCostGold} G.",
                priceLabel = $"Giống {c.seedCostGold} G / Bán {c.sellPriceGold} G",
                sellGold = c.sellPriceGold, healHp = c.healHp, restoreStamina = c.restoreStamina, restoreHunger = c.restoreHunger,
                icon = Resources.Load<Texture2D>(c.iconRes)
            });
        }
        AddItem(new ItemRecord { id = "red_berry", name = "Quả mọng đỏ", source = "Vườn Cây (Hái lượm)", group = "Nông sản", description = "Quả mọng đỏ mọc trên bụi cây trong Vườn Cây.", priceLabel = "Miễn phí / Bán 14 G", sellGold = 14, healHp = 18, restoreStamina = 12, restoreHunger = 18, icon = Resources.Load<Texture2D>("FantasiaGarden/icon_red_berry") });
        AddItem(new ItemRecord { id = "garden_apple", name = "Táo ngọt vườn", source = "Vườn Cây (Hái lượm)", group = "Nông sản", description = "Táo chín mọng thu hoạch từ cây táo Vườn Cây.", priceLabel = "Miễn phí / Bán 18 G", sellGold = 18, healHp = 28, restoreStamina = 10, restoreHunger = 24, icon = Resources.Load<Texture2D>("FantasiaGarden/icon_garden_apple") });
        AddItem(new ItemRecord { id = "lotus_dew", name = "Hoa sen sương mai", source = "Vườn Cây (Hồ sen)", group = "Nông sản", description = "Đóa sen sớm mai thanh khiết hồi phục HP & Thể lực.", priceLabel = "Miễn phí / Bán 32 G", sellGold = 32, healHp = 40, restoreStamina = 35, icon = Resources.Load<Texture2D>("FantasiaGarden/icon_lotus_dew") });
    }

    // ==================== HELPERS ====================
    internal static bool IsNpcScriptName(string n)
    {
        for (int i = 0; i < NpcScriptKeywords.Length; i++)
            if (n.IndexOf(NpcScriptKeywords[i], StringComparison.OrdinalIgnoreCase) >= 0) return true;
        return false;
    }

    internal static string ClassifyNpcRole(string scriptName, out bool isComp, out bool isMerch)
    {
        isComp = scriptName.IndexOf("Companion", StringComparison.OrdinalIgnoreCase) >= 0;
        isMerch = scriptName.IndexOf("Shop", StringComparison.OrdinalIgnoreCase) >= 0 ||
                  scriptName.IndexOf("Merchant", StringComparison.OrdinalIgnoreCase) >= 0 ||
                  scriptName.IndexOf("Blacksmith", StringComparison.OrdinalIgnoreCase) >= 0 ||
                  scriptName.IndexOf("Farmer", StringComparison.OrdinalIgnoreCase) >= 0;
        if (isComp) return "Đồng hành";
        if (scriptName.Contains("Blacksmith")) return "Thợ rèn";
        if (scriptName.Contains("Potion")) return "Tiệm thuốc";
        if (scriptName.Contains("GoldShop")) return "Tiệm vàng";
        if (scriptName.Contains("ExpMerchant")) return "Đổi EXP";
        if (scriptName.Contains("Shop")) return "Cửa hàng";
        if (scriptName.Contains("Farmer")) return "Nông dân";
        if (scriptName.Contains("Rebecca")) return "Nữ hoàng Đấu trường";
        if (scriptName.Contains("Guard")) return "Vệ binh";
        if (scriptName.Contains("Neighbor")) return "Hàng xóm";
        if (scriptName.Contains("Mechanic")) return "Thợ máy";
        if (scriptName.Contains("Nightclub")) return "Nhân viên Bar";
        if (scriptName.Contains("Garden")) return "Khách tham quan";
        return "NPC";
    }

    private static string ResolveZoneDisplayName(Transform t, out bool isFantasia)
    {
        Transform cur = t;
        while (cur.parent != null) cur = cur.parent;
        string rootName = cur.name;
        var nodes = GameMiniMap25D.WorldNodes;
        for (int i = 0; i < nodes.Length; i++)
        {
            if (nodes[i].rootName == rootName)
            {
                isFantasia = nodes[i].isFantasia;
                return ZoneTransitionManager25D.GetZoneDisplayName(nodes[i].zone);
            }
        }
        isFantasia = rootName.IndexOf("Fantasia", StringComparison.OrdinalIgnoreCase) >= 0;
        return rootName.Replace("Root", "");
    }

    private static string BuildEquipInlineStats(EquipRecord e)
    {
        var p = new List<string>(5);
        if (e.atk != 0) p.Add($"+{e.atk} ATK");
        if (e.def != 0) p.Add($"+{e.def} DEF");
        if (e.maxHp != 0) p.Add($"+{e.maxHp} HP");
        if (e.maxMp != 0) p.Add($"+{e.maxMp} MP");
        if (e.blockChance != 0) p.Add($"+{e.blockChance}% Đỡ");
        if (e.critChance != 0) p.Add($"+{e.critChance}% CM");
        if (e.moveSpeed != 0) p.Add($"+{e.moveSpeed}% Tốc");
        return string.Join(" • ", p);
    }

    private void DrawVirtualizedList(Rect area, int count, float rowH, Action<int, Rect> drawRow)
    {
        float gap = 5f;
        float stride = rowH + gap;
        float totalH = Mathf.Max(area.height - 12f, count * stride + 6f);
        Rect view = new Rect(area.x + 6f, area.y + 6f, area.width - 12f, area.height - 12f);
        float innerW = view.width - 18f;

        _listScroll = TouchScrollView25D.BeginScrollView(view, _listScroll, new Rect(0f, 0f, innerW, totalH));
        if (count == 0)
        {
            GUI.Label(new Rect(10f, 12f, innerW - 20f, 24f), "Không tìm thấy mục nào.", _mutedSt);
        }
        else
        {
            int first = Mathf.Max(0, Mathf.FloorToInt(_listScroll.y / stride) - 1);
            int last = Mathf.Min(count - 1, Mathf.CeilToInt((_listScroll.y + view.height) / stride) + 1);
            for (int i = first; i <= last; i++)
            {
                drawRow(i, new Rect(0f, i * stride, innerW, rowH));
            }
        }
        GUI.EndScrollView();
    }

    private Rect BeginDetailScroll(Rect area)
    {
        Rect view = new Rect(area.x + 14f, area.y + 14f, area.width - 28f, area.height - 28f);
        float contentW = view.width - 16f;
        _detailScroll = TouchScrollView25D.BeginScrollView(view, _detailScroll, new Rect(0f, 0f, contentW, Mathf.Max(view.height, _lastDetailH)));
        return new Rect(0f, 0f, contentW, view.height);
    }

    private float _lastDetailH = 300f;
    private void EndDetailScroll(float contentHeight)
    {
        _lastDetailH = Mathf.Max(100f, contentHeight + 16f);
        GUI.EndScrollView();
    }

    private float DrawStatGrid(float width, float y, (string lbl, string val)[] tiles)
    {
        int cols = Mathf.Min(4, Mathf.Max(2, tiles.Length));
        float gap = 6f;
        float tw = (width - gap * (cols - 1)) / cols;
        float th = 46f;
        for (int i = 0; i < tiles.Length; i++)
        {
            int r = i / cols;
            int c = i % cols;
            Rect tr = new Rect(c * (tw + gap), y + r * (th + gap), tw, th);
            DrawFrame(tr, _texStatBg, _texBorder, 1f);
            GUI.Label(new Rect(tr.x + 4f, tr.y + 5f, tr.width - 8f, 15f), tiles[i].lbl, _statLblSt);
            GUI.Label(new Rect(tr.x + 4f, tr.y + 20f, tr.width - 8f, 22f), tiles[i].val, _statValSt);
        }
        int rows = Mathf.CeilToInt(tiles.Length / (float)cols);
        return y + rows * (th + gap) + 6f;
    }

    private float DrawWrapped(float width, float y, string text, GUIStyle st)
    {
        float h = st.CalcHeight(new GUIContent(text ?? ""), width);
        GUI.Label(new Rect(0f, y, width, h + 4f), text ?? "", st);
        return y + h + 4f;
    }

    private void DrawEmpty(Rect area, string msg)
    {
        GUI.Label(new Rect(area.x + 20f, area.y + 20f, area.width - 40f, 28f), msg, _mutedSt);
    }

    private void DrawSpritePortrait(Rect box, Sprite sp, Texture2D border)
    {
        DrawFrame(box, _texStatBg, border, 1.2f);
        if (sp == null || sp.texture == null)
        {
            GUI.Label(box, "?", _statValSt);
            return;
        }
        Rect tr = sp.textureRect;
        float tw = sp.texture.width;
        float th = sp.texture.height;
        if (tw <= 0f || th <= 0f) return;

        Rect uv = new Rect(tr.x / tw, tr.y / th, tr.width / tw, tr.height / th);
        float availW = box.width - 6f;
        float availH = box.height - 6f;
        float aspect = tr.width / Mathf.Max(1f, tr.height);
        float dw = availW;
        float dh = dw / aspect;
        if (dh > availH) { dh = availH; dw = dh * aspect; }
        Rect dr = new Rect(box.x + (box.width - dw) * 0.5f, box.y + (box.height - dh) * 0.5f, dw, dh);
        GUI.DrawTextureWithTexCoords(dr, sp.texture, uv, true);
    }

    private void DrawIconBox(Rect box, Texture2D icon, Texture2D border)
    {
        DrawFrame(box, _texStatBg, border, 1.2f);
        if (icon != null)
            GUI.DrawTexture(new Rect(box.x + 4f, box.y + 4f, box.width - 8f, box.height - 8f), icon, ScaleMode.ScaleToFit, true);
        else
            GUI.Label(box, "—", _statLblSt);
    }

    private void DrawPill(Rect r, string text, Color bgCol)
    {
        Color prev = GUI.color;
        GUI.color = bgCol;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = prev;
        GUI.Label(r, text, _badgeSt);
    }

    private static void DrawFrame(Rect r, Texture2D bg, Texture2D border, float t)
    {
        GUI.DrawTexture(r, border);
        GUI.DrawTexture(new Rect(r.x + t, r.y + t, r.width - t * 2f, r.height - t * 2f), bg);
    }

    private static bool Matches(string query, params string[] fields)
    {
        if (string.IsNullOrEmpty(query)) return true;
        for (int i = 0; i < fields.Length; i++)
            if (!string.IsNullOrEmpty(fields[i]) && fields[i].ToLowerInvariant().Contains(query)) return true;
        return false;
    }

    internal static string FirstNonEmpty(params string[] vals)
    {
        for (int i = 0; i < vals.Length; i++)
            if (!string.IsNullOrWhiteSpace(vals[i])) return vals[i].Trim();
        return "";
    }

    internal static string FirstDialogue(object obj)
    {
        string[] names = { "dialogueLines", "greetings", "lines" };
        for (int i = 0; i < names.Length; i++)
        {
            FieldInfo f = obj.GetType().GetField(names[i], BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (f != null && f.GetValue(obj) is string[] arr && arr.Length > 0 && !string.IsNullOrEmpty(arr[0]))
                return arr[0];
        }
        return "";
    }

    private void OpenDetailedMapViewer(MapRecord d)
    {
        if (d == null) return;
        _mapViewer = ArchiveMapViewer25D.EnsureInstance();
        Color bg = d.isFantasia ? new Color(0.06f, 0.08f, 0.13f, 1f) : new Color(0.09f, 0.12f, 0.16f, 1f);
        _mapViewer.Open(d.zone, d.name, d.rootName, d.sizeTag, d.npcCount, d.enemyCount, d.bossCount, bg);
    }

    private MapRecord FindMapRecord(ZoneTransitionManager25D.ActiveZone zone)
    {
        for (int i = 0; i < _maps.Count; i++)
            if (_maps[i].zone == zone) return _maps[i];
        return null;
    }

    private void FitMapTree(Rect canvasRect)
    {
        const float graphW = 1260f;
        const float graphH = 790f;
        float zX = (canvasRect.width - 20f) / graphW;
        float zY = (canvasRect.height - 20f) / graphH;
        _treeZoom = Mathf.Clamp(Mathf.Min(zX, zY), 0.28f, 1.25f);
        _treePan = new Vector2(
            (canvasRect.width - graphW * _treeZoom) * 0.5f,
            (canvasRect.height - graphH * _treeZoom) * 0.5f);
        _lastTreeCanvasSize = new Vector2(canvasRect.width, canvasRect.height);
        _treeInitialized = true;
    }

    private void UpdateMapTreePinchZoom(Rect canvasRect)
    {
        Touchscreen ts = Touchscreen.current;
        if (ts == null)
        {
            _treePinching = false;
            _treePinchId0 = _treePinchId1 = -1;
            return;
        }

        int activeCount = 0;
        int id0 = -1, id1 = -1;
        Vector2 p0 = Vector2.zero, p1 = Vector2.zero;
        var touches = ts.touches;
        for (int i = 0; i < touches.Count; i++)
        {
            var t = touches[i];
            if (!t.press.isPressed) continue;
            Vector2 vp = ResponsiveGUI25D.ScreenToVirtual(t.position.ReadValue());
            if (!canvasRect.Contains(vp) && !_treePinching) continue;
            if (activeCount == 0) { id0 = t.touchId.ReadValue(); p0 = vp; }
            else if (activeCount == 1) { id1 = t.touchId.ReadValue(); p1 = vp; }
            activeCount++;
        }

        if (activeCount >= 2)
        {
            float dist = Vector2.Distance(p0, p1);
            Vector2 midLocal = (p0 + p1) * 0.5f - canvasRect.position;
            if (!_treePinching || id0 != _treePinchId0 || id1 != _treePinchId1)
            {
                _treePinching = true;
                _treeDragging = false;
                _treePinchId0 = id0;
                _treePinchId1 = id1;
                _treePrevPinchDist = dist;
            }
            else if (_treePrevPinchDist > 8f && dist > 8f)
            {
                float oldZ = _treeZoom;
                float newZ = Mathf.Clamp(oldZ * (dist / _treePrevPinchDist), 0.28f, 1.95f);
                if (Mathf.Abs(newZ - oldZ) > 0.0005f)
                {
                    Vector2 gPt = (midLocal - _treePan) / oldZ;
                    _treeZoom = newZ;
                    _treePan = midLocal - gPt * newZ;
                }
                _treePrevPinchDist = dist;
            }
        }
        else
        {
            _treePinching = false;
            _treePinchId0 = _treePinchId1 = -1;
        }
    }

    private void DrawMapTreeView(Rect fullBody, string q, GameSaveSystem25D saveSystem)
    {
        bool narrowInfo = fullBody.width < 620f;
        float infoH = narrowInfo ? 116f : 104f;
        Rect canvasRect = new Rect(fullBody.x, fullBody.y, fullBody.width, Mathf.Max(150f, fullBody.height - infoH - 8f));
        Rect infoRect = new Rect(fullBody.x, canvasRect.yMax + 8f, fullBody.width, infoH);

        DrawFrame(canvasRect, _texStatBg, _texBorder, 1.2f);
        DrawFrame(infoRect, _texCard, _texGoldDim, 1.2f);

        if (!_treeInitialized ||
            Mathf.Abs(canvasRect.width - _lastTreeCanvasSize.x) > 2f ||
            Mathf.Abs(canvasRect.height - _lastTreeCanvasSize.y) > 2f)
        {
            FitMapTree(canvasRect);
        }

        // Compute overlay button exclusion rect so pan/tap ignores legend & zoom buttons
        bool stackOverlay = canvasRect.width < 620f;
        Rect zoomBarRect = new Rect(canvasRect.xMax - 196f, canvasRect.y + 6f, 188f, 26f);
        Rect legRect = stackOverlay
            ? new Rect(canvasRect.x + 8f, zoomBarRect.yMax + 4f, Mathf.Min(330f, canvasRect.width - 16f), 22f)
            : new Rect(canvasRect.x + 8f, canvasRect.y + 7f, Mathf.Min(342f, zoomBarRect.x - canvasRect.x - 16f), 24f);

        // Two-finger pinch-to-zoom on mobile
        UpdateMapTreePinchZoom(canvasRect);

        // Handle pan, zoom & clean tap-vs-drag selection inside canvas
        bool releaseWasTap = false;
        Vector2 releaseLocalPos = Vector2.zero;
        Event ev = Event.current;
        if (ev != null && !_treePinching)
        {
            Vector2 localMouse = ev.mousePosition - new Vector2(canvasRect.x, canvasRect.y);
            bool overControls = zoomBarRect.Contains(ev.mousePosition) || legRect.Contains(ev.mousePosition);
            bool inCanvas = canvasRect.Contains(ev.mousePosition) && !overControls;
            if (ev.type == EventType.ScrollWheel && canvasRect.Contains(ev.mousePosition))
            {
                float oldZ = _treeZoom;
                float factor = ev.delta.y > 0f ? 0.88f : 1.14f;
                float newZ = Mathf.Clamp(oldZ * factor, 0.28f, 1.95f);
                if (Mathf.Abs(newZ - oldZ) > 0.001f)
                {
                    Vector2 gPt = (localMouse - _treePan) / oldZ;
                    _treeZoom = newZ;
                    _treePan = localMouse - gPt * newZ;
                }
                ev.Use();
            }
            else if (ev.type == EventType.MouseDown && inCanvas && (ev.button == 0 || ev.button == 1 || ev.button == 2))
            {
                _treeDragging = true;
                _treeMoved = false;
                _treePressPos = ev.mousePosition;
                _treeLastMouse = ev.mousePosition;
                ev.Use();
            }
            else if (ev.type == EventType.MouseDrag && _treeDragging)
            {
                if (!_treeMoved && Vector2.Distance(ev.mousePosition, _treePressPos) >= 10f)
                    _treeMoved = true;
                if (_treeMoved)
                {
                    _treePan += ev.mousePosition - _treeLastMouse;
                    _treeLastMouse = ev.mousePosition;
                }
                ev.Use();
            }
            else if (ev.type == EventType.MouseUp && _treeDragging)
            {
                releaseWasTap = !_treeMoved && inCanvas;
                releaseLocalPos = localMouse;
                _treeDragging = false;
                _treeMoved = false;
                ev.Use();
            }
        }

        var nodes = GameMiniMap25D.WorldNodes;
        var edges = GameMiniMap25D.WorldEdges;
        var nodePosMap = new Dictionary<ZoneTransitionManager25D.ActiveZone, Vector2>(nodes.Length);
        var nodeMatchMap = new Dictionary<ZoneTransitionManager25D.ActiveZone, bool>(nodes.Length);
        ZoneTransitionManager25D.ActiveZone? hoveredZone = null;

        float nodeW = 114f * _treeZoom;
        float nodeH = 36f * _treeZoom;
        Vector2 canvasMouse = (ev != null ? ev.mousePosition : new Vector2(-9999f, -9999f)) - new Vector2(canvasRect.x, canvasRect.y);

        for (int i = 0; i < nodes.Length; i++)
        {
            var n = nodes[i];
            Vector2 p = _treePan + n.graphPos * _treeZoom;
            nodePosMap[n.zone] = p;
            bool realmOk = !((_subFilter == 1 && n.isFantasia) || (_subFilter == 2 && !n.isFantasia));
            bool searchOk = Matches(q, n.shortName, n.desc, n.sizeTag, ZoneTransitionManager25D.GetZoneDisplayName(n.zone));
            nodeMatchMap[n.zone] = realmOk && searchOk;

            Rect nr = new Rect(p.x - nodeW * 0.5f, p.y - nodeH * 0.5f, nodeW, nodeH);
            if (canvasRect.Contains(ev != null ? ev.mousePosition : Vector2.zero) && nr.Contains(canvasMouse))
                hoveredZone = n.zone;
            if (releaseWasTap && nr.Contains(releaseLocalPos))
            {
                releaseWasTap = false;
                float now = Time.realtimeSinceStartup;
                bool dbl = (n.zone == _treeLastClickZone) && (now - _treeLastClickTime < 0.38f);
                _treeLastClickTime = now;
                _treeLastClickZone = n.zone;
                _treeSelectedZone = n.zone;
                MapRecord rec = FindMapRecord(n.zone);
                if (dbl && rec != null) OpenDetailedMapViewer(rec);
            }
        }

        ZoneTransitionManager25D.ActiveZone focusZone = hoveredZone ?? _treeSelectedZone;

        // Collect immediate neighbor set for focus highlighting
        var neighborSet = new HashSet<ZoneTransitionManager25D.ActiveZone> { focusZone };
        for (int i = 0; i < edges.Length; i++)
        {
            if (edges[i].a == focusZone) neighborSet.Add(edges[i].b);
            else if (edges[i].b == focusZone) neighborSet.Add(edges[i].a);
        }

        // Clipped interactive graph canvas
        GUI.BeginGroup(canvasRect);
        Color prev = GUI.color;

        // Subtle realm background frames
        Rect realFrame = new Rect(_treePan.x + 18f * _treeZoom, _treePan.y + 32f * _treeZoom, 480f * _treeZoom, 690f * _treeZoom);
        Rect fanFrame = new Rect(_treePan.x + 516f * _treeZoom, _treePan.y + 32f * _treeZoom, 726f * _treeZoom, 728f * _treeZoom);
        GUI.color = new Color(0.11f, 0.22f, 0.36f, _subFilter == 2 ? 0.14f : 0.42f);
        GUI.DrawTexture(realFrame, Texture2D.whiteTexture);
        GUI.color = new Color(0.26f, 0.18f, 0.11f, _subFilter == 1 ? 0.14f : 0.42f);
        GUI.DrawTexture(fanFrame, Texture2D.whiteTexture);
        GUI.color = prev;
        if (_treeZoom >= 0.45f)
        {
            GUI.Label(new Rect(realFrame.x + 10f, realFrame.y + 4f, 260f, 18f), "THẾ GIỚI THỰC", _rowTitleSt);
            GUI.Label(new Rect(fanFrame.x + 10f, fanFrame.y + 4f, 260f, 18f), "THẾ GIỚI FANTASIA", _rowTitleSt);
        }

        // 1. Draw axis-aligned orthogonal connection edges behind nodes (100% immune to GUI.matrix scale bugs on mobile!)
        for (int i = 0; i < edges.Length; i++)
        {
            var e = edges[i];
            if (!nodePosMap.TryGetValue(e.a, out Vector2 pa) || !nodePosMap.TryGetValue(e.b, out Vector2 pb)) continue;
            bool bothMatch = nodeMatchMap[e.a] && nodeMatchMap[e.b];
            bool touchesFocus = (e.a == focusZone || e.b == focusZone);
            float alpha = touchesFocus ? 0.96f : (bothMatch ? 0.44f : 0.12f);
            float thickness = touchesFocus ? Mathf.Max(2.4f, 3.2f * _treeZoom) : (e.isPortal ? 2.0f : 1.4f);

            Color lc;
            if (e.isPortal) lc = touchesFocus ? new Color(1.0f, 0.80f, 0.26f, alpha) : new Color(0.92f, 0.66f, 0.22f, alpha);
            else lc = touchesFocus ? new Color(0.42f, 0.92f, 1.0f, alpha) : new Color(0.56f, 0.72f, 0.88f, alpha);

            DrawGraphLine(pa, pb, thickness, lc);

            if (e.isPortal && (touchesFocus || bothMatch))
            {
                Vector2 mid = (pa + pb) * 0.5f;
                float ds = touchesFocus ? 6f : 4f;
                GUI.color = lc;
                GUI.DrawTexture(new Rect(mid.x - ds * 0.5f, mid.y - ds * 0.5f, ds, ds), Texture2D.whiteTexture);
                GUI.color = prev;
            }
        }

        // 2. Draw map nodes
        GUIStyle nLbl = new GUIStyle(_badgeSt) { fontSize = Mathf.Clamp(Mathf.RoundToInt(10.5f * _treeZoom), 7, 12), clipping = TextClipping.Clip };
        for (int i = 0; i < nodes.Length; i++)
        {
            var n = nodes[i];
            Vector2 p = nodePosMap[n.zone];
            Rect nr = new Rect(p.x - nodeW * 0.5f, p.y - nodeH * 0.5f, nodeW, nodeH);
            if (nr.xMax < -20f || nr.x > canvasRect.width + 20f || nr.yMax < -20f || nr.y > canvasRect.height + 20f)
                continue;

            bool match = nodeMatchMap[n.zone];
            bool isSel = n.zone == _treeSelectedZone;
            bool isHov = hoveredZone.HasValue && hoveredZone.Value == n.zone;
            bool isNbr = neighborSet.Contains(n.zone) && n.zone != focusZone;
            bool vis = saveSystem != null && saveSystem.HasVisitedZone(n.zone);

            float dim = (match || isSel || isHov || isNbr) ? 1f : 0.28f;
            GUI.color = new Color(1f, 1f, 1f, dim);

            Texture2D border = isSel ? _texGold : (isHov ? _texCyan : (isNbr ? _texGoldDim : _texBorder));
            Texture2D fill = isSel ? _texBtnActive : (isHov ? _texCardSel : _texCard);
            DrawFrame(nr, fill, border, isSel ? 2.0f : (isHov || isNbr ? 1.5f : 1.0f));

            // Left biome color bar
            Color strip = n.isFantasia ? new Color(0.92f, 0.66f, 0.28f, dim) : new Color(0.36f, 0.78f, 0.96f, dim);
            GUI.color = strip;
            GUI.DrawTexture(new Rect(nr.x + 2f, nr.y + 2f, Mathf.Max(2.5f, 4f * _treeZoom), nr.height - 4f), Texture2D.whiteTexture);

            if (vis)
            {
                GUI.color = new Color(0.36f, 0.92f, 0.56f, dim);
                GUI.DrawTexture(new Rect(nr.xMax - 7f, nr.y + 3f, 4f, 4f), Texture2D.whiteTexture);
            }
            GUI.color = new Color(1f, 1f, 1f, dim);
            GUI.Label(new Rect(nr.x + 5f, nr.y + 1f, nr.width - 8f, nr.height - 2f), n.shortName, nLbl);
            GUI.color = prev;
        }
        GUI.EndGroup();

        // Floating Legend (responsive, never overlaps Zoom bar on narrow mobile!)
        DrawFrame(legRect, _texPanel, _texBorder, 1f);
        float lx = legRect.x + 8f;
        float ly = legRect.y + (legRect.height - 16f) * 0.5f;
        bool tightLeg = legRect.width < 320f;
        GUI.color = new Color(0.58f, 0.78f, 0.96f); GUI.DrawTexture(new Rect(lx, ly + 7f, 14f, 2f), Texture2D.whiteTexture);
        GUI.color = prev; GUI.Label(new Rect(lx + 17f, ly, tightLeg ? 60f : 86f, 16f), tightLeg ? "Lối đi" : "Lối đi thường", _statLblSt);
        lx += tightLeg ? 80f : 108f;
        GUI.color = new Color(1f, 0.78f, 0.24f); GUI.DrawTexture(new Rect(lx, ly + 7f, 14f, 2.5f), Texture2D.whiteTexture);
        GUI.color = prev; GUI.Label(new Rect(lx + 17f, ly, tightLeg ? 56f : 98f, 16f), tightLeg ? "Cổng TP" : "Cổng dịch chuyển", _statLblSt);
        lx += tightLeg ? 76f : 120f;
        GUI.color = new Color(0.36f, 0.92f, 0.56f); GUI.DrawTexture(new Rect(lx, ly + 6f, 5f, 5f), Texture2D.whiteTexture);
        GUI.color = prev; GUI.Label(new Rect(lx + 8f, ly, Mathf.Max(36f, legRect.xMax - lx - 10f), 16f), tightLeg ? "Đã đi" : "Đã khám phá", _statLblSt);

        // Floating Zoom controls (top-right of canvas)
        float zx = zoomBarRect.xMax;
        if (GUI.Button(new Rect(zx - 74f, zoomBarRect.y, 74f, zoomBarRect.height), "Vừa khung", _btnSt)) FitMapTree(canvasRect);
        zx -= 78f;
        if (GUI.Button(new Rect(zx - 28f, zoomBarRect.y, 28f, zoomBarRect.height), "+", _btnSt)) _treeZoom = Mathf.Clamp(_treeZoom * 1.18f, 0.28f, 1.95f);
        zx -= 30f;
        GUI.Label(new Rect(zx - 46f, zoomBarRect.y, 46f, zoomBarRect.height), $"{Mathf.RoundToInt(_treeZoom * 100f)}%", _statValSt);
        zx -= 48f;
        if (GUI.Button(new Rect(zx - 28f, zoomBarRect.y, 28f, zoomBarRect.height), "−", _btnSt)) _treeZoom = Mathf.Clamp(_treeZoom * 0.85f, 0.28f, 1.95f);

        // Selected Map Info Bar (responsive bottom panel!)
        MapRecord selRec = FindMapRecord(_treeSelectedZone);
        if (selRec == null && _maps.Count > 0) selRec = _maps[0];
        if (selRec == null) return;

        Texture2D sThumb = LoadArchiveMapThumb(selRec.rootName);
        if (narrowInfo)
        {
            Rect sThumbR = new Rect(infoRect.x + 8f, infoRect.y + 8f, 96f, 54f);
            DrawFrame(sThumbR, _texStatBg, _texGoldDim, 1.2f);
            if (sThumb != null) GUI.DrawTexture(new Rect(sThumbR.x + 1f, sThumbR.y + 1f, sThumbR.width - 2f, sThumbR.height - 2f), sThumb, ScaleMode.ScaleAndCrop);
            if (GUI.Button(sThumbR, GUIContent.none, GUIStyle.none)) OpenDetailedMapViewer(selRec);

            float tx = sThumbR.xMax + 10f;
            float tw = Mathf.Max(80f, infoRect.xMax - tx - 10f);
            GUI.Label(new Rect(tx, infoRect.y + 6f, tw, 22f), selRec.name, _rowTitleSt);
            GUI.Label(new Rect(tx, infoRect.y + 28f, tw, 34f),
                $"{(selRec.isFantasia ? "Fantasia" : "Thế giới thực")} • {selRec.sizeTag} • NPC: {selRec.npcCount} • Quái: {selRec.enemyCount}", _rowSubSt);

            if (GUI.Button(new Rect(infoRect.x + 8f, infoRect.yMax - 42f, infoRect.width - 16f, 34f), "✦ Xem bản đồ chi tiết (1:1)", _tabSelSt))
            {
                OpenDetailedMapViewer(selRec);
            }
            return;
        }

        Rect dThumbR = new Rect(infoRect.x + 10f, infoRect.y + 12f, 142f, 80f);
        DrawFrame(dThumbR, _texStatBg, _texGoldDim, 1.2f);
        if (sThumb != null) GUI.DrawTexture(new Rect(dThumbR.x + 1f, dThumbR.y + 1f, dThumbR.width - 2f, dThumbR.height - 2f), sThumb, ScaleMode.ScaleAndCrop);
        if (GUI.Button(dThumbR, GUIContent.none, GUIStyle.none)) OpenDetailedMapViewer(selRec);

        float dtx = dThumbR.xMax + 14f;
        float dtw = Mathf.Max(120f, infoRect.xMax - dtx - 210f);
        GUI.Label(new Rect(dtx, infoRect.y + 8f, dtw, 24f), selRec.name, _rowTitleSt);
        GUI.Label(new Rect(dtx, infoRect.y + 30f, dtw, 18f),
            $"{(selRec.isFantasia ? "Fantasia" : "Thế giới thực")}  •  {selRec.sizeTag}  •  NPC: {selRec.npcCount}  •  Quái: {selRec.enemyCount}{(selRec.bossCount > 0 ? $" ({selRec.bossCount} Boss)" : "")}", _rowSubSt);

        // Clickable connected neighbor buttons!
        GUI.Label(new Rect(dtx, infoRect.y + 52f, 64f, 20f), "Liên kết:", _mutedSt);
        float nx = dtx + 60f;
        int nDrawn = 0;
        for (int i = 0; i < edges.Length; i++)
        {
            ZoneTransitionManager25D.ActiveZone? other = null;
            if (edges[i].a == selRec.zone) other = edges[i].b;
            else if (edges[i].b == selRec.zone) other = edges[i].a;
            if (!other.HasValue) continue;
            MapRecord nb = FindMapRecord(other.Value);
            if (nb == null) continue;
            float bw = Mathf.Clamp(nb.shortName.Length * 7.2f + 16f, 66f, 128f);
            if (nx + bw > infoRect.xMax - 208f) break;
            if (GUI.Button(new Rect(nx, infoRect.y + 51f, bw, 22f), nb.shortName, edges[i].isPortal ? _tabSelSt : _tabSt))
            {
                _treeSelectedZone = nb.zone;
            }
            nx += bw + 4f;
            nDrawn++;
        }
        if (nDrawn == 0)
            GUI.Label(new Rect(nx, infoRect.y + 52f, dtw - 64f, 20f), "Chỉ đến bằng Trụ dịch chuyển [TP]", _mutedSt);

        GUI.Label(new Rect(dtx, infoRect.y + 77f, dtw, 18f), "Chạm đúp node hoặc bấm nút bên phải để mở bản đồ chi tiết 1:1 (zoom & kéo xem)", _mutedSt);

        if (GUI.Button(new Rect(infoRect.xMax - 196f, infoRect.y + 30f, 182f, 44f), "✦ Xem bản đồ\nchi tiết (1:1)", _tabSelSt))
        {
            OpenDetailedMapViewer(selRec);
        }
    }

    private static void DrawGraphLine(Vector2 a, Vector2 b, float width, Color col)
    {
        // Axis-aligned orthogonal elbow connectors using pure GUI.DrawTexture:
        // completely immune to Unity IMGUI GUIUtility.RotateAroundPivot bugs under ResponsiveGUI25D scaling on mobile!
        Color prevC = GUI.color;
        GUI.color = col;
        float half = width * 0.5f;
        float dx = Mathf.Abs(b.x - a.x);
        float dy = Mathf.Abs(b.y - a.y);

        if (dy < 1.5f)
        {
            float x0 = Mathf.Min(a.x, b.x);
            GUI.DrawTexture(new Rect(x0, a.y - half, dx, width), Texture2D.whiteTexture);
        }
        else if (dx < 1.5f)
        {
            float y0 = Mathf.Min(a.y, b.y);
            GUI.DrawTexture(new Rect(a.x - half, y0, width, dy), Texture2D.whiteTexture);
        }
        else if (dx >= dy)
        {
            float midX = (a.x + b.x) * 0.5f;
            GUI.DrawTexture(new Rect(Mathf.Min(a.x, midX) - half, a.y - half, Mathf.Abs(midX - a.x) + width, width), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(midX - half, Mathf.Min(a.y, b.y) - half, width, dy + width), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(Mathf.Min(midX, b.x) - half, b.y - half, Mathf.Abs(b.x - midX) + width, width), Texture2D.whiteTexture);
        }
        else
        {
            float midY = (a.y + b.y) * 0.5f;
            GUI.DrawTexture(new Rect(a.x - half, Mathf.Min(a.y, midY) - half, width, Mathf.Abs(midY - a.y) + width), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(Mathf.Min(a.x, b.x) - half, midY - half, dx + width, width), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(b.x - half, Mathf.Min(midY, b.y) - half, width, Mathf.Abs(b.y - midY) + width), Texture2D.whiteTexture);
        }
        GUI.color = prevC;
    }

    private Texture2D LoadArchiveMapThumb(string rootName)
    {
        if (string.IsNullOrEmpty(rootName)) return null;
        if (_mapThumbCache.TryGetValue(rootName, out Texture2D cached)) return cached;
        Texture2D tex = Resources.Load<Texture2D>("ArchiveMaps/" + rootName);
        if (tex == null && rootName == "HouseRoot")
            tex = Resources.Load<Texture2D>("ArchiveMaps/MainHouseRoot");
        _mapThumbCache[rootName] = tex;
        return tex;
    }

    private float DrawAnimationShowcase(float width, float y, Sprite staticPortrait, Sprite[][] walkDirs, Sprite[][] attackDirs, Sprite[] idleDirs, bool hasWalk, bool hasAttack, bool hasMultiIdle)
    {
        bool showWalkCard = hasWalk || hasMultiIdle;
        bool showAtkCard = hasAttack;
        if (!showWalkCard && !showAtkCard) return y;

        GUI.Label(new Rect(0f, y, width - 220f, 20f), "MINH HỌA SPRITE (ĐỘNG)", _rowTitleSt);
        // Play/Pause toggle + direction selector (SE / SW / NE / NW)
        float bx = width - 216f;
        if (GUI.Button(new Rect(bx, y - 2f, 56f, 20f), _previewPlay ? "⏸ Dừng" : "▶ Phát", _previewPlay ? _tabSelSt : _tabSt))
            _previewPlay = !_previewPlay;
        bx += 60f;
        for (int i = 0; i < 4; i++)
        {
            if (GUI.Button(new Rect(bx + i * 39f, y - 2f, 36f, 20f), DirLabels[i], _previewDir == i ? _tabSelSt : _tabSt))
                _previewDir = i;
        }
        y += 24f;

        int cardCount = 1 + (showWalkCard ? 1 : 0) + (showAtkCard ? 1 : 0);
        float gap = 8f;
        float cw = (width - gap * (cardCount - 1)) / cardCount;
        float ch = 128f;
        float t = Time.realtimeSinceStartup;
        float curX = 0f;

        // Card 1: Static / Idle
        Sprite staticSp = GetIdleFrame(idleDirs, _previewDir) ?? staticPortrait;
        DrawAnimCard(new Rect(curX, y, cw, ch), "ẢNH TĨNH", staticSp, _texGoldDim, hasMultiIdle ? $"Hướng {DirLabels[_previewDir]}" : "Chân dung");
        curX += cw + gap;

        // Card 2: Move / Walk (or 4-dir idle cycle if no walk frames)
        if (showWalkCard)
        {
            Sprite[] wFrames = GetDirFrames(walkDirs, _previewDir);
            Sprite wSp;
            string wSub;
            if (wFrames != null && wFrames.Length > 0)
            {
                int idx = _previewPlay ? (Mathf.FloorToInt(t * 7f) % wFrames.Length) : 0;
                wSp = wFrames[idx];
                wSub = $"Frame {idx + 1}/{wFrames.Length} • {DirLabels[_previewDir]}";
            }
            else
            {
                int dIdx = _previewPlay ? (Mathf.FloorToInt(t * 1.4f) % 4) : _previewDir;
                wSp = GetIdleFrame(idleDirs, dIdx) ?? staticPortrait;
                wSub = $"Xoay 4 hướng • {DirLabels[dIdx]}";
            }
            DrawAnimCard(new Rect(curX, y, cw, ch), hasWalk ? "DI CHUYỂN" : "4 HƯỚNG", wSp, _texCyan, wSub);
            curX += cw + gap;
        }

        // Card 3: Attack / Combat (when present!)
        if (showAtkCard)
        {
            Sprite[] aFrames = GetDirFrames(attackDirs, _previewDir);
            if (aFrames != null && aFrames.Length > 0)
            {
                int idx = _previewPlay ? (Mathf.FloorToInt(t * 8f) % aFrames.Length) : 0;
                DrawAnimCard(new Rect(curX, y, cw, ch), "TẤN CÔNG", aFrames[idx], _texRed, $"Frame {idx + 1}/{aFrames.Length} • {DirLabels[_previewDir]}");
            }
        }

        return y + ch + 10f;
    }

    private void DrawAnimCard(Rect r, string title, Sprite sp, Texture2D border, string footer)
    {
        DrawFrame(r, _texStatBg, border, 1.3f);
        GUI.Label(new Rect(r.x + 6f, r.y + 4f, r.width - 12f, 16f), title, _statLblSt);
        Rect spBox = new Rect(r.x + 8f, r.y + 22f, r.width - 16f, r.height - 44f);
        if (sp != null && sp.texture != null)
        {
            Rect tr = sp.textureRect;
            float tw = sp.texture.width;
            float th = sp.texture.height;
            if (tw > 0f && th > 0f)
            {
                Rect uv = new Rect(tr.x / tw, tr.y / th, tr.width / tw, tr.height / th);
                float aspect = tr.width / Mathf.Max(1f, tr.height);
                float dw = spBox.width;
                float dh = dw / aspect;
                if (dh > spBox.height) { dh = spBox.height; dw = dh * aspect; }
                GUI.DrawTextureWithTexCoords(new Rect(spBox.x + (spBox.width - dw) * 0.5f, spBox.y + (spBox.height - dh) * 0.5f, dw, dh), sp.texture, uv, true);
            }
        }
        else
        {
            GUI.Label(spBox, "—", _statValSt);
        }
        GUI.Label(new Rect(r.x + 4f, r.yMax - 19f, r.width - 8f, 15f), footer, _statLblSt);
    }

    internal static Sprite GetIdleFrame(Sprite[] idleDirs, int dir)
    {
        if (idleDirs == null) return null;
        if (dir >= 0 && dir < idleDirs.Length && idleDirs[dir] != null) return idleDirs[dir];
        for (int i = 0; i < idleDirs.Length; i++)
            if (idleDirs[i] != null) return idleDirs[i];
        return null;
    }

    internal static Sprite[] GetDirFrames(Sprite[][] dirs, int dir)
    {
        if (dirs == null) return null;
        if (dir >= 0 && dir < dirs.Length && dirs[dir] != null && dirs[dir].Length > 0) return dirs[dir];
        for (int i = 0; i < dirs.Length; i++)
            if (dirs[i] != null && dirs[i].Length > 0) return dirs[i];
        return null;
    }

    internal static Sprite FirstAnySprite(Sprite[][] dirs)
    {
        Sprite[] arr = GetDirFrames(dirs, 0);
        if (arr == null) return null;
        for (int i = 0; i < arr.Length; i++) if (arr[i] != null) return arr[i];
        return null;
    }

    internal static void CaptureAnimSets(object target, out Sprite[][] walkDirs, out Sprite[][] attackDirs, out Sprite[] idleDirs, out bool hasWalk, out bool hasAttack, out bool hasMultiIdle)
    {
        walkDirs = new Sprite[4][];
        attackDirs = new Sprite[4][];
        idleDirs = new Sprite[4];
        hasWalk = false;
        hasAttack = false;
        hasMultiIdle = false;
        if (target == null) return;

        string[] suffixes = { "SE", "SW", "NE", "NW" };
        string[] walkPrefixes = { "walk", "frames", "_walk", "_frames" };
        string[] atkPrefixes = { "attack", "_attack" };
        string[] idlePrefixes = { "idle", "_idle" };

        for (int i = 0; i < 4; i++)
        {
            foreach (string p in walkPrefixes)
            {
                Sprite[] arr = GetSpriteArray(target, p + suffixes[i]);
                if (arr != null && arr.Length > 0) { walkDirs[i] = arr; hasWalk = true; break; }
            }
            foreach (string p in atkPrefixes)
            {
                Sprite[] arr = GetSpriteArray(target, p + suffixes[i]);
                if (arr != null && arr.Length > 0) { attackDirs[i] = arr; hasAttack = true; break; }
            }
            foreach (string p in idlePrefixes)
            {
                Sprite sp = GetSingleSprite(target, p + suffixes[i]);
                if (sp != null) { idleDirs[i] = sp; break; }
            }
        }

        // Handle Blacksmith forgeFrames or single-array action animations
        if (!hasWalk)
        {
            Sprite[] forge = GetSpriteArray(target, "forgeFrames");
            if (forge != null && forge.Length > 0)
            {
                walkDirs[0] = forge;
                hasWalk = true;
            }
        }

        int idleCnt = 0;
        for (int i = 0; i < 4; i++) if (idleDirs[i] != null) idleCnt++;
        hasMultiIdle = idleCnt >= 2;
    }

    private static Sprite[] GetSpriteArray(object obj, string fieldName)
    {
        FieldInfo f = obj.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (f == null || f.FieldType != typeof(Sprite[])) return null;
        if (f.GetValue(obj) is Sprite[] raw && raw.Length > 0)
        {
            var valid = new List<Sprite>(raw.Length);
            for (int i = 0; i < raw.Length; i++) if (raw[i] != null) valid.Add(raw[i]);
            return valid.Count > 0 ? valid.ToArray() : null;
        }
        return null;
    }

    private static Sprite GetSingleSprite(object obj, string fieldName)
    {
        FieldInfo f = obj.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        return (f != null && f.FieldType == typeof(Sprite)) ? (Sprite)f.GetValue(obj) : null;
    }

    private static Sprite FirstSprite(object obj, string fieldName)
    {
        FieldInfo f = obj.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (f != null && f.GetValue(obj) is Sprite[] arr && arr.Length > 0) return arr[0];
        return null;
    }

    internal static string GetStr(object obj, string fieldName, string fallback)
    {
        FieldInfo f = obj.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (f != null && f.FieldType == typeof(string))
        {
            string v = (string)f.GetValue(obj);
            if (!string.IsNullOrEmpty(v)) return v;
        }
        return fallback;
    }

    internal static int GetInt(object obj, string fieldName, int fallback)
    {
        FieldInfo f = obj.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        return (f != null && f.FieldType == typeof(int)) ? (int)f.GetValue(obj) : fallback;
    }

    internal static float GetFloat(object obj, string fieldName, float fallback)
    {
        FieldInfo f = obj.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        return (f != null && f.FieldType == typeof(float)) ? (float)f.GetValue(obj) : fallback;
    }

    internal static bool GetBool(object obj, string fieldName, bool fallback)
    {
        FieldInfo f = obj.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        return (f != null && f.FieldType == typeof(bool)) ? (bool)f.GetValue(obj) : fallback;
    }

    private static Texture2D MakeTex(Color c)
    {
        Texture2D t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        t.SetPixel(0, 0, c);
        t.Apply();
        return t;
    }

    private static void DestroyTex(Texture2D t)
    {
        if (t != null) UnityEngine.Object.Destroy(t);
    }
}
