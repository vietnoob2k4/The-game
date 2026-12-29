using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Interactive kitchen fridge inside MainHouse.
/// Standing near the fridge registers "Mở tủ lạnh" in InteractionMenu25D;
/// interacting opens a responsive modal where the player can view food & drinks,
/// take them into their inventory, or consume them immediately to restore HP / Stamina / Hunger.
/// </summary>
[DisallowMultipleComponent]
public class FridgeInteract25D : MonoBehaviour
{
    [Serializable]
    public class FridgeItem
    {
        public string id;
        public string displayName;
        public string description;
        public int maxStock = 2;
        public int stock = 2;
        public int healHp;
        public int restoreStamina;
        public int restoreHunger;
        public Texture2D icon;
    }

    [Header("References")]
    [SerializeField] private MainHouseMap25D houseTileMap;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private PlayerInventoryStatus25D inventory;
    [SerializeField] private GameHUD25D hud;
    [SerializeField, Min(0.3f)] private float interactRadius = 1.25f;

    [Header("Fridge Stock")]
    [SerializeField] private FridgeItem[] items;

    private bool _inRange;
    private bool _isOpen;
    private Vector2 _scroll;
    private bool _isDraggingScroll;
    private bool _dragMoved;
    private float _dragStartY;
    private float _dragStartScrollY;
    private float _lastDragY;
    private float _lastDragTime;
    private float _scrollVelocityY;

    private string _toastText;
    private float _toastTimer;

    // UI textures (dark-slate RPG modal with cool fridge-ice cyan + warm-gold highlights)
    private Texture2D _backdropTex;
    private Texture2D _panelBg;
    private Texture2D _headerBg;
    private Texture2D _cardBg;
    private Texture2D _cardHoverBg;
    private Texture2D _cardEmptyBg;
    private Texture2D _iconSlotBg;
    private Texture2D _borderSlate;
    private Texture2D _borderIce;
    private Texture2D _borderGold;
    private Texture2D _barTrack;
    private Texture2D _hpFill;
    private Texture2D _stamFill;
    private Texture2D _hungerFill;
    private Texture2D _btnBg;
    private Texture2D _btnHoverBg;
    private Texture2D _btnTakeBg;
    private Texture2D _btnTakeHoverBg;
    private Texture2D _btnEatBg;
    private Texture2D _btnEatHoverBg;
    private Texture2D _btnDisabledBg;
    private Texture2D _badgeBg;
    private Texture2D _badgeEmptyBg;
    private Texture2D _pillBg;

    // Cached styles
    private GUIStyle _titleStyle;
    private GUIStyle _subtitleStyle;
    private GUIStyle _itemTitleStyle;
    private GUIStyle _descStyle;
    private GUIStyle _stockStyle;
    private GUIStyle _stockEmptyStyle;
    private GUIStyle _barLabelStyle;
    private GUIStyle _btnStyle;
    private GUIStyle _btnTakeStyle;
    private GUIStyle _btnEatStyle;
    private GUIStyle _btnDisabledStyle;
    private GUIStyle _hintStyle;
    private GUIStyle _toastStyle;

    public bool IsOpen => _isOpen;

    private void Awake()
    {
        EnsureDefaultItems();
        CreateTextures();
    }

    private void Start()
    {
        if (houseTileMap == null) houseTileMap = GetComponent<MainHouseMap25D>();
        if (hud == null) hud = FindAnyObjectByType<GameHUD25D>();
        if (inventory == null && playerTransform != null)
            inventory = playerTransform.GetComponent<PlayerInventoryStatus25D>();
        if (inventory == null) inventory = FindAnyObjectByType<PlayerInventoryStatus25D>();
    }

    private void OnDisable()
    {
        if (_isOpen) CloseModal();
    }

