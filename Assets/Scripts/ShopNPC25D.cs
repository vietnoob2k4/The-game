using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Interactive Vietnamese grocery shopkeeper NPC standing behind the wooden counter.
/// Press E near the counter to open a responsive shop UI and buy food/drinks with VNĐ.
/// </summary>
[DisallowMultipleComponent]
public class ShopNPC25D : MonoBehaviour
{
    public static event Action<ShopItem> OnAnyItemPurchased;

    [Serializable]
    public class ShopItem
    {
        public string id;
        public string displayName;
        public string description;
        public int price;
        public int healHp;
        public int restoreStamina;
        public int restoreHunger;
        public Texture2D icon;
    }

    [Header("References")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private PlayerInventoryStatus25D inventory;
    [SerializeField] private GameHUD25D hud;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField, Min(0.3f)] private float interactRadius = 1.85f;
    [SerializeField] private float sortScale = 100f;
    [SerializeField] private string npcDisplayName = "Chủ tiệm tạp hoá";
    [SerializeField] private string[] greetings =
    {
        "Chào em! Hôm nay muốn mua mì, bánh mì hay cà phê sữa đá nào?",
        "Hàng mới nhập sáng nay hết đấy, giá cả rất phải chăng!",
        "Đói bụng hay mệt thì cứ ghé tiệm cô nhé!"
    };

    [Header("Catalog")]
    [SerializeField] private ShopItem[] catalog;

    private bool _inRange;
    private bool _shopOpen;
    private int _greetIndex;
    private Vector2 _shopScroll;