    private void OnDestroy()
    {
        if (_isOpen && hud != null) hud.SetExternalPanelOpen(false);
        DestroyTex(_backdropTex);
        DestroyTex(_panelBg);
        DestroyTex(_headerBg);
        DestroyTex(_cardBg);
        DestroyTex(_cardHoverBg);
        DestroyTex(_cardEmptyBg);
        DestroyTex(_iconSlotBg);
        DestroyTex(_borderSlate);
        DestroyTex(_borderIce);
        DestroyTex(_borderGold);
        DestroyTex(_barTrack);
        DestroyTex(_hpFill);
        DestroyTex(_stamFill);
        DestroyTex(_hungerFill);
        DestroyTex(_btnBg);
        DestroyTex(_btnHoverBg);
        DestroyTex(_btnTakeBg);
        DestroyTex(_btnTakeHoverBg);
        DestroyTex(_btnEatBg);
        DestroyTex(_btnEatHoverBg);
        DestroyTex(_btnDisabledBg);
        DestroyTex(_badgeBg);
        DestroyTex(_badgeEmptyBg);
        DestroyTex(_pillBg);
    }

    private void EnsureDefaultItems()
    {
        if (items != null && items.Length > 0) return;

        items = new[]
        {
            new FridgeItem
            {
                id = "banh_mi",
                displayName = "Bánh mì thịt",
                description = "Hồi 30 HP • 50 Đói",
                maxStock = 2,
                stock = 2,
                healHp = 30,
                restoreStamina = 0,
                restoreHunger = 50
            },
            new FridgeItem
            {
                id = "cup_noodles",
                displayName = "Mì ly",
                description = "Hồi 25 HP • 35 Đói",
                maxStock = 2,
                stock = 2,
                healHp = 25,
                restoreStamina = 0,
                restoreHunger = 35
            },
            new FridgeItem
            {
                id = "noodle_pack",
                displayName = "Mì gói Hảo Hảo",
                description = "Hồi 20 Đói",
                maxStock = 3,
                stock = 3,
                healHp = 0,
                restoreStamina = 0,
                restoreHunger = 20
            },
            new FridgeItem
            {
                id = "coffee",
                displayName = "Cà phê sữa đá",
                description = "Hồi 40 TL • 10 Đói",
                maxStock = 2,
                stock = 2,
                healHp = 0,
                restoreStamina = 40,
                restoreHunger = 10
            },
            new FridgeItem
            {
                id = "phin_coffee",
                displayName = "Cà phê phin",
                description = "Hồi 35 TL",
                maxStock = 2,
                stock = 2,
                healHp = 0,
                restoreStamina = 35,
                restoreHunger = 0
            },
            new FridgeItem
            {
                id = "water_bottle",
                displayName = "Nước suối",
                description = "Hồi 20 HP • 25 TL",
                maxStock = 4,
                stock = 4,
                healHp = 20,
                restoreStamina = 25,
                restoreHunger = 0
            }
        };
    }

    public void RestockFridge()
    {
        if (items == null) return;
        for (int i = 0; i < items.Length; i++)
        {
            if (items[i] != null) items[i].stock = Mathf.Max(0, items[i].maxStock);
        }
    }

    private void CreateTextures()
    {
        _backdropTex = MakeTex(new Color(0.02f, 0.03f, 0.05f, 0.62f));
        _panelBg = MakeTex(new Color(0.09f, 0.11f, 0.15f, 0.97f));
        _headerBg = MakeTex(new Color(0.11f, 0.15f, 0.21f, 1f));
        _cardBg = MakeTex(new Color(0.14f, 0.17f, 0.23f, 0.98f));
        _cardHoverBg = MakeTex(new Color(0.17f, 0.21f, 0.28f, 0.99f));
        _cardEmptyBg = MakeTex(new Color(0.11f, 0.12f, 0.16f, 0.90f));
        _iconSlotBg = MakeTex(new Color(0.09f, 0.12f, 0.17f, 1f));
        _borderSlate = MakeTex(new Color(0.28f, 0.34f, 0.44f, 1f));
        _borderIce = MakeTex(new Color(0.42f, 0.80f, 0.96f, 1f));
        _borderGold = MakeTex(new Color(0.92f, 0.74f, 0.34f, 1f));
        _barTrack = MakeTex(new Color(0.06f, 0.07f, 0.10f, 1f));
        _hpFill = MakeTex(new Color(0.88f, 0.29f, 0.29f, 1f));
        _stamFill = MakeTex(new Color(0.28f, 0.72f, 0.42f, 1f));
        _hungerFill = MakeTex(new Color(0.91f, 0.66f, 0.22f, 1f));
        _btnBg = MakeTex(new Color(0.22f, 0.28f, 0.38f, 1f));
        _btnHoverBg = MakeTex(new Color(0.30f, 0.38f, 0.50f, 1f));
        _btnTakeBg = MakeTex(new Color(0.20f, 0.44f, 0.62f, 1f));
        _btnTakeHoverBg = MakeTex(new Color(0.28f, 0.56f, 0.76f, 1f));
        _btnEatBg = MakeTex(new Color(0.22f, 0.50f, 0.34f, 1f));
        _btnEatHoverBg = MakeTex(new Color(0.30f, 0.62f, 0.42f, 1f));
        _btnDisabledBg = MakeTex(new Color(0.18f, 0.19f, 0.23f, 0.92f));
        _badgeBg = MakeTex(new Color(0.10f, 0.24f, 0.34f, 0.95f));
        _badgeEmptyBg = MakeTex(new Color(0.28f, 0.14f, 0.14f, 0.92f));
        _pillBg = MakeTex(new Color(0.10f, 0.11f, 0.15f, 0.92f));
    }