    private Texture2D _panelBg;
    private Texture2D _rowBg;
    private Texture2D _goldBorder;
    private Texture2D _borderCol;
    private Texture2D _btnBg;
    private Texture2D _btnHoverBg;
    private GUIStyle _titleStyle;
    private GUIStyle _textStyle;
    private GUIStyle _mutedStyle;
    private GUIStyle _btnStyle;
    private GUIStyle _pillStyle;

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            // Keep shopkeeper neatly behind the checkout counter (counter sortLinePy = 472 -> +94)
            spriteRenderer.sortingOrder = -Mathf.RoundToInt(transform.localPosition.y * sortScale);
        }

        _panelBg = MakeTex(new Color(0.10f, 0.11f, 0.15f, 0.95f));
        _rowBg = MakeTex(new Color(0.16f, 0.18f, 0.24f, 0.98f));
        _goldBorder = MakeTex(new Color(0.90f, 0.72f, 0.34f, 1f));
        _borderCol = MakeTex(new Color(0.30f, 0.34f, 0.42f, 1f));
        _btnBg = MakeTex(new Color(0.24f, 0.48f, 0.34f, 1f));
        _btnHoverBg = MakeTex(new Color(0.30f, 0.60f, 0.42f, 1f));
    }

    private void OnDestroy()
    {
        Destroy(_panelBg);
        Destroy(_rowBg);
        Destroy(_goldBorder);
        Destroy(_borderCol);
        Destroy(_btnBg);
        Destroy(_btnHoverBg);
    }

    private void Update()
    {
        if (!gameObject.activeInHierarchy || playerTransform == null)
        {
            _inRange = false;
            if (_shopOpen) SetShopOpen(false);
            if (NPCDrawer25D.Instance != null) NPCDrawer25D.Instance.Close(this);
            return;
        }

        float dist = Vector2.Distance(
            new Vector2(playerTransform.localPosition.x, playerTransform.localPosition.y),
            new Vector2(transform.localPosition.x, transform.localPosition.y)
        );
        _inRange = dist <= interactRadius;

        NPCDrawer25D drawer = NPCDrawer25D.EnsureInstance(hud);
        bool drawerOpen = drawer.IsOwner(this);

        if (_shopOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            SetShopOpen(false);
            return;
        }

        if (!_inRange)
        {
            if (_shopOpen) SetShopOpen(false);
            if (drawerOpen) drawer.Close(this);
            return;
        }

        if (!_shopOpen && !drawerOpen && (hud == null || !hud.IsAnyPanelOpen))
        {
            InteractionMenu25D.EnsureInstance(hud).Register(this, npcDisplayName, () => OpenDialogueDrawer(drawer));
        }
    }

    private void OpenDialogueDrawer(NPCDrawer25D drawer)
    {
        string msg = greetings != null && greetings.Length > 0
            ? greetings[_greetIndex % greetings.Length]
            : "Chào bạn! Bạn muốn mua gì hôm nay?";

        var actions = new System.Collections.Generic.List<NPCDrawer25D.DrawerAction>
        {
            new NPCDrawer25D.DrawerAction("Mở shop", () =>
            {
                drawer.Close(this);
                SetShopOpen(true);
            }, primary: true),
            new NPCDrawer25D.DrawerAction("Nói chuyện", () =>
            {
                if (greetings != null && greetings.Length > 0)
                {
                    _greetIndex = (_greetIndex + 1) % greetings.Length;
                    drawer.SetMessage(greetings[_greetIndex]);
                }
            }),
            new NPCDrawer25D.DrawerAction("Đóng", () => drawer.Close(this))
        };

        Sprite portrait = spriteRenderer != null ? spriteRenderer.sprite : null;
        drawer.Open(this, npcDisplayName, msg, portrait, actions);
    }

    private void SetShopOpen(bool open)
    {
        _shopOpen = open;
        if (hud != null)
        {
            hud.SetExternalPanelOpen(open);
        }
    }

    private void InitStyles()
    {
        if (_titleStyle != null) return;
        _titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 16,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(0.95f, 0.80f, 0.42f) }
        };
        _textStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 13,
            wordWrap = true,
            normal = { textColor = new Color(0.94f, 0.95f, 0.97f) }
        };
        _mutedStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            wordWrap = true,
            normal = { textColor = new Color(0.68f, 0.72f, 0.80f) }
        };
        _btnStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 13,
            fontStyle = FontStyle.Bold,
            normal = { textColor = Color.white, background = _btnBg },
            hover = { textColor = new Color(1f, 0.94f, 0.70f), background = _btnHoverBg }
        };
        _pillStyle = new GUIStyle(GUI.skin.box)
        {
            fontSize = 15,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(1f, 0.90f, 0.55f), background = _panelBg }
        };
    }

    private void OnGUI()
    {
        if (!_shopOpen) return;
        InitStyles();

        Matrix4x4 prev = ResponsiveGUI25D.Begin(out float vw, out float vh);
        DrawShopPanel(vw, vh);
        ResponsiveGUI25D.End(prev);
    }

    private void DrawShopPanel(float vw, float vh)
    {
        Rect safe = ResponsiveGUI25D.GetSafeRect(vw, vh);
        Rect panel = ResponsiveGUI25D.FitModal(safe, 1080f, 520f, 12f);
        float pw = panel.width;
        float ph = panel.height;
        DrawBordered(panel, _panelBg, _goldBorder, 2f);

        float moneyW = pw < 440f ? 104f : 145f;
        GUI.Label(new Rect(panel.x + 16f, panel.y + 12f, Mathf.Max(80f, pw - moneyW - 102f), 26f), "TIỆM TẠP HOÁ", _titleStyle);
        string moneyText = inventory != null ? $"Tiền: {inventory.Money:N0}đ" : "Tiền: 0đ";
        GUI.Label(new Rect(panel.xMax - moneyW - 84f, panel.y + 14f, moneyW, 22f), moneyText, _titleStyle);
        if (GUI.Button(new Rect(panel.xMax - 76f, panel.y + 12f, 60f, 24f), "Đóng", _btnStyle))
        {
            SetShopOpen(false);
        }

        if (catalog == null || catalog.Length == 0) return;

        // Responsive item grid: 3 cols on wide screens, 2 on standard, 1 on narrow screens
        Rect scrollOuter = new Rect(panel.x + 18f, panel.y + 52f, pw - 36f, ph - 68f);
        int cols = scrollOuter.width >= 820f ? 3 : (scrollOuter.width >= 490f ? 2 : 1);
        float gap = 10f;
        int rows = Mathf.Max(1, Mathf.CeilToInt(catalog.Length / (float)cols));
        float cardH = Mathf.Clamp((scrollOuter.height - gap * Mathf.Max(0, Mathf.Min(3, rows) - 1)) / Mathf.Min(3, rows), 82f, 108f);
        float contentH = rows * cardH + Mathf.Max(0, rows - 1) * gap + 4f;
        bool hasScroll = contentH > scrollOuter.height + 1f;
        float innerW = scrollOuter.width - (hasScroll ? 18f : 0f);
        float cardW = (innerW - gap * (cols - 1)) / cols;

        _shopScroll = TouchScrollView25D.BeginScrollView(scrollOuter, _shopScroll, new Rect(0f, 0f, innerW, Mathf.Max(contentH, scrollOuter.height)));

        for (int i = 0; i < catalog.Length; i++)
        {
            ShopItem item = catalog[i];
            int r = i / cols;
            int c = i % cols;
            Rect cr = new Rect(c * (cardW + gap), r * (cardH + gap), cardW, cardH);
            DrawBordered(cr, _rowBg, _borderCol, 1f);

            // Icon slot
            float iconSize = cardH - 22f;
            Rect ir = new Rect(cr.x + 10f, cr.y + 11f, iconSize, iconSize);
            DrawBordered(ir, _panelBg, _goldBorder, 1f);
            if (item.icon != null)
            {
                GUI.DrawTexture(new Rect(ir.x + 5f, ir.y + 5f, ir.width - 10f, ir.height - 10f), item.icon, ScaleMode.ScaleToFit);
            }

            float tx = ir.xMax + 10f;
            float tw = cr.xMax - tx - 78f;
            GUI.Label(new Rect(tx, cr.y + 10f, tw, 22f), item.displayName, _titleStyle);
            GUI.Label(new Rect(tx, cr.y + 32f, tw, 36f), item.description, _mutedStyle);
            GUI.Label(new Rect(tx, cr.yMax - 24f, tw, 20f), $"{item.price:N0}đ", _textStyle);

            if (GUI.Button(new Rect(cr.xMax - 68f, cr.y + (cr.height - 32f) * 0.5f, 58f, 32f), "Mua", _btnStyle))
            {
                BuyItem(item);
            }
        }

        GUI.EndScrollView();
    }

    private void BuyItem(ShopItem item)
    {
        if (inventory == null) return;
        if (!inventory.SpendMoney(item.price))
        {
            if (hud != null) hud.ShowToast($"Không đủ tiền mua {item.displayName}!");
            return;
        }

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
            inventory.AddMoney(item.price);
            if (hud != null) hud.ShowToast("Túi đồ đã đầy!");
            return;
        }

        if (hud != null) hud.ShowToast($"Đã mua: {item.displayName} (-{item.price:N0}đ)");
        OnAnyItemPurchased?.Invoke(item);
    }

    private void DrawBordered(Rect rect, Texture2D bg, Texture2D border, float thickness)
    {
        GUI.DrawTexture(rect, border);
        GUI.DrawTexture(new Rect(rect.x + thickness, rect.y + thickness, rect.width - thickness * 2f, rect.height - thickness * 2f), bg);
    }

    private static Texture2D MakeTex(Color col)
    {
        Texture2D t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        t.SetPixel(0, 0, col);
        t.Apply();
        return t;
    }
}