    private void InitStyles()
    {
        if (_titleStyle != null) return;

        _titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 19,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft,
            normal = { textColor = new Color(0.62f, 0.90f, 1.0f, 1f) }
        };
        _subtitleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            alignment = TextAnchor.MiddleLeft,
            normal = { textColor = new Color(0.74f, 0.80f, 0.88f, 1f) }
        };
        _itemTitleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 14,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft,
            normal = { textColor = new Color(0.96f, 0.97f, 0.99f, 1f) }
        };
        _descStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            wordWrap = true,
            alignment = TextAnchor.UpperLeft,
            normal = { textColor = new Color(0.78f, 0.84f, 0.92f, 1f) }
        };
        _stockStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 11,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(0.62f, 0.92f, 1.0f, 1f) }
        };
        _stockEmptyStyle = new GUIStyle(_stockStyle)
        {
            normal = { textColor = new Color(0.96f, 0.56f, 0.56f, 1f) }
        };
        _barLabelStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 11,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = Color.white }
        };
        _btnStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 12,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = Color.white, background = _btnBg },
            hover = { textColor = new Color(1f, 0.94f, 0.70f), background = _btnHoverBg },
            active = { textColor = Color.white, background = _btnHoverBg }
        };
        _btnTakeStyle = new GUIStyle(_btnStyle)
        {
            fontSize = 11,
            normal = { textColor = Color.white, background = _btnTakeBg },
            hover = { textColor = new Color(0.92f, 0.98f, 1f), background = _btnTakeHoverBg },
            active = { textColor = Color.white, background = _btnTakeHoverBg }
        };
        _btnEatStyle = new GUIStyle(_btnStyle)
        {
            fontSize = 11,
            normal = { textColor = Color.white, background = _btnEatBg },
            hover = { textColor = new Color(0.92f, 1f, 0.94f), background = _btnEatHoverBg },
            active = { textColor = Color.white, background = _btnEatHoverBg }
        };
        _btnDisabledStyle = new GUIStyle(GUI.skin.box)
        {
            fontSize = 11,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(0.56f, 0.60f, 0.68f, 1f), background = _btnDisabledBg }
        };
        _hintStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            wordWrap = true,
            alignment = TextAnchor.MiddleLeft,
            normal = { textColor = new Color(0.72f, 0.78f, 0.86f, 1f) }
        };
        _toastStyle = new GUIStyle(GUI.skin.box)
        {
            fontSize = 14,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(0.78f, 0.96f, 1f, 1f), background = _pillBg },
            padding = new RectOffset(14, 14, 8, 8)
        };
    }

    private void Update()
    {
        if (_toastTimer > 0f)
        {
            _toastTimer -= Time.unscaledDeltaTime;
        }

        if (_isOpen)
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                CloseModal();
            }
            return;
        }

        if (houseTileMap == null || playerTransform == null || !gameObject.activeInHierarchy)
        {
            _inRange = false;
            return;
        }

        Vector2 fridgeLocal = houseTileMap.FridgeLocalPosition;
        Vector2 playerLocal = new Vector2(playerTransform.localPosition.x, playerTransform.localPosition.y);
        _inRange = Vector2.Distance(playerLocal, fridgeLocal) <= interactRadius;

        if (_inRange && (hud == null || !hud.IsAnyPanelOpen) && !GameTitleMenu25D.IsOverlayOpen)
        {
            InteractionMenu25D.EnsureInstance(hud).Register(this, "Mở tủ lạnh", OpenModal);
        }
    }

    public void OpenModal()
    {
        EnsureDefaultItems();
        if (hud == null) hud = FindAnyObjectByType<GameHUD25D>();
        if (inventory == null) inventory = FindAnyObjectByType<PlayerInventoryStatus25D>();

        _isOpen = true;
        _scroll = Vector2.zero;
        _isDraggingScroll = false;
        _dragMoved = false;
        _scrollVelocityY = 0f;

        if (hud != null) hud.SetExternalPanelOpen(true);
    }

    public void CloseModal()
    {
        _isOpen = false;
        _isDraggingScroll = false;
        _dragMoved = false;
        _scrollVelocityY = 0f;
        if (hud != null) hud.SetExternalPanelOpen(false);
    }

    private int GetTotalStock()
    {
        int total = 0;
        if (items == null) return 0;
        for (int i = 0; i < items.Length; i++)
        {
            if (items[i] != null && items[i].stock > 0) total += items[i].stock;
        }
        return total;
    }

    private void TakeToBag(FridgeItem item)
    {
        if (item == null || item.stock <= 0 || inventory == null) return;

        bool added = inventory.AddItem(new PlayerInventoryStatus25D.InventoryItem
        {
            id = item.id,
            displayName = item.displayName,
            description = item.description,
            category = PlayerInventoryStatus25D.ItemCategory.Consumable,
            quantity = 1,
            healHp = item.healHp,
            restoreStamina = item.restoreStamina,
            restoreHunger = item.restoreHunger,
            icon = item.icon
        });

        if (!added)
        {
            ShowToast("Túi đồ đã đầy! Hãy dùng hoặc dọn bớt vật phẩm.");
            return;
        }

        item.stock--;
        ShowToast($"Đã lấy từ tủ lạnh: {item.displayName} (còn ×{item.stock})");
    }

    private void ConsumeNow(FridgeItem item)
    {
        if (item == null || item.stock <= 0 || inventory == null) return;

        bool isFull = (item.healHp <= 0 || inventory.Hp >= inventory.MaxHp) &&
                      (item.restoreStamina <= 0 || inventory.Stamina >= inventory.MaxStamina) &&
                      (item.restoreHunger <= 0 || inventory.Hunger >= inventory.MaxHunger);
        if (isFull)
        {
            ShowToast($"Các chỉ số của bạn đã đầy! Bạn có thể chọn \"Lấy vào túi\".");
            return;
        }

        inventory.RestoreVitals(item.healHp, item.restoreStamina, item.restoreHunger);
        item.stock--;
        ShowToast($"Đã dùng: {item.displayName} ({item.description})");
    }

    private void ShowToast(string message)
    {
        if (hud != null)
        {
            hud.ShowToast(message, 2.4f);
        }
        else
        {
            _toastText = message;
            _toastTimer = 2.4f;
        }
    }

    private void OnGUI()
    {
        if (!_isOpen && (_toastTimer <= 0f || string.IsNullOrEmpty(_toastText)))
        {
            return;
        }

        InitStyles();
        int prevDepth = GUI.depth;
        if (_isOpen) GUI.depth = -320;

        Matrix4x4 prevMatrix = ResponsiveGUI25D.Begin(out float vw, out float vh);

        if (_isOpen)
        {
            DrawModal(vw, vh);
        }

        if (_toastTimer > 0f && !string.IsNullOrEmpty(_toastText))
        {
            float w = Mathf.Min(440f, vw - 24f);
            float h = 38f;
            GUI.Box(new Rect((vw - w) * 0.5f, vh - 86f, w, h), _toastText, _toastStyle);
        }

        ResponsiveGUI25D.End(prevMatrix);
        GUI.depth = prevDepth;
    }

    private void DrawModal(float vw, float vh)
    {
        GUI.DrawTexture(new Rect(0f, 0f, vw, vh), _backdropTex);

        float pw = Mathf.Clamp(vw - 36f, 320f, 1120f);
        float ph = Mathf.Clamp(vh - 36f, 360f, 620f);
        Rect panel = new Rect((vw - pw) * 0.5f, (vh - ph) * 0.5f, pw, ph);
        DrawBorderedPanel(panel, _panelBg, _borderIce, 2f);

        // Header
        float headerH = 60f;
        Rect header = new Rect(panel.x + 2f, panel.y + 2f, panel.width - 4f, headerH);
        GUI.DrawTexture(header, _headerBg);
        GUI.DrawTexture(new Rect(header.x, header.yMax - 1f, header.width, 1f), _borderSlate);

        GUI.Label(new Rect(panel.x + 22f, panel.y + 8f, panel.width - 144f, 28f), "TỦ LẠNH NHÀ BẾP", _titleStyle);
        int bagCount = inventory != null ? inventory.Items.Count : 0;
        int bagMax = inventory != null ? inventory.MaxSlots : 12;
        string sub = $"Còn {GetTotalStock()} món đồ ăn/nước  •  Túi đồ: {bagCount}/{bagMax} ô";
        GUI.Label(new Rect(panel.x + 22f, panel.y + 34f, panel.width - 144f, 20f), sub, _subtitleStyle);

        if (GUI.Button(new Rect(panel.xMax - 116f, panel.y + 16f, 96f, 30f), "Đóng (ESC)", _btnStyle))
        {
            CloseModal();
            return;
        }

        // Responsive vital bars strip (3 side-by-side on standard/wide screens, stacked on narrow screens)
        float pad = 18f;
        float vitalsY = panel.y + headerH + 12f;
        bool wideVitals = (panel.width - pad * 2f) >= 420f;
        float vitalsH = wideVitals ? 38f : 78f;
        Rect vitalsBar = new Rect(panel.x + pad, vitalsY, panel.width - pad * 2f, vitalsH);
        DrawBorderedPanel(vitalsBar, _cardEmptyBg, _borderSlate, 1f);

        if (inventory != null)
        {
            if (wideVitals)
            {
                float bgap = 12f;
                float bw = (vitalsBar.width - 24f - bgap * 2f) / 3f;
                float by = vitalsBar.y + 9f;
                DrawBar(new Rect(vitalsBar.x + 12f, by, bw, 20f), inventory.Hp, inventory.MaxHp, _hpFill,
                    $"HP: {inventory.Hp}/{inventory.MaxHp}");
                DrawBar(new Rect(vitalsBar.x + 12f + bw + bgap, by, bw, 20f), inventory.Stamina, inventory.MaxStamina, _stamFill,
                    $"TL: {inventory.Stamina}/{inventory.MaxStamina}");
                DrawBar(new Rect(vitalsBar.x + 12f + (bw + bgap) * 2f, by, bw, 20f), inventory.Hunger, inventory.MaxHunger, _hungerFill,
                    $"Đói: {inventory.Hunger}/{inventory.MaxHunger}");
            }
            else
            {
                float bw = vitalsBar.width - 24f;
                DrawBar(new Rect(vitalsBar.x + 12f, vitalsBar.y + 8f, bw, 18f), inventory.Hp, inventory.MaxHp, _hpFill,
                    $"HP: {inventory.Hp}/{inventory.MaxHp}");
                DrawBar(new Rect(vitalsBar.x + 12f, vitalsBar.y + 30f, bw, 18f), inventory.Stamina, inventory.MaxStamina, _stamFill,
                    $"TL: {inventory.Stamina}/{inventory.MaxStamina}");
                DrawBar(new Rect(vitalsBar.x + 12f, vitalsBar.y + 52f, bw, 18f), inventory.Hunger, inventory.MaxHunger, _hungerFill,
                    $"Đói: {inventory.Hunger}/{inventory.MaxHunger}");
            }
        }

        // Responsive scrollable food card grid (3 cols on ultrawide, 2 on standard, 1 on narrow)
        float footerH = 56f;
        float gridY = vitalsBar.yMax + 14f;
        float gridH = panel.yMax - footerH - gridY - 12f;
        Rect scrollOuter = new Rect(panel.x + pad, gridY, panel.width - pad * 2f, gridH);

        int count = items != null ? items.Length : 0;
        int cols = scrollOuter.width >= 820f ? 3 : (scrollOuter.width >= 500f ? 2 : 1);
        float gap = 12f;
        int rows = Mathf.Max(1, Mathf.CeilToInt(count / (float)cols));
        float cardH = Mathf.Clamp((scrollOuter.height - gap * Mathf.Max(0, rows - 1)) / Mathf.Min(3, rows), 96f, 114f);
        float contentH = rows * cardH + Mathf.Max(0, rows - 1) * gap + 4f;
        bool hasScrollbar = contentH > scrollOuter.height + 1f;
        float innerW = scrollOuter.width - (hasScrollbar ? 18f : 0f);
        float cardW = (innerW - gap * (cols - 1)) / cols;
        float maxScrollY = Mathf.Max(0f, contentH - scrollOuter.height);

        HandleTouchScroll(scrollOuter, innerW, maxScrollY, hasScrollbar);

        Rect scrollInner = new Rect(0f, 0f, innerW, Mathf.Max(contentH, scrollOuter.height));
        _scroll = GUI.BeginScrollView(scrollOuter, _scroll, scrollInner);

        for (int i = 0; i < count; i++)
        {
            FridgeItem item = items[i];
            if (item == null) continue;

            int r = i / cols;
            int c = i % cols;
            Rect card = new Rect(c * (cardW + gap), r * (cardH + gap), cardW, cardH);
            bool empty = item.stock <= 0;
            bool hover = !empty && card.Contains(Event.current.mousePosition);

            Texture2D bg = empty ? _cardEmptyBg : (hover ? _cardHoverBg : _cardBg);
            Texture2D border = empty ? _borderSlate : (hover ? _borderIce : _borderSlate);
            DrawBorderedPanel(card, bg, border, hover ? 1.8f : 1.2f);

            // Icon frame
            float iconSize = card.height - 20f;
            Rect iconR = new Rect(card.x + 10f, card.y + 10f, iconSize, iconSize);
            DrawBorderedPanel(iconR, _iconSlotBg, empty ? _borderSlate : _borderGold, 1.2f);
            if (item.icon != null)
            {
                Color prevCol = GUI.color;
                if (empty) GUI.color = new Color(0.55f, 0.55f, 0.60f, 0.55f);
                GUI.DrawTexture(new Rect(iconR.x + 6f, iconR.y + 6f, iconR.width - 12f, iconR.height - 12f), item.icon, ScaleMode.ScaleToFit, true);
                GUI.color = prevCol;
            }

            // Item name, stock badge, description
            float tx = iconR.xMax + 12f;
            float rightPad = 10f;
            float contentW = card.xMax - tx - rightPad;

            Rect badgeR = new Rect(card.xMax - rightPad - 64f, card.y + 10f, 64f, 20f);
            GUI.DrawTexture(badgeR, empty ? _badgeEmptyBg : _badgeBg);
            GUI.Label(badgeR, empty ? "Hết món" : $"Còn ×{item.stock}", empty ? _stockEmptyStyle : _stockStyle);

            GUI.Label(new Rect(tx, card.y + 8f, contentW - 70f, 24f), item.displayName, _itemTitleStyle);
            GUI.Label(new Rect(tx, card.y + 33f, contentW, 24f), item.description, _descStyle);

            // Action buttons row
            float btnY = card.yMax - 36f;
            float btnGap = 8f;
            float btnW = (contentW - btnGap) * 0.5f;
            Rect takeR = new Rect(tx, btnY, btnW, 26f);
            Rect eatR = new Rect(takeR.xMax + btnGap, btnY, btnW, 26f);

            if (empty)
            {
                GUI.Box(new Rect(tx, btnY, contentW, 26f), "Đã hết trong tủ lạnh", _btnDisabledStyle);
            }
            else
            {
                if (!_dragMoved && GUI.Button(takeR, "Lấy vào túi", _btnTakeStyle))
                {
                    TakeToBag(item);
                }
                if (!_dragMoved && GUI.Button(eatR, "Dùng ngay", _btnEatStyle))
                {
                    ConsumeNow(item);
                }
            }
        }

        GUI.EndScrollView();

        // Footer
        Rect footer = new Rect(panel.x + 2f, panel.yMax - footerH, panel.width - 4f, footerH - 2f);
        GUI.DrawTexture(footer, _headerBg);
        GUI.DrawTexture(new Rect(footer.x, footer.y, footer.width, 1f), _borderSlate);

        GUI.Label(new Rect(footer.x + 20f, footer.y + 10f, footer.width - 150f, 34f),
            "Chọn \"Lấy vào túi\" để cất vào balo [I], hoặc \"Dùng ngay\" để hồi HP / Thể lực / Đói trực tiếp.",
            _hintStyle);

        if (GUI.Button(new Rect(footer.xMax - 114f, footer.y + 11f, 94f, 32f), "Đóng", _btnStyle))
        {
            CloseModal();
            return;
        }

        // Click outside the modal to close
        Event ev = Event.current;
        if (ev != null && ev.type == EventType.MouseDown && !panel.Contains(ev.mousePosition))
        {
            CloseModal();
            ev.Use();
        }
    }

    private void HandleTouchScroll(Rect scrollOuter, float innerW, float maxScrollY, bool hasScrollbar)
    {
        Event ev = Event.current;
        if (ev == null || !hasScrollbar) return;

        Rect dragArea = new Rect(scrollOuter.x, scrollOuter.y, innerW, scrollOuter.height);
        if (ev.type == EventType.MouseDown && ev.button == 0 && dragArea.Contains(ev.mousePosition))
        {
            _isDraggingScroll = true;
            _dragMoved = false;
            _dragStartY = ev.mousePosition.y;
            _dragStartScrollY = _scroll.y;
            _lastDragY = ev.mousePosition.y;
            _lastDragTime = Time.unscaledTime;
            _scrollVelocityY = 0f;
        }
        else if (ev.type == EventType.MouseDrag && _isDraggingScroll)
        {
            float dy = ev.mousePosition.y - _dragStartY;
            if (Mathf.Abs(dy) > 8f) _dragMoved = true;
            if (_dragMoved)
            {
                float now = Time.unscaledTime;
                float dt = Mathf.Max(0.001f, now - _lastDragTime);
                _scrollVelocityY = Mathf.Lerp(_scrollVelocityY, -(ev.mousePosition.y - _lastDragY) / dt, 0.55f);
                _lastDragY = ev.mousePosition.y;
                _lastDragTime = now;
                _scroll.y = Mathf.Clamp(_dragStartScrollY - dy, 0f, maxScrollY);
                ev.Use();
            }
        }
        else if (ev.type == EventType.MouseUp && _isDraggingScroll)
        {
            bool wasDrag = _dragMoved;
            _isDraggingScroll = false;
            _dragMoved = false;
            if (wasDrag) ev.Use();
        }
        else if (ev.type == EventType.Repaint && !_isDraggingScroll && Mathf.Abs(_scrollVelocityY) > 4f)
        {
            _scroll.y = Mathf.Clamp(_scroll.y + _scrollVelocityY * Time.unscaledDeltaTime, 0f, maxScrollY);
            _scrollVelocityY *= Mathf.Exp(-7.5f * Time.unscaledDeltaTime);
            if (_scroll.y <= 0f || _scroll.y >= maxScrollY) _scrollVelocityY = 0f;
        }
    }

    private void DrawBar(Rect rect, int value, int max, Texture2D fill, string label)
    {
        GUI.DrawTexture(rect, _barTrack);
        float pct = max > 0 ? Mathf.Clamp01((float)value / max) : 0f;
        if (pct > 0f)
        {
            GUI.DrawTexture(new Rect(rect.x + 1f, rect.y + 1f, (rect.width - 2f) * pct, rect.height - 2f), fill);
        }
        GUI.Label(rect, label, _barLabelStyle);
    }

    private static void DrawBorderedPanel(Rect rect, Texture2D bg, Texture2D border, float thickness)
    {
        GUI.DrawTexture(rect, border);
        GUI.DrawTexture(new Rect(rect.x + thickness, rect.y + thickness, rect.width - thickness * 2f, rect.height - thickness * 2f), bg);
    }

    private static Texture2D MakeTex(Color col)
    {
        Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, col);
        tex.Apply();
        return tex;
    }

    private static void DestroyTex(Texture2D t)
    {
        if (t != null) Destroy(t);
    }
}
